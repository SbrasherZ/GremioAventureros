# Salón del gremio, de cero (ejemplo del 2026-12-27)

Muestra en Blender para decidir si vale la pena reemplazar el salón actual. **Nada de esto está en el juego.** Imágenes en `docs/galeria/gremio_nuevo/`.

## Correr
```
ESTILO=A blender -b --factory-startup --python escena.py              # arma todo: salida/gremio_nuevo.blend
blender -b salida/gremio_nuevo.blend --python medir.py                # medidas, apoyos, choques, sillas, pasos (4 s)
ESTILO=A blender -b salida/gremio_nuevo.blend --python render.py -- entrada gente   # vistas en VIEWS; gente = recepcionista, Jefe y las tres armaduras en C (pide `armaduras.py hornear` y `costuras.py`)
blender -b --factory-startup --python oficina.py -- jefe              # rincón del Jefe con los mismos módulos
blender -b --factory-startup --python hoja.py -- salida.jpg mesa:20 hoy=Mesa_v0:20   # piezas sueltas, nuevas o del juego
blender -b salida/gremio_nuevo.blend --python exportar.py             # FBX en salida/fbx, releídos y comprobados
python texturas.py · python boceto.py · python hojas.py               # mapas pintados, boceto, hojas (Pillow)
```
`MODO` elige qué se arma y se mide (`escena.py`, `medir.py`, `render.py`): `vacio` = lo que recibe una partida nueva (edificio y 4 faroles de pared); `mostrador` = más el mostrador que el jugador coloca; `lleno` (sin poner nada) = **ejemplo** de un salón decorado por un jugador. La chimenea, la alfombra, los estandartes, las lámparas y los muebles son piezas del catálogo de construcción, nunca vienen puestos (autor, 2026-12-27).
```
NIVEL=2 MODO=mostrador ESTILO=A blender -b --factory-startup --python escena.py   # NIVEL 1 a 3: salida/gremio_mostrador2.blend; medir.py controla filas contra pilares
python -B esquema_mostrador.py                                                # planta de los tres niveles y lámina de renders
```
`salida/` no va al repositorio.

## Los dos estilos (el autor eligió: salón en A, armaduras en C, 2026-12-27)
`ESTILO=A` es «realista estilizado» (escaneos sin ruido de foto) y `ESTILO=B` es «anime con buenos gráficos» (mapas pintados, sombra de dos tonos). Mismas piezas, cámara y luz.
```
python -B texturas_estilo.py                                              # mapas de A y de B (solo_b: solo los pintados)
ESTILO=B blender -b --factory-startup --python rincon.py -- rincon mesa mostrador cara px=1600 s=80
ESTILO=B blender -b --factory-startup --python rincon.py -- blend && blender -b salida/rincon/rincon_B.blend --python medir.py -- --rincon
python -B hoja_estilos.py                                                 # láminas lado a lado
```
`estilos.py` tiene los materiales y la sombra de los personajes (la de `AnimeToon.shader`, imitada en EEVEE). `piezas.py` engrosa y redondea las piezas en B.

## Tres armaduras en los dos estilos (votación, 2026-12-27)
Placas (Caballero), Cuero (Halcón) y Tela (Custodia): la forma, la piel y el pelo son los del juego; cambian solo los materiales. Lee los kits de `E:/GremioAventureros/herramientas/blender/salida/Armaduras`.
```
blender -b --factory-startup --python armaduras.py -- placas hornear      # una vez por kit: segundo UV «Desgaste» y mapa de cantos y huecos
python -B costuras.py salida/armaduras/m_*.npz                            # costuras, filete grabado y cercanía al borde
blender -b --factory-startup --python armaduras.py -- placas A px=1410 s=32   # placas|cuero|tela, hoy|A|B|C
python -B hoja_armaduras.py                                               # láminas en docs/galeria/gremio_nuevo
```
Lo aprendido, para pasar a la Bitácora de `kit-armaduras` si el autor aprueba:
- **Costura y filete por distancia al borde de cada parte** (`costuras.py`): sale solo en cualquier pieza, sin dibujar nada a mano. Tiras más angostas que ~14 mm no llevan pespunte; el filete, solo en el contorno mayor de placas de más de 0,42 m de perímetro (sin ese filtro aparecían rectángulos sueltos en las escarcelas).
- El filete en acero va **pintado, sin relieve**: con relieve a 2K por pieza se veía punteado, como soldadura.
- Desgaste de cantos: normal redondeada contra normal real (Bevel de Cycles) horneada; la oclusión sola manchaba todo el acero.
- Brillo de tela (sheen) 0,06: con 0,35 la tela oscura queda con vetas grises, como polvo.
- Pliegues de tela en B: relieve de 0,045; con 0,10 la sombra de dos tonos sale dentada.
- **C, la mezcla**: los materiales de A más el brillo dibujado de B, bordes iluminados y sombra lila, sumados por emisión (`realistic(m, blend=True)`).
- Correr los renders de C de a un kit: tres a la vez tiraron el driver AMD al compilar (`atio6axx.dll`).
- El oro con metálico 0,72 (en 1 se veía marrón a la sombra).

