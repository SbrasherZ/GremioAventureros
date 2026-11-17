# Estilos de arma y maestrías ocultas

Borrador para revisión (2026-11-17). Ideas del autor tras su primera prueba del combate, ordenadas por el asistente. Nada de esto está implementado.

## Tipos de daño y armadura (propuesta)
| Daño | Armas | Fuerte contra | Débil contra |
|---|---|---|---|
| Cortante | espada, katana, hacha | sin armadura y ligera; causa sangrado | armadura pesada |
| Perforante | estoque, daga, flechas, virotes | ligera y media; críticos más fáciles | pesada, salvo con penetración |
| Contundente | maza, martillo, guanteletes | armadura pesada y escudos; aturde | objetivos ágiles |

**Penetración de armadura** como estadística propia del arma: alta en lanza y martillo, baja en estoque. El estoque es para cazar asesinos y magos; la lanza y el martillo, para tanques. Un buen escudo frena lo contundente mejor que la armadura sola.

## Cuatro formas de empuñar
| Forma | Qué da |
|---|---|
| Un arma y la otra mano libre | movilidad, precisión y crítico; es la del Espadachín |
| Arma y escudo | defensa, golpe de escudo |
| Dos armas | más velocidad de ataque; el golpe de la segunda mano pega menos; menos crítico que con un arma sola |
| A dos manos | alcance y daño; más lento |

Regla base de las dos armas (idea del autor): una larga de una mano y una corta, o dos cortas. Dos largas, solo con maestría.

## Espadachín (ya está en el árbol: Guerrero, vía de la Técnica)
Definición del autor: guerrero muy ágil, con una espada en una mano y nada en la otra, que acosa con muchos golpes rápidos de poco daño cada uno; juntos equivalen al pesado de un guerrero de fuerza. Más pasos rápidos y habilidades que desplazan. No llega a la agilidad del asesino ni tiene su crítico o veneno. Necesita armadura ligera, o media tirando a ligera. Usa estoque: hay que habilitárselo al Guerrero.

## Maestría dual (oculta, para cualquier clase)
Se desbloquea por conducta: derrotar muchos enemigos con un arma en cada mano. Al desbloquearla se elige **una** entre varias:
- **Dual refinado**: más crítico con un arma en cada mano.
- **Velocista dual**: más velocidad de ataque.
- **Dual pesado**: permite un arma larga en cada mano; más daño, más lento.
- **Guardia dual**: parry más fácil con dos armas.

Reemplazaría a la idea de una clase oculta de "hojas gemelas" solo para el Guerrero, y deja al Espadachín mágico como su oculta.

## Más ideas de cosas ocultas por clase
- **Tirador — ballesta de mano**: ballesta a una mano, rápida y de poco daño. Con una en cada mano, una clase o maestría oculta de doble ballesta (nombre propio por definir; evitar "cazador de demonios", que es de juegos conocidos).
- **Tirador — ballesta de muñeca**: va en la mano secundaria y deja la principal para un arma cuerpo a cuerpo. Clic izquierdo golpea, clic derecho dispara (ocupa el lugar de la guardia). Alternativa descartable: una tecla para cambiar de arma.
- **Ladrón — hoja oculta**: golpe letal a un enemigo que todavía no lo vio. Sería la base de una oculta centrada en matar a escondidas, en vez de abrir el combate por la espalda. Límites sugeridos: no funciona contra jefes ni, sin restricciones, contra otros jugadores.

## Decisiones para el autor
1. ¿Triángulo de daño y penetración como están en la tabla?
2. ¿Dos armas largas solo con maestría?
3. ¿La maestría dual se elige una sola vez, o se puede cambiar pagando?
4. ¿Ballesta de muñeca con clic derecho, renunciando a la guardia?
5. ¿El golpe letal de la hoja oculta vale contra otros jugadores?

