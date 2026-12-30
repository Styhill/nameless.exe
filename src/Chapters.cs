// Cinq chapitres supplémentaires : l'école, la chambre de bonne, la galerie, le café, le phare.
// Chaque chapitre est une suite d'étapes ; chaque étape a lieu à un endroit du décor.
using System;
using System.Collections.Generic;

namespace Nameless
{
    class Stage
    {
        public string Station, Goal, Hint;
        public string[] Before, After;           // répliques « Qui|texte »
        public Func<Game, Puzzle> Puzzle;
        public string Code, Word;                // cadenas à chiffres ou mot à écrire
        public Quiz[] Quiz;
        public string Hunt; public int Count;    // objets à retrouver avant de parler
        public int Memory;
    }

    class Quiz
    {
        public string Question; public string[] Answers; public int Good;
        public Quiz(string q, int good, params string[] a) { Question = q; Good = good; Answers = a; }
    }

    class Spot
    {
        public string Id, Label, Prop, Idle;
        public float X, Z, Turn;
        public Spot(string id, string prop, float x, float z, float turn, string label, string idle)
        {
            Id = id; Prop = prop; X = x; Z = z; Turn = turn; Label = label; Idle = idle;
        }
    }

    class Chapter
    {
        public string Key, Title, Card, Arrival, Next, Backdrop, Leave;
        public int Wall, FloorA, FloorB, Fog, Ambient, Moon, Lamp;
        public bool Indoors = true;
        public readonly List<Spot> Spots = new List<Spot>();
        public readonly List<Npc> People = new List<Npc>();
        public readonly List<float[]> Finds = new List<float[]>(); // x, y, z
        public string FindName, FindLabel;
        public readonly List<Stage> Stages = new List<Stage>();
    }

    static class Chapters
    {
        public static readonly string[] Keys = { "ecole", "chambre", "galerie", "cafe", "phare" };

        public static bool Has(string key) { return Array.IndexOf(Keys, key) >= 0; }

        static Col C(int rgb) { return new Col(rgb); }
        static string[] L(params string[] lines) { return lines; }

        static Npc Person(string name, float x, float z, int coat, int hair, string extra, float scale = 1)
        {
            return new Npc { Name = name, X = x, Z = z, Coat = C(coat), Hair = C(hair), Extra = extra, Scale = scale };
        }

        public static int Progress(Game g, Chapter c)
        {
            int i = 0;
            while (i < c.Stages.Count && g.Has(c.Key + i)) i++;
            return i;
        }

        public static int Found(Game g, Chapter c)
        {
            int n = 0;
            for (int i = 0; i < c.Finds.Count; i++) if (g.Has(c.Key + "_o" + i)) n++;
            return n;
        }

        public static string Objective(Game g)
        {
            var c = Get(g.Scene.Key);
            int p = Progress(g, c);
            if (p >= c.Stages.Count) return c.Leave;
            var st = c.Stages[p];
            return st.Hunt != null ? st.Goal + " (" + Found(g, c) + "/" + st.Count + ")" : st.Goal;
        }

        public static string Hint(Game g)
        {
            var c = Get(g.Scene.Key);
            int p = Progress(g, c);
            return p >= c.Stages.Count ? "La porte du fond, côté nord." : c.Stages[p].Hint;
        }

        static void Speak(Game g, string[] lines)
        {
            if (lines == null) return;
            foreach (var line in lines)
            {
                int i = line.IndexOf('|');
                g.Say(line.Substring(0, i), line.Substring(i + 1));
            }
        }

        static void Complete(Game g, Chapter c, int index)
        {
            var st = c.Stages[index];
            g.Set(c.Key + index);
            if (st.Memory > 0) g.Do(() => g.Recover(st.Memory));
            g.Do(() => Speak(g, st.After));
        }

        static void Ask(Game g, Chapter c, int index, int q)
        {
            var quiz = c.Stages[index].Quiz;
            if (q >= quiz.Length) { Complete(g, c, index); return; }
            g.Choice(quiz[q].Question, quiz[q].Answers, i =>
            {
                if (i == quiz[q].Good) { Audio.Play("clic"); Ask(g, c, index, q + 1); return; }
                Audio.Play("non");
                g.Say("Moi", "Non, ce n'est pas ça. Je reprends depuis le début.");
            });
        }

        static void Run(Game g, Chapter c, int index)
        {
            var st = c.Stages[index];
            if (st.Hunt != null && Found(g, c) < st.Count) { Speak(g, st.Before); return; }
            if (st.Hunt == null) Speak(g, st.Before);
            if (st.Puzzle != null)
                g.Do(() => { var p = st.Puzzle(g); p.Solved = () => Complete(g, c, index); g.Push(p); });
            else if (st.Code != null)
                g.Do(() => g.Push(new Keypad(g, "CADENAS", st.Code.Length, code =>
                {
                    if (code != st.Code) return "Rien ne bouge.";
                    Audio.Play("porte");
                    Complete(g, c, index);
                    return null;
                })));
            else if (st.Word != null)
                g.Do(() => g.Push(new TextPrompt(g, st.Goal, "Écrivez votre réponse.", 16, text =>
                {
                    bool agreed = st.Word == "heureux" && Game.Normalize(text) == "HEUREUSE";
                    if (!agreed && Game.Normalize(text) != Game.Normalize(st.Word)) return "Non… ce n'est pas ce mot.";
                    Complete(g, c, index);
                    return null;
                })));
            else if (st.Quiz != null) g.Do(() => Ask(g, c, index, 0));
            else Complete(g, c, index);
        }

        // ================================================================ la scène
        public static Scene Build(string key, Game g)
        {
            var c = Get(key);
            var s = new Scene
            {
                Title = c.Title, Backdrop = Art.Backdrop(c.Backdrop), Ambience = c.Indoors ? "hopital" : "mer",
                Fog = C(c.Fog), Ambient = C(c.Ambient), Moon = C(c.Moon), FogDensity = 0.01f,
                SpawnX = 0, SpawnZ = 5.4f, SpawnYaw = 0, MinX = -9, MaxX = 9, MinZ = -6.6f, MaxZ = 6.8f
            };
            if (key == "ecole" || key == "galerie") s.Ambience = "vent";
            s.Static += () => { Room(c); Dressing.Draw(c.Key); };
            foreach (var box in Dressing.Solids(c.Key)) s.Solid(box[0], box[1], box[2], box[3]);
            if (key == "cafe") s.Text(-3.9f, 2.95f, -6.86f, 0, 3.6f, "LES INSOMNIAQUES", 0xff7ac0).MaxHeight = 0.55f;
            if (key == "galerie") s.Text(-3.9f, 2.85f, -6.86f, 0, 2.6f, "GALERIE VERRINE", 0x2a2030).MaxHeight = 0.45f;
            if (key == "ecole") s.Text(-6.2f, 2.75f, -6.86f, 0, 2.6f, "CM2 — M. CRAIE", 0xf0e8d0).MaxHeight = 0.4f;
            float[] lx = { -5.5f, 5.5f, 0 }, lz = { -3, 1, 4 };
            for (int i = 0; i < 3; i++) s.Light(lx[i], 3.1f, lz[i], c.Lamp, 10);
            foreach (var spot in c.Spots)
            {
                var sp = spot;
                bool person = sp.Prop == "personne";
                if (!person)
                {
                    s.Static += () => Furniture.Draw(sp);
                    if (sp.Prop != "tapis") s.Solid(sp.X, sp.Z, Furniture.Width(sp.Prop, sp.Turn), Furniture.Width(sp.Prop, sp.Turn + 90));
                }
                var item = s.Add(sp.Id, sp.X, person ? 1.45f : 1.15f, sp.Z, () => sp.Label, () =>
                {
                    int p = Progress(g, c);
                    if (p < c.Stages.Count && c.Stages[p].Station == sp.Id) Run(g, c, p);
                    else g.Say("Moi", sp.Idle);
                });
                item.Reach = 2.7f;
            }
            foreach (var n in c.People) s.Npcs.Add(n);
            var shown = new List<int>();
            for (int i = 0; i < c.Finds.Count; i++)
            {
                int k = i;
                var f = c.Finds[i];
                s.Add("o" + k, f[0], f[1], f[2], () =>
                {
                    int p = Progress(g, c);
                    bool hunting = p < c.Stages.Count && c.Stages[p].Hunt != null;
                    return hunting && !g.Has(c.Key + "_o" + k) ? c.FindLabel : "";
                }, () =>
                {
                    g.Set(c.Key + "_o" + k);
                    Audio.Play("clic");
                    g.Toast(c.FindName + " : " + Found(g, c) + " / " + c.Finds.Count);
                }).Reach = 2.7f;
            }
            // la sortie, au fond
            // la porte reste fermée : c'est le personnage qui l'ouvrira
            s.Add("sortie", 0, 1.3f, -6.6f, () => Progress(g, c) >= c.Stages.Count ? c.Leave : "Regarder la porte", () =>
            {
                if (Progress(g, c) >= c.Stages.Count) { Audio.Play("grince"); g.Goto(c.Next, Get(c.Next) != null ? Get(c.Next).Card : NextCard(c.Next)); }
                else g.Say("Moi", "Fermée. Il me reste des choses à comprendre ici.");
            }).Reach = 2.6f;
            s.Dynamic = time =>
            {
                Door(Math.Max(0, g.Passing), c);
                if (g.Passing < 0 && Progress(g, c) >= c.Stages.Count) // un rai de lumière : on peut sortir
                    Gfx.Box(0, 0.015f, -6.77f, 1.55f, 0.025f, 0.03f, Gfx.Glow(0xffe0a0));
                int p = Progress(g, c);
                bool hunting = p < c.Stages.Count && c.Stages[p].Hunt != null;
                for (int i = 0; i < c.Finds.Count; i++)
                    if (!g.Has(c.Key + "_o" + i)) Furniture.Find(c.Key, c.Finds[i], time + i, hunting);
            };
            return s;
        }

        static string NextCard(string key)
        {
            if (key == "gare") return "Chapitre III\nLa gare des Heures";
            if (key == "port") return "Chapitre VII\nPort-Lanoë";
            return "Chapitre IX\nLa lampe à la fenêtre";
        }

