# Habilidades base de las ocho clases

Propuesta de diseño para las habilidades que se juegan en los rangos F y E (niveles 1 a 30), antes de elegir vía. Se apoya en [DISENO.md](DISENO.md) (Clases, Estadísticas, Combate, Habilidades, Estados) y en [DECISIONES.md](DECISIONES.md).

**Todos los números de este documento son provisionales.** Sirven para ver proporciones y probar; se ajustan jugando.

Contenido:
1. Vocabulario de componentes (la receta)
2. Las 40 habilidades activas, clase por clase
3. Animaciones: cuántas hacen falta
4. Pasivas a elegir (sistema de build), con builds de ejemplo
5. Presupuesto de poder y comprobación de las 40
6. Evolución de habilidades: por uso y por camino
7. Resumen, riesgos y decisiones para el autor

---

## 1. Vocabulario de componentes

Cada habilidad es una **receta**: una lista cerrada de piezas con valores. No hay casos especiales en código; el motor solo sabe ejecutar estas piezas. Es el mismo vocabulario que usarán después las habilidades creadas por jugadores.

### 1.1 Piezas

| Pieza | Valores posibles | Notas |
|---|---|---|
| **Forma** | golpe (cuerpo a cuerpo, un objetivo), proyectil, cono, línea (atraviesa), área (círculo), propio, aliado, invocación, colocado (trampa u objeto) | Invocación y colocado **no los usa ninguna clase base**: quedan para Invocador, Domador y Trampero |
| **Puntería** | recta (hacia donde mira), marcado (sigue al objetivo marcado), suelo (punto elegido en el suelo) | |
| **Medidas** | alcance (m), radio o ángulo, cantidad (número de impactos), persistencia (s que dura una zona) | |
| **Elemento** | físico, fuego, hielo, rayo, naturaleza, luz, oscuridad | Gratis en el presupuesto: lo compensan las resistencias de los enemigos |
| **Efecto** (uno o varios) | daño, curación, escudo, estado negativo, bono, **limpiar**, desplazamiento propio, desplazar enemigo (empujar o atraer), provocar, sigilo | Estados y bonos son los de la tabla de DISENO.md, sin nuevos |
| **Condición** (opcional) | por la espalda, desde sigilo, al recibir un golpe (ventana), al pisar (solo colocado), objetivo con estado X | La parte condicionada de los efectos cuesta la mitad |
| **Costo** | recurso (maná, vigor, ki o **vida**), preparación (s), enfriamiento (s) | |
| **Escalado** | una estadística | Define la "potencia" de la habilidad |
| **Animación** | un clip de la familia del arma + un efecto visual del catálogo | Ver §3 |

Cambios respecto del punto de partida, cada uno por necesidad clara:
- **Limpiar** (quita un estado negativo): el diseño dice que cada estado tiene una cura conocida "por habilidad de Sanador"; hacía falta la pieza.
- **Vida como costo**: identidad del Brujo (paga con su cuerpo). Solo una habilidad base la usa.
- **Condición**: el combate de reacción pide habilidades que premian la posición y el momento (contraataque, golpe por la espalda).

### 1.2 Unidades

- **Potencia** = el daño (o curación) de un ataque básico de esa clase con su arma y su estadística. Todas las habilidades se expresan en % de potencia: "daño 150 %" es un golpe y medio. Propuesta: potencia = valor del arma o foco × (1 + 0,03 × estadística de escalado).
- **Recursos**: reserva de referencia de 100 para maná, vigor y ki. La reserva real crece con las estadísticas (Inteligencia para maná, Constitución para vigor); los costos son fijos, así que subir la estadística permite más usos.
- **Ki** (solo Luchador): empieza cada combate en 0, máximo 100. Se gana +5 por golpe básico que acierta, +12 por pesado, +20 por parry exitoso. Pasados 5 s sin combatir se pierde a 4 por segundo.
- **Estados** (duración estándar): Sangrado 6 s, Quemadura 5 s, Veneno 8 s, Congelación 4 s, Electrocución instantánea (interrumpe y salta a 1 enemigo a 5 m), Maldición 8 s, Aturdimiento según la receta.
- **Bonos** (duración estándar 8 s): Fortaleza +15 % daño; Guardia −20 % daño recibido; Celeridad +15 % velocidad de ataque y de movimiento; Bendición −50 % duración de estados negativos.
- **Control sobre jefes**: tras un aturdimiento o interrupción, el mismo enemigo resiste el siguiente durante 5 s (decidido el 2026-11-17). Sin esta regla, tres clases con interrupción dejan a un jefe sin actuar.

### 1.3 Cómo se escribe una receta

Formato de una línea, el mismo para todas:

`Forma medidas · puntería · elemento · efectos · costo · preparación · enfriamiento`

Ejemplo: `Cono 3 m 120° · recta · físico · daño 90 % + Sangrado · 15 vigor · 0 s · 8 s`

---

## 2. Las 40 habilidades

**Actualización 2026-11-22 (autor): las cinco de cada clase se desbloquean solas en los niveles 1, 4, 8, 12 y 15** (la quinta con el ascenso a E). Los niveles «Nv» de las tablas de abajo (1, 5, 10, 18, 26) son del calendario viejo: mandan los nuevos; el orden de las cinco no cambia. Las tablas del Tirador y el Hechicero (§2.5 y §2.6) están además superadas por `DECISIONES.md` y `Core/Skills.cs`. Todas caben a la vez en la barra (5 ranuras más el ataque básico). Detalle de las dos clases nuevas (Caballero y Ladrón): `borradores/habilidades_faltantes.md`. **Actualización 2026-11-28 (autor)**: en el Hechicero, **Barrera de Mago** reemplaza a Onda de Maná (nivel 4); en el Sanador, **Barrera Protectora** reemplaza a Manto Sereno (nivel 8) y la limpieza pasa a Círculo de Alivio (§2.6 y §2.8).

(Texto anterior: se desbloqueaban en los niveles 1, 5, 10, 18 y 26, las dos primeras en F y las tres últimas en E.)

Abreviaturas de estadísticas: FUE, DES, INT, SAB, CON, CAR, SUE.
En la columna Animación, **M** = clip del moveset básico que ya existe para el combate (básico, pesado cargado, esquive, parry, bloqueo); **N** = clip nuevo.

### 2.1 Guerrero — el que rompe la línea

- **Rol en el grupo**: daño cuerpo a cuerpo sostenido contra varios enemigos; abre manadas y castiga con Sangrado.
- **Recurso**: vigor (el mismo que usa para esquivar: cada habilidad es vigor que no tendrá para defenderse).
- **Escala con**: FUE con armas pesadas, DES con ligeras (como dice la tabla de estadísticas).
- **Sin Sangrado** (decidido el 2026-11-17): el Guerrero base es un guerrero simple; el Sangrado queda para evoluciones, vías (Samurái, Berserker) y el Asesino. Las recetas de abajo ya no lo llevan.
- **Deja para las vías**: nada de furia ni de "más daño con poca vida" (Berserker), nada de técnica de parry o desenvaine (Espadachín, Samurái), nada de espectáculo de arena (Gladiador).

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Tajo Ancho** | Cono 3 m 120° · recta · físico · daño 90 % · 15 vigor · 0 s · 8 s | Barrido frontal que golpea a todo lo que alcanza. Es el "tajo básico" del Guerrero: limpia goblins y lobos en grupo | FUE/DES | M: básico horizontal, acelerado |
| 5 | **Embestida de Hombro** | Golpe · recta · físico · desplazamiento propio 6 m + daño 80 % + empujar · 15 vigor · 0 s · 10 s | Cierra distancia y aparta al enemigo de un compañero caído o de un lanzador | FUE | N: embestida de hombro |
| 10 | **Aliento de Guerra** | Propio · físico · Fortaleza + Celeridad · 15 vigor · 0 s · 14 s | Ventana de presión: más daño y más velocidad durante 8 s. Solo para sí (los bonos de grupo son del Heraldo y el Bardo) | CON (duración) | N: alzar el arma |
| 18 | **Golpe Quebrantador** | Golpe · recta · físico · daño 260 % · 25 vigor · 0,6 s · 12 s | Golpe vertical lento y enorme; el castigo cuando un jefe queda abierto tras un parry | FUE | M: pesado cargado |
| 26 | **Remolino de Acero** | Área 3 m alrededor · físico · daño 2 × 70 % · 40 vigor · 0,3 s · 20 s | Dos giros que golpean todo alrededor; salida de un rodeo y daño de manada | FUE/DES | M: básico horizontal ×2 (la cámara **no** gira; solo el efecto) |

### 2.2 Caballero — el muro

- **Rol en el grupo**: tanque. Atrae a los enemigos, aguanta con el escudo y los derriba o aturde para dar tiempo.
- **Recurso**: vigor (compite con el bloqueo, que también lo gasta).
- **Escala con**: FUE (daño), CON (duraciones defensivas).
- **Deja para las vías**: Guardia al grupo (Templario), proteger o interceptar por un aliado (Guardia real), luz y oscuridad (Paladín, Caballero oscuro). El Caballero base se protege a sí mismo y atrae; no protege a otros directamente.

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Golpe de Broquel** | Golpe · recta · físico · daño 70 % + Aturdimiento 1 s + empujar · 10 vigor · 0 s · 8 s | Golpe con el escudo que interrumpe al enemigo que va a atacar | FUE | N: golpe de escudo |
| 5 | **Desafío** | Área 8 m alrededor · provocar · 10 vigor · 0 s · 12 s | Todos los enemigos cercanos lo atacan a él durante 5 s. La herramienta central del tanque | CON (duración) | N: golpear el escudo con el arma |
| 10 | **Postura Férrea** | Propio · Guardia + Bendición · 10 vigor · 0 s · 16 s | 8 s de menos daño y menos estados; se usa cuando llega el golpe fuerte del jefe | CON | M: bloqueo (escudo plantado) |
| 18 | **Carga de Escudo** | Golpe · recta · físico · desplazamiento 10 m + daño 100 % + empujar + Aturdimiento 0,5 s · 20 vigor · 0 s · 14 s | Llega al enemigo que persigue al Sanador y lo saca de encima | FUE | M: bloqueo sostenido mientras la cámara avanza |
| 26 | **Contragolpe de Escudo** | Golpe · físico · condición: al recibir golpe en 0,8 s → daño 250 % + Aturdimiento 1,5 s · 15 vigor · 0 s · 10 s | Alza el escudo; si lo golpean a tiempo, devuelve el golpe y aturde. Premia leer al jefe | FUE | M: bloqueo → N: golpe de escudo |

