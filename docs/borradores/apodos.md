# Apodos de aventurero: más variedad (investigación)

Estado: programado el 2026-12-28 con otro reparto y sin sufijos japoneses; lo que vale es `DECISIONES.md`. Esto queda como la investigación de base.

## Qué hace hoy el generador

`AliasGen.cs` arma cada apodo con una de estas formas, con su peso sobre 100:

- Cosa + adjetivo (30): «Garra Gris», «Filo Certero».
- Animal + adjetivo (16): «Lobo Sereno».
- Animal de un lugar (16): «La Zorra de Ascuria».
- Cosa + elemento (18): «Garra de Roble».
- Verbo + objeto en una palabra (8): «Rompepuentes».
- Epíteto de rasgo + lugar (12): «El Prudente de Velacor».

Casi todo sale con dos palabras, y la mitad de las «cosas» son de la clase. Los adjetivos son los mismos para todos (unos 35). Por eso suenan parecidos: el patrón se nota aunque los sustantivos cambien. El nombre real (`NameGen`: Aldric, Tobias, Sen, Haruto, Dorian, Bram, Ren, Mira, Kaede, Lyra, Yuki, Elise) no entra al apodo. Eso hace que dos personas de la misma clase, con rasgos parecidos, tengan apodos de la misma familia.

## Lo encontrado en la web

Búsquedas hechas: cómo eligen nombre los jugadores japoneses, diminutivos en japonés y en español, y personajes de isekai. Fuente de cada dato abajo.

