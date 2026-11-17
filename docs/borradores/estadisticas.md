> **Borrador, sin aprobar — 2026-11-17.** Modelo de estadísticas del personaje y sus fórmulas. Todos los números son propuestas; cada uno lleva el nombre de la constante que tendría en el código. Las tablas se comprobaron con un script (reparto, vida, daño, índice).

# Estadísticas del personaje

Se apoya en: DISENO.md (Estadísticas, Combate, "Peso y forcejeo", Estados), DECISIONES.md (2026-11-17: empiezan en 1, X puntos al crear, puntos por nivel, tope de nivel 100, resistencia al control 5 s, barra 4 + 1), HABILIDADES.md (§1.2 potencia y recursos, §4.1 frontera estadísticas/pasivas, §4.2 supuesto de puntos que este borrador reemplaza), `armaduras_y_equipo.md` (reducción por armadura, penalización de velocidad) y los números actuales de `Core/Combat.cs` y `Core/Enemies.cs`.

## 1. Resumen

Las siete estadísticas empiezan en 1. Al crear el personaje repartes **20 puntos** y ganas **2 por nivel**. Ninguna puede pasar de **10 + tu nivel** (máximo 99), así nadie llega a nivel 10 con todo en una sola. Por encima de 50, cada punto vale la mitad. Todas las fórmulas son lineales y con números redondos, para hacerlas a mano, y están calibradas para que **10 en una estadística dé exactamente los números de la arena de hoy** (100 de vida, 100 de vigor, 100 de maná, daño = el del arma). Solo por estadísticas, un nivel 10 tiene ×1,27 de daño y ×1,27 de vida efectiva frente a un nivel 1; un nivel 100, ×3,2 y ×3,8. El resto del poder llega por equipo, tier y habilidades. Con los repartos típicos de las ocho clases base, ninguna se aleja más de ±15 % de la media en el índice de combate (daño sostenido × vida efectiva) en los niveles 1, 10, 30, 60 y 100. El juego premia leer la pelea: las estadísticas suben cuánto pegas y cuánto aguantas, pero no cambian lo que hace la armadura de frente, la guardia del goblin ni el golpe rojo del jefe.

| Estadística | Abrev. | Para qué sirve |
|---|---|---|
| Fuerza | FUE | Daño con armas pesadas; empuje en el forcejeo (y lanzar con pesados); bloqueo más barato; peso que puedes cargar |
| Destreza | DES | Daño con armas ligeras, arcos y ballestas; velocidad de ataque; multiplicador del crítico físico (precisión); paso rápido más barato y con algo más de invulnerabilidad |
| Inteligencia | INT | Daño de la magia ofensiva; maná máximo; multiplicador del crítico mágico |
| Sabiduría | SAB | Poder de curación; regeneración de maná; resistencia a Maldición, Miedo y Silencio |
| Constitución | CON | Vida; vigor máximo y su regeneración; aplomo en el forcejeo; resistencia a Veneno, Sangrado y Quemadura |
| Carisma | CAR | Invocaciones, mascotas, alcance de bonos al grupo, mercaderes de otros reinos. Sin fórmula de combate en las clases base (ver §5.5) |
| Suerte | SUE | Probabilidad de crítico (poco); calidad del botín y grado al forjar (más; fuera de este documento) |

**Agilidad no es una estadística.** DISENO.md la nombra una vez en "Peso y forcejeo" (tiempo de levantarse); la propuesta es que eso lo dé Destreza (decisión 4).

---

## 2. Puntos

### 2.1 Esquema recomendado

| Regla | Valor | Constante |
|---|---|---|
| Valor inicial de cada estadística | 1 | `StatStart` |
| Puntos al crear el personaje | 20 | `CreationPoints` |
| Puntos por nivel, desde el 2 | 2 | `PointsPerLevel` |
| Tope por nivel: ninguna estadística pasa de 10 + nivel | 10 | `StatCapBase` |
| Tope absoluto | 99 | `StatCapMax` |
| Desde este valor, cada punto vale la mitad | 50 | `SoftCapFrom`, `SoftCapRate` = 0,5 |

**Valor efectivo** (lo que usan todas las fórmulas): `E = s` si s ≤ 50; si no, `E = 50 + (s − 50) × 0,5`. Con 99, E = 74,5.

| Nivel | Puntos repartidos | Suma de las 7 | Tope por estadística | Rango |
|---|---|---|---|---|
| 1 | 20 | 27 | 11 | F |
| 10 | 38 | 45 | 20 | F |
| 30 | 78 | 85 | 40 | E |
| 60 | 138 | 145 | 70 | C |
| 100 | 218 | 225 | 99 | S |

