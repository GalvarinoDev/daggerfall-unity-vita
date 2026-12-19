// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Baked TEXTURE.### files for the CPU-side readers. textures.pak (VitaWorldTextures) holds what world materials
// upload; everything else that opens a TextureFile (item icons and paper-doll pieces through ImageReader, mobile NPCs, billboard sizes,
// atlas pieces on a miss) still parsed the 1996 file: record headers, RLE rows, solid colour archives. Assets/Editor/Vita/
// VitaTextureFileBaker.cs runs DFU's own TextureFile on the PC into StreamingAssets/VitaNative/texfiles.pak ("VTXF", VitaPack layout, LZ4
// by vita/tools/lz4pack.py): per archive a header record (HeaderKey: per image record offset, size, scale, frame count) and per image record
// one record with all its frames' index bytes (Key), so TextureFile.Load reads only the headers and each record is one read when first used.
// Miss: "VITANATIVE miss texfile <archive>", the file is parsed as upstream.
// Native reader first (vita/plugins/vitatex, the C translation of TextureFile in vita/nativereaders/dftexture.c): the first start copies
// the player's TEXTURE files into UserData/arena2tex.bin behind the boot splash (MergeAtBoot), and records are read from there, so
// texfiles.pak needn't ship. The pack is the fallback when that file isn't there.
#if UNITY_PSP2
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;
using DaggerfallConnect;

public static class VitaTextureFiles
{
    public const int PackMagic = 0x46585456;    // "VTXF"
    const int Magic = 0x52585456;               // "VTXR", each record
    public const int HeaderFields = 7;          // offset x, y, width, height, scale x, y, frame count

    public static System.Action<uint, byte[]> BakeSink;     // VitaTextureFileBaker

    static VitaPack pack;
    static readonly Dictionary<int, short[]> headers = new Dictionary<int, short[]>();     // null = not baked
    static readonly Dictionary<int, int[]> spans = new Dictionary<int, int[]>();           // native: per record position, span start, end

#if !UNITY_EDITOR
    [DllImport("VitaTex")] static extern int VitaTex_MergeBegin(byte[] arena2, byte[] path);
    [DllImport("VitaTex")] static extern int VitaTex_MergeStep();
    [DllImport("VitaTex")] static extern int VitaTex_MergeEnd(int keep);
    [DllImport("VitaTex")] static extern void VitaTex_MergeTimes(int[] ms);
    [DllImport("VitaTex")] static extern void VitaTex_ModelCache(int bytes, int models);
    [DllImport("VitaTex")] static extern void VitaTex_WorldStage(int on);
    [DllImport("VitaTex")] static extern void VitaTex_MergeOpeners(int count);
    [DllImport("VitaTex")] static extern int VitaTex_ModelsPreload();
    [DllImport("VitaTex")] static extern int VitaTex_Open(byte[] path);
    [DllImport("VitaTex")] static extern int VitaTex_Entries(int archive, System.IntPtr entries, int max);
    [DllImport("VitaTex")] static extern int VitaTex_Frames(int archive, int record, int position, int spanStart, int spanEnd, System.IntPtr frames, int capacity);
    [DllImport("VitaTex")] static extern int VitaTex_World(int archive, int record, int frame, int position, int spanStart, int spanEnd, short[] header, byte[] rgb, System.IntPtr output, int capacity);
    [DllImport("VitaTex")] static extern int VitaTex_ModelsOpen(byte[] path, int count, int[] offsets, int[] lengths, byte[] data);
    [DllImport("VitaTex")] static extern int VitaTex_Model(uint id, System.IntPtr output, int capacity);
    [DllImport("VitaTex")] static extern int VitaTex_Block(int rdb, int[] input, int count);
    [DllImport("VitaTex")] static extern int VitaTex_BlockCopy(byte[] output, int capacity);
    [DllImport("VitaTex")] static extern int VitaTex_BlockModel(uint id, System.IntPtr record, int length);
    [DllImport("VitaTex")] static extern void VitaTex_BlockModelsFree();
    [DllImport("VitaTex")] static extern int VitaTex_BlockData(byte[] path, byte[] name, int index, int position, int length, out System.IntPtr result);
    [DllImport("VitaTex")] static extern void VitaTex_BlockDataFree();
    [DllImport("VitaTex")] static extern int VitaTex_Location(byte[] path, int namesPos, int pPos, int pLength, int dPos, int dLength, int location, byte[] name, byte[] regionName, uint key, out System.IntPtr result);
    [DllImport("VitaTex")] static extern void VitaTex_LocationFree();
    [DllImport("VitaTex")] static extern int VitaTex_Image(byte[] path, byte[] name, out System.IntPtr result);
    [DllImport("VitaTex")] static extern void VitaTex_ImageFree();
    [DllImport("VitaTex")] static extern int VitaTex_Weapon(byte[] path, byte[] name, int[] frames, int maxFrames, out int width, out int height, out System.IntPtr atlas);
    [DllImport("VitaTex")] static extern void VitaTex_WeaponFree();
    [DllImport("VitaTex")] static extern int VitaTex_Tileset(int archive, byte[] rgb, System.IntPtr output, int capacity);
    [DllImport("VitaTex")] static extern int VitaTex_Atlas(int archive, int empty, uint key, byte[] emissive, int alphaIndex, int border, int pad, int maxSize, int shrink, int mips, byte[] rgb, System.IntPtr output, int capacity);
#else
    static int VitaTex_MergeBegin(byte[] arena2, byte[] path) { return -1; }
    static int VitaTex_MergeStep() { return -1; }
    static int VitaTex_MergeEnd(int keep) { return -1; }
    static void VitaTex_MergeTimes(int[] ms) { }
    static void VitaTex_ModelCache(int bytes, int models) { }
    static void VitaTex_WorldStage(int on) { }
    static void VitaTex_MergeOpeners(int count) { }
    static int VitaTex_ModelsPreload() { return 0; }
    static int VitaTex_Open(byte[] path) { return -1; }
    static int VitaTex_Entries(int archive, System.IntPtr entries, int max) { return -1; }
    static int VitaTex_Frames(int archive, int record, int position, int spanStart, int spanEnd, System.IntPtr frames, int capacity) { return -1; }
    static int VitaTex_World(int archive, int record, int frame, int position, int spanStart, int spanEnd, short[] header, byte[] rgb, System.IntPtr output, int capacity) { return -1; }
    static int VitaTex_ModelsOpen(byte[] path, int count, int[] offsets, int[] lengths, byte[] data) { return -1; }
    static int VitaTex_Model(uint id, System.IntPtr output, int capacity) { return -1; }
    static int VitaTex_Block(int rdb, int[] input, int count) { return -1; }
    static int VitaTex_BlockCopy(byte[] output, int capacity) { return -1; }
    static int VitaTex_BlockModel(uint id, System.IntPtr record, int length) { return -1; }
    static void VitaTex_BlockModelsFree() { }
    static int VitaTex_BlockData(byte[] path, byte[] name, int index, int position, int length, out System.IntPtr result) { result = System.IntPtr.Zero; return -1; }
    static void VitaTex_BlockDataFree() { }
    static int VitaTex_Location(byte[] path, int namesPos, int pPos, int pLength, int dPos, int dLength, int location, byte[] name, byte[] regionName, uint key, out System.IntPtr result) { result = System.IntPtr.Zero; return -1; }
    static void VitaTex_LocationFree() { }
    static int VitaTex_Image(byte[] path, byte[] name, out System.IntPtr result) { result = System.IntPtr.Zero; return -1; }
    static void VitaTex_ImageFree() { }
    static int VitaTex_Weapon(byte[] path, byte[] name, int[] frames, int maxFrames, out int width, out int height, out System.IntPtr atlas) { width = height = 0; atlas = System.IntPtr.Zero; return -1; }
    static void VitaTex_WeaponFree() { }
    static int VitaTex_Tileset(int archive, byte[] rgb, System.IntPtr output, int capacity) { return -1; }
    static int VitaTex_Atlas(int archive, int empty, uint key, byte[] emissive, int alphaIndex, int border, int pad, int maxSize, int shrink, int mips, byte[] rgb, System.IntPtr output, int capacity) { return -1; }
#endif
    const int EntryBytes = 28, MaxRecords = 4096, Archives = 512;
    static int native;          // 0 = not opened yet, 1 = reading arena2tex.bin, -1 = not there
    public static float MergeProgress = -1;     // 0-1 while the first start merges (VitaBootSplash draws it)

