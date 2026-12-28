using System;
using System.Collections.Generic;
using AdventurersGuild.Core;

// The complete text of a skill or a passive (author, 2026-12-28: «que especifique todo sin saltear nada»): the tooltip with its
// numbers, how it behaves, and what every state it names does.
public static partial class DisplayText
{
    public static string SkillDetail(SkillRecipe r, BossGear gear, StatBlock stats, PassiveCombat passives)
    {
        if (r == null) return "";
        var lines = new List<string>();
        void Add(string es, string en) => lines.Add("· " + Loc.T(es, en));

        switch (r.Shape)
        {
            case SkillShape.Melee: Add("Alcanza a un solo enemigo", "Reaches a single enemy"); break;
            case SkillShape.Cone: Add("Alcanza a todos los que estén delante, dentro del cono", "Reaches everyone in front, inside the cone"); break;
            case SkillShape.Area: Add("Alcanza a todos los que tengas alrededor, dentro del radio", "Reaches everyone around you, inside the radius"); break;
            case SkillShape.Ground: Add("Cae donde apuntas y alcanza a todos dentro del radio", "Lands where you aim and reaches everyone inside the radius"); break;
            case SkillShape.Ally: Add($"La recibe el aliado que mires a {r.Range:0} m o menos, o tú si no miras a ninguno", $"Goes to the ally you look at within {r.Range:0} m, or to you if none"); break;
            case SkillShape.Line: Add("Alcanza a todos los que estén en la línea", "Reaches everyone on the line"); break;
        }
        if (r.Shape == SkillShape.Shot && r.Arrows > 1) Add($"Suelta {r.Arrows} proyectiles abiertos en {r.Angle:0}°; un mismo enemigo puede recibir varios", $"Looses {r.Arrows} projectiles over {r.Angle:0}°; one enemy can take several");
        if (r.Has(SkillEffectKind.Homing))
        {
            bool needs = r.Sum(SkillEffectKind.Homing) > 0f;
            Add(needs ? $"Necesita un enemigo a {SkillTuning.MarkHalfAngle:0}° o menos de la mira" : $"Persigue al enemigo que tengas a {SkillTuning.MarkHalfAngle:0}° o menos de la mira; sin ninguno, va recto",
                needs ? $"Needs an enemy within {SkillTuning.MarkHalfAngle:0}° of the crosshair" : $"Follows an enemy within {SkillTuning.MarkHalfAngle:0}° of the crosshair; with none it flies straight");
        }
        if (r.Interval > 0f && (r.Hits > 1 || SkillRules.IsZone(r))) Add($"Actúa cada {r.Interval:0.##} s", $"Acts every {r.Interval:0.##} s");
        if (r.InvulnerableDash) Add("No recibes daño mientras te desplazas", "You take no damage while you dash");
        else if (r.Sum(SkillEffectKind.SelfDash) > 0f && r.Has(SkillEffectKind.Damage)) Add("El desplazamiento se detiene al llegar a un enemigo", "The dash stops on reaching an enemy");
        if (r.Has(SkillEffectKind.Stun)) Add($"Tras un aturdimiento, el enemigo resiste otro durante {SkillTuning.StunResist:0} s", $"After a stun the enemy resists another for {SkillTuning.StunResist:0} s");
        if (r.Has(SkillEffectKind.Provoke)) Add($"Los enemigos a {SkillTuning.ProvokeRadius:0} m van a por ti; un jefe, solo {SkillTuning.BossProvokeSeconds:0} s, y luego lo ignora {SkillTuning.BossProvokeImmunity:0} s",
            $"Enemies within {SkillTuning.ProvokeRadius:0} m go for you; a boss for {SkillTuning.BossProvokeSeconds:0} s only, then ignores it for {SkillTuning.BossProvokeImmunity:0} s");
        if (r.Has(SkillEffectKind.Stealth)) Add($"En sigilo los enemigos no te ven, salvo a menos de {SkillTuning.StealthNearRange:0} m", $"In stealth enemies cannot see you, unless closer than {SkillTuning.StealthNearRange:0} m");
        if (r.Has(SkillEffectKind.Silence)) Add("Corta el hechizo que el enemigo esté preparando", "Cuts off the spell an enemy is preparing");
        if (r.Has(SkillEffectKind.Riposte)) Add("Si bloqueas un golpe en esa ventana, respondes con el daño de la habilidad", "Block a blow in that window and you strike back with the skill's damage");
        if (r.Has(SkillEffectKind.ForcedPush)) Add($"A un gigante de {SkillTuning.HugeWeight:0} kg o más solo lo mueve {SkillTuning.HugeNudgeMetres:0.#} m", $"A giant of {SkillTuning.HugeWeight:0} kg or more moves only {SkillTuning.HugeNudgeMetres:0.#} m");
        if (r.Has(SkillEffectKind.Push)) Add("Cuánto empuja depende también de tu Fuerza y del peso del enemigo", "How far it pushes also depends on your Strength and the enemy's weight");
        if (r.Has(SkillEffectKind.Cleanse)) Add("Quita el estado negativo al que más tiempo le queda", "Removes the negative state with the most time left");
        if (SkillRules.Shields(r)) Add("La barrera recibe el daño antes que la vida", "The barrier takes damage before health does");
        if (r.Resource == SkillResource.Mana && r.Cost > 0f) Add($"Después de usarla, el maná tarda {SkillTuning.VigorHold:0.#} s más en volver a subir", $"After using it, mana takes {SkillTuning.VigorHold:0.#} s more to start coming back");
        if (r.Level > 1) Add($"Se abre en el nivel {r.Level}", $"Opens at level {r.Level}");

        string text = SkillTooltip(r, gear, stats, passives);
        if (lines.Count > 0) text += "\n\n" + string.Join("\n", lines);
        return text + Glossary(text, r);
    }

