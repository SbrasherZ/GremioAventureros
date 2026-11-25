# Catálogo de estilos de ropa y armadura (borrador, sin aprobar)

2026-11-21. Propuesta para sentarse a diseñar antes de construir más piezas. Solo diseño: sin código, sin modelos, sin números de balance. Cada estilo trae **un ejemplo corto** de cómo saldría una pieza; si el enfoque gusta, se completa estilo por estilo.

Parte de lo ya decidido (`DECISIONES.md`, filas del 2026-11-21): la **forma** la da la escuela del herrero (pesada y media) o el estilo del curtidor-sastre (ligera); la **semilla** da variantes chicas; el **material** la superficie; la **rareza** los ornamentos; la **tela** lleva tinte. Receta = escuela o estilo + semilla + versión del generador. Ranuras: cabeza, torso, brazos, piernas con calzado. Las armaduras femeninas pueden mostrar más piel con la misma defensa. Los estilos de referencia **no son exclusivos de una raza**.

Referencias usadas: las 16 imágenes de `docs/investigacion/referencias_armaduras/` (analizadas también en `investigacion/armaduras_bdo.md` §4 y §5) y búsquedas en internet (fuentes al final). Las imágenes de anime son **referencia de arquetipo, no para copiar diseños ni personajes**.

---

## 0. Cómo se lee una escuela o un estilo

Cada escuela o estilo es un juego de **reglas de forma** que el generador sigue. Para que dos escuelas no se confundan, cada una fija lo mismo:

| Regla | Qué decide | Ejemplo de valores |
|---|---|---|
| **Silueta** | El contorno visto de lejos | Angulosa y alta, redonda y maciza, ancha y baja |
| **Perfil del peto** | Corte de costado | En punta (quilla), globo liso, plano con escalón |
| **Láminas** | Cómo se arman las piezas que se doblan | Placa entera, bandas horizontales, escamas cosidas |
| **Bordes** | Remate de cada placa | Recortado en ondas, enrollado, liso con bisel, con ribete |
| **Remaches** | Cuántos y cómo se ven | Pocos y escondidos, filas a la vista, grandes cabezas cuadradas |
| **Superficie** | Lo que se marca encima de la forma | Acanaladuras, liso pulido, grabado de nudos, runas en bandas |
| **Casco típico** | El casco que trae la escuela | Celada, borgoñota, yelmo con nasal… |
| **En media** | Cuánto metal queda y dónde | Brigantina, cuero moldeado, lamelar de cuero |

La **semilla** mueve dentro de esos valores (cantidad de láminas, tamaño de hombreras, forma del borde, cresta, correas, ala del codo; ver kit §12: que cambie la silueta, no milímetros).

**Rareza = ornamentos** (propuesta, para todas las escuelas y estilos):

| Rareza | Lo que suma |
|---|---|
| Común | Nada: la forma de la escuela, limpia |
| Poco común | Ribete del mismo metal o costura de color en la tela |
| Raro | Grabado chico (borde, hombrera) o bordado en el ruedo |
| Épico | Ribete de otro metal (oro, plata) en todos los bordes; relieve en el pecho |
| Legendario | Filigrana o relieve grande en pecho y hombreras; engarce visible para gema |
| Mítico | Lo anterior más un rasgo que brilla (runas que emiten luz, tela que se mueve sola) |

**Material = superficie** (metales aprobados): hierro gris mate, acero pulido o ennegrecido, mitril claro azulado, oricalco dorado rojizo, lunar pálido que brilla de noche, adamantita oscura con reflejos. En tela y cuero: lino, lana, seda, cuero curtido, cuero endurecido y pieles de enemigos (a definir en el oficio del curtidor).

---

## 1. Escuelas de herrería (pesada y media)

La media de cada escuela **se tiene que reconocer como de esa escuela** con la mitad de metal: se conservan las piezas que mejor la identifican (la hombrera, el codo, la rodilla, el casco) y el resto pasa a cuero.

### 1.1 Gótica
Inspirada en la armadura gótica alemana del siglo XV.
- **Silueta**: alta, angulosa, cintura estrecha; puntas en codos, rodillas y pies.
- **Peto**: dos piezas, la de abajo sube en punta sobre la de arriba (como una V).
- **Láminas**: placas enteras; las uniones se ven como abanicos.
- **Bordes**: recortados en ondas o dientes; las puntas sobresalen.
- **Remaches**: pocos, de cabeza chica, en línea con las acanaladuras.
- **Superficie**: **acanaladuras en abanico** que salen de un punto (codo, rodilla, base del peto). En la gótica histórica las estrías eran irregulares y endurecían la placa; las paralelas que cubren todo son posteriores (estilo Maximiliano).
- **Casco**: celada (sallet) con cola larga atrás y babera para el mentón.
- **En media**: **brigantina** de tela o cuero con remaches a la vista + codos y rodillas góticos en punta y acanalados. **Sin alas** en codos ni rodillas (autor, 2026-11-22: "que sea lógico con el codo y su movimiento"): copa en punta con láminas de articulación arriba y abajo.
- **Ejemplo**: *peto gótico de acero, semilla 17*: punta de la V a la altura del ombligo, 7 estrías por lado, borde de la cintura con 5 dientes; en Épico, ribete de oro siguiendo los dientes.

