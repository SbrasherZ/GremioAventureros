> **Aprobado por el autor el 2026-11-22** (decisiones 1 a 15 de §9; confirmó además que los lanzadores no pegan mucho con el básico). Anotado en `DECISIONES.md` y reflejado en `DISENO.md`. Falta construirlo, por tandas (§10). Texto siguiente, tal como se aprobó:
>
> **Borrador, segunda versión.** Daño (físico, mágico, curación), armaduras y defensa, y recursos con su regeneración. La primera versión del día (daño = arma + 0,36 × estadística) **se descartó** por pedido del autor; esta recoge sus tres correcciones (§0). Todos los números son propuestas; se afinan probando. Extiende `estadisticas.md` (puntos, topes, crítico, forcejeo, resistencia a estados) y reemplaza §2.3 de `armaduras_y_equipo.md` (defensa). Sin código todavía.

# Estadísticas, daño y defensa

Se apoya en: `estadisticas.md`, `armaduras_y_equipo.md`, `HABILIDADES.md` (§1.2, §5), `Core/Stats.cs`, `Core/Combat.cs`, `Core/Skills.cs`, `Core/Weapon.cs` y `Game/ArenaPlayer.cs`.

## 0. Qué cambió respecto de la primera versión

1. **Regeneración**: el maná y el Vigor regeneran más lento que en mi primera propuesta y que hoy; el maná tiene descanso y pociones; los números salen de tiempos reales de combate (§5).
2. **El arma no escala ni se comprime con el nivel**: cada arma tiene un daño fijo según su metal (que es su rareza); el personaje lo **multiplica** (estadística, pasivas, evoluciones). Se vuelve al multiplicador que ya existe y se descarta «arma + estadística», que achicaba la brecha (§3.2 muestra los números).
3. **Defensa**: porcentaje de reducción con rendimiento decreciente, física y mágica separadas, con los tiers de metal bien distintos (§4).
4. **Brecha de daño al azar por ejemplar**: cada arma sale con un ataque fijo sorteado dentro de un rango propio de su metal (§3.7). Esto reemplaza la compresión `PowerCurve`: el número de la arma ya es el de combate.
5. **Cada metal tiene una sola rareza** (corrección del autor, 2026-11-22): hierro Común, acero Poco común, mitril Raro, oricalco Épico, lunar Legendario, adamantita Mítico. No existe un acero legendario ni un oricalco común: **la rareza de un arma es su metal**. Lo único que varía entre dos armas del mismo metal es el daño dentro de su rango y sus efectos mágicos, que el hierro no tiene (§3.1, §3.7).

## 1. Qué pasa hoy (verificado en el código)

- Daño del golpe = (daño del arma comprimido × `Power` del tipo + `SpellBoost` del orbe) × `MagicBasicFactor` 0,5 si es foco; después `Potency(E) = 0,7 + 0,03·E` multiplica todo (`ArenaPlayer.WithStats`).
- Una habilidad hace `BasePower × %`; `BasePower` es el básico ligero (en magia ya incluye el 0,5). El 100 % de una habilidad física **ya es** un golpe de arma; un 50 % es la mitad por diseño.
- `CombatRules.Power` comprime el arma **solo por su propio daño** (`12 × (daño/12)^0,5` sobre 12), no por el nivel. Daño bruto generado (`Weapon.Generate`): `10 × (1 + 0,5·material) × (1 + 0,4·rareza) × tamaño × calidad`.
- **No hay defensa del jugador en el combate**: `Armour` solo es `Cloth/Leather/Plate` y da peso; la reducción de 17/26/36 % existe solo en `StatTests` para comparar clases. Los enemigos `Armoured` tienen un 80 % fijo de frente y un ×0,8 a los tajos (`ArmouredSlash`).
- Vigor regenera 42/s y maná 12,5/s, con costos de 10 a 45 y enfriamientos de 2 a 60 s: hoy el recurso nunca limita, solo el enfriamiento.

## 2. Resumen de la propuesta

1. **Daño** = arma fija × potencia de la estadística. La potencia es la de hoy (`0,7 + 0,03·E`). La brecha entre armas **no cambia con el nivel**. Cada arma tiene un daño fijo por metal (el metal es su rareza), con un rango de sorteo por ejemplar.
2. **Magia**: hechizo = arma del foco × potencia de INT o SAB × %. Las recetas mágicas bajan a la mitad; el daño absoluto queda igual.
3. **Defensa** = `D ÷ (D + 100)`, con K fijo y los valores de defensa creciendo ×1,4 por tier de metal; separada en física y mágica; la armadura ligera, media y pesada se reparten entre las dos.
4. **Recursos**: Vida (CON), Resistencia (por nivel), Vigor (100 fijo, 4/s), Maná (por INT y nivel; lento en combate, descanso y pociones), Ki (100 fijo).

## 3. Daño

### 3.1 El arma: un metal, una rareza, un daño

Cada arma tiene un número que no depende de quién la use. Lo fija su **metal**, y **cada metal tiene una sola rareza** (`MUNDO.md`, «Metales y gemas», con la corrección del autor del 2026-11-22): hierro Común, acero Poco común, mitril Raro, oricalco Épico, lunar Legendario, adamantita Mítico. No existe un acero legendario, un hierro legendario ni un oricalco común: el arma no tiene una rareza aparte, **su rareza es su metal**. **Metales de arma: hierro, acero, mitril, oricalco, lunar y adamantita.** El bronce queda solo para armaduras (armas de bronce serían demasiado Minecraft).

Daño de combate del centro de cada metal (el rango y el sorteo están en §3.7):

| Metal | Rareza | Centro del daño | Paso sobre el metal anterior |
|---|---|---|---|
| Hierro | Común | 10 | — |
| Acero | Poco común | 18 | ×1,78 |
| Mitril | Raro | 26 | ×1,46 |
| Oricalco | Épico | 35 | ×1,35 |
| Lunar | Legendario | 44 | ×1,28 |
| Adamantita | Mítico | 55 | ×1,23 |

- **Un hierro nunca iguala a un mitril**: el metal manda y entre metales vecinos los rangos casi no se tocan (§3.7). El paso entre metales es de ×1,2 a ×1,8; de la peor arma (hierro) a la mejor (adamantita), ×5.5.
- La cifra se fabricó con `10 × (1 + 0,5·metal) × (1 + 0,4·rareza)` comprimido sobre 12 con exponente 0,7 (sin comprimir, la brecha entre extremos sería ×10), pero en el juego queda **la tabla** y `PowerCurve` se borra. El número que ve el jugador es el de combate: «espada de hierro: 10».
- **Efectos mágicos**: la rareza fija cuántos efectos trae el arma (los de `Weapon.Generate`: uno por escalón de rareza, de 15 a 50 %, y pasivas y activas con la probabilidad de su rareza). **El hierro tiene cero: no puede ser mágico**; solo el acero hacia arriba se impregna de magia (acero 1 efecto, mitril 2, oricalco 3, lunar 4, adamantita 5). Coincide con las ranuras de gemas del lore, que también empiezan en el acero. Una gema o un efecto suma sobre el daño del rango; no cambia la rareza.
- **Cómo se consigue**: como la rareza es el metal, lo que se sortea en cada botín o forja es **el metal**. Las tablas de probabilidad por rango de misión de hoy (`RankFRarityChances` y las demás) se reinterpretan sin cambiar números: el índice 0 a 5 pasa a ser hierro a adamantita. Lo duro de conseguir de los metales altos ya está ahí (misión F: 75 % hierro, 22 % acero, 3 % mitril; lunar solo desde rango D con 0,1 %); si el autor quiere minerales todavía más difíciles, es un ajuste de esas tablas.

