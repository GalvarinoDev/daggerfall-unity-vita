// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// The Vita system keyboard (IME dialog) for DFU text boxes: character names, save names, searches. Unity's TouchScreenKeyboard has
// no Vita backend in the release player, and Unity links no IME library, so the dialog calls live in a tiny native plugin
// (vita/plugins/vitaime → Assets/Plugins/PSVita/VitaIme.suprx + VitaIme_stub.a). Unity links a plugin stub only for DllImports that name
// the plugin, not "__Internal". The player already pumps sceCommonDialogUpdate.
// The keyboard opens when a text box becomes active; Triangle opens it again (after a cancel). A box that comes back because a popup
// over it closed (custom class and summary name boxes stay active) doesn't open it again. OpenFor serves callers without a TextBox
// (the console).

#if UNITY_PSP2 && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.UserInterface;

public static class VitaKeyboard
{
    // UTF-16 buffers by pointer: IL2CPP marshals char[]/string as 1-byte chars despite CharSet.Unicode (typed "Rai", got "R")
    [DllImport("VitaIme")] static extern int VitaIme_Open(IntPtr title, IntPtr text, int maxLength, int numeric, int languages);
    [DllImport("VitaIme")] static extern int VitaIme_Status();
    [DllImport("VitaIme")] static extern int VitaIme_Finish(IntPtr text, int capacity);

    const int statusFinished = 2, buttonEnter = 2, capacity = 128;   // the plugin's MAX_TEXT

    static TextBox lastBox, owner;
    static Action<string> onEnter;   // OpenFor's caller, instead of owner
    static int lastFrame = -10, submitFrame = -10, windowChangeFrame = -10;
    static IUserInterfaceManager hookedManager;

    /// <summary>True in the frame the keyboard closed with its Enter button: windows that wait for Return take it as Return
    ///.</summary>
    public static bool Submitted
    {
        get { return Time.frameCount == submitFrame; }
    }

    public static bool IsOpen
    {
        get { return owner != null || onEnter != null; }
    }

    /// <summary>Finishes the keyboard if it has closed. Callers of OpenFor call it each frame while it's open.</summary>
    public static void Poll()
    {
        if (IsOpen && VitaIme_Status() == statusFinished)
            Finish();
    }

    /// <summary>Opens the keyboard for a caller without a TextBox; enter gets the text if it closes with Enter. False if it couldn't
    /// open.</summary>
    public static bool OpenFor(string text, Action<string> enter)
    {
        if (IsOpen || !OpenDialog(null, text, capacity, false, englishOnly))   // console commands are English in every language
            return false;
        onEnter = enter;
        return true;
    }

    /// <summary>Called from TextBox.Update while the box takes input. True = the keyboard has the input this frame.</summary>
    public static bool Update(TextBox box)
    {
        HookWindowChanges();
        bool covered = windowChangeFrame > lastFrame;   // a window opened or closed while this box wasn't updating
        bool newlyActive = box != lastBox || (Time.frameCount - lastFrame > 1 && !covered);
        lastBox = box;
        lastFrame = Time.frameCount;

        if (IsOpen)
        {
            Poll();
            return true;
        }
        if ((newlyActive && !box.VitaKeyboardOnTriangle) || Input.GetKeyDown(KeyCode.JoystickButton3))   // Triangle
            Open(box);
        return owner != null;
    }

    static void HookWindowChanges()
    {
        IUserInterfaceManager manager = DaggerfallUI.UIManager;
        if (manager == hookedManager)
            return;
        if (hookedManager != null)
            hookedManager.OnWindowChange -= WindowChanged;
        hookedManager = manager;
        if (manager != null)
            manager.OnWindowChange += WindowChanged;
    }

    static void WindowChanged(object sender, EventArgs e)
    {
        windowChangeFrame = Time.frameCount;
    }

    static void Open(TextBox box)
    {
        if (OpenDialog(box.VitaKeyboardTitle, box.Text, Mathf.Clamp(box.MaxCharacters, 1, capacity), box.Numeric, Languages(VitaLanguage.Code)))
            owner = box;
    }

    // Keyboard languages (SCE_IME_LANGUAGE_* bits), forced by the plugin whatever keyboards the system settings have turned on. The
    // system picks which one opens first (English on an English Vita, seen on hardware), so each language gets only its own layout.
    const int englishOnly = 0x4 | 0x40000;   // English US, English GB

    static int Languages(string code)
    {
        switch (code)
        {
            case "de": return 0x2;
            case "fr": return 0x10;
            case "es": return 0x8;
            case "it": return 0x20;
            case "pt": return 0x20000;   // Portuguese (Brazil): the translation's own wording
            case "ru": return 0x400;
            case "zh": return 0x8000;    // Simplified Chinese
            default: return englishOnly;
        }
    }

    static bool OpenDialog(string heading, string initial, int maxLength, bool numeric, int languages)
    {
        IntPtr title = Marshal.StringToHGlobalUni(string.IsNullOrEmpty(heading) ? "Daggerfall Unity" : heading);
        IntPtr text = Marshal.StringToHGlobalUni(initial ?? string.Empty);
        int error = VitaIme_Open(title, text, maxLength, numeric ? 1 : 0, languages);   // the plugin copies both
        Marshal.FreeHGlobal(title);
        Marshal.FreeHGlobal(text);
        if (error < 0)
            Debug.LogWarningFormat("VitaKeyboard: sceImeDialogInit failed 0x{0:x8}", error);
        return error >= 0;
    }

    static void Finish()
    {
        IntPtr result = Marshal.AllocHGlobal((capacity + 1) * 2);
        bool entered = VitaIme_Finish(result, capacity) == buttonEnter;
        string text = Marshal.PtrToStringUni(result) ?? string.Empty;
        Marshal.FreeHGlobal(result);
        TextBox box = owner;
        Action<string> enter = onEnter;
        owner = null;
        onEnter = null;
        if (!entered)
            return;
        if (box != null)
        {
            box.Text = Filter(box, text);
            submitFrame = Time.frameCount;
        }
        else if (enter != null)
            enter(text);
    }

    // Same limits as typed input: length, upper case, digits for numeric boxes
    static string Filter(TextBox box, string text)
    {
        if (box.UpperOnly)
            text = text.ToUpperInvariant();
        if (box.Numeric)
        {
            var digits = new StringBuilder();
            foreach (char c in text)
                if (char.IsDigit(c) || (box.NumericMode != NumericMode.Natural && (c == '-' || c == '.')))
                    digits.Append(c);
            text = digits.ToString();
        }
        return text.Length > box.MaxCharacters ? text.Substring(0, box.MaxCharacters) : text;
    }
}
#endif
