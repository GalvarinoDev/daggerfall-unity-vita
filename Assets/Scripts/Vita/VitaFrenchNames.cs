// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
//
// French shop, tavern and bank names with the right articles and adjective endings. Port of the French translation's own mod
// ("Project French Daggerfall pour Unity", shipped with the translation), which replaces FormulaHelper.GenerateBuildingName on PC.
// The Vita can't load .dfmod files, so the same rules are built in, like VitaItalianNames. Without them the French word tables come
// out as "le <> de le Aventurier Salle de Lecture". It runs only when the French word tables (Text/FrenchNames.txt and
// Text/FrenchAdjectives.txt) are in the language's folder. Guild halls, temples, palaces and city walls return null: DFU names them.

#if UNITY_PSP2
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using DaggerfallConnect;
using DaggerfallConnect.Arena2;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallWorkshop.Game.Utility;
using DaggerfallWorkshop.Utility;

namespace DaggerfallWorkshop
{
    public static class VitaFrenchNames
    {
        enum Gn { MS, FS, MP, FP }
        enum Art { Normal, Elided, Omitted }

        class Name
        {
            public string text; public Gn gn; public Art art;
            public Name(string text, Gn gn, Art art) { this.text = text; this.gn = gn; this.art = art; }
        }

        class Adjective
        {
            public string[] forms; public bool before;      // forms indexed by Gn
            public Adjective(string[] forms, bool before) { this.forms = forms; this.before = before; }
        }

        static string loadedFor;
        static Dictionary<string, Name> names;
        static Dictionary<string, Adjective> adjectives;

