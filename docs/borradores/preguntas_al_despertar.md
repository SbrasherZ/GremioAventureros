# Preguntas al despertar

Los chats anotan acá, al final, lo que necesita tu respuesta (ver `docs/TURNOS.md`). Cada una con chat, pregunta, recomendación e imagen si es visual.

## encargos (2026-11-27)
1. **Qué se saca de los edificios.** ¿Trigo en algunas granjas (se ve dorado) y «revisar» puertas con probabilidad de botín? Recomendación: sí; el trigo libre y «revisar» solo en lugares abandonados, para que no sea robo.
2. **Rareza de la cripta del mausoleo.** Puse Común 50 %, Poco común 28 %, Rara 14 %, Épica 6 %, Legendaria 2 %. ¿Sirve? Recomendación: dejarlo así y ajustar jugando.
3. **Relieve.** ¿Subir cansa o frena? ¿Tirar desde arriba da más alcance? Recomendación: frena poco (10 %) y sin bono de alcance por ahora.
4. **Encargos de rango E a A.** ¿+50 % de enemigos por rango sobre F? Recomendación: sí como punto de partida.
5. **Carteles de la fortaleza y la cripta.** Ejemplo: «Bandidos en el fuerte de Brezo: cobran peaje desde las murallas viejas». ¿Escribo carteles así para las guaridas? Recomendación: sí.
6. **Números de la pradera y la cripta** (fila en `DECISIONES.md`). Imágenes: `docs/galeria/encargos_pradera.png`, `encargos_criptas.png`.

## sentado (poses sentado en el suelo) — 2026-11-27
- **¿Aprobás la meditación de la mujer (seiza con mudra)?** Imagen: `docs/galeria/animaciones/meditacion_seiza_f.png`. Recomendación: aprobarla; las rodilleras que se abrían las corrige otra sesión (rodilleras). Mientras tanto sigo con la mujer de piernas cruzadas tomándose los tobillos.

## armaduras-busto (2026-11-27, anotado por el coordinador)
Terminado (commit bed6c17), sin trabajo aprobado. ¿Cuáles de estos pendientes querés en la cola?
1. Guardia con busto grande: el brazal cruza el costado del busto (abrir los codos según el busto).
2. Labio con sombra de la media copa entre 55 y 70 de busto.
3. Rareza de `peto_placas_f`.
4. `Knee_L/R` en `femenina_madura_kit.copy_keys`.
5. Probar a mano en el juego venda, pezón y madurez.
Recomendación del coordinador: 1 y 5 primero (son lo que se ve jugando).

## tela-drape (2026-11-27, anotado por el coordinador)
Cerrado en el commit 1200ee3, sin trabajo aprobado. ¿Querés que se haga: pasar las bases del mago a Unity, hornear las runas y probar la capucha con Cloth en Unity? Esperan el corte en Unity del chat tunica-cloth. Recomendación: sí, después de ese corte.

## streamer (2026-11-27)
1. **Sonido mínimo.** ¿Aprobás las 5 descargas CC0 de `docs/borradores/sonido_minimo.md`? Dos músicas tienen la licencia sin verificar: hay que abrir la página antes de bajar. Recomendación: bajar primero los dos paquetes de Kenney y el de hechizos, y elegir música de oído.
2. **Metas de sesión** (`docs/borradores/metas_de_sesion.md`): ¿sale sola en orden y el Jefe la puede saltear, premio chico en monedas y se guarda entre directos? Recomendación: sí a las tres.
3. **Espectador quitado.** Hoy puede volver a `!invocar` al reiniciar el juego. ¿Debe quedar vetado para siempre (se guarda en la partida, con un comando para perdonar)? Recomendación: sí.
4. **Fila del mostrador.** La paciencia crece con la posición: quien entró tercero aguanta 6 min aunque ya esté primero, y la fila espera detrás si estás en el mostrador sin contestar. ¿Al llegar primero le quedan como mucho 2 min? Recomendación: sí.

