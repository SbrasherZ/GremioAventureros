using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// The combat arena played through the real Input System: the chain, the heavy, block, parry, dodge, dual wield, enemies that
// kill an idle player, and a scripted bot through a whole mixed wave.
public class ArenaTests : ArenaFixture
{
    [UnityTest]
    public IEnumerator TheArenaBootsAloneWithAFloorAndAPlayer()
    {
        Assert.AreEqual(ArenaBootstrap.SceneName, SceneManager.GetActiveScene().name);
        Assert.IsNull(Object.FindAnyObjectByType<GuildBootstrap>(), "the guild does not run in the arena");
        Assert.IsNull(Object.FindAnyObjectByType<Territory>());
        Assert.IsNotNull(Player.View);
        yield return Wait(0.5f);
        Assert.That(Player.transform.position.y, Is.InRange(0.85f, 1.0f), "standing on the floor");
        Assert.AreEqual(1, Object.FindObjectsByType<Camera>().Length, "only the player's camera");
    }

    // Every arrow is a copy of one model: they share its mesh, and one that ends does not take it from the rest.
    [UnityTest]
    public IEnumerator ArrowsShareOneMeshAndTheNextOneStillHasIt()
    {
        MeshFilter Shoot()
        {
            var before = Object.FindObjectsByType<Projectile>();
            Projectile.Fire(Arena, Player.View.transform.position, Vector3.up, new Blow(), arrow: true);
            return Object.FindObjectsByType<Projectile>().First(p => !before.Contains(p)).GetComponentInChildren<MeshFilter>();
        }
        var first = Shoot();
        var second = Shoot();
        Assert.AreSame(first.sharedMesh, second.sharedMesh);
        Object.Destroy(first.transform.root.gameObject);
        yield return null;
        Assert.IsTrue(second.sharedMesh, "the mesh went with the first arrow");
        Assert.IsTrue(Shoot().GetComponent<MeshRenderer>().enabled);
        Assert.IsTrue(second.gameObject.activeInHierarchy);
    }

    [UnityTest]
    public IEnumerator ABasicComboDamagesAndKillsASlime()
    {
        var slime = SpawnInFront(new EnemySpec { Species = Species.Slime, Seed = 3 }, 1.5f);
        yield return Ready(slime);
        var healths = new List<float> { slime.Health };
        for (int i = 0; i < 8 && slime.Alive; i++)
        {
            Player.LookAt(slime.Center);
            yield return Click();
            yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "the swing ends");
            healths.Add(slime.Health);
        }
        Assert.IsFalse(slime.Alive, $"health by blow: {string.Join(", ", healths.Select(h => h.ToString("0.#")))}");
        for (int i = 1; i < healths.Count; i++) Assert.Less(healths[i], healths[i - 1], "every blow landed");
        Assert.LessOrEqual(healths.Count - 1, 4, "a slime takes about three basic blows");
        Assert.AreEqual(12, Arena.WaveXp, "a plain slime gives 10 × 1.2 experience");
        Assert.AreEqual(Player.MaxHealth, Player.Health, "a passive slime never hit back");
    }

