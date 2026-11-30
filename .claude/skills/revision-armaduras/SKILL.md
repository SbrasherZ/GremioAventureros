---
name: revision-armaduras
description: Puerta de calidad de armaduras y ropa del Gremio de Aventureros antes de mostrarle una pieza al autor. Correr `herramientas/blender/calidad.py` sobre el kit (piel a la vista, choques, placas que vuelan, despegue, por pose, contra una línea base) y pasar las hojas y primeros planos a un revisor con contexto limpio que las compara con el catálogo de defectos numerado (D01...). Usar al terminar cualquier pieza o corrección de armadura o prenda, antes de mandar hojas, y para anotar cada corrección nueva del autor como defecto.
---

# Revisión de armaduras: puerta de calidad y catálogo de defectos

Casi todo lo que el autor devuelve son defectos chicos que se pueden **medir** (piel entre placas, una placa que vuela, un choque en una pose) o que se repiten (se lee como flor, como pañal, como tubo). Esta skill los atrapa antes de que él los vea. Va junto al libro `.claude/skills/kit-armaduras/SKILL.md`: el libro dice cómo hacer la pieza, esto dice cómo revisarla.

## 1. Cuándo

Al terminar una pieza, una variante o una corrección, **antes** de mandar cualquier hoja (`SendUserFile`) o de decir "listo". También al cambiar un eslabón de la cadena (§2 del libro): las piezas de abajo se miden contra las de arriba.

## 2. La puerta (`calidad.py`, sin ventana, minutos)

```
cd E:\GremioAventureros\herramientas\blender
D:\Blender\blender.exe -b salida\Armaduras\<kit>.blend --python calidad.py -- [piezas] [arq=completa|falda|corto|masculino] [poses=abajo,guardia] [base] [noqa] [nocrops] > salida\calidad_<kit>.txt 2>&1
```

- `<kit>` es el `.blend` con el esqueleto, el cuerpo VRoid y las piezas puestas (`brazos_f`, `faldas_f`, `faldas_largas_f`, `kit_f_v3`...). Sin nombres de pieza mide todas; con nombres (prefijos) mide esas y usa las demás como vecinas.
- Poses: las de la tabla 9 del libro (abajo, T, adelante, codo, arriba, guardia, paso, y en la mujer muslo45 y sentada), con tacón y claves `Sit` como en Unity. Más las de extremo (`codo135`, `rodilla120`, `seiza`, `cuclillas`, desde el 2026-11-25), que solo avisan: no entran en la base ni en el veredicto. También avisa la simetría de pesos por pieza (`simetria`).
- Sale en `salida/calidad/<kit>/`: `resumen.txt` (veredicto, regresiones, avisos), `informe.json` (todo), `piel_<pose>.png` (las 14 vistas con la piel prohibida en rojo), `articulaciones_<pose>.png` (axila, codo, cadera y rodilla izquierdas, de frente y de atrás en tres cuartos), `defectos.png` (primer plano de las manchas de piel más grandes, las islas que vuelan y los choques más hondos).
- **Línea base**: `herramientas/blender/calidad/<kit>.json` (va al repositorio). `base` la reescribe con la corrida actual: **solo después de que el autor aprobó la pieza** (o para la primera foto de una pieza ya aprobada). Sin base, el veredicto es `SIN BASE` y valen solo los avisos.
- **Veredicto**: `FALLA` si algo empeoró contra la base más que `TOL` (1 mm, 40 mm², 5 vértices o 10 %); el despegue falla en los dos sentidos (inflado o hundido). Código de salida 1.
- **Tela (D20)**: la puerta mide la tela sin simular (la malla pesada de Blender). Lo que la atraviesa (cuerpo, pierna o brazo ≥ 3 mm, u otra pieza con 20 caras cruzadas o más **de las que ya cruzaba en T**; la cintura sobre el calzón o el peto es capa de diseño) sale en la sección «Tela» del resumen: es la lista de lo que la simulación de Unity tiene que empujar, y cada pieza nombrada necesita su colisionador. No hace fallar la puerta. Límites en `HARD`. El autor, 2026-11-23: la tela choca con la piel, la armadura y la ropa civil y reacciona sola.

