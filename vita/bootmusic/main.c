// DFU boot music: a taiHEN plugin under *DFUV00001 (tai/config.txt) that plays the title theme from process start, through the
// ~60 s Unity engine load. It plays song_5strong with DFU's synth in C (vita/midisynth/dfsynth.c) from the package's own music.bank and
// music.songs, the files the game's VitaMusic plugin plays later, on its own audio port at the game's gain (DaggerfallSongPlayer.Gain x
// settings.ini's MusicVolume), and fades out when the game creates
// UserData/bootmusic.stop (VitaBootMusic.cs: first video or the setup wizard), then removes the flag and ends its thread.
// Start times go to TTY and UserData/bootmusic.log. Silent when UserData/relaunch.marker exists: a memory relaunch (VitaRelaunch.cs) goes
// straight back to a loading screen, like any other load. On a relaunch it shows UserData/relaunch.screen (the loading window the game
// saved, VitaRelaunch.SaveScreen) from process start until Unity shows its first frame, which covers the engine start-up's black screen.
#include <psp2/audioout.h>
#include <psp2/display.h>
#include <psp2/io/fcntl.h>
#include <psp2/io/stat.h>
#include <psp2/kernel/clib.h>
#include <psp2/kernel/modulemgr.h>
#include <psp2/kernel/processmgr.h>
#include <psp2/kernel/sysmem.h>
#include <psp2/kernel/threadmgr.h>
#include "dfsynth.h"

#define DIR "ux0:data/DaggerfallUnity/"
#define BANK "app0:Media/StreamingAssets/VitaNative/music.bank"
#define SONGS "app0:Media/StreamingAssets/VitaNative/music.songs"
#define SONG "5strong"
#define SONG_GAIN 5                // DaggerfallSongPlayer.Gain
#define STOP_FLAG DIR "UserData/bootmusic.stop"
#define SETTINGS DIR "UserData/settings.ini"
#define LOG DIR "UserData/bootmusic.log"
#define RELAUNCH_MARKER DIR "UserData/relaunch.marker"
#define SCREEN DIR "UserData/relaunch.screen"

// 85 ms per output call: the hardware queues about two, so the thread may run ~85 ms late before a gap. With 21 ms grains it
// crackled all through the engine load even with the data in memory: Unity's start-up threads keep the CPU.
#define GRAIN 4096                 // frames per output call (85.3 ms)
#define FADE_GRAINS 12             // ~1 s fade-out

// Two output buffers, alternating: sceAudioOutOutput returns while the hardware still reads the buffer it was given (it only waits
// for the previous one), so refilling a single buffer tore the sound that was playing (the "scratchy" boot music).
static short buffers[2][GRAIN * 2];

static void log_line(const char *line, int len)
{
    sceClibPrintf("%s", line);
    SceUID fd = sceIoOpen(LOG, SCE_O_WRONLY | SCE_O_CREAT | SCE_O_APPEND, 0666);
    if (fd >= 0)
    {
        sceIoWrite(fd, line, len);
        sceIoClose(fd);
    }
}

#define LOGF(...) do { char l[192]; int n = sceClibSnprintf(l, sizeof(l), __VA_ARGS__); log_line(l, n); } while (0)

static int exists(const char *path)
{
    SceIoStat st;
    return sceIoGetstat(path, &st) >= 0;
}

// MusicVolume from settings.ini, in 1/1000 (default 500)
static int music_volume(void)
{
    static char ini[16384];
    SceUID fd = sceIoOpen(SETTINGS, SCE_O_RDONLY, 0);
    if (fd < 0)
        return 500;
    int n = sceIoRead(fd, ini, sizeof(ini) - 1);
    sceIoClose(fd);
    if (n <= 0)
        return 500;
    ini[n] = 0;
    const char *key = "MusicVolume";
    for (char *p = ini; *p; p++)
    {
        if ((p == ini || p[-1] == '\n') && sceClibStrncmp(p, key, 11) == 0)
        {
            p += 11;
            while (*p == ' ' || *p == '=')
                p++;
            int whole = 0, frac = 0, scale = 1000;
            while (*p >= '0' && *p <= '9')
                whole = whole * 10 + (*p++ - '0');
            if (*p == '.')
                for (p++; *p >= '0' && *p <= '9' && scale > 1; p++)
                    frac = frac * 10 + (*p - '0'), scale /= 10;
            int v = whole * 1000 + frac * scale;
            return v > 1000 ? 1000 : v;
        }
    }
    return 500;
}

static int read_all(SceUID fd, void *dst, int size)
{
    int done = 0;
    while (done < size)
    {
        int got = sceIoRead(fd, (char *)dst + done, size - done);
        if (got <= 0)
            break;
        done += got;
    }
    return done;
}

