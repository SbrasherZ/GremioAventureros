using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// What somebody asks at the counter, on a paper at the right that never covers who asks (docs/borradores/hud/menu_r5):
// faces, the chance of success as a dial, and the pay, the time and the risk. The fine print opens over the dial and the faces.
// On approving, the stamp falls on the paper and the paper goes with them.
public partial class GuildBootstrap
{
    const float PaperWidth = 540f, PaperRight = 70f, PaperPad = 26f;
    const float StampSeconds = 2.1f, StampLands = 0.42f, StampLeaves = 1.45f;

    sealed class StampedPaper
    {
        public string Title;
        public readonly List<(string name, Texture face)> People = new List<(string, Texture)>();
        public float From;
    }
    StampedPaper stamped;

    // A look at the paper that was just approved, for the animation.
    void StampPaperOf(List<AdventurerNpc> people, Mission mission)
    {
        stamped = new StampedPaper { Title = mission.Name, From = Time.unscaledTime };
        foreach (var npc in people)
            if (npc && npc.Data != null) stamped.People.Add((npc.Data.ShownName, FaceOf(npc.Data, npc)));
    }

    static string AwayWords(float duration)
    {
        double hours = duration / Guild.HourSeconds;
        int rounded = Mathf.Max(1, Mathf.RoundToInt((float)hours));
        if (rounded < 24) return Loc.T($"unas {rounded} h", $"about {rounded} h");
        int days = Mathf.Max(1, Mathf.RoundToInt((float)(hours / 24.0)));
        return days == 1 ? Loc.T("1 día", "1 day") : Loc.T($"{days} días", $"{days} days");
    }

