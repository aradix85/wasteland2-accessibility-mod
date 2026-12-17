namespace Wasteland2AccessibilityMod.Texts
{
    /// <summary>What is said on the world map.</summary>
    public static class WorldMapTexts
    {
        public static string CategoryNameCountFound(string categoryName, int count) => $"{categoryName}, {count} found";
        public static string NoFound(string categoryName) => $"No {categoryName} found";
        public const string NoLocationSelected = "No location selected";
        public static string Units(int distance) => $"{distance} units";
        public static string WaterFromParty(int waterCost) => $", {waterCost} water from party";
        public const string Lethal = "lethal";
        public const string High = "high";
        public const string Low = "low";

        public static string RadiationCloudLevel(int level, string severity, string distanceStr, string direction) =>
            $"Radiation cloud, level {level} {severity}, {distanceStr}, {direction}";

        public const string UnknownLocation = "Unknown location";
        public const string Settlement = "settlement";
        public const string CombatSite = "combat site";
        public const string Site = "site";
        public const string Oasis = "oasis";
        public const string Cache = "cache";
        public const string Shrine = "shrine";
        public const string Location = "location";
        public const string Settlements = "Settlements";
        public const string Sites = "Sites";
        public const string Caches = "Caches";
        public const string Shrines = "Shrines";
        public const string RadiationClouds = "Radiation Clouds";

        public static string
            WarningPathCrossesLevelRadiation(int highestLevel, string severity, string cloudDirection) =>
            $"Warning: path crosses level {highestLevel} {severity} radiation, {cloudDirection}";

        public static string ClosestNewDistanceUnits(int closestNewDistance) => $"{closestNewDistance} units";

        public static string WithinReach(string name, string distanceStr, string direction) =>
            $"{name}, {distanceStr}, {direction}, within reach";

        public static string EnteringLevelRadiationZone(int radiationLevel, string severity) =>
            $"Entering level {radiationLevel} {severity} radiation zone";

        public const string LeavingRadiationZone = "Leaving radiation zone";
        public static string RadiationAhead(string direction) => $"Radiation ahead, {direction}";

        public static string DistanceUnitsDirection(int distance, string direction) =>
            $", {distance} units, {direction}";

        public static string Discovered(string typeName, string name, string directionInfo) =>
            $"Discovered {typeName}: {name}{directionInfo}";

        public static string RadiationDetectedLevel(int level, string severity, string directionInfo) =>
            $"Radiation detected, level {level} {severity}{directionInfo}";

        public const string RadiationClear = "Radiation clear";
        public const string Distant = "distant";
        public const string Nearby = "nearby";
        public const string Imminent = "imminent";
        public static string RadiationWarning(string proximity) => $"Radiation warning, {proximity}";

        public static string InRadiationZoneLevel(int cloudLevel, string severity) =>
            $"In radiation zone, level {cloudLevel}, {severity}";

        public const string WorldMapHelp =
            "World map. Arrows move the review cursor, Shift Left and Shift Right change the step size. Page " +
            "Up and Page Down cycle visible POIs, Ctrl Page Up and Ctrl Page Down cycle category. Home jumps " +
            "the cursor to the selected POI, Shift Home to the party, End gives distance and direction. The " +
            "right bracket key orders the party to the cursor, Enter interacts with a POI, Backspace stops the " +
            "party. Space says what is at the cursor, backslash repeats the last line, W reads water supply, " +
            "Shift W estimates the water cost to the cursor, R answers the radio, I opens character and " +
            "inventory, Escape opens the pause menu. F1 to F7 select party members.";

        public const string Arizona = "Arizona";
        public const string LosAngeles = "Los Angeles";

        public static string WorldMapArrowsToExplore(string mapName, int stepSize) =>
            $"World map, {mapName}. Arrows to explore, Page Up Down for locations, Shift Left Right for step " +
            $"size, W for water, Shift W for water cost to cursor, step size {stepSize}";

        public static string Blocked(string name) => $"Blocked, {name}";
        public static string Radiation(string severity) => $", {severity} radiation";

        public static string UnitsFromParty(int distance, string direction, string radInfo) =>
            $"{distance} units {direction} from party{radInfo}";

        public const string PartyNotFound = "Party not found";
        public const string CursorAtPartyPosition = "Cursor at party position";
        public static string JumpedToSelection(string proximityAlert) => $"Jumped to selection. {proximityAlert}";
        public const string JumpedToSelectionPhrase = "Jumped to selection";
        public const string SelectedLocation = "Selected location";

        public static string UnitsFromCursor(string name, int distance, string direction) =>
            $"{name}, {distance} units, {direction} from cursor";

        public const string WaterInfoUnavailable = "Water info unavailable";
        public static string WaterOf(int current, int max) => $"Water, {current} of {max}";
        public const string WaterCostUnavailable = "Water cost unavailable";
        public static string EstimatedWaterToCursor(int estimatedCost) => $"Estimated {estimatedCost} water to cursor";

        public static string AvailableRemaining(int current, int remaining) =>
            $", {current} available, {remaining} remaining";

        public static string PartyUnitsFromCursor(int distance, string direction) =>
            $"Party, {distance} units, {direction} from cursor";

        public const string PartyNotAvailable = "Party not available";
        public const string CannotMoveToThisPosition = "Cannot move to this position";
        public static string MovingPartyWater(int waterCost) => $"Moving party, {waterCost} water";
        public const string PartyIsNotMoving = "Party is not moving";
        public const string NoLocationsFound = "No locations found";

        public static string IsUnitsAwayTooFar(string name, int closestDistance) =>
            $"{name} is {closestDistance} units away, too far to interact";

        public const string NoLocationWithinReach = "No location within reach";
        public static string Entering(string poiName) => $"Entering {poiName}";
        public static string MovingToWater(string poiName, int waterCost) => $"Moving to {poiName}, {waterCost} water";
        public static string StepSize(int stepSize) => $"Step size {stepSize}";

        public static string PartyDistUnitsPartyDirFromParty(int partyDist, string partyDir) =>
            $"{partyDist} units {partyDir} from party";

        public static string InLevelRadiation(int radLevel, string severity) =>
            $"In level {radLevel} {severity} radiation";

        public static string NearestUnits(string name, int nearestDist, string dir) =>
            $"Nearest: {name}, {nearestDist} units, {dir}";
    }
}