// dfsynth's memory calls go to the kernel library: the module has no libc
void *memcpy(void *dst, const void *src, size_t n) { return sceClibMemcpy(dst, src, n); }
void *memset(void *dst, int c, size_t n) { return sceClibMemset(dst, c, n); }
int *__errno(void) { static int e; return &e; }

// size bytes of a file from off (size < 0: to the end) into a new main memblock. Returns the size, < 0 on error.
static int load(const char *path, int off, int size, const char *name, SceUID *block, void **base)
{
    SceUID fd = sceIoOpen(path, SCE_O_RDONLY, 0);
    if (fd < 0)
        return fd;
    if (size < 0)
        size = (int)sceIoLseek(fd, 0, SCE_SEEK_END) - off;
    *block = size > 0 ? sceKernelAllocMemBlock(name, SCE_KERNEL_MEMBLOCK_TYPE_USER_RW, (size + 0xFFF) & ~0xFFF, NULL) : -1;
    int ok = *block >= 0 && sceKernelGetMemBlockBase(*block, base) >= 0 && sceIoLseek(fd, off, SCE_SEEK_SET) == off &&
        read_all(fd, *base, size) == size;
    sceIoClose(fd);
    return ok ? size : -1;
}

// Where the song's events are in music.songs: header (magic "DFSS", version, count), then count x (name[24], offset, count, endTime)
static int find_song(int *off, int *count, int *end)
{
    static unsigned char index[1024 * 36];
    int head[3];
    SceUID fd = sceIoOpen(SONGS, SCE_O_RDONLY, 0);
    if (fd < 0)
        return 0;
    int ok = read_all(fd, head, 12) == 12 && head[0] == 0x53534644 && head[2] > 0 && head[2] <= 1024 &&
        read_all(fd, index, head[2] * 36) == head[2] * 36;
    sceIoClose(fd);
    for (int i = 0; ok && i < head[2]; i++)
        if (sceClibStrncmp((const char *)index + 36 * i, SONG, 24) == 0)
        {
            sceClibMemcpy(off, index + 36 * i + 24, 4);
            sceClibMemcpy(count, index + 36 * i + 28, 4);
            sceClibMemcpy(end, index + 36 * i + 32, 4);
            return 1;
        }
    return 0;
}

static volatile int quit;
// The audio thread does no file access: a stat or log write queued behind Unity's big reads froze it for up to 2.3 s (
// late gaps of 804 ms and 2264 ms with the data already in memory). The watcher thread checks the stop flag and writes the
// log; the audio thread only reads these.
static volatile int stop_requested, late, worst, renderMax;

static int watcher_thread(SceSize args, void *argp)
{
    SceUInt32 report = sceKernelGetProcessTimeLow();   // 32-bit µs: no 64-bit division without a libc
    while (!quit)
    {
        sceKernelDelayThread(100000);
        if (!stop_requested && exists(STOP_FLAG))
        {
            stop_requested = 1;
            LOGF("DFUBOOT stop flag, fading out, process_us=%llu\n", (unsigned long long)sceKernelGetProcessTimeWide());
        }
        SceUInt32 now = sceKernelGetProcessTimeLow();
        if (now - report > 5000000)
        {
            LOGF("DFUBOOT t=%us late=%d worst_gap=%dms render_max=%dus\n", now / 1000000, late, worst / 1000, renderMax);
            report = now; late = worst = renderMax = 0;
        }
    }
    return 0;
}

static float mix[DFS_FRAMES * 2];

