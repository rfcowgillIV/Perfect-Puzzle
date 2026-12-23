using System.Collections.Generic;
using UnityEngine;

namespace PerfectPuzzle.Runtime
{
    /// <summary>
    /// The way round the furniture.
    ///
    /// The sidestep in PlayerController was right for furniture one tile wide:
    /// lean past the corner and carry on. A real desk is nearly two units
    /// across, and against a face that wide a sidestep and a straight heading
    /// cancel out - he moves aside, turns back toward the target, slides back,
    /// and never makes ground or gives up.
    ///
    /// So: lay a quarter-unit grid over the floor, ask the physics which
    /// squares he fits in, and flood outward from where he stands. If the spot
    /// itself cannot be stood on (a person, a table) the route ends at the
    /// nearest square that can. It runs once per tap, never per frame.
    /// </summary>
    public static class FloorRoute
    {
        private const float Cell = 0.25f;

        // Everywhere a case room lets him stand, with a little over.
        private const float MinX = -0.5f, MinZ = -1f;
        private const int Wide = 45, Deep = 35;

        private static readonly Collider[] Hits = new Collider[12];

        /// <summary>
        /// Corners to walk through in order, ending at or beside the goal.
        /// Empty when he is somewhere the grid does not cover, which means
        /// "walk straight there", exactly as before.
        /// </summary>
        public static List<Vector3> Find(Vector3 from, Vector3 to, float radius, Collider self,
                                         Vector3? round = null)
        {
            var route = new List<Vector3>();
            if (Clear(from, to, radius, self, round)) { route.Add(to); return route; }

            int start = Index(from), count = Wide * Deep;
            if (start < 0) return route;

            var cost = new float[count];
            var via = new int[count];
            var open = new bool[count];
            var closed = new bool[count];
            for (int i = 0; i < count; i++)
            {
                cost[i] = float.MaxValue;
                via[i] = -1;
                open[i] = Fits(At(i, from.y), radius, self, round);
            }
            open[start] = true;   // he is standing there, whatever the maths says
            cost[start] = 0f;

            int best = start;
            float bestGap = Gap(At(start, to.y), to);
            var frontier = new List<int> { start };

            while (frontier.Count > 0)
            {
                int pick = 0;
                for (int i = 1; i < frontier.Count; i++)
                    if (cost[frontier[i]] < cost[frontier[pick]]) pick = i;
                int here = frontier[pick];
                frontier.RemoveAt(pick);
                if (closed[here]) continue;
                closed[here] = true;

                float gap = Gap(At(here, to.y), to);
                if (gap < bestGap - 0.01f) { best = here; bestGap = gap; }

                int hx = here % Wide, hz = here / Wide;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int x = hx + dx, z = hz + dz;
                        if (x < 0 || z < 0 || x >= Wide || z >= Deep) continue;
                        int next = z * Wide + x;
                        if (closed[next] || !open[next]) continue;

                        // No squeezing diagonally between two corners.
                        if (dx != 0 && dz != 0 && (!open[hz * Wide + x] || !open[z * Wide + hx])) continue;

                        float c = cost[here] + (dx != 0 && dz != 0 ? 1.414f : 1f);
                        if (c >= cost[next]) continue;
                        cost[next] = c;
                        via[next] = here;
                        frontier.Add(next);
                    }
            }

            var cells = new List<Vector3>();
            for (int at = best; at >= 0; at = via[at]) cells.Add(At(at, from.y));
            cells.Reverse();

            // Not the square he is standing in. Its centre can be behind him,
            // or inside the thing he is pressed against, and setting off by
            // stepping backwards looks like a mistake.
            if (cells.Count > 1) cells.RemoveAt(0);
            if (bestGap < Cell) cells.Add(to);

            // Pull the string tight, or he walks the staircase the grid made.
            Vector3 stand = from;
            int i0 = 0;
            while (i0 < cells.Count)
            {
                int far = i0;
                for (int j = cells.Count - 1; j > i0; j--)
                    if (Clear(stand, cells[j], radius, self, round)) { far = j; break; }
                route.Add(cells[far]);
                stand = cells[far];
                i0 = far + 1;
            }
            return route;
        }

        private static int Index(Vector3 p)
        {
            int x = Mathf.RoundToInt((p.x - MinX) / Cell), z = Mathf.RoundToInt((p.z - MinZ) / Cell);
            return x < 0 || z < 0 || x >= Wide || z >= Deep ? -1 : z * Wide + x;
        }

        private static Vector3 At(int i, float y) => new Vector3(MinX + i % Wide * Cell, y, MinZ + i / Wide * Cell);

        private static float Gap(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>
        /// Room to stand here? <paramref name="round"/> is somebody to keep
        /// clear of who is not solid, which is everyone but the player.
        /// </summary>
        public static bool Fits(Vector3 p, float radius, Collider self, Vector3? round = null)
        {
            if (round.HasValue && Gap(p, round.Value) < radius + 0.28f) return false;
            int n = Physics.OverlapSphereNonAlloc(p, radius, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Hits[i] != null && Hits[i] != self) return false;
            return true;
        }

        /// <summary>Could he walk from one to the other in a straight line?</summary>
        public static bool Clear(Vector3 a, Vector3 b, float radius, Collider self, Vector3? round = null)
        {
            b.y = a.y;
            float length = Vector3.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / 0.12f));
            for (int i = 1; i <= steps; i++)
                if (!Fits(Vector3.Lerp(a, b, i / (float)steps), radius, self, round)) return false;
            return true;
        }
    }
}
