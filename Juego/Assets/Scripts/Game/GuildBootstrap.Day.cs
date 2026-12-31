using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// The guild's day: the clock and the Crown's contracts each morning (rules in Guild.Day.cs), the light of each phase, and the
// receptionist who answers party requests while the Boss is away from the counter. H changes her policy, J dismisses or
// rehires her.
public partial class GuildBootstrap
{
    static readonly string[] PhaseNames = { "mañana", "día", "tarde", "noche" }; // DayPhase order
    static readonly string[] PolicyNames = { "prudente", "confiada", "solo el Jefe" }; // ReceptionPolicy order
    static readonly string[] PolicyRules =
    {
        "aprueba si estima dificultad baja o media y nadie está por debajo del rango de la mazmorra",
        "aprueba salvo que estime dificultad alta y alguien esté por debajo del rango",
        "no aprueba nada: guarda cada solicitud para el Jefe",
    };

    static string PhaseName(DayPhase p) => Loc.IsEnglish
        ? p switch
        {
            DayPhase.Morning => "morning",
            DayPhase.Day => "day",
            DayPhase.Evening => "evening",
            DayPhase.Night => "night",
            _ => "",
        }
        : PhaseNames[(int)p];

    static string PolicyName(ReceptionPolicy p) => Loc.IsEnglish
        ? p switch
        {
            ReceptionPolicy.Cautious => "cautious",
            ReceptionPolicy.Trusting => "trusting",
            ReceptionPolicy.BossOnly => "Guildmaster only",
            _ => "",
        }
        : PolicyNames[(int)p];

    static string PolicyRule(ReceptionPolicy p) => Loc.IsEnglish
        ? p switch
        {
            ReceptionPolicy.Cautious => "approves low/medium risk contracts when no one is below dungeon rank",
            ReceptionPolicy.Trusting => "approves unless both high risk and someone is under-ranked",
            _ => "approves nothing — holds every request for the Guildmaster",
        }
        : PolicyRules[(int)p];

    static readonly string[] ReceptionistTierNamesEn = { "Apprentice", "Journeyman", "Veteran", "Master" };

    // Display names of the contracts (saved with them). The old endless board used the same ones.
    static string ContractName(Rank tier, bool dungeon, bool night = false) => night
        ? (dungeon ? $"Mazmorra nocturna de rango {tier}" : $"Cacería nocturna de rango {tier}")
        : dungeon ? $"Limpiar mazmorra de rango {tier}" : $"Encargo de rango {tier}";

    static string GatherName(string resourceId) => resourceId == Guild.WoodId ? "Recolectar madera" : "Recolectar piedra";
    static string ForestTripName(string resourceId) => resourceId switch
    {
        Guild.WoodId => "Ir al bosque por madera",
        NeedsTuning.WheatId => "Ir a las granjas por trigo",
        _ => "Ir al bosque por piedra",
    };

    int bloodMoonWarnedDay, bloodMoonStartedDay;
    Weather? lastWeather;

