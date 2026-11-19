> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Construcciones y muebles del gremio

Se apoya en DISENO.md (Roles, Bucle principal, Economía del gremio, Rango del gremio, Negocios y licencias, Necesidades, Contenido procedural, Modelo 3D generado), en DECISIONES.md ("cada sistema debería darle un dilema al Jefe") y en los borradores `economia.md` (precios, sueldos, sumideros, capital inicial 80 p), `oficios.md` (personal y licencias), `rasgos_y_partes.md` (estrés, apego, heridos, muro de caídos), `mazmorras_y_misiones.md` (desbordes) y `mundo_y_lore.md` (estilos de los cuatro reinos, templo, círculo).

Abreviaturas: **c** cobre, **p** plata, **o** oro. "Día" = día de juego (duración todavía no definida; supuesto provisional: 1 hora de juego del Jefe).

Contenido:
1. Lo que hay hoy y qué cambia
2. Reglas de colocación
3. El edificio: ampliaciones y segundo piso
4. Catálogo de salas y piezas
5. Ambiente y prestigio
6. Mantenimiento y sumideros
7. Generación procedural de muebles
8. Primer lote (15 piezas)
9. Decisiones para el autor y observaciones

---

## 1. Lo que hay hoy y qué cambia

El prototipo tiene cuatro piezas con costo en cobre y un efecto que se acumula sin tope claro:

| Pieza hoy | Costo hoy | Efecto hoy | Propuesta |
|---|---|---|---|
| Mesa | 50 c | +2 de cupo | Igual (mesa de taberna), 3 p |
| Tablón de misiones | 150 c | +20 % de recompensa por tablón | **Cambia**: más contratos ofrecidos por día, no más paga (la paga la fija la Corona, `economia.md` §1) |
| Cristal de tasación | 300 c | +15 % de precisión | Igual en espíritu: tasación al 4 % ±15 % y menos error del vigía, 40 p |
| Taberna | 400 c | +5 % de comisión | **Cambia**: la comisión la fija el Jefe (10-30 %, `economia.md` §5.4); la taberna baja estrés, vende bebida y da rumores |

Lo que se agrega: **salas** (zonas con un tipo), **personal** por sala, **mantenimiento**, **ambiente**, ampliación del edificio y **muebles generados por código** con identidad por gremio.

---

## 2. Reglas de colocación

- **Grilla de 0,5 m** dentro del edificio. Rotación de a 90°.
- Cada pieza tiene una **huella** (celdas que ocupa) y una **zona de uso** (celdas que deben quedar libres para usarla: delante del mostrador, alrededor de la mesa). Las huellas no se superponen; las zonas de uso pueden compartirse entre piezas, pero no pisar huellas.
- **Acceso**: al confirmar, se comprueba por relleno (flood fill) que desde la puerta de entrada se llega, por celdas libres de al menos 1 m de ancho, a la zona de uso de cada pieza. Si no, la pieza queda en rojo con el motivo ("el mostrador no tiene acceso").
- **De pared**: tablón, muro de caídos, estanterías y estandartes necesitan pared detrás.
- **Salas**: el Jefe **pinta** una zona rectangular (mínimo 3 × 3 m) y le da un tipo. Las paredes y la puerta (1 m) se generan solas en el borde. Una pieza de sala solo funciona dentro de una sala de su tipo (una fragua en la taberna no repara). La **recepción** es la zona inicial alrededor de la entrada y no se puede borrar.
- **Salas con puerta cerrada**: almacén, oficina, dormitorios con camas para alquilar. La puerta con cerradura es una pieza (5 p).
- **Exterior**: las piezas grandes (arena, gradas) van en parcelas del gremio dentro del territorio (decidido: el gremio administra las parcelas).
- **Presupuesto**: máximo 400 piezas por gremio (rendimiento, §7.8), más con rango alto.

---

## 3. El edificio: ampliaciones y segundo piso

| Ampliación | Rango del gremio | Costo | Superficie |
|---|---|---|---|
| Edificio inicial | F | incluido | 16 × 12 m (192 m²) |
| Ala (hasta 4, una por lado o en L) | E / D / C / B | 60 p / 150 p / 375 p / 940 p (×2,5) | +6 × 12 m cada una |
| Segundo piso | D | 300 p + escalera (2 × 4 m, 20 p) | Igual a la planta original |
| Sótano (almacén, bodega) | C | 250 p + escalera | 12 × 12 m |
| Torre del estandarte (decorativa, se ve desde el pueblo) | B | 600 p | 4 × 4 m de huella |

**Decisión que da**: ampliar sube el cupo posible (más mesas, más camas) y el mantenimiento (§6). Un ala vacía cuesta y no rinde.

**Cupo del gremio**: `8 + 2 por mesa + 1 por banco de espera`, con tope por superficie (1 persona cada 4 m² de recepción y taberna).

---

## 4. Catálogo de salas y piezas

Columnas: costo de compra (obreros y materiales NPC: sumidero), rango mínimo del gremio, huella en metros (más la zona de uso), personal que necesita, efecto y la decisión que le da al Jefe.

