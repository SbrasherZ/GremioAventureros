using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The "Personaje" page (docs/borradores/hud/menu_r6): who the player is, their figure, their stats with + and −, and what those
// give. The mouse on a stat or a figure tells its numbers in full.
public partial class GuildBootstrap
{
    void DrawStatsPage(Rect page)
    {
        var stats = guild.PlayerStats;
        var me = guild.PlayerAdventurer;

        // Who.
        float left = HudKit.Px(356f), y = page.y;
        InventoryPreviewDraw(new Rect(page.x, page.y, left, page.height), buttons: false);
        float x = page.x + HudKit.Px(16f), w = left - HudKit.Px(30f);
        y += HudKit.Px(10f);
        string alias = guild.PlayerLook?.Alias;
        if (!string.IsNullOrWhiteSpace(alias))
        {
            HudKit.Text(new Rect(x, y, w, HudKit.Px(20f)), $"«{alias}»", 15f, HudKit.Dim, outline: true);
            y += HudKit.Px(22f);
        }
        HudKit.Text(new Rect(x, y, w, HudKit.Px(44f)), stats.Level.ToString(), 42f, HudKit.Pale, big: true, outline: true);
        y += HudKit.Px(46f);
        HudKit.Text(new Rect(x, y, w, HudKit.Px(22f)), guild.ClassPending ? Loc.T("Sin clase", "No class") : DisplayText.Of(guild.PlayerClass), 17f, HudKit.White, big: true, outline: true);
        y += HudKit.Px(23f);
        bool top = stats.Level >= (me?.LevelCap ?? BossXp.MaxLevel), byRank = me != null && me.LevelCap < BossXp.MaxLevel;
        HudKit.Text(new Rect(x, y, w, HudKit.Px(19f)), !top ? $"{guild.PlayerExperience} / {BossXp.ToNextLevel(stats.Level)} exp"
            : byRank ? Loc.T($"Asciende a rango {me.Rank + 1} para seguir", $"Reach Rank {me.Rank + 1} to go on") : Loc.T("Nivel máximo por ahora", "Highest level for now"), 13f, HudKit.Dim, outline: true);

        // Stats.
        x = page.x + left + HudKit.Px(28f);
        w = page.xMax - x;
        y = page.y;
        HudKit.Text(new Rect(x, y, w, HudKit.Px(28f)), Loc.T("Atributos", "Attributes"), 20f, HudKit.White, big: true);
        var points = new Rect(x + w * 0.5f, y, w * 0.5f, HudKit.Px(28f));
        if (stats.Unspent > 0)
            HudKit.Text(points, stats.Unspent == 1 ? Loc.T("1 punto para repartir", "1 point to spend") : Loc.T($"{stats.Unspent} puntos para repartir", $"{stats.Unspent} points to spend"), 16f, HudKit.Good, big: true, anchor: TextAnchor.MiddleRight);
        HudKit.Tip(points, null, Loc.T($"{StatRules.PointsAt(stats.Level)} puntos en total a nivel {stats.Level}. Ningún atributo pasa de {stats.Cap} por ahora.",
            $"{StatRules.PointsAt(stats.Level)} points in all at level {stats.Level}. No attribute goes over {stats.Cap} for now."));
        y += HudKit.Px(35f);

        float row = HudKit.Px(44f), gap = HudKit.Px(5f), btn = HudKit.Px(38f), btnH = HudKit.Px(29f);
        for (int i = 0; i < StatBlock.Count; i++)
        {
            var stat = (Stat)i;
            var r = new Rect(x, y, w, row);
            bool raised = stats[stat] > StatTuning.StatStart;
            HudKit.Card(r);
            HudKit.Fill(new Rect(r.x, r.y, HudKit.Px(3f), r.height), raised ? HudKit.Good : HudKit.Dim);
            HudKit.Fit(new Rect(x + HudKit.Px(16f), y, HudKit.Px(150f), row), DisplayText.Of(stat), 16.5f, HudKit.White, big: true);
            HudKit.Fit(new Rect(x + HudKit.Px(170f), y, w - HudKit.Px(330f), row), StatShortEffect(stat), 13.5f, HudKit.Dim);
            float bx = r.xMax - (btn * 2f + HudKit.Px(18f)), by = y + (row - btnH) * 0.5f;
            HudKit.Text(new Rect(bx - HudKit.Px(76f), y, HudKit.Px(62f), row), stats[stat].ToString(), 20f, HudKit.White, big: true, anchor: TextAnchor.MiddleRight);
            HudKit.Tip(new Rect(r.x, r.y, bx - r.x, r.height), DisplayText.Of(stat), StatDetail(stat, stats));
            if (HudKit.Button(new Rect(bx, by, btn, btnH), "−", HudKit.Look.Dark, stats.CanRefund(stat), size: 16f) && stats.Refund(stat)) RefreshBossHoloPanel();
            if (HudKit.Button(new Rect(bx + btn + HudKit.Px(8f), by, btn, btnH), "+", HudKit.Look.Gold, stats.CanSpend(stat), size: 24f)) SpendPlayerStat(stat);
            y += row + gap;
        }

        // What it all gives.
        y += HudKit.Px(9f);
        var gear = guild.PlayerGear;
        var main = gear.MainHand?.Weapon;
        var off = gear.OffHand?.Weapon;
        var (resource, _, most) = BossResource();
        int mainDamage = WeaponHistoryRules.EffectiveDamage(main); // with its temper and its kills, as it hits
        var fight = FightSummary();
        float extraCrit = ExtraCrit;
        var now = PlayerSurvival(); // hunger, thirst and the last dish: the fight counts them too
        var cells = new List<(string label, string value, Func<string> tip)>
        {
            (Loc.T("Vida", "Health"), $"{fight.MaxHealth * now.MaxHealthMult:0}", () => Loc.T("Ya cuenta tu hambre, tu sed y tu último plato.", "Your hunger, your thirst and your last dish are already counted.")),
            (Loc.T("Resistencia", "Stamina"), $"{StatRules.MaxStamina(stats) * now.MaxStaminaMult:0}", () => Loc.T("La gastan correr, esquivar y bloquear.", "Spent on running, dodging and blocking.")),
            (resource is SkillResource kind ? Sentence(DisplayText.Of(kind)) : Loc.T("Recurso", "Resource"), resource == null ? "—" : $"{most:0}", () => Loc.T("Lo gastan tus habilidades.", "Spent by your skills.")),
            (Loc.T("Daño", "Damage"), main != null ? mainDamage.ToString() : "—", () => (main == null ? Loc.T("Sin arma en la mano principal.", "No weapon in the main hand.")
                : Loc.T($"Mano principal: {mainDamage}, por ×{StatRules.Potency(stats, main):0.00} de tu {DisplayText.Of(main.Traits.Stat)}.", $"Main hand: {mainDamage}, times ×{StatRules.Potency(stats, main):0.00} from your {DisplayText.Of(main.Traits.Stat)}."))
                + (off != null ? Loc.T($"\nMano secundaria: {WeaponHistoryRules.EffectiveDamage(off)}.", $"\nOff hand: {WeaponHistoryRules.EffectiveDamage(off)}.") : "")),
            (HiddenStatText.Name(HiddenStat.PhysicalDefence), HiddenStatText.Total(inventoryStats, HiddenStat.PhysicalDefence), () => HiddenStatText.Tip(inventoryStats, HiddenStat.PhysicalDefence)),
            (HiddenStatText.Name(HiddenStat.MagicalDefence), HiddenStatText.Total(inventoryStats, HiddenStat.MagicalDefence), () => HiddenStatText.Tip(inventoryStats, HiddenStat.MagicalDefence)),
            (Loc.T("Crítico", "Crit"), $"{StatRules.CritChance(stats, extraCrit + now.CritBonus) * 100f:0.#} %", () => Loc.T($"Probabilidad de golpe crítico.\nUn crítico físico pega ×{StatRules.CritMultiplier(stats, false, fight.CritMultiplierFactor):0.00} y uno mágico ×{StatRules.CritMultiplier(stats, true, fight.CritMultiplierFactor):0.00}.",
                $"Chance of a critical hit.\nA physical one hits ×{StatRules.CritMultiplier(stats, false, fight.CritMultiplierFactor):0.00}, a magic one ×{StatRules.CritMultiplier(stats, true, fight.CritMultiplierFactor):0.00}.")
                + (extraCrit > 0f ? Loc.T($"\nTu título, tu senda y tu mascota suman {extraCrit * 100f:0.#} %.", $"\nYour title, path and pet add {extraCrit * 100f:0.#}%.") : "")
                + (now.CritBonus > 0f ? Loc.T($"\nTu último plato suma {now.CritBonus * 100f:0.#} %.", $"\nYour last dish adds {now.CritBonus * 100f:0.#}%.") : "")),
            (Loc.T("Peso", "Weight"), $"{gear.CombatLoadout().Weight:0.0} kg", GearWeightDetail),
        };
        float g = HudKit.Px(8f), cw = (w - g * 3f) / 4f, ch = HudKit.Px(42f);
        for (int i = 0; i < cells.Count; i++)
        {
            var r = new Rect(x + i % 4 * (cw + g), y + i / 4 * (ch + g), cw, ch);
            HudKit.Card(r);
            HudKit.Fit(new Rect(r.x + HudKit.Px(10f), r.y, r.width * 0.54f - HudKit.Px(10f), ch), cells[i].label, 13f, HudKit.Dim);
            HudKit.Fit(new Rect(r.x + r.width * 0.54f, r.y, r.width * 0.46f - HudKit.Px(10f), ch), cells[i].value, 16.5f, HudKit.White, big: true, anchor: TextAnchor.MiddleRight);
            if (cells[i].tip != null && HudKit.Hovered(r)) HudKit.Tip(r, cells[i].label, cells[i].tip());
        }
    }

