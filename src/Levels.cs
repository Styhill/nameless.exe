// L'histoire : les cinq lieux, leurs personnages et leurs énigmes.
using System;
using System.Collections.Generic;

namespace Nameless
{
    static class Levels
    {
        public static readonly string[][] Memories =
        {
            new[] { "La route", "Des clés. Un petit bateau en porte-clés, usé par le pouce. Ce soir, je roulais. Vite. Vers la mer." },
            new[] { "Le crayon", "Je dessinais. Sur les nappes, les factures, les murs. Tout ce que je vois cette nuit, on dirait que je l'ai déjà esquissé." },
            new[] { "Le train de 23h05", "J'avais dix-neuf ans. Un sac, un carton à dessin, un aller simple. Je voulais devenir quelqu'un." },
            new[] { "La promesse", "« Envoie-moi une carte. Une seule. Quand tu seras heureux. » J'ai attendu d'être assez heureux. Dix ans." },
            new[] { "L'Étoile", "Le bateau de Papa. Un soir de décembre, la mer l'a gardé. J'avais six ans." },
            new[] { "La berceuse", "Maman chantait pour couvrir le vent. Cinq notes. Elle laissait la lampe allumée près de la fenêtre." },
            new[] { "« Reviens »", "Un message, hier soir. Un seul mot. J'ai pris la voiture sans réfléchir. La carte postale, vierge, sur le siège." },
            new[] { "Mon nom", "Elle l'a crié tant de fois par la fenêtre, à l'heure de la soupe. C'est à moi. Il est à moi." },
            new[] { "Les dessins en double", "Je dessinais chaque chose deux fois : une pour elle, une pour moi, au cas où elle perde la sienne." },
            new[] { "Le premier prix", "CM2. Elle avait mis sa robe du dimanche pour venir voir mon phare accroché dans le préau." },
            new[] { "Sous les toits", "Neuf mètres carrés, une lampe éteinte par économie, et des affiches payées le prix d'un sandwich." },
            new[] { "Les cartes jamais envoyées", "Sept fois « Chère Maman ». Sept fois rien après. J'avais honte de n'être encore personne." },
            new[] { "Le vernissage", "Des chaises vides et du mousseux tiède. Ce soir-là, j'ai arrêté de croire que je rentrerais en vainqueur." },
            new[] { "Sa lettre", "« Je n'ai pas pu venir. Je suis fière. » Je ne l'ai pas crue. J'aurais dû la croire." },
            new[] { "Le message", "La table, la tasse, l'écran qui s'allume. Sept lettres. Toutes mes excuses devenaient inutiles." },
            new[] { "La route de nuit", "J'ai payé, je n'ai pas pris de valise. Seulement la carte vierge. Je l'écrirais en arrivant." },
            new[] { "La tempête", "Il rentrait. Il était sur la bonne route. Il n'est pas parti : il n'est pas arrivé." },
            new[] { "Papa", "Une odeur de gazole, un ciré jaune, et la phrase : garde la lumière pour les autres." }
        };

        // ordre chronologique (énigme finale)
        public static readonly string[] Timeline =
        {
            "J'ai cinq ans. Papa m'emmène sur L'Étoile.",
            "Il ne rentre pas. Maman chante la berceuse.",
            "À l'école, mon phare gagne le premier prix.",
            "Le train de 23h05, le carton à dessin.",
            "La chambre sous les toits, les cartes que je n'envoie pas.",
            "La galerie : mon exposition, et personne.",
            "Au café, un message : « Reviens. »",
            "La route de nuit. Les phares. Le choc."
        };
        public static Scene Build(string key, Game g)
        {
            Scene s;
            switch (key)
            {
                case "ecole": case "chambre": case "galerie": case "cafe": case "phare": s = Chapters.Build(key, g); break;
                case "prologue": s = Road(g, true); break;
                case "crash": s = Road(g, false); break;
                case "hopital": s = Hospital(g); break;
                case "gare": s = Station(g); break;
                case "port": s = Harbour(g); break;
                case "maison": s = Home(g); break;
                default: s = Ending(g); break;
            }
            s.Key = key;
            Decor.Dress(s, g);
            return s;
        }

