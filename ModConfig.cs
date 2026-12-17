using System;
using System.Collections.Generic;
using MelonLoader;

namespace Wasteland2AccessibilityMod
{
    /// <summary>The mod's settings. All of them are in the menu under Shift+S and in the file in UserData.</summary>
    public static class ModConfig
    {
        /// <summary>A setting that is on or off: how it is kept and how the menu says it.</summary>
        private sealed class Switch
        {
            private readonly string key;
            private readonly bool standard;
            private readonly string title;
            private readonly string help;
            private MelonPreferences_Entry<bool> entry;

            public Switch(string key, bool standard, string title, string help)
            {
                this.key = key;
                this.standard = standard;
                this.title = title;
                this.help = help;
            }

            public bool Value => entry == null ? standard : entry.Value;

            public void Create()
            {
                entry = configCategory.CreateEntry(key, standard, title, help);
            }

            public Setting InMenu(string label, string on, string off)
            {
                return new Setting(label, () => Value ? on : off, () =>
                {
                    entry.Value = !entry.Value;
                    configCategory.SaveToFile();
                });
            }
        }

        private static MelonPreferences_Category configCategory;
        private static MelonPreferences_Entry<int> scannerRevealModeEntry;
        private static MelonPreferences_Entry<int> outputModeEntry;

        private static readonly Switch useClockPositions = new Switch("UseClockPositions", false, "Use Clock Positions",
            "If true, uses clock positions (12 o'clock = North). If false, uses cardinal directions (North, South, etc.).");

        private static readonly Switch sayCoordinates = new Switch("SayCoordinates", false, "Coordinates Of Every Tile",
            "If true, the cursor says the coordinates of every tile it comes to. If false, only Backslash does.");

        private static readonly Switch useTileDistances = new Switch("UseTileDistances", true, "Use Tile Distances",
            "If true, reports distances in grid tiles (1 tile = 1.6 meters) when a combat grid is available in the current scene. If false, always reports meters.");

        private static readonly Switch conveyElevation = new Switch("ConveyElevation", true, "Convey Elevation",
            "If true, announces terrain height changes and height relative to the party as the exploration cursor moves (for finding ramps and edges). Combat always announces elevation regardless of this setting.");

        private static readonly Switch announceLineOfSight = new Switch("AnnounceLineOfSight", false,
            "Announce Line Of Sight",
            "If true, the exploration tile cursor also announces whether the tile is within line of sight of the selected character (clear physics LOS within that character's perception range).");

        private static readonly Switch announceReachability = new Switch("AnnounceReachability", false,
            "Announce Reachability",
            "If true, the exploration tile cursor also announces whether the selected ranger could get to the tile, and names the shut door blocking the way, with its coordinates, when there is one. Reaching means being able to walk up to it within the game's own interact range, so a container or corpse you can stand beside counts as reachable even though its own tile is not walkable.");

        private static readonly Switch announcePartyStopped = new Switch("AnnouncePartyStopped", true,
            "Announce Party Stopped",
            "If true, announces when the party finishes an ordered move and comes to rest during exploration or on the world map. When party members move separately (ungrouped), the member that stopped is named.");

        private static readonly Switch cameraFollowsCursor = new Switch("CameraFollowsCursor", true,
            "Camera Follows Cursor",
            "If true, the camera goes along with the tile cursor, which a sighted companion can then follow. If false, it stays where it is.");

        private static readonly Switch scannerCategorySounds = new Switch("ScannerCategorySounds", false,
            "Scanner Category Sounds",
            "If true, plays a short sound cue when a new item appears in the exploration scanner, with a distinct sound per category (characters, containers, objects, exits, examine, loot, and a generic cue for miscellaneous). Party members have no cue.");

        private static readonly Switch wallTones = new Switch("WallTones", false, "Wall Tones",
            "If true, four continuous tones around the exploration cursor get louder and higher the nearer a wall is in that direction.");

        private static readonly Switch cursorBlockedByTerrain = new Switch("CursorBlockedByTerrain", false,
            "Cursor Stops At Walls",
            "If true, the exploration grid cursor cannot move onto wall or terrain tiles that have no walkable ground; it stops at them and says what's blocking. If false, the cursor can step onto any tile to inspect it. Moving several tiles at once always stops at walls regardless.");

        private static readonly Switch debugLogging = new Switch("DebugLogging", false, "Debug Logging",
            "If true, the mod writes its routine per-announcement / per-navigation traces (ModLog.Debug) to the MelonLoader log. Leave false for normal play so the log stays quiet and real warnings/errors are easy to spot. Turn on only when diagnosing an issue.");

        private static readonly Switch[] Switches =
        {
            useClockPositions, sayCoordinates, useTileDistances, conveyElevation,
            announceLineOfSight, announceReachability, announcePartyStopped, cameraFollowsCursor,
            scannerCategorySounds, wallTones, cursorBlockedByTerrain, debugLogging,
        };

        public static bool UseClockPositions => useClockPositions.Value;
        public static bool SayCoordinates => sayCoordinates.Value;
        public static bool UseTileDistances => useTileDistances.Value;
        public static bool ConveyElevation => conveyElevation.Value;
        public static bool AnnounceLineOfSight => announceLineOfSight.Value;
        public static bool AnnounceReachability => announceReachability.Value;
        public static bool AnnouncePartyStopped => announcePartyStopped.Value;
        public static bool CameraFollowsCursor => cameraFollowsCursor.Value;
        public static bool ScannerCategorySounds => scannerCategorySounds.Value;
        public static bool WallTones => wallTones.Value;
        public static bool CursorBlockedByTerrain => cursorBlockedByTerrain.Value;
        public static bool DebugLogging => debugLogging.Value;
        public static OutputMode OutputMode { get; private set; } = OutputMode.Speech;

