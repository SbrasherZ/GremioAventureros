> **Borrador, sin aprobar — 2026-11-17.** Catálogo de familias de enemigos y sus variantes, para poder armar varias mazmorras distintas. **Todos los números son relativos y propuestos, no balance final**: multiplicadores sobre la base de la familia (x1,0 = la base) o bajo/medio/alto.

# Catálogo de enemigos

Se apoya en: `borradores/ia_enemigos.md` (pericia, memoria, catálogo de respuestas, una sola IA para enemigos, duelistas y aliados), `MUNDO.md` (mazmorras que toman la forma del lugar según el reino), `HABILIDADES.md` (el vocabulario de recetas) y `Core/Enemies.cs` (lo que existe hoy: slime, goblin con maza/lanza/dagas/arco, lobo, jefe hobgoblin; rasgos Ágil, Acorazado, Cobarde, Bruto; elementos).

Contenido: 1. Cómo leer este catálogo · 2. Las 11 familias (con escalones y combinaciones) · 3. Mazmorras sugeridas · 4. Qué es nuevo · 5. Dudas para el autor.

---

## 1. Cómo leer este catálogo

### 1.1 El perfil de pelea (8 campos por especie)
Cada **especie** tiene su **forma de pelear** (sobre la base común de su familia, §2), y las variantes la mueven, no la reemplazan. Un goblin no se mueve como un bandido ni un slime como un lobo: el perfil es lo que los separa.

| # | Campo | Qué dice | Ya existe | Nuevo |
|---|---|---|---|---|
| 1 | **Movimiento** | Cómo se desplaza (salta, merodea, reptar, vuela, avanza parejo) | `MoveSpeed`, `Body` (golpe con el cuerpo) | Estilos de movimiento como dato (círculo, zigzag, arco, zancada corta) |
| 2 | **Distancia** | A qué distancia quiere estar | `PreferredRange` | Rango por variante, no solo por especie |
| 3 | **Agresividad** | Cuánto y cuándo ataca | `AttackCooldown`, `Pace` (vigor), fichas de ataque de la arena | Perfil "espera / presiona / embosca" |
| 4 | **Evasividad** | Cuánto esquiva en vez de pegar | `CanDodge` (sí o no: Ágil, lobo, duelista) | Grado 0-3 por familia; el slime hoy no tiene respuesta de esquivar |
| 5 | **Uso del pesado** | Cuándo lo suelta (cada cuerpo a cuerpo tiene uno solo, ya decidido) | `Heavy`, `ChooseCombo` | Disparadores: "al ver guardia", "tras esquivar", "al acorralar" |
| 6 | **Al estar herido** | Qué hace al bajar de vida | `Flees` (Cobarde), `Splits` (slime grande) | Reacciones por familia: enfurecer, soltar cría, enterrarse, huir a curarse |
| 7 | **Grupo** | Cómo pelea acompañado | fichas de ataque, `SetPackmates`, órdenes del líder | Roles por variante (señuelo, flanqueador, apoyo) |
| 8 | **Debilidad que protege** | Qué sabe de sí mismo y cuida | `Armoured` (frente), `BleedFromBehind` | Un dato por familia que la IA consulta (espalda, núcleo, fuego, luz, vigor) |

Las respuestas siguen siendo las de `ia_enemigos.md` §4; lo que cambia por familia es **cuáles prefiere y con qué frecuencia**. Es la misma mente para todos, como pidió el autor: cambian pericia, instinto y lo que el cuerpo puede hacer.

### 1.2 Columnas de las tablas de variantes
- **Rol**: qué hace en el grupo o en la sala.
- **Conducta**: en qué se distingue de la base (los campos 1-8).
- **Stats**: multiplicadores sobre la base de la familia: **V**ida, **A**plomo, **Vg** vigor, **P**eso, **Vel**ocidad. **Pe**ricia: rango propuesto (escala 1-100 de `ia_enemigos.md` §2).
- **Elem./estado**: elemento de la variante y estado que aplica al golpear (los que ya existen: Quemadura, Congelación, Electrocución, Veneno, Sangrado).
- **Débil**: la debilidad que la variante protege o que el jugador puede leer.
- **Hab.**: 1-2 habilidades futuras. Salen del **fondo común** de habilidades y hechizos (ver `magia_lore.md`), no son exclusivas de la raza; las pocas que dependen del cuerpo (mordisco, tejer) se anotan como "de cuerpo". Toda criatura tiene maná y pocas pueden manifestarlo (`magia_lore.md`): una variante con **Hab.** es una que sí lo manifiesta, por aptitud o por entrenamiento; las demás pelean solo con el cuerpo.

### 1.3 Bases de referencia
Base = una criatura común de su especie, que se mide contra goblin (vida 4 golpes, 3 m/s) y lobo (5,5 m/s). Las bases de las familias existentes son las del código; las nuevas son comparativas ("como un goblin, algo más lento").

---

## 2. Las familias

Dos niveles: **familia** (la capa más alta de identidad de pelea; nombre de **una palabra**, regla del autor) → **especie** → 5 variantes. La familia pone una base común de los 8 campos; la especie la afina; la variante la mueve. Cada familia tiene además **escalones** (§2.12) y una criatura puede sumar una **etiqueta secundaria** de otra familia (§2.13).

**Forma completa** = identidad + perfil + 5 variantes + jefe. **Forma corta** = una línea por criatura (el autor irá llenándolas).

### Árbol y contraste

| # | Familia | Especies (forma) | Cómo pelea en una frase |
|---|---|---|---|
| 1 | **Humanoides** | Goblins, hobgoblins, kobolds, bandidos, hombres lagarto (completa) | Herramienta y coordinación: leen, fintan, obedecen, tienen moral |
| 2 | **Bestias** | Lobos, jabalíes, serpientes, arañas, murciélagos (completa) | Cuerpo e instinto: movimiento, manada, sin parry |
| 3 | **Plantoides** | Plantas y setas, con treants (completa) | Enraizados: ocupan espacio, zonas de control |
| 4 | **Constructos** | Gólems (completa); armaduras vivientes, autómatas (corta) | Cumplen una orden en rutina fija; sin mente ni lectura |
| 5 | **Manaformes** | Slimes (completa); fuegos fatuos, mímicos (corta); escalón elemental | Maná con forma: se definen por su elemento y su reacción |
| 6 | **No-muertos y corruptos** | Esqueletos y zombis, sectarios (completa) | Presión constante sin miedo ni cansancio |
| 7 | **Demonios** | Imps, súcubos, íncubos y más (corta) | Hechiceros y acosadores del miasma; control y drenaje |
| 8 | **Gigantes** | Ogros (completa); troles, cíclopes (corta) | Peso y alcance: ganan el forcejeo y lanzan por los aires |
| 9 | **Feéricos** | Hadas, duendes, dríadas (corta) | Engaño: ilusión, finta, teletransporte corto |
| 10 | **Dragones** (*propuesta, a confirmar*) | Dragonetes, guivernos, dracos, dragones (corta) | Aire, aliento y vida enorme; dominan el espacio |
| 11 | **Aberraciones** (*sin contenido*) | Ideas sueltas (§2.11) | Lo deforme: no sigue las reglas de su cuerpo |

| Especie | Familia | Una frase | Se distingue de... |
|---|---|---|---|
| Goblin | Humanoide | Cobarde y oportunista; espera su turno y castiga el error | bandido: no es técnico, es de enjambre |
| Hobgoblin | Humanoide | Disciplinado: formación, escudo, órdenes | bandido: pelea en bloque, no solo |
| Kobold | Humanoide | Trampas y enjambre barato; cavan y huyen por túneles | goblin: pelean con el entorno, no con armas |
| Bandido | Humanoide | Lee: finta, usa el terreno, cambia de arma | goblin: tiene pericia, no instinto |
| Hombre lagarto | Humanoide | Escudo y lanza con ritmo defensivo | hobgoblin: más ágil, menos coordinado |
| Lobo | Bestia | Manada que rodea, muerde piernas y huye de la guardia | araña: no embosca, rodea a la vista |
| Jabalí | Bestia | Embiste recto y no frena; el castigo es el costado | lobo: no esquiva, aguanta |
| Serpiente | Bestia | Un golpe y repliegue; vive de la distancia justa | araña: no controla zonas |
| Araña | Bestia | Embosca, ralentiza y retrocede | serpiente: sube, teje, controla zonas |
| Murciélago | Bestia | Aéreo, errante, golpea y se va | lobo: tridimensional, sin manada |
| Plantas y setas | Plantoide | Enraizadas; zonas de control, no persecución | slime: no se acercan, esperan |
| Gólem | Constructo | Un solo ritmo lento; se estudian sus huecos | jabalí: no cargan, aplastan |
| Slime | Manaforme | Insistente y torpe; el aviso largo es su lección | lobo: no rodea, solo avanza y salta |
| Esqueleto y zombi | No-muerto | No sienten dolor ni huyen; presionan parejo | goblin: sin miedo ni turnos |
| Sectario | Humanoide + corrupto | Fanático coordinado, sin miedo, con oscuridad | humanoide común: no huye ni se rinde |
| Demonio | Demonio | Hechicero y acosador; control y drenaje | bandido hechicero: magia de cuerpo, no estudiada |
| Ogro | Gigante | Pocos golpes, enormes; gana el forcejeo por peso | gólem: se mueve, empuja y lanza |
| Hada, duende, dríada | Feérico | Engañan y huyen; poca vida, mucha pericia | bandido: no pelea, confunde |
| Dragón | Dragón | Dominio del aire, aliento de área, vida enorme | ogro: ataca a distancia y desde el cielo |

