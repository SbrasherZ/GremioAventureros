---
name: kit-combate
description: Libro de las animaciones de combate del Gremio de Aventureros en Unity (golpes, estocadas, bloqueos, paradas y reacciones con arma, de goblins, jefes y aventureros; tomas capturadas de FigureClips y poses procedurales de EnemyBodies/AdventurerFigure). Usar antes de cambiar o revisar cualquier golpe, guardia, agarre de arma o escudo, o una grabación de pelea, y al terminar, para anotar lo aprendido. Complementa a kit-animaciones (clips hechos en Blender).
---

# Kit de combate: el libro

Cómo se ven los golpes y las defensas en Unity, qué los mueve, cómo se revisan y qué ya se corrigió. **Cada sesión que toque un golpe o una guardia lee esto entero antes y lo actualiza al terminar** (Bitácora y la regla que corresponda), como el libro de armaduras. Meta (autor, 2026-12-09): ir perfeccionando a prueba y error hasta que un golpe nuevo salga bien al primer intento.

Encargada desde el 2026-12-09: la sesión «armas-pelea» (pedido del autor: «vas a ser el encargado de mejorar y pulir las animaciones de combate»).

## 1. Reglas del autor

- **Las manos no se deforman** (dedos, muñeca, antebrazo estirados o doblados de más). Deformar un poco solo si el movimiento es tan rápido que no se nota (2026-12-09).
- **Nada de movimientos raros**: el arma pega como se usa esa arma. La lanza apunta y avanza a lo largo del asta; el mazo cae con la cabeza adelante; el escudo cubre de frente.
- **Escudo**: al bloquear, de frente al rival, tapando el centro del cuerpo; el arma de la otra mano queda al costado, sin cruzar por la mano del escudo. También al atacar el escudo se queda adelante (las tomas son de espada y revolean el brazo libre).
- Se muestra antes/después en el personaje entero (frente, tres cuartos y arriba), con lo corregido señalado. Nada de "listo" sin mirar la hoja.
- Si el autor pide referencias, buscarlas en internet y citar fuentes (escudos: §5).
- **Nada atraviesa el cuerpo** (arma, escudo, asta) salvo un paso tan rápido que no se ve; eso no autoriza a que todo sea rápido. **Lo vigila la sesión, no el autor**: «no pidas mi opinión... detecta todos los errores por ti mismo» (2026-12-09). Antes de mostrar, la galería con choques en cero o explicados.

## 2. Qué mueve a un luchador

- **Arena**: cada luchador es un `ArenaEnemy` con un `GoblinBody` (`EnemyBodies.cs`), también los aliados humanos (`Spec.Duelist`). `GoblinBody.Pose` → `Arms(e, state, t)` da la rotación de cada brazo (grados; x negativo levanta adelante, z positivo abre el brazo derecho) y la inclinación del torso por estado y por golpe (`e.Attack.Id`).
- **Tomas capturadas** (`FigureClips.ActionTake`, biblioteca UAL de Quaternius): `TakeFor` elige la toma por golpe; si hay toma, manda el Animator y los brazos procedurales quedan debajo. Marcas de cada toma en `FigureClips.ActionMarks` (inicio, armado, contacto, fin, a 30 fps). Las tomas están hechas para espada: con otras armas el puño queda girado como para una hoja (por eso la lanza necesitó `AimSpear`).
- **Agarre** (`AdventurerFigure.Hold`): cada arma tiene un `Carry` (lanza en combate = `Forward`, nivelada a la cadera; arco = `Upright`). Los hijos de `hands[i]` (arma, escudo) siguen al hueso de la mano en `SyncBones` (LateUpdate, orden -10).
- **Escudo**: `PlaceShield` pone la tabla junto al antebrazo (llevado) o de frente (bloqueo, `ShieldFront`); con correas (`armStrapped`) `BraceShield` lleva el puño a `BraceFist` y la tabla queda apoyada en el antebrazo. **La tabla mira hacia donde la deja el antebrazo**: si el antebrazo va en diagonal, la tabla también.
- Orden de un cuadro: `ArenaEnemy.Update` → `body.Pose` → `figure.Tick` (brazos procedurales) → Animator → `AdventurerFigure.LateUpdate` (`SyncBones`, armas a los huesos) → cuerdas de arco (1000).

