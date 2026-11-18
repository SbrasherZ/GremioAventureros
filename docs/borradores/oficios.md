> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Oficios, recetas y consumibles

Se apoya en DISENO.md (Trabajos, Forja y planos, Valor y tasación, Necesidades, Negocios y licencias, Estados y bonos), en `investigacion/clases.md` §5.6 y en los otros borradores: recursos en `enemigos.md` §8, precios en `economia.md`.

Regla de partida (decidida): **un oficio no da poder de combate.** Da dinero, prestigio, influencia en el pueblo y es la base de la economía entre jugadores.

Contenido:
1. Cómo progresa un oficio
2. Los oficios
3. Cadenas de materiales
4. Herrería: planos, forja y firma
5. Prestigio: el peso de un oficio
6. Comidas y bebidas
7. Pociones y curas de estados
8. Hambre, sed y fatiga
9. Decisiones para el autor y observaciones

---

## 1. Cómo progresa un oficio

- **Nivel de oficio 1 a 50**, aparte del nivel de combate. Cinco grados de 10 niveles:

| Grado | Niveles | Materiales que puede trabajar | Título en la placa |
|---|---|---|---|
| Aprendiz | 1-9 | F y E | Aprendiz de … |
| Oficial | 10-19 | hasta D | Oficial … |
| Artesano | 20-29 | hasta C | Artesano … |
| Maestro | 30-39 | hasta A | Maestro … |
| Gran maestro | 40-50 | S | Gran maestro … del reino |

- **Sube con el uso**: cada trabajo da experiencia de oficio proporcional al **valor** de lo que produce o del servicio que presta.
  - ×1,5 si el cliente es **otro jugador** (para que el oficio se haga para otros, no solo para uno mismo).
  - ×3 la **primera vez** de cada receta.
  - Trabajos de un tier por debajo del grado dan ×0,25: no se sube a Maestro haciendo panes.
- **Pasar de grado** pide un **examen** en el gremio: una pieza o servicio concreto evaluado por el sistema (por ejemplo, forjar un arma Rara de material D para pasar a Artesano). Es un momento que se puede mostrar en stream.
- **Un oficio principal** a velocidad completa; los demás a ×0,25 y con tope en Oficial (nivel 19). Así cada personaje necesita a otros para lo que no es su oficio (recomendación de `clases.md` §8.6).
- El oficio es **del personaje**, no del linaje (clases.md §6.3). El linaje comparte el libro de recetas y los planos aprendidos.

---

## 2. Los oficios

Doce oficios: los seis ya mencionados más seis que la cadena de materiales necesita.