---

### 2.1 Humanoides

**Qué comparte la familia.** Llevan armas y equipo, **leen y se coordinan**: parry, guardia, órdenes, fichas de ataque, a veces fintas. Su pericia viene de la cultura o el oficio (rango amplio) y tienen moral: huyen, se rinden o se agrupan cuando cae el líder. Frente a las bestias, que pelean con el cuerpo y el instinto, el humanoide **pelea con la herramienta y con el otro**. Su debilidad común es el vigor y la moral: sin líder o sin aliento se desarman. Pueden manifestar maná por estudio, pacto o fe.

*Por agregar (el autor dijo "y otras variantes"):* orcos, hombres bestia, etc.
*Nota para más adelante (no son enemigos por ahora):* el jugador podrá elegir una **raza con pasiva racial** (elfos, enanos, **dracónidos**). "Dracónidos" queda **reservado como raza humanoide** (más humanoide que dragón); por eso la familia de los dragones lleva otro nombre (§2.10).

#### 2.1.1 Goblins
**Forma de pelear.** Cobardes en el anillo: solo dos atacan a la vez, los demás esperan turno y castigan el pesado fallido. Pelean en **enjambre y por oportunismo**, no por técnica: eso los separa del bandido (que lee) y del hobgoblin (que se coordina). La variedad viene del arma (ya existe) y del rol.
**Perfil.** Mov.: círculo corto, esperan turno · Dist.: según arma · Agresividad: baja en solitario, alta si hay hueco · Evasividad: 1 · Pesado: castigan el tuyo fallido; el propio, raro · Herido: huyen y llaman (rasgo Cobarde) · Grupo: fichas · Débil: la espalda y el que está solo.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Garrotero | Base | Maza; pesado de arriba o de costado | 1 / 1 / 1 / 1 / 1 | 5-10 | — | Pesado fallido | Tajo Ancho |
| Lancero | Mantiene distancia | Lanza; el barrido empuja | 0,9 / 0,9 / 1 / 1 / 1 | 5-10 | — | Cerca | Flecha de Impacto |
| Daguero | Flanqueador veloz | Dagas; hace parry; sangrado en el pesado | 0,8 / 0,8 / 1,1 / 0,9 / 1,3 | 8-14 | Sangrado | Aplomo bajo | Puñalada Doble, Paso Fugaz |
| Arquero | Tirador de enjambre | Arco; huye si lo alcanzan | 0,8 / 0,7 / 1 / 0,9 / 1,1 | 5-10 | — | Cuerpo a cuerpo | Par de Saetas |
| Chamán | Apoyo y control | Mantiene lejos, tira hechizos del fondo común, ordena a los demás | 0,8 / 0,7 / 0,7 / 0,9 / 1 | 12-20 | Fuego, hielo o rayo | Maná: sin él es débil | Dardo Ígneo, Rama de Relámpago, Toque de Alivio |

**Jefe: Caudillo goblin.** Un goblin enorme con la bolsa de los pequeños: grita y los manda en oleadas; si lo golpean, llama refuerzos. Inteligencia media (aprende 2).

#### 2.1.2 Hobgoblins
**Forma de pelear.** **Formación y disciplina**: escudo adelante, avanzan al paso, parry a pesados, cuerno para llamar. A diferencia del bandido, pelean en bloque; a diferencia del hombre lagarto, son más pesados y lentos.
**Perfil.** Mov.: paso firme, no corren · Dist.: corta, cerrada · Agresividad: constante · Evasividad: 0-1 · Pesado: aplasta guardia (`GuardCrush`) · Herido: se agrupa, no huye · Grupo: muro de escudos · Débil: la espalda y el flanco.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Soldado | Base | Maza y escudo | 1 / 1 / 1 / 1 / 1 | 35-45 | — | Espalda | Postura Férrea |
| Lancero de fila | Segunda fila | Lanza sobre el hombro del soldado | 0,9 / 0,9 / 1 / 1 / 1 | 35-42 | — | Cerca | Flecha de Impacto |
| Rompeescudos | Castigo a la guardia | Hacha de dos manos; pesado que rompe guardia | 1,1 / 1 / 1,2 / 1,1 / 0,9 | 38-48 | — | Aviso largo | Golpe Quebrantador |
| Portaestandarte | Apoyo | Cuerno y estandarte: da Celeridad a los de la fila | 0,9 / 0,9 / 1 / 1 / 0,95 | 40-50 | — | Se mata primero | Aliento de Guerra |
| Zapador | Trampero | Siembra cepos antes de la pelea | 0,9 / 0,9 / 1 / 1 / 1 | 35-45 | Fuego (explosivos) | Los cepos son visibles | Dardo Ígneo |

**Jefe: Capitán hobgoblin** (ya existe el jefe de la arena): escudo, cuerno, carga de cierre; aprende trampas y arco. Inteligencia media.

#### 2.1.3 Kobolds — *propuesta*
**Por qué.** Clásico de mazmorra temprana: pequeños, listos para trampas, y son otro tipo de enjambre que el goblin.
**Forma de pelear.** **Trampas, túneles y huida.** Pelean con el entorno: cepos, tiros, derrumbes. No esperan turno: tienden emboscadas y se meten por agujeros. Se separan del goblin porque **ceden terreno y vuelven**.
**Perfil.** Mov.: corto y nervioso, entran y salen de túneles · Dist.: media · Agresividad: golpe y huida · Evasividad: 2 · Pesado: lanzadas pesadas con lanza corta · Herido: huye a un túnel · Grupo: equipo con trampero · Débil: la luz fuerte, el agua.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Kobold | Base | Lanza corta, grita para atraer | 0,6 / 0,6 / 1 / 0,6 / 1,1 | 8-15 | — | Aislado | Flecha de Impacto |
| Minero | Excavador | Pico; derrumba techos pequeños | 0,9 / 1 / 1,1 / 1 / 0,9 | 10-18 | — | Se detiene al cavar | Golpe Quebrantador |
| Trampero | Control | Cepos, trampas de fuego | 0,6 / 0,6 / 1 / 0,6 / 1 | 18-28 | Fuego | Trampas visibles | Dardo Ígneo |
| Hechicero dracónico | Apoyo | Hechizos de fuego o rayo | 0,6 / 0,5 / 0,7 / 0,6 / 1 | 20-30 | Fuego o rayo | Frágil | Dardo Ígneo, Rama de Relámpago |
| Escudero | Defensivo | Escudo de madera; cubre al hechicero | 0,8 / 1,1 / 1 / 0,8 / 1 | 12-20 | — | Espalda | Desafío |

**Jefe: Rey de los túneles.** Maestro de túneles: se esconde y reaparece; aprende trampas. Inteligencia alta.

#### 2.1.4 Bandidos
**Forma de pelear.** Humanos con **pericia alta y rango amplio** (8-50): leen hábitos, fintan y cambian de arma. Aprovechan el terreno (escalera, barril, esquina). Se separan del goblin porque **no necesitan enjambre**: dos bandidos buenos pelean como un equipo.
**Perfil.** Mov.: paso medido, rodean en ángulo · Dist.: la de su arma, se ajusta · Agresividad: medida; esperan el error · Evasividad: 2 · Pesado: lo usan a propósito (a veces de finta) · Herido: huyen con un botín o se rinden · Grupo: roles claros · Débil: el vigor (no les gusta gastarlo).

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Matón | Peleador básico | Espada y escudo; abre con golpe de escudo | 1,2 / 1,2 / 1 / 1,2 / 0,9 | 8-20 | — | Torpe | Golpe de Broquel |
| Cuchillero | Flanqueador | Daga arrojadiza, sigilo breve | 0,8 / 0,8 / 1,1 / 0,9 / 1,2 | 15-30 | Sangrado | Aplomo | Daga Arrojadiza, Velo de Humo |
| Ballestero | Tirador | Ballesta; se mantiene a distancia | 0,8 / 0,8 / 1 / 1 / 1 | 12-30 | — | Cerca | Disparo Tenso, Repliegue |
| Ladrón de caminos | Emboscador | Esconde, ataca por la espalda | 0,8 / 0,8 / 1 / 0,9 / 1,2 | 20-35 | — | Detectarlo | Emboscada |
| Hechicero renegado | Controlador | Un hechizo del fondo común | 0,8 / 0,7 / 0,7 / 0,9 / 1 | 25-45 | Variable | Maná | Abanico de Escarcha, Marca del Ocaso |

