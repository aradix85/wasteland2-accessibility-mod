using System;
using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;
using Object = UnityEngine.Object;

namespace Wasteland2AccessibilityMod
{
    /// <summary>
    /// Categories for filtering interactable objects
    /// </summary>
    public enum InteractableCategory
    {
        All, // All interactables
        Party, // Party members (PCs)
        Characters, // NPCs (friendly and hostile)
        Containers, // Lootable containers, lockers, etc.
        Objects, // Doors, switches, computers, etc.
        Exits, // Map exits and area transitions (SceneLoad)
        Examine, // Examinable/perception objects (descriptions, clues)
        Loot, // Ground items and loot piles
        Misc // Everything else (teleporters, dig spots, etc.)
    }

    public static class NavigationManager
    {
        /// <summary>Something the scanner can stand on: an object or a person, or only a named place.</summary>
        private sealed class ScanItem
        {
            public InteractableNexus Nexus;
            public Vector3 Place;
            public string Label;

            public bool IsPlace => Label != null;
        }

        private enum Group
        {
            All,
            People,
            Things,
            WaysAndPlaces,
            CoverAndLabels
        }

        private static readonly string[] GroupNames =
        {
            CommonTexts.All, ExplorationTexts.People, ExplorationTexts.Things, ExplorationTexts.ExitsAndPlaces,
            ExplorationTexts.CoverAndLabels
        };

        private static readonly string[] NothingInGroup =
        {
            ExplorationTexts.NothingInSight, ExplorationTexts.NobodyInSight, ExplorationTexts.NothingInSight,
            ExplorationTexts.NoExitsOrPlacesKnown,
            ExplorationTexts.NoCoverInSightAnd
        };

        private static readonly List<ScanItem> items = new List<ScanItem>();
        private static Group group = Group.All;
        private static int index = -1;

        // What was found last. It stays, also when another group is chosen.
        private static ScanItem found;

        /// <summary>The object or person found last, or null.</summary>
        public static InteractableNexus SelectedInteractable => found == null ? null : found.Nexus;

        /// <summary>Where the place, label or cover found last is; null when something else was.</summary>
        public static Vector3? SelectedPointPosition => found != null && found.IsPlace ? found.Place : (Vector3?)null;

        public static string SelectedPointLabel => found == null ? null : found.Label;

        /// <summary>The scanner stands on something else now; the tile cursor goes along to its tile.</summary>
        public static event Action<Vector3> SelectionMoved;

        private static void MoveSelectionTo(Vector3 position)
        {
            if (SelectionMoved != null) SelectionMoved(position);
        }

        /// <summary>Another area: nothing found there yet.</summary>
        public static void Forget()
        {
            found = null;
            index = -1;
        }

        public static void SwitchCategory(int step)
        {
            if (!IsReady()) return;
            group = (Group)(((int)group + step + GroupNames.Length) % GroupNames.Length);
            index = -1;
            Scan();
            ScreenReaderManager.SpeakInterrupt(
                ExplorationTexts.GroupNameCountFound(GroupNames[(int)group], items.Count));
        }

        public static void Cycle(int step)
        {
            if (!IsReady()) return;
            Scan();
            if (items.Count == 0)
            {
                index = -1;
                ScreenReaderManager.SpeakInterrupt(NothingInGroup[(int)group]);
                return;
            }

            index += step;
            if (index < 0) index = items.Count - 1;
            else if (index >= items.Count) index = 0;

            ScanItem item = items[index];
            if (!item.IsPlace)
            {
                Select(item.Nexus);
                ScreenReaderManager.SpeakInterrupt(Describe(item.Nexus));
                return;
            }

            found = item;
            MoveSelectionTo(item.Place);
            Vector3 from = Rangers.Selected().transform.position;
            ScreenReaderManager.SpeakInterrupt(item.Label + ", " +
                                               TileCoordinateSystem.GetDistanceText(from, item.Place) + ", " +
                                               DirectionHelper.GetDirectionDescription(from, item.Place));
        }

