using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// A full iron plate set, for the tests that look at plated adventurers (nobody has one for free since 2026-11-29).
public static class TestArmour
{
    public static Adventurer Plated(this Adventurer a)
    {
        foreach (var slot in ArmouryTuning.BuyOrder) a.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Plate, Rarity.Common, 1);
        return a;
    }

    public static List<GearItemData> PlateData() => Enumerable.Range(0, GearTuning.SlotCount)
        .Select(i => new GearItemData { Kind = GearKind.Armour, Slot = (GearSlot)i, Weight = Armour.Plate, Rarity = Rarity.Common, Seed = 1 }).ToList();
}

// The shop counter's armour: the tab before and after the Crown's pack, a viewer's adventurer asking for a piece, buying it and
// being redrawn, a rejection, and the system's line for a find. Screens at 1080p and 720p go to docs/galeria/tienda_equipo.
public class ArmouryPlayTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "tienda_equipo"));
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [UnityTest, Timeout(300000)]
    public IEnumerator AViewersAdventurerQueuesForItsChestPieceAndWearsItAtOnce()
    {
        yield return BootWith(copper: 500, pack: true, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, Copper = 390, ViewerId = "tobias" },
            new AdventurerData { Name = "Mira", Class = AdventurerClass.Warrior, Gender = Gender.Female, Level = 1, Water = 1 },
        });
        var guild = Game.Guild;
        var tobias = guild.Adventurers.Single(a => a.Name == "Tobias");
        var npc = Npcs().Single(n => n.Data == tobias);
        Assert.IsEmpty(PlatesOf(npc), "a Knight arrives in the uniform");
        tobias.ArmourAtHome = true; // else civil clothes in the guild (author, 2026-12-28)
        yield return WaitForAsker(npc);
        yield return Press(Key.E);
        Assert.IsTrue(Game.TradeNoteShown);
        var offer = Game.PendingTradeOffer;
        Assert.IsNotNull(offer.Armour, $"it asks for {string.Join(", ", offer.Items)} at {offer.Price}");
        Assert.AreEqual(GearSlot.Chest, offer.Armour.Slot);
        yield return Screens("pedido_mostrador");
        int till = guild.Copper;
        var figureBefore = npc.Figure;
        var humanBefore = npc.Figure.Human;
        yield return Press(Key.E);
        Assert.IsFalse(Game.TradeNoteShown);
        Assert.AreEqual(offer.Armour.Seed, tobias.Armour[(int)GearSlot.Chest].Seed); // the offer is renewed every frame
        Assert.AreEqual(390 - offer.Price, tobias.Copper);
        Assert.AreEqual(till + offer.Price - Kingdoms.ApplySaleTax(guild.Kingdom, offer.Price), guild.Copper);
        yield return null;
        yield return null;
        Assert.AreSame(figureBefore, npc.Figure, "equipping bought armour never destroys the NPC figure");
        Assert.AreSame(humanBefore, npc.Figure.Human, "equipping bought armour keeps the existing VRoid HumanBody");
        CollectionAssert.Contains(PlatesOf(npc), "peto_placas_m");
        CollectionAssert.DoesNotContain(PlatesOf(npc), "grebas_m");
        Assert.IsFalse(Worn(npc).Any(n => n.StartsWith("uniforme_arriba")), "the plate covers the uniform's top");
        Assert.IsTrue(Worn(npc).Any(n => n.StartsWith("uniforme_pantalon")), "and the rest of the uniform stays");
        Assert.IsTrue(Log.Any(l => l.StartsWith(SpanishText.Polish($"El Jefe le vendió un peto de hierro (Común) a {npc.Data.ShownName}"))));
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator ARejectedViewersAdventurerStaysWithoutThePieceAndMayBeCalledAway()
    {
        yield return BootWith(copper: 500, pack: true, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, Copper = 390, ViewerId = "tobias" },
        });
        var tobias = Game.Guild.Adventurers.Single(a => a.Name == "Tobias");
        var npc = Npcs().Single(n => n.Data == tobias);
        yield return WaitForAsker(npc);
        yield return Press(Key.E);
        yield return Press(Key.Q);
        Assert.IsTrue(Log.Any(l => l == SpanishText.Polish($"El Jefe rechazó la compra de {npc.Data.ShownName}")));
        Assert.AreEqual((390, 0), (tobias.Copper, tobias.Armour.Count(p => p != null)));
        Assert.AreNotEqual(npc, Game.TradeAsker);
        // Half a day later it asks again; a !mision of its viewer takes it out of the line.
        Game.Guild.DayTime += Guild.DaySeconds * 0.45;
        ((Dictionary<Adventurer, double>)typeof(GuildBootstrap).GetField("tradeAskCooldownUntil", Any).GetValue(Game)).Clear();
        yield return WaitForAsker(npc);
        typeof(GuildBootstrap).GetMethod("OnChat", Any).Invoke(Game, new object[] { "tobias", "tobias", "!mision" });
        yield return null;
        yield return null;
        Assert.AreEqual(AdventurerNpc.State.ToBoard, npc.Current);
        Assert.AreNotEqual(npc, Game.TradeAsker);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureTheArmourTabAndTheAnnouncements()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI is not drawn in batch mode");
        yield return BootWith(copper: 1500, pack: false, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, ViewerId = "tobias" },
        });
        var guild = Game.Guild;
        typeof(GuildBootstrap).GetMethod("OpenShowcaseMenu", Any).Invoke(Game, null);
        var tab = typeof(GuildBootstrap).GetField("counterMenuTab", Any);
        tab.SetValue(Game, System.Enum.Parse(tab.FieldType, "Armour"));
        yield return Screens("pestana_antes_del_pack");
        Assert.IsTrue(guild.BuyCrownArmourPack());
        typeof(GuildBootstrap).GetField("armourWeightShown", Any).SetValue(Game, 3);
        yield return Screens("pestana_hierro");
        typeof(GuildBootstrap).GetField("armourWeightShown", Any).SetValue(Game, 1);
        yield return Screens("pestana_cuero");
        guild.ArmourStorage.Add(GearItem.OfArmour(GearSlot.Head, Armour.Plate, Rarity.Uncommon, 5));
        guild.ArmourStorage.Add(GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Epic, 6));
        guild.PutArmourOnSale(guild.ArmourStorage[0], guild.SuggestedArmourPrice(guild.ArmourStorage[0]));
        typeof(GuildBootstrap).GetField("goodsScroll", Any).SetValue(Game, new Vector2(0, 10000));
        yield return Screens("pestana_almacen");
        typeof(GuildBootstrap).GetMethod("CloseShowcaseMenu", Any).Invoke(Game, null);

        // The system's lines for what two adventurers brought back.
        var tobias = guild.Adventurers[0];
        var finds = typeof(GuildBootstrap).GetMethod("Finds", BindingFlags.NonPublic | BindingFlags.Static);
        var tell = typeof(GuildBootstrap).GetMethod("TellFinds", Any);
        var chest = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Common, 1);
        tobias.Armour[(int)GearSlot.Chest] = chest;
        var axe = WeaponGenerator.Generate(WeaponFamily.Axe, 5, null, Rarity.Uncommon);
        tobias.Equip(axe);
        var mission = new Mission("Encargo de prueba", Rank.F, false, 10);
        string told = (string)tell.Invoke(Game, new[] { tobias, finds.Invoke(null, new object[] { tobias, axe, chest }), mission });
        Assert.IsTrue(Log.Any(l => l == SpanishText.Polish($"{tobias.ShownName} encontró un peto de hierro (Común) y se lo puso")), string.Join("\n", Log));
        typeof(GuildBootstrap).GetMethod("ReportToViewer", Any).Invoke(Game, new object[] { tobias, mission, MissionResult.Success, 1, Rank.F, told, null });
        yield return Screens("anuncio");
        typeof(GuildBootstrap).GetField("inspectedNpc", Any).SetValue(Game, Npcs().Single(n => n.Data == tobias));
        yield return Screens("ficha");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator BossWearsEquippedArmourInWorldAndNpcRedressKeepsBodyFast()
    {
        yield return BootWith(copper: 500, pack: true, new[]
        {
            new AdventurerData { Name = "Dorian", Class = AdventurerClass.Thief, Level = 5, Water = 1 },
            new AdventurerData { Name = "Lyra", Class = AdventurerClass.Sorcerer, Gender = Gender.Female, Level = 5, Water = 1 },
        });
        var guild = Game.Guild;
        guild.PlayerLook = new CharacterLook
        {
            Name = "Jefe",
            Female = false,
            Values = new Dictionary<string, int> { ["height"] = 50, ["muscle"] = 60, ["hair_style"] = 1, ["skin_color"] = 1, ["hair_color"] = 1, ["eye_color"] = 1 },
        };
        void SpawnBoss() => typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", Any).Invoke(Game, null);
        void RefreshBoss() => typeof(GuildBootstrap).GetMethod("RefreshPlayerClothes", Any).Invoke(Game, null);
        AdventurerFigure BossFig() => (AdventurerFigure)typeof(GuildBootstrap).GetField("playerFigure", Any).GetValue(Game);
        List<string> BossWorn() => BossFig().Armour.Renderers.Where(r => r).Select(r => r.name).ToList();

        SpawnBoss();
        yield return null;
        Assert.IsNotNull(BossFig());
        foreach (var a in guild.Adventurers) a.ArmourAtHome = true;

        // 1. Boss equips Plate chest -> visually rendered on playerFigure in the guild world.
        guild.PlayerGear.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Plate, Rarity.Common, 1);
        RefreshBoss();
        yield return null;
        Assert.IsFalse(BossWorn().Contains("peto_placas_m"), "civil clothes in the guild until the Boss chooses otherwise");
        Game.ChooseArmourAtHome(true);
        yield return null;
        CollectionAssert.Contains(BossWorn(), "peto_placas_m");

        // 2. Boss switches to Leather Zarza chest + boots -> visually rendered on playerFigure AND inventory preview.
        guild.PlayerGear.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Rare, 2);
        guild.PlayerGear.Armour[(int)GearSlot.Feet] = GearItem.OfArmour(GearSlot.Feet, Armour.Leather, Rarity.Rare, 2);
        RefreshBoss();
        yield return null;
        Assert.IsTrue(BossWorn().Any(n => n.StartsWith("cuero_pecho_zarza_s")), string.Join(", ", BossWorn()));
        Assert.IsTrue(BossWorn().Any(n => n.StartsWith("cuero_botas_zarza_s")), string.Join(", ", BossWorn()));

        // 3. NPC equips heavy Cloth robe and male Leather set in-place without destroying figure/HumanBody and without a 1-2s freeze.
        var lyraNpc = Npcs().Single(n => n.Data.Name == "Lyra");
        var lyraFig = lyraNpc.Figure;
        var lyraBody = lyraFig.Human;
        lyraNpc.Data.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Cloth, Rarity.Uncommon, 0);
        yield return null; // first load warms asset cache
        Assert.AreSame(lyraFig, lyraNpc.Figure);
        Assert.AreSame(lyraBody, lyraNpc.Figure.Human);
        Assert.IsTrue(Worn(lyraNpc).Any(n => n.StartsWith("vestido_maga") || n.StartsWith("tunica_maga") || n.StartsWith("maga_comun")), string.Join(", ", Worn(lyraNpc)));

        var clock = System.Diagnostics.Stopwatch.StartNew();
        lyraNpc.Figure.Redress(lyraNpc.Data);
        clock.Stop();
        Assert.Less(clock.Elapsed.TotalMilliseconds, 250.0, $"Warm Cloth redress took {clock.Elapsed.TotalMilliseconds:F1} ms");

        var dorianNpc = Npcs().Single(n => n.Data.Name == "Dorian");
        var dorianFig = dorianNpc.Figure;
        var dorianBody = dorianFig.Human;
        dorianNpc.Data.Armour[(int)GearSlot.Chest] = GearItem.OfArmour(GearSlot.Chest, Armour.Leather, Rarity.Rare, 1);
        dorianNpc.Data.Armour[(int)GearSlot.Legs] = GearItem.OfArmour(GearSlot.Legs, Armour.Leather, Rarity.Uncommon, 1);
        yield return null;
        Assert.AreSame(dorianFig, dorianNpc.Figure);
        Assert.AreSame(dorianBody, dorianNpc.Figure.Human);
        Assert.IsTrue(Worn(dorianNpc).Any(n => n.StartsWith("cuero_pecho_zarza_s")), string.Join(", ", Worn(dorianNpc)));

        clock.Restart();
        dorianNpc.Figure.Redress(dorianNpc.Data);
        clock.Stop();
        Assert.Less(clock.Elapsed.TotalMilliseconds, 250.0, $"Warm male Leather redress took {clock.Elapsed.TotalMilliseconds:F1} ms");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator CivilClothesInTheGuildArmourToLeaveOnAMission()
    {
        yield return BootWith(copper: 500, pack: false, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, ViewerId = "tobias", Armour = TestArmour.PlateData() },
        });
        var npc = Npcs().Single(n => n.Data.Name == "Tobias");
        yield return null;
        Assert.IsEmpty(PlatesOf(npc), "in the hall, his uniform");

        npc.Data.Civil[(int)GearSlot.Chest] = GearItem.OfGarment(GearSlot.Chest, 0, 0);
        yield return null;
        yield return null;
        CollectionAssert.Contains(Worn(npc), GarmentStyles.Piece(GearSlot.Chest, 0, false) + "_m", "his own shirt instead of the uniform's top");
        Assert.IsFalse(Worn(npc).Any(n => n.StartsWith("uniforme_arriba")));

        Shoot(npc, "civil");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 3; i++)
            foreach (bool armoured in new[] { true, false })
            {
                clock.Restart();
                npc.Figure.Redress(npc.Data, armoured);
                Debug.Log($"[wardrobe] {(armoured ? "armour on" : "armour off")}, time {i + 1}: {clock.Elapsed.TotalMilliseconds:F0} ms");
                yield return null;
            }

        npc.Depart(new Mission("Encargo de prueba", Rank.F, false, 10), 2f);
        yield return null;
        yield return null;
        Assert.IsTrue(npc.ChangingClothes, "he puts the armour on before he leaves");
        Assert.IsEmpty(PlatesOf(npc), "not all at once");
        float until = Time.time + 400;
        Assert.IsNull(Game.Guild.HomeOf(npc.Data), "no house: he dresses in the hall");
        var seen = new List<int>();
        float nextShot = 0f;
        while (npc.ChangingClothes && Time.time < until)
        {
            Assert.AreEqual(AdventurerNpc.State.ToDoor, npc.Current);
            int plates = PlatesOf(npc).Count;
            if (seen.Count == 0 || seen[seen.Count - 1] != plates) { seen.Add(plates); nextShot = Time.time + 0.6f; }
            if (nextShot > 0f && Time.time > nextShot) { Shoot(npc, "vestirse_" + seen.Count); nextShot = 0f; }
            if (npc.Visible && plates > 0) Assert.AreNotEqual(GuildPlan.Outside, GuildHall.NodeAt(npc.transform.position), "in the hall");
            yield return null;
        }
        Assert.GreaterOrEqual(seen.Count, 4, "legs, chest and helmet, one after the other: " + string.Join(", ", seen));
        yield return null;
        yield return null;
        CollectionAssert.Contains(PlatesOf(npc), "peto_placas_m", "the armour goes on to leave");
        Shoot(npc, "sale_de_mision");
        Time.timeScale = 10;
        while (npc.Current != AdventurerNpc.State.Returning && Time.time < until) yield return null;
        Time.timeScale = 1;
        Assert.AreEqual(AdventurerNpc.State.Returning, npc.Current);
        CollectionAssert.Contains(PlatesOf(npc), "peto_placas_m", "and he comes back in it");
        Time.timeScale = 10;
        while (npc.Current == AdventurerNpc.State.Returning && Time.time < until) yield return null;
        Time.timeScale = 1;
        yield return null;
        yield return null;
        Assert.IsFalse(PlatesOf(npc).Contains("peto_placas_m"), "civil clothes once inside");
    }

    // Approved as a group: who has a house dresses in it, who has none in the hall, and they all leave together.
    [UnityTest, Timeout(300000)]
    public IEnumerator AGroupDressesAtHomeOrInTheHallAndLeavesTogether()
    {
        yield return BootWith(copper: 500, pack: false, new[]
        {
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, ViewerId = "tobias", Armour = TestArmour.PlateData() },
            new AdventurerData { Name = "Mira", Class = AdventurerClass.Warrior, Gender = Gender.Female, Level = 1, Water = 1, ViewerId = "mira", Armour = TestArmour.PlateData() },
            new AdventurerData { Name = "Bruno", Class = AdventurerClass.Thief, Level = 1, Water = 1, ViewerId = "bruno" },
        }, new HomeData { Owner = 0, Plot = 2, Stage = HomeStage.Cottage, Seed = 5 });
        for (int i = 0; i < 90; i++) yield return null; // the town is laid out
        var names = new[] { "Tobias", "Mira", "Bruno" };
        var group = names.Select(x => Npcs().Single(n => n.Data.Name == x)).ToList();
        AdventurerNpc tobias = group[0], mira = group[1];
        yield return Accept(group);

        Time.timeScale = 4;
        bool atHome = false, inHall = false;
        float until = Time.time + 400;
        while (group.All(n => n.Mission == null) && Time.time < until)
        {
            atHome |= tobias.ChangingClothes && !tobias.Visible;
            inHall |= mira.ChangingClothes && PlatesOf(mira).Count > 0;
            Assert.IsTrue(mira.Visible, "nobody without a house goes in anywhere");
            yield return null;
        }
        Time.timeScale = 1;
        Debug.Log($"[wardrobe] the group left after {Time.time - (until - 400):F0} s");
        Assert.IsTrue(atHome, "Tobias dressed in his house");
        Assert.IsTrue(inHall, "Mira dressed in the hall");
        Assert.IsTrue(group.All(n => n.Mission != null && n.Current == AdventurerNpc.State.ToDoor), "all leave together: " + string.Join(", ", group.Select(n => n.Current)));
        Assert.IsFalse(group.Any(n => n.ChangingClothes));
        foreach (var n in new[] { tobias, mira }) Assert.IsTrue(PlatesOf(n).Any(x => x.StartsWith("peto_") || x.StartsWith("placas_pecho_")), n.Data.Name + " in armour: " + string.Join(", ", PlatesOf(n)));
        Assert.Less(group.Max(n => Vector3.Distance(n.transform.position, group[0].transform.position)), 8f, "from the square");
        Shoot(tobias, "grupo_tobias");
        Shoot(mira, "grupo_mira");

        // Halfway through, called away at once: the armour is on and nobody stays behind.
        foreach (var n in group) { n.Mission = null; n.Rest(); }
        Time.timeScale = 10;
        until = Time.time + 400;
        while (group.Any(n => n.Current == AdventurerNpc.State.Returning) && Time.time < until) yield return null;
        Time.timeScale = 1;
        yield return null;
        yield return null;
        yield return null;
        Assert.IsEmpty(PlatesOf(tobias), "called off: civil again once inside");
        yield return Accept(group);
        Time.timeScale = 4;
        until = Time.time + 400;
        while (!(tobias.ChangingClothes && !tobias.Visible) && Time.time < until) yield return null;
        Time.timeScale = 1;
        Assert.IsFalse(tobias.Visible, "inside his house");
        tobias.Depart(new Mission("Encargo de prueba", Rank.F, false, 10), 2f);
        yield return null;
        yield return null;
        yield return null;
        Assert.IsTrue(tobias.Visible);
        Assert.IsFalse(tobias.ChangingClothes);
        Assert.IsTrue(PlatesOf(tobias).Any(x => x.StartsWith("peto_placas")), "in armour already");
        Time.timeScale = 10;
        until = Time.time + 200;
        while (tobias.Current == AdventurerNpc.State.ToDoor && Time.time < until) yield return null;
        Time.timeScale = 1;
        Assert.AreEqual(AdventurerNpc.State.OnMission, tobias.Current, "he reaches the gate from his house");
    }

    IEnumerator Accept(List<AdventurerNpc> group)
    {
        var type = typeof(GuildBootstrap).GetNestedType("CounterRequest", Any);
        object req = System.Activator.CreateInstance(type, true);
        var mission = new Mission("Encargo de prueba", Rank.F, false, 10);
        Game.Guild.Reserved.Add(mission); // its paper is at the counter
        type.GetField("Mission").SetValue(req, mission);
        type.GetField("Duration").SetValue(req, 60f);
        ((List<AdventurerNpc>)type.GetField("Party").GetValue(req)).AddRange(group);
        typeof(GuildBootstrap).GetMethod("Approve", Any).Invoke(Game, new[] { req, false });
        yield return null;
        yield return null;
        Assert.IsTrue(group[0].ChangingClothes, "the leader goes to change at once");
        Assert.IsEmpty(PlatesOf(group[0]));
    }

    // The Boss accepts: his own armour goes on there and then, his companion's before following him; called off, both take it off.
    [UnityTest, Timeout(300000)]
    public IEnumerator TheBossAndHisCompanionDressForTheirOuting()
    {
        yield return BootWith(copper: 500, pack: false, new[]
        {
            new AdventurerData { Name = "Mira", Class = AdventurerClass.Warrior, Gender = Gender.Female, Level = 1, Water = 1, Armour = TestArmour.PlateData() },
            new AdventurerData { Name = "Tobias", Class = AdventurerClass.Knight, Level = 1, Water = 1, ViewerId = "tobias", Armour = TestArmour.PlateData() },
        });
        var guild = Game.Guild;
        guild.PlayerLook = new CharacterLook
        {
            Name = "Jefe", Values = new Dictionary<string, int> { ["height"] = 50, ["muscle"] = 60, ["hair_style"] = 1, ["skin_color"] = 1, ["hair_color"] = 1, ["eye_color"] = 1 },
        };
        foreach (var slot in ArmouryTuning.BuyOrder) guild.PlayerGear.Armour[(int)slot] = GearItem.OfArmour(slot, Armour.Plate, Rarity.Common, 1);
        typeof(GuildBootstrap).GetMethod("SpawnPlayerBody", Any).Invoke(Game, null);
        yield return null;
        bool BossArmoured() => ((AdventurerFigure)typeof(GuildBootstrap).GetField("playerFigure", Any).GetValue(Game)).Armour?.Renderers.Any(r => r && r.name == "peto_placas_m") == true;
        Assert.IsFalse(BossArmoured());

        // !armadura, as its viewer types it.
        var tobias = Npcs().Single(n => n.Data.Name == "Tobias");
        yield return null;
        Assert.IsEmpty(PlatesOf(tobias));
        foreach (bool shown in new[] { true, false })
        {
            typeof(GuildBootstrap).GetMethod("ToggleArmourAtHome", Any).Invoke(Game, new object[] { "tobias", tobias });
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(shown, PlatesOf(tobias).Contains("peto_placas_m"), "!armadura");
        }

        var mira = Npcs().Single(n => n.Data.Name == "Mira");
        mira.HoldForInvite(5f);
        Mission mission = null;
        for (int seed = 1; seed <= 250 && mission == null; seed++)
        {
            var candidate = guild.Job(Rank.F, "Encargo de prueba", night: false, rng: new System.Random(seed));
            if (ErrandBoardTuning.IsPlayableErrand(candidate)) guild.Board.Add(mission = candidate);
        }
        Assert.IsNotNull(mission, "an errand to go on");
        Game.PrepareOutingForTest(mission, mira);
        Assert.IsNotNull(Game.PreparedOuting);
        yield return null;
        yield return null;
        Assert.IsTrue(BossArmoured(), "the Boss is in armour as soon as he accepts");
        Assert.AreEqual(AdventurerNpc.State.Escorting, mira.Current);
        Assert.IsTrue(mira.ChangingClothes);
        float until = Time.time + 60;
        while (mira.ChangingClothes && Time.time < until) yield return null;
        yield return null;
        yield return null;
        Assert.IsTrue(PlatesOf(mira).Any(x => x.StartsWith("peto_") || x.StartsWith("placas_pecho_")));
        typeof(GuildBootstrap).GetMethod("CancelPreparedOuting", Any).Invoke(Game, null);
        yield return null;
        yield return null;
        Assert.IsFalse(BossArmoured(), "called off: civil again");
        Time.timeScale = 10;
        until = Time.time + 200;
        while (mira.Current == AdventurerNpc.State.Returning && Time.time < until) yield return null;
        Time.timeScale = 1;
        yield return null;
        yield return null;
        yield return null;
        Assert.IsEmpty(PlatesOf(mira));
    }

    // Logs/screenshots/ropero: the whole figure from the front.
    static void Shoot(AdventurerNpc npc, string name)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "ropero"));
        Directory.CreateDirectory(dir);
        var cam = new GameObject("cam").AddComponent<Camera>();
        var target = new RenderTexture(600, 900, 24);
        var image = new Texture2D(600, 900, TextureFormat.RGB24, false);
        var body = npc.Figure.Human.transform;
        Vector3 middle = body.position + Vector3.up * 0.9f;
        cam.transform.position = middle + body.forward * 2.6f;
        cam.transform.LookAt(middle);
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 1.9f; // past the furniture in between
        cam.targetTexture = target;
        cam.Render();
        RenderTexture.active = target;
        image.ReadPixels(new Rect(0, 0, 600, 900), 0, 0);
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), image.EncodeToJPG(90));
        cam.targetTexture = null;
        Object.Destroy(cam.gameObject);
        Object.Destroy(target);
        Object.Destroy(image);
    }

    IEnumerator BootWith(int copper, bool pack, AdventurerData[] adventurers, params HomeData[] homes)
    {
        foreach (var a in adventurers) { a.Hunger = NeedsTuning.Full; a.Thirst = NeedsTuning.Full; }
        Saves.Json = SaveFormat.Write(new SaveData
        {
            Version = SaveFormat.Version, TutorialStep = TutorialStep.Done, Copper = copper, Day = 1, CrownArmourPack = pack, ReceptionistDismissed = true,
            DayTime = Guild.TimeAt(Guild.BedHour(new Adventurer(adventurers[0].Name)) + 11), Adventurers = adventurers.ToList(), Homes = homes.ToList(),
        });
        yield return BootScene();
        foreach (var a in Game.Guild.Adventurers)
            if (System.Array.TrueForAll(adventurers, x => x.Name != a.Name)) a.Copper = 0; // whoever is summoned meanwhile must not queue at the shop ahead of the test's adventurer
        Assert.IsFalse(Game.Guild.ReceptionistHired);
        if (pack) // on the counter: the Crown's pieces are no longer endless
            foreach (var piece in Guild.CrownPackPieces().Where(p => p.Weight == Armour.Plate))
                Game.Guild.ArmourSaleList.Add(new ArmourOffer { Piece = piece, Price = Game.Guild.SuggestedArmourPrice(piece) });
    }

    IEnumerator WaitForAsker(AdventurerNpc npc)
    {
        var counter = Game.ShopCounterPiece;
        PutBossAt(counter.TransformPoint(new Vector3(0f, 1.1f, 1.1f)));
        Vector3 look = counter.position - Boss.transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f) Boss.transform.rotation = Quaternion.LookRotation(look);
        Time.timeScale = 20;
        float until = Time.time + 400;
        while (!(Game.TradeAsker == npc && npc.AtPlotSpot) && Time.time < until) yield return null;
        Time.timeScale = 1;
        Assert.IsTrue(Game.TradeAsker == npc && npc.AtPlotSpot, $"{npc.name} asks at the shop counter (it is {npc.Current})");
    }

    static List<string> Worn(AdventurerNpc npc) => npc.Figure.Armour.Renderers.Where(r => r).Select(r => r.name).ToList();
    static List<string> PlatesOf(AdventurerNpc npc) => Worn(npc).Where(n => !n.StartsWith("uniforme") && !n.StartsWith(GarmentStyles.LinenShirt)).ToList(); // his civil clothes aside

    IEnumerator Screens(string name)
    {
        if (Application.isBatchMode) yield break;
        Directory.CreateDirectory(Folder);
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "QA");
#endif
            for (int i = 0; i < 5; i++) yield return null;
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Folder, $"{name}_{h}.png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
