using System.Collections.Generic;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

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
                    Status = ExplorationTexts.Level(level),
                    IsEnabled = true,
                    Execute = () =>
                    {
                        UseASIManager.SetActiveASIName(capturedSkillName);
                        string targetHint = UseASIManager.IsSkillItemASI(capturedSkillName)
                            ? ExplorationTexts.ActiveTargetAPartyMember
                            : ExplorationTexts.ActiveTargetAnObjectWith;
                        ScreenReaderManager.SpeakInterrupt(displayName + targetHint);
                        ModLog.Debug("[ExplorationActions] Skill activated: " + capturedSkillName);
                    }
                });
            }

            // --- Usable Items ---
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
                string label = CommonTexts.Use(itemName);
                if (count > 1)
                    label += CommonTexts.Remaining(count);

                var capturedItem = item;
                var capturedPC = pc;

                actions.Add(new MenuAction
                {
                    Label = label,
                    Status = CommonTexts.Item,
                    IsEnabled = true,
                    Execute = () =>
                    {
                        UseASIManager.SetActiveASIItem(capturedItem, capturedPC);
                        UseASIManager.SetActiveASIName("useItem");
                        ScreenReaderManager.SpeakInterrupt(ExplorationTexts.ReadyTargetAPartyMember(itemName));
                        ModLog.Debug("[ExplorationActions] Item activated: " + itemName);
                    }
                });
            }

            // --- Swap Weapons ---
            var secondary = pc.pcStats.GetWeaponInstance(true);
            string swapInfo = "";
            if (secondary != null && secondary.template != null)
                swapInfo = ExplorationTexts.To(UITextExtractor.CleanText(
                    Language.Localize(secondary.template.displayName, false, false, string.Empty)));

            actions.Add(new MenuAction
            {
                Label = ExplorationTexts.SwapWeapons(swapInfo),
                Status = "",
                IsEnabled = true,
                Execute = () =>
                {
                    MonoBehaviourSingleton<InputManager>.GetInstance().OnSwapWeaponsClicked(pc);
                    ScreenReaderManager.SpeakInterrupt(ExplorationTexts.WeaponsSwapped);
                }
            });

            // --- Crouch / Stand ---
            bool isCrouching = pc.isCrouching;
            bool canChangeStance = !pc.IsInCover();

            actions.Add(new MenuAction
            {
                Label = isCrouching ? CommonTexts.StandUp : CommonTexts.Crouch,
                Status = pc.IsInCover() ? ExplorationTexts.InCover : "",
                IsEnabled = canChangeStance,
                Execute = () =>
                {
                    var evt = ObjectPool.Get<EventInfo_CommandChangeStance>();
                    evt.pc = pc;
                    evt.crouch = !pc.isCrouching;
                    MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                    ScreenReaderManager.SpeakInterrupt(evt.crouch
                        ? CommonTexts.CrouchingPhrase
                        : ExplorationTexts.Standing);
                }
            });

            // --- Reload ---
            var weaponInstance = pc.pcStats.GetWeaponInstance();
            var rangedWeapon = weaponInstance as ItemInstance_WeaponRanged;
            if (rangedWeapon != null)
            {
                if (rangedWeapon.IsJammed())
                {
                    actions.Add(new MenuAction
                    {
                        Label = CommonTexts.UnjamWeapon,
                        Status = "",
                        IsEnabled = pc.CanUnjam(),
                        Execute = () =>
                        {
                            var evt = ObjectPool.Get<EventInfo_CommandUnjam>();
                            evt.mob = pc;
                            MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.UnjammingWeapon);
                        }
                    });
                }
                else
                {
                    int currentAmmo = rangedWeapon.GetAmmoCount();
                    int clipSize = pc.pcStats.GetClipSize();
                    bool canReload = pc.CanReload();
                    string ammoStatus = ExplorationTexts.CurrentAmmoOfClipSize(currentAmmo, clipSize);

                    actions.Add(new MenuAction
                    {
                        Label = ExplorationTexts.Reload,
                        Status = ammoStatus,
                        IsEnabled = canReload,
                        Execute = () =>
                        {
                            var evt = ObjectPool.Get<EventInfo_CommandReload>();
                            evt.mob = pc;
                            MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);
                            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.Reloading);
                        }
                    });
                }
            }

            // --- Free Aim (weapon attack) ---
            ItemTemplate_Weapon weaponTemplate = pc.stats.GetWeaponTemplate();
            if (weaponTemplate != null)
            {
                string weaponName = UITextExtractor.CleanText(
                    Language.Localize(weaponTemplate.displayName, false, false, string.Empty));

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
                            int ammoCost = rangedWeapon.GetItemStat(PCStatsManager.shotsPerAttack, modeIdx)
                                .totalRoundedDown;

                            int capturedModeIdx = modeIdx;
                            string asiName = (weaponTemplate is ItemTemplate_WeaponShotgun) ? "coneattack" : "attack";

                            int currentAmmo = rangedWeapon.GetAmmoCount();
                            bool hasAmmo = currentAmmo >= ammoCost;
                            bool isJammed = rangedWeapon.IsJammed();
                            string status = ExplorationTexts.WeaponNameCurrentAmmoAmmo(weaponName, currentAmmo);
                            if (isJammed) status += CommonTexts.Jammed;
                            else if (!hasAmmo) status += CommonTexts.NotEnoughAmmo;

                            actions.Add(new MenuAction
                            {
                                Label = ExplorationTexts.FreeAim(modeName),
                                Status = status,
                                IsEnabled = hasAmmo && !isJammed,
                                Execute = () =>
                                {
                                    rangedWeapon.ChangeFiringMode(capturedModeIdx);
                                    UseASIManager.SetActiveASIName(asiName);
                                    aim.ForgetConfirmations();
                                    ScreenReaderManager.SpeakInterrupt(
                                        ExplorationTexts.FreeAimWithMoveTo(modeName, weaponName));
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
                        ? ExplorationTexts.FireAtTile
                        : ExplorationTexts.ThrowAtTile;

                    actions.Add(new MenuAction
                    {
                        Label = label,
                        Status = ExplorationTexts.BlastRadius(weaponName, radiusText),
                        IsEnabled = true,
                        Execute = () =>
                        {
                            UseASIManager.SetActiveASIName("aoeattack");
                            aim.ForgetConfirmations();
                            ScreenReaderManager.SpeakInterrupt(
                                ExplorationTexts.AreaAttackWithBlastRadius(weaponName, radiusText));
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
                        Label = ExplorationTexts.FreeAimPhrase,
                        Status = weaponName,
                        IsEnabled = true,
                        Execute = () =>
                        {
                            UseASIManager.SetActiveASIName("attack");
                            aim.ForgetConfirmations();
                            ScreenReaderManager.SpeakInterrupt(
                                ExplorationTexts.FreeAimWithWeaponNameMove(weaponName));
                            ModLog.Debug("[ExplorationActions] Free aim activated: " + weaponName);
                        }
                    });
                }
            }
        }
    }
}
