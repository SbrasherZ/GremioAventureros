> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Mazmorras, salas y tipos de misión

Se apoya en DISENO.md (Contenido procedural, Dificultad y precio, Grupos, Niveles y ascenso, PvP, Desbordes, Rey Demonio) y en los otros borradores: enemigos y experiencia en `enemigos.md`, precios en `economia.md`, fatiga en `oficios.md` §8.

Contenido:
1. Cómo se genera una mazmorra
2. Catálogo de salas
3. Reglas de conexión y duración
4. Tier y dificultad propia
5. Biomas de F y E
6. El explorador de la Corona y el precio del contrato
7. Tipos de misión
8. La mazmorra que se fortalece y el desborde
9. Decisiones para el autor y observaciones

---

## 1. Cómo se genera una mazmorra

```
semilla ─► bioma (según el territorio)
        ─► dificultad propia real (0,8 a 1,3)
        ─► grafo de salas (§3)
        ─► prefab de cada sala (catálogo del bioma, por tamaño y puertas)
        ─► contenido de cada sala (enemigos por presupuesto de amenaza, trampas, cofres)
        ─► jefe sí/no, sala secreta sí/no
```

- Todo sale de la semilla: dos grupos con la misma mazmorra encuentran lo mismo. Una mazmorra se guarda como semilla + estado (salas limpias, núcleo sellado).
- **El núcleo**: toda mazmorra termina en la sala del núcleo, una piedra que late. **Limpiar la mazmorra = sellar el núcleo.** Mientras el núcleo esté activo, la mazmorra se fortalece (§8). Si hay jefe, custodia el núcleo.
- **Presupuesto de amenaza**: cada sala de combate tiene uno; el generador compra enemigos con él. El costo de cada enemigo es su experiencia (`enemigos.md` §1). Presupuesto de una sala = `base del tier × dificultad × (1 + 0,05 × posición en la espina)`: la tensión sube hacia el final. Base: F 75, E 200.

---

## 2. Catálogo de salas

| Sala | Qué pasa | Duración | Contenido procedural | Prefabs por bioma |
|---|---|---|---|---|
| **Entrada** | Punto de llegada; el grupo se prepara. Placa con lo que dijo el explorador | 0,3 min | Nada | 1 |
| **Combate** | Pelea por presupuesto de amenaza. Las puertas se cierran hasta terminar (salvo huir por donde se entró) | 1,5-2 min | Especies del bioma, modificadores, colocación (emboscadores, arqueros en altura) | 4 (chica, media, grande, con desnivel) |
| **Trampa** | Pasillo o sala con trampas: placas de presión, péndulos, dardos, suelo que cae. Se esquivan, se desarman (Ladrón) o se soportan | 0,5-1 min | Tipo, posición y ritmo de trampas; daño según tier | 2 |
| **Cofre** | Uno o dos cofres; a veces uno es una trampa (cofre mordedor: enemigo) | 0,5 min | Botín por tier y dificultad; 10 % de cofre trampa | 1 (rincón añadido a otra sala) |
| **Descanso** | Hoguera segura: comer pan de viaje, beber, reparar (si hay un herrero en el grupo). La regla activa y la barra no se cambian aquí (solo fuera de la mazmorra) | 1-2 min (lo decide el grupo) | Nada | 1 |
| **Puzle simple** | Palancas en orden, placas que hay que pisar a la vez (cooperativo), altares de elemento. Abre una rama o un atajo | 1-2 min | Tipo y solución por semilla, de una lista de 4-5 puzles | 1-2 |
| **Recursos** | Vetas de mineral, hierbas, nidos; se recolecta con tiempo (enemigos que patrullan) | 1 min | Tipo y cantidad de recurso | 1 |
| **Secreta** | Detrás de una pared rompible o una palanca escondida, con pista visible (grieta, corriente de aire) | 1 min | Cofre mejor; 30 % de plano (`oficios.md` §4.1); a veces un rumor para una clase oculta | 1 |
| **Jefe** | Sala grande que custodia el núcleo | 3-4 min | Jefe (`enemigos.md` §7), fases | 1 por bioma |
| **Núcleo** | Sellar el núcleo: 10 s de canalización en la que llegan los últimos enemigos | 0,5-1 min | Una oleada final pequeña si no hay jefe | Parte de la sala final |

Costo de arte: unos **12-14 prefabs por bioma**, armados con un kit modular (paredes, suelos, columnas, puertas) del bioma. Los prefabs se reutilizan entre biomas cambiando el kit.

---

## 3. Reglas de conexión y duración

