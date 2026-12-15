# Ataques básicos y cargados del Sanador Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dar al Sanador (`AdventurerClass.Healer`) ataques mágicos básicos y cargados de color verde clarito con menor daño base que Mago/Brujo tanto en compañero/duelista como en jugador, y cambiar su arma inicial de Maza a Cetro (`HolySymbol`).

**Architecture:** En `Core/`, `ClassWeapons` pone `HolySymbol` primero para `Healer` garantizando siempre mano principal (`Sceptre`, nunca `Reliquary`); `CombatRules` aplica `HealerBasicFactor` (`0.35f`) a `HolySymbol` y `Crook` mientras `SkillRules.BasePower` lee `Loadout.SpellDamage` para mantener intactas curaciones y habilidades; y `EnemyCatalog.HealerFocus` + `HealerRules.DecideFallbackCombo` proveen básicos (0 maná) y cargados con menor daño base (`3` / `7` vs. `5` / `11`). En `Game/`, `EngageHealer` dispara el fallback antes de retroceder y `Projectile`/`CombatFx`/`CasterOrb` tiñen de `CombatFx.HealTint` los proyectiles sin elemento del Sanador sin cambiar `Element.None` en reglas puras.

**Tech Stack:** C# (.NET / Unity 6 URP 6000.5.2f1), NUnit (EditMode fuera de Unity y batch Unity EditMode/PlayMode).

**Spec:** [docs/superpowers/specs/2026-12-14-sacerdote-ataques-basicos-design.md](../specs/2026-12-14-sacerdote-ataques-basicos-design.md)

## Global Constraints
- Reglas puras en `Juego/Assets/Scripts/Core/` sin dependencias de Unity; azar inyectado.
- Código, comentarios y commits en inglés; texto visible en español; documentos en español.
- Constantes de balance con nombre en `*Tuning`; no debilitar pruebas existentes ni instalar paquetes nuevos.
- Mantener `Element.None` en los ataques básicos/cargados del Sanador en `Core` para no alterar resistencias ni pasivas elementales (`SevereLight`).

## Review Focus
- `HolySymbolShape` genera `Reliquary` (`OffHandOnly`) en ~40 % de semillas: `StarterWeapons` y `Guild.GiveStarterKit` deben reintentar semillas hasta obtener `Sceptre` (`OneHanded`) para nunca fallar `Adventurer.CanHold`.
- `SkillRules.BasePower` dividía por `CombatTuning.MagicBasicFactor` (`0.5f`): debe leer `Loadout.SpellDamage` directo para que `HolySymbol`/`Crook` (`0.35f`) no pierdan curación ni daño de habilidades.
- Un compañero Sanador perseguido (`dist < HealerTuning.RetreatRange`) debe evaluar su ataque básico/cargado antes de ejecutar el retroceso para no quedar indefenso.
- Un foco de Sanador con efecto elemental en el arma (fuego/hielo/rayo) debe conservar su color elemental y no sobrescribirse con verde clarito; solo los proyectiles con `Element.None` usan `HealTint`.
- `EnemyBodies.Cast` hoy solo anima `CastTake.Flick` si `attack.Id == "mana_bolt"`: debe incluir `healer_bolt` para que el compañero/duelista anime el lanzamiento del básico.

---

### Task 1: Cetro inicial y multiplicador base de básico/cargado en `Core`

**Files:**
- Modify: `Juego/Assets/Scripts/Core/Weapon.cs:150-152`
- Modify: `Juego/Assets/Scripts/Core/ClassChoice.cs:25-31`
- Modify: `Juego/Assets/Scripts/Core/Guild.Day.cs:361-364`
- Modify: `Juego/Assets/Scripts/Core/Combat.cs:74-78,415-419`
- Modify: `Juego/Assets/Scripts/Core/Skills.cs:357-360`
- Test: `Juego/Assets/Tests/ClassChoiceTests.cs`
- Test: `Juego/Assets/Tests/CombatTests.cs`

**Interfaces:**
- Produces:
  - `CombatTuning.HealerBasicFactor` (`const float = 0.35f`)
  - `Loadout.IsHealerFocus` (`bool`)
  - `Loadout.MagicBasicFactor` (`float`)

- [ ] **Step 1: Write the failing tests**