        static void Door(float open, Chapter c)
        {
            float k = Passage.Swing(open);
            float turned = Math.Min(1, open / 0.14f) * (open < 0.6f ? 45 : 45 * Math.Max(0, 1 - (open - 0.6f) * 4));
            if (open > 0.14f) // derrière : le lieu suivant
            {
                Gfx.Floor(-0.8f, -7.2f, 0.8f, -7.0f, 0.001f, C(c.Wall).Mul(0.3f));
                GL.glPushMatrix(); GL.glTranslatef(0, 0, -7.19f); Beyond.Draw(c.Next); GL.glPopMatrix();
            }
            foreach (float x in new[] { -0.86f, 0.86f }) Gfx.Box(x, 1.25f, -6.85f, 0.14f, 2.5f, 0.14f, C(c.Wall).Mul(0.34f)); // le chambranle, un seul
            Gfx.Box(0, 2.56f, -6.85f, 1.86f, 0.12f, 0.14f, C(c.Wall).Mul(0.34f));
            GL.glPushMatrix();
            GL.glTranslatef(-0.8f, 0, -6.84f);
            GL.glRotatef(-k * 100, 0, 1, 0);
            Gfx.Box(0.8f, 1.25f, 0, 1.6f, 2.5f, 0.09f, C(c.Wall).Mul(0.55f));
            foreach (float y in new[] { 0.6f, 1.85f }) Gfx.Box(0.8f, y, 0.055f, 1.2f, 0.75f, 0.02f, C(c.Wall).Mul(0.72f));
            Gfx.Box(1.42f, 1.15f, 0.055f, 0.08f, 0.24f, 0.02f, new Col(0x8a7040));                // la plaque
            GL.glTranslatef(1.42f, 1.15f, 0.09f);
            GL.glRotatef(turned, 0, 0, 1);
            Shapes.Rod(0, 0, -0.04f, 0, 0, 0.02f, 0.022f, Gfx.Glow(0xf2c14e));
            Shapes.Rod(0, 0, 0.02f, -0.19f, 0, 0.02f, 0.022f, Gfx.Glow(0xf2c14e));               // la poignée
            GL.glPopMatrix();
        }

        static void Room(Chapter c)
        {
            for (int x = -9; x < 9; x++)
                for (int z = -7; z < 7; z++)
                    Gfx.Floor(x, z, x + 1, z + 1, 0, C(((x + z) & 1) == 0 ? c.FloorA : c.FloorB));
            var wall = C(c.Wall);
            var r = new Random(c.Key.Length * 31 + c.Key[0]);
            Gfx.Material(c.Indoors ? 3 : 2);
            if (!c.Indoors)
            {
                // terrasse du phare : un muret, la mer tout autour
                foreach (int k in new[] { -1, 1 })
                {
                    Gfx.Box(k * 9.1f, 0.45f, 0, 0.3f, 0.9f, 14, wall);
                    Gfx.Box(k * 5, 0.45f, 7.1f, 8.2f, 0.9f, 0.3f, wall);
                }
                Gfx.Box(0, 0.45f, 7.1f, 2, 0.9f, 0.3f, wall);
                foreach (int k in new[] { -1, 1 }) Gfx.Box(k * 5, 1.6f, -7.05f, 8.4f, 3.2f, 0.25f, wall);
                Gfx.Box(0, 2.85f, -7.05f, 1.6f, 0.7f, 0.25f, wall);
                Shapes.Lighthouse(0, -0.2f, -12.6f, 1.45f);
                for (int i = 0; i < 160; i++)
                    Shapes.Ball((float)r.NextDouble() * 18 - 9, 0.004f, (float)r.NextDouble() * 14 - 7, 0.2f, 0.012f, 0.15f, C(c.FloorA).Mul(1.2f), 8);
                return;
            }
            Gfx.Floor(-9, -7, 9, 7, 3.4f, wall.Mul(0.42f));
            foreach (int k in new[] { -1, 1 })
            {
                Gfx.Box(k * 9.1f, 0.55f, 0, 0.25f, 1.1f, 14, wall.Mul(0.75f));
                Gfx.Box(k * 9.1f, 3.05f, 0, 0.25f, 0.7f, 14, wall);
                for (float z = -7; z <= 7; z += 2.8f) Gfx.Box(k * 9.1f, 1.9f, z, 0.26f, 1.6f, 0.9f, wall);
                Gfx.Box(k * 5, 1.7f, -7.05f, 8.4f, 3.4f, 0.25f, wall);
                Gfx.Box(k * 8.94f, 0.08f, 0, 0.06f, 0.16f, 14, wall.Mul(0.45f));
            }
            Gfx.Box(0, 2.95f, -7.05f, 1.6f, 0.9f, 0.25f, wall);
            Gfx.Box(0, 1.7f, 7.05f, 18, 3.4f, 0.25f, wall);
            for (float z = -5; z <= 5; z += 2.5f) Gfx.Box(0, 3.33f, z, 18, 0.14f, 0.22f, wall.Mul(0.3f));
            foreach (float x in new[] { -5.5f, 0f, 5.5f })
            {
                float z = x < 0 ? -3 : (x > 0 ? 1 : 4);
                Gfx.Box(x, 3.27f, z, 0.03f, 0.26f, 0.03f, C(0x22242f));
                Gfx.Cyl(x, 3.0f, z, 0.34f, 0.08f, 0.18f, Gfx.Glow(0xffe2b0), 14);
            }
            for (int i = 0; i < 26; i++) // lambris et cadres
            {
                float x = -8.4f + i * 0.67f;
                if (Math.Abs(x) > 1.3f) Gfx.Box(x, 0.55f, -6.91f, 0.05f, 1.0f, 0.03f, wall.Mul(0.6f));
                Gfx.Box(x, 0.55f, 6.91f, 0.05f, 1.0f, 0.03f, wall.Mul(0.6f));
            }
            Gfx.Material(0);
            foreach (float x in new[] { -6.5f, -3.5f, 3.5f, 6.5f })
            {
                Gfx.Box(x, 2.1f, 6.9f, 1.1f, 0.85f, 0.05f, C(0xd9a04a));
                Gfx.Box(x, 2.1f, 6.86f, 0.95f, 0.7f, 0.02f, C(new[] { 0x2f6a8a, 0x6a4a8a, 0x3a7a5a, 0x8a4a4a }[r.Next(4)]));
            }
        }

        // ================================================================ les cinq chapitres
        static readonly Dictionary<string, Chapter> cache = new Dictionary<string, Chapter>();

        public static Chapter Get(string key)
        {
            Chapter c;
            if (cache.TryGetValue(key, out c)) return c;
            if (key == "ecole") c = School();
            else if (key == "chambre") c = Attic();
            else if (key == "galerie") c = Gallery();
            else if (key == "cafe") c = Cafe();
            else if (key == "phare") c = Lighthouse();
            else return null;
            cache[key] = c;
            return c;
        }

