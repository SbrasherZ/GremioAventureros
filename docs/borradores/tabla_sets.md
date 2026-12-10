# Tabla de sets: clase × rareza × sexo (borrador, 2026-12-09)

Leyenda: **B** = hay script y hoja en Blender, **U** = FBX importado en `Juego/Assets/Resources/Armaduras/`, **J** = lo que el juego muestra hoy (leído del código: `Core/Armoury.cs`, `HeavyArmour.*.cs`, `AdventurerFigure.Inventory.cs` `ModelOf`, `AdventurerFigure.cs` `DressAs`). «Peso» = lo que compra o lleva por sí misma la clase (`ArmouryTuning.WeightOf`/`Wearable`): Guerrero cuero/malla/placas (por nombre), Caballero malla/placas, Pugilista y Ladrón tela/cuero (por defecto tela y cuero), Tirador tela o cuero (por nombre y arma), Hechicero/Brujo tela, Sanador tela o cuero. «Sin modelo» = solo se ve el uniforme escolar y el peso en cómo se mueve.
Una pieza con modelo propio solo tapa su casilla; el resto del cuerpo sigue con el uniforme (mano, pierna y pie de tela de hombre no tienen modelo salvo el set del tirador).

## Mujer
| Clase (peso) | Común | Poco común | Rara |
|---|---|---|---|
| Guerrero (cuero/malla/placas) | malla: oso ✔B(raro) ✔U ✔J; cuero: cuero_comun ✔✔✔; placas: caballero ✔✔✔ | malla oso ✔✔✔; cuero halcon ✔✔✔; placas caballero ✔✔✔ | malla oso ✔✔✔; cuero zarza ✔✔✔; placas caballero ✔✔✔ |
| Caballero (malla/placas) | placas caballero ✔✔✔; malla: sin modelo (oso solo para Guerrero) | igual | igual |
| Pugilista (tela) | grulla ✔B(raro) ✔U ✔J | grulla (el mismo) | grulla; `luchador_rara_hydrogen.py` ✔B, sin FBX, sin código |
| Ladrón (cuero) | cuero_comun_s0..7 ✔✔✔ | halcon ✔✔✔ (diseñado «Épico») | zarza ✔✔✔ |
| Tirador (tela o cuero) | arquera_comun (+4 cascos, +6 vestidos) ✔✔✔; cuero como Ladrón | arquera_poco ✔✔✔ | arquera_rara ✔✔✔ |
| Hechicero / Brujo (tela) | maga_comun (túnica) ✔✔✔ | vestido_maga ✔✔✔ | bruja ✔✔✔ (Épico+ usa el mismo) |
| Sanador (tela o cuero) | usa maga_comun (túnica de maga) | usa vestido_maga; `peregrino_f` ✔B, sin FBX, sin código | usa bruja; `custodia_f` ✔B, sin FBX, sin código |

## Hombre
| Clase (peso) | Común | Poco común | Rara |
|---|---|---|---|
| Guerrero | malla: sin modelo; cuero: cuero_jubon ✔✔✔; placas: peto_placas ✔B ✔U ✔J (genérico) | malla y cuero: sin modelo; placas peto_placas | igual que Poco común |
| Caballero | placas peto_placas (genérico); malla sin modelo | igual | igual |
| Pugilista (tela) | usa tunica_maga_m (solo el pecho) | igual | igual |
| Ladrón (cuero) | cuero_jubon/brazales/pantalon/botas ✔✔✔ (un solo set) | sin modelo | sin modelo |
| Tirador | arquero_comun_s0..11 ✔✔✔ (sin casco); cuero: como Ladrón | montaraz `arquero_poco_m.py` s0..7 ✔B ✔U ✔J (2026-12-09, sin revisión del autor; sin capucha puesta); cuero como Ladrón | usa el montaraz (atajo) |
| Hechicero / Brujo | tunica_maga_m s0..7 + sombrero_mago_m ✔✔✔ | igual | igual |
| Sanador | usa tunica_maga_m | usa tunica_maga_m; `peregrino_m` ✔B ✔U, ✘J | usa tunica_maga_m; `custodia_m` ✔B ✔U, ✘J |

## Huecos (por impacto)
1. **Sanador, ambos sexos**: nadie ve peregrino ni custodia; hoy se viste de maga (Común/Poco común/Rara = túnica, vestido, bruja). Hombre: los FBX ya están importados y falta solo el código (`HeavyArmour.Healer.cs` y `ModelOf`); mujer: falta exportar `peregrino_f` y `custodia_f`.
2. **Guerrero hombre con malla y Caballero hombre**: malla sin modelo; las placas son el `peto_placas_m` genérico y una sola para las tres rarezas.
3. **Todo hombre Poco común y Raro**: tela = la misma túnica de maga (Pugilista, Tirador, Sanador); cuero = sin modelo. Hay un set de hombre por clase y solo en Común.
4. **Pugilista hombre**: solo el pecho cambia, sin vendas, piernas ni sandalias; no existe set de hombre.
5. **Mujer Pugilista y Guerrero**: un único modelo (grulla, oso, diseñados «Raro») para todas las rarezas; faltan sus Común y Poco común.
6. **Hechicero y Brujo idénticos** en modelo; Poco común mujer (vestido) solo cambia pecho; manos y piernas de mujer Común/Poco común sin modelo.
7. **Cuero hombre Poco común y Raro**, y **Tirador hombre sin casco**; **Caballero mujer con malla** sin modelo.

## Notas
- FBX importado sin camino en el código: `custodia_{pecho,piernas}_s0..7_m`, `custodia_{guantes,botas}_m`, `peregrino_*_m` (mismos nombres). Búsqueda de «custodia|peregrino» en `Juego/Assets/Scripts`: solo `AliasGen.cs` (nombres), ningún modelo.
- Hay `.py` sin FBX: `luchador_rara_hydrogen.py`, `custodia_sanador.py` y `peregrino_sanador.py` (mujer), `campana_sanador.py` (vestido civil, no armadura).
- `HeavyArmour.MagePieces` no mira la clase: el Sanador mujer en tela recibe el set del mago (y el Guerrero o Ladrón, si llevaran tela).
- `LeatherPiece` usa «halcon» para Poco común y «zarza» para Rara y mayores, pero `cuero_juegos.py` los define Zarza = Raro y Halcón = Épico; el Épico mujer cae en zarza.
- `WarriorPieces` y `CranePiece` exigen la clase exacta; `shortcut` anotado: todas las rarezas llevan el modelo único.
- Caballero con malla (`Wearable`) no tiene modelo ni siquiera de mujer (el oso exige `cls == Warrior`).
- Al mirarlo con vestido (`Style` 1) de tirador mujer se usa `arquera_vestido`; de otra clase/rareza el vestido muestra sus piernas con `DressLegs`.
