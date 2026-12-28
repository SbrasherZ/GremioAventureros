# Hoja de ruta

Qué tiene que estar hecho y decidido en cada etapa. El diseño completo está en [DISENO.md](DISENO.md); las decisiones y sus motivos, en [DECISIONES.md](DECISIONES.md). Actualizar este archivo al cerrar cada punto.

Estado al 2026-12-26: **v0.3.0** (rama `overhaul/v0.2.5`, repo original `master` sigue en `0.1.7`).

## Pre-alfa — el modo Jefe en solitario se puede jugar
Meta: que gestionar el gremio divierta una hora seguida, en cajas grises y sin red.

Hecho:
- [x] Gremio caminable en primera persona, armado por código
- [x] Reglas separadas de Unity, con pruebas automáticas
- [x] Aventureros NPC autónomos, grupos de hasta 4, aprobación del Jefe
- [x] Mazmorras con tier y dificultad propia; contratos de la Corona; préstamos
- [x] Espadas procedurales con modelo 3D, rareza, efectos, tasación y venta
- [x] Modo construcción con cuatro piezas
- [x] Territorio procedural, parcelas y límite que crece con la población
- [x] Moneda en oro, plata y cobre
- [x] Pruebas en modo Play con capturas
- [x] Guardado de la partida
- [x] Niveles (tope 100), clase base y misión de ascenso para los NPC
- [x] Comandos de viewers con chat simulado (la conexión real a Twitch va en alfa)
- [x] Armas procedurales de las 15 familias, con mano principal y secundaria
- [x] Sala y muebles del gremio procedurales, con estilo por gremio
- [x] Rasgos de personalidad, relaciones y parte narrado de cada misión
- [x] Rango del gremio según su historial con la Corona
- [x] Figuras de aventurero generadas por código en lugar de cápsulas
- [x] Paso de los días, contratos diarios y recepcionista NPC
- [x] Recursos con nombre que se venden a la Corona
- [x] Carpas, venta de parcelas y casas por etapas

En curso o siguiente:
- [ ] Prototipo de combate en primera persona en una escena aparte (básico, pesado, esquive, bloqueo; slime y goblin), con enemigos por variación
- [ ] Día de 24 minutos, gremio abierto de noche y misiones nocturnas; el gremio compra los recursos a los aventureros y los vende en vitrinas o a la Corona
- [ ] Revisión visual de la interfaz con capturas reales de pantalla y corrección de superposiciones
- [ ] Balance con el tester automático: velocidad de progreso, tasación por porcentaje, precio de compra del botín

Para salir de la pre-alfa: una hora de juego sin errores, con decisiones del Jefe que importen, y partida que se guarda.

## Alfa — se puede pelear y se ve como un juego
Meta: entrar uno mismo a una mazmorra, con clases jugables y arte propio.

- [x] Combate en primera persona (ataque, bloqueo, esquiva; vida y aguante)
- [x] Mazmorra generada por salas, con enemigos y botín
- [x] Las 8 clases base jugables y las 16 vías
- [x] Estadísticas repartidas a mano, niveles y ascenso para el jugador
- [x] Estados alterados, bonos y elementos funcionando en combate
- [ ] Efectos visuales de hechizos y golpes: usar **VFX Graph** (`com.unity.visualeffectgraph` 17.5.0, el de la misma versión de URP), aprobado por el autor el 2026-11-24 para cuando se llegue a esto; ver `DECISIONES.md` (Unity MCP) y `PROCESO_COORDINADOR.md`
- [x] Generador de items extendido a todas las familias de armas (18 familias incluyendo luchador)
- [ ] Generador de armaduras
- [x] Oficios básicos: herrero con planos, tasador, cocinero (+ 6 minijuegos exclusivos)
- [x] Hambre, sed, fatiga y descanso (barras DayZ/Skyrim, penalizaciones y comidas con buffs)
- [x] Arte del gremio y del poblado (reemplazo de las cajas grises), interfaz real y sonido (props Blender 2K PBR, 43 iconos 256×256, `GuildSfx`)
- [x] Textos en tablas de traducción (español e inglés)
- [x] Conexión real con el chat de Twitch (y Kick, overlay `F6`, placa `F8`)

