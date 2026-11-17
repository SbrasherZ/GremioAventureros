> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Armaduras y ranuras de equipo

Se apoya en DISENO.md (Dos manos, Armaduras, Items por partes, Rareza, Forja y planos, Modelo 3D generado, Estadísticas, Combate), en HABILIDADES.md (potencia, pasivas por clase y su presupuesto de puntos, movesets por familia de arma, Hábito de Hierro y Sin Peso), en `investigacion/clases.md` §6.4 (tier mínimo del equipo) y en los borradores `economia.md` §4 (valor, reparación), `oficios.md` §4 (planos, forja, firma), `clases_ocultas.md` (Espadachín mágico) y `construcciones.md` §7 (primitivas por código, que se reutilizan aquí).

Familias de arma que ya existen en el código: espada, katana, estoque, daga, hacha, maza, lanza, arco, ballesta, bastón, varita, foco oscuro, símbolo sagrado, escudo, guanteletes.

Contenido:
1. Ranuras del personaje
2. Ligera, media y pesada: reglas y números
3. Rarezas y efectos en armaduras
4. Accesorios
5. Generación procedural de armaduras
6. Requisito de tier
7. Durabilidad y reparación
8. El estilo de dos armas
9. Decisiones para el autor y observaciones

---

## 1. Ranuras del personaje

### 1.1 Propuesta: 10 ranuras
| Ranura | Qué va | Notas |
|---|---|---|
| **Mano principal** | Arma de una o dos manos | Decidido |
| **Mano secundaria** | Arma de una mano, escudo o foco (varita, foco oscuro, símbolo sagrado) | Decidido: un arma en cada mano si ambas son de una mano; la de dos manos ocupa las dos; el escudo va en la secundaria |
| **Cabeza** | Casco, capucha, sombrero, diadema | |
| **Torso** | Peto, cota, jubón, túnica (incluye los brazos hasta el codo) | La pieza que más pesa en defensa y penalización |
| **Manos** | Guantes, guanteletes, brazales (codo a dedos) | **La que más se ve en primera persona** |
| **Piernas** | Grebas, pantalón, faldón **y botas** | Pies incluidos |
| **Anillo** ×2 | Anillos | Ítem barato de generar |
| **Amuleto** | Colgante | |
| **Capa** | Capa, manto, tabardo largo | Mayormente cosmética (§4.3) |

### 1.2 Por qué cuatro de armadura y no más
Cada ranura de armadura cuesta **mallas base hechas a mano** (×3 pesos, ver §5). Comparación:

| Ranuras de armadura | Mallas base mínimas | Qué se pierde |
|---|---|---|
| 3 (cabeza, cuerpo con manos, piernas) | 9 | Los guantes, que son lo que el jugador ve todo el tiempo en primera persona |
| **4 (cabeza, torso, manos, piernas)** | **12** | Hombreras, cinturón y botas como ranura propia: van como **partes** de otra pieza (§5.2) |
| 6 (+ hombros, + pies) | 18 | Nada, pero +50 % de arte y más inventario que ordenar |

**Recomendación: 4.** Hombreras, cinturón y botas existen igual como partes generadas dentro de torso y piernas.

**Guanteletes de Luchador**: son un arma de dos manos (ocupa ambas manos de arma). Si el personaje los lleva, la ranura de armadura **manos** sigue dando sus números, pero su malla se oculta y se ve el arma.

---

## 2. Ligera, media y pesada: reglas y números

### 2.1 Reglas decididas
- **Ligera**: no penaliza.
- **Media**: reduce la velocidad de ataque.
- **Pesada**: reduce la velocidad de ataque y de movimiento; compensable con habilidades (por ejemplo, Hábito de Hierro del Caballero, HABILIDADES.md §4.4).
- La vía no prohíbe equipo; da bonos (las dos vías del Guerrero pueden usar media).

### 2.2 Cada pieza tiene su peso
El peso es **de cada pieza**, no del conjunto: se puede llevar casco pesado y torso ligero. Penalizaciones por pieza (se suman):

| Pieza | Media: vel. de ataque | Pesada: vel. de ataque | Pesada: movimiento |
|---|---|---|---|
| Torso | −4 % | −6 % | −6 % |
| Cabeza, manos, piernas (cada una) | −2 % | −3 % | −3 % |
| **Conjunto completo** | **−10 %** | **−15 %** | **−15 %** |

