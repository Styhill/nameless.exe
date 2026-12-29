// Les écrans de la voiture (téléphone, tableau de bord) et les vitres avec leurs reflets.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Nameless
{
    static class CarScreens
    {
        static Tex lockScreen, notification, map;

        static Bitmap Canvas(int w, int h, out Graphics g)
        {
            var b = new Bitmap(w, h);
            g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            return b;
        }

        static Color C(int rgb, int a = 255) { return Color.FromArgb(a, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        static void Text(Graphics g, string s, float x, float y, int px, Color c, bool centre = false, FontStyle style = FontStyle.Regular, string font = "Segoe UI")
        {
            using (var f = new Font(font, px, style, GraphicsUnit.Pixel))
            using (var br = new SolidBrush(c))
            {
                var fmt = new StringFormat();
                if (centre) fmt.Alignment = StringAlignment.Center;
                g.DrawString(s, f, br, x, y, fmt);
            }
        }

        static void Round(Graphics g, Color c, float x, float y, float w, float h, float r)
        {
            using (var p = new GraphicsPath())
            using (var br = new SolidBrush(c))
            {
                p.AddArc(x, y, r, r, 180, 90); p.AddArc(x + w - r, y, r, r, 270, 90);
                p.AddArc(x + w - r, y + h - r, r, r, 0, 90); p.AddArc(x, y + h - r, r, r, 90, 90);
                p.CloseFigure();
                g.FillPath(br, p);
            }
        }

        static Tex Phone(bool notify)
        {
            Graphics g;
            using (var b = Canvas(360, 640, out g))
            using (g)
            {
                using (var sky = new LinearGradientBrush(new Rectangle(0, 0, 360, 640), C(0x1a2250), C(0x7a4a6a), 90f)) g.FillRectangle(sky, 0, 0, 360, 640);
                // fond d'écran : le phare, dessiné à la main
                using (var dark = new SolidBrush(C(0x0e1026))) { g.FillEllipse(dark, -60, 540, 480, 180); g.FillPolygon(dark, new[] { new Point(230, 560), new Point(248, 380), new Point(274, 380), new Point(292, 560) }); }
                using (var red = new SolidBrush(C(0xb8434f))) { g.FillRectangle(red, 243, 430, 36, 30); g.FillRectangle(red, 238, 495, 46, 32); }
                using (var lamp = new SolidBrush(C(0xffe27a))) g.FillRectangle(lamp, 251, 358, 20, 24);
                using (var beam = new SolidBrush(C(0xffe9a0, 50))) g.FillPolygon(beam, new[] { new Point(261, 368), new Point(0, 300), new Point(0, 420) });
                // barre d'état
                Text(g, "Bouygalet  4G", 20, 14, 18, Color.White);
                using (var w = new SolidBrush(Color.White)) for (int i = 0; i < 4; i++) g.FillRectangle(w, 250 + i * 9, 30 - i * 4, 6, 6 + i * 4);
                using (var p = new Pen(Color.White, 2)) g.DrawRectangle(p, 302, 18, 34, 16);
                using (var w = new SolidBrush(C(0xee6c5b))) g.FillRectangle(w, 305, 21, 9, 11);
                Text(g, "02:31", 180, 60, 96, Color.White, true, FontStyle.Regular, "Segoe UI Light");
                Text(g, "dimanche 27 décembre", 180, 172, 24, Color.White, true);
                if (notify)
                {
                    Round(g, C(0xf4f2fa, 238), 16, 222, 328, 128, 34);
                    Round(g, C(0x34c759), 32, 240, 40, 40, 14);
                    Round(g, Color.White, 41, 251, 22, 15, 8);
                    Text(g, "MESSAGES", 82, 246, 18, C(0x55566a));
                    Text(g, "maintenant", 228, 246, 18, C(0x8a8b9a));
                    Text(g, "M…", 32, 282, 24, C(0x14101c), false, FontStyle.Bold);
                    Text(g, "Reviens.", 32, 312, 26, C(0x14101c));
                }
                Round(g, C(0xffffff, 190), 118, 616, 124, 6, 5);
                return new Tex(b);
            }
        }

        static Tex Map()
        {
            Graphics g;
            using (var b = Canvas(512, 1024, out g))
            using (g)
            {
                g.Clear(C(0x131b2e));
                var r = new Random(9);
                using (var block = new SolidBrush(C(0x1b2740)))
                    for (int i = 0; i < 60; i++) g.FillRectangle(block, r.Next(512), r.Next(1024), 30 + r.Next(70), 30 + r.Next(60));
                using (var sea = new SolidBrush(C(0x0f3a5c))) g.FillPolygon(sea, new[] { new Point(430, 0), new Point(512, 0), new Point(512, 1024), new Point(400, 1024), new Point(450, 700), new Point(390, 420) });
                using (var minor = new Pen(C(0x34466a), 8))
                    for (int y = 80; y < 1024; y += 150) g.DrawBezier(minor, 0, y, 140, y - 40, 300, y + 50, 420, y + 10);
                var road = new[] { new Point(256, 1024), new Point(300, 850), new Point(215, 640), new Point(285, 420), new Point(240, 200), new Point(256, 0) };
                using (var edge = new Pen(C(0x6a7ba8), 40)) g.DrawCurve(edge, road, 0.45f);
                using (var route = new Pen(C(0x35a7ff), 22)) g.DrawCurve(route, road, 0.45f);
                return new Tex(b);
            }
        }

        static Tex dash;
        static Tex Dash()
        {
            Graphics g;
            using (var b = Canvas(640, 360, out g))
            using (g)
            {
                g.Clear(Color.Transparent);
                Round(g, C(0x0b1020, 232), 12, 12, 300, 92, 24);
                Text(g, "↑ 1,2 km", 32, 20, 40, Color.White, false, FontStyle.Bold);
                Text(g, "D 786 · Port-Lanoë", 32, 70, 22, C(0x9fc8ff));
                Round(g, C(0x0b1020, 232), 330, 12, 298, 92, 24);
                Text(g, "02:43", 352, 20, 40, C(0x7ff0a0), false, FontStyle.Bold);
                Text(g, "arrivée · 11 km", 352, 70, 22, Color.White);
                Round(g, C(0x0b1020, 240), 0, 262, 640, 98, 2);
                Text(g, "FM 98.4", 24, 272, 34, C(0xffc86a), false, FontStyle.Bold);
                Text(g, "France Littoral — la nuit", 24, 316, 24, Color.White);
                Text(g, "⏮   ⏸   ⏭", 440, 290, 36, Color.White, false, FontStyle.Regular, "Segoe UI Symbol");
                Round(g, Color.White, 290, 180, 60, 60, 58);
                using (var br = new SolidBrush(C(0x1668d8))) g.FillPolygon(br, new[] { new Point(320, 188), new Point(340, 228), new Point(320, 218), new Point(300, 228) });
                return new Tex(b);
            }
        }

        static void Quad(Tex t, float x, float y, float z, float w, float h, float v0, float v1, float yaw)
        {
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            GL.glRotatef(yaw, 0, 1, 0);
            GL.glEnable(GL.TEXTURE_2D);
            GL.glBindTexture(GL.TEXTURE_2D, t.Id);
            GL.glColor4f(1, 1, 1, 1);
            GL.glBegin(GL.QUADS);
            GL.glTexCoord2f(0, v0); GL.glVertex3f(-w / 2, h / 2, 0);
            GL.glTexCoord2f(0, v1); GL.glVertex3f(-w / 2, -h / 2, 0);
            GL.glTexCoord2f(1, v1); GL.glVertex3f(w / 2, -h / 2, 0);
            GL.glTexCoord2f(1, v0); GL.glVertex3f(w / 2, h / 2, 0);
            GL.glEnd();
            GL.glDisable(GL.TEXTURE_2D);
            GL.glPopMatrix();
        }

        // repère de la voiture ; "buzz" : le téléphone vient de recevoir le message
        public static void Draw(float time, bool notify, bool buzz)
        {
            if (lockScreen == null) { lockScreen = Phone(false); notification = Phone(true); map = Map(); dash = Dash(); }
            float shake = buzz ? (float)Math.Sin(time * 90) * 0.004f : 0;
            Quad(notify ? notification : lockScreen, 0.524f + shake, 1.17f, -0.53f, 0.17f, 0.302f, 0, 1, -12);
            float v = 1 - (time * 0.06f) % 0.7f - 0.3f;
            Quad(map, 0.2525f, 0.9f, -0.539f, 0.42f, 0.236f, v, v + 0.3f, -6);
            Quad(dash, 0.2527f, 0.9f, -0.537f, 0.42f, 0.236f, 0, 1, -6);
        }
    }

    static class Glass
    {
        static void Pane(float[] a, float[] b, float[] c, float[] d, Col tint)
        {
            Gfx.Color(tint);
            GL.glBegin(GL.QUADS);
            GL.glVertex3f(a[0], a[1], a[2]); GL.glVertex3f(b[0], b[1], b[2]); GL.glVertex3f(c[0], c[1], c[2]); GL.glVertex3f(d[0], d[1], d[2]);
            GL.glEnd();
        }

        static float[] Mix(float[] a, float[] b, float t) { return new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, a[2] + (b[2] - a[2]) * t }; }

        // reflet oblique sur une vitre a(bas-gauche) b(bas-droit) c(haut-droit) d(haut-gauche)
        static void Streak(float[] a, float[] b, float[] c, float[] d, float at, float width, float alpha)
        {
            if (at < -0.3f || at > 1) return;
            float l = Math.Max(0, at), r = Math.Min(1, at + width);
            float l2 = Math.Max(0, Math.Min(1, at + 0.28f)), r2 = Math.Max(0, Math.Min(1, at + 0.28f + width));
            GL.glBegin(GL.QUADS);
            Gfx.Color(new Col(0.75f, 0.85f, 1f, alpha));
            var p = Mix(a, b, l); var q = Mix(a, b, Math.Max(l, r));
            GL.glVertex3f(p[0], p[1], p[2]); GL.glVertex3f(q[0], q[1], q[2]);
            Gfx.Color(new Col(0.75f, 0.85f, 1f, alpha * 0.25f));
            p = Mix(d, c, r2); q = Mix(d, c, l2);
            GL.glVertex3f(p[0], p[1], p[2]); GL.glVertex3f(q[0], q[1], q[2]);
            GL.glEnd();
        }

        static float[] V(float x, float y, float z) { return new[] { x, y, z }; }

        static void Window(float[] a, float[] b, float[] c, float[] d, float tint, float shift, bool broken)
        {
            Pane(a, b, c, d, new Col(0.28f, 0.45f, 0.65f, tint));
            Streak(a, b, c, d, shift, 0.09f, 0.16f);
            Streak(a, b, c, d, shift + 0.16f, 0.035f, 0.11f);
            Pane(Mix(a, d, 0.72f), Mix(b, c, 0.72f), c, d, new Col(0.5f, 0.6f, 0.95f, tint * 0.45f)); // le ciel qui s'y mire
            if (!broken) return;
            var centre = Mix(Mix(a, b, 0.35f), Mix(d, c, 0.35f), 0.5f);
            Gfx.Color(new Col(0.85f, 0.95f, 1f, 0.8f));
            GL.glBegin(GL.LINES);
            for (int i = 0; i < 16; i++)
            {
                var edge = i < 4 ? Mix(a, b, i / 4f) : (i < 8 ? Mix(b, c, (i - 4) / 4f) : (i < 12 ? Mix(c, d, (i - 8) / 4f) : Mix(d, a, (i - 12) / 4f)));
                var end = Mix(centre, edge, 0.55f + (i % 3) * 0.2f);
                GL.glVertex3f(centre[0], centre[1], centre[2]); GL.glVertex3f(end[0], end[1], end[2]);
            }
            GL.glEnd();
        }

        // vitres de la carrosserie, dans le repère de la voiture ; les reflets glissent avec la route
        public static void Exterior(float travel, bool wreck)
        {
            float shift = (travel * 0.07f) % 1.3f - 0.3f;
            Window(V(-0.82f, 0.9f, -0.72f), V(0.82f, 0.9f, -0.72f), V(0.8f, 1.34f, -0.36f), V(-0.8f, 1.34f, -0.36f), 0.26f, shift, wreck);
            Window(V(0.8f, 0.9f, 1.42f), V(-0.8f, 0.9f, 1.42f), V(-0.79f, 1.34f, 1.28f), V(0.79f, 1.34f, 1.28f), 0.3f, shift, false);
            foreach (int s in new[] { -1, 1 })
            {
                Window(V(s * 0.845f, 0.9f, -0.68f), V(s * 0.845f, 0.9f, 0.4f), V(s * 0.825f, 1.33f, 0.4f), V(s * 0.825f, 1.33f, -0.33f), 0.24f, shift + 0.2f * s, false);
                Window(V(s * 0.845f, 0.9f, 0.46f), V(s * 0.845f, 0.9f, 1.38f), V(s * 0.825f, 1.33f, 1.24f), V(s * 0.825f, 1.33f, 0.46f), 0.24f, shift + 0.45f, false);
            }
        }

        // pare-brise et vitres vus de l'intérieur
        public static void Interior(float time, float oncoming)
        {
            var bl = V(-0.93f, 1.0f, -1.12f); var br = V(0.93f, 1.0f, -1.12f);
            var tr = V(0.85f, 1.9f, -0.62f); var tl = V(-0.85f, 1.9f, -0.62f);
            Pane(bl, br, tr, tl, new Col(0.35f, 0.5f, 0.8f, 0.055f));
            Streak(bl, br, tr, tl, 0.08f, 0.1f, 0.055f);
            Streak(bl, br, tr, tl, 0.6f, 0.04f, 0.04f);
            Pane(bl, br, Mix(br, tr, 0.16f), Mix(bl, tl, 0.16f), new Col(0.6f, 0.4f, 0.5f, 0.09f)); // reflet de la planche de bord
            float pass = (time * 0.55f) % 1.8f - 0.4f;                                              // éclats des lampadaires
            Streak(bl, br, tr, tl, pass, 0.16f, 0.07f);
            if (oncoming > 0.05f) // les phares d'en face embrasent le verre et l'eau
            {
                Pane(bl, br, tr, tl, new Col(1f, 0.93f, 0.75f, oncoming * 0.12f));
                Streak(bl, br, tr, tl, 0.2f, 0.22f, oncoming * 0.2f);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var a = V(s * 0.97f, 1.02f, -1.05f); var b = V(s * 0.97f, 1.02f, 0.5f);
                var c = V(s * 0.9f, 1.85f, 0.5f); var d = V(s * 0.88f, 1.85f, -0.6f);
                Window(a, b, c, d, 0.07f, (time * 0.3f) % 1.3f - 0.3f, false);
            }
        }
    }
}
