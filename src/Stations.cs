// Chaque énigme a son meuble : on doit reconnaître, avant même de cliquer, ce qu'on va manipuler.
// Repère local : le meuble est centré à l'origine, sa face avant regarde +z.
using System;

namespace Nameless
{
    static class Stations
    {
        static Col C(int rgb) { return new Col(rgb); }
        static Col Glow(int rgb) { return Gfx.Glow(rgb); }
        static float Sin(double a) { return (float)Math.Sin(a); }
        static float Cos(double a) { return (float)Math.Cos(a); }

        const int Wood = 0x8a5a3c, Dark = 0x4a3020, Brass = 0xd9a04a, Iron = 0x3a3c48, Steel = 0x9aa0b4, Paper = 0xf0e8d0;

        static void Rod(float x0, float y0, float z0, float x1, float y1, float z1, float r, int color) { Shapes.Rod(x0, y0, z0, x1, y1, z1, r, C(color)); }

        // plateau épais, ceinture et quatre pieds tournés
        static void Table(float w, float d, float h, int top)
        {
            Gfx.Material(1);
            Shapes.Soft(0, h - 0.035f, 0, w, 0.07f, d, 0.022f, C(top));
            foreach (int b in new[] { -1, 1 }) Gfx.Box(0, h - 0.12f, b * (d / 2 - 0.08f), w - 0.2f, 0.1f, 0.03f, C(top).Mul(0.8f));
            foreach (int a in new[] { -1, 1 })
            {
                Gfx.Box(a * (w / 2 - 0.08f), h - 0.12f, 0, 0.03f, 0.1f, d - 0.2f, C(top).Mul(0.8f));
                foreach (int b in new[] { -1, 1 })
                {
                    float x = a * (w / 2 - 0.09f), z = b * (d / 2 - 0.09f);
                    Shapes.Rod(x, 0, z, x, h - 0.07f, z, 0.028f, 0.045f, C(top).Mul(0.65f), 10);
                    Shapes.Ball(x, 0.2f, z, 0.042f, C(top).Mul(0.65f), 10);
                }
            }
            Gfx.Material(0);
        }

        // feuille couverte de quelques lignes
        static void Sheet(float x, float y, float z, float w, float d, float turn, int lines)
        {
            GL.glPushMatrix(); GL.glTranslatef(x, y, z); GL.glRotatef(turn, 0, 1, 0);
            Gfx.Box(0, 0, 0, w, 0.005f, d, Glow(Paper));
            for (int i = 0; i < lines; i++) Gfx.Box(-w * 0.05f, 0.004f, -d * 0.35f + i * d * 0.7f / Math.Max(1, lines - 1), w * (i % 3 == 2 ? 0.5f : 0.7f), 0.002f, 0.008f, C(0x55587a));
            GL.glPopMatrix();
        }

        // cadenas à molettes, de face
        static void Padlock(float x, float y, float z, int wheels)
        {
            Gfx.Material(7);
            float w = wheels * 0.055f + 0.02f;
            Shapes.Soft(x, y, z, w, 0.09f, 0.05f, 0.012f, C(Brass));
            for (int i = 0; i < wheels; i++)
            {
                float cx = x - w / 2 + 0.038f + i * 0.055f;
                Gfx.Box(cx, y, z + 0.027f, 0.042f, 0.065f, 0.006f, Glow(0xe8e0cc));
                Gfx.Box(cx, y, z + 0.032f, 0.008f, 0.032f, 0.003f, C(0x2a2030));
            }
            Shapes.Rod(x - w * 0.3f, y + 0.04f, z, x - w * 0.3f, y + 0.11f, z, 0.012f, C(Steel));
            Shapes.Rod(x + w * 0.3f, y + 0.04f, z, x + w * 0.3f, y + 0.11f, z, 0.012f, C(Steel));
            Shapes.Rod(x - w * 0.3f, y + 0.11f, z, x + w * 0.3f, y + 0.11f, z, 0.012f, C(Steel));
            Gfx.Material(0);
        }

        static void Trophy(float x, float y, float z, float s)
        {
            Gfx.Cyl(x, y, z, 0.08f * s, 0.06f * s, 0.06f * s, C(0x3a2a30), 14);
            Gfx.Material(7);
            Gfx.Cyl(x, y + 0.06f * s, z, 0.018f * s, 0.018f * s, 0.1f * s, C(Brass), 10);
            Gfx.Cyl(x, y + 0.16f * s, z, 0.035f * s, 0.11f * s, 0.15f * s, C(0xe8c050), 16);
            foreach (int k in new[] { -1, 1 }) Shapes.Ring(x + k * 0.11f * s, y + 0.26f * s, z, 0.045f * s, 0.009f * s, C(0xe8c050), 0, 14);
            Gfx.Material(0);
        }

        // roue dentée posée face au joueur
        static void Gear(float x, float y, float z, float r, int teeth, int color)
        {
            Gfx.Material(7);
            Shapes.Ring(x, y, z, r, r * 0.16f, C(color), 0, 22);
            for (int i = 0; i < teeth; i++)
            {
                double a = i * Math.PI * 2 / teeth;
                Shapes.Rod(x + Cos(a) * r, y + Sin(a) * r, z, x + Cos(a) * r * 1.3f, y + Sin(a) * r * 1.3f, z, r * 0.11f, C(color));
            }
            for (int i = 0; i < 4; i++)
            {
                double a = i * Math.PI / 4;
                Shapes.Rod(x - Cos(a) * r, y - Sin(a) * r, z, x + Cos(a) * r, y + Sin(a) * r, z, r * 0.07f, C(color));
            }
            Shapes.Ball(x, y, z, r * 0.22f, C(Iron), 10);
            Gfx.Material(0);
        }

        // panneau de tuyaux coudés avec leurs brides et une vanne rouge
        static void Pipework(int copper, float y)
        {
            float[][] run =
            {
                new[] { -0.55f, y, -0.2f, y }, new[] { -0.2f, y, -0.2f, y + 0.45f }, new[] { -0.2f, y + 0.45f, 0.2f, y + 0.45f },
                new[] { 0.2f, y + 0.45f, 0.2f, y + 0.12f }, new[] { 0.2f, y + 0.12f, 0.55f, y + 0.12f }
            };
            Gfx.Material(7);
            foreach (var p in run)
            {
                Rod(p[0], p[1], 0.24f, p[2], p[3], 0.24f, 0.045f, copper);
                Shapes.Ball(p[0], p[1], 0.24f, 0.062f, C(copper).Mul(0.8f), 12);
                Shapes.Ball(p[2], p[3], 0.24f, 0.062f, C(copper).Mul(0.8f), 12);
            }
            Shapes.Ring(0, y + 0.45f, 0.34f, 0.09f, 0.018f, C(0xc8363a), 0, 18);
            for (int i = 0; i < 3; i++) Rod(-Cos(i * 1.05) * 0.09f, y + 0.45f - Sin(i * 1.05) * 0.09f, 0.34f, Cos(i * 1.05) * 0.09f, y + 0.45f + Sin(i * 1.05) * 0.09f, 0.34f, 0.01f, 0xc8363a);
            Rod(0, y + 0.45f, 0.24f, 0, y + 0.45f, 0.34f, 0.018f, Iron);
            Gfx.Material(0);
        }

