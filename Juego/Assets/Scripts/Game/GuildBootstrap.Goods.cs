using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// One way to show things to buy, sell and store, for the shop counter, the storeroom and the townsfolk's shops: a tile each at the
// left; what the chosen one is, its price and what can be done with it at the right.
public partial class GuildBootstrap
{
    internal sealed class Deed
    {
        public string Label, Blocker; // Blocker: why not now (empty: said elsewhere); null: it can
        public HudKit.Look Look = HudKit.Look.Blue;
        public Action Do;
    }

    // A material a thing asks for.
    internal struct Part { public Texture Icon; public string Name; public int Have, Units; }

    internal sealed class Good
    {
        public object Thing;        // what it is, whatever list it is shown in: put on sale it is still the one picked
        public string Id, Name, Foot, Corner, Kind, Text;
        public Texture Icon;
        public Color Rarity = HudKit.White;
        public Color? CornerColor;
        public int? Price;          // with − and + when Reprice is set
        public string PriceLabel;
        public Action<int> Reprice;
        public bool CanLower = true;
        public readonly List<Part> Needs = new List<Part>();
        public readonly List<Deed> Deeds = new List<Deed>();

        public Good Can(string label, Action act, string blocker = null, HudKit.Look look = HudKit.Look.Blue)
        {
            Deeds.Add(new Deed { Label = label, Do = act, Blocker = blocker, Look = look });
            return this;
        }
    }

    const float GoodsWidth = 1120f, GoodsHeight = 610f, GoodsSide = 372f;
    readonly Dictionary<object, int> goodNumbers = new Dictionary<object, int>();
    string pickedGood;
    object pickedThing;
    int pickedAt;
    Vector2 goodsScroll;

    // A weapon or a piece has no name of its own: a number for as long as it is seen.
    internal string GoodId(string where, object thing)
    {
        if (!goodNumbers.TryGetValue(thing, out int n)) goodNumbers[thing] = n = goodNumbers.Count;
        return $"{where}{n}";
    }

    internal void ForgetGoods()
    {
        goodNumbers.Clear();
        pickedGood = null;
        pickedThing = null;
        pickedAt = 0;
        goodsScroll = Vector2.zero;
    }

    internal void DrawGoods(Rect page, List<Good> goods, string empty)
    {
        if (goods.Count == 0)
        {
            HudKit.Text(page, empty, 16f, HudKit.Dim, anchor: TextAnchor.MiddleCenter, wrap: true);
            return;
        }
        var good = goods.Find(g => g.Id == pickedGood);
        if (good == null && pickedGood != null)
        {
            // Sold, used up or moved to another list: follow it, or stay beside where it was, and let no second click act on another thing.
            good = goods.Find(g => pickedThing != null && pickedThing.Equals(g.Thing)) ?? goods[Mathf.Min(pickedAt, goods.Count - 1)];
            HudKit.Settle();
        }
        good ??= goods[0];
        pickedGood = good.Id;
        pickedThing = good.Thing;
        pickedAt = goods.IndexOf(good);
        float sideW = P(GoodsSide);
        var side = new Rect(page.xMax - sideW, page.y, sideW, page.height);
        goodsScroll = DrawThings(new Rect(page.x, page.y, page.width - sideW - P(20f), page.height), goodsScroll, 5, 146f, goods.Count, (i, r) =>
        {
            var g = goods[i];
            if (HudKit.Tile(r, g.Icon, g.Name, g.Foot, g.Corner, g == good, g.CornerColor)) pickedGood = g.Id;
        });
        HudKit.Side(side);
        DrawGoodSheet(side, good);
    }

