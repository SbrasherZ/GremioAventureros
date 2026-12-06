# Pendiente de probar (código escrito por Neon, sin testear)

Registro del chat coordinador (desde 2026-11-25). Cada tanda la programa `agy` (Neon) sin correr Unity; el coordinador la revisa, compila y la commitea. Cuando el Unity MCP esté libre se prueba todo junto (fixtures filtrados, no la suite entera) y se le da feedback a Neon. Al probar una tanda, marcarla con la fecha y el resultado.

Formato de cada tanda: título, estado (escrita / compilada / probada), archivos, qué probar y cómo, números nuevos.

## Colisiones y esquive (2026-11-27, chat «colisiones»; probado solo con pruebas automáticas)
- **Estado**: compilado y con fixtures en verde; sin jugar a mano.
- **Qué mirar**: gremio lleno de noche (que nadie se meta dentro de otro ni quede temblando en una puerta), caminar contra un aventurero con el Jefe (se corre; contra una pared te frena), la fila del mostrador, la escolta cruzando puertas, grupos en la plaza, el campo de entrenamiento (ahora se entra por la puerta de la cerca), el pozo y las fogatas (ahora son sólidos también para el Jefe).
- **Arena**: acorralar a un compañero en un pasillo de cueva sin salida (antes se superponían; ahora el jugador no avanza y puede volver), golpe de escudo y combos con varios enemigos juntos.
- **No cubierto**: los objetos de cueva, bosque y cripta frenan solo si su casilla es de roca (no se revisó pieza por pieza); los árboles sueltos del pueblo sin caja siguen atravesándose; en el patio de la arena un enemigo que viene justo de frente contra un barril puede quedarse contra él; el animado puede verse raro cuando alguien es empujado.
- **Números nuevos** (`CrowdTuning`): cuerpo 0,28 m, contra objetos 0,24, Jefe 0,35; prioridades 1/2/3/4/100; separación 8 pasadas; paso máximo 0,2 m; mira 0,5 m adelante; destino ocupado 1,0 m; punto de paso 0,8 m hacia un lado, llegando como mucho 0,1 m antes de su altura; desvío 0,3 m; destino dentro de un objeto 3,0 m; replanear cada 1 s o si el destino se mueve 0,5 m; trabado: menos de 0,25 m en 1,5 s, atraviesa a la 3.ª ventana durante 1,2 s, o si el tramo tarda más de 3 veces lo normal + 10 s; camino: casilla 0,3 m, margen 7 m, 12.000 casillas, preferencia por lo directo 1,3; si no hay paso, segundo intento con 16 m y 30.000; sobre un rodeo planeado, el tiempo permitido es 1,5 veces el camino + 10 s. Cajas nuevas de la plaza: pozo 1,9×1,9, avisos 1,6×0,7, cajón 0,8, barril 0,65, bancos 1,6×0,55 y 1,1×1,45, faroles 0,2, fogatas 0,9.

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


## Cuelgue al cargar escena justo tras invitar a un NPC (2026-11-27, causa sin aclarar)

- **Visto**: en pruebas, `ErrandBoardFlowTests` colgó Unity dos veces al terminar justo después de invitar a un NPC (se trababa al cargar la escena siguiente). Con 30 cuadros de espera no pasa (commit `956d63d`).
- **Qué probar jugando**: invitar a un NPC y en el acto cambiar de escena. Podría colgar el juego; falta investigar la causa.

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
- **Jugado en el editor (2026-11-27, sesión «aventurero», partida de prueba aparte; las salas de la mazmorra se limpiaron con ganchos de prueba, el combate no se jugó)**:
  - **Pasan**: #1 (mazmorra F con 2 compañeros: contrato 3p 78c con 63c al gremio, 1p 5c del contrato a cada uno, núcleo 1p 57c a tu personaje, recursos a la mochila, 535 exp, afinidad +4; no salieron monedas ni arma para el jugador, eso no se vio), #2 (un espectador con `!grupo` no se coló), #4 (E en el almacén: solo Fundición/Mochila; no se miró `Tab`), #5 (E no abre el modo mostrador; `C` bloqueada en el código), #7 (la recepcionista vendió la parcela), #8 (cancelando con `Esc`), #9 (`jugador:` ignorado), #10 (la ficha muestra «Invitar al grupo»; la tecla R a mano quedó sin comprobar), #11.
  - **Sin jugar**: #3 (pasa en PlayMode), #6 (solo se vio que el mostrador de tienda muestra tus monedas).
  - **Corregido**: en la mazmorra el cartel de vida decía «Jefe del gremio» (ahora tu nombre); el resumen de vuelta mostraba solo la exp del contrato (ahora el total); el cartel de acción del portón tapaba el resumen y el mapa. PlayMode `AdventurerModeFlowTests` + `GuildGateTests` 19/19 y EditMode `AdventurerModeTests` 12/12; los tres arreglos sin mirar en pantalla.
  - **Visto sin arreglar**: ojos de los compañeros negros en la cueva; compañeros pegados a la cámara en la entrada; globos de diálogo encimados en el mostrador; el aventurero nuevo empieza con la clase ya verificada; las provisiones al tomar el contrato gastan su única moneda de plata; Lyra cobró 11c más que los otros y el resumen no dice por qué.
