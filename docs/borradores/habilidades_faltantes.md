# Habilidades que faltan: enfoque propuesto (2026-11-22, sin aprobar)

Borrador del chat de habilidades (carril A). **No hay código ni cambios en `HABILIDADES.md` todavía**: primero el sí del autor. Hecho leyendo `HABILIDADES.md`, `DECISIONES.md`, `DISENO.md`, el relevo de `ESTADO.md`, el diagnóstico y el código real (`Core/Skills.cs`, `Passives.cs`, `Duel.cs`, `Outing.cs`, `Enemies.cs`; `Game/ArenaPlayer.cs`, `ArenaBootstrap*.cs`). **No corrí Unity ni pruebas.**

## 1. Qué hay hoy (verificado en el código)

| Clase | Activas hechas | Pasivas hechas | Falta |
|---|---|---|---|
| Guerrero | 5 (Tajo Ancho, Embestida, Aliento de Guerra, Golpe Quebrantador, Remolino) | 8 de clase | evolución, dominio, sellos |
| Tirador | 5 (Ráfaga, Abanico, Par de Saetas, Repliegue, Aguacero) | 5 de clase | idem |
| **Hechicero** | **5** (Dardos Mágicos, Onda de Maná, Chispa del Foco, Orbe Arcano, Rayo de Maná) | 8 de clase | idem. **El diagnóstico dice «solo Guerrero y Tirador»: está desactualizado** |
| Caballero, Luchador, Ladrón, Brujo, Sanador | **0** | 0 (solo las 8 generales sirven a cualquiera) | todo |

Hallazgos que cambian el plan:
1. **Las 5 clases sin habilidades no pueden salir a una cueva.** `OutingRules.BlockReason` devuelve `UnskilledClass` si la clase no está en `DuelRules.SkilledClasses`; el mostrador muestra «clase sin habilidades todavía». Meter una clase en esa lista la habilita como compañero.
2. **Una habilidad es una receta de datos** (`SkillRecipe`): forma (cuerpo a cuerpo, cono, área, propio, disparo, suelo, línea), efectos (daño, estado, desplazarse, empujar, bono propio, proyectil guiado, estado del elemento, silencio), recurso (solo vigor o maná), costo, preparación y enfriamiento. `SkillBar` cobra y controla el enfriamiento. **El nivel de desbloqueo se guarda pero no se exige**: las 5 están disponibles desde el nivel 1.
3. **El jugador** las lanza con las teclas 1 a 5 (`ArenaPlayer.UseSkill`; el HUD las dibuja con costo y cuenta atrás). **Un NPC** las usa porque `EnemyCatalog.FromRecipe` convierte cada receta en un combo de IA: 50 % de probabilidad de elegir una habilidad que sea **elegible por distancia** (`DuelRules.SkillEligible`). No lee la situación (a quién cura, a quién protege).
4. **El Jefe, en la cueva, sale con el set del Guerrero** (`preset` nulo → `SkillCatalog.Warrior`); no encontré dónde se elija otra clase para el Jefe.
5. **Hoy ninguna receta puede**: curar, dar escudo o Guardia (el único bono propio es Fortaleza y Celeridad), provocar, aturdir, limpiar estados, gastar vida o ki, tener condición (por la espalda, al recibir golpe), ni invocar. **Los enemigos no tienen provocación**: reelijen objetivo por cercanía (`ArenaEnemy`, `AllyTuning.Retarget*`). Todo eso son piezas nuevas del motor.
6. `HABILIDADES.md` §2.5 y §2.6 (Tirador y Hechicero) **están viejas**: el autor las rehízo el 2026-11-17 y 18 (Hechicero de maná puro). Mandan `DECISIONES.md` y el código.

## 2. Qué pide la porción vertical, de verdad

«3 a 5 habilidades usables por clase presente» **ya se cumple** con las tres clases que existen. Lo que falta no es cantidad sino **roles**: hoy las tres son de daño, y la cueva con jefe no pide leer nada (todos pegan). Faltan quien aguante y quien flanquee. Y limitar la cueva a tres clases deja afuera a 5 de las 8 en el salón.

## 3. Enfoque y orden

