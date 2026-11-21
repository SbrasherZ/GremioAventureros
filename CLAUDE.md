# Gremio de Aventureros

Simulador en primera persona de un gremio de aventureros estilo isekai, para streamers y sus comunidades. Proyecto de Unity 6 (6000.5.2f1, URP) en `Juego/`. El autor habla español y dicta por voz mensajes largos con muchas ideas: ordénalas, anótalas y responde corto.

## Antes de trabajar, lee
1. `docs/ESTADO.md` — dónde estamos y qué sigue. Empieza por acá.
2. `docs/DISENO.md` — diseño completo; lo ya construido lleva la marca "En el prototipo:".
3. `docs/DECISIONES.md` — decisiones tomadas con su motivo, y las abiertas.
4. Según el tema: `docs/HOJA_DE_RUTA.md`, `docs/MUNDO.md`, `docs/HABILIDADES.md`, `docs/borradores/` (propuestas sin aprobar), `docs/investigacion/`, `docs/galeria/` (capturas).

**Leer completo, no por arriba** (pedido del autor el 2026-11-17): al empezar un chat, leer enteros los documentos del tema que se va a tocar (por ejemplo todo `HABILIDADES.md` antes de hablar de habilidades o pasivas). Antes de opinar o proponer un cambio sobre una regla ya construida, leer el código de esa regla en vez de apoyarse en el informe de un subagente. Ya pasó que por no leer se propusieron cosas que chocaban con lo hecho.

## Cómo trabajar con el autor
- **Diseño**: antes de producir contenido de diseño (clases, habilidades, enemigos, sistemas), muestra el enfoque con un ejemplo corto y espera su sí. Tiene opiniones fuertes y cambia lo propuesto.
- **Gusto**: isekai clásico, libertad para armar el personaje, contenido procedural, identidad fuerte del personaje, juego que premie leer el entorno y la estrategia, no solo pegar.
- Anota cada decisión en `DECISIONES.md` (se agrega, no se borra) y refleja el cambio en `DISENO.md`.
- Di con claridad qué se probó y qué no. Nada de "listo" sin pruebas.

## Uso de tokens (acordado el 2026-11-17)
La sesión principal coordina, decide y revisa; no escribe código largo.
- **Subagentes Opus con esfuerzo medio por defecto** para crear código o diseño. Esfuerzo alto solo cuando la tarea es difícil de verdad, o si el esfuerzo medio trajo errores en ese tipo de tarea: rehacer cuesta más que hacerlo bien una vez.
- **Sonnet para lo mecánico**: renombrar, poner al día documentos, correr pruebas, tareas de tester.
- **Encargos chicos**: una sola cosa por subagente, no tres sistemas juntos.
- **Una sola revisión visual**: el subagente mira una captura para comprobar que está más o menos bien y lo corrige con eso. Si tiene dudas, avisa y el autor lo mira en Unity. Nada de iterar sobre galerías enteras.
- **Menos corridas de prueba**: correr la suite al final, no en cada paso. El autor también prueba a mano.
- **Sin trabajo desatendido "hasta el límite"** salvo pedido expreso para algo puntual.
- Si la conversación se vuelve muy larga, proponer abrir una nueva: `docs/ESTADO.md` alcanza para retomar.

## Antigravity CLI (`agy`) como segundo programador (acordado el 2026-11-18)
El autor tiene Google AI Pro. Para ahorrar tokens de Claude, el código se delega primero a `agy`; la sesión principal coordina, revisa y decide. Los subagentes Opus quedan para lo que `agy` no resuelva bien.
- **Invocar** desde la raíz: `& "$env:LOCALAPPDATA\agy\bin\agy.exe" -p "<encargo>" --mode accept-edits --settings "E:\GremioAventureros\herramientas\agy-permisos.json" --model <modelo>` (escribe código) o `--mode plan` (solo analiza). Ese archivo de permisos le deja editar archivos y correr comandos de solo lectura (buscar, listar, `git status/diff/log`) sin preguntar, y le niega `git add/commit`, borrar y abrir Unity; `--mode auto` no está disponible en la cuenta del autor. Pasar el encargo en una variable de PowerShell (here-string), no entre comillas en la línea. Nunca `--dangerously-skip-permissions` sin preguntar al autor. `agy models` lista los modelos.
- **Qué modelo** (cada grupo tiene su propio límite semanal; verlo con `agy -p "/usage"`):
  - `gemini-4-hydrogen-high`: código del día a día (el modelo de Google pensado para programar). Primera opción.
  - `gemini-4-neon-high` (nuevo el 2026-11-18): mejor que Hydrogen en código difícil, pero gasta del mismo límite que Hydrogen y Flash. Solo para encargos grandes donde Hydrogen falla. `gemini-pro-orchestrator-neon` / `gemini-pro-orchestrator-g1-pro`: Neon o Argon planea y revisa, Hydrogen escribe; sin probar.
  - `gemini-4-argon-high`: diseño, planes, revisión de un diff, razonamiento largo. Límite semanal aparte.
  - `gemini-3.8-flash-medium`: lo mecánico (renombrar, documentos, plantillas). Comparte límite con Hydrogen.
  - `claude-opus-5-5-*` y `claude-sonnet-5-5-*` dentro de `agy`: cupo aparte del de Claude Code, pero muy chico (se agota rápido y puede cortar a mitad de un encargo): solo para código chico y puntual.