### 2.3 Luchador — el que interrumpe

- **Rol en el grupo**: hostigador cuerpo a cuerpo. Se mete, corta las acciones de los enemigos (lanzadores, cargas) y sale. Aguanta esquivando, no bloqueando.
- **Recurso**: ki. Empieza en 0 y se gana pegando y haciendo parry, así que sus habilidades fuertes llegan a mitad de pelea: es su ritmo propio.
- **Escala con**: DES (o FUE con guanteletes pesados).
- **Deja para las vías**: curarse o lanzar ki a distancia (Monje, Puño espiritual), sistema de combos de boxeo (Pugilista), transformación (Luchador bestial).

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Ráfaga de Nudillos** | Golpe · físico · daño 3 × 40 % · 0 ki · 0 s · 4 s | Tres golpes rápidos sin costo; la forma de cargar ki al empezar | DES | M: básico ×3, acelerado |
| 5 | **Paso Fugaz** | Línea 5 m · físico · desplazamiento con invulnerabilidad + daño 80 % a quien atraviesa · 15 ki · 0 s · 8 s | Esquive ofensivo: atraviesa al enemigo y queda a su espalda | DES | M: esquive |
| 10 | **Palma Rompeolas** | Golpe · físico · daño 150 % + Aturdimiento 1 s + empujar · 25 ki · 0 s · 12 s | Corta el hechizo de un chamán goblin o la carga de un lobo | DES/FUE | N: palma abierta |
| 18 | **Barrido Bajo** | Área 3 m alrededor · físico · daño 90 % + Aturdimiento 1 s · 30 ki · 0,2 s · 16 s | Patada circular que derriba a todos los que lo rodean | DES | N: patada barrida |
| 26 | **Senda del Puño** | Línea 10 m · físico · desplazamiento + daño 200 % + Aturdimiento 1 s · 60 ki · 0,3 s · 24 s | Cruza una fila de enemigos aturdiéndolos; el remate de una pelea larga | DES/FUE | M: esquive + N: palma |

### 2.4 Ladrón — el que elige a quién

- **Rol en el grupo**: daño explosivo a un objetivo (el arquero, el chamán, el jefe herido). Se quita la atención de encima con el sigilo, así que no depende del tanque.
- **Recurso**: vigor.
- **Escala con**: DES.
- **Deja para las vías**: ejecuciones (Asesino), duelos de parry (Duelista), venenos (Envenenador), silencio e infiltración (Infiltrador). Las utilidades de mazmorra (trampas, cofres) quedan como posible pasiva futura, cuando exista ese sistema.

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Puñalada Doble** | Golpe · físico · daño 2 × 60 % · condición por la espalda: +60 % · 10 vigor · 0 s · 5 s | Dos puñaladas; mejores por la espalda. Enseña desde el nivel 1 a buscar posición | DES | M: básico ×2 |
| 5 | **Daga Arrojadiza** | Proyectil 18 m · recta · físico · daño 110 % · 10 vigor · 0 s · 6 s | Remata al que huye o golpea al lanzador que está fuera de alcance | DES | N: lanzar (mano) |
| 10 | **Velo de Humo** | Propio · sigilo 4 s + Celeridad + desplazamiento 4 m atrás · 10 vigor · 0 s · 12 s | Desaparece y se reposiciona; los enemigos lo pierden y vuelven al tanque | DES (duración) | N: lanzar (al suelo) + M: esquive atrás |
| 18 | **Salto Ventajoso** | Golpe · marcado 10 m · físico · desplazamiento a la espalda del objetivo + daño 120 % · 20 vigor · 0 s · 14 s | Aparece detrás del objetivo marcado; prepara la Emboscada | DES | M: esquive + M: básico |
| 26 | **Emboscada** | Golpe · físico · daño 200 % · condición desde sigilo o por la espalda: +150 % · 25 vigor · 0,4 s · 16 s | Su golpe más fuerte: el que termina al objetivo prioritario | DES | M: pesado cargado (estocada) |

### 2.5 Tirador — daño desde lejos

- **Rol en el grupo**: daño sostenido a distancia y control de posición con empujes. Mantiene a raya lo que se acerca a la retaguardia.
- **Recurso**: vigor.
- **Escala con**: DES.
- **Cambios del 2026-11-17 (la tabla de abajo es la propuesta vieja)**: Disparo Tenso y Flecha de Impacto salieron, porque atravesar y empujar lo hará la munición. En su lugar: **Ráfaga** (nv 1: dispara sola 3 flechas de 60 %, una cada 0,25 s; 20 vigor; 12 s) y **Abanico de Flechas** (nv 5: 3 flechas de 50 % en 40°, como escopeta, varias pueden dar al mismo enemigo; 20 vigor; 0,3 s; 10 s; crecerá a 4-7 flechas y 55-70 % con el nivel de la habilidad). Repliegue pasa a 120 %. El 100 % es una flecha tensada normal. El arco se tensa con clic derecho y suelta con el izquierdo. Pasivas construidas: Distancia Justa, Mano Rápida (solo sobrecarga), Carcaj Ligero (velocidad de ataque), Paso Firme, Pie Atento; Disparo Disuasorio salió. Detalle y motivos en `DECISIONES.md`.
- **Deja para las vías**: trampas y saltos largos (Trampero), disparo extremo cargado e inmóvil (Francotirador), mascota (Domador), magia natural (Tirador mágico). Todo el Tirador base es físico.

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Disparo Tenso** | Línea 35 m · recta · físico · daño 130 % (atraviesa) · 10 vigor · 1,0 s · 6 s | Flecha tensada que atraviesa a todos en fila; premia alinear enemigos en pasillos | DES | M: pesado cargado (tensar) |
| 5 | **Flecha de Impacto** | Proyectil 25 m · recta · físico · daño 100 % + empujar · 10 vigor · 0 s · 8 s | Aparta al enemigo que llega al Sanador; lo tira de cornisas | DES | M: básico |
| 10 | **Par de Saetas** | Proyectil 25 m × 2 · marcado · físico · daño 2 × 80 % · 15 vigor · 0,3 s · 8 s | Dos flechas que siguen al objetivo marcado; daño seguro contra objetivos que esquivan | DES | M: básico ×2, rápido |
| 18 | **Repliegue** | Proyectil 25 m · recta · físico · desplazamiento 6 m atrás + daño 100 % · 15 vigor · 0 s · 12 s | Salto corto hacia atrás disparando; recupera distancia | DES | M: esquive atrás + M: básico |
| 26 | **Aguacero de Plumas** | Área 5 m · suelo 30 m · físico · daño 3 × 50 % durante 2 s · 30 vigor · 0,8 s · 20 s | Lluvia de flechas sobre un punto; castiga a la manada que se agrupa sobre el tanque | DES | N: tiro parabólico (arco hacia arriba) |

### 2.6 Hechicero — área y control elemental

- **Rol en el grupo**: daño mágico en área y control (ralentizar, interrumpir). Fuerte pero frágil y lento de preparar.
- **Recurso**: maná.
- **Escala con**: INT.
- **Deja para las vías**: dominio de elementos y reacciones complejas (Elemental; la base solo tiene una reacción, como pasiva opcional), escudos y teletransporte (Arcano), ilusiones y miedo (Ilusionista), bonos de grupo (Bardo).

**Cambio del 2026-11-28 (lo construido manda en `Core/Skills.cs`)**: las cinco de hoy son Dardos Mágicos, **Barrera de Mago**, Chispa del Foco, Orbe Arcano y Rayo de Maná. Barrera de Mago (nivel 4) reemplaza a Onda de Maná: `Propio · maná · barrera del 30 % del maná máximo durante 20 s · 25 maná · 0 s · 30 s`. La barrera absorbe todo el daño que entra hasta romperse o vencer. Costo y enfriamiento los puso la sesión, a confirmar.

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Dardo Ígneo** | Proyectil 25 m · recta · fuego · daño 110 % + Quemadura · 10 maná · 0,4 s · 3 s | Su ataque de todos los días; deja quemando | INT | M: lanzar |
| 5 | **Abanico de Escarcha** | Cono 6 m · hielo · daño 80 % + Congelación · 20 maná · 0,3 s · 10 s | Frena a los que llegan en grupo; da aire al tanque | INT | N: barrer (mano en arco) |
| 10 | **Rama de Relámpago** | Proyectil 20 m · recta · rayo · daño 120 % + Electrocución · 20 maná · 0,5 s · 8 s | Interrumpe a distancia y salta a un segundo enemigo | INT | M: lanzar |
| 18 | **Orbe Estallante** | Área 4 m · suelo 25 m · fuego · daño 150 % + Quemadura · 35 maná · 1,5 s · 16 s | Explosión preparada sobre la manada que el tanque juntó | INT | N: alzar el foco → M: lanzar |
| 26 | **Lanza de Hielo** | Línea 30 m · recta · hielo · daño 240 % + Congelación · 45 maná · 1,8 s · 20 s | El hechizo pesado: atraviesa y congela; abre la reacción "congelado + fuego" | INT | N: alzar el foco (sostenido) → M: lanzar |

### 2.7 Brujo — el que desgasta

- **Rol en el grupo**: debilitar al enemigo fuerte (Maldición: pega menos y se cura menos) y daño en el tiempo. Se mantiene solo drenando vida, así que alivia al Sanador.
- **Recurso**: maná, y vida en una habilidad.
- **Escala con**: INT (daño), CON (lo que puede pagar con vida).
- **Deja para las vías**: invocaciones y criaturas (Invocador), no-muertos y Miedo (Nigromante), maldiciones que se acumulan (Maldecidor), posesión (Poseído). La base aplica **una** Maldición, que no se acumula.

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Saeta Umbría** | Proyectil 22 m · marcado · oscuridad · daño 90 % · 10 maná · 0,4 s · 2 s | Proyectil que persigue al marcado; su ataque constante | INT | M: lanzar |
| 5 | **Marca del Ocaso** | Proyectil 22 m · marcado · oscuridad · daño 40 % + Maldición · 15 maná · 0 s · 10 s | Maldice al jefe o al más peligroso; todo el grupo recibe menos daño de él | INT | M: lanzar (mano abierta, sin proyectil visible) |
| 10 | **Sorbo Vital** | Proyectil 15 m · marcado · oscuridad · daño 140 % + curación propia 100 % · 25 maná · 0,8 s · 12 s | Roba vida al enemigo; el Brujo se cura sin gastar al Sanador | INT | N: aferrar (la mano se cierra y tira) |
| 18 | **Charco de Penumbra** | Área 4 m · suelo 20 m · oscuridad · daño 120 % repartido en 6 s · 30 maná · 0,6 s · 18 s | Zona que castiga quedarse quieto; obliga a la manada a moverse o sufrir | INT | N: plantar (mano al suelo) |
| 26 | **Precio de Sangre** | Proyectil 25 m · recta · oscuridad · daño 280 % + Maldición · 15 % de vida + 10 maná · 0,8 s · 18 s | Paga con su vida un golpe enorme que además maldice | INT | N: alzar el foco → M: lanzar |

