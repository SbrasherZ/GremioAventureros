> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Enemigos de los tiers F y E

Se apoya en DISENO.md (Enemigos, Combate, Estados, Curva de niveles) y en HABILIDADES.md (potencia, estados, control sobre jefes). Los nombres de criaturas son genéricos del género; los de jefes y recursos son propios.

Contenido:
1. Cómo se arma un enemigo
2. Especies del tier F
3. Especies del tier E
4. Catálogo de modificadores
5. Reglas de combinación y combinaciones prohibidas
6. Experiencia: por especie, por modificador y cuenta por nivel
7. Jefes
8. Botín y recursos con nombre
9. Animación: costo total
10. Decisiones para el autor y observaciones

---

## 1. Cómo se arma un enemigo

Igual que un arma: **especie + modificadores**, todo a partir de una semilla.

```
Enemigo = especie (cuerpo, esqueleto de animación, comportamiento base, ataques)
        + 0 a 2 modificadores de rasgo (cómo pelea)
        + 0 a 1 elemento (qué daño hace y qué resiste)
        + arma portada (solo humanoides; cambia ataques y combos)
        + rol opcional (alfa, jefe)
```

- La **especie** define el esqueleto de animación, la vida base, el moveset y lo que enseña.
- Cada **modificador** toca reglas del comportamiento (cuándo ataca, cuándo huye, si bloquea) y números. El color o un accesorio solo sirven para que el jugador **lea** el modificador antes de pelear; nunca es lo único que cambia.
- La **experiencia es el costo de amenaza**: el generador de mazmorras tiene un presupuesto de amenaza por sala y compra enemigos con él; lo que cuesta un enemigo es exactamente la experiencia que da. Así la dificultad de la mazmorra y la experiencia que paga quedan atadas sin otra tabla.

### 1.1 Unidades
- **Vida**: en "golpes básicos" de un personaje de su tier con arma común (lo que se lee en una prueba). Al nivel medio del tier.
- **Daño**: en % de la vida de un personaje con Constitución media del mismo tier. Un golpe de enemigo F común quita 8-12 %; un pesado, 20-25 %.
- **Aviso**: tiempo entre el gesto (telegrafía) y el impacto. Ritmo medio: 0,5-0,8 s en F, 0,4-0,7 s en E. Los ataques **imbloqueables** brillan en rojo y no se pueden parar con parry; solo esquivar.

### 1.2 Herramientas defensivas de los enemigos
Los enemigos usan las mismas que el jugador (decidido). Reglas para que se lea:
- **Bloqueo**: solo con escudo o con el rasgo Acorazado (frontal). Se rompe con pesado cargado o por la espalda.
- **Parry**: solo contra ataques **pesados** (a los básicos repetidos se bloquea o se aparta); solo humanoides con arma, y solo si la especie o un rasgo lo permite. Antes de un parry enemigo hay un destello en el arma de 0,3 s; si el jugador ataca dentro de esa ventana, queda abierto 0,8 s. Un parry enemigo nunca encadena otro durante 4 s.
- **Esquive**: lobos y rasgo Ágil. Un salto lateral con un enfriamiento de 3 s mínimo.

---

## 2. Especies del tier F

Cinco especies. Cada una enseña una herramienta del combate, en el orden en que un jugador nuevo las necesita.

| Especie | Comportamiento | Ataques | Vida | Enseña | Animación |
|---|---|---|---|---|---|
| **Slime** | Se acerca saltando, lento. Varios a la vez. Se divide en dos chicos al morir si es grande | Salto encima (aviso 0,8 s, 10 %); escupitajo de gel a 6 m que deja el suelo pegajoso (−30 % movimiento 3 s) | 3 | Atacar y retirarse; leer un aviso largo; no pararse en charcos | **Casi nula**: deformación por código (estirar y aplastar). Sin esqueleto |
| **Goblin** | En grupos de 3-6. Rodea al jugador; uno distrae de frente mientras otro busca la espalda. Grita para avisar a otros | Según arma portada (ver §4.3). Sin arma: zarpazo doble (2 × 8 %) | 4 | Que la posición importa; no dejarse rodear; prioridad (matar al chamán primero) | **Humanoide chico**: reusa los clips del jugador redirigidos (retarget) más 3 propios: grito, agacharse, huir |
| **Lobo** | Manada de 3-5. Circulan alrededor; atacan de a uno por turnos desde los flancos. Esquivan hacia los lados | Mordisco con salto (aviso 0,5 s, 12 %); mordisco que aplica Sangrado si el jugador está de espaldas | 4 | Esquivar en el momento; que la amenaza viene de los costados; mirar alrededor | **Cuadrúpedo**: correr, trotar en círculo, saltar-morder, esquive lateral, aullar, morir (6 clips) |
| **Jabalí espinoso** | Solo o en pareja. Escarba y embiste en línea recta; si falla, se queda trabado 1,5 s contra la pared | Embestida (aviso 0,8 s con escarbado, 25 %, empuja; **imbloqueable**); colmillazo corto (10 %) | 7 | Esquivar de costado y castigar la ventana; que hay ataques que no se bloquean | **Cuadrúpedo**: reusa el esqueleto del lobo con proporciones distintas + escarbar y quedar trabado (2 clips propios) |
| **Seta escupidora** | Fija en el suelo, en grupos de 2-3 detrás de otros enemigos. Se esconde (inmune) si el jugador está a menos de 2 m durante 1 s | Escupe esporas a 15 m (8 %, Veneno 1 acumulación); nube de esporas al morir (Veneno en área 2 m) | 3 | Cerrar distancia, prioridad de objetivos, el primer estado negativo y su cura | **Mínima**: 3 clips (escupir, esconderse, salir); sin desplazamiento |

