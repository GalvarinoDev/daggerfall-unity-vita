// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// A translation's own high-resolution UI pictures (texture-replacement PNGs, Textures/Img and Textures/CifRci), baked on the PC by
// vita/tools/hiimg_bake.py to the size each covers on the 960x544 screen: Lang/<code>/VitaNative/hiimages.pak ("VHIM", one record per
// replacement name). A record is the picture's background at the classic size, scaled up here (Upscale, the baker's integer bilinear),
// plus the 8x8 tiles that differ from that (the lettering) at full size: 9 MB in the VPK instead of 14. Format 0 = RGB565,
// 1 = RGBA32. TextureReplacement asks here before its loose-file and mod lookups, so the windows use them as on the PC with the
// translation's texture pack. No pack (most languages): nothing found.
// A full-screen picture takes 1-2 MB where the classic one takes 256 KB, and menus keep theirs for the session. When video memory gets
// low the large ones are freed while no menu is open (FreeClosed); the next draw loads them again (Reload).

#if UNITY_PSP2
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using DaggerfallWorkshop.Game;
using UnityEngine;

public static class VitaHiImages
{
    const int PackMagic = 0x4D494856;   // "VHIM"
    const int LargePixels = 128 * 1024;         // window backgrounds; smaller ones can be in the HUD, which doesn't reload
    const long LowCdram = 12L << 20;            // above VitaRelaunch.LowFreeCdram, so this comes before a restart
    static VitaPack pack;
    static readonly List<System.WeakReference> large = new List<System.WeakReference>();   // weak: UnloadUnusedAssets still takes dropped ones
    static readonly Dictionary<int, string> largeNames = new Dictionary<int, string>();    // by instance id, also of freed ones

    /// <summary>With little video memory left and no menu open: frees the large pictures. True if it freed any.</summary>
    public static bool FreeClosed()
    {
        if (large.Count == 0 || VitaMemory.FreeCdram() >= LowCdram || !GameManager.HasInstance)
            return false;
        DaggerfallUI ui = DaggerfallUI.Instance;
        if (ui == null || ui.DaggerfallHUD == null || DaggerfallUI.UIManager.TopWindow != ui.DaggerfallHUD)
            return false;
        int freed = 0;
        foreach (System.WeakReference picture in large)
        {
            Texture2D texture = picture.Target as Texture2D;
            if (!texture)
                continue;
            Object.Destroy(texture);
            freed++;
        }
        large.Clear();
#if VITA_PROBES
        Debug.LogFormat("VITAHIIMAGES freed {0} pictures: {1}", freed, VitaMemory.FreeMem());
#endif
        return freed > 0;
    }

    /// <summary>The picture again, for a component whose texture was freed. Null for any other destroyed texture.</summary>
    public static Texture2D Reload(Texture2D freed)
    {
        string name;
        if (!largeNames.TryGetValue(freed.GetInstanceID(), out name))
            return null;
        Texture2D texture;
        foreach (System.WeakReference picture in large)
        {
            texture = picture.Target as Texture2D;
            if (texture && texture.name == name)
                return texture;
        }
        if (!TryLoad(name, true, out texture))
            return null;
        texture.filterMode = DaggerfallUI.Instance.GlobalFilterMode;
        return texture;
    }

