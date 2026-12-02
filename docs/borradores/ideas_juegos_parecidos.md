# Ideas de los juegos parecidos (2026-12-02, propuesta sin aprobar)

Pedido del autor: «esos juegos que pasaste, analizalos y fijate qué podríamos agregar a este juego que falte o mejore el contenido y atractivo». Fuente: páginas de Steam leídas el 2026-12-02. No se pudo leer el texto de las reseñas, y cinco de los seis juegos tienen entre 0 y 5 reseñas, así que se sabe poco de cómo los recibió el público.

## Los seis juegos, en una línea

| Juego | Qué es | Estado |
|---|---|---|
| Isekai Guild Simulation | 2D, mandar guerreros a pedidos del pueblo, fusionar objetos, reputación que sube o baja | Salió, 2,49 USD, 5 reseñas |
| Isekai Adventurer Guild | Rol táctico 2D tipo roguelite; 15 aventureros con historia propia | Acceso anticipado, 7,79 USD, 71 % de 112 |
| Isekai Guild | Rol 2.5D con diálogos de novela visual; ejecutivo reencarnado; muerte permanente; decorar la sede sube la moral; rivales que reaccionan | Sin salir; en inglés y español |
| Guild Master (Recoil Mojo) | 3D cómodo: manejás un héroe y los otros 9 trabajan solos; avanza sin estar jugando; cooperativo de 4 | Salió, 5,69 USD, 1 reseña |
| Guild Master Simulator | Colonia estilo RimWorld: aventureros con necesidades, ánimo, heridas y relaciones; misiones narradas según sus rasgos | Sin salir |
| Guildmaster's Quest | Isekai de estrategia y política: cada muerte del mundo despierta a los generales del Rey Demonio; nobles, gremios rivales, préstamos y mercado negro | Sale en 2027 |

**Lo que nadie tiene**: ninguno es en primera persona, ninguno es 3D con personajes de verdad y **ninguno está pensado para streamers ni para el chat**. Ese lugar está libre, y es el nuestro.

**Lo que ya tenemos** (no hace falta copiarlo): rangos F a S, tablón y recepción, personalidad con amistades y rivalidades, parte narrado al volver, muro de caídos, felicidad que hace irse al aventurero, préstamos de la Corona, rango del gremio, guerras entre reinos, pueblo con parcelas y viewers del chat como aventureros.

## Propuestas, de más a menos conveniente para la fase 1

1. **La decoración sube la felicidad** (de *Isekai Guild*). Hoy las piezas de afuera y de adentro son solo de adorno. Propuesta: cada pieza suma «ambiente» al gremio, con un tope por tipo para que no convenga llenar todo de macetas. El ambiente sube un poco la felicidad diaria de los aventureros, que ya existe en el diseño. Así comprar decoración tiene sentido de juego. Costo: chico.

2. **Cada muerte alimenta al Rey Demonio** (de *Guildmaster's Quest*, adaptado a nuestro mundo). Los caídos de todos los gremios del reino llenan una barra de la Sima o del Heraldo Oscuro. Al llenarse aparece un evento grande: un general o una oleada contra el pueblo, que también se pelea. Le da peso al muro de caídos y una amenaza común para el stream («chat, no se mueran que se despierta»). Costo: mediano. Hay que encajarlo con `MUNDO.md`.

3. **Mientras no estabas** (de *Guild Master*). Al cargar la partida, los días que pasaron en pausa se simulan rápido con un tope, y el gremio te recibe con un resumen: quién volvió, quién subió de rango, quién se fue y quién murió. Sirve para que el streamer arranque cada directo con novedades. Costo: mediano. Las reglas ya corren sin Unity (`Core/`).

4. **Historias propias de los aventureros del chat** (de *Isekai Adventurer Guild*). Cada aventurero de un viewer tiene un arco corto de 3 o 4 capítulos, que se abre al subir de rango (D, C, B). Por ejemplo, el rival de su infancia aparece en otro gremio, o el arma de su padre está en una mazmorra. Se arma con plantillas procedurales y con su personalidad. Para el viewer es su personaje con su historia, contada en pantalla. Costo: mediano, sobre todo de escritura en `Narrativa.json`.

5. **Gremio rival en el reino** (de *Isekai Guild* y *Guildmaster's Quest*). Un gremio de NPC del mismo reino compite por los contratos de la Corona. Si te va bien, te provoca: te quita un encargo, recluta a un aventurero tuyo que está infeliz o te desafía a duelos en el campo de entrenamiento. Le da rivalidad a la fase 1 sin necesidad de red, y prepara las guerras online. Costo: mediano.

6. **Heridas que duran días** (de *Guild Master Simulator*). Volver inconsciente deja una herida con días de reposo: un brazo, una pierna o la cabeza, cada una con su penalización. Se cura antes en el templo o con una enfermería, que sería una pieza de construcción con efecto. Une la muerte con la construcción. Costo: chico a mediano.

7. **Festivales del calendario** (de *Guildmaster's Quest*). Una semana de fiesta por estación, con la feria más llena, misiones especiales y adornos que el pueblo pone solo. Son eventos para hacer un directo temático. Costo: mediano.

8. **Rumores en la taberna** (de *Isekai Guild Simulation*). Los aventureros comentan en voz alta lo que pasó: «dicen que el gremio vende espadas malas», «el Jefe pagó bien a los que volvieron de la cripta». Es la reputación hecha diálogo, y le da vida a la sala sin sistemas nuevos. Costo: chico.

## Lo que no conviene copiar

- **Fusionar objetos** (*Isekai Guild Simulation*): choca con el herrero, las recetas y la historia de cada objeto.
- **Política de nobles con chantaje** (*Guildmaster's Quest*): es otra escala; queda para la fase de continente y reinos.
- **Muerte permanente sin vuelta** (*Isekai Guild*): con viewers duele demasiado. El diseño ya tiene muerte con pérdida de equipo, seguros y karma.

## Para decidir

Qué números entran en la fase 1 y en qué orden. Mi recomendación es 1, 2 y 3 primero: decoración con sentido de juego, una amenaza común para el chat y novedades al empezar cada directo.

## Respuesta del autor (2026-12-02)

- 1, decoración: bien para un jugador; en línea no sirve.
- 2, Rey Demonio: la barra se llena con **encargos y mazmorras fallados**, no con muertes. En línea, a veces se sube la dificultad a propósito para que haya fallos; en un jugador, no.
- 3, mientras no estabas: **descartado**. En un jugador los días no pasan sin el Jefe; en línea atienden recepcionistas jugadores y un encargado con permisos.
- 4, historias propias: sin respuesta todavía.
- 5, gremio rival NPC: **sí**, en un jugador.
- 6, heridas: **ya están hechas** (este análisis no las encontró en los documentos).
- 7, festivales: **ya hablado; construirlo**, con un calendario que sirva para algo.
- 8, rumores: **con los globos de texto** de los aventureros.
