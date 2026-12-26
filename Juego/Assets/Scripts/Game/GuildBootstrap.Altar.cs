using System;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Interactive Purification Altar (Gacha reveal for sealed Dungeon Cores) + Appraiser desk UI.
public partial class GuildBootstrap
{
    const float AltarReach = 2.6f;
    bool showAltarMenu;
    string altarFeedback;
    CorePurifyResult lastPurifyResult;
    float gachaRevealTimer;
    GameObject gachaPillar;
    GameObject gachaOrb;

    Transform NearestPurificationAltar()
    {
        if (!player) return null;
        Vector3 p = player.transform.position;
        float bestSq = AltarReach * AltarReach;
        Transform best = null;
        for (int i = 0; i < placed.Count; i++)
        {
            if (Catalog[placed[i].entry].model != FurnitureType.PurificationAltar || !placed[i].piece) continue;
            var t = placed[i].piece.transform;
            Vector3 d = p - t.position;
            float sq = d.x * d.x + d.z * d.z;
            if (sq <= bestSq) { bestSq = sq; best = t; }
        }
        return best;
    }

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

    void UpdateAltarMenu(Keyboard k)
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
                if (gachaOrb) Destroy(gachaOrb);
                if (gachaPillar) Destroy(gachaPillar);
            }
        }

        if (k == null || CraftingMinigameHud.IsOpen) return;
        if (showAltarMenu)
        {
            if (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)
            {
                showAltarMenu = false;
                Cursor.lockState = CursorLockMode.Locked;
            }
            return;
        }
        if (!building && !showPause && !showStorageMenu && !showBossMenu && k.eKey.wasPressedThisFrame && NearestPurificationAltar() != null)
        {
            showAltarMenu = true;
            altarFeedback = null;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void TriggerGachaBeam(Transform altar, Rarity rarity)
    {
        if (!altar) return;
        if (gachaOrb) Destroy(gachaOrb);
        if (gachaPillar) Destroy(gachaPillar);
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

    void DrawAltarMenu()
    {
        if (!showAltarMenu || guild == null) return;
        float s = UiTheme.Scale;
        float w = 680f * s, h = 520f * s;
        var box = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        GUI.Box(box, GUIContent.none, UiTheme.Window);
        UiTheme.Corners(box);

        float pad = 16f * s, x = box.x + pad, y = box.y + pad, iw = w - pad * 2f;
        GUI.Label(new Rect(x, y, iw, 28f * s), Loc.T("[ Altar de Purificación · Núcleos ]", "[ Purification Altar · Cores ]"), UiTheme.WindowTitle);
        y += 34f * s;

        int seals = guild.PlayerGear.CountResource(CoreRules.PurifierSealId);
        GUI.Label(new Rect(x, y, iw * 0.55f, 24f * s),
            Loc.T($"Sellos Purificadores: {seals}", $"Purifier Seals: {seals}"), UiTheme.WindowText);
        if (GUI.Button(new Rect(x + iw * 0.56f, y, iw * 0.44f, 24f * s),
                Loc.T($"Comprar Sello ({CoreRules.PurifierSealPrice}c)", $"Buy Seal ({CoreRules.PurifierSealPrice}c)"), UiTheme.Button))
        {
            if (guild.Copper >= CoreRules.PurifierSealPrice)
            {
                guild.Copper -= CoreRules.PurifierSealPrice;
                guild.PlayerGear.AddResource(CoreRules.PurifierSealId, 1);
                altarFeedback = Loc.T("Compraste 1 Sello Purificador.", "Bought 1 Purifier Seal.");
            }
            else altarFeedback = Loc.T("Cobre insuficiente.", "Not enough copper.");
        }
        y += 34f * s;

        foreach (CoreTier tier in Enum.GetValues(typeof(CoreTier)))
        {
            int shards = CountOwnedShard(tier);
            int count = CountOwnedCore(tier);
            int sell = CoreRules.CrownSellPrice(tier);
            GUI.Label(new Rect(x, y, iw * 0.38f, 26f * s), $"{CoreRules.DisplayName(tier, Loc.IsEnglish)}: {count} ({shards}/{CoreRules.ShardsPerCore})", UiTheme.WindowText);
            GUI.enabled = CoreRules.CanFuseShards(shards);
            if (GUI.Button(new Rect(x + iw * 0.39f, y, iw * 0.19f, 26f * s), Loc.T("Unir (3→1)", "Fuse (3→1)"), UiTheme.Button))
            {
                if (ConsumeOwnedShards(tier, CoreRules.ShardsPerCore))
                {
                    string cid = CoreRules.IdForTier(tier);
                    if (guild.PlayerGear.AddResource(cid, 1) == 0)
                        guild.Stock[cid] = guild.Stock.TryGetValue(cid, out int cur) ? cur + 1 : 1;
                    altarFeedback = Loc.T($"Fusionaste 3 fragmentos en 1 {CoreRules.DisplayName(tier)}.", $"Fused 3 shards into 1 {CoreRules.DisplayName(tier, true)}.");
                    Save();
                }
            }
            GUI.enabled = count > 0 && seals > 0;
            if (GUI.Button(new Rect(x + iw * 0.59f, y, iw * 0.20f, 26f * s), Loc.T("Purificar", "Purify"), UiTheme.Button))
            {
                if (ConsumeOwnedCore(tier) && guild.PlayerGear.RemoveResourceUnits(CoreRules.PurifierSealId, 1))
                {
                    var res = CoreRules.Purify(tier, rng, rng.Next());
                    lastPurifyResult = res;
                    if (res.Weapon != null) guild.Storage.Add(res.Weapon);
                    guild.Copper += res.BonusCopper;
                    if (!string.IsNullOrEmpty(res.MaterialId)) guild.PlayerGear.AddResource(res.MaterialId, res.MaterialUnits);
                    TriggerGachaBeam(NearestPurificationAltar(), res.Rarity);
                    altarFeedback = Loc.T(
                        $"¡{res.Rarity}! Obtuviste {res.DisplayTitle} (sin tasar) + {res.BonusCopper}c" + (res.HasHiddenCurse ? " · ¡Aura extraña!" : ""),
                        $"{res.Rarity}! Pulled {res.DisplayTitle} (unappraised) + {res.BonusCopper}c" + (res.HasHiddenCurse ? " · Strange aura!" : ""));
                    Save();
                }
            }
            GUI.enabled = count > 0;
            if (GUI.Button(new Rect(x + iw * 0.80f, y, iw * 0.20f, 26f * s), Loc.T($"Vender ({sell}c)", $"Sell ({sell}c)"), UiTheme.Button))
            {
                if (ConsumeOwnedCore(tier))
                {
                    guild.Copper += sell;
                    altarFeedback = Loc.T($"Vendido a la Corona por {sell}c.", $"Sold to the Crown for {sell}c.");
                    Save();
                }
            }
            GUI.enabled = true;
            y += 32f * s;
        }

        y += 10f * s;
        int appLv = guild.PlayerMainJobLevel(MainJob.Appraiser);
        int crystals = guild.BuiltCount(Building.AppraisalCrystal);
        GUI.Label(new Rect(x, y, iw, 24f * s),
            Loc.T($"Tasador Nv.{appLv} · Cristales +{crystals} · Precisión {AppraisalRules.EffectivePrecision(appLv, crystals) * 100f:0}%",
                  $"Appraiser Lv.{appLv} · Crystals +{crystals} · Accuracy {AppraisalRules.EffectivePrecision(appLv, crystals) * 100f:0}%"), UiTheme.WindowSmall);
        y += 26f * s;

        var unappraised = guild.Storage.Find(wp => wp != null && wp.AppraisedValue == null);
        GUI.enabled = unappraised != null;
        if (GUI.Button(new Rect(x, y, iw, 30f * s),
                unappraised != null
                    ? Loc.T($"Tasar arma con Lupa Rúnica ({unappraised.Rarity} {unappraised.Family})", $"Appraise with Rune Lens ({unappraised.Rarity} {unappraised.Family})")
                    : Loc.T("No hay armas sin tasar en almacén", "No unappraised weapons in storage"), UiTheme.Button))
        {
            var wp = unappraised;
            CraftingMinigameHud.Open(new AppraiserLensSession(appLv, wp.BlueprintSeed), Loc.T("Tasador · Lupa Rúnica", "Appraiser · Rune Lens"), done =>
            {
                var (_, _, es, en) = AppraisalRules.AppraiseWeapon(wp, appLv, crystals, rng);
                if (appLv > 0) guild.GainPlayerMainJobExperience(MainJob.Appraiser, AppraisalRules.BaseXp);
                altarFeedback = Loc.IsEnglish ? en : es;
                Save();
            });
        }
        GUI.enabled = true;
        y += 40f * s;

        if (!string.IsNullOrEmpty(altarFeedback))
            GUI.Label(new Rect(x, y, iw, 54f * s), altarFeedback, UiTheme.WindowText);

        if (GUI.Button(new Rect(box.xMax - pad - 110f * s, box.yMax - pad - 28f * s, 110f * s, 28f * s), Loc.T("Cerrar [E]", "Close [E]"), UiTheme.Button))
        {
            showAltarMenu = false;
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
}
