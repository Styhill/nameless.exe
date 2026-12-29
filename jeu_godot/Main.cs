// Point d'entrée sous Godot.
using System;
using System.IO;
using Godot;
using Keys = System.Windows.Forms.Keys;

namespace Nameless
{
    public partial class Main : Node3D
    {
        Game game;
        string testDir;
        public Vector2I Size { get { var s = GetViewport().GetVisibleRect().Size; return new Vector2I((int)s.X, (int)s.Y); } }

        public override void _Ready()
        {
            try
            {
                var args = OS.GetCmdlineUserArgs();
                bool gallery = false;
                for (int i = 0; i + 1 < args.Length; i++)
                    if (args[i] == "--test" || args[i] == "--galerie") { testDir = Path.GetFullPath(args[i + 1]); gallery = args[i] == "--galerie"; }

                var ui = new CanvasLayer { Layer = 2 };
                AddChild(ui);
                Canvas2D.Init(ui);
                Gfx.View = new View3D(this);
                GetTree().AutoAcceptQuit = false;
                if (testDir != null) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);

                game = new Game(testDir) { Host = this, Gallery = gallery };
                game.Start(SaveFolder(), gallery);
            }
            catch (Exception e) { Fail(e); }
        }

        // les polaroïds sont partagés avec la version d'origine du jeu quand ils sont à côté
        static string SaveFolder()
        {
            if (OS.HasFeature("editor")) return Path.Combine(ProjectSettings.GlobalizePath("res://"), "souvenirs");
            string here = Path.GetDirectoryName(OS.GetExecutablePath());
            string above = Path.Combine(Path.GetDirectoryName(here) ?? here, "souvenirs");
            return Directory.Exists(above) ? above : Path.Combine(here, "souvenirs");
        }

        public override void _ExitTree() { Canvas2D.Free(); }

        void Fail(Exception e)
        {
            if (testDir != null) { Directory.CreateDirectory(testDir); File.WriteAllText(Path.Combine(testDir, "erreur.txt"), e.ToString()); }
            else OS.Alert(e.Message + "\n\n" + e.StackTrace, "Nameless — erreur");
            GD.PrintErr(e.ToString());
            game = null;
            GetTree().Quit(1);
        }

        public override void _Process(double delta)
        {
            if (game == null) return;
            try { if (!game.Tick((float)delta)) { game.Dispose(); game = null; GetTree().Quit(); } }
            catch (Exception e) { Fail(e); }
        }

        public override void _Input(InputEvent e)
        {
            if (game == null || testDir != null) return;
            try
            {
                var key = e as InputEventKey;
                var motion = e as InputEventMouseMotion;
                var click = e as InputEventMouseButton;
                if (key != null)
                {
                    var k = Translate(key.Keycode);
                    if (key.Pressed && key.Keycode == Key.F4 && key.AltPressed) { game.Quit(); return; }
                    if (key.Pressed)
                    {
                        if (k != Keys.None) game.Press(k, key.Echo);
                        if (key.Unicode >= 32) game.Type((char)key.Unicode);
                        else if (k == Keys.Back) game.Type('\b');
                        else if (k == Keys.Enter) game.Type('\r');
                        else if (k == Keys.Escape) game.Type((char)27);
                    }
                    else if (k != Keys.None) game.Release(k);
                }
                else if (motion != null) { game.Look(motion.Relative.X, motion.Relative.Y); game.Point(motion.Position.X, motion.Position.Y); }
                else if (click != null && click.Pressed && click.ButtonIndex == MouseButton.Left) game.Click(click.Position.X, click.Position.Y);
            }
            catch (Exception ex) { Fail(ex); }
        }

        static Keys Translate(Key k)
        {
            if (k >= Key.A && k <= Key.Z) return Keys.A + (int)(k - Key.A);
            if (k >= Key.Key0 && k <= Key.Key9) return Keys.D0 + (int)(k - Key.Key0);
            if (k >= Key.Kp0 && k <= Key.Kp9) return Keys.NumPad0 + (int)(k - Key.Kp0);
            if (k >= Key.F1 && k <= Key.F12) return Keys.F1 + (int)(k - Key.F1);
            switch (k)
            {
                case Key.Escape: return Keys.Escape;
                case Key.Enter: case Key.KpEnter: return Keys.Enter;
                case Key.Space: return Keys.Space;
                case Key.Tab: return Keys.Tab;
                case Key.Backspace: return Keys.Back;
                case Key.Delete: return Keys.Delete;
                case Key.Shift: return Keys.ShiftKey;
                case Key.Ctrl: return Keys.ControlKey;
                case Key.Left: return Keys.Left;
                case Key.Right: return Keys.Right;
                case Key.Up: return Keys.Up;
                case Key.Down: return Keys.Down;
                case Key.Home: return Keys.Home;
                case Key.End: return Keys.End;
                case Key.Pageup: return Keys.PageUp;
                case Key.Pagedown: return Keys.PageDown;
                default: return Keys.None;
            }
        }

        public override void _Notification(int what)
        {
            if (game == null) return;
            if (what == NotificationWMCloseRequest) { game.Closing(); game.Dispose(); GetTree().Quit(); game = null; }
            else if (what == NotificationApplicationFocusOut && testDir == null) game.LostFocus();
        }
    }
}
