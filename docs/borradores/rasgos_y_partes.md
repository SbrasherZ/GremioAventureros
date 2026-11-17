> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Personalidad de los aventureros y partes de misión

Se apoya en DISENO.md (Personalidad e historias, Viewers desde el chat, Estrés propuesto, Muerte, Grupos) y en los borradores `enemigos.md` (especies, jefes con nombre), `mazmorras_y_misiones.md` (informe del explorador, tipos de misión, resolución simulada), `clases_ocultas.md` (peregrino, Velador y el muro) y `mundo_y_lore.md` (tono, vigías, templo). Es la pieza 3 del orden interno de la fase 1 ("personalidad, partes de misión y rango del gremio").

Todo lo que sigue es **contenido listo para volcar a datos**: cada sección termina con los campos sugeridos.

Contenido:
1. Cómo entran los rasgos en la simulación
2. Catálogo de rasgos (28)
3. Relaciones entre aventureros
4. Estrés (solo NPC)
5. Plantillas de partes de misión (168)
6. Frases en el gremio
7. El muro de caídos
8. Formato de datos
9. Decisiones para el autor y observaciones

---

## 1. Cómo entran los rasgos en la simulación

La misión de un NPC ya se resuelve por probabilidad (poder del grupo contra dificultad, con resultado Éxito, Fracaso o Derrota). Los rasgos **no reemplazan** ese cálculo: lo tocan con modificadores chicos y, sobre todo, generan **momentos** que el parte cuenta.

### 1.1 Los modificadores
| Código | Qué toca | Unidad |
|---|---|---|
| `exito` | Probabilidad de éxito del grupo | puntos porcentuales (pp) |
| `derrota` | Probabilidad de que un fracaso sea Derrota (pierde el arma) | % relativo |
| `botin` | Valor del botín de equipo que trae ese aventurero | % relativo |
| `secreta` | Probabilidad de que el grupo encuentre la sala secreta | % relativo |
| `abandono` | Probabilidad de huir a mitad (él vuelve; la misión cuenta como fracaso para él) | % |
| `obediencia` | Probabilidad de seguir una indicación del Jefe (§1.3) | % |
| `estres` | Multiplicador del estrés que recibe | × |
| `afinidad` | Velocidad con que cambian sus relaciones | × |
| `ritmo` | Tiempo que espera entre misiones | × |
| `apego` | Cuánto le importa quedarse en el gremio (§1.4) | puntos |

### 1.2 Topes
- La suma de `exito` de **todos los rasgos y relaciones del grupo** se limita a **±8 pp**. Los rasgos dan color; el poder del grupo sigue mandando.
- Un aventurero tiene **2 o 3 rasgos** (70 % dos, 30 % tres), al azar por semilla, sin pares opuestos (§2.2).
- Los rasgos se ven desde el principio: el cristal los "lee" al invocar (`mundo_y_lore.md` §6.2). No hay rasgos ocultos en la primera versión.

### 1.3 Obediencia al Jefe
El Jefe da cuatro tipos de indicación a un NPC:
1. **Aprobar o rechazar** su solicitud de misión (ya existe).
2. **Recomendar no ir** (la estimación del gremio salió "alta").
3. **Asignarlo** a un grupo o a una misión de ascenso ajena (de acompañante).
4. **Darle el día libre** (baja estrés, ver §4).

Un NPC sigue la indicación con probabilidad `obediencia` (base 85 %). Si no la sigue, el parte lo cuenta ("{A} fue igual"). Un rechazo nunca se desobedece: sin aprobación no hay misión (decidido); lo que cambia es el estrés y el apego.

### 1.4 Apego al gremio
Un número por NPC, 0 a 100 (empieza en 50). Sube con éxitos, pagas buenas, amigos en el gremio, taberna y dormitorios; baja con rechazos, derrotas, estrés alto y rivales. **Con apego 0, el NPC se va del gremio** (no muere: se muda a otro gremio del reino; los viewers pueden volver a invocarlo). Es la forma de que las decisiones del Jefe con las personas importen sin una barra de "felicidad" genérica.

---

## 2. Catálogo de rasgos

### 2.1 Tabla
Efectos provisionales. "Choca" y "congenia" mueven la afinidad entre dos aventureros que salen juntos (§3.2).

