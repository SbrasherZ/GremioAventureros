# Estado del proyecto

Actualizado: 2026-11-17 (noche). Es el punto de partida para retomar en una conversación nueva: con leer esto alcanza para seguir. Las decisiones con su motivo están en [DECISIONES.md](DECISIONES.md); lo que el autor tiene que contestar o mirar, en [borradores/pendientes_del_autor.md](borradores/pendientes_del_autor.md).

> **Si retomás sin Fable (Opus o agy): empezá por [PLAN_SIGUIENTE.md](PLAN_SIGUIENTE.md).** Tiene los próximos pasos en orden, con el encargo de cada uno listo para lanzar, lo que quedó sin verificar y las decisiones que faltan del autor.

## Para retomar: 2026-11-18 a la noche (lo más nuevo; lo de abajo es historia)

**Último commit: `9733436`** — director de mazmorra, cuevas generadas y caminables, detección y sigilo, cueva oscura con antorcha, y arreglos chicos (293 EditMode / 77 PlayMode en ese momento).

**SIN COMMIT (todo posterior a `9733436`), en este orden:**
1. **Roca de verdad en la cueva**: assets CC0 de Poly Haven en `Juego/Assets/Resources/Terceros/Cueva/` (106 MB; el autor no decidió aún si van al repo), forma curva de paredes, techo en herradura, faldón de cascotes, agua en lámina. Código en `Game/ArenaBootstrap.CaveMesh.cs` y `Editor/CaveAssetImport.cs`. En verde (293 / 85). **El autor todavía no miró el relieve nuevo**; la primera versión le pareció plana y artificial.
2. **Bioma del gremio y portón**: montañas lejanas en vez del anillo, camino principal de 140 m, portón medieval que se abre con E; la tecla O prepara la misión y se sale cruzando el portón. `Game/GuildBootstrap.Gate.cs`, `Territory.cs`, `PlayMode/GuildGateTests.cs`. En verde (293 / 90). Sin mirar por el autor.
3. **Salida completa** (encargo `docs/encargos/07_salida_completa.txt`, hecho por agy): los dos aventureros escoltan al Jefe, mapa «Destinos» al cruzar el portón (solo la mazmorra elegida; otro pueblo y bosque en gris), resumen de vuelta con bloque «Núcleo entregado a la Corona». **Suites: 294 EditMode en verde; PlayMode 94 de 95.** La única falla es `OutingArenaTests.NpcPartyPlaysDungeonsForTheAuthor` (la corrida larga de NPC en modo salas), que se pasó de su tope de 180 s. En las dos corridas anteriores de ese día pasó, y ya había fallado igual una vez cuando el armado de la cueva estaba lento: no se sabe si es que anda justo al límite o si algo del encargo 07 la enlenteció. Mirar cuánto tarda (atributo `duration` en `playmode.xml`) antes de tocar nada; no subir el tope sin entender la causa.

4. **Regla del núcleo, construida** (a mano, misma noche): al ganar una salida con `HasCore`, la Corona paga `Mission.Reward × Guild.CoreRewardShare` (0,5) a la caja (`Guild.PayForCore`); línea «Pago de la Corona por el núcleo» en el resumen. Atajo: ese pago va entero a la caja, sin retención por deuda. **Suites: 295 EditMode / 95 PlayMode en verde.**
5. **Causa de la falla de `NpcPartyPlaysDungeonsForTheAuthor`**: no era el encargo 07 (la prueba no usa gremio ni portón). Juega seis mazmorras a velocidad 3; según cuánto sobreviva el grupo suman de 400 a 560 s de juego, o sea 135 a 190 s reales, y el tope por defecto era 180 s (pasó con 154 s y con 151 s, falló con más de 180 s). Se le puso un tope propio de 360 s.

