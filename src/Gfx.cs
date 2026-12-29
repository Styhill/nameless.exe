// Rendu : shaders cel-shading, contours à l'encre, formes 3D, texte et interface 2D.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Nameless
{
    struct Col
    {
        public float R, G, B, A;
        public Col(int rgb, float a = 1f)
        {
            R = ((rgb >> 16) & 255) / 255f; G = ((rgb >> 8) & 255) / 255f; B = (rgb & 255) / 255f; A = a;
        }
        public Col(float r, float g, float b, float a) { R = r; G = g; B = b; A = a; }
        public Col Alpha(float a) { return new Col(R, G, B, a); }
        public Col Mul(float k) { return new Col(R * k, G * k, B * k, A); }
        public static Col Lerp(Col a, Col b, float t)
        {
            return new Col(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
        }
        public Color ToColor()
        {
            return Color.FromArgb((int)(A * 255), (int)(Math.Min(1, R) * 255), (int)(Math.Min(1, G) * 255), (int)(Math.Min(1, B) * 255));
        }
    }

    class Tex
    {
        public uint Id;
        public int W, H;

        public Tex(Bitmap bmp, bool repeatX = false)
        {
            W = bmp.Width; H = bmp.Height;
            GL.glGenTextures(1, out Id);
            GL.glBindTexture(GL.TEXTURE_2D, Id);
            var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            GL.glTexImage2D(GL.TEXTURE_2D, 0, GL.RGBA8, W, H, 0, GL.BGRA, GL.UBYTE, d.Scan0);
            bmp.UnlockBits(d);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.TEX_MIN, GL.LINEAR);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.TEX_MAG, GL.LINEAR);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.WRAP_S, repeatX ? GL.REPEAT : GL.CLAMP_TO_EDGE);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.WRAP_T, GL.CLAMP_TO_EDGE);
        }

        public void Free() { GL.glDeleteTextures(1, ref Id); }
    }

    static partial class Gfx
    {
        public const float VW = 1600, VH = 900;
        public static int W = 1280, H = 720;          // taille réelle de la fenêtre
        public static float Scale = 1, OffX, OffY;    // repère virtuel 1600x900

        static uint cel, sky, post, real, realPost;
        public static uint WorldProgram;
        public static bool Realistic = true; // sinon : le style dessiné d'origine
        public static bool FirstPerson; // afficher les mains du héros

        // matières : 0 auto, 1 bois, 2 pierre, 3 enduit, 4 carrelage, 5 bitume mouillé, 6 terre et herbe, 7 métal, 8 tissu, 9 peau, 10 eau, 11 brique
        public static void Material(int m) { GL.MultiTexCoord1f(GL.TEXTURE0 + 1, m); }
        static uint fbo, fboColor, fboDepth;
        static int fbW, fbH;

        const string CelVS = @"#version 120
varying vec3 n; varying vec3 p; varying vec4 col;
void main(){ n = gl_NormalMatrix*gl_Normal; p = vec3(gl_ModelViewMatrix*gl_Vertex); col = gl_Color; gl_Position = ftransform(); }";

        const string CelFS = @"#version 120
varying vec3 n; varying vec3 p; varying vec4 col;
uniform vec3 ambient; uniform vec3 fogCol; uniform float fogDen; uniform float memory; uniform float flash;
void main(){
  vec3 c = col.rgb;
  if(col.a > 0.9){
    vec3 nn = normalize(n);
    vec3 v = normalize(-p);
    if(dot(nn,v) < 0.0) nn = -nn;
    vec3 light = ambient;
    for(int i=0;i<8;i++){
      vec4 lp = gl_LightSource[i].position;
      vec3 lc = gl_LightSource[i].diffuse.rgb;
      float range = gl_LightSource[i].specular.r;
      vec3 L = lp.w > 0.5 ? lp.xyz - p : lp.xyz;
      float d = length(L);
      float att = lp.w > 0.5 ? clamp(1.0 - d/max(range,0.01), 0.0, 1.0) : 1.0;
      float k = max(dot(nn, L/max(d,0.001)), 0.0) * att;
      light += lc*smoothstep(0.02, 0.55, k);
    }
    float lum = max(dot(light, vec3(0.3,0.55,0.15)), 0.001);
    float steps = lum/0.17;
    float cut = (floor(steps) + smoothstep(0.42, 0.58, fract(steps)))*0.17;
    light *= max(cut, 0.1)/lum;
    c *= light;
    float rim = 1.0 - max(dot(nn,v),0.0);
    if(rim > 0.72) c += vec3(0.05,0.08,0.16);
  }
  float grey = dot(c, vec3(0.3,0.59,0.11));
  c = mix(vec3(grey), c, 0.55 + 0.6*memory);
  float f = exp(-length(p)*fogDen);
  c = mix(fogCol, c, clamp(f,0.0,1.0));
  c += vec3(flash);
  gl_FragColor = vec4(c,1.0);
}";

        const string RealVS = @"#version 120
varying vec3 n; varying vec3 p; varying vec4 col; varying vec3 wp; varying vec3 wn;
uniform vec3 vx; uniform vec3 vy; uniform vec3 vz; uniform vec3 camPos; varying float mat; varying vec3 op;
void main(){
  n = normalize(gl_NormalMatrix*gl_Normal); p = vec3(gl_ModelViewMatrix*gl_Vertex); col = gl_Color; mat = gl_MultiTexCoord1.x; op = gl_Vertex.xyz;
  wp = vec3(dot(vx,p), dot(vy,p), dot(vz,p)) + camPos;
  wn = vec3(dot(vx,n), dot(vy,n), dot(vz,n));
  gl_Position = ftransform(); }";

        // Éclairage réaliste : lumière continue, reflets, et matières calculées (aucune image à charger).
        const string RealFS = @"#version 120
varying vec3 n; varying vec3 p; varying vec4 col; varying vec3 wp; varying vec3 wn;
uniform vec3 ambient; uniform vec3 fogCol; uniform float fogDen; uniform float memory; uniform float flash; uniform float time;
varying float mat; uniform float floorMat; varying vec3 op;
float hash(vec3 q){ return fract(sin(dot(q, vec3(127.1,311.7,74.7)))*43758.5453); }
float noise(vec3 q){ vec3 i=floor(q), f=fract(q); f=f*f*(3.0-2.0*f);
  float a=mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x), mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x), f.y);
  float b=mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x), mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x), f.y);
  return mix(a,b,f.z); }
