# Comercio: almacén, venta, tiendas y uso de los recursos (propuesta; §0a y §0d aprobados el 2026-11-19)

2026-11-19. Responde a lo que dictó el autor ese día (vitrina tediosa, gremio "buen samaritano", NPC que cargan todo, sala Tienda, recursos sin uso). Todos los números son propuestas de la sesión para que el autor los cambie.

## Cómo está hoy (leído en el código)
- **Botín de armas** (`Guild.DistributeLoot`): el aventurero se queda el mejor par de manos y el gremio le compra **todo** lo demás al 30 % del valor real, sin mirar si le conviene. Va a `Storage`, sin tope (ya hay 188).
- **Vender armas** (`GuildBootstrap.cs` Serve/UseDisplay): Z/X recorre el almacén de a una, T tasa (25 c), V vende "al mercader": 50 % sin tasar, 90 % tasada. Nadie compra: la plata sale de la nada.
- **Recursos**: el gremio compra de la mochila al % que fija el Jefe (`BuyShare`, 50 %); lo que no compra lo lleva el NPC, va al stock de su tienda si tiene (tope 40, todo a la venta) o se lo lleva el mercader del amanecer al 30 %. La Corona compra el stock del gremio. La vitrina del gremio (mueble) vende recursos a NPC como "provisiones" que se gastan sin uso.
- **Uso real** de recursos: solo madera y piedra (10 y 10 para los cimientos).
- La sala **Tienda** ya existe en el plano del gremio (40 c/m²) pero no hace nada.

## 0. Cuánto vale cada cosa hoy (fórmula real de `WeaponGenerator.Generate`)
`valor = (daño × 5 + efectos × 10) × (rareza + 1) + 500 × rareza si tiene pasiva + 1000 × rareza si tiene activa`. El rango de la misión solo cambia la probabilidad de cada rareza, no el valor: un Raro de F vale lo mismo que uno de S. Simulado con 20 000 armas por rareza:
| Rareza | Daño (mediana) | Valor bajo / mediano / alto (p10, p50, p90) |
|---|---|---|
| Común | 12 | 45 / 60 / 85 c |
| Poco común | 22 | 3,3 / 4,9 / 6,4 p |
| Rara | 38 | 13,8 / 19,4 / 28,9 p |
| Épica | 58 | 40 / 59 / 87 p |
| Legendaria | 82 | 1 / 1,4 / 1,6 o |
| Mítica | 107 | 2 / 2,2 / 2,5 o |
Contra la paga: encargo F 1 p, mazmorra F 4 p, mazmorra D 12 p, mazmorra S 28 p (×1,2 por tablón). Un Raro vale como 5 mazmorras F; al 30 % el gremio paga 5,8 p por él, más que el contrato. Por eso se vacía la caja y se llena el almacén. Salto raro: Común → Poco común es ×8 (los efectos pesan mucho).
Recursos: de 8 c (carbón) a 140 c (cuerno de demonio). Pan 10 c, agua 3-4 c.

**El autor (2026-11-19): es muy barato.** Una Mítica a 2 o con parcelas de 1 a 3 o; con diez misiones y recursos ya te comprás una Legendaria. Quiere que el precio sume factores (ser mítica, la probabilidad de salida, cuántas existen, etc.) y que lo legendario y mítico sea muy raro de tener. También faltan armaduras y todo lo demás.

## 0a. Valor nuevo de las armas (propuesta)
`valor = 80 c × poder de la rareza × rareza de salida × calidad × escasez × historia`
- **Poder** (lo fuerte que es): Común 1, Poco común 5, Rara 15, Épica 40, Legendaria 100, Mítica 200.
- **Rareza de salida** (cuánto cuesta encontrarla: la inversa de su probabilidad en su mejor rango, relativa a la Común): 1; 1,5; 2,6; 7,5; 125 (el autor subió la Legendaria a 100 o); 225.
- **Calidad**: su daño, efectos, pasiva y activa contra la mediana de su rareza (la fórmula de hoy dividida por la mediana): de 0,75 a 1,5. Dos Raras no valen lo mismo.
- **Escasez**: 1 + 0,5 / (1 + cuántas de esa rareza hay en el poblado). La primera Legendaria vale ×1,5; con 9 dando vueltas, ×1,05.
- **Historia**: 0 a +50 % (ya en el diseño: quién la encontró, qué mató).

