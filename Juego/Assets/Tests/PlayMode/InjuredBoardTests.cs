using System.Collections;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine.TestTools;

// A badly hurt adventurer at the mission board: no stopgap job is posted for them and no ascension forms with them.
public class InjuredBoardTests : GuildSceneFixture
{
    [UnityTest, Timeout(60000)]
    public IEnumerator TheBadlyHurtPostNoJobsAndJoinNoAscension()
    {
        var guild = Game.Guild;
        var npcs = Npcs();
        var healthy = npcs.First(n => !n.IsViewer);
        foreach (var npc in npcs)
        {
            npc.Data.Rank = Rank.F;
            npc.Data.Level = Adventurer.MaxLevel(Rank.F); // everyone ready to ascend
            npc.Data.InjuredUntilDay = guild.Day + Guild.InjuryDays;
        }
        guild.Board.Clear();
        guild.Reserved.Clear();

        Game.RequestMission(healthy); // hurt, like everyone
        Assert.IsFalse(guild.Board.Concat(guild.Reserved).Any(m => !m.Personal), "nothing is posted for the badly hurt");

        healthy.Data.InjuredUntilDay = 0;
        Game.RequestMission(healthy); // healthy, but every possible partner is hurt
        Assert.IsFalse(guild.Board.Concat(guild.Reserved).Any(m => m.IsAscension), "no ascension with hurt partners");
        yield return null;
    }
}
