// Export des lieux vers Godot : on enregistre les triangles au lieu de les dessiner.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Nameless
{
    struct Vert
    {
        public float X, Y, Z, NX, NY, NZ, R, G, B, A, Mat;
        public bool NoColor, NoMat; // hérités au moment de l'appel d'une liste
        public float OX, OY, OZ, U, V; // position dans la pièce (textures calculées), coordonnées d'image
    }

    class Recorder
    {
        float[] m = Identity();
        readonly Stack<float[]> stack = new Stack<float[]>();
        readonly Dictionary<uint, List<Vert>> lists = new Dictionary<uint, List<Vert>>();
        readonly List<Vert> prim = new List<Vert>();
        public List<Vert> Sink = new List<Vert>();
        public List<Vert> Lines = new List<Vert>();
        public bool KeepLines;
        List<Vert> saved;
        float[] savedM;
        uint next = 1;
        int mode;
        float nx, ny = 1, nz, r = 1, g = 1, b = 1, a = 1, mat, tu, tv;
        bool colorSet = true, matSet = true;

        static float[] Identity() { return new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0 }; } // 3 lignes de 4

        static float[] Mul(float[] p, float[] q)
        {
            var o = new float[12];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 4; j++)
                    o[i * 4 + j] = p[i * 4] * q[j] + p[i * 4 + 1] * q[4 + j] + p[i * 4 + 2] * q[8 + j] + (j == 3 ? p[i * 4 + 3] : 0);
            return o;
        }

        public void Push() { stack.Push((float[])m.Clone()); }
        public void Pop() { m = stack.Pop(); }
        public void Load() { m = Identity(); }
        public void Translate(float x, float y, float z) { m = Mul(m, new float[] { 1, 0, 0, x, 0, 1, 0, y, 0, 0, 1, z }); }
        public void Scale(float x, float y, float z) { m = Mul(m, new float[] { x, 0, 0, 0, 0, y, 0, 0, 0, 0, z, 0 }); }
        public void Rotate(float deg, float x, float y, float z)
        {
            float len = (float)Math.Sqrt(x * x + y * y + z * z);
            if (len < 1e-6f) return;
            x /= len; y /= len; z /= len;
            float c = (float)Math.Cos(deg * Math.PI / 180), s = (float)Math.Sin(deg * Math.PI / 180), t = 1 - c;
            m = Mul(m, new float[] { t * x * x + c, t * x * y - s * z, t * x * z + s * y, 0,
                t * x * y + s * z, t * y * y + c, t * y * z - s * x, 0,
                t * x * z - s * y, t * y * z + s * x, t * z * z + c, 0 });
        }

        public uint Gen(int n) { uint first = next; next += (uint)n; return first; }
        public void NewList(uint id)
        {
            var l = new List<Vert>();
            lists[id] = l; saved = Sink; savedM = m; Sink = l; m = Identity(); colorSet = false; matSet = false;
        }
        public void EndList() { Sink = saved; m = savedM; colorSet = true; matSet = true; }
        public void CallList(uint id)
        {
            List<Vert> l;
            if (!lists.TryGetValue(id, out l)) return;
            foreach (var v in l)
            {
                var o = Transform(v.X, v.Y, v.Z, v.NX, v.NY, v.NZ);
                o.OX = v.OX; o.OY = v.OY; o.OZ = v.OZ; o.U = v.U; o.V = v.V;
                if (v.NoColor) { o.R = r; o.G = g; o.B = b; o.A = a; o.NoColor = !colorSet; }
                else { o.R = v.R; o.G = v.G; o.B = v.B; o.A = v.A; }
                if (v.NoMat) { o.Mat = mat; o.NoMat = !matSet; } else o.Mat = v.Mat;
                Sink.Add(o);
            }
            // comme OpenGL, la liste laisse derrière elle sa dernière couleur
            for (int i = l.Count - 1; i >= 0; i--)
                if (!l[i].NoColor) { r = l[i].R; g = l[i].G; b = l[i].B; a = l[i].A; break; }
        }

        Vert Transform(float x, float y, float z, float ax, float ay, float az)
        {
            var v = new Vert();
            v.X = m[0] * x + m[1] * y + m[2] * z + m[3];
            v.Y = m[4] * x + m[5] * y + m[6] * z + m[7];
            v.Z = m[8] * x + m[9] * y + m[10] * z + m[11];
            // normales : matrice des cofacteurs (juste même avec des échelles inégales)
            float c0 = m[5] * m[10] - m[6] * m[9], c1 = m[6] * m[8] - m[4] * m[10], c2 = m[4] * m[9] - m[5] * m[8];
            float c3 = m[2] * m[9] - m[1] * m[10], c4 = m[0] * m[10] - m[2] * m[8], c5 = m[1] * m[8] - m[0] * m[9];
            float c6 = m[1] * m[6] - m[2] * m[5], c7 = m[2] * m[4] - m[0] * m[6], c8 = m[0] * m[5] - m[1] * m[4];
            v.NX = c0 * ax + c1 * ay + c2 * az;
            v.NY = c3 * ax + c4 * ay + c5 * az;
            v.NZ = c6 * ax + c7 * ay + c8 * az;
            float len = (float)Math.Sqrt(v.NX * v.NX + v.NY * v.NY + v.NZ * v.NZ);
            if (len > 1e-12f) { v.NX /= len; v.NY /= len; v.NZ /= len; } else { v.NX = 0; v.NY = 1; v.NZ = 0; }
            return v;
        }

        public void Color(float cr, float cg, float cb, float ca) { r = cr; g = cg; b = cb; a = ca; colorSet = true; }
        public void Normal(float x, float y, float z) { nx = x; ny = y; nz = z; }
        public void Material(float value) { mat = value; matSet = true; }
        public void TexCoord(float u, float v) { tu = u; tv = v; }
        public Vert Point(float x, float y, float z) { return Transform(x, y, z, 0, 0, 1); }
        readonly float[] current = new float[4];
        public float[] Current { get { current[0] = r; current[1] = g; current[2] = b; current[3] = a; return current; } }
        public void Begin(int primitive) { mode = primitive; prim.Clear(); }
        public void Vertex(float x, float y, float z)
        {
            var v = Transform(x, y, z, nx, ny, nz);
            v.R = r; v.G = g; v.B = b; v.A = a; v.Mat = mat; v.NoColor = !colorSet; v.NoMat = !matSet;
            v.OX = x; v.OY = y; v.OZ = z; v.U = tu; v.V = tv;
            prim.Add(v);
        }
        public void End()
        {
            int n = prim.Count;
            if (mode == GL.QUADS) for (int i = 0; i + 3 < n; i += 4) { Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3); }
            else if (mode == GL.TRIANGLES) for (int i = 0; i + 2 < n; i += 3) Tri(i, i + 1, i + 2);
            else if (mode == GL.TRIANGLE_STRIP) for (int i = 0; i + 2 < n; i++) Tri(i, i + 1, i + 2);
            else if (mode == GL.TRIANGLE_FAN) for (int i = 1; i + 1 < n; i++) Tri(0, i, i + 1);
            else if (mode == GL.LINES && KeepLines) for (int i = 0; i + 1 < n; i += 2) { Lines.Add(prim[i]); Lines.Add(prim[i + 1]); }
            prim.Clear();
        }

        // Godot attend les faces avant dans le sens des aiguilles d'une montre
        void Tri(int i, int j, int k)
        {
            Vert p = prim[i], q = prim[j], s = prim[k];
            float ux = q.X - p.X, uy = q.Y - p.Y, uz = q.Z - p.Z, vx = s.X - p.X, vy = s.Y - p.Y, vz = s.Z - p.Z;
            float fx = uy * vz - uz * vy, fy = uz * vx - ux * vz, fz = ux * vy - uy * vx;
            if (fx * fx + fy * fy + fz * fz < 1e-14f) return;
            float side = fx * (p.NX + q.NX + s.NX) + fy * (p.NY + q.NY + s.NY) + fz * (p.NZ + q.NZ + s.NZ);
            Sink.Add(p);
            if (side > 0) { Sink.Add(s); Sink.Add(q); } else { Sink.Add(q); Sink.Add(s); }
        }
    }

