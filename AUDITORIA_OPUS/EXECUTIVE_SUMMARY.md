# Resumen ejecutivo — v0.3.1

## Veredicto

**El proyecto vale la pena y no hay que rehacerlo. La 0.3.1 no está lista para publicarse.**

La base (reglas, guardado, personajes, salidas) es buena. Lo agregado de la 0.2.5 a la 0.3.1 se hizo en un día y quedó ancho y poco conectado: premios que se pierden, dinero infinito y bonos que solo existen como texto. Son fallos localizados y con solución clara.

No jugué la partida ni medí rendimiento. Los fallos económicos y del asedio sí los reproduje ejecutando las reglas reales.

## Los cinco problemas principales

1. **El asedio no deja nada.** Al volver al salón se pierden premio, reputación y reparaciones. El bestiario se borra en todas las salidas.
2. **La economía es infinita.** 100 clics el primer día llevan de 500 a 30.168 de cobre y a 5.000 de reputación. Torneo y cocina también regalan dinero.
3. **Un espectador puede romper la partida.** `!pujar 2000000000` crea ese cobre; otra subasta lo desborda a −147 millones.
4. **Se venden efectos que no existen.** Bonos de mascotas (el dragón cuesta 400.000), eventos, licencias, títulos y reflejos de agua. 9 de 24 títulos son imposibles.
5. **Se dio por probado lo que no lo estaba.** La última corrida completa tuvo 38 fallos en 1.461 pruebas y no se repitió para la 0.3.1.

## Atender ya, fuera del juego

- **El disco E: tiene 2 GB libres.**
- **El repositorio de GitHub es público**, con todo el código, los recursos y el correo personal del autor en los commits.
- El primer build de la 0.3.1 se quedó sin memoria. No hay build probado.

## Lo mejor

- La idea: tu comunidad vive dentro de tu gremio.
- Los personajes y armaduras, y la ventana holográfica azul y dorada.
- Reglas separadas del motor y muchas pruebas.
- Guardado con versiones y migraciones.

## Estado por área

| Área | Estado | Motivo |
|---|---|---|
| Idea y potencial creativo | Fuerte | Propia y pensada para streamers |
| Reglas base | Bueno | Separadas y probadas |
| Sistemas de la 0.3.x | Débil | Desconectados o sin límites |
| Economía | Rota | Varias fuentes infinitas |
| Personajes y armaduras | Fuerte | Pesados, pero buenos |
| Mundo, criaturas y mascotas | Desigual | Tres estilos mezclados |
| Interfaz | Desigual | Buen estilo base, paneles nuevos fuera de él |
| Rendimiento | Desconocido | Sin medir |
| Publicación | No lista | Críticos abiertos y sin prueba completa |

## Qué recomiendo

1. No publicar la 0.3.1.
2. Congelar sistemas nuevos.
3. Hacer la Etapa A: subastas, resultado del asedio y bestiario, límites a la economía.
4. Dejar todas las pruebas en verde.
5. Conectar u ocultar cada promesa falsa.
6. Después, unificar el estilo visual y sacar la próxima alfa.

**La v0.3.0 ya publicada tiene estos mismos fallos críticos**: el código de subastas, órdenes del chat, invasión rápida y retorno del jefe es idéntico (comparado en Git). Conviene avisar en sus notas que `!pujar` no debe usarse en directo.

**Arte**: el autor decidió que habrá un solo estilo dominante para todo. Hasta definirlo con una muestra, no conviene producir arte nuevo.

## Decisiones que necesito del autor

- ¿El repositorio debe ser público? Se creó privado el 2026-11-27 y las notas del proyecto piden mantenerlo así.
- ¿Qué se puede borrar o mover del disco E:?
- ¿Se conservan las partidas infladas por los fallos o se avisa que la próxima alfa empieza de cero?
- ¿Cuál es el estilo dominante? Recomiendo el anime de los personajes.
- ¿El altar puede dar armas por encima de Raro en la alfa?
