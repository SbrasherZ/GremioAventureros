# Auditoría de dirección artística — v0.3.1

**Qué se vio**: capturas de `docs/galeria` (casi todas anteriores a la 0.3.x) y renders en Blender de 16 modelos nuevos, sin los materiales finales de Unity.
**Qué no se vio**: el juego en movimiento, la iluminación y los efectos de la 0.3.x. Las notas de calidad son valoraciones subjetivas; los datos técnicos están medidos.

## 1. Diagnóstico

El juego tiene hoy **tres estilos a la vez**:

1. Personajes anime con sombreado plano, muy cuidados.
2. Edificios, suelo y bosque con texturas fotográficas 2K.
3. Mascotas, murallas y criaturas de formas simples, casi de juguete.

Por separado, el primero es bueno y el segundo correcto. Juntos parecen de juegos distintos. Este choque baja la calidad percibida más que cualquier modelo aislado.

**Recomendación**: el personaje manda. Llevar el mundo hacia él: texturas con menos detalle fino, paleta común, sombras compartidas. Rehacer los personajes hacia el realismo sería caro y perdería la identidad isekai.

**Decisión del autor (2026-12-26)**: el juego tendrá un solo estilo dominante para todo. La mezcla actual (internet, Blender y código) se acepta solo como etapa de pre-alfa. Cuál será ese estilo sigue abierto; la recomendación de arriba es del auditor.

**Regla mientras tanto**: no producir ni descargar arte nuevo hasta tener la guía. Cada pieza nueva sin guía es una pieza para rehacer.

El origen no es el problema: algo descargado, modelado o hecho por código puede convivir si comparte sombreado, paleta, nivel de detalle y proporciones. Lo más barato es unificar primero materiales y luz, y rehacer solo las formas que aun así desentonen.

## 2. Por categoría

Escala subjetiva: Alta / Media / Baja. Prioridad según impacto en la imagen del juego.

| Categoría | Calidad | Coherencia | Técnica | Problemas | Mejora | Prioridad |
|---|---|---|---|---|---|---|
| Personajes | Alta | Alta | Pesados | Mucho triángulo en pelo y cuerpo | Versiones de distancia | Media |
| Armaduras | Alta | Alta | Muy pesadas | Texturas y claves de forma en exceso | Comprimir, no rehacer | Alta |
| Cascos | No evaluada en detalle | — | — | Pocas capturas claras | Revisión en juego | Baja |
| Armas | Media-alta | Media | Sin problemas vistos | Las manos fallaban en capturas viejas y mejoraron después | Verificar agarres | Media |
| Escudos | No evaluada en detalle | — | — | Muestra insuficiente | Revisión en juego | Baja |
| Monstruos | Media-baja | Baja | Duendes con esqueleto, aceptables | Aspecto plástico junto a los personajes | Material y silueta comunes | Alta |
| Criaturas (slimes) | Alta | Alta | Simples | — | Usarlos como referencia de estilo | Baja |
| Mascotas nuevas | Baja | Baja | Sin huesos ni animación | Cuerpos de esferas, alas de dragón y grifo como placas planas | Rehacer | Alta |
| Edificios | Media-alta | Media | Correcta | Más realistas que los personajes | Ajuste de material | Media |
| Murallas | Baja | Baja | Correcta | Bloques lisos con escalones simples | Reestructurar | Alta si queda el asedio |
| Escenario (pueblo) | Media | Media | — | Parcelas vacías en círculos | Agrupar y rellenar | Media |
| Bosque | Media | Baja | — | Vegetación escaneada frente a árboles planos en capturas viejas | Un solo tipo de vegetación | Media |
| Mazmorras | Media | Media | — | Cripta muy oscura | Luz de lectura y puntos de interés | Media |
| Objetos del gremio | Media-alta | Media | Buenos | El yunque y el tablón son simples | Correcciones menores | Baja |
| Materiales y texturas | Alta por separado | Baja entre sí | Exceso de peso | Realismo mezclado con anime | Guía de materiales | Alta |
| Iluminación | Media | Media | — | Salón oscuro en capturas | Revisar exposición en juego | Alta |
| Efectos | Solo por código | — | — | No vistos | Comprobación manual | Media |
| Animaciones | Solo capturas | — | — | Mascotas sin clips | Comprobación manual | Media |
| Interfaz | Desigual | Baja | IMGUI | La ventana holográfica azul y dorada es excelente; los paneles F no la usan | Un estilo único | Alta |

## 3. Lo que da identidad

- Personajes, armaduras y variedad de cuerpos.
- La ventana de estado holográfica: es *la* imagen isekai del juego.
- Slimes.
- Mostrador de misiones, altar y salón como lugar propio.

## 4. Prioridades visuales

1. Guía de una página: paleta, contraste, detalle máximo de textura, contorno y tipo de sombra.
2. Un salón de referencia terminado con esa guía, y capturas desde los ojos del jugador.
3. Interfaz holográfica en todos los paneles.
4. Duendes, lobos y mascotas al mismo lenguaje que los personajes.
5. Murallas, solo si el asedio sigue en la próxima alfa.

## 5. Observación de imagen pública

Una parte grande del material de vestimenta es traje de baño, lencería y uniforme escolar. Es decisión del autor, pero conviene verificar las reglas de las plataformas de streaming y tiendas antes de mostrarlo. **Requiere definición explícita**: ningún personaje sexualizado debe parecer menor, y el uniforme escolar merece una revisión particular por ese motivo.
