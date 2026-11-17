# Trabajo nocturno (2026-11-17)

El autor duerme. La sesión principal coordina; todo se hace con subagentes Opus. Reglas de la noche:

- Un solo subagente de **código** a la vez (Unity en modo batch no admite dos instancias). Los de **diseño** (solo documentos) pueden correr en paralelo.
- Cada tanda de código termina con todas las pruebas en verde y va en su propio commit, para poder revertirla sola.
- Todo es borrador para que el autor revise: nada de decisiones irreversibles, nada de red, nada hacia afuera (sin Twitch, sin publicar).
- No tocar `docs/HABILIDADES.md`: el autor lo revisa al volver.
- Gusto del autor: isekai, libertad para el jugador, contenido procedural, identidad fuerte del personaje.
- Si Unity está abierto (`Juego/Temp/UnityLockfile` existe), no se puede probar: saltar a tareas de diseño y anotarlo acá.

## Cola de código (en orden)
1. [x] Resto de armas procedurales para las 8 clases, con modelo 3D por código y galería de capturas
2. [x] Muebles y sala del gremio procedurales (variantes por semilla y material), en lugar de las cajas grises
3. [x] Enemigos por variación: especie más modificadores, experiencia fija (datos y reglas, sin combate)
4. [x] Rasgos de personalidad, parte narrado de cada misión y rango del gremio con la Corona
5. [x] Paso de los días, contratos diarios y recepcionistas NPC
6. [x] Recursos con nombre vendidos a la Corona; venta de parcelas y carpas de los aventureros
7. [x] Prototipo de combate en primera persona en una escena aparte (básico, pesado, esquive, bloqueo; slime y goblin)
8. [ ] Pasada del tester automático con informe de balance

## Cola de diseño (borradores en `docs/borradores/`)
A. [x] Enemigos de los tiers F y E: especies, modificadores, comportamiento, experiencia
B. [x] Las ocho clases ocultas
C. [x] Precios de referencia y economía (pan, posada, parcela, licencias, impuestos)
D. [x] Oficios: recetas, materiales, planos; comidas y bebidas con sus bonos
E. [x] Tipos de mazmorra y de misión; salas para la generación

## Bitácora
(La sesión principal anota acá cada tanda: qué se hizo, commit, pruebas, y qué queda para revisar.)

### Diseño, tanda 1 — terminada
Cinco borradores en `docs/borradores/`: `enemigos.md`, `clases_ocultas.md`, `economia.md`, `oficios.md`, `mazmorras_y_misiones.md`. Cada uno cierra con "Decisiones para el autor" y "Observaciones".

Para revisar primero:
- **Recursos y oficios chocan**: se decidió que los recursos son obligatoriamente del gremio, pero los artesanos necesitan materiales. El borrador propone que el Jefe decida, recurso por recurso, si lo vende a la Corona o lo ofrece a los artesanos.
- **Precio del contrato**: propone que la Corona lo fije con la dificultad que estimó su explorador (con error), porque si dependiera de la dificultad real delataría lo que el gremio debe estimar.
- **Clases ocultas** como tercera vía al ascender a D, no de un solo portador. Seis nuevas: Abanderado, Danzante, Centinela, Rompehechizos, Usurero, Velador.
- **Economía**: se infla a la larga; propone sumideros. Tasación al 8 % del valor; capital inicial de 80 de plata.
- Curva de experiencia, fatiga y economía quedaron encadenadas: cambiar un número de una afecta a las otras.
- Sin validar: las variantes de las clases ocultas contra el presupuesto de poder, y los números de los tiers C a S.

## Cola de diseño, tanda 2
F. [x] Mundo y lore: continente, reinos, Corona, Rey Demonio, invocación
G. [x] Rasgos de personalidad y plantillas de partes de misión (contenido para el punto 4 de código)
H. [x] Catálogo de construcciones y muebles del gremio con costos y efectos
I. [x] Armaduras y ranuras de equipo, con su generación procedural
J. [x] Interfaz: ventana de estado, placa de aventurero, paneles del Jefe

### Código 1 — armas procedurales y dos manos — terminado
Pruebas: 46 de reglas y 7 en modo Play, todas en verde, sin avisos. Galería para revisar: `docs/galeria/armas/` (15 láminas, una por familia).

