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

## Reglas técnicas
- Código, comentarios y mensajes de commit en **inglés**. Texto en pantalla en **español** (literales en `Juego/Assets/Scripts/Game/`, `DisplayText.cs` y `Juego/Assets/Resources/Narrativa.json`). Documentos de diseño en español.
- `Juego/Assets/Scripts/Core/` son reglas puras sin Unity, con el azar inyectado; deben poder correr en un servidor. `Juego/Assets/Scripts/Game/` es presentación. Arte: lo que necesita variar (figuras, armas, muebles, enemigos) se genera por código en Unity; lo fijo que no necesita ser procedural (recursos, objetos) se modela en Blender con scripts guardados en `herramientas/blender/` (ver su `LEEME.md`) y se exporta a `Juego/Assets/Models/`. Sin assets descargados ni paquetes nuevos.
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
