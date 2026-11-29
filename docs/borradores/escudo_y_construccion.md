> **Borrador sin aprobar, 2026-11-29.** Pedido del autor: elegir el escudo del gremio junto al nombre; que salga en los estandartes que se compran y ponen, en decoración de la ciudad y en los tabardos futuros; más piezas y mejor interfaz de construcción para adentro y afuera, decorativas y con función. Completa `construcciones.md` (§2 colocación, §4 catálogo, §5 ambiente).

# Escudo del gremio y construcción

## Lo que hay hoy (leído en el código)
- `Furniture.Pieces.cs`, `Charge`: 4 figuras geométricas (rombo, espadas cruzadas, estrella, anillo) que elige la semilla de **cada pieza**: dos estandartes del mismo gremio llevan figuras distintas. `Emblem` (sillón, tablón, chimenea, fachada) usa la misma.
- Los colores de tela salen al azar de la semilla del gremio (`FurnitureStyle.Dyes`, 6 tintes).
- Construcción (`GuildBootstrap.Build.cs`): lista de texto con rueda, 17 entradas; nada se puede quitar ni vender y solo el mostrador de tienda se mueve; el estandarte comprado siempre es de pie (colgado en la pared solo lo usa la sala); afuera solo el farol de maná.

## 1. Escudo (primero)
- Regla pura `Core/Crest.cs`: forma (6), división del fondo (8), figura (16 a 20), color de fondo, segundo color y color de figura. Se guarda (subir versión); partida vieja: escudo sacado de la semilla del gremio.
- Se elige en «Fundación del gremio», junto al nombre: vista grande, flechas por fila, «Al azar». Regla de contraste: la figura no puede llevar el mismo color que el fondo.
- Una sola textura por gremio para todo: estandarte, emblemas, interfaz (cabecera del menú, guardados) y, después, tabardo.
- Los dos colores del escudo tiñen las telas del gremio (estandartes, alfombras, sillón) en vez del tinte al azar.
- Figuras: dibujadas o de dominio público (CC0), de heráldica propia; nada de otro juego.
- Más adelante: cambiarlo en el Sillón pagando; imagen propia del streamer.

## 2. Interfaz de construcción
- B abre un panel con pestañas Funcionales, Interior, Exterior y Pared; cada pieza con imagen, precio, efecto y cuántas hay. Clic elige y se coloca como hoy.
- Con una pieza puesta en la mira: mover (gratis), cambiar variante, quitar (devuelve la mitad).
- Piezas de pared: se pegan a la pared que se mira.

## 3. Piezas nuevas, primer lote
Con función (a proponer número por número antes de programar): tapiz grande con escudo, fuente, estatua del gremio, banco de plaza, maceta, farol con estandarte, muñeco de práctica, puesto de mercado, arco de entrada con escudo.

## 4. Tabardo
Prenda de Blender sobre la armadura (hombre y mujer) con la textura del escudo en el pecho, color del gremio, tela con Cloth.