### 1.2 Redonda
Inspirada en la escuela milanesa (italiana): superficies lisas y redondeadas, aspecto "musculoso".
- **Silueta**: maciza y redonda; hombros anchos con hombrera grande y curva.
- **Peto**: globo liso, sin quilla marcada.
- **Láminas**: pocas, grandes; hombreras asimétricas (la izquierda más grande, de escudo).
- **Bordes**: **enrollados** (el borde se dobla hacia afuera como un cordón).
- **Remaches**: casi ocultos; la pieza se ve de una sola placa.
- **Superficie**: lisa y pulida; el lujo va en grabado plano, no en relieve.
- **Casco**: borgoñota (la del kit actual) o armet cerrado redondeado.
- **En media**: **cuero moldeado** endurecido con las mismas curvas lisas, con una placa redonda sobre el pecho y la hombrera grande de metal.
- **Ejemplo**: *hombrera redonda de hierro, semilla 4*: tres láminas, la de arriba cubre media clavícula, borde enrollado grueso; en Raro, una banda grabada con hojas en la lámina de abajo.

### 1.3 Norteña
Inspirada en el lamelar escandinavo (hallazgos de Birka y Visby) y la estética "vikinga de fantasía".
- **Silueta**: ancha y pesada; pelaje en cuello y hombros.
- **Peto**: no hay peto liso: **lamelar** (laminitas chicas cosidas en filas verticales sobre cuero) sobre cota de malla.
- **Láminas**: escamas en filas; las filas se solapan de arriba hacia abajo. Referencia directa: `pesada_1_laminas_hierro`.
- **Bordes**: rectos, con cordón de cuero a la vista.
- **Remaches**: no remaches, **cordones** (las láminas se atan).
- **Superficie**: grabado de **nudos y runas** en las placas grandes (cinturón, brazales).
- **Casco**: yelmo redondo de bandas (spangenhelm) con nasal o con anteojera.
- **En media**: lamelar de **cuero** + malla corta + pelaje; solo el casco y los brazales de metal.
- **Ejemplo**: *torso norteño de hierro, semilla 9*: 6 filas de lamelar hasta la cadera, cuello de piel de lobo, cinturón ancho con hebilla de nudo; la semilla cambia el largo del faldón de láminas (cadera o rodilla).

### 1.4 Laminar
Bandas horizontales que rodean el cuerpo, remachadas a correas por dentro (como la lorica segmentata romana o las armaduras de bandas). **Ojo con el nombre**: *lamelar* (escamas cosidas) es la norteña; *laminar* son bandas.
- **Silueta**: el cuerpo se lee como **anillos**; muy articulada, flexible.
- **Peto**: 5 a 8 bandas que abrazan el torso; dos placas de pecho arriba.
- **Láminas**: bandas en todo: hombreras de 4 a 6, brazos, faldón.
- **Bordes**: rectos con un filo vuelto; cada banda asoma sobre la de abajo.
- **Remaches**: filas a la vista en los extremos de cada banda.
- **Superficie**: lisa; el color va en los **cordones o correas de tela teñida** que unen bandas (propuesta isekai: cordones de color fuerte, tipo las armaduras orientales).
- **Casco**: casco abierto con cubrenuca de bandas y protecciones de mejillas.
- **En media**: bandas de **cuero endurecido** sobre gambesón; de metal solo hombreras y faldón.
- **Ejemplo**: *hombrera laminar de acero ennegrecido, semilla 31*: 5 bandas que se abren en abanico hacia el codo, cordón rojo en el borde; la semilla elige 4 a 7 bandas y si la de abajo termina recta o curva.