    void DrawGoodSheet(Rect side, Good good)
    {
        float x = side.x + P(20f), w = side.width - P(38f), y = side.y + P(16f), icon = P(104f);
        HudKit.Well(new Rect(x, y, icon, icon), good.Icon, edge: good.Rarity, name: good.Name);
        float tx = x + icon + P(14f), tw = w - icon - P(14f);
        float size = HudKit.Measure(good.Name, 18f, true).x > tw * 1.8f ? 14.5f : 18f, nameH = Mathf.Min(HudKit.Height(good.Name, size, tw, true), P(72f));
        HudKit.Text(new Rect(tx, y - P(2f), tw, nameH), good.Name, size, good.Rarity, big: true, anchor: TextAnchor.UpperLeft, wrap: true);
        HudKit.Text(new Rect(tx, y + nameH, tw, icon - nameH), good.Kind, 13f, HudKit.Dim, anchor: TextAnchor.UpperLeft, wrap: true);
        y += icon + P(10f);

        // From the bottom: the deeds, then the price; the text takes what is left.
        float bottom = side.yMax - P(14f), b = P(38f);
        for (int i = good.Deeds.Count - 1; i >= 0; i--)
        {
            var deed = good.Deeds[i];
            if (!string.IsNullOrEmpty(deed.Blocker))
            {
                bottom -= P(19f);
                HudKit.Fit(new Rect(x + P(4f), bottom, w, P(18f)), deed.Blocker, 12.5f, HudKit.Danger);
            }
            bottom -= b;
            if (HudKit.Button(new Rect(x + P(5f), bottom, w - P(10f), b - P(5f)), deed.Label, deed.Look, deed.Blocker == null)) deed.Do();
            bottom -= P(3f);
        }
        if (good.Price is int price)
        {
            bottom -= P(46f);
            var r = new Rect(x, bottom, w, P(40f));
            HudKit.Card(r);
            HudKit.Fit(new Rect(r.x + P(12f), r.y, w * 0.4f, r.height), good.PriceLabel ?? Loc.T("Precio", "Price"), 14f, HudKit.Dim);
            var at = new Rect(r.x + w * 0.42f, r.y + P(5f), w * 0.58f - P(12f), r.height - P(10f));
            if (good.Reprice == null) HudKit.Fit(at, Currency.Format(price), 17f, HudKit.Pale, big: true, anchor: TextAnchor.MiddleRight);
            else
            {
                int turn = HudKit.Stepper(at, Currency.Format(price), less: good.CanLower, size: 15.5f);
                if (turn != 0) good.Reprice(turn);
            }
        }
        if (good.Needs.Count > 0)
        {
            float cell = Mathf.Min(P(62f), (w - P(6f) * (good.Needs.Count - 1)) / good.Needs.Count);
            bottom -= cell + P(20f);
            for (int i = 0; i < good.Needs.Count; i++)
            {
                var need = good.Needs[i];
                bool enough = need.Have >= need.Units;
                var at = new Rect(x + i * (cell + P(6f)), bottom, cell, cell);
                HudKit.Well(at, need.Icon, edge: enough ? HudKit.Good : HudKit.Danger, alpha: enough ? 1f : 0.55f, name: need.Name);
                HudKit.Fit(new Rect(at.x - P(4f), at.yMax, cell + P(8f), P(18f)), $"{need.Have}/{need.Units}", 13f, enough ? HudKit.Good : HudKit.Danger, big: true, anchor: TextAnchor.MiddleCenter);
                HudKit.Tip(at, need.Name, Loc.T($"Hacen falta {need.Units}; hay {need.Have}.", $"It takes {need.Units}; there are {need.Have}."));
            }
        }
        if (string.IsNullOrEmpty(good.Text)) return;
        var room = new Rect(x, y, w, bottom - y - P(8f));
        bool cut = HudKit.Height(good.Text, 13.5f, w) > room.height;
        GUI.BeginGroup(room);
        HudKit.Text(new Rect(0f, 0f, w, Mathf.Max(room.height, 1f)), good.Text, 13.5f, HudKit.White, anchor: TextAnchor.UpperLeft, wrap: true);
        GUI.EndGroup();
        if (cut) HudKit.Tip(room, good.Name, good.Text);
    }

    // ---- What each kind of thing says of itself ----

    internal Good WeaponGood(string where, Weapon w)
    {
        bool hidden = Weapon.HasHiddenMagic(w);
        return new Good
        {
            Id = GoodId(where, w), Thing = w, Icon = GearIcons.OfWeapon(w), Name = DisplayText.WeaponName(w), Rarity = WeaponModel.RarityColor[(int)w.Rarity],
            Kind = Loc.T($"{DisplayText.Of(w.Rarity)} · {DisplayText.MetalOf(w.Rarity)}\nDaño {WeaponHistoryRules.EffectiveDamage(w)}", $"{DisplayText.Of(w.Rarity)} · {DisplayText.MetalOf(w.Rarity)}\nDamage {WeaponHistoryRules.EffectiveDamage(w)}"),
            Text = string.Join("\n", new[] { DisplayText.Traits(w) }.Concat(GearText.WeaponMagicLines(w).Select(l => l.text)))
                + (hidden ? "" : "\n" + (w.AppraisedValue is int v ? Loc.T($"Tasada en ≈{Currency.Format(v)}", $"Appraised at ≈{Currency.Format(v)}") : Loc.T("Sin tasar", "Not appraised"))),
        };
    }

    Good ArmourGood(string where, GearItem piece) => new Good
    {
        Id = GoodId(where, piece), Thing = piece, Icon = GearIcons.Of(piece), Name = GearText.Name(piece), Rarity = GearText.RarityColor(piece),
        Kind = $"{DisplayText.Of(piece.Rarity)}\n{GearText.TypeLine(piece)}",
        Text = string.Join("\n", GearText.StatLines(piece).Concat(GearText.PassiveLines(piece).Select(l => l.text)))
            + Loc.T($"\nVale ≈{Currency.Format(Guild.ArmourValue(piece))}", $"\nWorth ≈{Currency.Format(Guild.ArmourValue(piece))}"),
    };

