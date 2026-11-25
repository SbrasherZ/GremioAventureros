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

**Ola 1 (para la cueva con jefe): Caballero y Ladrón, 5 activas y 8 pasivas cada una** (corrección del autor; se construyen en tandas: primero nv 1, 5 y 10, luego nv 18 y 26, luego las pasivas). Juntos con Hechicero o Tirador forman el triángulo aguantar / flanquear / castigar a distancia, y el jefe se vuelve un problema de posición.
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

## 4b. Ladrón (3 habilidades, sin aprobar; el autor eligió Caballero y Ladrón el 2026-11-22)

Recurso: vigor. Escala con DES; dagas en mano. Identidad: **castigar la posición**. Cambié *Salto Ventajoso* por *Velo de Humo* en esta ola: teletransportar a la espalda del objetivo es más motor que la ola 1 necesita.

| Nv | Habilidad | Qué hace | Costo | Enfriamiento | Cómo se lee en pantalla |
|---|---|---|---|---|---|
| 1 | **Puñalada Doble** | Dos puñaladas de 60 %. Si el enemigo te da la espalda (`BehindAngle`), cada una pega +60 % | 10 vigor | 5 s | Dos destellos; por la espalda, destello dorado y la nota «por la espalda» |
| 5 | **Daga Arrojadiza** | Lanza una daga a 18 m, daño 120 %. Sirve para el lanzador o para el que huye | 10 vigor | 6 s | Daga con estela que gira; al impactar, clavada un instante |
| 10 | **Velo de Humo** | Saltas 4 m atrás, 4 s de sigilo (los enemigos te pierden salvo a menos de 2 m) y Celeridad | 10 vigor | 12 s | Nube de humo donde estabas, bordes oscurecidos mientras dura y «?» sobre los enemigos que te perdieron |

Piezas nuevas: **bono por la espalda** (receta), **arrojar con arma cuerpo a cuerpo** (hoy los disparos exigen arco; basta un marcador `Thrown` en la receta) y **sigilo** (la más incierta: depende de cómo los enemigos te perciben). Un NPC Ladrón usa Puñalada si está a la espalda del enemigo, la daga contra el que ataca a un aliado desde lejos y Velo cuando baja de 40 % de vida.

## 4c. Corrección del autor (2026-11-22): 5 habilidades y 8 pasivas por clase

Cada clase nueva lleva **5 activas y 8 pasivas** (6 numéricas y 2 de regla, `DECISIONES.md` 2026-11-17), no 3. Las 3 de cada ejemplo son las primeras; el resto va en encargos siguientes. Hoy: Guerrero 8 pasivas, Hechicero 8, **Tirador solo 5** (le faltan 3 desde que salió Disparo Disuasorio; queda como pendiente aparte).

**Las 2 que faltan, propuestas (sin aprobar)**

| Clase | Nv | Habilidad | Qué hace | Costo / enfr. | Piezas nuevas |
|---|---|---|---|---|---|
| Caballero | 18 | **Pisotón de Hierro** (reemplaza a *Carga de Escudo* del documento viejo, que repetía al Embate) | Pisas fuerte: daño 80 % a todos a 3 m, empuje 40 y aturdimiento 0,6 s a los que muevas. Es la salida del tanque cuando lo rodean | 25 vigor / 16 s | ninguna (área + empuje + aturdir) |
| Caballero | 26 | **Contragolpe de Escudo** | Alzas el escudo 0,8 s; si te golpean en ese lapso, devuelves 250 % y aturdes 1,5 s. Premia leer el golpe del jefe | 15 vigor / 10 s | condición «al recibir un golpe» |
| Ladrón | 18 | **Salto Ventajoso** | Marcas a un enemigo a 10 m y apareces a su espalda con 120 % de daño; prepara la Emboscada | 20 vigor / 14 s | puntería marcada (ya existe) + «aparecer detrás» |
| Ladrón | 26 | **Emboscada** | Golpe de 200 %; +150 % si el enemigo te da la espalda o sales del sigilo. Su golpe más fuerte | 25 vigor / 16 s | condición «desde el sigilo» (pide el comportamiento del sigilo) |