    // The arena's own sums (its C panel uses the same), with the gear worn and the passives bought.
    CombatStatSummary FightSummary() => CombatStatSummary.Compute(guild.PlayerStats, guild.PlayerGear.CombatLoadout(), null,
        new PassiveCombat(guild.PlayerPassives), 1f, CombatRules.BodyKg(guild.PlayerLook));

    string GearWeightDetail()
    {
        var carried = guild.PlayerGear.CombatLoadout();
        var fight = FightSummary();
        float felt = StatRules.FeltKg(guild.PlayerStats, carried.Weight);
        return Loc.IsEnglish
            ? $"Armour {carried.ArmourKg:0.0} kg & weapons {carried.Weight - carried.ArmourKg:0.0} kg"
              + (felt < carried.Weight - 0.05f ? $"; feels like {felt:0.0} kg with your Strength" : "")
              + $"\nDodge: {fight.DodgeVigor:0.0} stamina, {fight.DodgeDistance:0.0} m"
              + $"\nSprint: {CombatRules.SprintVigor(felt):0.0} stamina/s, {CombatRules.GearSpeed(felt) * CombatRules.RunFactor(CombatTuning.PlayerBodyKg + felt) / CombatTuning.RunFactorAtBody * 100f:0}% unencumbered speed"
              + $"\nKnockback resistance mass: {CombatRules.PlayerKg(carried, CombatRules.BodyKg(guild.PlayerLook)):0} kg"
            : $"Armadura {carried.ArmourKg:0.0} kg y armas {carried.Weight - carried.ArmourKg:0.0} kg"
              + (felt < carried.Weight - 0.05f ? $"; con tu Fuerza lo sientes como {felt:0.0} kg" : "")
              + $"\nPaso rápido: {fight.DodgeVigor:0.0} de resistencia, {fight.DodgeDistance:0.0} m"
              + $"\nCorrer: {CombatRules.SprintVigor(felt):0.0} de resistencia por segundo, {CombatRules.GearSpeed(felt) * CombatRules.RunFactor(CombatTuning.PlayerBodyKg + felt) / CombatTuning.RunFactorAtBody * 100f:0} % de la velocidad sin equipo"
              + $"\nPeso total contra los empujes: {CombatRules.PlayerKg(carried, CombatRules.BodyKg(guild.PlayerLook)):0} kg";
    }

