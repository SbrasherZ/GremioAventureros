# Recuerdos por NPC y charlas de necesidades (borrador, 2026-11-20, a confirmar por el autor)

Decidido por la sesión de charlas mientras el autor dormía, con lo que el autor ya aprobó: 500 recuerdos por NPC, olvido por importancia, recuerdos con el Jefe guardados para un futuro sistema de charla, y las mejoras 1 a 4 (guardado compacto, juntar lo repetido, chismes que viajan, «ya me lo contaste»).

## Qué se guarda por NPC
Cada recuerdo son números, no frases (mejora 1):
- `Kind`: qué pasó (misión ganada, misión perdida, casi muere, murió un amigo, duelo, venta buena, venta mala, compra, casa, pareja, salida con el Jefe, rechazo del Jefe, charla, chisme oído).
- `Other`: con quién (otro NPC o el Jefe, por id). `Place`: dónde (id de lugar o de misión). `Day`: día de juego.
- `Feeling`: orgullo, miedo, rencor, cariño, alegría, vergüenza.
- `Weight`: importancia de 1 a 5. `Count`: veces que pasó lo mismo (mejora 2: «fui 12 veces a la Cueva Húmeda»).
- `Heard`: de segunda mano y de quién (mejora 3). `ToldTo`: a quién ya se lo contó (mejora 4).

Tope: `MaxMemories = 500`. Olvido: peso 1 se va en unos 3 días, peso 3 en unas 3 semanas, peso 5 nunca (casi morir, la muerte de un amigo, la casa, una pareja). Si se llena, se borra el de menor `Weight × qué tan reciente`. Los recuerdos con el Jefe (`Other` = Jefe) se guardan igual que los demás y se pueden filtrar, para la futura charla del Jefe con un NPC.

## De qué hablan (datos reales)
Sus recuerdos, su hambre, sed, social y cansancio, la plata que le falta para su meta (parcela, etapa de la casa, arma), lo que lleva en la mochila.

## Cómo se arma la charla
Las conversaciones de 2 a 4 turnos ya escritas siguen siendo la base. Se suman conversaciones con huecos de datos (`{recuerdo}`, `{lugar}`, `{veces}`, `{falta}`, `{meta}`, `{objeto}`) y una condición (`necesita`: hambre, sed, cansancio, plata, o `recuerdo`: tipo). El que responde reacciona según la afinidad.

## Ejemplos
1. Recuerdo real (Ana casi muere en la Cueva Húmeda, peso 5):
   - Ana: «Todavía sueño con la Cueva Húmeda. Casi no salgo.»
   - Luis (amigo): «Esa vez te saqué yo a rastras, ¿te acuerdas?»
   - Ana: «Cómo olvidarlo. Te debo una.»
2. Chisme que viaja (Luis le cuenta a Marta; Marta lo guarda como «me contaron», a veces exagerado):
   - Marta, a otro: «Me contaron que Ana peleó sola contra diez goblins en la Cueva Húmeda.»
   - El otro: «¿Diez? Luis dijo tres.»
3. Necesidad real (Pedro con hambre 15 y 40 c, le faltan 200 para la parcela):
   - Pedro: «Tengo un hambre que me comería un slime crudo.»
   - Ana (afinidad alta): «Toma, me sobró pan. Invito yo.»
   - Pedro: «Gracias. Con lo que ahorro, me faltan 200 para la parcela.»
4. «Ya me lo contaste»:
   - Pedro: «¿Te conté lo de la Cueva Húmeda?»
   - Ana: «Tres veces, Pedro. Ya me lo sé de memoria.»

## Orden
Base (1 a 4) y necesidades primero; las mejoras 5 a 9 (consecuencias de la charla, decir y cumplir, humor del día, charlas lejanas sin texto, diario en la ficha) en tandas aparte. El guardado sube de versión y las partidas viejas empiezan con recuerdos vacíos.
