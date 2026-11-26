# Revisión de Neon (solo lectura) del modo Aventurero, 2026-11-25

Hallazgos sin probar en Unity. El coordinador comprobó en el código el 1, el 2 y el 5. Se arreglan en la tanda 2.

Aquí tienes los hallazgos de la revisión de ambas funcionalidades (11 fallos reales, ordenados de mayor a menor gravedad):

---

### 1. En modo Aventurero, las salidas a mazmorra entregan pago, botín (incluidas menas) y experiencia de combate al Jefe/Gremio en lugar de a `PlayerAdventurer`
- **Ubicación**: [GuildBootstrap.PlayerAdventurer.cs:279](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.PlayerAdventurer.cs#L279), [GuildBootstrap.Outing.cs:410-416](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs#L410-L416), [GuildBootstrap.Outing.cs:530-611](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs#L530-L611), [Guild.cs:390-475](file:///E:/GremioAventureros/Juego/Assets/Scripts/Core/Guild.cs#L390-L475)
- **Escenario**: El jugador en modo Aventurero completa una mazmorra con dos compañeros NPC. `PreparePlayerOuting` crea `new Outing(mission, new[] { companions[0].Data, companions[1].Data }, ...)` omitiendo a `PlayerAdventurer`. Al volver con victoria: (a) `SettleOuting` reparte `mission.Reward` 50/50 solo entre los dos NPCs (`PlayerAdventurer.Copper` cobra `0`, aunque sus provisiones sí salieron de su bolsillo en `TakeContract`); (b) `ApplyOutingHaul` y `PayForCore` ingresan las monedas, armas, menas/recursos y pago del núcleo a `guild.Copper`/`guild.Stock`/`guild.Storage` en vez de al jugador; (c) `CollectBossExperience` llama a `guild.GainPlayerExperience`, que sube `guild.PlayerStats` pero nunca llama a `PlayerAdventurer.GainExperience`, dejando al `PlayerAdventurer` bloqueado en nivel 1 / rango F de por vida (sin poder ascender ni aceptar contratos de mayor rango vía `guild.CanAccept`) y sin generar afinidad (`Relate`) con sus compañeros.
- **Corrección**: Al liquidar una salida en `AdventurerMode`, incluir a `PlayerAdventurer` en el reparto del contrato y en `Relate`, entregar su parte de botín/cobre a `PlayerAdventurer.Copper` y `PlayerGear`, y sincronizar `PlayerAdventurer.GainExperience` desde `GainPlayerExperience` (como ya hace `GainPlayerGatheringExperience`).
- **Confianza**: `high`

---

### 2. En modo Aventurero, NPCs no invitados y espectadores (`!grupo`) se suman solos al grupo del jugador, saltándose `GroupInviteRules` y abortando la salida en el portón
- **Ubicación**: [GuildBootstrap.Recruit.cs:129-138](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Recruit.cs#L129-L138), [GuildBootstrap.cs:1478-1543](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L1478-L1543), [GuildBootstrap.Outing.cs:369-376](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs#L369-L376)
- **Escenario**: Tras tomar una mazmorra del tablón (`TakeContract`), el grupo queda en `PartyFormStage.Recruiting` con `party[0] == playerAvatar`. Mientras el jugador invita manualmente, cualquier NPC o espectador del chat (`!grupo`) que llega al tablón ejecuta `RequestMission`: `CanJoinFormingParty` devuelve `true` sin comprobar si lidera `playerAvatar` ni si `npc.IsViewer`, y `JoinParty` lo mete en el grupo del jugador sin invitación ni pasar por `GroupInviteRules`. Si se cuela un espectador (`ViewerId != null`), la recepcionista aprueba el grupo y lo asigna en `PreparePlayerOuting`, pero al cruzar el portón `StartPreparedOuting` falla `!OutingRules.CanJoin` (`OutingBlock.Viewer`), cancela la salida, devuelve el contrato al tablón y pide pulsar `O` (tecla deshabilitada en modo Aventurero).
- **Corrección**: Hacer que `CanJoinFormingParty` devuelva `false` cuando `party[0].PlayerAvatar` es verdadero (para que solo `InvitePlayerGroup` pueda añadir miembros al grupo del jugador).
- **Confianza**: `high`

---

### 3. `InviteBossGroup` bloquea o descarta silenciosamente el grupo del Jefe al invitar NPCs fuera de `Idle`/`Chatting`, con misión obsoleta o con una salida ya preparada
- **Ubicación**: [GuildBootstrap.PlayerAdventurer.cs:229-259](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.PlayerAdventurer.cs#L229-L259), [GuildBootstrap.Outing.cs:319-330](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs#L319-L330)
- **Escenario**:
  1. `InviteBossGroup` valida con `BusyReasonFor` ([GuildBootstrap.Recruit.cs:410-413](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Recruit.cs#L410-L413)), que admite `Strolling`, `Gathering`, `ToCounter`, `ToBoard` y `counterQueue`; el NPC responde `"¡Vamos!"`, entra en `outingPicked` y recibe `HoldFor(45f)` sin cambiar su estado `Current`. Si es el 1.º invitado, al invitar al 2.º la línea 233 lo purga silenciosamente (`Current is not (Idle or Chatting)`). Si es el 2.º, `ConfirmOuting()` hace `return` silencioso en `GuildBootstrap.Outing.cs:329` sin crear `PreparedOuting` ni vaciar `outingPicked`, dejando las invitaciones bloqueadas en `"Tu grupo ya está completo: salí por el portón"` con `PreparedOuting == null`.
  2. La línea 231 reutiliza `outingMission ?? inviteMission` sin comprobar que siga en `guild.Board` y `Available`: si otro NPC la reservó, expiró o cerró al amanecer, dos NPCs aceptan y `ConfirmOuting()` falla en silencio en la línea 323.
  3. Si ya existe `PreparedOuting`, sus escoltas están en `State.Escorting`, por lo que la línea 233 vacía `outingPicked` y permite invitar a otros NPCs y pisar la salida preparada.
- **Corrección**: Abortar `InviteBossGroup` si ya hay `PreparedOuting != null`, validar la misión elegida contra `AvailableOutingMissions()`, y exigir los mismos estados (`Idle`/`Chatting`) al invitar o pasar al NPC aceptado a `Idle` antes de llamar a `ConfirmOuting()`.
- **Confianza**: `high`

---

### 4. El Almacén del gremio es accesible en modo Aventurero (saqueo y gasto de la caja) y además es la única UI para fundir menas de la mochila
- **Ubicación**: [GuildBootstrap.StorageMenu.cs:43-49](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.StorageMenu.cs#L43-L49), [GuildBootstrap.StorageMenu.cs:484-577](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.StorageMenu.cs#L484-L577), [GuildBootstrap.Inventory.cs:986-1009](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Inventory.cs#L986-L1009), [GuildBootstrap.cs:596](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L596), [GuildBootstrap.cs:2493-2498](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L2493-L2498)
- **Escenario**: `StorageMenuOpen` no comprueba `BossRole`. En modo Aventurero, el jugador puede abrir `[ Almacén del gremio ]` con `E` para llevarse gratis armas y recursos del gremio (`A la mochila`), gastar `guild.Copper` tasando armas (`Tasar`/`Tasar todo`), vender existencias a la Corona, cambiar `ResourceUse`, poner/quitar armas a la venta y fundir `guild.Stock` (`SmeltStock`). Desde `Tab` también aparece `"Guardar en almacén"` ([GuildBootstrap.Inventory.cs:986-1009](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Inventory.cs#L986-L1009)) y acercarse al mostrador de tienda activa `guild.BossAtShop = true` ([GuildBootstrap.cs:596](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L596)). En sentido inverso, la pestaña `Fundición` de `StorageMenu` es la única forma de fundir menas de la `Mochila` (`PlayerGear.SmeltOre`), así que al restringir el almacén al Jefe el aventurero queda sin forma de fundir sus propias menas.
- **Corrección**: Restringir con `BossRole` la gestión del almacén del gremio (`StorageMenuOpen`, `Guardar en almacén`, `BossAtShop` y el prompt de `ActionTarget`), y ofrecer la fundición de `Mochila` (`PlayerGear.SmeltOre`) fuera del almacén del gremio (o mostrar solo la sección `Mochila` cuando `!BossRole`).
- **Confianza**: `high`

---

### 5. En modo Aventurero, pulsar `C` en el mostrador vende el stock del gremio a la Corona y el HUD muestra acciones de Jefe
- **Ubicación**: [GuildBootstrap.cs:678-679](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L678-L679), [GuildBootstrap.cs:2484-2492](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L2484-L2492)
- **Escenario**: En `Update`, `if (AtCounter && BossRole) Serve(keyboard); else if (AtCounter && keyboard.cKey.wasPressedThisFrame && guild.SaleValue > 0) SellResourcesToCrown();` — como `Serve` ya maneja `C` para el Jefe (línea 751), el `else if` se ejecuta únicamente cuando `!BossRole`, permitiendo al aventurero liquidar el stock del gremio a la Corona. Además, `ActionTarget` (`:2484-2492`) no verifica `BossRole` y muestra `E: Ponerse al mostrador` (sin efecto) y `C: Vender recursos a la Corona`.
- **Corrección**: Eliminar el `else if` de la línea 679 (o condicionarlo a `BossRole`) y añadir `&& BossRole` al bloque `AtCounterFacing` en `ActionTarget`.
- **Confianza**: `high`

---

### 6. En modo Aventurero, vitrinas, tiendas de NPCs y curación de cicatrices en el Templo operan sobre `guild.Copper` y `guild.Stock`
- **Ubicación**: [GuildBootstrap.CaseMenu.cs:88-97](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.CaseMenu.cs#L88-L97), [GuildBootstrap.ShopMenu.cs:56-62](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.ShopMenu.cs#L56-L62), [GuildBootstrap.ShopMenu.cs:151-174](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.ShopMenu.cs#L151-L174), [GuildBootstrap.InventoryExpression.cs:68-96](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.InventoryExpression.cs#L68-L96), [GuildBootstrap.cs:2506-2511](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L2506-L2511)
- **Escenario**: Sin chequeo de `BossRole`: (a) el aventurero puede pulsar `E` en cualquier vitrina del gremio (`CaseMenuOpen`) para cambiar recursos, precios y mejorar vitrinas con `guild.Copper`; (b) al comprar en la tienda de un NPC (`ShopMenuOpen`), `BuyFromShop` llama a `guild.BossBuysAtShop`, gastando `guild.Copper` y enviando lo comprado a `guild.Stock` en vez del dinero/mochila del aventurero; (c) en `Tab -> Expresividad`, curar cicatrices en el Templo descuenta `Guild.TempleCureCost` de `guild.Copper` en lugar de `PlayerAdventurer.Copper`.
- **Corrección**: Bloquear `CaseMenuOpen` y su entrada en `ActionTarget` cuando `!BossRole`; en `ShopMenu` y `CureBossScars`, cobrar de `PlayerAdventurer.Copper` (y entregar las compras de tienda a `PlayerGear`) cuando `AdventurerMode` esté activo.
- **Confianza**: `high`

---

### 7. En modo Aventurero nadie atiende las solicitudes de parcela (`CounterRequestKind.Plot`): los NPCs nunca compran casa y bloquean interacciones cerca del mostrador
- **Ubicación**: [GuildBootstrap.Town.cs:342-352](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Town.cs#L342-L352), [GuildBootstrap.Town.cs:470-524](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Town.cs#L470-L524), [GuildBootstrap.Day.cs:256-274](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Day.cs#L256-L274), [GuildBootstrap.cs:165](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L165), [GuildBootstrap.Contracts.cs:80](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Contracts.cs#L80)
- **Escenario**: Cuando un NPC ahorra para una parcela, `ShopForHomes` crea un `CounterRequestKind.Plot` y lo envía al mostrador. En modo Aventurero no hay Jefe y `FirstQueuedMissionRequest` ignora `Kind == Plot`, de modo que la recepcionista automática jamás tramita la venta: el NPC espera 180 s, caduca (`se cansó de esperar la parcela`) y repite el ciclo sin poder comprar nunca. Mientras espera, `ActivePlotRequest != null` vuelve `true` a `HasCounterRequest`, impidiendo abrir el tablón (`Contracts.cs:80`) o inspeccionar NPCs (`GuildBootstrap.cs:717`) cuando el jugador está dentro de `AtCounter`.
- **Corrección**: Hacer que en `AdventurerMode` la recepcionista automática tramite (o apruebe directamente) las solicitudes de parcela, y hacer que `HasCounterRequest` devuelva `false` cuando `!BossRole`.
- **Confianza**: `high`

---

### 8. `NewGameAsAdventurer` no se limpia al cancelar la confirmación o el creador, haciendo que «Partida nueva» desde Pausa inicie en modo Aventurero
- **Ubicación**: [GuildBootstrap.MainMenu.cs:238-243](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.MainMenu.cs#L238-L243), [GuildBootstrap.MainMenu.cs:287-288](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.MainMenu.cs#L287-L288), [GuildBootstrap.Creator.cs:561-579](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Creator.cs#L561-L579), [GuildBootstrap.Pause.cs:770-773](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Pause.cs#L770-L773)
- **Escenario**: Con una partida guardada (`loadedFromSave == true`), el jugador pulsa `"Nueva partida (Aventurero)"` (`NewGameAsAdventurer = true`), cancela pulsando `"No"` en la confirmación (o vuelve atrás desde el creador con `ReturnFromCreator`) y pulsa `"Continuar partida"`. La variable estática `NewGameAsAdventurer` permanece en `true`; si luego elige `Pausa -> Partida nueva -> Sí, empezar`, `ConfirmCreateCharacter` arranca en modo Aventurero en lugar de modo Jefe (contrario a lo previsto en `Creator.cs:610`).
- **Corrección**: Poner `NewGameAsAdventurer = false` al cancelar `DrawMainMenuConfirmNewGame`, en `ReturnFromCreator()` y al abrir el creador desde Pausa (`OpenCreator(fromPause: true)`).
- **Confianza**: `high`

---

### 9. El `ViewerId` del jugador (`"jugador"`) colisiona con `OnChat` y dispara respuestas de chat fantasma en `TellViewer`
- **Ubicación**: [Guild.Day.cs:377](file:///E:/GremioAventureros/Juego/Assets/Scripts/Core/Guild.Day.cs#L377), [GuildBootstrap.Chat.cs:88-102](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Chat.cs#L88-L102), [GuildBootstrap.Chat.cs:245-248](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Chat.cs#L245-L248)
- **Escenario**: `playerAvatar.Data.ViewerId` vale `"jugador"`. Si alguien en Twitch o en el chat simulado escribe con `userId == "jugador"`, `OnChat` selecciona `playerAvatar` y puede ejecutar `!parcela` (gastando `PlayerAdventurer.Copper`), `!estilo`, `!globo` o `!mision`/`!grupo`. Además, cada vez que `JoinParty`, `DisbandParty` o `DisbandFormingParty` toca al jugador, `TellViewer` detecta `a.ViewerId != null` y envía mensajes por chat dirigidos a `@<PlayerName>` diciendo `"al cerrarse, el Jefe decide"`.
- **Corrección**: Excluir `n.PlayerAvatar` (y `userId == Guild.PlayerViewerId`) en `OnChat`, y retornar en `TellViewer` cuando `a.ViewerId == Guild.PlayerViewerId`.
- **Confianza**: `high`

---

### 10. En el menú `E` de un NPC (`DrawNpcSheet`) falta «Invitar al grupo», y mientras la ficha está abierta `R` queda bloqueado
- **Ubicación**: [GuildBootstrap.PlayerAdventurer.cs:185-190](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.PlayerAdventurer.cs#L185-L190), [GuildBootstrap.cs:2333-2339](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L2333-L2339), [GuildBootstrap.cs:2534-2542](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L2534-L2542)
- **Escenario**: Al pulsar `E` mirando a un NPC se abre su ficha (`inspectedNpc = LookedAtNpc()`), que solo muestra los botones deshabilitados `"Llamar"`, `"Inventario"` y `"Hablar"` sin ninguna opción `"Invitar al grupo"`. Además, `TryInviteLookedAt` retorna inmediatamente si `inspectedNpc != null`, por lo que pulsar `R` con la ficha abierta tampoco invita al NPC.
- **Corrección**: Añadir un botón activo `"Invitar al grupo"` en `DrawAdventurerSheet` (cuando `npc != null && !npc.PlayerAvatar`) que llame a `InviteToGroup(npc)`, y permitir que `R` invite a `inspectedNpc` cuando la ficha está abierta.
- **Confianza**: `high`

---

### 11. `PreparePlayerOuting` deja a `playerAvatar` atascado en `State.Waiting` tras aprobar o anular una salida preparada
- **Ubicación**: [GuildBootstrap.PlayerAdventurer.cs:265-286](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.PlayerAdventurer.cs#L265-L286), [AdventurerNpc.cs:812-824](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/AdventurerNpc.cs#L812-L824)
- **Escenario**: Antes de aprobar, `playerAvatar` está en `State.Waiting` (`PartyWaitMode.AtCounter`). `PreparePlayerOuting` pasa los dos compañeros a `StartEscort`, pero nunca llama a `playerAvatar.Rest()`. Como `AdventurerNpc.StepAvatar()` preserva `State.Waiting` sin resetearlo, `playerAvatar` queda indefinidamente en `State.Waiting` tanto durante la escolta como si `PreparedOuting` se cancela al amanecer ([GuildBootstrap.Day.cs:41-48](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Day.cs#L41-L48)), al irse un compañero ([GuildBootstrap.cs:1330-1336](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.cs#L1330-L1336)) o al abortar en el portón ([GuildBootstrap.Outing.cs:355-376](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/GuildBootstrap.Outing.cs#L355-L376)).
- **Corrección**: Llamar a `playerAvatar.Rest()` en `PreparePlayerOuting` tras validar `companions.Count` y en cada ruta que anule `PreparedOuting` en modo Aventurero.
- **Confianza**: `medium`

---

*Nota sobre Recolección y Fundición ([Gathering.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Core/Gathering.cs), [Crafting.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Core/Crafting.cs), [BossGear.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Core/BossGear.cs), [Save.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Core/Save.cs) v49–v50, [ArenaBootstrap.Cave.cs](file:///E:/GremioAventureros/Juego/Assets/Scripts/Game/ArenaBootstrap.Cave.cs)):* no se encontraron fallos en la curva/nivel de recolección, conservación de experiencia tras derrota o abandono, cálculo de huecos en `BossGear.SmeltOre` ni migraciones v49/v50; los bugs reales que afectan a esta parte son los de acceso/aislamiento en `StorageMenu` (#4) y destino del botín minado en modo Aventurero (#1).