| Medida | Qué es | Cómo |
|---|---|---|
| `piel` | piel que no debería verse, por hueso, en mm² | render plano de 14 cámaras (8 alrededor a la altura de los ojos, 4 desde arriba a 20°, 2 desde abajo a −15°), la piel en rojo puro donde el arquetipo la tapa (`ALLOW`); manchas de 6 px o más, juntadas entre vistas si están a menos de 3 cm sobre el mismo hueso. Un hueco entre placas se ve acá |
| `cuerpo` | vértices de la pieza dentro del cuerpo sin brazos, y hondura | cara más cercana con su normal **y** paridad de rayo hacia abajo (las dos tienen que coincidir: el pliegue de la ingle sentada engaña a la normal) |
| `brazos` | vértices de la pieza dentro de la piel del brazo y la mano | solo caras de brazo puro (peso > 0,9): la raíz del brazo VRoid está dentro del torso; búsqueda a 2,5 cm (más lejos es el otro lado del brazo) |
| `pares` | caras que se cruzan entre dos piezas vecinas | `BVHTree.overlap` |
| `hundidas` | vértices de una pieza dentro de la cáscara de otra, y hondura | normal de la cara más cercana a menos de 1 cm; no cuenta contra tela de una capa (no tiene adentro) |
| `vuela` | islas sin nada (piel, otra pieza, otra isla) a menos de 1,5 cm | BVH de todo lo demás + árbol KD de la propia pieza |
| `despegue` | distancia de la pieza a la piel, p50 y p90 en mm | la referencia es la base, no un número fijo |
| `qa` | normales, z-fighting a 2 mm, pesos, caras degeneradas | `qa_check.py` de blender-agent-skills, pieza por pieza en reposo |

**Arquetipos** (`ALLOW`, piel que sí se puede ver): `completa` y `falda` = cabeza, cuello, brazos, manos, muslos, el costado de la cadera bajo el corte alto (`HIGH_CUT`, Hips hasta 6 cm sobre la articulación); la corva ya no (`KNEE_PIT` salió el 2026-11-23: la tapa la malla de la rodillera, y la piel de canilla a la vista tiene que dar 0); `corto` suma vientre (Spine, Chest); `masculino` = cabeza, cuello y manos; `cuero` (cuero ligero de mujer, 2026-11-28) = lo de `completa` más vientre, pecho alto, hombros, canillas y la cadera por encima de la articulación + 3 cm: queda prohibido el busto (huesos `Bust`), la pelvis y los pies. Un arquetipo nuevo con más piel (escote, espalda) se agrega ahí con su región; si la región por huesos no alcanza, pintar una máscara.

**Lo que no ve**: proporción, gusto, siluetas parecidas entre semillas, sombreado, bordes dentados, colores. Para eso está el revisor (punto 3). Tampoco ve el lado derecho de cerca (las articulaciones son las izquierdas) ni la tela simulada de Unity.

## 3. El revisor con contexto limpio

La sesión que hizo la pieza no se revisa sola: se ancla en lo que hizo. Después de la puerta, lanzar **un subagente nuevo** (Agent, `general-purpose`, sin `fork`) con este encargo, cambiando las rutas:

> Sos revisor de armaduras de un juego anime isekai. No hiciste esta pieza. Leé `E:\GremioAventureros\.claude\skills\revision-armaduras\SKILL.md` sección 4 (catálogo de defectos) y la sección 12 de `E:\GremioAventureros\.claude\skills\kit-armaduras\SKILL.md` (gusto del autor). Mirá estas imágenes con Read: [hoja de la pieza en docs/galeria/personajes/...], `salida/calidad/<kit>/defectos.png`, `articulaciones_<pose>.png` de [poses que tocan la pieza], `piel_<pose>.png`; y leé `salida/calidad/<kit>/resumen.txt`. Rojo puro = piel que debería estar tapada. Devolvé una lista: severidad (bloqueante / mayor / menor), número de defecto del catálogo (o NUEVO), pose y vista, qué se ve, en una línea cada uno. Bloqueante = el autor lo devolvería. No propongas arreglos de código; no digas que algo está bien si no lo miraste.

