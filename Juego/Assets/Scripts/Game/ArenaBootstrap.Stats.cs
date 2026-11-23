using AdventurersGuild.Core;
using UnityEngine;

// The build panel (C): the player's level and seven stats, the typical build of each base class at that level, and the numbers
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
    static readonly string[] ShoveTargetNames = { "goblin", "lobo", "jefe" };

    public bool BuildPanelOpen { get; private set; }
    public string BuildName { get; private set; } = "arena de hoy (todo 10)";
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
        Note($"personaje: {name} · nivel {b.Level}");
    }

    void SetLevel(int level)
    {
        level = Mathf.Clamp(level, StatTuning.MinLevel, StatTuning.MaxLevel);
        if (level == Player.Stats.Level) return;
        if (preset is AdventurerClass c) { UseBuild(StatRules.Suggested(c, level), $"típico de {DisplayText.Of(c)}", c); return; }
        var b = Player.Stats.Copy();
        b.SetLevel(level);
        UseBuild(b, BuildName);
    }

    void BuildPanel(float w, float h)
    {
        var s = Player.Stats;
        var l = Player.Loadout;
        GUILayout.BeginArea(new Rect(20, 40, PanelWidth, h - 170), GUI.skin.box);
        GUILayout.Label($"PERSONAJE (prueba) · {BuildName} · C: cerrar", small);

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Nivel {s.Level}", small, GUILayout.Width(70));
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
                if (GUILayout.Button($"típico de {DisplayText.Of(c)}")) UseBuild(StatRules.Suggested(c, s.Level), $"típico de {DisplayText.Of(c)}", c);
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Arena de hoy (nivel 1, todo 10)")) UseBuild(StatBlock.Reference(), "arena de hoy (todo 10)");
        if (GUILayout.Button("Vaciar puntos")) { var b = new StatBlock(s.Level); UseBuild(b, "a mano"); }
        GUILayout.EndHorizontal();

        GUILayout.Label($"Puntos: {s.Spent} de {StatRules.PointsAt(s.Level)} · sin gastar {s.Unspent} · máximo por estadística {s.Cap}"
            + (s.Legal ? "" : " · FUERA DE REGLAS"), small);
        for (int i = 0; i < StatBlock.Count; i++)
        {
            var stat = (Stat)i;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{DisplayText.Of(stat)}", small, GUILayout.Width(110));
            GUILayout.Label($"{s[stat]}" + (s[stat] > StatTuning.SoftCapFrom ? $" (vale {s.E(stat):0.#})" : ""), small, GUILayout.Width(90));
            GUI.enabled = s.CanRefund(stat);
            if (GUILayout.Button("−", GUILayout.Width(30))) { var b = s.Copy(); b.Refund(stat); UseBuild(b, "a mano"); }
            GUI.enabled = s.CanSpend(stat);
            if (GUILayout.Button("+", GUILayout.Width(30))) { var b = s.Copy(); b.Spend(stat); UseBuild(b, "a mano"); }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        // What the build gives with the weapons in hand.
        var main = l.Main;
        float potency = StatRules.Potency(s, main);
        float speedFactor = l.IsMagic ? 1 : StatRules.AttackSpeedFactor(s);
        float push = CombatRules.HeavyPush(StatRules.Push(s), l, CombatTuning.ChargeLevels);
        float kg = CombatRules.PlayerKg(l);
        string shoves = "";
        for (int i = 0; i < ShoveTargets.Length; i++)
            shoves += $"{(i > 0 ? " · " : "")}{ShoveTargetNames[i]} {DisplayText.Of(CombatRules.Outcome(CombatRules.ShoveRatio(push, ShoveTargets[i].Weight, CombatTuning.EnemyConstitution)))}";
        GUILayout.Label(
            $"Vida {Player.MaxHealth:0} · vigor {StatRules.MaxVigor(s):0} (+{StatRules.VigorRegen(s):0.#}/s) · maná {StatRules.MaxMana(s):0} (+{StatRules.ManaRegen(s) * l.RecoveryFactor:0.#}/s)\n"
            + $"Daño ({DisplayText.Of(main.Traits.Stat)} ×{potency:0.00}): básico {(l.IsMagic ? l.MainDamage : l.MainDamage * potency):0.#} · pesado a carga {CombatTuning.ChargeLevels} {CombatRules.Heavy(l, CombatTuning.ChargeLevels).Damage * potency:0.#}\n"
            + $"Crítico {StatRules.CritChance(s):P1} × {StatRules.CritMultiplier(s, l.IsMagic):0.00}\n"
            + $"Defensa: física {FormatDefence(l, false)} · mágica {FormatDefence(l, true)}\n"
            + $"Velocidad: ataque {CombatRules.AttackSpeed(l, speedFactor * Player.Sheet.AttackSpeedFactor):0.00} (×{speedFactor:0.00}"
            + (Player.Sheet.Total(HiddenStat.AttackSpeed) > 0 ? $", bufos +{Player.Sheet.Total(HiddenStat.AttackSpeed) * 100f:0} %" : "") + $") · andar {ArenaPlayer.Speed * Player.Sheet.MoveSpeedFactor:0.0} m/s · correr {ArenaPlayer.Speed * Player.RunFactor * Player.Sheet.MoveSpeedFactor:0.0} m/s"
            + (Player.Sheet.Total(HiddenStat.MoveSpeed) > 0 ? $" (bufos +{Player.Sheet.Total(HiddenStat.MoveSpeed) * 100f:0} %)" : "") + "\n"
            + $"Paso rápido {CombatRules.DodgeDistance(l) * StatRules.Agility(s):0.0} m · vigor {CombatRules.DodgeVigor(l) * StatRules.Quickness(s) * Player.Passives.DodgeVigorFactor:0.#} · invulnerable {StatRules.DodgeInvulnerable(s):0.00} s\n"
            + $"Aplomo {(kg + StatRules.Poise(s) * CombatTuning.PoisePerConstitution) * Player.Passives.PoiseFactor:0} (peso {kg:0} kg) · bloqueo: vigor ×{StatRules.BlockVigorFactor(s) * Player.Passives.BlockVigorFactor:0.00}\n"
            + $"Empuje del pesado {push:0}: {shoves}\n"
            + $"Estados más cortos: {DisplayText.Of(Status.Poison)} −{StatRules.StatusResist(s, Status.Poison):P0} · {DisplayText.Of(Status.Shock)} −{StatRules.StatusResist(s, Status.Shock):P0}", small);
        // Trial button for Fortificación: the label shows its real effect on this armour (the "dummy" rule, section 4.6).
        float fortifyLeft = Player.Sheet.Remaining(HiddenStat.PhysicalDefence, StatSources.Fortify);
        float withoutFortify = Player.Sheet.Total(HiddenStat.PhysicalDefence) - (fortifyLeft > 0 ? FortifyTuning.Defence : 0);
        string fortifyText = $"Fortificación +{FortifyTuning.Defence:0} de defensa ({FortifyTuning.Seconds:0} s): física "
            + $"{DefenceRules.Reduction(withoutFortify) * 100f:0.#} % → {DefenceRules.Reduction(withoutFortify + FortifyTuning.Defence) * 100f:0.#} %"
            + (fortifyLeft > 0 ? $" · activa {fortifyLeft:0.0} s" : "");
        if (GUILayout.Button(fortifyText)) Player.Fortify();
        GUILayout.EndArea();
        PassivePanel(h);
    }

    string FormatDefence(Loadout l, bool magical)
    {
        if (Player.Sheet.IsEmpty) return $"{l.DefenceReduction(magical) * 100f:0} %";
        float total = Player.Sheet.Reduction(magical) * 100f;
        float armour = Player.Sheet.ReductionOf(magical, StatSources.ArmourSource) * 100f;
        return Mathf.Abs(total - armour) >= 0.5f
            ? $"{total:0} % (de {armour:0} % a {total:0} %)"
            : $"{total:0} %";
    }

    // The passives beside the stats: rank, + and −, and the points left (Core/PassiveBuild). Class passives only for their class.
    void PassivePanel(float h)
    {
        var pb = Player.Passives.Build;
        GUILayout.BeginArea(new Rect(30 + PanelWidth, 40, PassivePanelWidth, h - 170), GUI.skin.box);
        GUILayout.Label($"PASIVAS · puntos sin gastar {pb.Left} de {pb.Points}", small);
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