Ejemplo: torso pesado + resto ligero = −6 % y −6 %. Mezclar es una decisión de build, no un error.

### 2.3 Qué da cada peso (para que la ligera no sea siempre la mejor)
Defensa reduce el daño físico; resistencia mágica, el daño de elementos y las duraciones de Maldición y Miedo.

`Reducción = valor ÷ (valor + K)`, con **K = 100 en F** y ×1,6 por tier. La defensa base de los items también crece ×1,6 por tier, así que un conjunto de su tier reduce siempre lo mismo y uno de un tier anterior queda corto.

| Conjunto completo, Común, tier F | Defensa | Reducción física | Res. mágica | Reducción mágica | Firmeza (empujes) |
|---|---|---|---|---|---|
| Ligera | 20 | 17 % | 20 | 17 % | — |
| Media | 36 | 26 % | 14 | 12 % | −25 % distancia de empuje |
| Pesada | 56 | 36 % | 8 | 7 % | −50 % distancia de empuje |

Reparto por pieza: torso 40 %, piernas 25 %, cabeza 20 %, manos 15 %.

**Lectura**: la ligera protege poco del golpe pero bastante de la magia: es buena contra chamanes, lanzadores y mazmorras de elementos; la pesada, contra golpes y empujes. Cada una tiene su mazmorra.

### 2.4 Lo que no hace la armadura (a propósito)
- **No cambia el costo de vigor** del esquive ni del bloqueo (no está en las reglas decididas; la pasiva Sin Peso del Ladrón ya juega con eso).
- **No exige Fuerza.** La Fuerza sube el peso que se puede cargar (DISENO.md); se propone que eso afecte solo al **inventario**, no a la armadura (decisión 4).

### 2.5 Qué compensa la pesada
| Fuente | Efecto |
|---|---|
| Hábito de Hierro (Caballero, regla) | Sin penalización de movimiento |
| Efecto de rareza "Bien ajustada" (§3.2) | −1 punto de penalización de ataque por pieza |
| Propuesta: pasiva **Costumbre del Peso** en las vías Fuerza (Guerrero) y Escudo (Caballero) | −50 % de la penalización de velocidad de ataque de armadura media y pesada |

---

## 3. Rarezas y efectos en armaduras

### 3.1 Cantidad de efectos por rareza
Las seis rarezas del juego. En armas, la rareza alta trae habilidad activa (DISENO.md); **en armaduras se propone no tener activas**: las teclas de habilidad del item ya las usan las dos manos (`interfaz.md` §2), y una armadura con botón propio llenaría la barra.

| Rareza | Bonos | Pasiva | Extra |
|---|---|---|---|
| Común | — | — | Solo valores base |
| Poco común | 1 | — | |
| Raro | 2 | — | |
| Épico | 2 | 1 | |
| Legendario | 3 | 1 | |
| Mítico | 3 | 1 | 1 **regla con contrapartida** (como las pasivas de regla de clase) |

### 3.2 Catálogo de efectos (tier F; ×1,6 por tier en los numéricos)
**Bonos** (números):
| Bono | Valor en F | Solo en |
|---|---|---|
| +1 a 3 a una estadística | — | |
| +vida máxima | +3 a 6 % | |
| +vigor máximo | +5 a 10 | |
| +regeneración de vigor | +5 a 10 % | |
| +defensa / +res. mágica | +10 a 25 % del valor base de la pieza | |
| +resistencia a un elemento | +10 a 20 % | |
| −duración de un estado | −15 a 30 % | |
| +velocidad de movimiento | +2 a 4 % | Ligera |
| **Bien ajustada**: −1 punto de penalización de ataque | — | Media y pesada |

**Pasivas** (condicionales, del estilo de las de clase):
- *Espinas*: devuelve el 10 % del daño cuerpo a cuerpo recibido.
- *Respiro*: al bloquear un golpe, +5 vigor.
- *Paso ligero*: tras esquivar, Celeridad 1 s (una vez cada 6 s).
- *Último muro*: al bajar de 30 % de vida, Guardia 4 s (una vez cada 60 s).
- *Sangre fría*: inmune a Sangrado.
- *Pisada de pluma*: 30 % de no activar trampas de presión.
- *Ojo de la tormenta*: −50 % de daño de rayo mientras se está mojado.