    // making: on a workshop's page it is one thing, and where it is sold or made goes without saying.
    internal Good ResourceGood(string where, Resource r, bool making = false) => new Good
    {
        Id = where + r.Id, Thing = r.Id, Icon = GearIcons.OfResource(r.Id), Name = Capital(ResourceText.Name(guild, r.Id, plural: !making) is { Length: > 0 } n ? n : r.Id),
        Kind = DisplayText.Of(r.Rarity), Text = string.Join("\n", making ? ResourceText.EffectLines(guild, r.Id) : ResourceText.PurposeLines(guild, r.Id)),
    };

    static string OnSaleCorner => Loc.T("a la venta", "on sale");
    static string InBagCorner => Loc.T("en tu mochila", "in your bag");

    // ---- The storeroom ----

    void WeaponOnSale(List<Good> goods, SaleOffer offer)
    {
        var w = offer.Weapon;
        var g = WeaponGood("venta", w);
        g.Foot = Currency.Format(offer.Price);
        g.Corner = OnSaleCorner;
        g.Price = offer.Price;
        g.CanLower = offer.Price > 1;
        g.Reprice = turn => AdjustSalePrice(offer, turn);
        goods.Add(g.Can(Loc.T("Quitar de la venta", "Take off sale"), () =>
        {
            if (!guild.TakeOffSale(w)) return;
            Log(Loc.T($"Retirado de la venta: {DisplayText.WeaponName(w)}", $"Removed from sale: {DisplayText.WeaponName(w)}"), LogTab.Sales);
            Save();
        }, look: HudKit.Look.Dark));
    }

    void ForCustomer(List<Good> goods, bool weapons)
    {
        if (ActiveTradeRequest is not { Fetching: true } req || req.Offer.Wish is not Wish wish || wish.ForWeapon != weapons) return;
        foreach (var piece in (weapons ? guild.Storage.Where(w => w != null).Select(GearItem.OfWeapon) : guild.ArmourStorage).Where(p => guild.Suits(wish, p)).ToList())
        {
            var g = weapons ? WeaponGood("cliente", piece.Weapon) : ArmourGood("cliente", piece);
            g.Corner = Loc.T($"para {wish.Customer.ShownName}", $"for {wish.Customer.ShownName}");
            g.CornerColor = HudKit.Gold;
            goods.Add(g.Can(Loc.T($"Llevársela a {wish.Customer.ShownName}", $"Take it to {wish.Customer.ShownName}"), () => { TakeForCustomer(piece); GUIUtility.ExitGUI(); }, look: HudKit.Look.Gold));
        }
    }

