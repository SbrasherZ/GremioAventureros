using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The six pages of the Boss's office (redesign approved on 2026-12-28, docs/borradores/hud/menu_r1..r4): who is in the guild,
// how the guild stands, the money, the purchases, the town and the mail. State and opening: GuildBootstrap.BossMenu.cs.
public partial class GuildBootstrap
{
    const float OfficeWidth = 1220f, OfficeHeight = 670f, OfficePad = 34f, OfficeTop = 66f;
    const float OfficeMapShare = 0.92f;
    const int OfficeColumns = 4;

    float P(float v) => HudKit.Px(v);

    void DrawBossMenu()
    {
        if (!showBossMenu) return;
        EnsureBossMenuStyles();
        bool map = bossTab == BossTab.Town;
        float s = UiTheme.Scale;
        var r = HudKit.BeginMenu(map ? Mathf.Max(OfficeWidth, Screen.width * OfficeMapShare / s) : OfficeWidth, map ? Mathf.Max(OfficeHeight, Screen.height * OfficeMapShare / s - 26f) : OfficeHeight,
            Loc.T("Oficina del Jefe", "Boss's Office"), out bool close, guild.Crest == null ? null : CrestArt.Shield(guild.Crest, BossCrestPixels));
        var names = new string[(int)BossTab.Mail + 1];
        for (int i = 0; i < names.Length; i++) names[i] = BossTabLabel((BossTab)i);
        bossTab = (BossTab)HudKit.Tabs(r.center.x + P(20f), r.y + P(15f), names, (int)bossTab, centre: true);
        var page = new Rect(r.x + P(OfficePad), r.y + P(OfficeTop), r.width - P(OfficePad) * 2f, r.height - P(OfficeTop) - P(24f));
        switch (bossTab)
        {
            case BossTab.Adventurers: DrawOfficeAdventurers(page); break;
            case BossTab.Guild: DrawOfficeGuild(page); break;
            case BossTab.Till: DrawOfficeMoney(page); break;
            case BossTab.Supplies: DrawOfficePurchases(page); break;
            case BossTab.Town: DrawOfficeTown(page); break;
            case BossTab.Mail: DrawOfficeMail(page); break;
        }
        HudKit.EndMenu();
        if (close) CloseBossMenu();
    }

    // The picture of somebody of the guild; null while it is not taken or they are away.
    internal Texture FaceOf(Adventurer a, AdventurerNpc npc = null)
    {
        if (a == null) return null;
        if (a == guild.PlayerAdventurer) return PlayerFace();
        if (!npc) foreach (var n in NpcsThisFrame()) if (n && n.Data == a) { npc = n; break; }
        return npc ? HudFaces.Of(npc.Figure) : null;
    }

    static int MoodStep(Adventurer a) => Guild.IsDiscontent(a) ? -1 : a.Happiness >= Guild.StartHappiness ? 1 : 0;

    string OfficeName(Adventurer a) => Loc.IsEnglish ? a.ShownName : SpanishText.Polish(a.ShownName);

    // ---------- Adventurers ----------

    float bossSheetHeight;

    void DrawOfficeAdventurers(Rect page)
    {
        if (bossRosterFrame != Time.frameCount) RebuildBossRoster();
        var list = bossRosterRows;
        if (selectedBossAdventurer != null && !guild.Adventurers.Contains(selectedBossAdventurer)) selectedBossAdventurer = null;
        if (selectedBossAdventurer == null && list.Count > 0) selectedBossAdventurer = list[0];

        float sideW = P(446f), gap = P(12f), leftW = page.width - sideW - P(26f);
        HudKit.Text(new Rect(page.x, page.y, P(90f), P(28f)), Loc.T("Ordenar por", "Sort by"), 13f, HudKit.Dim);
        bossAdventurerSort = (BossAdventurerSort)HudKit.Tabs(page.x + P(88f), page.y, new[] { Loc.T("Rango", "Rank"), Loc.T("Monedas", "Coin"), Loc.T("Felicidad", "Morale") }, (int)bossAdventurerSort, size: 13f);
        HudKit.Text(new Rect(page.x, page.y, leftW, P(28f)), Loc.T($"{guild.Adventurers.Count} de {guild.Capacity} lugares", $"{guild.Adventurers.Count} of {guild.Capacity} places"), 13f, HudKit.Dim, anchor: TextAnchor.MiddleRight);

        var view = new Rect(page.x, page.y + P(40f), leftW, page.yMax - page.y - P(40f));
        if (list.Count == 0) HudKit.Text(view, Loc.T("Todavía no hay nadie en el gremio.", "Nobody in the guild yet."), 16f, HudKit.Dim, anchor: TextAnchor.MiddleCenter);
        float cardH = P(178f);
        int rows = (list.Count + OfficeColumns - 1) / OfficeColumns;
        bossAdventurerScroll = HudKit.BeginScroll(view, bossAdventurerScroll, rows * (cardH + gap) - gap, out var inner);
        float cardW = (inner.width - gap * (OfficeColumns - 1)) / OfficeColumns;
        for (int i = 0; i < list.Count; i++)
        {
            var a = list[i];
            var card = new Rect(i % OfficeColumns * (cardW + gap), i / OfficeColumns * (cardH + gap), cardW, cardH);
            if (card.yMax < bossAdventurerScroll.y || card.y > bossAdventurerScroll.y + view.height) continue;
            bossRosterNpcs.TryGetValue(a, out var npc);
            if (HudKit.Pick(card, a == selectedBossAdventurer))
            {
                if (selectedBossAdventurer != a) { ClearModerationUiState(); bossSheetScroll = Vector2.zero; }
                selectedBossAdventurer = a;
            }
            bool own = a == guild.PlayerAdventurer;
            float face = P(88f);
            HudKit.Face(new Rect(card.center.x - face * 0.5f, card.y + P(9f), face, face), FaceOf(a, npc), a.ShownName, a == selectedBossAdventurer ? HudKit.Gold : HudKit.Light);
            HudKit.Badge(new Rect(card.x + P(9f), card.y + P(9f), P(25f), P(25f)), a.Rank);
            if (!own) HudKit.Smile(new Rect(card.xMax - P(31f), card.y + P(10f), P(22f), P(22f)), MoodStep(a));
            HudKit.Fit(new Rect(card.x, card.y + P(99f), card.width, P(26f)), OfficeName(a), 17f, HudKit.White, big: true, anchor: TextAnchor.MiddleCenter, pad: 6f);
            HudKit.Fit(new Rect(card.x, card.y + P(124f), card.width, P(20f)), Loc.T($"{DisplayText.ClassOf(a)} · nv {a.Level}", $"{DisplayText.ClassOf(a)} · Lv {a.Level}"), 13f, HudKit.Dim, anchor: TextAnchor.MiddleCenter, pad: 6f);
            HudKit.Fit(new Rect(card.x, card.y + P(147f), card.width, P(20f)), AdventurerLocationMarker(npc), 13f, HudKit.Light, anchor: TextAnchor.MiddleCenter, pad: 6f);
        }
        GUI.EndScrollView();

        if (selectedBossAdventurer != null)
        {
            bossRosterNpcs.TryGetValue(selectedBossAdventurer, out var chosen);
            DrawOfficeSheet(new Rect(page.xMax - sideW, page.y, sideW, page.height), selectedBossAdventurer, chosen);
        }
    }