        static void Painting(float x, float y, float z, int color, int motif)
        {
            Gfx.Material(1);
            Shapes.Soft(x, y, z, 0.5f, 0.62f, 0.05f, 0.012f, C(0xb8863a));
            Gfx.Material(0);
            Gfx.Box(x, y, z + 0.03f, 0.4f, 0.52f, 0.006f, Glow(color));
            var ink = Glow(0xf0e8d8);
            if (motif == 0) { Gfx.Box(x, y - 0.14f, z + 0.036f, 0.34f, 0.05f, 0.004f, ink); for (int i = 0; i < 3; i++) Gfx.Box(x - 0.1f + i * 0.1f, y - 0.06f, z + 0.036f, 0.02f, 0.12f, 0.004f, ink); }       // le quai
            else if (motif == 1) { Gfx.Box(x, y, z + 0.036f, 0.2f, 0.24f, 0.004f, ink); Gfx.Box(x, y, z + 0.04f, 0.012f, 0.24f, 0.003f, C(0x2a2030)); Gfx.Box(x, y, z + 0.04f, 0.2f, 0.012f, 0.003f, C(0x2a2030)); } // la fenêtre
            else if (motif == 2) { for (int i = 0; i < 5; i++) { double a = i * Math.PI * 2 / 5 + 1.57; Shapes.Rod(x, y, z + 0.038f, x + Cos(a) * 0.14f, y + Sin(a) * 0.14f, z + 0.038f, 0.028f, 0.002f, ink, 6); } } // l'étoile
            else { Shapes.Rod(x, y - 0.18f, z + 0.036f, x, y + 0.1f, z + 0.036f, 0.05f, 0.03f, ink, 8); Shapes.Ball(x, y + 0.14f, z + 0.036f, 0.04f, 0.04f, 0.008f, Glow(0xffd45e), 10); } // le phare
        }

        // renvoie false si ce poste n'a pas de meuble particulier
        public static bool Draw(Spot s)
        {
            switch (s.Id)
            {
                // ------------------------------------------------------------ l'école
                case "tableau":
                    Gfx.Material(1);
                    Gfx.Box(0, 1.55f, 0, 2.9f, 1.6f, 0.08f, C(Wood));
                    Gfx.Material(0);
                    Gfx.Box(0, 1.55f, 0.05f, 2.7f, 1.4f, 0.02f, C(0x1e3a30));
                    var chalk = Glow(0xd8e8dc);
                    for (int row = 0; row < 4; row++)          // le message chiffré : des mots, des blancs
                    {
                        float x = -1.2f;
                        for (int i = 0; i < 17; i++)
                        {
                            if ((i + row * 2) % 6 == 5) { x += 0.1f; continue; }
                            float y = 1.98f - row * 0.2f;
                            Gfx.Box(x, y, 0.065f, 0.014f, 0.1f, 0.004f, chalk);
                            Gfx.Box(x + 0.022f, y + ((i + row) % 3 - 1) * 0.045f, 0.065f, 0.042f, 0.014f, 0.004f, chalk);
                            x += 0.085f;
                        }
                    }
                    for (int k = 0; k < 2; k++)                 // la roue de déchiffrage, deux disques gradués
                    {
                        float r = 0.27f - k * 0.1f;
                        Shapes.Ring(0.92f, 1.3f, 0.07f + k * 0.012f, r, 0.012f, chalk, 0, 30);
                        for (int i = 0; i < 26; i++)
                        {
                            double a = i * Math.PI / 13 + k * 0.4;
                            Shapes.Rod(0.92f + Cos(a) * r, 1.3f + Sin(a) * r, 0.072f, 0.92f + Cos(a) * (r - 0.045f), 1.3f + Sin(a) * (r - 0.045f), 0.072f, 0.006f, chalk);
                        }
                    }
                    Shapes.Ball(0.92f, 1.3f, 0.09f, 0.025f, Glow(0xffd45e), 10);
                    Gfx.Material(1);
                    Gfx.Box(0, 0.78f, 0.11f, 2.7f, 0.05f, 0.17f, C(Wood));
                    Gfx.Material(0);
                    for (int i = 0; i < 4; i++) Rod(-1.1f + i * 0.14f, 0.82f, 0.14f, -1.02f + i * 0.14f, 0.82f, 0.13f, 0.012f, i == 2 ? 0xffe27a : 0xf4f4f0);
                    Shapes.Soft(0.6f, 0.835f, 0.13f, 0.2f, 0.06f, 0.09f, 0.015f, C(0x8a5a5a)); // l'éponge
                    return true;

                case "marelle":
                    for (int i = 0; i < 9; i++)
                    {
                        float x = (i % 3 - 1) * 0.64f, z = (i / 3 - 1) * 0.64f;
                        Gfx.Material(2);
                        Gfx.Box(x, 0.012f, z, 0.6f, 0.018f, 0.6f, C((i & 1) == 0 ? 0xb8b0a4 : 0x8a8478));
                        Gfx.Material(0);
                        foreach (int k in new[] { -1, 1 })
                        {
                            Gfx.Box(x, 0.023f, z + k * 0.25f, 0.5f, 0.003f, 0.016f, Glow(0xf4f4f0));
                            Gfx.Box(x + k * 0.25f, 0.023f, z, 0.016f, 0.003f, 0.5f, Glow(0xf4f4f0));
                        }
                        // trois dalles portent déjà leur nombre, en points de craie
                        int dots = i == 4 ? 5 : (i == 0 ? 2 : (i == 8 ? 8 : 0));
                        for (int d = 0; d < dots; d++) Shapes.Ball(x + (d % 3 - 1) * 0.1f, 0.026f, z + (d / 3 - 1) * 0.1f, 0.03f, 0.006f, 0.03f, Glow(0xffe27a), 8);
                    }
                    Shapes.Soft(1.2f, 0.04f, 0.3f, 0.14f, 0.07f, 0.11f, 0.03f, C(0x6a6a72)); // le palet
                    return true;

                case "armoire":
                    Gfx.Material(1);
                    Shapes.Soft(0, 1.15f, -0.04f, 1.2f, 2.3f, 0.56f, 0.04f, C(Wood));
                    Shapes.Soft(0, 2.34f, -0.02f, 1.32f, 0.1f, 0.68f, 0.03f, C(Dark));
                    Shapes.Soft(-0.29f, 1.15f, 0.26f, 0.55f, 2.05f, 0.05f, 0.015f, C(Wood).Mul(1.15f));
                    foreach (float y in new[] { 0.65f, 1.65f }) Gfx.Box(-0.29f, y, 0.29f, 0.4f, 0.72f, 0.012f, C(Wood).Mul(0.92f));
                    // la porte droite bâille : on devine les dessins rangés en double
                    Gfx.Material(0);
                    Gfx.Box(0.29f, 1.15f, 0.22f, 0.53f, 2.0f, 0.02f, C(0x1a1014));
                    foreach (float y in new[] { 0.62f, 1.18f, 1.74f })
                    {
                        Gfx.Box(0.29f, y - 0.24f, 0.25f, 0.52f, 0.025f, 0.08f, C(Dark));
                        for (int i = 0; i < 2; i++)
                        {
                            float x = 0.17f + i * 0.24f;
                            Gfx.Box(x, y - 0.03f, 0.26f, 0.2f, 0.36f, 0.008f, Glow(0xe4dcc6));
                            Gfx.Box(x, y - 0.07f, 0.268f, 0.03f, 0.2f, 0.003f, C(0x4a4668));
                            Gfx.Box(x, y + 0.055f, 0.268f, 0.05f, 0.04f, 0.003f, Glow(0xe0a830));
                        }
                    }
                    Gfx.Material(1);
                    GL.glPushMatrix(); GL.glTranslatef(0.57f, 1.15f, 0.28f); GL.glRotatef(68, 0, 1, 0);
                    Shapes.Soft(-0.275f, 0, 0, 0.55f, 2.05f, 0.04f, 0.012f, C(Wood).Mul(1.1f));
                    GL.glPopMatrix();
                    Gfx.Material(0);
                    Padlock(-0.06f, 1.12f, 0.31f, 2);
                    return true;

                case "pupitre":
                    Table(1.3f, 0.75f, 0.8f, 0x9a6a44);
                    Gfx.Material(1);
                    // le couvercle du pupitre, relevé derrière
                    GL.glPushMatrix(); GL.glTranslatef(0, 0.84f, -0.34f); GL.glRotatef(-28, 1, 0, 0);
                    Shapes.Soft(0, 0.2f, 0, 1.2f, 0.42f, 0.035f, 0.01f, C(0x8a5a38));
                    GL.glPopMatrix();
                    Gfx.Material(0);
                    for (int i = 0; i < 9; i++)                  // le dessin déchiré en neuf
                    {
                        int col = i % 3, line = i / 3;
                        float x = -0.17f + col * 0.15f + (i % 2) * 0.012f, z = -0.1f + line * 0.14f - (i % 3 == 1 ? 0.01f : 0);
                        if (i == 8) { x += 0.14f; z += 0.02f; }
                        GL.glPushMatrix(); GL.glTranslatef(x, 0.804f, z); GL.glRotatef((i * 37) % 13 - 6, 0, 1, 0);
                        Gfx.Box(0, 0, 0, 0.135f, 0.005f, 0.125f, Glow(line == 2 ? 0x3a5a8a : 0x2a3466));
                        if (col == 1) Gfx.Box(0, 0.004f, 0, 0.035f, 0.002f, 0.11f, Glow(0xe4dcc6));
                        if (i == 1) Gfx.Box(0, 0.007f, -0.02f, 0.05f, 0.002f, 0.045f, Glow(0xffd45e));
                        GL.glPopMatrix();
                    }
                    Rod(0.42f, 0.812f, 0.2f, 0.5f, 0.815f, -0.02f, 0.008f, Steel);       // le compas
                    Rod(0.42f, 0.812f, 0.2f, 0.36f, 0.815f, -0.04f, 0.008f, Steel);
                    Shapes.Ball(0.42f, 0.814f, 0.2f, 0.016f, C(Brass), 8);
                    Gfx.Cyl(-0.5f, 0.8f, -0.2f, 0.05f, 0.05f, 0.08f, C(0x22242f), 12);   // l'encrier
                    Rod(-0.5f, 0.86f, -0.2f, -0.42f, 1.06f, -0.16f, 0.006f, 0xf4f4f0);
                    return true;

                case "vitrine":
                    Gfx.Material(1);
                    Shapes.Soft(0, 0.45f, 0, 1.45f, 0.9f, 0.55f, 0.03f, C(Dark));
                    foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 0.36f, 0.45f, 0.285f, 0.64f, 0.66f, 0.012f, C(Wood));
                    Gfx.Box(0, 1.45f, -0.24f, 1.45f, 1.1f, 0.04f, C(Wood));
                    foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 0.71f, 1.45f, 0, 0.04f, 1.1f, 0.52f, C(Wood));
                    Gfx.Box(0, 2.02f, 0, 1.5f, 0.07f, 0.58f, C(Dark));
                    Gfx.Material(0);
                    Gfx.Box(0, 1.45f, -0.02f, 1.38f, 0.025f, 0.46f, C(0x9fc8d8));
                    Trophy(-0.45f, 0.9f, 0, 1.15f); Trophy(0.02f, 0.9f, -0.04f, 0.85f); Trophy(0.46f, 0.9f, 0, 1f);
                    Trophy(-0.3f, 1.47f, -0.03f, 0.8f);
                    Gfx.Box(0.3f, 1.68f, -0.2f, 0.4f, 0.3f, 0.012f, Glow(Paper));
                    Shapes.Ball(0.3f, 1.68f, -0.18f, 0.055f, 0.055f, 0.012f, Glow(0x3a6ab8), 14);
                    Rod(0.28f, 1.65f, -0.18f, 0.24f, 1.53f, -0.18f, 0.012f, 0x3a6ab8); Rod(0.32f, 1.65f, -0.18f, 0.36f, 1.53f, -0.18f, 0.012f, 0x3a6ab8);
                    Padlock(0, 0.72f, 0.3f, 4);
                    return true;

