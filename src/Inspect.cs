// Prise en main d'un objet : il monte devant les yeux, tenu à deux mains, et se tourne dans tous les sens.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Nameless
{
    class Inspect : Screen
    {
        public Action Done;
        public string Kind { get { return kind; } }
        readonly string kind;
        readonly int number;
        string title, about, verso;
        Tex front, back;
        float width = 0.3f, height = 0.2f, depth = 0.004f;
        float yaw = -35, pitch = 8, goalYaw, goalPitch, spin, leaving = -1;
        float lastX, lastY;
        bool dragging;

        public Inspect(Game g, string kind, int number = 0) : base(g)
        {
            this.kind = kind; this.number = number;
            CanCancel = false;
            Build();
            Hands.Inspecting = this;
            Audio.Play("clic");
        }

        // ------------------------------------------------------------ faces dessinées
        static Color C(int rgb, int a = 255) { return Color.FromArgb(a, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        static Tex Face(int w, int h, int paper, Action<Graphics> draw)
        {
            using (var b = new Bitmap(w, h))
            using (var gr = Graphics.FromImage(b))
            {
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                gr.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                gr.Clear(C(paper));
                var r = new Random(w + h + paper);
                for (int i = 0; i < w * h / 90; i++) // grain du papier
                    using (var br = new SolidBrush(C(r.Next(2) == 0 ? 0 : 0xffffff, 10 + r.Next(16))))
                        gr.FillRectangle(br, r.Next(w), r.Next(h), 2, 2);
                draw(gr);
                return new Tex(b);
            }
        }

        static void Write(Graphics gr, string s, float x, float y, int px, int color, string font = "Segoe Print", bool centre = false, float wrap = 0, FontStyle style = FontStyle.Regular)
        {
            using (var f = new Font(font, px, style, GraphicsUnit.Pixel))
            using (var br = new SolidBrush(C(color)))
            {
                var fmt = new StringFormat();
                if (centre) fmt.Alignment = StringAlignment.Center;
                s = Gender.T(s);
                if (wrap > 0) gr.DrawString(s, f, br, new RectangleF(centre ? x - wrap / 2 : x, y, wrap, 1000), fmt);
                else gr.DrawString(s, f, br, x, y, fmt);
            }
        }

        static void Line(Graphics gr, int color, float thick, params float[] p)
        {
            using (var pen = new Pen(C(color), thick))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                for (int i = 0; i + 3 < p.Length; i += 2) gr.DrawLine(pen, p[i], p[i + 1], p[i + 2], p[i + 3]);
            }
        }

        static void Fill(Graphics gr, int color, float x, float y, float w, float h, int a = 255)
        {
            using (var br = new SolidBrush(C(color, a))) gr.FillRectangle(br, x, y, w, h);
        }

        static void Disc(Graphics gr, int color, float x, float y, float r, int a = 255)
        {
            using (var br = new SolidBrush(C(color, a))) gr.FillEllipse(br, x - r, y - r, r * 2, r * 2);
        }

        static void Lighthouse(Graphics gr, float x, float y, float s, int ink)
        {
            Line(gr, ink, 4, x - 34 * s, y, x - 20 * s, y - 130 * s, x + 20 * s, y - 130 * s, x + 34 * s, y, x - 34 * s, y);
            for (int i = 1; i < 4; i++) Line(gr, 0xb8434f, 10 * s, x - (31 - i * 3) * s, y - i * 32 * s, x + (31 - i * 3) * s, y - i * 32 * s);
            Fill(gr, 0xf2c14e, x - 14 * s, y - 156 * s, 28 * s, 24 * s);
            Line(gr, ink, 4, x - 20 * s, y - 156 * s, x, y - 176 * s, x + 20 * s, y - 156 * s);
            for (int i = -1; i <= 1; i += 2) { Line(gr, 0xf2c14e, 3, x + i * 22 * s, y - 146 * s, x + i * 90 * s, y - 168 * s); Line(gr, 0xf2c14e, 3, x + i * 22 * s, y - 140 * s, x + i * 90 * s, y - 126 * s); }
            Line(gr, 0x2f6a9a, 4, x - 110 * s, y + 14 * s, x - 60 * s, y + 6 * s, x - 10 * s, y + 16 * s, x + 50 * s, y + 6 * s, x + 110 * s, y + 14 * s);
        }

        void Build()
        {
            switch (kind)
            {
                case "telephone":
                    title = "Mon téléphone"; about = "L'écran est fendu. Un seul message : « Reviens. »"; verso = "Au dos, un autocollant de phare, usé par les poches.";
                    width = 0.135f; height = 0.265f; depth = 0.018f;
                    front = Face(300, 600, 0x101528, gr =>
                    {
                        Fill(gr, 0x2a3060, 14, 14, 272, 572);
                        Write(gr, "02:47", 150, 60, 72, 0xffffff, "Segoe UI Light", true);
                        Write(gr, "dimanche 27 décembre", 150, 150, 20, 0xd8d4ee, "Segoe UI", true);
                        Fill(gr, 0xf4f2fa, 30, 210, 240, 100);
                        Write(gr, "M…", 46, 222, 26, 0x14101c, "Segoe UI", false, 0, FontStyle.Bold);
                        Write(gr, "Reviens.", 46, 260, 28, 0x14101c, "Segoe UI");
                        Disc(gr, 0xee6c5b, 252, 40, 9);
                        Line(gr, 0xeaf4ff, 2.5f, 196, 0, 170, 120, 214, 200, 150, 330, 182, 470, 140, 600);
                        Line(gr, 0xeaf4ff, 1.5f, 170, 120, 60, 170, 0, 160); Line(gr, 0xeaf4ff, 1.5f, 214, 200, 300, 236); Line(gr, 0xeaf4ff, 1.5f, 150, 330, 40, 420, 0, 470);
                    });
                    back = Face(300, 600, 0x1c2438, gr =>
                    {
                        Disc(gr, 0x05070d, 66, 66, 30); Disc(gr, 0x3a5a8a, 66, 66, 14); Disc(gr, 0xffffff, 60, 60, 4);
                        Disc(gr, 0xf4ead2, 150, 330, 96);
                        Lighthouse(gr, 150, 390, 0.7f, 0x23345a);
                    });
                    break;
                case "billet":
                    title = "Un billet de train"; about = "Port-Lanoë → Paris, aller simple."; verso = "Au dos, un phare dessiné à la hâte.";
                    width = 0.34f; height = 0.16f;
                    front = Face(680, 320, 0xe8dcb8, gr =>
                    {
                        Fill(gr, 0x2f5a6a, 0, 0, 680, 70);
                        Write(gr, "CHEMINS DE FER DU LITTORAL", 30, 16, 30, 0xf4ead2, "Segoe UI", false, 0, FontStyle.Bold);
                        Write(gr, "PORT-LANOË  →  PARIS", 30, 92, 46, 0x22182c, "Georgia", false, 0, FontStyle.Bold);
                        Write(gr, "Aller simple · 1 voyageur · 2e classe", 30, 164, 26, 0x4a3a4a, "Georgia");
                        Write(gr, "Départ : quarante minutes avant minuit moins le quart", 30, 204, 24, 0x4a3a4a, "Georgia");
                        for (int i = 0; i < 46; i++) Fill(gr, 0x22182c, 30 + i * 9, 252, i % 3 == 0 ? 5 : 2, 46);
                        for (int i = 0; i < 16; i++) Disc(gr, 0x1a1424, 560, 12 + i * 20, 4);
                        Disc(gr, 0x1a1424, 620, 250, 17);
                    });
                    back = Face(680, 320, 0xdcd0ac, gr => { Lighthouse(gr, 340, 270, 1.2f, 0x2a3a6a); Write(gr, "pour ne pas oublier", 30, 20, 30, 0x2a3a6a); });
                    break;
                case "fiche":
                    title = "Ma fiche médicale"; about = "L'heure de l'appel et celle de l'admission ne sont pas les mêmes."; verso = "Des dessins au dos : des phares, encore des phares.";
                    width = 0.24f; height = 0.32f;
                    front = Face(480, 640, 0xf0eee6, gr =>
                    {
                        Fill(gr, 0x3a7a90, 0, 0, 480, 90);
                        Write(gr, "HÔPITAL SAINT-AUBIN", 240, 26, 32, 0xffffff, "Segoe UI", true, 0, FontStyle.Bold);
                        string[] k = { "Chambre", "Nom", "Appel au 112", "Admission", "Observation" };
                        string[] v = { "217", "", "02h47", "03h17", "Amnésie" };
                        for (int i = 0; i < 5; i++)
                        {
                            Write(gr, k[i], 36, 128 + i * 74, 26, 0x55607a, "Segoe UI");
                            Write(gr, v[i], 260, 122 + i * 74, 34, 0x14304a);
                            Line(gr, 0xb8c4d0, 2, 36, 180 + i * 74, 444, 180 + i * 74);
                        }
                        Write(gr, "Dessine sur les draps en dormant.", 36, 520, 28, 0x8a2a3a, "Segoe Print", false, 400);
                    });
                    back = Face(480, 640, 0xe8e6de, gr => { Lighthouse(gr, 150, 260, 0.9f, 0x3a3a50); Lighthouse(gr, 330, 430, 1.1f, 0x3a3a50); Lighthouse(gr, 170, 590, 0.6f, 0x3a3a50); });
                    break;
                case "cle":
                    title = "Le porte-clés bateau"; about = "Une clé de voiture, et une minuscule clé qui n'ouvre rien d'ici."; verso = "Gravé sous la coque, tout petit : L'É…";
                    width = 0.28f; height = 0.14f; depth = 0.05f;
                    break;
                case "lettre":
                    title = "La lettre de maman"; about = "« Je laisse la lumière. »"; verso = "Au dos de l'enveloppe, l'adresse de la maison du port.";
                    width = 0.24f; height = 0.3f;
                    front = Face(480, 600, 0xf2ecd8, gr =>
                    {
                        for (int i = 0; i < 12; i++) Line(gr, 0xb8c0d8, 1.5f, 40, 100 + i * 40, 440, 100 + i * 40);
                        Write(gr, "Mon grand.", 44, 40, 38, 0x22345a);
                        Write(gr, "Je ne sais pas si ce numéro est encore le tien. Je ne te demande pas d'avoir réussi.\n\nReviens. Je laisse la lumière.", 44, 112, 32, 0x22345a, "Segoe Print", false, 392);
                        Write(gr, "Maman.", 310, 520, 40, 0x22345a);
                    });
                    back = Face(480, 600, 0xd8cca8, gr =>
                    {
                        Line(gr, 0x9a8a68, 3, 0, 0, 240, 250, 480, 0); Line(gr, 0x9a8a68, 3, 0, 600, 190, 320); Line(gr, 0x9a8a68, 3, 480, 600, 290, 320);
                        Disc(gr, 0x9a2f3a, 240, 260, 40); Lighthouse(gr, 240, 285, 0.25f, 0x5a1a24);
                        Write(gr, "La maison en haut\ndu chemin du phare\nPort-Lanoë", 240, 390, 28, 0x3a2a3a, "Segoe Print", true);
                    });
                    break;
                case "carte":
                {
                    string[] starts = { "Chère Maman,", "Chère Maman,\nIci tout va", "Chère Maman,\nJ'ai un logement très", "Chère Maman,\nLes toits sont", "Chère Maman,\nJe vais bientôt", "Chère Maman,\nPardon de", "Chère Maman,\nTu me" };
                    int n = number % starts.Length;
                    title = "Carte jamais envoyée n° " + (n + 1); about = "Commencée, jamais finie."; verso = "La carte montre toujours la mer.";
                    width = 0.33f; height = 0.22f;
                    front = Face(660, 440, 0xf0e8d0, gr =>
                    {
                        Line(gr, 0x8a8798, 3, 360, 30, 360, 410);
                        Write(gr, starts[n], 30, 60, 34, 0x24305a, "Segoe Print", false, 320);
                        Fill(gr, 0xb8434f, 560, 34, 66, 80); Lighthouse(gr, 593, 106, 0.32f, 0xf4ead2);
                        for (int i = 0; i < 3; i++) Line(gr, 0x9a97a8, 2, 390, 220 + i * 56, 620, 220 + i * 56);
                        Write(gr, "Mme …", 400, 186, 26, 0x24305a);
                    });
                    back = Face(660, 440, 0x2a3a6a, gr =>
                    {
                        Fill(gr, 0x1c2a50, 0, 300, 660, 140);
                        Disc(gr, 0xf4ead2, 110 + n * 60, 90, 36);
                        var r = new Random(n);
                        for (int i = 0; i < 70; i++) Disc(gr, 0xffffff, r.Next(660), r.Next(260), 2, 170);
                        Lighthouse(gr, 450 - n * 30, 300, 1.2f, 0x0c1230);
                        Write(gr, "Souvenir de Port-Lanoë", 30, 380, 34, 0xf4ead2);
                    });
                    break;
                }
                case "page":
                {
                    string[] log = {
                        "3 déc. — Mer calme. Le petit a voulu tenir la barre. Je l'ai laissé.",
                        "9 déc. — Il dessine le phare sur mes cartes marines. Toutes. Je ne dis rien.",
                        "14 déc. — Gazole, filets, soupe. La lampe de la maison se voit depuis les Roches.",
                        "18 déc. — Il a mis mon ciré. Il traîne par terre. Sa mère a ri.",
                        "20 déc. — Gros temps annoncé. Je sortirai tôt, je rentrerai tôt.",
                        "21 déc. — Le baromètre tombe. Dire au petit que la lumière, ça se garde." };
                    int n = number % log.Length;
                    title = "Page du journal de bord"; about = "Une écriture large, penchée par le roulis."; verso = "L'eau de mer a laissé des auréoles.";
                    width = 0.24f; height = 0.31f;
                    front = Face(480, 620, 0xe6dcc0, gr =>
                    {
                        Line(gr, 0xc87878, 2, 70, 0, 70, 620);
                        for (int i = 0; i < 13; i++) Line(gr, 0xa8b0c4, 1.5f, 0, 110 + i * 40, 480, 110 + i * 40);
                        Write(gr, "L'ÉTOILE — journal", 90, 36, 30, 0x2a2440, "Georgia", false, 0, FontStyle.Bold);
                        Write(gr, log[n], 90, 124, 30, 0x22345a, "Segoe Print", false, 360);
                        Write(gr, "p. " + (n + 11), 390, 570, 24, 0x6a6478, "Georgia");
                    });
                    back = Face(480, 620, 0xded2b2, gr =>
                    {
                        var r = new Random(n + 3);
                        for (int i = 0; i < 7; i++)
                        {
                            float x = r.Next(480), y = r.Next(620), rad = 30 + r.Next(70);
                            Disc(gr, 0x8a7a5a, x, y, rad, 30);
                            using (var pen = new Pen(C(0x8a7048, 90), 3)) gr.DrawEllipse(pen, x - rad, y - rad, rad * 2, rad * 2);
                        }
                    });
                    break;
                }
                case "crayon":
                {
                    string[] names = { "bleu outremer", "rouge carmin", "vert sapin", "jaune de lampe", "violet", "bleu de mer" };
                    title = "Un crayon " + names[number % 6]; about = "Mâchonné au bout. C'était donc le mien."; verso = "Une étiquette à moitié décollée.";
                    width = 0.34f; height = 0.035f; depth = 0.03f;
                    front = Face(512, 48, 0xf0e8d0, gr => Write(gr, "CM2 · à moi, pas touche", 256, 4, 28, 0x24305a, "Segoe Print", true));
                    break;
                }
                default: // sucre
                    title = "Un morceau de sucre"; about = "M. Dupuis y tient beaucoup."; verso = "Il colle un peu aux doigts.";
                    width = 0.14f; height = 0.092f; depth = 0.09f;
                    break;
            }
        }

        // ------------------------------------------------------------ geste et commandes
        float Raise
        {
            get
            {
                float k = Math.Min(1, Age / 0.65f);
                k = 1 - (1 - k) * (1 - k) * (1 - k);
                if (leaving >= 0) k *= Math.Max(0, 1 - leaving / 0.32f);
                return k;
            }
        }

        float flipT = -1, flipFrom; // le geste de retournement, de 0 à 1
        const float FlipTime = 1.7f;

        static float Smooth(float v) { v = Math.Max(0, Math.Min(1, v)); return v * v * v * (v * (v * 6 - 15) + 10); }
        static V3 Turn(V3 v, float a) { float c = (float)Math.Cos(a), s = (float)Math.Sin(a); return new V3(v.X * c + v.Z * s, v.Y, -v.X * s + v.Z * c); }

        void Flip() { if (flipT >= 0 || leaving >= 0) return; flipT = 0; flipFrom = 180 * (float)Math.Round(goalYaw / 180); goalYaw = yaw = flipFrom; goalPitch = pitch = 0; Audio.Play("clic"); }
        // entre les deux mains, l'objet ne s'incline que de ce que les poignets permettent
        void Tip(float amount) { if (flipT >= 0) return; float face = 180 * (float)Math.Round(goalYaw / 180); goalYaw = Math.Max(face - 32, Math.Min(face + 32, goalYaw + amount)); }
        void Leave() { if (leaving < 0 && Age > 0.35f) { leaving = 0; Audio.Play("clic"); } }

        public override void Update(float dt)
        {
            base.Update(dt);
            #if GODOT
            bool down = Godot.Input.IsMouseButtonPressed(Godot.MouseButton.Left) && !g.Testing;
#else
            bool down = (Control.MouseButtons & MouseButtons.Left) != 0 && !g.Testing;
#endif
            if (down && dragging)
            {
                Tip((Ui.MouseX - lastX) * 0.45f);
                goalPitch = Math.Max(-28, Math.Min(28, goalPitch + (Ui.MouseY - lastY) * 0.35f));
            }
            dragging = down; lastX = Ui.MouseX; lastY = Ui.MouseY;
            if (flipT >= 0) // l'objet suit le geste, pas l'inverse
            {
                flipT += dt / FlipTime;
                goalYaw = flipFrom + 180 * Smooth((flipT - 0.3f) / 0.4f);
                yaw = goalYaw;
                if (flipT >= 1) { flipT = -1; goalYaw = yaw = flipFrom + 180; }
            }
            yaw += (goalYaw - yaw) * Math.Min(1, dt * 7);
            pitch += (goalPitch - pitch) * Math.Min(1, dt * 7);
            spin += dt;
            if (leaving >= 0)
            {
                leaving += dt;
                if (leaving > 0.32f) Close();
            }
        }

        void Close()
        {
            Hands.Inspecting = null;
            if (front != null) front.Free();
            if (back != null) back.Free();
            front = back = null;
            g.Pop(this);
            if (Done != null) Done();
        }

        public override void Key(Keys k)
        {
            if (k == Keys.E || k == Keys.Enter || k == Keys.Escape) Leave();
            else if (k == Keys.Space || k == Keys.R) Flip();
            else if (k == Keys.Left || k == Keys.Q || k == Keys.A) Tip(-16);
            else if (k == Keys.Right || k == Keys.D) Tip(16);
            else if (k == Keys.Up || k == Keys.Z || k == Keys.W) goalPitch = Math.Max(-28, goalPitch - 14);
            else if (k == Keys.Down || k == Keys.S) goalPitch = Math.Min(28, goalPitch + 14);
        }

        public override void Draw()
        {
            float a = Raise;
            bool turned = Math.Cos(yaw * Math.PI / 180) < 0;
            Gfx.Print(title, 800, 40, 44, Ui.Amber.Alpha(a), 0.5f, 0, "Segoe Print", FontStyle.Bold);
            Gfx.Print(turned ? verso : about, 800, 112, 24, Ui.Cream.Alpha(a), 0.5f);
            Gfx.Print("Glisser la souris : tourner   ·   Espace : retourner   ·   E : ranger", 800, 852, 20, Ui.Cream.Alpha(0.65f * a), 0.5f);
            Ui.Button("Retourner", 190, 810, 230, 54, Flip, Ui.Teal, 0, 1, 24);
            Ui.Button("Ranger", 1410, 810, 230, 54, Leave, Ui.Amber, 0, 1, 24);
        }

        // ------------------------------------------------------------ en 3D, dans le repère de la caméra
        // l'orientation de l'objet : la même pour lui et pour les mains qui le tiennent
        static V3 Spin(V3 v, float roll, float tilt, float turn)
        {
            v = Turn(v, turn);
            float c = (float)Math.Cos(tilt), s = (float)Math.Sin(tilt);
            v = new V3(v.X, v.Y * c - v.Z * s, v.Y * s + v.Z * c);
            c = (float)Math.Cos(roll); s = (float)Math.Sin(roll);
            return new V3(v.X * c - v.Y * s, v.X * s + v.Y * c, v.Z);
        }

        class Grip { public V3 Wrist, Along, Back; public V3[] Thumb; }

        // une main sur le bord : doigts à plat contre le dos, pouce qui contourne la tranche
        Grip Side(int s, float halfW, float halfH)
        {
            float back_ = -depth / 2 - 0.023f, front_ = depth / 2 + 0.012f, ty = -Math.Min(0.05f, halfH * 0.45f);
            return new Grip
            {
                Wrist = new V3(s * (halfW * 0.86f + 0.028f), -Math.Min(0.07f, halfH * 0.7f) - 0.07f, back_),
                Along = new V3(-s * 0.42f, 0.9f, 0).Unit,
                Back = new V3(0, 0, -1),
                Thumb = new[] { new V3(s * (halfW + 0.022f), ty - 0.038f, 0), new V3(s * (halfW + 0.013f), ty - 0.014f, front_ + 0.002f), new V3(s * (halfW - 0.02f), ty, front_) }
            };
        }

        // la main droite pince le bord du bas entre le pouce et l'index, de profil ; les autres doigts
        // restent repliés sous l'objet. De là, l'avant-bras peut le retourner d'un demi-tour.
        Grip Pinch(float halfH)
        {
            float front_ = depth / 2 + 0.012f, low = -halfH;
            float z = 0.0265f - front_; // l'index passe juste derrière
            return new Grip
            {
                Wrist = new V3(0, low - 0.116f, z),
                Along = new V3(0, 1, 0),
                Back = new V3(1, 0, 0),
                Thumb = new[] { new V3(0.012f, low - 0.042f, 0.004f), new V3(0.006f, low - 0.016f, front_ + 0.003f), new V3(0, low + 0.022f, front_) }
            };
        }

        public void DrawItem(float time)
        {
            float k = Raise, drop = (1 - k) * -0.55f, float_ = (float)Math.Sin(time * 1.4f) * 0.004f;
            float p = flipT < 0 ? 0 : Math.Min(1, flipT);
            float cy = -0.018f + drop + float_ + Smooth((p - 0.1f) / 0.2f) * (1 - Smooth((p - 0.72f) / 0.2f)) * 0.04f, cz = -0.455f;
            float roll = (float)(Math.Sin(spin * 0.9f) * 2.5f * Math.PI / 180), tilt = (float)(pitch * Math.PI / 180);
            float total = (float)((yaw + Math.Sin(spin * 0.7f) * 3) * Math.PI / 180);
            // l'écart à la face la plus proche : les mains suivent ce petit mouvement, sans jamais traverser
            float lean = total - (float)(Math.PI * Math.Round(total / Math.PI));
            float halfW = Math.Max(0.035f, width * 0.5f), halfH = height * 0.5f;
            var centre = new V3(0, cy, cz);

            foreach (int s in new[] { -1, 1 })
            {
                Grip grip = Side(s, halfW, halfH);
                float turn = lean, open = 0.0f;
                var shift = new V3(0, 0, 0);
                float[] folded = null;
                if (kind == "cle")
                {
                    // un trousseau ne se pince pas : il est présenté au-dessus des paumes ouvertes, sans les toucher
                    float give = flipT < 0 ? 0 : (float)Math.Sin(Math.PI * p);
                    var palm = centre + new V3(s * (0.07f + give * 0.025f), -0.118f - give * 0.02f, 0.072f);
                    var dorsal = new V3(s * 0.3f * give, -1, 0).Unit;
                    Hands.Arm(s, palm, new V3(-s * 0.1f, 0.04f, -1).Unit, dorsal, 0.12f + 0.12f * give, null, null);
                    Gfx.Material(0);
                    continue;
                }
                if (flipT >= 0 && s < 0)
                {
                    // la main gauche s'écarte avant que l'objet tourne, et ne revient qu'après
                    float free = Smooth(p / 0.18f) * (1 - Smooth((p - 0.76f) / 0.24f));
                    shift = new V3(-0.1f, -0.06f, 0.02f) * free;
                    turn = lean * (1 - free);
                    open = 0.18f * free;
                }
                else if (flipT >= 0 && p < 0.72f)
                {
                    // elle passe sous l'objet, le pince par le bas, puis pivote avec lui
                    float go = Smooth((p - 0.04f) / 0.24f);
                    Grip low = Pinch(halfH);
                    float dip = (float)Math.Sin(Math.PI * go) * (halfH + 0.05f);
                    grip.Wrist = V3.Mix(grip.Wrist, low.Wrist, go) + new V3(0, -dip, 0);
                    grip.Along = V3.Mix(grip.Along, low.Along, go).Unit;
                    for (int i = 0; i < 3; i++) grip.Thumb[i] = V3.Mix(grip.Thumb[i], low.Thumb[i], go) + new V3(0, -dip, 0);
                    grip.Back = V3.Mix(grip.Back, low.Back, go).Unit;
                    open = 0.35f * go;
                    folded = new[] { 0, 0.7f * go, 0.7f * go, 0.65f * go };
                    turn = p < 0.29f ? lean : total - flipFrom * (float)Math.PI / 180;
                }
                else if (flipT >= 0)
                {
                    // elle se retire vers le bas, puis revient se placer sur le bord de la nouvelle face
                    if (p < 0.83f) { grip = Pinch(halfH); turn = (float)Math.PI; open = 0.35f; folded = new[] { 0, 0.7f, 0.7f, 0.65f }; shift = new V3(0, -0.3f * Smooth((p - 0.72f) / 0.11f), 0); }
                    else { shift = new V3(0, -0.3f * (1 - Smooth((p - 0.83f) / 0.17f)), 0); }
                }
                var wrist = centre + Spin(grip.Wrist, roll, tilt, turn) + shift;
                var thumb = new V3[3];
                for (int i = 0; i < 3; i++) thumb[i] = centre + Spin(grip.Thumb[i], roll, tilt, turn) + shift;
                Hands.Arm(s, wrist, Spin(grip.Along, roll, tilt, turn), Spin(grip.Back, roll, tilt, turn), open, folded, thumb);
                Gfx.Material(0);
            }


            GL.glPushMatrix();
            GL.glTranslatef(0, cy, cz);
            GL.glRotatef((float)Math.Sin(spin * 0.9f) * 2.5f, 0, 0, 1);
            GL.glRotatef(pitch, 1, 0, 0);
            GL.glRotatef(yaw + (float)Math.Sin(spin * 0.7f) * 3, 0, 1, 0);
            Solid(time);
            if (front != null && kind != "crayon") { Quad(front, depth / 2 + 0.0008f, width * (kind == "telephone" ? 0.92f : 1), height * (kind == "telephone" ? 0.94f : 1), false); }
            if (back != null) Quad(back, depth / 2 + 0.0008f, width * (kind == "telephone" ? 0.92f : 1), height * (kind == "telephone" ? 0.94f : 1), true);
            if (kind == "crayon") Quad(front, depth / 2 + 0.0015f, width * 0.55f, depth * 0.55f, false);
            GL.glPopMatrix();
        }

        void Solid(float time)
        {
            Gfx.Material(0);
            switch (kind)
            {
                case "telephone":
                    Shapes.Soft(0, 0, 0, width, height, depth, 0.006f, new Col(0x141620));
                    foreach (int s in new[] { -1, 1 }) Gfx.Box(s * (width / 2 + 0.001f), 0.04f, 0, 0.004f, 0.035f, 0.006f, new Col(0x8a90a4));
                    break;
                case "crayon":
                {
                    var wood = new Col(0xd9b890);
                    int[] colors = { 0x2f55c8, 0xc83238, 0x2f7a50, 0xf2c14e, 0x7a4ab8, 0x3a9ac8 };
                    var lead = new Col(colors[number % 6]);
                    Shapes.Rod(-0.15f, 0, 0, 0.11f, 0, 0, depth / 2, depth / 2, lead, 6);
                    Shapes.Rod(0.11f, 0, 0, 0.155f, 0, 0, depth / 2, 0.005f, wood, 12);
                    Shapes.Rod(0.152f, 0, 0, 0.17f, 0, 0, 0.0055f, 0.0008f, lead, 10);
                    Shapes.Rod(-0.17f, 0, 0, -0.15f, 0, 0, depth / 2 * 0.95f, depth / 2 * 0.95f, lead.Mul(0.6f), 6);
                    break;
                }
                case "sucre":
                {
                    Shapes.Soft(0, 0, 0, width, height, depth, 0.008f, new Col(0xd8d4cc));
                    var r = new Random(4);
                    for (int i = 0; i < 90; i++)
                    {
                        float x = (float)r.NextDouble() - 0.5f, y = (float)r.NextDouble() - 0.5f;
                        float face = i % 2 == 0 ? 0.5f : -0.5f;
                        Shapes.Ball(x * width * 0.9f, y * height * 0.9f, face * depth, 0.0028f, new Col(0xf0ece4), 6);
                        if (i % 3 == 0) Shapes.Ball(x * width * 0.9f, face * height, y * depth * 0.9f, 0.0028f, new Col(0xf0ece4), 6);
                    }
                    break;
                }
                case "cle":
                {
                    var brass = new Col(0xd9a04a); var steel = new Col(0xb8bfcc);
                    Gfx.Material(7);
                    Shapes.Ring(-0.015f, 0, 0, 0.032f, 0.0045f, steel, 0, 26);
                    // la clé de voiture et la petite clé
                    Shapes.Soft(0.04f, 0.012f, 0, 0.045f, 0.035f, 0.014f, 0.006f, new Col(0x22242f));
                    Shapes.Rod(0.06f, 0.012f, 0, 0.14f, 0.012f, 0, 0.005f, steel);
                    for (int i = 0; i < 3; i++) Gfx.Box(0.09f + i * 0.018f, 0.004f, 0, 0.008f, 0.012f, 0.004f, steel);
                    Shapes.Ring(0.02f, -0.035f, 0, 0.012f, 0.003f, brass, 0, 16);
                    Shapes.Rod(0.031f, -0.038f, 0, 0.075f, -0.05f, 0, 0.0028f, brass);
                    Gfx.Box(0.07f, -0.056f, 0, 0.007f, 0.012f, 0.003f, brass);
                    Shapes.Rod(-0.047f, 0, 0, -0.07f, -0.006f, 0, 0.002f, steel);
                    // le petit bateau de bois
                    Gfx.Material(1);
                    var hull = new Col(0x8a5a3c);
                    Shapes.Soft(-0.105f, -0.024f, 0, 0.066f, 0.024f, 0.028f, 0.008f, hull);
                    Shapes.Rod(-0.076f, -0.022f, 0, -0.048f, -0.012f, 0, 0.012f, 0.001f, hull, 8);            // étrave
                    Shapes.Soft(-0.136f, -0.02f, 0, 0.016f, 0.03f, 0.028f, 0.006f, hull.Mul(0.8f));           // poupe
                    Gfx.Box(-0.105f, -0.012f, 0, 0.07f, 0.004f, 0.031f, new Col(0xb8434f));
                    Shapes.Rod(-0.105f, -0.012f, 0, -0.105f, 0.055f, 0, 0.0028f, new Col(0x6a4430));
                    Gfx.Material(8);
                    for (int i = 0; i < 6; i++) Gfx.Box(-0.091f - i * 0.0015f, 0.006f + i * 0.007f, 0, 0.026f - i * 0.004f, 0.0072f, 0.0015f, new Col(0xb8ae98));
                    Gfx.Material(0);
                    break;
                }
                default: // papier : l'épaisseur, les faces dessinées sont posées dessus
                    Gfx.Box(0, 0, 0, width, height, depth, new Col(0xcfc6ac));
                    break;
            }
        }

        void Quad(Tex t, float z, float w, float h, bool behind)
        {
            GL.UseProgram(0);
            GL.glPushMatrix();
            if (behind) GL.glRotatef(180, 0, 1, 0);
            GL.glEnable(GL.TEXTURE_2D);
            GL.glBindTexture(GL.TEXTURE_2D, t.Id);
            float light = 0.8f;
            GL.glColor4f(light, light, light * 0.98f, 1);
            GL.glBegin(GL.QUADS);
            GL.glTexCoord2f(0, 0); GL.glVertex3f(-w / 2, h / 2, z);
            GL.glTexCoord2f(0, 1); GL.glVertex3f(-w / 2, -h / 2, z);
            GL.glTexCoord2f(1, 1); GL.glVertex3f(w / 2, -h / 2, z);
            GL.glTexCoord2f(1, 0); GL.glVertex3f(w / 2, h / 2, z);
            GL.glEnd();
            GL.glDisable(GL.TEXTURE_2D);
            GL.glPopMatrix();
            GL.UseProgram(Gfx.WorldProgram);
        }
    }
}
