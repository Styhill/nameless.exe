// Héros (Killian) ou héroïne (Léna) : les accords du texte et la voix.
using System;

namespace Nameless
{
    static class Gender
    {
        public static bool Female;

        // masculin -> féminin ; chaque entrée vise une réplique précise
        static readonly string[,] pairs =
        {
            { "Où êtes-vous, monsieur", "Où êtes-vous, madame" },
            { "Monsieur ? Monsieur !", "Madame ? Madame !" },
            { "yeux ouverts. Monsieur", "yeux ouverts. Madame" },
            { "Ah, un grand !", "Ah, une grande !" },
            { "Mon cher !", "Ma chère !" },
            { "vous êtes arrivé en âge", "vous êtes arrivée en âge" },
            { "Montez, mon joli,", "Montez, ma jolie," },
            { "mon petit, je ne lis", "ma petite, je ne lis" },
            { "dors, mon grand,", "dors, ma grande," },
            { "Mon grand.", "Ma grande." },
            { "moi en fatigué", "moi en fatiguée" },
            { "dis au petit de garder", "dis à la petite de garder" },
            { "Dire au petit que", "Dire à la petite que" },
            { "Le petit a voulu tenir la barre. Je l'ai laissé.", "La petite a voulu tenir la barre. Je l'ai laissée." },
            { "Le petit garçon me regarde : il a l'air", "La petite fille me regarde : elle a l'air" },
            { "poches pleines, petit.", "poches pleines, petite." },
            { "je rentrerais en vainqueur", "je rentrerais en gagnante" },
            { "Je ne suis pas rentré pour autant", "Je ne suis pas rentrée pour autant" },
            { "tu seras heureux", "tu seras heureuse" },
            { "être assez heureux", "être assez heureuse" },
            { "Heureux ? Ça", "Heureuse ? Ça" },
            { "je ne suis pas devenu", "je ne suis pas devenue" },
            { "Je suis redevenu", "Je suis redevenue" },
            { "L'accident m'a arrêté,", "L'accident m'a arrêtée," },
            { "j'en suis sûr", "j'en suis sûre" },
            { "vous ferez un malade de moins", "vous ferez une malade de moins" },
        };

        public static string T(string s)
        {
            if (!Female || string.IsNullOrEmpty(s)) return s;
            for (int i = 0; i < pairs.GetLength(0); i++)
                if (s.IndexOf(pairs[i, 0], StringComparison.Ordinal) >= 0 && s.IndexOf(pairs[i, 1], StringComparison.Ordinal) < 0)
                    s = s.Replace(pairs[i, 0], pairs[i, 1]);
            return s;
        }

        // qui parle avec une autre voix quand l'héroïne est une femme
        public static string Speaker(string who)
        {
            return Female && (who == "Moi" || who == "L'enfant") ? who + "/F" : who;
        }
    }
}
