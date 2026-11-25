# Creadores de personaje de otros juegos: qué se puede sumar al nuestro

Investigación del 2026-11-25, a pedido del autor («busca algún creador de personaje tipo Aion 2… o Black Desert… decime una lista de todo lo que encontraste que se puede agregar o mejorar antes de hacer algo»). **Nada de esto está aprobado ni construido.** Las fuentes son guías y wikis en la web; no se miraron videos ni se descargó nada. Los datos marcados con [1] salen de una sola fuente.

## Lo que ya tenemos (leído en el código)

- `GuildBootstrap.Creator.cs`: pestañas Cuerpo (General, Torso, Brazos, Piernas, Piel) y Cara (Forma, Ojos, Cejas, Nariz, Boca, Orejas, Peinado, Barba). Barras de 0 a 100, listas con flechas y muestras de color; color libre solo en el pelo (`ColorPicker`). Arriba de todo, la barra Madurez y los botones de tipo de ojos (`CreatorPresets.cs`). Abajo: nombre, sexo, Aleatorio, Restablecer, Volver y Crear. La vista previa se gira arrastrando y se acerca sola a la cara en la pestaña Cara.
- `HumanBody.Apply`: todas las barras cambian algo (claves de forma o escala de huesos) **menos dos**: **Estilo de cejas** (`brow_style`) y **Barba** (`beard_style`), que se guardan pero no se ven. Los adornos sí funcionan (el comentario de `Apply` que dice lo contrario está viejo).
- Las pecas existen en el shader (`_Freckles`), pero salen **al azar** de los colores elegidos (3 de cada 10 caras); el jugador no las elige.
- Pelo: cuatro largos por zona (flequillo, lados, atrás, mechones) que escalan las cadenas de huesos. `HairSpring.ClassifyZone` decide la zona de cada cadena con la posición de su raíz, así que **ya sabe dónde está cada mechón**: separar izquierda y derecha es barato.
- El modelo VRoid trae claves que no usamos: colmillos (`Fcl_HA_Fung1..3`, arriba o abajo), dientes cortos, guiño de un ojo (`Fcl_EYE_Joy_L` / `_R`), ocultar iris o brillo del ojo, y las expresiones (enojo, alegría, tristeza, sorpresa). El iris y el brillo del ojo son mallas aparte (`EyeIris_00`, `EyeHighlight_00`).

## Qué tienen los otros (resumen)

| Juego | Lo que más vale copiar |
|---|---|
| **Aion 2** | Más de 200 barras. Botón de **asimetría** que separa cada lado (sirve para un ojo de cada color). Formas de pupila (corazón, estrella, runas), color del borde del iris, brillo del ojo, color del blanco del ojo. Cuadros de **dos ejes** que mueven dos rasgos a la vez. Comisuras de los labios que cambian la cara en reposo. Tatuajes por zona (cara, torso, espalda, cada brazo y pierna) con color, posición, tamaño, giro y espejo. Cicatrices con tipo, posición, tamaño, giro y profundidad. Pintura de guerra. Pelo de dos tonos (zona, contraste, brillo). Vista previa con la armadura completa, luces de colores y un botón para ocultar la interfaz. 8 ranuras propias y tienda oficial donde otros publican caras. Queja de los jugadores: la luz del creador no es la del juego y los colores cambian afuera. |
| **Black Desert** | Se toca **directo sobre el cuerpo**: clic en la parte y se mueve, gira o agranda. Pelo con largo 1 (adelante), 2 (lados) y 3 (arriba), y fuerza y nivel del rizo. Colores del pelo: base, puntas, interior, brillo y mechas. Cada ojo por separado. Pestañas y delineado con forma, largo y color. Arrugas para la edad. **Expresión de reposo** elegida. Editor de **poses propias** que el personaje hace solo cuando está quieto en el juego. Fondos de clima y hora del día. **Deshacer, rehacer e historial por parte**; guardado temporal de 10 entradas; guardar y cargar archivo; «Álbum de belleza» con galería y creadores populares; voz con tono más grave o agudo. |
| **Lost Ark** | Interruptor de **simetría de los ojos** (juntos o cada uno) [1]. Pelo de dos colores con contraste, forma del patrón y **largo de cada color** [1]. Hasta 15 formas de pupila y tamaño de pupila. Tatuajes en cuatro tipos (dibujo, avatar, tatuaje, calcomanía) con color, tamaño, lugar y espejo. 25 caras de partida y 5 ranuras. |
| **Dragon's Dogma 2** | El creador salió **gratis y aparte antes del juego**, con ranuras que se pasaban al juego. Altura de 160 a 215 cm. Grosor de pantorrilla, ángulo de las extremidades, **postura**. El peso cambia el juego: más carga y menos vigor. Casi todo se cambia después con un ítem, salvo la raza. Unas 80 caras escaneadas de base [1]. |
| **Monster Hunter Wilds** | **Código de diseño de 12 caracteres** que se copia y se pega; la gente los comparte en foros. Tres capas de maquillaje o pintura. Tatuajes y cicatrices que se mueven en X e Y y se giran en cualquier punto de la cara. |
| **Blue Protocol: Star Resonance** | «Ojo impar» (dos colores) [1]. Pelo de dos tonos con degradé. **Código para compartir e importar**, con aviso claro de lo que no se pasa (ítems pagos que no se tienen, otro tipo de cuerpo); también desde una imagen QR [1]. |
| **Tower of Fantasy** | Color del pelo por sección (arriba, atrás, sombra). Código de ID para importar (solo el mismo sexo). Sala de galería en el juego. |
| **Throne and Liberty** | Subir una **foto** y que se arme una cara parecida, que después se retoca [1]. |
| **inZOI** | Moldeado arrastrando sobre el modelo más barras; modos Básico y Detallado; **espejo** de la cara. Pelo con 5 colores (base, secundario, 3 mechas) y una barra de proporción. Filtro de peinados por largo y por «recogido». Los peinados se cambian solos a una versión que entra bajo el sombrero. Maquillaje con color, intensidad y brillo por capa. Lunares, pecas, cicatrices, curitas, ojeras, hoyuelo del mentón. Estudio con poses, expresiones y fondos. Galería en línea. |
| **VRoid Studio** | Pelo por grupos con puntos de control por mechón; grosor, densidad y rizo. Es la herramienta de origen de nuestros peinados: sirve para hacer peinados nuevos, no como control del creador. |

