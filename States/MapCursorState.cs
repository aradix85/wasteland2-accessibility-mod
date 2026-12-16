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
    /// Grid-based map cursor for exploring the game world. Always active during
    /// exploration when a grid is available. Arrow keys move one grid cell at a
    /// time in cardinal directions (N/E/S/W), announcing tile coordinates and
    /// whatever objects are on the tile.
    /// Priority 30 - below menu states but above exploration cycling.
    /// </summary>
    public class MapCursorState : GridCursorState
    {
        public override string Name => "MapCursor";
        public override int Priority => 30;

        public override string GetHelpText()
        {
            return "Exploration. Two cursors run at once. " +
                   "Grid cursor: arrows move one step, Shift Left and Shift Right change the step size, " +
                   "Ctrl plus an arrow moves until blocked, Tab opens the actions menu, Enter opens the tile context menu, " +
                   "the right bracket key orders the ranger to walk to the cursor, backslash scans the tile, X examines, " +
                   "L lists everything within the scan radius of the cursor, comma and period shrink and grow that radius, " +
                   "N names this location so you can find it again, and repeating N on a labelled tile edits it, " +
                   "P toggles reach checks that say whether you can get to the tile and name the closed door in the way and its coordinates, " +
                   "Home jumps to the selected interactable, Shift Home jumps to the party leader, F toggles camera follow. " +
                   "Scanner: Page Up and Page Down cycle nearby interactables, Ctrl Page Up and Ctrl Page Down cycle category, " +
                   "the Labels category cycles the places you have named, " +
                   "Enter interacts. Always on: F1 to F7 select party members, F10 toggles camera lock, " +
                   "Space toggles tactical pause, I opens character and inventory, R answers the radio, " +
                   "G toggles group mode, Escape opens the pause menu.";
        }

        private const int MinScanRadius = 2;
        private const int MaxScanRadius = 40;

        // The distinct names one scan reads before it only counts the rest.
        private const int MaxScanNames = 20;

        private static FieldInfo fullMapField;
        private Dictionary<Vector3, CombatAStarNode> fullMap;
        private bool loggedNoParty;

        // Radius in tiles of the scan around the cursor (L), changed with comma and period.
        private int scanRadius = 10;

        private readonly ChoiceMenu choices = new ChoiceMenu();
        private readonly ActionMenu actions = new ActionMenu("Actions closed", repeatsChoice: false);
        private readonly PartyInfoPanel partyInfo = new PartyInfoPanel(inCombat: false);
        private readonly TileContents contents;
        private readonly TileInteraction interaction;
        private readonly ExplorationAim aim;

        public MapCursorState()
        {
            contents = new TileContents(this);
            interaction = new TileInteraction(contents, choices, partyInfo);
            aim = new ExplorationAim(this, contents, choices);
        }

        public override bool IsActive
        {
            get
            {
                // Only active during gameplay, not in menus
                if (!MonoBehaviourSingleton<GUIManager>.HasInstance()) return false;
                if (MonoBehaviourSingleton<GUIManager>.GetInstance().IsAnyMenuActive()) return false;

                // Not on the world map (WorldMapState handles its own cursor)
                if (MonoBehaviourSingleton<Game>.HasInstance() &&
                    MonoBehaviourSingleton<Game>.GetInstance().state == GameState.WorldMap)
                    return false;

                // Not during conversations
                if (Drama.isConversationOn) return false;

                // Not in combat (combat has its own systems)
                if (MonoBehaviourSingleton<CombatManager>.HasInstance() &&
                    MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
                {
                    return false;
                }

                // Must have a grid available
                return TryEnsureGrid();
            }
        }

        public override bool HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TacticalPauseManager.TogglePause();
                return true;
            }

            if (!cursorInitialized) InitializeToPartyPosition();
            if (!cursorInitialized) return false;

            if (partyInfo.IsOpen)
            {
                SuppressAllInput();
                partyInfo.HandleInput();
                return true;
            }

            if (actions.IsOpen)
            {
                SuppressAllInput();
                if (actions.HandleKeys()) return true;
                if (EnterPressed) actions.ExecuteCurrent();
                else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab)) actions.Close();
                return true;
            }

            if (choices.IsOpen)
            {
                SuppressInput();
                choices.HandleInput();
                return true;
            }

            // The cursor's keys must not also do what the game has them for: X swaps weapons there,
            // Tab selects the next creature.
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;

            if (HandleArrowKeys() || HandleJumpKeys() || HandleTileKeys() || HandleToggleKeys()) return true;

            SuppressHeldArrows();
            return false;
        }

        private bool HandleJumpKeys()
        {
            bool home = Input.GetKeyDown(KeyCode.Home);
            if (!home && !Input.GetKeyDown(KeyCode.End)) return false;

            if (ShiftHeld && home) JumpToParty();
            else if (ShiftHeld) AnnounceDistanceToParty();
            else if (home) JumpToSelectedInteractable();
            else AnnounceDistanceToSelected();
            return true;
        }

        private bool HandleTileKeys()
        {
            if (Input.GetKeyDown(KeyCode.Tab)) OpenActionsMenu();
            else if (Input.GetKeyDown(KeyCode.Backslash)) AnnounceCurrentTile(detailed: true);
            else if (Input.GetKeyDown(KeyCode.X)) interaction.ExamineFirst();
            else if (Input.GetKeyDown(KeyCode.Escape)) return CancelAim();
            else if (EnterPressed) ActOnTile();
            else if (Input.GetKeyDown(KeyCode.RightBracket)) MovePartyToCursor();
            else if (Input.GetKeyDown(KeyCode.L)) AnnounceNearbyScan();
            else if (Input.GetKeyDown(KeyCode.N)) LabelCurrentTile();
            else return false;
            return true;
        }

        private bool HandleToggleKeys()
        {
            if (Input.GetKeyDown(KeyCode.K)) ModConfig.ToggleObjectNamesFirst();
            else if (Input.GetKeyDown(KeyCode.H)) ModConfig.ToggleConveyElevation();
            else if (Input.GetKeyDown(KeyCode.Y)) ModConfig.ToggleLineOfSight();
            else if (Input.GetKeyDown(KeyCode.P)) ModConfig.ToggleReachability();
            else if (Input.GetKeyDown(KeyCode.F)) ToggleCameraFollow();
            else if (Input.GetKeyDown(KeyCode.B)) ToggleWallTones();
            else if (Input.GetKeyDown(KeyCode.Comma)) AdjustScanRadius(-1);
            else if (Input.GetKeyDown(KeyCode.Period)) AdjustScanRadius(1);
            else return false;
            return true;
        }

        private void ToggleWallTones()
        {
            WallSonification.Toggle();
            UpdateWallTones();
        }

        /// <summary>False when nothing was being aimed or used, so that Escape goes on to the pause menu.</summary>
        private bool CancelAim()
        {
            if (ExplorationAim.IsAiming)
            {
                aim.Cancel();
                return true;
            }
            if (UseASIManager.GetActiveASIName() != "useItem") return false;

            UseASIManager.SetActiveASIName(null);
            ScreenReaderManager.SpeakInterrupt("Item use cancelled");
            return true;
        }

        private void ActOnTile()
        {
            string active = UseASIManager.GetActiveASIName();
            if (ExplorationAim.IsAiming) aim.Attack();
            else if (active == "useItem" && UseASIManager.GetActiveASIItem() is ItemInstance_Usable) interaction.UseItem();
            else if (!string.IsNullOrEmpty(active) && UseASIManager.IsSkillASI(active)) interaction.UseSkill(active);
            else interaction.Open();
        }

        public override void OnActivated()
        {
            if (!cursorInitialized) InitializeToPartyPosition();
            base.OnActivated();
        }

        public override void OnDeactivated()
        {
            actions.Reset();
            partyInfo.Close();
            aim.ForgetConfirmations();
            if (WallSonification.Enabled) WallSonification.Disable();
            base.OnDeactivated();
        }

        // --- Grid Access ---

        private bool TryEnsureGrid()
        {
            // Always re-fetch fullMap from the singleton — CombatAStar.SceneStart()
            // creates a new dictionary each scene load, so cached references go stale.
            var freshMap = GetFullMap();
            if (freshMap == null || freshMap.Count == 0)
                return false;

            if (freshMap != fullMap)
            {
                // Map changed (new scene) — reset cursor
                fullMap = freshMap;
                cursorInitialized = false;

                // Log grid stats
                float minX = float.MaxValue, maxX = float.MinValue;
                float minZ = float.MaxValue, maxZ = float.MinValue;
                foreach (var kvp in fullMap)
                {
                    if (kvp.Key.x < minX) minX = kvp.Key.x;
                    if (kvp.Key.x > maxX) maxX = kvp.Key.x;
                    if (kvp.Key.z < minZ) minZ = kvp.Key.z;
                    if (kvp.Key.z > maxZ) maxZ = kvp.Key.z;
                }
                ModLog.Debug($"[MapCursorState] Grid loaded: {fullMap.Count} nodes, " +
                    $"X range [{minX}-{maxX}], Z range [{minZ}-{maxZ}]");
            }

            return true;
        }

        private Dictionary<Vector3, CombatAStarNode> GetFullMap()
        {
            if (!MonoBehaviourSingleton<CombatAStar>.HasInstance())
                return null;

            var combatAStar = MonoBehaviourSingleton<CombatAStar>.GetInstance();
            if (combatAStar == null) return null;

            if (fullMapField == null)
            {
                fullMapField = typeof(CombatAStar).GetField("fullMap",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (fullMapField == null)
                {
                    MelonLogger.Error("[MapCursorState] Could not find fullMap field via reflection");
                    return null;
                }
            }

            return fullMapField.GetValue(combatAStar) as Dictionary<Vector3, CombatAStarNode>;
        }

        // --- Initialization ---

        private void InitializeToPartyPosition()
        {
            if (!TryEnsureGrid()) return;

            PC pc = Rangers.Selected();
            if (pc == null)
            {
                if (!loggedNoParty)
                {
                    ModLog.Debug("[MapCursorState] No party leader found");
                    loggedNoParty = true;
                }
                return;
            }
            loggedNoParty = false;

            Vector3 worldPos = pc.transform.position;
            CombatAStarNode node = FindNodeAtPosition(worldPos);
            if (node != null)
            {
                CursorGridId = node.id;
                CursorPosition = node.position;
            }
            else
            {
                // No node found — compute grid ID from world position directly
                int gridX = Mathf.RoundToInt(worldPos.x / TileCoordinateSystem.SquareSize);
                int gridZ = Mathf.RoundToInt(worldPos.z / TileCoordinateSystem.SquareSize);
                CursorGridId = new Vector3(gridX, 0, gridZ);
                CursorPosition = new Vector3(gridX * TileCoordinateSystem.SquareSize, worldPos.y, gridZ * TileCoordinateSystem.SquareSize);
            }
            cursorInitialized = true;
            ModLog.Debug($"[MapCursorState] Party at world ({worldPos.x:F1}, {worldPos.y:F1}, {worldPos.z:F1}) -> grid {CursorGridId}");
        }

        private CombatAStarNode FindNodeAtPosition(Vector3 worldPos)
        {
            if (fullMap == null) return null;

            // Try direct ID lookup first (works when grid origin aligns with world origin)
            int floor = TileCoordinateSystem.GetFloorLevel(worldPos);
            int gridX = Mathf.RoundToInt(worldPos.x / TileCoordinateSystem.SquareSize);
            int gridZ = Mathf.RoundToInt(worldPos.z / TileCoordinateSystem.SquareSize);

            // Try multiple floor levels since GetFloorLevel raycast may fail
            for (int f = 0; f <= 5; f++)
            {
                Vector3 nodeId = new Vector3(gridX, f, gridZ);
                CombatAStarNode node;
                if (fullMap.TryGetValue(nodeId, out node))
                    return node;
            }

            // Fallback: find nearest node by XZ distance (ignore Y to avoid
            // floor height differences skewing the result)
            float bestDist = float.MaxValue;
            CombatAStarNode bestNode = null;
            foreach (var kvp in fullMap)
            {
                float dx = worldPos.x - kvp.Value.position.x;
                float dz = worldPos.z - kvp.Value.position.z;
                float dist = dx * dx + dz * dz; // squared XZ distance
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestNode = kvp.Value;
                }
            }

            if (bestNode != null)
            {
                ModLog.Debug($"[MapCursorState] ID lookup failed for ({gridX},{floor},{gridZ}), " +
                    $"nearest node by XZ: {bestNode.id} at world ({bestNode.position.x:F1}, {bestNode.position.y:F1}, {bestNode.position.z:F1}), " +
                    $"dist={Mathf.Sqrt(bestDist):F1}");
            }

            return bestNode;
        }

        // --- Movement ---

        protected override void MoveCursor(int directionIndex, int tilesToMove)
        {
            previousCursorY = CursorPosition.y;

            // Shared stepping (see GridCursorStepper). Exploration keeps the raw single-step
            // grid id (no snap) and describes blocked tiles via IdentifyObstruction, falling
            // back to "edge of map" when nothing specific is found.
            var result = GridCursorStepper.Step(
                CursorGridId, CursorPosition, directionIndex, tilesToMove,
                GetNodeAtGridId,
                (gridId, worldPos) =>
                {
                    string reason = IdentifyObstruction(worldPos);
                    return string.IsNullOrEmpty(reason) ? "edge of map" : reason;
                },
                snapSingleStepToNode: false,
                blockAtObstacles: ModConfig.CursorBlockedByTerrain,
                // Even in "cursor stops at walls" mode, still let a single step land on a
                // tile that holds an interactable (container, door, etc.) — those occupy
                // obstacle tiles with no walkable node and would otherwise be unreachable.
                // Destructibles get the same exception: a prop like a propane tank may not
                // clear the interactable gate above (HasInteractionSurface), and free aim
                // can only be pointed at a tile the cursor is allowed to stop on.
                allowBlockedStep: (gridId, worldPos) =>
                    contents.HasInteractableAt(worldPos)
                    || FreeAimHelper.FindDestructiblesAt(worldPos, TileMatchRadius).Count > 0);

            if (!result.Moved)
            {
                ScreenReaderManager.SpeakInterrupt(result.BlockReason ?? "Blocked");
                return;
            }

            CursorGridId = result.GridId;
            CursorPosition = result.Position;
            if (cameraFollowsCursor) SnapCameraToCursor();

            string prefix = result.SingleStep
                ? null
                : GridCursorStepper.BuildMovePrefix(result.ActualSteps, result.BlockReason);
            AnnounceCurrentTile(detailed: false, prefix: prefix, reportHeightChange: true);
        }

        /// <summary>
        /// Looks up a node in fullMap at the given grid ID, checking all floor levels.
        /// </summary>
        private CombatAStarNode GetNodeAtGridId(Vector3 gridId)
        {
            return FindNode(fullMap, gridId);
        }

        internal CombatAStarNode CurrentNode => GetNodeAtGridId(CursorGridId);

        // --- Wall sonification (echolocation) ---

        /// <summary>
        /// Probes the four cardinal directions from the cursor tile by walking the
        /// navigation grid's neighbour links, and feeds the per-direction wall
        /// distances (in open tiles) to WallSonification. No-op when the feature is off.
        /// </summary>
        private void UpdateWallTones()
        {
            if (!WallSonification.Enabled) return;

            CombatAStarNode start = GetNodeAtGridId(CursorGridId);

            // Index order N, E, S, W to match CardinalDirections.Vectors and the
            // pan/register tables in WallSonification.
            float[] openTiles = new float[4];
            for (int i = 0; i < 4; i++)
                openTiles[i] = ProbeOpenTiles(start, CardinalDirections.Vectors[i], WallSonification.MaxTiles);

            WallSonification.UpdateFromTileDistances(openTiles);
        }

        /// <summary>
        /// Counts how many walkable tiles lie ahead in <paramref name="direction"/>
        /// before a wall, by following grid neighbour links. A missing neighbour
        /// means a wall (or map edge) blocks that direction — even if a node exists
        /// on the far side of the wall, the two tiles are not linked. Returns the
        /// number of open tiles (0 = wall adjacent), capped at <paramref name="maxTiles"/>.
        /// </summary>
        private float ProbeOpenTiles(CombatAStarNode start, Vector3 direction, int maxTiles)
        {
            if (start == null) return maxTiles;

            CombatAStarNode node = start;
            int steps = 0;
            while (steps < maxTiles)
            {
                CombatAStarNode next = GridNeighbours.InDirection(node, direction);
                if (next == null) break; // wall or map edge
                node = next;
                steps++;
            }
            return steps;
        }

        // --- Location labels ---

        // World position the open label prompt refers to. Captured when the prompt opens
        // because the modal deactivates this state (GUIManager.IsAnyMenuActive), and the
        // cursor may have been moved by the time the OK delegate fires.
        private Vector3 pendingLabelPosition;

        /// <summary>
        /// Opens the game's text-input modal to name the cursor's tile, pre-filled with any
        /// existing label so the same key edits rather than only creates. KeywordEntryState
        /// (priority 72) takes over the typing accessibly as soon as the modal appears.
        /// </summary>
        private void LabelCurrentTile()
        {
            if (!MonoBehaviourSingleton<GUIManager>.HasInstance()) return;

            pendingLabelPosition = CursorPosition;

            string existing = LocationLabels.Get(CursorPosition);
            string title = string.IsNullOrEmpty(existing) ? "Label this location" : "Edit location label";

            MonoBehaviourSingleton<GUIManager>.GetInstance().DisplayInputMenuOK(
                title, string.Empty, OnLabelEntered, existing ?? string.Empty);
        }

        /// <summary>
        /// OK delegate for the label prompt. Escape also submits (with an emptied box), so
        /// cancel is distinguished from a deliberately cleared label via
        /// KeywordEntryState.LastSubmitWasCancel — otherwise backing out would delete.
        /// </summary>
        private void OnLabelEntered(ModalMessageMenu menu)
        {
            ModalInputMenu inputMenu = menu as ModalInputMenu;
            if (inputMenu == null || inputMenu.input == null) return;

            if (KeywordEntryState.LastSubmitWasCancel)
            {
                // KeywordEntryState already said "Cancelled".
                return;
            }

            string stored = LocationLabels.Set(pendingLabelPosition, inputMenu.input.value);
            ScreenReaderManager.SpeakInterrupt(
                stored != null ? "Labelled " + stored : "Label removed");
            ModLog.Debug($"[MapCursorState] Label at {TileCoordinateSystem.GetGridId(pendingLabelPosition)}: "
                + (stored ?? "(removed)"));
        }

        // --- Announcements ---

        private void AnnounceCurrentTile(bool detailed, string prefix = null, bool reportHeightChange = false)
        {
            // Update wall echolocation tones from the new cursor position (no-op if off).
            UpdateWallTones();

            CombatAStarNode node = GetNodeAtGridId(CursorGridId);

            List<string> parts = new List<string>();

            if (!string.IsNullOrEmpty(prefix))
            {
                parts.Add(prefix);
            }

            // The player's own label for this tile, if any. Announced ahead of coordinates
            // and contents either way round: it is the most identifying thing about the
            // tile, and it is the reason they came back here.
            string tileLabel = LocationLabels.Get(CursorPosition);
            if (!string.IsNullOrEmpty(tileLabel))
            {
                parts.Add("labelled " + tileLabel);
            }

            // Grid coordinates
            string coords = FormatGridCoords(CursorGridId);

            // Objects on this tile
            var interactables = contents.FindInteractables();
            var mobs = contents.FindMobs();
            var objectParts = new List<string>();

            // Check if we're in free aim mode for hit chance announcements
            bool inFreeAim = ExplorationAim.IsAiming;
            PC aimingPC = inFreeAim ? Rangers.Selected() : null;

            foreach (var mob in mobs)
            {
                string mobName = ObjectNames.OfMob(mob);
                if (!string.IsNullOrEmpty(mobName))
                {
                    // Add hit/crit chance when in free aim mode and mob is a valid target
                    if (inFreeAim && aimingPC != null && !(mob is PC) && mob.mobState != Mob.MobState.DEAD)
                    {
                        try
                        {
                            mobName += ", " + AttackEstimate.For(aimingPC, mob).Chances;
                        }
                        catch (Exception ex) { MelonLogger.Warning($"[MapCursorState] hit/crit chance for '{mobName}' failed: {ex.Message}"); }
                    }
                    objectParts.Add(mobName);
                }
            }

            foreach (var interactable in interactables)
            {
                string name = ObjectNames.OfObject(interactable);
                if (!string.IsNullOrEmpty(name))
                {
                    objectParts.Add(name);
                }
            }

            // Identify obstruction if no grid node exists
            string obstruction = null;
            if (node == null)
            {
                obstruction = IdentifyObstruction(CursorPosition);
            }

            // Add coords, objects, and terrain in configured order
            if (ModConfig.ObjectNamesFirst)
            {
                // In object-names-first mode, terrain/obstruction also goes before coords
                if (!string.IsNullOrEmpty(obstruction))
                    parts.Add(obstruction);
                if (objectParts.Count > 0)
                    parts.AddRange(objectParts);
                parts.Add(coords);
            }
            else
            {
                parts.Add(coords);
                parts.AddRange(objectParts);
                if (!string.IsNullOrEmpty(obstruction))
                    parts.Add(obstruction);
            }

            // While aiming an area weapon, read back what the blast centred here would
            // catch. Sighted players get this from the projected sphere highlighting its
            // targets; without it there is no way to know a grenade is about to land on your
            // own squad until the damage numbers arrive.
            if (inFreeAim && aimingPC != null && AoeAimHelper.IsAoeWeapon(aimingPC))
            {
                if (!AoeAimHelper.IsInThrowRange(aimingPC, CursorPosition))
                    parts.Add("out of throwing range");
                else
                    parts.Add(AoeAimHelper.SummarizeBlast(aimingPC, CursorPosition)
                        .Describe(ObjectNames.OfMob(aimingPC)));
            }
            // While free-aiming a normal weapon, flag a tile that holds nothing shootable, so
            // the user hears it before committing rather than after. Only when the tile has
            // no real target, to avoid stepping on a genuine destructible or mob.
            else if (inFreeAim && mobs.Count == 0)
            {
                List<string> destructibleNames;
                if (contents.FindDestructibles(out destructibleNames).Count == 0 &&
                    FreeAimHelper.HasIndestructibleCoverAt(CursorPosition, FreeAimHelper.TileOverlapRadius))
                    parts.Add("indestructible cover");
            }

            // Line of sight from the selected character to this tile (opt-in, toggled with V).
            if (ModConfig.AnnounceLineOfSight)
            {
                string los = GetLineOfSightDescription();
                if (!string.IsNullOrEmpty(los))
                    parts.Add(los);
            }

            // Whether the selected ranger could actually walk here, and what is shut in
            // the way when they can't (opt-in, toggled with P).
            if (ModConfig.AnnounceReachability)
            {
                string reach = Reachability.Describe(Rangers.Selected(), CursorPosition);
                if (!string.IsNullOrEmpty(reach))
                    parts.Add(reach);
            }

            if (node != null)
            {
                // Linked node info (doors/ladders)
                if (node.linkedNeighbor != null)
                {
                    string linkType = node.linkedNodeType == CombatAStarNode.LinkedNodeType.Door
                        ? "Door" : "Ladder";
                    parts.Add(linkType);
                }

                if (detailed)
                {
                    // Cover info
                    parts.Add(GetCoverDirections(node) ?? (node.cover == null ? "No cover info" : "No cover"));
                }
            }

            if (detailed)
            {
                // Distance from party in tiles
                PC pc = Rangers.Selected();
                if (pc != null)
                {
                    CombatAStarNode partyNode = FindNodeAtPosition(pc.transform.position);
                    if (partyNode != null)
                    {
                        int tileDistX = Mathf.Abs((int)CursorGridId.x - (int)partyNode.id.x);
                        int tileDistZ = Mathf.Abs((int)CursorGridId.z - (int)partyNode.id.z);
                        int tileDist = Mathf.Max(tileDistX, tileDistZ);
                        string direction = DirectionHelper.GetDirectionDescription(pc.transform.position, CursorPosition);
                        parts.Add(tileDist + (tileDist == 1 ? " tile " : " tiles ") + direction + " from party");
                    }
                }
            }

            // Elevation (opt-in). Helps locate ramps and edges: "up/down N meters" tracks
            // the change as the cursor sweeps, and the party-relative line gives absolute
            // height. No combat bonus applies during exploration, so this is raw meters.
            if (ModConfig.ConveyElevation)
            {
                if (reportHeightChange)
                {
                    string heightChange = ElevationHelper.DescribeChange(previousCursorY, CursorPosition.y);
                    if (heightChange != null)
                        parts.Add(heightChange);
                }

                PC partyLeader = Rangers.Selected();
                if (partyLeader != null)
                {
                    string relative = ElevationHelper.DescribeRelativeRaw(
                        CursorPosition.y, partyLeader.transform.position.y, "party");
                    if (relative != null)
                        parts.Add(relative);
                }
            }

            string announcement = string.Join(", ", parts.ToArray());
            ScreenReaderManager.SpeakInterrupt(announcement);
        }

        // "in sight" / "out of sight" for the selected character, or null when
        // there's no selected PC. Uses Mob.IsPositionVisible with useFOWRevealer:
        // a clear physics raycast (combat occlusion mask 886016) from the PC's
        // targetCenter to the cursor tile, capped at the PC's perception range
        // (fowRevealRange). So a tile reads "out of sight" if a wall blocks it OR
        // it's beyond what that character could perceive — matching what "this
        // ranger can see this spot" means in-game. See Mob.IsPositionVisible.
        private string GetLineOfSightDescription()
        {
            PC pc = Rangers.Selected();
            if (pc == null) return null;

            try
            {
                return pc.IsPositionVisible(CursorPosition, useFOWRevealer: true)
                    ? "in sight"
                    : "out of sight";
            }
            catch (Exception)
            {
                return null;
            }
        }

        // --- Move Party ---

        private void MovePartyToCursor()
        {
            if (!MonoBehaviourSingleton<InputManager>.HasInstance()) return;

            var inputManager = MonoBehaviourSingleton<InputManager>.GetInstance();
            PC pc = Rangers.Selected();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt("No party leader");
                return;
            }

            // InputManager.Update() is suppressed while MapCursor is active, so
            // activePCs goes stale. MoveInFormation iterates activePCs when ungrouped
            // (InputManager.GetMovementPCs), and a stale/destroyed entry NREs there.
            // Rebuild from selectedMobs as Update would.
            inputManager.activePCs.Clear();
            foreach (Mob mob in inputManager.selectedMobs)
            {
                if (mob != null && mob.asPartyPC != null)
                    inputManager.activePCs.Add(mob.asPartyPC);
            }
            if (inputManager.activePCs.Count == 0)
            {
                PC leader = MonoBehaviourSingleton<Game>.GetInstance().pcLeader;
                if (leader != null) inputManager.activePCs.Add(leader);
            }

            inputManager.MoveInFormation(inputManager.formation, CursorPosition,
                false, null, 0f, null, true);

            int tileDistX = Mathf.Abs((int)CursorGridId.x - Mathf.RoundToInt(pc.transform.position.x / TileCoordinateSystem.SquareSize));
            int tileDistZ = Mathf.Abs((int)CursorGridId.z - Mathf.RoundToInt(pc.transform.position.z / TileCoordinateSystem.SquareSize));
            int tileDist = Mathf.Max(tileDistX, tileDistZ);

            string subject = inputManager.isPartyGrouped ? "party" : Rangers.RawName(pc);
            ScreenReaderManager.SpeakInterrupt("Moving " + subject + ", " + tileDist + (tileDist == 1 ? " tile" : " tiles"));
            ModLog.Debug($"[MapCursorState] Moving {subject} to cursor position {CursorPosition}");
        }

        // --- Camera ---

        private void JumpToSelectedInteractable()
        {
            // Point categories (Cover, Labels): jump to the selected position (announce-only
            // path, no InteractableNexus behind it).
            if (NavigationManager.IsPointCategory)
            {
                Vector3? pointPos = NavigationManager.SelectedPointPosition;
                if (!pointPos.HasValue)
                {
                    ScreenReaderManager.SpeakInterrupt("Nothing selected");
                    return;
                }
                SnapCursorToWorldTile(pointPos.Value);
                return;
            }

            InteractableNexus selected = NavigationManager.SelectedInteractable;
            if (selected == null)
            {
                // No interactable selected — fall back to party position
                InitializeToPartyPosition();
                if (cursorInitialized)
                {
                    SnapCameraToCursor();
                    ScreenReaderManager.SpeakInterrupt("Returned to party");
                    AnnounceCurrentTile(detailed: false);
                }
                return;
            }

            SnapCursorToWorldTile(selected.transform.position);
        }

        /// <summary>
        /// Snaps the cursor to the tile that owns <paramref name="worldPos"/> and announces
        /// it. Uses the object's natural tile (raw-rounded from world position) — where it
        /// visually belongs, independent of whether a walkable A* node exists there. Falling
        /// back to a "nearest node" can place the cursor one tile off when the object's tile
        /// is unwalkable (walls, props) and the nearest node is on a neighbor.
        /// </summary>
        private void SnapCursorToWorldTile(Vector3 worldPos)
        {
            int naturalX = Mathf.RoundToInt(worldPos.x / TileCoordinateSystem.SquareSize);
            int naturalZ = Mathf.RoundToInt(worldPos.z / TileCoordinateSystem.SquareSize);

            // If a node happens to exist at the natural tile, use its position for an
            // accurate Y (floor height). Otherwise synthesize from the object's Y.
            CombatAStarNode naturalTileNode = null;
            if (fullMap != null)
            {
                for (int f = 0; f <= 5; f++)
                {
                    CombatAStarNode node;
                    if (fullMap.TryGetValue(new Vector3(naturalX, f, naturalZ), out node))
                    {
                        naturalTileNode = node;
                        break;
                    }
                }
            }

            if (naturalTileNode != null)
            {
                CursorGridId = naturalTileNode.id;
                CursorPosition = naturalTileNode.position;
            }
            else
            {
                CursorGridId = new Vector3(naturalX, 0, naturalZ);
                CursorPosition = new Vector3(naturalX * TileCoordinateSystem.SquareSize, worldPos.y, naturalZ * TileCoordinateSystem.SquareSize);
            }

            ModLog.Debug($"[JumpToSelected] worldPos={worldPos} naturalTile=({naturalX},{naturalZ}) nodeFound={(naturalTileNode != null)} CursorGridId={CursorGridId} cursorPos={CursorPosition}");

            SnapCameraToCursor();
            AnnounceCurrentTile(detailed: false);
        }

        private void AnnounceDistanceToSelected()
        {
            // Point categories (Cover, Labels): report distance/direction to the selection.
            if (NavigationManager.IsPointCategory)
            {
                Vector3? pointPos = NavigationManager.SelectedPointPosition;
                if (!pointPos.HasValue)
                {
                    ScreenReaderManager.SpeakInterrupt("Nothing selected");
                    return;
                }
                string pointDist = TileCoordinateSystem.GetDistanceText(CursorPosition, pointPos.Value);
                string pointDir = DirectionHelper.GetDirectionDescription(CursorPosition, pointPos.Value);
                ScreenReaderManager.SpeakInterrupt(
                    (NavigationManager.SelectedPointLabel ?? "Selection") + ", " + pointDist + ", " + pointDir);
                return;
            }

            InteractableNexus selected = NavigationManager.SelectedInteractable;
            if (selected == null)
            {
                ScreenReaderManager.SpeakInterrupt("No interactable selected");
                return;
            }

            // Use the same target (InstigatePoint) and the same distance math as
            // NavigationManager's PageUp/Down cycling so both announcements agree.
            // The previous code's FindNodeAtPosition fallback snapped aggressively
            // to the nearest A* node even when it was several tiles off the
            // object's actual position, producing answers like "2 tiles NE" when
            // PageDown had just said "4 tiles north" for the same target.
            Vector3 targetWorldPos = selected.InstigatePoint;
            string distanceStr = TileCoordinateSystem.GetDistanceText(CursorPosition, targetWorldPos);
            string direction = DirectionHelper.GetDirectionDescription(CursorPosition, targetWorldPos);

            string name = ObjectNames.OfObject(selected);
            string announcement = (name ?? "Object") + ", " + distanceStr + ", " + direction;
            ScreenReaderManager.SpeakInterrupt(announcement);
        }

        private void JumpToParty()
        {
            PC pc = Rangers.Selected();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt("No party leader");
                return;
            }

            InitializeToPartyPosition();
            if (!cursorInitialized) return;

            SnapCameraToCursor();
            AnnounceCurrentTile(detailed: false);
        }

        private void AnnounceDistanceToParty()
        {
            PC pc = Rangers.Selected();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt("No party leader");
                return;
            }

            Vector3 targetWorldPos = pc.transform.position;
            int targetGridX = Mathf.RoundToInt(targetWorldPos.x / TileCoordinateSystem.SquareSize);
            int targetGridZ = Mathf.RoundToInt(targetWorldPos.z / TileCoordinateSystem.SquareSize);

            CombatAStarNode targetNode = FindNodeAtPosition(targetWorldPos);
            if (targetNode != null)
            {
                targetGridX = (int)targetNode.id.x;
                targetGridZ = (int)targetNode.id.z;
            }

            int tileDistX = Mathf.Abs((int)CursorGridId.x - targetGridX);
            int tileDistZ = Mathf.Abs((int)CursorGridId.z - targetGridZ);
            int tileDist = Mathf.Max(tileDistX, tileDistZ);
            string direction = DirectionHelper.GetDirectionDescription(CursorPosition, targetWorldPos);

            string name = UITextExtractor.CleanText(Rangers.RawName(pc)) ?? "Party";
            string announcement = name + ", " + tileDist + (tileDist == 1 ? " tile " : " tiles ") + direction;
            ScreenReaderManager.SpeakInterrupt(announcement);
        }

        // --- Nearby scan (L key) ---

        /// <summary>Shrink or grow the scan radius, clamped, and announce the new value.</summary>
        private void AdjustScanRadius(int delta)
        {
            scanRadius = Mathf.Clamp(scanRadius + delta, MinScanRadius, MaxScanRadius);
            ScreenReaderManager.SpeakInterrupt($"Scan radius {scanRadius} tiles");
        }

        /// <summary>
        /// Reads out every scanner-visible item (interactables, mobs, NPCs, party members)
        /// within the scan radius of the tile cursor, nearest first. Duplicate names collapse
        /// into "N Name"; a busy area is capped at MaxScanNames with "and N more".
        /// </summary>
        private void AnnounceNearbyScan()
        {
            if (!cursorInitialized)
            {
                ScreenReaderManager.SpeakInterrupt("Cursor not ready");
                return;
            }

            var all = NavigationManager.GetAllVisibleInteractables();

            // Gather items within radius with their tile distance from the cursor.
            var within = new List<KeyValuePair<InteractableNexus, int>>();
            foreach (var nexus in all)
            {
                if (nexus == null) continue;
                Vector3 pos = NavigationManager.GetNexusPosition(nexus);
                int tiles = TileCoordinateSystem.GetTileDistance(CursorPosition, pos);
                if (tiles > scanRadius) continue;
                within.Add(new KeyValuePair<InteractableNexus, int>(nexus, tiles));
            }

            if (within.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt($"Nothing within {scanRadius} tiles of cursor");
                return;
            }

            within.Sort((a, b) => a.Value.CompareTo(b.Value)); // nearest first

            // Collapse into "name direction" phrases with counts, keeping first-seen
            // (nearest) order. Direction is included so two of the same thing in different
            // directions stay distinct (only same name AND same direction merge).
            var order = new List<string>();
            var counts = new Dictionary<string, int>();
            foreach (var kv in within)
            {
                string name = UITextExtractor.CleanText(NavigationManager.GetDisplayName(kv.Key));
                if (string.IsNullOrEmpty(name)) name = "Object";
                Vector3 pos = NavigationManager.GetNexusPosition(kv.Key);
                string dir = DirectionHelper.GetDirectionDescription(CursorPosition, pos);
                string phrase = string.IsNullOrEmpty(dir) ? name : $"{name} {dir}";
                if (!counts.ContainsKey(phrase)) { counts[phrase] = 1; order.Add(phrase); }
                else counts[phrase]++;
            }

            var parts = new List<string>();
            int extraGroups = 0;
            foreach (string phrase in order)
            {
                if (parts.Count >= MaxScanNames) { extraGroups++; continue; }
                parts.Add(counts[phrase] > 1 ? $"{counts[phrase]} {phrase}" : phrase);
            }

            string body = string.Join(", ", parts.ToArray());
            if (extraGroups > 0) body += $", and {extraGroups} more";

            ScreenReaderManager.SpeakInterrupt($"{body}, within {scanRadius} tiles of cursor");
            ModLog.Debug($"[MapCursorState] Scan radius {scanRadius}: {within.Count} items, {order.Count} distinct");
        }

        // --- Obstruction Detection ---

        protected override string DescribeHitObject(RaycastHit hit)
        {
            GameObject go = hit.transform.gameObject;
            int layer = go.layer;

            // Check layer for broad category
            string layerName = LayerMask.LayerToName(layer);

            // Try to get a meaningful name from the object or its parents
            string objectName = GetMeaningfulName(hit.transform);

            // If the raycast hit an object whose InteractableNexus would be
            // filtered out of FindInteractablesOnTile (perception-gated, hidden,
            // outside sighted FOW), don't reveal its name — otherwise the
            // obstruction path leaks names of objects the player hasn't
            // discovered yet, and pressing X reports "Nothing to examine"
            // because FindInteractablesOnTile filtered them out.
            var nexus = go.GetComponent<InteractableNexus>();
            if (nexus == null) nexus = go.GetComponentInParent<InteractableNexus>();
            // Some prefabs put the nexus on a sibling of the visible mesh, so
            // the parent walk misses it. Sweep registered interactables for
            // any whose position lands at this hit's tile.
            if (nexus == null)
            {
                Vector3 hitPos = hit.point;
                foreach (var candidate in InteractableNexus.interactables)
                {
                    if (candidate == null) continue;
                    Vector3 p = candidate.transform.position;
                    if (Mathf.Abs(p.x - hitPos.x) <= TileMatchRadius &&
                        Mathf.Abs(p.z - hitPos.z) <= TileMatchRadius)
                    {
                        nexus = candidate;
                        break;
                    }
                }
            }
            if (nexus != null && !nexus.isPC)
            {
                // Same gate as the tile/scanner lists: hide undiscovered objects in
                // Normal mode; in a reveal mode show them (masked as "Unrevealed"
                // when their identity isn't genuinely discovered yet).
                if (!FOWHelper.PassesScannerGate(nexus)) return null;
                if (FOWHelper.RevealMode == ScannerRevealMode.RevealUnnamed &&
                    !FOWHelper.IsDiscoveredNormally(nexus))
                    return "Unrevealed";
            }

            // Categorize by layer
            if (layerName == "Wall" || layerName == "FadedWall")
            {
                if (!string.IsNullOrEmpty(objectName))
                    return "Wall, " + objectName;
                return "Wall";
            }

            if (layerName == "Cover")
            {
                if (!string.IsNullOrEmpty(objectName))
                    return "Cover, " + objectName;
                return "Cover";
            }

            if (layerName == "Terrain")
            {
                return "Terrain";
            }

            // For other layers, try to use the object name
            if (!string.IsNullOrEmpty(objectName))
                return objectName;

            // Fallback
            if (!string.IsNullOrEmpty(layerName))
                return layerName;

            return "Impassable";
        }

        // --- Actions Menu (Tab key) ---

        private void OpenActionsMenu()
        {
            PC pc = Rangers.Selected();
            actions.Actions.Clear();
            if (pc != null) ExplorationActions.Fill(actions.Actions, pc, aim);

            if (actions.Actions.Count == 0)
                ScreenReaderManager.SpeakInterrupt("No actions available");
            else
                actions.Open("Actions for " + Rangers.RawName(pc) + ", " + actions.Actions.Count + " items");
        }

    }
}
