# Modelos de Blender

Modelos fijos (recursos y objetos) generados por scripts de Python en Blender. Nada se edita a mano: si hay que cambiar un modelo, se cambia su script y se regenera. Decisión del 2026-11-17 en `docs/DECISIONES.md`.

## Regenerar

Blender 5.2.1 LTS está en `D:\Blender\blender.exe`.

```
cd E:\GremioAventureros\herramientas\blender
D:\Blender\blender.exe --background --factory-startup --python generar_todo.py
D:\Blender\blender.exe --background --factory-startup --python generar_todo.py -- pan barril   # solo algunos
D:\Blender\blender.exe --background --factory-startup --python hoja_contacto.py               # docs/galeria/modelos/recursos.png
```

`generar_todo.py` arma cada modelo, lo exporta a `salida/Recursos/` o `salida/Objetos/` y lo vuelve a importar para comprobar que tiene una sola malla, la raíz sin rotación ni escala, el eje Y hacia arriba, la base en y = 0 y las mismas medidas. Al final imprime una tabla con triángulos, materiales y medidas.

`salida/` no va al repositorio. Después de revisar la hoja de contacto, se copian los `.fbx` a `Juego/Assets/Models/Recursos/` y `Juego/Assets/Models/Objetos/` con Unity cerrado (Unity crea los `.meta`).

## Archivos

