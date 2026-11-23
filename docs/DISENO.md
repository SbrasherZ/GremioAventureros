# Gremio de Aventureros — Documento de diseño

Nombre provisional. Este documento es la fuente de verdad: toda sesión de trabajo lo lee antes de empezar.
Las decisiones y sus motivos están en [DECISIONES.md](DECISIONES.md).
Las líneas que empiezan con *En el prototipo:* describen lo que ya está construido; el resto es diseño.

## Idea en una frase
Simulador en primera persona de un gremio de aventureros estilo isekai: un jugador (el **Jefe**, pensado para streamers) construye y gestiona el gremio; otros jugadores (los **Aventureros**, pensados para sus viewers) entran a ese gremio, toman misiones, suben de rango, consiguen equipo y comercian.

## Ambientación
Isekai clásico. Los jugadores son personas de nuestro mundo **invocadas** a este continente; cada personaje nuevo aparece en el círculo de invocación de un gremio. El gremio debe verse y funcionar como el de un anime isekai:
- mostrador de recepción con recepcionistas, y tablón de misiones con encargos en papel;
- cristal de tasación que mide al recién llegado y le asigna rango; placa de aventurero por rango;
- taberna dentro del gremio donde los grupos se reúnen antes de partir;
- ventana de estado del personaje (nivel, clase, habilidades) como interfaz dentro del mundo.

El continente, los reinos, la Corona, el Rey Demonio, la invocación y el templo están en [MUNDO.md](MUNDO.md).

*En el prototipo:* la sala del gremio y 18 tipos de mueble se generan por código a partir de la semilla (piedra, entramado de madera, techo a dos aguas, círculo de invocación con runas, chimenea), y cada gremio tiene su propio estilo de maderas, piedra, tintes y techo. El modo construcción ofrece 15 piezas (4 con efecto y 11 decorativas) con variantes y giro.

## Roles
| Rol | Qué hace |
|---|---|
| **Jefe** | Construye y mejora el gremio (tipo tycoon), publica misiones, contrata personal, también puede salir de aventura. |
| **Personal** (secretarios, recepcionistas, tenderos) | Aventureros contratados por el Jefe. Atienden mostrador y tiendas, estiman el rango de misiones. También pueden salir de aventura. |
| **Aventurero** | Un personaje. Entra a gremios, socializa/rolea, toma misiones, entra a mazmorras, comercia y craftea. |
| **NPC** | Aventureros y recepcionistas automáticos que llenan el gremio cuando no hay jugadores. |

Es un solo juego con dos licencias: la de Jefe desbloquea la gestión.

*En el prototipo:* los aventureros (y el personal) son el modelo VRoid de su sexo con físico, cara, piel, ojos y pelo al azar por semilla; la ropa de su clase va pintada sobre el cuerpo (provisoria hasta las prendas de Blender), con pelo, sombreros, cinturones, hombreras y capas armados por código; placa de rango en el pecho; su arma real en la mano o a la espalda. Caminan por la sala con un cartel con su nombre, dorado si es de un viewer. En gráficos medio y alto el pelo VRoid lleva un anillo de ángel en franja limpia y sombra con el tono del pelo; en bajo, la textura de VRoid tal cual (opción «Brillo del pelo»). La piel también va por nivel (opción «Piel de los personajes»): en medio, sombra rojiza, antorchas que la iluminan y rubor en codos, nudillos, rodillas y mejillas; en alto, además contorno, luz de borde, y poros y pecas de cerca; en bajo, como antes. Una recepcionista NPC atiende las solicitudes cuando el Jefe no está, según la política que él elige (Prudente, Confiada, Solo el Jefe), y cobra 80 de cobre por día.

## Bucle principal
1. El aventurero entra a un gremio (cola si está lleno).
2. Toma una misión en el mostrador, solo o en grupo.
3. El grupo parte a una mazmorra/misión (instancia aparte, libera lugar en el gremio).
4. Vuelve con botín: vende, craftea, comercia, sube de rango.
5. El gremio cobra comisión; el Jefe la invierte en mejorar el edificio (más cupo, tiendas, servicios).

## Sistemas
- **Rangos**: F a S.
- **Estimación del gremio**: el tier de cada mazmorra es público (lo asigna la Corona). Lo que el personal del gremio estima, con posibilidad de error, es su dificultad dentro del tier: baja, media o alta. Acierta más cuanto mejor es el recepcionista y con cristales de tasación.
- **Linaje**: todos los personajes de un jugador pertenecen a una misma casa y comparten vivienda, banco y reputación con el gremio; un personaje nuevo recibe un bono de experiencia hasta alcanzar al más alto de la casa. Cada personaje tiene una sola identidad de clase.
- **Nombres**: cada personaje tiene un **nombre de aventurero** (su alias público: figura en su placa y así lo llaman sus compañeros) y un **nombre de origen** con el apellido del linaje, que es privado y el jugador revela a quien quiera. El apellido es lo que delata que dos personajes son de la misma casa.
- **Curva de niveles**: tope en nivel 100. Los tiers F a A abarcan 15 niveles cada uno (1 a 90) y S va del 91 al 100; quien llega a 100 recibe el título de **Héroe**. Cada enemigo da una experiencia fija. La curva se diseña por horas de juego por tier, cada uno aproximadamente el doble que el anterior (referencia: F 3 h, E 6 h, D 12 h, C 25 h, B 45 h, A 80 h, S 130 h; unas 300 h en total), con un aumento suave nivel a nivel dentro del tier.
- **Rey Demonio**: la amenaza del mundo y el motivo de las invocaciones. Es un objetivo, no una facción jugable: su poder crece con el tiempo, envía hordas (ver Desbordes) y cada temporada culmina en un enfrentamiento que requiere Héroes. Convive con las guerras entre reinos y vive en el mismo tablero compartido. Una facción demoníaca jugable con pueblos propios queda como posible expansión.
- **PvP**: parte esencial del juego, en formas acordadas o con contexto; en zonas abiertas hay ataque libre pero cuesta **karma** (2026-11-20, ver `MUNDO.md`):
  - **Duelos amistosos** entre dos jugadores que aceptan.
  - **Torneos** en la arena del poblado, organizados por el gremio.
  - **Guerra entre reinos**: enfrentamientos y misiones opuestas, donde un grupo recibe "escoltar la carga" y otro del reino enemigo recibe "asaltar la carga". Si no hay rival humano, el otro lado lo cubren NPC.
  - **Contratos PvP y mazmorras gigantes** (2026-11-20, solo multijugador): en guerra, la escolta de una caravana abre en un gremio enemigo al azar la solicitud de asaltarla (si no hay rival, NPC o bandidos); las mazmorras enormes con varias entradas juntan a grupos de reinos distintos, que se disputan el tesoro y el núcleo antes del jefe. También se puede pelear en zonas de recolección y caminos, con karma por atacar sin motivo.
