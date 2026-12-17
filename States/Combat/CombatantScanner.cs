using System.Collections.Generic;
using UnityEngine;
using Wasteland2AccessibilityMod.Helpers;
using Wasteland2AccessibilityMod.Texts;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>
    /// Page Up and Page Down in a fight: everyone in it, or only enemies or allies, or the cover
    /// nearby, each nearest first from whoever has the turn. The tile cursor goes along.
    /// </summary>
    public class CombatantScanner
    {
        private const int All = 0, Enemies = 1, Allies = 2, CoverSpots = 3;

        private static readonly string[] CategoryNames =
            { CommonTexts.All, FightTexts.Enemies, FightTexts.Allies, CommonTexts.Cover };

        // Cover further away than this does not matter this turn, and a big map is full of it.
        private const float CoverRange = 50 * TileCoordinateSystem.SquareSize;

        private readonly CombatState cursor;
        private readonly List<Mob> mobs = new List<Mob>();
        private readonly List<Cover> covers = new List<Cover>();
        private int category = All;
        private int index = -1;

        public CombatantScanner(CombatState cursor)
        {
            this.cursor = cursor;
        }

        private int Count => category == CoverSpots ? covers.Count : mobs.Count;

        private Vector3 Origin
        {
            get
            {
                Mob actor = CombatFacts.CurrentActor();
                return actor != null ? actor.transform.position : cursor.CursorPosition;
            }
        }

        public void Reset()
        {
            mobs.Clear();
            covers.Clear();
            category = All;
            index = -1;
        }

        public void SwitchCategory(int step)
        {
            category = (category + step + CategoryNames.Length) % CategoryNames.Length;
            index = -1;
            Build();
            ScreenReaderManager.SpeakInterrupt(FightTexts.CategoryNameCountFound(CategoryNames[category], Count));
        }

        public void Cycle(int step)
        {
            Build();
            if (Count == 0)
            {
                index = -1;
                ScreenReaderManager.SpeakInterrupt(FightTexts.NoFound(CategoryNames[category].ToLowerInvariant()));
                return;
            }

            index += step;
            if (index < 0) index = Count - 1;
            else if (index >= Count) index = 0;
            string found = category == CoverSpots ? Describe(covers[index], Origin) : Describe(mobs[index]);

            // The cursor goes along, so that Enter and walking are about what was found.
            if (category == CoverSpots) cursor.MoveTo(covers[index]);
            else cursor.MoveTo(mobs[index]);
            ScreenReaderManager.SpeakInterrupt(found);
        }

        public void JumpToSelected()
        {
            if (!CheckSelection()) return;
            if (category == CoverSpots) cursor.JumpTo(covers[index]);
            else JumpTo(mobs[index]);
        }

        public void JumpTo(Mob mob)
        {
            cursor.MoveTo(mob);
            ScreenReaderManager.SpeakInterrupt(Describe(mob));
        }

        public void AnnounceDistanceToSelected()
        {
            if (!CheckSelection()) return;
            if (category == CoverSpots)
                ScreenReaderManager.SpeakInterrupt(Describe(covers[index], cursor.CursorPosition));
            else cursor.AnnounceDistanceTo(mobs[index]);
        }

        private bool CheckSelection()
        {
            string trouble = null;
            if (index < 0 || index >= Count)
                trouble = category == CoverSpots ? FightTexts.NoCoverSelected : FightTexts.NoCombatantSelected;
            else if (category != CoverSpots && (mobs[index] == null || mobs[index].mobState == Mob.MobState.DEAD))
                trouble = FightTexts.SelectedCombatantNoLongerValid;

            if (trouble != null) ScreenReaderManager.SpeakInterrupt(trouble);
            return trouble == null;
        }

        private void Build()
        {
            Vector3 origin = Origin;
            if (category == CoverSpots)
            {
                covers.Clear();
                foreach (Cover cover in Object.FindObjectsOfType<Cover>())
                {
                    if (cover.type != Cover.CoverType.Destroyed &&
                        Vector3.Distance(origin, cover.transform.position) <= CoverRange &&
                        FOWHelper.IsVisibleThroughFOW(cover.transform.position))
                        covers.Add(cover);
                }

                covers.Sort((a, b) => Nearer(origin, a, b));
                return;
            }

            mobs.Clear();
            foreach (Mob mob in CombatFacts.InTheFight(origin))
            {
                bool enemy = mob.HatesParty();
                if (category == Enemies && !enemy) continue;
                if (category == Allies && enemy && !(mob is PC)) continue;
                mobs.Add(mob);
            }

            // The party itself after everyone else, as outside a fight.
            List<Mob> rangers = mobs.FindAll(mob => mob is PC);
            mobs.RemoveAll(mob => mob is PC);
            mobs.AddRange(rangers);
        }

        private static int Nearer(Vector3 origin, Component a, Component b)
        {
            return Vector3.Distance(origin, a.transform.position)
                .CompareTo(Vector3.Distance(origin, b.transform.position));
        }

        private string Place => CommonTexts.IndexOfCount(index, Count);

        private string Describe(Mob mob)
        {
            var parts = new List<string> { ObjectNames.OfMob(mob), CombatFacts.Side(mob) };
            parts.AddRange(CombatFacts.Condition(mob));

            Mob actor = CombatFacts.CurrentActor();
            if (actor != null && actor != mob)
            {
                parts.Add(CombatFacts.WhereFrom(actor, mob));

                string range = CombatFacts.WeaponRange(actor,
                    Vector3.Distance(actor.transform.position, mob.transform.position));
                if (!string.IsNullOrEmpty(range)) parts.Add(range);
            }

            parts.Add(Place);
            return string.Join(", ", parts.ToArray());
        }

        private string Describe(Cover cover, Vector3 from)
        {
            Vector3 to = cover.transform.position;
            return FightTexts.CoverAt(
                cover.type == Cover.CoverType.Tall ? CommonTexts.TallCover : CommonTexts.ShortCover,
                CombatFacts.TilesAndDirection(
                    TileCoordinateSystem.GetGridId(from), from, TileCoordinateSystem.GetGridId(to), to), Place);
        }
    }
}