Por qué así:
- **20 al crear y tope 11**: la estadística principal llega a 11 y quedan 10 puntos para las demás. Es el "aventurero medio" de la arena de hoy (FUE 10, CON 10, que suman 18 de los 20). Nadie nace con 30 de Fuerza; la identidad sale del reparto, no de un número extremo.
- **2 por nivel y tope 10 + nivel**: en niveles bajos el tope es lo que frena, no los puntos. A nivel 10 la principal llega como mucho a 20 (×1,30 de daño frente a 11 → ×1,03). Sin el tope, volcar los 38 puntos en Destreza daba ×1,44 de daño sobre la build típica del mismo nivel (§5.5).
- **La mitad sobre 50**: a partir del nivel 40 llenar una sola rinde menos que repartir. Al nivel 100 alcanzan para dos estadísticas a 99 y 20 puntos más; quien sube tres se queda con dos a ~70 y una a 99, y rinde parecido.
- **Pocas reglas**: un tope que se lee en la ficha ("máx. 20") y un umbral (50). Nada de curvas por tramos.

### 2.2 Alternativa

**3 por nivel, sin tope por nivel, y rendimiento por tramos** (completo hasta 30, la mitad de 30 a 60, un cuarto sobre 60). Totales: 20 / 47 / 107 / 197 / 317 en los niveles 1 / 10 / 30 / 60 / 100.

| | Recomendado | Alternativa |
|---|---|---|
| Índice medio nivel 10 ÷ nivel 1 | ×1,61 | ×1,95 |
| Daño medio nivel 10 ÷ nivel 1 | ×1,27 | ×1,43 |
| Dispersión entre clases al nivel 100 (mayor ÷ menor) | 1,30 | 1,30 |
| A favor | Crece parejo; el tope se explica en una línea | Más puntos por nivel se sienten más; sin tope visible |
| En contra | 2 por nivel se siente poco | Más fuerte en niveles bajos, justo lo que el autor no quiere; tres tramos para explicar |

---

## 3. Fórmulas

`E(X)` es el valor efectivo de la estadística X (§2.1). Las armas siguen como hoy: `ReferenceDamage` = 12 para un arma común de tier F, comprimida por `CombatRules.Power`.

### 3.1 Recursos

| Qué | Fórmula | Constantes | Con 10 | Con 1 | Con 99 (E 74,5) |
|---|---|---|---|---|---|
| Vida máxima | 70 + 3 × E(CON) + 1 × (nivel − 1) | `HealthBase` 70, `HealthPerCon` 3, `HealthPerLevel` 1 | 100 (nivel 1) | 73 | 293,5 + nivel − 1 |
| Vigor máximo | 80 + 2 × E(CON) | `VigorBase` 80, `VigorPerCon` 2 | 100 | 82 | 229 |
| Regeneración de vigor (por s) | 40 + 0,2 × E(CON) | `VigorRegenBase` 40, `VigorRegenPerCon` 0,2 | 42 | 40,2 | 54,9 |
| Maná máximo | 80 + 2 × E(INT) | `ManaBase` 80, `ManaPerInt` 2 | 100 | 82 | 229 |
| Regeneración de maná (por s) | 10 + 0,25 × E(SAB) | `ManaRegenBase` 10, `ManaRegenPerWis` 0,25 | 12,5 | 10,25 | 28,6 |

- La vida por nivel es chica a propósito: le da algo de aguante al mago que no sube CON, sin que el nivel solo haga tanque a nadie (+99 al nivel 100).
- Los costos siguen fijos (HABILIDADES §1.2): más reserva = más usos, no golpes más fuertes.
- La regeneración de maná deja de ser `ManaRegenFactor` × la del vigor; pasa a depender de SAB (12,5 contra los 12,6 de hoy).

### 3.2 Daño

**Potencia** (multiplicador de la estadística de escalado): `P(E) = 0,7 + 0,03 × E`. Constantes `PotencyBase` 0,7, `PotencyPerPoint` 0,03. Con 10 da 1,00; con 1, 0,73; con 50, 2,20; con 99 (E 74,5), 2,935.

Es la fórmula de HABILIDADES §1.2 (`1 + 0,03 × estadística`) con la misma pendiente y la base corrida para que 10 = arena de hoy.

| Golpe | Fórmula | Estadística de escalado |
|---|---|---|
| Cuerpo a cuerpo | daño del arma (tras `Power`) × P × cadena o carga | Pesadas: FUE. Ligeras: DES. Medias: promedio de FUE y DES. Lo fija la familia del arma (`ScalingStat`) |
| A distancia (arco, ballesta) | igual | DES |
| Magia | potencia del foco × P × % de la habilidad | INT. El básico del foco sigue a la mitad (`MagicBasicFactor`) |
| Curación | curación de la habilidad × P | SAB |
| Puños del Luchador | igual que cuerpo a cuerpo | DES; FUE con guanteletes pesados (HABILIDADES §2.3) |

Los multiplicadores que ya existen no cambian: cadena (`ComboMultiplier` 1 / 1,05 / 1,3), carga (`ChargeMultiplier` 1,7 / 2,1 / 2,6), contraataque tras parry (×1,5), por la espalda (×1,3), armadura de frente (20 %), guardia del goblin (25 %), elementos.

### 3.3 Crítico

