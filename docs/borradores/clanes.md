# Clanes (borrador, 2026-12-07)

Enfoque aprobado por el autor («Sí, así»); números aprobados el 2026-12-07 («el resto está bien»), con la inscripción en 50 de plata. Referencias: `investigacion/clanes_referencias.md`. Decisiones previas: `DECISIONES.md` 2026-11-24 (escalones sociales, clanes con gremios aliados) y 2026-12-02 (la party fija no tiene nombre; el clan sí).

## Qué es
Un grupo estable de aventureros de un gremio con **nombre, escudo pequeño, rangos, nivel y fama propia** («el clan Colmillos de Ceniza del gremio de Pepito»). La party sigue siendo temporal; un clan reúne de 2 a 4 parties.

## Fundar un clan: pasa por el Jefe
- El fundador (aventurero NPC o espectador con `!clan fundar <nombre>`) va al mostrador con el nombre, el escudo y al menos **4 miembros** (`ClanTuning.FoundingMembers`).
- El Jefe aprueba o rechaza (nombre feo, repetido o insultante) y cobra la **inscripción: 50 de plata** (`RegistrationFee` = 5 000 de cobre), que entra a la caja del gremio. Autor: «que valga más caro, que no sea algo tan rápido de cobrar» (100 de plata), luego «bájalo a 50 de plata mejor». Para comparar: una parcela vale 10 de plata por defecto.
- Rechazar sin motivo baja el ánimo del fundador, como hoy con las parties.
- Los NPC forman clanes solos: una party fija con **5 salidas buenas juntas** (`BondOutings`) pide registrarse; nombre y escudo salen de su semilla.

## Escudo de clan
- Reusa el generador del escudo del gremio (`Core/Crest.cs`), recortado: **forma, figura y dos colores**, sin partición ni imagen propia.
- Se ve en la hombrera o la capa de cada miembro, en el estandarte de su mesa y en la ficha del inventario (pestaña Clan).
- Si se parece demasiado al del gremio o al de otro clan, se avisa (mismo par figura y color).

## Rangos (fijos en el prototipo)
| Rango | Puede |
|---|---|
| Líder (1) | todo; pasar el liderazgo; disolver |
| Oficial (hasta 2, +1 por nivel) | invitar, echar reclutas y miembros, activar la bendición, sacar del cofre |
| Miembro | salir en misiones de clan, depositar en el cofre |
| Recluta | como miembro, sin cofre; pasa a miembro tras 3 salidas con el clan |

## Nivel del clan
Sube con **puntos de clan**: cada salida con 2 o más miembros juntos da los puntos de la misión partidos según el rango; las misiones de clan dan el doble.

| Nivel | Plazas | Desbloquea |
|---|---|---|
| 1 | 8 | nombre, escudo, pestaña Clan |
| 2 | 12 | estandarte y **mesa propia en el gremio** (los miembros se juntan ahí) |
| 3 | 16 | **bendición** activa, cofre del clan |
| 4 | 16 | segunda bendición a la vez, misiones de clan |
| 5 | 16 | escudo en la capa y la ropa; puede aliarse con clanes de gremios aliados (cuando haya red) |

Plazas: 8 → 12 → 16, sigue la decisión del 2026-12-02 (3 o 4 parties); aprobado el 2026-12-07.

## Bendiciones (como las de FFXIV)
Duran 1 día de juego, se compran con puntos de clan, una sola a la vez (dos desde nivel 4). Ejemplos: +5 % de botín en cuevas, +5 % de experiencia en mazmorras, −10 % de cansancio al volver, +1 de moral en duelos. Solo para miembros.

## Misiones de clan
Desde nivel 4, el tablón ofrece a veces un contrato **solo para un clan** (más largo, con jefe), que el Jefe del gremio asigna. Paga más fama al clan y al gremio.

## Fama y rivalidad
- La fama del clan sube con misiones y baja con muertes y fracasos; aparece en rumores y globos («¿Viste a los Colmillos? Volvieron de la cripta sin un rasguño»).
- **Sin red**: dos clanes del mismo gremio pueden picarse; el pique se resuelve con un **duelo en la arena** entre sus campeones (ya existe el duelo). Quien gana suma fama.
- **Con red (después)**: guerras declaradas contra cualquier clan de cualquier reino, alianzas y miembros de gremios aliados, como ya está decidido.

## Para el Jefe
- Ventaja: los miembros de un clan se quejan menos y se van menos del gremio (lealtad).
- Riesgo: un clan grande y descontento puede irse entero a otro gremio (cuando haya red) o pedir mejor comisión.
- Oficina: lista de clanes con nivel, fama, miembros y bendición activa.

## Base del clan
Pedido del autor (2026-12-07): o una puerta a una zona aparte, mucho más chica, que es la casa del clan, o 4 parcelas juntas en la ciudad para una base enorme con edificios de 2, 3 o 4 pisos según el nivel; el problema de la segunda es que si la ciudad se llena no queda lugar.

**Decidido (2026-12-07)**: la base va **dentro de la ciudad, en 4 parcelas juntas** (autor: «Adentro, 4 parcelas»), **en cualquier lado**, sin parcelas reservadas: el clan elige dónde al pedirla (autor: «que se puedan poner en cualquier lado, no reserves parcelas para clan»). Se usa el juntado de parcelas que ya existe (`TownTuning.MaxMergedPlots` = 4). No se agranda el mapa (muralla a 251 m); alcanza: 289 a 302 parcelas contra 200 usadas con 100 habitantes.

**Tercer cartel, «Base de clan»**: hoy el Jefe pinta cada parcela de casa (cartel verde claro) o de tienda (azul); se suma el uso **Base de clan** (cartel violeta, autor 2026-12-07), que ocupa 4 parcelas juntas. Cuando un clan pide base en el mostrador, el Jefe pasa esas 4 parcelas a Base de clan en el mapa de Parcelas y la vende. **Precio: la mitad de lo que valdrían las 4 parcelas sumadas** (`ClanBaseDiscount` = 0,5), porque la inscripción ya es cara (autor: «al menos la mitad»).

Crece por nivel, para que sea una base y no una mansión: nivel 3 casa de 2 pisos con cerco; nivel 4 de 3 pisos con patio de entrenamiento; nivel 5 de 4 pisos o torre, con estandarte en lo alto. Antes (nivel 2) el clan tiene su mesa en el gremio. Si con red sube el tope de gente, queda la opción de terrenos fuera de la muralla.

## Abierto
1. Si el jugador en modo aventurero puede fundar un clan o entrar en uno.
