// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
//
// The language picker of the all-languages package, shown by the boot scene (VitaBootSplash) before the startup scene loads, so it
// can't use DaggerfallUI or the game's fonts: everything it draws was baked on the PC by vita/tools/langpicker_bake.py into
// Resources/VitaLangPicker.bytes (the class-list scroll over the dimmed title scroll, each language's name in its own script, and
// the title and "remember" line in every language). The title and the remember line follow the highlighted language.
// D-pad up/down, Cross to choose (or tick the remember box); a tap chooses a language or ticks the box. VitaLanguageWindow shows the
// same picker over a running game.

#if UNITY_PSP2
using System.Collections;
using UnityEngine;
using DaggerfallWorkshop.Game.UserInterface;
using DaggerfallWorkshop.Game.UserInterfaceWindows;

// The picker in the game. Circle closes it. From the pause menu a choice saves, restarts and loads back (VitaRelaunch), from the
// launcher it restarts (VitaLanguage.ChangeLanguage)
public class VitaLanguageWindow : DaggerfallPopupWindow
{
    VitaLanguagePicker picker;
    readonly System.Action<string, bool> chosen;

    public VitaLanguageWindow(IUserInterfaceManager uiManager, System.Action<string, bool> chosen)
        : base(uiManager)
    {
        this.chosen = chosen;
    }

    public override void OnPush()
    {
        base.OnPush();
        picker = VitaLanguagePicker.Open(chosen);
    }

    public override void OnPop()
    {
        base.OnPop();
        if (picker)
            Object.Destroy(picker.gameObject);
    }

    public override void Update()
    {
        base.Update();
        if (!picker && uiManager.TopWindow == this)
            CloseWindow();
    }
}

public class VitaLanguagePicker : MonoBehaviour
{
    const int Count = 8;                // VitaLanguage.Codes, in the baker's order
    const int NameX = 84, NameY = 55, NameStep = 11, TitleY = 22, BoxY = 174;

    Texture2D atlas;
    Rect[] parts;                       // atlas UV rects
    Vector2[] sizes;                    // native pixels
    int sel;                            // 0-7 languages, 8 the remember box
    int shown;                          // the language whose title and remember line are shown
    bool remember;
    bool done;
    float inputFrom;
    System.Action<string, bool> chosen;     // language code, remember

    /// <summary>The picker on screen, if any.</summary>
    public static VitaLanguagePicker Current;

    /// <summary>The picker on screen, or null without its art.</summary>
    public static VitaLanguagePicker Open(System.Action<string, bool> chosen)
    {
        var picker = new GameObject("VitaLanguagePicker").AddComponent<VitaLanguagePicker>();
        picker.chosen = chosen;
        if (picker.Load())
        {
            Debug.Log("VitaLanguagePicker: shown, " + VitaLanguage.Code + " highlighted");
            return Current = picker;
        }
        Destroy(picker.gameObject);
        return null;
    }

    void OnDestroy()
    {
        if (Current == this)
            Current = null;
        Destroy(atlas);
    }

    public static IEnumerator Run()
    {
        var picker = Open(VitaLanguage.Choose);
        if (!picker)
        {
            VitaLanguage.Choose(VitaLanguage.Code, VitaLanguage.Remember);
            yield break;
        }
        while (!picker.done)
            yield return null;
        Destroy(picker.gameObject);
    }

    /// <summary>A language's loading line ("Loading..." in its own words and letters) from the baked art, for a language switch's
    /// restart screen; null if the build has none.</summary>
    public static Texture2D LoadingLine(string code)
    {
        int lang = System.Array.IndexOf(VitaLanguage.Codes, code);
        var asset = Resources.Load<TextAsset>("VitaLangPicker");
        if (lang < 0 || !asset)
            return null;
        byte[] b = asset.bytes;
        Resources.UnloadAsset(asset);
        int w = System.BitConverter.ToInt32(b, 4), h = System.BitConverter.ToInt32(b, 8), n = System.BitConverter.ToInt32(b, 12);
        int part = 1 + Count * 5 + 2 + lang;      // after the background, five parts per language and the two boxes
        if (b[0] != 'V' || b[1] != 'L' || b[2] != 'P' || b[3] != 'K' || part >= n)
            return null;
        int at = 16 + part * 8;
        int x = System.BitConverter.ToUInt16(b, at), y = System.BitConverter.ToUInt16(b, at + 2);
        int pw = System.BitConverter.ToUInt16(b, at + 4), ph = System.BitConverter.ToUInt16(b, at + 6);
        byte[] pixels = new byte[pw * ph * 4];
        int data = 16 + n * 8;
        for (int r = 0; r < ph; r++)        // both bottom-up: the line's row r is the atlas's row h - y - ph + r
            System.Buffer.BlockCopy(b, data + ((h - y - ph + r) * w + x) * 4, pixels, r * pw * 4, pw * 4);
        Texture2D line = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
        line.filterMode = FilterMode.Point;
        line.wrapMode = TextureWrapMode.Clamp;
        line.LoadRawTextureData(pixels);
        line.Apply(false, true);
        return line;
    }

