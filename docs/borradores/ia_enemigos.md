> **Borrador, sin aprobar — 2026-11-17.** Guía de la IA de combate de los enemigos, armada sobre lo que el autor dictó ese día (pericia, jefes que aprenden). Todos los números son propuestas; cada uno lleva un nombre para volverse constante más adelante.

# IA de combate de los enemigos

Se apoya en: DISENO.md (Combate, "Combate: ajustes tras la primera prueba", "Peso y forcejeo", Enemigos, Estados), `borradores/enemigos.md` (especies, rasgos, jefes y las ideas del autor sobre pericia al final), HABILIDADES.md (recetas por componentes, regla de 6 s de resistencia al control, requisitos de activación) y `borradores/estilos_de_arma.md` (sigilo, peso, derribos).

Contenido:
1. Resumen
2. Pericia
3. Qué observa el enemigo (la memoria)
4. Catálogo de respuestas
5. Esbirros y enemigos simples
6. Jefes que aprenden
7. Reglas de justicia
8. Cómo se combina con forcejeo, requisitos y sigilo
9. Orden de construcción
10. Decisiones para el autor

---

## 1. Resumen

Cada enemigo tiene una **Pericia** de 1 a 100 que dice qué tan bien pelea. Es del individuo: la especie da un rango, el rol y la manada lo mueven. El enemigo guarda una **memoria corta** de lo que hizo cada jugador en los últimos segundos y, si su pericia alcanza, **lee hábitos** (abusar del básico, cargar pesados, esquivar sin parar) y elige una respuesta de un catálogo común. Cuanto más alta la pericia, más respuestas conoce, más seguido acierta y más rápido reacciona; nunca acierta siempre, y toda respuesta tiene un **aviso visible**. Los **jefes** además llevan una **libreta por jugador**: cuando un hábito se repite lo anotan y, hasta un tope según su inteligencia, **adquieren habilidades nuevas** de una lista propia de su arquetipo; no las olvidan y deben usarlas, así que el grupo puede engañarlos para que aprendan lo que no conviene. Todas las decisiones viven en reglas puras con el azar inyectado (`Juego/Assets/Scripts/Core/`), para que corran en un servidor.

---

## 2. Pericia

### 2.1 Bandas

| Banda | Pericia | Qué sabe hacer | Lectura correcta | Retraso de reacción | Cae en fintas | Ejemplos |
|---|---|---|---|---|---|---|
| **Bruto** | 1-10 | Atacar. A veces bloquea si tiene con qué. No lee nada | 0 % (no lee) | 0,6 s | No reacciona a la carga, así que la finta no le sirve al jugador | Slime (1-3), goblin básico (5-10), bandido torpe |
| **Instintivo** | 11-30 | Bloquear y esquivar; reacciona a lo que ve venir (un pesado cargado, un básico tras otro) | hasta 25 % | 0,45 s | Casi siempre (90 %) | Lobo solo (12-15), lobo en manada (15-20), goblin alfa |
| **Entrenado** | 31-55 | Lo anterior + parry a pesados, finta de tiempo propia, rodear para flanquear | hasta 50 % | 0,35 s | A menudo (60 %) | Hobgoblin, bandido especializado, hombre lagarto |
| **Veterano** | 56-80 | Lo anterior + fintas propias, aguantar con escudo a propósito, romper guardia, cambiar de objetivo | hasta 70 % | 0,25 s | A veces (35 %); la segunda vez seguida, menos | Capitán hobgoblin, jefe de banda, Madre de la manada |
| **Maestro** | 81-100 | Todo el catálogo; lee secuencias de requisitos (§8.2) | hasta 80 % (tope) | 0,15 s (piso) | Pocas (15 %) | Jefes de tiers altos (D en adelante) |

Notas:
- **Lectura correcta**: probabilidad de que, ante un hábito ya detectado, elija la respuesta que le gana. Si falla, elige otra al azar entre las que conoce (puede ser buena o mala). Constante `ReadChanceAtMax` = 0,8 y la curva entre bandas, lineal: `ReadChance = ReadChanceAtMax × (pericia − 10) / 90`, cero por debajo de 11.
- **Retraso de reacción**: tiempo entre que la acción del jugador empieza a verse y que el enemigo puede responder. `ReactionDelayMax` = 0,6 s, `ReactionDelayMin` = 0,15 s, lineal.
- **Fintas**: una finta solo engaña a quien reacciona a lo que ve. El bruto no se deja engañar porque no mira; el veterano sí mira, y por eso la finta le cuesta caro hasta que la anota (§3). Constantes `FeintBiteChance` por banda (tabla).
- **El rasgo Astuto** (enemigos.md §4.2) se reinterpreta como **+15 de pericia y fintas propias aunque esté por debajo de Veterano**, para que no haya dos sistemas de "inteligencia".