- **Niveles y ascenso**: el personaje empieza en nivel 1 de su clase y el rango ya no sube solo por experiencia. Al llegar al nivel requerido se desbloquea la **misión de ascenso**: una mazmorra de su tier con dificultad cercana a la del tier siguiente. Se hace en grupo de al menos 2, y la mazmorra se ajusta a quienes participan. Superarla asciende al siguiente tier. El poder de combate (equipo y habilidades) es un número informativo, no una llave.
- **Dificultad y precio de cada mazmorra**: antes de publicar un contrato, la Corona envía un explorador que tasa la mazmorra: le asigna el tier y el precio. Dos mazmorras del mismo tier no son iguales; cada una tiene su propia dificultad dentro del tier, y las más peligrosas pagan más.
- **Acceso por rango**: un aventurero puede participar en misiones de su rango, un rango por debajo o un rango por encima. Por debajo es más seguro y paga menos; por encima es más arriesgado y paga más.
- **Grupos**: las mazmorras se hacen en grupo de hasta 4. La probabilidad de éxito depende del poder sumado del grupo (rango y arma de cada miembro) frente a la dificultad de la mazmorra, que está pensada para un grupo: ir solo o sin armas es muy arriesgado. La parte de los aventureros del contrato se reparte en partes iguales, así que un grupo chico cobra más por cabeza pero arriesga más.
- **Muerte**: se pierde parte del equipo (propuesta: lo que se llevaba en esa misión). El gremio puede vender seguros. Con **karma** alto también se puede soltar lo equipado (2026-11-21, ver `MUNDO.md`).
- **Nombres y presentarse** (2026-11-21): el nombre de otro jugador no se ve hasta estrecharse la mano. Uno se presenta hablando (voz o chat, puede mentir), y el otro abre su mini perfil y anota el nombre que quiera; esa nota es lo que ve sobre su cabeza. Aun con conocidos, la capucha sola obliga a acercarse bastante para ver el nombre, el cubrecara (un accesorio) solo a acercarse mucho, y las dos cosas juntas lo ocultan siempre. No cambia el karma ni los carteles de «se busca» (cara y apodo de la Corona).
- **Tipos de misión**: caza/limpieza de mazmorra y escolta primero; después infiltración y económicas.
- **Contenido procedural**: mazmorras, misiones e items se generan a partir de una semilla.
  - **Items por partes**: cada tipo se arma con piezas (espada = pomo, mango, filo y adorno: runas o joyas) y un material (hierro, acero…). La combinación de piezas, material y efectos hace muy improbable que dos armas encontradas sean iguales.
  - **Rareza**: Común, Poco común, Raro, Épico, Legendario, Mítico. A mayor rareza, más efectos y mejores probabilidades: bonos pasivos, habilidad pasiva y habilidad activa.
  - **Forja y planos**: los herreros fabrican a partir de planos que se encuentran en mazmorras. Un plano fija las piezas y el tipo de efectos, así que lo forjado con el mismo plano se parece y solo varían los valores.
  - **Modelo 3D generado en el juego**: la forma del arma se construye por código a partir de la semilla (largo, ancho y curva del filo, forma de la guarda, pomo, color del material, runas luminosas). No hay un modelo prefabricado por item. Las armaduras, que deben ajustarse al cuerpo animado, usan piezas base modeladas a mano con variación de proporción, color y material.
  - **Valor y tasación**: el item no muestra su precio. El valor real se calcula por rareza, material y efectos, pero solo lo revela un **Tasador** con la habilidad Tasación, que da un valor aproximado (más preciso a mayor nivel) y cobra por el servicio. El comercio es por trueque, venta directa o subasta.
  - *En el prototipo:* 15 familias de armas con modelo 3D por código (espada, katana, estoque, daga, hacha, maza y martillo, lanza y alabarda, arco, ballesta, bastón, varita, foco oscuro, símbolo sagrado, escudo, guanteletes). Cada clase solo recibe y equipa las de sus familias. Armaduras: los Caballeros hombres llevan el kit pesado de Blender con faja y faldón de tela simulada (Cloth) y color al azar por semilla, y un casco borgoñota abierto que mete el pelo adentro (lo que cuelga por debajo del borde sigue a la vista); solo aspecto, sin defensa ni rareza todavía.
  - **Guardado**: un item es su semilla más unos pocos números; el servidor lo regenera, lo que ocupa poco y dificulta falsificarlo.
  - **Mazmorras**: salas prefabricadas unidas al azar según la semilla, con enemigos y botín acordes al rango. *En el prototipo:* cueva continua generada por código; recorrido de unos 350 a 900 m de la boca al jefe con galerías vacías entre salas, pasillos anchos a veces, una caverna gigante (hasta 90 m de ancho y 30 m de techo, con columnas y lago) en una de cada cinco o seis cuevas, y columnas y rocas en las salas que cortan la vista para entrar sin ser visto.
  - **Misiones**: plantillas (caza, escolta, limpieza…) con lugar, enemigo, rango y recompensa generados.
- **Trabajos**: además de aventurero, un personaje puede tener un oficio con habilidades propias que sube con el uso y se cobra a otros jugadores: tasador, herrero, recepcionista, tendero, cocinero. Los oficios son la base de la economía entre jugadores.
- **Poblado** (fase 4): alrededor de cada gremio hay un terreno vacío. Todo personaje empieza con una carpa; después puede comprar una parcela, construir su casa o su tienda y obtener bonos por dormir o cocinar ahí. El poblado es parte de la instancia del gremio, no un mundo compartido, y con el tiempo crece hasta ser una ciudad ligada a su reino.
  - *En el prototipo* (adelantado para los NPC): cada aventurero tiene su carpa con su nombre en un campamento junto a la plaza; los NPC con dinero piden parcela en el mostrador y el Jefe la vende (E), les pide otra (R) o cancela (Q, no vuelven a pedir por 2 días; sin respuesta en 180 s se van y vuelven al día siguiente); los viewers compran con `!parcela`. Decidido y sin construir: obreros del gremio que cobran el 8 % del valor de la parcela por etapa (cimientos, armazón, casita), 1 día por etapa; casa y mansión como mejoras; parcelas y casas de tamaño real y distintas por barrio; ir al bosque por materiales. Las casas se generan por código con el estilo del gremio y se pagan por etapas (cimientos, estructura, cabaña, casa, mansión); el gremio cobra el 20 % de cada obra. Cabaña, casa y mansión acortan la espera entre misiones. Plaza con pozo, tablón, bancos y faroles. Casas abiertas en el mismo mundo, sin pantalla de carga: a menos de 30 m del Jefe la casa terminada se vuelve hueca (todos los pisos del cuerpo principal, ventanas sin vidrio, puerta que se abre con E) y la de dos pisos tiene escalera de madera contra la pared del fondo con baranda arriba; las alas siguen macizas. Las casas vienen vacías: los muebles los compra o fabrica el dueño (oficio de carpintero, sin construir).