- Bloqueante o mayor: arreglar y volver a correr la puerta antes de mostrar. Menor: decirlo en el informe al autor.
- Un defecto `NUEVO` que el autor confirme entra al catálogo (punto 4); si se puede medir, sumar la medida a `calidad.py`.

## 4. Catálogo de defectos

Cada fila es una corrección real del autor (o del coordinador) del libro §12 y la Bitácora. **Medida** = la puerta lo ve; **ojo** = lo tiene que mirar el revisor. Al agregar, numerar a continuación; no renumerar.

| # | Defecto | Ejemplo del autor | Dónde se ve | Medida |
|---|---|---|---|---|
| D01 | Piel a la vista entre placas (hueco) | «piel desnuda entre placas abarata todo» (11-21); espalda y sisa entre espaldar y hombrera | primeros planos de axila, cintura, rodilla | `piel` |
| D02 | Placa que vuela: no se apoya ni se ve sujeta | ala de la rodillera a 5,6 cm: «los redondeles parecen que vuelan» | perfil, tres cuartos | `vuela`, `despegue` |
| D03 | Inflado, hinchado de perfil | nervio de 3 cm; «está como muy inflado»; ristre como un rollo | perfil | `despegue` (ojo para la forma) |
| D04 | Se ensancha (barril), sobre todo la femenina | «queda bastante deforme, se ensancha toda la armadura» | frente | ojo; `despegue` p90 |
| D05 | El brazo atraviesa la armadura | brazos contra el faldar (18° de apertura); brazo por el peto en guardia | guardia, adelante, abajo, de cerca | `brazos`, `pares` |
| D06 | Choque en una pose (pieza dentro de otra o del cuerpo) | hombreras con brazos adelante; faldar sentada; cubrenuca contra la gola | cada pose | `cuerpo`, `hundidas`, `pares` |
| D07 | Pieza que se estira como un poste al mover la cadera (vértices sin peso) | gola sin pesos al sentarse | sentada, guardia | `cuerpo` hondo en sentada; `qa` pesos |
| D08 | Variantes que casi no cambian la silueta | «las 4 variantes parecían iguales» | hoja de variantes | ojo |
| D09 | Se lee como flor, sol, roseta o alas | ala de la codera; «no la hagas como alas» | perfil, codo doblado | ojo |
| D10 | Pieza de articulación que no se lee mecánica | codera y rodillera: copa + láminas, sin ala | codo, rodilla | ojo |
| D11 | Se lee como pañal o short | corte horizontal del calzón; casco de cadera que se cierra | frente | ojo |
| D12 | Se lee como cartuchera | láminas de cadera angostas | frente, tres cuartos | ojo |
| D13 | Láminas en abanico o tutú al sentarse, o apuntando arriba | falda de placas sentada | sentada | ojo; `cuerpo` sentada |
| D14 | Armadura más larga que la bota (o lo de abajo) | puntera de acero 4 cm más allá del pie | perfil del pie | ojo |
| D15 | Pelo con bulto bajo el casco o atravesando el espaldar | melena bajo la cola de la celada | espalda, tres cuartos | ojo |
| D16 | Asoma la ropa interior pintada por un corte | corpiño blanco por la sisa honda o el escote | primeros planos | ojo (es textura, no geometría) |
| D17 | Muñón o pestaña colgando sobre piel | punta del ala de la gola sobre la sisa recortada | esquina gola/sisa | ojo; a veces `piel` |
| D18 | Borde dentado o reborde roto | corte de sisa con pendiente alta respecto de las columnas | primeros planos | ojo |
| D19 | Raya o mancha de sombreado | salto de densidad de columnas; filas gruesas en estrías | tres cuartos | ojo |
| D20 | Pierna o mano atravesando la tela (en el juego: falta un colisionador) | falda larga al paso; manos en la falda acampanada; pierna y greba por la falda larga en guardia (autor, 2026-11-23) | paso, guardia, abajo, sentada | sección «Tela» del resumen; lo que vale es la prueba de Unity (libro 19) con 0 adentro |
| D21 | Abierta donde la prenda real es cerrada | falda corta partida adelante: «la falda es sin corte» | frente al paso | ojo |
| D22 | Tela que se lee como tubo, disco, caja, mantel o papel mojado | falda sentada, vuelo al paso | sentada, paso | ojo |
| D23 | Capas en z-fighting o sin la regla 4.4 | láminas a la misma altura | primeros planos | `qa` (eps 2 mm), `hundidas` |
| D24 | Lado derecho que no sigue a su hueso (grupos del espejo mal) | piezas derechas quietas | poses asimétricas | `cuerpo`/`pares` muy altos de un solo lado |
| D25 | Pie descalzo bajo el escarpe | bota de cuero debajo | pie | `piel` (Foot) |
| D26 | Color que se lee mal (beige por blanco, lavado) | «blanco hueso» se veía beige | hoja | ojo |
| D27 | Tapa los ojos o la cara | borde del cuenco sobre el párpado | frente de la cabeza | ojo |
| D28 | Antena o aleta (lámina fina parada) | cresta fina; aleta de la copa hacia el cuello | frente, perfil | ojo |
| D29 | Recargado: lo de la escuela en cada placa | hombrera gótica como gorguera o repollo | frente | ojo |
| D30 | Pieza chica o achatada que no se entiende (gorra, rayas) | hombrera de láminas cortas | frente | ojo |
| D31 | Ranura entre placas articuladas al doblar (se ve la malla o el hueco) | rodilla femenina sentada desde abajo: «se ven la separación de las cosas de acero» (11-23) | sentada, rodilla a 90°, desde abajo en tres cuartos | ojo; corte sagital de la rodilla (ángulos de cada placa, vuelta 4) |

