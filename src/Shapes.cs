// Formes 3D évoluées : boîtes adoucies, tiges, anneaux, toits, coques.
using System;

namespace Nameless
{
    static class Shapes
    {
        static uint[] spheres;

        // sphères unité compilées une fois : à appeler avant toute autre liste d'affichage
        static uint[] trunks, foliage;

        static void Trees()
        {
            trunks = new uint[3]; foliage = new uint[18];
            int[] leaves = { 0x1e4a46, 0x22503e, 0x1a3f4c };
            var bark = new Col(0x3a2a2c);
            for (int kind = 0; kind < 3; kind++)
            {
                trunks[kind] = GL.glGenLists(1);
                GL.glNewList(trunks[kind], GL.COMPILE);
                Gfx.Cyl(0, 0, 0, 0.22f, 0.12f, 1.3f, bark, 9);
                for (int i = 0; i < 3; i++)
                    Rod(0, 0.18f, 0, (float)Math.Cos(i * 2.1f) * 0.42f, 0, (float)Math.Sin(i * 2.1f) * 0.42f, 0.11f, 0.02f, bark, 6);
                GL.glEndList();
                var leaf = new Col(leaves[kind]);
                for (int i = 0; i < 6; i++)
                {
                    foliage[kind * 6 + i] = GL.glGenLists(1);
                    GL.glNewList(foliage[kind * 6 + i], GL.COMPILE);
                    if (i < 5)
                    {
                        Gfx.Material(6);
                        var rnd = new Random(kind * 31 + i);
                        float reach = 1.3f - i * 0.21f;
                        Gfx.Cyl(0, 0.05f, 0, reach * 0.5f, 0.06f, 0.75f, leaf.Mul(0.6f), 8);
                        for (int tier = 0; tier < 2; tier++)
                            for (int k = 0; k < 13; k++)
                            {
                                float a = k * 0.4833f + tier * 0.24f + (float)rnd.NextDouble() * 0.3f, len = reach * (0.75f + (float)rnd.NextDouble() * 0.45f) * (1 - tier * 0.25f);
                                float co = (float)Math.Cos(a), si = (float)Math.Sin(a), y = 0.22f + tier * 0.3f;
                                var tint = leaf.Mul(0.85f + (float)rnd.NextDouble() * 0.5f + i * 0.05f);
                                Rod(0, y + 0.18f, 0, co * len * 0.6f, y, si * len * 0.6f, 0.09f, 0.13f, tint, 5);
                                Rod(co * len * 0.6f, y, si * len * 0.6f, co * len, y - 0.14f, si * len, 0.13f, 0.005f, tint, 5);
                            }
                        Gfx.Material(0);
                    }
                    else Gfx.Cyl(0, 0, 0, 0.14f, 0.01f, 0.55f, leaf.Mul(1.4f), 8);
                    GL.glEndList();
                }
            }
        }

        // chaque étage s'incline un peu plus que celui du dessous, avec des rafales
        public static void Tree(float x, float z, float s, float time)
        {
            int kind = (int)Math.Abs(x * 7 + z * 13) % 3;
            float gust = 0.6f + 0.4f * (float)Math.Sin(time * 0.53 + x * 0.21 + z * 0.13);
            GL.glPushMatrix();
            GL.glTranslatef(x, 0, z);
            GL.glScalef(s, s, s);
            GL.glCallList(trunks[kind]);
            for (int i = 0; i < 6; i++)
            {
                float y = i < 5 ? 0.85f + i * 0.54f : 3.6f;
                float lean = (float)Math.Sin(time * 1.7 + x + z + i * 0.45) * (0.4f + i * 0.55f) * gust;
                GL.glPushMatrix();
                GL.glTranslatef((float)Math.Sin(time * 1.7 + x + z + i * 0.45) * i * 0.018f * gust, y, 0);
                GL.glRotatef(lean, 0, 0, 1);
                GL.glRotatef(lean * 0.5f, 1, 0, 0);
                GL.glCallList(foliage[kind * 6 + i]);
                GL.glPopMatrix();
            }
            GL.glPopMatrix();
        }

        static uint beacon;

        static void Ring3(float y, float r, float h, Col c, int seg) { Gfx.Cyl(0, y, 0, r, r, h, c, seg); }