        static Chapter School()
        {
            var c = new Chapter
            {
                Key = "ecole", Title = "L'école Saint-Yves", Card = "Chapitre II\nL'école Saint-Yves", Next = "gare", Backdrop = "ecole", Leave = "Sortir vers la gare",
                Arrival = "L'escalier de l'hôpital débouche dans une salle de classe. La craie, l'encre, la cire. Je connais cette odeur.",
                Wall = 0x8aa88a, FloorA = 0x7a5a44, FloorB = 0x6e503c, Fog = 0x101a1c, Ambient = 0x46585a, Moon = 0x34505a, Lamp = 0x8a7a5a,
                FindName = "Crayons", FindLabel = "Ramasser le crayon de couleur"
            };
            c.People.Add(Person("M. Craie", -3.2f, -4.6f, 0x3a3f4a, 0xc8c4bc, "lunettes", 1.1f));
            c.People.Add(Person("Mme Plumeau", 4.6f, 2.6f, 0x4a7ab0, 0x7a4a2a, "robe chignon", 0.96f));
            c.Spots.Add(new Spot("craie", "personne", -3.2f, -4.6f, 0, "Parler au maître", "Il dicte à une classe vide, ponctuation comprise."));
            c.Spots.Add(new Spot("plumeau", "personne", 4.6f, 2.6f, 0, "Parler à la concierge", "Elle balaie toujours le même mètre carré."));
            c.Spots.Add(new Spot("tableau", "tableau", -6.2f, -6.5f, 0, "Examiner le tableau noir", "Des mots à demi effacés. Ma main veut les finir."));
            c.Spots.Add(new Spot("marelle", "tapis", 0, -1, 0, "Examiner la marelle chiffrée", "Une marelle de neuf cases. J'y ai sauté des heures."));
            c.Spots.Add(new Spot("armoire", "armoire", 8.4f, -3, -90, "Ouvrir l'armoire aux dessins", "Fermée. Ça sent la gouache sèche."));
            c.Spots.Add(new Spot("pupitre", "bureau", -5.5f, 2, 0, "Regarder mon pupitre", "Un phare est gravé au compas dans le bois."));
            c.Spots.Add(new Spot("vitrine", "vitrine", 6.2f, -6.4f, 0, "Regarder la vitrine des prix", "Des coupes ternies et un ruban bleu."));
            foreach (var f in new[] { new float[] { -8.4f, 0.1f, -2 }, new float[] { 7.8f, 0.1f, 5.6f }, new float[] { -7, 0.1f, 6 }, new float[] { 2.6f, 0.1f, -5.8f }, new float[] { 8.3f, 0.1f, 0.6f }, new float[] { -1.8f, 0.1f, 3.2f } }) c.Finds.Add(f);

            c.Stages.Add(new Stage { Station = "craie", Goal = "Saluer le maître", Hint = "L'homme en gris, près du tableau.",
                Before = L("M. Craie|Entrez virgule asseyez-vous virgule et taisez-vous point.",
                    "M. Craie|Vous êtes en retard de vingt-trois ans virgule à la louche point. Vous aurez une retenue point.",
                    "Moi|Vous me connaissez ?",
                    "M. Craie|Je connais vos marges point d'exclamation. Des phares virgule des phares virgule encore des phares point. Parlez à la concierge point.") });
            c.Stages.Add(new Stage { Station = "plumeau", Goal = "Retrouver les crayons de Mme Plumeau", Hint = "Six crayons : le long des murs, sous les meubles et près du tableau.", Hunt = "crayons", Count = 6,
                Before = L("Mme Plumeau|Ah, un grand ! Moi je balaie les souvenirs, et il y en a qui résistent.",
                    "Mme Plumeau|Six crayons de couleur ont roulé partout. Rapportez-les-moi et je vous ouvrirai des choses."),
                After = L("Mme Plumeau|Les six ! C'était votre boîte, vous savez. Le bleu est plus court : vous faisiez beaucoup de mer.",
                    "Mme Plumeau|Vos dessins sont dans l'armoire, mais elle n'obéit qu'au tableau.") });
            c.Stages.Add(new Stage { Station = "tableau", Goal = "Déchiffrer le tableau noir", Hint = "Tournez la molette jusqu'à lire une phrase française, puis écrivez ce que la phrase demande.",
                Before = L("Moi|Une écriture secrète. On se passait des mots comme ça, sous les tables."),
                Puzzle = g => new Cipher(g, "Le mot secret", "Chaque lettre a été décalée. Retrouvez la phrase, puis répondez-lui.", "ECRIS CE QUI ECLAIRE LES BATEAUX", 3, "PHARE"),
                After = L("M. Craie|Phare point. Zéro faute point. C'est suspect point.") });
            c.Stages.Add(new Stage { Station = "marelle", Goal = "Résoudre la marelle chiffrée", Hint = "Le 5 va au centre. Les coins reçoivent les nombres pairs.",
                Before = L("M. Craie|Récréation virgule mais utile point. Quinze partout point."),
                Puzzle = g => new MagicSquare(g, "La marelle magique"),
                After = L("Moi|La dalle du milieu se soulève. Dessous, une petite clé rouillée.") });
            c.Stages.Add(new Stage { Station = "armoire", Goal = "Ouvrir l'armoire aux dessins", Hint = "Mémorisez la place de chaque dessin.",
                Before = L("Moi|La clé tourne. Des dessins en vrac, tous en double : je refaisais toujours deux fois le même."),
                Puzzle = g => new Pairs(g, "Les dessins en double", 10, 41),
                Memory = 9,
                After = L("Mme Plumeau|Vous les donniez à votre mère, et vous gardiez la copie. Au cas où elle perde l'original.") });
            c.Stages.Add(new Stage { Station = "pupitre", Goal = "Retrouver le dessin du concours", Hint = "Il est sur votre pupitre.",
                Before = L("Moi|Sous le couvercle, un dessin déchiré en neuf. Le phare, la nuit, avec la fenêtre de la maison allumée."),
                Puzzle = g => new Sliding(g, "Le dessin déchiré", 1),
                After = L("Moi|Au dos, une écriture d'adulte : « Premier prix, classe de CM2 ».") });
            c.Stages.Add(new Stage { Station = "craie", Goal = "Montrer le dessin au maître", Hint = "Répondez comme un élève qui s'est souvenu.",
                Before = L("M. Craie|Interrogation orale point. Trois questions point. Posez vos cahiers point."),
                Quiz = new[] {
                    new Quiz("« Que dessiniez-vous dans toutes les marges ? »", 1, "Des chevaux", "Des phares", "Des trains"),
                    new Quiz("« À qui donniez-vous l'original ? »", 0, "À ma mère", "Au maître", "À la concierge"),
                    new Quiz("« Quelle couleur usiez-vous le plus ? »", 2, "Le rouge", "Le noir", "Le bleu") },
                After = L("M. Craie|Dix sur dix point. Allez recevoir votre prix virgule il attend depuis longtemps point.") });
            c.Stages.Add(new Stage { Station = "vitrine", Goal = "Ouvrir la vitrine des prix", Hint = "Le nombre de crayons, puis de cases de la marelle, puis de paires.",
                Before = L("Mme Plumeau|Le cadenas ? Crayons, cases, paires. Dans l'ordre. J'ai tout compté en balayant."),
                Code = "6910",
                Memory = 10,
                After = L("M. Craie|Le prix est à vous point. Maintenant filez virgule vous avez un train à prendre point.") });
            return c;
        }

        static Chapter Attic()
        {
            var c = new Chapter
            {
                Key = "chambre", Title = "La chambre sous les toits", Card = "Chapitre IV\nSous les toits de Paris", Next = "galerie", Backdrop = "toits", Leave = "Descendre vers la galerie",
                Arrival = "Le train de nuit s'arrête dans une chambre de neuf mètres carrés. Des toits à perte de vue. Paris.",
                Wall = 0xb89a80, FloorA = 0x8a6448, FloorB = 0x7a563c, Fog = 0x171228, Ambient = 0x52465e, Moon = 0x40406a, Lamp = 0x96724a,
                FindName = "Cartes postales", FindLabel = "Ramasser la carte non envoyée"
            };
            c.People.Add(Person("M. Loyer", -5.4f, -3.6f, 0x5a3a2a, 0x22180f, "chapeau", 1.05f));
            var cat = Person("Gaspard", 5.2f, -2.2f, 0x2a2730, 0x2a2730, "chat", 0.92f);
            cat.Skin = C(0x55505e);
            c.People.Add(cat);
            c.Spots.Add(new Spot("loyer", "personne", -5.4f, -3.6f, 0, "Parler au propriétaire", "Il calcule à voix basse le prix de ma respiration."));
            c.Spots.Add(new Spot("gaspard", "personne", 5.2f, -2.2f, 0, "Parler à… ce monsieur", "Il se lèche le revers de la manche."));
            c.Spots.Add(new Spot("compteur", "machine", -8.4f, 1.5f, 90, "Regarder le compteur électrique", "Le compteur tourne même la nuit."));
            c.Spots.Add(new Spot("planche", "chevalet", -3, -6.2f, 0, "Regarder la planche à dessin", "Une feuille blanche, scotchée depuis des mois."));
            c.Spots.Add(new Spot("malle", "coffre", 6, 4.6f, 180, "Ouvrir la malle", "Elle ferme à quatre chiffres."));
            c.Spots.Add(new Spot("tuyaux", "machine", 8.4f, 1.8f, -90, "Réparer le chauffage", "Le radiateur est glacé."));
            c.Spots.Add(new Spot("lit", "lit", -6.4f, 4.6f, 0, "Regarder le lit", "Un matelas, et dessous, des enveloppes."));
            foreach (var f in new[] { new float[] { -8.2f, 0.1f, -5.6f }, new float[] { 8.2f, 0.1f, -5.6f }, new float[] { 1.8f, 0.1f, 6.2f }, new float[] { -8.3f, 0.1f, 3.4f }, new float[] { 3.4f, 0.1f, -4 }, new float[] { 8.2f, 0.1f, 4 }, new float[] { -2.2f, 0.1f, 2 } }) c.Finds.Add(f);

            c.Stages.Add(new Stage { Station = "loyer", Goal = "Écouter le propriétaire", Hint = "Le monsieur au chapeau.",
                Before = L("M. Loyer|Vous voilà ! Trois mois de loyer, plus la vue, plus l'air, plus deux soupirs que je vous ai entendu pousser.",
                    "Moi|J'habitais ici ?",
                    "M. Loyer|Habiter, c'est un grand mot, facturé à part. Vous dessiniez la nuit et vous n'allumiez pas, par économie.",
                    "M. Loyer|Le courant est coupé. Rétablissez-le, c'est à vos frais.") });
            c.Stages.Add(new Stage { Station = "compteur", Goal = "Rétablir le courant", Hint = "Commencez par la rangée du haut, puis corrigez rangée par rangée.",
                Puzzle = g => new Lights(g, "Le tableau électrique", 4, 77),
                After = L("M. Loyer|La lumière ! Je vous compte l'allumage. Maintenant ramassez vos papiers, c'est un taudis.") });
            c.Stages.Add(new Stage { Station = "gaspard", Goal = "Rassembler les cartes jamais envoyées", Hint = "Sept cartes postales, dans les coins et le long des murs.", Hunt = "cartes", Count = 7,
                Before = L("Gaspard|Miaou. Je veux dire : bonsoir. Je ne suis pas un chat, c'est une rumeur.",
                    "Gaspard|Vos cartes postales traînent partout. Sept. Toutes commencées, aucune finie. Rapportez-les, j'aime m'asseoir dessus."),
                After = L("Gaspard|Sept fois « Chère Maman ». Et sept fois rien après. Même moi j'aurais trouvé quelque chose. Je ne suis pas un chat.") });
            c.Stages.Add(new Stage { Station = "planche", Goal = "Recomposer l'affiche commandée", Hint = "Placez d'abord toute la première ligne.",
                Before = L("Moi|Une commande déchirée de rage. Une affiche pour un train. J'en ai dessiné des centaines, pour payer la chambre."),
                Puzzle = g => new Sliding(g, "L'affiche déchirée", 2),
                After = L("Gaspard|Joli. On vous l'a payée le prix d'un sandwich.") });
            c.Stages.Add(new Stage { Station = "tuyaux", Goal = "Réparer le chauffage", Hint = "Commencez par les bords : une pièce n'y a qu'une orientation possible.",
                Before = L("M. Loyer|Le chauffage est en supplément, la panne est offerte."),
                Puzzle = g => new Pipes(g, "La tuyauterie", 12),
                Memory = 11,
                After = L("M. Loyer|Chaud ! Profitez-en, c'est à la minute.") });
            c.Stages.Add(new Stage { Station = "gaspard", Goal = "Interroger Gaspard sur la malle", Hint = "Un seul des trois énoncés de Gaspard est vrai à chaque fois.",
                Before = L("Gaspard|Le code de la malle ? Je vous le vends contre trois bonnes réponses. Je mens souvent, mais poliment."),
                Quiz = new[] {
                    new Quiz("« J'ai quatre pattes, je miaule, et je ne suis pas un chat. Que suis-je ? »", 2, "Un chien", "Une table", "Un menteur"),
                    new Quiz("« Sept cartes commencées, aucune envoyée. Que manquait-il ? »", 0, "Le courage", "Les timbres", "L'adresse"),
                    new Quiz("« Qu'est-ce qui attend à la fenêtre et ne se couche jamais ? »", 1, "La lune", "Une lampe", "Vous") },
                After = L("Gaspard|Bien. Le code, c'est le nombre de cartes, le nombre de mois de loyer, puis l'année où vous êtes arrivé en âge : dix-neuf. Sept, trois, dix-neuf.") });
            c.Stages.Add(new Stage { Station = "malle", Goal = "Ouvrir la malle", Hint = "7, 3, 19 : quatre chiffres.",
                Code = "7319",
                Before = L("Moi|Quatre molettes."),
                After = L("Moi|Dedans : mes carnets. Dix ans de croquis, et sur chaque dernière page, la même fenêtre éclairée.") });
            c.Stages.Add(new Stage { Station = "lit", Goal = "Lire ce qui dort sous le matelas", Hint = "La réponse est le mot que vous n'arriviez pas à écrire après « Chère Maman ».",
                Before = L("Moi|Une dernière carte. Une seule phrase presque entière : « Tu me… » Le verbe manque. Celui qu'on dit quand quelqu'un n'est pas là."),
                Word = "manques",
                Memory = 12,
                After = L("Gaspard|Vous voyez. Ce n'était pas long à écrire. Descendez : votre exposition ouvre ce soir.") });
            return c;
        }

