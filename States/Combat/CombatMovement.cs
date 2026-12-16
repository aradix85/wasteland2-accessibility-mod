using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Walking on your turn, as the mouse click on a tile does it.</summary>
    public static class CombatMovement
    {
        public static void MoveTo(CombatAStarNode targetNode)
        {
            try
            {
                var cm = MonoBehaviourSingleton<CombatManager>.GetInstance();
                if (cm == null || !cm.isPlayersTurn)
                {
                    ScreenReaderManager.SpeakInterrupt("Not your turn");
                    return;
                }

                PC pc = cm.GetCurrentMob() as PC;
                if (pc == null)
                {
                    ScreenReaderManager.SpeakInterrupt("No active character");
                    return;
                }

                if (pc.combatActionState != Mob.CombatActionState.THINKING)
                {
                    ScreenReaderManager.SpeakInterrupt("Character is busy");
                    return;
                }

                if (pc.currentSquare == null)
                {
                    ScreenReaderManager.SpeakInterrupt("Cannot determine character position");
                    return;
                }

                if (targetNode == null)
                {
                    ScreenReaderManager.SpeakInterrupt("No valid tile at cursor");
                    return;
                }

                // Check if already on this tile
                if (pc.currentSquare == targetNode)
                {
                    ScreenReaderManager.SpeakInterrupt("Already here");
                    return;
                }

                var combatAStar = MonoBehaviourSingleton<CombatAStar>.GetInstance();

                // Check if tile is occupied. Use IsNodeOpen, which consults the A*'s
                // current `closed` dict (refreshed each turn and on mob death). The raw
                // node.occupant field is persistent and goes stale when mobs move away.
                if (!combatAStar.IsNodeOpen(targetNode))
                {
                    ScreenReaderManager.SpeakInterrupt("Tile is occupied");
                    return;
                }

                int standCost = pc.GetActionPointsToStand();
                int availableAP = pc.combatActionPointsRemaining - standCost;

                // Search for a path
                var pathNodes = combatAStar.Search(
                    pc.currentSquare, targetNode,
                    true,   // useLadders
                    true,   // limitActionPoints
                    availableAP,
                    pc.stats.GetCombatSpeed());

                if (pathNodes == null || pathNodes.Count == 0)
                {
                    ScreenReaderManager.SpeakInterrupt("No path available, not enough AP or blocked");
                    return;
                }

                int pathCost = combatAStar.GetPathCost(pc.stats.GetCombatSpeed(), standCost);
                if (pathCost <= 0)
                {
                    ScreenReaderManager.SpeakInterrupt("Cannot move there");
                    return;
                }

                // Execute the move — match the game's InputManager flow exactly
                MonoBehaviourSingleton<GlobalFxHandler>.GetInstance().Combat_OnMove();

                var evt = ObjectPool.Get<EventInfo_CommandMove>();
                evt.mob = pc;
                evt.destination = targetNode.position;
                evt.path = combatAStar.VectorSmoothPath();
                evt.actionPointCost = pathCost;
                evt.sprint = false;
                evt.closeEnough = 0f;
                evt.activateDelay = 0f;
                evt.dontClearStack = false;
                evt.isPlayerInput = true;
                MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);

                combatAStar.ClearPath();
                MonoBehaviourSingleton<CursorManager>.GetInstance().ClearCoverCursor();
                MonoBehaviourSingleton<Game>.GetInstance().cameraController.FollowPC(pc);

                int apAfter = pc.combatActionPointsRemaining - pathCost;
                ScreenReaderManager.SpeakInterrupt("Moving, " + pathCost + " AP, " + apAfter + " remaining");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Combat] MoveToCursor error: {ex.Message}");
                ScreenReaderManager.SpeakInterrupt("Move failed");
            }
        }
    }
}
