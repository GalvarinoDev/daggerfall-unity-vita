// Project:         Daggerfall Unity - PS Vita port
// License:         MIT License (http://www.opensource.org/licenses/mit-license.php)
//
// Saves keep text: item and spell names (fixed when the item was made or the spell bought), the messages of running quests and what
// people say about them, and the names of discovered shops. Loaded in another language, or after a translation changed, that text would
// stay in the old one. On load:
// - an item or spell name that is exactly the English name, another language's or an earlier translation's name for the item's own
//   template (or the spell's standard index) becomes the current name. Names the player typed (custom spells, enchanted items) never
//   match and stay as they are. Other languages are read from their packs (StreamingAssets/Lang) only when a name isn't known. An earlier
//   translation's names come from the VitaOldNames table (keys i<item template>, m<artifact template>, s<standard spell>).
// - quest messages are taken from the quest's text in the current language; rumors and answers copied from them are swapped alike.
// - shop names are made again for the location the player is in.
// Text written for the character stays: their history, notes and journal pages.

#if UNITY_PSP2
using System.Collections.Generic;
using UnityEngine;
using DaggerfallConnect.Arena2;
using DaggerfallConnect.FallExe;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.Items;
using DaggerfallWorkshop.Game.MagicAndEffects;
using DaggerfallWorkshop.Game.Questing;
using DaggerfallWorkshop.Game.Serialization;
using DaggerfallWorkshop.Utility;

namespace DaggerfallWorkshop
{
    public static class VitaSaveNames
    {
        const string oldNamesCollection = "VitaOldNames";

        // Other languages' names, per collection: read the first time a saved name is neither current nor English
        static readonly Dictionary<string, List<VitaStringTable>> others = new Dictionary<string, List<VitaStringTable>>();

        static List<VitaStringTable> Others(string collection)
        {
            List<VitaStringTable> tables;
            if (others.TryGetValue(collection, out tables))
                return tables;
            tables = new List<VitaStringTable>();
            if (VitaLanguage.Unified)
                foreach (string code in VitaLanguage.Codes)
                    if (code != "en" && code != VitaLanguage.Code)
                        tables.Add(VitaTextTables.ReadOther(code, collection));
            others.Add(collection, tables);
            return tables;
        }

        static bool IsOld(string saved, string current, string english, string collection, string id, string oldKey)
        {
            if (saved == current)
                return false;
            if (saved == english)
                return true;
            string old;
            if (TextProvider.GetVitaStringTable(oldNamesCollection).TryGetValue(oldKey, out old) && old == saved)
                return true;
            foreach (VitaStringTable table in Others(collection))
                if (table.TryGetValue(id, out old) && old == saved)
                    return true;
            foreach (VitaStringTable table in Others(oldNamesCollection))
                if (table.TryGetValue(oldKey, out old) && old == saved)
                    return true;
            return false;
        }

        // Called at the end of DaggerfallUnityItem.FromItemData
        public static void Item(DaggerfallUnityItem item)
        {
            if (string.IsNullOrEmpty(item.shortName) || DaggerfallUnity.Instance == null)
                return;
            ItemHelper helper = DaggerfallUnity.Instance.ItemHelper;
            if ((item.ArtifactIndexBitfield & 1) != 0)
            {
                MagicItemTemplate t = helper.GetArtifactTemplate(item.ArtifactIndexBitfield >> 1);
                if (string.IsNullOrEmpty(t.name))
                    return;
                string current = TextManager.Instance.GetLocalizedMagicItemName((int)t.index, t.name);
                if (IsOld(item.shortName, current, t.name, TextManager.Instance.runtimeMagicItemsStrings, t.index.ToString(), "m" + t.index))
                    item.shortName = current;
            }
            else
            {
                ItemTemplate t = helper.GetItemTemplate(item.ItemGroup, item.GroupIndex);
                if (string.IsNullOrEmpty(t.name))
                    return;
                string current = TextManager.Instance.GetLocalizedItemName(t.index, t.name);
                if (IsOld(item.shortName, current, t.name, TextManager.Instance.runtimeItemsStrings, t.index.ToString(), "i" + t.index))
                    item.shortName = current;
            }
        }

        // Called for each saved spell in DaggerfallEntity.DeserializeSpellbook
        public static void Spell(ref EffectBundleSettings spell)
        {
            if (!spell.StandardSpellIndex.HasValue || string.IsNullOrEmpty(spell.Name) || GameManager.Instance.EntityEffectBroker == null)
                return;
            int id = spell.StandardSpellIndex.Value;
            string english = GameManager.Instance.EntityEffectBroker.GetStandardSpellName(id);
            if (english == null)
                return;
            string current = TextManager.Instance.GetLocalizedSpellName(id);
            if (IsOld(spell.Name, current, english, TextManager.Instance.runtimeSpellsStrings, id.ToString(), "s" + id))
                spell.Name = current;
        }

        // Saved quest text -> its tokens in the current language (QuestText fills it, Conversation uses and clears it)
        static readonly Dictionary<string, TextFile.Token[]> replaced = new Dictionary<string, TextFile.Token[]>();

