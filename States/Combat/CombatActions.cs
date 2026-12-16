using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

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
                    Label = "Unjam weapon",
                    Status = unjamAP + " AP",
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
                    Label = "Reload" + (string.IsNullOrEmpty(ammoInfo) ? "" : ", " + ammoInfo),
                    Status = reloadAP + " AP",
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
                    Label = "Swap weapons" + (string.IsNullOrEmpty(weaponInfo) ? "" : ", " + weaponInfo),
                    Status = "0 AP",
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
                    Label = isCrouching ? "Stand up" : "Crouch",
                    Status = stanceAP + " AP" + (pc.IsInCover() ? ", in cover" : ""),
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
                    Label = "Ambush",
                    Status = ambushAP + " AP",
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
                        Label = "Free aim",
                        Status = attackAP + " AP",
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
                        string label = CombatAim.Verb(pc, capitalized: true) + " at tile";
                        actions.Add(new MenuAction
                        {
                            Label = label,
                            Status = attackAP + " AP, blast radius "
                                     + TileCoordinateSystem.GetRangeText(AoeAimHelper.GetBlastRadius(pc)),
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
            try
            {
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
                    string label = "Use " + itemName;
                    if (count > 1)
                        label += ", " + count + " remaining";

                    string status = itemAP + " AP";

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
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Combat] Error building item list: {ex.Message}");
            }

            // --- End Turn ---
            {
                actions.Add(new MenuAction
                {
                    Label = "End turn",
                    Status = pc.combatActionPointsRemaining + " AP remaining",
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
            try
            {
                var weapon = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
                if (weapon == null) return null;
                int current = weapon.GetAmmoCount();
                int clipSize = pc.pcStats.GetClipSize();
                return current + " of " + clipSize;
            }
            catch
            {
                return null;
            }
        }

        private static string GetSwapWeaponInfo(PC pc)
        {
            try
            {
                var secondary = pc.pcStats.GetWeaponInstance(true);
                if (secondary == null || secondary.template == null) return "no secondary weapon";
                string name = Language.Localize(secondary.template.displayName, false, false, string.Empty);
                return "to " + UITextExtractor.CleanText(name);
            }
            catch
            {
                return null;
            }
        }
    }
}
