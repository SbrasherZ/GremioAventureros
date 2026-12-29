using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Boss custom errands creator (Boss chair only) and NPC/request letters inbox.
public partial class GuildBootstrap
{
    const int RewardStepSmall = 10;
    const int RewardStepLarge = 50;
    const int ItemCountStepSmall = 1;
    const int ItemCountStepLarge = 5;
    const int GiftStepSmall = 5;
    const int GiftStepLarge = 10;
    const int DefaultNoteGiftCopper = 10;
    const float LettersInboxWidthShare = 0.43f;
    const float ErrandsTemplatesWidthShare = 0.46f;
    const float StepperWideButtonW = 44f;
    const float StepperSmallButtonW = 36f;
    const float StepperValueWidth = 90f;
    const float ErrandOpenListHeight = 110f;
    const float NoteListHeight = 80f;
    const float LetterBodyMaxHeight = 140f;

    static readonly Color ErrFeedbackColor = new Color(0.95f, 0.38f, 0.36f);
    static readonly Color OkFeedbackColor = new Color(0.55f, 0.92f, 0.55f);

    Rank customErrandRank = Rank.F;
    string customErrandTemplateId;
    int customErrandReward = CustomErrandTuning.MinRewardF;
    int customErrandMinParty = ErrandBoardTuning.MinPartySize;
    int customErrandItemCount = 1;
    string customErrandFeedback;
    bool customErrandFeedbackIsError;
    Vector2 customErrandTemplatesScroll, customErrandOpenScroll;

    int selectedLetterId = -1;
    int lastSelectedLetterFormId = -1;
    Rank letterErrandRank = Rank.F;
    string letterErrandTemplateId;
    int letterErrandReward = CustomErrandTuning.MinRewardF;
    int letterErrandMinParty = ErrandBoardTuning.MinPartySize;
    string letterActionFeedback;
    bool letterActionIsError;
    Adventurer noteRecipient;
    string noteKind = LetterTuning.NoteKindGreeting;
    int noteGiftCopper = DefaultNoteGiftCopper;
    string noteFeedback;
    bool noteFeedbackIsError;
    Vector2 lettersInboxScroll, lettersBodyScroll, lettersDetailScroll, noteRecipientsScroll;

    void ResetBossErrandsAndLettersUiState()
    {
        customErrandRank = Rank.F;
        customErrandTemplateId = null;
        customErrandReward = CustomErrandTuning.MinRewardF;
        customErrandMinParty = ErrandBoardTuning.MinPartySize;
        customErrandItemCount = 1;
        customErrandFeedback = null;
        customErrandFeedbackIsError = false;

        selectedLetterId = -1;
        lastSelectedLetterFormId = -1;
        letterErrandRank = Rank.F;
        letterErrandTemplateId = null;
        letterErrandReward = CustomErrandTuning.MinRewardF;
        letterErrandMinParty = ErrandBoardTuning.MinPartySize;
        letterActionFeedback = null;
        letterActionIsError = false;

        noteRecipient = null;
        noteKind = LetterTuning.NoteKindGreeting;
        noteGiftCopper = DefaultNoteGiftCopper;
        noteFeedback = null;
        noteFeedbackIsError = false;
    }

    void DrawBossErrandsTab(float menuWidth)
    {
        DrawCustomErrandCreator(menuWidth);
    }

    // Shared custom-errand creator and open custom-errand manager for the Boss menu.
    void DrawCustomErrandCreator(float menuWidth)
    {
        if (guild == null) return;
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        GUIStyle body = pauseBodyStyle;
        Color accent = UiTheme.AccentColor;

        GUILayout.BeginVertical(GUILayout.ExpandHeight(true));

        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Available copper: {Currency.Format(guild.Copper)}   ·   Open custom errands: {guild.OpenCustomCount} / {CustomErrandTuning.MaxOpenCustom}"
                : $"Cobre disponible: {Currency.Format(guild.Copper)}   ·   Encargos propios abiertos: {guild.OpenCustomCount} / {CustomErrandTuning.MaxOpenCustom}",
            body);
        GUILayout.Space(Mathf.Round(4f * s));

        var templates = guild.CustomTemplatesFor(customErrandRank);
        ErrandTemplate selectedTpl = FindTemplateInList(templates, customErrandTemplateId);
        if (selectedTpl == null && templates.Count > 0)
        {
            selectedTpl = templates[0];
            SelectCustomTemplate(selectedTpl);
        }

