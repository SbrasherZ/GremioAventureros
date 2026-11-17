> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Los nombres propios son propuestas; los números, provisionales.

# El mundo: biblia breve

Se apoya en DISENO.md (Ambientación, Rey Demonio, Continente y reinos, Gobierno, Rangos, Linaje, Nombres, Desbordes) y en los borradores `mazmorras_y_misiones.md` §8 (miasma, núcleos, madurez), `clases_ocultas.md` (peregrino, juramento, muro de caídos), `economia.md` (Corona, templo, moneda) y `investigacion/clases.md` §6.8 (el cristal revela el alma). Pensado para usarse: cada sección termina en algo que el juego puede convertir en misión, evento o texto.

Contenido:
1. El tono
2. El continente
3. Los cuatro reinos
4. La Corona y los gremios
5. El Rey Demonio
6. La invocación
7. Mazmorras y núcleos
8. Rangos, placas y el Registro
9. Moneda
10. El templo
11. Temporadas
12. Ganchos para misiones y eventos
13. Glosario
14. Decisiones para el autor y observaciones

---

## 1. El tono

**Aventura ligera con humor, que se toma en serio sus propias reglas.** El mundo es peligroso y la gente muere (hay un muro de caídos), pero los personajes son gente común de nuestro mundo metida en un mundo de fantasía, y eso da risa sola.

| Sí | No |
|---|---|
| El humor sale de los personajes: el invocado que ya "leyó esto en una novela", el recepcionista harto de que le pidan "la clase más rota", el goblin cobarde que vuelve con sus primos | Chistes que rompen el mundo: guiños directos al jugador, referencias a obras concretas, memes de internet escritos en el texto |
| Los nativos encuentran raros a los invocados (hablan de "subir de nivel" en voz alta, miran al aire cuando abren su ventana de estado) | Que nadie en el mundo se tome nada en serio |
| Momentos serios cortos y sin melodrama: una vela en el muro, un estandarte caído | Tragedia larga, gore, crueldad gratuita |
| El Rey Demonio da miedo de lejos y es un poco ridículo de cerca (sus heraldos tienen nombres pomposos y egos frágiles) | Un villano que solo es un chiste: si no amenaza, las temporadas no importan |

Regla práctica para quien escriba textos: **una línea graciosa por cada tres informativas**, y nunca en un aviso que el jugador necesita entender (precio, peligro, regla).

---

## 2. El continente

**Nombre propuesto: Ervalia.** Alternativas: *Tierra de los Cuatro Sellos* (nombre formal, el de los tratados) o *Aldemera*.

Forma: un continente con un hueco en el medio. Los cuatro reinos lo rodean como los gajos de una fruta alrededor de una herida: **la Cicatriz**, un erial de roca negra y niebla donde está el Rey Demonio. Nadie vive allí. Cada reino tiene una **Linde** (su frontera con la Cicatriz); de las Lindes salen las mazmorras más peligrosas.

```
                 MARHOLD  (montañas, minas)
                    /\  /\  /\
          TAEL     |  CICATRIZ  |     LIGA DE ONDAR
   (bosque, ciénaga)  (erial)      (costa, islas, puertos)
                    \   ~~~~   /
                 CORVENNA (llanuras, ríos, trigo)
```

- El mapa es un tablero de datos (decidido): cada gremio es un punto dentro de un reino; la Cicatriz es una zona del tablero que crece o se achica por temporada (§11).
- Los biomas del territorio de cada gremio salen de su reino (tabla en §3): así un gremio de Marhold tiene montaña y minas, y uno de Selvarda, bosque y ciénaga.

---

## 3. Los cuatro reinos

Cada gremio pertenece a uno. Dan identidad al gremio (estilo de muebles, ver `construcciones.md` §7; biomas; recursos baratos) y motivos para las guerras de temporada.

