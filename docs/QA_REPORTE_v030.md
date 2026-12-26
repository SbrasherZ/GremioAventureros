# Informe Profesional de QA — *GuildMaster Respawn* `v0.3.0`

**Fecha**: 2026-12-26  
**Rama**: `overhaul/v0.2.5` (`E:\GremioAventureros_v025`)  
**Repositorio original**: `e:\GremioAventureros` (**intacto**, `0.1.7`)

---

## 1. Resumen Ejecutivo

Durante la auditoría QA de **`v0.3.0`** (revisión de capturas reales del juego, auditoría estática de código, verificación de assets Blender e implementación de nuevas suites automatizadas) se identificaron y corrigieron **6 bugs críticos/visuales de alta visibilidad** que afectaban directamente a los testers:

- **Roslyn (`compilar.py`)**: **0 errores, 0 warnings** en `AdventurersGuild.Core`, `AdventurersGuild.Game` y `AdventurersGuild.Core.Tests` (**0 errores** en `AdventurersGuild.PlayModeTests`).
- **Suites Unity EditMode ejecutadas previamente en esta sesión (`v0.3.0`)**: **`18/18 PASS, 0 FAIL`** (`SiegeAndWallsTests`, `GuildPetsAndPrestigeTests`, `TavernServiceAndKeysTests`, `LicensesInvasionAndKeysTests`).
- **Suites nuevas listas para correr**:
  - [`QaStress30DayBossRunTests.cs`](../Juego/Assets/Tests/QaStress30DayBossRunTests.cs): simulación acelerada de **30 días** como Jefe de Gremio (hambre/sed, cocina, taberna viva, mascotas por 6 tiers, subastas, torneos, murallas, asedio de 2 fases, `SecretInvasionPool`, guardados cada 5 días) + chequeo de integridad de **40 `.fbx` Blender** y **6 `.png` iconos**.
  - [`QaVisualAuditTests.cs`](../Juego/Assets/Tests/PlayMode/QaVisualAuditTests.cs): verificación automática de orientación frontal (`-Z`) en `Torch` montada y `MissionBoard`, mallas visibles del tablón y `ParticleSystemSimulationSpace.Local` en llamas de antorcha.
- **Nota sobre ejecución batchmode final**: al intentar correr `qa_editmode_v2` se detectó `Juego/Temp/UnityLockfile` (Unity Editor abierto por el usuario). No se cerró la sesión del usuario para evitar pérdida de trabajo; puedes dar **Run All** en `Window → General → Test Runner` o cerrar Unity para que corramos la tanda batchmode.

---

## 2. Bugs Encontrados y Corregidos

| Severidad | Bug reportado / hallado | Causa raíz | Fix aplicado | Archivo(s) |
|---|---|---|---|---|
| **P0** | **Contratos flotando sin tablón** y prompt `[E] Ver los contratos del tablón` apareciendo sin mueble colocado | `Rebuild(FurnitureType.MissionBoard)` destruía `piece` sin actualizar `GuildHall.HallBoard`; `RefreshBoards()` volvía a crear hojas/tablón fantasma incluso sin tablón colocado; quitar el tablón no limpiaba `GuildHall.HallBoard`. | `RefreshBoards()` ahora exige `GuildHall.HallBoard != null && !GuildHall.StartEmpty`; `Rebuild` y `RerollPlacedPiece` re-enlazan `GuildHall.SetHallBoard(...)` y las hojas `BoardNotices`; `RemovePlacedPiece` limpia `GuildHall.SetHallBoard(null, ...)` si se quita. | [`GuildBootstrap.Build.cs`](../Juego/Assets/Scripts/Game/GuildBootstrap.Build.cs) |
| **P0** | **Tablón de misiones invisible / atravesando pared** | Los `.fbx` exportados con orientación opuesta dejaban el marco detrás de la pared (`+Z`) y solo sobresalían las hojas de papel. | Se añadió `EnsureWallPropFacesFront(Transform root)`: mide bounds locales en Z, gira `180°` si `center.z > 0.005f` y desplaza el respaldo a `z <= 0`. | [`Furniture.cs`](../Juego/Assets/Scripts/Game/Furniture.cs) |
| **P0** | **Todas las antorchas de pared al revés** (solo se veía la placa ovalada) y dos antorchas montadas sobre la ventana | Mismo problema de orientación `+Z` en `Antorcha_v0/1.fbx`, además las antorchas laterales de recepción estaban en `yMin + 1.0f` / `yMin + 0.9f` (justo sobre la ventana de la esquina). | Se aplica `EnsureWallPropFacesFront(root.transform)` a toda `Torch` montada antes de `OffsetChildrenY` y FX de fuego, y se reubicaron las dos antorchas laterales a `receptionInner.center.y`. | [`Furniture.cs`](../Juego/Assets/Scripts/Game/Furniture.cs), [`GuildHall.cs`](../Juego/Assets/Scripts/Game/GuildHall.cs) |
| **P1** | **Sillón del Jefe al revés** (mirando en sentido opuesto al escritorio) | En `GuildBootstrap.Build.cs` el sillón se instanciaba con `Quaternion.identity`, y en `GuildHall.cs` (salones legacy) con `90f` en lugar de `-90f`. | Se giró el sillón a `Quaternion.Euler(0f, 180f, 0f)` en `BossDesk` y a `-90f` en `GuildHall.cs`. | [`GuildBootstrap.Build.cs`](../Juego/Assets/Scripts/Game/GuildBootstrap.Build.cs), [`GuildHall.cs`](../Juego/Assets/Scripts/Game/GuildHall.cs) |
| **P1** | **Antorcha de mano en cueva alumbra muy poco** | `TorchRange = 11f`, `TorchIntensity = 3.0f` y `CompanionTorchIntensity = 0.55f` resultaban demasiado oscuros en cuevas URP con atenuación inversa al cuadrado. | Se subieron a `TorchRange = 16f`, `TorchIntensity = 7.5f`, `CompanionTorchRange = 11f` y `CompanionTorchIntensity = 2.4f`. | [`CaveTuningGame.cs`](../Juego/Assets/Scripts/Game/CaveTuningGame.cs) |
| **P1** | **Fuego de antorcha se deforma/se separa al moverse** | Las capas `"Llamas"` y `"Nucleo"` usaban `ParticleSystemSimulationSpace.World`, dejando las llamas atrás al caminar o girar la cámara. | Se añadió `localSpace` a `MakeFireLayer`: `"Llamas"` y `"Nucleo"` ahora usan `Local` (fijas a la copa de la antorcha), mientras `"Brasas"` y `"Humo"` mantienen `World` (estela natural). | [`CombatFx.cs`](../Juego/Assets/Scripts/Game/CombatFx.cs) |
| **P2** | **Barras de Hambre y Sed superpuestas en la arena** | En `DrawArenaSurvivalBars` estaban en `y = h - 98f * s`, montándose sobre los diamantes de habilidades. | Se subieron a `y = h - 148f * s`. | [`ArenaBootstrap.Hud.cs`](../Juego/Assets/Scripts/Game/ArenaBootstrap.Hud.cs) |