### 2.2 Cómo se calcula

`Pericia = tirada en el rango de la especie + rol + manada + veterano + dificultad`, todo con la semilla del enemigo y acotado a 1-100.

| Término | Valor propuesto | Constante |
|---|---|---|
| Rango de especie | slime 1-3, goblin 5-10, lobo 12-15, jabalí 5-8, seta 1-2, hobgoblin 35-45, esqueleto 15-25, araña 20-30, hombre lagarto 35-45, gólem 10-15, bandido 8-50 (el más amplio: torpes a especialistas) | `SpeciesPericiaMin/Max` |
| Rol alfa | +10 | `AlphaPericiaBonus` |
| Rol líder humanoide (bandido líder, capitán) | +15 | `LeaderPericiaBonus` |
| Plantilla de jefe | +20 | `BossPericiaBonus` |
| Manada (lobos y Gregario) | +2 por compañero de especie a 8 m, hasta +6; solo, −3 | `PackPericiaPerMate`, `PackPericiaMax`, `AlonePericiaMalus` |
| Veterano (especie F en E) | +5 | `VeteranPericiaBonus` |
| Dificultad propia de la mazmorra (0,8-1,3) | de −5 a +8, proporcional | `DifficultyPericiaScale` |

La manada se recalcula en vivo: si matas a dos lobos, el tercero baja de pericia y se nota (pelea más torpe). Eso premia separar la manada.

La regla de lectura de enemigos.md §5.2 se mantiene: en un grupo, los de una especie comparten **modificadores**, pero no la pericia exacta; todos caen en la misma banda salvo alfa y jefe, para que el jugador aprenda "estos goblins son torpes" en el primero.

---

## 3. Qué observa el enemigo (la memoria)

### 3.1 Qué anota
Solo lo que **se ve** (la animación empezó), nunca la tecla apretada antes.

| Evento | Detalle que guarda |
|---|---|
| Básico | Cuántos seguidos sin variar |
| Pesado | Empezó a cargar; lo soltó (golpe); lo canceló (**finta**) |
| Paso rápido | Dirección y cuántos en la ventana |
| Guardia sostenida | Cuánto tiempo seguido |
| Intento de parry | Acertado o al aire |
| Golpe de escudo | Resultado del forcejeo |
| Disparo o hechizo a distancia | Distancia al disparar |
| Posición | Si está en su espalda o flanco |
| Habilidad | Cuál (su identificador de receta) y, si tiene requisitos, los pasos previos |

### 3.2 Cuánto y de quién
- **Por jugador**: cada enemigo lleva una memoria separada por cada jugador que lo atacó o que tiene cerca. Lo que hace un compañero no cuenta como hábito tuyo.
- **Largo**: los últimos N eventos o los últimos 8 s, lo que sea menor. N depende de la banda: Bruto 0, Instintivo 3, Entrenado 5, Veterano 8, Maestro 12 (`MemoryLengthByBand`, `MemoryWindowSeconds` = 8).
- **Hábito**: un tipo de evento es hábito cuando ocupa al menos el 60 % de la memoria con un mínimo de 3 eventos (`HabitShare` = 0,6, `HabitMinCount` = 3). Excepción: "3 básicos seguidos sin variar" es hábito siempre.
- **Fintas anotadas**: si un enemigo Veterano o Maestro mordió una finta de un jugador, la próxima finta de ese jugador dentro de la ventana la muerde con la mitad de probabilidad (`FeintMemoryFactor` = 0,5).

---

## 4. Catálogo de respuestas

Cada respuesta tiene un aviso. Un enemigo solo puede usar las respuestas de su banda (columna) y que su cuerpo permita (sin escudo no bloquea; un slime nunca hace parry, enemigos.md §5.3).

