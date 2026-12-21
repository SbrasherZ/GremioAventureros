# Alfa Cap, Tabbed Options Menu, ES/EN UI Localization & Trailers Plan

> **Goal:** Cap gameplay progression and loot/craft drops to Alpha bounds (Max Level 20, Max Rarity Rare, higher tiers marked In Development), redesign the Options menu with clean horizontal tabs and grouped graphics controls + ES/EN language switcher, translate visible player-facing UI/HUD/item/class strings into natural RPG English (without breaking Spanish default or tests), and produce upgraded ES and EN promotional trailers inspired by `guildmaster_respawn_trailer_es_discord_español.mp4`.

**Reference Trailer Analysis (`guildmaster_respawn_trailer_es_discord_español.mp4`, 50s):**
- `00:00–00:07` Aerial town timelapse growing from empty ring plots
- `00:08–00:13` Guild plaza populated with Twitch/chat adventurers
- `00:14–00:19` Guild interior, fireplace, counter and mission board
- `00:20–00:26` First-person forest outing with sword & shield
- `00:27–00:33` First-person procedural cave exploration
- `00:34–00:40` Arena combat with adventurers casting AoE/ranged/melee skills against goblins
- `00:41–00:43` Isekai character sheet (`GuildMaster` / Adventurer classes, stats, skills, passives)
- `00:44–00:46` Armour showcase (`Caballera`, `Guerrera`, `Ladrona`, `Exploradora`)
- `00:47–00:50` End card (`GUILDMASTER RESPAWN — En desarrollo`)

## Global Constraints
- `BossXp.MaxLevel = 20`; live drops, chests, crypt seeds, weapons, and crafting cap at `Rarity.Rare`.
- Keep `Rarity.Epic`, `Rarity.Legendary`, `Rarity.Mythic` in enums/models for post-alpha; explicit `forcedRarity` generation paths remain testable while unforced runtime rolls cap at `Rare`.
- Default UI language stays Spanish so existing tests pass; toggling `GameSettings.Language` switches visible UI cleanly between Spanish and natural RPG English at runtime.
- No package installations; reuse `IMGUI` (`UiTheme`) and existing Core/Game separation.

## Milestones

### Task 1: Alpha Progression & Rarity Cap (`Nivel 20` / `Máx. Rara`)
- **Files:** `Juego/Assets/Scripts/Core/Armoury.cs`, `Juego/Assets/Scripts/Core/Weapon.cs`, `Juego/Assets/Scripts/Core/DungeonLoot.cs`, `Juego/Assets/Scripts/Core/Crypt.cs`, `Juego/Assets/Scripts/Core/ArmourCrafting.cs`, `Juego/Assets/Scripts/Core/Guild.cs`, `Juego/Assets/Scripts/Game/GuildBootstrap.ArmourCraftTab.cs`, `Juego/Assets/Scripts/Game/GuildBootstrap.MainMenu.cs`
- **Tests:** `DungeonTests.cs`, `CryptTests.cs`, `ArmourCraftingTests.cs`, `WeaponGeneratorTests.cs`, `ArmouryTests.cs`
- Define `ArmouryTuning.AlphaMaxRarity = Rarity.Rare` and `ClampAlphaRarity(Rarity)`.
- Cap `DungeonLoot.RollChestRarity`, `CryptGenerator.RollRarityFromSeed`, `WeaponGenerator.RollRarity`, `WeaponGenerator.Generate` (when `forcedRarity == null`), `Armoury.DistributeArmour`, and `Guild.SetWeaponBuyMinRarity` to `AlphaMaxRarity`.
- Cap `ArmourCraftTuning.BestAt` to `Rare`, keep `LevelFor(Epic..Mythic) => int.MaxValue`, display *"En desarrollo (Fase Alfa)"* / *"In development (Alpha)"* notice in `GuildBootstrap.ArmourCraftTab.cs` for tiers above `Rare`, and update main menu tag `"Pre-beta"` -> `"Alfa"` / `"Alpha"`.

### Task 2: Tabbed Options Menu & Language Selector (`Pantalla | Gráficos | Sonido | Otros | Stream`)
- **Files:** `Juego/Assets/Scripts/Game/GameSettings.cs`, `Juego/Assets/Scripts/Game/GuildBootstrap.Pause.cs`, `Juego/Assets/Scripts/Game/GameAudio.cs`, `Juego/Assets/Scripts/Game/ArenaBootstrap.Pause.cs`
- Add `GameLanguage { Spanish = 0, English = 1 }` (`LanguageKey`, `GameSettings.Language`, `GameSettings.IsEnglish`) and fire `GameSettings.Changed`.
- Redesign `DrawPauseOptions()`: `760px` wide window, top horizontal tab bar (`Pantalla`, `Gráficos`, `Sonido`, `Otros`, `Stream`), structured two-column aligned rows inside scrollable container, clean grouped headers under `Gráficos` (`Presets`, `Iluminación y sombras`, `Postproceso y nitidez`, `Personajes y mundo`), prominent `Idioma / Language` toggle at top of `Otros`, and fixed footer (`Volver` / `Back`).

### Task 3: Natural ES/EN UI Localization Layer (`Loc` + Visible Interfaces)
- **Files:** `Juego/Assets/Scripts/Game/Localization.cs` (new), `Juego/Assets/Scripts/Game/DisplayText.cs`, `Juego/Assets/Scripts/Game/ResourceText.cs`, `Juego/Assets/Scripts/Game/GearText.cs`, `Juego/Assets/Scripts/Game/GuildBootstrap.*.cs`, `Juego/Assets/Scripts/Game/ArenaBootstrap.*.cs`
- Create concise `Loc.T(es, en)` + lookup tables for English UI text, enum labels, resource display names (`ResourceText`), weapon/armour formatting (`DisplayText` / `GearText` with English adjective-noun order), main menu, pause/controls/tutorial, inventory/stats/skills/armoury, counter/contracts/shop/showcase/crafting/build/town menus, and outing HUD.

### Task 4: Upgraded Trailers (ES & EN)
- Capture fresh clips showcaseing new features (evolving village timelapse, chat adventurers, guild interior, dungeon/crypt exploration with lit handheld torch & particle fire, arena skill combat, stat/3D inventory UI, seeded rare armor lineup, and options menu in both languages), then assemble `trailer_es.mp4` and `trailer_en.mp4`.