    public static bool TryLoad(string name, bool readOnly, out Texture2D texture)
    {
        texture = null;
        if (pack == null)
        {
            string path = Path.Combine(Path.Combine(VitaLanguage.Root, "VitaNative"), "hiimages.pak");
            pack = new VitaPack(path, PackMagic);
        }
        System.IntPtr memory, data;
        int length;
        if (pack.Count == 0)
            return false;
        bool read = pack.Read(VitaPack.NameKey(name), out memory, out data, out length);
        System.IntPtr pixels = System.IntPtr.Zero;
        try
        {
            if (!read)
                return false;
            int width, height, format, size;
            pixels = Compose(data, out width, out height, out format, out size);
            texture = new Texture2D(width, height, format == 0 ? TextureFormat.RGB565 : TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.LoadRawTextureData(pixels, size);
            texture.Apply(false, readOnly);
            // Readable ones too: windows read or cut them only while they set up, and after that only draw them
            if (width * height >= LargePixels)
            {
                large.Add(new System.WeakReference(texture));
                largeNames[texture.GetInstanceID()] = name;
            }
            return true;
        }
        finally
        {
            if (memory != System.IntPtr.Zero)
                Marshal.FreeHGlobal(memory);
            if (pixels != System.IntPtr.Zero)
                Marshal.FreeHGlobal(pixels);
        }
    }

    // The record's picture (rows bottom-up) in new native memory: background scaled up, then the full-size tiles over it
    static unsafe System.IntPtr Compose(System.IntPtr data, out int width, out int height, out int format, out int size)
    {
        int* head = (int*)data;
        width = head[0]; height = head[1]; format = head[2];
        int baseWidth = head[3], baseHeight = head[4], tile = head[5], count = head[6];
        int bpp = format == 0 ? 2 : 4, channels = format == 0 ? 3 : 4;
        byte* source = (byte*)data + 28;
        ushort* positions = (ushort*)(source + baseWidth * baseHeight * bpp);
        byte* tiles = (byte*)(positions + 2 * count);
        size = width * height * bpp;
        System.IntPtr pixels = Marshal.AllocHGlobal(size);
        System.IntPtr decoded = System.IntPtr.Zero;
        try
        {
            byte* base8 = source;
            if (format == 0)
            {
                // RGB565 background to 8-bit channels once, as the baker compares
                decoded = Marshal.AllocHGlobal(baseWidth * baseHeight * 3);
                base8 = (byte*)decoded;
                ushort* s = (ushort*)source;
                for (int i = 0; i < baseWidth * baseHeight; i++)
                {
                    int v = s[i], r = (v >> 11) & 31, g = (v >> 5) & 63, b = v & 31;
                    base8[i * 3] = (byte)((r << 3) | (r >> 2));
                    base8[i * 3 + 1] = (byte)((g << 2) | (g >> 4));
                    base8[i * 3 + 2] = (byte)((b << 3) | (b >> 2));
                }
            }
            Upscale(base8, baseWidth, baseHeight, channels, (byte*)pixels, width, height, format == 0);
            byte* output = (byte*)pixels;
            for (int t = 0; t < count; t++)
            {
                int x = positions[t * 2], y = positions[t * 2 + 1];
                int rowBytes = Mathf.Min(tile, width - x) * bpp, rows = Mathf.Min(tile, height - y);
                byte* from = tiles + t * tile * tile * bpp;
                for (int r = 0; r < rows; r++)
                {
                    byte* to = output + ((y + r) * width + x) * bpp;
                    for (int i = 0; i < rowBytes; i++)
                        to[i] = from[r * tile * bpp + i];
                }
            }
            return pixels;
        }
        finally
        {
            if (decoded != System.IntPtr.Zero)
                Marshal.FreeHGlobal(decoded);
        }
    }

    // hiimg_bake.py axis(): source pair and 8-bit weight per output pixel, centres aligned, clamped at the edges
    static int Axis(int i, int outCount, int inCount, out int i0, out int i1)
    {
        int f = Mathf.Max((2 * i + 1) * inCount * 256 / (2 * outCount) - 128, 0);
        i0 = Mathf.Min(f >> 8, inCount - 1);
        i1 = Mathf.Min(i0 + 1, inCount - 1);
        return (f >> 8) >= inCount - 1 ? 0 : f & 255;
    }

    // hiimg_bake.py upscale(): integer bilinear of 8-bit channels; to565 packs the result as RGB565 (rounded, as the baker does), else it is written as is
    static unsafe void Upscale(byte* source, int sourceWidth, int sourceHeight, int channels, byte* output, int width, int height, bool to565)
    {
        int* xa = stackalloc int[width * 3];
        for (int x = 0; x < width; x++)
        {
            int a, b;
            xa[x * 3 + 2] = Axis(x, width, sourceWidth, out a, out b);
            xa[x * 3] = a * channels;
            xa[x * 3 + 1] = b * channels;
        }
        int* top = stackalloc int[4];
        for (int y = 0; y < height; y++)
        {
            int y0, y1;
            int wy = Axis(y, height, sourceHeight, out y0, out y1);
            byte* row0 = source + y0 * sourceWidth * channels, row1 = source + y1 * sourceWidth * channels;
            for (int x = 0; x < width; x++)
            {
                int x0 = xa[x * 3], x1 = xa[x * 3 + 1], wx = xa[x * 3 + 2];
                for (int c = 0; c < channels; c++)
                {
                    int t = row0[x0 + c] * (256 - wx) + row0[x1 + c] * wx;
                    int u = row1[x0 + c] * (256 - wx) + row1[x1 + c] * wx;
                    top[c] = (t * (256 - wy) + u * wy + 32768) >> 16;
                }
                if (to565)
                    ((ushort*)output)[y * width + x] = (ushort)(((top[0] * 249 + 1014) >> 11) << 11 | ((top[1] * 253 + 505) >> 10) << 5 | (top[2] * 249 + 1014) >> 11);
                else
                    for (int c = 0; c < 4; c++)
                        output[(y * width + x) * 4 + c] = (byte)top[c];
            }
        }
    }
}
#endif
