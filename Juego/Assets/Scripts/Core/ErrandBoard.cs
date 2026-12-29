using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Pure tuning and resource-mapping rules for generated rank F and E board errands.
    public static class ErrandBoardTuning
    {
        public const string WoodGatherTemplateId = "acopio_madera";
        public const string StoneGatherTemplateId = "acopio_piedra";
        public const string HerbsResourceId = "hierbas";
        public const string LinenResourceId = "lino";
        public const string WoolResourceId = "lana";
        public const string ForestBiome = "forest";
        public const string MeadowBiome = "meadow";

        public const double NpcPartialMargin = 0.20;
        public const double NpcPartialMin = 0.5;
        public const double NpcPartialMax = 0.8;

        // Board errands are generated and playable up to this rank (F and E); higher tiers keep plain contracts.
        public const Rank HighestPlayableRank = Rank.E;

        public const int MinPartySize = 1;
        public const int MaxPartySize = 3; // companions: a player who is himself one of the guild's adventurers goes on top of them

        public const double FullProgress = 1.0;
        public const double ZeroProgress = 0.0;

        // Playable errand: rank F or E non-dungeon, non-ascension, non-personal board mission with a forest or meadow Errand.
        public static bool IsPlayableErrand(Mission m) =>
            m != null && !m.IsDungeon && !m.IsAscension && !m.Personal
            && m.Rank <= HighestPlayableRank && m.Errand != null
            && (string.Equals(m.Errand.Biome, ForestBiome, StringComparison.OrdinalIgnoreCase)
                || string.Equals(m.Errand.Biome, MeadowBiome, StringComparison.OrdinalIgnoreCase));

        // Guild clock seconds that pass for a played errand: the longer of real time played and errand.Hours.
        public static double ElapsedOutingSeconds(Errand errand, double realSecondsPlayed)
        {
            double played = double.IsNaN(realSecondsPlayed) || double.IsInfinity(realSecondsPlayed)
                ? 0.0
                : Math.Max(0.0, realSecondsPlayed);
            double errandSeconds = errand != null && errand.Hours > 0 ? errand.Hours * Guild.HourSeconds : 0.0;
            return Math.Max(played, errandSeconds);
        }

        // Maps errand item ids to Guild resource ids in Story.
        public static readonly IReadOnlyDictionary<string, string> ItemToResource = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["madera"] = Guild.WoodId,
            ["piedra"] = Guild.StoneId,
            ["hierbas"] = HerbsResourceId,
            ["mineral_cobre"] = Crafting.CopperOreId,
            ["mineral_hierro"] = Crafting.IronOreId,
            ["atado_lino"] = LinenResourceId,
            ["fardo_lana"] = WoolResourceId,
        };

        public static bool IsDailyGatherTemplate(string templateId) =>
            string.Equals(templateId, WoodGatherTemplateId, StringComparison.Ordinal)
            || string.Equals(templateId, StoneGatherTemplateId, StringComparison.Ordinal);

        public static string DailyGatherTemplateFor(string resourceId) =>
            string.Equals(resourceId, Guild.WoodId, StringComparison.Ordinal) ? WoodGatherTemplateId
            : string.Equals(resourceId, Guild.StoneId, StringComparison.Ordinal) ? StoneGatherTemplateId
            : null;

        public static string ResourceIdFor(string itemId) =>
            string.IsNullOrEmpty(itemId) ? null
            : ItemToResource.TryGetValue(itemId, out string mapped) ? mapped : itemId;

        // Delivery rule: requested units are delivered to the client and disappear; surplus belongs to the adventurers.
        // On Failed nothing is delivered and survivors keep what they gathered; if the whole group fell everything is lost.
        public static Dictionary<string, int> ComputeSurplus(
            Errand errand,
            IReadOnlyDictionary<string, int> gathered,
            ErrandResult result,
            bool groupFell,
            IReadOnlyList<int> done = null) // units each goal counted, which are the ones paid; null: all it asked for
        {
            var surplus = new Dictionary<string, int>(StringComparer.Ordinal);
            if (groupFell || gathered == null || gathered.Count == 0) return surplus;

            foreach (var pair in gathered)
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    surplus[pair.Key] = pair.Value;

            if (result != ErrandResult.Failed && errand?.Goals != null)
            {
                for (int i = 0; i < errand.Goals.Count; i++)
                {
                    var goal = errand.Goals[i];
                    if (goal == null || (goal.Kind != ErrandGoalKind.Bring && goal.Kind != ErrandGoalKind.Game) || string.IsNullOrEmpty(goal.ItemId) || goal.Count <= 0)
                        continue;
                    if (!surplus.TryGetValue(goal.ItemId, out int have)) continue;
                    int left = have - (done != null && i < done.Count ? Math.Min(done[i], goal.Count) : goal.Count);
                    if (left > 0) surplus[goal.ItemId] = left;
                    else surplus.Remove(goal.ItemId);
                }
            }

            return surplus;
        }
    }

    // Board errand generation and settlement rules on Guild.
    public partial class Guild
    {
        // Optional errand library (not saved, injected like Story). When null, board contracts keep legacy behaviour.
        public ErrandLibrary Errands;
        // Reusable errand zones shared across generated errands; saved with the guild.
        public readonly List<ErrandZone> ErrandZones = new List<ErrandZone>();

        internal int ErrandReward(Errand errand, bool night, NightFoe foe = NightFoe.Awake) =>
            Kingdoms.ApplyContractPay(Kingdom, (int)(errand.Reward * RewardMultiplier * (night ? NightPay(foe) : 1)));

        internal Errand RollBoardErrand(Rank tier, bool night, Random rng)
        {
            if (Errands == null || tier > ErrandBoardTuning.HighestPlayableRank || rng == null) return null;
            Func<ErrandTemplate, bool> filter = night
                ? t => t.Type == ErrandType.Hunt && !ErrandBoardTuning.IsDailyGatherTemplate(t.Id)
                : t => !t.Night && !ErrandBoardTuning.IsDailyGatherTemplate(t.Id);
            var errand = Errands.Roll(tier, rng.Next(), ErrandZones, filter);
            if (errand != null && night) errand.Night = true;
            return errand;
        }

        internal Errand GenerateDailyGatherErrand(Rank tier, string resourceId, Random rng)
        {
            if (Errands == null || tier > ErrandBoardTuning.HighestPlayableRank || rng == null) return null;
            string templateId = ErrandBoardTuning.DailyGatherTemplateFor(resourceId);
            if (templateId == null) return null;
            var template = Errands.FindTemplate(templateId);
            if (template == null || !template.Allows(tier)) return null;
            return Errands.Generate(templateId, tier, rng.Next(), ErrandZones);
        }

        // Settles a played errand for a party of 1 to 3 (player included), or an empty one when the Boss went alone.
        // Pay scales with progress (full on Completed, 0 on Failed), split via OutingRules.SplitCopper with guild margin on top.
        // Surplus maps through ErrandBoardTuning.ItemToResource and is handed in via HandIn among survivors for real Story resources.
        // No gear loss and no death roll. lootCopper (copper found on the map) is split among the survivors on top.
        public Outcome SettleErrand(
            IReadOnlyList<Adventurer> party,
            Mission mission,
            ErrandOutcome errandOutcome,
            IReadOnlyList<Adventurer> fallen,
            IReadOnlyDictionary<string, int> surplus,
            Random rng) =>
            SettleErrand(party, mission, errandOutcome, fallen, surplus, null, rng);

        public Outcome SettleErrand(
            IReadOnlyList<Adventurer> party,
            Mission mission,
            ErrandOutcome errandOutcome,
            IReadOnlyList<Adventurer> fallen,
            IReadOnlyDictionary<string, int> surplus,
            IReadOnlyDictionary<string, int> gathered,
            Random rng,
            int lootCopper = 0,
            bool bossInPerson = false)
        {
            if (party == null) throw new ArgumentNullException(nameof(party));
            bool tooFew = party.Count < ErrandBoardTuning.MinPartySize && !(party.Count == 0 && PlayerAdventurer == null);
            int most = ErrandBoardTuning.MaxPartySize + (PlayerAdventurer != null && System.Linq.Enumerable.Contains(party, PlayerAdventurer) ? 1 : 0);
            if (tooFew || party.Count > most)
                throw new ArgumentException($"Errand party must have between {ErrandBoardTuning.MinPartySize} and {most} members.", nameof(party));
            for (int i = 0; i < party.Count; i++)
                if (party[i] == null) throw new ArgumentException("Errand party contains a null member.", nameof(party));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (errandOutcome == null) throw new ArgumentNullException(nameof(errandOutcome));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            var o = new Outcome();
            o.Dead.AddRange(ClaimOutingDead(mission, fallen));
            IReadOnlyList<Adventurer> livingParty = o.Dead.Count > 0
                ? ExcludeFromList(party, o.Dead)
                : party;

            for (int i = 0; i < livingParty.Count; i++)
            {
                Finished(livingParty[i]);
                livingParty[i].Blessed = false;
            }

            double outcomeProgress = ErrandBoardTuning.ZeroProgress;
            switch (errandOutcome.Result)
            {
                case ErrandResult.Completed:
                    outcomeProgress = ErrandBoardTuning.FullProgress;
                    o.Result = MissionResult.Success;
                    PayAmount(livingParty, mission, o, mission.Reward, ErrandBoardTuning.FullProgress, bossInParty: bossInPerson && PlayerAdventurer == null, down: fallen);
                    break;
                case ErrandResult.Partial:
                {
                    outcomeProgress = Math.Clamp(errandOutcome.Progress, ErrandBoardTuning.ZeroProgress, ErrandBoardTuning.FullProgress);
                    int paid = (int)Math.Round(mission.Reward * outcomeProgress, MidpointRounding.AwayFromZero);
                    o.Result = MissionResult.Partial;
                    PayAmount(livingParty, mission, o, paid, outcomeProgress, bossInParty: bossInPerson && PlayerAdventurer == null, down: fallen);
                    break;
                }
                default:
                    o.Result = MissionResult.Failure;
                    FailCustomErrand(mission);
                    break;
            }

            var me = PlayerAdventurer;
            if (me != null)
            {
                for (int i = 0; i < livingParty.Count; i++)
                    if (ReferenceEquals(livingParty[i], me))
                    {
                        if (me.Level > PlayerStats.Level) PlayerStats.SetLevel(me.Level);
                        PlayerExperience = me.Experience;
                        break;
                    }
            }

            var survivors = new List<Adventurer>(livingParty.Count);
            for (int i = 0; i < livingParty.Count; i++)
                if (!IsInList(livingParty[i], fallen)) survivors.Add(livingParty[i]);

            // Only the Boss is on his feet: he went alone, or his whole party fell and he finished it.
            bool bossAlone = survivors.Count == 0 && (party.Count == 0 || (bossInPerson && PlayerAdventurer == null));
            // Copper found on the outing (ForestLoot) is the finders', on top of the pay; the Boss alone keeps it in his own purse.
            if (lootCopper > 0)
            {
                if (survivors.Count > 0)
                {
                    var shares = OutingRules.SplitCopper(lootCopper, survivors.Count);
                    for (int i = 0; i < survivors.Count; i++) survivors[i].Copper += shares[i];
                }
                else if (bossAlone) BossCopper += lootCopper;
            }
            if ((survivors.Count > 0 || bossAlone) && mission.Custom && mission.DeliverToGuild)
                DeliverCustomBringToStock(mission, errandOutcome.Result, outcomeProgress, gathered);
            if ((survivors.Count > 0 || bossAlone) && surplus != null && surplus.Count > 0)
            {
                var mapped = new SortedDictionary<string, int>(StringComparer.Ordinal);
                foreach (var pair in surplus)
                {
                    if (string.IsNullOrEmpty(pair.Key) || pair.Value <= 0) continue;
                    string resourceId = ErrandBoardTuning.ResourceIdFor(pair.Key);
                    if (string.IsNullOrEmpty(resourceId) || Story?.FindResource(resourceId) == null) continue;
                    mapped[resourceId] = (mapped.TryGetValue(resourceId, out int had) ? had : 0) + pair.Value;
                }

                if (bossAlone)
                {
                    foreach (var pair in mapped) Add(Stock, pair.Key, pair.Value); // the Boss alone: it goes to the guild store
                }
                else if (mapped.Count > 0)
                {
                    var haul = new Haul();
                    foreach (var pair in mapped)
                    {
                        var resource = Story.FindResource(pair.Key);
                        if (resource != null && pair.Value > 0)
                            haul.Items.Add((resource, pair.Value));
                    }
                    if (haul.Items.Count > 0)
                        HandIn(haul, survivors);
                }
            }

            RecordOutcome(livingParty, mission, o);
            if (bossInPerson && me == null)
                foreach (var a in livingParty) CameBackWithTheBoss(a, mission); // as from a dungeon (SettleOuting)
            return o;
        }

        internal void DeliverCustomBringToStock(Mission mission, ErrandResult result, double progress, IReadOnlyDictionary<string, int> gathered)
        {
            if (mission == null || !mission.Custom || !mission.DeliverToGuild || result == ErrandResult.Failed || mission.Errand?.Goals == null)
                return;
            for (int i = 0; i < mission.Errand.Goals.Count; i++)
            {
                var goal = mission.Errand.Goals[i];
                if (goal == null || goal.Kind != ErrandGoalKind.Bring || string.IsNullOrEmpty(goal.ItemId) || goal.Count <= 0)
                    continue;
                int requested = result == ErrandResult.Completed
                    ? goal.Count
                    : (int)Math.Floor(goal.Count * Math.Clamp(progress, ErrandBoardTuning.ZeroProgress, ErrandBoardTuning.FullProgress));
                int delivered = gathered != null
                    ? Math.Min(Math.Max(0, gathered.TryGetValue(goal.ItemId, out int have) ? have : 0), requested)
                    : requested;
                if (delivered <= 0) continue;
                string resourceId = ErrandBoardTuning.ResourceIdFor(goal.ItemId);
                if (string.IsNullOrEmpty(resourceId) || Story?.FindResource(resourceId) == null) continue;
                Add(Stock, resourceId, delivered);
            }
            ReopenLetter(mission);
        }

        static List<Adventurer> ExcludeFromList(IReadOnlyList<Adventurer> source, IReadOnlyList<Adventurer> excluded)
        {
            var kept = new List<Adventurer>(source.Count);
            for (int i = 0; i < source.Count; i++)
                if (!IsInList(source[i], excluded)) kept.Add(source[i]);
            return kept;
        }

        static bool IsInList(Adventurer candidate, IReadOnlyList<Adventurer> list)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
                if (ReferenceEquals(list[i], candidate)) return true;
            return false;
        }
    }
}
