// La scène 3D : décor fixe construit une fois, parties animées reconstruites à chaque image.
using System;
using System.Collections.Generic;
using Godot;

namespace Nameless
{
    class View3D
    {
        readonly Node3D host;
        public readonly Viewport Viewport;
        public bool HideRain;

        readonly Camera3D camera = new Camera3D { Near = 0.08f, Far = 400 };
        readonly Godot.Environment env = new Godot.Environment();
        readonly DirectionalLight3D moon = new DirectionalLight3D();
        readonly ShaderMaterial sky = Shade("ciel"), post = Shade("finition");
        readonly ColorRect screen = new ColorRect();
        readonly SubViewport mirrorView = new SubViewport();
        readonly Camera3D mirrorCam = new Camera3D { CullMask = 1, Near = 0.08f, Far = 400 };

        readonly ArrayMesh moving = new ArrayMesh(), hands = new ArrayMesh();
        readonly ShaderMaterial world = Shade("monde"), glow = Shade("lueur"), glass = Shade("voile_vitre"), light = Shade("halo");
        ShaderMaterial handWorld, handGlow;
        readonly MeshInstance3D dim = new MeshInstance3D();
        readonly OmniLight3D inspectLamp = new OmniLight3D { OmniRange = 2.2f, LightColor = new Color(1, 0.91f, 0.78f), LightEnergy = 0.9f };
        readonly List<OmniLight3D> lamps = new List<OmniLight3D>();
        readonly List<Label3D> signs = new List<Label3D>();
        readonly Dictionary<uint, ShaderMaterial> images = new Dictionary<uint, ShaderMaterial>(), handImages = new Dictionary<uint, ShaderMaterial>();
        readonly SystemFont font = new SystemFont { FontNames = new[] { "Segoe UI" }, FontWeight = 700 };
        static Mesh[] treeKinds;

        Scene built;
        Node3D place, rain;
        MultiMeshInstance3D birds;
        readonly List<Node3D> beams = new List<Node3D>();
        bool outdoor, mirrorOn;
        float mirrorHeight;

        static ShaderMaterial Shade(string name) { return new ShaderMaterial { Shader = GD.Load<Shader>("res://" + name + ".gdshader") }; }

        // la même matière, mais toujours devant le décor : les mains ne traversent pas les murs
        static ShaderMaterial InFront(ShaderMaterial source)
        {
            string code = source.Shader.Code;
            int at = code.IndexOf("void fragment()", StringComparison.Ordinal);
            at = code.IndexOf('{', at) + 1;
            return new ShaderMaterial { Shader = new Shader { Code = code.Insert(at, "\n\tDEPTH = 0.98 + FRAGCOORD.z * 0.02;\n") } };
        }