## Lista de mejoras posibles

Tamaño: **chico** = un rato, sin Blender ni texturas nuevas. **Mediano** = un encargo, con algo de shader o de Blender. **Grande** = varios encargos o contenido nuevo (texturas, mallas). «Choca» se refiere a `DECISIONES.md`.

### A. Pelo

| # | Mejora | Lo tiene | Cómo en el nuestro | Choca | Tamaño |
|---|---|---|---|---|---|
| A1 | **Lados de distinto largo** (más largo a la derecha) | Ninguno lo trae claro; sería algo propio | `ClassifyZone` separa «lados» en izquierdo y derecho según de qué lado de la cara está la raíz; una barra nueva «Lado más largo: izquierdo ↔ derecho» que suma a un lado y resta al otro sobre la barra de lados actual | No | Chico |
| A2 | **Flequillo de lado** (más largo de un lado, cubre un ojo) | Aion 2 (asimetría), BDO (arrastrar mechones) | Lo mismo que A1 para el flequillo: las cadenas del flequillo se escalan más de un lado que del otro, en degradé de un lado al otro | No | Chico |
| A3 | **Espejar el peinado** (la raya y la caída del otro lado) | Común en los MMO | Escala −1 en X del pelo, arreglando la cara de los triángulos y la física (que usa posiciones del mundo) | No | Chico a mediano |
| A4 | Rizo u ondas (fuerza y nivel) | BDO | Curvar cada cadena de huesos girando un poco cada articulación; con mechones planos (tarjetas) puede verse raro de cerca | No | Mediano |
| A5 | Volumen (pelo más inflado o pegado) | BDO (largo «arriba»), inZOI | Escalar hacia afuera las raíces de las cadenas desde el centro de la cabeza | No | Chico |
| A6 | Brillo del pelo | Aion 2, Lost Ark, BDO | El shader ya tiene `_ShineStrength`; una barra en el creador | No | Chico |
| A7 | Dos colores, puntas, interior, mechas, degradé | Aion 2, BDO, Lost Ark, Blue Protocol, inZOI | **Lo está haciendo otro chat**; no se tocó acá | Ya decidido como pendiente (2026-11-25) | — |
| A8 | Filtro de peinados por largo y «recogido», con miniaturas | inZOI | Solo interfaz; las miniaturas se pueden renderizar en Unity al arrancar | No | Mediano |

### B. Ojos y cara

