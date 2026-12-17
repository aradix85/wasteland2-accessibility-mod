using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// A screen that shows items in lists: the backpack and loot, the shop, and giving things away.
    /// Holds what those have in common: the list of the zone one is in, the keys that walk it, saying
    /// an entry with its place, and the details of an item. Subclasses fill the list and act on it.
    /// </summary>
    public abstract class ItemListState : AccessibilityStateBase
    {
        protected readonly List<object> entries = new List<object>();
        protected readonly ListBrowser browser;
        protected readonly ItemInfoPanel itemInfo = new ItemInfoPanel();

        // The game's screen this list belongs to. With another screen over it for a while, one comes
        // back to the same entry; a screen that was closed starts at the top.
        private MonoBehaviour shownScreen;

        // The list no longer matches the game and is filled again before the next key.
        protected bool isDirty;
        private int seenInventoryVersion;

        protected ItemListState()
        {
            browser = new ListBrowser(() => entries.Count, () => AnnounceCurrent(interrupt: true),
                () => ScreenReaderManager.SpeakInterrupt(EmptyMessage), sideways: false);
        }

        /// <summary>The game's screen while it is open, also under another one; null when it is closed.</summary>
        protected abstract MonoBehaviour OpenScreen { get; }

        /// <summary>Fills the first list of a screen just opened and says what it is.</summary>
        protected abstract void Open();

        /// <summary>Steps aside for whatever lies over the list, and speaks up again when that is gone.</summary>
        public override bool IsActive =>
            MonoBehaviourSingleton<GUIManager>.HasInstance() && OpenScreen != null && !IsCovered;

        private static bool IsCovered =>
            MonoBehaviourSingleton<GUIManager>.GetInstance().IsItemInfoScreenOpen() ||
            SceneQueryCache.Find<ModItemMenu>() != null ||
            SceneQueryCache.Find<ModalMessageMenu>() != null ||
            SceneQueryCache.Find<PopupItemResultMenu>() != null;

        /// <summary>What to say when the zone holds nothing.</summary>
        protected abstract string EmptyMessage { get; }

        /// <summary>Fills the list for the zone one is in.</summary>
        protected abstract void FillEntries();

        protected abstract string Describe(object entry);

        /// <summary>The item an entry stands for; null when it is something else, such as a button.</summary>
        protected abstract ItemInstance ItemOf(object entry);

        protected abstract List<string> InfoLines(ItemInstance item);

        protected abstract void SwitchToPartyMember(int place);

        protected object Current => browser.Index >= 0 && browser.Index < entries.Count ? entries[browser.Index] : null;

        protected ItemInstance CurrentItem => Current == null ? null : ItemOf(Current);

        protected string Place => ItemTexts.IndexOfCount(browser.Index + 1, entries.Count);

        public override void OnActivated()
        {
            isDirty = false;
            itemInfo.Reset();
            if (!OpenWhenNew())
            {
                Rebuild();
                AnnounceCurrent(interrupt: true);
            }

            base.OnActivated();
        }

        public override void OnDeactivated()
        {
            if (OpenScreen == null) shownScreen = null;
            entries.Clear();
            itemInfo.Reset();
            base.OnDeactivated();
        }

        /// <summary>True when it was another screen; one may follow the other with nothing in between.</summary>
        protected bool OpenWhenNew()
        {
            MonoBehaviour screen = OpenScreen;
            if (screen == shownScreen) return false;

            shownScreen = screen;
            entries.Clear();
            Open();
            return true;
        }

        /// <summary>Any change to any inventory, also one the mod did not make, makes the list stale.</summary>
        protected bool InventoryChanged()
        {
            return InventoryChangeTracker.HasChanged(ref seenInventoryVersion);
        }

        protected virtual void Rebuild()
        {
            isDirty = false;
            entries.Clear();
            FillEntries();
            browser.KeepInside();
        }

        /// <summary>Goes to another list, at its top.</summary>
        protected void RebuildFromTop()
        {
            entries.Clear();
            browser.Index = 0;
            Rebuild();
        }

        /// <summary>The details of an item have all keys while they are open.</summary>
        protected bool HandleItemInfo()
        {
            if (!itemInfo.IsOpen) return false;
            itemInfo.HandleInput();
            return true;
        }

        /// <summary>The keys that do the same in every list of items.</summary>
        protected bool HandleListKeys()
        {
            if (browser.HandleKeys()) return true;

            if (Input.GetKeyDown(KeyCode.I))
            {
                ItemInstance item = CurrentItem;
                if (item == null || item.template == null) ScreenReaderManager.SpeakInterrupt(ItemTexts.NoItemSelected);
                else itemInfo.Open(InfoLines(item));
                return true;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                ItemInfoPanel.SayDescription(CurrentItem, ItemTexts.NoItemSelected);
                return true;
            }

            int place = RangerKeys.Pressed();
            if (place < 0) return false;
            SwitchToPartyMember(place);
            return true;
        }

        protected void AnnounceCurrent(bool interrupt)
        {
            string text = Current == null ? EmptyMessage : Describe(Current) + ", " + Place;
            if (interrupt) ScreenReaderManager.SpeakInterrupt(text);
            else ScreenReaderManager.Speak(text);
        }
    }
}