    bool Load()
    {
        var asset = Resources.Load<TextAsset>("VitaLangPicker");
        if (!asset)
        {
            Debug.LogWarning("VitaLanguagePicker: no VitaLangPicker art in the build");
            return false;
        }
        byte[] b = asset.bytes;
        Resources.UnloadAsset(asset);
        if (b.Length < 16 || b[0] != 'V' || b[1] != 'L' || b[2] != 'P' || b[3] != 'K')
            return false;
        int w = System.BitConverter.ToInt32(b, 4), h = System.BitConverter.ToInt32(b, 8), n = System.BitConverter.ToInt32(b, 12);
        parts = new Rect[n];
        sizes = new Vector2[n];
        int o = 16;
        for (int i = 0; i < n; i++, o += 8)
        {
            int x = System.BitConverter.ToUInt16(b, o), y = System.BitConverter.ToUInt16(b, o + 2);
            int pw = System.BitConverter.ToUInt16(b, o + 4), ph = System.BitConverter.ToUInt16(b, o + 6);
            parts[i] = new Rect((float)x / w, 1f - (float)(y + ph) / h, (float)pw / w, (float)ph / h);   // rows are stored bottom-up
            sizes[i] = new Vector2(pw, ph);
        }
        byte[] pixels = new byte[w * h * 4];
        System.Buffer.BlockCopy(b, o, pixels, 0, pixels.Length);
        atlas = new Texture2D(w, h, TextureFormat.RGBA32, false);
        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;
        atlas.LoadRawTextureData(pixels);
        atlas.Apply(false, true);

        shown = Mathf.Max(0, System.Array.IndexOf(VitaLanguage.Codes, VitaLanguage.Code));
        sel = shown;
        remember = true;
        inputFrom = Time.realtimeSinceStartup + 0.3f;     // a button still held from before the boot does nothing
        return true;
    }

    void Choose(int i)
    {
        done = true;
        Debug.Log("VitaLanguagePicker: " + VitaLanguage.Codes[i] + (remember ? " (remembered)" : ""));
        chosen(VitaLanguage.Codes[i], remember);
    }

    void Move(int d)
    {
        sel = (sel + d + Count + 1) % (Count + 1);
        if (sel < Count)
            shown = sel;
    }

    void Update()
    {
        if (done || Time.realtimeSinceStartup < inputFrom)
            return;
        if (Input.GetKeyDown(KeyCode.Joystick1Button8) || Input.GetKeyDown(KeyCode.UpArrow))
            Move(-1);
        else if (Input.GetKeyDown(KeyCode.Joystick1Button10) || Input.GetKeyDown(KeyCode.DownArrow))
            Move(1);
        else if (Input.GetKeyDown(KeyCode.Joystick1Button0) || Input.GetKeyDown(KeyCode.Return))
        {
            if (sel == Count)
                remember = !remember;
            else
                Choose(sel);
        }
        else if (Input.GetMouseButtonDown(0))
        {
            Vector2 p = Native(Input.mousePosition);
            for (int i = 0; i < Count; i++)
                if (p.x >= NameX - 4 && p.x < NameX + 110 && p.y >= NameY + i * NameStep - 1 && p.y < NameY + (i + 1) * NameStep - 1)
                {
                    sel = shown = i;
                    Choose(i);
                    return;
                }
            if (p.y >= BoxY - 3 && p.y < BoxY + 11 && p.x >= 80 && p.x < 240)
            {
                sel = Count;
                remember = !remember;
            }
        }
    }

    // The 320x200 scroll fills the whole screen: anything beside it would show the boot picture
    static float ScaleX { get { return Screen.width / 320f; } }
    static float ScaleY { get { return Screen.height / 200f; } }

    Vector2 Native(Vector3 screen)
    {
        return new Vector2(screen.x / ScaleX, (Screen.height - screen.y) / ScaleY);
    }

    void Draw(int part, float x, float y)
    {
        GUI.DrawTextureWithTexCoords(new Rect(x * ScaleX, y * ScaleY, sizes[part].x * ScaleX, sizes[part].y * ScaleY), atlas, parts[part]);
    }

    void OnGUI()
    {
        if (!atlas || Event.current.type != EventType.Repaint)
            return;
        GUI.depth = -1001;      // over the boot picture
        Draw(0, 0, 0);
        for (int i = 0; i < Count; i++)
            Draw(1 + i * 5 + (i == sel ? 1 : 0), NameX, NameY + i * NameStep);
        int title = 1 + shown * 5 + 2;
        Draw(title, 160 - (int)sizes[title].x / 2, TitleY);
        int line = 1 + shown * 5 + (sel == Count ? 4 : 3);
        int box = 1 + Count * 5 + (remember ? 1 : 0);
        float width = sizes[box].x + 3 + sizes[line].x, x = 160 - (int)width / 2;
        Draw(box, x, BoxY);
        Draw(line, x + sizes[box].x + 3, BoxY);
    }
}
#endif