## 3. Cómo revisar

- **Fotos siempre después de los `LateUpdate`**: una corrutina reanuda después de `Update` y antes de `LateUpdate`; ahí las armas y el escudo todavía están en los brazos procedurales y salen flotando o deformados (el «escudo deformado» y las «armas en el aire» del video del 2026-12-06 eran eso, no el juego). Usar el componente `LateShot` (`ArenaGalleryTests.cs`, orden 2000). En batch no hay `WaitForEndOfFrame`.
- `ArenaGalleryTests.CaptureEveryBlow`: cada combo de cada luchador (goblins por arma, jefe, y los duelistas de las ocho clases con sus habilidades, `Skilled = true`) en una fila, más una fila de guardias (bloqueo, parada, retroceso; frente, costado y arriba). Hojas en `Juego/Logs/screenshots/combat/golpes/`. **Control de choques** en cada cuadro (`Clipping`): vértices de lo que hay en las manos (no lo envainado) dentro de la esfera de la cabeza, la cápsula del torso (cadera-pecho-cuello) o la de cada muslo, en largos de brazo. Cuadro con choque = marco rojo; `choques.txt` lista cada pasada de 3 cuadros o más (a 30 fps) con qué mano y qué parte; las últimas filas de la hoja son el peor cuadro de cada pasada, de costado y de frente. `GALLERY_FIGHTERS=caballero,jefe` corre solo esos (la corrida entera pasa la media hora). Una habilidad que no puede pagar se vuelve a pedir hasta 12 s.
- El detector también mira los brazos (hombro a codo; contra un escudo de correas, solo el otro brazo) y afina el torso hacia el cuello (un cilindro ancho hasta el cuello daba choques falsos con el puño junto al hombro). No ve antebrazos ni manos.
- Cada pasada de `choques.txt` dice **cuándo** (estado y segundos del golpe, `Recover 0,30 s del golpe 2`) y **dónde**, en el marco del luchador y en alturas: el puño, hacia dónde apunta el arma, el primer vértice que entra, cadera y pecho, y para un escudo cuánto está al frente, si es de correas y hacia dónde mira su cara. Con eso se ve la causa sin adivinar: el pomo detrás del puño, la tabla mirando al piso. Ojo: en ese marco el luchador mira a −z.
- Antes de cada combo la prueba llena vigor, resistencia, maná y ki: si no, las habilidades caras (pisotón, quebrantador, 60) nunca arrancan.
- La cola le da a Unity 20 minutos como mucho: una corrida larga renueva el turno cada minuto mientras corre (`herramientas/galeria_golpes.ps1 -Fighters "caballero,jefe" -Tag a`: toma el turno, espera que no haya Unity, corre, renueva cada minuto, suelta y copia `choques.txt` a `Logs/choques_<tanda>.txt`; con el editor del autor abierto espera: ahí va el MCP). `-Skip 48` empieza la fila de fotos en el cuadro 48 (la fila tiene 12 fotos, cada 4 cuadros: el final de un combo largo no entra); `-Front` filma de frente (de costado, quien ataca hacia adelante muestra la espalda); `-Filter` corre otra prueba de modo Play con el mismo turno. Tandas de 3 a 5 luchadores: unos 10 minutos cada una.
- `ArenaGalleryTests.CaptureKnightBlock`: el bloqueo del caballero en tres vistas (`14_caballero_bloqueo.png`).
- `ArenaGalleryTests.RecordGoblinFight`: pelea de 12 s con recuadros (lancero a la izquierda, caballero a la derecha); video con cv2 `avc1`. Es al azar: no sirve para comparar un golpe puntual.
- `ArmourGalleryTests.ShieldHandBehindBoard`: mano y antebrazo detrás de la tabla en guardia, bloqueo y parada (mujer y hombre). Correrla tras tocar `BraceFist`, `ShieldGuard` o el agarre del escudo.
- `CombatClipGalleryTests.EveryTakeOnBothSexes` (tomas sobre hombre y mujer) todavía captura desde la corrutina: sus armas pueden salir fuera de la mano. Pasarla a `LateShot` antes de juzgar agarres con ella.
- Un fixture pesado por corrida de Unity; turno con `herramientas/cola.py`.

