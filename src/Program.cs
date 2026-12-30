// Fenêtre, boucle de jeu, déplacements, dialogues.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Nameless
{
#if !GODOT // sous Godot, la fenêtre et la boucle sont dans jeu_godot/Main.cs
    class Window : Form
    {
        protected override CreateParams CreateParams
        {
            get { var p = base.CreateParams; p.ClassStyle |= 0x20 | 0x1 | 0x2; return p; } // contexte OpenGL dédié
        }
        public Window()
        {
            SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
            KeyPreview = true;
        }
        protected override bool ProcessDialogKey(Keys keyData) { return false; }
        protected override bool IsInputKey(Keys keyData) { return true; }
    }

    static class Program
    {
        public static uint OutputFbo = 0;

        [STAThread]
        static int Main(string[] args)
        {
            string testDir = null;
            bool gallery = false, exportOnly = false;
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "--test" || args[i] == "--galerie" || args[i] == "--demo" || args[i] == "--export") { exportOnly = args[i] == "--export"; testDir = Path.GetFullPath(args[i + 1]); gallery = args[i] == "--galerie"; if (args[i] == "--demo") Audio.Offline = true; }
            try
            {
                GL.SetProcessDPIAware();
                Application.EnableVisualStyles();
                using (var game = new Game(testDir) { Gallery = gallery, Exporting = exportOnly }) return game.Run();
            }
            catch (Exception e)
            {
                if (testDir != null) { Directory.CreateDirectory(testDir); File.WriteAllText(Path.Combine(testDir, "erreur.txt"), e.ToString()); return 1; }
                MessageBox.Show(e.Message + "\n\n" + e.StackTrace, "Nameless — erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }

#endif

    class Step
    {
        public string Who, Text; public string[] Options; public Action<int> Pick; public Action Run;
    }

    partial class Game : IDisposable
    {
#if !GODOT
        readonly Window form = new Window();
        IntPtr dc;
#endif
        readonly string testDir;
        public bool Testing { get { return testDir != null; } }
        public bool Gallery, Exporting;

        public GameState State = new GameState();
        public Scene Scene;
        public readonly Camera Cam = new Camera();
        readonly List<Screen> screens = new List<Screen>();
        readonly Queue<Step> talk = new Queue<Step>();
        readonly List<KeyValuePair<float, Action>> timers = new List<KeyValuePair<float, Action>>();
        readonly HashSet<Keys> down = new HashSet<Keys>();
        public Interact Target;
        bool inGame, captured, cursorHidden;
        float time, shownMemory, typed, stepDist, toastTime, hintTime, flash;
        string toast = "";

        public float Sensitivity = 1f; public bool InvertY, Fullscreen;
        public float MenuMemory; public string MenuName = ""; public bool HasAutosave;
        public float Passing = -1; // porte poussée pendant un changement de chapitre (0 à 1)
        public void Step(float metres) { stepDist += metres; if (stepDist > 1.5f) { stepDist -= 1.496f; Audio.Play("pas"); } }
        public float CineCarZ, CineTruckZ, CineTruckShift, CineSteer; public bool CineInside, CineMother;

        public Game(string testDir)
        {
            this.testDir = testDir;
        }

#if !GODOT
        public void Dispose() { Audio.Stop(); form.Dispose(); }
#endif

        public const int Total = 18;
        public float MemoryLevel { get { return Math.Min(1f, State.MemoryCount / (float)Total); } }
        public Screen Top { get { return screens.Count > 0 ? screens[screens.Count - 1] : null; } }
        public Step Line { get { return talk.Count > 0 && talk.Peek().Run == null ? talk.Peek() : null; } }
        public bool Busy { get { return screens.Count > 0 || talk.Count > 0; } }

        // ---------------------------------------------------------- services utilisés par l'histoire
        public bool Has(string flag) { return State.Flags.Contains(flag); }
        public void Set(string flag) { State.Flags.Add(flag); }
        public void Push(Screen s) { screens.Add(s); down.Clear(); }
        public void Pop(Screen s) { screens.Remove(s); }
        public void Say(string who, string text) { talk.Enqueue(new Step { Who = who, Text = text }); }
        public void Do(Action a) { talk.Enqueue(new Step { Run = a }); }
        public void Choice(string prompt, string[] options, Action<int> pick) { talk.Enqueue(new Step { Who = "", Text = prompt, Options = options, Pick = pick }); }
        public void Later(float seconds, Action a) { timers.Add(new KeyValuePair<float, Action>(time + seconds, a)); }
        public void Toast(string s) { toast = s; toastTime = 4; }

        public void Recover(int n)
        {
            Set("mem" + n);
            Audio.Play("souvenir");
            Push(new MemoryScreen(this, n));
            UpdateMenuFromState();
            Autosave();
        }

        public static string Normalize(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (char.IsLetter(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToUpperInvariant(c));
            return sb.ToString();
        }

        // ---------------------------------------------------------- parties
        void UpdateMenuFromState()
        {
            MenuMemory = MemoryLevel; MenuName = State.Name; SaveProfile();
        }

        public void SaveProfile()
        {
            var ci = CultureInfo.InvariantCulture;
            SaveSystem.SaveProfile(new Dictionary<string, string>
            {
                { "memoire", MenuMemory.ToString(ci) }, { "nom", MenuName }, { "volume", Audio.Volume.ToString(ci) },
                { "souris", Sensitivity.ToString(ci) }, { "musique", Audio.MusicVolume.ToString(ci) }, { "voix", Audio.VoiceVolume.ToString(ci) }, { "inverseY", InvertY ? "1" : "0" }, { "style", Gfx.Realistic ? "reel" : "dessin" }, { "pleinecran", Fullscreen ? "1" : "0" }
            });
        }

        void LoadProfile()
        {
            var p = SaveSystem.LoadProfile();
            var ci = CultureInfo.InvariantCulture;
            string v; float f;
            if (p.TryGetValue("memoire", out v) && float.TryParse(v, NumberStyles.Float, ci, out f)) MenuMemory = Math.Max(0, Math.Min(1, f));
            if (p.TryGetValue("nom", out v)) MenuName = v;
            if (p.TryGetValue("volume", out v) && float.TryParse(v, NumberStyles.Float, ci, out f)) Audio.Volume = Math.Max(0, Math.Min(1, f));
            if (p.TryGetValue("musique", out v) && float.TryParse(v, NumberStyles.Float, ci, out f)) Audio.MusicVolume = Math.Max(0, Math.Min(1, f));
            if (p.TryGetValue("voix", out v) && float.TryParse(v, NumberStyles.Float, ci, out f)) Audio.VoiceVolume = Math.Max(0, Math.Min(1, f));
            if (p.TryGetValue("souris", out v) && float.TryParse(v, NumberStyles.Float, ci, out f)) Sensitivity = Math.Max(0.2f, Math.Min(3, f));
            InvertY = p.TryGetValue("inverseY", out v) && v == "1";
            Gfx.Realistic = !(p.TryGetValue("style", out v) && v == "dessin");
            if (p.TryGetValue("pleinecran", out v) && v == "1" && !Testing) ToggleFullscreen();
            HasAutosave = SaveSystem.Load(SaveSystem.Auto) != null;
        }

        public GameState Snapshot()
        {
            State.Scene = Scene.Key; State.X = Cam.X; State.Z = Cam.Z; State.Yaw = Cam.Yaw;
            State.Label = Scene.Title;
            State.When = DateTime.Now.ToString("dd/MM HH:mm");
            return State;
        }

        void Autosave()
        {
            if (!inGame || Scene == null || Scene.Key == "prologue" || Scene.Key == "fin") return;
            SaveSystem.Save(SaveSystem.Auto, Snapshot(), null);
            HasAutosave = true;
        }

        void Reset()
        {
            Passing = -1; screens.Clear(); talk.Clear(); timers.Clear(); down.Clear(); Voice.Hush(); Hands.Inspecting = null; spoken = null; mood = null; moodTime = 0;
            toastTime = hintTime = 0; Target = null; Cam.Roll = 0;
        }

        void Enter(string key)
        {
            if (Scene != null) Scene.Free();
            Scene = Levels.Build(key, this);
            Scene.Cam = Cam;
            switch (key)
            {
                case "prologue": case "crash": Scene.FloorMaterial = 5; break;
                case "hopital": case "cafe": Scene.FloorMaterial = 4; break;
                case "gare": case "port": case "phare": Scene.FloorMaterial = 2; break;
                case "fin": Scene.FloorMaterial = 6; break;
                default: Scene.FloorMaterial = 1; break;
            }
            Cam.X = Scene.SpawnX; Cam.Z = Scene.SpawnZ; Cam.Y = 1.65f; Cam.Yaw = Scene.SpawnYaw; Cam.Pitch = 0; Cam.Roll = 0; Cam.Fov = 68;
            Audio.Ambience(Scene.Ambience);
        }

        // fondu avec titre, puis changement de lieu
        public void Goto(string key, string title, bool heartbeat = false)
        {
            if (heartbeat) Audio.Play("coeur");
            var link = Scene != null ? Bridge.Find(Scene.Key, key) : null;
            bool dark = link != null || (Scene != null && Scene.Key == "prologue"); // on sort d'un écran noir
            Action travel = () => Push(new TitleCard(this, title, () =>
            {
                talk.Clear(); timers.Clear();
                Enter(key);
                inGame = true;
                Autosave();
                if (key == "crash" || key == "hopital") screens.Insert(0, new WakeUp(this, key == "hopital"));
                if (key == "crash") { Say("Moi", "…"); Say("Moi", "La pluie. Du verre. Ma tête. Là, sur la route, une lumière bleue : un téléphone."); }
                if (key == "hopital") Say("Moi", "Un plafond. Une odeur de désinfectant. Il fait nuit. Qui… suis-je ?");
                if (key == "gare") Say("Moi", "La porte de l'école donne sur un quai. Les dessins, dehors, sont un peu moins flous.");
                if (key == "maison") Say("Moi", "La porte n'est pas fermée. Elle ne l'a jamais été.");
                if (Chapters.Has(key)) Say("Moi", Chapters.Get(key).Arrival);
            }, 3.6f, dark));
            // d'abord ce qui mène d'un lieu à l'autre, puis le carton du chapitre
            if (link != null) Push(new Passage(this, link[0], () => Push(new Bridge(this, link, travel))));
            else travel();
        }

        public void NewGame(bool female = false)
        {
            Reset();
            State = new GameState { Female = female };
            Gender.Female = female;
            MenuMemory = 0; MenuName = ""; SaveProfile();
            CineMother = false; CineInside = false; CineSteer = 0; CineCarZ = 0; CineTruckZ = -400;
            inGame = true;
            Enter("prologue");
            Push(new Prologue(this));
        }

        public void LoadState(GameState s)
        {
            Reset();
            State = GameState.Parse(s.Serialize());
            Gender.Female = State.Female;
            inGame = true;
            Enter(State.Scene);
            if (!Scene.Blocked(State.X, State.Z, 0.3f)) { Cam.X = State.X; Cam.Z = State.Z; Cam.Yaw = State.Yaw; }
            UpdateMenuFromState();
            Push(new TitleCard(this, "Vous vous souvenez\n" + Scene.Title, null, 2.2f));
        }

        public void Continue()
        {
            var s = SaveSystem.Load(SaveSystem.Auto);
            if (s != null) LoadState(s);
        }

        public void ToMenu()
        {
            if (inGame && !Has("fini")) Autosave();
            Reset();
            inGame = false;
            Enter("port");
            Audio.Ambience("mer");
            Push(new MainMenu(this));
        }

        public void StartEnding()
        {
            Set("fini");
            UpdateMenuFromState();
            Autosave();
            CineMother = false;
            Enter("fin");
            Push(new Epilogue(this));
        }

        // quel morceau pour ce moment ?
        Step spoken;
        string mood; float moodTime;

        string Chapter
        {
            get { return Scene.Key == "hopital" ? "hop" : (Scene.Key == "crash" || Scene.Key == "prologue" || Scene.Key == "fin" ? "maison" : Scene.Key); }
        }

        void Direct(float dt)
        {
            moodTime -= dt;
            Screen top = Top;
            if (!inGame) { Audio.SetMusic("menu"); Audio.Hushed = false; return; }
            if (top is Pause || top is Options || top is Journal || top is Wall) return;
            string want;
            if (top is Prologue) want = ((Prologue)top).Crashed ? null : "route";
            else if (top is Epilogue) want = "aube";
            else if (Scene.Key == "crash") want = Has("tel") ? "urgence" : "crash";
            else if (top is MemoryScreen) want = "souvenir";
            else if (top is TimelinePuzzle || top is PostcardScreen || (top is TextPrompt && Scene.Key == "maison")) want = "revelation";
            else if (top is Keypad || top is ClockPuzzle || top is TextPrompt || top is Puzzle) want = Chapter + "_enigme";
            else
            {
                var line = Line;
                if (line != null && line.Who != "Moi") { mood = Chapter + (line.Options != null ? "_enigme" : "_rencontre"); moodTime = 5; }
                if (Scene.Key == "maison" && Has("mem8")) want = "revelation";
                else want = moodTime > 0 && mood != null && mood.StartsWith(Chapter) ? mood : Chapter + "_calme";
            }
            Audio.SetMusic(want);
            // près des cloches, la musique se tait pour qu'on les entende
            Audio.Hushed = Scene.Key == "port" && Has("mem5") && !Has("mem6") && Math.Abs(Cam.X) < 3.5f && Cam.Z > 1.5f && Cam.Z < 7;
        }

        public void TakePhoto()
        {
            if (!inGame || Scene.Key == "prologue" || Scene.Key == "fin") return;
            var shot = PolaroidShot.Portrait(this);
            Push(new PolaroidShot(this, shot));
        }

#if !GODOT
        public void Quit() { SaveProfile(); form.Close(); }

        public void ToggleFullscreen()
        {
            Fullscreen = !(form.FormBorderStyle == FormBorderStyle.None);
            if (Fullscreen)
            {
                form.WindowState = FormWindowState.Normal;
                form.FormBorderStyle = FormBorderStyle.None;
                form.Bounds = System.Windows.Forms.Screen.FromControl(form).Bounds;
            }
            else
            {
                form.FormBorderStyle = FormBorderStyle.Sizable;
                form.ClientSize = new Size(1280, 720);
                var area = System.Windows.Forms.Screen.FromControl(form).WorkingArea;
                form.Location = new Point(area.X + (area.Width - form.Width) / 2, area.Y + (area.Height - form.Height) / 2);
            }
        }

        // ---------------------------------------------------------- boucle
        public int Run()
        {
            form.Text = "Nameless";
            form.ClientSize = new Size(1280, 720);
            form.MinimumSize = new Size(800, 500);
            form.StartPosition = FormStartPosition.CenterScreen;
            form.BackColor = Color.Black;
            try { form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (ArgumentException) { }
            form.Show();
            SaveSystem.Init(Testing ? Path.Combine(testDir, "souvenirs") : null);
            dc = GL.Init(form.Handle);
            Gfx.Init();
            Audio.Start();
            LoadProfile();
            if (Testing && !Audio.Offline) Audio.Volume = 0;
            Hook();
            ToMenu();

            var clock = Stopwatch.StartNew();
            double last = 0;
            Film film = Audio.Offline ? new Film(testDir) : null;
            IEnumerator<int> bot = null;
            if (Testing)
            {
                var b = new Bot(this, testDir) { Camera = film };
                bot = (Exporting ? Export.Run(this, testDir) : film != null ? b.Demo() : (Gallery ? b.Portraits() : b.Run())).GetEnumerator();
            }
            int wait = 0;
            while (form.Visible && !form.IsDisposed)
            {
                Application.DoEvents();
                if (form.IsDisposed || !form.Visible) break;
                double now = clock.Elapsed.TotalSeconds;
                float dt = Testing ? 1 / 30f : (float)Math.Min(0.05, now - last);
                last = now;
                if (form.WindowState == FormWindowState.Minimized) { System.Threading.Thread.Sleep(50); continue; }
                Update(dt);
                Render(true);
                if (bot != null && --wait <= 0)
                {
                    if (!bot.MoveNext()) break;
                    wait = bot.Current;
                }
                if (film != null) film.Frame();
                GL.SwapBuffers(dc);
                if (!Testing && clock.Elapsed.TotalSeconds - now < 0.004) System.Threading.Thread.Sleep(4);
            }
            if (film != null) film.Dispose();
            if (!Testing && inGame && !Has("fini")) Autosave();
            Capture(false);
            return 0;
        }

        void Hook()
        {
            form.KeyDown += (o, e) => { e.Handled = true; if (e.KeyCode == Keys.F4 && e.Alt) { Quit(); return; } bool repeat = !down.Add(e.KeyCode); OnKey(e.KeyCode, repeat); };
            form.KeyUp += (o, e) => down.Remove(e.KeyCode);
            form.KeyPress += (o, e) => { e.Handled = true; if (Top != null) Top.Char(e.KeyChar); };
            form.MouseMove += (o, e) => { Ui.MouseX = (e.X - Gfx.OffX) / Gfx.Scale; Ui.MouseY = (e.Y - Gfx.OffY) / Gfx.Scale; };
            form.MouseDown += (o, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                if (Top != null) { if (!captured) Ui.Click((e.X - Gfx.OffX) / Gfx.Scale, (e.Y - Gfx.OffY) / Gfx.Scale); return; }
                if (Line != null) { if (Line.Options != null) Ui.Click((e.X - Gfx.OffX) / Gfx.Scale, (e.Y - Gfx.OffY) / Gfx.Scale); else Advance(); return; }
                if (inGame) Act();
            };
            form.Deactivate += (o, e) => { down.Clear(); if (inGame && !Testing && screens.Count == 0) Push(new Pause(this)); Capture(false); };
        }

#endif

        void OnKey(Keys k, bool repeat)
        {
            if (k == Keys.F11 && !repeat) { ToggleFullscreen(); SaveProfile(); return; }
            if (Top != null) { if (!repeat || k == Keys.Back) Top.Key(k); return; }
            if (repeat || !inGame) return;
            var line = Line;
            if (k == Keys.Escape) { Push(new Pause(this)); return; }
            if (line != null)
            {
                if (line.Options != null)
                {
                    int i = k >= Keys.D1 && k <= Keys.D9 ? k - Keys.D1 : (k >= Keys.NumPad1 && k <= Keys.NumPad9 ? k - Keys.NumPad1 : -1);
                    if (i >= 0 && i < line.Options.Length) Choose(i);
                }
                else if (k == Keys.E || k == Keys.Space || k == Keys.Enter) Advance();
                return;
            }
            if (k == Keys.E || k == Keys.Enter) Act();
            else if (k == Keys.Tab) Push(new Journal(this));
            else if (k == Keys.P || k == Keys.F5) TakePhoto();
            else if (k == Keys.H) { hintTime = 8; Voice.Say("Narrateur", Levels.Hint(this)); }
        }

        public void Act()
        {
            if (Target == null || Busy) return;
            var it = Target;
            string id = it.Id;
            if (id == "phone") Examine("telephone", 0, it.Use);
            else if (id == "billet" || id == "fiche") Examine(id, 0, it.Use);
            else if (id.Length > 1 && id[0] == 'o' && char.IsDigit(id[1]))
            {
                it.Use(); // ramassé, puis examiné
                int n = id[1] - '0';
                Examine(Scene.Key == "ecole" ? "crayon" : (Scene.Key == "cafe" ? "sucre" : (Scene.Key == "phare" ? "page" : "carte")), n, null);
            }
            else
            {
                Hands.Use(id, Scene.Key);
                it.Use();
            }
        }

        public void Examine(string kind, int number, Action then)
        {
            Push(new Inspect(this, kind, number) { Done = then });
        }

        public void Hold(Keys k, bool pressed) { if (pressed) down.Add(k); else down.Remove(k); } // essai automatique
        public void Advance()
        {
            var line = Line;
            if (line == null || line.Options != null) return;
            if (typed < line.Text.Length) { typed = line.Text.Length; return; }
            talk.Dequeue(); typed = 0;
        }

        public void Choose(int i)
        {
            var line = Line;
            if (line == null || line.Options == null) return;
            talk.Dequeue(); typed = 0;
            Audio.Play("clic");
            line.Pick(i);
        }

#if !GODOT
        void Capture(bool on)
        {
            captured = on;
            if (on != cursorHidden)
            {
                cursorHidden = on;
                if (on) { Cursor.Hide(); Cursor.Position = form.PointToScreen(new Point(form.ClientSize.Width / 2, form.ClientSize.Height / 2)); }
                else Cursor.Show();
            }
        }

#endif

        public void Update(float dt)
        {
            time += dt; Ui.Time = time; Ui.Dt = dt;
#if !GODOT
            Gfx.Resize(form.ClientSize.Width, form.ClientSize.Height);
#endif
            float goal = inGame ? MemoryLevel : MenuMemory;
            shownMemory += (goal - shownMemory) * Math.Min(1, dt * 1.2f);
            flash = Math.Max(0, flash - dt * 2.5f);

            for (int i = timers.Count - 1; i >= 0; i--)
                if (timers[i].Key <= time) { var a = timers[i].Value; timers.RemoveAt(i); a(); }

            if (Top != null) Top.Update(dt);
            while (screens.Count == 0 && talk.Count > 0 && talk.Peek().Run != null) talk.Dequeue().Run();

            Voice.PlayerName = State.Name;
            if (screens.Count == 0 && Line != spoken)
            {
                spoken = Line;
                if (spoken != null) Voice.Say(spoken.Who.Length == 0 ? "Narrateur" : spoken.Who, spoken.Text);
                else Voice.Hush();
            }
            Direct(dt);
            if (screens.Count == 0 && Line != null)
            {
                // le texte s'écrit au rythme de la voix
                float pace = Voice.Duration > 0.5f ? Line.Text.Length / Voice.Duration * 1.1f : 34;
                typed = Math.Min(Line.Text.Length, typed + dt * pace);
            }
            Scene.TalkingNpc = screens.Count == 0 && Line != null && typed < Line.Text.Length ? Line.Who : null;

            bool free = inGame && screens.Count == 0 && !(Line != null && Line.Options != null);
#if GODOT
            Capture(free && !Testing);
#else
            bool capture = free && !Testing && form.ContainsFocus && form.WindowState != FormWindowState.Minimized;
            if (capture && captured)
            {
                var centre = form.PointToScreen(new Point(form.ClientSize.Width / 2, form.ClientSize.Height / 2));
                var p = Cursor.Position;
                Cam.Yaw += (p.X - centre.X) * 0.12f * Sensitivity;
                Cam.Pitch -= (p.Y - centre.Y) * 0.12f * Sensitivity * (InvertY ? -1 : 1);
                Cam.Pitch = Math.Max(-65, Math.Min(60, Cam.Pitch));
                Cursor.Position = centre;
            }
            Capture(capture);
#endif

            if (inGame && !Busy) Move(dt);
            else if (!inGame)
            {
                Cam.X = 2; Cam.Y = 3.2f; Cam.Z = 9.5f; Cam.Yaw = (float)Math.Sin(time * 0.08) * 28; Cam.Pitch = -6; Cam.Roll = 0;
            }
            Hands.Update(dt, Cam.Yaw, stepDist);
            Target = inGame && !Busy ? FindTarget() : null;
            if (!Busy) { toastTime -= dt; hintTime -= dt; }
        }

        void Move(float dt)
        {
            float f = 0, s = 0;
            if (down.Contains(Keys.Z) || down.Contains(Keys.W) || down.Contains(Keys.Up)) f += 1;
            if (down.Contains(Keys.S) || down.Contains(Keys.Down)) f -= 1;
            if (down.Contains(Keys.D)) s += 1;
            if (down.Contains(Keys.Q) || down.Contains(Keys.A)) s -= 1;
            if (down.Contains(Keys.Right)) Cam.Yaw += 100 * dt;
            if (down.Contains(Keys.Left)) Cam.Yaw -= 100 * dt;
            if (f == 0 && s == 0) return;
            float speed = (down.Contains(Keys.ShiftKey) ? 5f : 3.2f) * (Scene.Key == "crash" ? 0.6f : 1) * dt;
            float len = (float)Math.Sqrt(f * f + s * s);
            double y = Cam.Yaw * Math.PI / 180;
            float dx = (float)(Math.Sin(y) * f + Math.Cos(y) * s) / len * speed;
            float dz = (float)(-Math.Cos(y) * f + Math.Sin(y) * s) / len * speed;
            float wantX = dx, wantZ = dz;
            var someone = Crowd.Move(Scene, Cam.X, Cam.Z, ref dx, ref dz); // on ne traverse personne
            if (someone != null)
            {
                float ax = someone.X - Cam.X, az = someone.Z - Cam.Z, d = (float)Math.Max(0.01, Math.Sqrt(ax * ax + az * az));
                float push = (wantX * ax + wantZ * az) / d / speed; // de face ou en frôlant
                if (push > 0.25f && someone.Bump(ax / d, az / d, push * (down.Contains(Keys.ShiftKey) ? 1.5f : 1))) Audio.Play("pas");
            }
            if (!Scene.Blocked(Cam.X + dx, Cam.Z, 0.3f, false)) Cam.X += dx;
            if (!Scene.Blocked(Cam.X, Cam.Z + dz, 0.3f, false)) Cam.Z += dz;
            stepDist += speed;
            Cam.Y = 1.65f + (float)Math.Sin(stepDist * 4.2) * 0.035f;
            if (stepDist > 1.5f) { stepDist -= 1.496f; Audio.Play("pas"); }
        }

        Interact FindTarget()
        {
            Interact best = null;
            double bestAngle = 32;
            double yaw = Cam.Yaw * Math.PI / 180;
            foreach (var it in Scene.Items)
            {
                string label = it.Label();
                if (string.IsNullOrEmpty(label)) continue;
                double dx = it.X - Cam.X, dz = it.Z - Cam.Z, d = Math.Sqrt(dx * dx + dz * dz);
                if (d > it.Reach) continue;
                double a = Math.Atan2(dx, -dz) - yaw;
                while (a > Math.PI) a -= 2 * Math.PI;
                while (a < -Math.PI) a += 2 * Math.PI;
                double vertical = Math.Atan2(it.Y - Cam.Y, Math.Max(0.2, d)) * 180 / Math.PI - Cam.Pitch;
                double angle = Math.Abs(a) * 180 / Math.PI + Math.Max(0, Math.Abs(vertical) - 22);
                if (angle < bestAngle) { bestAngle = angle; best = it; }
            }
            return best;
        }

        // ---------------------------------------------------------- affichage
        public void Render(bool ui)
        {
            float daze = 0;
            if (inGame && Scene.Key == "crash") daze = 0.55f + 0.2f * (float)Math.Sin(time * 2.2);
            var waking = screens.Find(x => x is WakeUp) as WakeUp;
            if (waking != null) daze = waking.Daze;
            Gfx.FirstPerson = inGame && waking == null && Scene.Key != "prologue" && Scene.Key != "fin";
            if (Hands.Inspecting != null) daze = 0;
            Gfx.Draw3D(Scene, Cam, shownMemory, time, daze, flash * 0.8f);
            Gfx.FirstPerson = false;
            Gfx.Begin2D();
            Ui.Clear();
            if (!ui) return;
            if (inGame && screens.Count == 0) Hud();
            if (screens.Count > 0)
            {
                // le menu principal et la pause restent visibles sous les sous-écrans opaques
                Top.Draw();
            }
        }

        void Hud()
        {
            var line = Line;
            if (line == null)
            {
                Gfx.Rect(30, 28, Gfx.TextWidth(Levels.Objective(this), 24) + 40, 72, new Col(0.05f, 0.04f, 0.13f, 0.62f));
                Gfx.Rect(30, 28, 6, 72, Ui.Amber);
                Gfx.Print(State.Name.Length > 0 ? State.Name : "???", 50, 32, 18, Ui.Amber, 0, 0, "Segoe Print");
                Gfx.Print(Levels.Objective(this), 50, 60, 24, Ui.Cream);
                for (int i = 0; i < Total; i++) Gfx.Circle(1560 - (Total - 1 - i) * 22, 48, 7, i < State.MemoryCount ? Ui.Amber : new Col(1, 1, 1, 0.18f));
                Gfx.Print("Tab : carnet   P : polaroïd   H : indice   Échap : pause", 1570, 68, 17, Ui.Cream.Alpha(0.55f), 1);
                Gfx.Circle(800, 450, Target != null ? 7 : 3, Target != null ? Ui.Amber : Ui.Cream.Alpha(0.7f));
                if (Target != null)
                {
                    string label = "E  ·  " + Target.Label();
                    float w = Gfx.TextWidth(label, 26) + 44;
                    Gfx.Rect(800 - w / 2, 490, w, 50, new Col(0.05f, 0.04f, 0.13f, 0.75f));
                    Gfx.Print(label, 800, 497, 26, Ui.Cream, 0.5f);
                }
                if (hintTime > 0) Gfx.Print("Indice : " + Levels.Hint(this), 800, 820, 26, Ui.Amber.Alpha(Math.Min(1, hintTime)), 0.5f, 0, "Segoe Print");
                if (toastTime > 0) Gfx.Print(toast, 800, 760, 30, Ui.Cream.Alpha(Math.Min(1, toastTime)), 0.5f, 0, "Segoe Print");
                return;
            }
            if (line.Options == null)
            {
                Gfx.Grad(180, 650, 1240, 220, new Col(0.08f, 0.07f, 0.2f, 0.9f), new Col(0.2f, 0.08f, 0.24f, 0.9f), new Col(0.06f, 0.05f, 0.14f, 0.94f), new Col(0.05f, 0.05f, 0.14f, 0.94f));
                Gfx.Rect(180, 650, 1240, 5, Ui.Amber);
                Gfx.Print(line.Who, 215, 668, 28, Ui.Amber, 0, 0, "Segoe Print", FontStyle.Bold);
                // le texte complet est mis en page une fois ; la révélation masque la suite
                float h = Gfx.Print(line.Text.Substring(0, (int)typed), 215, 725, 28, Ui.Cream, 0, 1170);
                if (typed >= line.Text.Length) Gfx.Print("E / clic ▸", 1390, 835, 18, Ui.Cream.Alpha(0.6f), 1);
            }
            else
            {
                Gfx.Full(new Col(0.03f, 0.02f, 0.1f, 0.45f));
                Gfx.Print(line.Text, 800, 470, 32, Ui.Cream, 0.5f, 0, "Segoe Print", FontStyle.Bold);
                Col[] c = { Ui.Amber, Ui.Teal, Ui.Coral };
                for (int i = 0; i < line.Options.Length; i++)
                {
                    int k = i;
                    Ui.Button((i + 1) + ".  " + line.Options[i], 800, 580 + i * 86, 720, 68, () => Choose(k), c[i % 3], (1 - MemoryLevel) * 0.25f, 40 + i, 28);
                }
            }
        }
    }
}
