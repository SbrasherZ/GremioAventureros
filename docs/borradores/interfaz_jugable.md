# Interfaz jugable (pedido del autor, 2026-11-19; construido en los encargos 28 a 34, sin probar a mano: ver ESTADO.md)

Objetivo: que se pueda jugar sin letras por todos lados. Todo con menús.

## Orden propuesto de encargos

1. **Pantalla de carga** al entrar y salir de la mazmorra: telón oscuro con el nombre, «Preparando la mazmorra…» y una barra; se cierra cuando la cueva está armada y pasaron unos cuadros (hoy se ve el cielo celeste y «Compiling shader»).
2. **Menú de pausa (Esc)**: pausa el juego; Continuar, Controles (todas las teclas, en vez de la barra de abajo), Tutorial corto (unas pantallas: atender la recepción, el portón, el pueblo), Opciones (volumen, sensibilidad del mouse), Partida nueva, Salir.
3. **HUD limpio**: arriba, chico, la caja, el día y la hora; fuera la barra de teclas y la lista de la izquierda. Al acercarte a algo, una sola pista: «E: atender», «E: hablar», «E: entrar a la tienda».
4. **Modo desarrollador (F3)**: el registro por pestañas, la lista de aventureros y los números de hoy, en un panel que se abre y cierra y no tapa toda la pantalla.
5. **Recepción jugable, el Jefe es el recepcionista**: partida nueva sin recepcionista. El NPC llega al mostrador con un globo: «Quiero registrarme para Limpiar mazmorra de rango E». E abre una nota grande (pergamino) con:
   - la misión: rango, recompensa, cuánto le queda al gremio;
   - el grupo: quiénes, rango, nivel, armas, hambre;
   - cuánto tardarían, aproximado;
   - el riesgo: probabilidad estimada de éxito, de caer y de morir (con la precisión de tasación del gremio);
   - opciones: **Aprobar**, **Esperar y reclutar uno más** (vuelve a la fila esperando compañero), **Rechazar**. Después se va.
   Sin el Jefe en el mostrador esperan un rato y se van a descansar sin trabajar. Contratar recepcionista: más adelante, con una seña y el jornal (en el modo en línea, un jugador).
6. **Ficha del NPC (E de cerca)**: clase, rango, nivel, plata, hambre, sed, social, qué lleva, casa o tienda, qué hace y su meta.
7. **Comprar en una tienda (E en la puerta)**: lista con precios, elegir y comprar; paga la caja del gremio, la plata al dueño, lo comprado al almacén.

Ya hecho en la misma charla: figura completa hasta 80 m, silueta hasta 160 m.

## Decidido por el autor (2026-11-19)
- **La lista de aventureros y la caja van en un menú del Jefe, interactivo** (no en el registro de desarrollador F3, que es solo para depurar). Desde ahí se ven y se eligen aventureros, la caja, el día.
- **Espera en el mostrador: alrededor de 1 minuto.** Si no hay nadie en la recepción, lo entienden y esperan más. Si el Jefe está ahí y no los atiende, se enojan; a futuro, con enojo acumulado, hay riesgo de que dejen el gremio para siempre y se vayan del mapa.
- Seña de la recepcionista: sin decidir (propuesta 5p).
