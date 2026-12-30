// La fin d'un chapitre : on va jusqu'à la porte, on prend la poignée, on ouvre et on passe.
using System;
using System.Windows.Forms;

namespace Nameless
{
    class Passage : Screen
    {
        const float Length = 6.6f;
        readonly Action then;
        readonly string from;
        readonly float doorX, doorZ, dirX, dirZ;
        float x0, z0, y0, yaw0, pitch0, lastX, lastZ;
        bool started, reached, opened, done;

        public Passage(Game g, string from, Action then) : base(g)
        {
            this.from = from; this.then = then; CanCancel = false;
            dirZ = -1;
            if (from == "hopital") doorZ = -2.34f;
            else if (from == "gare") doorZ = -3.65f;
            else if (from == "port") { doorX = -12.7f; doorZ = 6.2f; dirX = -1; dirZ = 0; }
            else doorZ = -6.84f; // la porte du fond des salles
        }

        static float Ease(float v) { v = Math.Max(0, Math.Min(1, v)); return v * v * v * (v * (v * 6 - 15) + 10); }
        static float Mix(float a, float b, float k) { return a + (b - a) * k; }

        // La course de la porte, de 0 à 1 : d'abord la poignée (jusqu'à 0,14), puis le battant.
        public static float Swing(float open)
        {
            float k = Math.Max(0, Math.Min(1, (open - 0.14f) / 0.86f));
            return k * k * (3 - 2 * k);
        }

        // porte de train : d'abord elle sort de la caisse, puis elle coulisse
        public static float DoorOut(float k) { return Math.Min(1, k / 0.3f); }
        public static float DoorSlide(float k) { return Math.Max(0, (k - 0.3f) / 0.7f); }

        // où se trouve la poignée, dans le monde, pour une porte ouverte à ce point
        void Handle(float open, out float x, out float y, out float z)
        {
            float k = Swing(open);
            if (from == "gare") { x = 0.09f + DoorSlide(k) * 0.6f; y = 1.15f; z = -3.65f + DoorOut(k) * 0.15f; return; }
            float hx, hz, lx, lz, angle;
            if (from == "port") { hx = -12.7f; hz = 5.3f; lx = 0.1f; y = 0.98f; lz = 0.72f; angle = -k * 100; }
            else if (from == "hopital") { hx = -0.8f; hz = -2.34f; lx = 1.3f; y = 1.15f; lz = 0.12f; angle = -k * 95; }
            else { hx = -0.8f; hz = -6.84f; lx = 1.3f; y = 1.15f; lz = 0.12f; angle = -k * 100; }
            double a = angle * Math.PI / 180;
            x = hx + lx * (float)Math.Cos(a) + lz * (float)Math.Sin(a);
            z = hz - lx * (float)Math.Sin(a) + lz * (float)Math.Cos(a);
        }

        // un point, à « back » mètres devant la porte et « side » mètres à droite de son axe
        void Stand(float back, float side, out float x, out float z)
        {
            x = doorX - dirX * back - dirZ * side;
            z = doorZ - dirZ * back + dirX * side;
        }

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

            // la main est à droite : on se place pour que la poignée tombe juste devant elle
            float side = from == "gare" ? -0.05f : (from == "port" ? 0.1f : 0.55f);
            float farX, farZ, nearX, nearZ, seeX, seeZ;
            Stand(from == "gare" ? 1.75f : 1.9f, side * 0.5f, out farX, out farZ); // on voit toute la porte
            Stand(0.85f, side, out nearX, out nearZ);                              // à portée de poignée
            Stand(from == "port" ? 0.85f : (from == "gare" ? 1.45f : 1.25f), from == "gare" ? -0.05f : 0.1f, out seeX, out seeZ); // devant l'ouverture, sans la franchir

