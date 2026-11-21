# Investigación: pelo largo anime y técnicas (2026-11-21)

Hecha solo con búsqueda web. **Muchos sitios bloquearon la lectura directa** (OpenGameArt, la ayuda de pixiv, Sketchfab y Booth en parte dan 403/404), así que lo marcado "no verificado" hay que mirarlo a mano antes de descargar. Nada se descargó.

## 1. Mallas de pelo largo y modelos VRoid CC0

| Nombre | Enlace | Licencia verificada | Qué trae | Encaje | Trabajo |
|---|---|---|---|---|---|
| VRoid Studio CC0 models (8 que ya tenemos + Darkness) | https://opengameart.org/content/vroid-studio-cc0-models | Parcial: la búsqueda cita la página ("liberados explícitamente por VRoid bajo CC0", exportados de VRoid Studio 0.14.0, incluye AvatarSample_D_Darkness y muestras de pelo). No pude abrir la página (403). Licencia: https://creativecommons.org/publicdomain/zero/1.0/ | Cuerpos, bases y pelos de muestra | Ya usados; ninguno pasa los hombros | Ninguno |
| Sendagaya Shibu / Sendagaya Shino / Sakurada Fumiriya / Darkness antiguo (archivos .vroid) | https://booth.pm/en/items/3094418 | Parcial: el vendedor dice "全モデルはCC0です" y que salen de las páginas oficiales de VRoid. Es un tercero que los redistribuye; no pude abrir la FAQ oficial de pixiv (404/403), así que **no confirmado por pixiv** | 4 modelos + presets de pelo (preset901-904) + texturas, guardados con versiones beta | Shino y Sakurada pueden tener pelo más largo (no confirmado); hay que abrirlos en VRoid Studio y exportar VRM | Abrir en VRoid Studio (puede dar problema de versión), exportar y extraer el pelo. Riesgo: el archivo es una copia de tercero que pixiv dejó de distribuir |
| AvatarSample_A / B / C | (FAQ de pixiv) | **No**: un README de GitHub los pone aparte, "con condiciones de uso" propias, y no son CC0 | Modelos oficiales de muestra | Descartar salvo leer las condiciones | Ninguno |
| Tiko, Toon Dread Ponytail | https://endthegame.itch.io/toon-ponytail-dreadlock-set | Sí en la página ("CC0 free to use in any project", sin IA; Tiko confirmó en comentarios uso en juegos). Sin texto de licencia enlazado | Coleta de rastas toon, 88k tris, FBX/Blender | Estilo toon, no anime; 88k tris es excesivo | Reducir mucho; sirve como referencia, no como peinado base |
| Micket, Long hairstyle for male model | https://opengameart.org/node/17098 | Sí según la búsqueda (CC0, 253 tris); página no abierta | Pelo largo masculino de baja poli | Es pelo largo, pero de estilo antiguo, simple | Rediseñar textura/sombreado; sirve de forma base |
| PINKCANNON, Tiby | https://opengameart.org/content/tiby-3d-rigged-model | CC0 según la búsqueda; página no abierta (403) | Avatar toon con versiones de pelo largo y corto, FBX/blend | Cabeza no compatible con VRoid | Extraer solo la malla de pelo y ajustarla |
| Sketchfab (filtro CC0 + descargable) | https://sketchfab.com/features/free-3d-models | No: la búsqueda no encontró ningún pelo largo anime CC0 claro | Pocos resultados | Hay que filtrar a mano; revisar también la marca NoAI | Búsqueda manual |
| CGTrader / Superhive / Booth "Breeze Twintails" | https://booth.pm/en/items/8197625 | Sí, pero **no sirven**: licencia royalty-free o uso solo en avatares, y Booth prohíbe redistribuir los archivos | Pelos largos anime | Redistribuir dentro del build equivale a redistribuir el archivo: no | Descartados |
| Itch "limitation" hair pack | https://limitation.itch.io/hair-style-character-01 | Sí, es personalizada: permite uso comercial pero **prohíbe distribuir como archivos sueltos** | Pelos | Dentro de un juego es dudoso; el creador de personajes lo expone | Preguntar al autor; si no, descartar |

Sin resultados útiles: Poly Haven, Quaternius, Kenney, BlendSwap, OGA fuera de lo citado y VRoid Hub (no se pudo comprobar CC0 modelo por modelo).

## 2. Técnicas gratis para Unity URP

