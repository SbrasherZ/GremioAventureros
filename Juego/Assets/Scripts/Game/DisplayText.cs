using AdventurersGuild.Core;

// Spanish player-facing text for core enums and indices.
// This is the single place to replace with localization tables later.
public static class DisplayText
{
    // Enum labels: kept exactly as the old Spanish enum names were printed.
    static readonly string[] RarityNames = { "Común", "Poco común", "Raro", "Épico", "Legendario", "Mítico" };
    static readonly string[] ResultNames = { "Exito", "Fracaso", "Derrota", "Parcial" };
    static readonly string[] BuildingNames = { "Mesa", "Tablón de misiones", "Cristal de tasación", "Taberna", "Vitrina", "Mostrador de tienda" };
    static readonly string[] DifficultyNames = { "baja", "media", "alta" }; // indices from Guild.EstimateDifficulty
    static readonly string[] SeasonNames = { "Primavera", "Verano", "Otoño", "Invierno" }; // Season order
    static readonly string[] ContractKindNames = { "Mazmorra", "Encargo", "Ascenso", "Recolección" }; // ContractKind order
    static readonly string[] ErrandDistanceNames = { "cerca", "media", "lejos" }; // ErrandDistance order
    static readonly string[] WeatherNames = { "despejado", "nublado", "nubes negras", "lluvia", "tormenta" }; // Weather order
    static readonly string[] WeekdayNames = { "lunes", "martes", "miércoles", "jueves", "viernes", "sábado", "domingo" };
    static readonly string[] ClassNames = { "Guerrero", "Caballero", "Luchador", "Ladrón", "Tirador", "Hechicero", "Brujo", "Sanador" }; // same order as AdventurerClass
    static readonly string[] GatherJobNames = { "Minero", "Leñador", "Desollador", "Herborista", "Granjero", "Cazador", "Pescador" }; // same order as GatherJob
    static readonly string[] MainJobNames = { "Herrero", "Curtidor", "Sastre", "Cocinero", "Carpintero", "Alquimista", "Constructor" }; // same order as MainJob

    // Same order as WeaponType, with the grammatical gender and number the suffixes agree with.
    static readonly (string name, bool feminine, bool plural)[] TypeNames =
    {
        ("Espada corta", true, false), ("Espadón", false, false), ("Sable", false, false), ("Espada", true, false),
        ("Katana", true, false), ("Estoque", false, false), ("Daga", true, false),
        ("Hacha", true, false), ("Gran hacha", true, false), ("Maza", true, false), ("Gran maza", true, false),
        ("Martillo", false, false), ("Gran martillo", false, false), ("Lanza", true, false), ("Alabarda", true, false),
        ("Arco corto", false, false), ("Arco largo", false, false), ("Arco recurvo", false, false),
        ("Ballesta", true, false), ("Ballesta pesada", true, false), ("Bastón", false, false), ("Báculo", false, false),
        ("Varita", true, false), ("Tótem", false, false), ("Calavera", true, false), ("Cetro", false, false), ("Relicario", false, false),
        ("Rodela", true, false), ("Escudo", false, false), ("Pavés", false, false),
        ("Nudilleras", true, true), ("Guanteletes", false, true), ("Garras", true, true),
        ("Ballesta de repetición", true, false), ("Grimorio", false, false), ("Orbe", false, false),
    };
    static readonly string[] FamilyNames = // same order as WeaponFamily
    {
        "Espada", "Katana", "Estoque", "Daga", "Hacha", "Maza y martillo", "Lanza", "Arco", "Ballesta", "Bastón", "Varita", "Foco oscuro", "Símbolo sagrado", "Escudo", "Puños",
        "Ballesta de repetición", "Grimorio", "Orbe",
    };
    static readonly string[] HandsNames = { "una mano", "dos manos", "mano secundaria" };
    static readonly string[] DamageKindNames = { "corte", "perforación", "contundente", "mágico" };
    static readonly string[] StatNames = { "Fuerza", "Destreza", "Inteligencia", "Sabiduría", "Constitución", "Carisma", "Suerte" };
    static readonly string[] MaterialNames = { "Hierro", "Acero", "Mitril", "Oricalco", "Lunar", "Adamantita" };
    public static string MetalOf(Rarity r) => MaterialNames[System.Math.Clamp((int)r, 0, MaterialNames.Length - 1)];
    static readonly string[] EffectNames =
        { "Daño de fuego", "Daño de hielo", "Daño de rayo", "Robo de vida", "Golpe crítico", "Velocidad de ataque", "Penetración de armadura", "Daño a no-muertos" };
    static readonly string[] EffectSuffixes =
        { "de las llamas", "de la escarcha", "de la tormenta", "del vampiro", "del verdugo", "del viento", "perforante", "sagrad*" }; // *: a or o, by gender
    static readonly string[] PassiveNames = { "Sed de sangre", "Filo eterno", "Bendición del héroe", "Segundo aliento" };
    static readonly string[] ActiveNames = { "Tajo dimensional", "Hoja llameante", "Juicio celestial", "Paso sombrío" };