### 1.5 Enana
Propia de los herreros enanos, pero **cualquiera puede usarla** (la escuela es del herrero, no de la raza).
- **Silueta**: baja y ancha, cuadrada; todo más grueso.
- **Peto**: plano con **escalón** horizontal a la altura del pecho; bisel marcado.
- **Láminas**: placas gruesas y pocas; hombreras planas en escalera.
- **Bordes**: lisos con **bisel** ancho (como piedra tallada).
- **Remaches**: **grandes**, de cabeza cuadrada o de diamante, en filas a la vista.
- **Superficie**: motivos **geométricos** (rombos, escalones, líneas paralelas) y runas en bandas horizontales.
- **Casco**: cerrado con barbote alto (cubre la boca) y cresta baja; o abierto con nasal ancho.
- **En media**: cuero grueso acolchado con **placas cuadradas remachadas** (brigantina tosca) y cinturón ancho de hebilla enorme.
- **Ejemplo**: *brazal enano de hierro, semilla 2*: placa de 4 caras con escalón en la muñeca, 6 remaches cuadrados, banda de rombos en el borde; en Legendario, runas del gremio en la banda.

### 1.6 Cascos por escuela (resumen)
Huecos y lógicos con el pelo, cara a la vista o con visera alzable, adaptados a anime (kit §12).

| Escuela | Casco base | Variantes de semilla |
|---|---|---|
| Gótica | Celada con babera | Cola corta o larga, visera, cresta baja |
| Redonda | Borgoñota (ya hecha) o armet | Cresta simple/triple/ninguna, carrilleras |
| Norteña | Yelmo de bandas con nasal | Nasal o anteojera, borde de piel, alas o cuernos chicos |
| Laminar | Casco abierto con cubrenuca de bandas | 3 a 6 bandas, protecciones de mejillas, penacho |
| Enana | Cerrado con barbote | Barbote alto o bajo, cresta, nasal ancho |

Otros cascos reales que pueden entrar como variante: sombrero de hierro (kettle hat, ala ancha, sin cara cubierta; muy de infantería), bacinete con visera de pico, barbuta (abertura en T).

### 1.7 Catálogo de cabeza (autor: "la borgoñota no tiene que ser la única"; capucha y sombrero de mago también son de la ranura de cabeza)
Propuesta de tipos, por cuánto tapan la cara. Cada escuela o estilo dibuja su versión.

| Tapa | Tipos | Peso |
|---|---|---|
| Nada | Diadema o aro, cinta, bandana, sombrero de mago, sombrero de bardo, capucha | Ligera |
| Poco | Yelmo con nasal, sombrero de hierro, borgoñota, gorro de cuero con orejeras | Ligera o media |
| Media cara | Celada con babera, barbuta con abertura en T o en Y, máscara de media cara (asesino) | Media o pesada |
| Todo | Armet, bacinete con visera de pico, gran yelmo, yelmo enano con barbote | Pesada |
| Fantasía anime | **Yelmo de visera en T estilizada** (cara lisa, ranura en T; la idea "tipo Star Wars" hecha medieval: sale de la barbuta), **yelmo de máscara** (cara de metal con rasgos, tipo samurái o demonio), **yelmo con alas o cuernos** grandes, **corona-yelmo** abierta con picos (Legendario) | Según la pieza |

Los que tapan la cara entera ocultan quién es (ver §7, respuesta 6).

---

## 2. Armadura ligera: estilos del curtidor-sastre

Tela y cuero, sin metal salvo hebillas y remaches chicos. Lo que da identidad es la **capa exterior** (capucha, capa, abrigo, faja) y las **correas y bolsas**. Todos tienen versión masculina y femenina.

| Estilo | Lo que lo define | Ejemplo corto |
|---|---|---|
| **De viaje** | Capa o poncho hasta la cadera, túnica a media pierna, cinturón con bolsas, bufanda, botas altas | *Capa de viaje de lana, semilla 6*: hasta media espalda, broche de cuero, bufanda de dos vueltas; la semilla cambia el largo y si lleva capucha |
| **Cazador con capucha** | **Capucha con esclavina** (capa corta sobre los hombros), jubón de cuero ajustado, brazal de arquero en un solo brazo, carcaj, pantalón con rodilleras de cuero | *Capucha de cazador, semilla 12*: esclavina con ruedo en picos, capucha honda; colores tierra o verde. Ref. `elfa_16` |
| **Ladrón** | Ajustado y oscuro, **muchas correas y bolsitas**, pañuelo que tapa nariz y boca, guantes sin dedos, botas blandas | *Chaleco de ladrón, semilla 3*: cuatro bolsitas en el pecho en diagonal, cuello alto; la semilla mueve las bolsas y las correas |
| **Asesino** | Más estilizado que el ladrón: **mono o ropa negra ceñida**, faja larga que cuelga, máscara de media cara, cuchillos en el muslo, capucha profunda | *Faja de asesino, semilla 21*: dos puntas que cuelgan hasta la rodilla (tela con física), cuchillo cruzado en la espalda. Ref. `elfa_15` |
| **Mago** | **Abrigo largo abierto** o túnica, capa de cuello alto, mangas anchas, bordado de runas en el ruedo, sombrero de punta o capucha; libro al cinto | *Abrigo de mago, semilla 8*: largo a la canilla, abierto desde la cintura, cuello alto rígido; en Raro, runas bordadas en el ruedo |
| **Monje** | Pantalón ancho atado en la canilla, **faja ancha**, chaqueta cruzada sin mangas, **vendas** en manos y antebrazos, cuentas al cuello, sandalias | *Vendas de monje, semilla 1*: de los nudillos al codo, puntas sueltas; la semilla cambia el largo y si cubren el pulgar |
| **Élfico** | Capas finas superpuestas con **tajos**, motivos de hojas o plumas, cuero repujado con vegetales, asimetría, botas altas hasta el muslo | *Faldón élfico, semilla 14*: cinco paños en punta como hojas, el de adelante abierto; en Épico, ribete dorado. Refs. `elfa_12` a `elfa_14` |