float fbm(vec3 q){ return noise(q)*0.55 + noise(q*2.7)*0.3 + noise(q*7.3)*0.15; }
float joint(float v, float w){ float f = fract(v); return smoothstep(0.0,w,f)*smoothstep(0.0,w,1.0-f); }
void main(){
  vec3 c = col.rgb;
  float alpha = col.a;
  if(alpha > 0.9){
    vec3 wN = normalize(wn);
    vec3 an = abs(wN);
    vec2 uv = an.y > 0.6 ? wp.xz : (an.x > an.z ? wp.zy : wp.xy);
    float m = floor(mat + 0.5);
    if(m < 0.5){
      if(floorMat > 0.5 && wN.y > 0.9 && wp.y < 0.06 && wp.y > -0.06) m = floorMat;
      else if(c.r > c.g*1.18 && c.g > c.b*1.05 && c.r > 0.2 && c.r < 0.72 && c.g < 0.48) m = 1.0;
    }
    float gloss = 18.0, spec = 0.06, wrap = 0.0, bump = 0.0, scale = 14.0;
    float tone = 0.93 + 0.14*fbm(wp*3.0);
    if(m > 0.5 && m < 1.5){
      vec2 g = an.y > 0.6 ? wp.xz : vec2(wp.x+wp.z, wp.y);
      tone = 0.78 + 0.3*noise(vec3(g.x*2.0, g.y*28.0, 1.0)) + 0.14*noise(vec3(g.x*9.0, g.y*90.0, 3.0));
      if(an.y > 0.6 && wp.y < 0.06) tone *= (0.62 + 0.38*joint(wp.x*3.3, 0.04)) * (0.85 + 0.3*hash(vec3(floor(wp.x*3.3), floor(wp.z*0.7 + hash(vec3(floor(wp.x*3.3)))*3.0), 2.0)));
      spec = 0.18; gloss = 30.0;
    } else if(m < 2.5 && m > 1.5){
      vec2 g = uv*vec2(1.6,2.4); g.x += 0.5*mod(floor(g.y),2.0);
      tone = (0.5 + 0.5*joint(g.x,0.05)*joint(g.y,0.07)) * (0.78 + 0.3*hash(vec3(floor(g),4.0)) + 0.28*(fbm(wp*9.0)-0.5));
      bump = 0.5; scale = 11.0; spec = 0.1;
    } else if(m > 2.5 && m < 3.5){
      tone = 0.9 + 0.2*fbm(wp*1.7) + 0.08*noise(wp*45.0) - 0.16*smoothstep(0.55,0.8,fbm(wp*0.7))*smoothstep(1.3,0.0,wp.y);
      bump = 0.16; scale = 30.0; spec = 0.03;
    } else if(m > 3.5 && m < 4.5){
      vec2 g = uv*2.0;
      tone = (0.55 + 0.45*joint(g.x,0.025)*joint(g.y,0.025)) * (0.92 + 0.14*hash(vec3(floor(g),5.0)) + 0.1*(fbm(wp*5.0)-0.5));
      spec = 0.45; gloss = 60.0;
    } else if(m > 4.5 && m < 5.5){
      float wet = smoothstep(0.42,0.68,fbm(wp*0.55));
      tone = 0.8 + 0.45*noise(wp*38.0)*(1.0-wet*0.8) - 0.22*wet;
      bump = 0.3*(1.0-wet); scale = 34.0; spec = 0.12 + 1.1*wet; gloss = 24.0 + 90.0*wet;
    } else if(m > 5.5 && m < 6.5){
      tone = 0.6 + 0.8*fbm(wp*6.0) + 0.3*(noise(wp*40.0)-0.5); bump = 0.6; scale = 9.0; spec = 0.0;
    } else if(m > 6.5 && m < 7.5){
      tone = 0.94 + 0.12*noise(vec3(uv.x*3.0, uv.y*60.0, 2.0)); spec = 0.7; gloss = 55.0;
    } else if(m > 7.5 && m < 8.5){
      tone = 0.86 + 0.18*noise(wp*70.0) + 0.14*fbm(wp*9.0); spec = 0.02; wrap = 0.25;
    } else if(m > 8.5 && m < 9.5){
      tone = 0.96 + 0.08*fbm(wp*22.0); spec = 0.16; gloss = 14.0; wrap = 0.4;
    } else if(m > 9.5 && m < 10.5){
      tone = 1.0; spec = 1.4; gloss = 90.0;
    } else if(m > 11.5 && m < 14.5){
      // étoffes : trame visible de près, plis, usure
      float near = clamp(1.0 - fwidth(op.y)*260.0, 0.0, 1.0);
      float fold = noise(vec3(op.x*11.0, op.y*34.0, op.z*11.0) + noise(op*9.0)*2.0);
      if(m < 12.5){ tone = 0.86 + 0.2*fold + 0.13*near*sin((op.x+op.y*1.3+op.z)*640.0) + 0.1*(noise(op*140.0)-0.5); spec = 0.05; }
      else if(m < 13.5){
        tone = 0.82 + 0.2*fold + 0.2*near*sin((op.x*0.7+op.y+op.z*0.7)*760.0) + 0.22*(noise(op*190.0)-0.5);
        tone += 0.28*smoothstep(0.02,0.09,op.z)*exp(-pow((op.y-0.66)*7.0,2.0)) + 0.18*exp(-pow((op.y-0.46)*22.0,2.0))*step(0.02,op.z);
        spec = 0.03; }
      else { tone = 0.82 + 0.16*fold + 0.22*abs(sin(op.x*330.0 + sin(op.y*520.0)*1.2))*near + 0.14*(noise(op*90.0)-0.5); spec = 0.01; }
      wrap = 0.22;
    } else if(m > 14.5 && m < 15.5 || m > 16.5){
      // visage : pommettes, orbites, nez, bouche, et barbe naissante (17)
      tone = 0.97 + 0.07*noise(op*55.0) + 0.04*(noise(op*260.0)-0.5);
      vec3 q = vec3(abs(op.x), op.y, op.z);
      float cheek = exp(-dot(q-vec3(0.1,-0.045,0.12), q-vec3(0.1,-0.045,0.12))*520.0);
      float tip = exp(-dot(q-vec3(0.0,-0.035,0.2), q-vec3(0.0,-0.035,0.2))*1400.0);
      c *= mix(vec3(1.0), vec3(1.05,0.84,0.82), clamp(cheek*0.75 + tip*0.7, 0.0, 1.0));
      float socket = exp(-dot(q-vec3(0.066,0.035,0.155), q-vec3(0.066,0.035,0.155))*900.0);
      c *= mix(vec3(1.0), vec3(0.8,0.74,0.76), socket*0.8);
      c *= 1.0 - 0.14*exp(-pow((op.y+0.066)*75.0,2.0))*smoothstep(0.05,0.0,q.x-0.012);
      c *= 1.0 - 0.1*exp(-pow((op.y+0.13)*55.0,2.0))*smoothstep(0.07,0.02,q.x)*step(0.05,op.z);
      if(m > 16.5) c *= mix(vec3(1.0), vec3(0.66,0.69,0.76), smoothstep(-0.055,-0.11,op.y)*smoothstep(-0.02,0.07,op.z)*(0.45+0.55*noise(op*420.0)));
      spec = 0.14; gloss = 16.0; wrap = 0.4;
      m = 9.0;
    } else if(m > 15.5 && m < 16.5){
      float strand = noise(vec3(op.x*120.0, op.y*13.0, op.z*120.0));
      tone = 0.62 + 0.7*strand + 0.15*noise(vec3(op.x*300.0, op.y*30.0, op.z*300.0));
      spec = 0.32*strand; gloss = 20.0; wrap = 0.3; bump = 0.25; scale = 55.0;
    }
    c *= tone;
    vec3 nn = normalize(n);
    vec3 v = normalize(-p);
    if(dot(nn,v) < 0.0){ nn = -nn; wN = -wN; }
    if(bump > 0.0){
      vec3 g = vec3(noise(wp*scale+vec3(7.1)), noise(wp*scale+vec3(19.7)), noise(wp*scale+vec3(33.3))) - 0.5;
      nn = normalize(nn + g*bump);
    }
    if(m > 9.5){
      vec3 g = vec3(noise(wp*1.6+vec3(time*0.6,0.0,0.0))-0.5, noise(wp*3.3-vec3(0.0,0.0,time*0.8))-0.5, noise(wp*2.4+vec3(0.0,time*0.5,0.0))-0.5);
      nn = normalize(nn + g*0.75);
    }
    vec3 light = ambient*(0.82 + 0.3*wN.y);
    vec3 shine = vec3(0.0);
    for(int i=0;i<8;i++){
      vec4 lp = gl_LightSource[i].position;
      vec3 lc = gl_LightSource[i].diffuse.rgb;
      float range = gl_LightSource[i].specular.r;
      vec3 L = lp.w > 0.5 ? lp.xyz - p : lp.xyz;
      float d = length(L);
      vec3 l = L/max(d,0.001);
      float att = 1.0;
      if(lp.w > 0.5){ att = clamp(1.0 - d/max(range,0.01), 0.0, 1.0); att = att*att*1.55 + att*0.25; }
      float k = max((dot(nn,l) + wrap)/(1.0+wrap), 0.0);
      light += lc*k*att;
      if(k > 0.0) shine += lc*att*spec*pow(max(dot(nn, normalize(l+v)),0.0), gloss);
    }
    if(m > 8.5 && m < 9.5) light += vec3(0.07,0.015,0.0)*(1.0 - max(dot(nn,v),0.0));
    float fres = pow(1.0 - max(dot(nn,v),0.0), 4.0);
    c = c*light + shine + fogCol*fres*(0.25 + spec);
  } else c *= 1.18;
  float grey = dot(c, vec3(0.3,0.59,0.11));
  c = mix(vec3(grey), c, 0.68 + 0.36*memory);
  float f = exp(-length(p)*fogDen*1.25);
  c = mix(fogCol, c, clamp(f,0.0,1.0));
  c += vec3(flash);
  gl_FragColor = vec4(c,1.0);
}";

        // Finition : ombres de contact, halo des lumières, courbe de film, grain.
        const string RealPostFS = @"#version 120