### 3.2 El personaje multiplica; por qué no «arma + estadística»

```
Potencia = daño de combate del arma × P(E)       P(E) = 0,7 + 0,03 × E(estadística del arma)
Golpe    = Potencia × cadena o carga × bufos × crítico
Habilidad (cada impacto) = Potencia × % de la receta × bufos × crítico
```

Es la fórmula de hoy. Con ella la brecha entre dos armas es **la misma a cualquier nivel** (la estadística las multiplica igual) y el personaje crece solo (×2,9 de nivel 1 a 100). Pasivas, bufos y evoluciones se multiplican encima.

Lo que pasaría con «arma + 0,36 × estadística» (la versión descartada), adamantita ÷ hierro:

| Nivel | Multiplicador | Aditivo |
|---|---|---|
| 1 | ×5,5 | ×3,9 |
| 30 | ×5,5 | ×2,5 |
| 100 | ×5,5 | ×1,9 |

El aditivo achica la brecha con el nivel (de ×3,9 a ×1,9): justo lo que no se quiere.

### 3.3 Daño por nivel y metal

Estadística principal del reparto sugerido: nivel 1 → 11, 10 → 20, 30 → 40, 60 → 70 (E 60), 100 → 99 (E 74,5). Potencia: ×1,03 / ×1,30 / ×1,90 / ×2,50 / ×2,935. Daño de un golpe básico con el ejemplar medio de cada metal, sin crítico ni efectos del arma:

| Nivel | Hierro (10) | Acero (18) | Mitril (26) | Oricalco (35) | Lunar (44) | Adamantita (55) |
|---|---|---|---|---|---|---|
| 1 | 10 | 18 | 27 | 36 | 46 | 56 |
| 10 | 13 | 23 | 34 | 45 | 58 | 71 |
| 30 | 19 | 34 | 49 | 66 | 85 | 104 |
| 60 | 25 | 44 | 65 | 87 | 111 | 137 |
| 100 | 29 | 52 | 76 | 102 | 131 | 161 |

La escalera entre metales se mantiene igual en todos los niveles (×5,5 entre el peor y el mejor). Un nivel 100 con espada de hierro pega 29, casi el triple que uno de nivel 1 (10), y con una de lunar pega 129.

### 3.4 Magia

```
Básico del foco   = daño de combate del foco × BasicShare       (sin estadística; gratis; × cadena)
Hechizo (impacto) = daño de combate del foco (+ SpellBoost del orbe) × P(E de INT o SAB) × % de la receta
```

- El hechizo de «100 %» es la **potencia completa del foco por la estadística**: «el daño del arma multiplicado por la estadística del lanzador», como dijo el autor. La Saeta Umbría deja de ser «el 100 % del básico mágico» y pasa a **50 % de un hechizo**.
- Como el básico de hoy ya es la mitad (`MagicBasicFactor` 0,5), **los % de las recetas mágicas bajan a la mitad y el daño absoluto queda idéntico**, con cualquier foco (es un factor exacto porque todo es multiplicativo).
- Estadística del hechizo: la del foco (`WeaponTraits.Stat`): INT para varita, bastón, totem, grimorio; SAB para cetro, báculo, orbe.
- `BasicShare`: ver decisión 7. Con 0,5 el básico queda como hoy (6 de daño a nivel 1 con foco común); con 1,0 es «el daño del arma» entero y pega el doble que hoy.

### 3.5 Curación

```
Curación = daño de combate del foco sagrado × P(E de SAB) × % de la receta × crítico mágico × bonos
```

Misma fórmula del hechizo, con Sabiduría. Toque de Alivio al 160 % pasa a 80 % (misma curación que hoy). `HealFactor` se reemplaza por `P(SAB)`.

### 3.6 PvE y PvP

**PvE.** La vida de los enemigos se cuenta en golpes de un arma de referencia (`H(blows) × ReferenceDamage`, 12). Con las armas de hierro (centro 10) los enemigos de tier F casi no se mueven; los metales altos pegan más y el botín de metales altos solo sale de misiones de rango alto (la mena tiene tier: hierro E, acero D, mitril C, oricalco B, lunar A, adamantita S), donde los enemigos se escalan por tier, no por arma.

**PvP, mismo tier de equipo.** Guerrero nivel 30 (E 40) contra Caballero nivel 30 con armadura **pesada de acero** (T3: defensa 110, reduce 52 %; vida 219). Golpes básicos para matar, sin bloqueo ni crítico:

| Arma del atacante (ejemplar medio) | Hierro (Común) | Acero (Poco común) | Mitril (Raro) | Oricalco (Épico) | Lunar (Legendario) | Adamantita (Mítico) |
|---|---|---|---|---|---|---|
| Daño por golpe tras armadura | 9,1 | 16,2 | 23,6 | 31,8 | 40,6 | 50,0 |
| Golpes para matar | 24,0 | 13,5 | 9,3 | 6,9 | 5,4 | 4,4 |

Cada metal acorta la pelea en un 20 a 45 %; contra una armadura del mismo tier de metal, la defensa contesta (§4.3). Una armadura de bronce o hierro no aguanta a un lunar, como se quiere.

### 3.7 Rango de daño por ejemplar (punto 4 del autor)

**Qué es.** Cada arma, al descubrirse o forjarse, sale con un ataque **fijo**, sorteado una sola vez dentro del rango de su metal (que es también su rareza). Ese número es el daño de combate y no cambia después. Con esto **`PowerCurve` desaparece**: el número de la ficha es el que se usa (los centros de abajo son los de la escalera de §3.1).

**(a) La tabla.** Un rango por metal: `rango = centro × (1 ± dispersión)`. La dispersión baja con el metal (`WeaponSpread`): cuanto más alto el metal, más consistentes son los ejemplares.

| Metal (rareza) | Rango del daño (centro) | Dispersión |
|---|---|---|
| Hierro (Común) | 6–14 (10) | ±35 % |
| Acero (Poco común) | 12–23 (18) | ±30 % |
| Mitril (Raro) | 19–32 (26) | ±25 % |
| Oricalco (Épico) | 28–42 (35) | ±20 % |
| Lunar (Legendario) | 38–51 (44) | ±15 % |
| Adamantita (Mítico) | 49–60 (55) | ±10 % |

- **Una espada de hierro sale entre 6 y 14** (el autor ilustró 5 a 20, ×4 entre la peor y la mejor; esta tabla da ×2,3). Se puede ensanchar con `WeaponSpread`: con ±60 % en el hierro sale 4–16. Recomiendo no pasar de ±35 %: con ×4 el sorteo pesa más que el metal y comprar armas se vuelve una lotería.
- **Los metales no se solapan**: con sorteo triangular (b), un hierro le gana a un acero menos del 1 % de las veces, y lo mismo entre cada par vecino (el hierro de 14 y el acero de 12 apenas se tocan). Por eso el metal manda y por eso tiene que ser lo difícil de conseguir.
- **El efecto en PvE y PvP.** PvE: un enemigo diseñado para 10 golpes de una espada de hierro media (centro 10) se mata en 7 con una buena (14) y en 15 con una mala (6). PvP, Guerrero nivel 30 (E 40) contra Caballero con pesada de acero (vida 219, reduce 52 %), golpes para matar según el ejemplar de un acero (12–23):