| # | Mejora | Lo tiene | Cómo en el nuestro | Choca | Tamaño |
|---|---|---|---|---|---|
| B1 | **Un ojo de cada color** (heterocromía) | Aion 2, BDO, Lost Ark, Blue Protocol | Los dos iris comparten malla: el shader elige el color según de qué lado está el vértice (el mismo truco de las medias por pierna); un interruptor «Ojos iguales / cada uno» | No | Chico |
| B2 | Formas de pupila (corazón, estrella, rendija de bestia, runa) y tamaño de pupila | Aion 2, Lost Ark | Dibujarlas en el shader del iris (formas simples por fórmula, sin textura) o texturas nuevas | No; las rendijas sirven a futuras razas | Mediano |
| B3 | Color del borde del iris y del brillo; ocultar el brillo (mirada vacía) | Aion 2 | Shader del iris; VRoid ya trae `Fcl_EYE_Highlight_Hide` | No | Chico |
| B4 | Color del blanco del ojo (para demonios, no muertos) | Aion 2 | Shader; tiene sentido cuando haya razas | Razas: decididas para más adelante | Chico |
| B5 | **Colmillos** (uno o dos, arriba o abajo) | Común en anime | Claves de VRoid que ya están (`Fcl_HA_Fung1..3`, siempre de los dos lados). **Probado el 2026-11-25: con la boca cerrada no se ven**; van con las expresiones (E2) | No | Chico |
| B6 | Pestañas (largo, espesor) y delineado | BDO, Lost Ark | Clave de forma nueva sobre `FaceEyelash` en Blender; el delineado, en el shader de la cara | No | Mediano |
| B7 | Orejas puntiagudas | Aion 2 | Clave nueva en Blender (`Ears_Pointy`) | Razas: van para más adelante; puede quedar lista | Mediano |
| B8 | **Comisuras de la boca** (sonrisa o seriedad en reposo) | Aion 2 | Clave nueva (`Mouth_Corners_Up/Down`) o una parte de `Fcl_MTH_Joy` | No | Chico a mediano |
| B9 | Cejas: que «Estilo de cejas» funcione; grosor; color aparte del pelo | Todos | Texturas de ceja en el shader de la cara (hoy la barra no hace nada) | No | Mediano |
| B10 | Barba: que «Barba» funcione | Todos | Mallas de barba en Blender o pintadas en la cara | No (decidido 2026-11-17) | Grande |
| B11 | Asimetría general (un ojo un poco más alto, cicatriz que tira del párpado) | Aion 2 | Claves por lado: duplicaría muchas claves | No | Grande, poco valor |

### C. Maquillaje, marcas, piel

| # | Mejora | Lo tiene | Cómo en el nuestro | Choca | Tamaño |
|---|---|---|---|---|---|
| C1 | **Pecas elegidas** (sí o no, cantidad) | Aion 2, inZOI | El shader ya las tiene: pasar de azar a barra | No; los NPC siguen al azar por semilla | Chico |
| C2 | **Rubor de anime** (mejillas rosadas) y lunar o marca de belleza con posición | Aion 2, inZOI | Shader de la cara: una mancha suave y un punto movible | No | Chico |
| C3 | Labial, sombra de ojos, delineado con color e intensidad | Aion 2, BDO, inZOI | Shader de la cara con zonas pintadas en el UV de VRoid | No | Mediano |
| C4 | **Cicatrices y tatuajes** con lugar, tamaño, giro, color y espejo, en cara y cuerpo | Aion 2, MH Wilds, Lost Ark | Capas de calcomanía en el shader de piel (2 o 3 ranuras); las figuras, CC0 descargadas (el autor aprueba cada descarga) o dibujadas por fórmula | No; encaja con «identidad fuerte» y con los carteles de «se busca», que muestran la cara | Grande |
| C5 | Pintura de guerra (base y acento, metal, brillo) | Aion 2 | Sobre C4 | No | Mediano, después de C4 |
| C6 | Arrugas para la edad, unidas a Madurez | BDO | Textura o normal suave en la cara, con un tope; la barra Madurez puede moverla | No; es lo que pidió la decisión de Madurez | Mediano |
| C7 | Brillo de la piel; marcas de sol | Aion 2, BDO | Shader | No | Chico (brillo) / Mediano (marcas) |
| C8 | Color de piel libre (además de las 8 muestras) | Aion 2, Lost Ark | Reusar `ColorPicker`, como el pelo | No: el selector se aprobó para el creador | Chico |
| C9 | Músculo, venas | Aion 2, BDO | — | **Sí**: «el músculo no se elige, se gana entrenando» (2026-11-17 y 11-20) | No hacer |