| D32 | Plastilina: material sin mapas 2K, o pieza sin UV (un solo texel plano) | «TODO va con texturas 2K … para que no se vea como plastilina» (11-27) | primeros planos de cinto y adornos | ojo |
| D33 | Ropa interior o sostén a la vista como si fuera la prenda; pecho destapado por un corte | pesada con `peto_corse_f` sin nada debajo: «no tan abierta» (11-28) | frente y tres cuartos con busto 70 y 100, ampliado | `piel` con `arq=cuero` (huesos `Bust`); `cuero_ligero.bare_cup` |
| D34 | Defecto que solo se ve ampliado (agujero en una costura, borde serruchado, suela desflecada) | cuadrado de piel en el pezón con busto 100, invisible a 420 px | cada figura recortada y ampliada, una por una | ojo |
| D35 | Placa que sale en horizontal como visera o ala, con el canto a la vista; cuello o anillo como tubo recto lejos del miembro | faldón del gorjal sobre el jubón en los petos de busto grande: «la parte de arriba queda mal» (11-28) | perfil y tres cuartos del cuello y los hombros, ampliado, con busto 0, 35, 70 y 100 | ojo; `despegue` p90 del peto; `pares` hombreras-peto |
| D36 | Capa con pesos de piel que sale por la placa rígida que la tapa (astilla, parche) al mover el brazo | malla de la axila por el peto del Caballero; se tomó por una «astilla» de la Épica (11-30) | guardia, brazos arriba, adelante; primer plano del borde de la sisa | ojo; `pares` no lo ve (misma pieza) |
| D37 | Pieza recta (cinto, correa ancha) sobre una cadera en pendiente: un borde al aire | cinto del Caballero despegado (11-30) | perfil | distancia al soporte, p90 ≤ 4 mm |

## 5. Línea base actual

| Kit | Fecha de la base | Qué cubre |
|---|---|---|
| `brazos_f` | 2026-11-25 | kit femenino completo con calzón y placa de vientre; coderas con láminas bajo la copa y `Elbow_L/R` (aprobadas) |
| `faldas_f` | 2026-11-23 | kit femenino con falda corta de tela y medias |
| `faldas_largas_f` | 2026-11-23 | kit femenino con falda larga (sin enagua ni escarcelas) |

Las bases se tomaron sobre piezas que el autor todavía no revisó del todo: **no dicen que esté bien**, solo que no empeore. Lo que ya marcan está en la Bitácora del libro (2026-11-23).