| | **Corvenna** | **Marhold** | **Liga de Ondar** | **Selvarda** |
|---|---|---|---|---|
| Alternativas de nombre | Valcorona, Aldemar | Ferrania, Durnhal | Costas Libres, Mareterra | Selvarda, Hojaverde |
| Paisaje | Llanuras, ríos, colinas suaves | Montañas, valles fríos, minas | Costa, islas, acantilados | Bosque antiguo, ciénagas, niebla |
| Capital | **Arcaluz** | **Yunquehondo** | **Puertoalba** | **Velacoro** |
| Gobierno | Monarquía antigua y burocrática | Monarquía militar (el rey es el primer soldado) | Liga de ciudades; el "rey" es el Almirante elegido cada siete años | Monarquía consagrada: la reina es también suma custodia del templo |
| Carácter | Ordenado, orgulloso de su historia, papeles para todo | Duro, práctico, honor de palabra | Mercantil, desenvuelto, todo tiene precio | Reservado, devoto, desconfía de lo que se compra |
| Recursos fuertes | Trigo, caballos, cuero, sal de río | Hierro, piedra, carbón, plata | Sal, especias, seda, pescado, barcos | Madera, hierbas, ámbar, cera, venenos |
| Le falta | Metal | Comida | Madera de calidad, tierra | Metal y sal |
| Biomas de sus gremios | Llanura, bosque ralo, colinas | Montaña, cañón, bosque de pinos | Costa, islas, manglar | Bosque, ciénaga, cuevas de raíz |
| Fama de sus gremios | Los más reglamentados; buenos contratos, poca libertad | Reserva del ejército: el rey los llama a la guerra primero | Impuestos bajos, mercado grande, contratos de escolta marítima | Los mejores sanadores y alquimistas; miran mal a los Brujos |
| Tradición con los invocados | Firmó la primera Concordia; tiene el círculo más antiguo | Los quiere como soldados | Los ve como clientes | Los trata como peregrinos: "el alma que viene de lejos trae algo" |
| Estilo (muebles, estandartes) | Roble claro, tornos finos, tela roja y crema | Pino oscuro y piedra, herrajes de hierro, macizo | Madera de barco, latón, cuerda, azul y blanco | Abedul y ramas vivas, ámbar, verde y ocre, sin metal a la vista |

### 3.1 Rivalidades y motivos de guerra
Las guerras son eventos de temporada (decidido). Cada par de reinos tiene un motivo fijo, que el desarrollador activa:

| Par | Motivo | Cómo se juega (misiones opuestas) |
|---|---|---|
| Corvenna × Marhold | **El trigo por el hierro.** Marhold come de Corvenna y Corvenna se arma con Marhold; los dos suben precios a la vez cada pocos años | Escoltar o asaltar caravanas de grano y de lingotes por el Paso de Hierro |
| Corvenna × Ondar | **El peaje del río.** Corvenna cobra por bajar el río hasta el mar; Ondar dice que el agua no es de nadie | Escolta de barcazas, sabotaje de esclusas |
| Marhold × Selvarda | **La tala y las minas.** Marhold abre minas en las faldas del bosque sagrado; Selvarda quema los andamios | Proteger o destruir campamentos mineros; infiltración |
| Ondar × Selvarda | **El ámbar y los venenos.** Ondar compra barato y vende caro lo que Selvarda cosecha; Selvarda acusa contrabando | Misiones de contrabando y de aduana |
| Todos × todos | **La tierra limpia.** Cuando un desborde grande se defiende o el Rey Demonio retrocede, la Cicatriz se achica y queda **tierra limpia** junto a dos Lindes. La reclaman los dos reinos vecinos | El evento final de cada temporada abre una guerra por la franja liberada (§11) |

**Las alianzas cambian**, pero la Concordia (§4) prohíbe dos cosas en todas las guerras: atacar un círculo de invocación y matar a un invocado fuera de un enfrentamiento acordado. Es la justificación de mundo para "PvP acordado, nunca libre" (decidido).

---

## 4. La Corona y los gremios

**La Corona** es el nombre genérico del gobierno de cada reino frente a los gremios (la de Ondar es un Almirantazgo, pero todos le dicen Corona). Para el juego es una sola interfaz: paga contratos, compra recursos, presta, cobra diezmos (`economia.md`).

### 4.1 La Concordia
**La Concordia de los Cuatro Sellos** (alternativas: *Carta de los Gremios*, *Pacto del Círculo*): el tratado que firmaron los cuatro reinos cuando empezaron las invocaciones. Dice:
1. Los círculos de invocación solo pueden estar en un gremio con carta de la Corona. Ningún noble ni templo puede tener uno propio.
2. Los invocados son libres: no pertenecen a ningún reino; se unen a un gremio, y el gremio a un reino.
3. Los rangos F a S son comunes a los cuatro reinos (el Registro, §8).
4. Las monedas de los cuatro reinos valen lo mismo (§9).
5. Ningún reino ataca un círculo ni a un invocado fuera de un enfrentamiento acordado.

