# Graph Report - GremioAventureros  (2026-11-18)

## Corpus Check
- Large corpus: 223 files · ~1,931,303 words. Semantic extraction will be expensive (many Claude tokens). Consider running on a subfolder.

## Summary
- 3173 nodes · 9796 edges · 150 communities (109 shown, 41 thin omitted)
- Extraction: 82% EXTRACTED · 18% INFERRED · 0% AMBIGUOUS · INFERRED: 1728 edges (avg confidence: 0.84)
- Token cost: 327,192 input · 0 output

## Community Hubs (Navigation)
- Arena Effects and Markers
- NPC Duel Rules
- Knock and Flight Rules
- Arena Player
- Procedural Furniture
- Skill Recipes and Casts
- Arena HUD and Damage Kinds
- Combat Rules Core
- Guild Missions and Loot
- Guild Buildings and Economy
- Guild Hall Bootstrap
- Adventurer Figures and Attire
- Enemy AI Design Draft
- Damage and Defence Rules
- Enemy Generator
- Constructions Draft
- Enemy Mind
- Save Format
- Core Model Files
- Weapon Types
- Day Cycle and Contracts
- Procedural Mesh Building
- Arena Enemy States
- Narrative and Town Tests
- Group 25
- Group 26
- Group 27
- Group 28
- Group 29
- Group 30
- Group 31
- Group 32
- Group 33
- Group 34
- Group 35
- Group 36
- Group 37
- Group 38
- Group 39
- Group 40
- Group 41
- Group 42
- Group 43
- Group 44
- Group 45
- Group 46
- Group 47
- Group 48
- Group 49
- Group 50
- Group 51
- Group 52
- Group 53
- Group 54
- Group 55
- Group 57
- Group 58
- Group 59
- Group 60
- Group 61
- Group 62
- Group 63
- Group 64
- Group 65
- Group 66
- Group 67
- Group 68
- Group 69
- Group 70
- Group 71
- Group 72
- Group 73
- Group 74
- Group 75
- Group 76
- Group 77
- Group 78
- Group 79
- Group 80
- Group 81
- Group 82
- Group 83
- Group 84
- Group 85
- Group 86
- Group 87
- Group 88
- Group 89
- Group 90
- Group 91
- Group 92
- Group 93
- Group 94
- Group 95
- Group 96
- Group 97
- Group 98
- Group 99
- Group 100
- Group 101
- Group 102
- Group 103
- Group 104
- Group 105
- Group 106
- Group 107
- Group 108
- Group 109
- Group 110
- Group 111
- Group 112
- Group 113
- Group 114
- Group 115
- Group 116
- Group 117
- Group 118
- Group 119
- Group 120
- Group 121
- Group 123
- Group 124
- Group 125
- Group 126
- Group 127
- Group 128
- Group 129
- Group 130
- Group 131
- Group 132
- Group 133
- Group 134
- Group 138
- Group 140
- Group 141
- Group 142
- Group 144
- Group 146
- Group 147
- Group 148
- Group 149

## God Nodes (most connected - your core abstractions)
1. `Guild` - 191 edges
2. `GuildBootstrap` - 153 edges
3. `Adventurer` - 144 edges
4. `ArenaPlayer` - 134 edges
5. `FurnitureKit` - 123 edges
6. `ArenaEnemy` - 120 edges
7. `ArenaBootstrap` - 105 edges
8. `Furniture` - 103 edges
9. `EnemySpec` - 96 edges
10. `Loadout` - 84 edges

## Surprising Connections (you probably didn't know these)
- `Hoja de ruta` --conceptually_related_to--> `Fases de desarrollo`  [INFERRED]
  docs/HOJA_DE_RUTA.md → docs/DISENO.md
- `La Sima` --conceptually_related_to--> `Heraldo Oscuro distinto del Rey Demonio`  [AMBIGUOUS]
  docs/MUNDO.md → docs/DECISIONES.md
- `Generacion procedural de muebles` --semantically_similar_to--> `Generacion procedural de armaduras`  [INFERRED] [semantically similar]
  docs/borradores/construcciones.md → docs/borradores/armaduras_y_equipo.md
- `Maestria dual oculta` --semantically_similar_to--> `Estilo de dos armas`  [INFERRED] [semantically similar]
  docs/borradores/estilos_de_arma.md → docs/borradores/armaduras_y_equipo.md
