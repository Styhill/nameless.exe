// Essai automatique (Nameless.exe --test dossier) : joue toute l'aventure et prend des captures.
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Nameless
{
    partial class Bot
    {
        readonly Game g;
        readonly string dir;
        readonly List<string> log = new List<string>();

        public Bot(Game game, string dir) { g = game; this.dir = dir; Directory.CreateDirectory(dir); }

        void Log(string s) { log.Add(s); File.WriteAllLines(Path.Combine(dir, "journal.txt"), log.ToArray()); }

        void Shot(string name)
        {
            using (var b = Gfx.Capture()) b.Save(Path.Combine(dir, name + ".png"), ImageFormat.Png);
        }

        void Check(bool ok, string what)
        {
            if (ok) return;
            Shot("echec");
            Log("ÉCHEC : " + what);
            throw new Exception(what);
        }

        void Type(string s) { foreach (char c in s) g.Top.Char(c); }

        // place le joueur sur un point réellement atteignable à pied, face à l'objet
        void Go(string id)
        {
            var scene = g.Scene;
            var it = scene.Items.Find(i => i.Id == id);
            Check(it != null, "objet absent : " + id);
            Check(!string.IsNullOrEmpty(it.Label()), "objet inactif : " + id);
            const float step = 0.2f;
            var seen = new HashSet<long>();
            var queue = new Queue<int[]>();
            queue.Enqueue(new[] { 0, 0 });
            seen.Add(0);
            float ox = g.Cam.X, oz = g.Cam.Z;
            double best = 1e9; float bx = 0, bz = 0;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                float x = ox + c[0] * step, z = oz + c[1] * step;
                double d = Math.Sqrt((x - it.X) * (x - it.X) + (z - it.Z) * (z - it.Z));
                double score = Math.Abs(d - Math.Min(1.4, it.Reach - 0.3));
                if (d <= it.Reach - 0.1 && score < best) { best = score; bx = x; bz = z; }
                foreach (var n in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int i = c[0] + n[0], j = c[1] + n[1];
                    long key = i * 100000L + j;
                    if (seen.Contains(key) || scene.Blocked(ox + i * step, oz + j * step, 0.3f)) continue;
                    seen.Add(key);
                    queue.Enqueue(new[] { i, j });
                }
            }
            Check(best < 1e9, "inaccessible à pied : " + id + " (" + scene.Key + ")");
            g.Cam.X = bx; g.Cam.Z = bz;
            double dx = it.X - bx, dz = it.Z - bz, dist = Math.Sqrt(dx * dx + dz * dz);
            g.Cam.Yaw = (float)(Math.Atan2(dx, -dz) * 180 / Math.PI);
            g.Cam.Pitch = (float)(Math.Atan2(it.Y - g.Cam.Y, dist) * 180 / Math.PI);
        }

        IEnumerable<int> Use(string id)
        {
            Go(id);
            yield return 2;
            Check(g.Target != null && g.Target.Id == id, "visée : attendu " + id + ", obtenu " + (g.Target == null ? "rien" : g.Target.Id));
            g.Act();
            Log("ok  " + g.Scene.Key + " / " + id);
            yield return 2;
            foreach (var w in Look()) yield return w;
        }

        readonly bool female = Environment.GetEnvironmentVariable("NAMELESS_FEMME") == "1";
        int bridges;
        readonly HashSet<string> looked = new HashSet<string>();
        IEnumerable<int> Look()
        {
            if (!(g.Top is Inspect)) yield break;
            string kind = ((Inspect)g.Top).Kind;
            bool first = looked.Add(kind);
            yield return 30;
            if (first)
            {
                Shot("objet_" + kind);
                g.Top.Key(Keys.Space);
                yield return 30; Shot("objet_" + kind + "_geste1");
                yield return 21; Shot("objet_" + kind + "_geste2");
                yield return 30; Shot("objet_" + kind + "_geste3");
                yield return 50; Shot("objet_" + kind + "_dos");
            }
            g.Top.Key(Keys.E);
            while (g.Top is Inspect) yield return 3;
        }

        // fait défiler dialogues et souvenirs ; les choix sont pris dans l'ordre fourni
        IEnumerable<int> Drain(params int[] choices)
        {
            int c = 0, guard = 0;
            while (true)
            {
                Check(++guard < 600, "dialogue sans fin");
                if (g.Top is Inspect) { foreach (var w in Look()) yield return w; continue; }
                if (g.Top is MemoryScreen) { yield return 50; Ui.ClickLabel("Continuer"); yield return 2; continue; }
                if (g.Top is TitleCard) { yield return 10; continue; }
                if (g.Top is Passage) { while (g.Top is Passage && g.Top.Age < 1.9f) yield return 1; Shot("passage" + (bridges + 1) + "a"); while (g.Top is Passage && g.Top.Age < 2.9f) yield return 2; Shot("passage" + (bridges + 1) + "b"); while (g.Top is Passage) yield return 3; continue; }
                if (g.Top is Bridge) { yield return 110; Shot("liaison" + (++bridges)); Ui.ClickLabel("Continuer"); yield return 2; continue; }
                if (g.Top is WakeUp) { g.Top.Key(Keys.Space); yield return 6; continue; }
                if (g.Top != null) yield break;
                var line = g.Line;
                if (line == null)
                {
                    yield return 3;
                    if (g.Line == null && g.Top == null) yield break;
                    continue;
                }
                if (line.Options != null)
                {
                    Check(c < choices.Length, "choix inattendu : " + line.Text);
                    g.Choose(choices[c++]);
                }
                else { g.Advance(); g.Advance(); }
                yield return 1;
            }
        }

        // Nameless.exe --galerie dossier : portraits des personnages et vues des lieux
        public IEnumerable<int> Portraits()
        {
            // le passage de porte, à trois instants
            foreach (var place in new[] { "hopital", "ecole", "gare", "port", "cafe", "chambre", "galerie", "phare" })
            {
                var st = new GameState { Scene = place };
                for (int i = 1; i <= 18; i++) st.Flags.Add("mem" + i);
                for (int i = 0; i < 12; i++) st.Flags.Add(place + i);
                g.LoadState(st);
                yield return 100;
                if (place == "gare") { g.Cam.X = 1; g.Cam.Z = -1; }
                if (place == "port") { g.Cam.X = -10.5f; g.Cam.Z = 6.2f; }
                if (place == "hopital") { g.Cam.X = 1; g.Cam.Z = 0; }
                var walk = new Passage(g, place, () => { });
                g.Push(walk);
                int n = 0;
                foreach (float at in new[] { 1.25f, 2.25f, 3.1f, 5.4f })
                {
                    while (g.Top == walk && walk.Age < at) yield return 1;
                    Shot("porte_" + place + (++n));
                }
                while (g.Top == walk) yield return 2;
            }
            // chaque meuble d'énigme, vu de face
            foreach (var key in Chapters.Keys)
            {
                g.LoadState(new GameState { Scene = key });
                yield return 80;
                foreach (var spot in Chapters.Get(key).Spots)
                {
                    if (spot.Prop == "personne") continue;
                    double a = spot.Turn * Math.PI / 180;
                    float d = spot.Prop == "tapis" ? 2.0f : 1.75f;
                    g.Cam.X = spot.X + (float)Math.Sin(a) * d; g.Cam.Z = spot.Z + (float)Math.Cos(a) * d; g.Cam.Y = 1.75f;
                    g.Cam.Yaw = -spot.Turn; g.Cam.Pitch = spot.Prop == "tapis" ? -38 : -22;
                    yield return 6; Shot("meuble_" + spot.Id);
                }
            }
            var views = new Dictionary<string, float[][]> // x, z, lacet, tangage
            {
                { "crash", new[] { new float[] { 0.5f, 3.5f, -35, -8 }, new float[] { 0, -1, 165, 0 } } },
                { "hopital", new[] { new float[] { -0.4f, 7.8f, 45, -6 }, new float[] { 2, 3.5f, -60, -6 }, new float[] { -3, 1.2f, 70, -3 }, new float[] { 8, 0.8f, -75, -2 } } },
                { "gare", new[] { new float[] { 11, 2, -68, 2 }, new float[] { -3, 0, -95, 4 }, new float[] { 3, 1, 150, 2 } } },
                { "port", new[] { new float[] { 11, 7, -62, -3 }, new float[] { 0, 2, 180, 8 }, new float[] { -2, 0.5f, -55, -5 }, new float[] { 5, 8.5f, 20, -3 } } },
                { "maison", new[] { new float[] { 0, 5.4f, 0, -7 }, new float[] { -2, -2, 115, -6 }, new float[] { 2, 2, -105, -6 } } }
            };
            foreach (var view in views)
            {
                var state = new GameState { Scene = view.Key };
                foreach (var f in new[] { "tel", "odile", "anatole", "billet", "enfant" }) state.Flags.Add(f);
                if (view.Key == "hopital") state.Flags.Add("mem1");
                if (view.Key == "port") for (int i = 1; i <= 5; i++) state.Flags.Add("mem" + i);
                if (view.Key == "maison") for (int i = 1; i <= 6; i++) state.Flags.Add("mem" + i);
                g.LoadState(state);
                yield return 80;
                for (int i = 0; i < view.Value.Length; i++)
                {
                    var v = view.Value[i];
                    g.Cam.X = v[0]; g.Cam.Z = v[1]; g.Cam.Yaw = v[2]; g.Cam.Pitch = v[3];
                    yield return 4; Shot(view.Key + "_vue" + (i + 1));
                }
                if (g.Scene.Key == "port") foreach (var w in Shove(g.Scene.Npcs[1])) yield return w;
                foreach (var n in g.Scene.Npcs) foreach (var w in Portrait(n)) yield return w;
            }
            g.StartEnding();
            yield return 340; Shot("fin_vue1");
            Log("galerie terminée");
        }

        // on fonce sur quelqu'un : il doit nous arrêter et réagir
        IEnumerable<int> Shove(Npc n)
        {
            g.Cam.X = n.X; g.Cam.Z = n.Z + 1.8f; g.Cam.Yaw = 0; g.Cam.Pitch = -6;
            yield return 20;
            double closest = 99; int frames = 0; bool shot = false;
            g.Hold(Keys.Z, true);
            for (int i = 0; i < 110; i++)
            {
                yield return 1;
                closest = Math.Min(closest, Math.Sqrt((g.Cam.X - n.X) * (g.Cam.X - n.X) + (g.Cam.Z - n.Z) * (g.Cam.Z - n.Z)));
                if (n.Startled && ++frames == 12 && !shot) { shot = true; Shot("bouscule"); }
            }
            g.Hold(Keys.Z, false);
            Log("bousculade : au plus près à " + closest.ToString("0.00") + " m, réaction " + (shot ? "oui" : "non"));
        }

        IEnumerable<int> Portrait(Npc n)
        {
            // face au personnage, depuis le côté dégagé
            for (int a = 0; a < 12; a++)
            {
                double dir = (a % 2 == 0 ? 1 : -1) * ((a + 1) / 2) * Math.PI / 6 + (n.Z > 3 ? Math.PI : 0);
                float x = n.X + (float)Math.Sin(dir) * 1.45f, z = n.Z + (float)Math.Cos(dir) * 1.45f;
                if (g.Scene.Blocked(x, z, 0.2f)) continue;
                g.Cam.X = x; g.Cam.Z = z;
                g.Cam.Yaw = (float)(Math.Atan2(n.X - x, z - n.Z) * 180 / Math.PI);
                break;
            }
            g.Cam.Y = 0.3f + 1.2f * n.Scale; g.Cam.Pitch = 0;
            yield return 45; Shot("portrait_" + Game.Normalize(n.Name));
            g.Cam.Y = 1.65f;
        }

        // joue un des chapitres supplémentaires, étape par étape
        IEnumerable<int> Play(string key)
        {
            Check(g.Scene.Key == key, "arrivée : " + key);
            var c = Chapters.Get(key);
            yield return 20; Shot("chap_" + key);
            for (int index = 0; index < c.Stages.Count; index++)
            {
                var st = c.Stages[index];
                if (st.Hunt != null)
                    for (int i = 0; i < c.Finds.Count; i++)
                        foreach (var w in Use("o" + i)) yield return w;
                foreach (var w in Use(st.Station)) yield return w;
                var picks = new List<int>();
                if (st.Quiz != null) foreach (var q in st.Quiz) picks.Add(q.Good);
                foreach (var w in Drain(picks.ToArray())) yield return w;
                if (g.Top is Puzzle)
                {
                    var puzzle = (Puzzle)g.Top;
                    yield return 3; Shot("enigme_" + key + index);
                    puzzle.Solve();
                    yield return 45;
                }
                else if (g.Top is Keypad) { Type(st.Code); g.Top.Key(Keys.Enter); yield return 5; }
                else if (g.Top is TextPrompt) { yield return 3; Type(st.Word); g.Top.Key(Keys.Enter); yield return 5; }
                foreach (var w in Drain()) yield return w;
                Check(g.Has(key + index), "étape " + key + " " + index + " : " + st.Goal);
            }
            foreach (var w in Use("sortie")) yield return w;
            yield return 130;
            foreach (var w in Drain()) yield return w;
        }

        public IEnumerable<int> Run()
        {
            yield return 20; Shot("01_menu_desordre");
            Check(Ui.ClickLabel("Nouvelle partie"), "bouton Nouvelle partie");
            yield return 40; Shot("00_choix");
            Check(Ui.ClickLabel(female ? "Une femme" : "Un homme"), "choix du personnage");
            yield return 180; Shot("02_prologue_route");
            yield return 270; Shot("03_prologue_habitacle");
            while (g.Top is Prologue && g.Top.Age < 15.8f) yield return 1;
            Shot("03a_telephone");
            while (g.Top is Prologue && g.Top.Age < 19.4f) yield return 1;
            Shot("03b_carte");
            while (g.Top is Prologue && g.Top.Age < 20.4f) yield return 1;
            Shot("03c_camion");
            while (g.Top is Prologue && g.Top.Age < 22.6f) yield return 1;
            Shot("03d_choc");
            while (g.Top is Prologue && g.Top.Age < 24.7f) yield return 1;
            Shot("03e_parebrise");
            while (g.Top is Prologue) yield return 10;
            foreach (var w in Drain()) yield return w;
            Check(g.Scene.Key == "crash", "arrivée sur le lieu de l'accident");
            g.Cam.Yaw = -35; g.Cam.Pitch = -8;
            yield return 10; Shot("04_accident");
            foreach (var w in Use("borne")) yield return w;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("phone")) yield return w;
            yield return 14;
            foreach (var w in Drain()) yield return w;
            Check(g.Top is Keypad, "clavier d'urgence");
            yield return 2; Shot("05_appel");
            Type("112"); g.Top.Key(Keys.Enter);
            foreach (var w in Drain(1, 0)) yield return w;
            yield return 40;
            foreach (var w in Drain()) yield return w;
            Check(g.Scene.Key == "hopital", "hôpital");
            yield return 30; Shot("06_hopital_chambre");

            foreach (var w in Use("odile")) yield return w;
            yield return 40; Shot("07_dialogue");
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("fiche")) yield return w;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("casier")) yield return w;
            Check(g.Top is Keypad, "casier");
            Type("0317"); g.Top.Key(Keys.Enter);
            Check(g.Top is Keypad && !g.Has("mem1"), "mauvais code refusé");
            Type("0247"); g.Top.Key(Keys.Enter);
            yield return 5;
            foreach (var w in Drain()) yield return w;
            Check(g.Has("mem1"), "souvenir 1");
            foreach (var w in Use("anatole")) yield return w;
            foreach (var w in Drain()) yield return w;
            g.Cam.X = 0; g.Cam.Z = 1.2f; g.Cam.Yaw = -25; g.Cam.Pitch = 4;
            yield return 5; Shot("08_trois_portes");
            foreach (var w in Use("porteA")) yield return w;
            foreach (var w in Drain(0)) yield return w;
            Check(!g.Has("mem2"), "mauvaise porte");
            foreach (var w in Use("porteB")) yield return w;
            foreach (var w in Drain(0)) yield return w;
            Check(g.Has("mem2"), "souvenir 2");
            foreach (var w in Use("porteB")) yield return w;
            yield return 130;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Play("ecole")) yield return w;

            Check(g.Scene.Key == "gare", "gare");
            g.Cam.X = 4; g.Cam.Z = 7; g.Cam.Yaw = -40; g.Cam.Pitch = 4;
            yield return 30; Shot("09_gare");
            g.Hold(Keys.Z, true);
            yield return 9; Shot("09a_marche");
            yield return 14; Shot("09b_marche");
            g.Hold(Keys.Z, false);
            yield return 25; Shot("09c_arret");
            foreach (var w in Use("rebours")) yield return w;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("billet")) yield return w;
            yield return 8; Shot("10a_main");
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("horloge")) yield return w;
            Check(g.Top is ClockPuzzle, "horloge");
            yield return 2; Shot("10_horloge");
            for (int i = 0; i < 19; i++) g.Top.Key(Keys.Up);    // 4 h -> 23 h
            for (int i = 0; i < 5; i++) g.Top.Key(Keys.Right);  // 40 -> 05
            g.Top.Key(Keys.Enter);
            yield return 5;
            foreach (var w in Drain()) yield return w;
            Check(g.Has("mem3"), "souvenir 3");
            foreach (var w in Use("sibylle")) yield return w;
            foreach (var w in Drain(1, 2, 0)) yield return w;
            Check(g.Has("mem4"), "souvenir 4");
            g.Cam.X = 3; g.Cam.Z = 5; g.Cam.Yaw = -25; g.Cam.Pitch = 0;
            yield return 200; Shot("11_train");
            foreach (var w in Use("train")) yield return w;
            yield return 130;
            foreach (var w in Drain()) yield return w;

            foreach (var w in Play("chambre")) yield return w;
            foreach (var w in Play("galerie")) yield return w;
            foreach (var w in Play("cafe")) yield return w;
            Check(g.Scene.Key == "port", "port");
            g.Cam.X = 4; g.Cam.Z = 8.5f; g.Cam.Yaw = -30; g.Cam.Pitch = -2;
            yield return 30; Shot("12_port");
            foreach (var w in Use("capitaine")) yield return w;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("plaque")) yield return w;
            Check(g.Top is TextPrompt, "plaque");
            Type("Étoile"); g.Top.Key(Keys.Enter);
            yield return 5;
            foreach (var w in Drain()) yield return w;
            Check(g.Has("mem5"), "souvenir 5");
            foreach (var w in Use("leontine")) yield return w;
            foreach (var w in Drain()) yield return w;
            yield return 120;
            foreach (var bell in new[] { 0, 1, 0, 2, 3 })
                foreach (var w in Use("cloche" + bell)) yield return w;
            foreach (var w in Drain()) yield return w;
            Check(g.Has("mem6"), "souvenir 6");

            // sauvegarde par polaroïd puis rechargement
            g.Cam.Yaw = 180; g.Cam.Pitch = 0;
            g.TakePhoto();
            yield return 8; Shot("13a_flash_photo");
            yield return 55; Shot("13b_polaroid");
            yield return 50; Shot("13c_dos");
            while (g.Top is PolaroidShot) yield return 5;
            Check(Ui.ClickLabel("photo0"), "emplacement photo");
            yield return 30; Shot("13_mur_polaroids");
            yield return 80;
            var saved = SaveSystem.Load(0);
            Check(saved != null && saved.MemoryCount == 14 && File.Exists(SaveSystem.PhotoPath(0)), "polaroïd écrit");
            g.LoadState(saved);
            yield return 90;
            while (g.Top is TitleCard) yield return 5;
            Check(g.Scene.Key == "port" && g.Has("mem6") && g.Top == null, "rechargement");
            g.Push(new Pause(g)); yield return 30; Shot("21_pause");
            g.Push(new Options(g)); yield return 5; Shot("22_options"); g.Pop(g.Top); g.Pop(g.Top);
            g.Push(new Journal(g)); yield return 5; Shot("23_carnet"); g.Top.Key(Keys.Tab);
            g.ToMenu();
            yield return 60; Shot("14_menu_presque_range");
            g.Continue();
            yield return 90;
            while (g.Top is TitleCard) yield return 5;

            foreach (var w in Use("chemin")) yield return w;
            yield return 130;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Play("phare")) yield return w;
            Check(g.Scene.Key == "maison", "maison");
            yield return 60; Shot("15_maison");
            foreach (var w in Use("enfant")) yield return w;
            foreach (var w in Drain()) yield return w;
            foreach (var w in Use("commode")) yield return w;
            foreach (var w in Drain()) yield return w;
            Check(g.Has("mem7"), "souvenir 7");
            foreach (var w in Use("enfant")) yield return w;
            foreach (var w in Drain()) yield return w;
            Check(g.Top is TimelinePuzzle, "frise");
            yield return 2; Shot("16_frise");
            var order = ((TimelinePuzzle)g.Top).Order;
            for (int i = 0; i < order.Length; i++)
            {
                int j = Array.IndexOf(order, i);
                if (j == i) continue;
                Ui.ClickLabel("carte" + i); yield return 1;
                Ui.ClickLabel("carte" + j); yield return 1;
            }            Check(Ui.ClickLabel("C'est ma vie"), "valider la frise");
            yield return 3;
            foreach (var w in Drain()) yield return w;
                        yield return 3;
            yield return 5;
            foreach (var w in Drain()) yield return w;
            Check(g.Has("mem8") && g.State.Name == (female ? "Léna" : "Killian"), "nom retrouvé");
            foreach (var w in Use("carte")) yield return w;
            yield return 3; Check(Ui.ClickLabel("message0"), "message");
            yield return 45; Shot("17_carte_postale");
            Check(Ui.ClickLabel("Poster la carte"), "poster");
            yield return 360; Shot("18_epilogue");
            yield return 320;
            Shot("19_generique");
            Check(Ui.ClickLabel("Retour au menu"), "retour au menu");
            yield return 70; Shot("20_menu_range");
            Log("répliques jouées : " + Voice.Spoken + " ; enregistrées : " + Voice.Count + " ; sans enregistrement : " + Voice.Missed.Count);
            foreach (var miss in Voice.Missed) Log("MANQUE " + miss);
            Check(Voice.Spoken > 10, "sons du texte");
            foreach (var name in Music.Names)
            {
                var song = Music.Compose(name);
                float peak = 0; double energy = 0;
                foreach (var v in song) { peak = Math.Max(peak, Math.Abs(v)); energy += v * v; }
                Log("musique " + name + " : " + (song.Length / Audio.Rate) + " s, crête " + peak.ToString("0.00") + ", niveau " + Math.Sqrt(energy / song.Length).ToString("0.000"));
                Check(peak > 0.05f && peak <= 1, "musique " + name);
            }
            Log("SUCCÈS : l'aventure se termine.");
        }
    }
}