Japón (fuentes: blogs de idiomas, no académicas):
- Se acorta el nombre a una o dos sílabas y se agrega un sufijo. Ejemplos: Takeshi, Take. Ayumi, Ayu. [FluentU, japanese nicknames](https://www.fluentu.com/blog/japanese/japanese-nicknames/)
- Con -tsu o -chi al final, el sufijo puede mezclarse y la consonante se duplica (Katsuki, Kacchan). [CotoAcademy, How to Make a Japanese Nickname](https://cotoacademy.com/how-to-make-a-japanese-nickname-examples-rules-tips/)
- Sufijos: -chan para chicas, niños y amigos cercanos; -kun para chicos, compañeros; -tan, más infantil y a veces en broma. [CotoAcademy](https://cotoacademy.com/how-to-make-a-japanese-nickname-examples-rules-tips/)
- Algunos sufijos son marcas sociales más que apodos: dicen cómo te trata alguien, no cómo te llamas. [Lingopie](https://lingopie.com/blog/cute-japanese-nicknames/)
- Un artículo académico (George Mason, Pearlswig 2022) describe el mismo patrón de recorte a dos moras más sufijo. [PDF](https://orgs.gmu.edu/wpill/texts/issue_10/Pearlswig_2022.pdf) (solo lo vi en el resumen de búsqueda).

Español (fuentes: guías y textos de morfología):
- Lo más común es recortar el nombre: Manuel, Manu; Javier, Javi. [SpanishDict, Spanish Nicknames](https://spanishdict.com/guide/spanish-nicknames)
- Sufijo diminutivo -ito / -ita: Juan, Juanito; Ana, Anita. [De Gruyter, capítulo sobre formación de diminutivos](https://www.degruyterbrill.com/document/doi/10.1515/9783110792874-005/html)
- Mezclas de dos nombres: Juanma, Juanjo. Algunos apodos no salen del nombre completo (Pepe, Paco), así que no todo se puede derivar.

Jugadores (gamertags):
- Los gamertags suelen ser personales: bromas internas, referencias propias, o la evolución de un apodo anterior. [Red Bull, gamertags](https://www.redbull.com/int-en/whats-in-a-username-the-power-of-gamertags)
- Un estudio sobre nombres en juegos en línea (Crenshaw y Nardi) usa entrevistas a 20 jugadores; no pude leer sus resultados sobre el tema. [PDF](https://www.artifex.org/~bonnie/Crenshaw_Nardi_names.pdf)

Isekai:
- No encontré un catálogo de cómo se llaman los personajes que pasan de la vida real a un juego. Sí hay casos de jugadores que reencarnan con su identidad de juego, y un personaje que entra con su apodo de jugador (listas de MyAnimeList). [MyAnimeList, Video Game Isekai](https://myanimelist.net/stacks/42806)

No encontré:
- Datos de cuántos jugadores japoneses usan nombre real, sílabas o un nombre inventado. La única fuente sobre eso es un hilo de un foro con una anécdota.
- Un estudio que confirme que los nombres en juegos siguen un patrón por cultura.

Idea mía (no viene de las fuentes): usar el nombre real como base del apodo en parte de los casos, con el mismo recorte que describen las fuentes. Y que el jugador de «antes» deje un rastro en el apodo (un tag con número, un «_»).

## Tipos propuestos

Los porcentajes son propuesta mía. Suman 100.

1. **Dos palabras (el actual): 50 %.** Sin cambios en la regla; ayuda a que el gremio siga teniendo su sello.
   Ejemplos: Garra Gris, Lobo Sereno, Filo Certero, Velacor Errante, Garra de Roble, Hoja de Niebla, Brasa Fiel, Lirón Alegre, La Zorra de Ascuria, Ceniza Negra Tenaz, Luz Tardía, Yunque del Norte.

2. **Nombre variado (estilo japonés): 15 %.** Regla: se toma el nombre real, se recorta a una o dos sílabas y se agrega -chan, -kun o -tan. Si el nombre no suena japonés, la misma idea con una variación corta (Dorian, Dori). Se elige el sufijo por el rasgo: lealtad y afecto usan -chan, tono de broma -tan.
   Ejemplos: Ha-chan (Haruto), Kae-chan (Kaede), Yu-kun (Yuki), Ren-kun (Ren), Mi-chan (Mira), Tobi-kun (Tobias), Dori-kun (Dorian), Bra-chan (Bram), Eli-chan (Elise), Sen-chan (Sen), Ly-chan (Lyra), Al-kun (Aldric).

3. **Diminutivo (estilo español): 12 %.** Regla: el nombre con -ito / -ita, o recorte (Dori, Lyri). Solo con rasgos cálidos o de buen humor.
   Ejemplos: Mirita (Mira), Elisita (Elise), Lyrita (Lyra), Senito (Sen), Bramito (Bram), Renito (Ren), Yukita (Yuki), Tobito (Tobias), Aldito (Aldric), Dorianito (Dorian), Kaedita (Kaede), Dori (Dorian).

4. **Una sola palabra: 15 %.** Regla: una palabra compuesta del mismo vocabulario de la clase, sin adjetivo. Sirve para los que hablan poco.
   Ejemplos: Zarpazo, Brisalba, Ceniforte, Vientoclaro, Lunaveloz, Nieblabrava, Piedrafiel, Roblesombra, Espinacero, Cardoduro, Escarchasol, Nudohierro.

5. **Gamer (vida anterior): 8 %.** Regla: el nombre real o una palabra de la clase, más un rastro de jugador: número, guion bajo o una palabra de juego. Solo para personajes que se identifican como jugadores (rasgo de sabio, temerario o fanfarrón).
   Ejemplos: Ren_Zero9 (Ren), Yuki_Blade (Yuki), Dorian_X7, Tobi_Pro99 (Tobias), Mira_GG, Sen_Nexus, Lyra_xp, Bram_Tanque, Elise_Rush, Aldric_Hunter, Kaede_Ranked, Haruto_Ultra.

Notas: los sufijos -chan, -kun y -tan, y los tags con número, son los que más cambian el tono. Conviene no mezclar un tag numérico con un sufijo japonés en el mismo apodo.

Ninguno de los ejemplos es una persona real, un personaje conocido ni algo ofensivo. Revisar antes de usar: que no caiga en la lista `Famous`.

## Personalidad (Traits) y clase

- Diminutivo: optimista, leal, glotón, perezoso.
- Nombre variado: leal, protector, afortunado, perezoso.
- Una sola palabra: sabio, orgulloso, temerario, solitario.
- Gamer: sabio, temerario, fanfarrón.
- Dos palabras: como hoy, con la clase y los rasgos que ya usa.

La clase sigue dando la cosa o el verbo (Espada, Arco, Sigilo...). Los apodos de tipo gamer y de una sola palabra toman su vocabulario de la clase; los de nombre variado y diminutivo no usan vocabulario de clase, usan el nombre.

## Cómo siguen siendo únicos

Se mantiene la regla de hoy: `NewAlias` revisa los apodos ya dados y los del Jefe y del jugador (sin distinguir mayúsculas). Si el tipo elegido choca, se reintenta; si sigue chocando, se usa el número como hoy. Los tags gamer llevan un número para evitar choques.

## Partidas guardadas

Los apodos ya dados no cambian: `Adventurer.Alias` y el diccionario `aliases` se guardan (versión 68), y `EnsureNames` solo asigna apodo a quien no lo tiene. Los cambios valen solo para los apodos nuevos (NPC nuevos o que aún no se presentaron). No hace falta campo nuevo en el guardado; si se decide guardar el tipo de apodo, sube la versión y se migra.

## Dos preguntas para el autor

1. ¿Los sufijos japoneses (-chan, -kun) van en nombres de un mundo fantástico, o prefiere solo diminutivos en español?
2. ¿Los tags gamer pueden llevar números y guiones bajos (Ren_Zero9), o prefiere solo palabras?