## mago-raro (vestido de hechicera Raro), 2026-11-27
1. **¿Aprobás la hoja actual de la mujer?** `docs/galeria/personajes/vestido_maga_f.png`: sin mangas sueltas, cinto de 5 cm bajado bajo el pecho y recto con busto 100, tela ceñida con cinto, texturas 2K. Recomiendo sí; queda un detalle chico: el ribete del borde de arriba roza dentro del costado del pecho con busto 70-100.
2. **¿El hombre Raro así?** Sotana larga cerrada de seda de araña con capucha-esclavina caída, ruedo de runas, libro encadenado y puños bordados; sin fan service. Recomiendo sí.
3. **Mangas sueltas como prenda aparte**: ¿guantes largos de seda con el puño de encaje (lo que tenía el vestido), en la ranura de guantes? Recomiendo sí.

## inconsciente (caer y revivir), 2026-11-27
1. **¿En PvP te pueden robar al caer inconsciente?** Respondida (2026-11-27): sí, 25 % del dinero y un objeto, aunque sea una pila. En duelos amistosos no (autor: «No en duelos»).
2. **Cuánto se pierde.** Puse 10 % (redondeado hacia arriba) de una pila de la mochila o de las monedas; nunca equipo puesto. ¿Sirve? Recomendación: dejarlo y ajustar jugando.

## animacion (caída de compañeros y rivales), 2026-11-27
1. **¿Aprobás la muerte y la levantada completa?** Los pies y los 3,2 s ya están aprobados. Ver `docs/galeria/animacion/caida_muerte_antes_despues.mp4` y `docs/galeria/animacion/caida_levantada_pies.mp4`. Recomendación: sí; queda un detalle conocido, la túnica rígida del hechicero no dobla con las rodillas.
- **¿Aprobás a la mujer con piernas cruzadas tomándose los tobillos?** Imagen: `docs/galeria/animaciones/tobillos_f.png` (referencia: PoseMy.Art 5568). Las piernas son las de la meditación del hombre; como el tobillo izquierdo queda escondido bajo el muslo derecho, las dos manos toman las canillas en el cruce, como el maniquí. Recomendación: aprobarla. Sigo con el hombre de piernas cruzadas.

## sentado (2026-11-27, anotado por el coordinador)
Sigue el hombre con piernas cruzadas (candidato PoseMy.Art 5567, apoyado en la mano izquierda mirando arriba; relevo en ESTADO, «Variantes de sentado»). Espera tu sí a la mujer: `docs/galeria/animaciones/tobillos_f.png`. ¿Lo hago? Recomendación: sí, en un chat nuevo, afinando la pose en vivo por MCP.

## rodilleras (2026-11-27)
Rodilleras y coderas ya están en Unity (sin commit). En el juego, la clave del codo da justo lo que pide la fórmula. Quedan dos cosas:
1. **¿Me dejás cerrar Unity un rato para correr en segundo plano `FemaleSitKeysFollowThighs`?** En el editor abierto no termina, ni con 15 minutos (tres faldas de tela cuadro a cuadro); en segundo plano sí terminaba, y el 26 la parte de rodilla pasó. Recomendación: sí, apenas lo cierres; la corro yo.
2. Falla aparte, que no viene de este cambio: `FemaleGuardElbowsOut` encuentra 128 vértices del peto dentro del brazo y acepta como máximo 119 (1199 con las poses del duelo). Recomendación: revisarlo en el chat del peto.

## recursos (2026-11-27)
Construido (commit 9614204): Resistencia, Vigor, maná nuevo, costos ×2,5, flechas y pociones. Los números están en `PENDIENTE_DE_PROBAR.md`. Imagen: `docs/galeria/combate/hud_recursos.png`.
1. **Cómo se consiguen las pociones de maná y vigor.** Solo existe el efecto, con botones de prueba en el panel C. Propuesta sin construir: se fabrican en la Botica como la poción menor (maná: 2 hierbas + 1 flor de luna; vigor: 2 hierbas + 1 gel de slime; precio ×1,5 sobre los insumos), se beben con una tecla (Q) y comparten 20 s de espera. ¿Sirve o cambiás algo?
2. **Segundo Aliento y Respiro.** Los 50 de Segundo Aliento van al Vigor nuevo; Respiro sigue regenerando Resistencia (es general y los lanzadores no usan Vigor). Recomendación: dejarlo.
3. **Descansando.** Duplica también Resistencia y Vigor (16/s) y el maná queda en ×2 de «fuera de combate» (reemplaza el ×4 del 22, por tu fila del 24). «Fuera de combate» = sin Alerta (5 s). Recomendación: dejarlo.
4. **Compañeros y rivales humanos** siguen las mismas reglas (dos barras, maná lento, sin pociones): el Sanador compañero puede quedarse seco. Recomendación: probarlo y, si pasa, subirles la regeneración.
5. **Flechas.** Sin Resistencia no se puede disparar; enemigos y compañeros disparan gratis. Recomendación: dejarlo.
6. **Piso de costo y enfriamiento.** La tabla vieja proponía −50 %; no se puso (dijiste sin topes). Hoy nada los baja desde la ficha. Recomendación: decidirlo cuando exista el primer anillo.
7. **Vida que regenera** (0,5 %/s, 0,15 % en Alerta): seguían «a confirmar». ¿Quedan?

