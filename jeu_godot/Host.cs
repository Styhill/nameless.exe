// La partie du jeu qui dépendait de Windows Forms : démarrage, clavier, souris, fenêtre, captures.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Nameless
{
    static partial class Gfx
    {
        public static View3D View;

        public static void Init() { Shapes.Init(); }

        public static void Draw3D(Scene s, Camera cam, float memory, float time, float daze, float flash)
        {
            Canvas2D.Clear();
            GL.Flat = false;
            View.Draw(s, cam, memory, time, daze, flash);
        }

        static Bitmap Grab(PixelFormat format)
        {
            Godot.RenderingServer.ForceDraw(false);
            var img = View.Viewport.GetTexture().GetImage();
            img.Convert(Godot.Image.Format.Rgba8);
            var px = img.GetData();
            for (int i = 0; i < px.Length; i += 4) { byte r = px[i]; px[i] = px[i + 2]; px[i + 2] = r; px[i + 3] = 255; }
            var bmp = new Bitmap(img.GetWidth(), img.GetHeight(), PixelFormat.Format32bppRgb);
            var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            if (format == PixelFormat.Format32bppRgb) return bmp;
            var other = bmp.Clone(new Rectangle(0, 0, bmp.Width, bmp.Height), format);
            bmp.Dispose();
            return other;
        }

        public static Bitmap Frame() { return Grab(PixelFormat.Format32bppRgb); }
        public static Bitmap Capture() { return Grab(PixelFormat.Format24bppRgb); }
    }

    partial class Game
    {
        public Main Host;
        IEnumerator<int> bot;
        int wait;

        public void Dispose() { Audio.Stop(); }
        public void Quit() { SaveProfile(); Host.GetTree().Quit(); }

        public void ToggleFullscreen()
        {
            Fullscreen = Godot.DisplayServer.WindowGetMode() != Godot.DisplayServer.WindowMode.Fullscreen;
            Godot.DisplayServer.WindowSetMode(Fullscreen ? Godot.DisplayServer.WindowMode.Fullscreen : Godot.DisplayServer.WindowMode.Windowed);
        }

        void Capture(bool on)
        {
            if (on == captured) return;
            captured = on;
            Godot.Input.MouseMode = on ? Godot.Input.MouseModeEnum.Captured : Godot.Input.MouseModeEnum.Visible;
        }

        public void Start(string saves, bool gallery)
        {
            SaveSystem.Init(Testing ? Path.Combine(testDir, "souvenirs") : saves);
            Gfx.Init();
            Audio.Start();
            LoadProfile();
            if (Testing) Audio.Volume = 0;
            Gfx.Resize(Host.Size.X, Host.Size.Y);
            ToMenu();
            if (!Testing) return;
            var b = new Bot(this, testDir);
            bot = (gallery ? b.Portraits() : b.Run()).GetEnumerator();
        }

        // une image de jeu ; faux quand l'essai automatique a fini
        public bool Tick(float delta)
        {
            float dt = Testing ? 1 / 30f : Math.Min(0.05f, delta);
            Gfx.Resize(Host.Size.X, Host.Size.Y);
            Update(dt);
            Gfx.View.HideRain = CineInside;
            Render(true);
            if (bot != null && --wait <= 0)
            {
                if (!bot.MoveNext()) return false;
                wait = bot.Current;
            }
            return true;
        }

        public void Press(Keys k, bool echo)
        {
            bool repeat = !down.Add(k) || echo;
            OnKey(k, repeat);
        }
        public void Release(Keys k) { down.Remove(k); }
        public void Type(char c) { if (Top != null) Top.Char(c); }
        public void Point(float x, float y) { Ui.MouseX = (x - Gfx.OffX) / Gfx.Scale; Ui.MouseY = (y - Gfx.OffY) / Gfx.Scale; }

        public void Click(float x, float y)
        {
            Point(x, y);
            if (Top != null) { if (!captured) Ui.Click(Ui.MouseX, Ui.MouseY); return; }
            if (Line != null) { if (Line.Options != null) Ui.Click(Ui.MouseX, Ui.MouseY); else Advance(); return; }
            if (inGame) Act();
        }

        public void Look(float dx, float dy)
        {
            if (!captured) return;
            Cam.Yaw += dx * 0.12f * Sensitivity;
            Cam.Pitch = Math.Max(-65, Math.Min(60, Cam.Pitch - dy * 0.12f * Sensitivity * (InvertY ? -1 : 1)));
        }

        public void LostFocus()
        {
            down.Clear();
            if (inGame && !Testing && screens.Count == 0) Push(new Pause(this));
            Capture(false);
        }

        public void Closing() { if (!Testing && inGame && !Has("fini")) Autosave(); SaveProfile(); }
    }
}
