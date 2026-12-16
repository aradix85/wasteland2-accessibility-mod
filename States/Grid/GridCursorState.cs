using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// A cursor that walks the game's tile grid by keyboard. Holds what exploring and fighting
    /// have in common: where the cursor is, the arrow keys with their step size, the camera that
    /// follows, and naming what blocks a tile. Subclasses decide what a tile says and what Enter does.
    /// </summary>
    public abstract class GridCursorState : AccessibilityStateBase
    {
        // Objects this close to the centre of a tile count as on it: three quarters of a tile,
        // because objects are not placed exactly on the grid and may sit near a tile's edge.
        internal const float TileMatchRadius = TileCoordinateSystem.SquareSize * 0.75f;

        private const float MoveRepeatDelay = 0.25f;
        private const float StepChangeRepeatDelay = 0.1f;
        private const int MinStepSize = 1;
        private const int MaxStepSize = 30;
        private const int UntilWallMaxTiles = 100;

        internal Vector3 CursorGridId { get; set; }
        internal Vector3 CursorPosition { get; set; }
        protected bool cursorInitialized;

        // World-space Y of the cursor before the last move, for "up/down N meters".
        protected float previousCursorY;

        private int stepSize = MinStepSize;
        private float lastMoveTime;
        private float lastStepChangeTime;

        /// <summary>Moves the cursor: 0 north, 1 east, 2 south, 3 west.</summary>
        protected abstract void MoveCursor(int directionIndex, int tilesToMove);

        /// <summary>Names what a ray hit on a tile the cursor cannot enter; null to keep looking.</summary>
        protected abstract string DescribeHitObject(RaycastHit hit);

        protected static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        protected static bool CtrlHeld => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

        protected static bool EnterPressed =>
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        protected static void SuppressInput()
        {
            InputSuppressor.ShouldSuppressGameInput = true;
            InputSuppressor.ShouldSuppressUINavigation = true;
        }

        protected static void SuppressAllInput()
        {
            SuppressInput();
            InputSuppressor.ShouldSuppressButtonEvents = true;
        }

        /// <summary>
        /// Arrows move the cursor, with Control until something blocks it; Shift with Left or
        /// Right changes the step size. Runs on unscaled time, so it works during a tactical pause.
        /// </summary>
        protected bool HandleArrowKeys()
        {
            float now = Time.unscaledTime;
            bool left = Input.GetKey(KeyCode.LeftArrow);
            bool right = Input.GetKey(KeyCode.RightArrow);

            if (ShiftHeld)
            {
                if (CtrlHeld || (!left && !right)) return false;
                if (now - lastStepChangeTime >= StepChangeRepeatDelay) ChangeStepSize(right ? 1 : -1, now);
                SuppressInput();
                return true;
            }

            if (now - lastMoveTime < MoveRepeatDelay) return false;

            int direction;
            if (Input.GetKey(KeyCode.UpArrow)) direction = 0;
            else if (right) direction = 1;
            else if (Input.GetKey(KeyCode.DownArrow)) direction = 2;
            else if (left) direction = 3;
            else return false;

            MoveCursor(direction, CtrlHeld ? UntilWallMaxTiles : stepSize);
            lastMoveTime = now;
            SuppressInput();
            return true;
        }

        private void ChangeStepSize(int change, float now)
        {
            int size = Mathf.Clamp(stepSize + change, MinStepSize, MaxStepSize);
            if (size == stepSize) return;

            stepSize = size;
            lastStepChangeTime = now;
            ScreenReaderManager.SpeakInterrupt("Step size " + stepSize);
        }

        /// <summary>Keeps a held arrow from the game between two repeats.</summary>
        protected static void SuppressHeldArrows()
        {
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow))
                SuppressInput();
        }

        protected void SnapCameraToCursor()
        {
            if (!MonoBehaviourSingleton<Game>.HasInstance()) return;
            var cameraController = MonoBehaviourSingleton<Game>.GetInstance().cameraController;
            if (cameraController == null) return;

            cameraController.Snap(CursorPosition, instant: false, resetPreviousZoom: false,
                charSnap: false, forceCharSnap: false, noSFX: true);
        }

        /// <summary>The node at a grid id, or else on another floor at the same place.</summary>
        protected static CombatAStarNode FindNode(Dictionary<Vector3, CombatAStarNode> map, Vector3 gridId)
        {
            if (map == null) return null;

            CombatAStarNode node;
            if (map.TryGetValue(gridId, out node)) return node;

            for (int floor = 0; floor <= 5; floor++)
            {
                if (map.TryGetValue(new Vector3(gridId.x, floor, gridId.z), out node)) return node;
            }
            return null;
        }

        internal bool IsOnCurrentTile(Vector3 worldPos)
        {
            return Mathf.Abs(worldPos.x - CursorPosition.x) <= TileMatchRadius
                && Mathf.Abs(worldPos.z - CursorPosition.z) <= TileMatchRadius;
        }

        /// <summary>What is on the tile, and where it lies only when asked for. An empty one says so.</summary>
        protected void SayTile(List<string> parts, bool detailed)
        {
            if (parts.Count == 0) parts.Add("clear");
            if (detailed || ModConfig.SayCoordinates) parts.Add(FormatGridCoords(CursorGridId));
            ScreenReaderManager.SpeakInterrupt(string.Join(", ", parts.ToArray()));
        }

        private static string FormatGridCoords(Vector3 gridId)
        {
            string coords = (int)gridId.x + ", " + (int)gridId.z;
            return gridId.y > 0 ? coords + ", floor " + ((int)gridId.y + 1) : coords;
        }

        /// <summary>
        /// Names what stands at a place: straight down first, then a wider sphere for what a thin
        /// ray misses, then level from the cursor towards it.
        /// </summary>
        protected string IdentifyObstruction(Vector3 worldPos)
        {
            int mask = InputManager.layerMask_Wall
                     | InputManager.layerMask_Cover
                     | InputManager.layerMask_FadedWall
                     | InputManager.layerMask_StaticMeshes
                     | InputManager.layerMask_DynamicObject
                     | InputManager.layerMask_Terrain
                     | InputManager.layerMask_Floor
                     | InputManager.layerMask_FadedFloor
                     | InputManager.layerMask_Default;

            Vector3 towards = (worldPos - CursorPosition).normalized;
            RaycastHit hit;
            if (Physics.Raycast(worldPos + Vector3.up * 10f, Vector3.down, out hit, 20f, mask) ||
                Physics.SphereCast(worldPos + Vector3.up * 5f, 0.5f, Vector3.down, out hit, 10f, mask) ||
                Physics.Raycast(CursorPosition + Vector3.up * 0.5f, towards, out hit,
                    TileCoordinateSystem.SquareSize * 1.5f, mask))
                return DescribeHitObject(hit);

            return "Impassable";
        }

        /// <summary>The first name up the hierarchy that is not a technical one; null without any.</summary>
        protected static string GetMeaningfulName(Transform transform)
        {
            for (Transform current = transform; current != null; current = current.parent)
            {
                string lower = current.gameObject.name.ToLower();
                if (lower.Contains("collider") || lower.Contains("mesh") ||
                    lower.Contains("trigger") || lower.Contains("blocker") ||
                    lower == "default" || lower.StartsWith("cube") ||
                    lower.StartsWith("plane") || lower.StartsWith("quad"))
                    continue;

                string name = PrefabNames.Describe(current.gameObject.name);
                if (name != "Object") return name;
            }
            return null;
        }

        /// <summary>"Cover: north, east", or null when the tile gives none.</summary>
        protected static string GetCoverDirections(CombatAStarNode node)
        {
            if (node == null || node.cover == null) return null;

            var directions = new List<string>();
            for (int i = 0; i < node.cover.Length; i++)
            {
                if (node.cover[i]) directions.Add(CardinalDirections.NameOfSide(i));
            }
            return directions.Count == 0 ? null : "Cover: " + string.Join(", ", directions.ToArray());
        }
    }
}