- **Territorio**: el gremio está en un terreno abierto generado por semilla, con bosques y montañas a lo lejos según el bioma. Un límite invisible rodea la zona habitable y crece con la población: dos parcelas por habitante (una para su casa y otra para un negocio; las que nadie usa quedan como parque). El gremio administra la venta de parcelas.
  - **Mapa de la ciudad** (decidido el 2026-11-21; *en el prototipo*: mapa, cambio de uso, precio, 9 solares con parque, feria, campo y templo en 3D (efectos aprobados el 2026-11-22: el parque suma lugar de reunión, Social y afinidad; el campo da experiencia y duelos sin muerte entre rivales; la feria vende lo sobrante al 50 % con alquiler de puesto para la caja y sube de nivel con mejoras pagadas en materiales: 4, 6 y 8 puestos; el templo bendice: −20 % de riesgo de muerte en la próxima salida y 5 c de ofrenda), y obra del gremio para vender; falta quitar el menú del cartel): en la mesa del Jefe, una pestaña Parcelas con un mapa 2D interactivo es el único menú de parcelas: se ve quién es el dueño y quién vive en cada una, se cambia entre casa y tienda, se ajustan los precios y se manda construir en una parcela libre para venderla hecha (con materiales que cuestan más en el barrio noble). Los edificios del gremio (parque, feria, campo de entrenamiento y duelos, templo) van en solares fijos sobre la explanada de piedra, no en parcelas, y se eligen desde el mismo mapa.
  - **Precio de la parcela**: lo fija el Jefe (*en el prototipo:* 10 de plata por defecto, entre 2 y 50). Nota de diseño: el ritmo de compra de un jugador real será más lento que el de los NPC de la simulación, que van y vuelven de misiones sin parar, porque el jugador gasta tiempo en la mazmorra, en lo social, en armarse y en comer y beber.
- **Día y noche**: un día del juego dura 24 minutos reales (un minuto real es una hora del juego), con ciclo de día y noche. El gremio no cierra de noche y hay misiones nocturnas. Cada mañana llegan los contratos del día; los que no se cumplen vencen.
  - *En el prototipo:* día de 10 minutos con mañana, día, tarde y noche, y luz que cambia; de noche los aventureros se van a su carpa o casa y el gremio queda quieto (pendiente pasar a 24 minutos con el gremio abierto). Contratos diarios: 4 encargos y 3 mazmorras de rango F cada mañana, más uno de cada tipo por cada rango del gremio; lo no cumplido dura un día más y vence con −1 de reputación.
- **Economía del gremio**: el oro no sale de la nada.
  - **Contratos de la Corona**: el reino paga al gremio por gestionar encargos (por ejemplo, limpiar una mazmorra antes de que sus monstruos se fortalezcan y salgan). Al cumplirse la misión, la Corona paga el contrato al gremio; el gremio reparte la recompensa entre el grupo y se queda con su parte. Ejemplo de rango F: contrato de 5 de plata, 1 de plata para cada uno de los 4 del grupo, 1 de plata para el gremio. Una misión fallida no paga ni cuesta.
  - El gremio empieza con un capital inicial. Lo gasta en construir, tasar y comprar botín; ahí es donde puede quedarse sin caja.
  - **Recursos**: son del aventurero que los trae, que puede venderlos al gremio o a otro jugador. Son los materiales que necesitan los oficios. El gremio decide si lo que compró lo vende a la Corona o a los jugadores, en vitrinas o puestos de venta propios. (Reemplaza a la entrega obligatoria al gremio; ver DECISIONES.md.)
  - *En el prototipo:* 21 recursos con nombre, de gel de slime (9 de cobre) a cuerno de demonio (140), que cada misión trae según su lugar y su enemigo. Todavía siguen el modelo anterior: van directo al gremio y el Jefe los vende a la Corona desde el mostrador, a precios que varían hasta ±15 % por día, con un tope de 150 unidades.
  - La Corona otorga préstamos con interés, que cobra reteniendo parte de lo que paga.
  - Lore: una mazmorra que no se limpia a tiempo se fortalece; base para minieventos futuros.
  - El equipo (espadas, armaduras) y los recursos son del aventurero.
- **Viewers desde el chat (gratis, sin red)**: el juego lee el chat del stream. El viewer genera en el gremio de su streamer un aventurero NPC con su nombre de usuario, y nada más. Es una prueba gratuita muy limitada a propósito, con tres comandos:
  - invocar: aparece su NPC en el círculo, eligiendo solo la clase;
  - empezar misión: el NPC toma automáticamente una acorde a su tier, se va y vuelve más tarde con éxito o fracaso;
  - hacer grupo: se suma a un grupo para una mazmorra.

  No controla nada en 3D ni personaliza. Comprar la licencia de Aventurero desbloquea el juego completo. Permite probar con streamers reales antes de tener multijugador.
- **Personalidad e historias**: cada aventurero tiene rasgos (cobarde, codicioso, temerario, leal) que cambian lo que ocurre en las misiones. Al volver hay un parte narrado de lo que pasó. Entre aventureros surgen amistades y rivalidades. El gremio tiene un muro de caídos.
  - *En el prototipo:* cada aventurero tiene 2 de 16 rasgos con un efecto chico (los de un viewer salen de su usuario, siempre los mismos); afinidad entre cada par que cambia al compartir misiones, con amigos y rivales; 200 plantillas de parte narrado en `Narrativa.json`, editables sin tocar código; muro de hazañas.
- **Rango del gremio**: el gremio mismo va de F a S según su historial con la Corona. Desbloquea mejores contratos, más territorio y préstamos mayores, y pesa más en las guerras entre reinos.
  - *En el prototipo:* sube con la reputación ante la Corona, limita el tier más alto de mazmorra que ofrece la Corona y mejora los préstamos.
- **Desbordes**: una mazmorra que nadie limpia se fortalece y, pasado un tiempo, sus monstruos salen y atacan el poblado; todos los presentes deben defenderlo.
- **Historia de los items**: cada item recuerda quién lo encontró, en qué mazmorra y qué derrotó. La historia aumenta su valor y es parte de lo que evalúa el tasador.
- **Placa de aventurero compartible**: imagen con nombre, rango, gremio y mejor arma, para publicar fuera del juego.
- **Necesidades del personaje**: solo para jugadores activos (licencia de Aventurero), no para los viewers del chat.
  - **Hambre y sed**: existen para dar vida al rol y mover el comercio; son la razón de ser de tabernas y restaurantes. Las comidas y bebidas dan bonos.
  - **Descanso**: bono acumulado mientras el personaje está desconectado en su carpa o casa, mayor cuanto mejor es la vivienda. Reemplaza al sueño.
  - **Fatiga**: sube con cada mazmorra y marca el ritmo entre salidas, para que nadie encadene mazmorras sin parar. Se recupera estando bien alimentado y con poca actividad (pasear por el pueblo, comerciar, trabajar en un oficio liviano), sin obligar a quedarse quieto. También hay objetos y servicios que la reducen (comidas especiales, baños, posada).
  - **Estrés** (propuesto, sin confirmar): solo para aventureros NPC, ligado a sus rasgos.