## Alfa de prueba — jugadores reales en un gremio
Meta: un streamer con su comunidad, en línea.

- [ ] Red con FishNet: gremio como instancia con cupo y cola, mazmorras por grupo
- [ ] Servidor autoritativo, cuentas y guardado en servidor
- [ ] Licencias de Jefe y de Aventurero; código de gremio; gremios públicos y privados
- [ ] Linaje, nombre de aventurero y nombre de origen
- [ ] Comercio entre jugadores: trueque, venta directa, subasta
- [ ] Poblado: parcelas, casas, negocios con licencia
- [ ] Especializaciones (32) por tandas y clases ocultas
- [ ] Moderación: filtro de nombres y herramientas del Jefe
- [ ] Prueba cerrada con dos o tres streamers

## Después
- Continente, reinos, guerras por temporadas, turismo entre poblados
- Rey Demonio como amenaza por temporadas
- PvP: duelos, torneos en la arena y misiones opuestas de guerra (escolta contra asalto)
- Gobierno: leyes locales, Gobernante suplente
- Desbordes de mazmorras, historia de los items, placa compartible
- Armas de cristal de núcleo y la clase Artillero (Tirador)
- Kick y YouTube
- Lanzamiento en Steam

## Avances recientes (`v0.1.8` → `v0.2.8`)
- **Combate y mazmorras vivas**: 7 reacciones elementales, combo de estilo `D..SSS`, pasivas y activas de arma (`G`), jefes de 3 fases, 8 afijos élite, Bestiario, 7 mutadores, 5 santuarios, 4 trampas activas, mímicos, no-muertos de cripta, salida rápida (`[L]`), Llave y Cofre de Jefe (`CofreJefe_v0/1`).
- **Dopamina y oficios**: Fragmentos de Núcleo (6 tiers hasta **Mítico**), animación 3D de astillado, fusión `3→1`, `Altar de Purificación`, oficio `Tasador`, 6 minijuegos exclusivos (`F5`), Forja Rúnica y Encantamiento (`F9`).
- **Supervivencia y gremio personalizable**: Hambre y Sed con penalizaciones y 4 platos elaborados con buffs, salón vacío al iniciar + vista previa holográfica de filas, mostradores/tablón/almacén dinámico/bóveda de oro/maniquí interactivo 3D (`E`)/muñeco de entrenamiento/trofeo, 18 ítems 3D + 43 iconos `256×256` RGBA, audio táctil (`GuildSfx`) y sello de cera (`¡APROBADO!`).
- **Economía, streamer y mundo**: Licencias de Gremio e Invasiones (`F3`), Subastas en vivo y Torneos (`F7`), 24 Títulos y 16 Vías (`F10`), Desbordes y Eventos del Mundo (`F11`), integración Twitch/Kick (`!perfil`, `!top`, `!apoyar`, `!votar`, `!duelo`, overlay `F6`, placa `F8`).

## Próximo hito (`v0.2.9`)
- Conectar en vivo la caída de `llave_jefe` y el `CofreJefe_v0/1` desbloqueable dentro de las mazmorras.
- Bucle de Taberna Viva (aventureros piden comidas/bebidas, manchas/jarras por limpiar con `E`, mesero contratable).
- Conectar `!pujar` y `!torneo` del chat Twitch/Kick a las subastas y torneos (`F7`).
- Estaciones físicas interactivas en Blender (`Yunque_v0/1` para `F9` y `Fogon_v0/1` para `F5`) y leyenda rápida de controles (`F1`).

## Más adelante (cuando el autor lo pida)
- [ ] Estilo C, mezcla de realismo y toon anime, en todo: armaduras, armas, muebles, enemigos, vegetación, texturas, pueblo y mazmorras (DECISIONES 2026-12-28)

## Falta definir
Diseño que todavía no existe o está solo esbozado. Conviene cerrarlo antes de la etapa que lo usa.