| | Peor ejemplar | Medio | Mejor ejemplar |
|---|---|---|---|
| Acero | 19,3 | 13,5 | 10,4 |

El peor ejemplar tarda casi el doble que el mejor. La armadura y la estadística pesan igual para todos.

**(b) Cómo se sortea.** `u` entre 0 y 1 y `daño = mínimo + u × (máximo − mínimo)`, redondeado a entero.
- **Hallazgo y botín**: `u` triangular (promedio de dos uniformes). Los extremos son raros (el 2 % pasa de 0,9 contra el 10 % uniforme), así que el ejemplar excepcional es un hallazgo. Con uniforme el sorteo pesa más; es una línea de código cambiarlo.
- **Forja y maestría**: el herrero hace **k tiradas y se queda con la mejor** (`k = 1 + nivel de maestría`, de 1 a 3): con k = 2 el valor medio sube de 0,50 a 0,62 del rango y con k = 3 a 0,67. Los lingotes de mejor calidad suman una tirada. Se implementa **fuera** del sorteo, en el sitio de forja: genera k valores de semilla y se queda con el de mayor daño. `Generate` sigue puro y sin sesgo, y **no hace falta guardar nada nuevo**.
- **Azar inyectado**: `u` sale de la semilla de valores (`ValueSeed`), la misma que hoy fija `quality` (0,9 a 1,1) y el valor de los efectos. Se reemplaza esa tirada, sin tocar el orden de las demás: forma, efectos, pasivas y activas de un arma ya guardada no cambian.
- **La forma ya no cambia el daño.** Hoy el tamaño de la hoja multiplica el daño (×1,07 a ×1,48); se quita para que solo el rango y el sorteo lo decidan. La forma queda cosmética y pesa en el alcance y la velocidad del tipo (que ya existen).

**(c) Cómo se guarda.** Hoy un arma se guarda **solo con sus semillas** (`WeaponData`: familia, semilla de plano, semilla de valores, rareza, tasación) y se regenera con `WeaponGenerator.Generate` al cargar (`Save.cs`). Como el sorteo sale de esas semillas, **no hace falta ningún campo nuevo** ni migrar datos: las armas guardadas se regeneran con el daño nuevo. Mínimo cambio: subir `Save.Version` de 37 a 38, y al leer una partida anterior poner `AppraisedValue = null` (la tasación vieja se hizo con el daño viejo). Efecto visible: las armas de una partida vieja cambian de daño al cargarla; es un prototipo y no hay partidas que cuidar.

**(d) Con «arma fija × multiplicador del personaje».** El rango pesa igual a cualquier nivel porque la estadística multiplica el número ya sorteado. Cada metal (potencia ×1,03 nivel 1, ×1,90 nivel 30, ×2,935 nivel 100):

| Nivel | Hierro (6–14) | Acero (12–23) | Mitril (19–32) | Oricalco (28–42) | Lunar (38–51) | Adamantita (49–60) |
|---|---|---|---|---|---|---|
| 1 | 7–14 | 13–24 | 20–33 | 29–43 | 39–53 | 51–62 |
| 30 | 12–26 | 24–44 | 37–61 | 53–79 | 72–97 | 94–114 |
| 100 | 19–40 | 36–68 | 57–95 | 82–123 | 111–150 | 145–177 |

A nivel 100 el peor ejemplar de un metal casi siempre supera al ejemplar medio del anterior: mitril malo 57 contra acero medio 53, oricalco malo 82 contra mitril medio 76, lunar malo 111 contra oricalco medio 103. La brecha entre ejemplares (×2,3 en la común) también sigue: el sorteo importa tanto en el nivel 100 como en el 1.

**(e) El valor de mercado.** `EstimatedValue = (Damage × 5 + efectos × 10) × (rareza + 1) + pasiva + activa`, y `WeaponValue.Base` = mediana de la rareza × (`EstimatedValue` ÷ mediana cruda de la rareza), entre 0,5 y 2. Ya hoy cada ejemplar vale distinto por su `quality` y sus efectos; con el rango, `Damage × 5` varía ±35 % en la común, así que el valor sigue a la calidad del ejemplar sin código nuevo. Como la rareza es el metal (decisión 16), el tope de 2 alcanza y **no hace falta un factor por metal**. Un solo ajuste: `RawMedian` (60, 490, 1950, …) se calculó con el daño bruto viejo; hay que recalcularlo con los centros nuevos. Una espada de hierro de 6 y una de 14 valen ×0,6 y ×1,4 de la mediana.
- Efecto en el gremio: `Guild.Power` y `WieldedDamage` usan `Weapon.Damage` directo: pasan a los números nuevos sin tocar nada.

**Dónde se crean las armas** (todas pasan por `WeaponGenerator.Generate`, así que el sorteo vive en un solo sitio): botín de mazmorra (`DungeonLoot.cs`), botín de las misiones (`Guild.DistributeLoot`), kit inicial (`Guild.Day.cs`, siempre Común), stock de la tienda (`Crafting.cs`), carga de partida (`Save.cs`) y armas de enemigos y demostraciones en `Game/`. La forja del jugador (hoy solo hay recetas: `ForgeCommon`, `ForgeUncommon`) usará el «k tiradas» de (b).

**Pruebas que cambian** (`WeaponGeneratorTests`): los resúmenes fijos con `Damage` y `EstimatedValue` (líneas 129 y 274) se vuelven a fijar; la prueba de que el promedio de daño por familia es parejo sigue pasando (ya no depende de la forma). Se agregan: mínimo y máximo por celda, solapamiento, `k` tiradas y que la forma no cambia el daño.

### 3.8 Qué diferencia a los tipos de arma (pregunta del autor, 2026-11-22)

**Cómo está hoy** (`WeaponTraits` y el generador, medido con 3000 armas Comunes por tipo). El daño por golpe es casi el mismo en todos los tipos (varía un 8 a 15 % por el largo de la hoja: los de dos manos 13 a 15 % más, los chicos 8 a 15 % menos). Lo que realmente diferencia a los tipos es la **velocidad**, el **alcance**, las **manos** y el `Power` (virote de repetición 0,5, grimorio 1,6). Resultado: el daño por segundo (daño × velocidad) está **sin equilibrar**: la daga pega ×1,51 que una espada, los puños ×1,41, el estoque ×1,21, y por el otro lado el mandoble ×0,80, el hacha de guerra ×0,74 y el martillo de guerra ×0,68. Los de dos manos pegan algo más por golpe pero mucho más lento, y en el golpe básico nada lo compensa (lo compensan en parte el alcance, el empuje y el peso).

**Qué dice y qué no dice la decisión 14** («la forma del arma deja de cambiar el daño»): solo que el **tamaño de la hoja** deja de mover el daño (era un azar cosmético, ×1,07 a ×1,48). **No** dice que una daga y un martillo de guerra de hierro peguen lo mismo por golpe: lo que diferencia a los tipos hay que decirlo explícito, y hoy lo hace el tamaño de la hoja a medias.

