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
    public enum ErrandType { Hunt, Gather, Recover }
    public enum ErrandDistance { Near, Medium, Far }
    public enum ErrandResult { Completed, Partial, Failed }
    public enum ErrandSpecies { Slime, Goblin, Wolf, Bandit }
    public enum ErrandSpot { Patrol, Camp, Bridge } // Bridge: only where a repair is due; nobody camps on it
    public enum ErrandGoalKind { Clear, Bring, Herd, Free, Repair, Track, Defend, Escort, Investigate, Nest, Beast, Raid, Cargo, Game }

    public static class ErrandTuning
    {
        public const int BaseReward = 100, NearHours = 3, MediumHours = 6, FarHours = 12, RewardRounding = 10;
        public const int DefaultWeight = 10, MaxZones = 6;
        public const int MinSuspects = 3, MaxSuspects = 4;
        public const double NearPayFactor = 1.0, MediumPayFactor = 1.3, FarPayFactor = 1.8;
        public const double PartialThreshold = 0.5, ProgressEpsilon = 1e-9, ZoneReuseChance = 0.5;

        public static double DistanceFactor(ErrandDistance d) =>
            d == ErrandDistance.Near ? NearPayFactor : d == ErrandDistance.Medium ? MediumPayFactor : FarPayFactor;

        public static int DistanceHours(ErrandDistance d) =>
            d == ErrandDistance.Near ? NearHours : d == ErrandDistance.Medium ? MediumHours : FarHours;

        public static int RewardFor(Rank rank, ErrandDistance distance, double pay)
        {
            double raw = BaseReward * ((int)rank + 1) * DistanceFactor(distance) * pay;
            return (int)Math.Round(raw / RewardRounding, MidpointRounding.AwayFromZero) * RewardRounding;
        }
    }

    public class ErrandSigner { public string Id, Name; }
    public class ErrandObject { public string Id, One, Many; public int Rarity; public IReadOnlyList<string> Needs; }
    public class ErrandMap { public string Id, Biome; public IReadOnlyList<string> Provides; }
    public class ErrandPlace { public string Tag, Name; }
    public class ErrandZone { public int Id, Seed, Uses; public string Root, MapId; public ErrandDistance Distance; }
    public class ErrandEnemyDef { public ErrandSpecies Species; public ErrandSpot At; public int Min, Max; }
    public class ErrandGoalDef { public ErrandGoalKind Kind; public ErrandSpot Target; public string Item; public int Min, Max; }
    public class ErrandEnemyGroup { public ErrandSpecies Species; public ErrandSpot Spot; public int Count; }
    public class ErrandGoal { public ErrandGoalKind Kind; public ErrandSpot Spot; public string ItemId; public int Count; }
    public class ErrandSuspect { public string Id, Name; public IReadOnlyList<string> Clues; }
    public class ErrandOutcome { public ErrandResult Result; public double Progress; public int Pay; }

    public class ErrandTemplate
    {
        public string Id;
        public ErrandType Type;
        public IReadOnlyList<Rank> Ranks;
        public bool Night;
        public IReadOnlyList<string> Signers, Needs, Titles, Bodies;
        public IReadOnlyList<ErrandDistance> Distances;
        public double Pay;
        public int Weight;
        public IReadOnlyList<ErrandEnemyDef> Enemies;
        public IReadOnlyList<ErrandGoalDef> Goals;
        public IReadOnlyList<ErrandSuspect> Suspects;
        public bool Allows(Rank rank) => Ranks.Contains(rank);
    }

    public class Errand
    {
        public string TemplateId, MapId, Biome, SignerId, SignerName, Title, Body;
        public int Seed, Reward, Hours;
        public ErrandType Type;
        public Rank Rank;
        public bool Night;
        public ErrandDistance Distance;
        public ErrandZone Zone;
        public IReadOnlyList<ErrandEnemyGroup> Enemies;
        public IReadOnlyList<ErrandGoal> Goals;
        public IReadOnlyList<ErrandSuspect> Suspects;
    }

    public static class ErrandRules
    {
        public static ErrandOutcome Evaluate(Errand errand, IReadOnlyList<int> done, bool groupFell, bool expired)
        {
            if (errand == null) throw new ArgumentNullException(nameof(errand));
            if (done == null) throw new ArgumentNullException(nameof(done));
            if (errand.Goals == null || errand.Goals.Count == 0) throw new ArgumentException("Errand has no goals.", nameof(errand));
            if (done.Count != errand.Goals.Count) throw new ArgumentException($"Expected {errand.Goals.Count} goal values, got {done.Count}.", nameof(done));

            double sum = 0;
            bool allComplete = true;
            for (int i = 0; i < errand.Goals.Count; i++)
            {
                int count = errand.Goals[i].Count;
                int clamped = Math.Max(0, Math.Min(count, done[i]));
                if (clamped < count) allComplete = false;
                sum += count > 0 ? (double)clamped / count : 1.0;
            }

            double progress = sum / errand.Goals.Count;
            if (groupFell || expired) return new ErrandOutcome { Result = ErrandResult.Failed, Progress = progress, Pay = 0 };
            if (allComplete) return new ErrandOutcome { Result = ErrandResult.Completed, Progress = 1.0, Pay = errand.Reward };
            if (progress + ErrandTuning.ProgressEpsilon >= ErrandTuning.PartialThreshold)
                return new ErrandOutcome { Result = ErrandResult.Partial, Progress = progress, Pay = (int)Math.Round(errand.Reward * progress, MidpointRounding.AwayFromZero) };
            return new ErrandOutcome { Result = ErrandResult.Failed, Progress = progress, Pay = 0 };
        }
    }

    // Rule-based Game Master data and generator: parses JSON definitions, validates cross-references and rolls deterministic errands.
    public class ErrandLibrary
    {
        [DataContract] class FileDto
        {
            [DataMember] public List<SignerDto> Signers;
            [DataMember] public List<ObjectDto> Objects;
            [DataMember] public List<MapDto> Maps;
            [DataMember] public List<string> Roots;
            [DataMember] public List<PlaceDto> Places;
            [DataMember] public List<TemplateDto> Errands;
        }
        [DataContract] class SignerDto { [DataMember] public string Id; [DataMember] public string Name; }
        [DataContract] class ObjectDto { [DataMember] public string Id; [DataMember] public string One; [DataMember] public string Many; [DataMember] public int Rarity; [DataMember] public List<string> Needs; }
        [DataContract] class MapDto { [DataMember] public string Id; [DataMember] public string Biome; [DataMember] public List<string> Provides; }
        [DataContract] class PlaceDto { [DataMember] public string Tag; [DataMember] public string Name; }
        [DataContract] class EnemyDto { [DataMember] public string Species; [DataMember] public string At; [DataMember] public int Min; [DataMember] public int Max; }
        [DataContract] class GoalDto { [DataMember] public string Do; [DataMember] public string Target; [DataMember] public string Item; [DataMember] public int Min; [DataMember] public int Max; }
        [DataContract] class SuspectDto { [DataMember] public string Id; [DataMember] public string Name; [DataMember] public List<string> Clues; }
        [DataContract] class TemplateDto
        {
            [DataMember] public string Id; [DataMember] public string Type; [DataMember] public string Ranks;
            [DataMember] public bool Night;
            [DataMember] public List<string> Signers; [DataMember] public List<string> Needs; [DataMember] public List<string> Distances;
            [DataMember] public double? Pay; [DataMember] public int? Weight;
            [DataMember] public List<EnemyDto> Enemies; [DataMember] public List<GoalDto> Goals;
            [DataMember] public List<SuspectDto> Suspects;
            [DataMember] public List<string> Titles; [DataMember] public List<string> Bodies;
        }

        static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(FileDto));
        static readonly Regex PlaceholderPattern = new Regex(@"\{([^}]*)\}", RegexOptions.Compiled);

        readonly Dictionary<string, ErrandSigner> signersById;
        readonly Dictionary<string, ErrandObject> objectsById;
        readonly Dictionary<string, ErrandMap> mapsById;
        readonly Dictionary<string, ErrandPlace> placesByTag;
        readonly Dictionary<string, ErrandTemplate> templatesById;
        readonly Dictionary<string, List<ErrandMap>> compatibleMapsById;
        readonly List<string> rootList;
        readonly List<ErrandTemplate> templateList;

        public IReadOnlyList<ErrandSigner> Signers { get; }
        public IReadOnlyList<ErrandObject> Objects { get; }
        public IReadOnlyList<ErrandMap> Maps { get; }
        public IReadOnlyList<string> Roots => rootList;
        public IReadOnlyList<ErrandPlace> Places { get; }
        public IReadOnlyList<ErrandTemplate> Templates => templateList;

        ErrandLibrary(
            List<ErrandSigner> signers, List<ErrandObject> objects, List<ErrandMap> maps,
            List<string> roots, List<ErrandPlace> places,
            List<ErrandTemplate> templates, Dictionary<string, List<ErrandMap>> compatible)
        {
            Signers = signers; Objects = objects; Maps = maps; rootList = roots; Places = places; templateList = templates;
            signersById = signers.ToDictionary(s => s.Id);
            objectsById = objects.ToDictionary(o => o.Id);
            mapsById = maps.ToDictionary(m => m.Id);
            placesByTag = places.ToDictionary(p => p.Tag, StringComparer.OrdinalIgnoreCase);
            templatesById = templates.ToDictionary(t => t.Id);
            compatibleMapsById = compatible;
        }

        public ErrandSigner FindSigner(string id) => id != null && signersById.TryGetValue(id, out var v) ? v : null;
        public ErrandObject FindObject(string id) => id != null && objectsById.TryGetValue(id, out var v) ? v : null;
        public ErrandMap FindMap(string id) => id != null && mapsById.TryGetValue(id, out var v) ? v : null;
        public ErrandPlace FindPlace(string tag) => tag != null && placesByTag.TryGetValue(tag, out var v) ? v : null;
        public ErrandTemplate FindTemplate(string id) => id != null && templatesById.TryGetValue(id, out var v) ? v : null;
        public IReadOnlyList<ErrandMap> CompatibleMaps(string templateId) =>
            templateId != null && compatibleMapsById.TryGetValue(templateId, out var list) ? list : Array.Empty<ErrandMap>();

        public static ErrandLibrary Parse(IEnumerable<string> jsons)
        {
            if (jsons == null) throw new ArgumentNullException(nameof(jsons));

            var rawSigners = new List<SignerDto>();
            var rawObjects = new List<ObjectDto>();
            var rawMaps = new List<MapDto>();
            var rawRoots = new List<string>();
            var rawPlaces = new List<PlaceDto>();
            var rawTemplates = new List<TemplateDto>();

            foreach (string json in jsons)
            {
                FileDto dto;
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes((json ?? "").TrimStart('\uFEFF'))))
                    dto = (FileDto)Serializer.ReadObject(stream);
                if (dto == null) throw new SerializationException("Empty errand data.");
                if (dto.Signers != null) rawSigners.AddRange(dto.Signers);
                if (dto.Objects != null) rawObjects.AddRange(dto.Objects);
                if (dto.Maps != null) rawMaps.AddRange(dto.Maps);
                if (dto.Roots != null) rawRoots.AddRange(dto.Roots);
                if (dto.Places != null) rawPlaces.AddRange(dto.Places);
                if (dto.Errands != null) rawTemplates.AddRange(dto.Errands);
            }

            var signers = new List<ErrandSigner>();
            var signerMap = new Dictionary<string, ErrandSigner>();
            foreach (var s in rawSigners)
            {
                string id = RequireUnique(s?.Id, "signer", signerMap.ContainsKey);
                if (string.IsNullOrWhiteSpace(s.Name)) throw new ArgumentException($"Signer '{id}' is missing Name.");
                signers.Add(signerMap[id] = new ErrandSigner { Id = id, Name = s.Name });
            }

            var objects = new List<ErrandObject>();
            var objectMap = new Dictionary<string, ErrandObject>();
            foreach (var o in rawObjects)
            {
                string id = RequireUnique(o?.Id, "object", objectMap.ContainsKey);
                if (string.IsNullOrWhiteSpace(o.One) || string.IsNullOrWhiteSpace(o.Many)) throw new ArgumentException($"Object '{id}' is missing One or Many.");
                if (o.Rarity < 0) throw new ArgumentException($"Object '{id}' has negative Rarity.");
                objects.Add(objectMap[id] = new ErrandObject { Id = id, One = o.One, Many = o.Many, Rarity = o.Rarity, Needs = CleanTags(o.Needs, id) });
            }

            var maps = new List<ErrandMap>();
            var mapIds = new HashSet<string>();
            foreach (var m in rawMaps)
            {
                string id = RequireUnique(m?.Id, "map", mapIds.Contains);
                if (string.IsNullOrWhiteSpace(m.Biome)) throw new ArgumentException($"Map '{id}' is missing Biome.");
                mapIds.Add(id);
                maps.Add(new ErrandMap { Id = id, Biome = m.Biome, Provides = CleanTags(m.Provides, id) });
            }

            var roots = new List<string>();
            var rootSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string r in rawRoots)
            {
                string root = RequireUnique(r, "root", rootSet.Contains);
                rootSet.Add(root);
                roots.Add(root);
            }

            var places = new List<ErrandPlace>();
            var placeMap = new Dictionary<string, ErrandPlace>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in rawPlaces)
            {
                string tag = RequireUnique(p?.Tag, "place", placeMap.ContainsKey);
                if (string.IsNullOrWhiteSpace(p.Name) || !p.Name.Contains("{root}"))
                    throw new ArgumentException($"Place '{tag}' Name must contain '{{root}}'.");
                places.Add(placeMap[tag] = new ErrandPlace { Tag = tag, Name = p.Name });
            }

            var templates = new List<ErrandTemplate>();
            var compatible = new Dictionary<string, List<ErrandMap>>();
            foreach (var t in rawTemplates)
            {
                string id = RequireUnique(t?.Id, "errand", compatible.ContainsKey);
                var parsed = ParseTemplate(t, signerMap, objectMap, placeMap);
                var reqTags = new HashSet<string>(parsed.Needs, StringComparer.OrdinalIgnoreCase);
                foreach (var g in parsed.Goals)
                    if (g.Kind == ErrandGoalKind.Bring || g.Kind == ErrandGoalKind.Repair || g.Kind == ErrandGoalKind.Game)
                        foreach (string tag in objectMap[g.Item].Needs) reqTags.Add(tag);

                var matching = maps.FindAll(m => ProvidesAll(m, reqTags));
                if (matching.Count == 0) throw new ArgumentException($"Errand '{id}' has no compatible map.");

                foreach (string title in parsed.Titles)
                    foreach (string body in parsed.Bodies)
                    {
                        var pairTags = new HashSet<string>(reqTags, StringComparer.OrdinalIgnoreCase);
                        foreach (string tag in MentionedPlaceTags(title)) pairTags.Add(tag);
                        foreach (string tag in MentionedPlaceTags(body)) pairTags.Add(tag);
                        if (!matching.Any(m => ProvidesAll(m, pairTags)))
                            throw new ArgumentException($"Errand '{id}' has a title/body combination with no compatible map.");
                    }

                templates.Add(parsed);
                compatible[id] = matching;
            }

            if (templates.Count > 0 && roots.Count == 0)
                throw new ArgumentException($"Errand '{templates[0].Id}' cannot be used because no roots are defined.");

            return new ErrandLibrary(signers, objects, maps, roots, places, templates, compatible);
        }

        static ErrandTemplate ParseTemplate(
            TemplateDto t, Dictionary<string, ErrandSigner> signers,
            Dictionary<string, ErrandObject> objects, Dictionary<string, ErrandPlace> places)
        {
            string id = t.Id;
            var type = ParseEnum<ErrandType>(t.Type, id, "type");

            if (string.IsNullOrWhiteSpace(t.Ranks)) throw new ArgumentException($"Errand '{id}' has no ranks.");
            var ranks = t.Ranks.Select(c => ParseEnum<Rank>(c.ToString(), id, "rank")).Distinct().ToList();

            if (t.Signers == null || t.Signers.Count == 0) throw new ArgumentException($"Errand '{id}' has no signers.");
            foreach (string sId in t.Signers)
                if (string.IsNullOrWhiteSpace(sId) || !signers.ContainsKey(sId))
                    throw new ArgumentException($"Errand '{id}' references unknown signer '{sId}'.");

            if (t.Distances == null || t.Distances.Count == 0) throw new ArgumentException($"Errand '{id}' has no distances.");
            var distances = t.Distances.Select(d => ParseEnum<ErrandDistance>(d, id, "distance")).ToList();

            double pay = t.Pay ?? 1.0;
            if (double.IsNaN(pay) || double.IsInfinity(pay) || pay <= 0) throw new ArgumentException($"Errand '{id}' has invalid Pay {pay}.");

            int weight = t.Weight ?? ErrandTuning.DefaultWeight;
            if (weight < 1) throw new ArgumentException($"Errand '{id}' has invalid Weight {weight}.");

            var enemies = new List<ErrandEnemyDef>();
            var occupiedSpots = new HashSet<ErrandSpot>();
            foreach (var e in t.Enemies ?? Enumerable.Empty<EnemyDto>())
            {
                if (e == null) throw new ArgumentException($"Errand '{id}' has a null enemy entry.");
                var species = ParseEnum<ErrandSpecies>(e.Species, id, "species");
                var spot = ParseEnum<ErrandSpot>(e.At, id, "spot");
                if (spot == ErrandSpot.Bridge) throw new ArgumentException($"Errand '{id}' puts enemies on the bridge.");
                if (e.Min < 1 || e.Max < e.Min) throw new ArgumentException($"Errand '{id}' has invalid enemy range {e.Min}..{e.Max}.");
                enemies.Add(new ErrandEnemyDef { Species = species, At = spot, Min = e.Min, Max = e.Max });
                occupiedSpots.Add(spot);
            }

            if (t.Goals == null || t.Goals.Count == 0) throw new ArgumentException($"Errand '{id}' has no goals.");
            var goals = new List<ErrandGoalDef>();
            var bringItems = new HashSet<string>();
            var repairItems = new HashSet<string>();
            var gameItems = new HashSet<string>();
            var uniqueVerbKinds = new HashSet<ErrandGoalKind>();
            bool hasCampClear = false, hasTrack = false;
            ErrandGoalDef investigateGoal = null;
            foreach (var g in t.Goals)
            {
                if (g == null) throw new ArgumentException($"Errand '{id}' has a null goal entry.");
                var kind = ParseEnum<ErrandGoalKind>(GoalVerb(g.Do), id, "goal");
                if (kind == ErrandGoalKind.Clear)
                {
                    var target = ParseEnum<ErrandSpot>(g.Target, id, "spot");
                    if (!occupiedSpots.Contains(target)) throw new ArgumentException($"Errand '{id}' clears '{target}' with no enemy group.");
                    if (target == ErrandSpot.Camp) hasCampClear = true;
                    goals.Add(new ErrandGoalDef { Kind = kind, Target = target });
                }
                else if (kind == ErrandGoalKind.Bring)
                {
                    if (string.IsNullOrWhiteSpace(g.Item) || !objects.ContainsKey(g.Item)) throw new ArgumentException($"Errand '{id}' references unknown object '{g.Item}'.");
                    if (g.Min < 1 || g.Max < g.Min) throw new ArgumentException($"Errand '{id}' has invalid bring range {g.Min}..{g.Max} for '{g.Item}'.");
                    if (repairItems.Contains(g.Item) || gameItems.Contains(g.Item)) throw new ArgumentException($"Errand '{id}' cannot reuse '{g.Item}' across goal kinds.");
                    if (!bringItems.Add(g.Item)) throw new ArgumentException($"Errand '{id}' has duplicate bring goal for '{g.Item}'.");
                    goals.Add(new ErrandGoalDef { Kind = kind, Item = g.Item, Min = g.Min, Max = g.Max });
                }
                else if (kind == ErrandGoalKind.Game)
                {
                    if (!IsGameItem(g.Item) || !objects.ContainsKey(g.Item)) throw new ArgumentException($"Errand '{id}' references invalid game item '{g.Item}'.");
                    if (g.Min < 1 || g.Max < g.Min) throw new ArgumentException($"Errand '{id}' has invalid game range {g.Min}..{g.Max} for '{g.Item}'.");
                    if (bringItems.Contains(g.Item) || repairItems.Contains(g.Item)) throw new ArgumentException($"Errand '{id}' cannot reuse '{g.Item}' across goal kinds.");
                    if (!gameItems.Add(g.Item)) throw new ArgumentException($"Errand '{id}' has duplicate game goal for '{g.Item}'.");
                    goals.Add(new ErrandGoalDef { Kind = kind, Item = g.Item, Min = g.Min, Max = g.Max });
                }
                else if (kind == ErrandGoalKind.Repair)
                {
                    if (!uniqueVerbKinds.Add(kind)) throw new ArgumentException($"Errand '{id}' has duplicate {kind} goal.");
                    if (string.IsNullOrWhiteSpace(g.Item) || !objects.ContainsKey(g.Item)) throw new ArgumentException($"Errand '{id}' references unknown object '{g.Item}'.");
                    if (g.Min < 1 || g.Max < g.Min) throw new ArgumentException($"Errand '{id}' has invalid repair range {g.Min}..{g.Max} for '{g.Item}'.");
                    if (bringItems.Contains(g.Item) || gameItems.Contains(g.Item)) throw new ArgumentException($"Errand '{id}' cannot use '{g.Item}' for both {kind} and Bring/Game.");
                    repairItems.Add(g.Item);
                    goals.Add(new ErrandGoalDef { Kind = kind, Target = string.IsNullOrEmpty(g.Target) ? default : ParseEnum<ErrandSpot>(g.Target, id, "spot"), Item = g.Item, Min = g.Min, Max = g.Max });
                }
                else
                {
                    if (!uniqueVerbKinds.Add(kind)) throw new ArgumentException($"Errand '{id}' has duplicate {kind} goal.");
                    if (g.Min < 1 || g.Max < g.Min) throw new ArgumentException($"Errand '{id}' has invalid {kind} range {g.Min}..{g.Max}.");
                    if ((kind == ErrandGoalKind.Free || kind == ErrandGoalKind.Track) && !occupiedSpots.Contains(ErrandSpot.Camp))
                        throw new ArgumentException($"Errand '{id}' has a {kind} goal with no enemy group at Camp.");
                    if (kind == ErrandGoalKind.Defend && !occupiedSpots.Contains(ErrandSpot.Patrol))
                        throw new ArgumentException($"Errand '{id}' has a Defend goal with no enemy group at Patrol.");
                    if (kind == ErrandGoalKind.Escort && (g.Min != 1 || g.Max != 1))
                        throw new ArgumentException($"Errand '{id}' has an Escort goal whose range must be 1..1.");
                    if (kind == ErrandGoalKind.Cargo && (g.Min != 1 || g.Max != 1))
                        throw new ArgumentException($"Errand '{id}' has a Cargo goal whose range must be 1..1.");
                    if (kind == ErrandGoalKind.Nest && !enemies.Any(e => e.Species == ErrandSpecies.Wolf || e.Species == ErrandSpecies.Slime))
                        throw new ArgumentException($"Errand '{id}' has a Nest goal with no Wolf or Slime enemy group.");
                    if (kind == ErrandGoalKind.Raid && !enemies.Any(e => e.At == ErrandSpot.Camp && (e.Species == ErrandSpecies.Bandit || e.Species == ErrandSpecies.Goblin)))
                        throw new ArgumentException($"Errand '{id}' has a Raid goal with no Bandit or Goblin group at Camp.");
                    if (kind == ErrandGoalKind.Track) hasTrack = true;
                    if (g.Item != null && !(kind == ErrandGoalKind.Beast && g.Item == ErrandRunTuning.BearBeastId))
                        throw new ArgumentException($"Errand '{id}' has a {kind} goal with an unknown item '{g.Item}'.");
                    var def = new ErrandGoalDef { Kind = kind, Item = g.Item, Min = g.Min, Max = g.Max };
                    if (kind == ErrandGoalKind.Investigate) investigateGoal = def;
                    goals.Add(def);
                }
            }
            if (hasTrack && !hasCampClear)
                throw new ArgumentException($"Errand '{id}' has a Track goal without a Clear goal on Camp.");

            var suspects = ParseSuspects(t.Suspects, id, investigateGoal);

            var textItems = new HashSet<string>(bringItems);
            textItems.UnionWith(gameItems);

            return new ErrandTemplate
            {
                Id = id, Type = type, Ranks = ranks, Night = t.Night, Signers = new List<string>(t.Signers),
                Needs = CleanTags(t.Needs, id), Distances = distances, Pay = pay, Weight = weight, Enemies = enemies, Goals = goals,
                Suspects = suspects,
                Titles = ValidateTexts(t.Titles, id, "titles", textItems, places),
                Bodies = ValidateTexts(t.Bodies, id, "bodies", textItems, places)
            };
        }

        static List<ErrandSuspect> ParseSuspects(List<SuspectDto> raw, string errandId, ErrandGoalDef investigateGoal)
        {
            if (investigateGoal == null)
            {
                if (raw != null && raw.Count > 0)
                    throw new ArgumentException($"Errand '{errandId}' defines Suspects without an Investigate goal.");
                return new List<ErrandSuspect>(0);
            }

            if (raw == null || raw.Count < ErrandTuning.MinSuspects || raw.Count > ErrandTuning.MaxSuspects)
                throw new ArgumentException($"Errand '{errandId}' with Investigate goal must define {ErrandTuning.MinSuspects} to {ErrandTuning.MaxSuspects} suspects.");

            var list = new List<ErrandSuspect>(raw.Count);
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in raw)
            {
                string sId = RequireUnique(s?.Id, "suspect", ids.Contains);
                ids.Add(sId);
                if (string.IsNullOrWhiteSpace(s.Name))
                    throw new ArgumentException($"Suspect '{sId}' in errand '{errandId}' is missing Name.");
                if (s.Clues == null || s.Clues.Count < investigateGoal.Max)
                    throw new ArgumentException($"Suspect '{sId}' in errand '{errandId}' needs at least {investigateGoal.Max} clues.");
                var clues = new List<string>(s.Clues.Count);
                foreach (string line in s.Clues)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        throw new ArgumentException($"Suspect '{sId}' in errand '{errandId}' has an empty clue.");
                    clues.Add(line);
                }
                list.Add(new ErrandSuspect { Id = sId, Name = s.Name, Clues = clues });
            }
            return list;
        }

        static List<string> ValidateTexts(
            List<string> texts, string id, string field,
            HashSet<string> bringItems, Dictionary<string, ErrandPlace> places)
        {
            if (texts == null || texts.Count == 0) throw new ArgumentException($"Errand '{id}' has no {field}.");
            var result = new List<string>(texts.Count);
            foreach (string text in texts)
            {
                if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException($"Errand '{id}' has an empty entry in {field}.");
                foreach (Match m in PlaceholderPattern.Matches(text))
                {
                    string key = m.Groups[1].Value;
                    if (key.StartsWith("@", StringComparison.Ordinal))
                    {
                        string tag = key.Substring(1);
                        if (!string.Equals(tag, "zone", StringComparison.OrdinalIgnoreCase) &&
                            (string.IsNullOrWhiteSpace(tag) || !places.ContainsKey(tag)))
                            throw new ArgumentException($"Errand '{id}' uses unknown place placeholder '{{{key}}}' in {field}.");
                    }
                    else if (!bringItems.Contains(key))
                        throw new ArgumentException($"Errand '{id}' uses unknown placeholder '{{{key}}}' in {field}.");
                }
                string stripped = PlaceholderPattern.Replace(text, "");
                if (stripped.IndexOf('{') >= 0 || stripped.IndexOf('}') >= 0) throw new ArgumentException($"Errand '{id}' has an unmatched brace in {field}.");
                result.Add(text);
            }
            return result;
        }

        static IEnumerable<string> MentionedPlaceTags(string text)
        {
            foreach (Match m in PlaceholderPattern.Matches(text))
            {
                string key = m.Groups[1].Value;
                if (key.Length > 1 && key[0] == '@')
                {
                    string tag = key.Substring(1);
                    if (!string.Equals(tag, "zone", StringComparison.OrdinalIgnoreCase))
                        yield return tag;
                }
            }
        }

        static bool ProvidesAll(ErrandMap map, IEnumerable<string> tags) =>
            tags.All(tag => map.Provides.Contains(tag, StringComparer.OrdinalIgnoreCase));

        static string RequireUnique(string id, string kind, Predicate<string> exists)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException($"Missing {kind} Id.");
            if (exists(id)) throw new ArgumentException($"Duplicate {kind} id '{id}'.");
            return id;
        }

        static List<string> CleanTags(List<string> tags, string id)
        {
            var list = new List<string>();
            if (tags == null) return list;
            foreach (string tag in tags)
            {
                if (string.IsNullOrWhiteSpace(tag)) throw new ArgumentException($"Empty tag in '{id}'.");
                list.Add(tag);
            }
            return list;
        }

        static bool IsGameItem(string itemId) =>
            string.Equals(itemId, WildlifeTuning.HideId, StringComparison.Ordinal) ||
            string.Equals(itemId, WildlifeTuning.WoolId, StringComparison.Ordinal);

        // The data says "nests" for the Nest verb.
        static string GoalVerb(string raw) =>
            string.Equals(raw, "nests", StringComparison.OrdinalIgnoreCase) ? nameof(ErrandGoalKind.Nest) : raw;

        static T ParseEnum<T>(string raw, string id, string kind) where T : struct
        {
            if (!string.IsNullOrWhiteSpace(raw) && raw.All(char.IsLetter) && Enum.TryParse(raw, true, out T value) && Enum.IsDefined(typeof(T), value))
                return value;
            throw new ArgumentException($"Invalid {kind} '{raw}' in '{id}'.");
        }

        public Errand Generate(string templateId, Rank rank, int seed, List<ErrandZone> zones = null)
        {
            if (string.IsNullOrWhiteSpace(templateId) || !templatesById.TryGetValue(templateId, out var t))
                throw new ArgumentException($"Unknown errand template '{templateId}'.");
            if (!t.Allows(rank)) throw new ArgumentException($"Errand '{templateId}' does not allow rank {rank}.");

            var zoneList = zones ?? new List<ErrandZone>();
            var rng = new Random(seed);
            string titleRaw = t.Titles[rng.Next(t.Titles.Count)];
            string bodyRaw = t.Bodies[rng.Next(t.Bodies.Count)];

            var extraTags = new HashSet<string>(MentionedPlaceTags(titleRaw).Concat(MentionedPlaceTags(bodyRaw)), StringComparer.OrdinalIgnoreCase);
            var compatible = extraTags.Count == 0
                ? compatibleMapsById[t.Id]
                : compatibleMapsById[t.Id].FindAll(m => ProvidesAll(m, extraTags));
            var compatibleIds = new HashSet<string>(compatible.Select(m => m.Id));
            var usable = zoneList.FindAll(z => z != null && compatibleIds.Contains(z.MapId) && t.Distances.Contains(z.Distance));

            ErrandZone zone;
            bool reuse = usable.Count > 0 && (zoneList.Count >= ErrandTuning.MaxZones || rng.NextDouble() < ErrandTuning.ZoneReuseChance);
            if (reuse)
            {
                zone = usable[rng.Next(usable.Count)];
            }
            else
            {
                var chosenMap = compatible[rng.Next(compatible.Count)];
                var chosenDistance = t.Distances[rng.Next(t.Distances.Count)];
                int terrainSeed = rng.Next();
                var usedRoots = new HashSet<string>(zoneList.Where(z => z != null && z.Root != null).Select(z => z.Root), StringComparer.OrdinalIgnoreCase);
                var unusedRoots = rootList.FindAll(r => !usedRoots.Contains(r));
                var rootPool = unusedRoots.Count > 0 ? unusedRoots : rootList;
                string root = rootPool[rng.Next(rootPool.Count)];
                int nextId = zoneList.Count == 0 ? 1 : zoneList.Max(z => z != null ? z.Id : 0) + 1;
                zone = new ErrandZone
                {
                    Id = nextId, Root = root, MapId = chosenMap.Id,
                    Seed = terrainSeed, Distance = chosenDistance, Uses = 0
                };
                zoneList.Add(zone);
            }
            zone.Uses++;

            var map = mapsById[zone.MapId];
            var signer = signersById[t.Signers[rng.Next(t.Signers.Count)]];

            var enemies = t.Enemies.Select(e => new ErrandEnemyGroup { Species = e.Species, Spot = e.At, Count = rng.Next(e.Min, e.Max + 1) }).ToList();
            var goals = new List<ErrandGoal>(t.Goals.Count);
            var bringCounts = new Dictionary<string, int>();
            foreach (var g in t.Goals)
            {
                if (g.Kind == ErrandGoalKind.Clear)
                    goals.Add(new ErrandGoal { Kind = g.Kind, Spot = g.Target, Count = enemies.Where(e => e.Spot == g.Target).Sum(e => e.Count) });
                else
                {
                    int count = rng.Next(g.Min, g.Max + 1);
                    if (g.Kind == ErrandGoalKind.Bring || g.Kind == ErrandGoalKind.Game) bringCounts[g.Item] = count;
                    string itemId = g.Kind == ErrandGoalKind.Bring || g.Kind == ErrandGoalKind.Repair || g.Kind == ErrandGoalKind.Game
                        || g.Kind == ErrandGoalKind.Beast ? g.Item : null; // a Beast's item: which beast (ErrandRunTuning.BearBeastId)
                    goals.Add(new ErrandGoal { Kind = g.Kind, Spot = g.Target, ItemId = itemId, Count = count });
                }
            }

            var suspects = new List<ErrandSuspect>(t.Suspects?.Count ?? 0);
            if (t.Suspects != null)
                for (int i = 0; i < t.Suspects.Count; i++)
                {
                    var s = t.Suspects[i];
                    suspects.Add(new ErrandSuspect { Id = s.Id, Name = s.Name, Clues = new List<string>(s.Clues) });
                }

            return new Errand
            {
                TemplateId = t.Id, Seed = seed, Type = t.Type, Rank = rank, Night = t.Night,
                Distance = zone.Distance, Zone = zone, MapId = zone.MapId, Biome = map.Biome,
                SignerId = signer.Id, SignerName = signer.Name,
                Title = Expand(titleRaw, bringCounts, zone), Body = Expand(bodyRaw, bringCounts, zone),
                Enemies = enemies, Goals = goals, Suspects = suspects,
                Reward = ErrandTuning.RewardFor(rank, zone.Distance, t.Pay),
                Hours = ErrandTuning.DistanceHours(zone.Distance)
            };
        }

        public Errand Roll(Rank rank, int seed, List<ErrandZone> zones = null, Func<ErrandTemplate, bool> filter = null)
        {
            var eligible = templateList.FindAll(t => t.Allows(rank) && (filter == null || filter(t)));
            if (eligible.Count == 0) return null;
            var rng = new Random(seed);
            int totalWeight = eligible.Sum(t => t.Weight);
            int roll = rng.Next(totalWeight);
            ErrandTemplate picked = eligible[eligible.Count - 1];
            foreach (var t in eligible)
            {
                if (roll < t.Weight) { picked = t; break; }
                roll -= t.Weight;
            }
            return Generate(picked.Id, rank, rng.Next(), zones);
        }

        string Expand(string text, Dictionary<string, int> bringCounts, ErrandZone zone) =>
            PlaceholderPattern.Replace(text, m =>
            {
                string key = m.Groups[1].Value;
                if (key.Length > 0 && key[0] == '@')
                {
                    string tag = key.Substring(1);
                    if (string.Equals(tag, "zone", StringComparison.OrdinalIgnoreCase))
                        return zone.Root;
                    return placesByTag[tag].Name.Replace("{root}", zone.Root);
                }
                int count = bringCounts[key];
                var obj = objectsById[key];
                return $"{count} {(count == 1 ? obj.One : obj.Many)}";
            });
    }
}