- `Jefes con fases` --semantically_similar_to--> `Escalones: comun, elite, senor, soberano`  [INFERRED] [semantically similar]
  docs/borradores/enemigos.md → docs/borradores/catalogo_enemigos.md

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Sistema de progresion de habilidades** — docs_habilidades_recetas_de_habilidad, docs_habilidades_evolucion_por_dominio, docs_habilidades_sellos, docs_habilidades_puntos_de_pasiva [INFERRED 0.85]
- **Los cuatro reinos de Ervalia** — docs_mundo_corvenna, docs_mundo_marhold, docs_mundo_liga_de_ondar, docs_mundo_selvarda [EXTRACTED 1.00]
- **Stack online recomendado** — docs_investigacion_red_y_servidores_fishnet, docs_investigacion_red_y_servidores_edgegap_edge_cloud, docs_investigacion_red_y_servidores_supabase [EXTRACTED 1.00]
- **Ocho clases ocultas como terceras vias** — docs_borradores_clases_ocultas_espadachin, docs_borradores_clases_ocultas_abanderado, docs_borradores_clases_ocultas_danzante, docs_borradores_clases_ocultas_sombra, docs_borradores_clases_ocultas_centinela, docs_borradores_clases_ocultas_rompehechizos, docs_borradores_clases_ocultas_usurero, docs_borradores_clases_ocultas_velador [EXTRACTED 1.00]
- **Once familias de enemigos** — docs_borradores_catalogo_enemigos_fam_humanoides, docs_borradores_catalogo_enemigos_fam_bestias, docs_borradores_catalogo_enemigos_fam_plantoides, docs_borradores_catalogo_enemigos_fam_constructos, docs_borradores_catalogo_enemigos_fam_manaformes, docs_borradores_catalogo_enemigos_fam_nomuertos, docs_borradores_catalogo_enemigos_fam_demonios, docs_borradores_catalogo_enemigos_fam_gigantes, docs_borradores_catalogo_enemigos_fam_feericos, docs_borradores_catalogo_enemigos_fam_dragones, docs_borradores_catalogo_enemigos_fam_aberraciones [EXTRACTED 1.00]
- **Estilo de dos armas entre documentos** — docs_borradores_armaduras_y_equipo_dos_armas, docs_borradores_armaduras_y_equipo_hojas_gemelas, docs_borradores_estilos_de_arma_maestria_dual [INFERRED 0.85]
- **Sistema de IA de enemigos con pericia, memoria y respuestas** — docs_borradores_ia_enemigos_pericia, docs_borradores_ia_enemigos_memoria, docs_borradores_ia_enemigos_catalogo, docs_borradores_ia_enemigos_libreta [EXTRACTED 0.95]
- **Oficios que cooperan en la cadena de materiales** — docs_borradores_oficios_herrero, docs_borradores_oficios_minero, docs_borradores_oficios_carpintero, docs_borradores_oficios_curtidor, docs_borradores_oficios_cadenas [EXTRACTED 0.90]
- **Cuatro reinos y sus rivalidades** — docs_borradores_mundo_y_lore_corvenna, docs_borradores_mundo_y_lore_marhold, docs_borradores_mundo_y_lore_ondar, docs_borradores_mundo_y_lore_selvarda, docs_borradores_mundo_y_lore_rivalidades [EXTRACTED 0.95]

## Communities (150 total, 41 thin omitted)

### Community 0 - "Arena Effects and Markers"
Cohesion: 0.07
Nodes (12): NameTag, MeshBuilder, ProceduralMesh, Plot, Territory, BoundaryRadius, Inhabitants, WeaponModel (+4 more)

### Community 1 - "NPC Duel Rules"
Cohesion: 0.06
Nodes (31): Duelist, Caster, MainStat, DuelRules, DuelTuning, AdventurerClass, Brawler, Healer (+23 more)

### Community 2 - "Knock and Flight Rules"
Cohesion: 0.05
Nodes (32): Knock, Down, Flies, ArenaEnemy, Alive, Attack, Body, Center (+24 more)

### Community 3 - "Arena Player"
Cohesion: 0.04
Nodes (47): ArenaPlayer, ActionTime, Alive, Attacking, Blocking, BlockWeight, CanSwing, Cast (+39 more)

### Community 4 - "Procedural Furniture"
Cohesion: 0.12
Nodes (15): Boards, Grain, Masonry, Plaster, Shingles, Weave, FurnitureKit, LowBall (+7 more)

### Community 5 - "Skill Recipes and Casts"
Cohesion: 0.07
Nodes (23): SkillCast, Done, FirstHit, Hits, Landed, Length, Progress, Time (+15 more)

