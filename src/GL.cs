// Liaison minimale avec OpenGL (aucune bibliothèque externe).
using System;
using System.Runtime.InteropServices;

namespace Nameless
{
    static class GL
    {
        const string G = "opengl32.dll";

        [StructLayout(LayoutKind.Sequential)]
        public struct PixelFormat
        {
            public ushort nSize, nVersion;
            public uint dwFlags;
            public byte iPixelType, cColorBits, cRedBits, cRedShift, cGreenBits, cGreenShift, cBlueBits, cBlueShift,
                cAlphaBits, cAlphaShift, cAccumBits, cAccumRedBits, cAccumGreenBits, cAccumBlueBits, cAccumAlphaBits,
                cDepthBits, cStencilBits, cAuxBuffers, iLayerType, bReserved;
            public uint dwLayerMask, dwVisibleMask, dwDamageMask;
        }

        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("gdi32.dll")] public static extern int ChoosePixelFormat(IntPtr dc, ref PixelFormat p);
        [DllImport("gdi32.dll")] public static extern bool SetPixelFormat(IntPtr dc, int f, ref PixelFormat p);
        [DllImport("gdi32.dll")] public static extern bool SwapBuffers(IntPtr dc);
        [DllImport(G)] public static extern IntPtr wglCreateContext(IntPtr dc);
        [DllImport(G)] public static extern bool wglMakeCurrent(IntPtr dc, IntPtr rc);
        [DllImport(G, CharSet = CharSet.Ansi)] static extern IntPtr wglGetProcAddress(string n);

        [DllImport(G)] public static extern void glClear(int mask);
        [DllImport(G)] public static extern void glClearColor(float r, float g, float b, float a);
        [DllImport(G)] public static extern void glViewport(int x, int y, int w, int h);
        [DllImport(G)] public static extern void glEnable(int cap);
        [DllImport(G)] public static extern void glDisable(int cap);
        [DllImport(G, EntryPoint = "glBegin")] static extern void _glBegin(int mode);
        public static void glBegin(int mode) { if (Rec != null) Rec.Begin(mode); else _glBegin(mode); }
        [DllImport(G)] public static extern void glDepthRange(double near, double far);
        static D1i1f multiTex;
        public static Recorder Rec; // export vers Godot : la géométrie est notée au lieu d'être dessinée
        public static void MultiTexCoord1f(int target, float v) { if (Rec != null) Rec.Material(v); else multiTex(target, v); }
        [DllImport(G)] public static extern void glGetFloatv(int name, float[] v);
        [DllImport(G, EntryPoint = "glEnd")] static extern void _glEnd();
        public static void glEnd() { if (Rec != null) Rec.End(); else _glEnd(); }
        [DllImport(G)] public static extern void glVertex2f(float x, float y);
        [DllImport(G, EntryPoint = "glVertex3f")] static extern void _glVertex3f(float x, float y, float z);
        public static void glVertex3f(float x, float y, float z) { if (Rec != null) Rec.Vertex(x, y, z); else _glVertex3f(x, y, z); }
        [DllImport(G, EntryPoint = "glNormal3f")] static extern void _glNormal3f(float x, float y, float z);
        public static void glNormal3f(float x, float y, float z) { if (Rec != null) Rec.Normal(x, y, z); else _glNormal3f(x, y, z); }
        [DllImport(G)] public static extern void glTexCoord2f(float u, float v);
        [DllImport(G, EntryPoint = "glColor4f")] static extern void _glColor4f(float r, float g, float b, float a);
        public static void glColor4f(float r, float g, float b, float a) { if (Rec != null) Rec.Color(r, g, b, a); else _glColor4f(r, g, b, a); }
        [DllImport(G)] public static extern void glMatrixMode(int m);
        [DllImport(G, EntryPoint = "glLoadIdentity")] static extern void _glLoadIdentity();
        public static void glLoadIdentity() { if (Rec != null) Rec.Load(); else _glLoadIdentity(); }
        [DllImport(G)] public static extern void glOrtho(double l, double r, double b, double t, double n, double f);
        [DllImport(G)] public static extern void glFrustum(double l, double r, double b, double t, double n, double f);
        [DllImport(G, EntryPoint = "glPushMatrix")] static extern void _glPushMatrix();
        public static void glPushMatrix() { if (Rec != null) Rec.Push(); else _glPushMatrix(); }
        [DllImport(G, EntryPoint = "glPopMatrix")] static extern void _glPopMatrix();
        public static void glPopMatrix() { if (Rec != null) Rec.Pop(); else _glPopMatrix(); }
        [DllImport(G, EntryPoint = "glTranslatef")] static extern void _glTranslatef(float x, float y, float z);
        public static void glTranslatef(float x, float y, float z) { if (Rec != null) Rec.Translate(x, y, z); else _glTranslatef(x, y, z); }
        [DllImport(G, EntryPoint = "glRotatef")] static extern void _glRotatef(float a, float x, float y, float z);
        public static void glRotatef(float a, float x, float y, float z) { if (Rec != null) Rec.Rotate(a, x, y, z); else _glRotatef(a, x, y, z); }
        [DllImport(G, EntryPoint = "glScalef")] static extern void _glScalef(float x, float y, float z);
        public static void glScalef(float x, float y, float z) { if (Rec != null) Rec.Scale(x, y, z); else _glScalef(x, y, z); }
        [DllImport(G, EntryPoint = "glGenLists")] static extern uint _glGenLists(int n);
        public static uint glGenLists(int n) { return Rec != null ? Rec.Gen(n) : _glGenLists(n); }
        [DllImport(G, EntryPoint = "glNewList")] static extern void _glNewList(uint l, int mode);
        public static void glNewList(uint l, int mode) { if (Rec != null) Rec.NewList(l); else _glNewList(l, mode); }
        [DllImport(G, EntryPoint = "glEndList")] static extern void _glEndList();
        public static void glEndList() { if (Rec != null) Rec.EndList(); else _glEndList(); }
        [DllImport(G, EntryPoint = "glCallList")] static extern void _glCallList(uint l);
        public static void glCallList(uint l) { if (Rec != null) Rec.CallList(l); else _glCallList(l); }
        [DllImport(G)] public static extern void glDeleteLists(uint l, int n);
        [DllImport(G)] public static extern void glGenTextures(int n, out uint t);
        [DllImport(G)] public static extern void glDeleteTextures(int n, ref uint t);
        [DllImport(G)] public static extern void glBindTexture(int target, uint t);
        [DllImport(G)] public static extern void glTexParameteri(int target, int p, int v);
        [DllImport(G)] public static extern void glTexImage2D(int target, int level, int ifmt, int w, int h, int border, int fmt, int type, IntPtr data);
        [DllImport(G)] public static extern void glBlendFunc(int s, int d);
        [DllImport(G)] public static extern void glDepthMask(bool f);
        [DllImport(G)] public static extern void glLightfv(int light, int pname, float[] v);
        [DllImport(G)] public static extern void glReadPixels(int x, int y, int w, int h, int fmt, int type, IntPtr data);