### 3.1 El grafo
- **Espina**: una línea de salas desde la entrada hasta la sala final (jefe o núcleo). Es el camino obligatorio.
- **Ramas**: de 1 a 3 ramas de 1 o 2 salas que salen de la espina y terminan en cofre, recursos o secreta. Son opcionales: el grupo decide si gasta tiempo (y fatiga) en ellas.
- **Atajo**: un puzle puede abrir un atajo de vuelta a la entrada (para huir con el botín si el jefe es demasiado).

### 3.2 Reglas
1. La primera sala después de la entrada es de combate y **fácil** (presupuesto ×0,7): calentamiento.
2. Nunca dos salas de trampa seguidas.
3. El descanso, si existe, es **la sala anterior al jefe** (antesala).
4. La sala secreta sale de una sala de combate, nunca de la espina directamente.
5. El puzle siempre abre algo opcional (rama o atajo), nunca la espina: un grupo que no lo resuelve igual puede terminar.
6. El cofre trampa nunca está en la sala secreta.
7. Como mucho una sala secreta y un jefe por mazmorra.

### 3.3 Duración objetivo: 10 a 15 minutos
El generador suma las duraciones estimadas (§2) y agrega o quita salas de combate de la espina hasta caer en la franja.

| Plantilla (F, dificultad 1,0) | Salas | Minutos |
|---|---|---|
| Entrada + 5 combate + 1 trampa + 1 cofre + 1 descanso + jefe (50 %) + núcleo + pasillos | 10-11 | 12-14 con jefe, 10-11 sin jefe |
| Ramas opcionales (cofre, recursos, secreta) | +1-3 | +1-3 |

Con 5 salas de combate y 4-5 enemigos por sala, la mazmorra F tiene unos 22 enemigos: lo que supone la cuenta de experiencia de `enemigos.md` §6.4.

---

## 4. Tier y dificultad propia

El **tier** cambia las especies (F o E), el presupuesto base y el valor del botín. La **dificultad propia** (0,8 a 1,3, ya existe en el prototipo) cambia todo lo demás:

| Efecto | Dificultad 0,8 | 1,0 | 1,3 |
|---|---|---|---|
| Salas de combate en la espina | 4 | 5 | 6 |
| Presupuesto de amenaza por sala | ×0,8 | ×1 | ×1,3 |
| Enemigos sin modificadores (F) | 75 % | 65 % | 45 % |
| Probabilidad de jefe | 25 % | 50 % | 85 % |
| Daño de trampas (% de vida) | 8 % | 12 % | 16 % |
| Rareza de cofres | −1 grado de probabilidad | normal | +1 grado |
| Sala secreta | 15 % | 25 % | 40 % |
| Especies de un tier más (en F: hobgoblin o araña aislados) | 0 % | 5 % | 15 % |

Como el presupuesto se gasta en experiencia, una mazmorra de 1,3 da cerca de **un 60 % más de experiencia** que una de 1,0 (más salas, más presupuesto por sala, más jefes) y paga más (§6). El riesgo y la recompensa suben juntos.

---

## 5. Biomas de F y E

El bioma sale del territorio del gremio (bosque, montaña, pantano…), así cada gremio tiene sus mazmorras propias.

| Bioma | Tier | Especies | Rasgo del bioma (regla de sala) | Elementos frecuentes |
|---|---|---|---|---|
| **Cueva de goteo** | F | Slime, seta, (araña en dif. alta) | Charcos: el rayo salta más lejos en el agua; suelo resbaloso en salas grandes | Hielo, rayo |
| **Madriguera del bosque** | F | Lobo, jabalí, seta | Raíces y matorrales: emboscadores; poca luz | Naturaleza |
| **Campamento goblin** | F | Goblin (con chamán y arquero), lobo domado | Empalizadas y torres: arqueros en altura; cuerno de alarma en algunas salas | Fuego |
| **Bodega anegada** | F | Slime, goblin, (esqueleto en dif. alta) | Barriles explosivos (fuego); niveles de agua | Fuego, naturaleza |
| **Catacumba** | E | Esqueleto, araña, slime veterano | Montones de huesos (emboscadas), sarcófagos-cofre; penumbra (Sombra) | Oscuridad |
| **Nido de seda** | E | Araña tejedora, seta veterana | Redes en el suelo; telarañas que se queman con fuego | Naturaleza |
| **Ciénaga** | E | Hombre lagarto, slime, lobo veterano | Agua profunda (se sumergen); niebla | Rayo, naturaleza |
| **Taller de barro** | E | Gólem de barro, goblin veterano | Ruinas antiguas, puzles de altares; núcleos visibles | Fuego, hielo |
| **Fortín hobgoblin** | E | Hobgoblin, goblin, lobo veterano | Formaciones con escudo; puertas que se defienden | — |
| **Guarida de bandidos** | E | Bandido, lobo | Patrullas y alarma; base de la infiltración | — |