            float a = Ease(t / 1.2f), n = Ease((t - 1.3f) / 0.7f), m = Ease((t - 3.8f) / 1.1f);
            // en tirant le battant, on recule d'un pas et on le suit du regard
            float pull = Ease((t - 2.5f) / 0.9f), backX, backZ;
            Stand(from == "port" ? 0.85f : 1.55f, side, out backX, out backZ);
            float x = Mix(Mix(Mix(Mix(x0, farX, a), nearX, n), backX, pull), seeX, m), z = Mix(Mix(Mix(Mix(z0, farZ, a), nearZ, n), backZ, pull), seeZ, m);
            if (from == "gare" && z0 > -1.7f) x += (float)Math.Sin(Math.PI * a) * (x0 < 0 ? -0.9f : 0.9f); // on contourne l'horloge
            float moved = (float)Math.Sqrt((x - lastX) * (x - lastX) + (z - lastZ) * (z - lastZ));
            lastX = x; lastZ = z;
            g.Step(moved);                                                     // les pas et les bras suivent
            c.X = x; c.Z = z;
            float bob = (float)Math.Sin(t * 8.4f) * 0.03f * Math.Min(1, moved / Math.Max(0.001f, dt) / 1.5f);
            c.Y = Mix(y0, 1.65f, a) + bob;
            c.Yaw = yaw0 + turn * Ease(t / 0.95f) - (from == "gare" || from == "port" ? 0 : 20 * pull * (1 - m));
            float look = n * (1 - Ease((t - 2.9f) / 0.8f));                    // les yeux vers la poignée
            // puis on lève les yeux vers ce qu'il y a derrière
            float sight = from == "hopital" ? -13 : (from == "port" ? 7 : -2);
            c.Pitch = Mix(Mix(pitch0, -3, a), sight, m) - look * (from == "port" ? 27 : 21);
            c.Roll = 0;
            c.Fov = 68 - Ease((t - 4.9f) / 1.7f) * 9;

            if (!reached && t > 2.0f) { reached = true; Audio.Play("clic"); }   // les doigts se ferment
            if (!opened && t > 2.45f) { opened = true; Audio.Play("porte"); }
            g.Passing = Ease((t - 2.1f) / 0.35f) * 0.14f + Math.Max(0, Math.Min(1, (t - 2.5f) / 1.5f)) * 0.86f;

            // la main va chercher la poignée, la suit le temps de tirer, puis la lâche
            float hx, hy, hz;
            Handle(g.Passing, out hx, out hy, out hz);
            float press = Ease((t - 2.1f) / 0.35f) * (1 - Ease((t - 2.9f) / 0.3f));
            Hands.Hold(c, hx, hy - press * 0.05f, hz,
                       Ease((t - 1.45f) / 0.55f) * (1 - Ease((t - 2.8f) / 0.35f)), Ease((t - 1.85f) / 0.2f));

            if (t > Length && !done) Leave();
        }

        void Leave()
        {
            done = true;
            Hands.Release();
            g.Passing = -1; g.Cam.Roll = 0; g.Cam.Fov = 68;
            g.Pop(this);
            then();
        }

        public override void Draw()
        {
            float t = Age;
            float left = -Gfx.OffX / Gfx.Scale, top = -Gfx.OffY / Gfx.Scale, width = Gfx.W / Gfx.Scale;

            // la spirale de souvenirs aspirés par l'ouverture : on voit le lieu suivant à travers
            var light = from == "hopital" ? new Col(0.55f, 0.75f, 1f, 1) : new Col(1f, 0.86f, 0.55f, 1);
            float glow = Ease((t - 3.5f) / 1.8f);
            for (int i = 0; i < 9; i++)
                Gfx.Circle(800, 450, 70 + i * 75 * (0.4f + glow), light.Alpha(glow * 0.016f));
            var r = new Random(19);
            float swarm = Ease((t - 3.4f) / 0.9f);
            for (int i = 0; i < 110; i++)
            {
                double angle = r.NextDouble() * Math.PI * 2;
                float k = (float)((t * (0.35 + r.NextDouble() * 0.45) + r.NextDouble()) % 1);
                float far = 60 + (1 - k) * (1 - k) * 880, near = Math.Max(30, far - 16 - k * 70);
                double twist = angle + k * 1.8; // ils tournent de plus en plus en approchant du centre
                Gfx.Line(800 + (float)Math.Cos(twist) * far, 450 + (float)Math.Sin(twist) * far * 0.65f,
                         800 + (float)Math.Cos(twist + 0.09) * near, 450 + (float)Math.Sin(twist + 0.09) * near * 0.65f,
                         1.3f + k * 2.8f, light.Alpha(swarm * k * 0.85f));
            }

            // on reste sur le seuil : un fondu final
            Gfx.Full(new Col(0x0b0918).Alpha(Ease((t - 6.0f) / 0.55f)));

            float bar = 105 * Ease(t / 0.6f);
            Gfx.Rect(left, top, width, bar - top, new Col(0, 0, 0, 1));
            Gfx.Rect(left, 900 - bar, width, bar - top, new Col(0, 0, 0, 1));
        }

        public override void Key(Keys k) { if ((k == Keys.Enter || k == Keys.Escape) && Age > 0.5f && !done) Leave(); }
    }
}