        public const int DEPTH_BUFFER_BIT = 0x100, COLOR_BUFFER_BIT = 0x4000;
        public const int TRIANGLES = 4, TRIANGLE_STRIP = 5, TRIANGLE_FAN = 6, QUADS = 7, LINES = 1;
        public const int DEPTH_TEST = 0x0B71, BLEND = 0x0BE2, TEXTURE_2D = 0x0DE1, NORMALIZE = 0x0BA1, CULL_FACE = 0x0B44, ALPHA_TEST = 0x0BC0;
        public const int SRC_ALPHA = 0x0302, ONE_MINUS_SRC_ALPHA = 0x0303, ONE = 1;
        public const int MODELVIEW = 0x1700, PROJECTION = 0x1701, COMPILE = 0x1300;
        public const int TEX_MAG = 0x2800, TEX_MIN = 0x2801, WRAP_S = 0x2802, WRAP_T = 0x2803;
        public const int LINEAR = 0x2601, REPEAT = 0x2901, CLAMP_TO_EDGE = 0x812F;
        public const int RGBA8 = 0x8058, BGRA = 0x80E1, UBYTE = 0x1401, DEPTH_COMPONENT = 0x1902, DEPTH24 = 0x81A6, UINT = 0x1405;
        public const int FRAMEBUFFER = 0x8D40, COLOR_ATT0 = 0x8CE0, DEPTH_ATT = 0x8D00, FB_COMPLETE = 0x8CD5;
        public const int VERTEX_SHADER = 0x8B31, FRAGMENT_SHADER = 0x8B30, COMPILE_STATUS = 0x8B81, LINK_STATUS = 0x8B82;
        public const int TEXTURE0 = 0x84C0, LIGHT0 = 0x4000, POSITION = 0x1203, DIFFUSE = 0x1201, SPECULAR = 0x1202;

        public delegate uint DCreateShader(int type);
        public delegate void DShaderSource(uint s, int count, string[] src, IntPtr len);
        public delegate void DU(uint a);
        public delegate void DGetiv(uint o, int pname, out int v);
        public delegate void DInfoLog(uint o, int max, out int len, System.Text.StringBuilder log);
        public delegate uint DCreateProgram();
        public delegate void DUU(uint a, uint b);
        public delegate int DGetLoc(uint p, string name);
        public delegate void D1f(int l, float a);
        public delegate void D1i1f(int target, float a);
        public delegate void D1i(int l, int a);
        public delegate void D2f(int l, float a, float b);
        public delegate void D3f(int l, float a, float b, float c);
        public delegate void DActiveTex(int t);
        public delegate void DGen(int n, out uint id);
        public delegate void DDel(int n, ref uint id);
        public delegate void DBind(int target, uint id);
        public delegate void DFbTex(int target, int att, int textarget, uint tex, int level);
        public delegate int DCheckFb(int target);
        public delegate bool DSwapInterval(int i);