    List<Good> StoredWeapons()
    {
        var goods = new List<Good>();
        ForCustomer(goods, true);
        foreach (var w in guild.Storage.Where(w => w != null).ToList())
        {
            var g = WeaponGood("guardada", w);
            bool hidden = Weapon.HasHiddenMagic(w);
            int price = guild.SuggestedPrice(w), cost = guild.AppraisalCostOf(w);
            g.Foot = w.AppraisedValue is int v ? $"≈{Currency.Format(v)}" : "?";
            if (w.AppraisedValue == null)
            {
                g.Corner = Loc.T("sin tasar", "not appraised");
                g.CornerColor = HudKit.Gold;
                g.Can(Loc.T($"Tasar · {Currency.Format(cost)}", $"Appraise · {Currency.Format(cost)}"), () =>
                {
                    if (!guild.Appraise(w, rng)) return;
                    Log(Loc.T($"Tasado: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}", $"Appraised: {DisplayText.WeaponName(w)} ≈{Currency.Format(w.AppraisedValue.Value)}"), LogTab.Sales);
                    Save();
                }, guild.Copper >= cost ? null : Loc.T("No alcanza la caja", "The coffers fall short"), HudKit.Look.Gold);
            }
            g.Can(Loc.T($"A la venta · {Currency.Format(price)}", $"Put on sale · {Currency.Format(price)}"), () =>
            {
                if (!guild.PutOnSale(w, price)) return;
                Log(Loc.T($"En venta: {DisplayText.WeaponName(w)} por {Currency.Format(price)}", $"On sale: {DisplayText.WeaponName(w)} for {Currency.Format(price)}"), LogTab.Sales);
                Save();
            }, hidden ? Loc.T("Primero hay que tasarla", "Appraise it first") : NoSlot);
            if (Guild.CrownBuys(w))
            {
                int offer = CrownWeaponOffer(w);
                g.Can(Loc.T($"Vender a la Corona · {Currency.Format(offer)}", $"Sell to the Crown · {Currency.Format(offer)}"), () =>
                {
                    int paid = guild.Sell(w);
                    if (paid <= 0) return;
                    Log(Loc.T($"La Corona pagó {Currency.Format(paid)} por {DisplayText.WeaponName(w)}", $"The Crown paid {Currency.Format(paid)} for {DisplayText.WeaponName(w)}"), LogTab.Sales);
                    Save();
                });
            }
            goods.Add(g.Can(Loc.T("A la mochila", "To your bag"), () =>
            {
                if (!guild.Storage.Remove(w)) return;
                if (!guild.PlayerGear.TryAddToBackpack(GearItem.OfWeapon(w))) { guild.Storage.Add(w); return; }
                Log(Loc.T($"A la mochila: {DisplayText.WeaponName(w)}", $"Moved to bag: {DisplayText.WeaponName(w)}"), LogTab.Sales);
                Save();
            }, BagFull, HudKit.Look.Dark));
        }
        foreach (var offer in guild.SaleList.Where(o => o?.Weapon != null).ToList()) WeaponOnSale(goods, offer);
        for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
        {
            int cell = i;
            if (guild.PlayerGear.Backpack[i] is not { Kind: GearKind.Weapon, Weapon: Weapon w }) continue;
            var g = WeaponGood("mochila", w);
            g.Corner = InBagCorner;
            g.CornerColor = HudKit.Light;
            goods.Add(g.Can(Loc.T("Dejarla en el almacén", "Leave it in the storeroom"), () =>
            {
                guild.PlayerGear.Backpack[cell] = null;
                guild.Storage.Add(w);
                Log(Loc.T($"Depositado en el almacén: {DisplayText.WeaponName(w)}", $"Stored in guild: {DisplayText.WeaponName(w)}"), LogTab.Sales);
                Save();
            }, guild.Storage.Count < guild.WeaponStorageCapacity ? null : Loc.T("El almacén de armas está lleno", "The weapon store is full")));
        }
        return goods;
    }

    string NoSlot => guild.ShopSlotsFree > 0 ? null : Loc.T("No quedan casillas en el mostrador", "No free slots at the counter");
    string BagFull => guild.PlayerGear.FreeCells > 0 ? null : Loc.T("Tu mochila está llena", "Your bag is full");

    void ArmourOnSale(List<Good> goods, ArmourOffer offer)
    {
        var g = ArmourGood("venta", offer.Piece);
        g.Corner = OnSaleCorner;
        if (AdventurerMode)
        {
            int price = guild.ListedArmourPrice(offer);
            g.Foot = Currency.Format(price);
            g.Price = price;
            g.Can(Loc.T("Comprar", "Buy"), () => { if (guild.BuyListedArmour(offer)) ArmourBought(offer.Piece, price); }, ArmourCannotBuyReason(price), HudKit.Look.Gold);
        }
        else
        {
            g.Foot = Currency.Format(offer.Price);
            g.Price = offer.Price;
            g.CanLower = offer.Price > 1;
            g.Reprice = turn => AdjustArmourPrice(offer, turn);
            g.Can(Loc.T("Quitar de la venta", "Take off sale"), () =>
            {
                if (!guild.TakeArmourOffSale(offer)) return;
                Log($"{Loc.T("Retirado de la venta", "Delisted")}: {GearText.Name(offer.Piece)}", LogTab.Sales);
                Save();
            }, look: HudKit.Look.Dark);
        }
        goods.Add(g);
    }

