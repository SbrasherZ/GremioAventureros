# Auditoría de rendimiento — v0.3.1

**No medí FPS, memoria ni tiempos de cuadro.** No hay build de 0.3.1 y no se jugó. Todo lo que sigue es análisis de código y recursos, útil para saber dónde medir.

## 1. Dato previo del proyecto

Una nota anterior del repositorio registra el pelo con 100 NPC en 6,1 ms por cuadro contra 2,7 antes. No la reproduje y es anterior a la 0.3.x.

## 2. Riesgos por orden

| # | Gravedad | Riesgo | Certeza | Cómo comprobarlo |
|---|---|---|---|---|
| P1 | ALTO | Memoria: 5,6 GB de recursos en `Resources` y Unity sin memoria al compilar en 16 GB | Tamaño confirmado; efecto en juego sin medir | Memory Profiler en salón y arena |
| P2 | ALTO | Personajes de hasta unos 95.000 triángulos, con unas 100 claves de forma y huesos de pelo | Piezas medidas; costo sin medir | Profiler con 1, 20 y 100 visitantes |
| P3 | MEDIO | Unos 35 subsistemas por cuadro en `GuildBootstrap.Update` | Confirmado | Marcadores de Profiler por subsistema |
| P4 | MEDIO | IMGUI: 143 estilos nuevos, algunos por cuadro | Confirmado | Asignaciones por cuadro con cada panel abierto |
| P5 | MEDIO | Mallas y materiales creados y no destruidos al ir y volver | Probable | 10 salidas seguidas y comparar memoria |
| P6 | MEDIO | Calidad Baja también pide texturas de profundidad y de color, a escala 1 | Confirmado | Comparar GPU en Bajo con y sin ellas |
| P7 | MEDIO | Carga por niveles de textura apagada | Confirmado | Memoria de texturas |
| P8 | MEDIO | Muebles de hasta 27 mallas y 9 materiales | Confirmado en el FBX | Frame Debugger |
| P9 | BAJO | No se usa LODGroup; la vegetación sí tiene versión lejana propia | Confirmado | Personajes lejanos en el pueblo |
| P10 | A futuro | Los reflejos planares, si se conectan, dibujan la escena otra vez | Confirmado por lectura; hoy inactivo | No conectar sin límite de frecuencia y resolución |

## 3. Escenarios de referencia

Usar siempre los mismos cinco, en un build y no en el editor:

1. Salón vacío.
2. Salón con 100 visitantes.
3. Bosque durante una pelea.
4. Mazmorra con jefe.
5. Asedio.

En cada uno: tiempo de CPU y GPU, peor 1 % de cuadros, memoria total, memoria de texturas y asignaciones por cuadro. Anotar equipo, resolución y nivel de calidad. `OutdoorPerformanceTests` ya existe y sirve de base.

## 4. Orden recomendado

1. **Medir** los cinco escenarios.
2. Reducir texturas de armaduras: es lo que más pesa y baja descarga, memoria y tiempo de compilación.
3. Versiones lejanas de personaje, pelo primero.
4. Estilos de IMGUI guardados en vez de recreados.
5. Calidad Baja realmente liviana.
6. Repetir la medición y conservar solo lo que mejore.

No optimizar `GuildBootstrap` por intuición: su tamaño es un problema de mantenimiento, y su costo por cuadro no está medido.
