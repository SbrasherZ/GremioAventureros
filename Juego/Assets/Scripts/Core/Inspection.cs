using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core
{
    public enum InspectionArea { People, Town, Hall, Coffers, Crown, Training }

    /// <summary>One line of the Crown inspector's report: a mark, what he noticed and what would raise it the most.</summary>
    public sealed class InspectionMark
    {
        public InspectionArea Area;
        public int Score; // 0..100
        public Rank Grade => Inspection.GradeOf(Score);
        public string SeenEs, SeenEn, NextEs, NextEn;
        public string Seen(bool english) => english ? SeenEn : SeenEs;
        public string Next(bool english) => english ? NextEn : NextEs;
    }

    /// <summary>
    /// The Crown's inspector looks at the guild and says how it is doing and what to do next. It gives and takes nothing: it is a
    /// reading of what the guild already is, so it can be asked at any time and is not saved.
    /// </summary>
    public static class Inspection
    {
        public const int EveryDays = 7;               // how often the visit is announced
        public const int GoodCushion = 2000;          // copper in the coffers that he finds comfortable
        const int LoanWeight = 25, HurtWeight = 5;    // points off per loan owed and per person in bed

        public static bool VisitsOn(int day) => day > 1 && (day - 1) % EveryDays == 0;

        // 100 is S; F is under 40. The bands in between are even.
        public static Rank GradeOf(int score) =>
            score >= 95 ? Rank.S : score >= 85 ? Rank.A : score >= 75 ? Rank.B : score >= 65 ? Rank.C : score >= 52 ? Rank.D : score >= 40 ? Rank.E : Rank.F;

        public static List<InspectionMark> Of(Guild g) => new List<InspectionMark> { People(g), Town(g), Hall(g), Coffers(g), Crown(g), Training(g) };

        public static int Overall(IReadOnlyList<InspectionMark> marks) => marks == null || marks.Count == 0 ? 0 : (int)Math.Round(marks.Average(m => m.Score));

        static List<Adventurer> Members(Guild g) => g.Adventurers.FindAll(a => a != null && a != g.PlayerAdventurer);

        static InspectionMark Mark(InspectionArea area, double score, (string es, string en)[] seen, (string es, string en) next)
        {
            int s = (int)Math.Round(Math.Clamp(score, 0, 100));
            var (es, en) = seen[s >= 85 ? 0 : s >= 52 ? 1 : 2]; // well, so so, badly
            return new InspectionMark { Area = area, Score = s, SeenEs = es, SeenEn = en, NextEs = next.es, NextEn = next.en };
        }

        static (string, string) Keep => ("Nada que reprochar. Me molesta un poco.", "Nothing to object to. It bothers me a little.");

        static InspectionMark People(Guild g)
        {
            var all = Members(g);
            var hurt = all.Count(g.IsInjured);
            var sad = all.OrderBy(a => a.Happiness).FirstOrDefault();
            double score = all.Count == 0 ? 0 : all.Average(a => a.Happiness) * 100.0 / Guild.MaxHappiness - hurt * HurtWeight;
            return Mark(InspectionArea.People, score, new[]
            {
                ("Me saludaron todos. Uno incluso me ofreció pan.", "Everyone greeted me. One of them even offered bread."),
                ("Hay sonrisas, aunque algunas parecen ensayadas.", "There are smiles, though some look rehearsed."),
                ("Pregunté si estaban a gusto. Miraron la puerta.", "I asked whether they were happy here. They looked at the door."),
            },
            all.Count == 0 ? ("Aquí no hay nadie. Eso explica el silencio.", "There is nobody here. That explains the silence.")
            : hurt > 0 && hurt * HurtWeight >= Guild.MaxHappiness - sad.Happiness ? ($"Hay {hurt} en cama: dales unos días antes de mandarlos de nuevo.", $"{hurt} in bed: give them a few days before the next trip.")
            : sad.Happiness < Guild.MaxHappiness * 0.85 ? ($"{sad.ShownName} es quien peor está ({sad.Happiness} de {Guild.MaxHappiness}): comida, paga y menos espera en el mostrador.",
                $"{sad.ShownName} is the least happy ({sad.Happiness} of {Guild.MaxHappiness}): food, pay and no waiting at the counter.")
            : Keep);
        }

        static InspectionMark Town(Guild g)
        {
            var all = Members(g);
            // A plot is a start, a cottage is a home, a manor is the whole mark.
            double Worth(Adventurer a) => g.HomeOf(a) is not Home h ? 0 : h.IsShop || h.Stage >= HomeStage.Cottage ? 75 + 12.5 * Math.Max(0, (int)h.Stage - (int)HomeStage.Cottage) : 25 + 12.5 * (int)h.Stage;
            int tents = all.Count(a => g.HomeOf(a) == null);
            var next = all.Where(a => g.HomeOf(a) == null).OrderByDescending(a => a.Copper).FirstOrDefault();
            int missing = next == null ? 0 : Math.Max(0, g.PlotPrice - next.Copper);
            return Mark(InspectionArea.Town, all.Count == 0 ? 0 : all.Average(Worth), new[]
            {
                ("Calles, casas y vecinos que discuten por un cerco. Un pueblo de verdad.", "Streets, houses and neighbours arguing over a fence. A proper town."),
                ("Está creciendo. Pisé dos obras y un gato.", "It is growing. I stepped on two building sites and a cat."),
                ("Dormí en una carpa. Tenía vista a otra carpa.", "I slept in a tent. It had a view of another tent."),
            },
            next != null ? (tents == 1 ? $"Solo {next.ShownName} duerme en carpa" : $"{tents} duermen en carpa. {next.ShownName} es quien está más cerca de su parcela") is string es
                    ? (missing > 0 ? $"{es}: le faltan {Currency.Format(missing)}." : $"{es}: ya puede pagarla.",
                       (tents == 1 ? $"Only {next.ShownName} sleeps in a tent" : $"{tents} sleep in tents. {next.ShownName} is the closest to a plot") + (missing > 0 ? $": {Currency.Format(missing)} short." : ": the money is there."))
                    : Keep
            : all.Exists(a => g.HomeOf(a) is Home h && !h.IsShop && h.Stage < HomeStage.Manor) ? ("Todos tienen techo. Ahora, que mejoren sus casas.", "Everyone has a roof. Now, better houses.")
            : Keep);
        }

        static InspectionMark Hall(Guild g)
        {
            double crystal = (g.Precision - 0.5) / 0.5, tavern = (g.Commission - 0.2) / 0.2;
            int boards = g.BuiltCount(Building.MissionBoard);
            double board = Math.Min(1.0, boards / 2.0), hired = g.ReceptionistHired ? 1 : 0;
            string Price(Building b) => g.CostOf(b) == 0 ? null : Currency.Format(g.CostOf(b));
            var next =
                boards == 0 ? ("Falta el tablón de misiones. El primero es gratis.", "There is no mission board. The first one is free.")
                : hired == 0 ? ("No hay recepcionista: contrata una y el mostrador deja de depender de ti.", "There is no receptionist: hire one and the counter stops depending on you.")
                : crystal <= tavern && crystal < 1 ? ($"Otro cristal de tasación ({Price(Building.AppraisalCrystal)}): sabrán mejor en qué se meten.", $"Another appraisal crystal ({Price(Building.AppraisalCrystal)}): they will know better what they are getting into.")
                : tavern < 1 ? ($"Más taberna ({Price(Building.Tavern)}): lo que gastan ahí vuelve a la caja.", $"More tavern ({Price(Building.Tavern)}): what they spend there comes back to the coffers.")
                : board < 1 ? ($"Un segundo tablón ({Price(Building.MissionBoard)}): la Corona paga mejor.", $"A second board ({Price(Building.MissionBoard)}): the Crown pays better.")
                : Keep;
            return Mark(InspectionArea.Hall, 100 * (0.3 * crystal + 0.25 * tavern + 0.2 * board + 0.25 * hired), new[]
            {
                ("Un salón serio. Me senté en tres sillas para comprobarlo.", "A serious hall. I sat on three chairs to make sure."),
                ("Funciona. Le falta algún mueble y le sobra eco.", "It works. It lacks some furniture and has echo to spare."),
                ("Grité mi nombre y el eco me contestó con otro.", "I shouted my name and the echo answered with another."),
            }, next);
        }

        static InspectionMark Coffers(Guild g)
        {
            int loans = g.Debt <= 0 ? 0 : (int)Math.Ceiling(g.Debt / (double)Math.Max(1, g.DebtPerLoan));
            double score = 40 + 60 * Math.Min(1.0, Math.Max(0, g.Copper) / (double)GoodCushion) - loans * LoanWeight;
            return Mark(InspectionArea.Coffers, score, new[]
            {
                ("La caja suena bien. La agité, por protocolo.", "The coffers sound healthy. I shook them, as protocol demands."),
                ("Alcanza para esta semana. No pregunté por la otra.", "Enough for this week. I did not ask about the next."),
                ("Abrí la caja y salió una polilla. Tenía cara de haber cobrado.", "I opened the coffers and a moth came out. It looked as if it had been paid."),
            },
            g.Debt > 0 ? ($"Se deben {Currency.Format(g.Debt)}. Cada préstamo pagado es una nota menos en mi libreta.", $"{Currency.Format(g.Debt)} is owed. Every loan paid back is one note less in my book.")
            : g.Copper < GoodCushion ? ($"Con {Currency.Format(GoodCushion)} en caja se aguanta un mal día. Faltan {Currency.Format(GoodCushion - Math.Max(0, g.Copper))}.", $"{Currency.Format(GoodCushion)} in the coffers carries you through a bad day. {Currency.Format(GoodCushion - Math.Max(0, g.Copper))} to go.")
            : Keep);
        }

        static InspectionMark Crown(Guild g)
        {
            double corruption = g.OverflowPressure / (double)DungeonOverflowTuning.MaxPressure;
            int next = g.Rank < Rank.S ? Guild.RankThresholds[(int)g.Rank + 1] : 0;
            return Mark(InspectionArea.Crown, 100 - 75 * corruption - (g.OverflowActive ? 25 : 0), new[]
            {
                ("Los caminos están tranquilos. Llegué con los dos zapatos.", "The roads are quiet. I arrived with both shoes."),
                ("Oí ruidos bajo tierra. Me dijeron que era mi estómago.", "I heard noises underground. They told me it was my stomach."),
                ("Algo me siguió desde el portón. Prefiero no describirlo.", "Something followed me from the gate. I would rather not describe it."),
            },
            g.OverflowActive ? ("Hay una horda en la puerta. Atiéndela a ella primero.", "There is a horde at the gate. See to it first.")
            : corruption >= 0.15 ? ($"La corrupción va por {g.OverflowPressure} de {DungeonOverflowTuning.MaxPressure}: limpia mazmorras antes de que venzan.", $"Corruption is at {g.OverflowPressure} of {DungeonOverflowTuning.MaxPressure}: clear dungeons before they expire.")
            : next > g.Reputation ? ($"Faltan {next - g.Reputation} de reputación para que el gremio sea de rango {g.Rank + 1}.", $"{next - g.Reputation} reputation to go before the guild is rank {g.Rank + 1}.")
            : Keep);
        }

        // How far they are within the rank the guild itself has: it asks more of a bigger guild.
        static InspectionMark Training(Guild g)
        {
            var all = Members(g);
            double top = Adventurer.MaxLevel(g.Rank);
            var able = all.FindAll(a => a.CanAscend);
            // The exam is taken by a group of the same rank: whoever has no one yet cannot take it.
            var ready = able.FindAll(a => able.Count(b => b.Rank == a.Rank) >= g.Ascension(a.Rank, "").MinParty);
            var green = all.OrderBy(a => a.Level).ThenBy(a => a.Experience).FirstOrDefault();
            return Mark(InspectionArea.Training, all.Count == 0 ? 0 : all.Average(a => Math.Min(1.0, a.Level / top)) * 100, new[]
            {
                ("Pedí una demostración. Todavía busco mi sombrero.", "I asked for a demonstration. I am still looking for my hat."),
                ("Saben por qué lado se agarra la espada. Casi todos.", "They know which end of the sword to hold. Nearly all of them."),
                ("Vi a alguien perder contra el muñeco de práctica. Hubo revancha. Perdió otra vez.", "I saw someone lose to the training dummy. There was a rematch. They lost again."),
            },
            ready.Count > 0 ? ($"{ready.Count} ya pueden dar el examen de ascenso, {ready[0].ShownName} para empezar.", $"{ready.Count} can take the ascension exam, {ready[0].ShownName} among them.")
            : able.Count > 0 ? ($"A {able[0].ShownName} le falta compañía para el examen: alguien más de rango {able[0].Rank} al tope de nivel.", $"{able[0].ShownName} needs company for the exam: somebody else of rank {able[0].Rank} at the top level.")
            : green != null && green.Level < top ? ($"{green.ShownName} es quien menos experiencia tiene (nivel {green.Level}): mejor si sale en grupo.", $"{green.ShownName} is the greenest (level {green.Level}): send them out with company.")
            : Keep);
        }
    }
}