- **Negocios y licencias**: el gremio tiene una taberna propia, simple. Los jugadores pueden abrir su negocio comprando al gremio una licencia por rubro (taberna, restaurante, herrería…). Sin licencia pueden vender en la calle, uno a uno o con un puesto pequeño. El local con licencia tiene ventajas: más visibilidad, vitrinas y almacén.
  - **Parcelas** (2026-11-19): cuestan 5, 3 y 1 de oro para casa y 8, 5 y 3 para negocio (barrio noble, medio, borde). El Jefe pinta cuáles son de negocio; cartel azul para negocio, verde claro para casa. En el prototipo: los precios de casa.
  - **El negocio por dentro** (2026-11-19): una parcela con puestos de trabajo (horno de fundición, yunque y fragua, mostrador). La lista de venta se abre con E en el mostrador, con precio anotado; se regatea con el dueño presente y, si no está, se compra al precio anotado. El cupo de la lista sale del almacenamiento del local. Las vitrinas muestran lo más llamativo y atraen a los NPC que pasan. Local mínimo: mostrador y un baúl.
  - **Casas abiertas y visitas** (2026-11-20): se entra en el mismo mundo, sin pantalla de carga; desde afuera se ve el interior. En la casa ajena el Jefe toca la puerta y el dueño abre o no según su aprecio por el Jefe (sus recuerdos con él y los desplantes del mostrador); si no está, nadie abre; dormido abre solo a un amigo. En el prototipo: casas huecas cerca del Jefe, escalera y piso de arriba, tocar la puerta con globos y recuerdo de la visita (encargos 75, 76 y 85); las casas vienen vacías.
  - **Vitrina con puestos** (2026-11-20): cada vitrina tiene puestos; en cada uno el dueño elige un recurso, la cantidad (hasta el tope del nivel) y el precio por unidad, viendo el precio de mercado del día. Nivel 1: 5 puestos de hasta 15; las mejoras suben puestos y tope. Al amanecer se rellena desde el depósito. Un cartelito con el símbolo del recurso por puesto, en una tabla al fondo. La misma regla para las vitrinas de los jugadores. En el prototipo: la vitrina del gremio, con E (niveles 2 y 3 a 7 × 25 y 10 × 40, precios provisorios).
- **Gobierno**: el Jefe del gremio es la autoridad que el rey designó sobre ese poblado y puede dictar leyes locales (impuestos, normas de comercio). Puede nombrar un **Gobernante** que lo reemplace cuando se ausenta, con casi los mismos poderes sobre el poblado pero sin manejar el gremio; la última palabra es siempre del Jefe. Todos responden a un rey NPC por reino, cuyas decisiones (guerras, pedidos, eventos) las controla el desarrollador.
- **Clases** (provisional; se ajusta hasta la beta). El cristal del gremio muestra las clases base y el jugador elige; no hay estadísticas fijas que lo limiten. Ocho bases y no habrá más clases iniciales. Cada base se divide en 2 vías (la forma de combatir: atributo, armas y estilo) y cada vía en 2 especializaciones. Se juega la base en F y E, se elige vía al ascender a D, especialización al ascender a B, y la maestría llega en S. Además hay una clase oculta híbrida por base, que se abre por cómo se juega.

  | Base | Vía | Especializaciones |
  |---|---|---|
  | Guerrero | Fuerza | Berserker · Gladiador |
  | | Técnica | Espadachín · Samurái |
  | Caballero | Escudo | Templario · Guardia real |
  | | Juramento | Paladín · Caballero oscuro |
  | Luchador | Disciplina | Monje · Puño espiritual |
  | | Instinto | Pugilista · Luchador bestial |
  | Ladrón | Filo | Asesino · Duelista |
  | | Engaño | Envenenador · Infiltrador |
  | Tirador | Precisión | Francotirador · Trampero (trampas y movilidad: saltos largos) |
  | | Naturaleza | Domador · Tirador mágico (magia natural: hiedras, plantas venenosas) |
  | Hechicero | Saber | Elemental · Arcano |
  | | Arte | Ilusionista · Bardo |
  | Brujo | Muerte | Nigromante · Maldecidor |
  | | Pacto | Invocador (criaturas que pelean por él) · Poseído (el ente entra en él) |
  | Sanador | Gracia | Clérigo (cura) · Heraldo (bonos) |
  | | Juicio | Inquisidor (cura haciendo daño) · Mártir (recibe el daño ajeno) |

  Ocultas en borrador: Espadachín mágico (Guerrero), Sombra (Ladrón). Regla: dos especializaciones de una misma vía deben poder describirse con frases distintas.
- **Estadísticas**: siete, repartidas **a mano** por el jugador, con libertad total para armar su personaje.

  | Estadística | Efecto |
  |---|---|
  | Fuerza | daño con armas pesadas, bloqueo, peso que se puede cargar |
  | Destreza | velocidad de ataque, precisión, esquiva, daño con armas ligeras y arcos |
  | Inteligencia | poder de la magia ofensiva, maná máximo |
  | Sabiduría | poder de curación, regeneración de maná, resistencia a magia y maldiciones |
  | Constitución | vida, aguante, resistencia a veneno y a la fatiga |
  | Carisma | cantidad y fuerza de invocaciones y mascotas, alcance de bonos al grupo, precios con mercaderes NPC que llegan de otros reinos. No afecta el comercio entre jugadores, que se negocia entre personas |
  | Suerte | golpes críticos (poco), calidad del botín y grado al forjar (más) |

  Los puntos se pueden reasignar pagando en el templo, y hay un reparto sugerido opcional por clase.

  Los viewers del chat no reparten puntos: eligen clase y reciben un personaje con reparto por defecto. La personalización completa es parte de lo que desbloquea la licencia de Aventurero.
- **Combate** (dirección decidida; números por definir). Ritmo medio, de reacción, en la línea de Elden Ring: ni frenético ni lento.
  - Clic izquierdo: ataque básico. Mantenerlo carga un ataque pesado; los pesados se pueden encadenar soltando y volviendo a cargar (lentos y fuertes).
  - Defensa: desplazamiento rápido para esquivar, parry, y bloqueo sostenido con escudo.
  - Los enemigos usan las mismas herramientas, incluido el parry, pero solo contra ataques pesados (ver "Combate: ajustes tras la primera prueba").
  - Recursos: vida, vigor (aguante), maná, y ki o concentración para el Luchador.
  - Velocidad de ataque (propuesta): acelera tanto la cadena de golpes básicos como el tiempo de carga del pesado, con un tope.
