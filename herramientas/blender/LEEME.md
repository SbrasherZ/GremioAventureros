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

La fuente de verdad es `PALETTE` en `comun.py`; si se cambia un color allá, actualizar esta tabla.
