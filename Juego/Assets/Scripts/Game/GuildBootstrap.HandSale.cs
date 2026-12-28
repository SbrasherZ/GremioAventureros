using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// The hand to hand sale (rules in Core/HandSale.cs): a customer at the shop asks for something that is not on display; the Boss says
// wait or no, fetches a piece from the storeroom, shows it with a price and the customer decides.
public partial class GuildBootstrap
{
    const float HandPriceStep = 0.05f;   // share of the price each press moves
    const float WishEvery = 120f, FirstWishAfter = 30f; // seconds between two customers with a wish; the first, after the hall opens
    float nextWishAt = -1f;
    static readonly (string, int)[] PriceButtons = { ("−−", -5), ("−", -1), ("+", 1), ("++", 5) };
    const float WishPatience = 90f;      // seconds at the shop until the Boss answers; a trade waits TradeAskPatience
    static readonly Vector3 CarriedAt = new Vector3(0.34f, -0.34f, 0.80f); // in the Boss's view
    const float CarriedSize = 0.42f, OnCounterSize = 0.75f; // metres of its longest side
    const float CounterBoard = 1.06f;

    GearItem heldPiece;      // still in the storeroom's list until it is sold
    GameObject heldModel;
    int handPrice;

    // They come now and then, not one behind another: the shop's place is also for who buys and sells.
    bool WishesDue
    {
        get
        {
            if (nextWishAt < 0f) nextWishAt = Time.time + FirstWishAfter;
            return Time.time >= nextWishAt && player && GuildHall.IsInBuilding(player.transform.position, 0.5f); // nobody waits for a Boss who is out
        }
    }

    public Wish PendingWish => ActiveTradeRequest?.Offer.Wish;
    public GearItem HeldPiece => heldPiece;
    public bool StorageMenuShown => showStorageMenu;
    public bool FetchingForCustomer => ActiveTradeRequest is { Fetching: true };
    public float FetchSecondsLeft => ActiveTradeRequest?.FetchLeft ?? 0f;

    static string WishText(Wish w)
    {
        if (!w.ForWeapon) return GearText.WantedArmour(w.Slot, w.Weight);
        string family = DisplayText.Of(w.Family).ToLowerInvariant();
        return Loc.IsEnglish ? $"a good weapon, a {family} or so" : $"un arma mejor que la que llevo: {family}, si se puede";
    }

    static string WishShort(Wish w) => w.ForWeapon
        ? (Loc.IsEnglish ? "a better weapon" : "un arma mejor")
        : GearText.WantedArmour(w.Slot, w.Weight);

    static string WishQuestion(Wish w) => Loc.IsEnglish ? $"Hello, do you have {WishText(w)}?" : $"Hola, ¿tienes {WishText(w)}?";

    // Each frame while the request is a wish; the asker is at its state and awake.
    void UpdateWish(CounterRequest req, Transform counter)
    {
        var asker = req.Party[0];
        var a = asker.Data;
        if (!counter) { LeaveWish(req); return; }
        if (!req.Fetching)
        {
            // Put on display meanwhile, or bought elsewhere: it asks for what stands now.
            var offer = guild.NextTradeOffer(a);
            if (offer == null || offer.Selling) offer = guild.WishOffer(a, req.Refused);
            if (offer == null) { LeaveWish(req); return; }
            if (offer.Wish == null || !offer.Wish.SameAs(req.Offer.Wish))
            {
                req.Offer = offer;
                req.NextBubbleAt = 0f;
                if (offer.Wish == null) return;
            }
        }
        if (ShopAskSpot(counter) != req.Spot) SendToShopCounter(req, counter);
        if (!asker.AtPlotSpot) return;
        if (!req.Arrived)
        {
            req.Arrived = true;
            if (guild.ReceptionistHired && !guild.BossAtShop)
                Log($"La recepcionista te llama: {a.ShownName} busca algo que no está a la venta", LogTab.Sales, a);
        }
        if (Time.time >= req.NextBubbleAt && !req.Fetching)
        {
            ShowBubble(asker, WishQuestion(req.Offer.Wish));
            req.NextBubbleAt = Time.time + RequestBubbleEvery;
        }
        if (showTradeNote || showStorageMenu) return; // deciding is not waiting
        if (req.Fetching)
        {
            if ((req.FetchLeft -= Time.unscaledDeltaTime) > 0f) return;
            guild.LeftWaiting(req.Offer.Wish);
            ShowBubble(asker, Loc.T("Me cansé de esperar", "I am tired of waiting"));
            Log($"{a.ShownName} se fue: el Jefe le dijo que esperara y no volvió", LogTab.Sales, a);
            LeaveWish(req);
            Save();
            return;
        }
        req.QueueWait += Time.deltaTime;
        if (req.QueueWait < WishPatience) return;
        Log($"{a.ShownName} se cansó de esperar en la tienda", LogTab.Sales, a);
        LeaveWish(req);
    }

