using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    // What a speaker can really talk about: their needs, money goal and memories. Feeds Conversations.Pick and the data slots.
    public sealed class TalkContext
    {
        public const int TiredDays = 1;          // a mission memory this recent means they are still worn out
        public const string BossWord = "el Jefe"; // how {otro} reads when the memory is with the boss

        readonly Guild guild;
        readonly Adventurer a, listener;

        public TalkContext(Guild guild, Adventurer speaker, Adventurer listener = null)
        {
            this.guild = guild;
            this.listener = listener;
            a = speaker ?? throw new ArgumentNullException(nameof(speaker));
        }

        int Today => guild?.Day ?? 0;

        public bool HasNeed(string need)
        {
            switch (need)
            {
                case "hambre": return a.Hunger < NeedsTuning.EatBelow;
                case "sed": return a.Thirst < NeedsTuning.DrinkBelow;
                case "social": return a.Social < NeedsTuning.ChatBelow;
                case "cansancio": return a.Memories?.Entries.Any(m => (m.Kind == MemoryKind.MissionWon || m.Kind == MemoryKind.MissionLost || m.Kind == MemoryKind.NearDeath)
                    && m.HeardFrom == null && Today - m.Day <= TiredDays) == true;
                case "plata": return a.Drive.Goal is GoalKind.None or GoalKind.Home && Goal().missing > 0; // who wants something else does not talk of saving
                default: return false;
            }
        }

        public bool HasSituation(string situation) => Situations.Hold(situation, guild, a, listener);

        // kind ending in Conversations.RepeatedMark: the memory must have happened at least twice (the line says how many times).
        public bool HasMemory(string kind) =>
            kind != null && kind.EndsWith(Conversations.RepeatedMark) ? Memory(kind.TrimEnd(Conversations.RepeatedMark[0]))?.Count >= 2 : Memory(kind) != null;

        // The speaker's own strongest memory of this kind (most recent on a tie), while it is still so: the talks of a couple are
        // about who they are with today, told to somebody else, and those of a home wait until there is a house to live in. Those of
        // a refusal speak of a contract: a customer left waiting at the counter (HandSale.LeftWaiting) has none to name.
        Memory Memory(string kind) =>
            !Enum.TryParse(kind, out MemoryKind k) || a.Memories == null || k == MemoryKind.Home && !Situations.HasHouse(guild, a) ? null
            : k == MemoryKind.Couple ? CoupleMemory()
            : a.Memories.Entries.Where(m => m.Kind == k && m.HeardFrom == null && !(k == MemoryKind.RefusedByBoss && m.Place == null)).OrderByDescending(m => m.Weight).ThenByDescending(m => m.Day).FirstOrDefault();

        Memory CoupleMemory()
        {
            var partner = guild?.PartnerOf(a);
            return partner == null || partner == listener ? null
                : a.Memories.Entries.Where(m => m.Kind == MemoryKind.Couple && m.HeardFrom == null && m.Other == partner.Name).OrderByDescending(m => m.Day).FirstOrDefault();
        }

        // Next thing to pay for: the plot when homeless, else the next stage of the house. missing 0 when there is none or it is paid.
        public (string goal, int missing) Goal()
        {
            if (guild == null) return (null, 0);
            var home = guild.HomeOf(a);
            if (home == null) return ("la parcela", Math.Max(0, guild.PlotPrice - a.Copper));
            if (guild.NextStage(home) is HomeStage next) return ("la siguiente etapa de la casa", Math.Max(0, guild.BuildCost(next) - a.Copper));
            return (null, 0);
        }

        // An errand, custom work or an ascension is remembered by its title (Guild.MemoryPlaceOf), which is no place to be in.
        // Places are written with their article ("la cueva"), titles with a capital: one the story no longer has is still a place.
        public string PlaceWords(string place) =>
            string.IsNullOrEmpty(place) ? "aquella salida"
            : guild?.Story == null || char.IsLower(place[0]) || guild.Story.Places.Exists(p => p.Name == place) ? place
            : $"el encargo «{place}»";

        // Slot values for a picked conversation: {lugar}, {otro}, {veces} from its memory; {falta}, {meta} from the money goal;
        // {apodo} the speaker's own alias, {jugador} how they call the player, {reino} the guild's kingdom.
        public Dictionary<string, string> DataFor(Conversation c)
        {
            var data = new Dictionary<string, string>();
            if (c == null) return data;
            if (!string.IsNullOrEmpty(c.recuerdo) && Memory(c.recuerdo) is Memory m)
            {
                data["lugar"] = PlaceWords(m.Place);
                data["otro"] = m.Other == Core.Memory.BossId ? BossWord : string.IsNullOrEmpty(m.Other) ? "alguien" : guild?.ShownNameOf(m.Other) ?? m.Other;
                data["veces"] = m.Count.ToString();
            }
            var (goal, missing) = Goal();
            data["meta"] = goal ?? "mis ahorros";
            data["falta"] = missing.ToString();
            data["apodo"] = a.ShownName;
            data["jugador"] = guild?.PlayerAdventurer?.ShownName ?? BossWord;
            data["reino"] = Situations.KingdomWord(guild?.Kingdom ?? KingdomId.None);
            return data;
        }
    }
}
