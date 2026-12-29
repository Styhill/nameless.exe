// Le semi-remorque, l'habitacle de la voiture et les halos de lumière.
using System;

namespace Nameless
{
    static class Vehicles
    {
        static Col C(int rgb) { return new Col(rgb); }
        static Col Glow(int rgb) { return Gfx.Glow(rgb); }

        static void Wheel(float x, float y, float z, float r, float width, float spin, float steer)
        {
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            GL.glRotatef(steer, 0, 1, 0);
            GL.glRotatef(spin, 1, 0, 0);
            GL.glRotatef(90, 0, 0, 1);
            Gfx.Cyl(0, -width / 2, 0, r, r, width, C(0x0e0e14), 24);
            Gfx.Cyl(0, -width / 2 - 0.012f, 0, r * 0.62f, r * 0.62f, width + 0.024f, C(0xaab0c0), 20);
            Gfx.Cyl(0, -width / 2 - 0.03f, 0, r * 0.22f, r * 0.22f, width + 0.06f, C(0x3a3e4e), 10);
            for (int i = 0; i < 6; i++)
            {
                float co = (float)Math.Cos(i * 1.0472f) * r * 0.42f, si = (float)Math.Sin(i * 1.0472f) * r * 0.42f;
                Gfx.Cyl(co, -width / 2 - 0.02f, si, r * 0.085f, r * 0.085f, width + 0.04f, C(0x22242f), 8);
            }
            GL.glPopMatrix();
        }