## 4. Números vigentes

| Constante | Valor | Dónde | Por qué |
|---|---|---|---|
| `SpearAimRate` | 8 /s | `AdventurerFigure.cs` | entra y sale del giro de la lanza en un golpe |
| `BladeGuard` | (-85, 0, -40) | `EnemyBodies.cs` | sin escudo, la hoja para cruzada |
| `BesideShield` | (-30, 0, 30) | `EnemyBodies.cs` | con escudo, el arma espera al costado |
| `ShieldGuard` | (-57, 21, 0) | `EnemyBodies.cs` | brazo del escudo en guardia |
| `BraceFist` | (0,42; -0,3; 0,4) | `AdventurerFigure.Limbs.cs` | largos de brazo desde el hombro: hacia el otro brazo, arriba, adelante |
| `BraceElbow` | (1; -0,25; 0) | `AdventurerFigure.Limbs.cs` | hacia dónde sale el codo |

| `GuardMaxBow` | 30° | `AdventurerFigure.Limbs.cs` | la guardia del escudo sigue el giro del pecho, pero no se inclina más que esto hacia abajo |
| `ThighSpheres` | 6 | `AdventurerFigure.Limbs.cs` | esferas por muslo, de la cadera a la rodilla (con 3, el escudo pasaba entre ellas) |
| `FistRadius` / `ButtRadius` | 0,15 / 0,12 | `AdventurerFigure.Limbs.cs` | en largos de brazo: puño y mango que no entran al cuerpo |
| `BowStanceYaw` | 45° | `AdventurerFigure.FirstPerson.cs` | al tensar, el arquero gira el torso de perfil (cabeza al blanco) |
| `DrawFollowThrough` | (-85, 0, -70) | `EnemyBodies.cs` | al soltar, la mano que tensa sigue hacia atrás junto a la oreja |
| `BowGuard` | (-35, 0, 22) | `EnemyBodies.cs` | guardia del arco, baja y afuera |
| `AdsAhead` / `AdsSightBelowEye` / `AdsSupportAhead` | 0,26 / 0,012 / 0,12 m | `FirstPersonRig.cs` | ballesta apuntada (clic derecho): mano del gatillo, lo más alto del arma bajo la cruz, mano de apoyo |
| `AimRaiseTime` | 0,15 s | `ArenaPlayer.cs` | de la cadera al ojo |
| `BookRead` / `BookSpine` / `BookPalmDiagonal` / `BookTiltClosed` / `BookTiltOpen` / `BookLeafOpen` / `BookLength` | (0,14; -0,2; 0,4) / (-0,15; 0,7; 1) / 65° / -15° / 90° / 82° / 0,22 m | `FirstPersonRig.cs` | grimorio acunado como himnario, en el tercio de abajo a la derecha (en z 0,44 al brazo le faltaban 4 cm); el lomo sube ~35° hacia adelante (con 0,3 las hojas abiertas se veían de canto); cerrado el canto se aparta 15° del ojo para que se vea la tapa con los dedos (con +30 era una tabla); abierto las hojas miran al ojo y cada mitad gira 82° (con 70 se veía de canto); un libro de más de 0,22 m se dibuja más chico; con 45° de diagonal el antebrazo pasaba bajo la hoja de cerca |
| `ThumbRootTurn` / `ThumbClearOfCorner` | 50° / 0,3 | `AdventurerFigure.FirstPerson.cs` | el hueso del pulgar en la palma gira 50° como mucho (sin límite la piel de la base se daba vuelta: pliegue gris); el pulgar lejos de las cantoneras |
| `CradlePad` | 11 / 10 / 9 mm | `AdventurerFigure.FirstPerson.cs` | del hueso del dedo a la yema sobre el libro; con los 19 mm de `StoutFingerPad` los dedos bajo el lomo ya «tocaban» y no subían por la tapa |
| `RealCrossbowIn` / `RealCrossbowSupport` | (-0,1; -0,04; 0) / 0,04 m | `FirstPersonRig.cs` | ballesta en reposo: baja y a la derecha, distinta de la ballesta apuntada; con 0,08 la otra mano no llegaba (faltaban 2,5 a 4 cm) |