### 4.1 Recepción (F)
| Pieza | Costo | Rango | Huella | Personal | Efecto | Decisión |
|---|---|---|---|---|---|---|
| **Mostrador de recepción** | 15 p (el primero viene con el gremio) | F | 3 × 1 (+1 m delante y detrás) | 1 recepcionista por mostrador | Un puesto de atención: procesa solicitudes de la cola. La estimación baja/media/alta usa la habilidad del recepcionista de ese puesto | ¿Más mostradores (cola rápida, más sueldos) o un recepcionista mejor (acierta más)? |
| **Banco de espera** | 2 p | F | 2 × 0,5 | — | +1 de cupo de espera; los visitantes esperan adentro en vez de irse | Lugar ocupado por bancos no lo ocupan mesas |
| **Tablón de misiones** | 10 p (el primero viene con el gremio) | F | 2 × 0,5, pared | — | La Corona ofrece `3 + 2 por tablón` contratos por día (máx. 3 tablones). Cada papel del tablón es un contrato real | **Aceptar muchos contratos da ingreso; los que nadie toma maduran** y, si llegan a Crítica, el gremio pierde reputación con la Corona |
| **Tablón grande** | 40 p | D | 3 × 0,5, pared | — | Reemplaza a un tablón: 12 papeles, filtro por rango, contratos del mensajero del rey | — |
| **Cristal de tasación** | 40 p | F (2.º en E) | 1 × 1 (+1 m) | Ninguno (un tasador NPC mejora la precisión) | Tasación al 4 % con ±15 % (`economia.md` §4.2); −20 % del error del vigía al estimar; máx. 2 | ¿Tasar en casa (cobra el gremio) o dejar el negocio a los tasadores del pueblo? |
| **Campanilla de turnos** | 3 p | E | 0,5 × 0,5 | — | Los NPC no se van de la cola por impaciencia | — |

### 4.2 Círculo de invocación (viene con el gremio)
| Pieza | Costo | Rango | Huella | Efecto | Decisión |
|---|---|---|---|---|---|
| **Círculo de invocación** | incluido | F | 4 × 4 (suelo) | Llegan 2 aventureros NPC por día; hasta 10 viewers del chat activos a la vez | — |
| **Círculo grabado** (mejora) | 60 p | E | igual | +1 NPC por día; +10 viewers activos | **Más aventureros = más contratos cumplidos, pero más bocas**: necesitan mesas, camas y taberna o se estresan y se van |
| **Círculo mayor** (mejora) | 250 p | C | 6 × 6 | +2 NPC por día; +20 viewers; ceremonia de llegada con luz | Ídem, y el mantenimiento del cristal sube (§6) |

### 4.3 Taberna y cocina (F / E)
| Pieza | Costo | Rango | Huella | Personal | Efecto | Decisión |
|---|---|---|---|---|---|---|
| **Barra** | 25 p | F | 4 × 1 (+1 m detrás) | Tabernero NPC | Abre la taberna: estrés de los NPC −5 por día extra; vende bebida (ingreso); rumores de clases ocultas y salas secretas (`clases_ocultas.md` §2) | **Precio de la cerveza**: barata = menos estrés y más apego; cara = más caja |
| **Mesa de taberna** | 3 p | F | 1,5 × 1,5 (+0,5 m) | — | +2 de cupo; los grupos se reúnen aquí antes de partir | — |
| **Silla / taburete** | 50 c | F | 0,5 × 0,5 | — | Sin sillas, una mesa da +1 de cupo en lugar de +2 | — |
| **Barril** | 1 p | F | 0,5 × 0,5 | — | Decoración (+1 ambiente); 3 barriles = +10 % de bebida a la venta | — |
| **Fogón y mesa de cocina** | 30 p | E | 3 × 2 | Cocinero NPC | Plato del día (Bien alimentado, `oficios.md` §6): los NPC esperan 30 % menos entre misiones. Vende comida | Compite con el restaurante de un jugador con licencia: ¿el gremio cocina o deja el rubro al pueblo? |
| **Escenario pequeño** | 20 p | D | 3 × 2 | — | El Danzante y el Bardo cuentan para sus contadores; noches de música (+1 ambiente a la taberna) | — |

### 4.4 Herrería (E)
| Pieza | Costo | Rango | Huella | Personal | Efecto | Decisión |
|---|---|---|---|---|---|---|
| **Fragua** | 50 p | E | 2 × 2 (+1 m) | Herrero NPC | Reparación (10 % del valor por 100 % de durabilidad, `economia.md` §4.4); funde chatarra de goblin (Hierro mellado) en lingotes para el almacén | **Precio de reparación**: bajo atrae aventureros; alto protege al herrero jugador del pueblo |
| **Yunque** | 10 p | E | 1 × 0,5 | — | Necesario con la fragua | — |
| **Afilador** | 8 p | D | 1 × 1 | — | Reparación −20 % de tiempo | — |

### 4.5 Tienda (E)
| Pieza | Costo | Rango | Huella | Personal | Efecto | Decisión |
|---|---|---|---|---|---|---|
| **Mostrador de tienda** | 20 p | E | 3 × 1 | Tendero NPC | Vende pan, pociones menores y vendas a precio NPC; **compra botín tasado al 40 %** (`economia.md` §4.3, §9) | ¿Comprar botín a los aventureros (gasta caja, revende) o dejar que lo vendan en el pueblo? |
| **Estantería de tienda / vitrina** | 5 p | E | 2 × 0,5, pared | — | +4 productos a la venta | — |

