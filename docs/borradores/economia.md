> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Economía: precios de referencia y flujo del dinero

Se apoya en DISENO.md (Economía del gremio, Negocios y licencias, Gobierno, Valor y tasación, Territorio) y en DECISIONES.md (economía cerrada, moneda, pago del contrato al cumplirse).

Abreviaturas: **c** = cobre, **p** = plata, **o** = oro. 100 c = 1 p; 100 p = 1 o.

Contenido:
1. Las dos anclas
2. Ingreso por hora: aventurero y gremio
3. Precios de la vida diaria
4. Equipo, tasación y reparación
5. Pueblo: licencias, parcelas, casas, impuestos
6. Servicios de la Corona y del templo
7. Fuentes y sumideros del dinero
8. Comprobación: ¿tienen sentido los precios?
9. Números del prototipo que quedarían desalineados
10. Decisiones para el autor y observaciones

---

## 1. Las dos anclas

1. **El pan cuesta cobre.** Lo básico (pan, agua, cerveza, un catre) cuesta lo mismo en todos los tiers: el pan es pan. Lo que escala con el tier son los **lujos con bono** (comida con bonos más fuertes, pociones mayores, equipo).
2. **El contrato F de dificultad 1,0 paga 5 p**: 1 p por cada uno de los 4 y 1 p para el gremio (20 %).

### 1.1 Contrato base por tier
Escala ×2,5 por tier. Con ×2 por tier de horas (DISENO.md), el dinero total ganado en cada tier crece ×5: lo de un tier se vuelve barato en el siguiente, que es lo que se quiere.

| Tier | Contrato base (dif. 1,0) | Por miembro (grupo de 4) | Gremio (20 %) |
|---|---|---|---|
| F | 5 p | 1 p | 1 p |
| E | 12 p | 2,4 p | 2,4 p |
| D | 30 p | 6 p | 6 p |
| C | 75 p | 15 p | 15 p |
| B | 190 p | 38 p | 38 p |
| A | 480 p | 96 p | 96 p |
| S | 1200 p (12 o) | 240 p | 240 p |

El precio final lo fija el explorador de la Corona: `base × dificultad estimada × urgencia × (1,2 si hay jefe)` (ver `mazmorras_y_misiones.md` §6). Un rango por debajo del aventurero: ×0,6; uno por encima: ×1,5.

---

## 2. Ingreso por hora

### 2.1 Aventurero
Supuestos: unas 2,7 mazmorras por hora de juego en F (8 en 3 h, ver `enemigos.md` §6.4), algo menos en tiers altos por mazmorras más largas. "Botín" = equipo vendido (a un mercader o a jugadores) y monedas sueltas, aproximado al 40 % del contrato.

| Tier | Mazmorras/h | Contrato/h | Botín/h | **Ingreso/h** | Gasto de mantenimiento/h | **Neto/h** | Horas del tier | **Neto del tier** |
|---|---|---|---|---|---|---|---|---|
| F | 2,7 | 2,7 p | 1,1 p | **3,8 p** | 1,3 p | 2,5 p | 3 | ~7,5 p |
| E | 2,5 | 6 p | 2,4 p | **8,4 p** | 2,5 p | 5,9 p | 6 | ~35 p |
| D | 2,3 | 14 p | 5,6 p | **20 p** | 5 p | 15 p | 12 | ~180 p |
| C | 2,2 | 33 p | 13 p | **46 p** | 10 p | 36 p | 25 | ~9 o |
| B | 2,1 | 80 p | 32 p | **112 p** | 22 p | 90 p | 45 | ~40 o |
| A | 2 | 192 p | 77 p | **270 p** | 50 p | 220 p | 80 | ~175 o |
| S | 2 | 480 p | 190 p | **670 p** | 110 p | 560 p | 130 | ~730 o |

El **mantenimiento** (comida, bebida, pociones, reparación, posada) baja de ~35 % del ingreso en F a ~16 % en S. Es intencional: en F cada cobre cuenta; en S el dinero se va en lujos, casa, equipo e impuestos.

### 2.2 Gremio
El gremio cobra su parte del contrato, vende recursos a la Corona y recauda en el pueblo. Ejemplo con **4 grupos activos** (jugadores o NPC) haciendo 2,5 mazmorras por hora cada uno, es decir 10 mazmorras/h:

