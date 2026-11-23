# Reposos de pie: catálogo para el menú de expresión

Borrador del 2026-11-23, sesión "reposos". **Sin aprobar por el autor y sin probar en Unity.**

Cada reposo es una **postura** de pie (su silueta la distingue de las otras) con un movimiento mínimo encima para que se sienta vivo: respiración, traslado de peso lento con los pies clavados, cabeza y mirada que se detienen y giran rápido, dedos que se acomodan y un gesto chico una vez por bucle. El jugador elige uno en el menú de expresión, filtrado por sexo (idea del autor: menú con vista previa, también para la forma de sentarse y para los gestos).

## Tomas de cada reposo

Un FBX por reposo con tres tomas. Unity las importa con el prefijo del esqueleto: `humano_<m|f>_rig|AN_...`.

| Toma | Qué es | Largo |
|---|---|---|
| `AN_humano_<m\|f>_Idle_<Nombre>_In` | De la pose de pie (la de la caminata y de sentarse) a la postura; si un pie se mueve, da un paso: primero el peso, después levanta, apoya y acomoda la cadera | 20 a 40 fotogramas |
| `AN_humano_<m\|f>_Idle_<Nombre>` | El bucle (fotograma 181 = 1) | 180 fotogramas, 6 s |
| `AN_humano_<m\|f>_Idle_<Nombre>_Out` | La entrada al revés: termina en la pose de pie, desde donde arranca la caminata | igual que `_In` |

Flujo en Unity: pie → `_In` → bucle → (moverse) → `_Out` → caminar. La raíz no se mueve: el paso de entrada corre la cadera unos centímetros dentro del clip, así que va con *Bake Into Pose*.

## Hombre (conjunto gótico)

| Menú | Nombre (acción) | Postura | Gesto del bucle |
|---|---|---|---|
| Firme | `AN_humano_m_Idle_Firme` | Derecho, pies a la anchura de los hombros (un paso de cada pie al entrar), pecho alto, hombros atrás, puños flojos | Hombros atrás y puños que se cierran un momento |
| Brazos cruzados | `AN_humano_m_Idle_Cruzado` | Brazos cruzados delante del pecho, codos afuera, el peso un poco atrás, el mentón alto | Ladea la cabeza y levanta el mentón |
| Manos en la cadera | `AN_humano_m_Idle_Jarras` | Manos en la cintura con los codos afuera, pies abiertos (dos pasos), pecho inflado | Infla el pecho y abre los hombros |
| Pulgares en el cinturón | `AN_humano_m_Idle_Cinturon` | Peso en la pierna derecha, la izquierda floja y adelantada, manos colgando del cinturón | Acomoda los pulgares y se hunde más en la cadera |

## Mujer (falda larga, tacón)

| Menú | Nombre (acción) | Postura | Gesto del bucle |
|---|---|---|---|
| Manos al frente | `AN_humano_f_Idle_Dama` | Pie derecho apenas adelante, rodillas juntas, manos tomadas abajo, delante de la falda | Ladea la cabeza y acomoda los dedos |
| Mano en la cadera | `AN_humano_f_Idle_Cadera` | Peso en la pierna izquierda, mano izquierda en la cintura con el codo afuera, la derecha suelta, la pierna derecha adelante y floja | Saca la cadera y ladea la cabeza |
| Brazos cruzados | `AN_humano_f_Idle_Cruzada` | Brazos cruzados bajo el pecho, el peso en la derecha, cabeza ladeada | Ladea la cabeza al otro lado y tamborilea los dedos |
| Manos atrás | `AN_humano_f_Idle_Espalda` | Manos tomadas a la espalda, pecho afuera, pie derecho adelante apoyado en la punta | Se inclina un poco adelante y vuelve |

## Archivos

- Script: `herramientas/blender/animacion_reposo.py` (libro: `.claude/skills/kit-animaciones/SKILL.md` §10e).
- FBX: `herramientas/blender/salida/Animaciones/reposo_<m|f>/AN_humano_<m|f>_Idle_<Nombre>.fbx` (ignorados por git).
- Videos: `docs/galeria/animacion/reposo_<m|f>_<Nombre>.mp4` y la hoja de cada sexo, `reposo_<m|f>_todos.mp4`.

## Pendiente

- Opinión del autor.
- Probar en Unity: Humanoid, avatar y fundidos `_In`/`_Out` contra la caminata.
- Más posturas por tandas (galerías de posemy.art), por ejemplo, para la mujer: Ambas manos en la cadera, Coqueta y Tímida.
