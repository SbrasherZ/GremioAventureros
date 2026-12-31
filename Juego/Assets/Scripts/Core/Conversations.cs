using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;

namespace AdventurersGuild.Core
{
    // One short exchange (2 to 4 turns) between two adventurers; turn i is said by speaker i % 2 and answers turn i - 1.
    // Field names are the JSON keys the writers use (Resources/Conversaciones/*.json).
    public class Conversation
    {
        public string tema, tono, claseA, claseB; // claseA / claseB: optional class names (masculine form) the speaker / listener must have
        public string necesita, recuerdo;         // optional: a need (hambre, sed, social, cansancio, plata) or a MemoryKind the speaker must have
        public string situacion;                  // optional: what must be true now (Situations), comma-separated
        public string tipo, resultado, motivo;    // recruitment talks only: mission kind (mazmorra, mazmorraAlta, ascenso), outcome (acepta, ocupado, roce) and busy reason
        public int afinidadMin = -100, afinidadMax = 100;
        public string[] lineas;

        public ChatTone Tone => Enum.TryParse(tono, out ChatTone t) && Enum.IsDefined(typeof(ChatTone), t) ? t : ChatTone.Neutral;
        public bool NeedsData => !string.IsNullOrEmpty(necesita) || !string.IsNullOrEmpty(recuerdo);
        public bool Fits(ChatTone tone, int affinity, string classA, string classB) =>
            Tone == tone && affinity >= afinidadMin && affinity <= afinidadMax
            && (string.IsNullOrEmpty(claseA) || claseA == classA) && (string.IsNullOrEmpty(claseB) || claseB == classB);
    }

    public class ConversationFile { public List<Conversation> conversaciones; }

    public static class Conversations
    {
        public const int MinTurns = 2, MaxTurns = 4;
        public const double DataTalkChance = 0.5; // when the speaker has a need or memory that fits, how often the talk is about it
        public const double SituationTalkChance = 0.45; // when some talk about what is going on fits, how often it is one of those
        public const string RepeatedMark = "*"; // asked of hasMemory for talks that say {veces}: the memory must have happened twice or more
        static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(ConversationFile));
        static readonly List<Conversation> all = new List<Conversation>();

        public static IReadOnlyList<Conversation> All => all;

