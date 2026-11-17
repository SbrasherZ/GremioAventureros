# NPC compañeros que pelean como un jugador (borrador, sin aprobar)

Anotado el 2026-11-17 a partir de lo que dijo el autor tras probar el duelo de la arena (tecla V).

## Lo que pide el autor
- En un jugador, o en cooperativo con pocos amigos, habrá NPC que se unen a la party.
- No deben sentirse como enemigos ni estáticos: siguen al jugador, actúan y pelean como lo haría un jugador. "Que no sean tan idiotas."
- Deben poder hacer todo lo que hace el personaje del jugador: básicos, pesado con lado, paso rápido, parry, cubrirse, y más adelante las habilidades.
- La actitud sí viene de la IA: pericia, memoria de lo que hace el otro, vigor, hábitos.

## Cómo está hoy
Los duelistas de la arena son por dentro un enemigo (`ArenaEnemy` + `EnemyMind`) con cuerpo humano. Usan combos y movimientos de enemigo, no los del jugador; el arma es solo visual y el daño sale del combo por la estadística principal. Fue el camino corto para tener el duelo.

## Propuesta
Separar "qué puede hacer un personaje" (armas, ataques, pesado, paso rápido, guardia, parry, habilidades, con sus números) de "quién lo decide" (teclado y cámara, o la IA). El jugador y los NPC compañeros usan el mismo personaje; solo cambia quién da las órdenes.

- Ventaja: lo que se construya para el jugador sirve para los NPC sin escribirlo dos veces, y el balance entre clases es real.
- Costo: el personaje del jugador hoy está atado al teclado y a la cámara (el lado del pesado se elige con la cámara) y no tiene cuerpo completo animado; el enemigo sí. Es una tanda más grande que las del duelo.
- Momento: junto con las habilidades mínimas (paso 3 del camino a la pre-beta), que ya son "para el jugador y los NPC".

## Falta definir
- Seguir al jugador: distancia, formación, qué hacen fuera de combate.
- Elección de blanco y cuándo ayudan al jugador o a otro compañero.
- Si el jugador les da órdenes y cuáles.
- Si los enemigos humanoides también pasan a usar el personaje compartido.
