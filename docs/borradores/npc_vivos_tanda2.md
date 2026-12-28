# NPC vivos, tanda 2: metas y ánimo (borrador)

**Estado, 2026-12-27**: aprobada por el autor («Dale») y construida. Falta que la vea en el juego. Lo que cambió al construirla está en `DECISIONES.md`.

## Cómo es hoy
- La ficha ya tiene una fila «Meta», pero todos quieren lo mismo: parcela, casa y subir de nivel, en ese orden.
- La felicidad (0 a 100) es el estado de fondo: decide si se van del gremio. No cambia lo que hacen.

## Qué se va a ver
1. Cada uno quiere algo distinto, y se nota en qué misión toma, en qué gasta y qué dice.
2. Un ánimo de unas horas cambia su día: quien casi muere no baja a una mazmorra esa tarde.
3. La ficha dice qué quiere, cuánto le falta y cómo está hoy: «Vengarse de la Cueva de Goteo · le falta una poción», «Asustada: casi muere en la Cueva de Goteo».
4. Cumplir o abandonar una meta sale en el registro y en un globo.

## Las cinco metas

| Meta | Qué hace distinto | Se cumple | La abandona |
|---|---|---|---|
| **Casa** | Busca paga (+30 %) y materiales; no gasta en armas ni armadura salvo que le sobre el doble | Compra la parcela o termina una etapa | Le ganan la parcela y no hay otra |
| **Arma mejor** | Mazmorra +3; mira armas el doble de veces | Compra o encuentra una mejor | 10 días sin conseguirla |
| **Ascender** | Mazmorra +3; entrena el doble | Pasa el examen | Falla el examen dos veces |
| **Revancha** | Junta una poción o un compañero antes de volver al lugar; ya listo, ese lugar suma +35 | Gana ahí | Vuelve a perder: le queda miedo |
| **Cuidar a un novato** | Lo invita primero; prefiere misiones que el novato pueda hacer (+15) | El novato llega a nivel 6 | El novato se va, muere o se llevan mal |

- Una meta a la vez. Al terminarla, la próxima llega al amanecer.
- Cumplirla da +5 de felicidad y ánimo orgulloso; abandonarla, −2 y triste.
- 10 días sin avanzar nada: la abandona.

## Quién quiere qué
Se sortea con estos puntos, más los de sus dos rasgos.

| Meta | Base | Suma | Resta |
|---|---|---|---|
| Casa | 30 | Codicioso y Nostálgico 15, Cobarde 10 | |
| Arma | 20 | Temerario 25, Fanfarrón 20, Orgulloso 10 | Cobarde y Perezoso 10 |
| Ascender | 15 | Orgulloso 25, Fanfarrón 20, Entendido 15 | Cobarde y Perezoso 10 |
| Revancha, solo si perdió en un lugar | 20 | Rencoroso 40, Orgulloso 30, Temerario 15 | Cobarde 20, Perezoso 10 |
| Novato, solo si hay uno | 10 | Protector 40, Leal 20, Optimista 10 | Solitario 10 |

Reparto calculado con todos los pares de rasgos posibles, con derrota previa y novato disponible:

| | Casa | Arma | Ascender | Revancha | Novato |
|---|---|---|---|---|---|
| Todos | 31 % | 19 % | 15 % | 20 % | 14 % |
| Orgulloso | 20 % | 18 % | 24 % | 30 % | 8 % |
| Temerario | 22 % | 31 % | 12 % | 26 % | 9 % |
| Protector | 23 % | 15 % | 11 % | 15 % | 36 % |
| Cobarde | 55 % | 14 % | 10 % | 4 % | 17 % |

En un gremio de 10 hay cuatro metas distintas o más el 85 % de las veces.

## Los cinco ánimos

| Ánimo | Por qué | Dura | Qué cambia |
|---|---|---|---|
| Contento | Ganó, vendió bien, le regalaron algo | 6 h | Charla más; le importa 10 % menos el riesgo |
| Triste | Murió un amigo (48 h), fracasó o abandonó su meta (12 h) | 12 a 48 h | 3 de cada 10 veces se queda en la sala en vez de ir al tablón |
| Enojado | Lo rechazaron o lo dejaron esperando | 8 h | Contesta seco; mazmorra +3; no hace caso a chismes |
| Asustado | Casi muere | 24 h | Éxito ×1,5; mazmorra −15; nocturna −10 |
| Orgulloso | Ganó por encima de su rango, ascendió, cumplió su meta | 12 h | Éxito ×0,8; mazmorra +3; presume |