**Por qué cinco y no tres** (DISENO.md nombra slimes, goblins y lobos): el jabalí enseña el imbloqueable y la seta el estado negativo y la distancia, dos lecciones que el jugador necesita antes de E. Son los dos más baratos de animar (el jabalí comparte esqueleto con el lobo; la seta no se mueve).

### 2.1 Mezclas típicas de F
- Cueva: slimes + setas.
- Bosque: lobos + jabalíes.
- Campamento: goblins (con 1 chamán y 1 arquero) + lobos domados (rasgo Gregario, ver §4.2).

---

## 3. Especies del tier E

Seis especies. E introduce los humanoides que **usan parry y bloqueo de verdad**, el control y el veneno serio.

| Especie | Comportamiento | Ataques | Vida | Enseña | Animación |
|---|---|---|---|---|---|
| **Hobgoblin** | Soldado. Avanza con escudo levantado; bloquea de frente y se aparta de los básicos repetidos (si el jugador pega 3 básicos seguidos sin variar, bloquea o se aparta); hace parry solo a los pesados. Ordena a los goblins | Según arma; siempre lleva escudo o arma a dos manos. Golpe de escudo (Aturdimiento 0,6 s) | 8 | **Parry y romper guardia**: variar entre básico y pesado, flanquear | **Humanoide medio**: reusa el moveset del jugador (espada y escudo, dos manos) tal cual |
| **Esqueleto** | Se levanta de montones de huesos (emboscada). Lento pero no siente dolor: no se interrumpe con golpes básicos. Se rearma una vez si no se rompe el cráneo (golpe pesado o arma contundente al morir) | Según arma (espada, lanza, arco). Inmune a Veneno y Sangrado; débil a luz y a golpes contundentes | 6 | Que los estados no sirven contra todo; elegir el tipo de golpe; luz del Sanador | **Humanoide**: reusa el moveset del jugador + levantarse y desarmarse (2 clips propios) |
| **Araña tejedora** | Desde el techo o paredes. Teje redes en el suelo (inmovilizan 1,5 s) y ataca a quien queda atrapado. Huye al techo con poca vida | Mordisco (12 %, Veneno 2 acumulaciones); escupe red a 10 m | 5 | Fijarse en el suelo y el techo; curar Veneno; el control enemigo | **Cuadrúpedo de 8 patas**: patas por cinemática inversa (código) + 4 clips (morder, escupir, bajar del hilo, subir) |
| **Hombre lagarto** | Anfibio. Se sumerge en agua o barro y reaparece al costado. Usa lanza; buen alcance. Hace parry al pesado (no al básico): castiga al que carga sin pensar | Lanzazo largo (aviso 0,5 s, 15 %); barrido de cola (empuja, imbloqueable) | 7 | Que el pesado no siempre es la respuesta; pelear en terreno con agua | **Humanoide**: reusa el moveset de lanza + coletazo, sumergirse, emerger (3 clips propios) |
| **Gólem de barro** | Lento y enorme. No esquiva ni bloquea; tiene un núcleo en la espalda que recibe ×2,5 daño. Golpea el suelo en área | Puñetazo (aviso 0,9 s, 30 %); pisotón en área 4 m (aviso 1,2 s, 20 %, Aturdimiento 0,5 s); lanza un trozo de barro a 15 m | 18 | Paciencia, castigar después del golpe grande, coordinar quién lo distrae y quién va a la espalda | **Humanoide pesado**: reusa clips del jugador ralentizados + pisotón y lanzar trozo (2 propios) |
| **Bandido** | Humano. Peleas de igual a igual: usa todas las herramientas (bloqueo, parry, esquive, pociones con 30 % de vida). Rinde la vida a veces (cobarde) y entrega información | Cualquier familia de arma del jugador, con sus combos. Puede lanzar bombas de humo (sigilo 2 s, reposicionarse) | 6 | Pelear contra "otro jugador"; prepara para el PvP y la guerra entre reinos | **Ninguna nueva**: es el modelo y moveset del jugador con otra ropa |