- **Combate: ajustes tras la primera prueba del autor (2026-11-17)**
  - **Sin autoapuntado**: los disparos van a donde mira el jugador.
  - **Disparar no gasta vigor**: las armas a distancia ya están limitadas por su carga; para que no se abuse de disparar y esquivar, la recarga es más larga. Las habilidades sí gastan vigor.
  - **Maná para quien usa magia**: con un foco mágico el recurso es maná, no vigor. El ataque básico mágico no gasta maná y pega poco: es el recurso de emergencia; el daño del mago está en sus hechizos.
  - **Focos distintos**: la varita da ataques básicos más rápidos; el orbe hace lanzar más rápido; el grimorio reduce el costo de maná de las habilidades. Son armas diferentes, no un conjunto.
  - **Golpe de escudo**: con la guardia en alto, clic izquierdo da un empujón de poco daño que desestabiliza. Según el peso: si el enemigo es mucho más pesado, quien retrocede es el jugador, lo que sirve para reposicionarse.
  - **Peso de la armadura**: cuanto más pesado el equipo, el paso rápido es más corto y lento y gasta más vigor. La Constitución sube el vigor máximo, así el tanque aguanta lo que un asesino con armadura pesada no.
  - **Tirador y armas**: las habilidades del Tirador deben funcionar con arco y con ballesta; se adaptan al arma que se lleva (arco, ballesta ligera, pesada o de repetición) en vez de dividir la clase.
  - **Parry** (confirmado por el autor el 2026-11-17): solo contra ataques pesados, que se ven venir; los básicos solo se bloquean. El peso importa: un arma liviana contra una muy pesada tiene una ventana más estrecha y, si no es perfecta, solo reduce el daño. Los hechizos no se desvían con un arma; un escudo los bloquea. Recompensa: el atacante queda desestabilizado un instante y el siguiente golpe del defensor es un contraataque reforzado. Desarmar queda como habilidad, no como efecto del parry.
  - **Peso y forcejeo** (aprobado el 2026-11-17): armaduras, armas, escudos y enemigos tienen peso; se muestra como categoría (Ligera, Media, Pesada) y el número va por dentro. Todo lo que mueve a alguien usa una sola cuenta: empuje del atacante (Fuerza, peso del arma, potencia de la habilidad o hechizo) contra aplomo del que recibe (peso total y Constitución). Resultados: no lo mueve (si era un empujón, retrocede el atacante), tambalea, retrocede, sale despedido o cae. Para más adelante, con las habilidades: daño por chocar contra pared o piso, tiempo de levantarse según peso y Agilidad, pasiva de caída con giro, agarres y barridos, ventaja al agarrar desprevenido y peso de la mochila (ver `borradores/estilos_de_arma.md`).
  - **Un pesado por enemigo** (decidido el 2026-11-17): cada enemigo cuerpo a cuerpo tiene un único ataque pesado, que es el que se puede desviar con parry (también garras y dagas; en el slime, cargar y saltar). Sin indicador en pantalla: se reconoce por la postura y la preparación del golpe; estudiar al enemigo es parte del juego. A distancia, solo el arco cargado; ballestas y magos no tienen pesado. *En el prototipo:* hecho.
  - **Finta del jugador**: cancelar la carga de un pesado con paso rápido o guardia, sin botón nuevo. Los enemigos con pericia alta pueden aprender a no caer. *En el prototipo:* hecha.
  - **Escudo y disparos**: un escudo de frente detiene flechas y virotes. *En el prototipo:* hecho. El jefe tiene además una carga con escudo contra quien lo hostiga a distancia. *En el prototipo:* hecha.
  - **Pericia de los enemigos** (decidido el 2026-11-17; guía en `borradores/ia_enemigos.md`): cada enemigo tiene un número oculto de 1 a 100, propio del individuo, que dice qué tan bien lee y responde al jugador. El jugador no ve el número; se deduce peleando. El **instinto de la especie** es aparte: el cuerpo y los rasgos dicen qué movimientos tiene (un lobo no hace parry ni bloquea; un slime rápido da pasos rápidos aunque sea bruto) y la pericia dice qué tan bien los elige. Astuto pasa a ser +15 de pericia y fintas. *En el prototipo:* pericia por individuo en cuatro bandas (instintivo desde 11, entrenado desde 31, veterano desde 56, maestro desde 81), memoria corta de los hábitos del jugador, parry solo a pesados con tope de probabilidad (constantes en `EnemyMind.cs`).
  - **Vigor del enemigo**: los enemigos tienen vigor, y maná si usan magia, con su regeneración y las mismas reglas del jugador; la pericia decide cómo lo administran (los brutos se quedan sin aliento, los entrenados descansan, los veteranos se retiran a tiempo). *En el prototipo:* vigor hecho; el maná se suma con los enemigos que usen magia.
  - **Animación procedural** (aprobada el 2026-11-17): las reglas deciden y la animación solo muestra. Primero una tanda chica con IK de dos huesos escrito a mano (sin paquetes) y reacción al golpe guiada por el resultado del forcejeo; después locomoción procedural y FABRIK para colas, cuellos y tentáculos con los enemigos nuevos; ragdoll solo para lo cosmético. *En el prototipo:* codos, rodillas y tobillos con IK en goblins y jefe, pies plantados e inclinación al recibir golpes; sin revisar a ojo por el autor.
  - **Habilidades** (detalle en `HABILIDADES.md`): cada habilidad es una receta de datos. *En el prototipo:* motor de recetas y las 5 activas del Guerrero para el jugador en la arena (teclas 1-5), con casillas de enfriamiento; sin pasivas, sin otras clases y sin uso por NPC. Sin probar a mano.
  - **Todavía no construido** (en borrador): jefes que aprenden del jugador y desaprenden los engaños, órdenes del líder y ataque de manada (`borradores/ia_enemigos.md`); guardia con dirección solo para el pesado, golpes que mandan a volar y peso en kilos (`borradores/ia_enemigos.md` §11 y `borradores/estilos_de_arma.md`).
- **Habilidades**:
  - **Base**: las que toda la clase aprende siempre (un Guerrero siempre tiene su tajo básico).
  - **De vía y especialización**: al elegir una se obtiene su primera habilidad, y las demás se desbloquean subiendo de nivel.
  - Pocas por clase al principio, para las pruebas: cinco activas por clase base. Detalle en [HABILIDADES.md](HABILIDADES.md).
  - **Pasivas como build**: cada clase tiene varias pasivas agrupadas en direcciones (crítico, daño, agilidad, resistencia…) y los puntos no alcanzan para todas, así que hay que priorizar. Son estadísticas o reglas puntuales, sin nada visual. Las estadísticas a mano dan los números de fondo; las pasivas dan reglas y estilo.
  - **Evolución**: una habilidad mejora por usarse mucho o por invertirle puntos. Además, al elegir vía y especialización las habilidades base no se pierden: se transforman en una variante adaptada a ese camino, reconocible como la misma (el golpe que rompe la guardia lo conservan Berserker y Samurái, cada uno a su manera; un grito de guerra se convierte en otra cosa para un Samurái).
  - **Habilidades creadas por jugadores** (más adelante): un jugador solicita crear una habilidad describiéndola ("tres bolas de fuego que persiguen al enemigo marcado"); se construye a partir de componentes (forma, cantidad, elemento, puntería, daño, estado, costo, tiempo de preparación, enfriamiento) y se equilibra con un presupuesto de poder: más daño exige más maná o más preparación. De ahí surgen los **Maestros**, jugadores que enseñan habilidades por dinero. Para que sea posible, todas las habilidades del juego, también las base, se definen como datos con esos mismos componentes.
