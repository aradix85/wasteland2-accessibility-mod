using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>Sends the party, or who is selected, somewhere on foot, and stops them.</summary>
    public static class PartyWalk
    {
        public static void To(Vector3 place)
        {
            var input = MonoBehaviourSingleton<InputManager>.GetInstance();

            // The game's own Update is held back while the tile cursor is there, so activePCs goes stale,
            // and MoveInFormation fails on a ranger in it who is gone. Made anew as Update would.
            input.activePCs.Clear();
            foreach (Mob mob in input.selectedMobs)
            {
                if (mob != null && mob.asPartyPC != null) input.activePCs.Add(mob.asPartyPC);
            }

            if (input.activePCs.Count == 0) input.activePCs.Add(Rangers.Selected());

            input.MoveInFormation(input.formation, place, false, null, 0f, null, true);
        }

        /// <summary>True when someone was walking. Says nothing, and keeps the stop monitor quiet too.</summary>
        public static bool Stop()
        {
            bool anyone = false;
            foreach (PC pc in MonoBehaviourSingleton<Game>.GetInstance().party)
            {
                if (pc == null || !IsWalking(pc)) continue;
                pc.navMeshAgent.Stop();
                pc.navMeshAgent.ResetPath();
                anyone = true;
            }

            if (anyone) PartyStopMonitor.SuppressNextStop();
            return anyone;
        }

        public static bool IsWalking(PC pc)
        {
            NavMeshAgent agent = pc.navMeshAgent;
            return agent != null && agent.enabled && (agent.hasPath || agent.pathPending);
        }
    }
}
