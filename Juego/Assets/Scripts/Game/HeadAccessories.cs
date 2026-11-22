using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AdventurersGuild.Core;
using UnityEngine;

// Catalog of VRoid head accessories loaded once from Resources/Personajes/adornos/adornos.json.
public static class HeadAccessories
{
    public const int CreatorMaxAccessories = 2;

    const string CatalogResourcePath = "Personajes/adornos/adornos";
    static readonly string[] CreatorSlotIds = { "hair_accessory", "hair_accessory_2" };
    static readonly HashSet<string> TiedToTheirHair = new HashSet<string>(StringComparer.Ordinal)
    {
        "cinta",
        "coleteros",
        "gomitas",
        "lazitos",
        "lazos_grandes", // only on the styles it suits (adornos.json)
    };
    // shop or creator extras: never put on an NPC just because its hairstyle is listed (bows on every girl would flood the
    // town; lazitos would sit on top of the gomitas of trenzas)
    static readonly HashSet<string> NeverDefault = new HashSet<string>(StringComparer.Ordinal)
    {
        "lazos_grandes",
        "lazitos",
    };

    public sealed class Entry
    {
        public string Id { get; }
        public string Name { get; }
        public Rarity Rarity { get; }
        public IReadOnlyList<string> Styles { get; }

        public Entry(string id, string name, Rarity rarity, string[] styles)
        {
            Id = id;
            Name = name;
            Rarity = rarity;
            Styles = Array.AsReadOnly(styles ?? Array.Empty<string>());
        }

        public bool HasStyle(string hairStyle)
        {
            if (string.IsNullOrEmpty(hairStyle)) return false;
            for (int i = 0; i < Styles.Count; i++)
            {
                if (string.Equals(Styles[i], hairStyle, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }

    [Serializable]
    sealed class CatalogJson
    {
        public EntryJson[] items;
    }

    [Serializable]
    sealed class EntryJson
    {
        public string id;
        public string nombre;
        public string rareza;
        public string[] estilos;
    }

    static ReadOnlyCollection<Entry> allEntries;
    static Dictionary<string, Entry> entriesById;
    static readonly Dictionary<string, IReadOnlyList<string>> DefaultsCache = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);

    public static IReadOnlyList<Entry> All => EnsureLoaded();

    public static Entry Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        EnsureLoaded();
        return entriesById.TryGetValue(id, out var entry) ? entry : null;
    }

    // Accessories tied to a specific hair silhouette float on other cuts; the rest sit cleanly on any style.
    public static bool Fits(string id, string hairStyle)
    {
        var entry = Find(id);
        if (entry == null) return false;
        if (!TiedToTheirHair.Contains(entry.Id)) return true;
        return entry.HasStyle(hairStyle);
    }

    public static IReadOnlyList<string> DefaultsFor(string hairStyle)
    {
        if (string.IsNullOrEmpty(hairStyle)) return Array.Empty<string>();
        var entries = EnsureLoaded();
        if (DefaultsCache.TryGetValue(hairStyle, out var cached))
            return cached;

        var matched = new List<string>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].HasStyle(hairStyle) && !NeverDefault.Contains(entries[i].Id))
                matched.Add(entries[i].Id);
        }
        IReadOnlyList<string> result = matched.Count == 0 ? Array.Empty<string>() : matched.AsReadOnly();
        DefaultsCache[hairStyle] = result;
        return result;
    }

    // Maps the creator's 1-based choice indices (0 = none) to deduplicated catalog ids.
    public static void FromCreator(CharacterLook look, List<string> target)
    {
        target.Clear();
        if (look == null) return;
        var entries = EnsureLoaded();
        for (int i = 0; i < CreatorSlotIds.Length && target.Count < CreatorMaxAccessories; i++)
        {
            int option = look.Get(CreatorSlotIds[i], 0);
            if (option <= 0 || option > entries.Count) continue;
            string id = entries[option - 1].Id;
            if (!target.Contains(id))
                target.Add(id);
        }
    }

    public static IReadOnlyList<string> FromCreator(CharacterLook look)
    {
        var result = new List<string>(CreatorMaxAccessories);
        FromCreator(look, result);
        return result;
    }

    static ReadOnlyCollection<Entry> EnsureLoaded()
    {
        if (allEntries != null) return allEntries;

        var list = new List<Entry>();
        entriesById = new Dictionary<string, Entry>(StringComparer.Ordinal);

        var asset = Resources.Load<TextAsset>(CatalogResourcePath);
        if (asset == null || string.IsNullOrWhiteSpace(asset.text))
        {
            Debug.LogWarning($"HeadAccessories: catalog not found or empty at '{CatalogResourcePath}'.");
            allEntries = list.AsReadOnly();
            return allEntries;
        }

        var catalog = JsonUtility.FromJson<CatalogJson>("{\"items\":" + asset.text + "}");
        if (catalog?.items != null)
        {
            for (int i = 0; i < catalog.items.Length; i++)
            {
                var raw = catalog.items[i];
                if (raw == null || string.IsNullOrEmpty(raw.id) || entriesById.ContainsKey(raw.id))
                    continue;
                Rarity rarity = Enum.TryParse(raw.rareza, true, out Rarity parsed) && Enum.IsDefined(typeof(Rarity), parsed)
                    ? parsed
                    : Rarity.Common;
                string name = string.IsNullOrEmpty(raw.nombre) ? raw.id : raw.nombre;
                var entry = new Entry(raw.id, name, rarity, raw.estilos);
                list.Add(entry);
                entriesById[entry.Id] = entry;
            }
        }

        allEntries = list.AsReadOnly();
        return allEntries;
    }
}