        public View3D(Node3D host)
        {
            this.host = host;
            Viewport = host.GetViewport();
            host.AddChild(camera);
            camera.MakeCurrent();
            Crowd.Attach(host);

            env.BackgroundMode = Godot.Environment.BGMode.Sky;
            env.Sky = new Sky { SkyMaterial = sky, ProcessMode = Sky.ProcessModeEnum.Realtime, RadianceSize = Sky.RadianceSizeEnum.Size256 };
            env.TonemapMode = Godot.Environment.ToneMapper.Aces;
            env.TonemapWhite = 6;
            env.TonemapExposure = 1.15f;
            env.SsaoEnabled = true; env.SsaoRadius = 0.9f; env.SsaoIntensity = 2.4f;
            env.SsilEnabled = true; env.SsilIntensity = 0.8f;
            env.GlowEnabled = true; env.GlowIntensity = 0.55f; env.GlowBloom = 0.04f; env.GlowHdrThreshold = 1;
            env.VolumetricFogEnabled = true; env.VolumetricFogLength = 48; env.VolumetricFogAnisotropy = 0.35f;
            env.AdjustmentEnabled = true;
            host.AddChild(new WorldEnvironment { Environment = env });

            moon.ShadowEnabled = true;
            moon.LightAngularDistance = 1.2f; // pénombre douce
            moon.DirectionalShadowMaxDistance = 60;
            host.AddChild(moon);
            moon.Basis = Basis.LookingAt(-new Vector3(-0.4f, 0.8f, 0.3f).Normalized());

            var layer = new CanvasLayer { Layer = 1 };
            host.AddChild(layer);
            screen.Material = post;
            screen.MouseFilter = Control.MouseFilterEnum.Ignore;
            screen.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            layer.AddChild(screen);

            mirrorView.PositionalShadowAtlasSize = 1024;
            host.AddChild(mirrorView);
            mirrorView.AddChild(mirrorCam);
            mirrorCam.MakeCurrent();

            handWorld = InFront(world); handGlow = InFront(glow);
            handWorld.SetShaderParameter("mirror_plane", -100);

            Instance(host, moving);
            var held = Instance(camera, hands);
            held.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            var veil = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.02f, 0.015f, 0.06f, 0.72f), DisableFog = true };
            var quad = new QuadMesh { Size = new Vector2(2, 1.2f), Material = veil };
            dim.Mesh = quad;
            dim.Position = new Vector3(0, 0, -0.1f);
            // derrière les mains (profondeur 0,98 à 1), devant tout le reste
            var behind = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial;\nrender_mode unshaded, blend_mix, depth_draw_never, fog_disabled;\nvoid fragment() { DEPTH = 0.979; ALBEDO = vec3(0.001, 0.001, 0.004); ALPHA = 0.78; }" } };
            quad.Material = behind;
            camera.AddChild(dim);
            inspectLamp.Position = new Vector3(0.3f, 0.35f, 0.15f);
            camera.AddChild(inspectLamp);
        }

        static MeshInstance3D Instance(Node parent, Mesh mesh)
        {
            var mi = new MeshInstance3D { Mesh = mesh, CustomAabb = new Aabb(new Vector3(-500, -100, -500), new Vector3(1000, 300, 1000)) };
            parent.AddChild(mi);
            return mi;
        }

        // ------------------------------------------------------------ maillages

        static readonly Mesh.ArrayFormat Format = (Mesh.ArrayFormat)(((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift)
            | ((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift));

        static void Surface(ArrayMesh mesh, List<Vert> list, Material material, bool image = false)
        {
            int n = list.Count;
            if (n == 0) return;
            var pos = new Vector3[n]; var nor = new Vector3[n];
            var c0 = new float[n * 4]; var c1 = new float[n * 4];
            var uv = image ? new Vector2[n] : null;
            for (int i = 0; i < n; i++)
            {
                var v = list[i];
                pos[i] = new Vector3(v.X, v.Y, v.Z);
                nor[i] = new Vector3(v.NX, v.NY, v.NZ);
                c0[i * 4] = v.R; c0[i * 4 + 1] = v.G; c0[i * 4 + 2] = v.B; c0[i * 4 + 3] = v.Mat;
                c1[i * 4] = v.OX; c1[i * 4 + 1] = v.OY; c1[i * 4 + 2] = v.OZ; c1[i * 4 + 3] = v.A;
                if (image) uv[i] = new Vector2(v.U, v.V);
            }
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = pos;
            a[(int)Mesh.ArrayType.Normal] = nor;
            a[(int)Mesh.ArrayType.Custom0] = c0;
            a[(int)Mesh.ArrayType.Custom1] = c1;
            if (image) a[(int)Mesh.ArrayType.TexUV] = uv;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, null, null, Format);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, material);
        }

        static void Split(List<Vert> all, List<Vert> solid, List<Vert> shining)
        {
            for (int i = 0; i + 2 < all.Count; i += 3)
            {
                if (Math.Round(all[i].Mat) == 10) continue; // l'eau a son propre rendu
                var to = all[i].A < 0.9f ? shining : solid;
                to.Add(all[i]); to.Add(all[i + 1]); to.Add(all[i + 2]);
            }
        }

        readonly List<Vert> moved = new List<Vert>(), over = new List<Vert>(), shine = new List<Vert>(), held = new List<Vert>(),
            solids = new List<Vert>(), glows = new List<Vert>(), thin = new List<Vert>();
        readonly Dictionary<uint, List<Vert>> worldImages = new Dictionary<uint, List<Vert>>(), heldImages = new Dictionary<uint, List<Vert>>();

        void Record(List<Vert> into, Dictionary<uint, List<Vert>> pictures, Action draw)
        {
            GL.R.Sink = into; GL.R.Load(); GL.R.Material(0); GL.R.Color(1, 1, 1, 1);
            GL.Textured = pictures;
            draw();
        }

        ShaderMaterial Picture(Dictionary<uint, ShaderMaterial> cache, uint id, bool inFront)
        {
            ShaderMaterial m;
            if (!cache.TryGetValue(id, out m))
            {
                m = Shade("image");
                if (inFront) m = InFront(m);
                cache[id] = m;
            }
            m.SetShaderParameter("tex", Canvas2D.Get(id));
            return m;
        }

        // ------------------------------------------------------------ une image

        public void Draw(Scene s, Camera cam, float memory, float time, float daze, float flash)
        {
            if (s != built) Build(s);
            var size = Viewport.GetVisibleRect().Size;

            // caméra
            var basis = new Basis(Vector3.Up, -Mathf.DegToRad(cam.Yaw)) * new Basis(Vector3.Back, -Mathf.DegToRad(cam.Roll)) * new Basis(Vector3.Right, Mathf.DegToRad(cam.Pitch));
            camera.Transform = new Transform3D(basis, new Vector3(cam.X, cam.Y, cam.Z));
            camera.Fov = cam.Fov;
            camera.ForceUpdateTransform(); // une photo peut être prise dans la même image

            // tout ce qui bouge
            moved.Clear(); over.Clear(); shine.Clear(); held.Clear(); worldImages.Clear(); heldImages.Clear(); GL.R.Lines.Clear();
            Record(moved, worldImages, () =>
            {
                if (s.Dynamic != null) s.Dynamic(time);
                foreach (var n in s.Npcs) if (n.Visible == null || n.Visible()) n.Draw(time, s.Cam, s.TalkingNpc == n.Name);
            });
            if (s.Overlay != null) Record(over, worldImages, () => s.Overlay(time));
            if (s.Effects != null) Record(shine, worldImages, () => s.Effects(time));
            bool inspecting = Gfx.FirstPerson && Hands.Inspecting != null;
            if (Gfx.FirstPerson) Record(held, heldImages, () => Hands.Draw(time));

            // les traits (vitres fêlées, pluie sur le pare-brise) deviennent de fins rubans
            thin.Clear();
            var lines = GL.R.Lines;
            var eye = camera.Position;
            for (int i = 0; i + 1 < lines.Count; i += 2)
            {
                Vert a = lines[i], b = lines[i + 1];
                var pa = new Vector3(a.X, a.Y, a.Z); var pb = new Vector3(b.X, b.Y, b.Z);
                var side = (pb - pa).Cross(eye - pa).Normalized() * 0.0018f * Math.Max(0.3f, (eye - pa).Length());
                Vert a2 = a, b2 = b;
                a.X -= side.X; a.Y -= side.Y; a.Z -= side.Z; a2.X += side.X; a2.Y += side.Y; a2.Z += side.Z;
                b.X -= side.X; b.Y -= side.Y; b.Z -= side.Z; b2.X += side.X; b2.Y += side.Y; b2.Z += side.Z;
                thin.Add(a); thin.Add(b); thin.Add(b2); thin.Add(a); thin.Add(b2); thin.Add(a2);
            }

            moving.ClearSurfaces();
            solids.Clear(); glows.Clear(); Split(moved, solids, glows);
            Surface(moving, solids, world);
            Surface(moving, glows, glow);
            Surface(moving, over, glass);
            Surface(moving, thin, glass);
            Surface(moving, shine, light);
            foreach (var kv in worldImages) Surface(moving, kv.Value, Picture(images, kv.Key, false), true);

            hands.ClearSurfaces();
            solids.Clear(); glows.Clear(); Split(held, solids, glows);
            Surface(hands, solids, handWorld);
            Surface(hands, glows, handGlow);
            foreach (var kv in heldImages) Surface(hands, kv.Value, Picture(handImages, kv.Key, true), true);
            dim.Visible = inspectLamp.Visible = inspecting;

            Lamps(s);
            Signs(s);

            // ambiance ; les couleurs reviennent avec la mémoire
            env.AdjustmentSaturation = 0.68f + 0.4f * memory;
            sky.SetShaderParameter("memory", memory);
            sky.SetShaderParameter("clock", time);
            post.SetShaderParameter("daze", daze);
            post.SetShaderParameter("flash", flash);
            post.SetShaderParameter("drawn", Gfx.Realistic ? 0f : 1f);
            screen.Visible = daze > 0.001f || flash > 0.001f || !Gfx.Realistic;

            float t = (float)Godot.Time.GetTicksMsec() / 1000f;
            if (rain != null) { rain.Visible = !HideRain; rain.Position = new Vector3(cam.X, 0, cam.Z); }
            foreach (var b in beams) b.Rotation = new Vector3(0, t * 0.6f, 0);
            Birds(t);

            // le reflet : la même caméra, vue de l'autre côté du miroir
            if (mirrorOn)
            {
                mirrorView.Size = new Vector2I(Math.Max(16, (int)size.X / 2), Math.Max(16, (int)size.Y / 2));
                mirrorCam.Fov = camera.Fov;
                var flipped = new Basis(Vector3.Up, -Mathf.DegToRad(cam.Yaw)) * new Basis(Vector3.Back, Mathf.DegToRad(cam.Roll)) * new Basis(Vector3.Right, -Mathf.DegToRad(cam.Pitch));
                mirrorCam.Transform = new Transform3D(flipped, new Vector3(cam.X, 2 * mirrorHeight - cam.Y, cam.Z));
                mirrorCam.ForceUpdateTransform();
            }
        }

        static Color C(Col c) { return new Color(c.R, c.G, c.B); }

        void Lamps(Scene s)
        {
            while (lamps.Count < s.Lamps.Count)
            {
                var l = new OmniLight3D { ShadowEnabled = true, LightSize = 0.18f, ShadowBias = 0.04f, OmniAttenuation = 1.1f };
                host.AddChild(l);
                lamps.Add(l);
            }
            for (int i = 0; i < lamps.Count; i++)
            {
                var node = lamps[i];
                if (i >= s.Lamps.Count) { node.Visible = false; continue; }
                var l = s.Lamps[i];
                float strength = Math.Max(l.C.R, Math.Max(l.C.G, l.C.B));
                node.Visible = l.Y > -1 && strength > 0.01f;
                if (!node.Visible) continue;
                node.Position = new Vector3(l.X, l.Y, l.Z);
                node.ForceUpdateTransform();
                node.LightColor = new Color(l.C.R / strength, l.C.G / strength, l.C.B / strength);
                bool low = l.Y < 0.9f; // écran posé au sol : ni boule de brume ni éclat
                node.LightEnergy = strength * (outdoor ? 3.2f : 2.2f) * (low ? 0.5f : 1);
                node.OmniRange = l.Range * 1.15f;
                node.LightSpecular = low ? 0 : 0.5f;
                node.LightVolumetricFogEnergy = low || l.Range < 3 ? 0.2f : (outdoor ? 3 : 1.6f);
            }
        }

        void Signs(Scene s)
        {
            while (signs.Count < s.Signs.Count)
            {
                var l = new Label3D { Font = font, FontSize = 96, OutlineSize = 0 };
                host.AddChild(l);
                signs.Add(l);
            }
            for (int i = 0; i < signs.Count; i++)
            {
                var node = signs[i];
                if (i >= s.Signs.Count) { node.Visible = false; continue; }
                var sg = s.Signs[i];
                node.Visible = sg.Visible == null || sg.Visible();
                if (!node.Visible) continue;
                string text = Gender.T(sg.Text());
                if (node.Text != text || !node.HasMeta("w") || (float)node.GetMeta("w") != sg.Width)
                {
                    node.Text = text;
                    node.SetMeta("w", sg.Width);
                    var size = font.GetMultilineStringSize(text, HorizontalAlignment.Center, -1, 96);
                    node.PixelSize = Math.Min(sg.Width / Math.Max(size.X, 1), sg.MaxHeight / Math.Max(size.Y, 1));
                }
                node.Modulate = C(sg.Ink);
                node.Position = new Vector3(sg.X, sg.Y, sg.Z);
                node.RotationDegrees = new Vector3(sg.Flat ? -90 : 0, sg.Yaw, 0);
            }
        }

        // ------------------------------------------------------------ un nouveau lieu

        static Mesh[] Trees(Material world)
        {
            var kinds = new Mesh[3];
            for (int kind = 0; kind < 3; kind++)
            {
                float x = kind * 0.15f;
                var list = new List<Vert>();
                GL.R.Sink = list; GL.R.Load(); GL.R.Material(0);
                Shapes.Tree(x, 0, 1, 0);
                for (int i = 0; i < list.Count; i++)
                {
                    var v = list[i];
                    v.X -= x;
                    if (Math.Round(v.Mat) == 6) v.Mat = 18; // feuillage : vent et lumière à travers
                    list[i] = v;
                }
                var mesh = new ArrayMesh();
                Surface(mesh, list, world);
                kinds[kind] = mesh;
            }
            return kinds;
        }

        static void Params(ShaderMaterial m, string name, float v) { m.SetShaderParameter(name, v); }

        void Build(Scene s)
        {
            built = s;
            if (place != null) { host.RemoveChild(place); place.QueueFree(); }
            place = new Node3D();
            host.AddChild(place);
            beams.Clear(); birds = null; rain = null;
            string key = s.Key ?? "studio";
            outdoor = key == "crash" || key == "prologue" || key == "gare" || key == "port" || key == "phare" || key == "fin";
            mirrorOn = key == "crash" || key == "prologue" || key == "gare" || key == "port" || key == "phare";
            mirrorHeight = key == "port" ? -0.55f : (key == "phare" ? -2.5f : 0);
            mirrorView.RenderTargetUpdateMode = mirrorOn ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;

            // matières du lieu
            float plane = mirrorOn ? mirrorHeight : -100;
            Params(world, "mirror_plane", plane); Params(glow, "mirror_plane", plane);
            world.SetShaderParameter("floor_material", s.FloorMaterial);
            handWorld.SetShaderParameter("floor_material", 0);
            Params(world, "wind", outdoor ? 1 : 0);
            Params(handGlow, "mirror_plane", -100);

            // décor fixe
            var all = new List<Vert>();
            Props.Planted.Clear();
            Record(all, new Dictionary<uint, List<Vert>>(), () => { if (s.Static != null) s.Static(); });
            var trees = new List<float[]>(Props.Planted);
            trees.AddRange(s.Trees);
            Props.Planted.Clear();
            var solid = new List<Vert>(); var shining = new List<Vert>();
            Split(all, solid, shining);
            var mesh = new ArrayMesh();
            Surface(mesh, solid, world);
            Instance(place, mesh);
            var lit = new ArrayMesh();
            Surface(lit, shining, glow);
            Instance(place, lit).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

            if (trees.Count > 0)
            {
                if (treeKinds == null) treeKinds = Trees(world);
                for (int kind = 0; kind < 3; kind++)
                {
                    var list = trees.FindAll(t => (int)Math.Abs(t[0] * 7 + t[1] * 13) % 3 == kind);
                    if (list.Count == 0) continue;
                    var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = treeKinds[kind], InstanceCount = list.Count };
                    for (int n = 0; n < list.Count; n++)
                    {
                        var b = new Basis(Vector3.Up, n * 2.39996f).Scaled(Vector3.One * list[n][2]);
                        mm.SetInstanceTransform(n, new Transform3D(b, new Vector3(list[n][0], 0, list[n][1])));
                    }
                    place.AddChild(new MultiMeshInstance3D { Multimesh = mm });
                }
            }

            Atmosphere(s, key);
            Water(s, key);
            if (key == "maison") foreach (float x in new[] { -0.95f, 0.95f }) Curtain(new Vector3(x, 1.75f, -4.05f), x < 0 ? 0 : 180);
            if (key != "studio") { MakeBirds(); Particles(s, key); }
            if (key == "crash" || key == "prologue") MakeRain();
        }

        void Atmosphere(Scene s, string key)
        {
            var fog = C(s.Fog);
            env.AmbientLightSource = Godot.Environment.AmbientSource.Color;
            env.AmbientLightColor = C(s.Ambient);
            env.AmbientLightEnergy = key == "studio" ? 0.7f : (outdoor ? 0.85f : 0.55f);
            env.VolumetricFogDensity = key == "studio" || key == "prologue" ? 0.006f : (outdoor ? 0.018f : 0.012f);
            env.VolumetricFogAlbedo = new Color(0.75f, 0.78f, 0.95f);
            env.VolumetricFogEmission = fog;
            env.VolumetricFogEmissionEnergy = outdoor ? 0.06f : 0;
            env.VolumetricFogSkyAffect = 0.1f;
            moon.LightColor = C(s.Moon).Lightened(0.35f);
            moon.LightEnergy = outdoor ? 0.9f : 0.35f;
            if (s.Backdrop != null) sky.SetShaderParameter("painted", Canvas2D.Get(s.Backdrop.Id));
            sky.SetShaderParameter("zenith", new Vector3(fog.R, fog.G, fog.B) * 0.3f);

            if (key == "port" || key == "phare")
            {
                var head = new Node3D { Position = key == "port" ? new Vector3(Beyond.TowerX, 8.3f, Beyond.TowerZ) : new Vector3(0, 12.1f, -12.6f) };
                place.AddChild(head);
                for (int side = 0; side < 2; side++)
                    head.AddChild(new SpotLight3D { SpotRange = 45, SpotAngle = 6, LightColor = new Color(1, 0.9f, 0.6f), LightEnergy = 14, LightVolumetricFogEnergy = 14, RotationDegrees = new Vector3(-6, side * 180, 0) });
                beams.Add(head);
            }
        }

        MeshInstance3D Plane(Vector3 at, Vector2 size, Material material, int cuts)
        {
            var mi = new MeshInstance3D { Mesh = new PlaneMesh { Size = size, SubdivideWidth = cuts, SubdivideDepth = cuts, Material = material }, Position = at, Layers = 2, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            place.AddChild(mi);
            return mi;
        }

        void Water(Scene s, string key)
        {
            var seen = mirrorView.GetTexture();
            if (key == "crash" || key == "prologue" || key == "gare")
            {
                var puddles = Shade("flaques");
                puddles.SetShaderParameter("mirror_tex", seen);
                Params(puddles, "rain", key == "gare" ? 0 : 1);
                if (key == "gare") { Params(puddles, "amount", 0.8f); Plane(new Vector3((s.MinX + s.MaxX) / 2, 0.012f, (s.MinZ + s.MaxZ) / 2), new Vector2(s.MaxX - s.MinX, s.MaxZ - s.MinZ), puddles, 0); }
                else if (key == "crash") Plane(new Vector3(0, 0.035f, 0), new Vector2(8, 150), puddles, 0);
                else Plane(new Vector3(0, 0.035f, -135), new Vector2(8, 380), puddles, 0);
            }
            if (key != "port" && key != "phare") return;
            var sea = Shade("eau");
            sea.SetShaderParameter("mirror_tex", seen);
            if (key == "port") { Plane(new Vector3(0, mirrorHeight, -66), new Vector2(160, 120), sea, 200); return; }
            Plane(new Vector3(0, mirrorHeight, 0), new Vector2(220, 220), sea, 220);
            var stone = new StandardMaterial3D { AlbedoColor = new Color(0.09f, 0.085f, 0.11f), Roughness = 0.9f };
            place.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(19, 4, 20), Material = stone }, Position = new Vector3(0, -2.05f, -2.4f) }); // le promontoire
        }

        void Curtain(Vector3 at, float turn)
        {
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            const int n = 24;
            int[,] corners = { { 0, 0 }, { 1, 0 }, { 1, 1 }, { 0, 0 }, { 1, 1 }, { 0, 1 } };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    for (int k = 0; k < 6; k++)
                    {
                        float u = (x + corners[k, 0]) / (float)n, v = (y + corners[k, 1]) / (float)n;
                        st.SetUV(new Vector2(u, v));
                        st.SetNormal(new Vector3(0, 0, 1));
                        st.AddVertex(new Vector3(u * 0.45f, (0.5f - v) * 1.6f, 0));
                    }
            var m = Shade("voile");
            m.SetShaderParameter("tint", new Color(0.55f, 0.2f, 0.22f));
            Params(m, "strength", 0.05f);
            place.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m, Position = at, RotationDegrees = new Vector3(0, turn, 0) });
        }

        // ------------------------------------------------------------ oiseaux, pluie, particules

        void MakeBirds()
        {
            if (!outdoor) return;
            var st = new SurfaceTool();
            st.Begin(Mesh.PrimitiveType.Triangles);
            foreach (float side in new[] { -1f, 1f })
            {
                st.AddVertex(new Vector3(0, 0, -0.14f)); st.AddVertex(new Vector3(side * 0.75f, 0, 0.1f)); st.AddVertex(new Vector3(0, 0, 0.12f));
            }
            var mesh = st.Commit();
            mesh.SurfaceSetMaterial(0, Shade("oiseau"));
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = 14 };
            birds = new MultiMeshInstance3D { Multimesh = mm, CustomAabb = new Aabb(new Vector3(-90, 0, -500), new Vector3(180, 60, 600)) };
            place.AddChild(birds);
        }

        void Birds(float t)
        {
            if (birds == null) return;
            for (int i = 0; i < 14; i++)
            {
                int flock = i / 7;
                float turn = t * (flock == 0 ? 0.07f : -0.05f) + flock * 2.6f + (i % 7) * 0.035f;
                float radius = 26 + flock * 16 + (i % 7) * 1.3f;
                var at = new Vector3(Mathf.Cos(turn) * radius, 11 + flock * 5 + Mathf.Sin(t * 0.7f + i) * 0.7f + (i % 7) * 0.35f, Mathf.Sin(turn) * radius - 6 + camera.Position.Z);
                birds.Multimesh.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, -turn + (flock == 1 ? Mathf.Pi : 0)), at));
            }
        }

        static QuadMesh Dot(Vector2 size, Color colour, bool shining = true, BaseMaterial3D.BillboardModeEnum billboard = BaseMaterial3D.BillboardModeEnum.Particles)
        {
            var grad = new Gradient();
            grad.SetColor(0, Colors.White);
            grad.SetColor(1, new Color(1, 1, 1, 0));
            var tex = new GradientTexture2D { Gradient = grad, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(0.5f, 0) };
            var mat = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = shining ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
                AlbedoColor = colour, AlbedoTexture = tex, BillboardMode = billboard, BillboardKeepScale = true
            };
            return new QuadMesh { Size = size, Material = mat };
        }

        static GpuParticles3D Emitter(Node3D parent, int count, double life, Vector3 box, Mesh mesh, Vector3 gravity, float speed, float sway = 0)
        {
            var pm = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, Gravity = gravity,
                Direction = new Vector3(1, 0, 0.3f), Spread = 180, InitialVelocityMin = speed * 0.4f, InitialVelocityMax = speed, ScaleMin = 0.5f, ScaleMax = 1.3f
            };
            if (sway > 0)
            {
                pm.TurbulenceEnabled = true; pm.TurbulenceNoiseStrength = sway; pm.TurbulenceNoiseScale = 2;
                pm.TurbulenceInfluenceMin = 0.05f; pm.TurbulenceInfluenceMax = 0.15f;
            }
            var p = new GpuParticles3D
            {
                Amount = count, Lifetime = life, Preprocess = life, ProcessMaterial = pm, DrawPass1 = mesh,
                VisibilityAabb = new Aabb(new Vector3(-30, -12, -30), new Vector3(60, 24, 60)),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Layers = 2
            };
            parent.AddChild(p);
            return p;
        }

        void Particles(Scene s, string key)
        {
            if (outdoor)
            {
                if (key == "crash" || key == "prologue") return;
                Emitter(place, 60, 7, new Vector3(14, 1.2f, 10), Dot(new Vector2(0.05f, 0.05f), new Color(1.6f, 1.3f, 0.5f)), Vector3.Zero, 0.15f, 1).Position = new Vector3(0, 1.3f, 0);
                Emitter(place, 90, 8, new Vector3(16, 2.5f, 14), Dot(new Vector2(0.09f, 0.05f), new Color(0.16f, 0.1f, 0.07f), false), new Vector3(0.25f, -0.18f, 0.05f), 0.5f, 1.5f).Position = new Vector3(0, 3, 0);
                return;
            }
            foreach (var l in s.Lamps)
                if (l.Y > 1.5f)
                    Emitter(place, 70, 9, new Vector3(1.3f, 1.1f, 1.3f), Dot(new Vector2(0.012f, 0.012f), new Color(1, 0.85f, 0.6f, 0.55f)), new Vector3(0, -0.01f, 0), 0.04f, 0.25f).Position = new Vector3(l.X, l.Y - 1.2f, l.Z);
        }

        void MakeRain()
        {
            rain = new Node3D();
            place.AddChild(rain);
            var drop = Dot(new Vector2(0.012f, 0.42f), new Color(0.55f, 0.65f, 0.95f, 0.55f), true, BaseMaterial3D.BillboardModeEnum.FixedY);
            var fall = Emitter(rain, 2600, 0.7, new Vector3(11, 0.3f, 11), drop, new Vector3(0.6f, -9, 0), 0);
            fall.Position = new Vector3(0, 6, 0);
            Emitter(rain, 320, 0.22, new Vector3(8, 0.01f, 8), Dot(new Vector2(0.07f, 0.035f), new Color(0.5f, 0.6f, 0.85f, 0.6f)), new Vector3(0, -2, 0), 0).Position = new Vector3(0, 0.05f, 0);
        }
    }
}