Cada cláusula es una regla del juego con su motivo dentro del mundo. Romperlas es material de eventos (§12).

### 4.2 Qué es un gremio para la Corona
- Una **concesión**: el rey designa al Jefe como autoridad del poblado (decidido) a cambio de que el gremio selle núcleos y entregue los recursos.
- El gremio recibe la **Carta de gremio** con un rango (F a S, decidido) que la Corona sube o baja según su historial.
- La Corona manda **exploradores** (el **Cuerpo de Vigías**; alternativa: *Tasadores de Campo*) a tasar cada mazmorra antes de publicar el contrato (`mazmorras_y_misiones.md` §6). Los vigías se equivocan a veces y son un personaje recurrente: el vigía que siempre exagera, el que nunca vuelve a tiempo.
- La Corona presta dinero con interés (decidido). Lore: el préstamo sale del **Tesoro de la Linde**, un fondo que cada reino guarda para la defensa contra la Cicatriz; por eso lo cobra retenido de los contratos.
- El **mensajero del rey** (decidido) llega al gremio con pedidos especiales. Es el único NPC de la Corona que el jugador ve con frecuencia; conviene darle cara y nombre por reino.

---

## 5. El Rey Demonio

### 5.1 Qué es
En el mundo nadie lo llamaba así. Los nativos le dicen **el Hondo**. "Rey Demonio" es como lo llamaron los primeros invocados, y el nombre se pegó tanto que hoy hasta los edictos de la Corona lo usan (el humor del género, dicho por el mundo).

**El Hondo es el Primer Núcleo**: la primera mazmorra del mundo, que nadie selló, en el centro de la Cicatriz. Creció durante siglos hasta tener voluntad. No tiene cuerpo: sueña uno. Cada temporada **se da forma** a través de un **Heraldo**, un avatar con nombre propio generado (piezas traducibles, como los jefes de `enemigos.md` §7.1: *Morvane el Siete Veces Coronado*, *Ulthra la que Nunca Parpadea*).

### 5.2 Qué quiere
Que todo el mundo sea mazmorra. Cada núcleo es una semilla suya; el miasma es su respiración (`mazmorras_y_misiones.md` §8.1). No odia a nadie: crece, como el moho. Los Heraldos sí tienen ego, hablan de más y escriben proclamas (texto de evento con humor: "Tiemblen, mortales. También los de la costa").

### 5.3 Por qué hacen falta Héroes de nivel 100
- El miasma **se pega a las almas de este mundo**. Un nativo puede pelear y subir, pero cerca de un núcleo grande el miasma lo enferma; por eso los nativos rara vez pasan de rango B (es el **techo de los nativos**, y es lo que explica por qué el personal y los mercaderes son nativos y los aventureros casi siempre invocados).
- A los invocados el miasma **no se les pega**: su alma está anclada a otro mundo por el hilo (§6.3). Cuanto más alto el nivel, más fuerte el ancla.
- Solo con el ancla completa (nivel 100, título de **Héroe**) se puede entrar al **Corazón** del Primer Núcleo, donde está el Heraldo de la temporada, sin quedar absorbido. Es la regla de mundo detrás de "cada temporada culmina en un enfrentamiento que requiere Héroes" (decidido).

### 5.4 Cómo crece su amenaza
Un número del servidor, el **Pulso** (0 a 100), sube durante la temporada y baja con los núcleos sellados de todos los gremios del servidor. Efectos por tramos (provisional):

| Pulso | Efecto en todos los gremios |
|---|---|
| 0-24 | Normal |
| 25-49 | La madurez de las mazmorras avanza un 25 % más rápido |
| 50-74 | Aparecen mazmorras con especies de un tier más (5 %); los desbordes traen una oleada extra |
| 75-100 | Proclamas del Heraldo en todos los tablones; desbordes simultáneos en las Lindes; contratos de urgencia ×1,6 |

Que el Pulso dependa de los núcleos sellados en todo el servidor hace que cada contrato que cumple un viewer en el gremio de su streamer **cuente para algo global** (contenido de stream: "nuestro gremio selló 40 núcleos esta semana; el Pulso bajó 3").

---

## 6. La invocación

### 6.1 El círculo
Cada gremio con carta tiene un **círculo de invocación** en el suelo (punto de aparición, decidido). Es un anillo de piedra grabado alrededor de un **cristal de núcleo sellado** (§7.3). Al activarse, el círculo **tira de un alma del otro lado**: de nuestro mundo.