    public static string Of(Rarity r) => RarityNames[(int)r];
    public static string Of(MissionResult r) => ResultNames[(int)r];
    public static string Of(Building b) => BuildingNames[(int)b];
    public static string Of(AdventurerClass c) => ClassNames[(int)c];
    public static string Of(GatherJob j) => GatherJobNames[(int)j];
    public static string Of(MainJob j) => MainJobNames[(int)j];
    public static string ClassOf(Adventurer a) => a.ClassPending ? "Sin clase" : Of(a.Class);

    // The class menu at the vocation crystal, in AdventurerClass order.
    static readonly string[] ClassWeaponLines =
    {
        "Cuerpo a cuerpo: espadas, espadones, dagas, hachas, mazas, martillos, lanzas y escudo", "Espada y escudo (también maza o lanza)", "Guanteletes", "Dagas (también estoque)",
        "Arco (también ballestas)", "Bastón (también varita, grimorio u orbe)", "Foco oscuro (también bastón, grimorio, daga ritual u orbe)",
        "Maza (también símbolo sagrado, bastón u orbe)",
    };
    static readonly string[] ClassRoleLines =
    {
        "Daño cuerpo a cuerpo: abre manadas y golpea fuerte. Usa vigor.",
        "El muro: atrae a los enemigos, aguanta y los aturde. Usa vigor.",
        "Se mete, corta los ataques del enemigo y sale. Junta ki pegando.",
        "Elige a su presa: sigilo y golpes por la espalda. Usa vigor.",
        "Daño constante desde lejos y control de la distancia. Usa vigor.",
        "Magia en área: fuerte, frágil y lento de preparar. Usa maná.",
        "Desgasta: maldice, envenena y roba vida. Usa maná.",
        "Sostiene al grupo: cura y quita estados. Usa maná.",
    };
    // What the class is, told before the first stat points.
    static readonly string[] ClassAboutLines =
    {
        "El Guerrero domina las armas cuerpo a cuerpo. Se mete entre los enemigos y los castiga, pesado y fuerte o ligero y rápido, como quieras.",
        "El Caballero es el muro del grupo: con su escudo atrae a los enemigos y aguanta los golpes para que los demás peguen.",
        "El Luchador pelea con los puños. Junta ki golpeando y lo gasta en técnicas que cortan los ataques del enemigo.",
        "El Ladrón espera su momento: se esconde, aparece por la espalda y termina con su presa. Es ágil, pero aguanta poco.",
        "El Tirador pelea de lejos con arco o ballesta y mantiene a raya a todo lo que intenta acercarse.",
        "El Hechicero manda sobre la magia: daña a varios a la vez, pero es frágil y sus hechizos fuertes tardan en prepararse.",
        "El Brujo hace tratos con la oscuridad: maldice, envenena y roba vida. Algún hechizo lo paga con su propia sangre.",
        "El Sanador mantiene vivo al grupo: cura, quita estados y, si hace falta, ataca con luz.",
    };
    public static string ClassAbout(AdventurerClass c) => ClassAboutLines[(int)c];
    public static string ClassWeapon(AdventurerClass c) => ClassWeaponLines[(int)c];
    public static string ClassRole(AdventurerClass c) => ClassRoleLines[(int)c];

