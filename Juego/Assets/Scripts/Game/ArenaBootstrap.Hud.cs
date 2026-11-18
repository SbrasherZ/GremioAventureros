using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The arena's combat HUD, with OnGUI: health, vigor and statuses bottom left, the wave and experience at the top, a bar over
// each enemy with its name and modifiers in Spanish, the boss's bar, the controls on the right, and with Tab the numbers.
public sealed partial class ArenaBootstrap
{
    readonly List<string> notes = new List<string>();
    readonly List<(Vector3 at, string text, Color color, float born)> floaters = new List<(Vector3, string, Color, float)>();
    string banner;
    float bannerUntil, hurtUntil, hurtStrength;
    GUIStyle small, centred, big, tagStyle, floating;
    Texture2D eyeHalfTex, eyeOpenTex;

    public IReadOnlyList<string> Notes => notes;

    public void Note(string line)
    {
        notes.Add(line);
        if (notes.Count > 12) notes.RemoveAt(0);
    }

    void Banner(string text, float seconds)
    {
        banner = text;
        bannerUntil = Time.unscaledTime + seconds;
    }

    public void Hurt(float amount)
    {
        hurtUntil = Time.unscaledTime + 0.35f;
        hurtStrength = Mathf.Clamp(amount / 20f, 0.25f, 0.6f);
        if (ShowNumbers) floaters.Add((Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.4f, $"-{amount:0.#}", new Color(1f, 0.35f, 0.3f), Time.unscaledTime));
    }

    public void Floating(ArenaEnemy e, string text, Color c) => floaters.Add((e.Center + Vector3.up * (e.Height * 0.6f), text, c, Time.unscaledTime));

    public void Floating(Vector3 at, string text, Color c) => floaters.Add((at, text, c, Time.unscaledTime));

    // A blow of the player landed: floating number and a line in the log when the numbers are shown; "desviado" always.
    public void Struck(ArenaEnemy e, Blow b, Wound w, bool behind)
    {
        string hand = b.Hand == 1 ? "mano izq." : b.Hand == 2 ? "dos armas" : "mano der.";
        if (ShowNumbers)
        {
            floaters.Add((e.Center + Vector3.up * (e.Height * 0.5f), $"{w.Damage:0.#}", w.Deflected ? new Color(0.7f, 0.7f, 0.75f) : b.Heavy ? new Color(1f, 0.6f, 0.2f) : Color.white, Time.unscaledTime));
            Note($"{(b.Heavy ? "Pesado" : "Golpe")} ({hand}, {KindName(b.Kind)}) {b.Damage:0.#} → {w.Damage:0.#}" + (behind ? " · por la espalda" : "")
                + (w.Deflected ? " · desviado" : "") + (w.GuardBroken ? " · rompe la guardia" : "") + $" · {e.Name} {e.Health:0}/{e.MaxHealth:0}");
        }
        else if (w.Deflected) Floating(e, "desviado", new Color(0.75f, 0.75f, 0.8f));
    }

    static string KindName(DamageKind k) => k switch { DamageKind.Slash => "corte", DamageKind.Pierce => "perforación", DamageKind.Blunt => "contundente", _ => "mágico" };

    void Floaters() => floaters.RemoveAll(f => Time.unscaledTime - f.born > 1.1f);