**Jefe: Jefe de banda.** Usa a sus hombres como piezas, ordena dar la vuelta; aprende trampas. Inteligencia alta (aprende 3).

#### 2.1.5 Hombres lagarto — *propuesta*
**Por qué.** Ciénagas y costas (Selvarda y Ondar); humanoides con cultura propia, no animales.
**Forma de pelear.** **Escudo y lanza con ritmo defensivo.** Son más ágiles que el hobgoblin y menos coordinados; esperan el error y devuelven. Se separan del bandido porque su pericia es de **cultura**, no de oficio.
**Perfil.** Mov.: ágil de pies, paso lateral · Dist.: lanza, media · Agresividad: espera y contraataca · Evasividad: 2 · Pesado: lanzada larga tras parry · Herido: se repliega al agua · Grupo: línea laxa · Débil: lejos del agua pierden velocidad.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Lancero | Base | Lanza y escudo | 1 / 1 / 1 / 1 / 1,1 | 35-45 | — | Espalda | Flecha de Impacto |
| Cazador | Tirador | Cerbatana con veneno | 0,8 / 0,8 / 1 / 0,9 / 1,2 | 35-45 | Veneno | Cerca | Par de Saetas |
| Guardián | Muro | Escudo grande, bloquea | 1,3 / 1,4 / 1 / 1,2 / 0,8 | 38-48 | — | Rodeado | Postura Férrea |
| Chamán del pantano | Apoyo | Hechizos de naturaleza y curación | 0,8 / 0,7 / 0,7 / 0,9 / 1 | 40-50 | Naturaleza | Se mata primero | Toque de Alivio, Manto Sereno |
| Acechador | Emboscador | Sumergido en el agua, ataca de sorpresa | 0,9 / 0,8 / 1,1 / 0,9 / 1,3 | 38-48 | — | Fuera del agua | Emboscada |

**Jefe: Rey del pantano.** Se sumerge para recuperarse; aprende a esconderse. Inteligencia alta.

---

### 2.2 Bestias

**Qué comparte la familia.** Criaturas **como animales reales**. Sin armas, **sin parry ni bloqueo** (la excepción es el cuerpo grande que aguanta). Pelean con el cuerpo: movimiento, sentidos y manada. Su inteligencia es **instinto**, no pericia: reaccionan al terreno y al miedo (el fuego los asusta, el aislamiento los debilita) y se curan o huyen en lugar de rendirse. Sus ataques son del cuerpo (mordisco, embestida, veneno); casi ninguna manifiesta maná. Frente al humanoide, no leen hábitos con astucia: se les gana con posición y ritmo.

#### 2.2.1 Lobos
**Forma de pelear.** Todo es **moverse**: sin parry ni bloqueo, saltan por encima, muerden las piernas, van al cuello. En manada rodean; solos, se asustan. Se separan de la araña porque pelean **a la vista** y de la serpiente porque no esperan, presionan.
**Perfil.** Mov.: círculo amplio, saltos largos · Dist.: media-lejos, rodea antes de entrar · Agresividad: alta en manada · Evasividad: 3 · Pesado: la embestida larga, tras flanquear · Herido: huye, vuelve · Grupo: pinza (dos muerden piernas, desestabiliza) · Débil: aislado, y de frente cuando carga.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Lobo gris | Base | Rodea y salta | 1 / 1 / 1 / 1 / 1 | 12-15 | — | Solo | Embestida de Hombro (de cuerpo) |
| Cazador | Va por el cuello | Ataca la nuca por la espalda; sangrado | 0,9 / 0,9 / 1 / 1 / 1,1 | 14-18 | Sangrado | Frontal | Emboscada |
| Rastreador | Lobo explorador | Evita pelear de frente; ruidoso para pedir refuerzo | 0,8 / 0,8 / 1,2 / 0,9 / 1,3 | 12-16 | — | Aullido le cuesta turno | Paso Fugaz |
| Lobo de escarcha | Frena | Aliento helado al saltar | 1 / 1 / 1 / 1 / 1 | 14-18 | Hielo, Congelación | Fuego | Abanico de Escarcha |
| Gran lobo | Ancla de la manada | Más pesado; bloquea con el cuerpo | 1,4 / 1,5 / 1,2 / 1,5 / 0,85 | 16-22 | — | Costado | Desafío |

**Jefe: Madre de la manada.** Dirige a la manada con aullidos; aprende a ir por el sanador. Inteligencia media (aprende 2).

#### 2.2.2 Jabalíes
**Forma de pelear.** **Carga recta, sin frenar, sin esquivar**: aguantan golpes y la carga es el aviso. Son el opuesto del lobo: no se mueven, se lanzan. El jugador gana leyendo el momento y sacando el cuerpo del eje.
**Perfil.** Mov.: avance recto, giro lento · Dist.: media, toma carrera · Agresividad: alta, ciega tras la carga · Evasividad: 0 · Pesado: la carga (con `Body`, `Knockback`) · Herido: se enfurece (más velocidad, menos guardia) · Grupo: ninguno, o cría protegida · Débil: el costado y la recuperación tras chocar.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Jabalí | Base | Carga y colmillazo | 1 / 1,2 / 1 / 1,3 / 1 | 5-8 | — | Costado | Embestida de Hombro |
| Cerdo cebón | Resistente | Poca velocidad, vida alta | 1,5 / 1,3 / 0,8 / 1,5 / 0,7 | 3-6 | — | Cansancio | Postura Férrea |
| Colmilludo | Daño alto | Colmillos largos; sangrado | 1 / 1 / 1 / 1,2 / 1,1 | 6-10 | Sangrado | Carga corta | Golpe Quebrantador |
| Hirsuto | Acorazado | Cerdas gruesas: ignora golpes ligeros de frente | 1,2 / 1,6 / 1 / 1,3 / 0,9 | 5-8 | — | Espalda, pesado | Postura Férrea |
| Verraco furioso | Herido enfurece | Al bajar de 50 % corre sin parar | 0,9 / 1 / 1,3 / 1,2 / 1,2 | 4-8 | Fuego | Pierde el cálculo | Aliento de Guerra |

**Jefe: Colmillo Viejo.** Jabalí enorme con cicatrices: carga y aprende a barrer el espacio donde esquivas. Inteligencia baja.

#### 2.2.3 Serpientes
**Forma de pelear.** **Un golpe y repliegue.** Esperan quietas, atacan con alcance largo y vuelven. Su identidad es la **distancia justa**: castiga el descuido, no el cansancio. Distinta de la araña porque no controla zonas.
**Perfil.** Mov.: reptar ondulado, repliegue rápido · Dist.: justo fuera del alcance enemigo · Agresividad: baja, picos puntuales · Evasividad: 2 · Pesado: la mordida larga con veneno · Herido: se enrosca o huye · Grupo: ninguno · Débil: el cuello y el frío (se ralentizan).

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Víbora | Base | Muerde y vuelve | 0,7 / 0,6 / 1 / 0,5 / 1,2 | 15-22 | Veneno | Cuello | Daga Arrojadiza (de cuerpo) |
| Cobra | Escupe | Escupe veneno a distancia, alza el cuello | 0,8 / 0,7 / 1 / 0,6 / 1 | 18-26 | Veneno | Cabeza | Flecha de Impacto |
| Constrictora | Agarre | Se enrosca; hay que forzar el escape | 1,5 / 1,4 / 1,1 / 1,8 / 0,8 | 14-20 | — | Cabeza, fuego | Golpe Quebrantador |
| Serpiente de arena | Embosca | Se entierra y sale | 0,8 / 0,8 / 1 / 0,6 / 1,2 | 20-28 | — | Zona despejada | Emboscada |
| Áspid de fuego | Quema | Quemadura al morder | 0,8 / 0,7 / 1 / 0,5 / 1,1 | 18-24 | Fuego, Quemadura | Hielo | Dardo Ígneo |

**Jefe: Basilisco joven.** Mirada que paraliza si lo ves de frente; el jugador debe dar la espalda o usar la sombra. Inteligencia media.

