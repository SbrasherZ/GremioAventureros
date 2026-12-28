# Auditoría de animaciones (2026-12-28)

Solo auditoría: no se cambió nada del juego. Fotos y medidas en [`docs/galeria/animaciones/auditoria/`](../galeria/animaciones/auditoria/).

**Cómo se comprobó.** «Foto hoy» = sacada en Unity el 28-12 (después de `6bc36730`, el arreglo del pie de las mujeres), cuerpo entero, 1/60 s por cuadro, con una prueba temporal ya borrada. «Foto vieja» = capturas de Unity de noviembre y diciembre: sirven para la forma del movimiento, no garantizan el estado de hoy. «Código» = solo lectura.

## 1. Viejo mezclado con lo nuevo

Aviso del autor (28-12): «hay animaciones viejas entre lo nuevo». Es así, en tres grupos.

**Nuevas y en uso** (tomas capturadas): caminar, trotar y correr (UAL); 18 tomas de golpes, bloqueo, reacciones y consumir (UAL); muerte `Death01`; sentarse en silla; levantarse (`MX_GetUpBack`).

**Viejas que se siguen viendo junto a las nuevas:**

| Vieja | Cuándo aparece |
|---|---|
| 14 esquives `AN_…_Dash*` por sexo (25-11, hechos a mano) | en cada esquive, entre dos tomas nuevas |
| Brazos de correr `AN_…_RunArms_Bow/Heavy` (25-11) | encima de las piernas nuevas, con arco o arma pesada |
| Reposo «Normal», por código | el reposo más común de los NPC |
| Guardia de combate, por código | no lanzadores, siempre que esperan |
| Pesados por derecha e izquierda, arco, gritos, posturas de guardia, por código | `EnemyBodies.cs:1020` y siguientes |
| Gesto de la mano y festejo, por código | `AdventurerFigure.cs:693` y `:696` |
| Obreros con martillo, por código | `GuildBootstrap.Town.cs:1183` |
| Esqueleto, zombi y espectro, sin articulaciones | `EnemyBodies.Undead.cs:27` |

Los 15 reposos con nombre, sentarse en el suelo y los 4 gestos de lanzador también son propios del 25-11, pero están aprobados: no los cuento como «viejos por cambiar».

**Viejas que ya no se ven y siguen en el proyecto** (18 archivos, 11 MB):
- 14 `AN_` de caminar y correr (`Walk`, `WalkFem`, `Run`, `Run_<clase>`): solo entran si faltan las UAL (`FigureClips.cs:411-420`).
- `MX_WalkBack`, `MX_StrafeLeft`, `MX_StrafeRight`: se cargan, pero su peso está fijo en 0 (`FigureClips.cs:495` y `:518`). `FALLOS.md` punto 8 dice que se mezclan: quedó desactualizado.
- `goblin/GB_goblin` (10 tomas propias del goblin): ninguna referencia en el código; los goblins usan las humanas.

No conviene borrarlas sin el sí del autor: las de Mixamo y las del goblin pueden servir (tandas 4 y 6).

## 2. Inventario

| Animación | Dónde se ve | Estado | Prueba |
|---|---|---|---|
| Caminar, trotar, correr de frente | todos | bien | foto hoy |
| Caminar atrás | combate | bien | foto hoy; el pie apoyado resbala como de frente |
| Caminar de costado | combate | floja | foto hoy y medida |
| Girar en el sitio | NPC y jugador en tercera persona | floja | foto hoy y medida |
| Arrancar y frenar | todos | falta (fundido de 0,25 s) | código |
| Estilo de andar por clase | Ladrón, Arquero, lanzadores | floja; Luchador y Guerrero ligero no tienen | código |
| Esquives (14 por sexo) | combate | sin revisar en foto; el Luchador usa el del Guerrero | código |
| Reposos con nombre (7 hombre, 8 mujer) | NPC y jugador | bien | foto hoy |
| Reposo Normal | NPC y jugador | bien, muy quieto | foto hoy |
| Sentarse en el suelo | jugador, compañeros | bien; una sola forma por sexo | foto hoy (mujer) |
| Sentarse en silla | jugador | bien | foto hoy (hombre) |
| Charlar sentado (`UAL_Sitting_Talking_Loop`) | nadie | sin uso | código |
| Gesto de la mano | fila, comercio, recepción | rota con reposo propio | foto hoy y código |
| Festejo (`Celebrate`) | nadie | sin uso | foto hoy y código |
| Mirar a alguien (`LookTarget`) | nadie | sin uso | código |
| Caras (9) y gestos de cara (7) | jugador; los NPC solo la cara de reposo | floja en NPC | código |
| Beber o comer (NPC) | compra a mano entre NPC | floja | foto hoy |
| Conversación entre NPC | gremio y pueblo | falta: solo globos | código |
| Dormir (NPC) | casas y carpas | falta: entran y desaparecen | código |
| Obreros con martillo | pueblo | sin revisar en foto | código |
| Guardia de combate | todas las clases | floja | foto hoy |
| Tajos, golpe de cabeza, estocada, puños, lanzar | combate | bien | foto vieja (30-11) |
| Embestida y golpe con escudo, bloqueo, guardia rota | combate | bien | foto vieja (30-11) |
| Golpe recibido (pecho, cabeza) | combate | floja: sin dirección y apenas se nota | foto vieja (30-11) |
| Caer, morir, levantarse | combate | bien; una sola de cada una | foto vieja (30-11) |
| Lanzadores (4 gestos) | 15 habilidades | bien, muy repetidos | foto vieja (27-11) |
| Primera persona, espada y escudo | jugador | bien | foto de la galería |
| Primera persona, resto (arco, ballesta, grimorio, antorcha, consumir) | jugador | sin revisar en foto | código |
| Goblin caminando | encargos, cueva | bien | foto hoy |
| Lobo, oso, jabalí, ciervo, oveja, conejo, slime | bosque | bien; el jabalí y la oveja tienen patas rígidas | foto hoy |
| Esqueleto, zombi, espectro | cripta | rota | foto hoy y código |
| Busto, pelo, tela | todos | bien, salvo la trenza (sospecha 2) | foto hoy |