        private static bool IsReady()
        {
            if (FOWHelper.IsFOWReady()) return true;
            ScreenReaderManager.SpeakInterrupt(ExplorationTexts.StillLoadingTryAgain);
            return false;
        }

        /// <summary>"Gun crate, labelled mine, 3 tiles, north", seen from the selected ranger.</summary>
        public static string Describe(InteractableNexus nexus)
        {
            Vector3 from = Rangers.Selected().transform.position;

            // Labels belong to the place, not the object, and to the tile it stands on itself: that is where
            // the cursor lands and where the player wrote the label. GetNexusPosition is where the ranger
            // stands to use it, often another tile.
            string label = LocationLabels.Get(nexus.transform.position);
            return ExplorationTexts.ThingAt(ObjectNames.Of(nexus),
                string.IsNullOrEmpty(label) ? string.Empty : ExplorationTexts.Labelled(label),
                TileCoordinateSystem.GetDistanceText(from, nexus.InstigatePoint),
                DirectionHelper.GetDirectionDescription(from, nexus.InstigatePoint));
        }

        public static float DistanceTo(InteractableNexus nexus)
        {
            return Vector3.Distance(Rangers.Selected().transform.position, nexus.InstigatePoint);
        }

        /// <summary>Puts the scanner on something, with the tile cursor and the game's own highlight.</summary>
        public static void Select(InteractableNexus nexus)
        {
            var input = MonoBehaviourSingleton<InputManager>.GetInstance();
            if (input.selectedInteractable != null && input.selectedInteractable.GetHighlight() != null)
                input.selectedInteractable.GetHighlight().CursorOut();

            input.selectedInteractable = nexus;
            if (nexus.GetHighlight() != null) nexus.GetHighlight().CursorOver();

            found = new ScanItem { Nexus = nexus };
            MoveSelectionTo(nexus.transform.position);
        }

        /// <summary>The chosen group, nearest first, and the party itself after everyone else.</summary>
        private static void Scan()
        {
            items.Clear();
            Vector3 from = Rangers.Selected().transform.position;

            if (group == Group.CoverAndLabels)
            {
                AddLabelPoints();
                AddCoverPoints();
            }
            else
            {
                if (group == Group.WaysAndPlaces) AddPlacePoints();
                foreach (InteractableNexus nexus in GetAllVisibleInteractables())
                {
                    if (group != Group.All && GroupOf(nexus) != group) continue;
                    items.Add(new ScanItem { Nexus = nexus, Place = nexus.InstigatePoint });
                }
            }

            items.Sort((a, b) =>
            {
                int party = IsRanger(a).CompareTo(IsRanger(b));
                return party != 0 ? party : Vector3.Distance(a.Place, from).CompareTo(Vector3.Distance(b.Place, from));
            });
        }

        private static bool IsRanger(ScanItem item)
        {
            return !item.IsPlace && GetPrimaryCategory(item.Nexus) == InteractableCategory.Party;
        }

        private static Group GroupOf(InteractableNexus nexus)
        {
            switch (GetPrimaryCategory(nexus))
            {
                case InteractableCategory.Party:
                case InteractableCategory.Characters:
                    return Group.People;
                case InteractableCategory.Exits:
                    return Group.WaysAndPlaces;
                default:
                    return Group.Things;
            }
        }

        /// <summary>
        /// Every tile the player has labelled in this scene. Deliberately not fog-gated:
        /// a label is the player's own note about a place they have already been, so hiding
        /// it behind fog of war would defeat the point of writing it down.
        /// </summary>
        private static void AddLabelPoints()
        {
            foreach (var labelled in LocationLabels.GetForCurrentScene())
                items.Add(new ScanItem { Place = labelled.Position, Label = labelled.Text });
        }

        private static void AddPlacePoints()
        {
            foreach (MinimapPointOfInterest place in Places.Known())
                items.Add(new ScanItem { Place = place.transform.position, Label = Places.NameOf(place) });
        }

