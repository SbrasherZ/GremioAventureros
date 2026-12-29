using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AdventurersGuild.Core;

static class Program
{
    static string outDir = "salida";
    static string only;
    static int seeds = 20, days = 90, fights = 400;

    static int Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string what = args.Length > 0 && !args[0].StartsWith("--") ? args[0] : "todo";
        for (int i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "--salida") outDir = args[i + 1];
            if (args[i] == "--semillas") seeds = int.Parse(args[i + 1]);
            if (args[i] == "--estilos") only = args[i + 1];
            if (args[i] == "--dias") days = int.Parse(args[i + 1]);
            if (args[i] == "--peleas") fights = int.Parse(args[i + 1]);
        }
        Directory.CreateDirectory(outDir);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        bool all = what == "todo", any = false;
        if (all || what == "peleas") { FightReport.Write(outDir, fights); any = true; }
        if (all || what == "forja") { Forge(); any = true; }
        if (all || what == "riesgo") { Risk(); any = true; }
        if (all || what == "tienda") { SuggestedPrices(); any = true; }
        if (all || what == "gremio") { GuildReport.Write(outDir, "gremio", Style.All.Where(s => only == null || only.Split(',').Contains(s.Name)).ToArray(), seeds, days); any = true; }
        if (what == "extras") { Extras(); any = true; }
        if (!any) { Console.Error.WriteLine("Uso: [todo|peleas|forja|riesgo|tienda|gremio|extras] [--salida DIR] [--semillas N] [--dias N] [--peleas N] [--estilos a,b]"); return 1; }
        Console.WriteLine($"Listo en {watch.Elapsed.TotalSeconds:0} s: {Path.GetFullPath(outDir)}");
        return 0;
    }

    // One question at a time about the 90 days. Each variant is its own table with the same seeds.
    static void Extras()
    {
        Style V(string name, int of, Action<Style> change) { var s = Style.All[of].Clone(); s.Name = name; change(s); return s; }
        var variants = new List<Style>();
        foreach (int n in new[] { 0, 1, 3, 6, 12 }) variants.Add(V("misiones, " + n + " tablones", 2, s => s.Boards = n));
        variants.Add(V("prudente, sin hordas", 0, s => s.MeetsHorde = true));
        variants.Add(V("prudente, horda sin defender", 0, s => s.MeetsHorde = false));
        variants.Add(V("prudente, no rechaza a nadie", 0, s => { s.RejectUnder = 0; s.Policy = ReceptionPolicy.Trusting; }));
        GuildReport.Write(outDir, "extras", variants.ToArray(), Math.Max(8, seeds / 2), days);
        foreach (var (name, turn) in new[] { ("rapido", 0.5), ("normal", 1.0), ("lento", 2.0) })
        {
            Assumptions.TurnaroundHours = turn;
            GuildReport.Write(outDir, "sensibilidad_descanso_" + name, Style.All.Take(3).ToArray(), Math.Max(8, seeds / 2), days);
        }
        Assumptions.TurnaroundHours = 1;
    }

    // Forging to sell: metal bought at the price the Crown pays for it that day (what the guild gives up by not selling it).
    static void Forge()
    {
        var story = GuildSim.LoadStory();
        var rows = new StringBuilder("rareza,nivel_herrero,costo_materiales,costo_total,venta_corona_media,p10,p90,ganancia_media,tasacion,ganancia_con_tasacion,ganadas_por_ciento\n");
        foreach (var recipe in WeaponCrafting.Recipes)
            foreach (int level in new[] { ArmourCraftTuning.LevelFor(recipe.Rarity), 50, 100 }.Distinct())
            {
                var g = new Guild { Seed = 5, Day = 1, Story = story, Copper = int.MaxValue / 2 };
                double materials = recipe.Inputs.Sum(i => (double)i.units * story.FindResource(i.resourceId).Price);
                var sales = new List<double>();
                double fees = 0;
                for (int i = 0; i < 4000; i++)
                {
                    foreach (var (id, units) in recipe.Inputs) g.Stock[id] = units;
                    g.playerMainJobs[(int)MainJob.Blacksmith] = level;
                    g.playerMainJobExperience[(int)MainJob.Blacksmith] = GatheringRules.ExperienceForLevel(level);
                    var w = WeaponCrafting.Forge(g, WeaponCrafting.CraftableFamilies[i % 17], recipe.Rarity, new Random(i));
                    if (w == null) break;
                    for (int c = 0; c < g.PlayerGear.Backpack.Length; c++) g.PlayerGear.Backpack[c] = null;
                    g.Storage.Clear();
                    fees += g.AppraisalCostOf(w);
                    w.AppraisedValue = 1; // CrownOffer only asks whether it was appraised
                    sales.Add(g.CrownOffer(w));
                }
                if (sales.Count == 0) continue;
                sales.Sort();
                double cost = materials + recipe.CopperCost, mean = sales.Average(), fee = fees / sales.Count;
                rows.AppendLine($"{recipe.Rarity},{level},{materials:0},{cost:0},{mean:0},{sales[sales.Count / 10]:0},{sales[sales.Count * 9 / 10]:0},{mean - cost:0},{fee:0},{mean - cost - fee:0},{100.0 * sales.Count(s => s > cost + fee) / sales.Count:0}");
            }
        File.WriteAllText(Path.Combine(outDir, "forja.csv"), rows.ToString());
    }

    // One weapon on the counter at the price the game suggests, or at another share of what the buyer believes it is worth: of a
    // hundred visits by somebody rich with the common starter weapon, how many buy it.
    static void SuggestedPrices()
    {
        var story = GuildSim.LoadStory();
        var rows = new StringBuilder("rareza,tasada,precio_sugerido_medio,valor_que_cree_el_comprador,compras_cada_100_visitas_al_sugerido,al_valor_creido,sin_venta_posible\n");
        foreach (var (rarity, appraised) in new[] { (Rarity.Common, false), (Rarity.Uncommon, false), (Rarity.Uncommon, true), (Rarity.Rare, true), (Rarity.Epic, true) })
        {
            const int visits = 4000;
            double price = 0, believed = 0;
            int bought = 0, fair = 0, useful = 0;
            for (int i = 0; i < visits; i++)
            {
                var rng = new Random(i);
                foreach (bool suggested in new[] { true, false })
                {
                    var g = new Guild { Seed = i, Day = 1, Story = story, Copper = 1000000, BossAtShop = true };
                    var a = new Adventurer("Comprador") { Class = DuelRules.SkilledClasses[i % 8], Copper = 10000000 };
                    var kit = ClassGuide.StarterWeapons(a.Class, i);
                    a.Equip(kit.Main, kit.Off);
                    g.Adventurers.Add(a);
                    var w = WeaponGenerator.Generate(ClassWeapons.Of(a.Class)[0], i + 77, null, rarity);
                    g.Storage.Add(w);
                    if (appraised) w.AppraisedValue = g.MarketValue(w);
                    int ask = suggested ? g.SuggestedPrice(w) : Math.Max(1, (int)g.BelievedValue(w));
                    if (suggested) { price += ask; believed += g.BelievedValue(w); if (g.WouldWield(a, w)) useful++; }
                    g.PutOnSale(w, ask);
                    if (g.BuyWeapon(a, rng) != null) { if (suggested) bought++; else fair++; }
                }
            }
            rows.AppendLine($"{rarity},{(appraised ? "si" : "no")},{price / visits:0},{believed / visits:0},{100.0 * bought / visits:0.0},{100.0 * fair / visits:0.0},{100.0 - 100.0 * useful / visits:0.0}");
        }
        File.WriteAllText(Path.Combine(outDir, "tienda.csv"), rows.ToString());
    }

    // What the counter shows against what the roll does: success, falls and grave outcomes, alone and in fours, by rank and level.
    static void Risk()
    {
        var story = GuildSim.LoadStory();
        var rows = new StringBuilder("mision,rango,miembros,nivel,rareza_arma,exito_mostrado,exito_real,caida_mostrada,caida_real,grave_mostrado,grave_real\n");
        foreach (var rank in new[] { Rank.F, Rank.E, Rank.D })
            foreach (var own in new[] { Rank.F, Rank.E })
                foreach (int inTier in new[] { 1, 5, 10, 15 })
                    foreach (int size in new[] { 1, 2, 4 })
                        foreach (bool dungeon in new[] { true, false })
                        {
                            if (Math.Abs((int)rank - (int)own) > 1 || (own == Rank.E && inTier > 5)) continue; // the beta stops at level 20
                            const int tries = 600;
                            double shown = 0, fallShown = 0, graveShown = 0;
                            int ok = 0, fell = 0, grave = 0, members = 0;
                            var rng = new Random(1);
                            for (int i = 0; i < tries; i++)
                            {
                                var g = new Guild { Seed = i, Day = 1, Story = story, Hardcore = false };
                                var party = Enumerable.Range(0, size).Select(k =>
                                {
                                    var a = new Adventurer("a" + k, own) { Class = DuelRules.SkilledClasses[rng.Next(8)] };
                                    a.Level = Adventurer.MinLevel(own) + inTier - 1;
                                    var kit = ClassGuide.StarterWeapons(a.Class, rng.Next());
                                    a.Equip(kit.Main, kit.Off);
                                    g.Adventurers.Add(a);
                                    return a;
                                }).ToList();
                                var m = dungeon ? g.Dungeon(rank, 0.8 + 0.5 * rng.NextDouble(), "x") : g.Job(rank, "x");
                                var risk = g.RealRisk(party, m);
                                shown += risk.success; fallShown += risk.fall; graveShown += risk.death;
                                var o = g.Resolve(party, m, rng);
                                if (o.Result == MissionResult.Success) ok++;
                                fell += o.Defeated.Count; grave += o.Injured.Count + o.Dead.Count; members += size;
                            }
                            rows.AppendLine($"{(dungeon ? "mazmorra" : "encargo")},{rank},{size} de rango {own},{Adventurer.MinLevel(own) + inTier - 1},Common,{shown / tries:0.000},{(double)ok / tries:0.000},{fallShown / tries:0.000},{(double)fell / members:0.000},{graveShown / tries:0.000},{(double)grave / members:0.000}");
                        }
        File.WriteAllText(Path.Combine(outDir, "riesgo.csv"), rows.ToString());
    }
}

