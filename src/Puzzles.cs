// Les casse-têtes jouables. Chacun sait aussi se résoudre seul, pour l'essai automatique.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Nameless
{
    abstract class Puzzle : Screen
    {
        public Action Solved;
        protected string Name, Rules, Note = "";
        float won = -1;
        protected Puzzle(Game g, string name, string rules) : base(g) { Name = name; Rules = rules; }

        protected bool Won { get { return won >= 0; } }
        protected void Win() { if (won < 0) { won = 0; Audio.Play("souvenir", 0.6f); Note = "Voilà !"; } }

        public override void Update(float dt)
        {
            base.Update(dt);
            if (won < 0) return;
            won += dt;
            if (won > 1.1f) { g.Pop(this); if (Solved != null) Solved(); }
        }

        public override void Draw()
        {
            Ui.Fade(0.95f);
            Gfx.Grad(180, 20, 1240, 860, new Col(0x23204a, 0.96f), new Col(0x2a1f46, 0.96f), new Col(0x100e28, 0.96f), new Col(0x141233, 0.96f));
            Gfx.Rect(180, 20, 1240, 6, Ui.Amber);
            Title(Name, 36, Ui.Amber, 38);
            Gfx.Print(Rules, 800, 104, 22, Ui.Cream.Alpha(0.85f), 0.5f);
            Board();
            Gfx.Print(Note, 800, 776, 24, won >= 0 ? Ui.Amber : Ui.Coral, 0.5f, 0, "Segoe Print");
            Ui.Button("Recommencer", 420, 838, 260, 52, () => { if (!Won) { Note = ""; Reset(); } }, Ui.Teal, 0, 1, 24);
            Ui.Button("Revenir plus tard", 1180, 838, 300, 52, () => g.Pop(this), Ui.Coral, 0, 1, 24);
        }

        protected abstract void Board();
        protected abstract void Reset();
        public abstract void Solve();

        // une case cliquable
        protected bool Cell(string id, float x, float y, float w, float h, Col c, Action click)
        {
            bool over = Ui.Over(x, y, w, h) && !Won;
            Gfx.Rect(x + 4, y + 5, w, h, new Col(0, 0, 0, 0.3f));
            Gfx.Rect(x, y, w, h, over ? Col.Lerp(c, Ui.Cream, 0.25f) : c);
            Ui.Area(id, x, y, w, h, () => { if (!Won) click(); });
            return over;
        }

        protected static void Shuffle<T>(IList<T> list, Random r)
        {
            for (int i = list.Count - 1; i > 0; i--) { int j = r.Next(i + 1); T t = list[i]; list[i] = list[j]; list[j] = t; }
        }
    }

    // ---------------------------------------------------------------- taquin
    class Sliding : Puzzle
    {
        readonly int[] cells = new int[9];
        readonly Stack<int> undo = new Stack<int>();
        readonly Tex picture;

        public Sliding(Game g, string name, int drawing) : base(g, name, "Faites glisser les morceaux (un clic sur un voisin du trou) pour reconstituer le dessin.")
        {
            using (var b = Art.Memory(drawing)) picture = new Tex(b);
            Reset();
        }

        protected override void Reset()
        {
            for (int i = 0; i < 9; i++) cells[i] = i;
            undo.Clear();
            var r = new Random(31);
            int hole = 8, last = -1;
            for (int n = 0; n < 60; n++)
            {
                var near = Neighbours(hole);
                near.Remove(last);
                int pick = near[r.Next(near.Count)];
                undo.Push(hole);
                Swap(pick, hole);
                last = hole; hole = pick;
            }
        }

        static List<int> Neighbours(int i)
        {
            var l = new List<int>();
            if (i % 3 > 0) l.Add(i - 1);
            if (i % 3 < 2) l.Add(i + 1);
            if (i > 2) l.Add(i - 3);
            if (i < 6) l.Add(i + 3);
            return l;
        }
        void Swap(int a, int b) { int t = cells[a]; cells[a] = cells[b]; cells[b] = t; }

        void Move(int i)
        {
            foreach (int n in Neighbours(i))
                if (cells[n] == 8)
                {
                    Swap(i, n); undo.Push(n); Audio.Play("clic");
                    Check();
                    return;
                }
        }
        void Check() { for (int i = 0; i < 9; i++) if (cells[i] != i) return; Win(); }

        protected override void Board()
        {
            const float w = 210, h = 140, x0 = 300, y0 = 230;
            for (int i = 0; i < 9; i++)
            {
                int k = i;
                float x = x0 + (i % 3) * (w + 6), y = y0 + (i / 3) * (h + 6);
                if (cells[i] == 8 && !Won) { Gfx.Rect(x, y, w, h, new Col(0, 0, 0, 0.4f)); continue; }
                Cell("t" + i, x, y, w, h, Ui.Cream, () => Move(k));
                Part(picture, x + 4, y + 4, w - 8, h - 8, cells[i] % 3, cells[i] / 3);
            }
            Gfx.Print("Modèle", 1180, 230, 24, Ui.Cream, 0.5f, 0, "Segoe Print");
            Gfx.Image(picture, 1030, 270, 300, 200);
        }

        static void Part(Tex t, float x, float y, float w, float h, int cx, int cy)
        {
            GL.glEnable(GL.TEXTURE_2D);
            GL.glBindTexture(GL.TEXTURE_2D, t.Id);
            GL.glColor4f(1, 1, 1, 1);
            float u = cx / 3f, v = cy / 3f, d = 1 / 3f;
            GL.glBegin(GL.QUADS);
            GL.glTexCoord2f(u, v); GL.glVertex2f(x, y);
            GL.glTexCoord2f(u + d, v); GL.glVertex2f(x + w, y);
            GL.glTexCoord2f(u + d, v + d); GL.glVertex2f(x + w, y + h);
            GL.glTexCoord2f(u, v + d); GL.glVertex2f(x, y + h);
            GL.glEnd();
            GL.glDisable(GL.TEXTURE_2D);
        }

        public override void Solve()
        {
            var moves = undo.ToArray(); // les cases à rejouer, de la plus récente à la plus ancienne
            foreach (int m in moves) if (!Won) Move(m);
        }
    }

    // ---------------------------------------------------------------- toutes les lampes
    class Lights : Puzzle
    {
        readonly int size;
        bool[] on, needed;
        readonly int seed;

        public Lights(Game g, string name, int size, int seed) : base(g, name, "Chaque interrupteur inverse sa lampe et ses voisines. Allumez tout.")
        {
            this.size = size; this.seed = seed;
            Reset();
        }

        protected override void Reset()
        {
            on = new bool[size * size]; needed = new bool[size * size];
            for (int i = 0; i < on.Length; i++) on[i] = true;
            var r = new Random(seed);
            var order = new List<int>();
            for (int i = 0; i < on.Length; i++) order.Add(i);
            Shuffle(order, r);
            for (int i = 0; i < size + 2; i++) Press(order[i], false);
        }

        void Press(int i, bool player)
        {
            int x = i % size, y = i / size;
            Flip(x, y); Flip(x - 1, y); Flip(x + 1, y); Flip(x, y - 1); Flip(x, y + 1);
            needed[i] = !needed[i];
            if (!player) return;
            Audio.Play("clic");
            foreach (var b in on) if (!b) return;
            Win();
        }
        void Flip(int x, int y) { if (x >= 0 && y >= 0 && x < size && y < size) on[y * size + x] = !on[y * size + x]; }

        protected override void Board()
        {
            float w = 540f / size, x0 = 800 - size * w / 2, y0 = 190;
            for (int i = 0; i < on.Length; i++)
            {
                int k = i;
                float x = x0 + (i % size) * w, y = y0 + (i / size) * w;
                Cell("l" + i, x + 5, y + 5, w - 10, w - 10, on[i] ? new Col(0xffd45e) : new Col(0x33305a), () => Press(k, true));
                if (on[i]) Gfx.Circle(x + w / 2, y + w / 2, w * 0.2f, new Col(1, 1, 0.9f, 0.8f));
            }
        }

        public override void Solve()
        {
            var todo = (bool[])needed.Clone();
            for (int i = 0; i < todo.Length; i++) if (todo[i] && !Won) Press(i, true);
        }
    }

    // ---------------------------------------------------------------- paires
    class Pairs : Puzzle
    {
        static readonly string[] symbols = { "★", "☀", "♥", "⚓", "✎", "♪", "☾", "✿", "☂", "⌂" };
        int[] cards; bool[] found;
        int first = -1, second = -1;
        float wait;
        readonly int count, seed;

        public Pairs(Game g, string name, int pairs, int seed) : base(g, name, "Retournez les cartes deux par deux et retrouvez toutes les paires.")
        {
            count = pairs; this.seed = seed;
            Reset();
        }

        protected override void Reset()
        {
            var l = new List<int>();
            for (int i = 0; i < count; i++) { l.Add(i); l.Add(i); }
            Shuffle(l, new Random(seed + (int)(Age * 10)));
            cards = l.ToArray(); found = new bool[cards.Length]; first = second = -1;
        }

        public override void Update(float dt)
        {
            base.Update(dt);
            if (second >= 0 && (wait -= dt) <= 0) first = second = -1;
        }

        void Turn(int i)
        {
            if (second >= 0) first = second = -1;
            if (found[i] || i == first) return;
            Audio.Play("clic");
            if (first < 0) { first = i; return; }
            if (cards[first] == cards[i])
            {
                found[first] = found[i] = true; first = -1;
                if (Array.TrueForAll(found, f => f)) Win();
            }
            else { second = i; wait = 1.1f; }
        }

        protected override void Board()
        {
            int cols = 5;
            const float w = 160, h = 130;
            int rows = (cards.Length + cols - 1) / cols;
            float x0 = 800 - cols * (w + 14) / 2, y0 = 440 - rows * (h + 14) / 2;
            for (int i = 0; i < cards.Length; i++)
            {
                int k = i;
                float x = x0 + (i % cols) * (w + 14), y = y0 + (i / cols) * (h + 14);
                bool up = found[i] || i == first || i == second;
                Cell("p" + i, x, y, w, h, up ? Ui.Cream : Ui.Plum, () => Turn(k));
                if (up) Gfx.Print(symbols[cards[i]], x + w / 2, y + 18, 72, found[i] ? Ui.Teal : Ui.Night, 0.5f, 0, "Segoe UI Symbol");
                else Gfx.Print("✦", x + w / 2, y + 36, 40, Ui.Amber.Alpha(0.5f), 0.5f, 0, "Segoe UI Symbol");
            }
        }

        public override void Solve()
        {
            for (int s = 0; s < count && !Won; s++)
                for (int i = 0; i < cards.Length; i++)
                    if (cards[i] == s) Turn(i);
        }
    }

    // ---------------------------------------------------------------- tuyaux / circuit
    class Pipes : Puzzle
    {
        const int N = 5;
        readonly int[] tile = new int[N * N], turns = new int[N * N]; // bits : 1 haut, 2 droite, 4 bas, 8 gauche
        readonly int seed;

        public Pipes(Game g, string name, int seed) : base(g, name, "Cliquez pour tourner les pièces : le courant, parti de la gauche, doit atteindre toutes les cases.")
        {
            this.seed = seed;
            Reset();
        }

        protected override void Reset()
        {
            var r = new Random(seed);
            Array.Clear(tile, 0, tile.Length);
            var seen = new bool[N * N];
            var stack = new List<int> { 10 };
            seen[10] = true;
            while (stack.Count > 0) // un arbre qui couvre toute la grille
            {
                int pick = r.Next(3) == 0 ? r.Next(stack.Count) : stack.Count - 1;
                int c = stack[pick];
                var free = new List<int>();
                for (int d = 0; d < 4; d++) { int n = Next(c, d); if (n >= 0 && !seen[n]) free.Add(d); }
                if (free.Count == 0) { stack.RemoveAt(pick); continue; }
                int dir = free[r.Next(free.Count)], to = Next(c, dir);
                tile[c] |= 1 << dir; tile[to] |= 1 << ((dir + 2) % 4);
                seen[to] = true; stack.Add(to);
            }
            for (int i = 0; i < N * N; i++)
            {
                int k = 1 + r.Next(3);
                for (int t = 0; t < k; t++) tile[i] = Rotate(tile[i]);
                turns[i] = (4 - k) % 4;
            }
        }

        static int Next(int c, int d)
        {
            int x = c % N, y = c / N;
            if (d == 0) return y > 0 ? c - N : -1;
            if (d == 1) return x < N - 1 ? c + 1 : -1;
            if (d == 2) return y < N - 1 ? c + N : -1;
            return x > 0 ? c - 1 : -1;
        }
        static int Rotate(int m) { return ((m << 1) | (m >> 3)) & 15; }

        bool[] Powered()
        {
            var lit = new bool[N * N];
            var q = new Queue<int>();
            lit[10] = true; q.Enqueue(10);
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int n = Next(c, d);
                    if (n < 0 || lit[n] || (tile[c] & (1 << d)) == 0 || (tile[n] & (1 << ((d + 2) % 4))) == 0) continue;
                    lit[n] = true; q.Enqueue(n);
                }
            }
            return lit;
        }

        void Turn(int i)
        {
            tile[i] = Rotate(tile[i]);
            turns[i] = (turns[i] + 3) % 4;
            Audio.Play("clic");
            if (Array.TrueForAll(Powered(), b => b)) Win();
        }

        protected override void Board()
        {
            const float w = 118, x0 = 800 - N * w / 2, y0 = 160;
            var lit = Powered();
            Gfx.Print("⚡", x0 - 46, y0 + 2 * w + 30, 48, Ui.Amber, 0.5f, 0, "Segoe UI Symbol");
            for (int i = 0; i < N * N; i++)
            {
                int k = i;
                float x = x0 + (i % N) * w, y = y0 + (i / N) * w, cx = x + w / 2, cy = y + w / 2;
                Cell("u" + i, x + 2, y + 2, w - 4, w - 4, new Col(0x2c2954), () => Turn(k));
                var c = lit[i] ? new Col(0xffd45e) : new Col(0x6a7090);
                if ((tile[i] & 1) != 0) Gfx.Line(cx, cy, cx, y, 18, c);
                if ((tile[i] & 2) != 0) Gfx.Line(cx, cy, x + w, cy, 18, c);
                if ((tile[i] & 4) != 0) Gfx.Line(cx, cy, cx, y + w, 18, c);
                if ((tile[i] & 8) != 0) Gfx.Line(cx, cy, x, cy, 18, c);
                Gfx.Circle(cx, cy, 14, c);
            }
        }

        public override void Solve()
        {
            var todo = (int[])turns.Clone();
            for (int i = 0; i < N * N; i++) for (int t = 0; t < todo[i] && !Won; t++) Turn(i);
        }
    }

    // ---------------------------------------------------------------- combinaison secrète
    class Secret : Puzzle
    {
        static readonly int[] colors = { 0xee6c5b, 0xf2b544, 0x2fa39a, 0x4a8aff, 0x9a5ae0, 0xe8e2d0 };
        readonly int[] secret = new int[4], guess = new int[4];
        readonly List<int[]> history = new List<int[]>();
        readonly Random r;

        public Secret(Game g, string name, int seed) : base(g, name, "Devinez les quatre couleurs. Pion doré : bonne couleur bien placée. Pion clair : bonne couleur mal placée.")
        {
            r = new Random(seed);
            Reset();
        }

        protected override void Reset()
        {
            for (int i = 0; i < 4; i++) { secret[i] = r.Next(6); guess[i] = i; }
            history.Clear();
        }

        void Try()
        {
            int good = 0, near = 0;
            var a = new int[6]; var b = new int[6];
            for (int i = 0; i < 4; i++)
                if (guess[i] == secret[i]) good++;
                else { a[guess[i]]++; b[secret[i]]++; }
            for (int i = 0; i < 6; i++) near += Math.Min(a[i], b[i]);
            history.Add(new[] { guess[0], guess[1], guess[2], guess[3], good, near });
            Audio.Play("clic");
            if (good == 4) Win();
            else if (history.Count >= 10) { Reset(); Note = "Dix essais : la combinaison change. Recommencez."; }
        }

        protected override void Board()
        {
            for (int row = 0; row < history.Count; row++)
            {
                var h = history[row];
                float y = 165 + row * 58;
                Gfx.Print((row + 1) + ".", 420, y - 16, 24, Ui.Cream);
                for (int i = 0; i < 4; i++) Gfx.Circle(500 + i * 66, y, 24, new Col(colors[h[i]]));
                for (int i = 0; i < h[4] + h[5]; i++) Gfx.Circle(790 + i * 34, y, 11, i < h[4] ? Ui.Amber : Ui.Cream.Alpha(0.55f));
            }
            Gfx.Print("Votre essai (cliquez pour changer)", 1150, 260, 22, Ui.Cream, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                Cell("m" + i, 990 + i * 84, 320, 70, 70, new Col(colors[guess[i]]), () => { guess[k] = (guess[k] + 1) % 6; Audio.Play("blip"); });
            }
            Ui.Button("Proposer", 1150, 470, 250, 60, () => { if (!Won) Try(); }, Ui.Amber, 0, 1, 28);
        }

        public override void Solve() { Array.Copy(secret, guess, 4); Try(); }
    }

    // ---------------------------------------------------------------- les deux brocs
    class Jugs : Puzzle
    {
        int big, small;
        public Jugs(Game g, string name) : base(g, name, "Un broc de 5 mesures, un de 3, et le robinet. Servez exactement 4 mesures dans le grand.") { }
        protected override void Reset() { big = small = 0; }

        void Act(int what)
        {
            if (what == 0) big = 5;
            else if (what == 1) small = 3;
            else if (what == 2) big = 0;
            else if (what == 3) small = 0;
            else if (what == 4) { int m = Math.Min(big, 3 - small); big -= m; small += m; }
            else { int m = Math.Min(small, 5 - big); small -= m; big += m; }
            Audio.Play("clic");
            if (big == 4) Win();
        }

        void Jug(float x, int cap, int level)
        {
            float unit = 80, h = cap * unit, y = 640 - h;
            Gfx.Rect(x - 8, y - 8, 196, h + 16, Ui.Cream);
            Gfx.Rect(x, y, 180, h, Ui.Night);
            Gfx.Rect(x, 640 - level * unit, 180, level * unit, new Col(0x8a5a2a));
            for (int i = 1; i < cap; i++) Gfx.Rect(x, 640 - i * unit, 26, 3, Ui.Cream.Alpha(0.6f));
            Gfx.Print(level + " / " + cap, x + 90, 655, 34, Ui.Amber, 0.5f);
        }

        protected override void Board()
        {
            Jug(480, 5, big);
            Jug(940, 3, small);
            string[] labels = { "Remplir le grand", "Remplir le petit", "Vider le grand", "Vider le petit", "Grand → petit", "Petit → grand" };
            for (int i = 0; i < 6; i++)
            {
                int k = i;
                Ui.Button(labels[i], 390 + (i % 3) * 410, 190 + (i / 3) * 0 + (i % 2) * 0 + (i < 3 ? 0 : 540), 330, 52, () => { if (!Won) Act(k); }, i % 2 == 0 ? Ui.Teal : Ui.Coral, 0, 1, 24);
            }
        }

        public override void Solve() { foreach (int m in new[] { 0, 4, 3, 4, 0, 4 }) if (!Won) Act(m); }
    }

    // ---------------------------------------------------------------- tour des cadres
    class Hanoi : Puzzle
    {
        readonly List<int>[] pegs = { new List<int>(), new List<int>(), new List<int>() };
        readonly int discs;
        int picked = -1;

        public Hanoi(Game g, string name, int discs) : base(g, name, "Portez toute la pile sur le dernier chevalet. Jamais un grand cadre sur un plus petit.")
        {
            this.discs = discs;
            Reset();
        }

        protected override void Reset()
        {
            foreach (var p in pegs) p.Clear();
            for (int i = discs; i > 0; i--) pegs[0].Add(i);
            picked = -1;
        }

        void Click(int peg)
        {
            if (picked < 0) { if (pegs[peg].Count > 0) { picked = peg; Audio.Play("clic"); } return; }
            if (peg != picked)
            {
                int d = pegs[picked][pegs[picked].Count - 1];
                if (pegs[peg].Count > 0 && pegs[peg][pegs[peg].Count - 1] < d) { Audio.Play("non"); picked = -1; return; }
                pegs[picked].RemoveAt(pegs[picked].Count - 1);
                pegs[peg].Add(d);
                Audio.Play("clic");
                if (pegs[2].Count == discs) Win();
            }
            picked = -1;
        }

        protected override void Board()
        {
            for (int p = 0; p < 3; p++)
            {
                int k = p;
                float cx = 440 + p * 360;
                Cell("h" + p, cx - 170, 180, 340, 540, picked == p ? Ui.Plum : new Col(0x26234c), () => Click(k));
                Gfx.Rect(cx - 8, 300, 16, 390, new Col(0x8a5a3c));
                Gfx.Rect(cx - 150, 690, 300, 18, new Col(0x8a5a3c));
                for (int i = 0; i < pegs[p].Count; i++)
                {
                    int d = pegs[p][i];
                    float w = 70 + d * 48, y = 634 - i * 60;
                    bool top = picked == p && i == pegs[p].Count - 1;
                    Gfx.Rect(cx - w / 2, y - (top ? 40 : 0), w, 54, top ? Ui.Cream : new Col(new[] { 0xf2b544, 0xee6c5b, 0x2fa39a, 0x4a8aff, 0x9a5ae0 }[d - 1]));
                    Gfx.Rect(cx - w / 2 + 8, y + 8 - (top ? 40 : 0), w - 16, 38, new Col(0, 0, 0, 0.18f));
                }
            }
        }

        void Plan(int n, int from, int to, int via)
        {
            if (n == 0 || Won) return;
            Plan(n - 1, from, via, to);
            if (!Won) { Click(from); Click(to); }
            Plan(n - 1, via, to, from);
        }
        public override void Solve() { Reset(); Plan(discs, 0, 2, 1); }
    }

    // ---------------------------------------------------------------- carré magique
    class MagicSquare : Puzzle
    {
        int[] cells;
        int picked = -1;
        public MagicSquare(Game g, string name) : base(g, name, "Échangez les nombres pour que chaque ligne, colonne et diagonale fasse 15.") { Reset(); }
        protected override void Reset() { cells = new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }; picked = -1; }

        static readonly int[][] lines = { new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, new[] { 0, 3, 6 }, new[] { 1, 4, 7 }, new[] { 2, 5, 8 }, new[] { 0, 4, 8 }, new[] { 2, 4, 6 } };
        int Sum(int l) { return cells[lines[l][0]] + cells[lines[l][1]] + cells[lines[l][2]]; }

        void Click(int i)
        {
            Audio.Play("clic");
            if (picked < 0) { picked = i; return; }
            int t = cells[i]; cells[i] = cells[picked]; cells[picked] = t; picked = -1;
            for (int l = 0; l < 8; l++) if (Sum(l) != 15) return;
            Win();
        }

        protected override void Board()
        {
            const float w = 130, x0 = 800 - 1.5f * w, y0 = 200;
            for (int i = 0; i < 9; i++)
            {
                int k = i;
                float x = x0 + (i % 3) * w, y = y0 + (i / 3) * w;
                Cell("c" + i, x + 5, y + 5, w - 10, w - 10, picked == i ? Ui.Coral : Ui.Cream, () => Click(k));
                Gfx.Print(cells[i].ToString(), x + w / 2, y + 30, 52, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold);
            }
            for (int l = 0; l < 3; l++)
            {
                Gfx.Print(Sum(l).ToString(), x0 + 3 * w + 40, y0 + l * w + 45, 30, Sum(l) == 15 ? Ui.Teal : Ui.Cream, 0.5f);
                Gfx.Print(Sum(3 + l).ToString(), x0 + l * w + w / 2, y0 + 3 * w + 16, 30, Sum(3 + l) == 15 ? Ui.Teal : Ui.Cream, 0.5f);
            }
            Gfx.Print("diagonales : " + Sum(6) + " et " + Sum(7), 800, 660, 26, Ui.Cream, 0.5f);
        }

        public override void Solve()
        {
            int[] goal = { 2, 7, 6, 9, 5, 1, 4, 3, 8 };
            for (int i = 0; i < 9 && !Won; i++)
            {
                if (cells[i] == goal[i]) continue;
                int j = Array.IndexOf(cells, goal[i]);
                Click(i); Click(j);
            }
        }
    }

    // ---------------------------------------------------------------- la balance
    class Scales : Puzzle
    {
        const int N = 9;
        readonly int[] side = new int[N]; // 0 table, 1 gauche, 2 droite
        List<int> suspects;
        int used;
        bool naming;
        readonly List<string> results = new List<string>();

        public Scales(Game g, string name) : base(g, name, "Neuf boules, une seule est plus lourde. Deux pesées, puis désignez-la.") { Reset(); }

        protected override void Reset()
        {
            Array.Clear(side, 0, N);
            suspects = new List<int>();
            for (int i = 0; i < N; i++) suspects.Add(i);
            used = 0; naming = false; results.Clear();
        }

        // la balance ne triche pas, mais elle ne fait pas de cadeau : elle laisse le plus de doutes possible
        void Weigh()
        {
            int left = 0, right = 0;
            foreach (int s in side) { if (s == 1) left++; if (s == 2) right++; }
            if (used >= 2 || left == 0 || left != right) { Note = "Il faut autant de boules de chaque côté (deux pesées au plus)."; return; }
            var keep = new List<int>[3] { suspects.FindAll(i => side[i] == 0), suspects.FindAll(i => side[i] == 1), suspects.FindAll(i => side[i] == 2) };
            int best = keep[0].Count >= keep[1].Count ? 0 : 1;
            if (keep[2].Count > keep[best].Count) best = 2;
            suspects = keep[best];
            used++;
            results.Add("Pesée " + used + " : " + (best == 0 ? "équilibre" : (best == 1 ? "la gauche descend" : "la droite descend")));
            Note = "";
            Audio.Play("porte");
        }

        void Click(int i)
        {
            if (naming)
            {
                if (suspects.Count == 1 && suspects[0] == i) Win();
                else { Audio.Play("non"); Reset(); Note = "Ce n'était pas elle. On recommence."; }
                return;
            }
            side[i] = (side[i] + 1) % 3;
            Audio.Play("blip");
        }

        protected override void Board()
        {
            Gfx.Print(naming ? "Cliquez sur la boule la plus lourde." : "Cliquez une boule : table → plateau gauche → plateau droit.", 800, 160, 24, Ui.Cream, 0.5f);
            Gfx.Rect(330, 430, 320, 14, Ui.Amber); Gfx.Rect(950, 430, 320, 14, Ui.Amber);
            Gfx.Line(490, 444, 800, 500, 10, Ui.Amber); Gfx.Line(1110, 444, 800, 500, 10, Ui.Amber);
            Gfx.Rect(790, 500, 20, 90, Ui.Amber);
            var count = new int[3];
            for (int i = 0; i < N; i++)
            {
                int k = i, s = side[i], n = count[s]++;
                float x = s == 0 ? 440 + i * 80 : (s == 1 ? 345 : 965) + (n % 4) * 74;
                float y = s == 0 ? 620 : 362 - (n / 4) * 74;
                Cell("b" + i, x, y, 66, 66, new Col(0x3a3766), () => Click(k));
                Gfx.Circle(x + 33, y + 33, 28, new Col(0xaab0c0));
                Gfx.Print((i + 1).ToString(), x + 33, y + 14, 26, Ui.Night, 0.5f);
            }
            for (int i = 0; i < results.Count; i++) Gfx.Print(results[i], 800, 205 + i * 34, 24, Ui.Amber, 0.5f);
            if (!naming)
            {
                Ui.Button("Peser", 650, 730, 220, 54, () => { if (!Won) Weigh(); }, Ui.Amber, 0, 1, 26);
                Ui.Button("Désigner", 950, 730, 220, 54, () => { if (!Won) { naming = true; Array.Clear(side, 0, N); } }, Ui.Coral, 0, 1, 26);
            }
        }

        public override void Solve()
        {
            Reset();
            for (int w = 0; w < 2; w++)
            {
                Array.Clear(side, 0, N);
                int third = suspects.Count / 3;
                for (int i = 0; i < third; i++) { side[suspects[i]] = 1; side[suspects[third + i]] = 2; }
                Weigh();
            }
            naming = true;
            Click(suspects[0]);
        }
    }

    // ---------------------------------------------------------------- grille de logique
    class Deduction : Puzzle
    {
        readonly string[] people, things, places, clues;
        readonly int[] thingAnswer, placeAnswer;
        readonly int[] thing = new int[4], place = new int[4];

        public Deduction(Game g, string name, string[] people, string[] things, string[] places, string[] clues, int[] thingAnswer, int[] placeAnswer)
            : base(g, name, "À chacun sa chose et sa place, sans doublon. Cliquez les cases, puis vérifiez.")
        {
            this.people = people; this.things = things; this.places = places; this.clues = clues;
            this.thingAnswer = thingAnswer; this.placeAnswer = placeAnswer;
            Reset();
        }

        protected override void Reset() { for (int i = 0; i < 4; i++) thing[i] = place[i] = -1; }

        void Verify()
        {
            int good = 0;
            for (int i = 0; i < 4; i++) { if (thing[i] == thingAnswer[i]) good++; if (place[i] == placeAnswer[i]) good++; }
            if (good == 8) Win();
            else { Audio.Play("non"); Note = good + " réponse(s) juste(s) sur 8."; }
        }

        protected override void Board()
        {
            for (int i = 0; i < clues.Length; i++) Gfx.Print("•  " + clues[i], 230, 150 + i * 40, 23, Ui.Cream);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                float y = 440 + i * 66;
                Gfx.Print(people[i], 250, y + 12, 28, Ui.Amber, 0, 0, "Segoe Print");
                Cell("o" + i, 520, y, 380, 56, Ui.Cream, () => { thing[k] = (thing[k] + 1) % 4; Audio.Play("blip"); });
                Gfx.Print(thing[i] < 0 ? "?" : things[thing[i]], 710, y + 12, 24, Ui.Night, 0.5f);
                Cell("e" + i, 930, y, 420, 56, Ui.Cream, () => { place[k] = (place[k] + 1) % 4; Audio.Play("blip"); });
                Gfx.Print(place[i] < 0 ? "?" : places[place[i]], 1140, y + 12, 24, Ui.Night, 0.5f);
            }
            Ui.Button("Vérifier", 800, 738, 240, 52, () => { if (!Won) Verify(); }, Ui.Amber, 0, 1, 26);
        }

        public override void Solve() { Array.Copy(thingAnswer, thing, 4); Array.Copy(placeAnswer, place, 4); Verify(); }
    }

    // ---------------------------------------------------------------- mélange de couleurs
    class Mixing : Puzzle
    {
        readonly int[] goal; readonly int[] drops = new int[3];
        public Mixing(Game g, string name, int red, int yellow, int blue) : base(g, name, "Dosez les trois pigments (0 à 8 gouttes) pour retrouver exactement la teinte du tableau.")
        {
            goal = new[] { red, yellow, blue };
        }
        protected override void Reset() { Array.Clear(drops, 0, 3); }

        static Col Blend(int[] d)
        {
            float r = 0.95f, gr = 0.93f, b = 0.88f;
            float[,] pig = { { 0.93f, 0.2f, 0.22f }, { 0.98f, 0.82f, 0.12f }, { 0.1f, 0.3f, 0.82f } };
            for (int i = 0; i < 3; i++)
            {
                float k = d[i] / 9f;
                r *= 1 - k * (1 - pig[i, 0]); gr *= 1 - k * (1 - pig[i, 1]); b *= 1 - k * (1 - pig[i, 2]);
            }
            return new Col(r, gr, b, 1);
        }

        void Add(int i, int delta)
        {
            drops[i] = Math.Max(0, Math.Min(8, drops[i] + delta));
            Audio.Play("blip");
            int gap = Math.Abs(drops[0] - goal[0]) + Math.Abs(drops[1] - goal[1]) + Math.Abs(drops[2] - goal[2]);
            Note = gap == 0 ? "" : (gap <= 2 ? "Tout près…" : (gap <= 5 ? "On s'en approche." : "Ce n'est pas encore ça."));
            if (gap == 0) Win();
        }

        protected override void Board()
        {
            Gfx.Print("Le tableau", 520, 160, 26, Ui.Cream, 0.5f, 0, "Segoe Print");
            Gfx.Rect(350, 205, 340, 230, Ui.Amber); Gfx.Rect(362, 217, 316, 206, Blend(goal));
            Gfx.Print("Votre palette", 1080, 160, 26, Ui.Cream, 0.5f, 0, "Segoe Print");
            Gfx.Rect(910, 205, 340, 230, Ui.Cream); Gfx.Rect(922, 217, 316, 206, Blend(drops));
            string[] names = { "Carmin", "Ocre", "Outremer" };
            int[] cols = { 0xed3338, 0xfad11f, 0x1a4cd1 };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                float y = 485 + i * 82;
                Gfx.Circle(470, y + 28, 24, new Col(cols[i]));
                Gfx.Print(names[i], 520, y + 10, 28, Ui.Cream);
                Cell("moins" + i, 720, y, 70, 58, Ui.Coral, () => Add(k, -1));
                Gfx.Print("−", 755, y + 2, 38, Ui.Cream, 0.5f);
                for (int d = 0; d < 8; d++) Gfx.Circle(825 + d * 36, y + 29, 13, d < drops[i] ? new Col(cols[i]) : new Col(1, 1, 1, 0.15f));
                Cell("plus" + i, 1120, y, 70, 58, Ui.Teal, () => Add(k, 1));
                Gfx.Print("+", 1155, y + 2, 38, Ui.Cream, 0.5f);
            }
        }

        public override void Solve() { for (int i = 0; i < 3; i++) while (drops[i] != goal[i] && !Won) Add(i, drops[i] < goal[i] ? 1 : -1); }
    }

    // ---------------------------------------------------------------- morse et cadran à décaler
    abstract class WordPuzzle : Puzzle
    {
        protected readonly string Answer;
        protected string Typed = "";
        protected WordPuzzle(Game g, string name, string rules, string answer) : base(g, name, rules) { Answer = answer; }
        protected override void Reset() { Typed = ""; }

        protected void Entry(float y)
        {
            Gfx.Rect(530, y, 540, 66, Ui.Cream);
            Gfx.Print(Typed + ((int)(Age * 2) % 2 == 0 ? "|" : " "), 800, y + 6, 38, Ui.Night, 0.5f, 0, "Segoe Print", FontStyle.Bold);
            Gfx.Print("Tapez le mot au clavier puis Entrée.", 800, y + 72, 20, Ui.Cream.Alpha(0.6f), 0.5f);
        }

        void Submit()
        {
            if (Game.Normalize(Typed) == Game.Normalize(Answer)) Win();
            else { Audio.Play("non"); Note = "Ce n'est pas ce mot-là."; }
        }

        public override void Char(char c) { if (!Won && Age > 0 && Typed.Length < 14 && (char.IsLetter(c) || c == ' ' || c == '\'')) { Typed += c; Note = ""; } }
        public override void Key(Keys k)
        {
            if (k == Keys.Back) { if (Typed.Length > 0) Typed = Typed.Substring(0, Typed.Length - 1); }
            else if (k == Keys.Enter) { if (!Won) Submit(); }
            else base.Key(k);
        }
        public override void Solve() { Typed = Answer; Submit(); }
    }

    class Morse : WordPuzzle
    {
        static readonly string[] code = { ".-", "-...", "-.-.", "-..", ".", "..-.", "--.", "....", "..", ".---", "-.-", ".-..", "--", "-.", "---", ".--.", "--.-", ".-.", "...", "-", "..-", "...-", ".--", "-..-", "-.--", "--.." };
        readonly List<bool> signal = new List<bool>();
        bool wasOn;
        const float Unit = 0.24f;

        public Morse(Game g, string name, string word) : base(g, name, "La lanterne parle en morse. Court = point, long = trait. Lisez, puis écrivez le mot.", word)
        {
            foreach (char c in word)
            {
                foreach (char s in code[c - 'A']) { int n = s == '.' ? 1 : 3; for (int i = 0; i < n; i++) signal.Add(true); signal.Add(false); }
                for (int i = 0; i < 3; i++) signal.Add(false);
            }
            for (int i = 0; i < 8; i++) signal.Add(false);
        }

        protected override void Board()
        {
            bool on = signal[(int)(Age / Unit) % signal.Count];
            if (on && !wasOn) Audio.Play("blip", 0.6f);
            wasOn = on;
            Gfx.Circle(470, 350, 130, new Col(1, 0.85f, 0.4f, on ? 0.25f : 0.03f));
            Gfx.Circle(470, 350, 80, on ? new Col(0xffe58a) : new Col(0x3a3556));
            bool gap = !on && (int)(Age / Unit) % signal.Count >= signal.Count - 9;
            Gfx.Print(gap ? "(fin du message, il recommence)" : " ", 470, 500, 20, Ui.Cream.Alpha(0.6f), 0.5f);
            for (int i = 0; i < 26; i++)
            {
                float x = 700 + (i / 13) * 260, y = 150 + (i % 13) * 34;
                Gfx.Print(((char)('A' + i)).ToString(), x, y, 24, Ui.Amber);
                for (int s = 0, px = 0; s < code[i].Length; s++)
                {
                    bool dot = code[i][s] == '.';
                    Gfx.Rect(x + 40 + px, y + 13, dot ? 10 : 30, 8, Ui.Cream);
                    px += dot ? 18 : 38;
                }
            }
            Entry(640);
        }
    }

    class Cipher : WordPuzzle
    {
        readonly string coded; readonly int shift;
        int turned;
        public Cipher(Game g, string name, string rules, string plain, int shift, string answer) : base(g, name, rules, answer)
        {
            this.shift = shift;
            coded = Shift(plain, shift);
        }

        static string Shift(string s, int k)
        {
            var a = s.ToCharArray();
            for (int i = 0; i < a.Length; i++) if (a[i] >= 'A' && a[i] <= 'Z') a[i] = (char)('A' + (a[i] - 'A' + k + 52) % 26);
            return new string(a);
        }

        protected override void Board()
        {
            Gfx.Print("Le message codé", 800, 160, 24, Ui.Cream.Alpha(0.7f), 0.5f);
            Gfx.Print(coded, 800, 195, 34, Ui.Amber, 0.5f, 0, "Consolas", FontStyle.Bold);
            Gfx.Print("Après votre molette (décalage " + turned + ")", 800, 290, 24, Ui.Cream.Alpha(0.7f), 0.5f);
            Gfx.Print(Shift(coded, -turned), 800, 325, 34, turned == shift ? new Col(0x7ff5dd) : Ui.Cream, 0.5f, 0, "Consolas", FontStyle.Bold);
            Cell("moins", 620, 420, 120, 66, Ui.Teal, () => { turned = (turned + 25) % 26; Audio.Play("blip"); });
            Gfx.Print("◀", 680, 430, 30, Ui.Cream, 0.5f, 0, "Segoe UI Symbol");
            Cell("plus", 860, 420, 120, 66, Ui.Coral, () => { turned = (turned + 1) % 26; Audio.Play("blip"); });
            Gfx.Print("▶", 920, 430, 30, Ui.Cream, 0.5f, 0, "Segoe UI Symbol");
            Entry(600);
        }
    }
}
