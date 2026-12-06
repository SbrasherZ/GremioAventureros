# Encargos propios del Jefe y buzón de cartas (propuesta, sin construir)

Pedido del autor (2026-12-06, de madrugada): «una función que permita al recepcionista (jugador) y al Jefe del gremio crear encargos. Imaginate que necesitás 10 de madera: el jefe crea el encargo, lo pone en el tablón o se lo da personalmente a quien quiera. Un creador de encargos con todos los encargos puestos. También un sistema de cartas: un mueble recibidor de cartas donde el JEFE pueda enviar cartas a cualquier jugador que ponga su nombre de aventurero (solo con quien te hayas presentado); más adelante, cartas a jefes. Sirve para recibir cartas de NPC que piden misiones: un noble que pide diez pieles de buena calidad. Esa carta da permiso al Jefe para crear un encargo, ponerlo en el tablón, y luego reenviar la carta al destinatario con los ítems para terminar la misión y cobrar. El Jefe ya sabe en la carta cuánto va a cobrar y con eso fija la recompensa y cuánta gente mínima debe ir.»

## Tres piezas (de menor a mayor)
1. **Creador de encargos** (Jefe y recepcionista). Menú en el mostrador / escritorio: elegir una plantilla de las que ya existen (50 hoy: `Resources/Encargos/*.json`), mapa y dificultad, o un encargo de **entrega** libre («traer N de {ítem}»). Fija la recompensa (sale del tesoro del gremio, con tope), el mínimo de aventureros y el plazo. Lo deja en el tablón o se lo entrega en persona a un aventurero (el NPC lo acepta o no según su relación).
2. **Buzón** (mueble nuevo). Cartas entrantes y salientes. Salientes: solo a aventureros con quienes el Jefe ya habló (relación ≥ «presentado»); texto corto de plantillas + un ítem adjunto opcional. Entrantes: de NPC (nobles, mercaderes, el pueblo).
3. **Cartas de solicitud**: un NPC pide «10 pieles de buena calidad por 400 monedas». Aceptar la carta habilita al Jefe a crear **ese** encargo (ya con paga fija por la carta, el Jefe puede subir la parte para los aventureros, no bajar de un mínimo). Cuando el gremio junta los ítems, el Jefe reenvía la carta con ellos y cobra la diferencia. Si vence el plazo, la relación con ese NPC baja.

## Ejemplo corto
Llega una carta: «Lady Ashwell pide 10 pieles de calidad Poco común o mejor, en 5 días; paga 500». El Jefe la abre, crea el encargo «Pieles para Lady Ashwell» con paga 300 a los aventureros y mínimo 2 personas, lo clava en el tablón. Los aventureros cazan animales (cuero ya existe), traen el cuero al almacén; el Jefe mete 10 en la carta, la devuelve y cobra 500 (200 de margen para el gremio).

## Qué ya existe y se reusa
- Tablón con encargos en papel, plantillas y generador (`ErrandLibrary`, `ErrandRun`), cuero y lana de los animales de caza, relación con aventureros, menú del Jefe (`GuildBootstrap.BossMenu.cs`), mostrador (`GuildBootstrap.Counter.cs`).
- Falta: modelo de datos de carta, mueble buzón, UI de redacción, guardado (subir versión), entrega de ítems al NPC, y un generador de cartas de NPC.

## Preguntas para el autor
1. ¿Empiezo por el **creador de encargos** (pieza 1) solo, sin cartas? Recomendación: sí, es la base de las otras dos.
2. ¿La recompensa sale del tesoro del gremio o de una moneda aparte? Recomendación: del tesoro, con tope por rango.
3. ¿Los aventureros pueden aceptar un encargo propio de entrega (traer N de algo) sin salir a mapa, o siempre es una salida? Recomendación: siempre salida, salvo recolección que ya tenga mapa.
4. ¿Las cartas de NPC llegan al azar un par por día, o ligadas a la reputación del reino? Recomendación: al azar, 1 cada 2 días, subiendo con el rango del gremio.