**Lo primero que hay que hacer al retomar** (los dos primeros puntos ya están hechos, ver 4 y 5):
- Confirmar las suites del punto 3 (o volver a correrlas).
- **Regla del núcleo (decidida por el autor, sin construir)**: la Corona paga por el núcleo entregado **la mitad del total de sueldos de la misión** (`Mission.Reward / 2`), al ganar una salida cuyo botín tiene `HasCore`. Hoy `GuildBootstrap.Outing.cs` muestra «Pago propio del núcleo: sin regla adicional todavía (+0)». Agregar la regla en `Core/Guild.cs` con una constante con nombre (mitad = 0,5), sumarla a la caja, mostrarla en el bloque de la Corona y ajustar la prueba `ReturningWonOutingWithCoreShowsCrownBlockAndAppliesExactRules`. Prestigio = Reputación (un solo valor; en pantalla «Prestigio»).
- Pedirle al autor el commit de todo, y la decisión sobre los 106 MB de assets.
- **Punto 2: el gremio como lugar, con lujo de detalle** (arte del edificio y muebles, muralla y pueblo, vegetación, sonido ambiente). El autor pidió que se le **escriba antes de empezar**: es el corazón del simulador. Mostrar enfoque con un ejemplo corto y esperar su sí.

**Reglas nuevas de trabajo de este día** (también en `CLAUDE.md` y en la memoria): assets descargados permitidos si son gratuitos y de uso comercial libre; arreglos de pocas líneas los hace la sesión a mano, lo grande va a agy; buscar y descargar lo hace un subagente Sonnet; `BatchMute.cs` silencia las corridas de prueba. agy a veces se corta con «a tool required the read_file permission» sin tocar nada: relanzar.

Plan detallado con todos los encargos: [PLAN_SIGUIENTE.md](PLAN_SIGUIENTE.md).

## (historia) Noche del 2026-11-18 (el autor se fue a dormir y pidió terminar la mazmorra y apagar la computadora)
**En commits** (todo probado a mano por el autor): duelo con habilidades (B), ataque en movimiento para todos, aliados en la arena (P), el gremio solo sortea Guerrero, Tirador y Hechicero, y la **salida del Jefe** (tecla O en el gremio: contrato + dos aventureros, pelea, vuelta y cobro). Último commit: dd1a79f.

**SIN COMMIT, hecho de noche sin el autor** (preguntarle antes de subirlo). Suites en verde: 267 de reglas y 61 en modo Play. Nada probado a mano.
- **Director de mazmorra** (`Core/Dungeon.cs`, `Core/DungeonLoot.cs`): arma la mazmorra según el grupo, el contrato y la semilla. Humor sorteado (benévolo, justo, duro, despiadado; más duro con el rango y con lo preparado que venga el grupo), forma de tensión (creciente, emboscada, oleadas, sin respiro, calma engañosa), presupuesto de enemigos, lugares seguros según el humor, refuerzos, jefe con pericia según rango y dificultad. Más castigo = más recompensa. Muestra de 24 mazmorras: `Juego/Logs/director_muestra.txt`.
- **Cofres**: 15 % tras una sala de combate (por el factor de recompensa del humor), rareza según el rango de la misión (tabla en `borradores/mazmorras_y_misiones.md`), contenido por tabla de datos: monedas, recursos no triviales o un arma. La madera de roble está marcada como trivial y no sale.
- **Rareza en los recursos**: los 27 de `Narrativa.json` llevan `Rarity` (asignada por la sesión según el precio; a revisar por el autor). Regla nueva: todo item o recurso nace con su rareza.
- **Botín por especie**: slime gel, goblin oreja, lobo piel, chamán chispa fatua, jefe insignia de clan.
- **Salas jugables**: la salida del Jefe ya no son tres oleadas sino las salas del director, en el mismo piso de la arena. Puerta al norte (roja cerrada, verde abierta), fogata (E: cura al grupo y levanta a los caídos a media vida, una vez), cofre (E), núcleo (mantener E 3 s: contrato cumplido). El botín vuelve al gremio solo si se gana; al morir o abandonar con K se pierde. Atajo: todas las salas usan el mismo piso, sin tamaño propio.
- **Prueba con NPC** (`NpcPartyPlaysDungeonsForTheAuthor`, informe en `Juego/Logs/mazmorra_prueba.txt` y `mazmorra_prueba_nivel8.txt`): tres aventureros solos (Guerrero, Tirador, Hechicero), sin el jugador, **pierden las seis mazmorras de rango F, a nivel 8 y a nivel 15**. El Guerrero recibe todo y cae primero; lo más lejos que llegan es al jefe. No se tocó el balance: lo decide el autor (ver abajo).

