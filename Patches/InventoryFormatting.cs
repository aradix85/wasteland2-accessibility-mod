using System;
using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.Patches
{
    /// <summary>
    /// Item announcements: the short line while navigating and the browsable detail block. The
    /// details come from the game's own tooltip (GameTooltip) and tooltip texts.
    /// Used by InventoryPatches, InventoryState, ItemDropoffState, ItemResultState and ShopState.
    /// </summary>
    public static class InventoryFormatting
    {
        internal static string lastAnnouncedItem = "";

        /// <summary>
        /// Formats an ItemInstance for screen reader announcement
        /// </summary>
        internal static string FormatItemAnnouncement(ItemInstance item, bool detailed = false)
        {
            if (item == null || item.template == null)
                return "Empty slot";

            string itemName = UITextExtractor.CleanText(item.template.displayName);
            string announcement = itemName;

            // Add quantity if stackable and more than 1
            if (item.quantity > 1)
            {
                announcement = $"{itemName}, quantity {item.quantity}";
            }

            if (detailed)
            {
                // Add item type information
                if (item is ItemInstance_Weapon)
                {
                    announcement += ", weapon";
                }
                else if (item is ItemInstance_Armor)
                {
                    announcement += ", armor";
                }
                else if (item is ItemInstance_Usable)
                {
                    announcement += ", consumable";
                }
                else if (item is ItemInstance_Ammo)
                {
                    announcement += ", ammo";
                }
                else if (item is ItemInstance_Component)
                {
                    announcement += ", crafting component";
                }

                // Add weight
                float weight = WeightOf(item);
                if (weight > 0)
                {
                    announcement += $", weight {weight:0.0}";
                }

                // Add equipped status
                if (item is ItemInstance_Equipment equipment)
                {
                    // Check if this item is currently equipped
                    // This will be checked in the context of the owning character
                }
            }

            return announcement;
        }

        private static float WeightOf(ItemInstance item)
        {
            return item.GetItemStat(PCStatsManager.weight, true).total;
        }

        /// <summary>The detail block as one string, for a single announcement.</summary>
        internal static string FormatDetailedItemInfo(ItemInstance item, PC pc = null)
        {
            if (item == null || item.template == null)
                return "No item selected";
            return string.Join(", ", BuildItemInfoLines(item, pc).ToArray());
        }

        /// <summary>
        /// Formats equipment slot information
        /// </summary>
        internal static string FormatEquipmentSlot(EquipmentSlot slot, ItemInstance item)
        {
            string slotName = slot.ToString();

            if (item == null)
            {
                return $"{slotName} slot, empty";
            }

            string itemInfo = FormatItemAnnouncement(item, detailed: false);
            return $"{slotName} slot, {itemInfo}";
        }

        /// <summary>
        /// The full multi-line item detail block shared by the inventory, loot and shop browsers:
        /// everything the game's tooltip and item window show for this item.
        ///
        /// Context differences are supplied by the caller:
        ///   equippedSlotName   - adds an "Equipped in: X" line when non-null
        ///   comparisonEquipped - equipped item to compare against, or null
        ///   valueLinesOverride - replaces the default value line; the shop passes its buy and sell prices
        /// </summary>
        internal static List<string> BuildItemInfoLines(
            ItemInstance item,
            PC pc,
            string equippedSlotName = null,
            ItemInstance comparisonEquipped = null,
            List<string> valueLinesOverride = null)
        {
            var lines = new List<string>();
            if (item == null || item.template == null) return lines;
            if (pc == null) pc = MonoBehaviourSingleton<Game>.GetInstance().GetFirstSelectedPC();

            lines.Add(UITextExtractor.CleanText(Language.Localize(item.template.displayName)));
            if (item.quantity > 1)
                lines.Add($"Quantity: {item.quantity}");
            if (!string.IsNullOrEmpty(equippedSlotName))
                lines.Add($"Equipped in: {equippedSlotName}");
            if (item.isNew)
                lines.Add("New item");

            lines.AddRange(GameTooltip.RequirementLines(item.template.GetItemRequirementsTooltipString(pc, false)));
            lines.AddRange(GameTooltip.ForItem(item, pc));

            if (item is ItemInstance_WeaponRanged ranged)
            {
                lines.AddRange(BuildRangeLines(ranged, pc));
                if (ranged.IsJammed())
                    lines.Add("Currently jammed");
            }
            if (item is ItemInstance_Equipment equipment)
                lines.AddRange(BuildEmptyModSlotLines(equipment));
            if (item.template is ItemTemplate_Usable usable && usable.GetAPCost(pc) > 0)
                lines.Add($"AP cost: {usable.GetAPCost(pc)}");

            lines.AddRange(valueLinesOverride ?? BuildValueLines(item, pc));
            lines.AddRange(UITextExtractor.CleanLines(Language.Localize(item.template.description)));

            if (comparisonEquipped != null)
                AppendComparisonLines(lines, item, comparisonEquipped, pc);

            return lines;
        }

        /// <summary>
        /// The range table next to a ranged weapon (WeaponRangeTooltip): the distance each bracket
        /// reaches and what it does to the chance to hit.
        /// </summary>
        private static List<string> BuildRangeLines(ItemInstance_WeaponRanged weapon, PC pc)
        {
            Func<DerivedStatEnum, bool, string> stat = (kind, signed) => UITextExtractor.CleanText(
                weapon.GetItemStatValueTooltipString(kind, ItemInstance.CalcType.BASE_ITEM, pc, signed, false));

            return new List<string>
            {
                $"Point blank: up to {stat(DerivedStatEnum.PointBlankRange, false)}, {stat(DerivedStatEnum.PointBlankChanceToHit, true)} to hit",
                $"Optimal: up to {stat(DerivedStatEnum.OptimalRange, false)}",
                $"Maximum: up to {stat(DerivedStatEnum.AttackRange, false)}, {stat(DerivedStatEnum.BeyondOptimalChanceToHit, true)} to hit"
            };
        }

        /// <summary>The tooltip lists installed mods; the item window also shows the free slots.</summary>
        private static List<string> BuildEmptyModSlotLines(ItemInstance_Equipment equipment)
        {
            var lines = new List<string>();
            foreach (ModSlot slot in ModSlot.modSlots)
                if (equipment.CanUseMod(slot) && equipment.GetMod(slot) == null)
                    lines.Add($"{UITextExtractor.CleanText(Language.Localize(slot.displayName))} slot: empty");
            return lines;
        }

        private static List<string> BuildValueLines(ItemInstance item, PC pc)
        {
            var lines = new List<string>();
            if (!item.noDrop && item.template.price > 0)
                lines.Add("Value: " + FormatPrice(item, null, pc));
            return lines;
        }

        /// <summary>
        /// The price the game shows for the stack in this inventory, with the price per piece in
        /// front when there is more than one. One vendor does not trade in money; there the game's
        /// text stands alone.
        /// </summary>
        internal static string FormatPrice(ItemInstance item, Inventory inventory, PC pc)
        {
            FontStyle style;
            string total = UITextExtractor.CleanText(item.GetTradeValueDisplayString(inventory, out style, pc));
            if (item.quantity <= 1 || !total.StartsWith("$")) return total;
            return $"${item.GetTradeValue(inventory, pc, 1)} each, {total} total";
        }

        private static readonly DerivedStatEnum[] ComparedStats =
        {
            DerivedStatEnum.MinDamage, DerivedStatEnum.MaxDamage, DerivedStatEnum.ChanceToHit,
            DerivedStatEnum.CriticalHitChance, DerivedStatEnum.ArmorPenetration, DerivedStatEnum.AttackRange,
            DerivedStatEnum.ClipSize, DerivedStatEnum.ActionPointCost_Reload, DerivedStatEnum.ChanceToJam,
            DerivedStatEnum.Armor, DerivedStatEnum.CombatSpeed, DerivedStatEnum.Weight
        };

        /// <summary>
        /// "Compared to equipped X" with the difference per stat, and what the equipped item adds
        /// besides. The game puts the two tooltips side by side.
        /// </summary>
        private static void AppendComparisonLines(List<string> lines, ItemInstance focused, ItemInstance equipped, PC pc)
        {
            var focusedEquipment = focused as ItemInstance_Equipment;
            var equippedEquipment = equipped as ItemInstance_Equipment;
            if (focusedEquipment == null || equippedEquipment == null || focused == equipped) return;

            string name = UITextExtractor.CleanText(Language.Localize(equipped.template.displayName));
            var differences = new List<string>();
            foreach (DerivedStatEnum kind in ComparedStats)
            {
                float mine, theirs, fromMods;
                focusedEquipment.GetItemStatDisplayValue(kind, ItemInstance.CalcType.BASE_ITEM_WITH_SKILLS, out mine, out fromMods, pc);
                equippedEquipment.GetItemStatDisplayValue(kind, ItemInstance.CalcType.BASE_ITEM_WITH_SKILLS, out theirs, out fromMods, pc);
                if (Mathf.Abs(mine - theirs) < 0.05f) continue;
                differences.Add(UITextExtractor.CleanText(DerivedStat.Get(kind).GetNamedValueTooltipString(
                    "", mine - theirs, StatCalc.Operation.Add, true, false, false)));
            }
            differences.RemoveAll(string.IsNullOrEmpty);

            lines.Add(differences.Count == 0
                ? $"Same numbers as equipped {name}"
                : $"Compared to equipped {name}:");
            lines.AddRange(differences);
            foreach (string effect in UITextExtractor.CleanLines(
                equipped.GetItemEffectsTooltipString(pc, false, 0, false, false, false)))
                lines.Add($"{name}: {effect}");
        }

        /// <summary>
        /// Resolves the equipped item on <paramref name="pc"/> to compare a focused item
        /// against, working purely off the PC's equipment array (no inventory-screen UI).
        ///   - Weapons → the PC's slot-1 weapon (falls back to the first equipped weapon)
        ///   - Armor/Wearable → the equipped item occupying the focused item's slot
        /// Returns null when nothing comparable is equipped.
        /// </summary>
        internal static ItemInstance ResolveEquippedComparisonItem(ItemInstance focused, PC pc)
        {
            if (focused == null || pc == null || pc.inventory == null) return null;
            var equipment = pc.inventory.equipment;
            if (equipment == null) return null;

            if (focused is ItemInstance_Weapon)
            {
                var slot1Tpl = pc.pcStats != null ? pc.pcStats.GetWeaponTemplate(false) : null;
                if (slot1Tpl != null)
                {
                    foreach (ItemInstance i in equipment)
                        if (i != null && i is ItemInstance_Weapon && i.template == slot1Tpl)
                            return i;
                }
                foreach (ItemInstance i in equipment)
                    if (i is ItemInstance_Weapon) return i;
                return null;
            }

            if (focused is ItemInstance_Armor || focused is ItemInstance_Wearable)
            {
                var focusedTpl = focused.template as ItemTemplate_Equipment;
                if (focusedTpl == null) return null;
                EquipmentSlot targetSlot = focusedTpl.slot;
                foreach (ItemInstance i in equipment)
                    if (i != null && i.template is ItemTemplate_Equipment t && t.slot == targetSlot)
                        return i;
            }

            return null;
        }
    }
}
