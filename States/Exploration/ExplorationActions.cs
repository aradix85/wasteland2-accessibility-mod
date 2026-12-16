using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>What the selected ranger can do, for the menu under Tab: skills, items, stance, weapon.</summary>
    public static class ExplorationActions
    {
        public static void Fill(List<MenuAction> actions, PC pc, ExplorationAim aim)
        {
            actions.Clear();

            if (pc == null) return;

            // --- Trained Skills ---
            try
            {
                foreach (string skillName in UseASIManager.SkillASIs)
                {
                    if (pc.pcStats.GetSkillLevel(skillName) <= 0) continue;

                    string displayName = SkillNames.Of(skillName);

                    // Try to get skill level for status
                    int level = pc.pcStats.GetSkillLevel(skillName);
                    string capturedSkillName = skillName;

                    actions.Add(new MenuAction
                    {
                        Label = displayName,
                        Status = "level " + level,
                        IsEnabled = true,
                        Execute = () =>
                        {
                            UseASIManager.SetActiveASIName(capturedSkillName);
                            string targetHint = UseASIManager.IsSkillItemASI(capturedSkillName)
                                ? " active. Target a party member with Enter"
                                : " active. Target an object with Enter";
                            ScreenReaderManager.SpeakInterrupt(displayName + targetHint);
                            ModLog.Debug("[ExplorationActions] Skill activated: " + capturedSkillName);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[ExplorationActions] Error building skill list: " + ex.Message);
            }

            // --- Usable Items ---
            try
            {
                var usableItems = pc.inventory.GetUsableItems(true, true);
                for (int i = 0; i < usableItems.Count; i++)
                {
                    var item = usableItems[i];
                    if (item == null || item.template == null) continue;

                    var usableTemplate = item.template as ItemTemplate_Usable;
                    if (usableTemplate == null) continue;
                    if (!usableTemplate.CanUse(pc)) continue;

                    string itemName = UITextExtractor.CleanText(
                        Language.Localize(item.template.displayName, false, false, string.Empty));

                    int count = pc.inventory.CountInInventory(item);
                    string label = "Use " + itemName;
                    if (count > 1)
                        label += ", " + count + " remaining";

                    var capturedItem = item;
                    var capturedPC = pc;

                    actions.Add(new MenuAction
                    {
                        Label = label,
                        Status = "item",
                        IsEnabled = true,
                        Execute = () =>
                        {
                            UseASIManager.SetActiveASIItem(capturedItem, capturedPC);
                            UseASIManager.SetActiveASIName("useItem");
                            ScreenReaderManager.SpeakInterrupt(itemName + " ready. Target a party member or object with Enter");
                            ModLog.Debug("[ExplorationActions] Item activated: " + itemName);
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[ExplorationActions] Error building item list: " + ex.Message);
            }

            // --- Swap Weapons ---
            try
            {
                var secondary = pc.pcStats.GetWeaponInstance(true);
                string swapInfo = "";
                if (secondary != null && secondary.template != null)
                    swapInfo = ", to " + UITextExtractor.CleanText(
                        Language.Localize(secondary.template.displayName, false, false, string.Empty));

                actions.Add(new MenuAction
                {
                    Label = "Swap weapons" + swapInfo,
                    Status = "",
                    IsEnabled = true,
                    Execute = () =>
                    {
                        MonoBehaviourSingleton<InputManager>.GetInstance().OnSwapWeaponsClicked(pc);
                        ScreenReaderManager.SpeakInterrupt("Weapons swapped");
                    }
                });
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[ExplorationActions] Error building swap weapons action: " + ex.Message);
            }

            // --- Crouch / Stand ---
            try
            {
                bool isCrouching = pc.isCrouching;
                bool canChangeStance = !pc.IsInCover();

                actions.Add(new MenuAction
                {
                    Label = isCrouching ? "Stand up" : "Crouch",
                    Status = pc.IsInCover() ? "in cover" : "",
                    IsEnabled = canChangeStance,
                    Execute = () =>
                    {
                        var evt = ObjectPool.Get<EventInfo_CommandChangeStance>();
                        evt.pc = pc;
                        evt.crouch = !pc.isCrouching;
                        MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                        ScreenReaderManager.SpeakInterrupt(evt.crouch ? "Crouching" : "Standing");
                    }
                });
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[ExplorationActions] Error building crouch action: " + ex.Message);
            }

            // --- Reload ---
            try
            {
                var weaponInstance = pc.pcStats.GetWeaponInstance();
                var rangedWeapon = weaponInstance as ItemInstance_WeaponRanged;
                if (rangedWeapon != null)
                {
                    if (rangedWeapon.IsJammed())
                    {
                        actions.Add(new MenuAction
                        {
                            Label = "Unjam weapon",
                            Status = "",
                            IsEnabled = pc.CanUnjam(),
                            Execute = () =>
                            {
                                var evt = ObjectPool.Get<EventInfo_CommandUnjam>();
                                evt.mob = pc;
                                MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                                ScreenReaderManager.SpeakInterrupt("Unjamming weapon");
                            }
                        });
                    }
                    else
                    {
                        int currentAmmo = rangedWeapon.GetAmmoCount();
                        int clipSize = pc.pcStats.GetClipSize();
                        bool canReload = pc.CanReload();
                        string ammoStatus = currentAmmo + " of " + clipSize;

                        actions.Add(new MenuAction
                        {
                            Label = "Reload",
                            Status = ammoStatus,
                            IsEnabled = canReload,
                            Execute = () =>
                            {
                                var evt = ObjectPool.Get<EventInfo_CommandReload>();
                                evt.mob = pc;
                                MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                                ScreenReaderManager.SpeakInterrupt("Reloading");
                            }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[ExplorationActions] Error building reload action: " + ex.Message);
            }

            // --- Free Aim (weapon attack) ---
            try
            {
                ItemTemplate_Weapon weaponTemplate = pc.stats.GetWeaponTemplate();
                if (weaponTemplate != null)
                {
                    string weaponName = UITextExtractor.CleanText(
                        Language.Localize(weaponTemplate.displayName, false, false, string.Empty));

                    var weaponInstance = pc.pcStats.GetWeaponInstance();
                    var rangedWeapon = weaponInstance as ItemInstance_WeaponRanged;

                    if (rangedWeapon != null)
                    {
                        // Ranged weapon — add an action per fire mode
                        var rangedTemplate = weaponTemplate as ItemTemplate_WeaponRanged;
                        if (rangedTemplate != null && rangedTemplate.firingModeInfos != null)
                        {
                            for (int modeIdx = 0; modeIdx < rangedTemplate.firingModeInfos.Length; modeIdx++)
                            {
                                var modeInfo = rangedTemplate.firingModeInfos[modeIdx];
                                string modeName = UITextExtractor.CleanText(Language.Localize(modeInfo.DisplayName));
                                int ammoCost = rangedWeapon.GetItemStat(PCStatsManager.shotsPerAttack, modeIdx).totalRoundedDown;

                                int capturedModeIdx = modeIdx;
                                string asiName = (weaponTemplate is ItemTemplate_WeaponShotgun) ? "coneattack" : "attack";

                                int currentAmmo = rangedWeapon.GetAmmoCount();
                                bool hasAmmo = currentAmmo >= ammoCost;
                                bool isJammed = rangedWeapon.IsJammed();
                                string status = weaponName + ", " + currentAmmo + " ammo";
                                if (isJammed) status += ", jammed";
                                else if (!hasAmmo) status += ", not enough ammo";

                                actions.Add(new MenuAction
                                {
                                    Label = "Free Aim, " + modeName,
                                    Status = status,
                                    IsEnabled = hasAmmo && !isJammed,
                                    Execute = () =>
                                    {
                                        rangedWeapon.ChangeFiringMode(capturedModeIdx);
                                        UseASIManager.SetActiveASIName(asiName);
                                        aim.ForgetConfirmations();
                                        ScreenReaderManager.SpeakInterrupt(
                                            "Free aim, " + modeName + " with " + weaponName +
                                            ". Move to target and press Enter to attack");
                                        ModLog.Debug("[ExplorationActions] Free aim activated: " +
                                            modeName + " with " + weaponName);
                                    }
                                });
                            }
                        }
                    }
                    else if (AoeAimHelper.IsAoeWeapon(pc))
                    {
                        // Area weapon (grenade / rocket) — aims at a tile, not a target.
                        string radiusText = TileCoordinateSystem.GetRangeText(AoeAimHelper.GetBlastRadius(pc));
                        string label = weaponTemplate.weaponType == WeaponType.RPG
                            ? "Fire at tile" : "Throw at tile";

                        actions.Add(new MenuAction
                        {
                            Label = label,
                            Status = weaponName + ", blast radius " + radiusText,
                            IsEnabled = true,
                            Execute = () =>
                            {
                                UseASIManager.SetActiveASIName("aoeattack");
                                aim.ForgetConfirmations();
                                ScreenReaderManager.SpeakInterrupt(
                                    "Area attack with " + weaponName + ", blast radius " + radiusText +
                                    ". Move to the tile to hit and press Enter, or Escape to cancel");
                                ModLog.Debug("[ExplorationActions] AoE aim activated: " + weaponName +
                                             " radius " + radiusText);
                            }
                        });
                    }
                    else
                    {
                        // Melee or other weapon — single attack action
                        actions.Add(new MenuAction
                        {
                            Label = "Free Aim",
                            Status = weaponName,
                            IsEnabled = true,
                            Execute = () =>
                            {
                                UseASIManager.SetActiveASIName("attack");
                                aim.ForgetConfirmations();
                                ScreenReaderManager.SpeakInterrupt(
                                    "Free aim with " + weaponName +
                                    ". Move to target and press Enter to attack");
                                ModLog.Debug("[ExplorationActions] Free aim activated: " + weaponName);
                            }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[ExplorationActions] Error building free aim actions: " + ex.Message);
            }
        }
    }
}
