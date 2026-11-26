# Proceso del coordinador: uso de tokens y delegación a agy

Solo lo necesita la sesión que coordina y delega código (el chat principal). Los chats de arte, diseño o una tarea puntual no tienen que leerlo. Sacado de CLAUDE.md el 2026-11-22 para que no se relea en cada turno de todos los chats.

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
  - `gemini-4-neon-high` (primera opción desde el 2026-11-22, pedido del autor: según lo que leyó, rinde cerca de Opus en esfuerzo alto y gasta menos): código del día a día. Comparte el límite semanal «Gemini Models» con Hydrogen y Flash (`/usage` no lo lista aparte). **Primera medición (2026-11-22, farol de maná y construir afuera, unas 475 líneas, 7 archivos):** el límite semanal bajó de 70 % a 69 % y el de 5 horas de 97 % a 93 %; no hay una corrida equivalente de Hydrogen para comparar (el arreglo del mostrador, también grande, no se midió). Terminó con el aviso de permiso denegado por `dotnet build` (no está en la lista) pero con el trabajo hecho. Segunda medición (opciones gráficas, FOV y modo de pantalla, unas 1.200 líneas en 10 archivos): semanal 69 % a 66 %, de 5 horas 93 % a 86 %; compiló salvo por los archivos nuevos que el csproj generado por Unity no incluye hasta que Unity lo regenera. Tercera (menú de niveles de render y ajustes, unas 750 líneas): semanal 67 % a 66 %, de 5 horas 87 % a 83 %. Cuarta (generador de encargos, unas 900 líneas nuevas en 6 archivos, 2026-11-26): semanal 23 % a 20 %, de 5 horas 100 % a 91 %; compiló y sus 7 pruebas pasaron a la primera. Seguir midiendo: anotar el porcentaje de `agy -p "/usage"` antes y después de cada encargo y dejar acá la cifra. `gemini-4-neon-xhigh` para lo muy difícil.
  - `gemini-4-hydrogen-high`: segunda opción, si Neon falla o se agota el límite compartido (hasta el 2026-11-22 fue el modelo de siempre). `gemini-pro-orchestrator-neon` / `gemini-pro-orchestrator-g1-pro`: Neon o Argon planea y revisa, Hydrogen escribe; sin probar.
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
- **Pruebas**: las corre la sesión principal con el comando de `CLAUDE.md` (sección Reglas técnicas) en segundo plano; no hace falta un subagente para eso.

## Unity MCP: manejar el editor abierto (instalado el 2026-11-24)
Paquete `com.coplaydev.unity-mcp` v10.3.0 (MIT, fijado a la etiqueta en `Packages/manifest.json`). Deja probar y tocar cosas **con el Unity del autor abierto**, sin cerrarlo como pide la corrida batch.
- **Cómo se llama**: registrado en Claude Code solo para este proyecto (`claude mcp get UnityMCP`, alcance local), en modo **stdio** con `DISABLE_TELEMETRY=true` y `UNITY_MCP_DISABLE_TELEMETRY=true`. Una sesión nueva de Claude Code ve las herramientas `mcp__UnityMCP__*`. Una sesión abierta antes de instalarlo, `agy` o un subagente sin las herramientas usan `herramientas/unity_mcp_cli.py` (`uv run -q --with mcp python -I herramientas/unity_mcp_cli.py call <herramienta> '<json>'`; `tests '<json>'` lanza `run_tests` y espera el resultado). Unity tiene que estar abierto con el proyecto; el puente escucha en el puerto 6400.
- **Probado y anda** (2026-11-24, Unity 6000.5.2f1):
  - `read_console` lee errores y avisos, con la pila de llamadas si se pide (`include_stacktrace`).
  - `run_tests` EditMode filtrado por fixture (`group_names: ["AdventurersGuild.Core.Tests.HairSpringTests"]`): 9 de 9 en 6 s. PlayMode (`group_names: ["ArenaBossGearTests"]`, `init_timeout: 120000`): 1 de 1 en 8 s. Es asíncrono: devuelve un `job_id` y se espera con `get_test_job` (`wait_timeout: 60`).
  - `manage_material` crea un material, cambia color y propiedades (`set_material_color`, `set_material_shader_property`) y los lee (`get_material_info`). `manage_asset` borra.
  - `manage_editor` play y stop; `manage_camera` `screenshot` con `capture_source: "game_view"` y `output_folder: "Logs/mcp"` guarda la captura en modo juego.
  - `execute_code` corre C# cualquiera en el editor (Roslyn).
- **No anda o tiene límites**:
  - La captura de la vista de escena falla si no hay una ventana Scene abierta.
  - `run_tests` PlayMode **apaga la recarga de dominio** mientras corre, para ir más rápido. Al terminar la restaura en memoria, pero puede dejar `ProjectSettings/EditorSettings.asset` cambiado en el disco (`m_EnterPlayModeOptions: 1`): no subirlo, volverlo con `git checkout`. Si antes se jugó en el editor, el caché estático de materiales de `HumanBody` guarda materiales ya destruidos, y sin recarga la prueba tira `MissingReferenceException`. Por eso, antes de PlayMode, recargar con `execute_code` `UnityEditor.EditorUtility.RequestScriptReload();` y esperar unos 25 s.
  - Mueve el editor del autor: entrar a jugar o correr PlayMode le cambia lo que está mirando. Avisarle antes.
- **Cuidados**:
  - Al arrancar, el paquete reescribe por su cuenta los registros de los clientes y borra las variables que apagan la telemetría. Se apagó con la preferencia `MCPForUnity.AutoRegisterEnabled = false` y la telemetría de Unity con `TelemetryHelper.DisableTelemetry()`. Comprobar con `manage_editor` `telemetry_status`.
  - En la ventana MCP for Unity: no tocar «Configure All Detected Clients» ni pasar a HTTP (en HTTP el servidor lo lanza Unity sin las variables y la telemetría vuelve).
  - No apretar su botón «Install All»: agrega ProBuilder, Cinemachine, VFX Graph y glTFast, que se sacaron el 2026-11-24 porque el juego no los usa. Las DLL de Roslyn (`Assets/Plugins/Roslyn`) quedan, solo para el editor. VFX Graph está reservado para los efectos de hechizos (ver `DECISIONES.md`).
  - Una sola cosa por vez contra el editor, igual que con el batch.