    // One short line per base skill, without numbers (those live in Core/Skills.cs and change with balance).
    public static string SkillBlurb(SkillRecipe r) => r.Id switch
    {
        "wide_slash" => "Barrido frontal que alcanza a todos los de adelante.",
        "shoulder_charge" => "Embestís hacia adelante y empujás al enemigo.",
        "war_cry" => "Por unos segundos pegás más fuerte y más rápido.",
        "breaker" => "Golpe vertical lento y enorme.",
        "steel_whirl" => "Dos giros que golpean todo alrededor.",
        "challenge" => "Los enemigos cercanos pasan a atacarte a vos.",
        "iron_stance" => "Por unos segundos recibís menos daño.",
        "shield_slam" => "Cargás con el escudo, empujás y aturdís.",
        "iron_stomp" => "Pisotón que daña, empuja y aturde alrededor.",
        "shield_riposte" => "Si te golpean a tiempo, devolvés el golpe y aturdís.",
        "knuckle_burst" => "Tres golpes rápidos sin costo que cargan ki.",
        "fleeting_step" => "Atravesás sin recibir daño y después atacás más rápido.",
        "rift_palm" => "Palmada fuerte que manda lejos al enemigo.",
        "low_sweep" => "Patada circular que daña y frena alrededor.",
        "fist_path" => "Golpe en línea que daña y empuja a toda la fila.",
        "double_stab" => "Dos puñaladas, mejores por la espalda.",
        "thrown_dagger" => "Lanzás una daga a distancia.",
        "smoke_veil" => "Salto atrás, sigilo y más velocidad.",
        "advantage_leap" => "Aparecés a la espalda del objetivo y golpeás.",
        "ambush" => "Tu golpe más fuerte, enorme por la espalda.",
        "volley_burst" => "Tres flechas seguidas que salen solas.",
        "arrow_fan" => "Flechas en abanico, como una escopeta.",
        "twin_bolts" => "Dos flechas que siguen al objetivo.",
        "fall_back" => "Saltás hacia atrás disparando.",
        "feather_downpour" => "Lluvia de flechas sobre un punto.",
        "magic_darts" => "Tres dardos de maná que persiguen.",
        "mage_barrier" => "Barrera propia hecha de tu maná: absorbe todo el daño hasta romperse.",
        "focus_spark" => "Disparo del elemento de tu foco, con su estado.",
        "arcane_orb" => "Explosión preparada sobre un punto.",
        "mana_beam" => "Rayo largo que atraviesa a todos en línea.",
        "soothing_touch" => "Cura a un aliado, o a vos.",
        "dawn_spark" => "Proyectil de luz para atacar de lejos.",
        "protective_barrier" => "Barrera sobre un aliado, o sobre vos: absorbe todo el daño hasta romperse.",
        "relief_circle" => "Círculo que cura y quita un estado a todos los que estén dentro.",
        "swift_succour" => "Cura grande al instante, para emergencias.",
        "umbral_bolt" => "Proyectil oscuro que persigue.",
        "dusk_mark" => "Maldice al objetivo.",
        "vital_sip" => "Daña y te cura con la vida robada.",
        "penumbra_pool" => "Charco que daña, frena y envenena.",
        "blood_price" => "Pagás con tu vida un golpe enorme que maldice.",
        _ => "",
    };
    public static string Of(Season s) => SeasonNames[(int)s];
    public static string Of(ContractKind k) => ContractKindNames[(int)k];
    public static string Of(ErrandDistance d) => ErrandDistanceNames[(int)d];
    public static string Of(Weather w) => WeatherNames[(int)w];
    public static string Weekday(int weekday) => WeekdayNames[(weekday % WeekdayNames.Length + WeekdayNames.Length) % WeekdayNames.Length];
    public static string ClassList => string.Join(", ", ClassNames);
    public static string Difficulty(int estimate) => DifficultyNames[estimate];
    public static string Effect(int type) => EffectNames[type];
    public static string Passive(int index) => PassiveNames[index];
    public static string Active(int index) => ActiveNames[index];

    static readonly string[] RoomKindNames = { "Entrada", "Combate", "Lugar seguro", "Cofre", "Jefe", "Núcleo" }; // DungeonRoomKind order
    public static string Of(DungeonRoomKind k) => RoomKindNames[(int)k];

    static readonly string[] GuildRoomKindNames = // RoomKind order
    {
        "Recepción", "Sala de clase", "Oficina del Jefe", "Aposentos del Jefe", "Almacén",
        "Comedor", "Cocina", "Hostal", "Herrería", "Tienda", "Establo",
    };
    public static string Of(RoomKind k) => GuildRoomKindNames[(int)k];

    static readonly string[] CrestFigureNames = // CrestFigure order
    {
        "León", "Grifo", "Guiverno", "Cabeza de dragón", "Lobo", "Oso", "Águila coronada", "Ciervo", "Cuervo", "Búho", "Unicornio",
        "Pegaso", "Gallo", "Serpiente marina", "Castillo", "Torre", "Corona", "Espada", "Espadas cruzadas", "Espada alada",
        "Hachas cruzadas", "Martillo", "Arco", "Yelmo", "Guantelete", "Cáliz", "Llave", "Roble", "Flor de lis", "Rosa", "Sol", "Luna",
        "Estrella", "Rosa de los vientos", "Llama", "Calavera", "Yunque", "Ancla", "Gavilla de trigo", "Arpa", "Libro y pluma", "Alas",
        "Toro", "Jabalí", "Gato", "Tigre", "Cobra", "Tortuga", "Carpa koi", "Araña", "Escorpión", "Murciélago", "Fénix", "Hidra", "Cerbero",
        "Kraken", "Minotauro", "Medusa", "Quimera", "Basilisco", "Dragón oriental", "Dragón enroscado", "Zorro de nueve colas", "Oni",
        "Sirena", "Gólem", "Círculo de invocación", "Portal", "Slime", "Cristal de núcleo", "Placa de aventurero", "Pergamino de contrato",
        "Poción", "Sombrero de mago", "Grimorio", "Espada en la piedra", "Mímico", "Corona de Rey Demonio", "Hada", "Gema", "Runa de fuego",
        "Runa de marea", "Runa de viento", "Runa de piedra", "Runa de estrella", "Runa del umbral", "Ojo que todo lo ve", "Nudo",
        "Uróboros", "Espíritus gemelos", "Triángulo de elementos", "Árbol rúnico", "Tridente", "Guadaña", "Rodela", "Farol", "Loto",
        "Montaña", "Seta", "Laurel",
    };
    static readonly string[] CrestGroupNames = { "Bestias", "Míticas", "Armas y oficios", "Isekai", "Runas", "Símbolos", "Naturaleza", "Edificios" }; // CrestGroup order
    public static string Of(CrestFigure f) => CrestFigureNames[(int)f];
    public static string Of(CrestGroup g) => CrestGroupNames[(int)g];

