# Barra «Busto»: crecimiento parejo hasta un máximo 30 % mayor (relevo, 2026-11-24)

**Pedido del autor**
- El máximo es la v9 agrandada un 30 %, con la misma forma: `bust_big_solids(over=dict(size=1.3, mid_k=0.016, mid_soft=0.020))`. Proyección 112 mm; la v9 tiene 85 y la base 17. `mid_k`/`mid_soft` redondean el borde del medio: sin eso, en 100 se ve una lámina plana entre los pechos. El autor dijo que la forma en 100 está bien.
- De 0 a 100 tiene que crecer parejo. Al estirar una sola clave, de 0 a 50 casi no crece y después da un salto.
- **Sin deformar**: los pechos «cuelgan» y tocan la piel sin moverla. La piel del abdomen, la de abajo del pecho y la del esternón no se tira ni se arrastra.

**Lo que hay** (sin commit)
- `personajes_vroid.py`:
  - Opción `size` en `bust_big_solids`: escala la gota entera.
  - Opciones `k_upback` / `upback_band`, apagadas.
  - Los valores por defecto siguen siendo la v9 exacta.
- En el juego está la v9 sin agrandar. El 2026-11-24, `humano_f` se regeneró y se copió a `Juego/Assets/Resources/Personajes/humano_f.fbx`.
- Vista previa publicada: https://claude.ai/artifact/Uhc7PjHBymhTzV9i1KzxvD, versión 5. Es la que el autor vio «mucho mejor».
  - Cadena con proyección pareja de 0 a 100: chico (9,5) → base (16,9) → `Bust_Big_25` → `_50` → `_75` → máximo (112,2).
  - Cada intermedia es `w·D_max` suavizada con `blur` en todo el cuerpo: 30, 20 y 12 rondas.
- Los scripts de prueba (`variant.py`, `busto_clay.py`, `prof.py`) y la página están en `herramientas/blender/salida/busto_scripts/`. La copia local de `preview_busto/` quedó con el último intento fallido, no con la versión 5.

**Lo que falta, según lo que vio el autor en la versión 5**
- En 30 se forman «caminos» alrededor del pecho.
- En 60 es como si el pecho tirara la piel hacia atrás: un plano en V bajo el escote y líneas bajo cada pecho.
- En 80 casi no se nota, y en 100 menos.

**Causas medidas**
- El suavizado de las intermedias movía piel que el máximo no toca: hasta 3,6, 6,7 y 8,7 mm a 25, 50 y 75.
- En el máximo, la piel del esternón entre los pechos se mueve hasta 52 mm, hacia adelante y hacia abajo. En 100 queda escondida en el escote, pero a mitad de camino se ve.
- La piel que en 100 queda metida bajo el pliegue de abajo, a mitad de camino queda medio metida y forma una arruga.

**Probado y descartado**
- Sólidos chicos (`size` 0,4 a 0,85): cuelgan debajo del pecho base y quedan como un bulto. El autor: «te dije SIN deformar».
- Sólidos chicos movidos hacia adelante (`ahead`): discos planos, porque la marcha no llega.
- Sacar el tope del centro, cambiar `radial` o subir `taubin`: no sacan los triángulos plegados.
- Relajar solo los triángulos plegados: no converge y mueve hasta 18 mm.
- Fijar en cero la piel que el máximo no toca y retrasar la piel escondida (`h`: la que mira hacia abajo y la del escote, w² de su movimiento): el fondo del pecho queda plano y con borde. El autor: «se deformó».
- Pliegue blando en la clave (`k_low` 0,04 / 0,07): costuras en el escote y bordes.

**Ideas sin probar**
- Fijar solo la piel bajo el pliegue y la del abdomen, sin retrasar la del pecho, y ver 30 y 60 en la vista previa.
- Calcular cada intermedia como sólido del tamaño justo, pero desde la gota de la v9 llevada hacia el pecho base: centro y radios interpolados entre el pecho base (medido) y la v9, no escalados desde el pezón.
- En Unity, varios cuadros por clave (`Mesh.AddBlendShapeFrame`) en vez de claves sueltas.

**Para pasarlo al juego, cuando el autor apruebe**
- Generar las claves intermedias en `personajes_vroid.py`.
- Regenerar `humano_f`: `generate('f')` y después `femenina_controles.build`. Exportar con `temp_override` si se corre desde el Blender del autor.
- En `HumanBody.Apply`, cambiar `ApplyPair(look, "chest", "Bust_Small", "Bust_Big")` por la cadena.
- El 50 deja de ser la base. Preguntarle al autor el valor inicial de los personajes nuevos; los NPC usan `RandomLook`, de 10 a 90.

**Además**: el autor preguntó por pezón y aureola en relieve, para que se marquen en algunas prendas. Se le propuso una clave «Pezón» de 0 a 1 que encienden las prendas finas. Falta su sí y un ejemplo.