varying vec2 uv; uniform sampler2D colorTex; uniform sampler2D depthTex;
uniform vec2 texel; uniform float daze; uniform float time;
float w(vec2 q){ float d = texture2D(depthTex,q).r; float n=0.15, f=300.0; return (f+n-(2.0*d-1.0)*(f-n))/(2.0*n*f); }
float hash(vec2 q){ return fract(sin(dot(q, vec2(127.1,311.7)))*43758.5453); }
void main(){
  vec2 q = uv;
  q += vec2(sin(uv.y*9.0+time*2.0), cos(uv.x*7.0+time*1.7))*0.006*daze;
  vec3 c = texture2D(colorTex,q).rgb;
  if(daze > 0.01){
    vec2 o = vec2(0.012*daze*(1.0+0.5*sin(time*1.3)), 0.004*daze);
    c = (c + texture2D(colorTex,q+o).rgb + texture2D(colorTex,q-o).rgb + texture2D(colorTex,q+o.yx).rgb)/4.0;
  }
  float m = w(q), z = 1.0/m;
  float turn = hash(gl_FragCoord.xy)*6.283;
  float aspect = texel.y/texel.x;
  if(z < 45.0){
    float ao = 0.0, radius = clamp(0.3/z, 0.004, 0.07);
    for(int i=0;i<10;i++){
      float a = turn + float(i)*0.628;
      vec2 o = vec2(cos(a)/aspect, sin(a))*radius*(0.25 + 0.75*fract(float(i)*0.381+0.2));
      float a1 = w(q+o), a2 = w(q-o);
      float diff = ((a1+a2)*0.5 - m)*z*z;
      float reach = step(abs(1.0/a1 - z), 0.9)*step(abs(1.0/a2 - z), 0.9);
      ao += smoothstep(0.012, 0.16, diff)*reach;
    }
    c *= 1.0 - clamp(ao*0.13, 0.0, 0.55);
  }
  vec3 bloom = vec3(0.0);
  for(int i=0;i<24;i++){
    float a = turn + float(i)*2.39996;
    float r = sqrt((float(i)+0.5)/24.0)*0.06;
    vec3 s = texture2D(colorTex, q + vec2(cos(a)/aspect, sin(a))*r).rgb;
    bloom += max(s - 0.72, 0.0)*(1.0 - r*11.0);
  }
  c += bloom*0.16;
  c *= 1.14;
  c = c*(2.51*c*0.62 + 0.03*1.0)/(c*(2.43*c*0.62 + 0.59) + 0.14*0.9);
  vec2 v = uv - 0.5;
  c *= 1.0 - dot(v,v)*(0.65 + daze*1.6);
  c += (hash(gl_FragCoord.xy + fract(time)*91.0) - 0.5)*0.028;
  gl_FragColor = vec4(c,1.0);
}";

        const string SkyVS = @"#version 120
