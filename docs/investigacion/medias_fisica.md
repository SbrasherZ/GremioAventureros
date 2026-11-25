# Medias con física realista: estirar, apretar, arrugar (propuesta, 2026-11-24)

Pedido del autor: «pull stretch explore realistic stocking physics in unity». Estado (2026-11-25): el autor aprobó la tanda 1 y se construyó, con banda de malla real, brillo y tejido sumados a su pedido (ver `DECISIONES.md` 2026-11-25). Las tandas 2 (elegir medias y largo en el inventario) y 3 (arrugas por ángulo) siguen sin hacer.

## 1. Qué hace una media real sobre un cuerpo que se mueve

| Efecto | Dónde | Cuándo | Qué se ve |
|---|---|---|---|
| **Estirado** | rótula, frente del muslo al sentarse, talón y empeine | rodilla doblada, cadera flexionada, pie en punta | el tejido se abre: más piel a la vista, color más claro (una media fina de 15 den doblada a 90° se ve casi transparente sobre la rótula) |
| **Densidad por ángulo** | contorno de la pierna | siempre | en el borde de la silueta se mira el tejido de costado: más oscuro y opaco que en el centro. Es *el* rasgo que hace leer «media fina» y no «pierna pintada» |
| **Banda que aprieta** | borde de arriba (muslo en la de muslo, pantorrilla en la de colegiala) | siempre; más con muslo grueso y al sentarse (el muslo se ensancha) | un surco de 1-3 mm bajo la banda y un rollito de carne de 1-2 mm justo arriba |
| **Comprimido / arrugas** | corva, tobillo, frente del tobillo | rodilla y tobillo doblados | arrugas finas horizontales; el tejido junta color (más oscuro) |
| **Flojo** | tobillo y rodilla en medias holgadas (*slouch*, lana gruesa) | con el tiempo, al correr | la media baja, se amontona en el tobillo, la banda resbala; el personaje se la sube (gesto) |

## 2. Lo que ya hay (leído en el código)

- **`medias_f`** (`herramientas/blender/femenina_faldas.py`, `medias()`): copia de la piel de la pierna, cortada abajo en z 0,28 (dentro de la greba) y arriba en 0,69-0,76 por semilla; holgura 1,0 mm, grosor 1,2 mm (`harden`), banda de 2,4 cm alzada 1,2 mm, labios enrollados; pesos y claves del cuerpo (`fp.copy_keys`). 8.500-8.900 triángulos. Solo sale con la falda corta y si quedan ≥ 4,5 cm de muslo desnudo (`ZETTAI`) y ≥ 2,5 cm sobre la bota (`BOOT_SHOW`). Choques: 0-2 vértices en el cuerpo; 207 caras de la falda en la pose sentada. La altura está **horneada**: cambiar el largo es otro FBX.
- **Claves por ángulo**: `HeavyArmour.DriveSitKeys` (cada `LateUpdate`) maneja `Sit_L/R` con `clamp01((flex − 35°) / (90° − 35°))` del muslo en el espacio de Hips y `Knee_L/R` con `(1 − cos rodilla) / (1 − cos 90°)`; Blender lo repite en `femenina_piernas.drive_sit_keys`. `SyncShapes` copia por nombre los pesos del cuerpo a cada pieza (claves del creador y cadena `Bust_*`). Es exactamente el molde para manejar cualquier efecto por ángulo.
- **El shader de piel ya pinta ropa**: `AnimeToon.shader` tiene `_PaintOn` con zonas (torso, brazo, pierna) y la pierna usa `t.z` = altura de 0 (suelo) a 1 (cadera) de cada vértice, que `HumanBody` calcula al cargar el cuerpo (`SetUVs(3, paintUvs)`), más la posición de reposo en UV4 (`bindPos`, para el ruido de la piel). `_BootTop` ya corta la bota a una altura que es un número. Pasadas: `UniversalForward`, `SRPDefaultUnlit` (contorno), `ShadowCaster`.
- **Física del cuerpo** (decisión 2026-11-23): resortes en vivo en pecho, glúteos, **muslos** y panza; los muslos necesitan huesos nuevos en `personajes_vroid.py`. Una media de malla tendrá que llevar los pesos de esos huesos o el muslo rebota y la media no.
- **Cloth** (§18-19 del libro): solo en lo que cuelga; solver 480 Hz, colisionadores cápsula de mediana de piel + 1 cm.
- **Decisiones**: medias con las botas, largo elegible y ajustable en el inventario (2026-11-21); brocado oscuro para medias largas y pantimedias Raras o más (2026-11-22); la corva del kit de placas se tapa con cota de malla, no con medias (2026-11-23).

