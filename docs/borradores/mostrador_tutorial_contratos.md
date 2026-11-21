# Mostrador vivo, contratos legibles y tutorial (2026-11-21, propuesta sin aprobar)

Pedido del autor tras jugar una partida nueva: el primer día anda bien (llegan, piden, se aprueba), pero falta guía y falta diversión para el Jefe.

## Lo que pidió (ordenado)
1. **Tutorial guiado** (no una pestaña): al empezar, un representante del Rey (NPC, femenino o masculino) le habla: «ahora sos jefe de gremio, tus tareas son…»; lo lleva paso a paso (la mesa de la oficina, el tablón, el mostrador…) a medida que juega.
2. **Trámite lento**: con recepcionista, los NPC no se van al instante: 5, 10 o 15 s de espera como un trámite real, con globos de texto de ella.
3. **El Jefe puede atender aunque haya recepcionista**: al ponerse al lado, se forma fila para él también.
4. **Modo mostrador** (referencia: TCG Card Shop Simulator): clic en el mostrador y el jugador queda fijo en su puesto; se abren las opciones con clientes y contratos; fuera de ahí, esas interacciones no estorban.
5. **Contratos visibles**: hoy no sabe qué contratos hay ni qué hay abierto. Las hojas del tablón con letra real (chica de lejos); mirándolas, clic o C las abre grandes. En el mostrador, la misma vista ampliada.
6. **Pedidos de jugadores con rol** (no NPC; los NPC eligen solos al azar o por conveniencia): «hola, quiero una misión de rango F, ¿qué me recomendás?», «¿hay algún encargo de seguridad?».

## Verificado en el código (2026-11-21)
- La recepcionista revisa al instante: `Review()` en `GuildBootstrap.Day.cs` se llama apenas se cierra la solicitud y aprueba o guarda sin demora. No hay tiempo de trámite.
- Una solicitud a la vez en el mostrador (`CounterPatience` 60 s con el Jefe, `AwayPatience` 180 s sin él).
- Otra sesión ([Regreso por el mostrador]) está armando informe, venta y comisión en el mismo mostrador: el modo mostrador tiene que absorberla, no pisarla.

## Pros, contras y mejoras (lectura del diseñador líder)
- **Trámite lento + Jefe en paralelo**: es la mejor idea de la tanda porque da al Jefe un dilema real: la recepcionista es segura pero lenta; el Jefe atiende más rápido y puede negociar y recomendar, pero deja de hacer otra cosa. Contra: con trámite de 10 s y una sola ventanilla la fila explota a 100 NPC. Mejora: dos ventanillas (ella y el Jefe) y la recepcionista de más nivel tramita más rápido. Hay que rebalancear `LongGameTests` y `GuildSimulationTests`.
- **Modo mostrador**: resuelve el «E para todo» y es buen cuadro para streamers (cámara quieta, viewers hablándote). Contra: encierra la primera persona; si es feo salir, molesta. Mejora: puesto fijo con cursor libre, Esc o S para soltarse, paneles de fila, cliente actual, contratos del día y acciones rápidas. Choca con el trabajo reciente «ventana de acción solo mirando el mostrador»: unificar.
- **Contratos legibles**: bajo costo y desbloquea todo lo demás. Contra: texto 3D en cada hoja cuesta. Mejora: letra real solo en hojas a menos de unos 6 m; la vista grande es un panel de interfaz (el mismo del mostrador), no un objeto 3D. Que el tablón muestre cuántos contratos hay y cuáles vencen hoy.
- **Pedidos de jugadores con rol**: encaja con streamers y con viewers por chat. Contra: texto libre multiplica moderación y redacción, y sin multijugador los «jugadores» son solo viewers con 3 comandos. Mejora: tarjeta de pedido estructurada (rango, tipo, mensaje corto opcional) y el Jefe responde con 3 frases hechas o recomendando un contrato del tablón con un clic. Dejar el hueco en el modo mostrador y conectarlo con `!mision` cuando entre el chat real.
- **Tutorial**: alto valor, pero hacerlo antes de fijar el mostrador y el tablón obliga a rehacerlo. Mejora: guiones por eventos («te acercaste a la mesa»), 8 a 10 pasos, saltable, con ventanas azules de sistema que ya existen. Va último.

## Orden propuesto
1. Contratos legibles (tablón con letra, vista grande con C, panel de contratos).
2. Modo mostrador con fila para el Jefe y trámite de 5 a 15 s.
3. Recepcionista lenta con globos y su ventanilla aparte, rebalanceo de pruebas.
4. Tarjeta de pedido de jugador (estructurada).
5. Tutorial con el representante del Rey.