    // The request of a party or of one alone, with its buttons under it. Drawn at the counter and when the Boss answers it standing.
    void DrawRequestPaper(CounterRequest req, out bool approve, out bool waitMore, out bool reject, out bool leave)
    {
        approve = waitMore = reject = leave = false;
        if (req == null || req.Party.Count == 0 || req.Mission == null) return;
        var mission = req.Mission;
        var leader = req.Party[0];
        bool belowMin = req.Party.Count < mission.MinParty;
        float w = P(PaperWidth), pad = P(PaperPad), inner = w - pad * 2f;
        int success = Mathf.RoundToInt((float)(req.Risk.success * 100)), fall = Mathf.RoundToInt((float)(req.Risk.fall * 100)), harm = Mathf.RoundToInt((float)(req.Risk.death * 100));

        var notices = new List<(string text, bool bad)>();
        if (req.Resisted) notices.Add((Loc.T("«Quiero ir solo»", "\"I want to go alone\"").Replace("solo", DisplayText.Gendered(leader.Data, "solo", "sola")), true));
        if (req.HeldReason != null) notices.Add((Loc.T("La recepcionista la guardó: ", "Held by the receptionist: ") + req.HeldReason, false));
        if (belowMin) notices.Add((Loc.T($"Este encargo pide al menos {mission.MinParty}", $"This job asks for at least {mission.MinParty}"), true));

        int perRow = req.Party.Count == 1 ? 1 : 2, rows = (req.Party.Count + perRow - 1) / perRow;
        float titleH = HudKit.Height(mission.Name, 22f, inner, true), faceRow = P(rows > 1 ? 72f : 92f);
        float noticesH = 0f;
        foreach (var n in notices) noticesH += HudKit.Height(n.text, 14f, inner) + P(4f);
        float h = P(20f) + titleH + P(30f) + rows * faceRow + P(16f) + P(178f) + noticesH + P(16f);
        float buttonsH = P(100f), total = h + buttonsH;
        var paper = new Rect(Screen.width - w - Mathf.Min(P(PaperRight), Screen.width * 0.06f), Mathf.Max(P(8f), (Screen.height - total) * 0.46f), w, h);
        HudKit.Paper(paper);
        float x = paper.x + pad, y = paper.y + P(18f);
        HudKit.Text(new Rect(x, y, inner, titleH), mission.Name, 22f, HudKit.PaperInk, big: true, anchor: TextAnchor.UpperLeft, wrap: true);
        y += titleH;
        string asks = req.Party.Count == 1 ? Loc.T("pide permiso para salir", "asks for a permit") : Loc.T("piden permiso para salir", "ask for a permit");
        if (leader.WhyMission == mission && DisplayText.Why(leader.Why) is string why) asks += " · " + why;
        HudKit.Fit(new Rect(x, y, inner, P(24f)), $"{asks} · {Loc.T("rango", "rank")} {mission.Rank}", 14.5f, HudKit.PaperDim);
        y += P(30f);

        float cell = inner / perRow, face = faceRow - P(12f);
        for (int i = 0; i < req.Party.Count; i++)
        {
            var a = req.Party[i].Data;
            var r = new Rect(x + i % perRow * cell, y + i / perRow * faceRow, cell, faceRow);
            HudKit.Face(new Rect(r.x, r.y, face, face), FaceOf(a, req.Party[i]), a.ShownName, new Color(0.62f, 0.42f, 0.16f));
            float tx = r.x + face + P(12f), tw = cell - face - P(16f);
            HudKit.Fit(new Rect(tx, r.y + face * 0.08f, tw, P(26f)), OfficeName(a), 18f, HudKit.PaperInk, big: true);
            HudKit.Fit(new Rect(tx, r.y + face * 0.08f + P(25f), tw, P(20f)), DisplayText.ClassOf(a), 14f, HudKit.PaperDim);
            if (rows == 1) HudKit.Fit(new Rect(tx, r.y + face * 0.08f + P(44f), tw, P(20f)), Loc.T($"rango {a.Rank} · nv {a.Level}", $"rank {a.Rank} · Lv {a.Level}"), 14f, HudKit.PaperDim);
            HudKit.Tip(r, OfficeName(a), Loc.T($"Rango {a.Rank}, nivel {a.Level}\nArma: {WeaponName(a)}\nHambre: {Mathf.RoundToInt((float)a.Hunger)} % · sed: {Mathf.RoundToInt((float)a.Thirst)} %", $"Rank {a.Rank}, level {a.Level}\nWeapon: {WeaponName(a)}\nHunger: {Mathf.RoundToInt((float)a.Hunger)}% · thirst: {Mathf.RoundToInt((float)a.Thirst)}%")
                + (a.BossRelation != 0 ? Loc.T($"\nRelación contigo: {a.BossRelation:+0;−0}", $"\nStanding with you: {a.BossRelation:+0;−0}") : ""));
        }
        y += rows * faceRow + P(12f);

        Color tone = success >= RiskGoodSuccessPercent ? new Color(0.16f, 0.52f, 0.24f) : success < RiskPoorSuccessPercent ? new Color(0.72f, 0.14f, 0.12f) : new Color(0.80f, 0.52f, 0.06f);
        var dial = new Rect(x + P(4f), y, P(164f), P(164f));
        HudKit.PaperDial(dial, req.Risk.success, tone);
        HudKit.Text(new Rect(dial.x, dial.y + dial.height * 0.24f, dial.width, dial.height * 0.32f), $"{success} %", 30f, tone, big: true, anchor: TextAnchor.MiddleCenter);
        HudKit.Text(new Rect(dial.x, dial.y + dial.height * 0.55f, dial.width, P(20f)), Loc.T("de éxito", "to succeed"), 13.5f, HudKit.PaperDim, anchor: TextAnchor.MiddleCenter);
        HudKit.Tip(dial, Loc.T("Cómo puede salir", "How it may go"),
            Loc.T($"Que alguien caiga: ~{fall} %\n{(guild.Hardcore ? "Que muera" : "Herida grave")}: ~{harm} %", $"Somebody goes down: ~{fall}%\n{(guild.Hardcore ? "Death" : "Severe injury")}: ~{harm}%")
            + (mission.Personal ? "" : Loc.T($"\nPoder del grupo {Mathf.RoundToInt((float)req.Power)} contra peligro ~{Mathf.RoundToInt((float)req.ShownThreat)}", $"\nParty power {Mathf.RoundToInt((float)req.Power)} against danger ~{Mathf.RoundToInt((float)req.ShownThreat)}"))
            + Loc.T($"\nEste cálculo acierta el {Mathf.RoundToInt((float)(guild.Precision * 100))} %: mejora con el cristal de tasación.", $"\nThis estimate is {Mathf.RoundToInt((float)(guild.Precision * 100))}% right: it improves with the appraisal crystal."));
        float fx = dial.xMax + P(34f), fw = paper.xMax - pad - fx;
        void Say(string label, string value, string note, Color color)
        {
            HudKit.Text(new Rect(fx, y, fw, P(19f)), label, 13.5f, HudKit.PaperDim);
            HudKit.Fit(new Rect(fx, y + P(17f), fw, P(32f)), value, 23f, color, big: true);
            if (note != null) HudKit.Fit(new Rect(fx + HudKit.Measure(value, 23f, true).x + P(12f), y + P(20f), fw - HudKit.Measure(value, 23f, true).x - P(12f), P(28f)), note, 13f, HudKit.PaperDim);
            y += P(56f);
        }
        if (mission.Personal) Say(Loc.T("Paga", "Pays"), Loc.T("nada", "nothing"), Loc.T("viaje personal", "personal trip"), HudKit.PaperInk);
        else Say(Loc.T("Paga", "Pays"), Currency.Format(mission.Reward), Loc.T($"{Currency.Format(guild.GuildShare(mission))} al gremio", $"{Currency.Format(guild.GuildShare(mission))} to the guild"), HudKit.PaperInk);
        Say(Loc.T("Vuelven en", "Back in"), AwayWords(req.Duration), null, HudKit.PaperInk);
        Say(Loc.T("Riesgo", "Risk"), success >= RiskGoodSuccessPercent ? Loc.T("bajo", "low") : success < RiskPoorSuccessPercent ? Loc.T("alto", "high") : Loc.T("moderado", "moderate"), null, tone);
        y = dial.yMax + P(14f);
        foreach (var n in notices) y = HudKit.Note(x, y, inner, n.text, n.bad ? new Color(0.68f, 0.13f, 0.11f) : HudKit.PaperInk, 14f);

        bool canWait = CanWaitForOneMore(req);
        string waitWhy = mission.IsAscension ? Loc.T("Un ascenso sale con quienes se anotaron.", "An ascension leaves with those who signed.")
            : req.Party.Count >= Mission.MaxParty ? Loc.T($"El grupo ya está completo: {Mission.MaxParty}.", $"The party is full: {Mission.MaxParty}.")
            : party.Count > 0 ? Loc.T("Otro grupo está reclutando: este espera su turno y después busca a uno más.", "Another party is recruiting: this one waits its turn, then looks for one more.")
            : Loc.T("Se quedan en la sala hasta que se sume alguien.", "They stay in the hall until somebody joins.");
        float by = paper.yMax + P(12f), half = (w - P(12f)) * 0.5f;
        approve = HudKit.Button(new Rect(paper.x, by, half, P(46f)), req.Resisted ? Loc.T("Dejarlo ir", "Let them go") : Loc.T("Aprobar", "Approve"), HudKit.Look.Gold, !belowMin, "E", 19f);
        reject = HudKit.Button(new Rect(paper.x + half + P(12f), by, half, P(46f)), Loc.T("Rechazar", "Reject"), HudKit.Look.Red, true, "Q", 19f);
        var wait = new Rect(paper.x, by + P(54f), half, P(34f));
        waitMore = HudKit.Button(wait, req.Resisted ? Loc.T("Exigir compañía", "Insist on company") : Loc.T("Esperar a uno más", "Wait for one more"), HudKit.Look.Dark, canWait, "R", 15f);
        HudKit.Tip(wait, Loc.T("Esperar a uno más", "Wait for one more"), waitWhy);
        leave = HudKit.Button(new Rect(paper.x + half + P(12f), by + P(54f), half, P(34f)), Loc.T("Salir", "Leave"), HudKit.Look.Dark, true, "Esc", 15f);
    }

