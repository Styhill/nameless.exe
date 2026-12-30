// Impossible de traverser les gens : des capsules Jolt Physics (le moteur physique intégré à Godot),
// utilisées uniquement entre le joueur et les personnages.
using System;
using System.Collections.Generic;
using Godot;

namespace Nameless
{
    static partial class Crowd
    {
        static Node3D host;
        static CharacterBody3D me;
        static readonly List<StaticBody3D> bodies = new List<StaticBody3D>();
        static Scene built;

        public static void Attach(Node3D node)
        {
            host = node;
            me = new CharacterBody3D { CollisionLayer = 2, CollisionMask = 4 };
            me.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = Me, Height = 1.8f } });
            host.AddChild(me);
        }

        static void Build(Scene s)
        {
            built = s;
            foreach (var b in bodies) { host.RemoveChild(b); b.QueueFree(); }
            bodies.Clear();
            foreach (var n in s.Npcs)
            {
                var body = new StaticBody3D { CollisionMask = 0, Position = new Vector3(n.X, 0.9f, n.Z) };
                body.AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = Width(n), Height = 1.8f } });
                host.AddChild(body);
                body.ForceUpdateTransform();
                bodies.Add(body);
            }
        }

        // corrige le déplacement voulu ; rend la personne touchée, s'il y en a une
        public static Npc Move(Scene s, float x, float z, ref float dx, ref float dz)
        {
            if (s != built || bodies.Count != s.Npcs.Count) Build(s);
            for (int i = 0; i < bodies.Count; i++) bodies[i].CollisionLayer = s.Npcs[i].Visible == null || s.Npcs[i].Visible() ? 4u : 0u;
            me.Position = new Vector3(x, 0.9f, z);
            me.ForceUpdateTransform();
            Npc touched = null;
            var motion = new Vector3(dx, 0, dz);
            for (int slide = 0; slide < 3 && motion.LengthSquared() > 1e-8f; slide++)
            {
                var hit = me.MoveAndCollide(motion, false, 0.001f, false);
                if (hit == null) break;
                int i = bodies.IndexOf(hit.GetCollider() as StaticBody3D);
                if (i >= 0) touched = s.Npcs[i];
                motion = hit.GetRemainder().Slide(hit.GetNormal());
                motion.Y = 0;
            }
            dx = me.Position.X - x;
            dz = me.Position.Z - z;
            return touched;
        }
    }
}