**Pasivas (8 por clase).** Ya están diseñadas en `HABILIDADES.md` §4.4 (Caballero: Brazo de Muralla, Escudo Hondo, Inamovible, Voz de Mando, Ancla de Odio, Hábito de Hierro, Filo tras el Escudo, Ventana Larga. Ladrón: Pasos Mudos, Desaparecer, Ventaja, Pulso Frío, Punto Vital, Reflejos, Mano Suelta, Sin Peso). **Problema**: la regla del autor del 2026-11-18 dice que **una pasiva afecta a toda la clase, nunca a una sola habilidad** y varias del documento viejo nombran una (Voz de Mando → Desafío, Ventana Larga → Contragolpe, Mano Suelta → Daga Arrojadiza). Hay que reescribirlas **por tipo de habilidad** (provocar, aturdir, proyectil, desplazamiento) antes de construirlas. Se hace después de las activas, cuando el autor vea la lista reescrita.

## 4d. Pasivas reescritas y cómo se consiguen las habilidades (2026-11-22, sin aprobar)

**Pasivas: 8 numéricas por clase, de 5 rangos** (así están construidas las del Guerrero y el Hechicero; las «de regla» del documento viejo se volvieron numéricas, como Canal Abierto). Regla del autor: actúan **por tipo**, nunca sobre una habilidad.

Caballero (valores del rango 1 al 5):
| Pasiva | Efecto |
|---|---|
| Brazo de Muralla | −6 / 12 / 18 / 24 / 30 % vigor por golpe bloqueado |
| Escudo Hondo | el bloqueo absorbe +3 / 6 / 9 / 12 / 15 puntos más (tope 95 %) |
| Inamovible | +8 / 16 / 24 / 32 / 40 % de aplomo contra empujes (el forcejeo de pesos) |
| Hábito de Hierro | la armadura pesada te frena −10 / 20 / 30 / 40 / 50 % menos |
| Voz de Mando | las provocaciones y la Guardia duran +1 / 2 / 3 / 4 / 5 s |
| Filo tras el Escudo | tras bloquear un golpe, tu siguiente ataque pega +10 / 20 / 30 / 40 / 50 % (5 s) |
| Baluarte Vivo (2026-11-22, en lugar de Parada Larga) | +4 / 8 / 12 / 16 / 20 % de vida máxima mientras lleves escudo o armadura pesada |
| Golpe Seco | tus aturdimientos duran +0,1 / 0,2 / 0,3 / 0,4 / 0,5 s |

Ladrón (el «asesino» propiamente dicho es una especialización del rango B, vía Filo):
| Pasiva | Efecto |
|---|---|
| Pasos Mudos | el sigilo dura +0,6 / 1,2 / 1,8 / 2,4 / 3 s |
| Ventaja | +4 / 8 / 12 / 16 / 20 % de daño en cualquier golpe por la espalda (bajado a la mitad por el autor, 2026-11-22) |
| Pulso Frío | +5 / 10 / 15 / 20 / 25 % de daño crítico (bajado a la mitad por el autor, 2026-11-22) |
| Punto Vital | +2 / 4 / 6 / 8 / 10 % de probabilidad de crítico contra quien no te tiene de blanco |
| Reflejos | tras esquivar, Celeridad 1 / 1,5 / 2 / 2,5 / 3 s |
| Mano Suelta | las habilidades de desplazamiento y las arrojadas enfrían −5 / 10 / 15 / 20 / 25 % |
| Desvanecer | matar te da sigilo 0,5 / 0,75 / 1 / 1,25 / 1,5 s (una vez cada 8 s) |
| Sin Peso | con armadura ligera o sin ella, el esquive recorre +0,2 / 0,4 / 0,6 / 0,8 / 1 m |

Riesgo: Ventaja y Pulso Frío se multiplican (riesgo 4 de `HABILIDADES.md` §7.2); tope de crítico 40 %.

**Cómo se consiguen las 5 activas.** Hoy el nivel de cada receta se guarda pero no se exige: las 5 salen desde el nivel 1. El calendario viejo (1, 5, 10, 18, 26) hace esperar 25 niveles por la última. Propuesta para **tener solo 5**: nivel **1, 4, 8, 12, 15**: el rango F termina en el 15, así que la 5.ª (la Definitiva, 5.ª ranura) llega con el ascenso a E, y un grupo de la cueva F ya tiene 3 o 4. Cuando se agreguen más, las nuevas llenan del 16 al 100 y ahí se **elige** cuáles llevar en las 5 ranuras. Tres formas de recibirlas: (1) **automática por nivel** (ya hay `Level` en cada receta; solo falta exigirlo: Core filtra la barra, el HUD muestra la ranura bloqueada con su nivel y el NPC solo usa las desbloqueadas); (2) **la enseña el instructor del gremio** al llegar al nivel, por oro (da trabajo al Instructor y a los Maestros); (3) **por uso**: se desbloquea haciendo algo (provocar a 10 enemigos). Recomendación: (1) ahora, (2) cuando exista el instructor.