## 3. Fallos comprobados

1. **Los no muertos no mueven brazos ni piernas.** Caminan deslizándose como estatuas, atacan inclinando el cuerpo entero y mueren igual. `EnemyBodies.Undead.cs:27`. Arreglo: cuerpo con esqueleto humano y tomas de zombi, que ya están en `UAL2`. Foto: `1_no_muertos.jpg`.
2. **El gesto de la mano casi no se ve en quien tiene reposo propio.** El gesto mueve el brazo por código, pero la toma del reposo lo tapa: la condición que apaga la toma (`AdventurerFigure.cs:829`) no mira el gesto. El festejo pasaría por lo mismo. Arreglo: que cuenten en esa condición, o cambiarlos por tomas. Foto: `2_npc_hablan.jpg`.
3. **Los NPC conversan sin moverse.** `AdventurerNpc.cs:2516` solo muestra globos. Arreglo: toma de hablar para quien habla y que el otro lo mire.
4. **Festejo y mirar a alguien no los usa nadie.** `AdventurerFigure.cs:696` y `:72`, sin llamadores. `ESTADO.md` los da por hechos en la 0.3.0. Arreglo: llamarlos en ascensos, subastas, torneos y conversaciones.
5. **Todas las clases esperan el golpe de pie, con las piernas rectas.** Arreglo: `Sword_Idle` y `Idle_Shield_Loop`, ya en el proyecto. Foto: `3_guardias.jpg`.
6. **De costado el pie apoyado resbala casi el doble que de frente:** 70 % de la velocidad del cuerpo contra 36-40 %. La cadera gira hasta 55° (`FigureClips.cs:41`) y para ir de costado hacen falta 90°. Foto: `4_giro_y_costado.jpg`.
7. **Al girar de pie los pies pivotan.** Media vuelta en 0,38 s; en la mujer el pie no se levanta nada (0,0 cm). `AdventurerFigure.cs:84`. En el hombre la medida se mezcla con la entrada a su reposo.
8. **Beber o comer:** piernas muy abiertas y la mano lejos de la boca. `FigureClips.cs`, toma `Consume`. Foto: `5_festejo_y_beber.jpg`.
9. **La barrida de pierna (`low_sweep`) sale como tajo de brazo.** `EnemyBodies.cs:1133`.

Sobre la medida del 6: toma como apoyado el pie más bajo, así que cuenta algo de deslizamiento aun en un paso bueno, y al trotar y correr no vale porque hay momentos en el aire. Solo sirve para comparar caminatas entre sí.

## 4. Sospechas sin confirmar

1. La importación toma el primer cuadro de las `AN_` como pose neutra y puede perder parte del gesto en otras zonas. No comprobado.
2. **Trenza que queda horizontal con el personaje quieto** (5 s de espera, una sola cabeza probada). Puede ser el resorte (`HairSpring`) o el modelo. Se ve en `hoja_reposos_mujer.jpg`.
3. Botas de cuero, luchadora y arquera hundidas en el suelo: no medido.
4. Goblins dormidos sin pose propia: solo lectura.
5. Lobos, osos y presas no muestran de dónde viene el golpe: solo lectura parcial.

## 5. Lo que falta o se repite demasiado para un stream

