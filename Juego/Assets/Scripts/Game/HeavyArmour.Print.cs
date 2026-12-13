using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The thread print on Rare-and-up cloth (ArmourPrints): motif and colour per worn piece, set on its renderers' property block.
// Only materials on TelaEstampada.shader (ArmourImport print: true) read it; the others ignore the block.
public sealed partial class HeavyArmour
{
    const string PrintMaskPath = "Armaduras/texturas/estampado_";
    static readonly int PrintMaskId = Shader.PropertyToID("_PrintMask"), PrintColorId = Shader.PropertyToID("_PrintColor"),
        PrintRepId = Shader.PropertyToID("_PrintRep"), PrintStrengthId = Shader.PropertyToID("_PrintStrength");
    // The elven archer's embroidery: a fine, faint motif (the shader default is 4 tiles per metre at full strength, the witch's bold print).
    const float ArcherRarePrintRep = 10f, ArcherRarePrintStrength = 0.55f;
    const float CraneRarePrintRep = 8f, CraneRarePrintStrength = 0.48f;
    static readonly string[] CraneRareMotifs = { "rombos", "enredadera", "flores" };
    // Where the elven archer's print goes: "the point isn't that the WHOLE uniform has those motifs, it's knowing where to put them so it
    // looks pretty: on the skirt, on the cape or on the gloves" (author, 2026-12-09). The bodice silk and the sash stay plain.
    [Flags] public enum PrintZone { None = 0, Cape = 1, Skirt = 2, Gloves = 4 }
    static readonly PrintZone[] ArcherRareZoneOptions = { PrintZone.Cape, PrintZone.Skirt, PrintZone.Gloves, PrintZone.Cape | PrintZone.Gloves, PrintZone.Skirt | PrintZone.Gloves };
    static readonly int[] ArcherRareCapeVariants = { 0, 2, 4, 5, 7 }; // half hood (0, 5, 7) and long open cape (2, 4); the others have none

    // The zones a seed prints: its option from the table; a Cape with no cape on that variant goes to the Skirt.
    public static PrintZone ArcherRareZones(int seed)
    {
        var zones = ArcherRareZoneOptions[ArmourPrints.Choice(seed, ArcherRareZoneOptions.Length)];
        if ((zones & PrintZone.Cape) != 0 && Array.IndexOf(ArcherRareCapeVariants, ArcherRareVariantOf(seed)) < 0)
            zones = (zones & ~PrintZone.Cape) | PrintZone.Skirt;
        return zones;
    }

    // True when this material slot of that worn piece is in a zone the seed prints.
    static bool ArcherRarePrinted(string piece, string material, int seed)
    {
        var zones = ArcherRareZones(seed);
        if (IsArcherRareTop(piece)) return (zones & PrintZone.Cape) != 0 && material.StartsWith(ArcherRareMatCape, StringComparison.Ordinal);
        if (IsArcherRareLegs(piece)) return (zones & PrintZone.Skirt) != 0 && material.StartsWith(ArcherRareMatSilk, StringComparison.Ordinal);
        if (IsArcherRareBracers(piece)) return (zones & PrintZone.Gloves) != 0 && material.StartsWith(ArcherRareMatSilk, StringComparison.Ordinal);
        return false;
    }

    static readonly Dictionary<string, Texture2D> PrintMasks = new Dictionary<string, Texture2D>();
    static MaterialPropertyBlock printBlock;

    // After Equip, like DyeMage: each worn printed piece gets its seed's motif and thread colour.
    public void DyePrints(IEnumerable<GearItem> worn, bool woman, AdventurerClass? cls)
    {
        if (worn == null) return;
        printBlock ??= new MaterialPropertyBlock();
        foreach (var item in worn)
        {
            if (!ArmourPrints.Has(item)) continue;
            string[] names = WitchPieces(item, woman, cls); // the Witch, woman Marksman's Rare set, and Brawler Rare set are printed
            if (names.Length == 0) names = ArcherPieces(item, woman, cls);
            if (names.Length == 0 && CranePiece(item, woman, cls) is string crane && IsCraneRare(crane))
                names = new[] { crane, crane.Replace("_rara", "_tela_rara") };
            if (names.Length == 0 || IsHealer(names[0]) || IsArchmage(names[0]) || (IsArcher(names[0]) && !IsArcherRare(names[0]))) continue; // the archer's heads, archmage and Common pieces carry no print
            bool elven = IsArcherRare(names[0]); // the elven set takes nature motifs, the witch's list reads as logos on it
            bool craneRare = IsCraneRare(names[0]);
            string motif = elven ? ArmourPrints.ElvenMotifs[ArmourPrints.ElvenMotif(item.Seed)]
                : craneRare ? CraneRareMotifs[ArmourPrints.Choice(item.Seed, CraneRareMotifs.Length)]
                : ArmourPrints.Motifs[ArmourPrints.Motif(item.Seed)];
            if (!PrintMasks.TryGetValue(motif, out var mask) || mask == null)
                PrintMasks[motif] = mask = Resources.Load<Texture2D>(PrintMaskPath + motif + "_mask");
            if (mask == null) { Debug.LogError($"HeavyArmour: print mask '{motif}' not found."); continue; }
            uint rgb = ArmourPrints.Thread(item.Seed);
            if (craneRare && rgb == 0xAA1E2Du) rgb = 0xCDA04Eu; // crimson thread vanishes on crimson cloth: fall back to gold
            var colour = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            foreach (var smr in renderers)
            {
                if (smr == null || !Array.Exists(names, n => smr.name.StartsWith(n, StringComparison.Ordinal))) continue;
                if (!elven && !craneRare)
                {
                    smr.GetPropertyBlock(printBlock);
                    printBlock.SetTexture(PrintMaskId, mask);
                    printBlock.SetColor(PrintColorId, colour);
                    smr.SetPropertyBlock(printBlock);
                    continue;
                }
                if (craneRare)
                {
                    smr.GetPropertyBlock(printBlock);
                    printBlock.SetTexture(PrintMaskId, mask);
                    printBlock.SetColor(PrintColorId, colour);
                    printBlock.SetFloat(PrintRepId, CraneRarePrintRep);
                    printBlock.SetFloat(PrintStrengthId, CraneRarePrintStrength);
                    smr.SetPropertyBlock(printBlock);
                    continue;
                }
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) // per material slot: only the zone's silk prints
                {
                    printBlock.Clear();
                    printBlock.SetTexture(PrintMaskId, mask);
                    printBlock.SetColor(PrintColorId, colour);
                    printBlock.SetFloat(PrintRepId, ArcherRarePrintRep);
                    printBlock.SetFloat(PrintStrengthId, mats[i] != null && ArcherRarePrinted(names[0], mats[i].name, item.Seed) ? ArcherRarePrintStrength : 0f);
                    smr.SetPropertyBlock(printBlock, i);
                }
            }
        }
    }
}