- 15 familias: espada, katana, estoque, daga, hacha, maza y martillo, lanza y alabarda, arco, ballesta, bastón, varita, foco oscuro (tótem, calavera), símbolo sagrado (cetro, relicario), escudo, guanteletes.
- Cada clase solo recibe y equipa armas de sus familias. Las espadas de antes se generan idénticas con las mismas semillas.
- Mano principal y secundaria: dos armas de una mano juntas, a dos manos ocupa ambas, escudo y algunos focos solo en la secundaria. La segunda arma aporta la mitad de su daño al poder.
- Partidas viejas se convierten solas (formato 4).

Para revisar:
- Las familias menos logradas a la vista, según el propio subagente: hacha (los tres tipos se parecen), guanteletes (toscos), bastón (cabeza chica), lanza (punta chica).
- Preguntas abiertas: si escudos y focos deben contar para bloquear o curar en vez de sumar daño; si la mitad para la segunda mano está bien; si el Sanador debe poder usar mazas a dos manos (lo dejan sin mano para el símbolo); si el Tirador recibe dagas y el Luchador bastón; si los nombres de habilidades de arma deben variar por familia (hoy un arco puede tener "Tajo dimensional").
- Cambio de texto: los nombres ahora concuerdan en género ("Sable de acero sagrado").

### Diseño, tanda 2 — terminada
Cinco borradores más en `docs/borradores/`: `mundo_y_lore.md`, `rasgos_y_partes.md`, `construcciones.md`, `armaduras_y_equipo.md`, `interfaz.md`. No se lanzan más borradores esta noche: ya hay diez para leer.

Para revisar primero:
- **Mundo**: continente Ervalia con cuatro reinos (Corvenna, Marhold, Liga de Ondar, Tael) alrededor de un erial. El Rey Demonio como "Primer Núcleo", una mazmorra que nunca se selló, con un Heraldo por temporada. Los nombres traen alternativas.
- **Héroes**: llegar a nivel 100 lleva unas 300 h, así que las primeras temporadas no tendrían Héroes; el borrador propone que el final de temporada se juegue por frentes de tier.
- **Rasgos y partes**: 28 rasgos y 168 plantillas de parte de misión, listas para pasar a datos. Hay que elegir la variante de español (algunas frases usan voseo).
- **NPC de viewers**: propone que no mueran en misiones normales (quedan malheridos) y solo puedan morir en desbordes y eventos.
- **Construcciones**: unas 45 piezas en 14 salas. Cambiaría dos efectos actuales: el tablón daría más contratos por día en vez de más paga, y la taberna dejaría de subir el margen.
- **Dos armas y clase oculta**: propone que Hojas Gemelas sea la oculta del Guerrero y el Espadachín mágico pase al Hechicero. Contradice lo anotado hasta ahora; decide el autor.
- **Interfaz**: propone un "modo streamer" que oculta el código privado del gremio y los apellidos, y que las solicitudes se resuelvan solas al vencer el tiempo.

### Código 2 — muebles y sala del gremio procedurales — terminado
Pruebas: 52 de reglas y 10 en modo Play, en verde, sin avisos. Galería: `docs/galeria/muebles/` (18 láminas de muebles y vistas de la sala; la más representativa es `salon_seed7_1_entrance.png`).

- La sala dejó de ser cajas grises: base de piedra, entramado de madera, ventanas, techo a dos aguas con vigas, portal, círculo de invocación con runas y cristales, chimenea, lámparas.
- 18 tipos de mueble generados por semilla; cada gremio tiene su estilo (maderas, piedra, tintes, techo).
- Modo construcción: 1 a 4 eligen las construcciones, la rueda del ratón recorre las 15 piezas (4 con efecto y 11 decorativas), F cambia la variante, R gira. No deja superponer ni tapar caminos.
- Ninguna posición de juego se movió. Partidas viejas se convierten (formato 5).

Para revisar:
- Las cápsulas de los NPC miden 1 m de ancho y hacen ver chicas las sillas.
- El gremio nuevo no trae tablón de misiones, porque construirlo da +20 % de recompensa. ¿Debe venir uno de entrada?
- ¿El estilo de la sala es al azar, lo elige el Jefe, o depende del reino?
- ¿Las piezas de pared deben exigir una pared detrás? Hoy se pueden poner en cualquier lado.
- Precios de la decoración: 10 a 120 de cobre, sin efecto de juego.

