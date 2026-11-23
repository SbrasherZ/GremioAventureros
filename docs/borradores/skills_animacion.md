# Skills, plugins y MCP para animación de personajes

Investigación del 2026-11-23. **Solo investigación: no se instaló ni descargó nada, no se tocó `Juego/`.**
Marca: **[V]** = leí el archivo real (SKILL.md o código) en GitHub o en el disco; **[D]** = solo la descripción, el listado o un buscador. Nada se probó en ejecución.

## Resumen

1. **No existe una skill hecha para lo nuestro** (combate con tiempos fijados por `Core/`, clips encima de IK procedural, personaje VRoid con armadura pesada). Lo que hay es genérico.
2. **Lo mejor ya está en la máquina del autor**: el plugin `blender-agent-skills` (repo EL4CTEO/blender-skills), el mismo que usa `kit-armaduras`, hoy **apagado** en `.claude/settings.local.json`. Trae `blender-animation`, `blender-character-rigging` y `blender-export-pipelines`, con scripts de retargeting, horneado y revisión de bucles. Costo de adoptarlo: prenderlo solo en chats de Blender (política que ya existe).
3. Para Unity solo hay una skill de Animator decente (`unity-animation`), útil pero incompleta para nosotros. El resto de Unity (plugin oficial, MCP) no sirve hoy o choca con las reglas del proyecto.
4. **Recomendación**: no instalar nada nuevo. Prender el plugin de Blender en los chats de animación y **escribir nosotros `kit-animaciones`**, tomando de afuera solo ideas y tablas de tiempos.

## Ranking

| # | Hallazgo | Para qué sirve acá | Veredicto |
|---|---|---|---|
| 1 | `blender-agent-skills` (ya instalado, apagado) | Animar, retargetear, hornear y exportar desde Blender | **Usar** |
| 2 | `unity-animation` (gamedev-skills) | Animator, blend trees, capas con máscara, IK humanoide | **Sacar ideas** o instalar si el autor quiere |
| 3 | Tabla de tiempos de combate de `arjun988/blender-skills` | Números de anticipación, golpe, seguimiento, recuperación | **Copiar la idea**, no instalar |
| 4 | `animation-principles` (dylantarre) | Principios clásicos aplicados a juegos | Descartar (poco nuevo) |
| 5 | MCP de Unity (CoplayDev, IvanMurzak) | Crear clips y controladores desde el editor | **Ahora no**: exigen Unity abierto |
| 6 | Plugin oficial de Unity | Skills de Unity de la propia empresa | **Ahora no**: ninguna es de animación |

## Hallazgos con ficha

### 1. blender-agent-skills (EL4CTEO/blender-skills) — el que ya tenemos
- Enlace: https://github.com/EL4CTEO/blender-skills · MIT · 2.713 estrellas · último cambio 2026-11-21 [V metadatos].
- Está en `~/.claude/plugins/marketplaces/blender-agent-skills`, instalado y apagado [V].
- **`blender-animation`** [V, leída completa]: acciones con casillas (slots) de Blender 5, flujo de estudio (bloqueo → intermedios → spline → pulido), un clip por acción, bucles, FPS, movimiento de raíz, NLA, biblioteca de poses y trampas conocidas. Scripts en `scripts/`: `loop_check.py` (detecta saltos entre el último y el primer fotograma), `bake_action.py` (hornea un rig de control al esqueleto de exportación, un clip por acción), `retarget.py` (pasa mocap de Mixamo o BVH al rig destino con mapa automático de huesos) [V existen; no los corrí].
- **`blender-character-rigging`** [V cabecera]: Rigify, IK/FK, pesos, esqueletos para Unity, pruebas de deformación.
- **`blender-export-pipelines`** [V cabecera y grep]: preajustes `unity` y `unity_skeletal`, notas de rigs Humanoid y clips, comprobación de ida y vuelta de escala.
- Revisión visual: la skill dice usar `look(mode="frames", frame_count=8)` del MCP de Blender para ver tiras de fotogramas [V en la skill; no probé que el `look` conectado acepte ese modo]. Esto responde al pedido del autor de «ver cómo se ven».
- Encaje: **alto**. El retarget calcula el giro de cada hueso respecto del reposo en el espacio del mundo, así que no depende de rolls ni de ejes (el libro de armaduras advierte que los huesos VRoid apuntan todos a +Z con reposo identidad: encaja con esa promesa, **sin probar**).
- Riesgos: (a) apunta a **Blender 5.3** y el autor tiene **5.2.1 LTS** (`D:\Blender`); las casillas de acciones ya existen en 5.x, pero puede fallar algo. (b) Es genérico: no sabe de combate ni de nuestro rig. (c) Apagado a propósito para no gastar contexto (memoria «Blender plugin off by default»).

