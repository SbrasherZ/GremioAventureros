# Pendiente de probar (código escrito por Neon, sin testear)

Registro del chat coordinador (desde 2026-11-25). Cada tanda la programa `agy` (Neon) sin correr Unity; el coordinador la revisa, compila y la commitea. Cuando el Unity MCP esté libre se prueba todo junto (fixtures filtrados, no la suite entera) y se le da feedback a Neon. Al probar una tanda, marcarla con la fecha y el resultado.

Formato de cada tanda: título, estado (escrita / compilada / probada), archivos, qué probar y cómo, números nuevos.

## Recolección: nivel, experiencia y fundición (escrita, sin compilar ni probar)

- **Estado**: escrita (sin compilar ni probar).
- **Archivos modificados**:
  - `Juego/Assets/Scripts/Core/Gathering.cs` — constantes de XP por mena y curva lineal, `XpForOre`, `ExperienceToNextLevel`, `ExperienceForLevel`, `MaxExperience`, `LevelFromExperience`, `ProgressFromExperience`, `OreChanceBonus`, `ExtraOreChance`.
  - `Juego/Assets/Scripts/Core/Crafting.cs` — `SmeltOutcome`, `Crafting.SmeltableOres`, `Crafting.SmeltFrom`, `Guild.SmeltStock`.
  - `Juego/Assets/Scripts/Core/BossGear.cs` — `CountResource`, `RemoveResourceUnits`, `MaxSmeltableIngots`, `SmeltOre`.
  - `Juego/Assets/Scripts/Core/Model.cs` — `Adventurer.GatheringExperience`, `GatheringLevel`, `GainGatheringExperience`.
  - `Juego/Assets/Scripts/Core/Guild.cs` — `PlayerGatheringExperience`, `ActivePlayerGatheringExperience`, `PlayerGatheringLevel`, `GainPlayerGatheringExperience` (enruta a `PlayerAdventurer` en modo aventurero).
  - `Juego/Assets/Scripts/Core/Save.cs` — `Version = 49`, `SaveData.PlayerGatheringExperience`, `AdventurerData.GatheringExperience`, migración `< 49` a `0` y clamping en `Restore`.
  - `Juego/Assets/Scripts/Game/ArenaBootstrap.cs` — `BossGatheringExperience`, `PendingBossGatheringExperience`, reinicio de `sessionGatheringExperience` en `BeginOuting`.
  - `Juego/Assets/Scripts/Game/ArenaBootstrap.Cave.cs` — `PlayerGatheringExperience` y `PlayerGatheringLevel` reales, XP al completar minado y aviso `Recolección nivel N` (Note, Floating y Banner).
  - `Juego/Assets/Scripts/Game/ArenaBootstrap.Stats.cs` — línea de nivel/progreso y tiempo de minado en el panel C.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.cs` — entrega de `BossGatheringExperience` al entrar a la arena, recolección de `PendingBossGatheringExperience` al volver, reinicio en `NewGame`, fila `Recolec.` en `DrawAdventurerSheet`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs` — entrega de `BossGatheringExperience` al iniciar salida y `CollectBossGatheringExperience` (registra `Recolección nivel N` si subió).
  - `Juego/Assets/Scripts/Game/GuildBootstrap.InventoryStats.cs` — barra y resumen de `Recolección · Nivel N` en la pestaña `Atributos`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.StorageMenu.cs` — pestaña `Fundición` en el Almacén del gremio para fundir menas del almacén (`guild.Stock`) y de la mochila (`guild.PlayerGear`).
  - `Juego/Assets/Tests/GatherTests.cs`, `SaveTests.cs`, `BossGearTests.cs` — tests nuevos de curva/nivel/tope/guardado/migración/fundición y actualización de `SaveFormat.Version` a 49.
- **Constantes nuevas**:
  - `GatherTuning.CoalOreXp = 4` (XP por celda de veta de carbón).
  - `GatherTuning.CopperOreXp = 5` (XP por celda de veta de cobre).
  - `GatherTuning.IronOreXp = 8` (XP por celda de veta de hierro).
  - `GatherTuning.XpFirstLevel = 20` (XP para subir de nivel 1 a 2).
  - `GatherTuning.XpLevelStep = 4` (incremento lineal por nivel; nivel 99→100 cuesta 412 XP, total 1→100 = 21.384 XP ≈ 8 h de minado).
  - `Crafting.SmeltableOres = { "mineral_cobre", "mineral_hierro" }`.
  - `SaveFormat.Version = 49` (subida +1 desde 48).
  - `GuildBootstrap.GatherXpBarFillColor = new Color(0.76f, 0.52f, 0.22f, 0.94f)` (color barra de Recolección en `Atributos`).
  - `GuildBootstrap.StorageSmeltButtonWidth = 176f` (ancho botón `Fundir (N lingotes)` en `StorageMenu`).
- **Qué probar y cómo**:
  - **EditMode** (`GatherTests`, `SaveTests`, `BossGearTests`):
    - `GatherTests.GatheringXpCurveIsMonotonicAndCapsAtMaxLevel`
    - `GatherTests.GatheringLevelFromExperienceProgressAndCap`
    - `GatherTests.GatheringExperienceSaveRoundTripAndOldSaveMigration`
    - `GatherTests.SmeltStockTurnsOreIntoIngotsAndKeepsRemainder`
    - `GatherTests.BossGearSmeltOreHandlesRemainderAndFullBackpackSafely`
    - Verificar `SaveTests` y `BossGearTests` completos por el salto a v49.
  - **PlayMode / manual**:
    - `OutingCaveTests` (comprobar que el minado sigue pasando sin romper por `sessionGatheringExperience` ni `PendingBossGatheringExperience`).
    - Minar 4 celdas de cobre en cueva: debe disparar `Recolección nivel 2` en el log/HUD de la arena, reducir levemente el tiempo de minado en la siguiente veta y reflejarse al volver en `Tab -> Atributos` y en el registro del gremio.
    - Abrir `Almacén del gremio` (E) → pestaña `Fundición` con ≥5 minerales en almacén o mochila: pulsar `Fundir (N lingotes)`, comprobar mensaje `Fundiste X minerales en Y lingotes`, sobrante conservado y guardado tras recargar.
- **Dudas conocidas**:
  - **Versión de guardado (49)**: si otro chat en paralelo también subió `SaveFormat.Version` de 48 a 49, habrá que resolver el conflicto subiendo a 50 y ajustando el umbral `< 49` y los `Assert.AreEqual(49, SaveFormat.Version)`.
  - **XP al abandonar/perder salida**: la XP de minado se acumula en `PendingBossGatheringExperience` por cada celda minada (igual que `PendingBossExperience` por muertes), por lo que se conserva incluso si se abandona o pierde la salida; confirmar si el autor prefiere perderla en derrota.
  - **Singular vs plural en texto de fundición**: para 1 lingote muestra `Fundir (1 lingote)` y `Fundiste 5 minerales en 1 lingote`; para ≥2 usa `lingotes`.
  - **Fundición desde la mochila sin pasar por el almacén**: hoy ambas fuentes (almacén y mochila) se funden en la pestaña `Fundición` del Almacén del gremio (no requiere permiso de Jefe, funciona también en modo aventurero). Si más adelante existe una forja física, esa UI se puede mover allí reutilizando `Guild.SmeltStock` y `BossGear.SmeltOre`.


## Arreglos del modo Aventurero (escritos, sin compilar ni probar)

- **Estado**: escrita (sin compilar ni probar).
- **Archivos modificados**:
  - `Juego/Assets/Scripts/Core/Outing.cs` — `PlayerStorage`, `OutingHaulDistribution`, `OutingRules.SplitCopper` y `OutingRules.DistributeAdventurerHaul` (reparto equitativo de monedas entre líder y compañeros; armas y recursos a `PlayerGear` con excedente a `PlayerStorage`, nunca perdidos ni al gremio).
  - `Juego/Assets/Scripts/Core/Guild.cs` — `Guild.PlayerStorage`; `GainPlayerExperience` sincroniza `PlayerAdventurer.GainExperience` y `PlayerStats` en modo Aventurero; `SettleOuting` incluye a `PlayerAdventurer` en el reparto del contrato (el gremio conserva margen y comisión), afinidad (`Relate`), recuerdos, `Blessed` y ascenso; `Pay` reutiliza `OutingRules.SplitCopper`; `ApplyOutingHaul` y `PayForCore` enrutan el botín y el pago del núcleo al jugador en modo Aventurero sin tocar `guild.Copper`/`Stock`/`Storage`.
  - `Juego/Assets/Scripts/Core/Guild.Day.cs` — `Guild.IsPlayerViewerId` y `Guild.IsChatViewer`.
  - `Juego/Assets/Scripts/Core/Guild.Town.cs` — `Guild.PlayerAdventurerBuysAtShop` (cobra de `PlayerAdventurer.Copper` y entrega a `PlayerGear`); `CureBossScars` cobra de `PlayerAdventurer.Copper` en modo Aventurero.
  - `Juego/Assets/Scripts/Core/Save.cs` — campos opcionales `SaveData.PlayerStorageWeapons` y `SaveData.PlayerStorageResources` (compatible con v50 sin subir versión).
  - `Juego/Assets/Scripts/Game/AdventurerNpc.cs` — `HoldForInvite(float)` para pasar a `State.Idle` al aceptar invitación del Jefe; `Rest()` deja a `PlayerAvatar` inmediatamente en `State.Idle`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.PlayerAdventurer.cs` — `InviteBossGroup` valida `PreparedOuting == null`, comprueba la misión contra `AvailableOutingMissions()`, limpia cola/órdenes y llama a `HoldForInvite`; `TryInviteLookedAt` permite invitar con `R` al `inspectedNpc`; `PreparePlayerOuting` llama a `playerAvatar.Rest()`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs` — `ReleasePreparedEscorts` llama a `playerAvatar.Rest()`; `CancelPreparedOuting` limpia `inviteMission`; `StartPreparedOuting` adapta los avisos sin mencionar `(tecla O)` en modo Aventurero; `CollectBossExperience` y `ApplyOutingReturn` muestran/registran paga, reparto de monedas, mochila/depósito personal y pago del núcleo del jugador en modo Aventurero.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Gate.cs` — texto de destino de mazmorra adaptado en modo Aventurero (sin `(tecla O)`).
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Recruit.cs` — `CanJoinFormingParty` y `CanJoinFormingAscension` devuelven `false` si lidera `PlayerAvatar`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.StorageMenu.cs` — gestión del almacén solo para el Jefe; en modo Aventurero `E` en el almacén abre `[ Fundición ]` mostrando únicamente la sección `Mochila`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Inventory.cs` — bloquea «Guardar en almacén» en modo Aventurero, muestra «Monedas» del jugador en vez de «Caja» y evita bloquear `Tab` cerca del mostrador en modo Aventurero.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.CaseMenu.cs` — vitrinas solo para el Jefe (`BossRole`).
  - `Juego/Assets/Scripts/Game/GuildBootstrap.ShopMenu.cs` — compras en tiendas de NPC cobran `PlayerAdventurer.Copper` y entregan a `PlayerGear` en modo Aventurero.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.InventoryExpression.cs` — curación de cicatrices en el Templo comprueba y cobra `PlayerAdventurer.Copper` en modo Aventurero.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Day.cs` y `GuildBootstrap.Town.cs` — la recepcionista automática tramita `CounterRequestKind.Plot` en modo Aventurero (pausando la paciencia mientras procesa) y cierra la venta vía `SellAskedPlot`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Contracts.cs` — evita que `AtShopCounter` o vitrinas bloqueen el tablón en modo Aventurero.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.MainMenu.cs` y `GuildBootstrap.Creator.cs` — limpia `NewGameAsAdventurer = false` al cancelar confirmación (`No` o `Esc`), en `ReturnFromCreator()`, al abrir el creador desde Pausa (`fromPause: true`) y en `ResetMainMenuState()`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Chat.cs` — `OnChat` ignora `Guild.IsPlayerViewerId(userId)` y excluye `PlayerAvatar`; `TellViewer` usa `Guild.IsChatViewer(a)`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.cs` — `HasCounterRequest` devuelve `false` en modo Aventurero; `BossAtShop` condicionado a `BossRole`; eliminada la venta con `C` para no-Jefe; `ActionTarget` restringe mostrador/almacén/vitrinas a `BossRole` y muestra `Fundición` en el almacén para Aventurero; botón activo `Invitar al grupo` (y pista `R invitar`) en `DrawAdventurerSheet`.
  - `Juego/Assets/Tests/AdventurerModeTests.cs` — 5 tests EditMode nuevos cubriendo `SplitCopper`, `DistributeAdventurerHaul` con desborde a `PlayerStorage`, liquidación completa de salida en modo Aventurero + guardado, compras en tienda y curación de cicatrices en modo Aventurero vs Jefe, y exclusión de `PlayerViewerId` en chat.
