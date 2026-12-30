// Ce qu'on aperçoit derrière chaque porte : le lieu suivant, sans y entrer.
// Repère : le seuil est à z = 0, on regarde vers -z.
using System;

namespace Nameless
{
    static class Beyond
    {
        static Col C(int rgb) { return new Col(rgb); }
        static Col Glow(int rgb) { return Gfx.Glow(rgb); }

        static void Ground(float y, int a, int b, float depth)
        {
            for (int i = 0; i < (int)depth; i++)
                for (int k = -4; k < 4; k++)
                    Gfx.Floor(k, -i - 1, k + 1, -i, y, C(((i + k) & 1) == 0 ? a : b));
        }

        static void Stars()
        {
            var r = new Random(8);
            for (int i = 0; i < 60; i++)
                Gfx.Box((float)r.NextDouble() * 16 - 8, 1.6f + (float)r.NextDouble() * 4.5f, -11.8f, 0.03f, 0.03f, 0.01f, Glow(0xd8e0ff));
        }

        static void Lamp(float x, float y, float z)
        {
            Gfx.Cyl(x, y, z, 0.06f, 0.045f, 2.3f, C(0x2a2c3d), 8);
            Gfx.Sphere(x, y + 2.42f, z, 0.14f, 0.16f, 0.14f, Glow(0xffd58a), 12);
        }

        public static void Draw(string to)
        {
            Gfx.Material(0);
            switch (to)
            {
                case "ecole": Stairs(); break;
                case "gare": Platform(); break;
                case "galerie": Gallery(); break;
                case "cafe": Cafe(); break;
                case "port": Quay(); break;
                case "maison": HomeInside(); break;
            }
        }

        // l'escalier qui descend vers l'école, éclairé d'en bas
        static void Stairs()
        {
            for (int i = 0; i < 12; i++)
            {
                float y = -0.19f * (i + 1), z = -0.34f * i - 0.17f;
                Gfx.Box(0, y - 0.1f, z, 1.6f, 0.2f, 0.34f, Glow(i % 2 == 0 ? 0x4a4658 : 0x3c3848));
                Gfx.Box(0, y + 0.005f, z + 0.16f, 1.6f, 0.02f, 0.03f, Glow(0xa89870));
            }
            foreach (int k in new[] { -1, 1 })
            {
                Gfx.Box(k * 0.9f, 0.1f, -2.9f, 0.2f, 5.6f, 5.8f, Glow(k < 0 ? 0x2c443e : 0x24383a));
                Shapes.Rod(k * 0.72f, 0.9f, 0, k * 0.72f, -1.35f, -4.1f, 0.028f, C(0x8a6a44));
            }
            Gfx.Box(0, -2.5f, -4.9f, 1.9f, 0.1f, 1.8f, C(0x7a5a3a));          // le palier
            Gfx.Box(0, 0.1f, -5.75f, 1.9f, 5.6f, 0.1f, Glow(0x4a5a3c));
            Gfx.Box(0, 2.75f, -2.9f, 1.9f, 0.1f, 5.8f, Glow(0x1c2a2c));                         // le plafond
            Gfx.Sphere(0, 0.1f, -4.6f, 0.14f, 0.07f, 0.14f, Glow(0xffe2a8), 10);
            Gfx.Box(0, -1.55f, -5.68f, 0.9f, 1.8f, 0.03f, Glow(0xffd898));    // la porte de la classe, entrouverte
            Gfx.Box(-0.25f, -1.55f, -5.64f, 0.42f, 1.8f, 0.05f, C(0x6a4a34));
            Shapes.Rod(0.2f, -0.17f, -0.14f, 0.34f, -0.17f, -0.22f, 0.012f, C(0xee6c5b)); // le crayon sur la marche
        }