| Rareza | Valor mediano | Contra hoy | En trabajo (paga de hoy, una parte del grupo) |
|---|---|---|---|
| Común | 80 c | 60 c | 8 panes |
| Poco común | 6 p | 4,9 p | 6 mazmorras F |
| Rara | 31 p | 19 p | 10 mazmorras D |
| Épica | 2,4 o | 59 p | 34 mazmorras S |
| Legendaria | 100 o (150 o la primera) | 1,4 o | ~1400 mazmorras S, o 30 a 100 parcelas |
| Mítica | 360 o (540 o la primera) | 2,2 o | rara de ver: si alguien la consigue, la vende a lo que quiera (subasta a futuro) |

**Lo que cambia con esto**:
- **La Corona compra solo Raras o mejores** (para sus ejércitos; corregido por el autor), al 40 % tasadas y al 15 % sin tasar. Las Comunes y Poco comunes se venden entre personajes o se reciclan (herrero: materiales y, con suerte, la joya incrustada con su pasiva). Ojo: una Legendaria tasada le da al gremio 40 o de la Corona.
- **El gremio compra botín solo si le alcanza**: con estos precios no puede comprar una Legendaria, y está bien.
- **Armaduras** (cuando existan, `armaduras_y_equipo.md`): cada pieza = arma de su rareza × 0,6 (como en `economia.md` §4.1); escudo, como arma.
- **Resto del equipo y objetos**: hace falta una **lista de precios única** (pociones, comida, libros de oficio, mochila, pico y hacha de leñador, carpa, fogata, antorchas, flechas y carcaj, planos, núcleos de mazmorra) con precio base y rareza, en un solo lugar del código. Es el encargo previo a todo lo demás.
- **Recursos raros** deben subir con la misma lógica para que la forja cierre (un arma Rara forjada necesita insumos de ~20 p): Común ×1, Poco común ×2, Rara ×5, Épica ×15, Legendaria ×50 sobre su precio de hoy. A decidir junto con las recetas.
- **Paga de los contratos**: hoy crece en línea con el rango (mazmorra F 4 p, S 28 p); `economia.md` proponía ×2,5 por rango (S 12 o). Con ×2,5, una Legendaria serían ~8 mazmorras S: vuelve a ser barata. Hay que decidir las dos cosas juntas.

## 0d. Precios que se mueven con el tiempo (dictado del autor, 2026-11-19)
Que se juegue mucho tiempo y se sienta crecer con el pueblo. Van a venir guerras, impuestos de la Corona y de la ciudad, eventos (la Corona pide tantos materiales o tanto oro y suben los impuestos). Los precios tienen que subir de a poco, sin inflación descontrolada, salvo cuando una situación lo justifique.
Propuesta para que el código lo aguante desde ahora:
- **Todo precio = precio base × índice del reino × evento**. Los precios base (la lista única) no se tocan nunca; lo que se mueve son los multiplicadores.
- **Índice del reino**: empieza en 1,00 y sube solo, despacio: +0,5 % por semana de juego, y más si la plata en circulación (caja del gremio + plata de los NPC) crece más rápido que la población. Tope de subida por semana para que no se dispare.
- **Eventos** (cada uno con su duración y su multiplicador, sobre una categoría: un recurso, armas, comida, todo): «la Corona necesita 200 tablones en 10 días» (madera ×1,8 y paga extra por entregar), «guerra en la frontera» (armas y armaduras ×1,3, impuesto de guerra +5 %), «buena cosecha» (comida ×0,8). Se anuncian en las noticias y el cartel.
- **Impuestos** como porcentajes con nombre, cada uno por su lado: de la Corona sobre la caja del gremio, de la ciudad (los fija el Jefe, con topes de la Corona, `economia.md` §5.4), la comisión de cada venta.
- En este paquete de comercio solo se construye el índice y el lugar donde se enchufan los eventos (con uno de ejemplo, el pedido de la Corona); guerras e impuestos van después.

