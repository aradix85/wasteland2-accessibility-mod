using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.States;

[assembly: MelonInfo(typeof(Wasteland2AccessibilityMod.AccessibilityMod), Wasteland2AccessibilityMod.AccessibilityMod.Name, Wasteland2AccessibilityMod.BuildInfo.Version, "Berenion, aradix85", "https://github.com/aradix85/wasteland2-accessibility-mod")]
[assembly: MelonGame("inXile Entertainment", "Wasteland 2 Director's Cut")]
[assembly: HarmonyDontPatchAll]

namespace Wasteland2AccessibilityMod
{
    /// <summary>Starts the mod, and gives every part of it its turn each frame.</summary>
    public class AccessibilityMod : MelonMod
    {
        public const string Name = "Wasteland 2 Accessibility Mod for the Fan-Made Patch";

        private const string PatchVersion = "0.9.4.135";
        private const float SecondsBeforeSaying = 8f;
        private const float SecondsBetweenSaying = 10f;

        // Why the mod cannot do all it should; null when it can.
        private string trouble;
        private bool running;
        private float lastSaid;

        public override void OnInitializeMelon()
        {
            MelonLogger.Msg($"{Name}, version {BuildInfo.Version}. Shift+/ reads the keys of any screen.");
            ScreenReaderManager.Initialize();

            // Without the patch much of what the mod asks of the game does not exist. A silent game would
            // leave a blind player to guess, so this much works in any game.
            if (typeof(PC).Assembly.GetType("ModdingOptionsPanel") == null)
            {
                trouble = "The accessibility mod needs the Fan-Made Patch, which is not installed. " +
                    "Get version " + PatchVersion + " or later from Nexus Mods, Wasteland 2, mod 93, and start the game again.";
                MelonLogger.Error(trouble);
                return;
            }

            int failed = ApplyHooks();
            if (failed > 0)
            {
                trouble = failed + " parts of the accessibility mod do not fit this version of the Fan-Made Patch. " +
                    "It was made for version " + PatchVersion + ".";
                MelonLogger.Error(trouble);
            }
            Start();
            running = true;
        }

        /// <summary>One hook that does not fit must not take the others with it. Returns how many did not.</summary>
        private int ApplyHooks()
        {
            int failed = 0;
            foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(AccessibilityMod).Assembly))
            {
                try
                {
                    HarmonyInstance.CreateClassProcessor(type).Patch();
                }
                catch (Exception failure)
                {
                    failed++;
                    MelonLogger.Error("Hook " + type.Name + " does not fit: " + failure);
                }
            }
            return failed;
        }

        // On its own, so that a game without the patch never has to make sense of it.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Start()
        {
            // Initialize audio-aware announcement manager
            AudioAwareAnnouncementManager.Instance.Initialize();

            // Initialize configuration
            ModConfig.Initialize();

            // Initialize camera lock system
            CameraLock.Initialize();

            // Register accessibility states with input router (order doesn't matter - sorted by priority)
            InputRouter.Register(new ExplorationState());  // Priority 10 - exploration cycling

            InputRouter.Register(new HelpState());         // Priority 96 - the keys of a screen, line by line (Shift+/)
            InputRouter.Register(new HistoryState());      // Priority 95 - the last lines read back (Shift+backslash)
            InputRouter.Register(new SettingsMenuState()); // Priority 90 - modal mod-settings menu (Shift+S)
            InputRouter.Register(new KeywordEntryState()); // Priority 72 - conversation custom-keyword/password text box
            InputRouter.Register(new DialogState());       // Priority 70 - modal dialogs (highest menu priority)
            InputRouter.Register(new GameOverState());     // Priority 62 - game-over screen (party wiped) options
            InputRouter.Register(new EpilogueState());     // Priority 61 - the end of the story, page by page
            InputRouter.Register(new CreditsState());      // Priority 61 - the credits, line by line
            InputRouter.Register(new MainMenuState());     // Priority 60 - main menu navigation
            InputRouter.Register(new ComputerGameState()); // Priority 59 - Snake Easter-egg computer sonification
            InputRouter.Register(new KeypadState());       // Priority 58 - safe/passcode keypad popup
            InputRouter.Register(new CNPCInfoState());     // Priority 57 - companion join / dismiss roster screen
            InputRouter.Register(new ItemResultState());   // Priority 56 - field-strip result popup (overlays inventory)
            InputRouter.Register(new HotkeySetterState()); // Priority 56 - what goes under a number key (Shift+1 to 9)
            InputRouter.Register(new GenericMenuState());  // Priority 55 - generic popup menus (Options, Load/Save, etc.)
            InputRouter.Register(new ItemDropoffState());   // Priority 54 - conversation give-item screen (ItemDropoffMenu)
            InputRouter.Register(new ConversationState()); // Priority 50 - dialogue navigation
            InputRouter.Register(new InventoryState());    // Priority 50 - inventory navigation
            InputRouter.Register(new ShopState());         // Priority 50 - vendor/shop navigation
            InputRouter.Register(new CharacterState());    // Priority 50 - character creation navigation
            InputRouter.Register(new CharacterInfoState()); // Priority 50 - in-game character info (Attributes/Skills/Traits/Dossier)

            InputRouter.Register(new CombatState());  // Priority 45 - combat initiative tracker and accessibility

            InputRouter.Register(new MapCursorState());    // Priority 30 - virtual map cursor (M to toggle)
            InputRouter.Register(new WorldMapState());     // Priority 20 - world map review cursor and navigation

        }

        public override void OnLateInitializeMelon()
        {
            if (running) ResetCamera();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ResetCamera()
        {
            CameraLock.ResetToNorth();
        }

        public override void OnUpdate()
        {
            if (running) Tick();
            if (trouble != null) SayTrouble();
        }

        /// <summary>Once the game stands there, and without the mod again at a key, for it is all there is to hear.</summary>
        private void SayTrouble()
        {
            float now = Time.realtimeSinceStartup;
            bool first = lastSaid == 0f && now > SecondsBeforeSaying;
            bool again = !running && lastSaid > 0f && now - lastSaid > SecondsBetweenSaying && Input.anyKeyDown;
            if (!first && !again) return;
            lastSaid = now;
            ScreenReaderManager.SpeakDirect(trouble);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Tick()
        {
            // Process accessibility input FIRST (before game's Update methods run)
            InputRouter.ProcessInput();

            // Maintain auto-pause for inventory/loot/vendor screens (after input
            // so a manual Space toggle this frame wins over the auto-pause check)
            TacticalPauseManager.Tick();

            // Update the audio-aware announcement manager every frame
            AudioAwareAnnouncementManager.Instance.Update();

            // Track whether FOW has had an unpaused frame to converge since last LoadMap
            FOWHelper.Tick();

            // Announce when the party finishes an ordered move (exploration / world map)
            PartyStopMonitor.Tick();

            PlaceMonitor.Tick();

            // Play a per-category cue when a new item enters the exploration scanner
            ScannerCueMonitor.Tick();
        }

        public override void OnDeinitializeMelon()
        {
            ScreenReaderManager.Shutdown();
        }
    }
}