Estilos que salen de las referencias (propuestos, a elegir):
- **Bardo o aventurero noble**: jubón de mangas acuchilladas, capa corta de un solo hombro, sombrero con pluma.
- **Sanador o clérigo de campo**: túnica clara con estola, tabardo de tela con un símbolo (ref. el vestido largo del grupo en `grupo_8`).
- **Estratega de abrigo**: abrigo largo blanco con capa corta encima (ref. el personaje de anteojos de `grupo_8`).

---

## 3. Ropa femenina y armadura femenina

### 3.1 Prendas
Valen todas las coberturas, de mucha tela a muy poca (autor, 2026-11-21).

| Prenda | Variantes de semilla |
|---|---|
| **Vestido largo** | Ajustado o suelto, mangas largas o sin mangas, **tajo** en una o dos piernas (élfico) |
| **Vestido corto** | A medio muslo, con corsé o sin él |
| **Falda larga** | Lisa, en capas, abierta adelante sobre short |
| **Falda corta** | Lisa, plisada, en paños (picos) |
| **Short** | Corto o a medio muslo, con cinturón ancho |
| **Top corto / corpiño / corsé** | Con o sin mangas, cuello alto, escote |
| **Blusa o camisola** | Mangas anchas, hombros caídos |
| **Pantimedias** | Opacas, finas, de red |
| **Medias hasta la rodilla** | Lisas, con ribete, con lazo |

Propuesta: sumar **medias hasta el muslo** (con liga o sin ella), que es la prenda más típica del anime con falda corta (el "zettai ryōiki": la franja de muslo entre la falda y la media; la guía de fans habla de proporción falda : muslo : media de 4 : 1 : 2,5). Y **botas altas hasta el muslo** como calzado.

**Ejemplo**: *falda corta plisada de lino, semilla 5*: 12 pliegues, ruedo a un cuarto del muslo, cinturón de cuero con bolsa; con medias hasta el muslo deja la franja.

### 3.2 Arquetipos de armadura femenina
Los cuatro ya aprobados más los que agregan las referencias élficas. Cada uno sirve en ligera, media o pesada cambiando cuánta placa lleva.

| Arquetipo | Qué es | Ref. |
|---|---|---|
| **Vestido con placas** | Corsé o peto + falda larga de tela + escarcelas encima de la falda | `femenina_10` |
| **Falda corta con placas** | Peto + falda corta + grebas altas; muslos al aire | `pesada_4`, `elfa_12` |
| **Ropa corta con placas** | Top o chaqueta corta, short, medias, piezas sueltas | `femenina_6`, `elfa_16` |
| **Completa femenina** | Placa entera con cintura, cadera y pecho modelados, tabardo | `femenina_9` |
| **Mono con placas** (nuevo) | Traje ceñido de cuello a tobillo, placas sueltas en hombros, cadera y canillas | `elfa_15` |
| **Paños largos con placas** (nuevo) | Placas cortas arriba, abiertas en el vientre; **paños largos** de tela adelante y atrás hasta los tobillos | `elfa_14` |
| **Vestido en capas** (nuevo, ligera) | Vestido de capas de tela en punta como plumas, medias oscuras, botas altas | `elfa_13` |

Lo que se repite en todas: **algo largo que contrasta con lo corto** (capa, faldón, paños), **un color de tela fuerte**, ribete claro sobre oscuro, cuello alto, pelaje en cuello o capa.

**Ejemplo**: *peto gótico femenino, semilla 17*: la misma V y estrías del peto masculino de la misma semilla, recortado en corsé con escote; misma defensa.

Propuesta: que cada pieza femenina tenga una **escala de cobertura** de la semilla (de "cubre todo" a "lo mínimo") en vez de un solo recorte, así sale el rango completo que pidió el autor.