### D. Cuerpo

| # | Mejora | Lo tiene | Cómo en el nuestro | Choca | Tamaño |
|---|---|---|---|---|---|
| D1 | Rango de altura más amplio (hoy de 0,92 a 1,06) | DD2 (160 a 215 cm) | Cambiar dos constantes; revisar que las armaduras y las animaciones sigan bien en los extremos | No | Chico, pero hay que probar |
| D2 | Manos y pies, largo del torso, pantorrillas, altura de la cintura | Aion 2, DD2 | Escala de huesos (manos, pies, columna) o claves nuevas | No | Chico (huesos) / Mediano (claves) |
| D3 | Postura (erguida o encorvada) | DD2 | Un giro de columna en el reposo; choca un poco con los clips | No | Mediano |
| D4 | Tocar directo sobre el cuerpo (clic en la parte para abrir sus barras) | BDO, inZOI | Rayo desde el ratón a los huesos: abre la sub-rama de esa zona | No | Mediano |

### E. Vista previa

| # | Mejora | Lo tiene | Cómo en el nuestro | Choca | Tamaño |
|---|---|---|---|---|---|
| E1 | **Botones de cámara: frente, perfil, espalda; rueda para acercar; ocultar la interfaz** | Aion 2, BDO | Solo cámara e interfaz (hoy solo se gira arrastrando y se acerca según la pestaña) | No | Chico |
| E2 | **Expresiones de prueba** (alegría, enojo, tristeza, sorpresa, guiño) | BDO, inZOI | Claves `Fcl_*` que ya trae VRoid | No; los gestos con cara van después (2026-11-24), esto solo los muestra | Chico |
| E3 | **Expresión de reposo** elegida (la cara de siempre en el juego) | BDO | Se guarda en el aspecto y la aplica el cuerpo | Encaja con el menú de Expresividad (2026-11-24) | Chico |
| E4 | Reposos y poses de prueba (los clips de Expresividad) | BDO, inZOI | Reusar los clips de reposo cuando estén en Unity | No | Chico cuando estén los clips |
| E5 | **Luces de prueba**: interior del gremio, día, noche, antorcha | BDO (clima), Aion 2 | Varias luces en el escenario del creador, copiando las del juego (la queja de Aion 2 es justo que no coinciden) | No | Mediano |
| E6 | Probar ropa: ropa interior, uniforme escolar, una armadura | Aion 2, BDO | `SetOutfit` y las piezas del kit; el uniforme lo está haciendo otro chat | No | Chico cuando esté el uniforme |
| E7 | Captura de pantalla del personaje | BDO | Render de la cámara del creador a un PNG | No | Chico |

### F. Guardar, compartir, deshacer

| # | Mejora | Lo tiene | Cómo en el nuestro | Choca | Tamaño |
|---|---|---|---|---|---|
| F1 | **Deshacer y rehacer** | BDO | Pila de copias de `Values` de `CharacterLook`; Ctrl+Z | No | Chico |
| F2 | Restablecer por sub-rama y Aleatorio por sub-rama, con candados por barra | inZOI, BDO | Solo interfaz | No | Chico |
| F3 | **Código para compartir**: el personaje como texto que se copia y se pega | MH Wilds, Blue Protocol, Tower of Fantasy | Un personaje ya es una lista de números: se empaqueta en texto corto y se lee de vuelta. Ideal para que el streamer pase su cara a la comunidad | No | Chico |
| F4 | Ranuras guardadas y archivo para exportar e importar | BDO, DD2, Aion 2 | Archivos en la carpeta de guardado | No | Chico |
| F5 | Caras y cuerpos de partida (preajustes enteros) | Todos | Tablas en `CreatorPresets`, como Madurez | No | Chico (código) + trabajo de diseño |
| F6 | Cuadros de dos ejes (dos barras en un solo cuadro) | Aion 2 | Reusar el cuadro de `ColorPicker` | No | Chico |
| F7 | Galería en línea | BDO, Aion 2, inZOI | Necesita servidor | **Sí** por ahora: el modo en línea va después de la pre-beta | No hacer ahora |
| F8 | Creador gratis aparte, antes de que salga el juego | DD2 | Un ejecutable que solo abre el creador y guarda el código F3 | No, pero es decisión de venta | Mediano |
| F9 | Cara desde una foto | Throne and Liberty | — | No, pero es grande y poco fiable con anime | No hacer |
| F10 | Cambiar el aspecto después, en el juego (salón de belleza) | BDO, Aion 2, DD2 | Abrir el creador sin reiniciar la partida | Encaja con «cosméticos comprables en el juego» (2026-11-17) | Mediano |

