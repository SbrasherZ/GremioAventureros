using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Which idle stance an NPC stands in, from their personality traits (docs/borradores/reposos.md, approved 2026-11-24).
    // Names match the idle clip names; "Normal" has no clip: the figure keeps its procedural idle.
    public static class IdleStances
    {
        public const string Normal = "Normal";
        public const int StanceWeight = 1;
        public const int NormalWeight = 4;
        public const int TraitBonus = 3;

        public static readonly string[] Male = { "Cruzado", "Descanso", "Firme", "Guardia", "Jarras", "Nuca", "Pensativo" };
        public static readonly string[] Female = { "Cadera", "Coqueta", "Cruzada", "Dama", "Espalda", "Jarras", "Pensativa", "Timida" };
        public static readonly string[] MaleWithNormal = With(Normal, Male);
        public static readonly string[] FemaleWithNormal = With(Normal, Female);

        // How the figure holds the floor sit of "Descansar" (Expresividad). The first is the plain AN_humano_<m|f>_Sentarse
        // clip; each later one will be AN_humano_<m|f>_Sentarse_<name> once its variant is approved.
        public static readonly string[] MaleSits = { "Rodilla" };
        public static readonly string[] FemaleSits = { "Seiza" };

        // Stances with a hand or arm at the face or head: seen from the eyes (first person) they cross the view, so the head camera plays Normal instead.
        public static readonly string[] FaceStances = { "Pensativo", "Pensativa", "Coqueta", "Nuca", "Guardia" };
        public static bool ReachesFace(string name) => Array.IndexOf(FaceStances, name) >= 0;

        public static string[] StancesFor(bool female) => female ? FemaleWithNormal : MaleWithNormal;
        public static string[] SitsFor(bool female) => female ? FemaleSits : MaleSits;
        // A saved choice that this sex does not have (none yet, or the sex changed in the creator) falls back to the first.
        public static string ValidStance(string name, bool female) => OrFirst(name, StancesFor(female));
        public static string ValidSit(string name, bool female) => OrFirst(name, SitsFor(female));
        static string OrFirst(string name, string[] list) => Array.IndexOf(list, name) >= 0 ? name : list[0];

        // trait id -> (male stances, female stances) it favours
        static readonly Dictionary<string, (string[] male, string[] female)> ByTrait = Build(
            (new[] { "loyal", "protector" }, new[] { "Firme", "Guardia" }, new[] { "Dama", "Jarras" }),
            (new[] { "proud", "braggart", "reckless" }, new[] { "Jarras", "Firme" }, new[] { "Jarras", "Cadera" }),
            (new[] { "spiteful", "loner" }, new[] { "Cruzado" }, new[] { "Cruzada" }),
            (new[] { "knowitall", "doomsayer", "nostalgic" }, new[] { "Pensativo" }, new[] { "Pensativa" }),
            (new[] { "lazy", "glutton" }, new[] { "Descanso", "Nuca" }, new[] { "Cadera", "Espalda" }),
            (new[] { "optimist", "lucky" }, new[] { "Nuca" }, new[] { "Coqueta" }),
            (new[] { "greedy" }, new[] { "Jarras" }, new[] { "Coqueta", "Cadera" }),
            (new[] { "coward" }, new[] { "Guardia" }, new[] { "Timida", "Espalda" }));

        public static string Pick(bool female, IReadOnlyList<string> traitIds, int seed)
        {
            var names = female ? FemaleWithNormal : MaleWithNormal;
            var weights = new int[names.Length];
            for (int i = 0; i < names.Length; i++) weights[i] = names[i] == Normal ? NormalWeight : StanceWeight;
            if (traitIds != null)
                foreach (var id in traitIds)
                {
                    if (id == null || !ByTrait.TryGetValue(id, out var fav)) continue;
                    foreach (var s in female ? fav.female : fav.male) weights[Array.IndexOf(names, s)] += TraitBonus;
                }

            int total = 0;
            foreach (var w in weights) total += w;
            int roll = new Random(seed).Next(total);
            for (int i = 0; i < names.Length; i++)
            {
                roll -= weights[i];
                if (roll < 0) return names[i];
            }
            return Normal;
        }

        static string[] With(string first, string[] rest)
        {
            var all = new string[rest.Length + 1];
            all[0] = first;
            rest.CopyTo(all, 1);
            return all;
        }

        static Dictionary<string, (string[], string[])> Build(params (string[] ids, string[] male, string[] female)[] rows)
        {
            var map = new Dictionary<string, (string[], string[])>(StringComparer.Ordinal);
            foreach (var r in rows)
                foreach (var id in r.ids) map[id] = (r.male, r.female);
            return map;
        }
    }
}