        // ================================================================ la route
        static Scene Road(Game g, bool intro)
        {
            var s = new Scene
            {
                Title = "La route", Music = "nuit", Ambience = intro ? "moteur" : "pluie", Backdrop = Art.Backdrop("route"),
                Fog = new Col(0x0d1030), Ambient = new Col(0x383c66), Moon = new Col(0x4a5a90), FogDensity = 0.016f,
                SpawnX = -2.2f, SpawnZ = 5.5f, SpawnYaw = 5, MinX = -7, MaxX = 6, MinZ = -13, MaxZ = 13
            };
            float from = intro ? -320 : -70, to = intro ? 50 : 70;
            s.Static += () =>
            {
                Gfx.Floor(-40, from, 6.5f, to, 0, new Col(0x1d3330));
                Gfx.Floor(-4, from, 4, to, 0.01f, new Col(0x34344a));
                for (float z = from; z < to; z += 4) Gfx.Box(0, 0.02f, z, 0.16f, 0.01f, 2f, new Col(0xc9c4a8));
                foreach (float x in new[] { -3.7f, 3.7f }) Gfx.Box(x, 0.02f, (from + to) / 2, 0.12f, 0.01f, to - from, new Col(0x9d9a88));
                for (float z = from; z < to; z += 3.5f)
                {
                    Gfx.Box(6.2f, 0.35f, z, 0.14f, 0.7f, 0.14f, new Col(0xb9b7c6));
                    Gfx.Box(6.2f, 0.62f, z, 0.16f, 0.12f, 0.16f, Gfx.Glow(0xd8434f));
                }
                var r = new Random(3);
                for (float z = from; z < to; z += 2.6f)
                {
                    Props.Tree(-8.5f - (float)r.NextDouble() * 4, z, 1f + (float)r.NextDouble() * 0.9f);
                    Props.Tree(-15f - (float)r.NextDouble() * 8, z + 1, 1.3f + (float)r.NextDouble());
                }
            };

            if (intro)
            {
                var head = new Lamp { C = new Col(0xffe6b0), Range = 17 };
                s.FogDensity = 0.012f;
                var other = new Lamp { C = new Col(0xfff6dd), Range = 24 };
                s.Lamps.Add(head); s.Lamps.Add(other);
                float carX = 1.8f;
                var dome = new Lamp { C = new Col(0x6e5a44), Range = 2.2f }; // le plafonnier
                s.Lamps.Add(dome);
                Func<float> spin = () => (g.CineCarZ / 0.36f * 57.3f) % 360;
                Func<float> wiper = () => 0.5f - 0.5f * (float)Math.Cos(g.CineCarZ / 12 * Math.PI * 2 / 1.6);
                s.Dynamic = time =>
                {
                    float z = g.CineCarZ;
                    dome.X = carX + 0.2f; dome.Y = g.CineInside ? 1.75f : -50; dome.Z = z - 0.05f;
                    head.X = carX; head.Y = 1.2f; head.Z = z - 6;
                    other.X = -1.8f + g.CineTruckShift; other.Y = 1.4f; other.Z = g.CineTruckZ + 2;
                    float bounce = (float)Math.Sin(time * 17) * 0.008f + (float)Math.Sin(time * 7.3f) * 0.006f;
                    if (g.CineInside) bounce *= 0.2f;
                    GL.glPushMatrix();
                    GL.glTranslatef(carX, bounce, z);
                    if (g.CineInside) Vehicles.Cockpit(time, g.CineSteer, wiper());
                    else Props.Car(new Col(0xb8434f), false, spin(), g.CineSteer * 0.12f);
                    GL.glPopMatrix();
                    if (g.CineTruckZ > -800) // hors du prologue, plus de camion
                    {
                        GL.glPushMatrix();
                        GL.glTranslatef(-1.8f + g.CineTruckShift, 0, g.CineTruckZ);
                        Vehicles.Truck((-g.CineTruckZ / 0.55f * 57.3f) % 360, (float)Math.Sin(time * 13) * 0.02f);
                        GL.glPopMatrix();
                    }
                    Rain(s.Cam, time);
                };
                s.Overlay = time =>
                {
                    float gap = Math.Abs(g.CineCarZ - g.CineTruckZ);
                    GL.glPushMatrix();
                    GL.glTranslatef(carX, 0, g.CineCarZ);
                    if (g.CineInside)
                    {
                        float since = -g.CineCarZ / 12 - 13.6f; // secondes depuis le message
                        CarScreens.Draw(time, since >= 0, since >= 0 && since < 1.6f);
                        Glass.Interior(time, Math.Max(0, 1 - gap / 60));
                    }
                    else Glass.Exterior(-g.CineCarZ, false);
                    GL.glPopMatrix();
                };
                s.Effects = time =>
                {
                    float z = g.CineCarZ, tz = g.CineTruckZ, tx = -1.8f + g.CineTruckShift;
                    var warm = new Col(1f, 0.92f, 0.65f, 0.2f);
                    if (!g.CineInside)
                        foreach (int side in new[] { -1, 1 })
                        {
                            Vehicles.Beam(carX + side * 0.62f, 0.7f, z - 2.1f, -1, 13, 1.7f, warm.Alpha(0.13f));
                            Vehicles.Halo(s.Cam, carX + side * 0.62f, 0.7f, z - 2.15f, 0.42f, warm.Alpha(0.5f));
                            Vehicles.Halo(s.Cam, carX + side * 0.66f, 0.72f, z + 2.15f, 0.3f, new Col(1, 0.2f, 0.2f, 0.5f));
                        }
                    else Vehicles.Drops(time + g.CineCarZ * 0.001f);
                    if (tz < -800) return;
                    float near = Math.Max(0, 1 - Math.Abs(z - tz) / 90);
                    bool flash = time % 0.5f < 0.25f && Math.Abs(z - tz) < 45; // appels de phares
                    foreach (int side in new[] { -1, 1 })
                    {
                        float hx = tx + side * 1.0f;
                        Vehicles.Beam(hx, 1.22f, tz + 0.1f, 1, flash ? 24 : 15, flash ? 3.2f : 2.2f, new Col(1f, 0.96f, 0.82f, flash ? 0.3f : 0.18f));
                        Vehicles.Halo(s.Cam, hx, 1.22f, tz + 0.15f, 0.45f, new Col(1, 1, 0.95f, 0.95f));
                        Vehicles.Halo(s.Cam, hx, 1.22f, tz + 0.2f, 1.3f + near * 1.4f + (flash ? 0.8f : 0), new Col(1f, 0.9f, 0.6f, 0.4f));
                        Vehicles.Halo(s.Cam, tx + side * 1.18f, 3.62f, tz - 0.6f, 0.3f, new Col(1, 0.6f, 0.2f, 0.5f));
                    }
                    var spray = new Random(2);
                    for (int i = 0; i < 26; i++) // gerbes d'eau soulevées par les roues
                    {
                        float k = (time * 2.2f + (float)spray.NextDouble()) % 1;
                        float side = i % 2 == 0 ? -1 : 1;
                        Vehicles.Halo(s.Cam, tx + side * (1.2f + k * 0.9f), 0.35f + (float)Math.Sin(k * 3.14) * 0.8f, tz - 1 - (i % 6) * 2.1f - k * 2.5f, 0.25f + k * 0.6f, new Col(0.5f, 0.6f, 0.85f, 0.2f * (1 - k)));
                    }
                };                return s;
            }

            var phone = new Lamp { X = -1.4f, Y = 0.5f, Z = 1.2f, C = new Col(0x6fe0ff), Range = 3.5f };
            s.Lamps.Add(phone);
            s.Light(-4.6f, 1.2f, -5.5f, 0xffc070, 9);
            s.Light(5f, 2.6f, 3.2f, 0xff9a5a, 6);
            s.Static += () =>
            {
                Props.Tree(-6.2f, -5.6f, 1.7f);
                // borne kilométrique
                Gfx.Box(4.7f, 0.35f, -4f, 0.55f, 0.7f, 0.22f, new Col(0xe9e6da));
                Gfx.Box(4.7f, 0.82f, -4f, 0.56f, 0.24f, 0.23f, new Col(0xc8364a));
                // panneau d'urgence
                Gfx.Cyl(5.2f, 0, 3.2f, 0.06f, 0.06f, 1.5f, new Col(0x777a90), 8);
                GL.glPushMatrix(); GL.glTranslatef(5.2f, 1.95f, 3.2f); GL.glRotatef(-65, 0, 1, 0);
                Gfx.Box(0, 0, -0.04f, 1.2f, 1.0f, 0.06f, Gfx.Glow(0xc56a1e));
                GL.glPopMatrix();
                var r = new Random(9);
                for (int i = 0; i < 60; i++) // débris de verre
                    Gfx.Box(-4f + (float)r.NextDouble() * 4, 0.03f, -3f + (float)r.NextDouble() * 4, 0.06f, 0.02f, 0.04f, Gfx.Glow(0x9fd8ee), r.Next(180));
            };
            s.Solid(-4.8f, -3.2f, 3.2f, 3.6f);
            s.Text(4.7f, 0.55f, -3.87f, 0, 0.45f, "D 786\nkm 23", 0x1a1420);
            s.Text(5.15f, 1.95f, 3.22f, -65, 1.0f, "S.O.S.\nURGENCES\n112", 0xffffff);
            s.Dynamic = time =>
            {
                GL.glPushMatrix(); GL.glTranslatef(-1.4f, 0.03f, 1.2f); GL.glRotatef(25, 0, 1, 0);
                Gfx.Box(0, 0, 0, 0.2f, 0.04f, 0.38f, new Col(0x14121c));
                Gfx.Box(0, 0.025f, 0, 0.16f, 0.005f, 0.32f, Gfx.Glow(Math.Sin(time * 4) > 0 ? 0x9fefff : 0x3a8fb0));
                GL.glPopMatrix();
                for (int i = 0; i < 9; i++) // fumée
                {
                    float k = (time * 0.35f + i / 9f) % 1f;
                    Gfx.Sphere(-4.2f + (float)Math.Sin(i + time) * 0.25f, 1.1f + k * 2.6f, -4.4f, 0.12f + k * 0.3f, 0.1f + k * 0.25f, 0.12f + k * 0.3f, new Col(0x8a87a0).Mul(1 - k * 0.5f), 8);
                }
                Rain(s.Cam, time);
            };
            s.Add("borne", 4.7f, 0.6f, -4f, () => "Examiner la borne", () =>
            {
                g.Set("borne");
                g.Say("Moi", "Une borne. « D 786, kilomètre 23 ». Retiens ça. Retiens au moins ça.");
            });
            s.Add("panneau", 5.2f, 1.7f, 3.2f, () => "Lire le panneau", () => g.Say("Moi", "« En cas d'urgence, composez le 112. » Un, un, deux."));
            s.Add("phone", -1.4f, 0.1f, 1.2f, () => g.Has("tel") ? "Rappeler les secours" : "Ramasser le téléphone", () =>
            {
                if (!g.Has("tel"))
                {
                    g.Set("tel");
                    g.Say("Moi", "L'écran est fendu. Un message s'affiche : « Reviens. » Le nom est illisible.");
                    g.Say("Moi", "Les secours. Il faut appeler les secours… C'est quoi, le numéro, déjà ?");
                }
                g.Do(() => g.Push(new Keypad(g, "APPEL D'URGENCE", 3, code =>
                {
                    if (code != "112" && code != "015" && code != "018") return "Aucune tonalité… (un panneau, au bord de la route ?)";
                    Audio.Play("sonne");
                    g.Say("Opératrice", "Urgences, j'écoute. Où êtes-vous, monsieur ?");
                    g.Choice("Où suis-je ?", new[] { "D 687, kilomètre 32", "D 786, kilomètre 23", "Je ne sais pas…" }, i =>
                    {
                        if (i != 1)
                        {
                            g.Say("Opératrice", "Je ne trouve rien à cet endroit. Regardez autour de vous : il y a toujours une borne au bord d'une route. Rappelez-moi.");
                            return;
                        }
                        g.Say("Opératrice", "Très bien. Une ambulance part. Restez avec moi. Comment vous appelez-vous ?");
                        g.Choice("Je m'appelle…", new[] { "…", "Je… attendez…" }, j =>
                        {
                            g.Say("Moi", "Mon nom. C'est le mot le plus facile du monde. Pourquoi est-ce qu'il ne vient pas ?");
                            g.Say("Opératrice", "Monsieur ? Monsieur ! Gardez les yeux ouverts. Monsieur…");
                            g.Do(() => g.Goto("hopital", "Chapitre I\nL'hôpital Saint-Aubin", true));
                        });
                    });
                    return null;
                })));
            });
            return s;
        }

        static void Rain(Camera cam, float time)
        {
#if GODOT
            return; // Godot a sa propre pluie
#endif
            if (cam == null) return;
            Gfx.Color(Gfx.Glow(0x7d8fc0));
            GL.glDepthMask(false); // hors tampon de profondeur : pas de contour à l'encre sur la pluie
            GL.glBegin(GL.LINES);
            var r = new Random(5);
            for (int i = 0; i < 420; i++)
            {
                float x = cam.X - 10 + (float)r.NextDouble() * 20, z = cam.Z - 10 + (float)r.NextDouble() * 20;
                float y = 5.5f - (float)((time * 9 + r.NextDouble() * 6) % 6);
                if (Math.Abs(x - cam.X) < 1.1f && Math.Abs(z - cam.Z) < 1.6f) continue;
                GL.glVertex3f(x, y, z); GL.glVertex3f(x + 0.03f, y + 0.22f, z);
            }
            GL.glEnd();
            GL.glDepthMask(true);
        }

        // ================================================================ les intérieurs
        static void Wall(Scene s, float x0, float z0, float x1, float z1, int color, bool window = false, float h = 3.2f)
        {
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, sx = Math.Max(0.2f, x1 - x0), sz = Math.Max(0.2f, z1 - z0);
            bool alongX = sx > sz;
            s.Solid(cx, cz, sx, sz);
            var c = new Col(color);
            s.Static += () =>
            {
                Action<float, float, Col> band = (y, hh, col) => Gfx.Box(cx, y + hh / 2, cz, sx, hh, sz, col);
                band(0, 0.14f, c.Mul(0.5f));
                if (!window) { band(0.14f, 0.96f, c.Mul(0.82f)); band(1.1f, h - 1.1f, c); return; }
                band(0.14f, 0.96f, c.Mul(0.82f));
                band(2.7f, h - 2.7f, c);
                float len = alongX ? sx : sz;
                int n = Math.Max(1, (int)(len / 2.2f));
                for (int i = 0; i <= n; i++)
                {
                    float o = -len / 2 + len * i / n;
                    Gfx.Box(cx + (alongX ? o : 0), 1.9f, cz + (alongX ? 0 : o), alongX ? 0.18f : sx, 1.6f, alongX ? sz : 0.18f, c);
                }
                Gfx.Box(cx, 1.9f, cz, alongX ? sx : 0.06f, 0.05f, alongX ? 0.06f : sz, c.Mul(0.6f));
            };
        }

        // open : avancement de 0 à 1
        static void Door(float x, float z, int color, float open)
        {
            float k = Math.Max(0, Math.Min(1, (open - 0.14f) / 0.86f));
            float swing = k * k * (3 - 2 * k) * 95 + (float)Math.Sin(k * Math.PI * 2) * 7 * k;
            float handle = Math.Min(1, open / 0.14f) * (open < 0.6f ? 45 : 45 * Math.Max(0, 1 - (open - 0.6f) * 4));
            GL.glPushMatrix();
            GL.glTranslatef(x - 0.8f, 0, z);
            GL.glRotatef(-swing, 0, 1, 0);
            Gfx.Box(0.8f, 1.25f, 0, 1.6f, 2.5f, 0.1f, new Col(color));
            Gfx.Box(0.8f, 1.8f, 0, 0.5f, 0.5f, 0.12f, Gfx.Glow(0x6fb4c8));
            foreach (float y in new[] { 0.3f, 2.2f }) Gfx.Box(0.03f, y, 0, 0.06f, 0.2f, 0.13f, new Col(0x9aa0b4)); // gonds
            Shapes.Ball(1.4f, 1.15f, 0.07f, 0.05f, Gfx.Glow(0xf2c14e), 10);
            GL.glTranslatef(1.4f, 1.15f, 0.1f);
            GL.glRotatef(handle, 0, 0, 1);
            Shapes.Rod(0, 0, 0, -0.2f, 0, 0, 0.025f, Gfx.Glow(0xf2c14e));
            GL.glPopMatrix();
        }