## 5. Referencias

- Escudo con correas (heater/kite): mano del escudo adelante y hacia el centro del cuerpo, codo a unos 90°, escudo pegado al cuerpo, cara perpendicular a la línea entre los rivales, borde arriba a la altura del hombro. Fuentes: de Gueules et d'Argent (escudo de principios del XIII), Cariadoc (guardia con heater, SCA). No hay manuales de época del heater.
- Cuenta del codo para que el antebrazo cruce a nivel: con brazo y antebrazo de medio largo cada uno, el puño en (0,42; -0,3; 0,4) y el codo hacia afuera dejan el antebrazo a ~7° de la línea del pecho. Con el puño en z 0,62 no se puede: el codo no llega tan adelante y el antebrazo queda en diagonal.

## 6. Errores ya cometidos (no repetir)

1. Juzgar armas o escudos en fotos tomadas desde una corrutina (§3).
2. Cruzar el brazo del arma en el bloqueo con escudo: el arma atraviesa la mano del escudo.
3. Centrar el escudo solo con el puño más cruzado sin acercarlo al pecho: queda centrado pero girado 25°, «muy de costado».
4. Dar por bueno un video al azar para un arreglo puntual: el luchador puede no hacer ese golpe, o verse de espaldas. Para eso, una pose fija en tres vistas.
5. `Carry.Forward` también lo usan las ballestas: un arreglo "para lanzas" filtra por `WeaponFamily.Spear`.
6. Un duelista creado a mano para una prueba necesita `Stats`, `Pericia` y `Who` (como `Arena.SpawnParty`); sin eso `ArenaEnemy.Update` falla.
7. Las clases son `Warrior, Knight, Brawler, Thief, Marksman, Sorcerer, Warlock, Healer` (no hay `Archer`).
8. Una toma de espada en un luchador con escudo: el brazo libre de la toma se lleva el escudo. Todo lo que la toma no sabe (escudo, lanza) se corrige después del Animator (`SyncBones`: `BraceShield`, `AimSpear`).
9. Cámara de revisión a distancia fija: un goblin (1 m) sale chico y no se ven las manos. Escalar la distancia por `ArenaEnemy.Height`.
10. Armar la guardia del escudo en el marco de `body.rotation`: las tomas inclinan el torso y la cabeza cae sobre la tabla (el escudo atravesó toda la cara del caballero). La guardia va en el marco del pecho (`ChestTurn`: hombros y columna) y la tabla se aparta del cuerpo entero (`BodySpheres`), llevando el puño con ella (`FistOut`) para que no se despegue de la mano.
11. Contar como choque lo que cuelga envainado: `AdventurerFigure.Held` incluye las armas guardadas; medir solo los hijos de `Hand(0)` y `Hand(1)`.
12. Una toma de puñetazo con dagas: el puño en guardia deja la hoja apuntando a la cara. La daga, como la lanza, se apunta adelante durante el golpe (`levelled`).
13. Guardia «de hoja» (`BladeGuard`, arma cruzada al frente) para cualquier arma: la lanza se cruza por el pecho y el muslo, el arco por la cabeza. Lanza y arco guardan en su postura lista.

