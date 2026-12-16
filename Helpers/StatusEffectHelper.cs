using System;
using System.Collections.Generic;
using MelonLoader;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// Builds accessible status effect descriptions matching the info shown
    /// in the game's StatusEffectTooltip.
    /// </summary>
    public static class StatusEffectHelper
    {
        /// <summary>
        /// Build a full accessible description for a single status effect,
        /// mirroring the information the game shows in its tooltip.
        /// </summary>
        public static string BuildEffectLine(StatusEffect effect)
        {
            if (effect == null) return null;

            // --- Name ---
            string effectName = null;
            if (!string.IsNullOrEmpty(effect.displayName))
            {
                effectName = UITextExtractor.CleanText(
                    Language.Localize(effect.displayName, false, false, string.Empty));
            }
            if (string.IsNullOrEmpty(effectName))
                effectName = effect.name;
            if (string.IsNullOrEmpty(effectName))
                return null;

            var parts = new List<string>();
            parts.Add(effectName);

            // --- Effect class (type) ---
            try
            {
                string effectType = StatusEffect.GetEffectTypeDisplayName(effect.effectClass);
                string cleanType = UITextExtractor.CleanText(effectType);
                if (!string.IsNullOrEmpty(cleanType)
                    && !cleanType.Equals("Unknown", StringComparison.OrdinalIgnoreCase)
                    && !cleanType.Equals(effectName, StringComparison.OrdinalIgnoreCase))
                {
                    parts.Add(cleanType);
                }
            }
            catch (Exception ex) { MelonLogger.Warning($"[StatusEffectHelper] BuildEffectLine effect-type section failed: {ex.Message}"); }

            // --- Buff / debuff ---
            parts.Add(effect.positiveEffect ? "buff" : "debuff");

            // --- Description ---
            try
            {
                if (!string.IsNullOrEmpty(effect.description) && effect.description != string.Empty)
                {
                    string desc = UITextExtractor.CleanText(
                        Language.Localize(effect.description, false, false, string.Empty));
                    if (!string.IsNullOrEmpty(desc))
                        parts.Add(desc);
                }
            }
            catch (Exception ex) { MelonLogger.Warning($"[StatusEffectHelper] BuildEffectLine description section failed: {ex.Message}"); }

            // --- HP change over time, stat modifiers, loss of control ---
            parts.AddRange(UITextExtractor.CleanLines(effect.GetTooltipModifiersString(0, false)));

            // --- Duration remaining ---
            try
            {
                if (effect.expiresByTurns && effect.turnsRemaining > 0)
                {
                    string turnWord = effect.turnsRemaining == 1 ? "turn" : "turns";
                    parts.Add(effect.turnsRemaining + " " + turnWord + " remaining");
                }
                else if (effect.expires)
                {
                    ulong msRemaining = effect.GetMillisecondsRemaining();
                    if (msRemaining > 0)
                    {
                        int secondsLeft = (int)(msRemaining / 1000);
                        if (secondsLeft > 0)
                        {
                            string secWord = secondsLeft == 1 ? "second" : "seconds";
                            parts.Add(secondsLeft + " " + secWord + " remaining");
                        }
                    }
                }
            }
            catch (Exception ex) { MelonLogger.Warning($"[StatusEffectHelper] BuildEffectLine duration section failed: {ex.Message}"); }

            // --- Removal info ---
            try
            {
                if (effect.surgeonCanRemove)
                    parts.Add("removable by surgeon or item");
                else if (effect.cannotBeRemoved)
                    parts.Add("cannot be removed");
            }
            catch (Exception ex) { MelonLogger.Warning($"[StatusEffectHelper] BuildEffectLine removal-info section failed: {ex.Message}"); }

            return string.Join(", ", parts.ToArray());
        }
    }
}
