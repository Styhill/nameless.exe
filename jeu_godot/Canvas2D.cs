// Interface 2D : les triangles du jeu (menus, textes, énigmes) sont posés sur un calque Godot.
using System;
using System.Collections.Generic;
using Godot;

namespace Nameless
{
    static class Canvas2D
    {
        public class Texture { public ImageTexture Image; public bool Repeat; }
        static readonly Dictionary<uint, Texture> textures = new Dictionary<uint, Texture>();
        static readonly List<ImageTexture> retired = new List<ImageTexture>(); // gardées jusqu'à l'image suivante

        static Rid item;
        static readonly List<Vector2> points = new List<Vector2>(), uvs = new List<Vector2>();
        static readonly List<Color> colors = new List<Color>();
        static int mode;
        static uint texture;
        static Vector2 uv;

        public static void Init(CanvasLayer layer)
        {
            item = RenderingServer.CanvasItemCreate();
            RenderingServer.CanvasItemSetParent(item, layer.GetCanvas());
            RenderingServer.CanvasItemSetDefaultTextureFilter(item, RenderingServer.CanvasItemTextureFilter.Linear);
        }

        public static void Free() { RenderingServer.FreeRid(item); textures.Clear(); retired.Clear(); }

        public static void Clear()
        {
            RenderingServer.CanvasItemClear(item);
            retired.Clear();
        }

        public static void Visible(bool on) { RenderingServer.CanvasItemSetVisible(item, on); }

        public static ImageTexture Get(uint id)
        {
            Texture t;
            return textures.TryGetValue(id, out t) ? t.Image : null;
        }

        static Texture At(uint id)
        {
            Texture t;
            if (!textures.TryGetValue(id, out t)) textures[id] = t = new Texture();
            return t;
        }

        public static void SetRepeat(uint id, bool repeat) { At(id).Repeat = repeat; }

        public static void SetTexture(uint id, int w, int h, byte[] rgba)
        {
            At(id).Image = ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgba8, rgba));
        }

        public static void FreeTexture(uint id)
        {
            Texture t;
            if (textures.TryGetValue(id, out t) && t.Image != null) retired.Add(t.Image);
            textures.Remove(id);
        }

        public static void Begin(int primitive, uint tex) { mode = primitive; texture = tex; points.Clear(); uvs.Clear(); colors.Clear(); }
        public static void TexCoord(float u, float v) { uv = new Vector2(u, v); }

        public static void Vertex(float x, float y, float z)
        {
            var p = GL.R.Point(x, y, z);
            points.Add(new Vector2(Gfx.OffX + p.X * Gfx.Scale, Gfx.OffY + p.Y * Gfx.Scale));
            var c = GL.R.Current;
            colors.Add(new Color(c[0], c[1], c[2], c[3]));
            uvs.Add(uv);
        }

        public static void End()
        {
            int n = points.Count;
            var index = new List<int>();
            if (mode == GL.QUADS) for (int i = 0; i + 3 < n; i += 4) index.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else if (mode == GL.TRIANGLES) for (int i = 0; i + 2 < n; i += 3) index.AddRange(new[] { i, i + 1, i + 2 });
            else if (mode == GL.TRIANGLE_FAN) for (int i = 1; i + 1 < n; i++) index.AddRange(new[] { 0, i, i + 1 });
            else if (mode == GL.TRIANGLE_STRIP) for (int i = 0; i + 2 < n; i++) index.AddRange(new[] { i, i + 1, i + 2 });
            if (index.Count == 0) return;
            var t = texture == 0 ? null : Get(texture);
            RenderingServer.CanvasItemAddTriangleArray(item, index.ToArray(), points.ToArray(), colors.ToArray(),
                t != null ? uvs.ToArray() : null, null, null, t != null ? t.GetRid() : default(Rid));
        }
    }
}
