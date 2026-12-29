// Le mobilier courant, commun à tous les lieux : assemblages, moulures, ferrures.
using System;

namespace Nameless
{
    static class Furnish
    {
        static Col C(int rgb) { return new Col(rgb); }
        static void Wood() { Gfx.Material(1); }
        static void Metal() { Gfx.Material(7); }
        static void Cloth() { Gfx.Material(8); }
        static void Plain() { Gfx.Material(0); }

        // pied tourné : collerettes et renflement
        static void Leg(float x, float z, float h, Col c, float r = 0.032f)
        {
            Shapes.Rod(x, 0, z, x, h * 0.12f, z, r * 0.55f, r * 0.9f, c, 10);
            Shapes.Rod(x, h * 0.12f, z, x, h * 0.55f, z, r * 0.9f, r * 1.15f, c, 10);
            Shapes.Rod(x, h * 0.55f, z, x, h * 0.76f, z, r * 1.15f, r * 0.85f, c, 10);
            foreach (float y in new[] { h * 0.12f, h * 0.76f }) Shapes.Ball(x, y, z, r * 1.3f, r * 0.55f, r * 1.3f, c, 10);
            Shapes.Soft(x, h * 0.88f, z, r * 2.4f, h * 0.24f, r * 2.4f, 0.006f, c);
        }

        public static void Table(float x, float z, float w, float d, float h, Col c)
        {
            Wood();
            int planks = Math.Max(3, (int)(d / 0.16f));
            for (int i = 0; i < planks; i++)                 // le plateau, planche par planche
                Shapes.Soft(x, h, z - d / 2 + (i + 0.5f) * d / planks, w, 0.05f, d / planks - 0.006f, 0.012f, c.Mul(0.93f + (i * 7 % 3) * 0.07f));
            foreach (int k in new[] { -1, 1 })
            {
                Gfx.Box(x, h - 0.07f, z + k * (d / 2 - 0.07f), w - 0.18f, 0.09f, 0.028f, c.Mul(0.8f));
                Gfx.Box(x + k * (w / 2 - 0.07f), h - 0.07f, z, 0.028f, 0.09f, d - 0.18f, c.Mul(0.8f));
                foreach (int j in new[] { -1, 1 }) Leg(x + k * (w / 2 - 0.08f), z + j * (d / 2 - 0.08f), h - 0.025f, c.Mul(0.68f));
            }
            Shapes.Rod(x - w / 2 + 0.08f, 0.16f, z, x + w / 2 - 0.08f, 0.16f, z, 0.018f, c.Mul(0.62f));
            foreach (int k in new[] { -1, 1 }) Shapes.Rod(x + k * (w / 2 - 0.08f), 0.16f, z - d / 2 + 0.08f, x + k * (w / 2 - 0.08f), 0.16f, z + d / 2 - 0.08f, 0.018f, c.Mul(0.62f));
            Plain();
        }

        // le dossier est vers -z avant rotation
        public static void Chair(float x, float z, float turn, Col c, bool cushion = false)
        {
            GL.glPushMatrix(); GL.glTranslatef(x, 0, z); GL.glRotatef(turn, 0, 1, 0);
            Wood();
            Shapes.Soft(0, 0.455f, 0, 0.46f, 0.045f, 0.44f, 0.018f, c);
            foreach (int a in new[] { -1, 1 })
            {
                Leg(a * 0.19f, 0.17f, 0.44f, c, 0.022f);
                Shapes.Rod(a * 0.19f, 0, -0.21f, a * 0.19f, 0.46f, -0.18f, 0.018f, 0.026f, c, 10);
                Shapes.Rod(a * 0.19f, 0.46f, -0.18f, a * 0.195f, 1.0f, -0.245f, 0.026f, 0.02f, c, 10);
                Shapes.Ball(a * 0.195f, 1.01f, -0.246f, 0.026f, c, 10);
                Shapes.Rod(a * 0.19f, 0.18f, -0.195f, a * 0.19f, 0.18f, 0.17f, 0.012f, c.Mul(0.8f));
            }
            Shapes.Rod(-0.19f, 0.2f, 0.17f, 0.19f, 0.2f, 0.17f, 0.012f, c.Mul(0.8f));
            Shapes.Soft(0, 0.94f, -0.235f, 0.42f, 0.11f, 0.03f, 0.012f, c);
            Shapes.Soft(0, 0.67f, -0.205f, 0.38f, 0.045f, 0.024f, 0.01f, c);
            for (int i = -1; i <= 1; i++) Shapes.Rod(i * 0.09f, 0.68f, -0.206f, i * 0.09f, 0.9f, -0.232f, 0.014f, c.Mul(0.9f));
            if (cushion) { Cloth(); Shapes.Soft(0, 0.495f, 0.01f, 0.4f, 0.045f, 0.38f, 0.022f, C(0x8a3a4a)); }
            Plain();
            GL.glPopMatrix();
        }