        int minReward = CustomErrandTuning.MinRewardFor(customErrandRank);
        int maxReward = Mathf.Max(minReward, Mathf.Min(CustomErrandTuning.MaxRewardFor(customErrandRank), guild.Copper));
        customErrandReward = Mathf.Clamp(customErrandReward, minReward, maxReward);
        customErrandMinParty = Mathf.Clamp(customErrandMinParty, ErrandBoardTuning.MinPartySize, ErrandBoardTuning.MaxPartySize);

        float listW = Mathf.Round((menuWidth - BossPanelGap * s * 4f) * ErrandsTemplatesWidthShare);

        GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

        // Left column: rank filter and scrollable template list.
        GUILayout.BeginVertical(GUILayout.Width(listW), GUILayout.ExpandHeight(true));
        DrawRankToggle(ref customErrandRank, btnH, newRank =>
        {
            customErrandRank = newRank;
            var nextList = guild.CustomTemplatesFor(customErrandRank);
            if (nextList.Count > 0) SelectCustomTemplate(nextList[0]);
            else customErrandTemplateId = null;
            int minR = CustomErrandTuning.MinRewardFor(customErrandRank);
            int maxR = Mathf.Max(minR, Mathf.Min(CustomErrandTuning.MaxRewardFor(customErrandRank), guild.Copper));
            customErrandReward = Mathf.Clamp(customErrandReward, minR, maxR);
        });
        GUILayout.Space(Mathf.Round(4f * s));

