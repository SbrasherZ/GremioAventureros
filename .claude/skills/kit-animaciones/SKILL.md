---
name: kit-animaciones
description: Libro de animación de personajes del Gremio de Aventureros en Blender (clips por código sobre el esqueleto Humanoid de VRoid, con armadura y tela, horneados a FBX para Unity). Usar antes de crear, cambiar o revisar cualquier clip (caminar, correr, sentarse, dash, ataques, reposo) o cualquier pose animada, y al terminar, para anotar lo aprendido. Complementa al MCP de Blender, que no sabe nada de este esqueleto ni de este proyecto.
---

# Kit de animaciones: el libro

Cómo se hacen los clips de este proyecto por código en Blender: lo que el esqueleto tiene de raro, cómo posar sin romper la armadura ni la tela, cómo verificar y cómo exportar. **Cada sesión que toque un clip lee esto entero antes y lo actualiza al terminar** (Bitácora y la sección que corresponda). Caminar fue lo fácil; correr, sentarse y los dash dependen de que esto esté escrito.

Estado (2026-11-23): un clip, la caminata femenina con falda larga (`animacion_caminata_ik.py`). Nada probado en Unity todavía.

---

## 1. Antes de empezar (siempre)

1. Leer este libro entero y el script de clip más parecido **entero** (hoy `herramientas/blender/animacion_caminata_ik.py`). La primera caminata (`animacion_caminata.py`, por ángulos senoidales) queda solo como contraejemplo.
2. Si el clip toca armadura o tela, leer también `.claude/skills/kit-armaduras/SKILL.md` (§19 tela).
3. Mostrar al autor el plan del clip en pocas líneas (fases, contactos, qué se mueve del suelo, cuántos fotogramas) y esperar su sí. Él tiene opiniones fuertes sobre cómo se mueven sus personajes.
4. Todo vive en el script y se regenera. En el Blender del autor (MCP) solo se mira; nunca se arregla a mano.
5. Nada de "listo" sin el video mirado y las medidas de §8. Si se ve un defecto, se corrige antes de mostrar.

## 2. Lo que hay

| Archivo | Qué hace |
|---|---|
| `herramientas/blender/animacion_caminata_ik.py` | Caminata en el lugar por pies planificados + IK, horneada a FK. Plantilla de los clips nuevos |
| `herramientas/blender/animacion_encode.py` | PNG `f0001.png...` a MP4 con el codificador de Blender (no hay ffmpeg en la máquina) |
| `herramientas/blender/animacion_caminata.py` | Primer intento (senos). No copiar su método |
| Plugin `blender-agent-skills`, `skills/blender-animation/scripts/` | `loop_check.py` (usado: costuras de bucle), `bake_action.py`, `retarget.py` (sin probar) |

Entrada: `salida/Armaduras/falda_larga_v<semilla>.blend` (cuerpo, esqueleto, armadura, falda). Salidas en `salida/Animaciones/<clip>/` (ignorado por git) y videos en `docs/galeria/animacion/`.
Uso: `blender -b --factory-startup --python animacion_caminata_ik.py -- 3 [nosim] [video] [compare] [export]`. Corrida sin tela ~1 min; con tela, video y FBX ~6 min (en segundo plano).

## 3. El esqueleto (medido, no supuesto)