### 4.6 Almacén (F)
| Pieza | Costo | Rango | Huella | Efecto | Decisión |
|---|---|---|---|---|---|
| **Arcón** | 4 p | F | 1 × 0,5 | +10 huecos de recursos | **Sin almacén, los recursos se venden a la Corona al terminar el día.** Con almacén, el Jefe decide por recurso: Corona o artesanos (`economia.md` §7.4) |
| **Estantería de almacén** | 8 p | E | 2 × 0,5, pared | +25 huecos | — |
| **Puerta con cerradura** | 5 p | F | 1 m de pared | Evita el robo de un Codicioso en crisis (`rasgos_y_partes.md` §4.3) | — |

### 4.7 Enfermería (E)
| Pieza | Costo | Rango | Huella | Personal | Efecto | Decisión |
|---|---|---|---|---|---|---|
| **Camilla** | 8 p | E | 1 × 2 (+0,5 m) | — | Un herido a la vez por camilla | — |
| **Botiquín** | 12 p | E | 1 × 0,5, pared | Sanador NPC | Heridos se recuperan en la mitad del tiempo; las caídas de NPC del gremio ×0,5 (`rasgos_y_partes.md` §7.5); vende el seguro de muerte del gremio | ¿Pagar un sanador fijo (1 p/día) para un riesgo que no siempre llega? |

### 4.8 Sala de entrenamiento (E)
| Pieza | Costo | Rango | Huella | Personal | Efecto | Decisión |
|---|---|---|---|---|---|---|
| **Muñeco de práctica** | 4 p | E | 1 × 1 (+2 × 2) | — | Los NPC sin misión ganan el 5 % de la experiencia de una mazmorra por día (×2 Diligente); los jugadores practican (no sube dominio, HABILIDADES.md §6.1) | — |
| **Armero** | 10 p | E | 2 × 0,5, pared | Instructor NPC | **Reasignar pasivas** (HABILIDADES.md §4.6) dentro del gremio; el gremio cobra la tarifa | Ingreso por reasignaciones contra el sueldo del instructor |
| **Diana** | 4 p | E | 1 × 0,5 (+6 m de tiro) | — | Ídem para tiradores | — |

### 4.9 Biblioteca (D)
| Pieza | Costo | Rango | Huella | Efecto | Decisión |
|---|---|---|---|---|---|
| **Estantería de libros** | 8 p | D | 2 × 0,5, pared | Archivo de informes: cada una −5 % del error de estimación (tope −20 %) | **Invertir en información o en ingreso**: la biblioteca no da dinero, da menos sorpresas |
| **Atril / mesa de estudio** | 15 p | D | 1,5 × 1 | **Bestiario**: el tablón muestra los modificadores de especies ya vistas en ese bioma | — |
| **Mapa del reino** (pared) | 20 p | C | 3 × 0,5, pared | Contratos de otros gremios del reino visibles (turismo, entregas) | — |

### 4.10 Dormitorios (E)
| Pieza | Costo | Rango | Huella | Efecto | Decisión |
|---|---|---|---|---|---|
| **Litera** | 6 p | E | 1 × 2 | 2 camas. NPC residentes: estrés −5 por día, apego +1 por día | **¿Camas para los NPC (retención, menos estrés) o para alquilar a jugadores (catre 15 c/noche, `economia.md` §3.2)?** Cada cama hace una cosa |
| **Cama** | 10 p | E | 1 × 2 | Habitación de alquiler (50 c/noche) si está en sala con puerta | Ídem |
| **Baúl personal** | 3 p | E | 1 × 0,5 | Un NPC residente guarda su equipo: no lo pierde si cae (`rasgos_y_partes.md` §7) | — |

### 4.11 Baños (D)
| Pieza | Costo | Rango | Huella | Efecto |
|---|---|---|---|---|
| **Tina** | 40 p | D | 2 × 1,5 | Fatiga −10 (10 c por baño, `economia.md` §3.2); estrés NPC −5 |

### 4.12 Arena para torneos (D, exterior)
| Pieza | Costo | Rango | Huella | Efecto | Decisión |
|---|---|---|---|---|---|
| **Arena** | 200 p | D | 12 × 12 m en una parcela del gremio | Duelos acordados y torneos (`economia.md` §6.2: inscripción, bolsa, permiso de la Corona) | **Inscripción y comisión**: torneos baratos llenan la arena; caros hacen caja. Torneos de exhibición (pone el Jefe) son gasto puro y contenido de stream |
| **Grada** | 20 p | D | 6 × 2 m | +20 espectadores NPC (entradas: ingreso) | — |
| **Palco del Jefe** | 50 p | C | 3 × 3 m | El Jefe ve el torneo con interfaz de apuestas de prestigio (sin dinero) | — |

### 4.13 Oficina del Jefe (F)
| Pieza | Costo | Rango | Huella | Efecto | Decisión |
|---|---|---|---|---|---|
| **Escritorio del Jefe** | 20 p (viene con el gremio) | F | 2 × 1 | Los paneles del Jefe desde dentro del mundo (también por tecla, `interfaz.md` §8); recibir al mensajero del rey (1 contrato especial por día) | — |
| **Caja fuerte** | 30 p | E | 1 × 1 | Protege la caja de eventos de robo; sin ella, un 2 % de días con robo de 5 % de la caja | — |
| **Sillón de Gobernante** | 60 p | C | 1 × 1 | Permite nombrar Gobernante (DISENO.md, Gobierno) | — |

