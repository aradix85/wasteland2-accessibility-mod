using System;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Core
{
    /// <summary>
    /// Steps through a list one entry per key press: Down and Up, optionally Right and Left
    /// as well, Home and End. Stepping past either end goes on at the other one, with the wrap
    /// cue. The list itself stays with its owner, so it may be rebuilt while it is open.
    /// </summary>
    public class ListBrowser
    {
        private readonly Func<int> count;
        private readonly Action announce;
        private readonly Action announceEmpty;
        private readonly bool sideways;

        public int Index { get; set; }

        public ListBrowser(Func<int> count, Action announce, bool sideways = true)
            : this(count, announce, () => { }, sideways)
        {
        }

        public ListBrowser(Func<int> count, Action announce, Action announceEmpty, bool sideways)
        {
            this.count = count;
            this.announce = announce;
            this.announceEmpty = announceEmpty;
            this.sideways = sideways;
        }

        /// <summary>Back to an entry that exists, after the list changed; -1 when there is none.</summary>
        public void KeepInside()
        {
            Index = Math.Min(Math.Max(Index, 0), count() - 1);
        }

        /// <summary>Handles this frame's key press. True when it was one of the list's keys.</summary>
        public bool HandleKeys()
        {
            int step = 0;
            if (Pressed(KeyCode.DownArrow, KeyCode.RightArrow)) step = 1;
            else if (Pressed(KeyCode.UpArrow, KeyCode.LeftArrow)) step = -1;

            bool first = Input.GetKeyDown(KeyCode.Home);
            bool last = Input.GetKeyDown(KeyCode.End);
            if (step == 0 && !first && !last) return false;

            int total = count();
            if (total == 0)
            {
                announceEmpty();
                return true;
            }

            if (step != 0)
            {
                int next = Index + step;
                if ((next < 0 || next >= total) && total > 1) MenuCue.PlayWrap();
                Index = (next + total) % total;
            }
            else
            {
                Index = first ? 0 : total - 1;
            }

            announce();
            return true;
        }

        private bool Pressed(KeyCode key, KeyCode sidewaysKey)
        {
            return Input.GetKeyDown(key) || (sideways && Input.GetKeyDown(sidewaysKey));
        }
    }
}