Costo de arte: **4 kits modulares para F** (cueva, bosque, campamento, bodega) y 6 para E. Se puede empezar con 2 (cueva y campamento) y sumar.

---

## 6. El explorador de la Corona y el precio del contrato

Antes de publicar el contrato, un explorador de la Corona entra a la mazmorra y vuelve con un **informe**. El informe es lo que ven el gremio y los aventureros en el tablón.

| Campo del informe | Cómo se genera | Exactitud |
|---|---|---|
| Tier | Real | **Exacto** (DISENO.md: el tier es público) |
| Bioma | Real | Exacto |
| Especies vistas | Las de las 2-3 primeras salas | Puede faltar alguna del fondo |
| Jefe | Real | Acierta el 80 %; 10 % de falsos "hay jefe" |
| Dificultad estimada | Real + error al azar (±0,10) | Aproximada |
| Madurez (§8) | Real | Exacta |

**Precio del contrato** = `base del tier × dificultad estimada × urgencia por madurez × 1,2 si el informe dice jefe`.

- Base: F 5 p, E 12 p (`economia.md` §1.1).
- Urgencia: Latente ×1; Agitada ×1,15; Hostil ×1,35; Crítica ×1,6.

**Qué estima el gremio** (DISENO.md): el personal clasifica la dificultad como baja, media o alta. Lo hace con el informe más la habilidad del recepcionista (Estimación) y los cristales de tasación, que reducen el error del explorador. El precio da una pista, pero no la respuesta: un contrato caro puede ser una mazmorra fácil con un explorador exagerado.

**Al terminar** la misión, el parte narrado revela la dificultad real. "El explorador se equivocó" es un buen momento de stream y alimenta la reputación del recepcionista.

---

## 7. Tipos de misión

Para cada tipo: qué se genera, qué decide el Jefe al aprobarla, qué puede salir mal y por qué sirve para un stream. Todas tienen además una **resolución simulada** para los aventureros NPC y los viewers del chat (éxito según poder del grupo contra dificultad, con un ajuste propio del tipo).

### 7.1 Limpiar mazmorra (sellar el núcleo)
- **Se genera**: la mazmorra completa (§1-4), el informe del explorador y el contrato.
- **Decide el Jefe**: aprobar o no el grupo (composición, rango ±1), recomendar no ir si la estimación es alta, vender un seguro.
- **Puede salir mal**: el informe falló (jefe no anunciado), el grupo muere en la sala del jefe, se agota el tiempo de la instancia, alguien abandona.
- **Stream**: la sala secreta, el jefe con nombre, el botín que se tasa al volver.

### 7.2 Caza
- **Se genera**: un objetivo en una zona abierta del territorio (bosque, montaña): una cantidad ("12 lobos de la manada del norte") o una bestia con nombre (especie + 2-3 modificadores + nombre). Huellas y rastros generados que llevan al objetivo.
- **Decide el Jefe**: la recompensa extra por el trofeo, si exige el trofeo intacto (golpe final sin fuego, por ejemplo) para venderlo mejor.
- **Puede salir mal**: la bestia huye a otra zona (Cobarde), la manada era más grande, otro grupo la caza primero (si hay varios contratos).
- **Stream**: la persecución, la bestia con nombre y su trofeo con historia.

### 7.3 Escolta
- **Se genera**: una ruta por el territorio (3 tramos y 2-3 puntos de emboscada), una caravana NPC (carro con vida, conductor con un rasgo: cobarde, codicioso…) y las oleadas (bandidos, lobos).
- **Decide el Jefe**: cuántos aventureros asigna (más gente, menos paga por cabeza), si acepta escoltar carga dudosa (paga más, puede ser contrabando y bajar la reputación del gremio con la Corona).
- **Puede salir mal**: el carro se destruye, el conductor cobarde huye por un camino peor, la carga era robada.
- **Stream**: la tensión de proteger algo que no pelea; las decisiones del conductor NPC.
- Es la base técnica de la misión de guerra (§7.10).

### 7.4 Recolección
- **Se genera**: una lista de recursos y una zona (o salas de recursos en una mazmorra corta), con enemigos que patrullan.
- **Decide el Jefe**: el pago por unidad y si los recursos van a la Corona o al almacén del gremio (`economia.md` §7.4).
- **Puede salir mal**: un depredador (bestia con nombre) en la zona; la cantidad no alcanza a tiempo.
- **Fatiga**: +10 (liviana). Se puede hacer cansado (no agotado).
- **Stream**: poco por sí sola; mejor como misión de relleno entre mazmorras o para quien empieza un oficio.

