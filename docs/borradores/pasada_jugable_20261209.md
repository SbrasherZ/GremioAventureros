# Pasada jugable, 2026-12-09

Hecha con el editor en modo juego (Unity MCP), partida nueva «Gremio de Prueba», Guerrero, rango F, 1918x924. Las capturas están en `Juego/Logs/mcp/` (se citan sin la carpeta). Las acciones se dispararon llamando a los mismos métodos que las teclas (mostrador, portón, Enter) y con un teclado y ratón virtuales para atacar y pulsar E. Marcado con (hook) lo que se hizo por un método de prueba o por trampa de estado.

## Problemas

1. **Entorno: el juego se rompió solo a mitad de la pasada.** Otra sesión guardó `HeavyArmour.*.cs` y los tests en pleno juego; Unity recompiló y recargó el dominio con el modo juego abierto. Quedó `GuildBootstrap.guild == null`, sin HUD y con `NullReferenceException` en cada cuadro. No es un fallo del juego, pero hay que evitar editar código con Unity en juego. Mi arreglo: preferencia del editor `ScriptCompilationDuringPlay = 1` (recompilar al salir del juego). Captura: `p1_estado.png`. Consola: `NullReferenceException` repetida (sin pila).
2. **`partida_1.json` ya estaba pisada antes de empezar.** Pesa 21 954 bytes, modificada a las 17:10, contra 76 950 bytes del respaldo `respaldo_20261209`. La preferencia `RanuraPartida` no existía, así que la partida nueva del coordinador guardó en la ranura 1. Yo la puse en la 2 (`PlayerPrefs RanuraPartida = 1`) antes de reiniciar. Hay que restaurar el respaldo a mano. Culpable: `GuildBootstrap.SaveSlots.cs` (`CurrentSaveSlot` por defecto 0) y `NewGame()`/`MoveToNewGameSlot` (no pasa por el selector de ranura si no hay partidas guardadas).
3. **Paso 1, mostrador.** El panel «Solicitud de encargo» / «Mostrador» tapa a la derecha el HUD «Habitantes … Parcelas libres … Límite» (queda «tantes 10») y pisa el cuadro «CHAT DE VIEWERS». Captura `p1_mostrador.png`, `p1_aprobado.png`, `p1_mostrador2.png`. Esperado: sin solapes. Sospecha: `GuildBootstrap.Counter.cs` (`CounterBarMaxWidth`, `CounterBarBottomMargin`), el HUD de habitantes en `GuildBootstrap.Town.cs` o `GuildBootstrap.cs`.
4. **Creador de personaje.** El HUD «Habitantes 10 · Parcelas libres · Límite» se ve por debajo de la botonera inferior (UI sobre UI, tenue). Captura `p0_creador.png`. Sospecha: el HUD de habitantes se dibuja también con `showCreator` (`GuildBootstrap.Creator.cs`, `OnGUI` del HUD).
5. **Mapa «Destinos» (portón).** Se filtran por los bordes restos del HUD de abajo a la izquierda (letras «C», «E» del chat) y quedan dos tercios de la hoja vacíos. Captura `p2_mapa.png`. Sospecha: `GuildBootstrap.Gate.cs` (`DrawDestinationMap`, el fondo no es opaco del todo) y el orden de dibujo del chat.
6. **Combate, equilibrio.** Un Lobo del bosque (48 de vida) le sacó al Jefe nivel 1 de 73 a 17 de vida en unos 10 s; el Jefe le hacía ~6 por golpe y la vigor llegó a 0/100 tras unos 6 golpes, así que no pudo rematarlo; tuve que curarlo con `Heal()` (trampa). Capturas `p3_golpe4.png`, `p3_muerte.png`. Esperado: un lobo de un encargo rango F ganable a nivel 1. Sospecha: constantes de `EnemyBodies`/`Enemies.cs` (daño del lobo) y coste de vigor del golpe ligero en `CombatTuning`/`ArenaPlayer`.
7. **Destello blanco raro en el golpe.** Al golpear apareció una silueta blanca humanoide con brazos en T y un arco blanco enorme que tapa media pantalla, y al cuadro siguiente era el lobo normal. Captura `p3_golpe2.png` (comparar con `p3_golpe3.png`). Sospecha: el destello de impacto del enemigo o el barrido del arma en `CombatFx.cs` (malla de fogonazo con el modelo equivocado) o el material «flash» de `ArenaEnemy`.
8. **Números de daño: no los vi.** En seis capturas durante el combate no aparece ningún número flotante de daño (sí «no se mueve», la barra de vida del lobo y la del Jefe). Puede ser por el momento de la captura. Capturas `p3_golpe*.png`, `p3_combate.png`. Sospecha: `CombatFx.cs` (números de daño) si no hay opción apagada.
9. **Aviso «Necesitás un hacha de leñador» sobre el suelo.** Sale en el centro de la pantalla mirando a tierra o a piedras, sin árbol apuntado (se vio en todas las capturas del combate). Esperado: solo al apuntar a un árbol. Capturas `p3_lobo.png`, `p3_kill.png`. Sospecha: `ArenaBootstrap.Forest.cs`, `NearestFellableTree()` y su aviso `NeedAxeLine` (cerca, no apuntado).
10. **Cartel del enemigo sobre el HUD.** La etiqueta «Lobo» y su barra se dibujan encima de la lista de objetivos de arriba a la derecha. Captura `p3_golpe4.png`. Sospecha: orden de dibujo de las etiquetas en `ArenaEnemy` frente a `ArenaBootstrap.Hud.cs`.
11. **Tienda de campaña del campamento de bandidos.** Tiene una placa negra plana que sobresale por delante de la entrada, como un cartón. Captura `p4_caja.png`. Sospecha: `ErrandSiteVisuals.cs` / `ArenaBootstrap.Forest.cs` (la tela de la entrada o el interior oscuro mal escalado).
12. **Monedas del bosque casi invisibles.** «Botin_monedas» es un puntito blanco entre la hierba; solo se sabe que está por el aviso «E: recoger las monedas». Captura `p4_monedas.png`. Sospecha: `ArenaBootstrap.Loot.cs` / el visual del botín de monedas (tamaño).
13. **Sin aviso al recoger monedas.** Al recoger las 3 monedas no vi texto flotante (la manzana sí mostró «+1 manzana», en verde sobre fondo claro, poco legible). Captura `p4_recogido.png` frente a `p4_caja2.png`. Sospecha: el aviso de recogida en `ArenaBootstrap.Loot.cs` y su color.
14. **Regreso al gremio.** Se aparece fuera del pueblo, en el camino, y la mitad inferior de la pantalla es una banda negra (sombra del muro o del portón) a las 09:48. Captura `p4_regreso.png`. Además tras Enter el panel de resumen del gremio no estaba abierto (`ReturnSummaryOpen == false`) aunque `ReturnSummaryText` tenía texto; puede que lo cerró el mismo Enter. Sospecha: `GuildBootstrap.Outing.cs` (cierre del resumen) y la sombra de `BuildGate`/muro en `GuildBootstrap.Gate.cs`.
15. **Texto del resumen de regreso.** La línea de compañeros dice solo «Ninguno.» sin encabezado cuando el Jefe fue solo. Se ve en `ReturnSummaryText`. Esperado: «Compañeros: ninguno» o no mostrar la línea. Sospecha: `returnCompanionLines` en `GuildBootstrap.Outing.cs`.
16. **HUD de habitantes inconsistente.** Durante la elección de clase decía «Habitantes 0» (`p0_clase2.png`) y justo después «Habitantes 10». Menor. Sospecha: `GuildBootstrap.Town.cs`.