        static Chapter Gallery()
        {
            var c = new Chapter
            {
                Key = "galerie", Title = "La galerie Verrine", Card = "Chapitre V\nLe soir du vernissage", Next = "cafe", Backdrop = "paris", Leave = "Sortir prendre un café",
                Arrival = "Mon nom est sur la vitrine, mais effacé. Des chaises alignées. Du mousseux tiède. Personne.",
                Wall = 0xd8d0c8, FloorA = 0x44404e, FloorB = 0x3c3846, Fog = 0x16121e, Ambient = 0x5c5660, Moon = 0x40406a, Lamp = 0x8a8078
            };
            c.People.Add(Person("Mme Verrine", -4.8f, 2.2f, 0x8a1c40, 0x1a1014, "robe chignon", 1.04f));
            c.People.Add(Person("Le Critique", 4.6f, -3.6f, 0x222230, 0x9a9aa4, "chapeau lunettes", 1.08f));
            c.People.Add(Person("Firmin", 7, 3.8f, 0x2f4a6a, 0x5a5a5a, "casquette", 1));
            c.Spots.Add(new Spot("verrine", "personne", -4.8f, 2.2f, 0, "Parler à la galeriste", "Elle regarde sa montre, puis le prix de sa montre."));
            c.Spots.Add(new Spot("critique", "personne", 4.6f, -3.6f, 0, "Parler au critique", "Il prend des notes sur un mur vide."));
            c.Spots.Add(new Spot("firmin", "personne", 7, 3.8f, 0, "Réveiller le gardien", "Il dort debout avec beaucoup de métier."));
            c.Spots.Add(new Spot("palette", "chevalet", -6.4f, -6.2f, 0, "Reprendre la toile inachevée", "Il manque une seule teinte."));
            c.Spots.Add(new Spot("cadres", "chevalets", 0, 1, 0, "Ranger les cadres", "Des cadres empilés de travers."));
            c.Spots.Add(new Spot("fusibles", "machine", 8.4f, -1.2f, -90, "Ouvrir le boîtier des projecteurs", "Les projecteurs sont morts."));
            c.Spots.Add(new Spot("cartels", "cimaise", 5.8f, -6.4f, 0, "Replacer les cartels", "Les étiquettes ont été mélangées."));
            c.Spots.Add(new Spot("livre", "bureau", -7, -1.6f, 90, "Ouvrir le livre d'or", "Des pages blanches."));

            c.Stages.Add(new Stage { Station = "verrine", Goal = "Parler à la galeriste", Hint = "La dame en rouge.",
                Before = L("Mme Verrine|Mon cher ! Trois cents euros de retard. Le vernissage est à sept cents, le mousseux à douze, les invités à zéro.",
                    "Mme Verrine|Il manque une toile. La grande. Vous n'avez jamais trouvé la couleur de la fenêtre.") });
            c.Stages.Add(new Stage { Station = "palette", Goal = "Retrouver la couleur de la fenêtre", Hint = "Beaucoup d'ocre, un peu de carmin, et une seule goutte d'outremer.",
                Before = L("Moi|La couleur d'une lampe derrière une vitre, vue de la mer, en décembre."),
                Puzzle = g => new Mixing(g, "La couleur de la lampe", 3, 7, 1),
                After = L("Moi|C'est elle. Je l'avais dans l'œil depuis l'enfance.") });
            c.Stages.Add(new Stage { Station = "cadres", Goal = "Empiler les cadres pour l'accrochage", Hint = "Avec cinq cadres, le premier part sur le dernier chevalet.",
                Before = L("Mme Verrine|Les cadres, sur le chevalet du fond. Un grand ne se pose jamais sur un petit, c'est une question de cote."),
                Puzzle = g => new Hanoi(g, "Les cinq cadres", 5),
                After = L("Mme Verrine|Impeccable. Je vous facture mon admiration.") });
            c.Stages.Add(new Stage { Station = "firmin", Goal = "Réveiller le gardien", Hint = "Répondez à ses devinettes de dormeur.",
                Before = L("Firmin|Hein ? Je ne dors pas, je surveille l'intérieur de mes paupières.",
                    "Firmin|La clé du boîtier ? Dites-moi d'abord trois choses."),
                Quiz = new[] {
                    new Quiz("« Combien de visiteurs ce soir ? »", 0, "Aucun", "Sept cents", "Trois cents"),
                    new Quiz("« Qu'est-ce qui manquait à la grande toile ? »", 1, "La mer", "La couleur de la fenêtre", "La signature"),
                    new Quiz("« Et qui auriez-vous voulu voir entrer ? »", 2, "Un acheteur", "Le critique", "Ma mère") },
                After = L("Firmin|Elle serait venue, si vous lui aviez dit la date. Tenez, la clé.") });
            c.Stages.Add(new Stage { Station = "fusibles", Goal = "Rallumer les projecteurs", Hint = "Partez de la source à gauche et avancez pièce par pièce.",
                Puzzle = g => new Pipes(g, "Le circuit des projecteurs", 58),
                Memory = 13,
                After = L("Le Critique|De la lumière sur le vide. C'est audacieux. C'est nul. C'est audacieux.") });
            c.Stages.Add(new Stage { Station = "cartels", Goal = "Rendre à chaque toile son titre et sa place", Hint = "Commencez par les certitudes : la fenêtre, puis le phare.",
                Before = L("Le Critique|Si vous attribuez correctement vos propres œuvres, j'écrirai que vous existez."),
                Puzzle = g => new Deduction(g, "Les quatre toiles",
                    new[] { "Toile rouge", "Toile bleue", "Toile jaune", "Toile noire" },
                    new[] { "Le Quai", "La Fenêtre", "L'Étoile", "Le Phare" },
                    new[] { "Mur du nord", "Mur du sud", "Mur de l'est", "Mur de l'ouest" },
                    new[] {
                        "La Fenêtre est la toile jaune, et elle n'est pas au nord.",
                        "Le Phare est accroché au nord. Ce n'est ni la toile rouge ni la jaune.",
                        "La toile bleue est à l'ouest.",
                        "L'Étoile n'est ni noire ni rouge.",
                        "Le Quai est à l'est.",
                        "La toile rouge ne regarde pas le sud."
                    },
                    new[] { 0, 2, 1, 3 }, new[] { 2, 3, 1, 0 }),
                After = L("Le Critique|Vous existez. Je le regrette. C'est très beau.") });
            c.Stages.Add(new Stage { Station = "livre", Goal = "Lire le livre d'or", Hint = "Sa condition, sur le quai : « Envoie-moi une carte quand tu seras… »",
                Before = L("Moi|Une seule ligne, d'une écriture tremblée, envoyée par la poste et collée là : « Je n'ai pas pu venir. Je suis fière. M. »",
                    "Moi|Et dessous, une question que je me suis posée ce soir-là. Qu'est-ce que j'attendais, au juste, pour rentrer ? D'être quoi ?"),
                Word = "heureux",
                Memory = 14,
                After = L("Mme Verrine|Heureux ? Ça, je ne l'ai pas en stock. Essayez le café d'en face.") });
            return c;
        }

