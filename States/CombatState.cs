using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Accessibility state for combat. Provides a grid preview cursor that is
    /// always active during combat, plus an initiative tracker (T key).
    /// Arrow keys move one grid cell at a time reporting tile contents.
    /// Priority 45 - above MapCursorState(30) but below menu states(50+).
    /// </summary>
    public class CombatState : GridCursorState
    {
        public override string Name => "Combat";
        public override int Priority => 45;

        public override string GetHelpText()
        {
            return "Combat, turn-based. The cursor jumps to the active actor each turn. " +
                   "Arrows move the cursor one step, Shift Left and Shift Right change the step size, " +
                   "Ctrl plus an arrow moves until blocked. The right bracket key moves the actor to the cursor, costing AP. " +
                   "Tab opens the actions menu, T the initiative tracker, L the combat log. " +
                   "Enter on a hostile opens target actions, Enter on an ally opens their info. " +
                   "Page Up and Page Down cycle combatants; Home jumps to the selected combatant, Shift Home to the current actor. " +
                   "Backslash gives a detailed tile readout, K toggles announcement order, Y toggles line of sight, " +
                   "F toggles camera follow. I opens inventory on your turn. Space ends your turn.";
        }

        private static FieldInfo combatMapField;
        private static FieldInfo fullMapField;

        // The tiles the fight is held on, and all tiles of the area around it.
        private Dictionary<Vector3, CombatAStarNode> combatMap;
        private Dictionary<Vector3, CombatAStarNode> fullMap;
        private Mob lastTrackedActor;

        private readonly ActionMenu actions = new ActionMenu("Actions closed", repeatsChoice: true);
        private readonly PartyInfoPanel partyInfo = new PartyInfoPanel(inCombat: true);
        private readonly InitiativeTracker initiative = new InitiativeTracker();
        private readonly CombatLogViewer log = new CombatLogViewer();
        private readonly ItemTargeting items = new ItemTargeting();
        private readonly CombatantScanner scanner;
        private readonly CombatAim aim;
        private readonly TargetMenu targetMenu;

        public CombatState()
        {
            scanner = new CombatantScanner(this);
            aim = new CombatAim(this);
            targetMenu = new TargetMenu(aim);
        }

        public override bool IsActive
        {
            get
            {
                if (!MonoBehaviourSingleton<CombatManager>.HasInstance()) return false;
                if (!MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat) return false;

                // Don't intercept input if a menu/dialog is open over combat
                if (MonoBehaviourSingleton<GUIManager>.HasInstance() &&
                    MonoBehaviourSingleton<GUIManager>.GetInstance().IsAnyMenuActive())
                    return false;
                // Note: Do NOT check Drama.isConversationOn here — combat barks set it
                // true during combat, which would disable us. ConversationState (priority 50)
                // handles real conversations above us already.

                return true;
            }
        }

        public override bool HandleInput()
        {
            EnsureCursorReady();

            if (HandleOpenList()) return true;

            if (items.IsActive && HandleTargeting(items.Cancel, () => items.UseOn(FindAliveMob()))) return true;
            if (aim.IsActive && HandleTargeting(aim.Cancel, aim.Shoot)) return true;
            if (!cursorInitialized) return false;

            if (HandleScannerKeys() || HandleArrowKeys() || HandleJumpKeys() || HandleTileKeys())
            {
                SuppressInput();
                return true;
            }
            if (HandleGameKeys()) return true;

            SuppressHeldArrows();
            return false;
        }

        /// <summary>Opens and closes the lists, and gives an open one all keys.</summary>
        private bool HandleOpenList()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                SuppressAllInput();
                if (initiative.IsOpen) initiative.Close();
                else initiative.Open();
                return true;
            }

            if (initiative.IsOpen)
            {
                SuppressAllInput();
                if (initiative.HandleKeys()) return true;
                if (EnterPressed)
                {
                    Mob chosen = initiative.Selected;
                    initiative.Close();
                    if (chosen != null) scanner.JumpTo(chosen);
                }
                else if (Input.GetKeyDown(KeyCode.Escape)) CloseByEscape(initiative.Close);
                return true;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                SuppressAllInput();
                if (items.IsActive) items.Cancel();
                if (aim.IsActive) aim.Cancel();
                if (actions.IsOpen) actions.Close();
                else OpenActionsMenu();
                return true;
            }

            if (actions.IsOpen)
            {
                SuppressAllInput();
                if (actions.HandleKeys()) return true;
                if (EnterPressed) actions.ExecuteCurrent();
                else if (Input.GetKeyDown(KeyCode.Escape)) CloseByEscape(actions.Close);
                return true;
            }

            if (targetMenu.IsOpen)
            {
                SuppressAllInput();
                targetMenu.HandleInput();
                return true;
            }

            if (partyInfo.IsOpen)
            {
                SuppressAllInput();
                partyInfo.HandleInput();
                return true;
            }

            if (!log.IsOpen) return false;

            SuppressAllInput();
            if (log.HandleKeys()) return true;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.L)) CloseByEscape(log.Close);
            return true;
        }

        // The game sees the same Escape a moment later and would open the pause menu on it.
        private static void CloseByEscape(Action close)
        {
            close();
            EventManager.ignoreNextBack = true;
        }

        /// <summary>Enter carries out and Escape stops; any other key still moves the cursor.</summary>
        private bool HandleTargeting(Action cancel, Action carryOut)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseByEscape(cancel);
                return true;
            }
            if (!EnterPressed) return false;

            if (cursorInitialized) carryOut();
            SuppressInput();
            return true;
        }

        private bool HandleScannerKeys()
        {
            int step = 0;
            if (Input.GetKeyDown(KeyCode.PageDown)) step = 1;
            else if (Input.GetKeyDown(KeyCode.PageUp)) step = -1;
            if (step == 0) return false;

            if (CtrlHeld) scanner.SwitchCategory(step);
            else scanner.Cycle(step);
            return true;
        }

        private bool HandleJumpKeys()
        {
            bool home = Input.GetKeyDown(KeyCode.Home);
            if (!home && !Input.GetKeyDown(KeyCode.End)) return false;

            if (!ShiftHeld)
            {
                if (home) scanner.JumpToSelected();
                else scanner.AnnounceDistanceToSelected();
                return true;
            }

            Mob actor = CombatFacts.CurrentActor();
            if (actor == null)
            {
                ScreenReaderManager.SpeakInterrupt("No active actor");
            }
            else if (home)
            {
                MoveTo(actor);
                AnnounceTile(detailed: false, prefix: ObjectNames.OfMob(actor));
            }
            else
            {
                AnnounceDistanceTo(actor);
            }
            return true;
        }

        private bool HandleTileKeys()
        {
            if (Input.GetKeyDown(KeyCode.L)) log.Open();
            else if (Input.GetKeyDown(KeyCode.Backslash)) AnnounceTile(detailed: true);
            else if (Input.GetKeyDown(KeyCode.RightBracket)) CombatMovement.MoveTo(GetNodeAtGridId(CursorGridId));
            else if (EnterPressed) return ActOnTile();
            else return false;
            return true;
        }

        private bool ActOnTile()
        {
            Mob enemy = FindMobs().Find(mob => mob.HatesParty() && mob.mobState != Mob.MobState.DEAD);
            if (enemy != null)
            {
                targetMenu.Open(enemy);
                return true;
            }

            var ally = FindMobs().Find(mob => mob is PC && mob.mobState != Mob.MobState.DEAD) as PC;
            if (ally == null) return false;
            partyInfo.Open(ally, ObjectNames.OfMob(ally));
            return true;
        }

        private bool HandleGameKeys()
        {
            if (Input.GetKeyDown(KeyCode.K))
            {
                ModConfig.ToggleObjectNamesFirst();
                return true;
            }

            // F is the game's precision shot, which the target menu offers as well.
            if (Input.GetKeyDown(KeyCode.Y)) ModConfig.ToggleLineOfSight();
            else if (Input.GetKeyDown(KeyCode.F)) ToggleCameraFollow();
            else if (Input.GetKeyDown(KeyCode.I)) OpenInventory();
            else if (Input.GetKeyDown(KeyCode.Escape)) MonoBehaviourSingleton<GUIManager>.GetInstance().OpenPauseMenu();
            else return false;

            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressButtonEvents = true;
            return true;
        }

        private static void OpenInventory()
        {
            if (MonoBehaviourSingleton<CombatManager>.GetInstance().isPlayersTurn)
                MonoBehaviourSingleton<GUIManager>.GetInstance().ToggleCharacterInfoMenu(true);
        }

        private void OpenActionsMenu()
        {
            actions.Actions.Clear();
            CombatActions.Fill(actions.Actions, aim, items);
            if (actions.Actions.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("No actions available");
                return;
            }

            var pc = CombatFacts.CurrentActor() as PC;
            actions.Open("Combat actions" +
                (pc != null ? ", " + pc.combatActionPointsRemaining + " AP remaining" : "") +
                ", " + actions.Actions.Count + " actions");
        }

        public override void OnActivated()
        {
            base.OnActivated();
            cursorInitialized = false;
            lastTrackedActor = null;
            EnsureCursorReady();
        }

        public override void OnDeactivated()
        {
            initiative.Reset();
            actions.Reset();
            targetMenu.Reset();
            log.Reset();
            items.Reset();
            aim.Reset();
            partyInfo.Close();
            scanner.Reset();
            cursorInitialized = false;
            combatMap = null;
            fullMap = null;
            lastTrackedActor = null;
            base.OnDeactivated();
        }

        /// <summary>Loads the grid, and puts the cursor on whoever gets the turn.</summary>
        private void EnsureCursorReady()
        {
            if (!TryEnsureCombatMap()) return;

            Mob actor = CombatFacts.CurrentActor();
            if (actor == null || (actor == lastTrackedActor && cursorInitialized)) return;

            bool newTurn = actor != lastTrackedActor;
            lastTrackedActor = actor;
            PlaceOn(actor);

            // Queued, so that what happened in the turn before is heard to its end.
            if (newTurn) ScreenReaderManager.Speak(ObjectNames.OfMob(actor) + "'s turn");
        }

        private void PlaceOn(Mob mob)
        {
            PlaceOn(mob.currentSquare ?? FindNearestNode(mob.transform.position));
        }

        private void PlaceOn(CombatAStarNode node)
        {
            if (node == null) return;
            CursorGridId = node.id;
            CursorPosition = node.position;
            cursorInitialized = true;
        }

        /// <summary>Puts the cursor on someone's tile, without a word.</summary>
        internal void MoveTo(Mob mob)
        {
            PlaceOn(mob);
            if (cameraFollowsCursor) SnapCameraToCursor();
        }

        internal void JumpTo(Cover cover)
        {
            Vector3 place = cover.transform.position;
            Vector3 id = TileCoordinateSystem.GetGridId(place);
            PlaceOn(GetNodeAtGridId(new Vector3(id.x, 0, id.z)) ?? FindNearestNode(place));
            if (cameraFollowsCursor) SnapCameraToCursor();
            AnnounceTile(detailed: false);
        }

        internal void AnnounceDistanceTo(Mob mob)
        {
            Vector3 place = mob.transform.position;
            Vector3 id = mob.currentSquare != null ? mob.currentSquare.id : TileCoordinateSystem.GetGridId(place);
            ScreenReaderManager.SpeakInterrupt(ObjectNames.OfMob(mob) + ", " +
                CombatFacts.TilesAndDirection(CursorGridId, CursorPosition, id, place));
        }

        private CombatAStarNode GetNodeAtGridId(Vector3 gridId)
        {
            return FindNode(combatMap, gridId);
        }

        private List<Mob> FindMobs()
        {
            // The dead count too, although the game may have switched them off.
            return CombatFacts.Combatants().FindAll(mob => IsOnCurrentTile(mob.transform.position) &&
                (mob.gameObject.activeInHierarchy || mob.mobState == Mob.MobState.DEAD));
        }

        internal Mob FindAliveMob()
        {
            return FindMobs().Find(mob => mob.mobState != Mob.MobState.DEAD);
        }

        private static string DescribeOnTile(Mob mob)
        {
            string name = ObjectNames.OfMob(mob);
            if (mob.mobState == Mob.MobState.DEAD) return name + " dead";
            return name + " " + CombatFacts.Side(mob) + " " + string.Join(" ", CombatFacts.Condition(mob).ToArray());
        }

        /// <summary>Something to shoot at stands there, so the cursor may stop even where nobody can walk.</summary>
        private static bool HasTargetableAt(Vector3 place)
        {
            return CombatFacts.Combatants().Exists(mob =>
                    Mathf.Abs(mob.transform.position.x - place.x) <= TileMatchRadius &&
                    Mathf.Abs(mob.transform.position.z - place.z) <= TileMatchRadius)
                || FreeAimHelper.FindDestructiblesAt(place, TileMatchRadius).Count > 0;
        }

        private bool TryEnsureCombatMap()
        {
            if (!MonoBehaviourSingleton<CombatAStar>.HasInstance()) return false;
            var combatAStar = MonoBehaviourSingleton<CombatAStar>.GetInstance();

            if (combatMapField == null)
            {
                combatMapField = typeof(CombatAStar).GetField("map",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (combatMapField == null)
                {
                    MelonLogger.Error("[CombatState] Could not find CombatAStar.map via reflection");
                    return false;
                }
            }

            if (fullMapField == null)
            {
                fullMapField = typeof(CombatAStar).GetField("fullMap",
                    BindingFlags.NonPublic | BindingFlags.Instance);
            }

            var map = combatMapField.GetValue(combatAStar) as Dictionary<Vector3, CombatAStarNode>;
            if (map == null || map.Count == 0) return false;

            if (map != combatMap)
            {
                combatMap = map;
                fullMap = fullMapField?.GetValue(combatAStar) as Dictionary<Vector3, CombatAStarNode>;
                cursorInitialized = false;
                ModLog.Debug($"[CombatState] Combat grid loaded: {combatMap.Count} nodes");
            }

            return true;
        }

        // --- Grid Navigation ---

        protected override void MoveCursor(int directionIndex, int tilesToMove)
        {
            previousCursorY = CursorPosition.y;

            // Shared stepping (see GridCursorStepper). Combat snaps the single-step grid id
            // to the resolved node and describes blocked tiles via DescribeOffGridTile.
            var result = GridCursorStepper.Step(
                CursorGridId, CursorPosition, directionIndex, tilesToMove,
                GetNodeAtGridId, DescribeOffGridTile, snapSingleStepToNode: true,
                blockAtObstacles: ModConfig.CursorBlockedByTerrain,
                // Same exception as exploration: even when the cursor is confined to
                // walkable ground, still let a single step land on an obstacle tile that
                // holds a free-aim target (an alive mob, or a destructible/explosive
                // object) which has no walkable node of its own.
                allowBlockedStep: (gridId, worldPos) => HasTargetableAt(worldPos));

            if (!result.Moved)
            {
                ScreenReaderManager.SpeakInterrupt(result.BlockReason ?? "Blocked");
                return;
            }

            CursorGridId = result.GridId;
            CursorPosition = result.Position;
            if (cameraFollowsCursor) SnapCameraToCursor();

            // Multi-tile moves prefix the announcement with the tile count and any blocking
            // reason so the user knows the move stopped early; single steps have no prefix.
            string prefix = result.SingleStep
                ? null
                : GridCursorStepper.BuildMovePrefix(result.ActualSteps, result.BlockReason);
            AnnounceTile(detailed: false, prefix: prefix, reportHeightChange: true);
        }

        private CombatAStarNode FindNearestNode(Vector3 worldPos)
        {
            if (combatMap == null) return null;

            float bestDist = float.MaxValue;
            CombatAStarNode bestNode = null;
            foreach (var kvp in combatMap)
            {
                float dx = worldPos.x - kvp.Value.position.x;
                float dz = worldPos.z - kvp.Value.position.z;
                float dist = dx * dx + dz * dz;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestNode = kvp.Value;
                }
            }
            return bestNode;
        }

        // --- Obstruction Detection ---

        /// <summary>
        /// Describes a tile that has no walkable combat node: either it's still real
        /// terrain that simply lies outside the combat area, or a physical obstruction
        /// (wall, cover, terrain). Used for both blocked multi-tile moves and the
        /// off-grid tile the single-step cursor can now land on.
        /// </summary>
        private string DescribeOffGridTile(Vector3 gridId, Vector3 worldPos)
        {
            if (FindNode(fullMap, gridId) != null)
                return "edge of combat area";
            return IdentifyObstruction(worldPos);
        }

        protected override string DescribeHitObject(RaycastHit hit)
        {
            string layerName = LayerMask.LayerToName(hit.transform.gameObject.layer);
            string objectName = GetMeaningfulName(hit.transform);

            if (layerName == "Wall" || layerName == "FadedWall")
            {
                if (!string.IsNullOrEmpty(objectName))
                    return "Wall, " + objectName;
                return "Wall";
            }

            if (layerName == "Cover")
            {
                if (!string.IsNullOrEmpty(objectName))
                    return "Cover object, " + objectName;
                return "Cover object";
            }

            if (layerName == "Terrain")
                return "Terrain";

            if (!string.IsNullOrEmpty(objectName))
                return objectName;

            if (!string.IsNullOrEmpty(layerName))
                return layerName;

            return "Impassable";
        }

        // --- Tile Announcements ---

        private void AnnounceTile(bool detailed, string prefix = null, bool reportHeightChange = false)
        {
            CombatAStarNode node = GetNodeAtGridId(CursorGridId);
            var parts = new List<string>();

            if (!string.IsNullOrEmpty(prefix))
                parts.Add(prefix);

            string coords = FormatGridCoords(CursorGridId);

            // Occupants on this tile
            var mobs = FindMobs();
            var mobParts = new List<string>();
            foreach (var mob in mobs)
            {
                mobParts.Add(DescribeOnTile(mob));
            }

            // Off-grid tile (no walkable combat node) — describe the terrain/obstruction
            // so the user knows what the cursor is sitting on after a single-step move.
            string obstruction = null;
            if (node == null)
                obstruction = DescribeOffGridTile(CursorGridId, CursorPosition);

            // Add coords, occupants, and terrain in configured order
            if (ModConfig.ObjectNamesFirst && (mobParts.Count > 0 || !string.IsNullOrEmpty(obstruction)))
            {
                if (!string.IsNullOrEmpty(obstruction))
                    parts.Add(obstruction);
                parts.AddRange(mobParts);
                parts.Add(coords);
            }
            else
            {
                parts.Add(coords);
                parts.AddRange(mobParts);
                if (!string.IsNullOrEmpty(obstruction))
                    parts.Add(obstruction);
            }

            // Line of sight from the active character to this tile (opt-in, toggled with V).
            if (ModConfig.AnnounceLineOfSight)
            {
                string los = GetLineOfSightDescription(CombatFacts.CurrentActor());
                if (!string.IsNullOrEmpty(los))
                    parts.Add(los);
            }

            // While aiming an area weapon, read back what the blast centred here would
            // catch. Sighted players get this from the projected sphere highlighting its
            // targets; without it there is no way to know a grenade is about to land on your
            // own squad until the damage numbers arrive.
            if (aim.IsActive && AoeAimHelper.IsAoeWeapon(aim.User))
            {
                if (!AoeAimHelper.IsInThrowRange(aim.User, CursorPosition))
                    parts.Add("out of throwing range");
                else
                    parts.Add(AoeAimHelper.SummarizeBlast(aim.User, CursorPosition).Describe(ObjectNames.OfMob(aim.User)));
            }
            // While free-aiming a normal weapon, flag static scenery cover (P_CoverLow_* etc.)
            // so the user knows before pressing Enter that there's nothing shootable here —
            // only when the tile has no real target, to avoid stepping on a destructible/mob.
            else if (aim.IsActive && aim.FindTarget() == null && aim.OnIndestructibleCover)
                parts.Add("indestructible cover");

            // Note: node.occupant is not used — it can be stale after mobs move.
            // FindMobs() above uses actual mob positions, which is always fresh.

            if (node != null)
            {
                // Cover info (always shown — critical for combat decisions)
                string cover = GetCoverDirections(node);
                if (!string.IsNullOrEmpty(cover))
                    parts.Add(cover);

                // Linked nodes (doors/ladders)
                if (node.linkedNeighbor != null)
                {
                    string linkType = node.linkedNodeType == CombatAStarNode.LinkedNodeType.Door
                        ? "Door" : "Ladder";
                    parts.Add(linkType);
                }
            }

            // Distance and direction from current actor
            Mob actor = CombatFacts.CurrentActor();
            if (actor != null && actor.currentSquare != null)
            {
                Vector3 actorId = actor.currentSquare.id;
                int tileDistX = Mathf.Abs((int)CursorGridId.x - (int)actorId.x);
                int tileDistZ = Mathf.Abs((int)CursorGridId.z - (int)actorId.z);
                int tileDist = Mathf.Max(tileDistX, tileDistZ);

                if (tileDist > 0)
                {
                    string direction = DirectionHelper.GetDirectionDescription(
                        actor.currentSquare.position, CursorPosition);
                    parts.Add(tileDist + (tileDist == 1 ? " tile " : " tiles ") + direction);
                }
            }

            // Elevation. Always announced in combat (height drives the +25/-15 hit bonus).
            // "up/down N meters" tracks ramps and edges as the cursor sweeps; the tactical
            // line reports the advantage of attacking from this tile against the active
            // character's current level.
            if (reportHeightChange)
            {
                string heightChange = ElevationHelper.DescribeChange(previousCursorY, CursorPosition.y);
                if (heightChange != null)
                    parts.Add(heightChange);
            }
            if (actor != null)
            {
                float actorY = actor.currentSquare != null
                    ? actor.currentSquare.position.y
                    : actor.transform.position.y;
                string tactical = ElevationHelper.DescribeTactical(CursorPosition.y, actorY);
                if (tactical != null)
                    parts.Add(tactical);
            }

            // Detailed mode: movement AP cost and attack range info
            if (detailed)
            {
                string movementInfo = GetMovementCostInfo(node, actor);
                if (!string.IsNullOrEmpty(movementInfo))
                    parts.Add(movementInfo);

                // Weapon range info for current actor
                if (actor != null)
                {
                    float distance = Vector3.Distance(CursorPosition, actor.transform.position);
                    string rangeInfo = CombatFacts.WeaponRange(actor, distance);
                    if (!string.IsNullOrEmpty(rangeInfo))
                        parts.Add(rangeInfo);
                }
            }

            string announcement = string.Join(", ", parts.ToArray());
            ScreenReaderManager.SpeakInterrupt(announcement);
        }

        // "in sight" / "out of sight" for the active character, or null when there's
        // no actor. Unlike the exploration cursor (which passes useFOWRevealer:true to
        // bound the answer by perception range), combat reports a clear line of fire to
        // the tile against the combat occlusion mask 886016. Weapon range is reported
        // separately in the detailed scan. See HasCombatLineOfSight.
        private string GetLineOfSightDescription(Mob actor)
        {
            if (actor == null) return null;

            try
            {
                return HasCombatLineOfSight(actor) ? "in sight" : "out of sight";
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Mirrors the game's own targeting LOS, including corner-leaning. A plain
        // center-to-center raycast (Mob.IsPositionVisible) reports "blocked" for targets
        // you could actually hit by edging around cover, which would mislead the user.
        // The game models this in Mob.TargetVisible -> CombatAStarNode.SquareVisible: a
        // shooter may lean out from any corner of their square to reach the target
        // square's center or any of its corners. We replicate that here.
        private bool HasCombatLineOfSight(Mob actor)
        {
            // A targetable character on the tile -> defer to the game's exact shot LOS,
            // which already does the direct ray plus the corner-lean fallback.
            Mob mobOnTile = FindAliveMob();
            if (mobOnTile != null && mobOnTile != actor)
                return actor.TargetVisible(mobOnTile);

            // Empty tile: direct center-to-center ray first.
            if (actor.IsPositionVisible(CursorPosition))
                return true;

            // Blocked: try leaning around cover against the cursor tile's square.
            if (!MonoBehaviourSingleton<CombatAStar>.HasInstance())
                return false;

            var combatAStar = MonoBehaviourSingleton<CombatAStar>.GetInstance();
            CombatAStarNode sourceNode = actor.currentSquare
                ?? combatAStar.GetNode(actor.transform.position, null);
            CombatAStarNode targetNode = GetNodeAtGridId(CursorGridId)
                ?? combatAStar.GetNode(CursorPosition, null);
            if (sourceNode == null || targetNode == null)
                return false;

            return sourceNode.SquareVisible(actor, targetNode,
                actor.targetCenter.transform.localPosition.y);
        }

        private string GetMovementCostInfo(CombatAStarNode targetNode, Mob actor)
        {
            if (targetNode == null || actor == null) return null;
            if (actor.currentSquare == null) return null;
            if (actor.currentSquare == targetNode) return "Current position";

            // Only show movement cost during player's turn
            if (!MonoBehaviourSingleton<CombatManager>.GetInstance().isPlayersTurn) return null;

            try
            {
                var combatAStar = MonoBehaviourSingleton<CombatAStar>.GetInstance();
                float combatSpeed = actor.stats.GetCombatSpeed();
                if (combatSpeed <= 0) return "Cannot move";

                // Use the game's pathfinding to get AP cost
                int apCost = combatAStar.GetPathCost(combatSpeed,
                    actor.currentSquare.position, targetNode.position,
                    actor.CanUseLadders());

                if (apCost < 0) return "No path";

                // Include stance cost if crouching
                int stanceCost = 0;
                if (actor.isCrouching)
                    stanceCost = actor.stats.GetActionPointsToChangeStance();
                int totalCost = apCost + stanceCost;

                string result = totalCost + " AP to move";
                if (totalCost <= actor.combatActionPointsRemaining)
                {
                    int apAfter = actor.combatActionPointsRemaining - totalCost;
                    int attackCost = actor.stats.GetActionPointsToAttack();
                    if (apAfter >= attackCost)
                        result += ", can still attack";
                    else
                        result += ", cannot attack after";
                }
                else
                {
                    result += ", not enough AP";
                }

                return result;
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[CombatState] GetMovementCostInfo error: {ex.Message}");
                return null;
            }
        }

    }
}