**Reglas de Mítico** (siempre con contrapartida): *Coraza viva* (la defensa sube +2 % por cada golpe recibido hasta +20 %; se pierde al esquivar); *Manto del Umbral* (una vez por mazmorra, un golpe mortal deja con 1 de vida; a cambio, −10 % de vida máxima).

### 3.3 Juego del artesano (propuesta chica)
Tres o más piezas forjadas con la **misma firma** (`oficios.md` §4.5) dan +5 % de defensa y unifican colores y adornos. Mueve la economía (comprarle todo a un mismo herrero o curtidor) sin agregar un sistema de conjuntos con nombre.

### 3.4 Valor
Como en `economia.md` §4.1: **cada pieza vale lo que un arma de su tier, rareza y material ×0,6**. Accesorios ×0,4; capa ×0,3.

---

## 4. Accesorios

Ítems **baratos de generar** (rígidos, sin deformarse con el cuerpo) y baratos de equilibrar (solo números y pasivas).

### 4.1 Anillos (×2)
- **Forma por código**: aro (Torno de sección redonda, plana o facetada) + engarce (2-6 garras: Extrusión) + gema opcional (Facetado, color por elemento) + grabado (repetidor de motivos de `construcciones.md` §7.4).
- **Efectos**: bonos de estadística y de elemento; desde Épico, una pasiva. Dos anillos iguales no suman la misma pasiva.
- En primera persona se ven en la mano: vale la pena que brillen con su rareza.

### 4.2 Amuleto
- **Forma**: cadena (repetidor de eslabones: Torno de anillo) + colgante (Torno, Facetado o figura del motivo del reino).
- **Efectos**: resistencias y −duración de estados (es el ítem "contra" de cada mazmorra), y desde Raro una pasiva. El Supersticioso (`rasgos_y_partes.md`) lo cuenta como amuleto de la suerte.

### 4.3 Capa
- **Forma**: una malla base con 4-6 huesos que siguen el movimiento (sin simulación de tela), o la tela simulada de Unity solo para el personaje propio. Color, borde y **emblema** por código (el mismo generador del estandarte del gremio).
- **Efectos**: mínimos (+res. mágica baja) o ninguno. Es sobre todo **identidad**.
- **Propuesta para una decisión abierta** (DECISIONES.md, "qué recibe quien entra con el código del gremio"): **la capa del gremio**, con el emblema y los colores del gremio cuyo código usó. Cosmética, sin poder, visible para todos y en la placa compartible.

---

## 5. Generación procedural de armaduras

### 5.1 El problema
Un arma es rígida: se arma con piezas por código (ya existe). Una armadura **se deforma con el cuerpo animado**: hombros, codos, rodillas. Generarla entera por código exige pesar vértices a huesos, y eso falla feo en las articulaciones. DISENO.md ya decidió el enfoque: **piezas base modeladas a mano con variación de proporción, color y material**.

### 5.2 El enfoque de menor costo: base + máscaras + formas + partes rígidas
Una armadura es:

```
Pieza = malla base (a mano, con huesos)         ← la silueta: qué es (peto, cota, jubón)
      + material por código (máscara RGBA)       ← de qué está hecha
      + proporción por código (2-3 formas)        ← más ancha, más larga, más voluminosa
      + partes rígidas por código, sobre huesos   ← hombreras, coderas, rodilleras, hebillas, gemas, runas
      + emblema y colores del gremio (tabardo)    ← identidad
      + brillo de rareza                         ← ribetes y runas que emiten
```

**(a) Malla base.** Una por ranura y peso: 4 × 3 = **12**. Cada malla viene pintada con una **máscara de 4 canales**: R = metal, G = cuero, B = tela, A = adorno (ribetes, costuras). El código tiñe cada canal con el material del item (§5.3). Así la misma cota puede ser de hierro con cuero negro o de bronce con cuero rojo.

**(b) Formas de proporción.** Cada malla base trae 2-3 *blend shapes* que el código mezcla por semilla: ancho de hombros, largo del faldón, volumen (acolchado). Dos petos de la misma base no se ven idénticos.

**(c) Partes rígidas sobre huesos.** Lo que no necesita deformarse se genera con las primitivas de `construcciones.md` §7.2 y se pega a un hueso:

