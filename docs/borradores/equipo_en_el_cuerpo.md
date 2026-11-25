# Equipo en el cuerpo: armas guardadas y colgadas (pedido del autor, 2026-11-25, sin hacer)

Lo dictó el autor al ver las planillas de caminar y trotar. Es para otro chat (equipamiento); no tiene que ver con la locomoción.

## Qué pidió
- **Armas guardadas al andar.** Hoy todas las figuras llevan el arma siempre en la mano. Al caminar, trotar y correr fuera de combate van guardadas:
  - **Espadón**: en la espalda. **Espada larga o corta**: en la cintura (vaina).
  - **Dagas** (ladrón): las dos en la cintura, de espaldas, cada una en su funda de cuero.
  - **Libro** (grimorio): colgando de la cintura.
  - **Varita**: en una funda de cuero al costado, como una pistolera.
  - **Orbe**: colgando (de la cintura).
  - El mago con báculo sí puede llevarlo en la mano: «está bien que lo tenga en la mano».
- **Caballero**: agarra mal la espada (se ve en `Juego/Logs/clip_check_caballero_*.png`).
- **Arquero**: el carcaj y el arco en la espalda están mal puestos, «volando» (separados del cuerpo).
- **Báculo**: el autor cree que falta como arma («nos faltó poner como arma»). En el código existe `WeaponFamily.Staff` (tipos `Staff` y `Crook` en `Core/Weapon.cs`), y las planillas del mago ya lo muestran en la mano; falta revisar si el creador, la tienda o los repartos de clase lo ofrecen.

## Visto además en las mismas planillas (sesión de locomoción)
- El **sombrero del mago** flotaba al correr (ya va pegado a la cabeza); caminando queda unos centímetros sobre el pelo.
- Las **cañas de las botas del ladrón** (y lo que vaya en piernas y brazos como pieza aparte) flotan en los tobillos bajo los clips: esas piezas siguen colgadas del esqueleto procedural, no de los huesos. Las de cabeza, torso y cadera ya se pasaron a los huesos (`AdventurerFigure.Build`, junto a la placa de rango); las de piernas y brazos necesitan partirse por hueso (muslo, canilla, brazo, antebrazo).
- La **túnica larga del mago** es rígida y las piernas la atraviesan al trotar y correr (ya anotado en `ESTADO.md` como «vestido largo rígido»).