    static string MergedPath
    {
        get { return Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "arena2tex.bin"); }
    }

    static string Arena2
    {
        get { return DaggerfallUnityApplication.PersistentDataPath.Replace("/UserData", "") + "/arena2"; }
    }

    static byte[] Ascii(string s) { return System.Text.Encoding.ASCII.GetBytes(s + "\0"); }

#if VITA_PROBES
    // Test builds: time spent in the plugin per kind (atlas and model: the size call only) and reading VitaRecordCache ("cached"), one VITATEXTIME line per load
    // (VitaLoadingWindow.OnPop). Block builds may run on VitaBlockBake's town thread, so the lock.
    static readonly string[] probeNames = { "header", "frames", "tileset", "world", "atlas", "block", "model", "blockdata", "location", "image", "weapon", "cached" };
    static readonly long[] probeTicks = new long[12];
    static readonly int[] probeCalls = new int[12];
    static readonly System.Diagnostics.Stopwatch probeWatch = System.Diagnostics.Stopwatch.StartNew();

    static long ProbeNow() { return probeWatch.ElapsedTicks; }

    static void ProbeAdd(int kind, long start)
    {
        lock (probeTicks)
        {
            probeTicks[kind] += probeWatch.ElapsedTicks - start;
            probeCalls[kind]++;
        }
    }

    public static string ProbeLine()
    {
        var sb = new System.Text.StringBuilder("VITATEXTIME");
        lock (probeTicks)
        {
            double total = 0;
            for (int i = 0; i < probeTicks.Length; i++)
            {
                double ms = probeTicks[i] * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                total += ms;
                if (probeCalls[i] > 0)
                    sb.AppendFormat(" {0} {1}/{2:F0}", probeNames[i], probeCalls[i], ms);
                probeTicks[i] = 0;
                probeCalls[i] = 0;
            }
            sb.AppendFormat(" total {0:F0} ms", total);
        }
        return sb.ToString();
    }