#### 2.2.4 Arañas
**Forma de pelear.** **Embosca, ralentiza y retrocede.** No busca el choque: teje redes, cae desde arriba, muerde y se aparta. Se diferencia del lobo (que rodea a la vista) y de la serpiente (que ataca una vez y espera).
**Perfil.** Mov.: trepa, techo y paredes, saltos cortos · Dist.: media-lejos, evita el combate largo · Agresividad: golpe de sorpresa y retirada · Evasividad: 2 · Pesado: caída o mordida con veneno · Herido: huye al techo · Grupo: crías en enjambre · Débil: la luz y el fuego (las telas).

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Tejedora | Control de zona | Siembra telas que ralentizan | 0,9 / 0,8 / 1 / 0,8 / 1 | 20-28 | — | Fuego | Abanico de Escarcha (de red) |
| Cazadora | Embosca | Cae desde el techo; mordida de veneno | 0,9 / 0,8 / 1 / 0,9 / 1,2 | 22-30 | Veneno | Sorprendida: lenta al caer | Emboscada |
| Saltarina | Evasiva | Brinca de pared en pared | 0,7 / 0,6 / 1,2 / 0,7 / 1,5 | 24-30 | — | Poca vida | Paso Fugaz |
| Pariente de cuevas | Resistente | Cuerpo grande, mordida lenta | 1,5 / 1,3 / 1,1 / 1,6 / 0,8 | 15-22 | Veneno | Aviso largo | Charco de Penumbra |
| Madre de crías | Apoyo | Suelta crías al ser golpeada | 1,2 / 1 / 1 / 1,2 / 0,9 | 20-28 | — | Crías aparte, luego ella | Marca del Ocaso |

**Jefe: Reina tejedora.** Cubre la sala de telas; aprende redes donde esquivas y a esconderse. Inteligencia alta.

#### 2.2.5 Murciélagos — *propuesta*
**Por qué.** Cuevas de cualquier reino; enseñan a mirar hacia arriba y a pelear en 3D.
**Forma de pelear.** **Vuelan, golpean y se van; nunca se quedan.** No tienen manada que rodee, hacen **pasadas**. Se oponen al lobo porque son tridimensionales; al slime, porque nunca se quedan quietos.
**Perfil.** Mov.: vuelo errático, pasadas · Dist.: se acerca y se aleja · Agresividad: pasada y retirada · Evasividad: 3 · Pesado: la pasada larga, con picada · Herido: huye al techo · Grupo: nube · Débil: la luz fuerte, y la pasada fallida los deja en el suelo.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Murciélago | Base | Pasadas cortas | 0,4 / 0,4 / 1 / 0,2 / 1,6 | 5-12 | — | Luz | Paso Fugaz |
| Sangrón | Drena | Muerde y chupa; se cura con ello | 0,5 / 0,5 / 1 / 0,3 / 1,5 | 8-14 | Sangrado | Atrapado tras morder | Sorbo Vital |
| Gigante | Resistente | Más lento, pasada pesada | 1,2 / 1,2 / 1,1 / 0,8 / 1,1 | 10-18 | — | Cuerpo grande | Embestida de Hombro |
| Chillón | Control | Grito que desestabiliza (aturde brevemente) | 0,4 / 0,4 / 1 / 0,2 / 1,4 | 12-20 | Rayo (sónico) | Se agota rápido | Palma Rompeolas |
| Murciélago de ceniza | Fuego | Deja chispas al pasar | 0,5 / 0,5 / 1 / 0,3 / 1,5 | 8-14 | Fuego | Hielo | Dardo Ígneo |

**Jefe: Soberano del nido.** Nube de murciélagos que se mueve como un solo cuerpo; aprende a ocultarse en la oscuridad. Inteligencia baja.

---

### 2.3 Plantoides

**Qué comparte la familia.** Plantas y hongos que pelean: **enraizados o muy lentos, sin miedo y casi sin lectura**. No persiguen: **ocupan espacio** (raíces, esporas, enredaderas) y castigan a quien entra. Lo que aprende el jugador es el terreno y el ritmo. Débiles al fuego; se curan con la luz y la humedad. Frente al constructo, que cumple una orden, el plantoide **crece y reacciona**; frente a la bestia, no se mueve a buscarte.

#### 2.3.1 Plantas (setas y treants) — *propuesta*
**Por qué.** Bosques y ciénagas de Selvarda; cambian el ritmo: no persiguen.
**Forma de pelear.** **Enraizadas o muy lentas, con zonas de control.** No te buscan: esperan que entres. Esporas, raíces, enredaderas. Se oponen al slime (que sí persigue) y a la araña (que embosca): ellas **ocupan espacio**.
**Perfil.** Mov.: casi ninguno · Dist.: fija; alcance largo con raíces · Agresividad: reactiva (si entras) · Evasividad: 0 · Pesado: raíz que sale del suelo · Herido: libera esporas · Grupo: bosque que cierra paso · Débil: fuego.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Seta | Base | Esporas que envenenan | 0,6 / 0,7 / 0,5 / 0,4 / 0 | 1-3 | Veneno | Fuego | Charco de Penumbra |
| Enredadera | Control | Atrapa piernas | 0,8 / 0,8 / 1 / 0,6 / 0,3 | 8-14 | Naturaleza | Fuego, corte | Abanico de Escarcha (de raíz) |
| Bulbo explosivo | Trampa | Estalla al acercarse | 0,5 / 0,5 / 0 / 0,3 / 0 | 1-5 | Fuego | Se activa a distancia | Dardo Ígneo |
| Árbol retorcido | Resistente | Raíces largas, golpe pesado | 2 / 1,6 / 1,2 / 3 / 0,3 | 15-22 | Naturaleza | Fuego | Golpe Quebrantador |
| Flor sanadora | Apoyo | Cura a otras plantas | 0,6 / 0,6 / 0,6 / 0,3 / 0 | 20-28 | Luz | Se mata primero | Toque de Alivio, Manto Sereno |

**Jefe: Treant antiguo.** Raíces que cubren la sala; aprende a proteger el núcleo. Inteligencia media.

---

### 2.4 Constructos

**Qué comparte la familia.** Hechos de piedra, metal o madera y animados por una runa o un núcleo: **cumplen una orden en rutina fija** (patrullar, guardar, aplastar), sin miedo, sin cansancio y sin lectura de hábitos. Frente al plantoide, que crece solo, un constructo **fue hecho por alguien**; frente al no-muerto, no recuerda nada. La debilidad es el material (óxido, agua, rayo, golpe contundente) y la runa o núcleo; apagarlos los detiene. Su maná está en el núcleo, no en el cuerpo.

#### 2.4.1 Gólems — *propuesta*
**Por qué.** Mazmorras de Marhold (minas, ruinas); un enemigo que se estudia, no se evita.
**Forma de pelear.** **Un solo ritmo, lento y marcado**; no esquiva ni huye. El juego es aprender sus huecos. Se oponen al jabalí: no cargan, aplastan en el lugar.
**Perfil.** Mov.: paso pesado · Dist.: corta · Agresividad: periódica, en secuencia · Evasividad: 0 · Pesado: único golpe aplastante, aviso larguísimo · Herido: se agrieta, expone el núcleo · Grupo: guardianes de sala · Débil: el núcleo (espalda o pecho).

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Gólem de barro | Base | Golpe lento | 1,5 / 1,5 / 1 / 2 / 0,5 | 10-15 | — | Núcleo, agua | Golpe Quebrantador |
| Gólem de piedra | Resistente | Aplasta, ignora ligeros | 2 / 2 / 1 / 3 / 0,4 | 10-15 | — | Contundente | Postura Férrea |
| Gólem de hierro | Muro | Parry al pesado, lento | 2,2 / 2,2 / 1 / 3,5 / 0,4 | 15-25 | — | Rayo (se oxida) | Carga de Escudo |
| Gólem de ceniza | Quema | Brazos de brasa | 1,5 / 1,5 / 1 / 1,5 / 0,6 | 10-18 | Fuego | Hielo | Dardo Ígneo |
| Guardián rúnico | Apoyo | Runas que dan escudo | 1,5 / 1,5 / 1 / 2 / 0,5 | 20-30 | Luz | Runas rompibles | Manto Sereno, Desafío |

**Jefe: Mole del pantano / Coloso.** Se gira para proteger el núcleo; aprende guardia baja. Inteligencia baja.

#### 2.4.2 Armaduras vivientes — *propuesta, forma corta*
Armaduras animadas que guardan un lugar. Pelean con el estilo del oficio que sellaron, pero sin lectura: la rutina es fija.

| Criatura | Conducta | Stats (rel. gólem de barro) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Armadura viviente | Espada y escudo, parry al pesado, rutina de guardia | 0,7 / 0,8 / 1 / 0,6 / 1,3 | 15-25 | — | Rayo, la junta del casco | Tajo Ancho |
| Alabardero de sala | Lanza larga, guarda un pasillo | 0,7 / 0,8 / 1 / 0,6 / 1 | 15-22 | — | Cerca | Flecha de Impacto |
| Armadura vacía | Se desarma al ser golpeada y se reensambla | 0,5 / 0,5 / 1 / 0,4 / 1,2 | 10-20 | — | Aplastar el yelmo | Postura Férrea |
| Espada danzante | Arma que vuela sola, evasiva | 0,3 / 0,3 / 1 / 0,1 / 1,6 | 20-30 | — | Se cae si la golpean | Paso Fugaz |

#### 2.4.3 Autómatas — *propuesta, forma corta*
Mecanismos de engranajes y runas; torretas y centinelas para ruinas y talleres.