        customErrandTemplatesScroll = GUILayout.BeginScrollView(customErrandTemplatesScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (templates.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay plantillas disponibles para este rango.", "No templates available for this rank."), body);
        }
        else
        {
            for (int i = 0; i < templates.Count; i++)
            {
                var t = templates[i];
                bool active = selectedTpl == t;
                GUI.contentColor = active ? accent : Color.white;
                string label = DisplayText.TemplateName(t.Id, guild.Errands);
                if (GUILayout.Button(label, bossListItemStyle, GUILayout.Height(btnH)))
                    SelectCustomTemplate(t);
            }
            GUI.contentColor = Color.white;
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();

        GUILayout.Space(Mathf.Round(BossPanelGap * s));

        // Right column: parameters + publish button.
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (selectedTpl != null)
        {
            UiTheme.Block(DisplayText.TemplateName(selectedTpl.Id, guild.Errands), body, accent);
            CoinIcons.LayoutLabel(
                Loc.IsEnglish
                    ? $"Rank {customErrandRank}   ·   Range: {Currency.Format(minReward)} to {Currency.Format(CustomErrandTuning.MaxRewardFor(customErrandRank))}"
                    : $"Rango {customErrandRank}   ·   Límites: {Currency.Format(minReward)} a {Currency.Format(CustomErrandTuning.MaxRewardFor(customErrandRank))}",
                body);
            GUILayout.Space(Mathf.Round(4f * s));

            DrawStepper(Loc.T("Recompensa", "Reward"), Currency.Format(customErrandReward),
                ref customErrandReward, minReward, maxReward, RewardStepSmall, RewardStepLarge, btnH);

            GUILayout.Space(Mathf.Round(4f * s));
            DrawStepper(Loc.T("Aventureros mín.", "Min. party"), $"{customErrandMinParty}",
                ref customErrandMinParty, ErrandBoardTuning.MinPartySize, ErrandBoardTuning.MaxPartySize, 1, 0, btnH);

            var bringGoal = FindBringGoal(selectedTpl);
            if (bringGoal != null)
            {
                var obj = guild.Errands?.FindObject(bringGoal.Item);
                string itemLabel = obj != null
                    ? (!string.IsNullOrWhiteSpace(obj.Many) ? obj.Many : obj.One)
                    : bringGoal.Item;
                customErrandItemCount = Mathf.Clamp(customErrandItemCount, 1, CustomErrandTuning.MaxItems);
                GUILayout.Space(Mathf.Round(4f * s));
                DrawStepper(Loc.IsEnglish ? $"Amount ({itemLabel})" : $"Cantidad ({itemLabel})", $"{customErrandItemCount}",
                    ref customErrandItemCount, 1, CustomErrandTuning.MaxItems, ItemCountStepSmall, ItemCountStepLarge, btnH);
            }

            GUILayout.Space(Mathf.Round(8f * s));
            if (UiTheme.FitButton(Loc.T("Publicar", "Post errand"), UiTheme.Button, Mathf.Round(130f * s), btnH))
            {
                int countArg = bringGoal != null ? customErrandItemCount : 0;
                string blocker = guild.CustomErrandBlocker(selectedTpl.Id, customErrandRank, customErrandReward, customErrandMinParty, countArg);
                if (blocker != null)
                {
                    customErrandFeedback = blocker;
                    customErrandFeedbackIsError = true;
                }
                else
                {
                    var created = guild.CreateCustomErrand(selectedTpl.Id, customErrandRank, customErrandReward, customErrandMinParty, countArg);
                    if (created != null)
                    {
                        customErrandFeedback = Loc.IsEnglish
                            ? $"Errand posted: \"{created.Name}\" ({Currency.Format(created.Reward)})"
                            : $"Encargo publicado: «{created.Name}» ({Currency.Format(created.Reward)})";
                        customErrandFeedbackIsError = false;
                        Log(Loc.IsEnglish ? $"Custom errand posted: {created.Name} ({Currency.Format(created.Reward)})" : $"Encargo propio publicado: {created.Name} ({Currency.Format(created.Reward)})");
                        Save();
                    }
                    else
                    {
                        customErrandFeedback = Loc.T("No se pudo crear el encargo.", "Could not create the errand.");
                        customErrandFeedbackIsError = true;
                    }
                }
            }
        }
        else
        {
            GUILayout.Label(Loc.T("Elige una plantilla de encargo.", "Pick an errand template."), body);
        }

        DrawFeedbackLine(customErrandFeedback, customErrandFeedbackIsError, body);
        GUILayout.FlexibleSpace();
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();

        // Bottom list: Boss's open custom errands with Cancelar + refund.
        UiTheme.Block(Loc.T("Encargos propios abiertos", "Open custom errands"), body, accent);
        customErrandOpenScroll = GUILayout.BeginScrollView(customErrandOpenScroll, GUILayout.Height(Mathf.Round(ErrandOpenListHeight * s)));
        Mission cancelTarget = null;
        int openDrawn = 0;
        for (int i = 0; i < guild.Board.Count; i++)
        {
            var m = guild.Board[i];
            if (m == null || !m.Custom) continue;
            openDrawn++;
            GUILayout.BeginHorizontal();
            UiTheme.Cell($"[{m.Rank}]", body, UiTheme.Tone.Dim, Mathf.Round(42f * s));
            UiTheme.Cell(m.Name, body);
            UiTheme.Cell(Currency.Format(m.Reward), body, UiTheme.Tone.Money, Mathf.Round(96f * s), TextAnchor.MiddleRight, bold: true);
            if (UiTheme.FitButton(Loc.T("Cancelar", "Cancel"), UiTheme.Button, Mathf.Round(86f * s), btnH))
                cancelTarget = m;
            GUILayout.EndHorizontal();
            GUILayout.Space(Mathf.Round(2f * s));
        }
        if (openDrawn == 0)
            GUILayout.Label(Loc.T("No hay encargos propios publicados en el tablón.", "No custom errands currently posted."), body);
        GUILayout.EndScrollView();

        if (cancelTarget != null && !HudKit.Settling)
        {
            HudKit.Settle(); // the next errand takes its row
            int refund = cancelTarget.Escrow;
            if (guild.CancelCustomErrand(cancelTarget))
            {
                customErrandFeedback = Loc.IsEnglish
                    ? $"Errand cancelled: \"{cancelTarget.Name}\" (refunded {Currency.Format(refund)})"
                    : $"Encargo cancelado: «{cancelTarget.Name}» (reembolsado {Currency.Format(refund)})";
                customErrandFeedbackIsError = false;
                Log(Loc.IsEnglish ? $"Custom errand cancelled: {cancelTarget.Name} (+{Currency.Format(refund)})" : $"Encargo propio cancelado: {cancelTarget.Name} (+{Currency.Format(refund)})");
                RefreshMailbox();
                Save();
            }
        }

        GUILayout.EndVertical();
    }

    void DrawBossLettersTab(float menuWidth)
    {
        if (guild == null) return;
        float s = UiTheme.Scale;
        float btnH = Mathf.Round(BossButtonHeight * s);
        GUIStyle body = pauseBodyStyle;
        Color accent = UiTheme.AccentColor;

        float leftW = Mathf.Round((menuWidth - BossPanelGap * s * 4f) * LettersInboxWidthShare);
        int unreadCount = UnreadLetterCount();

        GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));

        // Left column: Inbox (newest first) + Escribir nota.
        GUILayout.BeginVertical(GUILayout.Width(leftW), GUILayout.ExpandHeight(true));
        UiTheme.Block(
            Loc.IsEnglish
                ? $"Inbox ({guild.Letters.Count}) · Unread: {unreadCount}"
                : $"Buzón ({guild.Letters.Count}) · Sin leer: {unreadCount}",
            body, accent);