    // Everything the register says of one of them: at the top who it is, then only what there is to say.
    void DrawOfficeSheet(Rect side, Adventurer a, AdventurerNpc npc)
    {
        HudKit.Side(side);
        bool own = a == guild.PlayerAdventurer;
        float x = side.x + P(20f), w = side.width - P(36f), y = side.y + P(14f), face = P(104f);
        HudKit.Face(new Rect(x, y, face, face), FaceOf(a, npc), a.ShownName, HudKit.Gold);
        float tx = x + face + P(16f), tw = w - face - P(16f) - P(56f);
        HudKit.Fit(new Rect(tx, y + P(6f), tw, P(34f)), OfficeName(a), 24f, HudKit.White, big: true);
        HudKit.Fit(new Rect(tx, y + P(40f), tw, P(22f)), Loc.T($"{DisplayText.ClassOf(a)} · nivel {a.Level}", $"{DisplayText.ClassOf(a)} · level {a.Level}") + (a.IsHero ? Loc.T(" · Héroe", " · Hero") : ""), 14f, HudKit.Dim);
        HudKit.Text(new Rect(tx, y + P(64f), tw, P(26f)), Currency.Format(a.Copper), 18f, HudKit.Pale, big: true);
        HudKit.Badge(new Rect(side.xMax - P(64f), y + P(6f), P(46f), P(46f)), a.Rank);
        y += face + P(12f);

        bool canModerate = BossRole && Guild.IsChatViewer(a);
        float buttonsH = P(npc && !npc.PlayerAvatar ? 44f : 0f) + (canModerate ? P(38f) : 0f) + (renamingAdventurer == a ? P(renameError == null ? 40f : 60f) : 0f);
        var view = new Rect(x, y, w, side.yMax - y - buttonsH - P(14f));
        bossSheetScroll = HudKit.BeginScroll(view, bossSheetScroll, bossSheetHeight, out var inner);
        float yy = 0f, iw = inner.width;
        if (!own && Guild.IsDiscontent(a))
        {
            var box = new Rect(0f, yy, iw, P(46f));
            HudKit.Card(box, HudKit.Danger, new Color(0.75f, 0.12f, 0.25f, 0.28f));
            HudKit.Smile(new Rect(box.x + P(11f), box.y + P(9f), P(27f), P(27f)), -1);
            HudKit.Text(new Rect(box.x + P(50f), box.y + P(3f), iw, P(22f)), Capital(DiscontentWord(a)), 15.5f, HudKit.Danger, big: true);
            HudKit.Text(new Rect(box.x + P(50f), box.y + P(23f), iw - P(54f), P(18f)), Loc.T($"felicidad {a.Happiness} de {Guild.MaxHappiness} · si llega a 0, se va", $"morale {a.Happiness} of {Guild.MaxHappiness} · at 0 they leave"), 12.5f, HudKit.White);
            yy += P(56f);
        }
        void Say(string label, string value, Color? color = null) => yy = HudKit.Fact(0f, yy, iw, label, value, color);
        Say(Loc.T("Ahora", "Now"), npc ? DisplayText.Of(npc.Current) : Loc.T("en el gremio", "in the hall"));
        if (!own && DisplayText.MoodText(guild, a) is string mood) Say(Loc.T("Ánimo", "Mood"), mood);
        if (!own && !Guild.IsDiscontent(a)) Say(Loc.T("Felicidad", "Morale"), a.Happiness.ToString(), a.Happiness >= Guild.StartHappiness ? HudKit.Good : HudKit.White);
        if (guild.KnowsGoalOf(a)) Say(Loc.T("Quiere", "Wants"), Goal(a));
        string traits = KnownTraitList(a);
        if (traits != "") Say(Loc.T("Es", "Is"), traits);
        if (GettingToKnow(a) is string more) yy = HudKit.Note(0f, yy, iw, more, HudKit.Light);

        yy = HudKit.Heading(0f, yy + P(4f), iw, Loc.T("Lleva", "Carrying"));
        yy = DrawOfficeBelongings(yy, iw, a, own);

        var jobs = new List<string>();
        for (int i = 0; i < GatherTuning.JobCount; i++)
            if (a.JobLevel((GatherJob)i) > GatherTuning.MinLevel) jobs.Add($"{DisplayText.Of((GatherJob)i)} {a.JobLevel((GatherJob)i)}");
        for (int i = 0; i < ShowcaseTuning.MainJobCount; i++)
            if (a.MainJobLevel((MainJob)i) > 0) jobs.Add($"{DisplayText.Of((MainJob)i)} {a.MainJobLevel((MainJob)i)}");
        var home = guild.HomeOf(a);
        var shop = guild.ShopOf(a);
        var partner = guild.PartnerOf(a);
        var friends = guild.FriendsOf(a).Take(4).Select(OfficeName).ToList();
        var rivals = guild.RivalsOf(a).Take(4).Select(OfficeName).ToList();
        if (jobs.Count + friends.Count + rivals.Count > 0 || home != null || shop != null || partner != null)
        {
            yy = HudKit.Heading(0f, yy + P(4f), iw, Loc.T("Su vida", "Their life"));
            if (jobs.Count > 0) Say(Loc.T("Oficios", "Trades"), string.Join(", ", jobs));
            if (home != null) Say(Loc.T("Casa", "Home"), Loc.T($"parcela {home.Plot + 1}", $"plot {home.Plot + 1}"));
            if (shop != null)
            {
                Say(Loc.T("Tienda", "Shop"), $"{DisplayText.Of(shop.Trade)} · " + Loc.T($"parcela {shop.Plot + 1}", $"plot {shop.Plot + 1}"));
                Say(Loc.T("A la venta", "For sale"), Loc.T(SpanishText.Count(shop.ShopForSale.Values.Sum(), "cosa", "cosas"), SpanishText.Count(shop.ShopForSale.Values.Sum(), "good", "goods"))
                    + (shop.Weapons.Count > 0 ? ", " + Loc.T(SpanishText.Count(shop.Weapons.Count, "arma", "armas"), SpanishText.Count(shop.Weapons.Count, "weapon", "weapons")) : "")
                    + (shop.Armour.Count > 0 ? ", " + Loc.T(SpanishText.Count(shop.Armour.Count, "pieza de armadura", "piezas de armadura"), SpanishText.Count(shop.Armour.Count, "armour piece", "armour pieces")) : ""));
                Say(Loc.T("Depósito", "Stockroom"), Loc.T($"{shop.ShopStock.Values.Sum()} de {Guild.ShopStockCap}", $"{shop.ShopStock.Values.Sum()} of {Guild.ShopStockCap}")
                    + (shop.Trade == Trade.Smith ? Loc.T($" · chatarra {shop.Scrap.Count} de {Guild.ScrapCapacity}", $" · scrap {shop.Scrap.Count} of {Guild.ScrapCapacity}") : ""));
            }
            if (partner != null) Say(Loc.T("Pareja", "Partner"), OfficeName(partner));
            if (friends.Count > 0) Say(Loc.T("Amigos", "Friends"), string.Join(", ", friends), HudKit.Good);
            if (rivals.Count > 0) Say(Loc.T("Rivales", "Rivals"), string.Join(", ", rivals), HudKit.Danger);
        }
        if (Event.current.type == EventType.Repaint) bossSheetHeight = yy;
        GUI.EndScrollView();

        float by = side.yMax - buttonsH - P(6f);
        if (npc && !npc.PlayerAvatar)
        {
            if (HudKit.Button(new Rect(x, by, w * 0.62f, P(34f)), Loc.T("Invitar al grupo", "Invite to party"), HudKit.Look.Gold)) InviteToGroup(npc);
            if (HudKit.Button(new Rect(x + w * 0.62f + P(10f), by, w * 0.38f - P(10f), P(34f)), Loc.T("Hablar", "Talk"))) TalkWith(npc);
            by += P(44f);
        }
        if (canModerate) DrawOfficeModeration(new Rect(x, by, w, P(30f)), a);
    }