#if !GODOT
    static class Export
    {
        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        static string N(float v) { return v.ToString("0.####", Ci); }
        static string S(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? "")
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c >= ' ') sb.Append(c);
            return sb.Append('"').ToString();
        }
        static string V(params float[] v) { return "[" + string.Join(",", Array.ConvertAll(v, N)) + "]"; }
        static string Rgb(Col c) { return V(c.R, c.G, c.B); }

        // nombres de sommets opaques puis lumineux, puis positions, normales et couleurs (alpha = matière)
        static void Mesh(string path, List<Vert> all)
        {
            var list = new List<Vert>(); var glow = new List<Vert>();
            for (int i = 0; i + 2 < all.Count; i += 3)
            {
                if (Math.Round(all[i].Mat) == 10) continue; // l'eau est refaite dans Godot
                var to = all[i].A < 0.9f ? glow : list;
                to.Add(all[i]); to.Add(all[i + 1]); to.Add(all[i + 2]);
            }
            int solid = list.Count;
            list.AddRange(glow);
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write(solid); w.Write(list.Count - solid);
                foreach (var v in list) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
                foreach (var v in list) { w.Write(v.NX); w.Write(v.NY); w.Write(v.NZ); }
                foreach (var v in list) { w.Write(v.R); w.Write(v.G); w.Write(v.B); w.Write((float)Math.Round(v.Mat)); }
            }
        }

        public static IEnumerable<int> Run(Game g, string dir)
        {
            Directory.CreateDirectory(dir);
            var rec = new Recorder();
            GL.Rec = rec;
            Shapes.Init(); // sphères, arbres et phare enregistrés à leur tour

            // les trois essences d'arbres, une seule fois chacune
            for (int kind = 0; kind < 3; kind++)
            {
                float x = kind * 0.15f;
                rec.Sink = new List<Vert>(); rec.Load(); rec.Material(0);
                Shapes.Tree(x, 0, 1, 0);
                var tree = rec.Sink;
                for (int i = 0; i < tree.Count; i++)
                {
                    var v = tree[i];
                    v.X -= x;
                    if (Math.Round(v.Mat) == 6) v.Mat = 18; // feuillage : vent et translucidité
                    tree[i] = v;
                }
                Mesh(Path.Combine(dir, "arbre" + kind + ".bin"), tree);
            }

            var places = new[] { "crash", "hopital", "ecole", "gare", "chambre", "galerie", "cafe", "port", "phare", "maison" };
            var index = new StringBuilder();
            foreach (var key in places)
            {
                var state = new GameState { Scene = key };
                if (key == "hopital") state.Flags.Add("mem1");
                if (key == "port") for (int i = 1; i <= 5; i++) state.Flags.Add("mem" + i);
                if (key == "maison") for (int i = 1; i <= 6; i++) state.Flags.Add("mem" + i);
                GL.Rec = null;
                g.LoadState(state);
                yield return 1;
                GL.Rec = rec;
                var s = Levels.Build(key, g);
                s.Cam = g.Cam;
                g.Scene.Free(); g.Scene = s;
                g.Cam.X = s.SpawnX; g.Cam.Z = s.SpawnZ; g.Cam.Yaw = s.SpawnYaw;

                rec.Sink = new List<Vert>(); rec.Load(); rec.Material(0); rec.Color(1, 1, 1, 1);
                Props.Planted.Clear();
                if (s.Static != null) s.Static();
                var trees = new List<float[]>(Props.Planted); trees.AddRange(s.Trees);
                Props.Planted.Clear();
                var fixedMesh = rec.Sink;

                rec.Sink = new List<Vert>(); rec.Load(); rec.Material(0);
                if (s.Dynamic != null) s.Dynamic(0);
                var moving = rec.Sink;
                fixedMesh.AddRange(moving);
                Mesh(Path.Combine(dir, key + ".bin"), fixedMesh);

                var json = new StringBuilder("{");
                json.Append("\"title\":" + S(s.Title) + ",\"fog\":" + Rgb(s.Fog) + ",\"ambient\":" + Rgb(s.Ambient) + ",\"moon\":" + Rgb(s.Moon));
                json.Append(",\"fogDensity\":" + N(s.FogDensity) + ",\"floor\":" + g.Scene.FloorMaterial);
                int floor = key == "crash" ? 5 : key == "hopital" || key == "cafe" ? 4 : key == "gare" || key == "port" || key == "phare" ? 2 : 1;
                json.Append(",\"floorMaterial\":" + floor);
                json.Append(",\"spawn\":" + V(s.SpawnX, s.SpawnZ, s.SpawnYaw) + ",\"bounds\":" + V(s.MinX, s.MaxX, s.MinZ, s.MaxZ));

                json.Append(",\"npcs\":[");
                int count = 0;
                foreach (var n in s.Npcs)
                {
                    if (n.Visible != null && !n.Visible()) continue;
                    g.Cam.X = n.X; g.Cam.Z = n.Z + 2;
                    rec.Sink = new List<Vert>(); rec.Load(); rec.Material(0);
                    n.Draw(0, g.Cam, false);
                    Mesh(Path.Combine(dir, key + "_perso" + count + ".bin"), rec.Sink);
                    json.Append((count++ > 0 ? "," : "") + "{\"name\":" + S(n.Name) + ",\"pos\":" + V(n.X, n.BaseY, n.Z) + "}");
                }
                json.Append("],\"trees\":[");
                for (int i = 0; i < trees.Count; i++)
                    json.Append((i > 0 ? "," : "") + V(trees[i][0], trees[i][1], trees[i][2], (int)Math.Abs(trees[i][0] * 7 + trees[i][1] * 13) % 3));
                json.Append("],\"lamps\":[");
                for (int i = 0; i < s.Lamps.Count; i++)
                {
                    var l = s.Lamps[i];
                    json.Append((i > 0 ? "," : "") + V(l.X, l.Y, l.Z, l.C.R, l.C.G, l.C.B, l.Range));
                }
                json.Append("],\"walls\":[");
                count = 0;
                foreach (var w in s.Walls)
                    if (w.Active == null || w.Active()) json.Append((count++ > 0 ? "," : "") + V(w.X0, w.Z0, w.X1, w.Z1));
                json.Append("],\"signs\":[");
                count = 0;
                foreach (var sg in s.Signs)
                    if (sg.Visible == null || sg.Visible())
                        json.Append((count++ > 0 ? "," : "") + "{\"text\":" + S(sg.Text()) + ",\"pos\":" + V(sg.X, sg.Y, sg.Z) + ",\"yaw\":" + N(sg.Yaw) +
                            ",\"width\":" + N(sg.Width) + ",\"height\":" + N(sg.MaxHeight) + ",\"flat\":" + (sg.Flat ? "true" : "false") + ",\"ink\":" + Rgb(sg.Ink) + "}");
                json.Append("]}");
                File.WriteAllText(Path.Combine(dir, key + ".json"), json.ToString(), new UTF8Encoding(false));
                index.AppendLine(key + " : " + fixedMesh.Count / 3 + " triangles, " + trees.Count + " arbres");
            }
            GL.Rec = null;
            File.WriteAllText(Path.Combine(dir, "journal.txt"), index.ToString());
        }
    }
#endif
}
