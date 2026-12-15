# Ataques básicos y cargados del Sanador (Sacerdote)

**Fecha:** 2026-12-14  
**Tamaño:** Cambio chico (reglas en `Core`, combate/VFX en `Game`, pruebas Unitarias y PlayMode)

## Objetivo y motivo
Que el Sanador (`AdventurerClass.Healer`) no dependa únicamente de curar y usar *Chispa de Alba*: tanto el compañero/duelista como el jugador deben contar con ataques mágicos **básicos** y **cargados** de color **verde clarito**, con **daño base menor** al del Mago y el Brujo (manteniendo el peso del arma equipada y sin debilitar sus curaciones ni habilidades). Además, el Sanador recién verificado debe arrancar con **Cetro** (`HolySymbol`) en lugar de Maza.

## Enfoques considerados
1. **Enfoque elegido — Foco de Sanador (`HolySymbol`/`Crook`) + fallback en IA de compañero:**
   - En `Core/Enemies.cs` / `ArenaEnemy.cs`, cuando `HealerRules.Decide` devuelve `None` (habilidades en enfriamiento o sin maná) y hay un enemigo visible dentro del alcance, el compañero Sanador cae a sus combos de foco (`HealerFocus`: básico gratis y cargado con maná), incluso antes de retroceder si lo persiguen. Su daño base (`3` básico, `7` cargado) es menor que el de Mago/Brujo (`5` y `11`).
   - En `Core/Weapon.cs` / `Core/Combat.cs` / `Core/Skills.cs`, `HolySymbol` pasa a ser la primera familia del Sanador (arma inicial = Cetro, siempre de una mano, nunca Relicario en mano principal) manteniendo `Mace` en la lista por compatibilidad. `HolySymbol` y `Crook` usan `CombatTuning.HealerBasicFactor = 0.35f` (vs. `MagicBasicFactor = 0.50f`) para básicos y cargados, mientras `SkillRules.BasePower` lee `Loadout.SpellDamage` para no bajar curaciones ni habilidades.
   - En `Game/` (`Projectile.cs`, `CombatFx.Skills.cs`, `CasterOrb.cs`, `ArenaPlayer.cs`, `ArenaEnemy.cs`), los proyectiles mágicos sin elemento (`Element.None`) de un foco de Sanador o duelista/compañero `Healer` se tiñen de verde clarito (`CombatFx.HealTint`).
   - *Ventaja:* respeta el diseño actual donde el daño de combate del jugador depende del arma equipada y evita tocar balance de curación o resistencias elementales.
2. **Descartado — Penalización por clase en el jugador:**
   - Aplicar el multiplicador reducido por `AdventurerClass.Healer` sin importar qué arma empuñe rompería la regla del juego de que `CombatRules` escala por arma y equipo.

## Lo que queda abierto al constructor
- Ajustar la lista de pruebas en `Core` (`SkillTests`, `CombatTests`, `ClassChoiceTests`) y `PlayMode` (`ArenaTests`) para cubrir: compañero Sanador disparando básicos sin maná o con *Chispa de Alba* en cooldown, daño base menor frente a Mago/Brujo, arma inicial Cetro en cristal/llegadas, y color verde clarito del proyectil sin alterar `Element.None` en reglas puras.
- Anotar el cambio de decisión en `docs/DECISIONES.md` y reflejarlo en `docs/DISENO.md` al cerrar.