    // Somebody asks for a plot.
    void DrawPlotPaper(CounterRequest req, out bool sell, out bool another, out bool cancel)
    {
        sell = another = cancel = false;
        if (req == null || req.Party.Count == 0) return;
        var asker = req.Party[0];
        var plot = HasTerritory() ? territory.PlotByPlanId(req.PlotId) : null;
        if (plot == null || asker == null) return;
        var a = asker.Data;
        var resale = guild.ResaleHome(req.PlotId);
        int price = resale != null ? guild.ResalePrice(resale, plot.PriceFactor) : guild.PriceFor(plot.PriceFactor);
        float w = P(PaperWidth), h = P(236f), pad = P(PaperPad);
        var paper = new Rect(Screen.width - w - Mathf.Min(P(PaperRight), Screen.width * 0.06f), (Screen.height - h - P(100f)) * 0.46f, w, h);
        HudKit.Paper(paper);
        float x = paper.x + pad, y = paper.y + P(20f), face = P(88f);
        HudKit.Face(new Rect(x, y, face, face), FaceOf(a, asker), a.ShownName, new Color(0.62f, 0.42f, 0.16f));
        HudKit.Fit(new Rect(x + face + P(16f), y + P(8f), w - face - pad * 2f - P(16f), P(34f)), OfficeName(a), 23f, HudKit.PaperInk, big: true);
        HudKit.Fit(new Rect(x + face + P(16f), y + P(44f), w - face - pad * 2f - P(16f), P(24f)), resale != null ? Loc.T("quiere comprar esta casa en reventa", "wants to buy this resale home") : Loc.T("quiere comprar una parcela para su casa", "wants to buy a plot for a home"), 15f, HudKit.PaperDim);
        y += face + P(20f);
        float third = (w - pad * 2f) / 3f;
        void Say(int i, string label, string value)
        {
            HudKit.Text(new Rect(x + i * third, y, third, P(20f)), label, 13.5f, HudKit.PaperDim);
            HudKit.Fit(new Rect(x + i * third, y + P(20f), third - P(8f), P(32f)), value, 22f, HudKit.PaperInk, big: true);
        }
        Say(0, DisplayText.Of(plot.District), Loc.T($"parcela {req.PlotId + 1}", $"plot {req.PlotId + 1}"));
        Say(1, Loc.T("Precio", "Price"), Currency.Format(price));
        Say(2, Loc.T("Tiene", "Has"), Currency.Format(a.Copper));
        bool canPay = a.Copper >= price; // the price can rise while they wait
        if (!canPay && !req.PlotNoOtherLeft) HudKit.Text(new Rect(x, y + P(56f), w - pad * 2f, P(22f)), Loc.T("Ya no le alcanza para esta parcela", "They can no longer afford this plot"), 13.5f, HudKit.PaperDim);
        if (req.PlotNoOtherLeft) HudKit.Text(new Rect(x, y + P(56f), w - pad * 2f, P(22f)), Loc.T("No puede pagar ninguna otra parcela libre", "They cannot afford any other free plot"), 13.5f, HudKit.PaperDim);
        float by = paper.yMax + P(12f), half = (w - P(12f)) * 0.5f;
        sell = HudKit.Button(new Rect(paper.x, by, half, P(46f)), Loc.T("Vender", "Sell"), HudKit.Look.Gold, canPay, "E", 19f);
        cancel = HudKit.Button(new Rect(paper.x + half + P(12f), by, half, P(46f)), Loc.T("Cancelar", "Cancel"), HudKit.Look.Red, true, "Q", 19f);
        another = HudKit.Button(new Rect(paper.x, by + P(54f), half, P(34f)), Loc.T("Que pida otra", "Offer another"), HudKit.Look.Dark, !req.PlotNoOtherLeft, "R", 15f);
    }

