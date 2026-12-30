// Tous les écrans : menus, mur de polaroïds, énigmes, cinématiques.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Nameless
{
    static class Ui
    {
        class Hit { public RectangleF R; public Action Do; public string Label; }
        static readonly List<Hit> hits = new List<Hit>();
        static readonly Dictionary<string, float> hover = new Dictionary<string, float>();
        public static float MouseX, MouseY, Time, Dt;

        public static readonly Col Cream = new Col(0xf6ecd2), Amber = new Col(0xf2b544), Coral = new Col(0xee6c5b),
            Teal = new Col(0x2fa39a), Night = new Col(0x141233), Plum = new Col(0x5a2a62);

        public static void Clear() { hits.Clear(); }

        public static void Area(string label, float x, float y, float w, float h, Action action)
        {
            hits.Add(new Hit { R = new RectangleF(x, y, w, h), Do = action, Label = label });
        }

        public static bool Click(float x, float y)
        {
            for (int i = hits.Count - 1; i >= 0; i--)
                if (hits[i].R.Contains(x, y)) { Audio.Play("clic"); hits[i].Do(); return true; }
            return false;
        }

        public static bool ClickLabel(string label)
        {
            foreach (var h in hits) if (h.Label == label) { h.Do(); return true; }
            return false;
        }

        public static bool Over(float x, float y, float w, float h) { return MouseX >= x && MouseX <= x + w && MouseY >= y && MouseY <= y + h; }

        // nombre pseudo-aléatoire stable entre -1 et 1 : sert au désordre
        public static float Chaos(int seed, int axis)
        {
            double v = Math.Sin(seed * 12.9898 + axis * 78.233) * 43758.5453;
            return (float)((v - Math.Floor(v)) * 2 - 1);
        }

        // Bouton avec fondu de couleur ; "disorder" (0..1) le fait dériver, pencher et tanguer.
        public static void Button(string label, float cx, float cy, float w, float h, Action action, Col accent, float disorder = 0, int seed = 1, int px = 30)
        {
            float x = cx + Chaos(seed, 0) * 190 * disorder + (float)Math.Sin(Time * 0.7 + seed) * 10 * disorder;
            float y = cy + Chaos(seed, 1) * 34 * disorder + (float)Math.Cos(Time * 0.9 + seed) * 5 * disorder;
            float angle = Chaos(seed, 2) * 11 * disorder;
            bool over = Over(x - w / 2, y - h / 2, w, h);
            float t;
            hover.TryGetValue(label, out t);
            t = Math.Max(0, Math.Min(1, t + (over ? Dt : -Dt) * 3.5f));
            hover[label] = t;
            GL.glPushMatrix();
            GL.glTranslatef(x, y, 0);
            GL.glRotatef(angle, 0, 0, 1);
            var fill = Col.Lerp(Night.Alpha(0.78f), accent.Alpha(0.95f), t);
            Gfx.Rect(-w / 2 + 6, -h / 2 + 7, w, h, new Col(0, 0, 0, 0.3f));
            Gfx.Grad(-w / 2, -h / 2, w, h, fill, Col.Lerp(fill, Plum.Alpha(0.9f), 0.35f * (1 - t)), Col.Lerp(fill, Plum.Alpha(0.9f), 0.35f * (1 - t)), fill);
            Gfx.Rect(-w / 2, -h / 2, 8 + 6 * t, h, accent);
            Gfx.Print(label, 0, -px * 0.68f, px, Col.Lerp(Cream, Night, t), 0.5f, 0, "Segoe UI", FontStyle.Bold);
            GL.glPopMatrix();
            Area(label, x - w / 2, y - h / 2, w, h, action);
        }

        // fond dont les couleurs se fondent les unes dans les autres
        public static void Fade(float alpha)
        {
            Col[] a = { Night, new Col(0x0f3b45), new Col(0x3a1f4f), new Col(0x4a1f2e) };
            Col[] b = { Plum, new Col(0x12324f), Coral.Mul(0.55f), Teal.Mul(0.5f) };
            float k = Time / 6f;
            int i = (int)k % 4, j = (i + 1) % 4;
            float t = k - (int)k; t = t * t * (3 - 2 * t);
            var top = Col.Lerp(a[i], a[j], t).Alpha(alpha);
            var bot = Col.Lerp(b[i], b[j], t).Alpha(alpha * 0.85f);
            Gfx.Grad(-Gfx.OffX / Gfx.Scale, -Gfx.OffY / Gfx.Scale, Gfx.W / Gfx.Scale, Gfx.H / Gfx.Scale, top, top, bot, bot);
        }
    }

    abstract class Screen
    {
        protected Game g;
        public float Age;
        public bool CanCancel = true;
        protected Screen(Game game) { g = game; }
        public virtual void Update(float dt) { Age += dt; }
        public abstract void Draw();
        public virtual void Key(Keys k) { if (k == Keys.Escape && CanCancel) g.Pop(this); }
        public virtual void Char(char c) { }
        protected void Title(string t, float y, Col c, int px = 52)
        {
            Gfx.Print(t, 800, y, px, c, 0.5f, 0, "Segoe Print", FontStyle.Bold);
        }
    }

    // ==================================================================== menus
    class MainMenu : Screen
    {
        public MainMenu(Game g) : base(g) { CanCancel = false; }

        public override void Draw()
        {
            float d = 1 - g.MenuMemory;
            Ui.Fade(0.62f);
            DrawTitle(d);
            int n = 0;
            Action<string, Col, Action> add = (label, col, act) =>
            {
                Ui.Button(label, 800, 390 + n * 86, 430, 66, act, col, d, 3 + n * 5);
                n++;
            };
            if (g.HasAutosave) add("Continuer", Ui.Amber, () => g.Continue());
            add("Nouvelle partie", Ui.Coral, () => g.Push(new HeroChoice(g)));
            add("Mur des souvenirs", Ui.Teal, () => g.Push(new Wall(g, false)));
            add("Options", new Col(0x8f7ae0), () => g.Push(new Options(g)));
            add("Quitter", new Col(0xb8b0c8), () => g.Quit());
            string foot = d > 0.6f ? "tout est encore en désordre…" : (d > 0.05f ? "les choses reprennent leur place" : "tout est à sa place");
            Gfx.Print(foot, 800, 850, 22, Ui.Cream.Alpha(0.6f), 0.5f, 0, "Segoe Print");
        }

        void DrawTitle(float d)
        {
            string title = g.MenuName.Length > 0 && d < 0.01f ? g.MenuName.ToUpper() : "NAMELESS";
            int len = title.Length;
            var order = new int[len];
            for (int i = 0; i < len; i++) order[i] = i;
            // plus la mémoire manque, plus les lettres sont permutées
            int swaps = (int)Math.Round(d * len / 2);
            for (int i = 0; i < swaps; i++)
            {
                int a = (i * 5 + 1) % len, b = (i * 3 + 4) % len;
                int t = order[a]; order[a] = order[b]; order[b] = t;
            }
            float step = Math.Min(130, 1100f / len);
            for (int i = 0; i < len; i++)
            {
                float x = 800 + (order[i] - (len - 1) / 2f) * step + Ui.Chaos(i + 40, 0) * 40 * d;
                float y = 190 + Ui.Chaos(i + 40, 1) * 70 * d + (float)Math.Sin(Ui.Time * 1.4 + i) * (3 + 8 * d);
                GL.glPushMatrix();
                GL.glTranslatef(x, y, 0);
                GL.glRotatef(Ui.Chaos(i + 40, 2) * 38 * d, 0, 0, 1);
                var c = Col.Lerp(Ui.Amber, Ui.Coral, 0.5f + 0.5f * (float)Math.Sin(Ui.Time * 0.6 + i * 0.5));
                Gfx.Print(title[i].ToString(), 5, -82, 120, new Col(0, 0, 0, 0.4f), 0.5f, 0, "Segoe UI Black");
                Gfx.Print(title[i].ToString(), 0, -88, 120, c, 0.5f, 0, "Segoe UI Black");
                GL.glPopMatrix();
            }
            Gfx.Print("la nuit où l'on se souvient", 800, 270, 30, Ui.Cream.Alpha(0.85f), 0.5f, 0, "Segoe Print");
        }
    }

    class Pause : Screen
    {
        public Pause(Game g) : base(g) { }
        public override void Draw()
        {
            float d = 1 - g.MemoryLevel;
            Ui.Fade(Math.Min(0.8f, Age * 3));
            Title("Pause", 90 + Ui.Chaos(2, 1) * 60 * d, Ui.Amber, 70);
            Ui.Button("Reprendre", 800, 300, 460, 66, () => g.Pop(this), Ui.Amber, d, 11);
            Ui.Button("Prendre un polaroïd (sauver)", 800, 386, 460, 66, () => { g.Pop(this); g.TakePhoto(); }, Ui.Coral, d, 12);
            Ui.Button("Mur des souvenirs (charger)", 800, 472, 460, 66, () => g.Push(new Wall(g, false)), Ui.Teal, d, 13);
            Ui.Button("Carnet de souvenirs", 800, 558, 460, 66, () => g.Push(new Journal(g)), new Col(0x8f7ae0), d, 14);
            Ui.Button("Options", 800, 644, 460, 66, () => g.Push(new Options(g)), new Col(0x6fa8e8), d, 15);
            Ui.Button("Menu principal", 800, 730, 460, 66, () => g.ToMenu(), new Col(0xb8b0c8), d, 16);
        }
    }

    class Options : Screen
    {
        public Options(Game g) : base(g) { }
        public override void Draw()
        {
            float d = 1 - g.MenuMemory;
            Ui.Fade(0.92f);
            Title("Options", 80, Ui.Teal, 66);
            Row(0, "Volume", Math.Round(Audio.Volume * 100) + " %", () => Audio.Volume = Math.Max(0, Audio.Volume - 0.1f), () => Audio.Volume = Math.Min(1, Audio.Volume + 0.1f), d);
            Row(4, "Volume des voix", Math.Round(Audio.VoiceVolume * 100) + " %", () => Audio.VoiceVolume = Math.Max(0, Audio.VoiceVolume - 0.1f), () => Audio.VoiceVolume = Math.Min(1, Audio.VoiceVolume + 0.1f), d);
            Row(5, "Volume de la musique", Math.Round(Audio.MusicVolume * 100) + " %", () => Audio.MusicVolume = Math.Max(0, Audio.MusicVolume - 0.1f), () => Audio.MusicVolume = Math.Min(1, Audio.MusicVolume + 0.1f), d);
            Row(6, "Graphismes", Gfx.Realistic ? "Réalistes" : "Dessinés", () => Gfx.Realistic = !Gfx.Realistic, () => Gfx.Realistic = !Gfx.Realistic, d);
            Row(1, "Sensibilité souris", Math.Round(g.Sensitivity * 10).ToString(), () => g.Sensitivity = Math.Max(0.2f, g.Sensitivity - 0.1f), () => g.Sensitivity = Math.Min(3, g.Sensitivity + 0.1f), d);
            Row(2, "Plein écran", g.Fullscreen ? "oui" : "non", () => g.ToggleFullscreen(), () => g.ToggleFullscreen(), d);
            Row(3, "Axe vertical inversé", g.InvertY ? "oui" : "non", () => g.InvertY = !g.InvertY, () => g.InvertY = !g.InvertY, d);
            Gfx.Print("Se déplacer : ZQSD / WASD / flèches    Regarder : souris    Agir : E ou clic\nJournal : Tab    Polaroïd (sauver) : P    Indice : H    Courir : Maj    Plein écran : F11",
                800, 680, 22, Ui.Cream.Alpha(0.85f), 0.5f);
            Ui.Button("Retour", 800, 810, 300, 62, () => { g.SaveProfile(); g.Pop(this); }, Ui.Amber, d, 27);
        }
        void Row(int i, string label, string value, Action less, Action more, float d)
        {
            float y = 190 + i * 68;
            Gfx.Print(label, 400 + Ui.Chaos(i + 60, 0) * 60 * d, y - 22 + Ui.Chaos(i + 60, 1) * 18 * d, 32, Ui.Cream);
            Ui.Button("<" + new string(' ', i), 910, y, 70, 60, less, Ui.Coral, d * 0.3f, 70 + i);
            Gfx.Print(value, 1040, y - 22, 32, Ui.Amber, 0.5f);
            Ui.Button(">" + new string(' ', i), 1170, y, 70, 60, more, Ui.Teal, d * 0.3f, 80 + i);
        }
    }

    // ==================================================================== sauvegarde : le mur de polaroïds
    class Wall : Screen
    {
        readonly bool save;
        readonly Tex[] photos = new Tex[SaveSystem.Slots];
        readonly GameState[] states = new GameState[SaveSystem.Slots];
        float developing = -1; int developSlot = -1;
        Bitmap shot;

        public Wall(Game g, bool saving, Bitmap photo = null) : base(g)
        {
            save = saving; shot = photo;
            for (int i = 0; i < SaveSystem.Slots; i++) Load(i);
        }

        void Load(int i)
        {
            states[i] = SaveSystem.Load(i);
            if (photos[i] != null) { photos[i].Free(); photos[i] = null; }
            string p = SaveSystem.PhotoPath(i);
            if (states[i] != null && File.Exists(p))
                using (var img = Image.FromStream(new MemoryStream(File.ReadAllBytes(p))))
                using (var bmp = new Bitmap(img))
                    photos[i] = new Tex(bmp);
        }

        public override void Update(float dt)
        {
            base.Update(dt);
            if (developing >= 0) developing += dt;
        }

        public override void Draw()
        {
            float d = 1 - g.MenuMemory;
            Gfx.Full(new Col(0x5a3a2a));
            var r = new Random(4);
            for (int i = 0; i < 900; i++) Gfx.Circle(r.Next(1600), r.Next(900), 1 + r.Next(3), new Col(i % 2 == 0 ? 0x7a5238 : 0x46291c, 0.8f));
            Ui.Fade(0.22f);
            Title(save ? "Épingler ce polaroïd" : "Mur des souvenirs", 24, Ui.Cream, 48);
            for (int i = 0; i < SaveSystem.Slots; i++)
            {
                int slot = i;
                float cx = 360 + (i % 3) * 440 + Ui.Chaos(i + 90, 0) * 80 * d;
                float cy = 290 + (i / 3) * 330 + Ui.Chaos(i + 90, 1) * 50 * d;
                float angle = Ui.Chaos(i + 90, 2) * (2 + 16 * d);
                bool over = Ui.Over(cx - 160, cy - 140, 320, 290);
                GL.glPushMatrix();
                GL.glTranslatef(cx, cy, 0);
                GL.glRotatef(angle, 0, 0, 1);
                if (over) GL.glScalef(1.05f, 1.05f, 1);
                Gfx.Rect(-150, -130, 320, 290, new Col(0, 0, 0, 0.35f));
                Gfx.Rect(-160, -140, 320, 290, Ui.Cream);
                Gfx.Rect(-145, -125, 290, 190, new Col(0x1c1a28));
                if (photos[i] != null)
                {
                    Gfx.Image(photos[i], -145, -125, 290, 190);
                    if (developSlot == i && developing >= 0)
                        Gfx.Rect(-145, -125, 290, 190, new Col(0.93f, 0.9f, 0.8f, Math.Max(0, 1 - developing / 2.2f)));
                    Gfx.Print(states[i].Label, 0, 76, 20, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold);
                    Gfx.Print(states[i].When + "  ·  " + states[i].MemoryCount + "/" + Game.Total + " souvenirs", 0, 112, 16, Ui.Plum, 0.5f);
                }
                else
                {
                    Gfx.Print(save ? "+ ici" : "vide", 0, -50, 30, Ui.Cream.Alpha(0.5f), 0.5f, 0, "Segoe Print");
                }
                Gfx.Circle(0, -138, 12, i % 2 == 0 ? Ui.Coral : Ui.Teal);
                Gfx.Circle(-3, -141, 4, Ui.Cream.Alpha(0.8f));
                GL.glPopMatrix();
                Ui.Area("photo" + slot, cx - 160, cy - 140, 320, 290, () => Pick(slot));
            }
            if (developing > 2.6f) { g.Pop(this); return; }
            Ui.Button("Retour", 800, 840, 260, 58, () => g.Pop(this), Ui.Amber, d, 99, 26);
        }

        void Pick(int slot)
        {
            if (developing >= 0) return;
            if (save)
            {
                Audio.Play("photo");
                SaveSystem.Save(slot, g.Snapshot(), shot);
                Load(slot);
                developSlot = slot; developing = 0;
            }
            else if (states[slot] != null) g.LoadState(states[slot]);
        }
    }

    // ==================================================================== carnet
    class Journal : Screen
    {
        readonly Tex[] art = new Tex[Game.Total];
        public Journal(Game g) : base(g)
        {
            for (int i = 0; i < Game.Total; i++) using (var b = Art.Memory(i)) art[i] = new Tex(b);
        }
        public override void Draw()
        {
            float d = 1 - g.MemoryLevel;
            Ui.Fade(0.94f);
            Title("Carnet de souvenirs  " + g.State.MemoryCount + "/" + Game.Total, 30, Ui.Amber, 42);
            int sel = -1;
            for (int i = 0; i < Game.Total; i++)
            {
                float cx = 175 + (i % 6) * 250 + Ui.Chaos(i + 20, 0) * 45 * d, cy = 195 + (i / 6) * 185 + Ui.Chaos(i + 20, 1) * 25 * d;
                bool has = g.Has("mem" + (i + 1));
                if (has && Ui.Over(cx - 110, cy - 80, 220, 172)) sel = i;
                GL.glPushMatrix();
                GL.glTranslatef(cx, cy, 0);
                GL.glRotatef(Ui.Chaos(i + 20, 2) * 12 * d, 0, 0, 1);
                Gfx.Rect(-110, -80, 220, 172, has ? Ui.Cream : new Col(0x2a2648));
                if (has) { Gfx.Image(art[i], -102, -72, 204, 130); Gfx.Print(Levels.Memories[i][0], 0, 62, 17, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold); }
                else Gfx.Print("?", 0, -38, 58, Ui.Cream.Alpha(0.25f), 0.5f);
                GL.glPopMatrix();
            }            Gfx.Print(sel >= 0 ? Levels.Memories[sel][1] : "Objectif : " + Levels.Objective(g), 800, 690, 28, Ui.Cream, 0.5f, 0, "Segoe Print");
            Ui.Button("Fermer", 800, 820, 260, 58, () => g.Pop(this), Ui.Coral, d, 31, 26);
        }
        public override void Key(Keys k) { if (k == Keys.Tab || k == Keys.Escape) g.Pop(this); }
    }

    // un souvenir revient
    class MemoryScreen : Screen
    {
        readonly int index;
        readonly Tex art;
        public MemoryScreen(Game g, int n) : base(g)
        {
            index = n - 1; CanCancel = false;
            using (var b = Art.Memory(index)) art = new Tex(b);
        }
        bool told;
        public override void Update(float dt)
        {
            base.Update(dt);
            if (!told && Age > 0.7f) { told = true; Voice.Say("Moi", index == 7 ? g.State.Name + ". " + Levels.Memories[index][1] : Levels.Memories[index][1]); }
        }
        public override void Draw()
        {
            float t = Math.Min(1, Age / 1.6f);
            Ui.Fade(0.93f * Math.Min(1, Age * 2));
            Title("Un souvenir revient", 50, Ui.Amber, 40);
            GL.glPushMatrix();
            GL.glTranslatef(800, 370, 0);
            GL.glRotatef((1 - t) * -14 - 1.5f, 0, 0, 1);
            Gfx.Rect(-380, -260, 760, 540, Ui.Cream);
            Gfx.Image(art, -360, -240, 720, 480);
            for (int i = 1; i <= 5; i++) Gfx.Image(art, -360 + (1 - t) * i * 7, -240 + (1 - t) * i * 4, 720, 480, (1 - t) * 0.3f); // net peu à peu
            Gfx.Rect(-360, -240, 720, 480, new Col(1, 0.96f, 0.85f, Math.Max(0, 1 - Age / 1.2f)));
            GL.glPopMatrix();
            string name = index == 7 && g.State.Name.Length > 0 ? g.State.Name : Levels.Memories[index][0];
            Title(name, 660, Ui.Cream, 44);
            Gfx.Print(Levels.Memories[index][1], 800, 745, 26, Ui.Cream.Alpha(Math.Min(1, Math.Max(0, Age - 0.6f))), 0.5f);
            if (Age > 1.2f) Ui.Button("Continuer", 800, 840, 280, 56, () => g.Pop(this), Ui.Teal, 0, 1, 26);
        }
        public override void Key(Keys k) { if (Age > 1.2f && (k == Keys.E || k == Keys.Enter || k == Keys.Space)) g.Pop(this); }
    }

    // ==================================================================== énigmes
    class Keypad : Screen
    {
        readonly string title; readonly int length; readonly Func<string, string> submit;
        string code = "", error = "";
        public Keypad(Game g, string title, int length, Func<string, string> submit) : base(g) { this.title = title; this.length = length; this.submit = submit; }

        public override void Draw()
        {
            Gfx.Full(new Col(0, 0, 0.05f, 0.7f));
            Gfx.Grad(560, 70, 480, 760, new Col(0x23204a), new Col(0x23204a), new Col(0x141233), new Col(0x141233));
            Gfx.Print(title, 800, 95, 30, Ui.Amber, 0.5f, 0, "Segoe UI", FontStyle.Bold);
            Gfx.Rect(610, 160, 380, 90, new Col(0x0c1a20));
            string shown = code.PadRight(length, '·');
            Gfx.Print(string.Join(" ", Array.ConvertAll(shown.ToCharArray(), c => c.ToString())), 800, 168, 52, new Col(0x7ff5dd), 0.5f, 0, "Consolas", FontStyle.Bold);
            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "⌫", "0", "OK" };
            for (int i = 0; i < 12; i++)
            {
                string k = keys[i];
                Ui.Button(k, 680 + (i % 3) * 120, 325 + (i / 3) * 105, 100, 85, () => Press(k), k == "OK" ? Ui.Teal : (k == "⌫" ? Ui.Coral : Ui.Amber), 0, 1, 34);
            }
            Gfx.Print(error, 800, 735, 22, Ui.Coral, 0.5f);
            Gfx.Print("Échap : ranger", 800, 790, 18, Ui.Cream.Alpha(0.5f), 0.5f);
        }

        void Press(string k)
        {
            if (k == "⌫") { if (code.Length > 0) code = code.Substring(0, code.Length - 1); return; }
            if (k == "OK") { Validate(); return; }
            if (code.Length >= length) return;
            code += k;
            Audio.Play("t" + k);
            error = "";
        }
        void Validate()
        {
            if (code.Length < length) return;
            g.Pop(this);
            string e = submit(code);
            if (e != null) { error = e; code = ""; Audio.Play("non"); g.Push(this); }
        }
        public override void Char(char c) { if (c >= '0' && c <= '9') Press(c.ToString()); }
        public override void Key(Keys k)
        {
            if (k == Keys.Back) Press("⌫");
            else if (k == Keys.Enter) Validate();
            else base.Key(k);
        }
    }

    class ClockPuzzle : Screen
    {
        int hour = 4, minute = 40; string error = "";
        readonly Func<int, int, string> submit;
        public ClockPuzzle(Game g, Func<int, int, string> submit) : base(g) { this.submit = submit; }

        public override void Draw()
        {
            Gfx.Full(new Col(0, 0.04f, 0.08f, 0.75f));
            Gfx.Circle(800, 330, 236, new Col(0x22303a));
            Gfx.Circle(800, 330, 218, Ui.Cream);
            for (int i = 1; i <= 12; i++)
            {
                double a = i * Math.PI / 6;
                Gfx.Print(i.ToString(), 800 + (float)Math.Sin(a) * 180, 330 - (float)Math.Cos(a) * 180 - 20, 30, Ui.Night, 0.5f, 0, "Segoe UI", FontStyle.Bold);
            }
            double ha = (hour % 12 + minute / 60.0) * Math.PI / 6, ma = minute * Math.PI / 30;
            Gfx.Line(800, 330, 800 + (float)Math.Sin(ha) * 110, 330 - (float)Math.Cos(ha) * 110, 14, Ui.Night);
            Gfx.Line(800, 330, 800 + (float)Math.Sin(ma) * 170, 330 - (float)Math.Cos(ma) * 170, 8, Ui.Coral);
            Gfx.Circle(800, 330, 12, Ui.Night);
            Gfx.Print(hour.ToString("00") + " : " + minute.ToString("00"), 800, 585, 56, Ui.Amber, 0.5f, 0, "Consolas", FontStyle.Bold);
            Ui.Button("− heure", 520, 625, 170, 60, () => hour = (hour + 23) % 24, Ui.Teal, 0, 1, 24);
            Ui.Button("+ heure", 520, 540, 170, 60, () => hour = (hour + 1) % 24, Ui.Teal, 0, 1, 24);
            Ui.Button("− minutes", 1080, 625, 170, 60, () => minute = (minute + 55) % 60, Ui.Coral, 0, 1, 24);
            Ui.Button("+ minutes", 1080, 540, 170, 60, () => minute = (minute + 5) % 60, Ui.Coral, 0, 1, 24);
            Ui.Button("Valider", 800, 730, 260, 62, Validate, Ui.Amber);
            Gfx.Print(error, 800, 790, 22, Ui.Coral, 0.5f);
            Gfx.Print("Flèches : haut/bas = heures, gauche/droite = minutes. Entrée : valider. Échap : quitter.", 800, 845, 18, Ui.Cream.Alpha(0.6f), 0.5f);
        }
        void Validate()
        {
            g.Pop(this);
            string e = submit(hour, minute);
            if (e != null) { error = e; Audio.Play("non"); g.Push(this); }
        }
        public override void Key(Keys k)
        {
            if (k == Keys.Up) hour = (hour + 1) % 24;
            else if (k == Keys.Down) hour = (hour + 23) % 24;
            else if (k == Keys.Right) minute = (minute + 5) % 60;
            else if (k == Keys.Left) minute = (minute + 55) % 60;
            else if (k == Keys.Enter) Validate();
            else base.Key(k);
        }
    }

    class TextPrompt : Screen
    {
        readonly string title, sub; readonly int max; readonly Func<string, string> submit;
        string text = "", error = "";
        public TextPrompt(Game g, string title, string sub, int max, Func<string, string> submit) : base(g) { this.title = title; this.sub = sub; this.max = max; this.submit = submit; }

        public override void Draw()
        {
            Ui.Fade(0.85f);
            Title(title, 240, Ui.Amber, 46);
            Gfx.Print(sub, 800, 330, 26, Ui.Cream.Alpha(0.8f), 0.5f);
            Gfx.Rect(500, 410, 600, 96, Ui.Cream);
            string shown = text + ((int)(Age * 2) % 2 == 0 ? "|" : " ");
            Gfx.Print(shown, 800, 420, 50, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold);
            Ui.Button("Valider", 800, 590, 260, 62, Validate, Ui.Teal);
            Gfx.Print(error, 800, 660, 24, Ui.Coral, 0.5f);
            Gfx.Print(CanCancel ? "Tapez au clavier, puis Entrée. Échap : quitter." : "Tapez au clavier, puis Entrée.", 800, 800, 20, Ui.Cream.Alpha(0.6f), 0.5f);
        }
        void Validate()
        {
            g.Pop(this);
            string e = submit(text);
            if (e != null) { error = e; Audio.Play("non"); g.Push(this); }
        }
        public override void Char(char c)
        {
            if (Age > 0 && text.Length < max && (char.IsLetter(c) || c == ' ' || c == '-' || c == '\'' || c == '’')) { text += c; error = ""; Audio.Play("blip"); }
        }
        public override void Key(Keys k)
        {
            if (k == Keys.Back) { if (text.Length > 0) text = text.Substring(0, text.Length - 1); }
            else if (k == Keys.Enter) Validate();
            else base.Key(k);
        }
    }

    class TimelinePuzzle : Screen
    {
        readonly int[] order = { 3, 6, 0, 4, 2, 7, 5, 1 };
        public int[] Order { get { return order; } }
        readonly Action done;
        int picked = -1; string info = "Cliquez deux cartes pour les échanger.";
        public TimelinePuzzle(Game g, Action done) : base(g) { this.done = done; }

        public override void Draw()
        {
            Ui.Fade(0.95f);
            Title("Remettre sa vie dans l'ordre", 30, Ui.Amber, 42);
            for (int i = 0; i < order.Length; i++)
            {
                int pos = i;
                float y = 105 + i * 78;
                bool over = Ui.Over(390, y, 820, 68);
                Gfx.Rect(390, y, 820, 68, picked == i ? Ui.Coral : (over ? Ui.Teal : Ui.Cream));
                Gfx.Print((i + 1) + ".", 420, y + 14, 30, picked == i || over ? Ui.Cream : Ui.Plum, 0, 0, "Segoe UI", FontStyle.Bold);
                Gfx.Print(Levels.Timeline[order[i]], 480, y + 14, 27, picked == i || over ? Ui.Cream : Ui.Night);
                Ui.Area("carte" + pos, 390, y, 820, 68, () => Swap(pos));
            }
            Gfx.Print(info, 800, 750, 24, Ui.Cream, 0.5f);
            Ui.Button("C'est ma vie", 800, 835, 300, 62, Validate, Ui.Amber);
        }
        void Swap(int i)
        {
            if (picked < 0) { picked = i; return; }
            int t = order[picked]; order[picked] = order[i]; order[i] = t;
            picked = -1;
        }
        void Validate()
        {
            int good = 0;
            for (int i = 0; i < order.Length; i++) if (order[i] == i) good++;
            if (good == order.Length) { g.Pop(this); done(); return; }
            Audio.Play("non");
            info = good + " souvenir(s) à la bonne place. De l'enfance… jusqu'à ce soir.";
        }
    }

    // ==================================================================== carte postale
    class PostcardScreen : Screen
    {
        public static readonly string[] Messages =
        {
            "Maman,\nje ne suis pas devenu quelqu'un.\nJe suis redevenu moi.\nLaisse la lumière, j'arrive.",
            "Maman,\ntu avais dit : quand tu seras heureux.\nJe le serai à l'instant\noù tu ouvriras la porte.",
            "Maman,\ndix ans de retard.\nPardon.\nJe me souviens de tout."
        };
        Tex card; int chosen = -1; Bitmap bmp;
        public PostcardScreen(Game g) : base(g) { }

        public override void Draw()
        {
            Ui.Fade(0.95f);
            if (chosen < 0)
            {
                Title("Que voulez-vous lui écrire ?", 80, Ui.Amber, 48);
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    float x = 200 + i * 410;
                    bool over = Ui.Over(x, 260, 380, 380);
                    Gfx.Rect(x, 260, 380, 380, over ? Ui.Cream : Ui.Cream.Alpha(0.8f));
                    Gfx.Rect(x, 260, 380, 14, over ? Ui.Coral : Ui.Teal);
                    Gfx.Print(Messages[i], x + 25, 320, 24, Ui.Night, 0, 340, "Segoe Print");
                    Ui.Area("message" + i, x, 260, 380, 380, () => Choose(k));
                }
                Gfx.Print("Échap : pas encore", 800, 800, 20, Ui.Cream.Alpha(0.6f), 0.5f);
                return;
            }
            float t = Math.Min(1, Age);
            Gfx.Image(card, 250, 120 + (1 - t) * 60, 1100, 700 * t + 700 * (1 - t), t);
            Gfx.Print("La carte est aussi enregistrée dans « carte_postale.png », à côté de vos sauvegardes.", 800, 60, 22, Ui.Cream.Alpha(0.8f), 0.5f);
            if (Age > 1) Ui.Button("Poster la carte", 800, 855, 340, 62, () => { g.Pop(this); g.StartEnding(); }, Ui.Coral);
        }
        void Choose(int i)
        {
            chosen = i; Age = 0; CanCancel = false;
            bmp = Art.Postcard(g.State.Name, Messages[i]);
            card = new Tex(bmp);
            Voice.Say("Moi", Messages[i] + " " + g.State.Name + ".");
            try { bmp.Save(Path.Combine(SaveSystem.Folder, "carte_postale.png")); } catch (IOException) { } catch (System.Runtime.InteropServices.ExternalException) { }
            Audio.Play("souvenir");
        }
    }

    // ==================================================================== qui allons-nous être ?
    class HeroChoice : Screen
    {
        Tex man, woman;
        public HeroChoice(Game g) : base(g) { }

        public override void Update(float dt)
        {
            base.Update(dt);
            if (man != null) return;
            bool was = Gender.Female;
            Gender.Female = false; using (var b = PolaroidShot.Portrait(g, true)) man = new Tex(b);
            Gender.Female = true; using (var b = PolaroidShot.Portrait(g, true)) woman = new Tex(b);
            Gender.Female = was;
        }

        public override void Draw()
        {
            Ui.Fade(0.96f);
            Gfx.Print("Qui se réveille cette nuit ?", 800, 110, 48, Ui.Amber, 0.5f, 0, "Segoe Print", FontStyle.Bold);
            if (man != null)
            {
                Gfx.Image(man, 800 - 450, 210, 400, 400f * man.H / man.W, 1);
                Gfx.Image(woman, 800 + 50, 210, 400, 400f * woman.H / woman.W, 1);
                Ui.Button("Un homme", 600, 700, 300, 68, () => Play(false), Ui.Teal);
                Ui.Button("Une femme", 1000, 700, 300, 68, () => Play(true), Ui.Coral);
            }
            Gfx.Print("Échap : retour", 800, 830, 20, Ui.Cream.Alpha(0.5f), 0.5f);
        }

        void Play(bool female) { g.Pop(this); g.NewGame(female); }
    }

    // ==================================================================== la suite logique entre deux chapitres
    class Bridge : Screen
    {
        // départ, arrivée, ce qu'on emporte, pourquoi on y va
        public static readonly string[][] Links =
        {
            new[] { "hopital", "ecole", "Le crayon mâchonné", "Un crayon. Je dessinais, avant tout le reste. Pour savoir qui j'étais, je dois retourner là où j'ai appris." },
            new[] { "ecole", "gare", "Le dessin du phare", "Premier prix, en CM2. Après ça, je n'ai plus voulu faire que dessiner. Et pour en vivre, il a fallu partir." },
            new[] { "gare", "chambre", "Le billet de 23 h 05", "Dix-neuf ans, un aller simple, une promesse. Ce train allait à Paris. Voyons ce que j'ai fait de ma promesse." },
            new[] { "chambre", "galerie", "Les cartes jamais envoyées", "Sept cartes commencées, aucune finie. J'attendais d'être quelqu'un. J'ai cru que ma première exposition suffirait." },
            new[] { "galerie", "cafe", "La lettre de Maman", "« Je suis fière. » Je ne suis pas rentré pour autant. Il a fallu un message bien plus court, un soir, dans un café." },
            new[] { "cafe", "port", "« Reviens »", "Alors j'ai pris la route, la carte vierge sur le siège. L'accident m'a arrêté, mais Port-Lanoë n'est plus très loin." },
            new[] { "port", "phare", "La berceuse et L'Étoile", "Une lampe à la fenêtre, un bateau qui n'est pas rentré. Avant de frapper, je dois comprendre ce soir-là. Là-haut, au phare." },
            new[] { "phare", "maison", "La phrase de Papa", "Garde la lumière pour les autres. Elle l'a gardée, toutes ces nuits. Il ne me reste qu'à rentrer." }
        };

        public static string[] Find(string from, string to)
        {
            foreach (var l in Links) if (l[0] == from && l[1] == to) return l;
            return null;
        }

        static readonly string[] stops = { "hopital", "ecole", "gare", "chambre", "galerie", "cafe", "port", "phare", "maison" };
        static readonly string[] names = { "L'hôpital", "L'école", "La gare", "Paris", "La galerie", "Le café", "Port-Lanoë", "Le phare", "La maison" };

        readonly string[] link; readonly Action then; bool told;
        public Bridge(Game g, string[] link, Action then) : base(g) { this.link = link; this.then = then; CanCancel = false; }

        public override void Update(float dt)
        {
            base.Update(dt);
            if (!told && Age > 0.6f) { told = true; Voice.Say("Moi", link[3]); }
        }

        void Leave() { Voice.Hush(); g.Pop(this); then(); }

        public override void Draw()
        {
            float a = Math.Min(1, Age / 0.8f);
            Gfx.Full(new Col(0x0b0918));
            Gfx.Print("Ce qui me guide", 800, 120, 26, Ui.Cream.Alpha(a * 0.6f), 0.5f, 0, "Segoe Print");
            Gfx.Print(link[2], 800, 180, 52, Ui.Amber.Alpha(a), 0.5f, 0, "Segoe Print", FontStyle.Bold);

            // la phrase, coupée en lignes
            var words = link[3].Split(' ');
            string row = ""; float y = 320;
            foreach (var w in words)
            {
                string next = row.Length == 0 ? w : row + " " + w;
                if (row.Length > 0 && Gfx.TextWidth(next, 30) > 1050) { Gfx.Print(row, 800, y, 30, Ui.Cream.Alpha(a), 0.5f, 0, "Segoe UI", FontStyle.Italic); y += 52; row = w; }
                else row = next;
            }
            Gfx.Print(row, 800, y, 30, Ui.Cream.Alpha(a), 0.5f, 0, "Segoe UI", FontStyle.Italic);

            // le chemin : ce qui est derrière, et l'étape qui vient, reliées en dessinant
            int to = Array.IndexOf(stops, link[1]);
            float grow = Math.Max(0, Math.Min(1, (Age - 1) / 1.6f));
            for (int i = 0; i < stops.Length; i++)
            {
                float x = 160 + i * 160;
                if (i > 0 && i <= to) Gfx.Line(x - 160, 610, x - 160 + 160 * (i == to ? grow : 1), 610, 4, (i == to ? Ui.Amber : Ui.Cream.Alpha(0.6f)).Alpha(a));
                if (i > to) Gfx.Line(x - 130, 610, x - 30, 610, 1.5f, Ui.Cream.Alpha(a * 0.2f));
                bool reached = i < to || (i == to && grow >= 1);
                float s = i == to ? 22 : 14;
                Gfx.Rect(x - s / 2, 610 - s / 2, s, s, (i == to && reached ? Ui.Amber : Ui.Cream).Alpha(a * (reached ? 1 : 0.25f)));
                Gfx.Print(i <= to ? names[i] : "?", x, 655, i == to ? 24 : 19, (i == to ? Ui.Amber : Ui.Cream).Alpha(a * (i <= to ? 0.9f : 0.3f)), 0.5f);
            }
            if (Age > 1.5f) Ui.Button("Continuer", 800, 790, 300, 62, Leave, Ui.Coral);
        }

        public override void Key(Keys k) { if ((k == Keys.Enter || k == Keys.Escape) && Age > 1) Leave(); }
    }

    // ==================================================================== narration plein écran
    class TitleCard : Screen
    {
        readonly string text; readonly Action middle; bool done, told; readonly float length; float shown = 99;
        readonly bool fromDark;
        public TitleCard(Game g, string text, Action middle, float length = 3.6f, bool fromDark = false) : base(g) { this.text = text; this.middle = middle; this.length = length; this.fromDark = fromDark; CanCancel = false; }
        public override void Update(float dt)
        {
            base.Update(dt);
            if (!told && Age > 0.3f) { told = true; Voice.Say("Narrateur", text.Replace("\n", ". ")); }
            if (!done && Age > 0.9f) { done = true; if (middle != null) middle(); }
            // le carton reste le temps que la voix finisse
            float end = Math.Max(length, Voice.Duration + 1.4f);
            if (Age > end) g.Pop(this);
            shown = end;
        }
        public override void Draw()
        {
            float a = Age < 0.9f ? Age / 0.9f : (Age > shown - 1 ? Math.Max(0, shown - Age) : 1);
            // fondu : du noir teinté de prune
            // après le prologue ou un interlude, l'ancien décor ne doit pas réapparaître : le fond est opaque d'emblée
            float veil = fromDark && Age < 0.9f ? 1 : a;
            var deep = new Col(0x05040c);
            Gfx.Full((fromDark ? deep : Col.Lerp(new Col(0x2a1440), deep, Math.Min(1, Age / 1.5f))).Alpha(veil));
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
                Gfx.Print(lines[i], 800, 360 + i * 80, i == 0 ? 34 : 58, (i == 0 ? Ui.Amber : Ui.Cream).Alpha(a), 0.5f, 0, "Segoe Print", FontStyle.Bold);
        }
        public override void Key(Keys k) { }
    }

    class Prologue : Screen
    {
        public const float Impact = 24f;
        public bool Crashed;
        bool horn, brakes;
        float sim; // temps de la scène, ralenti juste avant le choc
        int beat = -1, wipes;
        public Prologue(Game g) : base(g) { CanCancel = false; }
        public float Sim { get { return sim; } }

        static readonly float[] at = { 0.3f, 2.6f, 8.2f, 13.6f, 17.2f, 21.4f };
        public static readonly string[] Who = { "Narrateur", "Radio", "Radio", "Narrateur", "Narrateur", "Moi" };
        public static readonly string[] Lines =
        {
            "Nuit du 26 au 27 décembre. Route départementale 786.",
            "…vigilance sur tout le littoral, fortes pluies jusqu'au petit matin…",
            "…et pour ceux qui roulent encore à cette heure : quelqu'un vous attend. Levez le pied.",
            "Le téléphone vibre. Un seul mot : « Reviens. »",
            "Sur le siège passager, une carte postale. Toujours vierge.",
            "Non… non non non !"
        };

        public override void Update(float dt)
        {
            base.Update(dt);
            float t = Age;
            sim += dt * (t > 22.6f && t < Impact ? 0.45f : 1);
            while (beat + 1 < at.Length && t >= at[beat + 1]) { beat++; Voice.Say(Who[beat], Lines[beat]); }
            var c = g.Cam;
            g.CineCarZ = -Math.Min(sim, Impact) * 12;
            g.CineInside = (t > 13.4f && t < 20.1f) || t > 21.2f;
            float gap = (float)Math.Pow(Math.Max(0, Impact - 0.8f - sim), 1.25) * 9;
            g.CineTruckZ = t < 16 ? -900 : g.CineCarZ - 2.4f - gap;
            float drift = Math.Max(0, Math.Min(1, (t - 20.6f) / 2.6f));
            g.CineTruckShift = drift * drift * (3 - 2 * drift) * 3.0f;
            c.Roll = 0; c.Fov = 68;
            float z = g.CineCarZ;
            float swerve = Math.Max(0, Math.Min(1, (sim - 21.6f) / 1.7f));
            if (t < 4.5f) { c.X = -2.5f + t * 0.15f; c.Y = 6 - t * 0.35f; c.Z = z + 14 - t; c.Yaw = 14 - t; c.Pitch = -15; }
            else if (t < 9) { c.X = 4.1f; c.Y = 0.85f; c.Z = z + 5.4f - (t - 4.5f) * 0.3f; c.Yaw = -27; c.Pitch = 0; }
            else if (t < 13.4f) { c.X = -1.4f + (t - 9) * 0.25f; c.Y = 1.3f; c.Z = z - 7.5f + (t - 9) * 0.5f; c.Yaw = 152 - (t - 9) * 2; c.Pitch = -2; }
            else if (t >= 20.1f && t < 21.2f) // contre-plongée : le camion déboule
            {
                c.X = 2.9f; c.Y = 0.55f; c.Z = z - 4 - (t - 20.1f) * 2; c.Yaw = -13; c.Pitch = 9; c.Fov = 62;
                c.X += (float)Math.Sin(t * 47) * 0.015f;
            }
            else
            {
                // la tête : respiration et léger flottement sur la route, secousses seulement pendant l'embardée
                float breath = (float)Math.Sin(t * 1.7f), road = (float)Math.Sin(t * 9.3f);
                float jerk = swerve * 0.022f;
                float yaw, pitch, lean, drop, near, fov, tilt, late;
                // les yeux tournent d'abord, le menton suit un instant après
                Head(t, out yaw, out late, out lean, out drop, out near, out fov, out tilt);
                Head(t - 0.1f, out late, out pitch, out late, out late, out late, out late, out late);
                c.X = 1.5f + lean - swerve * swerve * 1.0f;
                c.Y = 1.42f + drop + breath * 0.005f + road * 0.0014f + (float)Math.Sin(t * 31) * jerk;
                c.Z = z + 0.25f + near;
                c.Yaw = yaw + (float)Math.Sin(t * 0.9f) * 0.7f + swerve * swerve * 12 + (float)Math.Sin(t * 43) * jerk * 30;
                c.Pitch = pitch + breath * 0.35f;
                c.Roll = tilt + swerve * swerve * 9;
                c.Fov = fov - swerve * 8;
                g.CineSteer = -swerve * 110 + (float)Math.Sin(t * 1.3f) * 4;
            }
            int w = (int)(sim / 0.8f);
            if (w != wipes) { wipes = w; if (g.CineInside && !Crashed) Audio.Play("essuie"); }
            if (!horn && t > 20.3f) { horn = true; Audio.Play("corne"); }
            if (!brakes && t > 22) { brakes = true; Audio.Play("frein"); }
            if (!Crashed && t >= Impact) { Crashed = true; Voice.Hush(); Audio.Ambience(null); Audio.Play("crash"); }
            if (t > Impact + 3.8f) Finish();
        }

        // instant, lacet, tangage, penché à droite, baissé, avancé, champ, inclinaison
        static readonly float[][] head =
        {
            new[] { 13.4f,  0f,  -7f, 0f,     0f,      0f,     68f, 0f },
            new[] { 14.1f,  0f,  -8f, 0f,     0f,      0f,     68f, 0f },     // le téléphone vibre
            new[] { 15.2f, 43f, -13f, 0.12f, -0.02f,  -0.11f,  50f, 2.5f },   // on se penche vers l'écran
            new[] { 16.6f, 45f, -15f, 0.13f, -0.025f, -0.12f,  48f, 3f },
            new[] { 17.6f,  3f,  -7f, 0f,     0f,      0f,     68f, 0f },     // retour à la route
            new[] { 17.9f,  2f,  -7f, 0f,     0f,      0f,     68f, 0f },
            new[] { 18.95f,63f, -42f, 0.13f, -0.05f,  -0.07f,  52f, 5f },     // la carte, sur le siège
            new[] { 20.1f, 65f, -44f, 0.14f, -0.055f, -0.07f,  50f, 5.5f },
            new[] { 21.2f, 40f, -27f, 0.08f, -0.03f,  -0.03f,  60f, 3f },     // le klaxon : on se redresse
            new[] { 22.0f,  0f,  -5f, 0f,     0f,      0f,     68f, 0f }
        };

        static void Head(float t, out float yaw, out float pitch, out float lean, out float drop, out float near, out float fov, out float tilt)
        {
            int i = 0;
            while (i < head.Length - 2 && t > head[i + 1][0]) i++;
            float[] a = head[i], b = head[i + 1];
            float k = Math.Max(0, Math.Min(1, (t - a[0]) / (b[0] - a[0])));
            k = k * k * k * (k * (k * 6 - 15) + 10); // départ et arrivée en douceur
            yaw = a[1] + (b[1] - a[1]) * k; pitch = a[2] + (b[2] - a[2]) * k;
            lean = a[3] + (b[3] - a[3]) * k; drop = a[4] + (b[4] - a[4]) * k; near = a[5] + (b[5] - a[5]) * k;
            fov = a[6] + (b[6] - a[6]) * k; tilt = a[7] + (b[7] - a[7]) * k;
        }

        void Finish()
        {
            Voice.Hush();
            g.CineTruckZ = -900; // le camion est parti
            g.Pop(this);
            g.Goto("crash", "Quelques minutes plus tard\nRéveillez-vous", true);
        }

        public override void Draw()
        {
            float t = Age;
            float left = -Gfx.OffX / Gfx.Scale, width = Gfx.W / Gfx.Scale;
            if (t < 2.5f) Gfx.Full(new Col(0, 0, 0, t < 1.6f ? 1 : (2.5f - t) / 0.9f));
            if (t > 22.4f && t < Impact) Gfx.Full(new Col(1, 0.98f, 0.9f, (t - 22.4f) / (Impact - 22.4f) * 0.8f));
            if (t >= Impact)
            {
                Gfx.Full(Col.Lerp(new Col(1, 1, 1, 1), new Col(0, 0, 0, 1), Math.Min(1, (t - Impact) / 0.9f)));
                float a = Math.Max(0, 1 - (t - Impact - 0.3f) / 1.6f);
                var r = new Random(6); // le pare-brise qui s'étoile
                for (int i = 0; i < 34; i++)
                {
                    double ang = i * 0.185 + r.NextDouble() * 0.15;
                    float x = 640, y = 400;
                    for (int k = 0; k < 6; k++)
                    {
                        double bend = ang + (r.NextDouble() - 0.5) * 0.5;
                        float len = 40 + r.Next(90);
                        float nx = x + (float)Math.Cos(bend) * len, ny = y + (float)Math.Sin(bend) * len;
                        Gfx.Line(x, y, nx, ny, 3.5f - k * 0.45f, new Col(0.75f, 0.85f, 1, a));
                        if (k > 0 && k < 4 && i % 2 == 0) Gfx.Line(x, y, x + (float)Math.Cos(ang + 1.5) * 50, y + (float)Math.Sin(ang + 1.5) * 50, 1.5f, new Col(0.75f, 0.85f, 1, a * 0.7f));
                        x = nx; y = ny;
                    }
                }
            }
            Gfx.Rect(left, -Gfx.OffY / Gfx.Scale, width, 105 + Gfx.OffY / Gfx.Scale, new Col(0, 0, 0, 1));
            Gfx.Rect(left, 795, width, 105 + Gfx.OffY / Gfx.Scale, new Col(0, 0, 0, 1));
            if (t < 2.5f) Gfx.Print("Nuit du 26 au 27 décembre.\nRoute départementale 786.", 800, 390, 40, Ui.Cream, 0.5f, 0, "Segoe Print");
            else if (beat >= 1 && t < Impact)
                Gfx.Print((Who[beat] == "Radio" ? "Radio : « " + Lines[beat] + " »" : (beat == 5 ? "— " + Lines[beat] : Lines[beat])), 800, 820, 28, Ui.Cream, 0.5f, 0, "Segoe UI", FontStyle.Italic);
            Gfx.Print("Entrée : passer", 1570, 30, 18, Ui.Cream.Alpha(0.45f), 1);
        }

        public override void Key(Keys k) { if ((k == Keys.Enter || k == Keys.Escape) && Age > 0.3f) Finish(); }
    }
    class Epilogue : Screen
    {
        public Epilogue(Game g) : base(g) { CanCancel = false; }
        public override void Update(float dt)
        {
            base.Update(dt);
            var c = g.Cam;
            float k = Math.Min(1, Age / 16);
            k = k * k * (3 - 2 * k);
            c.X = 3.2f - 2.6f * k; c.Y = 1.5f + 0.2f * k; c.Z = 7.5f - 5.5f * k; c.Yaw = -22 + 19 * k; c.Pitch = -3 + 6 * k; c.Roll = 0;
            if (Age > 9 && !g.CineMother) { g.CineMother = true; Audio.Play("grince"); }
            string line = Caption();
            if (line != said)
            {
                said = line;
                if (line.StartsWith("Maman :")) Voice.Say("Maman", line.Substring(8).Trim());
                else if (line.Length > 0) Voice.Say("Narrateur", line);
            }
        }
        string said = "";
        string Caption()
        {
            if (Age > 1 && Age < 5) return "La carte glisse dans la boîte jaune. Puis on se ravise : la maison est à six pas.";
            if (Age > 5 && Age < 9) return "Dix ans pour faire six pas.";
            if (Age > 10 && Age < 14.8f) return "Maman : « " + g.State.Name + " ? … Entre. La soupe est froide, mais la lampe est allumée. »";
            return "";
        }
        public override void Draw()
        {
            string line = Caption();
            if (line.Length > 0)
            {
                Gfx.Rect(200, 770, 1200, 80, new Col(0, 0, 0, 0.6f));
                Gfx.Print(line, 800, 790, 28, Ui.Cream, 0.5f, 0, "Segoe Print");
            }
            if (Age < 1) Gfx.Full(new Col(0, 0, 0, 1 - Age));
            if (Age > 15)
            {
                Ui.Fade(Math.Min(0.9f, (Age - 15) / 2));
                float y = 900 - (Age - 15) * 70;
                if (y < 170) y = 170;
                string[] credits = { "NAMELESS", "", g.State.Name + ", retrouvé en une nuit.", "", "Odile, qui compte", "Anatole, mort depuis mardi", "M. Rebours, qui arrive en partant", "Mme Sibylle, qui lit le passé", "Le Capitaine Brume, à sec", "Léontine et Léontin", "Un enfant de six ans", "Maman", "", "Voix : Gemini (Google)", "", "Fin" };
                for (int i = 0; i < credits.Length; i++)
                    Gfx.Print(credits[i], 800, y + i * 44, i == 0 || i == credits.Length - 1 ? 44 : (i == credits.Length - 3 ? 18 : 26), i == 0 || i == credits.Length - 1 ? Ui.Amber : Ui.Cream, 0.5f, 0, "Segoe Print");
                if (Age > 20) Ui.Button("Retour au menu", 800, 840, 360, 62, () => g.ToMenu(), Ui.Teal);
            }
        }
        public override void Key(Keys k) { if ((k == Keys.Enter || k == Keys.Escape) && Age > 1) { if (Age < 15) { Age = 15; g.CineMother = true; } else if (Age > 20) g.ToMenu(); } }
    }
}
