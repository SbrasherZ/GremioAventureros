# Auditoría técnica de Unity — v0.3.1

Hecha leyendo archivos del proyecto y registros. El MCP de Unity no conectó, así que **no se inspeccionó el editor en vivo** ni se abrieron escenas.

## 1. Configuración

| Punto | Valor | Valoración |
|---|---|---|
| Unity / URP | 6000.5.2f1 / 17.5 | Correcto |
| Salida | IL2CPP, Direct3D 11 | Correcto |
| Escenas | `SampleScene` y Arena, unos 12 KB cada una | Todo se crea por código, sin prefabs |
| Empresa | `DefaultCompany` | MEDIO: **no cambiarlo sin migrar**: las partidas usan `persistentDataPath` (`GuildBootstrap.SaveSlots.cs:25`) y dejarían de encontrarse |
| Entrada | Input System, teclas leídas a mano | No se pueden reasignar |
| Interfaz | IMGUI completa | Funciona; costosa de mantener y poco accesible |
| Calidad | Bajo, Medio y Alto bien separados | Correcto |

## 2. Hallazgos

### U1. ALTO — El build de 0.3.1 no terminó
**Confirmado.** Primer intento: `Juego/Logs/release_v031_build.log`, líneas 971–1043, `Could not allocate memory: System out of memory!` al reservar una textura; Unity se cerró a las 18:49. El segundo lo canceló el autor. No existe carpeta de salida.
**No se conoce qué más usaba memoria** en ese momento. El equipo tiene 16 GB. No hay ningún build de la 0.3.1 probado.

### U2. CRÍTICO — Disco E: casi lleno
**Confirmado.** Quedan 2,0 GB libres de 895. Puede dañar importaciones, guardados del editor y commits. Liberar espacio antes de cualquier otra tarea. La unidad D: tiene 351 GB.

### U3. ALTO — Todo el arte está en `Resources`
**Confirmado.** 5.613 MB de recursos: 3.201 MB de texturas de armadura (781 archivos) y 1.496 MB de sus modelos (601). Lo que está en `Resources` va siempre al build, se use o no. Explica descargas de unos 2,3 GB comprimidos y presiona la memoria al compilar.
**Solución por pasos**: comprimir primero; quitar lo no usado después; recién entonces evaluar carga por paquetes. Eso último es un cambio grande.

### U4. MEDIO — Archivos de prueba dentro de `Resources`
`PerformanceTestRunInfo.json` y `PerformanceTestRunSettings.json`, sin commit, irían dentro del juego. No los borré.

### U5. MEDIO — Cambios sin commit
10 entradas en la rama auditada: ajustes de URP y gráficos más los archivos anteriores. Parecen producto de las pruebas o del build. Revisar antes de guardarlos o descartarlos.
En la carpeta principal (`master`, 0.1.7) hay 628 archivos modificados y 20 sin seguimiento, casi todos de galería.

### U6. MEDIO — Dos versiones del proyecto
`master` está en 0.1.7 y `overhaul/v0.2.5` lleva 30 commits más, sin divergencia. La fusión es simple en Git, pero conviene hacerla después de la Etapa A.

### U7. MEDIO — 30 commits en unas 14 horas
525 archivos, +28.582 líneas. El ritmo explica los sistemas a medias: se integró más rápido de lo que se verificó.

### U8. MEDIO — Texturas
- Las 1.198 tienen tope 2048. Ninguna es legible por CPU: bien.
- Carga por niveles (mipmap streaming) apagada en todas.
- 359 con compresión Crunch; 99 sin comprimir (iconos).
- Muchos atlas no son potencia de dos: 183 de 2048×2052, 37 de 2048×2085, 18 de 2048×2091. Verificar cómo los importa Unity: puede impedir la compresión o reescalarlos.
- **Confirmado**: 133 de 1.049 archivos `.png` son JPG por dentro, incluidos mapas de relieve como `acero_borde_nor.png`. Unity suele leerlos, pero la compresión con pérdida ensucia el relieve y confunde a otras herramientas.

### U9. BAJO — Paquetes probablemente sin uso
Visual Scripting, Multiplayer Center, Version Control, Timeline y AI Navigation. El MCP de Unity y Roslyn (12 MB) son solo de editor. Quitar de a uno y compilar.

### U10. BAJO — Arranque automático
19 `RuntimeInitializeOnLoad`: el orden entre ellos no es evidente y puede causar fallos intermitentes.

## 3. Repositorio

**CRÍTICO hasta confirmar la intención.** El repositorio de GitHub es **público**: código, recursos, documentos y el correo personal del autor en 586 commits. Una búsqueda por patrones no encontró claves ni contraseñas; eso no garantiza que no haya. No se vio licencia en la raíz.

Hacerlo privado evita nuevas lecturas, pero no borra copias ya hechas. Los builds para jugadores pueden publicarse aparte.

## 4. Aspectos correctos

- Separación por ensamblados y reglas sin Unity.
- Proceso de compilación con script (`Juego/Assets/Editor/ReleaseBuild.cs`).
- SRP Batcher activo y dibujo instanciado en vegetación.
- Registro de recursos de terceros.

## 5. Comprobación manual pendiente

Consola limpia en juego, referencias perdidas, colisiones, iluminación, efectos de agua y sombreadores nuevos, y arranque del build en otra PC.
