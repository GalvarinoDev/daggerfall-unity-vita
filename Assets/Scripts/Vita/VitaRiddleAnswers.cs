// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
// Typed riddle answers (DaggerfallAction type 12) in one package for every language: a riddle takes the answers of every language
// and the English ones, whatever language is in use. The translations' lists come from Lang/answers.txt, which the packer writes from
// each language's Internal_Strings (lines "<text id><tab><answer>").

#if UNITY_PSP2
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using DaggerfallConnect.Arena2;

public static class VitaRiddleAnswers
{
    static Dictionary<int, List<string>> all;

    public static string[] Every(int textID, string[] current, string[] english)
    {
        List<string> answers = new List<string>();
        Add(answers, current);
        Add(answers, english);
        List<string> others;
        if (Load().TryGetValue(textID, out others))
            Add(answers, others);
        return answers.ToArray();
    }

    /// <summary>The sentence of a riddle that asks: its last question, or its last sentence if it has none. Short enough for the
    /// system keyboard's title.</summary>
    public static string Question(TextFile.Token[] tokens)
    {
        string all = string.Empty;
        foreach (TextFile.Token token in tokens ?? new TextFile.Token[0])
        {
            string line = (token.text ?? string.Empty).Trim(' ', '\r', '\n', '\ufeff');
            if (line.Length == 0)
                continue;
            bool joined = all.Length == 0 || all[all.Length - 1] >= 0x2E80;     // Chinese has no spaces between lines
            all += joined ? line : " " + line;
        }
        int end = all.LastIndexOfAny(new[] { '?', '\uff1f' });
        if (end < 0)
            end = all.Length - 1;
        int start = end;
        while (start > 0 && ".!?\u3002\uff01\uff1f".IndexOf(all[start - 1]) < 0 && all[start] != '\u00bf')
            start--;
        return end < 0 ? null : all.Substring(start, end - start + 1).Trim();
    }

    static void Add(List<string> to, IEnumerable<string> from)
    {
        if (from == null)
            return;
        foreach (string answer in from)
            if (!string.IsNullOrEmpty(answer) && !to.Exists(a => string.Compare(a, answer, true) == 0))
                to.Add(answer);
    }

    static Dictionary<int, List<string>> Load()
    {
        if (all != null)
            return all;
        all = new Dictionary<int, List<string>>();
        try
        {
            foreach (string line in File.ReadAllLines(Path.Combine(Path.Combine(Application.streamingAssetsPath, "Lang"), "answers.txt")))
            {
                int tab = line.IndexOf('\t'), id;
                if (tab <= 0 || !int.TryParse(line.Substring(0, tab), out id))
                    continue;
                List<string> list;
                if (!all.TryGetValue(id, out list))
                    all[id] = list = new List<string>();
                list.Add(line.Substring(tab + 1).Trim());
            }
        }
        catch (IOException) { }   // an English-only package has no translations to add
        catch (UnauthorizedAccessException) { }
        return all;
    }
}
#endif