### 2. unity-animation (gamedev-skills/awesome-gamedev-agent-skills)
- Enlace: https://github.com/gamedev-skills/awesome-gamedev-agent-skills (carpeta `skills/unity/unity-animation`) · Apache-2.0 · 10.385 estrellas · último cambio 2026-11-12 [V metadatos].
- Leí `SKILL.md` (188 líneas) y `references/blend-trees-and-ik.md` [V]: Animator, parámetros con hash, blend trees 1D/2D, capas con Avatar Mask, raíz vs movimiento por código, `OnAnimatorIK`, construir un `.controller` desde código de editor, lista de fallas típicas. Apunta a Unity 6.3 LTS (nosotros 6000.5.2).
- **Lo que no cubre** (buscado en el texto): eventos de animación, el paquete Animation Rigging, la API Playables, y animación procedural encima de clips. Justo lo que más nos importa.
- Encaje: **medio**. Bueno como base de conocimiento de Animator; hoy el proyecto **no tiene ningún Animator** y las reglas de combate viven en `Core/`.
- Riesgos: su ejemplo de espera con `WaitForSeconds(info.length)` y los ejemplos de `Time.timeScale` del otro repo (ver 4) no sirven con reglas deterministas en `Core/`. Hay que leerla con criterio.

### 3. Tabla de tiempos de combate (arjun988/blender-skills)
- Enlace: https://github.com/arjun988/blender-skills · MIT · 4.668 estrellas · 94 skills · último cambio 2026-11-06 [V metadatos].
- Leí `animation/SKILL.md` y `references/combat-animation.md` [V]: ciclos de caminata/carrera/idle, y a 30 fps: anticipación 4–8, golpe 2–4, seguimiento 4–8, recuperación 8–16; reacción al golpe 2–4 de pose de impacto y 8–12 de retroceso; ligero 20–24 y pesado 30–40 en total; cancelar al 60 %.
- Encaje: los **números** sirven como punto de partida para `kit-animaciones`. La skill en sí **repite** a la de EL4CTEO, así que no conviene instalar las 94.
- Riesgo: genérica (Godot, Unity, Unreal); los fotogramas son del autor del repo, no verificados contra juegos reales.

### 4. animation-principles (dylantarre)
- Enlace: https://github.com/dylantarre/animation-principles · MIT · 174 estrellas [V metadatos].
- Leí `skills/01-by-domain/game-development/SKILL.md` [V]: los 12 principios con ejemplos de motor (hit-stop de 2 a 5 fotogramas, exagerar 20-30 %). Superficial.
- **Descartar**: su ejemplo de hit-stop usa `Time.timeScale = 0`, que congelaría el pueblo entero y los chats de viewers. Si queremos hit-stop, se hace por figura.

### 5. MCP de Unity (CoplayDev/unity-mcp e IvanMurzak/Unity-MCP)
- https://github.com/CoplayDev/unity-mcp (MIT, 16.129 estrellas) tiene herramientas `AnimatorControl`, `AnimatorRead`, `ClipCreate`; https://github.com/IvanMurzak/Unity-MCP (Apache-2.0, 4.682 estrellas) tiene una extensión Animation [V solo nombres de archivos del repo; no probados].
- **Choque con el proyecto**: controlan el **editor abierto**; el proyecto dice que otros chats usan Unity y que las pruebas solo corren con el editor cerrado. Riesgo de pisarse. Dejar para cuando haya un chat dedicado a animación con Unity propio.

### 6. Plugin oficial de Unity
- Repo https://github.com/unity-technologies/unity-agent-plugin (licencia sin declarar: NOASSERTION), versión 0.1.9-beta [D listado del catálogo + V metadatos].
- Sus 33 skills (listadas en el catálogo): UI, física, URP, multijugador, audio, `unity-cli`, etc. **Ninguna de animación** [V en el listado].
- `unity-cli` apunta al mismo problema del editor: descartado por ahora.

## Descartados