Además, en E aparecen **especies de F veteranas**: misma especie con +1 modificador obligatorio y ×1,5 de vida y experiencia (lobos cenicientos, slimes ácidos). Mantienen familiar el mundo sin arte nuevo.

**Bandido** es el enemigo más barato del juego (cero arte) y el más valioso: escoltas, infiltración y guerra lo necesitan (ver `mazmorras_y_misiones.md`).

---

## 4. Catálogo de modificadores

### 4.1 Elemento
Uno como máximo. Da: resistencia a su elemento, debilidad al opuesto, ataques de ese elemento y **un cambio de conducta**.

| Elemento | Resiste (−50 %) | Débil (+50 %) | Cambio de conducta | Estado que aplica | Experiencia |
|---|---|---|---|---|---|
| Fuego | fuego | hielo | Más agresivo: acorta 20 % sus pausas entre ataques. Deja brasas al saltar o morir (zona de Quemadura 3 s) | Quemadura | +20 % |
| Hielo | hielo | fuego | Más lento (−15 % movimiento) pero sus golpes congelan; prefiere aguantar en el sitio | Congelación | +20 % |
| Rayo | rayo | naturaleza | Ataques más rápidos (aviso −0,1 s); al morir descarga a 3 m | Electrocución | +25 % |
| Naturaleza | naturaleza | fuego | Se regenera 2 %/s sobre hierba o tierra; huye hacia la vegetación | Veneno | +20 % |
| Oscuridad (solo E) | oscuridad | luz | Se vuelve semitransparente fuera del combate; primer golpe desde sigilo | Maldición | +30 % |
| Luz (solo jefes) | luz | oscuridad | — | — | — |

Opuestos para la debilidad: fuego/hielo, rayo/naturaleza, luz/oscuridad.

### 4.2 Rasgos
Cada rasgo cambia **reglas del comportamiento**. Los números se suman sobre la especie.

| Rasgo | Efecto concreto | Cómo se lee | Tier | Experiencia |
|---|---|---|---|---|
| **Ágil** | +25 % movimiento, gana esquive lateral (enfriamiento 3 s), −20 % vida | Más delgado, se mueve a saltos | F | +25 % |
| **Acorazado** | Bloquea de frente siempre que no ataca (absorbe 80 %); −20 % movimiento; +40 % vida. Por la espalda recibe +30 % | Placas o caparazón | F | +40 % |
| **Cobarde** | Bajo 40 % de vida huye y grita: atrae a 1-2 enemigos de la sala siguiente. Si no lo alcanzan, vuelve con ellos | Mira hacia atrás, orejas bajas | F | +10 % |
| **Furioso** | Bajo 50 % de vida: +30 % daño, ataques sin pausa, deja de bloquear y esquivar | Ojos rojos al bajar de vida | F | +25 % |
| **Gregario** | Cuantos más de su especie cerca (8 m), +5 % daño cada uno (máx. +20 %). Ataca en pinza | Marcas de clan iguales | F | +15 % |
| **Alfa** (rol) | Uno por grupo. Mientras vive, los demás no huyen y coordinan ataques (dos a la vez). Al morir, los demás pasan a Cobardes | Tamaño ×1,2, cicatriz | F | +60 % |
| **Gigante** | Tamaño ×1,4, +80 % vida, +40 % daño, golpes con área 2 m; −20 % velocidad de ataque. No esquiva | Tamaño | F (solo slime y jabalí), E | +70 % |
| **Emboscador** | Empieza oculto (bajo tierra, techo, montón de huesos). Primer ataque desde sigilo +50 % | Se ve una pista en el suelo si se mira con atención | F | +20 % |
| **Explosivo** | Al morir estalla a 3 m (15 %, empuja) tras 1 s de aviso | Hinchado, brilla al morir | F (slime), E | +15 % |
| **Astuto** | Hace finta: amaga un ataque y lo retrasa 0,4 s (castiga el parry anticipado). Suma **+15 de pericia** y fintas propias (ver `ia_enemigos.md`); no cambia la regla de parry (solo a pesados) | Mirada fija, se mueve de costado | E | +35 % |
| **Venenoso** | Sus golpes aplican Veneno (1 acumulación) | Color verdoso, goteo | F | +15 % |
| **Regenerativo** | Recupera 3 %/s si no recibe daño en 3 s. Fuego y Sangrado lo cortan | Heridas que se cierran | E | +30 % |
| **Veterano** (solo especies F en E) | +50 % vida, −0,1 s de aviso, gana un rasgo extra | Cicatrices | E | +50 % |

