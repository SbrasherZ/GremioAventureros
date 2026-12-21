using System;
using System.Collections;
using System.IO;
using System.Reflection;
using AdventurersGuild.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class TrailerCaptureTests : GuildSceneFixture
{
    static readonly string Folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "difusion"));
    const BindingFlags AnyInstance = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [TearDown]
    public void RestoreLanguage() => GameSettings.LanguageOverrideForTest = null;

    [UnityTest, Timeout(120000)]
    public IEnumerator CaptureOptionsAndHoloInSpanishAndEnglish()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI & windowed ScreenCapture require non-batchmode Unity");
        Directory.CreateDirectory(Folder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Trailer1080p");
        for (int i = 0; i < 6; i++) yield return null;
#endif
        PlaceBossInOpenHall();
        SetupWarriorBossState();
        yield return null;

        // 1) 3D Holo Status panel in Spanish & English
        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        Call("RefreshBossHoloPanel");
        yield return Press(Key.Tab);
        yield return WaitReal(0.65f);
        Game.SelectInventoryPageForTest("State");
        yield return WaitReal(0.25f);
        yield return Snap("3_ventana_de_estado_es");

        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        Call("RefreshBossHoloPanel");
        yield return WaitReal(0.15f);
        yield return Snap("3_ventana_de_estado_en");

        yield return Press(Key.Tab);
        yield return WaitReal(0.35f);

        // 2) Tabbed Options menu: Display, Graphics & Other (with Language switcher) in ES and EN
        var pausePageField = typeof(GuildBootstrap).GetField("pausePage", AnyInstance);
        var optionsTabField = typeof(GuildBootstrap).GetField("optionsTab", AnyInstance);
        var optionsPageEnum = Enum.ToObject(pausePageField.FieldType, 3); // PausePage.Options
        var displayTabEnum = Enum.ToObject(optionsTabField.FieldType, 0); // OptionsTab.Display
        var graphicsTabEnum = Enum.ToObject(optionsTabField.FieldType, 1); // OptionsTab.Graphics
        var otherTabEnum = Enum.ToObject(optionsTabField.FieldType, 3); // OptionsTab.Other

        Call("OpenPauseMenu");
        pausePageField.SetValue(Game, optionsPageEnum);

        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        optionsTabField.SetValue(Game, displayTabEnum);
        yield return WaitReal(0.15f);
        yield return Snap("7_opciones_pantalla_es");

        optionsTabField.SetValue(Game, graphicsTabEnum);
        yield return WaitReal(0.15f);
        yield return Snap("7_opciones_graficos_es");

        optionsTabField.SetValue(Game, otherTabEnum);
        yield return WaitReal(0.15f);
        yield return Snap("7_opciones_otros_es");

        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        optionsTabField.SetValue(Game, displayTabEnum);
        yield return WaitReal(0.15f);
        yield return Snap("7_opciones_pantalla_en");

        optionsTabField.SetValue(Game, graphicsTabEnum);
        yield return WaitReal(0.15f);
        yield return Snap("7_opciones_graficos_en");

        optionsTabField.SetValue(Game, otherTabEnum);
        yield return WaitReal(0.15f);
        yield return Snap("7_opciones_otros_en");

        Call("ClosePauseMenu");
        yield return null;
    }

    void SetupWarriorBossState()
    {
        var g = Game.Guild;
        g.ClassPending = false;
        g.BossClass = AdventurerClass.Warrior;
        g.PlayerLook ??= new CharacterLook();
        g.PlayerLook.Name = "Aldric Valmar";
        g.PlayerLook.Alias = "Filo Sereno";
        var gainXp = typeof(GuildBootstrap).GetMethod("CollectBossExperience", AnyInstance);
        for (int lv = g.PlayerStats.Level; lv < 12; lv++)
            gainXp?.Invoke(Game, new object[] { BossXp.ToNextLevel(lv), false });
        g.PlayerPassives.Raise(PassiveId.AnvilArm);
        g.PlayerPassives.Raise(PassiveId.BattleRhythm);
        g.PlayerPassives.Raise(PassiveId.SecondWind);
        var skillPicks = g.PlayerSkillPicks;
        skillPicks.Clear();
        skillPicks.Add(SkillCatalog.Warrior[0].Id);
        skillPicks.Add(SkillCatalog.Warrior[1].Id);
        Call("GiveTestGear");
        // Clear pending notification banners & toasts so 3D UI captures cleanly
        typeof(GuildBootstrap).GetField("noticeText", AnyInstance)?.SetValue(Game, null);
        typeof(GuildBootstrap).GetField("noticeUntil", AnyInstance)?.SetValue(Game, 0f);
    }

    IEnumerator Snap(string baseName) => SnapTo(Folder, baseName);

    IEnumerator SnapTo(string folder, string baseName)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        int rw = tex.width, rh = tex.height;
        string path = Path.Combine(folder, baseName + ".png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex);
        Assert.IsTrue(File.Exists(path), path);
        Debug.Log($"[TrailerCapture] saved {path} ({rw}x{rh})");
    }

    static readonly string AlfaStillsFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "galeria", "difusion", "alfa"));
    static readonly string AlfaClipsFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "trailer_alfa"));

    [UnityTest, Timeout(180000)]
    public IEnumerator CaptureAlfaUI_ES_EN()
    {
        if (Application.isBatchMode) Assert.Ignore("IMGUI & windowed ScreenCapture require non-batchmode Unity");
        Directory.CreateDirectory(AlfaStillsFolder);
#if UNITY_EDITOR
        UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "TrailerAlfa1080p");
        for (int i = 0; i < 6; i++) yield return null;
