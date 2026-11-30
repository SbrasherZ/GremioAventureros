# Preguntas al despertar

Los chats anotan acá, al final, lo que necesita tu respuesta (ver `docs/TURNOS.md`). Cada una con chat, pregunta, recomendación e imagen si es visual.

## encargos (2026-11-27)
1. **Qué se saca de los edificios.** ¿Trigo en algunas granjas (se ve dorado) y «revisar» puertas con probabilidad de botín? Recomendación: sí; el trigo libre y «revisar» solo en lugares abandonados, para que no sea robo.
2. **Rareza de la cripta del mausoleo.** Puse Común 50 %, Poco común 28 %, Rara 14 %, Épica 6 %, Legendaria 2 %. ¿Sirve? Recomendación: dejarlo así y ajustar jugando.
3. **Relieve.** ¿Subir cansa o frena? ¿Tirar desde arriba da más alcance? Recomendación: frena poco (10 %) y sin bono de alcance por ahora.
4. **Encargos de rango E a A.** ¿+50 % de enemigos por rango sobre F? Recomendación: sí como punto de partida.
5. **Carteles de la fortaleza y la cripta.** Ejemplo: «Bandidos en el fuerte de Brezo: cobran peaje desde las murallas viejas». ¿Escribo carteles así para las guaridas? Recomendación: sí.
6. **Números de la pradera y la cripta** (fila en `DECISIONES.md`). Imágenes: `docs/galeria/encargos_pradera.png`, `encargos_criptas.png`.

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