- **Constantes nuevas**: ninguna constante numérica de balance nueva (se reutilizan `OutingTuning.PartySize`, `Guild.TempleCureCost`, `Guild.CoreRewardShare`, `GearTuning.StackMax` y `SaveFormat.Version = 50`).
- **Qué probar y cómo**:
  - **EditMode** (`AdventurerModeTests`, `OutingTests`, `SaveTests`, `BossGearTests`, `GatherTests`):
    - `AdventurerModeTests.SplitCopperSplitsEvenlyWithRemainderToLeaderFirst`
    - `AdventurerModeTests.DistributeAdventurerHaulSplitsCoinsAndSendsOverflowToPersonalStorage`
    - `AdventurerModeTests.AdventurerModeOutingSettlesPlayerAsRealPartyMemberAndNeverLeaksToGuild`
    - `AdventurerModeTests.AdventurerModeShopAndTempleCureChargePlayerNotGuild`
    - `AdventurerModeTests.PlayerViewerIdIsExcludedFromChatViewers`
    - Verificar que `OutingTests` y `SaveTests` siguen pasando íntegros (modo Jefe sin cambios).
  - **Manual / PlayMode por hallazgo**:
    - **#1**: en modo Aventurero, completar una mazmorra con 2 compañeros recogiendo monedas, menas/recursos, arma y núcleo → comprobar que el contrato se reparte en 3 (el gremio solo gana su comisión), las monedas halladas se reparten en 3, el núcleo paga a `PlayerAdventurer.Copper`, armas/recursos van a la mochila (`Tab`) o a `PlayerStorage` si está llena, sube el nivel de `PlayerAdventurer` y la afinidad con los compañeros.
    - **#2**: en modo Aventurero tras tomar un contrato del tablón, esperar NPCs o mandar `!grupo` en el chat simulado (F2) → nadie debe colarse en tu grupo ni abortar la salida en el portón.
    - **#3**: en modo Jefe, invitar con `R` a un NPC que esté paseando/yendo al tablón (y luego a un segundo) → ambos pasan a `Idle` y confirman la salida; intentar invitar con `PreparedOuting != null` debe avisar y no pisarla; si una misión previa venció/se reservó, debe tomar una disponible.
    - **#4**: en modo Aventurero, pulsar `E` en el almacén → solo aparece `[ Fundición ]` con la sección `Mochila`; en `Tab` no aparece «Guardar en almacén»; acercarse a un mostrador de tienda no activa `BossAtShop`. En modo Jefe el almacén sigue completo.
    - **#5**: en modo Aventurero frente al mostrador, no se muestra `E: Ponerse al mostrador` ni `C: Vender recursos a la Corona`, y pulsar `C` no vende el stock del gremio.
    - **#6**: en modo Aventurero, las vitrinas no muestran acción ni abren menú con `E`; comprar en la tienda de un NPC descuenta de «Tus monedas» y entrega en la mochila; curar cicatrices en `Tab -> Expresividad` cobra `PlayerAdventurer.Copper`.
    - **#7**: en modo Aventurero con un NPC con plata suficiente para parcela, al llegar al mostrador la recepcionista automática tramita y completa la venta de la parcela; mientras espera, `HasCounterRequest` no bloquea el tablón ni inspeccionar NPCs.
    - **#8**: con partida guardada, pulsar «Nueva partida (Aventurero)» → «No» (o `Esc`, o volver desde el creador) → «Continuar partida» → Pausa → «Partida nueva» → debe iniciar en modo Jefe.
    - **#9**: escribir `jugador: !parcela` o `jugador: !invocar guerrero` en el chat simulado (F2) → se ignora; al armar/disolver grupo en modo Aventurero no aparecen respuestas `@<Nombre>` en el chat.
    - **#10**: mirar a un NPC y pulsar `E` → la ficha muestra el botón activo «Invitar al grupo» y pulsar `R` con la ficha abierta invita a ese NPC.
    - **#11**: en modo Aventurero, al aprobarse la salida (o cancelarse al amanecer/portón/abandono de compañero), comprobar que `PlayerAvatarNpc.Current == State.Idle` y no queda atascado en `State.Waiting`.
