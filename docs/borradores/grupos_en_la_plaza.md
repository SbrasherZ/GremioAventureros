# Grupos que se arman en la plaza (borrador, 2026-11-20, a confirmar por el autor)

Decidido por la sesión de charlas mientras el autor dormía. Pedido del autor: «que las partys no se formen adelante del mostrador... que la formen en la plaza central... que sean lógicos y traten de agarrar el máximo de party si van a una misión de otro rango, y que recluten en la plaza... que se niegue y ya. Todo en globo también».

## Enfoque
1. El que quiere una mazmorra o un ascenso (el reclutador) va primero a la plaza de piedra y espera en ronda, como en las reuniones.
2. Cupo: si la misión es de un rango más alto que el suyo, o es un ascenso, busca el grupo máximo (4) y no cierra antes mientras queden candidatos sin preguntar. Si no, un cupo al azar de 2 a 4, como hoy.
3. Pregunta de a uno, primero a quien más aprecia, con globos:
   - Reclutador: «¿Te sumas a «Limpiar la cueva», Ana?»
   - Ana, si está ocupada (en misión, comiendo, durmiendo, en otra charla larga) o no puede tomar la misión: «Ahora no puedo, estoy con otra cosa.»
   - Ana, si se lleva mal con alguien del grupo (afinidad −20 o menos): «Paso, con ese no salgo.»
   - Ana, si acepta: «¡Vamos!», y camina a la ronda.
4. Cuando el grupo está completo (o no queda nadie a quien preguntar y ya llega al mínimo), van todos juntos al mostrador y hacen la cola.

## El camino que corta la plaza
El camino de tierra arranca 0,3 m dentro de la plaza de piedra y atraviesa la explanada de adoquines. Arreglo mínimo: que arranque en el borde de la explanada (`GuildBootstrap.Gate.cs`, `MainRoadStartZ` y `RoadStartOverlap`), así la plaza queda toda de piedra. Mover la plaza fuera del eje puerta-portón queda como opción si sigue viéndose mal (toca `Furniture.Town.cs`).