### 2.8 Sanador — el que sostiene

- **Rol en el grupo**: curación directa y cura de estados. Tiene un ataque de luz para no quedar inútil si va solo o en pareja.
- **Recurso**: maná.
- **Escala con**: SAB (curación y daño de luz); CAR agranda el radio de su área de curación (encaja con "alcance de bonos al grupo").
- **Deja para las vías**: Regeneración y curación en el tiempo (Clérigo), bonos de daño o velocidad (Heraldo), curar haciendo daño (Inquisidor), recibir el daño de otros y escudos (Mártir). El Sanador base cura **lo que ya pasó**; no previene ni absorbe. (Cambiado el 2026-11-28: la Barrera Protectora absorbe; los escudos mayores y recibir el daño de otros siguen siendo del Mártir.)

| Nv | Habilidad | Receta | Qué hace / para qué sirve en grupo | Potencia | Animación |
|---|---|---|---|---|---|
| 1 | **Toque de Alivio** | Aliado 15 m · marcado · luz · curación 160 % · 15 maná · 0,8 s · 2 s | Su curación de siempre, a un aliado marcado | SAB | M\*: lanzar (mano izquierda) |
| 5 | **Chispa de Alba** | Proyectil 20 m · recta · luz · daño 130 % · 10 maná · 0,5 s · 4 s | Ataque a distancia para cuando no hay a quien curar | SAB | M\*: lanzar |
| 8 | **Barrera Protectora** (2026-11-28, reemplaza a Manto Sereno) | Aliado 15 m · marcado · luz · barrera del 80 % del poder de curación durante 15 s · 20 maná · 0,6 s · 20 s | Pone sobre un aliado (o sobre sí mismo) una barrera que absorbe todo el daño hasta romperse o vencer. Costo y enfriamiento los puso la sesión, a confirmar | SAB | M\*: lanzar (mano abierta) |
| 18 | **Círculo de Alivio** | Área 5 m · suelo 20 m · luz · curación 150 % + limpiar (desde el 2026-11-28) a todos los aliados dentro · 35 maná · 1,2 s · 14 s | Curación de grupo preparada; hay que juntarse para recibirla | SAB, CAR (radio) | N\*: plantar |
| 26 | **Socorro Inmediato** | Aliado 20 m · marcado · luz · curación 280 % + limpiar · 30 maná · 0 s · 40 s | El botón de emergencia: cura grande sin preparación | SAB | N\*: alzar el foco |

\* El Sanador lleva maza en la mano derecha (su moveset básico) y un foco en la izquierda; sus habilidades usan los clips de mano izquierda que comparte con Hechicero y Brujo.

---

## 3. Animaciones

### 3.1 Supuesto
Cada familia de arma ya necesita su **moveset** para el combate básico: cadena de básicos, pesado cargado, esquive, parry y, si hay escudo, bloqueo. Son 7 familias: dos manos, espada y escudo, puños, dagas, arco, mano de lanzar con foco (Hechicero y Brujo) y maza (Sanador, que toma prestada la mano de lanzar). Ese costo existe con o sin habilidades y no se cuenta aquí.

Lo que se cuenta son los **clips nuevos** que piden las habilidades.

### 3.2 Por clase

| Clase | Clips distintos que usan sus 5 habilidades | De ellos, nuevos | Nuevos propios | Nuevos compartidos |
|---|---|---|---|---|
| Guerrero | 4: básico horizontal, pesado, embestida de hombro, alzar el arma | 2 | embestida de hombro, alzar el arma | — |
| Caballero | 3: bloqueo, golpe de escudo, golpear el escudo | 2 | golpe de escudo, golpear el escudo | — |
| Luchador | 4: básico, esquive, palma, patada barrida | 2 | palma, patada barrida | — |
| Ladrón | 4: básico, esquive, pesado, lanzar | 1 | lanzar (mano) | — |
| Tirador | 4: básico, pesado, esquive, tiro parabólico | 1 | tiro parabólico | — |
| Hechicero | 3: lanzar, barrer, alzar el foco | 2 | — | barrer, alzar |
| Brujo | 4: lanzar, aferrar, plantar, alzar el foco | 3 | aferrar | plantar, alzar |
| Sanador | 3: lanzar, plantar, alzar el foco | 2 | — | plantar, alzar |

**Total del juego: 12 clips nuevos** (9 propios + 3 de mano de lanzar compartidos por los tres lanzadores: barrer, alzar el foco, plantar). Ninguna clase usa más de 4 clips en total para sus 5 habilidades.

### 3.3 Efectos visuales
El otro recurso escaso. Propuesta: un catálogo de **8 efectos base** que se tiñen por elemento y se escalan por la receta: estela de arma, proyectil, impacto, círculo en el suelo, abanico (cono), haz (línea), aura propia (bonos), humo (sigilo). Más un indicador sobre el objetivo por estado, que ya hace falta para los íconos. Una receta nueva de un jugador no pide arte: elige forma y elemento y el catálogo la dibuja.

---

## 4. Pasivas a elegir

### 4.1 Qué hace cada sistema (para que no se pisen)

| | **Estadísticas** (7, a mano) | **Pasivas** (de clase, con puntos) |
|---|---|---|
| Responden a | **Cuánto**: cuánto pega, cuánta vida, cuánto maná, cuánta suerte | **Cómo**: en qué condiciones rinde, qué reglas cambian |
| Alcance | Generales, iguales para todas las clases | Solo las herramientas de su clase |
| Ejemplos | FUE sube la potencia con armas pesadas; CON sube vida y vigor | "+20 % daño por la espalda", "el bloqueo no te deja aturdir" |
| Reasignar | Templo, pagando (ya decidido) | Instructor del gremio, más barato (ver §4.6) |

Reglas de diseño que mantienen la frontera:
1. **Ninguna pasiva da puntos de estadística** ni un % plano de vida, maná, vigor o daño general. Siempre es condicional o sobre una pieza de la clase (un estado, una habilidad, el bloqueo, el esquive).
2. **Ninguna estadística nombra una habilidad.** Las estadísticas son la materia prima; las pasivas deciden en qué se nota.
3. Lo que existe en los dos (el crítico) se reparte: SUE da poco crítico para todos (+0,1 % por punto); las pasivas dan crítico condicionado. **Tope de probabilidad de crítico: 40 %.**

### 4.2 Puntos de estadística (supuesto para los ejemplos)
DISENO.md no fija cuántos son. Supuesto provisional: cada estadística empieza en **5** y se ganan **3 puntos por nivel** desde el nivel 2. Al nivel 30: **87 puntos a repartir** (más los 35 iniciales).

### 4.3 Puntos de pasiva

- **1 punto por nivel** desde el nivel 2 (29 puntos al nivel 30) **+ 1** por superar la misión de ascenso a E. **Total al nivel 30: 30 puntos.**
- **Pasivas numéricas**: 5 rangos. Cada rango cuesta más que el anterior: 1, 1, 2, 2, 3. **Costo acumulado: 1 / 2 / 4 / 6 / 9.**
- **Pasivas de regla**: un solo rango, cuestan **5**. Se pueden aprender varias, pero **solo una regla está activa a la vez**; se cambia gratis fuera de la mazmorra.
- Cada clase tiene **6 numéricas y 2 reglas**: comprar todo cuesta 6 × 9 + 2 × 5 = **64 puntos**. Con 30 se cubre **menos de la mitad (47 %)**.
- Cuenta que obliga a elegir: con 30 puntos se pueden llevar al máximo **tres** pasivas numéricas (27) y queda 3; o **dos** al máximo + una regla + una a rango 4 + una a rango 1 (9 + 9 + 5 + 6 + 1 = 30). Nunca más de tres al máximo.
- Los rangos bajos son baratos a propósito: tocar una pasiva a rango 1 o 2 es fácil; la especialización profunda es lo caro.
- **Pasivas y vías (2026-11-22)**: al elegir vía y especialización las pasivas base **se transforman** (conservan rango, cambian de forma), con una variante útil en cada camino; reajuste gratis aparte. Detalle en `DECISIONES.md`.
- **Después del 30**: se sigue ganando 1 por nivel; las vías traen sus propias pasivas y los topes pueden subir a 7 rangos. Queda para el diseño de vías.

### 4.4 Pasivas por clase

En cada tabla, los valores van del rango 1 al 5. **(R)** = regla.

#### Guerrero — 4 direcciones: Filo (críticos), Peso (golpe), Ímpetu (agilidad), Hierro (aguante)

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Filo | **Ojo para la Grieta** | +2 / 4 / 6 / 8 / 10 % prob. de crítico cuerpo a cuerpo | Herida Abierta, SUE |
| Filo | **Herida Abierta** (R) | Tus críticos aplican Sangrado; si el objetivo ya sangraba, se renueva y hace +50 % | Ojo para la Grieta, Tajo Ancho, Remolino |
| Peso | **Brazo de Yunque** | +5 / 10 / 15 / 20 / 25 % daño de pesados cargados y Golpe Quebrantador | Encadenado Feroz, FUE |
| Peso | **Encadenado Feroz** | Cada pesado encadenado sin esquivar da +4 / 8 / 12 / 16 / 20 % al siguiente (hasta 3) | Brazo de Yunque, Piel Curtida |
| Ímpetu | **Pies Ligeros** | −6 / 12 / 18 / 24 / 30 % vigor del esquive y de la Embestida | Ritmo de Batalla, DES |
| Ímpetu | **Ritmo de Batalla** | Cada básico que acierta resta 0,2 / 0,3 / 0,4 / 0,5 / 0,6 s a los enfriamientos | Pies Ligeros, Tajo Ancho |
| Hierro | **Piel Curtida** | −2 / 4 / 6 / 8 / 10 % daño recibido mientras ejecutas un ataque o habilidad | Encadenado Feroz, Segundo Aliento |
| Hierro | **Segundo Aliento** (R) | Al bajar de 30 % de vida recuperas 25 % de vida y 50 de vigor, una vez cada 120 s. A cambio, la curación que te dan otros es −15 % | Piel Curtida, CON |