    // At the counter: the paper of whoever is first, the faces of those who wait, and the way to the contracts and out.
    void DrawCounterBar()
    {
        if (!CounterModeActive || showPause || showContractsMenu || showBossMenu || showOuting || showLog || chatOpen || ReturnSummaryOpen || MapOpen)
            return;
        var mission = BossMissionRequest;
        var plot = ActivePlotRequest;
        bool approve = false, wait = false, reject = false, leave = false, sell = false, another = false, cancel = false;
        HudKit.BeginOverlay();
        bool asksMission = mission != null && mission.Party.Count > 0 && mission.Mission != null;
        bool asksPlot = !asksMission && plot != null && HasTerritory() && territory.PlotByPlanId(plot.PlotId) != null;
        if (asksMission) DrawRequestPaper(mission, out approve, out wait, out reject, out leave);
        else if (asksPlot) DrawPlotPaper(plot, out sell, out another, out cancel);
        bool contracts = DrawCounterQueue(asksMission ? mission : asksPlot ? plot : null, !asksMission, ref leave);
        HudKit.EndOverlay();

        if (approve && CanApproveRequest(mission)) Approve(mission, true);
        else if (wait) WaitForOneMore(mission);
        else if (reject) DisbandParty(mission, "rechazado por el Jefe", refused: true, rejected: true);
        else if (sell) SellAskedPlot(plot);
        else if (another) AskAnotherPlot(plot);
        else if (cancel) CancelPlotRequest(plot);
        else if (contracts) OpenContractsMenu();
        else if (leave) BeginExitCounterMode();
        if (approve || wait || reject || sell || cancel) HudKit.Settle(); // the next paper comes under the mouse
    }