Ya anotado por el coordinador, no repetido: título del menú, botón «Servidores» cortado, «CHAT DE VIEWERS» sin canal.

## Lo que sí funcionó

- Nueva partida: creador, menú de reino con nombre «Gremio de Prueba», cristal de vocación, elegir Guerrero y puntos iniciales. Sin errores de consola.
- Mostrador con un grupo esperando (en la primera partida): ficha de riesgo y botón Aprobar; la aprobación (hook `Approve`) dejó el aviso «Aprobado: Hebra Errante sale a …» y el siguiente de la cola.
- Salida: tomar el encargo «Madera y piedra del bosque de Roble Viejo» (hook `TakeContractAsBoss`), cruzar el portón (hook `CrossGateForTest`), mapa de destinos, Partir, escena Arena (bosque) con HUD y objetivos.
- Combate: el lobo me atacó, golpeé y lo maté, la vida y la vigor bajan y suben, aparece «Sangrado», «En alerta» y «Te vieron».
- Botín: monedas (+3 c) y caja (+1 manzana) se recogen con E; los objetivos (hook `TakeAllForestPickupsForTest`) quedaron 11/11 y 9/9; volver con E en la entrada; resumen «Cumplida · Paga: 94c»; el gremio cobró 19c, el Jefe +22 exp y +94c; la manzana llegó a la mochila (1/30 con la manzana en el inventario).
- Taller (pestaña Armaduras del almacén): con trampa de estado (Herrero nivel 1, 4 de mineral y 3 de carbón) fabricar un «Peto de hierro» de calidad 93 %: sube el oficio a nivel 2, gasta los materiales y lo deja en la mochila (se llamó `Guild.CraftArmour` directo, igual que el botón).

## Lo que NO pude probar