varying vec2 uv;
void main(){ uv = gl_MultiTexCoord0.xy; gl_Position = ftransform(); }";

        // Le décor 2D : brouillon (tremblé, flou, hachuré) quand memory=0, net quand memory=1.
        const string SkyFS = @"#version 120
varying vec2 uv; uniform sampler2D tex; uniform float memory; uniform float time; uniform float soft;
float hash(vec2 q){ return fract(sin(dot(q, vec2(127.1,311.7)))*43758.5453); }
float noise(vec2 q){ vec2 i=floor(q), f=fract(q); f=f*f*(3.0-2.0*f);
  return mix(mix(hash(i),hash(i+vec2(1,0)),f.x), mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x), f.y); }
void main(){
  float blur = (1.0 - memory)*soft;
  float frame = floor(time*5.0);
  vec2 q = uv*vec2(160.0,40.0);
  vec2 j = vec2(noise(q+frame*7.3)-0.5, noise(q+31.0+frame*3.1)-0.5) * blur * vec2(0.0024,0.009);
  vec3 c = vec3(0.0);
  for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++)
    c += texture2D(tex, uv + j + vec2(float(x)*0.0009, float(y)*0.0036)*blur*blur*1.5).rgb;
  c /= 25.0;
  float grey = dot(c, vec3(0.3,0.59,0.11));
  c = mix(vec3(grey)*vec3(0.9,0.92,1.05), c, 0.25 + 0.75*memory);
  vec3 poster = pow(floor(pow(c, vec3(0.6))*7.0+0.5)/7.0, vec3(1.0/0.6));
  c = mix(c, poster, blur*0.7);
  c *= 1.0 + blur*0.25;
  float hatch = step(0.68, fract((gl_FragCoord.x + gl_FragCoord.y + noise(gl_FragCoord.xy*0.05+frame)*9.0)/9.0));
  c *= 1.0 - hatch*blur*0.2;
  c += (hash(gl_FragCoord.xy+frame)-0.5)*0.09*blur;
  gl_FragColor = vec4(c,1.0);
}";

        const string PostVS = @"#version 120
varying vec2 uv;
void main(){ uv = gl_MultiTexCoord0.xy; gl_Position = gl_Vertex; }";

        // Contours à l'encre : la courbure de 1/z est nulle sur une surface plane.
        const string PostFS = @"#version 120
varying vec2 uv; uniform sampler2D colorTex; uniform sampler2D depthTex;
uniform vec2 texel; uniform float daze; uniform float time;
float w(vec2 q){ float d = texture2D(depthTex,q).r; float n=0.15, f=300.0; return (f+n-(2.0*d-1.0)*(f-n))/(2.0*n*f); }
void main(){
  vec2 q = uv;
  q += vec2(sin(uv.y*9.0+time*2.0), cos(uv.x*7.0+time*1.7))*0.006*daze;
  vec3 c = texture2D(colorTex,q).rgb;
  if(daze > 0.01){
    vec2 o = vec2(0.012*daze*(1.0+0.5*sin(time*1.3)), 0.004*daze);
    c = (c + texture2D(colorTex,q+o).rgb + texture2D(colorTex,q-o).rgb + texture2D(colorTex,q+o.yx).rgb)/4.0;
  }
  vec2 t = texel;
  float m = w(q), l = w(q-vec2(t.x,0)), r = w(q+vec2(t.x,0)), u = w(q+vec2(0,t.y)), d = w(q-vec2(0,t.y));
  float big = max(m, max(max(l,r),max(u,d)));
  float e = (abs(l+r-2.0*m) + abs(u+d-2.0*m)) / big;
  float ink = smoothstep(0.012, 0.035, e) * (1.0 - daze*0.7);
  if(big < 0.012) ink = 0.0;
  ink *= mix(0.3, 1.0, smoothstep(0.02, 0.14, big));
  c = mix(c, vec3(0.02,0.015,0.05), ink*0.92);
  vec2 v = uv - 0.5;
  c *= 1.0 - dot(v,v)*(0.75 + daze*1.6);
  gl_FragColor = vec4(c,1.0);
}";

#if !GODOT
        public static void Init()
        {
            Shapes.Init();
            cel = GL.Program(CelVS, CelFS);
            sky = GL.Program(SkyVS, SkyFS);
            post = GL.Program(PostVS, PostFS);
            real = GL.Program(RealVS, RealFS);
            realPost = GL.Program(PostVS, RealPostFS);
        }

