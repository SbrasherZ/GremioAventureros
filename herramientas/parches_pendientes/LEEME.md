# Parches pendientes de aplicar (meta «de pre-alfa a alfa», 2026-11-27)

Código escrito fuera de `Juego/` porque Unity estaba ocupado. **Ninguno está aplicado, compilado en Unity ni probado.** Se aplican de a uno, dentro de un turno de Unity (`docs/TURNOS.md`), desde la raíz: `git apply herramientas/parches_pendientes/<nombre>.patch`, compilar, correr solo sus pruebas y commitear (con los `.meta` que genere Unity). Al aplicar uno, borrarlo de acá.

Orden:
1. `kick.patch` — chat de Kick. Pruebas: EditMode `KickProtocolTests`. Nunca se conectó a un canal real.
2. `edificios.patch` — texturas 2K de Poly Haven para edificios, muebles y suelo. Antes copiar `herramientas/blender/descargas/edificios_staging/Juego/` sobre `Juego/` (118 MB, carpeta fuera de git; originales en `descargas/edificios/`). Pruebas: EditMode `PbrSetsTests`. Mirar que los tintes no queden lavados.
3. `vfx.patch` — efecto por habilidad y por elemento, golpes por familia de arma. Compiló fuera de Unity (`compilar_fuera_de_unity.py`). Pruebas: PlayMode `ArenaSkillFxGalleryTests`, `ArenaTests`.
4. `consumibles.patch` — pociones, comer y beber con tiempo de uso, barra rápida (teclas 6-9, Q = mejor poción de vida), guardado **62** (si otro chat tomó 62, renumerar). Sin compilar. Pruebas: EditMode `ConsumableTests`, `CraftingTests`, `SaveTests`, `NeedsTests`, `BossGearTests`; PlayMode `QuickBarTests`. Números propuestos en `ConsumableTuning`, sin el sí del autor.
5. `clips.patch` — tomas de ataque reales en tercera persona (Quaternius UAL1 y UAL2, CC0) para duelistas y compañeros. **Después de `vfx.patch`** (sin él no compila). Antes copiar `herramientas/blender/descargas/clips_staging/Juego/` sobre `Juego/` (UAL2, 24 MB). Reimporta UAL1: commitear su `.meta`. Pruebas: PlayMode `CombatClipGalleryTests`, `FigureClipTests`. Compiló fuera de Unity; nada visto.
6. `iconos.patch` — iconos renderizados de 40 objetos (hoja `docs/galeria/iconos_objetos.png`) y `GearIcons.Of`. Antes copiar `herramientas/blender/descargas/iconos_staging/Juego/` sobre `Juego/` (42 PNG y 52 FBX). Armas y armaduras siguen con letra. Sin compilar. Los ids de las pociones nuevas de `consumibles.patch` son `pocion_mana_menor` y `pocion_vigor_menor`: renombrar `pocion_mana.png` y `pocion_vigor.png`.

Si un parche no entra porque otro chat tocó el archivo: `git apply --3way`.

## `neon/` — arreglos de pruebas fallidas (Neon, 2026-11-28, sin compilar ni correr)
Copias completas de archivos, no parches: comparar con `git diff --no-index` contra el archivo actual y pasar los cambios a mano dentro de un turno de Unity.
- `CrowdPlayTests` (×3), `FirstPersonBodyGalleryTests` (×2: armaba placas en las ranuras de medias y guantes), `ViewerChatTests` (dos carreras de tiempo): arreglos en la prueba.
- `BodyJiggleGalleryTests`: expectativa vieja (con busto 100 hoy se pone `peto_corse` a propósito); la prueba ahora revisa los tres petos.
- `BodyJiggle.cs`: fallo real del juego: con el sostén por defecto la zona queda sostenida y se saltaba el empuje de los brazos; ahora los brazos cruzados levantan el busto también sostenido. Correr `BustArmLiftTests`, `UnderwearTests`, `BodyJiggleTests`.
