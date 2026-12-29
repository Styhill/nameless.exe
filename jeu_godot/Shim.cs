// Le jeu parle OpenGL et WinForms : sous Godot, ces quelques classes lui répondent.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace System.Windows.Forms
{
    // mêmes numéros que WinForms
    public enum Keys
    {
        None = 0, Back = 8, Tab = 9, Enter = 13, ShiftKey = 16, ControlKey = 17, Escape = 27, Space = 32, PageUp = 33, PageDown = 34,
        End = 35, Home = 36, Left = 37, Up = 38, Right = 39, Down = 40, Delete = 46,
        D0 = 48, D1, D2, D3, D4, D5, D6, D7, D8, D9,
        A = 65, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        NumPad0 = 96, NumPad1, NumPad2, NumPad3, NumPad4, NumPad5, NumPad6, NumPad7, NumPad8, NumPad9,
        F1 = 112, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12
    }
}

namespace Nameless
{
    enum Phase { World, Overlay, Effects, Hands }

    static class GL
    {
        public const int DEPTH_BUFFER_BIT = 0x100, COLOR_BUFFER_BIT = 0x4000;
        public const int TRIANGLES = 4, TRIANGLE_STRIP = 5, TRIANGLE_FAN = 6, QUADS = 7, LINES = 1;
        public const int DEPTH_TEST = 0x0B71, BLEND = 0x0BE2, TEXTURE_2D = 0x0DE1, NORMALIZE = 0x0BA1, CULL_FACE = 0x0B44, ALPHA_TEST = 0x0BC0;
        public const int SRC_ALPHA = 0x0302, ONE_MINUS_SRC_ALPHA = 0x0303, ONE = 1;
        public const int MODELVIEW = 0x1700, PROJECTION = 0x1701, COMPILE = 0x1300;
        public const int TEX_MAG = 0x2800, TEX_MIN = 0x2801, WRAP_S = 0x2802, WRAP_T = 0x2803;
        public const int LINEAR = 0x2601, REPEAT = 0x2901, CLAMP_TO_EDGE = 0x812F;
        public const int RGBA8 = 0x8058, BGRA = 0x80E1, UBYTE = 0x1401, DEPTH_COMPONENT = 0x1902, DEPTH24 = 0x81A6, UINT = 0x1405;
        public const int TEXTURE0 = 0x84C0, LIGHT0 = 0x4000, POSITION = 0x1203, DIFFUSE = 0x1201, SPECULAR = 0x1202;

        public static Recorder Rec;            // toujours nul ici (les sources s'en servent pour l'export)
        public static Recorder R = new Recorder { KeepLines = true };
        public static bool Flat;               // interface 2D : on dessine sur le calque
        public static Phase Phase;
        // images posées sur des quadrilatères : un lot par image
        public static Dictionary<uint, List<Vert>> Textured = new Dictionary<uint, List<Vert>>();
        static bool texturing;
        static uint bound, nextTexture = 1;
        static List<Vert> before;

        public static void glEnable(int cap) { if (cap == TEXTURE_2D) texturing = true; }
        public static void glDisable(int cap) { if (cap == TEXTURE_2D) texturing = false; }
        public static void glDepthMask(bool f) { }
        public static void glBlendFunc(int s, int d) { }
        public static void glMatrixMode(int m) { }
        public static void glOrtho(double l, double r, double b, double t, double n, double f) { Flat = true; R.Load(); } // Gfx.Begin2D
        public static void glViewport(int x, int y, int w, int h) { }
        public static void UseProgram(uint p) { }

        public static void glBegin(int mode)
        {
            if (Flat) { Canvas2D.Begin(mode, texturing ? bound : 0); return; }
            R.Begin(mode);
            if (texturing)
            {
                List<Vert> list;
                if (!Textured.TryGetValue(bound, out list)) Textured[bound] = list = new List<Vert>();
                before = R.Sink; R.Sink = list;
            }
        }
        public static void glEnd()
        {
            if (Flat) { Canvas2D.End(); return; }
            R.End();
            if (before != null) { R.Sink = before; before = null; }
        }
        public static void glVertex2f(float x, float y) { if (Flat) Canvas2D.Vertex(x, y, 0); else R.Vertex(x, y, 0); }
        public static void glVertex3f(float x, float y, float z) { if (Flat) Canvas2D.Vertex(x, y, z); else R.Vertex(x, y, z); }
        public static void glNormal3f(float x, float y, float z) { R.Normal(x, y, z); }
        public static void glTexCoord2f(float u, float v) { if (Flat) Canvas2D.TexCoord(u, v); else R.TexCoord(u, v); }
        public static void glColor4f(float r, float g, float b, float a) { R.Color(r, g, b, a); }
        public static void MultiTexCoord1f(int target, float v) { R.Material(v); }
        public static void glPushMatrix() { R.Push(); }
        public static void glPopMatrix() { R.Pop(); }
        public static void glLoadIdentity() { R.Load(); }
        public static void glTranslatef(float x, float y, float z) { R.Translate(x, y, z); }
        public static void glRotatef(float a, float x, float y, float z) { R.Rotate(a, x, y, z); }
        public static void glScalef(float x, float y, float z) { R.Scale(x, y, z); }
        public static uint glGenLists(int n) { return R.Gen(n); }
        public static void glNewList(uint l, int mode) { R.NewList(l); }
        public static void glEndList() { R.EndList(); }
        public static void glCallList(uint l) { R.CallList(l); }
        public static void glDeleteLists(uint l, int n) { }

        public static void glGenTextures(int n, out uint t) { t = nextTexture++; }
        public static void glBindTexture(int target, uint t) { bound = t; }
        public static void glTexParameteri(int target, int p, int v) { if (p == WRAP_S) Canvas2D.SetRepeat(bound, v == REPEAT); }
        public static void glTexImage2D(int target, int level, int ifmt, int w, int h, int border, int fmt, int type, IntPtr data)
        {
            if (data == IntPtr.Zero) return;
            var px = new byte[w * h * 4];
            Marshal.Copy(data, px, 0, px.Length);
            for (int i = 0; i < px.Length; i += 4) { byte b = px[i]; px[i] = px[i + 2]; px[i + 2] = b; }
            Canvas2D.SetTexture(bound, w, h, px);
        }
        public static void glDeleteTextures(int n, ref uint t) { Canvas2D.FreeTexture(t); Textured.Remove(t); }
    }
}
