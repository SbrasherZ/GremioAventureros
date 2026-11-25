# Reposos de pie: catálogo para el menú de expresión

Borrador del 2026-11-23, sesión "reposos". **Sin aprobar por el autor y sin probar en Unity.**

Cada reposo es una **postura** de pie (su silueta la distingue de las otras) con un movimiento mínimo encima para que se sienta vivo: respiración, traslado de peso lento con los pies clavados, cabeza y mirada que derivan despacio con una mirada de costado, dedos que se acomodan y un gesto chico una vez por bucle. El jugador elige uno en el menú de expresión, filtrado por sexo (idea del autor: menú con vista previa, también para la forma de sentarse y para los gestos).

## Tomas de cada reposo

Un FBX por reposo con tres tomas. Unity las importa con el prefijo del esqueleto: `humano_<m|f>_rig|AN_...`.

| Toma | Qué es | Largo |
|---|---|---|
| `AN_humano_<m\|f>_Idle_<Nombre>_In` | De la pose de pie (la de la caminata y de sentarse) a la postura; si un pie se mueve, da un paso: primero el peso, después levanta, apoya y acomoda la cadera | 26 fotogramas (34 con dos pasos: Firme, Manos en la cadera) |
| `AN_humano_<m\|f>_Idle_<Nombre>` | El bucle (fotograma 181 = 1) | 180 fotogramas, 6 s |
| `AN_humano_<m\|f>_Idle_<Nombre>_Out` | La entrada al revés: termina en la pose de pie, desde donde arranca la caminata | igual que `_In` |

Flujo en Unity: pie → `_In` → bucle → (moverse) → `_Out` → caminar. La raíz no se mueve: el paso de entrada corre la cadera unos centímetros dentro del clip, así que va con *Bake Into Pose*.

## Hombre (conjunto gótico)

| Menú | Nombre (acción) | Postura | Gesto del bucle |
|---|---|---|---|
| Firme | `AN_humano_m_Idle_Firme` | Derecho, pies a la anchura de los hombros (un paso de cada pie al entrar), pecho alto, hombros atrás, puños flojos | Hombros atrás y puños que se cierran un momento |
| Brazos cruzados | `AN_humano_m_Idle_Cruzado` | Brazos cruzados delante del pecho, codos afuera, el peso un poco atrás, el mentón alto | Ladea la cabeza y levanta el mentón |
| Manos en la cadera | `AN_humano_m_Idle_Jarras` | Manos en la cintura con los codos afuera, pies abiertos (dos pasos), pecho inflado | Infla el pecho y abre los hombros |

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

## Verificado (2026-11-24, lote v2, en Blender)

Los 15 con la capa viva v2: costuras `_In` → bucle → `_Out` 0,000° y la pose de pie a ≤ 0,11° en los dos extremos; pie de apoyo 0,00 mm; el pie libre se corre 2,5-7 mm al girar sobre la bola en el reacomodo (buscado); ningún salto de más de 15°/fotograma salvo *Mano en la nuca* al entrar (15-17°/fotograma sostenidos durante 5 fotogramas: el brazo sube rápido, sin tirón); muñecas en rango; manos apoyadas en la cintura (*Mano en la cadera*, *Manos en las caderas*, *Coqueta*, *Manos en la cadera* del hombre) con toda la palma. FBX reimportados: 55 / 59 huesos, tres tomas cada uno. Videos con el cuerpo base en Workbench (`docs/galeria/animacion/reposo_<m|f>_<Nombre>.mp4`, `reposo_<m|f>_todos.mp4`).

## Descartado

- **Pulgares en el cinturón** (hombre, `Cinturon`): el autor, 2026-11-23: "las manos están volando, descartala, ni te esfuerces en solucionarla". Quitado del script; sin FBX ni video.

## Tanda 2 (2026-11-24, ajustada mirando en el Blender del autor con el MCP)

