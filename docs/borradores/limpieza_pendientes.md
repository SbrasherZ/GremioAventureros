# Pasada de limpieza (2026-12-07): lo que queda

Resultado de revisar todo el código (Core, Game, Editor, pruebas) con 14 revisiones y 6 tandas de arreglos. Lo hecho está en `ESTADO.md` y `DECISIONES.md`. Acá queda lo que necesita una decisión del autor o no se pudo tocar.

## Decisiones del autor (no son fallos seguros)
**Decididas el 2026-12-08 y construidas el mismo día** (sesión «reglas de limpieza»; detalles y lo que puso la sesión en la fila «construidos» de DECISIONES): 1 compañeros por foco y defensa a ~15 m; 2 enemigos pierden interés y vuelven alertas; 3 sin atajos K ni N-N; 4 tope 20 en la beta; 5 quitar adorno lo guarda en el inventario; 6 encargo fallido vuelve la carta a «Aceptada»; 7 todo ,5 hacia arriba; 8 desempate fijo en mapas ya; 9 NPC esquivan con la forma real; 10 barras una vez por cuadro.

1. **Compañeros**: atacan al enemigo despierto más cercano en todo el mapa, sin radio ni línea de vista (`ArenaEnemy.cs` ~1395). Pueden irse lejos y traer una manada. ¿Radio máximo alrededor del jugador?
2. **Enemigos despiertos nunca se rinden**: siguen al jugador por todo el mapa y no vuelven a dormir (`ArenaEnemy.cs` ~1445-1521). ¿Que pierdan interés tras N segundos sin verlo?
3. **Teclas sin confirmación**: K abandona la salida al instante; N-N empieza partida nueva (con cartel de confirmación).
4. **Tope de nivel 20** (`BossExperience.MaxLevel`): con rango E (niveles 16-30) nadie llega a 30, así que por experiencia nadie asciende más allá de E. ¿Es el tope de la beta?
5. **Quitar un adorno pagado con materiales devuelve cobre** (`GuildBootstrap.Build.cs` ~653): truco para sacar dinero. ¿Devolver los materiales, o no devolver nada? Hay que guardar con qué se pagó cada pieza (sube el guardado).
6. **Encargo propio fallido**: devuelve la reserva pero la carta queda «Publicada» y no se puede volver a publicar. ¿Volver a «Aceptada»?
7. **Redondeo de precios**: armas y armaduras redondean ,5 al par (dos ejemplos: 2,5 → 2; 3,5 → 4); el resto del dinero redondea ,5 hacia arriba. ¿Unificar todo hacia arriba?
8. **Orden de azar entre sistemas**: varios generadores de mapa ordenan con empates sin desempate (`WolfDen.cs` ~105, `Meadow.cs` ~1539, `Cave.cs` ~6711, `Crypt.cs` ~1395). Hoy da el mismo mapa en el juego, pero en un servidor .NET podría dar otro. Arreglarlo cambia los mapas de las semillas actuales.
9. **Muebles con MeshCollider** (trabajo de otro chat en `Furniture.cs` ~211): los NPC solo esquivan `BoxCollider` (`CrowdMember.IsObstacle`), así que atravesarían esos muebles; además cocinar un MeshCollider por pieza alarga la carga del gremio.
10. **Barras de enemigos**: se dibujan dos veces por cuadro; para ahorrarlo hay que reajustar la velocidad con la que bajan.

## No tocado porque otro chat lo estaba editando
- `ArenaEnemy.cs`: bucles O(N²) por enemigo y cuadro; bloque de reinicio repetido en `Init`/`Restore`; posible `Player` nulo en `See`.
- `EnemyBodies.cs` / `HerdSheep.cs`: perfil de lana duplicado.
- `ArenaBootstrap.Forest.cs`: avisar cuando un mapa de bosque no valida (Core ya lo informa).
- `TownPlan.cs`: la regla de bandas abiertas está escrita dos veces.

## Pruebas que fallan por trabajo en curso de otros chats (2026-12-07)
- EditMode: `ArmouryTests` ×2 (armería), `FurnitureTests` ×2 (muebles de oficina: el cráneo de bestia va en la pared y la prueba lo pide en el piso; distribución inicial), `TownTests` (una carpa hundida 9 cm).
- PlayMode `SaveLoadTests.SavedGuildComesBack…`: el catálogo de construcción sumó muebles de oficina y exteriores (`GuildBootstrap.Build.cs`), así que los 6 giros de rueda de la prueba ya no caen en el barril sino en «Tablón de misiones».

