# Menú de TAB en 3D (isekai)

Pedido y aprobado por el autor el 2026-12-01 (con sus cambios al teclado; ver `DECISIONES.md`). Sin programar. Lo escribe Neon (`gemini-4-neon-high` en `agy`); Claude solo revisa y prueba.

## Qué se quiere
- **TAB una vez**: miniatura de animación y se abre. **TAB otra vez** (ya abierto) o Esc: se cierra. **TAB durante la animación**: la cancela en el acto y devuelve el control (por si se ve peligro). No hay modo especial de combate: para eso está la barra rápida.
- La ventana aparece delante del personaje: línea de luz, marco, contenido. La cámara se acerca hasta que llena casi toda la pantalla; ahí se usa el inventario de siempre. El mundo sigue, sin pausa, desenfocado atrás.
- Desde afuera se ve la ventana flotando, espejada desde atrás, y el personaje tocándola. Los NPC abren la suya cada tanto (ratos libres, al volver de una misión, al subir de nivel) con sus datos reales. Tope de unas 4 a la vez y solo cerca.
- **Privacidad**: Público, Amigos (por defecto: quienes te estrecharon la mano) y Oculto. Lo borroso es otra textura, no un filtro. Con NPC ya sirve: sin apretón (`Adventurer.Met`), borroso; con apretón se leen nivel y equipo. Entre jugadores, cuando exista el multijugador.
- Mostrador y almacén siguen en pergamino. Azul del sistema (`UiTheme.AccentColor`), marco adornado propio; no copiar el de la captura.

## Cómo (leído del código el 2026-12-01)
- El inventario es IMGUI (`GuildBootstrap.Inventory.cs`: `InventoryMenuOpen`, `OpenInventoryMenu`, `CloseInventoryMenu`, `DrawInventoryMenu`; el rectángulo se calcula al principio de `DrawInventoryMenu` y queda en `inventoryArea`). **No se pasa a textura**: al terminar la cámara, la ventana 3D queda perpendicular y del tamaño exacto de `inventoryArea`, y el IMGUI de hoy se dibuja encima, nítido. La ventana del mundo muestra una ficha en chico (nombre, clase, nivel, vida y maná, atributos, equipo) con `TextMesh` (como `NameTag.cs`) y barras; sirve igual para los NPC.
- Cámara del Jefe: `cam` (hija de `player`, local `(0, 0.7, 0)`, giro `pitch`), primera persona; `GuildBootstrap.cs` ~725 corta movimiento y mirada mientras `InventoryMenuOpen` devuelve verdadero. Patrón de animación: `TickCounterTransition` en `GuildBootstrap.Counter*.cs`.
- Archivos nuevos: `GuildBootstrap.HoloMenu.cs` (estados Cerrado, Abriendo, Abierto, Cerrando; tiempos en constantes) y `HoloPanel.cs` (componente de la ventana, reusable), más `Resources/Interfaz/HoloPanel.shader` (URP, sin luz, transparente, dos caras, revelado, líneas finas, `_ZTest` por propiedad: `Always` solo en la del jugador, para que una pared cercana no la corte).
- Tiempos: línea 0 a 0,12 s, marco 0,10 a 0,25, contenido y cámara 0,10 a 0,35; IMGUI entra con `GUI.color` en 0,08. Cierre 0,18 s y cancelación 0,08 s, **con el control devuelto desde el primer instante** (la cámara vuelve sola). Tiempo sin escala.
- Fondo: profundidad de campo gaussiana con un `Volume` propio de peso animado (ver `GraphicsApplier.cs` ~287); si los gráficos no tienen posproceso, nada.
- `InventoryMenuShown` y las llamadas directas a abrir/cerrar de las pruebas tienen que seguir andando: 10 fixtures de PlayMode lo usan (`InventoryGalleryTests`, `ProgressionPlayTests`, `BossPursePlayTests`, `ExpressionMenuTests`, `AmmoInterfaceGalleryTests`, `ArmourCraftPlayTests`, `StockingInventoryGalleryTests`, `ReadabilityGalleryTests`, `MageHatTests`, `BrawlerSetTests`). `Time.timeScale` 0 no debe trabarlo. Pausa, muerte, salidas y cambio de escena cierran y devuelven la cámara.

## Ventana de estado (aprobada el 2026-12-01, `menu_3d/maqueta.png`)
- Lo que flota es lo que se abre: TAB abre la página **Estado** (el propio panel 3D, con el mouse activo); las pestañas llevan a Inventario, Habilidades, Expresividad, Casa y las demás de hoy.
- Panel chico a la izquierda: runa de la clase, nivel, rango, reino, gremio, días en el mundo, mazmorras completadas (contador nuevo, guardado con versión). Panel grande: nombre, apodo, clase, título («Sin título» por ahora), experiencia; vida, maná, resistencia; atributos (con «+» si hay puntos); 5 ranuras de habilidad (la 1.ª fija del nivel 1 visible; las demás vacías hasta elegirlas; clic abre el menú de elección, vacío si no hay nada para elegir); pasivas en rombos con rango, tooltip y clic para subir.

- **Carteles con números** (autor, 2026-12-01; NO está en `encargo_ventana.txt`, va en el segundo encargo). Pasiva: nombre y rango; `DisplayText.Describe` del rango actual; los cinco rangos con su valor y costo (`PassiveDef.Values`, `Values2`, `PassiveTuning.RankCost`), el actual marcado; qué se gana con el próximo y cuánto por punto; puntos que quedan. Habilidad: descripción, daño como % del golpe y el número con los atributos y el arma de hoy (la misma cuenta del combate, sin duplicarla), aturdimiento, alcance, costo, espera y los cambios que ya le dan las pasivas. Sin números inventados: todo sale de las reglas de `Core`.

## Tandas
1. Ventana del jugador, cámara y teclado. Prueba PlayMode: un TAB abre y termina abierto; TAB en medio cancela y devuelve el control en ese cuadro; TAB abierto cierra; la cámara vuelve exacta; pausa a mitad. Capturas de la animación (inicio, medio, abierta) al autor, y su sí antes de commitear.
2. NPC con su ventana y gesto de tocarla, privacidad (regla en `Core/`, opción en Pausa, guardado con versión), borroso.
3. Entre jugadores, con el multijugador.