    static readonly string[] PlanProblemNames = // PlanProblem order
    {
        "",
        "La sala se sale de la parcela del gremio",
        "La sala debe medir al menos 3 × 3 m",
        "La sala se superpone con otra",
        "Debe compartir al menos 2 m de pared con una sala contigua",
        "Los Aposentos del Jefe solo pueden conectarse con una Oficina del Jefe",
        "Ya existe una Recepción",
        "No se encontró la sala",
        "Solo se puede mover un borde por vez",
        "El cambio dejaría una puerta sin pared",
        "Al mover la sala debe conservar su tamaño",
        "La Recepción no se puede mover ni quitar",
        "El cambio dejaría otras salas aisladas de la entrada",
        "La pared sur de la Recepción necesita espacio libre para la entrada",
        "La sala bloquearía la entrada del gremio",
    };
    public static string Of(PlanProblem p) => PlanProblemNames[(int)p];

    public static string Of(WeaponFamily f) => FamilyNames[(int)f];

    // ---------- Combat arena ----------

    static readonly string[] SpeciesNames = { "Slime", "Goblin", "Lobo", "Caudillo hobgoblin" }; // Species order, all masculine
    static readonly string[] TraitAdjectives = { "", "ágil", "acorazado", "cobarde", "bruto" };    // EnemyTrait order
    static readonly string[] ElementNames = { "", "de fuego", "de hielo", "de rayo", "venenoso", "de luz", "de oscuridad" };  // Element order
    static readonly string[] CarriedNames = { "", "con garrote", "con lanza", "con dagas", "con arco", "" }; // GoblinWeapon order
    static readonly string[] StatusNames = { "Quemadura", "Veneno", "Sangrado", "Congelación", "Electrocución", "Ralentización", "Maldición" }; // Status order
    static readonly string[] Lessons =
    {
        "atacar y retirarse; leer un aviso largo", "la posición importa: que no te rodeen; guardia y parry",
        "esquivar a tiempo; la amenaza viene de los costados", "romper la guardia con pesados o por la espalda; leer el golpe rojo",
    };

    // e.g. "Goblin ágil de fuego", "Slime chico venenoso", "Caudillo hobgoblin", "Goblin de fuego acorazado de élite".
    public static string EnemyName(EnemySpec e)
    {
        string name = e.Species == Species.Goblin && e.Weapon == GoblinWeapon.Focus ? "Aprendiz de chamán goblin" : SpeciesNames[(int)e.Species];
        if (e.Small) name += " chico";
        if (e.Elite == EliteKind.None && e.Trait != EnemyTrait.None) name += " " + TraitAdjectives[(int)e.Trait];
        if (e.Trait2 != EnemyTrait.None) name += " y " + TraitAdjectives[(int)e.Trait2];
        if (e.Element != Element.None) name += " " + ElementNames[(int)e.Element];
        if (e.Elite != EliteKind.None) name += e.Elite == EliteKind.Armoured ? " acorazado de élite" : " veloz de élite";
        return name;
    }

    static readonly string[] WeightNames = { "Ligera", "Media", "Pesada" };                        // WeightClass order
    static readonly string[] ShoveNames = { "no se mueve", "tambalea", "retrocede", "sale despedido" }; // ShoveResult order

    static readonly string[] HabitNames = { "nada", "básicos sin parar", "pesado o carga", "pasos rápidos sin parar", "tortuga con guardia", "finta", "distancia" }; // Habit order
    static readonly string[] ResponseNames = { "nada", "guardia", "paso lateral", "paso atrás", "parry", "ataca" };                            // EnemyResponse order
    public static string Of(Habit h) => HabitNames[(int)h];
    public static string Of(EnemyResponse r) => ResponseNames[(int)r];

    public static string Of(WeightClass w) => WeightNames[(int)w];
    public static string Of(ShoveResult r) => ShoveNames[(int)r];
    // A heavy's side: the player's own (from the striker), and an enemy's as it reaches the player (its left comes on your right).
    static readonly string[] ArcNames = { "desde la izquierda", "desde la derecha", "desde arriba", "de frente" }; // HeavyArc order
    static readonly string[] IncomingNames = { "por tu derecha", "por tu izquierda", "desde arriba", "de frente" };
    public static string Of(HeavyArc a) => ArcNames[(int)a];
    public static string Incoming(HeavyArc a) => IncomingNames[(int)a];
    public static string Carried(GoblinWeapon w) => CarriedNames[(int)w];
    public static string Of(Status s) => StatusNames[(int)s];
    public static string Of(Buff b) => b switch { Buff.Might => "Fortaleza", Buff.Haste => "Celeridad", Buff.Guard => "Guardia", Buff.Flurry => "Frenesí", _ => "Bendición" };
    // Element, cost and cooldown of a skill, for the inventory.
    public static string SkillFacts(SkillRecipe r)
    {
        string element = r.Element != Element.None ? DamageOf(r.Element) : !r.Has(SkillEffectKind.Damage) ? null : r.Pure ? DamageOf(Element.None) : "el de tu arma";
        string cost = r.Cost > 0 ? $"{r.Cost:0} de {(r.Resource == SkillResource.Mana ? "maná" : r.Resource == SkillResource.Ki ? "ki" : "vigor")}" : "gratis";
        if (r.LifeShare > 0) cost += $" y {r.LifeShare * 100:0} % de tu vida";
        return (element != null ? $"Elemento: {element} · " : "Sin daño · ") + $"Costo: {cost} · Espera: {r.Cooldown:0.#} s";
    }

