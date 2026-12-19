// Native music player: DFU's MIDI songs played by a C translation of DFU's own synth (vita/midisynth/dfsynth.c, the same samples as
// the C# synth on PC) on its own thread and audio port (vita/plugins/vitamusic -> Assets/Plugins/PSVita/VitaMusic.suprx). Replaces
// the pre-rendered music clips (217 MB) and the C# synth on Unity's mixer thread. Data baked on the PC by vita/midisynth/bake.sh into
// StreamingAssets/VitaNative/music.bank + music.songs. One synth for the game: the song player that started the last song owns it.
#if UNITY_PSP2
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace DaggerfallWorkshop
{
    public static class VitaMusic
    {
#if !UNITY_EDITOR
        [DllImport("VitaMusic")] static extern int VitaMusic_Init(byte[] bankPath, byte[] songsPath);
        [DllImport("VitaMusic")] static extern int VitaMusic_Play(byte[] name);
        [DllImport("VitaMusic")] static extern void VitaMusic_Stop();
        [DllImport("VitaMusic")] static extern int VitaMusic_IsPlaying();
        [DllImport("VitaMusic")] static extern void VitaMusic_SetVolume(float gain, int pause);
        [DllImport("VitaMusic")] static extern void VitaMusic_Stats(int[] stats);
        [DllImport("VitaMusic")] static extern void VitaMusic_SetThread(int priority, int mask);
#else
        static int VitaMusic_Init(byte[] bankPath, byte[] songsPath) { return -1; }
        static int VitaMusic_Play(byte[] name) { return -1; }
        static void VitaMusic_Stop() { }
        static int VitaMusic_IsPlaying() { return 0; }
        static void VitaMusic_SetVolume(float gain, int pause) { }
        static void VitaMusic_Stats(int[] stats) { }
        static void VitaMusic_SetThread(int priority, int mask) { }
#endif

        static int state;           // 0 = not tried, 1 = ready, -1 = failed (song players fall back to the C# synth)
        static object owner;
        static readonly int[] stats = new int[6];
        static float nextStats;
#if VITA_PROBES
        static bool silent;         // "musicthread=off": songs "play" without the synth (frame-rate control runs)
#else
        const bool silent = false;
#endif

        static byte[] Ascii(string s) { return Encoding.ASCII.GetBytes(s + "\0"); }

        static bool Ready()
        {
            if (state == 0)
            {
                string dir = Path.Combine(Application.streamingAssetsPath, "VitaNative");
                if (dir.StartsWith("/app0/"))
                    dir = "app0:" + dir.Substring(6);   // sceIoOpen wants the device form
#if VITA_PROBES
                // Test builds: "musicthread=<priority>,<core 0|1|2|all>" picks the audio thread's priority and core,
                // "musicthread=off" runs without the synth
                string ap = Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "autopilot.txt");
                if (File.Exists(ap))
                    foreach (string w in File.ReadAllText(ap).Split(' ', '\n', '\r'))
                        if (w == "musicthread=off")
                        {
                            silent = true;
                            state = 1;
                            Debug.Log("VITAMUSIC off (test)");
                            return true;
                        }
                        else if (w.StartsWith("musicthread="))
                        {
                            string[] v = w.Substring(12).Split(',');
                            int mask = v[1] == "all" ? 0x70000 : 0x10000 << int.Parse(v[1]);
                            VitaMusic_SetThread(int.Parse(v[0]), mask);
                            Debug.LogFormat("VITAMUSIC thread priority {0} core {1}", v[0], v[1]);
                        }
#endif
                int r = VitaMusic_Init(Ascii(dir + "/music.bank"), Ascii(dir + "/music.songs"));
                state = r == 0 ? 1 : -1;
                Debug.LogFormat("VITAMUSIC native player {0}", r == 0 ? "ready" : "failed: " + r);
            }
            return state > 0;
        }

        // Song file name without extension, e.g. "5strong". False = not available (no plugin/data, or unknown song).
        public static bool Play(object player, string song)
        {
            if (!Ready())
                return false;
            int r = silent ? 0 : VitaMusic_Play(Ascii(song));
            if (r != 0)
            {
                Debug.LogFormat("VITAMUSIC {0}: native play failed {1}", song, r);
                return false;
            }
            owner = player;
            return true;
        }

        public static void Stop(object player)
        {
            if (state > 0 && owner == player)
            {
                VitaMusic_Stop();
                owner = null;
            }
        }

        public static bool IsPlaying(object player)
        {
            return state > 0 && owner == player && (silent || VitaMusic_IsPlaying() != 0);
        }

        // Every frame from the owning song player: Gain x MusicVolume (0 while muted), paused while the listener is
        public static void SetVolume(object player, float gain, bool paused)
        {
            if (state <= 0 || owner != player)
                return;
            VitaMusic_SetVolume(gain, paused ? 1 : 0);
            if (VitaMemory.Probes && Time.unscaledTime >= nextStats)
            {
                nextStats = Time.unscaledTime + 10f;
                VitaMusic_Stats(stats);
                if (stats[0] > 0)
                    Debug.LogFormat("VITAMUSIC synth renders={0} avg={1:F2}ms max={2:F2}ms budget=21.33ms maxVoices={3} late={4} maxGap={5:F1}ms",
                        stats[0], stats[1] / 1000f, stats[2] / 1000f, stats[3], stats[4], stats[5] / 1000f);
            }
        }
    }
}
#endif
