# Tela base (propuesta, 2026-11-24, sin aprobar)

Pedido del autor: una tela de referencia para `humano_f` (después `humano_m`) que se ajuste al cuerpo y al busto, tenga su tela animada y no se deforme; de ella salen todas las ropas y las armaduras ligeras (mago, asesino, hechicero, arquero).

## Qué es
Un script `herramientas/blender/tela_base.py` que arma **una** prenda con todo el ajuste resuelto. Cada ropa nueva es una **tabla de cortes y parámetros**, no un ajuste nuevo.

## Tres zonas
1. **Torso y mangas ceñidas**: la piel del cuerpo copiada (receta de la remera, libro §7): mismos pesos que el cuerpo, holgura de 3-4 mm y arrugas. No puede atravesar la piel porque se mueve con los mismos huesos y las mismas claves.
2. **Puente del pecho**: la tela real no se mete entre los senos ni en el pliegue de abajo. Va tensa de un pezón al otro y cae recta bajo el busto. Un parámetro **`ceñido`** (0 a 1) lo regula: 0 = tela que cae (camisa, túnica), 1 = segunda piel (malla de asesina). Las claves `Bust_Small`…`Bust_Max` **se rehacen una por una** con el puente, como la venda. Si solo se copian, al 100 la tela se hunde en el escote.
3. **Lo que cuelga**: un tubo cerrado desde la cadera (receta de la falda corta, §19): una capa, `libre` de 0 a 1, centro colgado de Hips y Cloth en Unity. Las mangas anchas igual, libres desde el codo.

**Pezón**: las claves `Pezon_*` se copian **suavizadas** (la tela marca un bulto algo más ancho, no la forma exacta). En Unity, el peso de esas claves en la prenda y en la piel de abajo es la intensidad oculta de la prenda (0 a 1), así la piel no la atraviesa. Es un cambio chico en `HeavyArmour.SyncShapes`.

## El molde: lo que cambia cada variante
| Parámetro | Valores |
|---|---|
| cuello | redondo, en V, alto, escote |
| manga | sin, corta, larga, ancha (Cloth) |
| largo | corto bajo el busto, cadera, muslo, rodilla, tobillo |
| tajos | costados, frente (alto) |
| ceñido, holgura | 0-1, mm |
| tela | lino, lana, cuero fino (materiales de §16) |
| pezón (oculto) | 0-1 |

**Ejemplos**
- Camisa civil: cuello redondo, manga corta, largo a la cadera, ceñido 0,3, lino, pezón 0,8.
- Túnica de maga: cuello alto, manga ancha desde el codo, largo al tobillo con tajos a los costados, ceñido 0,2, lana, pezón 0,3.
- Asesina: cuello alto, manga larga, corta bajo el busto, ceñido 1, cuero fino, pezón 0.

## Cómo se prueba (criterio de «listo»)
- **Blender**: barra «Busto» en 0, 35, 70 y 100, en pose T, brazos abajo, paso, guardia y sentada. Se mide la piel que asoma (tiene que dar 0 salvo en los bordes), el estiramiento de aristas en el busto (p90) y lo que queda dentro del cuerpo. Una hoja de frente, perfil y tres cuartos.
- **Unity**: la prueba de faldas (`ArmourGalleryTests.Skirts.cs`) copiada para la tela base: caminar, correr y dash a 30, 60 y 144 fps, con 0 partículas dentro de un miembro.

## Orden
1. Base en Blender (cuello redondo, manga larga, largo al muslo con tajos, ceñido 0,3) y una hoja con el busto en 0, 35, 70 y 100. **Te la muestro antes de seguir.**
2. Dos variantes (camisa civil y túnica de maga) para comprobar que el molde sirve.
3. Unity: exportar, Cloth en lo que cuelga, intensidad de pezón y prueba de movimiento.
4. Hombre.

## A decidir por el autor
- ¿Bajo el busto la tela **cae recta** por defecto (y solo las prendas ceñidas marcan el pliegue), o al revés?