- **Enemigos**: generados por variación, como las armas. Una especie base (goblin) más modificadores que cambian cómo pelea y no solo el color: elemento y resistencias (goblin rojo resistente al fuego), rasgos (más rápido y ágil, acorazado), arma que porta y combos. Cada enemigo da una experiencia fija según su especie y sus modificadores. Además tiene su propia pericia, un número oculto que decide qué tan bien pelea (ver "Combate: ajustes tras la primera prueba"). Tier F: slimes, goblins y lobos. No todas las mazmorras tienen jefe.
- **Estados, bonos y elementos** (borrador; simple al inicio). Cada uno es un ícono, un número y una duración, y cada estado negativo tiene una cura conocida (poción, habilidad de Sanador o tiempo).

  | Estado negativo | Efecto | Lo aplican |
  |---|---|---|
  | Quemadura | daño por segundo | Elemental, espadas de fuego |
  | Congelación | movimiento y ataque más lentos | Elemental, espadas de hielo |
  | Electrocución | interrumpe y salta a enemigos cercanos | Elemental, espadas de rayo |
  | Veneno | daño por segundo que se acumula | Envenenador, Tirador mágico, trampas |
  | Sangrado | daño al moverse o atacar | Guerrero, Asesino |
  | Aturdimiento | sin acción por un instante | Caballero, Luchador |
  | Maldición | menos daño y menos curación recibida | Brujo, Maldecidor |
  | Miedo | huye o falla ataques | Nigromante, Ilusionista |
  | Silencio | no puede usar magia | Inquisidor, Infiltrador |

  | Bono | Efecto | Lo dan |
  |---|---|---|
  | Fortaleza | más daño | Heraldo, Bardo, comida |
  | Guardia | menos daño recibido | Caballero, Templario |
  | Celeridad | más velocidad de ataque y movimiento | Bardo, bebidas |
  | Regeneración | cura por segundo | Clérigo, comida |
  | Escudo | absorbe una cantidad de daño | Mártir, Arcano |
  | Bendición | resiste estados negativos | Sanador |
  | Bien alimentado | recupera fatiga más rápido | tabernas y restaurantes |

  Elementos: fuego, hielo, rayo y naturaleza (Hechicero, Tirador mágico); luz (Sanador, Paladín); oscuridad (Brujo, Caballero oscuro). Pocas combinaciones al principio (mojado más rayo, congelado más golpe fuerte).
- **Dos manos**: el personaje tiene mano principal y mano secundaria. Puede llevar un arma en cada mano mientras ambas sean de una mano (dos cortas, una larga y una corta, etc.); un arma a dos manos ocupa las dos; el escudo va en la secundaria. El combate con dos armas es un estilo importante para el autor (Asesino, Guerrero). *En el prototipo:* la segunda arma suma la mitad de su daño al poder; escudos y algunos focos solo van en la secundaria. Falta decidir si además tiene una clase o rama propia; candidatas: una clase oculta del Guerrero de hojas gemelas y pasivas de ambidiestro en Guerrero y Ladrón.
- **Oficios** (decidido el 2026-11-17; reemplaza la idea de un oficio principal):
  - Cada personaje tiene **dos ranuras de oficio**. Dos oficios distintos permiten abastecerse solo (minero y herrero) o cubrir dos productos; elegir **el mismo dos veces** lo vuelve especialista: fabrica más rápido y con más probabilidad de mejor calidad.
  - Tres grupos. Recolección: leñador, minero, herborista, cazador. Producción: herrero (armas y armaduras de metal), tallador (lo de madera: arcos, ballestas, bastones, muebles; nombre provisional), alquimista, curtidor-sastre, joyero-encantador (orbes, grimorios, runas). Servicio: tasador, tabernero y cocinero, tendero, recepcionista.
  - Rangos por oficio: aprendiz, oficial, maestro, gran maestro. Un título único por reino para el mejor de cada oficio (por ejemplo "rey herrero"), que da prestigio y no poder. La fama se gana por tipo de objeto: quien hace muchos arcos se vuelve conocido por sus arcos.
  - Cada oficio da una **pasiva chica y con tope** (el cazador algo de daño crítico, el minero algo de aguante), para que mejorar el oficio se sienta, sin volverse obligatoria.
  - **Todo consume materiales**: muebles, construcciones, casas, armas y pociones piden madera, piedra, hierro, hierbas o cuero.
- **Recolección y expediciones**:
  - Cerca del poblado hay pocos árboles y hierbas comunes, seguros y de reaparición lenta. Lo demás está en **zonas de recolección** (bosque, mina, pantano): instancias generadas, al aire libre, con bestias, y con mejores materiales según el tier.
  - Las misiones de recolección tienen **tiempo límite**, del orden de un día del juego (24 a 30 minutos reales).
  - Quien quiere quedarse más se arriesga a **pasar la noche**: necesita tienda de acampar, provisiones y mochilas para cargar. Todo eso **pesa**, así que la carga es una decisión (la Fuerza define cuánto se puede llevar).
  - Las **expediciones** de varios días (cinco o seis del juego) sirven para juntar mucho o buscar un recurso raro.
  - **Misiones de exploración**: recorrer zonas sin cartografiar y hallar cosas, en la tradición del isekai y de los juegos de rol de mesa.
- **Armaduras**: la ligera no penaliza; la media reduce la velocidad de ataque; la pesada reduce la velocidad de ataque y de movimiento, compensable con habilidades. La vía no prohíbe equipo, da bonos: las dos vías del Guerrero pueden usar armadura media.
- **Economía**: cerrada, sin dinero real. Comercio entre jugadores y tiendas del gremio.
- **Continente y reinos**: mapa compartido como tablero (datos, no un mundo 3D común). Cada gremio pertenece a uno de los cuatro reinos de [MUNDO.md](MUNDO.md). Guerras y disputas son eventos de servidor por temporadas; un mensajero del rey pide aventureros para misiones especiales.
- **Visitar otros gremios**: se puede tomar misiones en cualquier gremio del reino; el anfitrión cobra comisión. Un jugador también puede viajar al poblado de otro gremio para visitarlo, comerciar o ver sus misiones (turismo entre poblados).
- **Código de gremio**: cada gremio tiene un código para entrar y es público o privado (solo con código). Quien entra con el código queda como miembro y recibe un distintivo de ese gremio.
- **Cola de entrada**: el cupo del gremio crece con sus mejoras; la cola avanza cuando los grupos parten.

## Presentación
- Primera persona 3D.
- Estilo estilizado: ni realista ni low poly. Prioridad en animaciones y efectos agradables.
- Combate ágil y simple (referencia: Valheim), no pesado ni espectacular.

## Técnica
- **Motor**: Unity 6 (6000.5.2f1), URP.
- **Red**: FishNet, servidor autoritativo. Gremio = instancia con cupo; mazmorra = instancia chica por grupo. Las instancias se encienden al entrar alguien y se apagan al vaciarse.
- **Persistencia**: cuentas, personajes e inventario en servidor propio (nunca en la máquina del Jefe).
- **Streaming**: integración con Twitch primero; Kick y YouTube después.