- **Dudas conocidas**:
  - **Depósito personal (`PlayerStorage`)**: hoy guarda de forma segura (y persistente en el guardado) las armas y recursos que desbordan la mochila al volver de una mazmorra en modo Aventurero para que nunca se pierdan ni vayan al gremio, pero aún no existe una UI para retirarlos a la mochila cuando se hagan huecos.
  - **Ascenso del jugador en modo Aventurero**: `GainPlayerExperience` y `SettleOuting` ya permiten que `PlayerAdventurer` llegue a `MaxLevel(Rank)` (`CanAscend == true`) y ascienda si completa una misión `IsAscension`, pero `PlayerCannotTake` en `GuildBootstrap.PlayerAdventurer.cs` sigue restringiendo el tablón a mazmorras comunes (`!m.IsDungeon || m.IsAscension`); confirmar si se quiere habilitar tomar misiones de ascenso del tablón en la siguiente tanda.
  - **Cursor en `DrawNpcSheet` (#10)**: al abrir la ficha con `E` el cursor sigue bloqueado para poder moverse/cerrar al alejarse, así que el botón «Invitar al grupo» es clicable cuando el cursor está libre (p. ej. en la Oficina del Jefe) y en la ficha en primera persona funciona de inmediato con `R` (mostrado en el pie de la ficha).