## PlayMode en batch, 2026-12-08 (las 14 clases que faltaban)
Logs y resultados en `Juego/Logs/limpieza_<Clase>.xml/.log`. Ningún fallo viene de esta pasada.
- **En verde**: `AdventurerGalleryTests` 8/8, `MainMenuCreatorFlowTests` 3/3, `SheathArenaTests` 3/3, `StockingTests` 11/11, `CrowdPlayTests` 4/4, `SocialChatTests` 1/1.
- **`GuildGateTests` (cortada)**: tres intentos, los tres trabados en la misma prueba, `GateMapBlocksGreyedDestinations…StartsDungeonWhenChosen` (la que carga la mazmorra desde el portón): la clase entera llenó la memoria ahí; sola con las últimas 6, quedó colgada 45 min sin usar CPU tras «Misión lista»; la primera mitad se cortó por memoria (otros programas). Los cambios de esta pasada en ese camino (`GuildBootstrap.Gate.cs`: volver adentro si la salida se rechaza; `GuildBootstrap.Outing.cs`: O no se abre sobre otro menú) se revisaron y no lo explican. Falta: correrla sola en el editor o con la PC vacía.
- **`InterfaceGalleryTests`**: las 5 se saltan solas en batch («IMGUI is not drawn in batch mode»); solo corren en el editor.
- **Trabajo de otros chats sin commit**:
  - Grupo que se junta en la plaza tras aprobarse (solo el líder espera): `ViewerChatTests.RankCJobFormsParty…` espera la salida en 10 s (la prueba hermana ya se subió a 70 s); `GuildSimulationTests.GuildRunsADayAndANight…` («1 NPCs Waiting but the party has 2 and the line 0»: el control de la prueba aún pide a todos esperando).
  - Sillas: `TownPlayTests.BossCanSelectAFreePlot…` (E de pie junto al sillón ya no abre la Oficina; ahora hay que sentarse).
  - Puertas y diseño con F: `TownPlayTests.BossInBuildModeAndViewerWithEstilo…` (semilla de diseño distinta).
  - Mostrador de tienda con `AtShopCounterFacing`: `TownPlayTests.AnNpcAsksToSell…` (E detrás del mostrador ya no abre la nota de venta; la prueba no gira al Jefe hacia el mostrador).
  - Salidas de rango E (bandidos, lobos, `ArenaEnemy`): `ErrandVerbsOutingTests.RankEEscortOuting_AmbushFollowsTheMerchant` (emboscada a 15,5 m del mercader tras 20 s) y `RankEHerdOuting_SleepingWolfInTallGrass…` (3 matas que se sacuden donde esperaba 2).
  - Armaduras: `ArmourGalleryTests` 9/14 (codos de la guardia, tacón que se despega 21 mm, claves Sit de faldas al correr, piernas atravesando túnica y faldas).
- **Viejos, ya commiteados (antes de esta pasada)**:
  - Espectadores que van solos a la plaza (`ViewerSquareChance`, commit 67ab0743 del 12-03): `ViewerChatTests.ViewersSummon…AfterAReboot` («a loaded viewer's adventurer moved on its own») y `TownPlayTests.AViewerBuysAPlot…` («Ana left the hall… (Gathering)»).
  - Respuesta `!unirse` (mismo commit): `ViewerChatTests.ViewerBalloon…` pide «!invocar».
  - Llegadas pausadas (mismo commit): `NightGalleryTests.CaptureNightGallery` calcula la capacidad 30 con la fórmula vieja (da 10).

## Sin hacer por riesgo o costo
- Malla de colisión del terreno del pueblo (320k triángulos) se cocina al cargar el gremio: el jugador la pisa desde el primer cuadro.
- Importadores sin `GetVersion` (armas, iconos, props, cuevas): agregarlo reimporta todo en el editor.
- Duplicados en pruebas (montaje de entrada en 8 pruebas de salidas, armaduras, galerías): se pueden unificar en los fixtures que ya existen.
- Hash01 / Smoothstep / tablas de 8 direcciones repetidos en varios archivos.

## Fuera del commit (2026-12-08): arreglos de la pasada que dependen de trabajo ajeno sin commit
Quedan en el disco; entran con el commit del chat dueño de ese archivo.
- `AdventurerNpc.cs` (3 lugares): `guild.NpcsThisFrame()` en vez de `FindObjectsByType` (la lista por cuadro es de otro chat, en `GuildBootstrap.Town.cs`), y `NpcsThisFrame` pasado a `internal`.
- `ArenaBootstrap.Crypt.cs` (fundido de la cripta) y `ArenaBootstrap.Stats.cs` (panel de construcción): no devolver el control con el inventario o la acusación abiertos; usan `inventoryShown` del inventario en salidas (`ArenaBootstrap.Inventory.cs`, archivo nuevo de otro chat), igual que su parche.
- `Outing.cs`: `OutingHaul.AddChest` borrado por no usarse en el disco; en lo commiteado todavía lo usa `ArenaBootstrap.cs`, así que el commit lo conserva.
- `FigureClips.cs`: si no hay clip de silla, sentarse en el piso (la silla es del chat de sillas).
- Partes ajenas dentro de archivos de la pasada, no commiteadas: puertas (`DoorTurn`, guardado 78) en `Save.cs`, `Guild.Town.cs`, `Territory.cs` y las 17 pruebas de versión (en el commit dicen 77); armaduras en cofres en `Dungeon.cs`.
- Prueba propia corregida: `LetterErrandCleanupTests.AnOverdueLetterExpiresEvenWhileItsErrandIsAway` (antes pedía la regla descartada: la carta esperaba al grupo).
