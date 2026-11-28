# Recursos de terceros

Assets descargados, gratuitos y de uso comercial libre (regla de `CLAUDE.md`). El autor aprueba cada descarga. Anotar acá origen y licencia de cada uno, aunque el archivo original quede fuera de `Juego/`.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-11-20 | VRoid `Base_Male` y `Base_Female` (VRM 0.x, autor: VRoid Project / pixiv) | https://opengameart.org/content/vroid-studio-cc0-models (`base_male.zip`, `base_female.zip`) | CC0. Lo dice la página de VRoid https://vroid.pixiv.help/hc/en-us/articles/4402614652569 («Base models», bajo «CC0 license models») y el propio archivo (`licenseName: CC0`, uso comercial permitido, sin crédito obligatorio) | `herramientas/blender/descargas/vroid_base/` (fuera de git) | Cuerpos base anime de los personajes humanos |
| 2026-11-21 | VRoid `HairSample_Male`, `HairSample_Female` y `AvatarSample_D/E/F/G` (VRM 0.x, beta vieja de VRoid Studio; autor: VRoid Project / pixiv). D a G son las «β Ver AvatarSample_1 a 4» (D = Sendagaya Shibu) | https://opengameart.org/content/vroid-studio-cc0-models (`hairsample_male.zip`, `hairsample_female.zip`, `avatarsample_d_0.zip`, `_e`, `_f`, `_g`) | CC0 según pixiv: https://vroid.pixiv.help/hc/en-us/articles/4402614652569 y https://vroid.pixiv.help/hc/en-us/articles/360012381793 (AvatarSample_1). Dentro del archivo: las muestras de pelo dicen `CC0`; los avatares dicen `Other`, con la licencia de VRoid Hub (uso comercial de empresa permitido, modificar y redistribuir permitido, sin crédito) | `herramientas/blender/descargas/vroid_cc0/` (fuera de git) | Peinados de los humanos; de `HairSample_Male` también el buzo, para la túnica de trabajo del Jefe (2026-11-27) |
| 2026-11-21 | VRoid `Sendagaya Shino` y `Sakurada Fumiriya` (VRM 0.x, beta vieja de VRoid Studio; autor: VRoid Project / pixiv) | https://opengameart.org/content/vroid-studio-cc0-models (`sendagaya_shino.zip`, `sakurada_fumiriya.zip`) | CC0 según pixiv: https://vroid.pixiv.help/hc/en-us/articles/360013482714 (Shino) y https://vroid.pixiv.help/hc/en-us/articles/360014788554 (Fumiriya). Dentro del archivo: `Other` con la licencia de VRoid Hub (comercial, modificar y redistribuir permitidos, sin crédito) | `herramientas/blender/descargas/vroid_cc0/` (fuera de git) | Peinados largos: lacio largo (Shino) y semilargo de hombre (Fumiriya) |
| 2026-11-21 | Adornos de cabeza recortados del pelo de esas mismas muestras VRoid (`HairSample_Female`, `AvatarSample_D/E/F/G`, `Sendagaya Shino`): horquilla, horquillas cruzadas, coleteros, lazos, cinta y orejas de gato, con sus texturas de color originales | Las mismas de las dos filas de arriba | CC0, la misma licencia que esas muestras | `herramientas/blender/descargas/vroid_cc0/` (fuera de git); salen de `pelos_vroid.py` a `Resources/Personajes/adornos/` | Adornos de cabeza aparte del pelo (no se tiñen) |
| 2026-11-25 | Barbas MakeHuman del paquete «bodyparts05» (CC0): `culturalibre_faun_beard` (culturalibre), `rehmanpolanski_moustache_viking` y `rehmanpolanski_beard_viking` (Rehman Polanski), `grinsegold_beard_sigmund_wip` (grinsegold), `wdg_scruffy_beard` (WDG): OBJ y textura | Paquete de assets de MakeHuman `bodyparts05_cc0.zip`; páginas de cada una en makehumancommunity.org/node/2356, /2614, /2615, /877, /1769 | CC0 según el índice del paquete (`packs/bodyparts05.json`, las cinco). Ojo: dentro de dos `.mhclo` (sigmund y scruffy) queda la cabecera «AGPL3» de la plantilla de MakeClothes; el paquete las publica como CC0 | `herramientas/blender/descargas/makehuman_barbas/` (fuera de git); salen de `herramientas/blender/barbas_makehuman.py` a `Resources/Personajes/barbas/` | Barbas de malla del creador (se tiñen con el pelo) |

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
| 2026-11-22 | «Poly Wool Herringbone» (colormass, Rico Cilliers): color, rugosidad y normal OpenGL | https://polyhaven.com/a/poly_wool_herringbone | CC0 | `.../polyhaven/poly_wool_herringbone_albedo_1k.jpg`, `_rough_1k.jpg`, `_nor_gl_1k.jpg` (fuera de git) | Lana en espiga: falda tableada (a probar contra la sarga) |
| 2026-11-22 | «Denim Fabric 06» (Greg Zaal, Rico Cilliers): ídem | https://polyhaven.com/a/denim_fabric_06 | CC0 | `.../polyhaven/denim_fabric_06_*_1k.jpg` | Sarga: falda tableada (a probar contra la lana) |
| 2026-11-22 | «Caban» (colormass, Rico Cilliers): ídem | https://polyhaven.com/a/caban | CC0 | `.../polyhaven/caban_*_1k.jpg` | Paño de lana: faja, faldón y capa comunes |
| 2026-11-22 | «Hessian 230» (colormass, Rico Cilliers): ídem | https://polyhaven.com/a/hessian_230 | CC0 | `.../polyhaven/hessian_230_*_1k.jpg` | Arpillera: ropa pobre o gastada |
| 2026-11-22 | «Velour Velvet» (colormass, Rico Cilliers): ídem | https://polyhaven.com/a/velour_velvet | CC0 | `.../polyhaven/velour_velvet_*_1k.jpg` | Terciopelo: telas Raras y Épicas |
| 2026-11-22 | «Crepe Satin» (colormass, Rico Cilliers): ídem | https://polyhaven.com/a/crepe_satin | CC0 | `.../polyhaven/crepe_satin_*_1k.jpg` | Raso: telas Raras y Épicas |
| 2026-11-22 | «Quatrefoil Jacquard Fabric» (colormass, Rico Cilliers): ídem | https://polyhaven.com/a/quatrefoil_jacquard_fabric | CC0 | `.../polyhaven/quatrefoil_jacquard_fabric_*_1k.jpg` | Brocado: tabardos Legendarios |
| 2026-11-22 | «Floral Jacquard» (colormass, Rico Cilliers): ídem | https://polyhaven.com/a/floral_jacquard | CC0 | `.../polyhaven/floral_jacquard_*_1k.jpg` | Brocado oscuro: medias largas y pantimedias Raras o más (dibujo de encaje) |
| 2026-11-27 | Los mismos 11 juegos a **2k** (color, rugosidad y normal OpenGL; del cuero, también el color): blue_metal_plate, brown_leather, caban, crepe_satin, denim_fabric_06, floral_jacquard, hessian_230, poly_wool_herringbone, quatrefoil_jacquard_fabric, rough_linen, velour_velvet | API de Poly Haven (dl.polyhaven.org), las mismas páginas de arriba | CC0 | `.../polyhaven/<juego>_{albedo,rough,nor_gl}_2k.jpg` (fuera de git) | Pedido del autor («TODO va con texturas 2K», que no parezca plastilina): `armadura_peto_placas._res` usa 2k cuando el archivo existe |


