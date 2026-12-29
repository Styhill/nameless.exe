// Le réveil : les paupières sont lourdes, il faut forcer pour ouvrir les yeux.
using System;
using System.Windows.Forms;

namespace Nameless
{
    class WakeUp : Screen
    {
        float open, speed, idle, held, rise = -1;
        int round, presses;
        readonly int rounds;
        readonly float fromX, fromY, fromZ, fromYaw, fromPitch, fromRoll;
        float toX, toZ, toYaw;

        public WakeUp(Game g, bool hospital) : base(g)
        {
            CanCancel = false;
            rounds = hospital ? 3 : 2;
            var c = g.Cam;
            toX = g.Scene.SpawnX; toZ = g.Scene.SpawnZ; toYaw = g.Scene.SpawnYaw;
            if (hospital) { fromX = -2.4f; fromY = 1.12f; fromZ = 7.75f; fromYaw = 8; fromPitch = 68; fromRoll = 5; }
            else { fromX = toX; fromY = 0.32f; fromZ = toZ; fromYaw = toYaw - 30; fromPitch = 34; fromRoll = 62; }
            c.X = fromX; c.Y = fromY; c.Z = fromZ; c.Yaw = fromYaw; c.Pitch = fromPitch; c.Roll = fromRoll;
        }

        // flou de la vue : fort quand les yeux s'ouvrent à peine
        public float Daze
        {
            get { return rise >= 0 ? Math.Max(0, 0.5f - rise * 0.3f) : 1.25f - round * 0.25f - open * 0.45f; }
        }

        public override void Update(float dt)
        {
            base.Update(dt);
            var c = g.Cam;
            if (rise >= 0) // on se redresse
            {
                rise += dt;
                float k = Math.Min(1, rise / 2.4f);
                k = k * k * (3 - 2 * k);
                open = Math.Min(1.25f, open + dt);
                c.X = fromX + (toX - fromX) * k;
                c.Z = fromZ + (toZ - fromZ) * k;
                c.Y = fromY + (1.65f - fromY) * k;
                c.Yaw = fromYaw + (toYaw - fromYaw) * k;
                c.Pitch = fromPitch * (1 - k) - (float)Math.Sin(k * Math.PI) * 12;
                c.Roll = fromRoll * (1 - k) + (float)Math.Sin(rise * 5) * (1 - k) * 5;
                if (rise >= 2.5f) { c.Roll = 0; g.Pop(this); }
                return;
            }
            c.Yaw = fromYaw + (float)Math.Sin(Age * 0.7) * 5;
            c.Pitch = fromPitch + (float)Math.Sin(Age * 0.9) * 3;
            idle += dt;
            // les paupières retombent d'elles-mêmes ; après un moment sans rien faire, elles cèdent seules
            float gravity = 2.3f - round * 0.55f;
            speed -= gravity * dt;
            if (idle > 5 || Age > 25) speed = 0.55f;
            speed = Math.Max(-1.1f, Math.Min(2.2f, speed));
            open += speed * dt;
            if (open < 0) { open = 0; speed = Math.Max(0, speed); }
            if (open > 0.82f)
            {
                held += dt;
                speed = Math.Max(speed, 0);
                open = Math.Min(1, open);
                if (held > 0.75f)
                {
                    round++; held = 0;
                    if (round >= rounds) { rise = 0; return; }
                    open = 0.08f; speed = -0.6f; // un grand clignement
                    Audio.Play("coeur", 0.7f);
                }
            }
            else held = 0;
        }

        void Effort()
        {
            if (rise >= 0 || Age < 0.3f) return;
            presses++;
            idle = 0;
            speed = Math.Max(speed, 0) + 0.95f;
            if (presses % 3 == 1) Audio.Play("coeur", 0.45f);
        }

        public override void Key(Keys k) { if (k == Keys.Space || k == Keys.E || k == Keys.Enter) Effort(); }

        public override void Draw()
        {
            Ui.Area("yeux", -400, -300, 2400, 1500, Effort);
            float o = Math.Max(0, open);
            float left = -Gfx.OffX / Gfx.Scale, top = -Gfx.OffY / Gfx.Scale, width = Gfx.W / Gfx.Scale, bottom = top + Gfx.H / Gfx.Scale;
            var black = new Col(0.015f, 0.008f, 0.02f, 1);
            var clear = black.Alpha(0);
            const int n = 90;
            for (int i = 0; i < n; i++) // les deux paupières, au bord courbe et flou
            {
                float x = left + width * i / n, w = width / n + 1;
                float u = (x + w / 2 - 800) / (width * 0.62f);
                float arch = (float)Math.Sqrt(Math.Max(0, 1 - u * u));
                float half = o * o * 620 * (0.35f + 0.65f * arch) + o * 70 * arch;
                float soft = 30 + 90 * o;
                float yTop = 450 - half, yBottom = 450 + half * 0.82f;
                if (yTop - top > 0) Gfx.Rect(x, top, w, yTop - top, black);
                Gfx.Grad(x, yTop, w, soft, black, black, clear, clear);
                if (bottom - yBottom > 0) Gfx.Rect(x, yBottom, w, bottom - yBottom, black);
                Gfx.Grad(x, yBottom - soft, w, soft, clear, clear, black, black);
            }
            if (rise < 0 && Age > 1)
            {
                float pulse = 0.65f + 0.35f * (float)Math.Sin(Age * 5);
                Gfx.Print("Appuyez sur ESPACE (ou cliquez) pour ouvrir les yeux", 800, 800, 28, Ui.Cream.Alpha(pulse), 0.5f, 0, "Segoe Print");
                for (int i = 0; i < rounds; i++) Gfx.Circle(800 + (i - (rounds - 1) / 2f) * 34, 860, 8, i < round ? Ui.Amber : new Col(1, 1, 1, 0.2f));
            }
        }
    }
}