    void AdvanceDay(float seconds, Mission keep = null)
    {
        Mission keepMission = keep ?? (party.Count > 0 ? partyMission : BossMissionRequest?.Mission ?? FirstProcessingMissionRequest()?.Mission ?? PreparedOuting?.Mission);
        int maxLetterIdBefore = 0;
        if (guild.Letters != null)
            for (int i = 0; i < guild.Letters.Count; i++)
                if (guild.Letters[i].Id > maxLetterIdBefore) maxLetterIdBefore = guild.Letters[i].Id;
        var rankBefore = guild.Rank;
        var dawn = guild.Advance(seconds, rng, ContractName, keepMission, GatherName);
        LogSuppliesArrived();
        if (guild.Letters != null)
        {
            for (int i = 0; i < guild.Letters.Count; i++)
            {
                var letter = guild.Letters[i];
                if (letter.Id > maxLetterIdBefore && letter.Kind == LetterKind.Request && letter.State == LetterState.Unread)
                    ShowFloatingNote($"Llegó una carta de {letter.FromName}");
            }
            RefreshMailbox();
        }
        TellRivalNews();
        if (guild.Rank > rankBefore) Promote(); // a duel won at dawn can be the reputation that was missing
        if (dawn != null && dawn.Left.Count > 0) HandleDawnDepartures(dawn.Left);
        if (dawn != null) HandleLoyalStays(dawn.StayedLoyal);
        if (dawn != null && ScarRules.FadeBruises(guild.PlayerLook, guild.Day)) SpawnPlayerBody(); // fight bruises last ScarRules.BruiseDays
        if (dawn != null)
        {
            int dummies = 0;
            for (int i = 0; i < placed.Count && dummies < 3; i++)
                if (Catalog[placed[i].entry].model == FurnitureType.TrainingDummy && placed[i].piece) dummies++;
            if (dummies > 0)
            {
                int xp = dummies * 15;
                for (int i = 0; i < guild.Adventurers.Count; i++)
                    guild.Adventurers[i].GainExperience(xp);
            }
        }
        if (!ArrivalsOnHold && (guild.Capacity > lastCapacity || guild.NpcArrivalDue))
        {
            if (staggerArrivals)
            {
                if (Time.unscaledTime >= nextStaggeredArrivalAt)
                {
                    SummonUpToCapacity(maxBatch: 1);
                    RefreshTown();
                    nextStaggeredArrivalAt = Time.unscaledTime + StaggeredArrivalInterval;
                    if (!guild.NpcArrivalDue) staggerArrivals = false;
                }
            }
            else
            {
                SummonUpToCapacity();
                RefreshTown(); // the newcomer gets its tent pitch at once, not at the next town check
            }
        }
        if (dawn != null)
        {
            if (PreparedOuting != null && (!IsMissionActive(PreparedOuting.Mission) || !IsMissionTimeOpen(PreparedOuting.Mission)))
            {
                var preparedMission = PreparedOuting.Mission;
                ReleasePreparedEscorts();
                PreparedOuting = null;
                ReturnMissionToBoard(preparedMission);
                Log("La misión preparada cerró al amanecer");
            }
            int dungeons = dawn.Posted.Count(m => m.IsDungeon), night = dawn.Posted.Count(m => m.Night);
            string line = $"Amanece el día {dawn.Day}: la Corona trae {SpanishText.Count(dawn.Posted.Count, "contrato", "contratos")} ({SpanishText.Count(dawn.Posted.Count - dungeons, "encargo", "encargos")}, {SpanishText.Count(dungeons, "mazmorra", "mazmorras")}; {SpanishText.Count(night, "nocturno", "nocturnos")})";
            if (dawn.Expired > 0) line += $" · vencieron {dawn.Expired} sin cumplir ({dawn.Reputation} de reputación)";
            if (dawn.MerchantUnits > 0) line += $" · el mercader ambulante les compró a los aventureros {SpanishText.Count(dawn.MerchantUnits, "recurso", "recursos")} por {Currency.Format(dawn.MerchantPaid)}";
            if (dawn.Crafted > 0) line += $" · las tiendas fabricaron {SpanishText.Count(dawn.Crafted, "producto", "productos")}";
            if (dawn.Recycled > 0) line += $" · la herrería fundió {dawn.Recycled} {(dawn.Recycled == 1 ? "arma" : "armas")}";
            if (dawn.Rent > 0) line += $" · alquiler de las tiendas: {Currency.Format(dawn.Rent)}";
            if (dawn.BossSalary > 0) line += $" · la Corona te pagó tu sueldo: {Currency.Format(dawn.BossSalary)}";
            Log(line);
            if (dawn.InvasionBreached)
                Log(Loc.T($"Nadie salió a las puertas: la horda saqueó el pueblo ({DungeonOverflowTuning.BreachReputationPenalty} de reputación, hasta {Currency.Format(DungeonOverflowTuning.BreachRepairCost)} en reparaciones)",
                          $"Nobody met the horde: it sacked the town ({DungeonOverflowTuning.BreachReputationPenalty} reputation, up to {Currency.Format(DungeonOverflowTuning.BreachRepairCost)} in repairs)"));
            if (dawn.InvasionStarted)
                Log(Loc.T("¡La corrupción de las mazmorras descuidadas trae una horda a las puertas! Hay que enfrentarla antes del próximo amanecer",
                          "Corruption from neglected dungeons brings a horde to the gate! It must be met before the next dawn"));
            if (dawn.OrderFilled != null)
                Log(OrderFilledLine);
            if (dawn.OrderExpired != null)
                Log("El pedido de la Corona venció");
            if (dawn.OrderStarted != null && guild.ActiveCrownOrder is PriceEvent order)
            {
                string units = guild.Story.FindResource(dawn.OrderStarted)?.Units ?? dawn.OrderStarted;
                string mult = order.Multiplier.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
                Log($"La Corona pide {order.Wanted} {units} en {order.EndDay - dawn.Day} días: se pagan ×{mult}");
            }
            if (dawn.NewSeason && dawn.Day > 1) Log($"Empieza {DisplayText.Of(guild.Season)} del año {guild.Year}");
            if (!AdventurerMode && Inspection.VisitsOn(dawn.Day))
                Log(Loc.T("Pasó el inspector de la Corona y dejó su informe (F11)", "The Crown's inspector came by and left his report (F11)"));
            LogBuilt();
            foreach (var site in dawn.SitesBuilt)
            {
                string label = site.Kind == GuildSiteKind.Fair && site.Level > 1
                    ? $"{SiteKindName(site.Kind)} (nivel {site.Level})"
                    : SiteKindName(site.Kind);
                Log($"Terminó la obra: {label} en el solar {site.SiteId + 1}", LogTab.Town);
                townMapDirty = true;
            }
            SyncReceptionistWindows();
            if (Paper.Print(dawn.Day - 1)) Log(Loc.T("Salió La Gaceta del Gremio (P para leerla)", "The Guild Gazette is out (P to read it)"));
            RefreshBoards();
            AwardTitles();
            Save();
        }
        else
        {
            if (guild.LastPosted.Count > 0)
            {
                int postedCount = guild.LastPosted.Count;
                Log(postedCount == 1
                    ? "Llega 1 contrato nuevo al tablón"
                    : $"Llegan {postedCount} contratos nuevos al tablón");
                RefreshBoards();
            }
            if (guild.BuiltPending.Count > 0)
            {
                LogBuilt();
                SaveSoon();
            }
        }
        if (guild.BloodMoonToday)
        {
            if (bloodMoonWarnedDay != guild.Day && guild.DayTime >= Guild.TimeAt(CalendarRules.BloodMoonWarnHour))
            {
                bloodMoonWarnedDay = guild.Day;
                Log("La luna sale roja esta noche: las mazmorras serán más duras y pagarán más");
            }
            if (bloodMoonStartedDay != guild.Day && guild.IsBloodMoon)
            {
                bloodMoonStartedDay = guild.Day;
                Log("Sale la Luna de Sangre");
            }
        }
        UpdateNightWatch();
        Weather now = guild.Weather;
        if (lastWeather != now)
        {
            if (now == Weather.DarkClouds) Log("Se juntan nubes negras: puede llover");
            else if (now == Weather.Rain) Log("Empieza a llover");
            else if (now == Weather.Storm) Log("Se larga una tormenta");
            else if (lastWeather == Weather.Rain || lastWeather == Weather.Storm) Log("Deja de llover");
            else if (dawn == null && lastWeather == Weather.DarkClouds) Log("Las nubes negras se van sin llover");
            lastWeather = now;
        }
    }

    void HandleDawnDepartures(IReadOnlyList<Adventurer> left)
    {
        if (left == null || left.Count == 0) return;
        var allNpcs = NpcsThisFrame();
        for (int i = 0; i < left.Count; i++)
        {
            var a = left[i];
            if (a == null) continue;
            var npc = System.Array.Find(allNpcs, n => n && n.Data == a);
            if (npc) RemoveAdventurerNpc(a, npc, depositWeapons: false, walkOut: false, alreadyRemovedFromGuild: false); // whatever contract they were on comes back
            TellViewer(a, "deja el gremio: no es feliz aquí"); // happiness at 0 (Core logs it)
        }
        RefreshTown();
    }