| Criatura | Conducta | Stats (rel. gólem de barro) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Centinela de engranajes | Patrulla y da la alarma antes de pelear | 0,6 / 0,7 / 1 / 0,6 / 1 | 10-18 | — | Rayo, agua | Desafío |
| Torreta rúnica | Fija; dispara en línea con tiempo de apuntado | 0,5 / 0,6 / 1 / 0,5 / 0 | 15-25 | Rayo | Cuerpo a cuerpo | Disparo Tenso |
| Cortador | Aspas giratorias; barre un área | 0,8 / 0,8 / 1 / 0,8 / 0,8 | 10-18 | — | Espalda | Remolino de Acero |

**Jefe de la familia: Coloso de la fragua** (idea): un gólem con taller propio que repara a los demás constructos; hay que cortarle el suministro. Inteligencia baja.

---

### 2.5 Manaformes

**Qué comparte la familia.** Criaturas de fantasía que **no son animales**: maná con forma. Sin miedo ni instinto de manada, casi sin lectura; se definen por **su elemento y su reacción** (qué las enciende, qué las apaga) más que por un cuerpo. Se curan o se refuerzan con su propio elemento. Frente a la bestia no tienen sentidos que engañar, y frente al constructo nadie las hizo: **surgen**. Su maná es lo que son, no algo que aprendieron a manifestar. El nombre quedó decidido por el autor (descartados "magibestias", "amorfos", "nacidos del maná").

#### 2.5.1 Slimes
**Forma de pelear.** Sin cabeza ni miedo; avanzan parejos y atacan con el cuerpo (el salto con área es su pesado, y es el aviso más largo del juego). No rodean ni fintan, a diferencia del lobo; la variedad está en **cuánto se mueven y qué dejan al ser golpeados**. Su debilidad es el hueco tras el salto: casi todas las variantes la protegen cambiando de posición, no bloqueando (un slime nunca hace parry).
**Perfil.** Mov.: salto y reptar · Dist.: corta · Agresividad: media-alta, sin espera · Evasividad: 0-1 (hoy 0) · Pesado: el salto, siempre que está a rango · Herido: se parte o se contrae · Grupo: se acumulan · Débil: el aterrizaje.

| Variante | Rol | Conducta | Stats (V/A/Vg/P/Vel) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Slime común | Tutorial del aviso largo | La base | 1 / 1 / 1 / 1 / 1 | 1-3 | — | Aterrizaje | Golpe de Broquel |
| Saltarín | Evasivo, difícil de alcanzar | Brinca de lado entre ataques; cabezazo rápido y pesado en línea recta (idea anotada en `ia_enemigos.md` §12) | 0,7 / 0,6 / 1,2 / 0,7 / 1,5 | 4-8 | — | Pocos puntos de vida, su aviso es corto | Paso Fugaz, Embestida de Hombro |
| Ardiente | Castigo por pegarle | Deja un charco que quema donde cae; avanza sin parar | 0,9 / 1 / 1 / 1 / 0,9 | 1-3 | Fuego, Quemadura | Hielo | Dardo Ígneo |
| Pesado | Bruto que parte | Lento y de salto grande; al morir deja dos pequeños | 1,5 / 1,5 / 1,2 / 1,6 / 0,7 | 1-3 | — | Sus hijos, que son rápidos | Golpe Quebrantador |
| Ácido | Rompe el equipo | Su contacto desgasta el arma; se aleja si lo golpean de cerca | 1 / 0,8 / 1 / 1 / 1 | 3-6 | Veneno | Cuerpo a distancia | Charco de Penumbra |

**Jefe: Gran Masa.** Un slime del tamaño de una sala que absorbe a los chicos que mueres cerca y crece; el grupo debe matarlos lejos de él. Inteligencia baja (aprende 1).

#### 2.5.2 Fuegos fatuos — *propuesta, forma corta*
Luces de maná que atraen y desorientan; no pelean de frente.

| Criatura | Conducta | Stats (rel. slime) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Fuego fatuo | Flota lejos, apaga la luz del jugador y lo atrae a zanjas | 0,3 / 0,3 / 1 / 0,1 / 1,3 | 5-12 | Luz, fuego | Se disipa al ser golpeado | Dardo Ígneo |
| Farol errante | Sigue a quien lleva luz; explota a distancia corta | 0,5 / 0,4 / 0,5 / 0,2 / 1 | 3-8 | Fuego | Hielo, agua | Dardo Ígneo |
| Luz del pantano | Se mueve en grupos; cada una cuenta como señuelo | 0,3 / 0,3 / 1 / 0,1 / 1,4 | 8-15 | Luz | Todas a la vez | Chispa de Alba |

#### 2.5.3 Mímicos — *propuesta, forma corta*
Maná que toma la forma de un objeto; embosca al que lo toca.

| Criatura | Conducta | Stats (rel. slime) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Cofre mímico | Muerde al abrirlo; atrae | 1,2 / 1,2 / 1 / 1,3 / 0,8 | 5-12 | — | Detectarlo antes | Golpe Quebrantador |
| Mímico de puerta | Se cierra detrás del grupo | 1 / 1 / 1 / 1 / 0,3 | 8-15 | — | Se abre por dentro | Desafío |
| Mímico de arma | Imita un arma caída; vuela al agarrarla | 0,5 / 0,5 / 1 / 0,3 / 1,2 | 10-20 | — | Mientras se arrastra | Puñalada Doble |

#### 2.5.4 Escalón elemental — *reservado, forma corta*
Los **elementales no son una familia aparte**: son el escalón alto de los manaformes (§2.12). Un manaforme con un elemento dominante evoluciona hasta el **elemental puro**.

| Criatura | Conducta | Stats (rel. slime) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Manaforme elemental | Un slime o fuego fatuo con un elemento dominante (p. ej. el slime ardiente evolucionado) | 1,5 / 1,3 / 1,2 / 1 / 1,1 | 10-20 | Uno | Su elemento opuesto | La de su elemento |
| Elemental menor | Forma estable (chispa, escarcha, tormenta, roca); controla zona | 2,5 / 2 / 1,5 / 1,5 / 1,2 | 25-40 | Uno | Opuesto, sin maná | Dos del fondo de su elemento |
| Elemental puro | El elemento hecho criatura; reglas propias de la sala | 6 / 4 / 2 / 3 / 1,3 | 50-80 | Uno | Su opuesto en cantidad | Varias, de su elemento |


---

### 2.6 No-muertos y corruptos

**Qué comparte la familia.** **No sienten dolor, miedo ni cansancio**: presionan parejo, no huyen ni esperan turno. Vigor alto, esquivan poco, resisten veneno y sangrado. Débiles a la luz y al golpe contundente; los que se levantan se reconstituyen si no se los remata bien. Su pericia es la del oficio que recuerdan (el esqueleto soldado pelea como soldado). Frente al humanoide, que tiene moral, aquí el reto es la constancia. Los **corruptos** son vivos que el miasma o un culto han vuelto del todo: conservan su cuerpo y su cabeza, pero con oscuridad y sin miedo.

#### 2.6.1 No-muertos (esqueletos y zombis) — *propuesta*
**Por qué.** Aparecen en todas las mazmorras de miasma de Corvenna (catacumbas); sirven para enseñar que no todos tienen miedo.
**Forma de pelear.** **Presionan parejo, sin miedo ni cansancio.** No huyen, no esperan turno; avanzan en fila lenta. Cambia el reto: la guardia y la distancia importan, el miedo no. Se oponen al goblin, que huye; el esqueleto no.
**Perfil.** Mov.: marcha rígida, sin esquivar · Dist.: la del arma · Agresividad: constante · Evasividad: 0-1 · Pesado: lento y marcado · Herido: sigue; pierde piezas · Grupo: oleadas, se reconstituyen · Débil: luz, el golpe contundente.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Esqueleto soldado | Base | Espada, escudo roto | 0,9 / 1 / 1,5 / 0,6 / 1 | 15-25 | — | Contundente, luz | Tajo Ancho |
| Esqueleto arquero | Tirador | Dispara sin cambiar de lugar | 0,7 / 0,7 / 1,5 / 0,5 / 0,9 | 15-22 | — | Luz | Par de Saetas |
| Zombi | Bruto resistente | Lento, aguanta, empuja | 1,5 / 1,3 / 1,3 / 1,2 / 0,6 | 1-8 | Veneno | Fuego | Postura Férrea |
| Espectro | Evasivo | Atraviesa paredes, lento; daño de frío | 0,6 / 0,5 / 1 / 0,2 / 1 | 25-35 | Oscuridad, Congelación | Luz | Marca del Ocaso, Sorbo Vital |
| Acólito osario | Apoyo | Levanta esqueletos caídos | 0,8 / 0,7 / 0,8 / 0,9 / 0,9 | 25-35 | Oscuridad | Se mata primero | Charco de Penumbra |

**Jefe: Caballero hueco.** Armadura vacía con espada; se repara si no lo derribas con contundente. Inteligencia media.

