// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Card cache for the records the native readers make (VitaTextureFiles): world textures and tilesets, atlases, blocks, block data,
// locations, models. Making one costs 1-860 ms on the Vita (a tour spent 72 s in them, the same records again on every visit); reading
// it back is one pread, as from the packs that used to ship. Records are LZ4 blocks (VitaTex_Lz4, vita/nativereaders/lz4enc.c; raw
// when that isn't smaller): raw they were 3-6x the packs' bytes and a card read cost ~4 ms each.
// Every kind in one data file (records at 512-byte offsets) and one index file (magic, format, then per record: kind and its version,
// key, offset / 512, stored length, raw length), two of the process's 64 fds for all of it (one pair per kind held twelve). An entry
// whose kind version is not the current one is ignored, so a new version makes only that kind again. The index entries follow their
// data, so an interrupted write only loses those records. A failed write (card full) stops adding records this session.
// Records gather per kind in a chunk (the card charges ~30 ms per write however small: 16,459 small writes once took 473 s); a sealed
// chunk takes its place at the end of the file and goes to one long-lived writer thread as one pwrite,
// its index entries as one more. Records waiting in a chunk answer reads; past MaxWaitingBytes waiting the caller writes itself.
#if UNITY_PSP2
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;
using Debug = UnityEngine.Debug;

public sealed class VitaRecordCache
{
    // Kinds: their number goes into the index, and a kind's version is bumped when its C translation or record layout changes
    public static readonly VitaRecordCache World = new VitaRecordCache("world", 1, 1);        // world textures + tilesets (TilesetFlag keys)
    public static readonly VitaRecordCache Atlas = new VitaRecordCache("atlas", 2, 1);
    public static readonly VitaRecordCache Block = new VitaRecordCache("block", 3, 1);
    public static readonly VitaRecordCache BlockData = new VitaRecordCache("blockdata", 4, 1);
    public static readonly VitaRecordCache Location = new VitaRecordCache("location", 5, 1);
    public static readonly VitaRecordCache Model = new VitaRecordCache("model", 6, 1);
    static readonly VitaRecordCache[] Kinds = { World, Atlas, Block, BlockData, Location, Model };

#if !UNITY_EDITOR
    [DllImport("__Internal")] static extern int sceIoOpen(string path, int flags, int mode);
    [DllImport("__Internal")] static extern int sceIoClose(int fd);
    [DllImport("__Internal")] static extern int sceIoPread(int fd, System.IntPtr buffer, int size, long offset);
    [DllImport("__Internal")] static extern int sceIoPwrite(int fd, System.IntPtr buffer, int size, long offset);
    [DllImport("__Internal")] static extern int sceIoPwrite(int fd, int[] buffer, int size, long offset);
    [DllImport("__Internal")] static extern long sceIoLseek(int fd, long offset, int whence);
    [DllImport("VitaTex")] static extern int VitaTex_Lz4(System.IntPtr src, int length, System.IntPtr dst, int capacity, int[] table);
#endif

    const int Magic = 0x32525456;   // "VTR2"
    const int Format = 1;
    const int EntryWords = 5, EntryBytes = EntryWords * 4;
    const int OpenFlags = 0x0001 | 0x0002 | 0x0200;     // SCE_O_RDWR | SCE_O_CREAT

    struct Entry
    {
        public long offset;
        public int stored, raw;
        public System.IntPtr waiting;   // the record in its chunk until the chunk is written
    }

    // Per kind: its records (on the card and waiting), its open chunk, its compression scratch
    readonly string name;
    readonly int kind, version;
    readonly Dictionary<uint, Entry> index = new Dictionary<uint, Entry>();
    readonly Dictionary<uint, Entry> pending = new Dictionary<uint, Entry>();      // in a chunk not written yet; offset relative to it until sealed
    readonly int[] lz4Table = new int[4096];
    System.IntPtr scratch;          // compressed bytes on their way in or out
    int scratchBytes;
    readonly object gate = new object();