- Humanoid de VRoid, 59 huesos con dedos. Izquierda = +X. **En Blender el personaje mira a −Y**; el FBX lo gira 180° para Unity.
- **Todos los huesos tienen el mismo reposo local: X local = −X del mundo, Y local = +Z, Z local = +Y**, apunten adonde apunten (piernas, brazos, dedos). Nunca usar los ejes locales para decidir un sentido de giro: calcular el eje con la geometría (cabezas de huesos) y comprobar el sentido con una prueba (rotar 0,1 rad y mirar hacia dónde se mueve el punto). Esto causó la rodilla al revés (Bitácora 3).
- Giro positivo sobre X del mundo: punta del pie hacia abajo, brazo colgando hacia atrás, canilla con el tobillo hacia atrás.
- Tacón: `fl.heel(r)` gira Foot −28° y Toes +28° (locales) y sube la cadera `fl.LIFT` (0,0501 m, medido por `fl.heel_lift`, llamarlo antes). Con tacón: cadera (articulación) z 0,969, rodilla 0,590, tobillo 0,144; muslo 0,380 + canilla 0,447 = pierna 0,827 m. Taco: contacto en y ≈ +0,105 (detrás del tobillo); articulación de dedos en y −0,017, z 0,028.
- Brazos: `pg.pose_arms_down(r, 1)` los baja 78° desde la T (quedan 12° abiertos), palmas hacia el muslo. En la T las palmas miran a −Z.
- La falda larga está pesada solo a `Hips`, `LeftUpperLeg`, `RightUpperLeg`: **todo giro del muslo sobre su eje arrastra la falda**. Vigilar el giro del muslo (§8).

## 4. Cómo se posa un fotograma

Orden fijo en `pose_frame` (cada paso con `view_layer.update()`; `about(pb, punto, R)` gira un hueso y sus hijos con una rotación del mundo alrededor de un punto):
1. `pg.reset_pose`, manos relajadas (`relax_hands`, en la T), brazos abajo.
2. Pelvis: `Hips.matrix` = traslación (balanceo, altura) @ giro alrededor de la cabeza de Hips @ matriz de la pose de pie con tacón.
3. Columna deshace el giro de la pelvis y el pecho gira al revés; cuello y cabeza devuelven la mirada al frente.
4. Brazos (§6).
5. Piernas por IK (§5), después el pie con su orientación planificada y los dedos.
Se guarda `matrix_basis` de cada hueso de `KEYED` por fotograma; el horneado (§7) sale de ahí. Los dedos están en `KEYED`.

## 5. Pies y piernas: planificar dónde va el pie, no los ángulos

- **Plan del pie por fotograma**: posición del tobillo, inclinación del pie y flexión de dedos. En apoyo el pie con tacón queda en su pose de pie y el piso lo lleva a velocidad constante (cinta). Aterriza con la punta un poco arriba girando sobre el contacto del taco; despega girando sobre la articulación de los dedos, con los dedos planos en el piso (flexión de dedos = −inclinación).
- **En el aire**: curva Hermite entre el estado de despegue y el de aterrizaje, con las velocidades del apoyo en los extremos (sin quiebres) + una elevación `sin(π s^0.8)²` (pendiente cero en los extremos).
- **Altura de cadera**: la más alta que ambas piernas alcanzan con la rodilla a ≥ 5°, suavizada a sus primeros armónicos y bajada hasta que ningún fotograma pida más de lo que llega. El rebote sale solo (1,9 cm en la caminata).
- **IK de dos huesos** (`solve_leg`): (1) doblar la rodilla sobre su bisagra hasta la distancia cadera-tobillo buscada (bisección; elegir el sentido que manda el tobillo hacia atrás); (2) girar el muslo para llevar el tobillo al objetivo; (3) girar alrededor de la línea cadera-tobillo **hasta que el eje de bisagra de la rodilla quede perpendicular a la dirección de marcha**. Por el eje de bisagra, no por la posición de la rodilla: con la pierna recta la rodilla no tiene dirección (Bitácora 4).
- Todo periódico: el fotograma CICLO+1 es el 1. Las fases se calculan con módulo.

## 6. Brazos y manos (lo que se ve robótico si falta)

