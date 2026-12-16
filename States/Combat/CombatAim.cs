using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Aiming with the cursor on your turn: at someone, at an object, at the ground, or with a blast.</summary>
    public class CombatAim
    {
        private readonly CombatState cursor;
        private readonly TileConfirmation wastedShot = new TileConfirmation();
        private readonly TileConfirmation friendlyFire = new TileConfirmation();

        public CombatAim(CombatState cursor)
        {
            this.cursor = cursor;
        }

        /// <summary>Who is aiming; null when nobody is.</summary>
        public PC User { get; private set; }

        public bool IsActive => User != null;

        public bool OnIndestructibleCover =>
            FreeAimHelper.HasIndestructibleCoverAt(cursor.CursorPosition, FreeAimHelper.TileOverlapRadius);

        public void Reset()
        {
            User = null;
            wastedShot.Reset();
            friendlyFire.Reset();
        }

        /// <summary>Rockets are fired, everything else with a blast is thrown.</summary>
        public static string Verb(PC pc, bool capitalized = false)
        {
            if (pc.stats.GetWeaponType() == WeaponType.RPG) return capitalized ? "Fire" : "fire";
            return capitalized ? "Throw" : "throw";
        }

        /// <param name="aimedAt">
        /// The mob the cursor is already sitting on, when free aim was entered from that
        /// mob's target menu rather than from the general action list. The aim point is
        /// then already where the blast would land, so the opening announcement reports
        /// what this throw would actually catch instead of asking for a target that has
        /// already been picked.
        /// </param>
        public void Enter(PC user, Mob aimedAt = null)
        {
            User = user;
            wastedShot.Reset();
            friendlyFire.Reset();

            if (AoeAimHelper.IsAoeWeapon(user))
            {
                string verb = Verb(user);

                if (aimedAt != null)
                {
                    // Out of range is reported rather than blocking: the aim point is still
                    // movable, so the user can pull the blast back to a tile they can reach.
                    string opening = AoeAimHelper.IsInThrowRange(user, cursor.CursorPosition)
                        ? AoeAimHelper.SummarizeBlast(user, cursor.CursorPosition).Describe(ObjectNames.OfMob(user))
                        : "out of " + (verb == "fire" ? "firing" : "throwing") + " range, blast radius "
                          + TileCoordinateSystem.GetRangeText(AoeAimHelper.GetBlastRadius(user));

                    ScreenReaderManager.SpeakInterrupt(
                        "Aiming at " + ObjectNames.OfMob(aimedAt) + ", " + opening +
                        ". Enter to " + verb + ", arrows to move the aim point, Escape to cancel");
                    return;
                }

                ScreenReaderManager.SpeakInterrupt(
                    "Area attack, blast radius " +
                    TileCoordinateSystem.GetRangeText(AoeAimHelper.GetBlastRadius(user)) +
                    ". Move cursor to the tile to hit and press Enter, or Escape to cancel");
                return;
            }

            ScreenReaderManager.SpeakInterrupt("Free aim. Move cursor to a target and press Enter to shoot, or Escape to cancel");
        }

        public void Cancel()
        {
            // An AoE aim may have left the game in aiming mode with a projected sphere.
            if (AoeAimHelper.IsAoeWeapon(User)) AoeAimHelper.ClearAiming();

            User = null;
            wastedShot.Reset();
            friendlyFire.Reset();
            ScreenReaderManager.SpeakInterrupt("Free aim cancelled");
        }

        public void Shoot()
        {
            if (User == null)
            {
                Cancel();
                return;
            }

            // An area weapon aims at a tile and has no Targetable — none of the target
            // resolution below applies (Mob.CanAttack rejects RPG/Thrown outright,
            // Mob.cs:1479, and the attack travels on EventInfo_CommandAreaAttack, not
            // EventInfo_CommandAttack). Split off before any of it runs.
            if (AoeAimHelper.IsAoeWeapon(User))
            {
                ExecuteAoeAttack();
                return;
            }

            try
            {
                // Check AP
                int attackAP = User.GetActionPointsToAttack();
                if (User.combatActionPointsRemaining < attackAP)
                {
                    ScreenReaderManager.SpeakInterrupt("Not enough AP");
                    return;
                }

                // Look for a targetable on the tile: mob, destructible object, or explosive
                Targetable target = FindTarget();

                // Validate range and line of sight before firing — the game rejects
                // these shots silently, so the user needs explicit feedback
                if (target != null)
                {
                    string tName = GetTargetableName(target);
                    float distance = Vector3.Distance(User.transform.position, target.transform.position);
                    float attackRange = User.stats.GetAttackRange();
                    if (distance > attackRange)
                    {
                        ScreenReaderManager.SpeakInterrupt(tName + " is out of range");
                        return;
                    }
                    try
                    {
                        if (!User.TargetVisible(target))
                        {
                            ScreenReaderManager.SpeakInterrupt("No line of sight to " + tName);
                            return;
                        }
                    }
                    catch (Exception ex) { MelonLogger.Warning($"[Combat] free-aim TargetVisible check failed: {ex.Message}"); }
                }

                // Nothing targetable on the tile. Vanilla still fires here — an intentional
                // miss at the aim position (InputManager.cs:3336) — so the shot stays
                // available; what changes is how much warning it comes with.
                //
                // Static scenery cover (P_CoverLow_* etc. — a Cover-layer collider with no
                // hitpoints) can't be destroyed, so the shot would burn AP for nothing.
                // Warn first and require a second Enter on the same tile to confirm, so the
                // user never spends the action without hearing that it's wasted.
                if (target == null && OnIndestructibleCover && !wastedShot.Confirm(cursor.CursorPosition,
                        "That cover can't be destroyed. Shooting it will waste " + attackAP +
                        " AP. Press Enter again to shoot anyway, or Escape to cancel"))
                    return;
                wastedShot.Reset();

                var inputManager = MonoBehaviourSingleton<InputManager>.GetInstance();
                inputManager.ClearSelectedSquare();

                var evt = ObjectPool.Get<EventInfo_CommandAttack>();
                evt.pc = User;
                evt.coneAttack = false;
                evt.specialAttack = false;
                evt.isAOESetup = false;

                if (target != null)
                {
                    evt.target = target;
                    evt.intentionalMiss = false;
                    string targetName = GetTargetableName(target);
                    ScreenReaderManager.SpeakInterrupt("Shooting at " + targetName);
                }
                else
                {
                    // Intentional miss - shoot at cursor position
                    evt.target = null;
                    evt.intentionalMiss = true;
                    evt.aimDirection = cursor.CursorPosition;
                    evt.meleeMoveToRange = false;
                    ScreenReaderManager.SpeakInterrupt("Shooting at ground");
                }

                MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);

                if (MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
                {
                    MonoBehaviourSingleton<CombatAStar>.GetInstance().ClearPath();
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Combat] Free aim error: {ex.Message}");
                ScreenReaderManager.SpeakInterrupt("Shot failed");
            }

            User = null;
        }

        /// <summary>
        /// Throws / fires an area weapon at the cursor tile. A blast that would catch your
        /// own people warns and requires a second Enter on the same tile before it goes —
        /// a grenade landing on the squad is the most expensive mistake available here, and
        /// AP spent on it is not refundable.
        /// </summary>
        private void ExecuteAoeAttack()
        {
            var summary = AoeAimHelper.SummarizeBlast(User, cursor.CursorPosition);

            if (AoeAimHelper.HasFriendlyFire(summary) && !friendlyFire.Confirm(cursor.CursorPosition,
                    "Warning, blast would hit " + summary.DescribeFriendlyFire(ObjectNames.OfMob(User)) +
                    ". Press Enter again to throw anyway, or Escape to cancel"))
                return;
            friendlyFire.Reset();

            string failureReason;
            if (!AoeAimHelper.Throw(User, cursor.CursorPosition, out failureReason))
            {
                // Leave free aim active so the user can move and retry rather than having to
                // reopen the menu after an out-of-range or wrong-turn rejection.
                ScreenReaderManager.SpeakInterrupt(failureReason ?? "Attack failed");
                return;
            }

            string weapon = "area weapon";
            try
            {
                var template = User.stats.GetWeaponTemplate();
                if (template != null)
                    weapon = UITextExtractor.CleanText(
                        Language.Localize(template.displayName, false, false, string.Empty));
            }
            catch (Exception ex) { MelonLogger.Warning($"[Combat] AoE weapon name failed: {ex.Message}"); }

            ScreenReaderManager.SpeakInterrupt(
                "Throwing " + weapon + ", " + summary.Describe(ObjectNames.OfMob(User)));
            ModLog.Debug($"[Combat] AoE attack at {cursor.CursorPosition} radius={summary.Radius} " +
                         $"hostiles={summary.Hostiles.Count} friendlies={summary.Friendlies.Count} self={summary.CatchesSelf}");

            if (MonoBehaviourSingleton<CombatManager>.GetInstance().inCombat)
                MonoBehaviourSingleton<CombatAStar>.GetInstance().ClearPath();

            User = null;
        }

        /// <summary>
        /// Finds any Targetable on the current cursor tile: alive mobs, destructible objects,
        /// or explosives. Returns null if nothing targetable is found.
        /// </summary>
        public Targetable FindTarget()
        {
            // First check for mobs (alive ones)
            Mob mob = cursor.FindAliveMob();
            if (mob != null) return mob;

            // Destructible cover / barrels / propane tanks. FreeAimHelper queries the game's
            // own registry (Game.targetableObjects — the exact list vanilla builds its attack
            // targets from, InputManager.cs:3917) before falling back to a physics overlap
            // that follows RaycastPropagate the way vanilla's attack ray does
            // (InputManager.cs:2029). Both matter: props routinely put the collider on a
            // child or sibling and point at the real Targetable indirectly, so a plain parent
            // walk finds nothing and free aim would fall through to a ground miss.
            var destructibles = FreeAimHelper.FindDestructiblesAt(cursor.CursorPosition, GridCursorState.TileMatchRadius);
            if (destructibles.Count > 0)
            {
                ModLog.Debug($"[Combat] free-aim target: {destructibles[0].name} hp={destructibles[0].curHP}");
                return destructibles[0];
            }

            ModLog.Debug($"[Combat] free-aim: no targetable at {cursor.CursorPosition} " +
                         $"(registry={(MonoBehaviourSingleton<Game>.HasInstance() && MonoBehaviourSingleton<Game>.GetInstance().targetableObjects != null ? MonoBehaviourSingleton<Game>.GetInstance().targetableObjects.Count : 0)} objects)");
            return null;
        }

        private static string GetTargetableName(Targetable target)
        {
            if (target == null) return null;

            var mob = target as Mob;
            if (mob != null) return ObjectNames.OfMob(mob);

            string goName = target.gameObject.name;
            if (!string.IsNullOrEmpty(goName))
                return goName.Replace("_", " ").Replace("(Clone)", "").Trim();

            return "Object";
        }
    }
}
