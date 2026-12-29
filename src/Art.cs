// Les décors 2D, peints à la main levée par le code (ce sont les dessins du héros).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Nameless
{
    static class Art
    {
        const int W = 2048, H = 512, Horizon = 333; // 65 % : hauteur des yeux
        static Random rnd;
        static Graphics g;
        static readonly Dictionary<string, Tex> cache = new Dictionary<string, Tex>();

        public static Tex Backdrop(string name)
        {
            Tex t;
            if (cache.TryGetValue(name, out t)) return t;
            using (var bmp = Paint(name)) t = new Tex(bmp, true);
            cache[name] = t;
            return t;
        }

        public static Bitmap Paint(string name)
        {
            var bmp = new Bitmap(W, H);
            rnd = new Random(name.Length * 977 + name[0]);
            using (g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (name == "route") { Sky(0x070b24, 0x33386b); Stars(500); Moon(420, 90, 44); Clouds(14); Hills(0x161a3a, 70, Horizon); Sea(0x0f1b3d, Horizon); Lighthouse(1520, Horizon - 6, 1f); Cliffs(0x0d0f26); Trees(0, 700, 0x080a18); }
                else if (name == "ville") { Sky(0x0b0a26, 0x4a2f5e); Stars(260); Moon(1330, 80, 36); Clouds(10); City(0x1c1a40, Horizon + 10, 90, 190); City(0x100f2b, Horizon + 80, 60, 150); }
                else if (name == "ecole") { Sky(0x0b1226, 0x3a5a5a); Stars(300); Moon(1500, 90, 34); Clouds(9); Hills(0x13302c, 70, Horizon); Village(200, 800, Horizon + 20); Trees(900, 1900, 0x0a1a18); }
                else if (name == "toits") { Sky(0x120c30, 0x7a4a62); Stars(320); Moon(500, 70, 40); Clouds(12); City(0x2a2048, Horizon + 30, 40, 110); Village(0, 2000, Horizon + 90); }
                else if (name == "paris") { Sky(0x0a0a20, 0x5a3a58); Stars(160); Clouds(9); City(0x221c3c, Horizon + 20, 110, 230); City(0x130f28, Horizon + 90, 70, 160); }
                else if (name == "nuitcafe") { Sky(0x150a1c, 0x6a2a3a); Stars(120); Moon(1200, 80, 30); City(0x241430, Horizon + 40, 80, 170); Pylons(); }
                else if (name == "phare") { Sky(0x040a24, 0x28406a); Stars(700); Moon(300, 90, 56); Clouds(10); Sea(0x0c2048, Horizon); Boats(); Lighthouse(1700, Horizon - 2, 0.7f); }
                else if (name == "gare") { Sky(0x04141f, 0x1f4a55); Stars(420); Moon(250, 110, 52); Clouds(12); Hills(0x0f2d36, 100, Horizon); Hills(0x0a1f27, 50, Horizon + 30); Pylons(); Ground(0x07151b, Horizon + 40); Trees(1100, 1800, 0x061015); }
                else if (name == "port") { Sky(0x0a0d2e, 0x6a3f63); Stars(350); Moon(1010, 100, 48); Clouds(12); Hills(0x1b1a3c, 60, Horizon); Sea(0x131f47, Horizon); Village(100, 760, Horizon + 4); Village(1500, 1950, Horizon + 4); Lighthouse(880, Horizon - 2, 1.5f); Boats(); }
                else { Sky(0x130f33, 0x9a5a6b); Stars(200); Moon(600, 120, 40); Clouds(16); Sea(0x2a2a58, Horizon); Lighthouse(1360, Horizon, 1.2f); Hills(0x171430, 45, Horizon + 70); Trees(100, 500, 0x0e0b20); Village(1650, 2000, Horizon + 60); Trees(800, 1000, 0x0e0b20); }
                // traits de crayon qui débordent : le carnet de croquis
                using (var p = new Pen(Color.FromArgb(26, 230, 225, 255), 1.3f))
                    for (int i = 0; i < 260; i++)
                    {
                        float x = rnd.Next(W), y = rnd.Next(H), l = 20 + rnd.Next(70);
                        g.DrawLine(p, x, y, x + l, y - l * 0.45f);
                    }
            }
            return bmp;
        }

        static Color C(int rgb, int a = 255) { return Color.FromArgb(a, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }
        static float J(float a) { return (float)(rnd.NextDouble() * 2 - 1) * a; }

        // forme remplie puis repassée deux fois au trait tremblant
        static void Shape(PointF[] pts, Color fill, int inkAlpha = 120)
        {
            using (var b = new SolidBrush(fill)) g.FillPolygon(b, pts);
            using (var p = new Pen(Color.FromArgb(inkAlpha, 205, 200, 240), 1.4f))
                for (int pass = 0; pass < 2; pass++)
                {
                    var q = new PointF[pts.Length];
                    for (int i = 0; i < pts.Length; i++) q[i] = new PointF(pts[i].X + J(2.5f), pts[i].Y + J(2.5f));
                    g.DrawPolygon(p, q);
                }
        }

        static void Sky(int top, int bottom)
        {
            using (var b = new LinearGradientBrush(new Rectangle(0, -1, W, Horizon + 2), C(top), C(bottom), 90f))
                g.FillRectangle(b, 0, 0, W, Horizon);
            using (var b = new SolidBrush(C(bottom))) g.FillRectangle(b, 0, Horizon, W, H - Horizon);
        }

        static void Stars(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float x = rnd.Next(W), y = rnd.Next(Horizon - 40), r = (float)rnd.NextDouble() * 1.8f + 0.5f;
                using (var b = new SolidBrush(C(0xfff4d6, 90 + rnd.Next(165)))) g.FillEllipse(b, x, y, r, r);
            }
        }

        static void Moon(int x, int y, int r)
        {
            for (int i = 6; i > 0; i--)
                using (var b = new SolidBrush(C(0xf5e9c0, 12))) g.FillEllipse(b, x - r - i * 9, y - r - i * 9, (r + i * 9) * 2, (r + i * 9) * 2);
            using (var b = new SolidBrush(C(0xfbf0cc))) g.FillEllipse(b, x - r, y - r, r * 2, r * 2);
            using (var p = new Pen(C(0x8d86a8, 160), 1.5f))
                for (int i = 0; i < 5; i++) g.DrawEllipse(p, x + J(r * 0.5f) - 6, y + J(r * 0.5f) - 6, 5 + rnd.Next(12), 5 + rnd.Next(10));
        }

        static void Clouds(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float x = rnd.Next(W), y = 40 + rnd.Next(Horizon - 130);
                using (var b = new SolidBrush(C(0x8f86c4, 28)))
                    for (int k = 0; k < 7; k++) g.FillEllipse(b, x + k * 26 + J(12), y + J(10), 60 + rnd.Next(50), 16 + rnd.Next(18));
            }
        }

        static void Hills(int color, int height, int baseY)
        {
            var pts = new List<PointF>();
            double phase = rnd.NextDouble() * 6;
            for (int x = 0; x <= W; x += 32)
            {
                double a = x * Math.PI * 2 / W; // périodique pour se raccorder
                float y = baseY - (float)((Math.Sin(a * 3 + phase) * 0.5 + Math.Sin(a * 7 + phase * 2) * 0.3 + 0.9) * height * 0.6);
                pts.Add(new PointF(x, y));
            }
            pts.Add(new PointF(W, H)); pts.Add(new PointF(0, H));
            Shape(pts.ToArray(), C(color));
        }

        static void Sea(int color, int y)
        {
            using (var b = new LinearGradientBrush(new Rectangle(0, y - 1, W, H - y + 2), C(color), C(0x05081a), 90f))
                g.FillRectangle(b, 0, y, W, H - y);
            using (var p = new Pen(C(0xbfd0ff, 70), 1.6f))
                for (int i = 0; i < 700; i++)
                {
                    float x = rnd.Next(W), yy = y + 4 + rnd.Next(H - y - 8), l = 6 + (yy - y) * 0.25f;
                    g.DrawBezier(p, x, yy, x + l * 0.3f, yy - 3, x + l * 0.6f, yy + 3, x + l, yy);
                }
        }

        static void Lighthouse(int x, int y, float s)
        {
            using (var b = new SolidBrush(C(0xffe9a0, 34)))
            {
                g.FillPolygon(b, new[] { new PointF(x, y - 118 * s), new PointF(x - 420 * s, y - 165 * s), new PointF(x - 420 * s, y - 90 * s) });
                g.FillPolygon(b, new[] { new PointF(x, y - 118 * s), new PointF(x + 300 * s, y - 150 * s), new PointF(x + 300 * s, y - 100 * s) });
            }
            Shape(new[] { new PointF(x - 60 * s, y + 8), new PointF(x - 20 * s, y - 14 * s), new PointF(x + 30 * s, y - 10 * s), new PointF(x + 65 * s, y + 8) }, C(0x0b0c1e));
            Shape(new[] { new PointF(x - 15 * s, y - 12 * s), new PointF(x - 9 * s, y - 105 * s), new PointF(x + 9 * s, y - 105 * s), new PointF(x + 15 * s, y - 12 * s) }, C(0xd9d4e8), 200);
            for (int i = 0; i < 2; i++)
                Shape(new[] { new PointF(x - 13 * s, y - (34 + i * 34) * s), new PointF(x + 13 * s, y - (34 + i * 34) * s), new PointF(x + 12 * s, y - (50 + i * 34) * s), new PointF(x - 12 * s, y - (50 + i * 34) * s) }, C(0xb8434f));
            Shape(new[] { new PointF(x - 10 * s, y - 105 * s), new PointF(x - 10 * s, y - 128 * s), new PointF(x + 10 * s, y - 128 * s), new PointF(x + 10 * s, y - 105 * s) }, C(0xffe27a));
            Shape(new[] { new PointF(x - 13 * s, y - 128 * s), new PointF(x, y - 145 * s), new PointF(x + 13 * s, y - 128 * s) }, C(0x6a2632));
        }

        static void Cliffs(int color)
        {
            Shape(new[] { new PointF(900, H), new PointF(960, Horizon + 10), new PointF(1050, Horizon - 30), new PointF(1180, Horizon - 12), new PointF(1260, Horizon + 55), new PointF(1300, H) }, C(color));
        }

        static void Trees(int from, int to, int color)
        {
            for (int x = from; x < to; x += 26 + rnd.Next(40))
            {
                float h = 60 + rnd.Next(100), y = Horizon + 40 + J(14), w = h * 0.34f;
                Shape(new[] { new PointF(x - w, y), new PointF(x - w * 0.3f, y - h * 0.45f), new PointF(x - w * 0.6f, y - h * 0.45f), new PointF(x, y - h),
                    new PointF(x + w * 0.6f, y - h * 0.45f), new PointF(x + w * 0.3f, y - h * 0.45f), new PointF(x + w, y), new PointF(x + w, H), new PointF(x - w, H) }, C(color), 60);
            }
        }

        static void City(int color, int baseY, int min, int max)
        {
            for (int x = 0; x < W; )
            {
                int w = 45 + rnd.Next(80), h = min + rnd.Next(max - min);
                if (x + w > W) w = W - x;
                if (w < 4) break;
                Shape(new[] { new PointF(x, H), new PointF(x, baseY - h), new PointF(x + w, baseY - h), new PointF(x + w, H) }, C(color), 90);
                for (int wx = x + 8; wx < x + w - 12; wx += 16)
                    for (int wy = baseY - h + 10; wy < baseY; wy += 20)
                        if (rnd.Next(5) == 0)
                            using (var b = new SolidBrush(C(rnd.Next(4) == 0 ? 0x8fd8ff : 0xffcf6e, 230))) g.FillRectangle(b, wx + J(1), wy + J(1), 8, 10);
                x += w + rnd.Next(8);
            }
        }

        static void Village(int from, int to, int y)
        {
            for (int x = from; x < to; x += 58 + rnd.Next(20))
            {
                int w = 44 + rnd.Next(22), h = 32 + rnd.Next(28);
                Shape(new[] { new PointF(x, y + 10), new PointF(x, y - h), new PointF(x + w, y - h), new PointF(x + w, y + 10) }, C(0x2b2748));
                Shape(new[] { new PointF(x - 5, y - h), new PointF(x + w / 2, y - h - 22 - rnd.Next(14)), new PointF(x + w + 5, y - h) }, C(0x44294a));
                if (rnd.Next(3) != 0)
                    using (var b = new SolidBrush(C(0xffc66b))) g.FillRectangle(b, x + w / 3 + J(3), y - h + 10, 10, 12);
            }
        }

        static void Boats()
        {
            foreach (int x in new[] { 350, 620, 1180, 1320 })
            {
                float y = Horizon + 45 + J(20);
                Shape(new[] { new PointF(x - 40, y), new PointF(x + 45, y), new PointF(x + 28, y + 16), new PointF(x - 28, y + 16) }, C(0x0b0d22));
                using (var p = new Pen(C(0xc8c0e8, 160), 2)) g.DrawLine(p, x, y, x + J(5), y - 70);
                Shape(new[] { new PointF(x + 3, y - 66), new PointF(x + 34, y - 10), new PointF(x + 3, y - 8) }, C(0x8d86b8, 150));
            }
        }

        static void Pylons()
        {
            using (var p = new Pen(C(0x9fc4c8, 110), 1.8f))
                for (int x = 60; x < W; x += 256)
                {
                    g.DrawLine(p, x, Horizon + 30, x + J(4), Horizon - 90);
                    g.DrawLine(p, x - 22, Horizon - 80, x + 22, Horizon - 80);
                    g.DrawBezier(p, x, Horizon - 80, x + 80, Horizon - 55, x + 170, Horizon - 55, x + 256, Horizon - 80);
                }
        }

        static void Ground(int color, int y)
        {
            using (var b = new SolidBrush(C(color))) g.FillRectangle(b, 0, y, W, H - y);
        }

        public static Bitmap Postcard(string name, string message)
        {
            var bmp = new Bitmap(1100, 700);
            using (var scene = Paint("maison"))
            using (var gr = Graphics.FromImage(bmp))
            {
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                gr.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                gr.Clear(C(0xf6ecd2));
                gr.DrawImage(scene, new Rectangle(24, 24, 1052, 270), new Rectangle(440, 0, 1500, 385), GraphicsUnit.Pixel);
                using (var pen = new Pen(C(0x5a2a62), 2)) { gr.DrawLine(pen, 620, 320, 620, 672); for (int i = 0; i < 3; i++) gr.DrawLine(pen, 660, 500 + i * 55, 1050, 500 + i * 55); }
                using (var ink = new SolidBrush(C(0x1c1844)))
                using (var hand = new Font("Segoe Print", 27, GraphicsUnit.Pixel))
                using (var sign = new Font("Segoe Print", 40, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var small = new Font("Segoe UI", 15, GraphicsUnit.Pixel))
                {
                    gr.DrawString(Gender.T(message), hand, ink, new RectangleF(45, 325, 560, 260));
                    gr.DrawString(name, sign, ink, 300, 590);
                    gr.DrawString("Madame, ma maman", hand, ink, 660, 450);
                    gr.DrawString("La maison à la lampe", hand, ink, 660, 505);
                    gr.DrawString("Port-Lanoë", hand, ink, 660, 560);
                    gr.DrawString("CARTE POSTALE", small, ink, 640, 320);
                }
                using (var b = new SolidBrush(C(0xee6c5b))) gr.FillRectangle(b, 940, 320, 120, 140);
                using (var p = new Pen(C(0xf6ecd2), 3))
                {
                    gr.DrawRectangle(p, 950, 330, 100, 120);
                    gr.DrawPolygon(p, new[] { new Point(985, 420), new Point(992, 355), new Point(1008, 355), new Point(1015, 420) });
                    gr.DrawLine(p, 960, 425, 1040, 425);
                }
                using (var p = new Pen(C(0x1c1844, 130), 2.5f))
                {
                    gr.DrawEllipse(p, 870, 345, 110, 110);
                    for (int i = 0; i < 4; i++) gr.DrawBezier(p, 850, 365 + i * 20, 900, 350 + i * 20, 950, 385 + i * 20, 1000, 365 + i * 20);
                }
            }
            return bmp;
        }

        // Petite illustration d'un souvenir (8 motifs), façon carnet.
        public static Bitmap Memory(int index)
        {
            var bmp = new Bitmap(480, 320);
            rnd = new Random(100 + index);
            using (g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int[] top = { 0x1b2150, 0x3a2a55, 0x14404a, 0x50305c, 0x10305e, 0x2b2352, 0x5a3a2c, 0x7a4a6a,
                    0x1e4a44, 0x6a5020, 0x3a2a4a, 0x5a2a3a, 0x2a2a44, 0x5a3a5a, 0x4a1e30, 0x10204a, 0x123a5a, 0x5a4a18 };
                using (var b = new LinearGradientBrush(new Rectangle(0, 0, 480, 320), C(top[index]), C(0x0a0a1c), 90f)) g.FillRectangle(b, 0, 0, 480, 320);
                using (var ink = new Pen(C(0xf4ead2), 3.5f))
                {
                    ink.StartCap = ink.EndCap = LineCap.Round;
                    switch (index)
                    {
                        case 0: // route de nuit, phares
                            Stroke(ink, 60, 320, 215, 130); Stroke(ink, 420, 320, 265, 130);
                            for (int i = 0; i < 4; i++) Stroke(ink, 240, 300 - i * 45, 240, 278 - i * 45);
                            Ring(ink, 380, 60, 26); Ring(ink, 180, 180, 10); Ring(ink, 215, 180, 10); break;
                        case 1: // crayon et dessin
                            Stroke(ink, 90, 260, 330, 70); Stroke(ink, 118, 290, 358, 100); Stroke(ink, 330, 70, 358, 100);
                            Stroke(ink, 90, 260, 70, 305); Stroke(ink, 70, 305, 118, 290);
                            for (int i = 0; i < 6; i++) Stroke(ink, 250 + i * 25, 270 - i * 6, 270 + i * 25, 250); break;
                        case 2: // train et valise
                            Box(ink, 70, 90, 300, 110); for (int i = 0; i < 4; i++) Box(ink, 90 + i * 68, 112, 46, 40);
                            for (int i = 0; i < 4; i++) Ring(ink, 115 + i * 70, 218, 18); Stroke(ink, 30, 240, 450, 240); Box(ink, 390, 180, 55, 45); break;
                        case 3: // deux silhouettes sur le quai
                            Person(ink, 170, 100, 1f); Person(ink, 320, 120, 0.85f); Stroke(ink, 20, 262, 460, 262);
                            Box(ink, 222, 180, 42, 28); break;
                        case 4: // bateau Étoile
                            Stroke(ink, 110, 220, 370, 220); Stroke(ink, 370, 220, 325, 262); Stroke(ink, 325, 262, 160, 262); Stroke(ink, 160, 262, 110, 220);
                            Stroke(ink, 240, 220, 240, 60); Stroke(ink, 250, 70, 340, 200); Stroke(ink, 340, 200, 250, 200); Star(ink, 90, 70, 30); break;
                        case 5: // berceuse : notes
                            for (int i = 0; i < 5; i++) { float x = 80 + i * 75, y = 190 - (float)Math.Sin(i * 1.7) * 60; Ring(ink, x, y, 15); Stroke(ink, x + 15, y, x + 15, y - 70); }
                            Ring(ink, 400, 60, 28); break;
                        case 6: // lettre
                            Box(ink, 100, 80, 280, 180); Stroke(ink, 100, 80, 240, 185); Stroke(ink, 380, 80, 240, 185); Ring(ink, 240, 190, 18); break;
                        case 8: // deux dessins
                            Box(ink, 60, 70, 160, 200); Box(ink, 260, 50, 160, 200); Stroke(ink, 130, 240, 138, 120); Stroke(ink, 150, 240, 142, 120); Stroke(ink, 330, 220, 338, 100); Stroke(ink, 350, 220, 342, 100); Ring(ink, 140, 108, 12); Ring(ink, 340, 88, 12); break;
                        case 9: // coupe
                            Stroke(ink, 160, 70, 320, 70); Stroke(ink, 160, 70, 205, 190); Stroke(ink, 320, 70, 275, 190); Stroke(ink, 205, 190, 275, 190); Stroke(ink, 240, 190, 240, 250); Box(ink, 180, 250, 120, 30); Star(ink, 240, 125, 30); break;
                        case 10: // toits
                            for (int i = 0; i < 3; i++) { float x = 30 + i * 145; Stroke(ink, x, 250, x + 65, 160 - i % 2 * 40); Stroke(ink, x + 65, 160 - i % 2 * 40, x + 130, 250); }
                            Box(ink, 215, 185, 30, 30); Ring(ink, 400, 60, 28); Stroke(ink, 20, 260, 460, 260); break;
                        case 11: // cartes empilées
                            for (int i = 0; i < 4; i++) Box(ink, 80 + i * 35, 70 + i * 35, 220, 130); Stroke(ink, 215, 205, 300, 205); break;
                        case 12: // chaises vides
                            for (int i = 0; i < 4; i++) { float x = 50 + i * 110; Stroke(ink, x, 110, x, 270); Stroke(ink, x, 190, x + 60, 190); Stroke(ink, x + 60, 190, x + 60, 270); } break;
                        case 13: // lettre signée
                            Box(ink, 110, 50, 260, 230); for (int i = 0; i < 5; i++) Stroke(ink, 140, 95 + i * 30, 340 - i * 14, 95 + i * 30); Ring(ink, 320, 250, 14); break;
                        case 14: // téléphone et tasse
                            Box(ink, 90, 60, 130, 220); Box(ink, 105, 100, 100, 50); Box(ink, 280, 190, 90, 80); Ring(ink, 385, 225, 22); Stroke(ink, 305, 160, 315, 120); Stroke(ink, 340, 165, 350, 125); break;
                        case 15: // route vers le phare
                            Stroke(ink, 90, 320, 260, 180); Stroke(ink, 380, 320, 290, 180); Stroke(ink, 255, 180, 262, 70); Stroke(ink, 295, 180, 288, 70); Ring(ink, 275, 55, 16); Stroke(ink, 275, 55, 440, 30); break;
                        case 16: // tempête
                            for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) Stroke(ink, 30 + k * 110, 200 + i * 28, 90 + k * 110, 175 + i * 28);
                            Stroke(ink, 200, 150, 300, 185); Stroke(ink, 250, 165, 270, 70); Stroke(ink, 150, 30, 200, 80); Stroke(ink, 200, 80, 175, 80); Stroke(ink, 175, 80, 220, 130); break;
                        case 17: // ciré et barre
                            Person(ink, 170, 70, 1.2f); Ring(ink, 340, 170, 60); for (int i = 0; i < 4; i++) { double q = i * Math.PI / 4; Stroke(ink, 340 - (float)Math.Cos(q) * 80, 170 - (float)Math.Sin(q) * 80, 340 + (float)Math.Cos(q) * 80, 170 + (float)Math.Sin(q) * 80); } break;
                        default: // la mère et l'enfant
                            Person(ink, 210, 70, 1.15f); Person(ink, 285, 165, 0.6f); Ring(ink, 90, 70, 34); Stroke(ink, 30, 280, 450, 280); break;
                    }
                }
                using (var p = new Pen(C(0xf4ead2, 40), 1.2f))
                    for (int i = 0; i < 90; i++) { float x = rnd.Next(480), y = rnd.Next(320); g.DrawLine(p, x, y, x + 18, y - 10); }
            }
            return bmp;
        }

        static void Stroke(Pen p, float x0, float y0, float x1, float y1)
        {
            for (int i = 0; i < 2; i++)
                g.DrawBezier(p, x0 + J(3), y0 + J(3), x0 + (x1 - x0) / 3 + J(6), y0 + (y1 - y0) / 3 + J(6),
                    x0 + (x1 - x0) * 2 / 3 + J(6), y0 + (y1 - y0) * 2 / 3 + J(6), x1 + J(3), y1 + J(3));
        }
        static void Box(Pen p, float x, float y, float w, float h) { Stroke(p, x, y, x + w, y); Stroke(p, x + w, y, x + w, y + h); Stroke(p, x + w, y + h, x, y + h); Stroke(p, x, y + h, x, y); }
        static void Ring(Pen p, float x, float y, float r) { for (int i = 0; i < 2; i++) g.DrawEllipse(p, x - r + J(3), y - r + J(3), r * 2 + J(4), r * 2 + J(4)); }
        static void Person(Pen p, float x, float y, float s)
        {
            Ring(p, x, y, 24 * s);
            Stroke(p, x, y + 24 * s, x - 28 * s, y + 120 * s); Stroke(p, x, y + 24 * s, x + 28 * s, y + 120 * s); Stroke(p, x - 28 * s, y + 120 * s, x + 28 * s, y + 120 * s);
            Stroke(p, x - 12 * s, y + 120 * s, x - 14 * s, y + 165 * s); Stroke(p, x + 12 * s, y + 120 * s, x + 14 * s, y + 165 * s);
        }
        static void Star(Pen p, float x, float y, float r)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI * 4 / 5, b = a + Math.PI * 4 / 5;
                Stroke(p, x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r, x + (float)Math.Cos(b) * r, y + (float)Math.Sin(b) * r);
            }
        }
    }
}
