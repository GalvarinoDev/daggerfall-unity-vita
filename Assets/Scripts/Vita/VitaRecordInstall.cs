// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Off (VitaRecordCache.AllKinds): the first start only merges the TEXTURE files.
// First-start install: makes the records the native readers would make during play (VitaTextureFiles) once, into VitaRecordCache, so
// loads read them as they read the packs 0.4.3 shipped (a tour's loads 89.4 s made at runtime, 79.8 s cached; 0.4.3 79.3 s).
// Runs over the boot splash (VitaBootMusic), before the language picker and the launcher. World worker: merges the player's TEXTURE
// files (VitaTextureFiles.MergeInstall) and makes each archive's world textures and tilesets while the next files are waited for, then
// block data. Once the merge is done, a model worker reads ARCH3D.BSA whole and makes every model, and a block worker the RMB blocks at
// the same time. The main thread draws the bar. Nothing else uses the readers meanwhile, and everything that calls Unity is opened on
// the main thread first. (Models and blocks alongside the merge were slower: every card read waits behind the merge's slow lookups.)
// Mod models as if every mod were on (VitaDetModels.InstallThread: packs of its own); a player with some off gets those blocks made
// and cached in play. RMB blocks come from StreamingAssets/VitaNative/blockinputs.bin (VitaBlockBaker.DumpInputs on the PC, all
// mods). Left to play: atlases (need the game running), dungeon blocks, locations (~15k, 18 ms each), sprite archives as world
// textures. Cached records are skipped, so an interrupted install resumes at the next start; the marker file ends it.
#if UNITY_PSP2
using System.Collections;
using System.IO;
using System.Threading;
using UnityEngine;
using DaggerfallConnect;
using DaggerfallConnect.Arena2;

public static class VitaRecordInstall
{
    const int Version = 8;      // a new one installs again (what the install covers changed)
    static readonly int[] TilesetArchives = { 2, 3, 4, 102, 103, 104, 302, 303, 304, 402, 403, 404 };   // the climates' ground archives
    // Sprite archives (people, items, monsters, mobile NPCs): they draw through atlases, not as world textures. The archives of
    // VitaAtlasBaker's mobile/flat lists (recovered from the atlas pack's keys), less those that are also wall sets. 11,211 -> 4,828
    // world records; one of these asked for as a world texture in play is made and cached then.
    static readonly int[] SpriteRanges = { 175, 184, 190, 190, 195, 195, 197, 216, 218, 218, 253, 293, 295, 297, 334, 334, 346, 346,
        357, 357, 375, 399, 451, 457, 475, 490, 500, 511 };

    /// <summary>0-1 while installing, -1 otherwise (VitaBootMusic draws it): the workers' share of the work done.</summary>
    public static float Progress
    {
#if UNITY_EDITOR
        get { return -1; }
#else
        get { return running ? Share() : progress; }
#endif
    }

    static string Marker
    {
        get { return Path.Combine(Path.Combine(Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "VitaCache"), "records"), "installed" + Version); }
    }

    static string Arena2
    {
        get { return DaggerfallUnityApplication.PersistentDataPath.Replace("/UserData", "") + "/arena2"; }
    }

    /// <summary>The install has run to the end (its marker file is there).</summary>
    public static bool Done
    {
        get { return File.Exists(Marker); }
    }

    static bool Sprite(int archive)
    {
        for (int i = 0; i < SpriteRanges.Length; i += 2)
            if (archive >= SpriteRanges[i] && archive <= SpriteRanges[i + 1])
                return true;
        return false;
    }

#if UNITY_EDITOR
    public static IEnumerator Run()
    {
        yield break;
    }

    public static bool Running { get { return false; } }
