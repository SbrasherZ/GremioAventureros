> **Borrador para revisión del autor — 2026-11-17.** Nada de esto está decidido. Todos los números son provisionales.

# Las ocho clases ocultas

Se apoya en DISENO.md (Clases, Habilidades), HABILIDADES.md (recetas, variantes, presupuesto de poder, regla de animación) y `investigacion/clases.md` §5.3 y §6.6 (ocultas abiertas a todos, contadores de conducta, peregrino, título de primero). Las dos ya esbozadas (Espadachín mágico y Sombra) se desarrollan; las otras seis son propuesta.

Contenido:
1. Reglas comunes
2. Cómo se descubren sin guía
3. Las ocho, una por una
4. Resumen comparado
5. Cómo evitar que se vuelvan obligatorias
6. Qué pasa si se deja de cumplir la condición
7. Decisiones para el autor y observaciones

---

## 1. Reglas comunes

- **Una por clase base, híbrida con otra base.** No aparece en el árbol del cristal ni en la ventana de estado hasta desbloquearse.
- **Abierta a todos** (no de un solo portador). Lo único irrepetible es el título **"Primero del reino en …"**, que da prestigio y un cosmético, no poder.
- **Dónde encaja en el árbol** (propuesta): la oculta es una **tercera vía**. Al ascender a D, quien la desbloqueó elige entre sus dos vías normales y la oculta. Más tarde se puede tomar con el cambio de rama del templo (clases.md §6.2). En B la oculta no se divide en dos especializaciones: tiene **una sola forma plena** (3 habilidades propias, como una especialización).
- **Se desbloquea jugando F y E.** Los contadores corren desde el nivel 1; el peregrino aparece desde el tier E. Así se puede tener lista al ascender a D.
- **Mismas reglas que una vía** (HABILIDADES.md §6.2): las cinco habilidades base se transforman en variantes, cada variante cambia de 1 a 3 piezas de la receta y respeta la banda de poder 0,85-1,15. La vía no anima; la forma plena anima una vez.
- **Cada oculta tiene un defecto** explícito: es una alternativa, no una mejora.
- **Contadores de conducta**: datos en el servidor (id, qué cuenta, umbral). Agregar una oculta nueva no exige código nuevo si sus contadores ya existen.

---

## 2. Cómo se descubren sin guía

Tres capas, de más vaga a más concreta. Ninguna dice la condición exacta.

1. **Señales en la ventana de estado.** Al cruzar el 50 % de un contador, aparece una línea en la ventana de estado, sin explicación: *"Tu filo recuerda el calor de la magia."* Al 100 %, otra: *"Algo en ti ha cambiado. Alguien lo notará."*
2. **Rumores de taberna.** Las tabernas (del gremio y de jugadores con oficio de tabernero) generan rumores al azar con pistas parciales: *"Dicen que en el norte hubo un caballero que nunca abandonó su estandarte."* Cada rumor apunta a una oculta y a uno de sus contadores.
3. **El peregrino.** Cuando se cumplen **todos** los contadores de una oculta y el personaje es de tier E o más, un NPC peregrino aparece en el gremio (una vez por día de juego, en la taberna). Reconoce al personaje y le ofrece un **Peregrinaje**: una cadena corta de 2 o 3 misiones. Al completarla, la oculta queda desbloqueada.

Por qué así: el jugador que juega de cierta forma la encuentra sin buscarla (SLF: "tu forma de jugar decide"); el que la busca tiene pistas en la taberna; la comunidad descubre y comparte (contenido de stream: "¿qué hizo para que le apareciera el peregrino?").

**Viewers del chat**: sus NPC también llevan contadores simulados. Con poca probabilidad, el NPC de un viewer puede recibir al peregrino. Es un momento de stream barato ("¡el NPC de tal se volvió Sombra!").

---

## 3. Las ocho

Para cada una: fantasía, condición, peregrinaje, mecánica propia, las cinco variantes, defecto, rol y costo de animación. Variantes en el formato de HABILIDADES.md §6.2 (solo los cambios respecto de la base).

### 3.1 Espadachín mágico — Guerrero × Hechicero

**Fantasía**: el guerrero que enciende su arma. El filo arde, se congela o chisporrotea según lo que elija.

**Condición** (todas):
- 400 enemigos derrotados con un golpe cuerpo a cuerpo de elemento (arma con efecto elemental).
- Aplicar Quemadura, Congelación y Electrocución con armas cuerpo a cuerpo, 30 veces cada una.
- Tener al menos 10 puntos asignados en Inteligencia.