        static float Toward(float v, float goal, float step) { return v < goal ? Math.Min(goal, v + step) : Math.Max(goal, v - step); }
        static Scene Hospital(Game g)
        {
            var s = new Scene
            {
                Title = "Hôpital Saint-Aubin", Music = "nuit", Ambience = "hopital", Backdrop = Art.Backdrop("ville"),
                Fog = new Col(0x0e1224), Ambient = new Col(0x46506e), Moon = new Col(0x2c3864), FogDensity = 0.012f,
                SpawnX = -0.4f, SpawnZ = 7.8f, SpawnYaw = 45, MinX = -13, MaxX = 13, MinZ = -2.4f, MaxZ = 10
            };
            const int wall = 0x9fc4c0, hall = 0xa9a6c8;
            s.Static += () =>
            {
                for (int x = -13; x < 13; x++)
                    for (int z = -3; z < 10; z++)
                        if (z != -3 || x < -1 || x > 0) // la cage d'escalier reste ouverte
                            Gfx.Floor(x, z, x + 1, z + 1, 0, new Col(((x + z) & 1) == 0 ? 0x586080 : 0x717a98));
                Gfx.Floor(-1, -2.42f, 1, -2, 0, new Col(0x586080));
                Gfx.Floor(-13, -2.6f, 13, 2, 3.2f, new Col(0x39405c));
                Gfx.Floor(-4, 2, 4, 10, 3.2f, new Col(0x39405c));
                foreach (float x in new[] { -9f, -3f, 3f, 9f }) Gfx.Box(x, 3.17f, -0.2f, 1.4f, 0.05f, 0.35f, Gfx.Glow(0xd8f4ff));
                Gfx.Box(0, 3.17f, 6, 0.6f, 0.05f, 0.6f, Gfx.Glow(0xffe8c0));
                Props.Bed(-2.4f, 7f);
                Furnish.Locker(3.55f, 8.6f);
                Furnish.Nightstand(-3.4f, 8.6f);
                // fiche au pied du lit
                Gfx.Box(-2.4f, 0.95f, 5.74f, 0.4f, 0.5f, 0.03f, Gfx.Glow(0xe9e2cc));
                // horloge arrêtée
                Gfx.Box(-2.5f, 2.55f, 2.14f, 0.9f, 0.45f, 0.06f, new Col(0x1a1828));
                // banc du couloir et chariot
                Props.Bench(-9f, 1.4f);
                Furnish.Cart(4.6f, 1.5f);
            };
            s.Solid(-2.4f, 7f, 1.3f, 2.4f); s.Solid(3.55f, 8.6f, 0.7f, 0.9f); s.Solid(-3.4f, 8.6f, 0.6f, 0.6f);
            s.Solid(-9f, 1.5f, 2.2f, 0.6f); s.Solid(4.6f, 1.5f, 1f, 0.55f);
            // chambre
            Wall(s, -4.2f, 2, -4, 10, wall);
            Wall(s, 4, 2, 4.2f, 8, wall, true);
            Wall(s, 4, 8, 4.2f, 10, wall);
            Wall(s, -4, 10, 4, 10.2f, wall, true);
            Wall(s, -4, 1.9f, -0.9f, 2.1f, wall);
            Wall(s, 0.9f, 1.9f, 4, 2.1f, wall);
            s.Static += () => Gfx.Box(0, 2.85f, 2, 1.8f, 0.7f, 0.2f, new Col(wall));
            // couloir
            Wall(s, -13, 1.9f, -4, 2.1f, hall, true);
            Wall(s, 4, 1.9f, 13, 2.1f, hall, true);
            Wall(s, -13.2f, -2.6f, -13, 2, hall, true);
            Wall(s, 13, -2.6f, 13.2f, 2, hall, true);
            Wall(s, -13, -2.6f, -0.8f, -2.4f, hall);
            Wall(s, 0.8f, -2.6f, 13, -2.4f, hall);
            s.Solid(0, -2.5f, 1.6f, 0.2f);
            s.Static += () => Gfx.Box(0, 2.85f, -2.5f, 1.6f, 0.7f, 0.2f, new Col(hall));
            s.Solid(0, 2, 1.8f, 0.2f, () => !g.Has("mem1"));
            s.Light(0, 2.9f, 6, 0x8a7a66, 8);
            s.Light(-3.3f, 1.4f, 8.4f, 0xffb45a, 4.5f);
            foreach (float x in new[] { -9f, -3f, 3f, 9f }) s.Light(x, 2.8f, -0.2f, 0x6f8c9c, 7);

            s.Text(-2.5f, 2.55f, 2.19f, 0, 0.8f, "03:17", 0xff6a5a);
            s.Text(-2.4f, 0.95f, 5.72f, 180, 0.34f, "FICHE 217\nNom : ———\nSOS : 02h47\nEntrée : 03h17", 0x1a1420);
            s.Text(0, 2.75f, 2.12f, 0, 1.1f, "CHAMBRE 217", 0x14202c);

            float[] dx = { -6f, 0f, 6f };
            string[] names = { "A", "B", "C" };
            string[] claims = { "« La sortie est ici. »", "« La sortie n'est pas ici. »", "« La sortie n'est pas\nderrière la porte A. »" };
            var peek = new float[3];
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                s.Text(dx[i], 2.82f, -2.37f, 0, 2.0f, claims[i], 0x140f22).MaxHeight = 0.5f;
                s.Text(dx[i], 2.25f, -2.25f, 0, 0.5f, names[i], 0xfff3d0).MaxHeight = 0.3f;
                s.Add("porte" + names[i], dx[i], 1.3f, -2.4f, () => k == 1 && g.Has("mem2") ? "Descendre l'escalier" : "Ouvrir la porte " + names[k], () =>
                {
                    if (k == 1 && g.Has("mem2")) { g.Goto("ecole", "Chapitre II\nL'école Saint-Yves"); return; }
                    if (!g.Has("anatole")) { g.Say("Anatole", "Hé ! On n'ouvre pas une porte sans avoir salué le défunt. Venez me parler."); return; }
                    g.Say("Moi", "Porte " + names[k] + " : " + claims[k].Replace('\n', ' '));
                    g.Choice("Ouvrir cette porte ?", new[] { "Oui, j'en suis sûr", "Non, je réfléchis encore" }, c =>
                    {
                        if (c != 0) return;
                        Audio.Play("grince");
                        if (k != 1)
                        {
                            peek[k] = 2.6f;
                            Audio.Play("non");
                            g.Say("Moi", k == 0 ? "Un placard à balais. Très sombre. Très fier de lui." : "La morgue. Je referme. Poliment.");
                            g.Say("Anatole", "Si la sortie était là, comptez combien de pancartes diraient vrai. Une seule, j'ai dit. UNE.");
                            return;
                        }
                        g.Say("Moi", "Un escalier. Sur la première marche, un crayon de papier, mâchonné au bout.");
                        g.Do(() => g.Recover(2));
                        g.Say("Anatole", "Bien raisonné. Si vous croisez la mort en bas, dites-lui qu'elle a du retard.");
                    });
                });
            }

            float roomDoor = g.Has("mem1") ? 1 : 0, doorClock = 0;
            s.Dynamic = time =>
            {
                float dt = Math.Max(0, Math.Min(0.05f, time - doorClock)); doorClock = time;
                roomDoor = Toward(roomDoor, g.Has("mem1") ? 1 : 0, dt * 0.6f);
                if (g.Passing < 0 && g.Has("mem2")) Gfx.Box(dx[1], 0.015f, -2.27f, 1.55f, 0.025f, 0.03f, Gfx.Glow(0x9fd0ff)); // on peut sortir
                Door(0, 2, 0x7a5a70, roomDoor);
                if (g.Passing > 0.14f || !g.Has("mem2")) // derrière la porte B : l'escalier vers l'école
                { GL.glPushMatrix(); GL.glTranslatef(dx[1], 0, -2.42f); Beyond.Draw("ecole"); GL.glPopMatrix(); }
                for (int k = 0; k < 3; k++)
                {
                    bool was = peek[k] > 0;
                    peek[k] = Math.Max(0, peek[k] - dt);
                    if (was && peek[k] <= 0) Audio.Play("porte");
                    float try_ = peek[k] > 0 ? (float)Math.Sin(Math.PI * (1 - peek[k] / 2.6f)) * 0.55f : 0;
                    Door(dx[k], -2.34f, k == 0 ? 0x8a4a5a : (k == 1 ? 0x3f7a70 : 0x8a6a3a), k == 1 && g.Passing >= 0 ? g.Passing : try_);
                }
            };
            var odile = new Npc { Name = "Odile", X = 2.3f, Z = 4.6f, Coat = new Col(0xdfe8ee), Hair = new Col(0x6a3a2a), Extra = "robe coiffe lunettes chignon" };
            var anatole = new Npc { Name = "Anatole", X = 9.5f, Z = -0.6f, Coat = new Col(0x8a7ab0), Trousers = new Col(0x8a7ab0), Hair = new Col(0xdedce4), Skin = new Col(0xb9b7a8), Extra = "barbe", Scale = 1.04f };
            s.Npcs.Add(odile); s.Npcs.Add(anatole);

