# Un estilo visual único (2026-12-03; dirección C aprobada el 2026-12-05)

Pedido del autor: «no tengo un estilo visual único»; buscar packs gratuitos en Itch.io que sirvan. Hojas: `docs/galeria/estilo/diagnostico.jpg` y `docs/galeria/estilo/direcciones.jpg` (las arma `herramientas/hoja_estilo.py`). **No se cambió nada del juego.**

Antecedentes que ya están: estilizado, ni realista ni low poly (2026-11-17); texturas 2K en todo, «nada de plastilina» (2026-11-27); un solo estilo en las zonas de encargo, escaneado CC0 para lo fijo (2026-11-30, con armas en mano, enemigos y personajes anime como tema abierto). Esta propuesta cierra ese tema abierto.

## Diagnóstico: hoy conviven cuatro estilos
| Estilo | Dónde se ve |
|---|---|
| **Escaneado 2K** (Poly Haven) | árboles, pasto, adoquín, tejas, piedra del mostrador, cajas y barriles de encargo |
| **Anime toon** (`AnimeToon`) | todos los personajes y sus armaduras |
| **Plano sin textura** | revoque y vigas del gremio, postigos de las casas, arena del coliseo, escudo y mano en primera persona |
| **Hecho por código con primitivas** | animales (ciervo, jabalí, conejo, oveja), goblins, lobos; cascos con brillo de plástico |
| (menor) **caricatura** | limos, muro de piedra dibujado del coliseo |

El choque más fuerte: **criaturas de cápsulas sobre pasto casi fotográfico** y **paredes lisas junto a piedra escaneada**. Los personajes anime no chocan tanto si el entorno no es foto pura.

## Paso 0, vale para cualquier dirección
Tapar los huecos: textura en revoque, vigas, postigos, arena y en el arma y escudo de primera persona; quitar el brillo de plástico a cascos y hombreras de enemigos. Sin esto ninguna dirección se ve unificada. Trabajo chico (texturas de Poly Haven o ambientCG ya bajables, sin modelos nuevos).

## Tres direcciones
**A · Escaneado unificado** (seguir lo de hoy hasta el final)
- Pros: no se tira nada; cumple «2K en todo».
- Contras: lo más lejos de los personajes anime (parecen pegados encima); criaturas realistas con esqueleto gratis casi no existen, hay que hacerlas en Blender una por una.
- Trabajo: alto en criaturas (cada animal y monstruo en Blender), bajo en el resto.

**B · Anime pintado** (entorno pintado a mano y luz en dos tonos, como los personajes)
- Pros: personajes y entorno quedan del mismo mundo; hay muchos packs CC0 listos con criaturas animadas.
- Contras: tira el trabajo 2K de bosque, pradera y pueblo; contradice «nada de plastilina» si se hace mal; los packs CC0 son low poly con colores planos, piden repintado.
- Trabajo: alto (rehacer vegetación, suelos, casas y criaturas).

**C · Realista estilizado** (recomendada): base 2K de hoy, pero con una sola luz y color para todo
- Qué es: la misma piedra, madera y pasto 2K, con menos ruido fotográfico, luz cálida suave y la sombra teñida de la piel «Suave»; un único ajuste de color de cámara para todas las escenas; criaturas con proporciones reales pero algo estilizadas, con texturas 2K de pelo y cuero.
- Pros: conserva lo aprobado; acerca el entorno a los personajes sin rehacerlo; las criaturas pueden partir de mallas CC0 con esqueleto y repintarse.
- Contras: criaturas igual hay que rehacerlas (no hay pack que sirva tal cual); el ajuste de luz hay que probarlo en bajo, medio y alto.
- Trabajo: medio (un volumen de posproceso y ajuste de materiales; criaturas en Blender sobre bases CC0).

La hoja `direcciones.jpg` es un filtro sobre capturas: muestra luz y color, no arregla formas.

## Packs gratuitos de uso comercial libre
Licencias leídas en las páginas de búsqueda; **releer la ficha antes de bajar** (pueden cambiar).