**Propuesta: factor de daño por golpe según el tipo, para equilibrar el daño por segundo.**

```
Daño por golpe = daño del metal (rango de §3.7) × factor del tipo × potencia de la estadística
factor del tipo = daño por segundo objetivo del tipo ÷ velocidad del tipo
```

- **Objetivo de daño por segundo**: una mano y alcance de 1 m o más, ×1,00 (la espada es la referencia); dos manos, ×1,15 (renuncian a escudo y segunda arma); alcance de menos de 1 m (daga, puños, garras, guanteletes), ×0,95 (a cambio llegan cerca y rápido).
- El factor **no se guarda en el arma**: `Weapon.Damage` sigue siendo el número del metal (así la economía no depende del tipo, como ya prueba `RarityRulesAreSharedByEveryFamily`); se aplica en `WeaponProfile`, al armar el golpe, desde un campo nuevo `DamageFactor` de `WeaponTraits`.
- **Se aplica a las armas cuerpo a cuerpo**, y a arcos y ballestas con el mismo criterio (objetivo ×1,00, a confirmar con el Tirador: ballesta pesada ×2,2 por disparo, arco largo ×1,25). **No a focos** (varita, grimorio, tótem, cetro, bastón, orbe): sus hechizos se limitan por maná y enfriamiento, no por velocidad, y sus diferencias ya están en `Power`, área y recuperación. Tampoco a escudos.

**Ejemplo corto: cuatro armas de hierro (daño del metal 10, el centro del rango), sin estadística.**

| Arma de hierro | Velocidad | Factor | Daño por golpe | Daño por segundo |
|---|---|---|---|---|
| Daga | 1,5 | ×0,63 | 6,3 | 9,5 |
| Espada | 1,0 | ×1,00 | 10,0 | 10,0 |
| Hacha de guerra (2 manos) | 0,65 | ×1,77 | 17,7 | 11,5 |
| Martillo de guerra (2 manos) | 0,6 | ×1,92 | 19,2 | 11,5 |

Con el rango de §3.7 cada una varía igual (hierro 6 a 14: la daga entre 3,8 y 8,8 por golpe, el martillo de guerra entre 11,5 y 26,9). En la ficha del arma se muestran **los dos números**: «daño por golpe» y «daño por segundo».

**Tabla completa de las armas cuerpo a cuerpo:**

| Tipo | Manos | Velocidad | Alcance | DPS de hoy | DPS objetivo | Factor de daño por golpe | Daño por golpe con hierro (centro 10) |
|---|---|---|---|---|---|---|---|
| Espada corta | 1 mano | 1,15 | 1,0 | ×0,98 | ×1,00 | ×0,87 | 8,7 |
| Sable | 1 mano | 1,05 | 1,3 | ×1,03 | ×1,00 | ×0,95 | 9,5 |
| Espada | 1 mano | 1 | 1,4 | ×1,00 | ×1,00 | ×1,00 | 10,0 |
| Estoque | 1 mano | 1,2 | 1,6 | ×1,21 | ×1,00 | ×0,83 | 8,3 |
| Hacha | 1 mano | 0,9 | 1,1 | ×0,83 | ×1,00 | ×1,11 | 11,1 |
| Maza | 1 mano | 0,9 | 1,0 | ×0,83 | ×1,00 | ×1,11 | 11,1 |
| Martillo | 1 mano | 0,85 | 1,0 | ×0,78 | ×1,00 | ×1,18 | 11,8 |
| Daga | 1 mano | 1,5 | 0,6 | ×1,51 | ×0,95 | ×0,63 | 6,3 |
| Espada a dos manos | 2 manos | 0,7 | 1,8 | ×0,80 | ×1,15 | ×1,64 | 16,4 |
| Katana | 2 manos | 0,95 | 1,6 | ×0,96 | ×1,15 | ×1,21 | 12,1 |
| Hacha de guerra | 2 manos | 0,65 | 1,8 | ×0,74 | ×1,15 | ×1,77 | 17,7 |
| Maza a dos manos | 2 manos | 0,65 | 1,6 | ×0,73 | ×1,15 | ×1,77 | 17,7 |
| Martillo de guerra | 2 manos | 0,6 | 1,7 | ×0,68 | ×1,15 | ×1,92 | 19,2 |
| Lanza | 2 manos | 0,95 | 2,4 | ×0,95 | ×1,15 | ×1,21 | 12,1 |
| Alabarda | 2 manos | 0,75 | 2,4 | ×0,76 | ×1,15 | ×1,53 | 15,3 |
| Puños | 2 manos | 1,4 | 0,7 | ×1,41 | ×0,95 | ×0,68 | 6,8 |
| Guanteletes | 2 manos | 1,2 | 0,7 | ×1,21 | ×0,95 | ×0,79 | 7,9 |
| Garras | 2 manos | 1,4 | 0,8 | ×1,41 | ×0,95 | ×0,68 | 6,8 |

**A favor**: cada tipo tiene un papel (rápida y de golpe chico contra pesada y de golpe grande) sin que uno sea mejor en todo; el daño por segundo de la daga baja de ×1,51 a ×0,95 y el del martillo de guerra sube de ×0,68 a ×1,15. **En contra**: el daño por golpe varía de 6 a 19 con el mismo metal, lo que cambia cuánto rompe la postura cada golpe (el golpe pesado rompe ×2,2 por punto) y afecta a pasivas y efectos «por golpe» (que favorecen a las armas rápidas, como hoy); y la daga y los puños pierden el exceso de daño por segundo que hoy tienen. **Alternativa**: dejar el equilibrio como está hoy (cada tipo con su tamaño de hoja y nada más); lo desaconsejo porque el daño por segundo queda entre ×0,68 y ×1,51 sin motivo de diseño.

**El autor lo aprobó en principio (2026-11-22)**: cada tipo tiene una velocidad de ataque fija (la espada normal es la base, la daga pega más rápido, el martillo gigante más lento; la Destreza suma velocidad encima) y el daño por segundo de todos los tipos tiene que ser casi el mismo, con un golpe más chico en la daga y más grande en el martillo; lo que hace la diferencia es la calidad (metal y rango). Los objetivos de ×1,15 y ×0,95 son solo un ajuste fino de ese «casi lo mismo».

**Ojo, un tope que rompe esto: `MaxAttackSpeed` 1,35 y `MinAttackSpeed` 0,6** (`CombatTuning`, línea 80). `WeaponProfile` recorta la velocidad de cada arma a ese rango, y `CombatRules.AttackSpeed` recorta de nuevo el total con la Destreza y los bufos. Consecuencias hoy:
- La **daga (1,5)**, los **puños y las garras (1,4)** quedan en 1,35: no son tan rápidos como dice su tipo, y **la Destreza y los efectos de velocidad no les suman nada** (ya están en el techo), justo a los que se supone que más ganan con ella.
- La **ballesta pesada (0,45)** queda en 0,6, igual que la ballesta (0,6): dos tipos distintos que en la práctica van a la misma velocidad.
- Con el factor por tipo esto cambia el equilibrio: la daga de hierro rendiría ×0,85 en vez de ×0,95 (por 1,35 en lugar de 1,5).

