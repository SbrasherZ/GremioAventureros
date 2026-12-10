# Tirador hombre Poco común «del Montaraz» (`herramientas/blender/arquero_poco_m.py`)

Hueco que tapa: el Tirador hombre en tela tenía su Común (`arquero_comun_m.py`) y en Poco común y Raro se vestía con la túnica de mago (`docs/borradores/tabla_sets.md`). Juego de ella en Poco común: `arquera_poco.py` (élfico, mucho fan service). El de él: un montaraz, más firme y más preparado que su Común, menos fan service que el de ella.

## Referencias miradas antes de modelar (2026-12-09)

Históricas (arquero medieval):
- «A workman's hands» (All About History): guante en la mano que tensa y brazal en el brazo del arco: https://www.pressreader.com/uk/all-about-history/20210128/281848646259584
- Brazal de cuero del siglo XIV-XV, London Museum: https://www.londonmuseum.org.uk/collections/v/object-33848/bracer
- Arquero de la Guerra de los Cien Años (Cravant, 1423): túnica, cinto, calzas, chaperón: https://www.celticwebmerchant.com/en/blogs/middle-ages/get-the-look-archer-hundred-years-war-battle-of-cravant
- Longbowman (Cunnan, SCA): jack acolchado, a veces malla corta debajo: https://cunnan.lochac.sca.org/index.php/Longbowman
- Gambesón (Wikipedia): https://wikipedia.com/wiki/Gambeson
- Manual de tiro de Ealdormere (guantes de bolsa en el tapiz de Zamora): https://ealdormere.ca/wp-content/uploads/2026/01/Ealdormere-Archery-Handbook-Appendix-1.pdf

Montaraz de fantasía y trajes de recreación:
- Dark Knight Armoury, «Medieval Fantasy Ranger Outfit»: https://www.darkknightarmoury.com/product/medieval-fantasy-ranger-outfit/
- Dark Knight Armoury, «Woodland Archer Outfit»: https://www.darkknightarmoury.com/product/woodland-archer-outfit/
- Folk of the Wood, «Deluxe Medieval Ranger set» (tabardo de lino con ribete de cuero, capa con capucha, brazales, carcaj): https://folkofthewood.com/products/ranger-outfit-set-complete-medieval-archer-costume-custom-made-ab
- Capucha simple de arquero (capucha con esclavina corta): https://medievalcollectibles.com/product/archers-simple-hood
- ArtStation, «Hunter - Character Concept Art»: https://argentics.artstation.com/projects/oJEArL
- ArtStation, «200 ranger outfit concept and reference»: https://www.artstation.com/marketplace/p/kVzoq/200-ranger-outfit-concept-and-reference

Lo que se tomó de ellas:
- **jack acolchado** de lana verde (rombos cosidos, ribete de cuero) sobre camisa de lino de cuello alzado; la falda del jack bajo el cinto, abierta adelante y atrás para montar;
- **manto de lana con la capucha bajada**: rollo alrededor del cuello, más lleno en la nuca; corto sobre los hombros o largo por la espalda con el ruedo en puntas de hoja (el lenguaje de la arquera);
- **correa del carcaj** del hombro derecho a la cadera izquierda con hebilla en el pecho;
- **brazal largo con cordones en el brazo del arco** (izquierdo) y **guante de tiro en la mano que tensa** (derecha), o dos guantes con el brazal encima;
- hombrera de cuero en el brazo del arco (o dos, o ninguna), pantalón de lana con cinto y dos bolsas, botas blandas con vuelta o con correas a media pierna.

## Semillas (cambian corte y accesorios; lana, lino y cuero quedan)

| s | pecho | brazos | piernas | botas |
|---|---|---|---|---|
| 0 | cuello alto, manto corto, hombrera izq., correa de carcaj | brazal + guante de tiro | falda en hojas | con vuelta |
| 1 | en V, esclavina larga, correa | 2 guantes + brazal | falda corta | de correas |
| 2 | cuello alto, 2 hombreras, correa, sin manto | brazal + guante | sin falda | con vuelta |
| 3 | en V, manto corto, hombrera izq. | 2 guantes + brazal | falda en hojas | de correas |
| 4 | cuello alto, esclavina larga, hombrera izq. | brazal + guante | falda corta | con vuelta |
| 5 | en V, hombrera izq., correa, sin manto | 2 guantes + brazal | sin falda | con vuelta |
| 6 | cuello alto, esclavina larga, correa | brazal + guante | falda en hojas | de correas |
| 7 | en V, manto corto, 2 hombreras | 2 guantes + brazal | falda corta | con vuelta |

Sin hacer: capucha puesta (necesita pieza de cabeza y la regla de pelo para el hombre en Unity).

## Estado (2026-12-09)
- Puerta y revisor con contexto limpio: 3 vueltas. La 1.ª marcó 3 bloqueantes: sin carcaj (lo pone Unity), manto que se leía como babero de cuero y que no se viera más firme. Se arreglaron con el acolchado horneado en los mapas, el manto gris oliva, las mangas pardas, el brazal hasta la muñeca y con borde recto, y quitando los canales del pantalón que salían por la bota. La 3.ª vuelta quedó sin bloqueantes.
- Quedan mayores: las botas con rayas claras parecen duelas; el manto sigue leyéndose como peto; z-fighting del pecho (igual que el Oso). Menores: paleta oscura; s0, s4 y s6 parecidas; falda plana al sentarse.
- La «capa larga» se cortó de la piel y no pasa de la cadera, así que pasó a llamarse esclavina larga. Una capa de verdad necesita tela colgante.
- Unity: capturas `unity_montaraz_s{0,1,2}_{frente,espalda}.jpg`.