### 7.5 Entrega
- **Se genera**: un paquete, un destino (otro gremio del reino en el tablero) y un tiempo de viaje (temporizador, sin mundo 3D). Con 20 % de probabilidad, un evento en el camino: emboscada corta (una sala de combate) o un desconocido que pide el paquete.
- **Decide el Jefe**: si acepta paquetes sellados sin saber qué llevan.
- **Puede salir mal**: el paquete se pierde en la emboscada; el paquete era ilegal y la Corona multa.
- **Fatiga**: +5. Se puede hacer agotado: es lo que hace el jugador mientras se recupera.
- **Stream**: "¿abrimos el paquete?" (abrirlo cancela la paga pero puede tener algo).

### 7.6 Rescate (nuevo)
- **Se genera**: un aventurero (NPC o jugador) cayó en una mazmorra. Su equipo quedó en la sala donde murió (propuesta compatible con "se pierde lo que se llevaba": queda allí unos días de juego; si nadie lo recupera, se pierde). El contrato lo paga el dueño o el seguro del gremio.
- **Decide el Jefe**: si el seguro del gremio cubre el rescate y cuánto cobra.
- **Puede salir mal**: la mazmorra se fortaleció desde la muerte; el equipo ya no está (otro lo encontró: ¿se devuelve o se queda?).
- **Stream**: recuperar la espada del compañero caído; alimenta el muro de caídos y la clase oculta Velador.

### 7.7 Infiltración
- **Se genera**: una mazmorra de tipo Guarida o Fortín con patrullas, conos de visión, alarmas (cuernos, campanas) y un objetivo (documento, rehén, objeto). Estado de alarma con 3 niveles: tranquila, alerta (refuerzos), alarma (el objetivo se destruye o se traslada en 60 s).
- **Decide el Jefe**: a quién manda (grupos chicos y sigilosos cobran más), si la misión es "sin muertes" (paga ×1,5).
- **Puede salir mal**: la alarma suena y la misión pasa a ser un combate abierto con menos paga; el rehén muere.
- **Stream**: tensión de sigilo, el error de un compañero que hace sonar la alarma. Abre la clase oculta Sombra.

### 7.8 Económicas
Encargos del mundo del comercio, publicados por la Corona o por mercaderes.

| Variante | Qué se genera | Ejemplo |
|---|---|---|
| **Suministro** | Producto, cantidad, plazo, precio | "La guarnición pide 30 pociones de vida menor en 2 días" |
| **Compra lejana** | Producto, gremio de otro reino, precio de compra y de venta | "Traer 10 sedas del gremio vecino" |
| **Tasación encargada** | Lote de items de la Corona para tasar | "Tasar 15 armas confiscadas" |
| **Subasta** | El gremio organiza una subasta para la Corona y cobra comisión | "Subastar el botín del desborde" |

- **Decide el Jefe**: aceptar (compromete al gremio), a qué artesanos del pueblo reparte el trabajo y a qué precio.
- **Puede salir mal**: no se llega al plazo (multa y reputación con la Corona), un artesano no entrega, los precios cambian.
- **Stream**: la "carrera de la forja" con todo el pueblo trabajando contra reloj. Es contenido de stream para los jugadores de oficio, que si no casi no tienen.

### 7.9 Misión de ascenso
Reglas decididas: mazmorra de su tier con dificultad cercana al siguiente, grupo de al menos 2, ajustada a los participantes. Propuesta de detalles:
- **Se genera**: mazmorra del tier con dificultad efectiva **1,45** (por encima del máximo normal de 1,3), 25 % de especies del tier siguiente, **siempre con jefe**.
- **Ajuste a los participantes**: el presupuesto de amenaza se escala por número: 2 → ×0,6; 3 → ×0,8; 4 → ×1. Los compañeros de tier más alto **bajan al tier de la misión** (clases.md §6.5) y reciben un **bono de mentor** (dinero o título). Los aventureros NPC pueden completar el mínimo de 2.
- **Decide el Jefe**: aprobar el grupo; si presta un NPC del gremio como acompañante.
- **Paga**: un contrato normal del tier, para que acompañar valga la pena.
- **Puede salir mal**: fracaso; se reintenta tras 1 h de juego y pagando la tasa de reintento (`economia.md` §6.3).
- **Stream**: el examen del personaje, con ceremonia en el gremio al volver (placa nueva en el cristal).