**Propuesta**: subir `MaxAttackSpeed` a **1,8** y bajar `MinAttackSpeed` a **0,4**, para que ningún tipo choque con el tope y haya margen para la Destreza (daga 1,5 × 1,19 con DES 99 = 1,78) y los bufos (Celeridad +15 %). El factor del tipo se calcula con la velocidad del tipo, sin recortar. Cambia poco en el resto: una espada con 40 % de velocidad de un efecto legendario llega a 1,4 y hoy se recortaba a 1,35.

**Mientras tanto** (tanda 0 sin este factor): todos los tipos pegan el mismo daño por golpe del metal, así que las armas rápidas rinden más y las lentas menos que antes. Es temporal; no se construye el factor hasta que el autor apruebe este ejemplo.

### 3.9 Tipos de arma que entran y los que salen (autor, 2026-11-22)

- **Entran todos los que ya existen**: espada corta, mandoble, sable, espada, katana, estoque, daga, hacha, hacha de guerra, maza, maza a dos manos, martillo, martillo de guerra, lanza, alabarda, arco corto, arco largo, arco recurvo, ballesta, ballesta pesada, bastón, cayado, varita, tótem, cetro, relicario (símbolo sagrado pequeño de la mano secundaria, de la Sanador), escudo pequeño, escudo, escudo de torre, puños, guanteletes, garras, ballesta de repetición, grimorio y orbe. Sable y estoque son tipos distintos (`Saber` es de la familia espada; `Rapier`, de la suya).
- **Sale la calavera** (`WeaponType.Skull`): deja de generarse y queda marcada como retirada; **su hueco del enum no se borra** (el orden de `WeaponType` indexa `ByType` y los guardados). El Brujo sigue con tótem (mano principal), daga, bastón, grimorio y orbe (mano secundaria). Se hace después de la tanda 0, en una tanda chica aparte.
- **No existen todavía** en el código: «lucero del alba» como tipo propio (hoy la maza lo cubre) y «ballesta de mano» (la ballesta de repetición puede ser la misma). Las armas «duales» no son un tipo: son dos armas de una mano, una en cada mano.

## 4. Armaduras y defensa

### 4.1 Qué hay hoy y qué falta

Nada del lado del jugador: la defensa solo existe como números de comparación en las pruebas. Se define aquí de cero, reemplazando la tabla de `armaduras_y_equipo.md` §2.3 en una sola cosa: **K ya no sube con el tier** (así el tier de la armadura sí se siente).

### 4.2 La fórmula

```
Reducción = D ÷ (D + K)            K = 100, fijo
Daño recibido = daño × (1 − Reducción)
```

- La defensa **no resta puntos fijos**: es un porcentaje, con rendimiento decreciente (tipo LoL). Su gracia: la vida efectiva es `1 + D/100` veces la vida, **lineal** en D, así que cada punto de defensa vale lo mismo sin importar cuánta haya, y 20 de defensa nunca deja a un enemigo en 1 de daño.
- **Física y mágica separadas** (dos valores por pieza). La física reduce tajo, perforación y golpe; la mágica reduce los hechizos y el daño elemental (no los estados: esos siguen por las resistencias de `estadisticas.md`).
- **Defensa total** = suma de las piezas × calidad (0,9 a 1,1), con el valor base fijado por el metal (§4.3). La armadura no suma un multiplicador aparte por rareza: igual que en las armas, la rareza es el metal; los bonos de defensa de una pieza mágica (`armaduras_y_equipo.md` §3.2) se suman encima.
- **Tope** de reducción por armadura: 90 % (`ArmourCap`). Guardia, bloqueo y pasivas multiplican aparte, como hoy.
- El orden: potencia → crítico → defensa → bloqueo y guardia → Guardia. Armadura de enemigo, igual (hoy `ArmouredSlash` y `ArmourFrontFactor` se reemplazan por esto; queda para el siguiente paso).

### 4.3 Por tier de metal y por peso (conjunto completo, común)

Defensa del conjunto en el tier 1 (bronce): ligera 20 física + 20 mágica, media 36 + 14, pesada 56 + 8 (los de `armaduras_y_equipo.md`). **Cada tier de metal multiplica ×1,4**:

| Tier (metal) | Ligera (fís. / mág.) | Media (fís. / mág.) | Pesada (fís. / mág.) |
|---|---|---|---|
| 1 Bronce | 17 % / 17 % | 26 % / 12 % | 36 % / 7 % |
| 2 Hierro | 22 % / 22 % | 34 % / 16 % | 44 % / 10 % |
| 3 Acero | 28 % / 28 % | 41 % / 22 % | 52 % / 14 % |
| 4 Mitril | 35 % / 35 % | 50 % / 28 % | 61 % / 18 % |
| 5 Oricalco | 43 % / 43 % | 58 % / 35 % | 68 % / 24 % |
| 6 Lunar | 52 % / 52 % | 66 % / 43 % | 75 % / 30 % |
| 7 Adamantita | 60 % / 60 % | 73 % / 51 % | 81 % / 38 % |

- **Cada metal se siente distinto**: la vida efectiva por armadura (`1 + D/100`) pasa en la pesada de 1,56 veces (bronce) a 5,2 (adamantita), y en la ligera de 1,2 a 2,5; cada tier suma entre +7 % y +30 % de vida efectiva, más cuanto más alto.
- **Cada peso tiene su lugar**: el Caballero de acero reduce 52 % de un tajo pero solo 14 % de un hechizo; el Hechicero con ligera de acero reduce 28 % de ambos. Mismo tier, un hechizo le hace a un tanque 1,8 veces el daño que le haría un golpe físico igual.
- Por pieza: torso 40 %, piernas 25 %, cabeza 20 %, manos 15 % (como en `armaduras_y_equipo.md`). Quien mezcla (torso pesado, resto ligero) obtiene un valor intermedio.
- **El metal manda**: oricalco pesada reduce 68 % y hierro pesada 44 %; un bono de +10 a +25 % de defensa de una pieza mágica sube eso unos pocos puntos (oricalco con +25 %: 73 %), menos que un tier de metal.

### 4.4 Ejemplo: nivel 1 contra nivel 50 con armadura épica

Atacante nivel 1 (E 11, espada de hierro común, centro 10 × 1,03 = 10,3 de daño) contra defensor nivel 50 con pesada de oricalco épica (312 de defensa, reduce 76 %). Cada golpe baja 2,5 de vida; el defensor tiene unos 280 de vida: **unos 110 golpes**. Un nivel 1 casi no le hace nada, como se quería. A la inversa, el nivel 50 con espada de oricalco épica pega 35 × 2,35 = 82, y contra un nivel 1 con ligera de bronce (17 %) son 68 por golpe: **dos golpes** para sus 100 de vida.

### 4.5 Sobre el balance de enemigos

La defensa ×1,4 por tier es una suposición para que cada metal sea +15 % de vida efectiva. Hay que cruzarla con el daño de los enemigos por tier (`enemigos.md`). Si los enemigos suben menos de ×1,2 por tier, el jugador se vuelve intocable en tiers altos; si suben más, los tiers altos exigen la armadura nueva. El daño de los enemigos por tier en % de vida de referencia (`estadisticas.md` §3.8) sigue valiendo.

### 4.6 La defensa como estadística oculta, con modificadores (pedido del autor, 2026-11-23)

