using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>What the game knows about the fight, in the words used everywhere.</summary>
    public static class CombatFacts
    {
        private static readonly PrivateField<CombatManager, Mob> CurActor =
            new PrivateField<CombatManager, Mob>("curActor");

        /// <summary>Whose turn it is; null between turns.</summary>
        public static Mob CurrentActor()
        {
            return CurActor.Get(MonoBehaviourSingleton<CombatManager>.GetInstance());
        }

        public static string WeaponRange(Mob actor, float distance)
        {
            float pointBlank = actor.stats.GetPointBlankRange();
            float optimal = actor.stats.GetOptimalRange();
            float maxRange = actor.stats.GetAttackRange();

            if (maxRange <= 0) return null;

            if (distance <= pointBlank)
                return FightTexts.PointBlankRange;
            else if (distance <= optimal)
                return FightTexts.OptimalRange;
            else if (distance <= maxRange)
                return FightTexts.LongRange;
            else
                return FightTexts.OutOfRange;
        }

        /// <summary>party, hostile or friendly.</summary>
        public static string Side(Mob mob)
        {
            if (mob is PC) return CommonTexts.PartyInSentence;
            return mob.HatesParty() ? FightTexts.Hostile : FightTexts.Friendly;
        }

        /// <summary>Health in percent and everything unusual about how someone stands there.</summary>
        public static List<string> Condition(Mob mob)
        {
            var parts = new List<string>();
            float maxHP = mob.stats.GetMaxHP();
            if (maxHP > 0) parts.Add(FightTexts.Hp((mob.curHP / maxHP * 100f).ToString("F0")));
            parts.AddRange(Posture(mob, string.Empty));
            return parts;
        }

        /// <param name="coverPrefix">Said before the cover someone is in: "in " or nothing.</param>
        public static List<string> Posture(Mob mob, string coverPrefix)
        {
            var parts = new List<string>();
            if (mob.mobState == Mob.MobState.UNCONSCIOUS) parts.Add(FightTexts.Unconscious);
            if (mob.inCover)
                parts.Add(FightTexts.CoverPrefixTallCover(coverPrefix,
                    mob.coverType == Cover.CoverType.Tall
                        ? CommonTexts.TallCoverInSentence
                        : CommonTexts.ShortCoverInSentence));
            if (mob.isCrouching) parts.Add(CommonTexts.Crouching);
            if (mob.isHidden) parts.Add(CommonTexts.Hidden);
            return parts;
        }

        /// <summary>
        /// Everyone in the fight, the dead included. The game drops unconscious rangers from its own
        /// list, while they are the very ones to find and revive.
        /// </summary>
        public static List<Mob> Combatants()
        {
            var all = new List<Mob>();
            foreach (Mob mob in MonoBehaviourSingleton<CombatManager>.GetInstance().mobs)
            {
                if (mob != null && mob.gameObject != null) all.Add(mob);
            }

            foreach (PC pc in MonoBehaviourSingleton<Game>.GetInstance().party)
            {
                if (pc != null && pc.mobState == Mob.MobState.UNCONSCIOUS && pc.gameObject.activeInHierarchy &&
                    !all.Contains(pc))
                    all.Add(pc);
            }

            return all;
        }

        /// <summary>The combatants that count now, nearest to <paramref name="origin"/> first.</summary>
        public static List<Mob> InTheFight(Vector3 origin)
        {
            List<Mob> mobs = Combatants().FindAll(mob =>
            {
                if (!mob.gameObject.activeInHierarchy || mob.mobState == Mob.MobState.DEAD || mob.isHidden)
                    return false;

                // Someone scripted to join later is not in the fight yet. Whether the party sees them is
                // no reason to leave them out: that changes every frame, and the list would jump with it.
                var npc = mob as NPC;
                return npc == null || !npc.waitToJoinCombat;
            });
            mobs.Sort((a, b) => Vector3.Distance(origin, a.transform.position)
                .CompareTo(Vector3.Distance(origin, b.transform.position)));
            return mobs;
        }

        /// <summary>Where someone is, seen from someone else: "4 tiles north".</summary>
        public static string WhereFrom(Mob from, Mob to)
        {
            bool placed = from.currentSquare != null && to.currentSquare != null;
            return TilesAndDirection(
                placed ? from.currentSquare.id : TileCoordinateSystem.GetGridId(from.transform.position),
                from.transform.position,
                placed ? to.currentSquare.id : TileCoordinateSystem.GetGridId(to.transform.position),
                to.transform.position);
        }

        /// <summary>The distance in whole tiles and the direction, "4 tiles north".</summary>
        public static string TilesAndDirection(Vector3 fromId, Vector3 from, Vector3 toId, Vector3 to)
        {
            int tiles = Mathf.Max(Mathf.Abs((int)fromId.x - (int)toId.x), Mathf.Abs((int)fromId.z - (int)toId.z));
            return FightTexts.TilesTileTilesDirectionDescription(tiles,
                DirectionHelper.GetDirectionDescription(from, to));
        }
    }
}
