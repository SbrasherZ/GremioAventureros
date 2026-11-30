using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Adventurer's names ("Garra Gris", "la Zorra de Ascuria"): made from class, traits, animals and elements, and the kingdoms.
    // Every noun carries its own gender; the words about the person follow theirs.
    public static class AliasGen
    {
        public const int MaxLength = 24; // also the creator's limit
        const int Retries = 60;
        // How often each shape comes up, out of 100: thing + adjective, animal + adjective, animal of a place, thing of an element,
        // a verb and its object in one word; the rest, a trait's epithet of a place.
        const int ThingAdjective = 30, AnimalAdjective = 16, AnimalOfPlace = 16, ThingOfElement = 18, Compound = 8;
        const int OwnKingdomPercent = 50; // of the places, the guild's own kingdom or capital
        const int ClassThingPercent = 50; // of the things, one of the class

        // "m:Colmillo": the noun's own gender, which its adjective follows.
        static readonly string[] Things =
        {
            "f:Garra", "m:Colmillo", "f:Pluma", "f:Zarpa", "f:Espuela", "f:Estrella", "f:Luna", "m:Trueno", "f:Niebla", "f:Brasa", "m:Eco", "m:Rayo",
            "f:Sombra", "m:Viento", "f:Espina", "f:Piedra", "m:Cuerno", "f:Huella", "m:Paso", "f:Capa", "m:Farol", "f:Raíz", "m:Cardo", "f:Escarcha", "m:Nudo", "f:Hebra",
        };
        static readonly string[][] ClassThings =
        {
            new[] { "f:Espada", "m:Filo", "m:Tajo", "f:Hoja", "m:Acero", "f:Lanza", "f:Batalla", "m:Choque" },
            new[] { "m:Escudo", "m:Yelmo", "f:Muralla", "f:Torre", "m:Bastión", "m:Estandarte", "f:Coraza", "m:Pendón" },
            new[] { "m:Puño", "m:Nudillo", "f:Palma", "m:Golpe", "m:Vendaval", "f:Roca", "m:Brío", "m:Yunque" },
            new[] { "f:Daga", "m:Sigilo", "f:Ganzúa", "m:Bolsillo", "m:Tejado", "f:Capucha", "m:Susurro", "f:Máscara" },
            new[] { "f:Flecha", "m:Arco", "f:Saeta", "f:Mirada", "m:Carcaj", "f:Cuerda", "m:Virote", "f:Diana" },
            new[] { "f:Chispa", "f:Runa", "f:Llama", "f:Centella", "m:Orbe", "m:Bastón", "f:Tormenta", "m:Conjuro" },
            new[] { "f:Ceniza", "m:Cuervo", "f:Vela", "m:Humo", "m:Murmullo", "f:Bruma", "m:Ocaso", "f:Tinta" },
            new[] { "f:Luz", "f:Aurora", "m:Rocío", "f:Campana", "m:Consuelo", "f:Salvia", "m:Alivio", "f:Plegaria" },
        };
        static readonly (string m, string f)[] Adjectives =
        {
            ("Gris", "Gris"), ("Pardo", "Parda"), ("Azul", "Azul"), ("Verde", "Verde"), ("Dorado", "Dorada"), ("Plateado", "Plateada"), ("Blanco", "Blanca"),
            ("Rojo", "Roja"), ("Carmesí", "Carmesí"), ("Sereno", "Serena"), ("Veloz", "Veloz"), ("Errante", "Errante"), ("Callado", "Callada"), ("Audaz", "Audaz"),
            ("Firme", "Firme"), ("Antiguo", "Antigua"), ("Silvestre", "Silvestre"), ("Lejano", "Lejana"), ("Claro", "Clara"), ("Tardío", "Tardía"),
            ("Ligero", "Ligera"), ("Bravo", "Brava"), ("Fiel", "Fiel"), ("Tenaz", "Tenaz"), ("Helado", "Helada"), ("Radiante", "Radiante"), ("Nocturno", "Nocturna"),
            ("Celeste", "Celeste"), ("Tranquilo", "Tranquila"), ("Solitario", "Solitaria"), ("Rebelde", "Rebelde"), ("Alegre", "Alegre"), ("Certero", "Certera"), ("Agreste", "Agreste"),
        };
        static readonly (string m, string f)[] Animals =
        {
            ("Lobo", "Loba"), ("Oso", "Osa"), ("Ciervo", "Cierva"), ("León", "Leona"), ("Tigre", "Tigresa"), ("Lince", "Lince"), ("Corzo", "Corza"), ("Halcón", "Garza"),
            ("Gavilán", "Golondrina"), ("Tejón", "Nutria"), ("Muflón", "Gacela"), ("Jabalí", "Pantera"), ("Cuervo", "Corneja"), ("Búho", "Lechuza"), ("Mirlo", "Alondra"),
            ("Gorrión", "Calandria"), ("Erizo", "Ardilla"), ("Hurón", "Comadreja"), ("Milano", "Grulla"), ("Grillo", "Luciérnaga"), ("Bisonte", "Liebre"), ("Mastín", "Marta"),
        };
        static readonly (string m, string f) Fox = ("Zorro", "Zorra"); // only with a place, as in "la Zorra de Ascuria"
        static readonly string[] Elements =
        {
            "de Roble", "de Niebla", "de Brasa", "de Escarcha", "de Ceniza", "de Trueno", "de Abedul", "de Cobre", "de Estaño", "de Sal", "de Río", "de Tormenta", "de Invierno",
            "de Otoño", "del Alba", "del Ocaso", "del Monte", "del Norte", "del Sur", "de Musgo", "de Granito", "de Ámbar", "de Medianoche", "de Luna", "de Cuarzo", "de Pizarra", "de Pino", "de Arcilla",
        };
        static readonly string[][] ClassVerbs =
        {
            new[] { "Parte", "Quiebra", "Abre" }, new[] { "Guarda", "Para", "Planta" }, new[] { "Rompe", "Dobla", "Tumba" }, new[] { "Burla", "Cruza", "Esquiva" },
            new[] { "Busca", "Clava", "Corta" }, new[] { "Prende", "Llama", "Alza" }, new[] { "Apaga", "Nombra", "Vela" }, new[] { "Calma", "Cuida", "Espanta" },
        };
        static readonly string[][] ClassObjects =
        {
            new[] { "yelmos", "lanzas", "escudos", "filas", "puertas", "astas" }, new[] { "puentes", "golpes", "muros", "caminos", "flechas", "portales" },
            new[] { "rocas", "muros", "troncos", "yunques", "gigantes", "rodelas" }, new[] { "guardias", "tejados", "sombras", "cerrojos", "candados", "rondas" },
            new[] { "vientos", "nubes", "lunas", "ciervos", "nieblas", "dianas" }, new[] { "rayos", "tormentas", "estrellas", "soles", "brasas", "vientos" },
            new[] { "velas", "sombras", "lunas", "cuervos", "noches", "brumas" }, new[] { "penas", "fiebres", "heridas", "lluvias", "almas", "sustos" },
        };
        static readonly Dictionary<string, (string m, string f)[]> TraitWords = new Dictionary<string, (string, string)[]>
        {
            ["coward"] = new[] { ("Prudente", "Prudente"), ("Cauto", "Cauta"), ("Discreto", "Discreta") },
            ["reckless"] = new[] { ("Intrépido", "Intrépida"), ("Temerario", "Temeraria"), ("Relámpago", "Centella") },
            ["greedy"] = new[] { ("Urraca", "Urraca"), ("Orfebre", "Orfebre"), ("Contador", "Contadora") },
            ["loyal"] = new[] { ("Leal", "Leal"), ("Fiel", "Fiel"), ("Constante", "Constante") },
            ["glutton"] = new[] { ("Buen Diente", "Buen Diente"), ("Migajas", "Migajas"), ("Repostero", "Repostera") },
            ["lazy"] = new[] { ("Calmo", "Calma"), ("Lirón", "Marmota"), ("Sereno", "Serena") },
            ["braggart"] = new[] { ("Cantor", "Cantora"), ("Sonoro", "Sonora"), ("Gallardo", "Gallarda") },
            ["proud"] = new[] { ("Altivo", "Altiva"), ("Pavo Real", "Grulla"), ("Erguido", "Erguida") },
            ["spiteful"] = new[] { ("Memorioso", "Memoriosa"), ("Severo", "Severa"), ("Cardo", "Ortiga") },
            ["optimist"] = new[] { ("Risueño", "Risueña"), ("Radiante", "Radiante"), ("Soleado", "Soleada") },
            ["doomsayer"] = new[] { ("Agorero", "Agorera"), ("Augur", "Augur"), ("Grajo", "Graja") },
            ["lucky"] = new[] { ("Trébol", "Trébol"), ("Afortunado", "Afortunada"), ("Dado", "Moneda") },
            ["protector"] = new[] { ("Guardián", "Guardiana"), ("Centinela", "Centinela"), ("Mastín", "Égida") },
            ["loner"] = new[] { ("Solitario", "Solitaria"), ("Ermitaño", "Ermitaña"), ("Callado", "Callada") },
            ["nostalgic"] = new[] { ("Añorante", "Añorante"), ("Soñador", "Soñadora"), ("Viajero", "Viajera") },
            ["knowitall"] = new[] { ("Sabio", "Sabia"), ("Erudito", "Erudita"), ("Maestro", "Maestra") },
        };
        static readonly (string m, string f)[] PlainWords =
        {
            ("Peregrino", "Peregrina"), ("Jinete", "Jinete"), ("Vigía", "Vigía"), ("Forastero", "Forastera"), ("Andariego", "Andariega"), ("Caminante", "Caminante"), ("Arriero", "Arriera"),
        };
        static readonly string[] Places = { "Corvenna", "Arcaluz", "Marhold", "Durnhal", "Ondar", "Albamar", "Selvarda", "Velacor", "Ascuria", "Ceniza Negra" };
        // By KingdomId: its name and its capital's.
        static readonly string[][] KingdomPlaces =
        {
            null, new[] { "Corvenna", "Arcaluz" }, new[] { "Marhold", "Durnhal" }, new[] { "Ondar", "Albamar" }, new[] { "Selvarda", "Velacor" }, new[] { "Ascuria", "Ceniza Negra" },
        };

        // Known from other games, books, films or comics: never made.
        static readonly HashSet<string> Famous = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Lobo Blanco", "Loba Blanca", "Colmillo Blanco", "Escudo de Roble", "Viento Gris", "Flecha Verde", "Flecha Roja", "Capa Roja", "Capucha Roja", "Puño Rojo",
            "Luna Roja", "Luna Azul", "León Dorado", "Capa Gris", "Estrella Errante", "Máscara Roja", "Trueno Azul", "Lanza de Luna", "Torre Blanca", "Cuervo Blanco", "Tigre Blanco", "Tigresa Blanca",
        };

        static T Pick<T>(Random rng, T[] from) => from[rng.Next(from.Length)];
        static string Of((string m, string f) word, Gender g) => g == Gender.Female ? word.f : word.m;
        static string Article(Gender g) => g == Gender.Female ? "la" : "el";

        // c null: a class not chosen yet (the character creator). used: names already taken.
        public static string Make(Random rng, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits, KingdomId kingdom, ICollection<string> used = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            for (int i = 0; i < Retries; i++)
            {
                string made = One(rng, gender, c, traits, kingdom);
                if (made.Length <= MaxLength && !Famous.Contains(made) && !Used(used, made)) return made;
            }
            // Thousands of combinations: only a guild that has nearly all of them gets here.
            for (int n = 2; ; n++)
            {
                string numbered = $"{Of(Pick(rng, Animals), gender)} {n}";
                if (!Used(used, numbered)) return numbered;
            }
        }

        static bool Used(ICollection<string> used, string alias)
        {
            if (used == null) return false;
            foreach (var u in used)
                if (string.Equals(u, alias, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static string One(Random rng, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits, KingdomId kingdom)
        {
            int cls = c.HasValue ? (int)c.Value : rng.Next(ClassThings.Length);
            string thing = Pick(rng, rng.Next(100) < ClassThingPercent ? ClassThings[cls] : Things);
            var thingGender = thing[0] == 'f' ? Gender.Female : Gender.Male;
            string noun = thing.Substring(2);
            int roll = rng.Next(100);
            if ((roll -= ThingAdjective) < 0) return $"{noun} {Of(Pick(rng, Adjectives), thingGender)}";
            if ((roll -= AnimalAdjective) < 0) return $"{Of(Pick(rng, Animals), gender)} {Of(Pick(rng, Adjectives), gender)}";
            if ((roll -= AnimalOfPlace) < 0)
            {
                int animal = rng.Next(Animals.Length + 1);
                return $"{Article(gender)} {Of(animal == Animals.Length ? Fox : Animals[animal], gender)} de {Place(rng, kingdom)}";
            }
            if ((roll -= ThingOfElement) < 0) return $"{noun} {Pick(rng, Elements)}";
            if ((roll -= Compound) < 0) return Joined(Pick(rng, ClassVerbs[cls]), Pick(rng, ClassObjects[cls]));
            (string, string)[] words = null;
            if (traits != null && traits.Count > 0) TraitWords.TryGetValue(traits[rng.Next(traits.Count)], out words);
            return $"{Article(gender)} {Of(Pick(rng, words ?? PlainWords), gender)} de {Place(rng, kingdom)}";
        }

        static string Place(Random rng, KingdomId kingdom)
        {
            var own = (int)kingdom > 0 && (int)kingdom < KingdomPlaces.Length ? KingdomPlaces[(int)kingdom] : null;
            return Pick(rng, own != null && rng.Next(100) < OwnKingdomPercent ? own : Places);
        }

        // One word: an r after a vowel doubles ("Romperrocas") and two equal vowels merge ("Partescudos").
        static string Joined(string verb, string thing) =>
            thing[0] == 'r' ? verb + "r" + thing : verb[verb.Length - 1] == thing[0] ? verb + thing.Substring(1) : verb + thing;
    }
}