### Community 6 - "Arena HUD and Damage Kinds"
Cohesion: 0.05
Nodes (25): DamageKind, Blunt, Magic, Pierce, Slash, Deaths, Fx, Kills (+17 more)

### Community 7 - "Combat Rules Core"
Cohesion: 0.07
Nodes (22): CombatRules, Loadout, CanGuard, Draws, Guard, HasShield, IsDual, IsMagic (+14 more)

### Community 8 - "Guild Missions and Loot"
Cohesion: 0.11
Nodes (8): Verdict, Adventurer, CanAscend, IsHero, LevelInTier, Mission, MinParty, GuildTests

### Community 9 - "Guild Buildings and Economy"
Cohesion: 0.07
Nodes (26): Capacity, Commission, Precision, RewardMultiplier, Guild, DailyDungeonCount, DailyJobCount, DayFraction (+18 more)

### Community 10 - "Guild Hall Bootstrap"
Cohesion: 0.07
Nodes (10): GuildBootstrap, FullOfViewers, AtCounter, AtDisplay, Guild, Narrator, PartyClosed, PartySize (+2 more)

### Community 12 - "Enemy AI Design Draft"
Cohesion: 0.07
Nodes (41): Aprendizaje de habilidades del jefe con tope por inteligencia, Rasgo Astuto (+15 pericia), Bandas de pericia: Bruto, Instintivo, Entrenado, Veterano, Maestro, Calculo de pericia por especie, rol, manada, dificultad, Catalogo de respuestas con aviso visible, Reglas puras en Core con azar inyectado, Dos fichas de ataque, Fintas del jugador (+33 more)

### Community 13 - "Damage and Defence Rules"
Cohesion: 0.10
Nodes (14): DefenceResult, Blocked, GuardBroken, Hit, Parried, Vigor, CanAct, Current (+6 more)

### Community 14 - "Enemy Generator"
Cohesion: 0.07
Nodes (31): EnemyGenerator, EnemySpec, Allowed, Armoured, CanBlock, CanCharge, CanDodge, CanParry (+23 more)

### Community 15 - "Constructions Draft"
Cohesion: 0.07
Nodes (41): Almacen, Ambiente y prestigio, Arena para torneos, Que hace falta de un artista, Banos, Biblioteca, Primer gremio, capital 80 p, Catalogo de salas y piezas (+33 more)

### Community 16 - "Enemy Mind"
Cohesion: 0.08
Nodes (30): Approach, Around, In, None, EnemyAiTuning, EnemyMind, Band, LastCorrect (+22 more)

### Community 17 - "Save Format"
Cohesion: 0.13
Nodes (3): SaveFormat, SaveTests, WeaponGeneratorTests

### Community 19 - "Weapon Types"
Cohesion: 0.05
Nodes (37): WeaponType, Axe, Buckler, Claws, Crook, Crossbow, Dagger, Gauntlets (+29 more)

### Community 20 - "Day Cycle and Contracts"
Cohesion: 0.09
Nodes (15): Dawn, Deed, DeedKind, Ascension, Find, Loss, Rank, A (+7 more)

### Community 21 - "Procedural Mesh Building"
Cohesion: 0.13
Nodes (3): Pool, FurnitureStyle, FurnitureTests

### Community 22 - "Arena Enemy States"
Cohesion: 0.10
Nodes (21): EnemyState, Airborne, Block, Dead, Dodge, Down, Engage, Flee (+13 more)

### Community 23 - "Narrative and Town Tests"
Cohesion: 0.16
Nodes (3): AdventurersGuild.Core.Tests, ChatterLine, NarrativeDataTestExtensions

### Community 26 - "Group 26"
Cohesion: 0.14
Nodes (8): Haul, Units, ResourceUse, Crown, NotBought, Shop, Resource, TownTests

### Community 27 - "Group 27"
Cohesion: 0.08
Nodes (26): PassiveCatalog, PassiveDef, PassiveId, Adrenaline, AlertFoot, AnvilArm, BackToBack, BattleRhythm (+18 more)

### Community 28 - "Group 28"
Cohesion: 0.07
Nodes (26): Animacion procedural, Arena de combate (prototipo), Armaduras, Combate de ritmo medio, Contenido procedural, Dos manos, Enemigos por variacion, Estados, bonos y elementos (+18 more)

### Community 29 - "Group 29"
Cohesion: 0.11
Nodes (9): BadgeMesh, Height, LowBall, TagTop, Top, Visible, AdventurerFigure, Rigged (+1 more)