#### 2.6.2 Sectarios (humanoide + corrupto) — *propuesta*
**Por qué.** El culto que sirve a la Sima es el enemigo humano del tema; ejemplo de combinación (§2.13).
**Forma de pelear.** Pelean como **humanoides** (coordinación, órdenes, parry) pero **sin miedo ni rendición**: la corrupción les quitó la moral. Se oponen al bandido, que huye con el botín.
**Perfil.** Mov.: paso decidido, formación suelta · Dist.: la del arma · Agresividad: constante · Evasividad: 1 · Pesado: lo usan aunque falle · Herido: no huye, se enfurece (oscuridad) · Grupo: coro de cánticos que refuerza · Débil: la luz, el líder.

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Acólito | Base | Daga ritual y cántico | 0,9 / 0,9 / 1,1 / 1 / 1 | 15-30 | Oscuridad | Luz | Marca del Ocaso |
| Zelote | Bruto fanático | Maza; ataca aun con poca vida | 1,2 / 1,1 / 1,3 / 1,1 / 1 | 10-25 | — | Pesado fallido | Aliento de Guerra |
| Cantor | Apoyo | Cántico que da Fortaleza a los suyos | 0,8 / 0,7 / 1 / 0,9 / 1 | 25-40 | Oscuridad | Se mata primero | Marca del Ocaso, Manto Sereno |
| Flagelante | Se daña a sí mismo | Paga con vida un golpe grande | 1 / 0,8 / 1 / 1 / 1,1 | 20-35 | Sangrado | Baja vida | Precio de Sangre (de pericia) |
| Oráculo | Controlador | Hechizos de oscuridad y maldición | 0,8 / 0,7 / 0,7 / 0,9 / 1 | 35-50 | Oscuridad | Maná | Charco de Penumbra, Sorbo Vital |

**Jefe: Gran Pontífice.** Voz en trance que levanta a sus caídos; aprende a proteger a los cantores. Inteligencia alta.

---

### 2.7 Demonios

**Qué comparte la familia.** Criaturas del miasma de aspecto humano o bestial, **hechiceros y acosadores** que manifiestan su maná de nacimiento (no lo estudiaron): castigan el descuido con control y drenaje, desde lejos o por sorpresa, y no aguantan el cuerpo a cuerpo largo. Frente al no-muerto, **sí sienten y tienen astucia**; frente al feérico, no engañan por juego sino por hambre. Su cabecilla es el **Rey Demonio** (§2.12). Por ahora en **forma corta**; falta ampliarlos a especies con 5 variantes.

**Perfil común.** Mov.: vuelo corto o paso ágil · Dist.: media-lejos · Agresividad: golpe y retirada · Evasividad: 2 · Herido: se disuelve en humo y reaparece · Débil: luz y metal bendito.

| Demonio | Rol y conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Imp | Acosador volador, tira chispas y huye | 0,4 / 0,4 / 1 / 0,2 / 1,5 | 10-20 | Fuego | Cuerpo a cuerpo | Dardo Ígneo |
| Súcubo | Controladora: desorienta y drena a distancia | 0,8 / 0,7 / 0,8 / 0,9 / 1,1 | 30-45 | Oscuridad | Silencio, luz | Sorbo Vital, Marca del Ocaso |
| Íncubo | Acosador de duelo: finta, golpe por la espalda y drenaje | 0,9 / 0,9 / 1 / 1 / 1,2 | 30-45 | Oscuridad | Aplomo bajo | Emboscada, Sorbo Vital |
| Sabueso infernal | Bestia-demonio rápida que arrincona (bestia + corrupto) | 1 / 1 / 1,2 / 1 / 1,4 | 15-25 | Fuego | Hielo, luz | Embestida de Hombro (de cuerpo) |
| Verdugo de ceniza | Bruto con cadena; castiga la guardia | 1,5 / 1,4 / 1,2 / 2 / 0,7 | 25-40 | Fuego | Rayo, espalda | Golpe Quebrantador |

**Jefe: Barón del Cráter.** Controla la sala con zonas de fuego y llama a sus imps; aprende a esconderse. Inteligencia alta.

---

### 2.8 Gigantes

**Qué comparte la familia.** **Pelean con peso y alcance.** Son los dueños del forcejeo (el juego mide el peso en kg): empujan al jugador contra paredes, ganan el choque de escudos y sus pesados **lanzan por los aires**. Pocos golpes, enormes, con avisos largos; no esquivan, **aguantan**. Su debilidad es el **derribo** (las piernas), el aliento y la recuperación tras un pesado. Frente al gólem, se mueven, agarran y lanzan; frente al jabalí, tienen manos y empuje. Algunos manifiestan maná para potenciar el cuerpo.

#### 2.8.1 Ogros
**Por qué.** El gigante clásico de las Lindes y los pantanos; enseña a respetar el peso.
**Forma de pelear.** **Un golpe enorme que lanza y un cuerpo que gana el forcejeo.** Avanzan con paso largo, no corren, no esquivan; el jugador gana leyendo el aviso, entrando a las piernas y manejando la pared a su espalda. Se separan del gólem porque empujan, agarran y arrojan.
**Perfil.** Mov.: paso largo y pesado · Dist.: media (brazo largo, 2,5-3 m) · Agresividad: presiona sin esquivar · Evasividad: 0 · Pesado: lanza (`Knockback`) y gana el forcejeo · Herido: se enfurece, más daño y menos guardia · Grupo: pareja o pocos · Débil: las piernas (derribo), el vigor tras un pesado.

Stats relativos al ogro base (≈ cinco veces el peso de un goblin).

| Variante | Rol | Conducta | Stats | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Ogro bruto | Base | Garrote; pesado de arriba que lanza | 1 / 1 / 1 / 1 / 1 | 3-10 | — | Piernas, recuperación | Golpe Quebrantador |
| Ogro de guerra | Muro | Armadura y escudo de tablones; empuja de hombro hacia la pared | 1,2 / 1,3 / 1,1 / 1,2 / 0,9 | 20-35 | — | Espalda | Carga de Escudo, Desafío |
| Lanzarrocas | A distancia | Arroja rocas y luego carga | 0,9 / 0,8 / 1 / 0,9 / 1 | 8-18 | — | Cerca no tiene guardia | Flecha de Impacto (de cuerpo) |
| Ogro del pantano | Agarra | Agarra y arrastra; hay que ganar el forcejeo | 1,3 / 1,2 / 1,3 / 1,3 / 0,8 | 3-10 | Veneno | Rápidos y ligeros | Embestida de Hombro |
| Ogro chamán | Apoyo | Manifiesta maná: pisotón sísmico y Fortaleza a los ogros | 0,9 / 0,9 / 0,8 / 1 / 1 | 25-40 | — | Maná | Aliento de Guerra, Desafío |

**Jefe: Ogro Mayor.** Arrasa la sala lanzando muebles y presiona contra la pared; aprende a proteger la espalda. Inteligencia baja.

#### 2.8.2 Troles — *propuesta, forma corta*

| Criatura | Conducta | Stats (rel. ogro) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Trol de caverna | Se cura mientras no lo quemen; golpea rápido | 1,3 / 1 / 1,3 / 1 / 1 | 5-12 | — | Fuego, luz | Golpe Quebrantador |
| Trol del puente | Exige peaje, emboscada bajo el puente | 1,2 / 1,1 / 1 / 1,2 / 0,9 | 8-15 | — | Sorprendido, luz | Emboscada |
| Trol de hielo | Aliento helado; se ralentiza con fuego | 1,3 / 1,2 / 1,3 / 1,3 / 0,9 | 6-14 | Hielo, Congelación | Fuego | Abanico de Escarcha |

#### 2.8.3 Cíclopes — *propuesta, forma corta*

| Criatura | Conducta | Stats (rel. ogro) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Cíclope | Arroja rocas; el ojo es el punto débil | 1,1 / 1 / 1 / 1,1 / 0,9 | 10-20 | — | El ojo | Flecha de Impacto (de cuerpo) |
| Cíclope herrero | Martillo y yunque; rompe la guardia | 1,3 / 1,3 / 1,2 / 1,4 / 0,8 | 20-30 | Fuego | Espalda | Golpe Quebrantador |
| Cíclope vidente | Haz del ojo; ordena a los demás | 0,9 / 0,9 / 0,8 / 1 / 1 | 30-45 | Rayo | El ojo, maná | Rama de Relámpago |

---

### 2.9 Feéricos

**Qué comparte la familia.** **Engañan en vez de pegar**: ilusiones, copias, finta, teletransporte corto, robo. Poca vida y pericia alta; castigan el descuido y huyen. Contra ellos el jugador gana **leyendo quién es el real**, no aguantando. Frente al demonio, juegan; frente al bandido, no pelean: confunden. Manifiestan maná por naturaleza (es su juego). Débiles al golpe directo y al metal frío.