El autor pidió que los bufos, los anillos y las habilidades también puedan sumar defensa, «como hacen muchos MMO»: una estadística secreta de **Defensa** con base 0, a la que se le suma todo lo que el personaje lleve o tenga activo, y lo mismo para todas las estadísticas que existan.

**Cómo funciona**
- Cada personaje tiene estadísticas **ocultas** que el jugador no reparte: **Defensa física** y **Defensa mágica**, con base 0.
- Su valor es la suma de todas las fuentes: la **armadura** de §4.3, los **anillos y el amuleto**, los **bufos** con duración (por ejemplo, +30 de defensa durante 8 s), las **habilidades** propias, las **pasivas** y los efectos de las piezas mágicas. Una fuente puede durar mientras esté equipada, durar un tiempo o valer solo en cierta condición.
- Los aportes de defensa son **planos** (+15 de defensa). La cuenta es `D = 0 + suma de aportes planos` y después `Reducción = D ÷ (D + 100)`, con tope de 90 %. **No hay «+20 % de defensa»** (corregido el 2026-11-23, ver «El maniquí» más abajo).
- **Lo que no cambia**: los modificadores de daño recibido (Guardia −20 %, Piel Curtida, el bloqueo) siguen siendo una capa multiplicativa aparte, después de la armadura. Así «más defensa» (rendimiento decreciente) y «menos daño recibido» (multiplica directo) no se confunden.

**Ejemplo corto**

| Quién | Defensa D | Reducción física |
|---|---|---|
| Caballero con placa de bronce | 56 | 35,9 % |
| + anillo de +15 | 71 | 41,5 % |
| + bufo de +30 durante 8 s | 101 | 50,2 % |
| Placa de adamantita, sola | 422 | 80,8 % |
| + el mismo bufo de +30 | 452 | 81,9 % (solo +1,1 puntos) |
| Ladrón con tela de bronce | 20 | 16,7 % |
| + el mismo bufo de +30 | 50 | 33,3 % (+16,6 puntos) |

El rendimiento decreciente hace que un anillo o un bufo valga mucho para una armadura liviana o de metal bajo y poco para una pesada de metal alto: un bufo ayuda al que está flojo de defensa y no rompe al que ya tiene mucha.

**El maniquí (objeción del autor, 2026-11-23).** Alguien prueba un bufo: «golpeame» y recibe 100; «bufeame +20 % de defensa» y recibe 97; dice «tu bufo no sirve» y el bufador contesta «dice que te aumenta 20 %». Con rendimiento decreciente es verdad y se siente mal: con una manta (tela de bronce, D 20, reduce 16,7 %), un +20 % **de defensa** da D 24 y reduce 19,4 %: el golpe pasa de 83,3 a 80,6, o sea 3 puntos, no 20. El jugador entiende «20 %» como «20 % menos daño».

Para que lo que dice la ficha sea lo que se ve, hay **dos clases de fuente, con nombres distintos**:
1. **Defensa** (puntos): armadura, anillos, amuletos, habilidades. Siempre plana y siempre mostrada **con su efecto real sobre el que la lleva**: «+15 de defensa: tu reducción pasa de 35,9 % a 41,5 %». El jugador ve el porcentaje que le importa, no solo el número.
2. **Daño recibido** (porcentaje): los bufos temporales que se anuncian como porcentaje («20 % menos daño recibido», como Guardia hoy). Multiplican directo el daño que entra, sin rendimiento decreciente, así que **dicen la verdad**: el maniquí con la manta pasa de 83,3 a 66,6 (×0,8 sobre lo que ya reducía su armadura) y el sin armadura de 100 a 80. No existe un bufo de «+x % de defensa».

Un bufo de defensa plana («+30 de defensa durante 8 s») muestra en su descripción la cuenta con la armadura puesta («con tu armadura: 16,7 % → 33,3 %»), para que quien prueba vea qué esperar. Las dos clases juntas tienen un piso de daño recibido de ×0,25 (el 75 % de reducción total desde bufos de daño recibido, sin contar la armadura ni el bloqueo) para que apilar bufos no deje a nadie intocable.

**Para todas las estadísticas.** Un mecanismo único: un **modificador** (estadística oculta, aporte plano, aporte porcentual, fuente, vencimiento) y una **ficha de estadísticas** que da el total de cada una. Estadísticas ocultas que se pueden colgar de ahí: defensa física y mágica; daño físico y mágico (hoy el bufo Fortaleza suma +15 %); velocidad de ataque y de movimiento; vida, Resistencia, Vigor, Maná y Ki máximos y sus regeneraciones; probabilidad y multiplicador de crítico; resistencias a cada estado; reducción del costo de recursos y de los enfriamientos; alcance. Hoy cada una se calcula suelta: los bufos viven en `Buffs`, las pasivas en funciones `Passives.…Factor` y los estados en `Statuses`, y cada sitio los junta a mano.

**Recomendación**: construir el mecanismo genérico pero conectar **solo la defensa** ahora (es la única que lo pide); las demás se migran de a una cuando haga falta (cada una es agregar una entrada y cambiar el sitio donde se lee), sin tocar de golpe lo que ya funciona en `Buffs` y `Passives`.
- **A favor**: un solo lugar para sumar fuentes; los anillos, amuletos, bufos y habilidades futuras aportan sin código nuevo por cada uno; la ficha puede mostrar de dónde sale cada número.
- **En contra**: migrar todo de golpe sería un refactor grande y arriesgado; mientras tanto conviven el mecanismo nuevo y las pasivas viejas.
- **Construido el 2026-11-23** (defensa, velocidades de ataque, movimiento y recarga, Fortificación, piso ×0,25); la revisión total y las estadísticas que faltan siguen en [`estadisticas_ocultas.md`](estadisticas_ocultas.md).
- **Tanda propuesta** (la original): `StatSheet` en Core (lista de modificadores con vencimiento y `Total(estadística)`); `Loadout.DefenceReduction` lee de él en vez de calcularlo directo; un bufo nuevo de prueba («Fortificación», defensa plana por unos segundos); las armaduras por pieza, los anillos y los amuletos aportan al `StatSheet` cuando existan.

## 5. Recursos y regeneración (con tiempos)

| Recurso | Quién | Máximo | Regeneración | Se gasta en |
|---|---|---|---|---|
| **Vida** | todos | 70 + 3·E(CON) + 1·(nivel − 1) | solo curación | — |
| **Resistencia** (hoy «vigor») | todos | 100 + 1·(nivel − 1), **sin estadística** | 42/s, tras 0,8 s sin gastar | correr, esquivar, ataques de arma, tensar el arco, golpe pesado, bloqueo |
| **Vigor** | Guerrero, Caballero, Ladrón, Tirador | **100 fijo** | **4/s** tras 1,5 s sin gastar; ×2 fuera de combate | habilidades |
| **Maná** | Hechicero, Brujo, Sanador | 150 + 2·E(INT) + 1,5·(nivel − 1) | **en combate: 0,5 + 0,02·E(SAB)/s**; **fuera de combate: 2 + 0,05·E(SAB)/s**; **descansando: ×4 la de fuera** | hechizos y curaciones |
| **Ki** | Luchador | **100 fijo** | solo pegando (+5 básico, +12 pesado, +20 parry); se pierde pasados 5 s sin combatir | habilidades |

### 5.1 Vigor: tiempos reales