## Observaciones
- Cada estilo nuevo pide animaciones propias en primera persona; conviene sumarlos de a uno.
- Varias de estas ideas encajan como "maestrías" (pasivas ocultas que se desbloquean jugando) más que como clases enteras: son más baratas y sirven a todas las clases.

## Sigilo, detección y contras entre clases (ideas del autor, 2026-11-17)
- **El sigilo no es invisibilidad total**: deja indicios que un jugador atento puede leer (polvo que se levanta al caminar, huellas, un sonido leve).
- **El sigilo se mide por el nivel de la habilidad, no por una estadística** (corrección del autor): un asesino no puede subir Sabiduría, porque necesita Destreza y Suerte. Sigilo en nivel 1 levanta más polvo y hace más ruido; en nivel 5 casi no deja indicios y exige mucha más atención. Así se premia la percepción del jugador y no un número de la ficha.
- **Las pasivas de percepción restan niveles al sigilo ajeno**: una "alta percepción" baja en uno o más niveles el sigilo de quien acecha, y vuelve a mostrar sus indicios.
- **Detectar amenaza**: pasiva que avisa cuando alguien carga un ataque o lanza algo contra ti desde lejos. Avisa que te atacan, no desde dónde; eso lo deduce el jugador viendo la flecha o el hechizo.
- **Puntos de habilidad**: el autor se inclina por puntos que se reparten entre las habilidades para subirlas de nivel, lo que premia invertir en pasivas situacionales, defensivas y de entorno, y no solo en ofensivas. (HABILIDADES.md proponía mejora por uso; queda por decidir si conviven.)
- **Habilidades que no hacen daño pero cambian el combate**, muy propias del isekai: una visión que vuelve el entorno blanco y muestra marcas de calor; una marca de cazador que aumenta el daño contra el objetivo señalado y se cancela si atacas a otro. Ayudan a quien las usa bien y premian la exploración.
- **Habilidades de percepción**, activas o pasivas, para magos, samuráis y otros: concentrarse para revelar a los ocultos cercanos; un "sexto sentido" que avisa fuera de combate si hay un enemigo oculto en rango; un aviso cuando alguien está por atacar o está preparando un hechizo. Son ayudas visuales para leer el campo de batalla.
- **Cada clase debe tener con qué responderle a otra**: que nadie quede sin recurso frente a un estilo. Se juega con estrategia, no clicando sin pensar.
- **Enemigos con clase**: los enemigos usan habilidades parecidas a las de los jugadores, más algunas propias. Goblin arquero como tirador, goblin que se oculta, chamán goblin que usa magia, sectarios que invocan, manadas de lobos con roles (unos aguantan, otros flanquean). Propuesta del asistente: armar al enemigo como especie más modificadores más un juego de habilidades tomado del mismo sistema de recetas de los jugadores.
- **Más de cinco habilidades**: las cinco de base son el punto de partida. Se aprenden más con grimorios o con maestros (por ahora NPC, hasta que los jugadores puedan crear habilidades). Sigue valiendo el tope de habilidades equipadas a la vez.

## Progreso de habilidades y pasivas generales (autor, 2026-11-17)
- **Las habilidades mejoran por uso**: cuanto más se usa una, mejor.
- **Los puntos de habilidad se gastan en pasivas**, y además de las pasivas de cada clase hay **pasivas generales**, iguales para todos: Percepción (ver a los ocultos), Sistema inmune (los venenos duran menos), Ignífugo (el fuego dura menos), y otras por el estilo. Cada jugador reparte según a qué quiere estar preparado.

## Puntos débiles, crítico y rotura de armadura (autor, 2026-11-17)
- Tres capas de daño: **daño base**; **daño aumentado** por golpear un punto débil (la cabeza es el caso típico); y **crítico**, que es una probabilidad de golpe potenciado. Un crítico en un punto débil hace mucho más.
- El punto débil se alcanza **apuntando**, también cuerpo a cuerpo: quien dirige el golpe a la cabeza lo aprovecha.
- **Los cascos y protecciones cubren el punto débil** y mitigan ese daño, en jugadores y en enemigos.
- **Las armaduras pueden romperse en medio del combate**, las del enemigo y las del jugador, dejando el punto débil expuesto.
- **Enemigos gigantes**: para llegar a su punto débil hay que saltar o treparlos. Propuesta del asistente, más barata como primer paso: romperles las piernas o derribarlos para que la cabeza quede al alcance; trepar queda para más adelante.