        static Chapter Cafe()
        {
            var c = new Chapter
            {
                Key = "cafe", Title = "Le café des Insomniaques", Card = "Chapitre VI\nLa nuit du message", Next = "port", Backdrop = "nuitcafe", Leave = "Rouler vers Port-Lanoë",
                Arrival = "Un café qui ne ferme jamais. C'est ici que mon téléphone a vibré. Hier. Ou il y a une heure.",
                Wall = 0x6a3a44, FloorA = 0xb8a890, FloorB = 0x4a3a40, Fog = 0x1a0e1a, Ambient = 0x584050, Moon = 0x40305a, Lamp = 0x9a6a40,
                FindName = "Morceaux de sucre", FindLabel = "Ramasser le sucre tombé"
            };
            c.People.Add(Person("Honoré", 0.2f, -4.4f, 0x2a2a34, 0x1a1210, "barbe", 1.1f));
            c.People.Add(Person("Lulu la Chance", -5, 2.4f, 0x2f7a5a, 0xc86a2a, "robe chignon", 1));
            c.People.Add(Person("M. Dupuis", 5.2f, 1.4f, 0x5a5a6a, 0x3a3a3a, "chapeau", 0.98f));
            c.Spots.Add(new Spot("honore", "personne", 0.2f, -4.4f, 0, "Parler au patron", "Il essuie le même verre depuis le début de la soirée."));
            c.Spots.Add(new Spot("lulu", "personne", -5, 2.4f, 0, "Parler à la joueuse", "Elle bat des cartes sans regarder."));
            c.Spots.Add(new Spot("dupuis", "personne", 5.2f, 1.4f, 0, "Parler à l'homme au chapeau", "Il attend quelqu'un depuis 1998."));
            c.Spots.Add(new Spot("comptoir", "comptoir", -3.6f, -4.6f, 0, "Aider au comptoir", "Deux brocs d'étain."));
            c.Spots.Add(new Spot("jeu", "table", -6.6f, -0.6f, 0, "Jouer à la table verte", "Des pions de couleur."));
            c.Spots.Add(new Spot("balance", "table", 4, -4.6f, 0, "Utiliser la balance", "Une balance d'épicier."));
            c.Spots.Add(new Spot("jukebox", "jukebox", 8.3f, -2.6f, -90, "Regarder le juke-box", "Il ne joue qu'un disque."));
            c.Spots.Add(new Spot("banquette", "banquette", 6.6f, 5, 180, "Regarder ma table habituelle", "La marque ronde d'une tasse."));
            foreach (var f in new[] { new float[] { -8.3f, 0.1f, -5.8f }, new float[] { 2.2f, 0.1f, 1.8f }, new float[] { -7.6f, 0.1f, 6 }, new float[] { 8.2f, 0.1f, 2.6f }, new float[] { -1.4f, 0.1f, 6 } }) c.Finds.Add(f);

            c.Stages.Add(new Stage { Station = "honore", Goal = "Commander quelque chose", Hint = "Le patron barbu, derrière.",
                Before = L("Honoré|Un café ? À cette heure, c'est deux mesures et demie de regrets pour une d'eau chaude.",
                    "Honoré|Je vous en sers un quand vous m'aurez dosé l'eau. Quatre mesures. Je n'ai que des brocs de cinq et de trois.") });
            c.Stages.Add(new Stage { Station = "comptoir", Goal = "Doser quatre mesures d'eau", Hint = "Remplissez le grand, versez dans le petit, videz le petit, et recommencez.",
                Puzzle = g => new Jugs(g, "Les deux brocs"),
                After = L("Honoré|Quatre pile. La dernière fois vous aviez renversé la moitié en lisant votre téléphone.") });
            c.Stages.Add(new Stage { Station = "dupuis", Goal = "Ramasser les sucres de M. Dupuis", Hint = "Cinq morceaux de sucre, au sol, dans toute la salle.", Hunt = "sucres", Count = 5,
                Before = L("M. Dupuis|J'attends une dame depuis vingt-neuf ans. Pour patienter je construis une tour en sucre. Elle vient de tomber.",
                    "M. Dupuis|Cinq morceaux. Rapportez-les-moi, et ne les comptez pas à voix haute, ça les vexe."),
                After = L("M. Dupuis|Merci. Vous voyez, à force d'attendre le bon moment, on finit par n'avoir que le moment.") });
            c.Stages.Add(new Stage { Station = "balance", Goal = "Trouver le faux sucre", Hint = "Pesez trois contre trois. Puis une contre une dans le groupe qui reste.",
                Before = L("M. Dupuis|Parmi neuf boules de sucre, l'une cache un caillou. Deux pesées, pas une de plus."),
                Puzzle = g => new Scales(g, "La balance de l'épicier"),
                After = L("M. Dupuis|Un caillou de plage. Vous en aviez les poches pleines, petit.") });
            c.Stages.Add(new Stage { Station = "jeu", Goal = "Battre Lulu à son jeu", Hint = "Essayez d'abord deux couleurs par ligne pour éliminer vite.",
                Before = L("Lulu la Chance|On joue ? Quatre couleurs cachées. Si tu gagnes, je te rends ta soirée. Si tu perds, on recommence jusqu'à ce que tu gagnes."),
                Puzzle = g => new Secret(g, "Les quatre couleurs", 23),
                Memory = 15,
                After = L("Lulu la Chance|Tu vois, la chance, c'est surtout de rester à table.") });
            c.Stages.Add(new Stage { Station = "jukebox", Goal = "Réveiller le juke-box", Hint = "Allumez tous les voyants. Travaillez rangée par rangée.",
                Before = L("Lulu la Chance|Le disque, mets-le. Il n'y en a qu'un, mais c'est le bon."),
                Puzzle = g => new Lights(g, "Les voyants du juke-box", 4, 131),
                After = L("Moi|Cinq notes. La berceuse, mal jouée, rayée. Ma tasse s'est arrêtée à mi-chemin.") });
            c.Stages.Add(new Stage { Station = "lulu", Goal = "Raconter la soirée à Lulu", Hint = "Ce qui s'est passé hier, dans l'ordre.",
                Before = L("Lulu la Chance|Maintenant raconte. Qu'est-ce qui est arrivé, ici, hier soir ?"),
                Quiz = new[] {
                    new Quiz("« Qu'est-ce qui a vibré sur la table ? »", 1, "La cuillère", "Mon téléphone", "Le juke-box"),
                    new Quiz("« Combien de mots, le message ? »", 0, "Un seul", "Cinq", "Une page entière"),
                    new Quiz("« Et tu as pris quoi avant de partir ? »", 2, "Une valise", "Mes toiles", "Une carte postale vierge") },
                After = L("Lulu la Chance|Sans valise. C'est comme ça qu'on sait qu'un départ est vrai.") });
            c.Stages.Add(new Stage { Station = "banquette", Goal = "Relire le message", Hint = "C'est le mot du message. Vous l'avez entendu dans la voiture.",
                Before = L("Moi|Ma table. Le téléphone posé à plat. Un message de sept lettres."),
                Word = "reviens",
                Memory = 16,
                After = L("Honoré|Il est deux heures. La route du littoral est mauvaise. Vous n'allez pas écouter, alors… faites attention quand même.") });
            return c;
        }

        static Chapter Lighthouse()
        {
            var c = new Chapter
            {
                Key = "phare", Title = "Le pied du phare", Card = "Chapitre VIII\nLe gardien et la mouette", Next = "maison", Backdrop = "phare", Leave = "Entrer dans la maison",
                Arrival = "Le chemin monte jusqu'au phare. La mer des deux côtés. C'est d'ici qu'on guettait les bateaux.",
                Wall = 0x8a86a0, FloorA = 0x4a4a62, FloorB = 0x424258, Fog = 0x0c1230, Ambient = 0x404a78, Moon = 0x586ab0, Lamp = 0x8a7a6a, Indoors = false,
                FindName = "Pages du journal de bord", FindLabel = "Ramasser la page envolée"
            };
            c.People.Add(Person("Le Gardien", -4.4f, -3.8f, 0x7a5a2a, 0xe0dcd4, "barbe casquette", 1.06f));
            var gull = Person("La Mouette", 4.8f, 0.6f, 0xe8e6ee, 0xe8e6ee, "bec", 0.78f);
            gull.Skin = C(0xf0eef4); gull.Trousers = C(0xe89a2a);
            c.People.Add(gull);
            c.Spots.Add(new Spot("gardien", "personne", -4.4f, -3.8f, 0, "Parler au gardien", "Il cherche ses lunettes, qu'il ne porte pas."));
            c.Spots.Add(new Spot("mouette", "personne", 4.8f, 0.6f, 0, "Parler à la mouette", "Elle me regarde d'un œil, puis de l'autre."));
            c.Spots.Add(new Spot("lanterne", "lanterne", -7.4f, 1.6f, 0, "Observer la lanterne", "Une lanterne de quart, encore chaude."));
            c.Spots.Add(new Spot("treuil", "machine", 7.8f, -3.8f, -90, "Actionner le treuil", "Des engrenages grippés par le sel."));
            c.Spots.Add(new Spot("journal", "bureau", -2.8f, -5.8f, 0, "Lire le journal de bord", "Des pages manquent."));
            c.Spots.Add(new Spot("boussole", "table", 3, -5.4f, 0, "Examiner la boussole", "L'aiguille hésite."));
            c.Spots.Add(new Spot("coffre", "coffre", 6.8f, 4.8f, 180, "Ouvrir le coffre de mer", "Un coffre marqué d'une étoile."));
            c.Spots.Add(new Spot("cloche", "vitrine", -6.6f, 5.6f, 180, "Regarder la plaque des disparus", "Des noms, des dates."));
            foreach (var f in new[] { new float[] { -8.4f, 0.1f, -5.8f }, new float[] { 8.3f, 0.1f, 1 }, new float[] { 1.6f, 0.1f, 6.2f }, new float[] { -8.2f, 0.1f, 4 }, new float[] { 8.2f, 0.1f, -6 }, new float[] { -1.2f, 0.1f, -2 } }) c.Finds.Add(f);

            c.Stages.Add(new Stage { Station = "gardien", Goal = "Parler au gardien", Hint = "Le vieux à la casquette.",
                Before = L("Le Gardien|Qui va là ? Ne me le dites pas, je l'oublierai. J'allume ce phare depuis… depuis que je l'allume.",
                    "Le Gardien|Il y a eu une tempête, un décembre. Un bateau. Le vent a arraché les pages de mon journal. Ou est-ce moi ?") });
            c.Stages.Add(new Stage { Station = "mouette", Goal = "Rassembler les pages envolées", Hint = "Six pages sur la terrasse, le long du muret.", Hunt = "pages", Count = 6,
                Before = L("La Mouette|Kraa. Je ne parle pas. Tout le monde sait que les mouettes ne parlent pas.",
                    "La Mouette|Cependant, hypothétiquement, six pages traînent sur la terrasse."),
                After = L("La Mouette|Vous les avez toutes. Je n'ai rien dit. Kraa. Le vieux les lira si la lanterne lui revient.") });
            c.Stages.Add(new Stage { Station = "lanterne", Goal = "Lire le signal de la lanterne", Hint = "Notez les points et les traits lettre par lettre ; une longue pause sépare les lettres.",
                Before = L("Moi|La lanterne clignote toute seule. Papa m'apprenait ça, le soir, avec la lampe de la cuisine."),
                Puzzle = g => new Morse(g, "Le signal", "ANCRE"),
                After = L("Le Gardien|Ancre. C'est ce qu'il envoyait quand il allait bien.") });
            c.Stages.Add(new Stage { Station = "treuil", Goal = "Débloquer le treuil", Hint = "Faites passer le courant dans toutes les pièces.",
                Puzzle = g => new Pipes(g, "Les engrenages du treuil", 204),
                After = L("Moi|Le treuil remonte un panier : une clé, un vieux pull, l'odeur du gazole.") });
            c.Stages.Add(new Stage { Station = "boussole", Goal = "Retrouver le cap de cette nuit-là", Hint = "Quatre couleurs cachées : procédez par élimination.",
                Before = L("Le Gardien|La boussole est verrouillée par des couleurs. C'est votre père qui avait choisi. Moi j'ai oublié, forcément."),
                Puzzle = g => new Secret(g, "La boussole à couleurs", 67),
                Memory = 17,
                After = L("Le Gardien|Nord-nord-ouest. Il rentrait. Il était sur la bonne route. La mer a juste été plus forte.") });
            c.Stages.Add(new Stage { Station = "journal", Goal = "Reconstituer la dernière page", Hint = "Placez la première ligne, puis la colonne de gauche.",
                Puzzle = g => new Sliding(g, "La dernière page", 4),
                After = L("Lettre|Coup de vent fort. Je rentre. Si je tarde, dis au petit de garder la lumière pour les autres.") });
            c.Stages.Add(new Stage { Station = "coffre", Goal = "Ouvrir le coffre marqué d'une étoile", Hint = "Comptez : les pages du journal, les lettres d'ANCRE, les cadres de la galerie, les bouées du port.",
                Before = L("La Mouette|Quatre chiffres, hypothétiquement. Les pages du journal, les lettres du signal, les cadres de la galerie, et les bouées qui vous ont épelé un nom.",
                    "Moi|Les pages, les lettres d'ancre, les cadres, les bouées."),
                Code = "6556",
                After = L("Moi|Un ciré d'enfant, jaune. Et un carnet : mes premiers dessins de bateaux, qu'il gardait à bord.") });
            c.Stages.Add(new Stage { Station = "cloche", Goal = "Lire la plaque des disparus", Hint = "Le prénom qu'un enfant ne lit pas : comment l'appeliez-vous ?",
                Before = L("Moi|Un nom effacé par le sel, et une date de décembre. Je n'ai pas besoin du nom. Je l'appelais autrement."),
                Word = "papa",
                Memory = 18,
                After = L("Le Gardien|Il aurait aimé vous voir revenir. Allez. La lampe, en bas, ne tiendra pas la nuit entière.") });
            return c;
        }
    }

