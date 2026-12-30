// Les objets du monde, et tout ce qui habille chaque lieu (aucun rôle dans les énigmes).
using System;

namespace Nameless
{
    static class Props
    {
        static Col C(int rgb) { return new Col(rgb); }

        public static void LampPost(float x, float z, int glow = 0xffd58a)
        {
            var iron = C(0x2a2c3d);
            Gfx.Cyl(x, 0, z, 0.2f, 0.17f, 0.1f, iron);
            Gfx.Cyl(x, 0.1f, z, 0.13f, 0.08f, 0.35f, iron);
            Gfx.Cyl(x, 0.45f, z, 0.065f, 0.045f, 2.9f, iron, 10);
            foreach (float y in new[] { 0.55f, 1.6f, 3.2f }) Gfx.Cyl(x, y, z, 0.095f, 0.095f, 0.06f, iron, 10);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Rod(x, 3.0f, z, x + s * 0.22f, 3.32f, z, 0.022f, iron);
                Shapes.Ball(x + s * 0.23f, 3.34f, z, 0.045f, iron);
            }
            Gfx.Cyl(x, 3.35f, z, 0.13f, 0.22f, 0.38f, Gfx.Glow(glow), 6);
            for (int i = 0; i < 6; i++)
            {
                float co = (float)Math.Cos(i * Math.PI / 3), si = (float)Math.Sin(i * Math.PI / 3);
                Shapes.Rod(x + co * 0.135f, 3.35f, z + si * 0.135f, x + co * 0.225f, 3.73f, z + si * 0.225f, 0.013f, iron);
            }
            Gfx.Cyl(x, 3.73f, z, 0.31f, 0.05f, 0.2f, iron, 6);
            Shapes.Ball(x, 3.97f, z, 0.055f, iron);
        }

        // les arbres sont animés : on note leur place, la scène les dessine à chaque image
        public static readonly System.Collections.Generic.List<float[]> Planted = new System.Collections.Generic.List<float[]>();
        public static void Tree(float x, float z, float s) { Planted.Add(new[] { x, z, s }); }
        public static void Car(Col body, bool wreck, float spin = 0, float steer = 0)
        {
            var black = C(0x12111a);
            var chrome = C(0x9a9cb0);
            Shapes.Soft(0, 0.64f, 0, 1.85f, 0.52f, 4.15f, 0.2f, body);
            Shapes.Soft(0, 0.46f, 0, 1.9f, 0.16f, 4.0f, 0.06f, body.Mul(0.55f));
            var seat = C(0x2a2438);
            foreach (int sx in new[] { -1, 1 })
            {
                Shapes.Soft(sx * 0.42f, 0.98f, 0.45f, 0.55f, 0.66f, 0.16f, 0.07f, seat);
                Shapes.Soft(sx * 0.42f, 1.3f, 0.47f, 0.26f, 0.17f, 0.11f, 0.05f, seat);
            }
            Shapes.Soft(0, 0.98f, 1.22f, 1.5f, 0.55f, 0.16f, 0.07f, seat);
            Shapes.Soft(0, 0.93f, -0.6f, 1.6f, 0.1f, 0.3f, 0.04f, seat);
            Shapes.Ring(-0.42f, 1.03f, -0.3f, 0.19f, 0.025f, black, 0, 18);
            if (!wreck) // la silhouette au volant
            {
                Shapes.Ball(-0.42f, 1.02f, 0.2f, 0.25f, 0.27f, 0.16f, C(0x3a4a6a));
                Shapes.Ball(-0.42f, 1.24f, 0.18f, 0.11f, 0.125f, 0.11f, C(0xd9a889));
                Shapes.Ball(-0.42f, 1.27f, 0.2f, 0.12f, 0.115f, 0.12f, C(0x3a2418));
                foreach (int k in new[] { -1, 1 }) Shapes.Rod(-0.42f + k * 0.2f, 1.08f, 0.15f, -0.42f + k * 0.17f, 1.04f, -0.29f, 0.06f, 0.04f, C(0x3a4a6a), 8);
            }
            Shapes.Soft(0, 1.38f, 0.45f, 1.72f, 0.14f, 1.72f, 0.07f, body);
            foreach (int sx in new[] { -1, 1 })
            {
                Shapes.Rod(sx * 0.8f, 0.88f, -0.72f, sx * 0.78f, 1.34f, -0.34f, 0.055f, body);
                Shapes.Rod(sx * 0.83f, 0.88f, 0.42f, sx * 0.83f, 1.34f, 0.42f, 0.05f, body);
                Shapes.Rod(sx * 0.8f, 0.88f, 1.42f, sx * 0.78f, 1.34f, 1.26f, 0.065f, body);
                Gfx.Box(sx * 0.93f, 0.66f, 0.42f, 0.012f, 0.42f, 0.025f, body.Mul(0.5f));
                foreach (float hz in new[] { 0.1f, 1.05f }) Gfx.Box(sx * 0.935f, 0.82f, hz, 0.02f, 0.035f, 0.17f, chrome);
                Shapes.Rod(sx * 0.86f, 0.94f, -0.68f, sx * 1.02f, 0.98f, -0.68f, 0.022f, black);
                Shapes.Soft(sx * 1.08f, 1.0f, -0.68f, 0.14f, 0.13f, 0.17f, 0.045f, body);
                foreach (float z in new[] { -1.35f, 1.35f })
                {
                    GL.glPushMatrix();
                    GL.glTranslatef(sx * 0.9f, 0.36f, z);
                    for (int i = 0; i < 8; i++) // passage de roue
                    {
                        double a = i * Math.PI / 8, b = (i + 1) * Math.PI / 8;
                        Shapes.Rod(sx * 0.04f, (float)Math.Sin(a) * 0.43f, (float)Math.Cos(a) * 0.43f, sx * 0.04f, (float)Math.Sin(b) * 0.43f, (float)Math.Cos(b) * 0.43f, 0.045f, body.Mul(0.55f));
                    }
                    if (z < 0) GL.glRotatef(steer, 0, 1, 0);
                    GL.glRotatef(spin, 1, 0, 0);
                    GL.glRotatef(90, 0, 0, 1);
                    Gfx.Cyl(0, -0.15f, 0, 0.36f, 0.36f, 0.3f, black, 22);
                    Gfx.Cyl(0, -0.165f, 0, 0.21f, 0.21f, 0.33f, chrome, 16);
                    Gfx.Cyl(0, -0.175f, 0, 0.07f, 0.07f, 0.35f, black, 10);
                    for (int i = 0; i < 5; i++)
                    {
                        float co = (float)Math.Cos(i * 1.2566f) * 0.13f, si = (float)Math.Sin(i * 1.2566f) * 0.13f;
                        Gfx.Cyl(co, -0.17f, si, 0.035f, 0.035f, 0.34f, black, 8);
                    }
                    GL.glPopMatrix();
                }
                Shapes.Ball(sx * 0.62f, 0.7f, -2.06f, 0.18f, 0.1f, 0.05f, Gfx.Glow(wreck && sx < 0 ? 0x554e40 : 0xfff2b8));
                Shapes.Soft(sx * 0.66f, 0.72f, 2.07f, 0.3f, 0.15f, 0.05f, 0.02f, Gfx.Glow(0xd8323c));
                Gfx.Box(sx * 0.66f, 0.62f, 2.08f, 0.3f, 0.04f, 0.04f, Gfx.Glow(0xe89a3a));
            }
            foreach (float z in new[] { -2.09f, 2.09f }) Shapes.Soft(0, 0.47f, z, 1.82f, 0.17f, 0.14f, 0.05f, chrome);
            for (int i = 0; i < 3; i++) Gfx.Box(0, 0.62f + i * 0.055f, -2.085f, 0.55f, 0.022f, 0.01f, black);
            Gfx.Box(0, 0.62f, 2.085f, 0.52f, 0.13f, 0.012f, C(0xe8e6da));
            for (int i = 0; i < 7; i++) Gfx.Box(-0.18f + i * 0.06f, 0.62f, 2.093f, 0.032f, 0.07f, 0.005f, black);
            Shapes.Rod(-0.45f, 0.9f, -0.68f, -0.05f, 1.02f, -0.6f, 0.01f, black);
            Shapes.Rod(0.7f, 1.45f, 1.1f, 0.78f, 1.85f, 1.35f, 0.008f, black);
            if (wreck)
            {
                GL.glPushMatrix(); GL.glTranslatef(0.1f, 1.02f, -1.5f); GL.glRotatef(24, 1, 0, 0.25f);
                Shapes.Soft(0, 0, 0, 1.72f, 0.08f, 1.1f, 0.03f, body.Mul(0.85f));
                GL.glPopMatrix();
                var crack = Gfx.Glow(0xd8f0ff);
                for (int i = 0; i < 9; i++)
                    Shapes.Rod(-0.3f, 1.12f, -0.665f, -0.3f + (float)Math.Cos(i * 0.7f) * 0.36f, 1.12f + (float)Math.Sin(i * 0.7f) * 0.2f, -0.665f, 0.005f, crack);
            }
        }

