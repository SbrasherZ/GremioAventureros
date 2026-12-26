# 🏰 GuildMaster Respawn — ¡Mega Resumen de Novedades (`v0.1.7` → `v0.2.8`)!

¡Gente! Estuvimos metiéndole muchísimo cariño y código a **GuildMaster Respawn** (pre-alfa, rama `overhaul/v0.2.5`). Acá va TODO lo nuevo que se agregó y arregló desde la `0.1.7` hasta la **`v0.2.8`**:

## ⚔️ Combate, Mazmorras Vivas y Progresión Isekai
- **7 Reacciones Elementales** en combate (*Derretir, Sobrecarga, Superconductor, Ignición Tóxica, Hemorragia Maldita, Purga Sagrada y Permafrost*) con efectos visuales y sonoros.
- **Medidor de Estilo Anime (`D` → `SSS`)** con bonus de crítico y EXP por jugar agresivo y sin recibir golpes.
- **Pasivas y Habilidades Activas de Arma (`G`)**: cada arma ahora tiene efectos reales y una activa con enfriamiento en el HUD.
- **18 familias de armas crafteables**, ¡ahora incluyendo por fin las **armas de Luchador** (Nudillos, Guanteletes y Garras) hechas en Blender!
- **Jefes de 3 Fases** (*Fase II: Furia* y *Fase III: Desesperación*), **8 afijos RPG para élites** (`Vampírico`, `Ígneo`, `Gélido`, etc.) y **Bestiario del Gremio** (con bonus de daño al estudiar enemigos).
- **Mazmorras Vivas**: 7 mutadores de mazmorra, 5 santuarios interactivos junto a las fogatas, 4 trampas activas desactivables con `E`, **Mímicos** emboscando cofres (+1 rareza y doble cobre), pilares de luz por rareza y **no-muertos de Cripta** (*Esqueletos, Zombis y Espectros*).
- **Salida rápida de mazmorra (`L`)**: ya no te expulsa al instante al terminar; puedes seguir explorando por cofres o llaves y apretar **`L`** cuando quieras salir.
- **Llave de Jefe y Cofre Sellado de Mazmorra**: nuevos modelos 3D (`CofreJefe` y `llave_jefe`) para botín `Raro+` sin tasar, cobre extra y un fragmento de núcleo.

## 💎 Núcleos de Mazmorra, Gacha y Tasador
- **6 tiers definitivos de rareza**: *Común, Poco Común, Raro, Épico, Legendario y **Mítico***.
- **Fragmentos de Núcleo para toda la party**: animación 3D de **astillado** al sacar el núcleo, así cada miembro se lleva su fragmento sin pelearse.
- **Fusión `3 → 1` y Altar de Purificación** (modelo Blender propio): junta 3 fragmentos para forjar un Núcleo y purifícalo con **Sellos Purificadores** y rayos de luz según la rareza.
- **Oficio Tasador (`Appraiser`)**: las armas poderosas salen sin tasar (conservando sus pasivas ocultas para que valga la pena tasarlas).

## 🔨 6 Minijuegos Exclusivos de Oficios + Forja Rúnica (`F5` y `F9`)
- **Herrero**: minijuego de **círculos de reacción** que se achican (Dorado / Azul / Verde / Fallo) sincronizados con el golpe del martillo; más golpes según rareza.
- **Cocina (`F5`)**: Control de Llama para preparar platos con buffs.
- **Alquimia (`F5`)**: Presión de Caldero para destilar Sellos Purificadores (`+1` sello extra con buen puntaje).
- **Sastrería, Curtiduría y Tasación**: cada oficio principal con su minijuego propio.
- **Forja Rúnica (`F9`)**: Temple `+1..+5` (con cristal protector opcional), **Infusión Elemental**, **Crónicas de armas** (epítetos, bajas, Soulbound) y **Conjuntos de armadura (2 y 4 piezas)**.

## 🍖 Supervivencia: Hambre, Sed y Comidas con Buffs
- **Barras estilo DayZ / Skyrim Roleplay** en el gremio y en la arena (con alerta visual al bajar del 35% y 15%).
- **Penalizaciones reales**: la **sed** reduce estamina máxima y su regeneración; el **hambre** reduce Fuerza, maná máximo y su regeneración.
- **Pan básico** (quita hambre sin buff) vs **4 platos elaborados con buffs**: *Estofado del Aventurero*, *Asado del Cazador*, *Sopa Arcana* y *Banquete del Gremio*.