| # | Rasgo | Efecto de juego | Choca con | Congenia con | Cómo se nota al hablar |
|---|---|---|---|---|---|
| 1 | **Cobarde** | `exito` −2; `derrota` −50 % (huye a tiempo); `abandono` 15 % si la misión va mal; rechaza misiones de un rango más 50 %; `obediencia` 100 % a "no vayas"; `estres` ×1,3 | Temerario, Orgulloso | Protector, Agorero | Pregunta todo dos veces; propone volver mañana |
| 2 | **Temerario** | `exito` +2; `derrota` +50 %; `secreta` +20 %; prefiere misiones de un rango más; ignora "no vayas" 50 % | Cobarde, Agorero | Fanfarrón, Juerguista | Exclamaciones, planes de una línea |
| 3 | **Codicioso** | `botin` +10 % para él; 10 % de quedarse un item de otro del grupo (afinidad −15 con ese); no acepta misiones de un rango menos si hay otra mejor | Generoso, Leal | Desconfiado | Habla de precios; cuenta las monedas en voz alta |
| 4 | **Leal** | Nunca abandona; `obediencia` 100 %; +1 pp si va con un amigo; con apego bajo no se va: se queda y sufre (`estres` +) | Codicioso, Solitario | Protector, Devoto | "El gremio", "los nuestros"; defiende al Jefe |
| 5 | **Supersticioso** | −3 pp en mazmorras con "mal agüero" (catacumba, jefe con nombre de mal augurio, contrato número 13 del día); +2 pp si lleva un amuleto o rezó en un altar | Entendido | Devoto, Agorero | Señales, amuletos, "no se nombra eso antes de entrar" |
| 6 | **Glotón** | +2 pp con Bien alimentado; sin taberna en el gremio, `estres` ×1,3; gasta parte de su paga en la taberna del gremio (+ingreso); 5 % de comerse el pan de viaje del grupo | Gruñón | Juerguista, Generoso | Siempre habla de la próxima comida |
| 7 | **Perezoso** | `ritmo` ×1,4 (descansa más entre misiones); `estres` ×0,7; 10 % de salir tarde (evento sin efecto) | Diligente | Juerguista, Optimista | Bostezos, excusas, "en un ratito" |
| 8 | **Diligente** | `ritmo` ×0,7; +1 pp; `estres` ×1,15 (se exige); el doble de experiencia en la sala de entrenamiento | Perezoso, Juerguista | Leal, Humilde | Planes, listas, llega primero al tablón |
| 9 | **Fanfarrón** | +1 pp tras un éxito propio (racha); tras un fracaso, `estres` ×1,5; sus partes salen exagerados (plantillas propias); hace rivales el doble de rápido | Humilde, Orgulloso, Gruñón | Temerario, Bromista | Cifras infladas, tercera persona a veces |
| 10 | **Humilde** | Acepta misiones de un rango menos sin estrés; `afinidad` ×1,25 (cae bien); no pide subir de paga | Orgulloso, Fanfarrón | Diligente, Leal | Agradece, minimiza sus logros |
| 11 | **Orgulloso** | +3 pp en misiones de un rango más; rechaza misiones de un rango menos 70 %; si el Jefe lo rechaza, estrés +10 y apego −5 | Humilde, Fanfarrón, Torpe | Diligente, Rencoroso | Formal, frío, "a mi nivel" |
| 12 | **Gruñón** | Sin efecto en éxito; `estres` ×0,8 (se desahoga quejándose); en la taberna baja un poco el ambiente | Optimista, Bromista | Gruñón, Desconfiado | Queja breve por todo |
| 13 | **Optimista** | `estres` ×0,7 y baja 10 % el estrés que recibe el grupo; ignora la estimación "alta" 25 % | Agorero, Gruñón | Bromista, Juerguista | "¡Va a salir bien!" |
| 14 | **Agorero** | +1 pp (lleva pociones de más); el grupo recibe +10 % de estrés; si la misión fracasa, su estrés ×0,5 ("te lo dije") | Optimista, Temerario | Supersticioso, Gruñón, Cobarde | Predice desastres con calma |
| 15 | **Curioso** | `secreta` +25 %; +1 rumor de taberna al volver (15 %); 5 % de tocar lo que no debe (trampa: −1 pp) | Desconfiado | Entendido, Bromista | Preguntas, "¿y eso qué es?" |
| 16 | **Desconfiado** | Detecta el cofre trampa y el paquete dudoso (50 %); `afinidad` ×0,5; no compra el seguro del gremio | Generoso, Bromista, Curioso | Codicioso, Gruñón, Solitario | Sospecha de todos, incluso del pan |
| 17 | **Generoso** | Reparte botín (afinidad +5 con el grupo); paga rondas (+ingreso de taberna); compra pociones al grupo (+1 pp); ahorra menos | Codicioso, Desconfiado | Glotón, Leal, Humilde | Invita, presta, "tomá, yo tengo" |
| 18 | **Torpe** | −2 pp; 10 % de un momento cómico (sin efecto extra); `derrota` +25 % | Orgulloso | Bromista, Protector | Se disculpa mucho; tropieza en el parte |
| 19 | **Suertudo** | `botin` +5 % de calidad; 10 % de convertir una Derrota en Fracaso ("se salvó de milagro") | Codicioso (envidia) | Optimista, Temerario | Despreocupado; no entiende por qué le pasa todo bien |
| 20 | **Admirador** | Elige un **ídolo** (el aventurero de más rango del gremio con quien tenga afinidad positiva); +3 pp en misiones con él; si el ídolo cae o se va, estrés +30 | — | Su ídolo (afinidad ×2 con él) | Cita a su ídolo; imita su forma de hablar |
| 21 | **Rencoroso** | Sus rivalidades no se enfrían (§3.4); tras una Derrota, +3 pp en la siguiente misión del mismo bioma o contra el mismo jefe ("revancha") | Bromista, Humilde | Orgulloso | Lleva la cuenta: "la última vez…" |
| 22 | **Bromista** | Baja 10 % el estrés del grupo; `afinidad` ×1,2; 5 % de broma mal recibida (afinidad −15 con un Orgulloso, Gruñón o Rencoroso del grupo) | Orgulloso, Gruñón, Rencoroso, Desconfiado | Optimista, Torpe, Curioso | Juegos de palabras, apodos para los enemigos |
| 23 | **Devoto** | +2 pp contra esqueletos y enemigos de oscuridad; con altar o templo en el poblado, `estres` ×0,8; dona el 5 % de su paga al templo | Codicioso | Supersticioso, Leal | Bendiciones, nombra las Siete Lámparas |
| 24 | **Protector** | El grupo tiene −30 % de `derrota`; él tiene +50 % de quedar herido; quien es salvado le queda debiendo (§3.3) | Solitario | Cobarde, Leal, Torpe | "Detrás mío" |
| 25 | **Solitario** | +3 pp en grupos de 1-2; −2 pp en grupos de 4; `afinidad` ×0,6 | Juerguista, Protector, Leal | Solitario, Desconfiado | Respuestas cortas o ninguna |
| 26 | **Juerguista** | Con taberna, `estres` ×0,6; tras una noche en la taberna, 30 % de resaca (−1 pp la misión siguiente); `afinidad` ×1,3 | Diligente, Solitario | Optimista, Glotón, Temerario | Brindis, canciones, "¿después vamos?" |
| 27 | **Nostálgico** | `estres` ×1,2; amistad el doble de rápida con otros Nostálgicos ("los de allá"); 5 % de un recuerdo del otro mundo en el parte | Entendido | Nostálgico, Humilde | Habla de su mundo, compara todo |
| 28 | **Entendido** | "Ya leyó esto en una novela": +3 pp la primera vez que hace cada tipo de misión, −1 pp después (exceso de confianza); +20 % de rumores sobre clases ocultas | Nostálgico, Supersticioso, Gruñón | Curioso, Temerario | Vocabulario de isekai: "clásico", "ruta", "evento", "seguro hay un jefe oculto" |

### 2.2 Pares que no pueden tocarle al mismo aventurero
Cobarde/Temerario · Optimista/Agorero · Perezoso/Diligente · Humilde/Orgulloso · Humilde/Fanfarrón · Generoso/Codicioso · Solitario/Juerguista · Solitario/Protector · Bromista/Gruñón. Es una tabla de datos.

### 2.3 Rasgos de los viewers del chat
- Al hacer `!invocar`, el NPC del viewer recibe 2 rasgos al azar por semilla del nombre de usuario: **el mismo usuario siempre recibe los mismos rasgos** en cualquier gremio. Da identidad ("el de Fulano es el Cobarde Glotón") sin comandos nuevos.
- Los rasgos del viewer se muestran al invocarlo (cartel en el círculo) para que el chat lo comente.

---

## 3. Relaciones entre aventureros

### 3.1 Qué se guarda
Por cada par que tuvo contacto: **afinidad** de −100 a +100, y opcionalmente una **deuda** (quién debe a quién y de qué). Los pares sin contacto no se guardan.

| Afinidad | Estado | Efecto |
|---|---|---|
| ≥ 75 | **Inseparables** | Piden misiones juntos; si el Jefe aprueba a uno y no al otro, estrés +10 en ambos. +2 pp juntos |
| 40-74 | **Amigos** | +1 pp por par de amigos en el grupo (tope +3); bajan 5 el estrés del otro al volver |
| 20-39 | **Compañeros** | Sin efecto; el parte los nombra juntos más seguido |
| −19 a 19 | **Conocidos** | — |
| −20 a −39 | **Roces** | Comentarios en el parte |
| −40 a −74 | **Rivales** | −1 pp juntos, pero +10 % de botín (compiten); compiten por ascender primero |
| ≤ −75 | **Enemigos jurados** | Se niegan a salir juntos; si el Jefe los obliga (asignación), estrés +20 a los dos y 10 % de pelea en la misión (−3 pp) |

