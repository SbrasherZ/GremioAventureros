using AdventurersGuild.Core;

// Player-facing text for core enums and indices (Spanish default, English when Loc.IsEnglish).
// This is the single place to replace with localization tables later.
public static partial class DisplayText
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
    static readonly string[] MainJobNames = { "Herrero", "Curtidor", "Sastre", "Cocinero", "Carpintero", "Alquimista", "Constructor", "Tasador" }; // same order as MainJob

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
    public static string MetalOf(Rarity r)
    {
        var arr = Loc.IsEnglish ? MaterialNamesEn : MaterialNames;
        return arr[System.Math.Clamp((int)r, 0, arr.Length - 1)];
    }
    static readonly string[] EffectNames =
        { "Daño de fuego", "Daño de hielo", "Daño de rayo", "Robo de vida", "Golpe crítico", "Velocidad de ataque", "Penetración de armadura", "Daño a no-muertos" };
    static readonly string[] EffectSuffixes =
        { "de las llamas", "de la escarcha", "de la tormenta", "del vampiro", "del verdugo", "del viento", "perforante", "sagrad*" }; // *: a or o, by gender
    static readonly string[] PassiveNames = { "Sed de sangre", "Filo eterno", "Bendición del héroe", "Segundo aliento" };
    static readonly string[] ActiveNames = { "Tajo dimensional", "Hoja llameante", "Juicio celestial", "Paso sombrío" };

    public static string Of(Rarity r) => (Loc.IsEnglish ? RarityNamesEn : RarityNames)[(int)r];
    public static string Of(MissionResult r) => (Loc.IsEnglish ? ResultNamesEn : ResultNames)[(int)r];
    public static string Of(Building b) => (Loc.IsEnglish ? BuildingNamesEn : BuildingNames)[(int)b];
    public static string Of(AdventurerClass c) => (Loc.IsEnglish ? ClassNamesEn : ClassNames)[(int)c];
    public static string Of(GatherJob j) => (Loc.IsEnglish ? GatherJobNamesEn : GatherJobNames)[(int)j];
    public static string Of(MainJob j) => (Loc.IsEnglish ? MainJobNamesEn : MainJobNames)[(int)j];
    public static string ClassOf(Adventurer a) => a.ClassPending ? Loc.T("Sin clase", "Unassigned") : Of(a.Class);

    // The class menu at the vocation crystal, in AdventurerClass order.
    static readonly string[] ClassWeaponLines =
    {
        "Cuerpo a cuerpo: espadas, espadones, dagas, hachas, mazas, martillos, lanzas y escudo", "Espada y escudo (también maza o lanza)", "Guanteletes", "Dagas (también estoque)",
        "Arco (también ballestas)", "Bastón (también varita, grimorio u orbe)", "Foco oscuro (también bastón, grimorio, daga ritual u orbe)",
        "Símbolo sagrado (también bastón, orbe o maza)",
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
    public static string ClassAbout(AdventurerClass c) => (Loc.IsEnglish ? ClassAboutLinesEn : ClassAboutLines)[(int)c];
    public static string ClassWeapon(AdventurerClass c) => (Loc.IsEnglish ? ClassWeaponLinesEn : ClassWeaponLines)[(int)c];
    public static string ClassRole(AdventurerClass c) => (Loc.IsEnglish ? ClassRoleLinesEn : ClassRoleLines)[(int)c];

    // One short line per base skill, without numbers (those live in Core/Skills.cs and change with balance).
    public static string Of(SkillResource r) => Loc.IsEnglish
        ? (r == SkillResource.Mana ? "Mana" : r == SkillResource.Ki ? "Ki" : "Stamina")
        : (r == SkillResource.Mana ? "Maná" : r == SkillResource.Ki ? "Ki" : "Vigor");

    public static string SkillBlurb(SkillRecipe r)
    {
        if (Loc.IsEnglish) return SkillBlurbEn(r);
        return r.Id switch
    {
        "wide_slash" => "Barrido frontal que alcanza a todos los de adelante.",
        "shoulder_charge" => "Embistes hacia adelante y empujas al enemigo.",
        "war_cry" => "Por unos segundos pegas más fuerte y más rápido.",
        "breaker" => "Golpe vertical lento y enorme.",
        "steel_whirl" => "Dos giros que golpean todo alrededor.",
        "challenge" => "Los enemigos cercanos pasan a atacarte a ti.",
        "iron_stance" => "Por unos segundos recibes menos daño.",
        "shield_slam" => "Cargas con el escudo, empujas y aturdes.",
        "iron_stomp" => "Pisotón que daña, empuja y aturde alrededor.",
        "shield_riposte" => "Si te golpean a tiempo, devuelves el golpe y aturdes.",
        "knuckle_burst" => "Tres golpes rápidos sin costo que cargan ki.",
        "fleeting_step" => "Atraviesas sin recibir daño y después atacas más rápido.",
        "rift_palm" => "Palmada fuerte que manda lejos al enemigo.",
        "low_sweep" => "Patada circular que daña y frena alrededor.",
        "fist_path" => "Golpe en línea que daña y empuja a toda la fila.",
        "double_stab" => "Dos puñaladas, mejores por la espalda.",
        "thrown_dagger" => "Lanzas una daga a distancia.",
        "smoke_veil" => "Salto atrás, sigilo y más velocidad.",
        "advantage_leap" => "Apareces a la espalda del objetivo y golpeas.",
        "ambush" => "Tu golpe más fuerte, enorme por la espalda.",
        "volley_burst" => "Tres flechas seguidas que salen solas.",
        "arrow_fan" => "Flechas en abanico, como una escopeta.",
        "twin_bolts" => "Dos flechas que siguen al objetivo.",
        "fall_back" => "Saltas hacia atrás disparando.",
        "feather_downpour" => "Lluvia de flechas sobre un punto.",
        "magic_darts" => "Tres dardos de maná que persiguen.",
        "mage_barrier" => "Barrera propia hecha de tu maná: absorbe todo el daño hasta romperse.",
        "focus_spark" => "Disparo del elemento de tu foco, con su estado.",
        "arcane_orb" => "Explosión preparada sobre un punto.",
        "mana_beam" => "Rayo largo que atraviesa a todos en línea.",
        "soothing_touch" => "Cura a un aliado, o a ti.",
        "dawn_spark" => "Proyectil de luz para atacar de lejos.",
        "protective_barrier" => "Barrera sobre un aliado, o sobre ti: absorbe todo el daño hasta romperse.",
        "relief_circle" => "Círculo que cura y quita un estado a todos los que estén dentro.",
        "swift_succour" => "Cura grande al instante, para emergencias.",
        "umbral_bolt" => "Proyectil oscuro que persigue.",
        "dusk_mark" => "Maldice al objetivo.",
        "vital_sip" => "Daña y te cura con la vida robada.",
        "penumbra_pool" => "Charco que daña, frena y envenena.",
        "blood_price" => "Pagas con tu vida un golpe enorme que maldice.",
        _ => "",
        };
    }
    public static string Of(Season s) => (Loc.IsEnglish ? SeasonNamesEn : SeasonNames)[(int)s];
    static readonly string[] SeasonArticles = { "de la", "del", "del", "del" }; // "de la Primavera", "del Verano"... Season order
    // A calendar date as the author wants it read: "Día 2 del Verano".
    public static string Date(int day) => DateIn(CalendarRules.DayOfMonth(day), CalendarRules.SeasonOf(day));
    public static string OfSeason(Season s) => Loc.IsEnglish ? SeasonNamesEn[(int)s] : $"de {SeasonNames[(int)s].ToLowerInvariant()}"; // "de primavera"
    public static string DateIn(int dayOfMonth, Season s) => Loc.IsEnglish
        ? $"{SeasonNamesEn[(int)s]} · Day {dayOfMonth}"
        : $"Día {dayOfMonth} {SeasonArticles[(int)s]} {SeasonNames[(int)s]}";
    public static string Of(ContractKind k) => (Loc.IsEnglish ? ContractKindNamesEn : ContractKindNames)[(int)k];
    public static string Of(ErrandDistance d) => (Loc.IsEnglish ? ErrandDistanceNamesEn : ErrandDistanceNames)[(int)d];
    public static string Of(Weather w) => (Loc.IsEnglish ? WeatherNamesEn : WeatherNames)[(int)w];
    public static string Weekday(int weekday)
    {
        var arr = Loc.IsEnglish ? WeekdayNamesEn : WeekdayNames;
        return arr[(weekday % arr.Length + arr.Length) % arr.Length];
    }
    public static string Difficulty(int estimate) => (Loc.IsEnglish ? DifficultyNamesEn : DifficultyNames)[estimate];
    public static string Effect(int type) => (Loc.IsEnglish ? EffectNamesEn : EffectNames)[type];
    public static string Passive(int index) => (Loc.IsEnglish ? PassiveNamesEn : PassiveNames)[index];
    public static string Active(int index) => (Loc.IsEnglish ? ActiveNamesEn : ActiveNames)[index];

    static readonly string[] RoomKindNames = { "Entrada", "Combate", "Lugar seguro", "Cofre", "Jefe", "Núcleo" }; // DungeonRoomKind order
    public static string Of(DungeonRoomKind k) => (Loc.IsEnglish ? RoomKindNamesEn : RoomKindNames)[(int)k];

    static readonly string[] GuildRoomKindNames = // RoomKind order
    {
        "Recepción", "Sala de clase", "Oficina del Jefe", "Aposentos del Jefe", "Almacén",
        "Comedor", "Cocina", "Hostal", "Herrería", "Tienda", "Establo",
    };
    public static string Of(RoomKind k) => (Loc.IsEnglish ? GuildRoomKindNamesEn : GuildRoomKindNames)[(int)k];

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
    public static string Of(CrestFigure f) => (Loc.IsEnglish ? CrestFigureNamesEn : CrestFigureNames)[(int)f];
    public static string Of(CrestGroup g) => (Loc.IsEnglish ? CrestGroupNamesEn : CrestGroupNames)[(int)g];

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
    public static string Of(PlanProblem p) => (Loc.IsEnglish ? PlanProblemNamesEn : PlanProblemNames)[(int)p];

    public static string Of(WeaponFamily f) => (Loc.IsEnglish ? FamilyNamesEn : FamilyNames)[(int)f];

    // ---------- Combat arena ----------

    static readonly string[] SpeciesNames = { "Slime", "Goblin", "Lobo", "Caudillo hobgoblin", "Ciervo", "Jabalí", "Conejo", "Oveja montés", "Oso", "Esqueleto", "Zombi", "Espectro" }; // Species order
    public static string Of(Species s) => (Loc.IsEnglish ? SpeciesNamesEn : SpeciesNames)[(int)s];
    static readonly string[] TraitAdjectives = { "", "ágil", "acorazado", "cobarde", "bruto" };    // EnemyTrait order
    static readonly string[] ElementNames = { "", "de fuego", "de hielo", "de rayo", "venenoso", "de luz", "de oscuridad" };  // Element order
    static readonly string[] CarriedNames = { "", "con garrote", "con lanza", "con dagas", "con arco", "" }; // GoblinWeapon order
    static readonly string[] StatusNames = { "Quemadura", "Veneno", "Sangrado", "Congelación", "Electrocución", "Ralentización", "Maldición" }; // Status order
    static readonly string[] Lessons =
    {
        "atacar y retirarse; leer un aviso largo", "la posición importa: que no te rodeen; guardia y parry",
        "esquivar a tiempo; la amenaza viene de los costados", "romper la guardia con pesados o por la espalda; leer el golpe rojo",
        "acercarse en silencio y atacar antes de que huya", "si se hiere, embiste con sus colmillos",
        "presa rápida y pequeña; acechar entre la hierba alta", "anda en rebaño por la pradera y huye si se asusta",
        "un gigante solitario: cuando se para en dos patas, esquiva el golpe",
        "hoja rápida: haz parry a su estocada o golpéalo con luz", "cadáver lento que no se detiene: guarda distancia y quémalo",
        "espectro que flota: la luz purga su maldición",
    };

    // e.g. "Goblin ágil de fuego", "Slime chico venenoso", "Caudillo hobgoblin", "Goblin de fuego acorazado de élite",
    // "Lobo terrible veloz" (an elite wolf is a dire wolf, its own beast: no "de élite").
    public static string EnemyName(EnemySpec e)
    {
        if (Loc.IsEnglish) return EnemyNameEn(e);
        if (e.Bandit) return "Bandido"; // a person built on the goblin's moves: never named after them
        bool dire = e.Species == Species.Wolf && e.Elite != EliteKind.None;
        string name = e.Species == Species.Goblin && e.Weapon == GoblinWeapon.Focus ? "Aprendiz de chamán goblin" : dire ? "Lobo terrible" : SpeciesNames[(int)e.Species];
        if (e.Small) name += " chico";
        if (e.Elite == EliteKind.None && e.Trait != EnemyTrait.None) name += " " + TraitAdjectives[(int)e.Trait];
        if (e.Trait2 != EnemyTrait.None) name += " y " + TraitAdjectives[(int)e.Trait2];
        if (e.Element != Element.None) name += " " + ElementNames[(int)e.Element];
        if (e.Elite != EliteKind.None) name += (e.Elite == EliteKind.Armoured ? " acorazado" : " veloz") + (dire ? "" : " de élite");
        return name;
    }

    static readonly string[] WeightNames = { "Ligera", "Media", "Pesada" };                        // WeightClass order
    static readonly string[] ShoveNames = { "no se mueve", "tambalea", "retrocede", "sale despedido" }; // ShoveResult order

    static readonly string[] HabitNames = { "nada", "básicos sin parar", "pesado o carga", "pasos rápidos sin parar", "tortuga con guardia", "finta", "distancia" }; // Habit order
    static readonly string[] ResponseNames = { "nada", "guardia", "paso lateral", "paso atrás", "parry", "ataca" };                            // EnemyResponse order
    public static string Of(Habit h) => (Loc.IsEnglish ? HabitNamesEn : HabitNames)[(int)h];
    public static string Of(EnemyResponse r) => (Loc.IsEnglish ? ResponseNamesEn : ResponseNames)[(int)r];

    public static string Of(WeightClass w) => (Loc.IsEnglish ? WeightNamesEn : WeightNames)[(int)w];
    public static string Of(ShoveResult r) => (Loc.IsEnglish ? ShoveNamesEn : ShoveNames)[(int)r];
    // A heavy's side: the player's own (from the striker), and an enemy's as it reaches the player (its left comes on your right).
    static readonly string[] ArcNames = { "desde la izquierda", "desde la derecha", "desde arriba", "de frente" }; // HeavyArc order
    static readonly string[] IncomingNames = { "por tu derecha", "por tu izquierda", "desde arriba", "de frente" };
    public static string Of(HeavyArc a) => (Loc.IsEnglish ? ArcNamesEn : ArcNames)[(int)a];
    public static string Incoming(HeavyArc a) => (Loc.IsEnglish ? IncomingNamesEn : IncomingNames)[(int)a];
    public static string Carried(GoblinWeapon w) => (Loc.IsEnglish ? CarriedNamesEn : CarriedNames)[(int)w];
    public static string Of(Status s) => (Loc.IsEnglish ? StatusNamesEn : StatusNames)[(int)s];
    public static string Of(Buff b) => Loc.IsEnglish
        ? b switch { Buff.Might => "Might", Buff.Haste => "Haste", Buff.Guard => "Guard", Buff.Flurry => "Flurry", _ => "Blessing" }
        : b switch { Buff.Might => "Fortaleza", Buff.Haste => "Celeridad", Buff.Guard => "Guardia", Buff.Flurry => "Frenesí", _ => "Bendición" };
    // Element, cost and cooldown of a skill, for the inventory.
    public static string SkillFacts(SkillRecipe r)
    {
        if (Loc.IsEnglish) return SkillFactsEn(r);
        string element = r.Element != Element.None ? DamageOf(r.Element) : !r.Has(SkillEffectKind.Damage) ? null : r.Pure ? DamageOf(Element.None) : "el de tu arma";
        string cost = r.Cost > 0 ? $"{r.Cost:0} de {(r.Resource == SkillResource.Mana ? "maná" : r.Resource == SkillResource.Ki ? "ki" : "vigor")}" : "gratis";
        if (r.LifeShare > 0) cost += $" y {r.LifeShare * 100:0} % de tu vida";
        return (element != null ? $"Elemento: {element} · " : "Sin daño · ") + $"Costo: {cost} · Espera: {r.Cooldown:0.#} s";
    }

    public static string Skill(SkillRecipe r) => Loc.IsEnglish
        ? r.Id switch
        {
            "wide_slash" => "Wide Slash", "shoulder_charge" => "Shoulder Charge", "war_cry" => "War Cry",
            "breaker" => "Crushing Blow", "steel_whirl" => "Steel Whirlwind",
            "challenge" => "Challenge", "iron_stance" => "Iron Stance", "shield_slam" => "Shield Slam",
            "iron_stomp" => "Iron Stomp", "shield_riposte" => "Shield Riposte",
            "knuckle_burst" => "Knuckle Flurry", "fleeting_step" => "Fleeting Step", "rift_palm" => "Rift Palm",
            "low_sweep" => "Low Sweep", "fist_path" => "Fist Path",
            "double_stab" => "Double Stab", "thrown_dagger" => "Thrown Dagger", "smoke_veil" => "Smoke Veil",
            "advantage_leap" => "Blindside Leap", "ambush" => "Ambush",
            "volley_burst" => "Quick Volley", "arrow_fan" => "Arrow Fan", "twin_bolts" => "Twin Bolts",
            "fall_back" => "Fall Back", "feather_downpour" => "Arrow Hail",
            "magic_darts" => "Arcane Darts", "mage_barrier" => "Mage Ward", "focus_spark" => "Focus Bolt",
            "arcane_orb" => "Arcane Orb", "mana_beam" => "Mana Beam",
            "soothing_touch" => "Soothing Touch", "dawn_spark" => "Dawn Spark", "protective_barrier" => "Protective Ward",
            "relief_circle" => "Circle of Mending", "swift_succour" => "Swift Succour",
            "umbral_bolt" => "Umbral Bolt", "dusk_mark" => "Dusk Curse", "vital_sip" => "Vital Drain",
            "penumbra_pool" => "Pool of Gloom", "blood_price" => "Blood Price", _ => r.Id,
        }
        : r.Id switch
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
    public static string Of(PassiveId p) => (Loc.IsEnglish ? CombatPassiveNamesEn : CombatPassiveNames)[(int)p];

    enum PassiveMeasure { Percent, Seconds, Metres, Flat }

    readonly struct PassiveSpec
    {
        public readonly PassiveMeasure Measure;
        public readonly string Format;
        public readonly string Sign;
        public readonly string Suffix;

        public PassiveSpec(PassiveMeasure measure, string format, string sign, string suffix)
        {
            Measure = measure;
            Format = format;
            Sign = sign;
            Suffix = suffix;
        }

        public float Scale => Measure == PassiveMeasure.Percent ? 100f : 1f;
        public string FormatValue(float rawValue) => Sign + (rawValue * Scale).ToString(Format) + Suffix;
        public string FormatDelta(float rawDelta, bool perPoint)
        {
            string fmt = perPoint && Format == "0" ? "0.#" : Format;
            string sign = Sign.Length > 0 ? Sign : "+";
            return sign + (rawDelta * Scale).ToString(fmt) + Suffix;
        }
    }

    static PassiveSpec SpecOf(PassiveId p) => p switch
    {
        PassiveId.BattleRhythm => new(PassiveMeasure.Seconds, "0.0", "", " s"),
        PassiveId.CommandVoice or PassiveId.LongDusk or PassiveId.LongBlessing => new(PassiveMeasure.Seconds, "0", "+", " s"),
        PassiveId.CleanHands => new(PassiveMeasure.Seconds, "0", "\u2212", " s"),
        PassiveId.DryBlow => new(PassiveMeasure.Seconds, "0.0", "+", " s"),
        PassiveId.BrawlerMomentum or PassiveId.SilentSteps => new(PassiveMeasure.Seconds, "0.#", "+", " s"),
        PassiveId.Reflexes => new(PassiveMeasure.Seconds, "0.#", "", " s"),
        PassiveId.Slip => new(PassiveMeasure.Seconds, "0.00", "+", " s"),
        PassiveId.Vanish => new(PassiveMeasure.Seconds, "0.##", "", " s"),

        PassiveId.Contagion => new(PassiveMeasure.Metres, "0", "", " m"),
        PassiveId.Weightless or PassiveId.LongLeap => new(PassiveMeasure.Metres, "0.#", "+", " m"),

        PassiveId.LatentKi => new(PassiveMeasure.Flat, "0", "", " de ki"),
        PassiveId.Forearms or PassiveId.Counterstep => new(PassiveMeasure.Flat, "0", "+", " ki"),
        PassiveId.ArcaneEconomy => new(PassiveMeasure.Flat, "0", "+", " maná"),

        PassiveId.TannedHide or PassiveId.BulwarkArm or PassiveId.IronHabit or PassiveId.LooseHand
            or PassiveId.ShortVolley or PassiveId.AgileTongue or PassiveId.CrimsonDebt or PassiveId.BriefWord
            or PassiveId.SteadyHands or PassiveId.SereneSpring or PassiveId.SecondStep or PassiveId.ColdBlood
            or PassiveId.BackToBack or PassiveId.PackMule => new(PassiveMeasure.Percent, "0", "\u2212", " %"),

        PassiveId.SecondWind or PassiveId.QuickHand or PassiveId.ColdMind
            or PassiveId.Overcharge or PassiveId.ExtraProjectile or PassiveId.OpenChannel => new(PassiveMeasure.Percent, "0", "", " %"),

        _ => new(PassiveMeasure.Percent, "0", "+", " %"),
    };

    static readonly PassiveSpec IronHabitMoveSpec = new(PassiveMeasure.Percent, "0.#", "+", " %");
    static readonly PassiveSpec AgileTongueChargeSpec = new(PassiveMeasure.Percent, "0", "+", " %");
    static readonly PassiveSpec SecondWindHealSpec = new(PassiveMeasure.Percent, "0", "", " %");

    // Short figure (value + unit as written by Describe) at the given 1-based rank; both figures for Values2 passives.
    public static string PassiveFigure(PassiveId p, int rank)
    {
        var d = PassiveCatalog.Of(p);
        int i = System.Math.Clamp(rank, 1, d.Values.Length) - 1;
        var spec = SpecOf(p);
        string primary = spec.FormatValue(d.Values[i]);
        if (p == PassiveId.SecondWind && d.Values2 != null && i < d.Values2.Length)
            return $"{primary} / {SecondWindHealSpec.FormatValue(d.Values2[i])}";
        if (p == PassiveId.IronHabit)
            return $"{IronHabitMoveSpec.FormatValue(d.Values[i] * PassiveTuning.IronHabitMoveShare)} / {primary}";
        if (p == PassiveId.AgileTongue)
            return $"{primary} / {AgileTongueChargeSpec.FormatValue(d.Values[i])}";
        return primary;
    }

    // Gain from currentRank (0..Max-1) to nextRank in the same unit as PassiveFigure, optionally divided by point cost.
    public static string PassiveGainFigure(PassiveId p, int currentRank, int divisor = 1)
    {
        var d = PassiveCatalog.Of(p);
        int nextIndex = System.Math.Clamp(currentRank, 0, d.Values.Length - 1);
        float prev1 = currentRank > 0 ? d.Values[currentRank - 1] : 0f;
        float delta1 = (d.Values[nextIndex] - prev1) / System.Math.Max(1, divisor);
        bool perPoint = divisor > 1;
        var spec = SpecOf(p);

        if (p == PassiveId.SecondWind && d.Values2 != null && nextIndex < d.Values2.Length)
        {
            float prev2 = currentRank > 0 ? d.Values2[currentRank - 1] : 0f;
            float delta2 = (d.Values2[nextIndex] - prev2) / System.Math.Max(1, divisor);
            string part1 = spec.FormatDelta(delta1, perPoint);
            string part2 = SecondWindHealSpec.FormatDelta(delta2, perPoint);
            return currentRank > 0 && System.Math.Abs(delta1) < 0.0001f ? part2
                : currentRank > 0 && System.Math.Abs(delta2) < 0.0001f ? part1
                : $"{part1} / {part2}";
        }
        if (p == PassiveId.IronHabit)
            return $"{IronHabitMoveSpec.FormatDelta(delta1 * PassiveTuning.IronHabitMoveShare, perPoint)} / {spec.FormatDelta(delta1, perPoint)}";
        if (p == PassiveId.AgileTongue)
            return $"{spec.FormatDelta(delta1, perPoint)} / {AgileTongueChargeSpec.FormatDelta(delta1, perPoint)}";
        return spec.FormatDelta(delta1, perPoint);
    }

    // One line with the value at the current rank (rank 1's when none is bought yet).
    public static string Describe(PassiveId p, int rank)
    {
        if (Loc.IsEnglish) return DescribeEn(p, rank);
        var d = PassiveCatalog.Of(p);
        int i = System.Math.Max(rank, 1) - 1;
        float raw = d.Values[i];
        string f = SpecOf(p).FormatValue(raw);
        return p switch
        {
            PassiveId.AnvilArm => $"{f} daño de pesados cargados y habilidades pesadas",
            PassiveId.FeralChain => $"{f} al siguiente pesado por cada pesado seguido sin esquivar (hasta {PassiveTuning.FeralChainMaxStacks})",
            PassiveId.BattleRhythm => $"cada golpe básico que acierta quita {f} a las esperas",
            PassiveId.TannedHide => $"{f} daño recibido mientras atacas",
            PassiveId.SecondWind => $"con vida ≤ {f}: cura {SecondWindHealSpec.FormatValue(d.Values2[i])} y +{PassiveTuning.SecondWindVigor:0} vigor (cada {PassiveTuning.SecondWindCooldown:0} s)",
            PassiveId.Momentum => $"{f} velocidad corriendo hacia la espalda de un enemigo a {PassiveTuning.MomentumRange:0} m",
            PassiveId.Steadfast => $"cargando un pesado, los golpes ligeros no te interrumpen pero hacen {f} daño",
            PassiveId.GuardBreaker => $"{f} resistencia que le cuesta a un enemigo bloquear tus pesados",
            PassiveId.BulwarkArm => $"{f} resistencia por golpe bloqueado",
            PassiveId.DeepShield => $"el bloqueo absorbe {f} más de daño (tope {CombatTuning.MaxBlockReduction * 100:0} %)",
            PassiveId.Immovable => $"{f} aplomo contra empujes y derribos",
            PassiveId.IronHabit => $"con equipo pesado: {IronHabitMoveSpec.FormatValue(raw * PassiveTuning.IronHabitMoveShare)} velocidad de movimiento y distancia del esquive, y {f} de lo que el peso alarga el esquive",
            PassiveId.CommandVoice => $"las provocaciones y Guardia duran {f}",
            PassiveId.ShieldEdge => $"tras bloquear un golpe, tu siguiente ataque o habilidad en {PassiveTuning.ShieldEdgeWindow:0} s hace {f} daño",
            PassiveId.LivingBulwark => $"con escudo o armadura pesada: {f} de vida máxima",
            PassiveId.DryBlow => $"tus aturdimientos duran {f}",
            PassiveId.DeepBreath => $"{f} ki ganado de cualquier fuente",
            PassiveId.LatentKi => $"empiezas cada combate con {f} en vez de 0",
            PassiveId.Forearms => $"parry exitoso: {f} extra",
            PassiveId.StoneKnuckles => $"{f} daño de golpes básicos",
            PassiveId.ChargedFist => $"{f} daño de habilidades mientras tengas {PassiveTuning.ChargedFistKiThreshold:0} o más de ki",
            PassiveId.BrawlerMomentum => $"los bonos que suben la velocidad de ataque duran {f}",
            PassiveId.Slip => $"la invulnerabilidad del esquive dura {f}",
            PassiveId.Counterstep => $"esquivar un ataque en sus últimos {PassiveTuning.CounterstepWindow:0.0} s da {f}",
            PassiveId.SilentSteps => $"el sigilo dura {f}",
            PassiveId.Advantage => $"{f} daño en cualquier golpe por la espalda",
            PassiveId.ColdPulse => $"{f} daño crítico",
            PassiveId.VitalPoint => $"{f} prob. de crítico contra quien no te tiene de blanco (tope {StatTuning.CritCap * 100:0} %)",
            PassiveId.Reflexes => $"tras esquivar, Celeridad {f}",
            PassiveId.LooseHand => $"{f} enfriamiento de habilidades de desplazamiento y arrojadas",
            PassiveId.Vanish => $"matar te da sigilo {f} (cada {PassiveTuning.VanishCooldown:0} s)",
            PassiveId.Weightless => $"con armadura ligera o sin ella, la esquiva recorre {f}",
            PassiveId.RightDistance => $"{f} daño de flechas y virotes que aciertan a más de {PassiveTuning.RightDistanceFrom:0} m",
            PassiveId.QuickHand => $"sobretensar va {f} más rápido",
            PassiveId.LightQuiver => $"{f} velocidad de ataque con arco o ballesta",
            PassiveId.SureStep => $"{f} velocidad al moverte tensando el arco",
            PassiveId.AlertFoot => $"tras un paso rápido o un desplazamiento, la siguiente flecha en {PassiveTuning.AlertFootWindow:0} s hace {f} daño",
            PassiveId.SwiftFlight => $"{f} velocidad de flechas y virotes",
            PassiveId.ShortVolley => $"{f} enfriamiento de habilidades que sueltan varias flechas",
            PassiveId.LongLeap => $"{f} al paso rápido y a los desplazamientos de habilidad",
            PassiveId.Concentration => $"{f} daño tras {PassiveTuning.ConcentrationDelay:0} s sin recibir un golpe",
            PassiveId.AgileTongue => $"{f} casteo de habilidades y {AgileTongueChargeSpec.FormatValue(raw)} carga de hechizos",
            PassiveId.ArcaneEconomy => $"si una habilidad acierta {PassiveTuning.ArcaneEconomyMinHits} o más veces, {f} (una vez por uso)",
            PassiveId.LongWave => $"{f} alcance máximo de habilidades (el radio no cambia)",
            PassiveId.ColdMind => $"{f} de resistir un ataque que interrumpe el casteo",
            PassiveId.Overcharge => $"{f} prob. al usar una habilidad de sobrecargarla (+{(PassiveTuning.OverchargeDamage - 1) * 100:0} % daño)",
            PassiveId.ExtraProjectile => $"{f} prob. de lanzar un proyectil extra en habilidades de proyectil",
            PassiveId.OpenChannel => $"permite moverse al {f} de velocidad durante el casteo de maná",
            PassiveId.LingeringShadow => $"las habilidades de zona duran {f} más",
            PassiveId.ColdAsh => $"{f} daño contra objetivos con Maldición o Veneno",
            PassiveId.Thirst => $"la curación por drenaje es {f} mayor",
            PassiveId.FleshAsCoin => $"las habilidades que cuestan vida hacen {f} daño",
            PassiveId.CrimsonDebt => $"{f} costo de vida de las habilidades",
            PassiveId.DeepCurse => $"la Maldición recorta {f} más el daño y la curación recibida",
            PassiveId.LongDusk => $"la Maldición dura {f}",
            PassiveId.Contagion => $"al morir un enemigo maldito, la Maldición pasa al más cercano a {f} con su duración restante",
            PassiveId.WarmHands => $"{f} curación",
            PassiveId.BriefWord => $"{f} preparación de habilidades que curan",
            PassiveId.Triage => $"curar a un aliado con menos de {PassiveTuning.TriageThreshold * 100:0} % de vida cura {f} más",
            PassiveId.LongBlessing => $"Bendición dura {f}",
            PassiveId.CleanHands => $"{f} enfriamiento de habilidades que limpian",
            PassiveId.SteadyHands => $"{f} ralentización al preparar una habilidad",
            PassiveId.SereneSpring => $"{f} maná en habilidades que curan",
            PassiveId.SternLight => $"{f} daño de luz",
            PassiveId.SecondStep => $"{f} resistencia del paso rápido",
            PassiveId.Breather => $"{f} recuperación de resistencia tras {PassiveTuning.BreatherDelay:0} s sin atacar ni recibir",
            PassiveId.Opportunist => $"{f} daño a enemigos derribados o aturdidos",
            PassiveId.ColdBlood => $"{f} duración de estados negativos",
            PassiveId.BackToBack => $"{f} daño recibido con un aliado a {PassiveTuning.BackToBackRange:0} m",
            PassiveId.PackMule => $"{f} de lo que el peso frena al correr",
            PassiveId.Adrenaline => $"hasta {f} velocidad cuanto menos vida",
            PassiveId.FirstStrike => $"{f} daño del primer golpe a cada enemigo",
            _ => "",
        };
    }
    public static string Of(Stat s) => (Loc.IsEnglish ? StatNamesEn : StatNames)[(int)s];
    public static string Lesson(Species s) => (Loc.IsEnglish ? LessonsEn : Lessons)[(int)s];
    public static string Of(Element e) => e == Element.None
        ? Loc.T("sin elemento", "non-elemental")
        : (Loc.IsEnglish ? ElementNamesEn : ElementNames)[(int)e];
    static readonly string[] DamageElementNames = { "maná", "fuego", "hielo", "rayo", "naturaleza", "luz", "oscuridad" }; // Element order
    // The element as a kind of damage, for resistances: magic with no element is mana.
    public static string DamageOf(Element e) => (Loc.IsEnglish ? DamageElementNamesEn : DamageElementNames)[(int)e];

    static readonly string[] StageNames = { "la parcela", "los cimientos", "la estructura", "la cabaña", "la casa", "la mansión" }; // HomeStage order
    public static string Of(HomeStage s) => (Loc.IsEnglish ? StageNamesEn : StageNames)[(int)s];

    public static string HomeStageCost(HomeStage next, int woodNeed, int stoneNeed, int upgradeCost, int fee)
    {
        var parts = new System.Collections.Generic.List<string>();
        if (woodNeed > 0) parts.Add(Loc.IsEnglish ? $"{woodNeed} wood" : $"{woodNeed} de madera");
        if (stoneNeed > 0) parts.Add(Loc.IsEnglish ? $"{stoneNeed} stone" : $"{stoneNeed} de piedra");
        if (upgradeCost > 0) parts.Add(Currency.Format(upgradeCost));
        parts.Add(Loc.IsEnglish ? $"{Currency.Format(fee)} labour" : $"{Currency.Format(fee)} obreros");
        return $"{Of(next)} ({string.Join(" + ", parts)})";
    }

    public static string MissingMaterials(int lackWood, int lackStone)
    {
        if (Loc.IsEnglish)
        {
            if (lackWood > 0 && lackStone > 0) return $"{lackWood} wood and {lackStone} stone";
            if (lackWood > 0) return $"{lackWood} wood";
            if (lackStone > 0) return $"{lackStone} stone";
            return "";
        }
        if (lackWood > 0 && lackStone > 0) return $"{lackWood} de madera y {lackStone} de piedra";
        if (lackWood > 0) return $"{lackWood} de madera";
        if (lackStone > 0) return $"{lackStone} de piedra";
        return "";
    }

    static readonly string[] TradeNames = { "Botica", "Curtiduría", "Herrería", "Comida", "Sastrería" }; // Trade order
    public static string Of(Trade t) => (Loc.IsEnglish ? TradeNamesEn : TradeNames)[(int)t];

    static readonly string[] DistrictNames = { "barrio noble", "barrio medio", "barrio del borde" }; // District order
    public static string Of(District d) => (Loc.IsEnglish ? DistrictNamesEn : DistrictNames)[(int)d];

    static readonly string[] NpcStateNames =
    {
        "descansando en el salón", "yendo al mostrador", "esperando al grupo", "saliendo de misión",
        "de misión", "volviendo", "yendo a casa", "en casa", "acompañando al Jefe", "charlando",
        "paseando por el pueblo", "pidiendo una parcela", "en la plaza", "yendo al tablón",
    }; // AdventurerNpc.State order
    public static string Of(AdventurerNpc.State s) => (Loc.IsEnglish ? NpcStateNamesEn : NpcStateNames)[(int)s];

    public static string Gendered(Adventurer a, string male, string female) =>
        a != null && a.Gender == Gender.Female ? female : male;

    // e.g. "Arco · dos manos · perforación · alcance 32 m · velocidad 1 · Destreza", plus what only some types have
    // ("cargador de 8, recarga 1,6 s", "potencia ×1,6 · área 1,6 m", "no ataca · hechizos +30 % de su poder · recuperación +35 %").
    public static string Traits(Weapon w)
    {
        if (Loc.IsEnglish) return TraitsEn(w);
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
        if (Loc.IsEnglish) return WeaponNameEn(w);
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
    public static string Stance(string id) => Loc.IsEnglish
        ? StanceEn(id)
        : id switch
    {
        "Timida" => "Tímida",
        "Rodilla" => "Una rodilla arriba",
        _ => id,
    };

    // Resting faces (FaceMoods.Moods ids), in the character's gender.
    public static string FaceMood(string id, bool female) => Loc.IsEnglish
        ? FaceMoodEn(id)
        : id switch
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
    public static string FaceGesture(string id) => Loc.IsEnglish
        ? FaceGestureEn(id)
        : id switch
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

    // Detailed tooltip for one combat passive: current rank description, all 5 ranks with figure and point cost,
    // gain and per-point efficiency on the next rank, and remaining passive points (or "Al máximo").
    public static string PassiveTooltip(PassiveId id, int rank, int pointsLeft)
    {
        if (Loc.IsEnglish) return PassiveTooltipEn(id, rank, pointsLeft);
        var sb = new System.Text.StringBuilder();
        sb.Append(Of(id)).Append(" · rango ").Append(rank).Append(" de ").Append(PassiveTuning.Ranks);
        sb.Append('\n');
        if (rank <= 0) sb.Append("Sin aprender · ");
        sb.Append(Describe(id, rank));

        sb.Append("\n");
        for (int r = 1; r <= PassiveTuning.Ranks; r++)
        {
            int cost = PassiveTuning.RankCost[r - 1];
            string costText = cost == 1 ? "1 pto" : $"{cost} ptos";
            string line = $"Rango {r}: {PassiveFigure(id, r)} ({costText})";
            sb.Append('\n');
            if (r == rank)
                sb.Append("<color=#FFD76A>▸ ").Append(line).Append("</color>");
            else
                sb.Append("  ").Append(line);
        }

        sb.Append('\n');
        if (rank >= PassiveTuning.Ranks)
            sb.Append("Al máximo");
        else
        {
            int cost = PassiveTuning.RankCost[rank];
            string gain = PassiveGainFigure(id, rank);
            string costWord = cost == 1 ? "1 pto" : $"{cost} ptos";
            if (cost > 1)
                sb.Append("Próximo: ").Append(gain).Append(" (").Append(PassiveGainFigure(id, rank, cost)).Append(" por punto · ").Append(costWord).Append(')');
            else
                sb.Append("Próximo: ").Append(gain).Append(" (").Append(costWord).Append(')');
            sb.Append("\nPuntos disponibles: ").Append(pointsLeft);
        }
        return sb.ToString();
    }

    // Detailed Spanish tooltip for a skill using Core rules: name, blurb, applicable facts with today's weapon and stats,
    // always-on passives modifying this skill (before -> after), and the resistance/crit disclaimer.
    public static string SkillTooltip(SkillRecipe r, BossGear gear, StatBlock stats, PassiveCombat passives)
    {
        if (Loc.IsEnglish) return SkillTooltipEn(r, gear, stats, passives);
        if (r == null) return string.Empty;
        stats ??= StatBlock.Reference();
        var loadout = SkillRules.EffectiveLoadout(gear);
        float ammo = SkillRules.AmmoDamageFactor(loadout, gear);
        var basic = CombatRules.Light(loadout, 0);
        var element = r.Pure ? Element.None : r.Element != Element.None ? r.Element : basic.Element;
        float rangeFactor = passives?.SkillRangeFactor ?? 1f;

        var lines = new System.Collections.Generic.List<string> { Skill(r) };
        string blurb = SkillBlurb(r);
        if (!string.IsNullOrWhiteSpace(blurb)) lines.Add(blurb);

        if (r.Has(SkillEffectKind.Damage))
        {
            float dmgPct = r.Sum(SkillEffectKind.Damage);
            float hit = SkillRules.ExpectedHit(loadout, r, stats, passives, ammo);
            int extraPulses = SkillRules.ZoneExtraHits(r, passives?.ZoneDurationFactor(r) ?? 1f);
            int totalHits = System.Math.Max(1, r.Hits + extraPulses) * System.Math.Max(1, r.Arrows);
            string elemNote = element != Element.None ? $" ({DamageOf(element)})" : r.Pure ? " (sin elemento)" : "";
            string dmgLine = totalHits > 1
                ? $"Daño: {dmgPct:0.#} % del básico por golpe · {hit:0.#} × {totalHits} = {hit * totalHits:0.#}{elemNote}"
                : $"Daño: {dmgPct:0.#} % del básico · {hit:0.#}{elemNote}";
            if (r.Has(SkillEffectKind.BackBonus))
                dmgLine += $" · +{r.Sum(SkillEffectKind.BackBonus):0.#} % por la espalda";
            lines.Add(dmgLine);
            if (r.Has(SkillEffectKind.Drain))
                lines.Add($"Robo de vida: {r.Sum(SkillEffectKind.Drain) * (passives?.DrainHealFactor ?? 1f):0.#} % del daño");
        }

        if (r.Has(SkillEffectKind.Heal))
        {
            float healPct = r.Sum(SkillEffectKind.Heal);
            float heal = SkillRules.ExpectedHeal(loadout, r, stats, passives, ammo);
            int extraPulses = SkillRules.ZoneExtraHits(r, passives?.ZoneDurationFactor(r) ?? 1f);
            int totalHeals = System.Math.Max(1, r.Hits + extraPulses);
            lines.Add(totalHeals > 1
                ? $"Curación: {healPct:0.#} % por pulso · {heal:0.#} × {totalHeals} = {heal * totalHeals:0.#} vida"
                : $"Curación: {healPct:0.#} % · {heal:0.#} vida");
        }

        if (SkillRules.Shields(r))
        {
            float maxMana = StatRules.MaxMana(stats);
            float healPower = SkillRules.AlwaysOnHeal(SkillRules.BasePower(loadout, ammo), stats, passives);
            float pts = SkillRules.BarrierPoints(r, maxMana, healPower);
            string pct = r.Has(SkillEffectKind.ManaBarrier)
                ? $"{r.Sum(SkillEffectKind.ManaBarrier):0.#} % del maná máx."
                : $"{r.Sum(SkillEffectKind.Barrier):0.#} % del poder curativo";
            lines.Add($"Barrera: {pct} · {pts:0.#} pts ({r.Duration:0.#} s)");
        }

        if (r.Has(SkillEffectKind.Stun))
            lines.Add($"Aturde: {r.Sum(SkillEffectKind.Stun) + (passives?.StunBonus ?? 0f):0.##} s");
        if (r.Has(SkillEffectKind.Slow))
            lines.Add($"Ralentiza: {r.Sum(SkillEffectKind.Slow):0.##} s");

        foreach (var e in r.Effects)
        {
            if (e.Kind == SkillEffectKind.Inflict)
                lines.Add($"Estado: {Of(e.Status)} ({StatusSeconds(e.Status, passives):0.##} s)");
            else if (e.Kind == SkillEffectKind.InflictElement)
            {
                if (SkillRules.StatusOf(element) is Status es)
                    lines.Add($"Estado: {Of(es)} ({StatusSeconds(es, passives):0.##} s)");
                else
                    lines.Add("Estado: según el elemento del arma");
            }
            else if (e.Kind == SkillEffectKind.Grant)
                lines.Add($"Otorga: {Of(e.Buff)} ({EffectiveBuffSeconds(e, passives):0.#} s)");
        }

        if (r.Has(SkillEffectKind.Stealth))
            lines.Add($"Sigilo: {r.Sum(SkillEffectKind.Stealth) + (passives?.StealthBonus ?? 0f):0.#} s");
        if (r.Has(SkillEffectKind.Provoke))
        {
            float baseProv = r.Sum(SkillEffectKind.Provoke) > 0f ? r.Sum(SkillEffectKind.Provoke) : SkillTuning.ProvokeSeconds;
            lines.Add($"Provoca: {baseProv + (passives?.CommandSeconds ?? 0f):0.#} s");
        }
        if (r.Has(SkillEffectKind.Silence)) lines.Add("Interrumpe y silencia");
        if (r.Has(SkillEffectKind.Cleanse)) lines.Add("Limpia un estado negativo");
        if (r.Has(SkillEffectKind.GainKi)) lines.Add($"Genera: +{r.Sum(SkillEffectKind.GainKi):0} ki");
        if (r.Has(SkillEffectKind.Riposte)) lines.Add($"Contragolpe: {r.Sum(SkillEffectKind.Riposte):0.##} s");

        if (r.Has(SkillEffectKind.Push))
            lines.Add($"Empuje: potencia {r.Sum(SkillEffectKind.Push):0.#}");
        if (r.Has(SkillEffectKind.ForcedPush))
            lines.Add($"Empuja: {r.Sum(SkillEffectKind.ForcedPush):0.#} m");
        if (r.Has(SkillEffectKind.SelfDash))
        {
            float rawDash = r.Sum(SkillEffectKind.SelfDash);
            float effDash = System.Math.Abs(rawDash) + (passives?.DodgeReachBonus ?? 0f);
            lines.Add($"Desplazamiento: {effDash:0.#} m {(rawDash < 0f ? "hacia atrás" : "hacia adelante")}");
        }

        string reachLine = FormatSkillReach(r, basic.Reach, rangeFactor);
        if (reachLine != null) lines.Add(reachLine);
        if (SkillRules.IsZone(r))
            lines.Add($"Duración de zona: {SkillRules.ZoneDuration(r, passives?.ZoneDurationFactor(r) ?? 1f):0.#} s");

        string resName = r.Resource == SkillResource.Mana ? "maná" : r.Resource == SkillResource.Ki ? "ki" : "vigor";
        if (r.Cost > 0f)
        {
            float costFactor = CombatRules.SkillCostFactor(loadout, r, passives?.SkillCostFactor(r) ?? 1f);
            lines.Add($"Costo: {r.Cost * costFactor:0.#} de {resName}");
        }
        else if (r.LifeShare <= 0f)
        {
            lines.Add("Costo: gratis");
        }

        if (r.LifeShare > 0f)
        {
            float effShare = r.LifeShare * (passives?.SkillLifeCostFactor(r) ?? 1f);
            bool shieldOrHeavy = loadout.HasShield || loadout.WeightClass == WeightClass.Heavy;
            float maxHp = StatRules.MaxHealth(stats) * (passives?.MaxHealthFactor(shieldOrHeavy) ?? 1f);
            lines.Add($"Costo de vida: {effShare * 100f:0.#} % ({maxHp * effShare:0.#} vida)");
        }

        if (r.Cooldown > 0f)
        {
            float effCd = System.Math.Max(0f, r.Cooldown * (passives?.SkillCooldownFactor(r) ?? 1f) - (passives?.SkillCooldownReduction(r) ?? 0f));
            lines.Add($"Espera: {effCd:0.##} s");
        }

        if (r.Prep > 0f)
        {
            float passivePrep = passives?.SkillPrepFactorFor(r) ?? 1f;
            float effPrep = r.Prep * CombatRules.SkillPrepFactor(loadout, r, passivePrep);
            lines.Add($"Casteo: {effPrep:0.##} s");
        }

        if (passives != null)
        {
            var passiveLines = CollectSkillPassiveChanges(r, loadout, element, passives);
            if (passiveLines.Count > 0)
            {
                lines.Add("");
                lines.Add("Con tus pasivas:");
                lines.AddRange(passiveLines);
            }
        }

        if (r.Has(SkillEffectKind.Damage) || r.Has(SkillEffectKind.Heal))
            lines.Add("Sin contar resistencia ni críticos");

        return string.Join("\n", lines);
    }

    static string FormatSkillReach(SkillRecipe r, float weaponReach, float rangeFactor) => r.Shape switch
    {
        SkillShape.Melee => r.Has(SkillEffectKind.BlinkBehind)
            ? $"Alcance: {r.Sum(SkillEffectKind.BlinkBehind) * rangeFactor:0.#} m (salto detrás)"
            : $"Alcance: {weaponReach:0.#} m (arma)",
        SkillShape.Cone => $"Alcance: {(r.Range > 0f ? r.Range * rangeFactor : weaponReach):0.#} m · cono {r.Angle:0}°",
        SkillShape.Area => $"Radio: {(r.Range > 0f ? r.Range * rangeFactor : weaponReach):0.#} m",
        SkillShape.Ground => $"Alcance: {r.Range * rangeFactor:0.#} m · radio {r.Radius:0.#} m",
        SkillShape.Line => $"Alcance: {r.Range * rangeFactor:0.#} m · ancho {r.Radius * 2f:0.#} m",
        SkillShape.Shot => r.Angle > 0f ? $"Alcance: {r.Range * rangeFactor:0.#} m · abanico {r.Angle:0}°" : $"Alcance: {r.Range * rangeFactor:0.#} m",
        SkillShape.Ally => r.Radius > 0f ? $"Alcance: {r.Range * rangeFactor:0.#} m · radio {r.Radius:0.#} m" : $"Alcance: {r.Range * rangeFactor:0.#} m",
        _ => r.Range > 0f ? $"Alcance: {r.Range * rangeFactor:0.#} m" : null,
    };

    static float StatusSeconds(Status s, PassiveCombat p) => s switch
    {
        Status.Burn => CombatTuning.BurnTime,
        Status.Poison => CombatTuning.PoisonTime,
        Status.Bleed => CombatTuning.BleedTime,
        Status.Chill => CombatTuning.ChillTime,
        Status.Shock => CombatTuning.ShockTime,
        Status.Curse => CombatTuning.CurseTime + (p?.CurseDurationBonus ?? 0f),
        _ => 0f,
    };

    static float EffectiveBuffSeconds(SkillEffect e, PassiveCombat p)
    {
        float baseSec = e.Value > 0f ? e.Value : BuffSet.DefaultDuration(e.Buff);
        if (p == null) return baseSec;
        return baseSec
            + (e.Buff == Buff.Guard ? p.CommandSeconds : 0f)
            + (e.Buff == Buff.Bless ? p.BlessBonus : 0f)
            + p.AttackSpeedBuffBonus(e.Buff);
    }

    static bool HasStatus(SkillRecipe r, Status s, Element element)
    {
        foreach (var e in r.Effects)
        {
            if (e.Kind == SkillEffectKind.Inflict && e.Status == s) return true;
            if (e.Kind == SkillEffectKind.InflictElement && SkillRules.StatusOf(element) == s) return true;
        }
        return false;
    }

    static bool TryGetGrantDuration(SkillRecipe r, Buff b, out float baseSec)
    {
        foreach (var e in r.Effects)
        {
            if (e.Kind == SkillEffectKind.Grant && e.Buff == b)
            {
                baseSec = e.Value > 0f ? e.Value : BuffSet.DefaultDuration(b);
                return true;
            }
        }
        baseSec = 0f;
        return false;
    }

    // Collects before -> after lines only for always-on passives currently altering this recipe (never fight-moment conditionals).
    static System.Collections.Generic.List<string> CollectSkillPassiveChanges(SkillRecipe r, Loadout loadout, Element element, PassiveCombat p)
    {
        var list = new System.Collections.Generic.List<string>();
        var b = p.Build;

        if (r.Has(SkillEffectKind.Damage) && SkillRules.IsHeavy(r) && p.HeavySkillFactor > 1f)
            list.Add($"· {Of(PassiveId.AnvilArm)}: factor de daño ×1 → ×{p.HeavySkillFactor:0.##}");
        if (r.Has(SkillEffectKind.Damage) && SkillRules.CostsLife(r) && p.LifeCostSkillDamageFactor(r) > 1f)
            list.Add($"· {Of(PassiveId.FleshAsCoin)}: factor de daño ×1 → ×{p.LifeCostSkillDamageFactor(r):0.##}");
        if (r.Has(SkillEffectKind.Damage) && element == Element.Light && p.ElementDamageFactor(Element.Light) > 1f)
            list.Add($"· {Of(PassiveId.SternLight)}: daño luz ×1 → ×{p.ElementDamageFactor(Element.Light):0.##}");

        if (r.Cooldown > 0f)
        {
            if (b.Value(PassiveId.LooseHand) > 0f && (SkillRules.IsDisplacement(r) || r.Thrown))
                list.Add($"· {Of(PassiveId.LooseHand)}: espera {r.Cooldown:0.##} s → {r.Cooldown * (1f - b.Value(PassiveId.LooseHand)):0.##} s");
            if (b.Value(PassiveId.ShortVolley) > 0f && !SkillRules.IsMagic(r) && r.Shape is SkillShape.Shot or SkillShape.Ground && (r.Arrows > 1 || r.Hits > 1))
                list.Add($"· {Of(PassiveId.ShortVolley)}: espera {r.Cooldown:0.##} s → {r.Cooldown * (1f - b.Value(PassiveId.ShortVolley)):0.##} s");
            if (SkillRules.Cleanses(r) && p.SkillCooldownReduction(r) > 0f)
            {
                float before = r.Cooldown * p.SkillCooldownFactor(r);
                float after = System.Math.Max(0f, before - p.SkillCooldownReduction(r));
                list.Add($"· {Of(PassiveId.CleanHands)}: espera {before:0.##} s → {after:0.##} s");
            }
        }

        if (r.Prep > 0f)
        {
            float basePrep = r.Prep * CombatRules.SkillPrepFactor(loadout, r, 1f);
            if (b.Value(PassiveId.AgileTongue) > 0f)
                list.Add($"· {Of(PassiveId.AgileTongue)}: casteo {basePrep:0.##} s → {basePrep * p.SkillPrepFactor:0.##} s");
            if (SkillRules.Heals(r) && b.Value(PassiveId.BriefWord) > 0f)
            {
                float beforeWord = basePrep * p.SkillPrepFactor;
                list.Add($"· {Of(PassiveId.BriefWord)}: casteo {beforeWord:0.##} s → {beforeWord * (1f - b.Value(PassiveId.BriefWord)):0.##} s");
            }
            if (SkillRules.IsMagic(r) && p.OpenChannelFactor > 0f)
                list.Add($"· {Of(PassiveId.OpenChannel)}: movimiento al castear 0 % → {p.OpenChannelFactor * 100f:0} %");
            if (b.Value(PassiveId.SteadyHands) > 0f)
                list.Add($"· {Of(PassiveId.SteadyHands)}: ralentización al preparar 100 % → {(1f - b.Value(PassiveId.SteadyHands)) * 100f:0} %");
            if (b.Value(PassiveId.ColdMind) > 0f)
                list.Add($"· {Of(PassiveId.ColdMind)}: resistir interrupción 0 % → {b.Value(PassiveId.ColdMind) * 100f:0} %");
        }

        if (r.Cost > 0f && SkillRules.Heals(r) && SkillRules.IsMagic(r) && p.SkillCostFactor(r) < 1f)
        {
            float before = r.Cost * CombatRules.SkillCostFactor(loadout, r, 1f);
            float after = r.Cost * CombatRules.SkillCostFactor(loadout, r, p.SkillCostFactor(r));
            list.Add($"· {Of(PassiveId.SereneSpring)}: costo {before:0.#} → {after:0.#} maná");
        }

        if (r.LifeShare > 0f && p.SkillLifeCostFactor(r) < 1f)
            list.Add($"· {Of(PassiveId.CrimsonDebt)}: costo de vida {r.LifeShare * 100f:0.#} % → {r.LifeShare * p.SkillLifeCostFactor(r) * 100f:0.#} %");

        if (r.Range > 0f && r.Shape != SkillShape.Self && p.SkillRangeFactor > 1f)
            list.Add($"· {Of(PassiveId.LongWave)}: alcance {r.Range:0.#} m → {r.Range * p.SkillRangeFactor:0.#} m");

        if (SkillRules.IsZone(r) && p.ZoneDurationFactor(r) > 1f)
        {
            float beforeDur = SkillRules.ZoneDuration(r, 1f);
            float afterDur = SkillRules.ZoneDuration(r, p.ZoneDurationFactor(r));
            int extraHits = SkillRules.ZoneExtraHits(r, p.ZoneDurationFactor(r));
            string extra = extraHits > 0 ? $" (+{extraHits} pulsos)" : "";
            list.Add($"· {Of(PassiveId.LingeringShadow)}: zona {beforeDur:0.#} s → {afterDur:0.#} s{extra}");
        }

        if ((SkillRules.Heals(r) || r.Has(SkillEffectKind.Barrier)) && p.HealFactor > 1f)
            list.Add($"· {Of(PassiveId.WarmHands)}: curación ×1 → ×{p.HealFactor:0.##}");
        if (r.Has(SkillEffectKind.Drain) && p.DrainHealFactor > 1f)
            list.Add($"· {Of(PassiveId.Thirst)}: robo de vida {r.Sum(SkillEffectKind.Drain):0.#} % → {r.Sum(SkillEffectKind.Drain) * p.DrainHealFactor:0.#} %");
        if (r.Has(SkillEffectKind.Stun) && p.StunBonus > 0f)
            list.Add($"· {Of(PassiveId.DryBlow)}: aturdimiento {r.Sum(SkillEffectKind.Stun):0.##} s → {r.Sum(SkillEffectKind.Stun) + p.StunBonus:0.##} s");
        if (r.Has(SkillEffectKind.Stealth) && p.StealthBonus > 0f)
            list.Add($"· {Of(PassiveId.SilentSteps)}: sigilo {r.Sum(SkillEffectKind.Stealth):0.#} s → {r.Sum(SkillEffectKind.Stealth) + p.StealthBonus:0.#} s");

        if (p.CommandSeconds > 0f)
        {
            if (r.Has(SkillEffectKind.Provoke))
            {
                float bProv = r.Sum(SkillEffectKind.Provoke) > 0f ? r.Sum(SkillEffectKind.Provoke) : SkillTuning.ProvokeSeconds;
                list.Add($"· {Of(PassiveId.CommandVoice)}: provocación {bProv:0.#} s → {bProv + p.CommandSeconds:0.#} s");
            }
            else if (TryGetGrantDuration(r, Buff.Guard, out float gSec))
                list.Add($"· {Of(PassiveId.CommandVoice)}: Guardia {gSec:0.#} s → {gSec + p.CommandSeconds:0.#} s");
        }
        if (p.BlessBonus > 0f && TryGetGrantDuration(r, Buff.Bless, out float blSec))
            list.Add($"· {Of(PassiveId.LongBlessing)}: Bendición {blSec:0.#} s → {blSec + p.BlessBonus:0.#} s");
        if (b.Value(PassiveId.BrawlerMomentum) > 0f)
        {
            if (TryGetGrantDuration(r, Buff.Haste, out float hSec))
                list.Add($"· {Of(PassiveId.BrawlerMomentum)}: {Of(Buff.Haste)} {hSec:0.#} s → {hSec + p.AttackSpeedBuffBonus(Buff.Haste):0.#} s");
            if (TryGetGrantDuration(r, Buff.Flurry, out float fSec))
                list.Add($"· {Of(PassiveId.BrawlerMomentum)}: {Of(Buff.Flurry)} {fSec:0.#} s → {fSec + p.AttackSpeedBuffBonus(Buff.Flurry):0.#} s");
        }

        if (r.Has(SkillEffectKind.SelfDash) && p.DodgeReachBonus > 0f)
        {
            float d = System.Math.Abs(r.Sum(SkillEffectKind.SelfDash));
            list.Add($"· {Of(PassiveId.LongLeap)}: desplazamiento {d:0.#} m → {d + p.DodgeReachBonus:0.#} m");
        }
        if (HasStatus(r, Status.Curse, element))
        {
            if (p.CurseDurationBonus > 0f)
                list.Add($"· {Of(PassiveId.LongDusk)}: Maldición {CombatTuning.CurseTime:0.#} s → {CombatTuning.CurseTime + p.CurseDurationBonus:0.#} s");
            if (p.CurseStrengthBonus > 0f)
                list.Add($"· {Of(PassiveId.DeepCurse)}: recorte de Maldición {(1f - CombatTuning.CurseDamageFactor) * 100f:0} % → {(1f - CombatTuning.CurseDamageFactor + p.CurseStrengthBonus) * 100f:0} %");
        }
        return list;
    }

    static readonly System.Text.RegularExpressions.Regex TemplatePlaceholderRegex =
        new System.Text.RegularExpressions.Regex(@"\{([^}]*)\}", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Returns a plain Spanish display name for an errand template id, expanding title placeholders.
    /// </summary>
    public static string TemplateName(string id) => TemplateName(id, null);

    /// <summary>
    /// Returns a plain Spanish display name for an errand template id using the supplied errand library.
    /// </summary>
    public static string TemplateName(string id, ErrandLibrary library)
    {
        if (string.IsNullOrWhiteSpace(id)) return "Encargo";
        var lib = library ?? ArenaBootstrap.GetErrandLibrary();
        var template = lib?.FindTemplate(id);
        string raw = template != null && template.Titles != null && template.Titles.Count > 0
            ? template.Titles[0]
            : null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            string clean = id.Replace('_', ' ').Trim();
            return clean.Length > 0 ? char.ToUpper(clean[0]) + clean.Substring(1) : "Encargo";
        }

        string replaced = TemplatePlaceholderRegex.Replace(raw, match =>
        {
            string key = match.Groups[1].Value;
            if (key.Length > 0 && key[0] == '@')
            {
                string tag = key.Substring(1);
                if (string.Equals(tag, "zone", System.StringComparison.OrdinalIgnoreCase))
                    return "la comarca";
                var place = lib.FindPlace(tag);
                if (place == null || string.IsNullOrWhiteSpace(place.Name))
                    return "el lugar";
                string pName = place.Name
                    .Replace(" de {root}", "")
                    .Replace(" del {root}", "")
                    .Replace("{root}", "la comarca")
                    .Trim();
                return pName.Length > 0 ? pName : "la comarca";
            }
            var obj = lib.FindObject(key);
            if (obj == null) return key.Replace('_', ' ');
            return !string.IsNullOrWhiteSpace(obj.Many) ? obj.Many : (!string.IsNullOrWhiteSpace(obj.One) ? obj.One : key);
        });

        while (replaced.Contains("  ")) replaced = replaced.Replace("  ", " ");
        replaced = replaced.Trim();
        return replaced.Length > 0 ? char.ToUpper(replaced[0]) + replaced.Substring(1) : id;
    }

    // Why an adventurer took a contract, for the Boss's note and the chat; null: nothing worth telling.
    public static string Why(MissionReason why) => Loc.IsEnglish ? WhyEnglish(why) : WhySpanish(why);

    public static string WhySpanish(MissionReason why) => why?.Kind switch
    {
        ChoiceReason.Trait => $"por carácter ({why.Trait.Name})",
        ChoiceReason.Pay => $"paga bien, {Currency.Format(why.Copper)} para cada uno",
        ChoiceReason.Poor => $"le quedan {Currency.Format(why.Copper)}",
        ChoiceReason.Safe => "le parece la más segura",
        ChoiceReason.Expiring => "vence hoy y nadie la tomó",
        ChoiceReason.Dungeon => "tiene ganas de mazmorra",
        ChoiceReason.Night => "le gusta salir de noche",
        ChoiceReason.Duty => "hay que cerrarla antes del amanecer",
        ChoiceReason.WonThere => SpanishText.Polish($"ya le fue bien en {why.Place}"),
        ChoiceReason.Revenge => SpanishText.Polish($"quiere revancha en {why.Place}"),
        ChoiceReason.Avoids => SpanishText.Polish($"no quiere volver a {why.Place}").Replace(" a el ", " al "),
        ChoiceReason.Hearsay => SpanishText.Polish($"le hablaron mal de {why.Place}").Replace(" de el ", " del "),
        ChoiceReason.Doubt => "dudó entre varias",
        ChoiceReason.Materials => "junta materiales para su casa",
        ChoiceReason.Wheat => "le falta trigo para el pan",
        ChoiceReason.Goal => why.Goal switch
        {
            GoalKind.Home => "ahorra para su casa",
            GoalKind.Weapon => "busca un arma mejor",
            GoalKind.Ascend => "se prepara para ascender",
            GoalKind.Revenge => SpanishText.Polish($"quiere revancha en {why.Slots()["M"]}"),
            _ => $"quiere cuidar a {why.Slots()["B"]}",
        },
        ChoiceReason.Mood => why.Mood == Mood.Scared ? "todavía tiene miedo" : why.Mood == Mood.Angry ? "sigue con el enojo" : "va con el orgullo en alto",
        _ => null,
    };

    static string WhyEnglish(MissionReason why) => why?.Kind switch
    {
        ChoiceReason.Trait => $"in character ({why.Trait.Name})",
        ChoiceReason.Pay => $"good pay, {Currency.Format(why.Copper)} each",
        ChoiceReason.Poor => $"only {Currency.Format(why.Copper)} left",
        ChoiceReason.Safe => "it looks the safest",
        ChoiceReason.Expiring => "it is due today and nobody took it",
        ChoiceReason.Dungeon => "in the mood for a dungeon",
        ChoiceReason.Night => "likes going out at night",
        ChoiceReason.Duty => "it has to be closed before dawn",
        ChoiceReason.WonThere => $"did well before at {why.Place}",
        ChoiceReason.Revenge => $"wants revenge at {why.Place}",
        ChoiceReason.Avoids => $"will not go back to {why.Place}",
        ChoiceReason.Hearsay => $"heard bad things about {why.Place}",
        ChoiceReason.Doubt => "could not decide between several",
        ChoiceReason.Materials => "gathering materials for a house",
        ChoiceReason.Wheat => "short of wheat for bread",
        ChoiceReason.Goal => why.Goal switch
        {
            GoalKind.Home => "saving up for a home",
            GoalKind.Weapon => "after a better weapon",
            GoalKind.Ascend => "getting ready to ascend",
            GoalKind.Revenge => $"wants revenge at {why.Slots()["M"]}",
            _ => $"looking after {why.Slots()["B"]}",
        },
        ChoiceReason.Mood => why.Mood == Mood.Scared ? "still frightened" : why.Mood == Mood.Angry ? "still angry" : "riding high",
        _ => null,
    };

    // The card's goal row; saving for a home has its own, with the figures (GuildBootstrap.Goal).
    public static string GoalText(Guild guild, Adventurer a)
    {
        var slots = guild.DriveSlots(a);
        switch (a.Drive.Goal)
        {
            case GoalKind.Weapon: return Loc.T("conseguir un arma mejor", "get a better weapon");
            case GoalKind.Ascend: return Loc.IsEnglish ? $"rise to rank {a.Rank + 1}" : $"ascender a rango {a.Rank + 1}";
            case GoalKind.Rookie: return Loc.IsEnglish ? $"look after {slots["B"]}" : $"cuidar a {slots["B"]}";
            case GoalKind.Revenge:
                string wait = guild.ReadyForRevenge(a) ? "" : Loc.T(" (le falta una poción)", " (needs a potion)");
                return Loc.IsEnglish ? $"revenge at {a.Drive.About}{wait}" : $"revancha en {a.Drive.About}{wait}";
            default: return Loc.T("ninguna por ahora", "none for now");
        }
    }

    public static string GoalEnd(Guild guild, DriveEvent e)
    {
        string rookie = e.Goal == GoalKind.Rookie ? guild.ShownNameOf(e.About) ?? e.About : null;
        return e.Goal switch
        {
            GoalKind.Home => e.Met ? "cumplió su meta: avanzó con su casa" : "deja para otro día lo de la casa",
            GoalKind.Weapon => e.Met ? "cumplió su meta: consiguió un arma mejor" : "deja de buscar un arma mejor",
            GoalKind.Ascend => e.Met ? "cumplió su meta: ascendió" : "abandona por ahora lo de ascender",
            GoalKind.Revenge => e.Met ? $"cumplió su meta: tuvo su revancha en {e.About}" : $"abandona su revancha en {e.About}",
            _ => e.Met ? $"cumplió su meta: {rookie} ya se vale por su cuenta" : $"ya no cuida a {rookie}",
        };
    }

    // How they are today and why; null when nothing stands out.
    public static string MoodText(Guild guild, Adventurer a)
    {
        string about = a.Drive.MoodAbout, name = about == null ? null : guild.ShownNameOf(about) ?? about;
        string mood = guild.MoodOf(a) switch
        {
            Mood.Happy => Loc.T(Gendered(a, "contento", "contenta"), "happy"),
            Mood.Sad => Loc.T("triste", "sad"),
            Mood.Angry => Loc.T(Gendered(a, "enojado", "enojada"), "angry"),
            Mood.Scared => Loc.T(Gendered(a, "asustado", "asustada"), "scared"),
            Mood.Proud => Loc.T(Gendered(a, "orgulloso", "orgullosa"), "proud"),
            _ => null,
        };
        if (mood == null) return null;
        string why = a.Drive.Cause switch
        {
            MoodCause.Won => Loc.T("le fue bien en la misión", "the mission went well"),
            MoodCause.GoodSale => Loc.T("vendió a buen precio", "sold at a good price"),
            MoodCause.Failed => Loc.T("fracasó en una misión", "failed a mission"),
            MoodCause.DroppedGoal => Loc.T("abandonó su meta", "gave up a goal"),
            MoodCause.FriendDied => Loc.IsEnglish ? $"{name} died" : $"murió {name}",
            MoodCause.Refused => Loc.T("el Jefe le dijo que no", "the Boss said no"),
            MoodCause.Snubbed => Loc.T("nadie le hizo caso en el mostrador", "ignored at the counter"),
            MoodCause.NearDeath => about == null ? Loc.T("casi muere", "nearly died") : Loc.IsEnglish ? $"nearly died: {about}" : $"casi muere en {about}",
            MoodCause.WonAboveRank => Loc.T("ganó por encima de su rango", "won above their rank"),
            MoodCause.Ascended => Loc.T("ascendió", "ascended"),
            _ => Loc.T("cumplió su meta", "met a goal"),
        };
        return $"{mood}: {why}";
    }
}
