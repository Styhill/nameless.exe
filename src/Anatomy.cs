// Anatomie : une main et un bras faits d'os enchaînés. Chaque segment part exactement
// de l'articulation où finit le précédent : rien ne peut se décaler ni se détacher.
using System;

namespace Nameless
{
    struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator *(V3 a, float k) { return new V3(a.X * k, a.Y * k, a.Z * k); }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public V3 Unit { get { float l = Length; return l < 1e-6f ? new V3(0, 0, 0) : this * (1 / l); } }
        public static float Dot(V3 a, V3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public static V3 Mix(V3 a, V3 b, float k) { return a + (b - a) * k; }
    }

    static class Anatomy
    {
        static void Rod(V3 a, V3 b, float r0, float r1, Col c, int seg) { Shapes.Rod(a.X, a.Y, a.Z, b.X, b.Y, b.Z, r0, r1, c, seg); }
        static void Joint(V3 p, float r, Col c, int seg) { Shapes.Ball(p.X, p.Y, p.Z, r, c, seg); }
        static void Bone(V3 a, V3 b, float r0, float r1, Col c, int seg) { Joint(a, r0, c, seg); Rod(a, b, r0, r1, c, seg); Joint(b, r1, c, seg); }

        // index, majeur, annulaire, auriculaire : écart, place de la jointure, trois phalanges
        static readonly float[] across = { 0.0265f, 0.0085f, -0.0095f, -0.0270f };
        static readonly float[] knuckle = { 0.093f, 0.096f, 0.091f, 0.082f };
        static readonly float[][] bones = {
            new[] { 0.040f, 0.024f, 0.020f }, new[] { 0.045f, 0.028f, 0.022f },
            new[] { 0.042f, 0.026f, 0.021f }, new[] { 0.032f, 0.020f, 0.019f } };
        static readonly float[] girth = { 0.0100f, 0.0103f, 0.0097f, 0.0086f };
        static readonly float[] bend = { 0.82f, 1f, 1.1f, 1.18f }; // au repos, l'auriculaire se replie plus que l'index

        // wrist : le poignet. along : vers les doigts. back : vers le dos de la main. curl : 0 ouverte, 1 fermée.
        // ripple : flexion en plus pour chaque doigt ; thumbTo : le point où la pulpe du pouce doit se poser
        public static void Hand(V3 wrist, V3 along, V3 back, bool right, float curl, Col skin, Col nail, bool thumb, float[] ripple = null, V3[] thumbPath = null)
        {
            V3 f = along.Unit, u = (back - f * V3.Dot(back, f)).Unit;
            V3 r = right ? V3.Cross(u, f) : V3.Cross(f, u); // côté du pouce
            curl = Math.Max(0, Math.Min(1, curl));

            Joint(wrist, 0.026f, skin, 14);
            Bone(wrist + r * 0.015f + f * 0.014f, wrist - r * 0.017f + f * 0.014f, 0.019f, 0.018f, skin, 14); // le talon de la main

            for (int i = 0; i < 4; i++)
            {
                V3 mcp = wrist + f * knuckle[i] + r * across[i];
                Rod(wrist + r * (across[i] * 0.55f) + f * 0.012f, mcp, 0.0165f, girth[i] * 1.18f, skin, 12);   // métacarpe
                float c = Math.Max(0, Math.Min(1.05f, curl * bend[i] + (ripple == null ? 0 : ripple[i]))), g = girth[i];
                float angle = 0;
                V3 from = mcp;
                float[] flex = { 1.22f, 1.57f, 0.96f };     // flexion maximale de chaque articulation
                V3 fan = r * (across[i] * 1.6f * (1 - curl)); // les doigts s'écartent un peu quand la main s'ouvre
                V3 d = f, n = u;
                for (int j = 0; j < 3; j++)
                {
                    angle += c * flex[j];
                    d = (f * (float)Math.Cos(angle) - u * (float)Math.Sin(angle) + fan).Unit;
                    n = u * (float)Math.Cos(angle) + f * (float)Math.Sin(angle);
                    V3 to = from + d * bones[i][j];
                    Bone(from, to, g, g * 0.88f, skin, 10);
                    from = to; g *= 0.88f;
                }
                Rod(from - d * 0.012f + n * (g * 0.72f), from - d * 0.001f + n * (g * 0.66f), g * 0.62f, g * 0.5f, nail, 8);
            }

            if (!thumb) return;
            V3 cmc = wrist + f * 0.022f + r * 0.022f - u * 0.004f;
            V3 d1 = (f * 0.7f + r * 0.66f - u * 0.22f).Unit;
            V3 d2 = (f * 0.86f + r * (0.36f - 0.6f * curl) - u * (0.2f + 0.38f * curl)).Unit;
            V3 d3 = (f * 0.9f + r * (0.18f - 0.75f * curl) - u * (0.14f + 0.55f * curl)).Unit;
            V3 a = cmc + d1 * 0.046f, b = a + d2 * 0.032f, tip = b + d3 * 0.026f;
            if (thumbPath != null)
            {
                a = thumbPath[0]; b = thumbPath[1]; tip = thumbPath[2];
                d3 = (tip - b).Unit;
            }
            Bone(cmc, a, 0.0178f, 0.0128f, skin, 12);   // l'éminence du pouce
            Bone(a, b, 0.0124f, 0.0106f, skin, 10);
            Bone(b, tip, 0.0106f, 0.0086f, skin, 10);
            V3 side = (u * 0.65f + r * 0.76f).Unit;
            Rod(tip - d3 * 0.013f + side * 0.0064f, tip - d3 * 0.001f + side * 0.0056f, 0.0055f, 0.0044f, nail, 8);
        }

        // deux os de longueurs fixes entre l'épaule et le poignet ; pole indique de quel côté plie le coude
        public static V3 Elbow(ref V3 shoulder, V3 wrist, V3 pole, float upper, float fore)
        {
            V3 to = wrist - shoulder;
            float reach = (upper + fore) * 0.985f, d = to.Length;
            if (d > reach) { shoulder = wrist - to.Unit * reach; to = wrist - shoulder; d = reach; } // le buste s'avance
            d = Math.Max(d, Math.Abs(upper - fore) + 0.02f);
            V3 dir = to.Unit;
            float a = (upper * upper - fore * fore + d * d) / (2 * d);
            float h = (float)Math.Sqrt(Math.Max(0, upper * upper - a * a));
            V3 side = (pole - dir * V3.Dot(pole, dir)).Unit;
            return shoulder + dir * a + side * h;
        }
    }
}