## Derribos, gigantes y terreno (autor, 2026-11-17)
- **Derribar**: castigar mucho las piernas o romperle la guardia a un enemigo grande lo hace arrodillarse o caer, y deja la cabeza al alcance.
- **Subirse al enemigo**: en enemigos gigantes, los hombros funcionan como un piso donde un jugador puede pararse y golpear la cabeza. El enemigo puede sacudírselo o agarrarlo y tirarlo al suelo; caer bien evita el daño. Es más barato que trepar, porque usa una plataforma y no una animación de escalada.
- **Terreno que cambia**: zonas que frenan, creadas por habilidades: lodo o arenas movedizas de un mago, una flecha que deja hiedra que ralentiza. Entra en el sistema de recetas como forma "área en el suelo" con efecto de lentitud.

## Peso, empuje y derribos como sistema general (idea del autor, 2026-11-17)
Sin aprobar; anotado tal como lo dictó.
- **El peso no es solo para el golpe de escudo**: es la base de todo lo que mueve al enemigo: martillazos que empujan, habilidades de gravedad, agarres, barridos.
- **Importa quién mueve a quién**: un espadachín ligero casi no mueve a un tanque; un tanque con martillo lanza a un liviano contra la pared.
- **Chocar contra el entorno hace daño**: pared o piso. El combate debe premiar usar el entorno y posicionarse.
- **Agarres y derribos**: un tanque puede agarrar y estrellar contra el piso o la pared; un monje desestabiliza y barre las piernas. Al monje le cuesta mucho más tirar a un tanque que a un asesino, salvo que sea muy fuerte.
- **Levantarse depende del build**: el asesino cae, rueda y se estabiliza rápido (pasiva o similar); el tanque con armadura pesada queda tirado y tarda en levantarse.
- **Tono**: tiene que verse como un anime; combate movido y que se analice, no "ir, pegar y ya".

Por decidir: si el peso se muestra como número o como categoría; la fórmula del forcejeo; cuánto daño hace el choque; qué pasiva da la caída con giro.

### Agregados al forcejeo (autor, 2026-11-17)
La regla de forcejeo quedó aprobada (ver DISENO.md). Esto es lo que falta diseñar encima:
- **Desprevenido**: agarrar a alguien desprevenido da ventaja en el forcejeo; si no, quien pelea con destreza nunca podría mover a alguien muy fuerte.
- **Hechizos que tiran**: la potencia del hechizo se calcula contra el peso del objetivo, así no te tiran siempre.
- **Mochila**: su peso suma aplomo, pero hace más lento y baja la regeneración de vigor, para que cargarse no sea la respuesta obvia; hay que equilibrar.
- **Soltar la mochila**: se puede soltar en combate y queda a la vista en el piso, con el riesgo de que alguien se la lleve.

### Golpes que mandan a volar y peso en kilos (autor, 2026-11-17)
Sin aprobar.
- **Un pesado con mucha fuerza contra alguien liviano no solo hace daño: lo manda a volar** hacia donde va el golpe, "como un batazo". De costado sale despedido de costado; de arriba hacia abajo "come piso".
- No es para nivel 1: hace falta mucha fuerza, un arma pesada (martillo grande) o un bufo de fuerza. Tiene que verse bien, a lo anime; piensa en invasiones.
- **Peso en kilos**: el personaje tiene un peso propio visible (70, 80 kg) más todo lo que lleva encima. Los enemigos igual (un goblin, 40 o 50 kg). Un golpe tiene que superar ese peso para lanzarlo. Revisa la decisión anterior de mostrar solo la categoría.
