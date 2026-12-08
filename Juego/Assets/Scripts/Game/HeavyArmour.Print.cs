using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The thread print on Rare-and-up cloth (ArmourPrints): motif and colour per worn piece, set on its renderers' property block.
// Only materials on TelaEstampada.shader (ArmourImport print: true) read it; the others ignore the block.
public sealed partial class HeavyArmour
{
    const string PrintMaskPath = "Armaduras/texturas/estampado_";
    static readonly int PrintMaskId = Shader.PropertyToID("_PrintMask"), PrintColorId = Shader.PropertyToID("_PrintColor");
    static readonly Dictionary<int, Texture2D> PrintMasks = new Dictionary<int, Texture2D>();
    static MaterialPropertyBlock printBlock;

    // After Equip, like DyeMage: each worn printed piece gets its seed's motif and thread colour.
    public void DyePrints(IEnumerable<GearItem> worn, bool woman, AdventurerClass? cls)
    {
        if (worn == null) return;
        printBlock ??= new MaterialPropertyBlock();
        foreach (var item in worn)
        {
            if (!ArmourPrints.Has(item)) continue;
            string[] names = WitchPieces(item, woman, cls); // the only printed set so far
            if (names.Length == 0) continue;
            int motif = ArmourPrints.Motif(item.Seed);
            if (!PrintMasks.TryGetValue(motif, out var mask))
                PrintMasks[motif] = mask = Resources.Load<Texture2D>(PrintMaskPath + ArmourPrints.Motifs[motif] + "_mask");
            if (mask == null) { Debug.LogError($"HeavyArmour: print mask '{ArmourPrints.Motifs[motif]}' not found."); continue; }
            uint rgb = ArmourPrints.Thread(item.Seed);
            var colour = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            foreach (var smr in renderers)
            {
                if (smr == null || !Array.Exists(names, n => smr.name.StartsWith(n, StringComparison.Ordinal))) continue;
                smr.GetPropertyBlock(printBlock);
                printBlock.SetTexture(PrintMaskId, mask);
                printBlock.SetColor(PrintColorId, colour);
                smr.SetPropertyBlock(printBlock);
            }
        }
    }
}