## 3. Técnicas posibles

### A. Cloth de Unity (como las faldas) — **no sirve para una prenda ajustada**
- Una media no cuelga: todo vértice está pegado a la piel (`libre` 0 en todo). Con `maxDistance` 0 Cloth no simula nada y cuesta igual; con algo de libertad la media se separa o se hunde, porque las cápsulas son la mediana de la piel ± 1 cm y la media tiene 1 mm de holgura (atravesaría la rodilla y flotaría sobre la pantorrilla a la vez).
- Cloth no estira la textura ni sabe de «tejido abierto»: estirado solo cambia posiciones.
- Costo: ~9.000 vértices por pierna a 480 Hz, peor que una falda. Para 10 mujeres, varios ms.
- Solo tendría sentido para una media **floja** amontonada en el tobillo, y ahí una clave de forma es más barata y controlable.

### B. Claves de forma por ángulo (como `Sit_`/`Knee_`)
- Claves en la malla de la media: `Calcetin_Knee` (arrugas de la corva a 90°), `Banda_Squeeze` (la banda se hunde al sentarse), `Slouch` (media que bajó). Se manejan en `DriveSitKeys` con el mismo patrón.
- Pro: barato en la GPU (una clave más en el *skinning*), se ve igual en Blender y Unity, la prueba de choques de Blender ya existe.
- Contra: no cambia la transparencia; cada largo de media es otra malla con otras claves; la geometría de arrugas pide malla fina (más triángulos) y se ve recortada en el estilo toon.

### C. Sombreador que cambia densidad y transparencia con el estiramiento — **lo que más se nota**
Dos maneras de saber cuánto se estira cada punto:
1. **Horneado por pose** (recomendado): una vez por sexo, al armar la malla pintada (`HumanBody`, junto a `paintUvs`), poner el esqueleto en rodilla 90°, cadera 90° y tobillo en punta, hornear (`BakeMesh`) y medir por vértice cuánto crecen sus aristas respecto del reposo → `UV5` = (rodilla, cadera, tobillo, compresión de la corva). En el juego el shader recibe por personaje cuatro números por lado, con las mismas curvas que `Knee_` y `Sit_`: `estirado = Σ máscara × peso del ángulo`. Costo: unas 10 instrucciones por píxel; en la CPU, 6 `SetFloat` por personaje por cuadro.
2. **Por vértice en vivo** (shader de cómputo que compara aristas del *skinning* de la GPU con el reposo): exacto en cualquier pose y con los rebotes, pero pide adyacencia, `GetVertexBuffer`, un pase de cómputo por personaje (~0,05-0,1 ms cada uno) y no anda en gráficos bajos viejos. Demasiado para lo que gana.
- El **grosor del creador** (`Thighs_Thick`, `Weight_Heavy`) estira toda la media: el shader suma `peso de la clave × máscara del muslo` (los pesos ya llegan al material). Muslo grueso = media más clara y banda que aprieta más.
- La **densidad por ángulo** (borde de la silueta más oscuro) es una línea de fresnel: `opacidad = lerp(base, 1, (1 − N·V)^p)`.
- La transparencia es **mezcla de colores** sobre la piel (piel → color de media), no transparencia real: sin orden de dibujo, sin sombras raras.