| Oficio | Qué hace | Habilidad | Gana dinero con | Necesita | Depende de |
|---|---|---|---|---|---|
| **Tasador** | Revela valor, rareza y efectos de un item; certifica la historia | Tasación (precisión ±25 % → ±3 %) | Tarifa por tasación (3-6 % del valor real, ver `economia.md` §4.2); compra barato lo que otros no tasaron | Nada para empezar (en la calle); local con licencia para vitrina y clientela | Flujo de botín de las mazmorras |
| **Herrero** | Funde, forja armas y armaduras de metal, repara, agrega adornos (runas, gemas) | Forja | Venta de armas, encargos, reparación | Fragua: puesto pequeño (solo reparar) o herrería con licencia (forjar) | Minero o chatarra de enemigos, carpintero (mangos), curtidor (empuñaduras), planos |
| **Curtidor** (y sastre) | Cuero, tela, armadura ligera y media de cuero, empuñaduras, vendas, mochilas | Curtido | Armaduras ligeras, vendas, bolsas (más espacio de inventario) | Taller con licencia (o puesto para vendas) | Pieles y sedas de enemigos, alquimista (curtientes), granjero (lino) |
| **Alquimista** | Pociones, curas de estados, tónicos contra la fatiga, bombas, aceites para armas | Destilación | Pociones a aventureros y tabernas | Laboratorio con licencia; puesto pequeño para pociones menores | Recursos de enemigos (gel, esporas, glándulas), granjero (hierbas) |
| **Cocinero** | Comidas con bono, banquetes de grupo | Cocina | Venta de platos, banquetes antes de una salida | Fogón en casa (comida propia); restaurante con licencia para vender | Carne de enemigos, granjero, tabernero (bebidas para maridar) |
| **Tabernero** | Bebidas con bono, local social, rumores | Barril (bebidas) y Hospitalidad (fatiga) | Bebidas, alquiler de mesas para grupos, eventos | Taberna con licencia (la del gremio es aparte y simple) | Granjero (cebada, lúpulo, miel), cocinero |
| **Tendero** | Vende lo de otros a consignación; atiende a mercaderes NPC visitantes | Trato | Comisión por consignación (5-15 %), reventa | Tienda con licencia | Todos los artesanos |
| **Recepcionista** | Personal del gremio: estima la dificultad de las misiones, maneja la cola y el tablón | Estimación (acierto baja/media/alta) | Sueldo que paga el Jefe + propinas | Contrato del Jefe (no licencia) | El Jefe |
| **Carpintero** | Tala, mangos, arcos, escudos de madera, muebles, **construcción de casas y locales** | Ebanistería | Obras en el pueblo, muebles, piezas para el herrero | Taller con licencia; puede trabajar en la obra del cliente sin local | Leña del territorio, minero (clavos vía herrero), arcilla viva (ladrillo) |
| **Minero** | Extrae mineral y piedra en las vetas del territorio y en salas de recursos de mazmorras | Picado | Venta de mineral y piedra | Nada (puesto para vender) | Vetas del territorio (procedural por bioma) |
| **Granjero** | Cultiva en su parcela: trigo, cebada, lúpulo, hierbas, lino; cría animales chicos | Cultivo | Venta a cocineros, taberneros, alquimistas | Parcela (no licencia); granero con licencia para vender al por mayor | Parcela y tiempo (los cultivos crecen con los días de juego) |
| **Maestro** (de habilidades) | Enseña recetas de habilidades y entrena dominio (HABILIDADES.md §6.1) | — (usa su nivel de combate) | Clases cobradas | Nada | Ser de nivel alto |

**Maestro** no es un oficio con nivel propio: se apoya en el nivel de combate y en las habilidades del personaje. Figura aquí porque es un negocio.

### 2.1 Para el modo Jefe en solitario
Los NPC del gremio ejercen oficios simples (tendero, recepcionista, tabernero de la taberna del gremio). Los oficios de producción de jugadores llegan con el modo online. En la pre-alfa basta con el tasador y el recepcionista NPC que ya existen.

---

## 3. Cadenas de materiales

```
Mazmorra ──► recursos (del gremio) ──► el Jefe decide: Corona │ almacén del gremio ──► artesanos
Territorio ──► minero, carpintero (tala), granjero ─────────────────────────────────► artesanos
Artesanos ──► productos intermedios ──► productos finales ──► aventureros
```

| Producto final | Cadena |
|---|---|
| Espada de hierro | Mineral de hierro (minero) o Hierro mellado (goblin) → **lingote** (herrero) + mango (carpintero) + empuñadura de cuero (curtidor) + plano → espada (herrero) |
| Armadura ligera | Piel de lobo + curtiente (alquimista: corteza y sal) → cuero (curtidor) → armadura |
| Poción de vida menor | Gel de slime + hierba roja (granjero) + agua → poción (alquimista) |
| Antídoto | Esporas pardas + gel de slime → antídoto (alquimista). Medio: Glándula de veneno |
| Guiso de lobo | Carne de lobo + papas y cebolla (granjero) + sal (minero) → guiso (cocinero) |
| Cerveza con bono | Cebada y lúpulo (granjero) → cerveza (tabernero), 1 día de juego de fermentación |
| Vendas | Lino (granjero) o Seda de araña → vendas (curtidor) |
| Casa | Tablones (carpintero) + piedra (minero) + clavos (herrero) + ladrillo de arcilla viva (carpintero) → casa (carpintero) |
| Adorno de arma | Colmillo curvo, Fetiche de hueso, Corazón de barro, trofeos con nombre → adorno (herrero) |

**Cada oficio de producción depende de al menos otros dos.** Nadie hace una espada solo. Ese es el motor de la economía entre jugadores.

---

## 4. Herrería: planos, forja y firma