| Hábito del jugador | Bruto | Instintivo / Entrenado | Veterano / Maestro | Aviso |
|---|---|---|---|---|
| **Básicos sin parar** | Sigue atacando; si tiene escudo, a veces lo sube | Sube la guardia antes (bloquea más) o da un paso atrás fuera de alcance | Paso lateral en el 3.º básico y golpe a la salida; o aguanta con escudo y castiga cuando el jugador se queda sin vigor | Guardia que sube; pie que se planta antes del paso lateral |
| **Pesados o carga larga** | Se come el golpe; un goblin cercano castiga el pesado fallido (ya existe) | Se aleja del alcance mientras cargas; Entrenado: **parry** con probabilidad | Parry, o entra a interrumpir la carga con un golpe rápido antes de que salga | Destello azul en el arma 0,3 s antes del parry (enemigos.md §1.2); paso adelante corto antes de interrumpir |
| **Distancia (kiting)** | Corre derecho hacia ti | Zigzag al acercarse; busca cobertura | Cierra con paso rápido, saca arma a distancia si tiene, o manda a otro a perseguirte | Cambio de postura (agacharse, desenfundar) |
| **Paso rápido sin parar** | Ataca donde estabas | Espera a que termine el paso (vigor bajo) y ataca a la salida | Retrasa el golpe (finta de tiempo), usa un barrido o área, corta el ángulo | Golpe que se queda sostenido en alto, visible |
| **Tortuga con guardia** | Pega al escudo | Rodea hacia el flanco | Pesado que rompe guardia, empujón o agarre (§8.1); o espera a que el vigor caiga | Brillo naranja de "rompe guardia" |
| **Buscar el parry** (parries al aire) | Nada | Retrasa sus pesados | Pasa a básicos (no se pueden desviar) o a imbloqueables | Pausa visible en el gesto; imbloqueable en rojo (enemigos.md §1.1) |
| **Golpe de escudo repetido** | Recibe el resultado del forcejeo | Se planta (aplomo más alto un instante) | Si es más liviano, se aparta y castiga la recuperación; si es más pesado, se queda y el jugador rebota | Se agacha y abre las piernas al plantarse |
| **Fintas** | No le afectan | Las muerde (tabla §2.1) | Muerde la primera; después la anota y castiga la carga cancelada | — (el aviso lo da el jugador) |
| **Por la espalda** | Gira lento | Gira más rápido; se aparta de la pared | Pega la espalda a una pared o a un compañero; avisa al grupo | Mira por encima del hombro |

Reglas del catálogo:
- **Parry igual para todos**: el enemigo solo hace parry a pesados; a los básicos responde bloqueando o esquivando (decidido, DISENO.md).
- **Probabilidad de parry**: `ParryChance = ReadChance × 0,75`, con tope `MaxParryChance` = 0,6 por pesado.
- **Las fintas del jugador**: cancelar la carga del pesado con paso rápido o guardia antes de soltarla. Es lo que convierte la carga en información que el jugador controla.

---

## 5. Esbirros y enemigos simples

La meta es que los simples sean baratos y distintos por **temperamento**, no por lectura.

| Especie | Temperamento | Qué hace hoy (prototipo) | Qué suma esta guía |
|---|---|---|---|
| **Slime** | Insistente, sin cabeza | Se acerca saltando; su caída marca un círculo | Nada: pericia 1-3, no lee. Su lección es el aviso largo |
| **Goblin** | Oportunista y cobarde | Espera turno en un anillo, castiga el pesado fallido, sube la guardia a veces; los de dagas hacen parry; arqueros mantienen distancia | Pericia 5-10. Solo respuestas de Bruto. El castigo al pesado fallido queda (no es lectura: es oportunismo) |
| **Lobo** | Manada | Se mueve por los flancos, salta desde atrás, esquiva de costado | Pericia ligada a la manada (§2.2): en grupo lee "carga larga" y se aparta; solo, no |
| **Jefe hobgoblin** | Mandón | Maza y escudo, parry, cuerno a media vida | Ver §6 |

### 5.1 Grupo y líder
- Se mantienen las **dos fichas de ataque** de la arena (solo dos atacan a la vez); el líder puede pedir una tercera durante una orden.
- **La pericia del líder decide la orden; la de cada esbirro, qué tan bien la cumple.** Un capitán listo con goblins torpes da buenas órdenes mal ejecutadas: eso se ve y se aprovecha.
- Órdenes (datos, una a la vez, con grito o gesto visible):

| Orden | Cuándo la da | Aviso |
|---|---|---|
| Rodear | El jugador da la espalda a un espacio abierto | Grito, brazo que señala |
| Disparar | El jugador se aleja o se cubre | Brazo en alto; arqueros tensan juntos |
| Proteger al líder | Vida del líder bajo 50 % | Escudos se juntan delante |
| Ir por el que cura o dispara | Un jugador sostiene al grupo desde atrás | Señala a ese jugador |

- Al morir el alfa, los demás pasan a Cobardes (enemigos.md §4.2, sin cambio).

---

## 6. Jefes que aprenden

Vale para los tres tipos que nombró el autor: humanoide (líder), grande y bestia. Complementa a las **fases** de enemigos.md §7.1 (60 % y 25 % de vida): la fase cambia lo que el jefe es; el aprendizaje cambia cómo te responde a ti.

### 6.1 La libreta por jugador
- Además de la memoria corta, el jefe lleva una **libreta** por jugador que dura toda la pelea: cuenta de cada tipo de evento y qué habilidades vio.
- **Lectura** (barata): cuando un hábito pasa el umbral, el jefe lo anota para ese jugador y su lectura contra ese hábito sube +20 puntos (sin pasar el tope de 80 %). Es "este salta mucho".
- **Aprendizaje** (caro): si el hábito es del grupo (lo hacen dos o más, o uno de forma muy marcada), el jefe **adquiere una habilidad** de su lista y la usa contra todos.