    // What they wear and carry, as pictures; the mouse over one says what it is.
    float DrawOfficeBelongings(float y, float w, Adventurer a, bool own)
    {
        float side = P(50f), gap = P(8f), x = 0f, top = y;
        void Put(Texture icon, string count, string title, string body, Color? edge = null)
        {
            if (x + side > w) { x = 0f; top += side + gap; }
            var r = new Rect(x, top, side, side);
            HudKit.Well(r, icon, count, edge);
            HudKit.Tip(r, title, body);
            x += side + gap;
        }
        foreach (var weapon in new[] { a.MainHand, a.OffHand })
            if (weapon != null && !weapon.Bare) Put(GearIcons.OfWeapon(weapon), null, DisplayText.WeaponName(weapon), WeaponDetail(weapon), WeaponModel.RarityColor[(int)weapon.Rarity]);
        foreach (var piece in own ? guild.PlayerGear.Armour : a.Armour)
            if (piece != null) Put(GearIcons.Of(piece), null, GearText.Name(piece), string.Join("\n", GearText.StatLines(piece)), GearText.RarityColor(piece));
        void Thing(string id, int count)
        {
            if (count <= 0) return;
            string name = ResourceText.Name(guild, id, plural: count != 1);
            Put(GearIcons.OfResource(id), count > 1 ? count.ToString() : null, Capital(string.IsNullOrEmpty(name) ? id : name), Loc.T($"Lleva {count}", $"Carries {count}"));
        }
        var gear = guild.PlayerGear;
        Thing(NeedsTuning.BreadId, own ? gear.CountResource(NeedsTuning.BreadId) : a.Bread);
        Thing(ShowcaseTuning.FullCanteenId, own ? gear.CountResource(ShowcaseTuning.FullCanteenId) : a.Water);
        Thing(ShowcaseTuning.CanteenId, own ? gear.CountResource(ShowcaseTuning.CanteenId) : a.EmptyCanteens);
        Thing(Guild.PotionId, a.Potions);
        Thing(Guild.AntidoteId, a.Antidotes);
        if (a.MainJobLevel(MainJob.Cook) > 0) Thing(NeedsTuning.WheatId, own ? gear.CountResource(NeedsTuning.WheatId) : a.Wheat);
        if (a.BigPack) Thing(Guild.BigPackId, 1);
        foreach (var pair in a.Pack.Where(p => p.Value > 0).OrderByDescending(p => p.Value)) Thing(pair.Key, pair.Value);
        if (x == 0f && top == y) return HudKit.Note(0f, y, w, Loc.T("Nada encima.", "Nothing on them."));
        return top + side + P(8f);
    }

    static string WeaponDetail(Weapon w) =>
        string.Join("\n", new[] { DisplayText.Of(w.Rarity), DisplayText.Traits(w) }.Concat(GearText.WeaponMagicLines(w).Select(l => l.text)));

    // The chat's viewers can be renamed or sent away from here.
    void DrawOfficeModeration(Rect r, Adventurer a)
    {
        float half = (r.width - P(10f)) * 0.5f;
        if (renamingAdventurer == a)
        {
            var e = Event.current;
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl() == "rename_viewer";
            GUI.SetNextControlName("rename_viewer");
            renameInput = GUI.TextField(new Rect(r.x, r.y, r.width, P(32f)), renameInput ?? "", ChatCommands.MaxNameLength, UiTheme.Window);
            if (focusRename) { GUI.FocusControl("rename_viewer"); focusRename = false; }
            float y = r.y + P(38f);
            if (!string.IsNullOrEmpty(renameError)) y = HudKit.Note(r.x, y, r.width, renameError, HudKit.Danger);
            bool accept = HudKit.Button(new Rect(r.x, y, half, P(30f)), Loc.T("Aceptar", "Confirm"), HudKit.Look.Gold);
            bool cancel = HudKit.Button(new Rect(r.x + half + P(10f), y, half, P(30f)), Loc.T("Cancelar", "Cancel"), HudKit.Look.Dark);
            if (cancel) CloseRenameInput();
            else if (accept || enter)
            {
                if (TryRenameViewer(a, renameInput, out string err)) CloseRenameInput();
                else renameError = err;
            }
            if (enter) e.Use();
            return;
        }
        if (HudKit.Button(new Rect(r.x, r.y, half, r.height), Loc.T("Renombrar", "Rename"), HudKit.Look.Dark)) StartRenameViewer(a);
        bool confirming = confirmRemoveAdventurer == a;
        if (!HudKit.Button(new Rect(r.x + half + P(10f), r.y, half, r.height), confirming ? Loc.T("Sí, quitar", "Yes, dismiss") : Loc.T("Quitar del gremio", "Dismiss"), confirming ? HudKit.Look.Red : HudKit.Look.Dark)) return;
        if (!confirming) { confirmRemoveAdventurer = a; HudKit.Settle(); return; } // the question is read before it is answered
        confirmRemoveAdventurer = null;
        RemoveViewerFromGuild(a);
        selectedBossAdventurer = null;
    }

    // ---------- Guild ----------

    // What the next rank brings, from the same rules that open it.
    List<string> NextRankOpens()
    {
        var list = new List<string>();
        if (guild.Rank >= Rank.S) return list;
        var next = guild.Rank + 1;
        if (next <= Guild.MaxContractRank) list.Add(Loc.T($"Contratos y mazmorras de rango {next}", $"Rank {next} contracts and dungeons"));
        for (int level = 2; level <= CounterRules.MaxLevel; level++)
            if (CounterRules.Of(level).Rank == next) list.Add(Loc.T($"Mostrador de nivel {level}", $"Counter level {level}"));
        for (int t = Guild.MinReceptionistTier; t <= Guild.MaxReceptionistTierCap; t++)
            if (Guild.UnlockRankForReceptionistTier(t) == next) list.Add(Loc.T($"Recepcionista {ReceptionistTierName(t)}", $"Receptionist: {ReceptionistTierName(t)}"));
        return list;
    }