## oficios (2026-11-27)
1. **Especular con la vitrina.** Como la Corona vende recursos sin límite, el Jefe podría comprar barato y vender caro cuando un evento sube el precio. En la tanda 2 solo bloqueo el recurso que la Corona está encargando. ¿Alcanza? Recomendación: sí por ahora (la mochila limita cuánto se acumula); si se abusa, poner un cupo diario.
2. **Mover el mostrador.** Ahora es fijo y gratis; en construcción, elegirlo y hacer clic lo mueve. ¿Está bien? Recomendación: sí.
3. **Precios de la tanda 2.** Libro de Cocinero 2 p, cantimplora 40 c, recursos a 2,5 veces el precio del día (trigo 10 c), cantimploras hasta 3; 1 de cada 4 NPC quiere ser cocinero y compra el libro si tiene el doble del precio. ¿Sirven? Recomendación: dejarlos y ajustar jugando.
4. **Lingotes en la vitrina.** «Recursos» vende todo menos lo fabricado, así que los lingotes y las pociones no están. ¿Querés los lingotes también? Recomendación: no por ahora; así el herrero tendrá a quién venderle.
5. **Efectos ocultos (tanda 3).** Oculto los efectos y el sufijo del nombre solo en armas Raras o mejores sin tasar (las Poco comunes se ven). Los colores del modelo no cambian. ¿Así? Recomendación: sí.
6. **Vender sin tasar a la Corona.** La Corona sigue comprando armas sin tasar a menor precio (regla vieja); la tasación obligatoria vale para el mostrador y las tiendas de NPC, que la pagan solos al gremio. ¿La Corona también debería exigirla? Recomendación: no.
7. **Armaduras en el mostrador.** Pediste vender también armaduras, pero el almacén del gremio todavía solo guarda armas, así que no hay qué poner. Recomendación: sumarlas cuando las armaduras sean un objeto de almacén.

## cinturones (2026-11-27)
Cintos por semilla y ribete hechos en Blender, sin commit. La pregunta 1 de «mago-raro» queda reemplazada por la 1 de acá (el ribete ya no se mete en el pecho).
1. **¿Aprobás el vestido de hechicera con estos cintos?** Hojas en `docs/galeria/personajes/`: `vestido_maga_cintos.png` (los seis estilos, con busto 100), `vestido_maga_f.png` (semilla 0, busto 0/35/70/100) y `vestido_maga_variantes.png` (8 de 400 semillas). Recomendación: sí.
2. **¿Los cintos nuevos también quedan en la túnica Común y en el abrigo?** (`tunica_maga_cintos.png`, `abrigo_mago_cintos.png`). Efecto: la semilla 0 de cada prenda no cambia, las demás dan otra prenda que antes. La cadena dorada quedó disponible también en Común. Recomendación: sí; si la cadena te parece demasiado para Común, la saco de la túnica.
3. **Túnica con busto grande: ¿la ceñimos cuando lleva cinto, como el vestido?** En `tunica_maga_cintos_busto.png` el cinto no choca ni trepa, pero la tela cae recta desde el busto y de perfil se ve ancha (ya pasaba con el cordón y el cinturón de antes). Recomendación: sí, `cenido` 2,5 en toda variante con cinto; cambia la silueta de la túnica que aprobaste.