| Archivo | Contenido |
|---|---|
| `comun.py` | Paleta, materiales, primitivas (caja, torno, barrido, loft, duelas, aro, roca), ruido, exportación FBX |
| `recursos_comida.py` | pan, saco_harina, sal, levadura, cubo_agua |
| `recursos_materiales.py` | tronco, tablones_roble, bloque_piedra, mineral_hierro, mineral_cobre, carbon, lingote_hierro |
| `recursos_monstruo.py` | hierbas, hierba_cienaga, piel_lobo, gel_slime, colmillo_curvo, colmillo_ogro, hueso_antiguo |
| `objetos.py` | caja, barril, saco, pila_monedas, bolsa_monedas, pocion |
| `generar_todo.py` | Rearma y exporta todo, con comprobación |
| `hoja_contacto.py` | Hoja de contacto de los FBX reimportados |
| `personajes.py` | Cuerpos base humano_m y humano_f: objeto, esqueleto, pesos, claves de forma, FBX y comprobación (ver "Personajes") |
| `personajes_cuerpo.py` | Geometría paramétrica de los cuerpos (anillos, campos de anatomía, ojos, cejas, orejas) y posición de los huesos |
| `personajes_galeria.py` | Hojas de revisión de los personajes en `docs/galeria/personajes/` |
| `personajes_vroid.py` | Cuerpos base humano_m y humano_f desde las bases VRoid: limpieza, piel sin medias, huesos Humanoid, claves, FBX con texturas y comprobación (ver "Bases VRoid") |
| `pelos_vroid.py` | Peinados VRoid (bases y `descargas/vroid_cc0/`) ajustados a los dos cuerpos: `pelo_<estilo>_<m|f>.fbx` + PNG en gris en `salida/Personajes/`, conserva los huesos de resorte VRoid (`HairJoint-…`) como huesos bajo `Head` con sus pesos (el resto de los pesos se suma en `Head`, máximo 4 por vértice) y escribe sus resortes en `salida/Personajes/pelos/<estilo>/resortes_<m|f>.json` (las dos bases, sin huesos de pelo, quedan 100 % en `Head` y sin JSON); comprobación al reimportar; hoja `docs/galeria/personajes/vroid_peinados.png`. Variantes largas (tabla `LONG`: `lacio_cintura`, `melena_larga`, `media_melena_larga`, `flequillo_largo`, `despeinado_largo`): copia de un peinado base con sus propias texturas en `pelos/<variante>/`, cuyos mechones de atrás y de los costados se estiran hacia abajo hasta un hueso del cuerpo (cintura, media espalda, omóplatos), quedan detrás de la espalda y suman 3 huesos por cadena (`<punta>_L1…`) bajo la punta; mismas raíces en el JSON. Hoja `vroid_peinados_largos.png` (frente, lado, espalda); `-- largos` arma y dibuja solo esas. Adornos (tabla `ADORNOS`): horquilla, horquillas_cruzadas, coleteros, lazos, cinta y orejas_gato venían pegados al pelo de las muestras (cada uno con su material y su textura); se recortan del pelo de su estilo y de sus copias largas y salen aparte como `salida/Personajes/adornos/adorno_<id>_<m|f>.fbx`, con el mismo ajuste que su pelo, 100 % en `Head` y su textura de color original (sin gris: no se tiñen) en `adornos/<id>/`; `adornos/adornos.json` da id, nombre, rareza y estilos de origen. Las orejas de gato se llevan también su lado oscuro (islas del material del pelo pesadas solo en sus propias cadenas) y esas cadenas de resortes dejan el pelo. Las `orejas_gato` sueltas se siguen exportando pero quedan fuera de `adornos.json` (reservadas para los semihumanos jugables); el creador ofrece `vincha_gato`: las mismas orejas sobre una vincha oscura y algo brillante (arco de 9 × 3,5 mm medido 3,5 mm sobre el pelo `coletas`, puntas escondidas detrás de las orejas, material propio `vincha_gato_banda` con PNG liso), y `-- adornos` rearma solo los adornos y su hoja. Hoja `vroid_adornos.png` (cada adorno solo, la vincha también sobre su pelo, y el pelo recortado de cada estilo) |
| `personajes_vroid_galeria.py` | Hojas `vroid_base_*` de las bases VRoid en `docs/galeria/personajes/` |
| `armadura_pesada.py` | Primera prueba de armadura pesada completa sobre humano_m (placas por anillos ajustados); deja las funciones comunes de ajuste, pesos, láminas y exportación |
| `armadura_peto.py` | Peto pesado (primera pieza del kit por categorías): grilla sobre el envolvente liso del torso, cortes por planos, láminas solapadas, Solidify, claves de forma del cuerpo, lámina toon con contorno → `salida/Armaduras/peto_pesado_m.fbx` y `docs/galeria/personajes/peto_pesado.png` |
| `armadura_peto_placas.py` | Peto desde cero, procedural (2026-11-21): no copia la piel. Mide el torso con rayos desde su eje, arma cada placa como grilla limpia sobre una sección paramétrica (superelipse que cubre el cuerpo + nervio recto con tira de acero claro), con contornos en (ángulo, altura): escote en U, sisas, cortes en V, láminas solapadas. Gola con faldón encima de las placas (sin huecos). Escotes (`ESCOTES`: U, V, recto, ondas) como borde del faldón de la gola; nervios (`KEELS`: ninguno, simple, doble, flecha, cruz) como líneas en (x, z) que levantan la placa en carpa y llevan una tira de acero claro. Material suave como el del cuerpo VRoid (Principled + un poco de su color como emisión; `SOFT`), no bandas toon: el acero ya no parece otro gráfico. Toda la forma está en `STYLE`; `variant(semilla)` la varía. Unos 13.900 triángulos (sin tope fijo: los que hagan falta para que quede bien, pedido del autor del 2026-11-21) → `salida/Armaduras/peto_placas_m.fbx`, `docs/galeria/personajes/peto_placas.png` y `peto_placas_variantes.png` (catálogo de escotes y nervios) |
| `armadura_peto_mcp.py` | Segunda versión del peto, hecha mirando el viewport en vivo con el Blender MCP (2026-11-21). Reusa `armadura_peto.py` y suma: rebordes enrollados hacia afuera en acero claro, normales partidas en aristas de más de 40° (sin manchas toon en los bordes), sin pliegue bajo el pectoral, omóplatos y nervio en el espaldar, gola redondeada y más baja al frente, rayones y cuero de Poly Haven en la lámina (`descargas/polyhaven/`, ver `Juego/Assets/Terceros/LEEME.md`). Nada quedó hecho a mano: todo está en el script → `salida/Armaduras/peto_pesado_mcp_m.fbx` y `docs/galeria/personajes/peto_pesado_mcp.png` |
| `armadura_brazos.py` | Piezas de brazo del kit pesado y la remera de abajo (2026-11-21), con el método del peto de placas (rayos, grillas con contornos, rebordes enrollados, material suave). Necesita `salida/Armaduras/peto_placas_m.blend` (correr antes `armadura_peto_placas.py`). **Camisa**: remera negra de manga larga sacada de la piel del propio cuerpo (torso y brazos, mismos pesos), cortes rectos en cintura, cuello y puños, arrugas y ruedo; las placas se miden por encima de ella. **Hombreras**: copa + láminas en abanico alrededor del hombro (los bordes convergen adelante y atrás, como láminas remachadas), diseñadas con los brazos abajo y llevadas a la pose T por los huesos; la copa se apoya sobre la gola del peto. **Coderas**: copa sobre el codo + ala lateral (redondo, corazón, abanico, punta), mitad UpperArm y mitad LowerArm. **Brazales**: casco abierto del lado de la palma desde el codo a la muñeca, con nervio, campana en la muñeca, correas de cuero, puño opcional. Cada pieza tiene su `STYLE` (`CAMISA`, `HOMBRERA`, `CODERA`, `BRAZAL`) y `variant(semilla)` arma un juego distinto. `-- var` suma la hoja de variantes y `-- export` los FBX → `salida/Armaduras/{camisa,hombreras,coderas,brazales}_m.fbx`, hojas `docs/galeria/personajes/{camisa,hombreras,coderas,brazales}.png` y `brazos_variantes.png` |