### Community 30 - "Group 30"
Cohesion: 0.14
Nodes (4): ArenaRoundTripTests, GuildSceneFixture, GuildSimulationTests, SaveLoadTests

### Community 32 - "Group 32"
Cohesion: 0.12
Nodes (29): Abusos y reglas que los frenan, Agilidad no es estadistica, Alternativa 3 por nivel con tramos, Balance: dispersion +-15 %, Builds de ejemplo por clase, Capacidad de carga, Critico: Suerte probabilidad, Destreza multiplicador, Formulas de dano por familia (+21 more)

### Community 33 - "Group 33"
Cohesion: 0.08
Nodes (28): Clases: sistema abierto, Estadisticas base por clase, Clases base y vias, Evolucion de habilidades, Siete estadisticas, Evolucion por dominio, Sellos, Variantes de via y especializacion (+20 more)

### Community 35 - "Group 35"
Cohesion: 0.07
Nodes (26): ClassWeapons, Handedness, OffHandOnly, OneHanded, TwoHanded, WeaponFamily, Axe, Bow (+18 more)

### Community 36 - "Group 36"
Cohesion: 0.12
Nodes (27): Accesorios (anillos, amuleto, capa), Brazos de primera persona, Capa del gremio, Pasiva Costumbre del Peso, Armaduras y ranuras de equipo, Estilo de dos armas, Pasiva Dos Filos (Guerrero), Durabilidad liviana y estado Mellado (+19 more)

### Community 37 - "Group 37"
Cohesion: 0.09
Nodes (27): Jefe Baron del Crater, Familia primaria y etiqueta secundaria, Catalogo de enemigos, Jefe Dragon anciano de la Linde, Dragonete, guiverno, draco, dragon, Escalones: comun, elite, senor, soberano, Esqueletos y zombis, Familia Aberraciones (+19 more)

### Community 38 - "Group 38"
Cohesion: 0.19
Nodes (4): HouseLayout, DoorStep, Front, WallTop

### Community 39 - "Group 39"
Cohesion: 0.15
Nodes (4): Enemy, NarrativeData, Place, Trait

### Community 40 - "Group 40"
Cohesion: 0.09
Nodes (15): Buff, Haste, Might, BuffSet, DamageFactor, SpeedFactor, SkillEffect, SkillEffectKind (+7 more)

### Community 41 - "Group 41"
Cohesion: 0.27
Nodes (5): Weapon, Hands, NameEffect, Traits, WeaponGenerator

### Community 42 - "Group 42"
Cohesion: 0.15
Nodes (6): AdventurerNpc, BubbleAnchor, Current, InTown, IsViewer, Visible

### Community 43 - "Group 43"
Cohesion: 0.15
Nodes (4): IChatSource, SimulatedChat, TownPlayTests, ViewerChatTests

### Community 44 - "Group 44"
Cohesion: 0.12
Nodes (26): Dos anclas: pan en cobre y contrato F 5 p, Cadena de precios de lo fabricado, Casas y locales, Contrato base por tier x2,5, Numeros del prototipo desalineados, Dilema del Jefe: recursos a la Corona o artesanos, Economia: precios y flujo del dinero, Valor del equipo por rareza (+18 more)

### Community 45 - "Group 45"
Cohesion: 0.13
Nodes (9): EnemyAttack, EnemyCatalog, GoblinWeapon, Bow, Club, Daggers, None, Spear (+1 more)

### Community 46 - "Group 46"
Cohesion: 0.08
Nodes (21): Armour, Cloth, Leather, Plate, CombatTuning, HitReaction, Flinch, None (+13 more)

### Community 47 - "Group 47"
Cohesion: 0.12
Nodes (12): PassiveCombat, Chain, ChargedHeavyFactor, DodgeVigorFactor, GuardBreakFactor, HeavySkillFactor, QuickHandFactor, QuiverFactor (+4 more)

### Community 48 - "Group 48"
Cohesion: 0.11
Nodes (24): Mecanica Penumbra, Sombra, Forcejeo: empuje y aplomo, Ballesta de mano (Tirador), Ballesta de muneca, Derribos, gigantes y terreno, Estilos de arma y maestrias ocultas, Guardia dual (+16 more)

### Community 49 - "Group 49"
Cohesion: 0.13
Nodes (11): Blow, Counter, Poise, Splash, Element, Fire, Ice, Lightning (+3 more)

