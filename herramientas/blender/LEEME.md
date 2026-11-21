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
- Borra las medias pintadas en la textura de piel: busca píxeles oscuros en las caras bajo la rodilla, los rellena columna por columna con la piel de la pierna (conserva el sombreado de los costados) y con el promedio de piel en los pies, con borde suave. La ropa interior pintada se queda. Sale como `salida/Personajes/texturas_X/humano_X_piel.png`; la descarga no se toca.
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
