using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace AdventurersGuild.Core
{
    // Save format: plain data, no Unity types, so a server can keep the same JSON in a database.
    // Adding a field: just add it. Older saves lack it and it loads as the CLR default (0, null; field initializers do NOT run),
    // so read new fields with a fallback. Bump Version only when old saves need converting.
    public class SaveData
    {
        public int Version;
        public int Copper, Debt, ResourceValue;
        public int[] Built; // per Building, by enum index
        public List<AdventurerData> Adventurers;
        public List<MissionData> Board;
        public List<WeaponData> Storage;
        public List<PlacementData> Placements; // presentation only: mapped by the Game layer, ignored by the rules
        public int HallSeed; // look of the hall and its furniture (presentation only); missing in older saves: 0
        public int Reputation;            // with the Crown; missing before version 6: 0
        public Rank GuildRank;            // the guild's own rank; missing before version 6: F
        public List<RelationData> Relations; // affinity between two adventurers, by their index in Adventurers
        public List<DeedData> Deeds;      // the wall of deeds
        // Days, the Crown's daily contracts and the receptionist. Missing in older saves: day 0, so the first day dawns on
        // loading and the Crown posts its batch; the receptionist at the counter with the cautious policy.
        public int Day;
        public double DayTime;
        public bool ReceptionistDismissed;
        public ReceptionPolicy Policy;
        // Version 7: named resources in stock, the market's seed, the plot price and the adventurers' homes.
        public List<StockData> Stock;
        public int MarketSeed;
        public int PlotPrice;           // missing before version 7: the default price
        public List<HomeData> Homes;
        // Version 8: the guild buys resources from the adventurers and sells them to the Crown or in its display cases.
        // Missing: the default buying price and markup, everything marked for the Crown, empty cases.
        public int? BuyShare, ShopMarkup;
        public List<StockData> Shop;
        public List<UseData> Uses;
    }

    public class RelationData { public int A, B, Affinity; }

    public class StockData { public string Id; public int Units; }

    public class UseData { public string Id; public ResourceUse Use; }

    public class HomeData
    {
        public int Owner;         // index in Adventurers
        public int Plot;
        public HomeStage Stage;
        public bool Building;
        public int Seed;
    }

    public class DeedData
    {
        public DeedKind Kind;
        public Rank Rank;
        public string Text;
    }

    public class AdventurerData
    {
        public string Name;
        public AdventurerClass Class;
        public Rank Rank;
        public int Level, Experience, AscensionCooldown, Copper, Gear;
        public WeaponData Weapon;  // main hand; the name single-weapon saves used, so their weapon lands there
        public WeaponData OffHand; // null (and missing before version 4): empty
        public string ViewerId; // null (and missing in older saves): one of the guild's own NPCs
        public List<string> Traits; // trait ids; missing before version 6: given from the user id or name (Guild.EnsureTraits)
        public int? Tent;           // their pitch in the camp; missing before version 7: given one on loading
        public List<StockData> Pack; // resources they carry; missing before version 8: none
    }

    // A weapon is rebuilt from its family and seeds. Rarity is passed back as the forced rarity: when it was not forced it equals
    // the rolled one, and the roll is consumed either way, so the result is identical.
    public class WeaponData
    {
        public WeaponFamily Family; // missing before version 4: 0, a sword
        public int BlueprintSeed, ValueSeed;
        public Rarity Rarity;
        public int? AppraisedValue;
    }

    public class MissionData
    {
        public string Name;
        public Rank Rank;
        public bool IsDungeon;
        public int Reward;
        public double Difficulty;
        public bool IsAscension;
        public int PostedDay; // missing in older saves: 0, not a daily contract, never expires
        public bool Night;    // a night contract; missing before version 8: false
    }

    public class PlacementData
    {
        public Building Type;   // the building, when Piece is null
        public string Piece;    // a decorative piece (no rule effect), named by the Game layer; null for a building
        public int Seed;        // which variant of the piece; missing before version 5, derived from the position on loading
        public float X, Y, Z, Yaw; // world position and rotation around the vertical, in degrees
    }

    // Where the JSON text lives. Read returns null when there is no save.
    public interface ISaveRepository
    {
        string Read();
        void Write(string json);
        void SetAside(); // keeps an unreadable save out of the way without deleting it
    }

    public class MemorySaveRepository : ISaveRepository
    {
        public string Json, SetAsideJson;
        public string Read() => Json;
        public void Write(string json) => Json = json;
        public void SetAside() { SetAsideJson = Json; Json = null; }
    }

    public class FileSaveRepository : ISaveRepository
    {
        public readonly string Path;
        public FileSaveRepository(string path) { Path = path; }

        public string Read() => File.Exists(Path) ? File.ReadAllText(Path) : null;

        // Atomic: a crash mid-write leaves the previous save intact.
        public void Write(string json)
        {
            string temp = Path + ".tmp";
            File.WriteAllText(temp, json);
            if (File.Exists(Path)) File.Replace(temp, Path, null);
            else File.Move(temp, Path);
        }

        public void SetAside()
        {
            if (File.Exists(Path)) File.Move(Path, $"{Path}.bad-{DateTime.Now:yyyyMMdd-HHmmss}");
        }
    }

    public static class SaveFormat
    {
        // 2: class, level and ascension cooldown; rank no longer comes from experience. 3: 15-level tiers up to level 100.
        // 4: weapon families and two hands; every older weapon is a sword, and an adventurer's one weapon is the main hand.
        // 5: placements carry a seed (older ones get one from their position), stand on the floor, and may be decorations.
        // 6: personality traits, relationships, the guild's rank and reputation, the wall of deeds. Older adventurers get their
        //    traits from their user id or name once the narrative data is loaded (Guild.EnsureTraits); the guild starts at F.
        // Days, daily contracts and the receptionist were added within version 6: their missing fields need no converting.
        // 7: named resources, plots and houses. Older saves get the default plot price; their loose ResourceValue stays and is
        //    sold with the stock; everyone has a tent and no plot; tents are pitched on loading.
        // 8: the 24-minute day (an older DayTime keeps its share of the 10-minute day), night contracts, resources the guild buys
        //    from the adventurers and its display cases. The guild's older stock stays its stock, marked for the Crown.
        public const int Version = 8;
        const double OldDaySeconds = 600;
        // In netstandard and Mono: no extra package, and it handles nullables and lists. Enums are written as numbers.
        static readonly DataContractJsonSerializer Serializer = new DataContractJsonSerializer(typeof(SaveData));

        public static string Write(SaveData data)
        {
            using var stream = new MemoryStream();
            Serializer.WriteObject(stream, data);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        // Throws for corrupt or truncated text and for a version newer than this build understands.
        public static SaveData Read(string json)
        {
            SaveData data;
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                data = (SaveData)Serializer.ReadObject(stream);
            if (data == null || data.Version < 1) throw new SerializationException("Not a guild save");
            if (data.Version > Version) throw new SerializationException($"Save version {data.Version} is newer than {Version}");
            foreach (var a in data.Adventurers ?? new List<AdventurerData>())
            {
                if (a == null) continue; // Restore rejects it
                // Version 1 had no class: give a fixed one from the name. Its missing level loads as 0 and Restore
                // clamps it to the first level of the rank; its experience (progress toward the next rank) is kept as level experience.
                if (data.Version < 2) a.Class = ClassFromName(a.Name);
                if (data.Version == 2) FromTenLevelTiers(a);
                if (data.Version < 6) a.Traits = null; // already missing; said here so it does not hinge on that
                if (!Enum.IsDefined(typeof(AdventurerClass), a.Class)) throw new SerializationException($"Unknown class {(int)a.Class}");
            }
            var weapons = new List<WeaponData>(data.Storage ?? new List<WeaponData>());
            foreach (var a in data.Adventurers ?? new List<AdventurerData>())
                if (a != null) weapons.AddRange(new[] { a.Weapon, a.OffHand });
            foreach (var w in weapons)
            {
                if (w == null) continue;
                if (data.Version < 4) w.Family = WeaponFamily.Sword; // already 0 when missing; said here so it does not hinge on that
                if (!Enum.IsDefined(typeof(WeaponFamily), w.Family)) throw new SerializationException($"Unknown weapon family {(int)w.Family}");
            }
            foreach (var p in data.Placements ?? new List<PlacementData>())
            {
                if (p == null || data.Version >= 5) continue;
                p.Seed = SeedFromPosition(p.X, p.Z);
                p.Y = 0; // the old gray boxes were centred on their half height; furniture stands on the floor
            }
            data.Placements?.RemoveAll(p => p == null);
            if (data.Version < 7) data.PlotPrice = Guild.DefaultPlotPrice;
            if (data.Version < 8) data.DayTime = data.DayTime * Guild.DaySeconds / OldDaySeconds;
            data.Version = Version;
            return data;
        }

        // Stable across runs and platforms: the same old placement always becomes the same variant. Positions are on a 0.5 m grid.
        public static int SeedFromPosition(float x, float z)
        {
            unchecked
            {
                int h = (int)Math.Round(x * 2) * 73856093 ^ (int)Math.Round(z * 2) * 19349663;
                return h & int.MaxValue;
            }
        }

        // Version 2 had 10-level tiers (F 1-10 ... S 61-70). Keeps each one's place in its tier, proportionally (first stays first,
        // top stays top and can still ascend), and the fraction of the way to the next level, measured on the old curve (25 × 1.1^n).
        static void FromTenLevelTiers(AdventurerData a)
        {
            const int oldSize = 10;
            int oldPlace = Math.Clamp(a.Level - (oldSize * (int)a.Rank + 1), 0, oldSize - 1);
            int oldNeed = (int)(25 * Math.Pow(1.1, oldSize * (int)a.Rank + oldPlace));
            a.Level = Adventurer.MinLevel(a.Rank) + (int)Math.Round(oldPlace * (Adventurer.TierSize(a.Rank) - 1) / (double)(oldSize - 1));
            a.Experience = (int)((long)Math.Clamp(a.Experience, 0, oldNeed - 1) * Adventurer.ExperienceToLevelUp(a.Level) / oldNeed);
        }

        static AdventurerClass ClassFromName(string name) =>
            (AdventurerClass)(StableHash(name) % Enum.GetValues(typeof(AdventurerClass)).Length);

        // Stable across runs and platforms, unlike string.GetHashCode. Never negative.
        public static int StableHash(string text)
        {
            int hash = 0;
            unchecked { foreach (char c in text ?? "") hash = hash * 31 + c; }
            return hash & int.MaxValue;
        }

        // Missions in flight are not saved as such: closing the game cancels them, with no payout and no penalty
        // (authorizing is free, so no money moved), and they go back on the board. NPC state is never saved.
        public static SaveData Capture(Guild g, IEnumerable<Mission> inFlight)
        {
            var data = new SaveData
            {
                Version = Version, Copper = g.Copper, Debt = g.Debt, ResourceValue = g.ResourceValue,
                Built = (int[])g.built.Clone(),
                Adventurers = g.Adventurers.ConvertAll(a => new AdventurerData
                {
                    Name = a.Name, Class = a.Class, Rank = a.Rank, Level = a.Level, Experience = a.Experience,
                    AscensionCooldown = a.AscensionCooldown, Copper = a.Copper, Gear = a.Gear,
                    Weapon = Of(a.MainHand), OffHand = Of(a.OffHand), ViewerId = a.ViewerId,
                    Traits = a.Traits == null ? null : new List<string>(a.Traits), Tent = a.Tent, Pack = Of(a.Pack),
                }),
                Board = g.Board.ConvertAll(Of),
                Storage = g.Storage.ConvertAll(Of),
                Reputation = g.Reputation, GuildRank = g.Rank,
                Relations = new List<RelationData>(),
                Deeds = g.Deeds.ConvertAll(d => new DeedData { Kind = d.Kind, Rank = d.Rank, Text = d.Text }),
                Day = g.Day, DayTime = g.DayTime, ReceptionistDismissed = g.ReceptionistDismissed, Policy = g.Policy,
                Stock = Of(g.Stock),
                MarketSeed = g.Seed, PlotPrice = g.PlotPrice,
                Homes = g.Homes.ConvertAll(h => new HomeData { Owner = g.Adventurers.IndexOf(h.Owner), Plot = h.Plot, Stage = h.Stage, Building = h.Building, Seed = h.Seed }),
                BuyShare = g.BuyShare, ShopMarkup = g.ShopMarkup, Shop = Of(g.Shop),
                Uses = g.Uses.Select(p => new UseData { Id = p.Key, Use = p.Value }).OrderBy(u => u.Id, StringComparer.Ordinal).ToList(),
            };
            foreach (var (a, b, affinity) in g.Relations())
                if (affinity != 0) data.Relations.Add(new RelationData { A = g.Adventurers.IndexOf(a), B = g.Adventurers.IndexOf(b), Affinity = affinity });
            var added = new HashSet<Mission>(g.Board); // party members share one mission object
            foreach (var m in inFlight)
                if (added.Add(m)) data.Board.Add(Of(m));
            return data;
        }

        public static Guild Restore(SaveData d)
        {
            var g = new Guild { Copper = d.Copper, Debt = d.Debt, ResourceValue = d.ResourceValue };
            if (d.Built != null) Array.Copy(d.Built, g.built, Math.Min(d.Built.Length, g.built.Length));
            foreach (var a in d.Adventurers ?? new List<AdventurerData>())
            {
                var adventurer = new Adventurer(a.Name ?? "?", a.Rank)
                {
                    Class = a.Class, Level = Math.Clamp(a.Level, Adventurer.MinLevel(a.Rank), Adventurer.MaxLevel(a.Rank)),
                    Experience = a.Experience, AscensionCooldown = Math.Max(0, a.AscensionCooldown), Copper = a.Copper, Gear = a.Gear,
                    MainHand = Of(a.Weapon), OffHand = Of(a.OffHand), ViewerId = a.ViewerId,
                    Traits = a.Traits?.FindAll(id => !string.IsNullOrEmpty(id)), Tent = a.Tent >= 0 ? a.Tent : null,
                };
                Units(a.Pack, adventurer.Pack);
                // A pair no hands can hold (only a hand-edited save): the off hand waits in the storage instead.
                if (!Adventurer.CanHold(adventurer.MainHand, adventurer.OffHand)) { g.Storage.Add(adventurer.OffHand); adventurer.OffHand = null; }
                adventurer.GainExperience(0); // levels up any banked experience (version 1) and empties it at the top level
                g.Adventurers.Add(adventurer);
            }
            foreach (var m in d.Board ?? new List<MissionData>())
                g.Board.Add(new Mission(m.Name ?? "?", m.Rank, m.IsDungeon, m.Reward, m.Difficulty == 0 ? 1 : m.Difficulty)
                    { IsAscension = m.IsAscension, PostedDay = Math.Max(0, m.PostedDay), Night = m.Night });
            // A clock the save cannot back (only a hand-edited one) is pulled into the day; an unknown policy is the cautious one.
            g.Day = Math.Max(0, d.Day);
            g.DayTime = double.IsNaN(d.DayTime) ? 0 : Math.Clamp(d.DayTime, 0, Guild.DaySeconds * 0.99);
            g.ReceptionistDismissed = d.ReceptionistDismissed;
            g.Policy = Enum.IsDefined(typeof(ReceptionPolicy), d.Policy) ? d.Policy : ReceptionPolicy.Cautious;
            foreach (var s in d.Storage ?? new List<WeaponData>()) g.Storage.Add(Of(s));
            // Relations pointing at no one (only a hand-edited save) are dropped; a rank the save cannot back is clamped.
            foreach (var r in d.Relations ?? new List<RelationData>())
                if (r != null && r.A >= 0 && r.B >= 0 && r.A < g.Adventurers.Count && r.B < g.Adventurers.Count)
                    g.SetAffinity(g.Adventurers[r.A], g.Adventurers[r.B], r.Affinity);
            g.Rank = (Rank)Math.Clamp((int)d.GuildRank, (int)Rank.F, (int)Rank.S);
            g.Earn(Math.Max(0, d.Reputation)); // also catches up a rank the reputation already earned
            foreach (var deed in d.Deeds ?? new List<DeedData>())
                if (deed != null && deed.Text != null && Enum.IsDefined(typeof(DeedKind), deed.Kind))
                    g.Deeds.Add(new Deed { Kind = deed.Kind, Rank = (Rank)Math.Clamp((int)deed.Rank, 0, (int)Rank.S), Text = deed.Text });
            // Resources and homes: entries a hand-edited save cannot back (no owner, a plot or owner twice) are dropped.
            Units(d.Stock, g.Stock);
            Units(d.Shop, g.Shop);
            foreach (var u in d.Uses ?? new List<UseData>())
                if (u != null && !string.IsNullOrEmpty(u.Id) && Enum.IsDefined(typeof(ResourceUse), u.Use) && u.Use != ResourceUse.Crown) g.Uses[u.Id] = u.Use;
            g.SetBuyShare(d.BuyShare ?? Guild.DefaultBuyShare);
            g.SetShopMarkup(d.ShopMarkup ?? Guild.DefaultShopMarkup);
            g.Seed = d.MarketSeed;
            g.SetPlotPrice(d.PlotPrice > 0 ? d.PlotPrice : Guild.DefaultPlotPrice); // 0: a save written from code without it
            foreach (var h in d.Homes ?? new List<HomeData>())
                if (h != null && h.Owner >= 0 && h.Owner < g.Adventurers.Count && h.Plot >= 0 && Enum.IsDefined(typeof(HomeStage), h.Stage)
                    && !g.PlotTaken(h.Plot) && g.HomeOf(g.Adventurers[h.Owner]) == null)
                    g.Homes.Add(new Home { Owner = g.Adventurers[h.Owner], Plot = h.Plot, Stage = h.Stage, Building = h.Building && h.Stage < HomeStage.Manor, Seed = h.Seed });
            return g;
        }

        // The saved guild, or null to start a new one. A save that cannot be read is set aside, never overwritten.
        public static Guild Load(ISaveRepository repository, Action<string> warn, out SaveData data)
        {
            data = null;
            string json = repository.Read();
            if (json == null) return null;
            try
            {
                data = Read(json);
                return Restore(data);
            }
            catch (Exception e)
            {
                warn($"Unreadable save set aside, starting a new game: {e.Message}");
                repository.SetAside();
                data = null;
                return null;
            }
        }

        static List<StockData> Of(Dictionary<string, int> units) =>
            units.Select(p => new StockData { Id = p.Key, Units = p.Value }).OrderBy(s => s.Id, StringComparer.Ordinal).ToList();

        // Entries a hand-edited save cannot back (no id, no units) are dropped; an id twice adds up.
        static void Units(List<StockData> from, Dictionary<string, int> to)
        {
            foreach (var s in from ?? new List<StockData>())
                if (s != null && !string.IsNullOrEmpty(s.Id) && s.Units > 0) to[s.Id] = (to.TryGetValue(s.Id, out int had) ? had : 0) + s.Units;
        }

        static WeaponData Of(Weapon s) => s == null ? null
            : new WeaponData { Family = s.Family, BlueprintSeed = s.BlueprintSeed, ValueSeed = s.ValueSeed, Rarity = s.Rarity, AppraisedValue = s.AppraisedValue };

        static Weapon Of(WeaponData d)
        {
            if (d == null) return null;
            var s = WeaponGenerator.Generate(d.Family, d.BlueprintSeed, d.ValueSeed, d.Rarity);
            s.AppraisedValue = d.AppraisedValue;
            return s;
        }

        static MissionData Of(Mission m) =>
            new MissionData { Name = m.Name, Rank = m.Rank, IsDungeon = m.IsDungeon, Reward = m.Reward, Difficulty = m.Difficulty, IsAscension = m.IsAscension, PostedDay = m.PostedDay, Night = m.Night };
    }
}
