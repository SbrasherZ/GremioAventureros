using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// Every skill of every base class, fired once by the player at a goblin standing in front: each must show something of its
// own. CombatFx.SkillEffects counts what a skill spawns (its strike, its projectiles, its blink), not the sparks of the hit.
public class ArenaSkillFxGalleryTests : ArenaFixture
{
    const int Level = 20;            // past the last unlock (15)
    const float FoeDistance = 2.2f;  // metres: inside every melee reach, in front of every shot
    const float SettleSeconds = 1.2f; // lets a guard window (Contragolpe de Escudo) and a dash end before the next skill

    // The loadout each class fires its skills with (ArenaBootstrap.LoadoutNames).
    static readonly (AdventurerClass cls, SkillRecipe[] skills, int loadout)[] Classes =
    {
        (AdventurerClass.Warrior, SkillCatalog.Warrior, 2),  // two-handed
        (AdventurerClass.Knight, SkillCatalog.Knight, 0),    // sword and shield
        (AdventurerClass.Thief, SkillCatalog.Thief, 1),      // two weapons
        (AdventurerClass.Brawler, SkillCatalog.Brawler, 1),
        (AdventurerClass.Marksman, SkillCatalog.Marksman, 3), // bow
        (AdventurerClass.Sorcerer, SkillCatalog.Sorcerer, 4), // staff
        (AdventurerClass.Warlock, SkillCatalog.Warlock, 4),
        (AdventurerClass.Healer, SkillCatalog.Healer, 4),
    };

    [UnityTest, Timeout(600000)]
    public IEnumerator EverySkillOfEveryClassShowsAnEffect()
    {
        var problems = new List<string>();
        foreach (var (cls, skills, loadout) in Classes)
        {
            Arena.UseBuild(StatRules.Suggested(cls, Level), "prueba de efectos", cls);
            Arena.SelectLoadout(loadout, 0);
            Assert.AreSame(skills, Player.Skills.Slots, $"{cls}: its own skill set is on the bar");
            for (int slot = 0; slot < skills.Length; slot++)
            {
                var r = skills[slot];
                Arena.Clear();
                Player.SetStats(Player.Stats); // health, vigor and mana full again
                Player.Ki.Gain(Player.Ki.Max);
                var goblin = SpawnInFront(Goblin(GoblinWeapon.Club, EnemyTrait.Armoured), FoeDistance);
                yield return Ready(goblin);
                int before = Arena.Fx.SkillEffects;
                Player.UseSkill(slot);
                float until = Time.time + r.Prep + r.Interval + 3f;
                while (Arena.Fx.SkillEffects == before && Time.time < until) yield return null;
                if (Arena.Fx.SkillEffects == before)
                    problems.Add($"{cls} / {r.Id}: no effect spawned (last note: {Arena.Notes.LastOrDefault()})");
                yield return WaitUntil(() => Player.Cast == null && Player.Current == ArenaPlayer.Action.Idle, 8, $"{r.Id} finished");
                yield return Wait(SettleSeconds);
            }
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }
}
