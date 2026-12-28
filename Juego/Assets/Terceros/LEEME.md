# Recursos de terceros

Assets descargados, gratuitos y de uso comercial libre (regla de `CLAUDE.md`). El autor aprueba cada descarga. Anotar acá origen y licencia de cada uno, aunque el archivo original quede fuera de `Juego/`.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-11-20 | VRoid `Base_Male` y `Base_Female` (VRM 0.x, autor: VRoid Project / pixiv) | https://opengameart.org/content/vroid-studio-cc0-models (`base_male.zip`, `base_female.zip`) | CC0. Lo dice la página de VRoid https://vroid.pixiv.help/hc/en-us/articles/4402614652569 («Base models», bajo «CC0 license models») y el propio archivo (`licenseName: CC0`, uso comercial permitido, sin crédito obligatorio) | `herramientas/blender/descargas/vroid_base/` (fuera de git) | Cuerpos base anime de los personajes humanos |
| 2026-11-21 | VRoid `HairSample_Male`, `HairSample_Female` y `AvatarSample_D/E/F/G` (VRM 0.x, beta vieja de VRoid Studio; autor: VRoid Project / pixiv). D a G son las «β Ver AvatarSample_1 a 4» (D = Sendagaya Shibu) | https://opengameart.org/content/vroid-studio-cc0-models (`hairsample_male.zip`, `hairsample_female.zip`, `avatarsample_d_0.zip`, `_e`, `_f`, `_g`) | CC0 según pixiv: https://vroid.pixiv.help/hc/en-us/articles/4402614652569 y https://vroid.pixiv.help/hc/en-us/articles/360012381793 (AvatarSample_1). Dentro del archivo: las muestras de pelo dicen `CC0`; los avatares dicen `Other`, con la licencia de VRoid Hub (uso comercial de empresa permitido, modificar y redistribuir permitido, sin crédito) | `herramientas/blender/descargas/vroid_cc0/` (fuera de git) | Peinados de los humanos; de `HairSample_Male` también el buzo, para la túnica de trabajo del Jefe (2026-11-27) |
| 2026-11-21 | VRoid `Sendagaya Shino` y `Sakurada Fumiriya` (VRM 0.x, beta vieja de VRoid Studio; autor: VRoid Project / pixiv) | https://opengameart.org/content/vroid-studio-cc0-models (`sendagaya_shino.zip`, `sakurada_fumiriya.zip`) | CC0 según pixiv: https://vroid.pixiv.help/hc/en-us/articles/360013482714 (Shino) y https://vroid.pixiv.help/hc/en-us/articles/360014788554 (Fumiriya). Dentro del archivo: `Other` con la licencia de VRoid Hub (comercial, modificar y redistribuir permitidos, sin crédito) | `herramientas/blender/descargas/vroid_cc0/` (fuera de git) | Peinados largos: lacio largo (Shino) y semilargo de hombre (Fumiriya) |
| 2026-11-21 | Adornos de cabeza recortados del pelo de esas mismas muestras VRoid (`HairSample_Female`, `AvatarSample_D/E/F/G`, `Sendagaya Shino`): horquilla, horquillas cruzadas, coleteros, lazos, cinta y orejas de gato, con sus texturas de color originales | Las mismas de las dos filas de arriba | CC0, la misma licencia que esas muestras | `herramientas/blender/descargas/vroid_cc0/` (fuera de git); salen de `pelos_vroid.py` a `Resources/Personajes/adornos/` | Adornos de cabeza aparte del pelo (no se tiñen) |
| 2026-11-25 | Barbas MakeHuman del paquete «bodyparts05» (CC0): `culturalibre_faun_beard` (culturalibre), `rehmanpolanski_moustache_viking` y `rehmanpolanski_beard_viking` (Rehman Polanski), `grinsegold_beard_sigmund_wip` (grinsegold), `wdg_scruffy_beard` (WDG): OBJ y textura | Paquete de assets de MakeHuman `bodyparts05_cc0.zip`; páginas de cada una en makehumancommunity.org/node/2356, /2614, /2615, /877, /1769 | CC0 según el índice del paquete (`packs/bodyparts05.json`, las cinco). Ojo: dentro de dos `.mhclo` (sigmund y scruffy) queda la cabecera «AGPL3» de la plantilla de MakeClothes; el paquete las publica como CC0 | `herramientas/blender/descargas/makehuman_barbas/` (fuera de git); salen de `herramientas/blender/barbas_makehuman.py` a `Resources/Personajes/barbas/` | Barbas de malla del creador (se tiñen con el pelo) |
| 2026-12-01 | Letra TeX Gyre Pagella Regular (GUST e-foundry, sobre URW Palladio) | https://mirrors.ctan.org/fonts/tex-gyre/opentype/texgyrepagella-regular.otf | GUST Font License (basada en LPPL): gratis, uso comercial y redistribución permitidos | `Juego/Assets/Resources/Interfaz/texgyrepagella-regular.otf` | Textos de la ventana de estado (`HoloPanel`) |
| 2026-12-28 | Letra Kanit, Black Italic y Medium (The Kanit Project Authors, Cadson Demak) | https://github.com/google/fonts/tree/main/ofl/kanit | SIL Open Font License 1.1: uso comercial permitido; la licencia va con la letra (`Kanit_OFL.txt`) | `Juego/Assets/Resources/Interfaz/Kanit-*.ttf` | Todo el HUD (`HudKit`) |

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
| 2026-11-16 | Mixamo «Walking Backwards», «Left Strafe Walking», «Right Strafe Walking» (personaje Paladin J Nordstrom), bajadas por el autor | https://www.mixamo.com | Términos de Mixamo (ídem) | `Resources/Animaciones/MX_WalkBack.fbx`, `MX_StrafeLeft.fbx`, `MX_StrafeRight.fbx` (originales en `Descargas/Paladin J Nordstrom@...`); importación en `Editor/AnimationImport.cs` | Caminar atrás y de costado (2026-12-07) |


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


