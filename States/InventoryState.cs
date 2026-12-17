using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Patches;
using Wasteland2AccessibilityMod.Texts;
using Object = UnityEngine.Object;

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
            return ItemTexts.InventoryHelp;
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
        private bool announceExternalChange;
        private float lastSelfInitiatedRebuild = -99f;
        private const float SELF_CHANGE_GRACE = 0.75f;

        /// <summary>The window of a container or a body, which may lie over the character sheet.</summary>
        private static PopupInventoryMenu Popup
        {
            get
            {
                var popup = SceneQueryCache.Find<PopupInventoryMenu>();
                return popup != null && popup.gameObject.activeInHierarchy ? popup : null;
            }
        }

        /// <summary>The inventory page of the character sheet.</summary>
        private static CHA_InventoryPanel Sheet
        {
            get
            {
                var sheet = SceneQueryCache.Find<CharacterInfoMenu>();
                if (sheet == null || !sheet.gameObject.activeInHierarchy) return null;
                var panel = sheet.GetComponentInChildren<CHA_InventoryPanel>();
                return panel != null && panel.gameObject.activeInHierarchy ? panel : null;
            }
        }

        protected override MonoBehaviour OpenScreen
        {
            get
            {
                PopupInventoryMenu popup = Popup;
                return popup != null ? (MonoBehaviour)popup : Sheet;
            }
        }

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
                var modItemMenu = SceneQueryCache.Find<ModItemMenu>();
                if (modItemMenu != null && modItemMenu.gameObject.activeInHierarchy) return false;

                // Yield when ModalMessageMenu is open (e.g. mod confirmation dialog)
                // This ensures inventory rebuilds after the dialog closes and items are consumed
                var modalMenu = SceneQueryCache.Find<ModalMessageMenu>();
                if (modalMenu != null && modalMenu.gameObject.activeInHierarchy) return false;

                // Yield when the field-strip result popup is open (ItemResultState handles it).
                // Otherwise this state re-activates the same frame the popup opens and its
                // OnActivated announcement interrupts the strip result. On close, we re-activate
                // and re-announce the focused item, which is the desired feedback.
                var resultMenu = SceneQueryCache.Find<PopupItemResultMenu>();
                if (resultMenu != null && resultMenu.gameObject.activeInHierarchy) return false;

                return OpenScreen != null;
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
                // Already dirty: an action in this screen asked for it.
                announceExternalChange = !isDirty &&
                                         Time.realtimeSinceStartup - lastSelfInitiatedRebuild > SELF_CHANGE_GRACE;
                isDirty = true;
            }

            // Rebuild lists if dirty
            if (isDirty)
            {
                if (!announceExternalChange) lastSelfInitiatedRebuild = Time.realtimeSinceStartup;
                Rebuild();
                announceExternalChange = false;
            }

            OpenWhenNew();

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

            if (HandleListKeys()) return true;

            return Popup != null ? HandlePopupInventoryInput() : HandleCharacterInfoInput();
        }

        public override void OnActivated()
        {
            IsManagedNavigation = true;
            base.OnActivated();
        }

        public override void OnDeactivated()
        {
            IsManagedNavigation = false;
            base.OnDeactivated();
        }

        protected override void Open()
        {
            bool loot = Popup != null;
            currentZone = loot ? NavigationZone.ContainerItems : NavigationZone.Equipment;
            RebuildFromTop();

            // Only a Ranger Locker also takes things.
            ScreenReaderManager.SpeakInterrupt(!loot ? CommonTexts.Inventory
                : GetDropoffMenu() == null ? CommonTexts.Loot
                : ItemTexts.RangerLockerLeftOrRight);

            // The first item at once, so that no key is needed to know what is there. The window of a
            // container may still be filling; HandleInput says its first item when it is there.
            if (entries.Count > 0) AnnounceCurrent(interrupt: false);
        }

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
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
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
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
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
                ScreenReaderManager.SpeakInterrupt(entries.Count == 0 ? EmptyMessage : ItemTexts.ItemGone);
                AnnounceCurrent(interrupt: false);
            }
        }

        #endregion

        #region Navigation

        private void SwitchZone()
        {
            if (currentZone == NavigationZone.Equipment)
            {
                currentZone = NavigationZone.Backpack;
                RebuildFromTop();
                string announcement = ItemTexts.BackpackItems(entries.Count);
                ScreenReaderManager.SpeakInterrupt(announcement);
            }
            else
            {
                currentZone = NavigationZone.Equipment;
                RebuildFromTop();
                ScreenReaderManager.SpeakInterrupt(ItemTexts.EquipmentSlots);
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
            PopupInventoryMenu popupInv = Popup;
            var containerButtons = popupInv.containerButtons;
            int containerCount = containerButtons != null ? containerButtons.Count : 0;

            // The backpack occupies the slot just past the last container.
            bool hasBackpack = GetDropoffMenu() != null;
            int backpackIdx = containerCount;
            int stopCount = containerCount + (hasBackpack ? 1 : 0);

            if (stopCount <= 1)
            {
                ScreenReaderManager.SpeakInterrupt(ItemTexts.OnlyOneContainer);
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
            if (newIdx < 0)
            {
                newIdx = stopCount - 1;
                wrapped = true;
            }
            else if (newIdx >= stopCount)
            {
                newIdx = 0;
                wrapped = true;
            }

            if (wrapped) MenuCue.PlayWrap();

            if (hasBackpack && newIdx == backpackIdx)
            {
                currentZone = NavigationZone.PlayerItems;
                RebuildFromTop();
                AnnounceZoneChange(GetPlayerBackpackLabel());
                return;
            }

            popupInv.SelectContainer(containerButtons[newIdx]);
            currentZone = NavigationZone.ContainerItems;
            RebuildFromTop();
            AnnounceZoneChange(ItemTexts.Container(GetContainerName()));
        }

        /// <summary>"Ali's backpack" for the ranger whose inventory the locker is showing.</summary>
        private string GetPlayerBackpackLabel()
        {
            var pc = GetCurrentPC();
            if (pc != null && pc.pcTemplate != null)
            {
                string name = UITextExtractor.CleanText(
                    Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
                if (!string.IsNullOrEmpty(name)) return ItemTexts.SBackpack(name);
            }

            return ItemTexts.YourBackpack;
        }

        private void AnnounceZoneChange(string zoneLabel)
        {
            if (entries.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(zoneLabel + ", " + EmptyMessage);
                return;
            }

            ScreenReaderManager.SpeakInterrupt(ItemTexts.ZoneLabelCountItemItems(zoneLabel, entries.Count));
            AnnounceCurrent(interrupt: false);
        }

        #endregion

        #region Actions

        private void OpenContextMenuOnCurrentItem()
        {
            var dragDropItem = DragDropItemOf(Current);
            if (dragDropItem == null)
            {
                ScreenReaderManager.SpeakInterrupt(ItemTexts.NoItemSelected);
                return;
            }

            OpenContextMenu.Invoke(dragDropItem);
        }

        private void QuickEquipUnequip()
        {
            if (currentZone == NavigationZone.Backpack)
            {
                var item = DragDropItemOf(Current);
                if (item == null)
                {
                    ScreenReaderManager.SpeakInterrupt(ItemTexts.NoItemSelected);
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
                    ScreenReaderManager.SpeakInterrupt(ItemTexts.SlotIsEmpty);
                }
            }
        }

        private void TransferCurrentItem()
        {
            var dragDropItem = DragDropItemOf(Current);
            if (dragDropItem == null)
            {
                ScreenReaderManager.SpeakInterrupt(ItemTexts.NoItemSelected);
                return;
            }

            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            ItemInstance item = dragDropItem.GetItem();
            string itemName = item != null
                ? UITextExtractor.CleanText(Language.Localize(item.template.displayName, false, false, string.Empty))
                : ItemTexts.Item;

            // Depositing: the backpack zone only exists on a Ranger Locker, and the deposit
            // action is a different handler from the take one — PopupLootDropoffMenu's
            // OnPlayerItemDoubleClicked calls RemoveItem with source/destination reversed.
            if (currentZone == NavigationZone.PlayerItems)
            {
                var dropoff = GetDropoffMenu();
                if (dropoff == null)
                {
                    ScreenReaderManager.SpeakInterrupt(ItemTexts.ThisContainerDoesntAcceptItems);
                    return;
                }

                // OnPlayerItemDoubleClicked silently ignores owned ("original property")
                // items, so say why instead of appearing to do nothing.
                if (item != null && item.isOriginalProperty)
                {
                    ScreenReaderManager.SpeakInterrupt(
                        ItemTexts.BelongsToSomeoneElseAnd(itemName));
                    return;
                }

                dropoff.OnPlayerItemDoubleClicked(dragDropItem.gameObject);
                isDirty = true;
                ScreenReaderManager.SpeakInterrupt(ItemTexts.Stored(itemName));
                ModLog.Debug($"[InventoryState] Stored item in locker: {itemName}");
                return;
            }

            // Use OnItemDoubleClicked which is the game's own transfer mechanism
            popupInv.OnItemDoubleClicked(dragDropItem.gameObject);
            isDirty = true;

            ScreenReaderManager.SpeakInterrupt(ItemTexts.Took(itemName));
            ModLog.Debug($"[InventoryState] Took item: {itemName}");
        }

        private void TakeAll()
        {
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            popupInv.OnTakeAllClicked();
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt(ItemTexts.TakingAllItems);
        }

        private void DistributeAll()
        {
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            popupInv.OnDistributeAllClicked();
            isDirty = true;
            ScreenReaderManager.SpeakInterrupt(ItemTexts.DistributingAllItems);
        }

        private void CloseInventory()
        {
            // Prevent the "Back" event from bleeding into the next frame and opening the pause menu
            EventManager.ignoreNextBack = true;
            var charInfoMenu = Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu != null)
            {
                charInfoMenu.Close();
                ModLog.Debug("[InventoryState] Closed character info menu");
            }
        }

        private void CloseLoot()
        {
            // Prevent the "Back" event from bleeding into the next frame and opening the pause menu
            EventManager.ignoreNextBack = true;
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv != null)
            {
                popupInv.Close();
                ModLog.Debug("[InventoryState] Closed loot menu");
            }
        }

        private void SwitchCharacterInfoTab(int direction)
        {
            var charInfoMenu = Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu == null) return;

            // Use the shared cycle that includes Dossier (the game's own GoToNextPanel
            // skips it). We're on the inventory tab here, so start from Inventory.
            CharacterInfoState.CyclePanel(charInfoMenu, CharacterInfoMenu.InfoPanel.Inventory, direction);

            ModLog.Debug($"[InventoryState] Switched tab, direction={direction}");
        }

        protected override void SwitchToPartyMember(int index)
        {
            if (Popup == null)
            {
                // CharacterInfoMenu uses INV_PartyList for party buttons, or direct party access
                SwitchPartyViaGameAPI(index);
            }
            else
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
                ScreenReaderManager.SpeakInterrupt(ItemTexts.NoPartyMembersAvailable);
                return;
            }

            if (index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.NoPartyMemberAtPosition(index, party.Count));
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
            ScreenReaderManager.SpeakInterrupt(ItemTexts.Selected(pcName));
            ModLog.Debug($"[InventoryState] Switched to party member {index + 1}: {pcName}");
        }

        private void SwitchPopupPartyMember(int index)
        {
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return;

            if (!MonoBehaviourSingleton<Game>.HasInstance()) return;
            var party = MonoBehaviourSingleton<Game>.GetInstance().party;
            if (party == null || party.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(ItemTexts.NoPartyMembersAvailable);
                return;
            }

            if (index >= party.Count)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.NoPartyMemberAtPosition(index, party.Count));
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
                ? UITextExtractor.CleanText(
                    Language.Localize(actual.pcTemplate.displayName, false, false, string.Empty))
                : null;
            string requestedName = requested != null && requested.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(requested.pcTemplate.displayName, false, false,
                    string.Empty))
                : ItemTexts.PartyMember(index);

            if (actual != null && requested != null && actual != requested)
            {
                ScreenReaderManager.SpeakInterrupt(
                    ItemTexts.CantSwitchToRightNow(requestedName, actualName));
                ModLog.Debug($"[InventoryState] Popup party switch refused: wanted {requestedName}, got {actualName}");
                return;
            }

            string spoken = actualName ?? requestedName;
            ScreenReaderManager.SpeakInterrupt(
                currentZone == NavigationZone.PlayerItems
                    ? ItemTexts.SelectedShowingTheirBackpack(spoken)
                    : ItemTexts.SelectedSpoken(spoken));
            ModLog.Debug($"[InventoryState] Popup party switch to {index + 1}: {spoken}");
        }

        private void CycleFilter()
        {
            InventoryContainer container = GetActiveInventoryContainer();
            if (container == null)
            {
                ScreenReaderManager.SpeakInterrupt(ItemTexts.NoFilterAvailable);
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
            ScreenReaderManager.SpeakInterrupt(CommonTexts.Filter(GetFilterName(newFilter)));
        }

        #endregion

        #region Info Browser

        protected override List<string> InfoLines(ItemInstance item)
        {
            PC pc = GetCurrentPC();

            // "Equipped in: X" — only when the focused element is an equipment slot.
            string equippedSlotName =
                Current is INV_EquipmentSlot focusedSlot ? GetSlotName(focusedSlot.equipmentSlot) : null;

            // Comparison vs the equipped item — suppressed when the focused item is itself
            // equipped (Equipment zone), matching the prior behaviour.
            ItemInstance comparisonEquipped = currentZone != NavigationZone.Equipment
                ? InventoryFormatting.ResolveEquippedComparisonItem(item, pc)
                : null;

            return InventoryFormatting.BuildItemInfoLines(
                item, pc,
                equippedSlotName: equippedSlotName,
                comparisonEquipped: comparisonEquipped,
                valueLinesOverride: null);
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
                : CommonTexts.Unknown;

            string zoneName = currentZone == NavigationZone.Equipment ? ItemTexts.Equipment : ItemTexts.Backpack;
            string info = $"{pcName}, {zoneName}, {Place}";

            // Add current filter
            var container = GetActiveInventoryContainer();
            if (container != null)
            {
                string filterName = GetFilterName(container.GetFilter());
                info += ItemTexts.Filter(filterName);
            }

            ScreenReaderManager.SpeakInterrupt(info);
        }

        private void AnnounceLootContext()
        {
            var pc = GetCurrentPC();
            string pcName = pc != null && pc.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty))
                : CommonTexts.Unknown;

            // On a Ranger Locker the direction of a transfer depends on which side of the
            // Left/Right cycle you are on, and the two sides sound identical otherwise —
            // so state it.
            if (currentZone == NavigationZone.PlayerItems)
            {
                ScreenReaderManager.SpeakInterrupt(
                    ItemTexts.EnterStoresInto(GetPlayerBackpackLabel(), Place, GetContainerName()));
                return;
            }

            string info = ItemTexts.GoesTo(GetContainerName(), Place, pcName);
            if (GetDropoffMenu() != null)
                info += ItemTexts.LeftOrRightForTo(GetPlayerBackpackLabel());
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

                return ItemTexts.Empty(GetSlotName(slot.equipmentSlot));
            }

            if (current is INV_DragDropItem dragDropItem)
            {
                ItemInstance item = dragDropItem.GetItem();
                if (item != null)
                {
                    return InventoryFormatting.FormatItemAnnouncement(item, detailed: true);
                }

                return ItemTexts.EmptyItem;
            }

            return null;
        }

        #endregion

        #region Helpers

        private INV_MainPanel GetINV_MainPanel()
        {
            var charInfoMenu = Object.FindObjectOfType<CharacterInfoMenu>();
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
                ScreenReaderManager.SpeakInterrupt(CommonTexts.NoCharacterSelected);
                return;
            }

            string name = pc.pcTemplate != null
                ? UITextExtractor.CleanText(Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty))
                : ItemTexts.ThisCharacter;

            // Only companions can be dismissed — CharacterInfoMenu.OnDismissConfirmed just
            // logs a warning and does nothing for a created ranger (CharacterInfoMenu.cs:608).
            if (!pc.isCNPC)
            {
                ScreenReaderManager.SpeakInterrupt(
                    ItemTexts.IsOneOfYourOwn(name));
                return;
            }

            if (MonoBehaviourSingleton<CombatManager>.HasInstance() &&
                MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.YouCantDismissAParty);
                return;
            }

            if (pc.healthState >= PC.HealthState.Unconscious)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.YouCantDismissWhileThey(name));
                return;
            }

            // OnDismissClicked silently does nothing on the world map (its whole body is
            // wrapped in !HUD_WorldMapController.HasInstance()), so say why.
            if (MonoBehaviourSingleton<HUD_WorldMapController>.HasInstance())
            {
                ScreenReaderManager.SpeakInterrupt(
                    ItemTexts.YouCantDismissOnThe(name));
                return;
            }

            var charInfoMenu = Object.FindObjectOfType<CharacterInfoMenu>();
            if (charInfoMenu == null)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.DismissUnavailable);
                return;
            }

            // The confirm text CharacterInfoMenu builds does NOT mention the inventory
            // transfer (CHA_CNPCEntry's does), so state the consequence before the modal
            // takes over the announcement.
            ScreenReaderManager.SpeakInterrupt(
                ItemTexts.DismissingTheirInventoryTransfersTo(name));
            ModLog.Debug("[InventoryState] Dismiss requested for " + name);

            try
            {
                charInfoMenu.OnDismissClicked(null);
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[InventoryState] OnDismissClicked failed: " + ex.Message);
                ScreenReaderManager.SpeakInterrupt(ItemTexts.DismissFailed);
            }
        }

        private PC GetCurrentPC()
        {
            if (Popup == null)
            {
                var charInfoMenu = Object.FindObjectOfType<CharacterInfoMenu>();
                if (charInfoMenu != null)
                {
                    return SheetPC.Get(charInfoMenu);
                }
            }
            else
            {
                var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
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
            if (Popup != null)
            {
                // In the locker's backpack zone the filter (and what Tab says) must describe
                // the ranger's grid, not the locker's — they are two separate containers.
                if (currentZone == NavigationZone.PlayerItems)
                {
                    var dropoff = GetDropoffMenu();
                    if (dropoff != null) return dropoff.playerInventoryContainer;
                }

                var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
                return popupInv?.inventoryContainer;
            }

            if (Popup == null)
            {
                // CharacterInfoMenu uses CHA_InventoryPanel which has an InventoryContainer
                var charInfoMenu = Object.FindObjectOfType<CharacterInfoMenu>();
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
            var popupInv = Object.FindObjectOfType<PopupInventoryMenu>();
            if (popupInv == null) return CommonTexts.Unknown;

            if (popupInv.sourceLabel != null && !string.IsNullOrEmpty(popupInv.sourceLabel.text))
                return UITextExtractor.CleanText(popupInv.sourceLabel.text);

            return ItemTexts.ContainerPhrase;
        }

        protected override string EmptyMessage
        {
            get
            {
                switch (currentZone)
                {
                    case NavigationZone.Equipment: return ItemTexts.NoEquipmentSlotsAvailable;
                    case NavigationZone.ContainerItems: return ItemTexts.ContainerIsEmpty;
                    default: return ItemTexts.BackpackIsEmpty;
                }
            }
        }

        private string GetSlotName(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.Head: return CommonTexts.Head;
                case EquipmentSlot.Torso: return CommonTexts.Torso;
                case EquipmentSlot.Legs: return CommonTexts.Legs;
                case EquipmentSlot.Shoulders: return ItemTexts.Shoulders;
                case EquipmentSlot.WeaponR: return ItemTexts.PrimaryWeapon;
                case EquipmentSlot.WeaponL: return ItemTexts.SecondaryWeapon;
                case EquipmentSlot.Trinket1: return ItemTexts.Trinket1;
                case EquipmentSlot.Trinket2: return ItemTexts.Trinket2;
                case EquipmentSlot.Trinket3: return ItemTexts.Trinket3;
                case EquipmentSlot.UnderArmor: return CommonTexts.Armor;
                case EquipmentSlot.GasMask: return ItemTexts.GasMask;
                case EquipmentSlot.RadSuit: return ItemTexts.RadiationSuit;
                case EquipmentSlot.Canteen: return ItemTexts.Canteen;
                case EquipmentSlot.Packs: return ItemTexts.Backpack;
                default: return slot.ToString();
            }
        }

        private string GetFilterName(InventoryFilter filter)
        {
            switch (filter)
            {
                case InventoryFilter.AllWithJunk: return ItemTexts.AllItems;
                case InventoryFilter.All: return ItemTexts.AllExceptJunk;
                case InventoryFilter.Weapon: return CommonTexts.Weapons;
                case InventoryFilter.Armor: return CommonTexts.Armor;
                case InventoryFilter.Ammo: return CommonTexts.Ammo;
                case InventoryFilter.Trinket: return ItemTexts.Trinkets;
                case InventoryFilter.Crafting: return ItemTexts.Crafting;
                case InventoryFilter.Misc: return CommonTexts.Miscellaneous;
                case InventoryFilter.Favorites: return CommonTexts.Favorites;
                case InventoryFilter.Junk: return CommonTexts.Junk;
                case InventoryFilter.Consumables: return CommonTexts.Consumables;
                default: return filter.ToString();
            }
        }

        #endregion
    }
}