| Qué | Fórmula | Constantes | Ejemplos |
|---|---|---|---|
| Probabilidad | 5 % + 0,2 % × E(SUE), con tope 40 % (pasivas incluidas) | `CritBase` 0,05, `CritPerLuck` 0,002, `CritCap` 0,40 | SUE 1: 5,2 %. SUE 20: 9 %. SUE 99: 19,9 % |
| Multiplicador | 1,5 + 0,005 × E(DES) en golpes físicos; 1,5 + 0,005 × E(INT) en magia y curación | `CritMultBase` 1,5, `CritMultPerPoint` 0,005 | DES 10: ×1,55. DES 99: ×1,87 |
| Daño medio por golpe | × (1 + probabilidad × (multiplicador − 1)) | | Ladrón nivel 30: × 1,069 |

La Suerte decide **si** sale el crítico; la Destreza (o la Inteligencia) decide **cuánto** duele. Sube el 0,1 % por punto de HABILIDADES §4.1 a 0,2 %: con 0,1 %, 99 de Suerte daba +7,5 % de probabilidad y nadie lo notaba. Sigue siendo "poco" (DISENO.md): el crítico fuerte viene de las pasivas condicionadas.

### 3.4 Movimiento y defensa (Destreza y Fuerza)

| Qué | Fórmula | Constantes | Con 10 | Con 99 |
|---|---|---|---|---|
| Velocidad de ataque | velocidad del arma × (0,97 + 0,003 × E(DES)); el total sigue con el tope `MaxAttackSpeed` 1,35 | `AttackSpeedBase` 0,97, `AttackSpeedPerDex` 0,003 | ×1,00 | ×1,19 |
| Vigor del paso rápido | `DodgeVigor` × factor de peso × (1,03 − 0,003 × E(DES)) | `DodgeVigorBase` 1,03, `DodgeVigorPerDex` 0,003 | 18 | 14,5 |
| Invulnerabilidad del paso rápido | 0,23 + 0,001 × E(DES) s, con tope 0,30 | `DodgeInvulnBase`, `DodgeInvulnPerDex`, `DodgeInvulnMax` | 0,24 s | 0,30 s |
| Vigor por daño bloqueado | `…VigorPerDamage` del arma o escudo × (1,05 − 0,005 × E(FUE)) | `BlockVigorBase` 1,05, `BlockVigorPerStr` 0,005 | ×1,00 | ×0,68 |
| Tiempo de levantarse tras caer | según peso (estilos_de_arma.md) × (1,03 − 0,003 × E(DES)) | mismas que el paso rápido | ×1,00 | ×0,81 |

La invulnerabilidad sube poco y con tope por debajo de la duración del paso (0,32 s): esquivar sigue siendo leer el momento, no tener más margen.

### 3.5 Forcejeo (la cuenta que ya existe)

`CombatRules.Shove` no cambia; solo sus dos entradas dejan de ser constantes:

- **Empuje** = E(FUE) + peso del arma + potencia del movimiento (antes `PlayerStrength` = 10).
- **Aplomo** = peso total + E(CON) (antes `PlayerConstitution` = 10).
- Umbrales igual que hoy: tambalea desde 0,6, retrocede desde 1, sale despedido desde 1,6.

Empujón con un arma de peso 3 y sin potencia extra, contra los enemigos de hoy (`EnemyConstitution` 10):

| FUE (E) | Goblin (8 + 10) | Lobo (10 + 10) | Jefe hobgoblin (30 + 10) |
|---|---|---|---|
| 10 (arena de hoy) | 0,72 tambalea | 0,65 tambalea | 0,33 nada |
| 20 (nivel 10) | 1,28 retrocede | 1,15 retrocede | 0,58 nada |
| 40 (nivel 30) | 2,39 despedido | 2,15 despedido | 1,08 retrocede |
| 74,5 (FUE 99) | 4,31 despedido | 3,88 despedido | 1,94 despedido → ver §5.5 |

Lanzar con pesados (estilos_de_arma.md): no hace falta fórmula nueva, la potencia del pesado entra como "potencia del movimiento". Mandar a volar a un goblin con un empujón pide FUE ~26 con arma común, o menos con martillo o con un bufo: no es de nivel 1, como pidió el autor.

### 3.6 Carga

`Capacidad (kg) = 30 + 1,5 × E(FUE)`. Constantes `CarryBase` 30, `CarryPerStr` 1,5. FUE 1: 31,5 kg; 10: 45 kg; 40: 90 kg; 99: 142 kg. Afecta al inventario y la mochila, no a la armadura (`armaduras_y_equipo.md`, decisión 4). Pasarse: más lento y paso rápido más caro; el detalle queda para el sistema de inventario.

### 3.7 Resistencia a estados

`Reducción de duración = E ÷ (E + 150)`. Constante `StatusResistK` 150. No reduce el daño por segundo, solo cuánto dura.

| Estados | Estadística |
|---|---|
| Veneno, Sangrado, Quemadura | CON |
| Maldición, Miedo, Silencio | SAB |
| Aturdimiento, Congelación, Ralentización | promedio de CON y SAB |

| E | 1 | 10 | 20 | 40 | 50 | 74,5 |
|---|---|---|---|---|---|---|
| Reducción | 0,7 % | 6,2 % | 11,8 % | 21,1 % | 25 % | 33,2 % |