        public static void Bed(float x, float z)
        {
            var steel = C(0xb9c2cf);
            Shapes.Soft(x, 0.45f, z, 1.3f, 0.16f, 2.4f, 0.04f, steel);
            Shapes.Soft(x, 0.65f, z, 1.2f, 0.24f, 2.3f, 0.09f, C(0xe6ebf2));
            Shapes.Soft(x, 0.77f, z - 0.35f, 1.27f, 0.1f, 1.6f, 0.05f, C(0x5c83b8));
            Shapes.Soft(x, 0.82f, z + 0.42f, 1.29f, 0.07f, 0.24f, 0.03f, C(0xf4f4f8));
            Shapes.Soft(x, 0.86f, z + 0.85f, 0.82f, 0.18f, 0.44f, 0.09f, C(0xf4f4f8));
            foreach (int a in new[] { -1, 1 })
            {
                foreach (float end in new[] { -1.22f, 1.22f })
                {
                    float top = end > 0 ? 1.3f : 0.95f;
                    Shapes.Rod(x + a * 0.66f, 0.1f, z + end, x + a * 0.66f, top, z + end, 0.035f, steel);
                    Shapes.Ball(x + a * 0.66f, top, z + end, 0.055f, steel);
                    Shapes.Ball(x + a * 0.66f, 0.08f, z + end, 0.08f, C(0x22242f));
                }
                Shapes.Rod(x + a * 0.67f, 0.92f, z - 0.3f, x + a * 0.67f, 0.92f, z + 0.9f, 0.022f, steel);
                for (int i = 0; i < 4; i++) Shapes.Rod(x + a * 0.67f, 0.5f, z - 0.3f + i * 0.4f, x + a * 0.67f, 0.92f, z - 0.3f + i * 0.4f, 0.016f, steel);
            }
            foreach (float end in new[] { -1.22f, 1.22f })
                for (int i = 0; i < 2; i++)
                    Shapes.Rod(x - 0.66f, (end > 0 ? 1.0f : 0.68f) + i * 0.22f, z + end, x + 0.66f, (end > 0 ? 1.0f : 0.68f) + i * 0.22f, z + end, 0.028f, steel);
        }

