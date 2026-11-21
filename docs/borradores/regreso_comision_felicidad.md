# Regreso por el mostrador, comisión del Jefe y felicidad (borrador, 2026-11-21)

Tres pedidos del autor del 2026-11-21. **Aprobado por el autor el 2026-11-21** con las respuestas recomendadas (fila en `DECISIONES.md`); el margen baja a 10 % (Ascuria 15 %). A futuro, la felicidad decide si aceptan las misiones privadas que el Jefe les encarga. Van después de los 4 encargos de `mostrador_salidas.md` (tocan el mismo `GuildBootstrap.cs` y la misma fila del mostrador).

## Cómo está hoy (leído en el código)
- Al terminar el tiempo de la misión, `AdventurerNpc` llama a `ReturnFromMission` → `ReturnAlone` / `ReturnParty` (`GuildBootstrap.cs`): todo se resuelve en el acto (resultado, paga, experiencia, botín, muertes) y sale una línea del registro. `Guild.HandIn` reparte el botín en las mochilas y `SellPack` vende solo lo que el gremio compra: a `BuyPrice` (`BuyShare`, 50 % del precio de hoy, el Jefe lo mueve de 20 a 100), salvo lo marcado «no compra» (`UseOf`), hasta que se llena el depósito o no alcanza la caja. Lo que sobra va a su tienda, su baúl o al mercader. Deja un recuerdo `GoodSale` o `BadSale`.
- Paga (`Guild.Pay`): el cliente paga `Reward × (1 + Commission)`; los aventureros cobran el `Reward` entero y el gremio se queda la diferencia. `Commission` es el **margen**: 20 %, +5 % por taberna, tope 40 %. Encargo F promedio: el cliente paga 480 c, el grupo cobra 400 c y la caja gana 80 c. La deuda con la Corona se retiene de la mitad de esa diferencia.
- Irse del gremio: hoy solo por plantones (`Grudges`, 3 → `LeaveGuild` por el portón). Hay recuerdos con el Jefe (`RefusedByBoss`, `BossVisit`, `GoodSale`…), hambre y sed (`IsStarving`), amigos, pareja y rivales (`Social`), casa (`Home`) y 16 rasgos en `Narrativa.json` (Codicioso, Leal, Rencoroso, Glotón, Optimista, Agorero, Solitario…).
- `rasgos_y_partes.md` §1.4 ya proponía un «apego al gremio» de 0 a 100 que, en 0, hace que el NPC se vaya. Nunca se decidió. La felicidad de abajo es esa misma idea, con el nombre que usa el autor.

---

## 1. Regreso por el mostrador

**Enfoque.** El regreso pasa a tener dos momentos:
1. **Al llegar** se resuelve igual que hoy: resultado, paga, experiencia, botín, muertes. La paga entra sola, porque la comisión ya es una regla que el Jefe fijó antes (punto 2). Así nadie se queda sin cobrar si el Jefe no está.
2. **En el mostrador** se presenta el informe. El que volvió (en un grupo, el líder; los demás esperan en el salón) va directo al mostrador, sin descansar antes. Su globo dice «¡Volvimos de "Escoltar carro"!». E abre la **nota de informe** con la misión, el resultado, lo que cobró cada uno, la comisión, lo que encontraron, quién cayó y lo que **quieren venderle al gremio**: cada recurso con su cantidad y el precio de compra de hoy (`BuyPrice`). Lo marcado «no compra» aparece sin tildar.
   - **Comprar todo (E)**, una tilde por línea, **No comprar (Q)**. Lo que no compra el Jefe se lo quedan, y sigue la ruta de hoy: tienda, baúl o mercader.
   - Si el Jefe no atiende, la paciencia es la misma que en los pedidos (60 s con el Jefe en el mostrador, 180 s sin él). Al agotarse, se van con todo (−3 de felicidad).
   - **Con recepcionista**, ella decide con las reglas que ya existen: compra lo que no está en «no compra», al `BuyShare` del Jefe y mientras alcance la caja. «Configurar qué compra» ya está hecho en el menú del almacén; solo falta enchufarlo a la nota.
   - La fila del mostrador se atiende en orden de llegada. La nota del grupo que pide misión sigue yendo primero.
   - Si murieron todos, no hay informe (muro de caídos, como hoy). Si murió alguno, el informe lo dice.

