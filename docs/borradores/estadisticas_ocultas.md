> **Borrador para el sí del autor (2026-11-23).** Revisión total de las estadísticas ocultas pedida por el autor antes de irse: «analiza las que están y las que podrían estar y no nombramos, revisión total de cómo va a funcionar, que quede todo prolijo». Lo construido hasta hoy está en §1; lo que pide su decisión, en §7. Inventario crudo, línea por línea, en [`investigacion/inventario_modificadores_combate.md`](../investigacion/inventario_modificadores_combate.md) (hecho por agy en solo lectura, los puntos usados acá verificados a mano).

# Estadísticas ocultas: revisión total

Se apoya en `borradores/estadisticas_y_danio.md` §4.6 (el mecanismo y el maniquí) y en las filas del 2026-11-23 de `DECISIONES.md`.

## 1. Qué está construido (sin commit, probado)

- **La ficha** (`Core/StatSheet.cs`): cada personaje tiene una lista de modificadores `(estadística oculta, cantidad, fuente, duración)`. Agregar otro con la misma fuente lo **reemplaza** (renueva, no apila). Se puede quitar una fuente entera (al desequipar) y vencen solos.
- **Cinco estadísticas ocultas**, conectadas solo en el **jugador**:

| Estadística | Cómo se suma | Fuentes de hoy | Dónde se lee |
|---|---|---|---|
| Defensa física | puntos planos, luego `D ÷ (D + 100)`, tope 90 % | armadura (permanente), Fortificación +30 durante 8 s | `ReceiveAttack` (golpes físicos) |
| Defensa mágica | igual | armadura | `ReceiveAttack` (hechizos) |
| Velocidad de ataque | porcentajes sumados, factor `1 + suma` | Celeridad +15 %, Frenesí +25 % | golpes, pesados y habilidades (tope 1,8 como antes) |
| Velocidad de movimiento | igual | Celeridad +15 % | caminar y correr |
| Velocidad de recarga | igual | Celeridad +15 %, Frenesí +25 % | tensar arco y ballesta, recargar el cargador de la ballesta de repetición |

- **Piso de daño recibido ×0,25** (aprobado el 2026-11-23, faltaba en el código): Guardia, Piel Curtida y Espalda con Espalda juntos nunca bajan un golpe de un cuarto. Con los valores de hoy no se alcanza (lo más fuerte es ×0,65).
- **Fortificación**: bufo de prueba, botón en el panel C de la arena con su efecto real («35,9 % → 46,2 %»). Ninguna habilidad lo da todavía.
- **Arreglo del mismo día**: la pasiva Reflejos (Ladrón) daba Celeridad escribiendo directo en `BuffSet`, y desde que las velocidades se leen de la ficha no hacía nada. Ahora la ficha copia cada cuadro los bufos de velocidad que estén en `BuffSet`, venga de donde venga.
- **Cambios de número a propósito**: Celeridad + Frenesí juntos ×1,40 en vez de ×1,4375; Celeridad y Frenesí aceleran ahora también la recarga del cargador (antes nada la aceleraba).

## 2. Cómo funciona: tres clases de número, no una

La revisión del código (unos 150 factores distintos que tocan al jugador) muestra que no todo cabe en «una estadística secreta con suma». Hay tres clases:

1. **Estadística oculta** (va a la ficha): un número que vale **siempre** mientras dura su fuente. Equipo, anillos, amuletos, bufos con duración y pasivas que no dependen del momento. Dentro de una estadística las fuentes **se suman**; la estadística entera multiplica una vez su paso del cálculo. Es lo que el jugador ve como «+15 % de velocidad de ataque».
2. **Condicional** (queda como regla): vale solo en un momento: por la espalda, con poca vida, tras 2 s sin recibir golpes, a más de 15 m, contra un enemigo maldito. Son la mayoría de las pasivas (Ventaja, Concentración, Adrenalina, Distancia Justa…). Se calculan en el instante del golpe y **multiplican** en su paso. Meterlas en la ficha obligaría a recalcularlas cada cuadro y la ficha mostraría números que cambian solos.
3. **Cambia una regla** (no es número): mantener la carga al recibir un golpe, un proyectil extra, contagiar la Maldición. No son estadísticas.