**Peregrinaje**: llevar al peregrino un gel ígneo, uno helado y uno chispeante; después, una mazmorra con tres altares (puzle simple) y un jefe que cambia de elemento.

**Mecánica — Imbuir**: maná como segundo recurso. El arma se imbuye con un elemento elegido fuera de la mazmorra (fuego, hielo o rayo); varias variantes usan ese elemento.

| Base | Variante |
|---|---|
| Tajo Ancho | **Tajo Encendido**: elemento del imbuido; su estado reemplaza a Sangrado |
| Embestida de Hombro | **Embestida Centella**: elemento rayo, Electrocución al llegar; cuesta 10 maná + 10 vigor |
| Aliento de Guerra | **Filo Imbuido**: 12 s en que los básicos aplican el estado del imbuido; recurso maná; sin Fortaleza |
| Golpe Quebrantador | **Quiebre Elemental**: condición objetivo con estado elemental: consume el estado, +80 % |
| Remolino de Acero | **Remolino Elemental**: deja una zona del elemento 3 s (persistencia); un solo giro |

**Defecto**: −10 % daño físico; contra enemigos que resisten su elemento pierde mucho (no puede cambiar de elemento dentro de la mazmorra). Necesita repartir puntos entre Fuerza o Destreza e Inteligencia.

**Rol en un grupo de 4**: daño cuerpo a cuerpo que explota debilidades elementales; con un Hechicero cierra la reacción "congelado + golpe fuerte".

**Animación**: 0 clips nuevos (imbuir usa "alzar el arma" del Guerrero). Estela de arma teñida por elemento, del catálogo.

### 3.2 Abanderado — Caballero × Sanador (Heraldo)

**Fantasía**: el caballero que porta el estandarte de su reino. Donde lo planta, el grupo resiste. Es la oculta del **juramento**.

**Condición** (todas):
- Hacer el **Juramento al reino** en el templo y mantenerlo 10 días de juego.
- 30 misiones de escolta o defensa completadas (cuentan los desbordes defendidos y las misiones de guerra del lado de su reino).
- Ser blanco de 2000 ataques enemigos mientras su Desafío está activo.

**Peregrinaje**: un mensajero del rey (en lugar del peregrino) le encarga escoltar un estandarte hasta otro gremio del reino.

**Mecánica — Estandarte**: un estandarte generado por código (colores del reino, escudo del gremio, nombre del portador). Algunas variantes lo plantan en el suelo.

| Base | Variante |
|---|---|
| Golpe de Broquel | **Golpe de Broquel Leal**: además limpia Miedo a aliados a 4 m |
| Desafío | **Grito del Estandarte**: provoca y da Guardia menor a aliados a 6 m durante 5 s |
| Postura Férrea | **Plantar Estandarte**: forma colocado, 10 s: aliados a 6 m reciben Guardia + Bendición; el Abanderado no |
| Carga de Escudo | **Carga con Bandera**: al llegar, aliados a 10 m ganan Celeridad 4 s |
| Contragolpe de Escudo | **Represalia del Reino**: al activarse cura 10 % a aliados a 5 m, menos daño |

**Defecto**: −15 % daño propio; sus bonos son para los demás. No puede tomar misiones de guerra contra su reino ni ser miembro de un gremio de otro reino sin romper el juramento (§6).

**Rol**: tanque de apoyo. Cubre parte del Heraldo en grupos sin Sanador de bonos.

**Animación**: **1 clip nuevo** (plantar el estandarte con la mano del arma). El estandarte es un modelo generado por código (asta + tela con colores), barato.

### 3.3 Danzante — Luchador × Hechicero (Bardo)

**Fantasía**: pelea como baila. Su ritmo contagia al grupo.

**Condición** (todas):
- 150 cadenas de 10 o más golpes seguidos sin recibir daño.
- 300 esquives en los últimos 0,2 s de un ataque.
- Bailar (gesto social) en 5 tabernas distintas con al menos 3 personajes mirando (jugadores o NPC).

**Peregrinaje**: una bailarina errante lo reta a una "danza" en la arena (un combate contra ella que solo se gana golpeando a compás) y luego a guiar a un grupo por una mazmorra sin que nadie baje del 50 %.