        lettersInboxScroll = GUILayout.BeginScrollView(lettersInboxScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (guild.Letters.Count == 0)
        {
            GUILayout.Label(Loc.T("El buzón está vacío.", "Your mailbox is empty."), body);
        }
        else
        {
            for (int i = guild.Letters.Count - 1; i >= 0; i--)
            {
                var l = guild.Letters[i];
                bool selected = l.Id == selectedLetterId;
                string marker = l.State == LetterState.Unread ? "● " : "";
                string rowText = $"{marker}{l.FromName} · {l.Subject} [{LetterStateLabel(l.State)}]";
                GUI.contentColor = selected ? accent : (l.State == LetterState.Unread ? UiTheme.WarningColor : Color.white);
                if (GUILayout.Button(rowText, bossListItemStyle, GUILayout.Height(btnH)))
                {
                    selectedLetterId = l.Id;
                    letterActionFeedback = null;
                    if (guild.ReadLetter(l.Id))
                    {
                        RefreshMailbox();
                        Log(Loc.IsEnglish ? $"Letter read: {l.Subject} ({l.FromName})" : $"Carta leída: {l.Subject} ({l.FromName})");
                        Save();
                    }
                }
            }
            GUI.contentColor = Color.white;
        }
        GUILayout.EndScrollView();

        DrawWriteNoteSection(s, btnH, body, accent);
        GUILayout.EndVertical();

        GUILayout.Space(Mathf.Round(BossPanelGap * s));

        // Right column: Selected letter details + state-driven actions.
        GUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        var chosen = guild.FindLetter(selectedLetterId);
        if (chosen == null)
        {
            GUILayout.Label(Loc.T("Selecciona una carta del buzón para leerla.", "Select a letter from the inbox to read it."), body);
            GUILayout.FlexibleSpace();
        }
        else
        {
            DrawSelectedLetterDetail(chosen, s, btnH, body, accent);
        }
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();
    }

    void DrawSelectedLetterDetail(Letter letter, float s, float btnH, GUIStyle body, Color accent)
    {
        if (lastSelectedLetterFormId != letter.Id)
        {
            lastSelectedLetterFormId = letter.Id;
            InitLetterErrandDefaults(letter);
        }

        lettersDetailScroll = GUILayout.BeginScrollView(lettersDetailScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));

        UiTheme.Block(letter.Subject, body, accent);
        string fromLine = string.IsNullOrEmpty(letter.FromTitle) ? letter.FromName : $"{letter.FromName} ({letter.FromTitle})";
        GUILayout.Label(Loc.IsEnglish ? $"From: {fromLine}" : $"De: {fromLine}", body);
        GUILayout.Label(
            Loc.IsEnglish
                ? $"Status: {LetterStateLabel(letter.State)}   ·   Day: {letter.ArrivalDay}"
                : $"Estado: {LetterStateLabel(letter.State)}   ·   Día: {letter.ArrivalDay}",
            body);
        if (letter.Kind == LetterKind.Request)
            CoinIcons.LayoutLabel(
                Loc.IsEnglish
                    ? $"Due: day {letter.DueDay}   ·   Offer: {Currency.Format(letter.Offer)}"
                    : $"Vence: día {letter.DueDay}   ·   Oferta: {Currency.Format(letter.Offer)}",
                body);
        GUILayout.Space(Mathf.Round(6f * s));

        lettersBodyScroll = GUILayout.BeginScrollView(lettersBodyScroll, GUILayout.MaxHeight(Mathf.Round(LetterBodyMaxHeight * s)));
        GUILayout.Label(letter.Body ?? "", UiTheme.NoteBox);
        GUILayout.EndScrollView();
        GUILayout.Space(Mathf.Round(6f * s));