    // The one file pair, shared by every kind (under storeGate)
    static readonly object storeGate = new object();
    static int dataFd = -1, indexFd = -1;
    static long dataEnd, indexEnd;
    static bool opened, failed, full;     // failed: unusable; full: a write failed, reads go on
    static int waitingBytes;

    VitaRecordCache(string name, int kind, int version)
    {
        this.name = name;
        this.kind = kind;
        this.version = version;
    }

    /// <summary>False: only atlases and tilesets are kept on the card; every other record is made on each use. With the readers' per-load
    /// stores a tour loads about as fast as with all records kept, without their 124 MB and 70-100 s of first start. True brings back
    /// the first-start install (VitaRecordInstall) and the cache for every kind.</summary>
    public static readonly bool AllKinds = false;

    bool Skip(uint key)
    {
        return !AllKinds && this != Atlas && (this != World || (key & VitaWorldTextures.TilesetFlag) == 0);
    }

    static string Folder
    {
        get { return Path.Combine(Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "VitaCache"), "records"); }
    }

    // Where writes spend their time, all kinds (the install prints it)
    static long encodeTicks, dataWriteTicks, indexWriteTicks;
    static int dataWrites, inlineCommits;

    public static string Stats
    {
        get
        {
            double f = 1.0 / Stopwatch.Frequency;
            return string.Format("encode {0:F1} s, {1} data writes {2:F1} s, index writes {3:F1} s, {4} chunks written by the caller",
                encodeTicks * f, dataWrites, dataWriteTicks * f, indexWriteTicks * f, inlineCommits);
        }
    }

    /// <summary>Bytes the writer thread has yet to write, all kinds.</summary>
    public static int Waiting
    {
        get { return System.Threading.Volatile.Read(ref waitingBytes); }
    }

    public int Count
    {
        get { OpenStore(); lock (gate) return index.Count; }
    }

    public bool Contains(uint key)
    {
        OpenStore();
        lock (gate)
            return index.ContainsKey(key) || pending.ContainsKey(key);
    }

    /// <summary>The record for key in new native memory (Marshal.FreeHGlobal it) when true.</summary>
    public bool Read(uint key, out System.IntPtr memory, out int length)
    {
        memory = System.IntPtr.Zero;
        length = 0;
        if (Skip(key))
            return false;
#if !UNITY_EDITOR
        OpenStore();
        if (failed)
            return false;
        lock (gate)
        {
            Entry entry;
            if (pending.TryGetValue(key, out entry))
            {
                memory = Marshal.AllocHGlobal(entry.raw);
                if (entry.stored < entry.raw)
                    VitaLz4.Decode(entry.waiting, entry.stored, memory, entry.raw);
                else
                    unsafe { System.Buffer.MemoryCopy((void*)entry.waiting, (void*)memory, entry.raw, entry.raw); }
                length = entry.raw;
                return true;
            }
            if (!index.TryGetValue(key, out entry))
                return false;
            memory = Marshal.AllocHGlobal(entry.raw);
            bool packed = entry.stored < entry.raw;
            System.IntPtr target = packed ? Scratch(entry.stored) : memory;
            // A resume may have closed the fd (files under ux0:data): reopen once
            if ((sceIoPread(dataFd, target, entry.stored, entry.offset) == entry.stored ||
                (Reopen() && sceIoPread(dataFd, target, entry.stored, entry.offset) == entry.stored)) &&
                (!packed || VitaLz4.Decode(target, entry.stored, memory, entry.raw)))
            {
                length = entry.raw;
                return true;
            }
            Debug.LogWarningFormat("VitaRecordCache: {0}: record {1:x8} not readable", name, key);
            Marshal.FreeHGlobal(memory);
            memory = System.IntPtr.Zero;
        }
#endif
        return false;
    }

    public void Write(uint key, byte[] data, int length)
    {
        if (length <= 0)
            return;
        var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            Write(key, handle.AddrOfPinnedObject(), length);
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>Adds the record (copied: data stays the caller's), compressed into this kind's open chunk; a full chunk goes to the
    /// writer thread. Readable at once.</summary>
    public void Write(uint key, System.IntPtr data, int length)
    {
        if (Skip(key))
            return;
#if !UNITY_EDITOR
        OpenStore();
        if (failed || full || length <= 0)
            return;
        Chunk sealedChunk = null, sealedToo = null;
        lock (gate)
        {
            if (index.ContainsKey(key) || pending.ContainsKey(key))
                return;
            int capacity = length + length / 255 + 16;
            long t = Stopwatch.GetTimestamp();
            int stored = VitaTex_Lz4(data, length, Scratch(capacity), capacity, lz4Table);
            System.Threading.Interlocked.Add(ref encodeTicks, Stopwatch.GetTimestamp() - t);
            System.IntPtr source = stored > 0 ? scratch : data;
            if (stored <= 0)
                stored = length;
            int at = open == null ? 0 : (open.used + 511) & ~511;
            if (open == null || at + stored > open.capacity)
            {
                sealedChunk = Seal();
                open = new Chunk { cache = this, capacity = System.Math.Max(ChunkBytes, stored) };
                open.memory = Marshal.AllocHGlobal(open.capacity);
                at = 0;
            }
            var entry = new Entry { offset = at, stored = stored, raw = length, waiting = new System.IntPtr(open.memory.ToInt64() + at) };
            unsafe { System.Buffer.MemoryCopy((void*)source, (void*)entry.waiting, stored, stored); }
            open.used = at + stored;
            open.keys.Add(key);
            pending[key] = entry;
            if (open.used >= ChunkBytes)
                sealedToo = Seal();
        }
        if (sealedChunk != null)
            Queue(sealedChunk);
        if (sealedToo != null)
            Queue(sealedToo);
#endif
    }

    /// <summary>Sends every kind's open chunk to the card (end of a load, end of the install).</summary>
    public static void FlushAll()
    {
#if !UNITY_EDITOR
        foreach (VitaRecordCache cache in Kinds)
        {
            Chunk chunk;
            lock (cache.gate)
                chunk = cache.Seal();
            if (chunk != null)
                cache.Queue(chunk);
        }
#endif
    }

#if !UNITY_EDITOR
    sealed class Chunk
    {
        public VitaRecordCache cache;
        public System.IntPtr memory;
        public int capacity, used;
        public long start;                              // file offset of memory[0], 512-byte aligned like every record (set when sealed)
        public readonly List<uint> keys = new List<uint>();
    }

    /// <summary>Chunk size: 256 KiB in play (smaller writes to the card are slow); the install sets 4 MiB and back.</summary>
    public static int ChunkBytes = 256 << 10;
    const int MaxWaitingBytes = 24 << 20;      // past this the caller writes its chunk itself
    Chunk open;     // under gate

    // The open chunk, taken out (under gate) and given its place at the end of the file; its records stay readable through pending
    // until written
    Chunk Seal()
    {
        Chunk chunk = open;
        open = null;
        if (chunk == null)
            return null;
        if (chunk.used == 0)
        {
            Marshal.FreeHGlobal(chunk.memory);
            return null;
        }
        lock (storeGate)
        {
            chunk.start = (dataEnd + 511) & ~511L;
            dataEnd = chunk.start + chunk.used;
        }
        foreach (uint key in chunk.keys)
        {
            Entry entry = pending[key];
            entry.offset += chunk.start;
            pending[key] = entry;
        }
        System.Threading.Interlocked.Add(ref waitingBytes, chunk.used);
        return chunk;
    }

    void Queue(Chunk chunk)
    {
        if (System.Threading.Volatile.Read(ref waitingBytes) > MaxWaitingBytes)
        {
            System.Threading.Interlocked.Increment(ref inlineCommits);
            WriteChunk(chunk);
            return;
        }
        lock (queue)
        {
            queue.Enqueue(chunk);
            if (writer == null)
            {
                writer = new System.Threading.Thread(WriterLoop);
                writer.IsBackground = true;
                writer.Start();
            }
            System.Threading.Monitor.Pulse(queue);
        }
    }

    static readonly Queue<Chunk> queue = new Queue<Chunk>();
    static System.Threading.Thread writer;

    static void WriterLoop()
    {
        while (true)
        {
            Chunk chunk;
            lock (queue)
            {
                while (queue.Count == 0)
                    System.Threading.Monitor.Wait(queue);
                chunk = queue.Dequeue();
            }
            chunk.cache.WriteChunk(chunk);
        }
    }

    // One pwrite for the chunk (no lock held: reads go on meanwhile), one for its index entries, then they move to the index
    void WriteChunk(Chunk chunk)
    {
        int fd;
        lock (storeGate)
            fd = dataFd;
        long t = Stopwatch.GetTimestamp();
        bool written = sceIoPwrite(fd, chunk.memory, chunk.used, chunk.start) == chunk.used;
        System.Threading.Interlocked.Add(ref dataWriteTicks, Stopwatch.GetTimestamp() - t);
        System.Threading.Interlocked.Increment(ref dataWrites);
        int[] words;
        lock (gate)
        {
            words = new int[chunk.keys.Count * EntryWords];
            for (int i = 0; i < chunk.keys.Count; i++)
            {
                Entry entry = pending[chunk.keys[i]];
                words[i * EntryWords] = kind << 16 | version;
                words[i * EntryWords + 1] = (int)chunk.keys[i];
                words[i * EntryWords + 2] = (int)(entry.offset >> 9);
                words[i * EntryWords + 3] = entry.stored;
                words[i * EntryWords + 4] = entry.raw;
            }
        }
        lock (storeGate)
        {
            if (!written && !full && Reopen())
                written = sceIoPwrite(dataFd, chunk.memory, chunk.used, chunk.start) == chunk.used;
            int bytes = words.Length * 4;
            if (written && !full)
            {
                long ti = Stopwatch.GetTimestamp();
                written = sceIoPwrite(indexFd, words, bytes, indexEnd) == bytes;
                System.Threading.Interlocked.Add(ref indexWriteTicks, Stopwatch.GetTimestamp() - ti);
                if (written)
                    indexEnd += bytes;
                else
                    Full("index write");
            }
            else
            {
                if (!full)
                    Full("write");
                written = false;
            }
        }
        lock (gate)
        {
            foreach (uint key in chunk.keys)
            {
                Entry entry = pending[key];
                pending.Remove(key);
                if (written)
                {
                    entry.waiting = System.IntPtr.Zero;
                    index[key] = entry;
                }
            }
            Marshal.FreeHGlobal(chunk.memory);
        }
        System.Threading.Interlocked.Add(ref waitingBytes, -chunk.used);
    }

    // The scratch buffer, grown to at least bytes (kept for the session: the biggest record, an atlas, is ~1 MB raw)
    System.IntPtr Scratch(int bytes)
    {
        if (scratchBytes < bytes)
        {
            if (scratch != System.IntPtr.Zero)
                Marshal.FreeHGlobal(scratch);
            scratchBytes = System.Math.Max(bytes, 65536);
            scratch = Marshal.AllocHGlobal(scratchBytes);
        }
        return scratch;
    }

    static string DataPath { get { return Path.Combine(Folder, "records.bin"); } }
    static string IndexPath { get { return Path.Combine(Folder, "records.idx"); } }

    // The file pair, opened once; each kind's entries (current version only) into its index
    static void OpenStore()
    {
        if (opened)
            return;
        lock (storeGate)
        {
            if (opened)
                return;
            opened = true;
            try
            {
                Directory.CreateDirectory(Folder);
                foreach (VitaRecordCache cache in Kinds)     // one file pair per kind before
                {
                    VitaFile.Delete(Path.Combine(Folder, cache.name + ".bin"));
                    VitaFile.Delete(Path.Combine(Folder, cache.name + ".idx"));
                }
                byte[] old = null;
                try
                {
                    old = File.ReadAllBytes(IndexPath);
                }
                catch (IOException) { }
                bool valid = old != null && old.Length >= 8 && System.BitConverter.ToInt32(old, 0) == Magic &&
                    System.BitConverter.ToInt32(old, 4) == Format;
                if (!valid)
                {
                    VitaFile.Delete(DataPath);      // Vita3K ignores O_TRUNC
                    VitaFile.Delete(IndexPath);
                }
                dataFd = sceIoOpen(DataPath, OpenFlags, 6 << 6 | 6 << 3 | 6);
                indexFd = sceIoOpen(IndexPath, OpenFlags, 6 << 6 | 6 << 3 | 6);
                if (dataFd < 0 || indexFd < 0)
                    throw new IOException(string.Format("sceIoOpen {0:x8} {1:x8}", dataFd, indexFd));
                dataEnd = sceIoLseek(dataFd, 0, 2);     // SCE_SEEK_END
                if (valid)
                {
                    int count = (old.Length - 8) / EntryBytes;
                    for (int i = 0; i < count; i++)
                    {
                        int at = 8 + i * EntryBytes, tag = System.BitConverter.ToInt32(old, at), k = tag >> 16;
                        if (k < 1 || k > Kinds.Length || (tag & 0xFFFF) != Kinds[k - 1].version)
                            continue;
                        var entry = new Entry { offset = (long)System.BitConverter.ToInt32(old, at + 8) << 9,
                            stored = System.BitConverter.ToInt32(old, at + 12), raw = System.BitConverter.ToInt32(old, at + 16) };
                        if (entry.stored > 0 && entry.stored <= entry.raw && entry.offset + entry.stored <= dataEnd)
                            Kinds[k - 1].index[(uint)System.BitConverter.ToInt32(old, at + 4)] = entry;
                    }
                    indexEnd = 8 + count * EntryBytes;
                }
                else
                {
                    if (sceIoPwrite(indexFd, new[] { Magic, Format }, 8, 0) != 8)
                        throw new IOException("header write");
                    indexEnd = 8;
                    dataEnd = 0;
                }
                var counts = new System.Text.StringBuilder();
                foreach (VitaRecordCache cache in Kinds)
                    counts.AppendFormat(" {0} {1}", cache.name, cache.index.Count);
                Debug.Log("VitaRecordCache:" + counts);
            }
            catch (System.Exception e)
            {
                Debug.LogWarningFormat("VitaRecordCache: {0}; not caching this session", e.Message);
                failed = true;
                Close();
            }
        }
    }

    // A resume may have closed the fds (files under ux0:data); under storeGate or a kind's gate
    static bool Reopen()
    {
        lock (storeGate)
        {
            Close();
            dataFd = sceIoOpen(DataPath, OpenFlags, 6 << 6 | 6 << 3 | 6);
            indexFd = sceIoOpen(IndexPath, OpenFlags, 6 << 6 | 6 << 3 | 6);
            return dataFd >= 0 && indexFd >= 0;
        }
    }

    static void Close()
    {
        if (dataFd >= 0)
            sceIoClose(dataFd);
        if (indexFd >= 0)
            sceIoClose(indexFd);
        dataFd = indexFd = -1;
    }

    static void Full(string why)
    {
        Debug.LogWarningFormat("VitaRecordCache: {0} failed (card full?); not adding records this session", why);
        full = true;
    }
#else
    static void OpenStore() { }
#endif
}
#endif