Por eso la regla para cualquier efecto nuevo es: **si vale siempre, es una estadística oculta; si depende del momento, es una regla condicional.**

## 3. El orden completo del cálculo

**Daño que hace el jugador** (cada flecha → multiplica):

1. **Arma**: daño del ejemplar (rango de su metal) × factor del tipo de arma × poder del tipo (grimorio 1,6; ballesta de repetición 0,5) + refuerzo del orbe; básico del foco ×0,5.
2. **El golpe**: paso del combo (1 / 1,05 / 1,3), mano secundaria ×0,7, carga del pesado (1,7 / 2,1 / 2,6), o el % de la habilidad.
3. **El personaje**: potencia de la estadística del arma (`0,7 + 0,03·E`), crítico, **Fortaleza** (+15 %), **Maldición propia** (−15 %), pasivas condicionales del momento (Concentración, Luz Severa, Puño de Piedra, Brazo de Yunque, Filo de Escudo, Pie Atento, contraataque ×1,5, disparo tensado ×3).
4. **Contra el blanco**: crítico forzado por emboscada o Punto Vital; Oportunista, Primer Golpe, Ventaja, Ceniza Fría; tipo de daño contra el enemigo (limo, acorazado); elemento (×0,5 o ×1,5); espalda ×1,3 o guardia del enemigo o frente acorazado ×0,2; Guardia del enemigo ×0,8.

**Daño que recibe el jugador:**

1. **El enemigo**: su ataque × su especie × su Fortaleza × su Maldición × sus pasivas.
2. **Esquive**: si está en la invulnerabilidad del paso rápido, no hay daño.
3. **Defensa** (ficha): física o mágica, `D ÷ (D + 100)`, tope 90 %.
4. **Bloqueo y parry**: del arma o escudo (0,5 a 1,0, Escudo Hondo hasta 0,95), pagando Resistencia.
5. **Daño recibido**: Guardia × Piel Curtida × Espalda con Espalda, con piso ×0,25.
6. **Sin Retroceso**, si cargaba: ese golpe hace más daño.
7. **Vida**; después Segundo Aliento si corresponde.

Los **estados** (quemadura, veneno, sangrado) no pasan por la defensa, como está decidido (`estadisticas_y_danio.md` §4.2); sí por Guardia.

## 4. Estadísticas que no nombraste y que hacen falta

Ordenadas por cuánto mueven el combate. «Hoy» dice qué la mueve ya; «Fuentes futuras», qué la daría en un MMO.

**Grupo A: mueven el daño, recomiendo construirlas ya** (cada una es una entrada de la ficha y una línea donde se lee; no cambian números porque las fuentes de hoy dan lo mismo):

| Estadística oculta | Hoy | Cómo se suma | Tope o piso | Fuentes futuras |
|---|---|---|---|---|
| **Daño físico** | Fortaleza +15 % (multiplica) | % sumados | — | anillos, bufos, gemas |
| **Daño mágico** | Fortaleza +15 % | % sumados | — | anillos, amuletos |
| **Probabilidad de crítico** | 5 % + Suerte, tope 40 % | puntos de % sumados | 40 % | anillos, bufos |
| **Multiplicador de crítico** | 1,5 + DES o INT; Pulso Frío lo multiplica | se suma al multiplicador | — | amuletos |
| **Curación hecha** | Manos Tibias +4 a 20 % | % sumados | — | báculos, amuletos |
| **Curación recibida** | Maldición y Veneno −15 % (el peor) | % sumados | piso ×0,25 | pociones, anillos |
| **Daño recibido** | Guardia, Piel Curtida, Espalda con Espalda (multiplican) | ver §7, D1 | piso ×0,25 | bufos, pasivas |

**Grupo B: recursos, construir con la tanda de recursos** (Resistencia, Vigor, Maná, descanso; esa tanda ya está aprobada y pendiente):

