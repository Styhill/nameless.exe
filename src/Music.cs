// Compositeur : chaque chapitre a sa tonalité, et chaque moment son arrangement.
using System;
using System.Collections.Generic;

namespace Nameless
{
    static class Music
    {
        enum Inst { Piano, Boite, Flute, Cordes, Pince, Orgue }

        class Score
        {
            public int Root; public float Bpm; public string Chords; public int Seed;
            public float Pad = 0.03f, Bass, Arp, Melody = 0.1f, Density = 0.4f, Heart, Tick, Brush;
            public Inst Lead = Inst.Piano, Second = Inst.Pince;
            public int Octave;
        }

        static Score S(int root, float bpm, string chords, int seed) { return new Score { Root = root, Bpm = bpm, Chords = chords, Seed = seed }; }

        static readonly Dictionary<string, Score> book = new Dictionary<string, Score>
        {
            { "menu",            With(S(57, 72, "i VI III VII i VI iv V", 3), x => { x.Arp = 0.045f; x.Lead = Inst.Piano; x.Density = 0.45f; }) },
            // prologue
            { "route",           With(S(52, 84, "i i VI VII", 11), x => { x.Bass = 0.09f; x.Arp = 0.035f; x.Melody = 0.07f; x.Density = 0.25f; x.Lead = Inst.Cordes; x.Brush = 0.05f; }) },
            { "crash",           With(S(48, 48, "i bII i bII", 5), x => { x.Pad = 0.045f; x.Heart = 0.35f; x.Melody = 0.06f; x.Density = 0.14f; x.Lead = Inst.Boite; x.Octave = 1; }) },
            { "urgence",         With(S(50, 132, "i i bII i", 8), x => { x.Bass = 0.13f; x.Arp = 0.065f; x.Heart = 0.22f; x.Tick = 0.05f; x.Melody = 0; x.Second = Inst.Cordes; }) },
            // chapitre I : l'hôpital, froid et suspendu (mineur, boîte à musique)
            { "hop_calme",       With(S(57, 56, "i iv i v VI iv i i", 21), x => { x.Lead = Inst.Boite; x.Density = 0.24f; x.Octave = 1; }) },
            { "hop_rencontre",   With(S(57, 92, "i VII VI V", 22), x => { x.Lead = Inst.Flute; x.Arp = 0.05f; x.Bass = 0.06f; x.Density = 0.5f; }) },
            { "hop_enigme",      With(S(57, 100, "i bII i V", 23), x => { x.Tick = 0.09f; x.Bass = 0.07f; x.Arp = 0.04f; x.Melody = 0.06f; x.Density = 0.3f; x.Lead = Inst.Boite; }) },
            // chapitre II : la gare, valse du temps
            { "gare_calme",      With(S(50, 66, "i VI iv V i III iv V", 31), x => { x.Lead = Inst.Orgue; x.Arp = 0.035f; x.Density = 0.3f; x.Tick = 0.025f; }) },
            { "gare_rencontre",  With(S(50, 108, "i iv V i VI iv V V", 32), x => { x.Lead = Inst.Piano; x.Second = Inst.Orgue; x.Arp = 0.05f; x.Bass = 0.08f; x.Brush = 0.05f; x.Density = 0.6f; }) },
            { "gare_enigme",     With(S(50, 120, "i i iv V", 33), x => { x.Tick = 0.12f; x.Arp = 0.05f; x.Bass = 0.07f; x.Melody = 0.05f; x.Lead = Inst.Pince; x.Density = 0.3f; }) },
            // chapitre III : le port, large comme la mer (majeur)
            { "port_calme",      With(S(55, 60, "I vi IV V I iii IV V", 41), x => { x.Lead = Inst.Flute; x.Pad = 0.042f; x.Density = 0.3f; }) },
            { "port_rencontre",  With(S(55, 96, "I V vi IV", 42), x => { x.Lead = Inst.Orgue; x.Second = Inst.Pince; x.Arp = 0.055f; x.Bass = 0.08f; x.Brush = 0.06f; x.Density = 0.62f; }) },
            { "port_enigme",     With(S(55, 76, "vi IV I V", 43), x => { x.Lead = Inst.Boite; x.Arp = 0.035f; x.Melody = 0.06f; x.Density = 0.22f; x.Tick = 0.03f; }) },
            // chapitre IV : la maison, la berceuse
            { "maison_calme",    With(S(60, 58, "I V vi IV I IV V I", 51), x => { x.Lead = Inst.Boite; x.Arp = 0.03f; x.Density = 0.38f; }) },
            { "maison_rencontre",With(S(60, 70, "I iii vi IV I V IV I", 52), x => { x.Lead = Inst.Piano; x.Second = Inst.Cordes; x.Arp = 0.045f; x.Bass = 0.05f; x.Density = 0.45f; }) },
            { "maison_enigme",   With(S(60, 80, "vi iii IV V", 53), x => { x.Lead = Inst.Boite; x.Arp = 0.04f; x.Tick = 0.04f; x.Density = 0.3f; }) },
            // les nouveaux chapitres
            { "ecole_calme",       With(S(62, 72, "I vi ii V I IV ii V", 71), x => { x.Lead = Inst.Boite; x.Second = Inst.Pince; x.Arp = 0.03f; x.Density = 0.36f; }) },
            { "ecole_rencontre",   With(S(62, 112, "I IV V I", 72), x => { x.Lead = Inst.Pince; x.Arp = 0.05f; x.Bass = 0.07f; x.Brush = 0.04f; x.Density = 0.6f; }) },
            { "ecole_enigme",      With(S(62, 96, "ii V I vi", 73), x => { x.Lead = Inst.Boite; x.Tick = 0.08f; x.Melody = 0.07f; x.Density = 0.3f; x.Arp = 0.03f; }) },
            { "chambre_calme",     With(S(53, 54, "i III VII iv i VI iv v", 74), x => { x.Lead = Inst.Piano; x.Density = 0.3f; x.Pad = 0.022f; }) },
            { "chambre_rencontre", With(S(53, 100, "i iv VII III", 75), x => { x.Lead = Inst.Pince; x.Second = Inst.Piano; x.Arp = 0.05f; x.Bass = 0.09f; x.Brush = 0.07f; x.Density = 0.5f; }) },
            { "chambre_enigme",    With(S(53, 88, "i i VI v", 76), x => { x.Lead = Inst.Piano; x.Tick = 0.06f; x.Bass = 0.07f; x.Melody = 0.07f; x.Density = 0.26f; }) },
            { "galerie_calme",     With(S(58, 50, "I iii IV ii I vi IV V", 77), x => { x.Lead = Inst.Cordes; x.Density = 0.2f; x.Pad = 0.045f; x.Melody = 0.07f; }) },
            { "galerie_rencontre", With(S(58, 90, "ii V I vi", 78), x => { x.Lead = Inst.Piano; x.Second = Inst.Cordes; x.Arp = 0.05f; x.Bass = 0.07f; x.Density = 0.55f; }) },
            { "galerie_enigme",    With(S(58, 104, "vi IV I V", 79), x => { x.Lead = Inst.Pince; x.Arp = 0.05f; x.Tick = 0.05f; x.Melody = 0.06f; x.Density = 0.3f; }) },
            { "cafe_calme",        With(S(51, 68, "ii V I vi ii V iii vi", 80), x => { x.Lead = Inst.Orgue; x.Bass = 0.1f; x.Brush = 0.09f; x.Density = 0.34f; x.Melody = 0.07f; }) },
            { "cafe_rencontre",    With(S(51, 116, "I vi ii V", 81), x => { x.Lead = Inst.Piano; x.Bass = 0.12f; x.Brush = 0.1f; x.Arp = 0.03f; x.Density = 0.6f; }) },
            { "cafe_enigme",       With(S(51, 92, "ii ii V I", 82), x => { x.Lead = Inst.Orgue; x.Bass = 0.09f; x.Tick = 0.06f; x.Melody = 0.05f; x.Density = 0.3f; }) },
            { "phare_calme",       With(S(49, 46, "i VI i v iv VI VII i", 83), x => { x.Lead = Inst.Flute; x.Pad = 0.05f; x.Density = 0.18f; x.Heart = 0.08f; }) },
            { "phare_rencontre",   With(S(49, 84, "i VII VI VII", 84), x => { x.Lead = Inst.Cordes; x.Arp = 0.05f; x.Bass = 0.09f; x.Density = 0.45f; }) },
            { "phare_enigme",      With(S(49, 76, "i bII i iv", 85), x => { x.Lead = Inst.Boite; x.Tick = 0.07f; x.Melody = 0.06f; x.Heart = 0.14f; x.Density = 0.22f; }) },
            // moments forts
            { "souvenir",        With(S(60, 80, "IV V iii vi IV V I I", 61), x => { x.Pad = 0.05f; x.Arp = 0.07f; x.Bass = 0.07f; x.Lead = Inst.Cordes; x.Second = Inst.Piano; x.Density = 0.55f; }) },
            { "revelation",      With(S(57, 76, "i VI III VII iv VI V V", 62), x => { x.Pad = 0.055f; x.Arp = 0.06f; x.Bass = 0.1f; x.Heart = 0.14f; x.Lead = Inst.Cordes; x.Second = Inst.Piano; x.Density = 0.6f; }) },
            { "aube",            With(S(60, 74, "I V vi iii IV I IV V", 63), x => { x.Pad = 0.045f; x.Arp = 0.06f; x.Bass = 0.07f; x.Lead = Inst.Flute; x.Second = Inst.Piano; x.Density = 0.6f; }) }
        };

