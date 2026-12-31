using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace AdventurersGuild.Core
{
    // A personality trait as the writers define it in the narrative data. Every effect is optional; a missing number is neutral.
    public class Trait
    {
        public string Id, Name;
        public double Success;     // percentage points on the party's chance of success, while When holds
        public string When;        // null: always; "above": mission above their rank; "small": party of 1-2; "full": party of 4;
                                   // "ascension"; "friend": a friend in the party
        public double Defeat;      // relative change of their own chance of losing their gear (-0.5: half)
        public double PartyDefeat; // the same, for everyone else in their party
        public double Loot;        // percentage points on their chance of a weapon drop
        public int LootRolls;      // extra rarity rolls for their drop (keeps the best)
        public string Prefer;      // at the counter: "above", "notAbove", "notBelow" (their rank) or "reward"
        public double Rest;        // relative change of their rest in the hall between missions
        public double RejectRest;  // relative change of their next rest after the Boss rejects their party
        public double Affinity;    // relative speed of their relationships
        public double Tavern;      // share of their pay they spend at the guild's tavern, if it has one
        public double Thrift;      // relative change of the savings they want before buying a plot or paying for building work
        public string[] Likes, Clashes, Excludes; // other trait ids; either side listing the other counts
    }

    // One report line. Situation picks when it can be used; the optional filters narrow it. A slot the mission cannot fill
    // (a boss, a resource...) makes the line unusable for that mission, so lines for future content can wait in the data.
    public class ReportTemplate
    {
        public string Id, Situation;
        public string Moment;   // for "trait" and "relation": the trait id or relationship kind
        public string Results;  // "success", "failure", "defeat", comma-separated; null: any
        public string Party;    // "solo" or "group"; null: any
        public string Kind;     // "dungeon" or "job"; null: any
        public string Goals;    // ErrandGoalKind names, comma-separated: only for an errand that asked for one of them; null: any
        public bool Rule;       // tells what the trait's rule did: only when it really applied, never as idle flavour
        public bool Night;      // only for night contracts, which tell these first when one fits
        public string Disabled; // why it is not used yet; null: in use
        public string Text;
    }

    public class ChatterLine { public string Trait, Moment, Text; } // Trait null: anyone
    // Ranks: letters of the tiers it appears in; null: all. Drop: the resource id a mission there yields (null: none).
    // Night: only for night contracts, which use these when their tier has any (and the others when it has none).
    // Farm: the party of a job there may come home with wheat (NeedsTuning.FarmWheatPercent).
    public class Place { public string Kind, Ranks, Name, Drop; public bool Night, Farm; }
    // Sleeps: at night it is found asleep; Undead: the night makes it stronger.
    public class Enemy { public string Ranks, One, The, Many, TheMany, Drop; public bool Night, Sleeps, Undead; public NightFoe NightKind => Undead ? NightFoe.Undead : Sleeps ? NightFoe.Asleep : NightFoe.Awake; } // "un lobo", "el lobo", "lobos", "los lobos"
    // A named resource the guild sells to the Crown: "piel de lobo" / "pieles de lobo", and what the Crown pays per unit.
    public class Resource { public string Id, Unit, Units; public int Price; public Rarity Rarity; public bool Trivial; public bool Crafted; public string Goods; }

    // Everything the writers edit: traits, report templates, hall chatter, places, enemies and the resources they leave.
    // Plain data, read from JSON.
    public class NarrativeData
    {
        public List<Trait> Traits;
        public List<ReportTemplate> Reports;
        public List<ChatterLine> Chatter;
        public List<Place> Places;
        public List<Enemy> Enemies;
        public List<Resource> Resources;

        public static readonly NarrativeData Empty = Normalize(new NarrativeData());
        static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(NarrativeData));

        // Throws for text that is not this JSON; null entries and entries without an id or text are dropped.
        public static NarrativeData Parse(string json)
        {
            NarrativeData data;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes((json ?? "").TrimStart('﻿'))))
                data = (NarrativeData)Serializer.ReadObject(stream);
            if (data == null) throw new SerializationException("Empty narrative data");
            return Normalize(data);
        }

        static NarrativeData Normalize(NarrativeData d)
        {
            d.Traits = (d.Traits ?? new List<Trait>()).FindAll(t => t != null && !string.IsNullOrEmpty(t.Id));
            d.Traits = d.Traits.Where((t, i) => d.Traits.FindIndex(u => u.Id == t.Id) == i).ToList(); // first of a repeated id wins
            foreach (var t in d.Traits) t.Name = string.IsNullOrEmpty(t.Name) ? t.Id : t.Name;
            d.Reports = (d.Reports ?? new List<ReportTemplate>()).FindAll(t => t != null && !string.IsNullOrWhiteSpace(t.Text) && !string.IsNullOrEmpty(t.Situation));
            d.Chatter = (d.Chatter ?? new List<ChatterLine>()).FindAll(c => c != null && !string.IsNullOrWhiteSpace(c.Text) && !string.IsNullOrEmpty(c.Moment));
            d.Places = (d.Places ?? new List<Place>()).FindAll(p => p != null && !string.IsNullOrWhiteSpace(p.Name));
            d.Enemies = (d.Enemies ?? new List<Enemy>()).FindAll(e => e != null && new[] { e.One, e.The, e.Many, e.TheMany }.All(f => !string.IsNullOrWhiteSpace(f)));
            d.Resources = (d.Resources ?? new List<Resource>()).FindAll(r => r != null && !string.IsNullOrEmpty(r.Id) && !string.IsNullOrWhiteSpace(r.Unit) && r.Price > 0);
            foreach (var r in d.Resources) r.Units = string.IsNullOrWhiteSpace(r.Units) ? r.Unit : r.Units;
            return d;
        }

        public Trait Find(string id) => id == null ? null : Traits.Find(t => t.Id == id);
        public Resource FindResource(string id) => id == null ? null : Resources.Find(r => r.Id == id);

        // The places and enemies a mission of this tier and kind can be about (the narrator and the resources use the same ones).
        public List<Place> PlacesFor(Mission m) => ForTime(Places.FindAll(p => p.Kind == (m.IsDungeon ? "dungeon" : "job") && InRank(p.Ranks, m.Rank)), p => p.Night, m.Night);
        public List<Enemy> EnemiesFor(Mission m)
        {
            var all = Enemies.FindAll(e => InRank(e.Ranks, m.Rank));
            if (m.Night && m.NightFoe != NightFoe.Awake)
            {
                var ofItsKind = all.FindAll(e => e.NightKind == m.NightFoe);
                if (ofItsKind.Count > 0) return ofItsKind;
            }
            return ForTime(all, e => e.Night, m.Night);
        }

        // What can be met at night at this rank: what only comes out then, what sleeps and what the night strengthens.
        public List<Enemy> NightEnemies(Rank rank) => Enemies.FindAll(e => InRank(e.Ranks, rank) && (e.Night || e.Sleeps || e.Undead));
        internal static bool InRank(string ranks, Rank rank) => string.IsNullOrEmpty(ranks) || ranks.Contains(rank.ToString());

        // Night entries for a night mission when there are any; never for a day one.
        static List<T> ForTime<T>(List<T> all, Predicate<T> night, bool atNight)
        {
            var nightOnes = all.FindAll(night);
            return atNight && nightOnes.Count > 0 ? nightOnes : all.FindAll(x => !night(x));
        }

        public static bool Excludes(Trait a, Trait b) => Lists(a.Excludes, b.Id) || Lists(b.Excludes, a.Id);
        public static bool Likes(Trait a, Trait b) => Lists(a.Likes, b.Id) || Lists(b.Likes, a.Id);
        public static bool Clashes(Trait a, Trait b) => Lists(a.Clashes, b.Id) || Lists(b.Clashes, a.Id);
        static bool Lists(string[] ids, string id) => ids != null && Array.IndexOf(ids, id) >= 0;
    }

    // What the presentation layer knows once a mission is resolved, in its own words (weapon and rarity names are display text).
    public class MissionReport
    {
        public Mission Mission;
        public IReadOnlyList<Adventurer> Party;
        public Outcome Outcome;
        public readonly List<(Adventurer who, string weapon, Rarity rarity, string rarityName)> Found = new List<(Adventurer, string, Rarity, string)>();
        public readonly List<(Adventurer who, string weapon)> Lost = new List<(Adventurer, string)>();
        public readonly List<Adventurer> LeveledUp = new List<Adventurer>();
        public readonly List<Adventurer> FirstVictory = new List<Adventurer>(); // viewers who just won for the first time
        public Haul Haul; // the resources handed to the guild, and the place and enemy they came from (null: none gathered)
        public Place Place; // where the mission was (Guild.PlaceOf); null: any place of its tier
    }

    // Builds the narrated report: a main line for the result and, often, a second one for what traits, relationships, loot or
    // levels did. Deterministic for a given Random. Templates used in the last RecentMemory reports wait their turn.
    public class Narrator
    {
        public const int RecentMemory = 30;
        public const double CloseCall = 0.5;     // a success below this chance is told as a close call
        public const double MomentChance = 0.75; // a moment that applied but did not decide the result still gets told this often
        public const double ColorChance = 0.5;   // otherwise, a second line this often
        readonly NarrativeData data;
        readonly Queue<string> recent = new Queue<string>();
        static readonly Regex Slot = new Regex(@"\{([^{}]*)\}");
        static readonly HashSet<string> NameSlots = new HashSet<string> { "A", "B", "G", "W" }; // never re-cased

        public int Reports, Fallbacks, TraitLines, RelationLines, FlavorLines; // for the QA summary
        public readonly List<ReportTemplate> LastUsed = new List<ReportTemplate>(); // templates of the last report, in order

        public Narrator(NarrativeData data) { this.data = data ?? NarrativeData.Empty; }

        // fallback: the plain result line, used when the data has nothing that fits.
        public string Report(MissionReport r, Random rng, string fallback)
        {
            Reports++;
            LastUsed.Clear();
            if (r.Outcome.Dead.Count > 0) r = OfSurvivors(r);
            if (r.Party.Count == 0) return fallback;
            var baseSlots = BaseSlots(r, rng);
            var lead = r.Party.FirstOrDefault(a => a.ViewerId != null) ?? r.Party[rng.Next(r.Party.Count)];
            string main = Main(r, lead, baseSlots, rng);
            if (main == null) { Fallbacks++; return fallback; }
            string color = Color(r, baseSlots, rng);
            return color == null ? main : main + " " + color;
        }

        // Hardcore: the story is told of those who came back; a death has its own line, and nobody returns from it.
        static MissionReport OfSurvivors(MissionReport r)
        {
            var dead = r.Outcome.Dead;
            var told = new MissionReport { Mission = r.Mission, Party = r.Party.Where(a => !dead.Contains(a)).ToList(), Outcome = r.Outcome, Haul = r.Haul, Place = r.Place };
            told.Found.AddRange(r.Found.Where(f => !dead.Contains(f.who)));
            told.Lost.AddRange(r.Lost.Where(l => !dead.Contains(l.who)));
            told.LeveledUp.AddRange(r.LeveledUp.Where(a => !dead.Contains(a)));
            told.FirstVictory.AddRange(r.FirstVictory.Where(a => !dead.Contains(a)));
            return told;
        }

        string Main(MissionReport r, Adventurer lead, Dictionary<string, string> baseSlots, Random rng)
        {
            var o = r.Outcome;
            var s = With(baseSlots, lead, null, r, rng);
            if (o.Result == MissionResult.Success)
            {
                if (r.Mission.IsAscension) return Pick("ascension", null, s, r, rng) ?? Pick("success", null, s, r, rng);
                return (o.Chance < CloseCall ? Pick("success_close", null, s, r, rng) : null) ?? Pick("success", null, s, r, rng);
            }
            if (o.Result == MissionResult.Partial)
                return Pick("partial", null, s, r, rng) ?? PartialFallback(r, lead);
            if (o.Result == MissionResult.Defeat && r.Lost.Count > 0)
            {
                var (who, weapon) = r.Lost[rng.Next(r.Lost.Count)];
                var d = With(baseSlots, who, null, r, rng);
                d["W"] = weapon;
                string line = Pick("defeat", null, d, r, rng);
                if (line != null) return line;
            }
            return (r.Mission.IsAscension ? Pick("ascension_failed", null, s, r, rng) : null) ?? Pick("failure", null, s, r, rng);
        }

        string Color(MissionReport r, Dictionary<string, string> baseSlots, Random rng)
        {
            // A find of Epic rarity or better always gets its own line.
            foreach (var f in r.Found)
                if (f.rarity >= Rarity.Epic)
                {
                    string line = Pick("loot_rare", null, WithFind(With(baseSlots, f.who, null, r, rng), f.who, r), r, rng);
                    if (line != null) return line;
                }

            // Moments that applied: always told when one decided the result, otherwise most of the time.
            var moments = r.Outcome.Moments.FindAll(x => !r.Outcome.Dead.Contains(x.A) && !r.Outcome.Dead.Contains(x.B));
            if (moments.Count > 0 && (r.Outcome.Decisive || moments.Exists(x => x.Decisive) || rng.NextDouble() < MomentChance))
                foreach (var m in moments.OrderBy(x => x.Decisive ? 0 : 1).ThenBy(_ => rng.Next()).ToList())
                {
                    bool relation = data.Find(m.Kind) == null;
                    // A moment that decided nothing waits if all its lines were told lately (an always-on trait would repeat).
                    string line = Pick(relation ? "relation" : "trait", m.Kind, WithFind(With(baseSlots, m.A, m.B, r, rng), m.A, r), r, rng,
                        applied: true, freshOnly: !m.Decisive && !r.Outcome.Decisive);
                    if (line == null) continue;
                    if (relation) RelationLines++; else TraitLines++;
                    return line;
                }

            // Otherwise, sometimes, a line nobody heard lately: a first win, a level, a find, a viewer, a trait being itself.
            if (rng.NextDouble() >= ColorChance) return null;
            var options = new List<Func<string>>();
            foreach (var a in r.FirstVictory) options.Add(() => Pick("viewer_first", null, With(baseSlots, a, null, r, rng), r, rng));
            if (r.LeveledUp.Count > 0)
                options.Add(() =>
                {
                    var a = r.LeveledUp[rng.Next(r.LeveledUp.Count)];
                    var s = With(baseSlots, a, r.LeveledUp.FirstOrDefault(x => x != a), r, rng);
                    if (!r.LeveledUp.Exists(x => x != a)) s.Remove("B"); // "A y B suben de nivel" needs two
                    s["N"] = a.Level.ToString();
                    return Pick("level", null, s, r, rng, freshOnly: true);
                });
            foreach (var f in r.Found) options.Add(() => Pick("loot", null, WithFind(With(baseSlots, f.who, null, r, rng), f.who, r), r, rng, freshOnly: true));
            // The resources handed in, told by the loot lines that need no weapon ({X} without {W}).
            if (baseSlots.ContainsKey("X") && r.Outcome.Result == MissionResult.Success)
                options.Add(() => Pick("loot", null, With(baseSlots, r.Party[rng.Next(r.Party.Count)], null, r, rng), r, rng, freshOnly: true));
            foreach (var a in r.Party)
                if (a.ViewerId != null) options.Add(() => Pick("viewer", null, WithFind(With(baseSlots, a, null, r, rng), a, r), r, rng, freshOnly: true));
            foreach (var a in r.Party)
                foreach (var id in a.Traits ?? new List<string>())
                    options.Add(() =>
                    {
                        string line = Pick("trait", id, WithFind(With(baseSlots, a, null, r, rng), a, r), r, rng, freshOnly: true);
                        if (line != null) FlavorLines++;
                        return line;
                    });
            foreach (var option in options.OrderBy(_ => rng.Next()).ToList())
            {
                string line = option();
                if (line != null) return line;
            }
            return null;
        }

        Dictionary<string, string> BaseSlots(MissionReport r, Random rng)
        {
            var s = new Dictionary<string, string>();
            var m = r.Mission;
            Enemy e;
            if (m.Errand != null) // the paper said where and against whom: the haul's place and enemy are not it
            {
                if (GroundWords.TryGetValue(m.Errand.Biome ?? "", out string ground)) s["M"] = ground;
                e = ErrandEnemy(m.Errand, rng);
            }
            else
            {
                // Where the resources came from, when they did; otherwise any place and enemy of the tier.
                var places = data.PlacesFor(m);
                var place = r.Place ?? r.Haul?.Place ?? (places.Count > 0 ? places[rng.Next(places.Count)] : null);
                if (place != null) s["M"] = place.Name;
                var enemies = data.EnemiesFor(m);
                e = r.Haul?.Enemy ?? (enemies.Count > 0 ? enemies[rng.Next(enemies.Count)] : null);
            }
            if (e != null) (s["un_E"], s["el_E"], s["Es"], s["los_Es"]) = (e.One, e.The, e.Many, e.TheMany);
            if (r.Haul != null && r.Haul.Units > 0) s["X"] = r.Haul.Describe();
            if (r.Party.Count > 1) s["G"] = Names(r.Party);
            if (r.Outcome.Result == MissionResult.Success)
            {
                s["P"] = Currency.Format(m.Reward / r.Party.Count);
                if (m.IsAscension) s["K"] = r.Party[0].Rank.ToString();
            }
            return s;
        }

        static readonly Dictionary<string, string> GroundWords = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [ErrandBoardTuning.ForestBiome] = "el bosque", [ErrandBoardTuning.MeadowBiome] = "la pradera", ["cave"] = "la cueva",
        };

        // One of the errand's own kinds of enemy, with its words; null when it has none.
        Enemy ErrandEnemy(Errand errand, Random rng)
        {
            if (errand.Enemies == null || errand.Enemies.Count == 0) return null;
            string one = errand.Enemies[rng.Next(errand.Enemies.Count)].Species switch
            {
                ErrandSpecies.Slime => "un slime",
                ErrandSpecies.Goblin => "un goblin",
                ErrandSpecies.Wolf => "un lobo",
                ErrandSpecies.Bandit => "un bandido",
                _ => null,
            };
            return data.Enemies?.Find(x => x.One == one);
        }

        static bool AskedFor(string goals, Mission m) =>
            string.IsNullOrEmpty(goals) || m.Errand?.Goals != null && goals.Split(',').Any(k => m.Errand.Goals.Any(g => g.Kind.ToString() == k.Trim()));

        // A is who the line is about; B someone else in the party (given, or any).
        static Dictionary<string, string> With(Dictionary<string, string> baseSlots, Adventurer a, Adventurer b, MissionReport r, Random rng)
        {
            var s = new Dictionary<string, string>(baseSlots) { ["A"] = a.ShownName };
            if (b == null)
            {
                var others = r.Party.Where(x => x != a).ToList();
                if (others.Count > 0) b = others[rng.Next(others.Count)];
            }
            if (b != null) s["B"] = b.ShownName;
            return s;
        }

        static Dictionary<string, string> WithFind(Dictionary<string, string> s, Adventurer a, MissionReport r)
        {
            int i = r.Found.FindIndex(f => f.who == a);
            if (i >= 0) { s["W"] = r.Found[i].weapon; s["R"] = r.Found[i].rarityName; }
            return s;
        }

        // "Ana", "Ana y Bruno", "Ana, Bruno e Iris".
        public static string Names(IReadOnlyList<Adventurer> party) => Names(party.Select(a => a.ShownName).ToList());

        public static string Names(IReadOnlyList<string> names)
        {
            string last = names[names.Count - 1];
            if (names.Count == 1) return last;
            bool e = Regex.IsMatch(last, "^(?i)(i|hi)(?!e)");
            return string.Join(", ", names.Take(names.Count - 1)) + (e ? " e " : " y ") + last;
        }

        // freshOnly: nothing rather than a line told in the last RecentMemory reports.
        string Pick(string situation, string moment, Dictionary<string, string> slots, MissionReport r, Random rng, bool applied = false, bool freshOnly = false)
        {
            string result = Key(r.Outcome.Result), kind = r.Mission.IsDungeon ? "dungeon" : "job", size = r.Party.Count > 1 ? "group" : "solo";
            var usable = data.Reports.FindAll(t => t.Situation == situation && t.Disabled == null && (moment == null || t.Moment == moment)
                && (!t.Rule || applied) && (!t.Night || r.Mission.Night)
                && (string.IsNullOrEmpty(t.Results) || t.Results.Split(',').Any(x => x.Trim() == result))
                && (string.IsNullOrEmpty(t.Kind) || t.Kind == kind) && (string.IsNullOrEmpty(t.Party) || t.Party == size)
                && AskedFor(t.Goals, r.Mission)
                && Fill(t.Text, slots) != null);
            if (usable.Exists(t => t.Night)) usable = usable.FindAll(t => t.Night); // a night contract sounds like one
            if (usable.Count == 0) return null;
            var fresh = usable.FindAll(t => !recent.Contains(t.Id ?? t.Text));
            if (freshOnly && fresh.Count == 0) return null;
            var pick = (fresh.Count > 0 ? fresh : usable)[rng.Next(fresh.Count > 0 ? fresh.Count : usable.Count)];
            recent.Enqueue(pick.Id ?? pick.Text);
            while (recent.Count > RecentMemory) recent.Dequeue();
            LastUsed.Add(pick);
            return SpanishText.Polish(Fill(pick.Text, slots));
        }

        static string PartialFallback(MissionReport r, Adventurer lead) =>
            r.Party.Count > 1
                ? $"{Names(r.Party)} cumplieron parte del encargo «{r.Mission.Name}» y cobraron su parte."
                : $"{lead.ShownName} cumplió parte del encargo «{r.Mission.Name}» y cobró su parte.";

        static string Key(MissionResult result) => result switch
        {
            MissionResult.Success => "success",
            MissionResult.Partial => "partial",
            MissionResult.Failure => "failure",
            _ => "defeat",
        };

        // Replaces {slot}s. Null if any slot is missing. {El_E}, {Los_Es}... capitalize the value; place and enemy slots are also
        // capitalized at the start of a sentence; names are left exactly as written. "de el"/"a el" contract to "del"/"al".
        public static string Fill(string text, IReadOnlyDictionary<string, string> slots)
        {
            bool missing = false;
            string filled = Slot.Replace(text, match =>
            {
                string key = match.Groups[1].Value;
                if (!slots.TryGetValue(key, out string value))
                {
                    if (key.Length == 0 || !char.IsUpper(key[0]) || !slots.TryGetValue(char.ToLowerInvariant(key[0]) + key.Substring(1), out value))
                    {
                        missing = true;
                        return "";
                    }
                    return Capitalize(value);
                }
                return !NameSlots.Contains(key) && SentenceStart(text, match.Index) ? Capitalize(value) : value;
            });
            if (missing) return null;
            return filled.Replace(" de el ", " del ").Replace(" a el ", " al ");
        }

        static bool SentenceStart(string text, int index)
        {
            int i = index - 1;
            while (i >= 0 && (text[i] == ' ' || text[i] == '¡' || text[i] == '¿' || text[i] == '"')) i--;
            return i < 0 || text[i] == '.' || text[i] == '!' || text[i] == '?';
        }

        static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        // A short line an adventurer says in the hall: one of their traits' lines for the moment, or anyone's.
        // Moments: "board", "good", "bad", "rejected", "arrival", "ascension". Null if nothing fits.
        // exclude: filled lines already said (a rumour round), never picked again.
        public string Chatter(IList<string> traits, string moment, Random rng, IReadOnlyDictionary<string, string> slots = null, ICollection<string> exclude = null)
        {
            slots ??= new Dictionary<string, string>();
            var lines = data.Chatter.FindAll(c => c.Moment == moment && (c.Trait == null || (traits != null && traits.Contains(c.Trait)))
                && Fill(c.Text, slots) is string filled && (exclude == null || !exclude.Contains(filled)));
            var own = lines.FindAll(c => c.Trait != null);
            var pool = own.Count > 0 && (own.Count == lines.Count || rng.NextDouble() < 0.75) ? own : lines;
            return pool.Count == 0 ? null : Fill(pool[rng.Next(pool.Count)].Text, slots);
        }

        // Lines of the data that can be told today: in use and with slots this build can fill.
        public static readonly string[] KnownSlots = { "A", "B", "G", "M", "P", "W", "R", "N", "K", "X", "un_E", "el_E", "Es", "los_Es", "El_E", "Los_Es", "Un_E" };
        public static bool Usable(ReportTemplate t) =>
            t.Disabled == null && Slot.Matches(t.Text).Cast<Match>().All(m => KnownSlots.Contains(m.Groups[1].Value));
    }
}