Técnica de animadores ("successive breaking of joints"): el hombro inicia, lo siguen brazo, antebrazo, mano y dedos, cada uno con más retraso; la mano se arrastra y alcanza al brazo a la vuelta; el brazo hace un arco hacia el cuerpo al ir adelante; el codo se dobla más adelante y casi se estira atrás.
- Retrasos de la caminata (rad): hombro 0,15, brazo 0,35, codo 0,65, mano 0,95, dedos 1,25. Arrastre de la mano = swing(retraso mano) − swing(retraso brazo).
- **Mano relajada** (`relax_hands`, en la T): cerrar el abanico de dedos hacia el medio (65 %), pulgar 18° hacia el índice, muñeca 10° hacia la palma, curvar cada dedo sobre su propia bisagra (dirección del dedo × normal de la palma), más hacia el meñique (índice 22/30/20 ... meñique 36/44/28). Los dedos de la T de VRoid sin tocar se ven como mano de bailarina abierta (Bitácora 6).
- Antebrazo girado 8° para que las palmas miren al muslo y un poco atrás. Comprobar la normal de la palma por cálculo (la de la izquierda debe dar ≈ −X).
- **Manos contra la falda** (`clear_hands`): medir por fotograma cuánto entran los dedos en la falda y abrir el brazo lo justo, suavizado en el ciclo. Medir contra la falda pegada a huesos y reportar contra la simulada.

## 7. Hornear y exportar

- Claves de cuaternión en `KEYED` + ubicación solo de `Hips` (Humanoid no usa traslaciones de otros huesos). Al poner claves, invertir el cuaternión si su producto punto con el anterior es negativo (si no, la interpolación da la vuelta larga).
- Fotogramas 1..CICLO+1, el último igual al primero. Para mirar en Blender, reproducir 1..CICLO (si no, el fotograma repetido es un tirón).
- FBX (`export_clip`): girar el esqueleto 180° en Z, `axis_forward="-Z"`, `axis_up="Y"`, `add_leaf_bones=False`, `use_armature_deform_only=True`, `bake_anim_use_all_actions=True` (si no, la toma se llama `rig|Scene`), sin mallas. Verificar reimportando: 1 esqueleto, 59 huesos, una acción 1..CICLO+1.
- Sin probar: importar en Unity como Humanoid, el avatar contra el del personaje y si los dedos llegan. Primer pendiente cuando Unity esté libre.

## 8. Verificar: números y después ojos

Números que imprime el script (comparar con los de la Bitácora):
- `loop_check` (plugin): bucle cerrado, sin saltos. Un "kink" en el pie justo al aterrizar es el pie apoyándose; uno en otro lugar es un error.
- Pie apoyado: velocidad constante igual a la planificada, deriva vertical 0, bota contra el piso entre −3 y +1 mm, despeje del pie en el aire ≥ 10 mm.
- Fallo de IK (debe ser 0), giro del muslo para enderezar la rodilla (pocos grados; si da ~180 la rodilla dobla al revés, el script corta).
- Doblez del tobillo contra la pose de tacón: la bota y la greba chocan si pasa mucho (Bitácora 2). Mirar primeros planos.
- Dedos dentro de la falda: 0 mm con la falda pegada a huesos.

Ojos, en este orden: (1) primeros planos de pies y manos con el MCP (`look`, modo `frames`, `distance` 0,9); (2) vista general 3/4 y perfil; (3) el video armado (2×2: 3/4 y perfil, tela sobre huesos y tela simulada) y la comparación con la versión anterior lado a lado (`compare`).

## 9. El MCP de Blender (lo que no trae)

El conector maneja el Blender abierto del autor: ve, ejecuta Python y saca imágenes, pero no sabe nada de este esqueleto ni de las reglas de arriba. Para usarlo:
- El autor abre Blender y pulsa *MCP for Blender → Connect to MCP server* en la barra lateral del visor. Comprobar con `get_addon_status`.
- Antes de abrir un archivo, `get_scene_info`: abrir reemplaza su escena. Si hay algo sin guardar, preguntar.
- Abrir el `.blend` que guardó el script (`salida/Animaciones/<clip>/...`), ocultar el esqueleto (`hide_set(True)`, la malla sigue deformando), rango 1..CICLO, 30 fps, sombreado Material, y reproducir con `screen.animation_play` dentro de `context.temp_override(window, area, region)` del visor 3D.
- `look` con `mode="frames"` y `frames=[...]` para tiras; `view` como vector desde el objeto hacia el ojo (`[1,-0.3,0]` = lateral, un poco de frente).
- Sirve para encontrar lo que los números no dicen (la rodilla al revés se vio así). Lo que se encuentra se arregla en el script y se regenera.