        if (letter.Kind == LetterKind.Request)
        {
            if (letter.State == LetterState.Unread || letter.State == LetterState.Read)
            {
                GUILayout.BeginHorizontal();
                if (UiTheme.FitButton(Loc.T("Aceptar", "Accept"), UiTheme.Button, Mathf.Round(110f * s), btnH))
                {
                    string blocker = guild.AcceptLetterBlocker(letter.Id);
                    if (blocker != null)
                    {
                        letterActionFeedback = blocker;
                        letterActionIsError = true;
                    }
                    else if (guild.AcceptLetter(letter.Id))
                    {
                        InitLetterErrandDefaults(letter);
                        letterActionFeedback = Loc.IsEnglish ? $"Letter accepted ({letter.FromName})." : $"Carta aceptada ({letter.FromName}).";
                        letterActionIsError = false;
                        Log(Loc.IsEnglish ? $"Letter accepted: {letter.FromName} ({letter.Subject})" : $"Carta aceptada: {letter.FromName} ({letter.Subject})");
                        RefreshMailbox();
                        Save();
                    }
                }
                if (UiTheme.FitButton(Loc.T("Rechazar", "Decline"), UiTheme.Button, Mathf.Round(110f * s), btnH))
                {
                    if (guild.DeclineLetter(letter.Id))
                    {
                        letterActionFeedback = Loc.IsEnglish ? $"Letter declined ({letter.FromName})." : $"Carta rechazada ({letter.FromName}).";
                        letterActionIsError = false;
                        Log(Loc.IsEnglish ? $"Letter declined: {letter.FromName}" : $"Carta rechazada: {letter.FromName}");
                        RefreshMailbox();
                        Save();
                    }
                }
                GUILayout.EndHorizontal();
            }
            else if (letter.State == LetterState.Accepted)
            {
                DrawLetterPostErrandForm(letter, s, btnH, body, accent);
                GUILayout.Space(Mathf.Round(8f * s));
                DrawLetterFulfillSection(letter, s, btnH, body, accent);
            }
            else if (letter.State == LetterState.Posted)
            {
                DrawLetterFulfillSection(letter, s, btnH, body, accent);
            }
            else
            {
                UiTheme.Note(
                    Loc.IsEnglish
                        ? $"Letter closed ({LetterStateLabel(letter.State).ToLower()}): read-only."
                        : $"Carta cerrada ({LetterStateLabel(letter.State).ToLower()}): solo lectura.",
                    body);
            }
        }
        else
        {
            UiTheme.Note(Loc.T("Mensaje informativo: solo lectura.", "Notice: read-only."), body);
        }