| Tier del gremio | Parte de contratos/h | Recursos vendidos/h | Pueblo (licencias, impuestos, parcelas) /h | **Total/h** |
|---|---|---|---|---|
| F | 10 p | 25 p | 2-5 p | **~38 p** |
| E | 24 p | 75 p | 5-15 p | **~105 p** |
| D | 60 p | 190 p | 15-40 p | **~2,8 o** |

Los recursos (`enemigos.md` §8, 2-3 p por mazmorra F) pesan más que la parte del contrato. Esto convierte la decisión "¿vendo los recursos a la Corona o se los ofrezco a los artesanos?" en la palanca principal del Jefe (§7.3).

Un gremio vacío sin NPC no gana nada: los NPC son el piso de ingreso del modo Jefe en solitario.

---

## 3. Precios de la vida diaria

Precios de referencia de un vendedor NPC del gremio. Los negocios de jugadores ponen su propio precio.

### 3.1 Comida y bebida
| Producto | Precio | Tier del bono | Nota |
|---|---|---|---|
| Agua del pozo | gratis | — | Calma la sed, sin bono |
| Pan | **3 c** | — | Calma el hambre, sin bono |
| Pan de viaje | 8 c | — | Se come en la sala de descanso de una mazmorra |
| Cerveza | 5 c | — | Sed, sin bono (con bono, ver `oficios.md`) |
| Plato del día (taberna del gremio) | 20 c | F | Bien alimentado menor |
| Comida con bono de F (guiso, brocheta) | 25-40 c | F | Ver catálogo en `oficios.md` §6 |
| Comida con bono de E | 70-120 c | E | |
| Comida con bono de D | 2-4 p | D | |
| Comida con bono de C y más | 6-40 p | C-S | Ingredientes de mazmorras altas |
| Banquete de grupo (4 personas) | ×3 del plato de su tier | — | Un solo bono para los 4 |

### 3.2 Posada y descanso
| Servicio | Precio | Efecto |
|---|---|---|
| Carpa propia | gratis | Descanso acumulado ×1 |
| Catre en la sala común | 15 c/noche | Descanso ×1,25, fatiga −10 |
| Habitación | 50 c/noche | Descanso ×1,5, fatiga −20 |
| Suite | 3 p/noche | Descanso ×2, fatiga −30, guarda el equipo |
| Baño | 10 c | Fatiga −10 (una vez cada hora de juego) |
| Casa propia | — | Descanso ×1,5 a ×2,5 según la casa (ver §5.3) |

### 3.3 Pociones (precio de vendedor NPC)
| Poción | F | E | D | C+ |
|---|---|---|---|---|
| Vida (menor / media / mayor / superior) | 30 c | 1 p | 3 p | 8-40 p |
| Vigor o maná | 25 c | 80 c | 2,5 p | 7-35 p |
| Cura de un estado (antídoto, ungüento, vendas…) | 15-25 c | 50 c | 1,5 p | 4-20 p |
| Tónico contra la fatiga | — | 1,5 p | 4 p | 10-40 p |

---

## 4. Equipo, tasación y reparación

### 4.1 Valor real de un arma por rareza
`Valor = base del tier × multiplicador de rareza × material × (1 + historia)`, con la historia sumando 0 a +50 % (DISENO.md: la historia aumenta el valor).

Multiplicadores de rareza: Común ×1 · Poco común ×2,5 · Raro ×6 · Épico ×15 · Legendario ×40 · Mítico ×100.

| Tier | Común | Poco común | Raro | Épico | Legendario | Mítico |
|---|---|---|---|---|---|---|
| F | 1,5 p | 3,8 p | 9 p | 22 p | 60 p | 1,5 o |
| E | 4 p | 10 p | 24 p | 60 p | 1,6 o | 4 o |
| D | 10 p | 25 p | 60 p | 1,5 o | 4 o | 10 o |
| C | 25 p | 62 p | 1,5 o | 3,8 o | 10 o | 25 o |
| B | 60 p | 1,5 o | 3,6 o | 9 o | 24 o | 60 o |
| A | 1,5 o | 3,8 o | 9 o | 22 o | 60 o | 150 o |
| S | 4 o | 10 o | 24 o | 60 o | 160 o | 400 o |

