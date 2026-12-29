using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive Purification Altar (Gacha reveal for sealed Dungeon Cores) + Appraiser desk UI.
public sealed class AltarPanel : GuildPanel
{
    public AltarPanel(GuildBootstrap hall) : base(hall) { }

    internal const float AltarReach = 2.6f;
    float gachaRevealTimer;
    GameObject gachaPillar;
    GameObject gachaOrb;

    Transform NearestPurificationAltar() => hall.NearestPiece(FurnitureType.PurificationAltar, AltarReach);

    int CountOwnedShard(CoreTier tier)
    {
        if (guild == null) return 0;
        string id = CoreRules.ShardIdForTier(tier);
        int inBag = guild.PlayerGear.CountResource(id);
        int inStock = guild.Stock.TryGetValue(id, out int s) ? s : 0;
        return inBag + inStock;
    }

    bool ConsumeOwnedShards(CoreTier tier, int amount)
    {
        if (guild == null || amount <= 0 || CountOwnedShard(tier) < amount) return false;
        string id = CoreRules.ShardIdForTier(tier);
        int left = amount;
        int bag = guild.PlayerGear.CountResource(id);
        if (bag > 0)
        {
            int takeBag = Mathf.Min(bag, left);
            guild.PlayerGear.RemoveResourceUnits(id, takeBag);
            left -= takeBag;
        }
        if (left > 0 && guild.Stock.TryGetValue(id, out int s))
        {
            int takeStock = Mathf.Min(s, left);
            if (takeStock >= s) guild.Stock.Remove(id);
            else guild.Stock[id] = s - takeStock;
        }
        return true;
    }

    int CountOwnedCore(CoreTier tier)
    {
        if (guild == null) return 0;
        string id = CoreRules.IdForTier(tier);
        int inBag = guild.PlayerGear.CountResource(id);
        int inStock = guild.Stock.TryGetValue(id, out int s) ? s : 0;
        return inBag + inStock;
    }

    bool ConsumeOwnedCore(CoreTier tier)
    {
        if (guild == null) return false;
        string id = CoreRules.IdForTier(tier);
        if (guild.PlayerGear.RemoveResourceUnits(id, 1)) return true;
        if (guild.Stock.TryGetValue(id, out int s) && s > 0)
        {
            if (s == 1) guild.Stock.Remove(id);
            else guild.Stock[id] = s - 1;
            return true;
        }
        return false;
    }

    public override void Tick(Keyboard k)
    {
        if (gachaRevealTimer > 0f)
        {
            gachaRevealTimer -= Time.deltaTime;
            if (gachaOrb)
            {
                float shake = Mathf.Lerp(0.08f, 0f, Mathf.Clamp01(gachaRevealTimer / 2.2f));
                gachaOrb.transform.localPosition = new Vector3(
                    UnityEngine.Random.Range(-shake, shake),
                    1.9f + 0.1f * Mathf.Sin(Time.time * 18f),
                    UnityEngine.Random.Range(-shake, shake));
                gachaOrb.transform.Rotate(0f, 240f * Time.deltaTime, 0f);
            }
            if (gachaRevealTimer <= 0f)
            {
                if (gachaOrb) UnityEngine.Object.Destroy(gachaOrb);
                if (gachaPillar) UnityEngine.Object.Destroy(gachaPillar);
            }
        }

        if (k == null || CraftingMinigameHud.IsOpen) return;
        if (k.eKey.wasPressedThisFrame && hall.CanOpenPanel && hall.LookedAtPiece(FurnitureType.PurificationAltar)) hall.OpenPanel(GuildBootstrap.Panel.Altar);
    }

