// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Boot music: the native module vita/bootmusic (sce_module/dfusplash.suprx, loaded by the eboot itself) plays the title theme from
// process start, through the ~60 s engine load. It fades out when UserData/bootmusic.stop appears, which Stop() creates when the first video or
// the setup wizard starts. Upstream DFU is silent on the title menu after the intro, so the menu plays the title song here and the
// next video (new game cinematic) stops it again, on a player of its own: the game scene's DaggerfallUI has no song player (its
// SoundFont, so the extra player costs no extra bank. Without the module the flag file is harmless.
// RGB565, ~1 MB) on screen until Stop(). Unity keeps the last frame up during its blocking loads, but the startup scene does ~20 s
// of setup before its first frame, which was black after Unity's own splash. So the empty VitaBoot
// scene (build index 0) draws the art for a few frames first, then loads the startup scene.

#if UNITY_PSP2
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game.Utility;

public static class VitaBootMusic
{
    static bool stopped;
    static DaggerfallSongPlayer titlePlayer;

    public static void Stop()
    {
        if (stopped)
            return;
        stopped = true;
        VitaBootSplash.Hide();
        try
        {
            File.WriteAllText(Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "bootmusic.stop"), "");
        }
        catch (IOException) { }
    }

    // Title menu (DaggerfallStartWindow.Update)
    public static void PlayTitleSong()
    {
        Stop();
        if (!titlePlayer)
            titlePlayer = new GameObject("VitaTitleSong").AddComponent<DaggerfallSongPlayer>();
        if (!titlePlayer.IsPlaying)
            titlePlayer.Play(SongFiles.song_5strong);
    }

    // Any video (DaggerfallVidPlayerWindow.OnPush: the intro stops the plugin, a new game cinematic the title song) and leaving the
    // title menu (DaggerfallStartWindow.OnPop: loading a save has no video)
    public static void StopTitleSong()
    {
        Stop();
        if (titlePlayer)
            Object.Destroy(titlePlayer.gameObject);
        titlePlayer = null;
    }
}
public class VitaBootSplash : MonoBehaviour
{
    static VitaBootSplash instance;
    Texture2D art;
    bool ownArt;        // made here (relaunch picture), not a Resources asset
    bool fullScreen;    // the relaunch's saved screen: drawn 1:1

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Debug.LogFormat("VITABOOT first picture at {0:F2} s of the process{1}", VitaPower.ProcessSeconds(), VitaRelaunch.Pending ? " (relaunch)" : "");
        var go = new GameObject("VitaBootSplash");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VitaBootSplash>();
        // A memory relaunch (VitaRelaunch) shows the loading screen it left (picture, "Loading...", bar), else its picture alone, or
        // black, instead of the splash art
        if (VitaRelaunch.Pending)
        {
            instance.ownArt = true;
            try
            {
                instance.art = VitaRelaunch.TakeScreen();
                instance.fullScreen = instance.art != null;
                string line = VitaRelaunch.PendingPicture;
                if (!instance.art && line != null)
                    instance.art = VitaLoadingWindow.PictureFromLine(line);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("VitaBootSplash: relaunch picture: " + e.Message);
            }
        }
        else
            instance.art = Resources.Load<Texture2D>("VitaBootSplash");   // missing in a fresh clone: then only the scene hand-off
        if (SceneManager.GetActiveScene().buildIndex < SceneControl.StartupSceneIndex)
        {
            var cam = new GameObject("VitaBootCamera").AddComponent<Camera>();   // part of the VitaBoot scene, gone with it
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 0;
        }
    }

    IEnumerator Start()
    {
        // Two presented frames with the art, then the startup scene (its setup blocks with the last frame on screen)
        yield return null;
        yield return null;
        // The all-languages package asks for the language here, before the startup scene reads any text (VitaLanguage)
        // First start: the TEXTURE files copied into one file for the native reader, over the splash art with the boot music playing
        // (before the language picker, so the one slow step is done before anything is asked)
        bool setup = SceneManager.GetActiveScene().buildIndex < SceneControl.StartupSceneIndex && !VitaRelaunch.Pending;
        // First start: the merge. VitaRecordInstall (every record the native readers make in play, its own bar) runs only with
        // VitaRecordCache.AllKinds
        if (setup)
            yield return StartCoroutine(VitaRecordInstall.Run());
        if (setup)
            yield return StartCoroutine(VitaTextureFiles.MergeAtBoot());
        if (SceneManager.GetActiveScene().buildIndex < SceneControl.StartupSceneIndex && VitaLanguage.PickerDue && !VitaRelaunch.Pending)
            yield return StartCoroutine(VitaLanguagePicker.Run());
        if (SceneManager.GetActiveScene().buildIndex < SceneControl.StartupSceneIndex)
            SceneManager.LoadScene(SceneControl.StartupSceneIndex);
        if (!art && !ownArt)     // a relaunch without a picture stays black until its loading window
            Hide();
    }

    const string SetupText = "Installing game files", StartingText = "Starting";
    // Dots that cycle twice a second, the hidden ones transparent so the centred line keeps its place
    static readonly string[] Dots = { "<color=#00000000>...</color>", ".<color=#00000000>..</color>", "..<color=#00000000>.</color>", "..." };
    int shownPercent = -1, shownDots = -1;
    string setupLine;
    bool setupShown;    // the bar was up: it stays, full, saying "Starting", until the launcher or title takes over (Hide)
    GUIStyle setupStyle;

    void OnGUI()
    {
        if (!art || VitaLanguagePicker.Current)     // the picker covers the screen: the splash and its bar showed through it
            return;
        GUI.depth = -1000;      // over DaggerfallUI's own OnGUI
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), art, fullScreen ? ScaleMode.StretchToFill : ownArt ? ScaleMode.ScaleToFit : ScaleMode.ScaleAndCrop);   // fitted as VitaLoadingWindow fits it
        // bar along the bottom while the first start merges the TEXTURE files, under a line saying it happens once (English: no
        // translator has this line yet)
        float merge = VitaRecordInstall.Progress >= 0 ? VitaRecordInstall.Progress : VitaTextureFiles.MergeProgress;
        bool starting = merge < 0 && setupShown;
        if (starting)
            merge = 1;
        if (merge >= 0)
        {
            setupShown = true;
            if (setupStyle == null)
                setupStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 20, richText = true };
            Rect line = new Rect(0, Screen.height - 64, Screen.width, 32);
            setupStyle.normal.textColor = Color.black;
            // the dots move the screen even while the percentage holds
            int percent = starting ? 100 : Mathf.Min(99, (int)(merge * 100));     // 100 only once the install is done
            int dots = (int)(Time.realtimeSinceStartup * 2) % 4;
            if (percent != shownPercent || dots != shownDots)
            {
                shownPercent = percent;
                shownDots = dots;
                setupLine = starting ? StartingText + Dots[dots] : SetupText + Dots[dots] + " " + percent + "%";
            }
            GUI.Label(new Rect(line.x + 2, line.y + 2, line.width, line.height), setupLine, setupStyle);
            setupStyle.normal.textColor = new Color(0.85f, 0.7f, 0.35f, 1);
            GUI.Label(line, setupLine, setupStyle);
            Color tint = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f);
            GUI.DrawTexture(new Rect(Screen.width * 0.2f, Screen.height - 24, Screen.width * 0.6f, 8), Texture2D.whiteTexture);
            GUI.color = new Color(0.85f, 0.7f, 0.35f, 1);
            GUI.DrawTexture(new Rect(Screen.width * 0.2f, Screen.height - 24, Screen.width * 0.6f * merge, 8), Texture2D.whiteTexture);
            GUI.color = tint;
        }
    }

    public static void Hide()
    {
        if (!instance)
            return;
        // Destroy waits for the end of the frame, so clear art first: OnGUI must not draw the unloaded texture (white) this frame
        var art = instance.art;
        instance.art = null;
        if (art && instance.ownArt)
            Destroy(art);
        else if (art)
            Resources.UnloadAsset(art);
        Destroy(instance.gameObject);
        instance = null;
    }
}
#endif