    [UnityTest]
    public IEnumerator AChargedHeavyHitsHarderAndCostsMoreVigor()
    {
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.6f);
        yield return Ready(goblin);
        float before = goblin.Health, vigor = Player.Vigor.Current;
        yield return Click();
        yield return WaitUntil(() => goblin.Health < before, 1, "the light blow lands");
        float light = before - goblin.Health, lightCost = vigor - Player.Vigor.Current;
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "idle");
        yield return Wait(2.5f); // vigor back, chain over
        Assert.AreEqual(Player.Vigor.Max, Player.Vigor.Current, 0.01f);
        Player.LookAt(goblin.Center);
        before = goblin.Health;
        vigor = Player.Vigor.Current;
        yield return Hold(CombatTuning.HoldThreshold + CombatTuning.ChargeTime / Player.Loadout.Speed + 0.15f);
        Assert.AreEqual(ArenaPlayer.Action.Heavy, Player.Current);
        Assert.AreEqual(CombatTuning.ChargeLevels, Player.ChargeLevel, "held to full charge");
        yield return WaitUntil(() => goblin.Health < before, 2, "the heavy lands");
        float heavy = before - goblin.Health, heavyCost = vigor - Player.Vigor.Current;
        Assert.Greater(heavy, light * 2, $"heavy {heavy:0.#} vs light {light:0.#}");
        Assert.Greater(heavyCost, lightCost, $"heavy cost {heavyCost:0.#} vs light {lightCost:0.#}");
        Assert.AreEqual(CombatRules.HeavyVigorCost(Player.Loadout, CombatTuning.ChargeLevels), heavyCost, 0.5f);
    }

    [UnityTest]
    public IEnumerator BlockingReducesDamageAndSpendsVigor()
    {
        // With a shield the guard stops the blow; with a two-handed weapon some gets through. Both spend vigor.
        foreach (var (loadout, full) in new[] { (0, true), (2, false) })
        {
            Arena.Clear();
            Arena.SelectLoadout(loadout, 0);
            var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.4f);
            yield return Ready(goblin);
            RightButton(true);
            yield return Wait(0.4f); // past the parry window
            Assert.IsTrue(Player.Blocking);
            FaceHeavy(goblin, goblin.Spec.Combos[0][0].Arc); // the slam comes from above: the guard turns to it
            goblin.ForceAttack(0);
            yield return WaitUntil(() => goblin.State == EnemyState.Recover, 3, "the first blow lands");
            Assert.AreEqual(DefenceResult.Blocked, Player.LastDefence);
            var raw = goblin.Spec.Combos[0][0].Damage;
            float lost = Player.MaxHealth - Player.Health;
            if (full) Assert.AreEqual(0, lost, 0.01f, "a shield stops it all");
            else
            {
                Assert.Greater(lost, 0);
                Assert.Less(lost, raw * 0.5f, "the guard took most of it");
            }
            Assert.Less(Player.Vigor.Current, Player.Vigor.Max - 5, "blocking spent vigor");
            RightButton(false);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator ATimelyParryStaggersAGoblin()
    {
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.4f);
        yield return Ready(goblin);
        goblin.ForceAttack(0);
        yield return WaitUntil(() => goblin.State == EnemyState.Windup && goblin.TimeToStrike < 0.09f, 3, "the last moment of the wind-up");
        FaceHeavy(goblin, goblin.Attack.Arc); // a parry needs the blow's side: the slam comes from above
        RightButton(true);
        yield return WaitUntil(() => goblin.State != EnemyState.Windup, 1, "the blow");
        yield return null;
        Assert.AreEqual(DefenceResult.Parried, Player.LastDefence);
        Assert.AreEqual(EnemyState.Stagger, goblin.State, "the parry opens it");
        Assert.AreEqual(Player.MaxHealth, Player.Health);
        Assert.AreEqual(Player.Vigor.Max, Player.Vigor.Current, 1, "a parry costs no vigor");
        RightButton(false);
        // A light blow on the staggered goblin lands in full.
        yield return null;
        float before = goblin.Health;
        Player.LookAt(goblin.Center);
        yield return Click();
        yield return WaitUntil(() => goblin.Health < before, 1, "the punish lands");
    }

    // The star tells the truth: gold on a heavy, brightest when raising the guard parries it; pale on a blow only blocked.
    // Pictures of what the player sees: Logs/screenshots/parry.
    [UnityTest]
    public IEnumerator TheGoldStarIsTheMomentToParry()
    {
        string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "parry"));
        System.IO.Directory.CreateDirectory(folder);
        void Shoot(string name)
        {
            var target = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(Player.View, new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".jpg"), image.EncodeToJPG(90));
            Object.Destroy(image);
            target.Release();
        }
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.6f);
        yield return Ready(goblin);
        goblin.ForceAttack(0);
        yield return WaitUntil(() => goblin.Star.Showing, 3, "the star");
        Assert.AreEqual(CombatStar.ParryGold, goblin.Star.Colour, "a heavy to parry warns in gold");
        Assert.Greater(goblin.TimeToStrike, 0.3f, "with time to react");
        yield return Wait(0.06f);
        Shoot("1_aviso");
        yield return WaitUntil(() => goblin.State == EnemyState.Windup && goblin.TimeToStrike <= CombatStar.PressBefore + 0.01f, 2, "its brightest");
        Shoot("2_ahora");
        FaceHeavy(goblin, goblin.Attack.Arc);
        RightButton(true);
        yield return WaitUntil(() => goblin.State != EnemyState.Windup, 1, "the blow");
        yield return null;
        Assert.AreEqual(DefenceResult.Parried, Player.LastDefence);
        Shoot("3_parry");
        RightButton(false);
        Arena.Clear();
        yield return null;
        var knight = SpawnInFront(Goblin(GoblinWeapon.Daggers), 1.6f);
        yield return Ready(knight);
        int basic = System.Array.FindIndex(knight.Spec.Combos, c => !c[0].Heavy && c[0].Damage > 0);
        knight.ForceAttack(basic);
        yield return WaitUntil(() => knight.Star.Showing, 3, "its small star");
        Assert.AreEqual(CombatStar.Pale, knight.Star.Colour, "a basic blow is only blocked");
        Shoot("4_basico");
    }

    // Guard up with a shield, a left click shoves: a goblin goes back; the chief does not budge and the player goes back instead.
    [UnityTest]
    public IEnumerator AShieldBashPushesAGoblinButNotTheChief()
    {
        Assert.IsTrue(Player.Loadout.HasShield);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.4f);
        yield return Ready(goblin);
        var goblinFrom = goblin.transform.position;
        float vigor = Player.Vigor.Current, health = goblin.Health;
        RightButton(true);
        yield return Wait(0.3f);
        yield return Click();
        yield return Wait(0.4f);
        Assert.AreEqual(ShoveResult.Pushed, Player.LastShove, string.Join(" | ", Arena.Notes));
        Assert.Greater(Vector3.Distance(goblin.transform.position, goblinFrom), 0.6f, "pushed back");
        Assert.Less(goblin.Health, health, "a little damage");
        Assert.Less(Player.Vigor.Current, vigor, "it costs vigor");
        Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current, "no swing: it was a bash");
        RightButton(false);
        yield return null;

        Arena.Clear();
        var chief = SpawnInFront(EnemyGenerator.Chief(1), 1.6f);
        yield return Ready(chief);
        var chiefFrom = chief.transform.position;
        var playerFrom = Player.transform.position;
        RightButton(true);
        yield return Wait(0.3f);
        yield return Click();
        yield return Wait(0.3f);
        Assert.AreEqual(ShoveResult.Held, Player.LastShove);
        Assert.Less(Vector3.Distance(chief.transform.position, chiefFrom), 0.1f, "the chief holds");
        Assert.Greater(Vector3.Distance(Player.transform.position, playerFrom), 0.5f, "the player goes back");
        RightButton(false);
    }

    [UnityTest]
    public IEnumerator DodgingAvoidsATelegraphedBlowThatOtherwiseLands()
    {
        // Without dodging, the slam lands.
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.4f);
        yield return Ready(goblin);
        goblin.ForceAttack(0);
        yield return WaitUntil(() => goblin.State == EnemyState.Recover, 3, "the slam");
        Assert.Less(Player.Health, Player.MaxHealth, "the slam lands on a player who stays");
        yield return WaitUntil(() => goblin.State == EnemyState.Engage, 4, "the combo ends");

        Player.Restore(Player.transform.position - Vector3.up * 0.9f, Player.Yaw);
        yield return Wait(0.3f);
        Player.LookAt(goblin.Center);
        goblin.ForceAttack(0);
        yield return WaitUntil(() => goblin.State == EnemyState.Windup && goblin.TimeToStrike < 0.18f, 3, "the wind-up's end");
        KeyDown(Key.S);
        KeyDown(Key.Space);
        yield return null;
        KeyUp(Key.Space);
        var trace = new List<string>();
        float end = Time.time + 4;
        while (goblin.State != EnemyState.Engage && Time.time < end)
        {
            trace.Add($"{goblin.State}/{Player.Current} d={Vector3.Distance(goblin.transform.position, Player.transform.position - Vector3.up * 0.9f):0.00} hp={Player.Health:0}");
            yield return null;
        }
        KeyUp(Key.S);
        Assert.AreEqual(Player.MaxHealth, Player.Health, "the dodge went through both slams: " + string.Join(" | ", Arena.Notes) + "\n" + string.Join("\n", trace.Distinct()));
        Assert.IsTrue(Arena.Notes.Any(n => n.StartsWith("esquiva:")), "a dodge was made (and spent vigor)");
    }

    [UnityTest]
    public IEnumerator DualWieldAlternatesHandsInTheChain()
    {
        Arena.SelectLoadout(1, 0);
        Assert.IsTrue(Player.Loadout.IsDual);
        var hands = new List<int>();
        Player.Swung += (hand, heavy) => { if (!heavy) hands.Add(hand); };
        for (int i = 0; i < 3; i++)
        {
            yield return Click();
            yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "the swing ends");
        }
        CollectionAssert.AreEqual(new[] { 0, 1, 0 }, hands, "main, off, main");
        // The heavy strikes with both blades.
        yield return Wait(1);
        int heavyHand = -1;
        Player.Swung += (hand, heavy) => { if (heavy) heavyHand = hand; };
        yield return Hold(1.2f);
        Assert.AreEqual(2, heavyHand);
    }

    // Held down, the repeating crossbow shoots its magazine dry, fast; nothing fires while it reloads; then it goes on.
    [UnityTest]
    public IEnumerator TheRepeatingCrossbowEmptiesItsMagazineAndReloads()
    {
        Arena.SelectLoadout(5, 0);
        var mag = Player.Magazine;
        Assert.IsNotNull(mag, "a magazine with the repeating crossbow");
        Assert.AreEqual(Player.Loadout.Main.Traits.Magazine, mag.Size);
        int shots = 0;
        Player.Swung += (hand, heavy) => { shots++; Assert.IsFalse(heavy, "it never charges"); };
        float start = Time.time;
        LeftButton(true);
        yield return WaitUntil(() => mag.Reloading, 8, "the magazine runs dry");
        float emptied = Time.time - start;
        Assert.AreEqual(mag.Size, shots, "one shot per bolt");
        Assert.AreEqual(0, mag.Loaded);
        float crossbowShot = CombatTuning.LightSwingTime / WeaponTraits.Of(WeaponType.Crossbow).Speed;
        Assert.Less(emptied, (mag.Size - 1) * crossbowShot * 0.6f, $"{mag.Size} bolts in {emptied:0.00} s");
        Assert.IsTrue(Arena.Notes.Any(n => n.StartsWith("cargador vacío")), string.Join(" | ", Arena.Notes));
        yield return Wait(mag.ReloadTime * 0.6f);
        Assert.AreEqual(mag.Size, shots, "nothing fires while it reloads, even held");
        Assert.IsTrue(mag.Reloading);
        yield return WaitUntil(() => shots > mag.Size, mag.ReloadTime, "firing again once reloaded");
        Assert.IsFalse(mag.Reloading);
        Assert.Greater(mag.Loaded, mag.Size - 3);
        LeftButton(false);
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 1, "it stops when let go");
        int after = shots;
        yield return Wait(0.6f);
        Assert.AreEqual(after, shots, "let go, it stops");
    }

    // The same wand with and without an orb: the orb's spell hits harder by its boost and mana comes back faster.
    [UnityTest]
    public IEnumerator AnOrbMakesTheWandHitHarderAndManaComeBackFaster()
    {
        var damage = new float[2];
        var regained = new float[2];
        for (int i = 0; i < 2; i++)
        {
            Arena.Clear();
            Arena.SelectLoadout(6, i == 0 ? 1 : 2); // version 2: the wand and an orb; version 3: the same wand alone
            Assert.AreEqual(i == 0, Player.Loadout.Off != null);
            // A wand's bolt is magic, which armour no longer deflects; the basic bolt is weak enough to leave the slime alive to measure it.
            var slime = SpawnInFront(new EnemySpec { Species = Species.Slime, Trait = EnemyTrait.Armoured, Seed = 3 }, 3.5f);
            yield return Ready(slime);
            float before = slime.Health;
            yield return Click();
            yield return WaitUntil(() => slime.Health < before, 2, "the bolt lands");
            damage[i] = before - slime.Health;
            yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "idle");
            yield return Wait(1.5f);
            Assert.AreEqual(Player.Vigor.Max, Player.Vigor.Current, 0.01f, "the shot cost no vigor");
            Player.Mana.Spend(60, Time.timeAsDouble);
            float low = Player.Mana.Current;
            yield return Wait(CombatTuning.VigorRegenDelay + 0.6f);
            regained[i] = Player.Mana.Current - low;
        }
        var focused = ArenaBootstrap.LoadoutFor(6, 1);
        Assert.Greater(focused.SpellBoost, 0);
        Assert.AreEqual(damage[1] * focused.MainDamage / ArenaBootstrap.LoadoutFor(6, 2).MainDamage, damage[0], 0.05f, $"with the orb {damage[0]:0.##}, without {damage[1]:0.##}");
        Assert.AreEqual(focused.RecoveryFactor, regained[0] / regained[1], 0.12f, $"mana back: {regained[0]:0.#} with the orb, {regained[1]:0.#} without");
    }

    // A grimoire's spell bursts where it lands: a slime beside the one it hits is hurt too, for a share.
    [UnityTest]
    public IEnumerator AGrimoireSpellBurstsOverItsArea()
    {
        Arena.SelectLoadout(7, 0);
        var target = SpawnInFront(new EnemySpec { Species = Species.Slime, Seed = 3 }, 4f);
        var beside = SpawnInFront(new EnemySpec { Species = Species.Slime, Seed = 4 }, 4f);
        beside.transform.position += Player.transform.right * 1.1f;
        var far = SpawnInFront(new EnemySpec { Species = Species.Slime, Seed = 5 }, 4f);
        far.transform.position -= Player.transform.right * 4f;
        yield return Ready(target);
        yield return Ready(beside);
        Player.LookAt(target.Center);
        float t0 = target.Health, b0 = beside.Health, f0 = far.Health;
        yield return Click();
        yield return WaitUntil(() => target.Health < t0, 3, "the spell lands");
        yield return null;
        float hit = t0 - target.Health, splash = b0 - beside.Health;
        Assert.Greater(splash, 0, "the burst reached the slime beside it");
        Assert.AreEqual(hit * CombatTuning.AreaShare, splash, hit * 0.05f, $"hit {hit:0.#}, splash {splash:0.#}");
        Assert.AreEqual(f0, far.Health, "out of the area");
    }

    [UnityTest]
    public IEnumerator EnemiesAttackAndKillAnIdlePlayerAndTheWaveStartsOver()
    {
        Arena.StartWave(WaveKind.GoblinPack, 5);
        Time.timeScale = 3;
        yield return WaitUntil(() => Arena.Deaths > 0, 90, "the pack kills the player");
        Assert.LessOrEqual(Arena.TokensTaken, 2);
        Time.timeScale = 1;
        yield return WaitUntil(() => Player.Alive && Player.Health == Player.MaxHealth, 5, "the wave starts over");
        Assert.AreEqual(4, Arena.Enemies.Count(e => e && e.Alive));
    }

    [UnityTest]
    public IEnumerator AScriptedBotClearsAMixedWaveWithoutErrors()
    {
        Arena.SelectLoadout(0, 1);
        Arena.Fx.HitStopEnabled = true;
        Arena.StartWave(WaveKind.Mixed, 77);
        Player.GodMode = true;
        int spawned = Arena.Enemies.Count, xp = 0;
        Arena.EnemyKilled += e => xp += e.Spec.XpFor(KingdomId.None);
        float end = Time.time + 240;
        bool blocking = false, walking = false;
        int frame = 0;
        while (!Arena.WaveCleared && Time.time < end)
        {
            frame++;
            var target = Arena.Enemies.Where(e => e && e.Alive).OrderBy(e => (e.transform.position - Player.transform.position).sqrMagnitude).FirstOrDefault();
            foreach (var e in Arena.Enemies.Where(e => e))
            {
                Assert.That(Mathf.Abs(e.transform.position.x), Is.LessThanOrEqualTo(ArenaBootstrap.Half + 0.01f), e.Name);
                Assert.That(Mathf.Abs(e.transform.position.z), Is.LessThanOrEqualTo(ArenaBootstrap.Half + 0.01f), e.Name);
                Assert.AreEqual(0, e.transform.position.y, 1e-4, e.Name);
            }
            Assert.Greater(Player.transform.position.y, 0.5f, "the player stays on the floor");
            if (target == null) { yield return null; continue; }
            Player.LookAt(target.Center);
            float distance = Vector3.Distance(target.transform.position, Player.transform.position) - target.Radius;
            var threatening = Arena.Enemies.FirstOrDefault(e => e && e.Alive && e.State == EnemyState.Windup && e.TimeToStrike < 0.3f
                && Vector3.Distance(e.transform.position, Player.transform.position) < 3.5f);
            bool threat = threatening != null;
            if (threat && threatening.Attack is { Heavy: true } heavy) FaceHeavy(threatening, heavy.Arc); // guard turned to the heavy's side
            if (threat != blocking) { blocking = threat; RightButton(blocking); }
            bool far = distance > 1.6f;
            if (far != walking) { walking = far; if (far) KeyDown(Key.W); else KeyUp(Key.W); }
            if (!blocking && !far && Player.Current == ArenaPlayer.Action.Idle)
            {
                if (frame % 7 == 0) yield return Hold(0.6f); // now and then a heavy
                else yield return Click();
                continue;
            }
            if (frame % 240 == 0) yield return Press(Key.Space);
            yield return null;
        }
        LeftButton(false);
        RightButton(false);
        KeyUp(Key.W);
        Assert.IsTrue(Arena.WaveCleared, $"the bot cleared the wave ({Arena.Enemies.Count(e => e && e.Alive)} left)");
        Assert.AreEqual(xp, Arena.WaveXp, "experience is what the killed enemies give");
        Assert.GreaterOrEqual(Arena.Kills, spawned);
        Assert.Greater(Player.Hits, 0);
        Debug.Log($"[QA] bot cleared mixed wave 77: {Arena.Kills} kills, {Arena.WaveXp} xp, {Player.Hits} hits landed");
    }

    [UnityTest]
    public IEnumerator VStartsADuelTheFightersAttackEachOtherAndOneWins()
    {
        yield return Press(Key.V);
        Assert.IsNotNull(Arena.Duelists, "V starts a duel");
        var a = Arena.Duelists[0];
        var b = Arena.Duelists[1];
        Assert.AreEqual(2, Arena.Enemies.Count, "only the two fighters on the floor");
        Assert.AreEqual(a.Spec.Duelist.Stats.Level, b.Spec.Duelist.Stats.Level);
        bool aAttacked = false, bAttacked = false, basic = false;
        Time.timeScale = 3;
        float end = Time.time + 150;
        while (Arena.DuelWinner == null && Time.time < end)
        {
            aAttacked |= a.State is EnemyState.Windup or EnemyState.Strike;
            bAttacked |= b.State is EnemyState.Windup or EnemyState.Strike;
            basic |= a.Attack is { Heavy: false } || b.Attack is { Heavy: false }; // a basic or a shot
            yield return null;
        }
        Time.timeScale = 1;
        Debug.Log($"[QA] duel: {a.Name} {a.Health:0}/{a.MaxHealth:0} vs {b.Name} {b.Health:0}/{b.MaxHealth:0}, level {a.Spec.Duelist.Stats.Level}, winner {(Arena.DuelWinner ? Arena.DuelWinner.Name : "none")}");
        Assert.IsTrue(aAttacked && bAttacked, $"both attacked ({aAttacked}, {bAttacked})");
        Assert.IsTrue(a.Health < a.MaxHealth || b.Health < b.MaxHealth, "blows landed");
        Assert.IsTrue(basic, "not only heavies: basics (or shots) come out");
        Assert.AreEqual(Player.MaxHealth, Player.Health, "the watching player is never hurt");
        Assert.AreEqual(0, Arena.Kills, "a duel gives no kills nor experience");
    }

    [UnityTest]
    public IEnumerator BStartsASkilledDuelAndFightersUseSkillsWithinThirtySeconds()
    {
        yield return Press(Key.B);
        Assert.IsNotNull(Arena.Duelists, "B starts a skilled duel");
        Assert.IsTrue(Arena.Duelists[0].Spec.Duelist.Skilled && Arena.Duelists[1].Spec.Duelist.Skilled);

        Arena.StartSkilledDuel(7);
        var a = Arena.Duelists[0];
        var b = Arena.Duelists[1];
        Assert.AreEqual(2, Arena.Enemies.Count);
        Assert.IsTrue(a.Spec.Duelist.Skilled && b.Spec.Duelist.Skilled);
        Time.timeScale = 3;
        float end = Time.time + 30;
        while (a.SkillsUsed == 0 && b.SkillsUsed == 0 && Arena.DuelWinner == null && Time.time < end) yield return null;
        Time.timeScale = 1;
        Assert.Greater(a.SkillsUsed + b.SkillsUsed, 0, $"at least one duelist used a skill (notes: {string.Join(" | ", Arena.Notes)})");
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains(" usa ")), "skill use logged in Spanish");
    }

    [UnityTest]
    public IEnumerator AMarksmanBackedIntoACornerStillShoots()
    {
        ArenaEnemy archer = null, foe = null;
        for (int seed = 0; seed < 300 && archer == null; seed++)
        {
            Arena.StartDuel(seed);
            var a = Arena.Duelists[0];
            var b = Arena.Duelists[1];
            bool aBow = a.Spec.Weapon == GoblinWeapon.Bow, bBow = b.Spec.Weapon == GoblinWeapon.Bow;
            if (aBow != bBow) { archer = aBow ? a : b; foe = aBow ? b : a; }
        }
        Assert.IsNotNull(archer, "some seed pairs a shooter with a melee fighter");
        float corner = ArenaBootstrap.Half - 0.5f;
        archer.transform.position = new Vector3(corner, 0, corner);
        foe.transform.position = new Vector3(corner - 1.2f, 0, corner - 1.2f);
        bool shotUpClose = false;
        Time.timeScale = 3;
        float end = Time.time + 30;
        while (!shotUpClose && archer.Alive && foe.Alive && Time.time < end)
        {
            float gap = Vector3.Distance(archer.transform.position, foe.transform.position);
            shotUpClose = gap < 4 && archer.State is EnemyState.Windup or EnemyState.Strike;
            yield return null;
        }
        Time.timeScale = 1;
        Assert.IsTrue(shotUpClose, "pressed against the wall it shoots instead of standing still");
    }

    [UnityTest]
    public IEnumerator ADuelistWarriorAndAClubGoblinWalkCloserDuringAWindup()
    {
        var d = new Duelist { Class = AdventurerClass.Warrior, Pericia = 85, Stats = StatRules.Suggested(AdventurerClass.Warrior, 30) };
        var warriorSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(d), Duelist = d, Seed = 1 };
        var foe = SpawnInFront(Goblin(GoblinWeapon.Club), 2f);
        var warrior = SpawnInFront(warriorSpec, 4.5f);
        warrior.Dueling = true;
        warrior.Foe = foe;
        yield return Ready(foe);
        yield return Ready(warrior);

        float warriorBefore = Vector3.Distance(warrior.transform.position, foe.transform.position);
        warrior.ForceAttack(0);
        Assert.AreEqual(EnemyState.Windup, warrior.State);
        yield return WaitUntil(() => warrior.State != EnemyState.Windup, 2, "the warrior finishes winding up");
        float warriorAfter = Vector3.Distance(warrior.transform.position, foe.transform.position);
        Assert.Less(warriorAfter, warriorBefore, "the duelist ends the wind-up closer to its foe");
        Assert.GreaterOrEqual(warriorAfter, warrior.Radius + foe.Radius - 1e-3f, "never closer than the two bodies' radii");

        Arena.Clear();
        var goblinFoe = SpawnInFront(Goblin(GoblinWeapon.Club), 2f);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 4.5f);
        goblin.Dueling = true;
        goblin.Foe = goblinFoe;
        yield return Ready(goblinFoe);
        yield return Ready(goblin);

        float goblinBefore = Vector3.Distance(goblin.transform.position, goblinFoe.transform.position);
        goblin.ForceAttack(0);
        Assert.AreEqual(EnemyState.Windup, goblin.State);
        yield return WaitUntil(() => goblin.State != EnemyState.Windup, 2, "the goblin finishes winding up");
        float goblinAfter = Vector3.Distance(goblin.transform.position, goblinFoe.transform.position);
        Assert.Less(goblinAfter, goblinBefore, "an ordinary goblin closes in during its wind-up too");
    }

    [UnityTest]
    public IEnumerator Key1SweepsAWideSlashAndThenWaitsItsCooldown()
    {
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.8f);
        yield return Ready(goblin);
        Assert.IsTrue(Arena.SkillsAvailable, "no class chosen: the Warrior's skills are there");
        float before = goblin.Health, skillVigor = Player.SkillVigor.Current, stamina = Player.Vigor.Current;
        yield return Press(Key.Digit1);
        yield return WaitUntil(() => goblin.Health < before, 1.5f, "Tajo Ancho lands");
        Assert.AreEqual(skillVigor - SkillCatalog.Warrior[0].Cost, Player.SkillVigor.Current, 0.5f, "paid its SkillVigor");
        Assert.AreEqual(stamina, Player.Vigor.Current, 0.01f, "skills never spend stamina");
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "the slash ends");
        float spent = Player.SkillVigor.Current;
        yield return Press(Key.Digit1);
        Assert.Greater(Player.Skills.CooldownLeft(0, Time.timeAsDouble), 0, "on cooldown");
        Assert.GreaterOrEqual(Player.SkillVigor.Current, spent - 0.01f, "refused: nothing paid");
        Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current);
    }

    // The Marksman's build puts its skills on the bar; key 2 with a bow: Abanico de Flechas hurts the goblin in front, which
    // up close may take more than one of its arrows.
    [UnityTest]
    public IEnumerator Key2WithABowLoosesAFanThatHitsTheEnemyInFront()
    {
        Arena.UseBuild(StatRules.Suggested(AdventurerClass.Marksman, SkillTuning.UnlockLevels[4]), "tirador", AdventurerClass.Marksman);
        Arena.SelectLoadout(3, 0);
        Assert.AreSame(SkillCatalog.Marksman, Player.Skills.Slots);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.8f);
        yield return Ready(goblin);
        float before = goblin.Health, skillVigor = Player.SkillVigor.Current, stamina = Player.Vigor.Current;
        int hits = Player.Hits;
        yield return Press(Key.Digit2);
        yield return WaitUntil(() => goblin.Health < before, 2, "the fan lands: " + string.Join(" | ", Arena.Notes));
        Assert.AreEqual(skillVigor - SkillCatalog.Marksman[1].Cost, Player.SkillVigor.Current, 0.5f, "paid its SkillVigor");
        Assert.AreEqual(stamina, Player.Vigor.Current, 0.01f, "skills never spend stamina");
        yield return Wait(1);
        Assert.GreaterOrEqual(Player.Hits, hits + 1, "at least one arrow of the fan landed");
    }

    // The Sorcerer's build puts its skills on the bar; key 2 with a focus: Barrera de Mago raises a barrier worth its share of
    // max mana and spends its 25 mana.
    [UnityTest]
    public IEnumerator Key2WithAFocusRaisesTheMageBarrier()
    {
        Arena.UseBuild(StatRules.Suggested(AdventurerClass.Sorcerer, SkillTuning.UnlockLevels[4]), "hechicero", AdventurerClass.Sorcerer);
        Arena.SelectLoadout(4, 0);
        Assert.AreSame(SkillCatalog.Sorcerer, Player.Skills.Slots);
        float mana = Player.Mana.Current, vigor = Player.Vigor.Current, health = Player.Health;
        Assert.IsFalse(Player.Barrier.Active);
        yield return Press(Key.Digit2);
        yield return WaitUntil(() => Player.Barrier.Active, 2, "Barrera de Mago goes up: " + string.Join(" | ", Arena.Notes));
        Assert.AreEqual(Player.Mana.Max * BarrierTuning.MageBarrierManaPercent / 100f, Player.Barrier.Points, 0.5f, "30 % of max mana");
        Assert.AreEqual(BarrierTuning.MageBarrierSeconds, Player.Barrier.Seconds, 1f);
        Assert.AreEqual(mana - SkillCatalog.Sorcerer[1].Cost, Player.Mana.Current, 0.5f, "paid its mana");
        Assert.AreEqual(vigor, Player.Vigor.Current, 0.01f, "vigor untouched");
        // Damage goes to the barrier before health.
        float points = Player.Barrier.Points;
        Player.HurtForTest(10);
        Assert.AreEqual(points - 10, Player.Barrier.Points, 0.01f);
        Assert.AreEqual(health, Player.Health, 0.01f, "health untouched under the barrier");
    }

    // A non-interrupting hit during a cast hurts the player without cutting the cast: arcane_orb still lands.
    [UnityTest]
    public IEnumerator ANonInterruptingHitDoesNotCutArcaneOrbCast()
    {
        Arena.UseBuild(StatRules.Suggested(AdventurerClass.Sorcerer, SkillTuning.UnlockLevels[4]), "hechicero", AdventurerClass.Sorcerer);
        Arena.SelectLoadout(4, 0);
        Assert.AreSame(SkillCatalog.Sorcerer, Player.Skills.Slots);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Daggers), 1.2f);
        yield return Ready(goblin);
        float beforeGoblin = goblin.Health, beforePlayer = Player.Health;
        yield return Press(Key.Digit4);
        Assert.IsNotNull(Player.Cast, "arcane_orb started");
        Assert.AreEqual("arcane_orb", Player.Cast.Recipe.Id);
        goblin.ForceAttack(0);
        yield return WaitUntil(() => Player.Health < beforePlayer, 2, "the goblin's hit lands during the cast");
        Assert.AreEqual(DefenceResult.Hit, Player.LastDefence);
        Assert.IsNotNull(Player.Cast, "a non-interrupting hit keeps the cast going");
        yield return WaitUntil(() => goblin.Health < beforeGoblin, 3, "arcane_orb still lands: " + string.Join(" | ", Arena.Notes));
    }

    // A bow is drawn with the right button held: a left click alone looses nothing; drawn, a click looses one arrow, and the
    // next needs the right button let go and held again.
    [UnityTest]
    public IEnumerator ABowLoosesOnlyWhenDrawnAndOneArrowPerDraw()
    {
        Arena.SelectLoadout(3, 0);
        Assert.IsTrue(Player.Loadout.Draws);
        int shots = 0;
        Player.Swung += (hand, heavy) => shots++;
        float draw = CombatRules.DrawTime(Player.DrawSpeed);
        yield return Click();
        yield return Wait(0.3f);
        Assert.AreEqual(0, shots, "a click without a draw looses nothing");
        Assert.IsTrue(Arena.Notes.Any(n => n.StartsWith("tensa")), string.Join(" | ", Arena.Notes));

        // Early release before full draw drops without firing.
        RightButton(true);
        yield return Wait(draw * 0.4f);
        RightButton(false);
        yield return Wait(0.1f);
        Assert.AreEqual(0, shots, "releasing before the draw is full looses nothing");

        // Full draw + left click cancels the shot without firing.
        RightButton(true);
        yield return WaitUntil(() => Player.Drawn, draw + 0.5f, "drawn");
        yield return Click();
        yield return Wait(0.1f);
        RightButton(false);
        yield return Wait(0.1f);
        Assert.AreEqual(0, shots, "left click while drawn cancels the shot");

        // Full draw + release right button looses one arrow.
        RightButton(true);
        yield return WaitUntil(() => Player.Drawn, draw + 0.5f, "drawn to fire");
        int arrows = Object.FindObjectsByType<Projectile>().Length;
        RightButton(false);
        yield return WaitUntil(() => shots == 1, 0.5f, "drawn, releasing right button looses an arrow");
        Assert.Greater(Object.FindObjectsByType<Projectile>().Length, arrows, "an arrow flies");
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "idle after shot");

        // Second draw + release looses the second arrow.
        RightButton(true);
        yield return WaitUntil(() => Player.Drawn, draw + 1, "drawn again");
        RightButton(false);
        yield return WaitUntil(() => shots == 2, 0.5f, "the second draw looses its arrow");
        yield return null;
    }

    [UnityTest]
    public IEnumerator AShamanForcedToCastASkillSpendsItsMana()
    {
        var spec = EnemyGenerator.Shaman(1);
        var shaman = SpawnInFront(spec, 4f);
        yield return Ready(shaman);
        var skill = spec.Skills[0];
        float manaBefore = shaman.Mana.Current;
        Assert.AreEqual(ShamanTuning.Mana, manaBefore, 1e-4f);
        shaman.ForceAttack(2);
        Assert.AreEqual(EnemyState.Windup, shaman.State);
        Assert.AreEqual(skill.Id, shaman.Attack.Id);
        Assert.AreEqual(manaBefore - skill.Cost, shaman.Mana.Current, 0.1f);
        yield return WaitUntil(() => shaman.State == EnemyState.Engage, 5, "the cast finishes");
    }

    // Combo index of the shaman's Arcane Orb (skills start at combo 2); its first skill is now the instant barrier.
    static int OrbCombo(EnemySpec spec) => 2 + System.Array.FindIndex(spec.Skills, k => k.Id == "arcane_orb");

    [UnityTest]
    public IEnumerator ALightHitDuringAShamansCastWindupDoesNotInterruptIt()
    {
        var spec = EnemyGenerator.Shaman(1);
        var shaman = SpawnInFront(spec, 1.5f);
        yield return Ready(shaman);
        shaman.ForceAttack(OrbCombo(spec));
        Assert.AreEqual(EnemyState.Windup, shaman.State);
        var casting = shaman.Attack;
        Assert.IsTrue(casting.Cast);
        // The shaman opens under a barrier (ShamanTuning.OpeningBarrier), which takes the light hit before its health.
        float barrierBefore = shaman.Barrier.Points, hpBefore = shaman.Health;
        Assert.AreEqual(ShamanTuning.OpeningBarrier, barrierBefore, 1e-3f);
        Player.LookAt(shaman.Center);
        yield return Click();
        yield return WaitUntil(() => shaman.Barrier.Points < barrierBefore || shaman.Health < hpBefore, 1, "the light hit lands");
        Assert.AreEqual(EnemyState.Windup, shaman.State, "a light flinching hit does not cut the cast");
        Assert.AreSame(casting, shaman.Attack, "still winding up the same attack");
    }

    [UnityTest]
    public IEnumerator ASilencingHitCutsArcaneOrbCastWithLoss()
    {
        Arena.UseBuild(StatRules.Suggested(AdventurerClass.Sorcerer, SkillTuning.UnlockLevels[4]), "hechicero", AdventurerClass.Sorcerer);
        Arena.SelectLoadout(4, 0);
        float manaBefore = Player.Mana.Current;
        yield return Press(Key.Digit4);
        Assert.IsNotNull(Player.Cast, "arcane_orb started");
        Assert.AreEqual("arcane_orb", Player.Cast.Recipe.Id);
        float manaSpent = manaBefore - SkillCatalog.Sorcerer[3].Cost;
        Assert.AreEqual(manaSpent, Player.Mana.Current, 0.5f);

        var silence = new EnemyAttack { Id = "test_silence", Damage = 5, Interrupts = true };
        Player.ReceiveAttack(null, silence, silence.Damage, false, Player.transform.position + Player.Forward);

        Assert.IsNull(Player.Cast, "silence cancels the cast");
        Assert.AreEqual(ArenaPlayer.Action.Stagger, Player.Current);
        Assert.AreEqual(manaSpent, Player.Mana.Current, 0.5f, "mana stays spent");
        Assert.Greater(Player.Skills.CooldownLeft(3, Time.timeAsDouble), 0, "slot stays on cooldown");
        Assert.IsTrue(Arena.Notes.Any(n => n.EndsWith(": silenciado")), string.Join(" | ", Arena.Notes));
    }

    [UnityTest]
    public IEnumerator AShoveCutsArcaneOrbCastAndRefundsManaAndCooldown()
    {
        Arena.UseBuild(StatRules.Suggested(AdventurerClass.Sorcerer, SkillTuning.UnlockLevels[4]), "hechicero", AdventurerClass.Sorcerer);
        Arena.SelectLoadout(4, 0);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 1.5f);
        yield return Ready(goblin);
        float manaBefore = Player.Mana.Current;
        yield return Press(Key.Digit4);
        Assert.IsNotNull(Player.Cast, "arcane_orb started");
        Assert.AreEqual("arcane_orb", Player.Cast.Recipe.Id);
        Assert.Less(Player.Mana.Current, manaBefore);

        var push = new EnemyAttack { Id = "test_shove", Damage = 5, Knockback = true, Power = 100 };
        Player.ReceiveAttack(goblin, push, push.Damage, false, goblin.transform.position);

        Assert.IsNull(Player.Cast, "shove cuts the cast");
        Assert.AreEqual(ArenaPlayer.Action.Idle, Player.Current);
        Assert.AreEqual(manaBefore, Player.Mana.Current, 0.5f, "mana refunded");
        Assert.AreEqual(0, Player.Skills.CooldownLeft(3, Time.timeAsDouble), 1e-4f, "slot ready again");
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains("casteo cortado")), string.Join(" | ", Arena.Notes));
    }

    [UnityTest]
    public IEnumerator ABrokenPoiseDoesNotCutAShamansCast() // expectation changed: broken poise is a short flinch now, not a stun
    {
        var spec = EnemyGenerator.Shaman(1);
        var shaman = SpawnInFront(spec, 1.4f);
        yield return Ready(shaman);
        var skill = spec.Skills[0];
        float manaBefore = shaman.Mana.Current;
        shaman.ForceAttack(2);
        Assert.AreEqual(EnemyState.Windup, shaman.State);
        Assert.AreEqual(manaBefore - skill.Cost, shaman.Mana.Current, 0.5f);

        shaman.TakeBlow(new Blow(15, DamageKind.Blunt, Element.None, 0, 2, true, 0), Player.transform.position, false);

        Assert.IsTrue(shaman.Alive);
        Assert.AreEqual(EnemyState.Windup, shaman.State, "an ordinary blow, even one that breaks poise, never cuts a cast");
        Assert.AreEqual(skill.Id, shaman.Attack.Id);
        Assert.AreEqual(manaBefore - skill.Cost, shaman.Mana.Current, 0.5f, "mana stays spent");
    }

    [UnityTest]
    public IEnumerator ASilencingSkillHitDuringAShamansCastWindupKeepsManaSpent()
    {
        var spec = EnemyGenerator.Shaman(1);
        var shaman = SpawnInFront(spec, 1.4f);
        yield return Ready(shaman);
        Player.UseSkillSet(new[]
        {
            new SkillRecipe { Id = "test_silence", Shape = SkillShape.Melee, Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(30), SkillEffect.Silence() }, Cost = 10, Prep = 0, Cooldown = 4 },
        });
        var skill = spec.Skills[OrbCombo(spec) - 2];
        float manaBefore = shaman.Mana.Current;
        shaman.ForceAttack(OrbCombo(spec));
        Assert.AreEqual(EnemyState.Windup, shaman.State);
        Assert.AreEqual(manaBefore - skill.Cost, shaman.Mana.Current, 0.5f);

        yield return Press(Key.Digit1);
        yield return WaitUntil(() => shaman.State == EnemyState.Flinch, 1.5f, "silenced into Flinch");

        Assert.IsNull(shaman.Attack);
        Assert.LessOrEqual(shaman.Mana.Current, manaBefore - skill.Cost + 2f, "mana stays spent");
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains(": silenciado")), string.Join(" | ", Arena.Notes));
        yield return WaitUntil(() => shaman.State == EnemyState.Engage, 1.5f, "flinch ends");
        shaman.ForceAttack(OrbCombo(spec));
        Assert.AreNotEqual(EnemyState.Windup, shaman.State, "combo stays on cooldown");
    }

    sealed class ZeroRandom : System.Random
    {
        protected override double Sample() => 0;
    }

    [UnityTest]
    public IEnumerator AShamanWithAgileTongueWindsUpACastFaster()
    {
        var skill = SkillCatalog.Sorcerer[0]; // magic_darts
        var plainSpec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Seed = 1, Skills = new[] { skill } };
        var agileSpec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Seed = 1, Skills = new[] { skill }, Passives = new[] { PassiveId.AgileTongue } };

        var plain = SpawnInFront(plainSpec, 4f);
        yield return Ready(plain);
        plain.ForceAttack(2);
        Assert.AreEqual(EnemyState.Windup, plain.State);
        float plainWindup = plain.TimeToStrike;

        Arena.Clear();
        var agile = SpawnInFront(agileSpec, 4f);
        yield return Ready(agile);
        agile.ForceAttack(2);
        Assert.AreEqual(EnemyState.Windup, agile.State);
        float agileWindup = agile.TimeToStrike;

        float expectedFactor = new PassiveCombat(agileSpec.PassiveBuild).SkillPrepFactor;
        Assert.Less(agileWindup, plainWindup, "AgileTongue shortens the cast wind-up");
        Assert.AreEqual(plainWindup * expectedFactor, agileWindup, 1e-3f);
        Assert.IsTrue(Arena.Notes.Any(n => n.Contains(DisplayText.Of(PassiveId.AgileTongue))), "spawn log names the passive");
    }

    [UnityTest]
    public IEnumerator AShamanWithColdMindWhoseRngPassesIsNotSilenced()
    {
        var skill = SkillCatalog.Sorcerer[3]; // arcane_orb
        var spec = new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Focus, Seed = 1, Skills = new[] { skill }, Passives = new[] { PassiveId.ColdMind } };
        var shaman = SpawnInFront(spec, 1.4f);
        yield return Ready(shaman);
        shaman.Rng = new ZeroRandom();
        Player.UseSkillSet(new[]
        {
            new SkillRecipe { Id = "test_silence", Shape = SkillShape.Melee, Motion = SkillMotion.Basic, Effects = new[] { SkillEffect.Damage(30), SkillEffect.Silence() }, Cost = 10, Prep = 0, Cooldown = 4 },
        });
        shaman.ForceAttack(2);
        Assert.AreEqual(EnemyState.Windup, shaman.State);
        var casting = shaman.Attack;
        float hpBefore = shaman.Health;

        yield return Press(Key.Digit1);
        yield return WaitUntil(() => shaman.Health < hpBefore, 1.5f, "the silence skill hit lands");

        Assert.AreEqual(EnemyState.Windup, shaman.State, "ColdMind resists the silence and keeps the cast going");
        Assert.AreSame(casting, shaman.Attack);
        Assert.IsFalse(Arena.Notes.Any(n => n.Contains(": silenciado")), string.Join(" | ", Arena.Notes));
    }

    [UnityTest]
    public IEnumerator APartyKillsAPassiveGoblinWithoutThePlayerDoingAnything()
    {
        yield return Press(Key.P);
        Assert.AreEqual(2, Arena.Party.Length, "P spawns two companions");
        Assert.IsTrue(Arena.Party.All(c => c && c.Alive && c.Ally));
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 5f);
        Time.timeScale = 3;
        yield return WaitUntil(() => !goblin.Alive, 20, "the party kills the passive goblin");
        Time.timeScale = 1;
        Assert.IsFalse(goblin.Alive);
        Assert.AreEqual(Player.MaxHealth, Player.Health, "the idle player's health never drops");
        Assert.AreEqual(0, Arena.TokensTaken, "companions take no player attack tokens");
    }

    [UnityTest]
    public IEnumerator APlayerBasicSwingDoesNotHurtACompanionInFront()
    {
        Arena.SpawnParty(new[]
        {
            new Duelist { Class = AdventurerClass.Warrior, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Warrior, AllyTuning.DefaultLevel), Skilled = true },
        });
        var companion = Arena.Party[0];
        var at = Player.transform.position + Player.Forward * 1.3f;
        companion.transform.position = new Vector3(at.x, 0, at.z);
        yield return Ready(companion);
        float before = companion.Health;
        yield return Click();
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "the swing ends");
        Assert.AreEqual(before, companion.Health, "a player swing never reduces a companion's health");
        Assert.AreEqual(0, Player.Hits, "the swing lands no hit on a companion");
    }

    [UnityTest]
    public IEnumerator AHostileGoblinWithOnlyACompanionInReachDamagesTheCompanionNotThePlayer()
    {
        Player.Teleport(new Vector3(-9f, 0, -9f));
        Arena.SpawnParty(new[]
        {
            new Duelist { Class = AdventurerClass.Warrior, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Warrior, AllyTuning.DefaultLevel), Skilled = true },
        });
        var companion = Arena.Party[0];
        companion.Passive = true;
        companion.transform.position = new Vector3(5f, 0, 5f);
        var goblin = Arena.Spawn(Goblin(GoblinWeapon.Club), new Vector3(5f, 0, 6.4f));
        yield return Ready(companion);
        yield return Ready(goblin);
        float before = companion.Health;
        Time.timeScale = 3;
        yield return WaitUntil(() => companion.Health < before, 15, "the hostile goblin damages the companion");
        Time.timeScale = 1;
        Assert.AreSame(companion, goblin.Foe);
        Assert.Less(companion.Health, before);
        Assert.AreEqual(Player.MaxHealth, Player.Health, "the faraway player takes no damage");
        Assert.AreEqual(0, Arena.TokensTaken, "a hostile targeting a companion holds no player attack token");
    }

    [UnityTest]
    public IEnumerator HealerCompanionFiresLightGreenBasicBoltWhenOutOfManaAndWhenChased()
    {
        Arena.SpawnParty(new[]
        {
            new Duelist { Class = AdventurerClass.Healer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Healer, AllyTuning.DefaultLevel), Skilled = true },
        });
        var companion = Arena.Party[0];
        companion.transform.position = new Vector3(0f, 0f, -6f);
        var goblin = Arena.Spawn(Goblin(GoblinWeapon.Club), new Vector3(0f, 0f, 10f));
        goblin.Passive = true;
        yield return Ready(companion);
        yield return Ready(goblin);

        companion.Mana.Spend(companion.Mana.Current, Time.timeAsDouble);
        float before = goblin.Health;
        bool sawBolt = false;
        Color seenColor = Color.black;
        yield return WaitUntil(() =>
        {
            if (!sawBolt)
            {
                var bolt = Object.FindAnyObjectByType<Projectile>();
                if (bolt != null)
                {
                    var mr = bolt.GetComponentInChildren<MeshRenderer>();
                    if (mr != null) { seenColor = mr.sharedMaterial.color; sawBolt = true; }
                }
            }
            return goblin.Health < before;
        }, 10, "out-of-mana healer companion fires basic bolt and damages target");

        Assert.IsTrue(sawBolt, "a projectile should have been observed in flight");
        Assert.AreEqual(CombatFx.HealTint.r, seenColor.r, 0.05f);
        Assert.AreEqual(CombatFx.HealTint.g, seenColor.g, 0.05f);
        Assert.AreEqual(CombatFx.HealTint.b, seenColor.b, 0.05f);
        Assert.Less(goblin.Health, before);

        // When chased inside RetreatRange (< 6 m) with 0 mana, the companion still fires basic bolts while backing off.
        companion.Mana.Spend(companion.Mana.Current, Time.timeAsDouble);
        goblin.transform.position = companion.transform.position + companion.Facing * 3f;
        float startChasedDist = Vector3.Distance(companion.transform.position, goblin.transform.position);
        float beforeChased = goblin.Health;
        yield return WaitUntil(() => goblin.Health < beforeChased && Vector3.Distance(companion.transform.position, goblin.transform.position) > startChasedDist + 0.5f,
            10, "chased healer companion fires basic bolt and retreats");
        Assert.Less(goblin.Health, beforeChased);
        Assert.Greater(Vector3.Distance(companion.transform.position, goblin.transform.position), startChasedDist + 0.5f);
    }

    [UnityTest]
    public IEnumerator ElementalHealerSceptreKeepsElementColorAndNpcHealerAlwaysHoldsSceptre()
    {
        // Crystal description and NPC duelist/companion focus weapons reflect Sceptre (never off-hand Reliquary).
        Assert.IsTrue(DisplayText.ClassWeapon(AdventurerClass.Healer).StartsWith("Símbolo sagrado"), DisplayText.ClassWeapon(AdventurerClass.Healer));
        var prevLang = GameSettings.LanguageOverrideForTest;
        try
        {
            GameSettings.LanguageOverrideForTest = GameLanguage.English;
            Assert.IsTrue(DisplayText.ClassWeapon(AdventurerClass.Healer).StartsWith("Holy symbols"), DisplayText.ClassWeapon(AdventurerClass.Healer));
        }
        finally { GameSettings.LanguageOverrideForTest = prevLang; }

        var healerDuelist = new Duelist { Class = AdventurerClass.Healer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Healer, AllyTuning.DefaultLevel), Skilled = true };
        var spec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(healerDuelist), Duelist = healerDuelist, Seed = 1 };
        for (int seed = 0; seed < 20; seed++)
        {
            var (main, off) = GoblinBody.Weapons(spec, seed);
            Assert.AreEqual(WeaponType.Sceptre, main.Type, $"seed {seed}");
            Assert.AreNotEqual(Handedness.OffHandOnly, main.Hands, $"seed {seed}");
            Assert.IsNull(off);
        }

        // An elemental Sceptre (e.g. Fire/Ice/Lightning) keeps its element color rather than HealTint.
        Weapon elemSceptre = null;
        for (int i = 1; i < 6000; i++)
        {
            var w = WeaponGenerator.Generate(WeaponFamily.HolySymbol, 7919 * i, null, Rarity.Rare);
            if (w.Type == WeaponType.Sceptre && w.Effects.Exists(e => e.type <= 2)) { elemSceptre = w; break; }
        }
        Assert.IsNotNull(elemSceptre, "expected an elemental sceptre");
        var loadout = new Loadout(elemSceptre);
        var expectedColor = CombatFx.ElementColor(loadout.MainProfile.Element);

        Player.Equip(loadout);
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 12f);
        yield return Ready(goblin);
        Player.LookAt(goblin.Center);

        float before = goblin.Health;
        yield return Click();
        bool sawBolt = false;
        Color seenColor = Color.black;
        yield return WaitUntil(() =>
        {
            if (!sawBolt)
            {
                var b = Object.FindAnyObjectByType<Projectile>();
                if (b != null)
                {
                    var mr = b.GetComponentInChildren<MeshRenderer>();
                    if (mr != null) { seenColor = mr.sharedMaterial.color; sawBolt = true; }
                }
            }
            return goblin.Health < before;
        }, 4, "elemental sceptre bolt lands");
        Assert.IsTrue(sawBolt);
        Assert.AreEqual(expectedColor.r, seenColor.r, 0.05f);
        Assert.AreEqual(expectedColor.g, seenColor.g, 0.05f);
        Assert.AreEqual(expectedColor.b, seenColor.b, 0.05f);
    }

    [UnityTest]
    public IEnumerator PlayerSceptreFiresLightGreenBasicAndChargedBoltsWithLowerDamageThanStaff()
    {
        Weapon PlainOf(WeaponFamily f, WeaponType t)
        {
            for (int i = 1; i < 4000; i++)
            {
                var w = WeaponGenerator.Generate(f, 7919 * i, null, Rarity.Common);
                if (w.Type == t && w.Effects.Count == 0 && w.Hands != Handedness.OffHandOnly) return w;
            }
            Assert.Fail($"missing plain {t}");
            return null;
        }

        var sceptre = PlainOf(WeaponFamily.HolySymbol, WeaponType.Sceptre);
        var staff = PlainOf(WeaponFamily.Staff, WeaponType.Staff);
        staff.Damage = sceptre.Damage;

        Player.Equip(new Loadout(sceptre));
        var goblin = SpawnInFront(Goblin(GoblinWeapon.Club), 12f);
        yield return Ready(goblin);
        Player.LookAt(goblin.Center);

        Player.Rng = new System.Random(1);
        float beforeSceptreBasic = goblin.Health;
        yield return Click();
        bool sawBasic = false;
        Color basicColor = Color.black;
        yield return WaitUntil(() =>
        {
            if (!sawBasic)
            {
                var b = Object.FindAnyObjectByType<Projectile>();
                if (b != null)
                {
                    var mr = b.GetComponentInChildren<MeshRenderer>();
                    if (mr != null) { basicColor = mr.sharedMaterial.color; sawBasic = true; }
                }
            }
            return goblin.Health < beforeSceptreBasic;
        }, 4, "sceptre basic bolt lands");
        Assert.IsTrue(sawBasic);
        Assert.AreEqual(CombatFx.HealTint.r, basicColor.r, 0.05f);
        Assert.AreEqual(CombatFx.HealTint.g, basicColor.g, 0.05f);
        Assert.AreEqual(CombatFx.HealTint.b, basicColor.b, 0.05f);
        float sceptreBasicDmg = beforeSceptreBasic - goblin.Health;
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "basic ends");

        float beforeSceptreCharged = goblin.Health;
        yield return Hold(CombatTuning.HoldThreshold + CombatTuning.ChargeTime + 0.1f);
        bool sawCharged = false;
        Color chargedColor = Color.black;
        yield return WaitUntil(() =>
        {
            if (!sawCharged)
            {
                var b = Object.FindAnyObjectByType<Projectile>();
                if (b != null)
                {
                    var mr = b.GetComponentInChildren<MeshRenderer>();
                    if (mr != null) { chargedColor = mr.sharedMaterial.color; sawCharged = true; }
                }
            }
            return goblin.Health < beforeSceptreCharged;
        }, 4, "sceptre charged bolt lands");
        Assert.IsTrue(sawCharged);
        Assert.AreEqual(CombatFx.HealTint.g, chargedColor.g, 0.05f);
        Assert.Greater(chargedColor.g, chargedColor.b + 0.2f);
        float sceptreChargedDmg = beforeSceptreCharged - goblin.Health;
        Assert.Greater(sceptreChargedDmg, sceptreBasicDmg * 2f);
        yield return WaitUntil(() => Player.Current == ArenaPlayer.Action.Idle, 2, "charged ends");

        Player.Equip(new Loadout(staff));
        Player.LookAt(goblin.Center);
        Player.Rng = new System.Random(1);
        float beforeStaffBasic = goblin.Health;
        yield return Click();
        yield return WaitUntil(() => goblin.Health < beforeStaffBasic, 4, "staff basic bolt lands");
        float staffBasicDmg = beforeStaffBasic - goblin.Health;

        Assert.Less(sceptreBasicDmg, staffBasicDmg);
    }
}