        public static void Crate(float x, float y, float z, float size, float turn)
        {
            var wood = C(0xa0744a);
            float a = size / 2, plank = size / 4;
            GL.glPushMatrix(); GL.glTranslatef(x, y + a, z); GL.glRotatef(turn, 0, 1, 0);
            Wood();
            Gfx.Box(0, 0, 0, size - 0.05f, size - 0.05f, size - 0.05f, wood.Mul(0.3f));     // l'ombre entre les lattes
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 4; i++)
                {
                    float o = -a + plank * (i + 0.5f);
                    var tone = wood.Mul(0.88f + (i * 5 % 3) * 0.09f);
                    Gfx.Box(0, o, s * (a - 0.012f), size, plank - 0.016f, 0.022f, tone);
                    Gfx.Box(s * (a - 0.012f), o, 0, 0.022f, plank - 0.016f, size, tone);
                    Gfx.Box(o, s * (a - 0.012f), 0, plank - 0.016f, 0.022f, size, tone);
                }
                foreach (int k in new[] { -1, 1 })
                {
                    Gfx.Box(k * (a - 0.03f), 0, s * a, 0.06f, size, 0.022f, wood.Mul(0.62f));
                    Gfx.Box(0, k * (a - 0.03f), s * (a + 0.002f), size, 0.06f, 0.022f, wood.Mul(0.62f));
                    Gfx.Box(s * a, 0, k * (a - 0.03f), 0.022f, size, 0.06f, wood.Mul(0.62f));
                    foreach (int j in new[] { -1, 1 }) Shapes.Ball(k * (a - 0.03f), j * (a - 0.03f), s * (a + 0.016f), 0.009f, C(0x44465a), 6); // clous
                }
                Shapes.Rod(-a + 0.05f, -a + 0.05f, s * (a + 0.008f), a - 0.05f, a - 0.05f, s * (a + 0.008f), 0.022f, wood.Mul(0.66f));
            }
            Plain();
            GL.glPopMatrix();
        }

        // guéridon de bistrot : marbre cerclé de laiton, pied en fonte à trois griffes
        public static void CafeTable(float x, float z)
        {
            Gfx.Material(2); Gfx.Cyl(x, 0.725f, z, 0.42f, 0.42f, 0.035f, C(0xe0d8cc), 32);
            Metal();
            Shapes.Ring(x, 0.742f, z, 0.422f, 0.016f, C(0xd9a04a), 1, 32);
            var iron = C(0x23242f);
            Gfx.Cyl(x, 0.69f, z, 0.1f, 0.14f, 0.035f, iron, 14);
            Gfx.Cyl(x, 0.14f, z, 0.04f, 0.03f, 0.55f, iron, 12);
            Shapes.Ball(x, 0.42f, z, 0.062f, 0.04f, 0.062f, iron, 12);
            for (int i = 0; i < 3; i++)
            {
                float co = (float)Math.Cos(i * 2.094f), si = (float)Math.Sin(i * 2.094f);
                Shapes.Rod(x, 0.2f, z, x + co * 0.18f, 0.08f, z + si * 0.18f, 0.03f, 0.022f, iron, 8);
                Shapes.Rod(x + co * 0.18f, 0.08f, z + si * 0.18f, x + co * 0.3f, 0.015f, z + si * 0.3f, 0.022f, 0.016f, iron, 8);
                Shapes.Ball(x + co * 0.3f, 0.02f, z + si * 0.3f, 0.028f, 0.02f, 0.028f, iron, 8);
            }
            Plain();
        }

        public static void Stool(float x, float z)
        {
            Metal();
            var iron = C(0x9aa0b4);
            for (int i = 0; i < 4; i++)
            {
                float co = (float)Math.Cos(i * 1.5708f + 0.78f), si = (float)Math.Sin(i * 1.5708f + 0.78f);
                Shapes.Rod(x + co * 0.2f, 0, z + si * 0.2f, x + co * 0.1f, 0.72f, z + si * 0.1f, 0.018f, iron);
            }
            Shapes.Ring(x, 0.26f, z, 0.17f, 0.014f, iron, 1, 22);
            Cloth(); Gfx.Cyl(x, 0.72f, z, 0.19f, 0.2f, 0.05f, C(0x8a2846), 22);
            Shapes.Ball(x, 0.77f, z, 0.18f, 0.035f, 0.18f, C(0x9a3452), 22);
            Plain();
        }

        // commode à trois tiroirs moulurés ; la façade regarde +x
        public static void Commode(float x, float z)
        {
            var wood = C(0x8a5a42);
            Wood();
            Shapes.Soft(x, 0.6f, z, 0.98f, 0.98f, 1.76f, 0.025f, wood);
            Shapes.Soft(x + 0.02f, 1.115f, z, 1.08f, 0.055f, 1.88f, 0.016f, wood.Mul(1.15f));
            Shapes.Soft(x + 0.01f, 0.13f, z, 1.04f, 0.07f, 1.82f, 0.015f, wood.Mul(0.75f));
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                Shapes.Rod(x + a * 0.42f, 0, z + b * 0.8f, x + a * 0.42f, 0.11f, z + b * 0.8f, 0.03f, 0.055f, wood.Mul(0.65f), 10);
            foreach (float y in new[] { 0.3f, 0.62f, 0.94f })
            {
                Gfx.Box(x + 0.495f, y, z, 0.012f, 0.28f, 1.64f, wood.Mul(0.45f));
                Shapes.Soft(x + 0.51f, y, z, 0.03f, 0.25f, 1.6f, 0.01f, wood.Mul(1.12f));
                Shapes.Soft(x + 0.53f, y, z, 0.018f, 0.15f, 1.42f, 0.006f, wood.Mul(1.02f));
                Metal();
                foreach (int k in new[] { -1, 1 })
                {
                    Shapes.Ball(x + 0.548f, y, z + k * 0.45f, 0.008f, 0.04f, 0.06f, C(0xb08838), 12);
                    Shapes.Ball(x + 0.57f, y, z + k * 0.45f, 0.028f, C(0xe0b050), 10);
                }
                Shapes.Ball(x + 0.548f, y + 0.055f, z, 0.008f, 0.02f, 0.014f, C(0x14101c), 8); // la serrure
                Wood();
            }
            Plain();
        }

        // fauteuil capitonné, dossier vers +z
        public static void Armchair(float x, float z)
        {
            var velvet = C(0x4a7a70);
            Cloth();
            Shapes.Soft(x, 0.3f, z, 1.06f, 0.3f, 0.96f, 0.08f, velvet.Mul(0.8f));
            Shapes.Soft(x, 0.5f, z - 0.06f, 0.82f, 0.16f, 0.8f, 0.08f, velvet);
            Shapes.Soft(x, 0.96f, z + 0.42f, 0.98f, 0.92f, 0.24f, 0.11f, velvet);
            foreach (int k in new[] { -1, 1 })
            {
                Shapes.Soft(x + k * 0.52f, 0.52f, z - 0.02f, 0.2f, 0.34f, 0.96f, 0.08f, velvet.Mul(0.9f));
                Shapes.Rod(x + k * 0.52f, 0.7f, z - 0.46f, x + k * 0.52f, 0.7f, z + 0.38f, 0.115f, velvet);
                Shapes.Ball(x + k * 0.52f, 0.7f, z - 0.46f, 0.115f, 0.115f, 0.04f, velvet.Mul(1.1f), 14);
                Shapes.Soft(x + k * 0.44f, 1.14f, z + 0.3f, 0.14f, 0.5f, 0.2f, 0.065f, velvet.Mul(0.92f));
            }
            for (int i = -1; i <= 1; i++) for (int j = 0; j < 2; j++) Shapes.Ball(x + i * 0.24f, 0.86f + j * 0.27f, z + 0.295f, 0.02f, velvet.Mul(0.55f), 8);
            Shapes.Soft(x - 0.2f, 0.7f, z + 0.18f, 0.4f, 0.3f, 0.14f, 0.07f, C(0xd9a04a));
            Wood();
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
                Shapes.Rod(x + a * 0.46f, 0, z + b * 0.4f, x + a * 0.42f, 0.17f, z + b * 0.36f, 0.022f, 0.045f, C(0x4a3020), 10);
            Plain();
        }

        // machine à coudre ancienne sur sa table
        public static void SewingMachine(float x, float y, float z)
        {
            var black = C(0x1c1a24);
            Metal();
            Shapes.Soft(x, y + 0.02f, z, 0.52f, 0.04f, 0.2f, 0.012f, black);
            Shapes.Soft(x + 0.19f, y + 0.16f, z, 0.11f, 0.26f, 0.12f, 0.045f, black);
            Shapes.Soft(x - 0.02f, y + 0.27f, z, 0.46f, 0.1f, 0.1f, 0.045f, black);
            Shapes.Soft(x - 0.22f, y + 0.2f, z, 0.09f, 0.16f, 0.1f, 0.035f, black);
            Shapes.Rod(x - 0.22f, y + 0.12f, z, x - 0.22f, y + 0.045f, z, 0.006f, C(0xc4ccd8));
            Shapes.Ring(x + 0.29f, y + 0.22f, z, 0.075f, 0.016f, C(0x9aa0b4), 2, 18);
            Gfx.Cyl(x + 0.05f, y + 0.32f, z, 0.025f, 0.025f, 0.07f, C(0xb8434f), 10);
            for (int i = 0; i < 5; i++) Gfx.Box(x - 0.14f + i * 0.06f, y + 0.27f, z + 0.053f, 0.03f, 0.012f, 0.004f, C(0xd9a04a));
            Cloth(); Shapes.Soft(x - 0.3f, y + 0.015f, z + 0.03f, 0.34f, 0.02f, 0.28f, 0.008f, C(0x6a8ac8));
            Plain();
        }

        // cheminée de pierre, foyer vers -x
        public static void Fireplace(float x, float z)
        {
            var stone = C(0x8a7a86);
            Gfx.Material(2);
            foreach (int k in new[] { -1, 1 })
            {
                Shapes.Soft(x - 0.04f, 0.6f, z + k * 0.9f, 0.56f, 1.2f, 0.4f, 0.04f, stone);
                Shapes.Soft(x - 0.1f, 0.06f, z + k * 0.9f, 0.66f, 0.12f, 0.5f, 0.02f, stone.Mul(0.8f));
                Shapes.Soft(x - 0.1f, 1.18f, z + k * 0.9f, 0.64f, 0.1f, 0.48f, 0.02f, stone.Mul(1.15f));
            }
            Shapes.Soft(x - 0.04f, 1.38f, z, 0.56f, 0.34f, 2.2f, 0.03f, stone);
            Shapes.Soft(x + 0.06f, 2.0f, z, 0.36f, 1.0f, 1.7f, 0.05f, stone.Mul(0.9f));
            Gfx.Box(x + 0.2f, 0.62f, z, 0.08f, 1.2f, 1.4f, C(0x150e14));                  // le contrecœur noirci
            Shapes.Soft(x - 0.36f, 0.03f, z, 0.5f, 0.06f, 2.1f, 0.015f, stone.Mul(0.7f));
            Wood(); Shapes.Soft(x - 0.12f, 1.6f, z, 0.74f, 0.09f, 2.45f, 0.02f, C(0x5a3424));
            Metal();
            foreach (int k in new[] { -1, 1 })
            {
                Shapes.Rod(x - 0.42f, 0.06f, z + k * 0.5f, x - 0.42f, 0.34f, z + k * 0.5f, 0.022f, C(0x23242f));
                Shapes.Ball(x - 0.42f, 0.37f, z + k * 0.5f, 0.04f, C(0xd9a04a), 10);
                Shapes.Rod(x - 0.42f, 0.14f, z + k * 0.5f, x + 0.1f, 0.14f, z + k * 0.5f, 0.018f, C(0x23242f));
            }
            Plain();
        }

        // casier métallique ; la porte pivotante est dessinée à part, côté -x
        public static void Locker(float x, float z)
        {
            var paint = C(0x3f6f8c);
            Metal();
            Shapes.Soft(x + 0.02f, 1.02f, z, 0.68f, 1.96f, 0.9f, 0.025f, paint);
            Shapes.Soft(x + 0.02f, 2.03f, z, 0.72f, 0.05f, 0.94f, 0.014f, paint.Mul(0.8f));
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Gfx.Cyl(x + a * 0.28f, 0, z + b * 0.38f, 0.035f, 0.03f, 0.07f, C(0x22242f), 10);
            foreach (float y in new[] { 0.3f, 1.7f }) Shapes.Rod(x - 0.33f, y - 0.08f, z + 0.44f, x - 0.33f, y + 0.08f, z + 0.44f, 0.014f, C(0x9aa0b4));
            Gfx.Box(x - 0.345f, 1.48f, z - 0.0f, 0.008f, 0.11f, 0.24f, C(0xe8e6da));          // l'étiquette
            Gfx.Box(x - 0.345f, 1.05f, z - 0.3f, 0.008f, 0.22f, 0.16f, C(0x22242f));          // le clavier à quatre chiffres
            for (int r = 0; r < 4; r++) for (int c = 0; c < 3; c++) Gfx.Box(x - 0.352f, 1.12f - r * 0.046f, z - 0.345f + c * 0.045f, 0.006f, 0.028f, 0.028f, C(0xc4ccd8));
            Plain();
        }

        public static void Nightstand(float x, float z)
        {
            var wood = C(0x8a6a58);
            Wood();
            Shapes.Soft(x, 0.5f, z, 0.56f, 0.56f, 0.54f, 0.018f, wood);
            Shapes.Soft(x, 0.8f, z, 0.64f, 0.045f, 0.62f, 0.012f, wood.Mul(1.15f));
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Shapes.Rod(x + a * 0.23f, 0, z + b * 0.22f, x + a * 0.23f, 0.23f, z + b * 0.22f, 0.016f, 0.03f, wood.Mul(0.7f), 8);
            Shapes.Soft(x, 0.64f, z - 0.275f, 0.46f, 0.16f, 0.02f, 0.006f, wood.Mul(1.1f));
            Shapes.Soft(x, 0.39f, z - 0.275f, 0.46f, 0.26f, 0.02f, 0.006f, wood.Mul(0.95f));
            Metal();
            Shapes.Ball(x, 0.64f, z - 0.3f, 0.022f, C(0xd9a04a), 8);
            Shapes.Ball(x + 0.14f, 0.4f, z - 0.3f, 0.018f, C(0xd9a04a), 8);
            Gfx.Cyl(x, 0.825f, z, 0.11f, 0.09f, 0.025f, C(0xd9a04a), 16);                       // la lampe de chevet
            Gfx.Cyl(x, 0.85f, z, 0.018f, 0.018f, 0.26f, C(0xd9a04a), 10);
            Plain();
            Gfx.Cyl(x, 1.08f, z, 0.21f, 0.11f, 0.2f, Gfx.Glow(0xffd58a), 20);
            Shapes.Ring(x, 1.082f, z, 0.21f, 0.008f, C(0xb08838), 1, 20);
            Shapes.Ring(x, 1.28f, z, 0.11f, 0.007f, C(0xb08838), 1, 18);
            Gfx.Cyl(x - 0.2f, 0.825f, z - 0.18f, 0.035f, 0.042f, 0.1f, C(0xc8d8e0), 14);      // un verre d'eau
        }

        // chariot de soins sur roulettes
        public static void Cart(float x, float z)
        {
            var steel = C(0xc4ccd8);
            Metal();
            foreach (float y in new[] { 0.34f, 0.76f })
            {
                Gfx.Box(x, y, z, 1.0f, 0.028f, 0.55f, steel);
                foreach (int k in new[] { -1, 1 }) Shapes.Rod(x - 0.5f, y + 0.055f, z + k * 0.27f, x + 0.5f, y + 0.055f, z + k * 0.27f, 0.009f, steel);
            }
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                Shapes.Rod(x + a * 0.48f, 0.09f, z + b * 0.26f, x + a * 0.48f, 0.83f, z + b * 0.26f, 0.014f, steel);
                Shapes.Ring(x + a * 0.48f, 0.05f, z + b * 0.26f, 0.034f, 0.018f, C(0x14121c), 2, 14);
            }
            Shapes.Rod(x + 0.56f, 0.86f, z - 0.24f, x + 0.56f, 0.86f, z + 0.24f, 0.016f, steel);
            foreach (int b in new[] { -1, 1 }) Shapes.Rod(x + 0.48f, 0.8f, z + b * 0.24f, x + 0.56f, 0.86f, z + b * 0.24f, 0.012f, steel);
            Plain();
            for (int i = 0; i < 4; i++)
            {
                float bx = x - 0.35f + i * 0.14f;
                Gfx.Cyl(bx, 0.775f, z, 0.045f, 0.045f, 0.13f, C(i % 2 == 0 ? 0x6fc8b0 : 0xc87a3a), 14);
                Gfx.Cyl(bx, 0.905f, z, 0.018f, 0.018f, 0.04f, C(0xf0f2f6), 10);
            }
            Metal(); Shapes.Soft(x + 0.28f, 0.79f, z + 0.05f, 0.24f, 0.035f, 0.18f, 0.012f, steel.Mul(0.9f)); Plain();
            Cloth(); for (int i = 0; i < 3; i++) Shapes.Soft(x - 0.2f, 0.385f + i * 0.055f, z, 0.4f, 0.05f, 0.34f, 0.02f, C(i % 2 == 0 ? 0xf0f2f6 : 0xdce4ee)); Plain();
        }
    }
}