    void TriggerGachaBeam(Transform altar, Rarity rarity)
    {
        if (!altar) return;
        if (gachaOrb) UnityEngine.Object.Destroy(gachaOrb);
        if (gachaPillar) UnityEngine.Object.Destroy(gachaPillar);
        Color col = rarity switch
        {
            Rarity.Uncommon => new Color(0.28f, 0.90f, 0.42f),
            Rarity.Rare => new Color(0.28f, 0.62f, 1.0f),
            Rarity.Epic => new Color(0.76f, 0.34f, 1.0f),
            Rarity.Legendary => new Color(1.0f, 0.78f, 0.18f),
            Rarity.Mythic => new Color(0.95f, 0.18f, 0.28f),
            _ => new Color(0.85f, 0.85f, 0.90f),
        };
        ProceduralMesh.Init();
        gachaPillar = new GameObject("PilarGacha", typeof(MeshFilter), typeof(MeshRenderer));
        gachaPillar.transform.SetParent(altar, false);
        gachaPillar.transform.localPosition = new Vector3(0f, 3.0f, 0f);
        gachaPillar.transform.localScale = new Vector3(0.45f, 3.0f, 0.45f);
        gachaPillar.GetComponent<MeshFilter>().sharedMesh = ProceduralMesh.cylinder;
        gachaPillar.GetComponent<MeshRenderer>().sharedMaterial = CombatFx.Transparent(new Color(col.r, col.g, col.b, 0.38f), col * 2.4f);

        gachaOrb = new GameObject("OrbeGacha", typeof(MeshFilter), typeof(MeshRenderer));
        gachaOrb.transform.SetParent(altar, false);
        gachaOrb.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        gachaOrb.transform.localScale = Vector3.one * 0.38f;
        gachaOrb.GetComponent<MeshFilter>().sharedMesh = ProceduralMesh.sphere;
        gachaOrb.GetComponent<MeshRenderer>().sharedMaterial = CombatFx.Transparent(col, col * 3.0f);
        gachaRevealTimer = 2.6f;
        GuildSfx.PlayGachaChime(rarity);
    }

    enum Tab { Cores, Appraise }

    const float Width = 1120f, Height = 610f;
    Tab tab;

    static float P(float v) => HudKit.Px(v);

    public override void Draw()
    {
        var r = HudKit.BeginMenu(Width, Height, Loc.T("Altar de purificación", "Purification altar"), out bool close);
        var page = new Rect(r.x + P(26f), r.y + P(68f), r.width - P(52f), r.height - P(88f));
        int now = HudKit.Tabs(page.x, r.y + P(24f), new[] { Loc.T("Núcleos", "Cores"), Loc.T("Tasar con la lupa", "Read with the lens") }, (int)tab);
        if (now != (int)tab) { tab = (Tab)now; hall.ForgetGoods(); }
        HudKit.Text(new Rect(page.x, r.y + P(24f), page.width - P(110f), P(28f)), Loc.T($"Caja {Currency.Format(guild.Copper)}", $"Coffers {Currency.Format(guild.Copper)}"), 15f, HudKit.Pale, anchor: TextAnchor.MiddleRight);
        if (tab == Tab.Cores) DrawCores(page); else DrawAppraisal(page);
        HudKit.EndMenu();
        if (close) ClosePanel();
    }

