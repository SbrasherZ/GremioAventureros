# NPC vivos, tanda 1: misión con criterio (borrador)

**Estado, 2026-12-27**: construida. El autor aprobó los pesos y las frases («Si»). Lo que cambió al construir está en `DECISIONES.md`. Abajo queda la propuesta original.

## Qué se va a ver
1. El NPC llega al tablón y lo lee de 3 a 6 s. Si duda entre dos, tarda más.
2. Elige con criterio y dice por qué en un globo.
3. En el mostrador, la nota del Jefe muestra el mismo motivo.
4. Recuerda los lugares: donde casi muere, no vuelve fácil; el Orgulloso busca la revancha.

## Pesos propuestos
Cada misión suma puntos. Se sortea entre todas, con mucha ventaja para las mejores (temperatura 10).

| Qué mira | Puntos | Cambia según |
|---|---|---|
| Paga por persona, contra la mejor del tablón | 0 a 25 | Sin dinero ×1,5; Codicioso ×1,6 |
| Probabilidad de éxito | 0 a 25 | Cobarde ×2; Temerario ×0,4 |
| Vence hoy y nadie la tomó | +10 | Leal +20 |
| Es mazmorra | +10 | Temerario +18; Solitario 0; Cobarde −10 |
| Es nocturna | +3 | Temerario +6; Cobarde −15 |
| Ahí le fue bien | +12 | |
| Ahí fracasó | −20 | Orgulloso y Rencoroso +25 (revancha) |
| Ahí casi muere | −30 | Orgulloso y Rencoroso +25 |
| Se lo contaron otros | la mitad de lo mismo | |

- **Motivo que dice**: el factor que más separó la elegida del promedio de las otras. Nunca uno inventado.
- **Siguen mandando antes**: materiales para la casa, trigo del cocinero, ascenso, heridas, rango y el límite de riesgo para ir solo.
- **Se conserva** la preferencia fija de Temerario (sobre su rango) y Orgulloso (nunca debajo).

## Prueba de los pesos
Sorteo aparte de 20 000 elecciones por caso, sobre un tablón nocturno de rango F **inventado**, con probabilidades supuestas. No es el juego: sirve para ver si algo se desbalancea.

| Misión | Todos los rasgos | Cobarde | Temerario | Sin dinero |
|---|---|---|---|---|
| Encargo barato | 4 % | 9 % | 2 % | 3 % |
| Barato que vence hoy | 13 % | 26 % | 5 % | 7 % |
| Encargo medio | 7 % | 15 % | 3 % | 6 % |
| Encargo caro | 15 % | 23 % | 7 % | 20 % |
| Recolectar | 8 % | 19 % | 3 % | 7 % |
| Cacería nocturna | 8 % | 2 % | 6 % | 8 % |
| Mazmorras comunes (2) | 20 % | 4 % | 28 % | 20 % |
| Mazmorra nocturna | 24 % | 1 % | 47 % | 30 % |

- La primera versión fallaba: la mazmorra nocturna se llevaba el 32 % y, con el Temerario, el 83 %. Ya está corregido arriba.
- Quien casi muere en una mazmorra la elige el 1 % de las veces, contra 11 % antes. El Orgulloso que perdió ahí, el 61 %.
- Que en 6 elecciones nadie tome una nocturna baja a cerca del 10 %. No llega a cero, así que la prueba larga igual hay que corregirla (ver la auditoría).

## Lo que hay que arreglar primero: los lugares
Hoy la cueva se sortea **al volver**, y el recuerdo guarda el nombre del contrato («Limpiar mazmorra de rango F»). Nadie puede temerle a la Cueva de Goteo.

- El lugar pasa a salir de los datos del contrato (`Mission.DungeonSeed` sobre `PlacesFor`), igual antes y después. No cambia el guardado.
- Lo usan el tablón, el botín, el parte y el recuerdo.
- Cuidado: la Luna de Sangre cambia paga y dificultad, y con eso el sorteo. Fijar el lugar antes de aplicarla.
- Los recuerdos viejos conservan el nombre del contrato y se olvidan solos.