                // ------------------------------------------------------------ la chambre sous les toits
                case "compteur":
                    Gfx.Material(1); Gfx.Box(0, 1.2f, -0.06f, 1.1f, 1.7f, 0.08f, C(Dark));
                    Gfx.Material(7); Shapes.Soft(0, 1.05f, 0.03f, 0.8f, 0.9f, 0.14f, 0.02f, C(0x5a6472));
                    Gfx.Material(0);
                    for (int r = 0; r < 4; r++)                  // seize interrupteurs, certains allumés
                        for (int c = 0; c < 4; c++)
                        {
                            float x = -0.24f + c * 0.16f, y = 1.34f - r * 0.19f;
                            bool on = (r * 3 + c * 5) % 7 < 3;
                            Gfx.Box(x, y, 0.11f, 0.09f, 0.13f, 0.02f, C(0x22242f));
                            Rod(x, y, 0.12f, x, y + (on ? 0.045f : -0.045f), 0.17f, 0.014f, 0xe8e6da);
                            Shapes.Ball(x, y + 0.085f, 0.11f, 0.018f, Glow(on ? 0x5af0a0 : 0x552a2a), 8);
                        }
                    Shapes.Soft(0, 1.75f, 0.03f, 0.46f, 0.34f, 0.14f, 0.05f, C(0x2a2c36));   // le compteur à aiguille
                    Gfx.Box(0, 1.75f, 0.11f, 0.34f, 0.22f, 0.012f, Glow(Paper));
                    for (int i = 0; i < 7; i++) { double a = 0.5 + i * 0.36; Rod(Cos(a) * 0.12f, 1.66f + Sin(a) * 0.12f, 0.12f, Cos(a) * 0.14f, 1.66f + Sin(a) * 0.14f, 0.12f, 0.004f, 0x22242f); }
                    Rod(0, 1.66f, 0.125f, -0.07f, 1.79f, 0.125f, 0.006f, 0xc8363a);
                    foreach (float x in new[] { -0.3f, 0.3f }) Rod(x, 0, 0.02f, x, 0.6f, 0.02f, 0.025f, Iron);
                    Rod(-0.3f, 2.05f, 0, -0.3f, 3.3f, 0, 0.02f, Iron);
                    return true;

                case "planche":
                    Gfx.Material(1);
                    foreach (int k in new[] { -1, 1 }) { Rod(k * 0.55f, 0, 0.25f, k * 0.45f, 0.95f, 0.05f, 0.03f, Wood); Rod(k * 0.55f, 0, -0.3f, k * 0.45f, 0.95f, -0.1f, 0.03f, Wood); }
                    Rod(-0.52f, 0.35f, 0.18f, 0.52f, 0.35f, 0.18f, 0.02f, Wood);
                    GL.glPushMatrix(); GL.glTranslatef(0, 1.15f, -0.02f); GL.glRotatef(-30, 1, 0, 0);
                    Shapes.Soft(0, 0, 0, 1.3f, 0.82f, 0.05f, 0.012f, C(0xb8905c));
                    Gfx.Box(0, -0.43f, 0.07f, 1.25f, 0.04f, 0.1f, C(Wood));
                    Gfx.Material(0);
                    for (int i = 0; i < 9; i++)                  // l'affiche du train, en morceaux
                    {
                        float x = -0.25f + (i % 3) * 0.245f + (i % 2) * 0.014f, y = 0.22f - (i / 3) * 0.22f;
                        GL.glPushMatrix(); GL.glTranslatef(x, y, 0.034f); GL.glRotatef((i * 29) % 11 - 5, 0, 0, 1);
                        Gfx.Box(0, 0, 0, 0.225f, 0.2f, 0.005f, Glow(i < 3 ? 0xd8603a : (i < 6 ? 0xe8b050 : 0x2a3a6a)));
                        if (i >= 3 && i < 6) { Gfx.Box(0, -0.02f, 0.004f, 0.2f, 0.09f, 0.002f, Glow(0x22242f)); Shapes.Ball((i - 4) * 0.02f, -0.075f, 0.006f, 0.028f, 0.028f, 0.003f, Glow(Paper), 10); }
                        if (i < 3) Gfx.Box(0, 0.02f, 0.004f, 0.16f, 0.028f, 0.002f, Glow(Paper));
                        GL.glPopMatrix();
                    }
                    Rod(0.45f, -0.38f, 0.1f, 0.6f, -0.37f, 0.1f, 0.012f, 0xee6c5b);
                    GL.glPopMatrix();
                    Gfx.Cyl(0.78f, 0, 0.1f, 0.08f, 0.09f, 0.3f, C(0x6a7a8a), 14);
                    for (int i = 0; i < 5; i++) Rod(0.78f, 0.25f, 0.1f, 0.7f + i * 0.04f, 0.56f + (i % 2) * 0.04f, 0.06f + (i % 3) * 0.04f, 0.009f, i % 2 == 0 ? Wood : 0xf2c14e);
                    return true;