## Orden recomendado

1. **Lo que pidió el autor y lo más barato** (chico, solo código, sin Blender): A1 lados de distinto largo, A2 flequillo de lado, B5 colmillos, B1 un ojo de cada color, C1 pecas elegidas, A6 brillo del pelo, C8 color de piel libre.
2. **Vista previa y comodidad**: E1 cámara, E2 y E3 expresiones, F1 deshacer, F2 restablecer y aleatorio por sub-rama.
3. **Compartir**: F3 código para compartir y F4 ranuras. Es lo que más sirve a un juego para streamers.
4. **Cara pintada en el shader**: C2 rubor y lunar, B3 iris y brillo, B9 cejas, C3 maquillaje, B2 pupilas.
5. **Lo grande**: C4 cicatrices y tatuajes, E5 luces, D2 y B6–B8 claves nuevas en Blender, A3 espejar, A4 rizo, B10 barbas.
6. **No hacer o esperar**: C9 músculo (choca), F7 galería (en línea), F9 foto, B11 asimetría general.

## Referencias (sin descargar)

- Aion 2, lista de barras y guardado: https://allthings.how/aion-2-character-customization-guide-every-face-hair-and-body-slider/
- Aion 2, consejos de una creadora y la queja de la luz: https://www.invenglobal.com/articles/22020/taste-over-rules-meet-hyanga-the-customizer-an-aion-2-character-creation-expert
- Aion 2, preajustes y guías (no leídas): https://mobalytics.gg/gamebase/guides/aion-2-character-presets · https://www.exitlag.com/blog/aion-2-character-creation/ · https://gamerblurb.com/guides/aion-2-character-creation-presets-guide
- Black Desert, wiki oficial del salón de belleza (la fuente más completa): https://www.naeu.playblackdesert.com/en-US/Wiki?wikiNo=5
- Black Desert, recorrido del creador: https://www.blackdesertfoundry.com/creating-a-character/
- Black Desert, álbum de belleza (no leídas): https://garmoth.com/guides/post/garmoth-beauty-album · https://mein-mmo.de/en/black-desert-online-schoenheitsalbum,93813 · https://www.gamepressure.com/blackdesert/character-creation/z18711
- Lost Ark, pelo de dos colores, simetría de ojos, tatuajes: https://lostark.wiki.fextralife.com/Character+Creation
- Blue Protocol: Star Resonance, ojo impar y códigos: https://www.dtgre.com/2025/10/blue-protocol-star-resonance-character-customization-guide-codes-cosmetics.html
- Blue Protocol, video con pelo en degradé y ojos de dos colores: https://www.siliconera.com/?p=792015
- Dragon's Dogma 2, barras y ranuras: https://www.gamepressure.com/dragons-dogma-2/character-creator/zc112ce
- Dragon's Dogma 2, caras escaneadas (página cortada): https://gamesradar.com/why-is-dragons-dogma-2s-character-creator-so-good-its-director-says-the-rpgs-team-scanned-nearly-80-faces-for-base-head-variations-for-starters
- Monster Hunter Wilds, códigos de diseño (página cortada): https://gamesradar.com/games/monster-hunter/monster-hunter-wilds-character-design-codes-creation
- Tower of Fantasy, códigos: https://www.pcgamesn.com/tower-of-fantasy/character-codes-best · guía: https://www.gamepressure.com/tower-of-fantasy/character-creation-and-customization/ze1019c
- Throne and Liberty, cara desde foto: https://mein-mmo.de/en/the-new-mmorpg-throne-and-liberty-lets-you-upload-a-photo-automatically-creating-your-character-from-it,960851
- inZOI, reseña del creador: https://simscommunity.info/2025/04/01/inzoi-create-a-zoi-review/ · consejos: https://www.pcgamer.com/games/life-sim/inzoi-character-studio-tips
- VRoid Studio, tutorial de peinados (lista de video): https://classcentral.com/course/youtube-vroid-studio-how-to-create-new-hairstyle-full-tutorial-100-step-by-step-208016
- Faltan videos de YouTube de cada creador: no se buscaron. Si el autor quiere mirarlos, se buscan «Aion 2 character creation full» y «Black Desert character creation guide».
