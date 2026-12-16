using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TeamCherry.Localization;
using UnityEngine;
using GameLanguage = TeamCherry.Localization.Language;

namespace HealthbarPlugin
{
    // Resolve keys against the running game's language. Never cache a translated
    // name across language switches, or assign a room's title to every enemy.
    internal static class BossNames
    {
        private static readonly FieldInfo Journal = AccessTools.Field(typeof(EnemyDeathEffects), "journalRecord");
        private static readonly HashSet<string> Reported = new HashSet<string>(StringComparer.Ordinal);
        internal static void ClearReports() => Reported.Clear();

        internal static bool IsChinese(LanguageCode language) =>
            language == LanguageCode.ZH || language == LanguageCode.ZH_TW || language == LanguageCode.ZH_CN ||
            language == LanguageCode.ZH_HK || language == LanguageCode.ZH_SG;

        internal static bool Usable(string name, LanguageCode language)
        {
            if (string.IsNullOrWhiteSpace(name) || name.StartsWith("!!", StringComparison.Ordinal)
                || name.StartsWith("BLANK CELL (", StringComparison.Ordinal)
                || name.StartsWith("NAME_", StringComparison.Ordinal)) return false;
            if (!IsChinese(language)) return true;
            foreach (char ch in name)
                if ((ch >= '\u3400' && ch <= '\u9fff') || (ch >= '\uf900' && ch <= '\ufaff')) return true;
            return false;
        }

        private static string FromRecord(EnemyDeathEffects effects, LanguageCode language)
        {
            if (effects == null || !(Journal?.GetValue(effects) is EnemyJournalRecord record) || record == null)
                return null;
            string text = record.DisplayName;
            return Usable(text, language) ? text : null;
        }

        private static string Lookup(string sheet, string key, LanguageCode language)
        {
            if (!GameLanguage.Has(key, sheet)) return null;
            string text = GameLanguage.Get(key, sheet);
            return Usable(text, language) ? text : null;
        }

        private static string Clean(string name)
        {
            string value = (name ?? "").Replace("(Clone)", "").Replace('_', ' ').Trim();
            // Unity appends " (2)" to duplicates. Keep meaningful digits like "Boss1" and "01".
            while (value.EndsWith(")", StringComparison.Ordinal))
            {
                int start = value.LastIndexOf(" (", StringComparison.Ordinal);
                if (start < 1 || start + 3 >= value.Length) break;
                for (int i = start + 2; i < value.Length - 1; ++i)
                    if (value[i] < '0' || value[i] > '9') return value;
                value = value.Substring(0, start).TrimEnd();
            }
            return value;
        }

        // Object aliases are internal IDs, not translated text. Some scenes
        // reuse generic object names, even for completely different bosses.
        private static string JournalId(string id, string scene)
        {
            switch (id)
            {
                case "BLUE_ANGEL":
                case "BAY_BLUE_ANGEL": return "BLUEBLOOD_ANGEL";
                case "BLUE_WHALE":
                case "BAY_BLUE_WHALE": return "BLUEBLOOD_WHALE";
                case "HEAD" when scene == "bay_island_basement_boss": return "BLUEBLOOD_WHALE";
                case "BAY_PIRATE_BOSS": return "PIRATE_BOSS";
                case "BAY_PIRATE_HULK_KELP_VARIANT":
                case "BAY_PIRATE_KELP": return "PIRATE_BOSS_KELP";
                case "BAY_PIRATE_HULK": return "PIRATE_HUGE";
                case "BAY_GULL_HUGE": return "GULL_BOSS";
                case "BAY_GULL_LARGE": return "GULL_MID";
                case "BAY_JELLY_TINY_EGGHATCH_VARIANT": return "JELLY_TINY";
                case "BLACK_THREAD_CORE_CITADEL": return "BLACK_THREAD_CORE";
                case "DANCER_A":
                case "DANCER_B":
                    if (scene == "cog_dancers_boss") return "CLOCKWORK_DANCER";
                    if (scene == "clover_10") return "CLOVER_DANCER";
                    return id;
                case "DRILLER_A" when scene == "coral_11": return "CORAL_CONCH_DRILLER_GIANT";
                case "DRILLER_A" when scene == "coral_27": return "CORAL_CONCH_DRILLER";
                case "GARMOND_FIGHTER": return "GARMOND_ZAZA";
                case "GARMOND_BLACK_THREADED_FIGHTER": return "GARMOND";
                case "GIANT_CENTIPEDE_HEAD":
                case "GIANT_CENTIPEDE_BUTT": return "GIANT_CENTIPEDE";
                case "LOST_LACE_BOSS": return "LOST_LACE";
                case "MAPPER_SPAR_NPC": return "SHAKRA";
                case "MOSSBONE_MOTHER_A":
                case "MOSSBONE_MOTHER_B":
                case "MOSSBONE_MOTHER_AMBIENT": return "MOSSBONE_MOTHER";
                case "LACE_BOSS1":
                case "LACE_BOSS2_NEW": return "LACE";
                case "SG_HEAD": return "SONG_GOLEM";
                case "BONE_HUNTER_FLY_CHIEF": return "BONE_HUNTER_CHIEF";
                case "CLOVERSTAG_WHITE_BOSS": return "CLOVERSTAG_WHITE";
                case "FLOWER_QUEEN_BOSS": return "FLOWER_QUEEN";
                case "HUNTER_QUEEN_BOSS": return "HUNTER_QUEEN";
                case "CORAL_CONCH_DRILLER_GIANT_SOLO": return "CORAL_CONCH_DRILLER_GIANT";
                case "SONG_AUTOMATON_BALL_L":
                case "SONG_AUTOMATON_BALL_R": return "SONG_AUTOMATON_BALL";
                case "SONG_REED_GRAND_SK": return "SONG_REED_GRAND";
                case "VOID_TENDRILS": return "ABYSS_TENDRIL";
                default: return id.StartsWith("BAY_", StringComparison.Ordinal) ? id.Substring(4) : id;
            }
        }