## Human Base Meshes (Blender Studio), solo referencia
- Origen: paquete oficial `human-base-meshes-bundle-v1.4.1.zip` (~50 MB, espejo oficial `mirror.freedif.org/blender/demo/asset-bundles/human-base-meshes/`), bajado el 2026-11-23 con la aprobación del autor.
- Licencia: CC0.
- Uso: **solo referencia 3D** (cuerpo masculino realista `GEO-body_male_realistic` para mirar el relieve de pecho, abdomen y serrato). Vive en `herramientas/blender/descargas/human_base_meshes/` (fuera de git); nada de esto va al juego ni se exporta. Hoja: `docs/galeria/personajes/referencia_hbm_hombre.png` (`herramientas/blender/referencia_hbm.py`).

## Roslyn (Microsoft.CodeAnalysis), solo editor
- Origen: lo instaló el botón «Install All» del paquete Unity MCP (`com.coplaydev.unity-mcp` v10.3.0) el 2026-11-24, con la aprobación del autor para dejarlo. Cinco DLL en `Juego/Assets/Plugins/Roslyn/` (Microsoft.CodeAnalysis, .CSharp, System.Collections.Immutable, System.Reflection.Metadata, System.Runtime.CompilerServices.Unsafe), unos 13 MB.
- Licencia: MIT (Microsoft / .NET Foundation).
- Uso: que `execute_code` del MCP compile C# moderno. Marcadas **solo para el editor**: no entran al juego.

