# Pendientes del autor

Lista corta para responder rápido (a voz está bien). Armada el 2026-11-17 desde `HABILIDADES.md`, `ia_enemigos.md`, `estilos_de_arma.md`, `rol_e_identidad.md` y `ESTADO.md`. Lo que ya está decidido no aparece; cuando respondas, se anota en `DECISIONES.md`.

## a) Bloquean las cinco habilidades base de Guerrero, Tirador y Hechicero
Del resto de las 17 decisiones de `HABILIDADES.md` ninguna frena a estas tres clases: las tres piezas nuevas (1), las pasivas (2, 3, 5), las variantes de vía (13, 15, 16) y el dominio (11, 12, 17) pueden esperar; Postura Férrea es del Caballero.
1. **(4) Puntos de estadística.** ¿Base 5 en cada una y 3 por nivel (87 a repartir en el nivel 30)? Recomienda: sí, provisional. Las habilidades escalan con estas estadísticas y la arena hoy usa constantes de 10.
2. **(8) Resistencia al control.** ¿Tras un aturdimiento o interrupción, el mismo enemigo resiste el siguiente 6 s? Recomienda: sí, desde el primer prototipo. Afecta a Rama de Relámpago y a empujes del Guerrero y del Tirador.
3. **(9) Lentitud física.** ¿Hace falta un estado nuevo para Tirador y Ladrón? Recomienda: no, se cubre con empujes; revisar jugando.
4. **(10) Calendario de desbloqueo.** ¿Niveles 1, 5, 10, 18 y 26 para todas las clases? Recomienda: sí.
5. **(14) Ranuras.** ¿5 en F-E y 6 desde D, más 1 de maestría en S, con la barra cambiable solo fuera de la mazmorra? Recomienda: sí.

## b) Abiertas de `ia_enemigos.md` (§10 y §11)
- **Bandas y rangos de pericia por especie (§10-3).** Construido con la recomendación (aceptar y ajustar tras probar). ¿Lo confirmas?
- **Tope de lectura 80 % y de parry 60 % (§10-4).** También construido con la recomendación (sí). ¿Confirmas?
- **Topes de aprendizaje por inteligencia (§10-6).** Recomienda 1 / 2 / 3-4 / 6+, con el jefe hobgoblin en 2.
- **Lo aprendido (§10-8).** Recomienda: lecturas por jugador, habilidades contra todos.
- **"Debe usarlo" (§10-9).** Recomienda: con la condición y, como mínimo, una vez cada 20 s.
- **Libreta del jefe (§10-10).** Recomienda: se borra entre peleas; el némesis queda para después.
- **Dificultad de la mazmorra y pericia (§10-11).** Recomienda: de −5 a +8.
- **Desaprender un engaño (§11).** ¿Cuánto tarda un jefe en darse cuenta, y depende solo de su inteligencia?
- **Señal de aprendizaje (§11).** ¿Signo de exclamación o gesto del jefe, sin decir qué aprendió?
- **Guardia con dirección solo para el pesado (§11).** ¿Cuándo entra la tanda: antes o después de las habilidades?
- **Ataque de manada y cansancio (§11).** ¿Entran al forcejeo junto con los lobos de salto largo, o más tarde?
- **Pendientes de §12.** Slimes rápidos, habilidades con etiqueta ligero o pesado y apuntar mejor con la ballesta (clic derecho): ¿alguno antes de las habilidades?

## c) Por decidir de `estilos_de_arma.md` y `rol_e_identidad.md` (2026-11-17)
- **Peso en kilos.** ¿Se muestra el número (70 kg, goblin de 40) o solo la categoría? Revisa lo aprobado antes.
- **Golpe que manda a volar.** ¿Desde qué fuerza o peso de arma ocurre, y cuánto daño hace chocar contra la pared o el piso?
- **Caída con giro.** ¿Qué pasiva la da (¿una de Ladrón o general?) y cuánto acorta el tiempo de levantarse?
- **Puntos de habilidad contra mejora por uso.** ¿Conviven los dos, o las habilidades suben solo por uso y los puntos van a pasivas?
- **Mochila.** ¿Cuánto aplomo suma y cuánto resta de velocidad y vigor? ¿Se puede soltar en combate y que otro se la lleve?
- **Agarrar desprevenido.** ¿Cuánta ventaja da en el forcejeo?
- **Entrenamiento.** ¿Qué da correr, cuánto tarda en perderse el bono, el gimnasio es del gremio o del poblado y cuál es el tope del bono?
- **Robo e identidad (`rol_e_identidad.md`).** ¿Cómo se detecta y se castiga un robo? ¿Los viewers y NPC tienen nombre oculto?