### 4.14 Muro de caídos y altar
| Pieza | Costo | Rango | Huella | Efecto |
|---|---|---|---|---|
| **Muro de caídos** | 5 p | F | 3 × 0,5, pared | Placas de los caídos y velas (`rasgos_y_partes.md` §7); +1 ambiente serio; los NPC que lo visitan bajan estrés tras perder a un amigo |
| **Placa grabada** (por caído) | 1 p (bronce), 5 p (plata), 20 p (oro) | F | — | Lujo; +prestigio (§5) |
| **Altar de las Siete Lámparas** | 150 p | C | 3 × 2 | Custodio NPC (no cobra sueldo: el templo se queda con la tarifa y el gremio con el 10 %). **Reasignar estadísticas** y lavar Marcas dentro del gremio; vende agua bendita; Devotos −10 de estrés por día |

### 4.15 Decoración (F en adelante)
| Pieza | Costo | Ambiente | Nota |
|---|---|---|---|
| Estandarte del gremio | 3 p | +2 | Colores y escudo del gremio (generado, §7) |
| Alfombra | 2 p | +1 | |
| Planta en maceta | 1 p | +1 | |
| Candelabro / lámpara | 2 p | +1 | Luz real (pocas por sala) |
| Cuadro de ascensos | 5 p | +1 | Muestra el último ascenso del gremio (texto) |
| **Pared de trofeos** | 2 p por soporte | +1, +3 de prestigio por trofeo con nombre | Usa trofeos de jefes (`enemigos.md` §8.1) |
| Estatua del gremio | 80 p | +5 | Rango C; figura generada (§7) |

**La decisión de los trofeos**: un trofeo con nombre vale 1-3 p si se vende a la Corona; colgado, da prestigio y apego. Es recurso del gremio, así que es decisión del Jefe.

---

## 5. Ambiente y prestigio

- **Ambiente de una sala** (0 a 10) = `Σ ambiente de sus piezas ÷ área en m² × 10`, con tope 10. Se muestra al construir.

| Sala | Efecto del ambiente (a 10) |
|---|---|
| Recepción | Los NPC y visitantes esperan el doble antes de irse de la cola |
| Taberna | El estrés baja −3 más por día; +20 % de venta de bebida |
| Dormitorios | Apego +1 extra por día |
| Resto | Sin efecto propio; suma al prestigio |

- **Prestigio del gremio** = suma de ambientes + trofeos + placas grabadas + estatuas. **No sube el rango del gremio** (eso es el historial con la Corona, decidido). Sube la probabilidad de que los NPC que llegan por el círculo **se queden** (apego inicial +0 a +20) y es lo que ven los visitantes de otros gremios (turismo, fase posterior).

---

## 6. Mantenimiento y sumideros

### 6.1 Sueldos (por día)
| Personal | Sueldo | Mejora con |
|---|---|---|
| Recepcionista | 80 c | Nivel de oficio (estimación) |
| Tabernero | 60 c | — |
| Cocinero | 80 c | — |
| Tendero | 60 c | — |
| Herrero | 1 p | — |
| Sanador | 1 p | — |
| Instructor | 1 p | — |
| Tasador | 1 p | Precisión |
| Custodio | — (el templo cobra por servicio) | — |

Personal NPC o aventureros contratados (DISENO.md, Personal). Un aventurero contratado como personal **no sale de misión** mientras está de turno: otra decisión.

### 6.2 Edificio
- **0,5 % por día** del valor de todas las piezas y ampliaciones (velas, limpieza, arreglos).
- **Cristal del círculo**: 20 c por día (círculo grabado 50 c, mayor 1,5 p).
- **Daño por desborde fallido** (`mazmorras_y_misiones.md` §8.3): el 20 % de las piezas queda **dañada** (sin efecto) hasta pagar el 30 % de su costo.

### 6.3 Comprobación
| Gremio | Ingreso/h (`economia.md` §2.2) | Mantenimiento/día típico | Proporción (1 día = 1 h) |
|---|---|---|---|
| F con 4 grupos: recepción, taberna, almacén, muro (~120 p construidos) | ~38 p | recepcionista + tabernero 1,4 p + edificio 0,6 p ≈ **2 p** | ~5 % |
| E completo (~450 p construidos, 6 empleados) | ~105 p | 5,4 p + 2,3 p ≈ **7,7 p** | ~7 % |
| D con biblioteca, baños, arena (~1200 p) | ~280 p | ~9 p + 6 p ≈ **15 p** | ~5 % |

Cerca del ~10 % que propone `economia.md`. **El sumidero grande es construir, no mantener**: un gremio que deja de crecer no se funde por el mantenimiento.

### 6.4 Primer gremio (capital inicial 80 p)
Viene construido: mostrador, tablón, escritorio, círculo, cristal pequeño (solo revela la clase). Con 80 p, un arranque típico: barra 25 + 3 mesas 9 + 6 sillas 3 + cristal de tasación 40 = 77 p. Ya obliga a elegir: ¿cristal (tasar en casa) o 4 arcones y muro (almacén y retención)?

---

## 7. Generación procedural de muebles

Lo que más le interesa al autor. Mismo principio que las armas (DISENO.md): **cada mueble es una semilla y unos pocos datos; la malla se arma por código** con primitivas simples. No hay modelos importados.

