using System;
using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    // Pure Boss tutorial progression, starting gold handoff, skip behaviour, and SaveFormat v52 round-trip / migration.
    public class TutorialTests
    {
        static readonly TutorialEvent[] AllEvents = (TutorialEvent[])Enum.GetValues(typeof(TutorialEvent));

        [Test]
        public void ANewGuildWithoutMoneyCanPutUpItsFirstBoard()
        {
            var g = new Guild { Copper = 0 };
            Assert.AreEqual(0, g.CostOf(Building.MissionBoard));
            Assert.IsTrue(g.Build(Building.MissionBoard));
            Assert.IsFalse(g.Build(Building.MissionBoard), "the second one is paid for");
            Assert.AreEqual(0, g.Demolish(Building.MissionBoard), "a free one gives no money back");
            Assert.AreEqual(0, g.Copper);
        }

        [Test]
        public void DefaultGuildSkipsTutorialAndAllowsArrivals()
        {
            var g = new Guild();
            Assert.AreEqual(TutorialStep.Done, g.Tutorial.Step);
            Assert.IsFalse(g.Tutorial.IsActive);
            Assert.IsTrue(g.Tutorial.GoldGranted);
            Assert.IsTrue(g.TutorialAllowsArrivals);
            Assert.IsFalse(g.Tutorial.RequiresPlayerAction);
            Assert.IsFalse(g.SkipTutorial(), "already finished with gold granted");
        }

        [Test]
        public void StartBossTutorialStartsWithZeroCopperAndBlocksArrivalsUntilStepSix()
        {
            var g = new Guild { Copper = Guild.StartingCopper };
            g.StartBossTutorial();

            Assert.AreEqual(0, g.Copper);
            Assert.AreEqual(TutorialStep.Welcome, g.Tutorial.Step);
            Assert.IsTrue(g.Tutorial.IsActive);
            Assert.IsFalse(g.Tutorial.GoldGranted);
            Assert.IsFalse(g.Tutorial.BuildModeOpened);
            Assert.IsFalse(g.TutorialAllowsArrivals);
            Assert.IsFalse(g.Tutorial.RequiresPlayerAction);
        }

        [Test]
        public void EachStepAdvancesOnlyOnItsMatchingEventAndGrantsStartingCopperAtStepFive()
        {
            var g = new Guild();
            g.StartBossTutorial();

            // Step 1: Welcome -> only WelcomeCompleted advances to ClassCrystal.
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.WelcomeCompleted);
            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.WelcomeCompleted));
            Assert.AreEqual(TutorialStep.ClassCrystal, g.Tutorial.Step);
            Assert.IsFalse(g.TutorialAllowsArrivals);
            Assert.IsTrue(g.Tutorial.RequiresPlayerAction);
            Assert.AreEqual(0, g.Copper);

            // Step 2: ClassCrystal -> only ClassVerified advances to BossDesk.
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.ClassVerified);
            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.ClassVerified));
            Assert.AreEqual(TutorialStep.BossDesk, g.Tutorial.Step);
            Assert.IsFalse(g.TutorialAllowsArrivals);
            Assert.IsTrue(g.Tutorial.RequiresPlayerAction);
            Assert.AreEqual(0, g.Copper);

            // Step 3: BossDesk -> only BossDeskOpened advances to BuildMode.
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.BossDeskOpened);
            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.BossDeskOpened));
            Assert.AreEqual(TutorialStep.BuildMode, g.Tutorial.Step);
            Assert.IsFalse(g.Tutorial.BuildModeOpened);
            Assert.IsFalse(g.TutorialAllowsArrivals);
            Assert.IsTrue(g.Tutorial.RequiresPlayerAction);

            // Step 4: BuildMode -> closing before opening does NOT advance; must open then close.
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.BuildModeOpened);
            Assert.IsFalse(g.AdvanceTutorial(TutorialEvent.BuildModeClosed), "cannot finish BuildMode without opening it first");
            Assert.AreEqual(TutorialStep.BuildMode, g.Tutorial.Step);

            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.BuildModeOpened));
            Assert.AreEqual(TutorialStep.BuildMode, g.Tutorial.Step);
            Assert.IsTrue(g.Tutorial.BuildModeOpened);
            Assert.IsFalse(g.AdvanceTutorial(TutorialEvent.BuildModeOpened), "duplicate open is a no-op");
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.BuildModeClosed);

            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.BuildModeClosed));
            Assert.AreEqual(TutorialStep.StartingGold, g.Tutorial.Step);
            Assert.IsFalse(g.Tutorial.BuildModeOpened);
            Assert.IsFalse(g.TutorialAllowsArrivals);
            Assert.IsFalse(g.Tutorial.RequiresPlayerAction);
            Assert.AreEqual(0, g.Copper);

            // Step 5: StartingGold -> grants Guild.StartingCopper (500 = 5 silver) and releases arrivals at Step 6.
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.GoldHandedOver);
            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.GoldHandedOver));
            Assert.AreEqual(TutorialStep.NpcTutorial, g.Tutorial.Step);
            Assert.AreEqual(Guild.StartingCopper, g.Copper);
            Assert.AreEqual(500, g.Copper);
            Assert.IsTrue(g.Tutorial.GoldGranted);
            Assert.IsTrue(g.TutorialAllowsArrivals, "NPCs start arriving from step 6 on");
            Assert.IsTrue(g.Tutorial.IsActive);

            // Step 6: NpcTutorial -> only NpcTutorialCompleted finishes the tutorial.
            AssertWrongEventsDoNotAdvance(g, TutorialEvent.NpcTutorialCompleted);
            Assert.IsTrue(g.AdvanceTutorial(TutorialEvent.NpcTutorialCompleted));
            Assert.AreEqual(TutorialStep.Done, g.Tutorial.Step);
            Assert.IsFalse(g.Tutorial.IsActive);
            Assert.IsTrue(g.TutorialAllowsArrivals);
            Assert.AreEqual(Guild.StartingCopper, g.Copper);

            // Done: no event advances further or re-grants gold.
            foreach (var ev in AllEvents)
                Assert.IsFalse(g.AdvanceTutorial(ev), $"event {ev} must be ignored when Done");
            Assert.AreEqual(Guild.StartingCopper, g.Copper);
        }

        [Test]
        public void SkipTutorialGrantsStartingCopperOnceAndReleasesArrivals()
        {
            // Skipping from Step 1 grants StartingCopper and releases arrivals.
            var early = new Guild();
            early.StartBossTutorial();
            Assert.IsTrue(early.SkipTutorial());
            Assert.AreEqual(TutorialStep.Done, early.Tutorial.Step);
            Assert.AreEqual(Guild.StartingCopper, early.Copper);
            Assert.IsTrue(early.Tutorial.GoldGranted);
            Assert.IsTrue(early.TutorialAllowsArrivals);
            Assert.IsFalse(early.SkipTutorial(), "second skip does nothing and never double-grants gold");
            Assert.AreEqual(Guild.StartingCopper, early.Copper);

            // Skipping from Step 6 (after gold was already handed over) does NOT grant gold a second time.
            var late = new Guild();
            late.StartBossTutorial();
            late.AdvanceTutorial(TutorialEvent.WelcomeCompleted);
            late.AdvanceTutorial(TutorialEvent.ClassVerified);
            late.AdvanceTutorial(TutorialEvent.BossDeskOpened);
            late.AdvanceTutorial(TutorialEvent.BuildModeOpened);
            late.AdvanceTutorial(TutorialEvent.BuildModeClosed);
            late.AdvanceTutorial(TutorialEvent.GoldHandedOver);
            Assert.AreEqual(TutorialStep.NpcTutorial, late.Tutorial.Step);
            Assert.AreEqual(Guild.StartingCopper, late.Copper);

            Assert.IsTrue(late.SkipTutorial());
            Assert.AreEqual(TutorialStep.Done, late.Tutorial.Step);
            Assert.AreEqual(Guild.StartingCopper, late.Copper, "gold already granted at step 5 must not be granted again");
        }

        [Test]
        public void SaveRoundTripKeepsTutorialProgressAndPreV52LoadsAsDone()
        {
            Assert.AreEqual(SaveFormat.Version, SaveFormat.Version); // 81: torches carry remaining burn seconds (Fuel)

            // Save mid-tutorial during BuildMode after opening build mode (with 0 copper, gold not granted yet).
            var g = new Guild();
            g.StartBossTutorial();
            g.AdvanceTutorial(TutorialEvent.WelcomeCompleted);
            g.AdvanceTutorial(TutorialEvent.ClassVerified);
            g.AdvanceTutorial(TutorialEvent.BossDeskOpened);
            g.AdvanceTutorial(TutorialEvent.BuildModeOpened);

            var data = SaveFormat.Read(SaveFormat.Write(SaveFormat.Capture(g)));
            Assert.AreEqual(SaveFormat.Version, data.Version);
            var restored = SaveFormat.Restore(data);

            Assert.AreEqual(TutorialStep.BuildMode, restored.Tutorial.Step);
            Assert.IsFalse(restored.Tutorial.GoldGranted);
            Assert.IsTrue(restored.Tutorial.BuildModeOpened);
            Assert.IsFalse(restored.TutorialAllowsArrivals);
            Assert.AreEqual(0, restored.Copper);

            // Closing build mode after reload advances straight to StartingGold, and Step 5 grants 500 copper.
            Assert.IsTrue(restored.AdvanceTutorial(TutorialEvent.BuildModeClosed));
            Assert.AreEqual(TutorialStep.StartingGold, restored.Tutorial.Step);
            Assert.IsTrue(restored.AdvanceTutorial(TutorialEvent.GoldHandedOver));
            Assert.AreEqual(Guild.StartingCopper, restored.Copper);
            Assert.AreEqual(TutorialStep.NpcTutorial, restored.Tutorial.Step);
            Assert.IsTrue(restored.TutorialAllowsArrivals);

            // Pre-v52 saves load as finished (Done, GoldGranted = true, arrivals allowed).
            const string v51Json = "{\"Version\":51,\"Copper\":350,\"Kingdom\":1,\"GuildName\":\"Viejo Gremio\"}";
            var oldData = SaveFormat.Read(v51Json);
            Assert.AreEqual(SaveFormat.Version, oldData.Version);
            var oldGuild = SaveFormat.Restore(oldData);

            Assert.AreEqual(TutorialStep.Done, oldGuild.Tutorial.Step);
            Assert.IsFalse(oldGuild.Tutorial.IsActive);
            Assert.IsTrue(oldGuild.Tutorial.GoldGranted);
            Assert.IsTrue(oldGuild.TutorialAllowsArrivals);
            Assert.AreEqual(350, oldGuild.Copper);

            // Invalid hand-edited TutorialStep falls back safely to Done.
            const string oddJson = "{\"Version\":52,\"Copper\":100,\"TutorialStep\":99,\"TutorialGoldGranted\":true,\"TutorialBuildOpened\":true}";
            var oddGuild = SaveFormat.Restore(SaveFormat.Read(oddJson));
            Assert.AreEqual(TutorialStep.Done, oddGuild.Tutorial.Step);
            Assert.IsFalse(oddGuild.Tutorial.BuildModeOpened);
        }

        static void AssertWrongEventsDoNotAdvance(Guild g, TutorialEvent expected)
        {
            var beforeStep = g.Tutorial.Step;
            bool beforeBuild = g.Tutorial.BuildModeOpened;
            int beforeCopper = g.Copper;
            foreach (var ev in AllEvents)
            {
                if (ev == expected) continue;
                Assert.IsFalse(g.AdvanceTutorial(ev), $"event {ev} must not advance {beforeStep}");
                Assert.AreEqual(beforeStep, g.Tutorial.Step);
                Assert.AreEqual(beforeBuild, g.Tutorial.BuildModeOpened);
                Assert.AreEqual(beforeCopper, g.Copper);
            }
        }
    }
}