#endif

    /// <summary>arena2tex.bin is there (the merge is done): the native readers can make records.</summary>
    public static bool Ready
    {
        get { return Native(); }
    }

    /// <summary>First-start install, on the main thread before its world worker starts: ART_PAL.COL (Unity paths) read here.</summary>
    public static void PrepareThreads()
    {
        WorldPalette();
    }

    /// <summary>ARCH3D.BSA opened for the model readers (main thread, before the install's workers use it).</summary>
    public static bool OpenModels()
    {
        return ModelsOpen();
    }

    /// <summary>The install's world records: each archive read once and each record's frames decoded once (the plugin's staged
    /// path); off = the per-call path play uses.</summary>
    public static void WorldStage(bool on)
    {
        VitaTex_WorldStage(on ? 1 : 0);
    }

    /// <summary>A load in play (VitaLoadingWindow): each TEXTURE archive it uses read once and kept until the load ends (the plugin's
    /// HELD_MAX), and a bigger raw model cache. Off frees both.</summary>
    public static void LoadStage(bool on)
    {
        VitaTex_WorldStage(on ? 2 : 0);
        VitaTex_ModelCache(on ? 8 << 20 : IdleModelBytes, on ? 4096 : IdleModels);
    }

    const int IdleModelBytes = 512 << 10, IdleModels = 256;     // between loads: what a town block or two use (~12 models each)

    /// <summary>The plugin's raw ARCH3D record cache: the install sets room for every model (its block step then reads none again),
    /// play puts back the small one (IdleModelBytes).</summary>
    public static void ModelCache(bool wholeFile)
    {
        if (wholeFile)
            VitaTex_ModelCache(28 << 20, 12000);    // ARCH3D.BSA is 26.5 MB, 10,237 models
        else
            VitaTex_ModelCache(IdleModelBytes, IdleModels);
    }

    static volatile bool merging;       // MergeInstall: the plugin answers from the archive just merged, the merged file isn't open yet

    static bool Native()
    {
        if (merging)
            return true;
        if (native == 0)
            native = VitaTex_Open(Ascii(MergedPath)) > 0 ? 1 : -1;
        return native > 0;
    }

    /// <summary>The first-start install's merge (its world worker's thread, staging on): as MergeAtBoot, but each archive's records are
    /// made right after it is merged (made(archive)), from its bytes in memory, while a helper thread waits for the next files. Cold, the
    /// merge is ~60 s of waiting for directory lookups with the CPU idle. False: no ARENA2 here yet or a write error.</summary>
    public static bool MergeInstall(System.Action<int> made)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        VitaTex_MergeOpeners(MergeOpeners(1));
        if (VitaTex_MergeBegin(Ascii(Arena2), Ascii(MergedPath)) < 0)
        {
            Debug.Log("VITATEX merge: can't write " + MergedPath);
            return false;
        }
        merging = true;
        int done = 0;
        for (int archive = 0; archive < Archives && done >= 0 && done == archive; archive++)
        {
            done = VitaTex_MergeStep();
            if (done == archive + 1)
                made(archive);
        }
        var times = new int[4];
        VitaTex_MergeTimes(times);
        int merged = VitaTex_MergeEnd(done == Archives ? 1 : 0);
        native = 0;
        merging = false;
        Debug.LogFormat("VITATEX merge with world textures: {0} archives in {1:F1} s{2} (waiting for files {3:F1} s, parse {4:F1} s, writes {5:F1} s)",
            merged, watch.Elapsed.TotalSeconds, done < 0 ? " (write error)" : "", times[0] / 1000f, times[1] / 1000f, times[2] / 1000f);
        return merged > 0 && Native();
    }

    /// <summary>The install's models and blocks: all of ARCH3D.BSA read at once, after which the plugin's model readers share no changing
    /// state (models and blocks on two threads). False: not possible, one after the other then.</summary>
    public static bool PreloadModels()
    {
        return VitaTex_ModelsPreload() == 1;
    }

    // Helper threads reading TEXTURE files ahead of the merge ("mergeopeners=N" in test builds)
    static int MergeOpeners(int otherwise)
    {
#if VITA_PROBES && !UNITY_EDITOR
        try
        {
            string words = File.ReadAllText(Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "autopilot.txt"));
            int at = words.IndexOf("mergeopeners=");
            if (at >= 0)
                return words[at + 13] - '0';
        }
        catch (IOException) { }
