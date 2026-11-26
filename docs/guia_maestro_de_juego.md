# Guía de autoría del Maestro de Juego (encargos)

Cómo escribir encargos nuevos. El juego no usa ningún modelo de lenguaje en vivo: lee estos datos y los combina con reglas (`Core/Errands.cs`). Esta guía y su encargo de escritura sirven para generar contenido **durante el desarrollo**.

## Dónde van los datos
`Juego/Assets/Resources/Encargos/`: `biblioteca.json` (firmantes, objetos y recetas de mapa), `cazar.json`, `juntar.json`, `recuperar.json`. Se puede sumar un archivo nuevo sin tocar código. Después de editar, correr las pruebas `ErrandTests`: rechazan referencias rotas, huecos sin llenar y encargos sin mapa compatible.

## Lo que se puede sumar solo con datos
Firmantes, carteles, cantidades, paga (`Pay`), distancias, objetos de encargo (con su rareza), recetas de mapa que combinen etiquetas ya programadas, y combinaciones de metas y enemigos que ya existen.

## Lo que pide código o arte
| Costo | Qué |
|---|---|
| Código | Verbo nuevo (escoltar, seguir, proteger), complicación que cambie el comportamiento, etiqueta o pieza de mapa nueva |
| Código y arte, mediano | Objeto con modelo propio en 3D |
| Código y arte, caro | Bioma nuevo (el desierto está aprobado como segundo mapa exterior), enemigo o animal nuevo |

Mil carteles de «matá goblins» siguen siendo la misma partida: la variedad que se siente viene de verbos, complicaciones y mapas.

## Reglas de escritura
- Cartel corto, de 1 a 3 frases, en la voz de quien firma: un pueblerino no escribe como la Guardia.
- No repetir la paga (el cartel la muestra aparte) ni escribir a mano un número que ya pone un hueco `{id_del_objeto}`.
- No prometer lo que no existe: animales para rescatar, escoltas, personas perdidas.
- Rarezas: todo objeto nace con `Rarity`.
- Una variante floja no se borra: se enriquece o se vuelve más rara.

## Consejos de diseño por tipo
- **Cazar**: el cartel nombra el daño (grano, camino, ganado), no solo el enemigo. Patrulla chica antes del campamento: avisa de lo que viene.
- **Juntar**: la tensión viene de la distancia y del lugar; una patrulla opcional alcanza.
- **Recuperar**: decir quién lo perdió y dónde; que el objeto importe a alguien.

Un consejo que el juego deba cumplir siempre se convierte en un número con nombre o en una prueba; si no, queda solo acá.

## Encargo para generar más contenido
Para `agy` o un subagente, en desarrollo:

> Leé `docs/guia_maestro_de_juego.md` y los JSON de `Juego/Assets/Resources/Encargos/`. Sumá N encargos de tipo T usando solo especies, etiquetas, objetos y firmantes que ya existan (o declarando objetos y firmantes nuevos). No repitas frases de los carteles actuales. No toques código. Al final listá lo que agregaste.

Todo texto generado pasa por una lectura humana: salen repetidos, género mal puesto y errores.
