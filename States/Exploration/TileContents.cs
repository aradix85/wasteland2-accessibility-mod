using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Finds what is on the tile under the exploration cursor, as far as the party may know.</summary>
    public class TileContents
    {
        private readonly MapCursorState cursor;

        public TileContents(MapCursorState cursor)
        {
            this.cursor = cursor;
        }

        public List<InteractableNexus> FindInteractables()
        {
            List<InteractableNexus> onTile = new List<InteractableNexus>();
            FOWHelper.UpdateActivationTracking();

            foreach (var interactable in InteractableNexus.interactables)
            {
                if (interactable == null) continue;
                if (interactable.isPC) continue;
                if (!FOWHelper.PassesScannerGate(interactable)) continue;
                // Skip invisible scripting trigger volumes (e.g. AZ4_HiddenBoyTrigger) that
                // register a nexus but expose no player interaction. Same gate as the cycling
                // scanner in NavigationManager.
                if (!NavigationManager.HasInteractionSurface(interactable)) continue;

                if (cursor.IsOnCurrentTile(interactable.transform.position))
                {
                    // Doors occupy wall positions — the absent walkable neighbor
                    // that IsBlockedByWall keys on is usually the door itself
                    // sealing the passage. Skip the wall check for doors so
                    // they remain discoverable after a jump-to-interactable.
                    if (!ObjectNames.IsDoor(interactable) && IsBlockedByWall(interactable.transform.position)) continue;
                    onTile.Add(interactable);
                }
            }

            return onTile;
        }

        public List<Mob> FindMobs()
        {
            List<Mob> onTile = new List<Mob>();

            if (MonoBehaviourSingleton<Game>.HasInstance())
            {
                var game = MonoBehaviourSingleton<Game>.GetInstance();

                if (game.npcs != null)
                {
                    foreach (var npc in game.npcs)
                    {
                        if (npc == null || npc.gameObject == null) continue;
                        if (!npc.gameObject.activeInHierarchy) continue;
                        if (npc.mobState == Mob.MobState.DEAD) continue;
                        if (npc.isHidden) continue;
                        if (IsMobPerceptionGated(npc)) continue;
                        if (!FOWHelper.IsVisibleThroughFOW(npc.transform.position)) continue;

                        if (cursor.IsOnCurrentTile(npc.transform.position))
                        {
                            if (IsBlockedByWall(npc.transform.position)) continue;
                            onTile.Add(npc);
                        }
                    }
                }

                if (game.partyFollowers != null)
                {
                    foreach (var follower in game.partyFollowers)
                    {
                        if (follower == null || follower.gameObject == null) continue;
                        if (!follower.gameObject.activeInHierarchy) continue;
                        if (follower.isHidden) continue;
                        if (IsMobPerceptionGated(follower)) continue;
                        if (!FOWHelper.IsVisibleThroughFOW(follower.transform.position)) continue;

                        if (cursor.IsOnCurrentTile(follower.transform.position))
                        {
                            if (IsBlockedByWall(follower.transform.position)) continue;
                            onTile.Add(follower);
                        }
                    }
                }

                if (game.party != null)
                {
                    foreach (var pc in game.party)
                    {
                        if (pc == null || pc.gameObject == null) continue;
                        if (!pc.gameObject.activeInHierarchy) continue;

                        if (cursor.IsOnCurrentTile(pc.transform.position))
                        {
                            onTile.Add(pc);
                        }
                    }
                }
            }

            return onTile;
        }

        public List<PC> FindPCs()
        {
            var result = new List<PC>();
            var mobs = FindMobs();
            foreach (var mob in mobs)
            {
                if (mob is PC && mob.mobState != Mob.MobState.DEAD)
                    result.Add(mob as PC);
            }
            return result;
        }

        /// <summary>
        /// True when a visible, player-interactable object sits on the tile at
        /// <paramref name="worldPos"/>. Mirrors the visibility / perception / interaction
        /// filters in <see cref="FindInteractables"/> but matches against an arbitrary
        /// position (not the cursor's current node), and deliberately omits the
        /// IsBlockedByWall check — the point is to reach obstacle tiles that have no walkable
        /// node. Used by "cursor stops at walls" mode to still step onto containers/doors.
        /// </summary>
        public bool HasInteractableAt(Vector3 worldPos)
        {
            FOWHelper.UpdateActivationTracking();

            foreach (var interactable in InteractableNexus.interactables)
            {
                if (interactable == null) continue;
                if (interactable.isPC) continue;
                if (!FOWHelper.PassesScannerGate(interactable)) continue;
                if (!NavigationManager.HasInteractionSurface(interactable)) continue;

                Vector3 p = interactable.transform.position;
                if (Mathf.Abs(p.x - worldPos.x) <= GridCursorState.TileMatchRadius &&
                    Mathf.Abs(p.z - worldPos.z) <= GridCursorState.TileMatchRadius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds every live destructible object (TargetableObject with curHP &gt; 0) on the
        /// cursor tile, deduped, so cover without an InteractableNexus is still a valid
        /// free-aim target. Names are resolved from the object's nexus when it has one, else
        /// its cleaned GameObject name.
        ///
        /// This used to be a bare physics overlap resolving only the collider and its
        /// parents, which is the weakest of the three lookups vanilla uses: props routinely
        /// put the collider on a child or sibling and point at the real Targetable through a
        /// RaycastPropagate, so the parent walk found nothing and free aim reported "no
        /// target" on a perfectly shootable object. FreeAimHelper queries the game's own
        /// registry (Game.targetableObjects) first and follows RaycastPropagate on the
        /// overlap, matching what combat already did.
        /// </summary>
        public List<Targetable> FindDestructibles(out List<string> names)
        {
            var targets = new List<Targetable>();
            names = new List<string>();

            foreach (var obj in FreeAimHelper.FindDestructiblesAt(cursor.CursorPosition, GridCursorState.TileMatchRadius))
            {
                targets.Add(obj);
                names.Add(ResolveDestructibleName(obj));
            }

            return targets;
        }

        private string ResolveDestructibleName(TargetableObject obj)
        {
            if (obj == null) return "object";

            string name = null;
            var nexus = obj.GetComponent<InteractableNexus>();
            if (nexus == null) nexus = obj.GetComponentInParent<InteractableNexus>();
            if (nexus != null)
                name = ObjectNames.OfObject(nexus);

            if (string.IsNullOrEmpty(name))
                name = FreeAimHelper.PrettifyPropName(obj.gameObject.name);

            // A contact-detonating prop (propane tank) is shot like any other destructible,
            // but the blast also catches anyone standing next to it — worth flagging when
            // the user is choosing a target.
            if (FreeAimHelper.IsContactExplosive(obj))
                name += ", explosive";

            return name;
        }

        // True when the mob has an InteractableNexus that's still perception-gated
        // (e.g. Dr. Larsen masquerading as a corpse — only revealed once the
        // party's perception roll passes). FOWHelper.IsPerceptionGated returns
        // false for nexuses without a perception challenge, so this is a no-op
        // for ordinary enemies/NPCs.
        private static bool IsMobPerceptionGated(Mob mob)
        {
            if (mob == null || mob.gameObject == null) return false;
            var nexus = mob.GetComponent<InteractableNexus>();
            if (nexus == null) return false;
            return FOWHelper.IsPerceptionGated(nexus);
        }

        /// <summary>
        /// Checks if the target position is on the other side of a wall from the cursor,
        /// using the pathfinding grid's neighbor connectivity. If the object is near the
        /// tile edge and there's no walkable neighbor in that direction, a wall blocks it.
        /// </summary>
        private bool IsBlockedByWall(Vector3 targetPos)
        {
            CombatAStarNode cursorNode = cursor.CurrentNode;
            if (cursorNode == null) return false;

            // Floor-embedded objects (hatches, grates, trapdoors) sit below the
            // walkable node's Y. A wall only separates things at floor height —
            // something below the floor can't be "behind a wall", so skip the
            // neighbor heuristic for those.
            if (targetPos.y < cursorNode.position.y - 0.5f) return false;

            float dx = targetPos.x - cursor.CursorPosition.x;
            float dz = targetPos.z - cursor.CursorPosition.z;

            // Threshold: if the object is beyond this distance from tile center
            // in a cardinal direction, check for a walkable neighbor that way.
            // Objects near tile edges in walled-off directions get rejected.
            float edgeThreshold = TileCoordinateSystem.SquareSize * 0.4f;

            bool blocked = false;

            if (dx > edgeThreshold)
            {
                // Object extends east — check for east neighbor
                if (GridNeighbours.InDirection(cursorNode, Vector3.right) == null)
                    blocked = true;
            }
            else if (dx < -edgeThreshold)
            {
                if (GridNeighbours.InDirection(cursorNode, Vector3.left) == null)
                    blocked = true;
            }

            if (dz > edgeThreshold)
            {
                // Object extends north — check for north neighbor
                if (GridNeighbours.InDirection(cursorNode, Vector3.forward) == null)
                    blocked = true;
            }
            else if (dz < -edgeThreshold)
            {
                if (GridNeighbours.InDirection(cursorNode, Vector3.back) == null)
                    blocked = true;
            }

            return blocked;
        }
    }
}
