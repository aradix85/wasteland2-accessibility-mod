using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Attacking from the exploration cursor: a creature, an object, the ground, or with a blast.</summary>
    public class ExplorationAim
    {
        private readonly MapCursorState cursor;
        private readonly TileContents contents;
        private readonly ChoiceMenu choices;
        private readonly TileConfirmation wastedShot = new TileConfirmation();
        private readonly TileConfirmation friendlyFire = new TileConfirmation();

        public ExplorationAim(MapCursorState cursor, TileContents contents, ChoiceMenu choices)
        {
            this.cursor = cursor;
            this.contents = contents;
            this.choices = choices;
        }

        public static bool IsAiming
        {
            get
            {
                string active = UseASIManager.GetActiveASIName();
                return active == "attack" || active == "aoeattack" || active == "coneattack";
            }
        }

        public void ForgetConfirmations()
        {
            wastedShot.Reset();
            friendlyFire.Reset();
        }

        public void Cancel()
        {
            // An area weapon leaves the game aiming with a projected sphere, which goes too.
            if (UseASIManager.GetActiveASIName() == "aoeattack") AoeAimHelper.ClearAiming();
            else UseASIManager.SetActiveASIName(null);
            ForgetConfirmations();
            ScreenReaderManager.SpeakInterrupt("Free aim cancelled");
        }

        private void ChooseTarget(List<Targetable> targets, List<string> names)
        {
            choices.Clear();
            for (int i = 0; i < targets.Count; i++)
            {
                Targetable target = targets[i];
                choices.Add(names[i], () => PerformFreeAimAttack(target, ResolveTargetableName(target)));
            }
            choices.Open("Choose target. " + choices.Current + ". " + targets.Count + " targets");
        }

        public void Attack()
        {
            try
            {
                // An AoE weapon aims at a position and never has a Targetable — the whole
                // target-lookup path below does not apply to it (Mob.CanAttack even rejects
                // RPG/Thrown outright, Mob.cs:1479). Split off before any of it runs.
                if (AoeAimHelper.IsAoeWeapon(Rangers.Selected()))
                {
                    PerformAoeAttack();
                    return;
                }

                // Collect every valid mob target on the tile (NPCs, enemies, animals)
                var mobTargets = new List<Targetable>();
                var mobNames = new List<string>();
                foreach (var mob in contents.FindMobs())
                {
                    if (mob is PC) continue;
                    if (mob.mobState == Mob.MobState.DEAD) continue;
                    mobTargets.Add(mob);
                    mobNames.Add(ObjectNames.OfMob(mob) ?? "Unknown");
                }

                // If there are mobs, prefer them over destructibles (matches prior behavior)
                if (mobTargets.Count >= 2)
                {
                    ChooseTarget(mobTargets, mobNames);
                    return;
                }
                if (mobTargets.Count == 1)
                {
                    PerformFreeAimAttack(mobTargets[0], mobNames[0]);
                    return;
                }

                // No mobs — fall back to destructible objects (cover, barrels, plants).
                // Use a physics overlap keyed on curHP > 0, the same way combat's
                // FindTargetableOnTile works, so pure combat cover that carries no
                // InteractableNexus is still targetable (and the shot hits the item
                // instead of falling through to an intentional ground miss).
                List<string> objNames;
                var objTargets = contents.FindDestructibles(out objNames);

                if (objTargets.Count >= 2)
                {
                    ChooseTarget(objTargets, objNames);
                    return;
                }
                if (objTargets.Count == 1)
                {
                    PerformFreeAimAttack(objTargets[0], objNames[0]);
                    return;
                }

                // Nothing carries a Targetable here. Vanilla still fires: with the attack
                // ASI active and no Targetable under the cursor it publishes an
                // intentional-miss attack at the aim position (InputManager.cs:3336), so
                // dead-ending on "No target" was a gap against vanilla.
                PerformPositionShot();
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[ExplorationAim] Error in Attack: " + ex.Message);
                ScreenReaderManager.SpeakInterrupt("Attack failed");
            }
        }

        /// <summary>
        /// Throws / fires an area weapon at the cursor tile. Blast contents are read back
        /// first, and a blast that would catch your own people warns and requires a second
        /// Enter on the same tile before it will go — a grenade landing on the party is the
        /// most expensive mistake available here, and there is no other way to see it coming.
        /// </summary>
        private void PerformAoeAttack()
        {
            PC pc = Rangers.Selected();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt("No ranger selected");
                return;
            }

            var summary = AoeAimHelper.SummarizeBlast(pc, cursor.CursorPosition);

            if (AoeAimHelper.HasFriendlyFire(summary) && !friendlyFire.Confirm(cursor.CursorPosition,
                    "Warning, blast would hit " + summary.DescribeFriendlyFire(ObjectNames.OfMob(pc)) +
                    ". Press Enter again to throw anyway, or Escape to cancel"))
                return;
            friendlyFire.Reset();

            string failureReason;
            if (!AoeAimHelper.Throw(pc, cursor.CursorPosition, out failureReason))
            {
                ScreenReaderManager.SpeakInterrupt(failureReason ?? "Attack failed");
                return;
            }

            string weapon = "area weapon";
            try
            {
                var template = pc.stats.GetWeaponTemplate();
                if (template != null)
                    weapon = UITextExtractor.CleanText(
                        Language.Localize(template.displayName, false, false, string.Empty));
            }
            catch (Exception ex) { MelonLogger.Warning("[ExplorationAim] AoE weapon name failed: " + ex.Message); }

            ScreenReaderManager.SpeakInterrupt(
                "Throwing " + weapon + ", " + summary.Describe(ObjectNames.OfMob(pc)));
            ModLog.Debug("[ExplorationAim] AoE attack at " + cursor.CursorPosition +
                         " radius=" + summary.Radius +
                         " hostiles=" + summary.Hostiles.Count +
                         " friendlies=" + summary.Friendlies.Count +
                         " self=" + summary.CatchesSelf);
        }

        /// <summary>
        /// Fires at the cursor position rather than at a target — vanilla's intentional
        /// miss (InputManager.cs:3336), which fires whenever the attack ASI is active and
        /// nothing targetable is under the cursor. Used when the tile holds no Targetable.
        ///
        /// A shot at cover that cannot be destroyed is pure waste, so that case warns and
        /// requires a second Enter on the same tile before it will fire — the user always
        /// hears the warning before the action is spent.
        /// </summary>
        private void PerformPositionShot()
        {
            PC pc = Rangers.Selected();
            if (pc == null)
            {
                ScreenReaderManager.SpeakInterrupt("No ranger selected");
                return;
            }

            ItemTemplate_Weapon weaponTemplate = pc.stats.GetWeaponTemplate();
            if (weaponTemplate == null)
            {
                ScreenReaderManager.SpeakInterrupt("No weapon equipped");
                return;
            }

            // A position shot is a ranged shot — a melee swing at empty ground does
            // nothing, and vanilla's intentional-miss path only fires bullets
            // (Mob.MissAttack, Mob.cs:2769, is gated on ItemTemplate_WeaponRanged).
            var rangedWeapon = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
            if (rangedWeapon == null)
            {
                ScreenReaderManager.SpeakInterrupt("No target on this tile");
                return;
            }
            if (rangedWeapon.IsJammed())
            {
                ScreenReaderManager.SpeakInterrupt("Weapon is jammed");
                return;
            }
            if (rangedWeapon.IsEmpty())
            {
                ScreenReaderManager.SpeakInterrupt("Out of ammo");
                return;
            }

            if (FreeAimHelper.HasIndestructibleCoverAt(cursor.CursorPosition, FreeAimHelper.TileOverlapRadius) &&
                !wastedShot.Confirm(cursor.CursorPosition,
                    "That cover can't be destroyed. Shooting it will waste a shot. " +
                    "Press Enter again to shoot anyway, or Escape to cancel"))
                return;
            wastedShot.Reset();

            var evt = ObjectPool.Get<EventInfo_CommandAttack>();
            evt.pc = pc;
            evt.target = null;
            evt.intentionalMiss = true;
            evt.aimDirection = cursor.CursorPosition;
            evt.meleeMoveToRange = false;
            MonoBehaviourSingleton<EventManager>.GetInstance().Publish(evt);

            string weapon = UITextExtractor.CleanText(
                Language.Localize(weaponTemplate.displayName, false, false, string.Empty));
            ScreenReaderManager.SpeakInterrupt("Shooting at ground with " + weapon);
            ModLog.Debug("[ExplorationAim] Position shot at " + cursor.CursorPosition);

            UseASIManager.SetActiveASIName(null);
        }

        private void PerformFreeAimAttack(Targetable target, string targetName)
        {
            try
            {
                if (target == null)
                {
                    ScreenReaderManager.SpeakInterrupt("No target");
                    return;
                }

                PC pc = Rangers.Selected();
                if (pc == null)
                {
                    ScreenReaderManager.SpeakInterrupt("No ranger selected");
                    return;
                }

                ItemTemplate_Weapon weaponTemplate = pc.stats.GetWeaponTemplate();
                if (weaponTemplate == null)
                {
                    ScreenReaderManager.SpeakInterrupt("No weapon equipped");
                    return;
                }

                var rangedWeapon = pc.pcStats.GetWeaponInstance() as ItemInstance_WeaponRanged;
                if (rangedWeapon != null && rangedWeapon.IsJammed())
                {
                    ScreenReaderManager.SpeakInterrupt("Weapon is jammed");
                    return;
                }
                if (rangedWeapon != null && rangedWeapon.IsEmpty())
                {
                    ScreenReaderManager.SpeakInterrupt("Out of ammo");
                    return;
                }

                // Mirror vanilla's gating in AIBehaviour_PC.OnAttack so we publish iff
                // vanilla would have executed the attack — including the melee
                // walk-and-attack fallback (FindAttackDestination, AIBehaviour_PC.cs:389).
                // For ranged, vanilla rejects silently if CanAttack fails at the current
                // position, so the previous LoS+range pre-check matches.
                bool isMelee = weaponTemplate is ItemTemplate_WeaponMelee;
                bool willMoveAndAttack = false;

                if (isMelee)
                {
                    bool canAttackHere = false;
                    try { canAttackHere = pc.CanAttack(target, true, false); }
                    catch (Exception ex) { MelonLogger.Warning($"[ExplorationAim] melee CanAttack check failed: {ex.Message}"); }

                    if (!canAttackHere)
                    {
                        bool isAttackable = false;
                        try { isAttackable = pc.IsAttackableTarget(target, false); }
                        catch (Exception ex) { MelonLogger.Warning($"[ExplorationAim] IsAttackableTarget check failed: {ex.Message}"); }

                        if (isAttackable && TryFindAttackDestination(pc, target))
                        {
                            willMoveAndAttack = true;
                        }
                        else
                        {
                            // Vanilla would silently reject. Diagnose for parity with the
                            // cursor messages in Highlight.cs:572-588.
                            bool sightBlocked = false;
                            try { sightBlocked = !pc.TargetVisible(target); }
                            catch (Exception ex) { MelonLogger.Warning($"[ExplorationAim] melee TargetVisible check failed: {ex.Message}"); }

                            if (sightBlocked)
                            {
                                ScreenReaderManager.SpeakInterrupt("No line of sight to " + targetName);
                            }
                            else
                            {
                                string distStr = TileCoordinateSystem.GetDistanceText(pc.transform.position, target.transform.position);
                                string rangeStr = TileCoordinateSystem.GetRangeText(pc.stats.GetAttackRange());
                                ScreenReaderManager.SpeakInterrupt(
                                    targetName + " is out of range. Distance " + distStr +
                                    ", weapon range " + rangeStr);
                            }
                            return;
                        }
                    }
                }
                else
                {
                    try
                    {
                        if (!pc.TargetVisible(target))
                        {
                            ScreenReaderManager.SpeakInterrupt("No line of sight to " + targetName);
                            return;
                        }
                    }
                    catch (Exception ex) { MelonLogger.Warning($"[ExplorationAim] ranged TargetVisible check failed: {ex.Message}"); }

                    float distance = Vector3.Distance(pc.transform.position, target.transform.position);
                    float additionalHitRange = 0f;
                    var targetMob = target as Mob;
                    if (targetMob != null)
                    {
                        try { additionalHitRange = targetMob.GetAdditionalHitRange(); }
                        catch (Exception ex) { MelonLogger.Warning($"[ExplorationAim] GetAdditionalHitRange failed: {ex.Message}"); }
                    }
                    float attackRange = pc.stats.GetAttackRange();
                    if (distance - additionalHitRange > attackRange)
                    {
                        string distStr = TileCoordinateSystem.GetDistanceText(pc.transform.position, target.transform.position);
                        string rangeStr = TileCoordinateSystem.GetRangeText(attackRange);
                        ScreenReaderManager.SpeakInterrupt(
                            targetName + " is out of range. Distance " + distStr +
                            ", weapon range " + rangeStr);
                        return;
                    }
                }

                // Set the InputManager's selected targetable
                var inputManager = MonoBehaviourSingleton<InputManager>.GetInstance();
                inputManager.selectedTargetable = target;

                // Publish attack command
                EventInfo_CommandAttack attackEvent = ObjectPool.Get<EventInfo_CommandAttack>();
                attackEvent.pc = pc;
                attackEvent.target = target;
                attackEvent.meleeMoveToRange = true;

                if (weaponTemplate is ItemTemplate_WeaponShotgun)
                {
                    attackEvent.coneAttack = true;
                    attackEvent.aimDirection = target.transform.position;
                    attackEvent.coneTargets = new Targetable[] { target };
                }

                MonoBehaviourSingleton<EventManager>.GetInstance().Publish(attackEvent);

                string weapon = UITextExtractor.CleanText(
                    Language.Localize(weaponTemplate.displayName, false, false, string.Empty));
                string modeInfo = "";
                if (rangedWeapon != null)
                    modeInfo = ", " + UITextExtractor.CleanText(Language.Localize(rangedWeapon.GetFiringModeInfo().DisplayName));

                // Include hit/crit chance in the attack announcement
                string chanceInfo = "";
                try
                {
                    chanceInfo = ", " + AttackEstimate.For(pc, target).Chances;
                }
                catch (Exception ex) { MelonLogger.Warning($"[ExplorationAim] attack hit/crit chance failed: {ex.Message}"); }

                string verb = willMoveAndAttack ? "Moving to attack " : "Attacking ";
                ScreenReaderManager.SpeakInterrupt(verb + targetName + " with " + weapon + modeInfo + chanceInfo);
                ModLog.Debug("[ExplorationAim] Attack command: " + verb + targetName + " with " + weapon + modeInfo + chanceInfo);

                // Clear attack ASI
                UseASIManager.SetActiveASIName(null);
            }
            catch (Exception ex)
            {
                MelonLogger.Error("[ExplorationAim] Error in PerformFreeAimAttack: " + ex.Message);
                ScreenReaderManager.SpeakInterrupt("Attack failed");
            }
        }

        // Mirrors AIBehaviour_PC.FindAttackDestination (AIBehaviour_PC.cs:389): walks
        // the navmesh path from the PC toward the target's nearest edge and reports
        // whether any corner yields a position from which CanAttack succeeds. Used to
        // decide whether vanilla's melee walk-and-attack fallback would fire.
        private static bool TryFindAttackDestination(PC pc, Targetable target)
        {
            try
            {
                if (pc == null || target == null || pc.navMeshAgent == null) return false;

                Vector3 sourcePosition = target.transform.position;
                if (target is TargetableObject)
                {
                    sourcePosition = (target as TargetableObject).GetNearestEdge(pc.transform.position);
                }

                NavMeshHit hit;
                if (!NavMesh.SamplePosition(sourcePosition, out hit, 5f, 1 << InputManager.navMeshLayerIndex_Default))
                    return false;

                NavMeshPath path = new NavMeshPath();
                pc.navMeshAgent.CalculatePath(hit.position, path);
                if (path.corners == null || path.corners.Length <= 0) return false;

                float backoff = pc.stats.GetAttackRange() * 0.75f;
                for (int i = 1; i < path.corners.Length; i++)
                {
                    Vector3 corner = path.corners[i];
                    Vector3 dir = (path.corners[i] - path.corners[i - 1]).normalized;
                    Vector3 position = corner - dir * backoff;
                    if (pc.CanAttack(target, position, false, false))
                        return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                // Don't let a pathing/navmesh failure read back as "can't reach" — surface it.
                MelonLogger.Warning($"[ExplorationAim] TryFindAttackDestination failed (reporting as unreachable): {ex.Message}");
                return false;
            }
        }

        private string ResolveTargetableName(Targetable target)
        {
            var mob = target as Mob;
            if (mob != null) return ObjectNames.OfMob(mob) ?? "Unknown";
            if (target != null && target.gameObject != null) return target.gameObject.name;
            return "target";
        }

    }
}
