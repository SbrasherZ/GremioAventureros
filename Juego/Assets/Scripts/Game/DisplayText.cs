using AdventurersGuild.Core;

// Spanish player-facing text for core enums and indices.
// This is the single place to replace with localization tables later.
public static class DisplayText
{
    // Enum labels: kept exactly as the old Spanish enum names were printed.
    static readonly string[] RarityNames = { "Comun", "PocoComun", "Raro", "Epico", "Legendario", "Mitico" };
    static readonly string[] ResultNames = { "Exito", "Fracaso", "Derrota" };
    static readonly string[] BuildingNames = { "Mesa", "TablonMisiones", "CristalTasacion", "Taberna" };
    static readonly string[] DifficultyNames = { "baja", "media", "alta" }; // indices from Guild.EstimateDifficulty
    static readonly string[] ClassNames = { "Guerrero", "Caballero", "Luchador", "Ladrón", "Tirador", "Hechicero", "Brujo", "Sanador" }; // same order as AdventurerClass

    static readonly string[] BladeTypeNames = { "Espada corta", "Espadón", "Sable", "Espada" }; // same order as BladeType
    static readonly string[] MaterialNames = { "Hierro", "Acero", "Plata", "Mithril", "Oricalco", "Adamantita" };
    static readonly string[] EffectNames =
        { "Daño de fuego", "Daño de hielo", "Daño de rayo", "Robo de vida", "Golpe crítico", "Velocidad de ataque", "Penetración de armadura", "Daño a no-muertos" };
    static readonly string[] EffectSuffixes =
        { "de las llamas", "de la escarcha", "de la tormenta", "del vampiro", "del verdugo", "del viento", "perforante", "sagrada" };
    static readonly string[] PassiveNames = { "Sed de sangre", "Filo eterno", "Bendición del héroe", "Segundo aliento" };
    static readonly string[] ActiveNames = { "Tajo dimensional", "Hoja llameante", "Juicio celestial", "Paso sombrío" };

    public static string Of(Rarity r) => RarityNames[(int)r];
    public static string Of(MissionResult r) => ResultNames[(int)r];
    public static string Of(Building b) => BuildingNames[(int)b];
    public static string Of(AdventurerClass c) => ClassNames[(int)c];
    public static string ClassList => string.Join(", ", ClassNames);
    public static string Difficulty(int estimate) => DifficultyNames[estimate];
    public static string Effect(int type) => EffectNames[type];
    public static string Passive(int index) => PassiveNames[index];
    public static string Active(int index) => ActiveNames[index];

    // e.g. "Sable de acero del viento", or "«Valdris», espadón de mithril sagrada" from Legendary up.
    public static string SwordName(Sword s)
    {
        string name = $"{BladeTypeNames[(int)s.BladeType]} de {MaterialNames[s.Material].ToLower()}";
        if (s.NameEffect is int effect) name += " " + EffectSuffixes[effect];
        return s.ProperName != null ? $"«{s.ProperName}», {name.ToLower()}" : name;
    }
}