## Fases
1. **Jefe en solitario**: gremio, construcción, rangos, una mazmorra, items, aventureros NPC. Sin red. Meta: que divierta una hora seguida. Orden interno:
   1. guardado de la partida y pruebas automáticas en modo Play;
   2. viewers desde el chat;
   3. personalidad, partes de misión y rango del gremio;
   4. vida del gremio: recepcionistas NPC, venta de parcelas, recursos con nombre, paso de los días;
   5. combate y mazmorra en primera persona;
   6. arte.
2. **Aventureros online**: entrar a un gremio, cola, grupos, comercio.
4. **Poblado**: carpas, parcelas, casas y tiendas de jugadores alrededor del gremio.
3. **Continente, reinos y guerras**; integración con plataformas de stream; más clases y tipos de misión.

## Sin decidir
Ver la sección "Abiertas" de [DECISIONES.md](DECISIONES.md).

## Ciudad automática (2026-11-19)

En el prototipo: registro por pestañas (G); hambre, sed y social por NPC con pan y agua en el mostrador; población de 10 que crece una invocación cada 3 horas de juego hasta 100 (4 antes de las misiones de horas); charlas de 10 a 15 s entre dos NPC; muerte del 15 % de los caídos en mazmorra, que endurece la mazmorra de ese rango y deja la casa en venta con lo construido a +30 %; encargos de recolección de madera y piedra (los cimientos piden 10 y 10); tiendas básicas en parcelas de negocio que venden a 1,5 veces el precio lo que el gremio no compró. Números en `DECISIONES.md` (filas del 2026-11-19, decisiones de la sesión a confirmar).

## Interfaz jugable (2026-11-19)

Se juega con menús y una sola pista en pantalla, no con letras por todos lados (plan en `borradores/interfaz_jugable.md`).

En el prototipo (encargos 28 a 34, sin probar a mano): pantalla de carga al cambiar de escena; pausa con Esc (Continuar, Controles con todas las teclas, Tutorial de 3 páginas, Opciones de volumen y sensibilidad del ratón, Partida nueva, Salir); arriba solo la caja, el día y la hora, y abajo una pista «E: …» según lo que haya cerca; las noticias de aventuras y ventas aparecen 8 s abajo a la izquierda; F3 abre el modo desarrollador (números, aventureros, registro; G abre el registro). La partida nueva empieza sin recepcionista: el grupo de mazmorra pide con un globo «Quiero registrarme para…» y E en el mostrador abre una nota de pergamino con la misión, lo que le queda al gremio, el grupo, el tiempo aproximado y el riesgo tasado (éxito, caer, morir, con el error de la tasación); Aprobar, Esperar a uno más o Rechazar (con Esperar a uno más el líder sale a reclutar a uno más, el resto espera en la plaza, y vuelven al mostrador a pedir la misma misión; si en 90 s no se suma nadie, vuelven como estaban). Con el Jefe en el mostrador esperan 60 s y se enojan si no los atiende; si no está, esperan 180 s y se van tranquilos; con 3 enojos dejan el gremio y salen por el portón. Nadie sale sin pasar por el mostrador (2026-11-21): los encargos de uno y las salidas al bosque también piden con la nota del Jefe («Solicitud de encargo», solo Aprobar o Rechazar), o la recepcionista los revisa si el Jefe no está; si otra solicitud ocupa el mostrador, esperan en la fila y se los atiende después; al salir queda la línea «Kaede sale a «Escoltar carro» (rango F)». Antes de pedir una mazmorra el aventurero mira su riesgo de morir yendo solo (`Guild.PlanSolo`): va solo si es como mucho 3 % (8 % si es Temerario o Fanfarrón, 1 % si es Cobarde); si no, busca una mazmorra de un rango menor que cumpla eso y va solo; si no hay, arma grupo. Al reclutar invita primero a amigos, después a neutrales y por último a rivales (un rival acepta solo el 15 % de las veces); quien va al mostrador o espera en la fila cuenta como libre, y el ocio (parado, charlando, paseando) nunca frena. Si dice que no, la charla dice el motivo real (se va a dormir, ya tiene salida, está en otro grupo, recién vuelve, el grupo se llenó), con varias variantes; las excusas inventadas solo las usa quien no quiere ir con alguien del grupo. Con R el líder busca en el salón y la plaza y después por las parcelas de la ciudad; si nadie se suma, con hambre (60 % o menos) o con menos de 1 plata dice «Vamos igual» y vuelve al mostrador; si no, «Hoy no voy»: el grupo se deshace sin perder reputación y se van a dormir hasta el otro día. El riesgo de la nota se tasa una sola vez: caer y morir siguen al éxito tasado, así morir nunca supera a caer. E cerca de un NPC muestra su ficha (clase, plata, necesidades, qué lleva, casa o tienda, qué hace y su meta). E en el Sillón del Jefe abre su menú: aventureros con su ficha, la caja (vender a la Corona, préstamo) y el gremio (números, recepcionista, botones a los paneles). E en la puerta de una tienda abre su lista: la caja del gremio compra, la plata va al dueño y lo comprado al almacén.

Estilo (2026-11-20, aprobado): lo que ve el «sistema» (HUD, menú de acciones al acercarse, ventana de estado del NPC sin hambre ni sed, avisos «[ Sistema ]») va en ventanas azules translúcidas tipo isekai; las notas del gremio (solicitudes, carteles, oficina) en pergamino y madera. Las acciones que faltan se ven apagadas como «bloqueado». En Opciones se elige el estilo entre cuatro (pergamino y madera, piedra y hierro, libro de cuentas, ventana de sistema). La fila del mostrador se resume en una línea.

Menú principal y creador de personaje (2026-11-20). En el prototipo (sin probar a mano): al dar Play aparece el menú principal sobre el gremio oscurecido, en ventanas isekai: Continuar partida (apagado sin guardado), Nueva partida, Tutorial, Opciones, Servidores (apagado, «Próximamente») y Salir. Toda partida nueva (menú o pausa) pasa por el creador: pestañas Cuerpo y Cara; Cuerpo con General, Torso, Brazos, Piernas y Piel; Cara con Forma, Ojos, Cejas, Nariz, Boca, Orejas, Peinado y Barba (solo hombre); barras de 0 a 100, listas con < > y muestras de color; nombre, sexo, Aleatorio, Restablecer. El aspecto se guarda en la partida como lista de números (`Core/CharacterLook.cs`, `Guild.PlayerLook`). Vista previa 3D (2026-11-21): el cuerpo VRoid en el centro con los brazos bajados, sobre fondo azul noche; se gira arrastrando con el ratón y en la pestaña Cara la cámara se acerca a la cara. Las barras mueven las claves y huesos de `HumanBody` al instante, y piel, pelo y ojos toman su color. La tabla de barras está en `GuildBootstrap.Creator.cs`; las barras sin clave en el modelo (cara larga, pómulos, cejas, boca, orejas, peinado, barba) todavía no cambian nada.