### D. Banda que aprieta: surco y rollito
- **Clave del cuerpo** (`Banda_*`): una por altura posible. Con largo ajustable en el inventario harían falta muchas (una cadena como `Bust_*`): mucha memoria y trabajo en Blender por algo de 2 mm.
- **Desplazamiento en el vertex shader de la piel** (recomendado): con `t.z` ya calculado, mover la piel por su normal `−surco` justo bajo la altura de arriba y `+rollito` en el centímetro de encima (curva suave, ancho por la banda), escalado por el grosor del muslo y por el peso de `Sit_`. Sirve para cualquier altura (muslo, rodilla, pantorrilla) y para pantimedias en la cintura. Tiene que ir igual en las tres pasadas (normal, contorno y sombra) para que la silueta y la sombra coincidan. Costo: ~12 instrucciones por vértice del cuerpo.
- Con una media de malla, la banda de la malla tiene que caer en el surco (otra cosa que alinear); con la media pintada coincide sola.

### E. Mapas de normales de compresión por ángulo
- Dos mapas chicos que se repiten (arrugas horizontales finas; tejido), aplicados con la posición de reposo (`bindPos`, como el ruido de piel), mezclados por `máscara de compresión × ángulo` en la corva y el tobillo.
- En toon conviene suave: que oscurezca líneas, no relieve fotográfico. Solo en gráficos medio y alto.
- Mapas: generados por código (rayas con ruido) o CC0 (cada descarga la aprueba el autor).

### F. Media **pintada en la piel** en vez de malla
La pregunta de fondo: ¿la media es una malla encima (`medias_f`) o una capa del shader de piel (como `_BootTop`)?

| | Malla (`medias_f`) | Pintada en `AnimeToon` |
|---|---|---|
| Largo ajustable en el inventario | otra malla, o recorte por altura en el shader | un número (`_StockingTop`), gratis |
| Sigue claves, busto, resortes de muslo | copiar claves y pesos de huesos nuevos | sola (es la piel) |
| Choques con la piel | 0-2 vértices hoy; con resortes, a medir | imposibles |
| Estirado / transparencia | igual hay que escribir el shader | mismo shader |
| Banda con relieve real, labio enrollado | sí (1,2 mm, casi invisible de lejos) | surco del cuerpo + línea de borde pintada |
| Brocado, encaje, tejido grueso | sí | con textura en `bindPos`; el encaje calado sí, el relieve grueso no |
| Media floja, amontonada | sí (clave `Slouch`) | no |
| Costo | ~9.000 triángulos con *skinning* y todas las claves por personaje | ~30 instrucciones por píxel de pierna |

## 4. Recomendación

**Empezar por la media pintada en la piel con estirado por ángulo (F + C1 + fresnel), y en la misma tanda el surco de la banda (D en el vertex shader).** Es lo que más se ve, cubre todos los largos de la decisión del 2026-11-21 (larga, corta, de muslo, de colegiala, pantimedia completa) con un número, el largo se ajusta en el inventario sin mallas nuevas, sigue a los resortes de muslo que vienen y no puede atravesar nada.

`medias_f` no se tira (regla de no descartar variantes): queda para las medias gruesas o con relieve de rareza alta y para la futura media floja con clave `Slouch`. Las arrugas (E) van en una segunda tanda, después de ver la primera.

Ejemplo de cómo se vería una media de muslo, 20 den, negra:
- De pie: piel apenas a la vista en el centro de la pierna, borde de la silueta casi negro, surco de 1,5 mm bajo la banda.
- Rodilla a 90°: la rótula se aclara (opacidad 0,75 → ~0,35); el resto igual.
- Sentada con `Thighs_Thick` al 100: el frente del muslo más claro, el surco a 2,5 mm y el rollito arriba se nota de perfil.
- Inventario: barra «Largo» de tobillo a muslo alto; el surco se mueve con ella.

### Números iniciales (constantes con nombre, a afinar con el autor)
- `StockingSheerBase` por tipo: 15 den 0,45; 20 den 0,6; 40 den 0,8; 60+ den y colegiala 1,0 (opaca).
- `StockingStretchSheer` 0,6 (cuánto aclara el estirado máximo medido).
- `StockingEdgeDensityPower` 3 (fresnel).
- `BandDentDepth` 0,0015 m (+0,001 con muslo grueso), `BandBulge` 0,0012 m, `BandWidth` 0,024 m (la de `medias_f`).
- Curvas de ángulo: las de `Knee_` (1 − cos) y `Sit_` (35° a 90°).

