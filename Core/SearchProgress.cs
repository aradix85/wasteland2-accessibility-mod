using System;
using System.Collections.Generic;

namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>
    /// Which places of an area were searched, and which one to go to next. Knows places only by their
    /// name and their neighbours, and nothing of the game.
    /// </summary>
    public class SearchProgress<TPlace>
    {
        private readonly HashSet<TPlace> searched = new HashSet<TPlace>();
        private readonly HashSet<TPlace> closed = new HashSet<TPlace>();

        /// <summary>Where the last search could not go: the first places past whatever was in the way.</summary>
        public ICollection<TPlace> Closed => closed;

        public void Mark(TPlace place)
        {
            searched.Add(place);
        }

        public bool IsSearched(TPlace place)
        {
            return searched.Contains(place);
        }

        public void Forget()
        {
            searched.Clear();
            closed.Clear();
        }

        /// <summary>Try everything again that could not be reached: a door may be open by now.</summary>
        public void Retry()
        {
            closed.Clear();
        }

        /// <summary>
        /// The fewest steps away that was not searched and can be reached. What lies behind a place that
        /// cannot be reached is not tried, unless another way leads there.
        /// </summary>
        public bool TryNext(TPlace from, Func<TPlace, IEnumerable<TPlace>> neighbours, Predicate<TPlace> canReach,
            out TPlace next)
        {
            var seen = new HashSet<TPlace> { from };
            var waiting = new Queue<TPlace>();
            waiting.Enqueue(from);
            while (waiting.Count > 0)
            {
                next = waiting.Dequeue();
                if (closed.Contains(next)) continue;
                if (!searched.Contains(next))
                {
                    if (canReach(next)) return true;
                    closed.Add(next);
                    continue;
                }

                foreach (TPlace neighbour in neighbours(next))
                {
                    if (seen.Add(neighbour)) waiting.Enqueue(neighbour);
                }
            }

            next = default(TPlace);
            return false;
        }
    }
}
