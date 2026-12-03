# Cuatro propuestas para aprobar (2026-12-02, noche; sin construir)

Salen de la respuesta del autor a `ideas_juegos_parecidos.md` (fila de `DECISIONES.md` del 2026-12-02). Cada una trae un ejemplo. Se programa solo con su sí. Los festivales tienen su propia sesión propuesta.

---

## 1. Gremio rival NPC (un jugador)

**Qué es.** Un segundo gremio del mismo reino, en otro pueblo, que nunca se ve entero: se conoce por lo que hace. Tiene nombre, escudo propio (el mismo generador de escudos), un Jefe con personalidad y un rango de gremio que sube y baja con las mismas reglas que el tuyo.

**Cómo compite** (todo en `Core/`, simulado por día):
- **Contratos de la Corona**: a veces la Corona da un pedido especial al primero que lo acepte. Si tardás más de un día, se lo lleva el rival, y el mensajero del rey te avisa.
- **Reclutar a tus infelices**: un aventurero tuyo con felicidad baja puede recibir una oferta del rival y aceptarla. Te enterás por un globo en la taberna: «me ofrecieron un lugar en *Los Halcones de Ceniza*».
- **Desafíos**: cada tanto su Jefe te manda un desafío: un duelo en el campo de entrenamiento, o el primero que limpie una mazmorra nueva. Ganar sube tu reputación ante la Corona y baja la de ellos.
- **Tabla del reino**: en el tablón, una hoja con el rango de los dos gremios y sus últimas hazañas.

**Ejemplo.** Día 12. Llega el mensajero: «La Corona necesita un grupo para la cripta de Valdeluz, el primero que acepte». No aceptás ese día. Día 13: «*Los Halcones de Ceniza* tomaron el contrato de Valdeluz». Día 15, en la taberna, Mirta (infeliz, comisión al 40 %): «Los Halcones pagan mejor, eh…». Día 16 se fue con ellos, y su nombre aparece en la hoja del rival.

**Números a fijar**: probabilidad de pedido especial por día, días de plazo, umbral de felicidad para irse, frecuencia de desafíos.

**Depende de**: la felicidad (aprobada el 2026-11-21, sin construir). Sin ella, el robo de aventureros queda para después.

---

## 2. Rumores con los globos de texto

**Qué es.** Los aventureros que están en la sala dicen en un globo frases sobre lo que pasó en el gremio. El sistema de globos ya existe: viewers, pedidos y recepcionista (`ShowBubble`).

**De dónde salen.** De hechos reales del día, guardados en una lista corta de «noticias del gremio»: un grupo que volvió con botín raro, uno que murió o volvió herido, un contrato que expiró, la comisión subió o bajó, una pieza nueva en la plaza (la estatua), el rival que ganó algo. Cada hecho tiene 3 a 5 frases en `Narrativa.json`, según la personalidad del que habla (orgulloso, cauteloso, chismoso…).

**Reglas.** Un rumor cada 40 a 90 s, dicho por alguien cerca del Jefe y nunca dos seguidos del mismo. Cada hecho se comenta unos 2 días y después se olvida. Sin efecto en los números: es ambiente, aunque cuenta la reputación.

**Ejemplo.** Ayer subiste la comisión del 10 al 25 %. Hoy, junto a la barra: «¿Viste? Ahora el Jefe se queda con un cuarto de la paga». Otro, más leal: «Algo habrá que pagar para mantener esto, che». Y si la estatua es nueva: «¿Esa de la plaza no se parece a Ivana?».

---

## 3. Decoración que sube la felicidad (solo un jugador)

**Qué es.** Cada pieza decorativa suma **ambiente**, adentro y afuera. El ambiente da un bono chico a la felicidad diaria de los aventureros. Hay un tope por tipo de pieza, para que no convenga llenar todo de lo mismo.

**Números de ejemplo:**
- Maceta 1, macetas 2, jardinera 2, banco 2, farol 2, farol con estandarte 4, fuente 8, árbol plantado 3, estatua 12, arco 15.
- Solo cuentan las primeras 4 de cada tipo.
- Felicidad por día: +1 cada 20 de ambiente, hasta +3.

**Ejemplo.** Plaza con fuente (8), estatua (12), 4 faroles (8) y 2 jardineras (4): ambiente 32, +1 felicidad por día. Con el arco (15) llega a 47, +2.

**En línea**: sin efecto, como pidió el autor. Lo decide una bandera del modo de juego.

**Depende de**: la felicidad, sin construir. Se puede hacer primero el número de ambiente y mostrarlo en la ventana del gremio.

---

## 4. Barra de fallos: el Pulso

**Nombre.** El autor dijo «Rey Demonio», pero en `MUNDO.md` el villano de cada temporada es **el Heraldo Oscuro**, avatar de la Sima, y lo que sube cuando despierta ya se llama **el Pulso**. El Rey Demonio es el rey de Ascuria, un reino más. Propuesta: **cada encargo o mazmorra fallados sube el Pulso**. **Respondido (autor, 2026-12-02): Pulso del Heraldo.** El Rey Demonio es un rey más, poderoso y neutral malo.

**Qué hace.**
- Encargo fallado o expirado +1. Mazmorra fallada (el grupo vuelve sin el núcleo) +3. Grupo entero caído +5.
- El Pulso baja de a poco con cada núcleo entregado.
- Por umbrales: 25 hace más fuertes a los monstruos de la zona; 50 trae una oleada del miasma contra el pueblo, que se pelea en la plaza; 100 despierta al Heraldo, el jefe de temporada.

**Un jugador**: el Pulso existe, pero la dificultad no se sube a propósito. Solo lo mueven los fallos que pasan solos.
**En línea**: además, cada tanto una misión sale más difícil que su rango estimado, sin avisar, para que a veces se falle. La recepcionista puede sospecharlo: «este encargo huele raro».

**Ejemplo.** Semana 2: tres encargos expirados (+3) y una mazmorra sin núcleo (+3) dejan el Pulso en 31. Los lobos del bosque pegan un 10 % más, y en la taberna: «dicen que el miasma está inquieto». Entregar dos núcleos (−4 cada uno) lo baja a 23 y el efecto se va.

**Números a fijar**: cuánto sube y baja cada cosa, y los umbrales.

---

## Orden sugerido

1. **Rumores**: chico, sin dependencias, y le da vida a la sala ya.
2. **Gremio rival**: primero la parte de contratos y desafíos, sin el robo de aventureros.
3. **Felicidad** (aprobada el 2026-11-21): de ella dependen el ambiente y el robo de aventureros del rival.
4. **Pulso**: después de los festivales y del calendario, porque sus oleadas son eventos del calendario.