- **A quién llama**: a alguien que, en ese momento, está "a medio camino": dormido, aburrido, mirando por la ventana del tren, a punto de apagar la computadora. No muere nadie; nadie sabe bien qué pasa con su vida de allá (y los invocados discuten teorías en la taberna: es un tema de rol, no un misterio que el juego resuelva).
- **Cómo llega**: con su cuerpo, algo mejorado ("el círculo te arma con lo que trae el alma"), con ropa de viaje que el gremio le presta y sin nada en los bolsillos.
- **Por qué los gremios lo hacen**: por la Concordia (§4.1), cada invocado que el círculo trae queda libre, pero se registra primero en ese gremio. Es la base de la licencia de Aventurero y de los `!invocar` de los viewers: **un viewer que invoca su NPC es, dentro del mundo, un alma que el círculo de su streamer trajo**.

### 6.2 El cristal que revela la clase
Al salir del círculo, el recién llegado pone la mano en el **cristal de tasación** del mostrador (el mismo que tasa items, `economia.md` §4.2). El cristal **no asigna** una clase: **revela la afinidad del alma** (`investigacion/clases.md` §6.8) entre las ocho bases, y el invocado elige la que siente propia (decidido: el jugador elige). Por eso la clase no se cambia: "el cristal dijo que eras Brujo, y eso es lo que eres". Las vías son caminos de esa alma; las ocultas, caminos que solo se abren a quien vivió ciertas cosas (`clases_ocultas.md`).

Escena canónica, que el juego repite con cada invocado y queda bien en stream: el cristal brilla con el color de la clase, la recepcionista lee el resultado en voz alta, y si el invocado tiene un rasgo raro (`rasgos_y_partes.md`), el cristal "hace algo raro" (titila, chispea) y la recepcionista finge que es normal.

### 6.3 El hilo y el linaje
- La primera vez que un alma cruza, el círculo le ata un **hilo**: un vínculo invisible entre esa alma y el otro lado. El hilo tiene nombre, y el círculo lo graba como **apellido** (el apellido del linaje, decidido).
- Si el mismo jugador vuelve a ser invocado, el círculo tira **del mismo hilo** y trae a otra persona de su casa: un **pariente de alma**. Por eso todos los personajes de un linaje comparten apellido, casa, banco y reputación (decidido): para el mundo son una familia.
- **Solo uno despierto a la vez**: el hilo sostiene una sola alma despierta. Los demás **sueñan** en la casa o la carpa del linaje, y ese sueño es el **descanso acumulado** (decidido). Explica a la vez "un personaje conectado a la vez" (`investigacion/clases.md` §6.7) y el bono por descanso.
- El **bono del linaje** (experiencia extra hasta alcanzar al más alto de la casa): el hilo ya conoce el camino.
- El **nombre de aventurero** es el que el invocado da en el mostrador; el **nombre de origen** es el que el cristal lee en el hilo, y solo lo ve quien él quiera (decidido). Hay invocados que no dicen su apellido por vergüenza, por estrategia o por rol.

### 6.4 La ventana de estado
El círculo regala a cada invocado la **Ventana**: ver su nivel, su clase y sus habilidades como un panel en el aire. Los nativos no la tienen ni la ven; para ellos, el invocado se queda mirando la nada y murmurando números. Es la justificación de la interfaz "dentro del mundo" (DISENO.md) y fuente de chistes de NPC ("¿otra vez hablando con tu ventanita?").

---

## 7. Mazmorras y núcleos

Retoma y completa `mazmorras_y_misiones.md` §8.

### 7.1 Qué es una mazmorra
Donde se junta miasma, la tierra **se pliega hacia adentro**: aparecen cuevas, sótanos y ruinas que antes no estaban, o lugares que ya existían se llenan de pasillos nuevos. En el fondo, siempre, un **núcleo**: una piedra que late. El núcleo convierte el miasma en monstruos y en botín (las armas y los cofres son "lo que la mazmorra se tragó y devolvió cambiado": por eso un arma encontrada es única y viene con historia).

### 7.2 Madurez y desborde
Igual que en `mazmorras_y_misiones.md` §8.2 (Latente, Agitada, Hostil, Crítica, Desborde). Dentro del mundo: un núcleo que nadie toca **se llena** y, cuando ya no cabe, sus monstruos salen a buscar más tierra. Los gremios existen para que eso no pase.