---

## 4. Razas

Razas previstas: humanos, elfos, enanos, dracónidos, Cinderos (rojos, cuernos y a veces cola) y semihumanos con orejas y cola de bestia.

- **Enanos**: **sin ropa propia** (corrección del autor del 2026-11-21, reemplaza "ropa enana propia" del encargo). Usan cualquier ropa ajustada a su contextura: la prenda sigue las barras del creador (bajo y ancho). La escuela de herrería enana es otra cosa: la hace un herrero, la usa cualquiera.
- **Semihumanos** (bestias humanoides): **más humanos que animales**. El cuerpo es el humano base sin cambios; lo animal son **agregados** que se pegan encima: orejas de gato, de perro, de zorro…, cola y garras. Así no se toca el cuerpo base ni sus barras, y toda la ropa humana sirve; solo hay que dejar paso a esos agregados.
  - **Garras**: guantes y guanteletes con la **punta de los dedos abierta** (asoman las garras) o con las garras de metal puestas encima en la versión de pelea; los brazales no cambian.
  - **Cola**: abertura con ribete en pantalón, falda y faldón; el faldón y la capa se **parten atrás**. La abertura se corta sola si el personaje tiene cola, no hace falta una prenda aparte.
  - **Orejas de bestia arriba**: capuchas con dos **fundas** con forma de oreja (la oreja queda adentro y se ve la forma) o dos aberturas; elegible por el jugador.
  - **Cascos**: ranuras para las orejas arriba, o las orejas se doblan hacia atrás bajo el casco (como el pelo aplastado de la borgoñota).
- **Elfos**: orejas largas a los costados; capuchas y cascos con **ranura lateral**.
- **Cinderos y dracónidos**: cuernos que pasan por la capucha o el casco con abertura y ribete; cola como los semihumanos.
- **Ejemplo**: *capucha de cazador en una semihumana gato*: la misma capucha de la semilla 12 con dos fundas de oreja arriba; misma receta, el ajuste lo pone el cuerpo.

---

## 5. Ropa civil y ropa de trabajo

Tres familias aparte: **civil**, **trabajo** y **armadura** (decidido). Propuesta de capas: **interior** (camisola, medias, ropa de debajo de la armadura) → **ropa** (civil o de trabajo) → **armadura** encima.

### 5.1 Civil, por posición
| Posición | Hombre | Mujer |
|---|---|---|
| Campesino | Túnica a la rodilla, calzas, capucha corta | Camisola + vestido ceñido (saya) + delantal |
| Ciudadano | Camisa, jubón, chaleco, cinturón | Corpiño, falda larga, blusa |
| Comerciante | Abrigo forrado, sombrero, anillos | Vestido de buena tela, chal |
| Noble | Seda y bordado, capa corta | Vestido largo con bordado, joyas |

**Ejemplo**: *túnica de campesino de lino, semilla 3*: a la rodilla, cuello en V con cordón, remangada; tinte terroso.

### 5.2 Trabajo por oficio (pasivas a cambio de defensa, solo idea)
La ropa de trabajo **ocupa las mismas ranuras que la armadura** y defiende poco; a cambio da una pasiva del oficio. Así ir a talar con armadura o con ropa de leñador es una elección. En la Edad Media la prenda de trabajo constante era el **delantal**, y su color o patrón decía el oficio: sirve como seña visual.

| Oficio | Ropa | Pasiva propuesta (sin números) |
|---|---|---|
| Herrero | Delantal de cuero grueso hasta la rodilla, guantes, antebrazos al aire, pañuelo | Forja más rápido o mejor calidad; aguanta el calor |
| Curtidor-sastre | Delantal con bolsillos, alfiletero en la muñeca | Menos material por pieza |
| Alquimista | Bata larga, guantes, gafas, máscara de tela | Resiste salpicaduras y vapores; destila más |
| Cocinero | Delantal blanco, gorro | Platos con mejor bono |
| Tabernero | Camisa remangada, chaleco, delantal corto | Mejores rumores y propinas |
| Tendero | Chaleco con bolsillos, lentes | Mejor trato al vender |
| Tasador | Guantes blancos, lupa al cuello | Tasación más precisa |
| Recepcionista | Uniforme del gremio | Estima mejor la dificultad |
| Carpintero / leñador | Túnica corta, capucha, cinturón de herramientas | Tala y construye más rápido |
| Minero | Gorro acolchado, rodilleras de cuero, lámpara | Pica más rápido, ve vetas |
| Granjero | Sombrero de paja, blusón | Cosecha más |

