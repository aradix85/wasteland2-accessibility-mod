using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Helpers
{
    // Derived stats, header / combat snapshots, character summary, and XP
    // announcements. See CharacterAnnouncementHelper.cs for the rest of the
    // partial class.
    public static partial class CharacterAnnouncementHelper
    {
        // ========== Derived Stats ==========

        /// <summary>
        /// The name a derived stat has on the character screen. The ranged hit bonus has no stat
        /// object of its own; CHA_StatDisplay names it the same way.
        /// </summary>
        private static string DerivedStatDisplayName(string statName)
        {
            return UITextExtractor.CleanText(Language.Localize(statName == PCStatsManager.bonusRangedHitChance
                ? "<@>Ranged Hit Bonus"
                : BaseStat.Get(statName).displayName));
        }

        /// <summary>A derived stat as CHA_StatDisplay shows it: calculated for the PC's situation, with its unit.</summary>
        private static string DerivedStatValueText(PC pc, string statName)
        {
            float value = pc.pcStats.CalculateStat(statName, pc.GetSituationBitsWithCover()).total;
            BaseStat unitStat = BaseStat.Get(statName == PCStatsManager.bonusRangedHitChance
                ? PCStatsManager.chanceToHit
                : statName);
            return UITextExtractor.CleanText(
                unitStat.GetValueTooltipString(value, StatCalc.Operation.Add, false, false, true));
        }

        public static void AnnounceDerivedStat(PC pc, int index, bool interrupt = true)
        {
            string[] names = DerivedStatNames;
            if (pc == null || index < 0 || index >= names.Length) return;

            string announcement = CharacterTexts.DerivedStatLine(DerivedStatDisplayName(names[index]),
                DerivedStatValueText(pc, names[index]), index, names.Length);
            if (interrupt)
                ScreenReaderManager.SpeakInterrupt(announcement);
            else
                ScreenReaderManager.Speak(announcement);
        }

        /// <summary>The stat's name, the game's description and what this character's value is made of.</summary>
        public static void AnnounceDerivedStatDescription(PC pc, int index)
        {
            string[] names = DerivedStatNames;
            if (index < 0 || index >= names.Length) return;

            string statName = names[index];
            var parts = new List<string> { DerivedStatDisplayName(statName) };
            BaseStat stat = BaseStat.Get(statName == PCStatsManager.bonusRangedHitChance
                ? PCStatsManager.chanceToHit
                : statName);
            parts.AddRange(UITextExtractor.CleanLines(Language.Localize(stat.description)));
            if (pc != null)
                parts.AddRange(UITextExtractor.CleanLines(stat.GetStatModifiersTooltipString(pc, 0)));
            ScreenReaderManager.SpeakInterrupt(string.Join(". ", parts.ToArray()));
        }

        /// <summary>One "{name}: {value}" line per derived stat, in DerivedStatNames order.</summary>
        public static List<string> BuildDerivedStatLines(PC pc)
        {
            return BuildStatLines(pc, DerivedStatNames);
        }

        private static List<string> BuildStatLines(PC pc, string[] statNames)
        {
            var lines = new List<string>();
            if (pc == null) return lines;
            foreach (string statName in statNames)
                lines.Add($"{DerivedStatDisplayName(statName)}: {DerivedStatValueText(pc, statName)}");
            return lines;
        }

        // ========== Header Snapshot (Character Info Menu) ==========

        /// <summary>
        /// Builds the header snapshot as a list of individually-browsable lines.
        /// Each line = one piece of info the always-visible CharacterInfoMenu header shows.
        /// Order: name+level+rank, HP, capacity, money, water, points-available, status effects.
        /// </summary>
        public static List<string> BuildHeaderSnapshotLines(PC pc)
        {
            var lines = new List<string>();
            if (pc == null) return lines;

            var tmpl = pc.pcTemplate;
            if (tmpl != null)
            {
                string name =
                    UITextExtractor.CleanText(Language.Localize(tmpl.displayName, false, false, string.Empty));
                int level = tmpl.GetLevel();
                string rank = UITextExtractor.CleanText(
                    Language.Localize(Table_Leveling.GetRank(level), false, false, string.Empty));
                lines.Add(CharacterTexts.NameLevelRank(name, level, rank));
            }

            if (pc.stats != null)
            {
                float maxHP = pc.stats.GetMaxHP();
                string hp = CharacterTexts.HealthOf(Mathf.RoundToInt(pc.curHP), Mathf.RoundToInt(maxHP));
                if (pc.healthState != PC.HealthState.Healthy)
                    hp += $", {pc.healthState}";
                lines.Add(hp);
            }

            if (pc.pcStats != null)
            {
                int cur = Mathf.CeilToInt(pc.pcStats.CalculateCurrentWeight(true));
                int max = pc.pcStats.GetMaxCarryWeight();
                string note = "";
                if (max > 0)
                {
                    float ratio = (float)cur / max;
                    if (ratio >= 1f) note = CharacterTexts.OverEncumbered;
                    else if (ratio >= 0.8f) note = CharacterTexts.NearCapacity;
                }

                lines.Add(CharacterTexts.CapacityOfPounds(cur, max, note));
            }

            if (MonoBehaviourSingleton<Game>.HasInstance())
            {
                var game = MonoBehaviourSingleton<Game>.GetInstance();
                lines.Add(CharacterTexts.MoneyDollars(game.partyCurrency));
                lines.Add(CharacterTexts.WaterOf(game.water, game.GetMaxWater()));
            }

            if (tmpl != null)
            {
                if (tmpl.availableAttributePoints > 0)
                    lines.Add(CharacterTexts.AttributePointAvailable(tmpl.availableAttributePoints));
                if (tmpl.availableSkillPoints > 0)
                    lines.Add(CharacterTexts.SkillPointAvailable(tmpl.availableSkillPoints));
                if (tmpl.availableTraitPoints > 0)
                    lines.Add(CharacterTexts.PerkPointAvailable(tmpl.availableTraitPoints));
            }

            // Status effects — one line per effect, with full StatusEffectHelper detail
            if (pc.template != null && pc.template.statusEffects != null && pc.template.statusEffects.Count > 0)
            {
                foreach (var eff in pc.template.statusEffects)
                {
                    string line = StatusEffectHelper.BuildEffectLine(eff);
                    if (!string.IsNullOrEmpty(line))
                        lines.Add(CharacterTexts.Status(line));
                }
            }

            return lines;
        }

        /// <summary>
        /// Builds a short "points available" announcement, suitable for the auto-announcement
        /// when entering the Attributes / Skills / Perks tab.
        /// </summary>
        public static string BuildPointsAvailableHint(PC pc, CharacterInfoMenu.InfoPanel panel)
        {
            if (pc == null || pc.pcTemplate == null) return "";
            var tmpl = pc.pcTemplate;
            switch (panel)
            {
                case CharacterInfoMenu.InfoPanel.Attributes:
                    if (tmpl.availableAttributePoints > 0)
                        return CharacterTexts.AttributePointAvailable(tmpl.availableAttributePoints);
                    break;
                case CharacterInfoMenu.InfoPanel.Skills:
                    if (tmpl.availableSkillPoints > 0)
                        return CharacterTexts.SkillPointAvailable(tmpl.availableSkillPoints);
                    break;
                case CharacterInfoMenu.InfoPanel.Traits:
                    if (tmpl.availableTraitPoints > 0)
                        return CharacterTexts.PerkPointAvailable(tmpl.availableTraitPoints);
                    break;
            }

            return "";
        }

        // ========== Combat Snapshot ==========

        /// <summary>
        /// Builds the combat snapshot as a list of individually-browsable lines.
        /// Mirrors the StatDisplayList "Combat" view plus armor.
        /// </summary>
        public static List<string> BuildCombatSnapshotLines(PC pc)
        {
            var lines = new List<string>();
            if (pc == null || pc.pcStats == null) return lines;

            ItemInstance_Weapon weapon = pc.pcStats.GetWeaponInstance();
            if (weapon != null)
                lines.Add(CharacterTexts.Damage(UITextExtractor.CleanText(
                    weapon.GetDamageRangeTooltipString(ItemInstance.CalcType.FULL_ITEM, pc))));

            lines.AddRange(BuildStatLines(pc, new[]
            {
                PCStatsManager.chanceToHit,
                PCStatsManager.criticalHitChance,
                PCStatsManager.chanceToEvade,
                PCStatsManager.armor,
                PCStatsManager.attackRange,
                PCStatsManager.actionPoints,
                PCStatsManager.initiative,
                PCStatsManager.combatSpeed,
            }));

            return lines;
        }

        // ========== Character Summary ==========

        public static void AnnounceCharacterSummary(PC pc)
        {
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.NoCharacterSelected);
                return;
            }

            var parts = new List<string>();

            if (pc.pcTemplate != null)
            {
                string name =
                    UITextExtractor.CleanText(Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
                parts.Add(name);

                string spec = pc.pcTemplate.GetLocalizedSpecialization();
                if (!string.IsNullOrEmpty(spec))
                    parts.Add(UITextExtractor.CleanText(spec));

                parts.Add(CharacterTexts.Level(pc.pcTemplate.level));
            }

            ScreenReaderManager.SpeakInterrupt(string.Join(", ", parts.ToArray()));
        }

        // ========== Party Member Info (browsable panel) ==========

        /// <summary>
        /// Builds the browsable party-member info panel shared by CombatState and MapCursorState.
        /// Health / Weapon / Status sections are identical in both; the combat context adds AP,
        /// Stance and a weapon "jammed" note, while the exploration context shows Level/XP instead.
        /// Single source of truth so the same character is never described two ways.
        /// </summary>
        public static List<string> BuildPartyMemberInfoLines(PC pc, bool combat)
        {
            var lines = new List<string>();
            if (pc == null) return lines;

            // --- Health ---
            float maxHP = pc.stats.GetMaxHP();
            float hpPercent = maxHP > 0 ? (pc.curHP / maxHP) * 100f : 0;
            string healthLine = CharacterTexts.HealthCurHPOfMaxHPHpPercent(Mathf.RoundToInt(pc.curHP),
                Mathf.RoundToInt(maxHP), hpPercent.ToString("F0"));
            if (pc.healthState != PC.HealthState.Healthy)
                healthLine += ", " + pc.healthState.ToString();
            lines.Add(healthLine);

            if (combat)
            {
                // --- AP ---
                lines.Add(CharacterTexts.ApOf(pc.combatActionPointsRemaining, pc.stats.GetActionPoints()));

                // --- Stance / Cover ---
                var stanceParts = new List<string>();
                if (pc.isCrouching) stanceParts.Add(CommonTexts.Crouching);
                if (pc.inCover)
                    stanceParts.Add(pc.coverType == Cover.CoverType.Tall
                        ? CommonTexts.TallCoverInSentence
                        : CommonTexts.ShortCoverInSentence);
                if (pc.isHidden) stanceParts.Add(CommonTexts.Hidden);
                if (stanceParts.Count > 0)
                    lines.Add(CharacterTexts.Stance(string.Join(", ", stanceParts.ToArray())));
            }
            else
            {
                // --- Level / XP ---
                string xpLine = BuildXPAnnouncement(pc);
                if (!string.IsNullOrEmpty(xpLine))
                    lines.Add(xpLine);
            }

            // --- Weapon ---
            string weapon = DescribeWeapon(pc);
            if (weapon != null)
                lines.Add(CharacterTexts.WeaponJammed(weapon, combat && pc.IsJammed() ? CommonTexts.Jammed : ""));

            // --- Status Effects ---
            if (pc.template != null && pc.template.statusEffects != null
                                    && pc.template.statusEffects.Count > 0)
            {
                foreach (var effect in pc.template.statusEffects)
                {
                    string line = StatusEffectHelper.BuildEffectLine(effect);
                    if (!string.IsNullOrEmpty(line))
                        lines.Add(line);
                }
            }

            return lines;
        }

        /// <summary>What someone holds: "9mm pistol, 8 of 12 ammo". Null with nothing in hand.</summary>
        public static string DescribeWeapon(PC pc)
        {
            var weapon = pc.pcStats.GetWeaponInstance();
            if (weapon == null || weapon.template == null) return null;

            string name = UITextExtractor.CleanText(
                Language.Localize(weapon.template.displayName, false, false, string.Empty));
            var ranged = weapon as ItemInstance_WeaponRanged;
            return ranged == null ? name : CharacterTexts.OfAmmo(name, ranged.GetAmmoCount(), pc.pcStats.GetClipSize());
        }

        // ========== XP ==========

        public static string BuildXPAnnouncement(PC pc)
        {
            if (pc == null || pc.pcTemplate == null)
                return null;

            var tmpl = pc.pcTemplate;
            int level = tmpl.GetLevel();

            if (tmpl.IsAtMaxLevel())
                return CharacterTexts.LevelMaxLevelExperience(level, tmpl.GetXP());

            int xpCur = tmpl.GetXP();
            int xpNext = tmpl.GetXPForLevel(level + 1);
            string msg = CharacterTexts.LevelExperienceOf(level, xpCur, xpNext);
            if (pc.CanLevelUp(ignoreHealthState: true))
                msg += CharacterTexts.LevelUpAvailable;
            return msg;
        }

        public static void AnnounceXP(PC pc, bool interrupt = true)
        {
            string msg = BuildXPAnnouncement(pc);
            if (string.IsNullOrEmpty(msg))
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.NoCharacterSelected);
                return;
            }

            if (interrupt) ScreenReaderManager.SpeakInterrupt(msg);
            else ScreenReaderManager.Speak(msg);
        }
    }
}
