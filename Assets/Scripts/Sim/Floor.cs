using System;
using System.Collections.Generic;

namespace ManagerOnDuty
{
    /// <summary>A point on the restaurant floor. x runs left to right, y runs from the kitchen wall down to the street. 70 units = 1 metre.</summary>
    public struct Pt
    {
        public float x, y;
        public Pt(float x, float y) { this.x = x; this.y = y; }
        public static float Dist(Pt a, Pt b) { float dx = a.x - b.x, dy = a.y - b.y; return (float)Math.Sqrt(dx * dx + dy * dy); }
    }

    /// <summary>The floor plan and walking routes. Blender/build_restaurant.py builds the 3D restaurant to these same numbers.</summary>
    public static class Floor
    {
        /// <summary>Where she stops to stare at the walk-in fridge.</summary>
        public static readonly Pt WalkIn = new Pt(1000, 300);
        public const float W = 1120, H = 840, UnitsPerMetre = 70, WallY = 378;
        const int Cell = 20, GW = (int)W / Cell, GH = (int)H / Cell;

        public static readonly Pt Door = new Pt(510, 812), Street = new Pt(510, 930), Pass = new Pt(745, 424);
        public static readonly Pt[] Tables = { new Pt(150, 580), new Pt(150, 730), new Pt(770, 690), new Pt(985, 580), new Pt(985, 730) };
        public const float SeatOffset = 62;

        // Things you can't walk through: x, y, width, height.
        static readonly float[][] Solid =
        {
            new float[] { 210, 205, 690, 65 },                                            // kitchen line
            new float[] { 0, 360, 70, 36 }, new float[] { 170, 360, 780, 36 }, new float[] { 1050, 360, 70, 36 }, // half wall
            new float[] { 330, 520, 470, 55 },                                            // front counter
            new float[] { 24, 104, 160, 48 },                                             // sinks
            new float[] { 960, 104, 136, 40 },                                            // walk-in fridge
            new float[] { 1056, 440, 56, 60 }, new float[] { 22, 418, 44, 44 }, new float[] { 22, 784, 44, 44 }, new float[] { 1054, 784, 44, 44 }, // jukebox, plants
        };

        static readonly bool[] open = BuildGrid();

        static bool[] BuildGrid()
        {
            var g = new bool[GW * GH];
            for (int j = 0; j < GH; j++) for (int i = 0; i < GW; i++) g[j * GW + i] = !Blocked(i * Cell + 10, j * Cell + 10);
            return g;
        }

        public static bool Blocked(float x, float y, float r = 14)
        {
            if (x < 24 || x > W - 24 || y < 118 || y > H - 14) return true;
            foreach (var s in Solid) if (x > s[0] - r && x < s[0] + s[2] + r && y > s[1] - r && y < s[1] + s[3] + r) return true;
            foreach (var t in Tables) if (Math.Abs(x - t.x) < 32 + r && Math.Abs(y - t.y) < 22 + r * .8f) return true;
            return false;
        }

        public static Room RoomAt(float y) => y < WallY ? Room.Kitchen : Room.Front;

        static int CellOf(Pt p) => Clamp((int)(p.y / Cell), GH) * GW + Clamp((int)(p.x / Cell), GW);
        static int Clamp(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;
        static Pt Center(int c) => new Pt(c % GW * Cell + 10, c / GW * Cell + 10);

        static int NearestOpen(int c)
        {
            if (open[c]) return c;
            var p = Center(c); int best = c; float bd = float.MaxValue;
            for (int k = 0; k < open.Length; k++)
            {
                if (!open[k]) continue;
                float d = Pt.Dist(Center(k), p);
                if (d < bd) { bd = d; best = k; }
            }
            return best;
        }

        static bool Clear(Pt a, Pt b)
        {
            int n = (int)Math.Ceiling(Pt.Dist(a, b) / 7);
            for (int i = 1; i < n; i++)
                if (Blocked(a.x + (b.x - a.x) * i / n, a.y + (b.y - a.y) * i / n, 12)) return false;
            return true;
        }

        /// <summary>Shortest walk from a to b, as a short list of corners.</summary>
        public static List<Pt> Path(Pt from, Pt to)
        {
            if (Clear(from, to)) return new List<Pt> { to };
            int s = NearestOpen(CellOf(from)), g = NearestOpen(CellOf(to));
            var cost = new Dictionary<int, float> { [s] = 0 };
            var prev = new Dictionary<int, int>();
            var done = new HashSet<int>();
            var todo = new List<KeyValuePair<float, int>> { new KeyValuePair<float, int>(0, s) };
            while (todo.Count > 0)
            {
                int m = 0;
                for (int i = 1; i < todo.Count; i++) if (todo[i].Key < todo[m].Key) m = i;
                int c = todo[m].Value; todo.RemoveAt(m);
                if (c == g) break;
                if (!done.Add(c)) continue;
                int cx = c % GW, cy = c / GW;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, ny = cy + dy, n = ny * GW + nx;
                    if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= GW || ny >= GH || !open[n]) continue;
                    if (dx != 0 && dy != 0 && (!open[cy * GW + nx] || !open[ny * GW + cx])) continue;
                    float v = cost[c] + (dx != 0 && dy != 0 ? 1.414f : 1);
                    if (cost.TryGetValue(n, out float old) && old <= v) continue;
                    cost[n] = v; prev[n] = c;
                    todo.Add(new KeyValuePair<float, int>(v + Pt.Dist(Center(n), Center(g)) / Cell, n));
                }
            }
            var pts = new List<Pt>();
            for (int c = g; c != s && prev.ContainsKey(c); c = prev[c]) pts.Insert(0, Center(c));
            if (pts.Count > 0) pts.RemoveAt(pts.Count - 1);
            pts.Add(open[CellOf(to)] || !Blocked(to.x, to.y, 6) ? to : Center(g));

            var path = new List<Pt>();
            var at = from;
            for (int i = 0; i < pts.Count;)
            {
                int j = pts.Count - 1;
                while (j > i && !Clear(at, pts[j])) j--;
                path.Add(pts[j]); at = pts[j]; i = j + 1;
            }
            return path;
        }
    }
}