| `calidad.py` | Puerta de calidad de armaduras y ropa (2026-11-23): corre sin ventana sobre un kit guardado (`blender -b salida/Armaduras/<kit>.blend --python calidad.py -- [piezas] [arq=] [poses=] [base] [noqa] [nocrops]`) y, en cada pose de la tabla 9 del libro, mide la piel que no debería verse (render plano de 14 cámaras con la piel prohibida en rojo; manchas por hueso en mm²), choques con el cuerpo, con el brazo y entre piezas (hondura en mm), islas que vuelan y despegue. Compara con la línea base `calidad/<kit>.json` (en el repositorio) y falla si algo empeora. Deja `salida/calidad/<kit>/` con `resumen.txt`, `informe.json` y hojas de primeros planos. Uso y catálogo de defectos: skill `.claude/skills/revision-armaduras/SKILL.md` |

Armaduras y ropa: antes de tocar cualquier pieza, leer la skill `.claude/skills/kit-armaduras/SKILL.md` (método, lecciones y gusto del autor) y anotar ahí lo aprendido.
| `armadura_casco.py` | Casco del kit pesado (2026-11-21): borgoñota abierta adaptada al anime, hueca. Necesita `salida/Armaduras/tela_m.blend` (el kit entero, para la hoja puesta). Mide la cabeza con rayos desde el centro del cráneo (acimut y elevación) y arma cuenco, banda de remaches, visera en punta, cresta en hoja (simple o triple), carrilleras metidas bajo el cuenco y cubrenuca de láminas que se abren; todo 100 % Head, sin claves del cuerpo. `squash_hair` mete en el casco el pelo cuyo rayo desde el centro lo cruza (la misma regla que `HeavyArmour.TuckHair` en Unity). `CASCO` tiene cada número; `variant(semilla)` cambia la silueta. `-- var` hoja de variantes, `-- export` FBX → `salida/Armaduras/casco_m.fbx`, hojas `docs/galeria/personajes/casco.png` (solo y puesto con tres peinados aplastados) y `casco_variantes.png` |
| `femenina_casco.py` | Casco femenino (`casco_f`, 2026-11-22): la borgoñota de `armadura_casco.py` sobre la cabeza de `humano_f`, algo más fina (cresta, visera y carrilleras más chicas, 1-2 láminas de cubrenuca), sin editar el script masculino. Necesita `salida/Armaduras/brazos_f.blend` (correr antes `femenina_brazos.py`). Mide el centro del cráneo y los radios con rayos (imprime ambos) y abomba el casco sobre las orejas en punta con rayos de afuera hacia adentro. Registra choques contra la piel (carrilleras) y la gola del peto con la cabeza girada, baja y hacia atrás. `-- nosheet`, `-- novar`, `-- export` (FBX + verificación) → `salida/Armaduras/casco_f.blend/.fbx`, `casco_kit_f.blend`, hojas `docs/galeria/personajes/femenina_casco.png` (solo, puesto con el kit y con lacio largo, coletas y trenzas aplastados) y `femenina_casco_variantes.png` |
| `femenina_peto.py` | Peto pesado para el cuerpo femenino (`humano_f`, 2026-11-21), escuela redonda, con la forma del busto: importa `armadura_peto_placas` sin editarlo. La sección sigue un mapa de rayos de la piel suavizado (cintura y cadera marcadas, sin la superelipse del masculino) y se suman dos copas empujadas solo hacia adelante (medias esferas con pliegue abajo y valle entre ellas); pesos solo del torso (nunca los huesos de rebote del busto) y claves del cuerpo femenino (`Bust_Small`, `Bust_Big` incluidas). `-- nokeys`, `nosheet`, `noexport` → `salida/Armaduras/peto_placas_f.fbx` y `docs/galeria/personajes/femenina_peto.png` (solo, puesto, y con busto chico, base y grande) |
| `femenina_piernas.py` | Piernas del kit pesado para el cuerpo femenino (2026-11-22), sobre `armadura_piernas` y `femenina_peto` sin editarlos. Necesita `salida/Armaduras/peto_placas_f.blend`. **Calzón** negro de corte alto en V (`pantalon_f`) y **placa de vientre** que lo sigue (faldar), muslos al aire, **una placa ovalada por lado** sobre la pelvis (por encima de la articulación), **botas altas** (el quijote de la rodillera envuelve el muslo hasta la mitad) con **rodilla articulada** (copa 50/50 con clave correctiva `Knee_L`/`Knee_R` que la gira rígida, láminas rígidas metidas bajo ella, malla de cota en la corva; 2026-11-23) y **tacón grueso**: la bota y el taco se arman con el pie en pose de tacón y se llevan al reposo; la pose y la altura para Unity quedan en `salida/Armaduras/tacon_f.json`; todas las hojas aplican la pose de tacón. Las funciones con alturas masculinas fijas están copiadas con las alturas × 1,70/1,80. `-- nokeys`, `nosheet`, `export` → `salida/Armaduras/{pantalon,faldar,rodilleras,grebas}_f.fbx`, `piernas_f.blend` y `docs/galeria/personajes/femenina_piernas.png` (de pie en cuatro vistas, paso, sentado, guardia y un primer plano de cadera y muslo) |
| `femenina_brazos.py` | Brazos del kit pesado para el cuerpo femenino (2026-11-22), sobre `armadura_brazos` y `gotica_brazos` sin editarlos. Necesita `salida/Armaduras/piernas_f.blend`. **Sin camisa** (brazos desnudos): hombreras redondas y más chicas que caen por delante del hombro para tapar la sisa del peto, coderas articuladas lisas **sin ala** (copa + láminas, la de `gotica_brazos` sin estrías ni puntas) y brazales finos metidos bajo la última lámina. Mide el brazo con rayos e imprime los radios. Guardia propia (`pose_guard`, codos afuera: la masculina cruza el brazo sobre el busto). La sisa del peto femenino está recortada donde pasa el brazo (`femenina_peto.ARMCUT_FRONT`). `-- nokeys`, `nosheet`, `export` → `salida/Armaduras/{hombreras,coderas,brazales}_f.fbx`, `brazos_f.blend` (el kit femenino entero) y `docs/galeria/personajes/femenina_brazos.png` (piezas solas, kit puesto, guardia, brazos adelante, codo doblado, sentada y primer plano del hombro); primeros planos de la axila en `salida/Armaduras/_tiles_fem_brazos/axila_cerca.png` |
| `femenina_faldas.py` | Falda de tela corta (familia A: tablas 12-24 o vuelo, ruedo a 1/4-1/2 del muslo, franja opcional, color de `armadura_tela.PALETTE`) y medias hasta el muslo para el kit femenino (2026-11-22), sobre `femenina_piernas`, `femenina_variantes` y `armadura_tela` sin editarlos. Una capa con color `libre` para Cloth, **cerrada** (sin corte adelante ni atrás; cada costado sigue a su muslo y el centro cuelga de Hips), tajo lateral opcional por semilla (un lado o los dos, de muesca a la cadera, o canesú liso con volado tableado como la ref 29), claves `Sit_L/R`, `rareza = Comun` en el FBX. Deja `falda_tela_f` (cerrada, sin tajo), `medias_f` (.blend/.fbx), `faldas_f.blend`, `docs/galeria/personajes/femenina_faldas.png` y `femenina_faldas_tajos.png`. Argumentos: `nokeys`, `nosheet`, `nokits`, `export` |
| `femenina_faldas_largas.py` | Falda larga de tela (familia B, 2026-11-22): ruedo en la canilla o el tobillo, **abierta al frente** desde la cintura o la cadera, ruedo alto-bajo opcional, enagua blanca opcional (lisa o en zigzag), ribete de contraste (paleta u oro) en la abertura y el ruedo, tela lana/raso/terciopelo, y placas por semilla: escarcelas largas sobre la tela (`femenina_piernas.plate_skirt` medido sobre la falda, con sus claves `Sit`), piernas de placa debajo (botas al muslo), ambas o ninguna. Importa `femenina_faldas` (telas, `fit_follow`, `sit_keys`), `femenina_piernas` y `femenina_variantes`. Una capa con `libre`, mitades que siguen a su muslo, claves `Sit_L/R` del último cuadro de una simulación de tela de Blender de pie → sentada sobre el banco; en la hoja, el paso es una simulación de tela de Blender con las cápsulas de muslo y canilla y el cono de cadera que usará Unity (`sim_walk`, `colliders`), `rareza = Comun`. Deja `falda_larga_f` (.blend/.fbx), `faldas_largas_f.blend` y `docs/galeria/personajes/femenina_faldas_largas.png`. Argumentos: `nokeys`, `nosheet`, `nokits`, `export`, `save`, semillas |
| `femenina_variantes.py` | Variantes del kit femenino entero (peto, piernas, brazos, casco). **Arquetipos por semilla** (2026-11-22, `archetype(seed)`): `completa` (la base), `corto` (top corto bajo el busto con banda, escote cerrado o escote profundo entre las copas hasta el pliegue del busto; cinturón de placa en la cadera con o sin placa al frente, placas de cadera finas colgadas de él, calzón a la vista, vientre al aire) y `falda` (falda de láminas de acero de 2-3 filas, 6-8 láminas por lado, abertura al frente, a los costados o ninguna, largo 8-15 cm bajo la entrepierna; las filas de abajo giran juntas con el muslo, 1,0 adelante y 0,35 atrás: sentada apoya en el regazo sin abrirse en abanico; cuelga del cinturón bajo un top corto o directo del peto completo; **claves correctivas `Sit_L`/`Sit_R`** (`femenina_piernas.sit_keys`, 2026-11-22): la forma sentada a 90° de las láminas de cada muslo, que Unity maneja con la flexión del muslo, ver libro 18). En todos: botas al muslo o a la rodilla, hombreras del kit / chicas / ninguna. Encima varían las perillas de cada pieza (`variant(seed)` de los módulos). Necesita `salida/Armaduras/brazos_f.blend`. `-- [semillas]` → `docs/galeria/personajes/femenina_kit_variantes.png` (base y semillas 1, 2, 3, 5, 12, 29: cubren todos los arquetipos; ~5 min); `-- fan` → primeros planos de top corto (semilla 1) y falda (semilla 3, sentada de perfil, tres cuartos y espalda sobre un banco de hoja, y muslo a 45°) en `femenina_fanservice.png` y choques en cinco poses (de pie, paso, guardia, muslo 45 y 90, con las claves `Sit_*` puestas como en Unity; la falda también por rayos, `poke_rays`); `save` guarda cada kit en `salida/Armaduras/kit_f_v<semilla>.blend`. Sin FBX de las piezas nuevas todavía |
| `armadura_piernas.py` | Piezas de pierna del kit pesado (2026-11-21), mismo método que `armadura_brazos.py` (mapas de rayos, grillas con contornos, rebordes, material suave). Necesita `salida/Armaduras/brazos_m.blend` (correr antes `armadura_brazos.py`): se miden contra el cuerpo, la remera y el peto y se muestran puestas con todo el kit. **Pantalón**: pantalón negro de tela sacado de la piel del propio cuerpo (cadera y piernas, mismos pesos), cortes rectos en cintura (sobre el ruedo de la remera) y tobillo, arrugas y ruedo; las placas se miden sobre la piel lisa más el grosor del pantalón (así no copian sus arrugas). **Faldar**: láminas colgadas del borde inferior del peto (el borde se mide con rayos; la primera lámina entra por debajo), sobre el casco exterior de la cadera, que cuelga sin cerrarse hacia abajo; pesos Hips con parte del muslo copiada del cuerpo (`follow`) para que no las atraviese al sentarse; escarcelas de 2 a 4 láminas sobre el frente de cada muslo, rígidas en UpperLeg, metidas bajo el faldar (medido). **Rodilleras**: copa sobre la rodilla (mitad UpperLeg, mitad LowerLeg) con ala lateral (`ab.WINGS`) y quijote al frente del muslo, metido bajo la copa y bajo las escarcelas. **Grebas**: caña cerrada de la rodilla al tobillo, con nervio y campana, bota de cuero (piel del pie del cuerpo) y escarpe de láminas con puntera (Foot/Toes). Cada pieza tiene su `STYLE` (`PANTALON`, `FALDAR` con `ESCARCELA`, `RODILLERA`, `GREBA` con `ESCARPE`) y `variant(semilla)` arma un juego distinto. Poses de prueba: de pie, paso, zancada, rodilla 90 y sentado, con conteo de choques en el registro. `-- var` suma la hoja del kit completo con variantes de brazos y piernas y `-- export` los FBX → `salida/Armaduras/{pantalon,faldar,rodilleras,grebas}_m.fbx`, hojas `docs/galeria/personajes/{pantalon,faldar,rodilleras,grebas}.png` y `armadura_kit_variantes.png` |