## Tejido de las medias (2026-11-25)
Bajadas con la aprobación del autor («suma todo»). Originales en `herramientas/blender/descargas/medias_2026-11-25/` (fuera de git); en Unity van como máscaras en gris con el contraste estirado en `Juego/Assets/Resources/Personajes/medias/`.

| Fecha | Qué | Origen | Licencia | Dónde | Para qué |
|---|---|---|---|---|---|
| 2026-11-25 | «Jersey Melange» (Poly Haven): normal OpenGL, rugosidad y desplazamiento, 1k | https://polyhaven.com/a/jersey_melange | CC0 | `.../medias_2026-11-25/polyhaven/jersey_melange_*_1k.jpg`; `Resources/Personajes/medias/medias_punto.png` (del desplazamiento) | Punto fino de la parte transparente de la media |
| 2026-11-25 | «Cotton Jersey» (Poly Haven): ídem | https://polyhaven.com/a/cotton_jersey | CC0 | `.../medias_2026-11-25/polyhaven/cotton_jersey_*_1k.jpg`; `medias_acanalado.png` (del desplazamiento) | Superficie de la banda de arriba |
| 2026-11-25 | «Fabric Lace 050» (3dtextures.me, Joao Paulo): color, normal, altura, rugosidad, AO y opacidad, 1024 px (carpeta de Google Drive enlazada en la página) | https://3dtextures.me/2026/05/04/fabric-lace-050-free-seamless-pbr-texture/ | CC0: la página dice «CC0 (Public Domain)», uso personal y comercial, sin atribución; https://3dtextures.me/about/ dice que todas las texturas del sitio son CC0 | `.../medias_2026-11-25/3dtextures_lace050/`; `medias_encaje.png` (de la opacidad) | Banda de encaje de las medias |
| 2026-11-25 | «Jersey Melange» y «Cotton Jersey» (Poly Haven) en 2k: desplazamiento y normal OpenGL, PNG | https://polyhaven.com/a/jersey_melange, https://polyhaven.com/a/cotton_jersey | CC0 | `.../medias_2026-11-25/polyhaven_2k/`; `medias_punto.png` y `medias_acanalado.png` rehechas en 2k, `medias_punto_normal.jpg` y `medias_acanalado_normal.jpg` (con `herramientas/medias_mascaras.py`) | Punto y banda más finos y relieve con luz en gráficos altos (autor: «Las dos (a y b)») |
| 2026-11-25 | «Fabric Lace 049» (3dtextures.me, Joao Paulo): opacidad y normal, 1024 px (carpeta de Google Drive enlazada en la página) | https://3dtextures.me/2026/04/07/fabric-lace-049-free-seamless-pbr-texture/ | CC0: la página dice «CC0 (Public Domain)» | `.../medias_2026-11-25/3dtextures_lace049/`; `medias_encaje_ondas.png` (de la opacidad) | Banda de encaje de ondas (`StockingBand.LaceWave`, tipo «Medias de encaje de ondas») |

## Ropa interior (2026-11-25)
Sin descargas nuevas: `Resources/Personajes/ropa_interior/encaje_floral.png` sale del color de «Floral Jacquard» (Poly Haven, CC0, ver la tabla del kit de armaduras) con el contraste cortado entre los percentiles 58 y 80, y `raso_normal.jpg` es la normal OpenGL de «Crepe Satin» (Poly Haven, CC0). Se reusan las normales y el encaje de las medias.