| Ranura | Partes rígidas (0-N por semilla) | Hueso |
|---|---|---|
| Cabeza | **Casco entero por código**: cúpula (Torno), visera o nasal (Extrusión), carrilleras (Tabla curva), cresta, plumas (Lona fina) o cuernos (Rama) | Cabeza (rígido: no hace falta malla base para cascos) |
| Torso | Hombreras (1-3 láminas: Extrusión en arco), gorjal, hebillas, cinturón con hebilla (Extrusión + Caja), remaches (repetidor) | Clavículas, columna, cadera |
| Manos | Placas de guantelete por falange (Tablas finas), brazal (Extrusión cilíndrica), gemas | Antebrazo, mano, dedos |
| Piernas | Rodilleras (Torno de cúpula), placas de greba (Extrusión), punteras (Facetado) | Rodilla, tibia, pie |

Las partes rígidas son las que más **cambian la silueta** y salen gratis una vez hecho el generador de muebles y armas. Los cascos, enteramente por código, son el ejemplo más claro: no piden arte por casco.

**(d) Ligera sin malla rígida.** La ropa ligera (capuchas, jubones, pantalones de tela) usa solo malla base + máscara + formas, más adornos de tela (Lona fina pegada: fajín, pañuelo).

**(e) Rareza a la vista.** Común: sin adornos. Raro: ribetes del canal A en metal pulido. Épico: runas que emiten con el elemento de su efecto. Legendario: + partículas leves. Mítico: + una parte rígida única (aura, halo, llamas sobre las hombreras).

### 5.3 Datos de una armadura
Igual que un arma: semilla + unos pocos números.

| Campo | Ejemplo |
|---|---|
| Ranura y peso | Torso, media |
| Malla base (de la lista de la ranura) | "cota de anillas" |
| Material principal / secundario | Acero / cuero oscuro |
| Formas (0-1 cada una) | hombros 0,7, faldón 0,3, volumen 0,5 |
| Partes rígidas (lista de piezas con semilla) | 2 hombreras de 3 láminas, cinturón con hebilla cuadrada |
| Tier, rareza, efectos | E, Raro, +2 CON, +15 % res. fuego |
| Durabilidad | 87 / 100 |
| Historia y firma | Forjada por *Tal* en *Poblado*; resistió a *Gruñaz el Desdentado* |

**Nombre generado** por piezas traducibles (decidido): *Cota de acero templado de las Ascuas* = familia + material + calidad + sufijo de efecto.

### 5.4 Primera persona
En primera persona el jugador ve **antebrazos y manos** casi todo el tiempo. Propuesta: los brazos de primera persona son una malla aparte (lo habitual) que comparte el mismo generador: manga del torso + pieza de manos + partes rígidas de antebrazo y mano. El artista hace **3 mangas** (una por peso) y **3 manos** para la vista en primera persona.

### 5.5 Qué necesita del artista
| Encargo | Cantidad | Nota |
|---|---|---|
| Mallas base con huesos, máscara RGBA y 2-3 formas | 12 (4 ranuras × 3 pesos) | Torso pesado, cota, jubón, túnica; grebas, pantalón; guantes, guanteletes; capucha (los cascos son por código) |
| Brazos de primera persona (manga + mano) | 6 | La pieza con más pantalla de todo el juego |
| Capa base con huesos | 1 | |
| Shader de armadura (máscara → 4 materiales, emisión de runas) | 1 | Compartido con armas |
| Segunda silueta por ranura y peso (más adelante) | +12 | Variedad extra cuando haga falta |

Total para empezar: **~19 mallas**. Todo lo demás (cascos, hombreras, rodilleras, hebillas, gemas, anillos, amuletos, colores) es código.

**Variedad de cuerpo**: si el personaje tiene un control de complexión, cada malla base necesita la misma forma (*blend shape*) con el mismo nombre. Recomiendo **altura por escala de huesos** (gratis) y **un solo control de complexión**. Cada control más multiplica el trabajo en las 19 mallas.

---

## 6. Requisito de tier

Para que un veterano no le pase su equipo al personaje nuevo del linaje (que comparte baúl) y arrase en F.

- Todo item tiene un **tier mínimo** (`investigacion/clases.md` §6.4): el del material o el de la mazmorra donde salió.
- Con un personaje de tier **menor** al del item:
  - se puede equipar (no frustra ni rompe el comercio);
  - **los efectos de rareza quedan apagados** (decidido en esa investigación);
  - **los valores base se recortan** al máximo de un item de tier del personaje (propuesta nueva: sin esto, una espada común de S sigue haciendo daño de S en F).