## civil (2026-11-27)
1. **¿Bajo los 2K que faltan del punto?** «Jersey Melange» y «Cotton Jersey» (Poly Haven, CC0): color y rugosidad 2k. Hoy salen del relieve 2K. Recomendación: solo si de cerca no te convence. Hoja: `docs/galeria/personajes/ropa_interior_antes_despues.png`.
2. **¿Armo los guantes largos de la maga Raro?** (pedido que pasó el chat «mago-raro»: las mangas sueltas salen del vestido, «que sea guantes»). Propuesta: guante de ópera de seda con la mano entera, desde donde empiezan los guantes largos, con puño de encaje arriba y ribete dorado, como tipo nuevo de `GloveCatalog` (ranura de guantes). Referencia: las mangas con puño de encaje de las versiones viejas en `docs/galeria/personajes/vestido_maga_variantes.png`. Recomendación: sí.

## revision (2026-11-27)
1. **Hardcore: ¿se puede esquivar la muerte cerrando el juego?** Cerrar en plena salida equivale a abandonar sin que nadie muera. Recomendación: guardar cada caída en el momento, solo en Hardcore. Informe: `docs/investigacion/revision_codigo_2026-11-27.md`.

## sentado (2026-11-27, hombre apoyado)
1. **¿Aprobás al hombre con piernas cruzadas apoyado atrás en la mano izquierda?** Imagen: `docs/galeria/animaciones/apoyado_m.png` (referencia: PoseMy.Art 5567, sin cojín). Tiene las piernas de su meditación, el torso reclinado atrás y un poco a su izquierda, y mira arriba. La mano derecha descansa sobre el muslo y la canilla: los brazos VRoid no llegan al tobillo junto a la rodilla como el maniquí. Recomendación: aprobarla. Corregido después: la rodillera izquierda se abría (el kit no tenía la clave de rodilla); ahora va con la clave y la rodilla izquierda un poco más abierta (151°): `docs/galeria/animaciones/apoyado_m_rodillera_antes_ahora.png`. **Respondido (2026-11-27): aprobada.**
2. **Meditación del hombre rehecha** (pediste «Sí, rehacela»): la rodillera izquierda ya no se abre (rodilla a 150°); manos y mudra igual que lo aprobado. `docs/galeria/animaciones/meditacion_m_rodillera_antes_ahora.png`. ¿Queda? Recomendación: sí. Lo de fondo es regenerar las piernas góticas del kit (la clave existe desde el 11-26 pero no se exportó). **Respondido (2026-11-27): aprobada.**
3. **La mujer tomándose los tobillos (`tobillos_f`), corregida** (dijiste «Sí, revisala»). Tenía la rodillera vieja del kit, que se inflaba y dejaba ver la malla; ahora usa la rodillera nueva y la pierna izquierda abierta como el hombre (rodillas a 144° y 152°). Separé un poco las manos porque un pulgar se metía en la otra mano. Imágenes: `docs/galeria/animaciones/tobillos_f.png` y `tobillos_f_rodillera_antes_ahora.png`. ¿Queda? Recomendación: sí.
   **Después** (dijiste que los pies atravesaban los muslos): ahora cada pie está en el piso, afuera, como en la referencia; el izquierdo bajo la rodilla derecha. La canilla derecha va encima en el cruce, así que esa rodilla queda más alta (con grebas no entran las dos a la misma altura). Antes/ahora: `tobillos_f_pies_antes_ahora.png`. ¿Queda? **Respondido (2026-11-27): «Sí, queda».**

## encargos, tala (2026-11-27)
1. ¿Dejás la racha de ruido en 60 s y 10 de experiencia de leñador por árbol? Recomiendo probarlos jugando antes de tocar.
2. ¿El Jefe puede entrar solo también a las mazmorras? Hoy piden 2 compañeros; recomiendo dejarlo así hasta ajustar su dificultad.