    void DrawCores(Rect page)
    {
        int seals = guild.PlayerGear.CountResource(CoreRules.PurifierSealId);
        var strip = new Rect(page.x, page.y, page.width, P(46f));
        HudKit.Card(strip);
        HudKit.Well(new Rect(strip.x + P(4f), strip.y + P(3f), P(38f), P(38f)), GearIcons.OfResource(CoreRules.PurifierSealId));
        HudKit.Fit(new Rect(strip.x + P(54f), strip.y, P(420f), strip.height), Loc.T($"Sellos purificadores: {seals}. Cada núcleo gasta uno.", $"Purifier seals: {seals}. Each core takes one."), 15f, HudKit.White);
        bool pays = guild.Copper >= CoreRules.PurifierSealPrice;
        if (HudKit.Button(new Rect(strip.xMax - P(230f), strip.y + P(6f), P(218f), P(33f)), Loc.T($"Comprar sello · {Currency.Format(CoreRules.PurifierSealPrice)}", $"Buy a seal · {Currency.Format(CoreRules.PurifierSealPrice)}"), HudKit.Look.Blue, pays))
        {
            guild.Copper -= CoreRules.PurifierSealPrice;
            guild.PlayerGear.AddResource(CoreRules.PurifierSealId, 1);
            HudKit.Toast(Loc.T("+1 sello purificador", "+1 purifier seal"));
            GuildSfx.PlayCoinClink();
            Save();
        }
        page.yMin += P(60f);

        var goods = new List<GuildBootstrap.Good>();
        foreach (CoreTier t in Enum.GetValues(typeof(CoreTier)))
        {
            var tier = t;
            string id = CoreRules.IdForTier(tier), name = CoreRules.DisplayName(tier, Loc.IsEnglish);
            int cores = CountOwnedCore(tier), shards = CountOwnedShard(tier), sell = CoreRules.CrownSellPrice(tier);
            var rarity = (Rarity)(int)tier;
            var g = new GuildBootstrap.Good
            {
                Id = id, Icon = GearIcons.OfResource(id), Name = name, Rarity = WeaponModel.RarityColor[(int)rarity], Kind = DisplayText.Of(rarity), Foot = $"×{cores}",
                Corner = shards > 0 ? Loc.T($"{shards} de {CoreRules.ShardsPerCore} fragmentos", $"{shards} of {CoreRules.ShardsPerCore} shards") : null, CornerColor = HudKit.Pale,
                Text = Loc.T("Al purificarlo sale un arma sin tasar y algunas monedas, a veces un material.", "Purifying it gives an unappraised weapon and some coins, sometimes a material."),
            };
            g.Needs.Add(new GuildBootstrap.Part { Icon = g.Icon, Name = name, Have = cores, Units = 1 });
            g.Needs.Add(new GuildBootstrap.Part { Icon = GearIcons.OfResource(CoreRules.PurifierSealId), Name = Loc.T("Sello purificador", "Purifier seal"), Have = seals, Units = 1 });
            goods.Add(g.Can(Loc.T("Purificar", "Purify"), () => Purify(tier, g.Icon), cores <= 0 ? Loc.T("No tienes este núcleo", "You have no such core") : seals <= 0 ? Loc.T("Te falta un sello", "You need a seal") : null, HudKit.Look.Gold)
                .Can(Loc.T($"Unir {CoreRules.ShardsPerCore} fragmentos", $"Fuse {CoreRules.ShardsPerCore} shards"), () => Fuse(tier, g.Icon), CoreRules.CanFuseShards(shards) ? null : "")
                .Can(Loc.T($"Vender a la Corona · {Currency.Format(sell)}", $"Sell to the Crown · {Currency.Format(sell)}"), () =>
                {
                    if (!ConsumeOwnedCore(tier)) return;
                    guild.Copper += sell;
                    HudKit.Toast(Loc.T($"+{Currency.Format(sell)} a la caja", $"+{Currency.Format(sell)} to the coffers"));
                    GuildSfx.PlayCoinClink();
                    Save();
                }, cores > 0 ? null : "", HudKit.Look.Dark));
        }
        hall.DrawGoods(page, goods, "");
    }

    void Fuse(CoreTier tier, Texture icon)
    {
        if (!ConsumeOwnedShards(tier, CoreRules.ShardsPerCore)) return;
        string cid = CoreRules.IdForTier(tier);
        if (guild.PlayerGear.AddResource(cid, 1) == 0)
            guild.Stock[cid] = guild.Stock.TryGetValue(cid, out int cur) ? cur + 1 : 1;
        HudKit.Reveal(HudKit.Scene.Magic, GearIcons.OfResource(CoreRules.ShardIdForTier(tier)), icon, CoreRules.DisplayName(tier, Loc.IsEnglish), Loc.T($"Uniste {CoreRules.ShardsPerCore} fragmentos", $"You fused {CoreRules.ShardsPerCore} shards"), WeaponModel.RarityColor[(int)tier]);
        GuildSfx.PlayGachaChime(Rarity.Common);
        Save();
    }

