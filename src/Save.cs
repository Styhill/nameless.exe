// Sauvegarde : chaque partie est un polaroïd (image + petit fichier texte).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace Nameless
{
    class GameState
    {
        public string Scene = "crash", Name = "", Label = "", When = "";
        public float X, Z, Yaw;
        public bool Female;
        public readonly HashSet<string> Flags = new HashSet<string>();

        public int MemoryCount
        {
            get { int n = 0; foreach (var f in Flags) if (f.StartsWith("mem")) n++; return n; }
        }

        public string Serialize()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("scene=" + Scene);
            sb.AppendLine("name=" + Name);
            sb.AppendLine("female=" + (Female ? "1" : "0"));
            sb.AppendLine("label=" + Label);
            sb.AppendLine("when=" + When);
            sb.AppendLine("x=" + X.ToString(ci));
            sb.AppendLine("z=" + Z.ToString(ci));
            sb.AppendLine("yaw=" + Yaw.ToString(ci));
            sb.AppendLine("flags=" + string.Join(",", new List<string>(Flags).ToArray()));
            return sb.ToString();
        }

        public static GameState Parse(string text)
        {
            var s = new GameState();
            var ci = CultureInfo.InvariantCulture;
            foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = line.IndexOf('=');
                if (i < 0) continue;
                string k = line.Substring(0, i), v = line.Substring(i + 1);
                if (k == "scene") s.Scene = v;
                else if (k == "name") s.Name = v;
                else if (k == "female") s.Female = v == "1";
                else if (k == "label") s.Label = v;
                else if (k == "when") s.When = v;
                else if (k == "x") float.TryParse(v, NumberStyles.Float, ci, out s.X);
                else if (k == "z") float.TryParse(v, NumberStyles.Float, ci, out s.Z);
                else if (k == "yaw") float.TryParse(v, NumberStyles.Float, ci, out s.Yaw);
                else if (k == "flags") foreach (var f in v.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) s.Flags.Add(f);
            }
            var scenes = new List<string> { "crash", "hopital", "gare", "port", "maison" };
            scenes.AddRange(Chapters.Keys);
            return scenes.Contains(s.Scene) ? s : null;
        }
    }

    static class SaveSystem
    {
        public const int Slots = 6;
        public const int Auto = -1;
        public static string Folder;

        public static void Init(string overrideFolder)
        {
            if (overrideFolder != null) { Folder = overrideFolder; Directory.CreateDirectory(Folder); return; }
            // à côté du .exe si possible, sinon dans les données de l'utilisateur
            try
            {
                Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "souvenirs");
                Directory.CreateDirectory(Folder);
                string probe = Path.Combine(Folder, ".test");
                File.WriteAllText(probe, "");
                File.Delete(probe);
            }
            catch (Exception e)
            {
                if (!(e is IOException) && !(e is UnauthorizedAccessException)) throw;
                Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nameless");
                Directory.CreateDirectory(Folder);
            }
        }

        static string StatePath(int slot) { return Path.Combine(Folder, slot == Auto ? "auto.sav" : "polaroid" + (slot + 1) + ".sav"); }
        public static string PhotoPath(int slot) { return Path.Combine(Folder, "polaroid" + (slot + 1) + ".png"); }

        public static void Save(int slot, GameState s, Bitmap photo)
        {
            try
            {
                File.WriteAllText(StatePath(slot), s.Serialize(), Encoding.UTF8);
                if (photo != null && slot >= 0)
                    using (var small = new Bitmap(photo, new Size(435, 285)))
                        small.Save(PhotoPath(slot));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Runtime.InteropServices.ExternalException) { }
        }

        public static GameState Load(int slot)
        {
            string p = StatePath(slot);
            try { return File.Exists(p) ? GameState.Parse(File.ReadAllText(p, Encoding.UTF8)) : null; }
            catch (IOException) { return null; }
        }

        public static Dictionary<string, string> LoadProfile()
        {
            var d = new Dictionary<string, string>();
            string p = Path.Combine(Folder, "profil.txt");
            if (File.Exists(p))
                foreach (var line in File.ReadAllLines(p, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1);
                }
            return d;
        }

        public static void SaveProfile(Dictionary<string, string> d)
        {
            var lines = new List<string>();
            foreach (var kv in d) lines.Add(kv.Key + "=" + kv.Value);
            try { File.WriteAllLines(Path.Combine(Folder, "profil.txt"), lines.ToArray(), Encoding.UTF8); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