        // le quai de la gare, sous l'horloge
        static void Platform()
        {
            Ground(0, 0x4a5560, 0x566270, 5);
            Gfx.Box(0, 0.015f, -4.6f, 8, 0.02f, 0.2f, C(0xe0c050));
            Gfx.Floor(-8, -12, 8, -5, -0.5f, C(0x14242a));
            foreach (float z in new[] { -6.0f, -7.3f }) Gfx.Box(0, -0.42f, z, 14, 0.1f, 0.09f, C(0x9aa4b0));
            for (float x = -7; x < 7; x += 0.8f) Gfx.Box(x, -0.48f, -6.65f, 0.3f, 0.06f, 2f, C(0x4a3628));
            Lamp(-1.5f, 0, -3.6f); Lamp(2.2f, 0, -4.2f);
            Gfx.Cyl(0.55f, 0, -4, 0.07f, 0.05f, 2.1f, C(0x22303a), 10);
            Gfx.Sphere(0.55f, 2.35f, -4, 0.36f, 0.36f, 0.08f, C(0x22303a), 20);
            Gfx.Sphere(0.55f, 2.35f, -3.93f, 0.3f, 0.3f, 0.03f, Glow(0xf4ecd4), 20);
            Gfx.Box(0.55f, 2.45f, -3.89f, 0.025f, 0.2f, 0.01f, C(0x14101c));
            Gfx.Box(0.62f, 2.35f, -3.89f, 0.15f, 0.025f, 0.01f, C(0x14101c));
            Gfx.Box(-0.7f, 0.42f, -4.1f, 1.2f, 0.08f, 0.4f, C(0x8a5a3c));     // un banc
            Gfx.Box(-0.7f, 0.72f, -4.32f, 1.2f, 0.35f, 0.06f, C(0x8a5a3c));
            foreach (int k in new[] { -1, 1 }) Gfx.Box(-0.7f + k * 0.5f, 0.2f, -4.1f, 0.06f, 0.4f, 0.36f, C(0x23242f));
            for (int i = 0; i < 14; i++) // les sapins, au loin
                Gfx.Cyl(-7 + i * 1.05f, -0.5f, -10 - (i % 3) * 0.5f, 0.55f, 0.02f, 2.2f + (i % 4) * 0.4f, C(0x123038), 8);
            Stars();
        }

        // la galerie : un tapis rouge et des toiles
        static void Gallery()
        {
            Ground(0, 0x3a3440, 0x443e4a, 6);
            Gfx.Floor(-0.55f, -5.8f, 0.55f, 0, 0.012f, C(0x8a2a3a));
            Gfx.Box(0, 1.6f, -6, 7, 3.2f, 0.1f, C(0xd8d2c8));
            Gfx.Box(0, 3.2f, -3, 7, 0.08f, 6, Glow(0x5a5660));
            foreach (int k in new[] { -1, 1 })
            {
                Gfx.Box(k * 2.4f, 1.6f, -3, 0.1f, 3.2f, 6, C(0xc8c2b8));
                for (int i = 0; i < 3; i++)
                {
                    float z = -1.4f - i * 1.6f;
                    Gfx.Box(k * 2.33f, 1.55f, z, 0.03f, 0.85f, 0.75f, C(0xc9a04a));
                    Gfx.Box(k * 2.31f, 1.55f, z, 0.02f, 0.7f, 0.6f, C(i == 0 ? 0x2f6a8a : (i == 1 ? 0x6a4a8a : 0x3a7a5a)));
                }
            }
            Gfx.Box(0, 1.65f, -5.93f, 1.5f, 1.1f, 0.04f, C(0xc9a04a));        // la grande toile : le phare
            Gfx.Box(0, 1.65f, -5.9f, 1.32f, 0.92f, 0.02f, C(0x2a3a6a));
            Gfx.Box(0.2f, 1.65f, -5.88f, 0.14f, 0.62f, 0.01f, Glow(0xeae4da));
            foreach (float y in new[] { 1.55f, 1.82f }) Gfx.Box(0.2f, y, -5.87f, 0.15f, 0.09f, 0.01f, C(0xb8434f));
            Gfx.Sphere(0.2f, 2.0f, -5.87f, 0.09f, 0.08f, 0.02f, Glow(0xffe58a), 10);
            foreach (float x in new[] { -1f, 0f, 1f }) Gfx.Sphere(x, 2.95f, -5.6f, 0.09f, 0.06f, 0.09f, Glow(0xfff2d0), 10);
        }

        // le café des Insomniaques
        static void Cafe()
        {
            Ground(0, 0x1e1a22, 0xc8bca8, 6);
            Gfx.Box(0, 1.6f, -6, 7, 3.2f, 0.1f, C(0x6a2430));
            Gfx.Box(0, 3.2f, -3, 7, 0.08f, 6, Glow(0x2c1820));
            foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 3f, 1.6f, -3, 0.1f, 3.2f, 6, C(0x5a2028));
            Gfx.Box(0, 0.55f, -4.6f, 3.6f, 1.1f, 0.5f, C(0x5a3424));          // le comptoir
            Gfx.Box(0, 1.13f, -4.6f, 3.8f, 0.06f, 0.62f, C(0xc9a86a));
            foreach (float y in new[] { 1.65f, 2.2f })
            {
                Gfx.Box(0, y, -5.86f, 3.2f, 0.05f, 0.22f, C(0x4a2a1c));
                for (int i = 0; i < 15; i++)
                    Gfx.Cyl(-1.45f + i * 0.21f, y + 0.02f, -5.84f, 0.05f, 0.022f, 0.3f, C(i % 3 == 0 ? 0x2a6a4a : (i % 3 == 1 ? 0x8a5a2a : 0x33486a)), 8);
            }
            foreach (float x in new[] { -1.35f, 1.35f })
            {
                Gfx.Cyl(x, 0, -2.6f, 0.04f, 0.04f, 0.72f, C(0x22242f), 8);
                Gfx.Cyl(x, 0.72f, -2.6f, 0.36f, 0.36f, 0.04f, C(0x7a5238), 18);
                Gfx.Sphere(x, 0.82f, -2.6f, 0.04f, 0.06f, 0.04f, Glow(0xffc870), 8); // la bougie
                Gfx.Box(x + (x < 0 ? -0.45f : 0.45f), 0.45f, -2.6f, 0.36f, 0.05f, 0.36f, C(0x8a2846));
            }
            foreach (float x in new[] { -1.1f, 0f, 1.1f })
            {
                Gfx.Box(x, 2.95f, -4.4f, 0.02f, 0.5f, 0.02f, C(0x22242f));
                Gfx.Cyl(x, 2.6f, -4.4f, 0.2f, 0.05f, 0.14f, Glow(0xffb45a), 12);
            }
        }