#else
    static volatile bool running, merged;       // merged: the merged file is there and open
    static float progress = -1;
    static int workers;
    static readonly object gate = new object();

    // Work done per step, in records (read by the main thread for the bar), and what each step made and took
    static int worldArchives, models, blocks, blockData;
    static readonly int[] made = new int[5];
    static readonly double[] seconds = new double[5];
    static string failure;
    static System.Diagnostics.Stopwatch watch;
    static int blockDataCount, modelCount;
    static byte[] dump;
    static BsaFile blockDataFile;

    /// <summary>The workers are still making records.</summary>
    public static bool Running
    {
        get { return running; }
    }

    // Test builds (VITA_PROBES): "stagecheck" runs the staged path's byte check after the install (~25-30 s)
    static bool stageCheck;

    /// <summary>Over the boot splash: the merge if it is still to do, the install, and the bar until they are done. Main thread.</summary>
    public static IEnumerator Run()
    {
        if (!VitaRecordCache.AllKinds)      // the merge alone (VitaTextureFiles.MergeAtBoot)
            yield break;
        if (Done || running || !Directory.Exists(Arena2))
            yield break;
        progress = 0;
        watch = System.Diagnostics.Stopwatch.StartNew();
        VitaRecordCache.ChunkBytes = 4 << 20;     // few big card writes (each write costs ~30 ms however small)
        merged = VitaTextureFiles.Ready;
        bool merge = !merged;
        VitaTextureFiles.PrepareThreads();
        VitaTextureFiles.WorldStage(true);        // each archive read once, each record's frames decoded once
        VitaDetModels.PrepareInstall();
        int length;
        foreach (VitaRecordCache cache in new[] { VitaRecordCache.World, VitaRecordCache.Model, VitaRecordCache.Block, VitaRecordCache.BlockData })
            length = cache.Count;
        var arch3d = new BsaFile(Path.Combine(Arena2, Arch3dFile.Filename), FileUsage.UseDisk, true);
        var ids = new uint[arch3d.Count];
        for (int i = 0; i < ids.Length; i++)
            ids[i] = arch3d.GetRecordId(i);
        modelCount = ids.Length;
        blockDataFile = new BsaFile(Path.Combine(Arena2, BlocksFile.Filename), FileUsage.UseDisk, true);
        blockDataCount = blockDataFile.Count;
        try
        {
            dump = File.ReadAllBytes(Path.Combine(VitaDetModels.Folder, "blockinputs.bin"));
        }
        catch (System.Exception e)
        {
            Debug.Log("VitaRecordInstall: no block inputs: " + e.Message);
        }
#if VITA_PROBES
        try
        {
            stageCheck = File.ReadAllText(Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "autopilot.txt")).Contains("stagecheck");
        }
        catch (System.Exception) { }
#endif
        workers = 2;        // the world worker, and the model worker (which starts the block worker and counts it in)
        running = true;
        new Thread(() => MakeWorld(merge)).Start();
        bool started = false;

        // The bar until the workers are done, ~10 frames a second (redrawing the splash at 60 took time from the workers)
        while (running)
        {
            if (merged && !started)
            {
                started = true;
                VitaTextureFiles.ModelCache(true);      // room for all of ARCH3D.BSA
                VitaTextureFiles.OpenModels();
                new Thread(() => MakeModels(ids)).Start();
            }
            UnityEngine.PSVita.Utility.PowerTick(UnityEngine.PSVita.Utility.PowerTickType.Default);   // no dimming over the wait
            yield return null;
            Thread.Sleep(90);
        }
        progress = -1;
    }

    // Share of the install done, by what each step costs (ms, per record but the world step)
    static float Share()
    {
        // Seconds on hardware, cold: merge with world textures ~65, models ~25, blocks ~45, block data ~12 (the last three overlap)
        const float World = 65000, Model = 2.4f, Block = 20, Data = 9;
        float blockCount = dump == null ? 0 : 2200;
        float total = World + Model * modelCount + Block * blockCount + Data * blockDataCount;
        float done = World * Volatile.Read(ref worldArchives) / 512 + Model * Volatile.Read(ref models) +
            Block * Mathf.Min(blockCount, Volatile.Read(ref blocks)) + Data * Volatile.Read(ref blockData);
        return Mathf.Clamp01(done / total);
    }

    // A worker's end: the last one flushes the cache, frees the install's memory and writes the marker
    static void WorkerDone()
    {
        lock (gate)
        {
            workers--;
            if (workers > 0)
                return;
        }
        VitaRecordCache.FlushAll();
        VitaRecordCache.ChunkBytes = 256 << 10;
        while (VitaRecordCache.Waiting > 0)     // the writer thread's last chunks
            Thread.Sleep(50);
        VitaDetModels.ReleaseInstall();
        VitaTextureFiles.ModelCache(false);
        VitaTextureFiles.WorldStage(false);
#if VITA_PROBES
        if (stageCheck)
            CheckStaged();
#endif
        dump = null;
        string summary = string.Format("{0} tilesets + {1} world textures (with the merge) {5:F1} s, {2} models {6:F1} s, {3} blocks {11:F1} s, {4} block data " +
            "{7:F1} s; {8:F1} s in all{9}; cache: {10}", made[0], made[1], made[2], made[4], made[3], seconds[1], seconds[2], seconds[3],
            watch.Elapsed.TotalSeconds, failure != null ? "; failed: " + failure : "", VitaRecordCache.Stats, seconds[4]);
        Debug.Log("VitaRecordInstall: " + summary);
#if VITA_PROBES
        Debug.Log("VitaRecordInstall plugin time: " + VitaTextureFiles.ProbeLine());
#endif
        if (failure == null)
        {
            try
            {
                File.WriteAllText(Marker, summary);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("VitaRecordInstall: marker not written: " + e.Message);
            }
        }
        running = false;
    }

