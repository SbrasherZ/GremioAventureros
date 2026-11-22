# Errores que el autor vio probando en Unity (2026-11-22)

Lista viva; el chat coordinador la tacha al cerrar cada uno.

| # | Qué se vio | Causa (leída en el código) | Estado |
|---|---|---|---|
| 1 | El mostrador, mirado desde el lado de la recepcionista, dice «Almacén del gremio / Abrir almacén» | `AtStorage` cuenta por radio desde el centro del almacén y la puerta del almacén está pegada al mostrador; en `ActionTarget` el almacén va antes que el mostrador | En manos de `agy` (encargo del 2026-11-22) |
| 2 | Al ponerse al mostrador, el cliente no queda delante ni mira al Jefe | Los clientes esperan en `QueueSpot` con X al azar (-1,8 a 1,8) y miran un punto entre ellos y `Counter.x`; el Jefe está a `Counter.x + 1,7` | En manos de `agy`: fila de a uno frente a cada ventanilla; sin recepcionista, frente al lugar del Jefe |
| 3 | Solo se entra al mostrador desde el lado del cliente y te pasa al otro lado | `AtCounterFront` exige `z < Counter.z` | En manos de `agy`: entrar también desde el lado de la recepcionista |
| 4 | Estrellas con columnas de puntos alineados | `Hash21` del shader del cielo deja redes sobre celdas enteras | Corregido a mano en `GremioSky.shader` (hash propio para estrellas); sin verlo en pantalla |
| 5 | El cartel de «Recolectar piedra» no tiene «buscar a alguien más» | Por regla solo las mazmorras admiten grupo (`Model.cs:122`) | Decisión del autor: grupos de hasta 4 desde el rango X (propuesta D, mínimo 2 desde C). Ver `DECISIONES.md`. Sin construir |
| 6 | Dos personajes que caminan al unísono se atraviesan | `AdventurerNpc` no tiene separación entre NPC (solo hay consultas de cápsula en la escolta) | Sin hacer. Propuesta: separación solo visual (desplazamiento lateral suave del modelo), sin mover la posición lógica, porque el código compara `transform.position == target` en varios estados |