static class FightReport
{
    static readonly AdventurerClass[] Classes = DuelRules.SkilledClasses.OrderBy(c => (int)c).ToArray();
    static readonly int[] Levels = { 1, 5, 10, 15, 20 };

    static (double win, double seconds) Pair(Func<int, Fighter> a, Func<int, Fighter[]> b, int n, int salt)
    {
        double score = 0, time = 0;
        for (int i = 0; i < n; i++)
        {
            var (s, t, _) = FightSim.Run(a(i), b(i), new Random(salt * 100003 + i));
            score += s; time += t;
        }
        return (score / n, time / n);
    }

    static double[] Overall(int level, Rarity rarity, bool companions, int n, StringBuilder matrix, StringBuilder times)
    {
        Fighter Make(AdventurerClass c, int i, int side) => companions ? Scripted.Companion(c, level) : (Fighter)new Hero(c, level, rarity, i * 2 + side + 1000 * (int)c);
        int k = Classes.Length;
        var win = new double[k, k];
        var sec = new double[k, k];
        Parallel.For(0, k * k, x =>
        {
            int a = x / k, b = x % k;
            if (b < a) return;
            var (w, t) = Pair(i => Make(Classes[a], i, 0), i => new[] { Make(Classes[b], i, 1) }, n, x + level * 71 + (int)rarity * 997);
            win[a, b] = w; win[b, a] = a == b ? w : 1 - w; sec[a, b] = sec[b, a] = t;
        });
        var overall = new double[k];
        for (int a = 0; a < k; a++)
        {
            for (int b = 0; b < k; b++) if (a != b) overall[a] += win[a, b] / (k - 1);
            matrix?.AppendLine($"| {Classes[a]} | " + string.Join(" | ", Enumerable.Range(0, k).Select(b => a == b ? "-" : (100 * win[a, b]).ToString("0"))) + $" | **{100 * overall[a]:0}** |");
            times?.AppendLine($"| {Classes[a]} | " + string.Join(" | ", Enumerable.Range(0, k).Select(b => sec[a, b].ToString("0"))) + " |");
        }
        return overall;
    }