### 4.3 Arma portada (solo humanoides)
Cambia los ataques y el combo. El arma es la del juego (familias de armas procedurales): se ve la misma espada que el jugador puede encontrar, y **puede caer** como botín (ver §8).

| Arma | Ataques y combo | Qué obliga a hacer al jugador | Experiencia |
|---|---|---|---|
| Garrote | Golpe vertical (pesado, rompe bloqueo del jugador 50 %); combo **Machaque**: 2 verticales | No bloquear: esquivar | +0 % |
| Daga | Cadena de 3 rápidos (6 % c/u, Sangrado al tercero); combo **Remolino**: 3 + paso atrás | Parry a la cadena o salir | +10 % |
| Lanza | Estocada a 3 m; combo **Barrera**: 2 estocadas + barrido (empuja) | Entrar por el costado | +15 % |
| Espada y escudo | Bloquea; combo **Escudo y filo**: golpe de escudo (Aturdimiento 0,6 s) + tajo | Romper guardia con pesado o flanquear | +20 % |
| Arco | Dispara desde 15-25 m; se aleja si el jugador se acerca; combo **Doble flecha** | Prioridad, usar cobertura | +15 % |
| Bastón de chamán | Lanza dardo de su elemento a 15 m (si no tiene, físico); cada 10 s cura a un aliado 20 % o da Fortaleza a 3; preparación 1,2 s visible | Interrumpir (Palma, Electrocución, Daga) | +30 % |
| Dos manos (E) | Pesado encadenado de 2, aviso largo; pisa fuerte (empuja) | Esquivar y castigar | +20 % |

**Combos como datos**: un combo es una lista de pasos `(clip del moveset, retraso, daño, efecto)`. Un combo nuevo no pide animación: reordena clips que el humanoide ya tiene. El generador puede crear combos por semilla dentro de reglas: máximo 4 pasos, al menos 0,4 s de pausa final, como mucho 1 imbloqueable por combo.

---

## 5. Reglas de combinación

### 5.1 Cuántos modificadores
| Tier | Rasgos | Elemento | Probabilidad de enemigo sin modificadores (dificultad 1,0) |
|---|---|---|---|
| F | 0-1 (0-2 en jefes y alfas) | 0-1 | 65 % |
| E | 0-2 (0-3 en jefes) | 0-1 | 40 % |

La dificultad propia de la mazmorra (0,8-1,3) mueve estas probabilidades (ver `mazmorras_y_misiones.md` §4).

### 5.2 Regla de lectura
**En un mismo grupo, todos los enemigos de una especie comparten los mismos modificadores**, salvo el alfa y el jefe. Así el jugador aprende "estos goblins rojos son furiosos" en el primero y lo aplica al resto. Es también lo que hace que la variación se sienta como un **tipo** de enemigo y no como ruido.

### 5.3 Combinaciones prohibidas
| Combinación | Por qué |
|---|---|
| Ágil + Acorazado | Se contradicen (rápido y pesado); anula la lectura |
| Ágil + Gigante | Ídem |
| Cobarde + Furioso | Huir y enloquecer bajo el mismo umbral de vida |
| Cobarde + Alfa | El alfa sostiene la moral |
| Emboscador + Gigante | No hay dónde esconderlo; además es injusto (golpe enorme sin aviso) |
| Explosivo + Regenerativo | Vuelve inútil matarlo rápido o lento |
| Regenerativo + Acorazado (en F) | Demasiado largo de matar para el tier |
| Arma portada en no humanoides | Sin esqueleto para usarla |
| Slime con Astuto, Gregario o parry | No tiene cara ni manos: no se lee |
| Seta con Ágil, Cobarde o Emboscador | No se mueve |
| Esqueleto con Venenoso, Regenerativo o Cobarde | No tiene sangre ni miedo |
| Elemento opuesto al bioma (hielo en volcán) | Coherencia del mundo; se permite solo en jefes |
| Dos Alfas en el mismo grupo | Uno por grupo |