### 7.10 Misiones opuestas de guerra entre reinos
Reglas decididas: un grupo recibe "escoltar la carga" y otro del reino enemigo "asaltar la carga"; si no hay rival humano, el otro lado lo cubren NPC.
- **Se genera**: una ruta como la de escolta (§7.3), con un carro de suministros y 3 tramos; los puntos de emboscada posibles son públicos para ambos lados. Tiempo límite 12 min.
- **Emparejamiento**: dos grupos del mismo tier de reinos en guerra. Si en 3 min no aparece rival, el lado faltante lo juegan **bandidos o soldados NPC** con el moveset del jugador (`enemigos.md`, Bandido), del mismo tier.
- **Gana la escolta**: el carro llega. **Gana el asalto**: destruye el carro o roba la carga y la lleva a su punto de extracción.
- **Decide el Jefe**: qué grupo manda; si el gremio invierte en refuerzos NPC (pagados de su caja).
- **Muerte en guerra**: propuesta, **sin pérdida de equipo** (solo durabilidad). El PvP es acordado; perder el equipo por otro jugador se siente como un robo.
- **Puede salir mal**: grupos desparejos; un lado se desconecta (el NPC toma su lugar).
- **Stream**: lo mejor del juego para stream: dos comunidades, dos streamers, un carro. El parte narrado cuenta el enfrentamiento desde los dos lados.

---

## 8. La mazmorra que se fortalece y el desborde

### 8.1 Lore
Las mazmorras nacen donde se junta el **miasma**, la sombra que el Rey Demonio extiende sobre el continente. El núcleo de cada mazmorra lo absorbe y lo convierte en monstruos. Un núcleo sellado a tiempo se apaga; uno que nadie toca crece hasta que la mazmorra ya no cabe en sí misma y sus monstruos salen a buscar más. Por eso la Corona paga a los gremios: cada contrato es un núcleo menos.

### 8.2 Madurez
Cada mazmorra tiene una madurez que sube con los días de juego desde que apareció.

| Etapa | Días (provisional) | Efecto en la mazmorra | Urgencia del contrato |
|---|---|---|---|
| **Latente** | 0-3 | Normal | ×1 |
| **Agitada** | 4-7 | +1 rasgo a una especie; +0,05 de dificultad | ×1,15 |
| **Hostil** | 8-11 | Aparece jefe si no había; +0,10 de dificultad; los monstruos patrullan fuera de la entrada | ×1,35 |
| **Crítica** | 12-14 | Aviso de la Corona en el gremio; los aventureros NPC se niegan a ir solos | ×1,6 |
| **Desborde** | 15 | La horda sale hacia el pueblo | — |

- La temporada del Rey Demonio acelera la madurez (por ejemplo, −1 día por etapa al final de la temporada): el mundo se pone más peligroso a medida que crece su poder.
- Una mazmorra que se deja madurar paga más: el Jefe puede **apostar** a dejarla crecer para cobrar más, con el riesgo del desborde. Es un dilema de verdad.

### 8.3 El desborde
- **Qué sale**: oleadas de las especies de la mazmorra, con sus modificadores, desde el borde del territorio hacia el gremio. La última oleada trae al jefe (o uno generado si no había).
- **Quién defiende**: todos los presentes (decidido): jugadores en el gremio y el pueblo, aventureros NPC, personal. Los grupos en otras mazmorras pueden volver (abandonando).
- **Duración**: 10-15 min, 4-5 oleadas.
- **Si se defiende**: la Corona paga un premio (fuente de dinero puntual, `economia.md` §7.1) y el gremio gana rango; el núcleo queda sellado.
- **Si falla**: edificios dañados (costo de reparación: sumidero), parcelas con daños, pérdida de rango del gremio, multa de la Corona.
- **Stream**: el evento grande del poblado. El streamer avisa al chat; los viewers con `!invocar` pueden mandar su NPC a defender.

### 8.4 Para el modo Jefe en solitario
El desborde ya es jugable sin combate en primera persona: es una resolución simulada con los NPC presentes contra la fuerza de la horda, con un parte narrado. Encaja con la fase 1.

---

## 9. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | ¿Limpiar = sellar el núcleo, y el núcleo es lo que madura? | **Sí.** Une el lore, el objetivo de la misión y el desborde en una sola pieza. |
| 2 | ¿El informe del explorador tiene error y el precio se calcula con la dificultad **estimada**? | **Sí.** Si el precio usara la dificultad real, delataría lo que el gremio tiene que estimar (ver observaciones). |
| 3 | Grafo de espina con ramas opcionales; el puzle nunca bloquea la espina | **Sí.** Ningún grupo queda atascado por un puzle. |
| 4 | Duración por suma de salas, ajustando la cantidad de salas de combate | **Sí.** Garantiza los 10-15 min. |
| 5 | Misión de ascenso con dificultad efectiva 1,45, siempre con jefe, escalada por participantes (×0,6 / ×0,8 / ×1) | **Aceptar para probar.** |
| 6 | Misión de rescate de equipo de caídos | **Sí.** Da contenido al castigo por muerte y al seguro sin suavizarlo del todo. |
| 7 | Muerte en misiones de guerra sin pérdida de equipo | **Sí.** El PvP es acordado; perder equipo ante otro jugador frustra. |
| 8 | Madurez en días con apuesta del Jefe (dejar crecer para cobrar más) | **Sí.** Dilema real para el Jefe, lo que pide DECISIONES.md. |
| 9 | Biomas iniciales | **Cueva de goteo y Campamento goblin** primero (slime y goblin, como la cola de código). |