## oficios, tandas 4 y 5 (2026-11-27)
0. **Sin recepcionista no había pan.** Resuelto: el cocinero pide el trigo en la fila del Mostrador de Tienda.
1. **Cocinero que ya tenía tienda de otra cosa.** Conserva su rubro y nunca pone pan en venta (solo mano a mano). ¿La tienda debería pasar a «Comida»? Recomendación: sí cuando aprende Cocinero.
2. **Cocinar antes que las misiones.** El cocinero NPC con menos de 6 panes y trigo va a la fogata antes que al tablón; con tienda puede repetir hasta llenarla (15). ¿Está bien? Recomendación: dejarlo y mirarlo jugando; si sale poco de misión, que cocine una vez por día.
3. **La caja ya no cobra el pan.** Esa entrada desaparece (el gremio gana solo el margen del trigo y de las cantimploras). ¿Querés un impuesto chico a las ventas? Recomendación: no por ahora.
4. **Cantimplora vacía con la mochila llena.** Va al depósito personal, que hoy no tiene pantalla. Recomendación: sumar esa pantalla cuando se haga el inventario chico.
5. **Compras y ventas en la fila (construidas).** La venta junta todo en un solo pedido, con precio de lista y de a uno por vez. ¿Querés varios en fila o un pedido por recurso? Recomendación: probarlo así primero.

## encargos, pradera (2026-11-28)
1. ¿Quedan los 4 encargos nuevos (rebaño en la loma, molino tomado, carreta volcada, cosecha de lino) y su aspecto? Imagen: `docs/galeria/encargos_pradera_unity.png`. Recomiendo dejarlos. (Subir y tirar desde arriba: sigue la pregunta 3 de «encargos»; hoy no hacen nada.)

## encargos, estilo (2026-11-30)
1. ¿Los personajes anime quedan como están sobre el escenario realista? Recomiendo dejarlos (contraste a propósito, como en muchos juegos de anime) y llevar armas y enemigos al mismo acabado 2K. Imagen: `docs/galeria/encargos_objetos_2k.png`.
2. ¿Paso la espada y el escudo en primera persona y los duendes a texturas escaneadas? Recomiendo sí, en ese orden.

## coord-alfa-6 (2026-12-01)
1. ¿Hydrogen queda como creador de armas y armaduras? Imágenes: `docs/galeria/armas/hacha_hydrogen/`, `docs/galeria/personajes/luchador_rara_hydrogen/`. Recomiendo armas sí; armaduras sí con supervisión (el busto grande le cuesta).
2. ¿El Guerrero pasa a armadura media? El hombre no tiene conjunto todavía. Recomiendo solo la mujer, o esperar al del hombre.

## encargos-mejoras (2026-12-06)
1. **Encargos propios y cartas** (`borradores/cartas_y_encargos_propios.md`): hechas las reglas (Core, 14 pruebas); faltan los menús (pestañas del Jefe, mostrador, mueble buzón). ¿Te sirven los números (paga 40–600 en F y 80–1200 en E, solicitudes 5–20 unidades, 1,8× el valor, 6 días de plazo, 85 % máximo para aventureros)? Recomendación: dejarlos y ajustar jugando.
2. ¿La «calidad» de una solicitud (pieles de buena calidad) se mide por rareza del recurso? Hoy las cartas piden solo unidades. Recomendación: sí, más adelante, cuando haya cuero de varias calidades.

## arquera-humana (2026-12-06)
1. **Arquera con ropa humana, Común**: ¿quedan las 4 semillas humanas (sin hojas, bordes rectos, lazada en la V, tintes de pueblo)? Imágenes: `docs/galeria/personajes/arquera_comun/arquera_humana_semillas.png`, `_b100.png` y `unity_humanas.jpg`. Ya están en Unity, sin commit (`ArcherSetTests` 5/5). Recomiendo sí y commit.
2. **Poco común y hombre**: ¿sirven los bocetos humanos (`docs/galeria/personajes/bocetos/arquera_humana.png`: «Montera», «Cazadora del pueblo», arquero Común y Poco común)? Recomiendo modelarlos junto con los élficos de ese rango.

## commits-revision (2026-12-09)
1. **Carpas del campamento**: desde las carpas de Blender (12-07) los vientos y estacas salen hasta 2,4 m del centro, y `TownTests.HousesAndTentsAreTheSame...` pide que la carpa no pase de 1,6 m (su parcela). Falla desde entonces. ¿Se agranda la parcela, se acortan los vientos (`guy_out` en `herramientas/blender/carpas.py`) o la prueba acepta los vientos? Recomiendo acortar los vientos a ~0,5 m, para que no crucen la carpa vecina.