        public static DCreateShader CreateShader;
        public static DShaderSource ShaderSource;
        public static DU CompileShader, LinkProgram, UseProgram;
        public static DGetiv GetShaderiv, GetProgramiv;
        public static DInfoLog GetShaderInfoLog, GetProgramInfoLog;
        public static DCreateProgram CreateProgram;
        public static DUU AttachShader;
        public static DGetLoc GetUniformLocation;
        public static D1f Uniform1f;
        public static D1i Uniform1i;
        public static D2f Uniform2f;
        public static D3f Uniform3f;
        public static DActiveTex ActiveTexture;
        public static DGen GenFramebuffers;
        public static DDel DeleteFramebuffers;
        public static DBind BindFramebuffer;
        public static DFbTex FramebufferTexture2D;
        public static DCheckFb CheckFramebufferStatus;

        static T Load<T>(string name) where T : class
        {
            IntPtr p = wglGetProcAddress(name);
            if (p == IntPtr.Zero) p = wglGetProcAddress(name + "ARB");
            if (p == IntPtr.Zero) p = wglGetProcAddress(name + "EXT");
            if (p == IntPtr.Zero) throw new Exception("Votre carte graphique ne gère pas la fonction OpenGL " + name + ".\nMettez à jour le pilote graphique.");
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }

        public static IntPtr Init(IntPtr hwnd)
        {
            IntPtr dc = GetDC(hwnd);
            var pf = new PixelFormat();
            pf.nSize = (ushort)Marshal.SizeOf(typeof(PixelFormat));
            pf.nVersion = 1;
            pf.dwFlags = 4 | 0x20 | 1; // fenêtre, OpenGL, double tampon
            pf.cColorBits = 32;
            pf.cDepthBits = 24;
            int f = ChoosePixelFormat(dc, ref pf);
            if (f == 0 || !SetPixelFormat(dc, f, ref pf)) throw new Exception("Format graphique indisponible.");
            IntPtr rc = wglCreateContext(dc);
            if (rc == IntPtr.Zero || !wglMakeCurrent(dc, rc)) throw new Exception("Impossible d'initialiser OpenGL.");

            CreateShader = Load<DCreateShader>("glCreateShader");
            ShaderSource = Load<DShaderSource>("glShaderSource");
            CompileShader = Load<DU>("glCompileShader");
            LinkProgram = Load<DU>("glLinkProgram");
            UseProgram = Load<DU>("glUseProgram");
            multiTex = Load<D1i1f>("glMultiTexCoord1f");
            GetShaderiv = Load<DGetiv>("glGetShaderiv");
            GetProgramiv = Load<DGetiv>("glGetProgramiv");
            GetShaderInfoLog = Load<DInfoLog>("glGetShaderInfoLog");
            GetProgramInfoLog = Load<DInfoLog>("glGetProgramInfoLog");
            CreateProgram = Load<DCreateProgram>("glCreateProgram");
            AttachShader = Load<DUU>("glAttachShader");
            GetUniformLocation = Load<DGetLoc>("glGetUniformLocation");
            Uniform1f = Load<D1f>("glUniform1f");
            Uniform1i = Load<D1i>("glUniform1i");
            Uniform2f = Load<D2f>("glUniform2f");
            Uniform3f = Load<D3f>("glUniform3f");
            ActiveTexture = Load<DActiveTex>("glActiveTexture");
            GenFramebuffers = Load<DGen>("glGenFramebuffers");
            DeleteFramebuffers = Load<DDel>("glDeleteFramebuffers");
            BindFramebuffer = Load<DBind>("glBindFramebuffer");
            FramebufferTexture2D = Load<DFbTex>("glFramebufferTexture2D");
            CheckFramebufferStatus = Load<DCheckFb>("glCheckFramebufferStatus");
            IntPtr sw = wglGetProcAddress("wglSwapIntervalEXT");
            if (sw != IntPtr.Zero) ((DSwapInterval)Marshal.GetDelegateForFunctionPointer(sw, typeof(DSwapInterval)))(1);
            return dc;
        }

        public static uint Program(string vs, string fs)
        {
            uint p = CreateProgram();
            AttachShader(p, Shader(VERTEX_SHADER, vs));
            AttachShader(p, Shader(FRAGMENT_SHADER, fs));
            LinkProgram(p);
            int ok;
            GetProgramiv(p, LINK_STATUS, out ok);
            if (ok == 0)
            {
                var sb = new System.Text.StringBuilder(4096);
                int n;
                GetProgramInfoLog(p, 4096, out n, sb);
                throw new Exception("Shader (liaison) : " + sb);
            }
            return p;
        }

        static uint Shader(int type, string src)
        {
            uint s = CreateShader(type);
            ShaderSource(s, 1, new[] { src }, IntPtr.Zero);
            CompileShader(s);
            int ok;
            GetShaderiv(s, COMPILE_STATUS, out ok);
            if (ok == 0)
            {
                var sb = new System.Text.StringBuilder(4096);
                int n;
                GetShaderInfoLog(s, 4096, out n, sb);
                throw new Exception("Shader (compilation) : " + sb);
            }
            return s;
        }
    }
}