Cambio de orden de la cola: los enemigos por variación (punto 3) se hacen junto con el prototipo de combate (punto 7), donde se ven. Se agrega un punto nuevo: figuras de aventurero en lugar de cápsulas.

### Código 3 — rasgos, partes de misión y rango del gremio — terminado
Pruebas: 67 de reglas y 10 en modo Play, en verde, sin avisos. Muestra de 105 partes reales de una simulación: `docs/galeria/partes_de_mision.txt`.

- **Rasgos**: cada aventurero tiene 2 de 16 (Cobarde, Temerario, Codicioso, Leal, Glotón, Perezoso, Fanfarrón, Orgulloso, Rencoroso, Optimista, Agorero, Suertudo, Protector, Solitario, Nostálgico, Entendido), cada uno con un efecto chico. Los de un viewer salen de su usuario, así siempre son los mismos. Tope de ±8 puntos sobre la probabilidad.
- **Relaciones**: afinidad entre cada par, que cambia al compartir misiones; amigos y rivales dan un bono o una penalización chicos.
- **Partes narrados**: 200 plantillas en `Juego/Assets/Resources/Narrativa.json`, editable sin tocar código. Cerca del 44 % de los partes trae un momento de rasgo o de relación. Español neutro con "tú".
- **Rango del gremio**: F a S por reputación con la Corona. Limita el tier más alto de mazmorras que ofrece la Corona y mejora los préstamos.
- **Teclas nuevas**: L abre los últimos partes, M el muro de hazañas.
- Partidas viejas se convierten (formato 6).

Para revisar:
- No se vio en pantalla: paneles, cartel de ascenso de rango y globos de texto sobre los NPC. Las pruebas solo comprueban que se dibujan sin error.
- El gremio llega a rango D en 15 minutos, al ritmo de sus aventureros, así que el límite casi no aprieta. ¿Subir los umbrales?
- ¿El tier de mazmorras debe ser igual al rango del gremio, o rango más uno?
- Las rarezas salen sin acento en los partes ("Epico").
- Rasgos y clases están en masculino. ¿Hace falta género por aventurero?
- Quedaron fuera: deudas, estrés, mentores y muerte.

### Código 4 — figuras de aventurero, días, contratos y recepcionista — terminado
Pruebas: 73 de reglas y 13 en modo Play, en verde, sin avisos. Galería: `docs/galeria/aventureros/` (una lámina por clase y vistas de la sala; ver `hall_3_party_at_counter.jpg`).

- **Figuras** generadas por código en lugar de las cápsulas: altura, contextura, piel y pelo por semilla; ropa distinta por clase; placa de rango en el pecho; llevan su arma real en la mano o a la espalda. Caminan moviendo brazos y piernas. Cartel con el nombre (dorado para viewers).
- **Día** de 10 minutos con mañana, día, tarde y noche; cambia la luz. De noche los NPC del gremio descansan.
- **Contratos diarios**: cada mañana llegan 4 encargos y 3 mazmorras en rango F, más uno de cada tipo por rango del gremio. Lo que no se cumple dura un día más y vence con −1 de reputación.
- **Recepcionista** detrás del mostrador: atiende las solicitudes cuando el Jefe no está, según una política (Prudente, Confiada, Solo el Jefe). Cobra 80 de cobre por día. Teclas: H cambia la política, J la despide o recontrata.

Para revisar:
- **La caja queda muy justa**: bajó a 13–51 de cobre en la simulación (antes 378). Con contratos limitados hay menos mazmorras y más encargos sueltos, que le dejan menos al gremio. Si no alcanza para el sueldo, la recepcionista se va.
- Los grupos son ahora una cuarta parte de frecuentes (11–16 solicitudes en 15 minutos, antes 45).
- Dos de cada diez minutos son de noche, con el gremio quieto. ¿Sirve para un stream?
- No se vio en pantalla: los textos nuevos del panel, los globos sobre las figuras y la animación en movimiento (solo imágenes fijas). Tampoco se midió el rendimiento con más de 20 aventureros.
- Las armas a dos manos van a la espalda o apoyadas en vertical; no hay agarre a dos manos.
- Las clases menos logradas: Luchador (ropa algo simple) y la capucha del Ladrón.