                case "malle":
                    Gfx.Material(1);
                    Shapes.Soft(0, 0.3f, 0, 1.25f, 0.6f, 0.72f, 0.06f, C(0x6a4430));
                    Shapes.Soft(0, 0.66f, 0, 1.29f, 0.2f, 0.76f, 0.09f, C(0x7a5038));
                    Gfx.Material(7);
                    foreach (float x in new[] { -0.42f, 0.42f }) Gfx.Box(x, 0.4f, 0, 0.09f, 0.76f, 0.79f, C(Iron));
                    foreach (int a in new[] { -1, 1 }) foreach (float y in new[] { 0.08f, 0.7f }) Shapes.Ball(a * 0.62f, y, 0.36f, 0.05f, C(Brass), 10);
                    foreach (int k in new[] { -1, 1 }) Shapes.Ring(k * 0.66f, 0.42f, 0, 0.09f, 0.016f, C(Iron), 2, 14);
                    Gfx.Material(0);
                    Padlock(0, 0.52f, 0.4f, 4);
                    Gfx.Box(-0.2f, 0.77f, 0.05f, 0.24f, 0.006f, 0.16f, Glow(0xd8a860), 14);   // étiquettes de voyage
                    Gfx.Box(0.18f, 0.775f, -0.1f, 0.18f, 0.006f, 0.12f, Glow(0x6a9ab8), -22);
                    return true;

                case "tuyaux":
                    Gfx.Material(7);
                    for (int i = 0; i < 9; i++)                  // le radiateur en fonte
                    {
                        float x = -0.48f + i * 0.12f;
                        Shapes.Soft(x, 0.48f, 0.02f, 0.095f, 0.68f, 0.2f, 0.045f, C(0xc8c4bc));
                        Rod(x, 0, 0.02f, x, 0.16f, 0.02f, 0.02f, Iron);
                    }
                    Rod(-0.5f, 0.24f, 0.02f, 0.5f, 0.24f, 0.02f, 0.035f, 0xc8c4bc);
                    Rod(-0.5f, 0.74f, 0.02f, 0.5f, 0.74f, 0.02f, 0.035f, 0xc8c4bc);
                    Gfx.Material(1); Gfx.Box(0, 1.35f, -0.12f, 1.3f, 0.85f, 0.04f, C(Dark));
                    Pipework(0xc88a4a, 1.05f);
                    Rod(-0.55f, 1.05f, 0.24f, -0.55f, 0.24f, 0.1f, 0.03f, 0xc88a4a);
                    Rod(0.66f, 0.03f, 0.3f, 0.9f, 0.03f, 0.18f, 0.025f, Steel);   // la clé anglaise
                    Gfx.Material(7); Shapes.Ring(0.92f, 0.03f, 0.17f, 0.05f, 0.016f, C(Steel), 1, 12); Gfx.Material(0);
                    return true;

                case "lit":
                    Gfx.Material(7);
                    foreach (int a in new[] { -1, 1 })
                    {
                        Rod(a * 0.62f, 0, -1.08f, a * 0.62f, 1.05f, -1.08f, 0.035f, Iron);
                        Rod(a * 0.62f, 0, 1.08f, a * 0.62f, 0.66f, 1.08f, 0.035f, Iron);
                        Shapes.Ball(a * 0.62f, 1.08f, -1.08f, 0.055f, C(Brass), 10);
                    }
                    for (int i = -3; i <= 3; i++) Rod(i * 0.17f, 0.4f, -1.08f, i * 0.17f, 0.98f, -1.08f, 0.014f, Iron);
                    Rod(-0.62f, 0.98f, -1.08f, 0.62f, 0.98f, -1.08f, 0.025f, Iron);
                    Gfx.Material(8);
                    Shapes.Soft(0, 0.34f, 0, 1.2f, 0.2f, 2.12f, 0.08f, C(0xe2dcd0));
                    Shapes.Soft(0.02f, 0.46f, 0.36f, 1.26f, 0.09f, 1.38f, 0.04f, C(0x8a3a4a));
                    Shapes.Soft(0, 0.5f, -0.3f, 1.25f, 0.07f, 0.14f, 0.03f, C(0xe8e0d0));
                    Shapes.Soft(0, 0.54f, -0.76f, 0.8f, 0.17f, 0.42f, 0.08f, C(0xf0eee8));
                    Gfx.Material(0);
                    for (int i = 0; i < 6; i++)                  // les enveloppes qui dépassent du matelas
                    {
                        float z = -0.7f + i * 0.26f;
                        Gfx.Box(0.64f + (i % 2) * 0.03f, 0.245f + (i % 3) * 0.006f, z, 0.2f, 0.008f, 0.14f, Glow(i % 3 == 0 ? 0xd8a860 : Paper), (i * 23) % 30 - 15);
                    }
                    Gfx.Box(0.95f, 0.01f, 0.5f, 0.3f, 0.008f, 0.2f, Glow(Paper), 28);
                    return true;

                // ------------------------------------------------------------ la galerie
                case "palette":
                    Gfx.Material(1);
                    foreach (int k in new[] { -1, 1 }) Rod(k * 0.44f, 0, 0.18f, k * 0.12f, 1.98f, 0, 0.032f, Wood);
                    Rod(0, 0, -0.48f, 0, 1.92f, -0.02f, 0.032f, Wood);
                    Gfx.Box(0, 0.86f, 0.12f, 0.95f, 0.05f, 0.14f, C(Wood));
                    Gfx.Material(0);
                    Gfx.Box(0, 1.34f, 0.09f, 0.9f, 0.88f, 0.035f, C(0xf0ead8));
                    Gfx.Box(0, 1.14f, 0.115f, 0.82f, 0.38f, 0.006f, Glow(0x2a3a6a));
                    Gfx.Box(-0.16f, 1.38f, 0.115f, 0.3f, 0.2f, 0.006f, Glow(0x6a3a3a));
                    Gfx.Box(-0.16f, 1.37f, 0.122f, 0.08f, 0.09f, 0.004f, Glow(0xfffdf6));     // la fenêtre, encore blanche
                    // le guéridon : palette, couleurs, pinceaux
                    Gfx.Cyl(0.85f, 0, 0.2f, 0.16f, 0.03f, 0.74f, C(Dark), 12);
                    Gfx.Material(1); Shapes.Ball(0.85f, 0.76f, 0.2f, 0.33f, 0.022f, 0.25f, C(0xc8a070), 22); Gfx.Material(0);
                    int[] paint = { 0xd8a030, 0xb8202c, 0x2438b8, 0xf4f4ee, 0xe8b838 };
                    for (int i = 0; i < 5; i++) Shapes.Ball(0.66f + i * 0.095f, 0.785f, 0.1f + (i % 2) * 0.03f, i == 0 ? 0.05f : 0.035f, 0.014f, i == 0 ? 0.045f : 0.032f, Glow(paint[i]), 10);
                    for (int i = 0; i < 3; i++)                   // tubes d'ocre, de carmin, d'outremer
                    {
                        float x = 0.72f + i * 0.13f;
                        Rod(x, 0.8f, 0.24f, x + 0.03f, 0.8f, 0.4f, 0.024f, Steel);
                        Rod(x + 0.008f, 0.8f, 0.28f, x + 0.022f, 0.8f, 0.36f, 0.027f, paint[i]);
                    }
                    for (int i = 0; i < 3; i++) { Rod(0.62f, 0.8f, 0.22f + i * 0.04f, 0.92f, 0.805f, 0.17f + i * 0.04f, 0.006f, Wood); Shapes.Ball(0.93f, 0.805f, 0.168f + i * 0.04f, 0.016f, 0.008f, 0.01f, Glow(paint[i]), 8); }
                    return true;