Las prohibiciones son una tabla de datos, no código.

---

## 6. Experiencia

### 6.1 Por especie (experiencia fija, nivel medio del tier)
| Tier F | Base | Tier E | Base |
|---|---|---|---|
| Slime | 10 (chico de división: 3) | Hobgoblin | 40 |
| Seta escupidora | 12 | Esqueleto | 32 (+10 si se rompe el cráneo) |
| Goblin | 16 | Araña tejedora | 34 |
| Lobo | 18 | Hombre lagarto | 38 |
| Jabalí espinoso | 22 | Gólem de barro | 55 |
| | | Bandido | 36 |
| | | Especie F veterana | base F × 2,5 |

### 6.2 Con modificadores
`Experiencia = base × (1 + Σ % de modificadores)`, redondeada. Ejemplos:
- Goblin con lanza, Ágil: 16 × (1 + 0,15 + 0,25) = 22.
- Lobo Alfa de fuego: 18 × (1 + 0,60 + 0,20) = 32.
- Hobgoblin Astuto con espada y escudo: 40 × (1 + 0,35 + 0,20) = 62.

**Reparto en grupo**: cada miembro presente en la sala recibe la experiencia completa de cada muerte (sin dividir). La mazmorra ya está pensada para 4; dividir castigaría jugar en grupo, que es lo que el juego quiere.

**Enemigos por debajo del tier**: si un aventurero entra a una misión un rango por debajo, recibe ×0,5 de experiencia. Un rango por encima, ×1,3. Coincide con "más seguro paga menos, más arriesgado paga más".

### 6.3 Curva provisional de F y E
Supuestos (de DISENO.md): F dura 3 h, E 6 h. El nivel 15 es el tope de F: al llenarse la barra se abre la misión de ascenso y la experiencia extra se guarda (hasta el 50 % del nivel siguiente) para aplicarse al ascender a E, que da el nivel 16.

**Experiencia para pasar del nivel n al n+1**:
- F (n = 1 a 14): `250 + 12 × (n − 1)` → de 250 a 406. Total F: **4592**.
- E (n = 16 a 29): `1500 + 25 × (n − 16)` → de 1500 a 1825. Total E: **23 275**.

### 6.4 Cuenta: cuántos enemigos por nivel en F
Mazmorra F media (dificultad 1,0, 12-13 min):
- 22 enemigos; el 35 % con un modificador (media +30 %) → experiencia media por enemigo = 15 × 1,105 ≈ **16,6**.
- Experiencia de enemigos por mazmorra: 22 × 16,6 ≈ 365.
- Jefe en la mitad de las mazmorras F, unos 200 de experiencia → media +100.
- Bono por cumplir el contrato (propuesto): 100 en F, 250 en E.
- **Total por mazmorra F: ~565.**

| Nivel | Experiencia necesaria | Enemigos medios (sin bono ni jefe) | Mazmorras (con todo) |
|---|---|---|---|
| 1 → 2 | 250 | 15 | 0,44 |
| 5 → 6 | 298 | 18 | 0,53 |
| 10 → 11 | 358 | 22 | 0,63 |
| 14 → 15 | 406 | 24 | 0,72 |
| **Total F** | **4592** | **~277** | **~8,1** |

8 mazmorras × 13 min = 1 h 45 min dentro de mazmorras. El resto de las 3 h (1 h 15 min) es pueblo, que es lo que marca la fatiga (ver `oficios.md` §8): unos 9-10 min de pueblo entre salidas. **Cuadra con las 3 h de referencia.**

En E: mazmorra media de 14 min con 25 enemigos de ~40 de experiencia (1000) + jefe medio 250 + bono 250 = **~1500 por mazmorra**. 23 275 / 1500 ≈ **15,5 mazmorras** ≈ 3 h 40 min dentro y 2 h 20 min fuera: **~6 h**. Para subir un nivel en E hacen falta unos 37-45 enemigos, un poco más de una mazmorra.

**Viewers del chat y NPC**: su misión simulada debería dar la experiencia de la mazmorra completa (565 en F con éxito, la mitad en fracaso), para que un NPC suba al mismo ritmo que un jugador.

---

## 7. Jefes

No todas las mazmorras tienen (decidido). Probabilidad según la dificultad propia: 0,8 → 25 %; 1,0 → 50 %; 1,3 → 85 %. La misión de ascenso siempre tiene.

