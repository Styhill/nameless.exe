// La place que prend chacun, et, pour la version sans Godot, une collision ronde toute simple.
using System;

namespace Nameless
{
    static partial class Crowd
    {
        public const float Me = 0.34f;
        public static float Width(Npc n) { return (n.Extra.Contains("robe") ? 0.46f : 0.40f) * n.Scale; }

#if !GODOT
        public static Npc Move(Scene s, float x, float z, ref float dx, ref float dz)
        {
            float tx = x + dx, tz = z + dz;
            Npc touched = null;
            foreach (var n in s.Npcs)
            {
                if (n.Visible != null && !n.Visible()) continue;
                float ax = tx - n.X, az = tz - n.Z, d = (float)Math.Sqrt(ax * ax + az * az), min = Me + Width(n);
                if (d >= min || d < 1e-4f) continue;
                tx = n.X + ax / d * min; tz = n.Z + az / d * min; // on glisse autour
                touched = n;
            }
            dx = tx - x; dz = tz - z;
            return touched;
        }
#endif
    }
}