### 3.2 Cómo nace y cambia
| Hecho | Afinidad |
|---|---|
| Misión juntos con éxito | +4 |
| Misión juntos con fracaso | +1 (se acompañaron) |
| Derrota juntos | −2, salvo que haya habido un rescate |
| Uno salva al otro (Protector, o evento de rescate) | +15 y nace una **deuda** |
| Rasgos que congenian (por cada par de rasgos) | +2 por misión juntos |
| Rasgos que chocan | −3 por misión juntos |
| El Codicioso se quedó con un item del otro | −15 |
| El Generoso le pagó una ronda o le dio botín | +5 |
| Broma mal recibida | −15 |
| Ascienden en la misma misión de ascenso | +10 |
| Uno asciende antes que el otro, con el mismo rango y nivel parecido (±2) | −5 (nace la rivalidad) |
| El Jefe aprueba a uno y rechaza al otro para el mismo contrato | −5 |
| Noche en la taberna juntos (los dos presentes al pasar el día) | +2 |
| Sin contacto | Vuelve hacia 0 a razón de 1 por día de juego (no con un Rencoroso, §3.4) |

Los multiplicadores de `afinidad` de cada rasgo se aplican a todos estos cambios.

### 3.3 Deuda
- **Nace**: rescate en una misión, préstamo de dinero entre NPC (evento), acompañante en una misión de ascenso (deuda de **mentor**).
- **Efecto**: mientras exista, el deudor acepta el 100 % de las invitaciones a grupo del acreedor y tiene +2 pp en su grupo.
- **Se salda**: devolviendo el favor (salvar al acreedor), dándole un item de valor parecido, o con el tiempo (10 días de juego). Saldarla da +10 de afinidad. Un Codicioso nunca salda una deuda de dinero por las buenas (evento).
- **Mentor**: no se salda; queda como etiqueta ("mentor de…") y da +1 pp cuando salen juntos.

### 3.4 Excepciones por rasgo
- **Rencoroso**: sus afinidades negativas no vuelven hacia 0.
- **Admirador**: con su ídolo, afinidad ×2 y nunca baja de +20 mientras sea su ídolo.
- **Solitario y Desconfiado**: nunca llegan a Inseparables (tope 74).

---

## 4. Estrés (solo NPC)

DISENO.md lo propone solo para aventureros NPC, ligado a los rasgos. Escala 0 a 100.

### 4.1 Qué lo sube y qué lo baja
| Sube | Cantidad | Baja | Cantidad |
|---|---|---|---|
| Fracaso | +8 | Día en el gremio sin misión | −10 |
| Derrota (pierde el arma) | +20 | Taberna en el gremio | −5 por día extra |
| Muere un compañero de grupo | +25 (+15 más si era amigo) | Cama en los dormitorios del gremio | −5 por día extra |
| Misión de un rango más | +5 | Éxito | −5 |
| El Jefe rechaza su solicitud | +3 | Ascenso | −30 |
| Rival en el grupo | +4 | Amigo que vuelve con él | −5 |
| Misión con estimación "alta" | +5 | Día libre del Jefe (§1.3) | −20 |
| Racha de 3 misiones sin descanso | +10 | Altar o templo (Devoto) | −10 |

El multiplicador `estres` de sus rasgos se aplica a todo lo que sube.

### 4.2 Umbrales
| Estrés | Estado | Efecto |
|---|---|---|
| 0-49 | Normal | — |
| 50-79 | **Tenso** | −1 pp; sus frases cambian (§6); el ícono del NPC lo muestra |
| 80-99 | **Al límite** | −2 pp; 25 % de **crisis** al empezar cada misión |
| 100 | **Quiebre** | Crisis segura; después el estrés vuelve a 40. Con 15 % de probabilidad, en lugar de crisis **se templa** |

### 4.3 Crisis por rasgo
La crisis la decide el rasgo con más peso del NPC (el primero de su lista). Cada una es un momento de parte.

| Rasgo dominante | Crisis |
|---|---|
| Cobarde | Huye en la primera sala; la misión sigue sin él |
| Temerario | Sale **solo** a una mazmorra de un rango más sin pedir permiso |
| Codicioso | Se lleva un item del almacén del gremio (pérdida para el Jefe) |
| Leal | Se niega a descansar: toma la siguiente misión aunque el Jefe le dé el día libre |
| Supersticioso | Se niega a salir 1 día por un "mal agüero" |
| Glotón | Se gasta su paga entera en la taberna (ingreso para el gremio, estrés −30) |
| Perezoso | No sale de la cama 1 día |
| Diligente | Entrena hasta lesionarse: herido 1 día |
| Fanfarrón | Desafía a un rival a duelo en el gremio (evento visible) |
| Orgulloso | Renuncia al gremio si el apego es menor de 40; si no, exige una misión de un rango más |
| Gruñón | Contagia: +10 de estrés a todos en la taberna |
| Optimista / Bromista | Hace una fiesta: estrés −20 para todos, pero nadie sale ese día |
| Agorero | Convence al grupo de volver a mitad (fracaso sin daño) |
| Rencoroso | Busca pelea con su peor rival |
| Solitario | Desaparece 2 días |
| Juerguista | Se emborracha: no sale 1 día, deja una deuda en la taberna |
| Nostálgico | Pasa el día junto al círculo "por si se abre" (escena) |
| Entendido | Se convence de que es "el elegido" y sale a buscar su clase oculta (misión solo) |
| Resto | Se encierra 1 día |

**Templarse** (15 % al llegar a 100): gana el título temporal **Templado** por 5 días de juego (+2 pp, estrés máximo 60). Es la sorpresa buena que hace que no siempre se espere lo peor.

### 4.4 Heridos
Una Derrota con el Protector en el grupo, una crisis del Diligente o un 30 % de las Derrotas dejan al NPC **herido**: no sale durante 1 día de juego (½ con enfermería). Sirve para que la enfermería tenga sentido (`construcciones.md`).

---

## 5. Plantillas de partes de misión

### 5.1 Cómo se arma un parte
- Cada misión resuelta produce **un parte de 1 o 2 líneas**: una **línea principal** (por resultado) y, con 50 % de probabilidad, una **línea de color** (rasgo, relación, botín, jefe, vigía).
- Los momentos importantes (ascenso, caída, item Legendario o Mítico, crisis) **siempre** tienen línea propia y ocupan el lugar de la de color.
- No se repite una plantilla usada en los últimos 30 partes del gremio.
- Pensadas para **leerse en voz alta** en un stream: frases cortas, sujeto al principio, el nombre del viewer en las primeras palabras.