- Se multiplica con lo demás: Bendición (−50 %), resistencia mágica de la armadura ligera para Maldición y Miedo.
- La resistencia al control de 5 s (DECISIONES) es aparte y no depende de estadísticas. HABILIDADES §1.2 todavía dice 6 s: hay que corregirlo.
- En la arena, con 10, los estados duran un 6 % menos que hoy. Es un cambio aceptable; si molesta, se usa `E − 10` con mínimo 0.

### 3.8 Qué pasa con las constantes de hoy

| Hoy (`CombatTuning`) | Con esta propuesta |
|---|---|
| `PlayerHealth` 100 | Vida máxima (§3.1); 100 con CON 10 al nivel 1 |
| `PlayerVigor` 100, `VigorRegen` 42 | Vigor máximo y regeneración (§3.1); 100 y 42 con CON 10 |
| `PlayerMana` 100, `ManaRegenFactor` 0,3 | Maná con INT y regeneración con SAB; 100 y 12,5 con 10 |
| `PlayerStrength` 10, `PlayerConstitution` 10 | E(FUE) y E(CON) del personaje |
| `DodgeInvulnerable` 0,24 | §3.4; 0,24 con DES 10 |
| `ShieldVigorPerDamage` y demás de bloqueo | × factor de FUE; igual con 10 |
| `ReferenceDamage` 12, vida de enemigos en golpes | No cambian: la potencia típica de nivel 1 es 1,03 |
| `EnemyConstitution` 10 | Sigue en 10 para tier F; sube con el tier y con jefes (decisión 7) |
| Costo de vida del Brujo | En % de la vida máxima, no en puntos (§5.5) |
| Daño de enemigos en % de la vida (`enemigos.md`) | Vida de referencia por tier = media de las builds típicas a mitad del tier: F 113, E 157, D 201, C 242, B 281, A 315, S 342 |

---

## 4. Builds de ejemplo

Supuestos para comparar solo estadísticas:
- **Mismo arma de referencia** en todos los niveles (12 de daño). El tier del equipo multiplica todo y lo compensan los enemigos de ese tier; por eso no se incluye.
- **Básico** = 12 × P (primer golpe de la cadena). **Pesado** = básico × 2,6 (carga 3). En Hechicero, Brujo y Sanador es la potencia de hechizo o curación (100 %); el básico propio del foco es la mitad.
- **Vida efectiva** = vida ÷ (1 − reducción de armadura común de su tier): ligera 17 %, media 26 %, pesada 36 % (`armaduras_y_equipo.md`). Guerrero y Sanador con media, Caballero con pesada, el resto ligera.
- **Índice** = P × velocidad × factor de crítico × vida efectiva. La velocidad incluye la penalización de armadura (media −10 %, pesada −15 %). Es una medida para comparar, no un número del juego.
- Reparto por proporciones fijas, respetando el tope por nivel: Guerrero FUE 50 % / CON 35 % / DES 15 %; Caballero CON 50 / FUE 35 / SAB 15; Luchador DES 50 / CON 30 / FUE 20; Ladrón DES 50 / SUE 30 / CON 20; Tirador DES 55 / CON 25 / SUE 20; Hechicero INT 55 / CON 25 / SAB 20; Brujo INT 45 / CON 35 / SAB 20; Sanador SAB 55 / CON 30 / INT 15. Sirve también como reparto sugerido y para los viewers del chat.

#### Guerrero

| Nv | Reparto (lo no listado está en 1) | Vida | Vigor | Maná | Básico | Pesado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | FUE 11, DES 4, CON 8 | 94 | 96 | 82 | 12,4 | 32,1 | 5,2 % × 1,52 | 127 | 119 |
| 10 | FUE 20, DES 7, CON 14 | 121 | 108 | 82 | 15,6 | 40,6 | 5,2 % × 1,53 | 164 | 195 |
| 30 | FUE 40, DES 13, CON 28 | 183 | 136 | 82 | 22,8 | 59,3 | 5,2 % × 1,56 | 247 | 439 |
| 60 | FUE 70, DES 22, CON 49 | 276 | 178 | 82 | 30,0 | 78,0 | 5,2 % × 1,61 | 373 | 897 |
| 100 | FUE 99, DES 39, CON 83 | 368 | 213 | 82 | 35,2 | 91,6 | 5,2 % × 1,70 | 498 | 1482 |

#### Caballero

| Nv | Reparto | Vida | Vigor | Maná | Básico | Pesado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | FUE 8, SAB 4, CON 11 | 103 | 102 | 82 | 11,3 | 29,3 | 5,2 % × 1,50 | 161 | 128 |
| 10 | FUE 14, SAB 7, CON 20 | 139 | 120 | 82 | 13,4 | 34,9 | 5,2 % × 1,50 | 217 | 206 |
| 30 | FUE 28, SAB 13, CON 40 | 219 | 160 | 82 | 18,5 | 48,0 | 5,2 % × 1,50 | 342 | 447 |
| 60 | FUE 49, SAB 22, CON 70 | 309 | 200 | 82 | 26,0 | 67,7 | 5,2 % × 1,50 | 483 | 889 |
| 100 | FUE 83, SAB 39, CON 99 | 392 | 229 | 82 | 32,3 | 84,1 | 5,2 % × 1,50 | 613 | 1403 |

