using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum TavernMessKind { SpilledMug, MuddyPrints, EmptyPlates }

    public sealed class TavernMess
    {
        public int Id;
        public TavernMessKind Kind;
        public float X;
        public float Z;
        public bool Cleaned;
    }

    public sealed class TavernServiceState
    {
        public const int MaxMesses = 8;
        public const int CleanTipCopper = 5;
        public const int WaiterHireCost = 1500;
        public const float WaiterCleanInterval = 20f;

        readonly List<TavernMess> messes = new List<TavernMess>();
        int nextId = 1;
        float waiterTimer;

        public IReadOnlyList<TavernMess> Messes => messes;
        public bool HasWaiter { get; private set; }
        public int ActiveMessCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < messes.Count; i++) if (!messes[i].Cleaned) n++;
                return n;
            }
        }

        public void Reset()
        {
            messes.Clear();
            HasWaiter = false;
            waiterTimer = 0f;
            nextId = 1;
        }

        public TavernMess SpawnMess(TavernMessKind kind, float x, float z)
        {
            if (ActiveMessCount >= MaxMesses) return null;
            var m = new TavernMess { Id = nextId++, Kind = kind, X = x, Z = z, Cleaned = false };
            messes.Add(m);
            return m;
        }

        public bool CleanMess(int id, Guild guild)
        {
            for (int i = 0; i < messes.Count; i++)
            {
                var m = messes[i];
                if (m.Id != id || m.Cleaned) continue;
                m.Cleaned = true;
                if (guild != null)
                {
                    guild.Copper += CleanTipCopper;
                }
                return true;
            }
            return false;
        }

        public bool HireWaiter(Guild guild)
        {
            if (HasWaiter || guild == null || guild.Copper < WaiterHireCost) return false;
            guild.Copper -= WaiterHireCost;
            HasWaiter = true;
            waiterTimer = WaiterCleanInterval;
            return true;
        }

        public int TickWaiter(float dt, Guild guild)
        {
            if (!HasWaiter || ActiveMessCount == 0) return 0;
            waiterTimer -= dt;
            if (waiterTimer > 0f) return 0;
            waiterTimer = WaiterCleanInterval;
            for (int i = 0; i < messes.Count; i++)
            {
                if (!messes[i].Cleaned)
                {
                    CleanMess(messes[i].Id, guild);
                    return 1;
                }
            }
            return 0;
        }

        public const double DinerHunger = 75; // above this nobody sits down to eat

        // The hungriest diner who can comfortably pay buys the dish: the coins leave their purse for the till.
        public (bool served, int earnedCopper) ServeDish(string dishId, Guild guild, IEnumerable<Adventurer> diners = null)
        {
            if (string.IsNullOrEmpty(dishId) || guild?.PlayerGear == null) return (false, 0);
            if (guild.PlayerGear.CountResource(dishId) <= 0) return (false, 0);
            int basePay = dishId switch
            {
                SurvivalTuning.FeastId => 150,
                SurvivalTuning.ArcaneSoupId => 90,
                SurvivalTuning.RoastId => 80,
                SurvivalTuning.StewId => 70,
                NeedsTuning.BreadId => 24,
                _ => 30,
            };
            if (guild.HasLicense(GuildLicense.GourmetTavern))
                basePay = (int)Math.Round(basePay * 1.25f);
            Adventurer diner = null;
            foreach (var a in diners ?? guild.Adventurers)
                if (a != null && a != guild.PlayerAdventurer && a.Hunger < DinerHunger && guild.CanComfortablyPay(a, basePay) && (diner == null || a.Hunger < diner.Hunger))
                    diner = a;
            if (diner == null || !guild.PlayerGear.RemoveResourceUnits(dishId, 1)) return (false, 0);
            var dish = Consumables.Find(dishId);
            diner.Hunger = Math.Min(NeedsTuning.Full, diner.Hunger + (dish?.Hunger ?? 0));
            diner.Thirst = Math.Min(NeedsTuning.Full, diner.Thirst + (dish?.Thirst ?? 0));
            diner.Copper -= basePay;
            guild.Copper += basePay;
            return (true, basePay);
        }
    }
}