    string CalendarLine() => Loc.IsEnglish
        ? $"{DisplayText.DateIn(guild.DayOfMonth, guild.Season)}, Year {guild.Year} · {DisplayText.Weekday(guild.Weekday)} · {Clock(guild.Hour)} ({PhaseName(guild.Phase)}) · {DisplayText.Of(guild.Weather)}"
          + (guild.IsBloodMoon ? " <color=#ff4d4d>· Blood Moon</color>" : "")
        : $"{DisplayText.DateIn(guild.DayOfMonth, guild.Season)}, año {guild.Year} · {DisplayText.Weekday(guild.Weekday)} · {Clock(guild.Hour)} ({PhaseNames[(int)guild.Phase]}) · {DisplayText.Of(guild.Weather)}"
          + (guild.IsBloodMoon ? " <color=#ff4d4d>· Luna de Sangre</color>" : "");

    static string Clock(double hour) => $"{(int)hour:00}:{(int)(hour * 60) % 60:00}"; // "14:05"

    // ---------- The receptionist ----------

    const int ReceptionistSeed = 1777;
    const int MaxReceptionistSlots = Guild.MaxReceptionistTierCap + 1;
    static readonly string[] ReceptionistTierNames = { "Aprendiz", "Oficial", "Veterana", "Maestra" };
    static readonly string[] ReceptionistProcessLines =
    {
        "A ver ese contrato...",
        "Un momento, reviso el registro...",
        "Ya casi...",
    };
    const float ReceptionistMidBubbleFraction = 0.45f;
    const float ReceptionistLateBubbleFraction = 0.8f;
    const float ReceptionistBubbleSeconds = 3.5f;
    const float ReceptionistBarWidth = 84f;
    const float ReceptionistBarHeight = 8f;
    const float ReceptionistBarGap = 6f;
    const float ReceptionistBarBorder = 1f;
    const float ReceptionistBubbleBarGap = 4f;
    static readonly Color ReceptionistBarBgColor = new Color(0.08f, 0.06f, 0.04f, 0.85f);
    static readonly Color ReceptionistBarFillColor = new Color(0.92f, 0.74f, 0.28f, 0.95f);

    readonly AdventurerFigure[] receptionists = new AdventurerFigure[MaxReceptionistSlots];
    readonly int[] receptionistFigureSeeds = new int[MaxReceptionistSlots];
    readonly ReceptionistShift[] activeReceptionistShifts = new ReceptionistShift[MaxReceptionistSlots];
    readonly string[] receptionistBubbleTexts = new string[MaxReceptionistSlots];
    readonly float[] receptionistBubbleUntils = new float[MaxReceptionistSlots];
    static Texture2D receptionistBarBgTex, receptionistBarFillTex;

    static string ReceptionistTierName(int tier)
    {
        var names = Loc.IsEnglish ? ReceptionistTierNamesEn : ReceptionistTierNames;
        return tier >= 0 && tier < names.Length ? names[tier] : names[0];
    }

    int MaxWindowCount() => guild == null ? 0 : Mathf.Min(guild.MaxWindows, GuildHall.WindowCapacity);
    int ActiveWindowCount() => guild == null ? 0 : Mathf.Min(guild.Receptionists.Count, MaxWindowCount());

    void CreateReceptionists()
    {
        for (int i = 0; i < MaxReceptionistSlots; i++)
        {
            receptionistFigureSeeds[i] = -1;
            activeReceptionistShifts[i] = null;
            receptionistBubbleTexts[i] = null;
            receptionistBubbleUntils[i] = 0f;
        }
        SyncReceptionistWindows();
    }

    static AdventurerFigure SpawnReceptionistFigure(int index, int seed, Vector3 spot)
    {
        string goName = index == 0 ? "Recepcionista" : $"Recepcionista {index + 1}";
        var go = new GameObject(goName);
        go.transform.position = spot;
        var figure = AdventurerFigure.CreateStaff(go.transform, Attire.Receptionist, seed, "Recepcionista");
        var place = CrowdMember.Add(go);
        place.Body.Fixed = true; // she stands behind her window: the others go round her
        place.Presence = () => figure && figure.Visible;
        figure.FaceNow(GuildHall.CounterYaw + 180f);
        return figure;
    }

    void ShowReceptionistBubble(int windowIndex, string line, float duration = ReceptionistBubbleSeconds)
    {
        if (windowIndex < 0 || windowIndex >= MaxReceptionistSlots || string.IsNullOrEmpty(line)) return;
        receptionistBubbleTexts[windowIndex] = line;
        receptionistBubbleUntils[windowIndex] = Time.time + duration;
    }

    void ClearAllReceptionistBubbles()
    {
        for (int i = 0; i < MaxReceptionistSlots; i++)
        {
            receptionistBubbleTexts[i] = null;
            receptionistBubbleUntils[i] = 0f;
        }
    }

    void ResetReceptionistState()
    {
        for (int i = 0; i < MaxReceptionistSlots; i++)
        {
            if (receptionists[i])
            {
                receptionists[i].gameObject.name = "";
                receptionists[i].gameObject.SetActive(false);
                Destroy(receptionists[i].gameObject);
                receptionists[i] = null;
            }
            receptionistFigureSeeds[i] = -1;
            activeReceptionistShifts[i] = null;
        }
        ClearAllReceptionistBubbles();
    }

