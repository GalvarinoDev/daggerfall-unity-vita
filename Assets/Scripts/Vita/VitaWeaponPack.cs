// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Baked first-person weapon frames. FPSWeapon decoded every frame of a WEAPON*.CIF to ARGB32,
// tinted per metal, and packed them with PackTextures at each weapon change.
// Assets/Editor/Vita/VitaWeaponBaker.cs packs each file's palette indices once on the PC into StreamingAssets/VitaNative/weapons.pak;
// here an entry becomes an Alpha8 atlas (a quarter of ARGB32) and the metal tint is a 256x1 palette: ImageProcessing.ChangeDye is a pure
// index swap (0x70-0x7F) and BaseImageFile.GetColor32 a palette lookup with index 0 transparent, so the pixels are the same.
// Point filtering only (filtering would blend indices); other filter modes keep upstream's ARGB32 atlas.
// Pack: "VWPN", version, count, then per file: name, atlas width, height, frame count, x/y/w/h per frame (rows bottom-up), index bytes.
// Version 2 (vita/tools/lz4ownpacks.py): the index bytes as one LZ4 block after its stored length (34.1 -> 1.6 MB, same load time on hardware).
// A file the pack lacks is packed the same way by the plugin from the player's CIF (vita/nativereaders/dfweapon.c, byte-compared with
// the bake by weaponcheck.sh), so weapons.pak no longer ships.

#if UNITY_PSP2
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DaggerfallConnect;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Utility;

public static class VitaWeaponPack
{
    public const int Magic = 0x4e505756;   // "VWPN"
    public const int Version = 1;
    public const int VersionLz4 = 2;
    public const string ShaderName = "Daggerfall/Vita/UIPalette";
    public static bool Enabled = true;     // test switch: the original weapon path

    static readonly int ColorTint = Shader.PropertyToID("_ColorTint");

    class Entry
    {
        public int Width, Height;
        public int[] Frames;   // x, y, w, h per frame
        public long Offset;    // index bytes
        public int Stored;     // LZ4 block length (version 2), 0 = raw
    }

    static Dictionary<string, Entry> entries;
    static readonly Dictionary<int, Texture2D> palettes = new Dictionary<int, Texture2D>();   // by metal, for the session
    static Material material;

    public static string PackPath
    {
        get { return Path.Combine(Path.Combine(Application.streamingAssetsPath, "VitaNative"), "weapons.pak"); }
    }

