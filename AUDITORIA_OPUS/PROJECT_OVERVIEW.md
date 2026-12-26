# Panorama del proyecto — v0.3.1

## 1. Qué se auditó

| | |
|---|---|
| Juego | Guildmaster Respawn (interno: Gremio de Aventureros) |
| Carpeta | `E:\GremioAventureros_v025` |
| Rama y commit | `overhaul/v0.2.5`, `dc07cf6e` (el tag `v0.3.1` existía al empezar y fue retirado al cancelarse el release) |
| Fecha | 2026-12-26 |
| Último release publicado al revisarlo | v0.3.0; el de la 0.3.1 fue cancelado por el autor |
| Motor | Unity 6000.5.2f1, URP 17.5, IL2CPP |

`E:\GremioAventureros` (`master`, 0.1.7) no se auditó en detalle.

## 2. Qué es

Simulador en primera persona de un gremio isekai. El jugador atiende, contrata, construye, fabrica, sale a mazmorras y defiende el pueblo. Los espectadores de Twitch o Kick pueden entrar como aventureros.

## 3. Tamaño

| Elemento | Cantidad |
|---|---:|
| Archivos C# | 657 (unas 266.000 líneas) |
| Reglas (`Core`) | 137 archivos / 55.500 líneas |
| Presentación (`Game`) | 223 / 124.000 |
| Pruebas | 281 / 84.000 |
| Modelos FBX | 1.086 |
| Imágenes | 1.198 |
| Audios OGG | 191 |
| Escenas | 2 |
| Recursos | 5,6 GB |

## 4. Arquitectura

- **Core**: reglas puras, sin Unity, con azar inyectado.
- **Game**: todo lo visible. `GuildBootstrap` maneja el salón y `ArenaBootstrap` las salidas; ambos crean la escena por código.
- **Guardado**: JSON con versiones y migraciones, varias ranuras.
- **Viaje salón ↔ arena**: se guarda la partida, se carga la otra escena y vuelve un resultado parcial. **Aquí nace el defecto más grave** (C1).
- **Interfaz**: IMGUI con textos en español e inglés.

## 5. Evolución reciente

Los 30 commits entre `master` y la 0.3.1 se hicieron el 26 de diciembre en unas 14 horas: 525 archivos y +28.582 líneas. Agregaron asedio, murallas, licencias, torneos, subastas, cocina, mascotas, altar, runas, eventos y modelos nuevos. La base anterior es notablemente más sólida que ese agregado.

## 6. Cómo se auditó

**Hecho**
- Lectura de documentos, configuración, historial y código, con más profundidad en lo agregado desde la 0.1.7. No se leyeron las 266.000 líneas una por una.
- Compilación del código fuera de Unity: Core, Game y pruebas de Core sin errores.
- Ejecución de reglas reales para reproducir los fallos económicos y del asedio.
- Corrida parcial de EditMode fuera de Unity: unas 880 pruebas bien; muchas otras requieren el motor.
- Medición de 27 modelos y render de 16 en Blender, sin guardar cambios.
- Revisión de capturas existentes.

**No hecho**
- Jugar, abrir el editor o ver el juego en movimiento.
- Medir FPS, memoria o red.
- Correr la batería completa dentro de Unity en 0.3.1.
- Probar el chat con una cuenta real.

No se modificó ningún archivo del proyecto. Solo se creó la carpeta `AUDITORIA_OPUS`.

## 7. Índice

1. `EXECUTIVE_SUMMARY.md`: empezar por acá.
2. `CODE_AUDIT.md`
3. `GAME_DESIGN_AUDIT.md`
4. `ART_DIRECTION_AUDIT.md`
5. `3D_ASSET_AUDIT.md`
6. `UNITY_TECHNICAL_AUDIT.md`
7. `PERFORMANCE_AUDIT.md`
8. `RISK_REGISTER.md`
9. `IMPROVEMENT_ROADMAP.md`