| Umbral | Valor propuesto | Constante |
|---|---|---|
| Para anotar un hábito | 6 eventos del tipo en la libreta y ≥ 40 % de las acciones de ese jugador en los últimos 30 s | `NoteMinCount`, `NoteShare`, `NoteWindowSeconds` |
| Para aprender una habilidad | hábito anotado en 2 jugadores, o en 1 durante 45 s seguidos | `LearnPlayers`, `LearnSoloSeconds` |
| Habilidades vistas | una habilidad vista 2 veces queda anotada y su aviso lo lee con +20 | `SkillSeenToNote` |
| Primer aprendizaje | no antes de 45 s de pelea | `FirstLearnSeconds` |
| Entre aprendizajes | al menos 30 s | `LearnCooldownSeconds` |

### 6.2 Tope por inteligencia

| Jefe | Hábitos anotados por jugador | Habilidades aprendidas (total) | Ejemplo |
|---|---|---|---|
| Inteligencia baja | 1 | 1 | Gran Masa, Colmillo Viejo |
| Media | 2 | 2 | Caudillo goblin, Capitán hobgoblin, Madre de la manada |
| Alta | 3 | 3-4 | Jefe de banda, Reina tejedora |
| Muy alta (tiers altos) | 5 | 6+ | Por definir con los tiers D en adelante |

La inteligencia del jefe es un dato de su plantilla (`BossIntellect`), separado de la pericia: un jabalí gigante puede pelear bien (pericia) y aprender poco (inteligencia).

### 6.3 Habilidades aprendibles por arquetipo
Cada jefe empieza con su juego básico y tiene una lista de la que elige según el hábito. Ejemplos:

**Humanoide líder** (Caudillo goblin, Capitán hobgoblin, Jefe de banda)

| Hábito del grupo | Aprende | Aviso al usarla |
|---|---|---|
| Mucha movilidad (pasos rápidos) | **Trampas**: siembra cepos en los caminos de esquive | Se agacha y deja un objeto visible en el suelo |
| Mucha distancia | **Saca el arco** o **ordena disparar** a sus esbirros | Desenfunda; grito de orden |
| Mucha distancia (alternativa) | **Carga de cierre**: paso largo con escudo hacia el tirador | Baja el hombro y raspa el suelo |
| Muchos básicos | **Muro de escudos**: dos esbirros se le ponen delante | Grito y golpe de escudo contra escudo |
| Uno cura y sostiene | **Marcar al sanador**: todos van por él | Señala con el arma |

**Jefe grande** (Mole del pantano, gólem, gigantes)

| Hábito del grupo | Aprende | Aviso |
|---|---|---|
| Atacan su punto débil o su espalda | **Proteger el núcleo**: pega la espalda a la pared o se gira de golpe | Gira la cabeza hacia quien está detrás |
| Se le suben a los hombros | **Sacudida**: se sacude y tira al que está arriba | Se encorva y tiembla 1 s |
| Muchos pasos rápidos alrededor | **Pisotón ampliado** (radio mayor) | Levanta la pierna más alto y más tiempo |
| Mucha distancia | **Arrojar escombros** | Arranca un trozo del suelo |
| Le castigan las piernas para derribarlo | **Guardia baja**: se arrodilla protegido a propósito | Apoya los brazos delante de las rodillas |

**Jefe bestia** (Madre de la manada, Reina tejedora, Colmillo Viejo)

| Hábito del grupo | Aprende | Aviso |
|---|---|---|
| Mucha distancia | **Esconderse y emboscar** desde un flanco | Se agazapa y sale de la vista |
| Uno sostiene al grupo | **Aullido de caza**: la manada va por ese jugador | Aúlla mirándolo |
| Muchos pasos rápidos | **Redes o barro** en el suelo donde esquivan | Escupe al piso, no al jugador |
| Muchos pesados | **Mordisco al que carga**: salta sobre quien está cargando | Se agacha y mira fijo al que carga |
| Lo rodean | **Embestida en giro** | Escarba en círculo |

### 6.4 No olvida, y debe usarlo
- Lo aprendido **no se desaprende** y **entra en su rotación**: cuando se da la condición, lo usa; y como mínimo una vez cada 20 s aunque no se dé (`LearnedMinUseSeconds`).
- **Eso se puede explotar**: el grupo puede mostrar mucha distancia al principio para que el jefe gaste sus aprendizajes en arco y trampas, y después pasar al cuerpo a cuerpo. Con un tope de 2, el Capitán queda con dos herramientas que ya no le sirven. Es buscado: premia pensar la pelea y es material de stream.
- **Todo lo aprendido abre un hueco**: cada habilidad nueva tiene su ventana de castigo (sacar el arco deja caer el escudo; sembrar trampas lo deja agachado). El jefe se vuelve más difícil de leer, no más injusto.