                case "cadres":
                    int[] sizes = { 46, 38, 31, 24, 17 };
                    for (int e = -1; e <= 1; e++)                // trois chevalets, les cinq cadres sur celui de gauche
                    {
                        float x = e * 0.82f;
                        Gfx.Material(1);
                        foreach (int k in new[] { -1, 1 }) Rod(x + k * 0.3f, 0, 0.2f, x + k * 0.06f, 1.55f, -0.04f, 0.026f, Wood);
                        Rod(x, 0, -0.42f, x, 1.5f, -0.04f, 0.026f, Wood);
                        Gfx.Box(x, 0.62f, 0.15f, 0.56f, 0.045f, 0.2f, C(Wood));
                        Gfx.Material(0);
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        float w = sizes[i] * 0.0115f, h = sizes[i] * 0.0095f, z = 0.09f + i * 0.033f, y = 0.645f + h / 2;
                        Gfx.Material(1); Shapes.Soft(-0.82f, y, z, w, h, 0.028f, 0.008f, C(i % 2 == 0 ? 0xb8863a : 0x8a5a2a)); Gfx.Material(0);
                        Gfx.Box(-0.82f, y, z + 0.017f, w * 0.78f, h * 0.76f, 0.004f, Glow(new[] { 0x2a3a6a, 0x6a3a5a, 0x1e4a4a, 0x8a5a2a, 0x3a3a3a }[i]));
                    }
                    return true;

                case "fusibles":
                    Gfx.Material(7);
                    Shapes.Soft(0, 1.3f, 0, 0.8f, 0.9f, 0.18f, 0.02f, C(0x6a7480));
                    Gfx.Material(0);
                    Gfx.Box(0, 1.3f, 0.1f, 0.66f, 0.74f, 0.01f, C(0x22242f));
                    for (int r = 0; r < 3; r++)
                        for (int c = 0; c < 4; c++)
                        {
                            float x = -0.22f + c * 0.147f, y = 1.52f - r * 0.22f;
                            Gfx.Cyl(x, y - 0.05f, 0.14f, 0.032f, 0.032f, 0.1f, C(0xe8e6da), 10);
                            Shapes.Ball(x, y + 0.06f, 0.14f, 0.022f, C(Brass), 8);
                            if (c < 3) Rod(x + 0.035f, y, 0.12f, x + 0.11f, y, 0.12f, 0.01f, (r + c) % 2 == 0 ? 0xc88a4a : 0x55505e);
                        }
                    foreach (int k in new[] { -1, 1 })           // deux projecteurs éteints sur leurs pieds
                    {
                        float x = k * 0.78f;
                        Rod(x, 0, 0.15f, x, 1.6f, 0.15f, 0.022f, Iron);
                        foreach (int a in new[] { -1, 0, 1 }) Rod(x + a * 0.2f, 0, a == 0 ? 0.4f : 0.02f, x, 0.22f, 0.15f, 0.018f, Iron);
                        Shapes.Rod(x, 1.66f, 0.05f, x - k * 0.1f, 1.72f, 0.34f, 0.09f, 0.16f, C(0x2a2c36), 18);
                        Shapes.Ball(x - k * 0.102f, 1.722f, 0.345f, 0.13f, 0.13f, 0.02f, C(0x6a6458), 16);
                        Rod(x, 1.2f, 0.15f, k * 0.4f, 1.0f, 0.08f, 0.008f, 0x14101c);
                    }
                    return true;

                case "cartels":
                    int[] frames = { 0xa8323c, 0x2a50a8, 0xd8a830, 0x17141c };
                    Gfx.Material(1);
                    Gfx.Box(0, 1.45f, -0.2f, 2.3f, 0.95f, 0.05f, C(0x8a8290));
                    foreach (int k in new[] { -1, 1 }) Rod(k * 1.05f, 0, -0.2f, k * 1.05f, 1.0f, -0.2f, 0.03f, Dark);
                    Gfx.Material(0);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -0.84f + i * 0.56f;
                        Painting(x, 1.55f, -0.14f, frames[i], (i + 2) % 4);
                        Gfx.Box(x + (i % 2) * 0.04f, 1.11f, -0.16f, 0.24f, 0.07f, 0.012f, C(0x55505e));   // le cadre du cartel, vide
                    }
                    Table(1.2f, 0.42f, 0.74f, 0x5a3a28);
                    for (int i = 0; i < 4; i++) { float x = -0.4f + i * 0.27f; Gfx.Box(x, 0.748f, (i % 2) * 0.08f - 0.04f, 0.22f, 0.012f, 0.09f, Glow(Paper), (i * 31) % 26 - 13); Gfx.Box(x, 0.757f, (i % 2) * 0.08f - 0.04f, 0.14f, 0.003f, 0.012f, C(0x2a2030), (i * 31) % 26 - 13); }
                    return true;

                case "livre":
                    Gfx.Material(1);
                    Gfx.Cyl(0, 0, 0, 0.3f, 0.26f, 0.05f, C(Dark), 16);
                    Gfx.Cyl(0, 0.05f, 0, 0.07f, 0.06f, 0.92f, C(Wood), 12);
                    GL.glPushMatrix(); GL.glTranslatef(0, 1.04f, 0); GL.glRotatef(24, 1, 0, 0);
                    Shapes.Soft(0, -0.02f, 0, 0.82f, 0.05f, 0.56f, 0.012f, C(Wood));
                    Gfx.Box(0, 0.03f, 0.27f, 0.8f, 0.04f, 0.035f, C(Dark));
                    Gfx.Material(0);
                    Gfx.Box(0, 0.022f, 0, 0.72f, 0.025f, 0.48f, C(0x6a2632));   // le livre d'or, ouvert
                    foreach (int k in new[] { -1, 1 })
                    {
                        Gfx.Box(k * 0.17f, 0.043f, 0, 0.33f, 0.018f, 0.44f, Glow(Paper));
                        for (int i = 0; i < 6; i++) if (k > 0 || i < 2) Gfx.Box(k * 0.17f, 0.055f, -0.15f + i * 0.055f, 0.24f, 0.002f, 0.007f, C(0x55587a));
                    }
                    Gfx.Box(-0.17f, 0.058f, 0.07f, 0.24f, 0.004f, 0.15f, Glow(0xe8d8b0), 8);    // la lettre collée
                    Gfx.Box(-0.1f, 0.063f, 0.02f, 0.045f, 0.002f, 0.045f, Glow(0xb8434f), 8);
                    Rod(0.33f, 0.07f, 0.14f, 0.42f, 0.2f, -0.1f, 0.006f, 0xf4f4f0);
                    GL.glPopMatrix();
                    return true;