| Pack | Enlace | Licencia | Sirve para | Reemplazaría |
|---|---|---|---|---|
| Poly Haven (texturas y modelos) | https://polyhaven.com | CC0 | A, C | revoque, vigas, arena, escudo (ya se usa) |
| ambientCG (texturas) | https://ambientcg.com | CC0 | A, C | revoques y maderas que no tenga Poly Haven |
| Ciervo con esqueleto y animado (OpenGameArt) | https://opengameart.org/content/deer-low-poly-rigged | CC0 | C (base a repintar) | ciervo de cápsulas |
| LowPoly Animated Animals (Quaternius) | https://quaternius.itch.io/lowpoly-animated-animals | CC0 | B; C como base | vaca, caballo, cerdo, llama (granja) |
| Animated Animals vol. 2 (Quaternius, lobo) | https://opengameart.org/content/animated-animales-low-poly | CC0 | B; C como base | lobo |
| Ultimate Monsters (Quaternius, 50 monstruos animados) | https://sketchfab.com/3d-models/ultimate-monsters-pack-fd72e114d119488da71fe3a16f216c4f | CC0 | B | limos, esqueletos, murciélagos, monstruos de cripta |
| LowPoly Animated Monsters (Quaternius) | https://quaternius.itch.io/lowpoly-animated-monsters | CC0 (el goblin es solo Patreon) | B | limo, esqueleto, murciélago, dragón |
| KayKit Skeletons / Adventurers / Dungeon Remastered | https://kaylousberg.itch.io/kaykit-skeletons · https://kaylousberg.itch.io/kaykit-dungeon-remastered | CC0 | B | esqueletos de cripta, muebles de mazmorra |
| Stylized Nature MegaKit (Quaternius, 110 plantas) | https://quaternius.itch.io/stylized-nature-megakit | CC0 | B | árboles, arbustos, flores, rocas |
| Medieval Village MegaKit (Quaternius, 304 piezas) | https://quaternius.itch.io/medieval-village-megakit | CC0 | B | casas, paredes, tejados del pueblo |
| Watercolor Terrain Textures (Voxel Core Lab) | https://voxelcorelab.itch.io/watercolor-terrain-textures | CC0 | B | pasto, tierra, piedra del suelo |
| Handpainted textures (OpenGameArt) | https://opengameart.org/content/8-handpainted-style-textures | CC0 | B | madera y roca pintadas |

Sin licencia clara (no usar hasta verificar): Sunichawa «Free Handpainted Seamless Texture Pack» (https://sunichawa.itch.io/seamless-texture-pack), Lukky «Handpainted Texture Pack». Animales realistas gratis de WildMesh 3D en Sketchfab: licencia no confirmada.

**Lo que no hay**: animales y monstruos **realistas** con esqueleto, gratis y CC0. Para A y C las criaturas se hacen en Blender (bases CC0 + texturas 2K de pelo y cuero).

## ¿Los personajes anime comparten la luz del lugar? (revisado en `AnimeToon.shader`, 2026-12-03)
Leído en el código, sin captura en Unity.
| Qué | Hoy | Efecto |
|---|---|---|
| Sombra del sol (árboles, techos) | sí, la recibe todo el personaje | bien |
| Color del sol y del cielo | sí (luz principal y ambiente del cielo) | bien |
| Ajuste de color de cámara | sí, es de pantalla | bien |
| **Niebla** | **no**: el shader no tiene niebla; bosque, cueva, cripta y territorio sí usan | de lejos los personajes resaltan nítidos dentro de la niebla |
| **Oclusión ambiental (SSAO)** | **no**: sin pase de normales ni lectura de SSAO (el renderer la usa en modo profundidad y normales) | sin sombra de contacto en pies, axilas y bajo el pelo; el suelo no se oscurece a su alrededor |
| **Antorchas, hogar, faroles** | solo la piel en «Suave» y «Detallada»; **pelo, ojos y ropa VRoid no**, ni la piel en «Simple» | de noche o en la sala del gremio, el pelo y la ropa quedan sin el tono del fuego |
| Ambiente bajo techo o bajo árboles | el mismo del cielo abierto (no hay sondas de luz) | igual para todo el escenario, choca menos |

Arreglado el 2026-12-05 (solo shader): niebla en cuerpo y contorno, pase de normales con SSAO y luces extra para todo el personaje (salvo con «Piel» en Simple). Detalle: el pelo semitransparente toma la oclusión de lo que tiene detrás.

## Hecho el 2026-12-05
Paso 0 en código (ver DECISIONES): metal y cuero escaneados en goblins, limo acorazado, guantes de primera persona y herrajes; piel y pelo de goblin mates; ajuste de color común. Hoja: `docs/galeria/estilo/criaturas_paso0_antes_despues.jpg` (el piso, el escudo y los brazos del «ahora» son de otras tandas). Queda: armas no ensambladas sin UV y las formas de las criaturas.

## Para decidir
1. ¿Qué dirección: A, B o C?
2. ¿Hacer ya el paso 0 (texturas en paredes, arena, escudo y quitar brillo de plástico)?
3. Si C: ¿primera prueba en la pradera de caza (luz y color + un ciervo nuevo) antes de tocar el resto?
