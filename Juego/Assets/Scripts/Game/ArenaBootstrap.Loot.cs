using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;

// Base loot of the forest and meadow outings (ForestLoot): loose finds are picked up, crates and barrels broken,
// chests opened, all with one press of E; the contents float up as a note and join what the party gathered.
public sealed partial class ArenaBootstrap
{
    struct LootFeedEntry
    {
        public string Header;
        public string Body;
        public float CreatedAt;
        public bool Empty;
    }

    const int MaxLootFeedEntries = 5;
    const float LootFeedHoldSeconds = 4.2f;
    const float LootFeedFadeSeconds = 0.8f;

    readonly List<LootFeedEntry> lootFeed = new List<LootFeedEntry>();
    GameObject[] forestLootVisuals = Array.Empty<GameObject>();
    float packFullNoteAt = float.NegativeInfinity;
    const float PackFullNoteSeconds = 4f; // between two «Mochila llena» notes, so a pile of loot does not flood the screen

    void PushLootFeed(string header, string body, bool empty = false)
    {
        if (string.IsNullOrEmpty(body)) return;
        lootFeed.Add(new LootFeedEntry { Header = header, Body = body, CreatedAt = Time.unscaledTime, Empty = empty });
        while (lootFeed.Count > MaxLootFeedEntries) lootFeed.RemoveAt(0);
    }

    // What the Boss picks up on a guild outing goes straight into his own pack (the Tab inventory) while it fits; returns the
    // units that went in. The rest stays with the outing's shared loot and goes to the store on the way back.
    int CarryResource(string id, int units)
    {
        if (BossGear == null || !IsGuildOuting || string.IsNullOrEmpty(id) || units <= 0) return 0;
        int carried = BossGear.AddResource(id, units, QuickStory.FindResource(id)?.Rarity ?? Rarity.Common);
        if (carried < units) PackFullNote();
        return carried;
    }

    bool CarryWeapon(Weapon w)
    {
        if (BossGear == null || !IsGuildOuting || w == null) return false;
        if (BossGear.TryAddToBackpack(GearItem.OfWeapon(w))) return true;
        PackFullNote();
        return false;
    }

    // Chest armour (any weight: what the Boss cannot wear is for selling): into the pack while it fits, else to the outing's haul,
    // which leaves it in the guild's armour store. BossGuild here is a copy that is dropped on the way back.
    void CarryArmour(GearItem piece)
    {
        if (piece == null) return;
        if (BossGear != null && IsGuildOuting && BossGear.TryAddToBackpack(piece)) return;
        if (IsGuildOuting) PackFullNote(toGuild: true);
        OutingHaul.Armour.Add(piece);
    }

    void PackFullNote(bool toGuild = false)
    {
        if (Time.unscaledTime < packFullNoteAt + PackFullNoteSeconds || !Player) return;
        packFullNoteAt = Time.unscaledTime;
        string text = BossPlateName != null && !toGuild ? "Mochila llena: va a tu depósito" : "Mochila llena: va al almacén";
        Floating(Player.transform.position + Player.Forward * 1.2f + Vector3.up * 0.6f, text, UiTheme.WarningColor);
        Note(text);
    }

    void SpawnForestLoot()
    {
        forestLootVisuals = Array.Empty<GameObject>();
        if (ForestRun == null || ForestMap == null || !forestRoot) return;
        var loot = ForestRun.PlaceLoot(QuickStory);
        forestLootVisuals = ForestLootVisuals.Build(ForestMap, loot, forestRoot.transform);
    }

    int NearestForestLoot()
    {
        if (ForestRun == null || Cave == null || !Player) return -1;
        int best = -1;
        float bestDist = ForestGameTuning.PickupInteractRange;
        var p = Player.transform.position;
        var loot = ForestRun.Loot;
        for (int i = 0; i < loot.Count; i++)
        {
            if (loot[i].Opened) continue;
            var (wx, wz) = Cave.CellToWorld(loot[i].X, loot[i].Z);
            float d = FlatDistance(p, new Vector3(wx, 0f, wz));
            if (d <= bestDist) { bestDist = d; best = i; }
        }
        return best;
    }

    // E near a loot node, when no errand pickup or site is closer: true when the press was used here.
    bool UpdateForestLoot(Keyboard k)
    {
        int near = NearestForestLoot();
        if (near < 0) return false;
        if (k.eKey.wasPressedThisFrame && !pickupNeedsRelease && !fellNeedsRelease && !siteNeedsRelease
            && Player.Current == ArenaPlayer.Action.Idle && Player.Cast == null)
            OpenForestLoot(near);
        return true;
    }

    string LootPrompt(int index)
    {
        var n = ForestRun.Loot[index];
        return n.Kind switch
        {
            LootNodeKind.Crate => Loc.T("E: romper la caja", "E: break crate"),
            LootNodeKind.Barrel => Loc.T("E: romper el barril", "E: break barrel"),
            LootNodeKind.Chest => Loc.T("E: abrir el cofre", "E: open chest"),
            _ => n.Contents.Count > 0 ? Loc.T($"E: recoger {LootItemName(n.Contents[0].ItemId, n.Contents[0].Units)}", $"E: take {LootItemName(n.Contents[0].ItemId, n.Contents[0].Units)}") : Loc.T("E: recoger las monedas", "E: pick up coins"),
        };
    }

