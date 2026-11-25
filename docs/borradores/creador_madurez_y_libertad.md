# Creador de personaje: «Joven ↔ Madura» y más libertad (borrador, sin aprobar)

Pedido del autor (2026-11-23): no habrá cuerpos separados. El tipo «madura» (y los que vengan) es un **ajuste del mismo editor**: quien parte de joven y sabe mover los controles llega a adulta solo cambiando niveles (ojos, cadera, cintura, muslos, cara…). Además, un botón «Joven ↔ Madura» que lo haga de una vez, y mucha más libertad en el editor (muchos tipos de ojos, etc.) **sin poder deformar el personaje hasta que deje de parecer humano**.

## Principios
1. **Un solo cuerpo, controles finos.** Todo lo que cambia entre joven y madura tiene que poder lograrse a mano con los controles normales. Si un rasgo de «madura» no tiene control propio, se le crea uno.
2. **La edad es un atajo, no un modelo.** `Madurez` (0 a 100) es un control maestro que *mueve los demás controles* hacia un conjunto de valores probados (preajuste). Después cada uno se puede retocar. No es una clave aparte: no hay doble contabilidad.
3. **Límites por control y por zona.** Cada control tiene un rango máximo ya revisado a ojo (los topes salen de las pruebas en Blender: milímetros de desplazamiento máximo). Además, un tope por zona para las combinaciones (cadera + glúteos + muslo no pasan de X de ancho; ojos: altura mínima y tamaño máximo). Lo medimos con una hoja de extremos combinados antes de aprobar.
4. **Misma malla, mismo esqueleto**: todo son claves de forma sobre `humano_f` / `humano_m` (más escala de huesos), así sirven animaciones, pelo y armaduras.

## Lo que ya hay y lo que falta
El creador ya tiene los ids de casi todo, pero `HumanBody.Apply` **ignora** estos: `face_long`, `cheekbones`, `eye_spacing`, `eye_tilt`, `brow_style`, `brow_height`, `nose_length`, `nose_height`, `lips_full`, `mouth_width`, `mouth_height`, `ear_size`. Hoy funcionan: peso, hombros, busto, cintura, vientre, brazos, cadera, muslos, glúteos, cara redonda, mandíbula, mentón, tamaño de ojos, nariz.

| Zona | Control | Claves / método | Estado |
|---|---|---|---|
| Cuerpo | Cadera, Glúteos, Muslos, Cintura, Vientre | `Hips_*`, `Glutes_*`, `Thighs_*`, `Waist_*`, `Belly_Big` | Existen. **Cambio**: rehacer `Hips_Wide` con el perfil nuevo (sin pellizcar la cintura; probado en `femenina_madura.py`) y un tope de muslos más lleno arriba que en la rodilla |
| Cara | Cara larga, Pómulos, Mentón (largo y punta/ancho), Mandíbula (ángulo) | claves nuevas de `femenina_madura.py` (`chin_wide`, `angle`, `cheeks`) | A separar en claves propias |
| Ojos | **Párpado** (abierto ↔ pesado), **Largo** (redondo ↔ rasgado), **Altura**, **Inclinación** (hacia arriba ↔ caída), Separación, Posición vertical, Tamaño | `Blink`/`Fcl_EYE_Sorrow` horneados a medias, escalas por campo de ojo, giro del ojo | Probado en Blender (cara de prueba); falta hacerlas claves sueltas y cablearlas |
| Ojos | **Tipos** (almendrado, redondo, soñoliento, rasgado, caído…) | preajustes de los controles de arriba, como botones | Diseño |
| Cejas | Altura (más bajas = más madura), grosor/arco | baja/sube el material de cejas | Probado (5 mm); falta clave suelta |
| Boca / nariz | Labios, ancho y altura de boca, largo y altura de nariz | escala de la malla de la boca, campos de nariz | A hacer |
| Edad | `Madurez` 0–100 | preajuste: sube cadera, glúteos, muslos, cejas más bajas, párpado, mentón, mandíbula; baja la redondez de la cara | A cablear en `HumanBody`/`GuildBootstrap.Creator` |
| Peinado | sugerido por edad (no obligatorio) | `pelo_ondas` (hecho, de prueba) y un bob con raya | Opcional |

## Cómo se ve en el editor (propuesta)
- Arriba del editor: **Edad: Joven ◄──●──► Madura** y debajo la fila de **Tipo de ojos** (botones con miniatura).
- Los demás controles siguen en sus ramas (Cuerpo, Cara…). Al mover Madurez se mueven las barras a la vista (se ve qué cambió) y siguen siendo editables.
- «Restablecer» por zona. El valor 50 de cada barra sigue siendo el cuerpo base.

## Cómo evitamos «no parece humano»
- Cada clave tiene `MAX_DISP` (mm) medido y un tope por rango: la barra al 100 % nunca pasa de la forma revisada.
- Tope de **zona** (sumas): ancho de cadera ≤ cintura × 1,9; altura de ojo ≥ 55 % del base; tamaño de ojo ≤ 125 %; mentón y mandíbula ≤ valores de la tabla. Si una mezcla pasa el tope, se escala hacia atrás (sin rechazar al jugador).
- Hoja de extremos: renders de las 2^n combinaciones más raras (todo al máximo, todo al mínimo) antes de aprobar cada versión del editor.

## Orden de trabajo propuesto
1. **Blender** (este chat): separar las claves en controles sueltos (ojos ×6, cejas, cara larga, pómulos, mentón punta, boca, nariz) y rehacer `Hips_Wide`; medir `MAX_DISP`; hoja de extremos. FBX de prueba aparte.
2. **Unity** (otro chat, cuando el autor apruebe las claves): mapear ids a claves en `HumanBody.Apply`, topes por zona, `Madurez` como preajuste, tipos de ojos como botones, guardado (`CharacterLook` ya guarda ids → solo nuevos ids; sin subir versión si faltar = valor 50).
3. Después: lo mismo para el hombre (musculoso/nórdico, maduro) como preajustes de las mismas barras.

## Preguntas abiertas
- ¿`Madurez` mueve las barras a la vista (propuesto) o actúa por debajo sin mover nada?
- ¿Tipos de ojos: solo forma (esta propuesta) o también texturas de iris distintas (más trabajo, otra descarga)?
- ¿Los preajustes por edad cambian también el peinado sugerido y la voz/postura (futuro)?