### 5.2 Huecos
| Hueco | Qué pone | Ejemplo |
|---|---|---|
| `{A}`, `{B}` | Nombre de aventurero del protagonista y de otro del grupo | Mirta, xXDarkoXx |
| `{G}` | Todo el grupo, con "y" al final | Mirta, Paco y Lu |
| `{M}` | Nombre de la mazmorra | la Bodega de los Tres Barriles |
| `{un_E}`, `{el_E}`, `{Es}`, `{los_Es}` | Enemigo con artículo, en singular y plural (cada especie guarda sus formas: género y plural) | un lobo / el lobo / lobos / los lobos |
| `{J}` | Jefe con nombre | Vela Tres Colas |
| `{W}`, `{R}` | Nombre del arma y su rareza | Sable de la Ceniza, Raro |
| `{N}`, `{K}` | Nivel y rango nuevos | 12, E |
| `{P}` | Paga por cabeza | 1 p 20 c |
| `{X}` | Recurso destacado | Colmillo curvo |
| `{V}` | Nombre del vigía de la Corona | el vigía Ordaz |
| `{o\|a}` | Concordancia de género, solo donde no se puede evitar | cansad{o\|a} |

Regla de escritura: **evitar adjetivos con género sobre `{A}`**; casi todas las plantillas lo logran. El marcador `{o|a}` se resuelve con el dato de género del NPC (y con "e" o la forma neutra si no lo tiene).

### 5.3 Éxito (`exito`) — 18
- `EX01` {G} volvieron de {M} sin un rasguño y con el contrato cumplido.
- `EX02` {M} quedó sellada. {A} trae el informe; los demás traen hambre.
- `EX03` Misión cumplida en {M}. Cobran {P} cada uno y nadie pregunta por las abolladuras.
- `EX04` {G} limpiaron {M} en tiempo récord. El vigía no lo va a creer.
- `EX05` {A} selló el núcleo de {M} mientras {B} cubría la puerta. Trabajo limpio.
- `EX06` {Es} de {M} ya no van a molestar a nadie. {G} vuelven a cobrar.
- `EX07` {G} entraron a {M} a las apuradas y salieron igual de apurados, pero con el núcleo sellado.
- `EX08` Contrato cumplido. {A} dice que fue fácil; {B} dice que no.
- `EX09` {M}: sellada. Bajas: ninguna. Orgullo: excesivo.
- `EX10` {G} sacaron a {los_Es} de {M} a fuerza de paciencia y pociones.
- `EX11` Otro núcleo menos para el Rey Demonio, cortesía de {G}.
- `EX12` {A} volvió de {M} con el contrato firmado y una historia que nadie pidió.
- `EX13` {G} cumplieron en {M}. El tablón tiene un papel menos y la taberna, cuatro clientes más.
- `EX14` Por los pelos: {G} sellaron {M} con la última poción.
- `EX15` Por los pelos: {A} terminó el trabajo con medio escudo y la mitad del ánimo.
- `EX16` Ganaron, pero {M} se defendió bien: {G} vuelven en silencio.
- `EX17` {A} entró a {M} solo y salió con el núcleo sellado. Nadie le va a decir que fue imprudente; ya se lo dicen las vendas.
- `EX18` Escolta cumplida: la carga llegó entera y {A} jura que el carro tenía mala voluntad.

### 5.4 Fracaso (`fracaso`) — 12
- `FR01` {G} no pudieron con {M}. Vuelven sin paga, pero vuelven.
- `FR02` {M} ganó esta vez. {A} ya está planeando la revancha.
- `FR03` Retirada ordenada de {M}. {B} insiste en que fue "estratégica".
- `FR04` {Es} eran más de los que decía el informe. {G} hicieron bien en volver.
- `FR05` {G} llegaron hasta la mitad de {M} y se les acabaron las pociones antes que los {Es}.
- `FR06` Sin contrato y sin gloria: {M} sigue abierta.
- `FR07` {A} volvió de {M} con la placa, el arma y nada más. A veces alcanza.
- `FR08` La puerta del núcleo de {M} no se abrió para {G}. Mañana será otro día.
- `FR09` {G} se perdieron en {M}. Literalmente. Encontraron la salida a la hora de la cena.
- `FR10` {M} sigue latiendo. {G}, también. Es lo importante.
- `FR11` Escolta fallida: el carro llegó, pero vacío. {A} no quiere hablar del tema.
- `FR12` Fracaso en {M}. El único que salió ganando fue {el_E} que se quedó con la merienda de {A}.

### 5.5 Derrota con pérdida de arma (`derrota`) — 10
- `DE01` {A} volvió de {M} sin {W}. {El_E} que se la quedó tiene ahora un juguete nuevo.
- `DE02` Derrota en {M}. {W} de {A} quedó allí, clavada en algo que todavía se mueve.
- `DE03` {G} salieron corriendo de {M}. {A} dejó atrás {W}; el orgullo, también.
- `DE04` {A} perdió {W} en {M}. Dice que la va a recuperar. El tablón dice que hay un contrato de rescate.
- `DE05` Mala jornada: {G} vuelven heridos y {A}, sin arma. {W} se quedó en {M}.
- `DE06` {Los_Es} de {M} sumaron a su colección {W}. Era de {A}.
- `DE07` {A} soltó {W} para cargar a {B} hasta la salida. Buen cambio.
- `DE08` {M} se cobró su precio: {W}. {A} vuelve con las manos vacías y la cabeza baja.
- `DE09` Derrota. {A} llegó al gremio con la vaina vacía y una mirada que nadie se anima a comentar.
- `DE10` {W} ya no es de {A}. Ahora es parte de la historia de {M}, y quien la encuentre sabrá de quién era.

### 5.6 Caída (`caida`) — 6
Tono sobrio, sin chistes.
- `CA01` {A} no volvió de {M}. Su nombre va al muro de caídos.
- `CA02` {G} vuelven con una placa que no es suya. {A} cayó en {M}.
- `CA03` {A} cayó en {M} cubriendo la retirada de {B}. {B} trae su placa.
- `CA04` El gremio enciende una vela por {A}, que cayó frente a {J}.
- `CA05` {A} se quedó en {M}. Los demás volvieron porque se quedó.
- `CA06` Caído en {M}: {A}, rango {K}, nivel {N}. El muro tiene un nombre más.