#### Luchador

| Nv | Reparto | Vida | Vigor | Maná | Básico | Pesado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | FUE 5, DES 11, CON 7 | 91 | 94 | 82 | 12,4 | 32,1 | 5,2 % × 1,55 | 110 | 117 |
| 10 | FUE 9, DES 20, CON 12 | 115 | 104 | 82 | 15,6 | 40,6 | 5,2 % × 1,60 | 139 | 191 |
| 30 | FUE 17, DES 40, CON 24 | 171 | 128 | 82 | 22,8 | 59,3 | 5,2 % × 1,70 | 206 | 442 |
| 60 | FUE 29, DES 70, CON 42 | 255 | 164 | 82 | 30,0 | 78,0 | 5,2 % × 1,80 | 307 | 920 |
| 100 | FUE 50, DES 99, CON 72 | 352 | 202 | 82 | 35,2 | 91,6 | 5,2 % × 1,87 | 424 | 1553 |

#### Ladrón

| Nv | Reparto | Vida | Vigor | Maná | Básico | Pesado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | DES 11, CON 5, SUE 7 | 85 | 90 | 82 | 12,4 | 32,1 | 6,4 % × 1,55 | 102 | 110 |
| 10 | DES 20, CON 9, SUE 12 | 106 | 98 | 82 | 15,6 | 40,6 | 7,4 % × 1,60 | 128 | 179 |
| 30 | DES 40, CON 17, SUE 24 | 150 | 114 | 82 | 22,8 | 59,3 | 9,8 % × 1,70 | 181 | 400 |
| 60 | DES 70, CON 29, SUE 42 | 216 | 138 | 82 | 30,0 | 78,0 | 13,4 % × 1,80 | 260 | 828 |
| 100 | DES 99, CON 50, SUE 72 | 319 | 180 | 82 | 35,2 | 91,6 | 17,2 % × 1,87 | 384 | 1548 |

#### Tirador

| Nv | Reparto | Vida | Vigor | Maná | Básico | Pesado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | DES 11, CON 7, SUE 5 | 91 | 94 | 82 | 12,4 | 32,1 | 6,0 % × 1,55 | 110 | 117 |
| 10 | DES 20, CON 11, SUE 10 | 112 | 102 | 82 | 15,6 | 40,6 | 7,0 % × 1,60 | 135 | 188 |
| 30 | DES 40, CON 22, SUE 19 | 165 | 124 | 82 | 22,8 | 59,3 | 8,8 % × 1,70 | 199 | 437 |
| 60 | DES 70, CON 39, SUE 32 | 246 | 158 | 82 | 30,0 | 78,0 | 11,4 % × 1,80 | 296 | 930 |
| 100 | DES 99, CON 66, SUE 56 | 343 | 196 | 82 | 35,2 | 91,6 | 15,6 % × 1,87 | 413 | 1645 |

#### Hechicero

| Nv | Reparto | Vida | Vigor | Maná | Potencia | Hechizo cargado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | INT 11, SAB 5, CON 7 | 91 | 94 | 102 | 12,4 | 32,1 | 5,2 % × 1,55 | 110 | 116 |
| 10 | INT 20, SAB 10, CON 11 | 112 | 102 | 120 | 15,6 | 40,6 | 5,2 % × 1,60 | 135 | 181 |
| 30 | INT 40, SAB 19, CON 22 | 165 | 124 | 160 | 22,8 | 59,3 | 5,2 % × 1,70 | 199 | 391 |
| 60 | INT 70, SAB 32, CON 39 | 246 | 158 | 200 | 30,0 | 78,0 | 5,2 % × 1,80 | 296 | 772 |
| 100 | INT 99, SAB 56, CON 66 | 343 | 196 | 229 | 35,2 | 91,6 | 5,2 % × 1,87 | 413 | 1268 |

#### Brujo

| Nv | Reparto | Vida | Vigor | Maná | Potencia | Hechizo cargado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | INT 10, SAB 5, CON 8 | 94 | 96 | 100 | 12,0 | 31,2 | 5,2 % × 1,55 | 113 | 116 |
| 10 | INT 18, SAB 9, CON 14 | 121 | 108 | 116 | 14,9 | 38,7 | 5,2 % × 1,59 | 146 | 186 |
| 30 | INT 36, SAB 17, CON 28 | 183 | 136 | 152 | 21,4 | 55,5 | 5,2 % × 1,68 | 220 | 406 |
| 60 | INT 63, SAB 29, CON 49 | 276 | 178 | 193 | 28,7 | 74,7 | 5,2 % × 1,78 | 333 | 829 |
| 100 | INT 99, SAB 45, CON 77 | 360 | 207 | 229 | 35,2 | 91,6 | 5,2 % × 1,87 | 433 | 1329 |

#### Sanador