    CounterRequest ActiveProcessingRequest(int windowIndex)
    {
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (r.State == CounterRequestState.Processing && r.WindowIndex == windowIndex)
                return r;
        }
        return null;
    }

    CounterRequest FirstProcessingMissionRequest()
    {
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (IsMissionRequest(r) && r.State == CounterRequestState.Processing && r.Party.Count > 0)
                return r;
        }
        return null;
    }

    CounterRequest FirstQueuedMissionRequest(int windowIndex)
    {
        var claimedByBoss = CounterModeActive ? SyncBossClaim() : null;
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (IsMissionRequest(r) && r.State == CounterRequestState.Queued && r.Party.Count > 0 && r != claimedByBoss && r.QueueWindow == windowIndex
                && (!r.Party[0].PlayerAvatar || r.Party[0].AtCounterSpot))
                return r;
        }
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (IsMissionRequest(r) && r.State == CounterRequestState.Queued && r.Party.Count > 0 && r != claimedByBoss
                && (!r.Party[0].PlayerAvatar || r.Party[0].AtCounterSpot))
                return r;
        }
        if (AdventurerMode)
        {
            for (int i = 0; i < counterRequests.Count; i++)
            {
                var r = counterRequests[i];
                if (r.Kind == CounterRequestKind.Plot && r.State == CounterRequestState.Queued && r.Party.Count > 0
                    && r.Party[0] && r.Party[0].AtPlotSpot)
                    return r;
            }
        }
        return null;
    }

    static void ResetProcessingRequest(CounterRequest r)
    {
        r.State = CounterRequestState.Queued;
        r.WindowIndex = -1;
        r.ProcessTimer = 0f;
        r.ProcessTotal = 0f;
        r.BubbleStep = 0;
    }

    // SyncReceptionistWindows runs every frame: its working arrays are kept, not made anew.
    readonly int[] syncNewIndexOfOld = new int[MaxReceptionistSlots];
    readonly string[] syncNextTexts = new string[MaxReceptionistSlots];
    readonly float[] syncNextUntils = new float[MaxReceptionistSlots];

    void SyncReceptionistWindows()
    {
        if (guild == null) return;
        int activeCount = Mathf.Min(ActiveWindowCount(), MaxReceptionistSlots);

        var newIndexOfOld = syncNewIndexOfOld;
        for (int oldIdx = 0; oldIdx < MaxReceptionistSlots; oldIdx++)
        {
            newIndexOfOld[oldIdx] = -1;
            var oldShift = activeReceptionistShifts[oldIdx];
            if (oldShift == null) continue;
            for (int j = 0; j < activeCount; j++)
            {
                if (guild.Receptionists[j] == oldShift)
                {
                    newIndexOfOld[oldIdx] = j;
                    break;
                }
            }
            if (BossRole && newIndexOfOld[oldIdx] < 0 && guild.ElapsedHours >= oldShift.ShiftEnd - 1e-9) // not dismissed: her hours are over
                ShowFloatingNote(guild.ReceptionistHired
                    ? Loc.T("Terminó el turno de una recepcionista", "A receptionist's shift is over")
                    : Loc.T("Terminó el turno de la recepcionista: las solicitudes esperan al Jefe", "The receptionist's shift is over: requests wait for the Boss"));
        }

        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (r.State != CounterRequestState.Processing) continue;
            int oldIdx = r.WindowIndex;
            int newIdx = oldIdx >= 0 && oldIdx < MaxReceptionistSlots ? newIndexOfOld[oldIdx] : -1;
            if (newIdx >= 0) r.WindowIndex = newIdx;
            else ResetProcessingRequest(r);
        }

        var nextTexts = syncNextTexts;
        var nextUntils = syncNextUntils;
        System.Array.Clear(nextTexts, 0, MaxReceptionistSlots);
        System.Array.Clear(nextUntils, 0, MaxReceptionistSlots);
        for (int oldIdx = 0; oldIdx < MaxReceptionistSlots; oldIdx++)
        {
            int newIdx = newIndexOfOld[oldIdx];
            if (newIdx < 0) continue;
            nextTexts[newIdx] = receptionistBubbleTexts[oldIdx];
            nextUntils[newIdx] = receptionistBubbleUntils[oldIdx];
        }
        System.Array.Copy(nextTexts, receptionistBubbleTexts, MaxReceptionistSlots);
        System.Array.Copy(nextUntils, receptionistBubbleUntils, MaxReceptionistSlots);

        for (int i = 0; i < MaxReceptionistSlots; i++)
            activeReceptionistShifts[i] = i < activeCount ? guild.Receptionists[i] : null;

        GuildHall.CounterStaff = activeCount;
        if (activeCount == 0) ForgetReview();

        for (int i = 0; i < MaxReceptionistSlots; i++)
        {
            if (i < activeCount)
            {
                var shift = guild.Receptionists[i];
                var spot = GuildHall.WindowSpot(i);
                if (!receptionists[i] || receptionistFigureSeeds[i] != shift.Seed)
                {
                    if (receptionists[i])
                    {
                        receptionists[i].gameObject.name = "";
                        receptionists[i].gameObject.SetActive(false);
                        Destroy(receptionists[i].gameObject);
                    }
                    receptionists[i] = SpawnReceptionistFigure(i, shift.Seed, spot);
                    receptionistFigureSeeds[i] = shift.Seed;
                }
                else
                {
                    receptionists[i].transform.position = spot;
                }
                receptionists[i].Show(GuildHall.HasCounterPlaced);
            }
            else
            {
                if (i == 0 && !receptionists[0])
                {
                    receptionists[0] = SpawnReceptionistFigure(0, ReceptionistSeed, GuildHall.WindowSpot(0));
                    receptionistFigureSeeds[0] = ReceptionistSeed;
                }
                if (receptionists[i]) receptionists[i].Show(false);
            }
        }
    }

    void TickReceptionist()
    {
        if (guild.EnsureAutoReceptionist(rng)) Log("La recepcionista automática abre una ventanilla");
        SyncReceptionistWindows();
        int activeCount = Mathf.Min(ActiveWindowCount(), MaxReceptionistSlots);
        if (activeCount <= 0) return;

        // Each receptionist looks at the Boss when he comes to the front of the counter, and out over the hall otherwise.
        var p = player.transform.position;
        for (int i = 0; i < activeCount; i++)
        {
            var fig = receptionists[i];
            if (!fig) continue;
            var spot = fig.transform.position;
            var face = AtCounter && GuildHall.CounterLocal(p).z < 0f ? p : GuildHall.CounterPoint(GuildHall.CounterLocal(spot).x, -10f);
            fig.Tick(Time.deltaTime, face, false);
        }

        // Receptionists process Queued requests in parallel regardless of whether the Boss is at the counter or in counter mode.
        for (int w = 0; w < activeCount; w++)
        {
            var shift = guild.Receptionists[w];
            var fig = receptionists[w];
            var processing = ActiveProcessingRequest(w);
            if (processing == null)
            {
                var next = FirstQueuedMissionRequest(w);
                if (next == null) continue;
                next.State = CounterRequestState.Processing;
                next.WindowIndex = w;
                next.QueueWindow = w;
                next.ProcessTimer = 0f;
                next.ProcessTotal = (float)Guild.ProcessSeconds(shift.Tier);
                next.BubbleStep = 1;
                if (bossRequest == next) bossRequest = null;
                ShowReceptionistBubble(w, next.Kind == CounterRequestKind.Plot ? "A ver esa parcela..." : ReceptionistProcessLines[0]);
                if (fig) fig.Gesture();
                continue;
            }

            processing.ProcessTimer += Time.deltaTime;
            float progress = processing.ProcessTotal > 0f ? processing.ProcessTimer / processing.ProcessTotal : 1f;
            if (processing.BubbleStep == 1 && progress >= ReceptionistMidBubbleFraction)
            {
                processing.BubbleStep = 2;
                ShowReceptionistBubble(w, ReceptionistProcessLines[1]);
            }
            else if (processing.BubbleStep == 2 && progress >= ReceptionistLateBubbleFraction)
            {
                processing.BubbleStep = 3;
                ShowReceptionistBubble(w, ReceptionistProcessLines[2]);
            }

            if (processing.ProcessTimer >= processing.ProcessTotal)
                Review(processing, w);
        }
    }

    void DrawReceptionistOverlay(Camera view, float bubbleWidth)
    {
        if (Event.current.type != EventType.Repaint) return; // draws only: labels and textures, no input
        for (int w = 0; w < MaxReceptionistSlots; w++)
        {
            var fig = receptionists[w];
            if (!fig || !fig.Visible) continue;
            var processing = ActiveProcessingRequest(w);
            string bubbleText = receptionistBubbleTexts[w];
            bool hasBubble = !string.IsNullOrEmpty(bubbleText) && Time.time <= receptionistBubbleUntils[w];
            if (processing == null && !hasBubble) continue;

            Vector3 p = view.WorldToScreenPoint(fig.TagTop);
            if (p.z <= 0f || p.z > 25f) continue;

            float s = UiTheme.Scale;
            float baseY = Screen.height - p.y;
            if (processing != null && processing.ProcessTotal > 0f)
            {
                float barW = Mathf.Round(ReceptionistBarWidth * s);
                float barH = Mathf.Round(ReceptionistBarHeight * s);
                float barGap = Mathf.Round(ReceptionistBarGap * s);
                float progress = Mathf.Clamp01(processing.ProcessTimer / processing.ProcessTotal);
                float barX = p.x - barW * 0.5f;
                float barY = baseY - barH - barGap;
                GUI.DrawTexture(new Rect(barX, barY, barW, barH),
                    SolidTex(ref receptionistBarBgTex, ReceptionistBarBgColor));
                float innerW = Mathf.Max(0f, (barW - ReceptionistBarBorder * 2f) * progress);
                float innerH = Mathf.Max(0f, barH - ReceptionistBarBorder * 2f);
                if (innerW > 0f)
                {
                    GUI.DrawTexture(new Rect(barX + ReceptionistBarBorder, barY + ReceptionistBarBorder, innerW, innerH),
                        SolidTex(ref receptionistBarFillTex, ReceptionistBarFillColor));
                }
                baseY = barY - Mathf.Round(ReceptionistBubbleBarGap * s);
            }

            if (hasBubble)
            {
                float height = bubble.CalcHeight(new GUIContent(bubbleText), bubbleWidth);
                float bx = Mathf.Clamp(p.x - bubbleWidth * 0.5f, BubbleScreenMargin, Mathf.Max(BubbleScreenMargin, Screen.width - bubbleWidth - BubbleScreenMargin));
                float by = Mathf.Clamp(baseY - height, BubbleScreenMargin, Mathf.Max(BubbleScreenMargin, Screen.height - height - BubbleScreenMargin));
                GUI.Label(new Rect(bx, by, bubbleWidth, height), bubbleText, bubble);
            }
        }
    }

    void ReceptionKeys(Keyboard keyboard)
    {
        if (building) return; // H there is the build guide
        if (AdventurerMode) return; // policy and hiring are the Boss's; the automatic receptionist needs neither
        if (keyboard.hKey.wasPressedThisFrame)
        {
            guild.Policy = (ReceptionPolicy)(((int)guild.Policy + 1) % PolicyNames.Length);
            Log($"Política de la recepcionista: {PolicyNames[(int)guild.Policy]} ({PolicyRules[(int)guild.Policy]})");
            ForgetReview(); // a request she is holding is looked at again under the new policy
            Save();
        }
        if (keyboard.jKey.wasPressedThisFrame)
        {
            // Hiring is one press; dismissing asks for a second J within DismissConfirmSeconds.
            if (guild.ReceptionistHired && Time.unscaledTime >= dismissConfirmUntil)
            {
                dismissConfirmUntil = Time.unscaledTime + DismissConfirmSeconds;
                ShowFloatingNote("J otra vez para despedir a la recepcionista");
                return;
            }
            dismissConfirmUntil = 0f;
            ToggleReceptionist();
        }
    }

    const float DismissConfirmSeconds = 3f;
    float dismissConfirmUntil; // unscaled time until which a J dismisses the receptionist

    // With no counter she stands behind nothing and her paid hours run out.
    bool NoCounterToHireFor()
    {
        if (GuildHall.HasCounterPlaced) return false;
        ShowFloatingNote(Loc.T("Coloca primero el mostrador", "Place the counter first"));
        return true;
    }

    void ToggleReceptionist()
    {
        if (guild.ReceptionistHired)
        {
            guild.DismissReceptionist(guild.Receptionists.Count - 1);
            Log(guild.ReceptionistHired
                ? "Despediste a una recepcionista"
                : "Despediste a la recepcionista: las solicitudes esperan al Jefe");
        }
        else if (NoCounterToHireFor()) return;
        else if (guild.Receptionists.Count < MaxWindowCount() && guild.HireReceptionist(0, rng))
        {
            Log($"Contrataste una recepcionista por {Currency.Format(Guild.ReceptionistPrice(0))} (turno de {Guild.ReceptionistShiftHours:0} h)");
        }
        else
        {
            Log($"No se pudo contratar recepcionista ({Currency.Format(Guild.ReceptionistPrice(0))})");
        }
        SyncReceptionistWindows();
        Save();
    }

    void HireReceptionistTier(int tier)
    {
        if (guild.Receptionists.Count >= MaxWindowCount())
        {
            Log("Todas las ventanillas están ocupadas");
            return;
        }
        if (NoCounterToHireFor()) return;
        if (guild.HireReceptionist(tier, rng))
        {
            Log($"Contrataste a {ReceptionistTierName(tier)} por {Currency.Format(Guild.ReceptionistPrice(tier))} (turno de {Guild.ReceptionistShiftHours:0} h)");
            SyncReceptionistWindows();
            Save();
        }
        else
        {
            Log($"No se pudo contratar recepcionista ({Currency.Format(Guild.ReceptionistPrice(tier))})");
        }
    }

    void DismissReceptionistAt(int index)
    {
        if (index < 0 || index >= guild.Receptionists.Count) return;
        int tier = guild.Receptionists[index].Tier;
        if (!guild.DismissReceptionist(index)) return;
        Log(guild.ReceptionistHired
            ? $"Despediste a {ReceptionistTierName(tier)} (ventanilla {index + 1})"
            : "Despediste a la recepcionista: las solicitudes esperan al Jefe");
        SyncReceptionistWindows();
        Save();
    }

    // Returns any held requests to Queued so they are reviewed again under the new policy or wait for the Boss.
    void ForgetReview()
    {
        for (int i = 0; i < counterRequests.Count; i++)
        {
            var r = counterRequests[i];
            if (!IsMissionRequest(r) || r.State != CounterRequestState.HeldForBoss) continue;
            r.HeldReason = null;
            ResetProcessingRequest(r);
        }
    }

    // The automatic receptionist finishes a plot sale in adventurer mode (where there is no Boss).
    void ReviewPlotWithoutBoss(CounterRequest req, int windowIndex)
    {
        req.WindowIndex = -1;
        req.ProcessTimer = 0f;
        req.ProcessTotal = 0f;
        req.BubbleStep = 0;
        var fig = windowIndex >= 0 && windowIndex < receptionists.Length ? receptionists[windowIndex] : null;
        if (fig) fig.Gesture();
        var asker = req.Party.Count > 0 ? req.Party[0] : null;
        var a = asker?.Data;
        SellAskedPlot(req);
        if (a != null && guild.HomeOf(a) != null)
        {
            ShowReceptionistBubble(windowIndex, "Parcela registrada. ¡Felicitaciones!");
            Log($"Recepcionista: tramitó la parcela de {a.ShownName}", LogTab.Town, a);
        }
        else
        {
            ShowReceptionistBubble(windowIndex, "Esa parcela ya no está disponible.");
        }
    }

    // A closed request finished processing with the Boss away: she approves it under her policy, or holds it for him with her reasons.
    void Review(CounterRequest req, int windowIndex)
    {
        if (req == null || req.Party.Count == 0) return;
        if (req.Kind == CounterRequestKind.Plot) { ReviewPlotWithoutBoss(req, windowIndex); return; }
        if (req.Mission == null) return;
        if (AdventurerMode) { ReviewWithoutBoss(req, windowIndex); return; } // nobody to hold it for
        req.WindowIndex = -1;
        req.ProcessTimer = 0f;
        req.ProcessTotal = 0f;
        req.BubbleStep = 0;
        var fig = windowIndex >= 0 && windowIndex < receptionists.Length ? receptionists[windowIndex] : null;
        if (req.Party.Count < req.Mission.MinParty)
        {
            string minWhy = $"este encargo pide al menos {req.Mission.MinParty}";
            if (fig) fig.Gesture();
            req.State = CounterRequestState.HeldForBoss;
            req.HeldReason = minWhy;
            Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): guarda la solicitud para el Jefe — {minWhy}");
            return;
        }
        var verdict = guild.Review(req.Party.ConvertAll(n => n.Data), req.Mission, req.Estimate);
        string why = guild.Policy == ReceptionPolicy.BossOnly ? "su orden es dejarle todo al Jefe"
            : $"estima dificultad {DisplayText.Difficulty(req.Estimate)}; "
              + (verdict.Below != null ? $"{verdict.Below.ShownName} está por debajo del rango {req.Mission.Rank}" : $"todos son de rango {req.Mission.Rank} o más");
        if (fig) fig.Gesture();
        if (verdict.Approve)
        {
            Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): aprueba el grupo de {req.Party.Count} a {req.Mission.Name} — {why}");
            Approve(req, false);
        }
        else
        {
            req.State = CounterRequestState.HeldForBoss;
            req.HeldReason = why;
            Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): guarda la solicitud para el Jefe — {why}");
        }
    }

    // The request ran out of time while she held it: she turns it down, saying why.
    void ReceptionistRejects(CounterRequest req)
    {
        if (req == null || req.Party.Count == 0 || req.Mission == null) return;
        Log($"Recepcionista ({PolicyNames[(int)guild.Policy]}): rechaza el grupo de {req.Party.Count} a {req.Mission.Name} — {req.HeldReason}; el Jefe no vino");
        if (receptionists[0]) receptionists[0].Gesture();
        DisbandParty(req, "la recepcionista lo rechazó al vencer el plazo", refused: true);
    }

    // ---------- Light ----------

    const float WinterSunElevScale = 0.75f, SummerSunElevScale = 1.1f;
    const float MoonLightElevation = 35f, MoonFullIntensity = 0.3f, MoonNewIntensity = 0.15f;
    const float CloudSunDimStart = 0.4f, CloudSunDimMax = 0.55f;
    const float RainAmbientDimMax = 0.3f, RainFogEndShrinkMax = 0.45f;
    const float MistStart = 25f, MistEnd = 380f; // metres: an autumn rain comes with mist (WeatherDay.Fog)
    const float ManaLampDayEmissionScale = 0.45f, ManaLampNightEmissionScale = 1.25f;
    const float LightningSunBoost = RainFx.LightningSunBoost;
    static readonly Color MoonLightColor = new Color(0.62f, 0.70f, 1f);
    static readonly Color BloodMoonLightColor = new Color(1f, 0.40f, 0.35f);
    static readonly Color RainFogGrey = new Color(0.55f, 0.58f, 0.62f);

    // Over the day (by the clock, from dawn at 06:00 to the next): sun elevation in degrees, sun intensity (the scene's own is 2),
    // sun colour, ambient tint, and how bright the hall's lamps are against their own setting.
    static float At(float hour) => (hour - Guild.DawnHour + 24) % 24 / 24; // share of the day since dawn
    static readonly (float at, float elevation, float intensity, Color sun, Color ambient, float lamps)[] Sky =
    {
        (0, 8, 0.8f, new Color(1f, 0.72f, 0.52f), new Color(0.75f, 0.66f, 0.62f), 1.3f),
        (At(7.5f), 24, 1.4f, new Color(1f, 0.9f, 0.78f), new Color(0.92f, 0.88f, 0.85f), 1.1f),
        (At(10), 45, 2f, Color.white, Color.white, 1f),
        (At(15), 50, 2f, Color.white, Color.white, 1f),
        (At(17.5f), 32, 1.6f, new Color(1f, 0.86f, 0.7f), new Color(0.9f, 0.82f, 0.76f), 1.15f),
        (At(19.5f), 10, 0.9f, new Color(1f, 0.56f, 0.32f), new Color(0.7f, 0.56f, 0.5f), 1.4f),
        (At(20.5f), -4, 0.25f, new Color(0.8f, 0.45f, 0.4f), new Color(0.48f, 0.45f, 0.58f), 1.7f),
        (At(23), -18, 0.08f, new Color(0.5f, 0.6f, 1f), new Color(0.36f, 0.40f, 0.58f), 1.85f),
        (At(4), -10, 0.12f, new Color(0.6f, 0.6f, 0.9f), new Color(0.42f, 0.43f, 0.58f), 1.75f),
        (1, 8, 0.8f, new Color(1f, 0.72f, 0.52f), new Color(0.75f, 0.66f, 0.62f), 1.3f),
    };
    // The scene's untouched ambient and fog, taken once per play session: the scene's settings may outlive a reload.
    static bool skyTaken;
    static SphericalHarmonicsL2 ambientBase;
    static Color fogBase;
    SkyPainter skyPainter;
    RainFx rainFx;
    int daySeed, daySeedDay = -1, daySeedOf; // the sky's seed for the day, hashed once per day
    Guild daySeedOfGuild;
    const float LampScanInterval = 2f;
    const float LampShadowUpdateInterval = 0.25f;
    const float PointLightShadowMinRange = 40f;

    Light sun;
    float sunYaw, sunBase = 2, nextLampScan, nextLampShadowUpdate;
    readonly Dictionary<Light, float> lamps = new Dictionary<Light, float>();
    readonly HashSet<Light> shadowLamps = new HashSet<Light>();
    readonly List<(Light light, float sqrDist)> lampShadowScratch = new List<(Light light, float sqrDist)>();

    void OnGraphicsSettingsChanged()
    {
        ApplyLightingGraphics(forceScan: true);
        RefreshBossHoloPanel();
        inventoryPreviewDirty = true;
    }

    void ScanSunAndLamps(bool force)
    {
        if (!sun)
        {
            sun = FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun)
            {
                sunYaw = sun.transform.eulerAngles.y;
                sunBase = sun.intensity;
            }
        }
        if (force || Time.unscaledTime >= nextLampScan) // new pieces bring their own lamps; removed ones take theirs
        {
            nextLampScan = Time.unscaledTime + LampScanInterval;
            foreach (var l in FindObjectsByType<Light>())
            {
                if (l.type != LightType.Directional && !lamps.ContainsKey(l) && !l.GetComponent<StageLight>())
                {
                    lamps[l] = l.intensity;
                    if (l.shadows != LightShadows.None) shadowLamps.Add(l);
                }
            }
            foreach (var gone in lamps.Keys.Where(l => !l).ToList())
            {
                lamps.Remove(gone);
                shadowLamps.Remove(gone);
            }
        }
    }

    void ApplyLightingGraphics(bool forceScan)
    {
        if (GameSettings.UnderTest) return;
        if (forceScan || !sun) ScanSunAndLamps(force: forceScan);

        LightShadows activeShadow = GameSettings.SoftShadows ? LightShadows.Soft : LightShadows.Hard;
        if (sun)
            sun.shadows = GameSettings.SunShadow == SunShadowQuality.Off ? LightShadows.None : activeShadow;

        PointLightShadowMode lampMode = GameSettings.PointLightShadows;
        if (lampMode == PointLightShadowMode.Off)
        {
            foreach (var l in shadowLamps)
                if (l) l.shadows = LightShadows.None;
            return;
        }

        var viewCam = cam ? cam : GraphicsApplier.ActiveCamera is Camera active && active ? active.transform : null;
        Vector3 camPos = viewCam ? viewCam.position : Vector3.zero;
        float maxRange = Mathf.Max(GameSettings.ShadowDistance, PointLightShadowMinRange);
        float maxRangeSq = maxRange * maxRange;

        if (lampMode == PointLightShadowMode.AllNear)
        {
            foreach (var l in shadowLamps)
            {
                if (!l) continue;
                bool near = !viewCam || (l.transform.position - camPos).sqrMagnitude <= maxRangeSq;
                l.shadows = near ? activeShadow : LightShadows.None;
            }
            return;
        }

        lampShadowScratch.Clear();
        foreach (var l in shadowLamps)
        {
            if (!l) continue;
            float sqr = viewCam ? (l.transform.position - camPos).sqrMagnitude : 0f;
            if (sqr <= maxRangeSq) lampShadowScratch.Add((l, sqr));
            else l.shadows = LightShadows.None;
        }
        lampShadowScratch.Sort((a, b) => a.sqrDist.CompareTo(b.sqrDist));
        for (int idx = 0; idx < lampShadowScratch.Count; idx++)
        {
            lampShadowScratch[idx].light.shadows = idx < GameSettings.NearestPointLightShadowCount
                ? activeShadow
                : LightShadows.None;
        }
    }

    // The Sky key after day fraction f, and how far (smoothed) f lies from the key before it.
    static int SkyKey(float f, out float t)
    {
        int i = 1;
        while (i < Sky.Length - 1 && f > Sky[i].at) i++;
        t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Sky[i - 1].at, Sky[i].at, f));
        return i;
    }

    float SunElevation(int i, float t)
    {
        float seasonElev = guild.Season == Season.Winter ? WinterSunElevScale
            : guild.Season == Season.Summer ? SummerSunElevScale : 1f;
        return Mathf.Lerp(Sky[i - 1].elevation, Sky[i].elevation, t) * seasonElev;
    }

    float SunElevationNow() => SunElevation(SkyKey((float)guild.DayFraction, out float t), t);

    HallAtmosphereFx hallAtmosphere;

    void UpdateLight()
    {
        if (!skyTaken)
        {
            skyTaken = true;
            ambientBase = RenderSettings.ambientProbe;
            fogBase = RenderSettings.fogColor;
        }
        ScanSunAndLamps(force: false);
        if (!sun) return;
        skyPainter ??= new SkyPainter();
        rainFx ??= RainFx.Create(transform);
        hallAtmosphere ??= gameObject.GetComponent<HallAtmosphereFx>() ?? gameObject.AddComponent<HallAtmosphereFx>();

        if (Time.unscaledTime >= nextLampShadowUpdate)
        {
            nextLampShadowUpdate = Time.unscaledTime + LampShadowUpdateInterval;
            ApplyLightingGraphics(forceScan: false);
        }

        float f = (float)guild.DayFraction;
        GraphicsApplier.SetTimeOfDayGrading(f * 24f);
        hallAtmosphere?.SetAtmosphere(f * 24f, GuildPrestigeRules.ForRank(guild.Rank).LightWarmth);
        int i = SkyKey(f, out float t);
        var (a, b) = (Sky[i - 1], Sky[i]);
        float sunElevation = SunElevation(i, t);
        Quaternion sunRot = Quaternion.Euler(sunElevation, sunYaw, 0);
        Vector3 sunDir = -(sunRot * Vector3.forward);

        if (daySeedDay != guild.Day || daySeedOf != guild.Seed || daySeedOfGuild != guild)
        {
            daySeed = SaveFormat.StableHash($"{guild.Seed}/{guild.Day}");
            (daySeedDay, daySeedOf, daySeedOfGuild) = (guild.Day, guild.Seed, guild);
        }
        float cover = Mathf.Clamp01((float)guild.CloudCover);
        float rain = Mathf.Clamp01((float)guild.RainStrength);
        Weather weather = guild.Weather;
        bool darkClouds = weather == Weather.DarkClouds || weather == Weather.Rain || weather == Weather.Storm;
        bool bloodMoon = guild.BloodMoonToday;
        float moonPhase = bloodMoon
            ? 0.5f
            : (guild.DayOfMonth % CalendarRules.DaysPerMonth) / (float)CalendarRules.DaysPerMonth;

        skyPainter.Paint(sunDir, f, guild.Season, daySeed, cover, rain, darkClouds, bloodMoon, moonPhase);

        var viewCam = cam ? cam : GraphicsApplier.ActiveCamera is Camera active && active ? active.transform : null;
        bool sheltered = viewCam && (GuildHall.IsInBuilding(viewCam.position) || IsInTownHouse(viewCam.position));
        rainFx.Set(rain, weather == Weather.Storm, sheltered);
        float flash = rainFx.FlashIntensity;

        float cloudDim = 1f - CloudSunDimMax * Mathf.Max(0f, cover - CloudSunDimStart) / (1f - CloudSunDimStart);
        float sunWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, 6f, sunElevation));
        float moonWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-2f, -10f, sunElevation));
        if (moonWeight > 0f)
        {
            float moonFullness = 1f - Mathf.Abs(moonPhase - 0.5f) * 2f;
            float moonIntensity = sunBase * Mathf.Lerp(MoonNewIntensity, MoonFullIntensity, moonFullness);
            sun.transform.rotation = Quaternion.Euler(MoonLightElevation, sunYaw + 180f, 0);
            sun.intensity = moonIntensity * moonWeight * cloudDim + flash * LightningSunBoost;
            sun.color = Color.Lerp(bloodMoon ? BloodMoonLightColor : MoonLightColor, RainFx.LightningColor, flash);
        }
        else
        {
            sun.transform.rotation = sunRot;
            sun.intensity = sunBase * Mathf.Lerp(a.intensity, b.intensity, t) / 2 * sunWeight * cloudDim + flash * LightningSunBoost;
            sun.color = Color.Lerp(Color.Lerp(a.sun, b.sun, t), RainFx.LightningColor, flash);
        }

        var tint = Color.Lerp(a.ambient, b.ambient, t);
        var ambientTint = tint * (1f - RainAmbientDimMax * rain);
        var probe = ambientBase;
        for (int k = 0; k < 9; k++)
        {
            probe[0, k] *= ambientTint.r;
            probe[1, k] *= ambientTint.g;
            probe[2, k] *= ambientTint.b;
        }
        // Each value is written only when it differs (exactly) from what is set now: the same result, without dirtying the
        // renderer's lighting state every frame while the light holds still (paused, midday, night).
        if (RenderSettings.ambientProbe != probe) RenderSettings.ambientProbe = probe;
        Color fogCol = fogBase * tint;
        Color fogNow = Color.Lerp(fogCol, RainFogGrey * tint, rain);
        if (!RenderSettings.fogColor.Equals(fogNow)) RenderSettings.fogColor = fogNow;
        float mist = guild.WeatherToday?.Fog == true ? rain : 0f;
        float fogStart = Mathf.Lerp(Territory.FogStart, MistStart, mist); // Territory sets the town fog in its Start
        float fogEnd = Mathf.Lerp(Territory.FogEnd * (1f - RainFogEndShrinkMax * rain), MistEnd, mist);
        if (RenderSettings.fogStartDistance != fogStart) RenderSettings.fogStartDistance = fogStart;
        if (RenderSettings.fogEndDistance != fogEnd) RenderSettings.fogEndDistance = fogEnd;
        float lamp = Mathf.Lerp(a.lamps, b.lamps, t);
        foreach (var pair in lamps)
        {
            if (!pair.Key) continue;
            float intensity = pair.Value * lamp;
            if (pair.Key.intensity != intensity) pair.Key.intensity = intensity;
        }
        float nightFactor = Mathf.InverseLerp(1f, 1.85f, lamp);
        Furniture.SetManaLampEmissionScale(Mathf.Lerp(ManaLampDayEmissionScale, ManaLampNightEmissionScale, nightFactor));
    }
}