## Animaciones de caminar, trotar y correr (2026-11-25)
Bajadas con la aprobación del autor («mejor agarremos animaciones ya hechas… probalo»). El zip original queda fuera de git; en Unity solo el FBX de Unity con movimiento de raíz.

| Fecha | Qué | Origen | Licencia | Dónde | Para qué |
|---|---|---|---|---|---|
| 2026-11-25 | «Universal Animation Library» (Quaternius), versión Standard gratuita v3.0: `UAL1_Standard_RM.fbx` (43 animaciones; se importan 4: `Walk_Loop`, `Walk_Formal_Loop`, `Jog_Fwd_Loop`, `Sprint_Loop`) | https://quaternius.itch.io/universal-animation-library | CC0 1.0 (`License.txt` del zip y la página https://quaternius.com/packs/universalanimationlibrary.html) | `Resources/Animaciones/UAL1_Standard_RM.fbx`; importación en `Editor/UalAnimationImport.cs` | Caminar, trote y correr de todos los personajes (Humanoid) |
| 2026-11-27 | «Universal Animation Library 2» (Quaternius), versión Standard gratuita: `UAL2_Standard_RM.fbx` (43 animaciones; se importan 13: `Sword_Regular_A/B/C`, `Sword_Heavy_Combo`, `Sword_Dash`, `Melee_Hook`, `OverhandThrow`, `Zombie_Scratch`, `Shield_OneShot`, `Shield_Dash`, `Sword_Block`, `Idle_Shield_Break`, `Consume`). Del primer archivo se suman `Sword_Attack`, `Punch_Cross`, `Punch_Jab`, `Hit_Chest` y `Hit_Head` | https://quaternius.itch.io/universal-animation-library-2 (`Universal Animation Library 2[Standard].zip`, 17 MB) | CC0 1.0 (`License.txt` del zip y la página https://quaternius.com/packs/universalanimationlibrary2.html) | `Resources/Animaciones/UAL2_Standard_RM.fbx` (24,8 MB); importación en `Editor/UalAnimationImport.cs` | Ataques por arma, habilidades, golpe recibido, guardia y beber o comer de los cuerpos en tercera persona (`FigureClips.Act`) |

## Levantada tras un derribo (2026-11-26)
Bajada con la aprobación del autor («Si, descargalo y veamos como queda») desde su cuenta de Adobe. **No es CC0**: Mixamo permite usarla sin regalías en juegos comerciales, pero el archivo suelto no se puede redistribuir; si el repositorio se publica, este FBX queda fuera.

| Fecha | Qué | Origen | Licencia | Dónde | Para qué |
|---|---|---|---|---|---|
| 2026-11-26 | Mixamo «Getting Up» (*Getting Up From Back*), FBX for Unity, sin personaje, 30 fps | https://www.mixamo.com | Términos de Mixamo (uso comercial libre sin regalías: https://helpx.adobe.com/au/creative-cloud/faq/mixamo-faq.html) | `Resources/Animaciones/MX_GetUpBack.fbx` (original: `Descargas/animaciones Mixamo/levantarse.fbx`); importación en `Editor/AnimationImport.cs` | Levantarse de compañeros y rivales humanos |


Sin descargas nuevas (2026-11-27): `Resources/Personajes/ropa_interior/{punto,nylon}_detalle.png` salen del relieve 2k de «Jersey Melange» y «Cotton Jersey»; `{raso,lino}_detalle.png`, `lino_normal.jpg` y el `raso_normal.jpg` en 2k, de «Crepe Satin» y «Rough Linen» 2k (todos Poly Haven, CC0). Los arma `herramientas/ropa_interior_texturas.py`.

## Superficies 2K de edificios, muebles y suelo (2026-11-27)
Bajadas con la aprobación del autor (que edificios y entorno dejen de verse dibujados por código) desde la API pública de Poly Haven (`https://api.polyhaven.com/files/<id>`, archivos en dl.polyhaven.org): color, normal OpenGL, rugosidad y AO, JPG 2k (2048 px). Poly Haven publica todo como CC0. Originales en `herramientas/blender/descargas/edificios/<id>/` (fuera de git); `herramientas/pbr_edificios.py` los empaqueta en `Juego/Assets/Resources/Terceros/Edificios/<id>/` (`_base.jpg` gris con el AO horneado, `_nor.jpg`, `_mask.png` con la suavidad en alfa). Los carga `Game/PbrSets.cs` y los importa `Editor/BuildingAssetImport.cs`.