    static void ReadIndex()
    {
        entries = new Dictionary<string, Entry>(System.StringComparer.OrdinalIgnoreCase);
        try
        {
            using (var reader = new BinaryReader(File.OpenRead(PackPath)))
            {
                if (reader.ReadInt32() != Magic)
                    return;
                int version = reader.ReadInt32();
                if (version != Version && version != VersionLz4)
                    return;
                int count = reader.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    string name = reader.ReadString();
                    var entry = new Entry { Width = reader.ReadInt32(), Height = reader.ReadInt32() };
                    entry.Frames = new int[reader.ReadInt32() * 4];
                    for (int f = 0; f < entry.Frames.Length; f++)
                        entry.Frames[f] = reader.ReadInt32();
                    if (version == VersionLz4)
                        entry.Stored = reader.ReadInt32();
                    entry.Offset = reader.BaseStream.Position;
                    reader.BaseStream.Seek(entry.Stored > 0 ? entry.Stored : entry.Width * entry.Height, SeekOrigin.Current);
                    entries[name] = entry;
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("VitaWeaponPack: " + e.Message);
        }
    }

    /// <summary>The baked atlas of a weapon file (caller owns the texture) and its frame rects, or null if the pack lacks it, its frame
    /// count differs from the file's, or filtering isn't point.</summary>
    public static Texture2D Load(string filename, int frameCount, out Rect[] rects)
    {
        rects = null;
        if (!Enabled || DaggerfallUnity.Instance.MaterialReader.MainFilterMode != FilterMode.Point)
            return null;
        if (entries == null)
            ReadIndex();
        Entry entry;
        byte[] data;
        if (!entries.TryGetValue(filename, out entry))
        {
            // Not in the pack: the plugin packs the player's file the baker's way (VitaTextureFiles.WeaponAtlas)
            entry = new Entry();
            data = VitaTextureFiles.WeaponAtlas(filename, frameCount, out entry.Width, out entry.Height, out entry.Frames);
            return data != null ? Texture(data, entry, frameCount, out rects) : null;
        }
        if (entry.Frames.Length != frameCount * 4)
            return null;

        data = new byte[entry.Width * entry.Height];
        byte[] block = entry.Stored > 0 ? new byte[entry.Stored] : data;
        using (var stream = File.OpenRead(PackPath))
        {
            stream.Seek(entry.Offset, SeekOrigin.Begin);
            int read = 0, n;
            while (read < block.Length && (n = stream.Read(block, read, block.Length - read)) > 0)
                read += n;
        }
        if (entry.Stored > 0 && !Decode(block, data))
            return null;
        return Texture(data, entry, frameCount, out rects);
    }

    static Texture2D Texture(byte[] data, Entry entry, int frameCount, out Rect[] rects)
    {
        rects = null;
        Texture2D texture = VitaPalette.AtlasTexture(data, entry.Width, entry.Height, null, 0, false, false);
        if (!texture)
            return null;
        texture.wrapMode = TextureWrapMode.Clamp;
        rects = new Rect[frameCount];
        float ru = 1f / entry.Width, rv = 1f / entry.Height;
        for (int i = 0; i < frameCount; i++)
        {
            int[] f = entry.Frames;
            rects[i] = new Rect(f[i * 4] * ru, f[i * 4 + 1] * rv, f[i * 4 + 2] * ru, f[i * 4 + 3] * rv);
        }
        return texture;
    }

    static unsafe bool Decode(byte[] block, byte[] data)
    {
        fixed (byte* src = block)
        fixed (byte* dst = data)
            return VitaLz4.Decode((System.IntPtr)src, block.Length, (System.IntPtr)dst, data.Length);
    }

    /// <summary>256x1 palette with the metal's dye swap applied, as FPSWeapon.GetWeaponTexture2D tints (none for steel).</summary>
    public static Texture2D Palette(DFPalette palette, MetalTypes metalType)
    {
        Texture2D texture;
        if (palettes.TryGetValue((int)metalType, out texture) && texture)
            return texture;
        var remap = new DFBitmap(256, 1);
        for (int i = 0; i < 256; i++)
            remap.Data[i] = (byte)i;
        if (metalType != MetalTypes.Steel && metalType != MetalTypes.None)
            remap = ImageProcessing.ChangeDye(remap, ImageProcessing.GetMetalDyeColor(metalType), DyeTargets.WeaponsAndArmor);
        var row = new Color32[256];
        for (int i = 0; i < 256; i++)
        {
            int c = remap.Data[i];
            row[i] = new Color32(palette.GetRed(c), palette.GetGreen(c), palette.GetBlue(c), (byte)(c == 0 ? 0 : 255));
        }
        texture = new Texture2D(256, 1, TextureFormat.RGBA32, false);
        texture.name = "VitaWeaponPalette";
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(row);
        texture.Apply(false, true);
        return palettes[(int)metalType] = texture;
    }

    /// <summary>DaggerfallUI.DrawTextureWithTexCoords for a baked atlas (OnGUI repaint).</summary>
    public static void Draw(Rect position, Texture2D indices, Texture2D palette, Rect texCoords, Color tint)
    {
        if (!material)
            material = new Material(Shader.Find(ShaderName));
        material.SetTexture(VitaPalette.PaletteTex, palette);
        material.SetColor(ColorTint, tint);
        Graphics.DrawTexture(position, indices, texCoords, 0, 0, 0, 0, material);
    }
}
#endif