### Código 5 — recursos, carpas, parcelas y casas — terminado
Pruebas: 82 de reglas y 17 en modo Play, en verde, sin avisos. Galería: `docs/galeria/poblado/`.

- **Recursos con nombre**: 21, de gel de slime (9 de cobre) a cuerno de demonio (140). Cada misión los trae según su lugar y su enemigo. El Jefe vende todo a la Corona con C en el mostrador; los precios varían hasta ±15 % por día. Tope de 150 unidades; lo que sobra se vende solo a mitad de precio.
- **La caja ya no queda justa**: en 15 minutos sube de 5 de plata a cerca de 1 de oro, y el mínimo fue 133 de cobre. La recepcionista cobra siempre.
- **Carpas**: cada aventurero tiene la suya en un campamento al sur de la plaza, con su nombre.
- **Parcelas**: el gremio las vende a 10 de plata (el Jefe fija el precio entre 2 y 50 con Y/U en el panel I). Los NPC compran cuando les sobra; los viewers con `!parcela`.
- **Casas** generadas por código con el estilo del gremio, por etapas pagadas (cimientos, estructura, cabaña, casa, mansión). El gremio cobra el 20 % de cada obra.
- **Descanso**: cabaña, casa y mansión acortan la espera entre misiones (0,85, 0,75 y 0,65).
- **De noche** los aventureros se van a su carpa o casa y vuelven a la mañana. Plaza con pozo, tablón, bancos y faroles; ventanas iluminadas.
- Tecla nueva: I abre el panel del poblado y los precios del día. Partidas viejas se convierten (formato 7).

Para revisar:
- A 10 de plata, siete de ocho aventureros compran parcela en 15 minutos estando en rango F. ¿Más cara, o que dependa del rango del gremio?
- ¿Los aventureros de los viewers deben irse a dormir, o quedarse a la vista en la sala?
- Si alguien deja el gremio, hoy su casa se quita y la parcela queda libre. ¿Mejor que la casa quede?
- No se vieron en pantalla el panel I ni los textos nuevos. No se midió el rendimiento con muchas casas.
- Detalles de aspecto: todas las casas miran al gremio, así que algunas calles muestran fondos; una de las carpas parece más un cobertizo.

## Respuestas del autor (mañana del 2026-11-17) y cola nueva
El autor volvió un momento, respondió y siguió durmiendo. Pidió no parar.

Decidido:
- **Precio de la parcela**: se queda como está. La simulación mide NPC que van y vuelven sin parar; un jugador real gasta tiempo en la mazmorra, en lo social, en armarse, y en comer y beber.
- **Día de 24 minutos**: un minuto real es una hora del juego, con ciclo de día y noche. **El gremio no cierra** y hay **misiones nocturnas**.
- **Recursos**: no son obligatoriamente del gremio. El aventurero los vende al gremio o a otro jugador. El gremio decide si los vende a la Corona o a los jugadores, con vitrinas o puestos de venta propios.
- **Mundo**: los nombres de reinos y la información de lectura los define el asistente.
- Las decisiones de habilidades quedan para después.

Cola de código (en orden, tras el combate):
9. [ ] Día de 24 minutos, gremio abierto de noche, misiones nocturnas; el gremio compra los recursos a los aventureros y puede venderlos en vitrinas o a la Corona
10. [ ] Revisión visual de la interfaz con capturas reales de pantalla (abriendo el editor con ventana) y corrección de superposiciones
11. [ ] Pasada del tester con informe de balance

Cola de diseño:
K. [x] `docs/MUNDO.md` definitivo a partir del borrador de mundo y lore

### Diseño — mundo definitivo y documentos al día — terminado
- `docs/MUNDO.md`: continente **Ervalia**, con cuatro reinos alrededor de un erial, la Cicatriz: **Corvenna** (capital Arcaluz), **Marhold** (Durnhal), **Liga de Ondar** (Albamar) y **Selvarda** (Velacor). El Rey Demonio es **la Sima**, el primer núcleo, con un Heraldo por temporada. En la calle la moneda se llama soles, lunas y cobres.
- `DISENO.md`, `DECISIONES.md` y `HOJA_DE_RUTA.md` quedaron al día con lo de anoche y las respuestas de la mañana. En DISENO, lo ya construido lleva la marca "En el prototipo:".
- En los borradores se reemplazó "Tael" por "Selvarda" (el nombre viejo coincidía con un personaje de un juego conocido).