### Community 50 - "Group 50"
Cohesion: 0.17
Nodes (3): SlimeBody, WolfBody, Part

### Community 51 - "Group 51"
Cohesion: 0.19
Nodes (3): MissionReport, Narrator, ReportTemplate

### Community 52 - "Group 52"
Cohesion: 0.15
Nodes (23): Abanderado, Centinela, Contadores de conducta, Danzante, Descubrimiento sin guia (senales, rumores, peregrino), Las ocho clases ocultas, Espadachin magico, Condicion continua: oculta latente (+15 more)

### Community 53 - "Group 53"
Cohesion: 0.17
Nodes (22): Alquimista, Cadenas de materiales, Carpintero, Cocinero, Curtidor, Desgaste de planos, Firma del artesano, Tirada de forja y grado (+14 more)

### Community 54 - "Group 54"
Cohesion: 0.12
Nodes (10): Status, Bleed, Burn, Chill, Poison, Shock, StatusSet, Any (+2 more)

### Community 55 - "Group 55"
Cohesion: 0.17
Nodes (6): Building, AppraisalCrystal, DisplayCase, MissionBoard, Table, Tavern

### Community 57 - "Group 57"
Cohesion: 0.25
Nodes (7): FirstPersonRig, Muzzle, Pose, Mirrored, Rotation, Swing, Mirrored

### Community 58 - "Group 58"
Cohesion: 0.10
Nodes (20): Aventurero, Codigo de gremio, Documento de diseno, Fases de desarrollo, Gobierno, Jefe, NPC, Personal del gremio (+12 more)

### Community 59 - "Group 59"
Cohesion: 0.18
Nodes (20): Biomas de F y E, Mazmorra que se fortalece y desborde, Duracion objetivo 10-15 min, Explorador de la Corona e informe, Generacion de mazmorra por semilla, Grafo: espina, ramas, atajo, Madurez y urgencia, Tipos de mision y resolucion simulada (+12 more)

### Community 60 - "Group 60"
Cohesion: 0.17
Nodes (20): La Concordia de los Cuatro Sellos, La Corona y los gremios, Corvenna, Ervalia y la Cicatriz, Heraldo de la temporada, La invocacion y el circulo, Marhold, Moneda (+12 more)

### Community 61 - "Group 61"
Cohesion: 0.10
Nodes (21): Asesino, Barrido Bajo, Caballero, Carga de Escudo, Contragolpe de Escudo, Daga Arrojadiza, Desafio, Emboscada (+13 more)

### Community 62 - "Group 62"
Cohesion: 0.20
Nodes (14): ReceptionPolicy, BossOnly, Cautious, Trusting, AdventurerData, DeedData, HomeData, MissionData (+6 more)

### Community 63 - "Group 63"
Cohesion: 0.19
Nodes (6): Moment, Outcome, MissionResult, Defeat, Failure, Success

### Community 66 - "Group 66"
Cohesion: 0.10
Nodes (19): Habilidades como recetas de datos, Habilidades como datos, Pasivas como build, Camino a la pre-beta, Companeros NPC que pelean, Decisiones sin contestar, Estado del proyecto, Flujo con agy (+11 more)

### Community 67 - "Group 67"
Cohesion: 0.10
Nodes (20): FurnitureType, Banner, Bar, Barrel, Bench, Bookcase, Chair, Chandelier (+12 more)

### Community 68 - "Group 68"
Cohesion: 0.16
Nodes (8): ChatCommand, Mission, None, Party, Plot, Summon, ChatCommands, ChatTests

### Community 70 - "Group 70"
Cohesion: 0.13
Nodes (7): HomeStage, Cottage, Foundation, Frame, House, Manor, Plot

### Community 71 - "Group 71"
Cohesion: 0.25
Nodes (4): PassiveBuild, Class, Left, Spent

### Community 72 - "Group 72"
Cohesion: 0.18
Nodes (18): Costo de animacion (~25 clips), Arma portada (solo humanoides), Enemigo = especie + modificadores, Botin y recursos con nombre, Combos como datos, Mismo grupo comparte modificadores, Curva de experiencia F y E, Enemigos de los tiers F y E (+10 more)

### Community 73 - "Group 73"
Cohesion: 0.16
Nodes (17): Ventana de estado, HUD de combate, Inventario con dos manos, Ficha de item antes y despues de tasar, Paneles del Jefe, Ficha de NPC (modo Jefe), Placa de aventurero, Pocos clics y confirmacion en dinero (+9 more)