### 7.3 Núcleos sellados: el cristal
Un núcleo sellado **se apaga y se vuelve cristal claro**. Ese cristal es lo más valioso que produce un gremio y es la pieza que une todo:
- Se usa para **cristales de tasación** (mostrador), **círculos de invocación** y las **placas de rango S** (§8).
- La Corona compra todos los cristales de núcleo (no se comercian entre jugadores: la Concordia lo prohíbe). Para el juego es un **recurso de misión** que el gremio entrega obligatoriamente, sin cambiar lo decidido.
- Gancho: un cristal que **no se apagó del todo** (late débil) aparece a veces; abre una misión (§12).

### 7.4 Por qué las mazmorras son distintas en cada gremio
El miasma toma la forma del lugar: en Marhold, minas abandonadas y cañones; en Selvarda, raíces huecas y ciénagas; en Ondar, grutas marinas y barcos hundidos; en Corvenna, bodegas, molinos y catacumbas. Es la razón de mundo para los biomas por territorio (`mazmorras_y_misiones.md` §5).

---

## 8. Rangos, placas y el Registro

### 8.1 Desde adentro del mundo
El rango es **lo que el Registro certifica que un aventurero puede enfrentar sin que la Corona tenga que mandar a otro a buscarlo**. Es práctico, no un título noble: un rango F es "alguien a quien se le puede pedir que limpie una bodega".

**El Registro de Placas** (alternativa: *la Escala*): una oficina común a los cuatro reinos, creada por la Concordia, que lleva la lista de rangos. Cada gremio tiene un libro del Registro detrás del mostrador; cuando alguien asciende, la recepcionista lo anota y el cristal graba la placa nueva.

### 8.2 Placas por rango
| Rango | Placa | Niveles (decidido) | Cómo lo ve la gente |
|---|---|---|---|
| F | **Fresno** (madera con el sello quemado) | 1-15 | "Novato. Que no se meta en el bosque de noche." |
| E | **Hierro** | 16-30 | Aventurero de verdad; ya no se ríen de él en la taberna |
| D | **Bronce** | 31-45 | Ha elegido su vía (decidido); los mercaderes lo contratan de escolta |
| C | **Plata** | 46-60 | Profesional respetado; el techo de la mayoría |
| B | **Oro** | 61-75 | Especialista; los niños saben su nombre en el poblado |
| A | **Lunar** (aleación pálida que solo funde Marhold) | 76-90 | Leyenda del reino; el rey lo conoce |
| S | **Cristal de núcleo** | 91-100 | Uno de los pocos que pueden acercarse al Corazón. A los 100, **Héroe** |

Las placas cambian de material por código (es un item más: semilla + material), lo que sirve también para la **placa compartible** (`interfaz.md` §4).

### 8.3 La misión de ascenso dentro del mundo
El **examen del Registro**: una mazmorra elegida por la Corona, más difícil que las de su rango (decidido). La ceremonia al volver es el momento de stream: la recepcionista anuncia el ascenso en voz alta, el cristal graba la placa nueva, la taberna invita una ronda (si el Jefe pagó la mejora, ver `construcciones.md`).

### 8.4 El rango del gremio
**La Carta** del gremio también va de F a S (decidido). Dentro del mundo, la Corona confía más a un gremio de carta alta: contratos mejores, más tierra, préstamos mayores, más peso en la guerra (decidido). Una carta baja es el chiste de los gremios vecinos ("¿todavía con carta F? ¿Y el tablón de quién es, de la panadería?").

---

## 9. Moneda

Decidido: cobre, plata, oro (100 c = 1 p; 100 p = 1 o).

- La Concordia unificó el valor: **cada reino acuña sus monedas con su propia cara, pero valen lo mismo**. Es un detalle visual barato (el ícono de la moneda cambia según el reino del gremio) que hace sentir el mundo.
- **Nombres**: recomiendo que la interfaz diga siempre **oro, plata y cobre** (claro, traducible, sin aprender nada). Los nombres de ambiente, solo en diálogos y textos de rol:

| Opción | Oro | Plata | Cobre |
|---|---|---|---|
| A (recomendada) | **sol** | **luna** | **cobre** ("tres cobres el pan") |
| B | corona (choca con "la Corona") | real | chavo |
| C | sello | medio sello | cuarto |

- Dentro del mundo, el oro casi no se ve en los poblados F: un aventurero F que paga con oro es sospechoso (gancho para rasgos: el Codicioso que lo muestra).

---