### 6.5 Señal de aprendizaje
- Gesto corto propio del jefe (se detiene, mira al jugador, gruñe o asiente) y una línea en pantalla: "El Capitán te ha estudiado: das muchos pasos rápidos".
- Un ícono chico sobre el jugador estudiado, visible para todo el grupo, con el hábito anotado.
- Al adquirir una habilidad, cambio visible en el cuerpo: saca el arco de la espalda, se cuelga la bolsa de trampas.

### 6.6 Dificultad que crece sin volverse imposible
- **Más estrategia, no más poder**: aprender nunca sube vida, daño ni velocidad.
- Topes: el de inteligencia (§6.2), el de lectura (80 %), los enfriamientos de §7.
- **Peleas largas aceptadas** (autor): el objetivo es un jefe que valga la pena vencer, no una bolsa de vida. Por eso conviene revisar la vida ×12 de la plantilla de jefe (enemigos.md §7.1): si el jefe aprende, la pelea ya se alarga sola (ver decisión 7).
- La libreta se borra al terminar la pelea.

---

## 7. Reglas de justicia

| Regla | Valor propuesto | Constante |
|---|---|---|
| Toda respuesta tiene aviso visible y mínimo | parry 0,3 s (ya existe); paso lateral 0,2 s; guardia 0,15 s; romper guardia 0,5 s | `ParryTellSeconds`, `SidestepTellSeconds`, `GuardTellSeconds`, `GuardBreakTellSeconds` |
| Nunca perfecto | lectura ≤ 80 %; parry ≤ 60 % por pesado | `ReadChanceAtMax`, `MaxParryChance` |
| Enfriamientos | parry 4 s (ya existe), paso lateral 3 s (ya existe), guardia 2,5 s (ya existe) | `ParryCooldown`, `DodgeCooldown`, `GuardCooldown` |
| No contra dos veces seguidas al mismo jugador | la misma respuesta contra el mismo jugador espera 6 s | `SameCounterCooldown` |
| Reacción mínima | 0,15 s aunque la pericia sea 100 | `ReactionDelayMin` |
| Solo lee lo que se ve | nunca la tecla, nunca lo que está fuera de su vista (60° al frente, ya existe) | `SightAngle` |
| Una sola contra por golpe del jugador | si dos enemigos podrían responder, responde el que tiene ficha de ataque | — |
| Control | la regla de 6 s de resistencia al control (HABILIDADES.md) vale igual para enemigos y jugadores | — |

---

## 8. Cómo se combina con otros sistemas

### 8.1 Peso y forcejeo
- El enemigo usa la misma cuenta de empuje contra aplomo (DISENO.md, "Peso y forcejeo").
- **Plantarse** (Instintivo en adelante): al leer que viene un golpe de escudo, sube su aplomo un instante (+30 %, `BraceAplomoBonus`). El aviso es visible.
- **Elegir el forcejeo**: un enemigo listo y liviano evita el choque con un jugador pesado (se aparta); uno pesado lo busca contra un jugador tortuga.
- **Entorno**: Veterano en adelante evita tener una pared detrás (chocar hace daño) e intenta empujar al jugador contra ella.
- **Derribos**: levantarse depende de su peso (estilos_de_arma.md). La pericia no acorta el tiempo en el suelo; decide qué hace al levantarse (rodar lejos o atacar).

### 8.2 Habilidades con requisitos
- Los requisitos (3 pasos rápidos, 2 básicos y un golpe por la espalda, arma encendida; HABILIDADES.md, última sección) **son su propio aviso**: el enemigo los ve igual que el jugador.
- Maestro: reconoce una secuencia en curso con su probabilidad de lectura y la corta (se aparta o interrumpe antes del último paso).
- Jefe de cualquier banda: una habilidad con requisitos vista 2 veces queda anotada (§6.1) y la lee con +20.
- Consecuencia buscada (autor): **cuándo revelar los movimientos fuertes** es una decisión. Contra un bruto se pueden gastar sin cuidado; contra un jefe, cada uso le enseña.

### 8.3 Sigilo y enemigo desprevenido
- Un enemigo que no te detectó **no tiene memoria ni lectura**: no responde a nada. El primer golpe desde sigilo no se lee.
- Al detectarte empieza con la memoria vacía; un jefe empieza su libreta ahí.
- **Desprevenido** da ventaja en el forcejeo (estilos_de_arma.md); se suma a lo anterior.
- La detección (sigilo por nivel de habilidad contra percepción) es otro sistema; esta guía no la cambia.

---

## 9. Orden de construcción