    public static string Skill(SkillRecipe r) => r.Id switch
    {
        "wide_slash" => "Tajo Ancho", "shoulder_charge" => "Embestida de Hombro", "war_cry" => "Aliento de Guerra",
        "breaker" => "Golpe Quebrantador", "steel_whirl" => "Remolino de Acero",
        "challenge" => "Desafío", "iron_stance" => "Postura Férrea", "shield_slam" => "Embate de Escudo",
        "iron_stomp" => "Pisotón de Hierro", "shield_riposte" => "Contragolpe de Escudo",
        "knuckle_burst" => "Ráfaga de Nudillos", "fleeting_step" => "Paso Fugaz", "rift_palm" => "Palma Rompeolas",
        "low_sweep" => "Barrido Bajo", "fist_path" => "Senda del Puño",
        "double_stab" => "Puñalada Doble", "thrown_dagger" => "Daga Arrojadiza", "smoke_veil" => "Velo de Humo",
        "advantage_leap" => "Salto Ventajoso", "ambush" => "Emboscada",
        "volley_burst" => "Ráfaga", "arrow_fan" => "Abanico de Flechas", "twin_bolts" => "Par de Saetas",
        "fall_back" => "Repliegue", "feather_downpour" => "Aguacero de Plumas",
        "magic_darts" => "Dardos Mágicos", "mage_barrier" => "Barrera de Mago", "focus_spark" => "Chispa del Foco",
        "arcane_orb" => "Orbe Arcano", "mana_beam" => "Rayo de Maná",
        "soothing_touch" => "Toque de Alivio", "dawn_spark" => "Chispa de Alba", "protective_barrier" => "Barrera Protectora",
        "relief_circle" => "Círculo de Alivio", "swift_succour" => "Socorro Inmediato",
        "umbral_bolt" => "Saeta Umbría", "dusk_mark" => "Marca del Ocaso", "vital_sip" => "Sorbo Vital",
        "penumbra_pool" => "Charco de Penumbra", "blood_price" => "Precio de Sangre", _ => r.Id,
    };
    static readonly string[] CombatPassiveNames = // PassiveId order
    {
        "Brazo de Yunque", "Encadenado Feroz", "Ritmo de Batalla", "Piel Curtida", "Segundo Aliento", "Impulso", "Sin Retroceso", "Rompeguardias",
        "Brazo de Muralla", "Escudo Hondo", "Inamovible", "Hábito de Hierro", "Voz de Mando", "Filo tras el Escudo", "Baluarte Vivo", "Golpe Seco",
        "Respiración Honda", "Ki Latente", "Antebrazos", "Nudillos de Piedra", "Puño Cargado", "Impulso", "Desliz", "Contrapaso",
        "Pasos Mudos", "Ventaja", "Pulso Frío", "Punto Vital", "Reflejos", "Mano Suelta", "Desvanecer", "Sin Peso",
        "Distancia Justa", "Mano Rápida", "Carcaj Ligero", "Paso Firme", "Pie Atento", "Vuelo Veloz", "Tanda Corta", "Salto Largo",
        "Concentración", "Lengua Ágil", "Economía Arcana", "Onda Larga", "Mente Fría", "Sobrecarga", "Proyectil Extra", "Canal Abierto",
        "Sombra Persistente", "Ceniza Fría", "Sed", "Carne como Moneda", "Deuda Carmesí", "Maldición Honda", "Ocaso Largo", "Contagio",
        "Manos Tibias", "Palabra Breve", "Triaje", "Amparo Largo", "Mano Limpia", "Mano Firme", "Fuente Serena", "Luz Severa",
        "Segundo Paso", "Respiro", "Oportunista", "Sangre Fría", "Espalda con Espalda", "Mula de Carga", "Adrenalina", "Primer Golpe",
    };
    public static string Of(PassiveId p) => CombatPassiveNames[(int)p];
    // One line with the value at the current rank (rank 1's when none is bought yet).
    public static string Describe(PassiveId p, int rank)
    {
        var d = PassiveCatalog.Of(p);
        int i = System.Math.Max(rank, 1) - 1;
        float v = d.Values[i] * 100;
        return p switch
        {
            PassiveId.AnvilArm => $"+{v:0} % daño de pesados cargados y habilidades pesadas",
            PassiveId.FeralChain => $"+{v:0} % al siguiente pesado por cada pesado seguido sin esquivar (hasta {PassiveTuning.FeralChainMaxStacks})",
            PassiveId.BattleRhythm => $"cada golpe básico que acierta quita {d.Values[i]:0.0} s a las esperas",
            PassiveId.TannedHide => $"−{v:0} % daño recibido mientras atacas",
            PassiveId.SecondWind => $"con vida ≤ {v:0} %: cura {d.Values2[i] * 100:0} % y +{PassiveTuning.SecondWindVigor:0} vigor (cada {PassiveTuning.SecondWindCooldown:0} s)",
            PassiveId.Momentum => $"+{v:0} % velocidad corriendo hacia la espalda de un enemigo a {PassiveTuning.MomentumRange:0} m",
            PassiveId.Steadfast => $"cargando un pesado, los golpes ligeros no te interrumpen pero hacen +{v:0} % daño",
            PassiveId.GuardBreaker => $"+{v:0} % resistencia que le cuesta a un enemigo bloquear tus pesados",
            PassiveId.BulwarkArm => $"−{v:0} % resistencia por golpe bloqueado",
            PassiveId.DeepShield => $"el bloqueo absorbe +{v:0} % más de daño (tope {CombatTuning.MaxBlockReduction * 100:0} %)",
            PassiveId.Immovable => $"+{v:0} % aplomo contra empujes y derribos",
            PassiveId.IronHabit => $"con equipo pesado: +{v * PassiveTuning.IronHabitMoveShare:0.#} % velocidad de movimiento y distancia del esquive, y −{v:0} % de lo que el peso alarga el esquive",
            PassiveId.CommandVoice => $"las provocaciones y Guardia duran +{d.Values[i]:0} s",
            PassiveId.ShieldEdge => $"tras bloquear un golpe, tu siguiente ataque o habilidad en {PassiveTuning.ShieldEdgeWindow:0} s hace +{v:0} % daño",
            PassiveId.LivingBulwark => $"con escudo o armadura pesada: +{v:0} % de vida máxima",
            PassiveId.DryBlow => $"tus aturdimientos duran +{d.Values[i]:0.0} s",
            PassiveId.DeepBreath => $"+{v:0} % ki ganado de cualquier fuente",
            PassiveId.LatentKi => $"empiezas cada combate con {d.Values[i]:0} de ki en vez de 0",
            PassiveId.Forearms => $"parry exitoso: +{d.Values[i]:0} ki extra",
            PassiveId.StoneKnuckles => $"+{v:0} % daño de golpes básicos",
            PassiveId.ChargedFist => $"+{v:0} % daño de habilidades mientras tengas {PassiveTuning.ChargedFistKiThreshold:0} o más de ki",
            PassiveId.BrawlerMomentum => $"los bonos que suben la velocidad de ataque duran +{d.Values[i]:0.#} s",
            PassiveId.Slip => $"la invulnerabilidad del esquive dura +{d.Values[i]:0.00} s",
            PassiveId.Counterstep => $"esquivar un ataque en sus últimos {PassiveTuning.CounterstepWindow:0.0} s da +{d.Values[i]:0} ki",
            PassiveId.SilentSteps => $"el sigilo dura +{d.Values[i]:0.#} s",
            PassiveId.Advantage => $"+{v:0} % daño en cualquier golpe por la espalda",
            PassiveId.ColdPulse => $"+{v:0} % daño crítico",
            PassiveId.VitalPoint => $"+{v:0} % prob. de crítico contra quien no te tiene de blanco (tope {StatTuning.CritCap * 100:0} %)",
            PassiveId.Reflexes => $"tras esquivar, Celeridad {d.Values[i]:0.#} s",
            PassiveId.LooseHand => $"−{v:0} % enfriamiento de habilidades de desplazamiento y arrojadas",
            PassiveId.Vanish => $"matar te da sigilo {d.Values[i]:0.##} s (cada {PassiveTuning.VanishCooldown:0} s)",
            PassiveId.Weightless => $"con armadura ligera o sin ella, la esquiva recorre +{d.Values[i]:0.#} m",
            PassiveId.RightDistance => $"+{v:0} % daño de flechas y virotes que aciertan a más de {PassiveTuning.RightDistanceFrom:0} m",
            PassiveId.QuickHand => $"sobretensar va {v:0} % más rápido",
            PassiveId.LightQuiver => $"+{v:0} % velocidad de ataque con arco o ballesta",
            PassiveId.SureStep => $"+{v:0} % velocidad al moverte tensando el arco",
            PassiveId.AlertFoot => $"tras un paso rápido o un desplazamiento, la siguiente flecha en {PassiveTuning.AlertFootWindow:0} s hace +{v:0} % daño",
            PassiveId.SwiftFlight => $"+{v:0} % velocidad de flechas y virotes",
            PassiveId.ShortVolley => $"−{v:0} % enfriamiento de habilidades que sueltan varias flechas",
            PassiveId.LongLeap => $"+{d.Values[i]:0.#} m al paso rápido y a los desplazamientos de habilidad",
            PassiveId.Concentration => $"+{v:0} % daño tras {PassiveTuning.ConcentrationDelay:0} s sin recibir un golpe",
            PassiveId.AgileTongue => $"−{v:0} % casteo de habilidades y +{v:0} % carga de hechizos",
            PassiveId.ArcaneEconomy => $"si una habilidad acierta {PassiveTuning.ArcaneEconomyMinHits} o más veces, +{d.Values[i]:0} maná (una vez por uso)",
            PassiveId.LongWave => $"+{v:0} % alcance máximo de habilidades (el radio no cambia)",
            PassiveId.ColdMind => $"{v:0} % de resistir un ataque que interrumpe el casteo",
            PassiveId.Overcharge => $"{v:0} % prob. al usar una habilidad de sobrecargarla (+{(PassiveTuning.OverchargeDamage - 1) * 100:0} % daño)",
            PassiveId.ExtraProjectile => $"{v:0} % prob. de lanzar un proyectil extra en habilidades de proyectil",
            PassiveId.OpenChannel => $"permite moverse al {v:0} % de velocidad durante el casteo de maná",
            PassiveId.LingeringShadow => $"las habilidades de zona duran +{v:0} % más",
            PassiveId.ColdAsh => $"+{v:0} % daño contra objetivos con Maldición o Veneno",
            PassiveId.Thirst => $"la curación por drenaje es +{v:0} % mayor",
            PassiveId.FleshAsCoin => $"las habilidades que cuestan vida hacen +{v:0} % daño",
            PassiveId.CrimsonDebt => $"−{v:0} % costo de vida de las habilidades",
            PassiveId.DeepCurse => $"la Maldición recorta +{v:0} % más el daño y la curación recibida",
            PassiveId.LongDusk => $"la Maldición dura +{d.Values[i]:0} s",
            PassiveId.Contagion => $"al morir un enemigo maldito, la Maldición pasa al más cercano a {d.Values[i]:0} m con su duración restante",
            PassiveId.WarmHands => $"+{v:0} % curación",
            PassiveId.BriefWord => $"−{v:0} % preparación de habilidades que curan",
            PassiveId.Triage => $"curar a un aliado con menos de {PassiveTuning.TriageThreshold * 100:0} % de vida cura +{v:0} % más",
            PassiveId.LongBlessing => $"Bendición dura +{d.Values[i]:0} s",
            PassiveId.CleanHands => $"−{d.Values[i]:0} s enfriamiento de habilidades que limpian",
            PassiveId.SteadyHands => $"−{v:0} % ralentización al preparar una habilidad",
            PassiveId.SereneSpring => $"−{v:0} % maná en habilidades que curan",
            PassiveId.SternLight => $"+{v:0} % daño de luz",
            PassiveId.SecondStep => $"−{v:0} % resistencia del paso rápido",
            PassiveId.Breather => $"+{v:0} % recuperación de resistencia tras {PassiveTuning.BreatherDelay:0} s sin atacar ni recibir",
            PassiveId.Opportunist => $"+{v:0} % daño a enemigos derribados o aturdidos",
            PassiveId.ColdBlood => $"−{v:0} % duración de estados negativos",
            PassiveId.BackToBack => $"−{v:0} % daño recibido con un aliado a {PassiveTuning.BackToBackRange:0} m",
            PassiveId.PackMule => $"−{v:0} % de lo que el peso frena al correr",
            PassiveId.Adrenaline => $"hasta +{v:0} % velocidad cuanto menos vida",
            PassiveId.FirstStrike => $"+{v:0} % daño del primer golpe a cada enemigo",
            _ => "",
        };
    }
    public static string Of(Stat s) => StatNames[(int)s];
    public static string Lesson(Species s) => Lessons[(int)s];
    public static string Of(Element e) => e == Element.None ? "sin elemento" : ElementNames[(int)e];
    static readonly string[] DamageElementNames = { "maná", "fuego", "hielo", "rayo", "naturaleza", "luz", "oscuridad" }; // Element order
    // The element as a kind of damage, for resistances: magic with no element is mana.
    public static string DamageOf(Element e) => DamageElementNames[(int)e];

