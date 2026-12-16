using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// Shared announcement helpers for character-related UI components.
    /// Used by both CharacterState (character creation) and CharacterInfoState (in-game character sheet).
    /// </summary>
    /// <remarks>
    /// Split across multiple files via <c>partial</c>. This file contains:
    /// reflection cache + DerivedStatNames + EnsureReflectionCached + per-control
    /// announcement builders (attribute / skill / trait editor; generic GameObject)
    /// + the buff/debuff/cap helpers those announcements use.
    ///
    /// Other partials:
    /// <list type="bullet">
    ///   <item><c>CharacterAnnouncementHelper.StatDescriptions.cs</c> — stat &amp; trait description builders, description-panel previews</item>
    ///   <item><c>CharacterAnnouncementHelper.Snapshots.cs</c> — derived stats, header / combat snapshots, character summary, XP</item>
    ///   <item><c>CharacterAnnouncementHelper.ValueAdjustment.cs</c> — AdjustAttribute / AdjustSkill / ToggleTrait</item>
    /// </list>
    /// </remarks>
    public static partial class CharacterAnnouncementHelper
    {
        // Reflection caches
        private static bool reflectionCached = false;
        internal static FieldInfo skillEditorPcField;
        internal static FieldInfo skillEditorAvailabilityField;
        internal static FieldInfo attrEditorPcField;
        internal static FieldInfo attrEditorAvailabilityField;
        internal static FieldInfo traitEditorTraitField;
        internal static FieldInfo pressedCallbackField;
        internal static FieldInfo traitsPanelPlayerField;

        // CHA_DescriptionPanel.BuildTraitUnlockString(string): the perks a stat unlocks, per level
        internal static MethodInfo descPanelBuildTraitUnlockByNameMethod;

        /// <summary>
        /// The derived stats in the order CHA_AttributePanel shows them, plus armor. Read on every
        /// call: the patch fills the PCStatsManager names when the game starts.
        /// </summary>
        public static string[] DerivedStatNames
        {
            get
            {
                return new[]
                {
                    PCStatsManager.actionPoints,
                    PCStatsManager.bonusRangedHitChance,
                    PCStatsManager.criticalHitChance,
                    PCStatsManager.initiative,
                    PCStatsManager.chanceToEvade,
                    PCStatsManager.maxHitpoints,
                    PCStatsManager.conPerLevel,
                    PCStatsManager.armor,
                    PCStatsManager.combatSpeed,
                    PCStatsManager.skillPointsPerLevel,
                    PCStatsManager.maxCarryWeight
                };
            }
        }

        public static void EnsureReflectionCached()
        {
            if (reflectionCached) return;

            var flags = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;

            skillEditorPcField = typeof(CHA_SkillEditor).GetField("pc", flags);
            skillEditorAvailabilityField = typeof(CHA_SkillEditor).GetField("tableAvailability", flags);
            attrEditorPcField = typeof(CHA_AttributeEditor).GetField("pc", flags);
            attrEditorAvailabilityField = typeof(CHA_AttributeEditor).GetField("tableAvailability", flags);

            traitEditorTraitField = typeof(CHA_TraitEditor).GetField("trait", flags);
            pressedCallbackField = typeof(CHA_TraitEditor).GetField("pressedCallback", flags);
            // CHA_TraitsPanel.player is the PC the panel was populated for — the same field the
            // game's own OnTraitEditorPressed uses to decide Purchased/RequirementsNotMet.
            traitsPanelPlayerField = typeof(CHA_TraitsPanel).GetField("player", flags);

            // BuildTraitUnlockString has multiple overloads — we want the (string) one
            foreach (var m in typeof(CHA_DescriptionPanel).GetMethods(flags))
            {
                if (m.Name != "BuildTraitUnlockString") continue;
                var p = m.GetParameters();
                if (p.Length == 1 && p[0].ParameterType == typeof(string))
                {
                    descPanelBuildTraitUnlockByNameMethod = m;
                    break;
                }
            }

            reflectionCached = true;
            ModLog.Debug("[CharacterAnnouncementHelper] Reflection cached");
        }

        // ========== Control Announcements ==========

        public static string GetAttributeEditorAnnouncement(CHA_AttributeEditor editor)
        {
            EnsureReflectionCached();
            try
            {
                string name = UITextExtractor.CleanText(editor.nameLabel.text);
                int value = editor.GetDisplayValue();

                var parts = new List<string>();

                // Value, optionally with cap if reduced
                int maxValue = GetAttributeMaxValue(editor);
                if (maxValue > 0 && maxValue < 10)
                    parts.Add($"{name}, {value} of {maxValue}");
                else
                    parts.Add($"{name}, {value}");

                // Buffed/debuffed, naming *why* and always giving the magnitude.
                AppendModifierClause(parts, GetEditorPC(editor), editor.attribute, editor.valueLabel);

                // Textual rating from descriptionLabel ("Excellent" / "Good" / "Average" / "Poor")
                if (editor.descriptionLabel != null && !string.IsNullOrEmpty(editor.descriptionLabel.text))
                {
                    string rating = UITextExtractor.CleanText(editor.descriptionLabel.text);
                    if (!string.IsNullOrEmpty(rating))
                        parts.Add(rating);
                }

                parts.Add("attribute");
                return string.Join(", ", parts.ToArray());
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CharacterAnnouncementHelper] Error announcing attribute: {ex.Message}");
                return "Attribute";
            }
        }

        public static string GetSkillEditorAnnouncement(CHA_SkillEditor editor)
        {
            EnsureReflectionCached();
            try
            {
                string name = UITextExtractor.CleanText(editor.nameLabel.text);
                int value = editor.GetDisplayValue();

                var parts = new List<string>();

                // Level, optionally with cap if reduced below 10
                int skillCap = GetSkillCap(editor);
                if (skillCap > 0 && skillCap < 10)
                    parts.Add($"{name}, level {value} of {skillCap}");
                else
                    parts.Add($"{name}, level {value}");

                if (editor.valueLabel.color == GUIManager.unlearnedTextColor)
                    parts.Add("unlearned");
                else
                    AppendModifierClause(parts, GetEditorPC(editor), editor.skill, editor.valueLabel);

                parts.Add("skill");
                return string.Join(", ", parts.ToArray());
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CharacterAnnouncementHelper] Error announcing skill: {ex.Message}");
                return "Skill";
            }
        }

        // ========== Buff/Debuff/Cap Helpers ==========

        internal static PC GetEditorPC(CHA_SkillEditor editor)
        {
            EnsureReflectionCached();
            return (PC)skillEditorPcField.GetValue(editor);
        }

        internal static PC GetEditorPC(CHA_AttributeEditor editor)
        {
            EnsureReflectionCached();
            return (PC)attrEditorPcField.GetValue(editor);
        }

        /// <summary>
        /// The highest value a trait penalty leaves open, from the editor's own availability table.
        /// </summary>
        private static int HighestOpenValue(ValueAvailability[] availability, ValueAvailability closed)
        {
            int highest = availability.Length - 1;
            while (highest > 0 && availability[highest] == closed) highest--;
            return highest;
        }

        private static int GetAttributeMaxValue(CHA_AttributeEditor editor)
        {
            return HighestOpenValue((ValueAvailability[])attrEditorAvailabilityField.GetValue(editor),
                ValueAvailability.Unavailable_Penalty);
        }

        private static int GetSkillCap(CHA_SkillEditor editor)
        {
            return Math.Min(GetEditorPC(editor).GetSkillLimit(editor.skill),
                HighestOpenValue((ValueAvailability[])skillEditorAvailabilityField.GetValue(editor),
                    ValueAvailability.Unavailable_Penalty));
        }

        /// <summary>
        /// Appends "buffed" or "debuffed" with the game's own list of what changes the value. Whether
        /// it is changed is read from the colour the game gave the value, so the spoken state is
        /// always the one on screen.
        /// </summary>
        private static void AppendModifierClause(List<string> parts, PC pc, BaseStat stat, UILabel valueLabel)
        {
            string word = valueLabel.color == GUIManager.debuffedTextColor ? "debuffed"
                : valueLabel.color == GUIManager.buffedTextColor ? "buffed" : null;
            if (word == null) return;

            // The character's own points are no modifier: leave the stat and the template out.
            List<string> sources = UITextExtractor.CleanLines(
                stat.GetStatModifiersTooltipString(pc, 0, "", "", false, pc.pcTemplate));
            parts.Add(sources.Count == 0 ? word : word + " by " + string.Join(", ", sources.ToArray()));
        }

        public static string GetTraitEditorAnnouncement(CHA_TraitEditor editor)
        {
            EnsureReflectionCached();
            try
            {
                Trait trait = traitEditorTraitField != null
                    ? traitEditorTraitField.GetValue(editor) as Trait
                    : null;

                string name = ResolveTraitName(editor, trait);
                bool isChecked = editor.checkbox != null && editor.checkbox.value;
                bool isLocked = editor.checkboxButton != null && !editor.checkboxButton.isEnabled && !isChecked;

                var parts = new List<string> { name };

                // Lifecycle state — match what a sighted user sees from the description panel
                string availability = GetTraitAvailabilityState(editor, trait, isChecked, isLocked);
                if (!string.IsNullOrEmpty(availability))
                    parts.Add(availability);
                else
                    parts.Add(isChecked ? "selected" : "not selected");

                // Inline the short effects text so a quirk reads as "Name, available, +1
                // Intelligence, quirk" — the player can tell what it does without pressing I
                // (which still opens the full breakdown for the longer details).
                string inlineEffects = GetTraitInlineEffects(trait);
                if (!string.IsNullOrEmpty(inlineEffects))
                    parts.Add(inlineEffects);

                parts.Add("quirk");
                return string.Join(", ", parts.ToArray());
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CharacterAnnouncementHelper] Error announcing trait: {ex.Message}");
                return "Trait";
            }
        }

        private static string ResolveTraitName(CHA_TraitEditor editor, Trait trait)
        {
            if (trait != null && !string.IsNullOrEmpty(trait.displayName))
                return UITextExtractor.CleanText(Language.Localize(trait.displayName, false, false, string.Empty));

            string name = null;
            var nameBtn = editor.nameButton;
            if (nameBtn != null)
            {
                var label = nameBtn.GetComponentInChildren<UILabel>();
                if (label != null)
                    name = UITextExtractor.CleanText(label.text);
            }
            // The "no quirk" placeholder
            if (editor.nameLabel != null && !string.IsNullOrEmpty(editor.nameLabel.text) && string.IsNullOrEmpty(name))
                name = UITextExtractor.CleanText(editor.nameLabel.text);
            return string.IsNullOrEmpty(name) ? "Unknown trait" : name;
        }

        /// <summary>
        /// Short, one-line effects text for a trait/quirk, spoken inline on its navigation
        /// announcement. Prefers the concise effectsDescription (the mechanical summary,
        /// e.g. "+1 to Intelligence"); falls back to the flavour description. Newlines are
        /// flattened so it stays a single spoken clause. Returns "" for the "no quirk"
        /// placeholder or when neither field is set.
        /// </summary>
        private static string GetTraitInlineEffects(Trait trait)
        {
            if (trait == null) return "";
            try
            {
                string text = "";
                if (!string.IsNullOrEmpty(trait.effectsDescription))
                    text = UITextExtractor.CleanText(
                        Language.Localize(trait.effectsDescription, false, false, string.Empty));
                if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(trait.description))
                    text = UITextExtractor.CleanText(
                        Language.Localize(trait.description, false, false, string.Empty));
                if (string.IsNullOrEmpty(text)) return "";
                return text.Replace("\r\n", " ").Replace("\n", " ").Trim();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CharacterAnnouncementHelper] Error building inline trait effects: {ex.Message}");
                return "";
            }
        }

        /// <summary>
        /// The PC a perk panel is displaying. Reads CHA_TraitsPanel.player, which is set in
        /// PopulateData and is what the game itself tests requirements against.
        /// Game.GetFirstSelectedPC() is NOT a substitute — it returns the party leader, so on
        /// any other party member's sheet every skill-gated perk reads as unavailable.
        /// Falls back to the leader only when there is no panel to ask.
        /// </summary>
        public static PC GetTraitsPanelPC(CHA_TraitsPanel panel)
        {
            EnsureReflectionCached();

            if (panel != null && traitsPanelPlayerField != null)
            {
                var pc = traitsPanelPlayerField.GetValue(panel) as PC;
                if (pc != null) return pc;
            }

            return MonoBehaviourSingleton<Game>.HasInstance()
                ? MonoBehaviourSingleton<Game>.GetInstance().GetFirstSelectedPC()
                : null;
        }

        /// <summary>
        /// Mirrors CHA_TraitsPanel.OnTraitEditorPressed availability logic so the user
        /// learns whether the perk is purchasable before trying to toggle it.
        /// </summary>
        private static string GetTraitAvailabilityState(CHA_TraitEditor editor, Trait trait, bool isChecked, bool isLocked)
        {
            try
            {
                if (trait == null)
                    return ""; // "no quirk" placeholder — no availability text

                if (isChecked)
                    return "purchased";

                bool inCC = MonoBehaviourSingleton<HUD_Controller>.HasInstance() == false
                            && MonoBehaviourSingleton<HUD_WorldMapController>.HasInstance() == false;
                if (inCC)
                    return isLocked ? "locked" : "available";

                // The panel that owns this editor knows both the PC it was populated for and
                // the points left. The PC must come from the panel, not from the party leader —
                // the character screen can be showing any party member.
                var panel = NGUITools.FindInParents<CHA_TraitsPanel>(editor.gameObject);

                var pc = GetTraitsPanelPC(panel);
                if (pc == null || pc.pcTemplate == null)
                    return isLocked ? "locked" : "";

                if (pc.pcTemplate.HasTrait(trait.name))
                    return "purchased";

                int pointsRemaining = panel != null ? panel.GetPointsRemaining() : -1;

                if (pointsRemaining == 0)
                    return "insufficient perk points";

                if (!pc.pcTemplate.CanAcquireTrait(trait))
                    return "requirements not met";

                return isLocked ? "locked" : "available";
            }
            catch { return isLocked ? "locked" : ""; }
        }

        /// <summary>
        /// Gets announcement text for a generic GameObject based on its component type.
        /// Handles CHA_AttributeEditor, CHA_SkillEditor, CHA_TraitEditor, UIButton, UILabel.
        /// Does NOT handle CharacterScreen-specific types (CHA_PartyEntry, CHA_PremadeCharacterEntry, UIInput, UIPopupList).
        /// </summary>
        public static string GetControlAnnouncement(GameObject obj)
        {
            if (obj == null) return null;

            var attrEditor = obj.GetComponent<CHA_AttributeEditor>();
            if (attrEditor != null)
                return GetAttributeEditorAnnouncement(attrEditor);

            var skillEditor = obj.GetComponent<CHA_SkillEditor>();
            if (skillEditor != null)
                return GetSkillEditorAnnouncement(skillEditor);

            var traitEditor = obj.GetComponent<CHA_TraitEditor>();
            if (traitEditor != null)
                return GetTraitEditorAnnouncement(traitEditor);

            // Generic button
            var button = obj.GetComponent<UIButton>();
            if (button != null)
            {
                UILabel btnLabel = obj.GetComponentInChildren<UILabel>();
                string text = btnLabel != null ? UITextExtractor.CleanText(btnLabel.text) : "";
                if (string.IsNullOrEmpty(text))
                {
                    text = obj.name.Replace("Button", "").Replace("button", "").Trim();
                    if (string.IsNullOrEmpty(text)) text = obj.name;
                }
                return $"{text}, button";
            }

            // Last resort: label text
            UILabel anyLabel = obj.GetComponentInChildren<UILabel>();
            if (anyLabel != null)
                return UITextExtractor.CleanText(anyLabel.text);

            return obj.name;
        }
    }
}