| Estadística oculta | Hoy | Fuentes futuras |
|---|---|---|
| Vida máxima | CON y nivel; Baluarte Vivo +4 a 20 % con escudo o pesada | anillos de vida |
| Maná máximo, Vigor máximo, Resistencia máxima | estadística y nivel | anillos, amuletos |
| Regeneración de maná, de Vigor, de Resistencia | estadística; orbe +35 % maná; Respiro +10 a 50 % Vigor | amuletos, pociones |
| Costo de habilidades | Manantial Sereno −5 a 25 % (curaciones mágicas) | anillos; piso −50 % |
| Enfriamiento de habilidades | pasivas por tipo de habilidad (Mano Suelta, Andanada Corta) | anillos; piso −50 % |

**Grupo C: con sentido, pero esperar a que haya una fuente** (equipo o enemigos que lo pidan):

| Estadística oculta | Por qué esperar |
|---|---|
| **Velocidad de lanzamiento** (preparación de hechizos) | Los lanzadores no tienen velocidad: la de ataque no les toca a los hechizos. Hoy solo Lengua Ágil (−4 a 20 % de preparación). Es la «velocidad de ataque» del mago; conviene tenerla cuando haya anillos. |
| **Resistencia a estados** (duración) | Hoy CON y SAB (rendimiento decreciente), Sangre Fría −5 a 25 % y Bendición ×0,5. Va en la ficha cuando haya amuletos «contra veneno». |
| **Penetración de defensa** | Cuando los enemigos tengan defensa con la misma fórmula (pendiente aprobado). |
| **Resistencias por elemento** | Hoy la defensa mágica cubre todo. Solo si las gemas o los enemigos lo piden. |
| **Alcance y área de habilidades** | Onda Larga +5 a 25 %. Pocas fuentes. |
| **Aplomo** | Peso del equipo + CON; Inamovible +8 a 40 %. |
| **Robo de vida** | Solo existe en recetas (Sorbo Vital). |
| **Ganancia de Ki** | Respiración Honda. Solo Luchador. |

**No son estadísticas ocultas** (quedan como están): distancia e invulnerabilidad del paso rápido, velocidad de los proyectiles, duración de bufos (Voz de Mando, Bendición Larga), sigilo, carga, ruido.

## 5. Problemas encontrados en la revisión

Ordenados por gravedad. Ninguno lo toco sin tu sí, salvo el 1, que rompí yo hoy.

1. **Reflejos no daba velocidad** desde el cambio de hoy. **Arreglado** (§1).
2. **Los topes se saltean.** El tope de velocidad de ataque 1,8 se aplica antes de Frío, Mano Rápida y Lengua Ágil, así que esas dos pasivas lo pasan. El tope de invulnerabilidad del esquive (0,30 s) se aplica antes de Desliz, que llega a 0,40 s. Correr recorta el peso a 1,1–1,8 antes de la Destreza y termina entre 0,94 y 2,16. **Recomiendo una regla única: el tope de una estadística va siempre al final.**
3. **Enemigos y jugador no siguen las mismas reglas.** Los enemigos no tienen ficha ni defensa con la fórmula nueva (siguen con el ×0,2 de frente acorazado). Multiplican Celeridad × Frenesí. **El Frío no frena sus ataques, solo su andar.** No tienen resistencia a estados ni piso de daño recibido. **Recomiendo darles la misma ficha** junto con la tanda de armadura de enemigos, que ya está pendiente.
4. **El golpe contra la pared** (al salir despedido) no pasa por la defensa ni por las pasivas de daño recibido, solo por Guardia. Si es daño físico, debería pasar por la defensa física.
5. **Segundo Aliento cura sin pasar por los cortes de curación** (Maldición, Veneno).
6. **Reglas sin conectar**: el orbe acelera los hechizos ×0,75 (`OrbCastFactor`, nunca se usa); el grimorio abarata el maná ×0,7, pero solo en el pesado cargado y no en las habilidades; Espalda con Espalda nunca se activa (a la arena no le pasa la distancia al aliado); el ruido de la armadura no se usa.
7. **Alcance de pasivas**: Vuelo Veloz acelera también los proyectiles mágicos (no importa hoy: solo la tiene el Tirador); Pasos Silenciosos no alarga el sigilo de Esfumarse; Voz de Mando no alarga la provocación a jefes; Provocar no usa Onda Larga.
8. **El cargador de la ballesta de repetición** no lo frena el Frío ni lo acelera Carcaj Ligero; el tensado del arco sí. Decidir si se igualan (§7, D6).
9. **El panel C** no muestra varias pasivas que sí actúan (Carcaj Ligero en la velocidad, Pulso Frío en el crítico, Adrenalina al andar, Puño de Piedra en el daño). Se arregla solo cuando cada una pase a la ficha.

