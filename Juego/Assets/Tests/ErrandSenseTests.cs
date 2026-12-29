using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    // What the paper on the board says is what waits on the map.
    public class ErrandSenseTests
    {
        const int Seeds = 25;

        static ErrandLibrary Library() =>
            ErrandLibrary.Parse(Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", "Encargos"), "*.json").Select(File.ReadAllText));

        static IEnumerable<(ForestMap map, ErrandRun run)> Runs(string template, Rank rank)
        {
            var library = Library();
            for (int s = 1; s <= Seeds; s++)
            {
                var e = library.Generate(template, rank, s * 7919);
                var m = library.FindMap(e.MapId);
                var map = m.Biome == "meadow" ? MeadowGenerator.Generate(m.Provides, e.Zone.Seed) : ForestGenerator.Generate(m.Provides, e.Zone.Seed);
                yield return (map, new ErrandRun(e, map, s * 31 + 7));
            }
        }

        static double ToBridge((int X, int Z) at, ForestMap map) =>
            map.SpotsOf(ForestSpotKind.Bridge).Select(b => Math.Sqrt((at.X - b.X) * (at.X - b.X) + (at.Z - b.Z) * (at.Z - b.Z))).DefaultIfEmpty(999).Min();

        // Three of every five sections of "arreglen el puente" were at a farm or a clearing, 44 m away.
        [Test]
        public void TheBridgeIsRepairedAtTheBridge()
        {
            foreach (var (map, run) in Runs("puente_hostigado", Rank.E))
            {
                Assert.AreEqual(run.Errand.Goals[0].Count, run.Sites.Count(s => s.Kind == ErrandGoalKind.Repair));
                foreach (var site in run.Sites)
                {
                    Assert.LessOrEqual(ToBridge(site.Position, map), ErrandRunTuning.BridgeRepairRadius);
                    Assert.AreNotEqual(ForestGround.Bridge, map.At(site.Position.X, site.Position.Z), "it would block the way across");
                }
            }
        }

        // And a farm's fence had a section on the bridge in more than half of its errands.
        [Test]
        public void AFarmsFenceIsNeverOnTheBridge()
        {
            foreach (string template in new[] { "cerca_rota", "corrales_lobos" })
                foreach (var (map, run) in Runs(template, Rank.F))
                    foreach (var site in run.Sites.Where(s => s.Kind == ErrandGoalKind.Repair))
                        Assert.AreNotEqual(ForestGround.Bridge, map.At(site.Position.X, site.Position.Z), template);
        }

        // Any paper can go up on the night board.
        [Test]
        public void NoPaperSpeaksOfBroadDaylightAtNight()
        {
            var guild = new Guild { Errands = Library() };
            var rng = new System.Random(4);
            for (int i = 0; i < 600; i++)
            {
                var e = guild.Job(Rank.F, "Encargo", night: true, rng: rng).Errand;
                if (e != null && e.Night) StringAssert.DoesNotContain("plena luz", e.Body, e.TemplateId);
            }
        }
    }
}
