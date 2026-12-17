using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Patches;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Full keyboard navigation and screen reader support for inventory screens.
    /// Handles two contexts:
    /// 1. CharacterInfoMenu inventory panel (equipment + backpack)
    /// 2. PopupInventoryMenu (loot containers)
    /// </summary>
    public class InventoryState : ItemListState
    {
        public override string Name => "Inventory";
        public override int Priority => 50;

        public override string GetHelpText()
        {
            return "Inventory. Up and Down move within a zone, Left and Right switch Equipment and Backpack, " +
                   "or switch container when looting. Enter opens the item menu, E quick-equips or unequips. " +
                   "Tab says where you are, I opens the item info, R reads the flavor description, " +
                   "F cycles the filter, Shift plus D dismisses a companion. " +
                   "When looting: T takes all, G distributes across the party, F1 to F7 choose the destination ranger. " +
                   "At a Ranger Locker, Left and Right also reach your own backpack at the end of the cycle, " +
                   "where Enter stores the item into the locker. " +
                   "Page Up and Page Down switch character-info tabs.";
        }

        /// <summary>
        /// When true, managed navigation is active and patch-based announcements should be suppressed.
        /// </summary>
        public static bool IsManagedNavigation { get; private set; }

        // Navigation zones
        private enum NavigationZone
        {
            Equipment,
            Backpack,
            ContainerItems,
            // Ranger Locker only: the selected ranger's backpack, shown alongside the
            // locker by PopupLootDropoffMenu so items can go IN as well as out.
            PlayerItems
        }

        // Current state
        private NavigationZone currentZone;
        // True only for a rebuild caused by something OTHER than the user's own action here,
        // which is the only case that should speak an unprompted notice.
        private bool announceExternalChange = false;
        private float lastSelfInitiatedRebuild = -99f;
        private const float SELF_CHANGE_GRACE = 0.75f;

        // Context tracking
        private bool isCharacterInfoMenu = false;
        private bool isPopupInventoryMenu = false;

        // Suspended state — preserved across overlay deactivation (e.g. context menu)
        private NavigationZone suspendedZone;
        private int suspendedIndex = -1;
        private bool hasSuspendedState = false;
        private bool suspendedWasCharacterInfo = false;
        private bool suspendedWasPopupInventory = false;
        private int suspendedPopupInstanceId = 0;

        // Detects back-to-back loot windows (old popup destroyed, new created on same/next frame
        // without IsActive flipping false). When the instance id changes we reset announcement
        // state and announce the new container's first item.
        private int trackedPopupInstanceId = 0;

        private static readonly PrivateMethod<INV_DragDropItem> OpenContextMenu =
            new PrivateMethod<INV_DragDropItem>("OpenContextMenu");
        private static readonly PrivateField<CharacterInfoMenu, PC> SheetPC =
            new PrivateField<CharacterInfoMenu, PC>("currentPC");
        private static readonly PrivateField<PopupInventoryMenu, PC> LootingPC =
            new PrivateField<PopupInventoryMenu, PC>("pcSelected");
        private static readonly PrivateMethod<InventoryContainer> SetFilter =
            new PrivateMethod<InventoryContainer>("SetFilter", typeof(InventoryFilter));

        /// <summary>The places for equipment, in a fixed order that can be learned.</summary>
        private static INV_EquipmentSlot[] EquipmentSlots(INV_MainPanel panel)
        {
            return new[]
            {
                panel.headSlot, panel.torsoSlot, panel.armorSlot, panel.legSlot, panel.trinketSlot1,
                panel.weaponSlot1, panel.weaponSlot2, panel.ammoSlot1, panel.ammoSlot2,
                panel.canteenSlot, panel.radSuitSlot, panel.packSlot
            };
        }

        public override bool IsActive
        {
            get
            {
                if (!MonoBehaviourSingleton<GUIManager>.HasInstance()) return false;

                var guiManager = MonoBehaviourSingleton<GUIManager>.GetInstance();
                if (!guiManager.IsAnyMenuActive()) return false;

                // Yield to GenericMenuState when an overlay screen (e.g. ItemInfoMenu) is open
                if (guiManager.IsItemInfoScreenOpen()) return false;

                // Yield when ModItemMenu (weapon mod attachment popup) is open
                var modItemMenu = Helpers.SceneQueryCache.Find<ModItemMenu>();
                if (modItemMenu != null && modItemMenu.gameObject.activeInHierarchy) return false;

                // Yield when ModalMessageMenu is open (e.g. mod confirmation dialog)
                // This ensures inventory rebuilds after the dialog closes and items are consumed
                var modalMenu = Helpers.SceneQueryCache.Find<ModalMessageMenu>();
                if (modalMenu != null && modalMenu.gameObject.activeInHierarchy) return false;

                // Yield when the field-strip result popup is open (ItemResultState handles it).
                // Otherwise this state re-activates the same frame the popup opens and its
                // OnActivated announcement interrupts the strip result. On close, we re-activate
                // and re-announce the focused item, which is the desired feedback.
                var resultMenu = Helpers.SceneQueryCache.Find<PopupItemResultMenu>();
                if (resultMenu != null && resultMenu.gameObject.activeInHierarchy) return false;

                // Check for PopupInventoryMenu (loot containers) FIRST — loot takes priority
                // because CharacterInfoMenu can coexist and would shadow the popup check
                var popupInv = Helpers.SceneQueryCache.Find<PopupInventoryMenu>();
                if (popupInv != null && popupInv.gameObject.activeInHierarchy)
                {
                    return true;
                }

                // Check for CharacterInfoMenu with inventory panel active
                var charInfoMenu = Helpers.SceneQueryCache.Find<CharacterInfoMenu>();
                if (charInfoMenu != null && charInfoMenu.gameObject.activeInHierarchy)
                {
                    var chaInvPanel = charInfoMenu.GetComponentInChildren<CHA_InventoryPanel>();
                    return chaInvPanel != null && chaInvPanel.gameObject.activeInHierarchy;
                }

                return false;
            }
        }

        public override bool HandleInput()
        {
            // Suppress all game input - we handle everything
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (HandleItemInfo()) return true;

            // Any inventory change anywhere — including ones this mod did not perform —
            // makes the list stale. See Helpers/InventoryChangeTracker.
            //
            // A change the user just made through this state also bumps the version, and the
            // bump lands a frame or two later (the container reconciles from its own Update).
            // Those actions already announced their own result ("Took X", "Stored X"), so a
            // short grace period after a self-initiated rebuild keeps the external-change
            // notice from talking over them.
            if (InventoryChanged())
            {
                isDirty = true;
                announceExternalChange =
                    Time.realtimeSinceStartup - lastSelfInitiatedRebuild > SELF_CHANGE_GRACE;
            }

            // Rebuild lists if dirty
            if (isDirty)
            {
                if (!announceExternalChange) lastSelfInitiatedRebuild = Time.realtimeSinceStartup;
                Rebuild();
                announceExternalChange = false;
            }

            // Detect back-to-back loot windows: the old PopupInventoryMenu can be destroyed
            // and a new one created without IsActive flipping false (same-frame swap). When
            // the instance id changes, treat it like a fresh activation for this container.
            DetectPopupInstanceChange();

            // Retry if list was empty — the game may populate the loot grid
            // after the popup becomes active (async container setup)
            if (entries.Count == 0 && IsPopupZone())
            {
                Rebuild();
                if (entries.Count > 0)
                {
                    ModLog.Debug($"[InventoryState] Late grid population detected, found {entries.Count} items");
                    AnnounceCurrent(interrupt: false);
                }
            }

            // Detect context
            DetectContext();

            if (HandleListKeys()) return true;

            if (isCharacterInfoMenu)
                return HandleCharacterInfoInput();

            if (isPopupInventoryMenu)
                return HandlePopupInventoryInput();

            return false;
        }

        public override void OnActivated()
        {
            IsManagedNavigation = true;

            isDirty = false;
            itemInfo.Reset();

            DetectContext();

            // Restore suspended state if returning from an overlay (e.g. context menu)
            // But discard it if the context changed (e.g. was character info, now loot popup)
            if (hasSuspendedState && suspendedWasCharacterInfo != isCharacterInfoMenu)
            {
                ModLog.Debug($"[InventoryState] Context changed (charInfo: {suspendedWasCharacterInfo}->{isCharacterInfoMenu}, popup: {suspendedWasPopupInventory}->{isPopupInventoryMenu}), discarding suspended state");
                hasSuspendedState = false;
            }
            if (hasSuspendedState && suspendedWasPopupInventory != isPopupInventoryMenu)
            {
                ModLog.Debug($"[InventoryState] Context changed (charInfo: {suspendedWasCharacterInfo}->{isCharacterInfoMenu}, popup: {suspendedWasPopupInventory}->{isPopupInventoryMenu}), discarding suspended state");
                hasSuspendedState = false;
            }
            // A different PopupInventoryMenu instance means the user opened a new loot
            // container (not a context-menu return). The new popup's grid hasn't populated
            // yet, so restoring would announce "Container is empty" before items appear.
            // Discard so the fresh-open path runs and HandleInput's late-grid-population
            // retry announces the first item once it's available.
            if (hasSuspendedState && suspendedWasPopupInventory && isPopupInventoryMenu)
            {
                int currentPopupId = GetPopupInstanceId();
                if (suspendedPopupInstanceId != 0 && currentPopupId != 0 && currentPopupId != suspendedPopupInstanceId)
                {
                    ModLog.Debug($"[InventoryState] New popup instance (suspended={suspendedPopupInstanceId}, current={currentPopupId}), discarding suspended state");
                    hasSuspendedState = false;
                }
            }

            if (hasSuspendedState)
            {
                hasSuspendedState = false;
                currentZone = suspendedZone;
                browser.Index = suspendedIndex;
                Rebuild();

                if (isPopupInventoryMenu)
                    trackedPopupInstanceId = GetPopupInstanceId();

                AnnounceCurrent(interrupt: true);
                ModLog.Debug($"[InventoryState] Restored from suspend, zone={currentZone}, index={browser.Index}, items={entries.Count}");
                return;
            }

            if (isCharacterInfoMenu)
            {
                currentZone = NavigationZone.Equipment;
                Rebuild();
                ScreenReaderManager.SpeakInterrupt("Inventory");
            }
            else if (isPopupInventoryMenu)
            {
                currentZone = NavigationZone.ContainerItems;
                Rebuild();
                trackedPopupInstanceId = GetPopupInstanceId();
                // A Ranger Locker is two-way; every other container is take-only, so only
                // advertise the deposit side when it actually exists.
                ScreenReaderManager.SpeakInterrupt(
                    GetDropoffMenu() != null
                        ? "Ranger Locker. Left or Right switches between the locker and your backpack, Enter moves the item across"
                        : "Loot");
            }

            // Announce the first item after the zone header so users don't need to press
            // an arrow to hear what's in the container / inventory.
            if (entries.Count > 0)
                AnnounceCurrent(interrupt: false);

            ModLog.Debug($"[InventoryState] Activated, zone={currentZone}, items={entries.Count}");
        }

        public override void OnDeactivated()
        {
            // Suspend state so we can restore on reactivation (e.g. after context menu closes)
            suspendedZone = currentZone;
            suspendedIndex = browser.Index;
            hasSuspendedState = true;
            suspendedWasCharacterInfo = isCharacterInfoMenu;
            suspendedWasPopupInventory = isPopupInventoryMenu;
            suspendedPopupInstanceId = trackedPopupInstanceId;

            IsManagedNavigation = false;
            trackedPopupInstanceId = 0;
            entries.Clear();
            isDirty = false;
            itemInfo.Reset();
            ModLog.Debug($"[InventoryState] Deactivated (suspended zone={suspendedZone}, index={suspendedIndex})");
        }

        #region Context Detection

        private void DetectContext()
        {
            isCharacterInfoMenu = false;
            isPopupInventoryMenu = false;

            // Check PopupInventoryMenu first — loot takes priority over CharacterInfoMenu
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv != null && popupInv.gameObject.activeInHierarchy)
            {
                isPopupInventoryMenu = true;
                return;
            }

            var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu != null && charInfoMenu.gameObject.activeInHierarchy)
            {
                var chaInvPanel = charInfoMenu.GetComponentInChildren<CHA_InventoryPanel>();
                if (chaInvPanel != null && chaInvPanel.gameObject.activeInHierarchy)
                {
                    isCharacterInfoMenu = true;
                }
            }
        }

        #endregion

        #region CharacterInfoMenu Input

        private bool HandleCharacterInfoInput()
        {
            // Left/Right - switch zones
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                SwitchZone();
                return true;
            }

            // Enter - open context menu
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                OpenContextMenuOnCurrentItem();
                return true;
            }

            // E - quick equip/unequip
            if (Input.GetKeyDown(KeyCode.E))
            {
                QuickEquipUnequip();
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                AnnounceInventoryContext();
                return true;
            }

            // F - cycle filter
            if (Input.GetKeyDown(KeyCode.F))
            {
                CycleFilter();
                return true;
            }

            // Shift+D - dismiss this companion from the party. The game's own Dismiss
            // button lives on INV_MainPanel, which is neither an equipment slot nor a
            // backpack item, so managed navigation could never reach it. Shifted because
            // it is destructive.
            if (Input.GetKeyDown(KeyCode.D) &&
                (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
            {
                DismissCurrentCompanion();
                return true;
            }

            // PageUp/PageDown - switch CharacterInfoMenu tabs
            if (Input.GetKeyDown(KeyCode.PageUp))
            {
                SwitchCharacterInfoTab(-1);
                return true;
            }
            if (Input.GetKeyDown(KeyCode.PageDown))
            {
                SwitchCharacterInfoTab(1);
                return true;
            }

            // Escape - close
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseInventory();
                return true;
            }

            return false;
        }

        #endregion

        #region PopupInventoryMenu Input

        private bool HandlePopupInventoryInput()
        {
            // Left/Right - switch container
            if (Input.GetKeyDown(KeyCode.LeftArrow))
            {
                SwitchContainer(-1);
                return true;
            }
            if (Input.GetKeyDown(KeyCode.RightArrow))
            {
                SwitchContainer(1);
                return true;
            }

            // Enter - transfer item (loot screen uses transfer, not context menu)
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                TransferCurrentItem();
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                AnnounceLootContext();
                return true;
            }

            // F - cycle filter
            if (Input.GetKeyDown(KeyCode.F))
            {
                CycleFilter();
                return true;
            }

            // T - take all
            if (Input.GetKeyDown(KeyCode.T))
            {
                TakeAll();
                return true;
            }

            // G - distribute all
            if (Input.GetKeyDown(KeyCode.G))
            {
                DistributeAll();
                return true;
            }

            // Escape - close
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseLoot();
                return true;
            }

            return false;
        }

        #endregion

        #region List Building

        private void BuildEquipmentSlotList()
        {
            var mainPanel = GetINV_MainPanel();
            if (mainPanel == null)
            {
                ModLog.Debug("[InventoryState] Could not find INV_MainPanel");
                return;
            }

            foreach (INV_EquipmentSlot slot in EquipmentSlots(mainPanel))
            {
                if (slot != null && slot.gameObject.activeInHierarchy) entries.Add(slot);
            }

            ModLog.Debug($"[InventoryState] Built equipment list: {entries.Count} slots");
        }

        private void BuildBackpackItemList()
        {
            var mainPanel = GetINV_MainPanel();
            if (mainPanel == null) return;

            InventoryGrid invGrid = mainPanel.inventoryGrid as InventoryGrid;
            if (invGrid != null)
            {
                // Use GetPositionSortedList for consistent ordering
                List<Transform> sorted = invGrid.GetPositionSortedList();
                foreach (Transform t in sorted)
                {
                    if (t == null || !t.gameObject.activeSelf) continue;
                    var item = t.GetComponent<INV_DragDropItem>();
                    if (item != null && item.GetItem() != null)
                    {
                        entries.Add(item);
                    }
                }
            }
            else
            {
                // Fallback: iterate grid children
                var grid = mainPanel.inventoryGrid;
                if (grid != null)
                {
                    for (int i = 0; i < grid.transform.childCount; i++)
                    {
                        Transform child = grid.transform.GetChild(i);
                        if (child == null || !child.gameObject.activeSelf) continue;
                        var item = child.GetComponent<INV_DragDropItem>();
                        if (item != null && item.GetItem() != null)
                        {
                            entries.Add(item);
                        }
                    }
                }
            }

            ModLog.Debug($"[InventoryState] Built backpack list: {entries.Count} items");
        }

        private void BuildContainerItemList()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            // Get items from inventoryContainer.table
            var container = popupInv.inventoryContainer;
            FillFromContainer(container);

            ModLog.Debug($"[InventoryState] Built container item list: {entries.Count} items");
        }

        /// <summary>
        /// The selected ranger's own backpack, which only exists on a Ranger Locker.
        /// <see cref="PopupLootDropoffMenu"/> shows it in a second grid
        /// (playerInventoryContainer, populated by SelectPlayer) so items can be deposited;
        /// the plain PopupLootMenu used by every other container has no such grid and is
        /// take-only in vanilla too.
        /// </summary>
        private void BuildPlayerItemList()
        {
            var dropoff = GetDropoffMenu();
            if (dropoff == null) return;

            FillFromContainer(dropoff.playerInventoryContainer);

            ModLog.Debug($"[InventoryState] Built player item list: {entries.Count} items");
        }

        private void FillFromContainer(InventoryContainer container)
        {
            if (container == null || container.table == null) return;

            List<Transform> sorted = container.table.GetSortedList();
            foreach (Transform t in sorted)
            {
                if (t == null || !t.gameObject.activeSelf) continue;
                var item = t.GetComponent<INV_DragDropItem>();
                if (item != null && item.GetItem() != null)
                {
                    entries.Add(item);
                }
            }
        }

        /// <summary>A popup-side zone whose grid the game may still be populating.</summary>
        private bool IsPopupZone()
        {
            return currentZone == NavigationZone.ContainerItems
                   || currentZone == NavigationZone.PlayerItems;
        }

        /// <summary>
        /// The open popup as a Ranger Locker dropoff menu, or null for an ordinary
        /// take-only container. GUIManager picks the prefab from the acceptsPCItems flag
        /// that InteractableInventoryObject passes as isRangerLocker
        /// (InteractableInventoryObject.cs:191, GUIManager.cs:1254).
        /// </summary>
        private PopupLootDropoffMenu GetDropoffMenu()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            var dropoff = popupInv as PopupLootDropoffMenu;
            return (dropoff != null && dropoff.gameObject.activeInHierarchy) ? dropoff : null;
        }

        protected override void FillEntries()
        {
            switch (currentZone)
            {
                case NavigationZone.Equipment: BuildEquipmentSlotList(); break;
                case NavigationZone.Backpack: BuildBackpackItemList(); break;
                case NavigationZone.ContainerItems: BuildContainerItemList(); break;
                case NavigationZone.PlayerItems: BuildPlayerItemList(); break;
            }
        }

        protected override void Rebuild()
        {
            // Remember WHAT was focused, not just where. Now that any inventory change
            // rebuilds this list, holding the numeric index would silently move the cursor
            // onto a different item whenever something ahead of it was added or removed —
            // and the user would have no way to notice.
            ItemInstance previousItem = Current is INV_DragDropItem loose ? loose.GetItem() : null;

            base.Rebuild();

            // Follow the same item to its new position if it is still here.
            if (previousItem != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    var drag = entries[i] as INV_DragDropItem;
                    if (drag != null && drag.GetItem() == previousItem)
                    {
                        browser.Index = i;
                        return;
                    }
                }
            }

            // The focused item is gone. Say so once rather than let the next arrow key read
            // out something the user never selected — but only when the change came from
            // outside; the user's own take/store/equip already announced its result.
            if (announceExternalChange && previousItem != null && currentZone != NavigationZone.Equipment)
            {
                ScreenReaderManager.SpeakInterrupt(entries.Count == 0 ? EmptyMessage : "Item gone");
                AnnounceCurrent(interrupt: false);
            }
        }

        #endregion

        #region Navigation

        private void SwitchZone()
        {
            if (!isCharacterInfoMenu) return;

            if (currentZone == NavigationZone.Equipment)
            {
                currentZone = NavigationZone.Backpack;
                Rebuild();
                string announcement = $"Backpack, {entries.Count} items";
                ScreenReaderManager.SpeakInterrupt(announcement);
            }
            else
            {
                currentZone = NavigationZone.Equipment;
                Rebuild();
                ScreenReaderManager.SpeakInterrupt("Equipment slots");
            }

            if (entries.Count > 0)
            {
                // Queue the first item announcement after the zone announcement
                AnnounceCurrent(interrupt: false);
            }
        }

        /// <summary>
        /// Left/Right cycle across the popup. On a Ranger Locker the ranger's own backpack
        /// sits at one end of the same cycle as the containers, so Right off the last
        /// container lands on the backpack and Left off the backpack returns to it — one
        /// axis, no separate zone-switch key to remember.
        /// </summary>
        private void SwitchContainer(int direction)
        {
            if (!isPopupInventoryMenu) return;

            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            var containerButtons = popupInv.containerButtons;
            int containerCount = containerButtons != null ? containerButtons.Count : 0;

            // The backpack occupies the slot just past the last container.
            bool hasBackpack = GetDropoffMenu() != null;
            int backpackIdx = containerCount;
            int stopCount = containerCount + (hasBackpack ? 1 : 0);

            if (stopCount <= 1)
            {
                ScreenReaderManager.SpeakInterrupt("Only one container");
                return;
            }

            // Where we are now: the backpack zone, or the selected container button.
            int currentIdx;
            if (currentZone == NavigationZone.PlayerItems)
            {
                currentIdx = backpackIdx;
            }
            else
            {
                currentIdx = -1;
                for (int i = 0; i < containerCount; i++)
                {
                    if (containerButtons[i] == popupInv.sourceContainerButton)
                    {
                        currentIdx = i;
                        break;
                    }
                }
            }

            int newIdx = currentIdx + direction;
            bool wrapped = false;
            if (newIdx < 0) { newIdx = stopCount - 1; wrapped = true; }
            else if (newIdx >= stopCount) { newIdx = 0; wrapped = true; }
            if (wrapped) MenuCue.PlayWrap();

            if (hasBackpack && newIdx == backpackIdx)
            {
                currentZone = NavigationZone.PlayerItems;
                browser.Index = 0;
                Rebuild();
                AnnounceZoneChange(GetPlayerBackpackLabel());
                return;
            }

            // Moving back onto a container: re-select it and leave the backpack zone.
            bool leavingBackpack = currentZone == NavigationZone.PlayerItems;
            popupInv.SelectContainer(containerButtons[newIdx]);

            if (leavingBackpack)
            {
                currentZone = NavigationZone.ContainerItems;
                browser.Index = 0;
                Rebuild();
                AnnounceZoneChange("Container: " + GetContainerName());
                return;
            }

            // Rebuild item list for new container
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt($"Container: {GetContainerName()}");
        }

        /// <summary>"Ali's backpack" for the ranger whose inventory the locker is showing.</summary>
        private string GetPlayerBackpackLabel()
        {
            var pc = GetCurrentPC();
            if (pc != null && pc.pcTemplate != null)
            {
                string name = UITextExtractor.CleanText(
                    Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
                if (!string.IsNullOrEmpty(name)) return name + "'s backpack";
            }
            return "Your backpack";
        }

        private void AnnounceZoneChange(string zoneLabel)
        {
            if (entries.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(zoneLabel + ", " + EmptyMessage);
                return;
            }
            ScreenReaderManager.SpeakInterrupt(zoneLabel + ", " + entries.Count +
                                               (entries.Count == 1 ? " item" : " items"));
            AnnounceCurrent(interrupt: false);
        }

        #endregion

        #region Actions

        private void OpenContextMenuOnCurrentItem()
        {
            var dragDropItem = DragDropItemOf(Current);
            if (dragDropItem == null)
            {
                ScreenReaderManager.SpeakInterrupt("No item selected");
                return;
            }

            OpenContextMenu.Invoke(dragDropItem);
        }

        private void QuickEquipUnequip()
        {
            if (!isCharacterInfoMenu) return;

            if (currentZone == NavigationZone.Backpack)
            {
                var item = DragDropItemOf(Current);
                if (item == null)
                {
                    ScreenReaderManager.SpeakInterrupt("No item selected");
                    return;
                }
                item.AttemptToEquip(false);
                isDirty = true;
                ModLog.Debug("[InventoryState] Attempted to equip item");
            }
            else if (currentZone == NavigationZone.Equipment)
            {
                var slot = Current as INV_EquipmentSlot;
                if (slot == null) return;

                var equipped = slot.GetCurrentItem(false);
                if (equipped != null)
                {
                    equipped.AttemptToUnequip();
                    isDirty = true;
                    ModLog.Debug("[InventoryState] Attempted to unequip item");
                }
                else
                {
                    ScreenReaderManager.SpeakInterrupt("Slot is empty");
                }
            }
        }

        private void TransferCurrentItem()
        {
            var dragDropItem = DragDropItemOf(Current);
            if (dragDropItem == null)
            {
                ScreenReaderManager.SpeakInterrupt("No item selected");
                return;
            }

            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            ItemInstance item = dragDropItem.GetItem();
            string itemName = item != null
                ? UITextExtractor.CleanText(Language.Localize(item.template.displayName, false, false, string.Empty))
                : "Item";

            // Depositing: the backpack zone only exists on a Ranger Locker, and the deposit
            // action is a different handler from the take one — PopupLootDropoffMenu's
            // OnPlayerItemDoubleClicked calls RemoveItem with source/destination reversed.
            if (currentZone == NavigationZone.PlayerItems)
            {
                var dropoff = GetDropoffMenu();
                if (dropoff == null)
                {
                    ScreenReaderManager.SpeakInterrupt("This container doesn't accept items");
                    return;
                }

                // OnPlayerItemDoubleClicked silently ignores owned ("original property")
                // items, so say why instead of appearing to do nothing.
                if (item != null && item.isOriginalProperty)
                {
                    ScreenReaderManager.SpeakInterrupt(
                        itemName + " belongs to someone else and can't be stored");
                    return;
                }

                dropoff.OnPlayerItemDoubleClicked(dragDropItem.gameObject);
                isDirty = true;
                ScreenReaderManager.SpeakInterrupt($"Stored {itemName}");
                ModLog.Debug($"[InventoryState] Stored item in locker: {itemName}");
                return;
            }

            // Use OnItemDoubleClicked which is the game's own transfer mechanism
            popupInv.OnItemDoubleClicked(dragDropItem.gameObject);
            isDirty = true;

            ScreenReaderManager.SpeakInterrupt($"Took {itemName}");
            ModLog.Debug($"[InventoryState] Took item: {itemName}");
        }

        private void TakeAll()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            popupInv.OnTakeAllClicked();
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt("Taking all items");
        }

        private void DistributeAll()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            popupInv.OnDistributeAllClicked();
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt("Distributing all items");
        }

        private void CloseInventory()
        {
            hasSuspendedState = false; // Full close, don't restore
            // Prevent the "Back" event from bleeding into the next frame and opening the pause menu
            EventManager.ignoreNextBack = true;
            var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu != null)
            {
                charInfoMenu.Close();
                ModLog.Debug("[InventoryState] Closed character info menu");
            }
        }

        private void CloseLoot()
        {
            hasSuspendedState = false; // Full close, don't restore
            // Prevent the "Back" event from bleeding into the next frame and opening the pause menu
            EventManager.ignoreNextBack = true;
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv != null)
            {
                popupInv.Close();
                ModLog.Debug("[InventoryState] Closed loot menu");
            }
        }

        private void SwitchCharacterInfoTab(int direction)
        {
            var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu == null) return;

            // Use the shared cycle that includes Dossier (the game's own GoToNextPanel
            // skips it). We're on the inventory tab here, so start from Inventory.
            CharacterInfoState.CyclePanel(charInfoMenu, CharacterInfoMenu.InfoPanel.Inventory, direction);

            ModLog.Debug($"[InventoryState] Switched tab, direction={direction}");
        }

        protected override void SwitchToPartyMember(int index)
        {
            if (isCharacterInfoMenu)
            {
                // CharacterInfoMenu uses INV_PartyList for party buttons, or direct party access
                SwitchPartyViaGameAPI(index);
            }
            else if (isPopupInventoryMenu)
            {
                // PopupInventoryMenu has its own pcContainerButtons
                SwitchPopupPartyMember(index);
            }
        }

        private void SwitchPartyViaGameAPI(int index)
        {
            if (!MonoBehaviourSingleton<Game>.HasInstance()) return;

            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            if (party == null || party.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("No party members available");
                return;
            }

            if (index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt($"No party member at position {index + 1}, {party.Count} available");
                return;
            }

            PC pc = party[index];
            if (pc == null) return;

            // Use the same mechanism as INV_PartyList.OnPCContainerClicked
            MonoBehaviourSingleton<InputManager>.GetInstance().ClearSelection();
            pc.MakeLeader();
            MonoBehaviourSingleton<InputManager>.GetInstance().AddToSelection(pc);

            isDirty = true;

            string pcName = UITextExtractor.CleanText(
                Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
            ScreenReaderManager.SpeakInterrupt($"Selected {pcName}");
            ModLog.Debug($"[InventoryState] Switched to party member {index + 1}: {pcName}");
        }

        private void SwitchPopupPartyMember(int index)
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            if (!MonoBehaviourSingleton<Game>.HasInstance()) return;
            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            if (party == null || party.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("No party members available");
                return;
            }

            if (index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt($"No party member at position {index + 1}, {party.Count} available");
                return;
            }

            // Use the game's own OnButtonDown handler which properly updates pcSelected
            // via EventInfo_CharacterSelectionChanged -> OnPlayerSelected
            PC requested = party[index];
            popupInv.OnButtonDown($"Select Player {index + 1}");
            isDirty = true;

            // SelectPlayer does not necessarily honour the request: in combat it force-swaps
            // to the current actor, and outside the player's turn it returns without doing
            // anything at all (PopupInventoryMenu.cs:724). Report who is ACTUALLY selected
            // now rather than who was asked for — on a Ranger Locker this decides whose
            // backpack the deposit zone is showing.
            PC actual = GetCurrentPC();
            string actualName = actual != null && actual.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(actual.pcTemplate.displayName, false, false, string.Empty))
                : null;
            string requestedName = requested != null && requested.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(requested.pcTemplate.displayName, false, false, string.Empty))
                : $"Party member {index + 1}";

            if (actual != null && requested != null && actual != requested)
            {
                ScreenReaderManager.SpeakInterrupt(
                    $"Can't switch to {requestedName} right now, still {actualName}");
                ModLog.Debug($"[InventoryState] Popup party switch refused: wanted {requestedName}, got {actualName}");
                return;
            }

            string spoken = actualName ?? requestedName;
            ScreenReaderManager.SpeakInterrupt(
                currentZone == NavigationZone.PlayerItems
                    ? $"Selected {spoken}, showing their backpack"
                    : $"Selected {spoken}");
            ModLog.Debug($"[InventoryState] Popup party switch to {index + 1}: {spoken}");
        }

        private void CycleFilter()
        {
            InventoryContainer container = GetActiveInventoryContainer();
            if (container == null)
            {
                ScreenReaderManager.SpeakInterrupt("No filter available");
                return;
            }

            // Get current filter
            InventoryFilter currentFilter = container.GetFilter();

            // Cycle through useful filters
            InventoryFilter[] filterOrder = new InventoryFilter[]
            {
                InventoryFilter.AllWithJunk,
                InventoryFilter.Weapon,
                InventoryFilter.Armor,
                InventoryFilter.Ammo,
                InventoryFilter.Consumables,
                InventoryFilter.Misc,
                InventoryFilter.Junk
            };

            int currentIdx = Array.IndexOf(filterOrder, currentFilter);
            int nextIdx = (currentIdx + 1) % filterOrder.Length;
            InventoryFilter newFilter = filterOrder[nextIdx];

            SetFilter.Invoke(container, newFilter);
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt($"Filter: {GetFilterName(newFilter)}");
        }

        #endregion

        #region Info Browser

        protected override List<string> InfoLines(ItemInstance item)
        {
            PC pc = GetCurrentPC();

            // "Equipped in: X" — only when the focused element is an equipment slot.
            string equippedSlotName = Current is INV_EquipmentSlot focusedSlot ? GetSlotName(focusedSlot.equipmentSlot) : null;

            // Comparison vs the equipped item — suppressed when the focused item is itself
            // equipped (Equipment zone), matching the prior behaviour.
            ItemInstance comparisonEquipped = currentZone != NavigationZone.Equipment
                ? GetEquippedComparisonItem(item, pc)
                : null;

            return InventoryFormatting.BuildItemInfoLines(
                item, pc,
                equippedSlotName: equippedSlotName,
                comparisonEquipped: comparisonEquipped,
                valueLinesOverride: null);
        }

        // Returns the equipped ItemInstance to compare the focused item against:
        //   - Weapons → INV_MainPanel.weaponSlot1 (always slot 1, never slot 2)
        //   - Armor/Wearable → equipped item in the slot that matches the focused
        //     item's ItemTemplate_Equipment.slot
        // Falls back to iterating pc.equipment when INV_MainPanel isn't present
        // (e.g. PopupInventoryMenu loot context). Returns null when nothing equipped.
        private ItemInstance GetEquippedComparisonItem(ItemInstance focused, PC pc)
        {
            if (focused == null || pc == null) return null;

            if (focused is ItemInstance_Weapon)
            {
                var mainPanel = GetINV_MainPanel();
                if (mainPanel != null && mainPanel.weaponSlot1 != null)
                {
                    var dragDrop = mainPanel.weaponSlot1.GetCurrentItem(false);
                    var item = dragDrop != null ? dragDrop.GetItem() : null;
                    if (item != null) return item;
                }

                // Fallback for loot-popup context: match by slot 1 weapon template.
                var slot1Tpl = pc.pcStats != null ? pc.pcStats.GetWeaponTemplate(false) : null;
                var equipment = pc.inventory != null ? pc.inventory.equipment : null;
                if (slot1Tpl != null && equipment != null)
                {
                    foreach (ItemInstance i in equipment)
                    {
                        if (i != null && i is ItemInstance_Weapon && i.template == slot1Tpl)
                            return i;
                    }
                }
                return null;
            }

            if (focused is ItemInstance_Armor || focused is ItemInstance_Wearable)
            {
                var focusedTpl = focused.template as ItemTemplate_Equipment;
                if (focusedTpl == null) return null;
                EquipmentSlot targetSlot = focusedTpl.slot;

                var mainPanel = GetINV_MainPanel();
                if (mainPanel != null)
                {
                    foreach (INV_EquipmentSlot slot in EquipmentSlots(mainPanel))
                    {
                        if (slot == null || slot.equipmentSlot != targetSlot) continue;
                        var dragDrop = slot.GetCurrentItem(false);
                        var item = dragDrop != null ? dragDrop.GetItem() : null;
                        if (item != null) return item;
                        break;
                    }
                }

                var equipment = pc.inventory != null ? pc.inventory.equipment : null;
                if (equipment != null)
                {
                    foreach (ItemInstance i in equipment)
                    {
                        if (i != null && i.template is ItemTemplate_Equipment t && t.slot == targetSlot)
                            return i;
                    }
                }
            }

            return null;
        }

        protected override ItemInstance ItemOf(object entry)
        {
            INV_DragDropItem item = DragDropItemOf(entry);
            return item == null ? null : item.GetItem();
        }

        #endregion

        #region Announcements

        private void AnnounceInventoryContext()
        {
            var pc = GetCurrentPC();
            string pcName = pc != null && pc.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty))
                : "Unknown";

            string zoneName = currentZone == NavigationZone.Equipment ? "Equipment" : "Backpack";
            string info = $"{pcName}, {zoneName}, {Place}";

            // Add current filter
            var container = GetActiveInventoryContainer();
            if (container != null)
            {
                string filterName = GetFilterName(container.GetFilter());
                info += $", filter: {filterName}";
            }

            ScreenReaderManager.SpeakInterrupt(info);
        }

        private void AnnounceLootContext()
        {
            var pc = GetCurrentPC();
            string pcName = pc != null && pc.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty))
                : "Unknown";

            // On a Ranger Locker the direction of a transfer depends on which side of the
            // Left/Right cycle you are on, and the two sides sound identical otherwise —
            // so state it.
            if (currentZone == NavigationZone.PlayerItems)
            {
                ScreenReaderManager.SpeakInterrupt(
                    $"{GetPlayerBackpackLabel()}, {Place}, " +
                    $"Enter stores into {GetContainerName()}");
                return;
            }

            string info = $"{GetContainerName()}, {Place}, goes to {pcName}";
            if (GetDropoffMenu() != null)
                info += ", Left or Right for " + GetPlayerBackpackLabel() + " to store items";
            ScreenReaderManager.SpeakInterrupt(info);
        }

        protected override string Describe(object current)
        {
            if (current is INV_EquipmentSlot slot)
            {
                var equipped = slot.GetCurrentItem(false);
                if (equipped != null)
                {
                    ItemInstance item = equipped.GetItem();
                    if (item != null)
                    {
                        string itemAnnouncement = InventoryFormatting.FormatItemAnnouncement(item, detailed: true);
                        return $"{GetSlotName(slot.equipmentSlot)}: {itemAnnouncement}";
                    }
                }
                return $"{GetSlotName(slot.equipmentSlot)}: empty";
            }

            if (current is INV_DragDropItem dragDropItem)
            {
                ItemInstance item = dragDropItem.GetItem();
                if (item != null)
                {
                    return InventoryFormatting.FormatItemAnnouncement(item, detailed: true);
                }
                return "Empty item";
            }

            return null;
        }

        #endregion

        #region Helpers

        private INV_MainPanel GetINV_MainPanel()
        {
            var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu == null) return null;

            return charInfoMenu.GetComponentInChildren<INV_MainPanel>();
        }

        /// <summary>The loose item, or what is in the slot.</summary>
        private static INV_DragDropItem DragDropItemOf(object entry)
        {
            return entry is INV_EquipmentSlot slot ? slot.GetCurrentItem(false) : entry as INV_DragDropItem;
        }

        /// <summary>
        /// Dismisses the companion whose sheet is open, via the game's own
        /// CharacterInfoMenu.OnDismissClicked — which raises the standard "Are you sure?"
        /// ModalMessageMenu that DialogState already reads, then calls
        /// Game.RemoveCNPCFromParty(transferInventory: true).
        ///
        /// Every reason the button would be hidden or greyed out is spoken here instead.
        /// Vanilla communicates them visually or not at all: a non-CNPC simply has no button
        /// (INV_MainPanel.cs:111), and on the world map the button is disabled with no
        /// explanation whatsoever (INV_MainPanel.cs:169).
        /// </summary>
        private void DismissCurrentCompanion()
        {
            var pc = GetCurrentPC();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt("No character selected");
                return;
            }

            string name = pc.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty))
                : "This character";

            // Only companions can be dismissed — CharacterInfoMenu.OnDismissConfirmed just
            // logs a warning and does nothing for a created ranger (CharacterInfoMenu.cs:608).
            if (!pc.isCNPC)
            {
                ScreenReaderManager.SpeakInterrupt(
                    name + " is one of your own rangers and can't be dismissed. Only companions can leave the party");
                return;
            }

            if (MonoBehaviourSingleton<CombatManager>.HasInstance() &&
                MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
            {
                ScreenReaderManager.SpeakInterrupt("You can't dismiss a party member during combat");
                return;
            }

            if (pc.healthState >= PC.HealthState.Unconscious)
            {
                ScreenReaderManager.SpeakInterrupt("You can't dismiss " + name + " while they are unconscious");
                return;
            }

            // OnDismissClicked silently does nothing on the world map (its whole body is
            // wrapped in !HUD_WorldMapController.HasInstance()), so say why.
            if (MonoBehaviourSingleton<HUD_WorldMapController>.HasInstance())
            {
                ScreenReaderManager.SpeakInterrupt(
                    "You can't dismiss " + name + " on the world map. Travel to a location first");
                return;
            }

            var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu == null)
            {
                ScreenReaderManager.SpeakInterrupt("Dismiss unavailable");
                return;
            }

            // The confirm text CharacterInfoMenu builds does NOT mention the inventory
            // transfer (CHA_CNPCEntry's does), so state the consequence before the modal
            // takes over the announcement.
            ScreenReaderManager.SpeakInterrupt(
                "Dismissing " + name + ". Their inventory transfers to the party");
            ModLog.Debug("[InventoryState] Dismiss requested for " + name);

            try
            {
                charInfoMenu.OnDismissClicked(null);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[InventoryState] OnDismissClicked failed: " + ex.Message);
                ScreenReaderManager.SpeakInterrupt("Dismiss failed");
            }
        }

        private PC GetCurrentPC()
        {
            if (isCharacterInfoMenu)
            {
                var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
                if (charInfoMenu != null)
                {
                    return SheetPC.Get(charInfoMenu);
                }
            }
            else if (isPopupInventoryMenu)
            {
                var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
                if (popupInv != null)
                {
                    return LootingPC.Get(popupInv);
                }
            }

            // Fallback
            if (MonoBehaviourSingleton<Game>.HasInstance())
                return MonoBehaviourSingleton<Game>.GetInstance().GetFirstSelectedPC();

            return null;
        }

        private InventoryContainer GetActiveInventoryContainer()
        {
            if (isPopupInventoryMenu)
            {
                // In the locker's backpack zone the filter (and what Tab says) must describe
                // the ranger's grid, not the locker's — they are two separate containers.
                if (currentZone == NavigationZone.PlayerItems)
                {
                    var dropoff = GetDropoffMenu();
                    if (dropoff != null) return dropoff.playerInventoryContainer;
                }

                var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
                return popupInv?.inventoryContainer;
            }

            if (isCharacterInfoMenu)
            {
                // CharacterInfoMenu uses CHA_InventoryPanel which has an InventoryContainer
                var charInfoMenu = UnityEngine.Object.FindObjectOfType<CharacterInfoMenu>();
                if (charInfoMenu != null)
                {
                    var invPanel = charInfoMenu.GetComponentInChildren<CHA_InventoryPanel>();
                    if (invPanel != null)
                    {
                        return invPanel.GetComponentInChildren<InventoryContainer>();
                    }
                }
            }

            return null;
        }

        private string GetContainerName()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return "Unknown";

            if (popupInv.sourceLabel != null && !string.IsNullOrEmpty(popupInv.sourceLabel.text))
                return UITextExtractor.CleanText(popupInv.sourceLabel.text);

            return "Container";
        }

        private int GetPopupInstanceId()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            return popupInv != null ? popupInv.GetInstanceID() : 0;
        }

        private void DetectPopupInstanceChange()
        {
            var popupInv = UnityEngine.Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null || !popupInv.gameObject.activeInHierarchy) return;

            int currentId = popupInv.GetInstanceID();
            if (trackedPopupInstanceId == 0 || currentId == trackedPopupInstanceId) return;

            ModLog.Debug($"[InventoryState] Popup swap detected (old={trackedPopupInstanceId}, new={currentId}), re-announcing");
            trackedPopupInstanceId = currentId;
            currentZone = NavigationZone.ContainerItems;
            Rebuild();

            ScreenReaderManager.SpeakInterrupt("Loot");
            if (entries.Count > 0)
                AnnounceCurrent(interrupt: false);
        }

        protected override string EmptyMessage
        {
            get
            {
                switch (currentZone)
                {
                    case NavigationZone.Equipment: return "No equipment slots available";
                    case NavigationZone.ContainerItems: return "Container is empty";
                    default: return "Backpack is empty";
                }
            }
        }

        private string GetSlotName(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Head: return "Head";
                case EquipmentSlot.Torso: return "Torso";
                case EquipmentSlot.Legs: return "Legs";
                case EquipmentSlot.Shoulders: return "Shoulders";
                case EquipmentSlot.WeaponR: return "Primary weapon";
                case EquipmentSlot.WeaponL: return "Secondary weapon";
                case EquipmentSlot.Trinket1: return "Trinket 1";
                case EquipmentSlot.Trinket2: return "Trinket 2";
                case EquipmentSlot.Trinket3: return "Trinket 3";
                case EquipmentSlot.UnderArmor: return "Armor";
                case EquipmentSlot.GasMask: return "Gas mask";
                case EquipmentSlot.RadSuit: return "Radiation suit";
                case EquipmentSlot.Canteen: return "Canteen";
                case EquipmentSlot.Packs: return "Backpack";
                default: return slot.ToString();
            }
        }

        private string GetFilterName(InventoryFilter filter)
        {
            switch (filter)
            {
                case InventoryFilter.AllWithJunk: return "All items";
                case InventoryFilter.All: return "All except junk";
                case InventoryFilter.Weapon: return "Weapons";
                case InventoryFilter.Armor: return "Armor";
                case InventoryFilter.Ammo: return "Ammo";
                case InventoryFilter.Trinket: return "Trinkets";
                case InventoryFilter.Crafting: return "Crafting";
                case InventoryFilter.Misc: return "Miscellaneous";
                case InventoryFilter.Favorites: return "Favorites";
                case InventoryFilter.Junk: return "Junk";
                case InventoryFilter.Consumables: return "Consumables";
                default: return filter.ToString();
            }
        }

        #endregion
    }
}
