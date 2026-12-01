# Enemigos de rango E (2026-11-30; los cuatro y el jefe, aprobados por el autor; las versiones fuertes y el modo de modelarlos, propuestos)

Para los niveles 16 a 20. Sale de `enemigos.md` §3 y `catalogo_enemigos.md` §2.1 y §2.6; respeta «evolución por tier, sin recolores» (autor, 2026-11-17): nada de lobos o slimes iguales con más vida. El autor pidió después potenciar también a los de F para los mapas E (abajo): variantes con cuerpo y conducta propios, no solo color.

## Elegidos: cuatro enemigos y un jefe

| Enemigo | Qué hace | Se vence | Vida (golpes) | Exp. | Modelo |
|---|---|---|---|---|---|
| **Soldado hobgoblin** | Avanza en bloque con escudo; si le pegan tres básicos seguidos bloquea o se aparta; parry solo al pesado, con destello antes; golpe de escudo | Variar golpes, romper guardia, rodear | 8 | 40 | Cuerpo del caudillo, más chico, con armadura y escudo del kit nuevo |
| **Esqueleto** (espada o arco) | Sin miedo ni dolor: los básicos no lo interrumpen; se rearma una vez si no lo remata un pesado o arma contundente. Inmune a veneno y sangrado | Golpe contundente, luz | 6 | 32 | Uno nuevo, humanoide, con los clips que ya hay |
| **Araña tejedora** | Cae del techo, teje redes en el suelo (inmovilizan 1,5 s) y muerde al atrapado con veneno; huye arriba con poca vida | Mirar el suelo y el techo, fuego, antídoto | 5 | 34 | Uno nuevo, patas por código y cuatro clips |
| **Bandido** | Pelea como otro jugador: bloquea, esquiva, parry, pociones con 30 % de vida, humo (2 s); a veces se rinde | Leerlo, castigar lo que repite | 6 | 36 | Ninguno: personaje con ropa de las familias ya hechas |
| **Jefe: Caballero hueco** (cripta) | Armadura vacía con espada y escudo. Al 60 % suelta el escudo y encadena; al 25 % se desarma y se recompone si no recibe un golpe contundente en 8 s | Contundente, luz, romper guardia | ×12 | 400 | Las Placas del Caballero sin cuerpo adentro |

El caudillo hobgoblin que ya existe pasa a ser el jefe de las fortalezas E, con dos soldados al 60 %.

## Dónde aparecen
- **Fortaleza y cueva E**: hobgoblins con chamán goblin. **Cripta**: esqueletos y Caballero hueco (hoy la cripta ya reparte zombis y esqueletos en las reglas, sin cuerpo). **Cueva y bosque**: arañas. **Caminos y encargos**: bandidos.
- Los enemigos de F siguen en E como escolta o relleno, nunca solos.

## Números
- Experiencia: `enemigos.md` §6.1, sin cambios. El presupuesto de una sala E es 150 (hoy 60 en F): tres o cuatro hobgoblins por sala.
- La vida va en golpes de un personaje de su tier; el valor real se mide con un guerrero nivel 16 de equipo Poco común, no se inventa.
- Daños propuestos: básicos 8 a 12 % de la vida del jugador, pesados 15 a 20 %, jefe hasta 30 %.
- Del 16 al 20 son 6.690 de experiencia; a ojo, de 7 a 10 mazmorras E.
- Botín de `enemigos.md` §8.1: malla rota, insignia de clan, hueso antiguo, polvo de tumba, seda de araña, glándula de veneno, carta del bandido.

## Un ejemplo de sala
Cripta, sala de nichos: tres esqueletos de espada y uno de arco. Los de espada avanzan parejo; el arquero queda atrás, en una tarima. El que pelea con maza los deja sin rearmarse; el de daga los derriba pero vuelven: hay que rematar con el pesado. Al fondo, la puerta del Caballero hueco.

## Orden y costo
1. Bandido (sin arte). 2. Soldado hobgoblin. 3. Esqueleto y Caballero hueco (las Placas ya están). 4. Araña (lo más caro). Neon hace las reglas y la IA; Claude, los modelos y la revisión.

## Versiones fuertes de los de F (pedido del autor, propuesta sin aprobar)

| Base | Versión E | Qué cambia en el cuerpo | Qué cambia en la pelea |
|---|---|---|---|
| Lobo | **Lobo huargo** | Más alto, melena, cicatrices, colmillos largos | Derriba al que carga; aúlla y la manada ataca a la vez |
| Lobo | **Lobo de escarcha** | Pelaje blanco largo, cuernos de hielo | Deja hielo al saltar; congela si muerde por la espalda |
| Goblin | **Goblin saqueador** | Piezas sueltas de armadura robada (las del juego) y arma buena | Fingida de huida y vuelta; usa escudo |
| Goblin | **Chamán pleno** | Máscara de hueso, báculo, fetiches | Tres hechizos en vez de dos; levanta barrera a los suyos |
| Slime | **Slime ácido** | Cuerpo translúcido con restos de armas adentro | Corroe el bloqueo; al dividirse deja charco |
| Slime | **Slime acorazado** | Placas y escudos flotando adentro | Se abre solo tras el golpe pesado |

## Cómo se modelan (nadie esculpe criaturas desde cero)
1. **Goblin y hobgoblin**: modelo descargado de uso comercial libre y modificable (el autor rechazó teñir un humanoide de verde), con nuestras texturas 2K, armas y piezas. El bandido, sí, es un personaje del juego. Candidatas: `investigacion/criaturas_candidatas.md`.
2. **Esqueleto**: descarga gratuita de uso comercial (Mixamo permite usar sus personajes en videojuegos) con las animaciones que ya hay.
3. **Bestias** (lobos, araña): malla y esqueleto descargados de uso comercial libre; nosotros hacemos texturas 2K, variantes por claves de forma y animaciones. Falta verificar licencia de cada una.
4. **Slimes**: por código, con un material mejor.
5. **Caballero hueco**: las Placas sin cuerpo.
Primera prueba, antes de producir: **un lobo descargado y vestido a nuestra calidad, al lado del actual**. Si no sale, se busca otra base; no se sigue con los demás.

## Un solo estilo (regla del autor, 2026-12-01; cómo, propuesto)
Todo modelo descargado pasa por la misma receta antes de entrar al juego:
1. **Material**: el mismo shader de las armaduras, con texturas 2K propias (pelo, piel, hueso, quitina, hierro de Poly Haven) sobre la forma del modelo; no se usa la textura original salvo como guía de color.
2. **Color**: misma paleta y misma franja de brillo y saturación que personajes y armaduras; los pintados a mano muy saturados (13, 14, 21) se bajan.
3. **Relieve y rugosidad**: misma densidad de textura por metro y mismo rango, para que ninguno se vea de plástico ni de dibujo.
4. **Forma**: mismos grosores de rasgo y ojos; los muy caricaturescos (21, 22) se corrigen de proporción o quedan fuera.
5. **Equipo**: armas, cinturones y armaduras del juego en los humanoides, como puente con los personajes.
6. **Luz**: se juzga en plaza de día, de noche y cueva, al lado de un aventurero.
Prueba primero: una fila con lobo, goblin, hobgoblin, esqueleto y bicho del enjambre junto a un aventurero; si uno no se integra, se cambia.

## Dudas
1. ¿Van estos cuatro y el jefe, o cambiás alguno por el gólem o el hombre lagarto?
2. ¿El bandido que se rinde da elección (perdonar: menos botín, una misión nueva) o queda para después?
3. ¿La araña en la pre-beta? Es la más cara y la única con cuerpo nuevo de verdad.