**Ola 1 (para la cueva con jefe): Caballero y Ladrón, 3 habilidades cada una** (las de nv 1, 5 y 10; las de nv 18 y 26 después). Juntos con Hechicero o Tirador forman el triángulo aguantar / flanquear / castigar a distancia, y el jefe se vuelve un problema de posición.
**Ola 2: Sanador** (pide las piezas más caras: curar, aliado como destino, IA que cure).
**Ola 3, después de la porción: Luchador (ki, recurso nuevo) y Brujo (Maldición, vida como costo).**

Piezas nuevas del motor, todas como datos en `Core/Skills.cs` (el azar y los tiempos entran por parámetro; nada de Unity en `Core/`):

| Pieza | La usan | Costo |
|---|---|---|
| `Provoke` (los enemigos elegidos te atacan N s; el jefe lo resiste) | Caballero | medio: toca la elección de objetivo en `ArenaEnemy` |
| `Buff.Guard` (−% daño recibido) en `BuffSet` | Caballero | bajo |
| `Stun(s)` como efecto de receta | Caballero, luego Luchador | bajo: el enemigo ya se aturde por guardia rota y parry |
| Condición «por la espalda» (+% daño) | Ladrón | bajo: `BehindAngle` ya existe en combate |
| `Stealth` (los enemigos te pierden N s) | Ladrón | medio: hay `Senses.cs` de la cueva |
| `Heal` / destino aliado / `Cleanse` | Sanador | alto |

**Cómo se leen en combate** (regla para todas: **toda habilidad tiene un aviso visible y una pista de cuándo usarla**):
- Anillo en el suelo y chorro de sonido al lanzarla (`Fx.AreaBurst` ya existe).
- Ícono sobre el enemigo afectado (provocado, aturdido), como el de estados.
- El HUD ya muestra costo y cuenta atrás; sumar el color del recurso.
- **Sinergia buscada**: el Caballero provoca → el jefe da la espalda a los demás → el Ladrón gana daño por la espalda. Premia coordinar y leer el cuadro, no solo pegar.
- **Cuidado**: el autor ya vio que «atraer al jefe mientras los compañeros le pegan por la espalda lo volvió trivial» (2026-11-18). Por eso el jefe resiste la provocación (propuesta: 3 s y luego 8 s inmune, como la regla de control).

**Para los NPC** (compañeros): ampliar `SkillEligible` con una condición por tipo: provocar si hay 2 o más enemigos a 8 m o si el jefe ataca a un aliado; Guardia antes de un golpe fuerte del jefe; puñalada si está a su espalda. Es poca lógica, pero es **la parte que más se va a sentir** en la cueva.

**Cómo se ejecuta**: aprobado el enfoque, el código va a `agy` (Hydrogen) **un encargo chico por pieza**, uno por vez (Unity de una sola instancia), con pruebas en `SkillTests`. Archivos que toca: `Skills.cs`, `Duel.cs` (`SkilledClasses`, `Skills`, `SkillPower`, `Style`), `ArenaBootstrap.Stats.cs` (`SkillSet`), `DisplayText.cs` (nombres), `ArenaPlayer.cs`/`ArenaEnemy.cs` (efectos nuevos), `Enemies.cs` (`FromRecipe`). **Hoy otras sesiones trabajan en `Enemies/Cave*`**: hay que coordinar para no pisarse.

## 4. Clase de ejemplo: Caballero (3 habilidades)

Recurso: vigor. Escala con FUE; el aguante de las duraciones, con CON. Necesita escudo en mano (como ya pide la guardia). **Se cambió una del documento viejo**: *Golpe de Broquel* repetía el golpe de escudo que el Caballero ya tiene (guardia + clic izquierdo), así que sube a su lugar una que hace algo que el básico no hace.