- **Vida del gremio:** nadie habla con las manos, festeja, se sienta a charlar, duerme a la vista ni trabaja, salvo los obreros.
- **Un gesto para todo:** fila, comprar, vender y recepción usan la misma mano.
- **Habilidades:** 40 comparten pocos movimientos. Cinco de arco son iguales; las 15 de lanzador usan 4 gestos, y curar a un aliado es el mismo que atacar.
- **Reacciones:** dos golpes recibidos, una muerte y una levantada para todos.

## 6. Ya hechas y gratis, o Blender

**Ya están dentro del proyecto** (Quaternius, CC0): hablar, pulgar arriba, negar, cruzarse de brazos, charlar sentado, bailar, talar, cosechar, abrir cofre, reparar agachado, recoger de la mesa, guardia con espada, guardia con escudo, zombi (quieto, caminar, arañazo), empujón con caída. Vistas en su maniquí, no en los cuerpos del juego: `hoja_tomas_libres.jpg`.

**Buscar en Mixamo** (gratis y de uso comercial, sin redistribuir los archivos sueltos): girar en el sitio, arrancar y frenar, barrida de pierna, golpes y muertes por dirección, dormir, brindar, aplaudir. No se buscó ni se bajó nada.

**Blender:** las poses sentadas que ya aprobaste (cruzada, echado, meditación, leyendo…) pasadas a animación, gesto de curar, disparos de arco distintos por habilidad, cuerpos de esqueleto, zombi y espectro.

## 7. Plan en tandas chicas

| Tanda | Qué | Prueba |
|---|---|---|
| 1 | Gesto y festejo visibles con cualquier reposo; festejo conectado | prueba: la mano sube con los 15 reposos; foto |
| 2 | Hablar, pulgar arriba y negar al conversar; mirar al que habla | foto de dos NPC, 6 momentos |
| 3 | Guardia con espada y con escudo | foto de las 8 clases; que el arma no atraviese el cuerpo |
| 4 | De costado y girar con pasos | misma medida: costado cerca de 40 %; el pie se levanta al girar |
| 5 | Zombi con esqueleto y sus tomas; después esqueleto y espectro | foto caminando, golpe y muerte |
| 6 | Beber corregido; NPC sentados charlando; oficios (talar, cosechar, cofre) | foto de cada uno |
| 7 | Habilidades: barrida, curar, grito, arcos | foto de cada una |
| 8 | Limpieza de los 18 archivos sin uso, solo con el sí del autor | pruebas de animación en verde |

Las tandas 1 y 2 son las más baratas: casi todo está hecho y falta conectarlo.

## 8. No se pudo revisar

- Juego en marcha con muchos NPC, ni video: solo cuadros sueltos.
- Esquives, arco, gritos, obreros, dormir de los goblins y primera persona fuera de la espada: sin foto de hoy.
- Las tomas libres sobre los cuerpos del juego, con busto grande, túnicas o placas.
- La suite de pruebas del proyecto: no se corrió.

## 9. Combate y habilidades con vara de juego grande (2026-12-28)

Un ataque atractivo tiene cinco cosas: carga que se lee de lejos, paso con peso, cadera antes que brazo, contacto que «muerde» y recuperación larga. Fuente: código de hoy y hojas viejas (30-11 y 27-11).

| Qué | Hoy | Qué le falta | Orden |
|---|---|---|---|
| Pesados de derecha, izquierda y arriba (código) | tres poses de brazo en línea recta, tronco −4° a +14° | todo: piernas, cadera, giro y recuperación | 1 |
| Golpe recibido | 0,3-0,4 s, igual venga de donde venga | dirección (frente, lados, atrás) y dos fuerzas | 2 |
| Guardia de espera | piernas rectas, igual para las 8 clases | rodillas flexionadas y silueta propia por clase | 3 |
| Arco (5 habilidades iguales) | sólo brazos | disparo con el cuerpo, más ráfaga, abanico y salto atrás | 4 |
| Grito, desafío y escudo en alto | sólo brazos | pecho, piernas y pausa en la pose | 5 |
| Barrida baja | usa el tajo ancho a la altura del pecho | una barrida baja de verdad | 6 |
| Romper, pisotón de hierro, emboscada | romper y pisotón son el mismo salto con arma | pisotón con el pie; romper propio | 7 |
| Lanzadores: 15 habilidades | 4 gestos; curar es igual que atacar | gesto de curar y uno definitivo por clase | 8 |
| Tajos 1-2-3, estocada, puños | tomas de biblioteca, legibles | poco seguimiento: el 1 dura 0,43 s y el 2, 0,53 s | 9 |
| Esquives, caer, levantarse | hechos | sin foto actual | después |

Prueba de calidad: pesado de derecha animado desde cero, `herramientas/blender/animacion_tajo.py`. Conectado, sin commit, sólo al segundo golpe pesado del guerrero sin escudo en los duelos, para que el autor lo pruebe. Comparación: `docs/galeria/animaciones/tajo_pesado/`.