| Tema | Estado | Se necesita para |
|---|---|---|
| Mundo: continente, reinos, Corona, Rey Demonio, invocación | hecho en [MUNDO.md](MUNDO.md) | alfa |
| Habilidades base de las ocho clases | borrador en [HABILIDADES.md](HABILIDADES.md), lo revisa el autor | alfa |
| Habilidades de cada vía | sin empezar | alfa |
| Las ocho clases ocultas | borrador en [borradores/clases_ocultas.md](borradores/clases_ocultas.md) | alfa de prueba |
| Si la vía se puede cambiar una vez elegida | abierto | alfa |
| Estados alterados, bonos y elementos | borrador en DISENO.md | alfa |
| Combinaciones entre estados | sin empezar | alfa |
| Enemigos: tipos, comportamiento, jefes | borrador de los tiers F y E en [borradores/enemigos.md](borradores/enemigos.md); C a S sin empezar | alfa |
| Tipos de mazmorra y de misión; salas para la generación | borrador en [borradores/mazmorras_y_misiones.md](borradores/mazmorras_y_misiones.md) | alfa |
| Familias de armas por clase | hecho en el prototipo (15 familias) | alfa |
| Armaduras, ranuras de equipo y sus números | borrador en [borradores/armaduras_y_equipo.md](borradores/armaduras_y_equipo.md) | alfa |
| Oficios: lista final, recetas, materiales, planos | borrador en [borradores/oficios.md](borradores/oficios.md) | alfa |
| Comidas, bebidas y sus bonos | borrador en [borradores/oficios.md](borradores/oficios.md) | alfa |
| Rasgos de personalidad y partes de misión | hecho en el prototipo; catálogo ampliado en [borradores/rasgos_y_partes.md](borradores/rasgos_y_partes.md) | pre-alfa |
| Construcciones y muebles del gremio: costos y efectos | borrador en [borradores/construcciones.md](borradores/construcciones.md) | pre-alfa |
| Interfaz: ventana de estado, placa, paneles del Jefe | borrador en [borradores/interfaz.md](borradores/interfaz.md) | alfa |
| Curva de niveles y tiempo esperado por tier | decidida en DISENO.md (horas por tier); experiencia por enemigo en [borradores/enemigos.md](borradores/enemigos.md) | pre-alfa |
| Economía: precios de referencia, impuestos, costo de parcelas y licencias | borrador en [borradores/economia.md](borradores/economia.md); el precio de la parcela lo fija el Jefe | pre-alfa y alfa de prueba |
| Precio al que el gremio compra recursos a los aventureros; vitrinas | sin empezar | pre-alfa |
| Misiones nocturnas: cuáles hay y qué cambia de noche | sin empezar | pre-alfa |
| Bestiario: revisar la enciclopedia entera, qué tan bien hecha está (pedido del autor, 2026-12-28) | sin empezar; el bono de daño ya bajó a 1, 3 y 5 % | alfa |
| Temporadas y final sin Héroes | esbozado en [MUNDO.md](MUNDO.md) y en el borrador de mundo | después |
| Castigo por muerte del jugador | propuesta | alfa |
| Qué comparte exactamente el linaje | esbozado; razón de mundo en [MUNDO.md](MUNDO.md) | alfa de prueba |
| Cupo para visitantes de otros gremios | abierto | alfa de prueba |
| Si el NPC de un viewer persiste y pasa a ser suyo al comprar | decidido el 2026-11-24: persiste y pasa a ser suyo, con opción de rehacer la apariencia | alfa |
| Arte: comprar, contratar o generar por código | abierto | alfa |
| Dónde vender y precio final | recomendación en investigación | lanzamiento |
| Publicidad: tráiler, capturas lindas, posts en Reddit y redes, página de tienda | pendiente (anotado el 2026-11-24). Herramienta a probar: **Claude Design** (piezas visuales, capturas con texto, material de tienda); usarlo en un chat propio cuando empiece la etapa. Ideas ya anotadas: tráiler de 30 s con el bucle y video de stream real ([borradores/direccion_arte_venta.md](borradores/direccion_arte_venta.md), [investigacion/panel_consumidores_2026-11-24.md](investigacion/panel_consumidores_2026-11-24.md)); caso real de un dev solo sin gastar en publicidad en [investigacion/caso_dragonscape_2026-11-24.md](investigacion/caso_dragonscape_2026-11-24.md) | alfa de prueba |