#endif

        public static void Resize(int w, int h)
        {
            W = Math.Max(1, w); H = Math.Max(1, h);
            Scale = Math.Min(W / VW, H / VH);
            OffX = (W - VW * Scale) / 2; OffY = (H - VH * Scale) / 2;
        }

#if !GODOT
        static void EnsureFbo()
        {
            if (fbo != 0 && fbW == W && fbH == H) return;
            if (fbo != 0)
            {
                GL.DeleteFramebuffers(1, ref fbo);
                GL.glDeleteTextures(1, ref fboColor);
                GL.glDeleteTextures(1, ref fboDepth);
            }
            fbW = W; fbH = H;
            fboColor = Target(GL.RGBA8, GL.BGRA, GL.UBYTE);
            fboDepth = Target(GL.DEPTH24, GL.DEPTH_COMPONENT, GL.UINT);
            GL.GenFramebuffers(1, out fbo);
            GL.BindFramebuffer(GL.FRAMEBUFFER, fbo);
            GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.COLOR_ATT0, GL.TEXTURE_2D, fboColor, 0);
            GL.FramebufferTexture2D(GL.FRAMEBUFFER, GL.DEPTH_ATT, GL.TEXTURE_2D, fboDepth, 0);
            if (GL.CheckFramebufferStatus(GL.FRAMEBUFFER) != GL.FB_COMPLETE) throw new Exception("Tampon de rendu refusé par la carte graphique.");
            GL.BindFramebuffer(GL.FRAMEBUFFER, 0);
        }

        static uint Target(int ifmt, int fmt, int type)
        {
            uint id;
            GL.glGenTextures(1, out id);
            GL.glBindTexture(GL.TEXTURE_2D, id);
            GL.glTexImage2D(GL.TEXTURE_2D, 0, ifmt, W, H, 0, fmt, type, IntPtr.Zero);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.TEX_MIN, GL.LINEAR);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.TEX_MAG, GL.LINEAR);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.WRAP_S, GL.CLAMP_TO_EDGE);
            GL.glTexParameteri(GL.TEXTURE_2D, GL.WRAP_T, GL.CLAMP_TO_EDGE);
            return id;
        }

        static void U(uint p, string name, float v) { GL.Uniform1f(GL.GetUniformLocation(p, name), v); }

        // ------------------------------------------------------------ scène 3D

        public static void Draw3D(Scene s, Camera cam, float memory, float time, float daze, float flash)
        {
            EnsureFbo();
            GL.BindFramebuffer(GL.FRAMEBUFFER, fbo);
            GL.glViewport(0, 0, W, H);
            GL.glClearColor(s.Fog.R, s.Fog.G, s.Fog.B, 1);
            GL.glDepthMask(true);
            GL.glClear(GL.COLOR_BUFFER_BIT | GL.DEPTH_BUFFER_BIT);
            GL.glEnable(GL.DEPTH_TEST);
            GL.glEnable(GL.NORMALIZE);
            GL.glDisable(GL.BLEND);
            GL.glDisable(GL.TEXTURE_2D);

            double n = 0.15, f = 300, top = n * Math.Tan(cam.Fov * Math.PI / 360), right = top * W / H;
            GL.glMatrixMode(GL.PROJECTION); GL.glLoadIdentity();
            GL.glFrustum(-right, right, -top, top, n, f);
            GL.glMatrixMode(GL.MODELVIEW); GL.glLoadIdentity();
            GL.glRotatef(-cam.Pitch, 1, 0, 0);
            GL.glRotatef(cam.Roll, 0, 0, 1);
            GL.glRotatef(cam.Yaw, 0, 1, 0);

            // décor 2D peint, à l'infini
            GL.glDepthMask(false);
            GL.UseProgram(sky);
            GL.ActiveTexture(GL.TEXTURE0);
            GL.glBindTexture(GL.TEXTURE_2D, s.Backdrop.Id);
            GL.Uniform1i(GL.GetUniformLocation(sky, "tex"), 0);
            U(sky, "memory", memory);
            U(sky, "soft", Realistic ? 0.6f : 1f);
            U(sky, "time", time);
            const int seg = 64;
            GL.glBegin(GL.TRIANGLE_STRIP);
            for (int i = 0; i <= seg; i++)
            {
                double a = i * Math.PI * 2 / seg;
                float x = (float)Math.Sin(a) * 100, z = -(float)Math.Cos(a) * 100;
                GL.glTexCoord2f((float)i / seg, 0); GL.glVertex3f(x, 102, z);
                GL.glTexCoord2f((float)i / seg, 1); GL.glVertex3f(x, -55, z);
            }
            GL.glEnd();
            GL.glDepthMask(true);

            GL.glTranslatef(-cam.X, -cam.Y, -cam.Z);

            // lumières : la lune (directionnelle) puis les 7 lampes les plus proches
            var lamps = new List<Lamp>(s.Lamps);
            lamps.Sort((a, b) => a.Dist2(cam).CompareTo(b.Dist2(cam)));
            SetLight(0, new float[] { -0.4f, 0.8f, 0.3f, 0 }, s.Moon, 0);
            for (int i = 1; i < 8; i++)
            {
                if (i - 1 < lamps.Count)
                {
                    var l = lamps[i - 1];
                    SetLight(i, new float[] { l.X, l.Y, l.Z, 1 }, l.C, l.Range);
                }
                else SetLight(i, new float[] { 0, 1, 0, 0 }, new Col(0), 0);
            }

            uint world = Realistic ? real : cel;
            GL.UseProgram(world);
            GL.Uniform3f(GL.GetUniformLocation(world, "ambient"), s.Ambient.R, s.Ambient.G, s.Ambient.B);
            GL.Uniform3f(GL.GetUniformLocation(world, "fogCol"), s.Fog.R, s.Fog.G, s.Fog.B);
            U(world, "fogDen", s.FogDensity);
            U(world, "memory", memory);
            U(world, "flash", flash);
            Material(0);
            if (Realistic)
            {
                var mv = new float[16];
                GL.glGetFloatv(0x0BA6, mv);
                GL.Uniform3f(GL.GetUniformLocation(real, "vx"), mv[0], mv[1], mv[2]);
                GL.Uniform3f(GL.GetUniformLocation(real, "vy"), mv[4], mv[5], mv[6]);
                GL.Uniform3f(GL.GetUniformLocation(real, "vz"), mv[8], mv[9], mv[10]);
                GL.Uniform3f(GL.GetUniformLocation(real, "camPos"), cam.X, cam.Y, cam.Z);
                U(real, "time", time);
                U(real, "floorMat", s.FloorMaterial);
            }
            s.DrawWorld(time);
            Material(0);

            // textes dans le monde (panneaux, indices)
            GL.UseProgram(0);
            GL.glEnable(GL.TEXTURE_2D);
            GL.glEnable(GL.BLEND);
            GL.glBlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
            GL.glEnable(GL.ALPHA_TEST);
            GL.glDepthMask(false);
            foreach (var sg in s.Signs) if (sg.Visible == null || sg.Visible()) DrawSign(sg);
            GL.glDisable(GL.ALPHA_TEST);
            if (s.Overlay != null) { GL.glDisable(GL.TEXTURE_2D); s.Overlay(time); }
            if (s.Effects != null)
            {
                GL.glDisable(GL.TEXTURE_2D);
                GL.glBlendFunc(GL.SRC_ALPHA, GL.ONE);
                s.Effects(time);
                GL.glBlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
            }
            GL.glDepthMask(true);

            if (FirstPerson)
            {
                GL.glDisable(GL.BLEND);
                GL.glDisable(GL.TEXTURE_2D);
                WorldProgram = world;
                GL.glPushMatrix();
                GL.glLoadIdentity();
                if (Hands.Inspecting != null)
                {
                    // le monde s'assombrit derrière l'objet, qui reçoit sa propre lumière
                    GL.UseProgram(0);
                    GL.glDisable(GL.DEPTH_TEST);
                    GL.glEnable(GL.BLEND);
                    GL.glBlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
                    GL.glMatrixMode(GL.PROJECTION); GL.glPushMatrix(); GL.glLoadIdentity();
                    GL.glColor4f(0.02f, 0.015f, 0.06f, 0.72f);
                    GL.glBegin(GL.QUADS); GL.glVertex2f(-1, -1); GL.glVertex2f(1, -1); GL.glVertex2f(1, 1); GL.glVertex2f(-1, 1); GL.glEnd();
                    GL.glPopMatrix(); GL.glMatrixMode(GL.MODELVIEW);
                    GL.glDisable(GL.BLEND);
                    GL.glEnable(GL.DEPTH_TEST);
                    SetLight(7, new float[] { 0.3f, 0.35f, 0.15f, 1 }, new Col(0x706254), 2.2f);
                }
                GL.UseProgram(world);
                GL.glDepthRange(0, 0.02);
                Hands.Draw(time);
                GL.glDepthRange(0, 1);
                GL.glPopMatrix();
                Material(0);
            }

            // passe finale
            GL.BindFramebuffer(GL.FRAMEBUFFER, Program.OutputFbo);
            GL.glViewport(0, 0, W, H);
            GL.glDisable(GL.DEPTH_TEST);
            GL.glDisable(GL.BLEND);
            uint finish = Realistic ? realPost : post;
            GL.UseProgram(finish);
            GL.ActiveTexture(GL.TEXTURE0 + 1);
            GL.glBindTexture(GL.TEXTURE_2D, fboDepth);
            GL.ActiveTexture(GL.TEXTURE0);
            GL.glBindTexture(GL.TEXTURE_2D, fboColor);
            GL.Uniform1i(GL.GetUniformLocation(finish, "colorTex"), 0);
            GL.Uniform1i(GL.GetUniformLocation(finish, "depthTex"), 1);
            float th = Math.Max(1f, H / 700f);
            GL.Uniform2f(GL.GetUniformLocation(finish, "texel"), th / W, th / H);
            U(finish, "daze", daze);
            U(finish, "time", time);
            GL.glBegin(GL.QUADS);
            GL.glTexCoord2f(0, 0); GL.glVertex2f(-1, -1);
            GL.glTexCoord2f(1, 0); GL.glVertex2f(1, -1);
            GL.glTexCoord2f(1, 1); GL.glVertex2f(1, 1);
            GL.glTexCoord2f(0, 1); GL.glVertex2f(-1, 1);
            GL.glEnd();
            GL.UseProgram(0);
        }

        static void SetLight(int i, float[] pos, Col c, float range)
        {
            GL.glLightfv(GL.LIGHT0 + i, GL.POSITION, pos);
            GL.glLightfv(GL.LIGHT0 + i, GL.DIFFUSE, new float[] { c.R, c.G, c.B, 1 });
            GL.glLightfv(GL.LIGHT0 + i, GL.SPECULAR, new float[] { range, 0, 0, 1 });
        }

        static void DrawSign(Sign s)
        {
            var t = Text(s.Text(), 44, s.Ink, FontStyle.Bold, "Segoe UI", 0);
            float w = s.Width, h = w * t.H / t.W;
            if (h > s.MaxHeight) { h = s.MaxHeight; w = h * t.W / t.H; }
            GL.glPushMatrix();
            GL.glTranslatef(s.X, s.Y, s.Z);
            GL.glRotatef(s.Yaw, 0, 1, 0);
            if (s.Flat) GL.glRotatef(-90, 1, 0, 0);
            GL.glBindTexture(GL.TEXTURE_2D, t.Id);
            GL.glColor4f(1, 1, 1, 1);
            GL.glBegin(GL.QUADS);
            GL.glTexCoord2f(0, 0); GL.glVertex3f(-w / 2, h / 2, 0);
            GL.glTexCoord2f(0, 1); GL.glVertex3f(-w / 2, -h / 2, 0);
            GL.glTexCoord2f(1, 1); GL.glVertex3f(w / 2, -h / 2, 0);
            GL.glTexCoord2f(1, 0); GL.glVertex3f(w / 2, h / 2, 0);
            GL.glEnd();
            GL.glPopMatrix();
        }