                // ------------------------------------------------------------ le café
                case "comptoir":
                    Gfx.Material(1);
                    Shapes.Soft(0, 0.55f, 0, 2.8f, 1.1f, 0.7f, 0.04f, C(Dark));
                    for (int i = 0; i < 5; i++) Gfx.Box(-1.1f + i * 0.55f, 0.55f, 0.36f, 0.42f, 0.74f, 0.015f, C(Wood));
                    Shapes.Soft(0, 1.14f, 0, 2.95f, 0.09f, 0.88f, 0.028f, C(0x9a6a48));
                    Gfx.Material(7);
                    Rod(-1.4f, 0.2f, 0.45f, 1.4f, 0.2f, 0.45f, 0.032f, Brass);
                    float[] jx = { -0.72f, -0.24f }, jh = { 0.46f, 0.3f }, jr = { 0.14f, 0.115f };
                    for (int i = 0; i < 2; i++)                   // le broc de cinq et le broc de trois
                    {
                        float x = jx[i];
                        Gfx.Cyl(x, 1.185f, 0.05f, jr[i], jr[i] * 0.78f, jh[i], C(Steel), 20);
                        Shapes.Ring(x, 1.185f + jh[i], 0.05f, jr[i] * 0.8f, 0.014f, C(0xc4ccd8), 1, 20);
                        Shapes.Ring(x + jr[i] + 0.04f, 1.19f + jh[i] * 0.55f, 0.05f, jh[i] * 0.24f, 0.018f, C(Steel), 0, 14);
                        Rod(x - jr[i] * 0.7f, 1.185f + jh[i] * 0.92f, 0.05f, x - jr[i] - 0.05f, 1.185f + jh[i], 0.05f, 0.025f, Steel);
                        int marks = i == 0 ? 5 : 3;               // autant de traits gravés que de mesures
                        for (int m = 0; m < marks; m++) Gfx.Box(x, 1.215f + m * jh[i] / (marks + 1), 0.05f + jr[i] * 0.93f, 0.07f, 0.008f, 0.008f, Glow(Paper));
                    }
                    Gfx.Material(0);
                    // carafe d'eau, évier et percolateur
                    Gfx.Cyl(0.22f, 1.185f, 0, 0.09f, 0.07f, 0.26f, C(0x9ac8e0), 16); Gfx.Cyl(0.22f, 1.445f, 0, 0.03f, 0.04f, 0.09f, C(0x9ac8e0), 10);
                    Gfx.Box(-0.48f, 1.19f, 0.22f, 0.75f, 0.012f, 0.3f, C(0x55606e));
                    Gfx.Material(7);
                    Shapes.Soft(0.95f, 1.42f, -0.1f, 0.55f, 0.46f, 0.4f, 0.08f, C(0xb8434f));
                    Gfx.Cyl(0.95f, 1.66f, -0.1f, 0.12f, 0.05f, 0.14f, C(Brass), 14);
                    foreach (int k in new[] { -1, 1 }) { Rod(0.95f + k * 0.14f, 1.36f, 0.1f, 0.95f + k * 0.14f, 1.3f, 0.2f, 0.022f, Steel); Gfx.Cyl(0.95f + k * 0.14f, 1.185f, 0.2f, 0.045f, 0.055f, 0.07f, C(0xf0f2f6), 12); }
                    Gfx.Material(0);
                    return true;

                case "balance":
                    Table(1.3f, 0.8f, 0.8f, 0x8a5a3c);
                    Gfx.Material(7);
                    Shapes.Soft(0, 0.83f, -0.12f, 0.44f, 0.06f, 0.2f, 0.02f, C(Iron));
                    Gfx.Cyl(0, 0.86f, -0.12f, 0.035f, 0.022f, 0.46f, C(Brass), 12);
                    Shapes.Ball(0, 1.34f, -0.12f, 0.035f, C(Brass), 10);
                    Rod(-0.46f, 1.3f, -0.12f, 0.46f, 1.3f, -0.12f, 0.016f, Brass);        // le fléau
                    Rod(0, 1.3f, -0.1f, 0, 1.47f, -0.1f, 0.006f, 0xc8363a);               // l'aiguille
                    Shapes.Ring(0, 1.3f, -0.12f, 0.17f, 0.007f, C(Brass), 0, 24);
                    foreach (int k in new[] { -1, 1 })
                    {
                        float x = k * 0.45f;
                        for (int c = 0; c < 3; c++) Rod(x, 1.3f, -0.12f, x + Cos(c * 2.09) * 0.15f, 1.04f, -0.12f + Sin(c * 2.09) * 0.15f, 0.0035f, 0xc4a860);
                        Gfx.Cyl(x, 1.02f, -0.12f, 0.17f, 0.18f, 0.022f, C(0xe8c050), 24); // le plateau
                    }
                    Gfx.Material(0);
                    for (int i = 0; i < 9; i++)                   // les neuf boules de sucre
                        Shapes.Ball(-0.42f + (i % 3) * 0.1f + (i / 3) * 0.025f, 0.845f, 0.08f + (i / 3) * 0.095f, 0.043f, Glow(0xf6f4f0), 14);
                    Gfx.Material(7);
                    for (int i = 0; i < 4; i++)                   // les poids de laiton
                    {
                        float x = 0.2f + i * 0.11f, r = 0.052f - i * 0.009f;
                        Gfx.Cyl(x, 0.8f, 0.2f, r, r, r * 1.7f, C(Brass), 14);
                        Shapes.Ball(x, 0.8f + r * 2f, 0.2f, r * 0.4f, C(Brass), 8);
                    }
                    Gfx.Material(0);
                    return true;

                case "jeu":
                    Gfx.Material(1); Gfx.Cyl(0, 0.74f, 0, 0.66f, 0.66f, 0.07f, C(Wood), 30);
                    Gfx.Material(8); Gfx.Cyl(0, 0.81f, 0, 0.57f, 0.57f, 0.012f, C(0x2f6a50), 30);
                    Gfx.Material(1); Gfx.Cyl(0, 0, 0, 0.32f, 0.06f, 0.74f, C(Dark), 14);
                    Shapes.Soft(-0.03f, 0.845f, -0.02f, 0.5f, 0.04f, 0.56f, 0.012f, C(0x7a4a30));
                    Gfx.Material(0);
                    int[] pegs = { 0xee6c5b, 0xf2b544, 0x4a8aff, 0x3ac87a, 0x9a5ae0, 0xf0f2f6 };
                    for (int row = 0; row < 6; row++)             // le plateau : quatre trous par ligne, deux lignes jouées
                    {
                        float z = -0.22f + row * 0.085f;
                        for (int c = 0; c < 4; c++)
                        {
                            float x = -0.2f + c * 0.09f;
                            if (row > 3) Shapes.Ball(x, 0.885f, z, 0.027f, Glow(pegs[(row * 3 + c * 5) % 6]), 10);
                            else Shapes.Ball(x, 0.866f, z, 0.016f, 0.004f, 0.016f, C(0x2a1a14), 8);
                        }
                        for (int d = 0; d < 4; d++) Shapes.Ball(0.15f + (d % 2) * 0.025f, 0.868f, z - 0.012f + (d / 2) * 0.024f, 0.008f, Glow(row > 3 && d < row - 3 ? 0xf4f4f0 : 0x3a2a20), 6);
                    }
                    Shapes.Soft(-0.03f, 0.9f, -0.29f, 0.46f, 0.1f, 0.05f, 0.015f, C(0x5a3420));   // le cache des quatre couleurs
                    for (int i = 0; i < 14; i++) Shapes.Ball(0.34f + (i % 4) * 0.045f, 0.838f, -0.06f + (i / 4) * 0.05f, 0.022f, Glow(pegs[i % 6]), 8);
                    for (int i = 0; i < 4; i++) Gfx.Box(-0.42f, 0.826f + i * 0.004f, 0.12f, 0.1f, 0.003f, 0.15f, Glow(Paper), i * 9 - 12);  // les cartes de Lulu
                    return true;