### Observaciones
- **Contradicción a resolver**: DISENO.md dice que la Corona fija el precio según la dificultad y que el gremio *estima* la dificultad con posibilidad de error. Si el precio dependiera de la dificultad real, cualquiera la deduciría del precio y la estimación no tendría sentido. La propuesta (precio según la dificultad que estimó el explorador, con error) lo resuelve sin cambiar lo decidido, pero hay que confirmarlo.
- **Paso de los días**: la madurez y el desborde dependen de días de juego, que todavía no existen (cola de código n.º 5). Hasta entonces se puede medir en contratos publicados o en horas de juego del Jefe.
- **Zonas abiertas**: caza, escolta, recolección y guerra necesitan zonas abiertas del territorio con caminos. El territorio ya es procedural, pero hace falta generar caminos y puntos de emboscada. Es lógica, no arte.
- **Infiltración**: requiere conos de visión y estados de alarma en la IA enemiga. Es el tipo más caro de programar; dejar para después de escolta y caza (lo que dice DISENO.md).
- **Rescate y castigo por muerte**: depende de la decisión pendiente sobre la muerte. Si se decide que el equipo se pierde al instante, el rescate pasa a ser "recuperar la placa" para el muro de caídos, sin equipo.
- **Costo de arte**: 12-14 prefabs por bioma con kit modular. Diez biomas para F y E es mucho; empezar con dos y medir cuánto se repiten las salas antes de sumar.
- **Ajuste de la misión de ascenso a 2 personas**: ×0,6 del presupuesto con dos jugadores puede ser más difícil por cabeza que con cuatro (menos roles). Medir con el tester automático.

---

## 10. Director de mazmorra y núcleo que se lleva al gremio (dictado del autor, 2026-11-18)

### Lo que pidió
- Un director ('game master') que arma la mazmorra para el grupo que aceptó el contrato: mira quiénes van, el terreno y la misión, y coloca enemigos, trampas, obstáculos con solución o minijuego, agujeros para saltar o que son trampa, situaciones que hagan pensar, lugares seguros (comer, descansar, investigar) y un jefe con su pericia. Mazmorra profunda.
- El núcleo es un artefacto que forma la mazmorra e invoca a sus guardianes; absorbe el maná de alrededor y alimenta al Heraldo. Tras matar al jefe se accede a él, se lo lleva al gremio y el gremio lo entrega a la Corona a cambio de Prestigio y una compensación modesta (cerca de la mitad de los sueldos de los aventureros).

### Cómo se hace (propuesta de la sesión)
Es un director por reglas, no un modelo de lenguaje: corre en las reglas puras, con semilla, y se puede probar.
1. **Lee**: clases, niveles y cantidad del grupo; rango y dificultad del contrato; bioma.
2. **Traza una curva de tensión**: subidas (combate, trampa, obstáculo) y respiros (sala segura, cofre), con el pico en el jefe.
3. **Llena cada tramo** con un presupuesto de amenaza y eligiendo qué pone según el grupo: sin nadie que ataque de lejos, menos arqueros en altura; con un grupo frágil, un respiro antes del jefe.
4. **Más adelante, en vivo**: mide cómo va el grupo (vida perdida, tiempo, caídos) y ajusta lo que todavía no vieron, como el director de Alien: Isolation o el de Left 4 Dead.

### Recorte para la pre-beta
- Etapa 1: director que arma la espina con curva de tensión y presupuesto; salas de combate, sala segura, cofre, jefe y núcleo que se levanta y se lleva al gremio.
- Etapa 2: un obstáculo (agujero para saltar) y una trampa simple.
- Fuera de la pre-beta: minijuegos, puzles, ramas, sala secreta, ajuste en vivo, madurez y desborde.

