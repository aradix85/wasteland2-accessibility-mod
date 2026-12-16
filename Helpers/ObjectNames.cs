using System;
using System.Collections.Generic;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>What to call a creature or an object, with its state: open, closed, locked, destroyed.</summary>
    public static class ObjectNames
    {
        public static string OfMob(Mob mob)
        {
            if (mob == null) return null;

            if (mob.template != null && !string.IsNullOrEmpty(mob.template.displayName))
            {
                return UITextExtractor.CleanText(
                    Language.Localize(mob.template.displayName, false, false, string.Empty));
            }

            string goName = mob.gameObject.name;
            if (!string.IsNullOrEmpty(goName))
            {
                return goName.Replace("_", " ").Replace("(Clone)", "").Trim();
            }

            return "Unknown creature";
        }

        public static string OfObject(InteractableNexus interactable)
        {
            if (interactable == null) return "Unknown";

            // "Unrevealed names" mode: surface the object for navigation but keep
            // its identity (and any open/locked state suffix) hidden until the
            // party genuinely discovers it. Mirrors NavigationManager.OfObject.
            if (FOWHelper.RevealMode == ScannerRevealMode.RevealUnnamed &&
                !FOWHelper.IsDiscoveredNormally(interactable))
                return "Unrevealed";

            // Try to get name from Drama
            if (interactable.drama != null)
            {
                var mob = interactable.drama.GetMob();
                if (mob != null)
                {
                    // Dead bodies are lootable via the nexus path. Live mobs come
                    // through FindMobsOnTile, so skip them here to avoid duplication.
                    if (mob is PC || mob is NPC)
                    {
                        if (mob.IsDead)
                        {
                            string deadName = OfMob(mob) ?? "corpse";
                            return deadName + ", dead";
                        }
                        return null;
                    }
                }

                // Orphaned PickupItem (post-reload corpse with no mob link) —
                // drama.name is the raw prefab name "PickUpItem(Clone)", so name
                // it by its loot. See NavigationManager.OfObject.
                var pickup = interactable.drama as PickupItem;
                if (pickup != null)
                {
                    string lootName = NavigationManager.BuildPickupLootName(pickup);
                    if (!string.IsNullOrEmpty(lootName)) return AppendState(lootName, interactable);
                }

                string dramaName = interactable.drama.name;
                if (!string.IsNullOrEmpty(dramaName))
                {
                    return AppendState(UITextExtractor.CleanText(dramaName), interactable);
                }
            }

            // Try SceneLoad (exits/doors)
            var sceneLoad = interactable.GetComponent<SceneLoad>();
            if (sceneLoad != null)
            {
                return "Exit";
            }

            // Try SkillObject_Examine
            if (interactable.skobExamine != null)
            {
                return AppendState("Examinable object", interactable);
            }

            // Fallback to GameObject name
            string goName = interactable.gameObject.name;
            if (!string.IsNullOrEmpty(goName))
            {
                goName = goName.Replace("_", " ").Replace("(Clone)", "").Trim();
                return AppendState(goName, interactable);
            }

            return AppendState("Object", interactable);
        }

        // Returns a comma-separated state suffix (without leading comma) such as
        // "open", "closed", "closed, locked", "destroyed", "exploded" — or null
        // when there's no relevant state to announce. "locked" is only included
        // once the player has actually examined the object — `isPerceived` is
        // true by default for objects with no perception challenge, so it would
        // leak the lock state before the player investigates.
        private static string GetInteractableState(InteractableNexus nexus)
        {
            if (nexus == null) return null;

            var io = nexus.GetComponent<InteractableObject>();
            if (io == null) io = nexus.drama as InteractableObject;

            bool isDoor = LooksLikeOpenableDoor(nexus, io);

            // Destroyed states win over open/closed — once a door is blown apart
            // there's no meaningful "open" state, you just walk through.
            if (io != null)
            {
                if (io.isExploded) return isDoor ? "destroyed" : "exploded";
                if (io.isBroken) return "destroyed";
            }

            var parts = new List<string>(2);

            if (isDoor)
                parts.Add(ResolveDoorOpen(nexus, io) ? "open" : "closed");

            if (io != null && io.isLocked && HasBeenExamined(nexus, io))
                parts.Add("locked");

            if (parts.Count == 0) return null;
            return string.Join(", ", parts.ToArray());
        }

        private static string AppendState(string baseName, InteractableNexus nexus)
        {
            string state = GetInteractableState(nexus);
            return string.IsNullOrEmpty(state) ? baseName : baseName + ", " + state;
        }

        // True once the player has triggered an examine on this object. Examine()
        // only sets `examined = true` after a successful perception check (or
        // immediately when difficulty is None *and* the examine action runs), so
        // this gates lock-state announcements on the player having investigated.
        private static bool HasBeenExamined(InteractableNexus nexus, InteractableObject io)
        {
            var skob = nexus != null ? nexus.skobExamine : null;
            if (skob == null && io != null) skob = io.GetComponent<SkillObject_Examine>();
            return skob != null && skob.examined;
        }

        public static bool LooksLikeOpenableDoor(InteractableNexus nexus, InteractableObject io)
        {
            if (nexus == null) return false;

            // Real Unity door components — definitive
            if (nexus.GetComponentInChildren<Door>() != null) return true;
            if (nexus.GetComponentInChildren<DoorClass>() != null) return true;
            if (nexus.GetComponentInChildren<Door_Slide>() != null) return true;
            if (nexus.GetComponentInChildren<Door_Swing>() != null) return true;

            // Name-based fallback for Simple_*_Door style InteractableObjects
            if (io is InteractableObject_WeakObstacle) return false;
            if (io is InteractableObject_WeakObstacle_Dynamic) return false;
            if (NameLooksLikeBlocker(nexus.gameObject.name)) return false;

            return IsDoor(nexus);
        }

        public static bool ResolveDoorOpen(InteractableNexus nexus, InteractableObject io)
        {
            var door = nexus.GetComponentInChildren<Door>();
            if (door != null) return door.IsOpen();

            var dc = nexus.GetComponentInChildren<DoorClass>();
            if (dc != null) return dc.IsOpen();

            var slide = nexus.GetComponentInChildren<Door_Slide>();
            if (slide != null) return slide.isActive;

            var swing = nexus.GetComponentInChildren<Door_Swing>();
            if (swing != null) return swing.isActive;

            return io != null && io.isActive;
        }

        public static bool IsDoor(Component c)
        {
            if (c == null) return false;

            if (c.GetComponentInChildren<Door>() != null
             || c.GetComponentInChildren<Door_Swing>() != null
             || c.GetComponentInChildren<Door_Slide>() != null
             || c.GetComponentInChildren<DoorClass>() != null)
                return true;

            // Many "Simple_*_Door" objects are generic InteractableObjects whose
            // door-ness is encoded only in their GameObject name and SoundPackage
            // class (e.g. SP_Simple_Double_Door). Fall back to those signals.
            if (NameLooksLikeDoor(c.name)) return true;

            var io = c.GetComponent<InteractableObject>();
            if (io != null && io.soundPackage != null && NameLooksLikeDoor(io.soundPackage.GetType().Name))
                return true;

            return false;
        }

        private static bool NameLooksLikeDoor(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Door", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Gate", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Names that look door-ish but are actually destructible obstacles
        // (e.g. AZ1_VineDoorBlocker). Open/closed is meaningless for these —
        // we only care about whether they're destroyed.
        private static bool NameLooksLikeBlocker(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Blocker", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Obstacle", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Vine", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