Lectura: un Raro de F cuesta unas **2,5 h** del ingreso de F; un Mítico de S, unas **60 h** de ingreso de S. Las armaduras valen lo mismo por pieza ×0,6.

### 4.2 Tasación: por porcentaje
| Quién tasa | Tarifa | Precisión |
|---|---|---|
| Tasador NPC del gremio | **8 %** del valor real, mínimo 5 c | ±30 % |
| Tasador jugador | lo que él fije; recomendado 3-6 % | ±25 % (Aprendiz) a ±3 % (Gran maestro) |
| Cristal de tasación (mejora del gremio) | 4 % | ±15 %; solo rareza y material, no efectos |

El porcentaje se cobra **sobre el valor real** aunque el tasador no lo sepa exacto: el servidor lo calcula, el cliente paga sin saber cuánto vale hasta después. Una tarifa fija haría que nadie tasara lo barato y todos tasaran lo caro al mismo precio.

### 4.3 Venta a un mercader NPC
| Estado del item | Paga |
|---|---|
| **Sin tasar** | Lo que valdría como **Común** de su tier y material, ×0,3. Un Legendario sin tasar se vende como chatarra |
| Tasado | 40 % del valor tasado |
| Con historia "notable" (jefe con nombre, primero del reino) | +10 % |

Esto hace que tasar siempre convenga a partir de Poco común, y que **el tasador sea el que revela la oportunidad**: buen momento de stream ("¿sabías que vendías un Legendario como chatarra?").

### 4.4 Reparación
- Cada mazmorra gasta 5-15 % de durabilidad del arma y la armadura.
- Reparar con un herrero NPC: **10 % del valor del item por cada 100 % de durabilidad** (una salida media: ~1 %).
- Herrero jugador: precio libre, con materiales (lingotes) en vez de dinero puro. Repara mejor (ver `oficios.md`).
- Cada reparación completa **baja 2 % la durabilidad máxima**. Pasadas ~25 reparaciones, el item conviene desguazarlo (sumidero de items y fuente de planos, ver `oficios.md` §4).

---

## 5. Pueblo: licencias, parcelas, casas, impuestos

Precios para un gremio de rango F. Escalan con el **rango del gremio** (×2 por rango), no con el del aventurero.

### 5.1 Licencias de negocio
| Concepto | Precio de referencia (gremio F) | Lo fija |
|---|---|---|
| Venta en la calle (uno a uno) | gratis | — |
| Puesto pequeño | 5 c/día de puesto | Jefe (0-20 c) |
| Licencia de rubro (taberna, herrería, alquimia…) | **25 p** pago único + 1 p por semana | Jefe, dentro de una banda de la Corona (10-60 p) |
| Segunda licencia del mismo dueño | ×1,5 | |
| Traspaso de licencia a otro jugador | 20 % del precio de la licencia | |

25 p es unas 4 h de neto de E, o el primer gran objetivo de un artesano. La Corona se queda con el **20 % de cada licencia** (sumidero).

### 5.2 Parcelas
- Residencial: **12 p** (gremio F). Comercial: **30 p**.
- El precio sube con la ocupación del territorio: `precio × (1 + parcelas ocupadas ÷ parcelas totales)`. Con el territorio casi lleno, se paga el doble. Es la manera de que el terreno valga más en un pueblo próspero.
- Reventa entre jugadores: libre; el gremio cobra un 5 % de escritura.

### 5.3 Casas y locales
Se construyen con materiales (carpintero, minero, `oficios.md`) más una tasa de obra del gremio. Precio de referencia si se compran los materiales a NPC:

| Construcción | Costo | Descanso | Cocina con bono | Almacén |
|---|---|---|---|---|
| Carpa | gratis | ×1 | no | 10 huecos |
| Choza | 15 p | ×1,5 | sí | 20 |
| Casa | 60 p | ×2 | sí, +1 duración | 40 |
| Casa grande | 3 o | ×2,5 | sí, +2 duración | 80 |
| Local de negocio | 40 p (además de la licencia) | — | — | vitrina 8 + almacén 60 |

