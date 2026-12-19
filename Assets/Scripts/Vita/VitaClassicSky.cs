// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Baked classic sky frames. DaggerfallSky read a palette and two 512x220 index
// frames from SKY00-31.DAT (or NITE00-03.IMG) at every sky change and turned them into Color32 arrays and ARGB32 textures on the Vita.
// Assets/Editor/Vita/VitaSkyBaker.cs reads every frame with DFU's own SkyFile/ImgFile on the PC into StreamingAssets/VitaNative/skies.pak
// ("VSKY", VitaPack layout, LZ4 by vita/tools/lz4pack.py): per day frame (sky << 8 | frame, frames 0-31) and night sky (NightFlag | n) the
// 768-byte RGB palette, then each hemisphere as a 512x256 Alpha8 level with GetColor32's row order (bottom-up; rows from the image height up
// unused). DaggerfallSky uploads them as they are and draws them through Daggerfall/Vita/UIPalette.
// Day frames are read straight from ARENA2's SKY00-31.DAT (ReadDay): their records are the file's own bytes in another order, so the pack
// only needs the night skies and keeps the day frames out of the download. A pack with day frames still works when a file can't be read.
#if UNITY_PSP2
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public static class VitaClassicSky
{
    public const int PackMagic = 0x594B5356;    // "VSKY"
    const int Magic = 0x524B5356;               // "VSKR", each record
    public const uint NightFlag = 0x10000;
    public const int Width = 512, Height = 256;
    public const int DataOffset = 1024;         // palette at 64, hemispheres from here

    public static System.Action<uint, byte[]> BakeSink;     // VitaSkyBaker

    static VitaPack pack;
    static readonly HashSet<uint> missed = new HashSet<uint>();
    static readonly byte[] east = new byte[Width * Height], west = new byte[Width * Height];
    static readonly Color32[] colours = new Color32[256];

#if !UNITY_EDITOR
    [DllImport("__Internal")] static extern int sceIoOpen(string path, int flags, int mode);
    [DllImport("__Internal")] static extern int sceIoClose(int fd);
    [DllImport("__Internal")] static extern int sceIoPread(int fd, System.IntPtr buffer, int size, long offset);
#else
    static int sceIoOpen(string path, int flags, int mode) { return -1; }
    static int sceIoClose(int fd) { return 0; }
    static int sceIoPread(int fd, System.IntPtr buffer, int size, long offset) { return -1; }
#endif
    // SkyFile's layout: the frame's palette (768 RGB bytes after an 8-byte header, 776 per frame), then 64 index frames of 512x220 from
    // 549120, east hemisphere = frames 0-31, west = 32-63
    const int DayHeight = 220, FrameBytes = Width * DayHeight, ImageData = 549120;
    static int dayFd = -1, daySky = -1;     // the SKY file of the current climate, open while its frames are in use (one fd)
    static System.IntPtr dayBuffer;         // palette + both frames, native, for the session

    public static string PackPath
    {
        get { return Path.Combine(Path.Combine(Application.streamingAssetsPath, "VitaNative"), "skies.pak"); }
    }

    public static uint DayKey(int sky, int frame)
    {
        return (uint)(sky << 8 | frame);
    }

    /// <summary>A baked frame: palette (alpha 255) and the hemisphere indices in shared buffers (night: west == east). False if missing.</summary>
    public static bool Read(uint key, out Color32[] palette, out byte[] eastIndices, out byte[] westIndices, out int height)
    {
        palette = null;
        eastIndices = westIndices = null;
        height = 0;
        if (key < NightFlag && ReadDay((int)(key >> 8), (int)(key & 0xff)))
        {
            palette = colours;
            eastIndices = east;
            westIndices = west;
            height = DayHeight;
            return true;
        }
        if (pack == null)
            pack = new VitaPack(PackPath, PackMagic);
        if (pack.Count == 0)
            return false;
        System.IntPtr memory = System.IntPtr.Zero, data;
        int length;
        try
        {
            if (!pack.Read(key, out memory, out data, out length) || length < DataOffset + Width * Height || Marshal.ReadInt32(data, 0) != Magic ||
                (uint)Marshal.ReadInt32(data, 4) != key)
            {
                if (missed.Add(key))
                    Debug.LogFormat("VITANATIVE miss sky {0:x}", key);
                return false;
            }
            height = Marshal.ReadInt32(data, 8);
            int hemispheres = Marshal.ReadInt32(data, 12);
            if (length < DataOffset + hemispheres * Width * Height)
                return false;
            palette = colours;
            for (int i = 0; i < 256; i++)
                palette[i] = new Color32(Marshal.ReadByte(data, 64 + i * 3), Marshal.ReadByte(data, 65 + i * 3), Marshal.ReadByte(data, 66 + i * 3), 255);
            Marshal.Copy(new System.IntPtr(data.ToInt64() + DataOffset), east, 0, Width * Height);
            if (hemispheres > 1)
                Marshal.Copy(new System.IntPtr(data.ToInt64() + DataOffset + Width * Height), west, 0, Width * Height);
            eastIndices = east;
            westIndices = hemispheres > 1 ? west : east;
            return true;
        }
        finally
        {
            if (memory != System.IntPtr.Zero)
                Marshal.FreeHGlobal(memory);
        }
    }

    // One day frame from SKY<sky>.DAT into the shared buffers, as the pack record holds it (rows bottom-up, rows from 220 up zero)
    static bool ReadDay(int sky, int frame)
    {
        if (sky != daySky)
        {
            if (dayFd >= 0)
                sceIoClose(dayFd);
            daySky = sky;
            string arena2 = DaggerfallWorkshop.DaggerfallUnity.Instance.Arena2Path;
            dayFd = string.IsNullOrEmpty(arena2) ? -1 : sceIoOpen(Path.Combine(arena2, DaggerfallConnect.Arena2.SkyFile.IndexToFileName(sky)), 1, 0);
            if (dayFd < 0 && missed.Add((uint)sky << 8))
                Debug.LogFormat("VITANATIVE sky file {0} not readable ({1:x8}): baked frames if the pack has them", sky, dayFd);
        }
        if (dayFd < 0 || frame >= 32)
            return false;
        if (dayBuffer == System.IntPtr.Zero)
            dayBuffer = Marshal.AllocHGlobal(768 + 2 * FrameBytes);
        System.IntPtr frames = new System.IntPtr(dayBuffer.ToInt64() + 768);
        if (sceIoPread(dayFd, dayBuffer, 768, 776 * frame + 8) != 768 ||
            sceIoPread(dayFd, frames, FrameBytes, ImageData + (long)FrameBytes * frame) != FrameBytes ||
            sceIoPread(dayFd, new System.IntPtr(frames.ToInt64() + FrameBytes), FrameBytes, ImageData + (long)FrameBytes * (32 + frame)) != FrameBytes)
            return false;
        for (int i = 0; i < 256; i++)
            colours[i] = new Color32(Marshal.ReadByte(dayBuffer, i * 3), Marshal.ReadByte(dayBuffer, i * 3 + 1), Marshal.ReadByte(dayBuffer, i * 3 + 2), 255);
        for (int y = 0; y < DayHeight; y++)
        {
            Marshal.Copy(new System.IntPtr(frames.ToInt64() + y * Width), east, (DayHeight - 1 - y) * Width, Width);
            Marshal.Copy(new System.IntPtr(frames.ToInt64() + FrameBytes + y * Width), west, (DayHeight - 1 - y) * Width, Width);
        }
        System.Array.Clear(east, FrameBytes, Width * Height - FrameBytes);
        System.Array.Clear(west, FrameBytes, Width * Height - FrameBytes);
        return true;
    }

    /// <summary>Bake (editor): one record from source bitmaps (rows top-down, as SkyFile/ImgFile give them).</summary>
    public static void Save(uint key, byte[] rgb, int width, int height, params byte[][] hemispheres)
    {
        var record = new byte[DataOffset + hemispheres.Length * Width * Height];
        foreach (int[] v in new[] { new[] { 0, Magic }, new[] { 4, (int)key }, new[] { 8, height }, new[] { 12, hemispheres.Length } })
            System.BitConverter.GetBytes(v[1]).CopyTo(record, v[0]);
        System.Array.Copy(rgb, 0, record, 64, 768);
        for (int h = 0; h < hemispheres.Length; h++)
            for (int y = 0; y < height; y++)
                System.Array.Copy(hemispheres[h], y * width, record, DataOffset + h * Width * Height + (height - 1 - y) * Width, width);
        BakeSink(key, record);
    }
}
#endif