    void LeaveWish(CounterRequest req)
    {
        PutBack();
        EndTradeRequest(req);
    }

    void AskToWait(CounterRequest req)
    {
        req.Fetching = true;
        req.FetchLeft = HandSaleTuning.WaitSeconds;
        ShowBubble(req.Party[0], Loc.T("Te espero aquí", "I will wait here"));
        CloseTradeNote();
    }

    // «No tengo»: it asks for another thing, takes something on display, or leaves.
    void SayNo(CounterRequest req)
    {
        var a = req.Offer.Adventurer;
        PutBack();
        req.Refused.Add(req.Offer.Wish);
        req.Fetching = false;
        req.Reply = null;
        req.OffersMade = 0;
        var next = guild.NextTradeOffer(a) is TradeOffer onDisplay && !onDisplay.Selling ? onDisplay
            : req.Refused.Count < HandSaleTuning.MaxWishes ? guild.WishOffer(a, req.Refused) : null;
        CloseTradeNote();
        if (next == null)
        {
            ShowBubble(req.Party[0], Loc.T("Otra vez será", "Another time then"));
            Log($"{a.ShownName} se fue sin lo que buscaba", LogTab.Sales, a);
            EndTradeRequest(req);
            return;
        }
        req.Offer = next;
        req.QueueWait = 0f;
        if (next.Wish != null) ShowBubble(req.Party[0], Loc.IsEnglish ? $"And {WishText(next.Wish)}?" : $"¿Y {WishText(next.Wish)}?");
        req.NextBubbleAt = Time.time + RequestBubbleEvery;
    }

    // From the storeroom's list: the Boss takes it to the customer.
    void TakeForCustomer(GearItem piece)
    {
        var req = ActiveTradeRequest;
        if (req is not { Fetching: true } || !guild.Suits(req.Offer.Wish, piece)) return;
        PutBack();
        heldPiece = piece;
        handPrice = Mathf.Max(1, guild.HandPrice(piece));
        req.Reply = null;
        nextStoreroomLook = 0f;
        CarryModel();
        CloseStorageMenu();
        Log($"{Loc.T("Llevas al mostrador", "You carry to the counter")}: {GearText.Name(piece)}", LogTab.Sales);
    }

    void PutBack()
    {
        heldPiece = null;
        nextStoreroomLook = 0f;
        if (heldModel) Destroy(heldModel);
        heldModel = null;
    }

    static GameObject ModelOfPiece(GearItem piece, float longest)
    {
        var inner = piece.Kind == GearKind.Weapon ? WeaponModel.Create(piece.Weapon) : StoreArmourStand.Outfit(new[] { piece });
        var b = StoreFurniture.BoundsOf(inner);
        var root = new GameObject("PiezaEnMano");
        inner.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
        inner.transform.SetParent(root.transform, false);
        root.transform.localScale = Vector3.one * Mathf.Min(1f, longest / Mathf.Max(b.size.x, b.size.y, b.size.z));
        foreach (var c in root.GetComponentsInChildren<Collider>()) Destroy(c);
        return root;
    }