        internal static string FromObjectName(string name, string scene)
        {
            string id = Clean(name).ToUpperInvariant().Replace(' ', '_');
            if (id.Length == 0) return null;
            var language = GameLanguage.CurrentLanguage();
            // The journal combines these two opponents into one entry.
            if (id == "DOCK_GUARD_SLASHER" || id == "DOCK_GUARD_THROWER")
            {
                var title = Lookup("Titles", id == "DOCK_GUARD_SLASHER"
                    ? "DOCK_GUARD_SOLO_MAIN" : "DOCK_GUARD_THROWER_MAIN", language);
                if (title != null) return title;
            }
            string key = "NAME_" + JournalId(id, (scene ?? "").ToLowerInvariant());
            return Lookup("Journal", key, language) ?? Lookup("Bay", key, language);
        }

        internal static string Resolve(HealthManager owner, out bool pending)
        {
            pending = false;
            var language = GameLanguage.CurrentLanguage();
            var go = owner.gameObject;
            string scene = go.scene.name;
            string raw = go.name;
            try
            {
                string found = FromRecord(owner.GetComponent<EnemyDeathEffects>(), language)
                    ?? FromObjectName(raw, scene);
                if (found != null) return found;

                // A nested hitbox may use its parent's record. Avoid borrowing
                // another enemy's identity just because it lives under this object.
                Transform parent = owner.transform.parent;
                if (parent != null)
                {
                    var parentHp = parent.GetComponent<HealthManager>();
                    if (parentHp == null || parentHp == owner || parentHp.SendDamageTo == owner)
                    {
                        found = FromRecord(parent.GetComponent<EnemyDeathEffects>(), language);
                        if (found != null) return found;
                    }
                }
                foreach (var effect in owner.GetComponentsInChildren<EnemyDeathEffects>(true))
                {
                    if (effect.gameObject == go) continue;
                    var nearest = effect.GetComponentInParent<HealthManager>(true);
                    if (nearest != null && nearest != owner && nearest.SendDamageTo != owner) continue;
                    found = FromRecord(effect, language);
                    if (found != null) return found;
                }
            }
            catch (Exception error)
            {
                Plugin.logger?.LogDebug($"Boss name lookup failed for {raw} in {scene}. {error.Message}");
            }
            pending = true;
            string cleaned = Clean(raw);
            if (Usable(cleaned, language)) return cleaned;
            return Fallback(language);
        }

        internal static string Fallback(LanguageCode language) =>
            language == LanguageCode.ZH_TW || language == LanguageCode.ZH_HK ? "強敵" :
            IsChinese(language) ? "强敌" : "Boss";

        internal static void ReportMissing(HealthManager owner)
        {
            if (owner == null) return;
            string key = owner.gameObject.scene.name + " / " + Clean(owner.name);
            if (Reported.Count < 64 && Reported.Add(key))
                Plugin.logger?.LogInfo($"[BossName] {GameLanguage.CurrentLanguage()} / {key}");
        }
    }
}