        // tour effilée sur ses rochers, porte, fenêtres, galerie à garde-corps et lanterne vitrée ; hauteur 10 à l'échelle 1
        public static void Lighthouse(float x, float y, float z, float s)
        {
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            GL.glScalef(s, s, s);
            GL.glCallList(beacon);
            GL.glPopMatrix();
        }

        static void BuildLighthouse()
        {
            beacon = GL.glGenLists(1);
            GL.glNewList(beacon, GL.COMPILE);
            var white = new Col(0xd9d6d0); var red = new Col(0x9c2f34); var iron = new Col(0x23252e); var stone = new Col(0x55555f);
                var r = new Random(5);
                Gfx.Material(2);
                for (int i = 0; i < 34; i++) // rochers
                {
                    double a = r.NextDouble() * Math.PI * 2; float d = 1.5f + (float)r.NextDouble() * 1.1f, k = 0.35f + (float)r.NextDouble() * 0.55f;
                    Gfx.Sphere((float)Math.Cos(a) * d, 0, (float)Math.Sin(a) * d, k, k * 0.65f, k * 0.85f, stone.Mul(0.75f + (float)r.NextDouble() * 0.45f), 7);
                }
                Ring3(0, 1.85f, 0.55f, stone, 24);
                Gfx.Material(3);
                const int bands = 6;
                for (int i = 0; i < bands; i++)
                {
                    float r0 = 1.5f - i * 0.11f, r1 = 1.5f - (i + 1) * 0.11f;
                    Gfx.Cyl(0, 0.55f + i * 1.2f, 0, r0, r1, 1.2f, i % 2 == 0 ? white : red, 32);
                }
                Gfx.Material(0);
                Gfx.Box(0, 1.15f, 1.46f, 0.72f, 1.2f, 0.12f, new Col(0x6d6a64));
                Gfx.Box(0, 1.1f, 1.52f, 0.54f, 1.06f, 0.05f, new Col(0x4a3022));
                Gfx.Box(0, 0.5f, 1.7f, 0.9f, 0.14f, 0.45f, stone);
                for (int i = 0; i < 4; i++)
                {
                    float h = 2.5f + i * 1.25f, rad = 1.5f - (h - 0.55f) / 1.2f * 0.11f;
                    Gfx.Box(0, h, rad - 0.01f, 0.36f, 0.48f, 0.07f, iron);
                    Gfx.Box(0, h, rad + 0.03f, 0.24f, 0.36f, 0.01f, Gfx.Glow(i == 2 ? 0x1c2434 : 0xffd58a));
                }
                Gfx.Material(7);
                Ring3(7.75f, 1.12f, 0.16f, iron, 32);
                for (int i = 0; i < 18; i++)
                {
                    double a = i * Math.PI / 9;
                    float co = (float)Math.Cos(a) * 1.04f, si = (float)Math.Sin(a) * 1.04f, co2 = (float)Math.Cos(a + Math.PI / 9) * 1.04f, si2 = (float)Math.Sin(a + Math.PI / 9) * 1.04f;
                    Rod(co, 7.9f, si, co, 8.4f, si, 0.022f, iron);
                    Rod(co, 8.4f, si, co2, 8.4f, si2, 0.028f, iron);
                }
                Ring3(7.9f, 0.72f, 0.28f, white, 24);
                Ring3(8.18f, 0.44f, 0.86f, Gfx.Glow(0xffe9a8), 20); // la lanterne
                for (int i = 0; i < 10; i++)
                {
                    double a = i * Math.PI / 5;
                    float co = (float)Math.Cos(a) * 0.62f, si = (float)Math.Sin(a) * 0.62f;
                    Rod(co, 8.18f, si, co, 9.04f, si, 0.025f, iron);
                }
                Ring3(9.04f, 0.74f, 0.1f, iron, 24);
                Gfx.Cyl(0, 9.14f, 0, 0.7f, 0.12f, 0.55f, red.Mul(0.8f), 24);
                Gfx.Sphere(0, 9.75f, 0, 0.13f, 0.13f, 0.13f, iron, 10);
                Rod(0, 9.8f, 0, 0, 10.25f, 0, 0.018f, iron);
                Gfx.Material(0);
                 GL.glEndList();
        }