            s.Add("odile", odile.X, 1.5f, odile.Z, () => "Parler à l'infirmière", () =>
            {
                if (!g.Has("odile"))
                {
                    g.Set("odile");
                    g.Say("Odile", "Dix-sept… dix-huit… Ah ! Vous m'avez fait perdre le compte des fissures. Il y en avait dix-huit hier. Dix-neuf avec celle de votre crâne.");
                    g.Say("Moi", "Où suis-je ? Et… qui suis-je ?");
                    g.Say("Odile", "Saint-Aubin, chambre 217. Pour la seconde question, ce n'est pas mon service. Personne sans papiers : un formulaire en moins, c'est délicieux.");
                    g.Say("Odile", "Vos affaires sont dans le casier. Le code, c'est l'heure à laquelle les secours ont reçu votre appel. Quatre chiffres.");
                    g.Say("Odile", "Moi je ne retiens que les nombres qui ne servent à rien. Les autres sont écrits quelque part, débrouillez-vous.");
                }
                else if (!g.Has("mem1")) g.Say("Odile", "L'heure de l'APPEL, pas celle de l'admission. Entre les deux il y a trente minutes, soit mille huit cents secondes. Je les ai comptées.");
                else g.Say("Odile", "Vous partez ? Alors vous ferez un malade de moins, et moi un lit de plus. Deux nombres qui bougent. Quelle nuit.");
            });
            s.Add("fiche", -2.4f, 0.95f, 5.74f, () => "Lire la fiche médicale", () =>
                g.Say("Fiche", "Chambre 217. Nom : (vide). Appel au 112 reçu à 02h47. Admission à 03h17. Observation : amnésie. Dessine sur les draps en dormant."));
            s.Add("casier", 3.3f, 1.2f, 8.6f, () => g.Has("mem1") ? "" : "Ouvrir le casier", () =>
                g.Push(new Keypad(g, "CASIER 217", 4, code =>
                {
                    if (code == "0317") return "Ça, c'est l'heure d'admission…";
                    if (code != "0247") return "Le casier reste fermé.";
                    Audio.Play("porte");
                    g.Do(() => g.Examine("cle", 0, null));
                    g.Say("Moi", "Des clés de voiture. Au bout, un petit bateau de bois… et une minuscule clé qui n'ouvre rien d'ici.");
                    g.Do(() => g.Recover(1));
                    g.Say("Odile", "La porte est ouverte. Si vous croisez M. Anatole dans le couloir, ne le contredisez pas sur son décès : il est susceptible.");
                    return null;
                })));
            s.Add("anatole", anatole.X, 1.5f, anatole.Z, () => "Parler au vieil homme", () =>
            {
                g.Set("anatole");
                if (g.Has("mem2")) { g.Say("Anatole", "Filez. Les escaliers n'attendent pas, surtout ceux qui descendent."); return; }
                g.Say("Anatole", "Moins fort. Je suis mort depuis mardi, et les morts ont l'oreille sensible.");
                g.Say("Anatole", "Vous cherchez la sortie ? Trois portes, trois pancartes. Une seule dit vrai ; les deux autres mentent comme des médecins.");
                g.Say("Anatole", "Moi j'ai essayé les trois au hasard. C'est comme ça que je suis mort. Enfin… c'est une des versions.");
            });
            return s;
        }