        // semi-remorque : l'avant est en z = 0, il roule vers +z
        public static void Truck(float spin, float bounce)
        {
            var cab = C(0x2f4a86);
            var dark = C(0x151824);
            var chrome = C(0xc4ccd8);
            foreach (int s in new[] { -1, 1 })
            {
                Wheel(s * 1.12f, 0.55f, -0.85f, 0.55f, 0.4f, spin, 0);
                foreach (float z in new[] { -3.3f, -4.55f, -10.1f, -11.35f, -12.6f }) Wheel(s * 1.08f, 0.55f, z, 0.55f, 0.55f, spin, 0);
            }
            Shapes.Soft(0, 0.8f, -6.8f, 1.5f, 0.3f, 12.6f, 0.05f, dark);
            GL.glPushMatrix();
            GL.glTranslatef(0, bounce, 0);
            // cabine
            Shapes.Soft(0, 2.25f, -1.3f, 2.6f, 2.5f, 2.3f, 0.32f, cab);
            Shapes.Soft(0, 3.55f, -1.55f, 2.4f, 0.45f, 1.7f, 0.22f, cab.Mul(1.15f));
            Shapes.Soft(0, 2.78f, -0.17f, 2.32f, 1.02f, 0.08f, 0.04f, dark);
            foreach (int s in new[] { -1, 1 })
            {
                Gfx.Box(s * 0.56f, 2.78f, -0.11f, 1.02f, 0.86f, 0.02f, C(0x4a6a8a));
                Shapes.Rod(s * 0.85f, 2.38f, -0.07f, s * 0.2f, 2.95f, -0.07f, 0.018f, dark);        // essuie-glaces
                Gfx.Box(s * 1.31f, 2.75f, -0.95f, 0.02f, 0.82f, 0.95f, C(0x4a6a8a));                 // vitres latérales
                Gfx.Box(s * 1.315f, 1.7f, -0.95f, 0.02f, 0.04f, 0.3f, chrome);
                Shapes.Rod(s * 1.3f, 3.1f, -0.25f, s * 1.62f, 3.0f, -0.1f, 0.03f, dark);           // rétroviseurs
                Shapes.Soft(s * 1.68f, 2.65f, -0.08f, 0.16f, 0.75f, 0.22f, 0.06f, dark);
                Shapes.Soft(s * 1.28f, 1.02f, -0.85f, 0.14f, 0.2f, 1.5f, 0.06f, dark);             // garde-boue
                Gfx.Cyl(s * 1.02f, 2.0f, -2.6f, 0.11f, 0.11f, 2.2f, chrome, 14);                     // échappements
                Gfx.Cyl(s * 1.02f, 4.2f, -2.6f, 0.13f, 0.13f, 0.1f, dark, 14);
                Shapes.Soft(s * 1.0f, 1.22f, 0.02f, 0.46f, 0.3f, 0.08f, 0.04f, chrome);
                Shapes.Ball(s * 1.0f, 1.22f, 0.07f, 0.17f, 0.11f, 0.03f, Glow(0xfffbe6), 18);
                Shapes.Ball(s * 1.18f, 0.72f, 0.14f, 0.09f, 0.07f, 0.03f, Glow(0xffc060), 12);
                Shapes.Ball(s * 1.18f, 3.62f, -0.66f, 0.06f, Glow(0xffa030), 8);
            }
            for (int i = -2; i <= 2; i++) Shapes.Ball(i * 0.36f, 3.76f, -0.72f, 0.05f, Glow(0xffa030), 8);
            // calandre et pare-chocs
            Shapes.Soft(0, 1.62f, -0.13f, 1.55f, 1.05f, 0.1f, 0.04f, chrome);
            for (int i = 0; i < 7; i++) Shapes.Soft(0, 1.19f + i * 0.14f, -0.07f, 1.4f, 0.07f, 0.04f, 0.015f, dark);
            Shapes.Ring(0, 2.02f, -0.02f, 0.09f, 0.02f, chrome, 0, 16);
            Shapes.Soft(0, 0.8f, -0.02f, 2.68f, 0.42f, 0.28f, 0.1f, chrome);
            Gfx.Box(0, 0.8f, 0.13f, 0.62f, 0.15f, 0.012f, C(0xe8e6da));
            // remorque
            Shapes.Soft(0, 2.55f, -8.4f, 2.62f, 2.85f, 9.2f, 0.1f, C(0x9aa0b4));
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 9; i++) Gfx.Box(s * 1.315f, 2.55f, -4.4f - i * 1.0f, 0.02f, 2.7f, 0.07f, C(0x747a92));
                Gfx.Box(s * 1.32f, 1.25f, -8.4f, 0.03f, 0.09f, 9.0f, Glow(0xd8323c));
                for (int i = 0; i < 6; i++) Shapes.Ball(s * 1.33f, 3.85f, -4.2f - i * 1.65f, 0.05f, Glow(0xffa030), 8);
                Gfx.Box(s * 1.08f, 0.65f, -13.25f, 0.5f, 0.75f, 0.04f, dark); // bavettes
            }
            GL.glPopMatrix();
        }

        // halo tourné vers la caméra (dessiné en lumière additive)
        public static void Halo(Camera cam, float x, float y, float z, float radius, Col c)
        {
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            GL.glRotatef(-cam.Yaw, 0, 1, 0);
            GL.glRotatef(cam.Pitch, 1, 0, 0);
            GL.glBegin(GL.TRIANGLE_FAN);
            Gfx.Color(c);
            GL.glVertex3f(0, 0, 0);
            Gfx.Color(c.Alpha(0));
            for (int i = 0; i <= 28; i++)
            {
                double a = i * Math.PI / 14;
                GL.glVertex3f((float)Math.Cos(a) * radius, (float)Math.Sin(a) * radius, 0);
            }
            GL.glEnd();
            GL.glPopMatrix();
        }

        // faisceau de phare : un cône de lumière vers +z (direction = 1) ou -z (-1)
        public static void Beam(float x, float y, float z, float direction, float length, float spread, Col c)
        {
            GL.glBegin(GL.TRIANGLE_FAN);
            Gfx.Color(c);
            GL.glVertex3f(x, y, z);
            Gfx.Color(c.Alpha(0));
            for (int i = 0; i <= 18; i++)
            {
                double a = i * Math.PI / 9;
                GL.glVertex3f(x + (float)Math.Cos(a) * spread, y - spread * 0.35f + (float)Math.Sin(a) * spread * 0.55f, z + direction * length);
            }
            GL.glEnd();
        }

        // ------------------------------------------------------------ habitacle (repère de la voiture)
        public static void Cockpit(float time, float wheelAngle, float wiper)
        {
            var trim = C(0x2a2438);
            var soft = C(0x1c1828);
            var skin = C(0xd9a889);
            var sleeve = C(0x3a4a6a);
            // planche de bord, capot, montants, pavillon
            Shapes.Soft(0, 0.84f, -0.92f, 1.9f, 0.3f, 0.56f, 0.12f, trim);
            Shapes.Soft(0, 0.99f, -0.98f, 1.84f, 0.05f, 0.34f, 0.02f, soft);
            Shapes.Soft(0, 0.86f, -1.75f, 1.8f, 0.12f, 1.2f, 0.05f, C(0x8a3444));
            Shapes.Soft(0, 1.95f, -0.5f, 2.0f, 0.14f, 0.5f, 0.05f, soft);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Rod(s * 0.95f, 0.95f, -1.08f, s * 0.86f, 1.92f, -0.6f, 0.05f, trim);
                Shapes.Soft(s * 0.98f, 0.72f, -0.2f, 0.12f, 0.6f, 1.6f, 0.05f, trim);
            }
            Gfx.Box(0, 1.8f, -0.66f, 0.3f, 0.09f, 0.035f, soft);                     // rétroviseur
            Gfx.Box(0, 1.8f, -0.638f, 0.27f, 0.065f, 0.005f, C(0x4a5a7a));
            Shapes.Rod(0.02f, 1.74f, -0.66f, 0.02f, 1.55f + (float)Math.Sin(time * 3) * 0.01f, -0.66f + (float)Math.Sin(time * 2.3f) * 0.02f, 0.004f, C(0x8a8ca4));
            Shapes.Soft(0.02f + (float)Math.Sin(time * 2.6f) * 0.02f, 1.52f, -0.66f, 0.09f, 0.04f, 0.02f, 0.008f, C(0x8a5a3c)); // le porte-clés bateau
            // compteurs
            for (int i = 0; i < 2; i++)
            {
                float x = -0.42f + i * 0.24f;
                Shapes.Ring(x, 0.93f, -0.615f, 0.085f, 0.008f, C(0x8a8ca4), 0, 20);
                Shapes.Ball(x, 0.93f, -0.625f, 0.08f, 0.08f, 0.01f, Glow(0x0c1420), 18);
                double a = 2.6 - (i == 0 ? 1.9 + Math.Sin(time * 0.7) * 0.15 : 1.2 + Math.Sin(time * 1.9) * 0.25);
                Shapes.Rod(x, 0.93f, -0.608f, x + (float)Math.Cos(a) * 0.065f, 0.93f + (float)Math.Sin(a) * 0.065f, -0.608f, 0.005f, 0.002f, Glow(0xff5a40), 5);
            }
            Shapes.Soft(0.25f, 0.9f, -0.565f, 0.45f, 0.26f, 0.045f, 0.018f, C(0x0c0c14), -6);   // écran central
            Shapes.Soft(0.52f, 1.17f, -0.55f, 0.19f, 0.33f, 0.03f, 0.014f, C(0x0c0c14), -12);     // téléphone
            Shapes.Rod(0.52f, 1.02f, -0.57f, 0.5f, 0.96f, -0.68f, 0.018f, C(0x22242f));
            Interior.Draw(time);

            // volant incliné, mains et avant-bras qui le suivent
            const float cx = -0.3f, cy = 0.98f, cz = -0.44f;
            Shapes.Rod(cx, cy - 0.08f, cz - 0.24f, cx, cy, cz, 0.035f, soft);
            double rot = wheelAngle * Math.PI / 180;
            Func<double, float, float[]> on = (a, r) =>
            {
                float x = (float)Math.Cos(a + rot) * r, y = (float)Math.Sin(a + rot) * r;
                return new[] { cx + x, cy + y * 0.9f, cz - y * 0.42f };
            };
            for (int i = 0; i < 40; i++)
            {
                var a = on(i * Math.PI / 20, 0.25f);
                var b = on((i + 1) * Math.PI / 20, 0.25f);
                Shapes.Rod(a[0], a[1], a[2], b[0], b[1], b[2], 0.027f, 0.027f, soft, 8);
            }
            foreach (double spoke in new[] { 0.0, Math.PI, -Math.PI / 2 })
            {
                var e = on(spoke, 0.25f);
                Shapes.Rod(cx, cy, cz, e[0], e[1], e[2], 0.022f, trim);
            }
            Shapes.Ball(cx, cy, cz, 0.07f, 0.065f, 0.04f, trim, 16);
            foreach (int s in new[] { -1, 1 })
            {
                double a = s < 0 ? Math.PI * 0.86 : Math.PI * 0.14;
                var h = on(a, 0.255f);
                float ex = cx + s * 0.38f, ey = 0.68f, ez = 0.1f; // coude
                Shapes.Rod(ex, ey, ez, h[0] + s * 0.02f, h[1] - 0.03f, h[2] + 0.06f, 0.075f, 0.048f, sleeve, 12);
                Shapes.Rod(h[0] + s * 0.02f, h[1] - 0.03f, h[2] + 0.06f, h[0], h[1], h[2] + 0.015f, 0.04f, 0.038f, skin, 10);
                Shapes.Ball(h[0], h[1], h[2] + 0.02f, 0.052f, 0.06f, 0.035f, skin);
                for (int f = 0; f < 4; f++)
                {
                    var p = on(a + (f - 1.5) * 0.1, 0.285f);
                    var q = on(a + (f - 1.5) * 0.11, 0.245f);
                    Shapes.Rod(p[0], p[1], p[2] + 0.025f, q[0], q[1], q[2] - 0.03f, 0.014f, 0.012f, skin, 6);
                }
            }
            // essuie-glaces
            foreach (float px in new[] { -0.55f, 0.3f })
            {
                double a = 0.25 + wiper * 1.9;
                Shapes.Rod(px, 1.0f, -1.1f, px + (float)Math.Cos(a) * 0.62f, 1.0f + (float)Math.Sin(a) * 0.55f, -1.1f + (float)Math.Sin(a) * 0.26f, 0.012f, C(0x0c0c14));
            }
        }

        // gouttes sur le pare-brise, effacées à chaque passage des essuie-glaces
        public static void Drops(float time)
        {
            var r = new Random(17);
            float age = (time % 1.6f) / 1.6f;
            GL.glBegin(GL.QUADS);
            for (int i = 0; i < 90; i++)
            {
                float u = (float)r.NextDouble(), v = (float)r.NextDouble(), born = (float)r.NextDouble();
                if (born > age) continue;
                float x = -0.85f + u * 1.7f, y = 1.05f + v * 0.72f, z = -1.08f + v * 0.42f, s = 0.006f + born * 0.008f;
                Gfx.Color(new Col(0.55f, 0.65f, 0.9f, 0.3f));
                GL.glVertex3f(x, y + s, z); GL.glVertex3f(x + s * 0.7f, y, z); GL.glVertex3f(x, y - s * 1.4f, z); GL.glVertex3f(x - s * 0.7f, y, z);
            }
            GL.glEnd();
        }
    }
}