    void StoredArmour(List<Good> goods)
    {
        foreach (var piece in guild.ArmourStorage.ToList())
        {
            var g = ArmourGood("guardada", piece);
            int price = guild.SuggestedArmourPrice(piece), pays = Guild.MerchantArmourPay(piece);
            g.Foot = $"≈{Currency.Format(Guild.ArmourValue(piece))}";
            g.Can(Loc.T($"A la venta · {Currency.Format(price)}", $"Put on sale · {Currency.Format(price)}"), () =>
            {
                if (!guild.PutArmourOnSale(piece, price)) return;
                Log($"{Loc.T("En venta", "Listed")}: {GearText.Name(piece)} {Loc.T("por", "for")} {Currency.Format(price)}", LogTab.Sales);
                Save();
            }, NoSlot);
            g.Can(Loc.T($"Vender al mercader · {Currency.Format(pays)}", $"Sell to the merchant · {Currency.Format(pays)}"), () =>
            {
                int paid = guild.SellArmour(piece);
                if (paid > 0) Log(Loc.T($"El mercader pagó {Currency.Format(paid)} por {GearText.Name(piece)}", $"Merchant paid {Currency.Format(paid)} for {GearText.Name(piece)}"), LogTab.Sales);
                Save();
            });
            goods.Add(g.Can(Loc.T("A la mochila", "To your bag"), () =>
            {
                if (!guild.ArmourStorage.Remove(piece)) return;
                guild.PlayerGear.TryAddToBackpack(piece);
                Log($"{Loc.T("A la mochila", "Taken")}: {GearText.Name(piece)}", LogTab.Sales);
                Save();
            }, BagFull, HudKit.Look.Dark));
        }
        for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
        {
            int cell = i;
            if (guild.PlayerGear.Backpack[i] is not { Kind: GearKind.Armour } piece) continue;
            var g = ArmourGood("mochila", piece);
            g.Corner = InBagCorner;
            g.CornerColor = HudKit.Light;
            goods.Add(g.Can(Loc.T("Dejarla en el almacén", "Leave it in the storeroom"), () =>
            {
                if (guild.PlayerGear.Backpack[cell] != piece || guild.ArmourStorage.Count >= guild.ArmourStorageCapacity) return;
                guild.PlayerGear.Backpack[cell] = null;
                guild.ArmourStorage.Add(piece);
                Log(Loc.T($"Depositado en el almacén: {GearText.Name(piece)}", $"Stored in guild: {GearText.Name(piece)}"), LogTab.Sales);
                Save();
            }, guild.ArmourStorage.Count < guild.ArmourStorageCapacity ? null : Loc.T("El almacén de armaduras está lleno", "The armour store is full")));
        }
    }

    List<Good> StoredResources()
    {
        var goods = new List<Good>();
        foreach (var r in ResourceRows())
        {
            int units = guild.Stock.TryGetValue(r.Id, out int n) ? n : 0, price = guild.PriceToday(r);
            var use = guild.UseOf(r.Id);
            var g = ResourceGood("guardado", r);
            g.Foot = $"× {units}";
            g.Price = price;
            g.PriceLabel = Loc.T("Vale hoy", "Worth today");
            g.Corner = use == ResourceUse.Shop ? OnSaleCorner : use == ResourceUse.Crown && !Guild.IsGoods(r) ? Loc.T("para la Corona", "for the Crown") : null;
            g.CornerColor = use == ResourceUse.Crown ? HudKit.Gold : HudKit.Good;
            g.Kind = Loc.T($"{DisplayText.Of(r.Rarity)}\n{units} en el almacén", $"{DisplayText.Of(r.Rarity)}\n{units} in storage");
            g.Text += ResourceText.OrderNote(guild, r);
            int move = Math.Min(Math.Min(units, StorageToBagUnits), guild.PlayerGear.RoomFor(r.Id));
            bool canteens = r.Id == ShowcaseTuning.CanteenId;
            if (canteens) move = Math.Max(0, Math.Min(move, ShowcaseTuning.CanteenCarry - guild.PlayerCanteens()));
            g.Can(move > 0 ? Loc.T($"{move} a la mochila", $"{move} to your bag") : Loc.T("A la mochila", "To your bag"), () =>
            {
                if (!guild.TakeStock(r.Id, move)) return;
                int added = guild.PlayerGear.AddResource(r.Id, move, r.Rarity);
                if (added < move) guild.AddStock(r.Id, move - added);
                if (added <= 0) return;
                Log(Loc.T($"A la mochila: {g.Name} ×{added}", $"To bag: {g.Name} ×{added}"), LogTab.Sales);
                Save();
            }, move > 0 ? null : canteens && units > 0 && guild.PlayerCanteens() >= ShowcaseTuning.CanteenCarry
                ? Loc.T($"Máximo {ShowcaseTuning.CanteenCarry} cantimploras en la mochila", $"Max {ShowcaseTuning.CanteenCarry} canteens in your bag") : units > 0 ? BagFull ?? Loc.T("No entra en tu mochila", "It does not fit in your bag") : Loc.T("No queda", "None left"));
            if (use != ResourceUse.Shop && !Guild.IsGoods(r)) // the Crown takes no books, tools or ammunition
                g.Can(use == ResourceUse.Crown ? Loc.T("No venderlo a la Corona", "Do not sell to the Crown") : Loc.T("Venderlo a la Corona", "Sell to the Crown"), () =>
                {
                    var next = use == ResourceUse.Crown ? ResourceUse.NotBought : ResourceUse.Crown;
                    guild.SetUse(r.Id, next);
                    Log($"{g.Name}: {ResourceUseLabel(next)}", LogTab.Sales);
                    Save();
                }, look: HudKit.Look.Dark);
            goods.Add(g);
        }
        int space = Math.Max(0, guild.StockCapacity - guild.StockUnits);
        for (int i = 0; i < guild.PlayerGear.Backpack.Length; i++)
        {
            int cell = i;
            var item = guild.PlayerGear.Backpack[i];
            if (item == null || item.Kind != GearKind.Resource || item.Count <= 0 || item.HasPartialTorchFuel) continue;
            var r = guild.Story?.FindResource(item.ResourceId) ?? new Resource { Id = item.ResourceId, Rarity = item.Rarity };
            var g = ResourceGood($"mochila{i}", r);
            int move = Math.Min(Math.Min(item.Count, StorageToBagUnits), space);
            g.Foot = $"× {item.Count}";
            g.Corner = InBagCorner;
            g.CornerColor = HudKit.Light;
            goods.Add(g.Can(move > 0 ? Loc.T($"Dejar {move} en el almacén", $"Leave {move} in the storeroom") : Loc.T("Dejar en el almacén", "Leave in the storeroom"), () =>
            {
                if (!guild.PlayerGear.RemoveResource(cell, move)) return;
                guild.AddStock(item.ResourceId, move);
                Log(Loc.T($"Depositado en el almacén: {g.Name} ×{move}", $"Stored in guild: {g.Name} ×{move}"), LogTab.Sales);
                Save();
            }, move > 0 ? null : Loc.T("El almacén está lleno", "The storeroom is full")));
        }
        return goods;
    }

