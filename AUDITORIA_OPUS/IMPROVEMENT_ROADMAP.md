# Hoja de ruta — después de la auditoría

Complejidad: **B**aja, **M**edia, **A**lta. No se dan fechas: dependen de lo que aparezca al probar.
Regla general: tandas chicas, un commit por tanda, sin sistemas nuevos hasta cerrar A y B.

## Etapa A — Problemas críticos

| # | Objetivo | Archivos | Depende de | Compl. | Riesgo | Resultado | Verificación |
|---|---|---|---|---|---|---|---|
| A0 | Disco, repositorio y copia de seguridad | Fuera del código | Decisión del autor | B | Borrar algo útil | Espacio libre y acceso correcto | Espacio en E: y visibilidad en GitHub |
| A1 | Subastas seguras | `GuildAuctionSession`, `Chat.cs`, `GuildBootstrap.Chat.cs` | — | M | Bajo | El que compra paga y recibe | Pruebas: sin fondos, puja máxima, arma retirada |
| A2 | Resultado del asedio y bestiario vuelven al salón | `ArenaBootstrap.cs`, `Progression.cs`, `ArenaBootstrap.Siege.cs` | — | M | Doble premio | Lo anunciado se conserva | Ida y vuelta, guardar y recargar |
| A3 | Invasión con causa y límite | `GuildBootstrap.Licenses.cs`, reglas de asedio | A2 | M | Balance | Una resolución por invasión | 100 clics = 1 resultado |
| A4 | Límite y costo a torneo y cocina | Reglas de torneo y cocina | — | B | Balance | Sin dinero infinito | Prueba de 30 días desde 500 de cobre |
| A5 | Reputación siempre por `Earn` | Invasión, asedio, torneo, taberna | A3, A4 | B | Bajo | Rango correcto al instante | Prueba de cruce de umbral |

## Etapa B — Arquitectura y estabilidad

| # | Objetivo | Archivos | Depende de | Compl. | Riesgo | Resultado | Verificación |
|---|---|---|---|---|---|---|---|
| B1 | Corrida completa en verde | Pruebas en rojo | A | M | Ajustar la prueba en vez del código | Base confiable | EditMode completo; PlayMode por grupos |
| B2 | Gestor único de paneles | `GuildBootstrap.cs`, `.Pause.cs`, paneles F | — | M | Romper menús viejos | Un panel, cursor y Esc coherentes | Prueba por panel y recorrido manual |
| B3 | Teclas sin choques | Entrada, `FirstPersonBody.cs` | B2 | B | Costumbre del jugador | F3 y F7 con una función | Tabla de teclas sin duplicados |
| B4 | Guardar mozo, maniquí y templado fallido; copia de respaldo | Guardado | — | M | Migración | Nada comprado se pierde | Cargar partidas anteriores |
| B5 | Fusionar a `master` | Git | B1 | B | Cambios sin commit | Una sola versión | Compila y pasa pruebas |
| B6 | Extraer paneles nuevos de `GuildBootstrap` | Parciales F1–F11 | B2 | M | Regresiones | Menos acoplamiento | Pruebas sin cambios |

## Etapa C — Jugabilidad

| # | Objetivo | Archivos | Depende de | Compl. | Riesgo | Resultado | Verificación |
|---|---|---|---|---|---|---|---|
| C1 | Conectar u ocultar cada bono falso | Mascotas, eventos, licencias, títulos, modificadores | A4 | M | Balance | La pantalla dice la verdad | Una prueba por bono visible |
| C2 | Invasión que llega sola y avisa | Reglas de amenaza, tablón | A3 | M | Frustración | Tensión real | Simulación de 30 días y partida |
| C3 | Asedio con tus aventureros | `ArenaBootstrap.Siege.cs`, `ArenaEnemy.cs` | A2, C2 | A | IA y rendimiento | Defender a tu gente | Partida completa; sin atravesar muros |
| C4 | Sistemas abiertos desde objetos del salón | Mostrador, tablón, yunque, altar, cocina | B2 | M | Reubicar ayuda | Menos teclas, más mundo | Persona nueva sin ayuda |
| C5 | Primera hora guiada | Tutorial | C4 | M | Exceso de texto | Se entiende el bucle | Observar a 3 personas |
| C6 | Modificador del contrato correcto | `GuildBootstrap.Outing.cs` | — | B | Contratos guardados | Anuncio = mazmorra | Prueba con 200 semillas |

## Etapa D — Arte y 3D

D1 no necesita esperar a B ni C: es una decisión del autor sobre una muestra y evita producir arte que después haya que rehacer. D2 a D5 sí esperan.

| # | Objetivo | Archivos | Depende de | Compl. | Riesgo | Resultado | Verificación |
|---|---|---|---|---|---|---|---|
| D1 | Guía visual y salón de referencia | Materiales, luz | Aprobación del autor | M | Gusto | Un estilo | Capturas en primera persona |
| D2 | Interfaz holográfica en paneles | `UiTheme`, paneles | B2 | M | Legibilidad | Identidad única | Capturas a 720 y 1080 |
| D3 | Mascotas con esqueleto y clips | Modelos, controlador | C1 | A | Licencias | Mascotas vivas | Vídeo caminando entre muebles |
| D4 | Duendes y lobos al estilo del juego | Materiales y modelos | D1 | M | Bajo | Menos plástico | Comparación junto a un personaje |
| D5 | Murallas y casas | Modelos | C3 | A | Trabajo inútil si se quita el asedio | Pueblo creíble | Partida de asedio |

## Etapa E — Optimización

| # | Objetivo | Archivos | Depende de | Compl. | Riesgo | Resultado | Verificación |
|---|---|---|---|---|---|---|---|
| E1 | Medición base | Escenarios de `PERFORMANCE_AUDIT.md` | B1 | M | Medir en editor | Datos reales | Tabla repetible |
| E2 | Reducir texturas y claves vacías | Importación, Blender | E1 | M | Pérdida visible | Menor descarga y memoria | Tamaño y comparación de imagen |
| E3 | Personajes con versión lejana | `AdventurerFigure.cs` | E1 | A | Cambios bruscos | Multitud más barata | Profiler con 100 visitantes |
| E4 | Interfaz sin basura por cuadro | Paneles | B2 | B | Bajo | Menos pausas | Profiler |
| E5 | Sacar recursos de `Resources` | Carga general | E2 | A | Muy amplio | Carga por necesidad | Build completo; solo si E2 no alcanza |

## Etapa F — Pulido y nueva alfa

| # | Objetivo | Archivos | Depende de | Compl. | Riesgo | Resultado | Verificación |
|---|---|---|---|---|---|---|---|
| F1 | Traducción y nombres | `Loc`, `DisplayText` | C, D | B | Bajo | Sin inglés crudo | Búsqueda y recorrido en dos idiomas |
| F2 | Sonido, efectos y animaciones revisados | Según hallazgos | D | M | Bajo | Sensación pareja | Partida grabada |
| F3 | Prueba con streamer | Build | A–E | M | Red y moderación | Datos reales | Directo privado con chat |
| F4 | Publicación | `ReleaseBuild.cs` | F1–F3 | B | Memoria al compilar | Nueva alfa | Puerta de salida |

## Puerta de salida para publicar

1. EditMode completo en verde y PlayMode relevante, incluido el guardado.
2. Build iniciado en una PC distinta.
3. Partida nueva de una hora y partida vieja cargada.
4. Ningún defecto CRÍTICO abierto.
5. Notas de versión que solo mencionen lo que se vio funcionar.

## Primeras cinco tandas

A0 → A1 → A2 → A3 con A4 → B1. Recién después, C1.