### 7.1 Datos de una pieza
```
FurnitureSpec {
  type        // mesa, silla, mostrador…
  seed        // hash(semilla del gremio, tipo, índice de la pieza)
  style       // reino (heredado del gremio, cambiable por el Jefe pagando)
  woodMain, woodSecond, metal, cloth   // heredados del gremio
  overrides   // opcional: lo que el Jefe cambió a mano (color, tamaño)
}
```
Se guarda solo esto (como los items). Mismo spec → misma malla, siempre: se puede probar con una prueba automática (hash de vértices igual entre dos generaciones).

### 7.2 Primitivas
Ocho generadores de malla. Todo mueble es una lista de primitivas con posición, rotación y material.

| Primitiva | Parámetros | Sirve para |
|---|---|---|
| **Caja** | ancho, alto, fondo, bisel (0-2 cm), redondeo de esquinas (segmentos 0-3) | Cuerpos, cajones, travesaños, piedras |
| **Tabla** | Caja delgada + dirección de veta + **canto** (recto, biselado, redondeado, moldurado) | Tableros, asientos, estantes, duelas |
| **Cilindro** | radio, alto, lados (6-16), tapas | Postes, velas, ejes, asta |
| **Torno** | **perfil** de 4-12 puntos (altura, radio) girado; lados 8-16 | Patas torneadas, balaustres, barriles, pomos, cuencos, pedestales, copas |
| **Extrusión** | perfil 2D (rectángulo, moldura, gota, ola) a lo largo de un camino (recta, arco, rectángulo cerrado) | Molduras, marcos, aros de barril, tapa curva de arcón, campana de la fragua, perfil del yunque |
| **Lona** | rectángulo subdividido (4-12) con puntos fijos y caída por gravedad simple (catenaria) | Manteles, estandartes, colchones, mantas, sacos |
| **Facetado** | prisma de n lados con punta, o poliedro con ruido en los vértices | Cristal de tasación, gemas, cristal del círculo |
| **Rama** | curva Bézier con radio que se afina y nudos | Patas y respaldos del estilo de Selvarda |

Más un **repetidor** (no es primitiva): coloca N copias de una pieza a lo largo de un borde, en grilla o al azar sobre una superficie. Para remaches, tallas, libros, frascos, velas, papeles.

**Perfiles de torno por vocabulario**: un perfil se arma encadenando de 2 a 5 **molduras** de una lista: base cuadrada, cono, bulbo, anillo, carrete, cuello, punta. La semilla elige la cadena y sus proporciones dentro del estilo. Así una pata torneada nunca sale igual dos veces y siempre parece una pata.

**Detalles comunes por código**: UV automáticas (de caja o cilíndricas, con la veta orientada a lo largo de la pieza); **color de vértice** para oscurecer bordes y uniones (oclusión falsa) y para el desgaste; normales duras en cajas y suaves en tornos.

### 7.3 Materiales
Un solo shader estilizado (acorde a "ni realista ni low poly") con: color base, rugosidad, metal, una textura de patrón en gris teñida, y el color de vértice. Cuatro texturas de patrón tileables para todo: **veta**, **moteado** (piedra), **tejido** (tela) y **martillado** (metal).

| Familia | Materiales | Patrón | Rango de color (HSV aprox.) |
|---|---|---|---|
| Madera | Roble claro, pino oscuro, fresno, nogal, teca de barco, abedul, ébano | veta | Matiz 20-40°, saturación 25-60 %, valor 20-80 % según la especie |
| Piedra | Granito, arenisca, mármol, pizarra | moteado | Grises y ocres, saturación baja |
| Metal | Hierro forjado, bronce, latón, acero ennegrecido, plata | martillado | Metal 1; rugosidad 0,3-0,7 |
| Tela | Lino crudo, lana teñida, terciopelo, lona | tejido | Colores del gremio (estandarte) |
| Cuero | Curtido claro, oscuro | moteado suave | Marrones |

Las instancias de material se cachean por (material, tinte); el resto va por bloques de propiedades, sin crear materiales nuevos por pieza.

### 7.4 Estilos por reino
Los cuatro reinos de `mundo_y_lore.md` §3. El estilo cambia **parámetros**, no recetas: la misma receta de mesa da cuatro mesas que se reconocen de lejos.

| Parámetro | Corvenna | Marhold | Liga de Ondar | Selvarda |
|---|---|---|---|---|
| Grosor (× sobre la receta) | 1,0 | 1,4 | 0,9 | 0,8 |
| Proporción | Esbelta, simétrica | Baja, maciza | Baja y ancha (estable en barco) | Alta, irregular |
| Patas | Torneadas finas (3-5 molduras) | Cajas con bisel grueso o caballete | Torneadas cortas, curvas hacia afuera | **Rama** |
| Canto de tablas | Moldurado | Biselado grueso | Redondeado | Natural (borde con ruido) |
| Herraje | Pocos, de hierro negro | Muchos: esquineros, remaches, bandas | Latón, cuerda en lugar de travesaños | Ninguno visible (uniones con cuña de madera) |
| Motivo de talla | Espigas de trigo, rombos | Runas angulares, triángulos | Nudos, olas, conchas | Hojas, espirales |
| Maderas | Roble claro, fresno, nogal | Pino oscuro, piedra, roble | Teca de barco, ébano | Abedul, fresno, ramas con corteza |
| Tela | Rojo y crema, lino | Gris y azul oscuro, lana | Azul y blanco, lona | Verde y ocre, lino crudo |
| Ornamento extra | Faldón con moldura | Cadenas, anillas | Faroles de latón, redes | Ámbar engarzado (Facetado pequeño, ámbar) |