    string LootItemName(string id, int units)
    {
        if (Loc.IsEnglish) return ResourceText.EnglishName(id, plural: units != 1);
        var res = QuickStory.FindResource(id);
        return res == null ? id : units == 1 ? res.Unit : res.Units;
    }

    // «+2 manzanas, +3 de cobre», or the empty word for a container with nothing inside.
    public string FormatLootContents(LootNode n)
    {
        var parts = new List<string>(n.Contents.Count + 1);
        foreach (var (id, units) in n.Contents) parts.Add($"+{units} {LootItemName(id, units)}");
        if (n.Copper > 0) parts.Add(Loc.T($"+{n.Copper} de cobre", $"+{n.Copper} copper"));
        if (parts.Count > 0) return string.Join(", ", parts);
        return n.Kind == LootNodeKind.Barrel ? Loc.T("Vacío", "Empty") : Loc.T("Vacía", "Empty");
    }

    bool OpenForestLoot(int index)
    {
        if (ForestRun == null || Cave == null) return false;
        var n = ForestRun.OpenLoot(index, Bonuses.Copper);
        if (n == null) return false;
        foreach (var (id, units) in n.Contents) ForestRun.CarryLoot(id, CarryResource(id, units)); // the rest goes home with the errand
        var visual = index < forestLootVisuals.Length ? forestLootVisuals[index] : null;
        var (wx, wz) = Cave.CellToWorld(n.X, n.Z);
        var at = OnGround(wx, wz);
        switch (n.Kind)
        {
            case LootNodeKind.Crate:
            case LootNodeKind.Barrel:
                GameAudio.Play(Snd.WoodChop);
                if (visual)
                {
                    var splinters = ForestLootVisuals.Splinters(unchecked(ForestMap.Seed * 59 + index), visual.transform.position,
                        FurnitureStyle.FromSeed(ForestMap.Seed));
                    splinters.transform.SetParent(visual.transform.parent, true);
                    Destroy(visual);
                    forestLootVisuals[index] = splinters;
                }
                break;
            case LootNodeKind.Chest:
                GameAudio.Play(Snd.Chest);
                if (visual) ForestLootVisuals.OpenLid(visual);
                break;
            default:
                GameAudio.Play(n.Contents.Count == 0 ? Snd.Coins : Snd.Pickup);
                if (visual) Destroy(visual);
                if (index < forestLootVisuals.Length) forestLootVisuals[index] = null;
                break;
        }
        string text = FormatLootContents(n);
        bool empty = n.Contents.Count == 0 && n.Copper <= 0;
        Floating(at + Vector3.up * 0.8f, text, ForestGameTuning.PickupFloaterColor);
        string verb = n.Kind == LootNodeKind.Chest ? Loc.T("Cofre", "Chest") : n.Kind == LootNodeKind.Crate ? Loc.T("Caja rota", "Broken crate") : n.Kind == LootNodeKind.Barrel ? Loc.T("Barril roto", "Broken barrel") : Loc.T("Recogido", "Picked up");
        string feedBody = FormatLootFeedBody(n, text);
        PushLootFeed(verb, feedBody, empty);
        Note($"{verb}: {text}");
        return true;
    }

    string FormatLootFeedBody(LootNode n, string fallback)
    {
        var parts = new List<string>(n.Contents.Count + 1);
        foreach (var (id, units) in n.Contents) parts.Add($"+{units} {LootItemName(id, units)}");
        if (n.Copper > 0) parts.Add($"+{Currency.Format(n.Copper)}");
        return parts.Count > 0 ? string.Join("  ·  ", parts) : fallback;
    }

    // Items and copper found so far, for the result panel; empty when nothing was found.
    // lost: the whole group fell, and the coins found with it (what is in the bag stays).
    string ForestLootSummary(bool lost = false)
    {
        if (ForestRun == null) return "";
        var totals = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var n in ForestRun.Loot)
        {
            if (!n.Opened) continue;
            foreach (var (id, units) in n.Contents) totals[id] = (totals.TryGetValue(id, out int had) ? had : 0) + units;
        }
        var parts = new List<string>();
        foreach (var pair in totals) parts.Add($"{pair.Value} {LootItemName(pair.Key, pair.Value)}");
        if (ForestRun.LootCopper > 0 && !lost) parts.Add(Loc.T($"{ForestRun.LootCopper} de cobre", $"{ForestRun.LootCopper} copper"));
        return parts.Count == 0 ? "" : Loc.T("Botín: ", "Loot: ") + string.Join(", ", parts);
    }

    // ---------- Test helpers ----------

    public bool OpenForestLootForTest(int index) => OpenForestLoot(index);
    public GameObject ForestLootObjectForTest(int index) => index >= 0 && index < forestLootVisuals.Length ? forestLootVisuals[index] : null;
    public string ForestLootPromptForTest(int index) => LootPrompt(index);
    public string ForestLootSummaryForTest => ForestLootSummary();
}
