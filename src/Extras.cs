// Les mains du héros (vues à la première personne) et le polaroïd de sauvegarde.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Nameless
{
    // Dessinées dans le repère de la caméra : l'œil est à l'origine et regarde vers -z.
    static class Hands
    {
        static readonly Col nail = new Col(0xc99a8c), skin = new Col(0xb07c64), sleeve = new Col(0x33415c), cuff = new Col(0x222c40);
        static float grab = -1, sway, lastYaw, phase, lastWalk, stride, cycle;
        static string item;
        const float Length = 1.35f;

        public static bool Busy { get { return grab >= 0; } }
        public static Inspect Inspecting; // objet tenu devant les yeux

        static float doorReach, doorGrip, doorX, doorY, doorZ; // la main droite sur une poignée

        // point du monde ramené dans le repère de l'œil ; reach et grip vont de 0 à 1
        public static void Hold(Camera c, float x, float y, float z, float reach, float grip)
        {
            float dx = x - c.X, dy = y - c.Y, dz = z - c.Z;
            double yaw = c.Yaw * Math.PI / 180, pitch = c.Pitch * Math.PI / 180;
            float rx = (float)(dx * Math.Cos(yaw) + dz * Math.Sin(yaw)), rz = (float)(-dx * Math.Sin(yaw) + dz * Math.Cos(yaw));
            doorX = rx;
            doorY = (float)(dy * Math.Cos(pitch) + rz * Math.Sin(pitch)) + 0.022f;  // la paume coiffe la poignée,
            doorZ = (float)(-dy * Math.Sin(pitch) + rz * Math.Cos(pitch)) + 0.037f; // les doigts s'enroulent autour
            doorReach = reach; doorGrip = grip;
        }

        public static void Release() { doorReach = 0; doorGrip = 0; }

        // take : "" pour simplement toucher, sinon l'objet qu'on emporte
        public static void Grab(string take) { grab = 0; item = take; }

        public static void Update(float dt, float yaw, float walk)
        {
            float turn = yaw - lastYaw; lastYaw = yaw;
            if (Math.Abs(turn) > 60) turn = 0;
            sway += (Math.Max(-1, Math.Min(1, turn / 6)) - sway) * Math.Min(1, dt * 6); // les mains traînent un peu
            phase = walk;
            // les bras balancent en opposition, un aller-retour tous les deux pas
            float step = walk - lastWalk; lastWalk = walk;
            if (step < -0.5f) step += 1.496f; // le compteur de pas vient de repartir
            if (step < 0 || step > 0.5f) step = 0;
            cycle += step * 2.1f;
            float speed = dt > 0 ? step / dt : 0;
            stride += (Math.Min(1.35f, speed / 3.2f) - stride) * Math.Min(1, dt * 7);
            if (grab >= 0 && (grab += dt) > Length) grab = -1;
        }

        // accélération puis freinage progressifs, comme un geste humain
        static float Ease(float v) { v = Math.Max(0, Math.Min(1, v)); return v * v * v * (v * (v * 6 - 15) + 10); }

        public static void Draw(float time)
        {
            if (Inspecting != null) { Inspecting.DrawItem(time); return; }
            float breath = (float)Math.Sin(time * 1.6f) * 0.006f, bob = (float)Math.Sin(phase * 4.2) * 0.012f;
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 0.31f - sway * 0.035f, y = -0.287f + breath + bob * s, z = -0.53f, curl = 0.45f;
                float swing = (float)Math.Sin(cycle) * s * stride;        // l'une avance quand l'autre recule
                z -= swing * 0.075f;
                y += swing * 0.022f + Math.Abs((float)Math.Cos(cycle)) * stride * 0.008f - stride * 0.022f;
                x -= s * Math.Max(0, swing) * 0.045f;                      // vers l'avant, la main rentre un peu
                curl += stride * 0.12f;
                float reach = 0, hold = 0;
                if (grab >= 0 && s > 0)
                {
                    float t = grab / Length;
                    reach = Ease(t / 0.3f) * (1 - Ease((t - 0.45f) / 0.3f));          // la main part…
                    hold = Ease((t - 0.45f) / 0.3f) * (1 - Ease((t - 0.82f) / 0.18f)); // …et ramène l'objet
                    x += (0.05f - x) * reach + (0.11f - x) * hold;
                    y += (-0.11f - y) * reach + (-0.17f - y) * hold;
                    z += (-0.78f - z) * reach + (-0.5f - z) * hold;
                    curl = t < 0.3f ? 0.45f - 0.4f * Ease(t / 0.25f) : 0.05f + 0.85f * Ease((t - 0.3f) / 0.12f);
                }
                if (doorReach > 0 && s > 0)
                {
                    x += (doorX - x) * doorReach;
                    y += (doorY - y) * doorReach;
                    z += (doorZ - z) * doorReach;
                    curl += (0.05f + 0.85f * doorGrip - curl) * doorReach;
                }
                Limb(s, new V3(x, y, z), curl, s > 0 ? doorReach : 0);
                if (grab >= 0 && s > 0 && !string.IsNullOrEmpty(item) && grab / Length > 0.38f && grab / Length < 0.95f) Item(x - 0.02f, y + 0.062f, z - 0.1f, time); // pose au bout des doigts, sans les traverser
                Gfx.Material(0);
            }
        }

        // épaule, coude, poignet et main d'un seul tenant ; palm est le creux de la main
        static void Limb(int s, V3 palm, float curl, float door)
        {
            var wrist = palm + new V3(0, 0, 0.055f);
            var fore = (wrist - ElbowOf(s, wrist)).Unit;
            // le poignet reste presque dans l'axe de l'avant-bras ; sur une poignée, la main se met à plat
            var along = V3.Mix(V3.Mix(fore, new V3(-s * 0.1f, 0.02f, -1), 0.55f), new V3(-s * 0.05f, -0.08f, -1), door).Unit;
            var back = new V3(s * 0.26f * (1 - door), 1, 0);
            Arm(s, palm - along * 0.055f, along, back, curl, null, null);
        }

        static V3 ElbowOf(int s, V3 wrist)
        {
            var shoulder = new V3(s * 0.21f, -0.27f, 0.07f);
            return Anatomy.Elbow(ref shoulder, wrist, new V3(s * 0.75f, -1f, 0.25f), 0.32f, 0.29f);
        }

        // le bras entier jusqu'au bout des doigts, à partir de la position et de l'orientation de la main
        public static void Arm(int s, V3 wrist, V3 along, V3 back, float curl, float[] ripple, V3[] thumbPath)
        {
            var shoulder = new V3(s * 0.21f, -0.27f, 0.07f);
            var stretch = wrist - shoulder; // le buste ne s'avance que d'un pas : au-delà, la main reste à portée
            if (stretch.Length > 0.74f) wrist = shoulder + stretch.Unit * 0.74f;
            var elbow = Anatomy.Elbow(ref shoulder, wrist, new V3(s * 0.75f, -1f, 0.25f), 0.32f, 0.29f);
            var fore = (wrist - elbow).Unit;

            var cuffEnd = wrist - fore * 0.016f;
            Gfx.Material(8);
            Shapes.Ball(shoulder.X, shoulder.Y, shoulder.Z, 0.05f, sleeve, 14);
            Shapes.Rod(shoulder.X, shoulder.Y, shoulder.Z, elbow.X, elbow.Y, elbow.Z, 0.05f, 0.039f, sleeve, 16);
            Shapes.Ball(elbow.X, elbow.Y, elbow.Z, 0.039f, sleeve, 16);
            Shapes.Rod(elbow.X, elbow.Y, elbow.Z, cuffEnd.X, cuffEnd.Y, cuffEnd.Z, 0.039f, 0.029f, sleeve, 16);
            var cuffStart = cuffEnd - fore * 0.04f;
            Shapes.Rod(cuffStart.X, cuffStart.Y, cuffStart.Z, cuffEnd.X, cuffEnd.Y, cuffEnd.Z, 0.0355f, 0.0335f, cuff, 16);
            Gfx.Material(9);
            Shapes.Rod(cuffStart.X, cuffStart.Y, cuffStart.Z, wrist.X, wrist.Y, wrist.Z, 0.0285f, 0.0262f, skin, 14);
            Anatomy.Hand(wrist, along, back, s > 0, curl, skin, nail, true, ripple, thumbPath);
        }

        // main seule, centrée sur le creux de la paume, doigts vers l'avant (objet tenu devant les yeux)
        public static void Hand(float x, float y, float z, int s, float curl, bool wrist = true, bool thumb = true)
        {
            var at = new V3(x, y, z + 0.055f);
            if (wrist) Shapes.Rod(x + s * 0.032f, y - 0.032f, z + 0.15f, at.X, at.Y, at.Z, 0.036f, 0.027f, skin, 14);
            Anatomy.Hand(at, new V3(0, 0, -1), new V3(0, 1, 0), s > 0, curl, skin, nail, thumb);
        }

        static void Item(float x, float y, float z, float time)
        {
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            GL.glRotatef(28, 1, 0, 0);
            Gfx.Material(0);
            switch (item)
            {
                case "telephone":
                    Shapes.Soft(0, 0.03f, 0, 0.075f, 0.145f, 0.012f, 0.004f, new Col(0x101018));
                    Gfx.Box(0, 0.03f, 0.007f, 0.066f, 0.13f, 0.001f, Gfx.Glow(0x6fb8ff));
                    break;
                case "crayon":
                    Shapes.Rod(-0.06f, 0.02f, 0, 0.05f, 0.04f, 0, 0.008f, new Col(0xee6c5b));
                    Shapes.Rod(0.05f, 0.04f, 0, 0.078f, 0.045f, 0, 0.008f, 0.001f, new Col(0xd9b890), 8);
                    break;
                case "sucre": Shapes.Soft(0, 0.02f, 0, 0.045f, 0.032f, 0.032f, 0.006f, new Col(0xf4f2ee)); break;
                case "cle":
                    Shapes.Ring(-0.025f, 0.03f, 0, 0.018f, 0.004f, new Col(0xd9a04a), 0, 14);
                    Shapes.Rod(-0.008f, 0.03f, 0, 0.06f, 0.03f, 0, 0.004f, new Col(0xd9a04a));
                    Shapes.Rod(0.048f, 0.03f, 0, 0.048f, 0.014f, 0, 0.004f, new Col(0xd9a04a));
                    break;
                default: // papier : carte, page, lettre, billet
                    Gfx.Box(0, 0.04f, 0, 0.15f, 0.1f, 0.002f, new Col(0xe9e2cc));
                    for (int i = 0; i < 3; i++) Gfx.Box(-0.02f, 0.065f - i * 0.022f, 0.002f, 0.08f, 0.004f, 0.001f, new Col(0x55587a));
                    break;
            }
            GL.glPopMatrix();
            Gfx.Material(9);
        }

        // quel geste pour quel objet du jeu ?
        public static void Use(string id, string scene)
        {
            if (id == "phone") Grab("telephone");
            else if (id == "billet" || id == "fiche" || id == "carte") Grab("papier");
            else if (id == "casier" || id == "commode") Grab("cle");
            else if (id.Length > 1 && id[0] == 'o' && char.IsDigit(id[1])) Grab(scene == "ecole" ? "crayon" : (scene == "cafe" ? "sucre" : "papier"));
            else Grab("");
        }
    }

    // flash, puis le polaroïd du héros, qui se développe et se retourne sur le nom du chapitre
    class PolaroidShot : Screen
    {
        readonly Bitmap portrait;
        readonly Tex photo;
        bool done, turned;

        public PolaroidShot(Game g, Bitmap portrait) : base(g)
        {
            CanCancel = false;
            this.portrait = portrait;
            photo = new Tex(portrait);
            Audio.Play("photo");
        }

        static Scene studio;

        public static string Chapter(string key)
        {
            switch (key)
            {
                case "hopital": return "Chapitre I\nHôpital Saint-Aubin";
                case "ecole": return "Chapitre II\nL'école Saint-Yves";
                case "gare": return "Chapitre III\nLa gare des Heures";
                case "chambre": return "Chapitre IV\nSous les toits";
                case "galerie": return "Chapitre V\nLe vernissage";
                case "cafe": return "Chapitre VI\nLa nuit du message";
                case "port": return "Chapitre VII\nPort-Lanoë";
                case "phare": return "Chapitre VIII\nLe gardien et la mouette";
                case "maison": return "Chapitre IX\nLa lampe à la fenêtre";
                default: return "Prologue\nLa route";
            }
        }

        // photographie le héros devant le décor du lieu ; plus il se souvient, plus l'image est nette
        public static Bitmap Portrait(Game g, bool sharp = false)
        {
            if (studio == null)
            {
                studio = new Scene { Ambient = new Col(0x5a5470), Moon = new Col(0x50587a), Fog = new Col(0x181430), FogDensity = 0.004f, Cam = new Camera() };
                studio.Light(-0.9f, 2.1f, 1.1f, 0xffc890, 4);
                studio.Light(1.2f, 1.6f, 0.6f, 0x5878c0, 3.5f);
                studio.Npcs.Add(new Npc { Name = "Moi", X = 0, Z = 0, Coat = new Col(0x33415c), Skin = new Col(0xd3a084), Hair = new Col(0x3a2a20), Extra = "", Scale = 1 });
            }
            studio.Backdrop = g.Scene.Backdrop;
            studio.Npcs[0].Extra = Gender.Female ? "longs" : "";
            studio.Npcs[0].Hair = new Col(Gender.Female ? 0x4a2c1c : 0x3a2a20);
            var c = studio.Cam;
            c.X = 0; c.Y = 1.6f; c.Z = 1.25f; c.Yaw = 0; c.Pitch = 0; c.Roll = 0; c.Fov = 30;
            float memory = sharp ? 1 : g.MemoryLevel;
            Gfx.Draw3D(studio, c, memory, 3.7f, 0, 0);

            var result = new Bitmap(480, 440);
            int side = (int)(Gfx.H * 0.92f), sideW = Math.Min(Gfx.W, side * 480 / 440);
            int small = 26 + (int)(454 * memory * memory + 40 * memory);
            using (var full = Gfx.Capture())
            using (var soft = new Bitmap(Math.Min(480, small), Math.Max(1, Math.Min(440, small * 440 / 480))))
            {
                using (var gs = Graphics.FromImage(soft))
                {
                    gs.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    gs.DrawImage(full, new Rectangle(0, 0, soft.Width, soft.Height), new Rectangle((Gfx.W - sideW) / 2, (Gfx.H - side) / 2, sideW, side), GraphicsUnit.Pixel);
                }
                using (var gr = Graphics.FromImage(result))
                {
                    gr.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    gr.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    gr.DrawImage(soft, 0, 0, 480, 440);
                    var r = new Random(9);
                    using (var sepia = new SolidBrush(Color.FromArgb((int)(80 * (1 - memory)), 170, 130, 80))) gr.FillRectangle(sepia, 0, 0, 480, 440);
                    for (int i = 0; i < (int)(2600 * (1 - memory)); i++)
                        using (var b = new SolidBrush(Color.FromArgb(30 + r.Next(60), i % 2 == 0 ? Color.White : Color.Black)))
                            gr.FillRectangle(b, r.Next(480), r.Next(440), 2, 2);
                }
            }
            return result;
        }

        void Finish()
        {
            if (done) return;
            done = true;
            photo.Free();
            g.Pop(this);
            g.Push(new Wall(g, true, portrait));
        }

        public override void Update(float dt)
        {
            base.Update(dt);
            if (!turned && Age > 2.6f) { turned = true; Audio.Play("clic"); }
            if (Age > 5.2f) Finish();
        }

        public override void Key(Keys k) { if (Age > 0.8f) Finish(); }

        public override void Draw()
        {
            Ui.Area("polaroid", -400, -300, 2400, 1500, () => { if (Age > 0.8f) Finish(); });
            if (done) return;
            float a = Math.Min(1, Math.Max(0, (Age - 0.2f) / 0.6f));
            Gfx.Full(new Col(0.03f, 0.02f, 0.08f, 0.78f * a));
            float k = a * a * (3 - 2 * a);
            float flip = Math.Max(0, Math.Min(1, (Age - 2.6f) / 0.7f));
            float wide = (float)Math.Abs(Math.Cos(flip * Math.PI));
            bool back = flip > 0.5f;
            GL.glPushMatrix();
            GL.glTranslatef(800, 450 + (1 - k) * 700, 0);
            GL.glRotatef((1 - k) * 25 - 3, 0, 0, 1);
            GL.glScalef(Math.Max(0.02f, wide), 1, 1);
            Gfx.Rect(-262, -298, 540, 620, new Col(0, 0, 0, 0.35f));
            Gfx.Rect(-270, -310, 540, 620, back ? new Col(0xd9d0b8) : new Col(0xf4f0e4));
            if (!back)
            {
                Gfx.Image(photo, -240, -280, 480, 440);
                float develop = Math.Max(0, 1 - (Age - 0.8f) / 1.5f); // la photo apparaît peu à peu
                Gfx.Rect(-240, -280, 480, 440, new Col(0.88f, 0.86f, 0.78f, develop));
                Gfx.Print(g.State.Name.Length > 0 ? g.State.Name : "???", 0, 190, 46, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold);
            }
            else
            {
                for (int i = 0; i < 9; i++) Gfx.Rect(-220, -190 + i * 52, 440, 2, new Col(0.3f, 0.3f, 0.45f, 0.25f));
                Gfx.Print(Chapter(g.Scene.Key), 0, -90, 34, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold);
                Gfx.Print(DateTime.Now.ToString("dd/MM  HH:mm"), 0, 110, 22, Ui.Plum, 0.5f, 0, "Segoe Print");
                Gfx.Print(g.State.MemoryCount + " / " + Game.Total + " souvenirs", 0, 150, 22, Ui.Plum, 0.5f, 0, "Segoe Print");
            }
            GL.glPopMatrix();
            float flash = Math.Max(0, 1 - Age / 0.45f);
            if (flash > 0) Gfx.Full(new Col(1, 1, 1, flash));
        }
    }
}