Para revisar: el documento del mundo agrega una excepción a la regla de recursos: el cristal de núcleo solo puede revenderse a la Corona. Si no gusta, se quita sin afectar lo demás.

### Código 6 — prototipo de combate y enemigos por variación — terminado
Pruebas: 103 de reglas y 30 en modo Play, en verde, sin avisos. Galería: `docs/galeria/combate/` (con `indice.txt`).

**Cómo probarlo en dos minutos**
- Desde el gremio: tecla **K** va a la arena y **K** vuelve. O en el editor: menú **Gremio → Jugar la arena de combate**.
- Clic izquierdo: golpe básico; clics seguidos encadenan hasta tres. Mantener: carga un pesado de tres niveles; al soltar pega, y otro clic en la recuperación encadena otro pesado.
- Clic derecho mantenido: guardia; los primeros 0,18 s son parry.
- Shift o Espacio: paso rápido en la dirección en que caminas.
- 1 a 5: equipos (espada y escudo, dos armas, a dos manos, arco, bastón). Repetir el número da otra versión de más rareza.
- F1 un slime, F2 tres slimes, F3 goblins, F4 lobos, F5 mixto, G otra semilla, F6 jefe. R reinicia, Tab muestra números, Esc libera el ratón.

**Enemigos**: slime, goblin (garrote, lanza, dagas o arco, cada uno con su combo), lobo y un jefe hobgoblin. Modificadores que cambian cómo pelean: elemento (fuego, hielo, rayo, veneno) y rasgo (ágil, acorazado, cobarde, bruto). Experiencia fija por especie más modificadores.

**Todos los números** están en `CombatTuning` (`Juego/Assets/Scripts/Core/Combat.cs`) y `EnemyCatalog` (`Enemies.cs`).

Para revisar, y esto es lo que más necesita al autor:
- **Nadie lo jugó.** Las pruebas comprueban que funciona, no que se sienta bien. Primeros números a tocar: ventana de parry 0,18 s; invulnerabilidad del esquive 0,24 s; golpe básico 0,5 s; carga del pesado 0,9 s; pausa al impactar 0,05 y 0,1 s; regeneración de vigor.
- La mayoría de los goblins se encoge con cada golpe liviano, lo que puede permitir encerrarlos a golpes.
- Las oleadas nunca se balancearon contra un jugador real.
- A la vista, lo más flojo: las manos en primera persona, el reverso del escudo y la animación de ataque de los goblins.
- La interfaz de la arena no la vio nadie.
- Dos pruebas fallaron una vez y después pasaron (una de la sala, una del esquive); la causa probable es el azar sin semilla del gremio.

## Pedido del autor (2026-11-17, mediodía)
Más variedad de armas según el estilo de juego:
- **A distancia**: además de arcos y ballestas, la **ballesta de repetición** (menos daño por disparo, mucha más cadencia).
- **Para quien usa maná**: además de bastón, báculo y varita, **libros o grimorios** y un **orbe o bola de cristal**, y objetos de ese estilo.
Cada tipo con su daño y su velocidad de ataque.

Cola de código, actualizada:
9. [x] Día de 24 minutos, gremio abierto de noche, misiones nocturnas, compra de recursos y vitrinas
9b. [ ] Tipos de arma nuevos: ballesta de repetición, grimorio, orbe; con modelo, rasgos y galería; disponibles en la arena
10. [ ] Revisión visual de la interfaz con capturas reales de pantalla
11. [ ] Pasada del tester con informe de balance

**Abierta (autor dudando):** armas de pólvora tipo arcabuz. Recomendación del asistente: no en el lanzamiento; si se agregan, como tecnología rara de Marhold o impulsada por cristal de núcleo, y como rama u oculta del Tirador, no como arma común.

### Código 7 — día de 24 minutos, noche abierta, misiones nocturnas, compra de recursos y vitrinas — terminado
Pruebas: 107 de reglas y 31 en modo Play, en verde en dos corridas completas seguidas, sin avisos.

