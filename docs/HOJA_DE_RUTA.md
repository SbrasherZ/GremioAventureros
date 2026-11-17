# Hoja de ruta

Qué tiene que estar hecho y decidido en cada etapa. El diseño completo está en [DISENO.md](DISENO.md); las decisiones y sus motivos, en [DECISIONES.md](DECISIONES.md). Actualizar este archivo al cerrar cada punto.

Estado al 2026-11-17: **pre-alfa**.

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

En curso o siguiente:
- [x] Guardado de la partida
- [x] Niveles (tope 100), clase base y misión de ascenso para los NPC
- [x] Comandos de viewers con chat simulado (la conexión real a Twitch va en alfa)
- [ ] Rasgos de personalidad y parte narrado de cada misión
- [ ] Rango del gremio según su historial con la Corona
- [ ] Recepcionistas NPC, paso de los días, contratos diarios
- [ ] Venta de parcelas y carpas de los aventureros
- [ ] Recursos con nombre que se venden a la Corona
- [ ] Balance: velocidad de progreso, tasación por porcentaje, precio de compra del botín

Para salir de la pre-alfa: una hora de juego sin errores, con decisiones del Jefe que importen, y partida que se guarda.

## Alfa — se puede pelear y se ve como un juego
Meta: entrar uno mismo a una mazmorra, con clases jugables y arte propio.

- [ ] Combate en primera persona (ataque, bloqueo, esquiva; vida y aguante)
- [ ] Mazmorra generada por salas, con enemigos y botín
- [ ] Las 8 clases base jugables y las 16 vías
- [ ] Estadísticas repartidas a mano, niveles y ascenso para el jugador
- [ ] Estados alterados, bonos y elementos funcionando en combate
- [ ] Generador de items extendido a todas las familias de armas y a armaduras
- [ ] Oficios básicos: herrero con planos, tasador, cocinero
- [ ] Hambre, sed, fatiga y descanso
- [ ] Arte del gremio y del poblado (reemplazo de las cajas grises), interfaz real y sonido
- [ ] Textos en tablas de traducción (español e inglés)
- [ ] Conexión real con el chat de Twitch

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
- Kick y YouTube
- Lanzamiento en Steam

## Falta definir
Diseño que todavía no existe o está solo esbozado. Conviene cerrarlo antes de la etapa que lo usa.

| Tema | Estado | Se necesita para |
|---|---|---|
| Habilidades de cada clase base y de cada vía | sin empezar | alfa |
| Las ocho clases ocultas | dos en borrador | alfa de prueba |
| Si la vía se puede cambiar una vez elegida | abierto | alfa |
| Estados alterados, bonos y elementos | borrador en DISENO.md | alfa |
| Combinaciones entre estados | sin empezar | alfa |
| Enemigos: tipos, comportamiento, jefes | sin empezar | alfa |
| Tipos de mazmorra y de misión (escolta, infiltración, económicas) | esbozado | alfa |
| Familias de armas y armaduras por clase; números de armaduras | esbozado | alfa |
| Oficios: lista final, recetas, materiales, planos | esbozado | alfa |
| Comidas, bebidas y sus bonos | esbozado | alfa |
| Curva de niveles y tiempo esperado por tier | sin empezar | pre-alfa |
| Economía: precios de referencia, impuestos, costo de parcelas y licencias | esbozado | pre-alfa y alfa de prueba |
| Castigo por muerte del jugador | propuesta | alfa |
| Qué comparte exactamente el linaje | esbozado | alfa de prueba |
| Cupo para visitantes de otros gremios | abierto | alfa de prueba |
| Si el NPC de un viewer persiste y pasa a ser suyo al comprar | abierto | alfa |
| Arte: comprar, contratar o generar por código | abierto | alfa |
| Dónde vender y precio final | recomendación en investigación | lanzamiento |