        DrawFeedbackLine(letterActionFeedback, letterActionIsError, body);
        GUILayout.EndScrollView();
    }

    void InitLetterErrandDefaults(Letter letter)
    {
        if (letter == null || letter.Kind != LetterKind.Request) return;
        var deliveryIds = CustomErrandCatalog.DeliveryTemplatesFor(letter.ResourceId);
        letterErrandRank = Rank.F;
        letterErrandTemplateId = deliveryIds.Count > 0 ? deliveryIds[0] : null;
        if (!string.IsNullOrEmpty(letterErrandTemplateId))
        {
            var tpl = guild.Errands?.FindTemplate(letterErrandTemplateId);
            if (tpl != null && !tpl.Allows(Rank.F) && tpl.Allows(Rank.E))
                letterErrandRank = Rank.E;
        }
        int minR = CustomErrandTuning.MinRewardFor(letterErrandRank);
        int maxR = MaxLetterPostReward(letter, letterErrandRank);
        letterErrandReward = Mathf.Clamp(minR, minR, maxR);
        letterErrandMinParty = ErrandBoardTuning.MinPartySize;
    }

    int MaxLetterPostReward(Letter letter, Rank rank)
    {
        int minR = CustomErrandTuning.MinRewardFor(rank);
        int rankMax = CustomErrandTuning.MaxRewardFor(rank);
        int offerCap = LetterTuning.MaxPayForOffer(letter != null ? letter.Offer : 0);
        int guildCopper = guild != null ? guild.Copper : 0;
        return Mathf.Max(minR, Mathf.Min(rankMax, Mathf.Min(offerCap, guildCopper)));
    }

    void DrawLetterPostErrandForm(Letter letter, float s, float btnH, GUIStyle body, Color accent)
    {
        UiTheme.Block(Loc.T("Publicar encargo para esta carta", "Post errand for this letter"), body, accent);
        DrawRankToggle(ref letterErrandRank, btnH, r =>
        {
            letterErrandRank = r;
            int minR = CustomErrandTuning.MinRewardFor(letterErrandRank);
            letterErrandReward = Mathf.Clamp(letterErrandReward, minR, MaxLetterPostReward(letter, letterErrandRank));
        });

        var deliveryIds = CustomErrandCatalog.DeliveryTemplatesFor(letter.ResourceId);
        if (deliveryIds.Count == 0)
        {
            GUILayout.Label(Loc.T("No hay plantillas de entrega para este recurso.", "No delivery templates for this resource."), body);
            return;
        }
        if (string.IsNullOrEmpty(letterErrandTemplateId))
            letterErrandTemplateId = deliveryIds[0];

        GUILayout.Space(Mathf.Round(3f * s));
        for (int i = 0; i < deliveryIds.Count; i++)
        {
            string tplId = deliveryIds[i];
            bool active = string.Equals(tplId, letterErrandTemplateId, StringComparison.Ordinal);
            GUI.contentColor = active ? accent : Color.white;
            string name = DisplayText.TemplateName(tplId, guild.Errands);
            if (GUILayout.Button(name, bossListItemStyle, GUILayout.Height(btnH)))
            {
                letterErrandTemplateId = tplId;
                var tpl = guild.Errands?.FindTemplate(tplId);
                if (tpl != null && !tpl.Allows(letterErrandRank))
                {
                    if (tpl.Allows(Rank.F)) letterErrandRank = Rank.F;
                    else if (tpl.Allows(Rank.E)) letterErrandRank = Rank.E;
                }
            }
        }
        GUI.contentColor = Color.white;

        int minReward = CustomErrandTuning.MinRewardFor(letterErrandRank);
        int maxReward = MaxLetterPostReward(letter, letterErrandRank);
        letterErrandReward = Mathf.Clamp(letterErrandReward, minReward, maxReward);
        letterErrandMinParty = Mathf.Clamp(letterErrandMinParty, ErrandBoardTuning.MinPartySize, ErrandBoardTuning.MaxPartySize);

        GUILayout.Space(Mathf.Round(4f * s));
        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Offer margin cap: {Currency.Format(LetterTuning.MaxPayForOffer(letter.Offer))}"
                : $"Tope por margen de oferta: {Currency.Format(LetterTuning.MaxPayForOffer(letter.Offer))}",
            body);
        DrawStepper(Loc.T("Recompensa", "Reward"), Currency.Format(letterErrandReward),
            ref letterErrandReward, minReward, maxReward, RewardStepSmall, RewardStepLarge, btnH);

        GUILayout.Space(Mathf.Round(3f * s));
        DrawStepper(Loc.T("Aventureros mín.", "Min. party"), $"{letterErrandMinParty}",
            ref letterErrandMinParty, ErrandBoardTuning.MinPartySize, ErrandBoardTuning.MaxPartySize, 1, 0, btnH);

        GUILayout.Space(Mathf.Round(4f * s));
        if (UiTheme.FitButton(Loc.T("Publicar", "Post errand"), UiTheme.Button, Mathf.Round(120f * s), btnH))
        {
            string blocker = guild.PostLetterErrandBlocker(letter.Id, letterErrandTemplateId, letterErrandRank, letterErrandReward, letterErrandMinParty);
            if (blocker != null)
            {
                letterActionFeedback = blocker;
                letterActionIsError = true;
            }
            else
            {
                var posted = guild.PostLetterErrand(letter.Id, letterErrandTemplateId, letterErrandRank, letterErrandReward, letterErrandMinParty);
                if (posted != null)
                {
                    letterActionFeedback = Loc.IsEnglish ? $"Errand posted: \"{posted.Name}\"." : $"Encargo publicado: «{posted.Name}».";
                    letterActionIsError = false;
                    Log(Loc.IsEnglish ? $"Letter errand posted: {posted.Name} ({Currency.Format(posted.Reward)})" : $"Encargo de carta publicado: {posted.Name} ({Currency.Format(posted.Reward)})");
                    Save();
                }
            }
        }
    }

    void DrawLetterFulfillSection(Letter letter, float s, float btnH, GUIStyle body, Color accent)
    {
        UiTheme.Block(Loc.T("Entrega desde almacén", "Deliver from storage"), body, accent);
        int stock = guild.Stock.TryGetValue(letter.ResourceId, out int have) ? have : 0;
        string resName = ResourceText.Name(guild, letter.ResourceId, plural: true);
        if (string.IsNullOrEmpty(resName)) resName = letter.ResourceId;
        CoinIcons.LayoutLabel(
            Loc.IsEnglish
                ? $"Storage: {stock} / {letter.Count} {resName}   ·   Payout on delivery: {Currency.Format(letter.Offer)}"
                : $"Almacén: {stock} / {letter.Count} {resName}   ·   Cobro al enviar: {Currency.Format(letter.Offer)}",
            body);
        GUILayout.Space(Mathf.Round(4f * s));

        string fulfillBlocker = guild.FulfillLetterBlocker(letter.Id);
        // guild.Away is empty while the hall lives: whoever is out with its errand is a walking adventurer.
        if (fulfillBlocker == null && letter.MissionLink > 0 && System.Array.Exists(NpcsThisFrame(), n => n && n.Mission != null && n.Mission.MissionId == letter.MissionLink))
            fulfillBlocker = "El encargo publicado ya está en marcha; espera a que vuelva el grupo.";
        bool canFulfill = fulfillBlocker == null;
        bool prevEnabled = GUI.enabled;
        GUI.enabled = canFulfill;
        if (UiTheme.FitButton(
            Loc.IsEnglish ? $"Ship & collect (+{Currency.Format(letter.Offer)})" : $"Enviar y cobrar (+{Currency.Format(letter.Offer)})",
            canFulfill ? UiTheme.Button : UiTheme.ButtonOff, btnH) && canFulfill)
        {
            var rankBefore = guild.Rank;
            if (guild.FulfillLetter(letter.Id))
            {
                if (guild.Rank > rankBefore) Promote();
                letterActionFeedback = Loc.IsEnglish
                    ? $"Order delivered to {letter.FromName}: +{Currency.Format(letter.Offer)}."
                    : $"Pedido entregado a {letter.FromName}: +{Currency.Format(letter.Offer)}.";
                letterActionIsError = false;
                Log(Loc.IsEnglish ? $"Letter fulfilled: {letter.FromName} (+{Currency.Format(letter.Offer)})" : $"Carta cumplida: {letter.FromName} (+{Currency.Format(letter.Offer)})");
                RefreshMailbox();
                Save();
            }
        }
        GUI.enabled = prevEnabled;
        if (!canFulfill && stock >= letter.Count)
            GUILayout.Label(Loc.T(fulfillBlocker, "The posted errand is already under way; wait for the group to return."), body);
    }

    void DrawWriteNoteSection(float s, float btnH, GUIStyle body, Color accent)
    {
        UiTheme.Block(Loc.T("Escribir nota", "Write a note"), body, accent);

        var met = new List<Adventurer>();
        for (int i = 0; i < guild.Adventurers.Count; i++)
        {
            var a = guild.Adventurers[i];
            if (a != null && a.Met && a != guild.PlayerAdventurer)
                met.Add(a);
        }
        if (noteRecipient != null && !met.Contains(noteRecipient))
            noteRecipient = null;
        if (noteRecipient == null && met.Count > 0)
            noteRecipient = met[0];

        noteRecipientsScroll = GUILayout.BeginScrollView(noteRecipientsScroll, GUILayout.Height(Mathf.Round(NoteListHeight * s)));
        if (met.Count == 0)
        {
            GUILayout.Label(Loc.T("Aún no has conocido en persona a ningún aventurero.", "You haven't met any adventurers in person yet."), body);
        }
        else
        {
            for (int i = 0; i < met.Count; i++)
            {
                var a = met[i];
                bool selected = a == noteRecipient;
                GUI.contentColor = selected ? accent : Color.white;
                if (GUILayout.Button($"{a.ShownName} [{a.Rank}]", bossListItemStyle, GUILayout.Height(btnH)))
                    noteRecipient = a;
            }
            GUI.contentColor = Color.white;
        }
        GUILayout.EndScrollView();

        GUILayout.Space(Mathf.Round(4f * s));
        GUILayout.BeginHorizontal();
        DrawNoteKindButton(Loc.T("Saludo", "Greeting"), LetterTuning.NoteKindGreeting, btnH, accent);
        DrawNoteKindButton(Loc.T("Ofrecer encargo", "Offer errand"), LetterTuning.NoteKindOfferErrand, btnH, accent);
        DrawNoteKindButton(Loc.T("Regalo", "Gift"), LetterTuning.NoteKindGift, btnH, accent);
        GUILayout.EndHorizontal();

        if (noteKind == LetterTuning.NoteKindGift)
        {
            GUILayout.Space(Mathf.Round(3f * s));
            noteGiftCopper = Mathf.Clamp(noteGiftCopper, 0, LetterTuning.MaxGift);
            DrawStepper(Loc.T("Cobre de regalo", "Copper gift"), Currency.Format(noteGiftCopper),
                ref noteGiftCopper, 0, LetterTuning.MaxGift, GiftStepSmall, GiftStepLarge, btnH);
        }

        GUILayout.Space(Mathf.Round(4f * s));
        bool canAttempt = noteRecipient != null;
        bool prevEnabled = GUI.enabled;
        GUI.enabled = canAttempt;
        if (UiTheme.FitButton(Loc.T("Enviar", "Send"), canAttempt ? UiTheme.Button : UiTheme.ButtonOff, Mathf.Round(100f * s), btnH) && canAttempt)
        {
            int gift = noteKind == LetterTuning.NoteKindGift ? noteGiftCopper : 0;
            string blocker = guild.SendNote(noteRecipient, noteKind, gift);
            if (blocker != null)
            {
                noteFeedback = blocker;
                noteFeedbackIsError = true;
            }
            else
            {
                noteFeedback = Loc.IsEnglish ? $"Note sent to {noteRecipient.ShownName}." : $"Nota enviada a {noteRecipient.ShownName}.";
                noteFeedbackIsError = false;
                Log(Loc.IsEnglish ? $"Note sent to {noteRecipient.ShownName}" : $"Nota enviada a {noteRecipient.ShownName}");
                RefreshMailbox();
                Save();
            }
        }
        GUI.enabled = prevEnabled;

        DrawFeedbackLine(noteFeedback, noteFeedbackIsError, body);
    }

    void DrawNoteKindButton(string label, string kindValue, float btnH, Color accent)
    {
        GUI.contentColor = noteKind == kindValue ? accent : Color.white;
        if (UiTheme.FitButton(label, UiTheme.Button, btnH))
            noteKind = kindValue;
        GUI.contentColor = Color.white;
    }

    static void DrawRankToggle(ref Rank currentRank, float btnH, Action<Rank> onSelect)
    {
        float s = UiTheme.Scale;
        GUILayout.BeginHorizontal();
        GUILayout.Label(Loc.T("Rango:", "Rank:"), UiTheme.WindowText, GUILayout.ExpandWidth(false));
        GUI.contentColor = currentRank == Rank.F ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton("F", UiTheme.Button, Mathf.Round(StepperWideButtonW * s), btnH))
            onSelect(Rank.F);
        GUI.contentColor = currentRank == Rank.E ? UiTheme.AccentColor : Color.white;
        if (UiTheme.FitButton("E", UiTheme.Button, Mathf.Round(StepperWideButtonW * s), btnH))
            onSelect(Rank.E);
        GUI.contentColor = Color.white;
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
    }

    static void DrawStepper(string label, string valueText, ref int value, int min, int max, int smallStep, int largeStep, float btnH)
    {
        float s = UiTheme.Scale;
        float smallBtnW = Mathf.Round(StepperSmallButtonW * s);
        float wideBtnW = Mathf.Round(StepperWideButtonW * s);
        float valW = Mathf.Round(StepperValueWidth * s);

        GUILayout.BeginHorizontal();
        GUILayout.Label(label, UiTheme.WindowText, GUILayout.ExpandWidth(true));
        if (largeStep > 0 && UiTheme.FitButton($"-{largeStep}", UiTheme.Button, wideBtnW, btnH))
            value = Mathf.Clamp(value - largeStep, min, max);
        if (UiTheme.FitButton(smallStep > 1 ? $"-{smallStep}" : "−", UiTheme.Button, smallBtnW, btnH))
            value = Mathf.Clamp(value - smallStep, min, max);
        UiTheme.ButtonRowCell(valueText, UiTheme.WindowText, valW, btnH, UiTheme.Tone.Plain, TextAnchor.MiddleCenter, bold: true);
        if (UiTheme.FitButton(smallStep > 1 ? $"+{smallStep}" : "+", UiTheme.Button, smallBtnW, btnH))
            value = Mathf.Clamp(value + smallStep, min, max);
        if (largeStep > 0 && UiTheme.FitButton($"+{largeStep}", UiTheme.Button, wideBtnW, btnH))
            value = Mathf.Clamp(value + largeStep, min, max);
        GUILayout.EndHorizontal();
    }

    static void DrawFeedbackLine(string text, bool isError, GUIStyle body)
    {
        if (string.IsNullOrEmpty(text)) return;
        GUILayout.Space(Mathf.Round(4f * UiTheme.Scale));
        GUI.contentColor = isError ? ErrFeedbackColor : OkFeedbackColor;
        GUILayout.Label(text, body);
        GUI.contentColor = Color.white;
    }

    void SelectCustomTemplate(ErrandTemplate template)
    {
        if (template == null) return;
        customErrandTemplateId = template.Id;
        var bringGoal = FindBringGoal(template);
        if (bringGoal != null)
            customErrandItemCount = Mathf.Clamp(Mathf.Max(1, bringGoal.Min), 1, CustomErrandTuning.MaxItems);
    }

    static ErrandTemplate FindTemplateInList(IReadOnlyList<ErrandTemplate> templates, string id)
    {
        if (templates == null || string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < templates.Count; i++)
            if (templates[i] != null && string.Equals(templates[i].Id, id, StringComparison.Ordinal))
                return templates[i];
        return null;
    }

    static ErrandGoalDef FindBringGoal(ErrandTemplate template)
    {
        if (template?.Goals == null) return null;
        for (int i = 0; i < template.Goals.Count; i++)
            if (template.Goals[i] != null && template.Goals[i].Kind == ErrandGoalKind.Bring)
                return template.Goals[i];
        return null;
    }

    static string LetterStateLabel(LetterState state) => state switch
    {
        LetterState.Unread => Loc.T("Sin leer", "Unread"),
        LetterState.Read => Loc.T("Leída", "Read"),
        LetterState.Accepted => Loc.T("Aceptada", "Accepted"),
        LetterState.Posted => Loc.T("Publicada", "Posted"),
        LetterState.Filled => Loc.T("Completada", "Completed"),
        LetterState.Declined => Loc.T("Rechazada", "Declined"),
        LetterState.Expired => Loc.T("Vencida", "Expired"),
        _ => state.ToString(),
    };
}