### 9.1 Lote 1: arena actual (un subagente de código)
1. **Mover las decisiones a Core**: una regla pura que recibe los eventos vistos y el azar inyectado y devuelve la respuesta. `ArenaEnemy` solo la ejecuta. Hoy las decisiones viven en `ArenaEnemy` (presentación) con `Time.time` y su propio azar.
2. **Pericia en el enemigo**: rango por especie del §2.2 para slime, goblin, lobo y jefe hobgoblin, tirada con la semilla; modificador de manada para lobos; Astuto no existe aún en el código, se omite.
3. **Corregir el parry**: hoy los goblins de dagas y el jefe hacen parry **a básicos** (el jefe tras 2 seguidos). Pasa a: parry solo a pesados; contra básicos, guardia o paso lateral.
4. **Memoria corta** con los eventos de §3.1 que la arena ya produce (básico, pesado, pesado fallido, paso rápido, guardia, golpe de escudo, disparo).
5. **Cuatro filas del catálogo**: básicos sin parar, pesado o carga, paso rápido sin parar, tortuga con guardia. Con los avisos que ya existen (destello, guardia, paso lateral).
6. **Finta del jugador**: cancelar la carga con paso rápido o guardia, si hoy no se puede.
7. **Línea de depuración** en la arena ("lee: básicos sin parar") para que el autor vea qué pensó el enemigo al probar.
8. **Pruebas EditMode** de las reglas puras con semilla fija: el bruto nunca lee ni hace parry; nadie hace parry a un básico; la lectura no pasa del tope; los enfriamientos se cumplen; el bruto ignora la finta y el instintivo la muerde.

### 9.2 Lote 2: con habilidades
- Lectura de requisitos (§8.2), plantarse ante el empujón (§8.1), órdenes del líder (§5.1), filas restantes del catálogo (distancia, buscar el parry, fintas, espalda).

### 9.3 Lote 3: jefe que aprende
- Libreta, umbrales, tope y señal de aprendizaje sobre el **jefe hobgoblin** de la arena, con dos aprendibles: **trampas** (grupo móvil) y **ordenar disparar / sacar el arco** (grupo a distancia). Después, el arquetipo bestia con la Madre de la manada.

---

## 10. Decisiones para el autor

| # | Decisión | Recomendación |
|---|---|---|
| 1 | Nombre del medidor: Pericia, Presteza, Instinto de combate | **Pericia.** "Presteza" suena a velocidad, y la velocidad ya la dan Destreza y los rasgos |
| 2 | ¿El jugador ve el número de pericia? | **No.** Se deduce peleando. Como mucho, una pasiva de percepción o el tasador de criaturas muestra la banda ("parece hábil") |
| 3 | Bandas y rangos por especie (§2) | **Aceptar para el prototipo** y ajustar tras la primera prueba en la arena |
| 4 | Tope de lectura 80 % y de parry 60 % | **Sí.** Nunca perfecto es la regla que lo hace justo |
| 5 | ¿Astuto pasa a ser "+15 pericia y fintas"? | **Sí.** Un solo eje de inteligencia en vez de dos |
| 6 | Topes de aprendizaje por inteligencia (§6.2) | **1 / 2 / 3-4 / 6+**, con el jefe hobgoblin en 2 |
| 7 | Vida del jefe (×12 en enemigos.md §7.1) con aprendizaje | **Anulada por el autor (2026-11-17)**: la vida del jefe queda como esté, ver §11 |
| 8 | ¿Lo aprendido es contra todos o solo contra quien lo enseñó? | **Lecturas por jugador; habilidades contra todos.** Sacar el arco es para el grupo entero |
| 9 | "Debe usarlo": ¿siempre que se dé la condición o también sin ella? | **Ambas**: con la condición, y una vez cada 20 s como mínimo. Hace posible el engaño |
| 10 | ¿La libreta del jefe se borra entre peleas? | **Sí.** Un jefe recurrente que recuerde al grupo (némesis) queda como idea para después |
| 11 | ¿La dificultad propia de la mazmorra mueve la pericia? | **Sí, de −5 a +8.** Las mazmorras más caras tienen enemigos más listos, no solo más fuertes |
| 12 | Cómo hace finta el jugador | **Cancelar la carga del pesado con paso rápido o guardia.** Sin botón nuevo |
| 13 | Reescribir en enemigos.md el parry a básicos del Hobgoblin, Astuto y Capitán hobgoblin (§3, §4.2, §7.2) | **Sí**: pasan a "bloquea o se aparta de los básicos repetidos; parry a los pesados" |

---

## 11. Correcciones e ideas del autor tras leer la guía (2026-11-17)

Decidido (ver DECISIONES.md): nombre Pericia; el número no se ve; parry enemigo solo a pesados; finta = cancelar la carga; la vida del jefe **no** se baja (anula la recomendación 7); Astuto = +15 de pericia y fintas; el instinto de la especie no depende de la pericia.

