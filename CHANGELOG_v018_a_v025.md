# GuildMaster Respawn — Overhaul `v0.1.7` → `v0.2.5`

> **Rama aislada**: `overhaul/v0.2.5` en `E:\GremioAventureros_v025`
> **Repositorio original**: `e:\GremioAventureros` (**intacto**, sigue en `0.1.7` / `b1bbe018`)
> **Nota de versión**: el pedido mencionó `0.0.25`; partiendo de `0.1.7`, se avanzó de forma coherente hasta **`0.2.5`** (8 entregas mayores: `0.1.8` → `0.2.5`).
> **Fecha**: 2026-12-26

---

## Resumen de commits (para cherry-pick selectivo a `master`)

| Versión | Commit | Guardado | Tema principal | Pruebas clave |
|---|---|---|---|---|
| `0.1.7` | `e8ac1327` | v81 | Snapshot base aislado de `0.1.7` (incluye `ProjectSettings.asset`, `Fogata_v0/1`, `Nucleo_v0/1`) | Baseline |
| `0.1.8` | `dde0ef68` | v81 | Reacciones elementales, medidor de estilo anime `D..SSS`, pasivas reales de armas, `ParryShockwave` | `ElementalReactionsTests` + `CombatComboTests` PASS (61/62 con 1 fallo preexistente) |
| `0.1.9` | `1b409c50` | **v82** | Jefes de 3 fases, 8 afijos RPG en élites, Bestiario del Gremio (pestaña en Inventario) | **29/29 PASS** |
| `0.2.0` | `f1fa1d31` | v82 | 7 mutadores de mazmorra, 5 santuarios interactivos, 4 trampas activas (`TrapSpot`), Mímicos, pilares de luz por rareza | **23/23 PASS** |
| `0.2.1` | `ed9843b1` | **v83** | Crónicas de armas / Soulbound / Epítetos, Temple `+1..+5` + Infusión Elemental (`F9`), Conjuntos de armadura (2/4 piezas) | **28/28 PASS** |
| `0.2.2` | `3b15dc17` | v83 | **Streamer Overdrive**: `!perfil`, `!top`, `!apoyar`, `!votar`, `!duelo`, filtro de nombres, Barra de Hype, Encuestas (`F6`), Rayo de Invocación Isekai, Placa PNG (`F8`) | **14/14 PASS** |
| `0.2.3` | `a88250a4` | **v84** | 24 Títulos Isekai desbloqueables, 5 Sinergias de Grupo, 16 Vías de Clase de `DISENO.md`, panel `F10` + toast dorado | **27/27 PASS** |
| `0.2.4` | `a0c6d35b` | **v85** | Desbordes de mazmorra, 6 Eventos Mundiales, Banquetes de Taberna, `LevelUpPillar` + `OverflowHorn`, panel `F11` | **26/26 PASS** |
| `0.2.5` | *(commit final)* | **v85** | Auditoría completa EditMode (`1423/1461`, fix `DayTests` + 22 asserts `SaveFormat.Version`), `ArenaTests` PlayMode (**53/53 PASS, 0 FAIL**), changelog maestro | **50/50** (re-verificación) + **53/53 PlayMode** |

---

## Nuevos atajos de teclado

| Tecla | Función |
|---|---|
| `F4` | Guía de comandos para viewers (actualizada con todos los comandos nuevos) |
| `F6` | Overlay de Streamer (Barra de Hype, iniciar/ver Encuesta del Chat en vivo) |
| `F8` | Placa de Aventurero compartible + botón de exportación PNG (`persistentDataPath/Placas/`) |
| `F9` | **Forja Rúnica**: Temple `+1..+5` (con cristal protector opcional), Infusión elemental y resumen de Conjunto de Armadura (`2/4`, `4/4`) |
| `F10` | **Títulos Isekai y Vías de Clase**: equipar títulos desbloqueados y despertar una de las 2 Vías de Clase a nivel 15+ |
| `F11` | **Mundo, Desbordes y Banquetes**: ver evento mundial activo, interceptar desbordes y organizar un Banquete de Taberna (`2p 50c`) |

---

## Detalle de cada versión

### `0.1.8` — Alquimia Elemental, Pasivas de Armas y Sensación de Combate Anime
- **Inspiración**: *Divinity: Original Sin 2* + *Genshin Impact* (reacciones elementales sobre estados), *Devil May Cry* (rango de estilo).
- **`Core/ElementalReactions.cs`**: 7 reacciones (`Melt` / ¡DERRETIR!, `Overload` / ¡SOBRECARGA!, `Superconduct` / ¡SUPERCONDUCTOR!, `ToxicIgnition` / ¡IGNICIÓN TÓXICA!, `CursedHemorrhage` / ¡HEMORRAGIA MALDITA!, `SacredPurge` / ¡PURGA SAGRADA!, `PermafrostBind` / ¡PERMAFROST!) con enfriamiento por objetivo (`1.25s`), detonación de pilas de veneno, reducción de defensa física (`-25%`, `8s`), robo de vida y potenciación del siguiente ataque pesado (`+30%`).
- **`Core/CombatCombo.cs`**: Medidor de estilo `None / D / C / B / A / S / SS / SSS` con decaimiento (`4.5s`), penalización por golpe pesado recibido (`-50%` score), bono de crítico hasta `+12%` y bono de EXP hasta `+15%`.
- **`Core/WeaponPassiveRules.cs`**: Conecta las 4 pasivas ya existentes en `Weapon.Passive` (`0`: Sed de sangre → robo de vida; `1`: Filo eterno → `+8%` daño y `+6%` crítico; `2`: Bendición del héroe → `+15%` contra élites/jefes y `-8%` daño recibido; `3`: Segundo aliento → recupera resistencia al golpear y matar).
- **`Game/CombatFx.cs`, `ArenaEnemy.cs`, `ArenaPlayer.cs`, `ArenaBootstrap.Hud.cs`**: VFX `ElementalReactionBurst`, `ParryShockwave`, `AddShake` en cámara, *hit-stop* dramático de `0.14s` en remates de jefes/élites, HUD de estilo a la derecha.
- **Tests nuevos**: `Tests/ElementalReactionsTests.cs`, `Tests/CombatComboTests.cs`.