#endif
        return otherwise;
    }

    /// <summary>VitaBootSplash, before the startup scene: copies the TEXTURE files once (archives for 250 ms per frame, the boot
    /// music keeps playing; one archive per frame left the merge waiting on the splash most of the time). Nothing to do when arena2tex.bin is there; without ARENA2 (setup not done) it tries again next start.</summary>
    public static IEnumerator MergeAtBoot()
    {
        if (Native())
            yield break;
        // ARENA2 where SettingsManager puts it by default (MyDaggerfallPath); another folder: no merge, the pack/upstream path reads it
        string arena2 = Arena2;
        VitaTex_MergeOpeners(MergeOpeners(0));
        float start = Time.realtimeSinceStartup;
        if (VitaTex_MergeBegin(Ascii(arena2), Ascii(MergedPath)) < 0)
        {
            Debug.Log("VITATEX merge: can't write " + MergedPath);
            yield break;
        }
        int done = 0;
        while (done >= 0 && done < Archives)
        {
            float sliceEnd = Time.realtimeSinceStartup + 0.25f;
            while (done >= 0 && done < Archives && Time.realtimeSinceStartup < sliceEnd)
                done = VitaTex_MergeStep();
            MergeProgress = done / (float)Archives;
#if !UNITY_EDITOR
            UnityEngine.PSVita.Utility.PowerTick(UnityEngine.PSVita.Utility.PowerTickType.Default);
#endif
            yield return null;
        }
        var times = new int[4];
        VitaTex_MergeTimes(times);
        int merged = VitaTex_MergeEnd(done == Archives ? 1 : 0);
        MergeProgress = -1;
        native = 0;
        Debug.LogFormat("VITATEX merge: {0} archives in {1:F1} s{2} (opens + reads {3:F1} s, parse {4:F1} s, writes {5:F1} s)", merged,
            Time.realtimeSinceStartup - start, done < 0 ? " (write error)" : "", times[0] / 1000f, times[1] / 1000f, times[2] / 1000f);
    }

    // An archive's headers and spans from arena2tex.bin, or null
    static short[] NativeHeader(int archive)
    {
        System.IntPtr entries = Marshal.AllocHGlobal(MaxRecords * EntryBytes);
        try
        {
#if VITA_PROBES
            long probeStart = ProbeNow();
#endif
            int count = VitaTex_Entries(archive, entries, MaxRecords);
#if VITA_PROBES
            ProbeAdd(0, probeStart);
#endif
            if (count < 0)
                return null;
            var header = new short[count * HeaderFields];
            var span = new int[count * 3];
            for (int r = 0; r < count; r++)
            {
                for (int i = 0; i < HeaderFields; i++)
                    header[r * HeaderFields + i] = Marshal.ReadInt16(entries, r * EntryBytes + i * 2);
                for (int i = 0; i < 3; i++)
                    span[r * 3 + i] = Marshal.ReadInt32(entries, r * EntryBytes + 16 + i * 4);
            }
            spans[archive] = span;
            return header;
        }
        finally
        {
            Marshal.FreeHGlobal(entries);
        }
    }

    // One record's frames from arena2tex.bin, in the pack record's layout so ParseFrames reads both
    static DFBitmap[] NativeFrames(int archive, int record, short[] header, int[] span, DFPalette palette)
    {
        int h = record * HeaderFields, count = header[h + 6];
        int capacity = (8 + header[h + 2] * header[h + 3]) * count;
        System.IntPtr data = Marshal.AllocHGlobal(12 + capacity);
        try
        {
#if VITA_PROBES
            long probeStart = ProbeNow();
#endif
            int got = VitaTex_Frames(archive, record, span[record * 3], span[record * 3 + 1], span[record * 3 + 2], new System.IntPtr(data.ToInt64() + 12), capacity);
#if VITA_PROBES
            ProbeAdd(1, probeStart);
#endif
            if (got < 0)
                return null;
            Marshal.WriteInt32(data, 8, count);
            return ParseFrames(data, 12 + got, palette);
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    static byte[] worldPalette;     // ART_PAL.COL of the merged files, as VitaWorldTextures.SavePalette writes it
    static readonly short[] worldHeader = new short[HeaderFields];

    static void WorldPalette()
    {
        if (worldPalette != null)
            return;
        var palette = new DFPalette(Path.Combine(Arena2, "ART_PAL.COL"));
        worldPalette = new byte[768];
        for (int i = 0; i < 256; i++)
        {
            worldPalette[i * 3] = palette.GetRed(i);
            worldPalette[i * 3 + 1] = palette.GetGreen(i);
            worldPalette[i * 3 + 2] = palette.GetBlue(i);
        }
    }

    /// <summary>textures.pak's terrain tileset record of a ground archive (TilesetFlag), made from arena2tex.bin (dfw_tileset), as WorldRecord.</summary>
    public static bool TilesetRecord(int archive, out System.IntPtr memory, out int length)
    {
        uint cacheKey = VitaWorldTextures.TilesetFlag | (uint)archive;
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.World.Read(cacheKey, out memory, out length))
        {
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return true;
        }
        if (!TilesetRecordUncached(archive, out memory, out length))
            return false;
        VitaRecordCache.World.Write(cacheKey, memory, length);
        return true;
    }

    /// <summary>TilesetRecord made by the plugin, without the card cache.</summary>
    public static bool TilesetRecordUncached(int archive, out System.IntPtr memory, out int length)
    {
        const int Bytes = 512 + 5592405 + 4;    // DFW_TILESET_BYTES
        memory = System.IntPtr.Zero;
        length = 0;
        if (!Native())
            return false;
        WorldPalette();
        memory = Marshal.AllocHGlobal(Bytes);
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        length = VitaTex_Tileset(archive, worldPalette, memory, Bytes);
#if VITA_PROBES
        ProbeAdd(2, probeStart);
#endif
        if (length >= 0)
            return true;
        Marshal.FreeHGlobal(memory);
        memory = System.IntPtr.Zero;
        if (Missed(VitaWorldTextures.TilesetFlag | (uint)archive))
            Debug.LogFormat("VITATEX tileset {0} not readable ({1})", archive, length);
        length = 0;
        return false;
    }

    /// <summary>
    /// textures.pak's record of (archive, record, frame), made from arena2tex.bin by the C translation of GetTexture2D's palette path and
    /// VitaWorldTextures.Save (vita/nativereaders/dfworldtex.c, byte-compared with the baked pack by worldcheck.sh). memory holds the
    /// record (Marshal.FreeHGlobal it) when true; false when there is no merged file or the record can't be made.
    /// </summary>
    public static bool WorldRecord(int archive, int record, int frame, out System.IntPtr memory, out int length)
    {
        uint cacheKey = VitaWorldTextures.Key(archive, record, frame);
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.World.Read(cacheKey, out memory, out length))
        {
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return true;
        }
        if (!WorldRecordUncached(archive, record, frame, out memory, out length))
            return false;
        VitaRecordCache.World.Write(cacheKey, memory, length);
        return true;
    }

    /// <summary>WorldRecord made by the plugin, without the card cache.</summary>
    public static bool WorldRecordUncached(int archive, int record, int frame, out System.IntPtr memory, out int length)
    {
        memory = System.IntPtr.Zero;
        length = 0;
        short[] header;
        int[] span;
        if (!Native() || (header = Header(archive)) == null || !spans.TryGetValue(archive, out span) || record >= span.Length / 3)
            return false;
        WorldPalette();
        System.Array.Copy(header, record * HeaderFields, worldHeader, 0, HeaderFields);
        // dfw_capacity for the header's size; a frame of another size (solid colour archives) answers with the room it needs
        int potW = Mathf.NextPowerOfTwo(worldHeader[2]), potH = Mathf.NextPowerOfTwo(worldHeader[3]);
        int capacity = 2 * potW * potH + 2 * worldHeader[2] * worldHeader[3] + 1156;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            memory = Marshal.AllocHGlobal(capacity);
#if VITA_PROBES
            long probeStart = ProbeNow();
#endif
            length = VitaTex_World(archive, record, frame, span[record * 3], span[record * 3 + 1], span[record * 3 + 2], worldHeader, worldPalette,
                memory, capacity);
#if VITA_PROBES
            ProbeAdd(3, probeStart);
#endif
            if (length >= 0)
                return true;
            Marshal.FreeHGlobal(memory);
            memory = System.IntPtr.Zero;
            if (length > -1024)
                break;
            capacity = -length;
        }
        if (Missed(VitaWorldTextures.Key(archive, record, frame) | 0x80000000))
            Debug.LogFormat("VITATEX world texture {0} {1} {2} not readable ({3})", archive, record, frame, length);
        length = 0;
        return false;
    }

    /// <summary>
    /// atlas.pak's record (VitaAtlasCache) of an archive's palette sprite atlas, made from arena2tex.bin by the C translation of
    /// TryPackAtlasOnCpu (dfw_atlas, byte-compared by worldcheck.sh). emissive = IsEmissive per record (header null: the archive is one of
    /// TextureFile's unsupported files, no records). memory: Marshal.FreeHGlobal it when true.
    /// </summary>
    public static bool AtlasRecord(int archive, uint key, byte[] emissive, bool empty, DaggerfallWorkshop.GetTextureSettings settings, bool mips, out System.IntPtr memory, out int length)
    {
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.Atlas.Read(key, out memory, out length))
        {
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return true;
        }
        if (!Native())
            return false;
        WorldPalette();
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        int need = VitaTex_Atlas(archive, empty ? 1 : 0, key, emissive, settings.alphaIndex, settings.borderSize, settings.atlasPadding,
            settings.atlasMaxSize, settings.atlasShrinkUVs, mips ? 1 : 0, worldPalette, System.IntPtr.Zero, 0);