Con los costos de las habilidades ×2,5 (§7), el consumo si cada habilidad se lanza apenas sale de enfriamiento («rotación a pleno»): Guerrero 13/s, Ladrón 12,6/s, Tirador 13,6/s, Caballero 8,5/s (el que menos: sus habilidades son de utilidad). Reserva 100. Segundos de combate hasta quedarse sin Vigor y cuánto de la rotación a pleno se puede sostener en 60 s:

| Regeneración | Guerrero | Ladrón | Tirador | Caballero | Llenar 0 → 100 | Uso en 60 s |
|---|---|---|---|---|---|---|
| 3/s | 10 s | 10 s | 9 s | 18 s | 33 s | 36 % |
| **4/s** | **11 s** | **12 s** | **10 s** | **22 s** | **25 s** | **44 %** |
| 5/s | 13 s | 13 s | 12 s | 29 s | 20 s | 52 % |
| 6/s | 14 s | 15 s | 13 s | 40 s | 17 s | 59 % |

**4/s**: a pleno aguanta unos 11 s y después hay que elegir; en una pelea de un minuto se usa algo menos de la mitad de lo que el enfriamiento permitiría; nadie spamea las cinco. Sin hacer nada se llena en 25 s (12 s fuera de combate), no es difícil, pero una pelea larga sin Vigor pesa. **Poción de vigor**: 50 de Vigor al instante (propuesta).

### 5.2 Maná: poco en combate, descanso y pociones

Reserva a nivel 1: Hechicero 172, Brujo 170, Sanador 158. Consumo a pleno: Hechicero 8,2/s, Brujo 8,7/s, Sanador 12,7/s (el Toque de Alivio cada 2 s es lo que lo dispara). Regeneración en combate a nivel 1: 0,6 a 0,7/s.

| Uso | Hechicero | Brujo | Sanador |
|---|---|---|---|
| Segundos hasta quedarse sin maná a pleno | 23 s | 21 s | 13 s |
| Segundos hasta quedarse sin maná al 50 % | 49 s | 45 s | 28 s |

- **El maná se reparte**: a pleno dura 13 a 23 s; un uso razonable (la mitad) alcanza para una pelea de casi un minuto. La bola de fuego (Orbe: 35) cuesta tres Dardos y pega seis; hay que decidir cuándo.
- **Fuera de combate**: 2 a 2,3/s (con SAB 5 a 11): una reserva vacía se llena en 75 a 85 s caminando.
- **Descanso** (propuesta nueva: quedarse quieto o sentarse unos segundos sin combate, o junto a una fogata): ×4, o sea 8 a 9/s: vacía → llena en unos 20 s. Así una misión entera no se queda sin recuperación: se pelea, se descansa media minuto, se sigue.
- **Poción de maná**: 40 % de la reserva al instante (propuesta; normal en el juego, cuesta plata). A mayor nivel y SAB la regeneración sube (Sanador SAB 40: 1,3/s en combate, 4/s fuera, 16/s descansando).
- Orbe (+35 % de recuperación) y grimorio (hechizos ×0,7 de maná) no cambian.

### 5.3 Resistencia: por qué sin estadística

Si la da CON, el tanque con CON alta esquiva y corre más que nadie; si la da DES, el Guerrero queda ahogado. Salida: **el máximo sube por nivel para todos** (100 → 199) y **las estadísticas abaratan lo que cada estilo gasta**, que ya existe en el código:

- **DES** abarata el paso rápido (`Quickness`: 18 → 14,5 de Resistencia), el levantarse y acelera correr (`RunDexterity`).
- **FUE** abarata el bloqueo (`BlockVigorFactor`: ×1 → ×0,68).
- **El peso del equipo** encarece el paso rápido (`DodgeVigorFactor` 0,85 / 1 / 1,4).

Alternativa: máximo = 100 + 0,5·E(DES) + 0,5·E(FUE).

### 5.4 Ataque básico y Resistencia

- **Cuerpo a cuerpo**: como hoy (ligero 11; pesado 20 + 6 por nivel de carga; ×1,35 a dos manos).
- **Arco y ballesta de un disparo**: **6 por flecha** al tensar (más o menos la mitad de un golpe ligero: casi no se nota con 42/s de regeneración, pero no es gratis). Ballesta de repetición: 2 por virote.
- **Magia**: el básico del foco es gratis; solo gastan maná los hechizos.
- Las **habilidades de Vigor y de Ki no gastan Resistencia**.

### 5.5 Ki

Máximo 100, no crece; no depende de estadística. Se gana con básico, pesado y parry; se pierde a 4/s pasados 5 s sin combatir.

## 6. Qué da cada estadística

| Estadística | Daño | Recursos | Otros |
|---|---|---|---|
| FUE | potencia de pesadas y medias (×P) | bloqueo más barato | empuje, carga |
| DES | potencia de ligeras, arcos y medias; velocidad de ataque y tensado | paso rápido, levantarse y correr más baratos | multiplicador del crítico físico |
| INT | potencia de hechizos de foco INT | **maná máximo** | multiplicador del crítico mágico |
| SAB | potencia de hechizos y curaciones de foco SAB | **regeneración de maná** | resistencia a Maldición, Miedo y Silencio |
| CON | — | **vida máxima** | aplomo, resistencia a Veneno, Sangrado, Quemadura |
| CAR | — | — | invocaciones, mascotas |
| SUE | — | — | probabilidad de crítico, botín |

La **defensa** (ni física ni mágica) no depende de estadísticas: viene del equipo.

## 7. Efecto sobre las habilidades de las 8 clases ya construidas

- **Guerrero, Caballero, Ladrón, Tirador, Luchador**: los % no cambian. Los **costos de Vigor ×2,5** (provisorio, por la regeneración de 4/s):

| Clase | Costos hoy → propuesta |
|---|---|
| Guerrero | 15 / 15 / 15 / 25 / 40 → 40 / 40 / 40 / 60 / 100 |
| Caballero | 10 / 10 / 20 / 25 / 15 → 25 / 25 / 50 / 60 / 40 |
| Ladrón | 10 / 10 / 10 / 20 / 25 → 25 / 25 / 25 / 50 / 60 |
| Tirador | 20 / 20 / 15 / 15 / 30 → 50 / 50 / 40 / 40 / 75 |

El Luchador (Ki) no cambia.

- **Hechicero, Brujo, Sanador**: % a la mitad (§3.4), daño absoluto idéntico:

| Clase | Habilidad | % hoy → propuesta |
|---|---|---|
| Hechicero | Dardos (por dardo) / Onda / Chispa / Orbe / Rayo | 45 → 23, 80 → 40, 120 → 60, 150 → 75, 240 → 120 |
| Brujo | Saeta Umbría / Marca del Ocaso / Sorbo Vital / Charco (pulso) / Precio de Sangre | 100 → 50, 40 → 20, 140 → 70, 13,5 → 6,8, 280 → 140 |
| Sanador | Toque de Alivio / Chispa de Alba (daño) / Círculo de Alivio / Socorro Inmediato | 160 → 80, 130 → 65, 150 → 75, 280 → 140 |

