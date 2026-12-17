using System.Collections.Generic;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>What the ranger whose turn it is can do, for the menu under Tab.</summary>
    public static class CombatActions
    {
        public static void Fill(List<MenuAction> actions, CombatAim aim, ItemTargeting items)
        {
            var cm = MonoBehaviourSingleton<CombatManager>.GetInstance();
            if (cm == null) return;
            if (!cm.isPlayersTurn) return;

            PC pc = cm.GetCurrentMob() as PC;
            if (pc == null) return;

            bool isThinking = pc.combatActionState == Mob.CombatActionState.THINKING
                           || pc.combatActionState == Mob.CombatActionState.STARTED;

            // --- Reload / Unjam ---
            if (pc.IsJammed())
            {
                int unjamAP = pc.stats.GetActionPointsToUnjam();
                bool canUnjam = pc.CanUnjam() && isThinking;
                actions.Add(new MenuAction
                {
                    Label = CommonTexts.UnjamWeapon,
                    Status = FightTexts.Ap(unjamAP),
                    IsEnabled = canUnjam,
                    Execute = () =>
                    {
                        var evt = ObjectPool.Get<EventInfo_CommandUnjam>();
                        evt.mob = pc;
                        MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                    }
                });
            }
            else
            {
                int reloadAP = pc.stats.GetActionPointsToReload();
                bool canReload = pc.CanReload() && isThinking;
                string ammoInfo = GetAmmoInfo(pc);
                actions.Add(new MenuAction
                {
                    Label = FightTexts.ReloadIsNullOrEmptyAmmoInfo(string.IsNullOrEmpty(ammoInfo), ammoInfo),
                    Status = FightTexts.ReloadAPAp(reloadAP),
                    IsEnabled = canReload,
                    Execute = () =>
                    {
                        var evt = ObjectPool.Get<EventInfo_CommandReload>();
                        evt.mob = pc;
                        MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                    }
                });
            }

            // --- Swap Weapons ---
            {
                string weaponInfo = GetSwapWeaponInfo(pc);
                actions.Add(new MenuAction
                {
                    Label = FightTexts.SwapWeapons(string.IsNullOrEmpty(weaponInfo), weaponInfo),
                    Status = FightTexts.Number0Ap,
                    IsEnabled = isThinking,
                    Execute = () =>
                    {
                        MonoBehaviourSingleton<InputManager>.GetInstance().OnSwapWeaponsClicked(pc);
                    }
                });
            }

            // --- Crouch / Stand ---
            {
                bool isCrouching = pc.isCrouching;
                int stanceAP = pc.stats.GetActionPointsToChangeStance();
                bool canChangeStance = isThinking
                    && pc.combatActionPointsRemaining >= stanceAP
                    && !pc.IsInCover();
                actions.Add(new MenuAction
                {
                    Label = isCrouching ? CommonTexts.StandUp : CommonTexts.Crouch,
                    Status = FightTexts.StanceAPApIsInCoverInCover(stanceAP, pc.IsInCover()),
                    IsEnabled = canChangeStance,
                    Execute = () =>
                    {
                        var evt = ObjectPool.Get<EventInfo_CommandChangeStance>();
                        evt.pc = pc;
                        evt.crouch = !pc.isCrouching;
                        MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                    }
                });
            }

            // --- Ambush ---
            {
                int ambushAP = pc.stats.GetActionPointsToAmbush();
                bool canAmbush = isThinking
                    && pc.combatActionPointsRemaining >= ambushAP
                    && !pc.IsOutOfAmmo()
                    && !pc.IsJammed();
                actions.Add(new MenuAction
                {
                    Label = FightTexts.Ambush,
                    Status = FightTexts.AmbushAPAp(ambushAP),
                    IsEnabled = canAmbush,
                    Execute = () =>
                    {
                        var evt = ObjectPool.Get<EventInfo_CommandAmbush>();
                        evt.mob = pc;
                        MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                    }
                });
            }

            // --- Free Aim ---
            {
                bool hasRangedWeapon = pc.pcStats.GetWeaponInstance() is ItemInstance_WeaponRanged;
                bool notJammed = !pc.IsJammed();
                bool notOutOfAmmo = !pc.IsOutOfAmmo();
                int attackAP = pc.GetActionPointsToAttack();
                bool canFreeAim = isThinking && hasRangedWeapon && notJammed && notOutOfAmmo
                    && pc.combatActionPointsRemaining >= attackAP;

                if (hasRangedWeapon)
                {
                    var capturedPC = pc;
                    actions.Add(new MenuAction
                    {
                        Label = FightTexts.FreeAim,
                        Status = FightTexts.AttackAPAp(attackAP),
                        IsEnabled = canFreeAim,
                        Execute = () =>
                        {
                            aim.Enter(capturedPC);
                        }
                    });
                }
                else
                {
                    // Area weapons are not ItemInstance_WeaponRanged (grenades and rockets
                    // are ItemInstance_WeaponAoe, a sibling class), so the check above hid
                    // free aim entirely for them — there was no way to throw a grenade at
                    // all. They aim at a tile, not a target; EnterFreeAim covers both.
                    var aoeTemplate = AoeAimHelper.GetAoeTemplate(pc);
                    if (aoeTemplate != null)
                    {
                        var capturedPC = pc;
                        string label = FightTexts.AtTile(CombatAim.Verb(pc, capitalized: true));
                        actions.Add(new MenuAction
                        {
                            Label = label,
                            Status = FightTexts.ApBlastRadius(attackAP, TileCoordinateSystem.GetRangeText(AoeAimHelper.GetBlastRadius(pc))),
                            IsEnabled = isThinking && pc.combatActionPointsRemaining >= attackAP,
                            Execute = () =>
                            {
                                aim.Enter(capturedPC);
                            }
                        });
                    }
                }
            }

            // --- Use Items ---
            var usableItems = pc.inventory.GetUsableItems(true, true);
            for (int i = 0; i < usableItems.Count; i++)
            {
                var item = usableItems[i];
                if (item == null || item.template == null) continue;

                var usableTemplate = item.template as ItemTemplate_Usable;
                if (usableTemplate == null) continue;

                int itemAP = usableTemplate.actionPoints;
                bool canUse = isThinking
                    && pc.combatActionPointsRemaining >= itemAP
                    && usableTemplate.CanUse(pc);

                string itemName = UITextExtractor.CleanText(
                    Language.Localize(item.template.displayName, false, false, string.Empty));

                int count = pc.inventory.CountInInventory(item);
                string label = CommonTexts.Use(itemName);
                if (count > 1)
                    label += CommonTexts.Remaining(count);

                string status = FightTexts.ItemAPAp(itemAP);

                // Capture for closure
                var capturedItem = item;
                var capturedPC = pc;

                actions.Add(new MenuAction
                {
                    Label = label,
                    Status = status,
                    IsEnabled = canUse,
                    Execute = () =>
                    {
                        items.Enter(capturedItem, capturedPC);
                    }
                });
            }

            // --- End Turn ---
            {
                actions.Add(new MenuAction
                {
                    Label = FightTexts.EndTurn,
                    Status = FightTexts.ApRemaining(pc.combatActionPointsRemaining),
                    IsEnabled = isThinking,
                    Execute = () =>
                    {
                        MonoBehaviourSingleton<CombatManager>.GetInstance().EndCurrentTurn();
                    }
                });
            }
        }

        private static string GetAmmoInfo(PC pc)
        {
            var weapon = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
            if (weapon == null) return null;
            int current = weapon.GetAmmoCount();
            int clipSize = pc.pcStats.GetClipSize();
            return FightTexts.CurrentOfClipSize(current, clipSize);
        }

        private static string GetSwapWeaponInfo(PC pc)
        {
            var secondary = pc.pcStats.GetWeaponInstance(true);
            if (secondary == null || secondary.template == null) return FightTexts.NoSecondaryWeapon;
            string name = Language.Localize(secondary.template.displayName, false, false, string.Empty);
            return FightTexts.To(UITextExtractor.CleanText(name));
        }
    }
}