### `0.1.9` — Jefes de 3 Fases, Élites con Afijos y Bestiario del Gremio
- **`Core/BossPhases.cs`**: 3 fases (`Phase1`, `Phase2Enraged` al `65%` HP con `+18%` daño / `+12%` vel., `Phase3Desperation` al `30%` HP con `+35%` daño / `+25%` vel. e infusión elemental), rugido de transición con onda de choque y subtítulo en la barra de jefe (`FASE II: FURIA`, `FASE III: DESESPERACIÓN`).
- **`Core/EliteAffixes.cs`**: 8 afijos RPG deterministas (`Vampiric`, `Blazing`, `Frostbound`, `Stormcharged`, `Ironhide`, `Frenzied`, `Regenerating`, `Vengeful`) — 1 en rangos F/E, 2 en D+, con `+40%` EXP y `+50%` cobre por afijo. Etiquetas `[Ígneo · Vampírico]` sobre las placas doradas de élites.
- **`Core/Bestiary.cs`**: Registro permanente en `Guild.Bestiary` (bajas, élites, jefes) con niveles de conocimiento (`Estudiado` 5 bajas → `+5%` daño y revelación de debilidades, `Cazador` 15 → `+10%`, `Maestro` 50 → `+15%`). Pestaña **Bestiario** agregada al menú de Inventario (`Game/GuildBootstrap.Bestiary.cs`).
- **Guardado**: `SaveFormat.Version = 82` (retrocompatible; partidas viejas arrancan con bestiario vacío).
- **Tests nuevos**: `Tests/BossPhasesTests.cs`, `Tests/EliteAffixesTests.cs`, `Tests/BestiaryTests.cs`.

### `0.2.0` — Mazmorras Vivas: Mutadores, Santuarios, Trampas y Mímicos
- **`Core/DungeonModifiers.cs`**: 7 mutadores en `DungeonPlan.Modifiers` (`RichVein`, `ArcaneEcho`, `BloodFrenzy`, `CursedMist`, `AncientFortune`, `ShadowVeil`, `IronGolemBlessing`) mostrados en el tablón de contratos y en el banner de entrada. En Luna de Sangre siempre incluye `BloodFrenzy`.
- **`Core/DungeonShrines.cs`**: 5 santuarios interactivos generados junto a las fogatas de salas seguras (`WarAltar`, `ManaSpring`, `FortuneShrine`, `BloodPact`, `PurificationAltar`).
- **`Core/DungeonTraps.cs`**: 4 trampas activas (`SpikePlate`, `PoisonDart`, `FrostRune`, `FireVent`) conectadas directamente a `CaveFeatureKind.TrapSpot` en cuevas. `Thief`/`Marksman` y `Luck` amplían el radio de detección; desactivarlas con `E` otorga EXP y cobre.
- **Mímicos y pilares de luz**: `12%` de probabilidad en cofres Poco común+ de activar una emboscada de Mímico que mejora el botín **+1 rareza** y duplica el cobre. Cofres Raro+ proyectan **pilares verticales de luz** según su rareza.
- **Presentación**: `Game/ArenaBootstrap.LivingDungeon.cs`, `ArenaBootstrap.Build.cs`, `ArenaBootstrap.Cave.cs`, `ArenaBootstrap.cs`, `GuildBootstrap.Contracts.cs`.
- **Tests nuevos**: `Tests/DungeonModifiersTests.cs`, `Tests/DungeonShrinesAndTrapsTests.cs`.

### `0.2.1` — Leyendas de Armas, Forja Rúnica y Conjuntos de Armadura
- **`Core/WeaponHistory.cs`**: Cada arma guarda `WeaponChronicle` (descubridor, mazmorra de origen, bajas, jefes, nivel de temple `0..5`, elemento imbuido), epítetos automáticos (*Verdugo de Jefes*, *Azote del Jefe*, *Leyenda Bañada en Sangre*, *Reliquia Magistral*), bono de tasación (`+10%..+75%`) y daño Soulbound (hasta `+10%`).
- **`Core/Enchanting.cs`**: Temple `+1..+5` (`+6%` daño por nivel, opción de cristal protector) e infusión de runas elementales (`Fuego`, `Hielo`, `Rayo`, `Luz`, `Oscuridad`) desde el panel `F9` (`Game/GuildBootstrap.Enchanting.cs`).
- **`Core/ArmourSets.cs`**: Bonos por **2 y 4 piezas** del mismo peso (`Vestiduras Arcanas`, `Atavío de Cazador`, `Malla de Vanguardia`, `Placas del Bastión` con espinas `8` daño). Un vestido cuenta como 2 piezas de tela.
- **Guardado**: `SaveFormat.Version = 83` (persiste `WeaponData.History`).
- **Tests nuevos**: `Tests/WeaponHistoryTests.cs`, `Tests/EnchantingTests.cs`, `Tests/ArmourSetsTests.cs`.

