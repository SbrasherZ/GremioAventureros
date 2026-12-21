using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The practice arena's build panel (C; closed in real outings, PracticeArena): the player's level and seven stats, the typical build of each base class at that level, and the numbers
// they give with the weapons in hand. Every number comes from Core (StatRules, CombatRules); this only shows and edits.
// While it is open the player stands still and the mouse is free.
public sealed partial class ArenaBootstrap
{
    const int LevelStep = 10;
    const float PanelWidth = 460, PassivePanelWidth = 400;
    static readonly EnemySpec[] ShoveTargets =
    {
        new EnemySpec { Species = Species.Goblin, Weapon = GoblinWeapon.Club }, new EnemySpec { Species = Species.Wolf }, new EnemySpec { Species = Species.HobgoblinChief },
    };
    static readonly string[] ShoveTargetNamesEs = { "goblin", "lobo", "jefe" };
    static readonly string[] ShoveTargetNamesEn = { "goblin", "wolf", "chief" };
    static string[] ShoveTargetNames => Loc.IsEnglish ? ShoveTargetNamesEn : ShoveTargetNamesEs;

    public bool BuildPanelOpen { get; private set; }
    string buildName;
    public string BuildName { get => buildName ?? Loc.T("arena de hoy (todo 10)", "today's arena (all 10s)"); private set => buildName = value; }
    AdventurerClass? preset; // the class whose typical build is loaded, kept when the level changes
    // The skills on keys 1-5: the Warrior's with its typical build or with no class known (today's arena, a build by hand),
    // and each of the other seven base classes' with theirs.
    SkillRecipe[] SkillSet => preset switch
    {
        null or AdventurerClass.Warrior => SkillCatalog.Warrior,
        AdventurerClass.Knight => SkillCatalog.Knight,
        AdventurerClass.Brawler => SkillCatalog.Brawler,
        AdventurerClass.Thief => SkillCatalog.Thief,
        AdventurerClass.Marksman => SkillCatalog.Marksman,
        AdventurerClass.Sorcerer => SkillCatalog.Sorcerer,
        AdventurerClass.Warlock => SkillCatalog.Warlock,
        AdventurerClass.Healer => SkillCatalog.Healer,
        _ => null,
    };
    public bool SkillsAvailable => SkillSet != null;
    bool inputBefore;