### Community 74 - "Group 74"
Cohesion: 0.16
Nodes (18): Albamar, Arcaluz, Carta de gremio, Circulo de invocacion, Corvenna, Durnhal, El mundo, Ervalia (+10 more)

### Community 75 - "Group 75"
Cohesion: 0.14
Nodes (7): HeavyArc, Left, Overhead, Right, Thrust, HeavyFlick, Chosen

### Community 76 - "Group 76"
Cohesion: 0.11
Nodes (17): Feature, Agile, Armoured, Bow, Brutish, Chief, Club, Cowardly (+9 more)

### Community 78 - "Group 78"
Cohesion: 0.12
Nodes (17): Bandidos, Jefe Capitan hobgoblin, Familia Humanoides, Hobgoblins, Jefe de banda, Kobolds, Hombres lagarto, Jefe Rey del pantano (+9 more)

### Community 79 - "Group 79"
Cohesion: 0.21
Nodes (15): Apego al gremio, Catalogo de 28 rasgos, Deuda y mentor, Estres de NPC, El muro de caidos, Obediencia al Jefe, Pares de rasgos opuestos, Plantillas de partes de mision (+7 more)

### Community 80 - "Group 80"
Cohesion: 0.17
Nodes (9): Habit, BasicSpam, DashSpam, Feint, Heavy, Kiting, None, Turtle (+1 more)

### Community 84 - "Group 84"
Cohesion: 0.13
Nodes (9): Registro de decisiones, Hechicero 5 activas de mana puro, Abanico de Escarcha, Dardo Igneo, Hechicero, Lanza de Hielo, Orbe Estallante, Rama de Relampago (+1 more)

### Community 85 - "Group 85"
Cohesion: 0.13
Nodes (12): Attire, Brawler, Goblin, Healer, Knight, Marksman, Receptionist, Sorcerer (+4 more)

### Community 86 - "Group 86"
Cohesion: 0.15
Nodes (14): Jefe Caudillo goblin, Escalon elemental, Familia Manaformes, Fuegos fatuos, Goblins, Jefe Gran Masa, Mimicos, Slimes (+6 more)

### Community 87 - "Group 87"
Cohesion: 0.16
Nodes (13): Ballestas y municion, Manejo del arco, Ojo de Halcon clase secreta, Rafaga dispara sola, Tirador activas y arco nuevo, Abanico de Flechas, Aguacero de Plumas, Par de Saetas (+5 more)

### Community 88 - "Group 88"
Cohesion: 0.14
Nodes (14): Brujo, Charco de Penumbra, Chispa de Alba, Circulo de Alivio, Clerigo, Invocador, Manto Sereno, Marca del Ocaso (+6 more)

### Community 89 - "Group 89"
Cohesion: 0.26
Nodes (3): FileSaveRepository, ISaveRepository, MemorySaveRepository

### Community 90 - "Group 90"
Cohesion: 0.14
Nodes (13): Order, Mission, None, Party, State, Home, Idle, OnMission (+5 more)

### Community 91 - "Group 91"
Cohesion: 0.17
Nodes (12): Dia y noche, Personalidad y partes de mision, Poblado, Territorio procedural, Cola de codigo nocturna, Cola de diseno nocturna, Compra de armas sobrantes desangra la caja, Dia de 24 minutos y noche abierta (+4 more)

### Community 92 - "Group 92"
Cohesion: 0.15
Nodes (11): EnemyTrait, Agile, Armoured, Brutish, Cowardly, None, Species, Goblin (+3 more)

### Community 93 - "Group 93"
Cohesion: 0.24
Nodes (12): Creador de personaje, Cuerpo desnudo sin pelo ni ropa, Creacion de personaje y razas, Draconidos (raza humanoide), Sala de eleccion de clase, Falta definir razas y rasgos gratis, Razas jugables y pasiva racial, Introduccion con recepcionista o tutor (+4 more)

### Community 94 - "Group 94"
Cohesion: 0.17
Nodes (12): Rasgo Acorazado, Rasgo Agil, Rasgo Alfa, Rasgo Astuto, Rasgo Emboscador, Rasgo Explosivo, Rasgo Furioso, Rasgo Gigante (+4 more)

### Community 95 - "Group 95"
Cohesion: 0.17
Nodes (11): Aliento de Guerra, Berserker, Brazo de Yunque, Embestida de Hombro, Golpe Quebrantador, Guerrero, Herida Abierta, Remolino de Acero (+3 more)

