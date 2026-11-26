# Ropa civil inicial: el uniforme escolar (propuesta, 2026-11-25, sin aprobar)

Pedido del autor: la primera ropa 3D es la ropa con la que uno reencarna. Mujer primero, hombre después; cada prenda es un ítem civil Común que se pone y se saca solo.

## Lo que traen las muestras VRoid (medido en Blender)
- **Mujer** (`AvatarSample_D` y `Sendagaya Shino` son la **misma malla**; cambia la textura, moño naranja o celeste). Hoja `galeria/personajes/ropa_vroid_muestras.png`, filas 1-2.
  - Parte de arriba (`Tops`, 2.065 caras): **no hay camisa bajo el chaleco**. El chaleco es el torso; la camisa existe solo como mangas cortas con puño, cuello y la pechera con botones dentro de la V. Moño aparte (`Accessory`, 214 caras).
  - Falda (`Bottoms`, 700 caras): **unas 30 tiras sueltas** (una por tabla, 9 a 23 caras cada una), del ombligo a medio muslo. Para Cloth no sirve: las tiras se separan (libro §19.3).
  - Zapatos (`Shoes`, 540 caras): mocasines.
- **Hombre**: `Sakurada Fumiriya` trae el mismo uniforme de varón (chaleco en V, camisa de manga corta, corbata, pantalón recto, zapatos). `HairSample_Male` trae un buzo con capucha: no sirve.
- Las texturas VRoid traen sombreado anime pintado: como en la tela base, se cambian por las nuestras.

## Comparado con fotos reales (búsqueda de uniformes japoneses con chaleco, 2026-11-25)
1. Falda: tablas finas y marcadas que se abren abajo, a medio muslo o sobre la rodilla, a la cintura alta; muchas son **escocesas** (gris, verde, azul). VRoid: azul liso.
2. Chaleco: rib en la V, en las sisas y en el ruedo; colores **azul marino, crema o gris**; a veces escudo bordado. VRoid: azul con rib pintado.
3. Camisa: manga corta algo suelta en la punta, cuello de puntas, botones. VRoid: bien.
4. Cuello: moño, lazo largo o corbata. VRoid: moño.
5. Zapatos: mocasín marrón o negro con media blanca o azul a la rodilla.

## Enfoque propuesto (mujer)
| Ítem (Común) | Ranura | Cómo se hace |
|---|---|---|
| **Parte de arriba**: chaleco + mangas y cuello de camisa + moño | camisa | La malla VRoid alineada a `humano_f` con `tela_base.import_source` (hueso por hueso), ajustada a la piel con el ajuste `Dress` (el chaleco es ceñido: bajo el busto `cenido` ~0,3-0,6, a medir) y asentada con la corrida de tela de Blender por clave (`drape` con `slack` 0 y `taut` chico; donde puentea el escote la forma la da la tela). Hace falta un camino sin falda en `tela_base.build` (hoy toma la isla más baja como falda: se llevaría el chaleco); consejo de la sesión de la tela base, 2026-11-25. Cadena `Bust_*` y `Pezon_*` (intensidad oculta 0,3: chaleco de punto encima). Moño = pieza hija rígida (§19, Surface Deform). Material propio: punto con rib (normal) y algodón blanco. |
| **Falda tableada** | pantalón | **Nueva, no la de VRoid**: una capa cerrada con tablas, `libre` y Cloth en Unity (§19), del mismo largo y vuelo que la VRoid. Sale del generador de la falda corta tableada que ya existe (`femenina_faldas.py`, familia A), colgada de la cintura del cuerpo en vez del peto. |
| **Zapatos** (mocasín) | botas | La malla VRoid alineada al pie, pesos de Foot/Toes, planos (sin fila en `HeelBoots`). |

**Para que no se note VRoid** (variantes por semilla, todas Común): falda lisa o escocesa en 3-4 colores; chaleco marino, crema o gris, con o sin escudo; moño, lazo largo o corbata; manga con o sin puño doblado. La forma base queda; cambian telas, colores y la pieza del cuello.

**Medir antes de mostrar** (libro §19-§20): barra Busto 0/35/70/100, cadera, muslos y madura al 100 %; poses T, brazos abajo, paso, guardia y sentada; 0 vértices fijos dentro del cuerpo, estiramiento p90 del frente y piel a la vista en la sisa y el escote.

## Hombre (después)
El de Fumiriya con el mismo método: parte de arriba (chaleco + camisa + corbata), **pantalón** (ítem aparte; recto, sin Cloth) y zapatos. Sin cadena de busto ni pezón.

## Unity (lo que falta, para otra tanda)
Hoy la ropa civil es pintura (`PaintedOutfit`, `GarmentStyles`) y `BossGear.Starter()` solo da la espada. Hace falta: ítems civiles con modelo 3D (FBX en `Resources/`, como el kit pesado), que la pieza tape la piel de abajo, Cloth de la falda con los colisionadores de `HeavyArmour`, y la regla de capas (la armadura manda, DECISIONES 2026-11-25).

## Equipo inicial (diseño a proponer, sin construir)
- El Jefe y todo personaje nuevo **reencarna con el uniforme** (las tres o cuatro prendas, Común) y el arma de su clase. Nada de armadura.
- Con la poca plata del principio se compran **piezas sueltas baratas** en la tienda (túnica de principiante, una pieza de hierro: casco, botas o peto), no el juego completo.
- El uniforme no da defensa (la ropa civil es solo aspecto, DECISIONES 2026-11-21) y sigue debajo de la armadura.
- Abierto para el autor: ¿los NPC del gremio (aventureros nativos del mundo) también usan uniforme, o solo los reencarnados (Jefe, viewers)? Propuesta: solo los reencarnados; los nativos, ropa civil medieval.