### Cofres (dicho por el autor, 2026-11-18)
- Que salga un cofre no tiene que ser muy probable, y lo normal es que traiga poco: algo de dinero o recursos comunes. Un item tiene que ser rarísimo; si no, toda salida termina dando items.
- Números de arranque elegidos por la sesión: 15 % de cofre tras una sala de combate, máximo 2 por mazmorra; dentro del cofre 60 % solo monedas, 37 % de 1 a 3 unidades de un recurso común, 3 % un arma de la rareza más baja.
- **Rareza del cofre según el rango de la misión** (dicho por el autor, 2026-11-18): todo cofre puede ser de cualquier rareza, hasta mítico, pero la probabilidad depende del rango. En rango F un cofre mítico es casi imposible (del orden de 0,00001); sube con el rango hasta 1 o 2 % en las misiones de rango A o S. Un item mítico tiene que ser rarísimo en todo el servidor. Tabla propuesta por la sesión, a confirmar:

| Rango | Común | Poco común | Raro | Épico | Legendario | Mítico |
|---|---|---|---|---|---|---|
| F | 90 % | 9 % | 0,9 % | 0,09 % | 0,009 % | 0,001 % |
| E | 82 % | 15 % | 2,5 % | 0,45 % | 0,045 % | 0,005 % |
| D | 72 % | 21 % | 5,5 % | 1,3 % | 0,18 % | 0,02 % |
| C | 60 % | 27 % | 9,5 % | 3 % | 0,45 % | 0,05 % |
| B | 48 % | 30 % | 15 % | 5,6 % | 1,2 % | 0,2 % |
| A | 36 % | 31 % | 20 % | 9 % | 3 % | 1 % |
| S | 25 % | 30 % | 24 % | 13 % | 6 % | 2 % |

La rareza del cofre decide qué tan bueno es lo que trae (más monedas, recursos menos comunes, y recién en los cofres altos un item de esa rareza); la probabilidad de que haya cofre sigue siendo baja.

### El director tiene humor: azar con criterio (dicho por el autor, 2026-11-18)
- La curva de tensión que siempre empieza con un calentamiento está bien en rangos bajos, pero se vuelve predecible y aburrida. A veces la primera sala tiene que ser brutal y dejar al grupo jugando mal el resto.
- El director decide al azar pero con criterio: a veces castiga más, a veces ayuda más, y a veces es despiadado todo el tiempo y obliga a gastar recursos, sobre todo si ve que el grupo viene muy bien preparado (mochila llena).
- Cuanto más difícil resulta la mazmorra, más recompensa: más cofres.
- Los enemigos sueltan botín propio: un lobo deja cuero, y así cada especie.

Propuesta de la sesión para construirlo:
- **Humor del director**, sorteado por mazmorra con la semilla: Benévolo, Justo, Duro, Despiadado. En rangos bajos casi siempre Justo o Benévolo; los humores duros pesan más con el rango y con lo preparado que venga el grupo.
- **Forma de la tensión**, sorteada según el humor: creciente (la de hoy), emboscada (pico en la primera sala y después afloja), oleadas (sube y baja), sin respiro (alta siempre), calma engañosa (baja hasta un golpe fuerte cerca del final).
- **Ayudas y castigos**: el humor decide cuántos lugares seguros hay, si alguno falta, y si aparece una sala extra de refuerzos.
- **Recompensa atada al castigo**: la probabilidad de cofre y su rareza suben con la amenaza total que el director puso, así una mazmorra despiadada paga más.
- **Botín por especie**: cada enemigo tiene una tabla corta de recursos con probabilidad (lobo: cuero y colmillo; goblin: chatarra, monedas; slime: gelatina).

### Qué puede salir en un cofre: una lista con probabilidades (dicho por el autor, 2026-11-18)
- Cualquier item del juego puede salir en un cofre; cada uno con su probabilidad según la rareza del cofre. Ejemplo: una poción de vida menor (item común) sale en cofres comunes mucho más seguido que una espada poco común.
- Hace falta una lista de items con su probabilidad; se arma a medida que existan los items.
- **No salen** recursos triviales que se juntan sin esfuerzo (madera, piedra): sería burlarse del jugador.
- **Sí salen** recursos útiles y más difíciles de conseguir: cuero, minerales y parecidos.
- Propuesta de la sesión: una tabla de datos con una fila por item (rareza mínima del cofre, peso) y una marca de 'recurso trivial' que lo excluye. Hoy no existen consumibles ni inventario del Jefe: por ahora la tabla tiene monedas, recursos no triviales y armas.

### La fogata la lleva el grupo (dicho por el autor, 2026-11-19)
- La fogata que hoy aparece en la sala segura es solo para probar durante la alfa.
- Más adelante es un item: se fabrica en la ciudad o se compra, se lleva en la mochila y el grupo la arma donde decida que es seguro. Elegir dónde y cuándo descansar pasa a ser decisión del grupo, no del director.
- Consecuencia para el director: deja de colocar fogatas; a lo sumo deja lugares que se prestan para acampar. Si el grupo viene sin fogata, no hay descanso.