        /// <summary>One line of the settings menu: what it is called, how it stands, and how to go to its next value.</summary>
        public sealed class Setting
        {
            private readonly Func<string> valueText;
            private readonly Action advance;

            public string Label { get; }

            public Setting(string label, Func<string> valueText, Action advance)
            {
                Label = label;
                this.valueText = valueText;
                this.advance = advance;
            }

            /// <summary>The current value as spoken text, e.g. "clock positions" / "tiles" / "reveal all".</summary>
            public string ValueText => valueText();

            /// <summary>Navigation read-out, e.g. "Distance units, tiles".</summary>
            public string Describe() => $"{Label}, {ValueText}";

            /// <summary>Advance to the next value and persist it. Does not speak — the caller announces.</summary>
            public void Toggle() => advance();
        }

        /// <summary>The settings in the order of the menu.</summary>
        public static List<Setting> Settings { get; private set; } = new List<Setting>();

        public static void Initialize()
        {
            configCategory = MelonPreferences.CreateCategory("Wasteland2Accessibility");
            configCategory.SetFilePath("UserData/Wasteland2Accessibility.cfg");
            foreach (Switch each in Switches) each.Create();
            scannerRevealModeEntry = configCategory.CreateEntry(
                "ScannerRevealMode",
                0,
                "Scanner Reveal Mode",
                "Controls how much fog-hidden content the exploration scanner and tile cursor surface. 0 = Off (normal fog of war: only what the party could see). 1 = Reveal all (shows every inanimate interactable — containers, doors, examines, exits, loot — fogged or not, with real names). 2 = Unrevealed names (same reveal, but undiscovered items are announced as \"Unrevealed\" so you can navigate toward them without spoiling their identity). Characters and enemies always follow normal fog of war."
            );
            outputModeEntry = configCategory.CreateEntry(
                "OutputMode",
                0,
                "Output Mode",
                "How the mod sends its output through Tolk to your screen reader. 0 = Speech (default). 1 = Speech and Braille (also writes to a connected Braille display). 2 = Braille only (writes to the Braille display, no speech). Braille modes require a screen reader (NVDA/JAWS) with a Braille display attached."
            );

            FOWHelper.RevealMode = ClampRevealMode(scannerRevealModeEntry.Value);
            OutputMode = ClampOutputMode(outputModeEntry.Value);

            Settings = new List<Setting>
            {
                useClockPositions.InMenu("Direction format", "clock positions", "cardinal directions"),
                sayCoordinates.InMenu("Coordinates of every tile", "on", "off"),
                useTileDistances.InMenu("Distance units", "tiles", "meters"),
                conveyElevation.InMenu("Elevation announcements", "on", "off"),
                announceLineOfSight.InMenu("Line of sight announcements", "on", "off"),
                announceReachability.InMenu("Reachability announcements", "on", "off"),
                announcePartyStopped.InMenu("Party stopped notification", "on", "off"),
                cameraFollowsCursor.InMenu("Camera follows the cursor", "on", "off"),
                scannerCategorySounds.InMenu("Scanner category sounds", "on", "off"),
                wallTones.InMenu("Wall tones", "on", "off"),
                cursorBlockedByTerrain.InMenu("Cursor stops at walls", "on", "off"),
                new Setting("Scanner reveal mode", () => FOWHelper.RevealModeText(FOWHelper.RevealMode),
                    CycleRevealMode),
                new Setting("Output mode", () => OutputModeText(OutputMode), CycleOutputMode),
                debugLogging.InMenu("Debug logging", "on", "off"),
            };

            foreach (Setting setting in Settings) MelonLogger.Msg("Setting: " + setting.Describe());
        }

        private static ScannerRevealMode ClampRevealMode(int raw)
        {
            if (raw < 0 || raw > (int)ScannerRevealMode.RevealUnnamed) return ScannerRevealMode.Normal;
            return (ScannerRevealMode)raw;
        }

        private static OutputMode ClampOutputMode(int raw)
        {
            if (raw < 0 || raw > (int)OutputMode.BrailleOnly) return OutputMode.Speech;
            return (OutputMode)raw;
        }

        /// <summary>Spoken value for the settings menu, e.g. "speech" / "speech and braille".</summary>
        public static string OutputModeText(OutputMode mode)
        {
            switch (mode)
            {
                case OutputMode.SpeechAndBraille: return "speech and braille";
                case OutputMode.BrailleOnly: return "braille only";
                default: return "speech";
            }
        }

        /// <summary>
        /// Cycles the scanner reveal mode Off → Reveal all → Unrevealed names → Off,
        /// updating the live FOWHelper state and persisting. Does not speak — the
        /// settings menu announces via Setting.Describe.
        /// </summary>
        private static void CycleRevealMode()
        {
            int next = ((int)FOWHelper.RevealMode + 1) % 3;
            FOWHelper.RevealMode = (ScannerRevealMode)next;
            scannerRevealModeEntry.Value = next;
            configCategory.SaveToFile();
        }

        /// <summary>
        /// Cycles the output mode Speech → Speech and Braille → Braille only → Speech,
        /// updating the live value ScreenReaderManager reads and persisting. Does not
        /// speak — the settings menu announces via Setting.Describe. (In Braille-only
        /// mode that announcement lands on the Braille display, which is what the user
        /// selecting it is reading.)
        /// </summary>
        private static void CycleOutputMode()
        {
            int next = ((int)OutputMode + 1) % 3;
            OutputMode = (OutputMode)next;
            outputModeEntry.Value = next;
            configCategory.SaveToFile();
        }
    }
}