## 10. Clips que vienen (planes, sin hacer)

Mismo método: fases → contactos → plan de pies y cadera → IK → brazos en cadena → horneado. Lo nuevo de cada uno:
- **Correr**: apoyo < 50 % del ciclo, hay fase de vuelo (ningún pie en el piso), sin doble apoyo. La cadera baja en medio del apoyo (al revés que caminar), tronco inclinado adelante, codos ~90° y brazos con más amplitud. Con tacón: preguntar al autor si corre sobre la punta. La falda va a ser lo más difícil: medir dedos y rodillas contra la tela.
- **Sentarse**: tres clips (pararse→sentarse, sentado en reposo, sentado→pararse). Contacto de la cadera con el banco (el banco de `fll.SIT_SIM`, entra desde 0,6 m), pies plantados todo el tiempo, manos a los muslos. La tela usa `SIT_SIM` (`pin_span` 0,15). Revisar la rodillera y la falda contra el muslo doblado (kit-armaduras).
- **Dash (adelante, atrás, costados)**: anticipación (bajar y cargar), impulso, desplazamiento, frenada, recuperación. Decidir con el autor si mueve la raíz (root motion) o lo mueve el código; propuesta pendiente de diseño: que `Core/` mande el tiempo y cada clip marque su fotograma de impacto, y el código estire tramos del clip (no eventos de animación). Al costado las piernas se cruzan o se abren: revisar rodilleras entre sí y la falda. Atrás: el pie que frena va de taco con tacón alto, revisar el tobillo contra la greba.
- En todos: la tela simulada sacude más; probar con varios ciclos y anotar en kit-armaduras §19 lo que la tela necesite.

## 11. Bitácora

1. (2026-11-23) Primera caminata por senos de cadera y rodilla: el pie apoyado se deslizaba y el pie en el aire hacía dos arcos (rodilla doblada tarde). **Regla**: planificar el pie y resolver la pierna con IK (§5).
2. (2026-11-23) El autor vio la bota "chocar con su propia bota": el cuello de la bota salía bajo el ruedo de la greba con el tobillo muy doblado sobre el tacón. Un límite duro del tobillo arregló a medias y dio un tirón en la costura del bucle (el autor lo vio como "un pequeño rebote en el segundo 1"). **Regla**: nada de `min/max` en una curva animada; límites suaves (`tanh`) o mejor el plan de §5.
3. (2026-11-23) Primera IK: la rodilla doblaba al revés porque el eje X local apunta a −X del mundo (§3), y el giro de enderezado rotaba el muslo 180°: la falda, pesada al muslo, giraba entera. Se vio en el MCP, no en los números. **Regla**: comprobar sentidos con una prueba, imprimir el giro del muslo, cortar si pasa 45°.
4. (2026-11-23) Enderezar la rodilla por la posición de la rodilla dio un tirón de 7-10° en el muslo al despegar (pierna recta). **Regla**: alinear el eje de bisagra.
5. (2026-11-23) Números de la caminata aprobable: recorrido 0,54 m por apoyo, 60 % de apoyo, 30 fotogramas, cadera −3,6 a −1,7 cm, pie 3,00 cm/fotograma, bota −2,1..+0,5 mm, despeje ≥ 11 mm, giro del muslo ±5°, doblez del tobillo −18..+2,5°.
6. (2026-11-23) El autor: "lo robótico que se ven las manos". Dedos rectos de la T, muñeca fija, brazo péndulo. **Regla**: §6 (cadena con retraso, mano relajada, arco).
7. (2026-11-23) El autor: los dedos atraviesan bastante la falda (vista de frente). **Regla**: `clear_hands` en cada clip con falda; 12 mm de margen contra la falda pegada a huesos. En la caminata entraban 43 mm; quedó a 12 mm por fuera abriendo cada brazo hasta 7,2° (3 rondas).
8. (2026-11-23) La falda simulada sube el ruedo a las rodillas con varios ciclos (la ve el chat de tela). Las imágenes del otro chat salen del mismo código (`fll.WALK_SIM`, `fll.colliders`); no crear tela nueva.
