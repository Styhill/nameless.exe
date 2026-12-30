// Les lieux : géométrie 3D, collisions, lampes, panneaux et personnages.
using System;
using System.Collections.Generic;

namespace Nameless
{
    class Camera { public float X, Y = 1.6f, Z, Yaw, Pitch, Roll, Fov = 68; }

    class Lamp
    {
        public float X, Y, Z, Range; public Col C;
        public float Dist2(Camera c) { return (X - c.X) * (X - c.X) + (Z - c.Z) * (Z - c.Z); }
    }

    class Sign
    {
        public float X, Y, Z, Yaw, Width = 1, MaxHeight = 9; public bool Flat; public Col Ink;
        public Func<string> Text; public Func<bool> Visible;
    }

    class Wall2D
    {
        public float X0, Z0, X1, Z1; public Func<bool> Active;
    }

    class Interact
    {
        public string Id; public float X, Y, Z, Reach = 2.4f;
        public Func<string> Label; // null ou chaîne vide : inactif
        public Action Use;
    }

    class Scene
    {
        public string Key, Title, Music, Ambience;
        public Tex Backdrop;
        public Col Fog = new Col(0x0b0d22), Ambient = new Col(0x2a2c4a), Moon = new Col(0x33406e);
        public float FogDensity = 0.018f, SpawnX, SpawnZ, SpawnYaw;
        public float MinX = -20, MaxX = 20, MinZ = -20, MaxZ = 20;
        public readonly List<Lamp> Lamps = new List<Lamp>();
        public readonly List<Sign> Signs = new List<Sign>();
        public readonly List<Wall2D> Walls = new List<Wall2D>();
        public readonly List<Interact> Items = new List<Interact>();
        public readonly List<Npc> Npcs = new List<Npc>();
        public readonly List<float[]> Trees = new List<float[]>();
        public Action Static;                 // géométrie fixe (compilée une fois)
        public Action<float> Dynamic;         // géométrie animée
        public Action<float> Effects;         // halos, faisceaux, embruns
        public int FloorMaterial;             // matière du sol (voir Gfx.Material)
        public Action<float> Overlay;         // écrans et vitres transparentes
        public Camera Cam;                    // utilisé pour orienter les personnages
        public string TalkingNpc;
        uint list;

        public void DrawWorld(float time)
        {
            if (list == 0)
            {
                Props.Planted.Clear();
                list = GL.glGenLists(1);
                GL.glNewList(list, GL.COMPILE);
                if (Static != null) Static();
                GL.glEndList();
                Trees.AddRange(Props.Planted);
                Props.Planted.Clear();
            }
            GL.glCallList(list);
            foreach (var t in Trees) Shapes.Tree(t[0], t[1], t[2], time);
            if (Dynamic != null) Dynamic(time);
            foreach (var n in Npcs)
                if (n.Visible == null || n.Visible()) n.Draw(time, Cam, TalkingNpc == n.Name);
        }

        public void Free() { if (list != 0) GL.glDeleteLists(list, 1); list = 0; }

        public bool Blocked(float x, float z, float r, bool people = true)
        {
            if (x - r < MinX || x + r > MaxX || z - r < MinZ || z + r > MaxZ) return true;
            foreach (var w in Walls)
                if ((w.Active == null || w.Active()) && x + r > w.X0 && x - r < w.X1 && z + r > w.Z0 && z - r < w.Z1) return true;
            if (people) foreach (var n in Npcs)
                if ((n.Visible == null || n.Visible()) && (x - n.X) * (x - n.X) + (z - n.Z) * (z - n.Z) < (r + 0.3f) * (r + 0.3f)) return true;
            return false;
        }

        // ---------------------------------------------------------- aides de construction
        public void Solid(float x, float z, float sx, float sz, Func<bool> active = null)
        {
            Walls.Add(new Wall2D { X0 = x - sx / 2, X1 = x + sx / 2, Z0 = z - sz / 2, Z1 = z + sz / 2, Active = active });
        }
        public void Light(float x, float y, float z, int rgb, float range) { Lamps.Add(new Lamp { X = x, Y = y, Z = z, C = new Col(rgb), Range = range }); }
        public Sign Text(float x, float y, float z, float yaw, float width, string text, int ink = 0xfff3d0)
        {
            var s = new Sign { X = x, Y = y, Z = z, Yaw = yaw, Width = width, Ink = new Col(ink), Text = () => text };
            Signs.Add(s);
            return s;
        }
        public Interact Add(string id, float x, float y, float z, Func<string> label, Action use)
        {
            var i = new Interact { Id = id, X = x, Y = y, Z = z, Label = label, Use = use };
            Items.Add(i);
            return i;
        }
    }
}