#if VITA_PROBES
        ProbeAdd(4, probeStart);
#endif
        if (need > 0)
        {
            memory = Marshal.AllocHGlobal(need);
            length = VitaTex_Atlas(archive, empty ? 1 : 0, key, emissive, settings.alphaIndex, settings.borderSize, settings.atlasPadding,
                settings.atlasMaxSize, settings.atlasShrinkUVs, mips ? 1 : 0, worldPalette, memory, need);
            if (length > 0)
            {
                VitaRecordCache.Atlas.Write(key, memory, length);
                return true;
            }
            Marshal.FreeHGlobal(memory);
            memory = System.IntPtr.Zero;
        }
        if (Missed(key))
            Debug.LogFormat("VITATEX atlas {0} {1:x8} not readable ({2} {3})", archive, key, need, length);
        length = 0;
        return false;
    }

    static int models;          // 0 = not opened yet, > 0 = ARCH3D.BSA open, < 0 = not there

    // ARCH3D.BSA opened in the plugin once: its directory and Arch3dPatch (as BsaFile applies it to each record) are kept there
    static bool ModelsOpen()
    {
        if (models == 0)
        {
            models = -1;
            if (Native())
            {
                var patch = DaggerfallConnect.Arena2.Arch3dPatch.patch;
                var offsets = new int[patch.Count];
                var lengths = new int[patch.Count];
                var bytes = new List<byte>();
                for (int i = 0; i < patch.Count; i++)
                {
                    offsets[i] = patch[i].offset;
                    lengths[i] = patch[i].data.Length;
                    bytes.AddRange(patch[i].data);
                }
                models = VitaTex_ModelsOpen(Ascii(Arena2 + "/" + DaggerfallConnect.Arena2.Arch3dFile.Filename), patch.Count, offsets, lengths, bytes.ToArray());
                if (models <= 0)
                    Debug.LogFormat("VITATEX models: ARCH3D.BSA not readable ({0})", models);
            }
        }
        return models > 0;
    }

    /// <summary>A model record for the next BlockRecord call to use instead of ARCH3D's (mod models); record stays valid until then.</summary>
    public static bool BlockModel(uint id, System.IntPtr record, int length)
    {
        return VitaTex_BlockModel(id, record, length) == 0;
    }

    /// <summary>The plugin forgets the BlockModel records (their memory is about to be freed, block made or not).</summary>
    public static void BlockModelsFree()
    {
        VitaTex_BlockModelsFree();
    }

    static int blockData;      // 0 = not tried, -1 = BLOCKS.BSA not readable here

    /// <summary>
    /// blockdata.pak's record of a BLOCKS.BSA record (VitaBlockData layout), parsed from the player's BLOCKS.BSA by the C translation
    /// of BlocksFile.LoadBlock (vita/nativereaders/dfblockdata.c, byte-compared by blockdatacheck.sh). The record stays valid until
    /// BlockDataFree. False: not made here (the caller reads it its own way).
    /// </summary>
    public static bool BlockData(string name, int index, long position, int length, out System.IntPtr record, out int recordLength)
    {
        record = System.IntPtr.Zero;
        recordLength = 0;
        uint cacheKey = VitaPack.NameKey(name);
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.BlockData.Read(cacheKey, out cachedBlockData, out recordLength))
        {
            record = cachedBlockData;
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return true;
        }
        if (blockData < 0)
            return false;
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        recordLength = VitaTex_BlockData(Ascii(Arena2 + "/" + DaggerfallConnect.Arena2.BlocksFile.Filename), Ascii(name), index, (int)position, length, out record);
#if VITA_PROBES
        ProbeAdd(7, probeStart);