| Sexo | Menú | Nombre (acción) | Postura | Gesto del bucle |
|---|---|---|---|---|
| m | En descanso | `AN_humano_m_Idle_Descanso` | Pies abiertos, mentón alto, manos atrás: la izquierda toma el puño derecho (militar). Reemplaza a *Guardaespaldas*: con las manos adelante el brazo entraba 38 mm en el peto gótico | Hombros atrás, mentón arriba |
| m | Pensativo | `AN_humano_m_Idle_Pensativo` | Mano derecha en la barbilla, el antebrazo izquierdo la sostiene bajo el codo, delante del peto; peso en la izquierda | Ladea la cabeza, aprieta la mano |
| m | Mano en la nuca | `AN_humano_m_Idle_Nuca` | Mano izquierda detrás de la cabeza, codo arriba a la altura de la cabeza; la derecha suelta; peso en la derecha | Mira de costado, pecho arriba |
| m | Guardia suelta | `AN_humano_m_Idle_Guardia` | Pie izquierdo adelante, rodillas blandas, tronco girado, puños flojos a la altura del mentón; rebote leve | Baja un poco el puño adelantado |
| f | Manos en las caderas | `AN_humano_f_Idle_Jarras` | Las dos manos en la cintura, pecho afuera | Ladea la cabeza, saca la cadera |
| f | Coqueta | `AN_humano_f_Idle_Coqueta` | Tobillos cruzados (derecho adelante, en punta), índice en el mentón, la otra mano en la cintura | Ladea la cabeza |
| f | Tímida | `AN_humano_f_Idle_Timida` | Puntas adentro, rodillas juntas, hombros arriba, cabeza baja, manos tomadas abajo con los codos adelante | Baja la mirada, aprieta las manos |
| f | Pensativa | `AN_humano_f_Idle_Pensativa` | Como el pensativo, con el peso en la izquierda | Ladea la cabeza, aprieta la mano |

Todas con la capa viva v2 (cuerpo entero), igual que las 7 de la tanda 1, regeneradas.

## Vuelta 3 (2026-11-24, notas del autor sobre los videos v2 de cuerpo base)

Decisión del autor: **las posturas se ajustan al cuerpo base**; con armadura pesada, Unity tendrá que correr la mano afuera (IK por prenda, sin hacer). Cambios (mirados en su Blender con el MCP antes del lote):
- *Mano en la cadera*, *Manos en las caderas*, *Coqueta*: "ni siquiera está apoyando en su cintura o cinturón": la mano se apoyaba en el cinturón y en el cuerpo base flotaba 2-3 cm. Ahora va al frente de la cintura, entre cinturón y peto, dedos hacia el ombligo; palma a 5-7 mm de mediana, dedos a 3-5 mm.
- *Coqueta* y *Pensativa*: "le queda espacio y está en el aire": la mano estaba 5 cm bajo el mentón (*Coqueta*) y 15 cm delante (*Pensativa*). Ahora el índice apoya en el mentón (1 mm), anclado a la cabeza para que la siga en el bucle; muñeca adelante y codo afuera (con el codo abajo el antebrazo atravesaba busto y peto). *Pensativa*: la mano izquierda sostiene el codo derecho.
- *Manos al frente* y *Tímida*: "se ve deforme el brazo": las manos despejaban el peto y quedaban 8-12 cm delante de la panza. Ahora apoyadas en el cuerpo (abajo al frente / sobre la panza). Con la falda larga, en *Manos al frente* los dedos entran 3 cm en las solapas (que las empuje el Cloth).
- *Manos atrás*: "un brazo está más torcido que el otro": manos simétricas y apoyadas; los codos ya estaban a ±6 mm (la vista "frente" del video está girada 8°).
- *En descanso* (hombre): "está todo deforme": manos 10 cm detrás de la espalda (despejaban el peto gótico), hombros tirados atrás. Ahora sobre la cadera de atrás, en la piel. Segunda nota, "mirá el brazo cómo se dobla mal": la mano izquierda cruzaba la espalda para tomar el puño derecho → manos al centro, palmas hacia atrás, en espejo (posición de descanso militar).
- Por la misma causa, sin nota del autor: *Pensativo* (hombre), el puño a 44 mm del mentón → nudillos en el mentón; *Manos en la cadera* (hombre), manos sobre el costado del peto, a 5 cm de la piel → sobre la cadera, en la piel (`rest_on="skin"`).
- *Brazos cruzados* (los dos): cruzados sobre el peto, sin él flotaban 5-8 cm delante del pecho o la panza. Ahora 3,5-4 cm más cerca y despejados piel contra piel (`rest_on="skin"`, que también vale para el despeje); la mujer, bajo el busto.
- **Muslo por la falda larga** (*Mano en la cadera* y las de pierna libre adelantada): no se arregla desde la pose. Pasado a la sesión de armaduras (`falda_larga_v3` necesita una clave chica para la rodilla floja de pie; detalle en la nota compartida `falda_larga_muslo_para_armaduras.md`).

