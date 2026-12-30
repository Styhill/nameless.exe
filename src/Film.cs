// Mode tournage (Nameless.exe --demo dossier) : filme une bande-annonce, image et son, dans demo.avi.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Nameless
{
    // AVI : vidéo MJPEG + son PCM 16 bits mono
    class Avi : IDisposable
    {
        const int Fps = 30, W = 1280, H = 720;
        readonly BinaryWriter w;
        readonly List<int[]> index = new List<int[]>(); // 0 image / 1 son, position, taille
        readonly long riff, movi, totalFrames, videoLength, audioLength;
        readonly ImageCodecInfo jpeg;
        readonly EncoderParameters quality = new EncoderParameters(1);
        public int Frames;
        int samples;

        void Code(string s) { w.Write(Encoding.ASCII.GetBytes(s)); }
        long Open(string id, string type = null) { Code(id); long at = w.BaseStream.Position; w.Write(0); if (type != null) Code(type); return at; }
        void Close(long at)
        {
            long end = w.BaseStream.Position;
            w.BaseStream.Position = at; w.Write((int)(end - at - 4)); w.BaseStream.Position = end;
            if ((end & 1) != 0) w.Write((byte)0);
        }
        long Mark() { long at = w.BaseStream.Position; w.Write(0); return at; }

        public Avi(string path)
        {
            foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") jpeg = c;
            quality.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 88L);
            w = new BinaryWriter(File.Create(path));
            riff = Open("RIFF", "AVI ");
            long hdrl = Open("LIST", "hdrl");
            long avih = Open("avih");
            w.Write(1000000 / Fps); w.Write(8000000); w.Write(0); w.Write(0x10); totalFrames = Mark();
            w.Write(0); w.Write(2); w.Write(1 << 20); w.Write(W); w.Write(H); for (int i = 0; i < 4; i++) w.Write(0);
            Close(avih);

            long strl = Open("LIST", "strl");
            long strh = Open("strh");
            Code("vids"); Code("MJPG"); w.Write(0); w.Write(0); w.Write(0); w.Write(1); w.Write(Fps); w.Write(0); videoLength = Mark();
            w.Write(1 << 20); w.Write(-1); w.Write(0); w.Write((short)0); w.Write((short)0); w.Write((short)W); w.Write((short)H);
            Close(strh);
            long strf = Open("strf");
            w.Write(40); w.Write(W); w.Write(H); w.Write((short)1); w.Write((short)24); Code("MJPG"); w.Write(W * H * 3); for (int i = 0; i < 4; i++) w.Write(0);
            Close(strf);
            Close(strl);

            strl = Open("LIST", "strl");
            strh = Open("strh");
            Code("auds"); w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(1); w.Write(Audio.Rate); w.Write(0); audioLength = Mark();
            w.Write(8192); w.Write(-1); w.Write(2); w.Write(0L);
            Close(strh);
            strf = Open("strf");
            w.Write((short)1); w.Write((short)1); w.Write(Audio.Rate); w.Write(Audio.Rate * 2); w.Write((short)2); w.Write((short)16);
            Close(strf);
            Close(strl);
            Close(hdrl);
            movi = Open("LIST", "movi");
        }

        void Chunk(int stream, byte[] data, int length)
        {
            index.Add(new[] { stream, (int)(w.BaseStream.Position - movi - 4), length });
            Code(stream == 0 ? "00dc" : "01wb"); w.Write(length); w.Write(data, 0, length);
            if ((length & 1) != 0) w.Write((byte)0);
        }

        public void Add(Bitmap picture, short[] sound)
        {
            using (var m = new MemoryStream())
            {
                picture.Save(m, jpeg, quality);
                Chunk(0, m.GetBuffer(), (int)m.Length);
            }
            var bytes = new byte[sound.Length * 2];
            Buffer.BlockCopy(sound, 0, bytes, 0, bytes.Length);
            Chunk(1, bytes, bytes.Length);
            Frames++; samples += sound.Length;
        }

        public void Dispose()
        {
            Close(movi);
            long idx = Open("idx1");
            foreach (var e in index) { Code(e[0] == 0 ? "00dc" : "01wb"); w.Write(0x10); w.Write(e[1]); w.Write(e[2]); }
            Close(idx);
            Close(riff);
            w.BaseStream.Position = totalFrames; w.Write(Frames);
            w.BaseStream.Position = videoLength; w.Write(Frames);
            w.BaseStream.Position = audioLength; w.Write(samples);
            w.Close();
        }
    }

    // tourne : à chaque image du jeu, on mixe 1/30 s de son et, si la caméra tourne, on écrit les deux
    class Film : IDisposable
    {
        readonly Avi avi;
        readonly short[] sound = new short[Audio.Rate / 30];
        public bool Rolling, Freeze; // Freeze : le son attend pendant les coupes

        public Film(string dir) { Directory.CreateDirectory(dir); avi = new Avi(Path.Combine(dir, "demo.avi")); }
        public float Seconds { get { return avi.Frames / 30f; } }

        public void Frame()
        {
            if (!Rolling && Freeze) return;
            Audio.Render(sound);
            if (!Rolling) return;
            using (var b = Gfx.Frame()) avi.Add(b, sound);
        }

        public void Dispose() { avi.Dispose(); }
    }

    class EndCard : Screen
    {
        public EndCard(Game g) : base(g) { }
        public override void Draw()
        {
            float a = Math.Min(1, Age / 1.2f);
            Gfx.Full(new Col(0.04f, 0.03f, 0.11f, a));
            Gfx.Print("Nameless", 800, 250, 130, Ui.Amber.Alpha(a), 0.5f, 0, "Segoe Print");
            Gfx.Print("Voix : Gemini (Google)", 800, 790, 22, Ui.Cream.Alpha(a * 0.7f), 0.5f);
            Gfx.Print("Retrouvez la mémoire. Retrouvez votre nom.", 800, 500, 36, Ui.Cream.Alpha(a), 0.5f, 0, "Segoe Print");
        }
    }

    partial class Bot
    {
        public Film Camera;

        IEnumerable<int> Seconds(float s) { for (int i = 0; i < (int)(s * 30); i++) yield return 1; }

        // travelling : x, z, lacet, tangage au départ puis à l'arrivée
        IEnumerable<int> Pan(float s, float[] a, float[] b)
        {
            int n = (int)(s * 30);
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n; k = k * k * (3 - 2 * k);
                g.Cam.X = a[0] + (b[0] - a[0]) * k; g.Cam.Z = a[1] + (b[1] - a[1]) * k;
                g.Cam.Yaw = a[2] + (b[2] - a[2]) * k; g.Cam.Pitch = a[3] + (b[3] - a[3]) * k;
                yield return 1;
            }
        }

        // écoute des répliques jusqu'au bout de la voix
        IEnumerable<int> Listen(int lines)
        {
            for (int i = 0; i < lines && g.Line != null && g.Line.Options == null; i++)
            {
                yield return 3;
                foreach (var f in Seconds(Math.Max(2.5f, Voice.Duration + 0.5f))) yield return f;
                g.Advance(); g.Advance();
                yield return 2;
            }
        }

        void Quiet()
        {
            int guard = 0;
            while (g.Line != null && g.Line.Options == null && guard++ < 40) { g.Advance(); g.Advance(); }
        }

        // ------------------------------------------------------------ bande-annonce
        Caption caption;

        void Text(string s, bool black = false)
        {
            if (caption != null) g.Pop(caption);
            caption = new Caption(g, s, black);
            g.Push(caption);
        }

        // coupe franche vers un lieu : rien n'est filmé pendant le chargement
        IEnumerable<int> Cut(string scene, int memories)
        {
            Camera.Rolling = false; Camera.Freeze = true;
            var state = new GameState { Scene = scene };
            for (int i = 1; i <= memories; i++) state.Flags.Add("mem" + i);
            g.LoadState(state);
            caption = null;
            while (g.Top is TitleCard) yield return 3;
            Quiet();
            Text("");
            yield return 20;
            Voice.Hush();
            Camera.Freeze = false;
        }

        IEnumerable<int> Shot(float s, float[] a, float[] b)
        {
            g.Cam.X = a[0]; g.Cam.Z = a[1]; g.Cam.Yaw = a[2]; g.Cam.Pitch = a[3];
            yield return 2;
            Camera.Rolling = true;
            foreach (var w in Pan(s, a, b)) yield return w;
        }

        IEnumerable<int> Card(string text, float s)
        {
            Text(text, true);
            Camera.Freeze = false;
            Camera.Rolling = true;
            foreach (var w in Seconds(s)) yield return w;
        }

        // gros plan qui avance vers un personnage
        IEnumerable<int> Face(string name, float s, string line)
        {
            var n = g.Scene.Npcs.Find(x => x.Name == name);
            float dir = n.Z > 3 ? (float)Math.PI : 0;
            for (int a = 0; a < 12; a++)
            {
                dir = (float)((a % 2 == 0 ? 1 : -1) * ((a + 1) / 2) * Math.PI / 6) + (n.Z > 3 ? (float)Math.PI : 0);
                if (!g.Scene.Blocked(n.X + (float)Math.Sin(dir) * 1.6f, n.Z + (float)Math.Cos(dir) * 1.6f, 0.2f)) break;
            }
            float sx = (float)Math.Sin(dir), sz = (float)Math.Cos(dir);
            float yaw = (float)(Math.Atan2(-sx, sz) * 180 / Math.PI);
            g.Cam.X = n.X + sx * 2.1f; g.Cam.Z = n.Z + sz * 2.1f; g.Cam.Yaw = yaw; g.Cam.Pitch = -2;
            yield return 25;
            if (line != null) Voice.Say(name, line);
            // un petit personnage : la caméra s'incline pour garder son visage au centre
            float head = n.BaseY + 1.62f * n.Scale - g.Cam.Y;
            float far = name == "L'enfant" ? (float)(Math.Atan2(head, 2.1) * 180 / Math.PI) : -2;
            float near = name == "L'enfant" ? (float)(Math.Atan2(head, 1.4) * 180 / Math.PI) : 0;
            foreach (var w in Shot(s, new[] { n.X + sx * 2.1f, n.Z + sz * 2.1f, yaw, far }, new[] { n.X + sx * 1.4f, n.Z + sz * 1.4f, yaw, near })) yield return w;
        }

        // la porte de fin de chapitre : on ne garde que la poignée, l'ouverture et la spirale
        IEnumerable<int> Door(string place)
        {
            if (caption != null) { g.Pop(caption); caption = null; }
            Camera.Rolling = false;
            var walk = new Passage(g, place, () => { });
            g.Push(walk);
            while (g.Top == walk && walk.Age < 5.6f)
            {
                Camera.Rolling = walk.Age >= 1.2f;
                yield return 1;
            }
            Camera.Rolling = false; Camera.Freeze = true;
            while (g.Top == walk) yield return 2;
        }

        public IEnumerable<int> Demo()
        {
            yield return 30;
            Camera.Freeze = true;
            Audio.Forced = "crash";
            g.NewGame();
            var intro = (Prologue)g.Top;
            yield return 5;
            Voice.Hush();
            foreach (var w in Card("Une nuit.\nUne route.", 1.8f)) yield return w;
            g.Pop(caption); caption = null;
            // le prologue défile en coulisses ; on n'en garde que les temps forts
            Camera.Rolling = false; Camera.Freeze = false;
            float[][] keep = { new[] { 14.0f, 16.2f }, new[] { 19.4f, 21.0f }, new[] { 22.2f, 25.0f } };
            while (g.Top == intro)
            {
                bool on = false;
                foreach (var k in keep) if (intro.Age >= k[0] && intro.Age < k[1]) on = true;
                Camera.Rolling = on;
                yield return 1;
            }
            Camera.Rolling = false; Camera.Freeze = true;
            foreach (var w in Card("Il a tout oublié.", 1.7f)) yield return w;

            Audio.Forced = "revelation";
            foreach (var w in Cut("hopital", 0)) yield return w;
            foreach (var w in Shot(2.2f, new float[] { -0.4f, 7.8f, 0, -8 }, new float[] { -0.4f, 7.2f, 40, -5 })) yield return w;
            foreach (var w in Face("Odile", 2.6f, "Dix-sept... dix-huit... Ah ! Vous m'avez fait perdre le compte des fissures. Il y en avait dix-huit hier. Dix-neuf avec celle de votre crâne.")) yield return w;
            Voice.Hush();
            foreach (var w in Door("hopital")) yield return w;

            foreach (var w in Card("Neuf lieux.\nDes rencontres de plus en plus étranges.", 2f)) yield return w;
            foreach (var w in Cut("gare", 3)) yield return w;
            foreach (var w in Shot(1.7f, new float[] { 11, 2, -68, 2 }, new float[] { 8, 1.5f, -78, 4 })) yield return w;
            foreach (var w in Face("M. Rebours", 1.7f, "Au revoir ! Ce fut un plaisir.")) yield return w;
            foreach (var w in Cut("gare", 4)) yield return w; // le train est à quai
            g.Cam.X = 1; g.Cam.Z = -1;
            foreach (var w in Door("gare")) yield return w;
            foreach (var w in Cut("ecole", 2)) yield return w;
            foreach (var w in Shot(1.6f, new float[] { 3, 5.6f, 25, -6 }, new float[] { 0, 3, -15, -4 })) yield return w;
            foreach (var w in Cut("galerie", 8)) yield return w;
            foreach (var w in Shot(1.5f, new float[] { -3, 5, 40, 0 }, new float[] { 1, 3, 5, 0 })) yield return w;
            foreach (var w in Cut("cafe", 10)) yield return w;
            foreach (var w in Shot(1.5f, new float[] { 4, 5.5f, -40, -5 }, new float[] { 1, 3, -15, -5 })) yield return w;
            foreach (var w in Cut("port", 14)) yield return w;
            foreach (var w in Shot(1.7f, new float[] { 11, 7, -90, -3 }, new float[] { 7, 8, -30, 1 })) yield return w;
            foreach (var w in Face("Capitaine Brume", 2.2f, "Mon navire n'a pas échoué, notez bien. C'est la mer qui est partie. Moi je reste à la barre, par politesse, en attendant qu'elle revienne sous mes pieds.")) yield return w;
            Voice.Hush();
            foreach (var w in Cut("port", 14)) yield return w;
            foreach (var w in Door("port")) yield return w;
            foreach (var w in Cut("phare", 14)) yield return w;
            foreach (var w in Shot(2.2f, new float[] { -3, 6, 15, 2 }, new float[] { 0, 3, 0, 24 })) yield return w;

            foreach (var w in Card("Fouillez.\nRésolvez.\nSouvenez-vous.", 2f)) yield return w;
            foreach (var w in Cut("cafe", 10)) yield return w;
            g.Pop(caption); caption = null;
            var puzzle = new Pipes(g, "La tuyauterie", 12);
            g.Push(puzzle);
            Camera.Rolling = true;
            foreach (var w in Seconds(1.2f)) yield return w;
            puzzle.Solve();
            foreach (var w in Seconds(1.3f)) yield return w;

            // un objet pris en main, puis retourné
            foreach (var w in Cut("hopital", 0)) yield return w;
            g.Pop(caption); caption = null;
            g.Examine("telephone", 0, null);
            var held = g.Top;
            Camera.Rolling = true;
            foreach (var w in Seconds(1.1f)) yield return w;
            held.Key(Keys.Space);
            foreach (var w in Seconds(2.4f)) yield return w;
            Camera.Rolling = false; Camera.Freeze = true;
            held.Key(Keys.E);
            while (g.Top == held) yield return 2;

            foreach (var w in Cut("port", 14)) yield return w;
            g.Pop(caption); caption = null;
            g.Cam.X = 4; g.Cam.Z = 8.5f; g.Cam.Yaw = -30; g.Cam.Pitch = -2;
            yield return 3;
            Camera.Rolling = true;
            g.TakePhoto();
            foreach (var w in Seconds(3.8f)) yield return w;
            Camera.Rolling = false; Camera.Freeze = true;

            foreach (var w in Cut("maison", 6)) yield return w;
            foreach (var w in Face("L'enfant", 2.6f, "Comment tu t'appelles ?")) yield return w;
            Voice.Hush();
            g.Pop(caption); caption = null;
            g.Push(new EndCard(g));
            foreach (var w in Seconds(4)) yield return w;
            Log("tournage terminé : " + Camera.Seconds.ToString("0") + " s");
        }
    }

    // bandes de cinéma et grand texte, par-dessus l'image ou sur fond noir
    class Caption : Screen
    {
        readonly string text; readonly bool black;
        public Caption(Game g, string text, bool black) : base(g) { this.text = text; this.black = black; }
        public override void Draw()
        {
            float left = -Gfx.OffX / Gfx.Scale, width = Gfx.W / Gfx.Scale;
            if (black) Gfx.Full(new Col(0.02f, 0.015f, 0.06f, 1));
            Gfx.Rect(left, 0, width, 80, new Col(0, 0, 0, 1));
            Gfx.Rect(left, 820, width, 80, new Col(0, 0, 0, 1));
            if (text.Length == 0) return;
            var lines = text.Split('\n');
            float grow = 1 + Age * 0.025f;
            GL.glPushMatrix();
            GL.glTranslatef(800, 450, 0);
            GL.glScalef(grow, grow, 1);
            for (int i = 0; i < lines.Length; i++)
                Gfx.Print(lines[i], 0, (i - lines.Length / 2f) * 92, 54, (i % 2 == 0 ? Ui.Cream : Ui.Amber).Alpha(Math.Min(1, Age / 0.25f)), 0.5f, 0, "Segoe Print");
            GL.glPopMatrix();
        }
    }
}