**Sumado el 2026-11-19, también SIN COMMIT** (276 pruebas de reglas y 61 en modo Play, en verde; nada de esto se juega todavía):
- **Cueva procedural, solo el mapa** (`Core/Cave.cs`): a partir del plan del director arma una cueva continua sobre una grilla de 1 m. Seis formas (columna, serpenteante, ramificada, anillo, espiral, caverna), tres anchuras, cuatro pendientes con altura por celda, tres espaciados (la extendida, de pasillos larguísimos, es rara a propósito), cuevas mineras con vetas de cobre, hierro y carbón, arroyo y pozas, biomas en manchas, rasgos a lo largo de los pasillos (ensanches, estalagmitas, rocas caídas, huesos, telarañas, charcos, puentes angostos) y lugares reservados para trampas y acertijos (marcas vacías). La conexión es una garantía: pasada final de reparación y, si no alcanza, se vuelve a sortear con otras posiciones; probado sobre 1.008 cuevas.
- **Vista previa fuera de Unity**: `dotnet run --project herramientas/cueva` dibuja las cuevas a PNG en `herramientas/cueva/salida/` (leyenda en su `LEEME.md`). Sirve con el editor abierto.
- **Salas secretas**: 20 % por mazmorra (más con director duro), selladas por una roca que se abre apretando, empujando o golpeando, con una pista cerca; adentro un cofre con ventaja o uno custodiado por un élite.
- **Élites** (`EliteKind` en `EnemySpec`): acorazado y veloz, entre esbirro y jefe; raros, máximo 2 por mazmorra.
- **Recursos nuevos con rareza**: mineral de cobre y carbón (comunes).
- **Sigue**: hacer la cueva caminable (geometría, límites, enemigos por cámara que persiguen); después oscuridad, antorcha, río, goteo y sonidos. Hasta entonces la salida del Jefe sigue usando las salas en el piso de la arena.
- Decisiones del 2026-11-19 en `DECISIONES.md`: la fogata la lleva el grupo, descansar sentado y emboscadas, la mazmorra como lugar continuo, bifurcaciones, no descartar variantes sino sumar, salas secretas y élites, trabajos de recolección y trabajos principales.

**Para decidir con el autor**:
- Dificultad: ¿está bien que un grupo de rango F sin el Jefe no pueda con una mazmorra F? Palancas: presupuesto base de rango F (hoy 60), algo de recuperación entre salas, un lugar seguro a mitad de camino, vida del jefe.
- Que el director tenga en cuenta el nivel real del grupo al fijar el presupuesto (hoy solo cuenta cuántos son y de qué clase).
- Qué significa 'la mitad de los sueldos' en el pago de la Corona por el núcleo (hoy el contrato paga como antes).
- Un compañero caído cobra su parte pero no gana experiencia ni botín.
- Abandonar pierde todo el botín juntado.
- Rarezas asignadas a los recursos y cuáles son triviales.
- Pendiente anotado y no construido: IA con conciencia de la pelea (`borradores/ia_enemigos.md`), trampas, agujeros, minijuegos, ajuste del director en vivo, guía de estilo de arte y cuerpo base único (`borradores/creacion_personaje.md`).

## Para retomar (escrito el 2026-11-18 al cerrar un chat largo)
**Cómo se trabaja ahora**: el código lo escribe `agy` (Antigravity CLI, Gemini 4 Hydrogen) con encargos en un archivo; la sesión principal revisa el diff y corre las pruebas directo, sin subagentes. Ver la sección de `agy` en `CLAUDE.md`. Subagentes Opus solo si `agy` no puede.

