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
| 1 | sobreveste, hombrera derecha, mangas al codo | cuero con malla | acolchado, sobreveste corta | corta |
| 2 | cota sola, almófar, 2 hombreras | cuero | calzas de malla | alta |
| 3 | sobreveste, 2 hombreras | cuero con malla | calzas de malla, larga, bolsa | corta |
| 4 | sobreveste con cruz ocre, hombrera derecha | cuero | calzas de malla, corta, bolsa | alta |
| 5 | cota sola, tahalí, 2 hombreras, mangas al codo | cuero con malla | acolchado, bolsa | corta |
| 6 | sobreveste, tahalí, hombrera izquierda | cuero con malla | calzas de malla, larga, bolsa | corta |
| 7 | sobreveste abierta de costados, almófar, 2 hombreras, mangas al codo | cuero | acolchado, larga | corta |

«malla» en guantes = guante de cuero con malla cosida en el dorso (desde la vuelta 2 del 2026-12-09).

## Vuelta de correcciones (2026-12-09, noche)

- Sobreveste y faldón de malla **abiertos para montar** (refs «split surcoat», «riding surcoat»): tajo de adelante 0,30 rad por lado en el ruedo, desde la entrepierna; atrás 0,13. Sentado, cada mitad sigue su muslo y se ven las calzas entre las rodillas (antes: tabla sobre el regazo).
- Almófar bajado como **esclavina redonda**: borde en parábola hasta el hombro (no V), bordes parejos (`cj.layer`), pliegues del rollo apagados junto al cuello (dentaban el borde).
- Malla legible de lejos: anillos propios (`malla_oso_m_anillos6`, 6 por baldosa, rep 10, agujeros negros, alambre poco brillante, normal 1,7).
- Cada semilla con pecho propio (tahalí, cruz, sobreveste abierta de costados, cota con tahalí): con 4 pechos para 8 semillas salían pares.
- Clave `Sentada` en las piernas (`taller.sentada.sit_march`): la sobreveste se apoya en el regazo como tela; el faldón de malla va debajo, montado en ella.
- Hombreras más grandes (4 láminas hasta 0,190 m; par 3 hasta 0,175): copa sobre el hombro (radio 0,075) y láminas que se abren en campana (`flare`); ribete solo en el ruedo de las mitades (en los bordes del tajo parecían solapas de cartón).
