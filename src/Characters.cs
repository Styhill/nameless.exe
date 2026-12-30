// Les personnages : un squelette commun (jambes, buste, bras articulés, tête) et un costume chacun.
using System;

namespace Nameless
{
    class Npc
    {
        public string Name; public float X, Z, Scale = 1, BaseY;
        public Col Coat, Skin = new Col(0xd9a889), Hair, Trousers = new Col(0x1d1b2e);
        public string Extra = ""; public Func<bool> Visible;

        float facing = float.NaN, last, lift;
        // pose courante des bras (levée, écartement, coude, poignet) et de la tête, animée avec inertie
        readonly float[] pose = new float[11], speed = new float[11], goal = new float[11];
        bool posed;
        float action; // avancement du geste habituel, 0 au repos

        static Col C(int rgb) { return new Col(rgb); }
        static readonly Col Dark = new Col(0x15121f), White = new Col(0xeef0f6), Gold = new Col(0xf2c14e);
        static float Sin(float v) { return (float)Math.Sin(v); }

        // bousculé : un recul sur ressort, le buste qui part, les bras qui cherchent l'équilibre
        float bumpX, bumpZ, bumpVX, bumpVZ, bumpDirX, bumpDirZ, startled;
        public bool Startled { get { return startled > 0; } }

        public bool Bump(float dirX, float dirZ, float force)
        {
            if (startled > 0.35f) return false; // il n'a pas encore retrouvé son équilibre
            startled = 1.1f;
            bumpDirX = dirX; bumpDirZ = dirZ;
            bumpVX += dirX * 1.25f * force; bumpVZ += dirZ * 1.25f * force;
            return true;
        }

        public void Draw(float time, Camera cam, bool talking)
        {
            // il se tourne vers nous sans à-coups
            float want = (float)(Math.Atan2(cam.X - X, cam.Z - Z) * 180 / Math.PI);
            if (float.IsNaN(facing)) facing = want;
            float turn = ((want - facing) % 360 + 540) % 360 - 180;
            float dt = Math.Max(0, Math.Min(0.05f, time - last));
            dt2 = dt;
            facing += turn * Math.Min(1, dt * 4);
            last = time;
            startled = Math.Max(0, startled - dt);
            bumpVX += (-bumpX * 42 - bumpVX * 7) * dt; bumpVZ += (-bumpZ * 42 - bumpVZ * 7) * dt;
            bumpX += bumpVX * dt; bumpZ += bumpVZ * dt;
            Animate(time + X * 1.3f, dt, talking);

            float t = time + X * 1.3f;
            float breath = Sin(t * 1.85f + 0.45f * Sin(t * 1.85f)), sway = Sin(t * 0.7f) * 2.4f;
            lift = breath;
            bool old = Name == "Anatole", child = Name == "L'enfant";

            GL.glPushMatrix();
            GL.glTranslatef(X + bumpX, BaseY, Z + bumpZ);
            GL.glRotatef(facing, 0, 1, 0);
            float lean = (bumpX * bumpDirX + bumpZ * bumpDirZ) * 85; // le corps bascule dans le sens du choc
            if (Math.Abs(lean) > 0.05f)
            {
                double f = facing * Math.PI / 180;
                float lx = (float)(bumpDirX * Math.Cos(f) - bumpDirZ * Math.Sin(f)), lz = (float)(bumpDirX * Math.Sin(f) + bumpDirZ * Math.Cos(f));
                GL.glRotatef(lean, lz, 0, -lx);
            }
            GL.glTranslatef(Sin(t * 0.43f) * 0.03f, 0, 0); // le poids passe d'une jambe à l'autre
            GL.glScalef(Scale, Scale, Scale);
            Shapes.Ball(0, 0.01f, 0, 0.36f, 0.008f, 0.3f, C(0x17142a), 18); // ombre au sol
            Gfx.Material(8);
            // proportions humaines : environ sept têtes et demie (l'enfant garde une tête plus grosse)
            GL.glPushMatrix();
            GL.glScalef(0.9f, 1.18f, 0.9f);
            Legs();
            GL.glPopMatrix();
            GL.glTranslatef(0, 0.92f, 0); // les hanches
            GL.glRotatef(sway, 0, 0, 1);
            if (old) GL.glRotatef(9, 1, 0, 0);
            GL.glTranslatef(0, breath * 0.009f, 0);
            GL.glRotatef(-breath * 0.9f, 1, 0, 0);
            GL.glPushMatrix();
            GL.glScalef(0.88f * (1 + breath * 0.022f), 0.89f * (1 + breath * 0.008f), 0.82f * (1 + breath * 0.065f));
            GL.glTranslatef(0, -0.78f, 0);
            Torso(breath, t);
            GL.glPopMatrix();
            Arms(talking, t); // hors de la mise à l'échelle du buste : les coudes plient sans se déformer
            GL.glTranslatef(0, 0.57f + breath * 0.007f, 0); // la base du cou
            if (!Extra.Contains("barbe") && Name != "La Mouette") // le col monte autour du cou
                Shapes.Loft(0, 0, 0, Name == "Odile" || Name == "Léontine" ? White : Coat.Mul(0.8f), new[] { Shapes.R(-0.045f, 0.087f, 0.078f, -0.006f), Shapes.R(-0.002f, 0.068f, 0.066f, -0.004f), Shapes.R(0.016f, 0.064f, 0.062f, -0.004f) }, 0, 22);
            Gfx.Material(9);
            Shapes.Loft(0, 0, 0, Skin, new[] { Shapes.R(-0.035f, 0.064f, 0.06f, -0.004f), Shapes.R(0.03f, 0.055f, 0.054f), Shapes.R(0.09f, 0.054f, 0.056f, 0.006f) }, 0, 18);
            GL.glTranslatef(0, child ? 0.166f : 0.122f, 0.008f);
            float head = child ? 0.79f : 0.66f;
            if (Name == "Léontine") Braids(dt2, head, breath);
            GL.glScalef(head * 0.96f, head, head);
            GL.glRotatef(pose[9], 0, 1, 0);
            GL.glRotatef(Sin(t * 0.55f) * 4 + pose[10], 0, 0, 1);
            GL.glRotatef(pose[8] + (talking ? Sin(t * 5.1f) * 3 : 0) - (old ? 8 : 0), 1, 0, 0);
            Head(talking, t);
            Gfx.Material(0);
            GL.glPopMatrix();
        }