- **Dudas conocidas**:
  - **Depósito personal (`PlayerStorage`)**: hoy guarda de forma segura (y persistente en el guardado) las armas y recursos que desbordan la mochila al volver de una mazmorra en modo Aventurero para que nunca se pierdan ni vayan al gremio, pero aún no existe una UI para retirarlos a la mochila cuando se hagan huecos.
  - **Ascenso del jugador en modo Aventurero**: `GainPlayerExperience` y `SettleOuting` ya permiten que `PlayerAdventurer` llegue a `MaxLevel(Rank)` (`CanAscend == true`) y ascienda si completa una misión `IsAscension`, pero `PlayerCannotTake` en `GuildBootstrap.PlayerAdventurer.cs` sigue restringiendo el tablón a mazmorras comunes (`!m.IsDungeon || m.IsAscension`); confirmar si se quiere habilitar tomar misiones de ascenso del tablón en la siguiente tanda.
  - **Cursor en `DrawNpcSheet` (#10)**: al abrir la ficha con `E` el cursor sigue bloqueado para poder moverse/cerrar al alejarse, así que el botón «Invitar al grupo» es clicable cuando el cursor está libre (p. ej. en la Oficina del Jefe) y en la ficha en primera persona funciona de inmediato con `R` (mostrado en el pie de la ficha).

## Reinos: menú y efectos (escrito, sin compilar ni probar)
- **Archivos tocados / creados**:
  - `Juego/Assets/Scripts/Core/Guild.cs` — `DefaultGuildName`, `MaxGuildNameLength`, `AdventurerTestKingdom`, `Kingdom`, `Name`, `NormalizeName`, `CostOf`, `DecorationCost`, `Build`/`Refund`, `ExperienceFor`, `OutingContractBonus`, `SettleOuting`, `Pay`, `StashLeftover`, `CrownOffer`, `Sell`, `BuyWeapon`.
  - `Juego/Assets/Scripts/Core/Guild.Day.cs` — `IsMerchantHereToday`, `DailyJobCount`, `DailyDungeonCount`, `Job`, `Dungeon`, `Ascension`, compuerta del mercader al amanecer.
  - `Juego/Assets/Scripts/Core/Guild.Story.cs` — `LoanInterest` con `Kingdoms.ApplyLoanRate`.
  - `Juego/Assets/Scripts/Core/Guild.Town.cs` — `ValueOf` (`StockValue`/`SaleValue`/`SellResources`), `Gather` (madera en Marhold), `SellPack`/`MerchantBuysPacks`/`BuyAtShop`/`BuyMaterials` (ventas del jugador/gremio en Ondar), `CaseUpgradeCostOf`/`UpgradeCase`, `BuySupplies`, `GuildBuildCost`, `SiteCostOf`/`FairUpgradeCostOf`/`SiteDemolishRefundOf` y `StartSite`/`StartFairUpgrade`/`DemolishSite`.
  - `Juego/Assets/Scripts/Core/Crafting.cs` — `TryCraft` (compra de insumos al stock del gremio) y `BuyNeeds` (si vende una tienda de `PlayerAdventurer`).
  - `Juego/Assets/Scripts/Core/Gathering.cs` — parámetro opcional `KingdomId kingdom = KingdomId.None` en `RollDrop` y `TryMineCell`.
  - `Juego/Assets/Scripts/Core/Enemies.cs` — `EnemySpec.MaxHealthFor(KingdomId)` y `EnemySpec.XpFor(KingdomId)`.
  - `Juego/Assets/Scripts/Core/Outing.cs` — campo `Outing.Kingdom`.
  - `Juego/Assets/Scripts/Core/Save.cs` — `SaveFormat.Version = 51`, `SaveData.Kingdom`, `SaveData.GuildName`, captura, restauración y migración `< 51` a `KingdomId.None` y `Guild.DefaultGuildName`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.KingdomChoice.cs` (nuevo) — menú estilizado (`UiTheme`) de nombre del gremio y elección de reino tras el creador (solo Jefe) y botón «Reencarnar».
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Creator.cs`, `GuildBootstrap.MainMenu.cs`, `GuildBootstrap.Counter.cs`, `GuildBootstrap.PlayerAdventurer.cs`, `GuildBootstrap.cs` — pausa/congelamiento mientras el menú está abierto, salto en modo Aventurero (`Corvenna`), nombre del gremio en HUD/paneles, `Ascension` y propagación de `BossKingdom`.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.BossMenu.cs`, `GuildBootstrap.StorageMenu.cs`, `GuildBootstrap.InventoryHouse.cs`, `GuildBootstrap.Town.cs` — título del gremio y bloque de reino (capital, impuesto, ventaja y desventaja) en la pestaña «Gremio».
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Build.cs`, `GuildBootstrap.CaseMenu.cs`, `GuildBootstrap.TownMap.cs` — precios mostrados, cobrados y reembolsos alineados con Selvarda; oferta de la Corona en armas alineada con Ondar.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs`, `ArenaBootstrap.cs`, `ArenaBootstrap.Cave.cs`, `ArenaEnemy.cs` — `Outing.Kingdom`, `ArenaBootstrap.BossKingdom`/`ActiveKingdom`, vida enemiga, XP de muertes, bono de contrato y probabilidad de mineral en cueva.
  - `Juego/Assets/Tests/KingdomTests.cs`, `SaveTests.cs`, `ContractWaveTests.cs` — tests de Core para todas las reglas cableadas (`None` sin cambios y cada reino alterado), ida y vuelta v51, migración `< 51` y actualización de la versión esperada a 51.
- **Constantes nuevas**:
  - `Guild.DefaultGuildName = "Gremio de Aventureros"`
  - `Guild.MaxGuildNameLength = 28`
  - `Guild.AdventurerTestKingdom = KingdomId.Corvenna`
  - UI del menú de reino (`GuildBootstrap.KingdomChoice.cs`): `KingdomMenuWidth = 940f`, `KingdomMenuHeight = 580f`, `KingdomListWidth = 220f`, `KingdomListButtonHeight = 46f`, `KingdomNameLabelWidth = 170f`, `KingdomNameFieldHeight = 34f`, `KingdomConfirmButtonWidth = 200f`, `KingdomBackButtonWidth = 130f`, `KingdomFooterButtonHeight = 44f`.
- **Qué probar a mano y con tests**:
  - Compilar Unity y correr todos los EditMode tests (`KingdomTests`, `SaveTests`, `ContractWaveTests`, `GuildTests`, `TownTests`, `GatherTests`, `CraftingTests`, `ClassChoiceTests`, `OutingTests`) y PlayMode (`MainMenuCreatorFlowTests`, `ClassCrystalFlowTests`).
  - Nueva partida (Jefe): confirmar creador → verificar que el mundo sigue oculto y el reloj congelado mientras se ve el menú de nombre y reino; probar los 5 reinos (capital, descripción, impuesto de venta, ventaja, desventaja y «(próximamente)» en turistas de Ondar), probar «Volver» al creador sin perder sliders, borrar el nombre para ver «Reencarnar» desactivado, escribir un nombre y pulsar «Reencarnar» → comprobar aparición en el círculo de invocación y tutorial del cristal.
  - Nueva partida (Aventurero): confirmar creador → salta el menú de reino y arranca directo en `Corvenna`.
  - Verificar nombre del gremio en HUD superior, Oficina del Jefe, Almacén, Poblado (`I`), F3 y pestaña «Casa» del inventario (`Tab`), y el bloque de reino en Oficina del Jefe → «Gremio».
  - Guardar, cerrar y recargar (v51): conserva reino y nombre; cargar una partida v50 o anterior: carga `Sin reino` y «Gremio de Aventureros» con reglas base.
  - Probar efectos visibles por reino: Corvenna (más contratos en tablón y recompensas 15 % menores), Selvarda (precios de B, mejora de vitrina, solares y obras en parcelas 20 % menores; demolición devuelve la mitad de lo pagado), Ondar (préstamo a 23 % / 615 c en rango F, oferta de Corona en almacén y recursos 10 % menor, mercader solo lunes y viernes), Marhold (menos madera al recolectar y más mineral al picar vetas), Ascuria (enemigos con 10 % más vida y +15 % de XP de combate).
- **Dudas**:
  - En Ondar, la penalización de ventas (`ApplySalePrice`) no se aplicó a la venta de parcelas (`BuyPlot`/`BuyShopPlot`/`BuyResale`) porque el Jefe ya fija el precio de la parcela; confirmar si debe quedar así o alcanzar también parcelas/reventas.
  - En Ascuria, el +15 % de XP de combate aplica a muertes en arena, contratos/mazmorras simuladas (no recolección) y bono de contrato, y no al campo de entrenamiento (`ApplyTraining`/`ResolveSpar`); confirmar si entrenar cuenta como combate.
  - `ConfirmCreateCharacterForTest` sigue confirmando automáticamente el paso de reino para no romper `MainMenuCreatorFlowTests` ni `ClassCrystalFlowTests`; para testear el menú de reino detenido se añadió `ConfirmCreatorOnlyForTest`.
  - Si un gremio ya existente con muebles colocados cambiara de reino (hoy imposible salvo edición manual), `CostOf` reembolsaría al valor del reino actual.

## Prueba automática del 2026-11-25 (coordinador, Unity en batch)
EditMode completo: 856 en verde, 1 omitida (incluye recolección, fundición, arreglos del modo Aventurero y reinos). PlayMode: `MainMenuCreatorFlowTests`, `ClassCrystalFlowTests`, `AdventurerModeFlowTests`, `SoloCompanyTests`, `GuildGateTests` y `GuildHallTests` en verde. Corregido: la madera de Marhold no bajaba en cantidades chicas; nueve pruebas esperaban guardado 50 (ahora 51); la prueba de aprobación de la recepcionista dependía del azar de la tasación. **Falta todo lo manual**: jugar cada punto de arriba.

## Tutorial del Jefe y consejera (escrito, sin compilar ni probar)
- **Archivos creados / tocados**:
  - `Juego/Assets/Scripts/Core/Tutorial.cs` (nuevo) — enum `TutorialStep` (`Welcome`, `ClassCrystal`, `BossDesk`, `BuildMode`, `StartingGold`, `NpcTutorial`, `Done`), `TutorialEvent` y clase pura `BossTutorial` (cada paso avanza solo con su evento; `Skip` otorga `Guild.StartingCopper` una sola vez y libera llegadas).
  - `Juego/Assets/Scripts/Core/Guild.cs` — constante `Guild.StartingCopper = 500`, campo `Tutorial`, `TutorialAllowsArrivals`, `StartBossTutorial()`, `AdvanceTutorial(TutorialEvent)` y `SkipTutorial()`.
  - `Juego/Assets/Scripts/Core/Save.cs` — `SaveFormat.Version = 52`, campos `SaveData.TutorialStep`, `TutorialGoldGranted`, `TutorialBuildOpened`, captura, restauración y migración `< 52` a `TutorialStep.Done` con oro ya entregado.
  - `Juego/Assets/Scripts/Game/GlassesAccessory.cs` (nuevo) — accesorio reutilizable de anteojos procedurales (`GlassesAccessory.Attach`) atado al hueso `Head` (dos marcos finos, puente nasal, patillas con curva detrás de la oreja y cristales con tinte transparente vía `CombatFx.Transparent`), con limpieza de mallas en `OnDestroy`.
  - `Juego/Assets/Scripts/Game/KingdomAdvisors.cs` (nuevo) — tabla única por `KingdomId` (`KingdomAdvisors.For`) lista para cargar las otras cuatro consejeras; por ahora todos los reinos apuntan a **Consejera Elisa** (`lacio_largo` negro, cara `"serious"`, anteojos y uniforme 3D femenino metido dentro de la falda).
  - `Juego/Assets/Scripts/Game/GuildBootstrap.Tutorial.cs` (nuevo) — caja estilo novela visual (`UiTheme`) abajo con retrato de busto en `RenderTexture` en escenario oculto (`x = 120, y = 1000`), botones «Siguiente» / `Espacio` / `Enter` y «Saltar tutorial» con confirmación, avisos chicos no bloqueantes con marcador en mundo en pasos 2–4 y liberación de textura/escenario al terminar o destruir.
  - `Juego/Assets/Scripts/Game/GuildBootstrap.cs`, `GuildBootstrap.KingdomChoice.cs`, `GuildBootstrap.ClassChoice.cs`, `GuildBootstrap.BossMenu.cs`, `GuildBootstrap.Build.cs`, `GuildBootstrap.Pause.cs`, `GuildBootstrap.MainMenu.cs` — nueva partida de Jefe arranca con `0c` y tutorial activo (Aventurero y `SkipTutorialForTest` lo saltan), `ArrivalsOnHold` guiado por `TutorialAllowsArrivals`, disparadores de cristal/escritorio/construcción, botón «Saltar tutorial» en Pausa y limpieza del retrato en `OnDestroy`.
  - `Juego/Assets/Tests/TutorialTests.cs` (nuevo) — pruebas EditMode de progresión estricta, entrega única de `500c`, salto temprano/tardío, ida y vuelta v52 y migración `< 52`.
  - `Juego/Assets/Tests/SaveTests.cs`, `ContractWaveTests.cs`, `BossGearTests.cs`, `KingdomTests.cs`, `AdventurerModeTests.cs`, `ReceptionistTests.cs`, `MemoryTests.cs`, `BossRelationTests.cs`, `GuildSiteTests.cs` — actualización de `SaveFormat.Version` esperada a `52`.
  - `Juego/Assets/Tests/PlayMode/GuildSceneFixture.cs` — activa `GuildBootstrap.SkipTutorialForTest = true` en `LoadGuild` y lo limpia en `Restore` para que los PlayMode existentes (incluidos `ClassCrystalFlowTests` y `MainMenuCreatorFlowTests`) sigan pasando sin debilitarse.
- **Constantes nuevas**:
  - Core: `Guild.StartingCopper = 500`.
  - Anteojos (`GlassesAccessory`): `FallbackEyeSpan = 0.084f`, `FallbackEyeForward = 0.088f`, `FallbackEyeUp = 0.068f`, `MinEyeSpan = 0.056f`, `MaxEyeSpan = 0.110f`, `LensWidthToEyeSpan = 0.66f`, `LensHeightToWidth = 0.44f`, `MinBridgeWidth = 0.012f`, `FrameThickness = 0.0026f`, `FrameDepth = 0.0034f`, `LensThickness = 0.0010f`, `BridgeHeightOffset = 0.0025f`, `TempleHeightOffset = 0.0035f`, `TempleLength = 0.112f`, `TempleOutwardSplay = 0.005f`, `TempleDropLength = 0.026f`, `TempleDropAngleDeg = 42f`, `ForwardOffsetFromEyes = 0.034f`, `VerticalOffsetFromEyes = -0.002f`, `DefaultFrameMetallic = 0.50f`, `DefaultFrameSmoothness = 0.72f`, `DefaultFrameColor = (0.08, 0.08, 0.10, 1)`, `DefaultLensTint = (0.80, 0.88, 0.96, 0.18)`.
  - Retrato y UI (`GuildBootstrap.Tutorial.cs`): `TutorialPortraitStageX = 120f`, `TutorialPortraitStageY = 1000f`, `TutorialPortraitTexSize = 320`, `TutorialPortraitFov = 24f`, `TutorialPortraitYawDeg = 14f`, `TutorialPortraitCamDist = 0.78f`, `TutorialPortraitCamLift = 0.02f`, `TutorialPortraitAimChestToHead = 0.72f`, `TutorialPortraitKeyIntensity = 10f`, `TutorialPortraitRimIntensity = 5f`, `TutorialBoxWidth = 920f`, `TutorialBoxHeight = 224f`, `TutorialPortraitDisplaySize = 188f`, `TutorialHintTop = 92f`, `TutorialHintWidth = 660f`, `TutorialHintHeight = 88f`, `TutorialSkipModalWidth = 520f`, `TutorialSkipModalHeight = 210f`.
- **Qué revisar a ojo y al probar**:
  - Compilar Unity y correr EditMode (`TutorialTests` + toda la suite para confirmar si quedó alguna otra prueba esperando `SaveFormat.Version == 51`) y PlayMode (`MainMenuCreatorFlowTests`, `ClassCrystalFlowTests`, `AdventurerModeFlowTests`).
  - **Encaje de los anteojos** sobre `humano_f`: revisar `ForwardOffsetFromEyes` (`0.034f`), `VerticalOffsetFromEyes` (`-0.002f`), `LensWidthToEyeSpan` (`0.66f`) y `TempleLength` (`0.112f`) para que no floten delante de la nariz ni atraviesen pestañas o flequillo, y que el tinte transparente (`alpha = 0.18`) se note sin tapar los ojos.
  - **Encuadre e iluminación del retrato**: comprobar que el busto de Elisa (hombros + cuello + cabeza con uniforme 3D) quede centrado en el cuadro `320×320` sin cortar la coronilla (`TutorialPortraitCamDist = 0.78f`, `TutorialPortraitAimChestToHead = 0.72f`) y que la luz clave/contra no queme la camisa blanca ni apague el pelo negro.
  - **Flujo completo de los 6 pasos**: arrancar Nueva partida (Jefe) con `0c` → 1) bienvenida con Elisa y lore de Ervalia/reino elegido → 2) aviso chico + marcador al Cristal de vocación (sin NPCs llegando) → 3) explicación y aviso + marcador al Sillón del Jefe; abrir con `E`, cerrar oficina y ver aparecer el paso 4 → 4) abrir modo construcción con `B` y cerrar con `B` → 5) recibir `5p` (`500c`) en caja → 6) confirmar que recién ahora llegan los NPCs y se muestra la explicación de tablón/mostrador → al pulsar «Empezar», verificar en jerarquía/Profiler que se destruyeron `TutorialRetratoEscenario` y el `RenderTexture`.
  - **Saltar tutorial y guardado**: probar «Saltar tutorial» con confirmación desde el cuadro de diálogo (paso 1 y paso 6) y desde `Esc` durante los pasos 2–4 (verifica que nunca duplica los `500c` y libera llegadas); guardar a mitad del tutorial (p. ej. tras abrir `B`), recargar y comprobar que retoma en el mismo paso; cargar una partida v51 o anterior y comprobar que abre con el tutorial terminado.
- **Dudas**:
  - No se pudo ejecutar compilación ni búsqueda por consola (prohibido en esta corrida); si existiera algún otro archivo `*Tests.cs` no inspeccionado que haga `Assert.AreEqual(51, SaveFormat.Version)`, habrá que subirlo a `52` al correr EditMode.
  - En el paso 3 (`BossDesk`), abrir la Oficina del Jefe avanza el estado inmediatamente a `BuildMode` y el diálogo del paso 4 aparece al cerrar la oficina para no tapar las pestañas mientras el jugador las mira; confirmar si se prefiere así o un aviso inmediato dentro de la oficina.
  - Al saltar el tutorial en paso 1 o 2 (antes de verificar clase en el cristal), los NPCs se liberan y se entregan las `5p`, pero el Jefe conserva `ClassPending = true` y sigue viendo el aviso del cristal hasta elegir su clase.
  - Para Elisa se eligió el uniforme 3D femenino metido dentro de la falda (`AdventurerFigure.SchoolUniform(true, tuckedIn: true)`: camisa blanca con cuello, chaleco azul marino y moño) porque es la prenda 3D más formal existente y encaja limpia en un plano de busto; reemplazar cuando exista ropa de oficina.

## Encargos, tanda 1: generador y resultados (compilada y probada en reglas)

- **Estado**: compilada; `ErrandTests` 7/7. No se ve jugando.
- **Archivos**: `Core/Errands.cs`, `Resources/Encargos/*.json`, `Tests/ErrandTests.cs`.
- **Qué revisar a ojo**: el texto de los 36 carteles (los escribió Neon; se corrigieron 6).
- **Números nuevos** (`ErrandTuning`): `BaseReward` 200, distancia ×1 / ×1,3 / ×1,8, horas 3 / 6 / 12, `PartialThreshold` 0,5, redondeo a 10; `Pay` por encargo: slimes y peces 0,9; goblins del granero y madera y piedra 1,1; mineral y carga del mercader 1,2; reliquia 1,3; el resto 1.

## Encargos, tanda 2: zonas con nombre y mapa de bosque (compilada y probada en reglas)

- **Estado**: compilada; `ErrandTests` y `ForestTests` 16/16. No se juega.
- **Archivos**: `Core/Errands.cs`, `Core/Forest.cs`, `Resources/Encargos/*.json`, `herramientas/bosque/`.
- **Qué revisar a ojo**: la imagen `docs/galeria/encargos_bosque.png` y los carteles con nombres de lugar.
- **Números nuevos**: `ZoneReuseChance` 0,5, `MaxZones` 6, peso por defecto 10 (carpa dorada 2, paga ×2); los del bosque están en `ForestTuning` (mapa 100 × 100 m, campamento a 70 m o más caminando, 3 a 5 manchones de bosque profundo, entre 22 % y 65 % transitable).

## Encargos, tanda 3: bosque caminable (compilada y probada; falta jugarlo a mano)

- **Cómo probar**: desde el gremio K (arena) y **J**. Mantener E para juntar, E en la entrada para volver, J otro encargo, K salir.
- **Qué revisar a ojo**: moverse entre árboles sin trabarse, combate entre troncos, flechas sobre agua y cercas, carteles y objetivos del HUD, noche con antorcha (el escudo se ve muy iluminado), panel de resultado.
- **Sabido**: no se cobra ni se guarda; sin límite de tiempo; con el panel de resultado abierto el combate sigue.
- **Números nuevos**: `ErrandRunTuning` (enemigos ×0,7 solo, ×0,85 de a dos, ×1 de a tres; bandidos nivel 3, pericia 25; 3 unidades por punto; E 2,5 s; vuelta a 4 m); `ForestGameTuning` (compañeros nivel 1; vuelta habilitada a los 10 s; sol 1,65 con sombra 0,7; niebla de día 55 a 155 m; troncos 0,36 y pinos 0,33 de radio; copa de pino desde 2,4 m; franja exterior de pinos 21 m cada 3 celdas; la vista inicial busca hasta 25 m libres).

## Caída y levantada de compañeros y rivales humanos (compilada y probada en Unity batch; falta jugarlo a mano)

- **Estado**: pies aprobados por el autor el 2026-11-26 («Sí, quedan bien», sobre `caida_levantada_pies.mp4`); los 3,2 s aprobados («esta bien asi»); falta su sí a la muerte y a la levantada completa: ver `docs/galeria/animacion/caida_muerte_antes_despues.mp4` y `caida_levantada_mixamo.mp4`. `FallGalleryTests` en verde con la corrección de pies; el resto de las pruebas relacionadas se corrió antes de ese cambio. En el commit `6276f97`. El 2026-11-27 se repitieron sobre ese commit las PlayMode de arena, salidas (cueva y bosque), gremio, figuras, gestos, caída y creador desde el menú: 97 de 98 y la que falló (`ArenaTests.AnOrbMakesTheWandHitHarderAndManaComeBackFaster`, mide el maná por tiempo real) pasó repetida sola; es inestable con el editor lento. Incluye las de «Inconsciente y revivir» y la de postura de lanzador que antes fallaba.
- **Archivos**: `Core/Combat.cs`, `Game/FigureClips.cs` (`SetFall`, puertos 3 y 4 del mezclador), `Game/AdventurerFigure.cs` (`Fall`, `Rise`, `Knockdown`, `FollowBones`, `RestOnFloor`, `PlantFeet`), `Game/AdventurerFigure.Limbs.cs` (`LayShield`), `Game/EnemyBodies.cs` (`FallWithTake`), `Game/ArenaEnemy.cs` (`DownSeconds`, `StateLength`, `CorpseTime`), `Editor/UalAnimationImport.cs`, `Editor/AnimationImport.cs` (`MX_`), `Resources/Animaciones/MX_GetUpBack.fbx`, `Tests/PlayMode/FallGalleryTests.cs`.
- **Qué probar jugando**: K y pelear con compañeros; derribar a un rival con un golpe pesado y verlo levantarse (3,2 s en el suelo); matarlo mientras está tirado (queda tirado); que un compañero muera y se reviva en la hoguera; caer junto a una pared o un árbol (el cuerpo cae unos 1,3 m hacia atrás); faldas de tela del kit y uniforme (no capturados).
- **Sabido**: la túnica rígida del hechicero no dobla con las rodillas; una sola caída y una sola levantada para todos; los goblins no cambian.
- **Números nuevos**: `CombatTuning.HumanDownSeconds` 3,2 s (humanos derribados; antes 0,8 + 0,012 × kg; falta el sí del autor), caída 0,6 s (`KnockFallSeconds`), levantada 2,4 s (`RiseSeconds`; usa 2,35 a 6 s de la toma, unas 1,5 veces su velocidad), `FallBlendShare` 0,12, `RiseBlendShare` 0,15, `RiseOutShare` 0,12, `LyingLift` 0,04 m, `ShieldDropAside` 0,15 m. La muerte dura lo que la toma `Death01`.

## Inconsciente, fogata, malherido y hardcore (compilada y probada en Unity; falta jugarlo a mano)

- **Estado**: probada el 2026-11-26. EditMode: 897, todas en verde salvo 1 omitida (las 10 que esperaban el guardado 54 se actualizaron y se repitieron sus fixtures). PlayMode filtrado: `OutingArenaTests`, `GuildGateTests`, `OutingCaveTests`, `ForestOutingTests`, `FigureClipTests` y la prueba nueva del hundimiento pasan (`ClosedGateBlocksPlayer…` solo tras cerrar a mano el menú de inicio, que traba la primera prueba del gremio en el editor, fallo anterior). Falla y no se tocó: `CasterStanceAndGesturesOnBothSexes` (la postura sigue entrando a los 150 pasos; falla antes de lanzar nada). La pantalla de fundación con el botón de modo no se miró.
- **Arreglo aparte**: un lanzador que hacía su gesto peleando se hundía hasta la cadera (`Game/FigureClips.cs`, `HoldCastBase`: la postura queda debajo mientras dura el gesto).
- **Archivos**: `Core/Guild.cs`, `Core/Guild.Story.cs`, `Core/Model.cs`, `Core/Outing.cs`, `Core/Save.cs` (guardado 55), `Game/ArenaBootstrap.Downed.cs` (nuevo), `Game/ArenaBootstrap.cs`, `.Hud.cs`, `Game/ArenaEnemy.cs`, `Game/ArenaPlayer.cs`, `Game/GuildBootstrap.cs`, `.Outing.cs`, `.Recruit.cs`, `.Counter.cs`, `.KingdomChoice.cs` y sus pruebas.
- **Qué probar jugando**: en una salida, dejar caer a un compañero, mirarlo y apretar F, arrastrarlo (más lento, sin atacar), que un golpe lo suelte, dejarlo junto a la fogata y esperar 30 s; terminar la salida con uno caído y verlo volver caminando y cobrar; fundar un gremio en Hardcore (botón junto al nombre) y comprobar que el caído no vuelve; en el gremio, ver el aviso «heridas graves» y que ese NPC no tome misiones por 2 días.
- **Sabido**: la fogata es la fija de la sala segura (craftearla es otra tarea); no hay hechizo de revivir (espera al Clérigo); solo el jugador arrastra; el bosque de encargos no tiene fogata; el Jefe y el aventurero del jugador no mueren; nadie pierde ya armas por una derrota, así que los NPC compran menos armas y no usan las de repuesto de casa; las frases de «perdió su arma» y las hazañas de pérdida ya no salen.
- **Robo (probado el 2026-11-26: EditMode 898, 897 en verde y 1 omitida; `GuildGateTests` 13 de 13)**: perder una salida con los dos compañeros caídos y mirar en el resumen «Te robaron…»; `Guild.TheftShare` 0,1 (una pila de la mochila o las monedas, redondeado hacia arriba).
- **Números nuevos**: `OutingTuning.ReviveHealthShare` 0,2 (antes `SafeReviveHealthShare` 0,5), `CampfireWakeSeconds` 30, `DragSpeedFactor` 0,4, `DragDistance` 1,2 m, `DragGrabAngle` 70 grados, alcance de F y de la fogata `InteractRange` 2,5 m (soltar solo si una pared lo deja a 3,75 m), `Guild.InjuryDays` 2, `Guild.DownedBonusShare` 0,5, botón de modo 200 px.

## Recursos separados: Resistencia, Vigor, Maná y pociones (2026-11-27, chat de recursos, commit 9614204)

- **Estado**: compilada y probada. EditMode 926: 925 en verde, 1 omitida. PlayMode `ArenaTests`, `ArenaBossGearTests`, `OutingArenaTests`, `OutingCaveTests`, `ForestOutingTests` y `GuildGateTests`: 85 de 85. Después se tocó solo el color de la barra de Vigor y el ancho del costo (compila y captura `galeria/combate/hud_recursos.png`, Guerrero a 1920×1080). **Sin probar**: nada jugado a mano; el resto de PlayMode; el HUD de lanzadores, Luchador y Tirador con ballesta de repetición; otras resoluciones.
- **Ya estaba construido** (2026-11-24): Alerta 5 s, vida 0,5 %/s (0,15 % en Alerta), Descansar (X) ×2.
- **Archivos**: `Core/Stats.cs`, `Combat.cs`, `Skills.cs`, `Enemies.cs`, `Rest.cs`, `StatSheet.cs`; `Game/ArenaPlayer.cs`, `ArenaEnemy.cs`, `ArenaBootstrap.Hud.cs`, `ArenaBootstrap.Stats.cs`, `DisplayText.cs`, `HiddenStatText.cs`, `GuildBootstrap.ClassChoice.cs`, `GuildBootstrap.InventoryStats.cs`; pruebas (`ResourceTests.cs` nuevo). Sin cambio de guardado.
- **Qué probar jugando (K)**: barra naranja (Resistencia) y violeta (Vigor) en Guerrero, Caballero, Ladrón y Tirador; cuánto aguanta cada uno spameando habilidades y cómo se siente el 4/s; quedarse sin Resistencia con arco y ballesta; Hechicero, Brujo y Sanador sin maná en una pelea larga, y descansar (X) después; botones de poción en el panel C; compañeros lanzadores (¿se quedan secos?); Segundo Aliento (ahora da Vigor).
- **En el código** `Vigor` es la Resistencia y `SkillVigor` es el Vigor.
- **Números** (antes → ahora):
  - Resistencia: máximo 80 + 2·CON → **100 + 1 por nivel**; regeneración 40 + 0,2·CON → **42/s fija** tras 0,8 s.
  - Vigor (nuevo): **100**; **4/s** tras **1,5 s** sin gastar; **×2 fuera de Alerta**; descansando ×2 más (16/s).
  - Maná: máximo 80 + 2·INT → **150 + 2·INT + 1,5 por nivel**; regeneración 10 + 0,25·SAB → **0,5 + 0,02·SAB/s en Alerta** y **2 + 0,05·SAB/s fuera**; descansando ×2.
  - Costos de Vigor ×2,5: Guerrero 15/15/15/25/40 → **40/40/40/60/100**; Caballero 10/10/20/25/15 → **25/25/50/60/40**; Ladrón 10/10/10/20/25 → **25/25/25/50/60**; Tirador 20/20/15/15/30 → **50/50/40/40/75**. Maná y Ki sin cambios. La pausa extra de 1,5 s tras una habilidad queda solo para el maná.
  - Flecha 0 → **6** de Resistencia; virote de repetición 0 → **2**; igual el tiro cargado; sin Resistencia no se dispara. Enemigos y compañeros disparan gratis.
  - Pociones: maná **40 %** del máximo; vigor **+50** (`PotionRules`).
  - Segundo Aliento: sus 50 van al Vigor. Respiro sigue sobre la Resistencia.
  - Estadísticas ocultas del grupo B (sin ninguna fuente todavía): vida, resistencia, vigor y maná máximos, las tres regeneraciones, costo y enfriamiento. Sin topes nuevos.
  - HUD: barra de Vigor violeta (0,68, 0,42, 0,95); ancho del costo 44 px.

## Oficios, tanda 1: un nivel por trabajo secundario (2026-11-27, probada en pruebas)
- **Estado**: compilada y probada. EditMode 928: 927 en verde, 1 omitida. Página «Atributos» (1280×720 y 1920×1080) y ficha del NPC (1280×720) revisadas en captura. PlayMode `OutingCaveTests` y `OutingArenaTests`: 36 de 36.
- **Archivos**: `Core/Gathering.cs`, `Model.cs`, `Guild.cs`, `Guild.Town.cs`, `Save.cs`; `Game/DisplayText.cs`, `GuildBootstrap*.cs`, `ArenaBootstrap*.cs`.
- **Qué probar jugando**: cargar una partida vieja (el nivel de recolección pasa a Minero); minar en la cueva y ver el aviso «Minero nivel N»; después de unos días, ficha de un NPC (fila «Oficios»).
- **Números nuevos**: 2 de experiencia por unidad traída por un NPC (`GatherTuning.XpPerHauledUnit`); curva sin cambios.

## Oficios, tanda 2: Mostrador de Tienda y libro de Cocinero (2026-11-27, probada en pruebas)
- **Estado**: compilada y probada. EditMode completo 937: 932 en verde, 1 omitida y 4 en rojo por la recepcionista mal contratada en las pruebas; corregidas, `ShowcaseTests` y `WeaponSaleTests` 24 de 24. PlayMode `SaveLoadTests`, `TownPlayTests` y `GuildSimulationTests`: 31 de 32; roja `GuildRunsADayAndANightAndTheLoopKeepsMoving` (trabados en la fila), ya en rojo desde el 26 (`ESTADO.md`). Mostrador, sus tres pestañas, su lugar y la página «Atributos» revisados en captura a 1280×720.
- **Archivos**: nuevos `Core/Showcase.cs`, `Game/GuildBootstrap.ShowcaseMenu.cs`, `Tests/ShowcaseTests.cs`; cambios en `Core/` (guardado 57) y `GuildBootstrap*.cs`; `Narrativa.json` (trigo, libro, cantimplora).
- **Qué probar jugando**: cargar una partida con mostrador comprado (devuelve su costo) y una sin él (aparece al lado de recepción); en construcción, moverlo; E en el mostrador como Jefe y como Aventurero; comprar y leer el libro (doble clic en la mochila); «Armas en venta».
- **Números nuevos**: libro 1 p de costo y 2 p de venta; cantimplora 20 c y 40 c, hasta 3; recursos a 125 % del precio del día de costo y el doble de venta; trigo 4 c base; 25 % de los NPC quiere cocinar y compra con el doble del precio.

## Antes del primer streamer: trabas, moderación, tamaño de texto y avisos (2026-11-27, chat streamer)
- **Estado**: commits `c4b2a76`, `7991fb3`, `79ba51b`, `860163f`, `e9bbb94`. En el editor: EditMode completo 949 en verde y 1 omitida; PlayMode `PopulationTests`, `TownPlayTests`, `ViewerChatTests`, `ModerationAndNoticesTests`, `OneHourTests`, `GuildSimulationTests` (la prueba del día y la noche), `GuildGate`, `GuildHall`, `BoardFlow`, `SocialChat`, `SoloCompany`, `SaveLoad`, `InjuredBoard`, `AdventurerModeFlow`, `MainMenuCreatorFlow` y `ClassCrystalFlow` en verde. No se corrieron arena, salidas ni galerías. Nada jugado a mano ni visto en 1280×720.
- **Pruebas en rojo del 2026-11-26, causas**: en el editor abierto las pruebas usaban el menú de inicio y los gráficos del jugador (silueta a 100 m); un cuadro lento a velocidad ×20 saltaba hasta 6,7 s de juego (recepcionista «40 s», globo, `!grupo`); expectativas viejas (farol de maná al final del catálogo, kit inicial de 1 de plata); partidas de prueba sin el tutorial marcado como hecho (golpear puertas); la casa sólida se destruye al final del cuadro; la fila «trabada» era la paciencia que crece con la posición (regla del 2026-11-21) y la simulación no contaba los encargos «Parcial». **Arreglo en el juego**: F en construir no cambiaba el estilo de una casa abierta si el rayo daba en su puerta.
- **Expectativas de prueba cambiadas**: esperar al portón o volver al salón 60 s → 120 s (se camina unos 75 s); esperando en la fila 280 s → 420 s en la simulación del día y la noche.
- **Prueba nueva**: `OneHourTests` (una hora de juego, 6 espectadores mandando comandos y el Jefe en el mostrador; falla si alguien queda más de 280 s en un estado). Pasó.
- **Visto una vez y no repetido**: en 1 de 3 corridas de la simulación el Jefe apretó E 43 veces y se aprobaron 42; las otras dos coincidieron.
- **Qué probar a mano**: con el chat simulado (F2, usuario `jefe` o `mod` cuenta como moderador): `!quitar @nombre` con el aventurero en el salón, en la fila y de misión; `!renombrar @nombre otro` y mirar cartel de carpa, registro y muro; `!globos off` / `on` y el interruptor en Opciones. Mirando a un espectador con E: N renombra, X dos veces quita. Opciones → Interfaz → Tamaño del texto en 1280×720 (revisar inventario, menú del Jefe, almacén, tienda, mostrador y tablón en «Muy grande»: pueden quedar apretados). Ver el aviso al volver y al morir un aventurero de espectador. Con un canal real: que un moderador de Twitch sea reconocido.
- **Sabido**: quien es quitado puede volver a `!invocar` al reiniciar el juego (la lista no se guarda).
- **Guardado 58**: nombre de chat original de los renombrados (`AdventurerData.ChatName`).
- **Números nuevos**: tamaño de texto Normal 1,0, Grande 1,25, Muy grande 1,5; escala mínima de la interfaz 0,85 → **1,0** (más grande en 720p); aviso `NoticeSeconds` 5 s, `MaxWaitingNotices` 6, `NoticeFontScale` 1,35, ancho máximo 680 px. Pruebas: `MaxTestFrameSeconds` 0,05; `GateWalkSeconds` 120; `MaxSecondsInLine` 420; `OneHourTests` 3600 s a ×20, mínimo 20 aprobaciones.
- **Placa de video**: Unity se cayó a las 06:42 con un error d3d12 mientras corría una simulación larga en el editor (causa sin confirmar). `OneHourTests` no dibuja la cámara y después las simulaciones corrieron sin caídas. Si le pasa al streamer jugando, bajar gráficos y anotar el log.

## Encargos, tanda 4b: del tablón al bosque (2026-11-27, probada en pruebas; falta jugarla a mano)

- **Cómo probar (Jefe)**: en el tablón, «Tomar» un encargo F de bosque y salir por el portón solo, o antes hablar con hasta 2 e invitarlos (también sirve **O**). Mantener E para juntar, E en la entrada para volver, **Enter** en el resultado.
- **Cómo probar (Aventurero)**: «Tomar» en el tablón, invitar con R si se quiere, entrar en la plaza, fila del mostrador y portón.
- **Revisar**: textos del cartel al pasar el mouse, resumen de vuelta y que K devuelva el contrato.

## Oficios, tanda 3: vender el almacén y tasación obligatoria (2026-11-27, probada en pruebas)
- **Estado**: compilada y probada en el editor. EditMode completo 960: 956 en verde, 1 omitida y 3 en rojo por expectativas viejas (versión de guardado en dos pruebas; una llenaba la lista de venta con armas al azar, ahora Comunes); corregidas, las 6 clases afectadas 79 de 79. PlayMode `SaveLoadTests`, `TownPlayTests` y `GuildSimulationTests`: 31 de 31. «Del gremio», «Tasación» y almacén revisados en captura a 1280×720 y en la medida equivalente al texto «Muy grande».
- **Archivos**: `Core/Guild.cs`, `Guild.Town.cs`, `Guild.Day.cs`, `Save.cs` (guardado 59), `Weapon.cs`; `Game/GuildBootstrap*.cs`, `GearText.cs`, `DisplayText.cs`.
- **Qué probar jugando**: cargar una partida con vitrinas (vuelve la plata, la mercadería queda listada); E en el mostrador: poner un recurso «En venta», cambiar su precio, «Poner armas a la venta»; con un arma Rara sin tasar, ver que no muestra efectos y que «A la venta» está apagado; tasarla; como Aventurero comprar recursos y un arma. No se abrió ninguna pantalla a mano.
- **Números**: lista de venta de armas 40 (era 10 más 5 por vitrina); precio inicial de un recurso listado el del día más 25 %; cada − o + mueve 5 % del precio del día (mínimo 1 c); ventana 840 × 540.

## Invitación de un NPC al aventurero, tanda 106 (2026-11-27, probada en pruebas; falta jugarla a mano)

- **Cómo probar**: partida de Aventurero, estar en el salón o la plaza mientras un NPC arma grupo para una mazmorra de tu rango; **F** acepta, **X** rechaza. Al aceptar: esperar a que el grupo esté completo, ir a la plaza, el líder pide el permiso y salir por el portón.
- **Probado**: PlayMode `AdventurerModeFlowTests`, `ErrandBoardFlowTests` y `GuildGateTests` 26/26; EditMode `AdventurerModeTests` 12/12; en el editor, el cartel y el aviso de que te sumaste mirados en pantalla.
- **Sin probar**: cuánto tarda en aparecer en una partida normal, el clic en los botones, que el líder deje el grupo, no llegar a la plaza y que se cansen en la fila.

## Encargos, tanda 4c: tala y lobos (2026-11-27, probada en pruebas; falta jugarla a mano)

- **Cómo probar**: en un encargo de bosque (o K y J en la arena), mantener **E** junto a un árbol sin objetos cerca. Moverse, recibir daño o soltar E corta.
- **Revisar**: que el árbol quede como tocón, que el bosque se vea igual que antes, y cuántos lobos vienen y desde dónde.

## Oficios, tanda 4: pozo, cantimploras y fogatas (2026-11-27, probada en pruebas; falta jugarla a mano)
- **Estado**: compilada en el editor. EditMode 228 de 228 en las clases del tema. PlayMode `SaveLoadTests`, `TownPlayTests`, `GuildSimulationTests` y `LongGameTests.OldSavesLoadAndPlay`: 32 de 32. Commit `c409f34`.
- **Qué probar jugando**: E junto al pozo con cantimploras vacías y sin ninguna; comprar hasta 3 en el mostrador; ver a un NPC con sed ir al pozo; mirar las dos fogatas (plaza y campamento) de día y de noche; ficha de un NPC (cantimploras llenas y vacías); cargar una partida vieja. Nada se abrió a mano ni se miró en captura; el viaje del NPC al pozo no tiene prueba de juego.
- **Números**: beber 50 de sed (antes 45); se bebe por debajo de 50; 1 cantimplora llena al llegar; máximo 3 entre llenas y vacías; cantimplora 40 c (la Corona cobra 20 c); punto del pozo 1,5 m al este (± 0,6 m); alcance del jugador 2,2 m; fogata de la plaza en x 4,0 y 2,6 m al norte del centro, radio libre 2,2 m (construcción exterior 0,35); luz de fogata a 0,5 m, alcance 6, intensidad 1,5; sin cuadrícula de carpas, fogata del campamento a 3 m de la primera.

## Oficios, tanda 5: cocinero y pan (2026-11-27, probada en pruebas; falta jugarla a mano)
- **Estado**: compilada en el editor. EditMode 382 de 382 en las clases del tema (ya con el cambio de colisiones). PlayMode con el código final: `LongGameTests` y `SaveLoadTests` 4 de 4; `ViewerChatTests`, `BoardFlowTests`, `TownPlayTests` y `GuildSimulationTests` 41 de 45. **En rojo**: `TownPlayTests.FinishedTrainingGroundHosts…` (falla también sola; pasaba con esta tanda antes del cambio de colisiones, que hace entrar al campo por la puerta de la cerca: causa probable, sin comprobar); `FinishedParkHosts…` y `FinishedTempleHosts…` (fallaron en la corrida larga y pasaron solas); `ViewerChatTests.ViewersSummonCommandTheirAdventurers…` no pasó con el código final (esta vez en el aviso de «construir más mesas», antes por no ganar una mazmorra a tiempo; pasó 1 de 5 corridas, esa con una variante después deshecha): no está descartado que sea de esta tanda. En `LongGameTests` los cocineros arrancan con 60 de trigo porque esa partida no tiene recepcionista. Commit `cab7d25`.
- **Qué probar jugando**: leer el Libro de Cocinero, comprar trigo y E en una fogata (alejarse cancela); ficha de un NPC: «Ofrecer pan» y como Aventurero «Comprar pan», revisar que el botón se lea entero a 1280×720 con la interfaz «Muy grande»; ver a un cocinero NPC hornear; con parcela de comercio, la tienda «Comida»; que nadie pase hambre en varios días; cuánto cambia la caja del gremio sin el pan de la recepción. Nada se abrió a mano.
- **Números**: 2 panes al llegar; 6 s y 10 de experiencia por pan; 3 trigos por pan (precio base del trigo 2 c); el cocinero guarda 2, hornea hasta 6, compra 9 de trigo; 2 NPC cocineros al empezar; pan 30 c mano a mano y en tienda (precio base 20); parado a 1,35 m de la fogata; alcance del jugador 2,5 m; la tienda llena su lista de venta hasta 15 unidades en total.

## Compras y ventas en el Mostrador de Tienda (2026-11-27, probada en pruebas; falta jugarla a mano)
- **Estado**: compilada en el editor (commit `8ebb057`). EditMode 208 de 208 en las clases del tema. PlayMode `TownPlayTests`, `SaveLoadTests`, `SocialChatTests`, `GuildSimulationTests`, `BoardFlowTests`, `ViewerChatTests` y `LongGameTests`: 50 de 51, con la prueba nueva de vender en el mostrador. En rojo `ViewerChatTests.ViewersSummonCommandTheirAdventurers…`, que ya fallaba a ratos (espera ganar una mazmorra a tiempo; se pasó por 0,4 s).
- **Qué probar jugando**: sin recepcionista, esperar a que alguien se pare delante del Mostrador de Tienda («Quiero comprar» / «Quiero vender»), E, aceptar y rechazar, R y Esc; con la caja en cero y con el almacén lleno; mover el mostrador con alguien esperando (y pegarlo a una pared: no se revisó); contratar recepcionista con un pedido pendiente; leer los botones a 1280×720 con la interfaz «Muy grande»; ver si se amontonan pedidos y si el gremio junta recursos para vender a la Corona.
- **Números**: espera 180 s; vuelve a pedir a los 0,5 días de juego; se para a 1,45 m del mostrador.

## Encargos, pradera caminable (2026-11-28, probada en pruebas; falta jugarla a mano)

- **Cómo probar**: en la arena, **K** y después **M**; o tomar del tablón un encargo F que salga en pradera.
- **Revisar**: subir y bajar lomas sin temblor, flechas hacia arriba y hacia abajo, esconderse en la hierba alta, que los barrancos se entiendan, niebla y horizonte.

## Encargos, un solo estilo 2K (2026-11-30, probada en pruebas; falta jugarla a mano)

- **Cómo probar**: en la arena, **K** y después **J** (bosque), **M** (pradera) o **L** (cripta).
- **Revisar**: cajas, barriles y fogatas apoyados en el suelo; objetos de encargo fáciles de encontrar entre el pasto; el cofre de la reliquia; rocas de los barrancos (se ven rojizas); techo de la cripta; fluidez.

## Encargos con verbos nuevos (2026-12-02, probados en pruebas; falta jugarlos a mano)

- **Cómo probar**: tomar del tablón «Ovejas sueltas…», «Viajeros secuestrados…», «Cercas rotas…» o «Huellas en el…» (aparecen al azar entre los encargos de rango F).
- **Revisar**: que las ovejas se dejen arrear caminando detrás y entren al corral; abrir una jaula con E; arreglar una cerca con un tronco en mano (sin tronco avisa); encontrar las pistas en el pasto y que el aviso de dirección sirva; el pago al volver.

## Encargos con verbos nuevos, tanda 2 (2026-12-02, probados en pruebas; falta jugarlos a mano)

- **Cómo probar**: del tablón, «Defensa del molino…», «Lobos contra el aprisco…», «Escolta hasta las granjas…», «Escolta hasta el río…», «¿Quién roba las ovejas…?» o «¿Quién envenenó el pozo…?».
- **Revisar**: que la defensa arranque con E y las oleadas lleguen al portón; que el mercader espere y siga el camino; que las pistas se lean y la elección de culpable aparezca al final; el pago al acertar y al errar.

## Encargos de rango E (2026-12-02, probados en pruebas; falta jugarlos a mano)

- **Cómo probar**: con el gremio en rango E, del tablón: «Rebaño acosado», «Jaulas custodiadas», «Escolta por el bosque», «Defensa del granero», «Pajar quemado» u otro de rango E.
- **Revisar**: que la élite se vea y se lea su nombre; que la oveja caiga al morder un lobo y el encargo salga parcial; que la emboscada vaya hacia el mercader; que la última oleada traiga la élite; que con 4 sospechosos se pueda deducir el culpable.

## Verbos nuevos de rango E (2026-12-02, probados en pruebas; falta jugarlos a mano)

- **Cómo probar**: con el gremio en rango E, del tablón: «Guaridas de lobos», «Charcos de limo», «La bestia de la oreja partida», «Lobo cebado», «Contrabandistas del cuerno», «Despensa de duendes», «Remedio a tiempo» o «Torta de bodas» (los títulos varían).
- **Revisar**: que los nidos dejen de soltar enemigos al quemarlos; que la bestia huya y se vea el rastro de sangre; que el corredor llegue al cuerno y vengan refuerzos, y que romper el cuerno lo evite; que la caja vaya más lenta, se rompa con 3 golpes y el reloj se vea.

## Mejoras de encargos de rango E (2026-12-02, probadas en pruebas; falta jugarlas a mano)

- **Cómo probar**: los mismos encargos de rango E de arriba. Hoja `galeria/encargos_mejoras_rango_e_antes_despues.jpg`.
- **Revisar**: que el centinela del campamento llegue derecho al cuerno sin quedarse pegado a un tronco (ahora sigue el camino por celdas); que la caja se lleve a la altura del pecho (los brazos todavía no la abrazan: eso es del chat de animación); que el charco de limo se vea como barro mojado con limo y sin costuras; que la sangre de la bestia y de las huellas se vea como salpicadura y no como discos rojos.
- **Hierba que se sacude** (2026-12-03): en la pradera (ovejas acosadas), acercarse a un pastizal alto y mirar: algunas manchas de hierba se sacuden cada pocos segundos con un roce. Unas son lobos dormidos (al acercarse, despiertan), otras botín. Revisar que se distinga del viento, que no canse el sonido y que la mancha no delate de más. GIF `galeria/encargos_hierba_se_mueve.gif`.
- **Animales de caza** (2026-12-03): en un encargo de pradera o bosque, buscar ciervos, conejos, ovejas monteses o jabalíes pastando lejos de la entrada. Acercarse: huyen (el conejo a la hierba alta). Pegarle a un jabalí: se da vuelta y ataca. Matar uno y mantener E sobre el cuerpo («Despellejando…»): cuero o lana al volver al gremio; probar las recetas comunes nuevas del curtidor (cuero) y del sastre (lana). Revisar si los cuerpos se ven bien andando y corriendo. Foto `galeria/caza_animales.jpg`.
- **Lobos cazadores** (2026-12-06): en un encargo con lobos, buscar uno suelto que camina por el mapa. Mirarlo desde lejos: si ve un ciervo o una oveja, lo persigue, lo mata (sale «Un lobo cazó: …») y come con la cabeza baja. Acercarse: te ve, deja la presa y pelea. Probar robarle el cuerpo para despellejarlo, y que no moleste en encargos sin lobos. Foto `galeria/caza_lobo.jpg`.
- **Cuevas de lobos** (2026-12-06): en bosque y pradera, buscar el peñasco con boca oscura y huesos, lejos de la entrada y al borde del mapa. Los lobos del encargo deberían estar durmiendo cerca; el lobo cazador, después de comer, vuelve a la explanada. Mirar que no tape caminos, que se vea bien de frente y que no se vea fuera de lugar en la pradera con pendiente. Foto `galeria/caza_cueva.jpg`.