## 10. El templo

**El Templo de las Siete Lámparas** (alternativas: *la Fe de la Balanza*, *el Fuego Partido*).

### 10.1 La fe
- El mundo lo sostienen **siete lámparas** encendidas por una diosa que nadie nombra ("la que encendió"). Cada lámpara es una virtud del cuerpo y del alma, y **coinciden con las siete estadísticas** (decidido): Fuerza, Destreza, Inteligencia, Sabiduría, Constitución, Carisma y Suerte. El templo las llama Brazo, Pie, Ojo, Oído, Raíz, Voz y Estrella (nombres de rito; la interfaz usa los de juego).
- El miasma es "la oscuridad que se come la llama". Por eso el templo apoya a los gremios y bendice los círculos.
- La luz del Sanador y del Paladín es, para los fieles, una chispa de las lámparas. La oscuridad del Brujo es "llama vuelta hacia adentro": el templo la tolera, Selvarda la mira mal (§3).
- Clero: los **custodios** (de la llama). Un custodio tiene un altar en cada poblado; los templos grandes están en las capitales.

### 10.2 Servicios que el juego ya necesita
| Servicio | Dentro del mundo | Regla y precio |
|---|---|---|
| **Reasignar estadísticas** | **Trasladar la llama**: el custodio pasa la llama de una lámpara a otra en el cuerpo del invocado | Decidido que se paga; precio en `economia.md` §6.4 |
| **Quitar una Marca** (de las bestias con nombre) | **Lavar la Marca** en el agua del templo | `economia.md` §6.5 |
| **Cambio de rama** (vía) | **Reorientar el camino** del alma | `economia.md` §6.5 (pendiente si la vía se cambia, DECISIONES) |
| **Juramento al reino** (Abanderado) | Jurar ante la lámpara del reino | `clases_ocultas.md` §3.2 |
| **Agua bendita** (cura Maldición) | Agua de la pila | `oficios.md` §7 |
| **Velas del muro de caídos** | El custodio bendice las velas que se ponen en el muro del gremio | `rasgos_y_partes.md` §7 |

El templo como **edificio del poblado** (no del gremio) es la versión barata; un altar dentro del gremio es una construcción de rango alto (`construcciones.md`).

---

## 11. Temporadas

Una temporada = un Heraldo del Rey Demonio. Propuesta de estructura (duración provisional: unas 10-12 semanas reales).

| Fase | Semanas | Qué pasa | Qué cambia en el juego |
|---|---|---|---|
| **El Despertar** | 1-2 | El Heraldo se da forma; su proclama llega a todos los tablones. Un rasgo de temporada: su elemento y su especie favorita | Mazmorras con ese elemento más frecuentes; un jefe con nombre de temporada por reino |
| **La Marea** | 3-7 | El Pulso sube; desbordes más frecuentes; los reinos piden ayuda | Mensajeros del rey con misiones especiales; contratos de urgencia; donaciones a la Corona con recompensa de prestigio (`economia.md` §7.3) |
| **La Guerra de las Lindes** | 6-9 | Algún par de reinos se enfrenta (motivo de §3.1) | Misiones opuestas de guerra |
| **El Asedio al Corazón** | 10-11 | Evento final en la Cicatriz | Ver abajo |
| **La Tregua** | 12 | Se reparte la tierra limpia; se anuncian los Héroes de la temporada | Recompensas, títulos, cambio del tablero |

**El Asedio al Corazón con frentes por tier.** Con 300 h para llegar a 100 (decidido), las primeras temporadas casi no tendrán Héroes. Propuesta para que todos participen y el final no dependa de que existan:
- **Frentes**: cada tier tiene su frente (F: limpiar núcleos menores en las Lindes; C: escoltar suministros; A: abrir el camino). Cada frente es una lista de contratos de temporada con una barra común del servidor.
- **El Corazón**: solo Héroes (nivel 100). Si hay Héroes, pelean contra el Heraldo con la ayuda que dejaron los frentes (más frentes completos, Heraldo más débil).
- **Sin Héroes**: los frentes **contienen** al Heraldo pero no lo derrotan; la Cicatriz no crece si los frentes llegaron a su meta, y crece si no. El Heraldo derrotado o contenido decide cómo empieza la temporada siguiente.
- **Lo que queda**: la tierra limpia (o perdida) cambia el tablero; el Heraldo derrotado deja un **trofeo con nombre** de temporada; los títulos "Héroe de la temporada de *Morvane*" son cosméticos y únicos.

