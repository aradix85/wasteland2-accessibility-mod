using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Patches;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    using Tiles = Dictionary<Vector3, CombatAStarNode>;

    /// <summary>
    /// Z: the party walks past everything it can reach and was not near yet. What comes into view is named
    /// in passing; it stops where there is something to decide: an enemy, someone who calls out, something
    /// noticed, someone hurt. The game lets a ranger notice things only from close by, and shows nothing that the fog
    /// still covers, so whoever only walks to what is known misses things. It says what was found and
    /// what is shut off, and never that there is more to find.
    /// </summary>
    public class AreaSearch
    {
        private const float SecondsBetweenLooks = 0.3f;

        // Walked as near to a tile as it goes: something stands on it, or the fog never clears there.
        private const float NearEnough = TileCoordinateSystem.SquareSize * 1.5f;
        private const float SecondsBeforeGivingUp = 2f;

        // The rangers walk beside and behind each other, so a path needs this much room on both sides.
        private const float PartyWidth = 4f;

        // Between two floors, so that a floor above is not searched from below.
        private const float SameFloor = 2.5f;
        private const int Floors = 6;

        private readonly SearchProgress<Vector3> progress = new SearchProgress<Vector3>();
        private readonly HashSet<InteractableNexus> known = new HashSet<InteractableNexus>();
        private readonly Dictionary<PC, float> health = new Dictionary<PC, float>();
        private readonly List<Danger> dangers = new List<Danger>();
        private readonly HashSet<Danger> inTheWay = new HashSet<Danger>();

        private readonly List<InteractableNexus> finds = new List<InteractableNexus>();
        private readonly HashSet<GameObject> heard = new HashSet<GameObject>();

        private class Danger
        {
            public Vector3 Place;
            public float Radius;
            public InteractableNexus Trap;
        }

        // New with every area entered and every game loaded.
        private FOWSystem area;
        private bool running;
        private bool stopAfterCall;
        private int stoppedInFrame;
        private float lastLook;
        private float standingSince;
        private Vector3 target;

        public AreaSearch()
        {
            SkillObject_Examine_ChallengeObject_Patch.Noticed += OnNoticed;
            BubbleTextInfo_EmitToTextWindow_Patch.Called += OnCalled;
        }

        public void Toggle()
        {
            if (stoppedInFrame == Time.frameCount) return;

            PC scout = Scout();
            if (scout == null || !MonoBehaviourSingleton<InputManager>.GetInstance().isPartyGrouped)
            {
                ScreenReaderManager.SpeakInterrupt(ExplorationTexts.SearchingTakesTheWholeParty);
                return;
            }

            TacticalPauseManager.ForceResumeIfPaused();
            progress.Retry();
            finds.RemoveAll(nexus => nexus == null);
            known.UnionWith(NavigationManager.GetAllVisibleInteractables());
            health.Clear();
            foreach (PC pc in MonoBehaviourSingleton<Game>.GetInstance().party) health[pc] = pc.curHP;
            FindDangers();

            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.Searching);
            running = true;
            stopAfterCall = false;
            GoOn(scout);
        }

        /// <summary>Without a word: a fight, a conversation or a screen took over, and speaks for itself.</summary>
        public void Interrupt()
        {
            if (running) PartyWalk.Stop();
            running = false;
        }

        /// <summary>Every frame while the party can walk. What it passes counts as searched without a search too.</summary>
        public void Tick()
        {
            // An area that is still being loaded has no fog yet.
            if (FOWSystem.instance == null) return;
            if (area != FOWSystem.instance)
            {
                area = FOWSystem.instance;
                progress.Forget();
                finds.Clear();
                known.Clear();
                heard.Clear();
                running = false;
            }

            if (running && KeyPressed())
            {
                stoppedInFrame = Time.frameCount;
                Stop(ExplorationTexts.SearchStopped);
            }

            float since = Time.unscaledTime - lastLook;
            if (since < SecondsBetweenLooks) return;
            lastLook = Time.unscaledTime;

            // Another list had the keys for a while.
            if (since > SecondsBetweenLooks * 4) Interrupt();

            PC scout = Scout();
            if (scout == null || !FOWHelper.IsFOWReady()) return;
            MarkAround(scout);
            if (!running) return;

            PartyStopMonitor.SuppressNextStop();
            if (stopAfterCall)
            {
                // The words themselves were said first.
                Stop(ExplorationTexts.SearchStopped);
                return;
            }

            if (StopForHurt() || StopForEnemies()) return;

            if (PartyWalk.IsWalking(scout)) standingSince = Time.time;
            bool arrived = Vector3.Distance(scout.transform.position, CombatGrid.Area[target].position) < NearEnough;
            if (arrived || Time.time - standingSince > SecondsBeforeGivingUp) progress.Mark(target);
            if (progress.IsSearched(target)) GoOn(scout);
        }

        /// <summary>Whoever notices most: nobody else sees what this ranger does not.</summary>
        private static PC Scout()
        {
            PC best = null;
            foreach (PC pc in MonoBehaviourSingleton<Game>.GetInstance().party)
            {
                if (pc.healthState != PC.HealthState.Healthy) continue;
                if (best == null || pc.pcStats.GetPerceptionRadius() > best.pcStats.GetPerceptionRadius()) best = pc;
            }

            return best;
        }

        private void GoOn(PC scout)
        {
            Tiles tiles = CombatGrid.Area;
            Vector3 from, next;
            if (TryTileOf(tiles, scout.transform.position, out from) &&
                progress.TryNext(from, id => Neighbours(tiles[id]), id => CanReach(scout, tiles[id].position),
                    out next))
            {
                target = next;
                standingSince = Time.time;
                PartyWalk.To(tiles[next].position);
                return;
            }

            Stop(Finished(scout, tiles));
        }

        private void Stop(string why)
        {
            running = false;
            PartyWalk.Stop();
            PartyStopMonitor.SuppressNextStop();
            ScreenReaderManager.Speak(why);
        }

        private string Finished(PC scout, Tiles tiles)
        {
            var shut = new List<string>();
            foreach (Danger danger in inTheWay)
            {
                shut.Add(ExplorationTexts.Past(danger.Trap != null
                    ? NavigationManager.Describe(danger.Trap)
                    : ExplorationTexts.APassageThatLeadsElsewhere(
                        TileCoordinateSystem.GetDistanceText(scout.transform.position, danger.Place),
                        DirectionHelper.GetDirectionDescription(scout.transform.position, danger.Place))));
            }

            foreach (Vector3 id in progress.Closed)
            {
                string obstacle = Reachability.Obstacle(scout, tiles[id].position);
                if (obstacle != null && !shut.Contains(obstacle)) shut.Add(obstacle);
            }

            string found = string.Join(", ",
                Tally.Of(finds.FindAll(nexus => nexus != null).ConvertAll(ObjectNames.Of)).ToArray());
            finds.Clear();
            return ExplorationTexts.SearchedEverythingWithinReach(
                found.Length > 0 ? ExplorationTexts.Found(found) : string.Empty,
                shut.Count > 0 ? ExplorationTexts.NotSearched(string.Join("; ", shut.ToArray())) : string.Empty);
        }

        // ----- What the party passes -----

        private void MarkAround(PC scout)
        {
            Tiles tiles = CombatGrid.Area;
            Vector3 at = scout.transform.position;
            float range = scout.pcStats.GetPerceptionRadius();
            int steps = Mathf.CeilToInt(range / TileCoordinateSystem.SquareSize);
            Vector3 middle = TileCoordinateSystem.GetGridId(at);
            for (int x = -steps; x <= steps; x++)
            {
                for (int z = -steps; z <= steps; z++)
                {
                    for (int floor = 0; floor < Floors; floor++)
                    {
                        CombatAStarNode tile;
                        if (tiles.TryGetValue(new Vector3(middle.x + x, floor, middle.z + z), out tile) &&
                            Mathf.Abs(tile.position.y - at.y) < SameFloor &&
                            Vector3.Distance(tile.position, at) <= range &&
                            FOWSystem.instance.IsExplored(tile.position))
                            progress.Mark(tile.id);
                    }
                }
            }
        }

        private static bool TryTileOf(Tiles tiles, Vector3 at, out Vector3 id)
        {
            float nearest = float.MaxValue;
            id = Vector3.zero;
            Vector3 middle = TileCoordinateSystem.GetGridId(at);
            for (int x = -2; x <= 2; x++)
            {
                for (int z = -2; z <= 2; z++)
                {
                    for (int floor = 0; floor < Floors; floor++)
                    {
                        CombatAStarNode tile;
                        if (!tiles.TryGetValue(new Vector3(middle.x + x, floor, middle.z + z), out tile)) continue;
                        float distance = Vector3.Distance(tile.position, at);
                        if (distance >= nearest) continue;
                        nearest = distance;
                        id = tile.id;
                    }
                }
            }

            return nearest < float.MaxValue;
        }

        private static IEnumerable<Vector3> Neighbours(CombatAStarNode tile)
        {
            foreach (CombatAStarNode neighbour in tile.neighbors)
            {
                if (neighbour != null) yield return neighbour.id;
            }

            if (tile.linkedNeighbor != null) yield return tile.linkedNeighbor.id;
        }

        // ----- Where not to go -----

        /// <summary>Mines and tripwires the party knows of, and spots that move whoever steps there elsewhere.</summary>
        private void FindDangers()
        {
            dangers.Clear();
            inTheWay.Clear();
            foreach (InteractableNexus nexus in known)
            {
                var trap = nexus.drama as InteractableObject;
                if ((trap is LandMine || trap is IO_LaserTripwire) && trap.isDemolitionsTrapped && !trap.isExploded)
                {
                    dangers.Add(new Danger
                    {
                        Place = trap.transform.position, Radius = trap.radiusProximityTrigger, Trap = nexus
                    });
                }
            }

            foreach (TeleportTrigger spot in Object.FindObjectsOfType<TeleportTrigger>())
            {
                Bounds bounds = spot.GetComponent<Collider>().bounds;
                dangers.Add(new Danger { Place = bounds.center, Radius = bounds.extents.magnitude });
            }
        }

        private bool CanReach(PC scout, Vector3 place)
        {
            if (!PathReachabilityHelper.Probe(scout, place).Complete) return false;
            if (dangers.Count == 0) return true;

            var path = new NavMeshPath();
            scout.navMeshAgent.CalculatePath(place, path);
            Vector3[] corners = path.corners;
            foreach (Danger danger in dangers)
            {
                for (int i = 1; i < corners.Length; i++)
                {
                    Vector3 along = corners[i] - corners[i - 1];
                    float part = Mathf.Clamp01(Vector3.Dot(danger.Place - corners[i - 1], along) / along.sqrMagnitude);
                    if (Vector3.Distance(corners[i - 1] + along * part, danger.Place) >=
                        danger.Radius + PartyWidth) continue;
                    inTheWay.Add(danger);
                    return false;
                }
            }

            return true;
        }

        // ----- What ends it -----

        private bool StopForHurt()
        {
            foreach (PC pc in MonoBehaviourSingleton<Game>.GetInstance().party)
            {
                float before;
                if (!health.TryGetValue(pc, out before) || pc.curHP >= before) continue;
                Stop(ExplorationTexts.SearchStoppedCondition(Rangers.Condition(pc)));
                return true;
            }

            return false;
        }

        private bool StopForEnemies()
        {
            InteractableNexus enemy = null;
            foreach (InteractableNexus nexus in NavigationManager.GetAllVisibleInteractables())
            {
                if (nexus.isPC || !known.Add(nexus)) continue;
                finds.Add(nexus);
                Mob mob = nexus.drama != null ? nexus.drama.GetMob() : null;
                if (mob != null && mob.HatesParty()) enemy = nexus;
                else ScreenReaderManager.Speak(NavigationManager.Describe(nexus));
            }

            if (enemy == null) return false;

            NavigationManager.Select(enemy);
            Stop(ExplorationTexts.SearchStoppedHostile(NavigationManager.Describe(enemy)));
            return true;
        }

        /// <summary>A warning, a threat or a plea. The same person again is no reason to stop twice.</summary>
        private void OnCalled(GameObject who)
        {
            if (!running || who == null || who.GetComponent<Mob>() == null || who.GetComponent<PC>() != null) return;
            if (heard.Add(who)) stopAfterCall = true;
        }

        private void OnNoticed(InteractableNexus nexus)
        {
            if (!running) return;
            known.Add(nexus);
            finds.Add(nexus);
            NavigationManager.Select(nexus);
            Stop(ExplorationTexts.SearchStopped);
        }

        /// <summary>Any key but those held to silence the screen reader or to read with it.</summary>
        private static bool KeyPressed()
        {
            return Input.anyKeyDown &&
                   !Input.GetKeyDown(KeyCode.LeftControl) && !Input.GetKeyDown(KeyCode.RightControl) &&
                   !Input.GetKeyDown(KeyCode.LeftShift) && !Input.GetKeyDown(KeyCode.RightShift) &&
                   !Input.GetKeyDown(KeyCode.LeftAlt) && !Input.GetKeyDown(KeyCode.RightAlt) &&
                   !Input.GetKeyDown(KeyCode.CapsLock) && !Input.GetKeyDown(KeyCode.Insert);
        }
    }
}