14. Usar la toma de bloqueo de espada para quien no tiene espada: cruzó el arco por la cara del goblin. Arco (y foco) guardan con su propia pose.
15. Tensar de frente al blanco: la cuerda pasa por el pecho. El arquero tensa de perfil, hombro del arco al blanco.
16. Soltar la cuerda con el brazo estirado adelante: la mano salía disparada hacia el blanco como un zombi. Sigue hacia atrás junto a la oreja, codo doblado.
17. Mirar solo el puño: el puño quedaba fuera del cuerpo pero el mango y el pomo, detrás del puño, adentro (daga, garrote, maza del jefe al final del golpe; las tomas son de un cuerpo delgado y el goblin es panzón). Se aparta el puño hasta que el mango también salga (`WeaponClear`).
18. Comparar un id de golpe con `"arrow"` sin pasar por `RecipeMotion`: las habilidades del Tirador (ráfaga, abanico, flechas gemelas) no tensaban el arco.
19. Esferas del cuerpo espaciadas: tres por muslo sin la articulación de la cadera dejan huecos por donde pasa el borde del escudo. Que se pisen (radio mayor que la mitad de la separación).
20. Darle guardia a un arma que según las reglas no la tiene (`Loadout.CanGuard`): la ballesta salía cruzada delante de la cara en una pose que el juego nunca muestra. Su clic derecho apunta (`ArenaPlayer.Aiming`); el del arco tensa.
21. Una pose «de primera persona exacta» (ballesta apuntada, libro) pasada por `Near`: el techo y la subida la mueven. Esas poses ponen `eyeKeyed` y `Near` las deja como están.

## 7. Bitácora

