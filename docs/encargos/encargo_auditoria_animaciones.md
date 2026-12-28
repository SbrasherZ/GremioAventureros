# Encargo: auditar todas las animaciones (pedido del autor, 2026-12-28)

«Un subchat que audite las animaciones. Tanto pasivas como de expresividad, como las de caminar, moverse, correr, las de combate y habilidades. Y todas las que hayan».

Trabajar en `E:\GremioAventureros_v025` (la copia activa, rama `overhaul/v0.2.5`), no en `E:\GremioAventureros`. **Es solo una auditoría**: no cambiar el juego ni hacer commit; decide el autor. Responderle en español, corto y tratándolo de tú.

## Leer antes
- `.claude/skills/kit-animaciones/SKILL.md` entero (reglas, lo que el autor ya corrigió, Bitácora).
- En `docs/`: `ESTADO.md`, `FALLOS.md`, `investigacion/animaciones_mixamo.md`, y buscar «animación», «pose», «gesto» y «expresividad» en `DECISIONES.md` y `DISENO.md`. No proponer algo que él ya rechazó.

## Qué cubrir
Hacer primero el **inventario completo**: cada animación, dónde se usa, si la llega a ver el jugador y si hay alguna sin uso.
1. **Quietas y pasivas**: poses de mujer y de hombre, respiración, mirar alrededor, esperar en fila, sentarse en silla y en el piso, dormir.
2. **Expresividad**: menú de expresiones, gestos, saludos, caras, y si combinan bien con las poses.
3. **Moverse**: caminar, trotar, correr, de costado, hacia atrás, girar, arrancar y frenar, con cada tipo de arma. También esquivar en todas las direcciones.
4. **Combate**: golpes, guardias, escudo, arco, recibir daño, caer y levantarse, por arma y clase.
5. **Habilidades**: gesto de cada una, su tiempo contra el efecto y el daño, y cuáles comparten el mismo gesto.
6. **Primera persona**: manos, armas, arco, grimorio, antorcha, consumibles.
7. **Enemigos**: goblins, bandidos, no muertos, jefes.
8. **Lo que acompaña**: tela, pelo, rebote del busto, armas en la mano y enfundadas, y los cambios de una animación a otra.

## Dónde está
- Código, en `Juego/Assets/Scripts/Game/`: `FigureClips.cs`, `AdventurerFigure*.cs`, `BodyJiggle.cs`, `CombatFx*.cs`, `FirstPerson*.cs`, `ArenaEnemy.cs`, `EnemyBodies*.cs`, `GuildBootstrap.FaceGestures.cs`, `GuildBootstrap.InventoryExpression.cs`.
- Archivos: `Juego/Assets/Resources/Animaciones/` (propias `AN_`, Mixamo `MX_`, Quaternius `UAL`, carpeta `goblin`). Importación: `Juego/Assets/Editor/AnimationImport.cs` y `UalAnimationImport.cs`.
- Pruebas que ya miden o fotografían, en `Juego/Assets/Tests/PlayMode/`: `FigureLocomotionTests`, `GaitSmoothnessTests`, `CombatGaitTests`, `CombatClipGalleryTests`, `CasterGestureGalleryTests`, `FigureClipTests`, `BodyJiggleGalleryTests`, `StandingFeetTests`.

## Datos ya comprobados
- Las mujeres quietas pisaban con la punta del pie 26° hacia arriba: el juego restaba un tacón que las animaciones ya no traían. **Lo está arreglando el chat «subchat de IA de NPC»** en `AdventurerFigure.cs` y `FigureClips.cs`; no reportarlo como nuevo.
- Caminar y correr de adelante usan hoy las tomas de Quaternius (`UAL_…`) en los dos sexos.
- Las propias de Blender tienen de reposo su primer cuadro. Al importarlas, Unity toma esa pose como neutra y puede perderse parte del gesto: así se perdió el tacón. **Sin comprobar** si pasa en otras partes del cuerpo.
- Suelas de cuero, de luchadora y de arquera: `AdventurerFigure` solo lee `armour.Heel` con armadura de placas. **Sospecha**: esas botas pueden hundirse en el piso.
- Para fotografiar movimiento, fijar `Time.captureDeltaTime = 1/60`. Sin eso la tela vuela y parece un defecto que no existe.

## Unity
- Lo comparten varios chats y admite uno solo a la vez; dos juntos congelan la PC. Usarlo solo si no existe `Juego/Temp/UnityLockfile` y no hay ningún `Unity.exe`, y avisar a los otros chats antes y después.
- Una prueba pesada por corrida. Las pruebas temporales se borran al terminar, con su `.meta`.
- Si está ocupado, avanzar leyendo código o midiendo los FBX con Blender en segundo plano.

## Entrega
`docs/borradores/auditoria_animaciones.md`, con:
- El inventario en una tabla: animación, dónde se ve, estado (bien, floja, rota, sin uso) y prueba (foto, medida o solo lectura del código).
- Fallos comprobados (qué se ve jugando, archivo y línea, arreglo), separados de las sospechas.
- Lo que falta o se repite demasiado para un stream.
- Qué conviene reemplazar con animaciones ya hechas y gratuitas de uso comercial, y qué hacer en Blender.
- Un plan en tandas chicas, cada una con su prueba.

Mirar las animaciones en fotos de varios momentos, sobre el personaje entero, no solo leer el código. Al autor: las 5 mejoras que más se notarían, con imágenes, y qué no se pudo revisar.