| Nv | Reparto | Vida | Vigor | Maná | Potencia de curación | Cargado | Crítico | Vida efectiva | Índice |
|---|---|---|---|---|---|---|---|---|---|
| 1 | INT 4, SAB 11, CON 8 | 94 | 96 | 88 | 12,4 | 32,1 | 5,2 % × 1,52 | 127 | 121 |
| 10 | INT 8, SAB 20, CON 13 | 118 | 106 | 96 | 15,6 | 40,6 | 5,2 % × 1,54 | 159 | 192 |
| 30 | INT 15, SAB 40, CON 26 | 177 | 132 | 110 | 22,8 | 59,3 | 5,2 % × 1,57 | 239 | 421 |
| 60 | INT 25, SAB 70, CON 46 | 267 | 172 | 130 | 30,0 | 78,0 | 5,2 % × 1,62 | 361 | 838 |
| 100 | INT 45, SAB 99, CON 77 | 360 | 207 | 170 | 35,2 | 91,6 | 5,2 % × 1,73 | 486 | 1332 |

El Sanador tiene poca reserva y mucha regeneración (SAB): es su identidad, no un error. Su regeneración de maná va de 12,75 a 28,6 por segundo.

---

## 5. Balance

### 5.1 Crecimiento por nivel (solo estadísticas, media de las ocho builds)

| Nv | Daño | Vida efectiva | Índice |
|---|---|---|---|
| 1 | ×1,00 | ×1,00 | ×1,00 |
| 10 | ×1,27 | ×1,27 | ×1,61 |
| 30 | ×1,90 | ×1,90 | ×3,59 |
| 60 | ×2,62 | ×2,81 | ×7,32 |
| 100 | ×3,22 | ×3,82 | ×12,28 |

Objetivo propuesto: **nivel 10 ≤ ×1,3 en daño y en vida** (cumple), para que los goblins del rango F sigan siendo un peligro de 1 a 15. A nivel 100, las estadísticas son una parte del poder: el equipo de tier S rinde unas 17 veces el de F (×1,6 por tier) y los enemigos escalan con él.

### 5.2 Dispersión entre clases

**Objetivo: cada build típica a ±15 % de la media del índice, en cada nivel.** Hechicero, Brujo y Sanador se miden además en sus propios términos (§5.3).

| Nv | Guerrero | Caballero | Luchador | Ladrón | Tirador | Hechicero | Brujo | Sanador | Media | Mayor ÷ menor |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | +0,7 % | +8,8 % | −1,2 % | −7,1 % | −0,8 % | −1,5 % | −1,3 % | +2,5 % | 118 | 1,17 |
| 10 | +2,7 % | +8,8 % | +0,8 % | −5,9 % | −0,8 % | −4,7 % | −1,8 % | +1,0 % | 190 | 1,16 |
| 30 | +3,8 % | +5,7 % | +4,5 % | −5,5 % | +3,3 % | −7,5 % | −4,0 % | −0,4 % | 423 | 1,14 |
| 60 | +3,9 % | +3,1 % | +6,6 % | −4,0 % | +7,8 % | −10,6 % | −4,0 % | −2,9 % | 863 | 1,20 |
| 100 | +2,5 % | −2,9 % | +7,5 % | +7,2 % | +13,8 % | −12,2 % | −8,0 % | −7,8 % | 1445 | 1,30 |

Cumple en todos los niveles. Los dos bordes, al nivel 100:
- **Tirador +13,8 %**: la Destreza llega al tope y el resto va a CON. Además pelea de lejos, que el índice no mide. Es el primero a vigilar; si se pasa, la salida es que las armas a distancia usen `PotencyPerPoint` 0,025 (decisión 9).
- **Hechicero −12,2 %**: el índice no cuenta el maná. Ver §5.3.

Lo que el índice no mide, y no tiene que medir: el bloqueo del Caballero, el ki del Luchador, el sigilo del Ladrón, la distancia del Tirador. Eso lo equilibran las habilidades y pasivas (presupuesto de HABILIDADES, banda 0,85-1,15).

### 5.3 Magos y Sanador en sus propios términos

Medida: lo que pueden gastar en una pelea de 30 s (maná + 30 s de regeneración) × potencia.

| Nv | Hechicero | Brujo | Sanador |
|---|---|---|---|
| 1 | 453 | 438 | 485 |
| 10 | 643 (×1,42) | 600 (×1,37) | 710 (×1,46) |
| 30 | 1145 (×2,5) | 1032 (×2,4) | 1349 (×2,8) |
| 100 | 2719 (×6,0) | 2543 (×5,8) | 3019 (×6,2) |

Por hechizo crecen como el cuerpo a cuerpo (×2,9 frente a ×3,2), y la cantidad de hechizos crece aparte porque INT y SAB suben la reserva y la regeneración. Eso compensa el −8 % a −12 % del índice a nivel alto. El cuerpo a cuerpo no tiene ese techo: su básico no gasta nada fuera del vigor.

### 5.4 Extremos