**Ejemplo**: *delantal de herrero de cuero, semilla 7*: del pecho a la rodilla, tira al cuello, dos bolsillos; quemaduras en Común, repujado del sello del taller en Raro.

---

## 6. Preguntas abiertas para el autor

1. **Escuelas**: ¿las cinco reglas de arriba van, o alguna escuela debería verse distinta? En particular, ¿la **laminar** con cordones de color tipo oriental te gusta, o preferís bandas lisas más romanas?
2. **Borgoñota**: el casco que ya está hecho, ¿queda como el de la escuela **redonda**, o como casco común de todas?
3. **Media**: ¿te sirve la regla "la media conserva las piezas que identifican la escuela y el resto es cuero"?
4. **Rareza**: ¿la tabla de ornamentos (de nada a runas que brillan) va?
5. **Ligera**: ¿sumamos bardo, sanador y estratega de abrigo? ¿Falta algún estilo (pirata, nómada del desierto, samurái errante)?
6. **Ladrón y asesino**: ¿dos estilos aparte o uno solo con variantes?
7. **Femenina**: ¿sumamos **medias hasta el muslo** y **botas hasta el muslo**? ¿Y la escala de cobertura por semilla en vez de un recorte fijo?
8. **Nuevos arquetipos**: mono con placas, paños largos con placas, vestido en capas: ¿entran?
9. **Semihumanos**: orejas en la capucha, ¿con fundas, con aberturas o que el jugador elija? ¿Qué orejas y colas entran de inicio (gato, perro, zorro, lobo, conejo)? ¿Las garras se ven siempre o salen solo al pelear?
10. **Capas de ropa**: ¿interior → ropa → armadura? ¿Las medias van en la capa interior (sin ranura propia)?
11. **Trabajo**: ¿la pasiva va por pieza o solo con el conjunto completo del oficio? ¿Ocupa las ranuras de armadura (como propongo) o va debajo?
12. **Civil**: ¿la ropa civil da algo (felicidad, trato con NPC, entrar a lugares) o es solo aspecto?
13. **Por dónde empezar**: después del kit pesado, ¿la media de la misma escuela, un estilo ligero (cazador con capucha) o la ropa civil?

---

## Fuentes

Referencias del autor: `docs/investigacion/referencias_armaduras/` (pesada_1 a 5, femenina_6, 7, 9 y 10, grupo_8, busqueda_11, elfa_12 a 16, femenina_17 a 30, pesada_31).

- **pesada_31** (2026-11-23, el autor: "me encantaría esas variantes de armadura y casco cerrado"): dos caballeros de acero liso sobre ropa negra con capucha. Yelmo cerrado de cimera alta con visera de rejilla (agujeros cuadrados) y ranura de vista; peto liso con arista central; hombreras grandes de una pieza. Variante izquierda: escarcelas largas hasta la canilla sobre tela negra larga, cinturón doble de cuero con bolsa y botas de cuero. Variante derecha: escarcelas de lámina hasta la rodilla, grebas y rodilleras de placa redondas, capa negra larga. Pendiente de proponer como variante del kit pesado.

