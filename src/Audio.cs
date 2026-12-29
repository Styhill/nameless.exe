// Sons et musiques entièrement synthétisés (mixeur logiciel sur waveOut).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Nameless
{
    static class Audio
    {
        public const int Rate = 22050;
        const int Frames = 1024, Buffers = 4;

        [StructLayout(LayoutKind.Sequential)]
        struct WaveFormat { public short tag, channels; public int rate, bytesPerSec; public short align, bits, size; }
        [StructLayout(LayoutKind.Sequential)]
        struct WaveHdr { public IntPtr data; public int length, recorded; public IntPtr user; public int flags, loops; public IntPtr next, reserved; }

        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int dev, ref WaveFormat f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

        class Channel { public float[] Data; public int Pos; public float Vol, Target; public bool Loop, IsMusic, IsSpeech; }

        static readonly List<Channel> voices = new List<Channel>();
        static readonly Dictionary<string, float[]> bank = new Dictionary<string, float[]>();
        static readonly Dictionary<string, float[]> songs = new Dictionary<string, float[]>();
        static readonly HashSet<string> composing = new HashSet<string>();
        static Channel music, ambience;
        static string musicName, ambienceName;
        static Thread thread;
        static volatile bool running;
        static float duck = 1;
        public static float Volume = 0.7f, MusicVolume = 0.7f, VoiceVolume = 1f;
        public static bool Hushed; // la musique s'efface (énigme des cloches)
        public static string CurrentMusic { get { return musicName; } }
        public static bool Offline; // tournage : le son est mixé image par image
        static float[] offlineMix = new float[Frames];

        public static void Render(short[] outp)
        {
            MixInto(offlineMix, outp.Length);
            for (int s = 0; s < outp.Length; s++) outp[s] = (short)(Math.Max(-1f, Math.Min(1f, offlineMix[s] * Volume)) * 30000);
        }

        public static void Start()
        {
            Build();
            if (Offline) return;
            running = true;
            thread = new Thread(Mix);
            thread.IsBackground = true;
            thread.Start();
        }

        public static void Stop()
        {
            running = false;
            if (thread != null) thread.Join(500);
        }

        public static void Play(string name, float vol = 1f)
        {
            float[] d;
            if (!bank.TryGetValue(name, out d)) return;
            lock (voices) voices.Add(new Channel { Data = d, Vol = vol, Target = vol });
        }

        public static void PlaySpeech(float[] data)
        {
            lock (voices)
            {
                voices.RemoveAll(v => v.IsSpeech);
                voices.Add(new Channel { Data = data, Vol = 1, Target = 1, IsSpeech = true });
            }
        }

        public static void StopSpeech() { lock (voices) voices.RemoveAll(v => v.IsSpeech); }

        // fondu enchaîné ; le morceau est composé en arrière-plan à sa première écoute
        public static string Forced; // bande-annonce : un seul morceau imposé
        public static void SetMusic(string name)
        {
            if (Forced != null) name = Forced;
            lock (voices)
            {
                if (musicName == name) return;
                musicName = name;
                if (music != null) music.Target = 0;
                music = null;
                if (name == null) return;
                float[] d;
                if (songs.TryGetValue(name, out d)) { StartSong(d); return; }
                if (Offline) { d = Music.Compose(name); if (d != null) { songs[name] = d; StartSong(d); } return; }
                if (!composing.Add(name)) return;
            }
            ThreadPool.QueueUserWorkItem(o =>
            {
                var d = Music.Compose(name);
                lock (voices)
                {
                    composing.Remove(name);
                    if (d == null) return;
                    songs[name] = d;
                    if (musicName == name && music == null) StartSong(d);
                }
            });
        }

        static void StartSong(float[] d)
        {
            music = new Channel { Data = d, Vol = 0, Target = 0.8f, Loop = true, IsMusic = true };
            voices.Add(music);
        }

        public static void Ambience(string name)
        {
            if (ambienceName == name) return;
            ambienceName = name;
            lock (voices)
            {
                if (ambience != null) ambience.Target = 0;
                ambience = null;
                float[] d;
                if (name != null && bank.TryGetValue(name, out d))
                {
                    ambience = new Channel { Data = d, Vol = 0, Target = 0.55f, Loop = true };
                    voices.Add(ambience);
                }
            }
        }
        static void MixInto(float[] mix, int n)
        {
                    Array.Clear(mix, 0, n);
                    lock (voices)
                    {
                        bool speaking = voices.Exists(c => c.IsSpeech);
                        float goal = Hushed ? 0.12f : (speaking ? 0.38f : 1f); // la musique baisse sous les voix
                        duck += (goal - duck) * 0.12f * n / Frames;
                        for (int v = voices.Count - 1; v >= 0; v--)
                        {
                            var vc = voices[v];
                            if (vc.Vol < vc.Target) vc.Vol = Math.Min(vc.Target, vc.Vol + 0.022f * n / Frames);
                            else if (vc.Vol > vc.Target) vc.Vol = Math.Max(vc.Target, vc.Vol - 0.022f * n / Frames);
                            if (vc.Target <= 0 && vc.Vol <= 0) { voices.RemoveAt(v); continue; }
                            float gain = vc.Vol * (vc.IsMusic ? MusicVolume * duck : (vc.IsSpeech ? VoiceVolume : 1));
                            for (int s = 0; s < n; s++)
                            {
                                if (vc.Pos >= vc.Data.Length)
                                {
                                    if (!vc.Loop) break;
                                    vc.Pos = 0;
                                }
                                mix[s] += vc.Data[vc.Pos++] * gain;
                            }
                            if (!vc.Loop && vc.Pos >= vc.Data.Length) voices.RemoveAt(v);
                        }
                    }
        }

        static void Mix()
        {
            IntPtr h;
            var f = new WaveFormat { tag = 1, channels = 1, rate = Rate, bytesPerSec = Rate * 2, align = 2, bits = 16 };
            if (waveOutOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) return; // pas de carte son : le jeu reste jouable
            int hsize = Marshal.SizeOf(typeof(WaveHdr));
            var hdrs = new IntPtr[Buffers];
            for (int i = 0; i < Buffers; i++)
            {
                var hdr = new WaveHdr { data = Marshal.AllocHGlobal(Frames * 2), length = Frames * 2 };
                hdrs[i] = Marshal.AllocHGlobal(hsize);
                Marshal.StructureToPtr(hdr, hdrs[i], false);
                waveOutPrepareHeader(h, hdrs[i], hsize);
            }
            var mix = new float[Frames];
            var outp = new short[Frames];
            var queued = new bool[Buffers];
            while (running)
            {
                for (int i = 0; i < Buffers; i++)
                {
                    var hdr = (WaveHdr)Marshal.PtrToStructure(hdrs[i], typeof(WaveHdr));
                    if (queued[i] && (hdr.flags & 1) == 0) continue;
                    MixInto(mix, Frames);
                    for (int s = 0; s < Frames; s++) outp[s] = (short)(Math.Max(-1f, Math.Min(1f, mix[s] * Volume)) * 30000);
                    Marshal.Copy(outp, 0, hdr.data, Frames);
                    waveOutWrite(h, hdrs[i], hsize);
                    queued[i] = true;
                }
                Thread.Sleep(8);
            }
            waveOutReset(h);
            waveOutClose(h);
        }

        // ------------------------------------------------------------ synthèse

        static float[] Make(float seconds, Func<double, int, float> f)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = f((double)i / Rate, i);
            return d;
        }

        static double S(double freq, double t) { return Math.Sin(2 * Math.PI * freq * t); }

        static void Note(float[] d, double start, double freq, double len, double vol)
        {
            int a = (int)(start * Rate), n = (int)(len * Rate);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                double env = Math.Min(1, t * 60) * Math.Exp(-t * 3.0 / len);
                d[(a + i) % d.Length] += (float)((S(freq, t) + 0.35 * S(freq * 2, t) + 0.12 * S(freq * 3, t)) * env * vol);
            }
        }

        public static readonly double[] BellFreq = { 392.0, 493.88, 587.33, 329.63 }; // bleu, jaune, rouge, violet

        static void Build()
        {
            var rnd = new Random(7);
            double lp = 0, lp2 = 0;
            bank["pluie"] = Make(4f, (t, i) =>
            {
                double w = rnd.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.45;
                double drop = rnd.NextDouble() < 0.0008 ? w * 0.5 : 0;
                return (float)((w - lp) * 0.11 + drop);
            });
            lp = 0;
            bank["mer"] = Make(8f, (t, i) =>
            {
                double w = rnd.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.06;
                return (float)(lp * (0.25 + 0.55 * Math.Pow(Math.Sin(Math.PI * t / 8), 4)));
            });
            lp = 0;
            bank["vent"] = Make(8f, (t, i) =>
            {
                double w = rnd.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.025;
                lp2 += (lp - lp2) * 0.1;
                return (float)(lp2 * (0.6 + 0.4 * Math.Sin(Math.PI * 2 * t / 8)));
            });
            bank["hopital"] = Make(4f, (t, i) => (float)(S(55, t) * 0.025 + S(110.5, t) * 0.012 + (t % 2.0 < 0.09 ? S(880, t) * 0.035 : 0)));
            lp = 0;
            bank["moteur"] = Make(2f, (t, i) =>
            {
                double w = rnd.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.04;
                return (float)(S(48, t) * 0.14 + S(96, t) * 0.07 + lp * 0.4);
            });

            double c4 = 261.63, e4 = 329.63, g4 = 392, c5 = 523.25, e5 = 659.25;
            bank["grince"] = Make(1.3f, (t, i) =>
            {
                double f = 210 + 120 * Math.Sin(t * 5.3) + 40 * Math.Sin(t * 23);
                double saw = (f * t) % 1.0 - 0.5;
                return (float)(saw * Math.Sin(Math.PI * t / 1.3) * 0.11 * (0.6 + 0.4 * Math.Sin(t * 61)));
            });
            double hiss = 0;
            bank["frein"] = Make(1.2f, (t, i) =>
            {
                double w = rnd.NextDouble() * 2 - 1;
                hiss += (w - hiss) * 0.7;
                return (float)((w - hiss) * Math.Min(1, t * 20) * Math.Exp(-t * 2.2) * 0.45);
            });
            bank["corne"] = Make(2.4f, (t, i) =>
            {
                double bend = t > 1.5 ? 1 - (t - 1.5) * 0.07 : 1; // effet Doppler
                double a = Math.Sign(S(155 * bend, t)) + Math.Sign(S(185 * bend, t)) + Math.Sign(S(233 * bend, t));
                return (float)(a * 0.075 * Math.Min(1, t * 1.6) * Math.Min(1, (2.4 - t) * 4));
            });
            bank["essuie"] = Make(0.25f, (t, i) => (float)((rnd.NextDouble() - 0.5) * Math.Sin(Math.PI * t / 0.25) * 0.08));
            bank["blip"] = Make(0.03f, (t, i) => (float)(S(520, t) * Math.Exp(-t * 90) * 0.12));
            bank["clic"] = Make(0.09f, (t, i) => (float)(S(700, t) * Math.Exp(-t * 45) * 0.25));
            bank["non"] = Make(0.35f, (t, i) => (float)((S(130, t) + S(139, t)) * Math.Exp(-t * 6) * 0.22));
            bank["porte"] = Make(0.5f, (t, i) => (float)((S(80, t) * 0.5 + (rnd.NextDouble() - 0.5) * 0.3) * Math.Exp(-t * 9)));
            bank["pas"] = Make(0.08f, (t, i) => (float)((rnd.NextDouble() - 0.5) * Math.Exp(-t * 60) * 0.2));
            bank["photo"] = Make(0.3f, (t, i) => (float)((rnd.NextDouble() - 0.5) * (Math.Exp(-t * 80) + (t > 0.12 ? Math.Exp(-(t - 0.12) * 60) : 0)) * 0.7));
            bank["coeur"] = Make(1f, (t, i) => (float)(S(55, t) * (Math.Exp(-t * 18) + (t > 0.25 ? Math.Exp(-(t - 0.25) * 18) * 0.7 : 0)) * 0.6));
            lp = 0;
            bank["crash"] = Make(2.6f, (t, i) =>
            {
                double w = rnd.NextDouble() * 2 - 1;
                lp += (w - lp) * 0.2;
                double glass = t > 0.15 && rnd.NextDouble() < 0.004 ? S(2500 + rnd.Next(2000), t) : 0;
                return (float)((w * Math.Exp(-t * 6) + lp * Math.Exp(-t * 1.6) + S(45, t) * Math.Exp(-t * 3)) * 0.8 + glass * Math.Exp(-t));
            });
            bank["klaxon"] = Make(1.1f, (t, i) => (float)((Math.Sign(S(370, t)) + Math.Sign(S(466, t))) * 0.09 * Math.Min(1, t * 3)));
            var souv = new float[Rate * 3];
            double[] up = { c4, e4, g4, c5, e5 };
            for (int i = 0; i < up.Length; i++) Note(souv, i * 0.16, up[i], 1.8, 0.18);
            bank["souvenir"] = souv;
            for (int i = 0; i < 4; i++)
            {
                var bell = new float[(int)(Rate * 1.4)];
                Note(bell, 0, BellFreq[i], 1.35, 0.35);
                Note(bell, 0, BellFreq[i] * 2.76, 0.4, 0.07);
                bank["cloche" + i] = bell;
            }
            for (int k = 0; k <= 9; k++)
            {
                double fa = new[] { 941.0, 697, 697, 697, 770, 770, 770, 852, 852, 852 }[k];
                double fb = new[] { 1336.0, 1209, 1336, 1477, 1209, 1336, 1477, 1209, 1336, 1477 }[k];
                bank["t" + k] = Make(0.14f, (t, i) => (float)((S(fa, t) + S(fb, t)) * 0.12));
            }
            bank["sonne"] = Make(1.6f, (t, i) => (float)((t % 0.8 < 0.45 ? S(440, t) * 0.12 : 0)));
        }
    }
}
