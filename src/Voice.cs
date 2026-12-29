// Les voix : enregistrements rangés à l'intérieur du jeu (voix.dat).
// Une réplique sans enregistrement est accompagnée de petites notes, au timbre du personnage.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Nameless
{
    static class Voice
    {
        public static int Spoken;
        public static float Duration;      // durée de la réplique en cours
        public static string PlayerName = "";
        public static readonly List<string> Missed = new List<string>();
        static byte[] pack;
        static Dictionary<string, int[]> index; // clé -> position, longueur
        public static int Count { get { Load(); return index.Count; } }

        static void Load()
        {
            if (index != null) return;
            index = new Dictionary<string, int[]>();
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("voix.dat"))
            {
                if (stream == null) return;
                pack = new byte[stream.Length];
                int done = 0;
                while (done < pack.Length) done += stream.Read(pack, done, pack.Length - done);
            }
            using (var r = new BinaryReader(new MemoryStream(pack)))
            {
                int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    string key = BitConverter.ToString(r.ReadBytes(16));
                    int len = r.ReadInt32();
                    index[key] = new[] { (int)r.BaseStream.Position, len };
                    r.BaseStream.Seek(len, SeekOrigin.Current);
                }
            }
        }

        static string Clean(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in text.Replace("…", "... "))
            {
                if (c == '«' || c == '»' || c == '♪' || c == '—') continue;
                char d = c == '\n' || c == '\r' || c == '\u00a0' ? ' ' : c;
                if (d == ' ' && (sb.Length == 0 || sb[sb.Length - 1] == ' ')) continue;
                sb.Append(d);
            }
            string s = sb.ToString().TrimStart('.', ' ', '?', '!', ',', ':').TrimEnd();
            foreach (char c in s) if (char.IsLetterOrDigit(c)) return s;
            return "";
        }

        public static void Say(string who, string text)
        {
            Hush();
            text = Gender.T(text);
            string speaker = Gender.Speaker(who);
            var parts = new List<float[]>();
            // le prénom choisi est dit à part, entre ce qui le précède et ce qui le suit
            int at = PlayerName.Length > 1 ? text.IndexOf(PlayerName, StringComparison.Ordinal) : -1;
            if (at >= 0)
            {
                int end = at + PlayerName.Length;
                string mark = ".";
                if (end < text.Length && text[end] == '.') end++;
                else if (end + 1 < text.Length && text[end] == ' ' && text[end + 1] == '?') { end += 2; mark = "?"; }
                Add(parts, speaker, text.Substring(0, at));
                var name = Recorded(speaker, PlayerName + mark);
                if (name != null) { parts.Add(name); parts.Add(new float[Audio.Rate / 5]); NamesSpoken++; }
                Add(parts, speaker, text.Substring(end));
            }
            else Add(parts, speaker, text);
            int total = 0;
            foreach (var p in parts) total += p.Length;
            if (total == 0) return;
            var data = new float[total];
            int done = 0;
            foreach (var p in parts) { Array.Copy(p, 0, data, done, p.Length); done += p.Length; }
            Duration = data.Length / (float)Audio.Rate;
            Audio.PlaySpeech(data);
            Spoken++;
        }

        static void Add(List<float[]> parts, string speaker, string text)
        {
            string clean = Clean(text);
            if (clean.Length == 0) return;
            var data = Recorded(speaker, clean);
            if (data == null)
            {
                if (index.Count > 0) Missed.Add(speaker + " | " + clean);
                data = Babble(speaker, clean);
            }
            parts.Add(data);
        }

        static float[] Recorded(string speaker, string clean)
        {
            Load();
            int[] at;
            using (var md5 = MD5.Create())
                if (!index.TryGetValue(BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(speaker + "\n" + clean))), out at)) return null;
            var data = new float[at[1]];
            for (int i = 0; i < data.Length; i++) // mu-law : un octet par échantillon
            {
                byte b = pack[at[0] + i];
                float v = (float)((Math.Pow(256, (b & 127) / 127.0) - 1) / 255);
                data[i] = (b & 128) != 0 ? -v : v;
            }
            return data;
        }

        public static int NamesSpoken;

        public static void Hush() { Duration = 0; Audio.StopSpeech(); }

        static float[] Babble(string who, string text)
        {
            int h = 0, letters = 0;
            foreach (char c in who) h = (h * 31 + c) & 0xffff;
            foreach (char c in text) if (char.IsLetterOrDigit(c)) letters++;
            float pitch = 240 + h % 420;
            var data = new float[(int)(text.Length / 32f * Audio.Rate) + 1];
            int step = (int)(Audio.Rate * 0.085f), note = (int)(Audio.Rate * 0.045f);
            var r = new Random(text.Length * 31 + letters);
            for (int start = 0; start + note < data.Length; start += step)
            {
                int at = Math.Min(text.Length - 1, (int)((long)start * text.Length / data.Length));
                if (!char.IsLetterOrDigit(text[at])) continue;
                double f = pitch * Math.Pow(2, (r.Next(5) - 2) / 12.0);
                for (int k = 0; k < note; k++)
                {
                    double t = (double)k / Audio.Rate, env = Math.Sin(Math.PI * k / note);
                    data[start + k] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.3 * Math.Sin(4 * Math.PI * f * t)) * env * 0.11);
                }
            }
            return data;
        }
    }
}