        static Score With(Score s, Action<Score> a) { a(s); return s; }

        public static IEnumerable<string> Names { get { return book.Keys; } }

        // accord en demi-tons à partir d'un chiffrage (« i », « bII », « VI »...)
        static int[] Chord(string numeral, bool minorKey)
        {
            bool flat = numeral.StartsWith("b");
            if (flat) numeral = numeral.Substring(1);
            string[] romans = { "i", "ii", "iii", "iv", "v", "vi", "vii" };
            int degree = Array.IndexOf(romans, numeral.ToLowerInvariant());
            int[] major = { 0, 2, 4, 5, 7, 9, 11 }, minor = { 0, 2, 3, 5, 7, 8, 10 };
            int root = (minorKey ? minor : major)[degree] + (flat ? -1 : 0);
            bool isMajor = char.IsUpper(numeral[0]);
            return new[] { root, root + (isMajor ? 4 : 3), root + 7 };
        }

        static double Freq(int midi) { return 440 * Math.Pow(2, (midi - 69) / 12.0); }

        public static float[] Compose(string name)
        {
            Score s;
            if (!book.TryGetValue(name, out s)) return null;
            var chords = s.Chords.Split(' ');
            bool minorKey = s.Chords.Split(' ')[0] == "i" || s.Chords.Contains("vi ") && s.Chords.StartsWith("i ");
            double beat = 60.0 / s.Bpm, bar = beat * 4;
            // au moins 8 mesures pour que la boucle ne lasse pas
            int bars = Math.Max(8, chords.Length);
            var d = new float[(int)(bars * bar * Audio.Rate)];
            var rnd = new Random(s.Seed);
            int[] motif = new int[8];
            for (int i = 0; i < 8; i++) motif[i] = rnd.Next(5);

            for (int b = 0; b < bars; b++)
            {
                var c = Chord(chords[b % chords.Length], minorKey);
                double start = b * bar;
                foreach (int semi in c) Pad(d, start, Freq(s.Root + semi), bar, s.Pad);
                if (s.Bass > 0)
                    for (int q = 0; q < 4; q += s.Bpm > 110 ? 1 : 2)
                        Note(d, start + q * beat, Freq(s.Root + c[0] - 12), beat * 1.6, s.Bass, Inst.Piano);
                if (s.Arp > 0)
                {
                    int[] walk = { c[0], c[1], c[2], c[0] + 12, c[2], c[1], c[2], c[0] + 12 };
                    for (int e = 0; e < 8; e++)
                        Note(d, start + e * beat / 2, Freq(s.Root + walk[e] + (s.Seed % 2 == 0 ? 0 : 12)), beat * 0.9, s.Arp * (e % 2 == 0 ? 1f : 0.7f), s.Second);
                }
                if (s.Melody > 0)
                {
                    // phrase de deux mesures reprise et variée
                    var r = new Random(s.Seed * 100 + b % 4);
                    for (int e = 0; e < 8; e++)
                    {
                        if (r.NextDouble() > s.Density) continue;
                        int step = motif[(e + b * 3) % 8];
                        int semi = step < 3 ? c[step] : (step == 3 ? c[0] + 12 : c[1] + 12);
                        if (e % 2 == 1 && r.NextDouble() < 0.35) semi += 2;
                        Note(d, start + e * beat / 2, Freq(s.Root + 12 + semi + s.Octave * 12), beat * (r.Next(3) == 0 ? 2.6 : 1.4), s.Melody, s.Lead);
                    }
                }
                for (int q = 0; q < 4; q++)
                {
                    if (s.Heart > 0 && q % 2 == 0) { Thump(d, start + q * beat, s.Heart); Thump(d, start + q * beat + 0.24, s.Heart * 0.65); }
                    if (s.Tick > 0) { Noise(d, start + q * beat, 0.012, s.Tick, rnd); Noise(d, start + (q + 0.5) * beat, 0.008, s.Tick * 0.5, rnd); }
                    if (s.Brush > 0 && q % 2 == 1) Noise(d, start + q * beat, 0.14, s.Brush, rnd);
                }
            }
            float peak = 0.001f;
            foreach (var v in d) peak = Math.Max(peak, Math.Abs(v));
            if (peak > 0.6f) for (int i = 0; i < d.Length; i++) d[i] *= 0.6f / peak;
            return d;
        }