Para agregar un modelo: escribir una función que devuelva `Model(...).finish()` en el archivo del grupo y sumarla a su `MODELS`. Los nombres de los recursos coinciden con los `Id` de `Juego/Assets/Resources/Narrativa.json` cuando existen.

## Reglas de estilo

- Low poly estilizado, legible a la distancia de primera persona: siluetas claras, proporciones gruesas, bordes biselados, nada fotorrealista.
- Entre 100 y 1.500 triángulos por modelo.
- Color por materiales, sin texturas ni colores de vértice: de 1 a 5 materiales por modelo, siempre de la paleta compartida.
- Cada modelo tiene forma pensada (corteza y anillos, duelas y aros, cortes del pan, vetas del mineral), no una primitiva con color.
- Ruido determinista (`mathutils.noise` con desplazamiento por semilla): regenerar da exactamente lo mismo.
- Sombreado suave con aristas duras por ángulo (cada modelo elige el ángulo en `finish`); rocas, carbón, sal y piedra van facetados.
- Vidrio: el líquido o el gel es la superficie exterior por debajo de la línea de llenado, así se lee aunque el vidrio quede opaco.

## Escala y orientación

- 1 unidad = 1 metro, medidas reales (pan 0,27 m; caja 0,52 m; barril 0,90 m).
- Origen en el centro de la base: el objeto apoya en y = 0.
- FBX con `axis_forward='-Z'`, `axis_up='Y'`, `apply_scale_options='FBX_SCALE_ALL'`, `bake_space_transform=True`: en Unity entra con escala 1 y raíz sin rotación (con las opciones por defecto del importador: Scale Factor 1, Convert Units activado).
- Una sola malla por archivo, con el nombre del archivo. Sin cámaras, luces ni huesos.