**Ejemplo de la nota:**
> **Informe · Kaede y Bruno · «Limpiar la madriguera» (rango E) · Éxito**
> Cobraron 3,6 p cada uno (comisión 10 %: 80 c al gremio) · Kaede halló *Daga curva* [Poco común]
> Quieren vender: ☑ 3 pieles de lobo (12 c c/u = 36 c) · ☑ 1 saquito de esporas (4 c) · ☐ 2 colmillos de rata (no compra)
> E Comprar lo marcado (40 c) · Q No comprar · Esc cerrar

**Código** (para después del sí): `HandIn` se parte en «repartir en mochilas» (al llegar) y «vender lo elegido» (en el mostrador). La línea del registro sale al cerrar la nota. Nota nueva en el estilo de ventana del sistema.

---

## 2. Comisión del Jefe

**Choque.** Hoy el margen (20 %, en Ascuria 25 %) lo paga el cliente por encima de la paga. La comisión que pide el autor es otra cosa: un porcentaje de lo que cobra el aventurero, que fija el Jefe (10 % por defecto, de 1 a 50 %). Hay dos formas de que convivan:

- **Opción A, dos capas (recomendada).** El **margen** (20 %, Ascuria 25 %, +5 % por taberna) lo sigue pagando el cliente al gremio por publicar el encargo. Es fijo por reino, el aventurero no lo ve y la tabla de reinos no cambia. La **comisión** sale de la paga del aventurero. Es la palanca del Jefe y le cuesta felicidad.
  - Ejemplo, encargo F de 4 p: el cliente paga 4,8 p; el margen le deja 0,8 p al gremio; Kaede cobra 4 p y la comisión de 10 % le saca 0,4 p. **Kaede se lleva 3,6 p y la caja suma 1,2 p** (hoy suma 0,8 p).
  - Contra: con la comisión por defecto el gremio gana un 50 % más que hoy por encargo, y el aventurero un 10 % menos (el pueblo crece más lento). Se puede compensar bajando el margen a 10 % (Ascuria 15 %): así, por defecto, la caja queda casi igual que hoy.
- **Opción B, una sola.** Se va el margen: el cliente paga la paga y la única tajada es la comisión del Jefe. El 20 % del reino pasa a ser «lo que se acostumbra» (debajo de eso la comisión no enoja) y la ventaja de Ascuria es que ahí se aguanta hasta el 25 %. Contra: cambia la fila ya aprobada y, a 10 %, el gremio gana la mitad que hoy.

**Común a las dos:**
- Una sola comisión para todo el gremio, que se ajusta en el Sillón, pestaña Caja, de a 1 % (como `BuyShare`). La comisión distinta por aventurero queda para después.
- Los encargos son de clientes (NPC de los alrededores y de ciudades vecinas; más adelante, jugadores), no de la Corona. El texto «la Corona pagó» pasa a «pagó el cliente». Ponerle nombre al cliente («el molinero de Valdeyerba») queda para otra tanda.
- La deuda se sigue reteniendo de la parte del gremio, nunca de la del aventurero.
- La felicidad (punto 3) se mueve en cada cobro según la comisión.

---

## 3. Felicidad del aventurero

**Enfoque.** Un número de 0 a 100 por aventurero. Arranca en 60 (el recién llegado viene con ganas) y se guarda, con una subida de versión del guardado. Con 20 o menos anda «descontento»: lo dice la ficha, sale un globo y una línea en el registro. **En 0 se va del gremio** por el portón, con el `LeaveGuild` que ya existe. Cada amanecer se acerca 1 punto a 50 (se le pasa, igual que los recuerdos se olvidan). Se ve en la ficha y en la lista del Sillón > Aventureros (ordenable).

