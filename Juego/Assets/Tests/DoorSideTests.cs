using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Which sides of a plot a door may face (TownPlan.DoorSideOpen, author 2026-12-07): streets, avenues and alleys, never the
    // hedge at the back nor a neighbour.
    public class DoorSideTests
    {
        [Test]
        public void FrontAlwaysOpensBackNeverAndBlockEndsOpenSideways()
        {
            int sideOpen = 0, sideShut = 0;
            foreach (int seed in new[] { 1, 42 })
            {
                var plan = TownPlan.Generate(seed);
                foreach (var plot in plan.Plots)
                {
                    Assert.IsTrue(plan.DoorSideOpen(plot.Id, 0), $"seed {seed} plot {plot.Id}: the front street");
                    Assert.IsFalse(plan.DoorSideOpen(plot.Id, 2), $"seed {seed} plot {plot.Id}: the hedge at the back");
                    foreach (int turn in new[] { 1, 3 })
                        if (plan.DoorSideOpen(plot.Id, turn)) sideOpen++; else sideShut++;
                    int widest = plan.WidestDoorTurn(plot.Id);
                    Assert.IsTrue(plan.DoorSideOpen(plot.Id, widest));
                    int next = plan.NextDoorTurn(plot.Id, 0);
                    Assert.IsTrue(plan.DoorSideOpen(plot.Id, next));
                }
            }
            Assert.Greater(sideOpen, 0, "block ends open onto an alley or avenue");
            Assert.Greater(sideShut, sideOpen, "most sides touch a neighbour");
        }

        [Test]
        public void DoorSideSurvivesSaveAndLoad()
        {
            var g = new Guild();
            g.Homes.Add(new Home { Plot = 3, Seed = 5, Stage = HomeStage.Cottage, ForSale = true, DoorTurn = 1 });
            var r = SaveFormat.Restore(SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g))));
            Assert.AreEqual(1, r.Homes.Find(h => h.Plot == 3).DoorTurn);
        }
    }
}