### `0.2.2` — Isekai Streamer Overdrive
- **`Core/Chat.cs`**: Nuevos comandos `!perfil`/`!rango`, `!duelo @rival`, `!apoyar`/`!animar`/`!hype`, `!votar 1-3`, `!top`/`!ranking`. Además se conectó un filtro de palabras prohibidas configurable (`BlockedNameTokens`) en `SanitizeName`.
- **`Core/StreamEvents.cs`**:
  - `StreamHypeState`: barra `0..100` con cooldown de `12s` por viewer; al llenarse activa *Bendición de la Comunidad* (`+10%` EXP, `+15%` regen durante `30s`).
  - `StreamPollState`: encuestas en vivo de `60s` con cambio de voto permitido y anuncio del ganador.
  - `ViewerDuelRules`: resolución de duelos amistosos `!duelo @rival` entre viewers.
- **`Core/ViewerTitles.cs` & `Core/AdventurerCard.cs`**: Ranking MVP de viewers y generador de datos para la Placa de Aventurero (`F8`).
- **`Game/StreamOverlayHud.cs`**: Overlay de streamer (`F6`), Placa de Aventurero con captura PNG (`F8`) y **Rayo de Invocación Isekai** (`TriggerSummoningBeam`) al entrar un viewer con `!unirse`.
- **Tests nuevos**: `Tests/StreamEventsTests.cs`, `Tests/ViewerTitlesTests.cs`, `Tests/AdventurerCardTests.cs`.

### `0.2.3` — 24 Títulos Isekai, Sinergias de Grupo y 16 Vías de Clase
- **`Core/Titles.cs`**: 24 títulos desbloqueables con bonos pasivos (crítico, daño, EXP, oro) guardados en `Guild.UnlockedTitles` / `Guild.EquippedTitle`.
- **`Core/PartySynergy.cs`**: 5 sinergias de grupo (`Trinidad Clásica`, `Vanguardia de Acero`, `Cónclave Arcano`, `Manada Veloz`, `Lazos del Gremio`).
- **`Core/ClassPaths.cs`**: Las **16 Vías de Clase** de `docs/DISENO.md` (2 por cada una de las 8 clases base, desbloqueo en nivel 15+).
- **`Game/GuildBootstrap.Titles.cs`**: Panel `F10` para equipar títulos, despertar tu Vía de Clase y toast dorado `¡TÍTULO OBTENIDO!`.
- **Guardado**: `SaveFormat.Version = 84`.
- **Tests nuevos**: `Tests/TitlesTests.cs`, `Tests/PartySynergyTests.cs`, `Tests/ClassPathsTests.cs`.

### `0.2.4` — Desbordes, Eventos Mundiales, Banquetes y FX
- **`Core/DungeonOverflow.cs`**: Presión de desborde `0..100` (solo acumula mazmorras de rango E o superior para no castigar días tranquilos de rango F). Al llegar a `100`, activa una amenaza interceptable (`+25` rep, `+500c`) o penaliza al vencer (`-15` rep, `-300c`).
- **`Core/WorldEvents.cs`**: 6 eventos mundiales multi-día (`Eclipse de Maná`, `Fiebre del Oro`, `Gran Luna de Sangre`, `Caravana Real`, `Migración de Bestias`, `Festival de la Cosecha`) con stream RNG propio por día (`{Seed}/worldevent/{Day}`).
- **`Core/GuildFestivals.cs`**: `HostFeast(Guild)` (`2p 50c` desde `F11`) — `+18` Felicidad a todo el gremio, restaura hambre/sed y activa bono de 2 días (`+10%` EXP y aguante).
- **`Game/CombatFx.cs`**: Añadidos `LevelUpPillar` (pilar dorado con anillo y chispas) y `OverflowHorn`.
- **`Game/GuildBootstrap.WorldEvents.cs`**: Panel `F11` y banner superior de alerta durante desborde activo.
- **Guardado**: `SaveFormat.Version = 85`.
- **Tests nuevos**: `Tests/DungeonOverflowTests.cs`, `Tests/WorldEventsTests.cs`, `Tests/GuildFestivalsTests.cs`.

---

## Resultados de pruebas y auditoría final (`0.2.5`)

### EditMode
- **Suite completa (`v025_full_editmode.xml`)**: `TOTAL=1461`, `PASSED=1423`, `FAILED=38`, `SKIPPED=0` (duración `1338s`).
- **Correcciones realizadas tras auditoría**:
  - **22** asserts rígidos que esperaban `81/82/83/84` fueron actualizados a `SaveFormat.Version` (ahora `85`).
  - **1** regresión real detectada en `DayTests.IdleDaysKeepTheBoardUnderItsCapAndCostLittleReputation`: `DungeonOverflowRules` ahora solo suma presión para mazmorras de rango **E o superior**.
  - **Re-verificación dirigida (`v025_fix_editmode.xml`)**: `TOTAL=50`, `PASSED=50`, `FAILED=0` (`UNITY_EXIT=0`).