        // le quai de Port-Lanoë
        static void Quay()
        {
            Ground(0, 0x5a506c, 0x655a76, 4);
            Gfx.Box(0, -0.2f, -4.1f, 8, 0.4f, 0.2f, C(0x3a3450));
            Gfx.Floor(-12, -12, 12, -4.2f, -0.45f, C(0x1f3360));
            for (int i = 0; i < 24; i++) Gfx.Box(-5 + (i * 2.7f) % 10, -0.43f, -4.8f - (i % 6) * 0.9f, 0.7f, 0.008f, 0.03f, Glow(0x6a86c8));
            foreach (float x in new[] { -1.6f, 1.6f }) Gfx.Cyl(x, 0, -3.8f, 0.14f, 0.12f, 0.6f, C(0x4a3430), 8);
            Lamp(-1.9f, 0, -2.8f);
            Shapes.Hull(0.3f, -0.45f, -6.2f, 2.6f, 0.45f, 1.0f, C(0x2f5a9a), true);
            Gfx.Cyl(0.3f, -0.2f, -6.2f, 0.05f, 0.03f, 2.6f, C(0x7a5a40), 10);
            for (int i = 0; i < 9; i++) Gfx.Box(0.35f + (1.0f - i * 0.11f) / 2, 0.55f + i * 0.19f, -6.2f, 1.0f - i * 0.11f, 0.195f, 0.02f, C(0xe0d8ee));
            for (int i = 0; i < 5; i++)
            {
                float x = -4.4f + i * 2.2f;
                Gfx.Box(x, 0.5f, -10.5f, 1.6f, 1.7f, 0.4f, C(i % 2 == 0 ? 0x4a3a62 : 0x34466a));
                Gfx.Cyl(x, 1.35f, -10.5f, 1.15f, 0.02f, 0.7f, C(0x2a2038), 4);
                Gfx.Box(x - 0.3f, 0.6f, -10.27f, 0.24f, 0.32f, 0.02f, Glow(0xffd070));
            }
            Stars();
        }

