using NUnit.Framework;

namespace AdventurersGuild.Core.Tests
{
    public class SenseTests
    {
        static float StepUntil(Alertness a, Awareness target, float dt, float maxSeconds, System.Func<(float sight, float sound)> stimulus)
        {
            float t = 0f;
            while (t < maxSeconds)
            {
                var (sight, sound) = stimulus();
                a.Tick(dt, sight, sound);
                t += dt;
                if (a.Awareness >= target) return t;
            }
            return -1f;
        }

        [Test]
        public void TargetStraightAheadAndCloseAlertsGoblinInUnderASecond()
        {
            var profile = SenseCatalog.Of(Species.Goblin);
            var a = new Alertness();
            float elapsed = StepUntil(a, Awareness.Alert, 0.05f, 1.0f,
                () => (SenseRules.SightStimulus(profile, 8, 2f, 0f, clearLine: true, sneaking: false), 0f));

            Assert.Greater(elapsed, 0f);
            Assert.Less(elapsed, 1.0f);
            Assert.AreEqual(Awareness.Alert, a.Awareness);
        }

        [Test]
        public void TargetBehindGoblinNeverAlertsBySight()
        {
            var profile = SenseCatalog.Of(Species.Goblin);
            var a = new Alertness();
            for (int i = 0; i < 200; i++)
            {
                float sight = SenseRules.SightStimulus(profile, 50, 3f, 180f, clearLine: true, sneaking: false);
                a.Tick(0.1f, sight, 0f);
            }
            Assert.AreEqual(Awareness.Calm, a.Awareness);
            Assert.AreEqual(0f, a.Level);
        }

        [Test]
        public void EdgeOfConeTakesAtLeastThreeTimesLongerThanCentre()
        {
            var profile = SenseCatalog.Of(Species.Goblin);
            var centre = new Alertness();
            var edge = new Alertness();

            float tCentre = StepUntil(centre, Awareness.Alert, 0.01f, 10f,
                () => (SenseRules.SightStimulus(profile, 50, 8f, 0f, clearLine: true, sneaking: false), 0f));
            float tEdge = StepUntil(edge, Awareness.Alert, 0.01f, 20f,
                () => (SenseRules.SightStimulus(profile, 50, 8f, profile.SightHalfAngle, clearLine: true, sneaking: false), 0f));

            Assert.Greater(tCentre, 0f);
            Assert.Greater(tEdge, 0f);
            Assert.GreaterOrEqual(tEdge, tCentre * 3f);
        }

        [Test]
        public void SneakingTargetTakesAboutTwiceAsLongAsWalkingBySight()
        {
            var profile = SenseCatalog.Of(Species.Goblin);
            var walking = new Alertness();
            var sneaking = new Alertness();

            float tWalk = StepUntil(walking, Awareness.Alert, 0.01f, 10f,
                () => (SenseRules.SightStimulus(profile, 50, 6f, 0f, clearLine: true, sneaking: false), 0f));
            float tSneak = StepUntil(sneaking, Awareness.Alert, 0.01f, 10f,
                () => (SenseRules.SightStimulus(profile, 50, 6f, 0f, clearLine: true, sneaking: true), 0f));

            Assert.That(tSneak / tWalk, Is.InRange(1.9f, 2.1f));
        }

        [Test]
        public void RunningTenMetresBehindGoblinMakesItSuspiciousWithinThreeSecondsAndSneakingNeverDoes()
        {
            var profile = SenseCatalog.Of(Species.Goblin);
            var fromRun = new Alertness();
            float runRadius = NoiseRules.Radius(MoveNoise.Running);
            float tRun = StepUntil(fromRun, Awareness.Suspicious, 0.05f, 3.0f,
                () => (0f, SenseRules.SoundStimulus(profile, 8, runRadius, 10f, clearLine: true)));

            Assert.Greater(tRun, 0f);
            Assert.LessOrEqual(tRun, 3.0f);

            var fromSneak = new Alertness();
            float sneakRadius = NoiseRules.Radius(MoveNoise.Sneaking);
            for (int i = 0; i < 200; i++)
            {
                float sound = SenseRules.SoundStimulus(profile, 8, sneakRadius, 10f, clearLine: true);
                fromSneak.Tick(0.1f, 0f, sound);
            }
            Assert.AreEqual(Awareness.Calm, fromSneak.Awareness);
            Assert.AreEqual(0f, fromSneak.Level);
        }

        [Test]
        public void BehindRockRunningNoiseRadiusIsHalved()
        {
            float openRadius = NoiseRules.Radius(MoveNoise.Running);
            float rockRadius = NoiseRules.EffectiveRadius(openRadius, clearLine: false);
            Assert.AreEqual(openRadius * SenseTuning.RockDampening, rockRadius, 1e-4f);

            var goblin = SenseCatalog.Of(Species.Goblin);
            Assert.Greater(SenseRules.SoundStimulus(goblin, 50, openRadius, 10f, clearLine: true), 0f);
            Assert.AreEqual(0f, SenseRules.SoundStimulus(goblin, 50, openRadius, 10f, clearLine: false));
        }