- Los costos de maná **no cambian**; lo que cambia es la regeneración (§5.2): el Sanador, que gasta 7,5/s si repite el Toque, es el que más lo siente (pool 158, vacía a pleno en 13 s). Si resulta duro, se sube el enfriamiento del Toque (2 → 3 s).
- Los presupuestos de `HABILIDADES.md` §5 siguen valiendo; solo cambia qué es el 100 % en magia.

## 8. Riesgos de balance

1. **Brecha de armas y PvP**: de hierro a adamantita el daño del arma sube ×5,5 y los metales casi no se solapan. Es lo que se quiere (que el metal se sienta), pero hay que ver que la armadura de tier alto contesta (§4.3), que el requisito de tier del equipo (`armaduras_y_equipo.md` §6) se aplica y que los metales altos son muy difíciles de conseguir.
2. **Vida efectiva por armadura hasta ×5,2** (pesada de adamantita) más la vida por nivel (×3,8): un nivel 100 con pesada de adamantita aguanta unas 20 veces lo que un nivel 1 sin armadura. Hay que escalar el daño de los enemigos por tier para que no sea intocable (§4.5).
3. **Se pierde la tensión «habilidad o esquivar»** del Guerrero con Vigor aparte: es lo pedido. Si se extraña, las habilidades de Vigor pueden gastar el 20 % en Resistencia.
4. **Mago sin maná**: con 0,6 de regeneración en combate depende de descanso y pociones. Probar un grupo con Sanador en una misión larga.
5. **El básico mágico sin estadística** hace que INT no ayude a pegar sin maná; es una intención.
6. **El defensor intercambia vida por armadura**: con defensa lineal en vida efectiva, `CON` (vida) y defensa del equipo se multiplican; ninguna de las dos debería pasarse. Revisar con las pruebas de balance de `StatTests` (que hoy usan 17/26/36 fijo).
7. **Enemigos con armadura**: queda pendiente reemplazar `ArmouredSlash`, `ArmouredBlunt` y `ArmourFrontFactor` por la misma fórmula.

## 9. Decisiones que necesito del autor

| # | Decisión | Recomendación |
|---|---|---|
| 1 | Daño = arma fija × potencia de la estadística (se descarta «arma + estadística») | **Sí** |
| 2 | Brecha entre armas: ×5,5 del hierro a la adamantita (equivale a una compresión de 0,7 sobre el daño bruto); se expresa como la tabla de centros de §3.1 y `PowerCurve` se borra | **Sí.** Alternativa: sin compresión, ×10 |
| 3 | Defensa `D ÷ (D + 100)`, ×1,4 por tier, física y mágica separadas, tope 90 % | **Sí** |
| 4 | La armadura no lleva multiplicador por rareza: la defensa la fija el metal; los bonos de piezas mágicas se suman encima | **Sí** |
| 5 | Vigor 100, regenera 4/s (×2 fuera de combate), costos ×2,5; poción de 50 | **Sí** |
| 6 | Maná: 0,6/s en combate, 2/s fuera, ×4 descansando; poción 40 %; **descanso** como acción nueva | **Sí** |
| 7 | Básico del foco: la mitad del daño del arma (igual que hoy) o el arma entera (el doble que hoy) | **La mitad**, para no tocar los números de la arena; es una constante |
| 8 | Resistencia por nivel sin estadística; el arco gasta 6 por flecha | **Sí** |
| 9 | Las habilidades de Vigor no gastan Resistencia | **Sí, empezar sin** |
| 10 | % de las recetas mágicas a la mitad | **Sí** |
| 11 | Rango de daño por ejemplar (§3.7): una tabla por metal; reemplaza `PowerCurve`; el número de la arma es el de combate | **Sí** |
| 12 | Dispersión por metal: hierro ±35 %, acero ±30 %, mitril ±25 %, oricalco ±20 %, lunar ±15 %, adamantita ±10 % (el ejemplo del autor, 5 a 20, es ±60 %) | **Los de la lista.** No pasar de ±35 % en el hierro |
| 13 | Sorteo triangular en hallazgos; en la forja, el herrero hace 1 a 3 tiradas y se queda con la mejor, según maestría | **Sí** |
| 14 | Guardado: sin campos nuevos, versión 38 y `AppraisedValue` en null al leer una partida anterior; la forma de la arma deja de cambiar el daño | **Sí** |
| 17 | **Factor de daño por golpe según el tipo de arma** (§3.8): DPS objetivo 1,00 una mano, 1,15 dos manos, 0,95 alcance corto; factor = objetivo ÷ velocidad; en `WeaponProfile`, no guardado en el arma | **Aprobado en principio por el autor** (daño por segundo casi igual entre tipos); los ajustes 1,15 y 0,95 se afinan probando |
| 19 | Topes de velocidad de ataque: `MaxAttackSpeed` 1,35 → 1,8 y `MinAttackSpeed` 0,6 → 0,4, para que la daga, los puños y la ballesta pesada no choquen con el tope y la Destreza les sirva | **Aprobado y hecho** (2026-11-22): `MaxAttackSpeed` 1,8 y `MinAttackSpeed` 0,4 en `CombatTuning`; dos pruebas de `CombatTests` cambiaron de expectativa a propósito (la daga conserva su 1,5 y la ballesta pesada su 0,45) |
| 18 | Tipos de arma (§3.9): entran todos los que existen; sale la calavera (retirada sin borrar su hueco del enum) | **Decidido** (autor) |
| 15 | Valor de mercado: calidad relativa a la mediana de la rareza (sin factor por metal, porque rareza y metal son lo mismo); recalcular `RawMedian` con los centros nuevos | **Sí** |
| 16 | **Un metal, una rareza** (decidido por el autor el 2026-11-22): hierro Común, acero Poco común, mitril Raro, oricalco Épico, lunar Legendario, adamantita Mítico; no hay armas de bronce (sí armaduras); hierro sin efectos mágicos, magia desde el acero; lo que se sortea en botín y forja es el metal | **Decidido** |

## 10. Orden del código (después de aprobar)

Todo en `Core/` con pruebas en `StatTests` y `SkillTests`; por tandas pequeñas.

0. **Armas** (antes que el resto): en `WeaponGenerator.Generate`, `Material = Rarity` (un metal por rareza; las tiradas viejas de material y de tamaño se siguen consumiendo para no mover forma ni efectos), `Damage` desde la tabla de §3.7 con `u` triangular de `ValueSeed`, `RawMedian` recalculado; las tablas `RankXRarityChances` se leen como tablas de metal; `CombatRules.Power` queda en identidad (o se borra); los nombres de material de `DisplayText` pasan a hierro, acero, mitril, oricalco, lunar y adamantita; `Save.Version` 38. Pruebas de `WeaponGeneratorTests`.
1. **Daño**: `MagicBasicFactor` → `BasicShare` aplicado solo al básico; `SkillRules.BasePower` y `HitHeal` con la potencia completa; recetas mágicas a la mitad.
2. **Defensa**: `Armour` pasa de tres valores a defensa física y mágica por pieza; `StatRules.Reduction(D)` con K 100 y tope 90 %; aplicar al daño recibido del jugador; reemplazar las constantes de `StatTests`.
3. **Recursos**: separar Resistencia y Vigor (HUD con dos barras en las 4 clases), regeneraciones por estado (combate, fuera, descanso), poción, costo del arco.
4. **Recetas**: costos de Vigor ×2,5.
5. **Guardado**: subir la versión si cambian los máximos guardados.