#### Caballero — 3 direcciones: Baluarte (bloqueo), Contienda (amenaza), Represalia (contraataque)

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Baluarte | **Brazo de Muralla** | −6 / 12 / 18 / 24 / 30 % vigor por golpe bloqueado | Escudo Hondo, Inamovible |
| Baluarte | **Escudo Hondo** | El bloqueo absorbe +3 / 6 / 9 / 12 / 15 puntos más (base 80 %, máx. 95 %) | Brazo de Muralla, Postura Férrea |
| Baluarte | **Inamovible** (R) | Mientras bloqueas no te empujan ni te aturden. A cambio, tu esquive es un paso corto de 2 m sin invulnerabilidad | Brazo de Muralla, Escudo Hondo |
| Contienda | **Voz de Mando** | Desafío dura +1 / 2 / 3 / 4 / 5 s y su radio crece +0,5 m por rango | Ancla de Odio, CON |
| Contienda | **Ancla de Odio** | Tus golpes generan +20 / 40 / 60 / 80 / 100 % de amenaza | Voz de Mando |
| Contienda | **Hábito de Hierro** (R) | La armadura pesada no te reduce la velocidad de movimiento. A cambio, el esquive cuesta +25 % vigor | Voz de Mando, Escudo Hondo |
| Represalia | **Filo tras el Escudo** | Tras bloquear un golpe, tu siguiente básico hace +10 / 20 / 30 / 40 / 50 % (5 s) | Ventana Larga, FUE |
| Represalia | **Ventana Larga** | Contragolpe de Escudo: ventana +0,1 s por rango y +10 / 20 / 30 / 40 / 50 % daño | Filo tras el Escudo |

#### Luchador — 3 direcciones: Flujo (ki), Golpe (daño), Esquiva

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Flujo | **Respiración Honda** | +10 / 20 / 30 / 40 / 50 % ki ganado | Ki Latente, Antebrazos |
| Flujo | **Ki Latente** (R) | El ki no se pierde fuera de combate y empiezas cada sala con 30. A cambio, tu ki máximo baja a 80 | Respiración Honda, Remate |
| Flujo | **Antebrazos** | Parry exitoso: +5 / 10 / 15 / 20 / 25 ki extra | Respiración Honda |
| Golpe | **Nudillos de Piedra** | +4 / 8 / 12 / 16 / 20 % daño de básicos | Cuenta de Golpes, FUE |
| Golpe | **Cuenta de Golpes** (R) | Cada 6.º golpe seguido sin recibir daño aturde 0,6 s (una vez cada 6 s por objetivo); recibir daño reinicia la cuenta | Nudillos de Piedra, Desliz |
| Golpe | **Remate** | +5 / 10 / 15 / 20 / 25 % daño de habilidades contra objetivos aturdidos | Palma, Barrido, Cuenta de Golpes |
| Esquiva | **Desliz** | Invulnerabilidad del esquive +20 / 40 / 60 / 80 / 100 ms | Contrapaso, DES |
| Esquiva | **Contrapaso** | Esquivar un golpe en sus últimos 0,2 s da +5 / 8 / 11 / 14 / 17 ki | Desliz, Paso Fugaz |

#### Ladrón — 3 direcciones: Sombra (sigilo), Filo (críticos), Evasión

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Sombra | **Pasos Mudos** | Sigilo dura +0,6 / 1,2 / 1,8 / 2,4 / 3 s | Desaparecer, Emboscada |
| Sombra | **Desaparecer** (R) | Matar a un enemigo te da 1,5 s de sigilo (una vez cada 8 s). A cambio, Velo de Humo tiene +6 s de enfriamiento | Pasos Mudos, Ventaja |
| Filo | **Ventaja** | +8 / 16 / 24 / 32 / 40 % daño por la espalda | Puñalada Doble, Salto Ventajoso |
| Filo | **Pulso Frío** | +10 / 20 / 30 / 40 / 50 % daño crítico | Punto Vital, SUE |
| Filo | **Punto Vital** | +2 / 4 / 6 / 8 / 10 % prob. de crítico contra quien no te tiene como blanco | Pulso Frío, Velo de Humo |
| Evasión | **Reflejos** | Tras esquivar, Celeridad durante 1 / 1,5 / 2 / 2,5 / 3 s | Sin Peso |
| Evasión | **Mano Suelta** | −10 / 20 / 30 / 40 / 50 % enfriamiento de Daga Arrojadiza | Pulso Frío, DES |
| Evasión | **Sin Peso** (R) | Sin armadura media ni pesada, el esquive cuesta −40 % vigor y recorre +1 m. Con armadura media o pesada no puedes entrar en sigilo | Reflejos, Mano Suelta |

#### Tirador — 3 direcciones: Precisión, Cadencia, Posición

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Precisión | **Punto Débil** | +10 / 20 / 30 / 40 / 50 % daño en zonas débiles (cabeza, núcleo) | Distancia Justa |
| Precisión | **Distancia Justa** | +3 / 6 / 9 / 12 / 15 % daño a más de 15 m | Punto Débil, Disparo Tenso |
| Precisión | **Disparo Disuasorio** (R) | Tu primer impacto contra un enemigo que ataca a un aliado lo interrumpe (una vez cada 8 s). A cambio, −10 % daño contra quien te ataca a ti | Flecha de Impacto |
| Cadencia | **Mano Rápida** | Pesado y Disparo Tenso cargan 8 / 16 / 24 / 32 / 40 % más rápido | Carcaj Ligero, DES |
| Cadencia | **Carcaj Ligero** | −6 / 12 / 18 / 24 / 30 % vigor de habilidades | Mano Rápida |
| Posición | **Paso Firme** | Mientras tensas te mueves +10 / 20 / 30 / 40 / 50 % más rápido (base: a la mitad) | Tirador Móvil |
| Posición | **Pie Atento** | Tras Repliegue o un esquive, el siguiente disparo hace +10 / 20 / 30 / 40 / 50 % | Repliegue, Tirador Móvil |
| Posición | **Tirador Móvil** (R) | Puedes disparar el básico durante la segunda mitad del esquive. A cambio, los pesados hacen −15 % | Paso Firme, Pie Atento |

**Tirador, lo construido (2026-11-23; la tabla de arriba es la propuesta vieja, los números de las 8 mandan en `DECISIONES.md` y `Core/Passives.cs`)**: ocho numéricas de cinco rangos y ninguna de regla. Precisión: Distancia Justa (+3 a +15 % daño a más de 15 m) y **Vuelo Veloz** (+6 a +30 % velocidad de flechas y virotes). Cadencia: Mano Rápida (+8 a +40 % velocidad de la sobretensión), Carcaj Ligero (+3 a +15 % velocidad de ataque con arco o ballesta) y **Tanda Corta** (−5 a −25 % enfriamiento de habilidades que sueltan varias flechas). Posición: Paso Firme (+10 a +50 % velocidad al tensar), Pie Atento (+10 a +50 % daño de la siguiente flecha tras un paso o desplazamiento) y **Salto Largo** (+0,3 a +1,5 m al paso rápido y a los desplazamientos de habilidad). Punto Débil, Disparo Disuasorio y Tirador Móvil quedan fuera de la base (críticos y zonas débiles, para las vías). Las builds de ejemplo de abajo son de la propuesta vieja: la del Hostigador hoy sería Paso Firme 5 (9), Pie Atento 5 (9), Salto Largo 4 (6), Vuelo Veloz 3 (4), Carcaj Ligero 2 (2).

#### Hechicero — 3 direcciones: Ruina (fuego, daño), Dominio (control), Flujo (preparación y maná)

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Ruina | **Brasas** | +4 / 8 / 12 / 16 / 20 % daño de fuego | Llama Tenaz, Choque Térmico |
| Ruina | **Llama Tenaz** | Quemadura dura +20 / 40 / 60 / 80 / 100 % | Brasas, Dardo Ígneo |
| Ruina | **Choque Térmico** (R) | El fuego sobre un objetivo Congelado consume la Congelación y hace +80 % | Lanza de Hielo → Orbe Estallante |
| Dominio | **Escarcha Profunda** | Congelación ralentiza +5 / 10 / 15 / 20 / 25 puntos más | Abanico, Lanza de Hielo |
| Dominio | **Arco Voltaico** | Electrocución salta a 1 / 1 / 2 / 2 / 3 enemigos más, con 30 / 35 / 40 / 45 / 50 % del daño | Economía Arcana |
| Flujo | **Lengua Ágil** | −6 / 12 / 18 / 24 / 30 % tiempo de preparación | Canal Abierto |
| Flujo | **Economía Arcana** | Cada hechizo que alcanza 2 o más enemigos devuelve 2 / 4 / 6 / 8 / 10 maná | Arco Voltaico, Orbe |
| Flujo | **Canal Abierto** (R) | Te mueves a velocidad normal mientras preparas. A cambio, todo cuesta +20 % maná | Lengua Ágil, Economía Arcana |

#### Brujo — 3 direcciones: Desgaste (zonas), Sangre (vida como recurso), Ocaso (Maldición)

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Desgaste | **Sombra Persistente** | Charco de Penumbra dura +15 / 30 / 45 / 60 / 75 % | Ceniza Fría, Contagio |
| Desgaste | **Ceniza Fría** | +4 / 8 / 12 / 16 / 20 % daño de oscuridad contra malditos | Marca del Ocaso, Ocaso Largo |
| Sangre | **Sed** | Curación de Sorbo Vital +10 / 20 / 30 / 40 / 50 % | Carne como Moneda, Deuda Carmesí |
| Sangre | **Carne como Moneda** | Habilidades pagadas con vida hacen +6 / 12 / 18 / 24 / 30 % | Deuda Carmesí, CON |
| Sangre | **Deuda Carmesí** (R) | Si no te alcanza el maná, la habilidad se paga con vida (1 % por cada 2 de maná). A cambio, tu maná máximo es −30 % | Sed, Carne como Moneda |
| Ocaso | **Maldición Honda** | La Maldición quita +2 / 4 / 6 / 8 / 10 puntos más de daño y de curación al objetivo | Ocaso Largo |
| Ocaso | **Ocaso Largo** | Maldición dura +1 / 2 / 3 / 4 / 5 s | Maldición Honda, Ceniza Fría |
| Ocaso | **Contagio** (R) | Al morir un enemigo maldito, la Maldición pasa al más cercano a 8 m con su duración restante. A cambio, Marca del Ocaso tiene +4 s de enfriamiento | Sombra Persistente, Ceniza Fría |

#### Sanador — 3 direcciones: Alivio (curar), Amparo (estados), Autosuficiencia