- En la ficha del item, los números apagados se ven grises con el motivo ("Requiere tier C").
- La **sincronía** de la misión de ascenso con mentor (`mazmorras_y_misiones.md` §7.9) usa la misma regla al revés: el mentor baja al tier de la misión con su equipo recortado.

---

## 7. Durabilidad y reparación

**Recomendación: sí, liviana**, alineada con `economia.md` §4.4.

| Regla | Valor |
|---|---|
| Desgaste por mazmorra | 5-15 % (más si se muere o se bloquea mucho) |
| A 0 % | El item **no se rompe**: queda **Mellado** (−50 % de sus valores base, efectos apagados) hasta repararlo |
| Reparar con herrero NPC | 10 % del valor por cada 100 % de durabilidad (`economia.md` §4.4) |
| Reparar con herrero jugador | Precio libre, con lingotes; repara mejor (`oficios.md`) |
| Durabilidad máxima | −2 % por reparación completa; pasadas ~25, conviene desguazarlo (sumidero de items y fuente de planos) |
| NPC y viewers del chat | Desgaste abstracto: el gremio descuenta la reparación de su paga (ingreso de la fragua del gremio, `construcciones.md` §4.4) |

**Por qué sí**: es un sumidero de dinero chico y constante, da trabajo al herrero jugador, y la durabilidad máxima que baja saca items del mercado sin que haga falta la muerte. **Por qué liviana**: romper el item del todo es un castigo que se suma al de la muerte; el estado Mellado avisa sin destruir.

**Castigo por muerte** (sin decidir en DECISIONES.md): si se pierde lo que se llevaba, la durabilidad importa menos; si se suaviza, la durabilidad pasa a ser el sumidero principal de items. Las dos cosas encajan con esta propuesta.

---

## 8. El estilo de dos armas

Estilo importante para el autor (Asesino, Guerrero). DISENO.md deja abierto si tiene clase o rama propia; candidatas: una clase oculta de hojas gemelas para el Guerrero y pasivas de ambidiestro en Guerrero y Ladrón.

### 8.1 Reglas base (para todos)
- Cualquiera puede llevar dos armas de una mano (decidido). Sin ayuda de clase:
  - la **cadena básica alterna manos** (principal, secundaria, principal, secundaria): 4 golpes en el tiempo en que un arma sola da 3;
  - el golpe de la secundaria hace **50 %**;
  - el **pesado cargado** es un golpe cruzado con las dos (2 × 70 % del pesado);
  - **parry** sí (ventana normal); **bloqueo** sostenido: "guardia cruzada" que absorbe el 50 % (el escudo, 80 %) y gasta ×1,5 vigor;
  - efectos de los items: los **bonos** de las dos armas se suman, pero el mismo bono repetido cuenta la segunda vez al 50 %; los efectos **al golpear** de cada arma solo se aplican en sus golpes; la **habilidad activa** de cada arma va en su tecla propia (`interfaz.md` §2).
- Las habilidades de clase usan la mano principal salvo que la habilidad o una pasiva diga otra cosa.

### 8.2 Comparación (provisional, potencia 100 por golpe de una mano, cadena de 2,4 s)
| Estilo | Daño de la cadena básica | Índice | Defensa | Lo bueno | Lo que cuesta |
|---|---|---|---|---|---|
| Arma + escudo | 3 × 100 = 300 | 100 | Bloqueo 80 % | Aguanta, bloquea sin esquivar | Menos daño |
| Dos armas, sin pasiva | 2 × 100 + 2 × 50 = 300 | 100 | Guardia cruzada 50 % | Efectos y activa de dos armas | Defensa floja |
| **Dos armas con pasiva de clase** (§8.3) | 2 × 100 + 2 × 80 = 360 | **120** | Ninguna (la pasiva quita el bloqueo) | El mayor daño sostenido; dos activas | Depende de esquive y parry |
| Arma a dos manos | 2 × 175 = 350 | 117 | Bloqueo pobre | Pesados enormes, empujes, rompe guardias | Lenta; pide Fuerza |

Lectura: sin ayuda de clase, dos armas **iguala** el daño del arma y escudo y cambia defensa por efectos; con la pasiva, es el estilo de **más daño sostenido y menos defensa**. El arma a dos manos queda cerca en daño pero gana en golpe único y control.

