using UnityEngine;

namespace Wasteland2AccessibilityMod.States
{
    /// <summary>The tile next to a tile. None means a wall or the edge, even when there is a tile beyond it.</summary>
    public static class GridNeighbours
    {
        public static CombatAStarNode InDirection(CombatAStarNode node, Vector3 direction)
        {
            if (node == null || node.neighbors == null) return null;

            float targetX = node.id.x + direction.x;
            float targetZ = node.id.z + direction.z;

            // Check regular neighbors
            for (int i = 0; i < node.neighbors.Length; i++)
            {
                var n = node.neighbors[i];
                if (n != null && n.id.x == targetX && n.id.z == targetZ)
                    return n;
            }

            // Check linked neighbor (door/ladder)
            if (node.linkedNeighbor != null &&
                node.linkedNeighbor.id.x == targetX &&
                node.linkedNeighbor.id.z == targetZ)
            {
                return node.linkedNeighbor;
            }

            return null;
        }
    }
}