#endif
        if (recordLength < 0)
        {
            Debug.LogFormat("VITATEX blockdata: BLOCKS.BSA not readable ({0})", recordLength);
            blockData = -1;
        }
        if (recordLength > 0)
            VitaRecordCache.BlockData.Write(cacheKey, record, recordLength);
        return recordLength > 0;
    }

    static int locations;      // 0 = not tried, -1 = MAPS.BSA not readable here

    /// <summary>
    /// maps.pak's record of a classic location (VitaMaps layout), parsed from the player's MAPS.BSA by the C translation of
    /// MapsFile.ReadMapPItem/ReadMapDItem (vita/nativereaders/dfmap.c, byte-compared by mapcheck.sh; Climate, MapTableData and Politic
    /// left zero, ReadLocation sets them). Only the location's own bytes are read. Valid until LocationFree; false: not made here.
    /// </summary>
    public static bool Location(int namesPos, int pPos, int pLength, int dPos, int dLength, int location, string name, string regionName,
        uint key, out System.IntPtr record, out int recordLength)
    {
        record = System.IntPtr.Zero;
        recordLength = 0;
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.Location.Read(key, out cachedLocation, out recordLength))
        {
            record = cachedLocation;
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return true;
        }
        if (locations < 0)
            return false;
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        recordLength = VitaTex_Location(Ascii(Arena2 + "/" + DaggerfallConnect.Arena2.MapsFile.Filename), namesPos, pPos, pLength, dPos, dLength,
            location, System.Text.Encoding.UTF8.GetBytes(name + "\0"), System.Text.Encoding.UTF8.GetBytes(regionName + "\0"), key, out record);
#if VITA_PROBES
        ProbeAdd(8, probeStart);