### 8.3 Pasivas de ambidiestro (propuesta)
| Clase | Dirección | Pasiva | Efecto |
|---|---|---|---|
| Guerrero | Ímpetu | **Dos Filos** (regla) | Con un arma de una mano en cada mano: la secundaria hace 80 % y la cadena básica suma un 5.º golpe; Tajo Ancho y Remolino de Acero golpean con las dos armas (+30 %). A cambio: sin guardia cruzada y −10 % de daño de pesados |
| Ladrón | Filo | **Mano Izquierda** (numérica) | Daño de la secundaria +6 / 12 / 18 / 24 / 30 puntos (de 50 % a 80 %); Puñalada Doble da una puñalada con cada mano |

Costo en el presupuesto de pasivas (HABILIDADES.md §4.3): cada clase pasa de 8 a 9 pasivas (Guerrero: 64 → 69 puntos para comprar todo; Ladrón: 64 → 73). Con 30 puntos al nivel 30 se sigue cubriendo menos de la mitad: el equilibrio de §4.3 se mantiene.

**Especializaciones que lo llevan más lejos** (para cuando se diseñen): **Gladiador** (Guerrero, Fuerza): dos armas y espectáculo de arena, golpes que se encadenan entre manos; **Asesino** (Ladrón, Filo): dos dagas, ejecuciones con ambas; **Duelista** (Ladrón, Filo): arma y daga de parry (la secundaria mejora el parry, no el daño). Son tres formas distintas de dos armas, cada una con su frase (regla de DISENO.md).

### 8.4 La clase oculta de hojas gemelas
El Guerrero tiene una sola oculta y hoy es el Espadachín mágico (`clases_ocultas.md` §3.1). Opciones:

| Opción | Qué pasa | A favor | En contra |
|---|---|---|---|
| **A** | Se queda el Espadachín mágico; las dos armas viven en las pasivas (§8.3) y en Gladiador, Asesino y Duelista | Cero rediseño | Dos armas no tiene una identidad de "clase" |
| **B** | Hojas gemelas reemplaza al Espadachín mágico | Identidad fuerte | Se pierde un concepto ya elegido por el autor |
| **C** | **Hojas Gemelas** pasa a ser la oculta del Guerrero (**Guerrero × Luchador**); el **Espadachín mágico** pasa a ser la oculta del **Hechicero** (Hechicero × Guerrero: el mago que pelea cuerpo a cuerpo); el **Rompehechizos** se archiva | Los dos conceptos sobreviven; el Luchador, que no era pareja de ninguna oculta, gana una (observación de `clases_ocultas.md`) | Hay que rehacer el Espadachín mágico sobre las habilidades base del Hechicero; se pierde el Rompehechizos, el más situacional |

**Recomendación: pasivas de §8.3 en cualquier caso, y la opción C** si las dos armas son una prioridad de identidad (lo son, según el autor). Si se prefiere no tocar `clases_ocultas.md`, la A cubre lo esencial.

**Hojas Gemelas** (boceto en el formato de `clases_ocultas.md`):
- **Fantasía**: dos espadas que nunca se detienen; el Guerrero que pelea con el ritmo del Luchador.
- **Condición**: 500 enemigos derrotados con un arma en cada mano; 100 cadenas de 8 golpes seguidos sin recibir daño con dos armas; 30 parries con dos armas.
- **Peregrinaje**: un viejo maestro de arena le pide vencer, en la arena del gremio, a un rival que solo pelea con una espada (el Jefe puede convertirlo en exhibición).
- **Mecánica — Vaivén**: cada golpe que alterna de mano suma **Impulso** (0 a 5); recibir un golpe lo baja a 0. Varias variantes consumen el Impulso.

| Base | Variante |
|---|---|
| Tajo Ancho | **Tajo Gemelo**: dos conos alternos (uno por mano), 2 × 55 % + Sangrado |
| Embestida de Hombro | **Paso Cruzado**: desplazamiento atravesando al enemigo, golpe con las dos al pasar; con Impulso 5, invulnerable |
| Aliento de Guerra | **Ritmo de Acero**: Celeridad 8 s y el Impulso no se pierde al recibir el primer golpe |
| Golpe Quebrantador | **Tijera**: dos golpes cruzados; consume el Impulso, +30 % por punto |
| Remolino de Acero | **Vendaval de Hojas**: tres giros más cortos con las dos armas |