- **Reloj**: un minuto real es una hora del juego. El panel muestra "Día 2 · 14:05". Amanece a las 06:00 y la noche va de 21:00 a 06:00.
- **El gremio no cierra**: cada aventurero NPC duerme 7 horas en su propio horario, y nadie se acuesta si quedarían menos de 3 despiertos. Los aventureros de los viewers nunca se van solos.
- **Misiones nocturnas**: cada día llegan 1 cacería y 2 mazmorras nocturnas, que solo se toman de 21:00 a 06:00, pagan 50 % más y son más difíciles. Con 10 plantillas de parte, 8 lugares y 5 enemigos nocturnos nuevos.
- **Recursos**: el aventurero se los vende al gremio al 50 % del precio de la Corona (el Jefe lo ajusta entre 20 y 100 %). Lo que el gremio no compra, lo vende el aventurero a un mercader ambulante al amanecer.
- **Vitrina**: pieza nueva de construcción (2 de plata). Vende a los aventureros con un recargo que fija el Jefe (25 % por defecto). Cada una expone 20 unidades.
- **Panel I**: flechas arriba y abajo eligen fila, izquierda y derecha cambian el valor (porcentaje de compra, recargo, y el destino de cada recurso: Corona, vitrina o no comprar).
- El lote diario pasó a 10 encargos y 7 mazmorras, para mantener el ritmo por minuto real con el día más largo.
- El azar del gremio ahora admite semilla en las pruebas; las dos pruebas inestables pasaron en ambas corridas.
- Partidas viejas se convierten (formato 8).

Para revisar:
- **La compra de armas sobrantes desangra la caja** en un día largo: el gremio llegó a hundir unos 26.000 de cobre en 114 armas que nadie vendía. Para que la simulación no quebrara, el Jefe simulado ahora vende el almacén cada 5 minutos. ¿Comprar más barato, o que la recepcionista venda el almacén?
- ¿Está bien el 50 % como precio de compra por defecto?
- ¿Misiones solo de día, para contrastar con las nocturnas? No se hicieron.
- La demanda de la vitrina es un sustituto: los aventureros compran "provisiones". La demanda real llegará con los oficios.
- Sigue sin verse en pantalla nada de lo nuevo.

## Pedido del autor (2026-11-17, tarde): oficios, recolección y expediciones
Decidido y anotado en DISENO.md y DECISIONES.md: dos ranuras de oficio, especialista si se repite, pasiva chica por oficio, todo consume materiales, recolección con tiempo límite, acampada con peso, expediciones y exploración.

Cola de código, actualizada:
9b. [x] Ballesta de repetición, grimorio y orbe
9c. [ ] Cadena corta de oficios en el prototipo: leñador y minero, herrero y tallador, con NPC que recolectan y fabrican; casas, muebles y construcciones piden madera, piedra y hierro; misiones de recolección con tiempo límite y expediciones de varios días con provisiones y carga
10. [ ] Revisión visual de la interfaz con capturas reales de pantalla
11. [ ] Pasada del tester con informe de balance

### Código 8 — ballesta de repetición, grimorio y orbe — terminado
Pruebas: 116 de reglas y 34 en modo Play, en verde, sin avisos. Láminas nuevas en `docs/galeria/armas/` (15, 16 y 17).

- **Ballesta de repetición** (Tirador): mitad de daño por virote, cadencia máxima, cargador de 8 y recarga de 1,6 s.
- **Grimorio** (Hechicero, Brujo): a una mano, lento, 60 % más de poder y estallido de 1,6 m.
- **Orbe** (Hechicero, Brujo, Sanador): solo en la mano secundaria; no ataca, suma a los hechizos de la otra mano y acelera la recuperación.
- En la arena: tecla 6 ballesta de repetición, 7 varita y orbe, 8 grimorio y orbe.
- Las armas anteriores se generan igual que antes; el formato de guardado no cambió.

Para revisar: se pueden llevar dos focos a una mano juntos (dos grimorios, dos varitas); un Sanador con maza y orbe es válido y el orbe ahí solo acelera la recuperación.

**La cola queda en pausa por pedido del autor, que va a probar el juego en Unity.** Pendiente: 9c (oficios y recolección), 10 (revisión visual de la interfaz), 11 (tester y balance).

## Primera prueba del autor en Unity (2026-11-17)
Le gustó cómo se ve: esperaba algo más tosco. Sus ajustes de combate quedaron en DISENO.md ("Combate: ajustes tras la primera prueba"). Próxima tanda de código propuesta: aplicar esos ajustes en la arena y agregar las primeras habilidades para probarlas.
