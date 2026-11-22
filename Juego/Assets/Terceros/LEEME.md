# Recursos de terceros

Assets descargados, gratuitos y de uso comercial libre (regla de `CLAUDE.md`). El autor aprueba cada descarga. Anotar acá origen y licencia de cada uno, aunque el archivo original quede fuera de `Juego/`.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-11-20 | VRoid `Base_Male` y `Base_Female` (VRM 0.x, autor: VRoid Project / pixiv) | https://opengameart.org/content/vroid-studio-cc0-models (`base_male.zip`, `base_female.zip`) | CC0. Lo dice la página de VRoid https://vroid.pixiv.help/hc/en-us/articles/4402614652569 («Base models», bajo «CC0 license models») y el propio archivo (`licenseName: CC0`, uso comercial permitido, sin crédito obligatorio) | `herramientas/blender/descargas/vroid_base/` (fuera de git) | Cuerpos base anime de los personajes humanos |
| 2026-11-21 | VRoid `HairSample_Male`, `HairSample_Female` y `AvatarSample_D/E/F/G` (VRM 0.x, beta vieja de VRoid Studio; autor: VRoid Project / pixiv). D a G son las «β Ver AvatarSample_1 a 4» (D = Sendagaya Shibu) | https://opengameart.org/content/vroid-studio-cc0-models (`hairsample_male.zip`, `hairsample_female.zip`, `avatarsample_d_0.zip`, `_e`, `_f`, `_g`) | CC0 según pixiv: https://vroid.pixiv.help/hc/en-us/articles/4402614652569 y https://vroid.pixiv.help/hc/en-us/articles/360012381793 (AvatarSample_1). Dentro del archivo: las muestras de pelo dicen `CC0`; los avatares dicen `Other`, con la licencia de VRoid Hub (uso comercial de empresa permitido, modificar y redistribuir permitido, sin crédito) | `herramientas/blender/descargas/vroid_cc0/` (fuera de git) | Peinados de los humanos (solo se usa el pelo) |
| 2026-11-21 | VRoid `Sendagaya Shino` y `Sakurada Fumiriya` (VRM 0.x, beta vieja de VRoid Studio; autor: VRoid Project / pixiv) | https://opengameart.org/content/vroid-studio-cc0-models (`sendagaya_shino.zip`, `sakurada_fumiriya.zip`) | CC0 según pixiv: https://vroid.pixiv.help/hc/en-us/articles/360013482714 (Shino) y https://vroid.pixiv.help/hc/en-us/articles/360014788554 (Fumiriya). Dentro del archivo: `Other` con la licencia de VRoid Hub (comercial, modificar y redistribuir permitidos, sin crédito) | `herramientas/blender/descargas/vroid_cc0/` (fuera de git) | Peinados largos: lacio largo (Shino) y semilargo de hombre (Fumiriya) |
| 2026-11-21 | Adornos de cabeza recortados del pelo de esas mismas muestras VRoid (`HairSample_Female`, `AvatarSample_D/E/F/G`, `Sendagaya Shino`): horquilla, horquillas cruzadas, coleteros, lazos, cinta y orejas de gato, con sus texturas de color originales | Las mismas de las dos filas de arriba | CC0, la misma licencia que esas muestras | `herramientas/blender/descargas/vroid_cc0/` (fuera de git); salen de `pelos_vroid.py` a `Resources/Personajes/adornos/` | Adornos de cabeza aparte del pelo (no se tiñen) |

## Prueba de armadura (Blender)

Texturas usadas solo en la lámina de revisión del peto hecho con el Blender MCP (`herramientas/blender/armadura_peto_mcp.py`). No entran a Unity todavía. Bajadas a 1k con el addon MCP for Blender.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-11-21 | Poly Haven «Blue Metal Plate» (Rob Tuytel), solo el mapa de rugosidad | https://polyhaven.com/a/blue_metal_plate | CC0 | `herramientas/blender/descargas/polyhaven/blue_metal_plate_Rough_1k.jpg` (fuera de git) | Rayones grises superpuestos al tono toon del acero |
| 2026-11-21 | Poly Haven «Brown Leather» (Rob Tuytel), color | https://polyhaven.com/a/brown_leather | CC0 | `herramientas/blender/descargas/polyhaven/brown_leather_Diffuse_1k.jpg` (fuera de git) | Grano del cuero de las correas |

## Materiales del kit de armaduras (Blender → Unity)

Mapas de Poly Haven a 1k que usan `soft_mat` (`armadura_peto_placas.py`) y `cloth_mat` (`armadura_brazos.py`). El script los convierte en mapas listos para URP Lit en `herramientas/blender/salida/Armaduras/texturas/` (`<material>_base`, `_ms`, `_nor`); desde el 2026-11-21 están copiados en `Juego/Assets/Resources/Armaduras/texturas/` (y los FBX, que los llevan embebidos, en `Resources/Armaduras/`). Bajados el 2026-11-21 desde la API de Poly Haven (dl.polyhaven.org). Poly Haven publica todo como CC0: uso comercial libre, sin crédito obligatorio.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-11-21 | «Blue Metal Plate» (Rob Tuytel): rugosidad y normal OpenGL (no el color azul) | https://polyhaven.com/a/blue_metal_plate | CC0 | `herramientas/blender/descargas/polyhaven/blue_metal_plate_rough_1k.jpg`, `_nor_gl_1k.jpg` (fuera de git) | Rayones del acero y del acero de bordes |
| 2026-11-21 | «Brown Leather» (Rob Tuytel): color, rugosidad y normal OpenGL | https://polyhaven.com/a/brown_leather | CC0 | `.../polyhaven/brown_leather_albedo_1k.jpg`, `_rough_1k.jpg`, `_nor_gl_1k.jpg` | Cuero de correas y bota |
| 2026-11-21 | «Rough Linen» (colormass, Rico Cilliers): rugosidad y normal OpenGL | https://polyhaven.com/a/rough_linen | CC0 | `.../polyhaven/rough_linen_rough_1k.jpg`, `_nor_gl_1k.jpg` | Trama de la remera y el pantalón negros |
| 2026-11-21 | HDRI «Cobblestone Parish Road» (Elvis Posa), 1k | https://polyhaven.com/a/cobblestone_parish_road | CC0 | `.../polyhaven/cobblestone_parish_road_1k.hdr` | Luz y reflejos de las hojas de revisión |
| 2026-11-21 | HDRI «Studio Small 09» (Sergej Majboroda), 1k | https://polyhaven.com/a/studio_small_09 | CC0 | `.../polyhaven/studio_small_09_1k.hdr` | Probado para las hojas y descartado (el acero salía negro); sin uso |
