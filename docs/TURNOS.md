# Trabajo sin el autor: turnos y reglas

Pedido del autor (2026-11-27, antes de dormir): «automatiza el resto de cosas en las que tengo que escribir "sigue" para mejorar el juego, agregar las tandas que falta, etc... asi continuan trabajando mientras no estoy. Traten de hacer cola para usar unity y blender asi no se pisan. pero quiero despertar y que sigan trabajando. Queda poco para el reset del sabado y aun no usamos la mitad de los tokens. por eso hay que darle duro, optimo pero duro». Coordina el chat principal.

## Cola de Unity y Blender
Un turno por recurso, por orden de llegada. `<nombre>` es el nombre corto de tu chat, sin espacios.

- **unity**: usar el editor (compilar, pruebas, build, jugar, MCP que cambie algo) y cualquier cambio dentro de `Juego/`. **15 minutos por turno, 20 como máximo** (se renueva solo mientras corre una prueba o un build).
- **blender**: el Blender abierto por MCP o una corrida de fondo. Uno a la vez.

Pedir el turno (en segundo plano; cuando el comando termina, el turno es tuyo; el número son los minutos):

```powershell
python E:\GremioAventureros\herramientas\cola.py tomar unity <nombre> 15
```

Soltarlo apenas termina el paso, renovar si va a durar más, y ver quién lo tiene:

```powershell
python E:\GremioAventureros\herramientas\cola.py soltar unity <nombre>
```

```powershell
python E:\GremioAventureros\herramientas\cola.py renovar unity <nombre> 15
```

```powershell
python E:\GremioAventureros\herramientas\cola.py estado
```

- No retener un turno mientras se piensa, se escribe un documento o se espera a otro recurso. No tomar los dos a la vez.
- Soltar `unity` solo con la carpeta compilando. Un turno vencido lo toma el siguiente.
- Antes de abrir un archivo en el Blender abierto: si está sin guardar y no es tuyo, guardar una copia (`save_as_mainfile(copy=True)`) en tu carpeta de notas; nada se descarta.
- Reemplaza a `herramientas/turno_unity.ps1`.

## Para ir rápido (autor: «sí, aplicá y retomá», 2026-11-27 tarde)
1. **El código se escribe fuera de `Juego/`, sin turno**: copiá solo los archivos que vas a tocar a tu carpeta de notas (no el proyecto entero), trabajá ahí (agy también) y armá un parche. Dentro del turno solo se aplica (`git apply`), compila, prueba y commitea.
2. **Solo las pruebas de tu tema** (fixtures filtrados). La suite completa la corre el coordinador una vez al final del día.
3. **Memoria**: al recibir el turno, si el editor pasa de 5 GB, reinicialo (cerrar la ventana normalmente con la escena guardada y abrir de nuevo). El Blender abierto se cierra cuando nadie lo usa y no tiene cambios sin guardar. No corras pruebas largas de juego con un render de Blender en marcha.
4. **Chats cortos**: uno por tanda; al terminar, relevo en `ESTADO.md` y cierre.
5. Una tarea programada de la app (`gremio-vigia`) revisa la cola y la memoria aunque ningún chat esté despierto.

## Avisos del autor (2026-11-27)
- El Blender abierto **ya está conectado por MCP** (Blender 5.2.1, comprobado a las 04:46): se puede usar, con turno.
- **Texturas 2K en toda ropa que se cree y también al probarla** (color, rugosidad y normal), nunca el aspecto de «plastilina». Se usan las que ya están descargadas; si falta un juego, se descarga de Poly Haven (CC0) y se anota en `Terceros/LEEME.md` (autor, 2026-11-27).

## Seguir sin «sigue»
- Encadenar las tandas ya aprobadas; no terminar el turno esperando un «sigue».
- Lo que necesite una decisión del autor: anotarlo al final de `docs/borradores/preguntas_al_despertar.md` (chat, pregunta, recomendación, imagen si es visual) y pasar a lo siguiente.
- Diseño nuevo sin su sí: propuesta en `docs/borradores/`, no construir.
- Lo visual: dejar la hoja antes/después. Lo que tu chat prometió no commitear sin su ok, queda sin commit.
- Sin trabajo aprobado pendiente: decirlo y terminar. No inventar trabajo.

## No hacer
Descargar assets que no sean de uso comercial libre, comprar, crear cuentas, borrar o pisar trabajo ajeno, `git reset` / `stash` / `checkout` / `switch`, tocar permisos, usar reinicios de cupo, publicar algo fuera del repositorio privado, apagar la PC. Una acción que el permiso niega no se rodea: se anota y se sigue.

## Cuidados
- Commit por tanda, en verde, solo con rutas explícitas de lo propio. El push lo hace el coordinador.
- No commitear los cambios de `Juego/Assets/Settings/` ni `ProjectSettings.asset` que dejó el build del 2026-11-27.
- Disco E: con poco espacio (24 GB libres antes del build): revisar antes de renders o builds; borrar solo archivos propios y temporales.
- Si Unity o Blender se cuelgan, avisar al coordinador.
- Abrir Unity: `Start-Process 'C:\Program Files\Unity 6000.5.2f1\Editor\Unity.exe' -ArgumentList '-projectPath','"E:\GremioAventureros\Juego"'`.
- Desde el reinicio de las 05:02 del 2026-11-27 el puente MCP de Unity escucha en el puerto **6401** (antes 6400). Si el editor pasa de unos 5 GB, avisar para reiniciarlo entre dos turnos.
- Tokens: código con `agy`; subagentes baratos para lo mecánico. Si tu chat está muy largo, dejar el relevo en `ESTADO.md` y avisar al coordinador. Con el límite semanal en 95 %, cerrar y dejar todo anotado.