**Sin commit al cerrar** (el autor pidió que lo de `agy` se suba solo cuando él lo diga; preguntarle):
- Pesado desde arriba más fácil de elegir (`FlickThresholdVertical` 8°) y flecha ▼. Pruebas en verde.
- `herramientas/agy-permisos.json` y la sección de `agy` en `CLAUDE.md`.
- **Hechicero, 5 activas de maná puro** (Dardos Mágicos, Onda de Maná, Chispa del Foco, Orbe Arcano, Rayo de Maná), teclas 1-5 con el preset de Hechicero y un foco. 219 pruebas de reglas y 41 en modo Play, en verde. Sin probar a mano.
- **Hechicero, 8 pasivas** (Concentración, Lengua Ágil, Economía Arcana, Onda Larga, Mente Fría, Sobrecarga, Proyectil Extra, Canal Abierto), **tipos de habilidad** (pesada, desplazamiento, proyectil, mágica) y Brazo de Yunque y Pie Atento generalizados. Escrito por `agy`; 231 pruebas de reglas y 41 en modo Play, en verde. Sin probar a mano. A revisar con el autor: Economía Arcana cuenta impactos y no enemigos distintos (tres dardos al mismo enemigo devuelven maná); el proyectil extra de Chispa del Foco sale encima del original; **cambio no pedido**: un golpe ahora corta el casteo de cualquier habilidad con preparación, también Golpe Quebrantador del Guerrero (antes no); sin puntos en Canal Abierto el Hechicero no se mueve mientras castea.
- **Casteo** (2026-11-18): Canal Abierto a 50-70 %; un golpe común ya no corta el casteo, solo un ataque con `EnemyAttack.Interrupts` (ningún enemigo lo tiene) o salir volando; Mente Fría resiste esos ataques. 231 pruebas de reglas y 42 en modo Play, en verde. Sin probar a mano. Números de pasivas elegidos por `agy`, a confirmar: Concentración 3-15 %, Lengua Ágil 4-20 %, Onda Larga 5-25 %, Mente Fría 10-50 %.
- **Aprendiz de chamán goblin** (commit 4ef33ad): primer enemigo casteador, con bastón, maná, rayo básico y cargado y 2 de las 5 habilidades del Hechicero según su semilla (`EnemyCatalog.FromRecipe` convierte una receta en combo de enemigo). En la arena, F7. Sin probar a mano. Lleva 1 o 2 pasivas del Hechicero a rango 2 (de 7; sin Economía Arcana) y al aparecer el registro de la arena dice qué habilidades y pasivas tiene.
- **Regla de corte de casteo** (commit 7a3306b): golpe común no corta ninguna habilidad; empujón, lanzamiento, aplomo roto, parry o Electrocución cortan y devuelven recurso y enfriamiento; el silencio (`SkillEffectKind.Silence`, `EnemyAttack.Interrupts`) corta con pérdida. Ninguna habilidad del catálogo lleva silencio todavía. 236 pruebas de reglas y 48 en modo Play, en verde. Sin probar a mano.
- **Duelo con habilidades** (tecla B en la arena): dos NPC solo de Guerrero, Tirador o Hechicero que usan las cinco activas de su clase (mismas recetas, vía `FromRecipe`: costo, enfriamiento, embestida, mejoras propias, abanico, golpes repetidos en el suelo). El duelo de la V no cambia. Escrito por `agy`, una revisión de Argon con 6 defectos corregidos; 240 pruebas de reglas y 51 en modo Play, en verde. Sin probar a mano. Decisiones en las filas del 2026-11-18 de `DECISIONES.md`. Mapa de conocimiento en `graphify-out/` (sin commit, sin las capturas de `galeria`).

**Siguiente tanda, ya decidida por el autor**: decir "casteo" en vez de "preparación" en pantalla; conectar grimorio (costo) y orbe (tiempo de casteo) a las habilidades; aspecto del maná puro (translúcido tipo neblina con borde celeste, dardos con forma de dardo), una sola revisión visual.

