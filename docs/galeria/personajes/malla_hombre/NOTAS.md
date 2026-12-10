# Malla de hombre «del Oso Gris», Común (`herramientas/blender/malla_oso_m.py`)

Hueco que tapa: Guerrero y Caballero hombres con malla no tenían modelo (`docs/borradores/tabla_sets.md`). Juego de ella: `guerrero_oso.py` (coraza de cuero sobre malla corta, pelo de oso). El de él: «menos fan service y más firme que el de ella».

## Referencias miradas antes de modelar (2026-12-09)

Históricas (siglo XIII: lo que se lee como «cota de malla» clásica):
- Met Museum, «Fashion in European Armor 1000-1300»: https://www.metmuseum.org/en/essays/fashion-in-european-armor-1000-1300
- Carlin, «Clothing, Armor, and Weapons of a Mid Thirteenth-Century English Knight»: https://sites.uwm.edu/carlin/?p=1028
- Cunnan (SCA), «13th century fighting kit»: https://cunnan.lochac.sca.org/index.php/13th_century_fighting_kit
- Univ. de Michigan, «European Armour» (cruzadas): https://public.websites.umich.edu/~marcons/Crusades/topics/war/carmour.htm
- Hewitt, «Ancient Armour and Weapons in Europe» (Gutenberg): https://gutenberg.org/files/46342/46342-h/46342-h.htm

Fantasía y juegos:
- Making of «Medieval Guard» (gambesón, capas de ropa): https://gamesartist.co.uk/making-a-medeival-character-felix-ostwald/
- Armaduras de The Witcher 3, historia y fantasía: https://omeka.emich.edu/s/thedigitalmedieval/page/kai-greter-history-and-fantasy-armor-in-the-witcher-3-wild-hunt
- Concepts de hombre de armas: https://www.moddb.com/games/the-lays-of-althas-sundered-order/images/man-at-arms-concept/ y https://www.moddb.com/mods/deeds-of-arms-chivalry/images/concept-art

Lo que se tomó de ellas:
- capas: **gambesón** acolchado debajo (cuello alto y mangas que asoman), **loriga** hasta medio muslo con mangas al codo o al antebrazo, **sobreveste** de lana sin mangas encima (protege la malla de la lluvia), cinto de cuero;
- la loriga y la sobreveste van **abiertas adelante y atrás** (para montar): acá cada mitad sigue a su muslo y al caminar no se rompe;
- **almófar** (capucha de malla) bajado sobre los hombros como una esclavina con el rollo de la capucha en el cuello;
- **calzas de malla** o calzones acolchados, botas de cuero; hombreras de cuero endurecido como pieza de fantasía.

## Semillas (cambian corte y accesorios; malla, lana y cuero quedan)

| s | pecho | guantes | piernas | botas |
|---|---|---|---|---|
| 0 | sobreveste, almófar, mangas al antebrazo | cuero | calzas de malla, sobreveste larga, bolsa | alta |
| 1 | sobreveste, hombrera derecha, mangas al codo | malla | acolchado, sobreveste corta | corta |
| 2 | cota sola, almófar, 2 hombreras | cuero | calzas de malla | alta |
| 3 | sobreveste, 2 hombreras | malla | calzas de malla, larga, bolsa | corta |
| 4 | sobreveste, hombrera derecha | cuero | calzas de malla, corta, bolsa | alta |
| 5 | cota sola, almófar, 2 hombreras | malla | acolchado, bolsa | corta |
| 6 | sobreveste, almófar | malla | acolchado, corta | alta |
| 7 | sobreveste, 2 hombreras | cuero | acolchado, larga | corta |