### Community 97 - "Group 97"
Cohesion: 0.35
Nodes (10): Habilidades de cuerpo no son magia, Dudas: Ventana, luz y oscuridad, silencio, parry, Ejes que diferencian a quien lanza, Fondo comun de recetas con etiquetas de afinidad, La magia es general: un solo fondo de hechizos, Todo ser tiene mana; magia es manifestarlo, Miasma y lamparas: una sustancia con dos caras, Opcion A: origen del hechizo del monstruo (A3 mezcla) (+2 more)

### Community 98 - "Group 98"
Cohesion: 0.18
Nodes (11): Edgegap Edge Cloud, Edgegap Private Fleet, Estimacion de costo mensual, FishNet, Hathora cerrado, Hetzner VPS, Investigacion: red y servidores, Mirror (+3 more)

### Community 99 - "Group 99"
Cohesion: 0.18
Nodes (10): PlayerMove, Basic, ChargeStart, Dash, Feint, Guard, Heavy, HeavyMissed (+2 more)

### Community 101 - "Group 101"
Cohesion: 0.22
Nodes (10): Jefe Jefe de banda, Jefe Capitan hobgoblin, Jefe Caudillo goblin, Jefe Colmillo Viejo, Jefe Gran Masa, Jefe Madre de la manada, Jefe Mole del pantano, Jefe Reina tejedora (+2 more)

### Community 102 - "Group 102"
Cohesion: 0.33
Nodes (9): Por decidir: verificacion de territorio, Mapa de un continente con iconos de gremio, Modos: un jugador, con amigos, NPC con personalidad a futuro, Un solo precio para todos, Publicidad entre gremios, Reinos y limite de gremios por reino, Jugador sin gremio aparece en gremio de otro (+1 more)

### Community 103 - "Group 103"
Cohesion: 0.20
Nodes (10): Carry, Back, Book, Fists, Forward, Low, None, Palm (+2 more)

### Community 104 - "Group 104"
Cohesion: 0.20
Nodes (10): Action, Airborne, Charge, Dead, Dodge, Down, Heavy, Idle (+2 more)

### Community 105 - "Group 105"
Cohesion: 0.22
Nodes (9): Aranas, Jefe Colmillo Viejo, Familia Bestias, Jabalies, Lobos, Jefe Madre de la manada, Murcielagos, Jefe Reina tejedora (+1 more)

### Community 106 - "Group 106"
Cohesion: 0.22
Nodes (7): Oficios, Recoleccion y expediciones, Recursos del aventurero, Fuera de la pre-beta, El oficio da poder, Maestria de la Fragua, Oficios y recoleccion pendiente

### Community 107 - "Group 107"
Cohesion: 0.25
Nodes (8): Lore isekai: jugadores invocados, Desbordes, Rey Demonio como objetivo, Desborde, Heraldo, La Sima, Pulso, Temporadas

### Community 108 - "Group 108"
Cohesion: 0.31
Nodes (5): Magazine, Loaded, Ready, Reloading, ReloadLeft

### Community 110 - "Group 110"
Cohesion: 0.36
Nodes (8): Alfa, Alfa de prueba, Despues del lanzamiento, Falta definir, Hoja de ruta, Pre-alfa, ISaveRepository e IServerLauncher, Preparar la fase en solitario para online

### Community 111 - "Group 111"
Cohesion: 0.25
Nodes (8): SkillShape, Area, Cone, Ground, Line, Melee, Self, Shot

### Community 112 - "Group 112"
Cohesion: 0.29
Nodes (5): Contratos de la Corona, Economia del gremio, Rango del gremio, Moneda: soles, lunas y cobres, Tesoro de la Linde

### Community 113 - "Group 113"
Cohesion: 0.29
Nodes (7): WaveKind, Boss, GoblinPack, Mixed, OneSlime, ThreeSlimes, WolfPack

### Community 114 - "Group 114"
Cohesion: 0.29
Nodes (7): Rarity, Common, Epic, Legendary, Mythic, Rare, Uncommon

### Community 116 - "Group 116"
Cohesion: 0.33
Nodes (6): Acceso por rango, Bucle principal, Mision de ascenso, Rangos F a S, Placas de rango, Registro de Placas

### Community 117 - "Group 117"
Cohesion: 0.40
Nodes (6): Linaje, Nombre de aventurero y nombre de origen, Arquetipo fijo con ramas mas linaje, Bono de experiencia del linaje, Que pertenece a linaje, personaje y rama, Hilo y linaje

### Community 118 - "Group 118"
Cohesion: 0.33
Nodes (5): DayPhase, Day, Evening, Morning, Night

