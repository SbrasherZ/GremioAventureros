# Auditoría de código — v0.3.1

Alcance: rama `overhaul/v0.2.5`, commit `dc07cf6e` (0.3.1, release cancelado). Fecha: 2026-12-26.
Rutas relativas a `Juego/Assets/Scripts/` salvo aviso.

**Cómo leer la certeza**
- **CONFIRMADO (ejecutado)**: se compiló el código real fuera de Unity y se ejecutó la regla.
- **CONFIRMADO (lectura)**: se siguió el código completo, sin ejecutarlo.
- **PROBABLE**: el código lo sugiere, falta verlo en el juego.
- **MANUAL**: hay que comprobarlo jugando.

No se jugó ninguna partida durante esta auditoría.

## 1. Resumen de defectos

| # | Gravedad | Defecto | Certeza |
|---|---|---|---|
| C1 | CRÍTICO | Los resultados del asedio en vivo se pierden al volver | CONFIRMADO (ejecutado) |
| C2 | CRÍTICO | El bestiario no se conserva | CONFIRMADO (misma causa que C1) |
| C3 | CRÍTICO | "Resolución rápida" de invasión: dinero y reputación sin límite | CONFIRMADO (ejecutado) |
| C4 | CRÍTICO | Torneo gratis y repetible | CONFIRMADO (ejecutado) |
| C5 | CRÍTICO | Subastas crean dinero; el chat puede romper la economía | CONFIRMADO (ejecutado) |
| C6 | ALTO | Cocina: ganancia garantizada sin ingredientes | CONFIRMADO (ejecutado) |
| C7 | ALTO | Muchos efectos anunciados no existen | CONFIRMADO (lectura) |
| C8 | ALTO | Reflejos planares anunciados que nunca se activan | CONFIRMADO (lectura) |
| C9 | ALTO | 9 de 24 títulos no se pueden conseguir | CONFIRMADO |
| C10 | ALTO | Teclas F en conflicto y paneles fuera del sistema de menús | CONFIRMADO (lectura) / efectos MANUAL |
| C11 | ALTO | Pruebas en rojo dadas por buenas | CONFIRMADO |
| C12 | MEDIO | El mozo contratado no se guarda | CONFIRMADO (lectura) |
| C13 | MEDIO | El tablón anuncia un modificador distinto al real | CONFIRMADO (ejecutado) |
| C14 | MEDIO | Templado fallido no se guarda | CONFIRMADO (lectura) |
| C15 | MEDIO | La purificación saltea el tope de rareza de la alfa | CONFIRMADO (lectura) |
| C16 | MEDIO | Reputación escrita a mano, sin pasar por `Earn` | CONFIRMADO (lectura) |
| C17 | MEDIO | Posible acumulación de memoria | PROBABLE |
| C18 | MEDIO | Clases gigantes | CONFIRMADO |

## 2. Defectos críticos

### C1. El asedio en vivo no deja nada
- **Ubicación**: `Game/ArenaBootstrap.cs`, `ToGuild()`; `Core/Progression.cs:117`, `Guild.AdoptBossFrom`; `Game/ArenaBootstrap.Siege.cs`.
- **Qué pasa**: la arena trabaja sobre su propia copia del gremio. Al volver, el salón carga la partida guardada **al salir** y `AdoptBossFrom` copia solo clase, equipo, estadísticas, habilidades y pasivas del jefe.
- **Reproducción**: gremio de la arena al ganar: 4.860 de cobre, 80 de reputación, reserva de invasión 0, 12 goblins. Gremio en el salón al volver: 5.000, 30, reserva 9, 0 goblins. Solo quedan los fragmentos que viajan en la mochila.
- **Consecuencia**: se pierden premio, reputación, factura de reparación y reinicio de la amenaza, aunque la pantalla los anunció. Perder tampoco cuesta nada.
- **Solución**: devolver un resultado explícito (`SiegeResult`) y aplicarlo una sola vez en el salón, como ya hace `SettleOuting` con las misiones. No copiar el gremio entero: pisaría cambios del salón.
- **Riesgo**: medio. Hay que evitar aplicar el resultado dos veces.

### C2. Bestiario
- **Ubicación**: `Game/ArenaBootstrap.cs:1200`.
- **Qué pasa**: las muertes se anotan en el gremio de la arena y se descartan, en **todas** las salidas.
- **Consecuencia**: la pestaña Bestiario queda vacía, no hay bono de daño y no avanzan SlimeSlayer, GoblinBane, WolfTamer, BossSlayer, MonsterScholar ni BestiaryMaster.
- **Solución**: sumar las muertes al resultado de la salida, junto con C1.
- **Riesgo**: bajo.