### 7.1 Cómo se arma
`Jefe = especie + plantilla de jefe + 1-2 modificadores (F) o 2-3 (E) + nombre generado`
- **Plantilla**: tamaño ×1,5, vida ×12, experiencia ×10 de la base, inmune a empujes, resiste control (regla de 6 s de HABILIDADES.md §1.2).
- **Fases**: al 60 % y al 25 % de vida cambia de conducta (gana un ataque, llama ayuda o cambia de rasgo). Las fases son datos: `(umbral, acción)`.
- **Nombre**: piezas generadas (`Gruñaz` + `el Desdentado`, `Vela` + `Tres Colas`), guardadas como piezas para traducir. El nombre del jefe entra en la **historia de los items** que suelta ("forjada con el colmillo de Vela Tres Colas").

### 7.2 Jefes de F y E
| Jefe | Especie | Conducta especial | Fases |
|---|---|---|---|
| **Gran Masa** | Slime gigante | Absorbe a los slimes chicos para curarse (10 % cada uno) | 60 %: se divide en dos medianos; 25 %: los dos se juntan si están a menos de 3 m |
| **Caudillo goblin** | Goblin con armadura (Acorazado) | Toca un cuerno: llegan 3 goblins cada 30 s hasta romper el cuerno (objetivo a 2 m de él, en el suelo) | 60 %: deja el escudo y pasa a Furioso |
| **Madre de la manada** | Lobo Alfa | Aúlla y la manada ataca a la vez | 25 %: huye a otra sala y vuelve con 2 lobos |
| **Colmillo Viejo** | Jabalí gigante | Embestidas encadenadas (3), rompe columnas de la sala | 25 %: embiste sin parar hasta chocar |
| **Capitán hobgoblin** (E) | Hobgoblin Astuto | Duelo: bloquea o se aparta de lo repetido y hace parry a los pesados; ordena formaciones | 60 %: dos guardias con escudo |
| **Reina tejedora** (E) | Araña gigante | Llena la sala de redes; cría arañitas | 25 %: sube al techo y escupe veneno en área |
| **Mole del pantano** (E) | Gólem gigante | Núcleo que cambia de lugar (espalda → pecho) | 60 %: se cubre de agua (rayo ×2) |
| **Jefe de banda** (E) | Bandido | Pociones, bombas de humo, se rinde al 10 % (opción de perdonarlo: menos botín, más información para otra misión) | 50 %: llama a su lugarteniente |

El **Jefe de banda que se rinde** es una elección del grupo ante la cámara: buen momento de stream y conecta con misiones siguientes.

---

## 8. Botín y recursos con nombre

Dos tipos, con dueño distinto (DISENO.md):
- **Equipo** (armas y armaduras procedurales, monedas sueltas): del aventurero.
- **Recursos** (partes de criaturas, minerales, trofeos): **del gremio**, que los vende a la Corona o, propuesta, a los artesanos del pueblo (ver `economia.md` §7.4 y `oficios.md` §3).

### 8.1 Recursos por especie
Precio = lo que paga la Corona al gremio (provisional, en cobre). Probabilidad por enemigo.