### 5.4 Impuestos locales (los fija el Jefe; la Corona pone topes)
| Impuesto | Rango que puede fijar el Jefe | Recomendado | Tope de la Corona |
|---|---|---|---|
| A la venta en locales con licencia | 0-10 % | 4 % | 15 % |
| Puesto callejero | 0-20 c/día | 5 c | — |
| Propiedad (por parcela) | 0-2 % del valor por semana | 0,5 % | 3 % |
| Comercio con visitantes de otros gremios | 0-15 % | 5 % | 20 % |
| Comisión del gremio en contratos | 10-30 % | 20 % (el de DISENO.md) | — |

La Corona retiene un **diezmo del 10 %** de lo que el Jefe recauda en impuestos (sumidero). Impuestos altos: más caja, menos artesanos que se instalan (los NPC visitantes y los jugadores comparan). Es un dilema real para el Jefe y su Gobernante.

---

## 6. Servicios de la Corona y del templo

### 6.1 Préstamos de la Corona (al gremio)
| Rango del gremio | Tope | Interés (total, fijo) | Retención por contrato |
|---|---|---|---|
| F | 60 p | 15 % | 30 % de lo que la Corona paga al gremio |
| E | 2 o | 12 % | 30 % |
| D | 6 o | 10 % | 25 % |
| C y más | ×3 por rango | 8 % | 25 % |

Un préstamo a la vez. Si la deuda no baja en 7 días, el gremio pierde progreso de rango. El interés es un **sumidero**. El préstamo es **dinero creado** que se destruye al devolverse: neutro a largo plazo salvo el interés.

### 6.2 Torneos
- Inscripción de referencia: F 50 c, E 1,5 p, D 4 p (×2,5 por tier). El Jefe la fija.
- Bolsa: inscripciones − comisión del gremio (0-30 %, recomendado 15 %).
- La Corona cobra **10 % de la bolsa** por permiso de arena (sumidero).
- Torneos "de exhibición" con bolsa puesta por el Jefe: gasto del gremio, prestigio y contenido de stream.

### 6.3 Reintento de la misión de ascenso
- El primer intento es gratis. Cada reintento paga a la Corona **una parte de miembro de un contrato del tier**: F 1 p, E 2,4 p, D 6 p, etc. (sumidero).
- Espera mínima entre intentos: 1 h de juego.

### 6.4 Templo: reasignar estadísticas
`Costo = base del tier × 2^(n − 1)`, con n = número de reasignaciones en ese tier, máximo ×8.

| Tier | Base | 2.ª | 3.ª | 4.ª o más |
|---|---|---|---|---|
| F | **gratis la primera**, después 2 p | 4 p | 8 p | 16 p |
| E | 5 p | 10 p | 20 p | 40 p |
| D | 12 p | 24 p | 48 p | 96 p |
| C | 30 p | 60 p | 1,2 o | 2,4 o |
| B | 75 p | 1,5 o | 3 o | 6 o |
| A | 1,8 o | 3,6 o | 7,2 o | 14,4 o |
| S | 4,5 o | 9 o | 18 o | 36 o |

La primera vez en cada tier cuesta media hora de ingreso; repetir se vuelve caro rápido. Pasivas con el instructor: gratis una vez por tier (HABILIDADES.md §4.6), después **25 % del costo del templo**.

### 6.5 Otros servicios
| Servicio | Precio | A quién va |
|---|---|---|
| Quitar una Marca de Bestia en el templo | 20 % del contrato S del momento | Corona (sumidero) |
| Seguro de muerte del gremio | 8 % del valor declarado del equipo, por misión | Gremio |
| Cambio de rama en el templo (clases.md) | 3 contratos del tier | Corona (sumidero) |
| Registro de una firma de artesano | 1 p | Corona (sumidero) |

---

## 7. Fuentes y sumideros

### 7.1 Fuentes (dinero que entra al juego)
| Fuente | Peso | Quién la controla |
|---|---|---|
| **Contratos de la Corona** | Principal (~55 %) | Precio por explorador |
| **Compra de recursos por la Corona** | Grande (~28 %) | Precio fijo por recurso |
| Mercaderes NPC que compran equipo | Media (~10 %) | Precio por §4.3 |
| Monedas sueltas de enemigos y cofres | Chica (~4 %) | Tablas de botín |
| Premios de eventos (desbordes defendidos, mensajeros del rey) | Chica, a saltos (~3 %) | Desarrollador |
| Préstamos | Temporal | Se destruye al devolverse |