---

## 12. Ganchos para misiones y eventos

Ideas concretas, listas para convertirse en plantillas de misión o eventos del desarrollador. Entre paréntesis, el tipo de misión de `mazmorras_y_misiones.md` §7 que reutilizan.

| # | Gancho | Usa |
|---|---|---|
| 1 | **El cristal que late**: un núcleo sellado no se apagó del todo. La Corona paga por llevarlo al templo de la capital antes de que se reactive. ¿Y si se reactiva en el camino? | Escolta + evento |
| 2 | **El vigía perdido**: un explorador de la Corona no volvió de una mazmorra. Su informe está a medias | Rescate + mazmorra |
| 3 | **Invocación doble**: el círculo trajo a dos almas en el mismo hilo. Los dos reclaman el mismo nombre de aventurero | Evento social (sin combate) |
| 4 | **El círculo pirata**: un noble construyó un círculo prohibido (rompe la Concordia). La Corona paga por encontrarlo | Infiltración |
| 5 | **El gremio vecino no contesta**: un gremio NPC del reino dejó de mandar informes; su núcleo más cercano está en Crítica | Desborde ajeno + entrega |
| 6 | **Ronda de la recepcionista**: la recepcionista se toma el día; el Jefe tiene que atender el mostrador en persona | Evento del modo Jefe |
| 7 | **Bestia con nombre de temporada** (`investigacion/clases.md` §5.3): una por reino; quien la caza recibe una Marca | Caza |
| 8 | **La carta del bandido** (`enemigos.md` §8.1) lleva a la guarida de una banda que trabaja para alguien de la Corona | Infiltración en cadena |
| 9 | **El arma con dos historias**: un arma encontrada tiene en su historia el nombre de un aventurero que está vivo y la reclama | Evento de comercio |
| 10 | **Proclama del Heraldo**: el Heraldo desafía por nombre al gremio con más núcleos sellados de la semana | Evento de stream |
| 11 | **Peaje del río** (Corvenna × Ondar): una barcaza retenida en una esclusa; los dos reinos pagan, a bandos opuestos | Misiones opuestas |
| 12 | **Diezmo de cera** (Selvarda): el templo pide velas para el muro de caídos de todos los gremios tras un desborde grande | Económica (suministro) |
| 13 | **El invocado que no quiere pelear**: un NPC invocado se niega a tomar misiones y quiere abrir una panadería. ¿El Jefe le vende una licencia? | Evento del modo Jefe (rasgo Perezoso o Nostálgico) |
| 14 | **Feria de la tierra limpia**: en la Tregua, parcelas nuevas en la franja liberada; el gremio que más aportó tiene prioridad | Evento de temporada |
| 15 | **Torneo de las cuatro placas**: la Corona organiza un torneo por rango entre gremios del reino | Torneo en la arena |

---

## 13. Glosario

| Término | Qué es |
|---|---|
| **Ervalia** | El continente (nombre propuesto) |
| **Cicatriz** | El erial del centro, donde está el Primer Núcleo |
| **Linde** | La franja de cada reino que toca la Cicatriz. Se llama así para no confundirla con la **Marca** de bestia (§10.2) |
| **Corvenna, Marhold, Liga de Ondar, Selvarda** | Los cuatro reinos |
| **Corona** | El gobierno de un reino frente a los gremios |
| **Concordia de los Cuatro Sellos** | El tratado que regula invocación, rangos, moneda y PvP |
| **Cuerpo de Vigías** | Exploradores de la Corona que tasan mazmorras |
| **Tesoro de la Linde** | El fondo de cada reino del que salen los préstamos |
| **Carta de gremio** | La concesión de la Corona, con su rango F a S |
| **Registro de Placas** | Oficina común que certifica los rangos |
| **El Hondo / Rey Demonio** | El Primer Núcleo, con voluntad |
| **Heraldo** | El avatar de temporada del Rey Demonio |
| **Pulso** | La fuerza del Rey Demonio en la temporada (0-100) |
| **Miasma** | La "respiración" del Hondo; forma mazmorras |
| **Núcleo** | La piedra al fondo de cada mazmorra; sellarlo es limpiarla |
| **Cristal de núcleo** | Núcleo sellado; material de círculos, cristales de tasación y placas S |
| **Círculo de invocación** | Donde aparecen los invocados en cada gremio |
| **Hilo** | El vínculo de un alma invocada con su mundo; da el apellido del linaje |
| **Pariente de alma** | Otro personaje del mismo linaje |
| **La Ventana** | La ventana de estado, que solo ven los invocados |
| **Techo de los nativos** | Por qué los nativos casi no pasan de B |
| **Héroe** | Invocado de nivel 100; puede entrar al Corazón |
| **Templo de las Siete Lámparas** | La fe principal; reasigna estadísticas, lava Marcas |
| **Custodio** | Sacerdote del templo |
| **Trasladar la llama** | Reasignar estadísticas |
| **Tierra limpia** | Franja liberada de la Cicatriz; motivo de guerra |
| **Sol, luna, cobre** | Nombres de ambiente del oro, la plata y el cobre |