**Forma corta, una línea por criatura (todas propuestas):**

| Criatura | Conducta | Stats (rel. goblin) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|
| Hada | Vuela, ilusiones y brillo que ciega; huye cuando la tocan | 0,4 / 0,3 / 1 / 0,1 / 1,6 | 25-40 | Luz | Un golpe directo | Chispa de Alba, Velo de Humo |
| Duende | Roba un objeto y corre; copia que finta; teletransporte corto | 0,6 / 0,5 / 1,2 / 0,5 / 1,5 | 30-45 | — | Acorralado | Paso Fugaz, Daga Arrojadiza |
| Dríada | Ligada a un árbol: lo hace crecer, atrapa y encanta | 0,9 / 0,8 / 1 / 0,8 / 0,6 | 30-45 | Naturaleza | Lejos de su árbol | Toque de Alivio, Manto Sereno |
| Trasgo de niebla | Crea niebla y falsas siluetas en la sala | 0,6 / 0,5 / 1 / 0,5 / 1,2 | 35-50 | Hielo (niebla) | El fuego despeja | Velo de Humo, Abanico de Escarcha |

**Jefe: Reina de los claros** (idea): llena el claro de copias suyas; solo la real proyecta sombra. Inteligencia alta.

---

### 2.10 Dragones — *propuesta, a confirmar por el autor*

Nombre provisional: "dracónidos" está reservado a la raza humanoide (§2.1).

**Qué comparte la familia.** **Vida enorme, vuelo y aliento de área** (línea o cono). Dominan el espacio: desde el aire, obligan a buscar cobertura; en el suelo, barren con cola y garras. Cada escalón sube la inteligencia y la cantidad de recursos. Frente al gigante, atacan **a distancia y desde arriba**; frente al demonio, no huyen ni engañan, aplastan. Manifiestan maná de forma natural (el aliento). Débiles al frío o al agua según el color, y al ala herida.

**Forma corta, una línea por criatura:**

| Criatura | Escalón | Conducta | Stats (rel. ogro) | Pe | Elem. | Débil | Hab. |
|---|---|---|---|---|---|---|---|
| Dragonete | Común | Pequeño, sobrevuela y escupe chispas | 0,4 / 0,4 / 1 / 0,2 / 1,5 | 10-20 | Fuego | Poca vida | Dardo Ígneo |
| Guiverno | Élite | Dos patas y alas; pica en picada y vuelve | 1 / 0,8 / 1,2 / 0,8 / 1,5 | 20-35 | Veneno | Alas | Emboscada |
| Draco | Señor | Terrestre y blindado; aliento en cono | 2,5 / 2 / 1,5 / 3 / 0,9 | 35-55 | Variable | Vientre | Abanico de Escarcha, Dardo Ígneo |
| Dragón | Soberano | Vuela, aliento en línea, lee el campo | 6 / 4 / 2 / 5 / 1,2 | 55-85 | Variable | Ala herida | Varias, de su elemento |

**Jefe: Dragón anciano de la Linde.** Duerme sobre el tesoro; al despertar aprende a bajar al jugador del cielo. Inteligencia muy alta.

---

### 2.11 Aberraciones — *sin contenido; ideas propuestas*

Nombre del autor, para lo deforme. Todavía sin reglas; ideas sueltas para que las acepte, cambie o descarte:
- **Amalgama de carne**: varias criaturas fusionadas; cada parte pelea con su propio estilo.
- **Observador**: ojo flotante con varios haces; vigila y alerta.
- **Devorador de rostros**: copia el aspecto del último aliado caído y engaña al grupo.
- **Cosa del pozo**: tentáculos que salen del suelo, cierra salidas; sin cuerpo central visible.

---

### 2.12 Escalones dentro de una familia

**Regla del autor.** Toda familia tiene escalones, y **el escalón más alto se puede alcanzar desde cualquier cosa de la familia**. Ejemplo suyo: no se puede comparar un imp o un súcubo con el **Rey Demonio**, pero el Rey Demonio puede ser un imp evolucionado, un humano totalmente corrompido por energía demoníaca, o cualquier otra cosa, y sigue siendo de la familia demonio. Igual con el **elemental puro** sobre los manaformes ordinarios.

**Propuesta de cuatro escalones** (nombres míos, a decidir):

| Escalón | Qué es | Pericia típica | Cómo se alcanza |
|---|---|---|---|
| **Común** | Las variantes de las tablas | Según especie | — |
| **Élite** | Una variante con rol y pericia alta | +10 a +20 | Veteranía, rasgo (Astuto, Acorazado...) |
| **Señor** | Jefe de mazmorra, con libreta que aprende | +20 (plantilla de jefe) | Cualquier criatura de la familia que sobreviva y crezca |
| **Soberano** | Cabecilla de la familia; raro, de temporada o de mundo | 80-100 | Evolución, corrupción o fusión de cualquier criatura de la familia |

| Familia | Común (ejemplos) | Élite | Señor (jefes de arriba) | Soberano |
|---|---|---|---|---|
| Humanoides | Goblin, kobold, bandido | Chamán, rompeescudos | Caudillo goblin, Capitán hobgoblin, Jefe de banda | Un rey de su pueblo (por definir) |
| Bestias | Lobo, jabalí, araña | Cazador, Gran lobo | Madre de la manada, Colmillo Viejo, Reina tejedora | Una bestia legendaria (por definir) |
| Plantoides | Seta, enredadera | Árbol retorcido | Treant antiguo | Un bosque entero (por definir) |
| Constructos | Gólem de barro | Gólem de hierro, Guardián rúnico | Coloso de la fragua | Por definir |
| Manaformes | Slime, fuego fatuo | Manaforme elemental | Gran Masa, elemental menor | **Elemental puro** |
| No-muertos y corruptos | Esqueleto, zombi, acólito | Espectro, Oráculo | Caballero hueco, Gran Pontífice | Por definir |
| Demonios | Imp, súcubo, íncubo | Verdugo de ceniza | Barón del Cráter | **Rey Demonio** (imp evolucionado, humano corrompido...) |
| Gigantes | Ogro bruto, trol | Ogro de guerra, cíclope herrero | Ogro Mayor | Un titán (por definir) |
| Feéricos | Hada, duende | Trasgo de niebla | Reina de los claros | Por definir |
| Dragones | Dragonete | Guiverno | Draco | **Dragón** |

Los jefes de arriba ya tienen su libreta (`ia_enemigos.md` §6): el escalón sube la inteligencia (1 / 2 / 3-4 / 6+ aprendizajes) y la pericia, no la vida por sí sola.

---

### 2.13 Combinaciones: familia primaria y etiqueta secundaria

**Regla.** Una criatura tiene **una familia primaria**, que fija su forma de pelear (los 8 campos del §1.1), y puede llevar **una etiqueta secundaria** de otra familia, que **suma rasgos y debilidades sin cambiar el estilo**. La etiqueta se tira como el elemento o el rasgo actual (`Feature`, con pares prohibidos en `Forbidden`); no copia el perfil de la otra familia.

| Etiqueta | Suma | Cambia |
|---|---|---|
| Corrupto / no-muerto | Sin miedo, no huye, oscuridad, resiste veneno y sangrado | Débil a la luz; pierde la psicología de la primaria |
| Demonio | Fuego u oscuridad, drenaje | Débil a la luz y al metal bendito |
| Plantoide | Raíz o esporas, resiste el golpe, más vida | Débil al fuego; más lento |
| Constructo | Sin miedo, resiste veneno, rutina fija | Débil al óxido y al rayo |
| Bestia | Instinto, olfato, sentido de manada | Pierde el parry de la primaria |
| Humanoide | Lee y obedece órdenes | Gana moral (huye o se rinde) |

Ejemplos:
- **Sectario**: humanoide + corrupto (pelea en grupo con parry y órdenes, pero no huye y usa oscuridad).
- **Lobo osario**: bestia + no-muerto (rodea y muerde piernas, pero no huye ni se cansa; débil a la luz).
- **Sabueso infernal**: bestia + demonio (arrincona con fuego; débil al hielo y a la luz).
- **Goblin de las setas**: humanoide + plantoide (enjambre goblin con esporas; débil al fuego).
- **Treant podrido**: plantoide + no-muerto (un solo ritmo lento, sin miedo, con veneno y oscuridad).

---

## 3. Mazmorras sugeridas