**Tallas** sin escultura: un motivo es una secuencia de pequeñas primitivas (rombos = cajas giradas 45°, espigas = conos aplanados, runas = 2-3 cajas finas) repetida a lo largo de un borde o centrada en un panel, apenas sobresaliendo (2-4 mm). Sale barato y se lee como talla con el color de vértice.

### 7.5 Identidad de cada gremio
La **semilla del gremio** fija una vez:
- estilo (el de su reino),
- madera principal y secundaria (dos de las tres del reino),
- metal de herrajes,
- colores del gremio (los del estandarte) para toda la tela,
- **motivo de talla propio** (uno de cuatro del reino, más una variante de proporción),
- **edad**: nuevo (aristas limpias) o gastado (bordes oscurecidos, leve deformación de vértices, una pata un poco más corta).

Cada pieza toma su propia semilla dentro de esa identidad y varía poco (±10 % en proporciones, otra cadena de molduras, otro número de tablones). Resultado: **todo el gremio se ve de una misma mano, y dos gremios del mismo reino no se ven iguales**.

Lo que el Jefe puede tocar (lujo, sumidero): cambiar la madera o el color de una pieza (10 % de su costo), **renovar el estilo** de toda una sala a otro reino (50 % del valor de la sala, "muebles importados"). Contenido de stream barato: el chat vota el estilo.

### 7.6 Rendimiento
- Cada pieza se combina en **una malla con hasta 3 submallas** (madera, metal, tela). Presupuesto: 300-1500 triángulos por pieza.
- Caché por hash del spec: diez mesas con la misma semilla de tipo comparten malla; las que difieren se generan una vez al cargar, en segundo plano.
- Colisión: una caja por pieza (dos para mostrador en L).
- Meta: menos de 2 ms por pieza al generar; 400 piezas en menos de 1 s de carga.

### 7.7 Qué hace falta de un artista
Poco, y nada de modelado por pieza:
1. **El shader estilizado** y la iluminación del interior (lo que más decide si "se ve bien").
2. **Cuatro texturas de patrón** (veta, moteado, tejido, martillado) tileables en gris.
3. **Las paletas por reino**: elegir los rangos de color y aprobar la tabla de §7.4.
4. **Revisión de proporciones**: el artista ajusta los rangos de parámetros mirando 20 piezas generadas al azar por tipo (una página de prueba que el programador genera en una escena).
5. Opcional: alguna pieza "héroe" a mano (la estatua, el cristal del círculo mayor) si se quiere que destaque.

---

## 8. Primer lote (15 piezas)

Orden por prioridad: primero lo que ya existe en el prototipo y lo que todo gremio necesita el primer día. Para cada una: primitivas y parámetros (rangos provisionales en metros).