### 7.2 Sumideros (dinero que sale del juego)
| Sumidero | Ya existe en el diseño | Peso estimado |
|---|---|---|
| Construcción y mejoras del gremio (obreros y materiales NPC) | Sí | **El mayor** (lo paga el Jefe) |
| Comida, bebida, pociones de vendedores NPC | Sí | Grande en F-E, chico en S |
| Reparación con herrero NPC | Sí | Medio |
| Templo (estadísticas, rama, Marcas) | Sí | Medio |
| Interés de préstamos | Sí | Chico |
| Pérdida de equipo al morir | Sí (destruye items, no dinero) | — |
| **Propuestos**: parte de la Corona en licencias (20 %), diezmo de impuestos (10 %), permiso de arena (10 %), reintentos de ascenso, registro de firmas, escrituras (5 %) | No | Medio en conjunto |
| **Propuesto**: mantenimiento semanal del gremio (personal NPC, edificio) | No | Grande, escala con el tamaño |
| **Propuesto**: comisión de la casa de subastas del gremio (5 %, la mitad a la Corona) | No | Medio en tiers altos |
| **Propuesto**: lujos sin poder (decoración de casa, tintes, cosméticos de placa, estandartes) | No | Abierto: es el sumidero de los ricos |

### 7.3 ¿Se infla?
**Sí, a la larga, si no se agregan sumideros.** Las fuentes (contratos, recursos) son proporcionales a las mazmorras hechas, sin límite. Los sumideros de hoy (comida, reparación, pociones) pesan menos a medida que sube el tier. Un jugador de S neto de 560 p/h acumula 730 o en el tier; si solo gasta en mantenimiento, el dinero se amontona y los precios entre jugadores suben para todos, incluidos los nuevos de F.

Defensas, de más a menos importante:
1. **Lo básico tiene precio NPC fijo** (pan, catre, pociones menores). La inflación entre jugadores no toca al nuevo en lo esencial.
2. **Sumideros que escalan con la riqueza**: impuesto de propiedad (porcentaje del valor), mantenimiento del gremio según su tamaño, lujos sin tope (decoración, casa grande).
3. **Sumideros de items**: muerte, durabilidad máxima que baja, desguace para planos. Menos items en circulación sostienen su precio sin crear dinero.
4. **El Jefe como regulador**: impuestos y comisión le dan herramientas para enfriar el pueblo. Es una decisión con efecto visible, lo que pide DECISIONES.md ("cada sistema debería darle un dilema").
5. **Temporadas** (Rey Demonio): un evento de temporada puede pedir donaciones a la Corona con recompensa de prestigio (sumidero voluntario que da contenido de stream: "el gremio donó 50 o para la guerra").

### 7.4 El dilema central del Jefe: recursos
Los recursos son del gremio (decidido). Propuesta para que los artesanos tengan materiales sin romper esa regla:
- El Jefe elige, por recurso, **vender a la Corona** (precio fijo, dinero seguro) u **ofrecerlo en el almacén del gremio** a los artesanos del pueblo a un precio que él fija (mínimo el de la Corona).
- Vender a la Corona crea dinero. Vender a los artesanos lo mueve dentro del pueblo y alimenta oficios, licencias e impuestos.
- **Recompensa por hallazgo** (opcional, la fija el Jefe, 0-30 % del precio Corona): parte de lo que vale el recurso se paga al grupo que lo trajo. Más atractivo para los aventureros, menos caja.

---

## 8. Comprobación

