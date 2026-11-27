# Preguntas al despertar

Los chats anotan acá, al final, lo que necesita tu respuesta (ver `docs/TURNOS.md`). Cada una con chat, pregunta, recomendación e imagen si es visual.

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

## streamer (2026-11-27)
1. **Sonido mínimo.** ¿Aprobás las 5 descargas CC0 de `docs/borradores/sonido_minimo.md`? Dos músicas tienen la licencia sin verificar: hay que abrir la página antes de bajar. Recomendación: bajar primero los dos paquetes de Kenney y el de hechizos, y elegir música de oído.
2. **Metas de sesión** (`docs/borradores/metas_de_sesion.md`): ¿sale sola en orden y el Jefe la puede saltear, premio chico en monedas y se guarda entre directos? Recomendación: sí a las tres.
3. **Espectador quitado.** Hoy puede volver a `!invocar` al reiniciar el juego. ¿Debe quedar vetado para siempre (se guarda en la partida, con un comando para perdonar)? Recomendación: sí.
4. **Fila del mostrador.** La paciencia crece con la posición: quien entró tercero aguanta 6 min aunque ya esté primero, y la fila espera detrás si estás en el mostrador sin contestar. ¿Al llegar primero le quedan como mucho 2 min? Recomendación: sí.

## civil (2026-11-27)
1. **¿Bajo los 2K que faltan del punto?** «Jersey Melange» y «Cotton Jersey» (Poly Haven, CC0): color y rugosidad 2k. Hoy salen del relieve 2K. Recomendación: solo si de cerca no te convence. Hoja: `docs/galeria/personajes/ropa_interior_antes_despues.png`.
2. **¿Armo los guantes largos de la maga Raro?** (pedido que pasó el chat «mago-raro»: las mangas sueltas salen del vestido, «que sea guantes»). Propuesta: guante de ópera de seda con la mano entera, desde donde empiezan los guantes largos, con puño de encaje arriba y ribete dorado, como tipo nuevo de `GloveCatalog` (ranura de guantes). Referencia: las mangas con puño de encaje de las versiones viejas en `docs/galeria/personajes/vestido_maga_variantes.png`. Recomendación: sí.

## oficios, tandas 4 y 5 (2026-11-27)
0. **Sin recepcionista no hay pan (importante).** Una partida nueva no tiene recepcionista: con vos lejos del Mostrador la tienda está cerrada, el cocinero NPC no compra trigo y, si tiene plata, tampoco va a buscarlo; los NPC comen sus 2 panes y después pasan hambre. Probé mandarlo a las granjas con la tienda cerrada: funciona, pero llena la fila de pedidos y rompía 3 pruebas, así que lo deshice. Recomendación: tu pedido de compras en la fila (punto 5) lo resuelve; si querés algo antes, que el cocinero vaya a las granjas solo cuando no haya nadie en la fila.
1. **Cocinero que ya tenía tienda de otra cosa.** Conserva su rubro y nunca pone pan en venta (solo mano a mano). ¿La tienda debería pasar a «Comida»? Recomendación: sí cuando aprende Cocinero.
2. **Cocinar antes que las misiones.** El cocinero NPC con menos de 6 panes y trigo va a la fogata antes que al tablón; con tienda puede repetir hasta llenarla (15). ¿Está bien? Recomendación: dejarlo y mirarlo jugando; si sale poco de misión, que cocine una vez por día.
3. **La caja ya no cobra el pan.** Esa entrada desaparece (el gremio gana solo el margen del trigo y de las cantimploras). ¿Querés un impuesto chico a las ventas? Recomendación: no por ahora.
4. **Cantimplora vacía con la mochila llena.** Va al depósito personal, que hoy no tiene pantalla. Recomendación: sumar esa pantalla cuando se haga el inventario chico.
5. **Compras y ventas en la fila (tu pedido).** ¿Así: «Tobias quiere comprar 3 fardos de trigo por 18 c» · Aceptar / Rechazar, y «Kaede quiere venderte 5 de madera por 20 c» · Aceptar / Rechazar? ¿Con recepcionista contratada los atiende sola? Recomendación: sí a las dos, con el precio de la lista (sin regateo).