    static readonly string[] StageNames = { "la parcela", "los cimientos", "la estructura", "la cabaña", "la casa", "la mansión" }; // HomeStage order
    public static string Of(HomeStage s) => StageNames[(int)s];

    public static string HomeStageCost(HomeStage next, int woodNeed, int stoneNeed, int upgradeCost, int fee)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (woodNeed > 0) parts.Add($"{woodNeed} de madera");
        if (stoneNeed > 0) parts.Add($"{stoneNeed} de piedra");
        if (upgradeCost > 0) parts.Add(Currency.Format(upgradeCost));
        parts.Add($"{Currency.Format(fee)} obreros");
        return $"{Of(next)} ({string.Join(" + ", parts)})";
    }

    public static string MissingMaterials(int lackWood, int lackStone)
    {
        if (lackWood > 0 && lackStone > 0) return $"{lackWood} de madera y {lackStone} de piedra";
        if (lackWood > 0) return $"{lackWood} de madera";
        if (lackStone > 0) return $"{lackStone} de piedra";
        return "";
    }

    static readonly string[] TradeNames = { "Botica", "Curtiduría", "Herrería", "Comida", "Sastrería" }; // Trade order
    public static string Of(Trade t) => TradeNames[(int)t];

    static readonly string[] DistrictNames = { "barrio noble", "barrio medio", "barrio del borde" }; // District order
    public static string Of(District d) => DistrictNames[(int)d];

    static readonly string[] NpcStateNames =
    {
        "descansando en el salón", "yendo al mostrador", "esperando al grupo", "saliendo de misión",
        "de misión", "volviendo", "yendo a casa", "en casa", "acompañando al Jefe", "charlando",
        "paseando por el pueblo", "pidiendo una parcela", "en la plaza", "yendo al tablón",
    }; // AdventurerNpc.State order
    public static string Of(AdventurerNpc.State s) => NpcStateNames[(int)s];

    public static string Gendered(Adventurer a, string male, string female) =>
        a != null && a.Gender == Gender.Female ? female : male;

    // e.g. "Arco · dos manos · perforación · alcance 32 m · velocidad 1 · Destreza", plus what only some types have
    // ("cargador de 8, recarga 1,6 s", "potencia ×1,6 · área 1,6 m", "no ataca · hechizos +30 % de su poder · recuperación +35 %").
    public static string Traits(Weapon w)
    {
        var t = w.Traits;
        string text = $"{FamilyNames[(int)w.Family]} · {HandsNames[(int)t.Hands]} · {DamageKindNames[(int)t.Damage]} · alcance {t.Reach:0.#} m · velocidad {t.Speed:0.##} · {StatNames[(int)t.Stat]}";
        if (t.Power == 0) text += " · no ataca";
        else
        {
            float hit = w.Damage * t.DamageFactor;
            text += $" · daño por golpe {hit:0.#} · por segundo {hit * t.Speed:0.#}";
            if (t.Power != 1) text += $" · potencia ×{t.Power:0.##}";
        }
        if (t.Magazine > 0) text += $" · cargador de {t.Magazine}, recarga {t.Reload:0.#} s";
        if (t.Area > 0) text += $" · área {t.Area:0.#} m";
        if (t.FocusBoost > 0) text += $" · hechizos +{t.FocusBoost:P0} de su poder";
        if (t.Recovery > 0) text += $" · recuperación +{t.Recovery:P0}";
        return text;
    }

    // Gender and number of a weapon's noun: m, f, and in capitals when plural.
    public static char WeaponForm(Weapon w)
    {
        var (_, feminine, plural) = TypeNames[(int)w.Type];
        char form = feminine ? 'f' : 'm';
        return plural ? char.ToUpperInvariant(form) : form;
    }

    // e.g. "Sable de acero del viento", "Garras de mithril perforantes", or "«Valdris», espadón de mithril sagrado" from Legendary up.
    public static string WeaponName(Weapon w)
    {
        if (w.Bare) return "Puños";
        var (noun, feminine, plural) = TypeNames[(int)w.Type];
        string name = $"{noun} de {MaterialNames[w.Material].ToLower()}";
        if (!Weapon.HasHiddenMagic(w) && w.NameEffect is int effect)
        {
            string suffix = EffectSuffixes[effect];
            if (suffix.EndsWith("*")) suffix = suffix.TrimEnd('*') + (feminine ? "a" : "o");
            if (plural && !suffix.StartsWith("de")) suffix += "s"; // adjectives agree; "de las llamas" does not change
            name += " " + suffix;
        }
        return w.ProperName != null ? $"«{w.ProperName}», {name.ToLower()}" : name;
    }

    // Expresividad: idle stance and floor-sit names (IdleStances ids carry no accents).
    public static string Stance(string id) => id switch
    {
        "Timida" => "Tímida",
        "Rodilla" => "Una rodilla arriba",
        _ => id,
    };

    // Resting faces (FaceMoods.Moods ids), in the character's gender.
    public static string FaceMood(string id, bool female) => id switch
    {
        "neutral" => "Neutral",
        "happy" => "Feliz",
        "serious" => female ? "Seria" : "Serio",
        "stern" => female ? "Ceñuda" : "Ceñudo", // serious leaning to angry; short to fit the Expresividad columns
        "shy" => female ? "Tímida" : "Tímido",
        "sad" => female ? "Deprimida" : "Deprimido",
        "poker" => "Cara de póker",
        "bored" => female ? "Aburrida" : "Aburrido",
        "smug" => female ? "Presumida" : "Presumido",
        _ => id,
    };

    // Facial gestures (FaceMoods.Gestures ids).
    public static string FaceGesture(string id) => id switch
    {
        "laugh" => "Risa",
        "smile" => "Sonrisa",
        "sorrow" => "Tristeza",
        "surprise" => "Asombro",
        "anger" => "Enojo",
        "wink" => "Guiño",
        "pout" => "Puchero",
        _ => id,
    };
}