        // ------------------------------------------------------------ jambes
        void Legs()
        {
            bool dress = Extra.Contains("robe") && Name != "Mme Sibylle";
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.105f;
                Col shoe = C(0x3a2a22), leg = Trousers;
                bool bare = false;
                if (Name == "Odile") { shoe = White; leg = C(0xd9a889); bare = true; }
                if (Name == "Anatole") { shoe = C(0xb8434f); leg = Skin; bare = true; }
                if (Name == "L'enfant") shoe = C(0x8a3a30);
                if (dress && !bare) leg = C(0x3a2a44);
                Gfx.Material(bare ? 9 : (dress ? 14 : 13));
                float k = bare || dress ? 0.86f : 1f;
                Shapes.Loft(x, 0, 0, leg, new[] {
                    Shapes.R(0.085f, 0.043f * k, 0.047f * k), Shapes.R(0.2f, 0.046f * k, 0.05f * k), Shapes.R(0.34f, 0.063f * k, 0.069f * k, -0.01f),
                    Shapes.R(0.46f, 0.058f * k, 0.06f * k, 0.004f), Shapes.R(0.55f, 0.065f * k, 0.069f * k), Shapes.R(0.7f, 0.08f * k, 0.086f * k),
                    Shapes.R(0.84f, 0.094f * k, 0.1f * k) }, 0, 20);
                if (!bare && !dress) Shapes.Ring(x, 0.11f, 0, 0.046f, 0.006f, leg.Mul(0.75f), 1, 18); // ourlet
                if (Name == "L'enfant") Gfx.Cyl(x, 0.09f, 0, 0.05f, 0.052f, 0.1f, White, 12);
                Gfx.Material(8);
                Shapes.Loft(x, 0, 0, shoe, new[] {
                    Shapes.R(0.012f, 0.058f, 0.135f, 0.045f), Shapes.R(0.05f, 0.062f, 0.138f, 0.045f), Shapes.R(0.078f, 0.052f, 0.1f, 0.026f),
                    Shapes.R(0.115f, 0.046f, 0.055f, 0) }, 0, 20);
                Shapes.Loft(x, 0, 0, shoe.Mul(0.45f), new[] { Shapes.R(0, 0.061f, 0.14f, 0.045f), Shapes.R(0.018f, 0.062f, 0.141f, 0.045f) }, 0, 20);
            }
        }
        // ------------------------------------------------------------ buste
        void Torso(float breath, float t)
        {
            float chest = 1 + breath * 0.02f;
            bool dress = Extra.Contains("robe");
            Col hips = Name == "L'enfant" || (!dress && Name != "Anatole") ? Trousers : Coat;
            Gfx.Material(hips.R == Trousers.R && hips.B == Trousers.B ? 13 : 12);
            // bassin
            Shapes.Loft(0, 0, 0, hips, new[] { Shapes.R(0.735f, 0.1f, 0.075f), Shapes.R(0.78f, 0.168f, 0.112f), Shapes.R(0.86f, 0.176f, 0.112f), Shapes.R(0.93f, 0.158f, 0.102f) });
            if (dress)
            {
                float hem = Name == "Mme Sibylle" ? 0.1f : 0.45f, wide = Name == "Mme Sibylle" ? 0.4f : 0.31f;
                Shapes.Loft(0, 0, 0, Coat, new[] { Shapes.R(hem, wide, wide * 0.86f), Shapes.R(hem + 0.12f, wide * 0.88f, wide * 0.74f),
                    Shapes.R((hem + 0.95f) / 2, 0.23f, 0.17f), Shapes.R(0.88f, 0.178f, 0.118f), Shapes.R(0.96f, 0.154f, 0.102f) }, 0.07f, 44);
                Shapes.Loft(0, 0, 0, Coat.Mul(0.6f), new[] { Shapes.R(hem - 0.006f, wide * 1.02f, wide * 0.88f), Shapes.R(hem + 0.035f, wide * 0.985f, wide * 0.848f) }, 0.07f, 44); // le galon
                Shapes.Loft(0, 0, 0, Coat.Mul(0.55f), new[] { Shapes.R(0.925f, 0.171f, 0.116f), Shapes.R(0.975f, 0.164f, 0.11f) }, 0, 28); // la ceinture
            }
            else if (Name == "Anatole")
                Shapes.Loft(0, 0, 0, Coat, new[] { Shapes.R(0.55f, 0.225f, 0.15f), Shapes.R(0.78f, 0.195f, 0.135f), Shapes.R(0.95f, 0.16f, 0.108f) }, 0.04f, 44);
            // taille, poitrine, épaules, base du cou
            Gfx.Material(dress || Name == "L'enfant" || Name == "Anatole" ? 14 : 12);
            Shapes.Loft(0, 0, 0, Coat, new[] {
                Shapes.R(0.9f, 0.163f, 0.108f), Shapes.R(0.99f, 0.154f, 0.102f), Shapes.R(1.09f, 0.17f * chest, 0.116f * chest, 0.004f),
                Shapes.R(1.2f, 0.2f * chest, 0.134f * chest, 0.008f), Shapes.R(1.29f, 0.222f, 0.122f, 0.002f), Shapes.R(1.35f, 0.212f, 0.104f, -0.006f),
                Shapes.R(1.39f, 0.14f, 0.084f, -0.008f), Shapes.R(1.425f, 0.062f, 0.062f, -0.006f) });
            bool jacket = !dress && Name != "Anatole" && Name != "L'enfant" && Name != "La Mouette";
            if (jacket) Jacket();

            GL.glPushMatrix();
            GL.glScalef(1, 1, 0.82f); // les accessoires épousent la nouvelle poitrine
            Action<int, float, float, int> buttons = (color, y0, step, n) =>
            {
                for (int i = 0; i < n; i++) Shapes.Ball(0, y0 - i * step, 0.175f, 0.02f, Gfx.Glow(color), 8);
            };

            switch (Name)
            {
                case "Odile":
                    Shapes.Soft(0, 0.82f, 0.245f, 0.3f, 0.42f, 0.035f, 0.015f, C(0x3fa89a));                    // tablier
                    Gfx.Box(0, 0.86f, 0.27f, 0.17f, 0.1f, 0.012f, C(0x2f8a80));
                    Gfx.Box(-0.03f, 0.9f, 0.275f, 0.015f, 0.09f, 0.012f, C(0xd8434f));
                    Gfx.Box(0.03f, 0.9f, 0.275f, 0.015f, 0.08f, 0.012f, C(0x2a4a90));
                    Shapes.Ring(0, 1.39f, 0.02f, 0.11f, 0.014f, Dark, 1);                                       // stéthoscope
                    Shapes.Rod(-0.09f, 1.38f, 0.08f, -0.05f, 1.17f, 0.18f, 0.012f, Dark);
                    Shapes.Rod(0.09f, 1.38f, 0.08f, -0.05f, 1.17f, 0.18f, 0.012f, Dark);
                    Shapes.Ball(-0.05f, 1.16f, 0.183f, 0.042f, 0.042f, 0.018f, C(0xc4ccd8));
                    Shapes.Ball(0.11f, 1.22f, 0.155f, 0.035f, 0.035f, 0.015f, C(0xd8434f));                     // montre
                    Gfx.Box(0.11f, 1.27f, 0.15f, 0.015f, 0.06f, 0.01f, C(0x555a6a));
                    break;
                case "Anatole":
                    var dots = C(0xe8e0f4);
                    for (int i = 0; i < 18; i++)
                    {
                        float a = -1.1f + (i % 6) * 0.44f, y = 0.66f + (i / 6) * 0.2f, r = i / 6 == 2 ? 0.215f : 0.27f - (i / 6) * 0.04f;
                        Shapes.Ball(Sin(a) * (r - 0.008f), y, (float)Math.Cos(a) * (r - 0.008f), 0.012f, dots, 8);
                    }
                    Shapes.Ring(0, 1.395f, 0, 0.09f, 0.016f, dots, 1);
                    break;
                case "M. Rebours":
                    foreach (int s in new[] { -1, 1 })
                    {
                        for (int i = 0; i < 4; i++) Shapes.Ball(s * 0.085f, 1.27f - i * 0.11f, 0.172f - Math.Abs(i - 1) * 0.008f, 0.022f, Gfx.Glow(0xf2c14e), 8);
                        Shapes.Rod(s * 0.02f, 1.2f, 0.175f, s * 0.11f, 1.4f, 0.11f, 0.03f, 0.012f, Coat.Mul(0.7f), 6); // revers
                        Shapes.Soft(s * 0.228f, 1.385f, 0, 0.115f, 0.03f, 0.13f, 0.012f, Gold);
                    }
                    Shapes.Rod(0, 1.39f, 0.13f, 0, 1.2f, 0.175f, 0.025f, 0.04f, C(0xc8364a), 6);               // cravate
                    Gfx.Cyl(0, 0.93f, 0, 0.2f, 0.2f, 0.07f, Dark, 18);
                    Shapes.Soft(0, 0.96f, 0.2f, 0.09f, 0.07f, 0.02f, 0.008f, Gold);
                    Shapes.Ring(0.09f, 1.02f, 0.19f, 0.07f, 0.008f, Gold);                                      // chaîne de montre
                    break;
                case "Mme Sibylle":
                    var shawl = C(0xd99a3a);
                    Shapes.Ball(0, 1.33f, -0.01f, 0.31f, 0.115f, 0.19f, shawl, 22);
                    Shapes.Rod(-0.21f, 1.33f, 0.1f, 0.02f, 1.05f, 0.2f, 0.07f, 0.012f, shawl, 8);
                    Shapes.Rod(0.21f, 1.33f, 0.1f, 0.02f, 1.05f, 0.2f, 0.07f, 0.012f, shawl, 8);
                    for (int i = 0; i <= 10; i++)
                    {
                        float a = -1.25f + i * 0.25f;
                        Shapes.Ball(Sin(a) * 0.17f, 1.4f - (float)Math.Cos(a) * 0.16f, 0.14f + (float)Math.Cos(a) * 0.075f, 0.022f, Gfx.Glow(i % 2 == 0 ? 0x6ff0d0 : 0xf2c14e), 8);
                    }
                    for (int i = 0; i < 14; i++) Shapes.Ball(Sin(i * 2.4f) * 0.33f, 0.25f + (i % 5) * 0.11f, (float)Math.Cos(i * 2.4f) * 0.33f, 0.018f, Gfx.Glow(0xf2c14e), 8);
                    break;
                case "Capitaine Brume":
                    foreach (int s in new[] { -1, 1 })
                    {
                        for (int i = 0; i < 3; i++) Shapes.Ball(s * 0.08f, 1.22f - i * 0.12f, 0.176f, 0.024f, Gfx.Glow(0xf2c14e), 8);
                        Shapes.Soft(s * 0.232f, 1.388f, 0, 0.125f, 0.032f, 0.145f, 0.014f, Gold);
                        for (int i = 0; i < 4; i++) Shapes.Rod(s * (0.278f + 0.006f * i), 1.378f, -0.05f + i * 0.033f, s * (0.288f + 0.006f * i), 1.326f, -0.05f + i * 0.033f, 0.007f, Gold);
                        Shapes.Rod(s * 0.03f, 1.18f, 0.175f, s * 0.14f, 1.41f, 0.1f, 0.045f, 0.015f, Coat.Mul(0.65f), 6);
                    }
                    Gfx.Cyl(0, 0.92f, 0, 0.205f, 0.205f, 0.075f, C(0x4a3020), 18);
                    break;
                case "Léontine":
                    Shapes.Ring(0, 1.385f, 0.015f, 0.095f, 0.03f, White, 1);
                    Shapes.Soft(0, 0.84f, 0.245f, 0.26f, 0.34f, 0.03f, 0.012f, White);
                    Gfx.Cyl(0, 0.97f, 0, 0.2f, 0.2f, 0.05f, White, 18);
                    buttons(0xf6ecd2, 1.3f, 0.09f, 3);
                    break;
                case "Léontin":
                    foreach (int s in new[] { -1, 1 })
                    {
                        Shapes.Rod(s * 0.1f, 0.98f, 0.185f, s * 0.12f, 1.38f, 0.12f, 0.022f, C(0x3a2030));      // bretelles
                        Shapes.Ball(s * 0.1f, 1.0f, 0.2f, 0.022f, Gfx.Glow(0xf2c14e), 8);
                        Shapes.Rod(0, 1.39f, 0.14f, s * 0.085f, 1.39f, 0.13f, 0.012f, 0.045f, C(0xc8364a), 8);  // nœud papillon
                    }
                    Shapes.Ball(0, 1.39f, 0.15f, 0.022f, C(0x8a1c30), 8);
                    buttons(0xf6ecd2, 1.28f, 0.1f, 3);
                    break;
                case "L'enfant":
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 1.02f + i * 0.11f, r = i == 0 ? 0.2f : (i == 1 ? 0.226f : 0.23f);
                        GL.glPushMatrix(); GL.glScalef(1, 1, i == 0 ? 0.98f : 0.73f);
                        Shapes.Ring(0, y, 0, r, 0.017f, C(0xc8364a), 1, 26);
                        GL.glPopMatrix();
                    }
                    break;
                case "Maman":
                    var wool = C(0xc86a6a);
                    Shapes.Ball(0, 1.33f, -0.015f, 0.3f, 0.11f, 0.185f, wool, 22);
                    foreach (int s in new[] { -1, 1 }) Shapes.Rod(s * 0.19f, 1.34f, 0.09f, s * 0.04f, 1.08f, 0.19f, 0.065f, 0.02f, wool, 8);
                    Shapes.Ball(0, 1.14f, 0.19f, 0.032f, Gfx.Glow(0xf2c14e), 8);
                    Shapes.Soft(0, 0.83f, 0.245f, 0.28f, 0.4f, 0.03f, 0.012f, C(0xe8dfc8));
                    break;
                default:
                    break;
            }
            GL.glPopMatrix();
        }

        // veste ouverte sur une chemise : encolure, revers, col, boutons, ceinture et poches
        void Jacket()
        {
            var shirt = new Col(0xe4dfd6);
            var edge = Coat.Mul(0.72f);
            Gfx.Material(12);
            foreach (int s in new[] { -1, 1 }) // coutures d'épaule et de côté
            {
                Shapes.Rod(s * 0.065f, 1.41f, 0.01f, s * 0.205f, 1.36f, 0.0f, 0.004f, edge);
                Shapes.Rod(s * 0.168f, 0.94f, 0.012f, s * 0.202f, 1.27f, 0.012f, 0.004f, edge);
            }
            float[] ys = { 0.99f, 1.09f, 1.2f, 1.29f, 1.36f, 1.405f };
            float[] zs = { 0.108f, 0.124f, 0.146f, 0.13f, 0.102f, 0.074f };   // le devant du buste à cette hauteur
            float[] half = { 0.004f, 0.022f, 0.038f, 0.05f, 0.056f, 0.046f }; // largeur de l'ouverture
            Gfx.Material(8);
            Gfx.Color(shirt);
            GL.glBegin(GL.TRIANGLE_STRIP);
            for (int i = 0; i < ys.Length; i++)
            {
                GL.glNormal3f(0, 0.1f, 1);
                GL.glVertex3f(-half[i], ys[i], zs[i] + 0.002f);
                GL.glVertex3f(half[i], ys[i], zs[i] + 0.002f);
            }
            GL.glEnd();
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i + 1 < ys.Length; i++)
                    Shapes.Rod(s * (half[i] + 0.006f), ys[i], zs[i] + 0.003f, s * (half[i + 1] + 0.006f), ys[i + 1], zs[i + 1] + 0.003f, 0.007f + i * 0.0022f, 0.007f + (i + 1) * 0.0022f, edge, 8);
                Shapes.Rod(s * 0.012f, 1.38f, 0.093f, s * 0.062f, 1.405f, 0.08f, 0.02f, 0.006f, shirt, 8); // pointes du col
                Shapes.Rod(s * 0.06f, 0.99f, 0.102f, s * 0.13f, 0.995f, 0.074f, 0.007f, edge);             // poches
                Shapes.Rod(s * 0.07f, 1.2f, 0.13f, s * 0.13f, 1.205f, 0.108f, 0.006f, edge);
            }
            for (int i = 0; i < 4; i++) Shapes.Ball(0, 1.01f + i * 0.085f, zs[0] + 0.012f + i * 0.0095f, 0.008f, 0.008f, 0.004f, new Col(0x55505e), 8);
            Shapes.Loft(0, 0, 0, new Col(0x2a1e18), new[] { Shapes.R(0.915f, 0.165f, 0.11f), Shapes.R(0.945f, 0.163f, 0.108f) });
            Shapes.Soft(0, 0.93f, 0.111f, 0.045f, 0.033f, 0.012f, 0.004f, new Col(0xc9a86a));
        }

        // ------------------------------------------------------------ gestuelle
        void Arm(int s, float lift, float out_, float bend, float wrist)
        {
            int i = s < 0 ? 0 : 4;
            goal[i] = lift; goal[i + 1] = out_; goal[i + 2] = bend; goal[i + 3] = wrist;
        }

        static float Ease(float v) { v = Math.Max(0, Math.Min(1, v)); return v * v * (3 - 2 * v); }

        void Animate(float t, float dt, bool talking)
        {
            foreach (int s in new[] { -1, 1 }) Arm(s, Sin(t * 1.3f + s) * 3, 8 + Sin(t * 0.9f + s * 2) * 1.5f, 13 + Sin(t * 1.1f + s) * 3, 0);
            float headPitch = Sin(t * 0.37f) * 3, headYaw = Sin(t * 0.29f) * 7, headTilt = 0;
            float glance = (t + X * 3.1f + 40) % 13;
            if (!talking && glance < 2.2f) headYaw += (((int)((t + 40) / 13)) % 2 == 0 ? 22 : -22) * Ease(glance / 0.4f) * Ease((2.2f - glance) / 0.5f);

            // posture de repos propre à chacun
            switch (Name)
            {
                case "Odile": Arm(-1, -20, 11, 86, 10); break;
                case "Mme Sibylle": Arm(-1, -38 + Sin(t * 1.4f) * 8, 12 + Sin(t * 1.1f) * 9, 55, 15); Arm(1, -38 + Sin(t * 1.4f + 3) * 8, 12 + Sin(t * 1.1f + 3) * 9, 55, 15); break;
                case "Maman": Arm(-1, -12, -5, 56, 0); Arm(1, -12, -5, 56, 0); break;
                case "L'enfant": Arm(-1, -26, 8, 74, 0); Arm(1, Sin(t * 2.1f) * 14, 10, 18, 0); break;
                case "Capitaine Brume": Arm(-1, 6, 25, 42, 0); break;
                case "Anatole": Arm(-1, -6 + Sin(t * 11) * 1.2f, 7, 24, Sin(t * 13) * 5); Arm(1, -4 + Sin(t * 12) * 1.2f, 7, 22, 0); break;
                case "Léontin": Arm(-1, 12, 6, 30, 0); Arm(1, 12, 6, 30, 0); break;
                case "Léontine": Arm(-1, 8, 14 + Sin(t * 2) * 5, 10, 0); break;
            }

            // le geste habituel revient toutes les dix secondes
            float cycle = (t + Z * 2.7f + 20) % 10;
            float k = talking ? 0 : Ease(cycle / 0.6f) * Ease((3.4f - cycle) / 0.6f);
            action = k;
            if (k > 0.05f)
            {
                switch (Name)
                {
                    case "Odile": // elle note
                        Arm(1, -34 * k, 9 - 26 * k, 14 + 78 * k, Sin(t * 17) * 14 * k); headPitch += 16 * k; headYaw *= 1 - k; break;
                    case "Anatole": // il se gratte le crâne
                        Arm(1, -125 * k, 9 + 22 * k, 20 + 105 * k, Sin(t * 14) * 25 * k); headTilt = -9 * k; break;
                    case "M. Rebours": // il consulte sa montre
                        Arm(-1, -46 * k, 9 - 14 * k, 13 + 92 * k, -20 * k); headPitch += 20 * k; headYaw = -14 * k; break;
                    case "Mme Sibylle": // grandes passes au-dessus de la boule
                        Arm(-1, -52, 14 + Sin(t * 3) * 22 * k, 46, Sin(t * 6) * 20 * k); Arm(1, -52, 14 - Sin(t * 3) * 22 * k, 46, -Sin(t * 6) * 20 * k); headPitch += 11 * k; break;
                    case "Capitaine Brume": // il tire sur sa pipe
                        Arm(1, -48 * k, 9 - 12 * k, 14 + 108 * k, 0); headPitch -= 6 * k; break;
                    case "Léontine": // elle entortille sa tresse
                        Arm(1, -44 * k, 9 + 14 * k, 14 + 122 * k, Sin(t * 8) * 30 * k); headTilt = 10 * k; break;
                    case "Léontin": // il salue du chapeau
                        Arm(1, -118 * k, 9 + 30 * k, 14 + 90 * k, -25 * k); headPitch += 9 * k; break;
                    case "L'enfant": // il dessine
                        Arm(1, -32 * k, -10 * k, 18 + 62 * k, Sin(t * 19) * 18 * k); headPitch += 22 * k; break;
                    case "Maman": // elle lisse son tablier
                        float rub = Sin(t * 5) * 9 * k; Arm(-1, -10 + rub, -3, 40, 0); Arm(1, -10 - rub, -3, 40, 0); headPitch += 10 * k; break;
                }
            }

            if (talking) // gestes variés, un nouveau toutes les secondes et demie
            {
                int kind = (int)(t / 1.5f) % 5;
                float beat = Sin(t * 5.2f);
                headPitch = beat * 3; headYaw = Sin(t * 1.9f) * 8;
                switch (kind)
                {
                    case 0: Arm(1, -30 - beat * 9, 15, 68 + beat * 14, -18); break;                        // main ouverte
                    case 1: Arm(1, -68 + beat * 5, 7, 30, 4); headPitch += 3; break;                       // il désigne
                    case 2: Arm(1, -26, -10, 112 + beat * 6, -10); headTilt = 7; break;                    // main sur le cœur
                    case 3: Arm(-1, -22 - beat * 7, 26, 62, -24); Arm(1, -22 - beat * 7, 26, 62, -24); break; // les deux mains
                    default: Arm(-1, -8, 24, 40 + beat * 8, -30); Arm(1, -8, 24, 40 + beat * 8, -30); headTilt = -8; break; // haussement d'épaules
                }
                if (Name == "Odile") Arm(-1, -20, 11, 86, 10);
                if (Name == "L'enfant") Arm(-1, -26, 8, 74, 0);
            }

            if (startled > 0.25f) // les bras s'écartent et se lèvent, la tête recule
            {
                float w = Math.Min(1, (startled - 0.25f) / 0.45f);
                Arm(-1, -34 * w, 9 + 40 * w, 13 + 55 * w, -20 * w); Arm(1, -46 * w, 9 + 34 * w, 13 + 62 * w, 20 * w);
                headPitch = -13 * w; headYaw *= 1 - w; headTilt = 6 * w;
            }
            if (Extra.Contains("barbe")) headPitch = Math.Min(headPitch, 6); // la barbe repose sur la poitrine sans y entrer
            goal[8] = Math.Min(headPitch, 14); goal[9] = headYaw; goal[10] = headTilt;
            for (int i = 0; i < 8; i += 4) // ce que permettent une épaule, un coude et un poignet
            {
                goal[i] = Math.Max(-165, Math.Min(45, goal[i]));
                goal[i + 1] = Math.Max(-14, Math.Min(88, goal[i + 1]));
                goal[i + 2] = Math.Max(2, Math.Min(142, goal[i + 2]));
                goal[i + 3] = Math.Max(-32, Math.Min(32, goal[i + 3]));
                if (Extra.Contains("robe")) goal[i + 1] = Math.Max(goal[i + 1], goal[i] > -20 ? 14 : -14); // les mains restent hors de la jupe
            }
            if (!posed) { Array.Copy(goal, pose, pose.Length); posed = true; }
            for (int i = 0; i < pose.Length; i++) // ressort amorti : départ progressif, léger dépassement
            {
                speed[i] += ((goal[i] - pose[i]) * 55 - speed[i] * 11.5f) * dt;
                pose[i] += speed[i] * dt;
            }
        }

        // ------------------------------------------------------------ rien ne traverse rien
        float dt2;

        // demi-largeur et demi-profondeur du corps à une hauteur donnée (repère des hanches)
        void Body(float h, out float wide, out float deep)
        {
            float y = h / 0.89f + 0.78f; // hauteur dans le repère du buste
            if (Extra.Contains("robe") && y < 0.96f)
            {
                float hem = Name == "Mme Sibylle" ? 0.1f : 0.45f, open = Name == "Mme Sibylle" ? 0.4f : 0.31f;
                float k = Math.Max(0, Math.Min(1, (y - hem) / (0.96f - hem)));
                wide = open + (0.154f - open) * k; deep = wide * 0.82f;
            }
            else if (y < 0.93f) { wide = Name == "Anatole" ? 0.215f : 0.18f; deep = 0.13f; }
            else if (y < 1.1f) { wide = 0.17f; deep = 0.118f; }
            else if (y < 1.36f) { wide = 0.222f; deep = 0.15f; }
            else if (y < 1.43f) { wide = 0.12f; deep = 0.09f; }
            else { wide = 0; deep = 0; }
            wide *= 0.88f; deep *= 0.82f;
        }

        // place du coude et du bout de la main pour une pose donnée
        static V3 Along(int s, float lift, float apart, float length)
        {
            double a = lift * Math.PI / 180, b = s * apart * Math.PI / 180;
            float y = -length * (float)Math.Cos(a), z = -length * (float)Math.Sin(a);
            return new V3(-y * (float)Math.Sin(b), y * (float)Math.Cos(b), z);
        }

        bool Inside(int s, float lift, float apart, float bend)
        {
            var shoulder = new V3(s * 0.196f, 0.478f, 0);
            var elbow = shoulder + Along(s, lift, apart, 0.32f);
            var fore = Along(s, lift - bend, apart, 1);
            foreach (float l in new[] { 0.1f, 0.19f, 0.27f, 0.36f })
            {
                var p = elbow + fore * l;
                float wide, deep;
                Body(p.Y, out wide, out deep);
                if (wide <= 0) continue;
                float ex = p.X / (wide + 0.04f), ez = p.Z / (deep + 0.04f);
                if (ex * ex + ez * ez < 1) return true;
            }
            return false;
        }

        // la main arrive-t-elle dans le visage ?
        bool InHead(int s, float lift, float apart, float bend)
        {
            var shoulder = new V3(s * 0.196f, 0.478f, 0);
            var elbow = shoulder + Along(s, lift, apart, 0.32f);
            foreach (float l in new[] { 0.27f, 0.36f, 0.43f })
                if ((elbow + Along(s, lift - bend, apart, l) - new V3(0, 0.69f, 0.01f)).Length < 0.15f) return true;
            return false;
        }

        void Clear(int s, ref float lift, ref float apart, ref float bend)
        {
            for (int i = 0; i < 30 && Inside(s, lift, apart, bend); i++) apart += 3;   // le bras s'écarte du corps
            for (int i = 0; i < 30 && InHead(s, lift, apart, bend); i++) bend -= 4;    // la main s'arrête contre la tête
        }

        // les tresses : des chaînes de perles qui pendent, butent contre la tête, les épaules et la poitrine
        V3[] braid, before;
        const int Links = 7;

        void Braids(float dt, float head, float breath)
        {
            float yaw = pose[9] * (float)Math.PI / 180;
            bool fresh = braid == null;
            if (fresh) { braid = new V3[Links * 2]; before = new V3[Links * 2]; }
            Gfx.Material(16);
            foreach (int s in new[] { -1, 1 })
            {
                int o = s < 0 ? 0 : Links;
                // le départ suit la tête, derrière l'oreille
                float ax = s * 0.168f * head, az = 0.0f;
                var root = new V3((float)(ax * Math.Cos(yaw) + az * Math.Sin(yaw)), -0.015f, (float)(-ax * Math.Sin(yaw) + az * Math.Cos(yaw)) - 0.005f);
                for (int i = 0; i < Links; i++)
                {
                    if (fresh) braid[o + i] = before[o + i] = root + new V3(s * 0.004f * i, -0.038f * i, 0.012f * i);
                    else
                    {
                        V3 p = braid[o + i], v = (p - before[o + i]) * 0.9f;
                        before[o + i] = p;
                        braid[o + i] = p + v + new V3(-bumpVX * dt * dt * 3, -4.5f * dt * dt, 0.6f * dt * dt); // gravité, inertie
                    }
                }
                braid[o] = root;
                for (int pass = 0; pass < 5; pass++)
                    for (int i = 1; i < Links; i++)
                    {
                        V3 p = braid[o + i], from = braid[o + i - 1];
                        p = from + (p - from).Unit * 0.038f;                              // longueur constante
                        float r = 0.028f - i * 0.0016f;
                        var h = new V3(p.X / (0.11f + r), p.Y / (0.14f + r), p.Z / (0.112f + r)); // la tête
                        if (h.Length < 1 && h.Length > 0.001f) { float k = 1 / h.Length; p = new V3(p.X * k, p.Y * k, p.Z * k); }
                        float wide, deep;
                        Body(0.57f + breath * 0.007f + (head > 0.7f ? 0.166f : 0.122f) + p.Y, out wide, out deep);
                        if (wide > 0)
                        {
                            float ex = p.X / (wide + r), ez = p.Z / (deep + r), e = (float)Math.Sqrt(ex * ex + ez * ez);
                            if (e < 1) p.Z = (float)Math.Sqrt(Math.Max(0, 1 - ex * ex)) * (deep + r); // elle passe devant l'épaule
                        }
                        braid[o + i] = p;
                    }
                for (int i = 0; i < Links; i++)
                {
                    var p = braid[o + i];
                    Shapes.Ball(p.X, p.Y, p.Z, 0.027f - i * 0.0016f, Hair.Mul(i % 2 == 0 ? 1f : 1.16f), 10);
                }
                var tip = braid[o + Links - 1];
                Shapes.Ball(tip.X, tip.Y - 0.024f, tip.Z, 0.018f, C(0xf2c14e), 10);
            }
            Gfx.Material(9);
        }

        // ------------------------------------------------------------ bras
        void Arms(bool talking, float t)
        {
            foreach (int s in new[] { -1, 1 })
            {
                int i = s < 0 ? 0 : 4;
                GL.glPushMatrix();
                GL.glTranslatef(s * 0.196f, 0.478f + lift * 0.012f, 0); // l'épaule
                float lifted = pose[i], apart = pose[i + 1], bent = pose[i + 2];
                Clear(s, ref lifted, ref apart, ref bent);
                GL.glRotatef(s * apart, 0, 0, 1);
                GL.glRotatef(lifted, 1, 0, 0);
                Gfx.Material(Name == "L'enfant" || Name == "Anatole" || Extra.Contains("robe") ? 14 : 12);
                const float Upper = 0.32f, Fore = 0.27f;
                Shapes.Ball(-s * 0.006f, -0.012f, 0, 0.052f, 0.05f, 0.052f, Coat, 16);
                Shapes.Loft(0, 0, 0, Coat, new[] { Shapes.R(-Upper, 0.039f, 0.039f), Shapes.R(-0.21f, 0.043f, 0.045f), Shapes.R(-0.1f, 0.05f, 0.051f), Shapes.R(0, 0.052f, 0.051f) }, 0, 18);
                GL.glTranslatef(0, -Upper, 0); // le coude : il ne plie que vers l'avant
                GL.glRotatef(-bent, 1, 0, 0);
                bool bare = Name == "Anatole";
                Col fore = bare ? Skin : Coat;
                if (bare) Gfx.Material(9);
                Shapes.Ball(0, 0, 0, 0.039f, fore, 14);
                Shapes.Loft(0, 0, 0, fore, new[] { Shapes.R(-Fore, 0.027f, 0.025f), Shapes.R(-0.17f, 0.034f, 0.033f), Shapes.R(-0.07f, 0.041f, 0.041f), Shapes.R(0, 0.039f, 0.039f) }, 0, 18);
                Col cuff = Name == "M. Rebours" || Name == "Capitaine Brume" ? Gold : (Name == "Mme Sibylle" ? new Col(0xd99a3a) : Coat.Mul(0.7f));
                if (!bare) Gfx.Cyl(0, -Fore, 0, 0.0295f, 0.031f, 0.03f, cuff, 14);
                // la main, au bout exact de l'avant-bras, la paume tournée vers la cuisse
                Gfx.Material(9);
                GL.glTranslatef(0, -Fore, 0);
                GL.glRotatef(pose[i + 3], 1, 0, 0);
                float curl = 0.26f + Sin(t * 1.6f + s) * 0.035f + (talking ? Sin(t * 4 + s) * 0.08f : 0);
                if ((Name == "Odile" && s == -1) || (Name == "L'enfant") || (Name == "M. Rebours" && s == -1)) curl = 0.62f; // elle serre ce qu'il ou elle tient
                Anatomy.Hand(new V3(0, 0, 0), new V3(0, -1, 0), new V3(s, 0, 0), s < 0, curl, Skin, Col.Lerp(Skin, White, 0.28f), true);
                GL.glScalef(0.92f, 1.14f, 0.92f);
                GL.glTranslatef(0, 0.26f, 0); // les objets tenus gardent leurs repères
                Held(s, t);
                GL.glPopMatrix();
            }
        }
        // ce qu'il tient à la main (repère de la main)
        void Held(int s, float t)
        {
            if (Name == "Odile" && s == -1)
            {
                Shapes.Soft(0.02f, -0.415f, 0.075f, 0.2f, 0.02f, 0.26f, 0.008f, C(0x8a5a3c), 8);
                Gfx.Box(0.02f, -0.429f, 0.09f, 0.17f, 0.024f, 0.21f, C(0xf0ead8), 8);
                Shapes.Rod(0.02f, -0.33f, -0.07f, 0.08f, -0.33f, 0.14f, 0.008f, C(0x2a4a90));
            }
            if (Name == "Anatole" && s == 1) Shapes.Soft(0.05f, -0.34f, 0.02f, 0.015f, 0.1f, 0.06f, 0.006f, Gfx.Glow(0xf0e8c8)); // étiquette
            if (Name == "M. Rebours" && s == -1)
            {
                Shapes.Ring(0, -0.43f, 0, 0.045f, 0.008f, Dark);
                Gfx.Cyl(0, -0.62f, 0, 0.075f, 0.075f, 0.03f, Dark, 12);
                Gfx.Cyl(0, -0.59f, 0, 0.06f, 0.06f, 0.11f, Gfx.Glow(0xffd070), 12);
                Gfx.Cyl(0, -0.48f, 0, 0.075f, 0.02f, 0.04f, Dark, 12);
            }
            if (Name == "L'enfant" && s == -1)
            {
                Gfx.Box(0.04f, -0.415f, 0.085f, 0.3f, 0.012f, 0.22f, Gfx.Glow(0xf6f1e4), -10);
                Gfx.Box(0.04f, -0.423f, 0.085f, 0.04f, 0.008f, 0.13f, Gfx.Glow(0x4a4668), -10);
                Gfx.Box(0.04f, -0.423f, 0.165f, 0.06f, 0.008f, 0.04f, Gfx.Glow(0xe0a830), -10);
            }
            if (Name == "L'enfant" && s == 1) Shapes.Rod(0, -0.36f, -0.05f, 0, -0.33f, 0.11f, 0.012f, 0.012f, Gold, 6);
        }

        // ------------------------------------------------------------ tête
        void Head(bool talking, float t)
        {
            bool old = Name == "Anatole", child = Name == "L'enfant";
            // crâne, pommettes, mâchoire et menton d'un seul tenant
            bool stubble = !Extra.Contains("longs") && !Extra.Contains("robe") && !child && !old && !Extra.Contains("barbe") && !Extra.Contains("bec") && !Extra.Contains("chat");
            Gfx.Material(Extra.Contains("bec") || Extra.Contains("chat") ? 9 : (stubble ? 17 : 15));
            float jaw = Extra.Contains("longs") ? 0.9f : Name == "Capitaine Brume" || Name == "Le Critique" || Name == "Honoré" ? 1.08f : (Extra.Contains("robe") || child ? 0.9f : 1f);
            Shapes.Loft(0, 0, 0, Skin, new[] {
                Shapes.R(-0.208f, 0.028f, 0.03f, 0.09f), Shapes.R(-0.19f, 0.058f * jaw, 0.062f, 0.075f), Shapes.R(-0.155f, 0.096f * jaw, 0.1f, 0.045f),
                Shapes.R(-0.11f, 0.122f * jaw, 0.132f, 0.022f), Shapes.R(-0.05f, 0.145f, 0.153f, 0.008f), Shapes.R(0.01f, 0.156f, 0.163f, 0),
                Shapes.R(0.07f, 0.159f, 0.17f, -0.006f), Shapes.R(0.13f, 0.148f, 0.16f, -0.012f), Shapes.R(0.18f, 0.112f, 0.125f, -0.016f),
                Shapes.R(0.207f, 0.062f, 0.07f, -0.018f), Shapes.R(0.218f, 0.001f, 0.001f, -0.018f) }, 0, 34);
            // nez : arête, pointe et ailes
            float nose = old ? 1.4f : (child ? 0.72f : (Name == "Capitaine Brume" ? 1.3f : 1));
            Col tipColour = Name == "Capitaine Brume" ? C(0xd8807a) : Skin;
            Shapes.Loft(0, 0, 0, Skin, new[] { Shapes.R(-0.056f, 0.014f * nose, 0.008f, 0.163f), Shapes.R(-0.04f, 0.022f * nose, 0.022f * nose, 0.166f),
                Shapes.R(-0.012f, 0.013f * nose, 0.02f * nose, 0.163f), Shapes.R(0.03f, 0.01f, 0.012f, 0.16f), Shapes.R(0.062f, 0.012f, 0.006f, 0.158f) }, 0, 16);
            Shapes.Ball(0, -0.036f, 0.17f + 0.017f * nose, 0.015f * nose, 0.012f * nose, 0.012f * nose, tipColour, 12);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Ball(s * 0.018f * nose, -0.044f, 0.17f, 0.011f * nose, 0.009f * nose, 0.011f * nose, tipColour, 10);
                Shapes.Ball(s * 0.011f * nose, -0.053f, 0.176f, 0.005f, 0.003f, 0.004f, Skin.Mul(0.45f), 8);
            }
            Gfx.Material(9);
            var iris = C(Name == "Mme Sibylle" ? 0x2fc8a8 : Name == "Capitaine Brume" || Name == "Maman" || child ? 0x3a6ab8 : 0x5a3a22);
            bool blink = t % 3.9f < 0.13f || (t % 11.7f > 0.3f && t % 11.7f < 0.4f);
            float gaze = ((float)Math.Round(Sin(t * 0.9f) + Sin(t * 2.3f) * 0.6f)) * 0.0028f; // petits sauts du regard
            float raise = startled > 0.3f ? 0.022f : (talking ? Math.Max(0, Sin(t * 2.7f)) * 0.014f : 0); // surprise
            foreach (int s in new[] { -1, 1 })
            {
                float ex = s * 0.066f;
                float big = child ? 1.15f : 1;
                Shapes.Ball(ex, 0.022f, 0.151f, 0.035f * big, blink ? 0.005f : 0.023f * big, 0.022f, blink ? Skin.Mul(0.8f) : C(0xe6e0d8), 18);
                Shapes.Rod(ex - s * 0.034f, blink ? 0.023f : 0.038f, 0.167f, ex, blink ? 0.02f : 0.046f * big, 0.176f, 0.0035f, 0.0048f, C(0x2a1a18), 6); // les cils
                Shapes.Rod(ex, blink ? 0.02f : 0.046f * big, 0.176f, ex + s * 0.037f, blink ? 0.025f : 0.037f, 0.161f, 0.0048f, 0.0025f, C(0x2a1a18), 6);
                Shapes.Ball(s * 0.094f, -0.047f, 0.116f, 0.038f, 0.026f, 0.016f, Col.Lerp(Skin, C(0xd8625a), old ? 0.1f : 0.2f), 14); // la joue
                if (!blink)
                {
                    Shapes.Ball(ex - s * 0.003f + gaze, 0.021f, 0.1705f, 0.0165f * big, 0.017f * big, 0.0055f, iris, 16);
                    Shapes.Ball(ex - s * 0.003f + gaze, 0.021f, 0.175f, 0.0078f * big, 0.0083f * big, 0.0025f, C(0x0c0810), 10);
                    Shapes.Ball(ex + 0.005f + gaze, 0.029f, 0.1778f, 0.0042f, Gfx.Glow(0xf4f6ff), 8);
                }
                float lid = old ? 0.048f : (Name == "Odile" ? 0.062f : 0.057f);
                Shapes.Rod(ex - s * 0.036f, lid + 0.001f, 0.17f, ex, lid + 0.008f, 0.182f, old ? 0.012f : 0.006f, old ? 0.015f : 0.007f, Skin.Mul(0.93f), 6); // paupière
                float tilt = old ? 0.018f : (Name == "Capitaine Brume" ? -0.012f : (Name == "Mme Sibylle" ? 0.012f : 0));
                Col brow = old || Name == "Capitaine Brume" ? C(0xe8e4dc) : Hair.Mul(0.8f);
                float thick = old || Name == "Capitaine Brume" ? 0.012f : 0.006f;
                Shapes.Rod(ex - s * 0.04f, 0.074f + raise + tilt, 0.166f, ex + s * 0.036f, 0.078f + raise - tilt, 0.152f, thick, thick * 0.7f, brow, 6);
                if (!blink) Shapes.Rod(ex - s * 0.028f, 0.008f, 0.17f, ex + s * 0.026f, 0.009f, 0.166f, 0.0045f, 0.0035f, Skin.Mul(0.9f), 6);
                // oreilles
                Shapes.Ball(s * 0.176f, -0.005f, 0, 0.022f, 0.048f, 0.032f, Skin);
                Shapes.Ball(s * 0.186f, -0.005f, 0.006f, 0.01f, 0.025f, 0.017f, Skin.Mul(0.8f), 8);
                if (child || Name.StartsWith("Léont"))
                    for (int f = 0; f < 3; f++) Shapes.Ball(s * (0.075f + f * 0.02f), -0.022f - (f % 2) * 0.012f, 0.153f - f * 0.008f, 0.0035f, Skin.Mul(0.68f), 8);
                if (Name == "Mme Sibylle") Shapes.Ball(ex, 0.047f, 0.162f, 0.038f, 0.012f, 0.012f, C(0x6a3a9a), 8);
            }
            // bouche
            float open = startled > 0.4f ? 0.022f : (talking ? 0.006f + Math.Abs(Sin(t * 13)) * 0.024f : 0.004f);
            var lip = C(Extra.Contains("longs") || Name == "Odile" || Name == "Mme Sibylle" || Name == "Léontine" || Name == "Maman" ? 0xb8434f : 0x8a4a48);
            Shapes.Ball(0, -0.093f, 0.152f, 0.044f, open, 0.012f, Gfx.Glow(0x3a1620), 12);
            float smile = Name == "Maman" || child || Name == "Léontine" ? 0.014f : (Name == "Odile" || old ? -0.006f : 0.004f);
            Shapes.Ball(0, -0.104f - open, 0.158f, 0.026f, 0.0085f, 0.009f, lip, 12);   // lèvre inférieure
            Shapes.Ball(0, -0.087f + open, 0.16f, 0.022f, 0.0055f, 0.007f, lip.Mul(0.88f), 12);
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Rod(0, -0.093f + open, 0.165f, s * 0.046f, -0.091f + smile, 0.151f, 0.007f, 0.004f, lip, 6);
                Shapes.Rod(0, -0.095f - open, 0.163f, s * 0.046f, -0.093f + smile, 0.151f, 0.008f, 0.004f, lip.Mul(0.9f), 6);
            }
            HairAndHats(t);
        }

        void HairAndHats(float t)
        {
            bool bald = Name == "Anatole", top = Extra.Contains("casquette") || Extra.Contains("chapeau") || Extra.Contains("turban");
            if (Extra.Contains("chat"))
            {
                var fur = C(0x55505e);
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Rod(s * 0.11f, 0.15f, 0, s * 0.17f, 0.31f, 0, 0.065f, 0.004f, fur, 10);
                    Shapes.Rod(s * 0.11f, 0.17f, 0.03f, s * 0.155f, 0.27f, 0.025f, 0.03f, 0.003f, C(0xd98a9a), 8);
                    for (int i = 0; i < 3; i++) Shapes.Rod(s * 0.04f, -0.055f - i * 0.018f, 0.19f, s * 0.25f, -0.03f - i * 0.04f, 0.14f, 0.004f, 0.001f, White, 4);
                }
                Shapes.Ball(0, 0.06f, -0.03f, 0.19f, 0.17f, 0.18f, fur, 20);
                return;
            }
            if (Extra.Contains("bec"))
            {
                Shapes.Rod(0, -0.04f, 0.16f, 0, -0.09f, 0.38f, 0.06f, 0.012f, C(0xf2a02a), 10);
                Shapes.Rod(0, -0.09f, 0.16f, 0, -0.11f, 0.3f, 0.035f, 0.008f, C(0xd8801a), 8);
                Shapes.Ball(0, 0.03f, -0.03f, 0.188f, 0.195f, 0.182f, White, 20);
                for (int i = 0; i < 3; i++) Shapes.Rod(-0.02f + i * 0.02f, 0.19f, -0.02f, -0.06f + i * 0.06f, 0.31f, -0.08f, 0.016f, 0.003f, C(0x9a98b0), 5);
                return;
            }
            if (!bald)
            {
                // calotte en arrière du front, nuque et tempes, puis quelques mèches
                Gfx.Material(16);
                Shapes.Loft(0, 0, 0, Hair, top
                    ? new[] { Shapes.R(-0.1f, 0.112f, 0.075f, -0.092f), Shapes.R(-0.02f, 0.158f, 0.118f, -0.064f), Shapes.R(0.06f, 0.165f, 0.146f, -0.035f),
                              Shapes.R(0.12f, 0.155f, 0.166f, -0.016f), Shapes.R(0.165f, 0.12f, 0.135f, -0.012f) } // tout tient sous le chapeau
                    : new[] { Shapes.R(-0.1f, 0.112f, 0.075f, -0.092f), Shapes.R(-0.02f, 0.158f, 0.118f, -0.064f), Shapes.R(0.06f, 0.171f, 0.15f, -0.035f),
                              Shapes.R(0.115f, 0.167f, 0.178f, -0.014f), Shapes.R(0.175f, 0.135f, 0.153f, -0.01f), Shapes.R(0.22f, 0.082f, 0.097f, -0.014f),
                              Shapes.R(0.238f, 0.001f, 0.001f, -0.016f) }, top ? 0.012f : 0.025f, 44);
                for (int i = 0; i < 15 && !top; i++) // la frange, balayée depuis une raie de côté
                {
                    float a = -0.72f + i * 0.118f, low = 0.118f + Math.Abs(a) * 0.03f + (i % 3) * 0.009f;
                    float mx = -0.035f + Sin(a) * 0.08f, ex = Sin(a) * 0.148f + 0.012f, ez = (float)Math.Cos(a) * 0.156f;
                    Col shade = Hair.Mul(i % 3 == 0 ? 1.2f : (i % 3 == 1 ? 1f : 0.86f));
                    Shapes.Rod(-0.065f, 0.214f, 0.02f, mx, 0.2f, ez * 0.8f, 0.024f, 0.028f, shade, 8);
                    Shapes.Rod(mx, 0.2f, ez * 0.8f, ex, low, ez, 0.028f, 0.004f, shade, 8);
                }
                for (int i = 0; i < 7 && !top; i++) // du volume sur le dessus
                    Shapes.Ball(Sin(i * 2.1f) * 0.085f, 0.198f + (i % 2) * 0.014f, -0.03f + (float)Math.Cos(i * 2.1f) * 0.07f, 0.075f, 0.042f, 0.082f, Hair.Mul(0.92f + (i % 3) * 0.08f), 12);
                foreach (int s in new[] { -1, 1 }) Shapes.Rod(s * 0.158f, 0.08f, 0.02f, s * 0.152f, -0.035f, 0.045f, 0.022f, 0.009f, Hair, 8);
                for (int i = 0; i < 14; i++) // mèches sur les côtés et la nuque
                {
                    float a = 1.25f + i * 0.29f;
                    Shapes.Rod(Sin(a) * 0.15f, 0.16f, (float)Math.Cos(a) * 0.15f - 0.02f, Sin(a) * 0.162f, -0.01f - (i % 3) * 0.02f, (float)Math.Cos(a) * 0.14f - 0.05f, 0.028f, 0.006f, Hair.Mul(0.85f + (i % 4) * 0.1f), 8);
                }
                if (Extra.Contains("longs")) // les cheveux tombent sur la nuque et les épaules
                    for (int i = 0; i < 17; i++)
                    {
                        float a = 1.15f + i * 0.25f, side = Sin(a), back = (float)Math.Cos(a);
                        Shapes.Rod(side * 0.16f, 0.12f, back * 0.15f - 0.02f, side * 0.185f, -0.17f, back * 0.15f - 0.04f, 0.04f, 0.034f, Hair.Mul(0.9f + (i % 3) * 0.08f), 8);
                        Shapes.Rod(side * 0.185f, -0.17f, back * 0.15f - 0.04f, side * 0.17f, -0.36f - (i % 2) * 0.03f, back * 0.13f - 0.05f, 0.034f, 0.006f, Hair.Mul(0.9f + (i % 3) * 0.08f), 8);
                    }
                Gfx.Material(9);
            }
            else
            {
                foreach (int s in new[] { -1, 1 })
                    for (int i = 0; i < 4; i++) Shapes.Ball(s * (0.17f + i % 2 * 0.012f), 0.03f + i * 0.018f, 0.02f - i * 0.045f, 0.045f, Hair, 8);
                for (int i = 0; i < 3; i++) Shapes.Rod(-0.03f + i * 0.03f, 0.2f, 0, -0.02f + i * 0.045f, 0.3f, 0.02f, 0.006f, 0.003f, Hair, 5);
            }

            if (Name == "Odile")
            {
                Shapes.Ball(0, 0.11f, -0.2f, 0.09f, Hair, 14);
                Shapes.Rod(-0.1f, 0.2f, -0.17f, 0.1f, 0.02f, -0.26f, 0.008f, C(0xf2c14e)); // crayon dans le chignon
            }
            if (Extra.Contains("coiffe"))
            {
                Shapes.Soft(0, 0.228f, 0.035f, 0.23f, 0.1f, 0.15f, 0.025f, White);
                Gfx.Box(0, 0.23f, 0.112f, 0.022f, 0.065f, 0.008f, C(0xc8364a));
                Gfx.Box(0, 0.23f, 0.113f, 0.065f, 0.022f, 0.008f, C(0xc8364a));
            }
            if (Extra.Contains("lunettes"))
            {
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Ring(s * 0.068f, 0.02f, 0.19f, 0.052f, 0.0065f, Dark);
                    Shapes.Rod(s * 0.12f, 0.028f, 0.185f, s * 0.182f, 0.01f, 0.01f, 0.006f, Dark);
                }
                Shapes.Rod(-0.018f, 0.032f, 0.192f, 0.018f, 0.032f, 0.192f, 0.006f, Dark);
            }
            if (Extra.Contains("barbe"))
            {
                var white = C(0xdedad2);
                Gfx.Material(16);
                // une barbe d'un seul tenant, qui suit la mâchoire
                Shapes.Loft(0, 0, 0, white, new[] {
                    Shapes.R(-0.272f, 0.014f, 0.012f, 0.15f), Shapes.R(-0.245f, 0.055f, 0.04f, 0.128f), Shapes.R(-0.205f, 0.102f, 0.076f, 0.092f),
                    Shapes.R(-0.15f, 0.132f, 0.108f, 0.05f), Shapes.R(-0.105f, 0.142f, 0.108f, 0.038f), Shapes.R(-0.06f, 0.15f, 0.085f, 0.015f) }, 0.04f, 44);
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Rod(0, -0.063f, 0.18f, s * 0.085f, -0.095f, 0.15f, 0.022f, 0.008f, white, 8); // moustache
                    Shapes.Rod(s * 0.15f, 0.02f, 0.02f, s * 0.138f, -0.09f, 0.05f, 0.016f, 0.03f, white, 8); // favoris
                }
            }
            if (Name == "M. Rebours")
            {
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Rod(0, -0.064f, 0.182f, s * 0.08f, -0.072f, 0.158f, 0.018f, 0.009f, Hair, 8);
                    Shapes.Rod(s * 0.08f, -0.072f, 0.158f, s * 0.11f, -0.03f, 0.13f, 0.009f, 0.004f, Hair, 8);
                }
            }
            if (Name == "Capitaine Brume")
            {
                Gfx.Cyl(0, 0.165f, -0.01f, 0.188f, 0.188f, 0.075f, Dark, 20);
                Gfx.Cyl(0, 0.238f, -0.01f, 0.19f, 0.245f, 0.08f, White, 22);
                Shapes.Soft(0, 0.172f, 0.19f, 0.25f, 0.025f, 0.14f, 0.012f, Dark);
                Shapes.Ring(0, 0.215f, 0.19f, 0.022f, 0.006f, Gfx.Glow(0xf2c14e), 0, 10);
                Gfx.Box(0, 0.2f, 0.19f, 0.012f, 0.055f, 0.008f, Gfx.Glow(0xf2c14e));
                Shapes.Rod(0.035f, -0.1f, 0.17f, 0.12f, -0.14f, 0.25f, 0.012f, C(0x5a3420));             // pipe
                Gfx.Cyl(0.125f, -0.15f, 0.258f, 0.025f, 0.033f, 0.065f, C(0x6a3a24), 12);
                for (int i = 0; i < 4; i++)
                {
                    float k = (t * 0.4f + i / 4f) % 1;
                    Shapes.Ball(0.14f + k * 0.2f + Sin(t + i * 2) * 0.02f, -0.07f + k * 0.3f, 0.26f, 0.008f + k * 0.022f, C(0xb8b4c8).Mul(1 - k * 0.4f), 8);
                }
            }
            else if (Extra.Contains("casquette"))
            {
                Gfx.Cyl(0, 0.17f, 0, 0.185f, 0.21f, 0.115f, Coat, 22);
                Gfx.Cyl(0, 0.19f, 0, 0.192f, 0.197f, 0.035f, C(0xc8364a), 22);
                Shapes.Soft(0, 0.175f, 0.2f, 0.24f, 0.022f, 0.15f, 0.01f, Dark);
                Shapes.Ball(0, 0.245f, 0.21f, 0.032f, 0.032f, 0.012f, Gfx.Glow(0xf2c14e), 10);
            }
            if (Extra.Contains("turban"))
            {
                var silk = C(0x7b2d8e);
                Shapes.Ball(0, 0.185f, -0.02f, 0.215f, 0.12f, 0.205f, silk, 22);
                for (int i = 0; i < 3; i++) Shapes.Ring(0, 0.15f + i * 0.045f, -0.02f, 0.212f - i * 0.032f, 0.024f, i == 1 ? C(0x9a45ae) : silk.Mul(0.8f), 1);
                Shapes.Ball(0, 0.19f, 0.198f, 0.034f, 0.045f, 0.022f, Gfx.Glow(0x6ff0d0));
                Shapes.Ring(0, 0.19f, 0.205f, 0.043f, 0.009f, C(0xf2c14e), 0, 14);
                Shapes.Rod(0, 0.23f, 0.18f, 0.07f, 0.46f, 0.05f, 0.028f, 0.004f, C(0x2fa39a), 6);        // plume
                foreach (int s in new[] { -1, 1 }) Shapes.Ring(s * 0.19f, -0.085f, 0.01f, 0.04f, 0.008f, C(0xf2c14e), 0, 14);
            }
            if (Extra.Contains("chapeau"))
            {
                Gfx.Cyl(0, 0.17f, -0.01f, 0.29f, 0.29f, 0.022f, Dark, 24);
                Gfx.Cyl(0, 0.19f, -0.01f, 0.165f, 0.15f, 0.28f, Dark, 22);
                Gfx.Cyl(0, 0.2f, -0.01f, 0.169f, 0.167f, 0.05f, C(0xc8364a), 22);
            }
            if (Name == "Léontine")
            {
                foreach (int s in new[] { -1, 1 })
                {
                                    Shapes.Rod(0, 0.23f, -0.02f, s * 0.1f, 0.27f, -0.02f, 0.012f, 0.05f, C(0xf2c14e), 8);
                }
            }
            if (Name == "L'enfant")
                for (int i = 0; i < 6; i++)
                    Shapes.Rod(Sin(i * 1.9f) * 0.07f, 0.19f, -0.03f + (float)Math.Cos(i * 2.3f) * 0.07f,
                        Sin(i * 1.9f) * 0.16f, 0.28f + (i % 3) * 0.015f, -0.03f + (float)Math.Cos(i * 2.3f) * 0.13f, 0.034f, 0.004f, Hair, 6);
            if (Name == "Maman")
            {
                Shapes.Ball(0, 0.12f, -0.19f, 0.1f, 0.09f, 0.09f, Hair, 14);
                Shapes.Ring(0, 0.12f, -0.2f, 0.095f, 0.012f, C(0x6a8ac8), 0, 14);
            }
        }
    }
}