- Uno a la vez: gana el más fuerte, y a igual fuerza, el más nuevo.
- Optimista: lo malo le dura la mitad. Agorero: lo bueno le dura la mitad. Rencoroso: el enojo le dura el doble.
- Nunca pasa por encima del hambre, la sed, el sueño o una herida.

## Un cambio a la tanda 1
Bajar «es mazmorra» de +10 a **+5**. En la prueba de un mes ya se llevaban el 62 %, y estas metas y ánimos empujan más hacia ahí.

Cálculo sobre un tablón de día inventado, parecido al de esa prueba (no es el juego):

| Parte que elige mazmorra | Con +10 | Con +5 |
|---|---|---|
| Sin meta ni ánimo especial | 54 % | 42 % |
| Quiere un arma o ascender | 61 % | 49 % |
| Orgulloso y quiere un arma (el más lanzado) | 71 % | 59 % |
| Asustado | 13 % | 9 % |

## 15 frases de muestra (de unas 90)

| Momento | Quién | Frase |
|---|---|---|
| Casa, le falta poco | Cualquiera | «{falta} más y tengo puerta propia. Con llave.» |
| Casa, ve un arma | Codicioso | «Linda espada. Más lindo es un techo.» |
| Arma | Fanfarrón | «Con un arma mejor, el dragón me pide autógrafo a mí.» |
| Arma, la consigue | Cualquiera | «Miren esto. No, de cerca. Más cerca.» |
| Ascender | Orgulloso | «Rango {rango}. Por ahora.» |
| Ascender, falló | Entendido | «El examen estaba mal hecho. Lo voy a demostrar.» |
| Revancha, se prepara | Rencoroso | «Primero una poción. Después, {lugar}.» |
| Revancha, gana | Cualquiera | «{lugar}: uno a uno. Yo no pienso desempatar.» |
| Revancha, pierde otra vez | Orgulloso | «{lugar} no me venció. Me convenció.» |
| Novato, lo invita | Protector | «{otro}, conmigo. Tú atrás, yo adelante.» |
| Novato, crece | Leal | «{otro} ya no me necesita. Qué bien. Qué feo.» |
| Asustado | Cualquiera | «Hoy no bajo a ningún lado. Ni al sótano.» |
| Enojado | Rencoroso | «No estoy enojado. Estoy tomando nota.» (con género) |
| Triste | Cualquiera | «Le guardé un lugar en la mesa a {otro}. Costumbre.» |
| Abandona la casa | Perezoso | «La casa puede esperar. El piso de acá no está mal.» |

## Viewers
- Su NPC tiene meta y ánimo, y el chat se entera cuando la cumple o la abandona.
- **No sale solo ni guarda su dinero por la meta**: solo cambia qué elige cuando el viewer escribe `!mision`, y lo que dice.
- `!meta` para verla o elegirla queda para después.

## Plan de código

| Paso | Archivos | Prueba |
|---|---|---|
| 1. Ánimo | `Core/Mood.cs` (nuevo), engancha donde ya se mueve la felicidad | Cada hecho da su ánimo; dura lo que debe; los rasgos lo cambian |
| 2. Metas | `Core/Goals.cs` (nuevo): sorteo, avance, final | Con semilla: se cumplen, se abandonan y ninguna queda trabada en 60 días |
| 3. Guardado | `Core/Save.cs`, versión siguiente a la del otro chat | Partida vieja recibe meta al amanecer; guardar y cargar la conserva |
| 4. Efectos | `Core/MissionChoice.cs`, compras, entrenar, reclutar | Cada meta mueve lo suyo; 30 días sin que nadie quede sin dinero para siempre |
| 5. Frases | `Narrativa.json` | Toda combinación tiene frase y ningún hueco vacío |
| 6. Ficha, registro y chat | `GuildBootstrap.cs`, `GuildBootstrap.Happiness.cs` | Prueba en juego y captura para el autor |

- La fila «Meta» de la ficha y las charlas que hoy hablan de la casa pasan a leer la meta real.
- El motivo de la misión suma dos: «es por su meta» y «es por cómo está hoy».
- Los pasos 3, 4 y 6 tocan archivos que el otro chat está usando para la tienda: empezar cuando haga su commit.
