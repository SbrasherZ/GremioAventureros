using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// For review by eye, in Logs/screenshots/adventurers: every class in a line-up of six seeds armed across the rarities
// (front and back), adventurers walking in a furnished hall, a party lined up at the counter, and a close-up of held weapons.
// Fails on blank or magenta shots, and on a held weapon that sinks into the floor.
public class AdventurerGalleryTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "screenshots", "adventurers"));
    static readonly Vector3 Stage = new Vector3(0, 400, 0); // high above the guild: nothing else in the frame
    static readonly Color Background = new Color(0.2f, 0.21f, 0.24f);
    readonly List<string> problems = new List<string>();

    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureClassLineups()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12); // the sun at noon, not the new game's dawn
        yield return null;
        Directory.CreateDirectory(Folder); // overwritten, not emptied: the other tests of this class write here too
        var set = StageSet();
        const int Width = 1500, Height = 640;
        foreach (AdventurerClass c in Enum.GetValues(typeof(AdventurerClass)))
        {
            var figures = new List<GameObject>();
            for (int i = 0; i < 6; i++)
            {
                var a = Armed(c, i);
                figures.Add(Stand(a, Stage + new Vector3((i - 2.5f) * 1.05f, 0, 0), 162));
            }
            yield return null;
            var front = Shot($"{c}_front", Stage + new Vector3(0, 1.45f, -6.2f), Stage + new Vector3(0, 1.0f, 0), 26, Width, Height);
            foreach (var f in figures) f.GetComponent<AdventurerFigure>().FaceNow(-22);
            var back = Shot($"{c}_back", Stage + new Vector3(0, 1.45f, -6.2f), Stage + new Vector3(0, 1.0f, 0), 26, Width, Height);
            var sheet = new Texture2D(Width, Height * 2, TextureFormat.RGBA32, false);
            sheet.SetPixels(0, Height, Width, Height, front.GetPixels());
            sheet.SetPixels(0, 0, Width, Height, back.GetPixels());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Folder, $"{(int)c:00}_{c}.png"), sheet.EncodeToPNG());
            foreach (var t in new[] { front, back, sheet }) Object.Destroy(t);
            foreach (var f in figures)
            {
                CheckFloor(f, Stage.y);
                var fig = f.GetComponent<AdventurerFigure>();
                Debug.Log($"[QA] figure {f.name}: height {fig.Height:0.00} m, top {fig.Top:0.00} m, {f.GetComponentsInChildren<Renderer>().Length} renderers, "
                    + $"{f.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh.triangles.Length / 3)} triangles");
                Object.Destroy(f);
            }
            yield return null;
        }
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Long VRoid hair (lacio_cintura, despeinado_largo: grown copies) from behind: standing, then mid-walk, then right after a sharp turn, so the
    // springs show swing and the colliders keep the strands off the shoulders. Also measures the spring cost per figure.
    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureLongHairSwingFromBehind()
    {
        problems.Clear();
        Time.timeScale = 0; // the figures and springs are stepped by hand below
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        var set = StageSet();
        const float Dt = 1f / 60f;
        var figures = new List<GameObject>();
        var springs = new List<HairSpring>();
        for (int i = 0; i < 2; i++)
        {
            var a = new Adventurer(i == 0 ? "Shino" : "Fumi", Rank.C) { Class = AdventurerClass.Sorcerer, Gender = i == 0 ? Gender.Female : Gender.Male };
            var go = Stand(a, Stage + new Vector3((i - 0.5f) * 1.4f, 0, 0), 0);
            go.GetComponentInChildren<HumanBody>().SetHair(i == 0 ? "lacio_cintura" : "despeinado_largo");
            var spring = go.GetComponentInChildren<HairSpring>();
            if (spring == null) problems.Add($"{a.Name}: long hair has no HairSpring");
            else springs.Add(spring);
            figures.Add(go);
        }
        yield return null;
        void Step(Vector3 move)
        {
            foreach (var f in figures)
            {
                f.transform.position += move;
                f.GetComponent<AdventurerFigure>().Tick(Dt, null, false);
            }
            foreach (var s in springs) s.Simulate(Dt);
        }
        for (int i = 0; i < 30; i++) Step(Vector3.zero); // settle at rest
        var cam = Stage + new Vector3(0, 1.5f, -3.2f);
        var shots = new List<Texture2D> { Shot("hair_rest", cam, Stage + new Vector3(0, 1.3f, 0), 34, 800, 640) };
        for (int i = 0; i < 40; i++) Step(new Vector3(0, 0, 1.4f * Dt)); // walking away from the camera
        shots.Add(Shot("hair_walk", cam + new Vector3(0, 0, 0.93f), Stage + new Vector3(0, 1.3f, 0.93f), 34, 800, 640));
        for (int i = 0; i < 12; i++) Step(new Vector3(1.4f * Dt, 0, 0)); // sharp turn to the right
        shots.Add(Shot("hair_turn", cam + new Vector3(0.39f, 0, 0.93f), Stage + new Vector3(0.39f, 1.3f, 0.93f), 34, 800, 640));

        var sheet = new Texture2D(800 * shots.Count, 640, TextureFormat.RGBA32, false);
        for (int i = 0; i < shots.Count; i++) sheet.SetPixels(800 * i, 0, 800, 640, shots[i].GetPixels());
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, "pelo_largo_fisica.png"), sheet.EncodeToPNG());
        foreach (var t in shots) Object.Destroy(t);
        Object.Destroy(sheet);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        const int Steps = 600;
        for (int i = 0; i < Steps; i++) foreach (var s in springs) s.Simulate(Dt);
        Debug.Log($"[QA] hair spring lacio_cintura + despeinado_largo: {sw.Elapsed.TotalMilliseconds * 1000 / (Steps * Math.Max(1, springs.Count)):0.0} us per figure per step");
        foreach (var f in figures) Object.Destroy(f);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Creator hair length bars (HumanBody.Apply hair_bangs/sides/back/locks): the same hairs at 0, 50 and 100, front and back.
    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureHairLengthBars()
    {
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        var set = StageSet();
        var bodies = new List<GameObject>();
        int[] values = { 0, 50, 100 };
        string[] hairs = { "lacio_largo", "flequillo" };
        for (int h = 0; h < hairs.Length; h++)
            for (int v = 0; v < values.Length; v++)
            {
                var holder = new GameObject($"hair {hairs[h]} {values[v]}");
                holder.transform.position = Stage + new Vector3((h * 3 + v - 2.5f) * 0.7f, 0, 0);
                holder.transform.rotation = Quaternion.Euler(0, 180, 0);
                var body = HumanBody.Create(holder.transform, h == 0);
                var look = new CharacterLook { Female = h == 0 };
                foreach (var id in new[] { "hair_bangs", "hair_sides", "hair_back", "hair_locks" }) look.Set(id, values[v]);
                body.SetHair(hairs[h]);
                body.Apply(look, HumanBody.BaseSkinTone, new Color(0.35f, 0.22f, 0.14f), Color.blue);
                bodies.Add(holder);
            }
        yield return null;
        var cam = Stage + new Vector3(0, 1.35f, -5.4f);
        var front = Shot("hair_lengths_front", cam, Stage + new Vector3(0, 1.2f, 0), 30, 1500, 640);
        foreach (var b in bodies) b.transform.rotation = Quaternion.identity;
        var back = Shot("hair_lengths_back", cam, Stage + new Vector3(0, 1.2f, 0), 30, 1500, 640);
        var sheet = new Texture2D(1500, 1280, TextureFormat.RGBA32, false);
        sheet.SetPixels(0, 640, 1500, 640, front.GetPixels());
        sheet.SetPixels(0, 0, 1500, 640, back.GetPixels());
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, "pelo_barras_largo.png"), sheet.EncodeToPNG());
        foreach (var t in new[] { front, back, sheet }) Object.Destroy(t);
        foreach (var b in bodies) Object.Destroy(b);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
    }

    // Head accessories (HeadAccessories): each on the hair it came from, then two at once on a hair they were not cut from.
    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureHeadAccessories()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        var set = StageSet();
        var bodies = new List<GameObject>();
        var looks = new List<(string hair, string[] accessories, bool female)>();
        foreach (var e in HeadAccessories.All) looks.Add((e.Styles[0], new[] { e.Id }, true));
        looks.Add(("despeinado", new[] { "vincha_gato", "horquilla" }, false));
        for (int i = 0; i < looks.Count; i++)
        {
            var holder = new GameObject($"accessory {i}");
            holder.transform.position = Stage + new Vector3((i - (looks.Count - 1) / 2f) * 0.75f, 0, 0);
            holder.transform.rotation = Quaternion.Euler(0, 200, 0);
            var body = HumanBody.Create(holder.transform, looks[i].female);
            body.SetHair(looks[i].hair);
            body.SetAccessories(looks[i].accessories);
            body.Apply(new CharacterLook { Female = looks[i].female }, HumanBody.BaseSkinTone, new Color(0.3f, 0.2f, 0.14f), Color.blue);
            if (body.Accessories.Count != looks[i].accessories.Length)
                problems.Add($"{looks[i].hair}: {body.Accessories.Count} of {looks[i].accessories.Length} accessories shown");
            bodies.Add(holder);
        }
        yield return null;
        float width = looks.Count * 0.75f;
        var cam = Stage + new Vector3(0, 1.55f, -width * 1.35f);
        var front = Shot("accessories_front", cam, Stage + new Vector3(0, 1.45f, 0), 22, 1800, 520);
        foreach (var b in bodies) b.transform.rotation = Quaternion.Euler(0, 20, 0);
        var back = Shot("accessories_back", cam, Stage + new Vector3(0, 1.45f, 0), 22, 1800, 520);
        var sheet = new Texture2D(1800, 1040, TextureFormat.RGBA32, false);
        sheet.SetPixels(0, 520, 1800, 520, front.GetPixels());
        sheet.SetPixels(0, 0, 1800, 520, back.GetPixels());
        sheet.Apply();
        File.WriteAllBytes(Path.Combine(Folder, "adornos.png"), sheet.EncodeToPNG());
        foreach (var t in new[] { front, back, sheet }) Object.Destroy(t);
        foreach (var b in bodies) Object.Destroy(b);
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // Accessories weighted onto HairJoint-* bones follow the worn hair of their own style, and fall back to Head otherwise.
    [UnityTest, Timeout(60000)]
    public IEnumerator AccessoriesFollowTheHairTheyWereCutFrom()
    {
        GameObject matchHolder = null, mismatchHolder = null;
        try
        {
            matchHolder = new GameObject("acc_match");
            var matchBody = HumanBody.Create(matchHolder.transform, true);
            matchBody.SetHair("melena");
            matchBody.SetAccessories(new[] { "cinta" });

            mismatchHolder = new GameObject("acc_mismatch");
            var mismatchBody = HumanBody.Create(mismatchHolder.transform, true);
            mismatchBody.SetHair("lacio_largo");
            mismatchBody.SetAccessories(new[] { "horquilla" });

            yield return null;

            SkinnedMeshRenderer AccessoryOf(HumanBody b) =>
                b.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Single(r => r != b.HairRenderer && r != b.SkinRenderer);

            var cinta = AccessoryOf(matchBody);
            var melenaBones = new HashSet<Transform>(matchBody.HairRenderer.bones);
            Assert.IsTrue(cinta.bones.Any(b => b != null && b.name.StartsWith("HairJoint-", StringComparison.Ordinal) && melenaBones.Contains(b)),
                "cinta on melena should share at least one HairJoint-* bone with the hair");

            var horquilla = AccessoryOf(mismatchBody);
            var lacioBones = new HashSet<Transform>(mismatchBody.HairRenderer.bones);
            Assert.IsFalse(horquilla.bones.Any(b => b == null),
                "horquilla on lacio_largo should have no null bones");
            Assert.IsFalse(horquilla.bones.Any(b => b.name.StartsWith("HairJoint-", StringComparison.Ordinal) && lacioBones.Contains(b)),
                "horquilla on lacio_largo should not share HairJoint-* bones with lacio_largo");
        }
        finally
        {
            if (matchHolder != null) Object.Destroy(matchHolder);
            if (mismatchHolder != null) Object.Destroy(mismatchHolder);
        }
    }

    // Two adventurers side by side, close, to see how weapons sit in the hands; then the same pair turned.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureHeldWeaponsCloseUp()
    {
        problems.Clear();
        Time.timeScale = 0;
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        Directory.CreateDirectory(Folder);
        var set = StageSet();
        var knight = new Adventurer("Rodrigo", Rank.C) { Class = AdventurerClass.Knight }.Plated();
        knight.Equip(Find(WeaponFamily.Sword, Rarity.Epic, w => w.Hands == Handedness.OneHanded && w.Type == WeaponType.Sword), Find(WeaponFamily.Shield, Rarity.Rare, w => w.Type == WeaponType.Shield));
        var warlock = new Adventurer("Nyx", Rank.B) { Class = AdventurerClass.Warlock, ViewerId = "nyx" };
        warlock.Equip(Find(WeaponFamily.Dagger, Rarity.Legendary, w => true), Find(WeaponFamily.DarkFocus, Rarity.Epic, w => w.Type == WeaponType.Totem));
        var marksman = new Adventurer("Tilda", Rank.D) { Class = AdventurerClass.Marksman };
        marksman.Equip(Find(WeaponFamily.Crossbow, Rarity.Rare, w => true));
        var brawler = new Adventurer("Kenji", Rank.E) { Class = AdventurerClass.Brawler };
        brawler.Equip(Find(WeaponFamily.Gauntlets, Rarity.Mythic, w => w.Type == WeaponType.Gauntlets));
        var figures = new List<GameObject>
        {
            Stand(knight, Stage + new Vector3(-0.55f, 0, 0), 170), Stand(warlock, Stage + new Vector3(0.55f, 0, 0), 190),
        };
        Draw(figures); // adventurers go about with their weapons put away since 2026-11-28: this test is about the hands
        yield return null;
        Save(Shot("closeup_1", Stage + new Vector3(0.25f, 1.4f, -3.1f), Stage + new Vector3(0, 1.08f, 0), 42, 1200, 900), "zz_closeup_knight_warlock");
        Hands("zz_hands_knight_warlock");
        foreach (var f in figures) Object.Destroy(f);
        figures = new List<GameObject> { Stand(marksman, Stage + new Vector3(-0.55f, 0, 0), 150), Stand(brawler, Stage + new Vector3(0.55f, 0, 0), 205) };
        Draw(figures);
        yield return null;
        Save(Shot("closeup_2", Stage + new Vector3(0.25f, 1.4f, -3.1f), Stage + new Vector3(0, 1.08f, 0), 42, 1200, 900), "zz_closeup_marksman_brawler");
        Hands("zz_hands_marksman_brawler");
        foreach (var f in figures) { CheckFloor(f, Stage.y); Object.Destroy(f); }

        // The repeating crossbow levelled, a grimoire in the hand and orbs on the palm.
        var sorcerer = new Adventurer("Lyra", Rank.C) { Class = AdventurerClass.Sorcerer };
        sorcerer.Equip(Find(WeaponFamily.Grimoire, Rarity.Epic, w => true), Find(WeaponFamily.Orb, Rarity.Rare, w => w.HeadShape == 0));
        var repeater = new Adventurer("Bram", Rank.D) { Class = AdventurerClass.Marksman };
        repeater.Equip(Find(WeaponFamily.RepeatingCrossbow, Rarity.Rare, w => true));
        var healer = new Adventurer("Elise", Rank.B) { Class = AdventurerClass.Healer };
        healer.Equip(Find(WeaponFamily.HolySymbol, Rarity.Rare, w => w.Type == WeaponType.Sceptre), Find(WeaponFamily.Orb, Rarity.Legendary, w => w.HeadShape == 1));
        var warlock2 = new Adventurer("Ren", Rank.E) { Class = AdventurerClass.Warlock };
        warlock2.Equip(Find(WeaponFamily.Grimoire, Rarity.Uncommon, w => true), Find(WeaponFamily.Orb, Rarity.Epic, w => w.HeadShape == 2));
        foreach (var (left, right, file) in new[] { (sorcerer, repeater, "zz_closeup_sorcerer_marksman_repeater"), (healer, warlock2, "zz_closeup_healer_warlock_orbs") })
        {
            figures = new List<GameObject> { Stand(left, Stage + new Vector3(-0.55f, 0, 0), 160), Stand(right, Stage + new Vector3(0.55f, 0, 0), 200) };
            Draw(figures);
            yield return null;
            Save(Shot(file, Stage + new Vector3(0.25f, 1.4f, -3.1f), Stage + new Vector3(0, 1.08f, 0), 42, 1200, 900), file);
            Hands(file.Replace("zz_closeup", "zz_hands"));
            foreach (var f in figures) { CheckFloor(f, Stage.y); Object.Destroy(f); }
        }
        foreach (var o in set) Object.Destroy(o);
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    static void Draw(List<GameObject> figures)
    {
        foreach (var f in figures)
        {
            var figure = f.GetComponent<AdventurerFigure>();
            figure.SetSheathed(false);
            figure.Tick(0, null, false);
        }
    }

    // The hands of the pair of CaptureHeldWeaponsCloseUp from near, front and from the outer side: how the fingers close on each grip.
    void Hands(string file)
    {
        foreach (var (x, who) in new[] { (-0.55f, "a"), (0.55f, "b") })
        {
            Save(Shot(file + who, Stage + new Vector3(x, 0.95f, -1.7f), Stage + new Vector3(x, 0.85f, 0), 26, 1200, 900), $"{file}_{who}_front");
            Save(Shot(file + who + "s", Stage + new Vector3(x + Mathf.Sign(x) * 1.6f, 0.95f, -0.6f), Stage + new Vector3(x, 0.85f, 0), 26, 1200, 900), $"{file}_{who}_side");
        }
    }

    // A furnished hall (through a save, as the game loads it) with a dozen adventurers of every class, by day: walking about,
    // then a party lined up at the counter waiting for the Boss (he stands behind it, so the receptionist leaves it to him).
    [UnityTest, Timeout(600000)]
    public IEnumerator CaptureAdventurersInTheHall()
    {
        problems.Clear();
        Directory.CreateDirectory(Folder);
        var save = ScreenshotTests.FurnishedSave(7);
        save.Day = 1;
        save.DayTime = Guild.TimeAt(10); // mid-morning light
        save.Adventurers = new List<AdventurerData>();
        string[] names = { "Aldric", "Mira", "Tobias", "Sen", "Kaede", "Haruto", "Lyra", "Dorian", "Yuki", "Bram", "Elise", "Ren", "Ana", "Bruno" };
        const int FirstViewer = 10; // the last four are viewers' adventurers, all of rank F: the party the test arranges
        for (int i = 0; i < names.Length; i++)
        {
            var a = Armed((AdventurerClass)(i % 8), i % 6);
            var rank = i >= FirstViewer ? Rank.F : (Rank)(i % 2);
            save.Adventurers.Add(new AdventurerData
            {
                Name = names[i], Class = a.Class, Rank = rank, Level = Adventurer.MinLevel(rank) + 3, ViewerId = i >= FirstViewer ? names[i].ToLowerInvariant() : null,
                Weapon = Data(a.MainHand), OffHand = Data(a.OffHand),
            });
        }
        Saves.Json = SaveFormat.Write(save);
        yield return BootScene();
        Time.timeScale = 20;
        yield return new WaitForSeconds(14);
        Time.timeScale = 0;
        yield return null;
        Save(Shot("hall_walking", new Vector3(-4.2f, 1.9f, -2.6f), new Vector3(1.5f, 1.2f, 3.5f), 55, 1600, 900), "hall_1_walking");
        Save(Shot("hall_low", new Vector3(4.5f, 1.6f, -3.1f), new Vector3(-2.0f, 1.1f, 0.5f), 55, 1600, 900), "hall_2_among_them");

        // The party is arranged, not hoped for: four viewers send their adventurers with !grupo to a rank F dungeon kept on the board
        // (asking again whenever they are back idle); the Boss turns down any party smaller than three (Q keeps its dungeon).
        var chat = new SimulatedChat();
        GuildBootstrap.ChatSource = chat;
        var viewers = names.Skip(FirstViewer).ToList();
        var asked = viewers.ToDictionary(v => v, _ => float.MinValue);
        var guild = Game.Guild;
        PutBossAt(AtCounter);
        Time.timeScale = 20;
        float end = Time.time + 400;
        bool held = false;
        while (!(Game.PartyClosed && Game.PartySize >= 3) && Time.time < end)
        {
            if (!guild.Board.Exists(m => m.IsDungeon && !m.IsAscension && !m.Night && m.Rank == Rank.F)) guild.Board.Add(guild.Dungeon(Rank.F, 1, "Limpiar mazmorra de rango F"));
            foreach (var v in viewers)
                if (Npcs().First(n => n.Data.Name == v).Current == AdventurerNpc.State.Idle && Time.time - asked[v] > 4)
                {
                    chat.Send(v, "!grupo");
                    asked[v] = Time.time;
                }
            yield return null;
            if (held) { KeysUp(); held = false; }
            else if (Game.PartyClosed && Game.PartySize < 3) { KeyDown(UnityEngine.InputSystem.Key.Q); held = true; }
        }
        if (held) KeysUp();
        if (!Game.PartyClosed) problems.Add("no party of 3 or more asked at the counter");
        yield return new WaitForSeconds(4); // they reach their places in the line
        Time.timeScale = 0;
        yield return null;
        Save(Shot("party_counter", new Vector3(1.2f, 1.75f, 1.8f), new Vector3(-1.0f, 1.1f, 5.5f), 50, 1600, 900), "hall_3_party_at_counter");
        Save(Shot("party_receptionist", new Vector3(1.8f, 1.85f, 7.1f), new Vector3(-1.2f, 1.0f, 4.2f), 58, 1600, 900), "hall_4_party_from_the_desk");
        Save(Shot("receptionist", new Vector3(-0.4f, 1.6f, 3.5f), new Vector3(GuildHall.ReceptionistSpot.x, 1.35f, GuildHall.ReceptionistSpot.z), 45, 1200, 900), "hall_5_receptionist");
        // The same hall in the evening and at night: the sun and the ambient light change with the day, the lamps grow stronger.
        foreach (var (at, name) in new[] { (19.5, "hall_6_evening"), (0.0, "hall_7_night") })
        {
            Game.Guild.DayTime = Guild.TimeAt(at);
            yield return null;
            Save(Shot(name, new Vector3(-4.2f, 1.9f, -2.6f), new Vector3(1.5f, 1.2f, 3.5f), 55, 1600, 900), name);
        }
        Time.timeScale = 1;
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // ---------- Helpers ----------

    // The weapons a class typically carries, one set per slot i (rarity i: Common to Mythic), and rank i for the plate.
    static Adventurer Armed(AdventurerClass c, int i)
    {
        var a = new Adventurer($"{DisplayText.Of(c)} {i + 1}", (Rank)i) { Class = c };
        var r = (Rarity)i;
        bool One(Weapon w) => w.Hands == Handedness.OneHanded;
        (Weapon, Weapon) Pair(WeaponFamily main, Func<Weapon, bool> mainOk, WeaponFamily? off = null, Func<Weapon, bool> offOk = null) =>
            (Find(main, r, mainOk), off is WeaponFamily f ? Find(f, (Rarity)Math.Max(0, i - 1), offOk ?? (w => true)) : null);
        var (m, o) = c switch
        {
            AdventurerClass.Warrior => i switch
            {
                0 => Pair(WeaponFamily.Sword, One), 1 => Pair(WeaponFamily.Axe, w => w.Type == WeaponType.GreatAxe), 2 => Pair(WeaponFamily.Katana, w => true),
                3 => Pair(WeaponFamily.Mace, w => w.Type == WeaponType.GreatHammer), 4 => Pair(WeaponFamily.Sword, w => w.Type == WeaponType.Greatsword),
                _ => Pair(WeaponFamily.Sword, One, WeaponFamily.Axe, One),
            },
            AdventurerClass.Knight => i switch
            {
                2 => Pair(WeaponFamily.Spear, w => true), 4 => Pair(WeaponFamily.Mace, One, WeaponFamily.Shield, w => w.Type == WeaponType.TowerShield),
                1 => Pair(WeaponFamily.Mace, One, WeaponFamily.Shield, w => w.Type == WeaponType.Buckler),
                _ => Pair(WeaponFamily.Sword, One, WeaponFamily.Shield, w => w.Type == WeaponType.Shield),
            },
            AdventurerClass.Brawler => i == 0 ? (null, null) : Pair(WeaponFamily.Gauntlets, w => w.HeadShape == i % 3),
            AdventurerClass.Thief => i switch
            {
                0 => Pair(WeaponFamily.Dagger, w => true), 1 => Pair(WeaponFamily.Dagger, w => true, WeaponFamily.Dagger), 2 => Pair(WeaponFamily.Rapier, w => true),
                3 => Pair(WeaponFamily.Rapier, w => true, WeaponFamily.Dagger), 4 => Pair(WeaponFamily.Dagger, w => true), _ => Pair(WeaponFamily.Rapier, w => true),
            },
            AdventurerClass.Marksman => Pair(i % 2 == 1 ? WeaponFamily.Crossbow : WeaponFamily.Bow, w => true),
            AdventurerClass.Sorcerer => Pair(i % 2 == 1 ? WeaponFamily.Wand : WeaponFamily.Staff, w => true),
            AdventurerClass.Warlock => i switch
            {
                0 => Pair(WeaponFamily.DarkFocus, w => w.Type == WeaponType.Totem), 1 => Pair(WeaponFamily.Staff, w => true),
                2 => Pair(WeaponFamily.Dagger, w => true, WeaponFamily.Orb), 3 => Pair(WeaponFamily.DarkFocus, w => w.Type == WeaponType.Totem),
                4 => Pair(WeaponFamily.Staff, w => true), _ => Pair(WeaponFamily.Dagger, w => true, WeaponFamily.Orb),
            },
            _ => i switch
            {
                0 => Pair(WeaponFamily.Mace, One, WeaponFamily.HolySymbol, w => w.Type == WeaponType.Reliquary), 1 => Pair(WeaponFamily.Staff, w => true),
                2 => Pair(WeaponFamily.HolySymbol, w => w.Type == WeaponType.Sceptre), 3 => Pair(WeaponFamily.Mace, One, WeaponFamily.HolySymbol, w => w.Type == WeaponType.Reliquary),
                4 => Pair(WeaponFamily.Staff, w => true), _ => Pair(WeaponFamily.HolySymbol, w => w.Type == WeaponType.Sceptre, WeaponFamily.HolySymbol, w => w.Type == WeaponType.Reliquary),
            },
        };
        if (m != null || o != null) a.Equip(m, o);
        return a;
    }

    static Weapon Find(WeaponFamily family, Rarity rarity, Func<Weapon, bool> ok)
    {
        for (int seed = 1; seed < 5000; seed++)
        {
            var w = WeaponGenerator.Generate(family, seed * 7919, null, rarity);
            if (ok(w)) return w;
        }
        throw new InvalidOperationException($"no {family} found");
    }

    static WeaponData Data(Weapon w) => w == null ? null : new WeaponData { Family = w.Family, BlueprintSeed = w.BlueprintSeed, ValueSeed = w.ValueSeed, Rarity = w.Rarity };

    // The uniform and what is worn over it, piece by piece: plate on both sexes, the robe, cloth and leather without a model.
    // Sheets (front and back) in docs/galeria/tienda_equipo.
    [UnityTest, Timeout(300000)]
    public IEnumerator CaptureWornArmour()
    {
        problems.Clear();
        Game.Guild.DayTime = Guild.TimeAt(12);
        yield return null;
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "tienda_equipo"));
        Directory.CreateDirectory(folder);
        var set = StageSet();
        var plateRow = new[]
        {
            System.Array.Empty<GearSlot>(), new[] { GearSlot.Chest }, new[] { GearSlot.Chest, GearSlot.Legs }, ArmouryTuning.BuyOrder,
        };
        var oddRow = new[] { new[] { GearSlot.Legs }, new[] { GearSlot.Feet }, new[] { GearSlot.Head }, new[] { GearSlot.Hands } };
        const int Width = 1800, Height = 1000;
        foreach (var gender in new[] { Gender.Female, Gender.Male })
            foreach (var (label, cls, weight, rows, salt) in new[]
            {
                ("placas", AdventurerClass.Knight, Armour.Plate, plateRow, 0), ("placas_b", AdventurerClass.Knight, Armour.Plate, plateRow, 4),
                ("placas_sueltas", AdventurerClass.Warrior, Armour.Plate, oddRow, 8),
                ("tela", AdventurerClass.Sorcerer, Armour.Cloth, plateRow, 12), ("tela_sanador", AdventurerClass.Healer, Armour.Cloth, plateRow, 20), ("cuero", AdventurerClass.Thief, Armour.Leather, plateRow, 16),
            })
            {
                var figures = new List<GameObject>();
                for (int i = 0; i < rows.Length; i++)
                {
                    var a = new Adventurer($"Prueba {salt + i}", Rank.F) { Class = cls, Gender = gender };
                    foreach (var slot in rows[i]) a.Armour[(int)slot] = GearItem.OfArmour(slot, weight, Rarity.Common, 1);
                    figures.Add(Stand(a, Stage + new Vector3((i - 1.5f) * 1.0f, 0, 0), 165));
                }
                for (float t = 0; t < 1.5f; t += Time.deltaTime)
                {
                    foreach (var f in figures) f.GetComponent<AdventurerFigure>().Tick(Time.deltaTime, null, false);
                    yield return null;
                }
                var from = Stage + new Vector3(0, 1.1f, -5.2f);
                var at = Stage + new Vector3(0, 0.95f, 0);
                var front = Shot($"{label}_{gender}", from, at, 24, Width, Height);
                foreach (var f in figures) f.GetComponent<AdventurerFigure>().FaceNow(-25);
                for (float t = 0; t < 3f; t += Time.deltaTime)
                {
                    foreach (var f in figures) f.GetComponent<AdventurerFigure>().Tick(Time.deltaTime, null, false);
                    yield return null;
                }
                var back = Shot($"{label}_{gender}_back", from, at, 24, Width, Height);
                string sex = gender == Gender.Female ? "mujer" : "hombre";
                File.WriteAllBytes(Path.Combine(folder, $"npc_{label}_{sex}_frente.png"), front.EncodeToPNG());
                File.WriteAllBytes(Path.Combine(folder, $"npc_{label}_{sex}_espalda.png"), back.EncodeToPNG());
                foreach (var t in new[] { front, back }) Object.Destroy(t);
                foreach (var f in figures) Object.Destroy(f);
                yield return null;
            }
        foreach (var o in set) Object.Destroy(o);
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    static GameObject Stand(Adventurer a, Vector3 feet, float yaw)
    {
        var go = new GameObject(a.Name);
        go.transform.position = feet + Vector3.up; // the NPC's root is 1 m over the floor
        AdventurerFigure.Create(go.transform, a).FaceNow(yaw);
        return go;
    }

    // A floor, a key light and a fill light on the stage.
    static List<Object> StageSet()
    {
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.transform.position = Stage + Vector3.down * 0.01f;
        floor.transform.localScale = new Vector3(14, 0.02f, 8);
        floor.GetComponent<Renderer>().material.color = new Color(0.42f, 0.4f, 0.38f);
        var fill = new GameObject("QA fill light").AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.intensity = 0.55f;
        fill.transform.rotation = Quaternion.Euler(25, 160, 0);
        var key = new GameObject("QA key light").AddComponent<Light>();
        key.type = LightType.Directional;
        key.intensity = 0.9f;
        key.transform.rotation = Quaternion.Euler(40, 25, 0);
        return new List<Object> { floor, fill.gameObject, key.gameObject };
    }

    void CheckFloor(GameObject figure, float floor)
    {
        foreach (var r in figure.GetComponentsInChildren<Renderer>())
            if (r.bounds.min.y < floor - 0.03f) problems.Add($"{figure.name}: {r.name} ({r.transform.parent?.name}) sinks {floor - r.bounds.min.y:0.00} m into the floor");
    }

    void Save(Texture2D image, string name)
    {
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), image.EncodeToPNG());
        Object.Destroy(image);
    }

    Texture2D Shot(string name, Vector3 from, Vector3 lookAt, float fov, int width, int height)
    {
        var cam = new GameObject("QA camera").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.farClipPlane = 600;
        if (from.y > 300) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Background; }
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(lookAt - from));
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var request = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
        else { cam.targetTexture = rt; cam.Render(); }
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        RenderTexture.active = rt;
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        var pixels = image.GetPixels32();
        if (pixels.All(p => p.Equals(pixels[0]))) problems.Add($"{name}: blank image");
        int magenta = pixels.Count(p => p.r > 230 && p.g < 30 && p.b > 230);
        if (magenta > pixels.Length / 200) problems.Add($"{name}: {magenta} magenta pixels (missing shader?)");
        rt.Release();
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return image;
    }
}