| Dirección | Pasiva | Efecto por rango | Combina con |
|---|---|---|---|
| Alivio | **Manos Tibias** | +4 / 8 / 12 / 16 / 20 % curación | Triaje |
| Alivio | **Palabra Breve** | −6 / 12 / 18 / 24 / 30 % preparación de curaciones | Manos Tibias |
| Alivio | **Triaje** (R) | Curar a un aliado bajo 35 % de vida cura +40 %; sobre 80 %, −30 %. Cambia el ritmo: esperar el momento justo | Manos Tibias, Socorro Inmediato |
| Amparo | **Amparo Largo** | Bendición dura +2 / 4 / 6 / 8 / 10 s (sin efecto desde el 2026-11-28: ninguna habilidad del Sanador da Bendición; pendiente del autor) | Mano Limpia |
| Amparo | **Mano Limpia** | Manto Sereno −1 s de enfriamiento por rango; Socorro Inmediato −2 s por rango (desde el 2026-11-28, sin Manto Sereno: −1 a −5 s a las que limpian, Círculo de Alivio y Socorro Inmediato) | Amparo Largo |
| Amparo | **Mano Firme** (R) | Las preparaciones no se interrumpen al recibir golpes y te mueves al 70 % mientras preparas. A cambio, preparación +25 % | Palabra Breve, Círculo de Alivio |
| Autosuficiencia | **Fuente Serena** | −5 / 10 / 15 / 20 / 25 % maná de curaciones | Manos Tibias |
| Autosuficiencia | **Luz Severa** | +6 / 12 / 18 / 24 / 30 % daño de luz | Fuente Serena, Chispa de Alba |

### 4.5 Builds de ejemplo al nivel 30

Puntos de pasiva: 30. Puntos de estadística: 87 sobre la base de 5 en cada una. Rango entre paréntesis; reglas sin rango.

| Clase | Build | Pasivas (30 puntos) | Estadísticas (+87) | Cómo se juega |
|---|---|---|---|---|
| Guerrero | **Carnicero** (críticos) | Ojo 5 (9), Ritmo 5 (9), Herida Abierta (5), Pies 3 (4), Piel 2 (2), Brazo 1 (1) | DES 35, FUE 20, CON 17, SUE 15 | Arma ligera, básicos rápidos, todo sangra, habilidades seguidas |
| Guerrero | **Martillo** (golpe) | Brazo 5 (9), Encadenado 5 (9), Segundo Aliento (5), Piel 3 (4), Pies 2 (2), Ojo 1 (1) | FUE 45, CON 30, DES 7, SUE 5 | Arma pesada, pesados encadenados, aguanta el intercambio |
| Guerrero | **Muro que pega** (aguante) | Piel 5 (9), Pies 4 (6), Ritmo 4 (6), Segundo Aliento (5), Brazo 2 (2), Ojo 2 (2) | CON 40, FUE 30, DES 12, SAB 5 | Segundo tanque en grupos sin Caballero |
| Caballero | **Roca** | Brazo de Muralla 5 (9), Escudo Hondo 5 (9), Inamovible (5), Voz 3 (4), Ancla 2 (2), Filo 1 (1) | CON 45, FUE 25, SAB 12, DES 5 | Bloquea todo, no se mueve, no esquiva |
| Caballero | **Contraatacante** | Filo tras el Escudo 5 (9), Ventana Larga 5 (9), Escudo Hondo 3 (4), Voz 3 (4), Ancla 2 (2), Brazo 2 (2) | FUE 35, CON 30, DES 22 | Bloquea para devolver; tanque que hace daño |
| Caballero | **Vanguardia pesada** | Voz 5 (9), Ancla 5 (9), Hábito de Hierro (5), Brazo 4 (6), Escudo 1 (1) | CON 50, FUE 22, SAB 15 | Armadura pesada sin perder movilidad; junta manadas grandes |
| Luchador | **Torrente** (habilidades) | Respiración 5 (9), Remate 5 (9), Ki Latente (5), Antebrazos 4 (6), Desliz 1 (1) | DES 35, FUE 25, CON 22, SUE 5 | Llega a las salas con ki, encadena habilidades |
| Luchador | **Puño de Piedra** | Nudillos 5 (9), Remate 4 (6), Cuenta de Golpes (5), Respiración 3 (4), Desliz 3 (4), Contrapaso 2 (2) | FUE 40, DES 25, CON 22 | Básicos pesados que aturden si no lo tocan |
| Luchador | **Sombra Esquiva** | Desliz 5 (9), Contrapaso 5 (9), Respiración 4 (6), Nudillos 3 (4), Antebrazos 2 (2) | DES 45, CON 25, SUE 17 | Tanque por esquive contra jefes de un solo objetivo |
| Ladrón | **Emboscador** | Pasos Mudos 5 (9), Ventaja 5 (9), Desaparecer (5), Pulso 3 (4), Reflejos 2 (2), Punto Vital 1 (1) | DES 45, SUE 20, CON 15, FUE 7 | Ciclo de sigilo y golpe por la espalda |
| Ladrón | **Navaja abierta** (críticos) | Pulso 5 (9), Punto Vital 5 (9), Reflejos 4 (6), Sin Peso (5), Mano Suelta 1 (1) | DES 40, SUE 30, CON 17 | Pelea de frente, ligero, críticos contra quien mira al tanque |
| Ladrón | **Lanzadagas** | Mano Suelta 5 (9), Pulso 5 (9), Sin Peso (5), Reflejos 3 (4), Ventaja 2 (2), Pasos 1 (1) | DES 50, SUE 20, CON 17 | Medio alcance, dagas casi sin enfriamiento |
| Tirador | **Ojo de punta** | Punto Débil 5 (9), Distancia 5 (9), Disparo Disuasorio (5), Mano Rápida 3 (4), Carcaj 2 (2), Paso Firme 1 (1) | DES 50, SUE 20, CON 12, FUE 5 | Lejos, a la cabeza, protege a la retaguardia |
| Tirador | **Cadencia** | Mano Rápida 5 (9), Carcaj 5 (9), Punto Débil 4 (6), Distancia 3 (4), Pie Atento 2 (2) | DES 55, SUE 17, CON 15 | Muchos disparos y habilidades, poco movimiento |
| Tirador | **Hostigador** | Paso Firme 5 (9), Pie Atento 5 (9), Tirador Móvil (5), Carcaj 3 (4), Punto Débil 2 (2), Mano Rápida 1 (1) | DES 45, CON 25, SUE 17 | Dispara moviéndose; sirve solo o en pareja |
| Hechicero | **Piromante** | Brasas 5 (9), Llama Tenaz 5 (9), Choque Térmico (5), Lengua 3 (4), Escarcha 2 (2), Economía 1 (1) | INT 50, CON 17, SAB 15, SUE 5 | Congela y detona; ráfagas grandes |
| Hechicero | **Controlador** | Escarcha 5 (9), Arco Voltaico 5 (9), Lengua 4 (6), Economía 3 (4), Brasas 2 (2) | INT 40, SAB 25, CON 22 | Frena e interrumpe manadas enteras |
| Hechicero | **Artillero móvil** | Lengua 5 (9), Economía 5 (9), Canal Abierto (5), Brasas 4 (6), Llama 1 (1) | INT 45, SAB 22, CON 20 | Prepara caminando; menos frágil |
| Brujo | **Sangrador** | Carne 5 (9), Sed 5 (9), Deuda Carmesí (5), Ceniza 3 (4), Sombra 2 (2), Maldición Honda 1 (1) | INT 40, CON 35, SAB 12 | Gasta vida, la recupera drenando |
| Brujo | **Debilitador** | Maldición Honda 5 (9), Ocaso Largo 5 (9), Ceniza 4 (6), Sed 3 (4), Sombra 2 (2) | INT 35, SAB 30, CON 22 | Contra jefes: el grupo recibe mucho menos daño |
| Brujo | **Plaga** | Sombra 5 (9), Ceniza 5 (9), Contagio (5), Ocaso Largo 4 (6), Maldición Honda 1 (1) | INT 50, CON 20, SAB 17 | Contra manadas: la Maldición salta y las zonas duran |
| Sanador | **Triaje** | Manos Tibias 5 (9), Palabra Breve 5 (9), Triaje (5), Fuente 4 (6), Mano Limpia 1 (1) | SAB 50, CON 25, INT 12 | Curaciones grandes en el último momento |
| Sanador | **Guardián de estados** | Amparo Largo 5 (9), Mano Limpia 5 (9), Mano Firme (5), Fuente 3 (4), Manos Tibias 2 (2), Palabra 1 (1) | SAB 40, CON 30, INT 17 | Mazmorras de veneno y quemadura; cura sin que lo interrumpan |
| Sanador | **Peregrino** | Luz Severa 5 (9), Fuente 5 (9), Manos Tibias 4 (6), Palabra 3 (4), Mano Limpia 2 (2) | SAB 45, CON 27, INT 15 | Solo o en pareja: pega y se sostiene |

Los **viewers del chat** reciben la primera build de su clase, con su reparto de estadísticas, sin menús.

### 4.6 Reasignar

- **Estadísticas**: en el templo, pagando, con costo creciente (ya decidido).
- **Pasivas**: con el instructor de la clase en el gremio. **Gratis la primera vez de cada tier**, después un pago menor que el del templo. Motivo: las pasivas son de prueba y error; las estadísticas cambian el personaje entero.
- **Regla activa**: se cambia gratis fuera de la mazmorra entre las reglas ya aprendidas. Aprender las dos (10 puntos) es pagar por versatilidad.
- Al elegir vía en D, un reajuste de pasivas gratis.

---

## 5. Presupuesto de poder

### 5.1 Fórmula

**Poder** de una receta:

```
Poder = (Σ efectos + ½ · Σ efectos condicionados) × forma
        + alcance + puntería + desplazamiento + persistencia
```

| Pieza | Puntos |
|---|---|
| Daño, curación, escudo | % de potencia ÷ 10 (150 % = 15) |
| Estado | Sangrado 4, Quemadura 4, Veneno 3, Congelación 5, Electrocución 6, Maldición 6, Silencio 7, Miedo 8; Aturdimiento 6 por segundo |
| Bono | Fortaleza 10, Guardia 10, Celeridad 8, Bendición 6 |
| Otros efectos | Limpiar 4, empujar o atraer 4, provocar 8, sigilo 10 |
| Forma (multiplica los efectos) | golpe, proyectil, propio, aliado ×1; cono, línea ×1,5; área ×2 |
| Alcance | hasta 3 m: 0; 4-12 m: 2; 13-25 m: 4; más de 25 m: 6 |
| Puntería | recta 0; suelo 1; marcado 3 |
| Desplazamiento propio | hasta 5 m: 3; hasta 12 m: 5; con invulnerabilidad: +3 |
| Persistencia | 1 por cada 2 s (máx. 6) |
| Elemento | 0 |