Internet (consultado el 2026-11-21, sin descargar nada):
- Armadura gótica y estrías: [Gothic plate armour (Wikipedia)](https://en.wikipedia.org/wiki/Gothic_plate_armour), [Maximilian armour (Wikipedia)](https://en.wikipedia.org/wiki/Maximilian_armour), [Fashion in European Armor 1500–1600 (Met)](https://www.metmuseum.org/it/essays/fashion-in-european-armor-1500-1600), [Arms and Armor in Medieval Europe (Met)](https://www.metmuseum.org/toah/hd/arms/hd_arms.htm).
- Laminar y lamelar: [Laminar armour (Wikipedia)](https://en.wikipedia.org/wiki/Laminar_armour), [Lame (armor) (Wikipedia)](https://en.wikipedia.org/wiki/Lame_(armor)), [Lamellar armour (Wikipedia)](https://www.Wikipedia.com/wiki/Lamellar_armor).
- Norteña: [Birka Lamellar Steel Armour (Dark Knight Armoury)](https://www.darkknightarmoury.com/product/Birka-Lamellar-Steel-Armour), [Viking Armor (Les Artisans d'Azure)](https://artisansdazure.com/blogs/portfolio/viking-armor), ["Old Gods" Viking leather armour (ArmStreet)](https://www.armstreet.com/store/armor/viking-leather-body-armor-old-gods).
- Media (brigantina): [Brigandine (Wikipedia)](https://en.wikipedia.org/wiki/Brigandine), [Coat of plates (Wikipedia)](https://Www.Wikipedia.org/wiki/Coat_of_plates), [Coat of Plates, or Brigandine (Met)](https://www.metmuseum.org/art/collection/search/34331).
- Cascos: [Medieval helmet types (TheCollector)](https://www.thecollector.com/medieval-helmet-types), [Great helm (Wikipedia)](https://en.Wikipedia.com/wiki/Great_helm), [Medieval Helmets of the 11th and 12th Centuries (History Hit)](https://www.historyhit.com/medieval-helmets-of-the-11-12-centuries/).
- Élfico y anime: [Elven Princess Archer, outfit references (ArtStation)](https://www.artstation.com/a/47806834), [Nordic Elf Costume (ArtStation)](https://www.artstation.com/a/49155084), [Artistas de Lodoss War sobre elfos oscuros (Siliconera)](https://www.siliconera.com/?p=705446), [Designing Clothes for Characters (Clip Studio)](https://tips.clip-studio.com/en-us/articles/4487). Varios paquetes de ArtStation son pagos o hechos con IA: sirven solo como idea.
- Ladrón, asesino, cazador: [Fantasy Thief reference pack (ArtStation)](https://www.artstation.com/a/53007433), [Stealth Assassin sprite (itch.io)](https://pompack.itch.io/stealth-assassin-sprite).
- Medias y zettai ryōiki: [Zettai ryōiki (Wikipedia)](https://en.wikipedia.org/wiki/Zettai_ry%C5%8Diki), [What is the Absolute Territory? (Anime News Network)](https://www.animenewsnetwork.com/feature/2017-09-15/what-is-the-absolute-territory/.121207).
- Semihumanos: [Beast Ears (pixiv)](https://dic.pixiv.net/en/a/Beast%20Ears), [Clothing (WikiFur): aberturas para la cola](https://wikifur.com/wiki/Clothing).
- Ropa civil y de trabajo: [A Guide to Medieval Fashion Design (Clip Studio)](https://tips.clip-studio.com/en-us/articles/4406), [Aprons (Rosalie Gilbert)](https://rosaliegilbert.com/aprons.html), [Clothes in Medieval England (World History)](https://www.worldhistory.org/article/1248/clothes-in-medieval-england/), [Peasant Costume (Encyclopedia.com)](https://encyclopedia.com/humanities/culture-magazines/peasant-costume).

---

## 7. Respuestas del autor (2026-11-21)

Las preguntas de la §6 quedaron contestadas así (anotado en `DECISIONES.md`, fila «Catálogo de ropa y armadura: respuestas del autor»):

1. **Escuelas**: las cinco reglas van; que se diferencien. La laminar puede llevar cordones de color o bandas lisas: lo eligen el herrero y la semilla.
2. **Cascos**: la borgoñota es un tipo más, no el único. Muchos tipos, con y sin la cara a la vista, chicos y pesados según la categoría; capucha y sombrero de mago son de la ranura de cabeza. Más estilos anime (ejemplo del autor: un casco "tipo Star Wars" hecho medieval). Propuesta en §1.7.
3. **Media**: casi todo **cuero pesado**, con las piezas de metal típicas de su escuela.
4. **Rareza**: la tabla va: una legendaria se ve toda adornada, una de hierro común lisa.
5. **Ligera**: se suman bardo (sombrero de bardo, ropa inflada tipo pierrot, mangas acuchilladas), sanador y estratega de abrigo. El sanador comparte mucha ropa con el mago; la que da pasivas de curación tira a ropa de iglesia, pero **no todos los sanadores son clérigos**: hay sanadores góticos, con vestido y otros.
6. **Ladrón y asesino**: un solo estilo; el asesino es una subclase (bifurcación) y su ropa suma decoración de asesino (frascos de veneno, cuchillas). **Taparse la cara**: cualquier clase puede usar la tela en la boca; con capucha o casco que tape la cara, **se oculta el nombre**.
7. **Piernas y pies separados**: pantalón o falda por un lado, botas por otro. **No hay ranura de medias**: el calzado ya trae sus medias (unas botas con medias largas, otras sin). Medias y botas hasta el muslo entran.
8. **Arquetipos**: entran los tres nuevos, y más si salen.
9. **Semihumanos**: el jugador elige si la capucha muestra o esconde las orejas (así un bandido puede ocultar su raza). Los **cuernos no se pueden esconder**. Las **garras se ven siempre**: que se note la raza. (Ver dudas abajo.)
10. **Dos pestañas en el inventario: Armadura y Civil.** La ropa civil va debajo y las piezas de armadura encima de cualquier cosa; se mezcla libre (falda civil con brazales, medias civiles con grebas). Para combate hay una **ropa civil básica de combate** (camisa negra ajustada y pantalón negro) que combina con la armadura. Las medias también pueden venir con la ropa civil.
11. **Ropa de trabajo**: un **conjunto entero** (un solo ítem, de la pestaña Civil), con variaciones menores. La pasiva vale solo con el conjunto y mientras se trabaja de ese oficio. Encima se pueden poner piezas de armadura **menos torso y piernas** (casco y brazos sí).
12. **Ropa civil = aspecto**: no da bonos. Es el aspecto en la ciudad y debajo de la armadura (concursos de belleza y eventos de rol). Tiene que haber muchísima variedad, con agregados cada tanto, y **los sastres jugadores la crean con semillas**. **Registro de diseño**: quien descubre una semilla poco común puede registrarla **pagando**; desde ahí se ve como diseño de ese creador. Vale para ropa y armadura, pero no para lo común (una de hierro común no se registra): solo lo que se aparta mucho de lo común.
13. **Orden**: kit pesado → media → ligera → civil (vestidos, tops, pantalones largos y cortos; no solo pantalón y remera) → trabajo.

**Dudas que quedan** (para la próxima):
- Respuesta 9: ¿esconder las orejas en la capucha tiene un costo (se oye o se orienta peor)? ¿Qué orejas y colas hay de entrada?
- Respuesta 12: ¿cuánto cuesta registrar un diseño y quién mide si "se aparta mucho de lo común" (la rareza, una medida del generador)?
- Respuesta 6: ¿ocultar el nombre afecta el karma o los carteles de "se busca"?
- Ranuras: ¿quedan cabeza, torso, brazos, piernas y pies (cinco de armadura) más el conjunto civil?

---

## 8. Segunda tanda de respuestas (2026-11-21)

- **Orejas**: la capucha **no esconde** las orejas; quedan a la vista siempre (reemplaza la respuesta 9 de §7).
- **Registro de diseño = licencia exclusiva**: quien registra una semilla es el **único que puede fabricarla y venderla**. Puede **vender licencias** para que otros también la fabriquen. Sirve para los uniformes de gremio: si el diseño fuera público, cualquiera se haría el uniforme y se infiltraría; así tendría que robar una pieza.
- **Qué se puede registrar**: lo **Raro o superior**. Común y Poco común son casi todas iguales (armaduras medievales típicas) y no se registran; las raras y épicas tienen tantas variaciones que ya son diseños propios. Esto cierra "quién mide si se aparta de lo común": lo mide la rareza.
- **Nombre oculto**: no afecta el karma ni los carteles (el cartel lleva la cara y el apodo de la Corona).
- **Presentarse** (corregido por el autor): no hay recuadro para escribir. Uno se presenta hablando, por voz o por chat. El otro abre un **mini perfil** tuyo y anota el nombre que quiera (el que dijiste, un apodo gracioso, "Juan sospechoso"); esa nota es lo que ve sobre tu cabeza. Si se olvida, te lo vuelve a preguntar él, en el juego.
- **Qué tapa el nombre**, aun para quien te conoce:

| Lleva | Se ve el nombre |
|---|---|
| Nada | A la distancia normal |
| Solo capucha | Acercándose bastante |
| Solo cubrecara | Acercándose mucho |
| Capucha y cubrecara | Nunca, aunque se acerque |

- **Ranuras (cinco)**, las mismas en las pestañas Armadura y Civil: **cabeza**, **guantes** (brazos), **camisa** (torso; en armadura es el peto), **pantalón** y **botas**.
- **Vestidos y conjuntos largos**: van en la ranura de camisa y su falda tapa la de pantalón.

**Dudas que quedan:**
1. **Vestidos**: propongo que el vestido **ocupe camisa y pantalón** (si el pantalón quedara libre, un pantalón largo atravesaría la falda), y que la semilla pueda traer el short o la pantimedia abajo como parte del vestido. ¿Va?
2. ~~Cubrecara~~: **resuelto**, es un **accesorio** (ranura de accesorios), combinable con cualquier pieza de cabeza. Falta: ¿un casco cerrado cuenta como capucha y cubrecara juntos?

**Resuelto después** (autor, 2026-11-21):
- **Casco cerrado**: lleva una marca de **cerrado** y cuenta como capucha y cubrecara juntos: no se te identifica aunque se acerquen.
- **Vestido**: ocupa **camisa y pantalón**. Cada vestido trae un short abajo o no; si no, debajo solo hay ropa interior.
- **Medias**: van con las **botas**, no con la ropa (si no, la ropa tomaría camisa, pantalón y botas). Al ponerse unas botas se elige si llevan medias y cuáles: largas, cortas, hasta el muslo, de colegiala (hasta la rodilla), etc., como en el anime. Reemplaza "las medias también pueden venir con la ropa civil" de §7.