## 0b. Oficios con libro y tasación de jugadores (dictado del autor, 2026-11-19)
- **Todo oficio se desbloquea con un libro de principiante** (Tasador, Herrero, Boticario, Curtidor…). Cualquiera puede aprender cualquiera, pero primero tiene que conseguir el libro; después sube practicando (ya decidido: se sube de nivel con la práctica). La recolección (talar, minar) no pide libro.
- **Los jugadores y NPC también tasan**. Un tasador novato da números con mucho error, así que la gente va al gremio a tasar bien: **la tasación del gremio es la más precisa y la más cara**.
- Propuesta de números (a decidir): libro de principiante 5 p, lo vende la tienda del gremio (lo importa de la Corona a 3 p: es dinero que sale del juego). Error del tasador: Aprendiz ±40 %, Oficial ±25 %, Maestro ±12 %, Gran maestro ±5 %. Gremio: ±10 % con el cristal de tasación, cobra el **8 % del valor real** (un Raro: ~1,5 p; hoy cobra 25 c fijos). El tasador jugador cobra lo que quiera.
- **Por qué el gremio igual vende tasaciones**: los NPC compradores confían en la tasación según quién la hizo: la del gremio la creen entera; la de un tasador, según su rango (Aprendiz: no la creen y pagan como sin tasar; Maestro: casi entera). Así una tasación del gremio sube el precio de venta y paga su costo.

## 0c. Ideas de otros juegos (búsqueda del 2026-11-19, para elegir)
1. **Bandas de reacción del comprador** (Moonlighter 2, Recettear): el NPC mira el precio contra lo que cree que vale: por debajo de ~88 % "barato" (compra seguro), 88-104 % "justo", 105-120 % "caro" (a veces), más de 120 % "abusivo" (no compra y se queja). Se ve con un globo. Aplicado: reemplaza el «acepta 15-60 %» por estas bandas, centradas en lo que el NPC cree (tasación en la que confía). Fuente: saschb2b.github.io/game-mechanics/games/moonlighter-2/shop-pricing.
2. **Comisión de la Corona en cada venta** (EVE: corretaje 3 % + impuesto; Witcher 3: el mercader compra bajo y vende sobre el valor): 5 % de cada venta de una lista pública se va del juego. Sumidero contra la inflación. Fuente: eveonline.com/news/view/updates-to-sales-taxes-and-brokers-fees.
3. **Alquiler de la tienda** (Ultima Online: el vendedor cobra por día y se va si no le pagan): cada tienda de NPC paga al gremio 20 c por día + 1 % del valor de su lista; si no puede, cierra. Le da ingreso al Jefe por el poblado. Fuente: uoguide.com/Vendor.
4. **Presupuesto del comprador** (Recettear): cada NPC entra con su plata y compra hasta un tope por día; las tiendas que venden justo ganan fama y atraen más compradores. Fuente: recettear.fandom.com/wiki/Pricing_Strategies.
5. **Lo que sale de reventa, no de "practicar"** (Raph Koster sobre Ultima Online: los NPC compraban todo, los artesanos fabricaban para subir de nivel y el oro se infló): el gremio y el mercader no compran todo; el oficio sube por encargo cumplido o venta a alguien que lo usa, no por fabricar. Coincide con el punto 2 de abajo. Fuente: raphkoster.com/?p=16263.
6. **Precio según cuánto hay** (Kenshi, con mods): precio = valor × (stock base / stock actual)^0,3, con tope ±40 %. Si todos traen colmillos de lobo, bajan. Fuente: almarsguides.com (Kenshi, comercio).
7. **El valor del fabricado sale de sus partes** (Witcher 3): arma forjada = suma de materiales × un factor, para que desarmar y rehacer no sea una máquina de plata. Coincide con la "cadena de precios" del autor. Fuente: gamedeveloper.com, artículo de CD Projekt sobre la economía de Witcher 3.
8. **Tope diario de práctica** (Albion, puntos de aprendizaje): el libro abre el oficio y la práctica sube; con un tope por día nadie lo sube de golpe.
9. **Tasar gratis como premio** (Diablo 2: Deckard Cain identifica gratis si lo rescataste): una misión o contrato podría dar tasaciones gratis del gremio.
- Chocan: comisión alta + precio por stock deja sin margen a las tiendas (si se usan los dos, comisión de 3 %). Tasación muy precisa y barata hace inútil al tasador jugador; muy cara y nadie tasa.
- No se encontró nada citable sobre confianza en tasadores entre jugadores: la regla "el NPC cree según el rango del tasador" (0b) es nuestra.