## Reposo de los NPC por personalidad (aprobado por el autor, 2026-11-24)

Peso 1 por reposo; «Normal» (la pose procedural: brazos colgando, respiración, mirada adelante) pesa 4; cada rasgo del NPC (`Narrativa.json`, `Traits`) suma 3 a sus reposos. Sorteo con la semilla del NPC.

| Rasgo | Hombre | Mujer |
|---|---|---|
| loyal, protector | Firme, Guardia | Dama, Jarras |
| proud, braggart, reckless | Jarras, Firme | Jarras, Cadera |
| spiteful, loner | Cruzado | Cruzada |
| knowitall, doomsayer, nostalgic | Pensativo | Pensativa |
| lazy, glutton | Descanso, Nuca | Cadera, Espalda |
| optimist, lucky | Nuca | Coqueta |
| greedy | Jarras | Coqueta, Cadera |
| coward | Guardia | Timida, Espalda |

## Pendiente

- Vuelta 3: aprobada por el autor (2026-11-24, "ahora sii").
- *Brazos cruzados* (mujer) con busto grande: decisión del autor (2026-11-24, `DECISIONES.md`): el busto lo levanta su física (`BodyJiggle`) chocando contra colliders simples en los antebrazos, no una clave por postura. El autor quiere los brazos donde están, levantando el busto ("no bajes los brazos"). Con la v9 al máximo (armada en memoria con la receta de la sesión del busto, proyección 85,3 mm) y colliders de cápsula (antebrazo 32 mm, mano 40 mm), el busto tiene que subir **54 mm el izquierdo** (lo empuja la mano derecha, que cruza por arriba) **y 18 mm el derecho**: más que el tope del rebote (35 mm), que en Unity habría que subir para esta postura. Vista previa en Blender (el hueso `Bust1` se desliza hacia arriba lo justo, con un resorte de 2,6 Hz que lo baja al salir): `docs/galeria/animacion/reposo_f_Cruzada_busto_v9.mp4`. Trabajo de Unity, sin hacer.
  - Segunda vuelta, pedido del autor ("los dos pechos tienen que subir, sube un poquito más los brazos"): brazo izquierdo 3 cm más arriba, mano derecha 1,5 cm más abajo y codo derecho más alto. Ahora empujan parejo: **28 mm el izquierdo y 29,5 mm el derecho**, bajo el tope de 35 mm; el centro de cada pecho sube 24-25 mm. Pasado al reposo de verdad (FBX y video). Para Unity: el busto tiene que **quedarse levantado** mientras los brazos lo sostienen (en la vista previa, cada pecho queda a la altura máxima del bucle desde que se cruzan los brazos); si solo se lo empuja lo justo en cada fotograma, el izquierdo casi no sube hasta el final del bucle.
- Muslo por la falda larga: clave nueva de la sesión de armaduras.
- Probar en Unity: Humanoid, avatar y fundidos `_In`/`_Out` contra la caminata.
- Más posturas por tandas (galerías de posemy.art), por ejemplo, para la mujer: Ambas manos en la cadera, Coqueta y Tímida.
