using System.Collections.Generic;
using UnityEngine;

namespace Wasteland2AccessibilityMod.Helpers
{
    using Tiles = Dictionary<Vector3, CombatAStarNode>;

    /// <summary>The game's tiles by grid id. It makes a new set for every area and every fight: do not keep one.</summary>
    public static class CombatGrid
    {
        private static readonly PrivateField<CombatAStar, Tiles> AreaTiles =
            new PrivateField<CombatAStar, Tiles>("fullMap");

        private static readonly PrivateField<CombatAStar, Tiles> FightTiles =
            new PrivateField<CombatAStar, Tiles>("map");

        /// <summary>All tiles of the area; null while there is none.</summary>
        public static Tiles Area => Of(AreaTiles);

        /// <summary>The tiles the current fight is held on; null without one.</summary>
        public static Tiles Fight => Of(FightTiles);

        private static Tiles Of(PrivateField<CombatAStar, Tiles> tiles)
        {
            if (!MonoBehaviourSingleton<CombatAStar>.HasInstance()) return null;
            Tiles found = tiles.Get(MonoBehaviourSingleton<CombatAStar>.GetInstance());
            return found != null && found.Count > 0 ? found : null;
        }
    }
}
