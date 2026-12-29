using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Named balance constants for Boss/receptionist custom errands.
    public static class CustomErrandTuning
    {
        public const int MinRewardF = 40;
        public const int MinRewardE = 80;
        public const int MaxRewardF = 600;
        public const int MaxRewardE = 1200;
        public const int MaxOpenCustom = 6;
        public const int MaxItems = 30;

        public static bool AllowsRank(Rank rank) => rank == Rank.F || rank == Rank.E;

        public static int MinRewardFor(Rank rank) =>
            rank == Rank.F ? MinRewardF : rank == Rank.E ? MinRewardE : 0;

        public static int MaxRewardFor(Rank rank) =>
            rank == Rank.F ? MaxRewardF : rank == Rank.E ? MaxRewardE : 0;
    }

    // Lookup catalog mapping Stock/Story resources to errand templates that deliver them, and playable templates per rank.
    public static class CustomErrandCatalog
    {
        static readonly IReadOnlyDictionary<string, string[]> DeliveryMap =
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["madera"] = new[] { ErrandBoardTuning.WoodGatherTemplateId, "madera_piedra_casa" },
                [Guild.WoodId] = new[] { ErrandBoardTuning.WoodGatherTemplateId, "madera_piedra_casa" },
                [Guild.StoneId] = new[] { ErrandBoardTuning.StoneGatherTemplateId, "madera_piedra_casa" },
                [ErrandBoardTuning.HerbsResourceId] = new[] { "hierbas_abuelo", "hierbas_lobos" },
                ["pez_rio"] = new[] { "peces_rio" },
                [Crafting.CopperOreId] = new[] { "mineral_cueva" },
                [ErrandBoardTuning.LinenResourceId] = new[] { "cosecha_lino" },
                ["atado_lino"] = new[] { "cosecha_lino" },
                [ErrandBoardTuning.WoolResourceId] = new[] { "rebano_loma" },
                ["fardo_lana"] = new[] { "rebano_loma" },
            };

        public static IReadOnlyList<string> DeliveryTemplatesFor(string resourceId) =>
            !string.IsNullOrEmpty(resourceId) && DeliveryMap.TryGetValue(resourceId, out var ids)
                ? ids
                : Array.Empty<string>();

        public static IReadOnlyList<ErrandTemplate> CustomTemplatesFor(ErrandLibrary library, Rank rank)
        {
            if (library == null || !CustomErrandTuning.AllowsRank(rank))
                return Array.Empty<ErrandTemplate>();

            var result = new List<ErrandTemplate>();
            var templates = library.Templates;
            for (int i = 0; i < templates.Count; i++)
            {
                var t = templates[i];
                if (t != null && !t.Night && t.Allows(rank))
                    result.Add(t);
            }
            return result;
        }
    }

    public partial class Guild
    {
        // Running counter saved with the guild so custom errands created on the same day keep distinct deterministic seeds.
        public int CustomErrandCounter;
        // Next unique mission id assigned to custom errands so letters can reference them safely across save/load.
        public int NextMissionId = 1;

        public IReadOnlyList<ErrandTemplate> CustomTemplatesFor(Rank rank) =>
            CustomErrandCatalog.CustomTemplatesFor(Errands, rank);

        public int OpenCustomCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Board.Count; i++)
                    if (Board[i] != null && Board[i].Custom)
                        count++;
                return count;
            }
        }

        public string CustomErrandBlocker(string templateId, Rank rank, int reward, int minParty = 1, int itemCount = 0)
        {
            if (Errands == null)
                return "No hay biblioteca de encargos cargada.";
            if (!CustomErrandTuning.AllowsRank(rank))
                return "Solo se pueden crear encargos de rango F o E.";

            var template = Errands.FindTemplate(templateId);
            if (template == null)
                return "Esa plantilla de encargo no existe.";
            if (template.Night || !template.Allows(rank))
                return "Esa plantilla no está disponible para ese rango.";
            if (OpenCustomCount >= CustomErrandTuning.MaxOpenCustom)
                return $"Ya hay {CustomErrandTuning.MaxOpenCustom} encargos propios abiertos en el tablón.";

            int minReward = CustomErrandTuning.MinRewardFor(rank);
            int maxReward = CustomErrandTuning.MaxRewardFor(rank);
            if (reward < minReward || reward > maxReward)
                return $"La recompensa debe estar entre {minReward} y {maxReward} de cobre.";
            if (reward > Copper)
                return $"No hay suficiente cobre en el gremio (disponible: {Copper}, necesario: {reward}).";

            return null;
        }

        public Mission CreateCustomErrand(string templateId, Rank rank, int reward, int minParty, int itemCount = 0, int seedSalt = 0, string resourceId = null)
        {
            if (CustomErrandBlocker(templateId, rank, reward, minParty, itemCount) != null)
                return null;

            int seed = SaveFormat.StableHash($"{Seed}/custom/{Day}/{CustomErrandCounter}/{seedSalt}");
            var errand = Errands.Generate(templateId, rank, seed, ErrandZones);
            if (errand == null)
                return null;

            if (itemCount > 0 && errand.Goals != null)
            {
                int clamped = Math.Clamp(itemCount, 1, CustomErrandTuning.MaxItems);
                var updated = new List<ErrandGoal>(errand.Goals.Count);
                // The count is for what was asked: of an errand that brings two things, not the first one it names.
                int asked = -1;
                for (int i = 0; i < errand.Goals.Count && resourceId != null && asked < 0; i++)
                    if (errand.Goals[i] is { Kind: ErrandGoalKind.Bring } bring && ErrandBoardTuning.ResourceIdFor(bring.ItemId) == ErrandBoardTuning.ResourceIdFor(resourceId)) asked = i;
                bool modified = false;
                for (int i = 0; i < errand.Goals.Count; i++)
                {
                    var g = errand.Goals[i];
                    if (!modified && g != null && g.Kind == ErrandGoalKind.Bring && (asked < 0 || i == asked))
                    {
                        updated.Add(new ErrandGoal
                        {
                            Kind = g.Kind,
                            Spot = g.Spot,
                            ItemId = g.ItemId,
                            Count = clamped,
                        });
                        modified = true;
                    }
                    else
                    {
                        updated.Add(g);
                    }
                }
                if (modified)
                    errand.Goals = updated.ToArray();
            }

            errand.Reward = reward;
            CustomErrandCounter++;
            if (NextMissionId <= 0) NextMissionId = 1;
            int missionId = NextMissionId++;

            var mission = new Mission(errand.Title, rank, isDungeon: false, reward)
            {
                MissionId = missionId,
                Custom = true,
                PostedDay = 0, // custom errands stay on the board until taken or cancelled
                Escrow = reward,
                Errand = errand,
                MinPartyOverride = minParty > 0 ? Math.Clamp(minParty, 1, ErrandBoardTuning.MaxPartySize) : 0,
            };

            Copper -= reward;
            Board.Add(mission);
            return mission;
        }

        public bool CancelCustomErrand(Mission m)
        {
            if (m == null || !m.Custom) return false;
            if (Reserved.Contains(m) || IsMissionTakenByAway(m)) return false;
            if (!Board.Remove(m)) return false;
            FailCustomErrand(m); // its letter can be posted again, or delivered
            return true;
        }

        internal bool IsMissionTakenByAway(Mission m)
        {
            if (m == null) return false;
            for (int i = 0; i < Away.Count; i++)
                if (Away[i] != null && ReferenceEquals(Away[i].Mission, m))
                    return true;
            return false;
        }

        internal Mission FindCustomMissionById(int missionId)
        {
            if (missionId <= 0) return null;
            for (int i = 0; i < Board.Count; i++)
                if (Board[i] != null && Board[i].MissionId == missionId)
                    return Board[i];
            for (int i = 0; i < Reserved.Count; i++)
                if (Reserved[i] != null && Reserved[i].MissionId == missionId)
                    return Reserved[i];
            for (int i = 0; i < Away.Count; i++)
                if (Away[i]?.Mission != null && Away[i].Mission.MissionId == missionId)
                    return Away[i].Mission;
            return null;
        }
    }
}