| Especie | Recurso | Prob. | Precio Corona | Uso en oficios |
|---|---|---|---|---|
| Slime | **Gel de slime** | 70 % | 3 | Alquimia (base de pociones, pegamento) |
| Slime | **Núcleo turbio** | 8 % | 25 | Alquimia (pociones medias), engaste barato |
| Slime elemental | **Gel ígneo / helado / chispeante / verde** | 40 % | 12 | Alquimia (curas de estado, bombas) |
| Goblin | **Oreja de goblin** (trofeo) | 100 % | 4 | Ninguno: prueba de caza que la Corona paga |
| Goblin | **Hierro mellado** | 30 % | 6 | Herrería (se funde en lingote de hierro bajo) |
| Goblin chamán | **Fetiche de hueso** | 60 % | 18 | Alquimia, adornos de arma |
| Lobo | **Piel de lobo** | 55 % | 15 | Curtiduría (cuero, armadura ligera) |
| Lobo | **Colmillo de lobo** | 35 % | 8 | Herrería (adorno), alquimia |
| Lobo | **Carne de lobo** | 60 % | 5 | Cocina |
| Jabalí | **Carne de jabalí** | 80 % | 8 | Cocina |
| Jabalí | **Cerda dura** | 50 % | 5 | Curtiduría (costuras), carpintería (cepillos) |
| Jabalí | **Colmillo curvo** | 25 % | 14 | Herrería (guardas, adornos) |
| Seta | **Esporas pardas** | 60 % | 4 | Alquimia (antídoto, veneno) |
| Seta | **Sombrerete** | 40 % | 6 | Cocina |
| Hobgoblin | **Malla rota** | 40 % | 30 | Herrería (lingote de acero bajo) |
| Hobgoblin | **Insignia de clan** (trofeo) | 100 % | 20 | Ninguno; la Corona paga, a veces abre una misión de caza |
| Esqueleto | **Hueso antiguo** | 70 % | 12 | Alquimia (polvo de hueso), adornos |
| Esqueleto | **Polvo de tumba** | 20 % | 35 | Alquimia (curas de Maldición), templo |
| Araña | **Seda de araña** | 60 % | 25 | Curtiduría/sastrería (tela fina), vendas |
| Araña | **Glándula de veneno** | 30 % | 30 | Alquimia (antídoto medio, venenos para armas) |
| Hombre lagarto | **Escama de pantano** | 60 % | 22 | Curtiduría (armadura media ligera) |
| Hombre lagarto | **Carne de cola** | 40 % | 15 | Cocina |
| Gólem | **Arcilla viva** | 80 % | 20 | Carpintería/obra (ladrillo), alfarería |
| Gólem | **Corazón de barro** | 15 % | 120 | Herrería (engaste rúnico), alquimia |
| Bandido | **Carta del bandido** (objeto de misión) | 10 % | — | Abre una misión de infiltración o caza |
| Jefes | **Trofeo con nombre** ("Colmillo de Vela Tres Colas") | 100 % | 1-3 plata (F), 5-10 (E) | Herrería (adorno con historia), decoración de casa |

Ingreso de recursos por mazmorra F media: unos 220-300 cobre (**2-3 plata**); en E, **6-9 plata**.

### 8.2 Equipo que cae
- **Humanoides con arma**: 8 % de soltar su arma (la que portaban, con su semilla). El arma que el jugador vio usar es la que obtiene: buena historia.
- **Cofres y jefes**: el resto del equipo (ver `mazmorras_y_misiones.md` §2).
- **Monedas sueltas**: goblins y bandidos 1-8 cobre (F) o 5-30 (E). Van al aventurero. Es una fuente de dinero chica; ver `economia.md` §7.1.
- **Suerte**: mejora la calidad del botín (DISENO.md), no la cantidad de recursos (para no hacer de la Suerte la estadística del dinero).

---

## 9. Animación: costo total

| Esqueleto | Especies | Clips propios | Nota |
|---|---|---|---|
| Ninguno (deformación por código) | Slime | 0 | Estirar, aplastar, dividirse por código |
| Fijo | Seta | 3 | |
| Cuadrúpedo | Lobo, jabalí | 6 + 2 | El jabalí reusa el esqueleto y los clips del lobo |
| Araña (cinemática inversa) | Araña | 4 | Las patas se resuelven por código |
| Humanoide (retarget del jugador) | Goblin, hobgoblin, esqueleto, hombre lagarto, gólem, bandido | 3 + 0 + 2 + 3 + 2 + 0 | Usan los movesets de armas del jugador, que ya existen |
| **Total F y E** | 11 especies | **~25 clips** | Más los movesets del jugador, que se pagan igual |

Los modificadores cuestan **0 clips**: cambian números, reglas y combos sobre clips existentes. Lo visual de un modificador es material (color, brillo), escala y accesorios por código.

---

## 10. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | ¿Cinco especies en F (sumar jabalí y seta) o solo las tres de DISENO.md? | **Cinco.** Enseñan el imbloqueable y el estado negativo, y son las más baratas de animar. Se puede probar primero con slime y goblin (cola de código n.º 7). |
| 2 | ¿La experiencia es el costo de amenaza del generador? | **Sí.** Una sola tabla mueve dificultad y progreso. |
| 3 | ¿Experiencia completa para cada miembro del grupo? | **Sí, sin dividir.** Jugar en grupo no debe frenar el nivel. |
| 4 | ¿Todos los de una especie en un grupo comparten modificadores? | **Sí**, salvo alfa y jefe. Hace que la variación se aprenda. |
| 5 | Curva F (250 → 406 por nivel) y E (1500 → 1825) | **Aceptar para el prototipo** y medir con el tester automático (cola de código n.º 8). |
| 6 | ¿Bono de experiencia por cumplir el contrato? | **Sí** (100 en F, 250 en E): premia terminar la misión y no solo matar. |
| 7 | ¿Los enemigos humanoides pueden soltar el arma que usaban? | **Sí, 8 %.** Cuenta una historia y da al jugador lo que vio. |
| 8 | ¿Jefes que se rinden y se pueden perdonar? | **Sí, solo bandidos.** Material de stream y gancho de misiones. |