        // l'intérieur du train de nuit
        public static void Compartment()
        {
            Gfx.Floor(-0.63f, -2.25f, 0.63f, 0, 0.012f, Glow(0x4a3028));
            Gfx.Floor(-0.22f, -2.25f, 0.22f, 0, 0.02f, Glow(0x7a2432));
            Gfx.Box(0, 1.05f, -2.24f, 1.26f, 2.1f, 0.03f, Glow(0x8a6444));
            Gfx.Box(0, 1.4f, -2.21f, 0.6f, 0.62f, 0.02f, C(0x1a2448));                       // la fenêtre, de l'autre côté
            Gfx.Box(0, 1.4f, -2.19f, 0.03f, 0.62f, 0.01f, C(0x3a2a28));
            foreach (int k in new[] { -1, 1 })
                for (int i = 0; i < 2; i++)
                {
                    float z = -0.75f - i * 0.85f;
                    Shapes.Soft(k * 0.45f, 0.42f, z, 0.34f, 0.16f, 0.55f, 0.05f, Glow(0x7a2636));  // l'assise
                    Shapes.Soft(k * 0.55f, 0.86f, z - 0.24f, 0.16f, 0.75f, 0.12f, 0.05f, Glow(0x8a2e40));
                    Gfx.Box(k * 0.45f, 0.18f, z, 0.3f, 0.36f, 0.4f, C(0x2a2028));
                }
            foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 0.63f, 1.05f, -1.15f, 0.02f, 2.1f, 2.2f, Glow(0x6a4a36)); // les boiseries
            Gfx.Box(0, 2.11f, -1.15f, 1.26f, 0.02f, 2.2f, Glow(0x9a805c));
            foreach (float z in new[] { -0.6f, -1.6f }) Gfx.Sphere(0, 2.06f, z, 0.1f, 0.035f, 0.1f, Glow(0xffe2a8), 10);
        }

        // la maison, vue du seuil : la lampe est allumée à la fenêtre
        static void HomeInside()
        {
            for (int i = 0; i < 8; i++) Gfx.Floor(-1.2f + i * 0.3f, -1.75f, -0.9f + i * 0.3f, 0, 0.004f, C(i % 2 == 0 ? 0x7a4e3c : 0x6c4434));
            Gfx.Floor(-0.6f, -1.4f, 0.6f, -0.4f, 0.01f, C(0x8a3a52));
            Gfx.Box(0, 1.3f, -1.76f, 2.4f, 2.6f, 0.05f, C(0xa87a72));
            foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 1.2f, 1.3f, -0.9f, 0.05f, 2.6f, 1.8f, C(0x966a68));
            Gfx.Box(0, 1.5f, -1.72f, 0.9f, 0.75f, 0.02f, C(0x22305a));
            Gfx.Box(0, 1.5f, -1.7f, 0.035f, 0.75f, 0.02f, C(0xe8dfc8));
            Gfx.Box(0, 1.5f, -1.7f, 0.9f, 0.035f, 0.02f, C(0xe8dfc8));
            Gfx.Box(0, 0.74f, -1.45f, 0.9f, 0.05f, 0.42f, C(0x8a5a3c));
            foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 0.38f, 0.37f, -1.45f, 0.06f, 0.72f, 0.3f, C(0x6a4430));
            Gfx.Cyl(0.18f, 0.76f, -1.45f, 0.09f, 0.04f, 0.2f, C(0x6a8ac8), 14);
            Gfx.Cyl(0.18f, 0.98f, -1.45f, 0.17f, 0.1f, 0.2f, Glow(0xffd898), 16);
            Gfx.Cyl(-0.2f, 0.77f, -1.42f, 0.1f, 0.12f, 0.08f, C(0xe8e0d0), 14);
        }

        // le chemin du phare, visible du port : il part du portillon et monte vers la lumière
        public const float TowerX = -31, TowerY = 2.4f, TowerZ = 2;

        public static void LighthousePath()
        {
            var r = new Random(11);
            Gfx.Floor(-46, -6, -13, 18, -0.6f, C(0x1a2c2a));
            Func<float, float[]> at = t => new[] {
                -13.2f - 16.3f * t,
                TowerY * t * t * (3 - 2 * t),
                6.2f + (TowerZ - 6.2f) * t + (float)Math.Sin(t * 6.283f) * 1.5f };
            for (int i = 0; i <= 44; i++)
            {
                var p = at(i / 44f);
                Gfx.Box(p[0], (p[1] - 0.6f) / 2 - 0.05f, p[2], 0.42f, p[1] + 0.5f, 3.6f, C(i % 3 == 0 ? 0x2c4a3e : 0x26403a));
                for (int k = -1; k <= 1; k++)
                    Shapes.Soft(p[0], p[1], p[2] + k * 0.42f, 0.35f, 0.07f, 0.38f, 0.025f, C(0x8a80a0).Mul(0.8f + (float)r.NextDouble() * 0.35f));
            }
            var wood = C(0x7a5238);
            for (int i = 0; i <= 44; i += 4)
                foreach (int k in new[] { -1, 1 })
                {
                    var p = at(i / 44f);
                    Gfx.Cyl(p[0], p[1] - 0.05f, p[2] + k * 0.85f, 0.06f, 0.05f, 0.8f, wood, 8);
                    if (i + 4 > 44) continue;
                    var q = at((i + 4) / 44f);
                    Shapes.Rod(p[0], p[1] + 0.68f, p[2] + k * 0.85f, q[0], q[1] + 0.68f, q[2] + k * 0.85f, 0.018f, C(0xc8a870));
                }
            for (int i = 6; i <= 42; i += 9)
            {
                var p = at(i / 44f);
                float side = i % 2 == 0 ? -1.15f : 1.15f;
                Gfx.Cyl(p[0], p[1], p[2] + side, 0.045f, 0.035f, 1.3f, C(0x2a2c3d), 8);
                Gfx.Box(p[0], p[1] + 1.38f, p[2] + side, 0.18f, 0.22f, 0.18f, Gfx.Glow(0xffd58a));
            }
            Gfx.Cyl(TowerX, -0.6f, TowerZ, 3.4f, 2.4f, TowerY + 0.55f, C(0x3a3450), 22);
            Shapes.Lighthouse(TowerX, TowerY - 0.1f, TowerZ, 0.75f);
        }
    }
}