### Qué prueba que anda (como el libro §19)
A 30, 60 y 144 fps con el paso de física igual al cuadro, caminando, corriendo, en dash, sentada en silla y en seiza:
1. **Sin retraso**: el estirado que recibe el shader en cada cuadro es el del ángulo de ese cuadro (diferencia 0 con `KneeFlex`/`ThighFlex` medidos en `LateUpdate`).
2. **Piel donde no debe**: con una media opaca, contar píxeles con color de piel bajo el borde de arriba en una captura de las piernas: 0.
3. **Surco en su lugar**: altura del surco = altura elegida ± 2 mm con `Thighs_Thick`, `Weight_Heavy` en 0 y 100 y en el pico del rebote del muslo.
4. **Sombra = silueta**: la sombra del muslo con surco no deja una línea clara (pasada `ShadowCaster` con el mismo desplazamiento).
5. **Seiza**: rodilla a ~150°, el estirado topado (sin piel blanca quemada).
6. **Costo**: 10 mujeres en pantalla, tiempo de cuadro antes y después; meta < 0,1 ms.
7. Capturas: rodilla 0/45/90/seiza, perfil de la banda con muslo 0 y 100, de colegiala y pantimedia.

### Costo estimado de construirlo
- Tanda 1 (shader de media + estirado + fresnel + surco, máscaras horneadas en `HumanBody`, propiedades en `PaintedOutfit`/`HumanBody`, pruebas y capturas): una sesión de código, ~300-400 líneas entre shader, C# y pruebas. Sin Blender.
- Tanda 2 (elegir media al poner botas y barra de largo en el inventario): datos en `Core` (tipo, largo, color por calzado), **sube la versión del guardado** con migración. Media sesión.
- Tanda 3 (arrugas por ángulo, mapas de normales): media sesión; mapas por código o CC0 aprobado.
- En el juego: < 0,1 ms por cuadro para 10 personajes (estimado, sin medir). La malla `medias_f` cuesta más que esto y hoy no tiene estirado.

### Riesgos y límites
- La media pintada no tiene silueta propia: de muy cerca una media gruesa se ve «pintada». Para eso queda `medias_f`.
- Bajo una greba o bota de placa la media no se ve; no gastar shader ahí (corta en `_BootTop`).
- Las máscaras horneadas son de rodilla, cadera y tobillo: un rebote del muslo no cambia el estirado (solo mueve la piel); está bien para el estilo.
- La corva del kit de placas sigue con su cota de malla (decisión 2026-11-23); la media pintada no la reemplaza.

## 5. Herramientas externas que pidió el autor (leídas por un subagente, 2026-11-24)

### Genies Art Forge SDK (Asset Store 363056) — **no**
- Qué es: herramienta gratis del editor (Genies Inc.) que genera prendas 3D desde un texto o una imagen (remera, pantalón, buzo, faldas, calzado…) y las engancha a **los avatares de Genies** con su Avatar SDK.
- Pide cuenta de desarrollador y credenciales del servicio; la generación parece correr en sus servidores (no se confirmó dónde). Licencia «no estándar» que no se pudo leer: no está claro de quién es lo generado.
- Solo URP; publicado para Unity 2022.3 y 6000.0/6000.3, no para la 6000.5. Cuerpos propios: «en el futuro», sin fecha.
- Para nosotros: no estira ni comprime (malla quieta), no se ajusta a `humano_f`, es un paquete nuevo con nube y licencia dudosa. Como mucho, ideas de forma.

