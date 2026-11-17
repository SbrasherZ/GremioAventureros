# Trabajo nocturno (2026-11-17)

El autor duerme. La sesión principal coordina; todo se hace con subagentes Opus. Reglas de la noche:

- Un solo subagente de **código** a la vez (Unity en modo batch no admite dos instancias). Los de **diseño** (solo documentos) pueden correr en paralelo.
- Cada tanda de código termina con todas las pruebas en verde y va en su propio commit, para poder revertirla sola.
- Todo es borrador para que el autor revise: nada de decisiones irreversibles, nada de red, nada hacia afuera (sin Twitch, sin publicar).
- No tocar `docs/HABILIDADES.md`: el autor lo revisa al volver.
- Gusto del autor: isekai, libertad para el jugador, contenido procedural, identidad fuerte del personaje.
- Si Unity está abierto (`Juego/Temp/UnityLockfile` existe), no se puede probar: saltar a tareas de diseño y anotarlo acá.

## Cola de código (en orden)
1. [ ] Resto de armas procedurales para las 8 clases, con modelo 3D por código y galería de capturas
2. [ ] Muebles y sala del gremio procedurales (variantes por semilla y material), en lugar de las cajas grises
3. [ ] Enemigos por variación: especie más modificadores, experiencia fija (datos y reglas, sin combate)
4. [ ] Rasgos de personalidad, parte narrado de cada misión y rango del gremio con la Corona
5. [ ] Paso de los días, contratos diarios y recepcionistas NPC
6. [ ] Recursos con nombre vendidos a la Corona; venta de parcelas y carpas de los aventureros
7. [ ] Prototipo de combate en primera persona en una escena aparte (básico, pesado, esquive, bloqueo; slime y goblin)
8. [ ] Pasada del tester automático con informe de balance

## Cola de diseño (borradores en `docs/borradores/`)
A. [x] Enemigos de los tiers F y E: especies, modificadores, comportamiento, experiencia
B. [x] Las ocho clases ocultas
C. [x] Precios de referencia y economía (pan, posada, parcela, licencias, impuestos)
D. [x] Oficios: recetas, materiales, planos; comidas y bebidas con sus bonos
E. [x] Tipos de mazmorra y de misión; salas para la generación

## Bitácora
(La sesión principal anota acá cada tanda: qué se hizo, commit, pruebas, y qué queda para revisar.)

### Diseño, tanda 1 — terminada
Cinco borradores en `docs/borradores/`: `enemigos.md`, `clases_ocultas.md`, `economia.md`, `oficios.md`, `mazmorras_y_misiones.md`. Cada uno cierra con "Decisiones para el autor" y "Observaciones".

Para revisar primero:
- **Recursos y oficios chocan**: se decidió que los recursos son obligatoriamente del gremio, pero los artesanos necesitan materiales. El borrador propone que el Jefe decida, recurso por recurso, si lo vende a la Corona o lo ofrece a los artesanos.
- **Precio del contrato**: propone que la Corona lo fije con la dificultad que estimó su explorador (con error), porque si dependiera de la dificultad real delataría lo que el gremio debe estimar.
- **Clases ocultas** como tercera vía al ascender a D, no de un solo portador. Seis nuevas: Abanderado, Danzante, Centinela, Rompehechizos, Usurero, Velador.
- **Economía**: se infla a la larga; propone sumideros. Tasación al 8 % del valor; capital inicial de 80 de plata.
- Curva de experiencia, fatiga y economía quedaron encadenadas: cambiar un número de una afecta a las otras.
- Sin validar: las variantes de las clases ocultas contra el presupuesto de poder, y los números de los tiers C a S.

## Cola de diseño, tanda 2
F. [ ] Mundo y lore: continente, reinos, Corona, Rey Demonio, invocación
G. [ ] Rasgos de personalidad y plantillas de partes de misión (contenido para el punto 4 de código)
H. [ ] Catálogo de construcciones y muebles del gremio con costos y efectos
I. [ ] Armaduras y ranuras de equipo, con su generación procedural
J. [ ] Interfaz: ventana de estado, placa de aventurero, paneles del Jefe
