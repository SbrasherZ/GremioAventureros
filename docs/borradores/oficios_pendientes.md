# Oficios: lo decidido y lo que falta programar

Pedido del autor (2026-11-27): programar las funciones de cada oficio, servicio y trabajo secundario **más adelante, en otro chat**. Este es el punto de partida; el detalle de cada fila está en `DECISIONES.md` y en `DISENO.md` (apartado Oficios). Los números y recetas viejos de `oficios.md` son borrador.

## Reglas decididas
- Todos los personajes tienen todos los oficios.
- El **Jefe** tiene principales (con libro) y secundarios, pero **no servicios** (2026-11-27).
- **Principales**: empiezan en nivel 0; se desbloquean con el libro de principiante («Para desbloquear profesión conseguir el Libro de X Principiante»).
- **Secundarios**: nivel 1 desde el principio; cada uno sube su propio nivel.
- **Libros**: baratos; el gremio los pide a la Corona (precio en plata) y los vende al doble a jugadores y NPC.
- **Pan** (2026-11-27): sin pan infinito en recepción; lo hacen los cocineros (trigo de misiones o comprado) y lo venden mano a mano o en su tienda de comida en una parcela.
- **Vitrina** (2026-11-27): una sola, permanente, con pestañas; «Recursos» (todos) y «Libros de trabajo» infinitas por ahora: el gremio paga a la Corona la mitad del precio en cada venta. Es el Mostrador de Tienda, permanente y sin empleado; reemplaza la vitrina construible (lo que tenía vuelve al almacén y se devuelve el costo); ahí se vende también lo del almacén. Armas Raras o mejores: tasadas, y la tasación descubre sus efectos mágicos.
- **Agua** (2026-11-27): del pozo de la plaza, con cantimploras de la vitrina (llena = 50 de sed); la recepción no vende agua.
- **Fogatas** (2026-11-27): área de campamentos y plaza central. Algunos NPC compran libros.
- **IA de NPC** (2026-11-27): comer y beber, subir profesión y secundarios, conseguir materiales, ofrecer y buscar vendedor. Arranque: 2 panes y cantimplora llena; dos NPC cocineros.
- **Servicios**: libro y además permiso del Jefe, que lo da, lo alquila o lo quita cuando quiere.
- El **tendero** no es profesión (el empleado NPC de la tienda del gremio sigue).
- Un oficio no da poder de combate (a lo sumo una pasiva chica y con tope).

## Principales
| Oficio | Hace | Hoy en el código |
|---|---|---|
| Herrero | Funde, forja, repara, recicla | Fundición de menas; los NPC herreros forjan con recetas |
| Curtidor | Cuero, mochilas, armadura de cuero | Receta NPC de mochila grande |
| Sastre | Tela: fibra → telar → mesa de sastre | Nada |
| Cocinero | Comida; pan en una fogata desde nivel 1 | Nada; el pan se compra en recepción |
| Carpintero (nombre provisional) | Madera: arcos, bastones, muebles | Nada para el jugador |
| Alquimista | Pociones, antídotos, tintes | Recetas NPC de poción y antídoto |
| Constructor | Obras | Obreros NPC por etapas |
| Joyero-encantador (documentos anteriores) | Joyas, bordados rúnicos | Nada |

## Secundarios
| Oficio | Junta | Hoy en el código |
|---|---|---|
| Leñador | Madera; talar hace ruido (tanda 4c de encargos) | Puntos de madera en el bosque |
| Minero | Mena y piedra, con pico | Vetas en la cueva |
| Desollador | Cuero y piel de las bestias | Los enemigos sueltan piel |
| Herborista | Plantas para el alquimista | Puntos de hierbas |
| Granjero | Trigo y cultivos (patios o granjas del gremio) | Campos en los mapas, sin trigo |
| Cazador, pescador | Carne, peces | Puntos de pesca |

Cada secundario tiene su propio nivel (`Core/Gathering.cs`, guardado 56).

## Tandas aprobadas (2026-11-27)
1. **Hecha**: un nivel por secundario y migración de partidas.
2. **Hecha**: Mostrador de Tienda con pestañas (libros, recursos, cantimploras) y profesión Cocinero desbloqueable.
3. **Hecha**: vender lo del almacén y tasación obligatoria; sin vitrina construible.
4. **Hecha**: pozo de la plaza, cantimploras y fogatas.
5. **Hecha**: Cocinero (pan, venta mano a mano, tienda de comida) y sin pan infinito.