### EL4CTEO `blender-skills` / `blender-clothing` (github.com/EL4CTEO/blender-skills) — **nada nuevo para medias**
- Qué es: colección MIT de 28 *skills* de texto para Claude Code, para Blender 5.2 o más nuevo. Sin servicio detrás.
- Enseña: prenda ajustada = banda de la piel empujada por la normal (5-10 mm de holgura en ropa ajustada) + grosor; ropa suelta con patrones y simulación; pesos por Data Transfer; claves del cuerpo con Surface Deform; prueba de vértices que salen con rayos.
- Es lo mismo que ya hace nuestro kit (`medias()` copia la piel, `copy_keys` usa Surface Deform, `poke_bare` mide). Su aviso útil: Surface Deform vivo junto al Armature deforma dos veces (nuestro kit lo aplica como clave, no lo deja vivo). No trata surco de banda, estirado ni compresión.
- No se leyeron sus scripts ni las otras 27 *skills*.
- **Segunda lectura (2026-11-24, `SKILL.md` + `scripts/garment.py`)**, por la pregunta del autor «¿sumar las dos no haría a Claude mucho mejor en Blender?»:
  - Repo activo (última versión 1.3.3 del 2026-11-21, 2,9 mil estrellas, hecho casi todo con Claude), para Blender 5.2-5.3 (el nuestro es 5.2.1: compatible). Depende de otras cuatro *skills* del mismo repo (core, rigging, simulation, export).
  - Choca con lo medido en nuestro libro: holgura por defecto 8 mm (5-10 para ropa ajustada) contra 1,0 mm de `medias_f` y 1,5 mm de la malla; pesos por Data Transfer al polígono más cercano contra nuestras piezas copiadas de la piel con sus propios pesos; tela de prueba con otros números que los de §18. Para nuestras piezas daría peores resultados si manda ella.
  - Lo que ya tenemos igual o mejor: claves con Surface Deform aplicado (`fp.copy_keys`), prueba de choques con rayos (`al.poke_bare`, y la puerta `calidad.py` por pose y contra línea base).
  - Lo que suma: avisos sueltos (Surface Deform vivo + Armature deforma dos veces; `shape_key_add()` crea la clave en 1,0; aplicar escala antes), y *skills* vecinas que podrían servir en temas que el libro no cubre: `blender-texture-baking` (mapas de normales de arrugas, tanda 3 de las medias), `blender-asset-qa` (comparar con `calidad.py`), `blender-retopology-uv`.
  - **Corrección**: el repo ya está instalado en el proyecto como plugin `blender-agent-skills` (apagado por defecto, se prende en chats de Blender), `kit-armaduras` §1 ya manda cargar `blender-clothing` y `calidad.py` ya corre su `qa_check.py`. Las dos ya se suman. Lo que faltaba era decir quién manda cuando chocan: se agregó a `kit-armaduras` §1 (2026-11-24, el autor dijo «sí, copialo»).

### Unity MCP (CoplayDev/unity-mcp) — **no es para medias, pero sí para el proyecto**
- Qué es: puente entre Claude y el editor de Unity **abierto** (MIT, 16 mil estrellas, versión 10.3 del 2026-10-04). Unos 50 comandos, entre ellos: correr pruebas (`run_tests`), leer la consola, cambiar propiedades de materiales y shaders en vivo, editar scripts y ejecutar C# cualquiera en el editor.
- Para nosotros: hoy las pruebas solo corren con Unity cerrado. Con esto Claude podría probar y afinar con el editor del autor abierto, como hace con el MCP de Blender. Para las medias: mover opacidad, surco y fresnel en vivo y que el autor mire.
- Contras: es un paquete nuevo (git en `Packages/manifest.json`, regla «sin paquetes nuevos»: decide el autor). Pide Python 3.10+ con `uv`. No nombra la 6000.5 («2021.3 a 6.x»). No se verificó si manda telemetría. No se vio un comando de capturas ni de modo juego (quizá vía C#). `execute_code` corre cualquier código en el editor.
- **Plugin oficial de Unity** (`Unity-Technologies/unity-agent-plugin`): *skills* para Claude Code que manejan el editor abierto por la «Unity CLI» más un paquete chico. Beta 0.1.10, licencia Unity Companion (sin leer), Unity 6.0 o más. Más verde que el de CoplayDev.
- Sin verificar: telemetría de los dos, la licencia del oficial, qué agrega cada uno al proyecto.