        /// <summary>
        /// Short / tall cover the player can currently see through the fog, from the Cover
        /// components in the scene.
        /// </summary>
        private static void AddCoverPoints()
        {
            var covers = Object.FindObjectsOfType<Cover>();
            foreach (var cover in covers)
            {
                if (cover == null || cover.gameObject == null) continue;
                if (!cover.gameObject.activeInHierarchy) continue;
                if (cover.type == Cover.CoverType.Destroyed) continue;

                Vector3 pos = cover.transform.position;
                if (!FOWHelper.IsVisibleThroughFOW(pos)) continue;

                string label = cover.type == Cover.CoverType.Tall ? CommonTexts.TallCover : CommonTexts.ShortCover;
                items.Add(new ScanItem { Place = pos, Label = label });
            }
        }

        /// <summary>
        /// True if the nexus exposes something the player can actually target, ruling out
        /// invisible scripting trigger volumes (e.g. AZ4_HiddenBoyTrigger) that register an
        /// InteractableNexus — complete with an enabled Highlight — but offer no interaction.
        /// A real target trips at least one of: it's an InteractableObject (objects, containers,
        /// doors, switches), it has an examine SkillObject, it backs a mob (characters), or it
        /// reports an available interaction such as Poked (map exits / skill interactions).
        /// Verified against [TileTrace] logs: the trigger matches none of these; Harvey's Cart,
        /// RedSkorpionPoster, the WorldLoadGlobe exit, and NPCs each match at least one.
        /// </summary>
        /// <summary>
        /// True once a lootable container has been opened and emptied, so it should drop
        /// off the scanner — otherwise looted containers (the start-area diggables are the
        /// worst case) pile up with no way to tell which still hold loot. The game's own
        /// InteractableInventoryObject.empty getter reports this (the loot locker exists
        /// and Count == 0). Ranger lockers and any container that accepts items are left
        /// in: they stay useful as storage even when empty.
        /// </summary>
        private static bool IsLootedEmptyContainer(InteractableNexus nexus)
        {
            var invObj = nexus.drama as InteractableInventoryObject;
            if (invObj == null) invObj = nexus.GetComponent<InteractableInventoryObject>();
            if (invObj == null) return false;
            if (invObj.isRangerLocker || invObj.willAcceptItems) return false;
            if (!MonoBehaviourSingleton<LootLockerManager>.HasInstance()) return false;
            return invObj.empty;
        }

        /// <summary>
        /// True once a trap-only interactable (land mine, laser tripwire) has been disarmed
        /// or has already gone off, so it should drop off the scanner the same way a looted
        /// container does — a defused mine is scenery, and leaving it in makes the live ones
        /// harder to pick out.
        ///
        /// InteractableObject.isDemolitionsTrapped (state flag 5) is the game's own armed
        /// flag: DisarmedDemolitions() clears it and disables the Demolitions/BoobyTrap
        /// components, and both LandMine and IO_LaserTripwire gate their whole behaviour on
        /// it (LandMine.Event_ASI_examine reports "The land mine has been disarmed" when it
        /// is false). isExploded covers a trap that was triggered rather than defused.
        ///
        /// Deliberately limited to these two types. Other booby-trapped objects — the AZ3
        /// Interceptor's car bomb, trapped chests, the CA1 armory door — still have a
        /// container, door, or quest interaction left once the trap is gone, so they stay.
        /// </summary>
        private static bool IsDefusedTrap(InteractableNexus nexus)
        {
            var obj = nexus.drama as InteractableObject;
            if (obj == null) obj = nexus.GetComponent<InteractableObject>();
            if (obj == null) return false;
            if (!(obj is LandMine) && !(obj is IO_LaserTripwire)) return false;
            return !obj.isDemolitionsTrapped || obj.isExploded;
        }