    bool DrawCounterQueue(CounterRequest shown, bool withLeave, ref bool leave)
    {
        var waiting = new List<(AdventurerNpc npc, string note)>();
        foreach (var req in counterRequests)
        {
            if (req == shown || req.Party.Count == 0 || req.Kind == CounterRequestKind.Trade) continue; // trades wait at the shop's end
            var npc = req.Party[0];
            if (!npc || npc.Data == null || !npc.Visible || !guild.Adventurers.Contains(npc.Data)) continue;
            string note = Loc.T("Espera su turno", "Waiting their turn");
            if (req.State == CounterRequestState.Processing)
                note = Loc.T($"Con la recepcionista, le faltan {Mathf.Max(0f, req.ProcessTotal - req.ProcessTimer):0} s", $"With the receptionist, {Mathf.Max(0f, req.ProcessTotal - req.ProcessTimer):0} s left");
            else if (req.State == CounterRequestState.HeldForBoss) note = Loc.T("Es para ti", "It is for you");
            else if (req.State == CounterRequestState.WaitingToRecruit) note = Loc.T("Espera para buscar a uno más", "Waiting to look for one more");
            if (req.Mission != null) note = $"{req.Mission.Name}\n{note}";
            waiting.Add((npc, note));
        }
        foreach (var npc in counterQueue)
            if (npc && npc.Data != null && npc.Visible && guild.Adventurers.Contains(npc.Data) && !waiting.Exists(q => q.npc == npc))
                waiting.Add((npc, Loc.T("En la fila", "In the queue")));

        float x = P(28f), face = P(58f), y = Screen.height - P(56f) - face;
        HudKit.Text(new Rect(x, y - P(32f), P(420f), P(28f)), waiting.Count == 0 ? (shown == null ? Loc.T("No hay nadie en el mostrador", "Nobody at the counter") : Loc.T("Nadie más espera", "Nobody else waits"))
            : waiting.Count == 1 ? Loc.T("Espera 1", "1 waiting") : Loc.T($"Esperan {waiting.Count}", $"{waiting.Count} waiting"), 17f, HudKit.White, big: true, outline: true);
        for (int i = 0; i < Mathf.Min(waiting.Count, CounterQueuePreviewLimit); i++)
        {
            var (npc, note) = waiting[i];
            var req = counterRequests.Find(q => q.Party.Count > 0 && q.Party[0] == npc && q.State == CounterRequestState.Processing);
            var r = new Rect(x + i * (face + P(10f)), y, face, face);
            HudKit.Face(r, FaceOf(npc.Data, npc), npc.Data.ShownName, req != null ? HudKit.Good : HudKit.Light, req != null && req.ProcessTotal > 0f ? Mathf.Clamp01(req.ProcessTimer / req.ProcessTotal) : 1f);
            HudKit.Tip(r, OfficeName(npc.Data), note);
        }
        if (waiting.Count > CounterQueuePreviewLimit)
            HudKit.Text(new Rect(x + CounterQueuePreviewLimit * (face + P(10f)), y, P(60f), face), $"+{waiting.Count - CounterQueuePreviewLimit}", 18f, HudKit.White, big: true, outline: true);
        float by = Screen.height - P(46f);
        bool contracts = HudKit.Button(new Rect(x, by, P(150f), P(32f)), Loc.T("Contratos", "Contracts"), HudKit.Look.Dark);
        if (withLeave && HudKit.Button(new Rect(x + P(162f), by, P(130f), P(32f)), Loc.T("Salir", "Leave"), HudKit.Look.Dark, true, "Esc")) leave = true;
        return contracts;
    }