        public static void Bench(float x, float z)
        {
            var wood = C(0x8a5a3c);
            var iron = C(0x23242f);
            Gfx.Material(1);
            for (int i = 0; i < 4; i++) Shapes.Soft(x, 0.48f, z - 0.2f + i * 0.135f, 2.2f, 0.045f, 0.115f, 0.018f, wood.Mul(0.93f + (i % 2) * 0.12f));
            foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { 0.68f, 0.85f, 1.02f }) Shapes.Ball(x + s * 0.95f, y, z + 0.265f + (y - 0.68f) * 0.15f, 0.016f, iron, 6);
            for (int i = 0; i < 3; i++) Shapes.Soft(x, 0.68f + i * 0.17f, z + 0.29f + i * 0.025f, 2.2f, 0.13f, 0.045f, 0.015f, wood.Mul(1.08f));
            foreach (int s in new[] { -1, 1 })
            {
                float px = x + s * 0.95f;
                Shapes.Rod(px, 0, z - 0.22f, px, 0.46f, z - 0.16f, 0.035f, iron);
                Shapes.Rod(px, 0, z + 0.32f, px, 1.08f, z + 0.35f, 0.035f, iron);
                Shapes.Rod(px, 0.68f, z - 0.2f, px, 0.68f, z + 0.3f, 0.03f, iron);
                Shapes.Rod(px, 0.46f, z - 0.2f, px, 0.68f, z - 0.2f, 0.028f, iron);
                Shapes.Ring(px, 0.71f, z - 0.22f, 0.035f, 0.022f, iron, 2, 12); // l'accoudoir en volute
                Shapes.Rod(px, 0.14f, z - 0.19f, px, 0.14f, z + 0.33f, 0.02f, iron);
            }
            Gfx.Material(0);
        }

        static void Window(float x, float y, float z, float w, float h, bool lit, Col shutter)
        {
            var frame = C(0xe2d8c8);
            Gfx.Box(x, y, z, w, h, 0.05f, lit ? Gfx.Glow(0xffc86a) : C(0x26304f));
            foreach (int s in new[] { -1, 1 })
            {
                Gfx.Box(x + s * w / 2, y, z + 0.03f, 0.06f, h + 0.06f, 0.05f, frame);
                Gfx.Box(x, y + s * h / 2, z + 0.03f, w + 0.06f, 0.06f, 0.05f, frame);
                float sx = x + s * (w / 2 + 0.2f);
                Gfx.Box(sx, y, z + 0.02f, 0.3f, h, 0.06f, shutter);
                for (int i = 0; i < 5; i++) Gfx.Box(sx, y - h * 0.38f + i * h * 0.19f, z + 0.06f, 0.24f, 0.025f, 0.02f, shutter.Mul(0.7f));
            }
            Gfx.Box(x, y, z + 0.032f, 0.035f, h, 0.03f, frame);
            Gfx.Box(x, y, z + 0.032f, w, 0.035f, 0.03f, frame);
            Shapes.Soft(x, y - h / 2 - 0.07f, z + 0.09f, w + 0.18f, 0.09f, 0.18f, 0.025f, frame);
            Shapes.Soft(x, y - h / 2 - 0.16f, z + 0.12f, w, 0.13f, 0.16f, 0.03f, C(0x7a4a34));
            for (int i = 0; i < 6; i++)
            {
                Shapes.Ball(x - w * 0.42f + i * w * 0.17f, y - h / 2 - 0.07f, z + 0.17f, 0.065f, C(0x2f6a4a), 8);
                Shapes.Ball(x - w * 0.4f + i * w * 0.17f, y - h / 2 - 0.02f, z + 0.2f, 0.035f, C(i % 2 == 0 ? 0xe0566a : 0xf2c14e), 8);
            }
        }

        public static void House(float x, float z, float w, float h, int wall, int roof, int windows)
        {
            var wc = C(wall);
            Gfx.Box(x, h / 2, z, w, h, 3, wc);
            Gfx.Box(x, 0.22f, z, w + 0.1f, 0.44f, 3.1f, C(0x4a4660));
            for (int i = 0; i < 9; i++) // moellons
                Shapes.Soft(x - w / 2 + 0.25f + i * (w - 0.5f) / 8, 0.22f + (i % 2) * 0.05f, z + 1.56f, 0.34f, 0.2f, 0.05f, 0.02f, C(0x5e5874));
            foreach (int s in new[] { -1, 1 }) Gfx.Box(x + s * (w / 2 - 0.04f), h / 2, z + 1.51f, 0.14f, h, 0.06f, wc.Mul(0.7f));
            Shapes.Gable(x, h, z, w, w * 0.3f, 3, C(roof), wc.Mul(0.9f));
            Shapes.Ball(x, h + w * 0.12f, z + 1.52f, 0.24f, 0.24f, 0.03f, (windows & 1) != 0 ? Gfx.Glow(0xffd88a) : C(0x26304f));
            Shapes.Ring(x, h + w * 0.12f, z + 1.55f, 0.25f, 0.028f, C(0xe2d8c8), 0, 16);
            Gfx.Box(x + w * 0.28f, h + w * 0.22f, z - 0.5f, 0.45f, w * 0.34f, 0.45f, C(0x7a4648));
            Gfx.Box(x + w * 0.28f, h + w * 0.39f, z - 0.5f, 0.58f, 0.1f, 0.58f, C(0x4a3040));
            Gfx.Cyl(x + w * 0.28f, h + w * 0.39f, z - 0.5f, 0.1f, 0.09f, 0.28f, C(0x9a5a48), 10);
            // porte
            Shapes.Soft(x, 0.95f, z + 1.52f, 0.92f, 1.9f, 0.08f, 0.03f, C(0x3d2b3f));
            foreach (float y in new[] { 0.55f, 1.35f }) Shapes.Soft(x, y, z + 1.57f, 0.6f, 0.55f, 0.03f, 0.012f, C(0x553a55));
            Shapes.Ball(x + 0.3f, 0.95f, z + 1.61f, 0.045f, Gfx.Glow(0xf2c14e), 8);
            foreach (int s in new[] { -1, 1 }) Gfx.Box(x + s * 0.52f, 1.0f, z + 1.55f, 0.1f, 2.0f, 0.1f, C(0xe2d8c8));
            Gfx.Box(x, 2.04f, z + 1.55f, 1.16f, 0.12f, 0.14f, C(0xe2d8c8));
            Shapes.Soft(x, 0.05f, z + 1.78f, 1.3f, 0.1f, 0.5f, 0.02f, C(0x6a6478));
            var shutter = C(roof == 0x2a3a58 ? 0x8a3a4a : 0x2f6a7a);
            float off = Math.Max(1.3f, w * 0.3f);
            if (off + 0.75f <= w / 2 + 0.1f || w >= 3.5f)
                foreach (int s in new[] { -1, 1 })
                    Window(x + s * Math.Min(off, w / 2 - 0.62f), h * 0.58f, z + 1.52f, 0.56f, 0.76f, (windows & (s < 0 ? 1 : 2)) != 0, shutter);
        }
    }

    static class Decor
    {
        static Col C(int rgb) { return new Col(rgb); }
        static Col Glow(int rgb) { return Gfx.Glow(rgb); }

        public static void Dress(Scene s, Game g)
        {
            if (Chapters.Has(s.Key)) { Faces(s); return; }
            switch (s.Key)
            {
                case "prologue": Roadside(s, -320, 50); break;
                case "crash": Roadside(s, -60, 60); break;
                case "hopital": Hospital(s); break;
                case "gare": Station(s); break;
                case "port": Harbour(s); break;
                case "maison": Home(s); break;
                default: Garden(s); break;
            }
            Life(s, g);
            Faces(s);
        }

        static void Then(Scene s, Action<float> more)
        {
            var old = s.Dynamic;
            s.Dynamic = time => { if (old != null) old(time); more(time); };
        }

        // ------------------------------------------------------------ tout ce qui vit
        static void Life(Scene s, Game g)
        {
            float clock = -1, open = 0;
            Func<float, float> delta = time => { float d = clock < 0 ? 0 : Math.Max(0, Math.Min(0.05f, time - clock)); clock = time; return d; };
            switch (s.Key)
            {
                case "crash":
                {
                    float spin = 0;
                    Then(s, time =>
                    {
                        float dt = delta(time);
                        open += dt;
                        spin += dt * 540 * (float)Math.Exp(-open * 0.06f); // la roue tourne encore
                        GL.glPushMatrix(); GL.glTranslatef(-4.8f, 0, -3.2f); GL.glRotatef(38, 0, 1, 0);
                        Props.Car(new Col(0xb8434f), true, spin % 360, 24);
                        GL.glPopMatrix();
                    });
                    s.Overlay = time =>
                    {
                        GL.glPushMatrix(); GL.glTranslatef(-4.8f, 0, -3.2f); GL.glRotatef(38, 0, 1, 0);
                        Glass.Exterior(time * 0.8f, true);
                        GL.glPopMatrix();
                    };
                    s.Effects = time =>
                    {
                        if (time % 0.9f < 0.45f) // feux de détresse
                        {
                            double a = 38 * Math.PI / 180;
                            foreach (int k in new[] { -1, 1 })
                            {
                                float lx = k * 0.66f, lz = 2.15f;
                                Vehicles.Halo(s.Cam, -4.8f + (float)(lx * Math.Cos(a) + lz * Math.Sin(a)), 0.72f, -3.2f + (float)(-lx * Math.Sin(a) + lz * Math.Cos(a)), 0.55f, new Col(1, 0.55f, 0.1f, 0.6f));
                            }
                        }
                        var r = new Random(12);
                        GL.glBegin(GL.LINES);
                        for (int i = 0; i < 70; i++) // ronds dans les flaques
                        {
                            float x = (float)r.NextDouble() * 9 - 4.5f, z = (float)r.NextDouble() * 18 - 6, k = (time * 1.4f + (float)r.NextDouble()) % 1;
                            Gfx.Color(new Col(0.5f, 0.6f, 0.9f, 0.4f * (1 - k)));
                            for (int j = 0; j < 12; j++)
                            {
                                double a = j * Math.PI / 6, b = (j + 1) * Math.PI / 6;
                                GL.glVertex3f(x + (float)Math.Cos(a) * k * 0.2f, 0.03f, z + (float)Math.Sin(a) * k * 0.2f);
                                GL.glVertex3f(x + (float)Math.Cos(b) * k * 0.2f, 0.03f, z + (float)Math.Sin(b) * k * 0.2f);
                            }
                        }
                        GL.glEnd();
                    };
                    break;
                }
                case "hopital":
                    Then(s, time => // la porte du casier pivote, le rideau respire, le goutte-à-goutte tombe
                    {
                        open = Math.Max(0, Math.Min(1, open + (g.Has("mem1") ? delta(time) * 0.8f : 0)));
                        float k = open * open * (3 - 2 * open);
                        if (g.Has("mem1")) Gfx.Box(3.19f, 1.0f, 8.6f, 0.012f, 1.9f, 0.8f, Gfx.Glow(0x0e1a28));
                        GL.glPushMatrix(); GL.glTranslatef(3.17f, 0, 9.03f); GL.glRotatef(-k * 112, 0, 1, 0);
                        Gfx.Box(0, 1.0f, -0.43f, 0.035f, 1.92f, 0.84f, C(0x4a7f9c));
                        for (int i = 0; i < 4; i++) Gfx.Box(-0.022f, 1.72f - i * 0.07f, -0.43f, 0.008f, 0.025f, 0.45f, C(0x2a4a60));
                        Gfx.Box(-0.03f, 1.2f, -0.72f, 0.03f, 0.2f, 0.07f, Glow(0xf2c14e));
                        GL.glPopMatrix();
                        float drop = (time * 0.9f) % 1;
                        Shapes.Ball(-3.62f, 1.58f - drop * drop * 0.22f, 6.2f, 0.012f, 0.02f, 0.012f, Glow(0x9fd8ee), 8);
                    });
                    break;
                case "gare":
                    Then(s, time => // un papier emporté par le vent
                    {
                        float k = (time * 0.09f) % 1, x = -14 + k * 28;
                        GL.glPushMatrix();
                        GL.glTranslatef(x, 0.08f + Math.Abs((float)Math.Sin(time * 2.3f)) * 0.45f, 0.8f + (float)Math.Sin(time * 0.7f) * 1.2f);
                        GL.glRotatef(time * 230, 0.6f, 0.3f, 1);
                        Gfx.Box(0, 0, 0, 0.26f, 0.008f, 0.19f, Glow(0xc8c4d4));
                        GL.glPopMatrix();
                    });
                    break;
                case "port":
                    Then(s, time =>
                    {
                        foreach (var boat in new[] { new float[] { -7.5f, -8.2f, 2.8f, 0.55f, 1.2f, 0 }, new float[] { 7.8f, -7.8f, 2.4f, 0.5f, 1.1f, 2 } })
                        {
                            GL.glPushMatrix();
                            GL.glTranslatef(boat[0], -0.6f + (float)Math.Sin(time * 1.2f + boat[5]) * 0.08f, boat[1]);
                            GL.glRotatef((float)Math.Sin(time * 0.9f + boat[5]) * 6, 1, 0, 0);
                            GL.glRotatef((float)Math.Sin(time * 0.6f + boat[5]) * 3, 0, 0, 1);
                            Shapes.Hull(0, 0, 0, boat[2], boat[3], boat[4], new Col(boat[5] == 0 ? 0xb8434f : 0x3a9a8a), true);
                            Shapes.Rod(0, 0.2f, 0, 0, 1.6f, 0, 0.03f, C(0x6a4a38));
                            Gfx.Box(0.2f, 1.45f + (float)Math.Sin(time * 4 + boat[5]) * 0.02f, (float)Math.Sin(time * 5) * 0.04f, 0.36f, 0.2f, 0.012f, C(0xf2c14e), (float)Math.Sin(time * 3.4f) * 14);
                            GL.glPopMatrix();
                        }
                        for (int i = 0; i < 3; i++) // mouettes
                        {
                            float a = time * (0.16f + i * 0.03f) + i * 2.1f, flap = (float)Math.Sin(time * 5 + i) * 0.22f;
                            float x = (float)Math.Cos(a) * (8 + i * 2), z = -9 + (float)Math.Sin(a) * 5, y = 5.5f + i * 0.8f + (float)Math.Sin(a * 3) * 0.4f;
                            float fx = -(float)Math.Sin(a), fz = (float)Math.Cos(a);
                            Shapes.Ball(x, y, z, 0.11f, 0.09f, 0.11f, C(0xdcd8e8), 10);
                            foreach (int k in new[] { -1, 1 })
                            {
                                Shapes.Rod(x, y, z, x - k * fz * 0.42f, y + flap, z + k * fx * 0.42f, 0.04f, 0.02f, C(0xdcd8e8), 6);
                                Shapes.Rod(x - k * fz * 0.42f, y + flap, z + k * fx * 0.42f, x - k * fz * 0.8f - fx * 0.2f, y + flap * 0.4f, z + k * fx * 0.8f - fz * 0.2f, 0.02f, 0.005f, C(0x8a86a8), 5);
                            }
                        }
                    });
                    break;
                case "maison":
                {
                    var fire = s.Lamps.Find(l => l.X == 5 && l.Z == 1.5f);
                    var window = s.Lamps.Find(l => l.X == 0 && l.Z == -4.2f);
                    Then(s, time =>
                    {
                        float dt = delta(time);
                        // la flamme et la lampe vacillent
                        float f = 0.82f + 0.11f * (float)Math.Sin(time * 11) + 0.07f * (float)Math.Sin(time * 23);
                        if (fire != null) fire.C = new Col(0x944628).Mul(f);
                        if (window != null) window.C = new Col(0xa87038).Mul(0.95f + 0.05f * (float)Math.Sin(time * 7));
                        // rideaux dans le courant d'air
                        Shapes.Rod(-6, 2.82f, -4.82f, 6, 2.82f, -4.82f, 0.03f, C(0xd9a04a));
                        foreach (int k in new[] { -1, 1 })
                            for (int i = 0; i < 6; i++)
                            {
                                float sway = (float)Math.Sin(time * 1.3f + i * 0.8f + k) * 0.05f * (1 + i * 0.25f);
                                float x = k * (5.85f - i * 0.14f);
                                Shapes.Rod(x, 2.8f, -4.82f + (i % 2) * 0.07f, x + sway, 0.55f, -4.82f + (i % 2) * 0.07f + Math.Abs(sway), 0.075f, 0.11f, C(i % 2 == 0 ? 0xb8434f : 0x9a3444), 8);
                            }
                        // le chat respire, sa queue bat, une oreille frémit
                        var fur = C(0xd9873a);
                        float breath = 1 + (float)Math.Sin(time * 2.2f) * 0.05f;
                        Shapes.Ball(3.55f, 0.83f, 3.45f, 0.26f * breath, 0.15f * breath, 0.2f * breath, fur, 18);
                        Shapes.Ball(3.32f, 0.86f, 3.32f, 0.12f, 0.11f, 0.11f, fur, 16);
                        foreach (int k in new[] { -1, 1 })
                        {
                            float twitch = k > 0 && time % 4.3f < 0.25f ? (float)Math.Sin(time * 40) * 0.025f : 0;
                            Shapes.Rod(3.32f + k * 0.065f, 0.93f, 3.32f, 3.32f + k * 0.08f + twitch, 1.01f, 3.32f, 0.04f, 0.003f, fur, 6);
                            Shapes.Rod(3.32f + k * 0.02f, 0.87f, 3.215f, 3.32f + k * 0.07f, 0.865f, 3.225f, 0.006f, C(0x3a2418));
                        }
                        float tail = (float)Math.Sin(time * 1.7f) * 0.12f;
                        Shapes.Rod(3.75f, 0.8f, 3.5f, 3.72f + tail * 0.5f, 0.76f, 3.3f, 0.05f, 0.042f, fur, 8);
                        Shapes.Rod(3.72f + tail * 0.5f, 0.76f, 3.3f, 3.55f + tail, 0.77f + Math.Abs(tail) * 0.4f, 3.2f, 0.042f, 0.025f, fur, 8);
                        // balancier de l'horloge
                        float swing = (float)Math.Sin(time * 3.14f) * 0.07f;
                        Shapes.Rod(5.48f, 1.92f, 1.5f, 5.48f, 1.74f, 1.5f + swing, 0.007f, C(0xd9a04a));
                        Shapes.Ball(5.48f, 1.73f, 1.5f + swing, 0.012f, 0.035f, 0.035f, Glow(0xf2c14e), 10);
                        // le tiroir du milieu glisse après la clé
                        if (g.Has("mem7"))
                        {
                            open = Math.Min(1, open + dt * 0.7f);
                            float o = open * open * (3 - 2 * open) * 0.42f;
                            Gfx.Box(-4.9f, 0.62f, -2, 0.012f, 0.24f, 1.56f, Glow(0x1a0e10));
                            Gfx.Box(-4.89f + o / 2, 0.5f, -2, o, 0.03f, 1.5f, C(0x7a4a34));
                            Gfx.Box(-4.87f + o, 0.62f, -2, 0.05f, 0.27f, 1.6f, C(0x9e6a4c));
                            Shapes.Ball(-4.82f + o, 0.62f, -2, 0.05f, Glow(0xe0b050), 8);
                            if (o > 0.2f) Gfx.Box(-4.9f + o * 0.6f, 0.53f, -2.1f, 0.2f, 0.01f, 0.3f, Glow(0xf0e8d0), 18);
                        }
                    });
                    break;
                }
            }
        }

        static void Faces(Scene s)
        {
            foreach (var npc in s.Npcs)
            {
                var n = npc;
                var fill = new Lamp { X = n.X, Y = 2.3f, Z = n.Z, C = C(0x6a4c3c), Range = 3.2f };
                s.Lamps.Add(fill);
                var old = s.Dynamic;
                s.Dynamic = time =>
                {
                    if (old != null) old(time);
                    if (s.Cam == null) return;
                    float dx = s.Cam.X - n.X, dz = s.Cam.Z - n.Z, d = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dz * dz));
                    fill.X = n.X + dx / d; fill.Z = n.Z + dz / d; // placée de notre côté
                };
            }
        }

        // ------------------------------------------------------------ petits objets
        static void Rock(float x, float z, float r)
        {
            Shapes.Ball(x, r * 0.35f, z, r, r * 0.7f, r * 0.85f, C(0x4a4a66), 8);
            Shapes.Ball(x + r * 0.7f, r * 0.2f, z + r * 0.3f, r * 0.5f, r * 0.4f, r * 0.5f, C(0x3c3e58), 8);
        }

        static void Bush(float x, float z, float r)
        {
            for (int i = 0; i < 4; i++)
                Shapes.Ball(x + (float)Math.Cos(i * 1.7f) * r * 0.6f, r * 0.55f + (i % 2) * r * 0.25f, z + (float)Math.Sin(i * 1.7f) * r * 0.6f, r * 0.62f, C(i % 2 == 0 ? 0x1f4a40 : 0x26584a), 10);
        }

        static void Grass(float x, float z, Col c)
        {
            for (int i = -2; i <= 2; i++) Shapes.Rod(x + i * 0.03f, 0, z, x + i * 0.085f, 0.2f - Math.Abs(i) * 0.035f, z + (i % 2) * 0.05f, 0.015f, 0.002f, c, 4);
        }

        static void Barrel(float x, float z)
        {
            var wood = C(0x8a5a3c);
            Gfx.Cyl(x, 0, z, 0.3f, 0.38f, 0.42f, wood, 16);
            Gfx.Cyl(x, 0.42f, z, 0.38f, 0.3f, 0.42f, wood, 16);
            foreach (float y in new[] { 0.1f, 0.4f, 0.72f }) Shapes.Ring(x, y, z, y == 0.4f ? 0.38f : 0.34f, 0.022f, C(0x3a3a4a), 1, 18);
        }

        static void Crate(float x, float y, float z, float size, float turn) { Furnish.Crate(x, y, z, size, turn); }

        static void Suitcase(float x, float y, float z, int color, float turn)
        {
            GL.glPushMatrix(); GL.glTranslatef(x, y, z); GL.glRotatef(turn, 0, 1, 0);
            Shapes.Soft(0, 0.18f, 0, 0.66f, 0.36f, 0.24f, 0.06f, C(color));
            foreach (float px in new[] { -0.2f, 0.2f }) Gfx.Box(px, 0.18f, 0, 0.07f, 0.375f, 0.255f, C(0x4a3020));
            Shapes.Ring(0, 0.39f, 0, 0.07f, 0.018f, C(0x2a2030), 0, 10);
            GL.glPopMatrix();
        }

        static void Plant(float x, float y, float z, float s)
        {
            Gfx.Cyl(x, y, z, 0.13f * s, 0.19f * s, 0.34f * s, C(0xa8584a), 12);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f, lx = x + (float)Math.Cos(a) * 0.24f * s, lz = z + (float)Math.Sin(a) * 0.24f * s, ly = y + (0.55f + (i % 3) * 0.18f) * s;
                Shapes.Rod(x, y + 0.3f * s, z, lx, ly, lz, 0.012f * s, C(0x2f6a4a));
                Shapes.Ball(lx, ly, lz, 0.1f * s, 0.03f * s, 0.07f * s, C(i % 2 == 0 ? 0x3a8a5a : 0x2f7048), 8);
            }
        }

        static void Books(float x, float y, float z, float length, bool alongZ, int seed)
        {
            var r = new Random(seed);
            int[] colors = { 0xb8434f, 0x2f6a8a, 0xd99a3a, 0x3a7a5a, 0x6a4a8a, 0xe2d8c8 };
            for (float o = 0; o < length; )
            {
                float w = 0.05f + (float)r.NextDouble() * 0.05f, h = 0.24f + (float)r.NextDouble() * 0.12f;
                Gfx.Box(x + (alongZ ? 0 : o), y + h / 2, z + (alongZ ? o : 0), alongZ ? 0.2f : w, h, alongZ ? w : 0.2f, C(colors[r.Next(colors.Length)]));
                o += w + 0.008f;
            }
        }

        // ------------------------------------------------------------ la route
        static void Roadside(Scene s, float from, float to)
        {
            s.Static += () =>
            {
                var r = new Random(21);
                for (float z = from; z < to; z += 1.1f)
                {
                    Grass(-4.3f - (float)r.NextDouble() * 2.6f, z, C(0x2f5a48));
                    Grass(4.4f + (float)r.NextDouble() * 1.4f, z + 0.5f, C(0x2f5a48));
                }
                for (float z = from; z < to; z += 7)
                {
                    Bush(-7.6f - (float)r.NextDouble(), z + 2, 0.5f);
                    Rock(7.0f + (float)r.NextDouble(), z + 4, 0.35f + (float)r.NextDouble() * 0.3f);
                }
                foreach (float y in new[] { 0.42f, 0.6f }) Gfx.Box(6.3f, y, (from + to) / 2, 0.05f, 0.09f, to - from, C(0x8a8ca4));
                for (float z = from; z < to; z += 40) // poteaux et fils
                {
                    Gfx.Cyl(-6.9f, 0, z, 0.13f, 0.09f, 6, C(0x4a3830), 8);
                    Gfx.Box(-6.9f, 5.7f, z, 1.3f, 0.09f, 0.09f, C(0x4a3830));
                    foreach (int k in new[] { -1, 1 })
                    {
                        Shapes.Ball(-6.9f + k * 0.55f, 5.8f, z, 0.06f, C(0x6fc8b0), 8);
                        Shapes.Rod(-6.9f + k * 0.55f, 5.78f, z, -6.9f + k * 0.55f, 5.2f, z + 20, 0.008f, C(0x14121c));
                        Shapes.Rod(-6.9f + k * 0.55f, 5.2f, z + 20, -6.9f + k * 0.55f, 5.78f, z + 40, 0.008f, C(0x14121c));
                    }
                }
                for (int i = 0; i < 16; i++) // flaques
                    Shapes.Ball((float)r.NextDouble() * 7 - 3.5f, 0.012f, from + (float)r.NextDouble() * (to - from), 0.3f + (float)r.NextDouble() * 0.5f, 0.004f, 0.25f, C(0x4a5a80), 18);
            };
            if (s.Key != "crash") return;
            s.Static += () =>
            {
                var tyre = C(0x101018);
                for (int i = 0; i < 24; i++) // traces de freinage
                {
                    float t = i / 24f, x = 1.5f - 5.6f * t * t, z = 9 - 11 * t;
                    foreach (int k in new[] { -1, 1 }) Gfx.Box(x + k * 0.5f, 0.016f, z, 0.17f, 0.004f, 0.55f, tyre, t * 34);
                }
                GL.glPushMatrix(); GL.glTranslatef(-2.7f, 0.12f, -0.6f); GL.glRotatef(90, 0, 0, 1);
                Gfx.Cyl(0, -0.1f, 0, 0.34f, 0.34f, 0.2f, tyre, 18);
                Gfx.Cyl(0, -0.11f, 0, 0.19f, 0.19f, 0.22f, C(0x9a9cb0), 14);
                GL.glPopMatrix();
                // triangle tombé du coffre
                Shapes.Rod(-3.3f, 0.04f, 1.9f, -2.7f, 0.04f, 2.2f, 0.035f, Glow(0xd8323c));
                Shapes.Rod(-2.7f, 0.04f, 2.2f, -3.2f, 0.04f, 2.6f, 0.035f, Glow(0xd8323c));
                Shapes.Rod(-3.2f, 0.04f, 2.6f, -3.3f, 0.04f, 1.9f, 0.035f, Glow(0xd8323c));
                Suitcase(-3.9f, 0, 0.6f, 0x2f5a7a, 40);
            };
        }

        // ------------------------------------------------------------ l'hôpital
        static void Hospital(Scene s)
        {
            s.Static += () =>
            {
                var steel = C(0xb9c2cf);
                var rail = C(0x8a6a58);
                // main courante et dalles du plafond
                foreach (var seg in new[] { new[] { -12.8f, -7.1f }, new[] { -4.9f, -1.1f }, new[] { 1.1f, 4.9f }, new[] { 7.1f, 12.8f } })
                    Shapes.Rod(seg[0], 1.02f, -2.32f, seg[1], 1.02f, -2.32f, 0.045f, rail);
                for (float x = -12; x <= 12; x += 2) Gfx.Box(x, 3.185f, -0.25f, 0.03f, 0.02f, 4.2f, C(0x596080));
                for (float z = -2; z <= 1.5f; z += 1.1f) Gfx.Box(0, 3.183f, z, 26, 0.02f, 0.03f, C(0x596080));
                // encadrements de portes
                foreach (float x in new[] { -6f, 0f, 6f })
                {
                    foreach (int k in new[] { -1, 1 }) Gfx.Box(x + k * 0.855f, 1.255f, -2.34f, 0.13f, 2.51f, 0.16f, C(0xe2e6ee));
                    Gfx.Box(x, 2.56f, -2.34f, 1.84f, 0.1f, 0.16f, C(0xe2e6ee));
                    Gfx.Box(x + 1.15f, 1.35f, -2.36f, 0.18f, 0.28f, 0.06f, C(0x2a3044));
                    Shapes.Ball(x + 1.15f, 1.42f, -2.32f, 0.025f, Glow(0x6ff0a0), 8);
                }
                // perfusion près du lit
                Gfx.Cyl(-3.45f, 0, 6.2f, 0.24f, 0.22f, 0.05f, steel, 10);
                Shapes.Rod(-3.45f, 0, 6.2f, -3.45f, 2.0f, 6.2f, 0.022f, steel);
                Shapes.Rod(-3.65f, 1.98f, 6.2f, -3.25f, 1.98f, 6.2f, 0.016f, steel);
                Shapes.Soft(-3.62f, 1.74f, 6.2f, 0.15f, 0.3f, 0.07f, 0.03f, Glow(0x9fd8ee));
                Shapes.Rod(-3.62f, 1.58f, 6.2f, -3.0f, 0.86f, 6.6f, 0.007f, C(0xd8e8f0));
                // moniteur cardiaque
                Gfx.Box(-3.6f, 0.5f, 7.6f, 0.5f, 1.0f, 0.42f, C(0x7a86a0));
                Shapes.Soft(-3.55f, 1.24f, 7.6f, 0.36f, 0.46f, 0.6f, 0.06f, C(0xd8dce6));
                Gfx.Box(-3.36f, 1.26f, 7.6f, 0.02f, 0.34f, 0.48f, Glow(0x0c1a20));
                // rideau et sa tringle
                Shapes.Rod(-4, 2.75f, 5.0f, -1.5f, 2.75f, 5.0f, 0.02f, steel);
                for (int i = 0; i < 7; i++) Gfx.Cyl(-3.92f + i * 0.1f, 0.35f, 5.0f + (i % 2) * 0.09f, 0.075f, 0.06f, 2.38f, C(i % 2 == 0 ? 0x6fc8b0 : 0x5aa898), 8);
                // radiateur, lavabo, fauteuil, plantes
                for (int i = 0; i < 16; i++) Shapes.Soft(-1.9f + i * 0.13f, 0.5f, 9.86f, 0.09f, 0.68f, 0.12f, 0.035f, C(0xe6e2d8));
                Shapes.Soft(3.78f, 0.92f, 3.0f, 0.4f, 0.18f, 0.62f, 0.07f, C(0xf0f2f6));
                Shapes.Rod(3.95f, 1.0f, 3.0f, 3.95f, 1.22f, 3.0f, 0.025f, steel);
                Shapes.Rod(3.95f, 1.22f, 3.0f, 3.76f, 1.2f, 3.0f, 0.022f, steel);
                Gfx.Box(3.97f, 1.75f, 3.0f, 0.03f, 0.7f, 0.55f, Glow(0x8fb0d0));
                Shapes.Soft(1.6f, 0.42f, 9.3f, 0.7f, 0.14f, 0.66f, 0.05f, C(0x5a8a9a));
                Shapes.Soft(1.6f, 0.82f, 9.62f, 0.7f, 0.7f, 0.12f, 0.05f, C(0x5a8a9a));
                foreach (int k in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) Shapes.Rod(1.6f + k * 0.3f, 0, 9.3f + j * 0.28f, 1.6f + k * 0.3f, 0.4f, 9.3f + j * 0.28f, 0.025f, steel);
                Plant(-12.4f, 0, -1.8f, 1.4f); Plant(12.4f, 0, 1.3f, 1.4f); Plant(3.55f, 0, 9.55f, 1.1f);
                // comptoir d'accueil, extincteur, distributeur
                Shapes.Soft(-11.4f, 0.55f, -1.5f, 1.8f, 1.1f, 0.6f, 0.05f, C(0x6a7aa0));
                Gfx.Box(-11.4f, 1.13f, -1.5f, 1.95f, 0.07f, 0.75f, C(0xe2e6ee));
                Shapes.Soft(-11.7f, 1.38f, -1.55f, 0.5f, 0.34f, 0.07f, 0.02f, C(0x22242f));
                Books(-11.0f, 1.17f, -1.5f, 0.45f, false, 4);
                Gfx.Cyl(3.4f, 0.55f, -2.25f, 0.11f, 0.11f, 0.5f, C(0xd8343c), 14);
                Shapes.Ball(3.4f, 1.05f, -2.25f, 0.11f, 0.07f, 0.11f, C(0xd8343c));
                Shapes.Rod(3.4f, 1.1f, -2.25f, 3.52f, 1.02f, -2.18f, 0.018f, C(0x14121c));
                Shapes.Soft(11.6f, 1.0f, -1.95f, 1.0f, 2.0f, 0.75f, 0.07f, C(0xb8434f));
                Gfx.Box(11.45f, 1.25f, -1.56f, 0.55f, 1.15f, 0.02f, Glow(0x2a4a66));
                for (int row = 0; row < 4; row++)
                    for (int k = 0; k < 4; k++) Gfx.Cyl(11.26f + k * 0.13f, 0.75f + row * 0.28f, -1.53f, 0.04f, 0.04f, 0.15f, Glow(new[] { 0xf2c14e, 0x6fc8b0, 0xee6c5b }[(row + k) % 3]), 8);
                // affiches et panneau de sortie
                foreach (float x in new[] { -9.5f, -3.2f, 9.2f })
                {
                    Gfx.Box(x, 1.75f, -2.39f, 0.78f, 1.0f, 0.03f, C(0xf0ead8));
                    Gfx.Box(x, 1.98f, -2.37f, 0.62f, 0.34f, 0.01f, Glow(0x6fb4c8));
                    for (int i = 0; i < 5; i++) Gfx.Box(x, 1.66f - i * 0.085f, -2.37f, 0.6f - (i % 2) * 0.14f, 0.025f, 0.01f, C(0x55587a));
                }
                Shapes.Soft(-12.9f, 2.7f, 0, 0.12f, 0.28f, 0.7f, 0.03f, Glow(0x3ac87a));
            };
            s.Solid(-11.4f, -1.5f, 1.9f, 0.75f); s.Solid(11.6f, -1.95f, 1.0f, 0.75f); s.Solid(1.6f, 9.4f, 0.75f, 0.7f);
            s.Solid(-3.6f, 7.6f, 0.5f, 0.6f); s.Solid(-3.45f, 6.2f, 0.4f, 0.4f);
            var old = s.Dynamic;
            s.Dynamic = time =>
            {
                if (old != null) old(time);
                for (int i = 0; i < 24; i++) // tracé du cœur
                {
                    float a = ((i / 24f + time * 0.5f) % 1), y = 1.26f;
                    if (a > 0.45f && a < 0.5f) y += 0.11f; else if (a >= 0.5f && a < 0.55f) y -= 0.07f;
                    Gfx.Box(-3.345f, y, 7.38f + i * 0.019f, 0.004f, 0.014f, 0.02f, Glow(0x6ff0a0));
                }
            };
        }

        // ------------------------------------------------------------ la gare
        static void Station(Scene s)
        {
            s.Static += () =>
            {
                var iron = C(0x2f4450);
                var brick = C(0x7a5660);
                var r = new Random(8);
                for (int row = 0; row < 16; row++) // briques en relief
                    for (float x = -14.6f + (row % 2) * 0.35f; x < 14.6f; x += 0.7f)
                        if (r.Next(3) == 0) Gfx.Box(x, 0.14f + row * 0.25f, 8.14f, 0.62f, 0.2f, 0.04f, brick.Mul(0.85f + (float)r.NextDouble() * 0.3f));
                for (int i = -5; i <= 5; i++) // fenêtres cintrées
                {
                    float x = i * 2.6f;
                    Shapes.Ring(x, 2.85f, 8.08f, 0.56f, 0.055f, C(0x9a7a70), 0, 18);
                    Gfx.Box(x, 2.1f, 8.08f, 0.05f, 1.5f, 0.03f, C(0x3a2a34));
                    Gfx.Box(x, 2.1f, 8.08f, 1.1f, 0.05f, 0.03f, C(0x3a2a34));
                    Shapes.Soft(x, 1.3f, 8.05f, 1.35f, 0.12f, 0.2f, 0.03f, C(0xb89a8a));
                }
                for (float x = -13; x <= 13; x += 5.2f) // colonnes de la marquise
                {
                    Gfx.Cyl(x, 0, 6.85f, 0.14f, 0.11f, 0.3f, iron, 10);
                    Gfx.Cyl(x, 0.3f, 6.85f, 0.075f, 0.065f, 3.7f, iron, 10);
                    foreach (int k in new[] { -1, 1 }) Shapes.Rod(x, 3.45f, 6.85f, x + k * 0.55f, 4.02f, 6.85f, 0.035f, iron);
                    Shapes.Rod(x, 3.45f, 6.85f, x, 4.02f, 6.3f, 0.035f, iron);
                }
                for (float x = -14.8f; x < 15; x += 0.45f) Gfx.Cyl(x, 3.82f, 6.48f, 0.015f, 0.15f, 0.22f, C(0x8a2846), 5); // lambrequin
                // bagages abandonnés
                Suitcase(-3.6f, 0, 6.9f, 0x8a3a30, 8); Suitcase(-3.6f, 0.36f, 6.9f, 0x2f6a5a, -12); Suitcase(-4.4f, 0, 7.0f, 0x6a4a8a, 24);
                Barrel(12.2f, 7.3f); Crate(11.3f, 0, 7.4f, 0.7f, 14); Crate(11.35f, 0.7f, 7.4f, 0.5f, -20);
                // tableau des départs
                Shapes.Soft(9, 2.55f, 7.9f, 2.6f, 1.3f, 0.18f, 0.05f, C(0x14202a));
                for (int row = 0; row < 5; row++)
                    for (int k = 0; k < 18; k++)
                        if (r.Next(4) != 0) Gfx.Box(7.95f + k * 0.12f, 3.0f - row * 0.22f, 7.8f, 0.08f, 0.11f, 0.01f, Glow(row == 0 ? 0xf2c14e : 0x6a8a90));
                // signal
                Gfx.Cyl(-13.5f, -0.6f, -3.6f, 0.08f, 0.07f, 4.2f, iron, 8);
                Shapes.Soft(-13.5f, 3.75f, -3.6f, 0.36f, 0.8f, 0.3f, 0.07f, C(0x14181f));
                Shapes.Ball(-13.5f, 3.95f, -3.43f, 0.11f, C(0x5a2028));
                Shapes.Ball(-13.5f, 3.55f, -3.43f, 0.11f, Glow(0x5af0a0));
                // détails de la baraque de Mme Sibylle
                for (int i = 0; i < 9; i++)
                {
                    float x = -9.25f + i * 0.31f;
                    Gfx.Cyl(x, 2.78f, 2.62f, 0.02f, 0.17f, 0.22f, C(i % 2 == 0 ? 0xd99a3a : 0x8a2846), 6);
                }
                foreach (int k in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++) Gfx.Cyl(-8 + k * (1.1f - i * 0.1f), 0.95f, 4.75f, 0.09f, 0.07f, 1.9f - i * 0.25f, C(i % 2 == 0 ? 0x6a2a7a : 0x552065), 8);
                foreach (float x in new[] { -8.9f, -8.55f })
                {
                    Gfx.Cyl(x, 0.92f, 2.85f, 0.035f, 0.035f, 0.22f, C(0xe8dfc8), 8);
                    Shapes.Ball(x, 1.19f, 2.85f, 0.025f, 0.05f, 0.025f, Glow(0xffc050), 8);
                }
                Gfx.Cyl(-7.5f, 0.92f, 2.85f, 0.14f, 0.09f, 0.06f, C(0xd99a3a), 14);
                for (int i = 0; i < 5; i++) Gfx.Box(-8.1f + i * 0.04f, 0.93f + i * 0.004f, 2.78f, 0.11f, 0.004f, 0.18f, C(0xf0e8d0), i * 17 - 30);
                for (int i = 0; i < 14; i++) Shapes.Ball(-8 + (float)r.NextDouble() * 2.3f - 1.15f, 1.3f + (float)r.NextDouble() * 1.6f, 4.87f, 0.028f, Glow(0xf2c14e), 8);
            };
            s.Solid(-3.9f, 6.95f, 1.4f, 0.5f); s.Solid(11.8f, 7.35f, 1.6f, 0.8f);
            for (float x = -13; x <= 13; x += 5.2f) s.Solid(x, 6.85f, 0.25f, 0.25f);
        }

        // ------------------------------------------------------------ le port
        static void Harbour(Scene s)
        {
            s.Static += () =>
            {
                var r = new Random(14);
                for (int i = 0; i < 420; i++) // pavés
                {
                    float x = (float)r.NextDouble() * 28 - 14, z = (float)r.NextDouble() * 15 - 5.6f;
                    Shapes.Ball(x, 0.004f, z, 0.16f + (float)r.NextDouble() * 0.14f, 0.014f, 0.12f + (float)r.NextDouble() * 0.1f, C(r.Next(2) == 0 ? 0x716684 : 0x584e6c), 8);
                }
                Barrel(-10.6f, 4.6f); Barrel(-9.9f, 4.2f); Barrel(9.8f, 3.6f);
                Crate(9.9f, 0, 2.5f, 0.8f, 20); Crate(9.95f, 0.8f, 2.55f, 0.55f, -15); Crate(10.75f, 0, 2.9f, 0.6f, 40);
                // rouleaux de corde
                foreach (float x in new[] { -5.5f, 7.0f })
                    for (int i = 0; i < 4; i++) Shapes.Ring(x, 0.05f + i * 0.05f, -4.7f, 0.34f - i * 0.045f, 0.04f, C(0xc8a870), 1, 18);
                // ancre
                var iron = C(0x3a3e54);
                Shapes.Rod(-3.9f, 0.1f, 6.6f, -3.9f, 1.25f, 6.9f, 0.07f, iron);
                Shapes.Ring(-3.9f, 1.37f, 6.93f, 0.13f, 0.035f, iron, 0, 12);
                Shapes.Rod(-4.3f, 0.95f, 6.82f, -3.5f, 0.95f, 6.82f, 0.05f, iron);
                foreach (int k in new[] { -1, 1 })
                {
                    Shapes.Rod(-3.9f, 0.1f, 6.6f, -3.9f + k * 0.45f, 0.22f, 6.6f, 0.07f, iron);
                    Shapes.Rod(-3.9f + k * 0.45f, 0.22f, 6.6f, -3.9f + k * 0.56f, 0.55f, 6.65f, 0.07f, 0.01f, iron, 8);
                }
                // filet qui sèche
                var wood = C(0x6a4636);
                foreach (float x in new[] { 8.2f, 11.4f }) Shapes.Rod(x, 0, 8.9f, x, 2.3f, 8.9f, 0.07f, wood);
                Shapes.Rod(8.2f, 2.2f, 8.9f, 11.4f, 2.2f, 8.9f, 0.05f, wood);
                var net = C(0x7ab0a0);
                for (float x = 8.3f; x < 11.35f; x += 0.3f) Shapes.Rod(x, 2.2f, 8.9f, x + 0.12f, 0.7f, 8.96f, 0.009f, net);
                for (float y = 0.75f; y < 2.2f; y += 0.27f) Shapes.Rod(8.3f, y, 8.93f, 11.35f, y - 0.06f, 8.93f, 0.009f, net);
                for (int i = 0; i < 6; i++) Shapes.Ball(8.5f + i * 0.55f, 0.72f, 8.97f, 0.11f, C(i % 2 == 0 ? 0xee6c5b : 0x6fc8b0));
                // casiers à crabes
                foreach (float x in new[] { -8.2f, -7.3f })
                {
                    for (int i = 0; i < 4; i++) Shapes.Ring(x - 0.3f + i * 0.2f, 0.22f, 7.8f, 0.22f, 0.018f, C(0x9a7a50), 2, 12);
                    for (int i = 0; i < 6; i++)
                    {
                        float y = 0.22f + (float)Math.Sin(i * 1.047f) * 0.22f, z = 7.8f + (float)Math.Cos(i * 1.047f) * 0.22f;
                        Shapes.Rod(x - 0.3f, y, z, x + 0.3f, y, z, 0.015f, C(0x9a7a50));
                    }
                }
                // chaînes entre les bornes du quai
                for (float x = -13; x < 12; x += 3.7f)
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i / 8f, b = (i + 1) / 8f;
                        Shapes.Rod(x + 3.7f * a, 0.45f - (float)Math.Sin(a * Math.PI) * 0.18f, -5.85f, x + 3.7f * b, 0.45f - (float)Math.Sin(b * Math.PI) * 0.18f, -5.85f, 0.022f, C(0x3a3e54));
                    }
                // balcon du phare
                Shapes.Ring(15, 6.95f, -14, 0.95f, 0.06f, C(0x6a2632), 1, 26);
                Shapes.Ring(15, 7.4f, -14, 0.95f, 0.035f, C(0x6a2632), 1, 26);
                for (int i = 0; i < 14; i++)
                {
                    float co = (float)Math.Cos(i * 0.4488f) * 0.95f, si = (float)Math.Sin(i * 0.4488f) * 0.95f;
                    Shapes.Rod(15 + co, 6.9f, -14 + si, 15 + co, 7.4f, -14 + si, 0.025f, C(0x6a2632));
                }
            };
            s.Solid(-10.3f, 4.4f, 1.5f, 1.0f); s.Solid(10.1f, 3.1f, 2.0f, 1.8f);
            s.Solid(-3.9f, 6.7f, 1.2f, 0.5f); s.Solid(9.8f, 8.9f, 3.4f, 0.3f); s.Solid(-7.75f, 7.8f, 1.6f, 0.55f);
        }

        // ------------------------------------------------------------ la maison
        static void Home(Scene s)
        {
            s.Static += () =>
            {
                var wood = C(0x6a4430);
                for (float z = -4.2f; z <= 5; z += 2.3f) Shapes.Soft(0, 3.1f, z, 12, 0.18f, 0.24f, 0.04f, wood); // poutres
                // horloge et cadres sur la cheminée
                Gfx.Box(5.6f, 2.12f, 1.5f, 0.18f, 0.4f, 0.34f, wood);
                Shapes.Ball(5.5f, 2.15f, 1.5f, 0.015f, 0.12f, 0.12f, Glow(0xf4ecd4), 16);
                foreach (float z in new[] { 0.6f, 0.95f, 2.3f })
                {
                    Gfx.Box(5.62f, 2.1f, z, 0.05f, 0.34f, 0.27f, C(0xd9a04a));
                    Gfx.Box(5.59f, 2.1f, z, 0.01f, 0.27f, 0.2f, C(0xb0c0d0));
                    Shapes.Ball(5.58f, 2.12f, z, 0.008f, 0.045f, 0.04f, C(0x5a3a40), 8);
                }
                // bibliothèque
                foreach (int k in new[] { -1, 1 }) Gfx.Box(5.82f, 1.05f, -2.3f + k * 0.85f, 0.34f, 2.1f, 0.07f, wood);
                for (int i = 0; i < 4; i++)
                {
                    Gfx.Box(5.82f, 0.08f + i * 0.64f, -2.3f, 0.34f, 0.06f, 1.7f, wood);
                    if (i < 3) Books(5.8f, 0.11f + i * 0.64f, -3.08f, 1.45f, true, 30 + i);
                }
                Plant(5.78f, 2.03f, -2.3f, 0.6f); Plant(-5.45f, 1.1f, -2.5f, 0.55f); Plant(-5.4f, 0, 5.4f, 1.3f);
                // le couvert qui attend
                foreach (float x in new[] { 3.0f, 3.85f })
                {
                    Gfx.Cyl(x, 0.85f, -2.85f, 0.15f, 0.18f, 0.025f, C(0xf0f2f6), 18);
                    Gfx.Cyl(x, 0.87f, -2.85f, 0.08f, 0.12f, 0.06f, C(0x6a9ac8), 16);
                    Gfx.Cyl(x, 0.925f, -2.85f, 0.105f, 0.105f, 0.006f, C(0xd9903a), 16);
                    Shapes.Rod(x + 0.21f, 0.865f, -3.0f, x + 0.22f, 0.865f, -2.72f, 0.011f, C(0xc4ccd8));
                }
                Gfx.Cyl(3.9f, 0.85f, -2.35f, 0.09f, 0.06f, 0.26f, C(0x3a9a8a), 14);
                for (int i = 0; i < 5; i++)
                {
                    float x = 3.9f + (i - 2) * 0.05f, y = 1.25f + (i % 2) * 0.09f;
                    Shapes.Rod(3.9f, 1.08f, -2.35f, x, y, -2.35f, 0.008f, C(0x2f6a4a));
                    Shapes.Ball(x, y, -2.35f, 0.035f, C(i % 2 == 0 ? 0xf2c14e : 0xf0f2f6), 8);
                }
                Furnish.Chair(2.3f, -2.6f, 90, wood, true);
            };
            s.Solid(5.75f, -2.3f, 0.45f, 1.8f); s.Solid(2.3f, -2.6f, 0.55f, 0.55f);
        }

        // ------------------------------------------------------------ le jardin de la fin
        static void Garden(Scene s)
        {
            s.Static += () =>
            {
                var r = new Random(31);
                var white = C(0xd8d4e0);
                for (float x = -9; x <= 9; x += 0.4f)
                {
                    if (Math.Abs(x) < 1.1f) continue;
                    Gfx.Box(x, 0.34f, 4.4f, 0.09f, 0.68f, 0.05f, white);
                    Gfx.Cyl(x, 0.68f, 4.4f, 0.065f, 0.004f, 0.1f, white, 4);
                }
                foreach (int k in new[] { -1, 1 })
                    foreach (float y in new[] { 0.22f, 0.54f }) Gfx.Box(k * 5.05f, y, 4.36f, 7.9f, 0.07f, 0.04f, white);
                for (int i = 0; i < 26; i++)
                    Shapes.Soft((float)r.NextDouble() * 1.4f - 0.7f, 0.025f, -3.6f + i * 0.46f, 0.45f, 0.035f, 0.34f, 0.012f, C(i % 2 == 0 ? 0x8a8298 : 0x6e687e), r.Next(-30, 30));
                for (int i = 0; i < 150; i++)
                {
                    float x = (float)r.NextDouble() * 14 - 7, z = (float)r.NextDouble() * 11 - 3.8f;
                    if (Math.Abs(x) < 1.1f) continue;
                    Grass(x, z, C(0x3a6a50));
                    if (i % 4 == 0) Shapes.Ball(x, 0.24f, z, 0.045f, Glow(new[] { 0xf2c14e, 0xee6c5b, 0xe8e0f4 }[i % 3]), 8);
                }
                Bush(-4, -3.8f, 0.7f); Bush(4, -3.9f, 0.6f); Bush(-6.5f, 2.6f, 0.55f);
            };
        }
    }
}