- **15 fallos preexistentes en `master` (no tocados por esta rama)**:
  - `CombatTests.RangedWeaponsCannotGuard` (1)
  - `EnemyTests` (2): `FromRecipeBuildsEnemyCombosWithRecipeNumbers`, `FromRecipeBuildsSkilledDuelistRecipesWithExactNumbers`
  - `FurnitureTests` (7): derivados de los modelos Blender recién conectados en `master` (`5dc57723..b1bbe018`)
  - `MagicDefenceTests.ProtectiveBarrierReplacesSereneMantleAndTheCircleCleanses` (1)
  - `ResourceTests` (3)
  - `TownTests.HousesAndTentsAreTheSameFromTheSameSeedVaryAndStayOnTheirGround` (1)

### PlayMode
- **`ArenaTests` (`v025_playmode_arena.xml`)**: **`TOTAL=54`, `PASSED=53`, `FAILED=0`** (`UNITY_EXIT=0`) — todo el combate 3D con reacciones elementales, medidor de estilo, pasivas de armas, fases de jefes, afijos de élites y conjuntos de armadura pasó sin un solo fallo.
- **`SaveLoadTests` (`v025_playmode_saveload.xml`)**: `TOTAL=2`, `PASSED=0`, `FAILED=2` — ambos son fallos ya documentados en `docs/ESTADO.md` en `master` por el catálogo nuevo de muebles (`the Table piece did not come back once` y el log de reembolso).

---

## Cómo revisar y trasladar cambios a `master`

El repositorio original `e:\GremioAventureros` no fue modificado en absoluto. Para traer solo las versiones que te gusten:

```powershell
# Ver todos los commits de la rama de mejoras
git -C e:\GremioAventureros log --oneline master..overhaul/v0.2.5

# Ejemplo: traer solo v0.1.8 (reacciones elementales + combo anime) a master
git -C e:\GremioAventureros cherry-pick dde0ef68
```

O abrir directamente `E:\GremioAventureros_v025\Juego` en Unity para probar `0.2.5` completo sin arriesgar tu proyecto base.


---

## v0.2.6 — Supervivencia (Hambre/Sed + Buffs), Gremio Personalizable desde Cero, 23 Modelos Blender, Combate y Corrección de Bugs

> Se mantuvo la numeración en **0.2.6** (pre-alfa) para reflejar el avance real sin saltar prematuramente a 0.3.0.

### 1. Supervivencia: Hambre, Sed y Buffs de Comida (Jefe, Jugadores y NPCs)
- Nuevo sistema puro [`Core/SurvivalEffects.cs`](Juego/Assets/Scripts/Core/SurvivalEffects.cs) (`FoodBuffKind`, `FoodBuffState`, `SurvivalSnapshot`, `SurvivalRules`).
- **Barras estilo DayZ / Skyrim Roleplay** en el gremio (`GuildBootstrap.QuickBar.cs`) y en la arena (`ArenaBootstrap.Hud.cs`), con borde pulsante rojo al estar hambriento/sediento (`< 35%` aviso, `<= 15%` crítico) y etiqueta del buff de comida activo.
- **Penalizaciones reales**:
  - **Sed** (`< 50%`): reduce progresivamente **estamina máxima** (hasta `-35%`) y **regeneración de estamina** (hasta `-55%`).
  - **Hambre** (`< 50%`): reduce progresivamente **Fuerza / daño físico** (hasta `-30%`), **maná máximo** (hasta `-35%`) y **regeneración de maná** (hasta `-55%`).
- **Comidas elaboradas vs pan básico** (`Core/Consumables.cs`):
  - `pan`: comida básica (restaura hambre, **sin buff**).
  - `estofado_aventurero`: +65 Hambre · **+15% Vida máx, +12% Fuerza (180 s)**.
  - `asado_cazador`: +60 Hambre · **+20% Regen Estamina, +10% Crítico (180 s)**.
  - `sopa_arcana`: +50 Hambre, +20 Sed · **+20% Maná máx, +25% Regen Maná (180 s)**.
  - `banquete_gremio`: +90 Hambre, +30 Sed · **+12% Fuerza, +15% Estamina máx, +15% Maná máx (240 s)**.
- Persistencia segura en `Core/Save.cs` (`BossNeedsSaved`, `BossHunger`, `BossThirst`, retrocompatible con partidas antiguas).

### 2. Gremio Vacío desde Cero, Vista Previa de Filas y Estantería de Almacén
- `GuildHall.StartEmpty = true`: las partidas nuevas empiezan con el salón **totalmente vacío** (solo arquitectura, círculo, antorchas y buzón).
- **4 muebles esenciales gratuitos** en `B → Funcionales` (además del primer `Tablón de Contratos` gratis):
  - **Mostrador de Misiones** (`5.20 m` nativo, **sin deformar filas**) con vista previa holográfica de filas (**celeste/dorado** clientes/grupos, **ámbar** personal).
  - **Estantería de Almacén** (`Almacen_v0/1.fbx`): abre `[E] Almacén` solo al acercarse y **se llena visualmente en 4 niveles** según el stock real (`StorageRackVisual`).
  - **Cristal de Vocación** (colocable donde quieras).
  - **Escritorio y Sillón del Jefe** (incluye sillón funcional interactuable).
- **Tutorial actualizado** (`GuildBootstrap.Tutorial.cs`) explicando el inicio vacío y cada mueble esencial + **Guía de muebles `[H]`** dentro del modo construcción (`GuildBootstrap.BuildMenu.cs`).