        // surface continue passant par des sections elliptiques {y, rx, rz, centre z} : membres, buste, tête, jupe
        public static void Loft(float x, float y, float z, Col c, float[][] rings, float ripple = 0, int seg = 28)
        {
            int n = rings.Length;
            var p = new float[n, seg, 3];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < seg; j++)
                {
                    double a = j * Math.PI * 2 / seg;
                    float fold = 1 + ripple * (float)Math.Sin(a * 11) * (1 - i / (float)(n - 1));
                    p[i, j, 0] = x + (float)Math.Sin(a) * rings[i][1] * fold;
                    p[i, j, 1] = y + rings[i][0];
                    p[i, j, 2] = z + rings[i][3] + (float)Math.Cos(a) * rings[i][2] * fold;
                }
            bool up = rings[n - 1][0] > rings[0][0];
            var normal = new float[n, seg, 3];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < seg; j++)
                {
                    int lo = Math.Max(0, i - 1), hi = Math.Min(n - 1, i + 1), l = (j + seg - 1) % seg, r = (j + 1) % seg;
                    float ux = p[hi, j, 0] - p[lo, j, 0], uy = p[hi, j, 1] - p[lo, j, 1], uz = p[hi, j, 2] - p[lo, j, 2];
                    float vx = p[i, r, 0] - p[i, l, 0], vy = p[i, r, 1] - p[i, l, 1], vz = p[i, r, 2] - p[i, l, 2];
                    float nx = vy * uz - vz * uy, ny = vz * ux - vx * uz, nz = vx * uy - vy * ux;
                    double a = j * Math.PI * 2 / seg;
                    if (nx * (float)Math.Sin(a) + nz * (float)Math.Cos(a) < 0) { nx = -nx; ny = -ny; nz = -nz; }
                    normal[i, j, 0] = nx; normal[i, j, 1] = ny; normal[i, j, 2] = nz;
                }
            Gfx.Color(c);
            for (int i = 0; i + 1 < n; i++)
            {
                GL.glBegin(GL.TRIANGLE_STRIP);
                for (int j = 0; j <= seg; j++)
                    foreach (int k in new[] { i + 1, i })
                    {
                        int m = j % seg;
                        GL.glNormal3f(normal[k, m, 0], normal[k, m, 1], normal[k, m, 2]);
                        GL.glVertex3f(p[k, m, 0], p[k, m, 1], p[k, m, 2]);
                    }
                GL.glEnd();
            }
            foreach (int end in new[] { 0, n - 1 }) // les deux bouts fermés
            {
                if (rings[end][1] < 0.002f) continue;
                GL.glBegin(GL.TRIANGLE_FAN);
                GL.glNormal3f(0, (end == 0) == up ? -1 : 1, 0);
                GL.glVertex3f(x, y + rings[end][0], z + rings[end][3]);
                for (int j = 0; j <= seg; j++) GL.glVertex3f(p[end, j % seg, 0], p[end, j % seg, 1], p[end, j % seg, 2]);
                GL.glEnd();
            }
        }

        public static float[] R(float y, float rx, float rz, float cz = 0) { return new[] { y, rx, rz, cz }; }

        public static void Init()
        {
            spheres = new uint[6];
            for (int k = 0; k < spheres.Length; k++)
            {
                int seg = 8 + k * 4;
                spheres[k] = GL.glGenLists(1);
                GL.glNewList(spheres[k], GL.COMPILE);
                int rings = seg * 2 / 3;
                for (int j = 0; j < rings; j++)
                {
                    double p0 = -Math.PI / 2 + Math.PI * j / rings, p1 = -Math.PI / 2 + Math.PI * (j + 1) / rings;
                    GL.glBegin(GL.TRIANGLE_STRIP);
                    for (int i = 0; i <= seg; i++)
                    {
                        double a = i * Math.PI * 2 / seg;
                        foreach (double p in new[] { p1, p0 })
                        {
                            float x = (float)(Math.Cos(p) * Math.Cos(a)), y = (float)Math.Sin(p), z = (float)(Math.Cos(p) * Math.Sin(a));
                            GL.glNormal3f(x, y, z);
                            GL.glVertex3f(x, y, z);
                        }
                    }
                    GL.glEnd();
                }
                GL.glEndList();
            }
            Trees();
            BuildLighthouse();
        }

        public static void Ball(float x, float y, float z, float rx, float ry, float rz, Col c, int seg = 14)
        {
            Gfx.Color(c);
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            GL.glScalef(rx, ry, rz);
            GL.glCallList(spheres[Math.Max(0, Math.Min(spheres.Length - 1, (seg - 6) / 4))]);
            GL.glPopMatrix();
        }

        public static void Ball(float x, float y, float z, float r, Col c, int seg = 10) { Ball(x, y, z, r, r, r, c, seg); }

        // tige entre deux points, éventuellement effilée
        public static void Rod(float x0, float y0, float z0, float x1, float y1, float z1, float r0, float r1, Col c, int seg = 8)
        {
            float dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 0.001f) return;
            GL.glPushMatrix();
            GL.glTranslatef(x0, y0, z0);
            GL.glRotatef((float)(Math.Atan2(dx, dz) * 180 / Math.PI), 0, 1, 0);
            GL.glRotatef((float)(Math.Acos(Math.Max(-1, Math.Min(1, dy / len))) * 180 / Math.PI), 1, 0, 0);
            Gfx.Cyl(0, 0, 0, r0, r1, len, c, seg);
            GL.glPopMatrix();
        }

        public static void Rod(float x0, float y0, float z0, float x1, float y1, float z1, float r, Col c) { Rod(x0, y0, z0, x1, y1, z1, r, r, c, 7); }

        // anneau : plane 0 = debout face à nous (XY), 1 = à plat (XZ), 2 = de profil (YZ)
        public static void Ring(float x, float y, float z, float radius, float thick, Col c, int plane = 0, int n = 20)
        {
            for (int i = 0; i < n; i++)
            {
                double a = i * Math.PI * 2 / n, b = (i + 1) * Math.PI * 2 / n;
                float c0 = (float)Math.Cos(a) * radius, s0 = (float)Math.Sin(a) * radius;
                float c1 = (float)Math.Cos(b) * radius, s1 = (float)Math.Sin(b) * radius;
                if (plane == 0) Rod(x + c0, y + s0, z, x + c1, y + s1, z, thick, thick, c, 5);
                else if (plane == 1) Rod(x + c0, y, z + s0, x + c1, y, z + s1, thick, thick, c, 5);
                else Rod(x, y + s0, z + c0, x, y + s1, z + c1, thick, thick, c, 5);
            }
        }

        static void Tri(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz)
        {
            float ux = bx - ax, uy = by - ay, uz = bz - az, vx = cx - ax, vy = cy - ay, vz = cz - az;
            GL.glNormal3f(uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx);
            GL.glVertex3f(ax, ay, az); GL.glVertex3f(bx, by, bz); GL.glVertex3f(cx, cy, cz);
        }

        static void Quad(float[] a, float[] b, float[] c, float[] d)
        {
            Tri(a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2]);
            Tri(a[0], a[1], a[2], c[0], c[1], c[2], d[0], d[1], d[2]);
        }

        static float[] P(float x, float y, float z) { return new[] { x, y, z }; }

        // boîte aux arêtes chanfreinées
        public static void Soft(float x, float y, float z, float sx, float sy, float sz, float r, Col c, float rotY = 0)
        {
            float a = sx / 2, b = sy / 2, d = sz / 2;
            r = Math.Min(r, Math.Min(a, Math.Min(b, d)) * 0.9f);
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            if (rotY != 0) GL.glRotatef(rotY, 0, 1, 0);
            Gfx.Color(c);
            GL.glBegin(GL.TRIANGLES);
            foreach (int s in new[] { -1, 1 })
            {
                Quad(P(s * a, -b + r, -d + r), P(s * a, b - r, -d + r), P(s * a, b - r, d - r), P(s * a, -b + r, d - r));
                Quad(P(-a + r, s * b, -d + r), P(a - r, s * b, -d + r), P(a - r, s * b, d - r), P(-a + r, s * b, d - r));
                Quad(P(-a + r, -b + r, s * d), P(a - r, -b + r, s * d), P(a - r, b - r, s * d), P(-a + r, b - r, s * d));
            }
            foreach (int i in new[] { -1, 1 })
                foreach (int j in new[] { -1, 1 })
                {
                    Quad(P(i * a, j * (b - r), -d + r), P(i * (a - r), j * b, -d + r), P(i * (a - r), j * b, d - r), P(i * a, j * (b - r), d - r));
                    Quad(P(i * a, -b + r, j * (d - r)), P(i * (a - r), -b + r, j * d), P(i * (a - r), b - r, j * d), P(i * a, b - r, j * (d - r)));
                    Quad(P(-a + r, i * b, j * (d - r)), P(-a + r, i * (b - r), j * d), P(a - r, i * (b - r), j * d), P(a - r, i * b, j * (d - r)));
                    foreach (int k in new[] { -1, 1 })
                        Tri(i * a, j * (b - r), k * (d - r), i * (a - r), j * b, k * (d - r), i * (a - r), j * (b - r), k * d);
                }
            GL.glEnd();
            GL.glPopMatrix();
        }

        // toit à deux pentes, pignon face à +z, avec rangées de tuiles
        public static void Gable(float x, float y, float z, float w, float rise, float depth, Col roof, Col wall)
        {
            float a = w / 2, d = depth / 2, over = 0.28f;
            Gfx.Color(wall);
            GL.glBegin(GL.TRIANGLES);
            Tri(x - a, y, z + d, x + a, y, z + d, x, y + rise, z + d);
            Tri(x + a, y, z - d, x - a, y, z - d, x, y + rise, z - d);
            GL.glEnd();
            float eave = rise * over / a;
            foreach (int s in new[] { -1, 1 })
            {
                float ex = x + s * (a + over), ey = y - eave;
                Gfx.Color(roof);
                GL.glBegin(GL.TRIANGLES);
                Quad(P(ex, ey + 0.09f, z - d - over), P(ex, ey + 0.09f, z + d + over), P(x, y + rise + 0.09f, z + d + over), P(x, y + rise + 0.09f, z - d - over));
                Quad(P(ex, ey, z - d - over), P(x, y + rise, z - d - over), P(x, y + rise, z + d + over), P(ex, ey, z + d + over));
                GL.glEnd();
                for (int i = 0; i <= 5; i++)
                {
                    float t = i / 6f;
                    Rod(ex + (x - ex) * t, ey + (y + rise - ey) * t + 0.11f, z - d - over, ex + (x - ex) * t, ey + (y + rise - ey) * t + 0.11f, z + d + over, 0.035f, roof.Mul(0.75f));
                }
                Rod(ex, ey + 0.05f, z + d + over, x, y + rise + 0.05f, z + d + over, 0.07f, roof.Mul(0.6f));
            }
            Rod(x, y + rise + 0.1f, z - d - over, x, y + rise + 0.1f, z + d + over, 0.09f, roof.Mul(0.6f));
        }

        // coque de bateau pointue vers +x
        public static void Hull(float x, float y, float z, float len, float height, float width, Col c, bool deck)
        {
            const int n = 10;
            for (int i = 0; i < n; i++)
            {
                float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                float x0 = x - len / 2 + len * t0, x1 = x - len / 2 + len * t1;
                float w0 = width / 2 * Beam(t0), w1 = width / 2 * Beam(t1);
                float r0 = y + height + (t0 * t0) * height * 0.45f, r1 = y + height + (t1 * t1) * height * 0.45f;
                foreach (int s in new[] { -1, 1 })
                {
                    Gfx.Color(c);
                    GL.glBegin(GL.TRIANGLES);
                    Quad(P(x0, y, z + s * w0 * 0.55f), P(x1, y, z + s * w1 * 0.55f), P(x1, r1, z + s * w1), P(x0, r0, z + s * w0));
                    GL.glEnd();
                    Rod(x0, r0, z + s * w0, x1, r1, z + s * w1, 0.06f, new Col(0xe8dfc8));
                    Rod(x0, y + height * 0.55f, z + s * w0 * 0.8f, x1, y + height * 0.55f, z + s * w1 * 0.8f, 0.03f, c.Mul(0.6f));
                }
                if (deck)
                {
                    Gfx.Color(new Col(0x7a5a44));
                    GL.glBegin(GL.TRIANGLES);
                    Quad(P(x0, y + height * 0.35f, z - w0 * 0.75f), P(x1, y + height * 0.35f, z - w1 * 0.75f), P(x1, y + height * 0.35f, z + w1 * 0.75f), P(x0, y + height * 0.35f, z + w0 * 0.75f));
                    GL.glEnd();
                }
            }
            float back = width / 2 * Beam(0);
            Gfx.Color(c.Mul(0.8f));
            GL.glBegin(GL.TRIANGLES);
            Quad(P(x - len / 2, y, z - back * 0.55f), P(x - len / 2, y, z + back * 0.55f), P(x - len / 2, y + height, z + back), P(x - len / 2, y + height, z - back));
            GL.glEnd();
        }

        static float Beam(float t) { return t < 0.6f ? 0.8f + t / 3 : (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow((t - 0.6) / 0.4, 2))); }
    }
}