        // ================================================================ la gare
        static Scene Station(Game g)
        {
            var s = new Scene
            {
                Title = "La gare des Heures", Music = "gare", Ambience = "vent", Backdrop = Art.Backdrop("gare"),
                Fog = new Col(0x0a2029), Ambient = new Col(0x30505a), Moon = new Col(0x3c6670),
                SpawnX = 11, SpawnZ = 5, SpawnYaw = -75, MinX = -13, MaxX = 13, MinZ = -2.8f, MaxZ = 8
            };
            s.Static += () =>
            {
                for (int x = -20; x < 20; x++)
                    for (int z = -3; z < 9; z += 2)
                        Gfx.Floor(x, z, x + 1, z + 2, 0, new Col(((x + z / 2) & 1) == 0 ? 0x4a5560 : 0x566270));
                Gfx.Floor(-40, -30, 40, -3, -0.7f, new Col(0x14242a));
                Gfx.Box(0, -0.35f, -3.05f, 44, 0.7f, 0.2f, new Col(0x2c353d));
                Gfx.Box(0, 0.02f, -2.6f, 40, 0.02f, 0.22f, new Col(0xe0c050));
                foreach (float z in new[] { -4.3f, -5.8f }) Gfx.Box(0, -0.55f, z, 60, 0.12f, 0.1f, new Col(0x9aa4b0));
                for (float x = -30; x < 30; x += 1.1f) Gfx.Box(x, -0.65f, -5.05f, 0.35f, 0.08f, 2.4f, new Col(0x4a3628));
                Gfx.Box(0, 2, 8.4f, 30, 4, 0.5f, new Col(0x6a4a52));
                for (int i = -5; i <= 5; i++)
                {
                    Gfx.Box(i * 2.6f, 2.1f, 8.12f, 1.1f, 1.5f, 0.05f, i % 3 == 0 ? Gfx.Glow(0xffc870) : new Col(0x1c2740));
                    Gfx.Box(i * 2.6f, 2.95f, 8.1f, 1.3f, 0.15f, 0.12f, new Col(0x9a7a70));
                }
                Gfx.Box(0, 4.15f, 7.6f, 30, 0.25f, 2.2f, new Col(0x2a2d40));
                Props.LampPost(-11, -1.5f); Props.LampPost(-4, -1.5f); Props.LampPost(4, -1.5f); Props.LampPost(11, -1.5f);
                Props.Bench(2.5f, 6.4f);
                // horloge
                Gfx.Cyl(0, 0, -1.5f, 0.1f, 0.07f, 2.6f, new Col(0x22303a), 10);
                GL.glPushMatrix(); GL.glTranslatef(0, 3.2f, -1.5f); GL.glRotatef(90, 1, 0, 0);
                Gfx.Cyl(0, -0.12f, 0, 0.75f, 0.75f, 0.24f, new Col(0x22303a), 28);
                Gfx.Cyl(0, 0.1f, 0, 0.66f, 0.66f, 0.04f, Gfx.Glow(0xf4ecd4), 28);
                GL.glPopMatrix();
                // billet
                Gfx.Box(2.1f, 0.54f, 6.3f, 0.34f, 0.02f, 0.18f, Gfx.Glow(0xf2b866), 12);
                // baraque de Mme Sibylle
                var v = new Col(0x4a2660);
                Gfx.Box(-8, 1.5f, 5.0f, 2.6f, 3f, 0.2f, v);
                foreach (int side in new[] { -1, 1 }) Gfx.Box(-8 + side * 1.25f, 1.5f, 3.9f, 0.14f, 3f, 2.4f, v);
                Gfx.Box(-8, 3.1f, 3.9f, 2.9f, 0.2f, 2.7f, new Col(0x8a2846));
                Gfx.Box(-8, 0.85f, 2.85f, 2.4f, 0.14f, 0.55f, new Col(0x8a2846));
                Gfx.Sphere(-7.5f, 1.12f, 2.85f, 0.2f, 0.2f, 0.2f, Gfx.Glow(0x8ff5dd));
            };
            s.Solid(-8, 3.9f, 2.9f, 2.5f); s.Solid(0, -1.5f, 0.3f, 0.3f); s.Solid(2.5f, 6.5f, 2.2f, 0.6f);
            foreach (float x in new[] { -11f, -4f, 4f, 11f }) { s.Light(x, 3.4f, -1.4f, 0xc9a060, 10); s.Solid(x, -1.5f, 0.3f, 0.3f); }
            s.Light(-7.6f, 2.2f, 2.9f, 0x9a50c0, 5);
            s.Text(0, 4.62f, 6.4f, 180, 5f, "GARE DES HEURES", 0xffe2a0);
            s.Text(-8, 2.75f, 2.62f, 180, 2.2f, "PASSÉ LU SUR PLACE", 0x8ff5dd);
            var rebours = new Npc { Name = "M. Rebours", X = 6, Z = 2.5f, Coat = new Col(0x2f5a8a), Hair = new Col(0x3a2a20), Extra = "casquette", Scale = 1.08f };
            var sibylle = new Npc { Name = "Mme Sibylle", X = -8, Z = 3.7f, Coat = new Col(0x7a2a7a), Hair = new Col(0x1a1220), Extra = "robe turban", BaseY = 0 };
            s.Npcs.Add(rebours); s.Npcs.Add(sibylle);

            float trainX = g.Has("mem4") ? 0 : -60;
            float clockShown = g.Has("mem3") ? 23 * 60 + 5 : 4 * 60 + 40;
            s.Dynamic = time =>
            {
                float minutes = g.Has("mem3") ? 23 * 60 + 5 : clockShown;
                GL.glPushMatrix(); GL.glTranslatef(0, 3.2f, -1.34f);
                for (int i = 0; i < 12; i++) { GL.glPushMatrix(); GL.glRotatef(-i * 30, 0, 0, 1); Gfx.Box(0, 0.55f, 0, 0.035f, 0.11f, 0.01f, Gfx.Glow(0x22303a)); GL.glPopMatrix(); }
                GL.glPushMatrix(); GL.glRotatef(-(minutes % 720) / 2f, 0, 0, 1); Gfx.Box(0, 0.17f, 0.01f, 0.07f, 0.38f, 0.01f, Gfx.Glow(0x14101c)); GL.glPopMatrix();
                GL.glPushMatrix(); GL.glRotatef(-(minutes % 60) * 6, 0, 0, 1); Gfx.Box(0, 0.26f, 0.02f, 0.04f, 0.56f, 0.01f, Gfx.Glow(0x8a2846)); GL.glPopMatrix();
                GL.glPopMatrix();
                if (g.Has("mem4"))
                {
                    trainX += (0 - trainX) * 0.025f;
                    for (int w = -2; w <= 2; w++)
                    {
                        float x = trainX + w * 7.2f;
                        if (w != 0) Shapes.Soft(x, 1.2f, -4.9f, 6.9f, 2.6f, 2.3f, 0.3f, new Col(0x28505c));
                        else // la voiture où l'on monte : une vraie embrasure
                        {
                            foreach (int k in new[] { -1, 1 }) Shapes.Soft(x + k * 2.035f, 1.2f, -4.9f, 2.83f, 2.6f, 2.3f, 0.14f, new Col(0x2f6a6a));
                            Gfx.Box(x, 2.3f, -4.9f, 1.236f, 0.4f, 2.27f, new Col(0x2f6a6a));
                            Gfx.Box(x, -0.05f, -4.9f, 1.236f, 0.1f, 2.27f, new Col(0x3a2a28));
                        }
                        Shapes.Soft(x, 2.56f, -4.9f, 6.7f, 0.34f, 1.9f, 0.16f, new Col(0x1c2a34));
                        foreach (float band in new[] { 0.62f, 2.14f })
                            if (w == 0 && band < 1) foreach (int k in new[] { -1, 1 }) Gfx.Box(x + k * 1.93f, band, -3.74f, 2.64f, 0.07f, 0.02f, new Col(0xd9a04a));
                            else Gfx.Box(x, band, -3.74f, 6.5f, 0.07f, 0.02f, new Col(0xd9a04a));
                        for (int i = -2; i <= 2; i++)
                            if (!(w == 0 && i == 0))
                            {
                                Shapes.Soft(x + i * 1.3f, 1.55f, -3.745f, 1.0f, 0.9f, 0.03f, 0.012f, new Col(0x1c2a34));
                                Gfx.Box(x + i * 1.3f, 1.55f, -3.72f, 0.85f, 0.75f, 0.02f, Gfx.Glow(0xffd98a));
                                Gfx.Box(x + i * 1.3f, 1.55f, -3.705f, 0.035f, 0.75f, 0.01f, new Col(0x1c2a34));
                            }
                        if (w == 0)
                        {
                            GL.glPushMatrix(); GL.glTranslatef(x, 0, -3.75f); Beyond.Compartment(); GL.glPopMatrix();
                            // comme un vrai train : les battants sortent, puis coulissent devant le flanc
                            float moving = Passage.Swing(Math.Max(0, g.Passing));
                            float outward = Passage.DoorOut(moving), gap = Passage.DoorSlide(moving) * 0.6f, dz = outward * 0.15f;
                            foreach (int k in new[] { -1, 1 })
                            {
                                Gfx.Box(x + k * (0.3f + gap), 1.05f, -3.71f + dz, 0.6f, 2.1f, 0.04f, new Col(0x3a7a7a));
                                Gfx.Box(x + k * (0.3f + gap), 1.55f, -3.685f + dz, 0.34f, 0.6f, 0.008f, Gfx.Glow(0xffd98a));
                                Gfx.Box(x + k * (0.012f + gap), 1.05f, -3.688f + dz, 0.016f, 2.1f, 0.008f, new Col(0x14181f)); // le joint
                            }
                            float turned = Math.Max(0, Math.Min(1, g.Passing / 0.14f)) * 40; // la poignee
                            GL.glPushMatrix(); GL.glTranslatef(x + 0.09f + gap, 1.15f, -3.68f + dz);
                            Gfx.Box(0.02f, 0, 0, 0.09f, 0.2f, 0.02f, new Col(0x22303a));
                            GL.glRotatef(-turned, 0, 0, 1);
                            Shapes.Rod(0, 0, 0, 0, 0, 0.04f, 0.018f, Gfx.Glow(0xf2c14e));
                            Shapes.Rod(0, 0, 0.04f, 0.17f, 0, 0.04f, 0.02f, Gfx.Glow(0xf2c14e));
                            GL.glPopMatrix();
                            foreach (int k in new[] { -1, 1 }) Shapes.Rod(x + k * 0.74f, 0.5f, -3.66f, x + k * 0.74f, 1.7f, -3.66f, 0.028f, new Col(0xd9a04a));
                        }
                        foreach (float off in new[] { -2.6f, -1.6f, 1.6f, 2.6f }) // roues
                        {
                            GL.glPushMatrix(); GL.glTranslatef(x + off, -0.2f, -3.9f); GL.glRotatef(90, 1, 0, 0);
                            Gfx.Cyl(0, -0.08f, 0, 0.36f, 0.36f, 0.16f, new Col(0x14181f), 16);
                            Gfx.Cyl(0, -0.1f, 0, 0.12f, 0.12f, 0.2f, new Col(0x9aa4b0), 10);
                            GL.glPopMatrix();
                        }
                        Shapes.Rod(x + 3.45f, 0.4f, -4.9f, x + 3.75f, 0.4f, -4.9f, 0.1f, new Col(0x14181f));
                    }
                }
            };

            s.Add("billet", 2.1f, 0.6f, 6.3f, () => "Lire le billet", () =>
            {
                g.Set("billet");
                g.Say("Billet", "PORT-LANOË → PARIS. Aller simple, un voyageur. Départ : quarante minutes avant minuit moins le quart.");
                g.Say("Moi", "Port-Lanoë. Ce nom me serre la gorge.");
            });
            s.Add("rebours", rebours.X, 1.6f, rebours.Z, () => "Parler au chef de gare", () =>
            {
                if (g.Has("mem4")) { g.Say("M. Rebours", "Bonjour ! Enchanté ! Vous ne me connaissez pas encore, mais moi je vais beaucoup vous regretter."); return; }
                if (g.Has("mem3")) { g.Say("M. Rebours", "De rien ! Non, merci à vous. Enfin, merci d'avance. Enfin, d'après. La dame violette vous attendait déjà demain."); return; }
                g.Say("M. Rebours", "Au revoir ! Ce fut un plaisir.");
                g.Say("M. Rebours", "Comment ? Vous arrivez ? Pardon. Je vis à rebours : j'ai déjà vécu notre conversation, mais en partant de la fin.");
                g.Say("M. Rebours", "Vous me remercierez d'avoir conseillé de remettre l'horloge à l'heure de votre départ. De rien. C'était écrit sur votre billet, sur le banc.");
            });
            s.Add("horloge", 0, 2.4f, -1.5f, () => g.Has("mem3") ? "" : "Régler l'horloge", () =>
                g.Push(new ClockPuzzle(g, (h, m) =>
                {
                    clockShown = h * 60 + m;
                    if (h != 23 || m != 5) return "Les aiguilles tressaillent, puis rien. Ce n'est pas la bonne heure.";
                    g.Say("Moi", "Tic. La gare entière retient son souffle. Une valise, un carton à dessin trop grand pour moi…");
                    g.Do(() => g.Recover(3));
                    return null;
                })));
            s.Add("sibylle", sibylle.X, 1.5f, 3.2f, () => "Consulter Mme Sibylle", () =>
            {
                if (g.Has("mem4")) { g.Say("Mme Sibylle", "Le train de nuit vous ramène, ne le faites pas attendre : il est susceptible, et moi je suis tendre."); return; }
                if (!g.Has("mem3")) { g.Say("Mme Sibylle", "Sans l'heure juste, mon petit, je ne lis qu'à moitié. Allez voir l'horloge, puis revenez m'écouter rimer."); return; }
                g.Say("Mme Sibylle", "Trois questions pour la boule, trois réponses sans détour, et je vous rends un soir, un quai, et un amour.");
                Action<string, string[], int, Action> riddle = (q, a, good, next) => g.Choice(q, a, i =>
                {
                    if (i == good) { Audio.Play("clic"); next(); return; }
                    Audio.Play("non");
                    g.Say("Mme Sibylle", "Faux ! La boule se trouble, la nuit fait la moue. Recommençons depuis le début, voulez-vous ?");
                });
                riddle("« Plus on m'enlève, plus je suis grand. »", new[] { "Le silence", "Le trou", "L'arbre" }, 1, () =>
                riddle("« J'ai des villes sans maisons et des mers sans eau. »", new[] { "Un rêve", "Un désert", "Une carte" }, 2, () =>
                riddle("« Je parle sans bouche, je voyage avec un timbre, et certains ne m'envoient jamais. »", new[] { "Une carte postale", "Un coup de fil", "Une bouteille à la mer" }, 0, () =>
                {
                    g.Say("Mme Sibylle", "Celle-là, vous la saviez par cœur, et c'est bien là le malheur.");
                    g.Say("Voix de femme", "Envoie-moi une carte. Une seule. Pas quand tu seras riche. Quand tu seras heureux.");
                    g.Do(() => g.Recover(4));
                    g.Say("Mme Sibylle", "Entendez ? Le train siffle. Il remonte vers la mer. Montez, mon joli, et cessez de vous taire.");
                    g.Do(() => Audio.Play("klaxon", 0.6f));
                })));
            });
            s.Add("train", 0, 1.3f, -3.4f, () => g.Has("mem4") ? "Monter dans le train" : "", () => g.Goto("chambre", "Chapitre IV\nSous les toits de Paris"));
            s.Items[s.Items.Count - 1].Reach = 3f;
            return s;
        }