| # | Pieza | Primitivas | Parámetros (rango) | Variación por estilo |
|---|---|---|---|---|
| 1 | **Mesa de taberna** | Tabla (tablero) + 4 o 6 patas (Torno, Caja o Rama) + 0-4 travesaños (Caja) + faldón opcional (Tabla) + esquineros (repetidor de Caja metálica) | Tablero 1,2-2,0 × 0,8-1,1 × 0,04-0,08; alto 0,74-0,80; tablones del tablero 1-5 (separación 2 mm); patas 4 (6 si largo > 1,7); forma: rectangular, redonda (Torno muy bajo) o de caballete (2 Cajas en A) | Corvenna: patas torneadas + faldón moldurado. Marhold: caballete grueso + bandas de hierro. Ondar: patas cortas curvas + cuerda. Selvarda: tablero de borde natural + patas Rama |
| 2 | **Silla** | Asiento (Tabla) + 4 patas + respaldo (2 montantes + 1-4 travesaños o tablas) + cojín opcional (Lona) | Asiento 0,40-0,50 al cuadrado, alto 0,43-0,47; respaldo 0,35-0,55 sobre el asiento, inclinación 5-15°; tipo de respaldo: barrotes, tabla calada, escalera | Marhold sin cojín y respaldo bajo; Corvenna barrotes torneados; Ondar respaldo curvo (Extrusión en arco); Selvarda Rama entrelazada |
| 3 | **Taburete** | Asiento (Tabla redonda: Torno muy bajo) + 3 o 4 patas inclinadas + 1 anillo (Extrusión circular) | Alto 0,45-0,75 (de barra); inclinación de patas 5-12° | Ídem |
| 4 | **Banco** | Tabla larga + 2 caballetes o 4-6 patas + respaldo opcional | Largo 1,2-2,4 | — |
| 5 | **Mostrador de recepción** | Cuerpo (Caja) + tapa (Tabla con canto) + paneles frontales (repetidor de Tabla con moldura Extrusión) + zócalo + adorno del gremio (escudo: Extrusión del perfil del estandarte) + campanilla (Torno) | Largo 2,5-4, alto 1,0-1,1, fondo 0,6-0,8; paneles 2-5; forma recta o en L | Material de tapa: madera o piedra (Marhold) |
| 6 | **Barra de taberna** | Receta del mostrador + estante trasero (Tablas) + repetidor de botellas y jarras (Torno) + 2-4 barriles | Largo 3-5 | Ondar con faroles de latón; Selvarda con ámbar |
| 7 | **Tablón de misiones** | Marco (Extrusión rectangular) + fondo de corcho o tablas + techo pequeño opcional (2 Tablas en V) + **papeles** (Tabla de 1 mm, uno por contrato real, color por tier, leve rotación al azar, chinche Cilindro) | 1,5-2,2 × 1,0-1,4; 6 papeles | El tablón muestra los contratos de verdad: un papel rojo es un contrato de urgencia |
| 8 | **Cristal de tasación** | Pedestal (Torno) + engarce (2-4 garras: Extrusión curva) + **cristal** (Facetado, 6-8 lados, emisivo con el color de la última lectura) + anillo de metal | Alto total 1,1-1,3; cristal 0,25-0,4 | Corvenna pedestal de mármol; Marhold de piedra con bandas; Ondar de latón; Selvarda de raíz (Rama) |
| 9 | **Barril** | Torno (perfil abombado) + 2-4 aros (Extrusión circular) + tapa (Tabla redonda) + grifo opcional (Cilindro) | Alto 0,6-1,1; abombado 5-15 %; duelas marcadas por color de vértice (rayas) | Aros de hierro, latón o mimbre (Selvarda) |
| 10 | **Arcón** | Cuerpo (Caja) + tapa plana (Tabla) o curva (Extrusión en arco) + herrajes (bandas Caja, esquineros, cerradura Caja + anilla Torno) | 0,8-1,2 × 0,45-0,6 × 0,45-0,6 | Marhold con muchas bandas; Selvarda sin metal (cuero) |
| 11 | **Estantería** | 2 laterales (Tabla) + 3-6 estantes + fondo opcional + **repetidor de contenido**: libros (Cajas de alto y color al azar, inclinados al final), frascos (Torno), rollos (Cilindro) | Alto 1,6-2,2; ancho 0,8-1,6 | Contenido según sala: libros en biblioteca, frascos en enfermería, cajas en almacén |
| 12 | **Litera / cama** | Marco (Cajas) + patas + colchón (Caja redondeada) + manta (Lona con caída por los bordes) + almohada (Caja redondeada) + escalera (litera: 2 Cilindros + repetidor de peldaños) | 0,9-1,1 × 1,9-2,1; litera 1,6-1,8 de alto | Manta con colores del gremio |
| 13 | **Fragua y yunque** | Fragua: base de piedra (repetidor de Cajas con bisel y ruido) + hogar (Caja hueca) + campana (Extrusión cónica) + fuelle (Lona sobre 2 Tablas). Yunque: **Extrusión del perfil clásico** (cuerno, cuerpo, cola) sobre un tocón (Torno) | Fragua 1,5-2 × 1,2-1,5; yunque 0,6-0,9 de largo | Marhold más grande y con chimenea de piedra |
| 14 | **Muñeco de práctica** | Poste (Cilindro) + travesaño de brazos (Cilindro) + cuerpo (Lona cerrada: saco) + cabeza (Torno) + cuerda (Extrusión fina) + base (cruz de Tablas) | Alto 1,6-1,9 | Desgaste: parches (pequeñas Lonas de otro color) |
| 15 | **Muro de caídos** | Panel grande (Tabla o repetidor de piedras) + **placas** (repetidor de Tablas de metal, una por caído, con texto por código: nombre y fecha) + repisa (Tabla) + velas (Torno + llama emisiva; luz real solo en 1-2) | 2,5-3,5 × 1,8-2,2; placas de 0,2 × 0,08 | Material de la placa: bronce, plata u oro (placa grabada, §4.14) |

**Siguientes**: estandarte (Lona + asta), candelabro (Torno + repetidor de velas), alfombra (Lona plana con borde de otro color y patrón de rombos por color de vértice), tina, escenario, gradas, estatua (figura de primitivas en pose: el mismo esqueleto de cajas y tornos que un maniquí).

### 8.1 Ejemplo de receta (mesa), en seudocódigo
```
Mesa(spec):
  r = Random(spec.seed); s = Estilos[spec.style]
  largo = r.Range(1.2, 2.0); ancho = r.Range(0.8, 1.1); alto = r.Range(0.74, 0.80)
  grosor = 0.05 * s.grosor
  tablero = Tabla(largo, grosor, ancho, canto: s.canto, tablones: r.Int(1, 5), madera: spec.woodMain)
  n = largo > 1.7 ? 6 : 4
  pata = s.patas switch {
    Torneada => Torno(PerfilAlAzar(r, s.molduras), alto - grosor),
    Caja     => Caja(0.07 * s.grosor, alto - grosor, 0.07 * s.grosor, bisel: 0.01),
    Rama     => Rama(r, alto - grosor),
    Caballete=> Caballete(r, ancho, alto - grosor) }
  colocar pata en esquinas (y centro si n = 6), metidas 5-10 cm
  si r.Chance(s.travesanos): Caja entre patas a 15 cm del suelo
  si s.herraje: repetidor(Caja metálica 4 cm, esquinas del tablero, spec.metal)
  si s.talla: repetidor(MotivoTalla(spec.motif), borde del faldón)
  return Combinar(por material)
```

---

