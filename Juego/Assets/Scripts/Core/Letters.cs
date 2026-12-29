using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core
{
    public enum LetterKind { Request, Note, Reply }

    public enum LetterState { Unread, Read, Accepted, Posted, Filled, Declined, Expired }

    public class Letter
    {
        public int Id;
        public LetterKind Kind;
        public LetterState State;
        public string FromName, FromTitle, ToName;
        public string Subject, Body;
        public string ResourceId;
        public int Count;
        public int Offer;
        public int ArrivalDay, DueDay;
        public int MissionLink;     // Mission.MissionId (0 = none)
        public int AdventurerIndex = -1;
        public string AdventurerName;
    }

    public class PendingLetterReply
    {
        public int DeliverDay;
        public string FromName, FromTitle, ToName;
        public string Subject, Body;
        public int AdventurerIndex = -1;
        public string AdventurerName;
    }

    public static class LetterTuning
    {
        public const double DailyRequestChance = 0.5;
        public const int MaxUnreadRequests = 4;
        public const int MaxAccepted = 3;
        public const int MinArrivalDay = 2;
        public const int DueDays = 6;
        public const int MinCount = 5;
        public const int MaxCountBase = 20;
        public const int CountPerGuildRank = 2;
        public const int MaxCountCap = 30;
        public const double OfferMultiplier = 1.8;
        public const int OfferRounding = 5;
        public const double MaxPayShare = 0.85;
        public const int NoteCooldownDays = 3;
        public const int MaxGift = 50;
        public const int SaludoRelation = 1;
        public const int RegaloRelation = 2;
        public const int FilledReputation = 5;

        public const string NoteKindGreeting = "saludo";
        public const string NoteKindOfferErrand = "ofrecer_encargo";
        public const string NoteKindGift = "regalo";

        public static readonly string[] Requestable =
        {
            Guild.WoodId,
            Guild.StoneId,
            ErrandBoardTuning.HerbsResourceId,
            "cuero",
            ErrandBoardTuning.WoolResourceId,
            "pez_rio",
            Crafting.CopperOreId,
        };

        internal readonly struct SenderEntry
        {
            public readonly string Name;
            public readonly string Title;
            public SenderEntry(string name, string title) { Name = name; Title = title; }
        }

        internal static readonly SenderEntry[] Senders =
        {
            new SenderEntry("Lady Ashwell", "la noble"),
            new SenderEntry("Maese Corwin", "el herrero"),
            new SenderEntry("Doña Marta", "la posadera"),
            new SenderEntry("Boticario Eldrin", "el alquimista"),
            new SenderEntry("Cofradía de Mercaderes", "el consorcio comercial"),
            new SenderEntry("Don Esteban", "el constructor"),
            new SenderEntry("Soraya Valdés", "la tejedora"),
            new SenderEntry("Curtidor Bermúdez", "el curtidor"),
            new SenderEntry("Capataz Halvor", "el maestro de obras"),
            new SenderEntry("Hermana Clara", "la sanadora"),
            new SenderEntry("Tabernero Roldán", "el tabernero"),
            new SenderEntry("Escriba Aurelio", "el cronista real"),
        };

        public static int ComputeOffer(int count, int unitValue)
        {
            double raw = Math.Ceiling(Math.Max(1, count) * Math.Max(1, unitValue) * OfferMultiplier);
            int rounded = (int)Math.Round(raw / OfferRounding, MidpointRounding.AwayFromZero) * OfferRounding;
            return Math.Max(OfferRounding, rounded);
        }

        public static int MaxPayForOffer(int offer) =>
            offer <= 0 ? 0 : (int)Math.Floor(offer * MaxPayShare);
    }

    public partial class Guild
    {
        public readonly List<Letter> Letters = new List<Letter>();
        public readonly List<PendingLetterReply> PendingReplies = new List<PendingLetterReply>();
        public int NextLetterId = 1;

        int AllocateLetterId()
        {
            if (NextLetterId <= 0) NextLetterId = 1;
            return NextLetterId++;
        }

        public Letter FindLetter(int id)
        {
            for (int i = 0; i < Letters.Count; i++)
                if (Letters[i] != null && Letters[i].Id == id)
                    return Letters[i];
            return null;
        }

        public int PendingRequestCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Letters.Count; i++)
                {
                    var l = Letters[i];
                    if (l != null && l.Kind == LetterKind.Request && IsPendingLetterState(l.State))
                        count++;
                }
                return count;
            }
        }

        public int AcceptedLetterCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Letters.Count; i++)
                {
                    var l = Letters[i];
                    if (l != null && l.Kind == LetterKind.Request
                        && (l.State == LetterState.Accepted || l.State == LetterState.Posted))
                        count++;
                }
                return count;
            }
        }

        static bool IsPendingLetterState(LetterState state) =>
            state == LetterState.Unread || state == LetterState.Read
            || state == LetterState.Accepted || state == LetterState.Posted;

        public void RollDailyLetters(Random rng)
        {
            if (rng == null || Day < LetterTuning.MinArrivalDay || Story == null || AdventurerMode) // no Boss to open them
                return;
            if (PendingRequestCount >= LetterTuning.MaxUnreadRequests)
                return;
            if (rng.NextDouble() >= LetterTuning.DailyRequestChance)
                return;

            var available = new List<Resource>(LetterTuning.Requestable.Length);
            for (int i = 0; i < LetterTuning.Requestable.Length; i++)
            {
                var r = Story.FindResource(LetterTuning.Requestable[i]);
                if (r != null)
                    available.Add(r);
            }
            if (available.Count == 0)
                return;

            var resource = available[rng.Next(available.Count)];
            var sender = LetterTuning.Senders[rng.Next(LetterTuning.Senders.Length)];

            int rankBonus = (int)Rank * LetterTuning.CountPerGuildRank;
            int minCount = Math.Min(LetterTuning.MaxCountCap, LetterTuning.MinCount + rankBonus);
            int maxCount = Math.Min(LetterTuning.MaxCountCap, LetterTuning.MaxCountBase + rankBonus);
            int count = rng.Next(minCount, maxCount + 1);
            int offer = LetterTuning.ComputeOffer(count, resource.Price);
            int dueDay = Day + LetterTuning.DueDays;

            var (subject, body) = ComposeRequestText(resource, count, offer, dueDay, rng);
            Letters.Add(new Letter
            {
                Id = AllocateLetterId(),
                Kind = LetterKind.Request,
                State = LetterState.Unread,
                FromName = sender.Name,
                FromTitle = sender.Title,
                ToName = LetterRecipientName(),
                Subject = subject,
                Body = body,
                ResourceId = resource.Id,
                Count = count,
                Offer = offer,
                ArrivalDay = Day,
                DueDay = dueDay,
                MissionLink = 0,
                AdventurerIndex = -1,
            });
        }

        public bool ReadLetter(int id)
        {
            var letter = FindLetter(id);
            if (letter == null || letter.State != LetterState.Unread)
                return false;
            letter.State = LetterState.Read;
            return true;
        }

        public string AcceptLetterBlocker(int id)
        {
            var letter = FindLetter(id);
            if (letter == null)
                return "Esa carta no existe.";
            if (letter.Kind != LetterKind.Request)
                return "Solo se pueden aceptar cartas de pedido.";
            if (letter.State != LetterState.Unread && letter.State != LetterState.Read)
                return "Esa carta ya fue tramitada o venció.";
            if (AcceptedLetterCount >= LetterTuning.MaxAccepted)
                return $"Ya hay {LetterTuning.MaxAccepted} cartas aceptadas o publicadas al mismo tiempo.";
            return null;
        }

        public bool AcceptLetter(int id)
        {
            if (AcceptLetterBlocker(id) != null)
                return false;
            FindLetter(id).State = LetterState.Accepted;
            return true;
        }

        public bool DeclineLetter(int id)
        {
            var letter = FindLetter(id);
            if (letter == null || letter.Kind != LetterKind.Request)
                return false;
            if (letter.State == LetterState.Unread || letter.State == LetterState.Read || letter.State == LetterState.Accepted)
            {
                letter.State = LetterState.Declined;
                return true;
            }
            if (letter.State == LetterState.Posted)
            {
                var linked = FindCustomMissionById(letter.MissionLink);
                if (linked != null && !CancelCustomErrand(linked))
                    return false;
                letter.State = LetterState.Declined;
                return true;
            }
            return false;
        }

        public string PostLetterErrandBlocker(int id, string templateId, Rank rank, int reward, int minParty = 1)
        {
            var letter = FindLetter(id);
            if (letter == null)
                return "Esa carta no existe.";
            if (letter.Kind != LetterKind.Request || letter.State != LetterState.Accepted)
                return "La carta debe estar aceptada para publicar un encargo.";

            var allowedTemplates = CustomErrandCatalog.DeliveryTemplatesFor(letter.ResourceId);
            bool templateMatches = false;
            for (int i = 0; i < allowedTemplates.Count; i++)
                if (string.Equals(allowedTemplates[i], templateId, StringComparison.Ordinal))
                {
                    templateMatches = true;
                    break;
                }
            if (!templateMatches)
                return "Esa plantilla no entrega el recurso solicitado en la carta.";

            int maxReward = LetterTuning.MaxPayForOffer(letter.Offer);
            if (reward > maxReward)
                return $"La paga no puede superar {maxReward} de cobre (margen del gremio).";

            return CustomErrandBlocker(templateId, rank, reward, minParty, letter.Count);
        }

        public Mission PostLetterErrand(int id, string templateId, Rank rank, int reward, int minParty = 1)
        {
            if (PostLetterErrandBlocker(id, templateId, rank, reward, minParty) != null)
                return null;

            var letter = FindLetter(id);
            var mission = CreateCustomErrand(templateId, rank, reward, minParty, itemCount: letter.Count, resourceId: letter.ResourceId);
            if (mission == null)
                return null;

            mission.DeliverToGuild = true;
            mission.LetterId = letter.Id;
            letter.State = LetterState.Posted;
            letter.MissionLink = mission.MissionId;
            return mission;
        }

        public string FulfillLetterBlocker(int id)
        {
            var letter = FindLetter(id);
            if (letter == null)
                return "Esa carta no existe.";
            if (letter.Kind != LetterKind.Request || (letter.State != LetterState.Accepted && letter.State != LetterState.Posted))
                return "La carta debe estar aceptada o publicada para entregarla.";
            int have = Stock.TryGetValue(letter.ResourceId, out int stock) ? stock : 0;
            if (have < letter.Count)
                return $"No alcanza el almacén: tienes {have} y se requieren {letter.Count}.";
            if (letter.State == LetterState.Posted)
            {
                var linked = FindCustomMissionById(letter.MissionLink);
                if (linked != null && (Reserved.Contains(linked) || IsMissionTakenByAway(linked)))
                    return "El encargo publicado ya está en marcha; espera a que vuelva el grupo.";
            }
            return null;
        }

        public bool FulfillLetter(int id)
        {
            if (FulfillLetterBlocker(id) != null)
                return false;

            var letter = FindLetter(id);
            // The posted errand is no longer needed: off the board, its escrow back, so the delivery is not paid twice.
            if (letter.State == LetterState.Posted)
            {
                var linked = FindCustomMissionById(letter.MissionLink);
                if (linked != null && !CancelCustomErrand(linked))
                    return false;
            }
            TakeStock(letter.ResourceId, letter.Count);
            Copper += letter.Offer;
            letter.State = LetterState.Filled;
            Earn(LetterTuning.FilledReputation);

            string itemText = DescribeResourceCount(letter.ResourceId, letter.Count);
            PendingReplies.Add(new PendingLetterReply
            {
                DeliverDay = Day + 1,
                FromName = letter.FromName,
                FromTitle = letter.FromTitle,
                ToName = LetterRecipientName(),
                Subject = $"Gracias por la entrega ({itemText})",
                Body = $"Gracias por cumplir a tiempo con los {itemText}. El pago de {letter.Offer} de cobre ya quedó saldado y nuestra casa recuerda su palabra.",
                AdventurerIndex = -1,
            });
            return true;
        }

        public string SendNote(Adventurer to, string kind, int copperGift = 0)
        {
            if (to == null || to == PlayerAdventurer)
                return "No hay un aventurero válido al que escribirle.";
            if (!to.Met)
                return "Aún no conoces en persona a ese aventurero.";
            if (to.LastNoteDay >= 0 && Day - to.LastNoteDay < LetterTuning.NoteCooldownDays)
            {
                int wait = LetterTuning.NoteCooldownDays - (Day - to.LastNoteDay);
                return $"Ya enviaste una nota hace poco; espera {SpanishText.Count(wait, "día", "días")}.";
            }
            if (copperGift < 0)
                return "El regalo de cobre no puede ser negativo.";

            bool isGreeting = string.Equals(kind, LetterTuning.NoteKindGreeting, StringComparison.Ordinal);
            bool isOffer = string.Equals(kind, LetterTuning.NoteKindOfferErrand, StringComparison.Ordinal);
            bool isGift = string.Equals(kind, LetterTuning.NoteKindGift, StringComparison.Ordinal);
            if (!isGreeting && !isOffer && !isGift)
                return "Tipo de nota no reconocido.";

            if (isGift)
            {
                if (copperGift > LetterTuning.MaxGift)
                    return $"El regalo no puede superar {LetterTuning.MaxGift} de cobre.";
                if (copperGift > Copper)
                    return $"No hay suficiente cobre en el gremio (disponible: {Copper}, necesario: {copperGift}).";
            }

            string senderName = PlayerSenderName();
            string advShown = string.IsNullOrEmpty(to.ShownName) ? to.Name : to.ShownName;
            int advIndex = Adventurers.IndexOf(to);
            to.LastNoteDay = Day;

            if (isGreeting)
            {
                AdjustPlayerRelation(to, LetterTuning.SaludoRelation);
            }
            else if (isGift)
            {
                if (copperGift > 0)
                {
                    Copper -= copperGift;
                    to.Copper += copperGift;
                }
                AdjustPlayerRelation(to, LetterTuning.RegaloRelation);
            }

            var (noteSubject, noteBody, replySubject, replyBody) = ComposeNoteTexts(kind, advShown, copperGift);
            Letters.Add(new Letter
            {
                Id = AllocateLetterId(),
                Kind = LetterKind.Note,
                State = LetterState.Read,
                FromName = senderName,
                FromTitle = AdventurerMode ? "recepción" : "Jefe del Gremio",
                ToName = advShown,
                Subject = noteSubject,
                Body = noteBody,
                Offer = isGift ? copperGift : 0,
                ArrivalDay = Day,
                DueDay = Day,
                AdventurerIndex = advIndex,
                AdventurerName = to.Name,
            });

            PendingReplies.Add(new PendingLetterReply
            {
                DeliverDay = Day + 1,
                FromName = advShown,
                FromTitle = "aventurero del gremio",
                ToName = senderName,
                Subject = replySubject,
                Body = replyBody,
                AdventurerIndex = advIndex,
                AdventurerName = to.Name,
            });

            return null;
        }

        internal void ExpireLetters()
        {
            for (int i = 0; i < Letters.Count; i++)
            {
                var l = Letters[i];
                if (l == null || l.Kind != LetterKind.Request) continue;
                if (!IsPendingLetterState(l.State) || Day <= l.DueDay) continue;

                if (l.State == LetterState.Posted && l.MissionLink > 0)
                {
                    var mission = FindCustomMissionById(l.MissionLink);
                    if (mission != null)
                        CancelCustomErrand(mission); // an away party keeps its escrow until it settles
                }
                l.State = LetterState.Expired;
            }
            // A paper that was at the counter when its letter ran out went back to the board for nobody, with its escrow held.
            foreach (var m in Board.FindAll(m => m != null && m.Custom && m.LetterId > 0 && FindLetter(m.LetterId)?.State != LetterState.Posted))
                CancelCustomErrand(m);
        }

        internal void DeliverPendingReplies()
        {
            for (int i = 0; i < PendingReplies.Count; i++)
            {
                var p = PendingReplies[i];
                if (p == null || p.DeliverDay > Day) continue;
                Letters.Add(new Letter
                {
                    Id = AllocateLetterId(),
                    Kind = LetterKind.Reply,
                    State = LetterState.Unread,
                    FromName = p.FromName,
                    FromTitle = p.FromTitle,
                    ToName = p.ToName,
                    Subject = p.Subject,
                    Body = p.Body,
                    ArrivalDay = Day,
                    DueDay = Day,
                    AdventurerIndex = p.AdventurerIndex,
                    AdventurerName = p.AdventurerName,
                });
                PendingReplies.RemoveAt(i);
                i--;
            }
        }

        void AdjustPlayerRelation(Adventurer a, int delta)
        {
            if (PlayerAdventurer is Adventurer me)
                SetAffinity(me, a, Affinity(me, a) + delta);
            else
                AddBossRelation(a, delta);
            LearnRealName(a);
        }

        string LetterRecipientName() =>
            string.IsNullOrEmpty(Name) ? "Jefe del Gremio" : $"Jefe de {Name}";

        string PlayerSenderName() =>
            !string.IsNullOrEmpty(PlayerShownName) ? PlayerShownName : LetterRecipientName();

        string DescribeResourceCount(string resourceId, int count)
        {
            var r = Story?.FindResource(resourceId);
            if (r == null) return $"{count} unidades";
            return $"{count} {(count == 1 ? r.Unit : r.Units)}";
        }

        static (string subject, string body) ComposeRequestText(Resource r, int count, int offer, int dueDay, Random rng)
        {
            string qty = $"{count} {(count == 1 ? r.Unit : r.Units)}";
            int variant = rng.Next(3);
            if (r.Id == WoodId || r.Id == StoneId)
            {
                string[] bodies =
                {
                    $"Necesitamos {qty} antes del día {dueDay} para apuntalar las obras. Pagamos {offer} de cobre al entregar el lote completo.",
                    $"La cuadrilla se quedó sin material y busca {qty}. Ofrecemos {offer} de cobre si llega antes de terminar el día {dueDay}.",
                    $"Solicitamos al gremio reunir {qty} para reparaciones urgentes. La paga acordada es de {offer} de cobre hasta el día {dueDay}.",
                };
                return ($"Pedido de obra: {qty}", bodies[variant]);
            }
            if (r.Id == ErrandBoardTuning.HerbsResourceId)
            {
                string[] bodies =
                {
                    $"Los enfermos aumentan y urgen {qty} frescas para preparar infusiones. Ofrezco {offer} de cobre hasta el día {dueDay}.",
                    $"La botica necesita reponer {qty} esta semana. Pagaremos {offer} de cobre si la entrega entra antes del día {dueDay}.",
                    $"Requiero {qty} seleccionadas para ungüentos y cataplasmas. Entrego {offer} de cobre al gremio antes del día {dueDay}.",
                };
                return ($"Encargo de botica: {qty}", bodies[variant]);
            }
            if (r.Id == "cuero" || r.Id == ErrandBoardTuning.WoolResourceId)
            {
                string[] bodies =
                {
                    $"El taller está parado por falta de materia prima: pedimos {qty} antes del día {dueDay} por {offer} de cobre.",
                    $"Para cerrar los encargos de la feria nos faltan {qty}. Abonamos {offer} de cobre al recibirlo hasta el día {dueDay}.",
                    $"Compramos al gremio {qty} de buena calidad por {offer} de cobre. El plazo vence el día {dueDay}.",
                };
                return ($"Suministro de taller: {qty}", bodies[variant]);
            }
            string[] generalBodies =
            {
                $"Solicito abastecer nuestro depósito con {qty} antes del día {dueDay}. Ofrecemos {offer} de cobre por la entrega completa.",
                $"Necesitamos con urgencia {qty} para cubrir la demanda de la comarca. Pagamos {offer} de cobre hasta el día {dueDay}.",
                $"Encargamos al gremio conseguir {qty}. Al completar el envío entregaremos {offer} de cobre; fecha límite: día {dueDay}.",
            };
            return ($"Pedido comercial: {qty}", generalBodies[variant]);
        }

        static (string noteSubject, string noteBody, string replySubject, string replyBody) ComposeNoteTexts(string kind, string advName, int copperGift)
        {
            if (kind == LetterTuning.NoteKindGreeting)
            {
                return (
                    $"Saludo para {advName}",
                    $"Te envío un saludo cordial desde el gremio, {advName}.",
                    $"Respuesta de {advName}",
                    $"Gracias por el saludo y por acordarte de mí, {advName} agradece el gesto."
                );
            }
            if (kind == LetterTuning.NoteKindOfferErrand)
            {
                return (
                    $"Aviso de encargo para {advName}",
                    $"Tenemos trabajo preparado en el tablón por si quieres tomarlo, {advName}.",
                    $"Sobre el encargo ({advName})",
                    $"Recibí tu aviso sobre el encargo. Pasaré por el mostrador en cuanto pueda; firma {advName}."
                );
            }
            return (
                $"Obsequio para {advName}",
                $"Acepta este pequeño incentivo de {copperGift} de cobre por tu labor en el gremio, {advName}.",
                $"Agradecimiento de {advName}",
                copperGift > 0
                    ? $"Muchas gracias por los {copperGift} de cobre, {advName} lo tendrá muy presente."
                    : $"Muchas gracias por la atención y las palabras de aliento, {advName} te lo agradece."
            );
        }
    }
}