| Tema | Enlace | Licencia verificada | Qué aporta | Trabajo |
|---|---|---|---|---|
| Spring bones, UniVRM | https://github.com/vrm-c/UniVRM | Sí, MIT (VRM Consortium 2020 + MToon 2018): https://raw.githubusercontent.com/vrm-c/UniVRM/master/LICENSE.txt. Hay que conservar el aviso de copyright | Algoritmo VRMSpringBone: stiffness, drag, gravity, colliders esféricos, longitud de hueso fija | Reimplementar en C# propio (no copiar código) o copiar con aviso. No pude leer el fuente (404 en la ruta que probé); buscar la ruta actual en el repo |
| Explicación del algoritmo | https://vrm.dev/en/api/spring/spring_and_scaling | Doc de VRM, no es código | Cadena resuelta de raíz a punta, cada joint a distancia de hueso fija (sin estirarse), una cadena por trabajo en paralelo; solo escala uniforme soportada | Escribir el Verlet propio, escalar longitudes de hueso al cambiar el largo |
| Colliders | https://dwango.github.io/en/vrm/univrm/components/univrm_secondary | Doc | Grupos de colliders en cabeza/cuello/hombros para que el pelo no atraviese | Esferas en `Head`, `Neck`, `UpperChest`, hombros |
| Anillo de ángel / Unity Toon Shader | https://docs.unity3d.com/Packages/com.unity.toonshader@0.13/manual/AngelRing.html | No verificada (paquete de Unity, licencia propia; no es MIT) | Proyección del anillo fija respecto a la cámara | Solo como referencia conceptual; no integrar el paquete |
| URPSimpleGenshinShaders | https://github.com/NoiRC256/URPSimpleGenshinShaders | MIT según el repo, **pero** la página dice que el anillo de ángel y el especular GGX fueron quitados del ejemplo | Sombra de cara, contorno | Solo sirve para la sombra; el anillo hay que escribirlo |
| Backlace | https://github.com/kleineluka/backlace | Dudosa (README dice MIT, un espejo dice "other"); apunta a BiRP/VRChat | Anillo de ángel, ramp | Referencia solamente |
| Kajiya-Kay / URP | https://www.Github.com/UnityTechnologies/URP-Defender-Character-Demo | No verificada | Demo con pelo Marschner y anisotrópico | Mirar la técnica; escribir la nuestra (son ~20 líneas de HLSL: tangente del pelo, desplazamiento por ruido, dos picos) |

Las técnicas (Kajiya-Kay, anillo con normales proyectadas, rampa de sombra, alpha-to-coverage) son públicas y se pueden reescribir sin licencia.

## 3. Recomendaciones

1. **No depender de descargas para el largo.** El camino más limpio legalmente: generar nosotros tarjetas de pelo largo en Blender (skill `blender-hair-grooming`: guías y atlas de mechones) pesadas a cadenas de huesos `J_Sec_Hair*`, sin dudas de licencia y con la cabeza VRoid exacta.
2. **Alargar lo que ya tenemos** con huesos: extender las cadenas de los 8 pelos CC0 (más segmentos de hueso o escala de la cadena) y completar con tarjetas extra. Los controles de largo salen casi gratis si ya hay cadenas.
3. **Reimplementar spring bones propios** al estilo UniVRM (MIT): Verlet, stiffness/drag/gravity, restricción de longitud, esferas en cabeza/cuello/hombros; escala uniforme por defecto, y el slider de largo cambia la longitud de hueso, no la escala no uniforme.
4. **Escribir un shader propio** para pelo: rampa de sombra, banda de "anillo de ángel" proyectada desde la cámara, un pico Kajiya-Kay, y alpha-to-coverage o recorte con dither en las tarjetas (MSAA activo en URP).
5. **Si se quiere más muestras CC0**: Sakurada Fumiriya y Sendagaya Shino. Pero la fuente es una copia de Booth no confirmada por pixiv y el aviso sobre apps que generan modelos con piezas de VRoid sigue siendo zona gris: pedir al autor que decida y anotarlo en `Juego/Assets/Terceros/LEEME.md`.

## Corrección (2026-11-21, verificado a mano en el navegador)
pixiv sí confirma CC0 en sus propias páginas: **Sendagaya Shino** (https://vroid.pixiv.help/hc/en-us/articles/360013482714, «long, straight hair», la que muestra el movimiento del pelo) y **Sakurada Fumiriya** (https://vroid.pixiv.help/hc/en-us/articles/360014788554, hombre, pelo «semi-long» rubio). Están en la misma página de OpenGameArt de donde salieron los demás (`sendagaya_shino.zip` 11,7 MB, `sakurada_fumiriya.zip` 15,9 MB). Son los primeros pelos largos con licencia segura: uno largo de mujer y uno semilargo de hombre. Descarga pendiente de aprobación del autor.