| Fecha | Recurso | Origen | Licencia | Resolución | Para qué |
|---|---|---|---|---|---|
| 2026-11-27 | «Oak Veneer 01» (`oak_veneer_01`; Jenelle van Heerden) | https://polyhaven.com/a/oak_veneer_01 | CC0 | 2k | Veta: madera de muebles, madera pintada, cofres |
| 2026-11-27 | «Rough Wood» (`rough_wood`; Rob Tuytel) | https://polyhaven.com/a/rough_wood | CC0 | 2k | Viga: madera oscura del estilo (vigas, marcos, patas) |
| 2026-11-27 | «Bark Willow» (`bark_willow`; Dario Barresi, Dimitrios Savva) | https://polyhaven.com/a/bark_willow | CC0 | 2k | Corteza: troncos del bosque |
| 2026-11-27 | «Wooden Planks» (`wooden_planks`; Dario Barresi, Charlotte Baglioni) | https://polyhaven.com/a/wooden_planks | CC0 | 2k | Tablones: pisos y tablas del estilo |
| 2026-11-27 | «Weathered Planks» (`weathered_planks`; Dario Barresi, Dimitrios Savva) | https://polyhaven.com/a/weathered_planks | CC0 | 2k | Tablas: paredes de madera de las casas |
| 2026-11-27 | «Plastered Wall» (`plastered_wall`; Amal Kumar) | https://polyhaven.com/a/plastered_wall | CC0 | 2k | Revoque: paredes, papel, roca y cielorraso de cripta |
| 2026-11-27 | «Stone Brick Wall 001» (`stone_brick_wall_001`; Dimitrios Savva, Rico Cilliers) | https://polyhaven.com/a/stone_brick_wall_001 | CC0 | 2k | Sillares: muros de piedra, cripta, portón, bordillos |
| 2026-11-27 | «Cobblestone Floor 08» (`cobblestone_floor_08`; Rob Tuytel) | https://polyhaven.com/a/cobblestone_floor_08 | CC0 | 2k | Adoquines: plaza y explanada |
| 2026-11-27 | «Large Floor Tiles 02» (`large_floor_tiles_02`; Rob Tuytel) | https://polyhaven.com/a/large_floor_tiles_02 | CC0 | 2k | Losas del piso de la cripta |
| 2026-11-27 | «Dirt Floor» (`dirt_floor`; eye-candy.xyz) | https://polyhaven.com/a/dirt_floor | CC0 | 2k | Tierra: arena y tierra del patio y del gremio, calles y camino de tierra |
| 2026-11-27 | «Leafy Grass» (`leafy_grass`; Charlotte Baglioni) | https://polyhaven.com/a/leafy_grass | CC0 | 2k | Pasto del parque del gremio |
| 2026-11-27 | «Clay Roof Tiles 02» (`clay_roof_tiles_02`; Amal Kumar) | https://polyhaven.com/a/clay_roof_tiles_02 | CC0 | 2k | Tejas: techos del estilo |
| 2026-11-27 | «Roof Slates 03» (`roof_slates_03`; Rob Tuytel) | https://polyhaven.com/a/roof_slates_03 | CC0 | 2k | Pizarra: techos oscuros (RoofKind 2) |
| 2026-11-27 | «Thatch Roof Angled» (`thatch_roof_angled`; Rob Tuytel, Dimitrios Savva) | https://polyhaven.com/a/thatch_roof_angled | CC0 | 2k | Paja: techos de paja (RoofKind 3) |
| 2026-11-27 | «Medieval Red Brick» (`medieval_red_brick`; Rob Tuytel) | https://polyhaven.com/a/medieval_red_brick | CC0 | 2k | Ladrillo: chimeneas de las casas |
| 2026-11-27 | «Rough Linen» (`rough_linen`; ya descargado a 2k, ver la tabla del kit de armaduras; sin AO) | https://polyhaven.com/a/rough_linen | CC0 | 2k | Tejido: telas de muebles, toldos, estandartes, sacos |
