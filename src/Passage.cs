// La fin d'un chapitre : on va jusqu'à la porte, on la pousse, et on passe de l'autre côté.
using System;
using System.Windows.Forms;

namespace Nameless
{
    class Passage : Screen
    {
        const float Length = 4.6f;
        readonly Action then;
        readonly string from;
        readonly float doorX, doorZ, dirX, dirZ;
        float x0, z0, y0, yaw0, pitch0, lastX, lastZ;
        bool started, reached, opened, done;

        public Passage(Game g, string from, Action then) : base(g)
        {
            this.from = from; this.then = then; CanCancel = false;
            dirZ = -1;
            if (from == "hopital") doorZ = -2.4f;
            else if (from == "gare") doorZ = -3.6f;
            else if (from == "port") { doorX = -12.7f; doorZ = 6.2f; dirX = -1; dirZ = 0; }
            else doorZ = -6.85f; // la porte du fond des salles
        }

        static float Ease(float v) { v = Math.Max(0, Math.Min(1, v)); return v * v * v * (v * (v * 6 - 15) + 10); }
        static float Mix(float a, float b, float k) { return a + (b - a) * k; }

        public override void Update(float dt)
        {
            base.Update(dt);
            var c = g.Cam;
            if (!started)
            {
                started = true;
                x0 = lastX = c.X; z0 = lastZ = c.Z; y0 = c.Y; yaw0 = c.Yaw; pitch0 = c.Pitch;
                g.Passing = 0;
            }
            float t = Age;
            float aim = (float)(Math.Atan2(dirX, -dirZ) * 180 / Math.PI);
            float turn = ((aim - yaw0) % 360 + 540) % 360 - 180;
            float px = doorX - dirX * 2.1f, pz = doorZ - dirZ * 2.1f;          // devant la porte
            float qx = doorX - dirX * 0.22f, qz = doorZ - dirZ * 0.22f;        // sur le seuil

            float a = Ease(t / 1.2f), b = Ease((t - 2.2f) / 1.9f);
            float x = Mix(Mix(x0, px, a), qx, b), z = Mix(Mix(z0, pz, a), qz, b);
            if (from == "gare" && z0 > -1.7f) x += (float)Math.Sin(Math.PI * a) * (x0 < 0 ? -0.9f : 0.9f); // on contourne l'horloge
            float moved = (float)Math.Sqrt((x - lastX) * (x - lastX) + (z - lastZ) * (z - lastZ));
            lastX = x; lastZ = z;
            g.Step(moved);                                                     // les pas et les bras suivent
            c.X = x; c.Z = z;
            float bob = (float)Math.Sin(t * 8.4f) * 0.03f * Math.Min(1, moved / Math.Max(0.001f, dt) / 1.5f);
            bool stairs = from == "hopital";
            c.Y = Mix(y0, 1.65f, a) + bob - (stairs ? b * 0.75f : 0);
            c.Yaw = yaw0 + turn * Ease(t / 0.95f);
            c.Pitch = Mix(pitch0, -3, a) - (float)Math.Sin(Math.PI * Math.Min(1, b)) * (stairs ? 4 : -3) - (stairs ? b * 22 : 0);
            c.Roll = (float)Math.Sin(t * 4.2f) * 0.7f * b;
            c.Fov = 68 - Ease((t - 2.4f) / 1.8f) * 13;

            if (!reached && t > 1.15f) { reached = true; Hands.Grab(""); }        // la main part vers la porte
            if (!opened && t > 1.45f) { opened = true; Audio.Play("porte"); }
            g.Passing = Ease((t - 1.45f) / 1.3f);
            if (t > Length && !done) Leave();
        }

        void Leave()
        {
            done = true;
            g.Passing = -1; g.Cam.Roll = 0; g.Cam.Fov = 68;
            g.Pop(this);
            then();
        }

        public override void Draw()
        {
            float t = Age;
            float left = -Gfx.OffX / Gfx.Scale, top = -Gfx.OffY / Gfx.Scale, width = Gfx.W / Gfx.Scale;
            bool stairs = from == "hopital";
            var light = stairs ? new Col(0.55f, 0.75f, 1f, 1) : new Col(1f, 0.86f, 0.55f, 1);

            // la lumière qui vient de l'autre côté
            float glow = Ease((t - 1.6f) / 2.2f);
            for (int i = 0; i < 9; i++)
                Gfx.Circle(800, 450, 70 + i * 75 * (0.4f + glow), light.Alpha(glow * 0.035f * (stairs ? 0.5f : 1)));

            // des éclats de souvenirs aspirés par l'ouverture
            var r = new Random(19);
            float swarm = Ease((t - 1.5f) / 1f);
            for (int i = 0; i < 90; i++)
            {
                double angle = r.NextDouble() * Math.PI * 2;
                float k = (float)((t * (0.35 + r.NextDouble() * 0.45) + r.NextDouble()) % 1);
                float far = 60 + (1 - k) * (1 - k) * 880, near = Math.Max(30, far - 16 - k * 60);
                double twist = angle + k * 0.9;
                Gfx.Line(800 + (float)Math.Cos(twist) * far, 450 + (float)Math.Sin(twist) * far * 0.65f,
                         800 + (float)Math.Cos(twist + 0.05) * near, 450 + (float)Math.Sin(twist + 0.05) * near * 0.65f,
                         1.2f + k * 2.6f, light.Alpha(swarm * k * 0.8f));
            }

            // l'éblouissement, puis le noir
            float flash = Ease((t - 3.3f) / 0.75f), night = Ease((t - 4.0f) / 0.55f);
            if (!stairs) Gfx.Full(new Col(1, 0.97f, 0.9f, flash));
            else Gfx.Full(new Col(0.02f, 0.02f, 0.05f, flash));
            Gfx.Full(new Col(0x0b0918).Alpha(night));

            float bar = 105 * Ease(t / 0.6f);
            Gfx.Rect(left, top, width, bar - top, new Col(0, 0, 0, 1));
            Gfx.Rect(left, 900 - bar, width, bar - top, new Col(0, 0, 0, 1));
        }

        public override void Key(Keys k) { if ((k == Keys.Enter || k == Keys.Escape) && Age > 0.5f && !done) Leave(); }
    }
}