    void ToggleBuildPanel()
    {
        // Each panel keeps the input it found: opening over another one (or a crypt fade) would give back a stale value.
        if (!BuildPanelOpen && (inventoryShown || investigateAccuseOpen || cryptFadePhase != CryptFadePhase.None)) return;
        BuildPanelOpen = !BuildPanelOpen;
        if (BuildPanelOpen)
        {
            inputBefore = Player.InputEnabled;
            Player.InputEnabled = false;
            Cursor.lockState = CursorLockMode.None;
        }
        else
        {
            Player.InputEnabled = inputBefore;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    public void UseBuild(StatBlock b, string name, AdventurerClass? from = null)
    {
        preset = from;
        BuildName = name;
        Player.Passives.Build.SetClass(preset ?? AdventurerClass.Warrior); // another class's passives are refunded and hidden
        if (SkillSet != null) Player.UseSkillSet(SkillSet);
        Player.SetStats(b);
        Note(Loc.T($"personaje: {name} · nivel {b.Level}", $"character: {name} · level {b.Level}"));
    }

    void SetLevel(int level)
    {
        level = Mathf.Clamp(level, StatTuning.MinLevel, StatTuning.MaxLevel);
        if (level == Player.Stats.Level) return;
        if (preset is AdventurerClass c) { UseBuild(StatRules.Suggested(c, level), Loc.T($"típico de {DisplayText.Of(c)}", $"typical {DisplayText.Of(c)}"), c); return; }
        var b = Player.Stats.Copy();
        b.SetLevel(level);
        UseBuild(b, BuildName);
    }

    void BuildPanel(float w, float h)
    {
        var s = Player.Stats;
        var l = Player.Loadout;
        GUILayout.BeginArea(new Rect(20, 40, PanelWidth, h - 170), GUI.skin.box);
        GUILayout.Label(Loc.T($"PERSONAJE (prueba) · {BuildName} · C: cerrar", $"CHARACTER (test) · {BuildName} · C: close"), small);

        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T($"Nivel {s.Level}", $"Level {s.Level}"), small, GUILayout.Width(70));
        if (GUILayout.Button($"−{LevelStep}", GUILayout.Width(40))) SetLevel(s.Level - LevelStep);
        if (GUILayout.Button("−", GUILayout.Width(26))) SetLevel(s.Level - 1);
        int slid = Mathf.RoundToInt(GUILayout.HorizontalSlider(s.Level, StatTuning.MinLevel, StatTuning.MaxLevel, GUILayout.Width(150)));
        if (slid != s.Level) SetLevel(slid);
        if (GUILayout.Button("+", GUILayout.Width(26))) SetLevel(s.Level + 1);
        if (GUILayout.Button($"+{LevelStep}", GUILayout.Width(40))) SetLevel(s.Level + LevelStep);
        GUILayout.EndHorizontal();

        // The typical builds, two per row, and today's arena.
        for (int i = 0; i < StatTuning.ClassShares.Length; i += 2)
        {
            GUILayout.BeginHorizontal();
            for (int j = i; j < i + 2 && j < StatTuning.ClassShares.Length; j++)
            {
                var c = (AdventurerClass)j;
                if (GUILayout.Button(Loc.T($"típico de {DisplayText.Of(c)}", $"typical {DisplayText.Of(c)}"))) UseBuild(StatRules.Suggested(c, s.Level), Loc.T($"típico de {DisplayText.Of(c)}", $"typical {DisplayText.Of(c)}"), c);
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Loc.T("Arena de hoy (nivel 1, todo 10)", "Today's arena (level 1, all 10s)"))) UseBuild(StatBlock.Reference(), Loc.T("arena de hoy (todo 10)", "today's arena (all 10s)"));
        if (GUILayout.Button(Loc.T("Vaciar puntos", "Reset points"))) { var b = new StatBlock(s.Level); UseBuild(b, Loc.T("a mano", "custom")); }
        GUILayout.EndHorizontal();

        GUILayout.Label(Loc.T($"Puntos: {s.Spent} de {StatRules.PointsAt(s.Level)} · sin gastar {s.Unspent} · máximo por estadística {s.Cap}", $"Points: {s.Spent} of {StatRules.PointsAt(s.Level)} · unspent {s.Unspent} · cap per stat {s.Cap}")
            + (s.Legal ? "" : Loc.T(" · FUERA DE REGLAS", " · ILLEGAL")), small);
        for (int i = 0; i < StatBlock.Count; i++)
        {
            var stat = (Stat)i;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{DisplayText.Of(stat)}", small, GUILayout.Width(110));
            GUILayout.Label($"{s[stat]}" + (s[stat] > StatTuning.SoftCapFrom ? $" ({Loc.T("vale", "eff.")} {s.E(stat):0.#})" : ""), small, GUILayout.Width(90));
            GUI.enabled = s.CanRefund(stat);
            if (GUILayout.Button("−", GUILayout.Width(30))) { var b = s.Copy(); b.Refund(stat); UseBuild(b, Loc.T("a mano", "custom")); }
            GUI.enabled = s.CanSpend(stat);
            if (GUILayout.Button("+", GUILayout.Width(30))) { var b = s.Copy(); b.Spend(stat); UseBuild(b, Loc.T("a mano", "custom")); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        // What the build gives with the weapons in hand.
        GUILayout.Label(FormatStatsSummary(s, l, Player.Sheet, Player.Passives, ArenaPlayer.Speed), small);
        var (gatherLv, gatherCur, gatherNeed) = GatheringRules.ProgressFromExperience(PlayerGatheringExperience);
        string gatherProgress = gatherNeed > 0 ? Loc.T($"{gatherCur}/{gatherNeed} exp", $"{gatherCur}/{gatherNeed} xp") : Loc.T("máximo", "max");
        GUILayout.Label(Loc.T($"Minero: nivel {gatherLv} ({gatherProgress} · minado {GatheringRules.MineSeconds(gatherLv):0.#} s)", $"Miner: level {gatherLv} ({gatherProgress} · mining {GatheringRules.MineSeconds(gatherLv):0.#} s)"), small);
        // Trial button for Fortificación: the label shows its real effect on this armour (the "dummy" rule, section 4.6).
        float fortifyLeft = Player.Sheet.Remaining(HiddenStat.PhysicalDefence, StatSources.Fortify);
        float withoutFortify = Player.Sheet.Total(HiddenStat.PhysicalDefence) - (fortifyLeft > 0 ? FortifyTuning.Defence : 0);
        string fortifyText = Loc.T(
            $"Fortificación +{FortifyTuning.Defence:0} de defensa ({FortifyTuning.Seconds:0} s): física {DefenceRules.Reduction(withoutFortify) * 100f:0.#} % → {DefenceRules.Reduction(withoutFortify + FortifyTuning.Defence) * 100f:0.#} %" + (fortifyLeft > 0 ? $" · activa {fortifyLeft:0.0} s" : ""),
            $"Fortify +{FortifyTuning.Defence:0} defence ({FortifyTuning.Seconds:0} s): physical {DefenceRules.Reduction(withoutFortify) * 100f:0.#}% → {DefenceRules.Reduction(withoutFortify + FortifyTuning.Defence) * 100f:0.#}%" + (fortifyLeft > 0 ? $" · active {fortifyLeft:0.0} s" : ""));
        if (GUILayout.Button(fortifyText)) Player.Fortify();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Loc.T($"Poción de maná (+{PotionRules.ManaShare * 100f:0} %)", $"Mana potion (+{PotionRules.ManaShare * 100f:0}%)"))) Player.DrinkManaPotion();
        if (GUILayout.Button(Loc.T($"Poción de vigor (+{PotionRules.VigorAmount:0})", $"Stamina potion (+{PotionRules.VigorAmount:0})"))) Player.DrinkVigorPotion();
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
        PassivePanel(h);
    }

    // Builds the Spanish summary shown in panel C from Core's CombatStatSummary, listing always-on sources inline
    // and conditional passives on a separate "condicional:" note line (docs/borradores/estadisticas_ocultas.md §2).
    public static string FormatStatsSummary(StatBlock s, Loadout l, StatSheet sheet, PassiveCombat passives, float baseWalkSpeed = ArenaPlayer.Speed)
    {
        var summary = CombatStatSummary.Compute(s, l, sheet, passives, baseWalkSpeed, CombatRules.BodyKg(BossLook));
        var main = l.Main;
        float push = CombatRules.HeavyPush(StatRules.Push(s), l, CombatTuning.ChargeLevels);
        string shoves = "";
        for (int i = 0; i < ShoveTargets.Length; i++)
            shoves += $"{(i > 0 ? " · " : "")}{ShoveTargetNames[i]} {DisplayText.Of(CombatRules.Outcome(CombatRules.ShoveRatio(push, ShoveTargets[i].Weight, CombatTuning.EnemyConstitution)))}";

        string healthNote = summary.LivingBulwarkFactor > 1f
            ? $" ({FormatPctSource(summary.LivingBulwarkFactor - 1f, DisplayText.Of(PassiveId.LivingBulwark))})"
            : "";
        string basicNote = summary.BasicDamageFactor > 1f
            ? $" ({FormatPctSource(summary.BasicDamageFactor - 1f, DisplayText.Of(PassiveId.StoneKnuckles))})"
            : "";
        string heavyNote = summary.HeavyDamageFactor > 1f
            ? $" ({FormatPctSource(summary.HeavyDamageFactor - 1f, DisplayText.Of(PassiveId.AnvilArm))})"
            : "";
        string critNote = summary.CritMultiplierFactor > 1f
            ? $" ({FormatPctSource(summary.CritMultiplierFactor - 1f, DisplayText.Of(PassiveId.ColdPulse))})"
            : "";

        var atkSources = new List<string> { $"×{summary.StatAttackSpeedFactor:0.00}" };
        AddSheetSources(atkSources, sheet, HiddenStat.AttackSpeed);
        if (summary.QuiverFactor > 1f)
            atkSources.Add(FormatPctSource(summary.QuiverFactor - 1f, DisplayText.Of(PassiveId.LightQuiver)));

        var moveSources = new List<string>();
        float gearSpeed = CombatRules.GearSpeed(StatRules.FeltKg(s, l.Weight));
        if (gearSpeed < 1f)
            moveSources.Add($"−{(1f - gearSpeed) * 100f:0.#} % por {l.Weight:0.#} kg de equipo");
        AddSheetSources(moveSources, sheet, HiddenStat.MoveSpeed);
        if (summary.IronHabitMoveFactor > 1f)
            moveSources.Add(FormatPctSource(summary.IronHabitMoveFactor - 1f, DisplayText.Of(PassiveId.IronHabit)));
        if (summary.RunLossFactor < 1f)
            moveSources.Add($"−{(1f - summary.RunLossFactor) * 100f:0.#} % peso al correr ({DisplayText.Of(PassiveId.PackMule)})");

        var dodgeSources = new List<string>();
        if (summary.LightDodgeBonus > 0f)
            dodgeSources.Add($"+{summary.LightDodgeBonus:0.#} m ({DisplayText.Of(PassiveId.Weightless)})");
        if (summary.DodgeReachBonus > 0f)
            dodgeSources.Add($"+{summary.DodgeReachBonus:0.#} m ({DisplayText.Of(PassiveId.LongLeap)})");
        if (summary.IronHabitMoveFactor > 1f)
            dodgeSources.Add(FormatPctSource(summary.IronHabitMoveFactor - 1f, DisplayText.Of(PassiveId.IronHabit)));
        string dodgeVigorNote = summary.DodgeVigorFactor < 1f
            ? $" ({FormatPctSource(summary.DodgeVigorFactor - 1f, DisplayText.Of(PassiveId.SecondStep))})"
            : "";
        string invulnNote = summary.DodgeInvulnerableBonus > 0f
            ? $" (+{summary.DodgeInvulnerableBonus:0.00} s ({DisplayText.Of(PassiveId.Slip)}))"
            : "";

        var poiseDetails = new List<string> { $"peso {summary.PlayerKg:0} kg" };
        if (summary.PoiseFactor > 1f)
            poiseDetails.Add(FormatPctSource(summary.PoiseFactor - 1f, DisplayText.Of(PassiveId.Immovable)));
        var blockSources = new List<string>();
        if (summary.BlockVigorFactor < 1f)
            blockSources.Add(FormatPctSource(summary.BlockVigorFactor - 1f, DisplayText.Of(PassiveId.BulwarkArm)));
        if (summary.BlockReductionBonus > 0f)
            blockSources.Add($"+{summary.BlockReductionBonus * 100f:0.#} % bloqueo ({DisplayText.Of(PassiveId.DeepShield)})");

        string statusNote = summary.StatusFactor < 1f
            ? $" ({FormatPctSource(summary.StatusFactor - 1f, DisplayText.Of(PassiveId.ColdBlood))})"
            : "";
        string conditionals = FormatConditionalPassives(passives?.Build);

        float manaCombat = StatRules.ManaRegen(s, true) * l.RecoveryFactor;
        float manaIdle = StatRules.ManaRegen(s, false) * l.RecoveryFactor;
        return $"Vida {summary.MaxHealth:0}{healthNote} · resistencia {StatRules.MaxStamina(s):0} (+{CombatTuning.VigorRegen:0}/s) · vigor {CombatTuning.SkillVigorMax:0} (+{CombatTuning.SkillVigorRegen:0}/s, fuera de combate ×{CombatTuning.SkillVigorIdleFactor:0}) · maná {StatRules.MaxMana(s):0} (+{manaCombat:0.##}/s en combate, +{manaIdle:0.##}/s fuera)\n"
            + $"Daño ({DisplayText.Of(main.Traits.Stat)} ×{summary.Potency:0.00}): básico {summary.BasicDamage:0.#}{basicNote} · pesado a carga {CombatTuning.ChargeLevels} {summary.HeavyDamage:0.#}{heavyNote}\n"
            + $"Crítico {summary.CritChance:P1} × {summary.CritMultiplier:0.00}{critNote}\n"
            + $"Defensa: física {FormatDefence(l, sheet, false)} · mágica {FormatDefence(l, sheet, true)}\n"
            + $"Resistencias: {FormatResistances(sheet)}\n"
            + $"Velocidad: ataque {summary.AttackSpeed:0.00} ({string.Join(", ", atkSources)}) · andar {summary.WalkSpeed:0.0} m/s · correr {summary.RunSpeed:0.0} m/s{FormatParenSources(moveSources)}\n"
            + $"Paso rápido {summary.DodgeDistance:0.0} m{FormatParenSources(dodgeSources)} · resistencia {summary.DodgeVigor:0.#}{dodgeVigorNote} · invulnerable {summary.DodgeInvulnerable:0.00} s{invulnNote}\n"
            + $"Aplomo {summary.Poise:0} ({string.Join(", ", poiseDetails)}) · bloqueo: resistencia ×{summary.BlockVigor:0.00}{FormatParenSources(blockSources)}\n"
            + $"Empuje del pesado {push:0}: {shoves}\n"
            + $"Estados más cortos: {DisplayText.Of(Status.Poison)} −{summary.PoisonResist:P0} · {DisplayText.Of(Status.Shock)} −{summary.ShockResist:P0}{statusNote}"
            + (conditionals.Length > 0 ? $"\ncondicional: {conditionals}" : "");
    }

    static string FormatPctSource(float delta, string name)
    {
        float pct = delta * 100f;
        return pct >= 0f ? $"+{pct:0.#} % ({name})" : $"−{-pct:0.#} % ({name})";
    }

    static string FormatParenSources(List<string> sources) =>
        sources.Count > 0 ? $" ({string.Join(", ", sources)})" : "";

    static void AddSheetSources(List<string> target, StatSheet sheet, HiddenStat stat)
    {
        if (sheet == null) return;
        foreach (var (source, amount, _) in sheet.Describe(stat))
            if (Mathf.Abs(amount) > 1e-4f)
                target.Add(FormatPctSource(amount, SheetSourceName(source)));
    }

    static string SheetSourceName(string source) => source switch
    {
        StatSources.Haste => DisplayText.Of(Buff.Haste),
        StatSources.Flurry => DisplayText.Of(Buff.Flurry),
        StatSources.Fortify => Loc.T("Fortificación", "Fortify"),
        StatSources.ArmourSource => Loc.T("Armadura", "Armour"),
        _ => source,
    };

    static string FormatConditionalPassives(PassiveBuild pb)
    {
        if (pb == null) return "";
        var notes = new List<string>();
        void AddPct(PassiveId id, string format)
        {
            float v = pb.Value(id);
            if (v > 0f) notes.Add(string.Format(format, $"{v * 100f:0.#}", DisplayText.Of(id)));
        }
        AddPct(PassiveId.Adrenaline, Loc.T("hasta +{0} % vel. con poca vida ({1})", "up to +{0}% spd at low HP ({1})"));
        AddPct(PassiveId.FeralChain, Loc.T($"+{{0}} % pesado seguido ×{PassiveTuning.FeralChainMaxStacks} ({{1}})", $"+{{0}}% chained heavy ×{PassiveTuning.FeralChainMaxStacks} ({{1}})"));
        AddPct(PassiveId.Advantage, Loc.T("+{0} % daño espalda ({1})", "+{0}% backstab dmg ({1})"));
        AddPct(PassiveId.VitalPoint, Loc.T("+{0} % crítico sin ser blanco ({1})", "+{0}% crit when untargeted ({1})"));
        AddPct(PassiveId.Concentration, Loc.T($"+{{0}} % daño tras {PassiveTuning.ConcentrationDelay:0} s sin golpe ({{1}})", $"+{{0}}% dmg after {PassiveTuning.ConcentrationDelay:0}s unhit ({{1}})"));
        AddPct(PassiveId.RightDistance, Loc.T($"+{{0}} % daño >{PassiveTuning.RightDistanceFrom:0} m ({{1}})", $"+{{0}}% dmg >{PassiveTuning.RightDistanceFrom:0}m ({{1}})"));
        AddPct(PassiveId.AlertFoot, Loc.T("+{0} % flecha tras paso ({1})", "+{0}% arrow dmg after step ({1})"));
        AddPct(PassiveId.SureStep, Loc.T("+{0} % vel. al tensar ({1})", "+{0}% draw move speed ({1})"));
        AddPct(PassiveId.Momentum, Loc.T("+{0} % correr hacia espalda ({1})", "+{0}% sprint backstab ({1})"));
        AddPct(PassiveId.TannedHide, Loc.T("−{0} % daño recibido al atacar ({1})", "−{0}% dmg taken while attacking ({1})"));
        AddPct(PassiveId.BackToBack, Loc.T($"−{{0}} % daño recibido con aliado ≤{PassiveTuning.BackToBackRange:0} m ({{1}})", $"−{{0}}% dmg taken near ally ≤{PassiveTuning.BackToBackRange:0}m ({{1}})"));
        AddPct(PassiveId.ShieldEdge, Loc.T("+{0} % daño tras bloquear ({1})", "+{0}% dmg after blocking ({1})"));
        AddPct(PassiveId.ChargedFist, Loc.T($"+{{0}} % hab. con ≥{PassiveTuning.ChargedFistKiThreshold:0} ki ({{1}})", $"+{{0}}% skill dmg at ≥{PassiveTuning.ChargedFistKiThreshold:0} ki ({{1}})"));
        AddPct(PassiveId.ColdAsh, Loc.T("+{0} % daño vs Maldición/Veneno ({1})", "+{0}% dmg vs Curse/Poison ({1})"));
        AddPct(PassiveId.SternLight, Loc.T("+{0} % daño de luz ({1})", "+{0}% light dmg ({1})"));
        AddPct(PassiveId.Opportunist, Loc.T("+{0} % daño a derribados/aturdidos ({1})", "+{0}% dmg vs downed/staggered ({1})"));
        AddPct(PassiveId.FirstStrike, Loc.T("+{0} % primer golpe ({1})", "+{0}% first strike ({1})"));
        AddPct(PassiveId.Breather, Loc.T($"+{{0}} % regen. resistencia tras {PassiveTuning.BreatherDelay:0} s ({{1}})", $"+{{0}}% stamina regen after {PassiveTuning.BreatherDelay:0}s ({{1}})"));
        AddPct(PassiveId.Triage, Loc.T($"+{{0}} % curación <{PassiveTuning.TriageThreshold * 100f:0} % vida ({{1}})", $"+{{0}}% healing <{PassiveTuning.TriageThreshold * 100f:0}% HP ({{1}})"));
        return string.Join(" · ", notes);
    }

    // Every element's resistance, in Element order: "maná 0 % · fuego 0 % ..."; a negative one is a weakness.
    static string FormatResistances(StatSheet sheet) => string.Join(" · ",
        System.Array.ConvertAll((Element[])System.Enum.GetValues(typeof(Element)),
            e => $"{DisplayText.DamageOf(e)} {Mathf.RoundToInt((sheet != null ? sheet.Resistance(e) : 0f) * 100f)} %"));

    static string FormatDefence(Loadout l, StatSheet sheet, bool magical)
    {
        if (sheet == null || sheet.IsEmpty) return $"{l.DefenceReduction(magical) * 100f:0} %";
        float total = sheet.Reduction(magical) * 100f;
        float armour = sheet.ReductionOf(magical, StatSources.ArmourSource) * 100f;
        return Mathf.Abs(total - armour) >= 0.5f
            ? $"{total:0} % (de {armour:0} % a {total:0} %)"
            : $"{total:0} %";
    }

    // The passives beside the stats: rank, + and −, and the points left (Core/PassiveBuild). Class passives only for their class.
    void PassivePanel(float h)
    {
        var pb = Player.Passives.Build;
        GUILayout.BeginArea(new Rect(30 + PanelWidth, 40, PassivePanelWidth, h - 170), GUI.skin.box);
        GUILayout.Label(Loc.T($"PASIVAS · puntos sin gastar {pb.Left} de {pb.Points}", $"PASSIVES · unspent points {pb.Left} of {pb.Points}"), small);
        foreach (var d in PassiveCatalog.All)
        {
            if (!pb.Usable(d.Id)) continue;
            int rank = pb.Rank(d.Id);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{DisplayText.Of(d.Id)} {rank}/{PassiveTuning.Ranks}", small, GUILayout.Width(170));
            GUI.enabled = pb.CanLower(d.Id);
            if (GUILayout.Button("−", GUILayout.Width(26))) pb.Lower(d.Id);
            GUI.enabled = pb.CanRaise(d.Id);
            if (GUILayout.Button("+", GUILayout.Width(26))) pb.Raise(d.Id);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Label(DisplayText.Describe(d.Id, rank), small);
        }
        GUILayout.EndArea();
    }
}