    void DrawOfficeGuild(Rect page)
    {
        float x = page.x, y = page.y + P(8f), w = page.width, gap = P(12f);
        bool top = guild.Rank >= Rank.S;

        HudKit.Badge(new Rect(x + P(10f), y, P(100f), P(100f)), guild.Rank);
        float bx = x + P(152f), bw = P(520f);
        HudKit.Fit(new Rect(bx, y, bw, P(30f)), top ? Loc.T($"{guild.Reputation} de reputación", $"{guild.Reputation} reputation")
            : Loc.T($"{guild.Reputation} de {guild.NextRankReputation} de reputación", $"{guild.Reputation} of {guild.NextRankReputation} reputation"), 21f, HudKit.White, big: true);
        HudKit.Bar(new Rect(bx, y + P(38f), bw, P(20f)), top ? 1f : guild.Reputation / (float)Mathf.Max(1, guild.NextRankReputation), HudKit.Gold);
        HudKit.Text(new Rect(bx, y + P(66f), bw, P(22f)), top ? Loc.T("El gremio está en el rango más alto.", "The guild holds the highest rank.")
            : Loc.T($"Faltan <color=#ffd968>{Math.Max(0, guild.NextRankReputation - guild.Reputation)}</color> para el rango {guild.Rank + 1}", $"<color=#ffd968>{Math.Max(0, guild.NextRankReputation - guild.Reputation)}</color> to go for rank {guild.Rank + 1}"), 14.5f, HudKit.White);
        HudKit.Fit(new Rect(bx, y + P(86f), bw, P(20f)), CalendarLine(), 12.5f, HudKit.Dim);
        var opens = NextRankOpens();
        if (opens.Count > 0)
        {
            var box = new Rect(bx + bw + P(30f), y - P(6f), page.xMax - bx - bw - P(30f), P(112f));
            HudKit.Card(box);
            HudKit.Text(new Rect(box.x + P(14f), box.y + P(6f), box.width, P(24f)), Loc.T($"El rango {guild.Rank + 1} abre", $"Rank {guild.Rank + 1} opens"), 15.5f, HudKit.Light, big: true);
            HudKit.Text(new Rect(box.x + P(14f), box.y + P(32f), box.width - P(24f), P(76f)), string.Join("\n", opens), 13.5f, HudKit.White, anchor: TextAnchor.UpperLeft, wrap: true);
        }

        y += P(122f);
        float fw = (w - gap * 3f) / 4f, fh = P(56f);
        int night = guild.OpenNightContracts, decor = AmbienceRules.HappinessPerDay(guild.Ambience), toNext = AmbienceRules.ToNextHappiness(guild.Ambience);
        HudKit.Figure(new Rect(x, y, fw, fh), Loc.T("Aventureros", "Adventurers"), $"{guild.Adventurers.Count}/{guild.Capacity}");
        HudKit.Figure(new Rect(x + (fw + gap), y, fw, fh), Loc.T("Contratos abiertos", "Open contracts"), ContractList.Count(guild).ToString(), night == 0 ? null
            : Loc.T($"{night} {(night == 1 ? "nocturno" : "nocturnos")}", $"{night} at night") + (guild.IsNight ? "" : Loc.T($", desde las {Guild.PhaseHours[(int)DayPhase.Night]}", $", from {Guild.PhaseHours[(int)DayPhase.Night]}:00")));
        var amb = new Rect(x + (fw + gap) * 2f, y, fw, fh);
        HudKit.Figure(amb, Loc.T("Ambiente", "Ambience"), guild.Ambience.ToString(), decor > 0 ? Loc.T($"+{decor} felicidad por día", $"+{decor} morale a day") : Loc.T($"faltan {toNext}", $"{toNext} to go"));
        HudKit.Tip(amb, Loc.T("Ambiente", "Ambience"), Loc.T("Lo dan los adornos y muebles que coloques. Sube la felicidad de todos cada día.", "It comes from the decorations and furniture you place. It raises everyone's morale each day.")
            + (toNext > 0 ? Loc.T($"\nFaltan {toNext} para +{decor + 1} por día.", $"\n{toNext} more for +{decor + 1} a day.") : Loc.T("\nYa está al máximo.", "\nAlready at its best.")));
        var kingdom = Kingdoms.Of(guild.Kingdom);
        var land = new Rect(x + (fw + gap) * 3f, y, fw, fh);
        HudKit.Figure(land, Loc.T("Reino", "Kingdom"), KingdomName(kingdom), guild.Kingdom == KingdomId.None ? null : Loc.T("ver ventajas", "see its perks"));
        HudKit.Tip(land, KingdomName(kingdom), (guild.Kingdom == KingdomId.None ? "" : Loc.T($"Capital: {KingdomCapital(kingdom)}\nImpuesto de venta: {Mathf.RoundToInt((float)(kingdom.SaleTax * 100.0))} %\n", $"Capital: {KingdomCapital(kingdom)}\nSales tax: {Mathf.RoundToInt((float)(kingdom.SaleTax * 100.0))}%\n")
                + $"<color=#5fdc8c>{KingdomProText(kingdom)}</color>\n<color=#ff8f98>{KingdomConText(kingdom)}</color>\n\n")
            + Loc.T($"Tasación del gremio: acierta el {guild.Precision:P0}\nParte del gremio en cada contrato: {guild.Commission:P0}\nPago de los contratos: ×{guild.RewardMultiplier:0.0}",
                $"The guild's appraisal: {guild.Precision:P0} right\nThe guild's share of each contract: {guild.Commission:P0}\nContract pay: ×{guild.RewardMultiplier:0.0}"));

        y += fh + P(18f);
        float half = (w - P(26f)) * 0.5f;
        float ly = DrawOfficeReceptionists(x, y, half);
        float ry = DrawOfficeCounter(x + half + P(26f), y, half);

        var outing = new Rect(x, page.yMax - P(62f), w, P(56f));
        HudKit.Card(outing, HudKit.Gold);
        HudKit.Text(new Rect(outing.x + P(18f), outing.y + P(5f), P(400f), P(26f)), Loc.T("Salir en persona", "Head out yourself"), 18f, HudKit.White, big: true);
        HudKit.Text(new Rect(outing.x + P(18f), outing.y + P(29f), P(420f), P(20f)), Loc.T("Elige destino y compañeros", "Pick a place and your companions"), 13f, HudKit.Dim);
        float bh = P(36f), by = outing.y + P(10f), right = outing.xMax - P(18f);
        if (HudKit.Button(new Rect(right - P(150f), by, P(150f), bh), Loc.T("Salir", "Go"), HudKit.Look.Gold, key: "O")) LeaveOfficeFor(OfficeExit.Outing);
        right -= P(168f);
        if (HudKit.Button(new Rect(right - P(130f), by, P(130f), bh), Loc.T("Poblado", "Town"), HudKit.Look.Dark, key: "I")) LeaveOfficeFor(OfficeExit.Town);
        if (HudKit.Button(new Rect(right - P(270f), by, P(130f), bh), Loc.T("Hazañas", "Deeds"), HudKit.Look.Dark, key: "M")) LeaveOfficeFor(OfficeExit.Deeds);
        if (HudKit.Button(new Rect(right - P(410f), by, P(130f), bh), Loc.T("Partes", "Reports"), HudKit.Look.Dark, key: "L")) LeaveOfficeFor(OfficeExit.Reports);
    }

    enum OfficeExit { Outing, Town, Deeds, Reports }

    // The letters drawn on those four buttons.
    void OfficeGuildKeys(Keyboard k)
    {
        if (k.oKey.wasPressedThisFrame) LeaveOfficeFor(OfficeExit.Outing);
        else if (k.iKey.wasPressedThisFrame) LeaveOfficeFor(OfficeExit.Town);
        else if (k.mKey.wasPressedThisFrame) LeaveOfficeFor(OfficeExit.Deeds);
        else if (k.lKey.wasPressedThisFrame) LeaveOfficeFor(OfficeExit.Reports);
    }

    void LeaveOfficeFor(OfficeExit to)
    {
        CloseBossMenu();
        showTown = to == OfficeExit.Town;
        showWall = to == OfficeExit.Deeds;
        showReports = to == OfficeExit.Reports;
        if (to == OfficeExit.Outing) OpenOutingPanel();
    }