    public static string PassiveDetail(PassiveId id, int rank, int pointsLeft)
    {
        string text = PassiveTooltip(id, rank, pointsLeft);
        return text + Glossary(text, null);
    }

    // What each state named in the text does; a skill's own are taken from its effects as well.
    static string Glossary(string text, SkillRecipe r)
    {
        var found = new List<string>();
        foreach (Buff b in Enum.GetValues(typeof(Buff)))
            if (text.IndexOf(Of(b), StringComparison.OrdinalIgnoreCase) >= 0) found.Add($"{Of(b)}: {Meaning(b)}");
        foreach (Status s in Enum.GetValues(typeof(Status)))
        {
            bool own = s == Status.Slow && r != null && r.Has(SkillEffectKind.Slow);
            if (own || text.IndexOf(Of(s), StringComparison.OrdinalIgnoreCase) >= 0) found.Add($"{Of(s)}: {Meaning(s)}");
        }
        return found.Count == 0 ? "" : "\n\n" + string.Join("\n", found);
    }

    static string Percent(float factor) => $"{Math.Abs(factor - 1f) * 100f:0.#} %";

    static string Meaning(Buff b) => b switch
    {
        Buff.Might => Loc.T($"haces {Percent(SkillTuning.MightDamage)} más de daño", $"you deal {Percent(SkillTuning.MightDamage)} more damage"),
        Buff.Haste => Loc.T($"atacas y te mueves {Percent(SkillTuning.HasteSpeed)} más rápido", $"you attack and move {Percent(SkillTuning.HasteSpeed)} faster"),
        Buff.Guard => Loc.T($"recibes {Percent(SkillTuning.GuardTaken)} menos de daño", $"you take {Percent(SkillTuning.GuardTaken)} less damage"),
        Buff.Bless => Loc.T($"los estados negativos duran {Percent(SkillTuning.BlessStatusFactor)} menos", $"negative states last {Percent(SkillTuning.BlessStatusFactor)} less"),
        _ => Loc.T($"atacas {Percent(SkillTuning.FlurryAttackSpeed)} más rápido", $"you attack {Percent(SkillTuning.FlurryAttackSpeed)} faster"),
    };

    static string Meaning(Status s) => s switch
    {
        Status.Burn => Loc.T($"quita {CombatTuning.BurnPerSecond:0.#} de vida por segundo", $"takes {CombatTuning.BurnPerSecond:0.#} health a second"),
        Status.Poison => Loc.T($"quita {CombatTuning.PoisonPerSecondPerStack:0.#} de vida por segundo, se acumula hasta {CombatTuning.PoisonMaxStacks} veces, y la víctima se cura {Percent(CombatTuning.PoisonHealFactor)} menos",
            $"takes {CombatTuning.PoisonPerSecondPerStack:0.#} health a second, stacks up to {CombatTuning.PoisonMaxStacks} times, and its victim heals {Percent(CombatTuning.PoisonHealFactor)} less"),
        Status.Bleed => Loc.T($"quita {CombatTuning.BleedPerSecond:0.#} de vida por segundo mientras la víctima se mueve o ataca", $"takes {CombatTuning.BleedPerSecond:0.#} health a second while its victim moves or attacks"),
        Status.Chill => Loc.T($"la víctima se mueve y ataca {Percent(CombatTuning.ChillSlow)} más lento", $"its victim moves and attacks {Percent(CombatTuning.ChillSlow)} slower"),
        Status.Shock => Loc.T("corta lo que la víctima estaba haciendo y no la deja actuar un instante", "cuts off what its victim was doing and stops it for an instant"),
        Status.Slow => Loc.T($"la víctima se mueve {Percent(CombatTuning.SlowFactor)} más lento", $"its victim moves {Percent(CombatTuning.SlowFactor)} slower"),
        _ => Loc.T($"la víctima hace {Percent(CombatTuning.CurseDamageFactor)} menos de daño y se cura {Percent(CombatTuning.CurseHealFactor)} menos", $"its victim deals {Percent(CombatTuning.CurseDamageFactor)} less damage and heals {Percent(CombatTuning.CurseHealFactor)} less"),
    };
}