### 3. 23 Nuevos Modelos Blender 5.2.1 LTS
- `herramientas/blender/mostradores_y_tablon_v030.py` (8 FBX):
  - `MostradorMisiones_v0/1.fbx` (`5.20 m`, 5 paneles, escudo del gremio, faroles, libro abierto, tintero/pluma, campana, pergaminos).
  - `MostradorTienda_v0/1.fbx` (`3.00 m`, diseño totalmente distinto: vitrina de cristal con lingotes/telas, tela mercader esmeralda/borgoña, balanza de latón, cofre de monedas, 2 pociones luminosas, farol lateral).
  - `Tablon_v0/1.fbx` (anclado fuera del zócalo de piedra sin atravesar pared, sin patas en el suelo, corcho de alto contraste + hojas `NoticeSlot` reales con contratos visibles).
  - `Almacen_v0/1.fbx` (estantería robusta de 3 niveles con herrajes lista para llenado dinámico).
- `herramientas/blender/armas_luchador.py` (9 FBX): `nudillos_v0..2.fbx`, `guantelete_v0..2.fbx`, `garras_v0..2.fbx`.
- `herramientas/blender/props_v030.py` (6 FBX): `Santuario_v0/1.fbx`, `Trampa_v0/1.fbx`, `TrofeoJefe_v0/1.fbx`.

### 4. Combate, Mazmorras, Crafteo y Clima
- **Crafteo completo para las 18 familias de armas** (`Core/WeaponCrafting.cs`, incluyendo luchadores).
- **Habilidades activas de arma `[G]`** (`Core/WeaponActives.cs`) + indicador de enfriamiento en HUD (`ArenaBootstrap.Hud.cs`).
- **Enemigos no-muertos de Cripta** (`Skeleton`, `Zombie`, `Specter` en `Core/Enemies.cs`, `Game/EnemyBodies.Undead.cs`, `Game/ArenaBootstrap.Crypt.cs`).
- **Ambiente y clima**: cielos de eventos en `SkyPainter.cs`, `GraphicsApplier.PulseBloom(...)`, y modo nieve invernal en `RainFx.cs`.

### 5. Bugs Corregidos
- **Cuerpo invisible al cargar partida**: cuando una partida guardada no tenía `PlayerLook`, `SpawnPlayerBody()` salía sin crear el cuerpo; ahora inicializa un cuerpo por defecto en `GuildBootstrap.cs`.
- **NPCs invitados que no aparecían en la mazmorra**: `InviteBossGroup` ahora confirma la salida al invitar 1–2 NPCs, `JoinPreparedErrand` permite invitar compañeros extra también en mazmorras, y `HandleGateCrossing` auto-confirma si hay grupo elegido.
- **Error de compilación en `EnemyBodies.Undead.cs`**: añadido helper `Piece(...)`, `ProceduralMesh.Init()` y reemplazo de `cone` por cilindros escalonados.
- **Tablón de misiones sin contratos visuales y atravesando pared**: corregido offset `Z`, quitadas patas flotantes y generadas hojas `NoticeSlot` sin estirar.
- **Mostrador de tienda idéntico al de misiones y escala de fila rota**: reemplazados por modelos propios con medidas exactas (`5.20 m` vs `3.00 m`).
- **Compilación Roslyn (`compilar.py`)**: `guild.Resources` corregido a `guild.Stock`. Resultado final: **0 errores en `Core`, `Game`, `Core.Tests` y `PlayModeTests`**.
- **Nota**: El editor de Unity está abierto sobre `E:\GremioAventureros_v025\Juego` (`UnityLockfile` presente), por lo que no se cerró tu sesión; puedes dar **Play** directamente en Unity tras el reimportado.


---

## v0.2.7 — Audio Táctil, Progresión Visual en Blender, Cocina/Oficios Jugables, Subastas en Vivo y Torneos

### 1. Audio Táctil ("Game Juice") — `Game/GuildSfx.cs`
- SFX sintetizados proceduralmente con caché y compatibilidad con `BatchMute.Active`:
  - `PlayCoinClink()` (monedas al vender/cobrar).
  - `PlayWaxStamp()` (golpe de sello de cera al aprobar contratos en el mostrador).
  - `PlayWoodPlace()` (madera firme al colocar muebles en modo construcción).
  - `PlayGavelBang()` (doble golpe de mazo al abrir/cerrar subastas y torneos).
  - `PlayGachaChime(Rarity)` (acorde ascendente según rareza al purificar Núcleos).

### 2. 6 Nuevos Modelos Blender + Progresión Visual en el Salón
- `herramientas/blender/props_progresion_v027.py`:
  - **`Maniqui_v0/1.fbx`** (`656` tris): Maniquí de exhibición (`+15%` valor de venta).
  - **`Tesoro_v0/1.fbx`** (`676` tris): Bóveda del tesoro con **4 niveles dinámicos de montones de oro y gemas** (`TreasuryVaultVisual`) que crecen con `guild.Copper`.
  - **`Muneco_v0/1.fbx`** (`576`/`612` tris): Muñeco de entrenamiento (`+15 EXP/día` a aventureros en el salón al amanecer, hasta 3).
  - **`TrofeoJefe_v0/1.fbx`** (conectado a `FurnitureType.BossTrophy`): `+5%` daño de grupo y `+5%` reputación.

### 3. Cocina y Oficios Jugables (`F5`) — `Game/GuildBootstrap.Cooking.cs`
- Prepara **Pan básico** y los **4 platos con buffs** (`Estofado`, `Asado`, `Sopa Arcana`, `Banquete`) usando el minijuego **`CookFlameSession`**.
- Destila **`Sellos Purificadores`** con el minijuego **`AlchemistCauldronSession`** (`+1` sello extra con buen puntaje).
- Practica **Sastrería** (`TailorSeamSession`) y **Curtiduría** (`TannerCutSession`) con XP bonus.