    // ---- The guild's shop ----

    // The counter's slots, what waits for one, and the weapons on sale: the Boss's side.
    List<Good> CounterGoods()
    {
        var goods = new List<Good>();
        foreach (var id in guild.Listings.Keys.OrderBy(k => guild.OnShelf(k)).ThenBy(k => k, StringComparer.Ordinal).ToList())
        {
            var r = guild.Story?.FindResource(id);
            if (r == null) continue;
            int units = guild.OnShelf(id), stored = guild.Stored(id), sheaf = Ammo.IsAmmo(id) ? Mathf.Max(1, Mathf.Min(units, AmmoTuning.BundleSize)) : 1;
            var g = ResourceGood("casilla", r);
            g.Foot = Currency.Format(guild.ShopPrice(r));
            g.Corner = units == 0 ? Loc.T("agotado", "sold out") : $"{units}/{ShopTuning.SlotUnits}";
            g.CornerColor = units == 0 ? HudKit.Danger : HudKit.Good;
            g.Kind = Loc.T($"{units} de {ShopTuning.SlotUnits} en el mostrador\n{stored} en el almacén", $"{units} of {ShopTuning.SlotUnits} on the counter\n{stored} in storage");
            g.Price = guild.ShopPrice(r);
            if (!Guild.HasListPrice(r))
            {
                g.CanLower = guild.ListingPrice(id) > 1;
                g.Reprice = turn => AdjustListingPrice(r, turn);
            }
            g.Can(Loc.T("Rellenar", "Refill"), () => { if (guild.FillSlot(id) > 0) Save(); }, units >= ShopTuning.SlotUnits ? Loc.T("La casilla está llena", "The slot is full") : stored <= 0 ? Loc.T("No queda en el almacén", "None left in storage") : null, HudKit.Look.Gold);
            string cost = Currency.Format(guild.ShowcasePlayerPrice(r) * sheaf);
            g.Can(sheaf > 1 ? Loc.T($"Llevarte {sheaf}: {cost}", $"Take {sheaf}: {cost}") : Loc.T($"Llevarte uno: {cost}", $"Take one: {cost}"), () => BuyShowcaseItem(r, sheaf), units <= 0 ? Loc.T("Agotado", "Sold out") : ShowcaseCannotBuyReason(r, sheaf));
            goods.Add(g.Can(Loc.T("Quitar del mostrador", "Take off the counter"), () =>
            {
                if (!guild.UnlistResource(id)) return;
                Log(Loc.T($"Retirado del mostrador: {SupplyName(id)}", $"Unlisted from counter: {SupplyName(id)}"), LogTab.Sales);
                Save();
            }, look: HudKit.Look.Dark));
        }
        foreach (var offer in guild.SaleList.Where(o => o?.Weapon != null).ToList()) WeaponOnSale(goods, offer);
        foreach (var r in (narrative?.Resources ?? new List<Resource>()).FindAll(r => guild.Stored(r.Id) > 0 && !guild.IsListed(r.Id) && Guild.CanDisplay(r)))
        {
            var g = ResourceGood("espera", r);
            g.Foot = $"× {guild.Stored(r.Id)}";
            g.Corner = Loc.T("en el almacén", "in storage");
            g.CornerColor = HudKit.Dim;
            goods.Add(g.Can(Loc.T("Poner en el mostrador", "Put on the counter"), () =>
            {
                if (!guild.ListResource(r.Id)) return;
                Log(Loc.T($"En venta en el mostrador: {SupplyName(r.Id)} a {Currency.Format(guild.ShopPrice(r))}", $"Listed on counter: {SupplyName(r.Id)} at {Currency.Format(guild.ShopPrice(r))}"), LogTab.Sales);
                Save();
            }, NoSlot, HudKit.Look.Gold));
        }
        return goods;
    }

