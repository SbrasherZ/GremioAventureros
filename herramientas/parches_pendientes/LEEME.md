# Parches pendientes de aplicar (meta «de pre-alfa a alfa», 2026-11-27)

Código escrito fuera de `Juego/` porque Unity estaba ocupado. **Ninguno está aplicado, compilado en Unity ni probado.** Se aplican de a uno, dentro de un turno de Unity (`docs/TURNOS.md`), desde la raíz: `git apply herramientas/parches_pendientes/<nombre>.patch`, compilar, correr solo sus pruebas y commitear (con los `.meta` que genere Unity). Al aplicar uno, borrarlo de acá.

Orden:
1. `kick.patch` — chat de Kick. Pruebas: EditMode `KickProtocolTests`. Nunca se conectó a un canal real.
2. `edificios.patch` — texturas 2K de Poly Haven para edificios, muebles y suelo. Antes copiar `herramientas/blender/descargas/edificios_staging/Juego/` sobre `Juego/` (118 MB, carpeta fuera de git; originales en `descargas/edificios/`). Pruebas: EditMode `PbrSetsTests`. Mirar que los tintes no queden lavados.
3. `vfx.patch` — efecto por habilidad y por elemento, golpes por familia de arma. Compiló fuera de Unity (`compilar_fuera_de_unity.py`). Pruebas: PlayMode `ArenaSkillFxGalleryTests`, `ArenaTests`.
4. `consumibles.patch` — pociones, comer y beber con tiempo de uso, barra rápida (teclas 6-9, Q = mejor poción de vida), guardado **62** (si otro chat tomó 62, renumerar). Sin compilar. Pruebas: EditMode `ConsumableTests`, `CraftingTests`, `SaveTests`, `NeedsTests`, `BossGearTests`; PlayMode `QuickBarTests`. Números propuestos en `ConsumableTuning`, sin el sí del autor.
5. (cuando lleguen) `clips.patch` va después de `vfx.patch`; `iconos.patch`.

Si un parche no entra porque otro chat tocó el archivo: `git apply --3way`.