    float DrawOfficeReceptionists(float x, float y, float w)
    {
        int max = MaxWindowCount(), dismiss = -1, hire = -1;
        y = HudKit.Heading(x, y, w, Loc.T($"Recepcionistas · {Mathf.Min(guild.Receptionists.Count, max)} de {max} {(max == 1 ? "ventanilla" : "ventanillas")}", $"Receptionists · {Mathf.Min(guild.Receptionists.Count, max)} of {max} desks"));
        float rowH = P(44f), btnW = P(112f);
        for (int i = 0; i < guild.Receptionists.Count; i++)
        {
            var shift = guild.Receptionists[i];
            int minutes = Math.Max(0, Mathf.FloorToInt((float)(Math.Max(0.0, shift.ShiftEnd - guild.ElapsedHours) * 60.0 + 0.5)));
            var row = new Rect(x, y, w, rowH);
            HudKit.Card(row, HudKit.Good);
            HudKit.Text(new Rect(x + P(14f), y, w, rowH), ReceptionistTierName(shift.Tier), 16f, HudKit.White, big: true);
            HudKit.Text(new Rect(x + P(130f), y, w, rowH), Loc.T($"le quedan {minutes / 60} h {minutes % 60:00} min", $"{minutes / 60}h {minutes % 60:00}m left"), 13f, HudKit.Dim);
            var button = new Rect(row.xMax - btnW - P(12f), y + P(7f), btnW, P(30f));
            if (HudKit.Button(button, Loc.T("Despedir", "Dismiss"), HudKit.Look.Dark, size: 14f)) dismiss = i;
            HudKit.Tip(button, Loc.T("Despedir", "Dismiss"), Loc.T("Lo que ya le pagaste no se devuelve.", "What you already paid is not returned."));
            y += rowH + P(6f);
        }
        var later = new List<string>();
        bool window = guild.Receptionists.Count < max;
        for (int t = Guild.MinReceptionistTier; t <= Guild.MaxReceptionistTierCap; t++)
        {
            if (t > guild.MaxReceptionistTier) { later.Add(Loc.T($"{ReceptionistTierName(t)} (rango {Guild.UnlockRankForReceptionistTier(t)})", $"{ReceptionistTierName(t)} (rank {Guild.UnlockRankForReceptionistTier(t)})")); continue; }
            if (!window) continue;
            int price = Guild.ReceptionistPrice(t);
            var row = new Rect(x, y, w, rowH);
            HudKit.Card(row);
            HudKit.Text(new Rect(x + P(14f), y, w, rowH), ReceptionistTierName(t), 16f, HudKit.White, big: true);
            HudKit.Text(new Rect(x + P(130f), y, w, rowH), Loc.T($"{Guild.ProcessSeconds(t):0} s por solicitud · {Currency.Format(price)}", $"{Guild.ProcessSeconds(t):0} s a request · {Currency.Format(price)}"), 13f, guild.Copper >= price ? HudKit.Dim : HudKit.Danger);
            if (HudKit.Button(new Rect(row.xMax - btnW - P(12f), y + P(7f), btnW, P(30f)), Loc.T("Contratar", "Hire"), HudKit.Look.Gold, guild.Copper >= price && GuildHall.HasCounterPlaced, size: 14f)) hire = t;
            y += rowH + P(6f);
        }
        if (!window) y = HudKit.Note(x, y, w, Loc.T("Todas las ventanillas están atendidas.", "Every desk is served."));
        else if (!GuildHall.HasCounterPlaced) y = HudKit.Note(x, y, w, Loc.T("Primero coloca el mostrador.", "Place the counter first."));
        if (later.Count > 0) y = HudKit.Note(x, y, w, Loc.T("Más adelante: ", "Later on: ") + string.Join(", ", later), size: 12.5f);
        HudKit.Note(x, y, w, Loc.T("Al atender: ", "At the desk: ") + PolicyName(guild.Policy), size: 12.5f);
        if (dismiss >= 0 || hire >= 0) HudKit.Settle(); // the rows move: "Contratar" leaves a "Despedir" in its place
        if (dismiss >= 0) DismissReceptionistAt(dismiss);
        else if (hire >= 0) HireReceptionistTier(hire);
        return y;
    }

