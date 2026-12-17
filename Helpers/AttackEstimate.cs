using UnityEngine;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.Helpers
{
    /// <summary>
    /// Hit chance, critical chance and damage of a PC's attack on a target, from the
    /// Fan-Made Patch's AttackData calculation - the one AttackInfoTooltip shows and the
    /// attack itself uses. GetChanceToHit, GetChanceToCriticalHit and the old
    /// CalculateDamage still exist in the patch but are marked obsolete there. Firing mode and special attack are read from the PC and weapon,
    /// so set those before asking.
    /// </summary>
    public struct AttackEstimate
    {
        public int Hit;
        public int Crit;
        public int MinDamage;
        public int MaxDamage;

        public static AttackEstimate For(PC pc, Targetable target)
        {
            AttackData data = pc.GetAttackData(target);
            Targetable.DamageMitigation mitigation;
            var estimate = new AttackEstimate
            {
                Hit = Mathf.Clamp(pc.CalculateChanceToHitTarget(data), 0, 100),
                Crit = Mathf.Clamp(pc.CalculateChanceToCriticalHitTarget(data), 0, 100),
                // Last: the damage calculation adds situations to the data.
                MinDamage = pc.CalculateDamage(data, out mitigation, false, Mob.DamageCalc.MIN_DAMAGE_ONLY),
                MaxDamage = pc.CalculateDamage(data, out mitigation, false, Mob.DamageCalc.MAX_DAMAGE_ONLY)
            };
            ObjectPool.Release(data);
            return estimate;
        }

        /// <summary>"65% hit, 10% crit"; the critical chance is left out when it is zero.</summary>
        public string Chances
        {
            get { return FightTexts.HitCrit(Hit, Crit); }
        }

        /// <summary>"12 to 18 damage", before a critical hit and after the target's armor.</summary>
        public string Damage
        {
            get
            {
                return FightTexts.Damage(MinDamage == MaxDamage
                    ? MinDamage.ToString()
                    : FightTexts.MinDamageToMaxDamage(MinDamage, MaxDamage));
            }
        }
    }
}