Cambios a esta guía, pendientes de detallar:
- **Desaprender un engaño** (cambia §6.4): si el jefe deja de ver durante un tiempo el hábito que aprendió, entiende que fue un engaño y lo descarta. Sin esto, el grupo abusaría enseñándole cosas falsas antes o al inicio del combate. Qué tan rápido se da cuenta depende de qué tan listo sea.
- **Órdenes del líder** (§5.1): las da con un gesto de la mano y **apartándose primero** de la zona de golpes; no ordena mientras le están pegando.
- **Señal de aprendizaje** (cambia §6.5): un signo de exclamación o gesto que indique que aprendió algo, **sin decir qué**.
- **Instinto aparte de la pericia**: habrá slimes rápidos que den pasos rápidos aunque sean brutos.
- **Lobos**: sin parry y sin bloqueo. Se centran en moverse: saltos largos, saltar por encima del jugador para atacar por detrás, morder las piernas, ir al cuello, además de los ataques comunes.
- **Ataque de manada**: si un lobo te muerde una pierna y otro la otra, te tiran o al menos te desestabilizan. Entra en el forcejeo.
- **Cansancio**: cuanta menos vida tenga el jugador, más fácil es tirarlo. Entra en el forcejeo.
- **Guardia y parry con dirección**: el bloqueo debe mirar hacia donde viene el arma (de arriba, de un costado), no solo hacia el enemigo. Una guardia mal orientada gasta más vigor; llegar a cero de vigor defendiendo rompe la guardia y deja desestabilizado. El parry apunta al arma del contrincante.
- **Enemigos ocultos**: como la pericia no se ve, puede haber enemigos que parecen comunes y no lo son.
- **Límite de la guardia con dirección (autor, 2026-11-17)**: no debe volverse un juego de elegir dirección en cada golpe. Los básicos son básicos, sin dirección. Solo el **pesado** puede variar (de arriba a la cabeza, que es punto débil; de un costado) y debe leerse por cómo se prepara el arma, para que el jugador entienda hacia dónde hacer guardia. Tanda propia, después del lote 1.

## 12. Un pesado por enemigo (autor, 2026-11-17, tras probar la arena)
Decidido:
- **Cada enemigo cuerpo a cuerpo tiene un único ataque pesado**, que es el que se puede desviar con parry. También los de garras y dagas.
- **Sin indicador de "esto es un pesado"**: se reconoce por la postura y la preparación del golpe. Estudiar a los enemigos es parte del juego; habrá jugadores que sepan más y hagan de maestros o tutores.
- **Slime**: su ataque de cargar y saltar es el pesado.
- **A distancia**: el arquero puede cargar el arco; la ballesta, la ballesta pesada y la de repetición no tienen pesado. Los magos tampoco por ahora.

Para más adelante, sin implementar:
- **Slimes rápidos**: mucha más agilidad y saltos, difíciles de alcanzar. Básico: se acerca y da un cabezazo rápido, sin tiempo de reacción. Pesado: se acerca, carga y sale derecho como una flecha al pecho, rápido, en vez del salto en curva.
- **Habilidades con etiqueta ligero o pesado**: una habilidad marcada como pesada se puede desviar con parry; más difícil que un golpe, pero posible. Habrá también habilidades defensivas.
- **Ballestas del jugador**: con clic derecho se apunta mejor, como con una mira. Es lo propio de las ballestas.

## Una sola IA para enemigos y aliados (anotado el 2026-11-17)
Dicho por el autor tras probar el duelo de la arena: lo que se mejora en la IA vale para todos. Enemigos, duelistas y los futuros NPC de party comparten la misma mente; cambian la pericia, el instinto y lo que su cuerpo puede hacer.
- Cada criatura entiende sus debilidades y pelea según ellas: un slime o un lobo intentan esquivar más, no solo ir y pegar.
- Las mejoras hechas para el duelo no deben quedar solo para duelistas. Ya son generales: no dar pasos contra la pared, disparar acorralado, esquivar disparos (quien puede esquivar, según su pericia).
- Siguen solo en duelos, a revisar: paso rápido ofensivo, elección entre básicos y pesado, guardia contra básicos por pericia, escudo que frena disparos por probabilidad.
- Falta: que los slimes puedan esquivar (hoy su cuerpo no tiene esa respuesta) y un perfil de "qué tan evasiva es" por especie.

## Conciencia de la pelea: percepción, puntaje y tácticas (acordado con el autor el 2026-11-18; muy necesario, para más adelante; sin construir)
Motivo: en la salida del Jefe, atraer al jefe mientras dos compañeros le pegan por la espalda lo vuelve trivial. Hoy todo enemigo elige al más cercano y la pericia no interviene en a quién atacar.