    // ---------- The stamp ----------

    void DrawWaxStampFlash()
    {
        if (stamped == null) return;
        float t = Time.unscaledTime - stamped.From;
        if (t >= StampSeconds) { stamped = null; return; }
        if (Event.current.type != EventType.Repaint) return;
        var before = GUI.matrix;
        Color prev = GUI.color;
        float w = P(430f), h = P(236f);
        float enter = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.28f), 3f), away = Mathf.Clamp01((t - StampLeaves) / (StampSeconds - StampLeaves));
        away *= away;
        // Slides in from the right, takes the blow, then leaves for the door at the left.
        Vector2 at = new Vector2(Mathf.Lerp(Screen.width + w, Screen.width * 0.5f, enter), Screen.height * 0.40f);
        at = Vector2.Lerp(at, new Vector2(-w, Screen.height * 0.12f), away);
        float hit = t - StampLands, shake = hit > 0f && hit < 0.28f ? (1f - hit / 0.28f) * P(9f) : 0f;
        at += new Vector2(Mathf.Sin(t * 95f), Mathf.Cos(t * 71f)) * shake;
        GUIUtility.ScaleAroundPivot(Vector2.one * Mathf.Lerp(1f, 0.55f, away), at);
        GUIUtility.RotateAroundPivot(Mathf.Lerp(-3f, -24f, away), at);
        var r = new Rect(at.x - w * 0.5f, at.y - h * 0.5f, w, h);
        HudKit.Paper(r);
        HudKit.Fit(new Rect(r.x + P(24f), r.y + P(16f), w - P(48f), P(34f)), stamped.Title, 22f, HudKit.PaperInk, big: true);
        float face = P(stamped.People.Count > 3 ? 62f : 84f), gap = P(14f), fx = r.x + P(24f);
        foreach (var (name, picture) in stamped.People)
        {
            HudKit.Face(new Rect(fx, r.y + P(66f), face, face), picture, name, new Color(0.62f, 0.42f, 0.16f));
            HudKit.Fit(new Rect(fx - P(8f), r.y + P(70f) + face, face + P(16f), P(22f)), name, 13.5f, HudKit.PaperInk, anchor: TextAnchor.MiddleCenter);
            fx += face + gap;
        }
        if (t > StampLands - 0.16f)
        {
            float fallen = Mathf.Clamp01((hit + 0.16f) / 0.16f), size = Mathf.Lerp(3.4f, 1f, fallen * fallen);
            var mark = new Vector2(r.xMax - P(118f), r.yMax - P(74f));
            GUIUtility.ScaleAroundPivot(Vector2.one * size, mark);
            GUIUtility.RotateAroundPivot(-13f, mark);
            GUI.color = new Color(1f, 1f, 1f, 0.25f + 0.75f * fallen);
            var red = new Color(0.76f, 0.10f, 0.13f);
            var seal = new Rect(mark.x - P(112f), mark.y - P(32f), P(224f), P(64f));
            HudKit.Outline(seal, red, 5f);
            HudKit.Outline(new Rect(seal.x + P(9f), seal.y + P(9f), seal.width - P(18f), seal.height - P(18f)), red, 1.5f);
            HudKit.Text(seal, Loc.T("¡APROBADO!", "APPROVED!"), 28f, red, big: true, anchor: TextAnchor.MiddleCenter);
        }
        GUI.matrix = before;
        GUI.color = prev;
    }
}
