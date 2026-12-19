// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
//
// Finding My Religion (Cliffworms, 1.23, Android build) on the Vita, where .dfmod scripts can't load. Its temples and block
// come from VitaMods/religion.pak (VitaWorldPack); its statue sprites (archive 1230) are a palette TEXTURE file in VitaNative (flatpack.py). This file does what the
// mod's DLL did, read from its compiled code: clicking a deity statue shows its plaque on the HUD, and temple members may rest in the temple
// beds, which the welcome message mentions. The setting applies from the next start of the game, as the world packs do.

#if UNITY_PSP2
using System.Collections.Generic;
using UnityEngine;
using DaggerfallConnect.Arena2;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.Guilds;

public static class VitaFindingMyReligion
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (!DaggerfallUnity.Settings.VitaFindingMyReligion)
            return;
        GuildManager.RegisterCustomGuild(FactionFile.GuildGroups.HolyOrder, typeof(TempleFMR));
        // Heading and plaque per deity from the string tables (vitaFmr<Deity>, vitaFmr<Deity>Plaque), so each language has its own
        Statue(new[] { 10, 11 }, "Mara");
        Statue(new[] { 3, 4 }, "Arkay");
        Statue(new[] { 18, 19, 20, 21, 22 }, "Zenithar");
        Statue(new[] { 5 }, "Stendarr");
        Statue(new[] { 13, 14, 15, 16, 17 }, "Kynareth");
        Statue(new[] { 6, 7, 8 }, "Julianos");
        Statue(new[] { 9 }, "Dibella");
        Statue(new[] { 2 }, "Akatosh");
        Statue(new[] { 12 }, "Talos");
    }

    // The mod registers under its Mod object; there is none on the Vita and no other mod competes for these flats (PlayerActivate only
    // reads the provider when a second registration comes in)
    static void Statue(int[] records, string deity)
    {
        PlayerActivate.CustomActivation show = hit =>
        {
            TextManager text = TextManager.Instance;
            DaggerfallUI.AddHUDText(string.Format(text.GetLocalizedText("vitaFmrStatue"), text.GetLocalizedText("vitaFmr" + deity)), 5);
            DaggerfallUI.AddHUDText("", 5);
            DaggerfallUI.AddHUDText(text.GetLocalizedText("vitaFmrPlaque"), 5);
            foreach (string line in text.GetLocalizedText("vitaFmr" + deity + "Plaque").Split('\n'))
                DaggerfallUI.AddHUDText(line, 5);
        };
        foreach (int record in records)
            PlayerActivate.RegisterCustomActivation(null, 1230, record, show, 3.2f);
    }

    public class TempleFMR : Temple
    {
        static readonly TextFile.Token newLine = TextFile.CreateFormatToken(TextFile.Formatting.JustifyCenter);

        public TempleFMR(Divines deity) : base(deity)
        {
        }

        public override bool CanRest()
        {
            return IsMember();
        }

        public override TextFile.Token[] TokensWelcome()
        {
            var tokens = new List<TextFile.Token>(base.TokensWelcome());
            tokens.Add(newLine);
            foreach (string line in TextManager.Instance.GetLocalizedText("vitaFmrWelcome").Split('\n'))
            {
                tokens.Add(TextFile.CreateTextToken(line));
                tokens.Add(newLine);
            }
            return tokens.ToArray();
        }
    }
}
#endif