        // ================================================================ le port
        static Scene Harbour(Game g)
        {
            var s = new Scene
            {
                Title = "Port-Lanoë", Music = "berceuse", Ambience = "mer", Backdrop = Art.Backdrop("port"),
                Fog = new Col(0x1a1638), Ambient = new Col(0x46406c), Moon = new Col(0x5a5694), FogDensity = 0.012f,
                SpawnX = 11, SpawnZ = 7, SpawnYaw = -65, MinX = -13, MaxX = 13, MinZ = -5.6f, MaxZ = 10
            };
            s.Static += () =>
            {
                for (int x = -15; x < 15; x++)
                    for (int z = -3; z < 6; z++)
                        Gfx.Floor(x, z * 2, x + 1, z * 2 + 2, 0, new Col(((x * 7 + z * 3) & 3) == 0 ? 0x5a506c : 0x655a76));
                Gfx.Box(0, -0.5f, -6.1f, 30, 1f, 0.2f, new Col(0x3a3450));
                for (float x = -13; x <= 13; x += 3.7f) Gfx.Cyl(x, -0.4f, -5.85f, 0.14f, 0.12f, 0.95f, new Col(0x4a3430), 8);
                Props.House(-10, 12.5f, 4, 3.2f, 0x8a7a9a, 0x7a3044, 1);
                Props.House(-5, 13f, 4.5f, 4.2f, 0x5a7a8a, 0x3a2a50, 2);
                Props.House(0.5f, 12.5f, 3.8f, 2.8f, 0xa88a80, 0x44305a, 3);
                Props.House(6, 13f, 5, 3.8f, 0x6a6a9a, 0x7a3044, 0);
                Props.House(12, 12.5f, 4.5f, 3f, 0x8a6a70, 0x2a3a58, 1);
                Props.LampPost(-9, 9); Props.LampPost(3.5f, 9); Props.LampPost(10, -3);
                // le bateau du capitaine, à sec
                Shapes.Hull(-7, 0, 2.5f, 3.8f, 0.55f, 2.1f, new Col(0x7a3a30), false);
                Gfx.Cyl(-8.1f, 0, 2.5f, 0.09f, 0.05f, 3.7f, new Col(0x6a4a38), 10);
                Shapes.Rod(-8.1f, 3.15f, 2.5f, -7.0f, 3.1f, 2.5f, 0.035f, new Col(0x6a4a38));
                if (GL.Rec == null) Gfx.Box(-7.55f, 2.45f, 2.5f, 0.95f, 1.25f, 0.025f, new Col(0xc9c0d8)); // Godot a sa voile qui bat
                if (GL.Rec == null) Gfx.Box(-7.7f, 2.2f, 2.5f, 0.28f, 0.24f, 0.04f, new Col(0xbcb2d0), 0); // pièce cousue
                Shapes.Rod(-8.1f, 3.6f, 2.5f, -5.2f, 0.85f, 2.5f, 0.008f, new Col(0xc8a870));
                Gfx.Box(-7.92f, 3.55f, 2.5f, 0.34f, 0.2f, 0.015f, new Col(0xd8434f));
                Shapes.Ring(-6.4f, 0.4f, 1.42f, 0.19f, 0.055f, new Col(0xece6da), 0, 16); // bouée de sauvetage
                Shapes.Ring(-5.9f, 0.82f, 2.5f, 0.2f, 0.022f, new Col(0x6a4a38), 2, 16);  // barre à roue
                for (int i = 0; i < 4; i++)
                    Shapes.Rod(-5.9f, 0.82f - (float)Math.Sin(i * 0.785f) * 0.27f, 2.5f - (float)Math.Cos(i * 0.785f) * 0.27f, -5.9f, 0.82f + (float)Math.Sin(i * 0.785f) * 0.27f, 2.5f + (float)Math.Cos(i * 0.785f) * 0.27f, 0.015f, new Col(0x6a4a38));
                Shapes.Rod(-5.9f, 0, 2.5f, -5.9f, 0.82f, 2.5f, 0.035f, new Col(0x6a4a38));
                // portique des cloches
                var wood = new Col(0x6a4636);
                Gfx.Box(-2.3f, 1.25f, 4, 0.18f, 2.5f, 0.18f, wood); Gfx.Box(2.3f, 1.25f, 4, 0.18f, 2.5f, 0.18f, wood);
                Gfx.Box(0, 2.55f, 4, 5f, 0.18f, 0.22f, wood);
                // poste d'amarrage vide
                Gfx.Cyl(0, 0, -5.2f, 0.09f, 0.09f, 1.1f, wood, 8);
                Gfx.Box(0, 1.25f, -5.2f, 1.5f, 0.5f, 0.1f, new Col(0x2a2440));
                // chemin vers la maison
                Gfx.Box(-12.7f, 1.3f, 5.2f, 0.2f, 2.6f, 0.2f, wood); Gfx.Box(-12.7f, 1.3f, 7.2f, 0.2f, 2.6f, 0.2f, wood);
                Gfx.Box(-12.7f, 2.65f, 6.2f, 0.24f, 0.2f, 2.4f, wood);
                // le chemin du phare, derrière le portillon
                Beyond.LighthousePath();
            };
            foreach (float x in new[] { -9f, 3.5f }) s.Solid(x, 9, 0.3f, 0.3f);
            s.Solid(10, -3, 0.3f, 0.3f); s.Solid(-7.2f, 2.5f, 3.6f, 2.1f);
            s.Solid(-2.3f, 4, 0.2f, 0.2f); s.Solid(2.3f, 4, 0.2f, 0.2f); s.Solid(0, -5.2f, 0.2f, 0.2f);
            s.Light(-9, 3.4f, 9, 0xd0a060, 11); s.Light(3.5f, 3.4f, 9, 0xd0a060, 11); s.Light(10, 3.4f, -3, 0xc89050, 10);
            s.Light(-6.5f, 2.4f, 0.8f, 0x6080c0, 7); s.Light(0, 3.2f, 3, 0x9a80b0, 6); s.Light(Beyond.TowerX + 1.8f, 8.3f, Beyond.TowerZ, 0xffe58a, 18);

            var captain = new Npc { Name = "Capitaine Brume", X = -6.8f, Z = 2.5f, BaseY = 0.1f, Coat = new Col(0x23345a), Hair = new Col(0xcfccc6), Extra = "barbe casquette", Scale = 1.1f };
            var tina = new Npc { Name = "Léontine", X = 6.2f, Z = 2, Coat = new Col(0xc8506a), Hair = new Col(0x2a1a14), Extra = "robe chignon", Scale = 0.95f };
            var tin = new Npc { Name = "Léontin", X = 7.6f, Z = 2, Coat = new Col(0x3a9a8a), Hair = new Col(0x2a1a14), Extra = "chapeau", Scale = 0.95f };
            s.Npcs.Add(captain); s.Npcs.Add(tina); s.Npcs.Add(tin);

            string[] letters = { "T", "I", "E", "L", "O", "E" };
            float[,] pos = { { -11, -4.4f }, { -3.6f, -4.6f }, { 4.4f, -4.4f }, { 11.5f, 6.8f }, { -11, 8 }, { 2.8f, 7.4f } };
            var buoys = new List<Sign>();
            for (int i = 0; i < 6; i++)
            {
                float x = pos[i, 0], z = pos[i, 1];
                string letter = letters[i];
                s.Static += () =>
                {
                    Gfx.Cyl(x, 0, z, 0.34f, 0.22f, 0.55f, new Col(0xd8434f), 12);
                    Gfx.Cyl(x, 0.55f, z, 0.22f, 0.1f, 0.25f, new Col(0xece6da), 12);
                    Gfx.Sphere(x, 0.88f, z, 0.09f, 0.09f, 0.09f, Gfx.Glow(0xffd070), 8);
                };
                s.Solid(x, z, 0.5f, 0.5f);
                var sign = s.Text(x, 1.3f, z, 0, 0.3f, letter, 0xfff3a0);
                sign.MaxHeight = 0.55f;
                buoys.Add(sign);
            }
            s.Text(-12.55f, 3.0f, 6.2f, 90, 2f, "CHEMIN DU PHARE", 0xffe2a0);
            var plaque = new Sign { X = 0, Y = 1.25f, Z = -5.13f, Width = 1.35f, Ink = new Col(0xfff3d0), Text = () => g.Has("mem5") ? "L'ÉTOILE" : "? ? ? ? ? ?" };
            s.Signs.Add(plaque);

            var song = new[] { 0, 1, 0, 2, 3 };
            var played = new List<int>();
            var swing = new float[4];
            int[] colors = { 0x4a8aff, 0xffd23f, 0xe8485a, 0x9a5ae0 };
            string[] colorNames = { "bleue", "jaune", "rouge", "violette" };
            float lastT = 0;
            s.Dynamic = time =>
            {
                float dt = Math.Max(0, Math.Min(0.1f, time - lastT)); lastT = time;
                Gfx.Material(10);
                for (int k = -7; k < 0; k++) // la mer, en bandes qui respirent
                    for (int i = -12; i < 12; i++)
                    {
                        float y = -0.55f + (float)Math.Sin(time * 1.2 + i * 0.8 + k) * 0.08f;
                        Gfx.Floor(i * 3, -6 + k * 3, i * 3 + 3, -3 + k * 3, y, new Col(((i + k) & 1) == 0 ? 0x22386a : 0x2a447a));
                    }
                Gfx.Material(0);
                for (int i = 0; i < 4; i++)
                {
                    swing[i] = Math.Max(0, swing[i] - dt);
                    GL.glPushMatrix();
                    GL.glTranslatef(-1.5f + i, 2.45f, 4);
                    GL.glRotatef((float)Math.Sin(time * 9) * swing[i] * 22, 1, 0, 0);
                    var c = swing[i] > 0 ? Gfx.Glow(colors[i]) : new Col(colors[i]);
                    Gfx.Cyl(0, -0.35f, 0, 0.02f, 0.02f, 0.35f, new Col(0x2a2a30), 6);
                    Gfx.Cyl(0, -0.85f, 0, 0.36f, 0.13f, 0.5f, c, 14);
                    Gfx.Sphere(0, -0.92f, 0, 0.09f, 0.09f, 0.09f, new Col(0x2a2a30), 8);
                    GL.glPopMatrix();
                }
                if (g.Has("mem5")) // L'Étoile est revenue
                {
                    float bob = (float)Math.Sin(time) * 0.08f;
                    Shapes.Hull(0, -0.5f + bob, -8, 4.0f, 0.65f, 1.5f, new Col(0x2f5a9a), true);
                    Gfx.Cyl(0, -0.2f + bob, -8, 0.07f, 0.035f, 3.6f, new Col(0x7a5a40), 10);
                    Shapes.Rod(0, 0.75f + bob, -8, 1.45f, 0.75f + bob, -8, 0.03f, new Col(0x7a5a40));
                    for (int i = 0; i < 11 && GL.Rec == null; i++) // voile triangulaire
                        Gfx.Box(0.05f + (1.4f - i * 0.125f) / 2, 0.87f + i * 0.21f + bob, -8, 1.4f - i * 0.125f, 0.215f, 0.025f, new Col(0xe0d8ee));
                    Shapes.Ball(0, 3.5f + bob, -8, 0.14f, Gfx.Glow(0xfff0a0));
                }
                float gateSwing = Passage.Swing(Math.Max(0, g.Passing)) * 100;
                foreach (int k in new[] { -1, 1 })
                {
                    GL.glPushMatrix(); GL.glTranslatef(-12.7f, 0, 6.2f + k * 0.9f); GL.glRotatef(k * gateSwing, 0, 1, 0);
                    var oak = new Col(0x7a5238);
                    Gfx.Material(1);
                    for (int i = 0; i < 6; i++) Shapes.Soft(0, 0.62f + (i % 3) * 0.02f, -k * (0.08f + i * 0.145f), 0.05f, 1.1f, 0.11f, 0.018f, oak.Mul(0.9f + (i % 2) * 0.15f));
                    foreach (float y in new[] { 0.3f, 0.95f }) Shapes.Soft(0.035f, y, -k * 0.45f, 0.035f, 0.09f, 0.88f, 0.012f, oak.Mul(0.7f));
                    Gfx.Material(0);
                    if (k < 0) // le loquet, cote main droite
                    {
                        float turned = Math.Max(0, Math.Min(1, g.Passing / 0.14f)) * 35;
                        GL.glTranslatef(0.05f, 0.98f, 0.72f);
                        GL.glRotatef(turned, 1, 0, 0);
                        Shapes.Rod(0, 0, 0, 0.05f, 0, 0, 0.016f, new Col(0x3a3e54));
                        Shapes.Rod(0.05f, 0, 0, 0.05f, 0, 0.16f, 0.022f, Gfx.Glow(0xf2c14e));
                    }
                    else Shapes.Ball(0.07f, 0.78f, -k * 0.78f, 0.035f, new Col(0x3a3e54), 8);
                    GL.glPopMatrix();
                }
#if !GODOT // Godot projette un vrai faisceau
                double beam = time * 0.6;
                Gfx.Color(Gfx.Glow(0xffe9a0));
                GL.glDepthMask(false);
                GL.glBegin(GL.LINES);
                for (int i = -3; i <= 3; i++)
                {
                    GL.glVertex3f(Beyond.TowerX, 8.2f, Beyond.TowerZ);
                    GL.glVertex3f(Beyond.TowerX + (float)Math.Cos(beam + i * 0.015) * 30, 8.2f + i * 0.12f, Beyond.TowerZ + (float)Math.Sin(beam + i * 0.015) * 30);
                }
                GL.glEnd();
                GL.glDepthMask(true);
#endif
                foreach (var b in buoys) b.Yaw = (float)(Math.Atan2(s.Cam.X - b.X, s.Cam.Z - b.Z) * 180 / Math.PI);
            };

            s.Add("capitaine", captain.X, 1.6f, captain.Z, () => "Parler au capitaine", () =>
            {
                if (g.Has("mem6")) { g.Say("Capitaine Brume", "La marée monte enfin sous ma quille. Filez par le chemin du phare, matelot. On vous attend au sec."); return; }
                if (g.Has("mem5")) { g.Say("Capitaine Brume", "Le père est nommé. Reste la mère : sa chanson est pendue là, en quatre cloches. Les jumeaux en savent chacun un bout."); return; }
                g.Say("Capitaine Brume", "Mon navire n'a pas échoué, notez bien. C'est la mer qui est partie. Moi je reste à la barre, par politesse, en attendant qu'elle revienne sous mes pieds.");
                g.Say("Capitaine Brume", "Un autre bateau manque au ponton. Celui-là portait le nom de ce qu'on suit pour rentrer quand il fait tout noir et que le phare boude.");
                g.Say("Capitaine Brume", "La tempête a épelé son nom n'importe comment : les lettres flottent sur les six bouées. Remettez-les d'aplomb sur la plaque vide.");
            });
            s.Add("plaque", 0, 1.25f, -5.2f, () => g.Has("mem5") ? "" : "Écrire le nom sur la plaque", () =>
                g.Push(new TextPrompt(g, "Quel était le nom du bateau ?", "Six lettres, sur les six bouées.", 14, text =>
                {
                    string n = Game.Normalize(text);
                    if (n != "ETOILE" && n != "LETOILE") return "La plaque reste muette.";
                    g.Say("Moi", "L'Étoile. Des mains énormes qui sentent le gazole et le sel. « Tiens la barre, moussaillon. »");
                    g.Do(() => g.Recover(5));
                    return null;
                })));
            Action sing = () =>
            {
                for (int i = 0; i < song.Length; i++)
                {
                    int note = song[i];
                    g.Later(0.3f + i * 0.65f, () => { Audio.Play("cloche" + note); swing[note] = 1; });
                }
            };
            Action twins = () =>
            {
                g.Set("jumeaux");
                if (g.Has("mem6")) { g.Say("Léontine", "Pour une fois, nous sommes d'accord : c'était juste."); g.Say("Léontin", "Pour une fois, elle ne ment pas."); return; }
                g.Say("Léontine", "Moi je sais le début : la mer, puis la lampe du phare, puis la mer encore.");
                g.Say("Léontin", "Elle ment quand elle dit qu'elle sait tout. Moi je sais la fin : la joue qu'on embrasse, et puis la nuit.");
                g.Say("Léontine", "Il dit vrai quand il prétend que je mens sur ce que je n'ai pas dit. Bleu comme la mer, jaune comme la lampe…");
                g.Say("Léontin", "…rouge comme la joue, violet comme la nuit. Tendez l'oreille, on vous la sonne une fois.");
                g.Do(sing);
            };
            s.Add("leontine", tina.X, 1.4f, tina.Z, () => "Parler à Léontine", twins);
            s.Add("leontin", tin.X, 1.4f, tin.Z, () => "Parler à Léontin", twins);
            for (int i = 0; i < 4; i++)
            {
                int note = i;
                var bell = s.Add("cloche" + i, -1.5f + i, 1.75f, 4, () => "Sonner la cloche " + colorNames[note], () =>
                {
                    Audio.Play("cloche" + note); swing[note] = 1;
                    if (g.Has("mem6")) return;
                    if (!g.Has("mem5")) { g.Toast("La cloche sonne seule. Le capitaine dit : d'abord le père, ensuite la chanson."); return; }
                    played.Add(note);
                    bool ok = true;
                    for (int k = 0; k < played.Count; k++) if (played[k] != song[k]) ok = false;
                    if (!ok)
                    {
                        played.Clear();
                        if (note == song[0]) played.Add(note);
                        else { g.Toast("La mélodie se brise. Il faut reprendre depuis le début."); Audio.Play("non", 0.5f); }
                        return;
                    }
                    g.Toast(new string('♪', played.Count));
                    if (played.Count < song.Length) return;
                    played.Clear();
                    g.Say("Voix de femme", "… dors, mon grand, la lampe veille, la mer ne montera pas jusqu'ici…");
                    g.Do(() => g.Recover(6));
                    g.Say("Moi", "La maison. En haut du chemin du phare. Elle est là.");
                });
                bell.Reach = 2.2f;
            }
            s.Add("chemin", -12.6f, 1.4f, 6.2f, () => g.Has("mem6") ? "Monter vers la maison" : "Regarder le chemin", () =>
            {
                if (g.Has("mem6")) g.Goto("phare", "Chapitre VIII\nLe gardien et la mouette");
                else g.Say("Moi", "Mes jambes refusent. Pas encore. Il me manque des choses avant de frapper à cette porte.");
            });
            return s;
        }