    static string StatShortEffect(Stat stat) => stat switch
    {
        Stat.Strength => Loc.T("Armas pesadas, empuje y bloqueo", "Heavy weapons, push and block"),
        Stat.Dexterity => Loc.T("Velocidad de ataque y esquive", "Attack speed and dodge"),
        Stat.Intelligence => Loc.T("Maná y daño mágico", "Mana and spell damage"),
        Stat.Wisdom => Loc.T("Recuperar maná y curar", "Mana recovery and healing"),
        Stat.Constitution => Loc.T("Vida, aplomo y resistencia a estados", "Health, poise and status resistance"),
        Stat.Charisma => Loc.T("Todavía no hace nada", "Does nothing yet"),
        _ => Loc.T("Probabilidad de crítico", "Critical chance"),
    };

    // Everything a stat does, with its number now and with one point more.
    float ExtraCrit => GuildBonuses.Of(guild, default).Crit; // title, path and pet: the fight adds them too

    string StatDetail(Stat stat, StatBlock now)
    {
        if (stat == Stat.Charisma) return Loc.T("Todavía no hace nada en el juego.", "Does nothing in the game yet.");
        var next = now.Copy();
        next.Set(stat, now[stat] + 1);
        var lines = new List<string>();
        var fight = FightSummary(); // the same factors as the cards
        void Line(string es, string en, Func<StatBlock, float> value, string format, string unit = "", string before = "")
        {
            string a = value(now).ToString(format), b = value(next).ToString(format);
            lines.Add($"{Loc.T(es, en)}: {before}{a}{unit}" + (a == b ? "" : $" → {before}{b}{unit}"));
        }
        if (stat != Stat.Luck) // no weapon scales with it
            Line("Daño de las armas que usan este atributo", "Damage of weapons using this attribute", b => StatRules.Potency(b, stat), "0.00", before: "×");
        switch (stat)
        {
            case Stat.Strength:
                Line("Fuerza al empujar", "Push strength", StatRules.Push, "0.#");
                Line("Gasto al bloquear", "Cost of blocking", StatRules.BlockVigorFactor, "0.000", before: "×");
                Line("10 kg de equipo se sienten como", "10 kg of gear feel like", b => StatRules.FeltKg(b, 10f), "0.0", " kg");
                break;
            case Stat.Dexterity:
                Line("Velocidad de ataque", "Attack speed", StatRules.AttackSpeedFactor, "0.000", before: "×");
                Line("Velocidad al tensar arco o ballesta", "Draw speed of bows and crossbows", StatRules.DrawSpeedFactor, "0.000", before: "×");
                Line("Velocidad al correr", "Running speed", StatRules.RunDexterity, "0.000", before: "×");
                Line("Distancia del paso rápido", "Quick step distance", StatRules.Agility, "0.000", before: "×");
                Line("Gasto del paso rápido y tiempo en levantarte", "Quick step cost and time to get up", StatRules.Quickness, "0.000", before: "×");
                Line("Tiempo sin recibir daño al esquivar", "Time out of harm in a dodge", b => StatRules.DodgeInvulnerable(b), "0.000", " s");
                Line("Daño del crítico físico", "Physical critical damage", b => StatRules.CritMultiplier(b, false, fight.CritMultiplierFactor), "0.000", before: "×");
                break;
            case Stat.Intelligence:
                Line("Maná máximo", "Maximum mana", StatRules.MaxMana, "0.#");
                Line("Daño del crítico mágico", "Magic critical damage", b => StatRules.CritMultiplier(b, true, fight.CritMultiplierFactor), "0.000", before: "×");
                break;
            case Stat.Wisdom:
                Line("Curación", "Healing", b => StatRules.HealFactor(b), "0.00", before: "×");
                Line("Maná por segundo en combate", "Mana per second in combat", b => StatRules.ManaRegen(b, true), "0.00");
                Line("Maná por segundo fuera de combate", "Mana per second out of combat", b => StatRules.ManaRegen(b, false), "0.00");
                Line("Congelación, electrocución, ralentización y maldición duran", "Chill, shock, slow and curse last", b => -100f * StatRules.StatusResist(b, AdventurersGuild.Core.Status.Chill), "0.0", " %");
                break;
            case Stat.Constitution:
                Line("Vida máxima", "Maximum health", b => StatRules.MaxHealth(b) * fight.LivingBulwarkFactor, "0");
                Line("Aplomo contra los empujes", "Poise against pushes", StatRules.Poise, "0.#");
                Line("Quemadura, veneno y sangrado duran", "Burn, poison and bleed last", b => -100f * StatRules.StatusResist(b, AdventurersGuild.Core.Status.Burn), "0.0", " %");
                Line("Congelación, electrocución, ralentización y maldición duran", "Chill, shock, slow and curse last", b => -100f * StatRules.StatusResist(b, AdventurersGuild.Core.Status.Chill), "0.0", " %");
                break;
            default:
                Line("Probabilidad de crítico", "Critical chance", b => 100f * StatRules.CritChance(b, ExtraCrit), "0.0", " %");
                break;
        }
        if (now[stat] >= StatTuning.SoftCapFrom)
            lines.Add(Loc.T($"Desde {StatTuning.SoftCapFrom:0}, cada punto vale la mitad: los tuyos cuentan como {now.E(stat):0.#}.", $"From {StatTuning.SoftCapFrom:0} on each point is worth half: yours count as {now.E(stat):0.#}."));
        lines.Add(now[stat] >= now.Cap ? Loc.T($"Está al máximo de tu nivel ({now.Cap}).", $"At your level's cap ({now.Cap}).") : Loc.T("La flecha es lo que da un punto más.", "The arrow is what one more point gives."));
        return string.Join("\n", lines);
    }
}