### C3. Invasión rápida infinita
- **Ubicación**: `Game/GuildBootstrap.Licenses.cs:121`.
- **Reproducción**: día 1, 4 aventureros de nivel 1, 100 clics: 100 victorias; cobre 500 → 30.168; reputación 0 → 5.000; unos 200 fragmentos raros y épicos. Con 3 aventureros se gana el 84 %; con 2, el 16 %; con 1, nunca.
- **Consecuencia**: anula la progresión entera en un minuto.
- **Solución**: que solo exista cuando hay una invasión pendiente, una por evento, con heridos y desgaste.
- **Riesgo**: bajo. El asedio en vivo tampoco tiene límite y necesita la misma regla.

### C4. Torneo (F7)
- **Reproducción**: 20 torneos seguidos: +5.000 de cobre, +600 de reputación. Sin inscripción ni espera. El campeón no recibe nada.
- **Solución**: uno por día o semana, inscripción, bolsa para el campeón.
- **Riesgo**: bajo.

### C5. Subastas
- **Ubicación**: `GuildAuctionSession.Finish` (Core); `Chat.cs` y `Game/GuildBootstrap.Chat.cs`, orden `!pujar`.
- **Qué pasa**:
  1. Nadie paga: solo se suma cobre al gremio. Un aventurero con 0 de cobre compró por 120.
  2. El comprador no recibe el arma.
  3. La puja del chat solo exige ser mayor que cero. `!pujar 2000000000` dejó el gremio con 2.000.000.500.
  4. Otra subasta con el máximo entero lo dejó en **−147.483.149** por desbordamiento.
  5. Si el arma sale del almacén durante la subasta, se cobra igual.
- **Consecuencia**: cualquier espectador puede arruinar la partida de un streamer en directo. En un juego hecho para streamers es el fallo más serio del chat.
- **Solución**: validar fondos del pujador, descontarlos, entregar el arma, reservarla mientras dura, tope de puja y suma protegida contra desbordamiento.
- **Riesgo**: bajo; está en reglas puras y se prueba fácil.

## 3. Defectos altos

### C6. Cocina (F5)
Los platos cuestan 12/35/40/45/75 y se sirven por 24/70/80/90/150, más 3 de reputación, sin ingredientes, cocinero ni clientes. 20 banquetes: +1.500 de cobre y +60 de reputación. El minijuego solo cambia el texto: `CookFlameSession.BuffDurationMultiplier` no se usa.
**Solución**: consumir ingredientes, vender solo a clientes reales y usar el resultado del minijuego. **Riesgo**: bajo.

### C7. Efectos que se anuncian y no hacen nada
Ningún código del juego lee estos valores:

| Sistema | Qué falta |
|---|---|
| Mascotas (9) | Todos los bonos: experiencia, cobre, maná, crítico y poder de invasión. El dragón cuesta 400.000. El vínculo no da nada y adoptar otra reemplaza a la anterior |
| Eventos del mundo (6) | Multiplicadores de oro, maná y experiencia; ánimo del Festival. Solo cambia el cielo |
| Banquete y bendición del stream | +10 % de experiencia, aguante y regeneración |
| Licencias | Altar Maestro (3.500 de cobre) sin efecto. Taberna Gourmet dice "duración" y da pago. Gremio Imperial solo sirve en la invasión rápida |
| Trofeo de jefe | El daño y la reputación solo cuentan en la invasión rápida |
| Maniquí | "+15 % de valor" es solo texto |
| Títulos, sendas y sinergias | Bonos de crítico, experiencia, oro y equilibrio. Hay sendas de clase que no dan nada |
| Modificadores de mazmorra | Eco Arcano, Fortuna Ancestral, Velo Sombrío y Bendición de Gólem. Frenesí y Niebla Maldita se aplican a medias |
| Élites | Vampírico no roba vida; estados elementales sin aplicar. Sí funcionan Regenerante, Frenético, Piel de Hierro y Vengativo |
| Núcleos | "Aura extraña" es solo texto |
| Botín de grupo | Dados y reparto sin conectar |

**Consecuencia**: el jugador paga por promesas falsas. **Solución**: por cada uno, conectarlo o sacarlo de la pantalla; no dejar ninguno a medias. **Riesgo**: medio, porque conectar todo junto cambia el balance.

### C8. Reflejos planares
`PlanarWaterReflection` no se agrega a ningún objeto. La opción del menú y la prueba que comprueba el interruptor existen, el efecto no. **Solución**: retirar la opción. Conectarlo tal como está dibujaría la escena dos veces por cuadro. **Riesgo**: bajo.