        // ================================================================ la maison
        static Scene Home(Game g)
        {
            var s = new Scene
            {
                Title = "La maison", Music = "berceuse", Ambience = "mer", Backdrop = Art.Backdrop("maison"),
                Fog = new Col(0x1c1430), Ambient = new Col(0x58446a), Moon = new Col(0x3c3864), FogDensity = 0.008f,
                SpawnX = 0, SpawnZ = 4.6f, SpawnYaw = 0, MinX = -6, MaxX = 6, MinZ = -5, MaxZ = 6
            };
            s.Static += () =>
            {
                for (int i = -20; i < 20; i++) Gfx.Floor(i * 0.3f, -5, i * 0.3f + 0.3f, 6, 0, new Col((i & 1) == 0 ? 0x7a4e3c : 0x6c4434));
                Gfx.Floor(-6, -5, 6, 6, 3.2f, new Col(0x4a3450));
                Gfx.Floor(-2.6f, -1.6f, 2.6f, 2.2f, 0.01f, new Col(0x8a3a52));
                Gfx.Floor(-2.2f, -1.2f, 2.2f, 1.8f, 0.02f, new Col(0xb06a5a));
                // table et lampe
                Furnish.Table(3.4f, -2.6f, 1.6f, 1.1f, 0.825f, new Col(0x9a6a48));
                Gfx.Box(3.2f, 0.86f, -2.5f, 0.45f, 0.01f, 0.3f, Gfx.Glow(0xf0e8d0), 12);
                // la lampe à la fenêtre
                Gfx.Box(0, 1.14f, -4.75f, 0.6f, 0.08f, 0.45f, new Col(0x6a4430));
                Gfx.Cyl(0, 1.18f, -4.75f, 0.14f, 0.08f, 0.3f, new Col(0xb88a40), 12);
                Gfx.Sphere(0, 1.68f, -4.75f, 0.2f, 0.24f, 0.2f, Gfx.Glow(0xffd27a));
                Furnish.Commode(-5.4f, -2);
                Furnish.Fireplace(5.7f, 1.5f);
                Furnish.Armchair(3.6f, 3.6f);
                Furnish.Table(-4.6f, 3.5f, 1.3f, 0.6f, 0.77f, new Col(0x9a6a48));
                Furnish.SewingMachine(-4.6f, 0.795f, 3.5f);
                // mes dessins aux murs
                var r = new Random(11);
                for (int i = 0; i < 9; i++)
                {
                    float z = -3.8f + i * 1.05f, y = 1.75f + (float)r.NextDouble() * 0.7f;
                    Gfx.Box(-5.88f, y, z, 0.02f, 0.5f, 0.66f, Gfx.Glow(0xe4dcc6));
                    Gfx.Box(-5.86f, y - 0.06f, z, 0.02f, 0.26f, 0.07f, Gfx.Glow(0x4a4668)); Gfx.Box(-5.86f, y + 0.11f, z, 0.02f, 0.07f, 0.1f, Gfx.Glow(0xe0a830));
                    Gfx.Box(-5.86f, y - 0.19f, z, 0.02f, 0.02f, 0.5f, Gfx.Glow(0x3a5a8a));
                }
            };
            const int w = 0xc99a80;
            Wall(s, -6.2f, -5, -6, 6, w); Wall(s, 6, -5, 6.2f, 6, w);
            Wall(s, -6, 6, 6, 6.2f, w);
            Wall(s, -6, -5.2f, 6, -5, w, true);
            s.Solid(3.4f, -2.6f, 1.6f, 1.1f); s.Solid(-5.4f, -2, 1.0f, 1.8f); s.Solid(3.6f, 3.7f, 1.2f, 1.2f); s.Solid(-4.6f, 3.5f, 1.3f, 0.6f);
            s.Light(0, 1.7f, -4.2f, 0xa87038, 9);
            s.Light(5, 0.8f, 1.5f, 0x944628, 7);
            s.Light(-2, 2.9f, 1, 0x7a5a78, 9);
            var child = new Npc { Name = "L'enfant", X = 1.3f, Z = -0.8f, Coat = new Col(0xe0b030), Hair = new Col(0x3a2418), Trousers = new Col(0x2f4a7a), Scale = 0.66f, Extra = Gender.Female ? "robe longs" : "" };
            s.Npcs.Add(child);
            s.Dynamic = time =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float f = 0.2f + (float)Math.Abs(Math.Sin(time * 5 + i * 1.9)) * 0.25f;
                    Gfx.Cyl(5.35f, 0.15f, 1.1f + i * 0.2f, 0.1f, 0.01f, f, Gfx.Glow(i % 2 == 0 ? 0xff8a30 : 0xffd040), 8);
                }
            };
            s.Text(-5.83f, 2.8f, -0.2f, 90, 2.2f, "le phare, par moi", 0x3a2440);

            s.Add("enfant", child.X, 1.0f, child.Z, () => "Parler à l'enfant", () =>
            {
                if (g.Has("mem8")) { g.Say("L'enfant", "Elle dort là-haut avec la radio allumée. Écris-lui. La carte est sur la table."); return; }
                if (!g.Has("mem7"))
                {
                    g.Set("enfant");
                    g.Say("L'enfant", "Tu as mis longtemps. La lampe est allumée depuis dix ans. Tu sais combien ça fait d'ampoules ?");
                    g.Say("Moi", "Tu es… moi ?");
                    g.Say("L'enfant", "Toi c'est moi en fatigué. La lettre de maman est dans la commode. Il n'y a qu'une clé, et c'est toi qui la trimballes.");
                    return;
                }
                g.Say("L'enfant", "Maintenant range tout dans l'ordre. Sinon ce n'est pas une vie, c'est un tas.");
                g.Do(() => g.Push(new TimelinePuzzle(g, () =>
                {
                    g.Say("L'enfant", "Voilà. C'est toi, du début jusqu'à ce soir. Il reste un truc. Le plus facile du monde.");
                    g.Say("L'enfant", "Comment tu t'appelles ?");
                    g.Do(() =>
                    {
                        // le prénom revient de lui-même, et chacun le prononce
                        g.State.Name = Gender.Female ? "Léna" : "Killian";
                        g.Say("Moi", g.State.Name + ".");
                        g.Do(() => g.Recover(8));
                        g.Say("L'enfant", g.State.Name + ". Oui. C'est ça. Maintenant écris-lui : la carte est sur la table.");
                    });
                })));
            });
            s.Add("commode", -4.9f, 0.8f, -2, () => g.Has("mem7") ? "" : "Ouvrir la commode", () =>
            {
                if (!g.Has("enfant")) { g.Say("Moi", "Un tiroir fermé à clé. Le petit garçon me regarde : il a l'air de savoir quelque chose."); return; }
                Audio.Play("porte");
                g.Say("Moi", "La minuscule clé du porte-clés bateau. Elle entre comme chez elle.");
                g.Do(() => g.Examine("lettre", 0, null));
                g.Say("Lettre", "Mon grand. Je ne sais pas si ce numéro est encore le tien. Je ne te demande pas d'avoir réussi. Reviens. Je laisse la lumière. Maman.");
                g.Do(() => g.Recover(7));
            });
            s.Add("carte", 3.3f, 0.9f, -2.5f, () => g.Has("mem8") ? "Écrire la carte postale" : "", () => g.Push(new PostcardScreen(g)));
            return s;
        }

        // ================================================================ épilogue
        static Scene Ending(Game g)
        {
            var s = new Scene
            {
                Title = "Épilogue", Music = "aube", Ambience = "mer", Backdrop = Art.Backdrop("maison"),
                Fog = new Col(0x2a1c3c), Ambient = new Col(0x58486c), Moon = new Col(0x5a4c80), FogDensity = 0.01f
            };
            s.Static += () =>
            {
                Gfx.Floor(-20, -12, 20, 14, 0, new Col(0x2c3a44));
                Gfx.Floor(-0.9f, -4, 0.9f, 9, 0.01f, new Col(0x776a78));
                Props.House(0, -6, 6, 3.4f, 0xc09a90, 0x7a3044, 3);
                Props.Tree(-6, -5, 1.4f); Props.Tree(6.5f, -3, 1.1f); Props.Tree(-8, 1, 1f);
                Props.LampPost(-2.6f, 1);
                Gfx.Cyl(1.7f, 0, 2, 0.07f, 0.07f, 0.95f, new Col(0x3a3a48), 8);
                Gfx.Box(1.7f, 1.15f, 2, 0.55f, 0.45f, 0.4f, new Col(0xf2c14e));
                Gfx.Box(1.7f, 1.22f, 2.21f, 0.36f, 0.05f, 0.02f, new Col(0x2a2030));
            };
            s.Light(-2.6f, 3.4f, 1.2f, 0xd8a868, 11);
            s.Light(0, 2.2f, -3.2f, 0x6a4a2c, 7);
            s.Text(1.7f, 1.04f, 2.22f, 0, 0.3f, "POSTE", 0x2a2030);
            float opened = 0;
            s.Dynamic = time =>
            {
                if (g.CineMother) opened = Math.Min(1, opened + 0.014f);
                if (opened <= 0) return;
                Gfx.Box(0, 0.95f, -4.34f, 0.9f, 1.9f, 0.01f, Gfx.Glow(0xffd08a));
                GL.glPushMatrix();
                GL.glTranslatef(-0.46f, 0, -4.31f);
                GL.glRotatef(-opened * opened * (3 - 2 * opened) * 105, 0, 1, 0);
                Gfx.Box(0.46f, 0.95f, 0, 0.92f, 1.9f, 0.04f, new Col(0x3d2b3f));
                Shapes.Ball(0.76f, 0.95f, 0.05f, 0.045f, Gfx.Glow(0xf2c14e), 8);
                GL.glPopMatrix();
            };
            var mother = new Npc { Name = "Maman", X = 0, Z = -4.1f, Coat = new Col(0x6a8ac8), Hair = new Col(0xb8b0bc), Extra = "robe chignon", Visible = () => g.CineMother };
            s.Npcs.Add(mother);
            return s;
        }

        // ---------------------------------------------------------------- aide
        public static string Objective(Game g)
        {
            if (Chapters.Has(g.Scene.Key)) return Chapters.Objective(g);
            switch (g.Scene.Key)
            {
                case "crash": return !g.Has("tel") ? "Retrouver le téléphone" : "Appeler les secours";
                case "hopital":
                    if (!g.Has("odile")) return "Parler à l'infirmière";
                    if (!g.Has("mem1")) return "Ouvrir le casier 217";
                    if (!g.Has("mem2")) return "Trouver la sortie";
                    return "Descendre l'escalier (porte B)";
                case "gare":
                    if (!g.Has("mem3")) return "Remettre l'horloge à l'heure du départ";
                    if (!g.Has("mem4")) return "Consulter Mme Sibylle";
                    return "Monter dans le train";
                case "port":
                    if (!g.Has("mem5")) return "Retrouver le nom du bateau absent";
                    if (!g.Has("mem6")) return "Retrouver la berceuse";
                    return "Monter le chemin du phare";
                case "maison":
                    if (!g.Has("enfant")) return "Parler à l'enfant";
                    if (!g.Has("mem7")) return "Ouvrir la commode";
                    if (!g.Has("mem8")) return "Retourner voir l'enfant";
                    return "Écrire la carte postale, sur la table";
            }
            return "";
        }

        public static string Hint(Game g)
        {
            if (Chapters.Has(g.Scene.Key)) return Chapters.Hint(g);
            switch (g.Scene.Key)
            {
                case "crash": return !g.Has("tel") ? "Une lueur bleue clignote sur la chaussée." : "Le panneau orange donne le numéro ; la borne blanche donne le lieu.";
                case "hopital":
                    if (!g.Has("mem1")) return "La fiche au pied du lit indique l'heure de l'appel : quatre chiffres.";
                    if (!g.Has("mem2")) return "Supposez la sortie derrière chaque porte, et comptez les pancartes vraies. Il n'en faut qu'une.";
                    return "La porte B est ouverte.";
                case "gare":
                    if (!g.Has("mem3")) return "Minuit moins le quart, c'est 23h45. Retirez quarante minutes.";
                    if (!g.Has("mem4")) return "La troisième réponse, vous l'avez promise à quelqu'un.";
                    return "Le wagon à la porte éclairée.";
                case "port":
                    if (!g.Has("mem5")) return "E, I, L, O, T, E : ce qui brille la nuit et guide les marins.";
                    if (!g.Has("mem6")) return "Bleue, jaune, bleue, rouge, violette.";
                    return "Le portique en bois, à l'ouest du quai.";
                case "maison":
                    if (!g.Has("mem7")) return "La commode, à gauche. La clé vient de l'hôpital.";
                    if (!g.Has("mem8")) return "De vos cinq ans : le bateau, la berceuse, l'école, le train, Paris, la galerie, le message, la route.";
                    return "La feuille claire sur la table, près de la fenêtre.";
            }
            return "";
        }
    }
}