    void Purify(CoreTier tier, Texture icon)
    {
        if (guild.PlayerGear.CountResource(CoreRules.PurifierSealId) <= 0 || !ConsumeOwnedCore(tier)) return;
        guild.PlayerGear.RemoveResourceUnits(CoreRules.PurifierSealId, 1);
        var res = CoreRules.Purify(tier, rng, rng.Next(), guild.HasLicense(GuildLicense.MasterAltar) ? GuildLicenseCatalog.AltarCopperFactor : 1);
        if (res.Weapon != null) guild.Storage.Add(res.Weapon);
        guild.Copper += res.BonusCopper;
        if (!string.IsNullOrEmpty(res.MaterialId)) guild.PlayerGear.AddResource(res.MaterialId, res.MaterialUnits);
        TriggerGachaBeam(NearestPurificationAltar(), res.Rarity);
        string extra = string.IsNullOrEmpty(res.MaterialId) ? "" : $" · +{res.MaterialUnits} {ResourceText.Name(guild, res.MaterialId, plural: res.MaterialUnits != 1)}";
        HudKit.Reveal(HudKit.Scene.Magic, icon, res.Weapon != null ? GearIcons.OfWeapon(res.Weapon) : GearIcons.OfResource(res.MaterialId), res.Weapon != null ? DisplayText.WeaponName(res.Weapon) : res.DisplayTitle,
            $"{DisplayText.Of(res.Rarity)} · +{Currency.Format(res.BonusCopper)}{extra}\n{(res.Weapon != null ? Loc.T("Queda en el almacén, sin tasar", "It goes to storage, not appraised") : "")}", WeaponModel.RarityColor[(int)res.Rarity]);
        Save();
    }

    void DrawAppraisal(Rect page)
    {
        int level = guild.PlayerMainJobLevel(MainJob.Appraiser), crystals = guild.BuiltCount(Building.AppraisalCrystal);
        HudKit.Fit(new Rect(page.x, page.y, page.width, P(30f)), hall.TradeLine(MainJob.Appraiser) + (level > 0 ? Loc.T($" · precisión hasta {AppraisalRules.EffectivePrecision(level, crystals) * 100f:0} % · tasar así no cuesta nada", $" · up to {AppraisalRules.EffectivePrecision(level, crystals) * 100f:0} % precise · reading it yourself is free") : ""), 14.5f, HudKit.Dim);
        page.yMin += P(42f);
        var goods = new List<GuildBootstrap.Good>();
        foreach (var w in guild.Storage.FindAll(w => w != null && w.AppraisedValue == null))
        {
            var weapon = w;
            var g = hall.WeaponGood("lupa", weapon);
            g.Foot = "?";
            goods.Add(g.Can(Loc.T("Mirar con la lupa", "Look through the lens"), () =>
                CraftingMinigameHud.Open(new AppraiserLensSession(level, rng.Next()), $"{DisplayText.Of(MainJob.Appraiser)} · {DisplayText.WeaponName(weapon)}", done =>
                {
                    if (!guild.AppraiseByHand(weapon, done.NormalizedScore, crystals, rng)) return;
                    HudKit.Reveal(HudKit.Scene.Magic, null, GearIcons.OfWeapon(weapon), $"≈{Currency.Format(weapon.AppraisedValue.Value)}", DisplayText.WeaponName(weapon), WeaponModel.RarityColor[(int)weapon.Rarity], CraftingMinigameHud.StarsOf(done.Quality));
                    GuildSfx.PlayGachaChime(weapon.Rarity);
                    hall.TellTradeLevel(MainJob.Appraiser, level);
                    Save();
                }, GearIcons.OfWeapon(weapon)), level > 0 ? null : Loc.T("Falta el oficio", "Trade not learned"), HudKit.Look.Gold));
        }
        hall.DrawGoods(page, goods, Loc.T("No hay armas sin tasar en el almacén.", "No unappraised weapons in storage."));
    }
}