## Archivos
- `distribucion.py`: planta, módulos de pared y lugar de cada mueble. Lo leen el boceto, la escena y el medidor.
- `piezas.py`: constructor de mallas (madera con aristas gastadas, piedra, torno, tela, letras) y materiales.
- `muebles.py`, `edificio.py`: las piezas. `escena.py`, `oficina.py`: las arman. `figuras.py`: gente para escala.

## Convenciones
- Metros. X e Y de Blender son X y Z del juego. Frente hacia −Y; pivote en el medio de la base; las piezas de pared, en la cara interior.
- Paredes en módulos de 1, 2, 3, 4 y 5 m sobre la grilla de `GuildPlan`: `liso`, `ventana`, `puerta`, `porton`, `entrada`, `hogar`, `tablon`, con `PieDerecho` en cada unión.
- Desgaste y variación de tono van en el color de vértice `Tono` (el shader del juego tendría que multiplicarlo; URP Lit no lo hace).
- `medir.py` compara con un plano de paso de 0,6, 0,9 y 1,2 m de ancho y 1,85 m de alto.

## Texturas
2K, CC0, de Poly Haven, ya presentes en el juego (origen en `Juego/Assets/Terceros/LEEME.md`): `rough_wood`, `plastered_wall`, `large_floor_tiles_02`, `dirt_floor`, `brown_leather`, `rough_linen`, `hessian_230`, `dark_rock`; y los aceros del kit de armaduras. No se bajó nada nuevo. Cielo de los renders: `cobblestone_parish_road` (CC0, ya bajado).
Hechas para esta muestra con `texturas.py` (trabajo propio): escudo, estandarte, alfombra, avisos y mapa. Los carteles en relieve usan la letra Georgia de Windows: antes de meterlos al juego hay que cambiarla por una de licencia libre (por ejemplo la TeX Gyre Pagella que ya está en el proyecto).

## Referencias miradas
- Barley Hall, York (salón medieval reconstruido: mesas en caballete, telas en la pared, entramado): https://commons.wikimedia.org/w/index.php?search=Barley+Hall+great+hall&title=Special:MediaSearch&type=image
- Cómo se sostiene un techo de pendolón y de jabalcones: https://en.wikipedia.org/wiki/Timber_roof_truss · https://en.wikipedia.org/wiki/Hammerbeam_roof
- «Faraway Tavern», Nikita Sineiko (taberna estilizada en Blender): https://nikitasineiko.artstation.com/projects/1NKqK2
- «Designing a Medieval-Looking Inn», 80.lv: https://80.lv/articles/designing-a-medieval-looking-inn-with-maya-zbrush-unreal-engine-5
- «Fantasy Tavern», Sean Webber: https://gamesartist.co.uk/fantasy-tavern/
La búsqueda de arte oficial de gremios isekai no dio láminas utilizables; el esquema mostrador + tablón por rangos + mesas sale del diseño del juego.

Tienda del mostrador: `SURTIDO` (0 a 1) da cuánto hay en los estantes; `render.py -- filas gente` muestra cada cliente enfrente de quien lo atiende (vista recta, sin perspectiva) y `-- puesto`, los estantes de cerca. `menu_tienda.py` dibuja el boceto del menú.

Cuarto del almacén: `MODO=vacio|lleno SURTIDO=0..1 ESTILO=A blender -b --factory-startup --python almacen.py` arma `salida/almacen_<MODO>.blend`; `-- ver` lo dibuja; `medir.py -- --rincon` lo mide (los maniquíes no entran en la medición).

Sala del Jefe: `SALA=1|2|3 ESTILO=A blender -b --factory-startup --python sala.py` arma `salida/sala<n>.blend`; `-- ver [gente]` la dibuja; `medir.py -- --rincon` la mide. `plano_mejoras.py` dibuja el plano sin habitación y los tamaños del almacén.

Sala de clase: `ESTILO=A blender -b --factory-startup --python clase.py` arma `salida/clase.blend` con la caja de `sala.py`; `-- ver [gente]` la dibuja; `medir.py -- --rincon` la mide.

Almacén de nivel 2 y 3: `ALMACEN=2|3` con `almacen.py`.

Tres gráficos: `CALIDAD=alta|media|baja` cambia `piezas.py` sin tocar la forma (`TOL`). `texturas_calidad.py` hace los mapas livianos. `bash calidad_todo.sh` arma todas las piezas en los tres, las compara (`calidades.py`) y las exporta a `salida/entrega/` (`entregar.py`). `hoja_calidad.py` hace las láminas.

Al juego: `blender -b --factory-startup --python edificio_unity.py -- alta|media|baja` (después de `calidad_todo.sh`) junta las cuatro habitaciones y escribe `Juego/Assets/Resources/GremioNuevo/`, que lee `GuildBuilding.cs`. Corta la mitad de afuera de las paredes compartidas y separa las hojas de la puerta de entrada.