## Sonido (2026-11-28)
Bajado con la autorización general del autor para assets gratuitos de uso comercial (regla de `CLAUDE.md` desde el 2026-11-27). **Todo es CC0: ningún paquete obliga a dar crédito** (no hace falta pantalla de créditos por esto). Todo viene de OpenGameArt, descarga directa sin cuenta; la licencia se leyó en el campo «License(s)» de cada página el 2026-11-28. kenney.nl rechaza la descarga automática (403), así que los tres paquetes de Kenney se bajaron de su ficha de OpenGameArt (autor «Kenney», con su `license.txt` CC0 dentro del zip). Nada se escuchó: se eligió por nombre, duración y nivel.

Originales en `herramientas/blender/descargas/sonido/<carpeta>/` (fuera de git, unos 850 MB). `herramientas/sonido_armar.py` los recorta, normaliza y pasa a OGG (efectos en mono) en `Juego/Assets/Resources/Sonido/<grupo>/<clave>_<n>.ogg` (185 archivos, 19,6 MB); ahí está qué archivo de cada paquete va a cada clave. Los usa `Scripts/Game/GameAudio.cs`; los importa `Editor/SoundImport.cs`.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-11-28 | «Medieval: The Old Tower Inn» (RandomMind), bucle WAV | https://opengameart.org/content/medieval-the-old-tower-inn | CC0 | `.../sonido/randommind_old_tower_inn/` | Música del gremio (`music_guild`) |
| 2026-11-28 | «Medieval: Market Day» (RandomMind), bucle WAV | https://opengameart.org/content/medieval-market-day | CC0 | `.../sonido/randommind_market_day/` | Música del pueblo de día (`music_town`) |
| 2026-11-28 | «Fantasy: Rising Moon» (RandomMind), MP3 | https://opengameart.org/content/fantasy-rising-moon | CC0 | `.../sonido/randommind_rising_moon/` | Música de noche (`music_night`) |
| 2026-11-28 | «Medieval: Exploration» (RandomMind), WAV | https://opengameart.org/content/medieval-exploration | CC0 | `.../sonido/randommind_exploration/` | Música del bosque (`music_forest`) |
| 2026-11-28 | «Medieval: Battle» (RandomMind), WAV | https://opengameart.org/content/medieval-battle | CC0 | `.../sonido/randommind_battle/` | Música de combate (`music_combat`) |
| 2026-11-28 | «Dark Cavern Ambient» (Paul Wortmann), el OGG 002 | https://opengameart.org/content/dark-cavern-ambient | CC0 | `.../sonido/wortmann_dark_cavern/` | Música de cueva (`music_cave`) |
| 2026-11-28 | «Forgoten tomb ambience» (kindland), MP3 | https://opengameart.org/content/forgoten-tomb-ambience | CC0 | `.../sonido/kindland_forgotten_tomb/` | Música de cripta (`music_crypt`) |
| 2026-11-28 | «Determined Pursuit (epic orchestra loop)» (Emma_MA), WAV | https://opengameart.org/content/determined-pursuit-epic-orchestra-loop | CC0 | `.../sonido/emma_ma_determined_pursuit/` | Música de jefe (`music_boss`) |
| 2026-11-28 | «Crowded Pub» (Bobjt), el OGG de 2025 | https://opengameart.org/content/crowded-pub | CC0 | `.../sonido/bobjt_crowded_pub/` | Murmullo de taberna (`amb_tavern`) |
| 2026-11-28 | «Fireplace Sound loop» (PagDev) | https://opengameart.org/content/fireplace-sound-loop | CC0 | `.../sonido/pagdev_fireplace/` | Fuego (`amb_fire`) |
| 2026-11-28 | «Mild Wind Background Noise» (Bashar3A) | https://opengameart.org/content/mild-wind-background-noise | CC0 | `.../sonido/bashar3a_wind/` | Viento (`amb_wind`) |
| 2026-11-28 | «Ambient Bird Sounds» (isaiah658) | https://opengameart.org/content/ambient-bird-sounds | CC0 | `.../sonido/isaiah658_birds/` | Pájaros (`amb_birds`) |
| 2026-11-28 | «Dripping water loop» (qubodup) | https://opengameart.org/content/dripping-water-loop | CC0 | `.../sonido/qubodup_dripping/` | Goteo de cueva (`amb_cave`) |
| 2026-11-28 | «Swishes Sound Pack» (artisticdude), 13 WAV | https://opengameart.org/content/swishes-sound-pack | CC0 | `.../sonido/artisticdude_swishes/` | Silbido genérico de un golpe (`swing`) |
| 2026-11-28 | «RPG Sound Pack» (artisticdude), 96 WAV | https://opengameart.org/content/rpg-sound-pack | CC0 | `.../sonido/artisticdude_rpg_sound_pack/` | `swing_heavy`, `cast_mana`, `coins` |
| 2026-11-28 | «20 Sword Sound Effects (Attacks and Clashes)» (StarNinjas) | https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes | CC0 | `.../sonido/starninjas_swords/` | `swing_sword`, `parry` |
| 2026-11-28 | «10 Impact/Shield Blocks» (StarNinjas) | https://opengameart.org/content/10-impactshield-blocks | CC0 | `.../sonido/starninjas_shield_blocks/` | Bloqueo con escudo (`block`) |
| 2026-11-28 | «7 Eating Crunches» (StarNinjas) | https://opengameart.org/content/7-eating-crunches | CC0 | `.../sonido/starninjas_eating/` | Comer (`eat`) |
| 2026-11-28 | «Medieval sound effects - Weapon Textures» (MedicineStorm), dos 7z, WAV a 192 kHz | https://opengameart.org/content/medieval-sound-effects-weapon-textures | CC0 | `.../sonido/medicinestorm_weapon_textures/` | `swing_blade`, `swing_dagger`, `swing_axe`, `swing_spear`, `bow_draw`, `bow_release`, `crossbow_release` |
| 2026-11-28 | «Punch» (qubodup) | https://opengameart.org/content/punch | CC0 | `.../sonido/qubodup_punch/` | Golpe en carne (`hit_flesh`) |
| 2026-11-28 | «100 CC0 metal and wood SFX» (rubberduck) | https://opengameart.org/content/100-cc0-metal-and-wood-sfx | CC0 | `.../sonido/rubberduck_100_metal_wood/` | `hit_armour`, `arrow_hit`, `wood_chop` |
| 2026-11-28 | «80 CC0 RPG SFX» (rubberduck) | https://opengameart.org/content/80-cc0-rpg-sfx | CC0 | `.../sonido/rubberduck_80_rpg_sfx/` | `hit_slime`, `cast_fire`, `cast_mana` |
| 2026-11-28 | «Male Grunt/Yelling sounds» (HaelDB) | https://opengameart.org/content/male-gruntyelling-sounds | CC0 (la página ofrece CC0 u OGA-BY 3.0 a elección: se toma CC0) | `.../sonido/haeldb_yelling/` | `hurt`, `shout` |
| 2026-11-28 | «Fire Staff Sound Effects» (LEGIT Audio), el zip gratuito | https://opengameart.org/content/fire-staff-sound-effects | CC0 | `.../sonido/legit_audio_fire_staff/` | Impacto de fuego (`impact_fire`) |
| 2026-11-28 | «Ice spells» (bart) | https://opengameart.org/content/ice-spells | CC0 | `.../sonido/bart_ice_spells/` | `cast_ice`, `impact_ice` |
| 2026-11-28 | «Freeze Spell» (artisticdude) | https://opengameart.org/content/freeze-spell-0 | CC0 | `.../sonido/artisticdude_freeze/` | `cast_ice` |
| 2026-11-28 | «Misc SFX Pack» (Timopy) | https://opengameart.org/content/misc-sfx-pack | CC0 | `.../sonido/timopy_misc_sfx/` | `cast_lightning`, `impact_lightning`, `cast_light` |
| 2026-11-28 | «Electricity Game Sound Pack» (faxcorp), 6 de sus WAV | https://opengameart.org/content/electricity-game-sound-pack | CC0 | `.../sonido/faxcorp_electricity/` | `cast_lightning`, `impact_lightning` |
| 2026-11-28 | «3 dark magic spells» (qubodup) | https://opengameart.org/content/3-dark-magic-spells | CC0 | `.../sonido/qubodup_dark_magic/` | `cast_dark`, `impact_dark` |
| 2026-11-28 | «Magic Spell SFX» (JaggedStone), 7 OGG | https://opengameart.org/content/magic-spell-sfx | CC0 | `.../sonido/jaggedstone_magic_spell/` | `cast_light`, `impact_light`, `impact_mana` |
| 2026-11-28 | «Cure Magic» (Someoneman) | https://opengameart.org/content/cure-magic | CC0 | `.../sonido/someoneman_cure_magic/` | `heal`, `buff` |
| 2026-11-28 | «Different steps on wood, stone, leaves, gravel and mud» (TinyWorlds) | https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud | CC0 | `.../sonido/tinyworlds_different_steps/` | `step_wood`, `step_grass` |
| 2026-11-28 | «Fantozzi's Footsteps (Grass/Sand & Stone)» (qubodup) | https://opengameart.org/content/fantozzis-footsteps-grasssand-stone | CC0 | `.../sonido/qubodup_fantozzi_footsteps/` | `step_stone`, `step_dirt` |
| 2026-11-28 | «RPG Audio» de Kenney (publicado en OpenGameArt como «50 RPG sound effects») | https://opengameart.org/content/50-rpg-sound-effects | CC0 | `.../sonido/kenney_rpg_audio/` | `step_grass`, `coins`, `door_open`, `door_close`, `pickup`, `wood_chop` |
| 2026-11-28 | «Interface Sounds» (Kenney) | https://opengameart.org/content/interface-sounds | CC0 | `.../sonido/kenney_interface_sounds/` | `ui_click`, `ui_open`, `ui_close`, `ui_error` |
| 2026-11-28 | «Music Jingles» de Kenney («85 Short music jingles») | https://opengameart.org/content/85-short-music-jingles | CC0 | `.../sonido/kenney_music_jingles/` | `level_up`, `quest_accept`, `quest_complete`, `group_return` |
| 2026-11-28 | «Door Open, Door Close Set» (qubodup) | https://opengameart.org/content/door-open-door-close-set | CC0 | `.../sonido/qubodup_door_set/` | `door_open`, `door_close` |
| 2026-11-28 | «open chest SFX» (Oiboo) | https://opengameart.org/content/open-chest-sfx | CC0 | `.../sonido/oiboo_open_chest/` | Cofre (`chest`) |
| 2026-11-28 | «Mining sample» (jordan4ibanez) | https://opengameart.org/content/mining-sample | CC0 | `.../sonido/jordan4ibanez_mining/` | Pico en la veta (`mining`) |
| 2026-11-28 | «Liquid Bottle Drink Set» (qubodup) | https://opengameart.org/content/liquid-bottle-drink-set | CC0 | `.../sonido/qubodup_bottle_drink/` | Beber (`drink`) |
| 2026-12-07 | «Stream Sounds» (kurt), `stream1.ogg`: grabación real de un arroyo, 32 s | https://opengameart.org/content/stream-sounds | **CC-BY 3.0** (crédito: «Stream Sounds» by kurt, licensed under CC BY 3.0). Única excepción a «todo es CC0» de esta tabla | `.../sonido/kurt_stream/` | Río y arroyo (`amb_river`); reemplaza al bucle sintetizado, que al autor le sonaba feo. **Modificado**: recortado, nivelado y con la unión del bucle fundida (`sonido_armar.py`). El build copia este archivo como `CREDITOS.md` |