#endif
        if (recordLength < 0)
        {
            Debug.LogFormat("VITATEX locations: MAPS.BSA not readable ({0})", recordLength);
            locations = -1;
        }
        if (recordLength > 0)
            VitaRecordCache.Location.Write(key, record, recordLength);
        return recordLength > 0;
    }

    /// <summary>
    /// images.pak's record of an ARENA2 IMG, CIF or RCI file (VitaImages layout), parsed from the player's file by the C translation of
    /// ImgFile/CifRciFile (vita/nativereaders/dfimage.c, byte-compared by imagecheck.sh). Valid until ImageFree; false: not made here.
    /// </summary>
    public static bool Image(string name, out System.IntPtr record, out int recordLength)
    {
        string upper = name.ToUpperInvariant();
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        recordLength = VitaTex_Image(Ascii(Arena2 + "/" + upper), Ascii(upper), out record);
#if VITA_PROBES
        ProbeAdd(9, probeStart);
#endif
        return recordLength > 0;
    }

    /// <summary>
    /// weapons.pak's entry for a WEAPON*.CIF: atlas index bytes (rows bottom-up), size and frame rects (x, y, w, h), made from the player's
    /// file by vita/nativereaders/dfweapon.c (VitaWeaponBaker's packing, byte-compared by weaponcheck.sh). Null: not made here.
    /// </summary>
    public static byte[] WeaponAtlas(string name, int frameCount, out int width, out int height, out int[] frames)
    {
        string upper = name.ToUpperInvariant();
        frames = new int[frameCount * 4];
        System.IntPtr atlas;
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        int count = VitaTex_Weapon(Ascii(Arena2 + "/" + upper), Ascii(upper), frames, frameCount, out width, out height, out atlas);
#if VITA_PROBES
        ProbeAdd(10, probeStart);
#endif
        if (count <= 0)
            return null;
        try
        {
            if (count != frameCount)
                return null;
            var data = new byte[width * height];
            Marshal.Copy(atlas, data, 0, data.Length);
            return data;
        }
        finally
        {
            VitaTex_WeaponFree();
        }
    }

    public static void ImageFree()
    {
        VitaTex_ImageFree();
    }

    // A cache hit's record (VitaRecordCache memory) instead of the plugin's, freed by the matching Free
    static System.IntPtr cachedLocation, cachedBlockData;

    public static void LocationFree()
    {
        if (cachedLocation != System.IntPtr.Zero)
        {
            Marshal.FreeHGlobal(cachedLocation);
            cachedLocation = System.IntPtr.Zero;
        }
        else if (locations >= 0)
            VitaTex_LocationFree();
    }

    public static void BlockDataFree()
    {
        if (cachedBlockData != System.IntPtr.Zero)
        {
            Marshal.FreeHGlobal(cachedBlockData);
            cachedBlockData = System.IntPtr.Zero;
        }
        else if (blockData >= 0)
            VitaTex_BlockDataFree();
    }

    /// <summary>
    /// blocks.pak's record of a block (VitaBlockBake layout) into buffer (grown when short), made from ARCH3D.BSA by the C translation
    /// of RMBLayout.AddModels/AddProps or RDBLayout.AddModels + ModelCombiner (vita/nativereaders/dfblock.c, compared by blockcheck.sh).
    /// input: dfblock.h's layout (dfb_rdb's when rdb). Returns the record's length, or 0 when it can't be made here (the caller then takes DFU's path).
    /// </summary>
    public static int BlockRecord(bool rdb, int[] input, int count, uint cacheKey, ref byte[] buffer)
    {
        System.IntPtr cached;
        int cachedLength;
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.Block.Read(cacheKey, out cached, out cachedLength))
        {
            if (buffer.Length < cachedLength)
                buffer = new byte[cachedLength];
            Marshal.Copy(cached, buffer, 0, cachedLength);
            Marshal.FreeHGlobal(cached);
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return cachedLength;
        }
        if (!ModelsOpen())
            return 0;
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        int length = VitaTex_Block(rdb ? 1 : 0, input, count);
#if VITA_PROBES
        ProbeAdd(5, probeStart);