    float DrawOfficeCounter(float x, float y, float w)
    {
        int level = guild.CounterLevel;
        y = HudKit.Heading(x, y, w, Loc.T($"Mostrador · {level} {(level == 1 ? "fila" : "filas")} de misiones y tienda", $"Counter · {level} {(level == 1 ? "queue" : "queues")} and shop"));
        var lack = guild.CounterUpgradeLack();
        var card = new Rect(x, y, w, P(94f));
        HudKit.Card(card, lack == Guild.UpgradeLack.None ? HudKit.Gold : (Color?)null);
        if (lack == Guild.UpgradeLack.Maxed)
        {
            HudKit.Text(new Rect(card.x + P(14f), card.y, w, card.height), Loc.T($"Nivel {level}, el más alto", $"Level {level}, the highest"), 18f, HudKit.White, big: true);
            return card.yMax;
        }
        var next = CounterRules.Of(level + 1);
        HudKit.Text(new Rect(card.x + P(14f), card.y + P(8f), w, P(28f)), Loc.T($"Nivel {level} <color=#ffd968>» {level + 1}</color>", $"Level {level} <color=#ffd968>» {level + 1}</color>"), 19f, HudKit.White, big: true);
        float cx = card.x + P(14f), cy = card.y + P(46f);
        void Cost(string text, bool ok, string resource = null)
        {
            if (resource != null)
            {
                if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(cx, cy, P(30f), P(30f)), GearIcons.OfResource(resource), ScaleMode.ScaleToFit);
                cx += P(33f);
            }
            HudKit.Text(new Rect(cx, cy, w, P(30f)), text, 15f, ok ? HudKit.White : HudKit.Danger);
            cx += HudKit.Measure(text, 15f).x + P(16f);
        }
        Cost(Loc.T($"Rango {next.Rank}", $"Rank {next.Rank}"), guild.Rank >= next.Rank);
        Cost(Currency.Format(guild.CounterUpgradeCost), guild.Copper >= guild.CounterUpgradeCost);
        Cost(next.Wood.ToString(), guild.Stored(Guild.WoodId) >= next.Wood, Guild.WoodId);
        if (next.Stone > 0) Cost(next.Stone.ToString(), guild.Stored(Guild.StoneId) >= next.Stone, Guild.StoneId);
        bool placed = PlacedCounter >= 0, can = lack == Guild.UpgradeLack.None && placed;
        if (HudKit.Button(new Rect(card.xMax - P(134f), card.y + P(30f), P(120f), P(34f)), Loc.T("Mejorar", "Upgrade"), HudKit.Look.Gold, can)) UpgradeCounter();
        HudKit.Tip(card, Loc.T("Mejorar el mostrador", "Upgrade the counter"), Loc.T($"Suma una fila más de misiones y otra ventanilla para una recepcionista.\nLa madera y la piedra salen del almacén.", "Adds one more queue and another desk for a receptionist.\nThe wood and stone come from storage.")
            + (placed ? "" : Loc.T("\nPrimero coloca el mostrador.", "\nPlace the counter first.")));
        return card.yMax;
    }

    // ---------- Money ----------

    void DrawOfficeMoney(Rect page)
    {
        float gap = P(18f), w = (page.width - gap * 2f) / 3f, y = page.y + P(6f), h = P(140f);
        void Pile(int i, string label, string value, string note, Color line)
        {
            var r = new Rect(page.x + i * (w + gap), y, w, h);
            HudKit.Card(r, line);
            HudKit.Text(new Rect(r.x + P(18f), r.y + P(10f), w, P(24f)), label, 15f, HudKit.Dim);
            HudKit.Fit(new Rect(r.x + P(18f), r.y + P(38f), w - P(30f), P(52f)), value, 36f, HudKit.Pale, big: true);
            HudKit.Fit(new Rect(r.x + P(18f), r.y + P(100f), w - P(30f), P(24f)), note, 13.5f, HudKit.Dim);
        }
        Pile(0, Loc.T("Caja del gremio", "Guild coffers"), Currency.Format(guild.Copper), Loc.T("Paga contratos, muebles y pedidos", "Pays contracts, furniture and orders"), HudKit.Gold);
        Pile(1, Loc.T("Tu bolsa", "Your purse"), Currency.Format(guild.BossCopper), Loc.T($"+{Currency.Format(guild.BossSalary)} cada amanecer, de la Corona", $"+{Currency.Format(guild.BossSalary)} each dawn, from the Crown"), HudKit.Light);
        Pile(2, Loc.T("Recursos para vender", "Resources to sell"), guild.SaleValue > 0 ? Currency.Format(guild.SaleValue) : Loc.T("nada", "nothing"),
            guild.SaleValue > 0 ? Loc.T($"{guild.SaleUnits} {(guild.SaleUnits == 1 ? "unidad" : "unidades")}, al precio de hoy", $"{guild.SaleUnits} {(guild.SaleUnits == 1 ? "unit" : "units")}, at today's price")
            : guild.StockUnits > 0 ? Loc.T("Nada del almacén es para la Corona", "Nothing in storage is for the Crown") : Loc.T("El almacén está vacío", "Storage is empty"), HudKit.Light);

        y += h + P(20f);
        float hy = HudKit.Heading(page.x, y, w * 2f + gap, Loc.T("Pasar de tu bolsa a la caja", "From your purse to the coffers"));
        for (int i = 0; i < TillContributions.Length; i++)
        {
            int amount = TillContributions[i];
            if (HudKit.Button(new Rect(page.x + i * P(140f), hy + P(4f), P(128f), P(38f)), Currency.Format(amount), HudKit.Look.Blue, guild.BossCopper >= amount) && guild.ContributeToTill(amount))
            {
                Log(Loc.IsEnglish ? $"Deposited {Currency.Format(amount)} into guild coffers" : $"Aportaste {Currency.Format(amount)} a la caja del gremio", LogTab.Sales);
                Save();
            }
        }
        HudKit.Text(new Rect(page.x + TillContributions.Length * P(140f) + P(10f), hy + P(4f), P(280f), P(38f)), Loc.T("No se puede volver a sacar", "It cannot be taken back"), 13.5f, HudKit.Danger);
        float sx = page.x + (w + gap) * 2f;
        hy = HudKit.Heading(sx, y, w, Loc.T("A la Corona", "To the Crown"));
        if (HudKit.Button(new Rect(sx, hy + P(4f), w, P(38f)), guild.SaleValue > 0 ? Loc.T($"Vender todo por {Currency.Format(guild.SaleValue)}", $"Sell all for {Currency.Format(guild.SaleValue)}") : Loc.T("Nada para vender", "Nothing to sell"), HudKit.Look.Gold, guild.SaleValue > 0))
            SellResourcesToCrown();

        y = hy + P(66f);
        float half = (page.width - gap) * 0.5f;
        var loan = new Rect(page.x, y, half, page.yMax - y - P(8f));
        HudKit.Card(loan, guild.Debt > 0 ? HudKit.Danger : (Color?)null);
        float lx = loan.x + P(18f);
        HudKit.Text(new Rect(lx, loan.y + P(10f), half, P(28f)), Loc.T("Préstamo de la Corona", "Crown loan"), 18f, HudKit.White, big: true);
        if (guild.Debt > 0)
        {
            HudKit.Text(new Rect(lx, loan.y + P(46f), half, P(20f)), Loc.T("Todavía debes", "You still owe"), 13.5f, HudKit.Dim);
            HudKit.Text(new Rect(lx, loan.y + P(68f), half, P(40f)), Currency.Format(guild.Debt), 28f, HudKit.Danger, big: true);
            HudKit.Note(lx, loan.y + P(122f), half - P(36f), Loc.T("La Corona se queda hasta el 25 % de cada pago hasta saldarla. No presta otra vez mientras tanto.", "The Crown keeps up to 25% of each payment until it is settled, and lends nothing more meanwhile."), size: 13.5f);
        }
        else
        {
            HudKit.Text(new Rect(lx, loan.y + P(46f), P(150f), P(20f)), Loc.T("Recibes", "You get"), 13.5f, HudKit.Dim);
            HudKit.Text(new Rect(lx, loan.y + P(68f), P(150f), P(40f)), Currency.Format(guild.Loan), 28f, HudKit.Pale, big: true);
            HudKit.Text(new Rect(lx + P(160f), loan.y + P(68f), P(50f), P(40f)), "»", 28f, HudKit.Light, big: true);
            HudKit.Text(new Rect(lx + P(220f), loan.y + P(46f), P(150f), P(20f)), Loc.T("Devuelves", "You repay"), 13.5f, HudKit.Dim);
            HudKit.Text(new Rect(lx + P(220f), loan.y + P(68f), P(200f), P(40f)), Currency.Format(guild.DebtPerLoan), 28f, HudKit.Pale, big: true);
            HudKit.Note(lx, loan.y + P(122f), half - P(190f), Loc.T("Se descuenta solo de tus pagos, hasta un 25 % de cada uno", "Taken from your payments, up to 25% of each"), size: 13.5f);
            if (HudKit.Button(new Rect(loan.xMax - P(158f), loan.yMax - P(52f), P(140f), P(36f)), Loc.T("Pedir", "Borrow"))) RequestLoanFromCrown();
        }

        var crown = new Rect(page.x + half + gap, y, half, loan.height);
        var order = guild.ActiveCrownOrder;
        HudKit.Card(crown, order != null ? HudKit.Gold : (Color?)null, order != null ? new Color(1f, 0.78f, 0.24f, 0.10f) : (Color?)null);
        float ox = crown.x + P(18f);
        HudKit.Text(new Rect(ox, crown.y + P(10f), half, P(28f)), Loc.T("Pedido de la Corona", "Crown order"), 18f, HudKit.White, big: true);
        if (order == null)
        {
            HudKit.Note(ox, crown.y + P(46f), half - P(36f), Loc.T("Hoy no pide nada. Cuando pida algo, lo paga mejor.", "Nothing asked today. When it asks for something, it pays better."), size: 13.5f);
            return;
        }
        string wanted = ResourceText.Name(guild, order.ResourceId, plural: true);
        int days = Math.Max(0, order.EndDay - guild.Day);
        HudKit.Well(new Rect(ox, crown.y + P(48f), P(84f), P(84f)), GearIcons.OfResource(order.ResourceId));
        HudKit.Text(new Rect(ox + P(102f), crown.y + P(48f), half, P(28f)), Capital(string.IsNullOrEmpty(wanted) ? order.ResourceId : wanted), 18f, HudKit.White, big: true);
        HudKit.Text(new Rect(ox + P(102f), crown.y + P(78f), half, P(22f)), Loc.T($"{order.Delivered} de {order.Wanted} entregados", $"{order.Delivered} of {order.Wanted} delivered"), 14.5f, HudKit.White);
        HudKit.Text(new Rect(ox + P(102f), crown.y + P(102f), half, P(22f)), days == 0 ? Loc.T("vence hoy", "last day") : days == 1 ? Loc.T("queda 1 día", "1 day left") : Loc.T($"quedan {days} días", $"{days} days left"), 14.5f, HudKit.Danger);
    }

    // ---------- Purchases ----------

    bool officeBuyback;
    string selectedSupply;
    Vector2 buybackScroll;

    void DrawOfficePurchases(Rect page)
    {
        officeBuyback = HudKit.Tabs(page.x, page.y, new[] { Loc.T("Pedidos", "Orders"), Loc.T("Lo que compra el gremio", "What the guild buys") }, officeBuyback ? 1 : 0) == 1;
        if (officeBuyback) { DrawOfficeBuyback(new Rect(page.x, page.y + P(44f), page.width, page.height - P(44f))); return; }

        float sideW = P(420f), leftW = page.width - sideW - P(26f);
        HudKit.Text(new Rect(page.x, page.y, leftW, P(28f)), Loc.T($"Caja {Currency.Format(guild.Copper)}", $"Coffers {Currency.Format(guild.Copper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
        var tabs = (SupplyTab[])Enum.GetValues(typeof(SupplyTab));
        var chosen = (SupplyTab)HudKit.Tabs(page.x, page.y + P(40f), tabs.Select(SupplyTabLabel).ToArray(), (int)supplyTab, size: 13.5f);
        if (chosen != supplyTab) { supplyTab = chosen; supplyScroll = Vector2.zero; selectedSupply = null; }
        bool armour = supplyTab == SupplyTab.Armour;
        HudKit.Text(new Rect(page.x, page.y + P(40f), leftW, P(28f)), armour ? Loc.T($"Armaduras {guild.ArmourStorage.Count} de {guild.ArmourStorageCapacity}", $"Armour {guild.ArmourStorage.Count} of {guild.ArmourStorageCapacity}")
            : Loc.T($"Almacén {guild.StockUnits} de {guild.StockCapacity}", $"Storage {guild.StockUnits} of {guild.StockCapacity}"), 13.5f, HudKit.Dim, anchor: TextAnchor.MiddleRight);
        var view = new Rect(page.x, page.y + P(80f), leftW, page.height - P(80f) - P(30f));
        var side = new Rect(page.xMax - sideW, page.y, sideW, page.height);
        if (armour && !guild.CrownArmourPack)
        {
            HudKit.Note(view.x, view.y + P(20f), view.width, Loc.T("Primero compra el Pack inicial de la Corona en la tienda, en Armaduras.", "First buy the Crown Starter Pack at the shop, under Armour."), HudKit.White, 16f);
            return;
        }
        var ids = SupplyIds();
        if (selectedSupply == null || !ids.Contains(selectedSupply)) selectedSupply = ids.FirstOrDefault();
        supplyScroll = DrawThings(view, supplyScroll, 5, 148f, ids.Count, (i, r) =>
        {
            string id = ids[i];
            int stored = guild.Stored(id);
            if (HudKit.Tile(r, SupplyIcon(id), SupplyName(id), Currency.Format(guild.SupplyCost(id)), stored > 0 ? Loc.T($"tienes {stored}", $"{stored} stored") : null, id == selectedSupply)) selectedSupply = id;
        });
        if (guild.SupplyOrders.Count > 0)
            HudKit.Fit(new Rect(page.x, page.yMax - P(24f), leftW, P(22f)), Loc.T("En camino: ", "On its way: ") + string.Join(", ", guild.SupplyOrders.Select(o => $"{o.Units} × {SupplyName(o.Id)}")), 13.5f, HudKit.Good);
        HudKit.Side(side);
        if (selectedSupply != null) DrawSupplySheet(side, selectedSupply);
    }

    // A grid of things to choose, scrolled. draw gets the index and its rectangle.
    internal static Vector2 DrawThings(Rect view, Vector2 at, int columns, float height, int count, Action<int, Rect> draw)
    {
        float gap = HudKit.Px(10f), h = HudKit.Px(height);
        at = HudKit.BeginScroll(view, at, (count + columns - 1) / columns * (h + gap) - gap, out var inner);
        float w = (inner.width - gap * (columns - 1)) / columns;
        for (int i = 0; i < count; i++)
        {
            var r = new Rect(i % columns * (w + gap), i / columns * (h + gap), w, h);
            if (r.yMax >= at.y && r.y <= at.y + view.height) draw(i, r);
        }
        GUI.EndScrollView();
        return at;
    }

    Texture SupplyIcon(string id) => Guild.IsArmourKind(id, out var weight, out var slot) ? (Guild.CrownPiece(weight, slot) is GearItem piece ? GearIcons.Of(piece) : null) : GearIcons.OfResource(id);

    void DrawSupplySheet(Rect side, string id)
    {
        bool armour = supplyTab == SupplyTab.Armour;
        int step = armour || supplyTab == SupplyTab.Books ? SupplyArmourStep : SupplyStep;
        int units = supplyUnits.TryGetValue(id, out int u) ? u : step;
        int daily = guild.StandingOrders.TryGetValue(id, out int d) ? d : 0;
        float x = side.x + P(20f), w = side.width - P(38f), y = side.y + P(18f);
        HudKit.Well(new Rect(x, y, P(112f), P(112f)), SupplyIcon(id), name: SupplyName(id));
        float tx = x + P(128f), tw = w - P(128f);
        HudKit.Text(new Rect(tx, y - P(4f), tw, P(52f)), SupplyName(id), HudKit.Measure(SupplyName(id), 19f, true).x > tw ? 16f : 19f, HudKit.White, big: true, wrap: true);
        HudKit.Text(new Rect(tx, y + P(48f), tw, P(22f)), Loc.T($"{guild.Stored(id)} en el almacén", $"{guild.Stored(id)} in storage"), 13.5f, HudKit.Dim);
        int turn = HudKit.Stepper(new Rect(tx, y + P(76f), P(160f), P(34f)), units.ToString(), less: units > step, size: 20f);
        if (turn != 0) supplyUnits[id] = units + turn * step;
        y += P(130f);

        void Way(string title, string detail, int cost, string button, HudKit.Look look, string blocker, Action act)
        {
            var r = new Rect(x, y, w, P(100f));
            HudKit.Card(r, look == HudKit.Look.Gold ? HudKit.Gold : (Color?)null);
            HudKit.Text(new Rect(r.x + P(16f), r.y + P(6f), w, P(26f)), title, 17f, HudKit.White, big: true);
            HudKit.Fit(new Rect(r.x + P(16f), r.y + P(32f), w - P(150f), P(22f)), detail, 13f, HudKit.Dim);
            HudKit.Text(new Rect(r.x + P(16f), r.y + P(56f), w, P(28f)), Currency.Format(cost), 19f, HudKit.Pale, big: true);
            if (blocker != null) HudKit.Fit(new Rect(r.x + P(110f), r.y + P(60f), w - P(126f), P(22f)), blocker, 13f, HudKit.Danger, anchor: TextAnchor.MiddleRight);
            if (HudKit.Button(new Rect(r.xMax - P(130f), r.y + P(20f), P(114f), P(34f)), button, look, blocker == null)) act();
            y += r.height + P(12f);
        }
        void Order(bool urgent)
        {
            int cost = guild.SupplyCost(id, urgent) * units;
            if (!guild.OrderSupplies(id, units, urgent)) return;
            Log(Loc.IsEnglish ? $"Ordered from the Crown: {units} × {SupplyName(id)} for {Currency.Format(cost)}"
                : $"Pedido a la Corona: {units} × {SupplyName(id)} por {Currency.Format(cost)}", LogTab.Sales);
            Save();
        }
        int dawn = guild.SupplyCost(id), soon = guild.SupplyCost(id, true);
        Way(Loc.T("Al amanecer", "At dawn"), Loc.T($"{Currency.Format(dawn)} cada una", $"{Currency.Format(dawn)} each"), dawn * units, Loc.T("Pedir", "Order"), HudKit.Look.Gold, guild.SupplyBlocker(id, units), () => Order(false));
        Way(Loc.T("Urgente", "Urgent"), Loc.T($"en una hora, {Currency.Format(soon)} cada una", $"within the hour, {Currency.Format(soon)} each"), soon * units, Loc.T("Pedir", "Order"), HudKit.Look.Blue, guild.SupplyBlocker(id, units, true), () => Order(true));
        Way(Loc.T("Cada día", "Every day"), daily > 0 ? Loc.T($"se piden al amanecer si quedan menos de {daily}", $"ordered at dawn if fewer than {daily} are left") : Loc.T("mientras haya monedas y lugar", "while there is coin and room"), dawn * (daily > 0 ? daily : units),
            daily > 0 ? Loc.T("Dejar", "Stop") : Loc.T("Repetir", "Repeat"), HudKit.Look.Blue, null, () => { guild.SetStandingOrder(id, daily > 0 ? 0 : units); Save(); });
    }

    void DrawOfficeBuyback(Rect page)
    {
        float gap = P(18f), h = P(104f), third = (page.width - gap * 2f) / 3f, y = page.y;
        Rect Setting(int i, string title, string note)
        {
            var r = new Rect(page.x + i * (third + gap), y, third, h);
            HudKit.Card(r);
            HudKit.Text(new Rect(r.x + P(14f), r.y + P(6f), third, P(24f)), title, 15.5f, HudKit.White, big: true);
            HudKit.Fit(new Rect(r.x + P(14f), r.y + P(76f), third - P(24f), P(22f)), note, 12.5f, HudKit.Dim);
            return new Rect(r.x + P(14f), r.y + P(36f), third - P(30f), P(34f));
        }
        var box = Setting(0, Loc.T("Paga por los recursos", "Pays for resources"), Loc.T("del precio de la Corona", "of the Crown's price"));
        int turn = HudKit.Stepper(box, $"{guild.BuyShare} %", guild.BuyShare > Guild.MinBuyShare, guild.BuyShare < Guild.MaxBuyShare);
        if (turn != 0) ChangeBuyShare(turn);
        box = Setting(1, Loc.T("Paga por las armas", "Pays for weapons"), Loc.T($"de su valor · hoy al mercader: {guild.WeaponsToMerchantToday}, por {Currency.Format(guild.WeaponMerchantPaidToday)}", $"of their value · to the merchant today: {guild.WeaponsToMerchantToday}, for {Currency.Format(guild.WeaponMerchantPaidToday)}"));
        turn = HudKit.Stepper(box, $"{guild.WeaponBuyShare} %", guild.WeaponBuyShare > Guild.MinWeaponBuyShare, guild.WeaponBuyShare < Guild.MaxWeaponBuyShare);
        if (turn != 0) ChangeWeaponBuyShare(turn * Guild.WeaponBuyShareStep);
        box = Setting(2, Loc.T("Compra armas desde", "Buys weapons from"), "");
        turn = HudKit.Stepper(box, DisplayText.Of(guild.WeaponBuyMinRarity), guild.WeaponBuyMinRarity > Rarity.Common, guild.WeaponBuyMinRarity < ArmouryTuning.AlphaMaxRarity);
        if (turn != 0) ChangeWeaponBuyMinRarity(turn);
        var top = new Rect(box.x, y + P(75f), box.width, P(24f));
        if (GUI.Button(top, GUIContent.none, GUIStyle.none))
        {
            guild.BuyTopWeapons = !guild.BuyTopWeapons;
            Log(Loc.IsEnglish ? $"Buy top-tier weapons: {(guild.BuyTopWeapons ? "yes" : "no")}" : $"Comprar armas legendarias y míticas: {(guild.BuyTopWeapons ? "sí" : "no")}", LogTab.Sales);
            Save();
        }
        CheckLine(top, Loc.T("También legendarias y míticas", "Legendary and mythic too"), guild.BuyTopWeapons);

        y = HudKit.Heading(page.x, y + h + P(16f), page.width, Loc.T("Recursos: toca uno para dejar de comprarlo o volver a comprarlo", "Resources: click one to stop or resume buying it"));
        var rows = ResourceRows().FindAll(r => !Guild.IsGoods(r)); // tools and books are nobody's to hand in
        if (rows.Count == 0) HudKit.Note(page.x, y, page.width, Loc.T("El almacén todavía no tiene recursos.", "No resources in storage yet."), size: 15f);
        buybackScroll = DrawThings(new Rect(page.x, y, page.width, page.yMax - y), buybackScroll, 8, 146f, rows.Count, (i, r) =>
        {
            var res = rows[i];
            var use = guild.UseOf(res.Id);
            int units = guild.Stock.TryGetValue(res.Id, out int n) ? n : 0;
            bool buys = use != ResourceUse.NotBought;
            string state = use == ResourceUse.Shop ? Loc.T("en la tienda", "at the shop") : buys ? Loc.T("compra", "buys") : Loc.T("no compra", "not buying");
            string name = Capital(ResourceText.Name(guild, res.Id, plural: true));
            if (HudKit.Tile(r, GearIcons.OfResource(res.Id), name, state, units > 0 ? $"×{units}" : null, use == ResourceUse.Shop, HudKit.White, buys ? 1f : 0.35f) && use != ResourceUse.Shop)
            {
                var next = buys ? ResourceUse.NotBought : ResourceUse.Crown;
                guild.SetUse(res.Id, next);
                Log($"{name}: {ResourceUseLabel(next)}", LogTab.Sales);
                Save();
            }
            HudKit.Tip(r, name, Loc.T($"En el almacén: {units}\nLa Corona paga {Currency.Format(guild.PriceToday(res))} por unidad\nEl gremio paga {Currency.Format(guild.BuyPrice(res))} a quien lo trae", $"In storage: {units}\nThe Crown pays {Currency.Format(guild.PriceToday(res))} each\nThe guild pays {Currency.Format(guild.BuyPrice(res))} to whoever brings it")
                + ResourceText.OrderNote(guild, res) + (use == ResourceUse.Shop ? Loc.T("\nEstá a la venta en la tienda: se quita desde allí.", "\nIt is for sale at the shop: remove it there.") : ""));
        });
    }

    // A box to tick and its line.
    static void CheckLine(Rect r, string text, bool on)
    {
        float b = HudKit.Px(17f);
        var box = new Rect(r.x, r.center.y - b * 0.5f, b, b);
        HudKit.Fill(box, on ? HudKit.Gold : new Color(0.02f, 0.05f, 0.15f, 0.8f));
        HudKit.Outline(box, HudKit.Light);
        HudKit.Fit(new Rect(box.xMax + HudKit.Px(8f), r.y, r.width - b - HudKit.Px(8f), r.height), text, 13f, on ? HudKit.White : HudKit.Dim);
    }

    // ---------- Town and mail ----------

    void DrawOfficeTown(Rect page)
    {
        var wall = new Rect(page.x, page.y, page.width, P(58f));
        var spec = WallRules.SpecOf(guild.WallLevel);
        HudKit.Card(wall);
        HudKit.Text(new Rect(wall.x + P(16f), wall.y + P(4f), P(420f), P(28f)), Loc.IsEnglish ? spec.NameEn : spec.NameEs, 18f, HudKit.White, big: true);
        HudKit.Text(new Rect(wall.x + P(16f), wall.y + P(31f), P(460f), P(20f)), Loc.T($"Muralla de nivel {guild.WallLevel} de {WallRules.MaxLevel} · el portón aguanta {WallRules.GateMaxHpFor(guild):0} de daño", $"Wall level {guild.WallLevel} of {WallRules.MaxLevel} · the gate takes {WallRules.GateMaxHpFor(guild):0} damage"), 13f, HudKit.Dim);
        if (guild.WallLevel < WallRules.MaxLevel)
        {
            var next = WallRules.SpecOf(guild.WallLevel + 1);
            bool can = guild.CanUpgradeWall();
            HudKit.Text(new Rect(wall.xMax - P(560f), wall.y, P(390f), wall.height), Loc.T($"{(Loc.IsEnglish ? next.NameEn : next.NameEs)}: {Currency.Format(next.UpgradeCost)} · {next.MinReputation} de reputación", $"{next.NameEn}: {Currency.Format(next.UpgradeCost)} · {next.MinReputation} reputation"),
                14f, can ? HudKit.White : HudKit.Danger, anchor: TextAnchor.MiddleRight);
            if (HudKit.Button(new Rect(wall.xMax - P(150f), wall.y + P(11f), P(134f), P(36f)), Loc.T("Mejorar", "Upgrade"), HudKit.Look.Gold, can) && guild.TryUpgradeWall())
            {
                GuildSfx.PlayWoodPlace();
                Log(Loc.T($"¡Muralla del pueblo mejorada a nivel {guild.WallLevel}!", $"Town wall upgraded to level {guild.WallLevel}!"), LogTab.Town);
                Save();
            }
        }
        var area = new Rect(page.x, page.y + P(70f), page.width, page.height - P(70f));
        GUILayout.BeginArea(area);
        DrawBossPlotsTab(area.width + pauseBoxStyle.padding.horizontal, area.height + P(TownMapHeaderFooterChrome) - P(34f));
        GUILayout.EndArea();
    }

    bool mailErrands;

    void DrawOfficeMail(Rect page)
    {
        int unread = UnreadLetterCount();
        mailErrands = HudKit.Tabs(page.x, page.y, new[] { Loc.T("Cartas", "Letters") + (unread > 0 ? $" · {unread}" : ""), Loc.T("Encargos", "Errands") }, mailErrands ? 1 : 0) == 1;
        var area = new Rect(page.x, page.y + P(42f), page.width, page.height - P(42f));
        GUILayout.BeginArea(area);
        if (mailErrands) DrawBossErrandsTab(area.width);
        else DrawBossLettersTab(area.width);
        GUILayout.EndArea();
    }
}