#endif
        PlaceBossInOpenHall();
        SetupWarriorBossState();
        yield return null;

        void SetField(string name, object val) => typeof(GuildBootstrap).GetField(name, AnyInstance)?.SetValue(Game, val);
        void CloseAll()
        {
            foreach (var f in new[] { "showReports", "showWall", "showTown", "showLog", "showOuting", "showBossMenu", "showStorageMenu", "showShowcaseMenu", "chatOpen" })
                SetField(f, false);
            var mapProp = typeof(GuildBootstrap).GetProperty("MapOpen", AnyInstance);
            mapProp?.GetSetMethod(true)?.Invoke(Game, new object[] { false });
            Call("ClosePauseMenu");
        }

        // 1) Errand Board / Outing panel (Tablón de encargos / Errand Board)
        Call("OpenOutingPanel");
        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        yield return WaitReal(0.2f);
        yield return SnapTo(AlfaStillsFolder, "ui_tablon_encargos_es");
        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_tablon_encargos_en");
        CloseAll();
        yield return null;

        // 2) Destination / Errand Maps (Mapa de destinos / Destination Map)
        Call("OpenDestinationMap");
        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        yield return WaitReal(0.2f);
        yield return SnapTo(AlfaStillsFolder, "ui_mapa_destinos_es");
        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_mapa_destinos_en");
        CloseAll();
        yield return null;

        // 3) Armour Crafting / Storeroom (Taller de armaduras)
        var storageTabField = typeof(GuildBootstrap).GetField("storageTab", AnyInstance);
        if (storageTabField != null)
            storageTabField.SetValue(Game, Enum.ToObject(storageTabField.FieldType, 4)); // StorageTab.Armour
        Call("OpenStorageMenu");
        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        yield return WaitReal(0.2f);
        yield return SnapTo(AlfaStillsFolder, "ui_taller_armaduras_es");
        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_taller_armaduras_en");
        CloseAll();
        yield return null;

        // 4) 3D Holo Status Panel
        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        Call("RefreshBossHoloPanel");
        yield return Press(Key.Tab);
        yield return WaitReal(0.65f);
        Game.SelectInventoryPageForTest("State");
        yield return WaitReal(0.25f);
        yield return SnapTo(AlfaStillsFolder, "ui_estado_3d_es");
        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        Call("RefreshBossHoloPanel");
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_estado_3d_en");
        yield return Press(Key.Tab);
        yield return WaitReal(0.3f);

        // 5) Tabbed Options: Graphics & Language
        var pausePageField = typeof(GuildBootstrap).GetField("pausePage", AnyInstance);
        var optionsTabField = typeof(GuildBootstrap).GetField("optionsTab", AnyInstance);
        Call("OpenPauseMenu");
        pausePageField.SetValue(Game, Enum.ToObject(pausePageField.FieldType, 3)); // Options
        var graphicsTab = Enum.ToObject(optionsTabField.FieldType, 1);
        var otherTab = Enum.ToObject(optionsTabField.FieldType, 3);

        GameSettings.LanguageOverrideForTest = GameLanguage.Spanish;
        optionsTabField.SetValue(Game, graphicsTab);
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_opciones_graficos_es");
        optionsTabField.SetValue(Game, otherTab);
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_opciones_idioma_es");

        GameSettings.LanguageOverrideForTest = GameLanguage.English;
        optionsTabField.SetValue(Game, graphicsTab);
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_opciones_graficos_en");
        optionsTabField.SetValue(Game, otherTab);
        yield return WaitReal(0.15f);
        yield return SnapTo(AlfaStillsFolder, "ui_opciones_idioma_en");

        CloseAll();
        yield return null;
    }

    // Showcase of armour types and seeds on real 3D figures (Logs/trailer_alfa/04_armaduras_semillas).
    [UnityTest, Timeout(600000)]
    public IEnumerator RecordAlfa04_ArmoursAndSeeds()
    {
        const int Fps = 30, Frames = 270;
        string folder = Path.Combine(AlfaClipsFolder, "04_armaduras_semillas");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        GameSettings.FigureDetailForTest = false; // full detail at any distance
        Game.Guild.DayTime = Guild.TimeAt(14);
        var stage = new Vector3(0f, 420f, 0f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = stage + new Vector3(0f, -0.01f, 0f);
        floor.transform.localScale = new Vector3(20f, 0.02f, 14f);
        floor.GetComponent<Renderer>().material.color = new Color(0.28f, 0.27f, 0.25f);

        var keyLight = new GameObject("AlfaArmourKey").AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = 1.25f;
        keyLight.color = new Color(1f, 0.96f, 0.90f);
        keyLight.transform.rotation = Quaternion.Euler(32f, -35f, 0f);

        var specs = new (AdventurerClass cls, Armour weight, Rarity rar, Gender sex, int seed, int style, string name)[]
        {
            (AdventurerClass.Warrior,  Armour.Plate,   Rarity.Rare,     Gender.Male,   101, 0, "Aldric"),
            (AdventurerClass.Warrior,  Armour.Plate,   Rarity.Rare,     Gender.Female, 202, 0, "Elise"),
            (AdventurerClass.Sorcerer, Armour.Cloth,   Rarity.Uncommon, Gender.Female, 303, 1, "Lyra"),
            (AdventurerClass.Sorcerer, Armour.Cloth,   Rarity.Common,   Gender.Male,   404, 0, "Haruto"),
            (AdventurerClass.Healer,   Armour.Cloth,   Rarity.Rare,     Gender.Female, 505, 0, "Rosalia"),
            (AdventurerClass.Healer,   Armour.Cloth,   Rarity.Uncommon, Gender.Male,   606, 0, "Tobias"),
            (AdventurerClass.Marksman, Armour.Cloth,   Rarity.Common,   Gender.Female, 707, 1, "Freya"),
            (AdventurerClass.Marksman, Armour.Leather, Rarity.Uncommon, Gender.Male,   808, 0, "Bram"),
        };

        var created = new System.Collections.Generic.List<GameObject>();
        float radius = 4.5f;
        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            var adv = new Adventurer(s.name, Rank.C) { Class = s.cls, Level = 14, Gender = s.sex, LookSeed = s.seed };
            foreach (GearSlot slot in new[] { GearSlot.Head, GearSlot.Chest, GearSlot.Hands, GearSlot.Legs, GearSlot.Feet })
            {
                if (s.style == 1 && slot == GearSlot.Legs) continue;
                adv.Armour[(int)slot] = GearItem.OfArmour(slot, s.weight, s.rar, s.seed + (int)slot * 31, null, slot == GearSlot.Chest ? s.style : 0);
            }
            var go = new GameObject($"Showcase_{s.name}");
            float ang = Mathf.Lerp(-56f, 56f, i / (specs.Length - 1f)) * Mathf.Deg2Rad;
            Vector3 pos = stage + new Vector3(Mathf.Sin(ang) * radius, 1.0f, Mathf.Cos(ang) * radius - 2.0f);
            go.transform.position = pos;
            var fig = AdventurerFigure.Create(go.transform, adv);
            fig.FaceNow(180f + ang * Mathf.Rad2Deg * 0.45f);
            created.Add(go);
        }

        // Let Cloth & hair settle
        for (int i = 0; i < 18; i++) yield return null;

        Time.captureFramerate = Fps;
        for (int i = 0; i < Frames; i++)
        {
            float t = Mathf.SmoothStep(0f, 1f, i / (Frames - 1f));
            Vector3 from = stage + new Vector3(Mathf.Lerp(-3.8f, 3.8f, t), 1.50f, -3.9f);
            Vector3 look = stage + new Vector3(Mathf.Lerp(-1.8f, 1.8f, t), 0.95f, 1.4f);
            var img = RenderOffscreen(from, look, 44f, 1920, 1080, new Color(0.14f, 0.15f, 0.18f));
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), img.EncodeToPNG());
            Object.Destroy(img);
            yield return null;
        }
        Time.captureFramerate = 0;

        foreach (var go in created) Object.Destroy(go);
        Object.Destroy(floor);
        Object.Destroy(keyLight.gameObject);
    }

    // Showcase of procedural weapons, seeds & hilts/grips (Logs/trailer_alfa/05_armas_semillas).
    [UnityTest, Timeout(600000)]
    public IEnumerator RecordAlfa05_WeaponsAndHilts()
    {
        const int Fps = 30, Frames = 270;
        string folder = Path.Combine(AlfaClipsFolder, "05_armas_semillas");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);

        var stage = new Vector3(0f, 440f, 0f);
        var keyLight = new GameObject("AlfaWeaponKey").AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.intensity = 1.35f;
        keyLight.color = new Color(1f, 0.96f, 0.90f);
        keyLight.transform.rotation = Quaternion.Euler(28f, -30f, 0f);

        var specs = new (WeaponFamily family, Rarity rar, int seed)[]
        {
            (WeaponFamily.Sword,    Rarity.Common,   1111),
            (WeaponFamily.Sword,    Rarity.Uncommon, 2229),
            (WeaponFamily.Sword,    Rarity.Rare,     3347),
            (WeaponFamily.Katana,   Rarity.Rare,     4451),
            (WeaponFamily.Axe,      Rarity.Rare,     5563),
            (WeaponFamily.Spear,    Rarity.Rare,     6679),
            (WeaponFamily.Mace,     Rarity.Uncommon, 7789),
            (WeaponFamily.Dagger,   Rarity.Rare,     8893),
            (WeaponFamily.Bow,      Rarity.Rare,     9901),
            (WeaponFamily.Staff,    Rarity.Rare,     10103),
        };

        var created = new System.Collections.Generic.List<GameObject>();
        float spacing = 0.72f;
        float startX = -0.5f * (specs.Length - 1) * spacing;
        for (int i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            var w = WeaponGenerator.Generate(s.family, s.seed, null, s.rar);
            var model = WeaponModel.Create(w);
            var renderers = model.GetComponentsInChildren<Renderer>();
            float centerY = 0f;
            if (renderers.Length > 0)
            {
                var b = renderers[0].bounds;
                for (int r = 1; r < renderers.Length; r++) b.Encapsulate(renderers[r].bounds);
                centerY = b.center.y;
            }
            model.transform.position = stage + new Vector3(startX + i * spacing, -centerY, 0f);
            model.transform.rotation = Quaternion.Euler(0f, -18f + (i % 3) * 10f, 0f);
            created.Add(model);
        }
        yield return null;

        Time.captureFramerate = Fps;
        for (int i = 0; i < Frames; i++)
        {
            float t = Mathf.SmoothStep(0f, 1f, i / (Frames - 1f));
            for (int k = 0; k < created.Count; k++)
                created[k].transform.Rotate(0f, 0.55f, 0f, Space.Self);
            float x = Mathf.Lerp(startX + 0.8f, -startX - 0.8f, t);
            Vector3 from = stage + new Vector3(x, 0.1f, -3.6f);
            Vector3 look = stage + new Vector3(x * 0.90f, 0.0f, 0f);
            var img = RenderOffscreen(from, look, 42f, 1920, 1080, new Color(0.12f, 0.13f, 0.16f));
            File.WriteAllBytes(Path.Combine(folder, $"f{i + 1:0000}.png"), img.EncodeToPNG());
            Object.Destroy(img);
            yield return null;
        }
        Time.captureFramerate = 0;

        foreach (var go in created) Object.Destroy(go);
        Object.Destroy(keyLight.gameObject);
    }

    static Texture2D RenderOffscreen(Vector3 from, Vector3 lookAt, float fov, int width, int height, Color? background)
    {
        var cam = new GameObject("AlfaTrailerCam").AddComponent<Camera>();
        cam.enabled = false;
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 200f;
        cam.transform.position = from;
        cam.transform.LookAt(lookAt);
        if (background.HasValue)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background.Value;
        }
        var rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;
        RenderTexture.active = rt;
        cam.Render();
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.Destroy(rt);
        Object.Destroy(cam.gameObject);
        return tex;
    }

    void PlaceBossInOpenHall()
    {
        Vector3 spot = new Vector3(GuildHall.EntranceCenter.x, 1.1f, GuildHall.EntranceCenter.z + 2.5f);
        PutBossAt(spot);
        Vector3 toCounter = GuildHall.Counter - spot;
        toCounter.y = 0f;
        if (toCounter.sqrMagnitude > 0.01f)
            Boss.transform.rotation = Quaternion.LookRotation(toCounter);
    }

    static IEnumerator WaitReal(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
            yield return null;
    }

    void Call(string method) => typeof(GuildBootstrap).GetMethod(method, AnyInstance)?.Invoke(Game, null);
}