**Pago** de una receta:

```
Pago = 10 (franquicia: lo que vale un ataque básico gratis)
       + maná ÷ 4 + vigor ÷ 4 + ki ÷ 3 + vida % × 0,6
       + preparación (s) × 8
       + enfriamiento (s) ÷ 2   (máx. 30)
```

- El **ki** vale más que el maná porque hay que ganarlo pegando. La **vida** vale más que todo.
- La **preparación** es cara porque en un combate de reacción quedarse quieto es peligroso.
- **Regla**: una receta es válida si `Poder ÷ Pago` está entre **0,85 y 1,15**.
- **Techo por tier** (para recetas de jugadores y Maestros): Poder máximo F 30, E 50, D 70, C 90, B 110, A 130, S 150. Las cinco del nivel 26 rondan 36-50: tocan el techo de E, como corresponde a la última habilidad antes de la vía.

### 5.2 Comprobación de las 40

| Clase | Habilidad | Poder | Pago | Relación | Nota |
|---|---|---|---|---|---|
| Guerrero | Tajo Ancho | 19,5 | 17,8 | 1,10 | |
| Guerrero | Embestida de Hombro | 17,0 | 18,8 | 0,91 | |
| Guerrero | Aliento de Guerra | 18,0 | 20,8 | 0,87 | |
| Guerrero | Golpe Quebrantador | 30,0 | 27,1 | 1,11 | |
| Guerrero | Remolino de Acero | 36,0 | 32,4 | 1,11 | ver riesgo de área |
| Caballero | Golpe de Broquel | 17,0 | 16,5 | 1,03 | |
| Caballero | Desafío | 16,0 | 18,5 | 0,86 | el valor de provocar depende de la IA |
| Caballero | Postura Férrea | 16,0 | 20,5 | **0,78** | **fuera (por debajo)** |
| Caballero | Carga de Escudo | 22,0 | 22,0 | 1,00 | |
| Caballero | Contragolpe de Escudo | 17,0 | 18,8 | 0,91 | condicional: vale más en manos hábiles |
| Luchador | Ráfaga de Nudillos | 12,0 | 12,0 | 1,00 | |
| Luchador | Paso Fugaz | 18,0 | 19,0 | 0,95 | |
| Luchador | Palma Rompeolas | 25,0 | 24,3 | 1,03 | |
| Luchador | Barrido Bajo | 30,0 | 29,6 | 1,01 | |
| Luchador | Senda del Puño | 44,0 | 44,4 | 0,99 | |
| Ladrón | Puñalada Doble | 15,0 | 15,0 | 1,00 | |
| Ladrón | Daga Arrojadiza | 15,0 | 15,5 | 0,97 | |
| Ladrón | Velo de Humo | 21,0 | 18,5 | 1,14 | el valor del sigilo depende de la IA |
| Ladrón | Salto Ventajoso | 22,0 | 22,0 | 1,00 | |
| Ladrón | Emboscada | 27,5 | 27,4 | 1,00 | condicional |
| Tirador | Disparo Tenso | 25,5 | 23,5 | 1,09 | |
| Tirador | Flecha de Impacto | 18,0 | 16,5 | 1,09 | |
| Tirador | Par de Saetas | 23,0 | 20,1 | 1,14 | |
| Tirador | Repliegue | 19,0 | 19,8 | 0,96 | |
| Tirador | Aguacero de Plumas | 38,0 | 33,9 | 1,12 | |
| Hechicero | Dardo Ígneo | 19,0 | 17,2 | 1,10 | |
| Hechicero | Abanico de Escarcha | 21,5 | 22,4 | 0,96 | |
| Hechicero | Rama de Relámpago | 22,0 | 23,0 | 0,96 | |
| Hechicero | Orbe Estallante | 43,0 | 38,8 | 1,11 | |
| Hechicero | Lanza de Hielo | 49,5 | 45,6 | 1,08 | con Choque Térmico supera lo que mide la fórmula |
| Brujo | Saeta Umbría | 16,0 | 16,7 | 0,96 | |
| Brujo | Marca del Ocaso | 17,0 | 18,8 | 0,91 | |
| Brujo | Sorbo Vital | 31,0 | 28,6 | 1,08 | |
| Brujo | Charco de Penumbra | 32,0 | 31,3 | 1,02 | |
| Brujo | Precio de Sangre | 38,0 | 36,9 | 1,03 | la vida le cuesta menos al Brujo (se cura drenando) |
| Sanador | Toque de Alivio | 23,0 | 21,1 | 1,09 | |
| Sanador | Chispa de Alba | 17,0 | 18,5 | 0,92 | |
| Sanador | Barrera Protectora | sin calcular | sin calcular | | reemplazó a Manto Sereno (17,0 / 17,8 / 0,96) el 2026-11-28 |
| Sanador | Círculo de Alivio | 35,0 | 35,4 | 0,99 | |
| Sanador | Socorro Inmediato | 39,0 | 37,5 | 1,04 | |

**Resultado: 39 dentro de la banda, 1 fuera.**

- **Postura Férrea (0,78, por debajo)**: se deja así a propósito. Con un enfriamiento de 16 s y una duración de 8 s, el tanque tiene Guardia la mitad del tiempo; la fórmula paga el enfriamiento como si fuera una pérdida, pero en un bono sobre uno mismo lo que importa es **cuánto tiempo está activo**. Darle más poder la haría casi permanente. Arreglo propuesto para la versión 2 de la fórmula: los bonos sobre uno mismo se valoran por disponibilidad (duración ÷ enfriamiento), no solo por el enfriamiento.
- **Puntos ciegos** de la fórmula, aunque las habilidades queden dentro: provocar y sigilo (dependen de cómo reaccione la IA), condiciones (×½ es generoso para quien domina el momento), área (×2 fijo, pero vale más contra manadas grandes), vida como costo para quien se cura solo. Ver riesgos.

### 5.3 Qué permite esto más adelante
- **Habilidades de jugadores**: el editor arma la receta con las mismas piezas, calcula Poder y Pago en vivo y no deja guardar fuera de la banda ni sobre el techo del tier. El jugador elige qué paga: más maná, más preparación o más enfriamiento.
- **Maestros**: enseñan recetas válidas; el servidor revalida la receta al aprenderla.
- **Reutilizar arte**: una receta nueva elige un clip de la familia de su arma y un efecto del catálogo, sin animación nueva.

---

## 6. Evolución de habilidades

Dos reglas del autor: una habilidad **mejora con el uso o la inversión**, y al elegir vía y especialización **no se pierde: se transforma** en una variante de ese camino, reconocible como la misma.

### 6.1 Por uso: el dominio

**Recomendación: la mejora numérica sale del uso, no de puntos.** Los puntos de pasiva ya son la moneda de las decisiones de build; si también compraran mejoras de habilidades, habría dos sistemas peleando por los mismos puntos y uno siempre "correcto". El uso, en cambio, premia lo que cada uno juega de verdad (dos Guerreros con las mismas pasivas terminan distintos según qué habilidades usan). La **inversión** existe, pero en oro y tiempo, no en puntos: ver abajo.

- Cada habilidad tiene **dominio 1 a 5**. Sube con usos que cuentan: impactar a un enemigo que da experiencia, curar a un aliado herido, provocar a un enemigo que estaba atacando a otro. Usos contra muñecos de práctica o sin objetivo no cuentan.
- **Usos acumulados para cada nivel de dominio**: 2 → 40, 3 → 120, 4 → 300, 5 → 600. **Tope: 60 usos que cuentan por mazmorra**, para que no se pueda repetir una habilidad en vano.
- Cuenta: una habilidad de uso frecuente se usa unas 100 veces por hora de mazmorra. La del nivel 1 llega a dominio 5 hacia el final de E (unas 9 h de juego); la del nivel 26 llega a dominio 2 o 3 antes del ascenso a D. Queda trabajo para después.

| Dominio | Qué cambia | Ejemplo con Tajo Ancho |
|---|---|---|
| 2 | +10 % al efecto principal (daño, curación o duración) | daño 90 % → 99 % |
| 3 | **Primer sello**: se elige 1 de 2 (ver lista) | Amplio: cono de 3 m a 3,9 m |
| 4 | −15 % enfriamiento | 8 s → 6,8 s |
| 5 | **Segundo sello** (el otro de los dos, u otro de la lista) | Ahorro: 15 → 12 vigor |

**Sellos**: un catálogo corto y genérico, los mismos para todas las habilidades, que cambian una pieza de la receta. Cada habilidad ofrece 2 o 3 de ellos según su forma (un golpe no puede elegir "Amplio" si no tiene área).

| Sello | Cambio en la receta |
|---|---|
| Amplio | +30 % radio, ángulo o alcance |
| Ahorro | −20 % costo de recurso |
| Presteza | −25 % preparación |
| Eco | +1 en cantidad, al 50 % del efecto |
| Arraigo | +50 % duración del estado o bono que aplica |
| Impulso | agrega un desplazamiento propio corto (3 m) |

Todo es dato: ningún sello pide animación nueva (Eco repite el efecto visual).

**Presupuesto**: con dominio 5 la receta puede llegar a una relación Poder/Pago de **1,30** (banda de dominio), porque es poder ganado jugando. Las habilidades creadas por jugadores también suben de dominio con el mismo límite.

**Inversión, sin puntos**: un **Maestro** (jugador o NPC) puede entrenar una habilidad por oro: cada sesión suma usos, hasta un máximo de la mitad del umbral del siguiente dominio. Acelera, pero no reemplaza jugar, y le da trabajo a los Maestros.

**Al transformarse** por vía o especialización, la habilidad **conserva su dominio y sus sellos**. Si un sello ya no aplica a la nueva forma, se vuelve a elegir gratis.

### 6.2 Por camino: variantes de vía y especialización

**Reglas:**
1. La **variante de vía** (rango D) cambia de 1 a 3 piezas de la receta (elemento, forma, efecto secundario, recurso, condición) y **nunca exige una animación nueva**: usa el mismo clip, o uno del moveset de la clase. El cambio se ve en el efecto visual y el color.
2. La **variante de especialización** (rango B) puede cambiar más, y como máximo **un clip nuevo por especialización**, que comparten todas sus variantes y sus habilidades propias.
3. La variante sigue el mismo presupuesto de poder (banda 0,85-1,15 antes del dominio).
4. Si una habilidad no encaja con un camino (un grito en un Samurái), se **reinterpreta**: misma función de fondo (ventana de poder propia), otra expresión.
5. La base no puede anticipar a una vía (§2), pero la variante de vía **sí puede anticipar un poco** lo que tienen en común sus dos especializaciones (Engaño insinúa veneno, Pacto insinúa al ente).