## Entorno de los encargos: bosque, pradera y sitios (2026-11-28)
Bajados sin aprobación por descarga (regla del 2026-11-27). Todo es de Poly Haven (https://polyhaven.com, por su API `api.polyhaven.com`), licencia **CC0**. Los originales (glTF 2k con sus mapas JPG 2k, más el mapa alfa PNG 2k que el glTF no trae) quedan en `herramientas/blender/descargas/entorno/` (fuera de git; los baja `herramientas/descargar_entorno.py`). Al juego no entra el escaneo: `herramientas/blender/entorno_vegetacion.py` arma de cada planta una malla liviana en `Resources/Terceros/Entorno/vegetacion/<nombre>/` (madera decimada con la corteza del escaneo, tarjetas de follaje renderizadas del propio escaneo en un atlas, y un cartel lejano), y `herramientas/pbr_edificios.py` empaqueta las superficies en `Resources/Terceros/Edificios/<id>/`.

| Fecha | Modelo (id) | Autor | Página | Licencia | Resolución | En el juego | Para qué |
|---|---|---|---|---|---|---|---|
| 2026-11-28 | «Fir Sapling» (`fir_sapling`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fir_sapling | CC0 | glTF 2k, mapas 2k | abeto_a, abeto_b | Abetos (coníferas del bosque) |
| 2026-11-28 | «Pine Sapling Small» (`pine_sapling_small`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/pine_sapling_small | CC0 | glTF 2k, mapas 2k | pino_a, pino_b | Pinos |
| 2026-11-28 | «Island Tree 01» (`island_tree_01`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/island_tree_01 | CC0 | glTF 2k, mapas 2k | arbol_a | Árbol de hoja ancha grande |
| 2026-11-28 | «Tree Small 02» (`tree_small_02`) | Rico Cilliers | https://polyhaven.com/a/tree_small_02 | CC0 | glTF 2k, mapas 2k | arbol_c | Árbol de hoja ancha |
| 2026-11-28 | «Island Tree 02» (`island_tree_02`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/island_tree_02 | CC0 | glTF 2k, mapas 2k | arbol_d | Árbol de hoja ancha de copa abierta |
| 2026-11-28 | «Searsia Lucida» (`searsia_lucida`) | James Ray Cock, Jenelle van Heerden | https://polyhaven.com/a/searsia_lucida | CC0 | glTF 2k, mapas 2k | matorral_a, arbusto_c, arbusto_d | Matorral alto de la espesura y arbustos |
| 2026-11-28 | «Searsia Burchellii» (`searsia_burchellii`) | James Ray Cock, Jenelle van Heerden | https://polyhaven.com/a/searsia_burchellii | CC0 | glTF 2k, mapas 2k | matorral_b | Matorral ancho de la espesura |
| 2026-11-28 | «Shrub 02» (`shrub_02`) | Rico Cilliers | https://polyhaven.com/a/shrub_02 | CC0 | glTF 2k, mapas 2k | arbusto_a, arbusto_b | Arbustos ralos del sotobosque |
| 2026-11-28 | «Wild Rooibos Bush» (`wild_rooibos_bush`) | James Ray Cock, Jenelle van Heerden | https://polyhaven.com/a/wild_rooibos_bush | CC0 | glTF 2k, mapas 2k | — | Probado y descartado: no trae mapa alfa y las hojas salen como tarjetas negras (queda en descargas) |
| 2026-11-28 | «Shrub 03» (`shrub_03`) | Rico Cilliers | https://polyhaven.com/a/shrub_03 | CC0 | glTF 2k, mapas 2k | mata | Matas bajas |
| 2026-11-28 | «Fern 02» (`fern_02`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fern_02 | CC0 | glTF 2k, mapas 2k | helecho_a, helecho_b | Helechos |
| 2026-11-28 | «Nettle Plant» (`nettle_plant`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/nettle_plant | CC0 | glTF 2k, mapas 2k | ortiga | Ortigas |
| 2026-11-28 | «Weed Plant 02» (`weed_plant_02`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/weed_plant_02 | CC0 | glTF 2k, mapas 2k | maleza | Maleza rastrera |
| 2026-11-28 | «Dandelion 01» (`dandelion_01`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/dandelion_01 | CC0 | glTF 2k, mapas 2k | diente_de_leon | Flores: diente de león |
| 2026-11-28 | «Flower Empodium» (`flower_empodium`) | Jenelle van Heerden, Rico Cilliers | https://polyhaven.com/a/flower_empodium | CC0 | glTF 2k, mapas 2k | flor_amarilla | Flores amarillas |
| 2026-11-28 | «Flower Ursinia» (`flower_ursinia`) | Jenelle van Heerden, Rico Cilliers | https://polyhaven.com/a/flower_ursinia | CC0 | glTF 2k, mapas 2k | flor_margarita | Flores tipo margarita |
| 2026-11-28 | «Periwinkle Plant» (`periwinkle_plant`) | Amal Kumar | https://polyhaven.com/a/periwinkle_plant | CC0 | glTF 2k, mapas 2k | flor_violeta | Flores violetas |
| 2026-11-28 | «Grass Medium 01» (`grass_medium_01`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/grass_medium_01 | CC0 | glTF 2k, mapas 2k | pasto_a, pasto_alto | Matas de pasto y la hierba alta que oculta |
| 2026-11-28 | «Grass Medium 02» (`grass_medium_02`) | Rico Cilliers | https://polyhaven.com/a/grass_medium_02 | CC0 | glTF 2k, mapas 2k | pasto_b | Matas de pasto |
| 2026-11-28 | «Dead Tree Trunk» (`dead_tree_trunk`) | Rob Tuytel | https://polyhaven.com/a/dead_tree_trunk | CC0 | glTF 2k, mapas 2k | tronco_a | Tronco caído |
| 2026-11-28 | «Dead Tree Trunk 02» (`dead_tree_trunk_02`) | Jenelle van Heerden, Rico Cilliers | https://polyhaven.com/a/dead_tree_trunk_02 | CC0 | glTF 2k, mapas 2k | tronco_b | Tronco caído grueso |
| 2026-11-28 | «Tree Stump 01» (`tree_stump_01`) | Rob Tuytel | https://polyhaven.com/a/tree_stump_01 | CC0 | glTF 2k, mapas 2k | tocon_a | Tocón (también el de un árbol talado) |
| 2026-11-28 | «Tree Stump 02» (`tree_stump_02`) | Rob Tuytel | https://polyhaven.com/a/tree_stump_02 | CC0 | glTF 2k, mapas 2k | tocon_b | Tocón (también el de un árbol talado) |
| 2026-11-28 | «Dry Branches Medium 01» (`dry_branches_medium_01`) | Rico Cilliers | https://polyhaven.com/a/dry_branches_medium_01 | CC0 | glTF 2k, mapas 2k | ramas_secas | Ramas secas en el suelo |
| 2026-11-28 | «Island Tree 03» (`island_tree_03`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/island_tree_03 | CC0 | glTF 2k, mapas 2k | — | Probado y descartado: el tronco va tumbado y cruzaría los caminos (queda en descargas) |
| 2026-11-28 | «Shrub 04» (`shrub_04`) | Rico Cilliers | https://polyhaven.com/a/shrub_04 | CC0 | glTF 2k, mapas 2k | — | Sin uso todavía (queda en descargas) |
| 2026-11-28 | «Shrub Sorrel 01» (`shrub_sorrel_01`) | Rico Cilliers | https://polyhaven.com/a/shrub_sorrel_01 | CC0 | glTF 2k, mapas 2k | — | Sin uso todavía (queda en descargas) |
| 2026-11-28 | «Flower Gazania» (`flower_gazania`) | James Ray Cock, Jenelle van Heerden | https://polyhaven.com/a/flower_gazania | CC0 | glTF 2k, mapas 2k | — | Sin uso todavía (queda en descargas) |
| 2026-11-28 | «Grass Bermuda 01» (`grass_bermuda_01`) | Rico Cilliers | https://polyhaven.com/a/grass_bermuda_01 | CC0 | glTF 2k, mapas 2k | — | Sin uso todavía (queda en descargas) |

| Fecha | Textura (id) | Autor | Página | Licencia | Resolución | Para qué |
|---|---|---|---|---|---|---|
| 2026-11-28 | «Forest Ground 04» (`forest_ground_04`) | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/forest_ground_04 | CC0 | 2k (color, normal OpenGL, rugosidad, AO) | Suelo de bosque (espesura y arboleda) |
| 2026-11-28 | «Brown Mud 03» (`brown_mud_03`) | Rob Tuytel | https://polyhaven.com/a/brown_mud_03 | CC0 | 2k (color, normal OpenGL, rugosidad, AO) | Barro de orillas y lecho de arroyos |
| 2026-11-28 | «Sparse Grass» (`sparse_grass`) | Amal Kumar | https://polyhaven.com/a/sparse_grass | CC0 | 2k (color, normal OpenGL, rugosidad, AO) | Pasto de la pradera |
| 2026-11-28 | «Mossy Stone Wall» (`mossy_stone_wall`) | Amal Kumar | https://polyhaven.com/a/mossy_stone_wall | CC0 | 2k (color, normal OpenGL, rugosidad, AO) | Muros con musgo de las ruinas (`Furniture.MossyMasonry`) |
| 2026-11-28 | «Pine Bark» (`pine_bark`) | Dimitrios Savva | https://polyhaven.com/a/pine_bark | CC0 | 2k (color, normal OpenGL, rugosidad, AO) | Corteza de pino de los troncos hechos por código (`Furniture.PineBark`) |
| 2026-11-28 | «Wood Trunk Wall» (`wood_trunk_wall`) | Amal Kumar | https://polyhaven.com/a/wood_trunk_wall | CC0 | 2k (color, normal OpenGL, rugosidad, AO) | Sin uso todavía (queda en descargas) |

Sin descarga nueva: las rocas sueltas `roca_a`, `roca_b` y `roca_c` salen decimadas de `rock_07`, `rock_09` y `boulder_01`, y la roca de riscos y piedras hechas por código (`Furniture.Rock`) del juego `mossy_rock`; los cuatro ya están en `Resources/Terceros/Cueva/` (ver su `LEEME.md`, CC0). El pasto del bosque y la tierra de los caminos usan `leafy_grass` y `dirt_floor`, de los edificios.

## Objetos escaneados de bosque, pradera y cripta (2026-11-30)
Pedido del autor («mejora todos esos encargos con buenas texturas 2K», «no puede haber dos tipos de gráficos»). Poly Haven publica todo como CC0: uso comercial libre, sin crédito. Originales en `herramientas/blender/descargas/props/` (fuera de git), bajados desde la API (dl.polyhaven.org); `herramientas/pbr_props.py` los copia a `Resources/Terceros/Props/<id>/` (FBX 2k, color, normal OpenGL y máscara metal/lisura).

| Fecha | Recurso | Origen | Licencia | Para qué |
|---|---|---|---|---|
| 2026-11-30 | wooden_crate_01, wooden_crate_02 | https://polyhaven.com/a/wooden_crate_01 , /wooden_crate_02 | CC0 | Cajas y arcones |
| 2026-11-30 | wine_barrel_01 | https://polyhaven.com/a/wine_barrel_01 | CC0 | Barriles |
| 2026-11-30 | wooden_bucket_01 | https://polyhaven.com/a/wooden_bucket_01 | CC0 | Balde del pozo |
| 2026-11-30 | stone_fire_pit | https://polyhaven.com/a/stone_fire_pit | CC0 | Aro de piedras de fogatas |
| 2026-11-30 | treasure_chest | https://polyhaven.com/a/treasure_chest | CC0 | Reliquia familiar |
| 2026-11-30 | wicker_basket_02 | https://polyhaven.com/a/wicker_basket_02 | CC0 | Canasta de hierbas |
| 2026-11-30 | wooden_axe_03 | https://polyhaven.com/a/wooden_axe_03 | CC0 | Hacha del tajo |
| 2026-11-30 | hessian_230 (ya listado arriba, ahora también en el escenario) | https://polyhaven.com/a/hessian_230 | CC0 | Lona de carpas, carreta y sacos (`Edificios/hessian_230`) |

## Goblin (2026-12-06)
Elegido por el autor el 2026-11-30 (`docs/investigacion/criaturas_candidatas.md`, n.º 1). **CC-BY 4.0: hay que nombrar al autor en los créditos del juego.** Original en `herramientas/blender/descargas/goblin_bagatir/` (fuera de git).

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-12-06 | «Goblin» de C. Anastasiadis (@bagatir): FBX original con malla de 20 300 triángulos, esqueleto de 37 huesos, 10 animaciones (reposo, caminar, correr, ataques a una mano, a dos y con dos armas, agacharse, salto, muerte) y texturas pintadas a mano | https://sketchfab.com/3d-models/goblin-be36443ae66e487aaca4f84c014bff5a | CC-BY 4.0 (crédito: «Goblin» by C. Anastasiadis, licensed under CC BY 4.0) | `herramientas/blender/descargas/goblin_bagatir/` | Forma, esqueleto y tomas del goblin (`Resources/Personajes/goblin.fbx`, `Resources/Animaciones/goblin/`); de las texturas, los mapas normales y los valores en gris (`Resources/Personajes/goblin/`). **Modificado** (lo pide CC-BY): huesos renombrados, pose T, 8 claves de forma nuevas, tomas rehorneadas a 30 fps, color pintado reemplazado por tinte y veta escaneada (`herramientas/blender/goblin_unity.py`, `goblin_texturas.py`). El build copia este archivo como `CREDITOS.md` |

## ambientCG (segunda fuente fija de texturas, 2026-12-07)

Pedido del autor: «Sí, sumala» (2026-12-07, tras `docs/investigacion/texturas_fuentes.md`). Licencia **CC0 1.0** (https://docs.ambientcg.com/license/): uso comercial libre, sin crédito obligatorio. Los baja `herramientas/descargar_ambientcg.py` en 2K JPG a `herramientas/blender/descargas/polyhaven/` (fuera de git) con el mismo formato de nombres que Poly Haven (`acg_<id>_albedo_2k.jpg`, `_nor_gl_2k.jpg`, `_rough_2k.jpg`, `_ao_2k.jpg`). Ninguna entró al juego todavía.

| Fecha | Recurso | Origen | Licencia | Dónde está | Para qué |
|---|---|---|---|---|---|
| 2026-12-07 | ambientCG «Fabric019» (lana blanca tejida): color, rugosidad y normal OpenGL | https://ambientcg.com/view?id=Fabric019 | CC0 1.0 | `.../polyhaven/acg_fabric019_*_2k.jpg` (fuera de git) | Prueba del script; sin uso |
| 2026-12-07 | ambientCG «Fabric036» (tela lisa de trama fina): color, rugosidad, normal OpenGL y oclusión | https://ambientcg.com/view?id=Fabric036 | CC0 1.0 | `.../polyhaven/acg_fabric036_*_2k.jpg` (fuera de git) | Comparación con el lino de la túnica de la Custodia |
| 2026-12-07 | Poly Haven «Brown Leather» (Rob Tuytel): color, rugosidad, normal OpenGL y oclusión, 2k | https://polyhaven.com/a/brown_leather | CC0 | `herramientas/blender/descargas/edificios/brown_leather/` → `Resources/Terceros/Edificios/brown_leather/` (`pbr_edificios.py`) | Cuero de muebles: tapas de libros y el escritorio del Jefe (`Furniture.Hide`, «Cuero») |
