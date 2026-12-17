using System.Collections.Generic;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The ways to attack one enemy: each firing mode, each body part, or a blast.</summary>
    public static class TargetActions
    {
        /// <summary>What the actions that aim at one part of the body start with.</summary>
        public const string Precision = FightTexts.PrecisionStrike;

        public static void Fill(List<MenuAction> actions, Mob target, CombatAim aim)
        {
            var cm = MonoBehaviourSingleton<CombatManager>.GetInstance();
            if (cm == null || !cm.isPlayersTurn) return;

            PC pc = cm.GetCurrentMob() as PC;
            if (pc == null || target == null) return;

            bool isThinking = pc.combatActionState == Mob.CombatActionState.THINKING
                              || pc.combatActionState == Mob.CombatActionState.STARTED;

            // Get weapon info
            var weaponInstance = pc.pcStats.GetWeaponInstance();
            var weaponTemplate = pc.pcStats.GetWeaponTemplate();
            string weaponName = GetWeaponDisplayName(weaponInstance);
            bool isMelee = weaponTemplate is ItemTemplate_WeaponMelee;
            bool isAoe = weaponTemplate is ItemTemplate_WeaponAoe;
            var rangedInstance = weaponInstance as ItemInstance_WeaponRanged;
            var rangedTemplate = weaponTemplate as ItemTemplate_WeaponRanged;

            // Compute shared attack info
            string attackStatus = GetAttackStatus(pc, isThinking);

            if (isAoe)
            {
                // An area weapon has no per-target attack at all. Mob.CanAttack rejects
                // Thrown and RPG outright (Mob.cs:1480 — the overload CanPerformAttack uses
                // passes allowAoe: false), and the shot travels on EventInfo_CommandAreaAttack
                // rather than the EventInfo_CommandAttack that ExecuteAttack publishes, so
                // going through the melee path above produced an entry that was permanently
                // "unavailable" and would not have worked if it had been enabled.
                //
                // Instead this hands off to the tile aiming mode with the cursor already on
                // this target — the target menu is only reachable with the cursor on the
                // mob's tile (see the Return handler), and EnterFreeAim leaves cursor.CursorPosition
                // alone, so Enter throws right here and the arrows shift the blast off them.
                int apCost = pc.GetActionPointsToAttack();

                actions.Add(new MenuAction
                {
                    Label = FightTexts.VerbWeaponNameAtWho(CombatAim.Verb(pc, capitalized: true), weaponName,
                        ObjectNames.OfMob(target)),
                    Status = FightTexts.ApCostApBlastRadiusRangeText(apCost,
                        TileCoordinateSystem.GetRangeText(AoeAimHelper.GetBlastRadius(pc))),
                    IsEnabled = isThinking && pc.combatActionPointsRemaining >= apCost,
                    Execute = () => aim.Enter(pc, target)
                });

                // Precision strikes need an ItemInstance_WeaponRanged and would all come
                // back disabled here, so they are left off rather than padding the menu
                // with four dead entries.
                return;
            }

            if (isMelee)
            {
                // Melee: single attack option
                int apCost = pc.GetActionPointsToAttack();
                string info = FightTexts.ApCostApAttackInfo(apCost, BuildAttackInfo(pc, target));
                bool canAttack = isThinking && CanPerformAttack(pc, target);

                actions.Add(new MenuAction
                {
                    Label = FightTexts.AttackWith(weaponName, info),
                    Status = attackStatus,
                    IsEnabled = canAttack,
                    Execute = () => ExecuteAttack(pc, target, -1)
                });
            }
            else if (rangedInstance != null && rangedTemplate != null)
            {
                // Ranged: one entry per firing mode
                int savedMode = rangedInstance.firingModeIndex;

                for (int i = 0; i < rangedTemplate.firingModeInfos.Length; i++)
                {
                    var modeInfo = rangedTemplate.firingModeInfos[i];
                    int modeIndex = i;

                    // Temporarily set firing mode to calculate correct values
                    rangedInstance.firingModeIndex = i;
                    string friendlyMode = UITextExtractor.CleanText(Language.Localize(modeInfo.DisplayName));

                    int apCost = rangedInstance.GetItemStat(PCStatsManager.actionPointCost_Attack, i).totalRoundedDown;
                    int ammoCost = rangedInstance.GetItemStat(PCStatsManager.shotsPerAttack, i).totalRoundedDown;

                    string info = BuildAttackInfo(pc, target);

                    bool hasEnoughAP = isThinking && pc.combatActionPointsRemaining >= apCost;
                    bool hasEnoughAmmo = rangedInstance.GetAmmoCount() >= ammoCost;
                    bool canDo = hasEnoughAP && hasEnoughAmmo && !pc.IsJammed()
                                 && !pc.IsOutOfAmmo() && CanPerformAttack(pc, target);

                    string status = FightTexts.ApAmmo(apCost, ammoCost);
                    if (!hasEnoughAP)
                        status += FightTexts.NotEnoughAp;
                    else if (!hasEnoughAmmo)
                        status += CommonTexts.NotEnoughAmmo;
                    else if (pc.IsJammed())
                        status += CommonTexts.Jammed;

                    actions.Add(new MenuAction
                    {
                        Label = FightTexts.ModeWithWeapon(friendlyMode, weaponName, info),
                        Status = status,
                        IsEnabled = canDo,
                        Execute = () => ExecuteAttack(pc, target, modeIndex)
                    });
                }

                // Restore original firing mode
                rangedInstance.firingModeIndex = savedMode;
            }

            // --- Precision Strike (body part targeting) ---
            AddPrecisionStrikeOptions(actions, pc, target, isThinking);
        }

        private static void AddPrecisionStrikeOptions(List<MenuAction> actions, PC pc, Mob target, bool isThinking)
        {
            if (!MonoBehaviourSingleton<PcSpecialAttackManager>.HasInstance()) return;
            var psManager = MonoBehaviourSingleton<PcSpecialAttackManager>.GetInstance();

            // Target must be an NPC for precision strikes
            NPC npc = target as NPC;
            NPCTemplate npcTemplate = (npc != null) ? npc.npcTemplate : null;

            // Weapon must not be jammed/empty
            var rangedInstance = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
            bool weaponReady = rangedInstance != null && !rangedInstance.IsJammed() && !rangedInstance.IsEmpty();

            // Base attack AP (precision uses single shot mode)
            int baseAttackAP = pc.pcStats.GetActionPointsToAttack();

            var zones = new[]
            {
                new { Zone = PrecisionShotZone.Head, Name = CommonTexts.Head, Effect = FightTexts.StunsOrConfuses },
                new { Zone = PrecisionShotZone.Torso, Name = CommonTexts.Torso, Effect = FightTexts.ReducesArmor },
                new { Zone = PrecisionShotZone.Arms, Name = FightTexts.Arms, Effect = FightTexts.ReducesChanceToHit },
                new { Zone = PrecisionShotZone.Legs, Name = CommonTexts.Legs, Effect = FightTexts.ReducesSpeed },
            };

            foreach (var z in zones)
            {
                PrecisionShotSpecialAttack precisionAttack = psManager.GetPrecisionShotSpecialAttack(z.Zone);
                if (precisionAttack == null) continue;

                // Check NPC allows this zone
                bool zoneAllowed = NPCTemplate.GetAllowedPrecisionShot(npcTemplate, z.Zone);

                // Check weapon type compatibility
                bool weaponCompatible = precisionAttack.IsUsable(pc);

                // Use NPC-specific label override if available
                string zoneName = z.Name;
                if (npcTemplate != null)
                {
                    string labelOverride = NPCTemplate.GetPrecisionShotLabelOverride(npcTemplate, z.Zone);
                    if (!string.IsNullOrEmpty(labelOverride))
                        zoneName = UITextExtractor.CleanText(
                            Language.Localize(labelOverride, false, false, string.Empty));
                }

                // Calculate AP cost: base attack + precision bonus AP
                int totalAP = baseAttackAP + precisionAttack.actionPoints;

                // Calculate hit% with precision modifiers
                // Temporarily set special attack to get correct hit calculation
                var savedSpecial = pc.specialAttack;
                var savedUseSpecial = pc.useSpecialAttack;
                pc.specialAttack = precisionAttack;
                pc.useSpecialAttack = true;

                // Force single shot for calculation
                int savedMode = -1;
                if (rangedInstance != null)
                {
                    savedMode = rangedInstance.firingModeIndex;
                    rangedInstance.firingModeIndex = 0;
                }

                string hitInfo = AttackEstimate.For(pc, target).Chances;

                // Restore
                pc.specialAttack = savedSpecial;
                pc.useSpecialAttack = savedUseSpecial;
                if (rangedInstance != null && savedMode >= 0)
                    rangedInstance.firingModeIndex = savedMode;

                // Damage multiplier info
                string dmgInfo = "";
                if (precisionAttack.damageMultiplier != 1f)
                    dmgInfo = FightTexts.XDamage(precisionAttack.damageMultiplier.ToString("0.##"));

                bool canDo = isThinking && weaponReady && zoneAllowed && weaponCompatible
                             && pc.combatActionPointsRemaining >= totalAP && npc != null;

                string status = FightTexts.TotalAPAp(totalAP);
                if (!weaponCompatible)
                    status += FightTexts.WeaponIncompatible;
                else if (!zoneAllowed)
                    status += FightTexts.ZoneBlocked;
                else if (pc.combatActionPointsRemaining < totalAP)
                    status += FightTexts.NotEnoughAp;

                PrecisionShotZone capturedZone = z.Zone;
                actions.Add(new MenuAction
                {
                    Label = Precision + " " + zoneName + ", " + hitInfo + dmgInfo
                            + ", " + z.Effect,
                    Status = status,
                    IsEnabled = canDo,
                    Execute = () => ExecutePrecisionStrike(pc, npc, capturedZone)
                });
            }
        }

        private static void ExecutePrecisionStrike(PC pc, NPC target, PrecisionShotZone zone)
        {
            var psManager = MonoBehaviourSingleton<PcSpecialAttackManager>.GetInstance();
            PrecisionShotSpecialAttack precisionAttack = psManager.GetPrecisionShotSpecialAttack(zone);

            // Force single shot mode
            var rangedInstance = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
            if (rangedInstance != null)
            {
                rangedInstance.ChangeFiringMode(0);
                pc.pcStats.RecalculateAllStats();
            }

            // Match the game's PrecisionAttackMenu.OnBodyPartClicked flow exactly:
            // Only set specialAttack (the object), NOT useSpecialAttack (the bool).
            // The bool is set later by AIAction_Attack.Update() at the right time.
            pc.specialAttack = precisionAttack;

            var inputManager = MonoBehaviourSingleton<InputManager>.GetInstance();
            inputManager.ClearSelectedSquare();

            var evt = ObjectPool.Get<EventInfo_CommandAttack>();
            evt.pc = pc;
            evt.target = target;
            evt.coneAttack = false;
            evt.specialAttack = true;
            MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
        }

        private static void ExecuteAttack(PC pc, Mob target, int firingModeIndex)
        {
            // Set firing mode if ranged
            if (firingModeIndex >= 0)
            {
                var rangedInstance = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
                if (rangedInstance != null)
                    rangedInstance.ChangeFiringMode(firingModeIndex);
            }

            // Match the game's AttackModePanel.OpenTargetMenuOrAttackPreSelected flow
            var inputManager = MonoBehaviourSingleton<InputManager>.GetInstance();
            inputManager.ClearSelectedSquare();
            inputManager.attackTypeSelected = true;

            var evt = ObjectPool.Get<EventInfo_CommandAttack>();
            evt.pc = pc;
            evt.target = target;
            evt.coneAttack = false;
            evt.specialAttack = false;
            evt.isAOESetup = false;
            MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
        }

        private static string GetWeaponDisplayName(ItemInstance_Weapon weapon)
        {
            if (weapon == null || weapon.template == null) return FightTexts.Fists;
            return UITextExtractor.CleanText(
                Language.Localize(weapon.template.displayName, false, false, string.Empty));
        }

        private static string GetAttackStatus(PC pc, bool isThinking)
        {
            if (!isThinking) return FightTexts.NotYourAction;
            if (pc.IsJammed()) return FightTexts.WeaponJammed;
            if (pc.IsOutOfAmmo()) return FightTexts.OutOfAmmo;
            return "";
        }

        private static bool CanPerformAttack(PC pc, Mob target)
        {
            // Check if PC can attack this target (line of sight, range, faction)
            return pc.CanAttack(target, true, false);
        }

        /// <summary>
        /// Hit and critical chance and damage against the target, for the weapon's current firing mode.
        /// </summary>
        private static string BuildAttackInfo(PC pc, Mob target)
        {
            AttackEstimate estimate = AttackEstimate.For(pc, target);
            return estimate.Chances + ", " + estimate.Damage;
        }
    }
}