    static string Header(string first, bool total) => $"| {first} | " + string.Join(" | ", Classes) + (total ? " | media |" : " |") + "\n|" + string.Concat(Enumerable.Repeat("---|", Classes.Length + (total ? 2 : 1))) + "\n";

    static readonly (string name, Func<int, Fighter[]> make)[] Foes =
    {
        ("1 slime", i => new Fighter[] { new Scripted(EnemyGenerator.Generate(Species.Slime, i)) }),
        ("1 goblin", i => new Fighter[] { new Scripted(EnemyGenerator.Generate(Species.Goblin, i)) }),
        ("1 lobo", i => new Fighter[] { new Scripted(EnemyGenerator.Generate(Species.Wolf, i)) }),
        ("3 slimes", i => EnemyGenerator.Wave(WaveKind.ThreeSlimes, i).Select(e => (Fighter)new Scripted(e)).ToArray()),
        ("3 lobos", i => EnemyGenerator.Wave(WaveKind.WolfPack, i).Select(e => (Fighter)new Scripted(e)).ToArray()),
        ("goblin elite", i => new Fighter[] { new Scripted(EnemyGenerator.Elite(Species.Goblin, i % 2 == 0 ? EliteKind.Armoured : EliteKind.Swift, i)) }),
        ("esqueleto", i => new Fighter[] { new Scripted(new EnemySpec { Species = Species.Skeleton, Seed = i }) }),
        ("zombi", i => new Fighter[] { new Scripted(new EnemySpec { Species = Species.Zombie, Seed = i }) }),
        ("oso", i => new Fighter[] { new Scripted(new EnemySpec { Species = Species.Bear, Seed = i }) }),
        ("jefe hobgoblin", i => new Fighter[] { new Scripted(EnemyGenerator.Chief(i)) }),
    };