#### Guerrero — vía Fuerza / vía Técnica

| Base | Fuerza | Técnica |
|---|---|---|
| Tajo Ancho | **Tajo Devastador**: cono de 180°, Sangrado → empujar | **Tajo Limpio**: forma golpe (un objetivo); condición tras parry: +100 % |
| Embestida de Hombro | **Avalancha**: 8 m, empujar en área de 2 m al llegar | **Paso de Corte**: forma línea, desplazamiento con invulnerabilidad; usa el clip de esquive |
| Aliento de Guerra | **Rugido**: Fortaleza + provocar a 6 m (quien ruge atrae); pierde Celeridad | **Respiro del Filo**: silencioso; Celeridad + Bendición, sin provocar; mismo clip de alzar el arma, lento y a la altura de los ojos |
| Golpe Quebrantador | **Quebrantahuesos**: + Aturdimiento 1 s, preparación 0,9 s | **Corte Descendente**: preparación 0; condición tras parry: +80 % |
| Remolino de Acero | **Torbellino**: radio 4 m + empujar | **Círculo de Filo**: 1 giro de 160 %; condición: ventana de 0,5 s al recibir golpe |

Hacia la especialización: Quebrantahuesos → **Berserker**: *Golpe sin Freno*, paga vida en vez de vigor. Corte Descendente → **Samurái**: *Corte de Vaina*, preparación sostenida que se suelta sola al recibir un golpe (clip nuevo del Samurái: desenvainar).

#### Caballero — vía Escudo / vía Juramento

| Base | Escudo | Juramento |
|---|---|---|
| Golpe de Broquel | **Broquel Pesado**: Aturdimiento 1,5 s, sin empujar | **Golpe de Juramento**: recurso maná en vez de vigor (el juramento sostiene; el vigor queda para bloquear) + Bendición propia |
| Desafío | **Desafío Férreo**: + Guardia propia mientras dure | **Voto de Enfrentamiento**: forma proyectil marcado 15 m, un objetivo, provocar 8 s |
| Postura Férrea | **Postura Inquebrantable**: Guardia 12 s, sin Bendición | **Postura del Voto**: Guardia + curación propia 60 %, recurso maná |
| Carga de Escudo | **Ariete**: forma línea (atraviesa a varios) | **Carga Juramentada**: + Fortaleza propia al llegar |
| Contragolpe de Escudo | **Represalia de Hierro**: ventana 1,2 s, daño 180 % | **Sentencia**: forma área 3 m alrededor al activarse |

Hacia la especialización: Golpe de Juramento → **Paladín**: elemento luz + curación propia; → **Caballero oscuro**: elemento oscuridad + Maldición. Carga de Escudo → **Guardia real**: *Interponerse*, destino un aliado marcado y Guardia para él.

#### Luchador — vía Disciplina / vía Instinto

| Base | Disciplina | Instinto |
|---|---|---|
| Ráfaga de Nudillos | **Ráfaga Medida**: 2 × 70 % + Bendición propia | **Ráfaga Salvaje**: 5 × 28 % + Sangrado |
| Paso Fugaz | **Paso del Viento**: sin daño, invulnerabilidad más larga + Celeridad | **Abalanzarse**: puntería marcada 8 m + daño |
| Palma Rompeolas | **Palma Interior**: Aturdimiento 1,5 s, sin empujar | **Zarpazo**: forma cono 3 m + Sangrado, sin aturdir; mismo clip de palma |
| Barrido Bajo | **Barrido Sereno**: radio 4 m | **Barrido Rabioso**: más daño + Sangrado, sin aturdir |
| Senda del Puño | **Senda Quieta**: preparación 1 s, daño 300 % | **Estampida**: cantidad 2 (dos cargas seguidas) |

Hacia la especialización: Palma Interior → **Puño espiritual**: *Palma a Distancia*, forma proyectil, mismo clip. Zarpazo → **Luchador bestial**: elemento naturaleza y Celeridad propia.

#### Ladrón — vía Filo / vía Engaño

| Base | Filo | Engaño |
|---|---|---|
| Puñalada Doble | **Puñalada Triple**: 3 × 45 %, condición por la espalda +90 % | **Puñalada Sucia**: + Veneno (1 acumulación) |
| Daga Arrojadiza | **Abanico de Dagas**: forma cono, cantidad 3 | **Daga Impregnada**: + Veneno |
| Velo de Humo | **Velo Corto**: sigilo 2 s, enfriamiento 8 s, + Fortaleza | **Señuelo**: forma invocación (un muñeco que provoca 3 s) + sigilo propio; mismo clip de lanzar |
| Salto Ventajoso | **Salto Letal**: + Sangrado | **Cambio de Sombra**: + sigilo 1 s al llegar |
| Emboscada | **Emboscada Certera**: condición +200 %, preparación 0,6 s | **Emboscada Paralizante**: + Aturdimiento 1 s desde sigilo, menos daño |

Hacia la especialización: Emboscada Certera → **Asesino**: *Ejecución*, condición objetivo bajo 30 % de vida. Daga Impregnada → **Envenenador**: *Frasco Roto*, forma área en suelo con Veneno, mismo clip de lanzar.

#### Tirador — vía Precisión / vía Naturaleza

| Base | Precisión | Naturaleza |
|---|---|---|
| Disparo Tenso | **Disparo Perforante**: alcance 45 m, daño 170 %, preparación 1,3 s | **Flecha de Espinas**: elemento naturaleza + Veneno |
| Flecha de Impacto | **Flecha Clavadora**: + Aturdimiento 0,5 s | **Flecha de Raíz**: empujar → atraer (la hiedra tira) |
| Par de Saetas | **Trío de Saetas**: cantidad 3 | **Saetas de Hiedra**: elemento naturaleza + Veneno |
| Repliegue | **Repliegue Largo**: desplazamiento 9 m | **Repliegue entre Hojas**: + sigilo 1 s |
| Aguacero de Plumas | **Aguacero Concentrado**: radio 3 m, daño 3 × 70 % | **Aguacero de Espinas**: persistencia 5 s + Veneno |

Hacia la especialización: Repliegue Largo → **Trampero**: *Repliegue con Cepo*, deja una trampa (forma colocado) donde estaba. Flecha de Raíz → **Domador**: la mascota ataca al objetivo atraído (componente invocación de la vía).

#### Hechicero — vía Saber / vía Arte

| Base | Saber | Arte |
|---|---|---|
| Dardo Ígneo | **Dardo Elemental**: toma el elemento del último hechizo lanzado | **Dardo Danzante**: puntería marcada, cantidad 2 × 55 % |
| Abanico de Escarcha | **Abanico Glacial**: cono 8 m, Congelación más fuerte | **Abanico de Destellos**: elemento luz, empujar en vez de Congelación |
| Rama de Relámpago | **Rama Bifurcada**: Electrocución salta a 2 | **Acorde Eléctrico**: + Celeridad propia |
| Orbe Estallante | **Orbe Mayor**: radio 5 m | **Orbe Señuelo**: forma invocación: provoca 3 s y después estalla |
| Lanza de Hielo | **Lanza Rúnica**: preparación 1,2 s | **Lanza Ilusoria**: elemento luz + Miedo |

Hacia la especialización: Orbe Mayor → **Arcano**: *Orbe de Contención*, Escudo a los aliados del área. Acorde Eléctrico → **Bardo**: *Canción de Tormenta*, Celeridad en área a aliados.

#### Brujo — vía Muerte / vía Pacto

| Base | Muerte | Pacto |
|---|---|---|
| Saeta Umbría | **Saeta Funesta**: + Maldición 3 s | **Saeta del Ente**: cantidad 2, cuesta 2 % de vida además del maná |
| Marca del Ocaso | **Marca Final**: Maldición 12 s | **Marca de Presa**: + atraer |
| Sorbo Vital | **Sorbo Hondo**: daño 170 %, curación 120 % | **Ofrenda**: la curación se cambia por Fortaleza propia |
| Charco de Penumbra | **Charco de Huesos**: + Maldición a quien entra | **Grieta del Pacto**: forma invocación (un ente fijo que golpea 6 s); mismo clip de plantar |
| Precio de Sangre | **Precio Final**: 20 % de vida, daño 360 % | **Tributo**: paga vida a cambio de Fortaleza + Celeridad propias |

Hacia la especialización: Grieta del Pacto → **Invocador**: *Llamar al Ente*, la invocación persiste y sigue al Brujo. Tributo → **Poseído**: el ente entra en él (bonos más largos; un clip nuevo de transformación).

#### Sanador — vía Gracia / vía Juicio

| Base | Gracia | Juicio |
|---|---|---|
| Toque de Alivio | **Toque de Gracia**: curación 200 %, preparación 1 s | **Toque Sacrificial**: cuesta 5 % de vida + 5 maná |
| Chispa de Alba | **Chispa Bendita**: + Bendición al aliado más cercano al impacto | **Rayo de Juicio**: daño 160 %, preparación 0,8 s |
| Manto Sereno | **Manto Amplio**: forma área 4 m alrededor | **Manto Expiatorio**: limpia al aliado y el Sanador recibe Guardia |
| Círculo de Alivio | **Círculo Sereno**: curación algo menor + Regeneración | **Círculo de Castigo**: daño de luz a enemigos dentro, curación menor a aliados |
| Socorro Inmediato | **Socorro Pleno**: curación 350 %, enfriamiento 50 s | **Socorro a Cambio**: curación 280 % pagando 15 % de vida propia, enfriamiento 30 s |

Hacia la especialización: Toque de Gracia → **Clérigo**: + Regeneración. Socorro a Cambio → **Mártir**: el daño que iba a recibir el aliado pasa al Sanador durante 4 s.

### 6.3 Costo en animaciones

- **Variantes de vía: 0 animaciones nuevas.** Las 80 variantes de la tabla usan el clip de su habilidad base o uno del moveset (Paso de Corte usa el esquive; Señuelo, el lanzar; Grieta del Pacto, el plantar).
- **Variantes de especialización: como máximo 1 clip nuevo por especialización** (32 especializaciones → techo de 32). Muchas no lo necesitan (Palma a Distancia, Frasco Roto, Interponerse reutilizan); estimación realista: **unos 15**.
- Las habilidades **propias** de cada vía y especialización tienen su propio costo, aparte; la misma regla aplicada a ellas (vía: ningún clip nuevo; especialización: comparte su único clip) mantiene el total bajo.
- **Total del sistema hasta B**: 12 clips de las habilidades base + 0 de vías + ~15 (máx. 32) de especializaciones.