- **Cuero mujer: ¿Halcón es Poco común o Épico?** `cuero_juegos.py` y `tabla_sets.md` dicen Zarza = Raro y Halcón = Épico; `DECISIONES.md` (2026-12-01) dice Zarza = Rara y Halcón de Alba = Poco común (corrige el Épico del 11-29). El código (`HeavyArmour.Leather.cs`, `Situations.cs`) sigue la decisión: Halcón Poco común, Zarza Raro y mayores. Sin tocar hasta que se aclare; si Halcón es Épico, hace falta un set Poco común propio o caer en `cuero_comun`.

## d) Para mirar en Unity (cierra Unity para las pruebas automáticas)
- **Interfaz completa**: textos cortados o encimados (L, M, I, H/J, F2, N, B).
- **Animación procedural de goblins y jefe**: codos, rodillas y tobillos, pies plantados, inclinación al recibir golpes. Nunca la vio el autor.
- **Un pesado por enemigo**: ¿se lee por la postura, sin indicador? Incluye garras, dagas y el slime.
- **Escudo contra disparos**: ¿detiene flechas de frente? ¿La carga con escudo del jefe y su pose de guardia se ven bien?
- **Vigor de los enemigos**: brutos que se agotan, entrenados que descansan, veteranos que se retiran. ¿Se siente justo?
- **Finta del jugador y pericia**: cancelar un pesado con paso rápido o guardia; ¿los enemigos hábiles se distinguen de los torpes?
- **Mazas y dagas**: agarre con la cabeza hacia arriba.
- **Tanda de ajustes anterior**: disparo sin autoapuntado y con recarga larga, maná del mago, golpe de escudo y forcejeo, paso rápido con peso, parry y estoque. El equipo por defecto (espada y escudo) ahora es Pesada.