### Community 119 - "Group 119"
Cohesion: 0.40
Nodes (5): Armaduras vivientes, Automatas, Jefe Coloso de la fragua, Familia Constructos, Golems

### Community 120 - "Group 120"
Cohesion: 0.40
Nodes (5): Ciclopes, Familia Gigantes, Jefe Ogro Mayor, Ogros, Troles

### Community 121 - "Group 121"
Cohesion: 0.40
Nodes (5): SkillRefusal, Cooldown, Mana, None, Vigor

### Community 123 - "Group 123"
Cohesion: 0.67
Nodes (3): Curva de niveles, Corazon de la Sima, Heroe

### Community 124 - "Group 124"
Cohesion: 0.67
Nodes (3): Dificultad y precio de cada mazmorra, Grupos de hasta 4, Cuerpo de Vigias

### Community 125 - "Group 125"
Cohesion: 0.67
Nodes (3): PvP acordado, Concordia de los Cuatro Sellos, Guerras entre reinos

### Community 126 - "Group 126"
Cohesion: 0.67
Nodes (3): PlayFab, Supabase, Unity Gaming Services

### Community 127 - "Group 127"
Cohesion: 0.67
Nodes (3): Ganchos de mision, Miasma, Nucleo

## Ambiguous Edges - Review These
- `Siete estadisticas` → `Sistema de Vocaciones`  [AMBIGUOUS]
  docs/investigacion/clases.md · relation: conceptually_related_to
- `Estadisticas empiezan en 1` → `Estadisticas base por clase`  [AMBIGUOUS]
  docs/DECISIONES.md · relation: conceptually_related_to
- `Heraldo Oscuro distinto del Rey Demonio` → `La Sima`  [AMBIGUOUS]
  docs/MUNDO.md · relation: conceptually_related_to

## Knowledge Gaps
- **872 isolated node(s):** `None`, `Summon`, `Mission`, `Party`, `Plot` (+867 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 926 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **41 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `GuildBootstrap` connect `Guild Hall Bootstrap` to `Arena Effects and Markers`, `NPC Duel Rules`, `Procedural Furniture`, `Arena HUD and Damage Kinds`, `Guild Missions and Loot`, `Guild Buildings and Economy`, `Core Model Files`, `Procedural Mesh Building`, `Narrative and Town Tests`, `Group 25`, `Group 29`, `Group 30`, `Group 31`, `Group 34`, `Group 38`, `Group 39`, `Group 41`, `Group 42`, `Group 43`, `Group 49`, `Group 50`, `Group 51`, `Group 55`, `Group 56`, `Group 63`, `Group 64`, `Group 67`, `Group 70`, `Group 82`, `Group 89`, `Group 90`?**
  _High betweenness centrality (0.067) - this node is a cross-community bridge._
- **Are the 53 inferred relationships involving `Guild` (e.g. with `.DaysContractsAndTheReceptionistSurviveASaveAndOlderSavesStartTheirFirstDay()` and `.EachAdventurerSleepsAtItsOwnHoursAndABetterHomeShortensIt()`) actually correct?**
  _`Guild` has 53 INFERRED edges - model-reasoned connections that need verification._
- **What connects `None`, `Summon`, `Mission` to the rest of the system?**
  _872 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Arena Effects and Markers` be split into smaller, more focused modules?**
  _Cohesion score 0.07125307125307126 - nodes in this community are weakly interconnected._
- **Why does `Guild` connect `Guild Buildings and Economy` to `Group 96`, `Group 39`, `Guild Missions and Loot`, `Group 41`, `Guild Hall Bootstrap`, `Save Format`, `Core Model Files`, `Group 51`, `Day Cycle and Contracts`, `Narrative and Town Tests`, `Group 118`, `Group 55`, `Group 30`, `Group 89`, `Group 26`, `Group 63`, `Group 62`, `Group 31`?**
  _High betweenness centrality (0.063) - this node is a cross-community bridge._

### Low-confidence Hints
_AMBIGUOUS edges — the extractor was unsure. Verify before acting on these._

- **What is the exact relationship between `Siete estadisticas` and `Sistema de Vocaciones`?**
  _Edge tagged AMBIGUOUS (relation: conceptually_related_to) - confidence is low._
- **What is the exact relationship between `Estadisticas empiezan en 1` and `Estadisticas base por clase`?**
  _Edge tagged AMBIGUOUS (relation: conceptually_related_to) - confidence is low._