## 9. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | Costos en plata coherentes con `economia.md` (mesa 3 p, barra 25 p, cristal 40 p) en lugar de los 50-400 c del prototipo | **Sí.** Con capital de 80 p, el primer gremio ya obliga a elegir. |
| 2 | ¿El tablón da más contratos por día en lugar de más paga? | **Sí.** La paga la fija la Corona; más tablones = más contratos = riesgo de que maduren sin tomar. |
| 3 | ¿La taberna deja de subir la comisión? | **Sí.** La comisión ya es una palanca directa del Jefe (10-30 %); la taberna baja estrés, vende y da rumores. |
| 4 | Salas pintadas con paredes generadas, grilla de 0,5 m, comprobación de acceso | **Sí.** Lo más barato que todavía se siente como un tycoon. |
| 5 | Mantenimiento: sueldos + 0,5 % del valor por día | **Aceptar para probar** (5-7 % del ingreso). El sumidero principal sigue siendo construir. |
| 6 | Sin almacén, los recursos se venden solos a la Corona | **Sí.** Hace del almacén la llave de la decisión central de `economia.md` §7.4. |
| 7 | Muebles 100 % por código con 8 primitivas, estilo por reino e identidad por semilla del gremio | **Sí.** Cumple "procedural siempre que se pueda" y "dos gremios no se ven iguales" con un costo de arte mínimo (§7.7). |
| 8 | Primer lote de 15 piezas (§8) | **Aceptar**, empezando por las cuatro que ya existen (mesa, tablón, cristal, barra) más silla y muro de caídos. |
| 9 | ¿El Jefe puede cambiar el estilo de una sala a otro reino? | **Sí, pagando**: sumidero de lujo y momento de stream (el chat vota). |

### Observaciones
- **Prototipo desalineado**: hoy el tablón sube la recompensa +20 % por pieza sin tope y la taberna sube la comisión. Si se cambia (decisiones 2 y 3), hay que tocar `Guild.cs` y sus pruebas, y el guardado (que guarda la cuenta de cada pieza por índice del enum: agregar tipos al final para no romper partidas guardadas).
- **El modelo actual cuenta piezas, no las ubica**: para salas, acceso y estilo hace falta guardar cada pieza (tipo, posición, rotación, semilla). Es un cambio de formato de guardado; conviene hacerlo antes de que existan partidas que importen.
- **"Día de juego" sin definir**: todos los costos por día (sueldos, madurez, estrés, alquiler) dependen de su duración. Si un día dura menos de 1 hora, el mantenimiento pesa más.
- **Competencia con los jugadores**: fragua, tienda y cocina del gremio compiten con los negocios con licencia del pueblo. El Jefe vende las licencias (ingreso) y a la vez compite con ellas. Es un dilema buscado, pero en la fase online puede sentirse injusto para el artesano. Mitigación posible: la herrería del gremio solo repara, nunca forja (ya es así aquí).
- **Personal**: la fase 1 necesita NPC de personal (recepcionista, tabernero) con sueldo y nivel. Está en la hoja de ruta (recepcionistas NPC), pero las demás profesiones de §6.1 suman trabajo.
- **Luces**: velas y candelabros con luz real son caros en URP si hay muchos. Regla: luz real solo en 1-2 piezas por sala; el resto, emisivo.
- **Costo del sistema procedural**: el generador de primitivas, el shader y la escena de prueba son unas semanas de programación; después cada pieza nueva es una receta de 30-80 líneas. Es la misma inversión que ya se hizo para las espadas, y parte del código (Torno, Extrusión, Facetado) se comparte con armas, armaduras (`armaduras_y_equipo.md` §5) y placas.

---

## 10. Ideas del autor del 2026-11-18 (dictadas; lo firme está en DECISIONES.md)

Referencia: simuladores tipo Tavern Simulator: se empieza con un local mínimo y se agranda con la plata ganada. El gremio tiene que verse cada vez más grande e imponente gracias al dinero y la reputación.

- **Parcela del gremio**: una sola, grande (4 parcelas del poblado o más), reservada. Nadie compra ni construye ahí; los caminos la rodean.
- **Gremio inicial**: recepción con el tablón de misiones; una sala chica aparte donde el recién llegado ve su clase (la escena típica); la habitación del Jefe. Nada más.
- **Habitación del Jefe**: despacho con escritorio, mesa y silla para reuniones privadas, y aparte su parte privada (cama, almacén personal, inventario): es su casa.
- **Después, pagando**: comedor con cocina; hostal con habitaciones en un segundo piso; almacén general en el sótano (madera, piedra, recursos); herrería chica y tienda chica del gremio; decoración.
- **Tienda del gremio**: tiene tope; no vende cosas muy caras. Vende lo que los aventureros traen de las mazmorras y lo que importa de la Corona; también exporta. Las tiendas de jugadores van afuera, con sus precios.
- **Cómo se construye**: vista desde arriba, estilo Los Sims (paredes, puertas, ventanas), o pagar y que la sala se construya sola. El Jefe elige dónde va cada sala y la puerta aparece sola.
- **Problema que marcó el autor**: si las salas son fijas, no se puede agrandar la recepción porque está rodeada.
- **Propuesta de la sesión (sin aprobar)**: salas rectangulares sobre grilla (§2), vista desde arriba; se agranda arrastrando un borde hacia celdas libres; una sala vecina se puede mudar entera con sus muebles pagando una parte de su costo; fachada y techo se regeneran solos con el tamaño y el rango.
- **Aprobado el 2026-11-18**: la propuesta de salas por rectángulo con mudanza. **Almacén desde el inicio.** Los núcleos se guardan ahí. **Establo** (más adelante): carreta de comerciante que se carga con lo que se exporta a la Corona (a futuro, a un gremio aliado) y se ve partir.
