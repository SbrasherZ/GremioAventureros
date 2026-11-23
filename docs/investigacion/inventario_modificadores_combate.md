# Inventario de modificadores de combate del jugador (2026-11-23)

Inventario crudo hecho por agy (Gemini Neon, solo lectura) para la revisión de estadísticas ocultas; resumen y decisiones en `docs/borradores/estadisticas_ocultas.md`. Los números de línea son del 2026-11-23 y se mueven con cada cambio. Verificados a mano: Reflejos fuera de la ficha (arreglado ese día), piso de ×0,25, daño recibido, velocidades. En inglés, como salió.

```text
PLAYER COMBAT MODIFIER INVENTORY (READ-ONLY)
Paths relative to Juego/Assets/Scripts/. Format per line: file:line | member/expression | source | condition | combine | order

================================================================================
A. DAMAGE DEALT (basic, heavy, skill, spell, projectile, element, status DoT)
================================================================================
Core/Weapon.cs:308 | Weapon.Damage (DamageMin..DamageMax by metal/rarity) | weapon | UNCONDITIONAL | base | 1 (weapon base)
Core/Combat.cs:255,393-395 | CombatRules.Power(w.Damage) (PowerCurve = 1f) | weapon/constant | UNCONDITIONAL | identity (pow 1) | 2 (WeaponProfile.Damage)
Core/Combat.cs:255 & Core/Weapon.cs:66-75 | WeaponTraits.DamageFactor (target DPS / Speed; 1 for foci/shields/repeating xbow) | weapon | UNCONDITIONAL | multiply | 3 (WeaponProfile.Damage)
Core/Combat.cs:327,329 | MainProfile.Power (0.5 repeating xbow, 1.6 grimoire, 1 others) | weapon | UNCONDITIONAL | multiply | 4 (Loadout.SpellDamage/MainDamage)
Core/Combat.cs:324,327,329 | Loadout.SpellBoost (OffProfile.Damage * OffProfile.FocusBoost; Orb 0.3) | weapon | CONDITIONAL (off-hand FocusBoost > 0 & IsMagic) | add to MainProfile.Damage * Power | 5 (Loadout.SpellDamage/MainDamage)
Core/Combat.cs:66,329 | CombatTuning.MagicBasicFactor (0.5f) | constant/weapon | CONDITIONAL (IsMagic basic & heavy; undone for skills by BasePower) | multiply | 6 (Loadout.MainDamage)
Core/Combat.cs:161,435 | CombatTuning.ComboMultiplier ({1f, 1.05f, 1.3f}) | constant | CONDITIONAL (basic combo step 0/1/2) | multiply | 7a (CombatRules.Light)
Core/Combat.cs:163,435,447 | CombatTuning.OffHandShare (0.7f) | constant/weapon | CONDITIONAL (dual-wield off-hand step or dual heavy) | multiply off-hand damage | 7a/7b (Light / Heavy)
Core/Combat.cs:164,447 | CombatTuning.DualHeavyFactor (0.75f) | constant/weapon | CONDITIONAL (dual-wield heavy) | multiply (MainDamage + off*0.7) | 7b (CombatRules.Heavy)
Core/Combat.cs:162,443,447,450 | CombatTuning.ChargeMultiplier ({1.7f, 2.1f, 2.6f}) | constant | CONDITIONAL (heavy charge level 1..3) | multiply | 7b (CombatRules.Heavy)
Core/Combat.cs:157,602-603 | CombatTuning.ShieldBashDamage (0.3f) | constant/weapon | CONDITIONAL (shield bash) | multiply OffProfile.Damage | 7c (CombatRules.ShieldBash)
Core/Skills.cs:350-352 | SkillRules.BasePower(Loadout) (/ MagicBasicFactor if magic; * DrawnShotDamage 3f if Draws) | weapon/constant | CONDITIONAL (skill cast; IsMagic or Draws) | div / multiply | 7d (SkillRules.Blow)
Core/Skills.cs:326,428 | SkillRules.HitDamage (BasePower * r.Sum(Damage) / 100f) | constant (recipe) | CONDITIONAL (skill cast) | multiply | 7d (SkillRules.Blow)
Core/Stats.cs:25,136-139,154-155 & Game/ArenaPlayer.cs:269 | StatRules.Potency(Stats, weapon) (0.7 + 0.03 * E(weapon.Traits.Stat)) | stat | CONDITIONAL (omitted on focus basic attack; applied to physical basic, all heavies, skills, bash) | multiply | 8 (WithStats)
Core/Stats.cs:27,146-147,155 & Game/ArenaPlayer.cs:269 | StatRules.CritMultiplier (see section C) | stat + passive | CONDITIONAL (on crit roll, ambush, or VitalPoint) | multiply | 8 (WithStats) or 16 (TakeBlow ForceCrit)
Core/Skills.cs:86,712 & Game/ArenaPlayer.cs:269 | Buffs.DamageFactor (Buff.Might = 1.15f) | buff (BuffSet) | UNCONDITIONAL (while active) | multiply | 8 (WithStats)
Core/Combat.cs:208,970 & Game/ArenaPlayer.cs:269 | Statuses.DamageFactor (Status.Curse = max(0, 0.85 - curseBonus)) | status | UNCONDITIONAL (while cursed) | multiply (floor 0) | 8 (WithStats)
Core/Passives.cs:53,120,359 & Game/ArenaPlayer.cs:269 | Passives.ConcentrationFactor(now) (1 + 0.03..0.15) | passive | CONDITIONAL (now - lastHit >= 2s) | multiply | 8 (WithStats)
Core/Passives.cs:143,512 & Game/ArenaPlayer.cs:269 | Passives.ElementDamageFactor(b.Element) (SternLight 1 + 0.06..0.30) | passive | CONDITIONAL (b.Element == Element.Light) | multiply | 8 (WithStats)
Core/Passives.cs:99,526 & Game/ArenaPlayer.cs:616 | Passives.BasicDamageFactor (StoneKnuckles 1 + 0.04..0.20) | passive | CONDITIONAL (basic attack via StartSwing) | multiply | 9a (StartSwing)
Core/Passives.cs:44,79-80,267 & Game/ArenaPlayer.cs:638 | Passives.ChargedHeavyFactor ((1 + AnvilArm 0.05..0.25) * (1 + Chain * FeralChain 0.04..0.20, max 3)) | passive | CONDITIONAL (charged heavy; Chain resets on miss/dodge) | multiply | 9b (Release)
Core/Combat.cs:101-102,363 & Game/ArenaPlayer.cs:616,638,844-850 | Blow.Counter (CounterMultiplier = 1.5f) | constant | CONDITIONAL (first basic or heavy within 2s after parry; not skills/bash) | multiply | 10 (StartSwing / Release)
Core/Combat.cs:65 & Game/ArenaPlayer.cs:599 | CombatTuning.DrawnShotDamage (3f) | constant | CONDITIONAL (drawn bow/crossbow shot via Loose) | multiply | 11 (Loose)
Core/Passives.cs:79,269 & Game/ArenaPlayer.cs:1162 | Passives.HeavySkillFactor (AnvilArm 1 + 0.05..0.25) | passive | CONDITIONAL (skill with Motion == Heavy) | multiply | 9c (SkillBlow)
Core/Passives.cs:60,100,529 & Game/ArenaPlayer.cs:1163 | Passives.SkillKiDamageFactor(kiAtCast) (ChargedFist 1 + 0.04..0.20) | passive | CONDITIONAL (skill cast with kiAtCast >= 50) | multiply | 9c (SkillBlow)
Core/Passives.cs:131,554 & Game/ArenaPlayer.cs:1164 | Passives.LifeCostSkillDamageFactor(r) (FleshAsCoin 1 + 0.06..0.30) | passive | CONDITIONAL (skill with LifeShare > 0) | multiply | 9c (SkillBlow)
Core/Passives.cs:55,125,211 & Game/ArenaPlayer.cs:1165 | SkillUse.OverchargeFactor (Overcharge 6..30% roll -> 1.30f) | passive | CONDITIONAL (RNG roll per skill cast) | multiply | 9c (SkillBlow)
Core/Passives.cs:56,93,215-223,405-410 & Game/ArenaPlayer.cs:775,874,1166 | Passives.ConsumeShieldEdge / SkillUse.TakeShieldEdge (ShieldEdge 1 + 0.10..0.50) | passive | CONDITIONAL (next attack/bash/skill within 5s after blocked hit) | multiply | 12 (Strike / ShieldBash / SkillBlow)
Core/Passives.cs:52,116,317-322 & Game/ArenaPlayer.cs:778,1173 | Passives.AlertShot(now) (AlertFoot 1 + 0.10..0.50) | passive | CONDITIONAL (next non-magic ranged attack or skill shot within 3s after dodge/displacement skill) | multiply | 13 (Strike / FireSkillShot)
Core/Skills.cs:377-386 & Game/ArenaPlayer.cs:1380-1391 | SkillRules.BackFactor ((damage% + backBonus%) / damage%) | constant (recipe) | CONDITIONAL (skill with BackBonus when behind >110 deg or player Hidden) | multiply | 14 (SkillHit)
Core/Combat.cs:148,499 & Game/ArenaPlayer.cs:822 & Game/Projectile.cs:131 | CombatRules.Pierced (PierceSecondFactor = 0.6f) | constant | CONDITIONAL (second target pierced by piercing heavy/shot) | multiply | 14 (Strike / Projectile hit)
Core/Combat.cs:177,361 & Game/Projectile.cs:186 | Blow.Splash (AreaShare = 0.5f) | constant/weapon | CONDITIONAL (secondary targets in Grimoire/Area burst radius) | multiply | 14 (Projectile.Burst)
Core/Passives.cs:51,112,304 & Game/Projectile.cs:132 & Game/ArenaPlayer.cs:1182 | Passives.RangeFactor(dist) (RightDistance 1 + 0.03..0.15) | passive | CONDITIONAL (player arrow/bolt hitting > 15m from fire origin) | multiply | 15 (Projectile hit / FireSkillShot)
Core/Passives.cs:146,151,340-345 & Game/ArenaEnemy.cs:2355,2475 | Passives.TargetFactor(target, open) (Opportunist 1+0.05..0.25 if open; FirstStrike 1+0.05..0.25 if new target) | passive | CONDITIONAL (target staggered/downed/shocked; target != lastTarget) | multiply | 17 (ArenaEnemy.TakeBlow / Shoved)
Core/Passives.cs:105,432 & Game/ArenaEnemy.cs:2356 | Passives.BehindDamageFactor(behind) (Advantage 1 + 0.04..0.20) | passive | CONDITIONAL (attacker > 110 deg off enemy facing; omitted in Shoved) | multiply | 17 (ArenaEnemy.TakeBlow)
Core/Passives.cs:129,547-548 & Game/ArenaEnemy.cs:2357,2476 | Passives.AfflictedTargetFactor(Statuses) (ColdAsh 1 + 0.04..0.20) | passive | CONDITIONAL (target has Curse or Poison) | multiply | 17 (ArenaEnemy.TakeBlow / Shoved)
Core/Combat.cs:175-176,622-628,647 | CombatRules.KindFactor (Slime Pierce 0.5 / Blunt 1.5; Armoured Slash 0.8 / Blunt 1.25) | constant/weapon | CONDITIONAL (target species/armoured vs blow DamageKind) | multiply physical part | 18 (CombatRules.DamageTo)
Core/Combat.cs:174,260-267,630-639,648-649 | b.ElementShare (weapon effect value/100f or recipe 1/0) * CombatRules.ElementFactor (0.5 resist, 1.5 weak) | weapon/constant | CONDITIONAL (weapon elemental effect or recipe element vs target element) | multiply then add onto physical (physical + elemental) | 18 (CombatRules.DamageTo)
Core/Combat.cs:168-169,651 | CombatTuning.BackstabMultiplier (1.3f) | constant | CONDITIONAL (fromBehind > 110 deg; omitted in Shoved) | multiply | 19 (CombatRules.DamageTo)
Core/Combat.cs:170-171,652-669 | Enemy guard (Defend 75% block or EnemyGuardFactor 0.25f) / ArmourFrontFactor (0.2f non-heavy front) | target defence | CONDITIONAL (target guarding or armoured front & not staggered) | Defend / multiply | 19 (CombatRules.DamageTo)
Game/ArenaEnemy.cs:2362-2363,2478-2479 | target.Buffs.DamageTakenFactor (Guard 0.80f) | target buff | UNCONDITIONAL (while target has Guard) | multiply | 20 (ArenaEnemy.TakeBlow / Shoved)
Core/Combat.cs:201,995 | CombatTuning.BurnPerSecond (3/s for 3s) | status/constant | UNCONDITIONAL (while target burning) | add over dt (then * target Buffs.DamageTakenFactor in Hurt) | DoT pipeline
Core/Combat.cs:202,996 | CombatTuning.PoisonPerSecondPerStack (1.5/s * stacks, max 3, 6s) | status/constant | CONDITIONAL (stacks 1..3) | multiply stacks then add over dt (then * target Buffs.DamageTakenFactor) | DoT pipeline
Core/Combat.cs:203,997 | CombatTuning.BleedPerSecond (4/s for 4s, or 1.6s on pierce) | status/constant | CONDITIONAL (target moving or attacking) | add over dt (then * target Buffs.DamageTakenFactor) | DoT pipeline
Core/Combat.cs:131,566 & Game/ArenaEnemy.cs:2524 | CombatTuning.SlamDamage (6 flat) | constant | CONDITIONAL (overhead launch into floor) | flat damage (* target Buffs.DamageTakenFactor) | knock pipeline
Core/Combat.cs:130,596 & Game/ArenaEnemy.cs:2544 | CombatRules.ImpactDamage (FlightSpeed * 1.2f) | constant | CONDITIONAL (launched target hits wall) | multiply speed (* target Buffs.DamageTakenFactor) | knock pipeline

================================================================================
B. DAMAGE TAKEN (armour, block, guard, buffs, passives, statuses, floors/caps)
================================================================================
Core/Stats.cs:233-258 & Game/ArenaPlayer.cs:170-171 | DefenceRules.Defence(Armour, ArmourTier, magical) (Cloth 20/20, Leather 36/14, Plate 56/8 * 1.4^tier * quality) | armour (StatSheet) | UNCONDITIONAL (while equipped) | flat add to Sheet (Physical/MagicalDefence) | 1 (Sheet.Total)
Core/StatSheet.cs:33-37,55 & Game/ArenaPlayer.cs:243 | FortifyTuning.Defence (+30f PhysicalDefence for 8s, source "fortify") | buff (StatSheet) | UNCONDITIONAL (while active; physical only) | flat add to Sheet (no stacking) | 1 (Sheet.Total)
Core/StatSheet.cs:92-101 & Core/Stats.cs:235,237,260-264 & Game/ArenaPlayer.cs:1549 | 1f - Sheet.Reduction(a.Cast) where Reduction(D) = min(0.9f, max(0, D) / (D + 100f)) | armour+sheet+constant | CONDITIONAL (magical if a.Cast else physical; ReceiveAttack only, NOT DoT/wall) | diminishing D/(D+100), cap 0.90, then multiply (1 - R) | 2 (ReceiveAttack)
Core/Combat.cs:707-714 | Parry (taken = 0) | constant | CONDITIONAL (heavy, non-projectile, blocking, inFront <75 deg, parryReady, facesBlow, blockHeld <= parryWindow) | set 0 | 3 (CombatRules.Defend)
Core/Combat.cs:100,715-719 | Partial parry (taken = damage * (1 - 0.5f)) | constant | CONDITIONAL (heavy, outweighed >= 2x, 0.09s < blockHeld <= 0.18s) | multiply 0.5 (no vigor cost) | 3 (CombatRules.Defend)
Core/Combat.cs:180-183,331-335,721-736 | Loadout.Guard.reduction (Shield 1.0, 2H 0.85, 1H 0.70, Ranged/Focus 0.50) | weapon | CONDITIONAL (blocking or riposting, inFront <75 deg, not unblockable; scaled by vigor/cost if GuardBroken) | subtract damage * reduction (* paid) | 3 (CombatRules.Defend)
Core/Passives.cs:89,388 & Core/Combat.cs:184,721-723 | Passives.BlockReductionBonus (DeepShield +0.03..0.15) capped by MaxBlockReduction (0.95f) via Max(guard.reduction, Min(0.95, guard.reduction + bonus)) | passive + constant | CONDITIONAL (blocking; Shield 1.0 preserved by Max) | add then cap at 0.95 (floor at base guard.reduction) | 3 (CombatRules.Defend)
Core/Passives.cs:82,278-279 & Game/ArenaPlayer.cs:1572 | Passives.DamageTakenFactor -> TannedHide (1 - 0.02..0.10) | passive | CONDITIONAL (while Attacking: Swing or Heavy) | multiply | 4 (ReceiveAttack)
Core/Passives.cs:48,148,278-279 & Game/ArenaPlayer.cs:1572 | Passives.DamageTakenFactor -> BackToBack (1 - 0.02..0.10) | passive | CONDITIONAL (allyDistance <= 4m; ALWAYS INACTIVE in ArenaPlayer because float.PositiveInfinity is passed) | multiply | 4 (ReceiveAttack)
Core/Skills.cs:88,715 & Game/ArenaPlayer.cs:491,752,1572 | Buffs.DamageTakenFactor (Buff.Guard = 0.80f) | buff (BuffSet) | UNCONDITIONAL (while active; also applied to DoT and wall impact) | multiply | 4 (ReceiveAttack) / sole mult on DoT & wall
Core/StatSheet.cs:26-30 & Game/ArenaPlayer.cs:1572 | DamageTakenTuning.Clamp(factor) (Floor = 0.25f) | constant | CONDITIONAL (applied in ReceiveAttack to Passives.DamageTakenFactor * Buffs.DamageTakenFactor; NOT on DoT/wall) | floor max(0.25f, factor) | 4 (ReceiveAttack)
Core/Passives.cs:86,297-298 & Game/ArenaPlayer.cs:1574-1575 | Passives.SteadfastFactor (Steadfast 1 + 0.30..0.10, decreases per rank) | passive | CONDITIONAL (Hit while Action.Charge from non-heavy attack) | multiply (after DamageTakenTuning.Clamp) | 5 (ReceiveAttack)
Core/Combat.cs:201-203,986-1009 & Game/ArenaPlayer.cs:490-491 | Statuses.Tick DoT (Burn 3/s, Poison 1.5/s*stacks, Bleed 4/s if HorizontalSpeed > 0.5 or Attacking) * Buffs.DamageTakenFactor | status + buff | CONDITIONAL (active status; Bleed conditional on move/attack; bypasses Sheet.Reduction & Passives & Floor) | add over dt then multiply Guard | Update DoT path
Core/Combat.cs:130,596 & Game/ArenaPlayer.cs:752 | CombatRules.ImpactDamage(FlightSpeed) * Buffs.DamageTakenFactor | constant + buff | CONDITIONAL (Airborne hitting wall; bypasses Sheet.Reduction & Passives & Floor) | multiply 1.2 * Guard | Airborne wall path
Game/ArenaPlayer.cs:65,1714 | GodMode / Health = Max(0, Health - amount) | constant/debug | CONDITIONAL (GodMode skips subtraction) | subtract, floor 0 | 6 (Damage)

================================================================================
C. CRITICAL (chance, multiplier)
================================================================================
Core/Stats.cs:26,144-145,150-151 & Game/ArenaPlayer.cs:264,1210 | StatRules.CritChance(Stats, bonus) = min(CritCap 0.40, CritBase 0.05 + CritPerLuck 0.002 * E(Luck) + bonus) | stat + constant | UNCONDITIONAL | add then cap at 0.40 | 1 (WithStats / SkillHeal)
Core/Passives.cs:107,438,441-448 & Game/ArenaEnemy.cs:2350 | Passives.RollVitalPoint (VitalPoint +0.02..0.10) | passive | CONDITIONAL (target not targeting player: Foe != null || lostPlayer; only if not already crit; omitted in Shoved) | add onto CritChance, cap at 0.40 (conditional roll) | 2 (ArenaEnemy.TakeBlow)
Game/ArenaEnemy.cs:2277-2287,2345,2474 & Core/Combat.cs:373-378 | ApplyAmbush -> Blow.ForceCrit() | constant (stealth) | CONDITIONAL (enemy Awareness != Alert & attacker outside SightHalfAngle) | force crit (bypasses CritCap) | 2 (ArenaEnemy.TakeBlow / Shoved, before VitalPoint)
Core/Stats.cs:27,146-147 & Game/ArenaPlayer.cs:267,269,1212 | StatRules.CritMultiplier(Stats, magic, factor) = (1.5 + 0.005 * E(magic ? Int : Dex)) * factor | stat + constant | UNCONDITIONAL (Int for DamageKind.Magic & heals, Dex for physical) | add then multiply | 1 (WithStats / SkillHeal / ForceCrit)
Core/Passives.cs:106,435 & Game/ArenaPlayer.cs:266,1212 | Passives.CritMultiplierFactor (ColdPulse 1 + 0.05..0.25) | passive | UNCONDITIONAL | multiply whole CritMultiplier | 1 (passed as factor into StatRules.CritMultiplier)

================================================================================
D. SPEEDS (attack, move, run, dodge, draw, reload, cast/prep, projectile)
================================================================================
-- Attack speed (swing, heavy, skill swing, charge, over-draw) --
Core/Weapon.cs:81-122 | WeaponTraits.Speed (0.45..1.50 by type) | weapon | UNCONDITIONAL | base | 1 (WeaponProfile)
Core/Combat.cs:260-262 | Weapon effect type 5 ("Velocidad de ataque"): speed *= 1 + value / 100f | weapon | UNCONDITIONAL (while wielded) | multiply | 2 (WeaponProfile)
Core/Combat.cs:80,269 | WeaponProfile.Speed clamp [MinAttackSpeed 0.4f, MaxAttackSpeed 1.8f] | constant | UNCONDITIONAL | clamp [0.4, 1.8] | 3 (WeaponProfile)
Core/Combat.cs:320 | Loadout.Speed = IsDual ? (Main.Speed + Off.Speed) / 2 : Main.Speed | weapon | CONDITIONAL (dual wield averages both hands) | average | 4 (Loadout.Speed)
Core/Stats.cs:30,159 & Game/ArenaPlayer.cs:256 | StatRules.AttackSpeedFactor(Stats) (0.97 + 0.003 * E(Dex)) | stat | CONDITIONAL (omitted when Loadout.IsMagic -> 1f) | multiply | 5 (ArenaPlayer.SpeedFactor)
Core/StatSheet.cs:11,122,129-142 & Game/ArenaPlayer.cs:256 | Sheet.AttackSpeedFactor = 1 + Total(AttackSpeed) (Haste +0.15, Flurry +0.25) | buff (StatSheet) | UNCONDITIONAL (while mirrored into Sheet via Grant) | flat add in Sheet, then multiply (1 + total) | 5 (ArenaPlayer.SpeedFactor)
Core/Passives.cs:114,310 & Game/ArenaPlayer.cs:256-257 | Passives.QuiverFactor (LightQuiver 1 + 0.03..0.15) | passive | CONDITIONAL (Loadout.IsRanged && !Loadout.IsMagic) | multiply | 5 (ArenaPlayer.SpeedFactor)
Core/Combat.cs:80,398 | CombatRules.AttackSpeed(l, SpeedFactor) = min(MaxAttackSpeed 1.8f, l.Speed * SpeedFactor) | constant | UNCONDITIONAL | multiply then cap at 1.8f | 6 (SwingTime / HeavyTime / Charge)
Core/Combat.cs:62,71,79,399-400,406 | LightSwingTime (0.5s) / HeavySwingTime (0.75s) / AttackSpeed * RangedShotTimeFactor (1.4f if single-shot bow/xbow) | constant/weapon | CONDITIONAL (single-shot ranged adds * 1.4f time) | div then multiply | 7 (SwingTime / HeavyTime)
Core/Combat.cs:204,968 & Game/ArenaPlayer.cs:615,637,681,689,967 | Statuses.AttackSpeedFactor (Chill = 0.6f) | status | UNCONDITIONAL (while chilled) | div actionLength / multiply charge speed (AFTER MaxAttackSpeed cap) | 8 (StartSwing / Release / Charge / UseSkill)
Core/Passives.cs:113,307 & Game/ArenaPlayer.cs:681 | Passives.QuickHandFactor (QuickHand 1 + 0.08..0.40) | passive | CONDITIONAL (bow/xbow over-draw charge speed) | multiply charge speed (AFTER MaxAttackSpeed cap) | 9 (Advance over-draw)
Core/Passives.cs:121,363 & Game/ArenaPlayer.cs:689 | Passives.SpellChargeFactor (AgileTongue 1 + 0.04..0.20) | passive | CONDITIONAL (Loadout.IsMagic heavy charge speed) | multiply charge speed (AFTER MaxAttackSpeed cap) | 9 (Advance focus charge)

-- Draw & Reload speed --
Core/Stats.cs:31,161 & Game/ArenaPlayer.cs:259 | StatRules.DrawSpeedFactor(Stats) (0.97 + 0.005 * E(Dex)) | stat | CONDITIONAL (Loadout.Draws; no MaxAttackSpeed cap) | multiply Loadout.Speed | 1 (DrawSpeed)
Core/StatSheet.cs:13,125,129-142 & Game/ArenaPlayer.cs:259,487 | Sheet.ReloadSpeedFactor = 1 + Total(ReloadSpeed) (Haste +0.15, Flurry +0.25) | buff (StatSheet) | UNCONDITIONAL (while mirrored into Sheet; speeds bow draw AND Magazine.Tick) | flat add in Sheet, then multiply (1 + total) | 1 (DrawSpeed / Magazine.Tick)
Core/Combat.cs:204,968 & Game/ArenaPlayer.cs:259 | Statuses.AttackSpeedFactor (Chill = 0.6f) | status | CONDITIONAL (applied to DrawSpeed; NOT applied to Magazine.Tick!) | multiply | 1 (DrawSpeed)
Core/Passives.cs:114,310 & Game/ArenaPlayer.cs:259 | Passives.QuiverFactor (LightQuiver 1 + 0.03..0.15) | passive | CONDITIONAL (applied to DrawSpeed; NOT applied to Magazine.Tick!) | multiply | 1 (DrawSpeed)
Core/Combat.cs:65,403 & Game/ArenaPlayer.cs:679 | CombatRules.DrawTime(DrawSpeed) = max(DrawFloor 0.75s, DrawBase 2.0s / DrawSpeed) | constant | CONDITIONAL (Loadout.Draws) | div then floor at 0.75s | 2 (Advance draw)
Core/Weapon.cs:117 & Core/Combat.cs:251,852,870 & Game/ArenaPlayer.cs:487 | Magazine.ReloadTime (2.2s repeating xbow) ticked by dt * Sheet.ReloadSpeedFactor | weapon + buff (sheet) | CONDITIONAL (Magazine reloading) | multiply dt | Magazine reload

-- Move & Run speed --
Game/ArenaPlayer.cs:17,1791 | ArenaPlayer.Speed (4.4 m/s) | constant | UNCONDITIONAL | base | 1 (Walk)
Game/ArenaPlayer.cs:1773-1779 | Action move factor: Blocking 0.5, Swing 0.45, Heavy 0.25, Stagger 0.1, Charge 0.5 (* SureStepFactor if Draws), Idle 1.0 | constant (+ passive) | CONDITIONAL (current action/blocking) | multiply | 2 (Walk)
Core/Passives.cs:115,313 & Game/ArenaPlayer.cs:1775 | Passives.SureStepFactor (SureStep 1 + 0.10..0.50) | passive | CONDITIONAL (Action.Charge && Loadout.Draws) | multiply Charge factor 0.5f | 2 (Walk)
Core/Passives.cs:127,141,382,501-505 & Game/ArenaPlayer.cs:1778 | Passives.PrepMoveFactor(IsMagic ? OpenChannel 0/0.50..0.70 : baseFactor) via SteadyHands lerp toward 1.0 by 0.20..1.00 | passive | CONDITIONAL (Cast.Preparing && !Blocking) | clamp [0,1] then lerp toward 1.0 | 2 (Walk)
Core/Combat.cs:94,111,114,302,510,619-620 & Game/ArenaPlayer.cs:1541,1791 | RunFactor weight term: clamp(1.76 - 0.006 * (PlayerKg - 75) * Passives.RunLossFactor, 1.1, 1.8) | armour+weapon+passive+constant | CONDITIONAL (Sprinting; PackMule RunLossFactor 1 - 0.10..0.50 scales weight penalty) | subtract then clamp [1.1, 1.8] | 3 (RunFactor -> Walk)
Core/Stats.cs:39,171-173 & Core/Combat.cs:620 & Game/ArenaPlayer.cs:1541 | StatRules.RunDexterity(Stats) (0.85 + 0.35 * (1 - exp(-(E(Dex)-1)/20))) | stat | CONDITIONAL (Sprinting) | multiply (AFTER [1.1, 1.8] clamp) | 3 (RunFactor -> Walk)
Core/Passives.cs:49-50,85,292-294 & Game/ArenaPlayer.cs:1783-1791 | Passives.MomentumFactor (Momentum 1 + 0.04..0.20) | passive | CONDITIONAL (Sprinting, <=12m to enemy, aim <=30 deg, behind >110 deg; max over enemies) | multiply RunFactor | 3 (Walk)
Core/Senses.cs:41 & Game/ArenaPlayer.cs:1791 | SenseTuning.SneakSpeedFactor (0.5f) | constant | CONDITIONAL (Sneaking) | multiply | 4 (Walk)
Core/Combat.cs:204,206,957-966 & Game/ArenaPlayer.cs:1791 | Statuses.SpeedFactor = min(Chill 0.6f, Slow 0.6f) | status | UNCONDITIONAL (while chilled/slowed; non-stacking min) | min then multiply | 5 (Walk)
Core/StatSheet.cs:12,124,134 & Game/ArenaPlayer.cs:1791 | Sheet.MoveSpeedFactor = 1 + Total(MoveSpeed) (Haste +0.15) | buff (StatSheet) | UNCONDITIONAL (while mirrored into Sheet via Grant) | flat add in Sheet, then multiply (1 + total) | 6 (Walk)
Core/Passives.cs:150,355 & Game/ArenaPlayer.cs:1791 | Passives.SpeedFactor(Health, MaxHealth) (Adrenaline 1 + (0.03..0.15) * clamp(1 - HP/MaxHP, 0, 1)) | passive | CONDITIONAL (missing health ratio) | multiply | 7 (Walk)
Core/Passives.cs:57,91,398 & Game/ArenaPlayer.cs:1791 | Passives.IronHabitMove(Heavy) (IronHabit 1 + (0.10..0.50)*0.4 = +4..20%) | passive | CONDITIONAL (WeightClass == Heavy) | multiply | 8 (Walk)
Game/CaveTuningGame.cs:9 & Game/ArenaBootstrap.Cave.cs:1060 & Game/ArenaPlayer.cs:1758,1791 | WaterSpeedFactor (0.7f) | constant (terrain) | CONDITIONAL (standing in cave water cell) | multiply | 9 (Walk)

-- Dodge speed / distance / duration --
Core/Combat.cs:83,88,609-614 & Core/Passives.cs:91,394 & Game/ArenaPlayer.cs:722,1763 | CombatRules.DodgeTime = 0.32s * DodgeTimeFactor[0.9, 1.0, 1.2], Heavy excess * HeavyPenaltyFactor (IronHabit 1 - 0.10..0.50) | armour+weapon+passive+constant | CONDITIONAL (weight class; IronHabit on Heavy) | multiply | 1 (Dodge duration)
Core/Combat.cs:83,87,606-608 & Core/Passives.cs:111,480 & Game/ArenaPlayer.cs:1766 | CombatRules.DodgeDistance = 3.2m * DodgeDistanceFactor[1.1, 1.0, 0.75] + (Light ? Weightless 0.2..1.0m : 0) | armour+weapon+passive+constant | CONDITIONAL (weight class; normal dodge only) | multiply then add | 1 (Dodge distance)
Core/Passives.cs:119,328 & Game/ArenaPlayer.cs:947,982,1766 | Passives.DodgeReachBonus (LongLeap +0.3..1.5m) | passive | UNCONDITIONAL (normal dodge, invulnerable skill dash, and self-dash) | add | 2 (Dodge / Dash distance)
Core/Passives.cs:57,398 & Game/ArenaPlayer.cs:1766 | Passives.IronHabitMove(Heavy) (+4..20%) | passive | CONDITIONAL (WeightClass == Heavy; normal dodge only, not skill dashes) | multiply distance | 3 (Dodge distance)
Core/Stats.cs:36,168-169 & Game/ArenaPlayer.cs:1766 | StatRules.Agility(Stats) = min(1.15f, 0.97 + 0.003 * E(Dex)) | stat + constant | UNCONDITIONAL (normal dodge only; capped at 1.15f) | add, cap 1.15, multiply distance | 4 (Dodge distance)
Game/ArenaPlayer.cs:1764-1766 | Dodge velocity curve: (dist / dur) * (1.6 or 1.5) * (1 - t^2) * WaterSpeedFactor (0.7f) | constant (terrain) | CONDITIONAL (water cell; 1.5 for skill dodge vs 1.6 for normal dodge; ignores MoveSpeed/Chill) | div dur then multiply | 5 (Dodge Walk)

-- Cast / Prep speed --
Core/Passives.cs:121,137,362,486-487 & Core/Skills.cs:664 & Game/ArenaPlayer.cs:968 | SkillCast.prep = r.Prep * (1 - AgileTongue 0.04..0.20) * (Heals ? 1 - BriefWord 0.06..0.30 : 1) | passive | UNCONDITIONAL (AgileTongue) / CONDITIONAL (BriefWord on healing skills) | multiply | 1 (SkillCast ctor)
Core/Combat.cs:67,428 | CombatRules.CastTime (OrbCastFactor = 0.75f) | weapon | UNCONDITIONAL (off-hand Orb) — DEAD/UNWIRED, never called | multiply | N/A (unwired)

-- Projectile speed --
Game/Projectile.cs:8,35,54 | Base speed: ArrowSpeed 32 (* 1.3f if normal heavy), BoltSpeed 20 | constant/weapon | CONDITIONAL (arrow vs bolt; heavy vs basic) | multiply | 1 (Projectile.Fire / FireSkill)
Core/Passives.cs:117,325 & Game/Projectile.cs:34-35,53-54 | Passives.ArrowSpeedFactor (SwiftFlight 1 + 0.06..0.30) | passive | CONDITIONAL (all non-dagger player projectiles — erroneously includes magic bolts!) | multiply | 2 (Projectile.Fire / FireSkill)

================================================================================
E. RESOURCES (max health, vigor, mana, ki: max, regen, costs, gains)
================================================================================
Core/Stats.cs:18,128-129 & Game/ArenaPlayer.cs:64 | StatRules.MaxHealth(Stats) = 70 + 3 * E(Con) + 1 * (Level - 1) | stat + level | UNCONDITIONAL | add | 1 (MaxHealth)
Core/Passives.cs:94,413 & Game/ArenaPlayer.cs:63-64 | Passives.MaxHealthFactor(ShieldOrHeavy) (LivingBulwark 1 + 0.04..0.20) | passive | CONDITIONAL (HasShield || WeightClass == Heavy) | multiply | 2 (MaxHealth)
Core/Stats.cs:19,130 & Game/ArenaPlayer.cs:183 | StatRules.MaxVigor(Stats) = 80 + 2 * E(Con) | stat | UNCONDITIONAL | add | 1 (Vigor.Max)
Core/Stats.cs:20,131 & Game/ArenaPlayer.cs:183 | StatRules.VigorRegen(Stats) = 40 + 0.2 * E(Con) /s | stat | UNCONDITIONAL | add | 1 (Vigor.Regen)
Core/Combat.cs:57,792 & Core/Skills.cs:84,608 | VigorRegenDelay (0.8s; + SkillTuning.VigorHold 1.5s on skill spend) | constant | CONDITIONAL (time since last spend) | gate (delay) | 1 (Vigor.Tick / Mana.Tick)
Core/Passives.cs:47,145,335 & Game/ArenaPlayer.cs:461 | Passives.RegenFactor(now) (Breather 1 + 0.10..0.50) | passive | CONDITIONAL (now - lastCombat >= 3s; Vigor only) | multiply regen | 2 (Vigor.Tick)
Core/Combat.cs:58,793 & Game/ArenaPlayer.cs:461 | CombatTuning.BlockingRegenFactor (0.3f) | constant | CONDITIONAL (while Blocking; Vigor only, Mana passes blocking=false) | multiply regen | 3 (Vigor.Tick)
Core/Combat.cs:59-60,321,420-421,424 | LightVigorCost (11 * VigorFactor), HeavyVigorCost ((20 + 6*(lvl-1)) * VigorFactor), TwoHandedVigorFactor (1.35f), 0 if IsRanged | weapon + constant | CONDITIONAL (melee / two-handed / charge level) | add then multiply | Attack vigor spend
Core/Combat.cs:156 & Game/ArenaPlayer.cs:857 | CombatTuning.ShieldBashVigor (15 flat) | constant | CONDITIONAL (shield bash) | flat spend | ShieldBash
Core/Combat.cs:95 & Game/ArenaPlayer.cs:1538 | CombatTuning.SprintVigorPerSecond (6/s) | constant | CONDITIONAL (Sprinting) | flat spend/s | Sprint
Core/Combat.cs:59,89,615 & Core/Stats.cs:32,163 & Core/Passives.cs:144,331 & Game/ArenaPlayer.cs:1493 | Dodge vigor = 18 * DodgeVigorFactor[0.85, 1.0, 1.4] * StatRules.Quickness(1.03 - 0.003*E(Dex)) * Passives.DodgeVigorFactor(SecondStep 1 - 0.04..0.20) | armour/weapon + stat + passive | UNCONDITIONAL (weight class) | multiply (weight -> Quickness -> SecondStep) | Dodge
Core/Combat.cs:145,180-183,185,331-335,725 & Core/Stats.cs:34,174 & Core/Passives.cs:88,385 & Game/ArenaPlayer.cs:1564,1568 | Block vigor = stopped * guard.vigorPerDamage(1.1/1.5/1.7/2.0) * StatRules.BlockVigorFactor(1.05 - 0.005*E(Str)) * (guardCrush ? 2 : 1) * (misoriented ? 1.8 : 1) * (riposting ? 0 : BulwarkArm 1 - 0.06..0.30) | weapon + stat + constant + passive | CONDITIONAL (blocking / guardCrush / misoriented / riposting) | multiply | CombatRules.Defend
Core/Passives.cs:45,282-287 & Game/ArenaPlayer.cs:1722 | PassiveTuning.SecondWindVigor (+50 flat vigor) | passive | CONDITIONAL (SecondWind trigger <= 5..9% HP, 300s CD) | add (cap at Vigor.Max) | Damage
Core/Stats.cs:21,132 & Game/ArenaPlayer.cs:184 | StatRules.MaxMana(Stats) = 80 + 2 * E(Int) | stat | UNCONDITIONAL | add | 1 (Mana.Max)
Core/Stats.cs:22,133 & Game/ArenaPlayer.cs:184 | StatRules.ManaRegen(Stats) = 10 + 0.25 * E(Wis) /s | stat | UNCONDITIONAL | add | 1 (Mana.Regen)
Core/Combat.cs:325 & Core/Weapon.cs:121 & Game/ArenaPlayer.cs:462 | Loadout.RecoveryFactor (1 + OffProfile.Recovery; Orb 1.35f) | weapon | UNCONDITIONAL (while off-hand Orb held) | multiply mana regen | 2 (Mana.Tick)
Core/Combat.cs:68,423-424,427 | CombatRules.HeavyManaCost = (20 + 6*(lvl-1)) * (Grimoire ? 0.7f : 1f) | weapon + constant | CONDITIONAL (IsMagic charged heavy; GrimoireManaFactor NOT applied to skills) | add then multiply | Release (magic)
Core/Passives.cs:142,508-509 & Core/Skills.cs:586 & Game/ArenaPlayer.cs:911-912,917 | Passives.SkillCostFactor(r) (SereneSpring 1 - 0.05..0.25) | passive | CONDITIONAL (SkillRules.Heals(r) && SkillRules.IsMagic(r)) | multiply r.Cost | UseSkill / SkillBar.Use
Core/Passives.cs:54,122,234-243,366 & Game/ArenaPlayer.cs:1367-1369 | Passives.ArcaneEconomyMana (+2..10 flat mana) | passive | CONDITIONAL (once per skill use at >= 2 hits) | add (cap at Mana.Max) | GainSkillMana
Core/Combat.cs:215,806 | CombatTuning.KiMax (100f) | constant | UNCONDITIONAL | cap | Ki.Max
Core/Combat.cs:219-220,832-837 | KiDecayDelay (5s) & KiDecayPerSecond (-4/s) | constant | CONDITIONAL (now - lastCombat >= 5s) | subtract over dt (floor 0) | Ki.Tick
Core/Passives.cs:97,520 & Game/ArenaPlayer.cs:185,280,329 | Passives.StartingKi (LatentKi 6..30) | passive | UNCONDITIONAL (fight start / Restore / Rest; not scaled by DeepBreath) | set initial (clamp [0, KiMax]) | Ki.Reset
Core/Combat.cs:216-218 & Core/Skills.cs:126 & Game/ArenaPlayer.cs:826,1419-1420,1581 | Base Ki gains: KiPerBasic (5), KiPerHeavy (12), KiPerParry (20), recipe GainKi (KnuckleBurst 5/hit) | constant/recipe | CONDITIONAL (on hit / parry) | base gain | 1 (before GainKi)
Core/Passives.cs:98,523 & Game/ArenaPlayer.cs:1581 | Passives.ParryKiBonus (Forearms +5..25) | passive | CONDITIONAL (on parry) | flat add to KiPerParry (before DeepBreath) | 1 (ReceiveAttack Parry)
Core/Passives.cs:61,103,538-539 & Game/ArenaPlayer.cs:1521-1524 | Passives.CounterstepKi (Counterstep +5..17) | passive | CONDITIONAL (dodge/invuln dash within last 0.2s of hostile wind-up in threat range) | base gain (then * DeepBreath) | 1 (TryCounterstep)
Core/Passives.cs:96,517 & Game/ArenaPlayer.cs:209 | Passives.KiGainFactor (DeepBreath 1 + 0.10..0.50) | passive | UNCONDITIONAL (every GainKi call; not LatentKi or refunds) | multiply then add (cap at KiMax) | 2 (GainKi)
Core/Skills.cs:74,152,342-346 & Core/Passives.cs:132,557 & Game/ArenaPlayer.cs:915-917 | SkillRules.LifeCost = MaxHealth * r.LifeShare * Passives.SkillLifeCostFactor(r) (CrimsonDebt 1 - 0.05..0.25) | recipe + passive | CONDITIONAL (CostsLife(r); refused if Health <= lifeCost) | multiply | UseSkill / SkillBar.Use

================================================================================
F. SKILLS (cooldown, cost, range, area, duration, preparation, extra projectiles)
================================================================================
Core/Passives.cs:109,118,462-468 & Core/Skills.cs:613 & Game/ArenaPlayer.cs:917 | Passives.SkillCooldownFactor(r): LooseHand (1 - 0.05..0.25 if Displacement/Thrown) * ShortVolley (1 - 0.05..0.25 if physical multi-arrow) | passive | CONDITIONAL (skill kind) | multiply r.Cooldown | 1 (SkillBar.Use)
Core/Passives.cs:140,497 & Core/Skills.cs:613 & Game/ArenaPlayer.cs:917 | Passives.SkillCooldownReduction(r) (CleanHands -1..5s) | passive | CONDITIONAL (SkillRules.Cleanses(r)) | subtract AFTER SkillCooldownFactor, floor 0 | 2 (SkillBar.Use)
Core/Passives.cs:81,275 & Core/Skills.cs:649 & Game/ArenaPlayer.cs:666 | Passives.BasicLanded(Skills) (BattleRhythm -0.2..0.6s) | passive | CONDITIONAL (basic swing landed or ranged shot fired) | subtract from all active cooldowns | Advance (on hit)
Core/Passives.cs:123,369 & Core/Skills.cs:446,469,498 & Game/ArenaPlayer.cs:1010,1063,1177,1201,1220,1334,1347,1352 | Passives.SkillRangeFactor (LongWave 1 + 0.05..0.25) | passive | UNCONDITIONAL (multiplies r.Range; Radius unchanged; omitted in ProvokeEnemies!) | multiply | Reaches / ReachesLine / Mark / GroundPoint / AllyFor
Core/Combat.cs:252 & Core/Weapon.cs:119 | WeaponProfile.Area (Grimoire 1.6m burst radius) | weapon | UNCONDITIONAL (basic/heavy spell hit) | radius | Projectile.Burst
Core/Passives.cs:128,544 & Core/Skills.cs:366-370 & Game/ArenaPlayer.cs:1066-1070 | Passives.ZoneDurationFactor(r) (LingeringShadow 1 + 0.15..0.75) | passive | CONDITIONAL (IsZone: Ground/Area with Interval > 0) | multiply duration & round extra pulses | ResolveSkill
Core/Passives.cs:92,401 & Game/ArenaPlayer.cs:1088,1101,1281 | Passives.CommandSeconds (CommandVoice +1..5s) | passive | CONDITIONAL (Guard buff / Provoke; ignored on bosses by ArenaEnemy.Provoke!) | add seconds | ApplyRecipeGrants / ProvokeEnemies / ApplyAllySkill
Core/Passives.cs:139,494 & Game/ArenaPlayer.cs:1089,1282 | Passives.BlessBonus (LongBlessing +2..10s) | passive | CONDITIONAL (Bless buff) | add seconds | ApplyRecipeGrants / ApplyAllySkill
Core/Passives.cs:101,532 & Core/Passives.cs:455 & Game/ArenaPlayer.cs:1090,1283 | Passives.AttackSpeedBuffBonus(b) (BrawlerMomentum +0.5..2.5s) | passive | CONDITIONAL (Buff.Haste or Buff.Flurry) | add seconds | ApplyRecipeGrants / ApplyAllySkill / Dodged
Core/Passives.cs:104,429 & Game/ArenaPlayer.cs:1020 | Passives.StealthBonus (SilentSteps +0.6..3.0s) | passive | CONDITIONAL (recipe Stealth effect; NOT applied to Vanish) | add seconds | ResolveSkill
Core/Passives.cs:126,226-231,376-377 & Game/ArenaPlayer.cs:1054-1056 | ExtraProjectile (10..50% chance for +1 projectile on SkillShape.Shot) | passive | CONDITIONAL (RNG roll per cast) | add +1 projectile | BeginSkill -> ResolveSkill
(Cost & Prep modifiers listed in E and D respectively: SereneSpring, CrimsonDebt, AgileTongue, BriefWord, unwired GrimoireManaFactor & OrbCastFactor.)

================================================================================
G. STATUSES (duration on self, resistance, strength applied to foes)
================================================================================
Core/Stats.cs:41,182-187 & Game/ArenaPlayer.cs:202 | StatRules.StatusResist(Stats, s) = e / (e + 150) (e = E(Con) for Burn/Poison/Bleed; (E(Con)+E(Wis))/2 for Chill/Shock/Slow/Curse) | stat | UNCONDITIONAL | diminishing, then multiply (1 - resist) | 1 (ArenaPlayer.Afflict)
Core/Passives.cs:147,348 & Game/ArenaPlayer.cs:202 | Passives.StatusFactor (ColdBlood 1 - 0.05..0.25) | passive | UNCONDITIONAL | multiply durationFactor | 2 (ArenaPlayer.Afflict)
Core/Skills.cs:116,716 & Core/Combat.cs:918 | Buffs.StatusDurationFactor (Buff.Bless = 0.5f) | buff (BuffSet) | UNCONDITIONAL (while blessed) | multiply durationFactor, then max(left[i], factor * baseTime) | 3 (StatusSet.Apply)
Core/Combat.cs:202,931 | CombatTuning.PoisonMaxStacks (3) | status/constant | UNCONDITIONAL | cap stacks at 3 | StatusSet.Apply
Core/Combat.cs:150 & Game/ArenaEnemy.cs:2380 | CombatTuning.LightBleedShare (0.4f) | constant | CONDITIONAL (piercing heavy/shot applying Bleed to foe) | multiply BleedTime (4s -> 1.6s) | ArenaEnemy.TakeBlow
Core/Passives.cs:134,563 & Game/ArenaPlayer.cs:1442 | Passives.CurseDurationBonus (LongDusk +1..5s) | passive | CONDITIONAL (player skill inflicting Curse on foe) | flat add to CurseTime (8s) before foe's Bless | SkillHit
Core/Passives.cs:133,560 & Core/Combat.cs:208-209,932,970,978 & Game/ArenaPlayer.cs:398-399,1443 | Passives.CurseStrengthBonus (DeepCurse +0.02..0.10) | passive | CONDITIONAL (Curse applied/spread to foe) | subtract from CurseDamageFactor (0.85) & CurseHealFactor (0.85), floor 0, max kept | SkillHit / TryContagion
Core/Passives.cs:135,566-581 & Game/ArenaPlayer.cs:379-402 | Passives.ContagionRange (Contagion 4..8m) | passive | CONDITIONAL (cursed enemy dies) | spread remaining Curse & max curseBonus to nearest living foe | TryContagion
Core/Passives.cs:95,426 & Game/ArenaPlayer.cs:1448 | Passives.StunBonus (DryBlow +0.1..0.5s) | passive | CONDITIONAL (player skill applying Stun to foe) | flat add to stun duration (subject to enemy StunResist 5s) | SkillHit

================================================================================
H. HEALING (done, received, drain)
================================================================================
Core/Skills.cs:328,350-352 & Game/ArenaPlayer.cs:1208 | SkillRules.HitHeal(BasePower(Loadout), r) = (MainDamage / 0.5) * heal% / 100 | weapon + recipe | CONDITIONAL (heal skill) | base | 1 (SkillHeal)
Core/Stats.cs:141-142 & Game/ArenaPlayer.cs:1210,1212 | StatRules.HealFactor(Stats, crit, ColdPulse) = Potency(Wis) * (crit ? CritMultiplier(Stats, true, ColdPulse) : 1) | stat + passive | UNCONDITIONAL (Potency Wis) / CONDITIONAL (crit roll) | multiply | 2 (SkillHeal)
Core/Passives.cs:136,483 & Game/ArenaPlayer.cs:1212 | Passives.HealFactor (WarmHands 1 + 0.04..0.20) | passive | UNCONDITIONAL (heal skills; not SecondWind or Drain) | multiply | 3 (SkillHeal)
Core/Passives.cs:55,211 & Game/ArenaPlayer.cs:1212 | SkillUse.OverchargeFactor (Overcharge 1.30f) | passive | CONDITIONAL (RNG roll per cast) | multiply | 4 (SkillHeal)
Core/Passives.cs:59,138,490-491 & Game/ArenaPlayer.cs:1260 | Passives.TriageFactor(hp, maxHp) (Triage 1 + 0.08..0.40) | passive | CONDITIONAL (target hp / maxHp < 0.35f) | multiply | 5 (ApplyAllySkill)
Core/Combat.cs:209,212,973-982 & Core/Skills.cs:333-334 & Game/ArenaPlayer.cs:221 | Statuses.HealReceivedFactor = min(Curse ? max(0, 0.85 - curseBonus) : 1, Poison ? 0.85 : 1) | status | UNCONDITIONAL (while cursed/poisoned; non-stacking min) | min then multiply incoming heal | 6 (ArenaPlayer.Heal)
Core/Skills.cs:331 & Game/ArenaPlayer.cs:221 | SkillRules.Heal cap: min(MaxHealth, Health + amount) | constant | UNCONDITIONAL | add, cap at MaxHealth | 7 (ArenaPlayer.Heal)
Core/Passives.cs:46,83-84,282-287 & Game/ArenaPlayer.cs:1718-1724 | Passives.SecondWind (heal = MaxHealth * 0.10..0.15) | passive | CONDITIONAL (after Damage: 0 < Health <= MaxHealth * 0.05..0.09, 300s CD) | add directly to Health (cap MaxHealth; BYPASSES Statuses.HealReceivedFactor!) | ArenaPlayer.Damage
Core/Skills.cs:142,336-337 & Core/Passives.cs:130,551 & Game/ArenaPlayer.cs:1424 | SkillRules.DrainHeal = e.LastDamageTaken * (drain%/100) * Passives.DrainHealFactor (Thirst 1 + 0.10..0.50) | recipe + passive | CONDITIONAL (skill with Drain dealing >0 dmg) | multiply, then through ArenaPlayer.Heal (obeys HealReceivedFactor) | SkillHit

================================================================================
I. ANYTHING ELSE (poise, push, stealth, carry, invulnerability, guard-break, reach, stats)
================================================================================
Core/Stats.cs:12,14,122,124-125 | StatRules.Effective(v) (soft cap over 50 at 0.5/pt) & CapAt(lvl) (min(99, 10 + lvl)) | stat/constant | UNCONDITIONAL | piecewise linear / cap | 0 (feeds every E(Stat))
Core/Combat.cs:107-114,256,302,510 | CombatRules.PlayerKg = 75 + ArmourWeight[2/6/20] + Main.Weight + Off.Weight (Weight = FamilyWeight / Speed) | armour+weapon+constant | UNCONDITIONAL | add | Poise / RunFactor / GetUp
Core/Stats.cs:179 & Core/Combat.cs:119,468,513-514 | Player Poise = (PlayerKg + E(Con) * 3) * Passives.PoiseFactor (Immovable 1 + 0.08..0.40) | stat+armour+weapon+passive | UNCONDITIONAL (in KnockOnPlayer; bypassed by ForcedPush; never Exhausted) | add then multiply | KnockedBy
Core/Stats.cs:178 & Core/Combat.cs:119,125,136,156,463-464,480-492 | Player Push = (E(Str) * 3 + gearKg * 5 + power[Heavy 20/35/50, Bash 28, recipe]) * PushFactor(WeaponType: 0/0.55/0.75/1 on heavies only) | stat+weapon+constant | CONDITIONAL (heavy / bash / push skill; PushFactor only on melee heavy) | add then multiply | Strike / ShieldBash / SkillHit
Core/Combat.cs:120,128-129,474-477,558-581 & Core/Skills.cs:129-130 | Shove thresholds (0.6 Stagger, 1.0 Push, 1.6 Launch), LaunchMaxDistance (8m), LaunchMaxHeight (1.4m), ForcedKnock HugeWeight (500 kg -> 0.4m nudge) | constant | CONDITIONAL (shove/forced push) | threshold / cap | KnockOf / ForcedKnock
Core/Combat.cs:172,658 & Core/Passives.cs:87,301 & Game/ArenaEnemy.cs:2361 | Enemy guard vigor pressure: HeavyGuardVigorFactor (1.75f) * Passives.GuardBreakFactor (GuardBreaker 1 + 0.10..0.50) | constant + passive | CONDITIONAL (player heavy vs guarding enemy) | multiply enemy block vigor cost | CombatRules.DamageTo
Core/Stats.cs:33,165-166 & Core/Passives.cs:102,535 & Game/ArenaPlayer.cs:105 | StatRules.DodgeInvulnerable = min(0.30s, 0.23 + 0.001 * E(Dex)) + max(0, Passives.DodgeInvulnerableBonus Slip +0.02..0.10s) | stat+constant+passive | UNCONDITIONAL (during Action.Dodge including InvulnerableDash) | add, cap 0.30s, then ADD Slip after cap | Invulnerable
Core/Combat.cs:132,599 & Core/Stats.cs:32,163 & Game/ArenaPlayer.cs:1680 | Knockdown get-up time = (0.8 + PlayerKg * 0.012) * StatRules.Quickness (1.03 - 0.003 * E(Dex)) | armour+weapon+stat+constant | CONDITIONAL (when knocked down) | add then multiply | KnockedDown
Core/Combat.cs:81-82,98-99,305,709-710 | ParryWindow (0.18s) * (enemy.WeaponWeight / Loadout.ParryWeight >= 2 ? OutweighedParryFactor 0.5 : 1); ParryRecovery (0.4s) | weapon + constant | CONDITIONAL (heavy melee parry) | multiply | CombatRules.Defend
Core/Combat.cs:144-145,547-554 & Game/ArenaPlayer.cs:1555-1561 | Front block cone (<75 deg), GuardTurnAngle (12 deg), MisorientedGuardVigorFactor (1.8x, blocks parry) | constant | CONDITIONAL (blocking heavy from side/overhead) | angle test / multiply vigor cost | ReceiveAttack / Defend
Core/Passives.cs:124,372 & Game/ArenaPlayer.cs:1610 | Passives.HoldsCast(Rng) (ColdMind 10..50% chance) | passive | CONDITIONAL (silencing attack while casting skill or charging focus spell) | RNG resist | ReceiveAttack
Core/Passives.cs:86,297 & Game/ArenaPlayer.cs:1574 | Passives.HoldsCharge(a.Heavy) (Steadfast rank >= 1) | passive | CONDITIONAL (non-heavy hit while charging) | prevents interrupt | ReceiveAttack
Core/Skills.cs:110-111,389-390 & Core/Passives.cs:58,104,110,429,471-477 & Game/ArenaPlayer.cs:406-408,1020 | Stealth duration: recipe Stealth + SilentSteps (+0.6..3.0s); Vanish on kill (0.5..1.5s, 8s CD, no SilentSteps); StealthNearRange (2m detection floor) | passive + constant | CONDITIONAL (stealthed / on kill) | add / max | ResolveSkill / TryVanish
Core/Senses.cs:20-28,96-108,145 | Sneak CrouchSight (0.5f sight stimulus); MoveNoiseRadii ({0, 2.5, 7, 16, 26}); ArmourNoise (0.6 + 0.4 * armourNoise, always 1f today) | constant (+ armour unwired) | CONDITIONAL (sneaking / moving / fighting) | multiply | ArenaEnemy.UpdateSenses
Core/Stats.cs:40,175 | StatRules.CarryCapacity(Stats) = 30 + 1.5 * E(Str) kg | stat | UNCONDITIONAL (not yet wired to encumbrance/combat) | add | StatRules
Core/Combat.cs:167,453 | Weapon reach = WeaponProfile.Reach + (Ranged ? 0 : MeleeReachBonus 0.75m) | weapon + constant | UNCONDITIONAL | add | CombatRules.Light / Heavy
Core/Combat.cs:195,365 & Game/ArenaEnemy.cs:2426 | Blow.Poise = Damage * (Heavy ? 2.2f : 1f) * (wound.Deflected ? 0.5f : 1f) | constant | CONDITIONAL (light vs heavy; deflected) | multiply final Blow.Damage | ArenaEnemy.TakeBlow

================================================================================
PIPELINE 1: ONE PLAYER BASIC HIT DEALING DAMAGE (WEAPON NUMBER -> ENEMY HEALTH)
================================================================================
1. Core/Weapon.cs:308: Weapon.Damage (fixed integer rolled at generation in DamageMin..DamageMax for its metal/rarity).
2. Core/Combat.cs:255,393-395: WeaponProfile.Damage = CombatRules.Power(w.Damage) [identity, PowerCurve=1f] * w.Traits.DamageFactor (Core/Weapon.cs:66-75).
3. Core/Combat.cs:324,329: Loadout.MainDamage = (MainProfile.Damage * MainProfile.Power + Loadout.SpellBoost) * (IsMagic ? CombatTuning.MagicBasicFactor 0.5f : 1f). (Dual off-hand step instead uses OffProfile.Damage * OffProfile.Power.)
4. Core/Combat.cs:431-437 (CombatRules.Light, called at Game/ArenaPlayer.cs:616): * CombatTuning.ComboMultiplier[ComboStep % 3] (1.0 / 1.05 / 1.3) * (hand == 1 ? CombatTuning.OffHandShare 0.7f : 1f).
5. Game/ArenaPlayer.cs:262-271 (WithStats, called at Game/ArenaPlayer.cs:616):
   5a. Roll crit: StatRules.RollCrit(Stats, Rng) against StatRules.CritChance(Stats) = min(0.40, 0.05 + 0.002 * E(Luck)) (Core/Stats.cs:144-151).
   5b. Compute critMult = StatRules.CritMultiplier(Stats, weapon.Traits.Damage == Magic, Passives.CritMultiplierFactor [ColdPulse]) = (1.5 + 0.005 * E(Int or Dex)) * (1 + ColdPulse) (Core/Stats.cs:146-147; Core/Passives.cs:435).
   5c. Multiply Blow.Damage by: StatRules.DamageFactor(Stats, weapon, crit, critMultFactor, potency: !Loadout.IsMagic) [= (IsMagic ? 1 : 0.7 + 0.03 * E(weapon.Stat)) * (crit ? critMult : 1)] * Buffs.DamageFactor (Might 1.15, Core/Skills.cs:712) * Statuses.DamageFactor (Curse max(0, 0.85 - curseBonus), Core/Combat.cs:970) * Passives.ConcentrationFactor(now) (1 + 0.03..0.15 if >=2s unhit, Core/Passives.cs:359) * Passives.ElementDamageFactor(b.Element) (SternLight 1 + 0.06..0.30 if Light, Core/Passives.cs:512).
6. Game/ArenaPlayer.cs:616: * Passives.BasicDamageFactor (StoneKnuckles 1 + 0.04..0.20, Core/Passives.cs:526).
7. Game/ArenaPlayer.cs:616,844-850 (Countered): * CombatTuning.CounterMultiplier (1.5f, Core/Combat.cs:101,363) if within 2s after a parry (consumed).
8. [Branch: drawn bow/xbow only] Game/ArenaPlayer.cs:599 (Loose): * CombatTuning.DrawnShotDamage (3f, Core/Combat.cs:65).
9. Game/ArenaPlayer.cs:775 (Strike, at Progress >= LightHitAt 0.42): * Passives.ConsumeShieldEdge(now) (ShieldEdge 1 + 0.10..0.50 if within 5s after block, consumed, Core/Passives.cs:405-410).
10. [Branch: non-magic ranged only] Game/ArenaPlayer.cs:778 (Strike): * Passives.AlertShot(now) (AlertFoot 1 + 0.10..0.50 if within 3s after dodge/displacement skill, consumed, Core/Passives.cs:317-322), then fires Projectile.
11. [Branch: arrow/bolt projectile hit only] Game/Projectile.cs:132: * Passives.RangeFactor(distance) (RightDistance 1 + 0.03..0.15 if distance > 15m, Core/Passives.cs:304). (Grimoire splash hits secondary enemies with * CombatTuning.AreaShare 0.5f at Game/Projectile.cs:186.)
12. Game/ArenaEnemy.cs:2301-2343 (TakeBlow gates): returns 0 if dead/spawning/dodging, or shield-stopped projectile (CombatRules.ShieldStopsShot), or parried (heavies only, not basics).
13. Game/ArenaEnemy.cs:2277-2287,2345 (ApplyAmbush): if enemy not Alert and attacker outside SightHalfAngle and !b.Crit, calls Blow.ForceCrit() (Core/Combat.cs:373-378) -> * stored critMult.
14. Game/ArenaEnemy.cs:2350-2354 (RollVitalPoint): if !b.Crit and enemy not targeting player (Foe != null || lostPlayer), rolls VitalPoint (+2..10% capped at 0.40, Core/Passives.cs:441-448) -> Blow.ForceCrit() (* stored critMult).
15. Game/ArenaEnemy.cs:2355-2357: * Passives.TargetFactor(enemy, staggered || Statuses.Stunned) [Opportunist 1+0.05..0.25 * FirstStrike 1+0.05..0.25, Core/Passives.cs:340-345] * Passives.BehindDamageFactor(behind >110 deg) [Advantage 1+0.04..0.20, Core/Passives.cs:432] * Passives.AfflictedTargetFactor(Statuses) [ColdAsh 1+0.04..0.20 if Curse/Poison, Core/Passives.cs:547-548].
16. Core/Combat.cs:644-671 (CombatRules.DamageTo, called at Game/ArenaEnemy.cs:2360):
    16a. physical = b.Damage * CombatRules.KindFactor(Spec, b.Kind) (Slime Pierce 0.5 / Blunt 1.5; Armoured Slash 0.8 / Blunt 1.25; Core/Combat.cs:622-628,647).
    16b. elemental = b.Damage * b.ElementShare * CombatRules.ElementFactor(Spec.Element, b.Element) (0.5 resist / 1.5 weak; Core/Combat.cs:630-639,648).
    16c. total = physical + elemental (Core/Combat.cs:649).
    16d. Branch (mutually exclusive): if fromBehind -> total *= CombatTuning.BackstabMultiplier (1.3f, Core/Combat.cs:651); else if guarding && !staggered -> CombatRules.Defend with 75% enemy block reduction (Core/Combat.cs:652-664,685-686); else if target.Armoured && !staggered && !b.Heavy -> total *= CombatTuning.ArmourFrontFactor (0.2f, Core/Combat.cs:665-669).
17. Game/ArenaEnemy.cs:2362-2363: if enemy has Guard buff, wound.Damage *= enemy.Buffs.DamageTakenFactor (0.80f, Core/Skills.cs:715).
18. Game/ArenaEnemy.cs:2365: enemy.Health -= wound.Damage (kills enemy at line 2378 if Health <= 0).

================================================================================
PIPELINE 2: ONE ENEMY HIT REACHING THE PLAYER (ENEMY DAMAGE -> PLAYER HEALTH)
================================================================================
1. Game/ArenaEnemy.cs:1994-2000 (BlowDamage, called at BeginStrike:2026 or Strike:2101,2109):
   1a. d = Attack.Damage * Spec.DamageFactor * enemy.Buffs.DamageFactor (Might 1.15, Core/Skills.cs:712) * enemy.Statuses.DamageFactor (Curse max(0, 0.85 - curseBonus), Core/Combat.cs:970).
   1b. If enemy has passives and Attack.Cast: d *= enemy.passives.ConcentrationFactor(now) (Core/Passives.cs:359).
   1c. If enemy skillUse != null and Attack.Recipe != null: d *= skillUse.OverchargeFactor (1.30f, Core/Passives.cs:211).
   (Delivered via Land -> player.ReceiveAttack at ArenaEnemy.cs:2198, or Projectile -> player.ReceiveAttack at Projectile.cs:168.)
2. Game/ArenaPlayer.cs:1546-1547 (ReceiveAttack gates): return null if !Alive or spectating or Invulnerable (Action.Dodge && ActionTime < min(0.30, 0.23 + 0.001*E(Dex)) + Slip, Core/Stats.cs:165-166).
3. Game/ArenaPlayer.cs:1549 (Armour + Flat Defence): damage *= 1f - Sheet.Reduction(a.Cast), where Sheet.Total sums Armour ("armour": DefenceRules.Defence, Core/Stats.cs:252-258) + Fortify ("fortify": +30 physical, Core/StatSheet.cs:35), and DefenceRules.Reduction(D) = min(0.90, max(0, D) / (D + 100)) (Core/Stats.cs:260-264; Core/StatSheet.cs:92-101).
4. Game/ArenaPlayer.cs:1564-1569 -> Core/Combat.cs:700-737 (CombatRules.Defend):
   4a. If !blocking/riposting || !inFront (<75 deg) || a.Unblockable -> DefenceResult.Hit, taken = damage.
   4b. Else if parryReady && !riposting && a.Heavy && !projectile && facesBlow: if blockHeld <= 0.18 * (weightRatio>=2 ? 0.5 : 1) -> Parried, taken = 0 (returns early at ArenaPlayer.cs:1587); else if outweighed && blockHeld <= 0.18 -> Blocked, taken = damage * (1 - 0.5f) (no vigor).
   4c. Else normal block: reduction = blockReductionBonus > 0 ? max(guard.reduction, min(0.95, guard.reduction + DeepShield)) : guard.reduction; stopped = damage * reduction; cost = stopped * guard.vigorPerDamage * StatRules.BlockVigorFactor(Stats) * (guardCrush ? 2 : 1) * (misoriented ? 1.8 : 1) * (riposting ? 0 : Passives.BlockVigorFactor [BulwarkArm]). If Vigor >= cost -> Blocked, taken = damage - stopped; else -> GuardBroken, taken = damage - stopped * (Vigor / cost).
5. Game/ArenaPlayer.cs:1572 (Post-block damage-taken multipliers + floor):
   taken *= DamageTakenTuning.Clamp(Passives.DamageTakenFactor(Attacking, float.PositiveInfinity) [TannedHide while Attacking; BackToBack inactive] * Buffs.DamageTakenFactor [Guard 0.80]), floored at DamageTakenTuning.Floor = 0.25f (Core/StatSheet.cs:26-30).
6. Game/ArenaPlayer.cs:1574-1575 (Steadfast): if result == Hit && Current == Action.Charge && Passives.HoldsCharge(a.Heavy), taken *= Passives.SteadfastFactor (1 + 0.30..0.10, Core/Passives.cs:297-298) [applied AFTER DamageTakenTuning.Clamp].
7. Game/ArenaPlayer.cs:1634 -> 1711-1731 (Damage): if taken > 0 and !GodMode, Health = Mathf.Max(0, Health - taken); then checks Passives.SecondWind (Core/Passives.cs:282-287) which directly heals Health = min(MaxHealth, Health + heal) and adds +50 Vigor if triggered; if Health <= 0 -> Action.Dead.
[Note: Status DoT (ArenaPlayer.cs:490-491) and Airborne wall impact (ArenaPlayer.cs:752) skip steps 3, 4, 5-floor, and 6, multiplying raw damage ONLY by Buffs.DamageTakenFactor before calling Damage().]

================================================================================
INCONSISTENCIES FOUND
================================================================================
1. BROKEN PASSIVE — Thief Reflexes Haste bypasses StatSheet: Game/ArenaPlayer.cs:1494 calls Passives.Dodged(Buffs) which calls Buffs.Apply(Buff.Haste, ...) directly (Core/Passives.cs:455), bypassing ArenaPlayer.Grant / Sheet.MirrorBuff. Because ArenaPlayer reads AttackSpeedFactor, MoveSpeedFactor, and ReloadSpeedFactor exclusively from Sheet (ArenaPlayer.cs:256,259,487,1791), Reflexes displays the Haste HUD tag but grants 0% attack, move, and reload speed!
2. Buffs still read from BuffSet (not StatSheet) on the player: Buff.Might -> Buffs.DamageFactor (ArenaPlayer.cs:269); Buff.Guard -> Buffs.DamageTakenFactor (ArenaPlayer.cs:491,752,1572); Buff.Bless -> Buffs.StatusDurationFactor via Statuses.Apply(..., Buffs) (ArenaPlayer.cs:202, and ArenaPlayer.Bless at line 236 writes Buffs.Apply directly instead of Grant).
3. Unwired / dead weapon & passive rules:
   - CombatRules.CastTime (CombatTuning.OrbCastFactor = 0.75f, Core/Combat.cs:67,428) is never called anywhere.
   - CombatRules.SkillManaCost (CombatTuning.GrimoireManaFactor = 0.7f, Core/Combat.cs:68,427) is only called for HeavyManaCost (charged focus heavy, line 423), NEVER in ArenaPlayer.UseSkill or SkillBar.Use for mana skills.
   - Passives.DamageTakenFactor's BackToBack check (Core/Passives.cs:279) is hardcoded to float.PositiveInfinity in ArenaPlayer.cs:1572 even though allied companions exist in arena.Enemies.
   - NoiseRules.Radius (Core/Senses.cs:96-105) supports armourNoise, but ArenaEnemy.cs:570 omits it (always defaults to 1f), ignoring player armour weight.
4. Double-clamping and bonuses bypassing caps/floors:
   - MaxAttackSpeed (1.8f) is clamped twice: in WeaponProfile (Core/Combat.cs:269) and in CombatRules.AttackSpeed (Core/Combat.cs:398); meanwhile Statuses.AttackSpeedFactor (Chill), QuickHandFactor, and SpellChargeFactor are applied AFTER the second cap (ArenaPlayer.cs:615,637,681,689,967), so QuickHand and AgileTongue bypass MaxAttackSpeed.
   - DrawSpeed (ArenaPlayer.cs:259) skips MaxAttackSpeed (only floored by DrawFloor 0.75s), while over-draw charge speed (ArenaPlayer.cs:681) goes through the 1.8f cap before QuickHandFactor.
   - StatRules.DodgeInvulnerable (Core/Stats.cs:165-166) caps the Dexterity part at 0.30s BEFORE adding Slip (+0.02..0.10s), letting Slip bypass DodgeInvulnMax (up to 0.40s).
   - CombatRules.RunFactor (Core/Combat.cs:619-620) clamps the weight term to [1.1, 1.8] BEFORE multiplying StatRules.RunDexterity (0.85..1.20), so final RunFactor bypasses both bounds (0.935..2.16).
   - DamageTakenTuning.Clamp (Floor = 0.25f, Core/StatSheet.cs:26-30) is applied only in ReceiveAttack (ArenaPlayer.cs:1572, before SteadfastFactor), NOT on DoT (line 491) or wall impact (line 752); DoT and wall impact also bypass Sheet.Reduction and Passives.DamageTakenFactor.
   - SecondWind (ArenaPlayer.cs:1718-1724) adds directly to Health, bypassing ArenaPlayer.Heal and therefore bypassing Statuses.HealReceivedFactor (Curse/Poison healing cuts).
5. Scope bugs / passive mismatches on the player:
   - Passives.ArrowSpeedFactor (SwiftFlight, "arrows and bolts") is applied to magic bolts too in Game/Projectile.cs:34-35 (unconditionally) and 53-54 (whenever !dagger).
   - Magazine.Tick (ArenaPlayer.cs:487) uses Sheet.ReloadSpeedFactor (Haste + Flurry), omitting Statuses.AttackSpeedFactor (Chill) and Passives.QuiverFactor (LightQuiver), whereas DrawSpeed (ArenaPlayer.cs:259) includes both.
   - Passives.StealthBonus (SilentSteps) extends recipe stealth (ArenaPlayer.cs:1020) but NOT Vanish stealth on kill (ArenaPlayer.cs:404-410).
   - ProvokeEnemies (ArenaPlayer.cs:1108) omits Passives.SkillRangeFactor when calling SkillRules.Reaches (unlike HitShape at line 1352); and ArenaEnemy.Provoke on bosses (ArenaEnemy.cs:2626) calls SkillRules.ProvokeSeconds without bonusSeconds, silently dropping CommandVoice (+1..5s) on bosses.
   - ArenaEnemy.Shoved (ArenaEnemy.cs:2466-2490, used by ShieldBash and Push/ForcedPush skills) omits RollVitalPoint, BehindDamageFactor (Advantage), and BackstabMultiplier, all of which TakeBlow applies (lines 2350-2360).
   - Countered (CounterMultiplier 1.5f, ArenaPlayer.cs:844-850) applies to basic swings and heavies, not to skills or ShieldBash.
   - BattleRhythm (ArenaPlayer.cs:666) shortens cooldowns on ranged shot fire (not hit) because Strike returns 1 immediately for projectiles.
   - Invulnerable skill dashes (ArenaPlayer.cs:1764-1766) use 1.5*(1-t^2) and ignore Agility and IronHabitMove, whereas normal dodges use 1.6*(1-t^2) and apply both.
6. Same concept computed in multiple places / UI drift:
   - Game/ArenaBootstrap.Stats.cs:133-140 (Build panel) omits active passives used in combat: QuiverFactor from Attack Speed, LightDodgeBonus/DodgeReachBonus/IronHabitMove from Dodge Distance, Slip from Dodge Invulnerability, ColdPulse from Crit Multiplier, Adrenaline/IronHabitMove from Walk/Run Speed, and BasicDamageFactor/ChargedHeavyFactor from Basic/Heavy Damage.
   - Loadout.DefenceReduction (Core/Combat.cs:299) duplicates StatSheet.Reduction (Core/StatSheet.cs:100) and remains as a fallback in ArenaBootstrap.Stats.cs:156.
   - SkillRules.RecipeBackFactor (Core/Skills.cs:381-386) duplicates inline back-bonus math in ArenaPlayer.SkillHit (ArenaPlayer.cs:1380-1392); SkillRules.IsBehind (Core/Skills.cs:410-419) is duplicated inline at ArenaPlayer.cs:1384 and ArenaEnemy.cs:2307.
   - ApplyRecipeGrants (ArenaPlayer.cs:1081-1094) and ApplyAllySkill (ArenaPlayer.cs:1276-1297) duplicate the exact buff-duration passive bonus logic.
   - Passives.RangeFactor (Distancia Justa) and Passives.AlertShot (Pie Atento) are each wired in two separate sites (normal shots vs skill shots: Projectile.cs:132 / ArenaPlayer.cs:1182; ArenaPlayer.cs:778 / 1173).
7. Enemies vs Player asymmetries:
   - Defence system: Player uses StatSheet (physical/magical flat defence, D/(D+100), 90% cap, Fortify); enemies have no StatSheet and armoured enemies still use flat ArmourFrontFactor (0.2f non-heavy front) + ArmouredSlash (0.8) / ArmouredBlunt (1.25) (Core/Combat.cs:626,665-669).
   - Buff speed stacking & Chill on attack speed: Player adds Haste + Flurry in StatSheet (1 + 0.15 + 0.25 = 1.40) and caps at MaxAttackSpeed 1.8f; enemies multiply them in BuffSet.AttackSpeedFactor (1.15 * 1.25 = 1.4375, ArenaEnemy.cs:1887) with only a 0.15s windup floor, AND ArenaEnemy.cs NEVER reads Statuses.AttackSpeedFactor (Chill does NOT slow enemy attacks, only enemy movement!).
   - DamageTakenTuning.Clamp (0.25f floor): Applied to player in ReceiveAttack (ArenaPlayer.cs:1572), never applied to enemies (ArenaEnemy.cs:2362,2478,2560).
   - Status resistance: Player applies StatRules.StatusResist + ColdBlood + Bless (ArenaPlayer.cs:202); enemies pass durationFactor = 1f in Afflict (ArenaEnemy.cs:448), ignoring StatRules.StatusResist even for Duelists with Stats.
   - Exhaustion: Enemies suffer TiredMoveFactor (0.6f, ArenaEnemy.cs:871) and ExhaustedPoiseFactor (0.75f, ArenaEnemy.cs:2402); player suffers neither.
   - Critical hits: Enemies/Duelists never roll crits on attacks (ArenaEnemy.BlowDamage lines 1994-2000), only on companion Healer heals (line 1479).
   - Guard mechanics: Enemy guard blocks a flat 75% (1 - EnemyGuardFactor, Core/Combat.cs:685-686) with no directional GuardSide / MisorientedGuardVigorFactor penalty; player guard varies 50/70/85/100% by gear and pays 1.8x vigor when misoriented against heavies.
   - Projectiles: Enemy projectiles all fly at EnemyArrowSpeed 17 with gravity (including magic bolts, Projectile.cs:69,80); player arrows fly at 32 (* 1.3 heavy) with gravity and magic bolts at 20 with 0 gravity.
   - Companion Healer buffing player: ArenaEnemy.cs:1544-1545 calls player.Bless() (hardcoded 8s, ignoring LongBlessing/recipe duration) vs player.Grant(e.Buff).
   - DoT application: Enemy DoTs accumulate into whole points (bleedOwed >= 1, ArenaEnemy.cs:233) before Hurt; player DoTs subtract every frame (ArenaPlayer.cs:491).

[exited with code 0]
```