- `kevinbadi/blender-skills`: enfocado en producto y cámaras, sin licencia declarada, último cambio abril [V metadatos].
- `artemnovitckii/claude-animation-skills` (https://github.com/artemnovitckii/claude-animation-skills, 1.102 estrellas, licencia sin declarar en la API: NOASSERTION, último cambio 2026-11-17) [V README y lista de archivos]: 11 skills que hacen **videos verticales para reels** (MP4 con three.js, HTML, ffmpeg y Playwright): mapas de ruta, gráficos de línea, estilo Minecraft, low-poly, explicadores con figuras de palitos. No anima personajes riggeados, no toca Blender ni Unity, y su instalador pide macOS/Linux. No sirve para clips de combate; a lo sumo, para un tráiler o reel de promoción más adelante.
- `animation-studio` (catálogo de Anthropic): hace cortos 2D en MP4 por código; nada que ver [D].
- `omer-metin/skills-for-antigravity` (`rigging-animation`, `animation-systems`): genéricos, para Maya/Blender/Unity/Unreal, hechos para otro agente; solo vi la descripción y los nombres de archivo [D].
- `dev-gom` `blender-toolkit`, skills sueltas de skillsmp, `blender-rig-audit` de claudskills.com: solo listados [D]; sin motivo para fiarse.
- `unity-perf`, `Game Trend Skills`: no son de animación.

## Lo que ninguna skill resuelve (hay que decidir con el autor)

Estas son mis conclusiones, no hallazgos de las fuentes.

1. **Quién manda en el tiempo.** `Core/` fija preparación, impacto y recuperación. Un Animator con clips trae su propio tiempo. Propuesta: cada clip lleva el fotograma de impacto marcado, y el código lo reproduce por tramos (preparación, impacto, recuperación) acelerando o frenando el clip para que el impacto caiga justo cuando `Core/` dice. Así no se usan eventos de animación y la regla sigue mandando («las reglas deciden, la animación solo muestra», decisión del 2026-11-17).
2. **Clips + IK propio.** Hoy codos, rodillas y pies plantados son código. Con clips, ese código pasaría a ir **encima** (`LateUpdate` o Animation Rigging). Conviene decidir qué queda procedural (pies, inclinación por golpe, mirada) y qué pasa a clip (los ataques de cada arma).
3. **Dónde se edita.** Los clips de Kevin Iglesias son Humanoid y Unity guarda el movimiento humanoide como «músculos» que no se editan fuera de Unity [D, un buscador]. Para modificarlos hay que abrir el FBX fuente en Blender, retargetear a `humano_f`/`humano_m`, editar, hornear y volver a exportar. Es el recorrido que cubre `blender-animation`; hay que probarlo con **un** clip antes de prometer nada.
4. **Armadura y clips.** El libro de armaduras registra que con los brazos a menos de 18° las manos atraviesan faldar y escarcelas, y que las hombreras chocan con los brazos arriba. Cada clip que se baje hay que revisarlo con el kit pesado puesto.
5. **Licencia de los packs.** No pude leer la licencia del pack gratis de Kevin Iglesias en su página: una lista de itch.io dice «libre de regalías, comercial permitido» [D, secundaria]; el pack de pago usa la licencia estándar de la Asset Store [D]. Antes de usarlo en el juego, leer la licencia en la ficha y anotarla en `Juego/Assets/Terceros/LEEME.md` (regla del proyecto: el autor aprueba cada descarga).

## Cómo se estructura una skill buena (modelo: `kit-armaduras`)

Lo que hace bueno al libro de armaduras, y vale para animación [V, leído]:

- **Cabecera con descripción que dice cuándo usarla** y la obligación de actualizarla al terminar.
- **Meta explícita** («con pedir una armadura salga bien al primer intento») y estado (alfa, qué está aprobado).
- **Antes de empezar** numerado (leer el libro, leer el script más parecido, cargar las skills de Blender, mostrar el enfoque al autor).
- **Cadena de scripts** en tabla (qué lee, qué deja, argumentos), con comandos copiables.
- **Datos duros del cuerpo** (huesos, ejes, medidas) para no volver a medirlos.
- **Método y trampas** con el porqué de cada regla (pesos, choques).
- **Poses y hojas de revisión** estandarizadas, para comparar siempre igual.
- **Gusto del autor**: lo que aprobó y lo que corrigió, con fecha.
- **Números que funcionaron**, **pendientes**, **lista para una pieza nueva** y **bitácora** (se agrega, no se borra).

## Esqueleto propuesto de `kit-animaciones` (no escrito)

Ruta: `.claude/skills/kit-animaciones/SKILL.md`. Descripción: «Libro de animaciones del Gremio: clips de combate, locomoción y reacciones sobre el cuerpo VRoid (Blender → Unity Humanoid). Usar antes de crear, editar o importar cualquier clip, y al terminar para anotar lo aprendido.»

1. **Antes de empezar**: leer el libro, `kit-armaduras` §3 (cuerpo) y §9 (poses), `Core/` de combate (tiempos), y prender `blender-agent-skills` solo para ese chat.
2. **Reglas de tiempo** (de `Core/`): tabla arma → preparación / impacto / recuperación en segundos, y la regla «el código estira el clip, el clip marca el impacto».
3. **El rig**: huesos Humanoid + `Root` de `humano_m`/`humano_f`, reposo en pose T, huesos +Z con reposo identidad, qué se anima y qué no (nada de escala de huesos; pelo, Cloth y faja van por física).
4. **Cadena de scripts** en `herramientas/blender/` (importar clip → retargetear → editar → `loop_check` → hornear → exportar FBX de clips → verificar) y los comandos.
5. **Importación en Unity**: Humanoid, Avatar del cuerpo, ajustes de bucle y de raíz (movimiento en el lugar), nombres `AN_<Personaje>_<Accion>`; qué queda en `Editor/`.
6. **Capa procedural encima**: pies, inclinación por golpe, mirada y codos/rodillas, y cómo conviven con el clip.
7. **Hojas de revisión**: tira de fotogramas (8–12 cuadros) por clip y por arma, siluetas, y la prueba con armadura pesada puesta.
8. **Lectura de combate**: reglas de anticipación y seguimiento para que cada habilidad se entienda (silueta clara en el golpe, preparación visible en enemigos con pesado, sin indicador en pantalla: decisión del 2026-11-17).
9. **Gusto del autor**, **números que funcionaron**, **pendientes y límites**, **lista para un clip nuevo** y **bitácora** (vacíos al principio).

## Qué recomiendo

1. **Prender `blender-agent-skills` en el chat de animación** (cambio en `.claude/settings.local.json`, solo ese chat). Costo: cero descargas.
2. **Prueba de humo, un clip**: tomar un clip de un pack aprobado, retargetearlo a `humano_f` con `retarget.py`, revisarlo con `loop_check.py` y verlo en tira de fotogramas. Si anda, el recorrido sirve; si no, sabemos antes de comprar nada.
3. **Escribir `kit-animaciones`** con el esqueleto de arriba, empezando por las secciones 1, 2 y 3.
4. No instalar skills de Unity por ahora; si el autor quiere, copiar el patrón de controlador por código de `unity-animation`.

## Qué aprobar primero

**¿Apruebas que prenda `blender-agent-skills` solo en el chat de animación y haga la prueba de humo con un solo clip (necesita que me indiques cuál pack bajar primero, o dejo uno de Kevin Iglesias FREE a tu elección), antes de escribir `kit-animaciones`?**

## Prueba de humo (2026-11-23): caminata con falda larga

Pedida por el autor: un clip, con el personaje de falda larga (el de la captura: lana ocre, abierta al frente, grebas con tacón), para ver cómo se comporta la tela. **El clip lo hice yo desde cero**, sin bajar ningún pack: así no hizo falta aprobar una descarga y se probó el recorrido Blender → FBX con lo que ya está en el proyecto. El plugin `blender-agent-skills` no se prendió en `settings.local.json`: usé sus scripts directo desde su carpeta (`loop_check.py`), así los otros chats no cargan el plugin. `retarget.py` y `bake_action.py` **no se probaron**: no había clip externo que retargetear.

- **Qué es**: `herramientas/blender/animacion_caminata.py`. Abre `salida/Armaduras/falda_larga_v3.blend` (kit completo, semilla 3: la más parecida a la captura; la semilla exacta de la captura no se sabe), pone 31 fotogramas a 30 fps en el esqueleto Humanoid con las ayudas del proyecto (`pg.rotw`, tacón de `fl.heel`), lo revisa con `loop_check`, mide los pies, simula la falda y exporta el clip. Argumentos: semilla, `nosim`, `nosheet`, `export`.
- **Salidas** (en `salida/Animaciones/`, ignorada por git): `AN_humano_f_Walk.fbx` (solo esqueleto + clip), `caminata_f_v3.blend`; hoja en `docs/galeria/animacion/caminata_prueba.png` (8 fotogramas, 3/4 y perfil, con la tela sobre los huesos y con la tela simulada).
- **Verificado**: el bucle cierra (`loop_check`: 0 saltos y 0 tropiezos tras suavizar el codo); el FBX se reimporta con 59 huesos y una toma de 1 a 31 (en Blender sale con nombre `humano_f_rig|humano_f_rig|AN_humano_f_Walk`; cómo la nombra Unity no se vio). La caminata se lee como caminata, con el tacón puesto.
- **Lo que mostró la tela** (importante):
  1. **Tela sobre los huesos** (como se exportaría hoy): la falda se abre y sigue a cada muslo bien, pero **la rodillera atraviesa la tela** en el paso adelante (fotogramas 21 y 25).
  2. **Tela simulada en ciclo continuo** (Blender Cloth, mismas cápsulas de muslo y canilla y cono de cadera que usará Unity): al repetir los pasos **el ruedo se va subiendo y se junta a la altura de las rodillas**, como un pantalón bombacho, y al arrancar se abre un volado a un lado. En la hoja de la semilla con un solo paso (`femenina_faldas_largas.png`) no se veía porque solo simula un paso. Es un resultado de Blender; **Unity Cloth puede comportarse distinto** y no se probó. Pero es la advertencia para el Cloth del juego: las cápsulas por sí solas no alcanzan para una falda larga que camina varios pasos.
  3. Sin animar la tela de verdad, cualquier clip con falda larga necesita una revisión con **varios ciclos**, no con un fotograma.
- **Pies**: con solo rotaciones a mano (FK) el tobillo dibuja un arco: 12,7 cm de elevación en el paso y velocidad de apoyo entre 2,2 y 6,0 cm/fotograma (un pie plantado iría constante). Para pies firmes hace falta un paso de IK sobre el clip (el código de Unity ya planta los pies; un clip de mocap viene con los pies ya resueltos).
- **Elección del clip para la prueba**: caminata, porque es lo que más mueve piernas y cadera, o sea el peor caso para falda, faldar y grebas. Lo siguiente más duro sería un ataque con giro de cadera.

### Qué sigue (para decidir)
1. Arreglar la falda: más colisión (cápsulas más gruesas, cono de cadera más largo) o una falda con huesos propios; probar con 3 o más ciclos, antes de pensar en clips de combate.
2. Cuando el autor apruebe un pack, probar `retarget.py` con un clip real y compararlo con este.
3. Importar `AN_humano_f_Walk.fbx` en Unity cuando haya un chat con el editor propio (no se importó: regla de no abrir Unity en este chat).

**Video** (pedido del autor): `docs/galeria/animacion/caminata_prueba.mp4`, 3 ciclos a 30 fps, 840 × 840, cuatro paneles (arriba 3/4, abajo perfil; izquierda tela sobre huesos, derecha tela simulada). Se hace con `animacion_caminata.py -- 3 nosheet video` (genera los fotogramas) y `animacion_encode.py` (los junta en MP4 con el codificador de Blender: no hay ffmpeg en la máquina; en Blender 5.2 el formato de video exige `image_settings.media_type = "VIDEO"`). Los 3 minutos de render salen casi todos de la simulación de tela.

## Segunda caminata, desde cero con IK (2026-11-23)

`herramientas/blender/animacion_caminata_ik.py` (salida en `salida/Animaciones/ik/`, videos `docs/galeria/animacion/caminata_ik*.mp4`). En vez de girar cadera y rodilla con senos, planifica dónde va cada pie y una IK de dos huesos pone la pierna; después lo convierte en claves FK (lo que Humanoid lee).
- Apoyo: la bota con tacón queda plana y el piso la lleva atrás a velocidad constante (3,0 cm/fotograma, deriva vertical 0); aterriza 6° punta arriba sobre el taco y despega levantando el talón sobre la articulación de los dedos, con los dedos planos. Bota contra el piso: −2,1 a +0,5 mm.
- Vuelo: curva Hermite con las velocidades del apoyo en los extremos (un solo arco, sin quiebres); punta a ≥ 11 mm del piso.
- Pelvis: altura según lo que alcanzan las piernas (rebote 1,9 cm), balanceo y caída de cadera, giro con el paso; pecho al revés, cabeza al frente, brazos con retraso.
- Error encontrado con el MCP de Blender en vivo: en este esqueleto el eje X de los huesos de pierna apunta a −X del mundo; la rodilla doblaba al revés y el muslo giraba 180° (y la falda, pesada a los muslos, con él). La rodilla se orienta ahora por su eje de bisagra, no por la posición de la rodilla (que en pierna recta no tiene dirección): el muslo gira ±5° suave.
- Pendiente: el tobillo se dobla hasta 18° más que en la pose de tacón (dedos hacia arriba respecto de la canilla); en primeros planos no se ve la bota atravesar la greba, falta confirmarlo en movimiento. La falda simulada sigue subiendo a las rodillas (tela: lo ve otro chat). Nada probado en Unity.