### 5.7 Botín (`botin`) — 12
- `BO01` {A} encontró {W} en un cofre de {M}. Rareza sin tasar; ánimo por las nubes.
- `BO02` La sala secreta de {M} existía. {A} tenía razón y no lo va a dejar pasar.
- `BO03` {G} traen {X} para el almacén del gremio y {W} para la tasación.
- `BO04` {A} le sacó {W} de las manos a {el_E} que la usaba. Ahora tiene historia.
- `BO05` Cofre trampa en {M}: mordió a {A}. El cofre de al lado sí tenía {W}.
- `BO06` {A} jura que {W} brilla. El tasador dirá si es verdad o si es la lámpara.
- `BO07` Botín modesto en {M}: monedas sueltas, {X} y una bota sin par.
- `BO08` {A} encontró un plano en la sala secreta de {M}. Los herreros ya preguntan.
- `BO09` ¡{W}, de rareza {R}! {A} todavía no lo puede creer. El tasador tampoco.
- `BO10` {G} vuelven cargados: {X}, monedas y {W}. El almacén suspira.
- `BO11` El trofeo de {J} vuelve con {G}. Va a quedar muy bien en la pared.
- `BO12` {A} trajo {W}. Dice que se la regaló {el_E}. Nadie le cree.

### 5.8 Ascenso (`ascenso`) — 8
- `AS01` ¡{A} superó el examen del Registro! Placa nueva: rango {K}.
- `AS02` {A} vuelve de {M} con rango {K}. La recepcionista ya está grabando la placa.
- `AS03` Ascenso: {A} es rango {K}. {B} acompañó y se lleva el título de mentor.
- `AS04` {G} aprobaron la misión de ascenso. La taberna invita (el Jefe paga).
- `AS05` {A} ya no es un novato: rango {K}. Las bromas de la taberna tendrán que cambiar.
- `AS06` El cristal brilló para {A}: rango {K}. Alguien en el gremio suspira de envidia.
- `AS07` {A} superó el examen a la segunda. La placa de {K} pesa distinto cuando costó.
- `AS08` {A} asciende a {K} y elige su vía. El camino del alma se abre.

### 5.9 Subida de nivel (`nivel`) — 6
- `NI01` {A} llegó al nivel {N}.
- `NI02` Nivel {N} para {A}. La ventana de estado no deja de brillar.
- `NI03` {A} sube a nivel {N} y ya está mirando el siguiente.
- `NI04` {A} y {B} suben de nivel en la misma misión. Se lo van a recordar mutuamente.
- `NI05` Nivel {N}: {A} siente que ya puede con {Es}. No es cierto todavía.
- `NI06` {A} alcanzó el nivel {N} y desbloqueó una habilidad nueva. Va a querer probarla en alguien.

### 5.10 El vigía se equivocó (`vigia`) — 5
- `VI01` El informe de {V} decía "fácil". {G} tienen opiniones distintas.
- `VI02` {V} anunció un jefe en {M}. No había. A {A} le quedaron las ganas de pegarle a alguien.
- `VI03` {V} no anunció a {J}. {J} se presentó solo.
- `VI04` La dificultad de {M} era mucho menor de lo que dijo {V}. {G} cobran de más y no se quejan.
- `VI05` {G} volvieron con un mensaje para {V}: "Contá de nuevo a los {Es}".

### 5.11 Jefe con nombre (`jefe`) — 6
- `JE01` {J} cayó ante {G}. Su nombre queda en la historia de lo que dejó.
- `JE02` {A} le dio el último golpe a {J}. El gremio ya le busca lugar al trofeo.
- `JE03` {J} se rindió ante {G} y suplicó. {A} lo dejó ir; la taberna discute si hizo bien.
- `JE04` {J} pegaba fuerte, pero {G} pegaban más seguido.
- `JE05` {J} huyó a la mitad de la pelea. {G} sellaron el núcleo igual, pero {J} sigue por ahí.
- `JE06` {G} vencieron a {J}. {A} dice que fue un duelo justo; {J} no opina.

### 5.12 Momentos por rasgo (`rasgo`) — 56
Dos por rasgo. Se usan como línea de color cuando el rasgo actuó en la misión.

| Rasgo | Plantilla 1 | Plantilla 2 |
|---|---|---|
| Cobarde | `RA01` {A} se escondió detrás de un barril en la primera sala. El barril aguantó bien. | `RA02` {A} huyó de {el_E}, tropezó con otro y ganó la pelea sin querer. |
| Temerario | `RA03` {A} entró a la sala del jefe sin esperar a nadie. Funcionó, esta vez. | `RA04` {A} abrió la puerta equivocada a propósito. Encontró la sala secreta y tres {Es}. |
| Codicioso | `RA05` {A} contó las monedas del cofre dos veces antes de repartir. Salieron menos la segunda vez. | `RA06` {W} desapareció del botín común. {A} no sabe nada. {A} silba. |
| Leal | `RA07` {A} se quedó con {B} hasta el final, aunque la puerta de salida estaba abierta. | `RA08` {A} defendió el nombre del gremio ante {Es} que no entendieron nada. |
| Supersticioso | `RA09` {A} se negó a entrar a {M} con el pie izquierdo. Tardaron diez minutos más. | `RA10` {A} dejó una moneda en la puerta del núcleo "para que no se enoje". Se selló sin protestar. |
| Glotón | `RA11` {A} se comió el pan de viaje de todo el grupo antes de la segunda sala. | `RA12` {A} quería llevarse la carne de {el_E} "para probarla". El almacén dice que no. |
| Perezoso | `RA13` {A} se durmió en la sala de descanso. El grupo lo dejó y volvió a buscarlo después. | `RA14` {A} esperó a que los demás terminaran la sala para "no estorbar". |
| Diligente | `RA15` {A} revisó el mapa, las pociones y las correas antes de salir. Dos veces. | `RA16` {A} limpió {M} de punta a punta, incluidas las salas que nadie pidió. |
| Fanfarrón | `RA17` Según {A}, eran cuarenta {Es}. Según los demás, eran seis. | `RA18` {A} cuenta que venció a {J} con una mano. La otra la tenía ocupada saludando. |
| Humilde | `RA19` {A} dio el golpe final a {J} y dijo que fue suerte. No lo fue. | `RA20` {A} le dejó el mejor item a {B}. "Le queda mejor", dijo. |
| Orgulloso | `RA21` {A} se negó a usar una poción "de ese nivel". Después la usó. | `RA22` {A} corrigió al vigía, al recepcionista y a {el_E}, en ese orden. |
| Gruñón | `RA23` {A} se quejó de la humedad, del olor y de los {Es}, y después los venció a todos. | `RA24` {A} dijo que la misión era una pérdida de tiempo. Cobró igual. |
| Optimista | `RA25` "¡Ya casi!", dijo {A} en la primera sala. Lo repitió en las siete siguientes. | `RA26` {A} levantó el ánimo del grupo cuando {Es} los rodearon. Ayudó más que la poción. |
| Agorero | `RA27` {A} predijo una trampa en el pasillo. Había una trampa en el pasillo. | `RA28` {A} anunció que todo saldría mal. No salió mal. {A} no está contento. |
| Curioso | `RA29` {A} tocó la palanca que nadie debía tocar. Se abrió la sala secreta. | `RA30` {A} tocó la palanca que nadie debía tocar. Se abrió el piso. |
| Desconfiado | `RA31` {A} no abrió el cofre. Bien hecho: tenía dientes. | `RA32` {A} revisó el pan del vendedor del gremio por si estaba envenenado. Estaba duro, nada más. |
| Generoso | `RA33` {A} repartió sus pociones antes de la sala del jefe. Se quedó sin ninguna y con tres amigos. | `RA34` {A} pagó la ronda en la taberna con la paga entera. El tabernero lo quiere mucho. |
| Torpe | `RA35` {A} pisó la placa de presión. Las dos placas de presión. | `RA36` {A} se cayó por un agujero y aterrizó encima de {el_E}. Cuenta como victoria. |
| Suertudo | `RA37` {A} tropezó justo cuando {el_E} atacaba. El golpe pasó de largo. | `RA38` {A} abrió un cofre al azar en la oscuridad. Tenía {W}. Claro que sí. |
| Admirador | `RA39` {A} imitó cada movimiento de {B} durante toda la misión. Hasta el estornudo. | `RA40` {A} volvió contando cómo peleó {B}, no cómo peleó {A}. |
| Rencoroso | `RA41` {A} volvió a {M} solo para vencer a {el_E} que le ganó la última vez. Lo logró. | `RA42` {A} lleva la cuenta: con esta, le debe una menos a {M}. |
| Bromista | `RA43` {A} le puso apodos a todos los {Es}. Al final de la sala, el grupo los usaba también. | `RA44` La broma de {A} sobre el casco de {B} no cayó bien. {B} tiene buen brazo. |
| Devoto | `RA45` {A} bendijo el arma de todos antes del jefe. {Los_Es} huesudos no lo agradecieron. | `RA46` {A} rezó a las Siete Lámparas en la puerta del núcleo. Se selló a la primera. |
| Protector | `RA47` {A} se interpuso entre {el_E} y {B}. Ahora {B} le debe una. | `RA48` {A} volvió con todos los golpes del grupo encima, y el grupo, sin ninguno. |
| Solitario | `RA49` {A} se adelantó solo a explorar. Volvió con el mapa y sin decir una palabra. | `RA50` {A} prefería ir solo, y se nota: el grupo ni lo vio pelear. |
| Juerguista | `RA51` {A} salió de resaca. {Los_Es} fueron más silenciosos que el dolor de cabeza. | `RA52` {A} cantó en la sala de descanso. {Los_Es} de la sala siguiente vinieron a quejarse. |
| Nostálgico | `RA53` {A} le explicó a {B} qué es una pizza durante toda la caminata. {B} todavía no entiende. | `RA54` {A} miró la luna de este mundo y dijo que la de allá era más chica. |
| Entendido | `RA55` "Clásico", dijo {A} al ver la sala secreta. "Ahora viene el jefe oculto." No vino. | `RA56` {A} estaba seguro de que {B} era el elegido. {B} no estaba seguro de nada. |

