using System;
using NUnit.Framework;
using UnityEngine;

namespace AdventurersGuild.Core.Tests
{
    public class AnimationClipTests
    {
        const int ExpectedStanceCount = 15;

        [Test]
        public void AllIdleStancesLoadForBothSexesWithExpectedLoopFlags()
        {
            Assert.AreEqual(ExpectedStanceCount, FigureClips.MaleStances.Length + FigureClips.FemaleStances.Length);

            CheckSexStances("m", FigureClips.MaleStances);
            CheckSexStances("f", FigureClips.FemaleStances);
        }

        [Test]
        public void SittingTakesLoadForBothSexesWithExpectedLoopFlags()
        {
            foreach (string sex in new[] { "m", "f" })
            {
                string path = $"Animaciones/AN_humano_{sex}_Sentarse";
                var clips = Resources.LoadAll<AnimationClip>(path);
                Assert.IsNotNull(clips, $"Failed to load '{path}'.");

                var sitDown = FindBySuffix(clips, "SitDown");
                var sitIdle = FindBySuffix(clips, "SitIdle");
                var standUp = FindBySuffix(clips, "StandUp");

                Assert.IsNotNull(sitDown, $"Missing SitDown take in '{path}'.");
                Assert.IsNotNull(sitIdle, $"Missing SitIdle take in '{path}'.");
                Assert.IsNotNull(standUp, $"Missing StandUp take in '{path}'.");
                Assert.IsFalse(sitDown.isLooping, $"SitDown should not loop in '{path}'.");
                Assert.IsTrue(sitIdle.isLooping, $"SitIdle should loop in '{path}'.");
                Assert.IsFalse(standUp.isLooping, $"StandUp should not loop in '{path}'.");
            }
        }

        static readonly string[] RunStyles = { "Pesado", "Ladron", "Luchador", "Arquero", "Lanzador" };

        [Test]
        public void LocomotionTakesLoadForBothSexesAndLoop()
        {
            CheckLoopTake("AN_humano_f_Walk");
            CheckLoopTake("AN_humano_f_WalkFem");
            foreach (string sex in new[] { "m", "f" })
            {
                CheckLoopTake($"AN_humano_{sex}_Run");
                foreach (string style in RunStyles) CheckLoopTake($"AN_humano_{sex}_Run_{style}");
                CheckLoopTake($"AN_humano_{sex}_RunArms_Bow");
                CheckLoopTake($"AN_humano_{sex}_RunArms_Heavy");
            }
        }

        [Test]
        public void DashTakesLoadForBothSexesAndDoNotLoop()
        {
            foreach (string sex in new[] { "m", "f" })
                foreach (FigureClips.DashKind kind in Enum.GetValues(typeof(FigureClips.DashKind)))
                    foreach (FigureClips.DashDirection dir in Enum.GetValues(typeof(FigureClips.DashDirection)))
                    {
                        string file = $"AN_humano_{sex}_{FigureClips.DashTake(kind, dir)}";
                        var clip = FindBySuffix(Resources.LoadAll<AnimationClip>($"Animaciones/{file}"), file);
                        Assert.IsNotNull(clip, $"Missing take '{file}'.");
                        Assert.IsFalse(clip.isLooping, $"'{file}' should not loop.");
                    }
        }

        [Test]
        public void CombatCasterTakesLoadForBothSexesAndOnlyTheStanceLoops()
        {
            foreach (string sex in new[] { "m", "f" })
            {
                string path = $"Animaciones/AN_humano_{sex}_Combate_Caster";
                var clips = Resources.LoadAll<AnimationClip>(path);
                Assert.IsNotNull(clips, $"Failed to load '{path}'.");
                var loop = FindBySuffix(clips, "Idle_CombateCaster");
                Assert.IsNotNull(loop, $"Missing stance loop in '{path}'.");
                Assert.IsTrue(loop.isLooping, $"Stance loop should loop in '{path}'.");
                foreach (string take in new[] { "Idle_CombateCaster_In", "Idle_CombateCaster_Out", "Cast_Flick", "Cast_Palm", "Cast_Heavy", "Cast_Down" })
                {
                    var clip = FindBySuffix(clips, take);
                    Assert.IsNotNull(clip, $"Missing take '{take}' in '{path}'.");
                    Assert.IsFalse(clip.isLooping, $"'{take}' should not loop in '{path}'.");
                }
            }
        }

        static void CheckLoopTake(string file)
        {
            string path = $"Animaciones/{file}";
            var clips = Resources.LoadAll<AnimationClip>(path);
            Assert.IsNotNull(clips, $"Failed to load '{path}'.");
            var clip = FindBySuffix(clips, file);
            Assert.IsNotNull(clip, $"Missing take '{file}' in '{path}'.");
            Assert.IsTrue(clip.isLooping, $"'{file}' should loop.");
        }

        static void CheckSexStances(string sex, string[] stances)
        {
            foreach (string stance in stances)
            {
                string path = $"Animaciones/AN_humano_{sex}_Idle_{stance}";
                var clips = Resources.LoadAll<AnimationClip>(path);
                Assert.IsNotNull(clips, $"Failed to load '{path}'.");

                var inClip = FindBySuffix(clips, "_In");
                var outClip = FindBySuffix(clips, "_Out");
                var loopClip = FindBySuffix(clips, $"Idle_{stance}");

                Assert.IsNotNull(inClip, $"Missing _In take in '{path}'.");
                Assert.IsNotNull(outClip, $"Missing _Out take in '{path}'.");
                Assert.IsNotNull(loopClip, $"Missing loop take in '{path}'.");
                Assert.IsFalse(inClip.isLooping, $"_In take should not loop in '{path}'.");
                Assert.IsFalse(outClip.isLooping, $"_Out take should not loop in '{path}'.");
                Assert.IsTrue(loopClip.isLooping, $"Loop take should loop in '{path}'.");
            }
        }

        static AnimationClip FindBySuffix(AnimationClip[] clips, string suffix)
        {
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && clips[i].name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    return clips[i];
            }
            return null;
        }
    }
}