#if VITA_PROBES
    // Test builds: a sample of the world records the staged path cached, made again on play's per-call path, must be byte-identical
    static void CheckStaged()
    {
        int same = 0, differ = 0, n = 0;
        for (int archive = 0; archive < 512; archive++)
        {
            short[] header = Sprite(archive) ? null : VitaTextureFiles.InstallHeader(archive);
            int records = header == null ? 0 : header.Length / VitaTextureFiles.HeaderFields;
            for (int record = 0; record < records; record++)
            {
                if (n++ % 7 != 0)   // every 7th record, first frame
                    continue;
                uint key = VitaWorldTextures.Key(archive, record, 0);
                System.IntPtr cached, made;
                int cachedLength, madeLength;
                if (!VitaRecordCache.World.Read(key, out cached, out cachedLength))
                    continue;
                bool equal = false;
                if (VitaTextureFiles.WorldRecordUncached(archive, record, 0, out made, out madeLength))
                {
                    equal = madeLength == cachedLength;
                    for (int i = 0; equal && i < madeLength; i++)
                        equal = System.Runtime.InteropServices.Marshal.ReadByte(made, i) == System.Runtime.InteropServices.Marshal.ReadByte(cached, i);
                    System.Runtime.InteropServices.Marshal.FreeHGlobal(made);
                }
                System.Runtime.InteropServices.Marshal.FreeHGlobal(cached);
                if (equal)
                    same++;
                else if (++differ <= 5)
                    Debug.LogFormat("VitaRecordInstall staged check: {0} {1} 0 differs", archive, record);
            }
        }
        foreach (int archive in TilesetArchives)
        {
            System.IntPtr cached, made;
            int cachedLength, madeLength;
            if (!VitaRecordCache.World.Read(VitaWorldTextures.TilesetFlag | (uint)archive, out cached, out cachedLength))
                continue;
            bool equal = false;
            if (VitaTextureFiles.TilesetRecordUncached(archive, out made, out madeLength))
            {
                equal = madeLength == cachedLength;
                for (int i = 0; equal && i < madeLength; i++)
                    equal = System.Runtime.InteropServices.Marshal.ReadByte(made, i) == System.Runtime.InteropServices.Marshal.ReadByte(cached, i);
                System.Runtime.InteropServices.Marshal.FreeHGlobal(made);
            }
            System.Runtime.InteropServices.Marshal.FreeHGlobal(cached);
            if (equal)
                same++;
            else if (++differ <= 5)
                Debug.LogFormat("VitaRecordInstall staged check: tileset {0} differs", archive);
        }
        Debug.LogFormat("VitaRecordInstall staged check: {0} identical, {1} differ (world records + tilesets)", same, differ);
    }