    // ================================================================ ce qui remplit les salles
    static class Dressing
    {
        static Col C(int rgb) { return new Col(rgb); }

        static readonly float[][] desks = { new[] { -3.2f, 1.2f }, new[] { -3.2f, 3.4f }, new[] { 2.1f, 1.2f }, new[] { 2.1f, 3.6f }, new[] { -6.2f, 4.2f }, new[] { 5.6f, -1.2f } };
        static readonly float[][] cafeTables = { new[] { -2.4f, 0.4f }, new[] { 2.6f, -1.4f }, new[] { -2.8f, 4f }, new[] { 3.4f, 4.2f } };

        // x, z, largeur, profondeur
        public static List<float[]> Solids(string key)
        {
            var l = new List<float[]>();
            if (key == "ecole") foreach (var d in desks) l.Add(new[] { d[0], d[1], 1.2f, 0.7f });
            if (key == "cafe") foreach (var t in cafeTables) l.Add(new[] { t[0], t[1], 0.9f, 0.9f });
            if (key == "chambre") { l.Add(new[] { 1.8f, -5.8f, 1.8f, 0.9f }); l.Add(new[] { 2.4f, 1f, 1.1f, 0.9f }); }
            if (key == "galerie") { l.Add(new[] { -2f, 3.4f, 1.8f, 0.6f }); l.Add(new[] { 2f, 3.4f, 1.8f, 0.6f }); l.Add(new[] { -3.2f, -3.4f, 1.8f, 0.7f }); }
            if (key == "phare") { l.Add(new[] { -8.2f, -2.4f, 1f, 1.6f }); l.Add(new[] { 3.2f, 3.4f, 1.6f, 0.8f }); }
            return l;
        }

        static void Table(float x, float z, float w, float d, float h, Col c) { Furnish.Table(x, z, w, d, h, c); }
        static void Chair(float x, float z, float turn, Col c) { Furnish.Chair(x, z, turn, c); }

        static void Painting(float x, float y, float z, float w, float h, bool side, int seed)
        {
            var r = new Random(seed);
            GL.glPushMatrix(); GL.glTranslatef(x, y, z); if (side) GL.glRotatef(x < 0 ? 90 : -90, 0, 1, 0);
            Shapes.Soft(0, 0, 0, w + 0.14f, h + 0.14f, 0.07f, 0.02f, C(0xb8863a));
            Gfx.Box(0, h * 0.18f, 0.045f, w, h * 0.62f, 0.006f, Gfx.Glow(new[] { 0x2a3a6a, 0x6a3a5a, 0x1e4a4a }[r.Next(3)]));
            Gfx.Box(0, -h * 0.32f, 0.045f, w, h * 0.36f, 0.006f, Gfx.Glow(0x16203a));
            float px = (float)(r.NextDouble() - 0.5) * w * 0.6f;
            Gfx.Box(px, -h * 0.02f, 0.052f, w * 0.07f, h * 0.45f, 0.004f, Gfx.Glow(0xd9d4e8));
            Gfx.Box(px, h * 0.22f, 0.054f, w * 0.1f, h * 0.09f, 0.004f, Gfx.Glow(0xffd45e));
            Shapes.Ball(-px, h * 0.3f, 0.05f, h * 0.08f, h * 0.08f, 0.005f, Gfx.Glow(0xf6ecd2), 10);
            GL.glPopMatrix();
        }

        static void Sketch(float x, float y, float z, float turn)
        {
            Gfx.Box(x, y, z, 0.34f, 0.44f, 0.012f, Gfx.Glow(0xe4dcc6));
            Gfx.Box(x, y - 0.03f, z + 0.01f, 0.05f, 0.24f, 0.004f, Gfx.Glow(0x4a4668));
            Gfx.Box(x, y + 0.11f, z + 0.01f, 0.08f, 0.05f, 0.004f, Gfx.Glow(0xe0a830));
            Gfx.Box(x, y - 0.16f, z + 0.01f, 0.26f, 0.018f, 0.004f, Gfx.Glow(0x3a5a8a));
        }