### Descansar: sentarse, fogata y emboscadas (dicho por el autor, 2026-11-19)
- **Sentarse** (sin nada): acción básica en cualquier lugar. Recupera vida, vigor y maná al ritmo básico; lleva unos minutos.
- **Con fogata**: se recuperan más rápido. Si además hay comida, más todavía, y da beneficios y bonos.
- **Abusar tiene precio**: están sentados dentro de una mazmorra. Si se quedan demasiado, el director les manda enemigos. Con fogata también pueden ser emboscados.
- Para el director: es su primer ajuste en vivo. Lleva la cuenta de cuánto tiempo lleva descansando el grupo y, pasado un margen, sube la probabilidad de emboscada (más rápido según su humor).

## 11. La mazmorra como lugar: cueva procedural (dictado del autor, 2026-11-19)

### Lo que pidió
- La mazmorra no es sala tras sala en un piso repetido: es un lugar continuo generado por código. La primera es una **cueva**: boca de entrada con la luz atrás, oscuridad, goteo, ruidos, biomas naturales adentro, pasillos estrechos y largos, pequeños ríos, lugares donde descansar, salas de combate y de botín.
- **Perseguir y huir**: si salís de la zona de combate, los enemigos te persiguen. Para escapar hay que retroceder y correr; para eso existe correr.
- **Bifurcaciones tipo roguelike**: a veces hay que elegir entre dos caminos. Puede que el otro se cierre y se pierda, o que se pueda volver a explorarlo; el grupo decide si separarse. Vale para cualquier mazmorra, no solo la cueva.
- En una cueva puede haber goblins: son monstruos. El **campamento goblin** pasa a ser otra mazmorra, al aire libre, en un bosque denso que obliga a avanzar.
- Más adelante: mazmorra construida, de piedra. La cueva es la primera procedural.
- Investigar referencias: mapas de cuevas de Calabozos y Dragones y cuevas reales.

### Lo que salió de la investigación (resumen de la sesión)
- **Conectividad garantizada**: armar primero el grafo de cámaras y pasillos y después darle forma orgánica con autómata celular; verificar con relleno por inundación que todo se alcanza.
- **Bifurcaciones verdaderas**: un desvío que vuelve al mismo lugar no es una decisión. Sirven los lazos reales (dos caminos distintos que se reencuentran más adelante) y las cámaras laterales; mezclar espacios chicos y grandes, y no abusar de los cuellos de botella.
- **Formas de cuevas reales**: pasaje en cañón (alto y angosto, cavado por un arroyo), tubo (redondo), pasaje bajo y ancho entre capas de roca, cámara de derrumbe (grande, con bloques caídos), pasaje con arroyo, pozas. La altura (desniveles) suma mucho; queda para después.

### Orden de construcción
1. Mapa de la cueva en reglas puras, con imagen de previsualización.
2. Cueva caminable: geometría, límites, enemigos por cámara que persiguen.
3. Oscuridad, antorcha, río, goteo y sonidos.

### No se descarta nada: todo se suma (dicho por el autor, 2026-11-19)
- Una variante que sale mal (la espiral con pasillos de 100 metros) no se borra: se vuelve más rara y se le agregan cosas. Un pasillo larguísimo y vacío puede pasar a veces, y sirve para momentos de terror; lo que no puede ser es la norma (700 metros de caminar derecho antes del jefe).
- La meta: tantas formas, biomas y combinaciones que nunca se juegue dos veces la misma mazmorra. Todo lo que se construya se agrega al generador.
- Para rellenar más adelante: trampas, suelo que se cae, saltos, cables trampa, acertijos y puzles.

### Salas secretas y élites (dicho por el autor, 2026-11-19)
- **Sala secreta**: se abre con algo que casi no llama la atención, por ejemplo una roca que sobresale; al apretarla, moverla o golpearla la pared se abre o caen piedras. Cada bioma tiene su propia forma de esconderla. Adentro hay algo asegurado, o algo custodiado por un élite.
- **Élites**: un escalón nuevo entre el esbirro común y el jefe. Hoy solo hay esbirros y jefes. Un élite es molesto pero no tan fuerte como un jefe: por ejemplo un acorazado, o uno que se mueve muchísimo más que los esbirros.
- Propuesta de la sesión: la sala secreta es una cámara sellada por una celda de roca que el generador marca como puerta secreta, con una pista visible cerca; adentro, un cofre que tira su rareza con ventaja o un élite con botín asegurado. El élite se arma con lo que ya existe (rasgos Acorazado y Ágil) más vida, y su pericia un escalón por encima de los esbirros de la mazmorra.