| Pregunta | Cuenta | ¿Tiene sentido? |
|---|---|---|
| ¿Un aventurero F puede comer? | Mantenimiento 1,3 p/h sobre 3,8 p/h | Sí, le queda el 65 % |
| ¿Un pan es "cobre"? | 3 c = 1/33 de una plata; un aventurero F (380 c/h) gana un pan cada ~30 s de juego | Sí |
| ¿Una poción menor duele en F? | 30 c = ~5 min de ingreso F | Sí: pesa, se piensa |
| ¿Y en S? | 30 c = ~2 s de ingreso. Por eso las pociones de S cuestan 8-40 p | Sí, con la escala de pociones |
| ¿Un Raro de F es una meta? | 9 p = ~2,5 h de ingreso F, casi todo el tier | Sí: se encuentra más de lo que se compra |
| ¿Una parcela en F? | 12 p > neto de todo F (7,5 p) | Se compra a mitad de E. Bien: la carpa es la experiencia de F |
| ¿Una licencia? | 25 p = 4 h de neto de E | Meta de E-D o de un artesano dedicado |
| ¿El templo frena el cambio de build? | F: la primera gratis, la segunda 2 p (~30 min) | Sí, sin castigar al nuevo |
| ¿El gremio F puede construir? | ~38 p/h con 4 grupos; una mejora F (20-100 p) cuesta 0,5-2,5 h | Sí: el ritmo de un tycoon |
| ¿El gremio se queda sin caja? | Contratos pagan al cumplirse, sin adelanto; mantenimiento semanal propuesto ~10 % del ingreso | Solo si malgasta (lo pide DECISIONES.md) |
| ¿El reintento de ascenso es castigo? | F 1 p = 15 min de ingreso | Pesa poco; la espera de 1 h pesa más |

---

## 9. Números del prototipo que quedarían desalineados

Sin leer el código; según lo que DISENO.md, DECISIONES.md y HOJA_DE_RUTA.md dicen que existe.

| En el prototipo | Esta propuesta | Qué cambiar |
|---|---|---|
| Tasación con tarifa fija (la hoja de ruta tiene pendiente "tasación por porcentaje") | 8 % del valor real con NPC | Cambiar la fórmula de cobro |
| El gremio "compra botín" (DISENO.md: el capital se gasta en "construir, tasar y comprar botín") | El equipo es del aventurero; el gremio solo recibe recursos | Revisar si el gremio compra espadas a los NPC. Si se mantiene, que sea como tienda (compra al 40 % de lo tasado), no como obligación |
| Venta de espadas sin tasar | Paga como Común ×0,3 | Ajustar el precio de compra del botín sin tasar |
| Contrato F de 5 p con el multiplicador de dificultad 0,8-1,3 | Igual, más urgencia, jefe y error del explorador | Sumar los factores; el multiplicador actual se usa como "dificultad real" |
| Reparto fijo 1 p por miembro + 1 p gremio | Comisión del 20 % ajustable por el Jefe (10-30 %) | Pasar el reparto a porcentaje |
| Recursos que no existen todavía (en curso) | Lista con precio en `enemigos.md` §8 | Usar esa tabla como datos iniciales |
| Préstamos con retención (porcentaje no documentado) | 30 % de retención en F, 15 % de interés, tope 60 p | Ajustar a la tabla §6.1 |
| Capital inicial del gremio (valor no documentado) | **80 p**: unas 2 h de ingreso de un gremio F con 4 grupos | Revisar contra lo que cuesta la primera mejora |
| Experiencia de los NPC por misión simulada (si existe) | ~565 por mazmorra F con éxito | Ver `enemigos.md` §6.4 |
| Contratos de otros tiers (si el prototipo escala distinto de ×2,5) | Tabla §1.1 | Alinear |

---

## 10. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | Escala de contratos por tier | **×2,5 por tier** (F 5 p → S 12 o). Con ×2 de horas, cada tier rinde ×5 el anterior. |
| 2 | Tasación | **Porcentaje del valor real**: 8 % NPC, libre para jugadores (recomendado 3-6 %). |
| 3 | Mercader NPC con items sin tasar | **Paga como Común ×0,3.** Hace imprescindible al tasador. |
| 4 | ¿Lo básico a precio NPC fijo e igual en todos los tiers? | **Sí**: protege al nuevo de la inflación entre jugadores. |
| 5 | ¿Quién decide si los recursos van a la Corona o a los artesanos? | **El Jefe, por recurso**, con precio mínimo el de la Corona. Más una recompensa por hallazgo opcional. |
| 6 | ¿Comisión del gremio fija (20 %) o ajustable? | **Ajustable 10-30 %.** Otro dilema del Jefe; 20 % por defecto. |
| 7 | Sumideros nuevos | **Aceptar** la parte de la Corona en licencias, diezmo, permiso de arena, mantenimiento semanal del gremio y lujos sin poder. Son los que escalan con la riqueza. |
| 8 | Precios del pueblo escalan con el rango del **gremio**, no del aventurero | **Sí** (×2 por rango del gremio). |
| 9 | Templo | **Gratis la primera vez en F**, después base del tier × 2^(n−1), tope ×8. |
| 10 | Capital inicial del gremio | **80 p**, a validar con la primera hora de juego del Jefe. |