        public static void Draw(string key)
        {
            var wood = C(0x8a5a3c);
            var r = new Random(key.Length * 13 + 5);
            if (key == "ecole")
            {
                foreach (var d in desks)
                {
                    Table(d[0], d[1], 1.2f, 0.65f, 0.72f, wood);
                    Chair(d[0], d[1] + 0.55f, 180, C(0x6a4430));
                    Gfx.Box(d[0] - 0.2f, 0.765f, d[1], 0.34f, 0.01f, 0.25f, Gfx.Glow(0xf0e8d0), r.Next(-25, 25));
                    Gfx.Cyl(d[0] + 0.35f, 0.755f, d[1] - 0.15f, 0.045f, 0.045f, 0.07f, C(0x22242f), 10);
                }
                // globe sur l'armoire, carte au mur, patères et blouses, poêle
                Shapes.Ball(8.4f, 2.62f, -3, 0.22f, C(0x3a7ab0), 18);
                Shapes.Ring(8.4f, 2.62f, -3, 0.25f, 0.012f, C(0xd9a04a), 2, 20);
                Gfx.Box(3.4f, 2.0f, -6.89f, 2.0f, 1.3f, 0.04f, C(0xd8c89a));
                for (int i = 0; i < 9; i++) Shapes.Ball(2.8f + (float)r.NextDouble() * 1.2f, 1.6f + (float)r.NextDouble() * 0.8f, -6.86f, 0.18f, 0.12f, 0.008f, Gfx.Glow(i % 2 == 0 ? 0x6a9a5a : 0x8aaa62), 10);
                for (int i = 0; i < 6; i++)
                {
                    float z = 1.2f + i * 0.75f;
                    Shapes.Ball(-8.9f, 1.65f, z, 0.05f, C(0xd9a04a), 8);
                    if (i % 2 == 0) Gfx.Cyl(-8.78f, 0.85f, z, 0.22f, 0.08f, 0.8f, C(new[] { 0xb8434f, 0x3a6ab8, 0xd9a02a }[i / 2]), 10);
                }
                Gfx.Cyl(7.6f, 0, -6.2f, 0.34f, 0.3f, 0.95f, C(0x2a2c36), 14);
                Gfx.Cyl(7.6f, 0.95f, -6.2f, 0.09f, 0.09f, 2.4f, C(0x3a3c48), 10);
                Gfx.Box(7.6f, 0.45f, -5.86f, 0.22f, 0.18f, 0.02f, Gfx.Glow(0xff8a30));
                for (int i = 0; i < 6; i++) Sketch(-4.6f + i * 0.5f, 2.1f + (i % 2) * 0.12f, -6.9f, 0);
            }
            else if (key == "chambre")
            {
                Crate(1.3f, -5.8f, 0.8f, 0); Crate(2.25f, -5.9f, 0.65f, 0); Crate(1.5f, -5.8f, 0.5f, 0.8f);
                Table(2.4f, 1f, 1.0f, 0.8f, 0.72f, wood);
                Chair(2.4f, 1.85f, 165, C(0x6a4430));
                Gfx.Cyl(2.2f, 0.76f, 0.9f, 0.07f, 0.06f, 0.12f, C(0xb8434f), 12);
                Gfx.Cyl(2.7f, 0.76f, 1.1f, 0.14f, 0.16f, 0.05f, C(0xe8e6da), 16);
                Gfx.Box(2.45f, 0.77f, 0.8f, 0.4f, 0.01f, 0.3f, Gfx.Glow(0xf0e8d0), 18);
                Gfx.Floor(-2.4f, -1.6f, 1.6f, 1.4f, 0.01f, C(0x7a3a4a));
                for (int i = 0; i < 16; i++) // les dessins, de part et d'autre de la porte
                {
                    float x = -8 + i * 0.52f;
                    if (x > -1.2f) x += 2.5f;
                    Sketch(x, 1.75f + (float)r.NextDouble() * 0.8f, -6.9f, 0);
                }
                for (int i = 0; i < 30; i++) // feuilles froissées
                    Shapes.Ball((float)r.NextDouble() * 15 - 7.5f, 0.05f, (float)r.NextDouble() * 11 - 5.5f, 0.07f, 0.05f, 0.065f, C(0xd8d4c8), 8);
                for (int i = 0; i < 9; i++) Gfx.Cyl(-4.6f + i * 0.17f, 0, -6.5f + (i % 3) * 0.14f, 0.07f, 0.07f, 0.16f, C(new[] { 0xee6c5b, 0x3a6ab8, 0xf2c14e }[i % 3]), 10);
            }
            else if (key == "galerie")
            {
                for (int i = 0; i < 4; i++) Painting(new[] { -4.6f, -2.3f, 2.3f, 4.0f }[i], 1.75f, -6.86f, 1.0f, 0.75f, false, i);
                for (int i = 0; i < 5; i++) { Painting(-8.93f, 1.75f, -5.6f + i * 2.8f, 1.1f, 0.8f, true, 10 + i); Painting(8.93f, 1.75f, -5.6f + i * 2.8f, 1.1f, 0.8f, true, 20 + i); }
                foreach (float cx in new[] { -2f, 2f }) // chaises vides
                    for (int i = 0; i < 3; i++) Chair(cx - 0.6f + i * 0.6f, 3.4f, 180, C(0x2a2834));
                Shapes.Soft(-3.2f, 0.45f, -3.4f, 1.8f, 0.9f, 0.65f, 0.04f, C(0xe8e6ee));
                for (int i = 0; i < 9; i++)
                {
                    float x = -3.9f + i * 0.17f, z = -3.4f + (i % 2) * 0.18f;
                    Gfx.Cyl(x, 0.9f, z, 0.035f, 0.005f, 0.09f, C(0xc8d8e0), 8);
                    Gfx.Cyl(x, 0.99f, z, 0.012f, 0.045f, 0.09f, C(0xf0dc9a), 8);
                }
                Gfx.Cyl(-2.45f, 0.9f, -3.4f, 0.07f, 0.07f, 0.28f, C(0x1e4a30), 12);
                Gfx.Cyl(-2.45f, 1.18f, -3.4f, 0.03f, 0.025f, 0.14f, C(0xd9a04a), 10);
                Gfx.Floor(-1, -6.8f, 1, 6.8f, 0.01f, C(0x6a1a30));
            }
            else if (key == "cafe")
            {
                foreach (var t in cafeTables)
                {
                    Furnish.CafeTable(t[0], t[1]);
                    Chair(t[0] - 0.62f, t[1], 90, C(0x4a2a24)); Chair(t[0] + 0.62f, t[1], -90, C(0x4a2a24));
                    Gfx.Cyl(t[0] + 0.12f, 0.77f, t[1], 0.045f, 0.055f, 0.07f, C(0xf0f2f6), 12);
                    Gfx.Cyl(t[0] - 0.14f, 0.77f, t[1] + 0.08f, 0.02f, 0.02f, 0.1f, C(0xe8dfc8), 8);
                    Shapes.Ball(t[0] - 0.14f, 0.9f, t[1] + 0.08f, 0.018f, 0.035f, 0.018f, Gfx.Glow(0xffc050), 8);
                }
                foreach (float y in new[] { 1.45f, 2.0f, 2.5f }) // étagères de bouteilles
                {
                    Gfx.Box(-3.9f, y - 0.02f, -6.78f, 4.4f, 0.05f, 0.26f, wood);
                    for (float x = -5.95f; x < -1.8f; x += 0.21f)
                    {
                        var glass = C(new[] { 0x2f6a4a, 0x8a5a2a, 0x3a5a8a, 0x8a2a3a, 0xc8c8a0 }[r.Next(5)]);
                        float h = 0.2f + (float)r.NextDouble() * 0.12f;
                        Gfx.Cyl(x, y, -6.76f, 0.06f, 0.06f, h, glass, 10);
                        Gfx.Cyl(x, y + h, -6.76f, 0.025f, 0.018f, 0.1f, glass, 8);
                    }
                }
                foreach (float x in new[] { -4.7f, -3.6f, -2.5f }) Furnish.Stool(x, -3.7f);
                for (int i = 0; i < 3; i++) Painting(2.4f + i * 2.1f, 1.9f, -6.86f, 0.9f, 0.6f, false, 40 + i);
            }
            else
            {
                foreach (float z in new[] { -2.9f, -2.4f, -1.9f }) Gfx.Cyl(-8.2f, 0, z, 0.26f, 0.3f, 0.7f, wood, 14);
                Shapes.Hull(3.2f, 0, 3.4f, 1.8f, 0.4f, 0.8f, C(0x3a6a8a), false); // barque retournée
                for (int i = 0; i < 4; i++) Shapes.Ring(-7.9f, 0.05f + i * 0.05f, 2.9f, 0.34f - i * 0.04f, 0.04f, C(0xc8a870), 1, 18);
                foreach (int k in new[] { -1, 1 })
                    for (float z = -6; z <= 6; z += 3) // fanaux sur le muret
                    {
                        Gfx.Cyl(k * 9.1f, 0.9f, z, 0.05f, 0.05f, 0.5f, C(0x2a2c3d), 8);
                        Gfx.Cyl(k * 9.1f, 1.4f, z, 0.11f, 0.11f, 0.2f, Gfx.Glow(0xffd070), 10);
                        Gfx.Cyl(k * 9.1f, 1.6f, z, 0.15f, 0.02f, 0.12f, C(0x2a2c3d), 10);
                    }
            }
        }

        static void Crate(float x, float z, float size, float y) { Furnish.Crate(x, y, z, size, 0); }
    }

    // ================================================================ mobilier des nouveaux chapitres
    static class Furniture
    {
        static Col C(int rgb) { return new Col(rgb); }

        public static float Width(string prop, float turn)
        {
            float w = 1.4f, d = 0.7f;
            if (prop == "tableau") { w = 2.8f; d = 0.3f; }
            else if (prop == "comptoir") { w = 2.8f; d = 0.8f; }
            else if (prop == "lit") { w = 1.3f; d = 2.2f; }
            else if (prop == "chevalets" || prop == "cimaise") { w = 2.3f; d = 0.7f; }
            else if (prop == "banquette") { w = 1.6f; d = 1.5f; }
            else if (prop == "armoire" || prop == "jukebox") { w = 1.2f; d = 0.7f; }
            else if (prop == "chevalet" || prop == "lanterne") { w = 0.8f; d = 0.6f; }
            return ((int)Math.Abs(turn / 90)) % 2 == 0 ? w : d;
        }

        static void Legs(float w, float d, float h, Col c)
        {
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Shapes.Rod(a * w, 0, b * d, a * w, h, b * d, 0.045f, c);
        }

