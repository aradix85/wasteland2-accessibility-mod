using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Keyboard navigation and screen reader support for <see cref="CNPCInfoMenu"/> — the
    /// "[NAME] would like to join your party" screen, which doubles as the party-roster
    /// screen when the party is full and someone has to go.
    ///
    /// The screen is a prospective-companion panel plus one <see cref="CHA_CNPCEntry"/> per
    /// current follower, each carrying its own Dismiss button. It DOES wire a real
    /// UIButtonKeys navigation graph (CNPCInfoMenu.cs:66-77), so GenericMenuState could
    /// move around it — but every follower's control is just a button labelled "Dismiss".
    /// The name lives in the entry's sibling nameLabel (CHA_CNPCEntry.cs:39), so the screen
    /// read back as "Dismiss, Dismiss, Dismiss" with no way to tell who was who, and none
    /// of the stats, biography or rogue chance the screen exists to present.
    ///
    /// This state replaces that with a named list: the prospective companion first, then
    /// each follower. Enter accepts on the prospective entry and dismisses on a follower;
    /// both routes end in the game's own "Are you sure?" ModalMessageMenu, which DialogState
    /// already reads and which outranks this state while it is up.
    ///
    /// Above GenericMenuState so it claims this screen, below KeypadState
    /// and DialogState.
    /// </summary>
    public class CNPCInfoState : AccessibilityStateBase
    {
        public override string Name => "CNPCInfo";
        public override int Priority => 58;

        public override string GetHelpText()
        {
            return CharacterTexts.CNPCInfoHelp;
        }

        // One row of the screen: either the recruit being offered or a current follower.
        private class Row
        {
            public bool IsProspect;
            public PC Companion; // the CNPC behind the row (dummy instance for the prospect)
            public CHA_CNPCEntry Entry; // the UI widget, used to trigger vanilla's dismiss flow
            public string Name;
        }

        private readonly List<Row> rows = new List<Row>();
        private int index = -1;
        private bool isDirty = true;
        private string lastAnnounced;

        // The menu instance whose intro has already been spoken. Distinguishes a genuinely
        // new screen from returning after the confirmation modal closed.
        private CNPCInfoMenu introducedMenu;

        // Info browser — Up/Down through the selected character's detail lines, Escape closes.
        private bool isInfoBrowsing;
        private readonly List<string> infoLines = new List<string>();
        private int infoIndex = -1;

        // CHA_CNPCEntry.currentPC and CNPCInfoMenu.currentNPC are private; both are the
        // authoritative link from a UI row back to the character it represents.
        private static readonly PrivateField<CHA_CNPCEntry, CNPC> EntryCompanion =
            new PrivateField<CHA_CNPCEntry, CNPC>("currentPC");

        private static readonly PrivateField<CNPCInfoMenu, NPC> Prospect =
            new PrivateField<CNPCInfoMenu, NPC>("currentNPC");

        private static CNPCInfoMenu GetMenu()
        {
            var menu = SceneQueryCache.Find<CNPCInfoMenu>();
            return (menu != null && menu.gameObject.activeInHierarchy) ? menu : null;
        }

        public override bool IsActive
        {
            get
            {
                var menu = GetMenu();
                if (menu == null) return false;

                // Yield while the dismiss/accept confirmation is stacked on top — DialogState
                // owns ModalMessageMenu, and it also outranks this state.
                var modal = SceneQueryCache.Find<ModalMessageMenu>();
                if (modal != null && modal.gameObject.activeInHierarchy) return false;

                return true;
            }
        }

        public override void OnActivated()
        {
            isDirty = true;
            isInfoBrowsing = false;
            lastAnnounced = null;
            base.OnActivated();

            // The dismiss/accept confirmation deactivates this state while it is up, so
            // coming back from it is NOT a fresh open. Replaying the "would like to join"
            // intro every time a follower is dismissed would be maddening; instead rebuild
            // the (now shorter) roster and report where the cursor landed.
            var menu = GetMenu();
            if (menu != null && menu == introducedMenu)
            {
                BuildRows();
                isDirty = false;
                if (index >= rows.Count) index = rows.Count - 1;
                if (index < 0 && rows.Count > 0) index = 0;

                if (rows.Count == 0)
                    ScreenReaderManager.SpeakInterrupt(CharacterTexts.NoFollowersLeft);
                else
                    AnnounceCurrent(force: true);
                return;
            }

            introducedMenu = menu;
            index = -1;
            AnnounceScreenIntro();
        }

        public override void OnDeactivated()
        {
            // Keep rows/index so returning from the confirmation modal resumes in place;
            // OnActivated rebuilds them against the live UI anyway.
            infoLines.Clear();
            isInfoBrowsing = false;
            base.OnDeactivated();
        }

        public override bool HandleInput()
        {
            // The screen's own UIButtonKeys graph would otherwise consume the same arrows
            // and Enter, moving the highlight underneath us and double-firing buttons.
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (isDirty)
            {
                BuildRows();
                isDirty = false;
            }

            if (isInfoBrowsing)
                return HandleInfoBrowsing();

            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                Move(-1);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                Move(1);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Home))
            {
                MoveTo(0);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.End))
            {
                MoveTo(rows.Count - 1);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ActivateSelected();
                return true;
            }

            if (Input.GetKeyDown(KeyCode.I))
            {
                OpenInfoBrowser();
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                AnnounceCurrent(force: true);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.C))
            {
                AnnouncePartySpace();
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Decline();
                return true;
            }

            return true;
        }

        // --- Rows ---

        private void BuildRows()
        {
            rows.Clear();
            var menu = GetMenu();
            if (menu == null) return;

            // The recruit. Its CHA_CNPCEntry holds a dummy CNPC built by CreateDummyCNPC,
            // which is what carries the previewed stats; the real NPC is menu.currentNPC.
            if (menu.prospectiveCNPCEntry != null)
            {
                var prospectPC = EntryCompanion.Get(menu.prospectiveCNPCEntry);
                string name = ResolveName(prospectPC);
                if (string.IsNullOrEmpty(name) || name == CommonTexts.Unknown)
                    name = ResolveProspectNameFromMenu(menu) ?? name;

                rows.Add(new Row
                {
                    IsProspect = true,
                    Companion = prospectPC,
                    Entry = menu.prospectiveCNPCEntry,
                    Name = name
                });
            }

            // Current followers, taken from the live entry widgets rather than Game.party so
            // a row dismissed mid-screen (CHA_CNPCEntry.SelfDestruct deactivates it) drops
            // out of the list exactly when it drops out of the UI.
            if (menu.partyGrid != null)
            {
                var entries = menu.partyGrid.GetComponentsInChildren<CHA_CNPCEntry>(false);
                foreach (var entry in entries)
                {
                    if (entry == null || !entry.gameObject.activeInHierarchy) continue;
                    if (entry == menu.prospectiveCNPCEntry) continue;

                    var companion = EntryCompanion.Get(entry);
                    rows.Add(new Row
                    {
                        IsProspect = false,
                        Companion = companion,
                        Entry = entry,
                        Name = ResolveName(companion)
                    });
                }
            }

            if (index >= rows.Count) index = rows.Count - 1;
            if (index < 0 && rows.Count > 0) index = 0;
        }

        private string ResolveName(PC pc)
        {
            if (pc == null || pc.pcTemplate == null) return CommonTexts.Unknown;
            return UITextExtractor.CleanText(
                Language.Localize(pc.pcTemplate.displayName, false, false, string.Empty));
        }

        private string ResolveProspectNameFromMenu(CNPCInfoMenu menu)
        {
            NPC npc = Prospect.Get(menu);
            if (npc == null || npc.npcTemplate == null) return null;
            return UITextExtractor.CleanText(
                Language.Localize(npc.npcTemplate.displayName, false, false, string.Empty));
        }

        // --- Navigation ---

        private void Move(int delta)
        {
            if (rows.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt(CharacterTexts.NothingToSelect);
                return;
            }

            int next = index + delta;
            if (next < 0) next = 0;
            if (next >= rows.Count) next = rows.Count - 1;
            if (next == index)
            {
                AnnounceCurrent(force: true);
                return;
            }

            index = next;
            AnnounceCurrent();
        }

        private void MoveTo(int target)
        {
            if (rows.Count == 0) return;
            index = Mathf.Clamp(target, 0, rows.Count - 1);
            AnnounceCurrent(force: true);
        }

        private Row Current
        {
            get { return (index >= 0 && index < rows.Count) ? rows[index] : null; }
        }

        // --- Announcements ---

        private void AnnounceScreenIntro()
        {
            BuildRows();
            isDirty = false;

            string prospect = rows.Count > 0 && rows[0].IsProspect ? rows[0].Name : CharacterTexts.Someone;
            int followers = 0;
            foreach (var row in rows)
                if (!row.IsProspect)
                    followers++;

            bool hasRoom = HasRoomInParty();
            string space = hasRoom
                ? CharacterTexts.ThereIsRoomInYour
                : CharacterTexts.YourPartyIsFullDismiss;

            ScreenReaderManager.SpeakInterrupt(
                CharacterTexts.WouldLikeToJoinYour(prospect, space, followers));

            if (rows.Count > 0)
            {
                index = 0;
                AnnounceCurrent(force: true, interrupt: false);
            }
        }

        private void AnnounceCurrent(bool force = false, bool interrupt = true)
        {
            var row = Current;
            if (row == null) return;

            string text = FormatRow(row);
            if (!force && text == lastAnnounced) return;
            lastAnnounced = text;

            if (interrupt) ScreenReaderManager.SpeakInterrupt(text);
            else ScreenReaderManager.Speak(text);
        }

        private string FormatRow(Row row)
        {
            var parts = new List<string>();
            parts.Add(row.Name);

            if (row.IsProspect)
            {
                parts.Add(CharacterTexts.WantsToJoin);
                parts.Add(HasRoomInParty()
                    ? CharacterTexts.EnterToAccept
                    : CharacterTexts.PartyFullDismissSomeoneFirst);
            }
            else
            {
                parts.Add(CharacterTexts.CurrentFollower);

                // Rogue chance is the number this screen is really for, and vanilla buries
                // it in a hover tooltip (INV_MainPanel.cs:143 builds the same figure).
                string rogue = FormatRogueChance(row.Companion);
                if (!string.IsNullOrEmpty(rogue)) parts.Add(rogue);

                // CHA_CNPCEntry disables its own Dismiss button for a downed companion
                // (CHA_CNPCEntry.cs:69) without saying why.
                if (row.Companion != null && row.Companion.healthState >= PC.HealthState.Unconscious)
                    parts.Add(CharacterTexts.UnconsciousCantBeDismissed);
                else
                    parts.Add(CharacterTexts.EnterToDismiss);
            }

            parts.Add(CommonTexts.IndexOfCount(index, rows.Count));
            return string.Join(", ", parts.ToArray());
        }

        private string FormatRogueChance(PC pc)
        {
            var cnpc = pc as CNPC;
            if (cnpc == null || cnpc.cnpcTemplate == null) return null;
            return CharacterTexts.RogueChance(Mathf.RoundToInt(cnpc.GetRogueChance()));
        }

        private void AnnouncePartySpace()
        {
            int size = 0;
            int cnpcs = 0;
            if (MonoBehaviourSingleton<Game>.HasInstance())
            {
                var party = MonoBehaviourSingleton<Game>.GetInstance().party;
                if (party != null)
                {
                    size = party.Count;
                    foreach (var member in party)
                        if (member != null && member.isCNPC)
                            cnpcs++;
                }
            }

            ScreenReaderManager.SpeakInterrupt(
                CharacterTexts.PartyHas(size, cnpcs, HasRoomInParty()));
        }

        private static bool HasRoomInParty()
        {
            return MonoBehaviourSingleton<Game>.HasInstance()
                   && MonoBehaviourSingleton<Game>.GetInstance().HasRoomInParty();
        }

        // --- Actions ---

        private void ActivateSelected()
        {
            var row = Current;
            var menu = GetMenu();
            if (row == null || menu == null) return;

            if (row.IsProspect)
            {
                // Vanilla greys out Accept when the party is full (CheckAcceptButton,
                // CNPCInfoMenu.cs:118) and says nothing about why.
                if (!HasRoomInParty())
                {
                    ScreenReaderManager.SpeakInterrupt(
                        CharacterTexts.YourPartyIsFullDismissA(row.Name));
                    return;
                }

                ScreenReaderManager.SpeakInterrupt(CharacterTexts.JoinsYourParty(row.Name));
                ModLog.Debug("[CNPCInfoState] Accepting " + row.Name);
                menu.OnAcceptClicked();
                return;
            }

            DismissRow(row);
        }

        private void DismissRow(Row row)
        {
            if (row.Entry == null)
            {
                ScreenReaderManager.SpeakInterrupt(CommonTexts.DismissUnavailable);
                return;
            }

            if (MonoBehaviourSingleton<CombatManager>.HasInstance() &&
                MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
            {
                // OnDismissClicked would raise its own modal here; saying it directly is
                // faster and the modal still follows if the click gets that far.
                ScreenReaderManager.SpeakInterrupt(CommonTexts.YouCantDismissAParty);
                return;
            }

            if (row.Companion != null && row.Companion.healthState >= PC.HealthState.Unconscious)
            {
                ScreenReaderManager.SpeakInterrupt(
                    CommonTexts.YouCantDismissWhileThey(row.Name));
                return;
            }

            ScreenReaderManager.SpeakInterrupt(CharacterTexts.Dismissing(row.Name));
            ModLog.Debug("[CNPCInfoState] Dismiss requested for " + row.Name);

            // Vanilla's own flow: raises the "Are you sure?" ModalMessageMenu (whose text
            // names the ranger receiving the inventory), then RemoveCNPCFromParty and
            // SelfDestruct on confirm. DialogState reads the modal.
            row.Entry.OnDismissClicked();

            // The row disappears once the dismissal is confirmed, so rebuild on return.
            isDirty = true;
        }

        private void Decline()
        {
            var menu = GetMenu();
            if (menu == null) return;

            var row = rows.Count > 0 && rows[0].IsProspect ? rows[0] : null;
            ScreenReaderManager.SpeakInterrupt(
                row != null ? CharacterTexts.Declining(row.Name) : CharacterTexts.Closing);
            ModLog.Debug("[CNPCInfoState] Declining");

            menu.OnDeclineClicked();
        }

        // --- Info browser ---

        private void OpenInfoBrowser()
        {
            var row = Current;
            if (row == null) return;

            infoLines.Clear();
            infoLines.Add(CharacterTexts.Companion(row.Name, row.IsProspect));

            if (row.Companion != null)
            {
                if (row.Companion.pcTemplate != null &&
                    !string.IsNullOrEmpty(row.Companion.pcTemplate.biography))
                {
                    string bio = UITextExtractor.CleanText(
                        Language.Localize(row.Companion.pcTemplate.biography, false, false, string.Empty));
                    if (!string.IsNullOrEmpty(bio)) infoLines.Add(bio);
                }

                string rogue = FormatRogueChance(row.Companion);
                if (!string.IsNullOrEmpty(rogue)) infoLines.Add(rogue);

                infoLines.AddRange(
                    CharacterAnnouncementHelper.BuildPartyMemberInfoLines(row.Companion, false));
                AddStats(CharacterTexts.AttributesPhrase, row.Entry.attributeList.attributeGrid);
                AddStats(CharacterTexts.SkillsPhrase, row.Entry.skillList.skillGrid);
            }

            if (infoLines.Count <= 1)
                infoLines.Add(CharacterTexts.NoFurtherDetailsAvailable);

            isInfoBrowsing = true;
            infoIndex = 0;
            ScreenReaderManager.SpeakInterrupt(
                CharacterTexts.UpAndDownToRead(infoLines[0], infoLines.Count));
        }

        private void AddStats(string header, UIGrid grid)
        {
            var stats = new List<string>();
            foreach (CHA_StatDisplay stat in grid.GetComponentsInChildren<CHA_StatDisplay>(true))
                stats.Add(UITextExtractor.CleanText(stat.nameLabel.text) + " " +
                          UITextExtractor.CleanText(stat.valueLabel.text));
            if (stats.Count > 0) infoLines.Add(header + string.Join(", ", stats.ToArray()));
        }

        private bool HandleInfoBrowsing()
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.I))
            {
                isInfoBrowsing = false;
                infoLines.Clear();
                infoIndex = -1;
                ScreenReaderManager.SpeakInterrupt(CharacterTexts.ClosedDetails);
                AnnounceCurrent(force: true, interrupt: false);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                StepInfo(-1);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                StepInfo(1);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                SpeakInfoLine();
                return true;
            }

            return true;
        }

        private void StepInfo(int delta)
        {
            if (infoLines.Count == 0) return;
            int next = Mathf.Clamp(infoIndex + delta, 0, infoLines.Count - 1);
            if (next == infoIndex)
            {
                ScreenReaderManager.SpeakInterrupt(delta < 0 ? CharacterTexts.Top : CharacterTexts.End);
                return;
            }

            infoIndex = next;
            SpeakInfoLine();
        }

        private void SpeakInfoLine()
        {
            if (infoIndex < 0 || infoIndex >= infoLines.Count) return;
            ScreenReaderManager.SpeakInterrupt(
                CharacterTexts.InfoLineInfoIndexOfCount(infoLines[infoIndex], infoIndex, infoLines.Count));
        }
    }
}