### Observaciones
- **Parry enemigo en primera persona**: es lo más difícil de leer. El destello previo y la regla de "un parry cada 4 s" son imprescindibles; sin ellos el hobgoblin frustra. Probar con el Hobgoblin antes que con cualquier jefe.
- **Recursos del gremio y oficios**: DISENO.md dice que los recursos se entregan obligatoriamente al gremio para venderlos a la Corona. Si todo va a la Corona, los artesanos no tienen materiales. Propuesta en `economia.md` y `oficios.md`: el Jefe decide qué vende a la Corona y qué ofrece a los artesanos. No contradice lo decidido (el recurso sigue siendo del gremio), pero hay que confirmarlo.
- **El aventurero no cobra por los recursos**: en F un grupo entrega 2-3 plata de recursos y cobra 4 plata de contrato entre los cuatro. Puede sentirse injusto. Propuesta en `economia.md`: una "recompensa por hallazgo" que fija el Jefe.
- **Curva y tiempo en pueblo**: la cuenta de las 3 h depende de que la fatiga obligue a unos 10 min de pueblo entre salidas. Si la fatiga se ajusta distinto, la curva se rompe en la misma proporción.
- **Área ×2 de HABILIDADES.md**: F tiene manadas de 3-6 (goblins, lobos) y slimes en grupo. Coincide con el riesgo 3 de ese documento: vigilar Remolino, Orbe y Aguacero.
- **Sin estado nuevo**: las redes de araña y el suelo pegajoso del slime se describen como "inmovilizar" y "−30 % movimiento"; no son estados de la tabla. Se proponen como efectos de terreno (no se curan, se salen), para no agregar estados.
- **Esqueletos y la luz**: el Sanador base solo tiene Chispa de Alba como daño de luz. Si las catacumbas abundan en E, el Sanador será casi obligatorio allí. Bien como identidad de bioma, mal si es el único bioma de E.

## IA de combate con medidor de pericia (idea del autor, 2026-11-17)
Sin aprobar; anotado tal como lo dictó. El autor lo llamó "presteza"; nombre por decidir.
- **Cada enemigo tiene un medidor** que dice qué tan bueno es peleando. Un goblin básico con 1 pega y a veces se defiende; un bandido esquiva, hace fintas, confunde, hace parry y sabe cuándo aguantar con el escudo.
- **Lee al jugador**: si le llueven básicos, bloquea más o se mueve a los costados y hace pasos rápidos. Si el jugador abusa de los pesados o está cargando uno, puede hacerle parry, con probabilidad según su destreza.
- **No siempre acierta**, y se lo puede engañar con fintas.
- **Por inteligencia de la especie**: goblins básicos no piensan; hobgoblins, bandidos y razas inteligentes sí.
- Los enemigos hacen parry a los pesados, igual que el jugador; a los básicos responden bloqueando o esquivando.

### Agregados a la pericia (autor, 2026-11-17)
- **Escala de 1 a 100**, para tener más grano en las probabilidades. Referencias del autor: goblin 5 a 10; lobo 15 a 20, menos si va solo y más en manada; un jefe lobo bastante más arriba.
- **La pericia es del individuo, no de la especie**: hay bandidos tan torpes como un goblin, bandidos especializados y bandidos líderes.
- **Objetivo**: que el jugador tenga que estudiar cómo pelea cada enemigo y qué tan listo es, y decidir cuándo revelar sus movimientos fuertes.

## Jefes que aprenden (idea del autor, 2026-11-17)
Sin aprobar. Referencia: un juego tipo cacería donde seis jugadores enfrentan a un jefe que los estudia.
- El jefe **observa a cada jugador**: cómo se mueve y qué habilidades usa. Cada habilidad que ve, la estudia y se adapta.
- **Cada pelea es distinta**, y es más difícil cuanto más tarda el grupo: cuantas más cartas muestran, más peligroso se vuelve.
- Se hace más fuerte **en estrategia, no en poder**.
- Vale para todo tipo de jefe: humanoide simple, jefe grande, bestia.
- Consecuencia buscada: los movimientos potentes (los que se cargan o piden movilidad) conviene guardarlos; no deben poder usarse como sorpresa gratuita todo el tiempo.