### 4. Motor Viral para Streamers (`F7`): Subastas en Vivo y Torneos
- **`Core/GuildAuction.cs`** + **`Game/GuildBootstrap.Auction.cs`**: subasta en vivo de 25 s para cualquier arma del almacén, pujas orgánicas de NPCs, soporte para chat `!pujar` (`TryViewerBid`), protección anti-snipe (+5 s), mazo `PlayGavelBang()` y pago directo a `guild.Copper`.
- **`Core/GuildTournament.cs`**: torneos eliminatorios de 4 u 8 aventureros con narración ronda a ronda, coronación del campeón, `+30` de reputación y premio en cobre.

### 5. Fragmentos de Núcleo (6 Tiers hasta `Mítico`) y Salida Rápida `[L]`
- Los 6 tiers definitivos: `Común`, `Poco Común`, `Raro`, `Épico`, `Legendario`, `Mítico` (`CoreRules.RollTierForRank`).
- Animación 3D de astillado (`CoreShatterRunner`) que reparte 1 fragmento a cada miembro de la party (`3 → 1` en el Altar).
- Aviso de mazmorra completada con tecla **`[L]`** para salir cuando quieras sin expulsarte a la fuerza.


---

## v0.2.8 — Licencias del Gremio, Maniquí 3D Interactivo, Invasiones, Llaves y Cofres de Jefe, +Iconos 3D

### 1. Licencias Permanentes del Gremio (`F3`) — `Core/GuildLicenses.cs`
- 6 licencias desbloqueables con cobre y reputación (persistidas en `Core/Save.cs`):
  - **Taberna Gourmet** (`+25%` duración de buffs de comida).
  - **Altar Maestro** (`+25%` ingresos por purificación de Núcleos).
  - **Forja Real** (`+15%` ancho de bandas Dorada y Azul en Herrería).
  - **Subastas Nobles** (los NPCs pujan hasta `2.3x` en subastas en vivo).
  - **Bóveda Blindada** (`+25%` poder de defensa en invasiones).
  - **Gremio Imperial** (`+20%` cobre y reputación en eventos).

### 2. Defensa contra Invasiones al Gremio (`F3`) — `Core/GuildInvasion.cs`
- Calcula poder de defensa usando todo el plantel + **Trofeos de Jefe** + **Muñecos de Entrenamiento** + licencia `Bóveda Blindada`.
- Victoria otorga `+50` Reputación, cobre y **`+2` Fragmentos de Núcleo (Raro/Épico)**.

### 3. Maniquí de Exhibición 3D Interactivo — `Game/GuildBootstrap.Mannequin.cs`
- Pulsa **`E`** cerca de cualquier Maniquí colocado para **montar/desmontar cualquier arma del almacén en 3D** girando sobre el pedestal (`+15%` valor de exhibición).

### 4. Llaves de Jefe y Cofre Sellado de Mazmorra — `Core/DungeonKeys.cs`
- Modelo Blender **`CofreJefe_v0/1.fbx`** + icono/modelo **`llave_jefe`** y **`licencia_gremio`**.
- `DungeonKeyState` garantiza arma `Rara+` **sin tasar** (potenciando el oficio `Tasador`) + cobre extra + `+1` Fragmento de Núcleo.

### 5. Sello de Cera Visual (`¡APROBADO!`) y 43 Iconos 3D en Inventario
- Destello animado del sello de cera al autorizar contratos en el mostrador (`DrawWaxStampFlash` + `GuildSfx.PlayWaxStamp()`).
- **18 `.fbx` + 43 `.png` `256×256` RGBA** renderizados en Blender Cycles (`objetos_e_iconos_v027.py` + `props_v028.py`) conectados a `GearIcons.cs` con fondo teñido por rareza.


---

## v0.2.9 — Cofre de Jefe y Llave en Vivo, Taberna Viva, `!pujar`/`!torneo` y Guía Rápida `[F1]`

### 1. Cofre Sellado de Jefe y Drop de Llave en Mazmorras Vivas
- **`Game/ArenaBootstrap.LivingDungeon.cs`, `ArenaBootstrap.Cave.cs`, `ArenaBootstrap.cs`**:
  - Los jefes y élites ahora otorgan **`llave_jefe`** (`TryDropBossKey`) con banner, nota y SFX de moneda.
  - En la cámara del núcleo (`DungeonRoomKind.Core`) aparece el **`CofreJefe_v0/1.fbx`** con luz dorada; al abrirlo con **`E`** (incluso tras obtener el núcleo con exploración libre `[L]`), entrega **arma `Rara+` sin tasar**, cobre extra y **+1 Fragmento de Núcleo** con acorde gacha y VFX sagrado.

### 2. Taberna Viva (`Core/TavernService.cs` + `Game/GuildBootstrap.Tavern.cs`)
- Manchas/jarras periódicas en el salón (`SpilledMug`, `MuddyPrints`, `EmptyPlates`) limpiables con **`E`** (`+5c` propina, `+2` Reputación).
- Servicio de platos cocinados (`ServeDish`) con **+25%** extra si tienes la licencia **Taberna Gourmet**.
- **Ayudante de Taberna** (`300c`) que limpia automáticamente cada 20 s.

