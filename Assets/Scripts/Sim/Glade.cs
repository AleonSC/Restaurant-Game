using System;

namespace ManagerOnDuty
{
    /// <summary>The forest clearing. Blender/build_forest.py builds it to these same numbers. Same units as Floor: 70 = 1 metre, y runs towards the camera.</summary>
    public static class Glade
    {
        public static readonly Pt Middle = new Pt(560, 450), Portal = new Pt(560, 120), Start = new Pt(560, 260);
        public const float RadiusX = 485, RadiusY = 325;

        /// <summary>Where goblins walk in.</summary>
        public static readonly Pt[] Paths = { new Pt(-30, 470), new Pt(1150, 470), new Pt(560, 900) };

        // Things you can't walk through: x, y, radius, and 1 if arrows stop there too.
        public static readonly float[][] Solid =
        {
            new float[] { 560, 120, 92, 1 },                                                        // portal
            new float[] { 300, 335, 40, 0 },                                                        // stump
            new float[] { 838, 345, 50, 1 },                                                        // boulders
            new float[] { 236, 596, 28, 0 }, new float[] { 280, 604, 28, 0 }, new float[] { 324, 612, 28, 0 }, // fallen log
            new float[] { 846, 606, 44, 0 },                                                        // campfire
        };

        public static bool Inside(Pt p, float r = 0)
        {
            float x = (p.x - Middle.x) / (RadiusX - r), y = (p.y - Middle.y) / (RadiusY - r);
            return x * x + y * y <= 1;
        }

        /// <summary>Keeps someone out of the scenery, and on the grass if edge is set. True if something was in the way.</summary>
        public static bool Hold(ref Pt p, float r, bool edge = true)
        {
            bool hit = false;
            foreach (var s in Solid)
            {
                float dx = p.x - s[0], dy = p.y - s[1], d = (float)Math.Sqrt(dx * dx + dy * dy), least = s[2] + r;
                if (d >= least) continue;
                if (d < .01f) { dx = 0; dy = d = 1; }
                p.x = s[0] + dx / d * least; p.y = s[1] + dy / d * least; hit = true;
            }
            if (edge && !Inside(p, r))
            {
                float x = (p.x - Middle.x) / (RadiusX - r), y = (p.y - Middle.y) / (RadiusY - r), k = 1 / (float)Math.Sqrt(x * x + y * y);
                p.x = Middle.x + x * k * (RadiusX - r); p.y = Middle.y + y * k * (RadiusY - r); hit = true;
            }
            return hit;
        }

        /// <summary>True where an arrow would stick in a boulder or the portal.</summary>
        public static bool StopsArrow(Pt p)
        {
            foreach (var s in Solid) if (s[3] > 0 && Pt.Dist(p, new Pt(s[0], s[1])) < s[2] * .8f) return true;
            return false;
        }

        /// <summary>True if nothing stops an arrow between two points.</summary>
        public static bool Clear(Pt a, Pt b)
        {
            int n = (int)Math.Ceiling(Pt.Dist(a, b) / 14);
            for (int i = 1; i < n; i++) if (StopsArrow(new Pt(a.x + (b.x - a.x) * i / n, a.y + (b.y - a.y) * i / n))) return false;
            return true;
        }
    }
}