Cada tanda trae su parte de la IA de los NPC.

## Relevo para las tandas 4 y 5 (2026-11-27, chat «oficios»; commits a129fa8, 4bf3e34, 3ebeb77)
Plan aprobado por el autor; encadenar sin esperar «sigue» (`TURNOS.md`, turno `oficios`).

- **Tanda 4**: el pozo de la plaza llena las cantimploras vacías; beber da 50 de sed (de 100) y deja la cantimplora vacía; fogatas en el área de campamentos y en la plaza central; la recepción deja de vender agua. IA de NPC: con sed, beber o ir a llenar al pozo; comprar cantimplora en el Mostrador si no tiene.
- **Tanda 5**: profesión Cocinero hace pan en una fogata (1 trigo, unos 6 s, 10 de experiencia, misma curva 1 a 100); precio de referencia del pan 30 c; venta mano a mano (ofrecer y buscar) o en tienda de comida en parcela propia; cada reencarnado llega con 2 panes y 1 cantimplora llena; 2 NPC cocineros desde el principio; recién entonces sacar el pan infinito. IA de NPC: comer (buscar cocinero; si tiene el libro, comprar trigo y cocinar), elegir misiones que den el material que necesita, fabricar para subir su profesión, comprar en el Mostrador y vender (tienda propia u ofrecer). Un NPC tiene una sola profesión principal; el jugador, las que quiera.
- **Programar**: encargo en `docs/encargos/` (modelo: `110_oficios_almacen_y_tasacion.txt`) con Neon según `PROCESO_COORDINADOR.md`; el encargo prohíbe correr comandos de consola. Guardado actual: 59. Cupo de Gemini a las 16:00 UTC del 27: semanal 21 %, de 5 horas 7 % (se repone 17:36 UTC).

## Servicios
| Servicio | Cómo gana | Cupo por jugadores activos | Qué pide construir |
|---|---|---|---|
| Tabernero | Vendiendo | 1 cada 25 | Taberna propia, atención a jugadores, rol |
| Tasador | Pone su precio de tasar | 1 cada 25 | Tasación con error según nivel |
| Recepcionista | Sueldo del gremio cada 10 minutos | 1 cada 25, solo 2 activos a la vez | Atender cola y tablón como jugador (hoy hay NPC por niveles) |
| Guardia del Pueblo | Sueldo del gremio cada 10 minutos vigilando | Sin fijar | Vigilar, arrestar, **prisión** chica colocable en la zona del gremio |

**Guardia**, junto con lo ya decidido: vigila de cerca a quien tiene karma alto y a visitantes sin disfraz; **arresta, no ataca**; el arrestado paga multa o cumple una condena corta; carteles de «se busca» desde Bandido (karma del 2026-11-21).

Ideas de la sesión para más servicios, **sin aprobar**: posadero (descanso y fatiga), mensajero o carretero, médico del pueblo (heridos graves), subastador, bardo, maestro de habilidades.

## Falta decidir
1. Precio de los libros (la sesión sugiere: el gremio paga 2 de plata y vende a 4).
2. Cupo con menos de 25 jugadores activos (sugerencia: al menos 1) y cupo de guardias.
3. Montos de los sueldos y si los 10 minutos son reales y solo en actividad (conectado y vigilando, para que no se cobre quieto).
4. Cuánto dura una condena y qué hace el preso.
5. Trigo en las granjas y «revisar» puertas en los encargos (propuesta sin aprobar).

## Ojo
Taberna, recepcionista jugador, guardias contra jugadores y cupos necesitan el modo en línea. En un jugador se pueden hacer antes: libros, niveles por oficio, recolección, fabricar y la versión NPC de los servicios.

## Pedido nuevo sin construir (2026-11-27): compras y ventas en la fila
El Jefe recibe en la fila, además de misiones y encargos, pedidos de compra y de venta, con Aceptar o Rechazar. Enfoque propuesto, esperando su sí: «Tobias quiere comprar 3 fardos de trigo por 18 c» y «Kaede quiere venderte 5 de madera por 20 c»; con recepcionista contratada los atiende ella.