        static bool SameLines(string[] a, string[] b)
        {
            if (a == null || a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (Bare(a[i]) != Bare(b[i]))
                    return false;
            return true;
        }

        static string Bare(string line)
        {
            return (line ?? string.Empty).Replace("<ce>", string.Empty).Trim();
        }

        static string Joined(IEnumerable<TextFile.Token> tokens)
        {
            var text = new System.Text.StringBuilder();
            foreach (TextFile.Token token in tokens)
                if (!string.IsNullOrEmpty(token.text))
                    text.Append(token.text.Trim()).Append('\n');
            return text.ToString();
        }

        /// <summary>Start of Quest.RestoreSaveData: title and messages from the quest's file in the current language.</summary>
        public static void QuestText(ref Quest.QuestSaveData_v1 data)
        {
            if (string.IsNullOrEmpty(data.questName) || data.messages == null ||
                !VitaQuests.Contains(QuestMachine.QuestSourceFolder, data.questName + ".txt"))
                return;
            VitaQuests.Split split = VitaQuests.Read(QuestMachine.QuestSourceFolder, data.questName);
            if (split == null)
                return;
            if (!string.IsNullOrEmpty(split.DisplayName))
                data.displayName = split.DisplayName;
            for (int i = 0; i < data.messages.Length; i++)
            {
                int at = System.Array.IndexOf(split.MessageIds, data.messages[i].id);
                if (at < 0 || SameLines(data.messages[i].lines, split.MessageLines[at]))
                    continue;
                var saved = new Message(null, data.messages[i].id, data.messages[i].lines ?? new string[0]);
                var now = new Message(null, data.messages[i].id, split.MessageLines[at]);
                for (int v = 0; v < saved.VariantCount; v++)
                {
                    string key = Joined(saved.GetTextTokensByVariant(v, false));
                    if (key.Length > 0)
                        replaced[key] = now.GetTextTokensByVariant(Mathf.Min(v, now.VariantCount - 1), false);
                }
                data.messages[i].lines = split.MessageLines[at];
            }
        }

        // Rumors about wars, plagues and the like know their TEXT.RSC record: one whose text isn't in the current record gets a new text
        static void CommonRumors(List<TalkManager.RumorMillEntry> rumors)
        {
            if (rumors == null)
                return;
            foreach (TalkManager.RumorMillEntry rumor in rumors)
            {
                if (rumor.rumorType != TalkManager.RumorType.CommonRumor || rumor.textID == 0 || rumor.listRumorVariants == null ||
                    rumor.listRumorVariants.Count == 0 || rumor.listRumorVariants[0] == null)
                    continue;
                TextFile.Token first = System.Array.Find(rumor.listRumorVariants[0], t => !string.IsNullOrEmpty(t.text));
                TextFile.Token[] record = DaggerfallUnity.Instance.TextProvider.GetRSCTokens(rumor.textID);
                if (first.text == null || record == null || System.Array.Exists(record, t => t.text == first.text))
                    continue;
                rumor.listRumorVariants[0] = DaggerfallUnity.Instance.TextProvider.GetRandomTokens(rumor.textID);
            }
        }

        static void Swap(List<TextFile.Token[]> answers)
        {
            TextFile.Token[] now;
            for (int i = 0; answers != null && i < answers.Count; i++)
                if (answers[i] != null && replaced.TryGetValue(Joined(answers[i]), out now))
                    answers[i] = now;
        }

        /// <summary>Start of TalkManager.RestoreConversationData (after the quests): rumors and answers copied from quest messages.</summary>
        public static void Conversation(TalkManager.SaveDataConversation data)
        {
            CommonRumors(data.listRumorMill);
            if (replaced.Count == 0)
                return;
            if (data.dictQuestInfo != null)
                foreach (TalkManager.QuestResources resources in data.dictQuestInfo.Values)
                    if (resources.resourceInfo != null)
                        foreach (TalkManager.QuestResourceInfo info in resources.resourceInfo.Values)
                        {
                            Swap(info.anyInfoAnswers);
                            Swap(info.rumorsAnswers);
                        }
            if (data.listRumorMill != null)
                foreach (TalkManager.RumorMillEntry rumor in data.listRumorMill)
                    Swap(rumor.listRumorVariants);
            if (data.dictQuestorPostQuestMessage != null)
                foreach (ulong uid in new List<ulong>(data.dictQuestorPostQuestMessage.Keys))
                {
                    TextFile.Token[] now;
                    if (data.dictQuestorPostQuestMessage[uid] != null &&
                        replaced.TryGetValue(Joined(data.dictQuestorPostQuestMessage[uid]), out now))
                        data.dictQuestorPostQuestMessage[uid] = now;
                }
            Debug.LogFormat("VitaSaveNames: {0} quest texts of the save changed to the current language", replaced.Count);
            replaced.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            // Static handlers of a static class: nothing to unsubscribe
            PlayerGPS.OnEnterLocationRect += location => ShopNames();
            SaveLoadManager.OnLoad += saveData => ShopNames();
        }

        static void ShopNames()
        {
            if (GameManager.HasInstance && GameManager.Instance.PlayerGPS && GameManager.Instance.StreamingWorld)
                GameManager.Instance.PlayerGPS.RefreshBuildingNamesInCurrentLocation();
        }
    }
}
#endif
