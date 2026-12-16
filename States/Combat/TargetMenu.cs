using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Enter on an enemy: a tab with the ways to attack it and a tab with what is known about it.</summary>
    public class TargetMenu
    {
        private readonly CombatAim aim;
        private readonly ActionMenu actions = new ActionMenu("Target menu closed", repeatsChoice: true, sideways: false);
        private readonly ListBrowser infoBrowser;
        private List<string> info = new List<string>();
        private bool showsInfo;
        private Mob target;

        public TargetMenu(CombatAim aim)
        {
            this.aim = aim;
            infoBrowser = new ListBrowser(() => info.Count,
                () => ScreenReaderManager.SpeakInterrupt(CurrentInfo()), sideways: false);
        }

        public bool IsOpen => actions.IsOpen;

        public void Open(Mob enemy)
        {
            target = enemy;
            showsInfo = false;
            actions.Actions.Clear();
            TargetActions.Fill(actions.Actions, enemy, aim);

            string name = ObjectNames.OfMob(enemy);
            if (actions.Actions.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("No actions available against " + name);
                return;
            }

            string ammo = GetAmmoStats(CombatFacts.CurrentActor() as PC);
            if (!string.IsNullOrEmpty(ammo)) name += ", " + ammo;
            actions.Open(name + ", Actions tab, " + actions.Actions.Count + " actions, left or right for Info");
        }

        public void Reset()
        {
            actions.Reset();
            target = null;
        }

        public void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                SwitchTab();
            }
            else if (showsInfo ? infoBrowser.HandleKeys() : actions.HandleKeys())
            {
                return;
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if (!showsInfo) actions.ExecuteCurrent();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                actions.Close();
                EventManager.ignoreNextBack = true;
            }
        }

        private void SwitchTab()
        {
            showsInfo = !showsInfo;
            if (!showsInfo)
            {
                actions.Open("Actions, " + actions.Actions.Count + " items");
                return;
            }
            infoBrowser.Index = 0;
            string first = CurrentInfo();
            ScreenReaderManager.SpeakInterrupt("Info, " + info.Count + " items. " + first);
        }

        // Read from the enemy again each time: health and cover change while the menu is open.
        private string CurrentInfo()
        {
            info = InfoLines(target);
            infoBrowser.Index = Mathf.Clamp(infoBrowser.Index, 0, info.Count - 1);
            return info[infoBrowser.Index] + ", " + (infoBrowser.Index + 1) + " of " + info.Count;
        }

        /// <summary>
        /// Returns loaded ammo stats: penetration, expansion, and armor reduction.
        /// </summary>
        private static string GetAmmoStats(PC pc)
        {
            if (pc == null) return null;
            try
            {
                var ranged = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
                if (ranged == null || ranged.currentAmmo == null) return null;

                var ammoTemplate = ranged.currentAmmo.template as ItemTemplate_Ammo;
                if (ammoTemplate == null) return null;

                var parts = new List<string>();
                if (ammoTemplate.armorPenetration > 0)
                    parts.Add(ammoTemplate.armorPenetration + " penetration");
                if (ammoTemplate.piercedArmorMultiplier != 1f)
                    parts.Add("x" + (ammoTemplate.piercedArmorMultiplier * 100f).ToString("0") + "% when armor is pierced");
                if (ammoTemplate.armorReduction > 0)
                    parts.Add(ammoTemplate.armorReduction + " armor reduction");

                if (parts.Count == 0) return null;
                return string.Join(", ", parts.ToArray());
            }
            catch
            {
                return null;
            }
        }

        private static List<string> InfoLines(Mob target)
        {
            var lines = new List<string>();

            try
            {
                // Name and type
                string name = ObjectNames.OfMob(target);
                string mobType = "";
                if (target.template != null)
                {
                    var mt = target.template.mobType;
                    if (mt == MobTemplate.MobType.Human) mobType = "human";
                    else if (mt == MobTemplate.MobType.Animal) mobType = "animal";
                    else if (mt == MobTemplate.MobType.Synth) mobType = "synth";
                    else mobType = mt.ToString().ToLower();
                }
                string nameEntry = name;
                if (!string.IsNullOrEmpty(mobType))
                    nameEntry += ", " + mobType;
                if (target is NPC && (target as NPC).isPartyFollower)
                    nameEntry += ", party follower";
                lines.Add(nameEntry);

                // HP
                float maxHP = target.stats.GetMaxHP();
                float curHP = Mathf.Max(target.curHP, 0f);
                if (maxHP > 0)
                {
                    float pct = (curHP / maxHP) * 100f;
                    lines.Add("Health: " + curHP.ToString("F0") + " of "
                        + maxHP.ToString("F0") + ", " + pct.ToString("F0") + "%");
                }

                // Armor and evasion
                int armor = Mathf.Max(target.stats.GetArmor(), 0);
                int evasion = Mathf.Clamp(target.stats.GetChanceToEvade(), 0, 100);
                lines.Add("Armor: " + armor);
                lines.Add("Evasion: " + evasion + "%");

                // Conductive (takes extra electrical damage)
                if (target.template is NPCTemplate)
                {
                    var npcTemplate = target.template as NPCTemplate;
                    if (npcTemplate.conductive)
                        lines.Add("Conductive: takes extra electrical damage");
                }

                // Enemy weapon
                var weaponTemplate = target.stats.GetWeaponTemplate();
                if (weaponTemplate != null)
                {
                    string weapName = UITextExtractor.CleanText(
                        Language.Localize(weaponTemplate.displayName, false, false, string.Empty));
                    string rangeCategory = target.stats.GetAttackRangeString();
                    lines.Add("Weapon: " + weapName + ", " + weaponTemplate.minDamage
                        + " to " + weaponTemplate.maxDamage + " damage, " + rangeCategory + " range");
                }

                // AP and initiative
                int ap = target.stats.GetActionPoints();
                lines.Add("Action points: " + ap);
                if (MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
                    lines.Add("AP remaining this turn: " + target.combatActionPointsRemaining);

                lines.Add("Combat initiative: " + target.stats.GetInitiative());

                // Cover state
                if (target.inCover)
                {
                    string coverType = target.coverType == Cover.CoverType.Tall ? "tall" : "short";
                    lines.Add("In " + coverType + " cover");
                }

                if (target.isCrouching)
                    lines.Add("Crouching");

                // Distance from current actor
                Mob actor = CombatFacts.CurrentActor();
                if (actor != null)
                {
                    string distStr = TileCoordinateSystem.GetDistanceText(actor.transform.position, target.transform.position);
                    lines.Add("Distance: " + distStr);

                    // Height advantage — the exact +25/-15 hit bonus the active character
                    // gets firing at this target (Mob.GetChanceToHitEnvironmentBonus).
                    string tactical = ElevationHelper.DescribeTactical(
                        actor.transform.position.y, target.transform.position.y);
                    if (tactical != null)
                        lines.Add(tactical);
                }

                // Status effects
                if (target.template != null && target.template.statusEffects != null)
                {
                    foreach (var effect in target.template.statusEffects)
                    {
                        string line = Helpers.StatusEffectHelper.BuildEffectLine(effect);
                        if (!string.IsNullOrEmpty(line))
                            lines.Add("Effect: " + line);
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Combat] BuildTargetInfoLines error: {ex.Message}");
                if (lines.Count == 0)
                    lines.Add("Info unavailable");
            }
            return lines;
        }
    }
}