**Reemplaza los plantones** (recomendado): un plantón resta 15 en vez de sumar un `Grudge`, así hay una sola regla para irse. Una partida vieja arranca en 60 − 15 × plantones.

| Sube | Puntos | Baja | Puntos |
|---|---|---|---|
| Misión con éxito (sobre su rango) | +2 (+4) | Comisión sobre el 10 % (en cada cobro) | −1 cada 5 puntos |
| Comisión bajo el 10 % (en cada cobro) | +1 cada 5 puntos | Plantón en el mostrador | −15 |
| Asciende de rango | +8 | El Jefe rechaza su pedido | −3 |
| El Jefe le compra lo que trae a buen precio | +1 | Informe ignorado o nada comprado | −3 / −1 |
| Casa propia / mejora | +10 / +5 | Misión fallida / pierde el arma / casi muere | −2 / −5 / −3 |
| Pareja nueva | +5 | Muere un amigo o su pareja | −10 |
| Salida con el Jefe / visita amable | +3 / +1 | Un día con hambre o sed (`IsStarving`) | −2 |
| Por día con un amigo en el gremio (hasta 2) | +1 | Por día con un rival en el gremio (hasta 2) | −1 |

**Rasgos que ya existen:** Codicioso, la comisión le pesa el doble. Leal, pierde la mitad y en 0 no se va: se queda y lo dice («no me voy, pero esto no es vida»). Rencoroso, los plantones y rechazos le pesan ×1,5. Glotón, el hambre le pesa el doble. Optimista, pierde ×0,75. Agorero, gana ×0,75. Solitario, los amigos y rivales no le cuentan.

**Ejemplo.** Kaede (Codiciosa) tiene 60 de felicidad y el Jefe sube la comisión a 25 %. Vuelve de un encargo F con éxito: +2, pero la comisión está 15 puntos por encima del 10 %, −3 ×2 = −6, y queda en 56. El Jefe le compra las pieles: +1, 57. Esa noche no le alcanza para pan: −2, 55. Si sigue así, en unos 12 encargos baja a 0 y sale por el portón: *«Kaede deja el gremio: con lo que me sacan acá, me voy a Marhold».*

**Para después:** que la felicidad baja haga pedir menos misiones o hable mal del gremio a los viewers.

---

## Preguntas para el autor
1. **La paga**: ¿entra al llegar (recomendado) o recién en el mostrador, con el informe?
2. **Informe ignorado**: ¿solo −3 de felicidad (recomendado) o cuenta como plantón?
3. **Comisión**: ¿opción A, dos capas (recomendada), u opción B, una sola? Con la A, ¿se deja el margen en 20 / 25 % o se baja a 10 / 15 % para que la caja no crezca?
4. **¿La felicidad reemplaza los plantones?** (recomendado: sí).
5. **Viewers**: ¿en 0 también se van? (recomendado: sí, y pueden volver a invocarlo).
6. **Salidas personales al bosque**: ¿pasan por el mostrador al volver? (recomendado: no, no traen nada para vender).
7. ¿Los números de la tabla de felicidad sirven para arrancar?

## Encargos (después del sí, de a uno)
1. Core: `HandIn` partido en repartir y vender lo elegido, con prueba.
2. Nota de informe y fila del mostrador, y recepcionista con `UseOf` y `BuyShare`.
3. Comisión: regla en `Pay`, ajuste en Sillón > Caja, guardado y texto «pagó el cliente».
4. Felicidad en Core: número, guardado y migración desde `Grudges`, rasgos y deriva al amanecer, con pruebas.
5. Conectar los sucesos de la tabla y la salida en 0.
6. Ficha y lista del Sillón.