## 1. Menú del almacén (reemplaza Z/X/T/V)
E en el almacén del gremio abre una lista con dos pestañas, **Armas** y **Recursos**: nombre, rareza, tasado o no, valor tasado, precio de venta si está a la venta. Por fila: **Tasar** (25 c), **Poner a la venta** (precio sugerido = tasado × 1,25; − y + de a 10 %), **Vender a la Corona**. Arriba: **Tasar todo lo no tasado** (muestra el costo total antes) y ordenar por rareza o valor.
- La Corona paga como hoy: 50 % sin tasar, 90 % tasada (es la salida segura y crea dinero).
- **Cupo del almacén**: 40 armas y 150 unidades de recurso (hoy 150 ya existe). Partidas viejas con más armas: se conservan, pero el gremio no compra más hasta bajar de 40.

## 2. El gremio compra solo lo que le conviene
- El arma encontrada es **del aventurero**. Al volver: se equipa si es mejor; si no, la ofrece al gremio.
- El Jefe fija en la Caja dos cosas: **qué rareza mínima compra** (por defecto Poco común) y **a qué % del valor** (por defecto 30 %, entre 10 y 60). El aventurero acepta si el % no baja de lo que pide (15 a 45 % según su nombre y su ahorro, como ya pasa con el recargo de la vitrina). Sin cupo o sin caja, no compra.
- Lo que el gremio no compra: si el NPC tiene tienda, va al **depósito** de su tienda para venderlo; si no, lo vende al mercader del amanecer al **20 %** (menos de lo que paga el gremio, para que vender al gremio siga conviniendo).
- **Ejemplo** (valores medianos reales): un grupo vuelve de una mazmorra D con una espada Común (60 c), un arco Poco común (4,9 p) y un hacha Rara (19,4 p). El gremio (mínimo Poco común, 30 %) compra el arco por 1,5 p y el hacha por 5,8 p; la espada se la queda el que la trajo (tienda o mercader al 20 %: 12 c). Si el Jefe tasa el hacha en el gremio (8 %: 1,6 p) y la vende a un NPC a 22 p, gana 14,6 p; a la Corona (90 %: 17,5 p), gana 10,1 p.
- **Ojo**: el gremio no sabe el valor real sin tasar. Variante a decidir: sin tasar, el gremio ofrece por la rareza que se ve (el color), al precio de la rareza más baja de esa franja; el aventurero acepta o se la lleva. Así comprar sin tasar es una apuesta para los dos.

## 3. Lo que carga cada NPC
| Dónde | Qué guarda | Tope |
|---|---|---|
| Encima (se pierde al caer) | mano principal y secundaria, hasta 3 panes y 3 aguas, **mochila de 10 unidades** de recurso | 10 |
| Casa (con techo: Cabaña o más) | **baúl**: recursos que guarda (madera y piedra para la obra, lo que vende después) y **2 armas de repuesto** | 30 unidades |
| Tienda | **depósito privado** (40 unidades y 6 armas) y una **lista a la venta** de hasta 10 cosas; el público solo ve la lista | — |
- Al volver de misión: lo que no entra en la mochila va primero a la tienda, después a la casa; lo que no entra en ningún lado lo vende al mercader.
- Al caer en mazmorra pierde lo que lleva encima (hoy pierde las armas; se suma la mochila). Lo de la casa y la tienda queda.
- Cada amanecer el dueño pasa de su depósito a la lista lo que más vale, hasta llenarla.