- **(2026-12-09, meta pre-beta) Caballero mujer con malla**: hoy no tiene modelo (el set «oso» es solo de la Guerrera; la prueba `WarriorSetTests.OnlyAWomanWarriorInMail…` lo pide así a propósito). ¿La Caballero con malla viste el oso, o espera su propio set de malla? Mientras, se ve con el uniforme debajo.
- **(2026-12-09) Inglés**: decidido por el autor, después del release en español. Estimación: tabla de textos + selector (menú y primer arranque), ~2.700 literales en 87 archivos de `Game/`, 2.400 frases de `Narrativa.json`, 11 encargos; 6-10 h con subagentes en paralelo, 12-18 puntos de uso semanal.
- **(2026-12-09) FALLOS 15 y 17**: mancha del uniforme escolar y túnica Común rota en la espalda no se reproducen; hace falta su captura o la semilla (y en quién, con qué luz). FALLO 16: ¿quiere rebote de busto con túnica (arreglo de raíz en `tela_base`) o basta el busto sostenido?
- **(2026-12-09) Apuntar con todas las armas**: la ballesta ya apunta al ojo con clic derecho (como ADS) y el arco tensa. Los focos mágicos (bastón, varita, libro) siguen pudiendo defender porque la regla lo permite. ¿«Con todas las armas» incluye la magia (clic derecho = apuntar el hechizo, sin guardia)?
- **(2026-12-09) Lobo contra el Jefe nivel 1**: en la pasada jugable un lobo común (48 de vida = 4 golpes básicos de un arma Común, `EnemyCatalog`) le bajó al Jefe Guerrero nivel 1 de 73 a 17 de vida en ~10 s, y la resistencia (barra naranja) llegó a 0/100 tras ~6 golpes, así que no pudo rematarlo (el lobo esquiva y quedó con un hilo de vida). Números de hoy: lanzada 12 (pesada, se esquiva o se desvía), mordisco 7, enfriamiento 2,2 s, mordida por la espalda sangra 4/s durante 4 s (+16); golpe ligero del Jefe 11 de resistencia (×1,35 a dos manos), resistencia 100, vuelve a 42/s tras 0,8 s sin gastar. No hay una intención escrita para "Jefe nivel 1 contra un lobo" (solo «ritmo de reacción, tipo Elden Ring» y que el lobo enseña a esquivar). ¿Un lobo de encargo F debe ganarse a nivel 1 pegando sin esquivar, o está bien que castigue al que no esquiva? Si hay que aflojar: bajar el daño del lobo, el coste del golpe ligero o que la resistencia vuelva antes. Sin tocar hasta su respuesta.
- **(2026-12-09) Voseo de los NPC**: la interfaz ya quedó toda en «tú». Los NPC (charlas, reclutamiento) mezclan voseo y tuteo. ¿Pasan todos a «tú», o algunos personajes usan voseo como voz propia (por rasgo o reino)?
- **(2026-12-09, pasada 3) Contratos vencidos y reputación**: la regla es −1 por contrato que vence (y romper uno cuesta lo mismo, fila del 2026-11-23), pero con ~40 contratos por día un gremio chico perdía 26-39 por amanecer sin jugar. Arreglo mínimo, provisorio: un amanecer cuesta como mucho −2 por vencidos (`Guild.MaxExpiredReputationPerDawn`) y la Corona no publica más si hay 40 abiertos (`Guild.MaxBoardContracts`). ¿Prefiere que solo cuesten reputación los que alguien tomó y dejó vencer, otro tope, o que el tablón tenga menos contratos por día?
- **(2026-12-09, pasada 3) El Jefe cae y los compañeros siguen en pie**: se sigue la regla del 2026-11-26 («si cae el Jefe, la salida es derrota»): el encargo falla y nadie gana experiencia por lo que se mata después de caer. Cambiado: en un encargo, lo recogido ya no se pierde si queda algún compañero en pie (solo si cae todo el grupo). ¿Quiere que en los encargos los compañeros puedan terminar el objetivo con el Jefe caído y que cuente como cumplido?
- **(2026-12-09, pasada 3) El día cambia a las 06:00**: el código lo hace a propósito (el día empieza al amanecer con el lote de la Corona; la Luna de Sangre de 21:00 a 06:00 es de un solo día). De noche el cartel sigue en el día anterior. ¿Lo deja así, o el cartel muestra la fecha nueva desde la medianoche (solo el texto)?
- **(2026-12-15, para el próximo release `0.1.6` / `prebeta-6` — protección de código y distribución)**:
  - **Cambiar Scripting Backend de `Mono` a `IL2CPP`** en Windows (`ProjectSettings` + módulo IL2CPP + Visual Studio C++ Build Tools): elimina las `.dll` de C# (`Managed/AdventurersGuild.*.dll`) del ejecutable y compila a código nativo (`GameAssembly.dll`), mejorando también el rendimiento de CPU.
  - **Capas extra sin impacto en FPS:** ofuscación de nombres antes de compilar IL2CPP (para que `global-metadata.dat` no exponga nombres de clases/métodos) + mantener repositorio privado en GitHub + distribución con acceso revocable (Steam Playtest o claves individuales en itch.io) si entran testers fuera de confianza.
  - **Reducir peso de build (~13.9 GB → ~2–3 GB) sin quitar 2K en `Alto`:** mantener 2K en armaduras/personajes cercanos (`globalTextureMipmapLimit` ya los baja a 1K en `Medio`/`Bajo`), pasar a 1K props/entornos secundarios, activar compresión **Crunch** en mapas de color (`albedo`, sin usar Crunch en normal maps) y migrar assets pesados fuera de `Resources/` (`Addressables` / evitar duplicar `.fbx` idénticos).
  - ~~**Pendientes del reporte `prebeta-4` (Kris) y `CRA-02` (`prebeta-5`) para `0.1.6`:**~~ **(2026-12-20, resueltos en código + pruebas EditMode 145/145 y PlayMode 8/8 en verde):** 7 puntos de feedback `prebeta-4` (texto del portón con `[O]`/`[W]`/`[E]`, íconos de moneda oro/plata/cobre en UI sin tocar `Currency.Format`, límite de nombre del gremio `28 → 48`, compra parcial por unidad al NPC en mostrador, bloque/separador «Atajos» sobre «Madurez» y «Tipo de ojos» en el creador, aclaración en vitrina/inventario/tutorial sobre hacha y tala fuera del pueblo, visibilidad permanente de mazmorras con `O` y arreglo de `0..3` compañeros en `SettleOuting`), horneado de calidades `Bajo`/`Medio`/`Alto` (`GraphicsLevelsMenu.CreateGraphicsLevels`), y corrección crítica de **CRA-02** (inclusión en build de `STP.RuntimeResources` mediante `StpInclude_RPAsset` etiquetado `GremioStpInclude`, verificación de shaders/formatos UAV con respaldo a `FSR`/`Linear`, y guardián autorrecuperable que restaura `RenderScale = 1.0` en `PlayerPrefs` si falla el Render Graph).