### C9. Títulos imposibles
`TitleCatalog.EvaluateUnlocks` no contempla BloodMoonSurvivor, ParryMaster, ElementalAlchemist, MimicHunter, RelicForger, HeroOfTheChat, LegendaryMaster, Untouchable ni RivalBreaker.

### C10. Teclas y paneles
- F3 abre Licencias **y** el registro de desarrollo (`Game/GuildBootstrap.cs:4007`). La ayuda sigue diciendo que F3 es modo desarrollo.
- F7 abre el Torneo **y** apaga el cuerpo en primera persona (`Game/FirstPersonBody.cs:224`).
- Los paneles F1–F11 no figuran en `OtherGuildMenuOpen` ni en `PauseMenuOpen` (`Game/GuildBootstrap.Pause.cs:375`): el jugador sigue caminando y mirando, los paneles se apilan y Esc abre la pausa en vez de cerrarlos. Comportamiento exacto y cursor al cerrar F9/F10/F11: MANUAL.
- **Solución**: un único gestor de panel abierto que controle cursor, movimiento y Esc. **Riesgo**: medio.

### C11. Pruebas
- Última corrida completa: v0.2.5, 1.461 pruebas, 1.423 bien, **38 mal**. No se volvió a correr completa.
- Para la 0.3.1 se corrieron 21 de EditMode y 3 de PlayMode.
- `SaveLoadTests` (PlayMode) aparece con 0 de 2 en su último registro.
- Siguen fallando en 0.3.1, comprobado fuera de Unity: `ResourceTests` (3), `EnemyTests.FromRecipe` (2), `CombatTests.RangedWeaponsCannotGuard`, `MagicDefenceTests` de la barrera (85 contra 80) y `FurnitureTests.PlacementRefusesWallsPaths…` (esta última, revisar en Unity).
- `QaStress30DayBossRunTests` empieza con 50.000 de cobre: por eso no detecta los problemas económicos.
- Varias pruebas nuevas comprueban que un interruptor cambia, no que el efecto exista.

## 4. Defectos medios

- **C12**. El mozo cuesta 1.500 de cobre y desaparece al volver de una salida o recargar. Las manchas aparecen en coordenadas fijas y limpiarlas da +2 de reputación.
- **C13**. El tablón sortea el modificador con el identificador de la misión y la mazmorra con `Outing.Seed`, que se crea al partir (`Game/GuildBootstrap.Outing.cs:83`). Coinciden cerca del 13 % de las veces, por azar. Solución: fijar la semilla al crear el contrato.
- **C14**. El templado solo guarda si sale bien: se recarga y se repite.
- **C15**. `CoreRules.Purify` (`Core/RelicCores.cs:181`) puede dar Épico a Mítico y el tope de la alfa es Raro (`ArmouryTuning.AlphaMaxRarity`). Decidir si la excepción es intencional.
- **C16**. Invasión, asedio, torneo y taberna hacen `guild.Reputation +=`. El rango sube recién en el siguiente `Earn` o al cargar.
- **C17**. Hay 122 creaciones de mallas, materiales o texturas y unas 20 destrucciones explícitas; no se usa `Resources.UnloadUnusedAssets`. Medir con Memory Profiler antes de tocar.
- **C18**. `GuildBootstrap` suma 33.395 líneas en unos 76 archivos parciales y llama unos 35 subsistemas por cuadro. `ArenaBootstrap` tiene 14.789, `Cave.cs` 8.014 y `ForestVisuals.cs` 6.586.
- **Runas y templado** parecen aplicarse a todo el daño del jugador, también a la otra mano y a los hechizos (PROBABLE).

## 5. Defectos bajos

- Unas 100 lecturas directas de teclas: no se pueden reasignar. `InputSystem_Actions.inputactions` no se usa.
- Unos 154 textos sin traducir y rarezas o familias en inglés crudo (`{wp.Rarity} {wp.Family}`).
- 99 de 6.881 miembros públicos de Core no los lee el juego; se concentran en los archivos nuevos.
- 143 `new GUIStyle`, algunos por cuadro.
- 97 comentarios `shortcut:` o TODO, bien escritos: sirven como lista de deuda.

## 6. Lo que está bien

- Reglas separadas de Unity y azar inyectado: permitió reproducir estos fallos sin abrir el editor.
- Guardado con archivo temporal y reemplazo, versiones, migraciones (v85) y apartado del archivo dañado. Falta una copia de respaldo.
- Compila sin errores ni advertencias (Core, Game y pruebas de Core).
- La salida a misiones con `SettleOuting` es el patrón correcto; el asedio debería copiarlo.

## 7. No comprobado

Partida real, consola en juego, fugas de memoria medidas, comportamiento de red de Twitch y Kick con chat real, y pruebas PlayMode en 0.3.1.