        public static ConversationFile Parse(string json)
        {
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes((json ?? "").TrimStart('﻿'))))
                return (ConversationFile)Serializer.ReadObject(stream) ?? new ConversationFile();
        }

        // Keeps only well-formed entries: 2 to 4 non-empty lines.
        public static void Add(ConversationFile file) =>
            all.AddRange((file?.conversaciones ?? new List<Conversation>()).Where(IsWellFormed));

        public static bool IsWellFormed(Conversation c) =>
            c?.lineas != null && c.lineas.Length >= MinTurns && c.lineas.Length <= MaxTurns && c.lineas.All(l => !string.IsNullOrWhiteSpace(l));

        public static void Clear() { all.Clear(); recruit.Clear(); }

        // Recruitment talks (Resources/Reclutamiento): the recruiter says the even turns, the one invited the odd ones.
        public static readonly string[] RecruitKinds = { "mazmorra", "mazmorraAlta", "ascenso" }, RecruitOutcomes = { "acepta", "ocupado", "roce" },
            RecruitReasons = { "dormir", "salida", "grupo", "vuelve", "lleno", "excusa" };
        static readonly List<Conversation> recruit = new List<Conversation>();
        public static IReadOnlyList<Conversation> Recruit => recruit;

        public static void AddRecruit(ConversationFile file) =>
            recruit.AddRange((file?.conversaciones ?? new List<Conversation>()).Where(c => IsWellFormed(c)
                && RecruitKinds.Contains(c.tipo) && RecruitOutcomes.Contains(c.resultado)));

        public static Conversation PickRecruit(string kind, string outcome, string motivo, string classA, string classB, Random rng) =>
            PickRecruit(kind, outcome, classA, classB, rng, motivo);

        // A talk for this mission kind and outcome; one written for these two classes first half the time, else any that fits.
        // For "ocupado", only talks with the given motivo fit; for "roce", half the time an "ocupado" talk with motivo "excusa" is used.
        public static Conversation PickRecruit(string kind, string outcome, string classA, string classB, Random rng, string motivo = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            bool FitsClasses(Conversation c) =>
                (string.IsNullOrEmpty(c.claseA) || c.claseA == classA) && (string.IsNullOrEmpty(c.claseB) || c.claseB == classB);
            List<Conversation> fit;
            if (outcome == "ocupado")
            {
                fit = recruit.Where(c => c.tipo == kind && c.resultado == "ocupado" && c.motivo == motivo && FitsClasses(c)).ToList();
            }
            else if (outcome == "roce")
            {
                var excuses = recruit.Where(c => c.tipo == kind && c.resultado == "ocupado" && c.motivo == "excusa" && FitsClasses(c)).ToList();
                fit = excuses.Count > 0 && rng.NextDouble() < DataTalkChance
                    ? excuses
                    : recruit.Where(c => c.tipo == kind && c.resultado == "roce" && FitsClasses(c)).ToList();
            }
            else
            {
                fit = recruit.Where(c => c.tipo == kind && c.resultado == outcome && FitsClasses(c)).ToList();
            }
            var forClasses = fit.Where(c => !string.IsNullOrEmpty(c.claseA) || !string.IsNullOrEmpty(c.claseB)).ToList();
            if (forClasses.Count > 0 && rng.NextDouble() < DataTalkChance) return forClasses[rng.Next(forClasses.Count)];
            return fit.Count == 0 ? null : fit[rng.Next(fit.Count)];
        }

        // A random conversation for this tone and affinity. Talks about a need or a memory only come up when the speaker has it
        // (hasNeed / hasMemory say so), and then half the time. Falls back to any plain one of the tone, then null.
        public static Conversation Pick(ChatTone tone, int affinity, string classA, string classB, Random rng,
            Func<string, bool> hasNeed = null, Func<string, bool> hasMemory = null, Func<string, bool> hasSituation = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            bool Usable(Conversation c) =>
                (string.IsNullOrEmpty(c.situacion) || (hasSituation != null && hasSituation(c.situacion)))
                && (string.IsNullOrEmpty(c.necesita) || (hasNeed != null && hasNeed(c.necesita)))
                && (string.IsNullOrEmpty(c.recuerdo) || (hasMemory != null && hasMemory(c.lineas.Any(l => l.Contains("{veces}")) ? c.recuerdo + RepeatedMark : c.recuerdo)));
            var fit = all.Where(c => c.Fits(tone, affinity, classA, classB) && Usable(c)).ToList();
            var data = fit.Where(c => c.NeedsData).ToList();
            if (data.Count > 0 && rng.NextDouble() < DataTalkChance) return data[rng.Next(data.Count)];
            var now = fit.Where(c => !c.NeedsData && !string.IsNullOrEmpty(c.situacion)).ToList();
            if (now.Count > 0 && rng.NextDouble() < SituationTalkChance) return now[rng.Next(now.Count)];
            var plain = fit.Where(c => !c.NeedsData && string.IsNullOrEmpty(c.situacion)).ToList();
            if (plain.Count == 0) plain = all.Where(c => c.Tone == tone && !c.NeedsData && string.IsNullOrEmpty(c.situacion) && string.IsNullOrEmpty(c.claseA) && string.IsNullOrEmpty(c.claseB)).ToList();
            return plain.Count == 0 ? null : plain[rng.Next(plain.Count)];
        }

        // Turn text: {o} speaker gender suffix, {nombre} listener, {clase} / {claseOtro} the class words of speaker and listener,
        // and data slots ({lugar}, {otro}, {veces}, {falta}, {meta}) from the speaker's memory or needs.
        public static string Turn(Conversation c, int turn, string speakerSuffix, string listener, string speakerClass = null, string listenerClass = null,
            IDictionary<string, string> data = null, string listenerSuffix = null)
        {
            var slots = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["o"] = speakerSuffix ?? "o", ["nombre"] = listener ?? "",
                ["clase"] = speakerClass ?? "aventurero", ["claseOtro"] = listenerClass ?? "aventurero",
                // {o} and {a} speak of whoever talks, {oOtro} and {aOtro} of whoever listens: "list{oOtro}", "un{aOtro} {claseOtro}".
                ["oOtro"] = listenerSuffix ?? "o", ["a"] = speakerSuffix == "a" ? "a" : "", ["aOtro"] = listenerSuffix == "a" ? "a" : "",
            };
            if (data != null) foreach (var kv in data) if (!slots.ContainsKey(kv.Key)) slots[kv.Key] = kv.Value ?? "";
            return SpanishText.Polish(FillSlots(c.lineas[turn], slots));
        }

        // Replaces each {slot} in one pass, so a value that itself looks like a slot (a viewer named "{meta}") stays as written.
        // Unknown slots are left as they are.
        internal static string FillSlots(string line, IDictionary<string, string> slots)
        {
            var sb = new StringBuilder(line.Length);
            int i = 0;
            while (i < line.Length)
            {
                int open = line.IndexOf('{', i);
                int close = open < 0 ? -1 : line.IndexOf('}', open + 1);
                if (close < 0) { sb.Append(line, i, line.Length - i); break; }
                sb.Append(line, i, open - i);
                if (slots.TryGetValue(line.Substring(open + 1, close - open - 1), out string value)) { sb.Append(value); i = close + 1; }
                else { sb.Append('{'); i = open + 1; }
            }
            return sb.ToString();
        }
    }
}