**Decisiones que el autor todavía no contestó**:
- Puntos de pasiva = nivel − 1 y tope de rango por nivel (2 hasta el 9, 3 desde el 10, 4 desde el 20, 5 desde el 30), con un botón de "puntos de prueba" en la arena.
- Mano Rápida del Tirador se pisa con Carcaj Ligero: ¿cambiarla por Pulso Firme (más daño si mantienes el arco tensado 1 s)? ¿La sobrecarga usa la cuenta del tensado?
- Pasivas de regla (un solo rango): Tirador Móvil rehecha y Tiro Clavado; las del Guerrero.
- Guerrero: ¿Embestida de Hombro sube de 80 a 120 %? ¿Ojo para la Grieta se va?
- Dos pasivas generales que faltan (propuestas: Ojo Atento, Manos Firmes).
- Rayo de Maná: ¿haz que aparece un instante o proyectil que viaja?
- Arco: los enemigos toman postura de parry al ver tensar; no se pueden lanzar habilidades mientras se tensa.
- De la tanda de habilidades del Guerrero: costo completo de vigor, cancelación sin devolución, Sangrado de 4 o 6 s, Rompeguardias con arco.

**Sin probar a mano por el autor**: todo el Tirador (arco nuevo, 5 habilidades, pasivas), todo el Hechicero, Impulso, Sin Retroceso, el pesado contra guardia en duelos de NPC. Queda un `Debug.Log("[heavy]")` temporal en `ArenaPlayer` para cazar el pesado que sale antes.

**Faltan por hacer del paso de habilidades**: las otras cinco clases (Caballero, Luchador, Ladrón, Brujo, Sanador); que los NPC usen habilidades; zonas débiles en enemigos; munición.

## Lo más importante
- **Meta: una pre-beta jugable antes de que termine el mes pago de Claude del autor.** No puede pagar otro mes. El plan termina el **10 de diciembre de 2026**.
- **Cuidar los tokens.** Una tanda de código a la vez, y el autor la prueba antes de la siguiente. Nada de varios subagentes en paralelo ni esfuerzo alto sin pedido. Conversaciones cortas. Lo mecánico, con Sonnet.
- **Las ideas nuevas se anotan en `borradores/` y no se construyen**, salvo que sean parte de la porción de pre-beta.
- **El autor casi no probó lo construido el 2026-11-17.** Antes de sumar combate, tiene que jugar la arena (tecla K).

## Dónde estamos
Pre-alfa. Pruebas: 169 de reglas y 35 en modo Play, en verde. Todo está en commits.

Construido antes del 2026-11-17:
- Sala del gremio y 18 tipos de mueble procedurales; modo construcción.
- Aventureros NPC como figuras generadas, con clase, nivel (tope 100), rasgos, relaciones y arma en mano; grupos de hasta 4; misión de ascenso.
- 18 familias de armas procedurales, dos manos.
- Contratos diarios de la Corona, misiones nocturnas, rango del gremio, préstamos, recepcionista con políticas. Día de 24 minutos.
- Recursos con nombre que los aventureros venden al gremio; venta a la Corona o en vitrinas.
- Poblado: carpas, venta de parcelas, casas por etapas.
- Partes de misión narrados, muro de hazañas.
- Viewers desde un chat simulado (F2); guardado con migración (formato 8).
- Arena de combate en escena aparte (tecla K), con slime, goblin, lobo y jefe hobgoblin.

Construido el 2026-11-17, todo en la arena:
- **Disparo y magia**: sin autoapuntado; disparar no gasta vigor; maná para focos mágicos; varita, orbe y grimorio distintos. Arcos y ballestas no bloquean.
- **Peso y forcejeo**: peso en kilos (jugador 75 kg más equipo); una sola regla de empuje contra aplomo, en los dos sentidos y sin inmunidad para jefes; golpe de escudo; el peso afecta el paso rápido.
- **Golpes pesados**: mandan a volar según Fuerza, arma y carga; vuelo real, daño al chocar contra el borde, derribo y tiempo de levantarse por peso. El jugador elige el lado del pesado con un movimiento corto de cámara al cargar. Empuje según el arma (daga, estoque y lanza no empujan). Las armas penetrantes atraviesan y causan Sangrado leve. Bloquear un pesado exige mirar hacia su lado.
- **Parry**: solo contra pesados; cada enemigo cuerpo a cuerpo tiene un único pesado, sin indicador en pantalla.
- **IA de enemigos** (guía: [borradores/ia_enemigos.md](borradores/ia_enemigos.md)): pericia de 1 a 100, memoria corta de lo que hace el jugador, respuestas por hábito, finta del jugador, vigor propio que administran según su pericia. El escudo del jefe detiene disparos de frente y tiene una carga para acercarse.
- **Animación procedural**: codos, rodillas y tobillos con IK en goblins y jefe, pies plantados, inclinación al recibir golpes.
- **Estadísticas** ([borradores/estadisticas.md](borradores/estadisticas.md)): siete, desde 1, 20 puntos al crear y 2 por nivel, tope por nivel. Panel de build en la arena (tecla C) con presets por clase. Prueba de balance entre las ocho clases (dentro de ±15 %).
- **Movimiento**: correr con Shift (depende del peso y de la Destreza); paso rápido con Espacio más dirección.
- **Modelos de Blender**: 25 recursos y objetos en `Juego/Assets/Models`, generados con scripts en `herramientas/blender/`. **No están colocados en el juego.** Hoja: `galeria/modelos/recursos.png`.

