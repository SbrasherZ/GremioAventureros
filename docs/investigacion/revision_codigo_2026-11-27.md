# Revisión del código que nadie jugó (2026-11-27)

Chat `revision`. Alcance: `docs/PENDIENTE_DE_PROBAR.md` y los commits desde el 2026-11-25. Primera pasada con dos corridas de `agy` (Neon, solo lectura; la de reglas cortó por tiempo en su hallazgo 8), cada hallazgo comprobado después en el código. Ordenado por gravedad. **Sin revisar** (llegaron después de la primera pasada): guardado 56 (`a129fa8`), vitrina del mostrador y guardado 57 (`4bf3e34`), cripta caminable (`7a75f88`), `54498cc` y `f633186`.

## Arreglados (confirmados)

Probado con el editor abierto: las 945 pruebas de edición (944 bien, 1 omitida por los niveles de gráficos) y 23 pruebas en juego de tablón, tutorial, creador, salidas y adornos, todas bien. Tienen prueba propia el 2, la parte de ascenso del 1, el 7 y las variantes de shader. Los números 3, 4, 5, 6 y 8 no tienen prueba que los reproduzca: **a probar a mano** el puntero tras el tutorial, el Hardcore cancelado, la confirmación de saltar y el compañero sentado.

| # | Gravedad | Qué pasa | Dónde |
|---|----------|----------|-------|
| 1 | Alta | Un herido listo para ascender entra al grupo de ascenso; al volver, `ReturnParty` descarta la salida entera: sin paga, experiencia ni ascenso. | `GuildBootstrap.cs` `RequestMission` / `TryAscension` |
| 2 | Media-alta | Cada visita de un herido al tablón agrega un encargo que nadie le puede dar, no vence y se guarda. | `GuildBootstrap.cs` `RequestMission` |
| 3 | Alta | Tras completar o saltar el tutorial, `Cursor.visible = false` deja el puntero invisible en los menús que solo sueltan el cursor (`O`, mapa, `F2`, resumen, arena). | `GuildBootstrap.Tutorial.cs` |
| 4 | Media | El modo Hardcore elegido y cancelado queda marcado: la siguiente partida nueva sale en Hardcore, sin vuelta atrás. | `GuildBootstrap.KingdomChoice.cs` / `.Creator.cs` |
| 5 | Media | Con la confirmación «Saltar tutorial» abierta, las teclas abren paneles debajo y le roban `Esc` y el cursor. | `GuildBootstrap.cs` `Update` |
| 6 | Baja | Un compañero que cae sentado sigue «sentado» al despertar. | `ArenaEnemy.Restore` |
| 7 | Baja | Devolver una vitrina mejorada (al cargar, si ya no cabe) pierde lo pagado por las mejoras. | `Guild.Refund` |
| 8 | Baja | «Required human bone 'LeftLowerLeg' not found»: cuatro adornos de pelo (`adorno_gomitas_*`, `adorno_lazitos_trenzas_*`) se importan como humanoides sin piernas. Solo ruido. | `Editor/HumanModelImport.cs` |

## Solo en el build de Windows

- **Lluvia, brillos y transparencias (arreglado, falta mirarlo en un build)**: `RainFx.cs` pide `Universal Render Pipeline/Particles/Unlit` con `Shader.Find` y el build del 2026-11-27 no compiló ese shader. Además, los materiales del proyecto solo usaban dos juegos de palabras clave de URP/Lit (ninguna y normal + metálico), así que en el build se descartaban `_EMISSION`, `_SURFACE_TYPE_TRANSPARENT` y `_PARALLAXMAP`: agua, gel de los slimes, orbes, faroles y relieve de la cueva. Ahora hay siete materiales en `Resources/VariantesShader/` que obligan a incluirlos, con una prueba. Una combinación nueva puesta en ejecución necesita su material ahí. **No se hizo un build nuevo**: revisar de noche faroles, agua de cueva y lluvia en el próximo.
- **Aviso de gráficos** (`LogMissingQualityLevelOnce`): `ProjectSettings/QualitySettings.asset` solo tiene `Mobile` y `PC`; faltan `Bajo`, `Medio` y `Alto`, que crea el menú **Gremio → Crear niveles de gráficos**. Los preajustes se aplican igual sobre `PC`. Correr el menú cambia `ProjectSettings` y `Assets/Settings`: queda para el coordinador (el chat que tenía `GraphicsApplier.cs` abierto puede haberlo cambiado ya).
- Sin otros riesgos vistos: no hay rutas `Assets/` ni `UnityEditor` sin proteger en juego, y las mallas que se leen en ejecución se importan legibles.

## Confirmados, sin arreglar (necesitan diseño o son de otro chat)

| Gravedad | Qué pasa | Para quién |
|----------|----------|------------|
| Alta | Modo Aventurero: lo que no cabe en la mochila va a `PlayerStorage` y no hay forma de sacarlo (ya anotado como duda). | aventurero |
| Alta | Modo Aventurero: una salida preparada no se puede cancelar (el panel `O` es solo del Jefe) y bloquea tomar otro contrato hasta entrar o hasta que venza. | aventurero |
| Media | Modo Aventurero: el grupo del jugador que va a la plaza o al mostrador no tiene límite ni cancelación, y mientras exista nadie más arma grupo. | aventurero |
| Media | En el resultado de un encargo de bosque, `C` y `Esc` vuelven a bloquear el cursor o a dar control estando caído o terminado. | encargos |
| Media | `Guild.SettleErrand` (todavía sin llamadas) metería el sobrante del jugador en `Pack`, lo vendería y le cobraría taberna. Corregir al conectarlo. | encargos |
| Baja | `ErrandRunRules.ScaleToParty` cambia el encargo que recibe. Hoy no persiste (la escena se recarga desde el guardado), pero al liquidar encargos no hay que guardar ese objeto. | encargos |
| Baja | El bosque no mira sus fogatas para despertar compañeros (`NearCampfire` solo usa las de cueva; «sin fogata en el bosque» estaba anotado como sabido). | encargos |
| Baja | Arrastrando a un compañero se puede minar, abrir cofres o descansar; y `F` no cancela un minado en curso. | combate |
| Baja | `NewGame` (tecla `N`) no cierra paneles ni la ficha del aventurero destruido. | interfaz |

## Preguntas para el autor
- Hardcore: cerrar el juego en plena salida equivale a abandonar sin que nadie muera; así se esquiva la muerte permanente. ¿Se acepta, o los caídos deben guardarse en el momento?

## Revisados y descartados
- Cicatrices en la arena de práctica: es lo decidido («en la arena o en una salida»).
- Tutorial trabado en el cristal al recargar: `SyncTutorialAfterLoad` lo destraba; verificar la clase durante la bienvenida no se logra porque el diálogo bloquea la entrada.
- Reparto de monedas del modo Aventurero con compañeros nulos: ningún llamador pasa nulos.
- Fundición, caída y arrastre, guardado 54 y 55, pagos parciales de encargos: sin fallas encontradas.
