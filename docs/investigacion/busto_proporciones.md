# Busto: proporciones, gravedad y cómo agrandarlo sin romper el cuerpo ni la armadura

Investigación del 2026-11-23 para rehacer la clave `Bust_Big` de `herramientas/blender/personajes_vroid.py` (el máximo del creador se queda corto para anime). Fuentes al final; las de anatomía son de dibujo realista (Proko y otras): las reglas de anime de la sección 3 son convenciones del estilo, no salen de ellas.

## 1. Dónde se apoya (no cambia con el tamaño)
- El busto **cuelga de la caja torácica** y del pectoral: es una masa sobre la pared del pecho, no dos esferas pegadas. El error clásico es la "esfera atornillada" (Proko: *floating spheres*, *bolted-on*).
- **Base** (la huella sobre el pecho): arriba, en la línea de la axila, unos 2-3 cm bajo la clavícula; abajo, el **pliegue submamario** (pliegue inframamario), unas 6 costillas abajo; adentro, a 1-2 cm del esternón; afuera, hasta la línea de la axila. Al crecer, la base crece poco: crece el volumen que sale de ella.
- **El pezón** queda en el centro del busto, por encima del pliegue. En la figura, la línea de pezones cae más o menos a mitad de camino entre la coronilla y la entrepierna.
- Sigue al hombro: con los brazos arriba sube y el pliegue se suaviza; con los brazos abajo, cae.

## 2. Gravedad según el tamaño
| Tamaño | Forma | Pezón | Pliegue de abajo |
|---|---|---|---|
| Chico | casi media esfera, la gravedad no se nota | centrado, apunta al frente | suave, casi no hay |
| Mediano | gota leve: lo más lleno está debajo del pezón | centro o apenas abajo, al frente y un poco arriba | marcado, sin piel sobre piel |
| Grande | gota: la masa se apoya sobre el pliegue y vuelve a subir hacia él (Proko) | algo bajo el centro, al frente y un poco afuera y abajo | hondo: la parte de abajo toca el torso |

El chico casi no cambia (el autor: «los pequeños no afectan mucho»). En el grande, la gravedad baja la mitad de abajo, y el contorno de arriba queda como una pendiente recta o apenas curva desde la clavícula hasta el pezón.

## 3. Convenciones del anime (lo que diferencia al estilo)
- **Arriba más lleno que en la realidad**: la pendiente de arriba es convexa (redonda) incluso en los grandes. Es lo que se lee "anime" en lugar de "realista".
- Forma limpia y redonda, con un pliegue de abajo claro (una línea de sombra) y poco detalle de piel.
- Los grandes proyectan **adelante y hacia los costados**: el canalillo se cierra (los dos se tocan o casi) y por el costado asoman detrás del brazo.
- Siguen su propio peso al moverse: rebote de arriba abajo al pisar y retraso al arrancar o frenar (ya lo hace `BodyJiggle`: más tamaño, más lento y más amplio).
- Con lencería chica (top de tiras o triángulo) el triángulo marca la curva de arriba y la tira de abajo marca el pliegue: sirve para mirar las proporciones en las hojas.

## 4. Cómo agrandarlo sin romper el cuerpo
Lo que hace hoy la clave: un escalado uniforme alrededor del centro de cada busto (`F["bust"] = peso × (P − c)`, ×0,40 en `Bust_Big`). Sale débil porque el peso de los huesos del busto es parcial, y lo hace crecer parejo en todas las direcciones: en la base también, que es lo que no debería moverse. Propuesta para la clave nueva:
1. **Base fija**: el desplazamiento se desvanece hacia el borde de la huella (pliegue, esternón, axila, clavícula). Si no, crece hacia el cuello y el hombro (deforme).
2. **Proyección adelante**: lo que más crece; máximo en el pezón.
3. **Mitad de abajo**: más volumen abajo y una caída leve (gravedad): el pezón baja 1-2 cm en el máximo y el pliegue baja apenas.
4. **Arriba redondeado** (anime): la curva de arriba sube un poco en convexo, sin trepar hasta la clavícula.
5. **Costados**: crece hacia afuera un poco, adentro casi nada (canalillo cerrado sin cruzarse: medir la separación mínima entre los dos).
6. **Pezón y aureola** con la textura pintada: se estiran con la malla; si se agrandan mucho, achicarlos en el pintado.

## 5. Y la armadura
- Las copas del peto femenino (`peto_placas_f`) llevan su propia `Bust_Big`: hay que **rehacerla a partir de la clave nueva del cuerpo**, con la misma holgura que la copa tiene hoy (kit-armaduras). Si no, la piel atraviesa la copa en el máximo (la hoja `busto_maximo_opciones.png` mostró que hoy la copa crece mucho más que el cuerpo).
- **Brazos**: un busto más grande achica el lugar de los brazos al balancearse (`clear_torso` de la carrera, la guardia con los codos afuera). Medir brazo contra busto en el máximo con la carrera y la guardia, como se hizo con el peto.
- El pelo largo choca con el pecho por esferas de `HairSpring`: mirar que no se hunda en el busto grande.
- Ropa pintada (`PaintedOutfit`): sigue sola a la malla.

## 6. Referencias del autor (2026-11-23): la ropa cambia la forma
Nueve imágenes en `referencias_busto/` (arte anime y de fans: **referencia de forma, no para copiar**). El autor: «depende también la ropa: unas las hacen como duras u "operadas" porque las suben, y otras las dejan más caídas por la gravedad».
- **Sostienen (suben y juntan)**: camisa abierta (02), vestido halter (03), corsé sin tirantes (07, el volumen de arriba asoma sobre el borde), blusa ajustada (08, dos globos altos y firmes), top ajustado (09, comprimido y alto). Redondos, altos, juntos; casi no caen.
- **Dejan caer (gravedad)**: bikini grande (01), bikini de perfil (04, curva de abajo pesada), microbikini (05, bajo y abierto hacia los costados, apoyado sobre el torso), top de tiras (06, pliegue de abajo marcado). Gota, más anchos que el torso en el máximo, pezón más bajo y hacia afuera.
- **Tamaño máximo** (01, 05, 06): cada uno tan ancho como medio torso o más, sobresale de la silueta por los costados, y de perfil proyecta más o menos lo que mide la cabeza de hondo.

## Fuentes
- [Proko, How to Draw Breasts – Form & Motion](https://www.proko.com/course-lesson/how-to-draw-breasts-form-and-motion/notes) (cuelga de la caja torácica, peso hacia abajo y vuelve al pliegue, sigue al hombro)
- [Proko, Common Mistakes of Drawing Breasts](https://www.proko.com/course-lesson/common-mistakes-of-drawing-breasts/notes)
- [Wikipedia, Inframammary fold](https://en.wikipedia.org/wiki/Inframammary_fold)
- [UCLA Health, Breast Anatomy](https://www.uclahealth.org/radiology/breast-anatomy) (pezón sobre el pliegue)
- [Greeble Graphics, breast modeling](https://greeblegraphics.github.io/2body/03breast/breast.htm) (base de ocho puntos en malla)
- [Blender Studio, Realistic Character Workflow](https://studio.blender.org/training/realistic-human-research/chapter/design-blocking-sculpting) (claves correctivas sobre malla base)
