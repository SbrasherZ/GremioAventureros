using System.Collections.Generic;
using AdventurersGuild.Core;

// «Hablar» (T looking at someone, or the button on their card): they tell what they did today, what they want or something
// random (PlayerTalk picks the topic, Narrativa.json has the lines). The first talk of the day with each one is +1 relation.
public partial class GuildBootstrap
{
    void TryTalkLookedAt()
    {
        var npc = inspectedNpc != null ? inspectedNpc : LookedAtNpc();
        if (npc) TalkWith(npc);
    }

    public void TalkWith(AdventurerNpc npc)
    {
        if (!npc || npc.Data == null || npc.PlayerAvatar) return;
        var a = npc.Data;
        var (moment, slots) = PlayerTalk.Topic(guild, a, rng);
        string line = narrator.Chatter(a.Traits, moment, rng, slots) ?? narrator.Chatter(a.Traits, "talk_random", rng);
        int relation = guild.RelationWithPlayer(a);
        bool firstToday = PlayerTalk.CountTalk(guild, a);
        if (guild.RelationWithPlayer(a) > relation) ShowFloatingNote($"+{PlayerTalk.DailyRelationGain} de relación con {SeenName(a)}");
        if (firstToday && moment != "talk_cold" && guild.LearnAbout(a, out var trait))
        {
            string found;
            if (trait != null)
            {
                found = Loc.T($"Conoces mejor a {a.ShownName}: {trait.Name}", $"You know {a.ShownName} better: {trait.Name}");
                if (TraitLines.TryGetValue(trait.Id, out string own)) line = own;
            }
            else
            {
                found = Loc.T($"{a.ShownName} te contó lo que quiere: {Goal(a)}", $"{a.ShownName} told you what they are after: {Goal(a)}");
                line = Loc.T($"Si te soy sincero, lo mío ahora es {Goal(a)}.", $"Honestly, what I'm after now is {Goal(a)}.");
                if (!Loc.IsEnglish && a.Gender == Gender.Female) line = line.Replace("sincero", "sincera");
            }
            ShowFloatingNote(found);
            Log(found, LogTab.Social, a);
            Save();
        }
        if (line != null) ShowBubble(npc, line, (float)NeedsTuning.ChatLineSeconds);
    }

    // What gives each trait away, the day the player finds it out (trait id of Narrativa.json).
    static readonly Dictionary<string, string> TraitLines = new Dictionary<string, string>
    {
        ["coward"] = "Prométeme que no se lo cuentas a nadie: las cuevas me dan pánico.",
        ["reckless"] = "¿Planes? Yo entro primero y después vemos.",
        ["greedy"] = "Si paga bien, me gusta. Si paga mejor, me encanta.",
        ["loyal"] = "A la gente de este gremio no la dejo atrás. Nunca.",
        ["glutton"] = "No te rías, pero elijo las misiones por lo que se come de camino.",
        ["lazy"] = "¿Y si lo hacemos mañana? Hoy la silla está muy cómoda.",
        ["braggart"] = "¿Te conté la vez que vencí a doce goblins? Bueno, quince.",
        ["proud"] = "Pedir ayuda no es lo mío. Prefiero volver a rastras.",
        ["spiteful"] = "Yo perdono. Pero anoto el nombre, por las dudas.",
        ["optimist"] = "Siempre sale bien. Y si sale mal, queda una buena historia.",
        ["doomsayer"] = "Hoy hay algo raro en el aire. Mañana, peor.",
        ["lucky"] = "No sé cómo explicarlo: las trampas se traban justo cuando paso yo.",
        ["protector"] = "Yo voy adelante. Si alguien se lleva el golpe, que sea yo.",
        ["loner"] = "Hablar contigo está bien. Con más de dos ya me canso.",
        ["nostalgic"] = "A veces todavía sueño con mi mundo de antes. ¿A ti te pasa?",
        ["knowitall"] = "En realidad, eso no es exactamente así. ¿Te explico?",
    };
}