Los puntos 6 y 7 son de pasivas y habilidades: los paso al chat de habilidades.

## 6. Ejemplo de cómo quedaría el Grupo A

Guerrero con Fortaleza activa y un anillo futuro de +10 % de daño físico; golpe de espada de hierro de 10, potencia ×1,30 (nivel 10):

| | Hoy (multiplica) | Con la ficha (suma) |
|---|---|---|
| Fortaleza sola | 10 × 1,30 × 1,15 = 14,95 | 10 × 1,30 × (1 + 0,15) = 14,95 (igual) |
| Fortaleza + anillo | no existe el anillo | 10 × 1,30 × (1 + 0,15 + 0,10) = 16,25 |

La ficha diría «Daño físico +25 % (Fortaleza 15 %, Anillo 10 %)».

## 7. Decisiones que necesito

| # | Decisión | Recomendación |
|---|---|---|
| D1 | **Daño recibido**: ¿los bufos y pasivas de «−x % de daño recibido» se **suman** (Guardia −20 % y Piel Curtida −10 % = −30 %) o se **multiplican** (×0,72, como hoy)? | **Sumar**, con el mismo piso ×0,25. Es lo que dicen las cartas y es la misma regla que todas las demás. Cambia poco: con todo apilado hoy, ×0,65 pasa a ×0,60. |
| D2 | Construir el **Grupo A** ya (daño físico y mágico, crítico, curación hecha y recibida, daño recibido) | **Sí.** No cambia números salvo D1. |
| D3 | **Topes al final** de cada estadística (§5.2): Mano Rápida y Lengua Ágil dejan de pasar el 1,8; Desliz deja de pasar 0,30 s; correr queda entre 1,1 y 1,8 | **Rechazada (autor, 2026-11-26)**: sin topes nuevos; si una clase se rompe al jugar, se baja el % de la pasiva, no se pone tope. |
| D4 | **Enemigos con la misma ficha** (defensa, velocidades, Frío en sus ataques, resistencia a estados) | **Sí**, junto con la tanda de armadura de enemigos. |
| D5 | El **golpe contra la pared** pasa por la defensa física | **Sí.** |
| D6 | El **cargador** lo frena el Frío y lo acelera Carcaj Ligero, como el tensado | **Sí**, para que «recarga» signifique lo mismo en arco y ballesta. |
| D7 | **Grupo B** dentro de la tanda de recursos; **Grupo C** cuando aparezca su primera fuente | **Sí.** |
| D8 | **Pasivas que valen siempre** a la ficha (Carcaj Ligero, Pulso Frío, Manos Tibias, Sangre Fría, Respiración Honda…): que aparezcan en la ficha con su nombre | **Sí, pero después de D2**, coordinado con el chat de habilidades (es su archivo). |

## 8. Orden de construcción propuesto

1. **D1 + D2** (Grupo A) en la ficha, solo jugador. Fortaleza pasa por la ficha igual que Celeridad.
2. **D5, D6** (golpe contra la pared y recarga). D3 rechazada.
3. **D4**: enemigos con ficha, junto con la armadura de enemigos.
4. **Grupo B** con la tanda de recursos.
5. **D8**, con el chat de habilidades.