## Falta el sí del autor en
- El orden de arriba.
- Dos ventanillas en paralelo (ella y el Jefe) como regla.
- Pedidos de jugador con tarjeta estructurada y no texto libre.

## Ajustes del autor (2026-11-21, tarde)
1. **Recepcionista por nivel**: la inicial tarda **30 s** por solicitud; una mejor, 25 s; otra, 20 s (y así). Números tentativos del autor.
2. **Grupo en el mostrador**: hoy, al cerrarse el grupo, todos van juntos al mostrador y se amontonan. Debe ir **solo el líder** a formar la solicitud; el resto espera en la plaza o dentro del gremio. (La plaza ya existe como lugar de reunión: `borradores/grupos_en_la_plaza.md`.)

### Lectura del diseñador líder sobre los 30 s
Cuenta gruesa (a validar con la simulación de `LongGameTests`): una misión dura de 3 a 8 h de juego (3 a 8 min reales) y cada aventurero pide una cada unos 8 min reales; los grupos piden una sola vez por grupo. Con 20 aventureros salen unas 2 solicitudes por minuto: una recepcionista de 30 s queda al límite. Con 50 hacen falta 3 ventanillas, y con 100, entre 4 y 5 (con 20 s, 3). Entonces:
- **Pro**: da un dilema real: más gente en el pueblo exige contratar más recepcionistas o mejorarlas, contra el jornal (80 c por día cada una), o atender vos.
- **Contra**: con una sola ventanilla la fila explota y, con las reglas de paciencia de hoy (60 y 180 s, tres plantones y se van), los NPC abandonarían el gremio por falta de personal.
- **Mejora**: (a) más de una recepcionista, una por ventanilla (el mostrador mide de 4,8 a 6 m); (b) el nivel de la recepcionista suma velocidad **y** precisión al estimar la dificultad (ya lo dice `DISENO.md`) **y** jornal; (c) la paciencia cuenta solo la espera en fila, escalada a la fila esperada, y un plantón solo si esperó más del doble; (d) barra de avance sobre su cabeza durante el trámite, con globos de texto; (e) el Jefe atiende gratis y sin demora, pero no hace otra cosa.

## Turnos de la recepcionista (2026-11-21, autor; detalle del diseñador líder por aprobar)
Cierra el truco de contratar y despedir antes del amanecer (hoy el jornal se cobra al amanecer, `Guild.ReceptionistWage`). Pedido: pago al contratar y turno de 8 horas de juego.
- **Pro**: el costo es real; cada contratación es una decisión.
- **Contra**: un turno cada 8 min reales por cada ventanilla es una tarea repetitiva (con 3 ventanillas, una contratación cada 2,7 min).
- **Mejora propuesta**: **renovación automática activada por defecto** (se cobra otro turno si la caja alcanza; si no, se va al terminar); el Jefe la apaga o la cambia por otra de mejor nivel cuando quiera. Cada contratación trae una persona distinta (nombre y aspecto), así la plantilla rota y el mostrador no se ve siempre igual. Despedir antes no devuelve plata.
- **Economía a revisar**: un día entero son 3 turnos; con el jornal de hoy (80 c por día, 27 c por turno) el costo es chico frente a un contrato de 5 de plata. Escalar por nivel (por ejemplo 80, 150, 300 c por día) y comprobar con la simulación de un día.
- **Guardado**: sube la versión; las partidas viejas con recepcionista reciben un turno nuevo completo.
- **Multijugador**: el rol de recepcionista de gremio podrá darse a un jugador (sin jornal, por acuerdo); el NPC queda para el modo de un jugador.

## Recepcionistas desbloqueadas por el rango del gremio (2026-11-21, autor)
- **Pro**: da una meta clara (subir el gremio) y ordena la mejora del mostrador.
- **Contra 1**: el rango del gremio sube hoy muy rápido («llega a D en 15 minutos», abierta en `DECISIONES.md`): sin subir los umbrales el desbloqueo sería trivial.
- **Contra 2**: la población crece por tiempo (una invocación cada 3 h de juego) y el rango por reputación; si la gente crece más rápido, la fila explota sin que se pueda contratar a nadie. Hay que atar el tope de población al rango (por ejemplo F, 20; E, 35; D, 50…) o igualar los ritmos con la simulación.
- **Propuesta**: escalera tentativa F: 1 ventanilla de 30 s · E: 2 ventanillas · D: 25 s · C: 3 ventanillas · B: 20 s · A y S: 4 ventanillas. Lo no desbloqueado se ve apagado en el menú del Jefe con el rango que pide.