    // What the guild sells, for an adventurer.
    List<Good> GuildStockForAdventurer()
    {
        var goods = new List<Good>();
        foreach (var r in narrative?.Resources ?? new List<Resource>())
        {
            if (Guild.IsGoods(r) || !guild.IsListed(r.Id) || guild.OnShelf(r.Id) <= 0) continue;
            int units = guild.OnShelf(r.Id), price = guild.ListedResourcePlayerPrice(r.Id);
            var g = ResourceGood("casilla", r);
            g.Foot = Currency.Format(price);
            g.Corner = $"× {units}";
            g.Price = price;
            g.Can(Loc.T("Comprar uno", "Buy one"), () => BuyGuildListedItem(r, 1), GuildListingCannotBuyReason(r, 1, units), HudKit.Look.Gold);
            goods.Add(g.Can(Loc.T($"Comprar {ShowcaseBulkUnits}", $"Buy {ShowcaseBulkUnits}"), () => BuyGuildListedItem(r, ShowcaseBulkUnits), GuildListingCannotBuyReason(r, ShowcaseBulkUnits, units)));
        }
        foreach (var offer in guild.SaleList.Where(o => o?.Weapon != null && !Weapon.HasHiddenMagic(o.Weapon)).ToList())
        {
            var g = WeaponGood("venta", offer.Weapon);
            int price = guild.GuildWeaponPlayerPrice(offer);
            g.Foot = Currency.Format(price);
            g.Price = price;
            goods.Add(g.Can(Loc.T("Comprar", "Buy"), () => BuyGuildWeaponItem(offer), GuildWeaponCannotBuyReason(offer), HudKit.Look.Gold));
        }
        return goods;
    }

    List<Good> CrownGoods(ShowcaseTab tab)
    {
        var goods = new List<Good>();
        foreach (var r in guild.ShowcaseItems(tab))
        {
            // Arrows and bolts go by the sheaf; the last one is cut to what still fits in the quiver.
            int sheaf = 1;
            var g = ResourceGood("corona", r);
            if (Ammo.KindOf(r.Id) is AmmoKind kind)
            {
                int carried = guild.PlayerGear.AmmoCount(kind);
                sheaf = Mathf.Clamp(AmmoTuning.QuiverSize - carried, 1, AmmoTuning.BundleSize);
                g.Corner = $"{carried}/{AmmoTuning.QuiverSize}";
                g.Kind = Loc.T($"En haces de {AmmoTuning.BundleSize}\nLlevas {carried} de {AmmoTuning.QuiverSize}", $"In bundles of {AmmoTuning.BundleSize}\nYou carry {carried} of {AmmoTuning.QuiverSize}");
            }
            else if (r.Id == ShowcaseTuning.CanteenId) g.Corner = $"{guild.PlayerCanteens()}/{ShowcaseTuning.CanteenCarry}";
            int price = guild.ShowcasePlayerPrice(r) * sheaf, units = sheaf;
            g.Foot = Currency.Format(price);
            g.Price = price;
            g.Can(sheaf > 1 ? Loc.T($"Comprar {sheaf}", $"Buy {sheaf}") : Loc.T("Comprar", "Buy"), () => BuyShowcaseItem(r, units), ShowcaseCannotBuyReason(r, sheaf), HudKit.Look.Gold);
            if (tab == ShowcaseTab.Resources) g.Can(Loc.T($"Comprar {ShowcaseBulkUnits}", $"Buy {ShowcaseBulkUnits}"), () => BuyShowcaseItem(r, ShowcaseBulkUnits), ShowcaseCannotBuyReason(r, ShowcaseBulkUnits));
            goods.Add(g);
        }
        return goods;
    }

    // The Crown's plain pieces of the weight shown, for an adventurer.
    void CrownArmourGoods(List<Good> goods)
    {
        var weight = ArmouryTuning.ShopWeights[armourWeightShown];
        foreach (var slot in ArmouryTuning.BuyOrder)
        {
            var piece = guild.CrownPiece(weight, slot);
            int price = guild.ArmourPrice(piece);
            var g = ArmourGood("corona", piece);
            g.Id = $"corona{weight}{slot}";
            g.Foot = Currency.Format(price);
            g.Price = price;
            goods.Add(g.Can(Loc.T("Comprar", "Buy"), () => { if (guild.BuyArmour(weight, slot)) ArmourBought(piece, price); }, ArmourCannotBuyReason(price), HudKit.Look.Gold));
        }
    }