        static string TextFile(string file)
        {
            string path = Path.Combine(Path.Combine(VitaLanguage.Root, "Text"), file);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        // True only while French is the language; the tables are read once per language
        public static bool Active
        {
            get
            {
                if (loadedFor != VitaLanguage.Root)
                {
                    loadedFor = VitaLanguage.Root;
                    names = null;
                    adjectives = null;
                    string n = TextFile("FrenchNames.txt"), a = TextFile("FrenchAdjectives.txt");
                    if (n != null && a != null)
                    {
                        names = new Dictionary<string, Name>();
                        adjectives = new Dictionary<string, Adjective>();
                        Table t = new Table(n);
                        for (int i = 0; i < t.RowCount; i++)
                        {
                            string[] row = t.GetRow(i);
                            if (row.Length < 2 || string.IsNullOrEmpty(row[0]) || row[0].StartsWith("-") || row[1].Length < 2 || names.ContainsKey(row[0]))
                                continue;
                            Gn gn;
                            switch (row[1].Substring(0, 2))
                            {
                                case "MS": gn = Gn.MS; break;
                                case "FS": gn = Gn.FS; break;
                                case "MP": gn = Gn.MP; break;
                                case "FP": gn = Gn.FP; break;
                                default: continue;
                            }
                            string flags = row[1].Substring(2);
                            names.Add(row[0], new Name(row[0], gn, flags.Contains("O") ? Art.Omitted : flags.Contains("E") ? Art.Elided : Art.Normal));
                        }
                        t = new Table(a);
                        for (int i = 0; i < t.RowCount; i++)
                        {
                            string[] row = t.GetRow(i);
                            if (row.Length < 5 || string.IsNullOrEmpty(row[0]) || row[0].StartsWith("-") || adjectives.ContainsKey(row[0]))
                                continue;
                            adjectives.Add(row[0], new Adjective(new[] { row[0], row[1], row[2], row[3] }, row[4] == "true"));
                        }
                    }
                }
                return names != null;
            }
        }

        static Name MaybeName(string s) { Name n; return names.TryGetValue(s, out n) ? n : null; }
        static Adjective MaybeAdjective(string s) { Adjective a; return adjectives.TryGetValue(s, out a) ? a : null; }
        // A word missing from the table keeps its own text with no article (the mod showed "<nom manquant: ...>")
        static Name LookupName(string s) { return MaybeName(s) ?? new Name(s, Gn.MS, Art.Omitted); }
        static Adjective LookupAdjective(string s) { return MaybeAdjective(s) ?? new Adjective(new[] { s, s, s, s }, false); }

        static string Article(Name n)
        {
            if (n.art == Art.Omitted)
                return "";
            if (n.gn == Gn.MP || n.gn == Gn.FP)
                return "les ";
            return n.art == Art.Elided ? "l'" : n.gn == Gn.MS ? "le " : "la ";
        }

        static string De(Name n)
        {
            if (n.gn == Gn.MP || n.gn == Gn.FP)
                return "des ";
            return n.art == Art.Normal ? "du " : n.art == Art.Elided ? "d'" : "de ";
        }

        static string WithArticle(Name n) { return Article(n) + n.text; }
        static string WithArticle(string s) { return WithArticle(LookupName(s)); }
        static string WithAdjective(Adjective a, Name n) { string f = a.forms[(int)n.gn]; return a.before ? f + " " + n.text : n.text + " " + f; }
        static string WithArticleAndAdjective(Adjective a, Name n)
        {
            string f = a.forms[(int)n.gn];
            return a.before ? Article(new Name(f, n.gn, Art.Normal)) + f + " " + n.text : Article(n) + n.text + " " + f;
        }
        static string MaybeArticle(string pattern, string name) { return pattern.Length != 0 ? WithArticle(name) : LookupName(name).text; }

        // Same signature as FormulaHelper.GenerateBuildingName; null = not a French-named type
        public static string Generate(int seed, DFLocation.BuildingTypes type, int factionID, string locationName, string regionName)
        {
            DFRandom.srand(seed);
            switch (type)
            {
                case DFLocation.BuildingTypes.HouseForSale: return TextManager.Instance.GetLocalizedText("houseForSale");
                case DFLocation.BuildingTypes.Tavern: return Tavern(locationName);
                case DFLocation.BuildingTypes.GeneralStore: return Store("GeneralStoresB", locationName);
                case DFLocation.BuildingTypes.WeaponSmith: return Store("WeaponStoresB", locationName);
                case DFLocation.BuildingTypes.Armorer: return Store("ArmorStoresB", locationName);
                case DFLocation.BuildingTypes.Bookseller: return Store("BookStoresB", locationName);
                case DFLocation.BuildingTypes.ClothingStore: return Store("ClothingStoresB", locationName);
                case DFLocation.BuildingTypes.Alchemist: return Store("AlchemyStoresB", locationName);
                case DFLocation.BuildingTypes.GemStore: return Store("GemStoresB", locationName);
                case DFLocation.BuildingTypes.PawnShop: return Store("PawnStoresB", locationName);
                case DFLocation.BuildingTypes.FurnitureStore: return Store("FurnitureStoresB", locationName);
                case DFLocation.BuildingTypes.Library: return Store("LibraryStoresB", locationName);
                case DFLocation.BuildingTypes.Bank:
                    Name region = LookupName(regionName);
                    return PostProcess(Expand(TextManager.Instance.GetLocalizedText("theBankOf"), locationName) + " " + De(region) + region.text);
                default: return null;
            }
        }

        static string Random(string key)
        {
            string[] list = TextManager.Instance.GetLocalizedTextList(key);
            return list[DFRandom.random_range(0, list.Length)];
        }

        static string Tavern(string locationName)
        {
            string b = Random("TavernsB");
            string a = Random("TavernsA");
            Match m = Regex.Match(a, "^(le )?(.*) et (le )?<>$");
            if (m.Success)
                return PostProcess(MaybeArticle(m.Groups[1].Value, m.Groups[2].Value) + " et " + MaybeArticle(m.Groups[3].Value, b));
            m = Regex.Match(a, "^(le )?<> de (le )?(.*)$");
            if (m.Success)
                return PostProcess(MaybeArticle(m.Groups[1].Value, b) + " de " + MaybeArticle(m.Groups[2].Value, m.Groups[3].Value));
            m = Regex.Match(a, "(le )?<> (.*)$");
            if (m.Success)
            {
                Adjective adj = LookupAdjective(m.Groups[2].Value);
                Name n = LookupName(b);
                return PostProcess(Expand(m.Groups[1].Value.Length != 0 ? WithArticleAndAdjective(adj, n) : WithAdjective(adj, n), locationName));
            }
            return null;
        }

        // The mod's patterns in its order (the unanchored ones too: "<> Raffiné de %ef" passes the "<> (.*)" test and falls through)
        static string Store(string bKey, string locationName)
        {
            string b = Random(bKey);
            string a = Random("StoresA");
            string s = null;
            Adjective adj;
            Name n;
            Match m;
            if ((m = Regex.Match(a, "^(.*) <> de %cn$")).Success && (adj = MaybeAdjective(m.Groups[1].Value)) != null)
                s = WithAdjective(adj, LookupName(b)) + " de %cn";
            else if (a == "<> de %cn")
                s = LookupName(b).text + " de %cn";
            else if ((m = Regex.Match(a, "^le <> (.*)$")).Success && (adj = MaybeAdjective(m.Groups[1].Value)) != null)
                s = WithArticleAndAdjective(adj, LookupName(b));
            else if ((m = Regex.Match(a, "<> (.*)")).Success && (adj = MaybeAdjective(m.Groups[1].Value)) != null)
                s = WithAdjective(adj, LookupName(b));
            else if ((m = Regex.Match(a, "<> (.*) de %ef")).Success && (adj = MaybeAdjective(m.Groups[1].Value)) != null)
                s = WithAdjective(adj, LookupName(b)) + " de %ef";
            else if ((m = Regex.Match(a, "le <> de le (.*)")).Success && (n = MaybeName(m.Groups[1].Value)) != null)
                s = WithArticle(b) + " de " + WithArticle(n);
            else if (a == "le <> de %rt")
                s = WithArticle(b) + " de %rt";
            else if (a == "<> de %ef")
                s = LookupName(b).text + " de %ef";
            else if ((m = Regex.Match(a, "<> de (.*) %ef")).Success && (n = MaybeName(m.Groups[1].Value)) != null)
                s = LookupName(b).text + " de " + n.text + " %ef";
            else if ((m = Regex.Match(a, "<> de le (.*) %ef")).Success && (n = MaybeName(m.Groups[1].Value)) != null)
                s = LookupName(b).text + " de " + WithArticle(n) + " %ef";
            return s == null ? null : PostProcess(Expand(s, locationName));
        }

        // de + article contractions, then a capital first letter
        static string PostProcess(string v)
        {
            v = Regex.Replace(Regex.Replace(v, @"\bde les\b", "des"), @"\bde le\b", "du");
            return string.IsNullOrEmpty(v) ? v : char.ToUpperInvariant(v[0]) + v.Substring(1);
        }

        static string Expand(string name, string locationName)
        {
            name = name.Replace("%cn", locationName);
            if (name.Contains("%ef"))
            {
                DFRandom.rand();     // classic burns one roll before %ef, as FormulaHelper does
                var bank = (NameHelper.BankTypes)MapsFile.RegionRaces[GameManager.Instance.PlayerGPS.CurrentRegionIndex];
                name = name.Replace("%ef", DaggerfallUnity.Instance.NameHelper.FirstName(bank, Genders.Male));
            }
            if (name.Contains("%rt"))
            {
                string title = MacroHelper.RegentTitle(null);
                title = string.IsNullOrEmpty(title) ? title : char.ToUpperInvariant(title[0]) + title.Substring(1);
                name = name.Replace("%rt", WithArticle(title));
            }
            return name;
        }
    }
}
#endif