Construido el 2026-11-17 (tarde), sin probar a mano ni mirar en pantalla:
- **Duelo de aventureros en la arena (tecla V)**: dos NPC de clase al azar pelean entre sí con la IA de los enemigos; el jugador mira. Mismo nivel al azar para los dos (10 a 100), pericia propia de 70 a 100, estadísticas según el preset de la clase. Usan los combos de los goblins; los lanzadores disparan un proyectil simple, sin hechizos ni maná; el arma es solo visual. Pruebas: 172 de reglas y 36 en modo Play.

- **Ajustes al duelo** (commit 554ce21, probados a mano por el autor, sin correr las pruebas automáticas): los duelistas usan básicos, entran con paso rápido, bloquean, esquivan disparos y no se traban contra la pared. La prueba nueva `AMarksmanBackedIntoACornerStillShoots` nunca corrió.
- **Habilidades, primera tanda** (2026-11-17, sin probar a mano): motor de recetas en `Core/Skills.cs` y las 5 activas del Guerrero para el jugador en la arena, teclas 1-5 (los equipos pasaron a Alt+1-8). Solo aparecen con el preset de Guerrero o sin preset. Pruebas: 184 de reglas y 38 en modo Play, en verde. A confirmar por el autor: teclas; el Sangrado dura 4 s en el juego y 6 s en `HABILIDADES.md`; Fortaleza y Celeridad afectan todos los golpes, no solo habilidades; ser tambaleado cancela la habilidad sin devolver el vigor. No hecho: duración de bonos según CON, elemento de la receta. Después del commit se quitó el Sangrado de las tres habilidades del Guerrero y de su prueba de modo Play (cambio sin correr pruebas ni commit). Revisión de pasivas del autor: últimas filas del 2026-11-17 en `DECISIONES.md`. **Pasivas, primera tanda** (2026-11-17, sin probar a mano): sistema de pasivas en `Core/Passives.cs`, 5 del Guerrero y 8 generales, con 30 puntos de prueba en un segundo cuadro del panel C. Pruebas: 195 de reglas y 38 en modo Play, en verde; ninguna prueba de modo Play cubre pasivas. Espalda con Espalda no actúa en la arena (no hay aliados). El cuadro puede no caber en pantallas de 720p. Después se sumaron **Impulso** (más velocidad al correr hacia la espalda de un enemigo a 12 m) y **Sin Retroceso** (cargando un pesado, los golpes ligeros no interrumpen pero duelen más); 197 pruebas de reglas y 38 en modo Play, en verde, sin probar a mano. **Pesado contra guardia** (cambio de regla): el pesado ya no rompe gratis la guardia enemiga, le cuesta cerca de 3 veces el vigor de un liviano y solo la rompe si el enemigo no puede pagar; bloqueado hace 25 % del daño. Con eso se construyó **Rompeguardias**. 198 pruebas de reglas y 38 en modo Play, en verde; sin probar a mano y sin medir cómo cambian los duelos de NPC. **Sigue**: el autor prueba en la arena habilidades, pasivas y el pesado contra guardia, y contesta las decisiones abiertas (5 de habilidades, 7 de pasivas, 3 del pesado contra guardia, Ojo para la Grieta, 2 generales que faltan); después Tirador y Hechicero; después se construyen las pasivas (las 8 por clase), y Tirador y Hechicero.
- **Diseño anotado el 2026-11-17, sin construir**: catálogo de enemigos en 11 familias con escalones y mezclas ([borradores/catalogo_enemigos.md](borradores/catalogo_enemigos.md)), lore de la magia ([borradores/magia_lore.md](borradores/magia_lore.md)), creación de personaje, razas, inicio y voz de proximidad ([borradores/creacion_personaje.md](borradores/creacion_personaje.md)), oficios y negocios (`borradores/economia.md`), mapa de reinos (`borradores/modelo_y_modos.md`). El autor no leyó `MUNDO.md`: lo escribió una sesión anterior.