    void Styles()
    {
        if (small != null) return;
        small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
        centred = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        big = new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        tagStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold };
        floating = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
    }

    void OnGUI()
    {
        if (Player == null) return;
        Styles();
        float w = Screen.width, h = Screen.height;

        if (Time.unscaledTime < hurtUntil)
        {
            GUI.color = new Color(0.8f, 0, 0, hurtStrength * (hurtUntil - Time.unscaledTime) / 0.35f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        }
        if (outingState == OutingState.RoomTransition)
        {
            float t = 1f - Mathf.Clamp01((nextOutingStepAt - Time.unscaledTime) / OutingTuning.RoomTransitionSeconds);
            GUI.color = new Color(0, 0, 0, t * 0.85f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
        }
        GUI.color = Color.white;

        EnemyBars();
        foreach (var (at, text, color, born) in floaters)
        {
            var p = Player.View.WorldToScreenPoint(at + Vector3.up * (Time.unscaledTime - born) * 0.8f);
            if (p.z <= 0) continue;
            GUI.color = new Color(0, 0, 0, 0.8f);
            GUI.Label(new Rect(p.x - 79, h - p.y - 14, 160, 30), text, floating);
            GUI.color = color;
            GUI.Label(new Rect(p.x - 80, h - p.y - 15, 160, 30), text, floating);
        }
        GUI.color = Color.white;

        // Crosshair, awareness indicator, and the charge level beside it.
        GUI.Label(new Rect(w / 2 - 10, h / 2 - 12, 20, 24), "+", centred);
        AwarenessIndicator(w, h);
        if (Player.Current == ArenaPlayer.Action.Charge)
        {
            string dots = "";
            // A bow's draw fills the same dots, then "listo"; over-drawn they show the charge level.
            bool draw = Player.Loadout.Draws && Player.ChargeLevel == 0;
            int filled = draw ? (int)(Player.DrawProgress * CombatTuning.ChargeLevels) : Player.ChargeLevel;
            for (int i = 1; i <= CombatTuning.ChargeLevels; i++) dots += i <= filled ? "●" : "○";
            if (draw && Player.DrawProgress >= 1) dots = "listo";
            // The heavy's side beside the dots (ArenaPlayer.HeavyArc): a flick of the view while charging changes it.
            if (!Player.Loadout.IsRanged)
                dots = Player.HeavyArc switch { HeavyArc.Left => "◀ " + dots, HeavyArc.Right => dots + " ▶", HeavyArc.Overhead => "▼ " + dots + " ▼", _ => dots };
            GUI.color = new Color(1f, 0.8f, 0.4f);
            GUI.Label(new Rect(w / 2 - 80, h / 2 + 14, 160, 22), dots, centred);
            GUI.color = Color.white;
        }

        // Health, vigor, statuses.
        float x = 20, y = h - 110;
        foreach (Status s in System.Enum.GetValues(typeof(Status)))
            if (Player.Statuses.Has(s))
            {
                string text = $"[{DisplayText.Of(s)} {Player.Statuses.Remaining(s):0.0}s" + (s == Status.Poison ? $" ×{Player.Statuses.Stacks(s)}]" : "]");
                GUI.color = StatusColor(s);
                GUI.Label(new Rect(x, y - 24, 220, 22), text, small);
                x += 160;
            }
        foreach (Buff b in System.Enum.GetValues(typeof(Buff)))
            if (Player.Buffs.Has(b))
            {
                GUI.color = new Color(0.55f, 0.85f, 1f);
                GUI.Label(new Rect(x, y - 24, 220, 22), $"[{DisplayText.Of(b)} {Player.Buffs.Remaining(b):0.0}s]", small);
                x += 160;
            }
        GUI.color = Color.white;
        SkillSlots(w, h);
        Bar(new Rect(20, h - 100, 320, 22), Player.Health / Player.MaxHealth, new Color(0.75f, 0.12f, 0.1f), $"VIDA  {Player.Health:0}/{Player.MaxHealth:0}" + (Player.GodMode ? "  (invulnerable)" : ""));
        if (Player.Sneaking)
        {
            GUI.color = new Color(0.65f, 0.9f, 1f);
            GUI.Label(new Rect(350, h - 100, 120, 22), "Sigilo", small);
            GUI.color = Color.white;
        }
        Bar(new Rect(20, h - 72, 320, 18), Player.Vigor.Current / Player.Vigor.Max, new Color(0.25f, 0.65f, 0.25f), $"VIGOR  {Player.Vigor.Current:0}/{Player.Vigor.Max:0}" + (Player.Sprinting ? "  (corriendo)" : ""));
        var l = Player.Loadout;
        if (Player.Magazine is Magazine mag)
        {
            string bolts = mag.Reloading ? $"RECARGANDO  {mag.ReloadLeft:0.0} s" : $"VIROTES  {mag.Loaded}/{mag.Size}";
            Bar(new Rect(350, h - 72, 180, 18), mag.Reloading ? 1 - mag.ReloadLeft / mag.ReloadTime : mag.Loaded / (float)mag.Size, new Color(0.75f, 0.55f, 0.2f), bolts);
        }
        else if (l.IsMagic || (SkillsAvailable && Player.Skills.Slots.Length > 0 && Player.Skills.Slots[0].Resource == SkillResource.Mana))
        {
            Bar(new Rect(350, h - 72, 180, 18), Player.Mana.Current / Player.Mana.Max, new Color(0.25f, 0.45f, 0.9f), $"MANÁ  {Player.Mana.Current:0}/{Player.Mana.Max:0}");
            if (l.IsMagic && l.SpellBoost > 0) GUI.Label(new Rect(540, h - 72, 420, 22), $"Orbe: hechizos +{l.SpellBoost:0.#} · maná ×{l.RecoveryFactor:0.##}", small);
        }
        GUI.Label(new Rect(20, h - 48, 700, 22), $"[{LoadoutIndex + 1}] {LoadoutNames[LoadoutIndex]}: {DisplayText.WeaponName(l.Main)} [{DisplayText.Of(l.Main.Rarity)}]"
            + (l.Off != null ? $" + {DisplayText.WeaponName(l.Off)} [{DisplayText.Of(l.Off.Rarity)}]" : "") + $"   velocidad {l.Speed:0.00} · equipo {CombatTuning.PlayerBodyKg + l.Weight:0} kg · {DisplayText.Of(l.WeightClass)} · {BuildName}", small);
        if (ShowNumbers)
        {
            var m = l.MainProfile;
            GUI.Label(new Rect(20, h - 28, 900, 22), $"daño {l.MainDamage:0.#} {KindName(m.Kind)}" + (m.Area > 0 ? $" (área {m.Area:0.#} m)" : "") + $" · alcance {m.Reach:0.#} m"
                + (l.IsMagic ? $" · básico gratis · cargado {CombatRules.HeavyManaCost(l, 1):0}-{CombatRules.HeavyManaCost(l, CombatTuning.ChargeLevels):0} maná"
                    : $" · golpe {CombatRules.LightVigorCost(l):0} vigor · pesado {CombatRules.HeavyVigorCost(l, 1):0}-{CombatRules.HeavyVigorCost(l, CombatTuning.ChargeLevels):0}") + $" · guardia {l.Guard.reduction:P0}"
                + (l.OffProfile is WeaponProfile o && o.Power > 0 ? $" · secundaria {o.Damage * CombatTuning.OffHandShare:0.#}" : ""), small);
        }

        // The room or wave, the haul, the experience, the deaths.
        int alive = 0;
        bool bossAlive = false;
        foreach (var e in Enemies)
            if (e && e.Alive && !e.Ally)
            {
                alive++;
                if (e.Spec.IsBoss) bossAlive = true;
            }
        if (Duelists != null) DuelHud(w);
        else if (ActiveOuting != null && Cave != null)
        {
            var ch = CurrentCaveChamber();
            string place = ch == null ? "Pasaje" : ch.Secret ? "Cámara secreta" : ch.PlanRoom >= 0 ? DisplayText.Of(ch.Kind) : "Caverna";
            GUI.Label(new Rect(w / 2 - 360, 8, 720, 24),
                $"{ActiveOuting.Mission.Name} · {place} · quedan {alive}", centred);
            string weaponsText = OutingHaul.Weapons.Count > 0
                ? $" · {OutingHaul.Weapons.Count} {(OutingHaul.Weapons.Count == 1 ? "arma" : "armas")}"
                : "";
            GUI.Label(new Rect(w / 2 - 260, bossAlive ? 76 : 32, 520, 22),
                $"Botín: {Currency.Format(OutingHaul.Copper)} · {OutingHaul.TotalResourceUnits} recursos{weaponsText}", centred);

            var near = outingState == OutingState.RoomActive ? NearestCaveProp() : null;
            if (near != null)
            {
                string prompt = near.Room.Kind switch
                {
                    DungeonRoomKind.Safe => "Pulsa E para descansar",
                    DungeonRoomKind.Chest => "Pulsa E para abrir el cofre",
                    DungeonRoomKind.Core => coreHoldTime > 0
                        ? $"Mantén E para tomar el núcleo ({coreHoldTime:0.0}/{OutingTuning.CoreTakeSeconds:0} s)"
                        : "Mantén E para tomar el núcleo",
                    _ => null,
                };
                if (prompt != null)
                {
                    GUI.color = new Color(1f, 0.92f, 0.55f);
                    GUI.Label(new Rect(w / 2 - 220, h / 2 + 40, 440, 26), prompt, centred);
                    GUI.color = Color.white;
                }
            }
            else if (outingState == OutingState.RoomActive && NearestClosedSecretDoor() >= 0)
            {
                string prompt = secretHoldTime > 0
                    ? $"Mantén E para abrir el pasaje ({secretHoldTime:0.0}/{CaveTuningGame.SecretOpenSeconds:0.0} s)"
                    : "Mantén E para examinar la roca";
                GUI.color = new Color(1f, 0.92f, 0.55f);
                GUI.Label(new Rect(w / 2 - 220, h / 2 + 40, 440, 26), prompt, centred);
                GUI.color = Color.white;
            }
        }
        else if (ActiveOuting != null && CurrentRoom != null)
        {
            string roomKind = DisplayText.Of(CurrentRoom.Kind);
            string leftText = CurrentRoom.Kind is DungeonRoomKind.Combat or DungeonRoomKind.Boss ? $" · quedan {alive}" : "";
            GUI.Label(new Rect(w / 2 - 360, 8, 720, 24),
                $"{ActiveOuting.Mission.Name} · Sala {OutingRoomIndex + 1} de {OutingRoomCount} ({roomKind}){leftText}", centred);
            string weaponsText = OutingHaul.Weapons.Count > 0
                ? $" · {OutingHaul.Weapons.Count} {(OutingHaul.Weapons.Count == 1 ? "arma" : "armas")}"
                : "";
            GUI.Label(new Rect(w / 2 - 260, bossAlive ? 76 : 32, 520, 22),
                $"Botín: {Currency.Format(OutingHaul.Copper)} · {OutingHaul.TotalResourceUnits} recursos{weaponsText}", centred);

            if (outingState == OutingState.RoomActive && !propUsed && PlayerNearProp())
            {
                string prompt = CurrentRoom.Kind switch
                {
                    DungeonRoomKind.Safe => "Pulsa E para descansar",
                    DungeonRoomKind.Chest => "Pulsa E para abrir el cofre",
                    DungeonRoomKind.Core => coreHoldTime > 0
                        ? $"Mantén E para tomar el núcleo ({coreHoldTime:0.0}/{OutingTuning.CoreTakeSeconds:0} s)"
                        : "Mantén E para tomar el núcleo",
                    _ => null,
                };
                if (prompt != null)
                {
                    GUI.color = new Color(1f, 0.92f, 0.55f);
                    GUI.Label(new Rect(w / 2 - 220, h / 2 + 40, 440, 26), prompt, centred);
                    GUI.color = Color.white;
                }
            }
        }
        else GUI.Label(new Rect(w / 2 - 300, 8, 600, 24), $"{WaveNames[(int)Wave]}" + (Wave == WaveKind.Mixed ? $" (semilla {WaveSeed})" : "")
            + $" · quedan {alive} · exp de la oleada +{WaveXp} · total {TotalXp} · caídas {Deaths}", centred);
        if (ShowNumbers && MindLine() is string mind) GUI.Label(new Rect(20, 40, 700, 22), mind, small);
        if (Party.Length > 0 && !BuildPanelOpen) PartyHud();
        if (banner != null && Time.unscaledTime < bannerUntil) GUI.Label(new Rect(w / 2 - 300, h * 0.22f, 600, 56), banner, big);

        // Controls.
        if (Cave != null)
        {
            GUILayout.BeginArea(new Rect(w - 500, 40, 490, 28), GUI.skin.box);
            GUILayout.Label("T: antorcha · E: interactuar · Ctrl: sigilo · H: controles · K: abandonar", small);
            GUILayout.EndArea();
        }
        if (ControlsHelpOpen)
        {
            float panelY = Cave != null ? 74f : 40f;
            GUILayout.BeginArea(new Rect(w - 330, panelY, 320, 525), GUI.skin.box);
            GUILayout.Label("ARENA DE COMBATE (prototipo)", small);
            GUILayout.Label("Clic izq.: golpe (clics seguidos: cadena de 3)\nMantener clic izq.: cargar pesado, soltar: golpear\n(cargando, un giro rápido del ratón a un lado o arriba:\nel pesado sale desde ese lado)\n(ballesta de repetición: mantener = ráfaga hasta vaciar el cargador)\nArco y ballesta: clic der. mantenido tensa; tensado, clic izq.\ndispara (mantener: tiro cargado); una flecha por tensada\nClic der. mantenido: guardia (al alzarla: parry a pesados;\nno con arco ni ballesta)\nCon guardia y escudo, clic izq.: golpe de escudo\nEspacio + dirección: paso rápido (solo Espacio: atrás)\nShift mantenido: correr (gasta un poco de vigor)\nCtrl izq. mantenido: sigilo\nWASD y ratón: moverse y mirar", small);
            GUILayout.Label((SkillsAvailable ? $"1-5: habilidades de {DisplayText.Of(preset ?? AdventurerClass.Warrior)}\n" : "") + "Alt + 1-8: armas (repetir: otra versión)\n1 espada y escudo · 2 dos armas · 3 a dos manos · 4 arco\n5 bastón · 6 ballesta de repetición · 7 varita y orbe\n8 grimorio y orbe\n"
                + (ActiveOuting != null
                    ? "E: hoguera / cofre / núcleo / pasaje\nT: antorcha · H: controles\nTab: números\nC: personaje (nivel y estadísticas)\nEsc: soltar el ratón · K: abandonar salida (vuelve al tablón)"
                    : "F1 un slime · F2 tres slimes · F3 goblins\nF4 lobos · F5 mixta · G mixta nueva · F6 jefe · F7 chamán\nR: reiniciar oleada · Tab: números · H: controles\nV: duelo de aventureros (repetir: otro)\nB: Duelo con habilidades (repetir: otro)\nP: aliados\nC: personaje (nivel y estadísticas)\nEsc: soltar el ratón · K: volver al gremio"), small);
            GUILayout.EndArea();
        }
        if (BuildPanelOpen) BuildPanel(w, h);

        // The log: the last lines (all of them with the numbers on).
        int count = ShowNumbers ? notes.Count : Mathf.Min(3, notes.Count);
        float ly = h - 30 - 18 * count;
        GUI.color = new Color(1, 1, 1, 0.85f);
        for (int i = notes.Count - count; i < notes.Count; i++, ly += 18) GUI.Label(new Rect(w - 620, ly, 610, 20), notes[i], small);
        GUI.color = Color.white;
    }

    // The skill bar, bottom centre: key, name, and the cooldown left (dimmed while it runs or without the resource it asks).
    void SkillSlots(float w, float h)
    {
        if (!SkillsAvailable) return;
        const float SlotW = 130, SlotH = 40, Gap = 6;
        var bar = Player.Skills;
        double now = Time.timeAsDouble;
        float x0 = w / 2 - (bar.Slots.Length * (SlotW + Gap) - Gap) / 2;
        for (int i = 0; i < bar.Slots.Length; i++)
        {
            var r = bar.Slots[i];
            float left = bar.CooldownLeft(i, now);
            bool mana = r.Resource == SkillResource.Mana;
            var pool = mana ? Player.Mana : Player.Vigor;
            bool ready = left <= 0 && pool.Current >= r.Cost;
            GUI.color = ready ? Color.white : new Color(1, 1, 1, 0.5f);
            GUI.Box(new Rect(x0 + i * (SlotW + Gap), h - 180, SlotW, SlotH),
                $"{i + 1} · {DisplayText.Skill(r)}\n" + (left > 0 ? $"{left:0.0} s" : $"{r.Cost:0} {(mana ? "maná" : "vigor")}"), small);
        }
        GUI.color = Color.white;
    }

    void EnemyBars()
    {
        ArenaEnemy boss = null;
        foreach (var e in Enemies)
        {
            if (!e || !e.Alive) continue;
            if (e.Spec.IsBoss) { if (!e.Dormant) boss = e; continue; }
            var p = Player.View.WorldToScreenPoint(e.transform.position + Vector3.up * (e.Height + 0.25f));
            if (p.z <= 0 || p.z > 30) continue;
            // A hostile behind rock or unlit in the dark cave shows no name or bar: it would give its position away.
            if (!ShouldShowEnemyBar(e)) continue;
            float sx = p.x, sy = Screen.height - p.y;
            Bar(new Rect(sx - 50, sy - 6, 100, 8), e.Health / e.MaxHealth, e.Ally ? new Color(0.22f, 0.5f, 0.9f) : new Color(0.8f, 0.15f, 0.12f), null);
            string state = StateTag(e);
            string carried = e.Spec.Species == Species.Goblin && e.Spec.Duelist == null ? DisplayText.Carried(e.Spec.Weapon) : "";
            string extra = string.IsNullOrEmpty(carried) ? "" : " " + carried;
            GUI.Label(new Rect(sx - 150, sy - 40, 300, 34), e.Name + extra + (state != null ? $"\n{state}" : "") + (ShowNumbers ? $"  {e.Health:0}/{e.MaxHealth:0}" : ""), tagStyle);
        }
        if (boss)
        {
            float w = Screen.width;
            GUI.Label(new Rect(w / 2 - 250, 34, 500, 22), boss.Name + (StateTag(boss) is string s ? $" · {s}" : "") + (ShowNumbers ? $"  {boss.Health:0}/{boss.MaxHealth:0}" : ""), centred);
            Bar(new Rect(w / 2 - 250, 58, 500, 14), boss.Health / boss.MaxHealth, new Color(0.8f, 0.15f, 0.12f), null);
        }
    }

    public bool ShouldShowEnemyBar(ArenaEnemy e)
    {
        if (!e || !e.Alive) return false;
        if (Cave == null || e.Ally) return true;
        if (!HasClearLine(Player.transform.position, e.transform.position)) return false;
        if (CaveFullyLitForTest) return true;
        return IsLitByTorchOrCampfire(e.transform.position);
    }

    // Debug (with Tab): what the nearest enemy last read, its Pericia and its vigor, to watch the AI think.
    // e.g. "Goblin con dagas · lee: básicos sin parar → guardia · pericia 8 · vigor 12/60 agotado".
    string MindLine()
    {
        ArenaEnemy nearest = null;
        float best = float.MaxValue;
        foreach (var e in Enemies)
        {
            if (!e || !e.Alive || e.Ally || e.Mind == null) continue;
            float d = (e.transform.position - Player.transform.position).sqrMagnitude;
            if (d < best) { best = d; nearest = e; }
        }
        if (!nearest) return null;
        var m = nearest.Mind;
        string read = m.LastRead == Habit.Feint && !m.LastCorrect ? "mordió la finta"
            : $"lee: {DisplayText.Of(m.LastRead)}" + (m.LastRead != Habit.None && !m.LastCorrect ? " (falla)" : "");
        return $"{nearest.Name} · {read}"
            + (m.LastResponse != EnemyResponse.None ? $" → {DisplayText.Of(m.LastResponse)}" : "") + $" · pericia {m.Pericia}"
            + $" · vigor {nearest.Vigor.Current:0}/{nearest.Vigor.Max:0}" + (m.Mood == VigorMood.Spent ? " agotado" : m.Mood == VigorMood.Rest ? " recupera" : "")
            + $" · {nearest.Spec.Weight:0} kg";
    }

    static string StateTag(ArenaEnemy e) => e.State switch
    {
        EnemyState.Block => "GUARDIA",
        EnemyState.ParryStance => "¡PARRY!",
        EnemyState.Stagger => "ATURDIDO",
        EnemyState.Flee => "HUYE",
        EnemyState.Dodge => "ESQUIVA",
        EnemyState.Airborne => "DESPEDIDO",
        EnemyState.Down => "DERRIBADO",
        _ => null,
    };

    static Color StatusColor(Status s) => s switch
    {
        Status.Burn => new Color(1f, 0.55f, 0.2f), Status.Poison => new Color(0.5f, 1f, 0.3f), Status.Bleed => new Color(1f, 0.25f, 0.25f),
        Status.Chill => new Color(0.6f, 0.85f, 1f), _ => new Color(1f, 0.95f, 0.4f),
    };

    void PartyHud()
    {
        float y = 66;
        foreach (var e in Party)
        {
            if (!e) continue;
            string label = e.Name + (!e.Alive ? " (caído)" : "");
            GUI.Label(new Rect(20, y, 160, 20), label, small);
            Bar(new Rect(184, y + 2, 120, 16), e.Health / e.MaxHealth, new Color(0.22f, 0.5f, 0.9f), $"{Mathf.Max(0, e.Health):0}/{e.MaxHealth:0}");
            y += 24;
        }
    }

    void Bar(Rect r, float fraction, Color c, string label)
    {
        GUI.color = new Color(0, 0, 0, 0.6f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = c;
        GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(fraction), r.height - 2), Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (label != null) GUI.Label(new Rect(r.x + 6, r.y, r.width, r.height), label, small);
    }

    void AwarenessIndicator(float w, float h)
    {
        var awareness = HighestPlayerPerception;
        if (awareness == Awareness.Calm) return;
        EnsureEyeTextures();
        bool alert = awareness == Awareness.Alert;
        var tex = alert ? eyeOpenTex : eyeHalfTex;
        string text = alert ? "Te vieron" : "Sospechan";
        GUI.color = alert ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.85f, 0.35f);
        float cy = h / 2 - 64;
        GUI.DrawTexture(new Rect(w / 2 - 16, cy, 32, 18), tex);
        GUI.Label(new Rect(w / 2 - 70, cy + 18, 140, 22), text, centred);
        GUI.color = Color.white;
    }

    void EnsureEyeTextures()
    {
        if (eyeHalfTex && eyeOpenTex) return;
        eyeHalfTex = BuildEyeTexture(halfOpen: true);
        eyeOpenTex = BuildEyeTexture(halfOpen: false);
    }

    static Texture2D BuildEyeTexture(bool halfOpen)
    {
        const int W = 32, H = 18;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var clear = new Color(0, 0, 0, 0);
        float cx = (W - 1) * 0.5f, cy = (H - 1) * 0.5f;
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                float nx = (x - cx) / (W * 0.48f);
                float ny = (y - cy) / (H * 0.45f);
                // Almond eye boundary: |ny| <= 1 - nx^2.
                float lid = Mathf.Max(0f, 1f - nx * nx);
                Color c = clear;
                if (Mathf.Abs(ny) <= lid)
                {
                    if (halfOpen && ny > lid * 0.1f)
                    {
                        c = new Color(1f, 1f, 1f, 0.35f); // half-lowered upper lid
                    }
                    else
                    {
                        float pupilDist = Mathf.Sqrt(nx * nx * 2.2f + ny * ny);
                        c = pupilDist < 0.32f ? new Color(0.1f, 0.1f, 0.1f, 0.95f) : Color.white;
                    }
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        return tex;
    }

    void OnDestroy()
    {
        if (eyeHalfTex) Destroy(eyeHalfTex);
        if (eyeOpenTex) Destroy(eyeOpenTex);
    }
}