## Versión 6 (2026-11-24, segunda sesión): intermedias por sólidos propios
- Idea 2 de arriba, probada y publicada (vista previa versión 6). Cada intermedia es un sólido de su tamaño, no una fracción del máximo:
  - `interp_fit.py` ajusta la gota de `bust_big_solids` al pecho BASE (Nelder-Mead sobre los vértices que `Bust_Small` mueve; radios acotados a 9 cm, `droop` 0..40, `tilt` 0..25). Resultado: `shift` -0,0075, `ahead` -0,040 (centro hundido en el pecho), `sag` 0,0015, `rx` 0,055, `ry` 0,058, `rz_up` 0,066, `rz_low` 0,042, `tilt` 25, `droop` 0,5. Error mediano 0,9 mm.
  - `interp_keys.py`: gota en `w` = interpolación lineal ajuste → máximo (v9 × 1,3); `k_*`, `back` y `aim` escalados con el radio medio; `mid_k`/`mid_soft` de la v9 al máximo; **`radial` 0,8** en las intermedias (con 0,55 la piel del abdomen subía y se plegaba en la cara de abajo: la «línea bajo cada pecho» a 60). El máximo sigue igual (0,55).
  - Claves: `Bust_I15` (w 0,15, 34,9 mm), `Bust_I35` (53,5), `Bust_I55` (72,9), `Bust_I75` (91,7). Cadena: chico 9,5 → base 16,9 → I15 → I35 → I55 → I75 → máximo 112,2.
- Medido: la piel que el máximo no toca se mueve ≤ 0,5 mm en todas las intermedias. Aristas de más de 50° en la zona (`folds.py`): de 0 a 80, igual que la base (20-37); de 85 a 100, las del máximo aprobado (90-108, metidas en el surco). Una clave en 0,9 con `radial` 0,8 empeoraba 90-95 (y el pezón bajaba más que en el máximo): descartada. Máximo con `radial` 0,7: peor.
- Ya estaban en la base o en el máximo, no los causa esto: facetas en punta bajo el pecho (malla de VRoid en el pliegue) y una marca bajo la axila en perfil.
- Pezón y aureola: ejemplo en `docs/galeria/busto/pezon_ejemplo.png` (clave de prueba `Bust_Pezon` en el `.blend` abierto: meseta de 14 mm de radio y 0,9 mm de alto + pezón de 4,5 mm de radio y 3,5 mm de alto, por la normal de la base). Con el busto grande el desplazamiento sigue la normal de la base, así que se estira y se ablanda (ver la fila 60). Falta el sí del autor.
- Nada pasado al juego todavía; las claves de prueba están solo en `salida/Personajes/humano_f_busto_v9.blend` (sin guardar).

## Versión 7 (2026-11-24): la unión de abajo, sin cortina ni líneas
- Lo que marcó el autor (debajo del escote, entre los pechos, a 80-100) era la piel del abdomen y del esternón tirada a la cara de abajo del pecho máximo, hecha con los triángulos gruesos del torso: el máximo nuevo baja 13 cm bajo el pezón y la zona densificada llegaba a 6 cm.
- Arreglo, probado en `salida/Personajes/humano_f_busto_v15.blend` (nunca en `humano_f.blend`), script `salida/busto_scripts/build_all.py` (+ `regen_test.py`, `fold_fix.py`):
  1. `BUST_DENSE_LOW` = 2,6 (nuevo, en `personajes_vroid.py`): la zona densa baja 2,6 veces más. 9222 vértices (antes 8864).
  2. Abdomen suavizado solo en la dirección de la normal, 60 rondas Taubin, tope 3 mm (en `regen_test.py`, falta pasarlo a `densify_bust`): con más malla, las normales automáticas mostraban las ondas de VRoid.
  3. `auto_normals_under(..., soft=0.008)`: la normal propia se apaga de a poco en vez de cortar.
  4. Opción `mid_exp` del sólido (corte del medio con máximo suave exponencial), encendida en el máximo y las intermedias.
  5. `fold_fix.py`: suaviza solo donde la clave dejó aristas de más de 25° (también el surco del pecho base que la clave llevó a la superficie grande), y después de cada paso devuelve a la superficie del sólido la piel que quedó adentro (sin eso se hundía hasta 26 mm y hacía un surco).
  6. Ajuste de la gota base fijo (el de la v10; con la malla densa salía otra solución y el pezón bajaba más en 75 que en 100).
- Descartado: relajar sobre el sólido (empeora), `in_low` y `mid_low` (redondear la cara interna abajo: no cambia la cortina), `BUST_PHONG` 0,7 y `BUST_TAUBIN` 30 (no sacan facetas).
- Claves en la vista previa: `Bust_I15_f` (34,9) `Bust_I35_f` (53,5) `Bust_I55_f` (72,9) `Bust_I75_f` (91,7) `Bust_Max_f` (112,2). Las líneas suaves que quedan en el abdomen a la altura de las costillas son la anatomía de VRoid (se ven igual sin normales propias).
- Para el juego, además de lo de arriba: pasar a `personajes_vroid.py` el suavizado del abdomen, `fold_fix`, las intermedias y `mid_exp`; regenerar con `generate('f')`.
- Versión 8: en la 7, `fold_fix` se escapaba fuera del busto (el parche crecía cada ronda) y a 39 movía la cadera hasta 31 mm. Ahora solo actúa sobre la piel que la clave mueve más de 1 mm, sin anillo alrededor (con anillo subía 6 mm la axila). Comprobado: 0 mm fuera de cada clave. Archivo: `humano_f_busto_v16.blend`.