## Camino a la pre-beta
Una porción completa para un jugador: un día de gremio, el Jefe sale en persona a una mazmorra corta con dos NPC, pelea contra un jefe y vuelve con botín. En este orden, una tanda por vez:

1. **El autor juega la arena** y dice qué no le gusta. Lista de qué mirar: sección d) de `pendientes_del_autor.md`, más el movimiento de cámara del pesado, el bloqueo por lado, los vuelos, el panel C y correr.
2. **Compañeros NPC que pelean**: la IA de los enemigos aplicada a aliados humanoides. Incluye el modo que pidió el autor para ver a dos NPC de clases al azar pelear entre sí en la arena.
3. **Habilidades** (el autor pidió el 2026-11-17 hacer esto ahora, antes de volver a gremio y ciudad): 5 habilidades y 5 pasivas por clase, más 10 pasivas generales, con sus efectos y físicas, para el jugador y los NPC. **Decidido: primero tres clases** (Guerrero, Tirador, Hechicero), completas y probadas; después las otras cinco con el mismo molde. Decidir en esta tanda si los NPC pasan a usar el mismo personaje que el jugador. Antes de escribir código: mostrarle el enfoque con un ejemplo corto, según `HABILIDADES.md`. Decidir aquí si los NPC pasan a usar el mismo personaje que el jugador en vez del de los enemigos: [borradores/npc_companeros.md](borradores/npc_companeros.md).
4. **Una mazmorra corta**: unas salas, enemigos, un jefe. Es la pieza más grande.
5. **El ciclo completo**: desde el gremio se toma un contrato, se sale con dos NPC, se vuelve con botín y se cobra. Colocar aquí los modelos de Blender como botín y recursos.
6. **Pasada de interfaz** y guardado.
7. **El autor juega la porción entera** y se corrige.

## Fuera de la pre-beta (decidido o anotado, sin construir)
- Defensa de armadura contra el efecto del pesado y desgaste sin rotura; resistencia mágica por armadura; anillos, pendientes y colgantes.
- Hechizo cargado con efecto por elemento (explosión, escarcha, salto de rayo, empuje).
- IA: jefes que aprenden y desaprenden engaños, órdenes del líder, ataque de manada de los lobos, slimes rápidos, resto del catálogo de respuestas.
- Velocidad al correr calculada por la armadura puesta.
- Resistencia al control de 5 s; estado Ralentización; habilidades con requisitos de activación; calendario de desbloqueo.
- Locomoción procedural, FABRIK, ragdoll cosmético.
- Oficios y recolección; economía y cadena de precios ([borradores/economia.md](borradores/economia.md)); balance de la compra de sobrantes.
- Rol: nombres ocultos, presentarse, máscaras, robos, peso corporal, comida y gimnasios ([borradores/rol_e_identidad.md](borradores/rol_e_identidad.md)).
- Modelo de venta, territorio para canales, modo con amigos, NPC con personalidad ([borradores/modelo_y_modos.md](borradores/modelo_y_modos.md)).
- Todo lo que es en línea.
- Revisión de la interfaz del gremio: se construyó sin verla (teclas L, M, I, H/J, F2, N, B).

## Dudas abiertas de lo construido
- El parry de los enemigos solo cubre el lado natural del arma del jugador: un pesado cambiado de lado con la cámara lo evita. Es una decisión del subagente; falta que el autor la confirme.
- Empuje de katana (0,75) y de puños (1): valores elegidos sin consultar.
- Derribado, el jugador no es invulnerable.
- Todos los pesados del jugador comparten animación base; se distinguen por el lado, no por el arma.
- Tirador en nivel 100 queda al borde del objetivo de balance (+13,8 %); el Hechicero es el más flojo en daño por aguante.
- Una flecha penetrante detenida por el escudo del jefe igual alcanza al de atrás.
- Los aventureros del gremio todavía no usan las estadísticas nuevas.