- **Defecto**: no puede usar escudo ni arma a dos manos mientras está en esta vía (si los equipa, las variantes vuelven a la base); recibe +10 % de daño.
- **Rol**: el mayor daño sostenido cuerpo a cuerpo contra un objetivo; necesita un tanque.
- **Animación**: 0 clips nuevos (usa el moveset de dos armas, §8.5); la forma plena en B, un clip (regla "la especialización anima una vez").

### 8.5 Costo de animación
HABILIDADES.md §3.1 cuenta 7 movesets, uno de ellos **dagas**. Propuesta: que ese moveset sea **"dos armas"** y sirva igual para daga y daga, espada y daga, espada y espada o hacha y maza: los clips son los mismos, solo cambia el largo del arma (ajuste de alcance y del momento del impacto por código). **Costo extra del estilo: 0 movesets**; solo hay que pensar los clips de la familia dagas para armas de cualquier largo desde el principio.

---

## 9. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | Ranuras | **10**: dos manos (decidido), cabeza, torso, manos, piernas, 2 anillos, amuleto y capa. Hombreras, cinturón y botas como partes, no ranuras. |
| 2 | Penalización por pieza (media −2/−4 %; pesada −3/−6 % de ataque y de movimiento) | **Aceptar para probar.** Conjunto completo: media −10 %, pesada −15 % y −15 %. |
| 3 | Ligera con más resistencia mágica; pesada con defensa y firmeza | **Sí.** Cada peso tiene mazmorras donde conviene. |
| 4 | ¿La Fuerza (peso que se carga) afecta a la armadura? | **No**: solo al inventario. Menos sistemas que explicar. |
| 5 | ¿Armaduras con habilidad activa? | **No.** Pasivas y, en Mítico, una regla con contrapartida. Las activas quedan en las armas. |
| 6 | Generación: 12 mallas base con máscara y formas + partes rígidas por código + 6 brazos de primera persona | **Sí.** Es el enfoque que ya fijó DISENO.md, llevado al mínimo de arte (~19 mallas). |
| 7 | Requisito de tier: efectos apagados **y valores base recortados** al tier del personaje | **Sí.** Sin el recorte, el baúl del linaje rompe F. |
| 8 | Durabilidad | **Sí, liviana**: sin romper, estado Mellado a 0 %, durabilidad máxima que baja. |
| 9 | Capa del gremio como lo que recibe quien entra con el código | **Sí**: cosmético, visible, sin poder. |
| 10 | Dos armas: reglas base para todos + pasivas Dos Filos (Guerrero) y Mano Izquierda (Ladrón) | **Sí.** |
| 11 | Clase oculta de hojas gemelas | **Opción C** (Hojas Gemelas para el Guerrero, Espadachín mágico al Hechicero, Rompehechizos archivado), o la A si no se quiere tocar `clases_ocultas.md`. |
| 12 | El moveset "dagas" pasa a ser "dos armas" | **Sí.** Cero costo extra si se decide antes de animar. |

### Observaciones
- **Contradicción a vigilar**: `clases_ocultas.md` §3.1 y DISENO.md ponen al Espadachín mágico como oculta del Guerrero. La opción C lo cambia; si se acepta, hay que actualizar los dos documentos y rehacer sus cinco variantes sobre las habilidades del Hechicero.
- **Presupuesto de pasivas**: sumar Dos Filos y Mano Izquierda cambia la cuenta de HABILIDADES.md §4.3 (8 → 9 pasivas en dos clases). No rompe la regla de "menos de la mitad", pero hay que actualizar la tabla.
- **Dos activas a la vez**: dos armas dan dos habilidades de item. Es parte del atractivo, pero puede dejar al estilo por encima en mazmorras cortas. Si pasa, compartir el enfriamiento entre las dos.
- **Escala por tier ×1,6** en defensa: es una suposición para que la reducción se mantenga estable. Hay que cruzarla con el daño de los enemigos por tier (`enemigos.md` expresa daño en % de vida del tier, compatible con esta idea).
- **Arte**: las 19 mallas son la parte cara y la que pide un artista con experiencia en personajes (huesos, pesos, formas). Lo demás es código que reutiliza las primitivas de muebles y armas.
- **Viewers del chat**: no eligen equipo (decidido). Su NPC recibe un conjunto por defecto de su clase y tier (por ejemplo, Guerrero: media; Caballero: pesada; Ladrón y lanzadores: ligera) y el botín que encuentra se le equipa solo si es mejor.