---

## 3. Hallazgos Adicionales y Próximas Mejoras Recomendadas

1. **Animación rígida en NPC *Luchador* (`Lince Bravo`, descansando en el salón)**:
   - En la captura reportada se observa postura excesivamente erguida/rígida con manos pegadas hacia abajo (propia de la pose idle de descanso cuando un clip `IdleLoop` o postura de rasgo `Fanfarrón` mezcla parcialmente con `SyncBones`).
   - **Recomendación P1**: auditar en PlayMode con `FigureClipTests` y `FigureLocomotionTests` las posturas `IdleStances` de hombre (`Jarras`, `Firme`) y verificar `clips.Weight` al pasar de caminar a `State.Idle`.
2. **Reempaquetado de hotfix `v0.3.0-hotfix` / `v0.3.1`**:
   - Como el Release `v0.3.0` ya fue publicado antes de estos 6 fixes visuales, conviene probarlos en el editor y publicar un build rápido (`v0.3.1` o actualización de `v0.3.0`) aprovechando la caché de shaders ya compilada.
3. **Siguientes pasos de diseño acordados**:
   - **Tienda / Criador de Mascotas** en el pueblo y **Huevos de Mascota** en mazmorras/cofres de jefe (para que las mascotas Raro/Épico/Legendario/Mítico también se consigan explorando y no solo desde `F3`).
   - **Iconos individuales** para las 5 nuevas mascotas y los 5 niveles de muralla en la UI.


---

## 4. Fixes Adicionales tras Prueba de Partida Nueva (`2026-12-26`)

| Severidad | Bug reportado | Causa raíz | Fix aplicado | Archivo(s) |
|---|---|---|---|---|
| **P0** | **NPCs toman misiones y hacen cola en mostrador/tablón inexistentes** (`Mostrador: grupo de 1`) | `AdventurerNpc.GoToBoard()`, `GoToCounter()`, `RequestMission()` y `UpdateCounterRequests()` no verificaban `GuildHall.HallBoard` ni `GuildHall.HasCounterPlaced`. | Se agregaron guardas estrictas en `GoToBoard()`, `GoToCounter()`, `State.ToBoard` timeout, `GuildBootstrap.RequestMission()` y `GuildBootstrap.UpdateCounterRequests()`: hasta que ambos muebles estén colocados, los NPCs descansan en el salón sin tomar contratos ni formar filas fantasma. | [`AdventurerNpc.cs`](../Juego/Assets/Scripts/Game/AdventurerNpc.cs), [`GuildBootstrap.cs`](../Juego/Assets/Scripts/Game/GuildBootstrap.cs) |
| **P0** | **Marco del `Tablón de Contratos` caído en el piso (`y = 0`) mientras los contratos flotan arriba** | El `.fbx` se renderizaba con su base en `y = 0` mientras las hojas `NoticeSlot` se ubicaban en `y = 0.85..2.30m`. | Se añadió `AlignBottomY(root.transform, 0.78f)` justo después de `EnsureWallPropFacesFront(root.transform)` para elevar el marco del tablón justo sobre el zócalo de piedra, exactamente detrás de los contratos. Validado con asserts `min.y >= 0.70f` y `max.y >= 2.20f` en `QaVisualAuditTests`. | [`Furniture.cs`](../Juego/Assets/Scripts/Game/Furniture.cs), [`QaVisualAuditTests.cs`](../Juego/Assets/Tests/PlayMode/QaVisualAuditTests.cs) |
| **P1** | **Tutorial no indicaba colgar el Tablón en la pared ni colocar los mostradores esenciales** | El texto inicial no explicaba que sin el `Tablón de Contratos` (pared) y el `Mostrador de Misiones` los NPCs no pueden tomar misiones ni pedir permiso. | Se reescribieron los pasos `Welcome` y `BuildMode` listando en orden claro: `1) Tablón de Contratos (pared)`, `2) Mostrador de Misiones (vista previa de filas)`, `3) Estantería de Almacén`, `4) Cristal de Vocación`, `5) Escritorio con Sillón del Jefe`, `6) Altar de Purificación`, más `Mostrador de Tienda`. | [`GuildBootstrap.Tutorial.cs`](../Juego/Assets/Scripts/Game/GuildBootstrap.Tutorial.cs) |