## Paleta

Colores en sRGB. Rugosidad y metal son los del Principled BSDF; en URP Lit, Smoothness = 1 − rugosidad.

| Material | Color | Rugosidad | Metal | Alfa |
|---|---|---|---|---|
| `madera_clara` | #BD8F59 | 0.8 | 0 | 1 |
| `madera_media` | #8C5C30 | 0.8 | 0 | 1 |
| `madera_oscura` | #54361C | 0.85 | 0 | 1 |
| `madera_corte` | #DBB275 | 0.85 | 0 | 1 |
| `madera_anillo` | #A87845 | 0.85 | 0 | 1 |
| `corteza` | #61452E | 0.95 | 0 | 1 |
| `hierro` | #999CA3 | 0.35 | 1 | 1 |
| `hierro_oscuro` | #3D3D42 | 0.55 | 0.9 | 1 |
| `cobre` | #CC7340 | 0.35 | 1 | 1 |
| `plata` | #DBDEE3 | 0.3 | 1 | 1 |
| `oro` | #F5BD47 | 0.3 | 1 | 1 |
| `tela_saco` | #BA9C6E | 0.95 | 0 | 1 |
| `tela_lino` | #E6DBC2 | 0.9 | 0 | 1 |
| `cuerda` | #997A4C | 0.95 | 0 | 1 |
| `cuero` | #784726 | 0.7 | 0 | 1 |
| `cuero_claro` | #CCA880 | 0.8 | 0 | 1 |
| `harina` | #F5F0E3 | 1.0 | 0 | 1 |
| `sal` | #F7F7FA | 0.4 | 0 | 1 |
| `pan_corteza` | #A8662E | 0.7 | 0 | 1 |
| `pan_miga` | #F2D496 | 0.9 | 0 | 1 |
| `ceramica` | #AD5E3B | 0.8 | 0 | 1 |
| `agua` | #4587B8 | 0.05 | 0 | 0.8 |
| `piedra` | #949187 | 0.9 | 0 | 1 |
| `roca_oscura` | #54524F | 0.9 | 0 | 1 |
| `veta_hierro` | #A84C29 | 0.6 | 0.3 | 1 |
| `veta_cobre` | #38A887 | 0.5 | 0 | 1 |
| `carbon` | #121214 | 0.35 | 0 | 1 |
| `hoja_verde` | #5C9E40 | 0.8 | 0 | 1 |
| `hoja_cienaga` | #527561 | 0.8 | 0 | 1 |
| `tallo` | #75803D | 0.85 | 0 | 1 |
| `pelo_lobo` | #949494 | 1.0 | 0 | 1 |
| `pelo_lobo_oscuro` | #525257 | 1.0 | 0 | 1 |
| `gel_slime` | #61DB6B | 0.1 | 0 | 0.85 |
| `vidrio` | #D1EDF5 | 0.05 | 0 | 0.3 |
| `pocion_roja` | #DB1F29 | 0.1 | 0 | 0.9 |
| `corcho` | #B89166 | 0.9 | 0 | 1 |
| `hueso` | #E3D4AB | 0.7 | 0 | 1 |

