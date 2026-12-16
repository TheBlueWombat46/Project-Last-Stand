using System.Collections.Generic;
using LastStand.Core.Math;
using LastStand.Core.Random;

namespace LastStand.Core.Spawning
{
    /// <summary>
    /// Chooses among authored spawn points (outside the M1 room's entrances). Prefers points outside the
    /// camera view plus a margin and at least MinDistance from the player (DEC-02 spirit); if none qualify,
    /// falls back to the point farthest from the player so spawning never stalls.
    /// </summary>
    public static class SpawnPointPicker
    {
        public static int Pick(IReadOnlyList<Float2> points, Float2 player, Rect2 view, float viewMargin, float minDistance, Rng rng, List<int> scratch)
        {
            if (points == null || points.Count == 0) return -1;
            scratch.Clear();
            Rect2 blocked = view.Expanded(viewMargin);
            float minSqr = minDistance * minDistance;
            for (int i = 0; i < points.Count; i++)
            {
                Float2 p = points[i];
                if (blocked.Contains(p)) continue;
                if ((p - player).SqrMagnitude < minSqr) continue;
                scratch.Add(i);
            }
            if (scratch.Count > 0) return scratch[rng.Range(0, scratch.Count)];

            int best = 0;
            float bestSqr = -1f;
            for (int i = 0; i < points.Count; i++)
            {
                float d = (points[i] - player).SqrMagnitude;
                if (d > bestSqr)
                {
                    bestSqr = d;
                    best = i;
                }
            }
            return best;
        }
    }
}