In `Juego/Assets/Tests/ClassChoiceTests.cs`, update/add test assertions for `Healer` starter weapon:
```csharp
[Test]
public void HealerStartsWithOneHandedSceptreAcrossSeeds()
{
    for (int seed = 0; seed < 40; seed++)
    {
        var (main, off) = ClassGuide.StarterWeapons(AdventurerClass.Healer, seed);
        Assert.AreEqual(WeaponFamily.HolySymbol, main.Family, $"seed {seed}");
        Assert.AreEqual(WeaponType.Sceptre, main.Type, $"seed {seed}");
        Assert.AreEqual(Handedness.OneHanded, main.Hands, $"seed {seed}");
        Assert.IsNull(off);
    }

    var g = new Guild();
    var healer = new Adventurer("Lia") { Class = AdventurerClass.Healer };
    Guild.GiveStarterKit(healer, new Random(7));
    Assert.AreEqual(WeaponType.Sceptre, healer.MainHand.Type);
}
```

In `Juego/Assets/Tests/CombatTests.cs`, add test for Healer focus basic/charged damage vs. Sorcerer/Warlock and skill preservation:
```csharp
[Test]
public void HealerFocusHasLowerBasicAndChargedDamageWithoutWeakeningSkills()
{
    var sceptre = Find(WeaponFamily.HolySymbol, w => w.Type == WeaponType.Sceptre && w.Effects.Count == 0);
    var staff = Find(WeaponFamily.Staff, w => w.Type == WeaponType.Staff && w.Effects.Count == 0);
    var crook = Find(WeaponFamily.Staff, w => w.Type == WeaponType.Crook && w.Effects.Count == 0);

    var healerLoadout = new Loadout(sceptre);
    var crookLoadout = new Loadout(crook);
    var mageLoadout = new Loadout(staff);

    Assert.IsTrue(healerLoadout.IsHealerFocus);
    Assert.IsTrue(crookLoadout.IsHealerFocus);
    Assert.IsFalse(mageLoadout.IsHealerFocus);
    Assert.AreEqual(CombatTuning.HealerBasicFactor, healerLoadout.MagicBasicFactor, 1e-5f);
    Assert.AreEqual(CombatTuning.MagicBasicFactor, mageLoadout.MagicBasicFactor, 1e-5f);
    Assert.Less(CombatTuning.HealerBasicFactor, CombatTuning.MagicBasicFactor);

    Assert.AreEqual(healerLoadout.SpellDamage * CombatTuning.HealerBasicFactor, CombatRules.Light(healerLoadout, 0).Damage, 1e-4f);
    Assert.AreEqual(healerLoadout.SpellDamage * CombatTuning.HealerBasicFactor * CombatTuning.ChargeMultiplier[2], CombatRules.Heavy(healerLoadout, 3).Damage, 1e-4f);
    Assert.AreEqual(crookLoadout.SpellDamage * CombatTuning.HealerBasicFactor, CombatRules.Light(crookLoadout, 0).Damage, 1e-4f);

    float magePerDamage = CombatRules.Light(mageLoadout, 0).Damage / mageLoadout.MainProfile.Damage;
    float healerPerDamage = CombatRules.Light(healerLoadout, 0).Damage / healerLoadout.MainProfile.Damage;
    Assert.Less(healerPerDamage, magePerDamage);

    // Skills and healing keep full SpellDamage.
    Assert.AreEqual(healerLoadout.SpellDamage, SkillRules.BasePower(healerLoadout), 1e-4f);
    var touch = SkillCatalog.Healer[HealerRules.SoothingTouchSlot];
    var stats = StatRules.Suggested(AdventurerClass.Healer, 10);
    Assert.AreEqual(SkillRules.HitHeal(healerLoadout.SpellDamage, touch) * StatRules.HealFactor(stats),
        SkillRules.ExpectedHeal(healerLoadout, touch, stats), 1e-3f);
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `bash herramientas/pruebas_fuera_de_unity/probar.sh ClassChoiceTests` and `bash herramientas/pruebas_fuera_de_unity/probar.sh CombatTests`
Expected: FAIL (compile error / `Mace` returned instead of `HolySymbol` / `HealerBasicFactor` missing).

- [ ] **Step 3: Implement starter weapon change and `HealerBasicFactor` in `Core`**

1. In `Juego/Assets/Scripts/Core/Weapon.cs` (`ClassWeapons.ByClass` for `Healer`): put `WeaponFamily.HolySymbol` first (`new[] { WeaponFamily.HolySymbol, WeaponFamily.Staff, WeaponFamily.Orb, WeaponFamily.Mace }`).
2. In `Juego/Assets/Scripts/Core/ClassChoice.cs` (`ClassGuide.StarterWeapons`): loop while `main.Hands == Handedness.OffHandOnly || (shield && main.Hands != Handedness.OneHanded)` incrementing `seed` so `HolySymbol` always yields `Sceptre`.
3. In `Juego/Assets/Scripts/Core/Guild.Day.cs` (`Guild.GiveStarterKit`): equip `ClassGuide.StarterWeapons(a.Class, rng.Next()).Main` (keeping `OffHand` untouched or calling `StarterWeapons` for main only, since `GiveStarterKit` previously equipped only main hand).
4. In `Juego/Assets/Scripts/Core/Combat.cs`:
   - Add `public const float HealerBasicFactor = 0.35f;` next to `MagicBasicFactor`.
   - On `Loadout`, add `public bool IsHealerFocus => MainProfile.Family == WeaponFamily.HolySymbol || Main.Type == WeaponType.Crook;` and `public float MagicBasicFactor => IsHealerFocus ? CombatTuning.HealerBasicFactor : CombatTuning.MagicBasicFactor;`.
   - Update `Loadout.MainDamage` to multiply by `MagicBasicFactor` when `IsMagic`.
5. In `Juego/Assets/Scripts/Core/Skills.cs` (`SkillRules.BasePower`): return `l.SpellDamage` when `l.IsMagic`.

- [ ] **Step 4: Run tests to verify they pass**

Run: `bash herramientas/pruebas_fuera_de_unity/probar.sh ClassChoiceTests` and `bash herramientas/pruebas_fuera_de_unity/probar.sh CombatTests`
Expected: PASS on all `ClassChoiceTests` and `CombatTests` (non-engine tests).

- [ ] **Step 5: Commit**

```bash
git add Juego/Assets/Scripts/Core/Weapon.cs Juego/Assets/Scripts/Core/ClassChoice.cs Juego/Assets/Scripts/Core/Guild.Day.cs Juego/Assets/Scripts/Core/Combat.cs Juego/Assets/Scripts/Core/Skills.cs Juego/Assets/Tests/ClassChoiceTests.cs Juego/Assets/Tests/CombatTests.cs
git commit -m "feat(core): start healer with sceptre and lower healer focus basic/charged damage"
```

---

### Task 2: Combos `HealerFocus`, fallback de básicos/cargados en compañero/duelista y animación

**Files:**
- Modify: `Juego/Assets/Scripts/Core/Enemies.cs:65-72,277-302,460-478,566-588`
- Modify: `Juego/Assets/Scripts/Core/Duel.cs:311-376`
- Modify: `Juego/Assets/Scripts/Game/ArenaEnemy.cs:2046-2070,2154-2220`
- Modify: `Juego/Assets/Scripts/Game/EnemyBodies.cs:793-799`
- Test: `Juego/Assets/Tests/SkillTests.cs`

**Interfaces:**
- Consumes: `HealerRules.Decide`, `EnemyCatalog.Focus` pattern
- Produces:
  - `ShamanTuning.HealerBasicDamage` (`const float = 3f`), `ShamanTuning.HealerChargedDamage` (`const float = 7f`)
  - `EnemyCatalog.HealerFocusCombos(SkillRecipe[] skills, float power)`
  - `HealerRules.DecideFallbackCombo(float mana, float enemyDistance, bool enemyClearLine, float basicReach = ShamanTuning.BoltReach, float chargedReach = ShamanTuning.BoltReach, float chargedMana = ShamanTuning.ChargedMana, bool preferCharged = true)` (`int`: `1` charged, `0` basic, `-1` none)

- [ ] **Step 1: Write the failing tests**

In `Juego/Assets/Tests/SkillTests.cs`, add assertions to `NonHealerSkillEligibleResultsStayUnchangedAndSkilledHealerUsesFocusAndMana` (or a new test `SkilledHealerHasLowerDamageBasicAndChargedFocusAttacksAndFallsBackWhenOutOfMana`):
```csharp
[Test]
public void SkilledHealerHasLowerDamageBasicAndChargedFocusAttacksAndFallsBackWhenOutOfMana()
{
    var healer = new Duelist { Class = AdventurerClass.Healer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Healer, AllyTuning.DefaultLevel), Skilled = true };
    var sorcerer = new Duelist { Class = AdventurerClass.Sorcerer, Pericia = AllyTuning.DefaultPericia, Stats = StatRules.Suggested(AdventurerClass.Sorcerer, AllyTuning.DefaultLevel), Skilled = true };
    var healerSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(healer), Duelist = healer, Seed = 1 };
    var sorcererSpec = new EnemySpec { Species = Species.Goblin, Weapon = DuelRules.Style(sorcerer), Duelist = sorcerer, Seed = 1 };

    var healerBasic = healerSpec.Combos[0][0];
    var healerCharged = healerSpec.Combos[1][0];
    var sorcBasic = sorcererSpec.Combos[0][0];
    var sorcCharged = sorcererSpec.Combos[1][0];

    Assert.AreEqual("healer_bolt", healerBasic.Id);
    Assert.AreEqual("healer_charged_bolt", healerCharged.Id);
    Assert.IsNull(healerBasic.Recipe);
    Assert.IsTrue(healerBasic.Ranged && healerBasic.Spell);
    Assert.IsTrue(healerCharged.Ranged && healerCharged.Spell);
    Assert.AreEqual(0f, healerBasic.Mana);
    Assert.AreEqual(ShamanTuning.ChargedMana, healerCharged.Mana);
    Assert.AreEqual(ShamanTuning.HealerBasicDamage, healerBasic.Damage, 1e-4f);
    Assert.AreEqual(ShamanTuning.HealerChargedDamage, healerCharged.Damage, 1e-4f);
    Assert.Less(healerBasic.Damage, sorcBasic.Damage);
    Assert.Less(healerCharged.Damage, sorcCharged.Damage);

    // Fallback: with 0 mana and clear line within reach, fires basic (0); with mana, can fire charged (1); blocked or out of reach -> -1.
    Assert.AreEqual(0, HealerRules.DecideFallbackCombo(0f, 10f, true));
    Assert.AreEqual(1, HealerRules.DecideFallbackCombo(ShamanTuning.ChargedMana, 10f, true));
    Assert.AreEqual(-1, HealerRules.DecideFallbackCombo(50f, 10f, false));
    Assert.AreEqual(-1, HealerRules.DecideFallbackCombo(50f, ShamanTuning.BoltReach + 1f, true));
}
```

- [ ] **Step 2: Run test to verify it fails**

Run: `bash herramientas/pruebas_fuera_de_unity/probar.sh SkillTests`
Expected: FAIL (`HealerBasicDamage`, `HealerChargedDamage`, `DecideFallbackCombo` do not exist).

- [ ] **Step 3: Implement `HealerFocus`, `DecideFallbackCombo`, `EngageHealer` fallback, and `EnemyBodies.Cast`**

1. In `Juego/Assets/Scripts/Core/Enemies.cs`:
   - Add `public const float HealerBasicDamage = 3f, HealerChargedDamage = 7f;` to `ShamanTuning`.
   - Add `static readonly EnemyAttack[][] HealerFocus` with `healer_bolt` (`HealerBasicDamage`, 0 mana) and `healer_charged_bolt` (`HealerChargedDamage`, `ShamanTuning.ChargedMana`), matching `Focus` timings and `BoltReach`.
   - Update `EnemySpec.Combos`: when `Duelist != null && Duelist.Skilled && Duelist.Class == AdventurerClass.Healer`, build combos from `EnemyCatalog.HealerFocus` instead of `EnemyCatalog.DuelistCombos(Weapon)`.
2. In `Juego/Assets/Scripts/Core/Duel.cs` (`HealerRules`):
   - Add `DecideFallbackCombo(float mana, float enemyDistance, bool enemyClearLine, float basicReach = ShamanTuning.BoltReach, float chargedReach = ShamanTuning.BoltReach, float chargedMana = ShamanTuning.ChargedMana, bool preferCharged = true)`: returns `1` if `preferCharged && enemyClearLine && enemyDistance <= chargedReach && mana >= chargedMana`, `0` if `enemyClearLine && enemyDistance <= basicReach`, else `-1`.
3. In `Juego/Assets/Scripts/Game/ArenaEnemy.cs` (`EngageHealer`):
   - When `Time.time >= cooldownUntil` and `TryHealerAction(...)` returns `false`, call `TryHealerBasic(clearEnemy, clearDist)` BEFORE the `RetreatRange` check so a chased Healer still fires basics/charged bolts while backing away.
   - `TryHealerBasic(ArenaEnemy clearEnemy, float clearDist)`: if `!clearEnemy || !clearEnemy.Alive`, return `false`. Check `Spec.Combos.Length >= 2`, compute `preferCharged = rng.Next(2) == 1`, call `HealerRules.DecideFallbackCombo(Mana.Current, clearDist, true, StepReach(Spec.Combos[0][0]), StepReach(Spec.Combos[1][0]), Spec.Combos[1][0].Mana, preferCharged)`. If `idx >= 0`, set `healTarget = null; healTargetIsPlayer = false; Foe = clearEnemy;`, call `StartCombo(idx, 1, false)`, and return true if started (falling back to `0` if `1` failed cooldown/afford).
4. In `Juego/Assets/Scripts/Game/EnemyBodies.cs`:
   - Line 793: change `attack.Id == "mana_bolt"` to `attack.Id is "mana_bolt" or "healer_bolt"` so `healer_bolt` plays `CastTake.Flick` just like `mana_bolt`.

- [ ] **Step 4: Run test to verify it passes**

Run: `bash herramientas/pruebas_fuera_de_unity/probar.sh SkillTests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add Juego/Assets/Scripts/Core/Enemies.cs Juego/Assets/Scripts/Core/Duel.cs Juego/Assets/Scripts/Game/ArenaEnemy.cs Juego/Assets/Scripts/Game/EnemyBodies.cs Juego/Assets/Tests/SkillTests.cs
git commit -m "feat(healer): add basic and charged focus fallback for companion and duelist healers"
```

---

### Task 3: Visual verde clarito para básicos y cargados del Sanador + pruebas PlayMode + Docs

**Files:**
- Modify: `Juego/Assets/Scripts/Game/CombatFx.Skills.cs:576-674`
- Modify: `Juego/Assets/Scripts/Game/Projectile.cs:29-118`
- Modify: `Juego/Assets/Scripts/Game/ArenaPlayer.cs:1217-1225`
- Modify: `Juego/Assets/Scripts/Game/CasterOrb.cs:85-93`
- Modify: `Juego/Assets/Scripts/Game/AdventurerFigure.cs:218-226`
- Modify: `Juego/Assets/Scripts/Game/EnemyBodies.cs:795-800`
- Modify: `Juego/Assets/Tests/PlayMode/ArenaTests.cs`
- Modify: `docs/DECISIONES.md`
- Modify: `docs/DISENO.md`

**Interfaces:**
- Consumes: `CombatFx.HealTint`, `Loadout.IsHealerFocus`, `AdventurerClass.Healer`
- Produces:
  - `Projectile.Fire(ArenaBootstrap arena, Vector3 from, Vector3 dir, Blow blow, bool arrow, bool pierce = false, Color? tint = null)`
  - `CombatFx.DressShot(..., Color? tint = null)` and `CombatFx.ShotImpact(..., Color? tint = null)`
  - `CasterOrb.Charge(Element element, float seconds, Color? tintOverride = null)`
  - `AdventurerFigure.Cast(FigureClips.CastTake take, float windup, float after, Element element = Element.None, Color? tintOverride = null)`

- [ ] **Step 1: Write the failing PlayMode tests**

In `Juego/Assets/Tests/PlayMode/ArenaTests.cs`, add PlayMode tests verifying:
1. `HealerCompanionFiresBasicBoltWhenOutOfManaAndWhenChased`:
   - Spawn a `Healer` companion (`Skilled = true`) and a passive hostile goblin within range, drain the companion's mana to `0`, and verify the companion fires a `Proyectil` tinted with `CombatFx.HealTint` (`_BaseColor` / emission green > red and green > blue) and damages the goblin.
2. `PlayerHealerFocusFiresLightGreenBoltsWithLowerDamageThanStaff`:
   - Equip `HolySymbol` (`Sceptre`, plain, no elemental effects) on `Player`, fire basic (`Click`) and charged (`Hold`) shots against a passive goblin, verify spawned `Proyectil` renders with `CombatFx.HealTint`, and verify dealt damage is strictly less than a `Staff` of matching weapon damage.

- [ ] **Step 2: Run PlayMode test fixture to verify it fails**

Run: `& "herramientas/pruebas_fuera_de_unity/playmode_una.ps1" -Fixture ArenaTests` (or targeted Unity batch `-testFilter ArenaTests`)
Expected: FAIL (companion does not fire with 0 mana; projectiles are blue `PureTint`).

- [ ] **Step 3: Implement light green bolt visuals and update docs**

1. In `Juego/Assets/Scripts/Game/CombatFx.Skills.cs`:
   - Add optional `Color? tint = null` to `DressShot` and `ShotImpact`: compute `var c = e == Element.None && tint.HasValue ? tint.Value : SpellColor(e);`.
2. In `Juego/Assets/Scripts/Game/Projectile.cs`:
   - Store `Color? tint;` on `Projectile`.
   - Add `Color? tint = null` to `Projectile.Fire(ArenaBootstrap, Vector3, Vector3, Blow, bool, bool, Color? tint = null)` and `Make(..., Color? tint = null)`.
   - In `Make`, when `!arrow && !dagger`, pass `tint ?? CombatFx.SpellColor(element)` to `Furniture.Glow(...)`.
   - Pass `tint` to `arena.Fx.DressShot(...)` and `arena.Fx.ShotImpact(...)`.
   - In `Projectile.Fire(ArenaBootstrap, ArenaEnemy, ...)`: if `bolt && recipeElement == Element.None && owner.Spec.Element == Element.None && owner.Spec.Duelist?.Class == AdventurerClass.Healer`, pass `CombatFx.HealTint`.
3. In `Juego/Assets/Scripts/Game/ArenaPlayer.cs` (`Strike`):
   - When `Loadout.IsMagic && Loadout.IsHealerFocus && b.Element == Element.None`, pass `tint: CombatFx.HealTint` to `Projectile.Fire`.
4. In `Juego/Assets/Scripts/Game/CasterOrb.cs`, `AdventurerFigure.cs`, `EnemyBodies.cs`:
   - Add optional `Color? tintOverride = null` to `CasterOrb.Charge` and `AdventurerFigure.Cast`; in `EnemyBodies.Cast`, pass `Spec.Duelist?.Class == AdventurerClass.Healer && attack.Recipe == null && Spec.Element == Element.None ? CombatFx.HealTint : (Color?)null` so the orb glows light green while charging `healer_bolt` / `healer_charged_bolt`.
5. Update `docs/DECISIONES.md` (append decision row dated `2026-12-14`) and `docs/DISENO.md` (reflect Cetro starter and Healer light-green basic/charged attacks).

- [ ] **Step 4: Run full EditMode & PlayMode verification**

1. Run `python herramientas/pruebas_fuera_de_unity/compilar.py` from `Juego/` -> expected 0 errors.
2. Run Unity batch EditMode tests (with `UnityLockfile` absent):
   `& "C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe" -batchmode -projectPath "E:\GremioAventureros\Juego" -runTests -testPlatform EditMode -testResults "E:\GremioAventureros\Juego\Logs\pruebas.xml" -logFile "E:\GremioAventureros\Juego\Logs\pruebas.log"`
   Expected: 100 % pass on `ClassChoiceTests`, `CombatTests`, `SkillTests`, `WeaponGeneratorTests`, `SaveTests` (and check full EditMode suite).
3. Run Unity batch PlayMode `ArenaTests`:
   Expected: all `ArenaTests` pass, including the two new Healer tests.

- [ ] **Step 5: Commit**

```bash
git add Juego/Assets/Scripts/Game/CombatFx.Skills.cs Juego/Assets/Scripts/Game/Projectile.cs Juego/Assets/Scripts/Game/ArenaPlayer.cs Juego/Assets/Scripts/Game/CasterOrb.cs Juego/Assets/Scripts/Game/AdventurerFigure.cs Juego/Assets/Scripts/Game/EnemyBodies.cs Juego/Assets/Tests/PlayMode/ArenaTests.cs docs/DECISIONES.md docs/DISENO.md docs/superpowers/specs/2026-12-14-sacerdote-ataques-basicos-design.md docs/superpowers/plans/2026-12-14-sacerdote-ataques-basicos.md
git commit -m "feat(healer): add light-green magic basic and charged attacks for companion and player"
```