| `piel` | #CC997A | 0.6 | 0 | 1 |
| `ropa_interior` | #D6C7A8 | 0.9 | 0 | 1 |
| `labios` | #CC8580 | 0.5 | 0 | 1 |
| `ojos_blanco` | #F0EDE6 | 0.3 | 0 | 1 |
| `ojos_iris` | #4D7094 | 0.2 | 0 | 1 |
| `ojos_pupila` | #141217 | 0.2 | 0 | 1 |
| `cejas` | #4D3826 | 0.9 | 0 | 1 |

La fuente de verdad es `PALETTE` en `comun.py`; si se cambia un color allá, actualizar esta tabla. `piel`, `ojos_iris` y `cejas` son tonos neutros: Unity los recolorea en tiempo de juego.

## Personajes

Dos cuerpos base en ropa interior para el creador de personajes: `humano_m` (1,80 m, bóxer) y `humano_f` (1,70 m, braga y top de banda). Estilo anime idealizado (versión 3, 2026-11-20; unas 8 cabezas de alto, torso en dos masas, caja torácica y pelvis, con cintura y curva en S de perfil): volúmenes anatómicos (clavículas, pectorales o busto, cintura, cadera, glúteos, rodillas, pantorrillas, tobillos, talón y arco) pero delgados y de piernas largas; cara anime con ojos grandes, nariz mínima, boca chica y mandíbula en V. Calvos, sin pelo ni barba ni ropa (van aparte, más adelante).

```
D:\Blender\blender.exe --background --factory-startup --python personajes.py            # los dos
D:\Blender\blender.exe --background --factory-startup --python personajes.py -- m       # solo uno
D:\Blender\blender.exe --background --factory-startup --python personajes_galeria.py    # hojas de revisión
```

`personajes.py` arma la malla, la piel, el esqueleto y las claves de forma, guarda `salida/Personajes/humano_X.blend` y exporta `humano_X.fbx`; después lo vuelve a importar y comprueba altura, orientación, raíz sin giro ni escala, huesos, claves en 0 y la malla con piel. `personajes_galeria.py` lee los `.blend` y deja las hojas en `docs/galeria/personajes/` (vistas, cabezas, claves de cuerpo y de cara, combinaciones, poses de esfuerzo).