## 4e. Sanador (2026-11-22, aprobado por el autor con preparaciones más lentas)

Recurso: maná. Escala con SAB (el radio del Círculo con CAR). Pasivas: las 8 de `HABILIDADES.md` §4.4 (Manos Tibias, Palabra Breve, Triaje, Amparo Largo, Mano Limpia, Mano Firme, Fuente Serena, Luz Severa).

| Nv | Habilidad | Hace | Costo | Preparación | Enfriamiento |
|---|---|---|---|---|---|
| 1 | Toque de Alivio | cura 160 % a un aliado | 15 maná | **1,2 s** | 2 s |
| 4 | Chispa de Alba | proyectil de luz, daño 130 % | 10 maná | 0,5 s | 4 s |
| 8 | Manto Sereno | quita un estado negativo + Bendición 8 s al aliado | 15 maná | **0,6 s** | 8 s |
| 12 | Círculo de Alivio | cura 150 % a todos los aliados a 5 m del punto elegido (suelo, 20 m) | 35 maná | **2,5 s** | 14 s |
| 15 | Socorro Inmediato (Definitiva) | cura 280 % + limpia a un aliado | 30 maná | 0 s | 40 s |

**Destino de la curación** (una sola regla): el aliado al que se mira (cono corto desde la mira, hasta 15 m con línea de visión); si no hay ninguno, el de menos vida a la vista en alcance; si no hay ninguno, uno mismo. Así el Sanador solo o con la mira en el suelo no queda inútil.

Piezas nuevas del motor: efecto `Heal` (a uno o a varios), destino aliado, `Cleanse` (limpia un estado: `StatusSet`), Bendición como bono. Compañero Sanador: cura al aliado de menos de 50 % de vida a la vista (primera versión).

## 4f. Pasivas del Sanador (2026-11-22, numéricas de 5 rangos, provisionales)

Las dos «de regla» del documento viejo (Triaje, Mano Firme) pasan a numéricas, como se hizo con las demás clases. Actúan **por tipo** (toda habilidad que cura, que limpia o que prepara), nunca por nombre.

| Pasiva | Efecto (rango 1 a 5) |
|---|---|
| Manos Tibias | +4 / 8 / 12 / 16 / 20 % de curación |
| Palabra Breve | −6 / 12 / 18 / 24 / 30 % de preparación de las curaciones |
| Triaje | las curaciones sobre un aliado con menos de 35 % de vida curan +8 / 16 / 24 / 32 / 40 % |
| Amparo Largo | la Bendición dura +2 / 4 / 6 / 8 / 10 s |
| Mano Limpia | las habilidades que limpian enfrían −1 / 2 / 3 / 4 / 5 s |
| Mano Firme | mientras preparas, la ralentización baja −20 / 40 / 60 / 80 / 100 % (en el 5 te mueves normal) |
| Fuente Serena | −5 / 10 / 15 / 20 / 25 % de maná de las curaciones |
| Luz Severa | +6 / 12 / 18 / 24 / 30 % de daño de luz |

Con Palabra Breve al máximo, el Círculo de Alivio baja de 2,5 s a unos 1,75 s: es la forma de «pagar» la preparación lenta. Hoy las pasivas solo las lee el jugador, no los compañeros.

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
2. ~~¿3 habilidades por clase nueva?~~ **Resuelta: 5 activas y 8 pasivas por clase** (autor, 2026-11-22). Queda por aprobar el par nv 18 y 26 de §4c.
3. Caballero: ¿se cambia Golpe de Broquel por Embate de Escudo? ¿El jefe resiste la provocación (3 s y 8 s inmune)?
4. ¿Qué clase juega el Jefe en la cueva? Hoy sale con el set de Guerrero y no hay dónde elegir.
5. ¿El Sanador entra en la ola 1 o 2? (Cuesta más y pide IA que cure.)
6. ¿El Ladrón con sigilo en la cueva aprovecha la percepción de `Senses.cs`? ¿Le damos prioridad?
7. ¿Se exige el nivel de desbloqueo ya, o queda para después?
8. ¿Se pone al día `HABILIDADES.md` (§2.5, §2.6) con lo que ya manda en el código?

## 7. Idea del autor: «Barrera Mágica» para el Hechicero (2026-11-25, sin diseñar)

El Hechicero no tiene ningún hechizo defensivo. El autor propone uno llamado **Barrera Mágica**. Falta diseñarlo con su ejemplo corto y el sí del autor. Cuidar que no se pise con la mecánica «Barrera» de la clase oculta de `clases_ocultas.md` (bloqueo sostenido con el foco que solo detiene magia).