| Build | Nv | Reparto | Vida efectiva | Daño (P × vel. × crít.) | Índice | Frente a la media |
|---|---|---|---|---|---|---|
| Cañón de cristal | 30 | DES 40, SUE 40, CON 1 | 123 | 2,26 | 278 | −34 % |
| Cañón de cristal | 100 | DES 99, SUE 99, FUE 23, CON 1 | 207 | 4,11 | 852 | −41 % |
| Tanque puro | 30 | CON 40, FUE 40, armadura pesada | 342 | 1,61 | 552 | +30 % |
| Tanque puro | 100 | CON 99, FUE 99, SAB 23, pesada | 613 | 2,49 | 1528 | +6 % |
| Tanque sin daño | 100 | CON 99, SAB 99, SUE 23, pesada | 613 | 0,63 | 388 | −73 % |

Lectura:
- Volcar todo en Suerte no paga: el cañón de cristal de nivel 100 pega solo 2 % más que el Ladrón típico y tiene la mitad de vida efectiva. Con 172 de vida, el golpe rojo de un jefe de su tier lo deja fuera.
- El tanque puro de nivel 30 queda +30 %: la armadura pesada hace mucho y FUE + CON son las dos estadísticas "de cuerpo". Es aceptable porque paga con lentitud (−15 % de ataque y de movimiento, paso rápido corto y caro) y no tiene crítico ni habilidades de daño; un grupo lo necesita igual. Si en pruebas se siente obligatorio, se baja `HealthPerCon` a 2,5.
- El tanque sin daño no mata nada: cumple su papel solo en grupo.

### 5.5 Abusos y la regla que los frena

| Abuso | Qué pasaría | Regla |
|---|---|---|
| Todo en una estadística al empezar | Nivel 10 con DES 39: básico 22,4 (×1,44 sobre la build típica) | Tope 10 + nivel |
| Todo en una a nivel alto | Una estadística a 200 | Tope 99 y la mitad sobre 50 |
| Suerte para crítico | Crítico casi seguro | 0,2 % por punto, tope 40 % con pasivas; SUE 99 da 19,9 % |
| Armas medias con "la mejor de dos" | La espada sería la mejor arma de todos | Promedio de FUE y DES |
| Lanzar al jefe con Fuerza | FUE 99 manda a volar al jefe de F (1,94) | Jefes: como mucho "retrocede"; la CON de enemigos sube con el tier (decisión 7) |
| Invulnerabilidad infinita con Destreza | Paso rápido sin riesgo | Tope 0,30 s, menor que la duración del paso |
| Costo de vida del Brujo | Con mucha CON, pagar con vida sale gratis | Costo en % de la vida máxima |
| Reasignar a Suerte antes de abrir cofres | Botín de Suerte alta sin pelear con ella | La Suerte del botín se fija al entrar a la mazmorra; el templo cobra y no está dentro |
| Velocidad con DES y bufos | Golpes cada 0,2 s | `MaxAttackSpeed` 1,35 (ya existe) |
| Carisma en las clases base | Puntos perdidos | Avisar en el reparto sugerido (HABILIDADES, observación 8) |

### 5.6 Qué puede y qué no un nivel 10 en la arena de hoy

Sin armadura (la arena todavía no la aplica al jugador), arma común de 12, enemigos de `Enemies.cs`: goblin y lobo 48 de vida, jefe 300; garrote 13, mordida en salto 12, golpe del jefe 20, golpe rojo 30.

| | Hoy (FUE 10, CON 10) | Guerrero nv 1 | Guerrero nv 10 | Ladrón nv 10 | Caballero nv 10 | Hechicero nv 10 |
|---|---|---|---|---|---|---|
| Golpes para un goblin o lobo | 4 | 4 | 3 | 3 | 4 | 6 (básico del foco) |
| Básicos para el jefe | 23 | 22 | 18 | 18 | 21 | — |
| Pesados a carga 3 para el jefe | 10 | 10 | 8 | 8 | 9 | 8 hechizos cargados |
| Garrotazos que aguanta | 8 | 8 | 10 | 9 | 11 | 9 |
| Golpes del jefe que aguanta | 5 | 5 | 7 | 6 | 7 | 6 |
| Golpes rojos que aguanta | 4 | 4 | 5 | 4 | 5 | 4 |

**Puede**: matar un goblin con una cadena de tres en vez de cuatro; hacer retroceder goblins y lobos con un empujón (FUE 20); aguantar dos o tres errores más contra un grupo de goblins.
**No puede**: pelear con el jefe sin leerlo (cinco golpes rojos y está muerto, y llegan en combo); moverlo con un empujón (0,58, ni tambalea); atravesar la armadura de frente o la guardia del goblin con números (siguen dejando pasar 20 % y 25 %); ignorar el vigor (el Guerrero gana 12 de vigor máximo sobre su nivel 1, no un bolsillo infinito).

---

## 6. Lo que necesita el prototipo

### 6.1 Core (solo nombres)

