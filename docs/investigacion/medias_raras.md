# Medias raras de anime: catálogo para elegir (2026-11-25)

Búsqueda solo de lectura, sin descargas. El autor elige cuáles construir, y antes de hacerlo se muestra el enfoque de cada una.

**Marcas**
- **S**: se pinta solo con el shader de la piel (patrón, color, opacidad o máscara alfa).
- **M**: necesita malla extra.
- **S/M**: sale con shader, y una malla chica opcional la mejora.

**Ejemplos**
- **(canon)**: confirmado en la wiki del personaje.
- **(fan art)**: sale de las etiquetas de Danbooru. Muestra el tipo en el estilo de esa serie, pero no prueba que sea el diseño oficial.
- **Moda**: tiendas reales. Sirven para ver el patrón, pero no prueban que aparezca en anime.

**Fuente para seguir buscando**: la taxonomía de medias de Danbooru, https://danbooru.donmai.us/wiki_pages/tag_group:legwear

**Ya está construido** (catálogo de 16 tipos): otra media en cada pierna, red fina y ancha, encaje, ligas, moño, rayas y pantimedias. Por eso los tipos 1 a 3 ya salen con `SetStocking(izquierda, derecha)`.

| # | Nombre | Origen | Tipo | Cómo es |
|---|---|---|---|---|
| 1 | Media única | Ishtar, Fate/GO (canon) | S | Una sola media negra en una pierna y la otra desnuda. **Ya se puede** con `StockingLook.None` en la otra pierna. |
| 2 | Largos dispares | Ceobe, Arknights (fan art) | S | Media al muslo en una pierna y a la rodilla en la otra, del mismo color. **Ya se puede.** |
| 3 | Panty de una pierna | Iono, Pokémon SV (fan art) | S | Pantimedia que cubre una sola pierna. Hoy las pantimedias van siempre en las dos; haría falta permitirlo. |
| 4 | Vendas y media | Megumin, Konosuba (canon) | S/M | Media negra en una pierna; la otra, vendada hasta la rodilla con vendas beige en diagonal. La malla serían los cabos sueltos. |
| 5 | Media rota | Zenless Zone Zero, Nikke (fan art) | S | Agujeros irregulares que dejan ver la piel, con carreras verticales que salen de ellos. |
| 6 | Costura trasera | Mari, Blue Archive (fan art) | S | Línea fina oscura por detrás, del talón al borde. Variantes por delante o por el costado. |
| 7 | Costura con lazo | Moda (Leg Avenue «Butterfly Backseam») | S/M | Costura trasera que termina arriba en un lazo. El lazo ya existe (el del moño). |
| 8 | Degradé | Firefly y Kafka, Honkai Star Rail (fan art) | S | El color cambia a lo largo de la pierna: oscuro en el pie, claro o de otro tono en el muslo. |
| 9 | Bicolor partida | Pokémon Legends Z-A (fan art) | S | Dos colores partidos en vertical (frente y espalda) o arriba y abajo. |
| 10 | Cordón cruzado | Infinity Nikki (fan art) | S/M | Cordones en X por delante o por detrás del muslo. Pintado con shader; en 3D, con malla. |
| 11 | Falso cordón con corazones | Moda (Hot Topic), estilo jirai-kei | S | Malla blanca con un cordón cruzado impreso al frente y corazones en la línea central. |
| 12 | Corazones sueltos | Moda jirai-kei (Target, «All My Love») | S | Nylon negro semitransparente con corazones rojos chicos repartidos. |
| 13 | Damasco de murciélagos | Moda gótica (VampireFreaks) | S | Damasco gótico con murciélagos, negro sobre gris o violeta. |
| 14 | Banda alas de murciélago | Remilia y Flandre (Touhou), Rem (Re:Zero) (fan art) | M | El borde de arriba tiene forma de alas de murciélago. Para vampiras y demonias. Con shader solo sale recortando el borde por alfa. |
| 15 | Banda con cuernos u orejas | Hoshino Ruby, Oshi no Ko (fan art) | M | Cuernos de demonio, orejas de gato o de conejo que salen del borde de arriba. |
| 16 | Tatuaje impreso | Medias tatuaje de JoJo (moda de Tokio) | S | Media transparente con dibujos de tatuaje por toda la pierna (flores, koi, ilustración). |
| 17 | Símbolos o runas | Poem by Rabbit (zodiaco) | S | Columna de símbolos repetidos subiendo por la pierna. En fantasía serían runas o sellos. |
| 18 | Liguero falso pintado | Moda (Simons, «garter thigh-high style tights») | S | Pantimedia con la banda y las tiras del liguero pintadas, sin piezas reales. |
| 19 | Banda guarda-carreras | Asuna y Karin, Blue Archive (fan art) | S | Pantimedia con una franja más oscura arriba del muslo. |
| 20 | Rombos argyle | Homura, Madoka Magica (canon; en ella son botas) | S | Rombos con líneas diagonales finas por toda la pierna, gris o violeta. |
| 21 | Arlequín a cuadros | Moda (ToBeInStyle «Harlequin Checkered») | S | Rombos o cuadros grandes blanco y negro, a veces con liguero falso. |
| 22 | Leopardo con estrellas | Moda (Lilyvow), estilo kawaii | S | Manchas de leopardo con estrellas rojas y borde de encaje (el encaje ya existe). |
| 23 | Arnés de anillas | Sakamata Chloe (hololive), Anastasya (Genshin) (fan art) | M | La media cuelga de una anilla metálica unida a una correa o al liguero. |
| 24 | Ribete de pelo | Mash Kyrielight «Dangerous Beast» (Fate/GO), Arknights (fan art) | M | Borde de arriba con pelo esponjoso, blanco o del color del personaje. |
| 25 | Volantes arriba | Madoka Magica, Hatsune Miku (fan art) | M | Volante fruncido de tela en el borde (no es encaje plano). |
| 26 | Cascabel en banda | Sparkle (Honkai Star Rail), Shizuko (Blue Archive) (fan art) | M | Cascabel dorado que cuelga del borde o del lazo. Es una malla chica. |
| 27 | Estribo o sin dedos | Wuthering Waves (fan art) | S | Cubre el pie pero deja al aire los dedos y el talón, con una tira bajo la planta. La variante nupcial lleva además un anillo en el segundo dedo (M). |
| 28 | Media armada | Rapunzel (Nikke), FFXIV (fan art) | M | Media al muslo con placas de armadura en la rodilla, la espinilla y el muslo. |
| 29 | Calentadores sobre media | Silver Wolf, Daiwa Scarlet (fan art) | M | Calentadores gruesos del tobillo a la rodilla, encima de una media al muslo. |
| 30 | Cinta en espiral | Columbina, Patchouli (fan art) | S/M | Cinta que sube enrollada por la pierna, estilo bailarina. |
| 31 | Correa de muslo | Kafka, Honkai Star Rail (canon, pierna derecha) | M | Correa de cuero con hebilla sobre la media, en una sola pierna. |
| 32 | Brazalete de muslo | Nilou, Genshin (fan art) | M | Banda de metal dorado alrededor del muslo. |
| 33 | Vendaje impreso | Moda (Hot Topic), estilo yami-kawaii | S | Media transparente con un dibujo de vendas. |
| 34 | Panel transparente o látex | Danbooru «see-through legwear» | S | Media opaca con una franja transparente, o media de látex con mucho brillo. |

## Botas que parecen medias (para el chat de calzado)
- **Homura (Madoka, canon)**: botas de tacón con rombos argyle que cubren toda la pierna.
- **Acheron (Honkai Star Rail, canon)**: bota al muslo en la pierna derecha y bota a la rodilla en la izquierda.
- **Kafka (Honkai Star Rail, canon)**: bota al muslo en la derecha y botín en la izquierda, sobre pantimedia violeta.
- **Grebas pegadas a la pierna**: botas armadas (ver https://danbooru.donmai.us/wiki_pages/armored_legwear).

## Lo que no se comprobó
- **Genshin**: no se pudo verificar el diseño oficial de Fischl, Keqing ni Raiden, porque fandom.com dio error 402. Raiden lleva medias negras simples al muslo.
- **Medias con ventanas recortadas**: no apareció una fuente clara, así que quedaron fuera de la lista.
- **Hoja dibujada**: el widget `medias_raras_anime_catalogo` del chat «Medias por pierna» muestra los 34 tipos en dos piernas.