---

## 14. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | ¿Cuatro reinos alrededor de una Cicatriz central? | **Sí.** Cuatro da pares de rivalidad suficientes sin dividir demasiado a pocos jugadores; la Cicatriz central da un motivo común y un lugar para el final de temporada. Tres reinos es la alternativa si se teme poca gente por reino (ver observaciones). |
| 2 | Nombres de reinos y capitales | **Corvenna (Arcaluz), Marhold (Yunquehondo), Liga de Ondar (Puertoalba), Selvarda (Velacoro)**, con las alternativas de §3. Es gusto: elegir antes de escribir textos. |
| 3 | ¿El Rey Demonio es el Primer Núcleo, que se manifiesta con un Heraldo por temporada? | **Sí.** Une mazmorras, desbordes y temporadas en una sola idea, y da un villano nuevo cada temporada sin cambiar el lore. |
| 4 | ¿Por qué Héroes de nivel 100? El miasma no se pega a los invocados; el ancla del hilo crece con el nivel | **Aceptar.** Explica además por qué los aventureros son invocados y el personal nativo. |
| 5 | Asedio final por frentes de tier, con un desenlace aunque no haya Héroes | **Sí.** Sin esto, las primeras temporadas (sin nadie en 100) no tienen final. |
| 6 | ¿El hilo explica el linaje, el apellido, el descanso y "un personaje despierto a la vez"? | **Sí.** Cuatro reglas ya decididas con una sola razón de mundo. |
| 7 | Moneda: oro/plata/cobre en la interfaz, "sol, luna, cobre" solo en diálogos | **Sí.** Claridad y traducción primero. |
| 8 | Templo de las Siete Lámparas, una por estadística | **Sí.** Da sentido a "reasignar en el templo" y a la luz del Sanador. |
| 9 | Placas F a S: fresno, hierro, bronce, plata, oro, lunar, cristal de núcleo | **Sí.** Fácil de leer y cada material es un color de placa por código. |
| 10 | Nombre de la frontera con la Cicatriz | **Linde** ("la Linde de Marhold"). "Marca" queda reservada a la marca de bestia, que ya usan otros documentos. Alternativa: *Borde*. |

### Observaciones
- **Pocos jugadores por reino**: con cuatro reinos, un juego con pocos streamers puede tener un reino vacío. Las misiones opuestas ya se cubren con NPC (decidido), pero el tablero de guerra se verá vacío. Mitigación: al principio, asignar gremios nuevos al reino con menos gremios, o lanzar con tres (eliminar Selvarda o Ondar) y sumar el cuarto como evento de temporada.
- **El techo de los nativos** limita a los NPC nativos, no a los NPC de viewers ni a los aventureros NPC del gremio, que son invocados. Si el código genera NPC "nativos" que suben a S, contradice el lore; basta con decir que todo aventurero es invocado.
- **El Pulso global** mezcla todos los gremios del servidor. En la fase 1 (Jefe en solitario, sin red) no existe; se puede simular por gremio.
- **Cristales de núcleo que solo compra la Corona**: suma un recurso de misión obligatorio. Es coherente con DISENO.md (los recursos van al gremio y a la Corona), pero el precio debe estar en la tabla de recursos de `enemigos.md` §8 (propuesta: 1 p en F, ×2,5 por tier).
- **Teorías sobre la vida de allá**: dejarlo sin resolver es a propósito (evita un tema pesado y da rol). Si algún día se quiere una "vuelta a casa" como final de temporada, este lore lo permite pero no lo exige.
- **Costo**: casi todo es texto y datos. Lo visual nuevo es poco y barato: caras de moneda por reino, materiales de placa, colores de estandarte por reino, la niebla de la Cicatriz en el tablero.