### 5.13 Relaciones (`relacion`) — 14
- `RE01` {A} y {B} pelearon espalda con espalda. Algo cambió entre ellos.
- `RE02` {A} y {B} ya son inseparables. El tablón tendrá que acostumbrarse a verlos juntos.
- `RE03` {A} salvó a {B} en {M}. {B} le debe una, y lo sabe.
- `RE04` {B} saldó su deuda con {A}: le cubrió la espalda frente a {J}.
- `RE05` {A} y {B} discutieron todo el camino de vuelta sobre quién mató a {el_E}.
- `RE06` {A} y {B} son rivales oficiales. El primero en ascender invita.
- `RE07` {A} ascendió antes que {B}. {B} sonríe, pero no con los ojos.
- `RE08` {A} y {B} se negaron a salir juntos otra vez. El Jefe los mandó igual. Fue un viaje largo.
- `RE09` {A} y {B} pelearon en medio de {M}. {Los_Es} esperaron educadamente.
- `RE10` {A} le enseñó a {B} a esquivar a {los_Es}. {B} ahora llama "mentor" a {A}.
- `RE11` Viejos rivales, mismo grupo: {A} y {B} trajeron el doble de botín por pura competencia.
- `RE12` {A} y {B} brindaron en la taberna por la misión. Después por la anterior. Después por todas.
- `RE13` {A} no le perdona a {B} lo del cofre. Y no lo va a olvidar.
- `RE14` Desde que {A} cayó, {B} no es el mismo.

### 5.14 Estrés y crisis (`estres`) — 10
- `ES01` {A} volvió de {M} con la mirada perdida. Necesita un día libre.
- `ES02` {A} huyó en la primera sala. El resto del grupo siguió sin {A}.
- `ES03` {A} salió solo hacia una mazmorra de un rango más, sin avisar. El Jefe se enteró por el vigía.
- `ES04` Falta un item del almacén. {A} tiene una espada nueva. Coincidencias.
- `ES05` {A} renunció al gremio. Dejó la placa en el mostrador y no miró atrás.
- `ES06` {A} pasó el día junto al círculo de invocación. "Por si se abre", dijo.
- `ES07` {A} se gastó toda la paga en la taberna. Hoy no sale nadie de esa mesa.
- `ES08` {A} armó una fiesta en la taberna. Nadie tomó misiones hoy, pero todos sonríen.
- `ES09` Algo se templó en {A}. Volvió de {M} más firme que nunca.
- `ES10` {A} convenció al grupo de volver a mitad de {M}. Nadie se lastimó; nadie cobró.

### 5.15 Viewers del chat (`viewer`) — 5
Para NPC invocados por el chat; refuerzan que el viewer es el protagonista.
- `VW01` Primera misión de {A} y primera victoria. El chat ya lo sabía.
- `VW02` {A} se unió al grupo de {B} desde el chat y volvieron con el contrato cumplido.
- `VW03` {A} llegó por el círculo esta mañana y ya tiene una historia que contar.
- `VW04` {A} defendió el poblado del desborde. Su nombre se canta en la taberna.
- `VW05` {A} volvió de {M} con {W}. Que alguien le avise en el chat.

**Total: 168 plantillas.**

### 5.16 Ejemplos de parte completo
- *Éxito con color de relación*: "{G} cumplieron en la Bodega de los Tres Barriles. El tablón tiene un papel menos y la taberna, cuatro clientes más. / Viejos rivales, mismo grupo: Mirta y xXDarkoXx trajeron el doble de botín por pura competencia."
- *Derrota con momento de rasgo*: "Paco volvió de la Cueva de Goteo sin Hacha del Pantano. El lobo que se la quedó tiene ahora un juguete nuevo. / Paco pisó la placa de presión. Las dos placas de presión."

---

## 6. Frases en el gremio

