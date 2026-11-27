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
- **Armaduras y ropa**: toda sesión que haga o corrija una pieza lee antes la skill `.claude/skills/kit-armaduras/SKILL.md` y al terminar la actualiza (lo que quedó bien, lo que corrigió el autor, números, errores). Se actualiza siempre, hasta que pedir "una armadura" con pocas indicaciones salga bien al primer intento (pedido del autor, 2026-11-21).
- Di con claridad qué se probó y qué no. Nada de "listo" sin pruebas.

## Delegar código y ahorrar tokens
Solo si coordinas y delegas código a `agy` o a subagentes: lee antes `docs/PROCESO_COORDINADOR.md` (uso de tokens, modelos de `agy`, receta de invocación, fallos conocidos). Regla corta que vale para todos: la sesión principal decide y revisa, no escribe código largo; si la conversación se alarga, proponer abrir otra (`docs/ESTADO.md` alcanza para retomar).

## Reglas técnicas
- Código, comentarios y mensajes de commit en **inglés**. Texto en pantalla en **español** (literales en `Juego/Assets/Scripts/Game/`, `DisplayText.cs` y `Juego/Assets/Resources/Narrativa.json`). Documentos de diseño en español.
- `Juego/Assets/Scripts/Core/` son reglas puras sin Unity, con el azar inyectado; deben poder correr en un servidor. `Juego/Assets/Scripts/Game/` es presentación. Arte: lo que necesita variar (armas, muebles, enemigos) se genera por código en Unity; los personajes (todos, NPC incluidos) son modelos de Blender con esqueleto y shape keys que el código varía (decisión del 2026-11-20); lo fijo que no necesita ser procedural (recursos, objetos) se modela en Blender con scripts guardados en `herramientas/blender/` (ver su `LEEME.md`) y se exporta a `Juego/Assets/Models/`. Assets descargados: permitidos desde el 2026-11-18 si son gratuitos y de uso comercial libre (CC0 de preferencia; anotar origen y licencia en `Juego/Assets/Terceros/LEEME.md`), sobre todo para superficies y cosas fijas (texturas de roca, piedras); desde el 2026-11-27 no hace falta su aprobación por descarga (texturas, animaciones, shaders). Sin paquetes nuevos.
- **Un solo subagente de código a la vez**: Unity no admite dos corridas a la vez (ni en batch ni contra el editor abierto). Los de documentos pueden ir en paralelo.
- **Unity abierto: usar el MCP de Unity** (`mcp__UnityMCP__*`, desde el 2026-11-24; el autor pidió usarlo siempre que sirva). Sirve para pruebas por fixture, consola, materiales en vivo, modo juego, capturas y C# en el editor. Cómo, límites y cuidados: `docs/PROCESO_COORDINADOR.md`, sección Unity MCP. Un chat sin esas herramientas usa `herramientas/unity_mcp_cli.py`. Avisar al autor antes de entrar a jugar o correr PlayMode en su editor.
- **Unity cerrado: corrida batch.** Antes de cada corrida, comprobar que no existe `Juego/Temp/UnityLockfile`; si existe, Unity está abierto y se usa el MCP.
  ```
  & "C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe" -batchmode -projectPath "E:\GremioAventureros\Juego" -runTests -testPlatform EditMode -testResults "E:\GremioAventureros\Juego\Logs\pruebas.xml" -logFile "E:\GremioAventureros\Juego\Logs\pruebas.log" | Out-Null
  ```
  Igual con `-testPlatform PlayMode` y `playmode.xml` / `playmode.log`. Sin `-nographics` ni `-quit`. PowerShell.
- No debilitar pruebas para que pasen. Cambiar una expectativa solo si cambió el comportamiento buscado, y decirlo.
- **Commits**: uno por tanda, con todo en verde. Los subagentes no hacen commit ni `git add`; lo hace la sesión principal con rutas explícitas (`git commit -- Juego docs/...`), para no arrastrar cambios de otro.
- El formato de guardado tiene versión: al agregar campos, subirla y migrar las partidas viejas.
- Los números de balance van en constantes con nombre; listar cada número que se cambie.
