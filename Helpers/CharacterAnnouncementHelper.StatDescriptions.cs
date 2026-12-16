using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    // Stat- and trait-description builders for the info browser, plus the
    // CHA_DescriptionPanel reflection helpers that surface "+1 preview" /
    // "perks unlocked" text. See CharacterAnnouncementHelper.cs for the rest of
    // the partial class.
    public static partial class CharacterAnnouncementHelper
    {
        // ========== Stat Descriptions ==========

        /// <summary>
        /// An attribute or skill as individually-browsable lines: name and value, the description,
        /// then the game's own tooltips for the current value and the next one, and the perks the
        /// stat unlocks.
        /// </summary>
        public static List<string> BuildStatDescriptionLines(GameObject obj)
        {
            var lines = new List<string>();
            if (obj == null) return lines;

            var attribute = obj.GetComponent<CHA_AttributeEditor>();
            if (attribute != null)
                AppendAttributeDescription(lines, attribute);

            var skill = obj.GetComponent<CHA_SkillEditor>();
            if (skill != null)
                AppendSkillDescription(lines, skill);

            return lines;
        }

        private static void AppendAttributeDescription(List<string> lines, CHA_AttributeEditor editor)
        {
            PC pc = GetEditorPC(editor);
            Attribute attribute = editor.attribute;
            int value = editor.GetDisplayValue();

            lines.Add($"{UITextExtractor.CleanText(editor.nameLabel.text)}, {value}, {UITextExtractor.CleanText(editor.descriptionLabel.text)}");
            AppendDescription(lines, attribute);
            AppendSection(lines, $"At level {value}", attribute.GetValueDescriptionTooltipString(
                pc, 0, false, 0, ValueAvailability.Purchased, BaseStat.TooltipDisplayTraitModifiers.ALL, false));

            int next = editor.GetAdjustedBaseValue() + 1;
            if (next <= Attribute.MaxValue)
            {
                var availability = ((ValueAvailability[])attrEditorAvailabilityField.GetValue(editor))[next];
                AppendSection(lines, NextLevelTitle(next, availability), attribute.GetValueDescriptionTooltipString(
                    pc, next - pc.GetAttributeValue(attribute.name, true), true, editor.GetPointCost(next),
                    availability, BaseStat.TooltipDisplayTraitModifiers.NONE));
            }
            lines.AddRange(BuildStatPerksUnlocked(attribute.name));
        }

        private static void AppendSkillDescription(List<string> lines, CHA_SkillEditor editor)
        {
            PC pc = GetEditorPC(editor);
            Skill skill = editor.skill;
            int value = editor.GetDisplayValue();

            lines.Add($"{UITextExtractor.CleanText(editor.nameLabel.text)}, level {value}");
            if (skill.IsUnknown) return;

            AppendDescription(lines, skill);
            AppendSection(lines, $"At level {value}", skill.GetValueDescriptionTooltipString(
                pc, 0, false, 0, ValueAvailability.Purchased, BaseStat.TooltipDisplayTraitModifiers.ALL, false, true));

            int next = editor.GetAdjustedBaseValue() + 1;
            if (next <= Skill.MaxValue)
            {
                var availability = ((ValueAvailability[])skillEditorAvailabilityField.GetValue(editor))[next];
                AppendSection(lines, NextLevelTitle(next, availability), skill.GetValueDescriptionTooltipString(
                    pc, next - pc.GetSkillLevel(skill.name, true), true, editor.GetPointCost(next),
                    availability, BaseStat.TooltipDisplayTraitModifiers.NONE));
            }
            lines.AddRange(BuildStatPerksUnlocked(skill.name));
        }

        /// <summary>The game shows a level you cannot pay for in red; say it.</summary>
        private static string NextLevelTitle(int level, ValueAvailability availability)
        {
            return $"Next level {level}" + (availability == ValueAvailability.Unavailable_LackingPoints ? ", not enough points" : "");
        }

        /// <summary>The prose per sentence; the lists of strengths and weaknesses per line.</summary>
        private static void AppendDescription(List<string> lines, BaseStat stat)
        {
            foreach (string line in UITextExtractor.CleanLines(Language.Localize(stat.description)))
                AppendSentences(lines, line);
        }

        private static void AppendSection(List<string> lines, string title, string tooltip)
        {
            List<string> section = UITextExtractor.CleanLines(tooltip);
            if (section.Count == 0) return;
            section[0] = title + ": " + section[0];
            lines.AddRange(section);
        }

        /// <summary>
        /// Splits a prose description block into one line per sentence so the player can
        /// browse it Up/Down instead of hearing one long uninterrupted read. Sentence
        /// boundaries are "period/question/exclamation followed by whitespace"; a short
        /// single-sentence description stays as one line.
        /// </summary>
        private static void AppendSentences(List<string> lines, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string flat = text.Replace("\r\n", " ").Replace("\n", " ").Trim();
            if (flat.Length == 0) return;

            var current = new System.Text.StringBuilder();
            for (int i = 0; i < flat.Length; i++)
            {
                char c = flat[i];
                current.Append(c);
                bool isTerminator = c == '.' || c == '!' || c == '?';
                bool nextIsSpace = i + 1 >= flat.Length || char.IsWhiteSpace(flat[i + 1]);
                // Avoid splitting on a decimal point like "1.6" (digit on both sides).
                bool decimalPoint = c == '.' && i > 0 && char.IsDigit(flat[i - 1])
                                    && i + 1 < flat.Length && char.IsDigit(flat[i + 1]);
                if (isTerminator && nextIsSpace && !decimalPoint)
                {
                    string sentence = current.ToString().Trim();
                    if (sentence.Length > 0) lines.Add(sentence);
                    current.Length = 0;
                }
            }
            string tail = current.ToString().Trim();
            if (tail.Length > 0) lines.Add(tail);
        }

        // ========== Description Panel Previews ==========

        private static CHA_DescriptionPanel FindAnyDescriptionPanel()
        {
            // The Build* methods we invoke don't depend on instance state,
            // so any CHA_DescriptionPanel in the scene works — active or not.
            // We try the in-game / character-creation menus' sub-panels first,
            // then fall back to a scene-wide scan including inactive objects.
            try
            {
                var infoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
                if (infoMenu != null)
                {
                    if (infoMenu.attributePanel != null && infoMenu.attributePanel.descriptionPanel != null)
                        return infoMenu.attributePanel.descriptionPanel;
                    if (infoMenu.skillPanel != null && infoMenu.skillPanel.descriptionPanel != null)
                        return infoMenu.skillPanel.descriptionPanel;
                    if (infoMenu.traitPanel != null && infoMenu.traitPanel.descriptionPanel != null)
                        return infoMenu.traitPanel.descriptionPanel;
                    if (infoMenu.dossierPanel != null && infoMenu.dossierPanel.descriptionPanel != null)
                        return infoMenu.dossierPanel.descriptionPanel;
                }

                var charScreen = CharacterScreen.instance;
                if (charScreen != null)
                {
                    if (charScreen.attributePanel != null && charScreen.attributePanel.descriptionPanel != null)
                        return charScreen.attributePanel.descriptionPanel;
                    if (charScreen.skillPanel != null && charScreen.skillPanel.descriptionPanel != null)
                        return charScreen.skillPanel.descriptionPanel;
                    if (charScreen.traitsPanel != null && charScreen.traitsPanel.descriptionPanel != null)
                        return charScreen.traitsPanel.descriptionPanel;
                }
            }
            catch (Exception ex) { MelonLogger.Warning($"[CharacterAnnouncementHelper] FindAnyDescriptionPanel menu lookup failed: {ex.Message}"); }

            // Active first, then any
            var active = UnityEngine.Object.FindObjectOfType<CHA_DescriptionPanel>();
            if (active != null) return active;

            var all = Resources.FindObjectsOfTypeAll<CHA_DescriptionPanel>();
            return (all != null && all.Length > 0) ? all[0] : null;
        }

        /// <summary>
        /// The "Perks" list of the description panel: what this stat unlocks, per level.
        /// </summary>
        private static List<string> BuildStatPerksUnlocked(string statName)
        {
            var panel = FindAnyDescriptionPanel();
            if (panel == null) return new List<string>();
            return UITextExtractor.CleanLines(
                descPanelBuildTraitUnlockByNameMethod.Invoke(panel, new object[] { statName }) as string);
        }

        // ========== Trait Descriptions ==========

        /// <summary>
        /// Reads the private Trait reference off a CHA_TraitEditor via the cached reflection.
        /// Returns null if unavailable.
        /// </summary>
        public static Trait GetTraitFromEditor(CHA_TraitEditor editor)
        {
            EnsureReflectionCached();
            if (editor == null || traitEditorTraitField == null) return null;
            return traitEditorTraitField.GetValue(editor) as Trait;
        }

        /// <summary>
        /// A perk or quirk as individually-browsable lines, from the texts CHA_DescriptionPanel shows.
        /// <paramref name="pc"/> is the character the requirements are tested against; callers pass the
        /// PC whose sheet is open, since the party leader would mark them against the wrong character.
        /// </summary>
        public static List<string> BuildTraitDescriptionLines(Trait trait, PC pc = null)
        {
            var lines = new List<string>();
            if (trait == null) return lines;

            if (pc == null)
                pc = MonoBehaviourSingleton<Game>.GetInstance().GetFirstSelectedPC();

            lines.Add(UITextExtractor.CleanText(Language.Localize(trait.displayName)));
            lines.AddRange(UITextExtractor.CleanLines(trait.GetDescriptionTooltipString()));
            lines.AddRange(UITextExtractor.CleanLines(trait.GetEffectsDescriptionTooltipString()));
            lines.AddRange(GameTooltip.RequirementLines(trait.GetRequirementsTooltipString(pc)));
            lines.AddRange(UITextExtractor.CleanLines(trait.GetUnlockTooltipString(pc)));
            return lines;
        }
    }
}