### 4.1 Cómo se encuentran los planos
| Fuente | Probabilidad | Nota |
|---|---|---|
| Cofre común de mazmorra | 2 % | Común o Poco común |
| Cofre de sala secreta | 30 % | Hasta Raro (F-E) |
| Jefe | 15 % | Del arma que usa o de su tipo |
| **Desguace**: el herrero destruye un arma encontrada para estudiarla | 10 % + 1 % por cada 5 niveles de oficio (tope 20 %) | El item se pierde. Sumidero de items y decisión ("¿vendo esta espada o me arriesgo a sacarle el plano?") |
| Misión económica de la Corona | premio | Planos de equipo de guerra |
| Comercio | — | Los planos se venden y subastan |

### 4.2 Qué fija y qué deja variar (lo decidido, más los detalles)
| El plano **fija** | La forja **hace variar** |
|---|---|
| Familia de arma (espada, lanza, arco…) | **Material** (lo elige el herrero: cambia color, valor base y durabilidad) |
| **Piezas**: la semilla de forma de cada pieza (pomo, mango, filo, adorno) | **Valores** de los efectos, dentro de su rango |
| **Tipo de efectos** (por ejemplo: "Quemadura al golpear" + "velocidad de ataque") | **Rareza real**, hasta el techo del plano |
| **Techo de rareza** | **Grado de forja**: Tosco, Corriente, Fino, Excelente, Obra maestra (mueve los valores dentro del rango) |
| Tier mínimo del material | Adorno: el herrero puede cambiar el adorno por otro que tenga (runa, gema, trofeo) |

Así lo forjado con un mismo plano **se parece** (misma silueta y efectos) y se distingue por material, grado y valores, como dice DISENO.md.

### 4.3 La tirada de forja
- **Rareza**: probabilidad de alcanzar el techo del plano = 30 % + 2 % por nivel de oficio sobre el mínimo del material + bono del material (Fino +5 %, Excelente +10 %) + Suerte (0,1 % por punto, tope +5 %). Si no se alcanza, sale un grado de rareza menos (70 %) o dos (30 %).
- **Grado de forja**: según nivel de oficio y calidad del material.
- La Suerte influye en la forja (DISENO.md) con tope bajo, para que no se vuelva la estadística obligatoria del herrero.

### 4.4 Desgaste de los planos
| Rareza del plano | Forjas antes de gastarse |
|---|---|
| Común, Poco común | ilimitadas; se **aprende** y queda en el libro del linaje |
| Raro | 10 |
| Épico | 5 |
| Legendario | 3 |
| Mítico | 1 |

Un plano Legendario es un bien escaso: no inunda el mercado de copias y tiene precio propio.

### 4.5 La firma del artesano
- Desde el grado de Oficial, el artesano **registra su firma** en la Corona (1 p). Elige un **sello** armado por piezas (forma, figura, borde), igual que un arma: se graba por código en sus piezas, sin arte nuevo.
- La firma entra en la **historia del item**: "Forjada por *nombre de aventurero* en *poblado*, *fecha*". Vale para herrería, curtiduría, carpintería y alquimia (frascos sellados).
- El tasador cuenta la firma en el valor: un Maestro con buena reputación suma valor a sus piezas, como la historia de un jefe con nombre.
- Mismo sistema en todos los oficios de producción: un solo dato (`firma` en la historia).

---

## 5. Prestigio: el peso de un oficio

Sin poder de combate, el peso del oficio viene de:

| Fuente | Qué da |
|---|---|
| **Dinero** | Un artesano dedicado gana como un aventurero de su tier o más (un herrero Oficial vende en tier D) |
| **Títulos** | Grado en la placa ("Maestro herrero"), "Primer Gran maestro del reino" (único por reino), títulos de oficio por hitos ("Cien espadas") |
| **Firma** | Su nombre circula en los items de otros; se ve en la tasación y en la placa compartible del dueño |
| **Encargos con nombre** | Misiones económicas de la Corona que piden un artesano concreto ("La Corona encarga 20 lanzas a la herrería de …") |
| **Nombramientos del Jefe** | "Proveedor del gremio": prioridad en el almacén de recursos, cartel en el gremio, vitrina en el vestíbulo |
| **Ranking del pueblo** | Tablero con los mejores artesanos por oficio (datos, sin costo) |
| **Rumores** (tabernero) | La taberna de un jugador genera rumores: pistas de salas secretas, jefes raros o del peregrino de las clases ocultas (ver `clases_ocultas.md` §2). La taberna es el lugar donde se descubren cosas |
| **Utilidades fuera del combate** (clases.md §5.6) | El herrero repara su arma en la sala de descanso; el tasador ve la rareza del botín al recogerlo; el cocinero da un banquete al grupo antes de partir. Ninguna sube el daño ni la defensa |