- `Stat` (enum: Strength, Dexterity, Intelligence, Wisdom, Constitution, Charisma, Luck).
- `StatBlock`: valores, nivel, puntos sin gastar; `Spend(stat)`, `CanSpend(stat)`, `Effective(stat)`, `Reset()` (para el templo).
- `StatTuning`: todas las constantes de este documento.
- `StatRules`: `PointsAt(level)`, `CapAt(level)`, `Effective(value)`, `MaxHealth`, `MaxVigor`, `VigorRegen`, `MaxMana`, `ManaRegen`, `Potency(value)`, `ScalingStatOf(WeaponFamily)`, `CritChance`, `CritMultiplier(kind)`, `AttackSpeedFactor`, `DodgeVigorFactor`, `DodgeInvulnerable`, `BlockVigorFactor`, `CarryCapacity`, `StatusResist(Status)`, `Push`, `Poise`.
- `SuggestedBuild(class, level)`: el reparto por proporciones de §4 (viewers del chat y "reparto sugerido").
- Tirada de crítico con el azar inyectado, como el resto de Core.
- Guardado: subir la versión y migrar las partidas viejas a nivel 1 con el reparto sugerido.
- Reemplazar los usos de `PlayerHealth`, `PlayerVigor`, `VigorRegen`, `PlayerMana`, `ManaRegenFactor`, `PlayerStrength`, `PlayerConstitution` por `StatRules`.

### 6.2 Prueba de balance (EditMode)

1. Con 10 en todo al nivel 1, cada valor derivado iguala la arena de hoy: vida 100, vigor 100, regeneración 42, maná 100, potencia 1, factores de bloqueo y paso rápido 1, invulnerabilidad 0,24 (maná 12,5, tolerancia 0,1).
2. `PointsAt` y `CapAt` dan la tabla de §2.1; `Spend` no deja pasar el tope ni gastar de más.
3. Las ocho `SuggestedBuild` en los niveles 1, 10, 30, 60 y 100: índice dentro de ±15 % de la media.
4. Media del daño y de la vida efectiva a nivel 10 ≤ ×1,3 del nivel 1.
5. Topes: crítico ≤ 40 %, invulnerabilidad ≤ 0,30 s, velocidad ≤ 1,35, resistencia < 34 %.
6. El cañón de cristal de nivel 100 tiene menos del 60 % de la vida efectiva media; ningún reparto legal a nivel 10 supera ×1,35 el daño de la build típica.
7. Un empujón del jugador nunca da "despedido" contra un jefe.

### 6.3 Arena

Un panel de prueba (tecla de depuración) con: nivel (1, 10, 30, 60, 100 o deslizador), botón por clase que carga su `SuggestedBuild`, más y menos por estadística respetando el tope, y "volver al de hoy" (nivel 1, FUE 10, CON 10). Al lado, en vivo: vida, vigor, maná, regeneraciones, básico y pesado del arma en mano, crítico, empuje contra goblin, lobo y jefe. Así el autor arma una build y la prueba sin tocar código. El panel es presentación (Game); las cuentas, de `StatRules`.

---

## 7. Decisiones para el autor

| # | Decisión | Recomendación |
|---|---|---|
| 1 | Puntos: 20 al crear y 2 por nivel, o 3 por nivel con tramos (§2.2) | **20 + 2 por nivel.** Crece más parejo en niveles bajos |
| 2 | Tope por estadística de 10 + nivel | **Sí.** Es lo que impide volcar todo al principio |
| 3 | Cada punto sobre 50 vale la mitad | **Sí.** Empuja a repartir a nivel alto |
| 4 | Agilidad: no es una estadística; el paso rápido y el levantarse los da Destreza | **Sí, sin octava estadística.** El templo ya tiene siete lámparas (MUNDO.md) |
| 5 | Crítico: Suerte 0,2 % por punto (antes 0,1 %); el multiplicador por Destreza o Inteligencia | **Sí.** Suerte = si sale; Destreza = cuánto duele |
| 6 | Armas medias escalan con el promedio de FUE y DES | **Sí.** Evita que la espada sea siempre la mejor |
| 7 | Jefes: un empujón como mucho los hace retroceder; la Constitución de enemigos sube con el tier | **Sí.** Mandar a volar es para enemigos comunes, a lo anime |
| 8 | Puntos extra al ganar la misión de ascenso de rango (+5) | **No por ahora.** Se puede sumar después como premio sin romper las tablas |
| 9 | Si en pruebas el Tirador se pasa, las armas a distancia escalan con 0,025 por punto | **Esperar a probar.** Hoy está dentro del objetivo |
| 10 | Costos de vida del Brujo en % de la vida máxima | **Sí.** |
| 11 | La Suerte del botín se fija al entrar a la mazmorra | **Sí.** Cierra el abuso de reasignar antes de abrir cofres |
| 12 | Vida +1 por nivel aunque no se suba Constitución | **Sí.** Sin eso un mago de nivel 100 tiene la vida de uno de nivel 30 |

Si se aprueba, hay que poner al día: HABILIDADES §1.2 (fórmula de potencia y resistencia al control de 5 s), §4.1 (crítico 0,2 %) y §4.2 (reemplazar el supuesto de base 5 y 3 por nivel; los repartos de §4.5 se rehacen con el tope por nivel), y DISENO.md (tabla de estadísticas).