Tres piezas, todas en las reglas puras y válidas para enemigos, compañeros y duelistas:
1. **Percepción**: cada NPC guarda una ficha corta de cada combatiente que ve: distancia, si le da la espalda, vida que le queda, daño que me hizo, cuánto de mis golpes le entra, si castea, si está ocupado o solo. La pericia decide qué tan completa y fresca es la ficha.
2. **Decisión por puntaje con compromiso**: blancos y tácticas reciben puntos según la ficha, con pesos por banda. Una vez elegido un blanco, lo mantiene unos segundos; solo cambia antes por un golpe muy fuerte. Sin compromiso, un Instintivo golpeado por cuatro a la vez no sabría a quién pegarle (objeción del autor).
3. **Tácticas como respuesta a lo que lee**: "mis golpes no le entran" → cambia de blanco, usa rompeguardias, un pesado, algo penetrante, o lo rodea; "me rodean" → se pone contra una pared; "está casteando" → va a cortarlo; "está por caer" → lo remata. Pericia alta: sostiene una intención unos segundos (por ejemplo matar a la Hechicera) en vez de decidir de cero cada instante.

Elección de blanco por banda:
- Bruto: el más cercano.
- Instintivo: el que le dio el golpe más fuerte, y se queda con él unos 4 s.
- Entrenado: el que más daño le hizo; ignora al que no logra lastimar o busca cómo penetrar su defensa (pedido del autor).
- Veterano: además prefiere al más débil a su alcance (poca vida, lanzador o tirador sin defensa de cerca) y evita dar la espalda a dos.
- Maestro: remata, corta casteos y se reposiciona si lo rodean.

Orden propuesto: primero percepción y elección de blanco; después las tácticas; al final las intenciones sostenidas. El foco del autor está en las pericias altas.

## Detección y vida pasiva de los enemigos (dictado del autor, 2026-11-19; sin construir)
Hoy, en la cueva: un enemigo dormido despierta si el jugador o un compañero está a menos de 13 m sin roca en el medio, sin importar hacia dónde mira; o si lo lastiman; o si despierta otro de su cámara.

### Lo que pidió
- **Vida pasiva**: sin nada que hacer, los monstruos no se quedan clavados ni dan vueltas en círculo. Más adelante, actitudes: acostados, haciendo guardia, comiendo, sentados, entretenidos con algo.
- **Vista con dirección**: ven hacia donde miran. Se puede empezar un combate por la espalda, o evitarlo del todo con sigilo. La zona de visión no tiene que ser ilógicamente corta: si el goblin puede mirar de un lado a otro, lo hace.
- **Distracciones**, más adelante: tirar piedras, botellas y parecidos para hacer ruido, que vayan a mirar y pasar por otro lado.
- **Sentidos según la especie**: el lobo oye y huele mejor de lo que ve.
- **Olfato**: depende de la comida que lleve el grupo en la mochila. La carne y la comida bien cocinada atraen mucho a los lobos; un pedazo de queso o de pan, casi nada.
- **Oído**: caminar rápido hace ruido. Las armaduras ligeras no suenan, las medianas poco o nada, las pesadas hacen el ruido de la cota chocando con todo.
- No es detección segura: sube la **probabilidad** de que te detecten.
- En una cueva, angosta, es normal que te detecten; en mazmorras más abiertas o en exteriores va a hacer falta sigilo para evitar peleas innecesarias.

### Respuestas del autor a las dudas de detección (2026-11-19)
- **Golpe por la espalda a quien no te vio**: crítico asegurado. Si además cae en su punto débil (espalda o cabeza, según el enemigo), el daño es masivo. Puede matar de un golpe y está bien: es uno entre todos los enemigos del lugar, y hace que jugar con sigilo sea otra estrategia válida, no solo entrar y matar. La bifurcación Asesino se especializa justo en eso.
- **Compañeros NPC**: por ahora, para probar, imitan al jugador (se agachan y siguen su ritmo). Todavía no tienen personalidad propia. Más adelante: aunque tengan personalidades distintas, nadie empieza un combate si todos dicen que no, salvo que haya uno con ganas de pelear.
- **Quién se entera**: depende de la especie. Un lobo aúlla y los demás lobos se acercan y vigilan hacia donde él mira, hasta detectarte. Goblins y bandidos se avisan. Un slime probablemente no tiene cómo avisar.
- **Cuánto dura la búsqueda**: por ahora, mientras se prueba, una vez alerta no paran nunca. Meta: si lográs esconderte, revisan los lugares donde podrías estar (detrás de rocas, de árboles); si no te encuentran, al rato se aburren y se van, pero no vuelven a estar pasivos: quedan en una postura más alerta, con más chance de descubrirte, y no solo el que te persiguió sino todos, porque avisó.
- **Qué se construye ahora**: vista con cono, oído por movimiento y los tres estados. Olfato y ruido de armadura quedan anotados para cuando existan comida en la mochila y armaduras.
- Lectura de la sesión, a confirmar: existe una postura agachada de sigilo (el autor dijo que los compañeros 'te siguen agachados'), no solo caminar despacio.