**Mecánica — Compás**: un pulso visible en la interfaz (unos 100 por minuto). Golpear a compás da ki extra y acumula **Ritmo** (hasta 5); recibir un golpe lo borra.

| Base | Variante |
|---|---|
| Ráfaga de Nudillos | **Ráfaga a Compás**: si los 3 golpes caen a compás, Celeridad menor a aliados a 8 m durante 4 s |
| Paso Fugaz | **Giro**: desplazamiento en círculo alrededor del objetivo, invulnerable; sin daño |
| Palma Rompeolas | **Palma de Cierre**: aturde 1 s; a compás, Fortaleza a aliados a 8 m durante 4 s |
| Barrido Bajo | **Barrido en Rueda**: radio 4 m + empujar, sin aturdir |
| Senda del Puño | **Final de Danza**: consume el Ritmo; daño según Ritmo y Celeridad a todo el grupo 6 s |

**Defecto**: fuera de compás, −15 % daño. El ki se pierde el doble de rápido fuera de combate.

**Rol**: hostigador cuerpo a cuerpo que da bonos; reemplaza en parte al Bardo con su propio cuerpo en primera línea.

**Animación**: **1 clip nuevo** (baile), que además sirve como gesto social para todos los personajes. Giro reutiliza el esquive con la cámara orbitando.

### 3.4 Sombra — Ladrón × Brujo

**Fantasía**: se funde con la oscuridad y aparece donde no debería.

**Condición** (todas):
- 250 enemigos derrotados desde sigilo o por la espalda.
- 20 salas completadas sin que ningún enemigo lo tome como blanco.
- 3 misiones de infiltración sin alarma. Hasta que existan: 10 salas de trampas cruzadas sin activar ninguna.

**Peregrinaje**: robar un objeto de una mazmorra sin matar a nadie; después, encontrar al peregrino, que se esconde en el pueblo.

**Mecánica — Penumbra**: las zonas oscuras de cada sala (luz baja) duplican la duración de su sigilo.

| Base | Variante |
|---|---|
| Puñalada Doble | **Puñalada Umbría**: elemento oscuridad; condición desde sigilo: + Maldición |
| Daga Arrojadiza | **Daga de Sombra**: durante 3 s puede reactivarla para aparecer donde clavó |
| Velo de Humo | **Fundirse**: sigilo 6 s; en penumbra no se rompe con el primer ataque |
| Salto Ventajoso | **Paso de Sombra**: alcance 15 m, solo entre zonas de penumbra |
| Emboscada | **Hoja del Ocaso**: desde sigilo, + Miedo 2 s al objetivo y a los cercanos |

**Defecto**: la luz fuerte (antorchas, fuego, luz de habilidades, aliadas o no) corta su sigilo, y recibe +25 % de daño de luz. Tensión con un Hechicero de fuego en el mismo grupo: algo que hay que hablar.

**Rol**: daño explosivo y explorador: entra primero, marca, abre.

**Animación**: 0 clips nuevos (lanzar, esquive). Efecto de humo oscuro del catálogo.

### 3.5 Centinela — Tirador × Sanador

**Fantasía**: el vigía que protege a los suyos desde lejos. Sus flechas cierran heridas.

**Condición** (todas):
- 150 "rescates": derribar, empujar o interrumpir a un enemigo que estaba atacando a un aliado bajo 30 % de vida.
- 15 mazmorras completas sin que muera ningún miembro del grupo.

**Peregrinaje**: escoltar a un sanador NPC herido de vuelta al gremio; después, una mazmorra donde un aliado NPC debe sobrevivir.

**Mecánica — Flechas de alivio**: maná como segundo recurso. Los disparos marcados sobre aliados curan.

| Base | Variante |
|---|---|
| Disparo Tenso | **Disparo de Relevo**: atraviesa: daño a enemigos, curación 60 % a aliados en la línea |
| Flecha de Impacto | **Flecha Guardiana**: empuja; el aliado más cercano al objetivo gana Guardia 4 s |
| Par de Saetas | **Saetas de Alivio**: marcado sobre aliado: 2 × 50 % de curación; recurso maná |
| Repliegue | **Salto Protector**: salta 8 m hacia un aliado en lugar de hacia atrás |
| Aguacero de Plumas | **Lluvia Serena**: daño a enemigos + Regeneración a aliados 4 s |

**Defecto**: −15 % daño; cura bastante menos que un Sanador.

