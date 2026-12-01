# Peso del equipo: resistencia y velocidad (propuesta, sin aprobar ni programar)

Pedido del autor, 2026-12-01: un número, el peso del equipo entero, decide cuánta resistencia gastás al dashear y correr, y a qué velocidad corrés y dasheás, para elegir entre defensa y resistencia. Ya existe el peso total del personaje para los empujes.

## Lo que ya hay (leído del código)
- `Loadout.Weight` = armadura + armas. La armadura pesa como el juego entero de la **mayoría** de las piezas (tela 1, cuero 5, malla 12, placas 20 kg): **las mezclas no pesan lo que son**.
- Trote: −0,6 % por kg (`TrotLossPerKg`, piso 70 %). Correr: −0,018 del factor por kg (`RunLossPerKg`). **Ya son continuos.**
- Dash (distancia, duración y costo): **tres escalones** (Ligero < 10 kg, Medio < 20, Pesado): ×1,1 / 1 / 0,75; ×0,9 / 1 / 1,2; ×0,85 / 1 / 1,4.
- Correr gasta 6 de resistencia por segundo, **igual para todos**.
- Empujes: `PlayerKg` = 75 kg de cuerpo fijos + `Loadout.Weight`. La Constitución suma firmeza.
- La Fuerza «peso que podés cargar» está escrita en el diseño y no hace nada.

## Propuesta
1. **Peso del equipo** = suma de cada pieza puesta (kg del juego × parte de la ranura) + armas. Vale para el Jefe y los NPC.
2. **Todo continuo**, con ese número (g):
   - costo del dash = 18 × (0,80 + 0,025·g)
   - distancia del dash = 3,2 m × (1,14 − 0,016·g); duración = 0,32 s × (0,87 + 0,0145·g)
   - correr gasta 5 + 0,18·g por segundo
   - trote y carrera, como hoy
3. **Fuerza**: cada punto por encima de 10 baja 1 % el peso *sentido* (tope 30 %) para resistencia y velocidad, **nunca** para empujes: un fuerte con placas corre mejor y sigue siendo difícil de mover.
4. **Peso total para empujes** = cuerpo + equipo, con el **mismo** número; el cuerpo sale de la altura y la contextura del creador (50 a 100 kg, decisión del 2026-11-17) en vez de 75 fijos.
5. Ligero, Medio y Pesado quedan solo para la animación y las pasivas que los nombran.

| Ejemplo | Peso | Dash cuesta | Dash llega | Correr gasta | Velocidad al correr |
|---|---|---|---|---|---|
| Maga, tela y bastón | 2,7 kg | 15,6 | 3,5 m | 5,5 /s | 96 % |
| Ladrona, cuero y dagas | 7 kg | 17,6 | 3,3 m | 6,3 /s | 89 % |
| Mezcla: peto de placas, resto cuero, espada | 12 kg | 19,9 | 3,0 m | 7,2 /s | 81 % |
| Guerrera, malla y espadón | 15 kg | 21,2 | 2,9 m | 7,7 /s | 77 % |
| Caballera, placas, espada y escudo | 26 kg | 26,1 | 2,3 m | 9,7 /s | 62 % |

Hoy los dash cuestan 15,3 / 15,3 / 18 / 18 / 25,2 en esas filas: la ladrona paga algo más y los extremos quedan casi igual.

**La defensa no sale de esta tabla** (autor, 2026-12-01): no es fija, la da cada pieza (rareza, calidad de su semilla, quién la hizo), como hoy en `GearItem.PhysicalDefence`. Dos armaduras iguales pesan lo mismo y pueden defender distinto. Fijo por el peso: costo, distancia y duración del dash, lo que gasta correr y las velocidades.

## Límite por clase
Lista de pesos que puede llevar cada clase, con un agregado por subclase cuando existan. Guerrero, todas; Tirador, tela y cuero según cada uno. La tabla está en el chat del 2026-12-01.
