# ✨ GuildMaster Respawn — ¡Hotfix + Mejoras Gráficas `v0.3.1`!

🔗 **Descarga (Windows 64-bit):** https://github.com/SbrasherZ/GremioAventureros/releases/tag/v0.3.1
*(Descarga `part1.rar` y `part2.rar` y extrae desde `part1.rar`)*

Esta actualización corrige **todos los bugs críticos reportados en la `v0.3.0`** e incluye un **paquete completo de mejoras gráficas URP** (con **Reflejo Planar** en `Alto`/`Personalizado`).

## 🐛 Corrección de Bugs Críticos
- **Tablón de Misiones en la pared**: arreglado el marco caído en el piso (`AlignBottomY = 0.78 m`) y orientado correctamente hacia adentro del salón (`EnsureWallPropFacesFront`).
- **Contratos flotando y NPCs yendo a muebles inexistentes**: ahora **hasta que no coloques el Tablón de Contratos (en pared) y el Mostrador de Misiones**, los NPCs esperan en el salón sin tomar contratos ni formar filas fantasma (`Mostrador: grupo de 1`).
- **Antorchas de pared corregidas**: giradas para mirar hacia dentro del salón y reubicadas las laterales de recepción para no tapar ventanas.
- **Sillón del Jefe**: rotado `180°` para mirar directo al escritorio.
- **Antorcha de mano en mazmorra**: mucho más luminosa (`11 → 16 m`, intensidad `3.0 → 7.5`; compañeros `7 → 11 m`, `0.55 → 2.4`) y llamas en espacio local para que **no se deformen al caminar o girar la cámara**.
- **Barras de Hambre y Sed en la arena**: subidas para no superponerse con los diamantes de habilidades.
- **Tutorial inicial actualizado**: ahora explica en orden claro que debes colgar el **Tablón de Contratos en la pared** y colocar el **Mostrador de Misiones** y el **Mostrador de Tienda** desde `B → Funcionales`.

## 🎨 Mejoras Gráficas URP (`Opciones → Gráficos`)
- **Reflejo Planar en agua** (`512×512`): activo por defecto en **Alto** y con toggle en **Personalizado**.
- **Cáusticas animadas + Fresnel mejorado** en ríos y agua somera (`Agua.shader`).
- **Ruido procedural anti-tiling** en terrenos (`Suelo.shader`).
- **Dispersión Subsuperficial (SSS) estilizada** en hojas y vegetación a contraluz (`Follaje.shader`).
- **Haces de luz volumétricos (God Rays)** entrando por las ventanas del salón (dorados al amanecer/atardecer, ocultos de noche, toggle en `Opciones → Gráficos`).
- **Mapas de normales y rugosidad 2K PBR** enlazados a todos los props nuevos (`Yunque`, `Fogón`, `Podio`, `Murallas`).
- **Mapeo de tonos ACES, Bloom calibrado, SSAO y sombras suaves direccionales** activos.
