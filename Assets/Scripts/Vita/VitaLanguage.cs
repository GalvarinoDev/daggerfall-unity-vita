// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
//
// One package, every language. Each translation is baked on the PC as in a one-language build, and its language files (Text, BIOGs,
// Quests, Fonts and the language packs in VitaNative) go under StreamingAssets/Lang/<code>/; English is the normal StreamingAssets.
// Readers of those files take their folder from Root instead of Application.streamingAssetsPath. The language is chosen in the boot
// scene (VitaLanguagePicker) before the startup scene reads any text, so a first choice needs no restart. Changing it later shows the same
// picker over the launcher or the pause menu (VitaLanguageWindow) and restarts the game, from the pause menu through a hidden save back
// to the same spot (VitaRelaunch.SwitchLanguage). UserData/language.txt: "<code> <remember 0|1>". A package without Lang/ (one-language
// build) is never redirected.

#if UNITY_PSP2
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using DaggerfallWorkshop;

public static class VitaLanguage
{
    public static readonly string[] Codes = { "en", "de", "fr", "es", "it", "pt", "ru", "zh" };

    static string code;
    static bool remember = true, read;
    static string root;

    static string SettingsPath { get { return Path.Combine(DaggerfallUnityApplication.PersistentDataPath, "language.txt"); } }

    // The package holds every language (Lang/languages.txt written by the packer)
    public static bool Unified
    {
        get
        {
#if UNITY_EDITOR
            return false;
#else
            if (unified < 0)
                unified = File.Exists(Path.Combine(Path.Combine(Application.streamingAssetsPath, "Lang"), "languages.txt")) ? 1 : 0;
            return unified == 1;
#endif
        }
    }
    static int unified = -1;

    static void Read()
    {
        if (read)
            return;
        read = true;
        try
        {
            string[] parts = File.ReadAllText(SettingsPath).Trim().Split(' ');
            if (System.Array.IndexOf(Codes, parts[0]) >= 0)
                code = parts[0];
            remember = parts.Length < 2 || parts[1] != "0";
        }
        catch (IOException) { }
        catch (System.UnauthorizedAccessException) { }
    }

    // The language in use: the saved choice, else the system language if there is a translation for it, else English
    public static string Code
    {
        get
        {
            Read();
            return code ?? SystemCode;
        }
    }

    public static bool Remember { get { Read(); return remember; } }

    public static string SystemCode
    {
        get
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Portuguese: return "pt";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh";
                default: return "en";
            }
        }
    }

    // The boot scene shows the picker: nothing chosen yet, or the choice isn't remembered
    public static bool PickerDue
    {
        get
        {
            if (!Unified)
                return false;
            Read();
            return code == null || !remember;
        }
    }

    public static void Choose(string chosen, bool keep)
    {
        if (root != null && chosen != Code)
            Debug.LogWarning("VitaLanguage: language files were already read in " + Code);
        code = chosen;
        remember = keep;
        read = true;
        Save(chosen, keep);
    }

    /// <summary>Writes the choice for the next boot; this session keeps its language.</summary>
    public static void Save(string chosen, bool keep)
    {
        try
        {
            File.WriteAllText(SettingsPath, chosen + (keep ? " 1" : " 0"));
        }
        catch (IOException e) { Debug.LogWarning("VitaLanguage: " + e.Message); }
    }

    /// <summary>The launcher's choice: another language restarts the game (text, fonts and tables are loaded by then).</summary>
    public static void ChangeLanguage(string chosen, bool keep)
    {
        bool same = chosen == Code;
        Save(chosen, keep);
        if (same)
        {
            remember = keep;
            DaggerfallWorkshop.Game.DaggerfallUI.UIManager.PopWindow();
        }
        else
            VitaPower.Relaunch();
    }

    // Where the language files are read from: StreamingAssets, or StreamingAssets/Lang/<code> for a translation in a unified package
    public static string Root
    {
        get
        {
            if (root == null)
                root = Unified && Code != "en" ? Path.Combine(Path.Combine(Application.streamingAssetsPath, "Lang"), Code) : Application.streamingAssetsPath;
            return root;
        }
    }

    // Typed text compared without accents (riddle answers, travel map search), so a player can type "fleche" for "fl\u00e8che" or
    // "Mansion" for "Mansi\u00f3n": lower case, each accented Latin letter to its base letter, \u00df/\u0153/\u00e6 to ss/oe/ae
    static readonly string[] foldGroups = { "a\u00e0\u00e1\u00e2\u00e3\u00e4\u00e5\u0101\u0103\u0105", "c\u00e7\u0107\u010d", "d\u010f",
        "e\u00e8\u00e9\u00ea\u00eb\u0113\u0119\u011b", "g\u011f", "i\u00ec\u00ed\u00ee\u00ef\u012b\u0131", "l\u0142", "n\u00f1\u0144\u0148",
        "o\u00f2\u00f3\u00f4\u00f5\u00f6\u00f8\u014d\u0151", "r\u0159", "s\u015b\u0161\u015f", "t\u0165",
        "u\u00f9\u00fa\u00fb\u00fc\u016b\u016f\u0171", "y\u00fd\u00ff", "z\u017e\u017a\u017c" };
    static Dictionary<char, string> fold;

    public static string Fold(string text)
    {
        if (fold == null)
        {
            fold = new Dictionary<char, string> { { '\u00df', "ss" }, { '\u0153', "oe" }, { '\u00e6', "ae" } };
            foreach (string group in foldGroups)
                for (int i = 1; i < group.Length; i++)
                    fold[group[i]] = group.Substring(0, 1);
        }
        var b = new StringBuilder(text.Length);
        string plain;
        foreach (char c in text.ToLowerInvariant())
            b.Append(fold.TryGetValue(c, out plain) ? plain : c.ToString());
        return b.ToString();
    }
}
#endif