Burbujas cortas sobre la cabeza del NPC (o línea en el registro) según rasgo y situación. Se muestran al pasar cerca, al volver de una misión o cuando el Jefe lo mira. Máximo 60 caracteres para que entren en una burbuja legible en stream.

### 6.1 Por rasgo
| Rasgo | Al ver el tablón | Al volver con éxito | Al volver mal o Tenso |
|---|---|---|---|
| Cobarde | "¿Alguna sin monstruos?" | "No lo puedo creer. Seguimos vivos." | "Yo dije de volver mañana…" |
| Temerario | "¡La más difícil, por favor!" | "¿Ya? Quiero otra." | "La próxima entro primero." |
| Codicioso | "¿Cuál paga más?" | "Mi parte. Contada." | "Ni para el pan alcanza." |
| Leal | "Lo que el gremio necesite." | "Por el gremio." | "No le fallé al gremio. ¿O sí?" |
| Supersticioso | "Esa no. Tiene mala pinta." | "Te dije que el amuleto funcionaba." | "Alguien silbó adentro. Seguro." |
| Glotón | "¿Alguna cerca de la taberna?" | "¡A comer!" | "Con hambre no se pelea." |
| Perezoso | "Después elijo." | "Ahora sí, una siesta." | "Demasiado esfuerzo." |
| Diligente | "Ya revisé todas. Esta conviene." | "Anotado. Siguiente." | "Tengo que entrenar más." |
| Fanfarrón | "Ninguna está a mi altura." | "¡Otra hazaña para la lista!" | "Hoy me dejé ganar." |
| Humilde | "La que sobre está bien." | "Fue trabajo de todos." | "Hice lo que pude." |
| Orgulloso | "Una de mi rango. Como mínimo." | "Lo esperado." | "No vuelvo a ir con aficionados." |
| Gruñón | "Todas son una porquería." | "Bah. Salió." | "Para qué salgo, digo yo." |
| Optimista | "¡Cualquiera va a salir bien!" | "¡Sabía que podíamos!" | "¡Mañana seguro que sí!" |
| Agorero | "Todas terminan mal. Elijamos una." | "Fue suerte. Ya va a pasar algo." | "Lo vi venir." |
| Curioso | "¿Y esta dónde queda?" | "¡Encontré algo raro!" | "No debí tocar esa palanca." |
| Desconfiado | "¿Quién escribió este informe?" | "Revisá la paga. Dos veces." | "Alguien nos vendió." |
| Generoso | "Elijan ustedes." | "¡La primera ronda la pago yo!" | "Tomá, yo tengo otra poción." |
| Torpe | "Esa. No, esa. Perdón." | "¡Y no rompí nada! Casi nada." | "Me caí. Otra vez." |
| Suertudo | "Cualquiera, total…" | "Ni sé cómo pasó." | "Raro. Siempre me sale bien." |
| Admirador | "¿Cuál tomó {ídolo}?" | "¿Me viste, {ídolo}?" | "{ídolo} no habría fallado." |
| Rencoroso | "Esa mazmorra me debe una." | "Una menos en la cuenta." | "Esto no se olvida." |
| Bromista | "¿Hay una de cazar slimes con cuchara?" | "¡Cinco estrellas, volvería!" | "Bueno, la próxima con casco." |
| Devoto | "Que las Lámparas nos guíen." | "Gracias a las Siete." | "Hay que rezar más." |
| Protector | "¿Quién necesita compañía?" | "Volvimos todos. Eso cuenta." | "Debí cubrirlos mejor." |
| Solitario | "…" | "Bien." | "Sola/o salía mejor." (usa `{o\|a}`) |
| Juerguista | "¿Después vamos a la taberna?" | "¡Esto se festeja!" | "Esto se ahoga en cerveza." |
| Nostálgico | "En mi mundo esto era un videojuego." | "Si me vieran en casa…" | "Extraño mi cama." |
| Entendido | "Clásico. Esta tiene evento oculto." | "Lo dije: ruta correcta." | "Esto no pasaba en la novela." |

### 6.2 Generales (cualquier rasgo)
- Al ascender: "¡Rango {K}!", "Placa nueva, vida nueva."
- Al ver el muro de caídos: "Descansá, {caído}.", "Le debo una vela."
- Al recibir un rechazo del Jefe: "¿Cómo que no?", "Bueno, otra vez será."
- Al recibir el día libre: "¿En serio? ¡Gracias!", "No sé qué hacer con tanto tiempo."
- Al llegar por el círculo (invocado): "¿Dónde estoy?", "¿Esto es…? ¡Esto es un isekai!", "¿Alguien vio mi celular?"

---

## 7. El muro de caídos

### 7.1 Qué es
Una pared del gremio (construcción barata de rango F, ver `construcciones.md`) con una placa por cada aventurero caído en una misión de ese gremio. Dentro del mundo, el custodio bendice las velas que se ponen allí (`mundo_y_lore.md` §10.2).

### 7.2 Qué guarda cada placa
| Campo | Ejemplo |
|---|---|
| Nombre de aventurero | Mirta |
| Clase y vía | Ladrón · Filo |
| Rango y nivel | E · 24 |
| Dónde y frente a qué | la Cueva de Goteo, frente a Vela Tres Colas |
| Fecha (día de juego) | día 37 |
| Rasgos | Temeraria, Generosa |
| Epitafio generado | por su rasgo principal (§7.3) |
| Arma que llevaba | Sable de la Ceniza (enlace a la misión de rescate, si sigue abierta) |
| Velas | contador; quién puso cada una |
| Origen | invocado por el chat de *viewer* (si lo fue) |

### 7.3 Epitafios por rasgo (ejemplos)
- Cobarde: "Tuvo miedo y fue igual."
- Temerario: "Entró primero. Siempre."
- Leal: "No dejó a nadie atrás."
- Generoso: "Siempre tenía una poción para vos."
- Glotón: "Que haya buena mesa del otro lado."
- Bromista: "Ni la mazmorra pudo con su humor."
- Nostálgico: "Ojalá haya vuelto a casa."
- Resto: "Cayó en {M}. No lo olvidamos."

### 7.4 Qué se puede hacer con él
- **Poner una vela** (jugadores: un consumible barato del templo; Jefe: gratis una vez por día). Cuenta para la clase oculta Velador (`clases_ocultas.md` §3.8).
- **Grabar la placa** en un material mejor (sumidero de dinero del Jefe; decoración con Ambiente, ver `construcciones.md`).
- **Leer el muro**: lista de los caídos con su parte final. Es contenido de stream (una pausa seria en medio del humor).