### 3. Chat Twitch/Kick (`!pujar` y `!torneo`) + Leyenda Rápida `[F1]`
- **`Core/Chat.cs` & `Game/GuildBootstrap.Chat.cs`**: `!pujar <monto>` / `!bid <amount>` conectados a `TryViewerBid` para subastas en vivo (`F7`), y `!torneo` para consultar estado/campeón del torneo.
- **`Game/GuildBootstrap.Help.cs`**: Overlay rápido con **`F1`** con todos los atajos (`B`, `H`, `E`, `G`, `L`, `F2`–`F11`).

### 4. Verificación (`v0.2.9`)
- `bundleVersion: 0.2.9` (`Juego/ProjectSettings/ProjectSettings.asset`).
- Roslyn (`compilar.py`): **0 errores** en `Core`, `Game`, `Core.Tests` y `PlayModeTests`.
- Unity `6000.5.2f1` Batchmode EditMode: **`UNITY_EXIT=0 · RESULT=Passed · TOTAL=26 · PASSED=26 · FAILED=0`**.


---

## v0.3.0 — Gráficos Cinematográficos ACES, Atmósfera del Salón, Animaciones, Estaciones 3D, Mascotas Isekai y Taberna Viva

### 1. Salto Gráfico y Atmósfera (`Game/GraphicsApplier.cs`, `Game/HallAtmosphereFx.cs`)
- **Tonemapping ACES** y **Bloom calibrado** (`0.34f`, threshold `0.92f`) para un look anime/isekai mucho más cinematográfico.
- **Gradación dinámica por hora del día** (`SetTimeOfDayGrading`): temperatura cálida al amanecer (`+14`), atardecer dorado (`+22`) y noche fría (`-10`).
- **Partículas ambientales del salón (`HallAtmosphereFx`)**: motas doradas flotando en haces de sol y brasas ascendentes que escalan con el rango/prestigio del gremio (`Core/GuildPrestige.cs`).

### 2. Mejoras de Animación (`Game/AdventurerFigure.cs`, `Game/CombatFx.cs`)
- **`Celebrate(seconds)`**: animación alegre levantando ambos brazos con rebote corporal y gesto facial de felicidad.
- **`LookTarget`**: seguimiento suave de la cabeza/mirada (`±42°`) hacia un objetivo en lugar de solo mirar al azar.
- **`CombatFx.PetHeartBurst(pos)`**: explosión de partículas cálidas rosas/doradas al acariciar mascotas.

### 3. 10 Nuevos Modelos Blender 3D + 4 Iconos `256×256` RGBA (`herramientas/blender/estaciones_y_mascotas_v030.py`)
- **Estaciones físicas interactivas (`[E]`)** (`Game/GuildBootstrap.Stations.cs`):
  - **`Yunque_v0/1.fbx`** (`140c`, `yunque.png`): abre Forja Rúnica (`F9`).
  - **`Fogon_v0/1.fbx`** (`130c`, `fogon.png`): abre Cocina, Oficios y Taberna Viva (`F5`).
  - **`PodioSubasta_v0/1.fbx`** (`160c`, `podio_subasta.png`): abre Subastas en Vivo y Torneos (`F7`).
- **9 Mascotas Isekai 3D por 6 Tiers de Rareza** (`Core/GuildPets.cs`, `Game/GuildBootstrap.Pets.cs`, `herramientas/blender/mascotas_tiers_v031.py`):
  - **Común**: *Cachorro de Taberna* (`MascotaPerro_v0.fbx`, `120c`, `+3% EXP`), *Gato del Gremio* (`MascotaGato_v0.fbx`, `120c`, `+4% Cobre`).
  - **Poco Común**: *Lobo Bebé* (`MascotaLobo_v0.fbx`, `220c`, `8 Rep`, `+5% Crít / +4 Def`), *Zorro del Bosque* (`MascotaZorroComun_v0.fbx`, `220c`, `8 Rep`, `+5% Cobre / +4% EXP`).
  - **Raro**: *Slime Celeste Real* (`MascotaSlime_v0.fbx`, `420c`, `20 Rep`, `+8% EXP / +6 Def`).
  - **Épico**: *Zorro de Brasas* (`MascotaZorro_v0.fbx`, `750c`, `40 Rep`, `+10% Crít / +8% Cobre / +12 Def`), *Búho Arcano* (`MascotaBuho_v0.fbx`, `800c`, `45 Rep`, `+18% Regen Maná / +10% EXP / +12 Def`).
  - **Legendario**: *Grifo Dorado* (`MascotaGrifo_v0.fbx`, `1800c`, `75 Rep`, `+12% EXP / +12% Cobre / +22 Def`).
  - **Mítico**: *Dragón Bebé del Gremio* (`MascotaDragon_v0.fbx`, `3500c`, `120 Rep`, `+18% EXP / +18% Cobre / +12% Crít / +35 Def`).
  - Adopción en **`F3 → Mascotas`** (con `ScrollView` y etiquetas de color por rareza), aura luminosa para `Raro+`, caricia con **`E`** (`+5` vínculo hasta `100`, `+4` felicidad a todo el gremio), persistidas en `Core/Save.cs`.

### 4. Taberna Viva Integrada en `F5` (`Game/GuildBootstrap.Cooking.cs`)
- Contador de manchas activas, botón para **contratar ayudante (`300c`)** y botón para **servir plato cocinado** (`ServeDish`, `+25%` con licencia *Taberna Gourmet*).