    void CarryModel()
    {
        if (heldModel) Destroy(heldModel);
        heldModel = ModelOfPiece(heldPiece, CarriedSize);
        heldModel.transform.SetParent(cam, false);
        heldModel.transform.localPosition = CarriedAt;
        heldModel.transform.localRotation = Quaternion.identity;
        foreach (var r in heldModel.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // On the counter's shop end, its front to the customer.
    void LayOnCounter()
    {
        var counter = ShopCounterPiece;
        if (heldPiece == null || !counter) return;
        if (heldModel) Destroy(heldModel);
        heldModel = ModelOfPiece(heldPiece, OnCounterSize);
        heldModel.transform.SetParent(counter, false);
        heldModel.transform.localPosition = new Vector3(0f, CounterBoard, 0f);
    }

    void OfferPiece(CounterRequest req)
    {
        var wish = req.Offer.Wish;
        var a = wish.Customer;
        var piece = heldPiece;
        var answer = guild.AnswerTo(wish, piece, handPrice);
        if (answer == WishAnswer.Buys && guild.SellByHand(wish, piece, handPrice, rng))
        {
            Log($"El Jefe le vendió {(piece.Kind == GearKind.Weapon ? GearText.Name(piece) : GearText.ArmourPhrase(piece))} a {a.ShownName} por {Currency.Format(handPrice)}", LogTab.Sales, a);
            ShowBubble(req.Party[0], Loc.T("¡Me lo llevo, gracias!", "I will take it, thank you!"));
            req.Party[0].Figure?.Gesture();
            LeaveWish(req);
            Save();
            return;
        }
        req.Reply = AnswerText(answer);
        ShowBubble(req.Party[0], req.Reply);
        if (answer == WishAnswer.Gone) { ShowAnother(req); return; }
        if (answer == WishAnswer.NotAppraised || ++req.OffersMade < HandSaleTuning.MaxOffers) return;
        Log($"{a.ShownName} se fue sin comprar: no hubo acuerdo", LogTab.Sales, a);
        LeaveWish(req);
    }

    static string AnswerText(WishAnswer answer) => answer switch
    {
        WishAnswer.TooDear => Loc.T("Es muy caro para lo que es", "Too dear for what it is"),
        WishAnswer.CannotPay => Loc.T("No me alcanza el dinero", "I cannot afford it"),
        WishAnswer.NotAppraised => Loc.T("Sin tasar no la compro", "Not without an appraisal"),
        WishAnswer.NotForMe => Loc.T("Eso no me sirve", "That is no use to me"),
        _ => Loc.T("¿Y la pieza?", "Where is the piece?"),
    };

    // The piece goes back; the customer keeps waiting for another.
    void ShowAnother(CounterRequest req)
    {
        PutBack();
        req.FetchLeft = HandSaleTuning.WaitSeconds;
        CloseTradeNote();
    }

    void WishNoteKeys(Keyboard keyboard, CounterRequest req)
    {
        bool showing = req.Fetching && heldPiece != null;
        if (keyboard.escapeKey.wasPressedThisFrame) CloseWishNote();
        else if (keyboard.eKey.wasPressedThisFrame)
        {
            if (showing) OfferPiece(req);
            else if (req.Fetching) CloseWishNote();
            else AskToWait(req);
        }
        else if (keyboard.qKey.wasPressedThisFrame)
        {
            if (showing) ShowAnother(req);
            else SayNo(req);
        }
    }

    void CloseWishNote()
    {
        CloseTradeNote();
        if (heldPiece != null) CarryModel();
    }

    void DrawWishNote(CounterRequest req)
    {
        var wish = req.Offer.Wish;
        var a = wish.Customer;
        float s = UiTheme.Scale, gap = Mathf.Round(4f * s), btnH = Mathf.Round(BossButtonHeight * s);
        bool showing = req.Fetching && heldPiece != null;
        bool yes = false, no = false;

        BeginCentredNote(TradeNoteKind, left: showing); // the piece is on the counter, in the middle of the view
        GUILayout.Label(showing ? Loc.T("Mostrar la pieza", "Show the piece") : Loc.T("Pedido en la tienda", "A request at the shop"), noteTitleStyle);
        GUILayout.Space(gap);
        if (!showing)
        {
            GUILayout.Label($"{SpanishText.Polish(a.ShownName)}: «{WishQuestion(wish)}»", noteTextStyle);
            GUILayout.Space(gap);
            UiTheme.Note(req.Fetching
                ? Loc.IsEnglish ? $"Waiting for you: {Mathf.CeilToInt(req.FetchLeft)} s left. Take a piece from the storeroom (E there)."
                    : $"Te espera: quedan {Mathf.CeilToInt(req.FetchLeft)} s. Toma una pieza en el almacén (E ahí)."
                : Loc.T("No lo ve en el mostrador. Si le dices que espere, ve al almacén y tráele una pieza.",
                    "It is not on display. If you ask them to wait, go to the storeroom and bring a piece."), noteTextStyle);
            GUILayout.Space(gap * 2f);
            GUILayout.BeginHorizontal();
            yes = UiTheme.FitButton(req.Fetching ? Loc.T("Ya vuelvo (E)", "Back soon (E)") : Loc.T("Sí, espera (E)", "Yes, wait (E)"), noteButtonStyle, btnH);
            no = UiTheme.FitButton(req.Fetching ? Loc.T("Al final no tengo (Q)", "I have none after all (Q)") : Loc.T("No tengo (Q)", "I have none (Q)"), noteButtonStyle, btnH);
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label($"{GearText.Name(heldPiece)} · {DisplayText.Of(heldPiece.Kind == GearKind.Weapon ? heldPiece.Weapon.Rarity : heldPiece.Rarity)}", noteTextStyle);
            UiTheme.Note(Loc.IsEnglish ? $"For {a.ShownName}, who wants {WishShort(wish)}." : $"Para {a.ShownName}, que busca {WishShort(wish)}.", noteTextStyle);
            GUILayout.Space(gap * 2f);
            GUILayout.BeginHorizontal();
            UiTheme.Figure(Loc.T("Tu precio", "Your price"), Currency.Format(handPrice), Loc.IsEnglish ? $"suggested {Currency.Format(guild.HandPrice(heldPiece))}" : $"sugerido {Currency.Format(guild.HandPrice(heldPiece))}", noteTextStyle, UiTheme.Tone.Money);
            UiTheme.Figure(Loc.T("Su bolsa", "Their purse"), Currency.Format(a.Copper), Loc.IsEnglish ? $"{HandSaleTuning.MaxOffers - req.OffersMade} tries left" : $"le quedan {HandSaleTuning.MaxOffers - req.OffersMade} intentos", noteTextStyle, UiTheme.Tone.Money);
            GUILayout.EndHorizontal();
            GUILayout.Space(gap);
            GUILayout.BeginHorizontal();
            float w = Mathf.Round(TradeQtyButtonWidth * s * 1.4f);
            int step = Mathf.Max(1, Mathf.RoundToInt(handPrice * HandPriceStep));
            foreach (var (label, steps) in PriceButtons)
                if (UiTheme.FitButton(label, noteButtonStyle, w, btnH)) handPrice = Mathf.Max(1, handPrice + steps * step);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (req.Reply != null) UiTheme.Note($"{a.ShownName}: «{req.Reply}»", noteTextStyle, UiTheme.Tone.Risk);
            GUILayout.Space(gap * 2f);
            GUILayout.BeginHorizontal();
            yes = UiTheme.FitButton(Loc.T("Ofrecer (E)", "Offer (E)"), noteButtonStyle, btnH);
            no = UiTheme.FitButton(Loc.T("Guardarla (Q)", "Put it away (Q)"), noteButtonStyle, btnH);
            GUILayout.EndHorizontal();
        }
        EndCentredNote();

        if (yes)
        {
            if (showing) OfferPiece(req);
            else if (req.Fetching) CloseWishNote();
            else AskToWait(req);
        }
        else if (no)
        {
            if (showing) ShowAnother(req);
            else SayNo(req);
        }
    }

    // At the top of the storeroom's list while a customer waits: what would do for them.
    void DrawPiecesForCustomer()
    {
        if (ActiveTradeRequest is not { Fetching: true } req || req.Offer.Wish is not Wish wish) return;
        float s = UiTheme.Scale, btnH = Mathf.Round(BossButtonHeight * s), takeW = Mathf.Round(StorageToBagButtonWidth * s);
        GUILayout.Label(Loc.IsEnglish ? $"For {wish.Customer.ShownName}: {WishShort(wish)}" : $"Para {wish.Customer.ShownName}: {WishShort(wish)}", pauseHeadingStyle);
        var fits = (wish.ForWeapon ? guild.Storage.Where(w => w != null).Select(GearItem.OfWeapon) : guild.ArmourStorage).Where(p => guild.Suits(wish, p)).ToList();
        if (fits.Count == 0) GUILayout.Label(Loc.T("No hay nada guardado que le sirva.", "Nothing stored would do."), pauseBodyStyle);
        foreach (var piece in fits)
        {
            GUILayout.BeginHorizontal();
            if (piece.Kind == GearKind.Weapon) DrawWeaponRowInfo(piece.Weapon); else DrawArmourRowInfo(piece);
            bool take = UiTheme.FitButton(Loc.T("Llevársela", "Take it"), UiTheme.Button, takeW, btnH);
            GUILayout.EndHorizontal();
            if (take) { TakeForCustomer(piece); GUIUtility.ExitGUI(); }
        }
        GUILayout.Space(Mathf.Round(8f * s));
    }

    // While the customer waits and no window is open: who, what and how long.
    void DrawFetchReminder()
    {
        if (ActiveTradeRequest is not { Fetching: true } req || showTradeNote || showStorageMenu || showPause || building) return;
        float s = UiTheme.Scale, width = Mathf.Min(Mathf.Round(330f * s), Screen.width - 20f);
        GUILayout.BeginArea(new Rect((Screen.width - width) * 0.5f, topHudBottomY + 10f * s, width, 140f * s));
        GUILayout.BeginVertical(UiTheme.Window);
        GUILayout.Label(Loc.IsEnglish ? $"{req.Offer.Adventurer.ShownName} waits · {Mathf.CeilToInt(req.FetchLeft)} s" : $"{req.Offer.Adventurer.ShownName} te espera · {Mathf.CeilToInt(req.FetchLeft)} s", UiTheme.WindowTitle);
        GUILayout.Label(heldPiece != null
            ? (Loc.IsEnglish ? $"You carry: {GearText.Name(heldPiece)}. Back to the shop." : $"Llevas: {GearText.Name(heldPiece)}. Vuelve a la tienda.")
            : (Loc.IsEnglish ? $"Look in the storeroom for {WishShort(req.Offer.Wish)}." : $"Busca en el almacén {WishShort(req.Offer.Wish)}."), UiTheme.WindowSmall);
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}