Reglas que cambian respecto de los objetos:

- **Una sola topología** para los dos sexos (3.584 vértices y 7.132 triángulos, mismo orden): la mujer es el mismo generador con otros números. La geometría está en `personajes_cuerpo.py`: anillos (28 alrededor del torso, 16 por pierna, 12 por brazo, 10 en la palma, 6 por dedo, 48 en la cabeza) unidos aunque cambie la cantidad, y la anatomía como campos de desplazamiento suaves. Las proporciones de la cabeza y el cuello (cráneo más bajo y redondo, cuello más corto) salen de `head_T`, una transformación suave de todo lo que está por encima del cuello. Cualquier valor que cambie de un anillo a otro de la cara tiene que pasar de forma gradual: un salto entre anillos vecinos se ve como una mancha oscura. Sirve para la ropa y para una futura clave de sexo. No cambiar la cantidad de anillos ni de vértices por anillo sin regenerar todo lo que dependa de la malla.
- **Una malla con piel, ojos, línea de pestañas, cejas y orejas** como piezas metidas en la cabeza (las claves de cara las mueven). 7 materiales: `piel`, `ropa_interior`, `labios`, `ojos_blanco`, `ojos_iris`, `ojos_pupila` (pupila, borde del iris y su parte de arriba), `cejas` (cejas y línea de pestañas, color del pelo). Sin UV (no hay texturas). El ojo es plano, apoyado en el borde de una cuenca poco profunda para que no haya z-fighting con la piel.
- **Pose T**, mirando a −Y en Blender, origen en el suelo entre los pies. Brazos rectos, palmas hacia abajo, pulgar hacia adelante.
- **Esqueleto Unity Humanoid** (54 huesos): Hips, Spine, Chest, UpperChest, Neck, Head, LeftEye/RightEye y por lado Shoulder, UpperArm, LowerArm, Hand, los cinco dedos con Proximal/Intermediate/Distal (Thumb, Index, Middle, Ring, Little), UpperLeg, LowerLeg, Foot, Toes. Sin hueso raíz extra, sin huesos hoja, sin rig de control. El mismo esqueleto servirá para enemigos humanoides con animaciones compartidas.
- **Ejes de los huesos**: Y a lo largo del hueso. Brazos, manos y dedos: Z sale de la palma (hacia abajo en pose T). Columna, cuello y cabeza: Z hacia adelante. Piernas: Z hacia adelante; pies: Z hacia abajo; ojos: Z hacia arriba. **Mano** (para enganchar armas): +Y hacia los dedos y +Z normal de la palma, igual en las dos manos; comprobado en el FBX reimportado, no en Unity.
- **Pesos**: automáticos por calor; si fallan, envolventes. Solo el iris y la pupila van a LeftEye/RightEye (al girar el ojo se mueven sobre el blanco); el blanco, las pestañas, las cejas, las orejas y el cráneo desde la mandíbula hacia arriba van 100 % a Head. Máximo 4 huesos por vértice, pesos menores a 0,01 fuera, normalizados.
- **Claves de forma** (sobre la misma malla; la ropa interior las sigue): cuerpo `Weight_Thin`, `Weight_Heavy`, `Muscle`, `Shoulders_Wide`, `Hips_Wide`, `Chest_Big`, `Belly`; cara `Face_Round`, `Face_Long`, `Jaw_Wide`, `Chin_Long`, `Cheekbones`, `Nose_Long`, `Nose_Wide`, `Eyes_Big`, `Eyes_Apart`, `Eyes_Tilt`, `Lips_Full`, `Ears_Big`. Cada clave es el mismo generador con una perilla movida, menos la base; quedan en 0 al exportar (Blender 5 las crea en 1). La altura y el largo de miembros se cambian escalando huesos en Unity, no con claves.
- **FBX**: `axis_forward='-Z'`, `axis_up='Y'`, `FBX_SCALE_ALL`, **sin** `bake_space_transform` (no sirve con esqueletos): antes de exportar se gira la malla y el esqueleto con la conversión de ejes y el objeto con la inversa, así la raíz entra en Unity sin giro ni escala. `add_leaf_bones=False`, solo huesos que deforman, sin animación, sin modificadores aplicados (para no perder las claves). En Unity: Rig = Humanoid, Blend Shape Normals = Calculate.

### Bases VRoid (reemplazan a los cuerpos de `personajes_cuerpo.py`)

`personajes_vroid.py` arma `humano_m` (1,80 m) y `humano_f` (1,70 m) desde las bases CC0 de VRoid en `descargas/vroid_base/` (`Base_Male.glb`, `Base_Female.glb`; `descargas/` no va al repositorio). Conserva las texturas anime. Por cada sexo:

- Borra el uniforme (materiales `CLOTH`: camisa, corbata, falda o pantalón, zapatos), el pelo horneado (`HAIR`) y la esfera colisionadora. Quedan cuerpo, cara, ojos, pestañas, cejas, boca y dientes en **una sola malla** (10 materiales).
- Borra las medias pintadas en la textura de piel: busca píxeles oscuros en las caras bajo la rodilla, los rellena columna por columna con la piel de la pierna (conserva el sombreado de los costados) y con el promedio de piel en los pies, con borde suave. La bombacha pintada se queda; el corpiño de la mujer se achica a un **bikini mínimo** (`paint_bra`: un triángulo sobre cada pezón y un cordón fino por los costados y la espalda, nada entre las copas; el resto repintado con piel como las medias) para que no asome por los escotes de la armadura. Sale como `salida/Personajes/texturas_X/humano_X_piel.png`; la descarga no se toca.
- Gira el modelo para mirar a −Y, lo escala a la altura con los pies en z = 0 y el origen entre los pies.
- Huesos con nombres de Unity Humanoid (del mapa `humanoid` del VRM), más `Root` arriba de `Hips` y, en la mujer, `LeftBust1/2` y `RightBust1/2`. Sin huesos de falda ni huesos hoja. Los huesos apuntan todos hacia +Z con rotación de reposo identidad, como en VRoid/Unity.
- Claves de expresión de VRoid con nombres del VRM (`Blink`, `Blink_L`, `Blink_R`, `A`, `I`, `U`, `E`, `O`, `Joy`, `Angry`, `Sorrow`, `Fun`, `Surprised`, `Neutral`); las demás conservan el nombre de VRoid (`Fcl_EYE_Close_R`, `Fcl_MTH_Up`, `Fcl_HA_Fung1`...).
- Claves del creador, solo deformando la superficie con campos suaves que dependen de la posición y de los pesos de los huesos (así la unión cara-cabeza no se abre): `Thighs_Thin/Thick`, `Waist_Narrow/Wide`, `Belly_Big`, `Hips_Narrow/Wide`, `Glutes_Flat/Big`, `Shoulders_Narrow/Wide`, `Arms_Thin/Thick`, `Weight_Thin/Heavy`, `Muscle_High`, `Bust_Small/Big` (mujer) o `Chest_Big` (hombre); cara `Jaw_Wide`, `Chin_Long`, `Eyes_Big`, `Nose_Big`, `Nose_Small`, `Face_Round`. Las fuerzas están en constantes al principio del script. La altura se cambia escalando huesos, no con claves.
- Exporta `salida/Personajes/humano_X.fbx` con las texturas incrustadas (y el `.blend` para la galería) y lo vuelve a importar para comprobar huesos Humanoid, sin huesos hoja, claves en 0 y con los nombres esperados, altura ±1 cm, cara hacia el frente de Unity, raíz sin giro ni escala y texturas incrustadas (incluida la piel editada).

```
D:\Blender\blender.exe --background --factory-startup --python personajes_vroid.py            # los dos
D:\Blender\blender.exe --background --factory-startup --python personajes_vroid.py -- f       # solo uno
D:\Blender\blender.exe --background --factory-startup --python personajes_vroid_galeria.py    # hojas
```

`personajes_vroid_galeria.py` deja en `docs/galeria/personajes/` las hojas `vroid_base_vistas`, `vroid_base_claves_cuerpo_m` y `_f`, `vroid_base_claves_cara`, `vroid_base_combinaciones` y `vroid_base_expresiones`. Usa las funciones de render de `personajes_galeria.py` y lee el mismo `humano_X.blend`, así que `personajes.py` y `personajes_vroid.py` se pisan la salida: el último que corre gana.

**Manchas rojizas en la piel de las hojas de armadura (arreglado el 2026-11-22):** `humano_X.blend` se guarda con el cuerpo seleccionado, y `world_uv` (en `armadura_peto_placas.py`) entra en modo edición con todo lo seleccionado, así que su `smart_project` también reproyectaba las UV del cuerpo: la textura de piel caía revuelta (uñas en el muslo, ropa interior en la nuca). `personajes_galeria.open_sex` ahora deselecciona todo al abrir. Los `.blend` de armadura guardados antes del arreglo (`peto_placas_f`, `piernas_f`, `faldar_f`, `pantalon_f`...) traen el cuerpo dañado: hay que volver a correr sus scripts. Las FBX del cuerpo y Unity no estaban afectados.

**Franja pálida recta a la altura de la entrepierna y las muñecas (hojas con contorno, 2026-11-22):** no es la textura ni el relleno de las medias (la piel del muslo es la original de VRoid, sin escalón). La hace el borde (`use_rim`) del Solidify del contorno: la malla VRoid tiene bordes abiertos en la entrepierna y las muñecas, y el borde del casco invertido dibuja una banda encima de la piel. `armadura_peto.outline` ahora pone `use_rim = False`: la franja desaparece y los contornos de la armadura se ven igual (botas incluidas).