                case "jukebox":
                    Gfx.Material(1);
                    Shapes.Soft(0, 0.75f, 0, 1.15f, 1.5f, 0.65f, 0.14f, C(0x8a2846));
                    Gfx.Material(7);
                    Gfx.Cyl(0, 1.45f, 0, 0.56f, 0.24f, 0.36f, C(0x8a2846), 22);
                    foreach (int k in new[] { -1, 1 }) Rod(k * 0.53f, 0.1f, 0.34f, k * 0.53f, 1.45f, 0.34f, 0.04f, Brass);
                    for (int i = 0; i < 12; i++) { double a = i * Math.PI / 12; Rod(Cos(a) * 0.53f, 1.45f + Sin(a) * 0.42f, 0.34f, Cos(a + Math.PI / 12) * 0.53f, 1.45f + Sin(a + Math.PI / 12) * 0.42f, 0.34f, 0.04f, Brass); }
                    Gfx.Material(0);
                    Gfx.Box(0, 1.52f, 0.335f, 0.62f, 0.4f, 0.012f, Glow(0x2a1a3a));
                    Gfx.Material(7);
                    for (int r = 4; r >= 1; r--) Shapes.Ring(0, 1.52f, 0.35f, r * 0.042f, 0.014f, C(0x14101c), 0, 28);   // le disque
                    Gfx.Material(0);
                    Shapes.Ball(0, 1.52f, 0.36f, 0.035f, 0.035f, 0.01f, Glow(0xee6c5b), 12);
                    Rod(0.24f, 1.68f, 0.37f, 0.09f, 1.55f, 0.37f, 0.008f, Steel);
                    for (int r = 0; r < 4; r++)                   // les seize voyants
                        for (int c = 0; c < 4; c++)
                        {
                            float x = -0.18f + c * 0.12f, y = 1.13f - r * 0.1f;
                            Shapes.Ring(x, y, 0.335f, 0.033f, 0.008f, C(Steel), 0, 12);
                            Shapes.Ball(x, y, 0.338f, 0.027f, 0.027f, 0.012f, Glow((r * 5 + c * 3) % 7 < 3 ? 0xffd45e : 0x4a3a44), 10);
                        }
                    for (int i = 0; i < 9; i++) Gfx.Box(-0.32f + i * 0.08f, 0.45f, 0.33f, 0.035f, 0.46f, 0.02f, C(Brass));
                    return true;