    public static void Write(string dir, int n)
    {
        var md = new StringBuilder("# Peleas\n\nPorcentaje de peleas que gana la fila contra la columna. «Jugador»: armas, estadísticas y habilidades como las usa el jugador. «Compañero»: como pelean los NPC (tabla de golpes fija; el arma no cuenta).\n");
        var csv = new StringBuilder("modo,nivel,rareza," + string.Join(",", Classes) + "\n");
        foreach (int level in Levels)
        {
            var times = new StringBuilder();
            md.Append($"\n## Jugador, nivel {level}, arma común\n\n" + Header("gana", true));
            var o = Overall(level, Rarity.Common, false, n, md, times);
            csv.AppendLine($"jugador,{level},Common," + string.Join(",", o.Select(x => x.ToString("0.000"))));
            md.Append($"\nSegundos hasta el final:\n\n" + Header("", false) + times);
        }
        foreach (int level in new[] { 1, 10, 20 })
        {
            md.Append($"\n## Compañero, nivel {level}\n\n" + Header("gana", true));
            var o = Overall(level, Rarity.Common, true, n, md, null);
            csv.AppendLine($"companero,{level},-," + string.Join(",", o.Select(x => x.ToString("0.000"))));
        }
        foreach (var rarity in new[] { Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
            csv.AppendLine($"jugador,10,{rarity}," + string.Join(",", Overall(10, rarity, false, n, null, null).Select(x => x.ToString("0.000"))));

        // What a rarity or five levels are worth: each class against itself.
        md.Append("\n## Cuánto vale la rareza y el nivel (misma clase contra sí misma, % que gana la mejor equipada)\n\n" + Header("ventaja", false));
        void Mirror(string label, Func<AdventurerClass, int, Fighter> strong, Func<AdventurerClass, int, Fighter> weak)
        {
            var line = Classes.Select((c, x) => 100 * Pair(i => strong(c, i), i => new[] { weak(c, i) }, n, 7000 + x).win).ToArray();
            md.AppendLine($"| {label} | " + string.Join(" | ", line.Select(v => v.ToString("0"))) + " |");
        }
        foreach (var rarity in new[] { Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
            Mirror($"{rarity} contra común, nivel 10", (c, i) => new Hero(c, 10, rarity, i), (c, i) => new Hero(c, 10, Rarity.Common, i + 50000));
        foreach (int level in new[] { 5, 10, 15, 20 })
            Mirror($"nivel {level} contra nivel 1, comunes", (c, i) => new Hero(c, level, Rarity.Common, i), (c, i) => new Hero(c, 1, Rarity.Common, i + 50000));

        foreach (int level in new[] { 1, 5, 10, 15 })
        {
            md.Append($"\n## Contra enemigos (rango F), nivel {level}: % de victorias del jugador (arma común) y segundos\n\n" + Header("enemigo", false));
            foreach (var (name, make) in Foes)
                md.AppendLine($"| {name} | " + string.Join(" | ", Classes.Select((c, x) => { var p = Pair(i => new Hero(c, level, Rarity.Common, i), make, n, 9000 + x + level); return $"{100 * p.win:0} ({p.seconds:0} s)"; })) + " |");
        }
        md.Append("\n## Compañero contra enemigos, nivel 10\n\n" + Header("enemigo", false));
        foreach (var (name, make) in Foes)
            md.AppendLine($"| {name} | " + string.Join(" | ", Classes.Select((c, x) => { var p = Pair(i => Scripted.Companion(c, 10), make, n, 9500 + x); return $"{100 * p.win:0} ({p.seconds:0} s)"; })) + " |");

        foreach (double power in new[] { 0.0, 0.5 })
        {
            Assumptions.CompanionWeaponPower = power;
            foreach (var rarity in new[] { Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic })
                csv.AppendLine($"companero contra 3 lobos; peso del arma {power},10,{rarity}," + string.Join(",", Classes.Select((c, x) => Pair(i => Scripted.Armed(c, 10, rarity, i), Foes[4].make, n, 9700 + x).win.ToString("0.000"))));
        }
        Assumptions.CompanionWeaponPower = 0;

        // The doubtful assumptions, one at a time and far apart.
        md.Append("\n## Sensibilidad: media de victorias por clase, jugador, nivel 10, arma común\n\n" + Header("supuesto", false));
        void Sens(string label, Action set, Action undo) { set(); var o = Overall(10, Rarity.Common, false, n, null, null); undo(); md.AppendLine($"| {label} | " + string.Join(" | ", o.Select(v => (100 * v).ToString("0"))) + " |"); csv.AppendLine($"sensibilidad {label.Replace(',', ';')},10,Common," + string.Join(",", o.Select(x => x.ToString("0.000")))); }
        Sens("base", () => { }, () => { });
        foreach (double v in new[] { 0.6, 0.95 }) { double old = Assumptions.MeleeHit; Sens($"aciertan cuerpo a cuerpo {v}", () => Assumptions.MeleeHit = v, () => Assumptions.MeleeHit = old); }
        foreach (double v in new[] { 0.5, 0.95 }) { double old = Assumptions.RangedHit; Sens($"aciertan a distancia {v}", () => Assumptions.RangedHit = v, () => Assumptions.RangedHit = old); }
        foreach (double v in new[] { 0.0, 0.6 }) { double old = Assumptions.ShieldBlock; Sens($"bloqueo con escudo {v}", () => Assumptions.ShieldBlock = v, () => Assumptions.ShieldBlock = old); }
        foreach (double v in new[] { 2.0, 20.0 }) { double old = Assumptions.StartDistance; Sens($"distancia inicial {v} m", () => Assumptions.StartDistance = v, () => Assumptions.StartDistance = old); }
        foreach (double v in new[] { 0.0, 0.6 }) { double old = Assumptions.Interrupt; Sens($"interrupción {v}", () => Assumptions.Interrupt = v, () => Assumptions.Interrupt = old); }
        foreach (int v in new[] { 0, 3 }) { int old = Assumptions.ArmourTier; Sens($"armadura de metal {v}", () => Assumptions.ArmourTier = v, () => Assumptions.ArmourTier = old); }
        File.WriteAllText(Path.Combine(dir, "peleas.md"), md.ToString());
        File.WriteAllText(Path.Combine(dir, "peleas_resumen.csv"), csv.ToString());
    }
}

static class GuildReport
{
    static readonly int[] Marks = { 10, 30, 60, 90 };

    static double Median(IEnumerable<double> v) { var s = v.OrderBy(x => x).ToArray(); return s.Length == 0 ? double.NaN : s[s.Length / 2]; }
    static string Range(IEnumerable<double> v) { var s = v.OrderBy(x => x).ToArray(); return $"{s[s.Length / 2]:0} ({s[s.Length / 10]:0}–{s[s.Length * 9 / 10]:0})"; }

    public static void Write(string dir, string file, Style[] styles, int seeds, int days)
    {
        var jobs = styles.SelectMany((s, x) => Enumerable.Range(1, seeds).Select(seed => (s, x, seed))).ToArray();
        var results = new RunResult[jobs.Length];
        Parallel.For(0, jobs.Length, i => results[i] = GuildSim.Run(jobs[i].s, jobs[i].seed, days));

        var csv = new StringBuilder("estilo,semilla,dia,caja,bolsa_jefe,reputacion,rango,plantel,nivel,felicidad,cobre_npc,casas,tiendas,stock,armas,contratos,imposibles,deuda\n");
        foreach (var r in results)
            for (int d = 1; d <= days; d++)
                if (r.Days[d] is DayRow x)
                    csv.AppendLine($"{r.Style.Replace(',', ';')},{r.Seed},{d},{x.Copper},{x.Boss},{x.Reputation},{x.Rank},{x.Roster},{x.Level:0.0},{x.Happiness:0.0},{x.NpcCopper:0},{x.Homes},{x.Shops},{x.Stock},{x.Weapons},{x.Board},{x.Impossible},{x.Debt}");
        File.WriteAllText(Path.Combine(dir, file + "_dias.csv"), csv.ToString());

        var md = new StringBuilder($"# Gremio, {days} días, {seeds} semillas por estilo\n\nMediana (percentiles 10–90).\n");
        var by = styles.Select(s => results.Where(r => r.Style == s.Name).ToArray()).ToArray();
        void Table(string title, IEnumerable<(string row, Func<RunResult, double> value)> rows)
        {
            md.Append($"\n## {title}\n\n| | " + string.Join(" | ", styles.Select(s => s.Name)) + " |\n|" + string.Concat(Enumerable.Repeat("---|", styles.Length + 1)) + "\n");
            foreach (var (row, value) in rows) md.AppendLine($"| {row} | " + string.Join(" | ", by.Select(rs => Range(rs.Select(value)))) + " |");
        }
        var marks = Marks.Where(d => d < days || d == days).ToArray();
        Table("Caja (cobre)", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => r.Days[d].Copper))));
        Table("Reputación", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => r.Days[d].Reputation))));
        Table("Rango del gremio (0 = F, 1 = E, 2 = D, 3 = C, 4 = B)", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => (int)r.Days[d].Rank))));
        Table("Plantel", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => r.Days[d].Roster))));
        Table("Nivel medio", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => r.Days[d].Level))));
        Table("Felicidad media", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => r.Days[d].Happiness))));
        Table("Cobre medio de cada aventurero", marks.Select(d => ($"día {d}", (Func<RunResult, double>)(r => r.Days[d].NpcCopper))));
        Table("Casas / tiendas / almacén / armas guardadas, último día", new (string, Func<RunResult, double>)[]
        {
            ("casas", r => r.Days[days].Homes), ("tiendas", r => r.Days[days].Shops), ("unidades en el almacén", r => r.Days[days].Stock), ("armas guardadas", r => r.Days[days].Weapons),
            ("contratos en el tablón", r => r.Days[days].Board), ("de ellos, que nadie del gremio puede tomar", r => r.Days[days].Impossible),
        });
        Table("Ingresos y gastos de los días jugados (cobre)", results.SelectMany(r => r.Ledger.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal)
            .Select(k => (k, (Func<RunResult, double>)(r => r.Ledger.TryGetValue(k, out long v) ? v : 0))));
        Table("Qué pasó (veces en los días jugados)", results.SelectMany(r => r.Counts.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal).Select(k => (k, (Func<RunResult, double>)(r => r.Of(k)))));
        md.Append("\n## Día en que se llega (mediana; entre paréntesis, en cuántas semillas)\n\n| | " + string.Join(" | ", styles.Select(s => s.Name)) + " |\n|" + string.Concat(Enumerable.Repeat("---|", styles.Length + 1)) + "\n");
        foreach (var k in results.SelectMany(r => r.Milestones.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal))
            md.AppendLine($"| {k} | " + string.Join(" | ", by.Select(rs => { var got = rs.Where(r => r.Milestones.ContainsKey(k)).Select(r => (double)r.Milestones[k]).ToArray(); return got.Length == 0 ? "nunca" : $"{Median(got):0} ({got.Length}/{rs.Length})"; })) + " |");
        md.Append("\n## Contratos por rango: publicados y vencidos (media por semilla)\n\n| rango | " + string.Join(" | ", styles.Select(s => s.Name)) + " |\n|" + string.Concat(Enumerable.Repeat("---|", styles.Length + 1)) + "\n");
        for (var k = Rank.F; k <= Rank.A; k++)
        {
            var rank = k;
            md.AppendLine($"| {rank} | " + string.Join(" | ", by.Select(rs => $"{rs.Average(r => r.Posted.TryGetValue(rank, out int p) ? p : 0):0} / {rs.Average(r => r.Expired.TryGetValue(rank, out int e) ? e : 0):0}")) + " |");
        }
        File.WriteAllText(Path.Combine(dir, file + ".md"), md.ToString());
    }
}