**Rol**: segundo sanador a distancia; hace posible un grupo sin Sanador sin depender solo de pociones (riesgo 7 de HABILIDADES.md).

**Animación**: 0 clips nuevos; todo es el moveset del arco. Efecto de flecha con otro color.

### 3.6 Rompehechizos — Hechicero × Caballero

**Fantasía**: un mago que no lanza fuego: deshace la magia ajena y protege al grupo de ella.

**Condición** (todas):
- Interrumpir 200 hechizos o preparaciones enemigas.
- Recibir 100 proyectiles mágicos enemigos que iban dirigidos a un aliado (interponerse).
- Completar 10 mazmorras con armadura media o pesada.

**Peregrinaje**: un mago caído en desgracia le pide destruir tres focos de chamanes; después, una mazmorra con un jefe lanzador.

**Mecánica — Barrera**: el bloqueo sostenido con el foco levanta una barrera frontal que solo detiene magia y devuelve maná por cada proyectil absorbido.

| Base | Variante |
|---|---|
| Dardo Ígneo | **Dardo Disipador**: sin elemento; quita un bono del enemigo (limpiar aplicado a un enemigo) |
| Abanico de Escarcha | **Onda Anuladora**: cono; Silencio 2 s, poco daño |
| Rama de Relámpago | **Rayo Cortante**: si interrumpe un hechizo, devuelve 15 maná |
| Orbe Estallante | **Cúpula Quieta**: área 4 m durante 4 s; los proyectiles enemigos que entran se deshacen |
| Lanza de Hielo | **Reflejo**: propio, ventana 1 s: el siguiente hechizo que lo alcanza vuelve a su lanzador |

**Defecto**: −25 % daño respecto del Hechicero; contra enemigos sin magia (lobos, gólems) aporta poco.

**Rol**: protector anti-magia. Muy fuerte en mazmorras con chamanes y en PvP contra lanzadores, flojo en el resto. Situacional a propósito.

**Animación**: 0 clips nuevos (la barrera usa "alzar el foco sostenido" de Lanza de Hielo).

### 3.7 Usurero — Brujo × Ladrón

**Fantasía**: comercia con la vida. Presta la suya a los aliados y la cobra con intereses a los enemigos. Encaja con un juego de economía.

**Condición** (todas):
- Pagar 5000 puntos de vida acumulados como costo de habilidades.
- Drenar 5000 puntos de vida con Sorbo Vital.
- Completar 8 mazmorras con un grupo sin Sanador.

**Peregrinaje**: un prestamista NPC le pide cobrar tres "deudas" (cazar a tres jefes con nombre); después le ofrece un trato.

**Mecánica — Deuda**: marca a un enemigo. Todo el daño que el grupo le hace devuelve un 10 % como vida al Usurero, que la puede prestar a los aliados.

| Base | Variante |
|---|---|
| Saeta Umbría | **Saeta de Cobro**: contra un endeudado, cura al Usurero el 20 % del daño |
| Marca del Ocaso | **Pagaré**: Maldición + Deuda 10 s |
| Sorbo Vital | **Préstamo**: forma aliado: transfiere 15 % de su vida a un aliado, que recibe ×1,5 |
| Charco de Penumbra | **Embargo**: zona; los enemigos dentro pierden un bono por segundo |
| Precio de Sangre | **Liquidación**: consume la Deuda de todos los enemigos; daño según lo cobrado |

**Defecto**: recibe −20 % de curación de otros; bajo 20 % de vida no puede prestar.

**Rol**: sanador de riesgo para grupos sin Sanador; muy fuerte si el grupo concentra daño en un objetivo.

**Animación**: 0 clips nuevos (aferrar, lanzar, plantar).

### 3.8 Velador — Sanador × Brujo

**Fantasía**: el guardián del umbral. Sostiene a los moribundos entre la vida y la muerte. Conecta con el muro de caídos.

**Condición** (todas):
- Estar a menos de 15 m de 20 aliados en el momento en que caen.
- Recuperar el equipo de 5 caídos (misión de rescate, ver `mazmorras_y_misiones.md` §7.6).
- Dejar una vela en el muro de caídos del gremio en 10 días de juego distintos.

**Peregrinaje**: una anciana que cuida el muro le pide acompañar a un aventurero NPC moribundo en su última misión.