**Regla recomendada**: *la vía no anima, la especialización anima una vez.* Si una variante pide un segundo clip nuevo, se rediseña la receta.

### 6.4 Cuántas habilidades tiene un personaje

| Momento | Conoce | Equipa a la vez |
|---|---|---|
| F-E (nv 1-30) | 5 base | 5 |
| D-C (nv 31-60) | 5 base transformadas + 3 de vía (al elegirla, nv 38 y nv 50) | **6** |
| B-A (nv 61-90) | 5 + 3 de vía + 3 de especialización (al elegirla, nv 70 y nv 82) | **6** |
| S (nv 91-100) | 11 + 1 de maestría | **6 + 1 ranura de maestría** |

- **Tope recomendado: 6 ranuras de habilidad**, más el ataque básico, y una ranura extra solo para la habilidad de maestría en S.
- La barra se cambia **fuera de la mazmorra** (en el gremio o al entrar). Así, a partir de D, armar la barra es otra decisión de build: con 11 conocidas y 6 ranuras se deja afuera casi la mitad.
- Las habilidades base transformadas compiten en igualdad con las nuevas: un Samurái puede dejar fuera Respiro del Filo si prefiere sus habilidades de especialización.
- El dominio se conserva aunque la habilidad no esté equipada.

---

## 7. Cierre

### 7.1 Resumen de las 8 clases

| Clase | Rol | Recurso | Activas (nv 1 · 5 · 10 · 18 · 26) | Direcciones de build |
|---|---|---|---|---|
| Guerrero | Daño cuerpo a cuerpo en área, Sangrado | Vigor | Tajo Ancho · Embestida de Hombro · Aliento de Guerra · Golpe Quebrantador · Remolino de Acero | Filo, Peso, Ímpetu, Hierro |
| Caballero | Tanque: provocar, bloquear, aturdir | Vigor | Golpe de Broquel · Desafío · Postura Férrea · Carga de Escudo · Contragolpe de Escudo | Baluarte, Contienda, Represalia |
| Luchador | Hostigador que interrumpe, esquiva | Ki | Ráfaga de Nudillos · Paso Fugaz · Palma Rompeolas · Barrido Bajo · Senda del Puño | Flujo, Golpe, Esquiva |
| Ladrón | Daño explosivo a un objetivo, sigilo | Vigor | Puñalada Doble · Daga Arrojadiza · Velo de Humo · Salto Ventajoso · Emboscada | Sombra, Filo, Evasión |
| Tirador | Daño a distancia, empujes | Vigor | Disparo Tenso · Flecha de Impacto · Par de Saetas · Repliegue · Aguacero de Plumas | Precisión, Cadencia, Posición |
| Hechicero | Área y control elemental | Maná | Dardo Ígneo · Abanico de Escarcha · Rama de Relámpago · Orbe Estallante · Lanza de Hielo | Ruina, Dominio, Flujo |
| Brujo | Debilitar (Maldición), desgaste, autosuficiente | Maná + vida | Saeta Umbría · Marca del Ocaso · Sorbo Vital · Charco de Penumbra · Precio de Sangre | Desgaste, Sangre, Ocaso |
| Sanador | Curación directa y cura de estados | Maná | Toque de Alivio · Chispa de Alba · Barrera Protectora · Círculo de Alivio · Socorro Inmediato | Alivio, Amparo, Autosuficiencia |

Un grupo típico de 4: Caballero + Sanador + dos de daño (uno cuerpo a cuerpo, uno a distancia). Sin Caballero, un Guerrero "Muro que pega" o un Luchador "Sombra Esquiva" sostienen la línea; sin Sanador, el Brujo se cura solo y el resto depende de pociones.

### 7.2 Riesgos de balance

1. **Cadenas de control sobre jefes**: Caballero, Luchador, Hechicero (Electrocución) y Tirador (Disparo Disuasorio) interrumpen. Sin la resistencia de 6 s tras un aturdimiento (§1.2), un grupo bien armado deja al jefe sin actuar.
2. **Condiciones a mitad de precio**: Contragolpe de Escudo y Emboscada rinden mucho más en manos de quien domina el momento. Es lo buscado en un combate de reacción, pero un jugador experto puede superar por mucho la banda.
3. **Área fija ×2**: en F hay manadas de goblins y lobos; Remolino, Orbe y Aguacero valen más que su número. Si pasa, el multiplicador de área debe depender de la densidad de enemigos del tier.
4. **Apilamiento del Ladrón**: Ventaja + Pulso Frío + Punto Vital + Emboscada por la espalda multiplican entre sí. El tope de crítico (40 %) contiene una parte; vigilar el daño crítico.
5. **Vigor compartido**: Guerrero, Caballero, Ladrón y Tirador gastan en habilidades el mismo vigor que necesitan para esquivar o bloquear. Puede sentirse asfixiante; es el primer número a ajustar.
6. **Ciclo vida-drenaje del Brujo**: Deuda Carmesí + Sed + Sorbo Vital puede volverlo inagotable. Vigilar maná efectivo por minuto.
7. **Dependencia del Sanador**: si las mazmorras se calibran pensando en un Sanador, los grupos sin él fracasan siempre. Calibrar la dificultad F con un grupo sin Sanador más pociones.
8. **Carisma sin uso en F y E**: solo agranda el Círculo de Alivio y abarata mercaderes de otros reinos. Es una estadística casi muerta hasta las vías (Invocador, Domador, Heraldo, Bardo). Los jugadores nuevos que la suban se sentirán engañados; el reparto sugerido debe avisarlo.
9. **PvP**: aturdimientos, sigilo y Contragolpe en duelos de 1 contra 1 pueden ser frustrantes. Probablemente hagan falta números propios para PvP (duraciones de control a la mitad).
10. **Puntería marcada con latencia**: Par de Saetas, Saeta Umbría y las curaciones marcadas dependen de que el servidor confirme el objetivo; con latencia alta, las rectas se sienten peor que las marcadas.
11. **Dominio y tiempo jugado**: la banda de dominio (hasta 1,30) hace que un veterano con dominio 5 rinda hasta un 15 % más que alguien nuevo con la misma habilidad. Es lo buscado, pero en PvP y en la misión de ascenso con mentor conviene limitar el dominio al del tier.
12. **Variantes de vía como cambio gratis de poder**: al ascender a D todas las habilidades cambian a la vez. Si alguna variante queda por encima de su base, el ascenso se siente como un salto de poder no buscado; validar las 80 con la fórmula antes de implementarlas (aquí solo se dan los cambios, no los números completos).

### 7.3 Decisiones para el autor

| # | Decisión | Recomendación |
|---|---|---|
| 1 | ¿Se aceptan las tres piezas nuevas del vocabulario (limpiar, vida como costo, condición)? | **Sí.** Las tres responden a algo que el diseño ya pide; no se agregan estados ni bonos nuevos. |
| 2 | ¿Solo una pasiva de regla activa a la vez? | **Sí**, cambiable gratis fuera de la mazmorra. Evita combinaciones de reglas imposibles de equilibrar. |
| 3 | Puntos de pasiva: 30 al nivel 30, rangos con costo 1/1/2/2/3, reglas a 5 | **Aceptar** para la primera prueba; alcanzan para menos de la mitad de las pasivas de la clase. |
| 4 | Puntos de estadística (no definidos en DISENO.md) | **Base 5 en cada una y 3 por nivel** (87 a repartir al nivel 30), provisional. |
| 5 | Reasignar pasivas | **Con el instructor del gremio, gratis una vez por tier y luego un pago menor que el templo.** |
| 6 | ¿El Sanador base revive? | **No.** La muerte cuesta equipo y eso pierde peso con un revivir en el kit base. Revivir como objeto caro (comercio) o como habilidad de Clérigo. |
| 7 | ¿Las habilidades base pueden quedar fuera de la banda? | **Sí, con motivo escrito**, como Postura Férrea. Las de jugadores, nunca. |
| 8 | Resistencia al control tras un aturdimiento (6 s) | **Sí, desde el primer prototipo de combate.** |
| 9 | ¿Hace falta una "lentitud" física (estado nuevo) para Ladrón y Tirador? | **No por ahora.** Se cubre con empujes; revisar al jugar. |
| 10 | Calendario de desbloqueo igual para todas (1, 5, 10, 18, 26) | **Sí.** Facilita comparar clases y el ascenso a E coincide con la tercera habilidad. |
| 11 | ¿Evolución por uso o por puntos? | **Por uso (dominio 1-5)**, con la inversión en oro y tiempo a través de Maestros. Los puntos de pasiva quedan solo para pasivas. |
| 12 | ¿Mejoras por dominio genéricas o propias de cada habilidad? | **Sellos genéricos** (6 en el catálogo, 2 o 3 ofrecidos por habilidad). Es solo datos y sirve igual para habilidades creadas por jugadores. |
| 13 | Regla de animación de las variantes | **La vía no anima; la especialización anima una vez** (un clip compartido por todas sus variantes y habilidades propias). |
| 14 | Tope de habilidades equipadas | **6 ranuras** desde D (5 en F-E) **+ 1 ranura de maestría en S**; la barra se cambia fuera de la mazmorra. |
| 15 | ¿Puede la variante de vía anticipar a sus especializaciones? | **Sí, levemente**, solo en lo que tienen en común sus dos especializaciones (Engaño insinúa veneno, Pacto insinúa al ente). La base no anticipa nada. |
| 16 | ¿La vía Juramento del Caballero usa maná? | **Sí**, en las variantes de juramento: libera el vigor para bloquear y prepara la luz y la oscuridad de Paladín y Caballero oscuro. |
| 17 | ¿El dominio se limita en PvP y con mentor? | **Sí**: en duelos, torneos y misiones de ascenso con mentor, el dominio efectivo no supera el que corresponde al tier. |

## Idea sin aprobar: requisitos como componente (autor, 2026-11-17)
- Una habilidad puede llevar **requisitos de activación**: hacer 3 pasos rápidos; 2 pasos rápidos y un golpe por la espalda; 3 pasos rápidos y 2 básicos para que el tercer básico salga muy potenciado o empuje.
- El requisito puede ser un **estado**: que el arma esté encendida en fuego, lo que obliga a usar antes la habilidad que la enciende.
- **Se eligen al crear o entrenar la habilidad**: cuantos más requisitos, más fuerte el ataque. El costo se paga con destreza del jugador al manejar su personaje.
- Encaja como un componente más de la receta, junto a los que ya existen.