                case "banquette":
                    Gfx.Material(8);
                    Shapes.Soft(0, 0.42f, -0.52f, 1.5f, 0.2f, 0.5f, 0.08f, C(0x8a2a34));      // l'assise et le dossier capitonné
                    Shapes.Soft(0, 0.92f, -0.76f, 1.55f, 0.82f, 0.2f, 0.09f, C(0x8a2a34));
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) Shapes.Ball(-0.54f + i * 0.36f, 0.82f + j * 0.28f, -0.66f, 0.022f, C(0x5a1a24), 8);
                    Gfx.Material(1); Gfx.Box(0, 0.16f, -0.52f, 1.45f, 0.32f, 0.44f, C(Dark));
                    Gfx.Material(0);
                    Gfx.Cyl(0, 0.72f, 0.12f, 0.45f, 0.45f, 0.05f, C(0xd8d0c4), 30);
                    Gfx.Cyl(0, 0, 0.12f, 0.22f, 0.04f, 0.72f, C(0x22242f), 10);
                    Gfx.Box(-0.1f, 0.782f, 0.16f, 0.14f, 0.018f, 0.28f, C(0x14121c), 18);      // mon téléphone
                    Gfx.Box(-0.1f, 0.793f, 0.16f, 0.115f, 0.003f, 0.245f, Glow(0x4a5ab8), 18);
                    Gfx.Box(-0.102f, 0.797f, 0.13f, 0.085f, 0.002f, 0.045f, Glow(0xf0f4ff), 18);
                    Shapes.Ring(0.18f, 0.773f, 0.02f, 0.062f, 0.005f, C(0x8a5a3a), 1, 22);    // la marque de la tasse
                    Gfx.Cyl(0.22f, 0.775f, 0.24f, 0.075f, 0.075f, 0.008f, C(0xf0f2f6), 18);
                    Gfx.Cyl(0.22f, 0.782f, 0.24f, 0.038f, 0.052f, 0.075f, C(0xf0f2f6), 14);
                    Shapes.Ring(0.285f, 0.82f, 0.24f, 0.022f, 0.006f, C(0xf0f2f6), 0, 10);
                    Gfx.Cyl(0.22f, 0.852f, 0.24f, 0.046f, 0.046f, 0.004f, C(0x3a2014), 14);
                    return true;

                // ------------------------------------------------------------ le phare
                case "lanterne":
                    Table(0.8f, 0.6f, 0.78f, 0x6a4430);
                    Gfx.Material(7);
                    Gfx.Cyl(-0.1f, 0.78f, 0, 0.2f, 0.19f, 0.09f, C(Iron), 18);
                    Gfx.Cyl(-0.1f, 0.87f, 0, 0.13f, 0.13f, 0.34f, Glow(0xffd070), 16);
                    for (int i = 0; i < 6; i++) { float x = -0.1f + Cos(i * 1.047) * 0.155f, z = Sin(i * 1.047) * 0.155f; Rod(x, 0.86f, z, x, 1.22f, z, 0.011f, Iron); }
                    Gfx.Cyl(-0.1f, 1.21f, 0, 0.21f, 0.05f, 0.16f, C(Iron), 18);
                    Shapes.Ring(-0.1f, 1.44f, 0, 0.085f, 0.014f, C(Iron), 0, 14);
                    Rod(0.06f, 1.04f, 0.04f, 0.16f, 1.04f, 0.1f, 0.018f, Brass);      // la manette de l'obturateur
                    Shapes.Ball(0.17f, 1.04f, 0.11f, 0.03f, C(0xc8363a), 8);
                    Gfx.Material(0);
                    Sheet(0.23f, 0.787f, 0.16f, 0.24f, 0.3f, -14, 0);                 // le carnet des points et des traits
                    for (int r = 0; r < 4; r++) { Shapes.Ball(0.15f, 0.794f, 0.06f + r * 0.065f, 0.012f, 0.003f, 0.012f, C(0x22242f), 6); Gfx.Box(0.22f, 0.794f, 0.06f + r * 0.065f, 0.06f, 0.003f, 0.014f, C(0x22242f)); if (r % 2 == 0) Shapes.Ball(0.29f, 0.794f, 0.06f + r * 0.065f, 0.012f, 0.003f, 0.012f, C(0x22242f), 6); }
                    return true;

                case "treuil":
                    Gfx.Material(1);
                    foreach (int k in new[] { -1, 1 })
                    {
                        Rod(k * 0.55f, 0, 0.3f, k * 0.55f, 1.05f, 0, 0.055f, Wood);
                        Rod(k * 0.55f, 0, -0.3f, k * 0.55f, 1.05f, 0, 0.055f, Wood);
                    }
                    Rod(-0.55f, 0.72f, 0, 0.55f, 0.72f, 0, 0.13f, Dark);             // le tambour
                    for (int i = 0; i < 12; i++) Shapes.Ring(-0.28f + i * 0.045f, 0.72f, 0, 0.14f, 0.024f, C(0xc8a870), 2, 16);
                    Rod(0.05f, 0.62f, 0.13f, 0.05f, 0.3f, 0.34f, 0.018f, 0xc8a870);  // la corde et le panier
                    Gfx.Cyl(0.05f, 0.02f, 0.34f, 0.16f, 0.21f, 0.28f, C(0xa87848), 14);
                    Shapes.Ring(0.05f, 0.3f, 0.34f, 0.21f, 0.022f, C(0x8a5a30), 1, 18);
                    Gfx.Material(0);
                    Gear(-0.42f, 0.72f, 0.2f, 0.2f, 12, Steel);
                    Gear(-0.2f, 0.98f, 0.18f, 0.11f, 8, Brass);
                    Gfx.Material(7);
                    Rod(0.55f, 0.72f, 0, 0.74f, 0.72f, 0, 0.03f, Iron);
                    Rod(0.74f, 0.72f, 0, 0.74f, 0.98f, 0.1f, 0.028f, Iron);
                    Rod(0.74f, 0.98f, 0.1f, 0.94f, 0.98f, 0.1f, 0.032f, Brass);      // la manivelle
                    Gfx.Material(0);
                    return true;

                case "boussole":
                    Gfx.Material(1);
                    Gfx.Cyl(0, 0, 0, 0.34f, 0.3f, 0.08f, C(Dark), 8);
                    Gfx.Cyl(0, 0.08f, 0, 0.19f, 0.15f, 0.68f, C(Wood), 8);
                    Gfx.Cyl(0, 0.76f, 0, 0.3f, 0.38f, 0.12f, C(Wood), 24);
                    Gfx.Material(7);
                    Shapes.Ring(0, 0.89f, 0, 0.36f, 0.028f, C(Brass), 1, 32);
                    Gfx.Cyl(0, 0.87f, 0, 0.34f, 0.34f, 0.014f, Glow(Paper), 32);
                    for (int i = 0; i < 16; i++)
                    {
                        double a = i * Math.PI / 8;
                        float inner = i % 4 == 0 ? 0.2f : 0.27f;
                        Rod(Cos(a) * inner, 0.89f, Sin(a) * inner, Cos(a) * 0.32f, 0.89f, Sin(a) * 0.32f, i % 4 == 0 ? 0.009f : 0.004f, 0x2a2030);
                    }
                    Shapes.Rod(0, 0.91f, 0, -0.1f, 0.91f, -0.23f, 0.035f, 0.002f, C(0xc8363a), 6);   // l'aiguille, nord-nord-ouest
                    Shapes.Rod(0, 0.91f, 0, 0.1f, 0.91f, 0.23f, 0.035f, 0.002f, C(Steel), 6);
                    Shapes.Ball(0, 0.92f, 0, 0.03f, C(Brass), 10);
                    int[] locks = { 0xee6c5b, 0x4a8aff, 0x3ac87a, 0xf2c14e };
                    for (int i = 0; i < 4; i++)                   // les quatre molettes de couleur
                    {
                        float x = -0.18f + i * 0.12f;
                        Gfx.Cyl(x, 0.79f, 0.36f, 0.045f, 0.045f, 0.05f, Glow(locks[i]), 14);
                        Shapes.Ring(x, 0.84f, 0.36f, 0.045f, 0.008f, C(Brass), 1, 14);
                    }
                    Gfx.Material(0);
                    return true;

                case "journal":
                    Table(1.4f, 0.75f, 0.8f, 0x6a4430);
                    GL.glPushMatrix(); GL.glTranslatef(-0.12f, 0.815f, 0.02f); GL.glRotatef(8, 0, 1, 0);
                    Gfx.Box(0, 0, 0, 0.7f, 0.022f, 0.48f, C(0x2a3a5a));
                    foreach (int k in new[] { -1, 1 }) Sheet(k * 0.17f, 0.022f, 0, 0.32f, 0.44f, 0, k < 0 ? 7 : 3);
                    Rod(0, 0.03f, -0.22f, 0, 0.03f, 0.22f, 0.007f, 0x8a2a34);
                    GL.glPopMatrix();
                    Sheet(0.4f, 0.806f, 0.18f, 0.16f, 0.2f, 34, 3);                  // les pages arrachées
                    Sheet(0.5f, 0.812f, 0.02f, 0.14f, 0.17f, -18, 2);
                    Gfx.Cyl(0.48f, 0.8f, -0.24f, 0.05f, 0.06f, 0.08f, C(0x14142a), 12);
                    Rod(0.48f, 0.87f, -0.24f, 0.62f, 1.1f, -0.2f, 0.006f, 0xf4f4f0);
                    Gfx.Material(7);
                    Gfx.Cyl(-0.55f, 0.8f, -0.22f, 0.07f, 0.08f, 0.04f, C(Brass), 12);
                    Gfx.Cyl(-0.55f, 0.84f, -0.22f, 0.045f, 0.045f, 0.13f, Glow(0xffc060), 10);
                    Gfx.Cyl(-0.55f, 0.97f, -0.22f, 0.07f, 0.02f, 0.06f, C(Brass), 12);
                    Gfx.Material(0);
                    return true;

                case "coffre":
                    Gfx.Material(1);
                    Shapes.Soft(0, 0.3f, 0, 1.25f, 0.58f, 0.7f, 0.05f, C(0x2f5a6a));
                    Shapes.Soft(0, 0.65f, 0, 1.3f, 0.18f, 0.74f, 0.085f, C(0x3a6a7a));
                    Gfx.Material(7);
                    foreach (float x in new[] { -0.56f, 0.56f }) Gfx.Box(x, 0.38f, 0, 0.08f, 0.74f, 0.77f, C(Iron));
                    Gfx.Material(8);
                    foreach (int k in new[] { -1, 1 }) Shapes.Ring(k * 0.66f, 0.38f, 0, 0.11f, 0.024f, C(0xc8a870), 2, 16);   // poignées de corde
                    Gfx.Material(0);
                    for (int i = 0; i < 5; i++) { double a = i * Math.PI * 2 / 5 + Math.PI / 2; Shapes.Rod(-0.3f, 0.32f, 0.37f, -0.3f + Cos(a) * 0.17f, 0.32f + Sin(a) * 0.17f, 0.37f, 0.038f, 0.003f, Glow(0xf2e0a0), 6); }  // l'étoile
                    Padlock(0.16f, 0.45f, 0.39f, 4);
                    return true;

                case "cloche":
                    Gfx.Material(2);
                    Shapes.Soft(0, 0.08f, 0, 1.6f, 0.16f, 0.5f, 0.03f, C(0x6a6880));
                    Shapes.Soft(0, 0.95f, -0.04f, 1.3f, 1.6f, 0.18f, 0.06f, C(0x8a889c));       // la stèle
                    Gfx.Cyl(0, 1.73f, -0.04f, 0.4f, 0.04f, 0.2f, C(0x8a889c), 4);
                    Gfx.Material(0);
                    Gfx.Box(0, 1.08f, 0.06f, 1.0f, 1.0f, 0.012f, C(0x3a3a4c));
                    for (int i = 0; i < 9; i++)                   // les noms, un seul rongé par le sel
                    {
                        float y = 1.48f - i * 0.1f;
                        if (i == 5) { for (int k = 0; k < 5; k++) Shapes.Ball(-0.28f + k * 0.11f, y, 0.07f, 0.035f, 0.016f, 0.006f, C(0x9a98ac), 6); continue; }
                        Gfx.Box(-0.14f - (i % 3) * 0.02f, y, 0.069f, 0.4f + (i % 4) * 0.05f, 0.028f, 0.004f, Glow(0xc8b880));
                        Gfx.Box(0.32f, y, 0.069f, 0.18f, 0.028f, 0.004f, Glow(0xc8b880));
                    }
                    Gfx.Material(7);
                    Rod(0.66f, 1.6f, 0, 0.92f, 1.6f, 0.04f, 0.022f, Iron);                      // la cloche de brume
                    Gfx.Cyl(0.92f, 1.34f, 0.04f, 0.15f, 0.06f, 0.24f, C(Brass), 18);
                    Rod(0.92f, 1.4f, 0.04f, 0.92f, 1.18f, 0.04f, 0.008f, Iron); Shapes.Ball(0.92f, 1.2f, 0.04f, 0.03f, C(Iron), 8);
                    Gfx.Material(0);
                    for (int i = 0; i < 9; i++)                   // un bouquet au pied
                    {
                        float x = -0.35f + (i % 5) * 0.05f, z = 0.2f + (i % 3) * 0.04f;
                        Rod(-0.25f, 0.17f, z, x, 0.3f + (i % 2) * 0.05f, z, 0.006f, 0x3a6a3a);
                        Shapes.Ball(x, 0.31f + (i % 2) * 0.05f, z, 0.026f, Glow(i % 3 == 0 ? 0xf4f4f0 : (i % 3 == 1 ? 0xe8b838 : 0x9a5ae0)), 8);
                    }
                    Gfx.Cyl(0.35f, 0.16f, 0.18f, 0.035f, 0.035f, 0.11f, C(0xc8d8e0), 10);
                    Shapes.Ball(0.35f, 0.3f, 0.18f, 0.018f, 0.035f, 0.018f, Glow(0xffc050), 8);
                    return true;
            }
            return false;
        }
    }
}
