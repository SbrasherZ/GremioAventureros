# Referencias: cabezas de hacha, alabarda, martillo y maza

Borrador (2026-12-09) para rehacer en código las cabezas de `WeaponModel.Families.cs`, que en `docs/galeria/armas/unity/tipos.jpg` se ven como cajas y cuñas de un solo color al lado de las hojas y escudos hechos en Blender.

## Hacha (barbada, danesa, doble)
- Partes: ojo (el agujero del mango), mejillas (las caras planas), filo, bisel, punta alta (toe), talón (heel), barba (la parte del filo que baja más que el cuerpo) y nuca o martillo (poll) detrás del ojo.
- Barbada (skeggøx): solo baja el talón, deja lugar a la mano detrás de la hoja. Danesa: abren la punta alta y el talón, filo largo (20-30 cm) sobre una hoja fina y liviana.
- El ojo se refuerza con orejas o lengüetas arriba y abajo del mango; la hoja se adelgaza del ojo al filo y el bisel es una franja distinta, más clara.
- Fuentes: [Bearded axe](https://en.wikipedia.org/wiki/Bearded_axe), [Dane axe](https://en.wikipedia.org/wiki/Dane_axe), [partes del hacha (USDA)](https://fs.usda.gov/t-d/pubs/pdfpubs/pdf18232812P/Part04_Anatomy.pdf), [Parts of an Axe](https://www.awesomeaxes.com/parts-of-an-axe), [Dane axe, rasgos](https://www.awesomeaxes.com/what-is-a-dane-axe/).

## Alabarda
- Hoja de hacha, pica arriba para estocar y un pico o gancho (fluke) detrás, opuesto a la hoja.
- Cubo (socket) integrado a la hoja desde el siglo XV; **lengüetas** (langets): tiras de acero que bajan por el asta, remachadas, para que no corten la cabeza. A veces un anillo (Zwinge) bajo el cubo, donde iban las borlas.
- Fuentes: [Halberd](https://en.wikipedia.org/wiki/Halberd), [Met Museum, alabarda](https://www.metmuseum.org/art/collection/search/25898), [ASAC 1998, la alabarda](https://americansocietyofarmscollectors.org/wp-content/uploads/2019/06/1998-B79-The-Halberd-and-Other-Polearms-of-the-La.pdf), [forjar una alabarda](https://www.iforgeiron.com/topic/77735-forging-a-halberd/).

## Martillo de guerra, martillo de Lucerna y maza de pestañas
- Martillo: cara de golpe plana o con dientes por un lado, pico curvo por el otro; el de Lucerna (asta de 2 m) suma pica arriba y lengüetas metálicas en el asta.
- Maza: de bola o facetas pasó a pestañas (flanges) de hierro que concentran el golpe en sus crestas, cada vez más puntiagudas.
- Fuentes: [War hammer](https://en.wikipedia.org/wiki/War_hammer), [Lucerne hammer](https://en.wikipedia.org/wiki/Lucerne_hammer), [Met, martillo de guerra](https://www.metmuseum.org/toah/works-of-art/04.3.49), [Weapons of war: the war hammer](https://warfarehistorynetwork.com/article/weapons-of-war-the-war-hammer/).

## Cómo se leen en juegos estilizados (primera persona)
- El filo se exagera: bisel más ancho que el real y más brillante (menos rugosidad), para que la luz lo marque; el cuerpo, más oscuro. Una cara, un valor: pocas masas de tono bien separadas.
- Cortes y franjas interrumpen el brillo largo y le dan interés (una línea grabada, remaches, un collar).
- Fuentes: [80.lv, consejos de armas](https://80.lv/articles/weapon-art-tips-for-design-texturing-and-presentation), [80.lv, hacha calavera estilizada](https://80.lv/articles/sculpting-and-texturing-a-stylized-skull-axe), [ancho de bordes (Kit Art)](https://kit_art.artstation.com/blog/vmBW/edge-widths-__necessarydetails_2), [Polycount, brillo de filo](https://polycount.com/discussion/comment/2787333).

## Qué se toma para el generador
1. Hoja en dos piezas: cuerpo forjado oscuro que se afina hacia el filo, y bisel claro como franja aparte (cuña real, no solo color), más ancho en las hachas grandes.
2. Ojo facetado (8 caras) con orejas arriba y abajo, en vez de una caja; nuca de martillo y pico de sección cuadrada.
3. Alabarda: lengüetas remachadas bajando del cubo, pico trasero en metal forjado.
4. Martillo: cabeza octogonal con cuello y caras de golpe pulidas y claras; maza de pestañas con bisel en cada pestaña.
5. Por rareza: Común liso; Poco común con remaches; Raro con collar dorado; Épico en adelante con una línea grabada dorada a lo largo del bisel.