        static void Pad(float[] d, double start, double f, double len, double vol)
        {
            int a = (int)(start * Audio.Rate), n = (int)(len * 1.25 * Audio.Rate);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Audio.Rate;
                double env = Math.Sin(Math.PI * i / n);
                d[(a + i) % d.Length] += (float)((Math.Sin(2 * Math.PI * f * t) + Math.Sin(2 * Math.PI * f * 1.004 * t)) * env * vol);
            }
        }

        static void Note(float[] d, double start, double f, double len, double vol, Inst inst)
        {
            int a = (int)(start * Audio.Rate), n = (int)(len * (inst == Inst.Boite ? 1.8 : 1.0) * Audio.Rate);
            double w = 2 * Math.PI * f / Audio.Rate;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Audio.Rate, k = (double)i / n, p = w * i, v, env;
                switch (inst)
                {
                    case Inst.Boite:
                        v = Math.Sin(p) + 0.4 * Math.Sin(p * 3.98) * Math.Exp(-t * 9) + 0.2 * Math.Sin(p * 2);
                        env = Math.Exp(-k * 4.5); break;
                    case Inst.Flute:
                        v = Math.Sin(p + 0.35 * Math.Sin(2 * Math.PI * 5 * t)) + 0.12 * Math.Sin(p * 2);
                        env = Math.Min(1, t * 9) * Math.Min(1, (1 - k) * 4); break;
                    case Inst.Cordes:
                        v = 0.55 * (Math.Sin(p) + 0.5 * Math.Sin(p * 2.003) + 0.33 * Math.Sin(p * 3.005) + 0.2 * Math.Sin(p * 4));
                        env = Math.Min(1, t * 3.5) * Math.Min(1, (1 - k) * 2.5); break;
                    case Inst.Pince:
                        v = Math.Sin(p) + 0.55 * Math.Sin(p * 2) * Math.Exp(-t * 14) + 0.3 * Math.Sin(p * 3) * Math.Exp(-t * 22);
                        env = Math.Exp(-t * 7) * Math.Min(1, (1 - k) * 8); break;
                    case Inst.Orgue:
                        v = 0.6 * (Math.Sin(p) + 0.6 * Math.Sin(p * 2) + 0.25 * Math.Sin(p * 4) + 0.15 * Math.Sin(p * 6));
                        env = Math.Min(1, t * 25) * Math.Min(1, (1 - k) * 6); break;
                    default:
                        v = Math.Sin(p) + 0.35 * Math.Sin(p * 2) * Math.Exp(-t * 3) + 0.14 * Math.Sin(p * 3) * Math.Exp(-t * 5);
                        env = Math.Exp(-k * 3.5); break;
                }
                env *= Math.Min(1, i / 60.0) * Math.Min(1, (n - i) / 120.0);
                d[(a + i) % d.Length] += (float)(v * env * vol);
            }
        }

        static void Thump(float[] d, double start, double vol)
        {
            int a = (int)(start * Audio.Rate), n = (int)(0.25 * Audio.Rate);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Audio.Rate;
                d[(a + i) % d.Length] += (float)(Math.Sin(2 * Math.PI * (62 - t * 90) * t) * Math.Exp(-t * 17) * Math.Min(1, i / 40.0) * vol);
            }
        }

        static void Noise(float[] d, double start, double len, double vol, Random rnd)
        {
            int a = (int)(start * Audio.Rate), n = (int)(len * Audio.Rate);
            double prev = 0;
            for (int i = 0; i < n; i++)
            {
                double w = rnd.NextDouble() * 2 - 1;
                d[(a + i) % d.Length] += (float)((w - prev) * 0.5 * vol * (1.0 - (double)i / n));
                prev = w;
            }
        }
    }
}