## 4. Sala Tienda del gremio
- Se construye en el plano como cualquier sala (ya está: 40 c/m²). Adentro, un **mostrador** (viene con la sala) y **vitrinas** (el mueble de hoy, 200 c).
- E en el mostrador abre la **lista de venta del gremio**, la misma del menú del almacén. Cupo: **10 cosas con el mostrador, +5 por vitrina** (un arma o un lote de recurso cuenta como una).
- **Quién vende**: con el Jefe en el mostrador, siempre; sin él, solo si contrató un **tendero** (como la recepcionista: 1 aventurero, sueldo 50 c por día). Sin tendero y sin Jefe, la tienda está cerrada.
- **Quién compra**: los NPC al volver de misión (hoy ya pasa en tiendas de NPC, 30 % de probabilidad). Un NPC compra un arma si es de su clase y mejor que la que tiene, le alcanza la plata con holgura y el precio no pasa de lo que cree que vale: valor tasado × (1 + 15 a 60 %); **sin tasar paga como máximo la mitad del valor**, así que tasar antes de vender conviene. Los espectadores del chat y los jugadores reales, más adelante (hace falta un comando de chat y el juego en línea).
- Lo de la vitrina del gremio de hoy (recursos como "provisiones") pasa a esta lista.

## 5. Uso de los recursos: recetas en las tiendas
Cada tienda de NPC tiene un **rubro** fijo según su dueño (lo elige al abrirla por lo que más trae): **Botica**, **Herrería** o **Curtiduría**. Cada amanecer el dueño fabrica con lo que tiene en el depósito y pone lo hecho a la venta. Los NPC lo compran porque les sirve:
| Rubro | Receta (ejemplo) | Insumos a precio Corona | Vende a | Para qué |
|---|---|---|---|---|
| Botica | **Poción menor**: 2 hierbas + 1 gel de slime | 29 c | 45 c | en mazmorra: −30 % de probabilidad de caer, se gasta |
| Botica | **Antídoto**: 1 hierba de ciénaga + 1 flor de luna | 49 c | 75 c | encargos de pantano y de noche: +10 % de éxito |
| Herrería | **Arma común**: 3 mineral de hierro + 2 carbón | 58 c | 90 c | arma de su familia; los que no tienen arma o la tienen mala |
| Herrería | **Arma poco común**: 1 lingote viejo + 2 mineral de hierro + 1 colmillo de ogro | 132 c | 200 c | igual, rareza Poco común |
| Curtiduría | **Mochila grande**: 2 pieles de lobo + 1 seda de araña | 70 c | 110 c | mochila de 10 a 16 unidades |
- Margen del artesano: vende a ~1,5 veces lo que costaron los insumos (la "cadena de precios" del autor: el precio sale de los insumos).
- Lo que no sirve para nada (orejas de goblin, insignias de clan, mercancía robada, huesos antiguos) queda como **trofeo**: solo lo compra la Corona. El resto de los recursos (escamas, esquirlas, cuernos, esencias) entra en recetas más caras después de aprobar estas.
- El gremio también puede vender sus recursos a los artesanos desde su lista de venta (más que lo que paga la Corona, menos que lo que vende el artesano).

## Quién le paga a quién (resumen)
- **Entra dinero de afuera**: la Corona (contratos, recursos y armas que el gremio le vende), el mercader del amanecer (a los NPC, barato).
- **Se mueve adentro**: gremio → aventurero (paga, compra de botín elegido), aventurero → gremio (lista de venta, pan y agua), aventurero → aventurero (tiendas, recetas, materiales de obra).
- **Sale del juego**: obras de casas, tasación, sueldos del tendero y la recepcionista.

## Orden de encargos propuesto (cada uno chico, de a uno)
50. Menú del almacén (armas y recursos, tasar, tasar todo, vender a la Corona). Saca Z/X/T/V.
51. El gremio compra solo lo que le conviene (rareza mínima, %, cupo de 40); el sobrante va a la tienda del NPC o al mercader al 20 %.
52. Lo que carga el NPC: mochila de 10, baúl de casa, depósito privado y lista a la venta de la tienda; pérdida de la mochila al caer. Guardado nuevo.
53. Lista de venta del gremio y NPC que compran armas de ella (con o sin tasar).
54. Sala Tienda con mostrador, cupo por vitrina y tendero contratable.
55. Rubros y recetas de las tiendas de NPC, y efecto de la poción, el antídoto, el arma fabricada y la mochila.
