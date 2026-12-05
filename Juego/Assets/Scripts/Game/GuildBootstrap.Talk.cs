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
        if (line != null) ShowBubble(npc, line, (float)NeedsTuning.ChatLineSeconds);
        if (PlayerTalk.CountTalk(guild, a)) ShowFloatingNote($"+{PlayerTalk.DailyRelationGain} de relación con {SeenName(a)}");
    }
}