| Mazmorra | Reino | Familias y especies | Idea |
|---|---|---|---|
| Cueva goblin | Cualquiera | Humanoides: goblins, kobolds. Bestias: murciélagos, lobos | La clásica de tier F: enjambre y cobardes |
| Bodega encantada | Corvenna | No-muertos: esqueletos, zombis. Bestias: arañas, murciélagos. Constructos: armaduras vivientes | Oscura, pasillos, emboscadas |
| Mina abandonada | Marhold | Humanoides: kobolds. Constructos: gólems, autómatas. Bestias: murciélagos | Trampas, derrumbes y un guardián |
| Raíz hueca | Selvarda | Plantoides: plantas. Bestias: arañas, serpientes, lobos | Zonas de control y emboscadas |
| Claro de las hadas | Selvarda | Feéricos: hadas, duendes, dríadas. Plantoides. Bestias: lobos | Engaño; quién es el real |
| Gruta marina | Ondar | Humanoides: hombres lagarto. Bestias: serpientes, murciélagos | Agua que ralentiza o emboscadas |
| Campamento bandido | Cualquiera | Humanoides: bandidos. Bestias: lobos, jabalíes | Humanos que leen; pruebas de lectura |
| Fortín hobgoblin | Marhold | Humanoides: hobgoblins, goblins, bandidos | Formación; ejército pequeño |
| Cenagal | Selvarda / Ondar | Manaformes: slimes, fuegos fatuos. Humanoides: hombres lagarto. Gigantes: ogros del pantano | Todo húmedo y lento |
| Guarida del ogro | Marhold / Selvarda | Gigantes: ogros, troles. Bestias: jabalíes | Peso, paredes y forcejeo |
| Cumbre del nido | Linde de Marhold | Dragones: dragonetes, guivernos, dragón. Gigantes: cíclopes | Aire y aliento; busca cobertura |
| Cripta de mímicos | Cualquiera | Manaformes: mímicos, elementales. Constructos | Nada es lo que parece |
| Santuario del culto | Cualquiera | No-muertos y corruptos: sectarios, esqueletos. Demonios | Humanos sin miedo; la Sima tiene un rostro |
| Pozo de la Sima | Linde | Aberraciones. Demonios | Lo deforme; tier alto |

---

## 4. Qué es nuevo y qué existe

| Necesidad | Estado |
|---|---|
| Pericia, memoria, catálogo de respuestas, fichas de ataque, `PreferredRange`, `Flees`, `CanDodge`, rasgos y elementos | **Existe** |
| **Familia como dato** (las 11) con una base común de los 8 campos | **Nuevo**: hoy solo hay `Species`; la familia sería un campo de `SpeciesData` |
| **Escalón** (común / élite / señor / soberano) como dato | **Nuevo**: se sostiene sobre `BossIntellect` y la plantilla de jefe, hoy solo en el borrador |
| **Etiqueta secundaria** (corrupto, demonio, plantoide...) | **Nuevo**: se suma a `Feature` y a la tabla `Forbidden` |
| Estilos de movimiento (círculo, zigzag, salto, vuelo, reptar, enterrarse) | **Nuevo**; vuelo y techo necesitan cuerpo propio (murciélagos, hadas, demonios, dragones) |
| Evasividad en grados (0-3) y esquivar en slimes y jabalíes | **Nuevo**: hoy `CanDodge` es sí/no |
| Perfil de agresividad ("espera / presiona / embosca") | **Nuevo**, sobre `Pace` y fichas |
| Disparadores del pesado por especie | **Nuevo**, extiende `ChooseCombo` |
| Reacción al estar herido (enfurecer, soltar crías, huir al agua, enterrarse, disolverse, desarmarse) | **Nuevo**, generaliza `Flees` y `Splits` |
| Moral por familia (humanoide huye; no-muerto, constructo y manaforme no) | **Nuevo**, generaliza `Flees` |
| **Peso enorme, lanzar y agarrar** (gigantes) | **Existe a medias**: `Weight`, `Knockback` y la cuenta de empuje están; faltan agarre y el pesado que lanza por los aires |
| **Regeneración** (troles) y **ilusiones, copias, robo** (feéricos) | **Nuevo** |
| **Aliento de área** (línea y cono) y vuelo sostenido (dragones) | **Nuevo**; `Reach` y `Radius` cubren el área, no el vuelo |
| **Disfraz** (mímicos): objeto que se activa al tocarlo | **Nuevo** |
| Roles de grupo por variante | **Nuevo**, sobre las órdenes del líder |
| "Debilidad que protege" como dato consultable | **Nuevo**; `Armoured` y `BleedFromBehind` son casos sueltos |
| Estados nuevos (telarañas, agarre, grito, mirada, drenaje, niebla) | **Nuevo** |
| Rasgos nuevos (Enraizado, Volador, Enterrado) | **Nuevo** |
| **Maná en todo enemigo** (todos lo tienen; pocos lo manifiestan) | **Nuevo**: el dato de "manifiesta" decide quién tiene **Hab.**; ver `magia_lore.md` |
| Habilidades del fondo común usadas por enemigos | **Nuevo**, depende de `magia_lore.md` y del sistema de recetas |
| Cuerpos nuevos (una por especie sin cuerpo hoy; los gigantes, dragones, constructos y demonios necesitan escala) | **Nuevo**: procedural por código, o Blender si no varía |

---

## 5. Dudas para el autor

1. **El Rey Demonio.** `MUNDO.md` define al Rey Demonio como el nombre que los invocados dan a **la Sima** (el Primer Núcleo, sin cuerpo); aquí se lo trata como cabecilla de la familia Demonios. ¿Es el mismo (el Heraldo de cada temporada, un demonio) o dos cosas distintas?
2. **Dragones.** Nombre provisional y familia a confirmar; "dracónidos" queda para la raza humanoide.
3. **Dríadas.** Las puse en Feéricos (tú las nombraste ahí); podrían ser también Plantoides con etiqueta feérica.
4. **Armaduras vivientes.** Las puse en Constructos; el Caballero hueco (jefe de no-muertos) es una armadura también. ¿Se mantiene la frontera (constructo = hecho por alguien, no-muerto = recuerda)?
5. **Elementales.** Quedan como escalón alto de los manaformes; falta decir desde qué tier y cuántos elementos (fuego, hielo, rayo, naturaleza como en el código, u otros).
6. **Escalones.** ¿Los cuatro nombres (común, élite, señor, soberano) y el hecho de que todas las familias tengan soberano? Propongo que solo algunas, al principio.
7. **Aberraciones, demonios, feéricos y dragones** están en forma corta o sin contenido; ¿cuáles se amplían primero a 5 variantes por especie?
8. **Quién manifiesta maná.** Si toda criatura tiene maná y pocas lo manifiestan, hace falta decidir qué variantes de este catálogo lo hacen (las de columna Hab.) y por qué. Depende de lo pendiente en `magia_lore.md`.

## 6. Respuestas del autor (2026-11-17, segunda tanda) — pendiente de integrar arriba
- **Estructura aceptada** ("sí, está bien así"), incluidos los escalones.
- **Rey Demonio:** cada temporada es un demonio cualquiera de la familia Demonios, de cualquier especie, pero totalmente poderoso: un enemigo que evolucionó. Lo es hasta que lo derrotan. Choca con `MUNDO.md`, que lo define como el nombre de la Sima, sin cuerpo: hay que ponerlos de acuerdo.
- **Reyes de cada familia:** rey bestia, rey feérico, rey elemental, rey no-muerto... Su poder e influencia no se comparan con los del Rey Demonio. Los reyes humanoides son los típicos: influyentes y ricos, con castillos, no necesariamente fuertes; algunos sí (un rey elfo bueno con la magia, algún rey humano que pelea o hace magia). Es lore, no sistema.
- **Evolución por tier, sin recolores:** un lobo de tier F es un lobo común; en tier B será un lobo elemental, un lobo feérico, un hombre lobo. Las variantes fuertes son criaturas distintas, no el mismo modelo con otro color.
- **Mezcla de familias, como los tipos de Pokémon:** una criatura puede tener dos familias y recibe las pasivas de las dos, así que tiene más pasivas que una de una sola familia. Ejemplos del autor: goblin zombi (humanoide + no-muerto), demonio no-muerto, dragón no-muerto, dragón demonio, lobo feérico (bestia + feérico, un lobo con poderes de la naturaleza). Implica que **cada familia da pasivas propias**: falta escribirlas.
- **Dríadas:** feérico + plantoide.
- **Armaduras vivientes:** constructos.

---

## 7. Criaturas míticas (2026-11-21, por detallar)
Pedido del autor: sumar vampiros, hombres lobo y más criaturas míticas, con poco lore; por ahora solo enemigos de mazmorra.
- **Vampiros**, en tres grados: recién convertido (algunos poderes), vampiro pleno y **líder de clan** (no es el Rey Demonio). Viven en Ascuria como clan. Familia propuesta: No-muertos, con etiqueta de Demonios. Débiles a la plata y la luz.
- **Hombres lobo**: individuales y salvajes. Familia propuesta: Bestias, con etiqueta de Humanoides. Débiles a la plata.
- **Otras criaturas míticas (aprobadas el 2026-11-21)**: grifo, quimera y mantícora (Bestias); minotauro (Humanoides); sirena (Feéricos, en Ondar) y banshee; basilisco, hidra y guiverno (Dragones); moho devorador y mímico del abismo (Aberraciones). Falta el perfil de pelea y los recursos de cada una.