**Mecánica — Umbral**: no revive (HABILIDADES.md, decisión 6). Un aliado que recibe un golpe mortal mientras tiene la marca del Velador queda **en Umbral** 6 s con 1 de vida: si recibe una curación de al menos 30 %, vuelve; si no, cae.

| Base | Variante |
|---|---|
| Toque de Alivio | **Toque del Umbral**: +50 % curación a aliados bajo 25 %; −30 % a los que están sobre 80 % |
| Chispa de Alba | **Chispa Crepuscular**: elemento oscuridad + Maldición 3 s |
| Manto Sereno | **Velo de Vela**: limpiar + marca de Umbral 6 s |
| Círculo de Alivio | **Círculo de Velas**: aliados dentro no bajan de 1 de vida durante 2 s, después curación |
| Socorro Inmediato | **Último Aliento**: contra un aliado en Umbral, curación 280 % + Escudo |

**Defecto**: −20 % de curación general. Si el Velador cae, todos los aliados en Umbral caen con él.

**Rol**: sanador de emergencias. Brilla en mazmorras duras y misiones de ascenso; flojo en el desgaste largo.

**Animación**: 0 clips nuevos. Efecto de vela del catálogo.

---

## 4. Resumen comparado

| Base | Oculta | Híbrida con | Condición clave | Defecto | Rol | Clips nuevos |
|---|---|---|---|---|---|---|
| Guerrero | Espadachín mágico | Hechicero | Golpes elementales + INT | −10 % físico, un elemento por mazmorra | Daño cuerpo a cuerpo elemental | 0 |
| Caballero | Abanderado | Sanador | Juramento + escoltas | −15 % daño propio, atado al reino | Tanque de apoyo | 1 |
| Luchador | Danzante | Hechicero (Bardo) | Cadenas sin daño + bailar en tabernas | −15 % fuera de compás | Hostigador con bonos | 1 (también gesto social) |
| Ladrón | Sombra | Brujo | Muertes desde sigilo + salas sin ser visto | La luz lo delata | Daño explosivo, explorador | 0 |
| Tirador | Centinela | Sanador | Rescates + mazmorras sin muertes | −15 % daño | Sanador secundario a distancia | 0 |
| Hechicero | Rompehechizos | Caballero | Interrupciones + interponerse | −25 % daño; situacional | Anti-magia | 0 |
| Brujo | Usurero | Ladrón | Vida pagada y drenada + grupos sin Sanador | −20 % curación recibida | Sanador de riesgo | 0 |
| Sanador | Velador | Brujo | Presenciar caídas + muro de caídos | −20 % curación | Sanador de emergencias | 0 |

**Costo de animación de las ocho vías ocultas: 2 clips.** Las formas planas en B (una por oculta, regla "la especialización anima una vez") suman como máximo 8 más.

Tres ocultas (Centinela, Usurero, Velador) hacen viable un grupo sin Sanador de formas distintas. Es intencional: es el riesgo 7 de HABILIDADES.md.

---

## 5. Cómo evitar que se vuelvan obligatorias

1. **Misma banda de poder**: sus variantes pasan por la fórmula de HABILIDADES.md (0,85-1,15). No son "la vía mejor", son otra.
2. **Defecto explícito** en cada una, que se nota en el uso normal.
3. **Situacionales**: Rompehechizos es fuerte contra magia y débil contra bestias; Sombra sufre con la luz; Espadachín mágico depende de las resistencias. Ninguna es la mejor en todas las mazmorras.
4. **Costo de oportunidad**: tomar la oculta es renunciar a las dos vías normales y a sus cuatro especializaciones (la oculta tiene una sola forma plena).
5. **Condiciones que no dependen del poder**: se desbloquean por cómo se juega, no por ser más fuerte. Nadie "tiene que" desbloquearla para avanzar.
6. **Nada obligatorio en el contenido**: ninguna mazmorra, misión de ascenso ni evento exige una oculta.
7. **Medir**: el tester automático puede comparar éxito por mazmorra de grupos con y sin oculta. Si una supera a su vía normal por más de un 10 %, se ajusta.

---

## 6. Qué pasa si se deja de cumplir la condición

Dos tipos de condición:

| Tipo | Ocultas | Qué pasa si se deja de cumplir |
|---|---|---|
| **De desbloqueo** (se cumple una vez) | Todas menos el Abanderado | Nada. La oculta queda desbloqueada para siempre aunque el jugador cambie de estilo |
| **Continua** (un juramento) | Abanderado | La oculta queda **latente** |

