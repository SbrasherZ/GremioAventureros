using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public class SaleOffer
    {
        public Weapon Weapon;
        public int Price;
    }

    // Guild rules. No Unity: must be able to run on a headless server.
    // All randomness comes in through the Random passed in, so the server controls it.
    // Traits, relationships, the guild's own rank and its wall of deeds live in Guild.Story.cs.
    public partial class Guild
    {
        public const int StartingCopper = 500; // 5 silver handed over by the advisor in Boss tutorial step 5
        public const string DefaultGuildName = "Gremio de Aventureros";
        public const int MaxGuildNameLength = 48;
        public const KingdomId AdventurerTestKingdom = KingdomId.Corvenna;

        public KingdomId Kingdom = KingdomId.None;
        public bool Hardcore; // chosen when the guild is founded, never changed afterwards; death is for good only against monsters
        // Streamer game (chosen at the founding): no NPCs at the start and none arrive on their own; viewers fill the guild up to
        // StreamerMaxPopulation and the Boss invokes NPCs at the summoning circle, up to PlaceLimit of them.
        public bool StreamerMode;
        public double LastNpcArrivalHours; // ElapsedHours of the last NPC that arrived: the next one comes HoursPerSummon later
        public string Name = DefaultGuildName;
        public Crest Crest;         // null until the hall stands: then Crest.FromSeed of it
        public bool HallDoorClosed; // the Boss shut the guild building's entrance
        public readonly BossTutorial Tutorial = new BossTutorial();

        public bool TutorialAllowsArrivals => Tutorial.AllowsArrivals;

        // Starts a new Boss game at the beginning of the advisor tutorial with 0 copper (StartingCopper arrives in step 5).
        public void StartBossTutorial()
        {
            Copper = 0;
            Tutorial.Start();
        }

        public bool AdvanceTutorial(TutorialEvent ev) => Tutorial.Advance(ev, ref Copper);

        public bool SkipTutorial() => Tutorial.Skip(ref Copper);

        public static string NormalizeName(string name)
        {
            string trimmed = name?.Trim() ?? "";
            if (trimmed.Length == 0) return DefaultGuildName;
            return trimmed.Length > MaxGuildNameLength ? trimmed.Substring(0, MaxGuildNameLength) : trimmed;
        }

        public int Copper;
        public int BossCopper; // the Boss's own money, apart from the till
        // What the player pays their own things with: the adventurer's coins or the Boss's purse, never the till.
        public int PlayerCopper
        {
            get => PlayerAdventurer?.Copper ?? BossCopper;
            set
            {
                if (PlayerAdventurer is Adventurer me) me.Copper = value;
                else BossCopper = value;
            }
        }

        public const int StartingBossCopper = 100; // 1 silver, as any newcomer's StarterCopper
        // The Boss's daily salary, paid by the Crown, by guild rank (F..S).
        public static readonly int[] BossSalaryByRank = { 40, 60, 90, 135, 200, 300, 450 };
        public int BossSalary => BossSalaryByRank[(int)Rank];

        // The Boss's own money into the till; there is no way back.
        public bool ContributeToTill(int amount)
        {
            if (AdventurerMode || amount <= 0 || BossCopper < amount) return false;
            BossCopper -= amount;
            Copper += amount;
            return true;
        }

        public int ResourceValue; // loose value of resources from before they had names (older saves); sold with the stock (Guild.Town.cs)
        public int Debt;
        public CharacterLook PlayerLook;
        public readonly BossGear PlayerGear = BossGear.Starter();
        public readonly PlayerStorage PlayerStorage = new PlayerStorage();
        // The Boss's stats like any character's: level 1 with the creation points unspent; how they level up is not decided yet.
        public StatBlock PlayerStats = new StatBlock();
        public int PlayerExperience; // toward the next level; 0 at the top level
        public int DungeonsCompleted; // player-led dungeon outings ending in victory
        public readonly BestiaryBook Bestiary = new BestiaryBook();
        public readonly List<TitleId> UnlockedTitles = new List<TitleId>();
        public TitleId EquippedTitle;
        public ClassPath BossPath;
        public int OverflowPressure;
        public bool OverflowActive;
        public WorldEventKind ActiveWorldEvent;
        public int WorldEventUntilDay;
        public int FeastBuffUntilDay;
        internal readonly int[] playerJobExperience = new int[GatherTuning.JobCount]; // per GatherJob for the Boss (in adventurer mode, PlayerAdventurer holds it); internal: SaveFormat reads and restores it

        public int BossJobExperience(GatherJob job)
        {
            int index = (int)job;
            return index >= 0 && index < playerJobExperience.Length ? playerJobExperience[index] : 0;
        }

        public int ActivePlayerJobExperience(GatherJob job) => PlayerAdventurer?.JobExperience(job) ?? BossJobExperience(job);
        public int PlayerJobLevel(GatherJob job) => GatheringRules.LevelFromExperience(ActivePlayerJobExperience(job));

        // Adds experience and levels the player up (each level gives its points through StatRules.PointsAt).
        // In adventurer mode, progression goes through PlayerAdventurer (capped at MaxLevel(Rank) until ascension) and syncs PlayerStats.
        // Returns the levels gained.
        public int GainPlayerExperience(int amount)
        {
            if (amount <= 0) return 0;
            var me = PlayerAdventurer;
            if (me != null)
            {
                int advBefore = me.Level;
                me.GainExperience(amount);
                PlayerExperience = me.Experience;
                if (me.Level > PlayerStats.Level)
                    PlayerStats.SetLevel(me.Level);
                return me.Level - advBefore;
            }
            int before = PlayerStats.Level;
            PlayerExperience += amount;
            while (PlayerStats.Level < BossXp.MaxLevel && PlayerExperience >= BossXp.ToNextLevel(PlayerStats.Level))
            {
                PlayerExperience -= BossXp.ToNextLevel(PlayerStats.Level);
                PlayerStats.SetLevel(PlayerStats.Level + 1);
            }
            if (PlayerStats.Level >= BossXp.MaxLevel) PlayerExperience = 0;
            return PlayerStats.Level - before;
        }

        // No more levels for now: the top of the rank for the player's adventurer, the top of this version for the Boss.
        public bool PlayerAtTopLevel => PlayerAdventurer is Adventurer me ? me.Level >= Adventurer.MaxLevel(me.Rank) : PlayerStats.Level >= BossXp.MaxLevel;

        // Adds secondary job experience to the active player character (PlayerAdventurer in adventurer mode, otherwise the Boss).
        // Returns job levels gained.
        public int GainPlayerJobExperience(GatherJob job, int amount)
        {
            int index = (int)job;
            if (amount <= 0 || index < 0 || index >= playerJobExperience.Length) return 0;
            var me = PlayerAdventurer;
            if (me != null) return me.GainJobExperience(job, amount);
            int before = GatheringRules.LevelFromExperience(playerJobExperience[index]);
            long next = (long)playerJobExperience[index] + amount;
            int maxXp = GatheringRules.MaxExperience;
            playerJobExperience[index] = next >= maxXp ? maxXp : (int)next;
            return GatheringRules.LevelFromExperience(playerJobExperience[index]) - before;
        }
        public readonly List<Adventurer> Adventurers = new List<Adventurer>();
        public readonly List<Mission> Board = new List<Mission>();
        public readonly List<Mission> Reserved = new List<Mission>(); // papers taken off the board while a party forms; transient (saved back onto Board)
        public readonly List<AwayParty> Away = new List<AwayParty>();
        public ActivityLog Log; // optional activity log; when set, Core rules (such as boss-relation departures) append entries
        internal readonly int[] built = { 0, 0, 0, 0, 0, 1 }; // per Building (every guild starts with 1 permanent ShopCounter); internal: SaveFormat reads and restores it

        public const int ShopCounterCost = 1500; // shortcut: placeholder price
        public const int RemoveRefundDivisor = 2;

        public static int Cost(Building b) => b switch
        {
            Building.Table => 50,
            Building.MissionBoard => 150,
            Building.AppraisalCrystal => 300,
            Building.DisplayCase => 200, // shortcut: placeholder price
            Building.ShopCounter => ShopCounterCost,
            _ => 400, // Tavern
        };

        // The first mission board is free: a new guild has no money and earns none without it. Taken down, it refunds nothing.
        public int CostOf(Building b) => b == Building.MissionBoard && built[(int)b] == 0 ? 0 : Kingdoms.ApplyBuildingCost(Kingdom, Cost(b));
        public int DecorationCost(int baseCost) => Kingdoms.ApplyBuildingCost(Kingdom, baseCost);

        public int BuiltCount(Building b) => built[(int)b];

        public bool Build(Building b)
        {
            if (b == Building.DisplayCase || (b == Building.ShopCounter && built[(int)b] > 0)) return false;
            int cost = CostOf(b);
            if (Copper < cost) return false;
            Copper -= cost;
            built[(int)b]++;
            return true;
        }

        // Refunds a building that no longer fits and removes its rule effect.
        public bool Refund(Building b)
        {
            if (b == Building.ShopCounter || b == Building.DisplayCase) return false;
            if (built[(int)b] <= 0) return false;
            built[(int)b]--;
            Copper += CostOf(b);
            return true;
        }

        // Demolishes a placed building, removes its rule effect and refunds half its current cost (rounded down).
        public int Demolish(Building b)
        {
            if (b == Building.ShopCounter || b == Building.DisplayCase) return -1;
            if (built[(int)b] <= 0) return -1;
            built[(int)b]--;
            int refund = CostOf(b) / RemoveRefundDivisor;
            Copper += refund;
            return refund;
        }

        // Purchases with no rule effect (decoration): paid from the till, never into the red.
        public bool Spend(int copper)
        {
            if (copper < 0 || Copper < copper) return false;
            Copper -= copper;
            return true;
        }

        // Author, 2026-12-03: one arrival every 5 minutes (5 game hours of the 24-minute day; it was 3, with no cap but 100) up to
        // the places the tables and the guild's rank give; a streamer game holds up to 50, viewers first.
        public const int StartPopulation = 10, MaxPopulation = 100, HoursPerSummon = 5, PlacesPerTable = 2, PlacesPerGuildRank = 5, StreamerMaxPopulation = 50;

        // What each building contributes and how population grows over game hours.
        public double ElapsedHours => Day <= 0 ? 0 : (Day - 1) * 24 + DayTime / HourSeconds;
        public int PlaceLimit => Math.Min(MaxPopulation, StartPopulation + PlacesPerTable * BuiltCount(Building.Table) + PlacesPerGuildRank * (int)Rank);
        public int Capacity => StreamerMode ? StreamerMaxPopulation : PlaceLimit;

        public int NpcCount
        {
            get
            {
                int n = 0;
                foreach (var a in Adventurers)
                    if (a != null && a.ViewerId == null && a != PlayerAdventurer) n++;
                return n;
            }
        }

        // A normal game: the first StartPopulation at once, then one every HoursPerSummon while there is room.
        public bool NpcArrivalDue => !StreamerMode && Adventurers.Count < Capacity
            && (Adventurers.Count < StartPopulation || ElapsedHours - LastNpcArrivalHours >= HoursPerSummon);

        // A streamer game: how many NPCs the Boss can still invoke at the circle (free for now).
        public int NpcPlacesLeft => StreamerMode ? Math.Max(0, Math.Min(PlaceLimit - NpcCount, Capacity - Adventurers.Count)) : 0;
        public double RewardMultiplier => 1 + 0.2 * BuiltCount(Building.MissionBoard);
        public double Precision => Math.Min(1, 0.5 + 0.15 * BuiltCount(Building.AppraisalCrystal));
        public double Commission => Math.Min(0.4, 0.2 + 0.05 * BuiltCount(Building.Tavern));

        // One more of this building would be paid for and add nothing to its rule.
        public bool AtFullEffect(Building b) => b == Building.AppraisalCrystal ? Precision >= 1 : b == Building.Tavern && Commission >= 0.4;

        // Any mission accepts its own rank, one below and one above. An ascension, only those ready to ascend from its rank.
        public bool IsInjured(Adventurer a) => a != null && Day < a.InjuredUntilDay;

        public bool CanAccept(Adventurer a, Mission m) => !a.ClassPending && // no class, no contract of any kind
            (m.Personal || !IsInjured(a)) && // badly hurt: only personal trips until they heal
            (m.IsAscension ? a.CanAscend && a.Rank == m.Rank : m.Personal || m.Gathers != null || Math.Abs((int)a.Rank - (int)m.Rank) <= 1); // anyone may gather wood or stone or go on a personal trip

        public const double ForestTripMinHours = 2, ForestTripMaxHours = 4;
        public const double GatherMinHours = 3, GatherMaxHours = 5;
        public const double LowJobMinHours = 3, LowJobMaxHours = 6;     // F, E
        public const double MidJobMinHours = 24, MidJobMaxHours = 48;   // D, C
        public const double HighJobMinHours = 48, HighJobMaxHours = 72; // B, A, S
        public const double DungeonMinHours = 4, DungeonMaxHours = 8;
        public const double AscensionMinHours = 8, AscensionMaxHours = 12;

        // Uniform mission duration in game hours (covers the trip there and back).
        public static double MissionHours(Mission m, Random rng)
        {
            if (m == null) throw new ArgumentNullException(nameof(m));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var (min, max) = m.IsAscension ? (AscensionMinHours, AscensionMaxHours)
                : m.IsDungeon ? (DungeonMinHours, DungeonMaxHours)
                : m.Personal ? (ForestTripMinHours, ForestTripMaxHours)
                : m.Gathers != null ? (GatherMinHours, GatherMaxHours)
                : m.Rank <= Rank.E ? (LowJobMinHours, LowJobMaxHours)
                : m.Rank <= Rank.C ? (MidJobMinHours, MidJobMaxHours)
                : (HighJobMinHours, HighJobMaxHours);
            return min + rng.NextDouble() * (max - min);
        }

        // What the receptionist says about the difficulty within the tier: 0 low, 1 average, 2 high.
        // precision 0..1: chance of being right; if wrong, says one of the other two.
        public int EstimateDifficulty(Mission m, double precision, Random rng)
        {
            int actual = Math.Clamp((int)((m.Difficulty - Mission.MinDifficulty) / (Mission.MaxDifficulty - Mission.MinDifficulty) * 3), 0, 2);
            return rng.NextDouble() < precision ? actual : (actual + 1 + rng.Next(2)) % 3;
        }

        public const double ForestEncounterChance = 0.05;

        public static double SuccessChance(Adventurer a, Mission m) => SuccessChance(new[] { a }, m);

        // Calibration (rank F, difficulty 1, fresh members with a common weapon): a dungeon alone ≈ 15 %, four ≈ 75 %;
        // a job alone ≈ 70 %. See MissionPower and PowerTuning.
        public const double RankScale = 5;        // each rank is worth five of the previous one in odds: two ranks up is nearly impossible
        public const double DefeatPerRank = 0.5;  // on failure, chance of being defeated per rank the mission is above them
        public const double DefeatFloor = 0.25;   // minimum defeat weight in Risk so same-rank dungeons show some fall risk
        public const double DeathChance = 0.15;   // chance each defeated member dies in a dungeon
        public const double AppraisalSpread = 0.5; // max error at precision 0 when appraising party risk
        public const double DeathDangerStep = 0.15; // difficulty multiplier added to that dungeon tier per death
        public const double MaxDungeonDanger = 2.0;
        public const int InjuryDays = 2;             // normal mode: days without missions after what would have been a death
        public const double DownedBonusShare = 0.5;  // share of the contract experience for whoever ends an outing unconscious
        public const double TheftShare = 0.1;        // share (rounded up) of one stack, or of the coins, taken from the unconscious
        public const string BreadItem = "bread", WaterItem = "water"; // Theft ids of the food pack

        public readonly Dictionary<Rank, double> DungeonDanger = new Dictionary<Rank, double>();
        public double DangerOf(Rank tier) => DungeonDanger.TryGetValue(tier, out double danger) ? danger : 1.0;
        public static int ReferenceLevelInTier(Rank rank) => (Adventurer.TierSize(rank) + 1) / 2; // the middle level of the tier

        // One adventurer's power: their class's stats at their level, what they wield and their rank (MissionPower.Member).
        public static double Power(Adventurer a) => MissionPower.Member(a);

        // shortcut: a second weapon (or a shield, or a focus) helps but is not a second main hand.
        public const double OffHandShare = 0.5;
        internal static double WieldedDamage(Weapon main, Weapon off) => HitsFor(main) + OffHandShare * HitsFor(off);
        static double HitsFor(Weapon w) => w == null ? 0 : w.Damage * WeaponHistoryRules.DamageFactor(w); // its temper and its kills, as on the card
        public static double WieldedDamage(Adventurer a) => WieldedDamage(a.MainHand, a.OffHand);

        // Ascension: difficulty for a full party, above any normal dungeon of the tier (0.8-1.3), and scaled to the members who go
        // (they are all at the same rank and top level), so the odds are the same for any party size.
        public const double AscensionDifficulty = 1.7;
        public const int AscensionCooldownMissions = 3; // after failing, missions each member must finish before retrying

        // The party's power against the mission's threat, for any party size and any kind of mission.
        public static double SuccessChance(IReadOnlyList<Adventurer> party, Mission m) =>
            m.Personal ? 1 - ForestEncounterChance
            : MissionPower.Chance(MissionPower.Party(party, m), MissionPower.Threat(m, party.Count));

        // The chance the roll will use (Run): SuccessChance plus what this party's traits and friendships add.
        public double RealChance(IReadOnlyList<Adventurer> party, Mission m) =>
            m.Personal ? SuccessChance(party, m)
            : Math.Clamp(SuccessChance(party, m) + SuccessModifier(party, m), PowerTuning.MinChance, PowerTuning.MaxChance);

        // The same odds as Risk, on the real chance: what a perfect appraisal shows.
        public (double success, double fall, double death) RealRisk(IReadOnlyList<Adventurer> party, Mission m) =>
            party == null || party.Count == 0 || m == null ? (0, 0, 0) : Risk(party, m, RealChance(party, m));

        // Unappraised party odds before traits: success, falling (defeated and robbed) and the grave outcome.
        public static (double success, double fall, double death) Risk(IReadOnlyList<Adventurer> party, Mission m) =>
            party == null || party.Count == 0 || m == null ? (0, 0, 0) : Risk(party, m, SuccessChance(party, m));

        static (double success, double fall, double death) Risk(IReadOnlyList<Adventurer> party, Mission m, double success)
        {
            if (m.Personal) return (success, 0, 0);
            double defeatSum = 0;
            foreach (var a in party)
                defeatSum += Math.Clamp(DefeatPerRank * ((int)m.Rank - (int)a.Rank), DefeatFloor, 1);
            double fall = (1 - success) * (defeatSum / party.Count);
            double death = m.IsDungeon ? fall * DeathChance : 0;
            return (success, fall, death);
        }

        public static double Appraise(double value, double precision, Random rng)
        {
            double spread = (1 - Math.Clamp(precision, 0, 1)) * AppraisalSpread;
            double error = spread > 0 ? (rng.NextDouble() * 2 - 1) * spread : 0;
            return Math.Clamp(value + error, 0, 1);
        }

        public int GuildShare(Mission m) => m == null || m.Personal ? 0 : (int)Math.Round(m.Reward * (1 + Commission), MidpointRounding.AwayFromZero) - m.Reward;

        // Share of a dungeon's simulated experience awarded by non-dungeon missions (RPG quest/gather pacing).
        public const double JobShare = 0.45;
        public const double GatherTripShare = 0.20;

        // Per member, not split: full for a mission of their rank, half one below, one and a half one above.
        static readonly double[] ExperienceByRelativeTier = { 0.5, 1, 1.5 };

        public static int ExperienceFor(Adventurer a, Mission m, KingdomId kingdom = KingdomId.None)
        {
            if (m.Personal) return 0;
            double share = m.IsDungeon ? 1.0 : m.Gathers != null ? GatherTripShare : JobShare;
            double relative = ExperienceByRelativeTier[Math.Clamp((int)m.Rank - (int)a.Rank + 1, 0, 2)];
            int baseXp = (int)(BossXp.MissionExperience(m.Rank) * share * relative);
            // Gathering trips are not combat; jobs and dungeons are combat missions.
            return m.Gathers != null ? baseXp : Kingdoms.ApplyCombatXp(kingdom, baseXp);
        }

        public int OutingContractBonus(Rank rank) => Kingdoms.ApplyCombatXp(Kingdom, BossXp.ContractBonus(rank));

        // Takes a mission off the board while a party forms for it.
        public bool Reserve(Mission m)
        {
            if (m == null || !Board.Remove(m)) return false;
            if (!Reserved.Contains(m)) Reserved.Add(m);
            return true;
        }

        // Puts a reserved mission back on the board with its PostedDay unchanged. Does nothing if already on the board.
        public bool ReturnToBoard(Mission m)
        {
            if (m == null || Board.Contains(m) || !Reserved.Remove(m)) return false;
            Board.Add(m);
            return true;
        }

        // Drops a reserved mission without returning it to the board (the outing started).
        public bool ReleaseReserved(Mission m) => m != null && Reserved.Remove(m);

        // Authorizing is free: it only validates the rank and takes the mission off the board (and out of Reserved).
        public bool Authorize(Adventurer a, Mission m)
        {
            if (!CanAccept(a, m)) return false;
            Board.Remove(m);
            Reserved.Remove(m);
            return true;
        }

        // Only for missions already authorized with Authorize. A dungeon is resolved as a party of one.
        public MissionResult Resolve(Adventurer a, Mission m, Random rng) => ResolveAlone(a, m, rng).Result;

        // The same, with everything the mission report needs (see Outcome).
        public Outcome ResolveAlone(Adventurer a, Mission m, Random rng)
        {
            if (m.MinParty > 1) throw new InvalidOperationException("This mission requires a party");
            if (m.IsDungeon) return Resolve(new[] { a }, m, rng);
            if (!CanAccept(a, m)) throw new InvalidOperationException("Rank not allowed for this mission");
            return Run(new[] { a }, m, SuccessChance(a, m), rng);
        }

        // Party mission (dungeon, ascension, job, gathering or personal trip). On failure, each member rolls their defeat separately
        // (and whoever is defeated is robbed);
        // Defeat if any of them suffered it. An ascension raises every member one rank on success; on failure nobody ascends and each waits the cooldown.
        public Outcome Resolve(IReadOnlyList<Adventurer> party, Mission m, Random rng)
        {
            if (party == null || m == null || party.Count < m.MinParty || party.Count > Mission.MaxParty)
                throw new InvalidOperationException("Invalid party for this mission");
            foreach (var a in party)
                if (a == null || !CanAccept(a, m)) throw new InvalidOperationException("Rank not allowed for this mission");
            return Run(party, m, SuccessChance(party, m), rng);
        }

        public static double DefeatDeathChance(bool usedAntidote, bool blessed)
        {
            double chance = DeathChance;
            if (usedAntidote) chance *= AntidoteDeathFactor;
            if (blessed) chance *= TempleBlessDeathFactor;
            return chance;
        }

        // Traits and relationships nudge the chance by at most TraitSuccessCap; the random draws are the same as without them.
        Outcome Run(IReadOnlyList<Adventurer> party, Mission m, double baseChance, Random rng)
        {
            var o = new Outcome();
            if (m.Personal)
            {
                // Personal forest trips have a fixed encounter chance and never pay, award reputation/deeds, or injure/kill.
                o.Chance = baseChance;
                o.Result = rng.NextDouble() < o.Chance ? MissionResult.Success : MissionResult.Failure;
                foreach (var a in party) if (a != null) a.Blessed = false;
                return o;
            }
            if (m.IsDungeon)
                foreach (var a in party)
                    if (a.Potions > 0) { a.Potions--; o.PotionsUsed++; }
            o.Modifier = SuccessModifier(party, m, o.Moments);
            // A carried potion already counts in the party's power (MissionPower.Member).
            o.Chance = Math.Clamp(baseChance + o.Modifier, PowerTuning.MinChance, PowerTuning.MaxChance);
            double roll = rng.NextDouble();
            bool success = roll < o.Chance;
            o.Decisive = success != roll < baseChance;
            foreach (var a in party) Finished(a);
            if (success)
            {
                Pay(party, m, o);
                if (m.IsAscension) foreach (var a in party) { a.Ascend(); AddHappiness(a, RankUpHappiness); Feel(a, MoodCause.Ascended); MetGoal(a, GoalKind.Ascend); }
                o.Result = MissionResult.Success;
                if (m.Custom && m.DeliverToGuild)
                    DeliverCustomBringToStock(m, ErrandResult.Completed, ErrandBoardTuning.FullProgress, null);
            }
            else if (m.Errand != null && roll - o.Chance < ErrandBoardTuning.NpcPartialMargin)
            {
                double progress = ErrandBoardTuning.NpcPartialMin
                    + rng.NextDouble() * (ErrandBoardTuning.NpcPartialMax - ErrandBoardTuning.NpcPartialMin);
                int paid = (int)Math.Round(m.Reward * progress, MidpointRounding.AwayFromZero);
                PayAmount(party, m, o, paid, progress);
                o.Result = MissionResult.Partial;
                if (m.Custom && m.DeliverToGuild)
                    DeliverCustomBringToStock(m, ErrandResult.Partial, progress, null);
            }
            else
            {
                FailCustomErrand(m);
                foreach (var a in party)
                {
                    if (m.IsAscension) { a.AscensionCooldown = AscensionCooldownMissions; FailedAscension(a); }
                    if (Defeat(a, party, m, rng, o)) o.Defeated.Add(a);
                }
                o.Result = o.Defeated.Count > 0 ? MissionResult.Defeat : MissionResult.Failure;
            }
            RecordOutcome(party, m, o);
            if (m.IsDungeon && o.Defeated.Count > 0)
                foreach (var a in o.Defeated)
                {
                    bool usedAntidote = a.Antidotes > 0;
                    if (usedAntidote)
                    {
                        a.Antidotes--;
                        o.AntidotesUsed++;
                    }
                    double deathChance = DefeatDeathChance(usedAntidote, a.Blessed);
                    bool grave = rng.NextDouble() < deathChance;
                    if (grave && Hardcore)
                    {
                        o.Dead.Add(a);
                        RaiseDanger(m.Rank);
                        continue;
                    }
                    if (grave)
                    {
                        Injure(a);
                        o.Injured.Add(a);
                    }
                    a.Memories.Add(MemoryKind.NearDeath, CompanionName(a, party), MemoryPlaceOf(m), Day, Feeling.Fear, MemoryWeights.NearDeath);
                    AddHappiness(a, NearDeathHappiness);
                    Feel(a, MoodCause.NearDeath, MemoryPlaceOf(m));
                }
            foreach (var a in o.Defeated) // after the death rolls, so an antidote is used before it can be stolen
                if (!o.Dead.Contains(a)) Rob(a, rng, o);
            foreach (var a in party) if (a != null) a.Blessed = false;
            return o;
        }

        static int Share(int amount) => (int)Math.Ceiling(amount * TheftShare - 1e-9);

        // Whoever is left unconscious is robbed before somebody brings them back: part of one random stack they carry, or part of
        // their coins (even odds when they have both). What they wear and wield is never touched.
        void Rob(Adventurer a, Random rng, Outcome o)
        {
            var stacks = new List<(string id, int units, Action<int> take)>();
            var ids = new List<string>(a.Pack.Keys);
            ids.Sort(StringComparer.Ordinal);
            foreach (var id in ids) stacks.Add((id, a.Pack[id], n => Take(a.Pack, id, n)));
            stacks.Add((PotionId, a.Potions, n => a.Potions -= n));
            stacks.Add((AntidoteId, a.Antidotes, n => a.Antidotes -= n));
            stacks.Add((BreadItem, a.Bread, n => a.Bread -= n));
            stacks.Add((WaterItem, a.Water, n => a.Water -= n));
            stacks.RemoveAll(s => s.units <= 0);
            if (a.Copper > 0 && (stacks.Count == 0 || rng.Next(2) == 0))
            {
                int coins = Share(a.Copper);
                a.Copper -= coins;
                o.Stolen.Add(new Theft(a, null, 0, coins));
                return;
            }
            if (stacks.Count == 0) return;
            var stack = stacks[rng.Next(stacks.Count)];
            int taken = Share(stack.units);
            stack.take(taken);
            o.Stolen.Add(new Theft(a, stack.id, taken, 0));
        }

        // The same for the player's character: a resource stack of the backpack, or coins from their own purse (never the till).
        void RobPlayer(Random rng, Outcome o)
        {
            var me = PlayerAdventurer;
            var cells = new List<int>();
            for (int i = 0; i < PlayerGear.Backpack.Length; i++)
                if (PlayerGear.Backpack[i]?.Kind == GearKind.Resource) cells.Add(i);
            if (PlayerCopper > 0 && (cells.Count == 0 || rng.Next(2) == 0))
            {
                int coins = Share(PlayerCopper);
                PlayerCopper -= coins;
                o.Stolen.Add(new Theft(me, null, 0, coins));
                return;
            }
            if (cells.Count == 0) return;
            int cell = cells[rng.Next(cells.Count)];
            var item = PlayerGear.Backpack[cell];
            int taken = Share(item.Count);
            PlayerGear.RemoveResource(cell, taken);
            o.Stolen.Add(new Theft(me, item.ResourceId, taken, 0));
        }

        void RaiseDanger(Rank tier) => DungeonDanger[tier] = Math.Min(MaxDungeonDanger, DangerOf(tier) + DeathDangerStep);

        internal void Injure(Adventurer a) => a.InjuredUntilDay = Day + InjuryDays;

        public int OutingBonus(Rank rank, bool down) =>
            down ? (int)(OutingContractBonus(rank) * DownedBonusShare) : OutingContractBonus(rank);

        // Hardcore only: whoever is still unconscious when the outing ends dies; the player's own character never does.
        // Call once per outing (SettleOuting does; an abandoned outing calls it itself). The caller buries them.
        public List<Adventurer> ClaimOutingDead(Mission m, IReadOnlyList<Adventurer> fallen)
        {
            var dead = new List<Adventurer>();
            if (!Hardcore || m == null || fallen == null) return dead;
            foreach (var a in fallen)
            {
                if (a == null || a == PlayerAdventurer || dead.Contains(a)) continue;
                dead.Add(a);
                if (m.IsDungeon) RaiseDanger(m.Rank);
            }
            return dead;
        }

        void CameBackWithTheBoss(Adventurer a, Mission m)
        {
            AddBossRelation(a, OutingRelationGain);
            a.Memories.Add(MemoryKind.OutingWithBoss, Memory.BossId, MemoryPlaceOf(m), Day, Feeling.Pride, MemoryWeights.OutingWithBoss);
        }

        // Settles a Boss-led or adventurer-led outing: reuses Pay (money only), DistributeLoot, relationship, preference and reputation rules.
        // In adventurer mode, PlayerAdventurer is included as a real party member (index 0) for contract split, relations, memories and ascension.
        // Each companion keeps their kill experience (companionExperience, aligned with outing.Party; null = zeros). fallen holds
        // those still unconscious at the end: on victory they get their reward share, DownedBonusShare of the contract experience
        // and no loot roll. In hardcore they die instead (Outcome.Dead) and the pay is split among the living. Loss loses no gear;
        // if it left everyone unconscious, each is robbed of a little (Outcome.Stolen).
        public Outcome SettleOuting(Outing outing, bool won, IReadOnlyList<Adventurer> fallen, Random rng, int[] companionExperience = null, bool bossInPerson = false)
        {
            if (outing == null) throw new ArgumentNullException(nameof(outing));
            if (outing.Mission == null || outing.Party == null || outing.Party.Length > OutingTuning.PartySize
                || (!bossInPerson && PlayerAdventurer == null && outing.Party.Length == 0))
                throw new InvalidOperationException("Invalid outing");
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            var companions = outing.Party;
            var me = PlayerAdventurer;
            Adventurer[] settlementParty;
            if (me != null && Array.IndexOf(companions, me) < 0)
            {
                settlementParty = new Adventurer[companions.Length + 1];
                settlementParty[0] = me;
                Array.Copy(companions, 0, settlementParty, 1, companions.Length);
            }
            else
            {
                settlementParty = companions;
            }

            var m = outing.Mission;
            var o = new Outcome();
            o.Dead.AddRange(ClaimOutingDead(m, fallen));
            if (o.Dead.Count > 0) settlementParty = Array.FindAll(settlementParty, a => !o.Dead.Contains(a));
            foreach (var a in settlementParty)
            {
                if (a == null) continue;
                Finished(a);
                a.Blessed = false;
            }

            bool IsFallen(Adventurer a)
            {
                if (fallen == null) return false;
                for (int i = 0; i < fallen.Count; i++)
                    if (ReferenceEquals(fallen[i], a)) return true;
                return false;
            }

            if (won)
            {
                o.Result = MissionResult.Success;
                PayAmount(settlementParty, m, o, m.Reward, ErrandBoardTuning.FullProgress, _ => false, bossInParty: bossInPerson && me == null);
                if (m.IsAscension)
                {
                    foreach (var a in settlementParty)
                        if (a != null) { a.Ascend(); AddHappiness(a, RankUpHappiness); Feel(a, MoodCause.Ascended); MetGoal(a, GoalKind.Ascend); }
                    if (me != null)
                    {
                        PlayerStats.SetLevel(me.Level);
                        PlayerExperience = me.Experience;
                    }
                }
                foreach (var a in companions)
                {
                    if (a == null || a == me || IsFallen(a)) continue;
                    var weapon = DistributeLoot(a, m, rng, o);
                    if (weapon != null) o.Found[a] = weapon;
                }
                foreach (var a in companions) // after every weapon roll, which keeps its draws
                {
                    if (a == null || a == me || IsFallen(a)) continue;
                    var piece = DistributeArmour(a, m, rng);
                    if (piece != null) o.FoundArmour[a] = piece;
                }
            }
            else
            {
                o.Result = MissionResult.Failure;
                FailCustomErrand(m); // a personal errand of another biome played as a plain outing: its escrow comes back
                if (m.IsAscension)
                    foreach (var a in settlementParty)
                        if (a != null) { a.AscensionCooldown = AscensionCooldownMissions; FailedAscension(a); }
            }

            for (int i = 0; i < companions.Length; i++)
            {
                var a = companions[i];
                if (a == null || a == me || o.Dead.Contains(a)) continue;
                int killXp = companionExperience != null && i < companionExperience.Length ? Math.Max(0, companionExperience[i]) : 0;
                int gained = killXp + (won ? OutingBonus(m.Rank, IsFallen(a)) : 0);
                if (gained > 0) a.GainExperience(gained);
            }

            // Nobody left standing to bring them back (the player fell too): whoever lies there is robbed.
            if (!won && Array.TrueForAll(companions, a => a == me || IsFallen(a)))
            {
                foreach (var a in companions)
                    if (a != null && a != me && !o.Dead.Contains(a)) Rob(a, rng, o);
                RobPlayer(rng, o);
            }

            RecordOutcome(settlementParty, m, o);
            foreach (var a in companions)
            {
                if (a == null || a == me || o.Dead.Contains(a)) continue;
                if (me == null) CameBackWithTheBoss(a, m);
                if (IsFallen(a))
                {
                    a.Memories.Add(MemoryKind.NearDeath, CompanionName(a, settlementParty) ?? Memory.BossId, MemoryPlaceOf(m), Day, Feeling.Fear, MemoryWeights.NearDeath);
                    AddHappiness(a, NearDeathHappiness);
                    Feel(a, MoodCause.NearDeath, MemoryPlaceOf(m));
                }
            }
            return o;
        }

        // Applies the haul brought back from a won outing.
        // Coins are split equally between the player and the companions.
        // Boss mode: resources to guild Stock, weapons to guild Storage.
        // Adventurer mode: weapons and resources go to PlayerGear backpack, overflow to PlayerStorage.
        // Both: armour that did not fit the pack goes to the guild's armour store.
        // A lost or abandoned outing applies nothing.
        public OutingHaulDistribution ApplyOutingHaul(OutingHaul haul, bool won, IReadOnlyList<Adventurer> companions = null)
        {
            if (!won || haul == null) return new OutingHaulDistribution();
            foreach (var piece in haul.Armour)
                if (piece != null) ArmourStorage.Add(piece);
            if (AdventurerMode)
                return OutingRules.DistributeAdventurerHaul(haul, PlayerAdventurer, companions, PlayerGear, PlayerStorage, Story);
            var shared = OutingRules.ShareHaulCopper(haul, companions);
            BossCopper += shared.PlayerCopper;
            foreach (var pair in haul.Resources)
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    Add(Stock, pair.Key, pair.Value);
            foreach (var w in haul.Weapons)
                if (w != null) Storage.Add(w);
            return shared;
        }

        // Something paid from the till that goes straight into the player's pack (a seal, a dish): returns the units that fitted.
        // With no room, or without the money, nothing is charged and nothing is made.
        public int PayIntoPack(int price, string id, int units = 1)
        {
            int made = Math.Min(units, PlayerGear.RoomFor(id));
            if (made <= 0 || price < 0 || Copper < price) return 0;
            Copper -= price;
            return PlayerGear.AddResource(id, made, Story?.FindResource(id)?.Rarity ?? Rarity.Common);
        }

        // Something made in the hall: into the player's pack while it fits, the rest to the guild's stock, over its capacity if need be
        // (an adventurer's, to his own storage, as in CarryHome).
        public void PackOrStock(string id, int units)
        {
            if (string.IsNullOrEmpty(id) || units <= 0) return;
            int packed = PlayerGear.AddResource(id, units, Story?.FindResource(id)?.Rarity ?? Rarity.Common);
            if (packed >= units) return;
            if (AdventurerMode) PlayerStorage.AddResource(id, units - packed);
            else Add(Stock, id, units - packed);
        }

        // What the player carried back himself (an errand's surplus): into his own pack while it fits, the rest to the guild's
        // Stock (Boss) or his PlayerStorage (adventurer mode). The ids are story resources (ErrandBoardTuning.ResourceIdFor).
        public OutingHaulDistribution CarryHome(IReadOnlyDictionary<string, int> resources)
        {
            var result = new OutingHaulDistribution();
            if (resources == null) return result;
            foreach (var pair in resources)
            {
                if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
                int toBag = PlayerGear.AddResource(pair.Key, pair.Value, Story?.FindResource(pair.Key)?.Rarity ?? Rarity.Common);
                int rest = pair.Value - toBag;
                if (toBag > 0) Add(result.ResourcesToBackpack, pair.Key, toBag);
                if (rest <= 0) continue;
                if (AdventurerMode) PlayerStorage.AddResource(pair.Key, rest);
                else Add(Stock, pair.Key, rest);
                Add(result.ResourcesToStorage, pair.Key, rest);
            }
            return result;
        }

        public const double CoreRewardShare = 0.5; // the Crown pays this share of the mission's wages for a delivered core

        public static int CorePayment(Mission m) => (int)(m.Reward * CoreRewardShare);

        // The Crown's own payment for the dungeon core brought back from a won outing: to the till in Boss mode, or to PlayerAdventurer in adventurer mode.
        public int PayForCore(OutingHaul haul, Mission m, bool won)
        {
            if (!won || haul == null || !haul.HasCore || m == null) return 0;
            int paid = CorePayment(m);
            var me = PlayerAdventurer;
            if (me != null) me.Copper += paid;
            else Copper += paid;
            return paid;
        }

        void RecordOutcome(IReadOnlyList<Adventurer> party, Mission m, Outcome o)
        {
            NotePreferences(party, m, o);
            Relate(party, m, o);
            o.Reputation = ReputationFor(m, o.Result);
            Earn(o.Reputation);
            if (o.Result == MissionResult.Success) DungeonOverflowRules.DungeonCleared(this, m);
            SettleRivalStake(m, o.Result);
            foreach (var a in party)
            {
                if (a == null) continue;
                string other = CompanionName(a, party);
                if (o.Result == MissionResult.Success)
                {
                    int weight = m.Rank > a.Rank ? MemoryWeights.MissionWonAboveRank : MemoryWeights.MissionWon;
                    a.Memories.Add(MemoryKind.MissionWon, other, MemoryPlaceOf(m), Day, Feeling.Pride, weight);
                    AddHappiness(a, m.Rank > a.Rank ? SuccessAboveRankHappiness : SuccessHappiness);
                    Feel(a, m.Rank > a.Rank ? MoodCause.WonAboveRank : MoodCause.Won, MemoryPlaceOf(m));
                    SettleRevenge(a, m, true);
                }
                else if (o.Result == MissionResult.Failure || o.Result == MissionResult.Defeat)
                {
                    a.Memories.Add(MemoryKind.MissionLost, other, MemoryPlaceOf(m), Day, Feeling.Shame, MemoryWeights.MissionLost);
                    AddHappiness(a, FailureHappiness);
                    Feel(a, MoodCause.Failed, MemoryPlaceOf(m));
                    SettleRevenge(a, m, false);
                }
            }
        }

        string CompanionName(Adventurer a, IReadOnlyList<Adventurer> party)
        {
            if (party == null || party.Count <= 1) return null;
            Adventurer best = null;
            int bestAff = int.MinValue;
            for (int i = 0; i < party.Count; i++)
            {
                var other = party[i];
                if (other == null || other == a) continue;
                int aff = Affinity(a, other);
                if (best == null || aff > bestAff)
                {
                    best = other;
                    bestAff = aff;
                }
            }
            return best?.Name;
        }

        static void Finished(Adventurer a) { if (a.AscensionCooldown > 0) a.AscensionCooldown--; }

        // Of a contract's experience, what whoever ends an outing unconscious gets.
        public static int DownedShare(int experience) => (int)(experience * DownedBonusShare);

        // The Crown pays the contract (reward + Commission); the reward is split evenly and the guild keeps the rest.
        void Pay(IReadOnlyList<Adventurer> party, Mission m, Outcome o, Func<Adventurer, bool> getsExperience = null) =>
            PayAmount(party, m, o, m.Reward, ErrandBoardTuning.FullProgress, getsExperience);

        // bossInParty: the Boss went in person in Boss mode and takes one share like any member (decision 2026-12-07).
        void PayAmount(IReadOnlyList<Adventurer> party, Mission m, Outcome o, int paid, double xpScale, Func<Adventurer, bool> getsExperience = null, bool bossInParty = false,
            IReadOnlyList<Adventurer> down = null)
        {
            int heads = party.Count + (bossInParty ? 1 : 0);
            int wages = heads > 0 ? paid : 0; // nobody left alive to pay: the guild keeps it all
            if (m.Custom)
            {
                int escrow = Math.Max(0, m.Escrow);
                int fromEscrow = Math.Min(escrow, wages);
                int extra = wages - fromEscrow;
                int refund = escrow - fromEscrow;
                Copper += refund - extra;
                m.Escrow = 0;
                o.Profit = -wages;
            }
            else
            {
                int contract = (int)Math.Round(paid * (1 + Commission), MidpointRounding.AwayFromZero);
                // The debt withholding is at most half the guild's share: adventurers are paid in full and the till does not go down.
                int collected = CollectFromCrown(contract, (contract - paid) / 2);
                Copper -= wages;
                o.Profit = collected - wages;
            }
            var shares = OutingRules.SplitCopper(paid, heads);
            if (bossInParty)
            {
                o.BossPay = shares[party.Count];
                BossCopper += o.BossPay;
            }
            for (int i = 0; i < party.Count; i++)
            {
                int share = shares[i];
                party[i].Copper += share;
                if (getsExperience == null || getsExperience(party[i]))
                {
                    int xp = xpScale >= ErrandBoardTuning.FullProgress
                        ? ExperienceFor(party[i], m, Kingdom)
                        : (int)Math.Round(ExperienceFor(party[i], m, Kingdom) * xpScale);
                    party[i].GainExperience(down != null && IsInList(party[i], down) ? DownedShare(xp) : xp);
                }
                SpendAtTavern(party[i], share, o);
            }
        }

        internal void RefundCustomEscrow(Mission m)
        {
            if (m == null || !m.Custom || m.Escrow <= 0) return;
            Copper += m.Escrow;
            m.Escrow = 0;
        }

        // A personal errand that failed or lost its whole party: the escrow comes back and its letter can be posted again
        // (author, 2026-12-08).
        internal void FailCustomErrand(Mission m)
        {
            if (m == null || !m.Custom) return;
            RefundCustomEscrow(m);
            ReopenLetter(m);
        }

        // Its errand is over: the letter is delivered from the storeroom if what came is enough, and can be posted again if not.
        void ReopenLetter(Mission m)
        {
            var letter = FindLetter(m.LetterId);
            if (letter == null || letter.State != LetterState.Posted || letter.MissionLink != m.MissionId) return;
            letter.State = LetterState.Accepted;
            letter.MissionLink = 0;
        }

        // Only a mission above their rank can leave them beaten on the floor (and robbed, see Rob), and more so the higher it is.
        // Traits and a friend in the party scale that chance; when the scaling is what spared them, the outcome says who did it.
        bool Defeat(Adventurer a, IReadOnlyList<Adventurer> party, Mission m, Random rng, Outcome o)
        {
            double chance = DefeatPerRank * ((int)m.Rank - (int)a.Rank);
            double roll = rng.NextDouble();
            var (factor, saver) = DefeatFactor(a, party);
            if (roll >= chance * factor)
            {
                if (roll < chance && saver != null) { saver.Decisive = true; o.Moments.Add(saver); }
                return false;
            }
            return true;
        }

        public const int AppraisalCost = 25;
        public const double AppraisalShare = 0.08, ScarcityBonus = 0.5;
        public const double CrownAppraisedShare = 0.40, CrownUnappraisedShare = 0.15;
        public const double JobLootChance = 0.25, DungeonLootChance = 0.5;
        public const int DefaultWeaponBuyShare = 25, MinWeaponBuyShare = 10, MaxWeaponBuyShare = 60, WeaponBuyShareStep = 5;
        public const Rarity DefaultWeaponBuyMinRarity = Rarity.Uncommon;
        public bool BossAtShop; // set each frame by Game; not saved
        public bool GuildShopOpen => BossAtShop || ReceptionistHired;
        public const int HomeSpareWeapons = 2, ShopDepositWeapons = 6;
        public const int WeaponAskMin = 10, WeaponAskSpread = 20;
        public const double MerchantWeaponShare = 0.15; // 0.10 left NPCs too poor to buy a plot in the one-day simulation
        public const double SuggestedMarkup = 1.25, UnappraisedTrust = 0.5, ShopWeaponMarkup = 1.2;
        public const double WeaponBuyChance = 0.3, FairBand = 1.05, DearBand = 1.2, DearBuyChance = 0.5, SaleTax = 0.05;
        public readonly List<Weapon> Storage = new List<Weapon>();
        public readonly List<SaleOffer> SaleList = new List<SaleOffer>();
        public int WeaponBuyShare = DefaultWeaponBuyShare;
        public Rarity WeaponBuyMinRarity = DefaultWeaponBuyMinRarity;
        public bool BuyTopWeapons;
        public int WeaponsToMerchantToday, WeaponMerchantPaidToday;
        public int WeaponsSoldToday, WeaponSalesToday, SaleTaxToday;

        public void SetWeaponBuyShare(int percent) => WeaponBuyShare = Math.Clamp(percent, MinWeaponBuyShare, MaxWeaponBuyShare);
        public void SetWeaponBuyMinRarity(Rarity r) => WeaponBuyMinRarity = (Rarity)Math.Clamp((int)r, (int)Rarity.Common, (int)ArmouryTuning.AlphaMaxRarity);
        public int WeaponAsk(Adventurer a) => WeaponAskMin + SaveFormat.StableHash(a.ViewerId ?? a.Name) % (WeaponAskSpread + 1);

        // After a successful mission: a weapon of one of their class's families may drop (better rarity at higher rank).
        // The adventurer keeps the best pair of hands they can wield out of what they hold and the find. Each leftover goes
        // first to their shop deposit (up to ShopDepositWeapons); else the guild buys it at WeaponBuyShare % if it meets the
        // rarity, top-tier, storage, ask and till rules; else it stays at home as a spare (up to HomeSpareWeapons); else the
        // travelling merchant buys it at MerchantWeaponShare.
        // Loot traits: more chance of a drop, or extra rarity rolls; outcome, when given, hears when they came into play.
        public Weapon DistributeLoot(Adventurer a, Mission m, Random rng, Outcome o = null)
        {
            if (m != null && m.Personal) return null;
            var (chance, baseRolls, extraRolls) = LootOdds(a, m, JobLootChance, DungeonLootChance);
            if (rng.NextDouble() >= chance) return null;
            var families = ClassWeapons.Of(a.Class);
            Weapon found = null;
            int bestRoll = 0;
            for (int i = 0; i < baseRolls + extraRolls; i++)
            {
                var family = families[rng.Next(families.Count)];
                var rarity = WeaponGenerator.RollRarity(m.Rank, rng);
                var candidate = WeaponGenerator.Generate(family, rng.Next(), null, rarity);
                if (found == null || candidate.Rarity > found.Rarity) { found = candidate; bestRoll = i; }
            }
            if (o != null)
                foreach (var t in TraitsOf(a))
                    if (t.Loot > 0 || (t.LootRolls > 0 && bestRoll >= baseRolls)) o.Moments.Add(new Moment(t.Id, a));

            var held = new[] { a.MainHand, a.OffHand, found };
            var (main, off) = BestHands(a, held);
            if (main != a.MainHand || off != a.OffHand)
            {
                a.Equip(main, off);
                if (main == found || off == found) MetGoal(a, GoalKind.Weapon);
            }
            foreach (var leftover in held)
                if (leftover != null && leftover != main && leftover != off)
                    StashLeftover(a, leftover, rng);
            return found;
        }

        // An NPC shop pays the guild to appraise its Rare+ weapons as soon as the owner can afford it; until then they
        // are not offered to buyers.
        void AppraiseShopWeapons(Home shop, Random rng)
        {
            foreach (var w in shop.Weapons)
            {
                if (!Weapon.HasHiddenMagic(w)) continue;
                int cost = AppraisalCostOf(w);
                if (shop.Owner.Copper < cost) continue;
                shop.Owner.Copper -= cost;
                Copper += cost;
                RollAppraisal(w, rng);
            }
        }

        // Routes an unequipped weapon: shop deposit, guild rules, home spare, smith recycling, or travelling merchant.
        public void StashLeftover(Adventurer a, Weapon w, Random rng = null)
        {
            if (a == null || w == null) return;
            var shop = ShopOf(a);
            var home = HomeOf(a);
            bool isPlayer = a == PlayerAdventurer;
            int offer = (int)Math.Round(w.Value * WeaponBuyShare / 100.0, MidpointRounding.AwayFromZero);
            if (isPlayer) offer = Kingdoms.ApplySalePrice(Kingdom, offer);
            if (shop != null && shop.Weapons.Count < ShopDepositWeapons)
            {
                shop.Weapons.Add(w);
                if (rng != null) AppraiseShopWeapons(shop, rng); // without one, the next dawn does it
            }
            else if (w.Rarity >= WeaponBuyMinRarity
                && (BuyTopWeapons || w.Rarity < Rarity.Legendary)
                && Storage.Count < WeaponStorageCapacity
                && WeaponBuyShare >= WeaponAsk(a)
                && Copper >= offer)
            {
                Copper -= offer;
                a.Copper += offer;
                Storage.Add(w);
            }
            else if (home != null && home.Weapons.Count < HomeSpareWeapons)
                home.Weapons.Add(w);
            else if (!TryRecycleWeapon(a, w))
            {
                int merchantPay = (int)Math.Round(w.Value * MerchantWeaponShare, MidpointRounding.AwayFromZero);
                if (isPlayer) merchantPay = Kingdoms.ApplySalePrice(Kingdom, merchantPay);
                a.Copper += merchantPay;
                WeaponsToMerchantToday++;
                WeaponMerchantPaidToday += merchantPay;
            }
        }

        // What they hold now stays unless another valid pair is strictly better by WieldedDamage. Weapons outside their class's
        // families count for nothing, so an old sword in a sorcerer's hand gives way to the first staff or wand.
        static (Weapon main, Weapon off) BestHands(Adventurer a, IEnumerable<Weapon> pool)
        {
            double Score(Weapon main, Weapon off) =>
                WieldedDamage(main != null && a.CanWield(main) ? main : null, off != null && a.CanWield(off) ? off : null);
            var best = (a.MainHand, a.OffHand);
            double bestScore = Score(a.MainHand, a.OffHand);
            var options = new List<Weapon>(pool) { null }; // an empty hand is always an option
            foreach (var main in options)
                foreach (var off in options)
                {
                    var (m, o) = (main != null && a.CanWield(main) ? main : null, off != null && a.CanWield(off) ? off : null);
                    if ((m == null && o == null) || (m != null && m == o) || !Adventurer.CanHold(m, o)) continue;
                    if (Score(m, o) > bestScore) { best = (m, o); bestScore = Score(m, o); }
                }
            return best;
        }

        // Market value rises when few others of the same rarity are held in storage or equipped, and moves with the kingdom price index.
        public int MarketValue(Weapon w)
        {
            if (w == null) return 0;
            int others = 0;
            foreach (var s in Storage)
                if (s != null && s != w && s.Rarity == w.Rarity) others++;
            foreach (var a in Adventurers)
            {
                if (a.MainHand != null && a.MainHand != w && a.MainHand.Rarity == w.Rarity) others++;
                if (a.OffHand != null && a.OffHand != w && a.OffHand.Rarity == w.Rarity) others++;
            }
            return Math.Max(1, (int)Math.Round(w.Value * (1 + ScarcityBonus / (1 + others)) * PriceIndex, MidpointRounding.AwayFromZero));
        }

        public int AppraisalCostOf(Weapon w) =>
            w == null ? AppraisalCost : Math.Max(AppraisalCost, (int)Math.Round(AppraisalShare * MarketValue(w), MidpointRounding.AwayFromZero));

        void RollAppraisal(Weapon s, Random rng)
        {
            double error = (1 - Precision) * 0.5 * (rng.NextDouble() * 2 - 1);
            s.AppraisedValue = Math.Max(1, (int)(MarketValue(s) * (1 + error)));
        }

        // The appraiser charges and gives an approximate market value; the maximum error goes down with the guild's precision.
        public bool Appraise(Weapon s, Random rng)
        {
            if (s == null || s.AppraisedValue != null || rng == null) return false;
            int cost = AppraisalCostOf(s);
            if (Copper < cost) return false;
            Copper -= cost;
            RollAppraisal(s, rng);
            return true;
        }

        // The player's own reading with the lens: no fee; the job's level, the crystals and how well it went set the error.
        public bool AppraiseByHand(Weapon s, float score, int crystals, Random rng)
        {
            int level = PlayerMainJobLevel(MainJob.Appraiser);
            if (s == null || s.AppraisedValue != null || rng == null || level <= 0) return false;
            double precision = AppraisalRules.EffectivePrecision(level, crystals) * Math.Clamp(score, 0f, 1f);
            double error = (1 - precision) * 0.5 * (rng.NextDouble() * 2 - 1);
            s.AppraisedValue = Math.Max(1, (int)(MarketValue(s) * (1 + error)));
            GainPlayerMainJobExperience(MainJob.Appraiser, AppraisalRules.BaseXp);
            return true;
        }

        bool OwnsPlayerWeapon(Weapon w)
        {
            if (w == null) return false;
            if (PlayerGear.MainHand?.Weapon == w || PlayerGear.OffHand?.Weapon == w) return true;
            for (int i = 0; i < PlayerGear.Backpack.Length; i++)
                if (PlayerGear.Backpack[i]?.Kind == GearKind.Weapon && PlayerGear.Backpack[i].Weapon == w)
                    return true;
            return false;
        }

        // Appraises an unappraised weapon carried by the player (hands or backpack).
        // Paid with the player's own money into the till; adventurer mode needs GuildShopOpen.
        public bool AppraisePlayerWeapon(Weapon w, Random rng)
        {
            if (w == null || w.AppraisedValue != null || rng == null || !OwnsPlayerWeapon(w)) return false;
            int cost = AppraisalCostOf(w);
            if ((AdventurerMode && !GuildShopOpen) || PlayerCopper < cost) return false;
            PlayerCopper -= cost;
            Copper += cost;
            RollAppraisal(w, rng);
            return true;
        }

        // The Crown buys Rare or better for its armies; cheap weapons it has no use for stay in storage.
        public static bool CrownBuys(Weapon w) => w != null && w.Rarity >= Rarity.Rare;

        // What the Crown pays for a Rare+ weapon: CrownAppraisedShare if appraised, CrownUnappraisedShare otherwise,
        // scaled by the kingdom's player-sale multiplier (Ondar pays less).
        public int CrownOffer(Weapon s)
        {
            if (!CrownBuys(s)) return 0;
            double share = s.AppraisedValue != null ? CrownAppraisedShare : CrownUnappraisedShare;
            int basePay = (int)Math.Round(s.Value * PriceIndex * share, MidpointRounding.AwayFromZero);
            return Kingdoms.ApplySalePrice(Kingdom, basePay);
        }

        // At CrownAppraisedShare if appraised, CrownUnappraisedShare otherwise.
        public int Sell(Weapon s)
        {
            if (!CrownBuys(s) || !Storage.Remove(s)) return 0;
            int payment = CrownOffer(s);
            Copper += payment;
            return payment;
        }

        public bool PutOnSale(Weapon w, int price)
        {
            if (w == null || price < 1 || Weapon.HasHiddenMagic(w) || ShopSlotsFree <= 0 || !Storage.Remove(w)) return false;
            SaleList.Add(new SaleOffer { Weapon = w, Price = price });
            return true;
        }

        public bool TakeOffSale(Weapon w)
        {
            if (w == null) return false;
            int idx = SaleList.FindIndex(o => o.Weapon == w);
            if (idx < 0) return false;
            SaleList.RemoveAt(idx);
            Storage.Add(w);
            return true;
        }

        public int GuildWeaponPlayerPrice(SaleOffer offer) =>
            offer?.Weapon != null && offer.Price >= 1 && !Weapon.HasHiddenMagic(offer.Weapon)
                ? Kingdoms.ApplySalePrice(Kingdom, offer.Price)
                : 0;

        // Adventurer mode: buys a weapon from the guild SaleList into PlayerGear's backpack.
        public bool BuyGuildWeapon(Weapon w)
        {
            var me = PlayerAdventurer;
            if (me == null || !GuildShopOpen || w == null || Weapon.HasHiddenMagic(w)) return false;
            int idx = SaleList.FindIndex(o => o?.Weapon == w);
            if (idx < 0) return false;
            var offer = SaleList[idx];
            if (offer.Price < 1 || PlayerGear.FreeCells <= 0) return false;
            int effectivePrice = Kingdoms.ApplySalePrice(Kingdom, offer.Price);
            if (effectivePrice <= 0 || me.Copper < effectivePrice) return false;
            if (!PlayerGear.TryAddToBackpack(GearItem.OfWeapon(w))) return false;
            int tax = Kingdoms.ApplySaleTax(Kingdom, effectivePrice);
            int net = effectivePrice - tax;
            me.Copper -= effectivePrice;
            Copper += net;
            WeaponsSoldToday++;
            WeaponSalesToday += net;
            SaleTaxToday += tax;
            SaleList.RemoveAt(idx);
            return true;
        }

        public int SuggestedPrice(Weapon w)
        {
            if (w == null) return 0;
            double raw = w.AppraisedValue != null
                ? w.AppraisedValue.Value * SuggestedMarkup
                : WeaponValue.RarityMedian(w.Rarity) * PriceIndex;
            return Math.Max(1, (int)Math.Round(raw, MidpointRounding.AwayFromZero));
        }

        public double BelievedValue(Weapon w)
        {
            if (w == null) return 0;
            return w.AppraisedValue != null
                ? Math.Max(1.0, w.AppraisedValue.Value)
                : UnappraisedTrust * WeaponValue.RarityMedian(w.Rarity) * PriceIndex;
        }

        public int ShopWeaponPrice(Weapon w) =>
            w == null ? 0 : Math.Max(1, (int)Math.Floor(ShopWeaponMarkup * BelievedValue(w) + 1e-9));

        // With WeaponBuyChance, a buyer picks the wanted offer (guild SaleList or another adventurer's shop deposit)
        // with the biggest WieldedDamage gain (ties: cheaper), paying SaleTax to the Crown and the rest to the seller.
        public (Weapon weapon, Adventurer seller, int price)? BuyWeapon(Adventurer buyer, Random rng)
        {
            if (buyer == null || rng == null) return null;
            // Roll only when something is offered, so a town without shops keeps the same random sequence as before.
            bool anyOffer = (GuildShopOpen && SaleList.Exists(o => o?.Weapon != null && !Weapon.HasHiddenMagic(o.Weapon)))
                || Homes.Exists(h => h.IsShop && h.Owner != null && h.Owner != buyer && h.Weapons.Exists(w => !Weapon.HasHiddenMagic(w)));
            if (!anyOffer || rng.NextDouble() >= WeaponBuyChance * (Wants(buyer, GoalKind.Weapon) ? DriveTuning.WeaponLooks : 1)) return null;

            SaleOffer bestOffer = null;
            Home bestShop = null;
            Weapon bestWeapon = null, bestMain = null, bestOff = null;
            int bestPrice = 0;
            double bestGain = 0;
            double currentDamage = WieldedDamage(buyer);

            void Consider(Weapon w, int price, SaleOffer offer, Home shop)
            {
                if (w == null || Weapon.HasHiddenMagic(w) || price < 1 || !buyer.CanWield(w) || !WouldSpendOnGear(buyer, price)) return;
                double believed = BelievedValue(w);
                if (believed <= 0) return;
                double ratio = price / believed;
                if (ratio > DearBand) return;
                var (main, off) = BestHands(buyer, new[] { buyer.MainHand, buyer.OffHand, w });
                double gain = WieldedDamage(main, off) - currentDamage;
                if ((main != w && off != w) || gain <= 0) return;
                if (ratio > FairBand && rng.NextDouble() >= DearBuyChance) return;
                if (bestWeapon == null || gain > bestGain || (gain == bestGain && price < bestPrice))
                    (bestOffer, bestShop, bestWeapon, bestMain, bestOff, bestPrice, bestGain) = (offer, shop, w, main, off, price, gain);
            }

            if (GuildShopOpen)
                foreach (var o in SaleList)
                    if (o != null) Consider(o.Weapon, o.Price, o, null);
            foreach (var h in Homes)
                if (h.IsShop && h.Owner != null && h.Owner != buyer)
                    foreach (var w in h.Weapons)
                        Consider(w, ShopWeaponPrice(w), null, h);

            if (bestWeapon == null) return null;

            Adventurer seller = bestShop?.Owner;
            bool playerOrGuildSeller = seller == null || seller == PlayerAdventurer;
            int effectivePrice = playerOrGuildSeller ? Kingdoms.ApplySalePrice(Kingdom, bestPrice) : bestPrice;
            int tax = Kingdoms.ApplySaleTax(Kingdom, effectivePrice);
            int net = effectivePrice - tax;
            buyer.Copper -= effectivePrice;
            WeaponsSoldToday++;
            SaleTaxToday += tax;
            if (seller == null)
            {
                SaleList.Remove(bestOffer);
                Copper += net;
                WeaponSalesToday += net;
            }
            else
            {
                bestShop.Weapons.Remove(bestWeapon);
                seller.Copper += net;
            }

            WieldPurchase(buyer, bestMain, bestOff, seller, rng);
            return (bestWeapon, seller, effectivePrice);
        }

        // Equips what was bought, remembers the purchase and stashes the weapons it replaces.
        void WieldPurchase(Adventurer buyer, Weapon bestMain, Weapon bestOff, Adventurer seller, Random rng)
        {
            var oldMain = buyer.MainHand;
            var oldOff = buyer.OffHand;
            buyer.Equip(bestMain, bestOff);
            MetGoal(buyer, GoalKind.Weapon);
            buyer.Memories.Add(MemoryKind.Purchase, seller?.Name ?? Memory.BossId, null, Day, Feeling.Joy, MemoryWeights.Purchase);
            if (oldMain != null && oldMain != bestMain && oldMain != bestOff) StashLeftover(buyer, oldMain, rng);
            if (oldOff != null && oldOff != bestMain && oldOff != bestOff) StashLeftover(buyer, oldOff, rng);
        }

        // True when this appraised weapon would replace something the adventurer holds now.
        public bool WouldWield(Adventurer a, Weapon w)
        {
            if (a == null || w == null || Weapon.HasHiddenMagic(w) || !a.CanWield(w)) return false;
            var (main, off) = BestHands(a, new[] { a.MainHand, a.OffHand, w });
            return main == w || off == w;
        }

        // Closes an auction: the bidder pays from their own purse and leaves holding the weapon. Changes nothing when it
        // returns false (weapon withdrawn, bidder gone, coins spent meanwhile or a better weapon in hand).
        public bool SellAuctioned(Weapon w, Adventurer buyer, int price, Random rng)
        {
            if (price < 1 || buyer == null || buyer == PlayerAdventurer || !Adventurers.Contains(buyer)
                || buyer.Copper < price || !WouldWield(buyer, w) || !Storage.Remove(w)) return false;
            int tax = Kingdoms.ApplySaleTax(Kingdom, price);
            buyer.Copper -= price;
            Copper += price - tax;
            WeaponsSoldToday++;
            WeaponSalesToday += price - tax;
            SaleTaxToday += tax;
            var (main, off) = BestHands(buyer, new[] { buyer.MainHand, buyer.OffHand, w });
            WieldPurchase(buyer, main, off, null, rng);
            return true;
        }

        // The Crown pays amount; with debt it withholds 25 % (no more than withholdingCap) until it is paid off.
        int CollectFromCrown(int amount, int withholdingCap)
        {
            int withheld = Math.Min(Debt, Math.Min(amount / 4, withholdingCap));
            Debt -= withheld;
            Copper += amount - withheld;
            return amount - withheld;
        }

        // One loan at a time; its size and interest come with the guild's rank (LoanByRank in Guild.Story.cs).
        public bool TakeLoan()
        {
            if (Debt > 0) return false;
            Copper += Loan;
            Debt = DebtPerLoan;
            return true;
        }
    }
}
