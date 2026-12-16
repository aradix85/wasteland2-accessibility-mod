using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using UnityEngine;
using Wasteland2AccessibilityMod.Core;
using Wasteland2AccessibilityMod.Helpers;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The turn order, under T: who comes when, and how they are doing.</summary>
    public class InitiativeTracker
    {
        private static FieldInfo actQueueField;

        // A bomb has a turn but is no creature; it stands in the list as null.
        private readonly List<Mob> order = new List<Mob>();
        private readonly ListBrowser browser;

        public InitiativeTracker()
        {
            browser = new ListBrowser(() => order.Count, () => ScreenReaderManager.SpeakInterrupt(CurrentLine()));
        }

        public bool IsOpen { get; private set; }

        public Mob Selected => order[browser.Index];

        public void Open()
        {
            Build();
            if (order.Count == 0)
            {
                ScreenReaderManager.SpeakInterrupt("No initiative data available");
                return;
            }

            IsOpen = true;
            browser.Index = 0;
            ScreenReaderManager.SpeakInterrupt("Initiative order, " + order.Count + " combatants. " + CurrentLine());
        }

        public void Reset()
        {
            IsOpen = false;
            order.Clear();
        }

        public void Close()
        {
            Reset();
            ScreenReaderManager.SpeakInterrupt("Initiative closed");
        }

        public bool HandleKeys()
        {
            return browser.HandleKeys();
        }

        /// <summary>Those still to act this round in their order, then those who already did, then the bombs.</summary>
        private void Build()
        {
            order.Clear();
            var cm = MonoBehaviourSingleton<CombatManager>.GetInstance();
            if (actQueueField == null)
            {
                actQueueField = typeof(CombatManager).GetField("actQueue",
                    BindingFlags.NonPublic | BindingFlags.Instance);
            }

            AddTakingPart((List<Mob>)actQueueField.GetValue(cm));
            AddTakingPart(cm.mobs);
            foreach (var actor in cm.displayQueue)
            {
                if (actor != null && actor.name == "Bomb") order.Add(null);
            }
        }

        private void AddTakingPart(IEnumerable<Mob> mobs)
        {
            foreach (Mob mob in mobs)
            {
                if (mob == null || order.Contains(mob)) continue;
                if (mob.mobState == Mob.MobState.DEAD || mob.mobState == Mob.MobState.UNCONSCIOUS) continue;
                if (!IsActivelyInCombat(mob)) continue;

                // An enemy nobody has seen yet stays a surprise.
                if (mob is NPC && mob.HatesParty() &&
                    !MonoBehaviourSingleton<CombatManager>.GetInstance().IsTargetVisibleToFaction(mob, Faction.Ranger))
                    continue;

                order.Add(mob);
            }
        }

        // Filter for inclusion in the initiative list. Intentionally looser than CombatManager.UpdateDisplayQueue:
        // that method gates on NPC.HasEnemiesInCombat(), which just returns the cached `hostilesInCombat` field.
        // RefreshHostilesInCombat() only runs in NPC.StartCombat() and NPC.StartCombatTurn(), so mobs spawned
        // mid-combat with a not-yet-hostile faction (e.g. infected super flies whose template.faction is flipped
        // to Bad after a delay, mirroring AZ1_PCPodTransformation) cache hostilesInCombat=false until their first
        // turn — which is exactly why they were missing from the tracker until they acted. Membership in cm.mobs
        // is the real "in combat" signal, and the caller handles visibility.
        private static bool IsActivelyInCombat(Mob mob)
        {
            if (mob == null) return false;
            if (mob is PC) return true;

            var npc = mob as NPC;
            if (npc == null) return true;
            if (npc.waitToJoinCombat) return false;

            var ai = mob.GetActiveAI() as AIBehaviour_NPCCombat;
            if (ai != null && ai.doNothing) return false;

            return true;
        }

        private string CurrentLine()
        {
            string place = (browser.Index + 1) + ". ";
            Mob mob = Selected;
            if (mob == null) return place + "Bomb, explosive";

            bool acting = mob == CombatFacts.CurrentActor();
            var parts = new List<string> { place + ObjectNames.OfMob(mob) + (acting ? ", current turn" : "") };
            parts.Add(mob is NPC && mob.HatesParty() ? "hostile" : "friendly");

            float maxHP = mob.stats.GetMaxHP();
            if (maxHP > 0)
            {
                parts.Add(mob.curHP.ToString("F0") + " of " + maxHP.ToString("F0") + " HP, " +
                    (mob.curHP / maxHP * 100f).ToString("F0") + "%");
            }
            if (acting) parts.Add(mob.combatActionPointsRemaining + " AP remaining");
            parts.AddRange(CombatFacts.Posture(mob, "in "));
            return string.Join(", ", parts.ToArray());
        }
    }
}