        [Test]
        public void WolfHearsFartherThanGoblin()
        {
            var wolf = SenseCatalog.Of(Species.Wolf);
            var goblin = SenseCatalog.Of(Species.Goblin);
            float runRadius = NoiseRules.Radius(MoveNoise.Running);

            // At 14m over 2 seconds, a wolf reaches Suspicious while a goblin at the same Pericia does not yet.
            var wolfAlert = new Alertness();
            var goblinAlert = new Alertness();
            float wolfSound = SenseRules.SoundStimulus(wolf, 15, runRadius, 14f, clearLine: true);
            float goblinSound = SenseRules.SoundStimulus(goblin, 15, runRadius, 14f, clearLine: true);
            for (int i = 0; i < 40; i++)
            {
                wolfAlert.Tick(0.05f, 0f, wolfSound);
                goblinAlert.Tick(0.05f, 0f, goblinSound);
            }
            Assert.Greater(wolfSound, goblinSound);
            Assert.AreEqual(Awareness.Suspicious, wolfAlert.Awareness);
            Assert.AreEqual(Awareness.Calm, goblinAlert.Awareness);
        }

        [Test]
        public void SlimeNeverSeesSixMetresAwayButNoticesTwoMetresFromAnySide()
        {
            var slime = SenseCatalog.Of(Species.Slime);
            Assert.AreEqual(0f, SenseRules.SightStimulus(slime, 100, 6f, 0f, clearLine: true, sneaking: false));

            foreach (float angle in new[] { 0f, 90f, 180f })
            {
                var a = new Alertness();
                float t = StepUntil(a, Awareness.Suspicious, 0.05f, 5f,
                    () => (SenseRules.SightStimulus(slime, 2, 2f, angle, clearLine: true, sneaking: false), 0f));
                Assert.Greater(t, 0f, $"slime should notice at 2m from angle {angle}");
            }
        }

        [Test]
        public void LevelDecaysToCalmWhenStimulusStopsBeforeAlert()
        {
            var goblin = SenseCatalog.Of(Species.Goblin);
            var a = new Alertness();
            float sight = SenseRules.SightStimulus(goblin, 10, 6f, 0f, clearLine: true, sneaking: false);
            StepUntil(a, Awareness.Suspicious, 0.05f, 3f, () => (sight, 0f));
            Assert.AreEqual(Awareness.Suspicious, a.Awareness);

            for (int i = 0; i < 100; i++) a.Tick(0.1f, 0f, 0f);
            Assert.AreEqual(Awareness.Calm, a.Awareness);
            Assert.AreEqual(0f, a.Level, 1e-4f);
        }

        [Test]
        public void OnceAlertItStaysAlert()
        {
            var a = new Alertness();
            a.OnHurt();
            Assert.AreEqual(Awareness.Alert, a.Awareness);
            for (int i = 0; i < 200; i++) a.Tick(0.1f, 0f, 0f);
            Assert.AreEqual(Awareness.Alert, a.Awareness);
            Assert.AreEqual(1f, a.Level);
        }

        [Test]
        public void Pericia100SeesFartherThanPericia1()
        {
            var goblin = SenseCatalog.Of(Species.Goblin);
            float r1 = SenseRules.EffectiveSightRange(goblin, 1);
            float r100 = SenseRules.EffectiveSightRange(goblin, 100);
            Assert.Greater(r100, r1);

            float mid = (r1 + r100) * 0.5f;
            Assert.AreEqual(0f, SenseRules.SightStimulus(goblin, 1, mid, 0f, clearLine: true, sneaking: false));
            Assert.Greater(SenseRules.SightStimulus(goblin, 100, mid, 0f, clearLine: true, sneaking: false), 0f);
        }

        [Test]
        public void AlarmSetsAtLeastSuspiciousWithIntruderPosition()
        {
            var a = new Alertness();
            a.HearAlarm(12f, -4f);
            Assert.GreaterOrEqual(a.Awareness, Awareness.Suspicious);
            Assert.IsTrue(a.HasLastKnownIntruder);
            Assert.AreEqual((12f, -4f), a.LastKnownIntruder);
        }

        [Test]
        public void DarkSightFactorReducesSightStimulusProportionally()
        {
            var goblin = SenseCatalog.Of(Species.Goblin);
            float lit = SenseRules.SightStimulus(goblin, 15, 6f, 0f, clearLine: true, sneaking: false, light: 1f);
            float dark = SenseRules.SightStimulus(goblin, 15, 6f, 0f, clearLine: true, sneaking: false, light: SenseTuning.DarkSightFactor);
            Assert.Greater(lit, 0f);
            Assert.AreEqual(lit * SenseTuning.DarkSightFactor, dark, 1e-5f);
        }
    }
}