- Prueba a mano del autor (2026-11-17, noche): la dificultad de la arena está bien (murió 2 o 3 veces en 6 rondas); las habilidades comparten animación pero se entienden. Pendiente: la flechita del lado del pesado solo muestra izquierda y derecha, falta la de arriba hacia abajo (dijo "por ahora está bien"). Sin resolver: a veces el pesado sale antes de soltar; hay un `Debug.Log` temporal `[heavy]` en `ArenaPlayer` para cazarlo, quitarlo al resolver.

- **Tirador, activas** (2026-11-17, noche; sin probar a mano): Disparo Tenso, Flecha de Impacto, Par de Saetas, Repliegue y Aguacero de Plumas, teclas 1-5 con el preset de Tirador y un arco o ballesta en mano. 203 pruebas de reglas y 39 en modo Play, en verde; solo Flecha de Impacto tiene prueba en la arena. **Manejo nuevo del arco** (sin probar a mano): clic derecho tensa (2 s ÷ velocidad de ataque), soltar el izquierdo dispara, una flecha por tensado, mantener el izquierdo sobrecarga; daño ×3 (`DrawnShotDamage`); arcos y ballestas de un tiro. 204 pruebas de reglas y 40 en modo Play, en verde. Abierto: el piso de 0,75 s no se alcanza (tope de velocidad de ataque 1,35 → mínimo 1,48 s); los enemigos toman postura de parry al ver tensar; el panel muestra el daño sin el ×3. **Pasivas del Tirador** (sin probar a mano): Distancia Justa, Mano Rápida, Carcaj Ligero (velocidad de ataque), Paso Firme y Pie Atento; cada clase ve solo sus pasivas en el panel C. El tensado usa +0,5 % por punto de Destreza, sin tope. 210 pruebas de reglas y 40 en modo Play, en verde. Fuera: Punto Débil (no hay zonas débiles en los enemigos) y las pasivas de regla de todas las clases (Tirador Móvil y el reemplazo de Disparo Disuasorio, por aprobar). Después: **Ráfaga** (dispara sola 3 flechas de 60 %) y **Abanico de Flechas** (3 flechas de 50 %, escopeta) reemplazaron a Disparo Tenso y Flecha de Impacto; el 100 % de las habilidades con arco es una flecha tensada normal. 212 pruebas de reglas y 40 en modo Play, en verde; sin probar a mano. Abiertos: puntos de pasiva por nivel y tope de rango (propuesta en `DECISIONES.md`), Mano Rápida (se pisa con Carcaj Ligero; propuesto Pulso Firme), sobrecarga con la cuenta del tensado, pasivas de regla, 2 generales, Embestida a 120 %, Ojo para la Grieta. El autor tiene Google AI Pro: puede usar esos modelos para diseño en `borradores/`, no para código. **Sigue**: el autor prueba Tirador y arco; después Hechicero, en un chat nuevo. Las pruebas las corre un subagente Sonnet, no el de código.

## Notas técnicas
- **Unity a veces se cuelga al cerrar tras una corrida en modo batch.** Si una corrida de reglas pasa de dos o tres minutos y `Juego/Logs/pruebas.xml` ya tiene resultado nuevo, las pruebas terminaron: hay que cerrar ese Unity a mano (el autor) y borrar `Juego/Temp/UnityLockfile` si quedó.
- Arte: lo que varía se genera por código; lo fijo se modela en Blender con scripts (regla ya actualizada en `CLAUDE.md`).
- Blender está en `D:\Blender\blender.exe` (5.2.1). Regenerar modelos: ver `herramientas/blender/LEEME.md`.
- Los resultados de investigación (venta y plataformas; red y servidores) están en `investigacion/`.
- Forma de trabajo y reglas técnicas: `CLAUDE.md` en la raíz.