        public static void Draw(Spot s)
        {
            var wood = C(0x8a5a3c);
            var dark = C(0x4a3020);
            GL.glPushMatrix();
            GL.glTranslatef(s.X, 0, s.Z);
            GL.glRotatef(s.Turn, 0, 1, 0); // la face avant regarde +z
            if (Stations.Draw(s)) { Gfx.Material(0); GL.glPopMatrix(); return; }
            switch (s.Prop)
            {
                case "tableau":
                    Gfx.Box(0, 1.55f, 0, 2.8f, 1.5f, 0.08f, wood);
                    Gfx.Box(0, 1.55f, 0.05f, 2.6f, 1.3f, 0.02f, C(0x1e3a30));
                    var chalk = Gfx.Glow(0xd8e8dc);
                    for (int i = 0; i < 5; i++) Gfx.Box(-0.7f + i % 2 * 0.25f, 1.95f - i * 0.2f, 0.065f, 0.8f, 0.025f, 0.005f, chalk);
                    Shapes.Rod(0.6f, 1.2f, 0.07f, 0.72f, 1.85f, 0.07f, 0.012f, chalk); Shapes.Rod(0.9f, 1.2f, 0.07f, 0.8f, 1.85f, 0.07f, 0.012f, chalk);
                    Shapes.Rod(0.7f, 1.9f, 0.07f, 0.83f, 1.9f, 0.07f, 0.03f, Gfx.Glow(0xffe27a));
                    Gfx.Box(0, 0.8f, 0.09f, 2.6f, 0.05f, 0.14f, wood);
                    break;
                case "bureau":
                    Shapes.Soft(0, 0.8f, 0, 1.4f, 0.09f, 0.75f, 0.03f, wood);
                    Legs(0.6f, 0.3f, 0.76f, dark);
                    Gfx.Box(-0.25f, 0.855f, 0.05f, 0.42f, 0.008f, 0.3f, Gfx.Glow(0xf0e8d0), 12);
                    Gfx.Box(0.3f, 0.88f, -0.1f, 0.3f, 0.06f, 0.22f, C(0x6a2632), -18);
                    Shapes.Rod(0.05f, 0.87f, 0.2f, 0.32f, 0.87f, 0.14f, 0.012f, C(0xf2c14e));
                    Gfx.Cyl(0.55f, 0.85f, -0.22f, 0.05f, 0.05f, 0.11f, C(0x22242f), 10);
                    break;
                case "table":
                    Gfx.Cyl(0, 0.76f, 0, 0.62f, 0.62f, 0.08f, wood, 26);
                    Gfx.Cyl(0, 0.84f, 0, 0.52f, 0.52f, 0.012f, C(0x2f6a50), 26);
                    Gfx.Cyl(0, 0, 0, 0.3f, 0.07f, 0.76f, dark, 12);
                    for (int i = 0; i < 7; i++) Gfx.Cyl((float)Math.Cos(i * 0.9f) * 0.28f, 0.85f, (float)Math.Sin(i * 0.9f) * 0.25f, 0.06f, 0.06f, 0.04f, C(new[] { 0xee6c5b, 0xf2b544, 0x4a8aff }[i % 3]), 12);
                    break;
                case "armoire":
                    Shapes.Soft(0, 1.15f, 0, 1.2f, 2.3f, 0.65f, 0.05f, wood);
                    Shapes.Soft(0, 2.34f, 0, 1.3f, 0.1f, 0.75f, 0.03f, dark);
                    foreach (int k in new[] { -1, 1 })
                    {
                        Shapes.Soft(k * 0.29f, 1.15f, 0.33f, 0.52f, 2.0f, 0.04f, 0.015f, wood.Mul(1.15f));
                        Shapes.Ball(k * 0.07f, 1.15f, 0.37f, 0.035f, Gfx.Glow(0xf2c14e), 8);
                    }
                    break;
                case "vitrine":
                    Shapes.Soft(0, 0.45f, 0, 1.4f, 0.9f, 0.55f, 0.04f, dark);
                    Gfx.Box(0, 1.45f, -0.2f, 1.4f, 1.1f, 0.06f, wood);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -0.4f + i * 0.4f;
                        Gfx.Cyl(x, 0.9f, 0, 0.09f, 0.05f, 0.08f, C(0x3a3040), 10);
                        Gfx.Cyl(x, 0.98f, 0, 0.02f, 0.02f, 0.12f, C(0xd9a04a), 8);
                        Gfx.Cyl(x, 1.1f, 0, 0.05f, 0.12f, 0.17f, C(0xd9a04a), 12);
                    }
                    Gfx.Box(0.05f, 1.65f, -0.16f, 0.5f, 0.34f, 0.015f, Gfx.Glow(0x3a6ab8));
                    break;
                case "chevalet":
                    foreach (int k in new[] { -1, 1 }) Shapes.Rod(k * 0.42f, 0, 0.18f, k * 0.12f, 1.95f, 0, 0.035f, wood);
                    Shapes.Rod(0, 0, -0.45f, 0, 1.9f, -0.02f, 0.035f, wood);
                    Gfx.Box(0, 0.85f, 0.12f, 0.9f, 0.06f, 0.14f, wood);
                    Gfx.Box(0, 1.32f, 0.09f, 0.9f, 0.86f, 0.035f, C(0xf0ead8));
                    Gfx.Box(0, 1.12f, 0.115f, 0.82f, 0.36f, 0.006f, Gfx.Glow(0x2a3a6a));
                    Gfx.Box(0.14f, 1.42f, 0.115f, 0.09f, 0.34f, 0.006f, Gfx.Glow(0xd9d4e8));
                    Gfx.Box(0.14f, 1.62f, 0.116f, 0.11f, 0.09f, 0.006f, Gfx.Glow(0xffd45e));
                    break;
                case "coffre":
                    Shapes.Soft(0, 0.28f, 0, 1.2f, 0.56f, 0.7f, 0.07f, wood);
                    Shapes.Soft(0, 0.62f, 0, 1.24f, 0.2f, 0.74f, 0.09f, wood.Mul(1.1f));
                    foreach (float x in new[] { -0.4f, 0.4f }) Gfx.Box(x, 0.38f, 0, 0.1f, 0.72f, 0.77f, C(0x3a3a4a));
                    Gfx.Box(0, 0.5f, 0.375f, 0.17f, 0.17f, 0.03f, C(0xd9a04a));
                    break;
                case "lit":
                    Shapes.Soft(0, 0.22f, 0, 1.25f, 0.3f, 2.2f, 0.07f, dark);
                    Shapes.Soft(0, 0.45f, 0, 1.18f, 0.2f, 2.12f, 0.09f, C(0xe2dcd0));
                    Shapes.Soft(0, 0.55f, 0.35f, 1.22f, 0.11f, 1.4f, 0.05f, C(0x8a3a4a));
                    Shapes.Soft(0, 0.62f, -0.75f, 0.8f, 0.16f, 0.4f, 0.08f, C(0xf0eee8));
                    break;
                case "comptoir":
                    Shapes.Soft(0, 0.55f, 0, 2.8f, 1.1f, 0.7f, 0.05f, dark);
                    Shapes.Soft(0, 1.14f, 0, 2.95f, 0.09f, 0.86f, 0.03f, wood);
                    Shapes.Rod(-1.4f, 0.2f, 0.45f, 1.4f, 0.2f, 0.45f, 0.035f, C(0xd9a04a));
                    foreach (float x in new[] { -0.7f, -0.35f })
                    {
                        Gfx.Cyl(x, 1.19f, 0, 0.11f, 0.08f, 0.3f, C(0x9aa0b4), 14);
                        Shapes.Ring(x + 0.13f, 1.34f, 0, 0.07f, 0.014f, C(0x9aa0b4), 0, 10);
                    }
                    for (int i = 0; i < 4; i++) Gfx.Cyl(0.35f + i * 0.24f, 1.19f, -0.05f, 0.045f, 0.06f, 0.14f, C(0xb0d0e0), 10);
                    break;
                case "jukebox":
                    Shapes.Soft(0, 0.75f, 0, 1.1f, 1.5f, 0.65f, 0.16f, C(0x8a2846));
                    Gfx.Cyl(0, 1.45f, 0, 0.55f, 0.25f, 0.35f, C(0x8a2846), 18);
                    for (int i = 0; i < 9; i++)
                    {
                        double a = i * Math.PI / 8;
                        Shapes.Ball((float)Math.Cos(a) * 0.48f, 1.2f + (float)Math.Sin(a) * 0.48f, 0.34f, 0.045f, Gfx.Glow(i % 2 == 0 ? 0xffd45e : 0x6ff0d0), 8);
                    }
                    Gfx.Box(0, 1.15f, 0.335f, 0.6f, 0.4f, 0.015f, Gfx.Glow(0x2a1a3a));
                    Shapes.Ring(0, 1.15f, 0.35f, 0.14f, 0.015f, C(0x14101c), 0, 18);
                    for (int i = 0; i < 6; i++) Gfx.Box(-0.3f + i * 0.12f, 0.45f, 0.34f, 0.05f, 0.5f, 0.02f, C(0xd9a04a));
                    break;
                case "machine":
                    Shapes.Soft(0, 0.55f, 0, 0.9f, 1.1f, 0.45f, 0.05f, C(0x5a6a7a));
                    Shapes.Soft(0, 1.35f, 0, 0.75f, 0.5f, 0.35f, 0.04f, C(0x6a7a8a));
                    for (int i = 0; i < 4; i++) Shapes.Ball(-0.24f + i * 0.16f, 1.45f, 0.19f, 0.035f, Gfx.Glow(i < 2 ? 0xee6c5b : 0x5af0a0), 8);
                    Shapes.Ring(0.18f, 1.22f, 0.2f, 0.09f, 0.018f, C(0xd9a04a), 0, 16);
                    Shapes.Rod(-0.3f, 0.2f, 0.25f, -0.3f, 1.1f, 0.25f, 0.04f, C(0xc88a4a));
                    Shapes.Rod(-0.3f, 0.6f, 0.25f, 0.3f, 0.6f, 0.25f, 0.04f, C(0xc88a4a));
                    break;
                case "lanterne":
                    Shapes.Soft(0, 0.45f, 0, 0.6f, 0.9f, 0.6f, 0.04f, wood);
                    Gfx.Cyl(0, 0.9f, 0, 0.22f, 0.22f, 0.08f, C(0x2a2c3d), 14);
                    Gfx.Cyl(0, 0.98f, 0, 0.17f, 0.17f, 0.36f, Gfx.Glow(0xffd070), 12);
                    Gfx.Cyl(0, 1.34f, 0, 0.23f, 0.05f, 0.18f, C(0x2a2c3d), 14);
                    Shapes.Ring(0, 1.56f, 0, 0.08f, 0.014f, C(0x2a2c3d), 0, 10);
                    break;
                case "tapis":
                    for (int i = 0; i < 9; i++)
                    {
                        float x = (i % 3 - 1) * 0.62f, z = (i / 3 - 1) * 0.62f;
                        Gfx.Box(x, 0.012f, z, 0.56f, 0.015f, 0.56f, C((i & 1) == 0 ? 0xd8d0c0 : 0xb8434f));
                    }
                    break;
            }
            GL.glPopMatrix();
        }

        // les objets à retrouver ; un halo doré signale qu'on les cherche
        public static void Find(string chapter, float[] p, float t, bool wanted)
        {
            GL.glPushMatrix();
            GL.glTranslatef(p[0], p[1] + (wanted ? 0.08f + (float)Math.Sin(t * 2) * 0.04f : 0), p[2]);
            GL.glRotatef(t * (wanted ? 45 : 0), 0, 1, 0);
            if (chapter == "ecole")
            {
                var colour = new[] { 0xee6c5b, 0x4a8aff, 0x3ac87a, 0xf2c14e, 0x9a5ae0 }[(int)Math.Abs(p[0] * 3) % 5];
                Shapes.Rod(-0.16f, 0, 0, 0.12f, 0, 0, 0.03f, Gfx.Glow(colour));
                Shapes.Rod(0.12f, 0, 0, 0.2f, 0, 0, 0.03f, 0.004f, C(0xd9b890), 8);
            }
            else if (chapter == "cafe") Shapes.Soft(0, 0, 0, 0.15f, 0.11f, 0.11f, 0.02f, Gfx.Glow(0xf6f4f0));
            else
            {
                Gfx.Box(0, 0, 0, 0.32f, 0.012f, 0.23f, Gfx.Glow(0xf0e8d0), 0);
                Gfx.Box(0.08f, 0.01f, -0.05f, 0.08f, 0.006f, 0.08f, Gfx.Glow(0xee6c5b));
                for (int i = 0; i < 3; i++) Gfx.Box(-0.06f, 0.01f, -0.05f + i * 0.05f, 0.14f, 0.004f, 0.012f, Gfx.Glow(0x55587a));
            }
            GL.glPopMatrix();
            if (wanted) Shapes.Ring(p[0], 0.03f, p[2], 0.24f + (float)Math.Sin(t * 3) * 0.03f, 0.008f, Gfx.Glow(0xffd45e), 1, 18);
        }
    }
}