        public static bool HasInteractionSurface(InteractableNexus nexus)
        {
            if (nexus.drama is InteractableObject) return true;
            if (nexus.skobExamine != null) return true;
            if (nexus.isMob) return true;

            var interactions = nexus.GetAllowedInteractions();
            if (interactions != null)
            {
                foreach (var kvp in interactions)
                {
                    if (kvp.Value == 1) return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Every scanner-visible interactable right now — all categories plus party
        /// members — unsorted, applying the same visibility / FOW / perception /
        /// interaction-surface / looted-container / defused-trap filters the cycling
        /// scanner uses.
        /// Callers order it themselves (e.g. the tile cursor sorts by distance from the
        /// cursor rather than from the player). Ignores the current category filter on
        /// purpose: this is the "what's around me" scan, not the cycling view.
        /// </summary>
        public static List<InteractableNexus> GetAllVisibleInteractables()
        {
            var result = new List<InteractableNexus>();
            FOWHelper.UpdateActivationTracking();

            AddPartyNexuses(result);

            foreach (var nexus in InteractableNexus.interactables)
            {
                if (nexus == null) continue;
                if (nexus.transform == null) continue;
                if (!FOWHelper.PassesScannerGate(nexus)) continue;
                if (!HasInteractionSurface(nexus)) continue;
                if (IsLootedEmptyContainer(nexus)) continue;
                if (IsDefusedTrap(nexus)) continue;
                result.Add(nexus);
            }

            return result;
        }

        /// <summary>
        /// The single category an interactable belongs to for cueing, chosen by priority
        /// so an item that could match several lands in one bucket. Party (PCs) is reported
        /// as-is so callers can skip it; everything that matches no named subcategory falls
        /// through to Misc (the generic bucket). Mirrors how the cycling scanner classifies.
        /// </summary>
        public static InteractableCategory GetPrimaryCategory(InteractableNexus nexus)
        {
            if (nexus == null) return InteractableCategory.Misc;
            if (MatchesCategory(nexus, InteractableCategory.Party)) return InteractableCategory.Party;
            if (MatchesCategory(nexus, InteractableCategory.Characters)) return InteractableCategory.Characters;
            if (MatchesCategory(nexus, InteractableCategory.Containers)) return InteractableCategory.Containers;
            if (MatchesCategory(nexus, InteractableCategory.Exits)) return InteractableCategory.Exits;
            if (MatchesCategory(nexus, InteractableCategory.Objects)) return InteractableCategory.Objects;
            if (MatchesCategory(nexus, InteractableCategory.Examine)) return InteractableCategory.Examine;
            if (MatchesCategory(nexus, InteractableCategory.Loot)) return InteractableCategory.Loot;
            return InteractableCategory.Misc;
        }

        /// <summary>
        /// World position used for distance / direction to an interactable. Prefers the
        /// instigate point (where the ranger stands to use it); falls back to the transform.
        /// </summary>
        public static Vector3 GetNexusPosition(InteractableNexus nexus)
        {
            if (nexus == null) return Vector3.zero;
            Vector3 p = nexus.InstigatePoint;
            if (p == Vector3.zero && nexus.transform != null) return nexus.transform.position;
            return p;
        }

        /// <summary>
        /// Appends the active party PCs and party followers (as their InteractableNexus)
        /// to <paramref name="target"/>. They aren't in InteractableNexus.interactables
        /// while conscious, so both the cycling list and the radius scan pull them here.
        /// </summary>
        private static void AddPartyNexuses(List<InteractableNexus> target)
        {
            if (!MonoBehaviourSingleton<Game>.HasInstance()) return;
            var game = MonoBehaviourSingleton<Game>.GetInstance();

            // Add party PCs
            if (game.party != null)
            {
                foreach (var pc in game.party)
                {
                    if (pc == null || pc.gameObject == null) continue;
                    if (!pc.gameObject.activeInHierarchy) continue;

                    var nexus = pc.gameObject.GetComponent<InteractableNexus>();
                    if (nexus == null)
                    {
                        // Try to find it on a child or via Drama
                        var drama = pc.gameObject.GetComponent<Drama>();
                        if (drama != null)
                        {
                            nexus = drama.GetComponent<InteractableNexus>();
                        }
                    }

                    if (nexus != null)
                    {
                        target.Add(nexus);
                    }
                }
            }

            // Add party followers (CNPCs like Angela Deth)
            if (game.partyFollowers != null)
            {
                foreach (var follower in game.partyFollowers)
                {
                    if (follower == null || follower.gameObject == null) continue;
                    if (!follower.gameObject.activeInHierarchy) continue;

                    var nexus = follower.gameObject.GetComponent<InteractableNexus>();
                    if (nexus == null)
                    {
                        var drama = follower.gameObject.GetComponent<Drama>();
                        if (drama != null)
                        {
                            nexus = drama.GetComponent<InteractableNexus>();
                        }
                    }

                    if (nexus != null)
                    {
                        target.Add(nexus);
                    }
                }
            }
        }

        private static bool MatchesCategory(InteractableNexus nexus, InteractableCategory category)
        {
            if (category == InteractableCategory.All) return true;

            // Get the Drama component for type checking
            Drama drama = nexus.drama;

            switch (category)
            {
                case InteractableCategory.Party:
                    return nexus.isPC;

                case InteractableCategory.Characters:
                    // NPCs (not PCs) - characters you can talk to or fight
                    if (drama != null)
                    {
                        Mob mob = drama.GetMob();
                        if (mob != null && mob is NPC) return true;
                    }

                    return false;

                case InteractableCategory.Containers:
                    // Categorize as Container if it's an InteractableInventoryObject that
                    // is either pokeable (unlocked) or locked (needs safecrack/pickLock/etc).
                    InteractableInventoryObject invObj = drama as InteractableInventoryObject;
                    if (invObj == null)
                        invObj = nexus.GetComponent<InteractableInventoryObject>();
                    if (invObj == null) return false;
                    var cInteractions = invObj.GetAllowedInteractions();
                    if (cInteractions == null) return false;
                    // Unlocked container with loot
                    if (cInteractions.ContainsKey("Poked") && cInteractions["Poked"] == 1)
                        return true;
                    // Locked container — has skill interactions (value 1 = available,
                    // -1 = not prodded but present). Either means it's interactable.
                    foreach (var kvp in cInteractions)
                    {
                        if (kvp.Key == "Poked") continue;
                        if (kvp.Value != 0) return true;
                    }

                    return false;

                case InteractableCategory.Objects:
                    // Doors, switches, computers, etc. - InteractableObjects that aren't containers or exits
                    if (drama != null)
                    {
                        // Exclude SceneLoad (exits)
                        if (drama is SceneLoad) return false;

                        // Must be an InteractableObject but NOT a lootable container and NOT a character
                        if (drama is InteractableObject && !MatchesCategory(nexus, InteractableCategory.Containers))
                        {
                            Mob mob = drama.GetMob();
                            if (mob == null) return true; // No mob = object
                        }
                    }

                    // Check component directly
                    var io = nexus.GetComponent<InteractableObject>();
                    if (io != null && !MatchesCategory(nexus, InteractableCategory.Containers))
                    {
                        if (drama == null || drama.GetMob() == null) return true;
                    }

                    return false;

                case InteractableCategory.Exits:
                    // Map exits and area transitions
                    if (drama != null && drama is SceneLoad) return true;
                    // Also check component directly
                    if (nexus.GetComponent<SceneLoad>() != null) return true;
                    // Check for WorldMapExitEncounter
                    if (drama != null && drama.GetType().Name.Contains("WorldMapExit")) return true;
                    // Check object name patterns for exits
                    string exitName = nexus.name.ToLowerInvariant();
                    if (exitName.Contains("exit") || exitName.Contains("sceneload") ||
                        exitName.Contains("worldmap") || exitName.Contains("leave"))
                        return true;
                    return false;

                case InteractableCategory.Examine:
                    // Examinable objects - perception checks, descriptions, clues
                    // These typically only have a "Descriptor" or "perception" interaction
                    if (drama != null)
                    {
                        // Check if it's primarily an examine/descriptor object
                        var interactions = drama.GetAllowedInteractions();
                        if (interactions != null)
                        {
                            bool hasDescriptor = interactions.ContainsKey("Descriptor") &&
                                                 interactions["Descriptor"] == 1;
                            bool hasPerception = interactions.ContainsKey("perception") &&
                                                 interactions["perception"] == 1;

                            // If it has descriptor/perception but isn't a container, NPC, or usable object
                            if (hasDescriptor || hasPerception)
                            {
                                // Make sure it's not already covered by other categories
                                bool isLootableContainer = MatchesCategory(nexus, InteractableCategory.Containers);
                                if (!isLootableContainer &&
                                    !(drama is InteractableObject) &&
                                    drama.GetMob() == null)
                                {
                                    return true;
                                }

                                // Also include InteractableObjects that only have descriptor interaction
                                // or locked containers where Poked is unavailable
                                if (drama is InteractableObject &&
                                    (!interactions.ContainsKey("Poked") || interactions["Poked"] != 1))
                                {
                                    return true;
                                }
                            }
                        }

                        // Also check by type name for common examine patterns
                        string typeName = drama.GetType().Name.ToLowerInvariant();
                        if (typeName.Contains("examine") || typeName.Contains("descriptor") ||
                            typeName.Contains("clue") || typeName.Contains("perception"))
                            return true;
                    }

                    // Objects with SkillObject_Examine that aren't lootable containers
                    if (nexus.skobExamine != null && !MatchesCategory(nexus, InteractableCategory.Containers))
                        return true;
                    // Check object name patterns
                    string examName = nexus.name.ToLowerInvariant();
                    if (examName.Contains("examine") || examName.Contains("descriptor") ||
                        examName.Contains("clue") || examName.Contains("perception"))
                        return true;
                    return false;

                case InteractableCategory.Loot:
                    // Ground items - typically have "Loot" or "Item" in name, or are GroundItemDrama
                    string lootName = nexus.name.ToLowerInvariant();
                    if (lootName.Contains("loot") || lootName.Contains("grounditem") || lootName.Contains("drop"))
                        return true;
                    // Check if it's a ground item drama
                    if (drama != null && drama.GetType().Name.Contains("GroundItem"))
                        return true;
                    return false;

                case InteractableCategory.Misc:
                    // Miscellaneous - anything that doesn't fit other categories
                    // This includes: teleporters, dig spots, shrines, special objects, etc.
                    // Check if it matches any OTHER specific category - if so, exclude it
                    if (MatchesCategory(nexus, InteractableCategory.Party)) return false;
                    if (MatchesCategory(nexus, InteractableCategory.Characters)) return false;
                    if (MatchesCategory(nexus, InteractableCategory.Containers)) return false;
                    if (MatchesCategory(nexus, InteractableCategory.Objects)) return false;
                    if (MatchesCategory(nexus, InteractableCategory.Exits)) return false;
                    if (MatchesCategory(nexus, InteractableCategory.Examine)) return false;
                    if (MatchesCategory(nexus, InteractableCategory.Loot)) return false;
                    // Doesn't match any specific category - it's misc
                    return true;

                default:
                    return true;
            }
        }

        internal static string BuildPickupLootName(PickupItem pickup)
        {
            if (pickup == null || pickup.items == null) return null;

            int distinctShown = 0;
            int extraStacks = 0;
            var parts = new List<string>();
            foreach (ItemInstance item in pickup.items)
            {
                if (item == null || item.template == null) continue;
                string raw = item.template.displayName;
                if (string.IsNullOrEmpty(raw)) continue;
                string clean = UITextExtractor.CleanText(raw);
                if (string.IsNullOrEmpty(clean)) continue;

                if (distinctShown < 3)
                {
                    parts.Add(item.quantity > 1 ? $"{item.quantity} {clean}" : clean);
                    distinctShown++;
                }
                else
                {
                    extraStacks++;
                }
            }

            if (parts.Count == 0)
            {
                return pickup.items.Count > 0 ? ExplorationTexts.LootPile : ExplorationTexts.EmptyLootPile;
            }

            string body = string.Join(", ", parts.ToArray());
            if (extraStacks > 0) body += ExplorationTexts.More(extraStacks);
            return ExplorationTexts.Loot(body);
        }
    }
}