---

## 6. Comidas y bebidas

Solo usa los bonos que ya existen en DISENO.md. La comida da **versiones menores y largas**; las habilidades dan versiones fuertes y cortas (8 s). Regla: **una comida y una bebida activas a la vez**; la nueva reemplaza a la anterior.

Valores de los bonos de comida (provisionales):
- Fortaleza menor: +5 % daño. Guardia menor: −6 % daño recibido. Celeridad menor: +5 % velocidad de ataque y de movimiento.
- Regeneración menor: 0,2 % de vida por segundo fuera de combate y 0,05 % en combate.
- Escudo menor: al entrar en cada sala, absorbe el 8 % de la vida máxima.
- Bendición menor: −20 % duración de estados negativos.
- Bien alimentado: recupera fatiga ×2.

### 6.1 Comidas
| Comida | Ingredientes | Bono | Duración | Hambre | Tier |
|---|---|---|---|---|---|
| Pan | trigo | — | — | +20 | — |
| Pan de viaje | trigo, carne seca | — (se come en la sala de descanso) | — | +30 | — |
| Plato del día (gremio) | variable | Bien alimentado | 30 min | +40 | F |
| Guiso de lobo | carne de lobo, papa, cebolla, sal | Bien alimentado + Regeneración menor | 30 min | +50 | F |
| Brocheta de jabalí | carne de jabalí, hierbas | Fortaleza menor | 30 min | +35 | F |
| Sopa de setas | sombrerete, cebolla | Bendición menor | 30 min | +35 | F |
| Pastel de carne | jabalí, trigo, manteca | Guardia menor + Bien alimentado | 30 min | +60 | F |
| Cola de lagarto asada | carne de cola, especias | Fortaleza menor + Regeneración menor | 40 min | +45 | E |
| Estofado del pantano | carne de cola, setas, hierbas | Guardia menor + Bendición menor | 40 min | +55 | E |
| Banquete del gremio | 4 platos | Bien alimentado + un bono a elegir para 4 personas | 40 min | +70 | E |

Las comidas de E y siguientes suben el valor (+7 % en E, +9 % en D…) y la duración, no la lista de bonos.

### 6.2 Bebidas
| Bebida | Ingredientes | Bono | Duración | Sed | Tier |
|---|---|---|---|---|---|
| Agua | — | — | — | +30 | — |
| Cerveza común | cebada | — | — | +35 | — |
| Cerveza de lúpulo amargo | cebada, lúpulo | Celeridad menor | 20 min | +35 | F |
| Infusión de hierbas | hierbas | Bendición menor | 20 min | +30 | F |
| Hidromiel | miel, agua | Escudo menor | 20 min | +30 | F |
| Licor de raíz ("trago de coraje") | raíz amarga, alcohol | Cura **Miedo** y da 30 s de inmunidad a él | — | +10 | F |
| Vino especiado | uva, especias | Celeridad menor + Guardia menor | 30 min | +35 | E |

---

## 7. Pociones y curas de estados

Cada estado negativo tiene una cura conocida (DISENO.md): poción, habilidad de Sanador o tiempo.