**Abanderado latente**. El juramento se rompe si el personaje:
- se hace miembro de un gremio de otro reino,
- acepta una misión de guerra contra su reino,
- renuncia en el templo.

Efecto:
- El estandarte se apaga (cambia a gris en el modelo y en la placa). Las variantes vuelven a ser las habilidades **base** del Caballero, con su dominio y sellos intactos.
- Recibe el título "Estandarte caído" (visible, sin efecto), contenido de stream y de rol.
- **Rito de reconciliación**: jurar de nuevo (a su reino o al nuevo) en el templo y completar 5 misiones de escolta para ese reino. Al terminar, el estandarte vuelve con los colores del reino jurado.
- Nunca se pierde el progreso: solo queda en pausa.

**Regla general** para futuras ocultas con condición continua: latente, nunca borrada; vuelve a lo base de la clase; recuperación por una misión corta. Así nadie queda atrapado ni pierde horas por un cambio de reino.

---

## 7. Cierre

### Decisiones para el autor
| # | Decisión | Recomendación |
|---|---|---|
| 1 | ¿La oculta es una tercera vía (en D) con una sola forma plena en B? | **Sí.** Mantiene el árbol (base → vía → especialización), cuesta 8 vías y 8 formas plenas en lugar de 16 especializaciones, y el costo de oportunidad evita que sea obligatoria. |
| 2 | Las seis nuevas (Abanderado, Danzante, Centinela, Rompehechizos, Usurero, Velador) | **Aceptar como dirección** y validar recetas con la fórmula antes de implementarlas. |
| 3 | ¿Se puede tomar la oculta más tarde con el cambio de rama del templo? | **Sí.** Nadie pierde la oculta por descubrirla tarde. |
| 4 | ¿Solo el Abanderado tiene condición continua? | **Sí, por ahora.** Una sola oculta con juramento prueba la idea sin multiplicar casos. |
| 5 | ¿Pistas en la ventana de estado y en rumores de taberna? | **Sí.** Descubrimiento sin guía, y la taberna gana peso. |
| 6 | ¿Los NPC de los viewers pueden recibir al peregrino? | **Sí, con baja probabilidad.** Momento de stream sin costo. |
| 7 | Título "Primero del reino en …" | **Sí**, único por reino; solo cosmético. |
| 8 | ¿Contadores que dependen de lo social (bailar en tabernas, velas en el muro)? | **Sí, en una o dos ocultas.** Contenido de stream; vigilar que no se automaticen (ver observaciones). |

### Observaciones
- **Dos híbridas por base de pareja**: Hechicero aparece como pareja de dos (Espadachín mágico, Danzante), igual que Sanador y Brujo. Guerrero, Luchador y Tirador no son pareja de ninguna. No es un problema de juego, pero si se quiere simetría, el Danzante podría pasar a Luchador × Tirador (otro concepto).
- **Superposición con especializaciones**: Abanderado se acerca al Heraldo y al Guardia real; Velador al Clérigo (que revive) y al Mártir; Danzante al Bardo. Las frases distintas existen (regla de DISENO.md), pero conviene revisar cuando se diseñen esas especializaciones.
- **"Limpiar" sobre enemigos**: Dardo Disipador y Embargo usan la pieza limpiar para quitar un **bono** a un enemigo. HABILIDADES.md la definió para quitar un **estado** a un aliado. Es una ampliación del vocabulario, no una pieza nueva, pero hay que aceptarla.
- **Compás del Danzante con latencia**: el pulso debe ser local y el servidor validar con margen (±120 ms). Si no, el Danzante es injugable en conexiones malas.
- **Sombra y la iluminación**: requiere que las salas marquen zonas de penumbra (dato del prefab) y que la luz de habilidades se pueda consultar. Es lógica barata, pero obliga a pensar la luz al hacer salas.
- **Contadores automatizables**: "bailar en 5 tabernas con 3 mirando" o "velas en 10 días" se pueden hacer con personajes del mismo linaje o NPC. Aceptable (es rol), pero los NPC que miran deberían contar solo si están en la taberna por su cuenta.
- **Abanderado y el reino**: depende de las guerras entre reinos (fase posterior). Hasta entonces, el juramento solo se rompe al cambiar de gremio a otro reino o al renunciar.
- **El Velador necesita misiones de rescate** de equipo de caídos, que no existían; se proponen en `mazmorras_y_misiones.md`.