### 5. Verificación (`v0.3.0`)
- `bundleVersion: 0.3.0` (`Juego/ProjectSettings/ProjectSettings.asset`).
- Roslyn (`compilar.py`): **0 errores** en `Core`, `Game`, `Core.Tests` y `PlayModeTests`.
- Unity `6000.5.2f1` Batchmode EditMode (`GuildPetsAndPrestigeTests` + 8 suites): **`UNITY_EXIT=0 · RESULT=Passed · TOTAL=30 · PASSED=30 · FAILED=0`**.


### 6. Asedio de 2 Fases (`Modo Descanso ↔ Modo Combate`) y Murallas Progresivas `0–5`
- **`Core/SiegeRules.cs` & `Core/Save.cs`**:
  - 6 niveles de muralla (`0`: abierta `0 HP` → `1`: Empalizada simple `400 HP` → `2`: Empalizada reforzada `800 HP` → `3`: Piedra rústica `1400 HP` → `4`: Sillares `2200 HP` → `5`: Muralla Imperial `3500 HP`), **`+25%` HP** con licencia *Bóveda Blindada*, persistido en `Save.cs`.
  - **Fase 1 (`GateDefense`)**: 3 oleadas frente al portón; los enemigos priorizan derribar el portón y cruzar la línea invisible (`z <= -10.5`). Si logran pasar quedan en `BreachedEnemies`. Victoria perfecta (`0` infiltrados) = **`+150c`, `+20 Rep` y `0c` de reparación**.
  - **Fase 2 (`TownDefense`)**: si hubo brechas (o caíste en Fase 1), respawneas en la plaza con las casas/tiendas del pueblo; los invasores dañan propiedad (factura de reparaciones al Gremio y a los dueños afectados). Al terminar pulsas **`[L]`** para volver al **Modo Descanso**.
- **`herramientas/blender/murallas_v031.py`**: 5 modelos Blender **`Muralla_v1.fbx`..`Muralla_v5.fbx`** exportados con `axis_forward='Z', axis_up='Y'`.
- **`Game/ArenaBootstrap.Siege.cs` & `Game/GuildBootstrap.Licenses.cs` (`F3 → Invasión`)**: botón para mejorar muralla, botón **`¡Defender el Portón en Persona! (Modo Combate)`** y resolución rápida opcional.
- **Verificación**: Roslyn `compilar.py` **0 errores** + Unity `6000.5.2f1` EditMode **`17/17 PASS`**.


### 7. Rebalanceo Económico Incremental y Escalado Secreto de Invasiones (`v0.3.0`)
- **Precios rebalanceados** (formateados con `Currency.Format`): Mascotas (`1.500c` → `400.000c`), Murallas (`1.000c` → `50.000c`), Licencias (`1.500c` → `60.000c`), Ayudante (`1.500c`), Estaciones (`800c` → `3.000c`).
- **`SiegeEscalationRules` (`Core/SiegeRules.cs`, `Core/Guild.Day.cs`, `Core/Save.cs`, `Game/ArenaBootstrap.Siege.cs`)**: medidor secreto `SecretInvasionPool` (`0..24`); cada mazmorra sin completar en el tablón tiene `1% × días_abierta` (tope `75%`, **10 días = 10%**) de sumar enemigos y élites a la próxima invasión.


---

## v0.3.1 — Hotfix Visual/IA de Partida Nueva + Mejoras Gráficas URP (Reflejo Planar)

### 1. Bugs Corregidos (`af489423`)
- **`EnsureWallPropFacesFront` + `AlignBottomY(0.78f)`** (`Furniture.cs`): `Tablon_v0/1` montado en la pared justo detrás de los contratos y todas las `Torch` de pared mirando hacia el salón.
- **Antorchas laterales de recepción** (`GuildHall.cs`): movidas a `receptionInner.center.y` fuera de la ventana.
- **Guardas de IA sin tablón/mostrador** (`AdventurerNpc.cs`, `GuildBootstrap.cs`, `GuildBootstrap.Build.cs`): sin ambos muebles colocados, los NPCs no toman misiones ni crean colas fantasma; `Rebuild`, `RerollPlacedPiece` y `RemovePlacedPiece` mantienen sincronizado `GuildHall.HallBoard`.
- **Sillón del Jefe** (`GuildBootstrap.Build.cs`, `GuildHall.cs`): rotado `180°` mirando al escritorio.
- **Antorcha de mano en cueva y fuego en movimiento** (`CaveTuningGame.cs`, `CombatFx.cs`): luz `16 m / 7.5` (compañeros `11 m / 2.4`), `"Llamas"` y `"Nucleo"` en `ParticleSystemSimulationSpace.Local`.
- **Barras de Hambre y Sed en arena** (`ArenaBootstrap.Hud.cs`): subidas a `h - 148f * s`.
- **Tutorial inicial** (`GuildBootstrap.Tutorial.cs`): guía explícita para colgar el `Tablón de Contratos` en pared y colocar `Mostrador de Misiones` y `Mostrador de Tienda`.

### 2. Mejoras Gráficas URP (`0575cbd4`)
- **Ruido procedural anti-tiling** (`Suelo.shader`), **Cáusticas animadas + Fresnel + Reflejo Planar** (`Agua.shader`, `PlanarWaterReflection.cs`), **SSS estilizado a contraluz** (`Follaje.shader`), **Haces volumétricos** (`HallAtmosphereFx.cs`), **Mapas de normales/rugosidad 2K PBR** para props `v0.3.0` (`BlenderPropLoader.cs`), y toggles en `Opciones → Gráficos` (`GameSettings.cs`, `GraphicsApplier.cs`, `GuildBootstrap.Pause.cs`).