static int music_thread(SceSize args, void *argp)
{
    // Music off: no synth at all (it costs ~40% of a core, which a first-start install would rather have)
    if (music_volume() <= 0)
    {
        LOGF("DFUBOOT music off (MusicVolume 0)\n");
        return 0;
    }
    SceUID bankBlock = -1, songBlock = -1, poolBlock;
    void *bank = NULL, *events = NULL, *pools = NULL;
    int off = 0, count = 0, end = 0, size = -1, r = -1;
    // The synth's pools live only as long as the song: freed below, not kept in this module's data for the whole session
    poolBlock = sceKernelAllocMemBlock("DFUBootMusicPools", SCE_KERNEL_MEMBLOCK_TYPE_USER_RW, (dfs_pools_size() + 0xFFF) & ~0xFFF, NULL);
    if (poolBlock >= 0 && sceKernelGetMemBlockBase(poolBlock, &pools) >= 0)
    {
        dfs_set_pools(pools);
        size = load(BANK, 0, -1, "DFUBootMusicBank", &bankBlock, &bank);
        r = size > 0 ? dfs_load_bank(bank, size) : -1;
    }
    if (r < 0 || !find_song(&off, &count, &end) || load(SONGS, off, count * 8, "DFUBootMusicSong", &songBlock, &events) < 0)
    {
        LOGF("DFUBOOT no music (pools 0x%08x, bank %d, load %d, song %d events)\n", poolBlock, size, r, count);
        if (bankBlock >= 0)
            sceKernelFreeMemBlock(bankBlock);
        if (songBlock >= 0)
            sceKernelFreeMemBlock(songBlock);
        if (poolBlock >= 0)
            sceKernelFreeMemBlock(poolBlock);
        return 0;
    }
    dfs_play(events, count, end);
    SceUID watcher = sceKernelCreateThread("DFUBootMusicWatch", watcher_thread, 130, 0x2000, 0, 0, NULL);
    sceKernelStartThread(watcher, 0, NULL);

    int volume = music_volume();
    int port = sceAudioOutOpenPort(SCE_AUDIO_OUT_PORT_TYPE_MAIN, GRAIN, 48000, SCE_AUDIO_OUT_MODE_STEREO);
    if (port < 0)
        LOGF("DFUBOOT audio port failed 0x%08x\n", port);
    else
        LOGF("DFUBOOT playing, MusicVolume %d/1000, process_us=%llu\n", volume, (unsigned long long)sceKernelGetProcessTimeWide());

    // gain in 1/1024, as VitaMusic: synth output x Gain x MusicVolume
    int gain = volume * SONG_GAIN * 1024 / 1000, fade = -1, next = 0;
    SceUInt32 last = 0;
    while (port >= 0 && fade != 0)
    {
        if (!dfs_playing())
        {
            if (stop_requested)
                break;
            // The song starts over until the game asks it to stop: the language picker can keep the game waiting for as long as the
            // player likes before the launcher appears
            dfs_play(events, count, end);
        }
        if (fade < 0 && stop_requested)
            fade = FADE_GRAINS;
        int g = fade < 0 ? gain : gain * fade-- / FADE_GRAINS;
        short *buffer = buffers[next];
        next ^= 1;
        for (int part = 0; part < GRAIN / DFS_FRAMES; part++)
        {
            SceUInt32 t0 = sceKernelGetProcessTimeLow();
            dfs_render(mix);
            int us = (int)(sceKernelGetProcessTimeLow() - t0);
            if (us > renderMax)
                renderMax = us;
            short *o = buffer + part * DFS_FRAMES * 2;
            for (int i = 0; i < DFS_FRAMES * 2; i++)
            {
                int v = (int)(mix[i] * 32767.0f) * g / 1024;
                o[i] = v > 32767 ? 32767 : v < -32768 ? -32768 : v;
            }
        }
        sceAudioOutOutput(port, buffer);
        // How late the thread got: a gap between returns well over one grain means the output ran dry (crackle)
        SceUInt32 now = sceKernelGetProcessTimeLow();
        int gap = last ? (int)(now - last) : 0;
        last = now;
        if (gap > worst)
            worst = gap;
        if (gap > GRAIN * 1000 / 48 * 3 / 2)
            late++;
    }
    if (port >= 0)
    {
        sceAudioOutOutput(port, NULL);   // wait until the last buffer has played
        sceAudioOutReleasePort(port);
    }
    dfs_stop();
    quit = 1;
    sceKernelWaitThreadEnd(watcher, NULL, NULL);
    sceKernelDeleteThread(watcher);
    sceKernelFreeMemBlock(songBlock);
    sceKernelFreeMemBlock(bankBlock);
    sceKernelFreeMemBlock(poolBlock);
    sceIoRemove(STOP_FLAG);
    LOGF("DFUBOOT done, process_us=%llu\n", (unsigned long long)sceKernelGetProcessTimeWide());
    return 0;
}

// relaunch.screen: int width, int height, then RGB565 rows bottom-up (ReadPixels order). The game's boot splash reads and deletes it
// later, so it is only read here.
#define FB_W 960
#define FB_H 544
#define FB_SIZE (2 * 1024 * 1024)          // 960x544 RGBA8 rounded up to CDRAM's 256 KiB blocks
#define SCREEN_SIZE (FB_W * FB_H * 2)      // 4 KiB multiple, as a main memblock needs

static SceUID fbBlock = -1;
static unsigned int *fb;