| Estado | Poción o consumible | Hecha con | Habilidad que lo cura | Tiempo |
|---|---|---|---|---|
| Quemadura | **Ungüento frío** | Gel helado + grasa | Manto Sereno (limpiar) | 5 s |
| Congelación | **Tónico de brasa** | Gel ígneo + agua | Manto Sereno | 4 s |
| Electrocución | (instantánea) **Elixir de tierra**: −50 % chance de que salte a ti, 10 min | Arcilla viva + gel chispeante | — | instantánea |
| Veneno | **Antídoto** (menor / medio) | Esporas pardas + gel / Glándula de veneno | Manto Sereno | 8 s por acumulación |
| Sangrado | **Vendas** (se aplican en 1 s, quieto) | Lino o seda (curtidor) | Manto Sereno | 6 s |
| Aturdimiento | (instantáneo) **Sales de firmeza**: −50 % duración, 10 min | Núcleo turbio + hierbas | — | 0,5-1,5 s |
| Maldición | **Agua bendita** | Polvo de tumba + agua del templo | Manto Sereno | 8 s |
| Miedo | **Licor de raíz** (tabernero) | Raíz amarga | Manto Sereno | según la fuente |
| Silencio | **Gárgaras de menta** | Menta (granjero) + gel | Manto Sereno | según la fuente |

Pociones de recursos: vida (gel + hierba roja), vigor (sombrerete + miel), maná (núcleo turbio + agua). Precios NPC en `economia.md` §3.3; los alquimistas jugadores compiten por precio y por grado (una poción Fina cura +10 %).

**Bombas y aceites** (alquimista): bomba de gel (suelo pegajoso), aceite de esporas (el arma aplica Veneno 1 acumulación durante una sala). El aceite agrega un efecto al arma de forma temporal: se paga y se consume, así que no es poder permanente del oficio, pero conviene revisar que no rompa el presupuesto de poder (observaciones).

---

## 8. Hambre, sed y fatiga

Solo para jugadores con licencia de Aventurero (decidido).

### 8.1 Hambre y sed
- **Saciedad** y **Hidratación**, de 0 a 100. Bajan solo con el personaje conectado: saciedad −100 en 90 min de juego; hidratación −100 en 60 min. En mazmorra bajan ×1,5.
- Bajo 25 (**Hambriento** / **Sediento**): la fatiga no se recupera y −10 % vigor máximo.
- En 0: −25 % vigor máximo y sin regeneración de vida fuera de combate. **Nunca mata**: el hambre es rol y comercio, no castigo.
- Costo en F: una comida y una bebida cada 45 min ≈ 40-60 c por hora de juego (cabe en el mantenimiento de `economia.md` §2).

### 8.2 Fatiga
- De 0 a 100. Cada mazmorra suma **+22** (media; +15 si fue corta y sin daño, +30 si fue larga o se murió alguien).
- **Cansado** (60+): −10 % regeneración de vigor en combate.
- **Agotado** (85+): el recepcionista no aprueba misiones de mazmorra. Se pueden hacer misiones de entrega, económicas o de recolección livianas (ver `mazmorras_y_misiones.md`).
- **Recuperación** con el personaje conectado y en el pueblo:

| Situación | Fatiga por minuto |
|---|---|
| Base (pasear, comerciar) | −1 |
| Bien alimentado | ×2 |
| Trabajo de oficio liviano (tasar, atender un puesto, cocinar) | igual que pasear |
| Trabajo de oficio pesado (forjar, minar, talar) | ×0,5 |
| Taberna de un jugador con Hospitalidad alta | ×1,25 extra |
| Baño | −10 al instante, una vez por hora |
| Posada | −10 a −30 al dormir (ver `economia.md` §3.2) |
| Tónico contra la fatiga (alquimista) | −20 al instante, uno cada 2 h, solo desde E |

- **Cuenta**: con Bien alimentado se recuperan 22 puntos en 11 min. Eso da un ritmo de ~13 min de mazmorra y ~10 min de pueblo, el que necesita la curva de `enemigos.md` §6.4 para que F dure unas 3 h.
- **Descanso** (desconectado en carpa o casa): bono acumulado de experiencia y fatiga a 0 al volver. No se modela aquí.

---