1. 2026-12-06/08. Lanza goblin: en la estocada el puño quedaba girado por la toma de espada y la punta miraba atrás o al suelo → `AimSpear` la nivela hacia adelante durante el golpe. Aprobado.
2. 2026-12-08. Bloqueo con escudo: el mazo cruzaba por la mano del escudo → `BesideShield`. Aprobado.
3. 2026-12-08/09. Escudo de frente: primero `BraceFist` (0,55; -0,42; 0,62) (centrado pero girado 25°, «muy de costado»); con referencias, (0,42; -0,3; 0,4) y codo a nivel → tabla de frente. Aprobado («Así está bien»).
4. 2026-12-09. Revisión de todos los golpes con `CaptureEveryBlow`. Encontrado: (a) el caballero, al atacar, revoleaba el escudo al costado o arriba: las tomas de espada mueven el brazo libre y el escudo iba con él; (b) en la parada con escudo el arma cruzaba por delante, como el bloqueo antes; (c) la estocada de la lanza goblin abre el brazo libre como un ala (sin arreglar); (d) las manos no se pueden juzgar a ese tamaño: hace falta un primer plano de la mano.
5. 2026-12-09. Arreglo de (a) y (b) en `EnemyBodies.cs`: `ShieldFront[1]` también en la parada y en todos los golpes propios, salvo el golpe de escudo y el pesado desde su izquierda (que lo aparta a propósito); `BraceShield` corre después del Animator y le gana a la toma. Parada con escudo = (`BesideShield`, `ShieldGuard`). Hoja `galeria/estilo/goblin_nuevo/16_escudo_al_atacar_antes_despues.jpg`. Sin opinión del autor todavía.
6. 2026-12-09. El autor: el escudo atraviesa la cara del caballero en medio del golpe; y pide que la sesión detecte sola todos los choques. Hecho: control de choques en `CaptureEveryBlow` (ver §3). Primera lista: escudo contra torso y muslos del caballero y el jefe en casi todos los golpes (las tomas agachan el torso y tiran la pierna adelante bajo la tabla), garrote del goblin en el torso y muslo al final del golpe doble, dagas por la cabeza en el armado, arco por la cabeza en el bloqueo, asta de la lanza por el muslo en la parada. Arreglos: guardia del escudo en el marco del pecho, tabla y puño apartados del cuerpo, dagas apuntadas adelante, lanza y arco guardan en su postura, la mano libre del lancero toma el asta detrás del puño (`TakeShaft`, `ShaftReach` 1,2 largos de brazo). Pendiente de la nueva corrida.
7. 2026-12-09 (noche, el autor durmiendo: «detecta todos los errores por ti mismo»). Corridas por tandas a, b, c… hasta dejar en cero las pasadas de 3 cuadros o más. Arreglos: el puño del escudo sale del cuerpo (`FistClear`), la guardia del escudo no baja más de 30° con el pecho (el caballero en el tajo de revés apoyaba la tabla, mirando al piso, sobre el muslo: 20 cuadros), el puño de cualquier arma sale del cuerpo con su mango (`WeaponClear`), el arquero tensa de perfil y sigue hacia atrás al soltar, la guardia del arco sin la toma de espada, las habilidades del Tirador tensan, el Golpe de Escudo del caballero es una carga detrás del escudo (antes, el escudo empujado desde el primer paso de un tramo de 8 m). Resultado: goblins (garrote, dagas, arco, jefe) y caballero sin pasadas.
8. 2026-12-09. El autor sobre `primera_persona_otras_armas.jpg`: el grimorio colgaba de una esquina como un cartel, y la ballesta no defiende: apunta como una pistola. Con referencias (`referencias_primera_persona.md`): el clic derecho de la ballesta la apoya en el hombro y la lleva al ojo (`Aiming`, vista a 62°), y el libro va derecho e inclinado como para leer, abajo a la derecha. Falta la captura (`FirstPersonBodyGalleryTests.CaptureBlowSequenceAndOtherWeapons`). Cuatro corridas: libro con la mano a la vista bajo el medio del canto, ballesta apuntada centrada y sin inclinar, ballesta en reposo baja a la derecha. En la hoja, las filas son golpe, reposo y guardia o apuntar (no reposo, guardia y golpe). Los puntos claros de la tapa son runas, no dedos que la atraviesan.
9. 2026-12-09. El autor rechazó el libro tomado como tableta: «el libro se agarra en el medio donde se va a abrir y mirando hacia arriba». Ahora la palma va bajo el medio del lomo y el canto arriba (`FirstPersonRig.Cradle`); los dedos cierran articulación por articulación hasta tocar la tapa de su lado y el pulgar sube por la otra (`AdventurerFigure.CradleBook`, medido contra el libro real, abierto o cerrado); el brazo se ajusta para que el medio de la palma, no el hueco del puño, quede en el punto (`SnapPalm`). Al lanzar el libro se abre (`WeaponModel.GrimoireLeaves`: dos mitades con bisagra en el lomo). Hoja `galeria/armas/primera_persona_grimorio.jpg` (desde el ojo y de cerca por los dos lados, cerrado y abierto); la prueba falla si la palma no mira al canto o un dedo entra en el libro. Sin opinión del autor todavía.
10. 2026-12-09. Segunda vuelta (el coordinador): abierto se veía de canto y cerrado era una tabla enorme. Ahora el libro es más chico (0,22 m), más bajo, el lomo sube hacia adelante, abierto las hojas miran al ojo con runas (`GrimoireBook.PageMaterial`), el lomo se hunde al abrir, las cintas cuelgan del pie del lomo y el pulgar no dobla la piel de su base. Queda: abierto, la palma (puesta bajo el lomo) entra unos milímetros en la tapa de su lado, porque las tapas abiertas bajan más que el lomo; arreglo pensado: subir las bisagras al abrir lo que baja la tapa (`halfT·sen(hoja) − GrimoireBack`), igual en `BookDistance`.