## 15 frases de muestra (de unas 80)

| Motivo | Quién | Frase |
|---|---|---|
| Paga | Cualquiera | «{paga}. Con eso como toda la semana.» |
| Paga | Codicioso | «{paga}. Ya me cae bien el cliente.» |
| Sin dinero | Cualquiera | «Me quedan {monedas}. Hoy no elijo yo, elige el hambre.» |
| Sin dinero | Orgulloso | «No es por el dinero. Es... bueno, sí.» |
| Segura | Cualquiera | «Esta la hago y vuelvo entero.» (con género) |
| Segura | Cobarde | «¿Dice “praderas”? Praderas está bien. Praderas es seguro.» |
| Vence hoy | Cualquiera | «Vence hoy y nadie la toma. Alguien tiene que ir.» |
| Vence hoy | Leal | «El gremio no va a quedar mal por esta.» |
| Mazmorra | Temerario | «¿Riesgo alto? Esa. La de riesgo alto.» |
| Nocturna | Agorero | «De noche pagan más. Por algo será.» |
| Le fue bien ahí | Cualquiera | «{lugar} otra vez. Ya sé dónde piso.» |
| Revancha | Orgulloso | «{lugar} y yo tenemos un asunto pendiente.» |
| Evita un lugar | Cualquiera | «{lugar} no. Todavía sueño con {lugar}.» |
| Se lo contaron | Cualquiera | «{otro} dice que en {lugar} no se vuelve. Hoy le creo.» |
| Duda | Perezoso | «Entre estas dos... la que tenga menos escaleras.» |

- Reparto de las 80: 4 para cualquiera por motivo, y el resto para los rasgos que más pesan en cada uno.
- «Evita un lugar» se dice solo si el miedo cambió la elección de verdad.
- La misma frase no se repite hasta que salgan las otras de su grupo.

En la nota del Jefe, en corto: «Motivo: le quedan 28 de cobre», «Motivo: quiere revancha en la Cueva de Goteo».

## Plan de código
Rutas desde `Juego/Assets/`.

| Paso | Archivos | Prueba |
|---|---|---|
| 1. Lugar fijo del contrato | `Core/Narrative.cs`, `Core/Guild.cs` (recuerdos), sorteo del botín | EditMode: mismo lugar al publicar, volver y recargar; con Luna de Sangre también |
| 2. Puntaje y motivo | `Core/MissionChoice.cs` (nuevo), `Core/Guild.Story.cs` (`Choose`) | EditMode con semilla: cada factor mueve la elección para donde debe; el motivo coincide; las pruebas actuales de `StoryTests` siguen en verde |
| 3. Balance | Prueba nueva | 30 días simulados: todo tipo de misión se toma; nadie queda sin dinero para siempre |
| 4. Frases | `Resources/Narrativa.json`, `Say` | Toda combinación tiene frase; ningún hueco vacío |
| 5. Leer el tablón | `Game/AdventurerNpc.cs`, `Game/GuildBootstrap.cs` | PlayMode: lee de 3 a 6 s; si toman su misión mientras lee, elige otra |
| 6. Nota del Jefe | `Game/GuildBootstrap.Counter.cs` | PlayMode y captura para el autor |

- Los pasos 1 a 4 son reglas y textos: no tocan el edificio.
- Los pasos 5 y 6 comparten archivos con el gremio nuevo: hacerlos cuando ese chat haya hecho commit.
- El motivo vive con el pedido, que no se guarda: la versión de guardado no cambia.
- **NPC de un viewer**: solo sale si el viewer lo pide. Con `!mision` elige con este criterio, dice el motivo y el chat también lo ve.
- Conviene arreglar en la misma tanda el fallo 1 de la auditoría (un grupo se lleva al NPC del viewer): si no, el motivo que dijo deja de ser cierto.