#endif

        // ------------------------------------------------------------ formes 3D

        public static void Color(Col c) { GL.glColor4f(c.R, c.G, c.B, c.A); }
        public static Col Glow(int rgb) { return new Col(rgb, 0.5f); } // alpha < 1 : la forme éclaire d'elle-même

        public static void Box(float x, float y, float z, float sx, float sy, float sz, Col c, float rotY = 0)
        {
            GL.glPushMatrix();
            GL.glTranslatef(x, y, z);
            if (rotY != 0) GL.glRotatef(rotY, 0, 1, 0);
            float a = sx / 2, b = sy / 2, d = sz / 2;
            Color(c);
            GL.glBegin(GL.QUADS);
            Face(0, 0, 1, -a, -b, d, a, -b, d, a, b, d, -a, b, d);
            Face(0, 0, -1, a, -b, -d, -a, -b, -d, -a, b, -d, a, b, -d);
            Face(1, 0, 0, a, -b, d, a, -b, -d, a, b, -d, a, b, d);
            Face(-1, 0, 0, -a, -b, -d, -a, -b, d, -a, b, d, -a, b, -d);
            Face(0, 1, 0, -a, b, d, a, b, d, a, b, -d, -a, b, -d);
            Face(0, -1, 0, -a, -b, -d, a, -b, -d, a, -b, d, -a, -b, d);
            GL.glEnd();
            GL.glPopMatrix();
        }

        static void Face(float nx, float ny, float nz, float ax, float ay, float az, float bx, float by, float bz,
            float cx, float cy, float cz, float dx, float dy, float dz)
        {
            GL.glNormal3f(nx, ny, nz);
            GL.glVertex3f(ax, ay, az); GL.glVertex3f(bx, by, bz); GL.glVertex3f(cx, cy, cz); GL.glVertex3f(dx, dy, dz);
        }

        // cylindre ou cône tronqué posé sur sa base
        public static void Cyl(float x, float y, float z, float r0, float r1, float h, Col c, int seg = 14)
        {
            Color(c);
            if (seg >= 9) seg = Math.Max(24, seg * 2);
            float slope = (r0 - r1) / Math.Max(h, 0.001f);
            GL.glBegin(GL.TRIANGLE_STRIP);
            for (int i = 0; i <= seg; i++)
            {
                double a = i * Math.PI * 2 / seg;
                float co = (float)Math.Cos(a), si = (float)Math.Sin(a);
                GL.glNormal3f(co, slope, si);
                GL.glVertex3f(x + co * r1, y + h, z + si * r1);
                GL.glVertex3f(x + co * r0, y, z + si * r0);
            }
            GL.glEnd();
            Disc(x, y + h, z, r1, 1, seg);
            Disc(x, y, z, r0, -1, seg);
        }

        static void Disc(float x, float y, float z, float r, float ny, int seg)
        {
            if (r <= 0.001f) return;
            GL.glBegin(GL.TRIANGLE_FAN);
            GL.glNormal3f(0, ny, 0);
            GL.glVertex3f(x, y, z);
            for (int i = 0; i <= seg; i++)
            {
                double a = i * Math.PI * 2 / seg;
                GL.glVertex3f(x + (float)Math.Cos(a) * r, y, z + (float)Math.Sin(a) * r);
            }
            GL.glEnd();
        }

        public static void Sphere(float x, float y, float z, float rx, float ry, float rz, Col c, int seg = 14)
        {
            Color(c);
            seg = Math.Max(20, seg);
            int rings = Math.Max(5, seg * 2 / 3);
            for (int j = 0; j < rings; j++)
            {
                double p0 = -Math.PI / 2 + Math.PI * j / rings, p1 = -Math.PI / 2 + Math.PI * (j + 1) / rings;
                GL.glBegin(GL.TRIANGLE_STRIP);
                for (int i = 0; i <= seg; i++)
                {
                    double a = i * Math.PI * 2 / seg;
                    foreach (double p in new[] { p1, p0 })
                    {
                        float nx = (float)(Math.Cos(p) * Math.Cos(a)), ny = (float)Math.Sin(p), nz = (float)(Math.Cos(p) * Math.Sin(a));
                        GL.glNormal3f(nx / rx, ny / ry, nz / rz);
                        GL.glVertex3f(x + nx * rx, y + ny * ry, z + nz * rz);
                    }
                }
                GL.glEnd();
            }
        }

        public static void Floor(float x0, float z0, float x1, float z1, float y, Col c)
        {
            Color(c);
            GL.glBegin(GL.QUADS);
            GL.glNormal3f(0, 1, 0);
            GL.glVertex3f(x0, y, z0); GL.glVertex3f(x0, y, z1); GL.glVertex3f(x1, y, z1); GL.glVertex3f(x1, y, z0);
            GL.glEnd();
        }

        // ------------------------------------------------------------ interface 2D

        public static void Begin2D()
        {
            GL.UseProgram(0);
            GL.glViewport(0, 0, W, H);
            GL.glDisable(GL.DEPTH_TEST);
            GL.glEnable(GL.BLEND);
            GL.glBlendFunc(GL.SRC_ALPHA, GL.ONE_MINUS_SRC_ALPHA);
            GL.glDisable(GL.TEXTURE_2D);
            GL.glMatrixMode(GL.PROJECTION); GL.glLoadIdentity();
            GL.glOrtho(-OffX / Scale, (W - OffX) / Scale, (H - OffY) / Scale, -OffY / Scale, -1, 1);
            GL.glMatrixMode(GL.MODELVIEW); GL.glLoadIdentity();
        }

        public static void Rect(float x, float y, float w, float h, Col c)
        {
            Grad(x, y, w, h, c, c, c, c);
        }

        // dégradé à quatre coins (haut-gauche, haut-droit, bas-droit, bas-gauche)
        public static void Grad(float x, float y, float w, float h, Col a, Col b, Col c, Col d)
        {
            GL.glDisable(GL.TEXTURE_2D);
            GL.glBegin(GL.QUADS);
            Color(a); GL.glVertex2f(x, y);
            Color(b); GL.glVertex2f(x + w, y);
            Color(c); GL.glVertex2f(x + w, y + h);
            Color(d); GL.glVertex2f(x, y + h);
            GL.glEnd();
        }

        public static void Full(Col c) { Rect(-OffX / Scale, -OffY / Scale, W / Scale, H / Scale, c); }

        public static void Circle(float x, float y, float r, Col c)
        {
            GL.glDisable(GL.TEXTURE_2D);
            Color(c);
            GL.glBegin(GL.TRIANGLE_FAN);
            GL.glVertex2f(x, y);
            for (int i = 0; i <= 32; i++)
            {
                double a = i * Math.PI / 16;
                GL.glVertex2f(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r);
            }
            GL.glEnd();
        }

        public static void Line(float x0, float y0, float x1, float y1, float thick, Col c)
        {
            float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy);
            if (l < 0.001f) return;
            float nx = -dy / l * thick / 2, ny = dx / l * thick / 2;
            GL.glDisable(GL.TEXTURE_2D);
            Color(c);
            GL.glBegin(GL.QUADS);
            GL.glVertex2f(x0 + nx, y0 + ny); GL.glVertex2f(x1 + nx, y1 + ny);
            GL.glVertex2f(x1 - nx, y1 - ny); GL.glVertex2f(x0 - nx, y0 - ny);
            GL.glEnd();
        }

        public static void Image(Tex t, float x, float y, float w, float h, float alpha = 1)
        {
            GL.glEnable(GL.TEXTURE_2D);
            GL.glBindTexture(GL.TEXTURE_2D, t.Id);
            GL.glColor4f(1, 1, 1, alpha);
            GL.glBegin(GL.QUADS);
            GL.glTexCoord2f(0, 0); GL.glVertex2f(x, y);
            GL.glTexCoord2f(1, 0); GL.glVertex2f(x + w, y);
            GL.glTexCoord2f(1, 1); GL.glVertex2f(x + w, y + h);
            GL.glTexCoord2f(0, 1); GL.glVertex2f(x, y + h);
            GL.glEnd();
            GL.glDisable(GL.TEXTURE_2D);
        }

        static readonly Dictionary<string, Tex> cache = new Dictionary<string, Tex>();

        static Tex Text(string s, int px, Col color, FontStyle style, string font, int wrap)
        {
            string key = px + "|" + (int)style + "|" + font + "|" + wrap + "|" + color.ToColor().ToArgb() + "|" + s;
            Tex t;
            if (cache.TryGetValue(key, out t)) return t;
            if (cache.Count > 700) { foreach (var v in cache.Values) v.Free(); cache.Clear(); }
            using (var f = new Font(font, px, style, GraphicsUnit.Pixel))
            {
                SizeF size;
                var fmt = new StringFormat();
                fmt.Alignment = wrap > 0 ? StringAlignment.Near : StringAlignment.Center;
                using (var probe = new Bitmap(1, 1))
                using (var g = Graphics.FromImage(probe))
                    size = g.MeasureString(s.Length == 0 ? " " : s, f, wrap > 0 ? wrap : 4000, fmt);
                using (var bmp = new Bitmap((int)Math.Ceiling(size.Width) + 6, (int)Math.Ceiling(size.Height) + 4, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    using (var br = new SolidBrush(color.ToColor()))
                    {
                        // fond transparent de la même teinte pour éviter un liseré sombre
                        g.Clear(System.Drawing.Color.FromArgb(0, color.ToColor()));
                        g.TextRenderingHint = TextRenderingHint.AntiAlias;
                        g.DrawString(s, f, br, new RectangleF(3, 2, size.Width + 1, size.Height + 1), fmt);
                    }
                    t = new Tex(bmp);
                }
            }
            cache[key] = t;
            return t;
        }

        // align : 0 = gauche, 0.5 = centré, 1 = droite
        public static float Print(string s, float x, float y, int px, Col c, float align = 0, int wrap = 0,
            string font = "Segoe UI", FontStyle style = FontStyle.Regular)
        {
            var t = Text(Gender.T(s), px, c.Alpha(1), style, font, wrap);
            Image(t, x - t.W * align, y, t.W, t.H, c.A);
            return t.H;
        }

        public static float TextWidth(string s, int px, string font = "Segoe UI", FontStyle style = FontStyle.Regular)
        {
            return Text(Gender.T(s), px, new Col(0xffffff), style, font, 0).W;
        }

#if !GODOT
        public static Bitmap Frame()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppRgb);
            var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            GL.glReadPixels(0, 0, W, H, GL.BGRA, GL.UBYTE, d.Scan0);
            bmp.UnlockBits(d);
            bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
            return bmp;
        }

        public static Bitmap Capture()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var d = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            GL.glReadPixels(0, 0, W, H, GL.BGRA, GL.UBYTE, d.Scan0);
            bmp.UnlockBits(d);
            bmp.RotateFlip(RotateFlipType.RotateNoneFlipY);
            var solid = new Bitmap(W, H, PixelFormat.Format24bppRgb);
            using (var g = Graphics.FromImage(solid))
            {
                g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                var ia = new ImageAttributes();
                var m = new ColorMatrix(); m.Matrix33 = 0; m.Matrix43 = 1;
                ia.SetColorMatrix(m);
                g.DrawImage(bmp, new Rectangle(0, 0, W, H), 0, 0, W, H, GraphicsUnit.Pixel, ia);
            }
            bmp.Dispose();
            return solid;
        }
#endif
    }
}