### Observaciones
- **Dos fuentes grandes sin techo**: contratos y recursos crecen con las mazmorras hechas. La economía de un gremio con muchos jugadores activos se inflará antes que la de uno chico. Los impuestos del Jefe son la herramienta local; los sumideros globales (mantenimiento, lujos) la de fondo. Medir con el tester automático.
- **Resultado de la cuenta de recursos**: el gremio gana más vendiendo recursos que con su parte del contrato. Si se quiere que el contrato sea el ingreso principal, bajar los precios de la Corona a la mitad. Recomiendo dejarlo así: hace que la decisión sobre los recursos importe.
- **Carisma y mercaderes de otros reinos**: no se modeló. Propuesta: −0,5 % de precio por punto de Carisma sobre la base, tope −20 %, solo con mercaderes NPC visitantes (DISENO.md).
- **Linaje**: comparte banco. Un veterano de S puede financiar a su personaje nuevo de F con oro sin límite. Lo frena el tier mínimo del equipo (clases.md §6.4) pero no la comida ni las pociones, que son baratas. Aceptable; vigilar que no rompa la experiencia de F.
- **Muerte**: perder el equipo llevado es el mayor sumidero de items. Si el castigo se suaviza (está "sin confirmar" en DECISIONES.md), hace falta otro sumidero de items: la durabilidad máxima que baja (§4.4) cubre parte.
- **Visitas entre gremios**: el impuesto al visitante y la comisión del anfitrión pueden sumarse en una misma venta; definir cuál manda.
- **Los números de tiers altos** (C a S) solo son proporciones. No hay contenido diseñado todavía que los valide.

## Cadena de precios de lo fabricado (idea del autor, 2026-11-17)
Sin aprobar; anotado tal como lo dictó.
- **El precio de un producto sale de sus insumos**: si un pan vale 10 de cobre, la harina para hacerlo vale alrededor de 4. Los números de la economía deben cerrar hacia atrás por toda la cadena.
- **Agua**: sale de pozos que el Jefe del gremio puede construir; en la práctica es gratis.
- **Recetas con un segundo insumo**: pan = harina + levadura, o harina + sal.
- **Insumos menores** (levadura, sal y similares): se importan de la Corona o aparecen en las bolsas de botín de las misiones. Son recursos chicos, que ocupan poco espacio para poder llevar varios.
- El balance de la compra de sobrantes abarca **armas y recursos**, y se decide mirando la economía entera, no como un parche.

Por decidir: margen del artesano sobre los insumos; precio de importación de la Corona frente al de botín; cuánto ocupa un insumo menor en la mochila.

## Oficios de servicio y negocios de jugadores (anotado el 2026-11-17, sin aprobar)
Dictado por el autor. Principio: **todo tiene que ser comercio**. El jugador es el aventurero que se busca la vida: más poder, más riqueza, más influencia o más fama.
- **Peluquero / barbero** (un solo oficio): un jugador le corta el pelo y la barba a otro por un pago. Es la vía dentro del juego para cambiar peinado y barba (ver `creacion_personaje.md`).
- **Hasta dos oficios por jugador** (por ejemplo, herrero y peluquero).
- **NPC de la Corona para cubrir faltantes**: si en un pueblo no hay quien haga un oficio, o hay muy pocos y se conectan poco, el líder del gremio o el gobernador del lugar puede pedirle a la Corona un NPC que lo cubra. El NPC no tiene local propio: atiende dentro del gremio, hasta que se quede definitivamente o hasta que jugadores ocupen ese lugar.
- **Negocios con dueño**: un jugador puede ser dueño de un restaurante, una tienda o una cafetería. Contrata jugadores (meseros, con pago por trabajo diario) o NPC, para que el negocio funcione medio automatizado mientras él es el dueño.
- Falta definir: quién detecta el faltante y con qué umbral; costo de pedir el NPC; qué gana un jugador empleado; cómo se evita que los NPC desplacen a los jugadores.