Ropa de los personajes (aprobado el 2026-11-20, sin construir): prendas sueltas de Blender sobre el cuerpo base, cada una cambiable por separado (pantalón, camisa, chaleco, delantal, botas, capa…), que siguen las barras del creador. Primero ropa civil medieval de fantasía con mucha variedad y ropa de oficio con variantes (herrero, cocinero, recepcionista, jefe del gremio…); armaduras después, por kit de piezas según material: ligeras de tela, medias de cuero con algo de mineral, pesadas de placas. Las armaduras femeninas pueden mostrar más piel con la misma defensa (cliché isekai, decidido el 2026-11-21). Arquetipos femeninos: vestido con placas, falda corta con placas, ropa corta con placas (ligera) y completa con forma femenina; el fan service es buscado. La pesada femenina tiene forma propia y se adapta al pecho (2026-11-21): peto con el busto modelado, cintura marcada, cadera ancha, placas que abrazan el muslo por afuera y mallas oscuras ajustadas donde no hay placa. Las decoraciones de tela (faja, faldón, capa, tabardo) llevan color al azar por semilla en el botín y la tienda, o el que elija el herrero al fabricar; que una armadura no se repita ni 3 veces salvo conjuntos de gremio. La tela de las armaduras se simula con Cloth de Unity: choca con la armadura (cápsulas) y se mueve con el viento. Mientras tanto la ropa por código se pega a los huesos. **Escuelas de herrería y recetas** (aprobado el 2026-11-21, sin construir): la forma de cada pieza sale de la escuela del herrero (cada una con sus reglas), la semilla da variantes chicas, el material la superficie, la rareza los ornamentos y la tela el tinte; vale para las armas y para las armaduras pesada y media (las mismas cinco escuelas, la media con más cuero y partes de metal); la ligera es tela y cuero sin metal, salvo algún detalle chico, con estilos propios del curtidor-sastre (viaje, cazador, ladrón, mago, monje; por definir) que funcionan igual, con recetas y libro. Una receta (escuela + semilla + versión del generador) repite siempre el mismo aspecto, no las estadísticas; fabricarla pide conocer la escuela. El herrero guarda recetas con nombre y foto en su libro (uniformes de gremio incluidos). Ranuras (2026-11-21): cinco, las mismas en Armadura y Civil: cabeza, guantes, camisa (el peto en armadura), pantalón y botas; el vestido ocupa camisa y pantalón (con short abajo o no); las medias van con las botas: al ponérselas se elige si llevan y cuáles (largas, cortas, hasta el muslo, hasta la rodilla); un casco con la marca de cerrado no deja identificar a nadie; las faldas de armadura son variantes del pantalón de la armadura y se ven por defecto; una opción de aspecto (como ocultar el casco) muestra la falda civil encima, y la de armadura sigue dando sus estadísticas (2026-11-22); después accesorios. **Catálogo de estilos** (2026-11-21, `borradores/estilos_ropa_armadura.md`, respuestas en su §7): reglas de forma de las cinco escuelas (gótica, redonda, norteña, laminar, enana); la media es casi toda cuero pesado con las piezas de metal típicas de su escuela; ornamentos por rareza; muchos tipos de casco (capucha y sombrero de mago incluidos); ligera de viaje, cazador, ladrón (el asesino es subclase), mago, monje, élfico, bardo, sanador y estratega. El inventario tiene dos pestañas, **Armadura** y **Civil**: la ropa civil (solo aspecto) va debajo y la armadura encima. La ropa de trabajo es un conjunto entero de la pestaña Civil que da su pasiva solo trabajando de ese oficio y admite armadura menos en torso y piernas. La capucha no esconde las orejas de los semihumanos. Los sastres y herreros jugadores pueden registrar, pagando, una semilla Rara o superior: solo ellos la fabrican y venden, y pueden vender licencias a otros (uniformes de gremio que no se copian). Orden de construcción: pesada, media, ligera, civil, trabajo. En las tiendas, maniquíes con las piezas y armero con las armas en 3D; la tecla C abre una vista previa giratoria del ítem; a un jugador se le compra por intercambio, el NPC compra o vende directo.

## Calendario, clima y cielo (2026-11-19)

Año de 4 meses, uno por estación (Primavera, Verano, Otoño, Invierno), de 14 días cada uno; semanas de 7 días que empiezan el lunes (el día 1 es lunes). Cada estación cambia el cielo y el clima. El clima se planea al amanecer: algunos días llegan nubes negras (aviso de 1 a 2 h), que en 7 de cada 10 casos terminan en lluvia de 1 a 4 h; lluvia por día: primavera 35 %, verano 15 % (siempre tormenta), otoño 40 % (con niebla), invierno 25 %. Si llueve en el gremio, llueve en la salida al aire libre (la cueva es bajo techo). Luna de Sangre: una noche segura por estación, al azar, más 5 % cada otra noche; se anuncia a las 18:00, dura de 21:00 a 06:00 y toda mazmorra aprobada en ella es ×1,3 más difícil y paga ×1,5; en la salida, enemigos +30 % de vida y daño y élites 1,5 veces más probables. Cielo procedural: degradado por estación, amanecer y atardecer distintos cada día, nubes según el clima, noche azul con estrellas y una luna con fases (roja en Luna de Sangre).

En el prototipo (encargos 35 a 38, sin probar a mano): todo lo de arriba. La lluvia de la salida solo se ve en el patio de la arena; la salida en cueva es bajo techo.

## Comercio (2026-11-19)
Propuesta en `borradores/comercio.md`. Aprobado: valor de las armas por rareza, probabilidad de salida, calidad, escasez, historia e índice del reino (Común 80 c … Legendaria 20 o, Mítica 360 o como base; el dueño pide lo que quiera; la Corona no compra Legendarias ni Míticas); precios = base × índice del reino × evento; oficios que se abren con un libro de principiante y tasación también de jugadores (el gremio, la más precisa y cara). En el prototipo (encargos 50 a 57, sin probar a mano): valor nuevo de armas y tasación al 8 %; la Corona compra solo Raras o mejores; el gremio compra solo lo que el Jefe elige (pestaña Caja) y el resto va a la tienda del aventurero, a su casa, a una herrería o al mercader; mochila de 10, baúl en casa, depósito privado y lista a la venta en las tiendas; menú del almacén con E en la vitrina; Mostrador de tienda y tendero para vender armas a los NPC, con impuesto de la Corona del 5 %; tiendas de NPC con oficio (Botica, Curtiduría, Herrería) que fabrican al amanecer con los recursos del gremio, y NPC que compran pociones, antídotos, mochilas y armas.

## Regreso, comisión y felicidad (2026-11-21, aprobado, sin construir)

Detalle en `borradores/regreso_comision_felicidad.md`. Al volver cobran solos y presentan el informe en el mostrador, donde el Jefe (o la recepcionista) decide qué compra de lo que traen. El Jefe fija una comisión de 1 a 50 % (10 % por defecto) sobre la paga del aventurero, aparte del margen que paga el cliente (10 %, Ascuria 15 %). Cada aventurero tiene felicidad de 0 a 100: la comisión, el trato del Jefe, las misiones, la casa, los amigos y el hambre la mueven; en 0 se va del gremio. Más adelante decide si aceptan las misiones privadas que solo le llegan al Jefe.