### 7.5 La muerte de los NPC de viewers
Problema: que el NPC de un viewer muera para siempre puede caer mal en el chat. Propuesta:
- Los **NPC del gremio** (sin dueño) pueden caer de verdad: 15 % de las Derrotas, ×0,5 con un Protector en el grupo, ×0,5 con enfermería.
- Los **NPC de viewers** quedan **malheridos** (no salen durante 1 día de juego) en vez de caer, salvo en **desbordes y eventos de temporada**, donde sí pueden caer.
- Un viewer cuyo NPC cayó puede volver a invocar: el nuevo NPC llega con el mismo nombre y "II" ("xXDarkoXx II"), **hereda la afinidad del muro** (los amigos del caído lo reciben bien) y una línea en su ventana: "Heredero de un nombre en el muro". Material de stream.

---

## 8. Formato de datos

Tres archivos (JSON o tabla CSV exportable), con textos en tablas de traducción (decidido): el dato guarda **claves**, no frases.

### 8.1 `rasgos.json`
```json
{
  "id": "coward",
  "nameKey": "trait.coward.name",
  "descKey": "trait.coward.desc",
  "mods": { "success": -2, "defeatMul": 0.5, "abandon": 0.15, "stressMul": 1.3,
            "obedienceStay": 1.0, "refuseAboveRank": 0.5 },
  "clashes": ["reckless", "proud"],
  "likes": ["protector", "doomsayer"],
  "excludes": ["reckless"],
  "crisis": "flee_first_room",
  "epitaphKey": "trait.coward.epitaph",
  "weight": 1.0
}
```
Campos de `mods` (todos opcionales, valor neutro si faltan): `success` (pp), `defeatMul`, `lootMul`, `secretMul`, `abandon`, `obedience`, `obedienceStay`, `stressMul`, `affinityMul`, `restMul`, `attachment`, `refuseAboveRank`, `refuseBelowRank`, `conditional` (lista de `{when, success}` para casos como "contra esqueletos" o "grupo ≤ 2").

### 8.2 `plantillas_parte.json`
```json
{
  "id": "RA29",
  "situation": "trait",
  "trait": "curious",
  "relation": null,
  "result": ["success", "failure"],
  "missionTypes": ["dungeon"],
  "needs": ["A"],
  "weight": 1.0,
  "tone": "humor",
  "textKey": "report.RA29"
}
```
- `situation`: `success | success_close | failure | defeat | fall | loot | ascension | level | scout_error | boss | trait | relation | stress | viewer`.
- `needs`: los huecos que la plantilla usa; el generador solo la elige si tiene todos los datos (sin `{J}` no hay plantillas de jefe).
- `tone`: `humor | neutral | serious`; las caídas solo usan `serious`.
- `result` y `missionTypes` filtran (una plantilla de escolta no aparece en una mazmorra).

### 8.3 `frases_gremio.json`
```json
{ "trait": "glutton", "moment": "board", "textKey": "bark.glutton.board.1", "maxChars": 60 }
```
`moment`: `board | return_ok | return_bad | stressed | ascension | wall | rejected | day_off | arrival`.

### 8.4 Formas de los enemigos (para `{un_E}`, `{los_Es}`…)
Cada especie y cada jefe guarda sus formas en la tabla de traducción: `enemy.wolf.indef = "un lobo"`, `enemy.wolf.def = "el lobo"`, `enemy.wolf.plural = "lobos"`, `enemy.wolf.defPlural = "los lobos"`, y la versión con mayúscula inicial se resuelve por código. En inglés bastan dos formas; en español, cuatro. Un modificador visible ("goblin rojo") se arma con una pieza de adjetivo que también concuerda (`enemy.mod.red.m/f`).

### 8.5 Algoritmo del parte (resumen)
1. Situación principal según el resultado y los hitos (ascenso, caída, item de rareza alta).
2. Filtrar plantillas por situación, tipo de misión y huecos disponibles; quitar las usadas en los últimos 30 partes.
3. Elegir por peso.
4. Con 50 % (100 % si hubo un momento de rasgo, relación o crisis), sumar una línea de color con el mismo procedimiento.
5. Resolver huecos y concordancias; guardar el parte con la misión (el registro, `interfaz.md` §10).

---

## 9. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | Catálogo de 28 rasgos, 2-3 por aventurero, efecto total de rasgos y relaciones con tope ±8 pp | **Aceptar.** Los rasgos dan momentos sin que manden sobre el poder del grupo. |
| 2 | ¿Rasgos isekai propios (Nostálgico, Entendido)? | **Sí.** Son los que más se notan como "este juego" y dan humor del género sin copiar obras. |
| 3 | Rasgos de los viewers fijos por nombre de usuario | **Sí.** Identidad estable entre gremios y sin comandos nuevos. |
| 4 | Apego al gremio como medida de que un NPC se va (en lugar de "felicidad") | **Sí.** Convierte rechazos, días libres, taberna y dormitorios en decisiones del Jefe. |
| 5 | Relaciones con afinidad −100 a 100 y deudas | **Aceptar** con los umbrales de §3.1. |
| 6 | Estrés solo para NPC, con crisis por rasgo y 15 % de templarse | **Sí** (confirma lo propuesto en DISENO.md). |
| 7 | ¿Los NPC de viewers pueden morir? | **Solo en desbordes y eventos de temporada**; en misiones normales quedan malheridos. Al volver a invocar, heredan nombre con "II". |
| 8 | Parte de 1-2 líneas, sin repetir las últimas 30 plantillas | **Sí.** Lo bastante corto para leer en voz alta. |
| 9 | Textos por clave desde el inicio, con formas de enemigo y marcador de género | **Sí.** Lo exige la decisión de traducción y evita reescribir. |

### Observaciones
- **Género gramatical**: el español obliga a concordar con el aventurero y con el enemigo. Las plantillas evitan adjetivos sobre `{A}`, pero algunas frases de rasgo lo necesitan ("Temeraria" en el muro). Hace falta un dato de género por NPC (o neutro) y que cada nombre de rasgo tenga sus formas. Es lógica barata, pero hay que decidirlo antes de escribir más textos.
- **Voseo**: las frases usan voseo rioplatense en algunos lugares ("tomá", "contá"). Si el juego sale en español neutro, hay que reescribir esas líneas (unas 10). Conviene decidir la variante ahora.
- **Rasgos que tocan la economía** (Glotón y Juerguista gastan en la taberna, Devoto dona al templo, Codicioso roba del almacén): son flujos chicos, pero entran en el balance de `economia.md`. El robo del Codicioso es un sumidero nuevo para el Jefe; si molesta, se cambia por "pide aumento".
- **Admirador con usuarios reales**: un NPC de viewer que "idolatra" al de otro viewer es divertido; un rasgo romántico no lo sería (nombres de personas reales), por eso no hay rasgo de enamoramiento.
- **Obediencia**: hoy el prototipo solo tiene aprobar o rechazar. "Recomendar no ir", "asignar" y "día libre" son acciones nuevas del Jefe que hay que sumar a la interfaz (`interfaz.md` §7.2).
- **Costo**: cero arte. Lo caro es escribir y traducir: 168 plantillas + unas 95 frases + epitafios ≈ 280 textos, unas 3.800 palabras por idioma.
