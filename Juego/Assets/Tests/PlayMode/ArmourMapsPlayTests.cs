using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Every armour model as Unity imports it: no material left without one of its maps (Editor/ArmourSharedMaps.txt).</summary>
public class ArmourMapsPlayTests
{
    const string MapsKeyword = "_METALLICSPECGLOSSMAP"; // ArmourImport turns it on in every material it sets up
    const int ModelsPerUnload = 20;
    static readonly string[] MapSlots = { "_BaseMap", "_MetallicGlossMap", "_BumpMap" };

    [UnityTest]
    public IEnumerator NoArmourMaterialIsMissingAMap()
    {
        var missing = new SortedSet<string>();
        int materials = 0, models = 0;
        foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", "Armaduras"), "*.fbx"))
        {
            var model = Resources.Load<GameObject>("Armaduras/" + Path.GetFileNameWithoutExtension(file));
            if (model == null) continue;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !material.IsKeywordEnabled(MapsKeyword)) continue;
                    materials++;
                    foreach (string slot in MapSlots)
                        if (material.HasProperty(slot) && material.GetTexture(slot) == null) missing.Add($"{model.name}: {material.name} {slot}");
                }
            if (++models % ModelsPerUnload == 0) yield return Resources.UnloadUnusedAssets();
        }
        yield return Resources.UnloadUnusedAssets();
        Assert.Greater(materials, 0);
        Assert.IsEmpty(missing, string.Join("\n", missing));
    }
}
