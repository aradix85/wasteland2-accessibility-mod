using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Whether a ranger can walk to a place, and if not, what is in the way or leads there.</summary>
    public static class Reachability
    {
        // How far from a cut-off route to look for the shut door that cut it. A carved
        // doorway pushes the reachable frontier back by roughly the agent radius, and a
        // door's transform sits at its frame rather than the gap it fills, so the two can
        // be a couple of metres apart. Three tiles is enough slack for that without
        // reaching past the doorway into the next room.
        private const float DoorSearchRadius = TileCoordinateSystem.SquareSize * 3f;

        // How many teleporters to path-test when working out which one leads into a region
        // the party cannot walk to. Ordered nearest-destination-first, so the one that leads
        // there is normally the first or second tried; the cap keeps a level with many
        // portals from turning one keypress into a stall.
        private const int MaxTeleporterTests = 6;

        // "reachable" / "no route" / "behind Wooden Door, closed" / "nothing walkable
        // nearby" for the tile under the cursor, or null when there is no selected ranger
        // to walk there or the route could not be settled either way.
        //
        // The question is "can this ranger get to this thing", not "can one stand on this
        // exact tile" — the things worth pointing the cursor at sit on tiles you walk up
        // beside, not onto — so PathReachabilityHelper paths to the nearest walkable ground
        // within the game's own 3 m interact range of the tile. That makes this a different
        // question from GetLineOfSight above, which asks whether the tile can be *seen*,
        // and why the two can disagree on the same tile.
        public static string Describe(PC pc, Vector3 target)
        {
            if (pc == null) return null;

            PathProbe probe;
            probe = PathReachabilityHelper.Probe(pc, target);

            ModLog.Debug($"[Reachability] pos={target} "
                + $"approach={probe.ApproachFound} sampleOffset={probe.SampleOffset:F2} "
                + $"queried={probe.Queried} agentQuery={probe.UsedAgentQuery} status={probe.Status} "
                + $"corners={probe.CornerCount} hops={probe.Hops} frontierGap={probe.FrontierGap:F2} "
                + $"regionGap={probe.RegionGap:F2} separate={probe.SeparateRegion} "
                + $"complete={probe.Complete} inconclusive={probe.Inconclusive}");

            if (!probe.ApproachFound) return "nothing walkable nearby";

            // No query could be run at all (agent off the navmesh and the positional
            // fallback failed too). Say nothing rather than assert a route that was never
            // tested — a wrong "no route" is worse than a missing line.
            if (!probe.Queried) return null;

            // The route was still advancing when the hop budget ran out, so neither verdict
            // is earned. Same rule: say nothing rather than guess.
            if (probe.Inconclusive) return null;

            if (probe.Complete) return "reachable";

            return ObstacleOf(probe, target) ??
                (probe.SeparateRegion ? "separate area, no way there on foot" : "no route");
        }

        /// <summary>"behind Cell Door, closed, locked, at 42, 17" or "through Ladder, at 12, 8"; null when nothing known shuts it off.</summary>
        public static string Obstacle(PC pc, Vector3 target)
        {
            return ObstacleOf(PathReachabilityHelper.Probe(pc, target), target);
        }

        private static string ObstacleOf(PathProbe probe, Vector3 target)
        {
            // The route is cut. A partial path stops where it was cut, which for a shut door
            // is the doorway itself — and the backwards route stops on its far side, so a
            // door whose transform sits past the near face is caught there instead. Fall back
            // to the cursor's own tile for when the tile the user picked IS the blocked
            // doorway.
            InteractableNexus door = probe.HasFrontier ? FindClosedDoorNear(probe.Frontier) : null;
            if (door == null && probe.HasReverseFrontier) door = FindClosedDoorNear(probe.ReverseFrontier);
            if (door == null) door = FindClosedDoorNear(target);

            if (door != null)
            {
                // GetInteractableName already appends "closed" (and "locked" once the party
                // has examined it). The door's own coordinates follow so the cursor can be
                // walked straight to it — the whole reads "behind Cell Door, closed, locked,
                // at 42, 17". TileCoordinateSystem.GetGridId rather than a grid lookup:
                // doors sit in wall gaps that often have no walkable node of their own.
                string name = ObjectNames.OfObject(door);
                if (!string.IsNullOrEmpty(name))
                    return "behind " + name + ", at "
                        + GridCursorState.FormatGridCoords(TileCoordinateSystem.GetGridId(door.transform.position));
            }

            // Both ends of the break are far apart, so there is no obstacle between them to
            // name: the target is on a piece of navmesh that simply does not join this one.
            // The levels place their interiors and sub-areas well away from the exterior in
            // world space and connect them with a teleporter rather than ground, so the
            // useful answer is not "you can't get there" but "here is the way in".
            if (probe.SeparateRegion)
            {
                InteractableNexus portal = FindTeleporterInto(probe.Approach, probe.AreaMask);
                if (portal != null)
                {
                    string portalName = ObjectNames.OfObject(portal);
                    if (!string.IsNullOrEmpty(portalName))
                        return "through " + portalName + ", at "
                            + GridCursorState.FormatGridCoords(TileCoordinateSystem.GetGridId(portal.transform.position));
                }
            }

            return null;
        }

        /// <summary>
        /// The teleporter that lands the party in the same pocket of navmesh as
        /// <paramref name="approach"/>, or null when nothing found leads there.
        ///
        /// InteractableTeleporter.targetTransform is where DoTeleport warps the party to, so
        /// a teleporter leads into the target's region exactly when that transform can walk
        /// to the target. Candidates are tried nearest-destination-first and capped, because
        /// each test is a path query and this runs on a keypress.
        /// </summary>
        private static InteractableNexus FindTeleporterInto(Vector3 approach, int areaMask)
        {
            FOWHelper.UpdateActivationTracking();

            var candidates = new List<KeyValuePair<float, InteractableNexus>>();

            foreach (var nexus in InteractableNexus.interactables)
            {
                if (nexus == null) continue;
                if (nexus.isPC) continue;

                var teleporter = nexus.drama as InteractableTeleporter;
                if (teleporter == null) teleporter = nexus.GetComponent<InteractableTeleporter>();
                if (teleporter == null || teleporter.targetTransform == null) continue;

                // Same gate as everything else the cursor names, so an undiscovered way in
                // stays hidden under normal fog.
                if (!FOWHelper.PassesScannerGate(nexus)) continue;

                float d = Vector3.Distance(teleporter.targetTransform.position, approach);
                candidates.Add(new KeyValuePair<float, InteractableNexus>(d, nexus));
            }

            candidates.Sort((a, b) => a.Key.CompareTo(b.Key));

            ModLog.Debug($"[Reachability] teleporter candidates={candidates.Count}"
                + (candidates.Count > 0 ? $" nearestDest={candidates[0].Key:F1}m ({candidates[0].Value.name})" : ""));

            int tested = 0;
            foreach (var candidate in candidates)
            {
                if (tested++ >= MaxTeleporterTests) break;

                var teleporter = candidate.Value.drama as InteractableTeleporter;
                if (teleporter == null) teleporter = candidate.Value.GetComponent<InteractableTeleporter>();
                if (teleporter == null || teleporter.targetTransform == null) continue;

                if (PathReachabilityHelper.Connected(teleporter.targetTransform.position, approach, areaMask))
                    return candidate.Value;
            }

            return null;
        }

        /// <summary>
        /// Nearest shut door to <paramref name="point"/> within DoorSearchRadius,
        /// or null when there is none. Open, broken and blown-apart doors are skipped —
        /// you can walk through those, so they are never what is blocking a route.
        /// Undiscovered doors are skipped too (the same scanner gate everything else the
        /// cursor reports goes through), so a route blocked out in unexplored fog reads as
        /// a plain "no route" instead of naming a door the party has not found yet.
        /// </summary>
        private static InteractableNexus FindClosedDoorNear(Vector3 point)
        {
            FOWHelper.UpdateActivationTracking();

            InteractableNexus best = null;
            float bestSq = DoorSearchRadius * DoorSearchRadius;

            foreach (var nexus in InteractableNexus.interactables)
            {
                if (nexus == null) continue;
                if (nexus.isPC) continue;

                var io = nexus.GetComponent<InteractableObject>();
                if (io == null) io = nexus.drama as InteractableObject;

                if (!ObjectNames.LooksLikeOpenableDoor(nexus, io)) continue;
                if (io != null && (io.isExploded || io.isBroken)) continue;
                if (ObjectNames.ResolveDoorOpen(nexus, io)) continue;
                if (!FOWHelper.PassesScannerGate(nexus)) continue;

                Vector3 p = nexus.transform.position;
                float dx = p.x - point.x;
                float dy = p.y - point.y;
                float dz = p.z - point.z;
                float sq = dx * dx + dy * dy + dz * dz;
                if (sq < bestSq)
                {
                    bestSq = sq;
                    best = nexus;
                }
            }

            return best;
        }
    }
}