- **Encargos eficientes** (pedido del autor el 2026-11-19): cortos y directos; decir qué funciones o rangos de líneas leer en vez de archivos enteros, sin repetir contexto que ya está en `CLAUDE.md`, y pedir un informe final breve.
- **Flujo por tarea**: 1) `git status`; si hay cambios del autor sin guardar, avisar y no mezclarlos. 2) Encargo claro: objetivo, archivos que puede tocar y los que no, convenciones (decirle que lea este `CLAUDE.md`), cómo comprobar. 3) Ejecutar y esperar. 4) Revisar el `git diff` completo y correr las pruebas; corregir o devolvérselo con instrucciones concretas. 5) Resumir qué hizo `agy`, qué se corrigió y qué quedó sin verificar. Commit de trabajo de `agy` solo si el autor lo pide.
- **Reglas**: tareas chicas, de a una. `agy` no corre Unity ni las pruebas (una sola instancia de Unity). Nunca pasarle secretos ni `.env`. Su salida es una propuesta: no darla por buena sin revisar el diff. Si pide confianza de carpeta o una confirmación, avisar al autor y no forzarlo.
- **Receta que funciona** (probada el 2026-11-18, PowerShell 5.1):
  1. Escribir el encargo en un archivo de texto del scratchpad, en inglés, **sin comillas dobles** (PowerShell parte el argumento si las hay). Que diga: leer `CLAUDE.md`, qué archivos leer enteros, la tarea con números exactos, qué archivos puede tocar, que NO corra Unity ni pruebas ni `git add/commit`, que busque todos los usos tras cambiar una firma, y qué debe informar al final.
  2. Antes de lanzar: `git stash create` devuelve una marca del árbol actual sin tocarlo; después `git diff <marca>` muestra solo lo que hizo `agy`.
  3. Lanzar en segundo plano (tarda de 3 a 15 minutos):
     `$task = (Get-Content "<archivo>" -Raw -Encoding utf8) -replace '"', "'"; & "$env:LOCALAPPDATA\agy\bin\agy.exe" -p $task --mode accept-edits --settings "E:\GremioAventureros\herramientas\agy-permisos.json" --model gemini-4-hydrogen-high --print-timeout 1500s`
  4. Al terminar: leer el final de su salida (su informe), revisar el diff, correr las suites.
- **Fallos vistos**: "a tool required the command permission" = faltó `--settings` o pidió un comando fuera de la lista; "unexpected argument" = comillas dobles en el encargo; "backend returned an empty conversation id" = error pasajero del servicio, relanzar. En ninguno de esos casos toca archivos.
- **Pruebas**: las corre la sesión principal con el comando de abajo en segundo plano; no hace falta un subagente para eso.

## Reglas técnicas
- Código, comentarios y mensajes de commit en **inglés**. Texto en pantalla en **español** (literales en `Juego/Assets/Scripts/Game/`, `DisplayText.cs` y `Juego/Assets/Resources/Narrativa.json`). Documentos de diseño en español.
- `Juego/Assets/Scripts/Core/` son reglas puras sin Unity, con el azar inyectado; deben poder correr en un servidor. `Juego/Assets/Scripts/Game/` es presentación. Arte: lo que necesita variar (armas, muebles, enemigos) se genera por código en Unity; los personajes (todos, NPC incluidos) son modelos de Blender con esqueleto y shape keys que el código varía (decisión del 2026-11-20); lo fijo que no necesita ser procedural (recursos, objetos) se modela en Blender con scripts guardados en `herramientas/blender/` (ver su `LEEME.md`) y se exporta a `Juego/Assets/Models/`. Assets descargados: permitidos desde el 2026-11-18 si son gratuitos y de uso comercial libre (CC0 de preferencia; anotar origen y licencia en `Juego/Assets/Terceros/LEEME.md`), sobre todo para superficies y cosas fijas (texturas de roca, piedras); el autor aprueba cada descarga. Sin paquetes nuevos.
- **Un solo subagente de código a la vez**: Unity en modo batch no admite dos instancias. Los de documentos pueden ir en paralelo.
- **Las pruebas solo corren con el editor cerrado.** Antes de cada corrida, comprobar que no existe `Juego/Temp/UnityLockfile`. Si el autor tiene Unity abierto, no se puede probar: pedirle que lo cierre.
  ```
  & "C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe" -batchmode -projectPath "E:\GremioAventureros\Juego" -runTests -testPlatform EditMode -testResults "E:\GremioAventureros\Juego\Logs\pruebas.xml" -logFile "E:\GremioAventureros\Juego\Logs\pruebas.log" | Out-Null
  ```
  Igual con `-testPlatform PlayMode` y `playmode.xml` / `playmode.log`. Sin `-nographics` ni `-quit`. PowerShell.
- No debilitar pruebas para que pasen. Cambiar una expectativa solo si cambió el comportamiento buscado, y decirlo.
- **Commits**: uno por tanda, con todo en verde. Los subagentes no hacen commit ni `git add`; lo hace la sesión principal con rutas explícitas (`git commit -- Juego docs/...`), para no arrastrar cambios de otro.
- El formato de guardado tiene versión: al agregar campos, subirla y migrar las partidas viejas.
- Los números de balance van en constantes con nombre; listar cada número que se cambie.