#endif
        if (length <= 0)
        {
            if (length != -3)   // -3: a replacement model, expected for some mod blocks
                Debug.LogFormat("VITATEX block not made ({0})", length);
            return 0;
        }
        if (buffer.Length < length)
            buffer = new byte[length];
        length = VitaTex_BlockCopy(buffer, buffer.Length);
        VitaRecordCache.Block.Write(cacheKey, buffer, length);
        return length;
    }

    /// <summary>
    /// models.pak's record of an ARCH3D model (VitaModelPack layout), made from the player's ARCH3D.BSA by the C translation of
    /// Arch3dFile + MeshReader.GetModelData (vita/nativereaders/dfmodel.c, byte-compared by modelcheck.sh). Texture sizes come from
    /// arena2tex.bin, so it needs the merged file. memory: Marshal.FreeHGlobal it when true. False: no model (GetModelData fails for it
    /// too) or not readable here.
    /// </summary>
    public static bool ModelRecord(uint id, out System.IntPtr memory, out int length)
    {
#if VITA_PROBES
        long cacheStart = ProbeNow();
#endif
        if (VitaRecordCache.Model.Read(id, out memory, out length))
        {
#if VITA_PROBES
            ProbeAdd(11, cacheStart);
#endif
            return true;
        }
        if (!ModelsOpen())
            return false;
#if VITA_PROBES
        long probeStart = ProbeNow();
#endif
        int need = VitaTex_Model(id, System.IntPtr.Zero, 0);
#if VITA_PROBES
        ProbeAdd(6, probeStart);
#endif
        if (need > 0)
        {
            memory = Marshal.AllocHGlobal(need);
            length = VitaTex_Model(id, memory, need);
            if (length > 0)
            {
                VitaRecordCache.Model.Write(id, memory, length);
                return true;
            }
            Marshal.FreeHGlobal(memory);
            memory = System.IntPtr.Zero;
        }
        if (need != 0 && Missed(id | 0x40000000))
            Debug.LogFormat("VITATEX model {0} not readable ({1} {2})", id, need, length);
        length = 0;
        return false;
    }

    static readonly HashSet<uint> missed = new HashSet<uint>();

    // True the first time a key misses (logged once); locked: the first-start install makes records on worker threads
    static bool Missed(uint key)
    {
        lock (missed)
            return missed.Add(key);
    }

    public static string PackPath
    {
        get { return Path.Combine(Path.Combine(Application.streamingAssetsPath, "VitaNative"), "texfiles.pak"); }
    }

    public static uint Key(int archive, int record)
    {
        return (uint)(archive << 16 | record);
    }

    public static uint HeaderKey(int archive)
    {
        return (uint)(archive << 16 | 0xFFFF);
    }

    /// <summary>First-start install: the archive's headers from the merged file only (null when the player's ARENA2 has no such
    /// archive: no pack or upstream fallback, nothing cached for it).</summary>
    public static short[] InstallHeader(int archive)
    {
        short[] header;
        if (headers.TryGetValue(archive, out header))
            return header;
        if (!Native() || (header = NativeHeader(archive)) == null)
            return null;
        headers[archive] = header;
        return header;
    }

    /// <summary>The archive's record headers (HeaderFields per record, shared: don't change), or null if it isn't baked.</summary>
    public static short[] Header(int archive)
    {
        short[] header;
        if (!headers.TryGetValue(archive, out header))
        {
            if (Native() && (header = NativeHeader(archive)) != null)
            {
                headers[archive] = header;
                return header;
            }
            uint key = HeaderKey(archive);
            System.IntPtr memory, data;
            int length;
            header = Open(key, out memory, out data, out length) ? ParseHeader(data, length) : null;
            Free(memory);
            if (header == null)
                Miss(key);
            headers[archive] = header;
        }
        return header;
    }

    /// <summary>Fills frames (one image record) with its baked bitmaps; false if the record is missing or damaged.</summary>
    public static bool ReadFrames(int archive, int record, DFBitmap[] frames, DFPalette palette)
    {
        uint key = Key(archive, record);
        DFBitmap[] baked;
        int[] span;
        short[] header;
        if (spans.TryGetValue(archive, out span) && headers.TryGetValue(archive, out header) && record < span.Length / 3)
        {
            baked = NativeFrames(archive, record, header, span, palette);
            if (baked == null || baked.Length != frames.Length)
            {
                if (Missed(key))
                    Debug.LogFormat("VITATEX record {0} {1} not readable", archive, record);
                return false;
            }
            baked.CopyTo(frames, 0);
            return true;
        }
        System.IntPtr memory, data;
        int length;
        baked = Open(key, out memory, out data, out length) ? ParseFrames(data, length, palette) : null;
        Free(memory);
        if (baked == null || baked.Length != frames.Length)
        {
            Miss(key);
            return false;
        }
        baked.CopyTo(frames, 0);
        return true;
    }

    static bool Open(uint key, out System.IntPtr memory, out System.IntPtr data, out int length)
    {
        if (pack == null)
            pack = new VitaPack(PackPath, PackMagic);
        return pack.Read(key, out memory, out data, out length) && length >= 12 && Marshal.ReadInt32(data, 0) == Magic &&
            (uint)Marshal.ReadInt32(data, 4) == key;
    }

    static void Free(System.IntPtr memory)
    {
        if (memory != System.IntPtr.Zero)
            Marshal.FreeHGlobal(memory);
    }

    static void Miss(uint key)
    {
        if (pack.Count > 0 && Missed(key))
            Debug.LogFormat("VITANATIVE miss texfile {0} {1}", key >> 16, (key & 0xFFFF) == 0xFFFF ? "header" : (key & 0xFFFF).ToString());
    }

    /// <summary>A header record as Header decodes it (also VitaTextureFileBaker's check): null if damaged.</summary>
    public static short[] ParseHeader(System.IntPtr data, int length)
    {
        int count = Marshal.ReadInt32(data, 8);
        if (count < 0 || 12 + count * HeaderFields * 2 > length)
            return null;
        var header = new short[count * HeaderFields];
        Marshal.Copy(new System.IntPtr(data.ToInt64() + 12), header, 0, header.Length);
        return header;
    }

    /// <summary>A frames record as ReadFrames decodes it (also VitaTextureFileBaker's check): null if damaged.</summary>
    public static DFBitmap[] ParseFrames(System.IntPtr data, int length, DFPalette palette)
    {
        int count = Marshal.ReadInt32(data, 8), offset = 12;
        if (count < 0 || count > 0xFFFF)
            return null;
        var frames = new DFBitmap[count];
        for (int f = 0; f < count; f++)
        {
            if (offset + 8 > length)
                return null;
            int width = Marshal.ReadInt32(data, offset), height = Marshal.ReadInt32(data, offset + 4);
            if (width < 0 || height < 0 || offset + 8 + width * height > length)
                return null;
            var bitmap = new DFBitmap(width, height);
            bitmap.Palette = palette;
            Marshal.Copy(new System.IntPtr(data.ToInt64() + offset + 8), bitmap.Data, 0, bitmap.Data.Length);
            offset += 8 + bitmap.Data.Length;
            frames[f] = bitmap;
        }
        return frames;
    }

    /// <summary>Bake (editor): an archive's header record.</summary>
    public static void SaveHeader(int archive, short[] header)
    {
        Save(HeaderKey(archive), header.Length / HeaderFields, writer =>
        {
            foreach (short v in header)
                writer.Write(v);
        });
    }

    /// <summary>Bake (editor): one image record's frames.</summary>
    public static void SaveFrames(int archive, int record, DFBitmap[] frames)
    {
        Save(Key(archive, record), frames.Length, writer =>
        {
            foreach (DFBitmap bitmap in frames)
            {
                writer.Write(bitmap.Width);
                writer.Write(bitmap.Height);
                writer.Write(bitmap.Data, 0, bitmap.Width * bitmap.Height);
            }
        });
    }

    static void Save(uint key, int count, System.Action<BinaryWriter> body)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Magic);
            writer.Write(key);
            writer.Write(count);
            body(writer);
            writer.Flush();
            BakeSink(key, stream.ToArray());
        }
    }
}
#endif