## 9. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | Lista de oficios | **Los 6 mencionados + alquimista, curtidor, carpintero, minero, granjero** (y Maestro como negocio sin nivel propio). Ninguno sobra: cada uno es eslabón de otro. |
| 2 | ¿Un oficio principal y los demás lentos? | **Sí**: principal completo; secundarios ×0,25 con tope en Oficial. Garantiza clientes. |
| 3 | ¿Los oficios tienen grados con examen? | **Sí**, 5 grados con examen en el gremio. Prestigio visible y momento de stream. |
| 4 | Desgaste de planos por rareza | **Sí** (Común ilimitado y aprendible; Mítico 1 uso). Evita que un plano Legendario inunde el mercado. |
| 5 | ¿Desguace de items para obtener planos? | **Sí**, con 10-20 % de éxito. Sumidero de items y decisión con riesgo. |
| 6 | ¿Una comida y una bebida activas a la vez? | **Sí.** Fácil de leer y de equilibrar. |
| 7 | ¿El hambre puede matar? | **No.** Solo penaliza vigor y bloquea la recuperación de fatiga. |
| 8 | Agotado bloquea mazmorras pero no otras misiones | **Sí.** Mantiene al jugador ocupado sin encadenar mazmorras (DECISIONES.md). |
| 9 | ¿Rumores de taberna como forma de descubrir secretos? | **Sí.** Da peso al tabernero y una forma de descubrir las clases ocultas sin guías. |

### Observaciones
- **Recursos obligatorios al gremio**: DISENO.md los manda a la Corona vía el gremio. Si el Jefe vende todo a la Corona, los artesanos no tienen de dónde sacar materiales de mazmorra. La propuesta (el Jefe decide por recurso y fija el precio del almacén) no contradice la regla, pero hay que confirmarla. Los recursos del territorio (minero, granjero, tala) quedan como fuente que no pasa por el gremio.
- **Aceites y bombas**: agregan efectos de combate temporales comprados a un artesano. No es poder del oficio, pero sí poder comprable. Recomiendo que cuesten una ranura de consumible y entren en el presupuesto de poder de HABILIDADES.md (un aceite F no supera Poder 10).
- **Utilidades del oficio en mazmorra** (reparar en la sala de descanso, ver la rareza al momento): son ventajas cercanas al combate. Pequeñas, pero un grupo competitivo podría exigir "llevar un herrero". Si molestan, se quitan sin afectar lo demás.
- **Ritmo de granjero y tabernero**: dependen del paso de los días, que todavía no existe (cola de código n.º 5). Hasta entonces, cultivos y fermentación pueden medirse en horas de juego del dueño.
- **Animaciones**: forjar, cocinar, curtir, minar y talar necesitan clips de primera persona (brazos y herramienta). Propuesta barata: un clip genérico de "trabajar en un banco" y uno de "golpear con herramienta" (martillo, pico, hacha), cambiando la herramienta. Total ~3 clips para todos los oficios.
- **El recepcionista como oficio**: DISENO.md lo pone como personal contratado. Aquí gana sueldo del Jefe; no necesita licencia. Si un jugador puede ser recepcionista de un gremio ajeno, hace falta definir permisos (fase online).
- **Fatiga**: los números de §8.2 son los que sostienen la curva de `enemigos.md`. Si se cambian unos, hay que cambiar los otros.

---

## 10. Cambio de modelo: recolección general y trabajos principales (dictado del autor, 2026-11-19)
Reemplaza la regla del punto 1 ('un oficio principal a velocidad completa; los demás a ×0,25 y con tope en Oficial').
- **Recolección**: talar, minar, pescar y parecidos son un solo trabajo general que cualquiera puede hacer. No se 'aprende': subir de nivel solo aumenta la velocidad. Hace falta la herramienta (el minero lleva un pico en la mochila). Minero deja de ser un oficio de la tabla del punto 2.
- **Trabajos principales**: los que producen algo (dagas, arcos, comida, pociones...). Cualquier personaje puede hacer cualquiera desde nivel 1: un pan en una fogata, una daga común. Se sube de nivel practicando ese trabajo, así que cada uno se especializa en uno y el resto queda en nivel 1. Piden aprender y tener los materiales.
- A revisar con este cambio: los exámenes de grado, el tope de materiales por grado y el multiplicador por vender a otros jugadores siguen teniendo sentido; el límite a un solo oficio ya no.
- En la cueva: vetas de cobre, hierro y carbón. Recursos agregados a `Narrativa.json` con su rareza: mineral de cobre (común), carbón (común); el mineral de hierro ya existía (poco común).