- **Guardar y cargar (paso 6).** El clasificador de permisos del modo auto denegó la llamada que ejecutaba `Save()` y miraba los archivos de partida. No intenté rodearlo. Falta probar guardar en la ranura 2 (ya es la actual), cargarla y comprobar nombre, cobre y objetos.
- Cargar la ranura 1 (prohibido a propósito).
- Caminar y mirar con teclas y ratón reales: moví al Jefe por teletransporte y `LookAt`; solo el ataque (clic) y E/Enter fueron entrada virtual.
- Bloqueo, parada, habilidades 1 a 5, esquiva, caer a 0 de vida, descanso. Despellejar al lobo y talar (el Jefe no tiene hacha).
- Mazmorra (cueva/cripta), encargo en grupo con compañeros, salida de noche, tutorial del Jefe (activé `SkipTutorialForTest`).
- Pulsar el botón «Fabricar» con el ratón (IMGUI), comprar el libro de oficio, la pestaña Fundición/Munición.
- Otras resoluciones: solo 1918x924 (las capturas salen a 900 px de ancho).
- El chat de viewers conectado, el menú de pausa y las opciones.

## Cambios que dejé en el editor (revisar)

- Preferencia del editor `ScriptCompilationDuringPlay = 1` (se borra al terminar).
- `PlayerPrefs.RanuraPartida = 1` (ranura 2); se borra al terminar para que vuelva a la ranura 1 por defecto.

## Pasada 2 (2026-12-09, noche): partida nueva en ranura 3, tres salidas por el portón, guardar y cargar

Hecha con el editor en modo juego (Unity MCP). Capturas en `Juego/Logs/mcp/` (prefijo `p2_`). Se dejó `RanuraPartida = 2` desde antes de entrar a jugar para que ningún guardado automático toque la ranura 1; `partida_1.json` quedó idéntica al respaldo (se comparó el hash) y `partida_3.json` se borró al final. Hooks usados: `StartNewWorld` por reflexión con `pendingNewGameSlot = 2`, cristal de clase (Guerrero), `TakeContractAsBoss`, `CrossGateForTest`, `ChooseDestinationForTest("dungeon")`, `TakeAllForestPickupsForTest`, `KillAllForestEnemiesForTest`, `ReturnFromForestForTest`, `DismissReturnSummaryForTest`, `Save()` y `LoadSaveSlot(2)`. Teclado y ratón reales: ninguno.

Resultado: las tres salidas (Plaga de slimes, Caja de herramientas extraviada, Despejar campamento de salteadores, todas en el bosque) cambiaron la escena a Arena y volvieron a SampleScene en unos segundos cada una. No hubo cuelgue ni error de consola (solo los avisos de siempre: nivel de calidad «Alto» y `Header` de materiales). Cobre 500 -> 518 -> 544 -> 564. Guardar en la ranura 3 y cargarla (`loadedFromSave = false` antes, para forzar la recarga de escena) devolvió nombre «Gremio Tres», 564 de cobre, los 10 aventureros y una espada Rara en el almacén, iguales.

Problemas:

1. **Cartel del portón contradictorio** (paso 3, tras volver, `p2_10_guardado.png`). El cuadro «Portón del pueblo» dice «E: Cerrar portón» y debajo «BLOQUEADO · Hablar con la guardia». Esperado: un solo estado coherente. Sospecha: `GuildBootstrap.Gate.cs` (texto del cuadro de acción del portón).
2. **Banda negra de sombra al volver** (pasos 2.1, 2.3, `p2_05_regreso1.png`, `p2_09_regreso3.png`). La mitad inferior de la pantalla es una sombra de las almenas del muro sobre el camino a las 15:04 a 15:09. Ya anotado en la pasada 1 (n.º 14); se repite en cada regreso.
3. **Aviso «Necesitas un hacha de leñador» sin árbol apuntado** (`p2_03_arena1.png`, `p2_06_arena2.png`). Se repite en el centro de la pantalla mirando al camino. Ya anotado (n.º 9).
4. **Menú principal: el marco corta «Salir»** (`p2_11_menu.png`). El borde inferior del cuadro de botones pasa por encima del botón «Salir». Menor. Sospecha: `GuildBootstrap.MainMenu.cs` (alto del cuadro).
5. **Registro «Partida cargada» en cada regreso del bosque** (`p2_09_regreso3.png`, cuadro «Sistema»). El regreso recarga el gremio y escribe «Partida cargada» como si el jugador hubiera cargado. Menor, confunde. Sospecha: `GuildBootstrap.cs` (carga al volver de una salida).
6. **Mapa «Destinos»** (`p2_02_mapa1.png`): sigue con dos tercios de hoja vacíos y los destinos «Otro pueblo» y «Bosque cercano» en «Próximamente»; el botón «Partir (Enter)» es un renglón sin forma de botón. Ya visto (n.º 5 de la pasada 1).

No probado: pulsar Enter/E reales en el resumen de regreso (usé el hook de cerrar), guardar desde el menú de pausa con el ratón, cargar desde «Cargar partida» del menú con otra ranura en juego, salida a una cueva o cripta, salida con compañeros y de noche. Cargar la misma ranura desde el menú con la partida en juego solo reanuda sin recargar la escena (`LoadSaveSlot` lo hace a propósito); eso no es un fallo.