// Runs inside module_start: the game deletes the file once its own boot splash has read it
static int splash_show(void)
{
    SceUID fd = sceIoOpen(SCREEN, SCE_O_RDONLY, 0);
    if (fd < 0)
    {
        LOGF("DFUBOOT splash: no screen (0x%08x)\n", fd);
        return 0;
    }
    int size[2] = { 0, 0 };
    unsigned short *src = NULL;
    SceUID srcBlock = -1;
    if (read_all(fd, size, 8) != 8 || size[0] != FB_W || size[1] != FB_H ||
        (srcBlock = sceKernelAllocMemBlock("DFUBootSplashFile", SCE_KERNEL_MEMBLOCK_TYPE_USER_RW, SCREEN_SIZE, NULL)) < 0 ||
        sceKernelGetMemBlockBase(srcBlock, (void **)&src) < 0 || read_all(fd, src, SCREEN_SIZE) != SCREEN_SIZE)
    {
        LOGF("DFUBOOT splash: bad screen %dx%d (block 0x%08x)\n", size[0], size[1], srcBlock);
        sceIoClose(fd);
        if (srcBlock >= 0)
            sceKernelFreeMemBlock(srcBlock);
        return 0;
    }
    sceIoClose(fd);

    fbBlock = sceKernelAllocMemBlock("DFUBootSplash", SCE_KERNEL_MEMBLOCK_TYPE_USER_CDRAM_RW, FB_SIZE, NULL);
    if (fbBlock < 0 || sceKernelGetMemBlockBase(fbBlock, (void **)&fb) < 0)
    {
        LOGF("DFUBOOT splash: framebuffer alloc failed 0x%08x\n", fbBlock);
        sceKernelFreeMemBlock(srcBlock);
        if (fbBlock >= 0)
            sceKernelFreeMemBlock(fbBlock);
        return 0;
    }
    for (int y = 0; y < FB_H; y++)
    {
        const unsigned short *row = src + (FB_H - 1 - y) * FB_W;
        unsigned int *out = fb + y * FB_W;
        for (int x = 0; x < FB_W; x++)
        {
            unsigned int c = row[x], r = c >> 11, g = (c >> 5) & 63, b = c & 31;
            out[x] = 0xFF000000u | ((b << 3 | b >> 2) << 16) | ((g << 2 | g >> 4) << 8) | (r << 3 | r >> 2);
        }
    }
    sceKernelFreeMemBlock(srcBlock);

    SceDisplayFrameBuf frame = { sizeof(frame), fb, FB_W, SCE_DISPLAY_PIXELFORMAT_A8B8G8R8, FB_W, FB_H };
    int shown = sceDisplaySetFrameBuf(&frame, SCE_DISPLAY_SETBUF_NEXTFRAME);
    LOGF("DFUBOOT splash shown 0x%08x, process_us=%llu\n", shown, (unsigned long long)sceKernelGetProcessTimeWide());
    if (shown < 0)
        sceKernelFreeMemBlock(fbBlock);
    return shown >= 0;
}

// Frees the framebuffer once Unity has put up its own: freeing it while it is still scanned out would show garbage
static int splash_thread(SceSize args, void *argp)
{
    for (int waited = 0; waited < 3000; waited++)     // 50 ms steps, 150 s at most
    {
        sceKernelDelayThread(50000);
        SceDisplayFrameBuf now = { sizeof(now) };
        if (sceDisplayGetFrameBuf(&now, SCE_DISPLAY_SETBUF_NEXTFRAME) >= 0 && now.base != fb)
        {
            sceDisplayWaitVblankStart();
            sceDisplayWaitVblankStart();
            sceKernelFreeMemBlock(fbBlock);
            LOGF("DFUBOOT splash replaced by 0x%08x, freed, process_us=%llu\n", (unsigned int)now.base,
                (unsigned long long)sceKernelGetProcessTimeWide());
            return 0;
        }
    }
    LOGF("DFUBOOT splash never replaced: 2 MiB of CDRAM kept\n");
    return 0;
}

void _start() __attribute__((weak, alias("module_start")));
int module_start(SceSize args, void *argp)
{
    LOGF("DFUBOOT module_start process_us=%llu system_us=%llu\n",
        (unsigned long long)sceKernelGetProcessTimeWide(), (unsigned long long)sceKernelGetSystemTimeWide());
    sceIoRemove(STOP_FLAG);   // left over from a crash or a quit before the first video
    if (exists(RELAUNCH_MARKER))
    {
        LOGF("DFUBOOT relaunch: no music\n");
        SceUID splash = splash_show() ? sceKernelCreateThread("DFUBootSplash", splash_thread, 64, 0x2000, 0, SCE_KERNEL_CPU_MASK_USER_2, NULL) : -1;
        if (splash >= 0)
            sceKernelStartThread(splash, 0, NULL);
        return SCE_KERNEL_START_SUCCESS;
    }
    // Audio: highest user priority band, which must be pinned to one core (64-127)
    SceUID thread = sceKernelCreateThread("DFUBootMusic", music_thread, 64, 0x10000, 0, SCE_KERNEL_CPU_MASK_USER_2, NULL);
    if (thread >= 0)
        sceKernelStartThread(thread, 0, NULL);
    else
        LOGF("DFUBOOT thread failed 0x%08x\n", thread);
    return SCE_KERNEL_START_SUCCESS;
}

int module_stop(SceSize args, void *argp)
{
    return SCE_KERNEL_STOP_SUCCESS;
}
