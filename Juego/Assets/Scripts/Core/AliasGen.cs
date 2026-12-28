using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    // Adventurer's names, the way people pick them (author, 2026-12-28): two or three words ("Garra Gris", "la Zorra de Ascuria"),
    // their own name a little changed ("Yukki"), a single word ("Lunaveloz"), the handle they played with before being reborn
    // ("Ren_Zero") or a pet form of their name ("Mirita"). Made from class, traits, animals and elements, and the kingdoms.
    // Every noun carries its own gender; the words about the person follow theirs.
    public static class AliasGen
    {
        public const int MaxLength = 24; // also the creator's limit
        const int Retries = 60;
        public enum Style { Words, OwnName, OneWord, Gamer, Pet }
        // How often each style comes up, by Style; a trait adds TraitPull to the one that suits it.
        static readonly int[] StyleWeights = { 35, 20, 20, 15, 10 };
        const int TraitPull = 15;
        // Of the two or three words, out of 100: thing + adjective, animal + adjective, animal of a place, thing of an element; the
        // rest, a trait's epithet of a place.
        const int ThingAdjective = 33, AnimalAdjective = 17, AnimalOfPlace = 17, ThingOfElement = 20;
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
        static readonly Dictionary<string, Style> TraitStyles = new Dictionary<string, Style>
        {
            ["braggart"] = Style.Gamer, ["reckless"] = Style.Gamer, ["knowitall"] = Style.Gamer,
            ["optimist"] = Style.Pet, ["loyal"] = Style.Pet, ["glutton"] = Style.Pet,
            ["loner"] = Style.OneWord, ["proud"] = Style.OneWord, ["spiteful"] = Style.OneWord, ["doomsayer"] = Style.OneWord,
            ["nostalgic"] = Style.OwnName, ["lucky"] = Style.OwnName, ["protector"] = Style.OwnName, ["lazy"] = Style.OwnName,
            ["greedy"] = Style.Words, ["coward"] = Style.Words,
        };
        // One word out of two: the second has no gender, so it suits any first.
        static readonly string[] Fronts =
        {
            "Luna", "Brasa", "Niebla", "Roble", "Piedra", "Viento", "Rayo", "Trueno", "Cardo", "Sombra", "Bruma", "Garra", "Cuervo", "Lobo", "Hierro", "Nieve", "Estrella", "Fuego",
        };
        static readonly string[] Backs = { "veloz", "fiel", "azul", "gris", "audaz", "feroz", "tenaz", "verde", "luz", "sal", "mar", "sol", "fugaz", "real" };
        // What a player's handle is dressed with.
        static readonly string[] HandleEnds = { "Zero", "Pro", "GG", "Blade", "Rush", "Nova", "Nexus", "Ace", "Storm", "Max", "Tank", "Crit", "AFK", "Boss", "Pixel", "XP" };
        static readonly string[] HandleStarts = { "Dark", "Shadow", "Turbo", "Neo", "Pixel", "Mega", "Lord", "Mister", "Ultra", "Soy", "Super", "Ciber" };
        static readonly string[] HandleNumbers = { "7", "9", "13", "21", "23", "42", "64", "77", "90", "99", "007", "101", "360", "404", "777", "2000" };
        static readonly string[] VowelEnds = { "is", "ix", "u", "on", "ie", "ys" }, ConsonantEnds = { "is", "u", "ix", "ek", "ys", "ie" };
        // Never inside a made name.
        static readonly string[] Ugly = { "maric", "marric", "mariq", "marriq", "caca", "culo", "culi", "puta", "puto", "puti", "pene", "teta", "teti", "moco", "nazi", "pedo", "mierd" };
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
            "Luna Roja", "Luna Azul", "León Dorado", "Capa Gris", "Estrella Errante", "Máscara Roja", "Trueno Azul", "Lanza de Luna", "Torre Blanca", "Cuervo Blanco", "Tigre Blanco", "Tigresa Blanca", "Aldi", "Reni", "Neo", "Kali",
        };

        static T Pick<T>(Random rng, T[] from) => from[rng.Next(from.Length)];
        static string Of((string m, string f) word, Gender g) => g == Gender.Female ? word.f : word.m;
        static string Article(Gender g) => g == Gender.Female ? "la" : "el";

        // c null: a class not chosen yet (the character creator). used: names already taken. name: their real one; without it, only
        // the styles that do not need it.
        public static string Make(Random rng, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits, KingdomId kingdom, ICollection<string> used = null, string name = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            for (int i = 0; i < Retries; i++)
            {
                string made = InStyle(PickStyle(rng, traits), rng, gender, c, traits, kingdom, name);
                if (made != null && made.Length <= MaxLength && !Famous.Contains(made) && !Used(used, made) && !IsUgly(made)
                    && !string.Equals(made, name, StringComparison.OrdinalIgnoreCase)) return made;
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

        static bool IsUgly(string alias) => Array.Exists(Ugly, u => alias.IndexOf(u, StringComparison.OrdinalIgnoreCase) >= 0);

        static Style PickStyle(Random rng, IReadOnlyList<string> traits)
        {
            var weights = (int[])StyleWeights.Clone();
            if (traits != null)
                foreach (var t in traits)
                    if (t != null && TraitStyles.TryGetValue(t, out var likes)) weights[(int)likes] += TraitPull;
            int total = 0;
            foreach (int w in weights) total += w;
            int roll = rng.Next(total), at = 0;
            while ((roll -= weights[at]) >= 0) at++;
            return (Style)at;
        }

        // One try; null when this name has no such form.
        internal static string InStyle(Style style, Random rng, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits, KingdomId kingdom, string name)
        {
            name = Letters(name);
            switch (style)
            {
                case Style.OwnName: return name == null ? null : Changed(rng, name);
                case Style.OneWord: return OneWord(rng, gender, c, traits);
                case Style.Gamer: return Handle(rng, gender, name);
                case Style.Pet: return name == null ? null : PetName(rng, gender, name);
                default: return Words(rng, gender, c, traits, kingdom);
            }
        }

        // The first word of a name, without the number of a repeated one; null when too short to play with.
        static string Letters(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            string first = name.Trim().Split(' ')[0];
            foreach (char ch in first) if (!char.IsLetter(ch)) return null;
            return first.Length < 3 ? null : char.ToUpperInvariant(first[0]) + first.Substring(1).ToLowerInvariant();
        }

        static bool Vowel(char ch) => "aeiouáéíóú".IndexOf(char.ToLowerInvariant(ch)) >= 0;

        // "Valion" -> "Val", "Kaede" -> "Kaed": up to the consonant after the first vowels; null when that does not sound like anything.
        static string Short(string name)
        {
            int i = 0;
            while (i < name.Length && !Vowel(name[i]) && char.ToLowerInvariant(name[i]) != 'y') i++;
            int from = i;
            while (i < name.Length && (Vowel(name[i]) || char.ToLowerInvariant(name[i]) == 'y')) i++;
            bool one = i - from == 1 || i - from == 2 && name.Substring(from, 2).Equals("ae", StringComparison.OrdinalIgnoreCase);
            return one && i < name.Length ? name.Substring(0, i + 1) : null;
        }

        const int LongName = 6; // from here on nobody lengthens it: it is cut first

        // Their name with one thing changed: a consonant doubled, i for y or y for i, another ending.
        static string Changed(Random rng, string name)
        {
            switch (rng.Next(4))
            {
                case 0:
                    for (int i = 1; i + 1 < name.Length; i++)
                        if (Vowel(name[i - 1]) && Vowel(name[i + 1]) && "kptnlmsr".IndexOf(name[i]) >= 0) return name.Insert(i, name[i].ToString());
                    char last = name[name.Length - 1];
                    return name.Length < LongName && "nmkst".IndexOf(last) >= 0 && Vowel(name[name.Length - 2]) ? name + last : null;
                case 1:
                    int at = name.IndexOfAny(new[] { 'i', 'y' }, 1);
                    return at < 0 ? null : name.Substring(0, at) + (name[at] == 'i' ? 'y' : 'i') + name.Substring(at + 1);
                default:
                    string stem = name;
                    if (name.Length >= LongName) return Short(name) is string cut ? cut + Pick(rng, VowelEnds) : null;
                    while (stem.Length > 2 && Vowel(stem[stem.Length - 1])) stem = stem.Substring(0, stem.Length - 1);
                    return stem == name ? name + Pick(rng, ConsonantEnds) : stem + Pick(rng, VowelEnds);
            }
        }

        // "Mirita", "Tobito", "Aldriquito"; or the name cut short: "Dori", "Tobi".
        static string PetName(Random rng, Gender gender, string name)
        {
            if (name.Length > LongName || rng.Next(2) == 0)
                return Short(name) is string cut && cut[cut.Length - 1] != 'c' ? cut + "i" : null;
            string stem = name.Length > 4 && name[name.Length - 1] == 's' && Vowel(name[name.Length - 2]) ? name.Substring(0, name.Length - 1) : name;
            while (stem.Length > 2 && Vowel(stem[stem.Length - 1])) stem = stem.Substring(0, stem.Length - 1);
            char last = stem[stem.Length - 1];
            if (Vowel(last) || last == 'y') return null;
            if (last == 'c') stem = stem.Substring(0, stem.Length - 1) + "qu";
            else if (last == 'g') stem += "u";
            return stem + (gender == Gender.Female ? "ita" : "ito");
        }

        static string OneWord(Random rng, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits)
        {
            int cls = c.HasValue ? (int)c.Value : rng.Next(ClassThings.Length);
            switch (rng.Next(5))
            {
                case 0:
                    return Joined(Pick(rng, ClassVerbs[cls]), Pick(rng, ClassObjects[cls]));
                case 1:
                    return rng.Next(3) == 0 ? Pick(rng, Things).Substring(2) : rng.Next(2) == 0 ? Pick(rng, ClassThings[cls]).Substring(2) : Of(Pick(rng, Animals), gender);
                case 2:
                    string about = Of(Pick(rng, WordsOf(rng, traits) ?? PlainWords), gender);
                    return about.IndexOf(' ') < 0 ? about : null;
                default:
                    return Joined(Pick(rng, Fronts), Pick(rng, Backs));
            }
        }

        // Handles have no accents; two in three of those with a name to use put it in.
        static string Handle(Random rng, Gender gender, string name)
        {
            string core = Plain(name != null && rng.Next(3) > 0 ? name : rng.Next(2) == 0 ? Of(Pick(rng, Animals), gender) : Pick(rng, Things).Substring(2));
            switch (rng.Next(core.Length > LongName ? 5 : 6)) // the longest form, only for the short ones
            {
                case 0: return $"{core}_{Pick(rng, HandleEnds)}";
                case 1: return core + Pick(rng, HandleNumbers);
                case 2: return $"{core}_{Pick(rng, HandleNumbers)}";
                case 3: return Pick(rng, HandleStarts) + core;
                case 4: return $"x{core}x";
                default: return $"{core}_{Pick(rng, HandleEnds)}{Pick(rng, HandleNumbers)}";
            }
        }

        static string Plain(string s) => s.Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u').Replace('ñ', 'n');

        static (string m, string f)[] WordsOf(Random rng, IReadOnlyList<string> traits) =>
            traits != null && traits.Count > 0 && TraitWords.TryGetValue(traits[rng.Next(traits.Count)], out var words) ? words : null;

        static string Words(Random rng, Gender gender, AdventurerClass? c, IReadOnlyList<string> traits, KingdomId kingdom)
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
            return $"{Article(gender)} {Of(Pick(rng, WordsOf(rng, traits) ?? PlainWords), gender)} de {Place(rng, kingdom)}";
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