#endif

    // Worker: the merge (when it is still to do) with each archive's tileset and world textures, then block data
    static void MakeWorld(bool merge)
    {
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            if (merge)
                merged = VitaTextureFiles.MergeInstall(MakeArchive);
            else
                for (int archive = 0; archive < 512; archive++)
                    MakeArchive(archive);
            seconds[1] = timer.Elapsed.TotalSeconds;
            if (!merged)
            {
                failure = "merge";
                WorkerDone();       // the model worker never starts
            }
            else
            {
                var step = System.Diagnostics.Stopwatch.StartNew();
                MakeBlockData(blockDataFile);
                seconds[3] = step.Elapsed.TotalSeconds;
            }
        }
        catch (System.Exception e)
        {
            failure = "world/block data: " + e.Message;
            if (!merged)
                WorkerDone();
        }
        WorkerDone();
    }

    // One archive's terrain tileset (ground archives) and, but for the sprite archives, every record and frame as a world texture
    static void MakeArchive(int archive)
    {
        System.IntPtr memory;
        int length;
        if (System.Array.IndexOf(TilesetArchives, archive) >= 0 &&
            !VitaRecordCache.World.Contains(VitaWorldTextures.TilesetFlag | (uint)archive) && VitaTextureFiles.TilesetRecord(archive, out memory, out length))
        {
            System.Runtime.InteropServices.Marshal.FreeHGlobal(memory);
            made[0]++;
        }
        short[] header = Sprite(archive) ? null : VitaTextureFiles.InstallHeader(archive);     // null too: not in this ARENA2
        int records = header == null ? 0 : header.Length / VitaTextureFiles.HeaderFields;
        for (int record = 0; record < records; record++)
            for (int frame = 0; frame < header[record * VitaTextureFiles.HeaderFields + 6]; frame++)
                if (!VitaRecordCache.World.Contains(VitaWorldTextures.Key(archive, record, frame)) &&
                    VitaTextureFiles.WorldRecord(archive, record, frame, out memory, out length))
                {
                    System.Runtime.InteropServices.Marshal.FreeHGlobal(memory);
                    made[1]++;
                }
        Volatile.Write(ref worldArchives, archive + 1);
    }

    // BLOCKS.BSA's block data (its own plugin state), the world worker's last step
    static void MakeBlockData(BsaFile bsa)
    {
        for (int i = 0; i < bsa.Count; i++)
        {
            string name = bsa.GetRecordName(i);
            System.IntPtr record;
            int length;
            if (!VitaRecordCache.BlockData.Contains(VitaPack.NameKey(name)) &&
                VitaTextureFiles.BlockData(name, i, bsa.GetRecordPosition(i), bsa.GetRecordLength(i), out record, out length))
                made[3]++;
            VitaTextureFiles.BlockDataFree();
            Volatile.Write(ref blockData, i + 1);
        }
    }

    // Worker: ARCH3D.BSA read whole, then every model; the block worker runs alongside (after it when the read wasn't possible)
    static void MakeModels(uint[] ids)
    {
        Thread block = null;
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            if (VitaTextureFiles.PreloadModels())
            {
                block = new Thread(MakeBlocks);
                block.Start();
            }
            for (int i = 0; i < ids.Length; i++)
            {
                System.IntPtr memory;
                int length;
                if (!VitaRecordCache.Model.Contains(ids[i]) && VitaTextureFiles.ModelRecord(ids[i], out memory, out length))
                {
                    System.Runtime.InteropServices.Marshal.FreeHGlobal(memory);
                    made[2]++;
                }
                Volatile.Write(ref models, i + 1);
            }
        }
        catch (System.Exception e)
        {
            failure = "models: " + e.Message;
        }
        seconds[2] = timer.Elapsed.TotalSeconds;
        if (block != null)
            block.Join();
        else
            MakeBlocks();
        WorkerDone();
    }

    // The RMB blocks of blockinputs.bin (per block: name length, name, hash, input length, input ints)
    static void MakeBlocks()
    {
        VitaDetModels.InstallThread = true;     // every mod's models, whatever the player's switches
        var timer = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            var input = new int[4096];
            for (int at = 0, n = 0; dump != null && at + 4 <= dump.Length; n++)
            {
                at += 4 + System.BitConverter.ToInt32(dump, at) + 4;
                int count = System.BitConverter.ToInt32(dump, at);
                at += 4;
                if (input.Length < count)
                    input = new int[count];
                System.Buffer.BlockCopy(dump, at, input, 0, count * 4);
                at += count * 4;
                if (VitaBlockBake.InstallRmb(input, count))
                    made[4]++;
                Volatile.Write(ref blocks, n + 1);
            }
        }
        catch (System.Exception e)
        {
            failure = "blocks: " + e.Message;
        }
        seconds[4] = timer.Elapsed.TotalSeconds;
    }
#endif
}
#endif