## 🏰 Gremio Personalizable desde Cero + Arte 3D en Blender
- **Inicio vacío personalizable**: las partidas nuevas arrancan con el salón vacío para que coloques cada mueble donde quieras.
- **Muebles esenciales gratuitos en `B → Funcionales`** + **vista previa holográfica de filas** para saber exactamente dónde harán cola los NPCs + **Tutorial y Guía (`H`)**.
- **Props 3D rehechos en Blender**:
  - **Mostrador de Misiones** (`5.20 m`) y **Mostrador de Tienda** (`3.00 m`, diseño distinto con vitrina, balanza y pociones).
  - **Tablón de Contratos** pegado a la pared con contratos visibles.
  - **Estantería de Almacén** que se llena visualmente en **4 niveles** según tu stock.
  - **Bóveda del Tesoro** con 4 niveles de montañas de oro según tu dinero.
  - **Maniquí de Exhibición 3D interactivo (`E`)**: monta/desmonta cualquier arma del almacén girando sobre el pedestal (`+15%` valor).
  - **Muñeco de Entrenamiento** (`+15 EXP/día`), **Trofeo de Jefe** (`+5%` daño y reputación) y **Altar de Purificación**.
- **Inventario con vista previa real**: **18 modelos `.fbx` nuevos y 43 iconos `256×256` RGBA** renderizados en Blender Cycles con fondo teñido por rareza (núcleos, fragmentos, sello, libro tasador, comidas, 18 armas y 7 ranuras de armadura).
- **Audio táctil (`GuildSfx`) y sello visual**: sonidos de monedas, madera al construir, mazo de subasta, acordes gacha por rareza y **sello de cera animado `¡APROBADO!`** al autorizar contratos.
- **Clima y ambiente**: cielos dinámicos para eventos y modo **nieve invernal**.

## ⚖️ Economía, Licencias, Subastas, Torneos e Invasiones
- **Licencias del Gremio (`F3`)**: 6 licencias permanentes (*Taberna Gourmet, Altar Maestro, Forja Real, Subastas Nobles, Bóveda Blindada y Gremio Imperial*).
- **Defensa contra Invasiones (`F3`)**: protege el gremio con tu plantel, trofeos, muñecos y licencias para ganar reputación, cobre y fragmentos Raro/Épico.
- **Subastas en Vivo y Torneos (`F7`)**: subastas de 25 s con pujas de NPCs y anti-snipe + torneos eliminatorios de 4 u 8 luchadores con narración ronda a ronda.
- **24 Títulos Isekai, 5 Sinergias de Grupo y 16 Vías de Clase (`F10`)**.
- **Desbordes de Mazmorra, 6 Eventos Mundiales y Banquetes de Taberna (`F11`)**.

## 📺 Integración Streamer (Twitch & Kick)
- Nuevos comandos de chat: **`!perfil`**, **`!top`**, **`!apoyar`**, **`!votar 1-3`**, **`!duelo @rival`** y filtro de nombres.
- **Overlay de Streamer (`F6`)** con Barra de Hype (*Bendición de la Comunidad*) y encuestas en vivo.
- **Rayo de Invocación Isekai** cuando un viewer entra con `!unirse`.
- **Placa de Aventurero (`F8`)** exportable a PNG para compartir.

## 🐛 Correcciones Importantes
- Arreglado el **cuerpo invisible** al cargar partidas guardadas sin `PlayerLook`.
- Arreglado que los **NPCs invitados no aparecieran** al cruzar el portón hacia la mazmorra.
- Arreglado que los **muebles desaparecieran** al cargar partidas viejas con el nuevo inicio vacío.
- Arreglada la alineación y contratos visibles del **Tablón de Misiones** y el tamaño de fila de los mostradores.
- Verificado en Unity `6000.5.2f1` EditMode (**44/44 PASS** en las suites de los nuevos sistemas).

## ⌨️ Guía Rápida de Teclas
`B` Construir · `E` Interactuar · `G` Habilidad de arma · `L` Salir de mazmorra · `H` Guía de muebles · `F3` Licencias/Invasión · `F4` Comandos del chat · `F5` Cocina/Oficios · `F6` Overlay Streamer · `F7` Subastas/Torneos · `F8` Placa PNG · `F9` Forja Rúnica · `F10` Títulos/Vías · `F11` Eventos del Mundo
