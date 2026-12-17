using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Enter on an enemy: a tab with the ways to attack it and a tab with what is known about it.</summary>
    public class TargetMenu
    {
        private readonly CombatAim aim;

        private readonly ActionMenu actions =
            new ActionMenu(FightTexts.TargetMenuClosed, repeatsChoice: true, sideways: false);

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

        public void Open(Mob enemy, string startsWith = "")
        {
            target = enemy;
            showsInfo = false;
            actions.Actions.Clear();
            TargetActions.Fill(actions.Actions, enemy, aim);

            string name = ObjectNames.OfMob(enemy);
            if (actions.Actions.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(FightTexts.NoActionsAvailableAgainst(name));
                return;
            }

            string ammo = GetAmmoStats(CombatFacts.CurrentActor() as PC);
            if (!string.IsNullOrEmpty(ammo)) name += ", " + ammo;
            actions.Open(FightTexts.ActionsTabActionsLeftOr(name, actions.Actions.Count), startsWith);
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
                actions.Open(FightTexts.ActionsItems(actions.Actions.Count));
                return;
            }

            infoBrowser.Index = 0;
            string first = CurrentInfo();
            ScreenReaderManager.SpeakInterrupt(FightTexts.InfoItems(info.Count, first));
        }

        // Read from the enemy again each time: health and cover change while the menu is open.
        private string CurrentInfo()
        {
            info = InfoLines(target);
            infoBrowser.Index = Mathf.Clamp(infoBrowser.Index, 0, info.Count - 1);
            return FightTexts.InfoIndexOfCount(info[infoBrowser.Index], infoBrowser.Index + 1, info.Count);
        }

        /// <summary>
        /// Returns loaded ammo stats: penetration, expansion, and armor reduction.
        /// </summary>
        private static string GetAmmoStats(PC pc)
        {
            if (pc == null) return null;
            var ranged = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
            if (ranged == null || ranged.currentAmmo == null) return null;

            var ammoTemplate = ranged.currentAmmo.template as ItemTemplate_Ammo;
            if (ammoTemplate == null) return null;

            var parts = new List<string>();
            if (ammoTemplate.armorPenetration > 0)
                parts.Add(FightTexts.Penetration(ammoTemplate.armorPenetration));
            if (ammoTemplate.piercedArmorMultiplier != 1f)
                parts.Add(FightTexts.XWhenArmorIsPierced((ammoTemplate.piercedArmorMultiplier * 100f).ToString("0")));
            if (ammoTemplate.armorReduction > 0)
                parts.Add(FightTexts.ArmorReduction(ammoTemplate.armorReduction));

            if (parts.Count == 0) return null;
            return string.Join(", ", parts.ToArray());
        }

        private static List<string> InfoLines(Mob target)
        {
            var lines = new List<string>();

            // Name and type
            string name = ObjectNames.OfMob(target);
            string mobType = "";
            if (target.template != null)
            {
                var mt = target.template.mobType;
                if (mt == MobTemplate.MobType.Human) mobType = FightTexts.Human;
                else if (mt == MobTemplate.MobType.Animal) mobType = FightTexts.Animal;
                else if (mt == MobTemplate.MobType.Synth) mobType = FightTexts.Synth;
                else mobType = mt.ToString().ToLowerInvariant();
            }

            string nameEntry = name;
            if (!string.IsNullOrEmpty(mobType))
                nameEntry += ", " + mobType;
            if (target is NPC && (target as NPC).isPartyFollower)
                nameEntry += FightTexts.PartyFollower;
            lines.Add(nameEntry);

            // HP
            float maxHP = target.stats.GetMaxHP();
            float curHP = Mathf.Max(target.curHP, 0f);
            if (maxHP > 0)
            {
                float pct = (curHP / maxHP) * 100f;
                lines.Add(FightTexts.HealthOf(curHP.ToString("F0"), maxHP.ToString("F0"), pct.ToString("F0")));
            }

            // Armor and evasion
            int armor = Mathf.Max(target.stats.GetArmor(), 0);
            int evasion = Mathf.Clamp(target.stats.GetChanceToEvade(), 0, 100);
            lines.Add(FightTexts.Armor(armor));
            lines.Add(FightTexts.Evasion(evasion));

            // Conductive (takes extra electrical damage)
            if (target.template is NPCTemplate npcTemplate && npcTemplate.conductive)
                lines.Add(FightTexts.ConductiveTakesExtraElectricalDamage);

            // Enemy weapon
            var weaponTemplate = target.stats.GetWeaponTemplate();
            if (weaponTemplate != null)
            {
                string weapName = UITextExtractor.CleanText(
                    Language.Localize(weaponTemplate.displayName, false, false, string.Empty));
                string rangeCategory = target.stats.GetAttackRangeString();
                lines.Add(FightTexts.WeaponToDamageRange(weapName, weaponTemplate.minDamage, weaponTemplate.maxDamage,
                    rangeCategory));
            }

            // AP and initiative
            int ap = target.stats.GetActionPoints();
            lines.Add(FightTexts.ActionPoints(ap));
            if (MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
                lines.Add(FightTexts.ApRemainingThisTurn(target.combatActionPointsRemaining));

            lines.Add(FightTexts.CombatInitiative(target.stats.GetInitiative()));

            // Cover state
            if (target.inCover)
            {
                string coverType = target.coverType == Cover.CoverType.Tall ? FightTexts.Tall : FightTexts.Short;
                lines.Add(FightTexts.InCover(coverType));
            }

            if (target.isCrouching)
                lines.Add(CommonTexts.CrouchingPhrase);

            // Distance from current actor
            Mob actor = CombatFacts.CurrentActor();
            if (actor != null)
            {
                string distStr =
                    TileCoordinateSystem.GetDistanceText(actor.transform.position, target.transform.position);
                lines.Add(FightTexts.Distance(distStr));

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
                    string line = StatusEffectHelper.BuildEffectLine(effect);
                    if (!string.IsNullOrEmpty(line))
                        lines.Add(FightTexts.Effect(line));
                }
            }

            return lines;
        }
    }
}