// From the guild to the arena with K and back: the guild boots again from its save.
public class ArenaRoundTripTests : GuildSceneFixture
{
    [UnityTest]
    public IEnumerator KTakesTheBossToTheArenaAndBackToTheGuild()
    {
        var names = Game.Guild.Adventurers.Select(a => a.Name).ToList();
        yield return Press(Key.K);
        float until = Time.realtimeSinceStartup + 20;
        while (!Object.FindAnyObjectByType<ArenaBootstrap>() && Time.realtimeSinceStartup < until) yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual(ArenaBootstrap.SceneName, SceneManager.GetActiveScene().name);
        Assert.IsNotNull(Object.FindAnyObjectByType<ArenaBootstrap>(), "the arena booted");
        Assert.IsNull(Object.FindAnyObjectByType<GuildBootstrap>(), "the guild is gone");
        Assert.IsNull(Object.FindAnyObjectByType<Territory>());
        Assert.IsNotNull(Object.FindAnyObjectByType<ArenaBootstrap>().Player);

        yield return Press(Key.K);
        until = Time.realtimeSinceStartup + 20;
        while (!Object.FindAnyObjectByType<GuildBootstrap>() && Time.realtimeSinceStartup < until) yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual("SampleScene", SceneManager.GetActiveScene().name);
        Assert.IsNull(Object.FindAnyObjectByType<ArenaBootstrap>());
        var guild = Object.FindAnyObjectByType<GuildBootstrap>();
        Assert.IsNotNull(guild, "the guild booted again");
        Assert.IsNotNull(Object.FindAnyObjectByType<Territory>(), "and its territory");
        Assert.IsNotNull(guild.Guild);
        CollectionAssert.AreEqual(names, guild.Guild.Adventurers.Select(a => a.Name).ToList(), "the same adventurers, loaded from the save");
        Assert.Greater(Object.FindObjectsByType<AdventurerNpc>().Length, 0);
    }
}