    List<Good> WeaponsToAppraise()
    {
        var goods = new List<Good>();
        void Add(GearItem item, string where)
        {
            if (item?.Kind != GearKind.Weapon || !Weapon.HasHiddenMagic(item.Weapon)) return;
            var w = item.Weapon;
            var g = WeaponGood("tasar", w);
            int cost = guild.AppraisalCostOf(w);
            g.Foot = Currency.Format(cost);
            g.Corner = where;
            g.CornerColor = HudKit.Light;
            g.Price = cost;
            g.PriceLabel = Loc.T("Tasarla cuesta", "Appraisal costs");
            goods.Add(g.Can(Loc.T("Tasar", "Appraise"), () => AppraisePlayerCarriedWeapon(w), PlayerAppraiseCannotReason(w), HudKit.Look.Gold));
        }
        Add(guild.PlayerGear.MainHand, Loc.T("mano principal", "main hand"));
        Add(guild.PlayerGear.OffHand, Loc.T("mano secundaria", "off hand"));
        foreach (var item in guild.PlayerGear.Backpack) Add(item, Loc.T("mochila", "backpack"));
        return goods;
    }

    // ---- A townsfolk's shop ----

    List<Good> TownShopGoods(Home shop)
    {
        var goods = new List<Good>();
        foreach (var pair in shop.ShopForSale.OrderBy(p => p.Key, StringComparer.Ordinal).ToList())
        {
            if (pair.Value <= 0 || guild.Story?.FindResource(pair.Key) is not Resource r) continue;
            int price = Guild.ShopSellPrice(r), units = pair.Value;
            var g = ResourceGood("tienda", r);
            g.Foot = Currency.Format(price);
            g.Corner = $"× {units}";
            g.Price = price;
            if (!AdventurerMode) g.Kind += "\n" + (Guild.IsGoods(r) ? Loc.T("Va a tu mochila y lo pagas tú", "Goes to your bag, on your coin") : Loc.T("Va al almacén y lo paga la caja", "Goes to storage, on the guild's coin"));
            g.Can(Loc.T("Comprar uno", "Buy one"), () => BuyFromShop(shop, r, 1), TownShopBlocker(shop, r, 1, units, price), HudKit.Look.Gold);
            goods.Add(g.Can(Loc.T("Comprar 5", "Buy 5"), () => BuyFromShop(shop, r, 5), TownShopBlocker(shop, r, 5, units, price)));
        }
        // The pieces the owner made: for the player's backpack, with the player's money.
        foreach (var piece in shop.Armour.OrderByDescending(Guild.ArmourValue).ToList())
        {
            int price = Guild.ArmourValue(piece);
            var g = ArmourGood("tienda", piece);
            g.Foot = Currency.Format(price);
            g.Corner = Loc.T("hecha aquí", "made here");
            g.Price = price;
            goods.Add(g.Can(Loc.T("Comprar", "Buy"), () =>
            {
                if (!guild.PlayerBuysShopArmour(shop, piece)) return;
                string who = AdventurerMode ? guild.PlayerAdventurer.ShownName : Loc.T("El Jefe", "The Guildmaster");
                Log(Loc.T($"{who} compró {GearText.ArmourPhrase(piece)} a {shop.Owner.ShownName} por {Currency.Format(price)}", $"{who} bought {GearText.ArmourPhrase(piece)} from {shop.Owner.ShownName} for {Currency.Format(price)}"), LogTab.Sales, guild.PlayerAdventurer);
                Save();
            }, shop.Owner == guild.PlayerAdventurer ? Loc.T("Es tu tienda", "Your own shop") : BagFull ?? (guild.PlayerCopper < price ? Loc.T("No te alcanza", "Not enough coin") : null), HudKit.Look.Gold));
        }
        return goods;
    }

    string TownShopBlocker(Home shop, Resource r, int n, int units, int price)
    {
        bool mine = AdventurerMode || Guild.IsGoods(r);
        if (units < n) return Loc.T("No tiene tantas", "It has not got that many");
        if (AdventurerMode && shop.Owner == guild.PlayerAdventurer) return Loc.T("Es tu tienda", "Your own shop");
        if ((long)price * n > (AdventurerMode ? guild.PlayerCopper : mine ? guild.BossCopper : guild.Copper)) return mine ? Loc.T("No te alcanza", "Not enough coin") : Loc.T("No alcanza la caja", "The coffers fall short");
        if (mine ? guild.PlayerGear.RoomFor(r.Id) < n : guild.StockUnits + n > guild.StockCapacity) return mine ? Loc.T("No entra en tu mochila", "It does not fit in your bag") : Loc.T("El almacén está lleno", "The storeroom is full");
        return null;
    }
}
