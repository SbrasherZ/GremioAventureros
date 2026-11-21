# Nadie sale sin pasar por el mostrador (plan, aprobado el 2026-11-21)

Decisión en `DECISIONES.md` (filas del 2026-11-21 «Nadie sale sin pasar por el mostrador» y «Kit inicial al llegar»). El kit inicial ya está hecho (`Guild.GiveStarterKit`). Esto es lo que falta, en encargos chicos, de a uno.

## Cómo está hoy (leído en el código)
- `GuildBootstrap.RequestMission` (`GuildBootstrap.cs`): el NPC llega a la fila del mostrador y elige. Si elige una mazmorra, entra al grupo con `JoinParty`. Si elige un encargo de uno, `Authorize` + `Depart` en el acto, sin nota y sin línea en el registro: esos son los «encargos fantasmas».
- Grupos (`GuildBootstrap.Recruit.cs`): uno a la vez. Etapas Recruiting → WalkingToSquare → WalkingToCounter → AtCounter (cerrado, con nota). Con el Jefe lejos del mostrador, la recepcionista revisa (`Review`).
- Reclutar: `NextRecruitCandidate` invita solo a NPC visibles en el salón o al sur del frente (`ReachableForRecruit`), ordenados por afinidad. `DecideRecruitOutcome` da «ocupado» a todo el que no esté Idle, Chatting, Gathering o Strolling (también al que va al mostrador, `ToCounter`). Con roce (`Affinity <= FrictionAffinity`) siempre dicen que no.
- Por qué nunca hay nadie libre: descansan 8 a 20 s en el salón (`HallRestMin/Max`) y salen a encargos de 2 a 6 h (1 h = 60 s).
- Riesgo: `Guild.Risk(party, mission)` da éxito, caer y morir.

## Encargos (en orden)
1. **Encargos de uno por la nota.** En `RequestMission`, el encargo de uno ya no sale en el acto: arma una solicitud de una persona que se cierra en el mostrador (reusar la tubería del grupo con meta 1, que cierra al llegar). Si la tubería está ocupada, espera en la fila y la atienden después. La nota es la misma (R = «falta gente»: pasa a reclutar). Con el Jefe lejos, la recepcionista la revisa como a los grupos. Línea en el registro al salir: «Kaede sale a «Escoltar carro» (rango F)». Prueba: un NPC con un encargo de uno no sale hasta que el Jefe aprieta E.
2. **Decidir si va solo.** Antes de pedir, calcula `Guild.Risk([a], m).death`. Umbral: 3 %; Fanfarrón o Temerario 8 %; Cauteloso 1 % (constantes con nombre). Si lo pasa, busca un encargo de un tier menor que lo cumpla (va solo) o arma grupo para el elegido. Prueba en EditMode de la regla pura (en `Core/`).
3. **A quién invita.** Amigos, después neutrales y, último, rivales: con un rival la charla de «roce» casi siempre termina en no (constante de probabilidad baja, no cero). Quien va al mostrador (`ToCounter`, no viewer) cuenta como libre. Quien llega al mostrador mientras se arma un grupo para algo que puede hacer, se suma tras una charla (puede negarse por el historial).
4. **R y la ciudad.** Después del salón y la plaza, buscar en toda la ciudad (sacar el límite de `ReachableForRecruit` o ampliarlo con rutas). Sin nadie: según hambre y plata decide «hoy no voy» (descanso largo hasta el día siguiente) o «voy igual» (vuelve a pedir solo). Constantes con nombre.

## Cuidado
- `GuildSimulationTests` ya falla («stuck in Strolling»). Todas las pruebas que esperan misiones solas sin el Jefe van a cambiar: con el Jefe ausente y sin recepcionista nadie sale. Revisar `LongGameTests`, `GuildSimulationTests`, `ViewerChatTests` (`!mision`), `TownPlayTests`.
- Los viewers: `!mision` también pasa por la nota.