| Nv | Habilidad | Qué hace | Costo | Enfriamiento | Cómo se lee en pantalla |
|---|---|---|---|---|---|
| 1 | **Desafío** | Los enemigos a 8 m te atacan a ti durante 5 s. Los comunes obedecen; el jefe lo resiste (3 s y luego 8 s inmune). Sin daño | 10 vigor | 12 s | Anillo naranja que se expande desde el suelo y un grito corto; cada enemigo afectado lleva un ícono de escudo sobre la cabeza y gira hacia ti; el ícono se apaga solo cuando termina |
| 5 | **Postura Férrea** | 8 s de −20 % de daño recibido (Guardia). Solo sobre ti | 10 vigor | 16 s | Brillo acerado en los bordes de la pantalla y ícono de Guardia con cuenta atrás; el escudo cambia a un tono más claro |
| 10 | **Embate de Escudo** | Corres 8 m hacia adelante y golpeas con el escudo: daño 100 %, empuje más fuerte que el de Embestida de Hombro (el choque de pesos decide si lo mueves o rebotas) y aturdimiento de 0,6 s si lo mueves | 20 vigor | 14 s | Estela de polvo en el trayecto, hit-stop corto al chocar y el ícono de aturdido sobre el enemigo; si no lo mueves, rebotas (y se nota) |

Cómo la usa un NPC Caballero: Desafío cuando tiene 2 o más enemigos a 8 m o el jefe pega a un compañero; Postura Férrea cuando el jefe empieza un golpe fuerte; Embate sobre el enemigo que corre hacia el más débil.

Piezas nuevas que pide: `Provoke`, `Buff.Guard`, `Stun`.

## 5. Pros, contras y riesgos

**Pros**
- Convierte la cueva en un problema de roles y de posición, no de daño.
- Casi todo lo nuevo son datos y 3 o 4 piezas chicas; el resto reutiliza lo existente (dash, empuje, `BehindAngle`).
- Cada clase nueva habilita a un tipo más de aventurero en el salón.

**Contras y riesgos**
1. **Las piezas de motor son lo caro, no las recetas.** Provocar y curar tocan la IA de enemigos y compañeros, que es código compartido con las sesiones de cueva y enemigos. Riesgo de choques y de regresiones en las 600 pruebas.
2. **Provocar puede romper al jefe** (ya pasó con el jefe atraído). Hay que dejar el límite escrito y probarlo jugando; si se siente trivial, bajar la duración o dejar al jefe inmune.
3. **La IA de compañeros que no lee la situación arruina al Caballero y al Sanador**: un tanque que provoca cuando no toca es peor que uno que no existe. Hay que invertir en las condiciones por tipo.
4. **Todo sin jugar.** Los números de `HABILIDADES.md` son provisionales y el autor no probó a mano ni las tres clases de hoy; sumar más antes de jugarlas acumula deuda.
5. **Alcance.** El diagnóstico pidió congelar el ancho. Dos clases nuevas son ancho, aunque servidas al objetivo de la cueva. Si el autor prefiere cerrar primero la porción con lo que hay, la alternativa honesta es **no agregar clases ahora** y jugar la cueva con Guerrero, Tirador y Hechicero.
6. **El nivel de desbloqueo no se exige**: con 3 habilidades desde el nivel 1 un recién llegado ya las tiene todas; está bien para la porción, mal para el progreso.
7. **Documentación vieja**: hay que poner al día `HABILIDADES.md` §2.5 y §2.6 y el diagnóstico.

## 6. Decisiones del autor que faltan

1. ¿Agregamos clases para la porción (Caballero y Ladrón primero) o la cerramos con Guerrero, Tirador y Hechicero?
2. ¿3 habilidades por clase nueva en esta ola (nv 1, 5, 10) y las otras 2 después?
3. Caballero: ¿se cambia Golpe de Broquel por Embate de Escudo? ¿El jefe resiste la provocación (3 s y 8 s inmune)?
4. ¿Qué clase juega el Jefe en la cueva? Hoy sale con el set de Guerrero y no hay dónde elegir.
5. ¿El Sanador entra en la ola 1 o 2? (Cuesta más y pide IA que cure.)
6. ¿El Ladrón con sigilo en la cueva aprovecha la percepción de `Senses.cs`? ¿Le damos prioridad?
7. ¿Se exige el nivel de desbloqueo ya, o queda para después?
8. ¿Se pone al día `HABILIDADES.md` (§2.5, §2.6) con lo que ya manda en el código?
