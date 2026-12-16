using System.Collections.Generic;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The fight at a glance: whose turn, who is left and where, and who is hurt.</summary>
    public static class CombatOverview
    {
        public static string Describe()
        {
            Mob actor = CombatFacts.CurrentActor();
            if (actor == null) return "Nobody's turn";

            var enemies = new List<string>();
            var others = new List<string>();
            foreach (Mob mob in CombatFacts.InTheFight(actor.transform.position))
            {
                if (mob is PC) continue;
                string one = ObjectNames.OfMob(mob) + ", " + string.Join(", ", CombatFacts.Condition(mob).ToArray()) +
                    (mob == actor ? string.Empty : ", " + CombatFacts.WhereFrom(actor, mob));
                (mob.HatesParty() ? enemies : others).Add(one);
            }

            var hurt = new List<string>();
            foreach (PC pc in MonoBehaviourSingleton<Game>.GetInstance().party)
            {
                if (pc.curHP < pc.stats.GetMaxHP() || pc.healthState != PC.HealthState.Healthy)
                    hurt.Add(Rangers.Condition(pc));
            }

            string text = ObjectNames.OfMob(actor) + "'s turn, " + actor.combatActionPointsRemaining + " AP. " +
                (enemies.Count == 1 ? "1 enemy" : enemies.Count + " enemies");
            if (enemies.Count > 0) text += ": " + string.Join("; ", enemies.ToArray());
            if (others.Count > 0) text += ". Friendly: " + string.Join("; ", others.ToArray());
            return text + (hurt.Count > 0 ? ". Hurt: " + string.Join("; ", hurt.ToArray()) : ". No ranger hurt");
        }
    }
}
