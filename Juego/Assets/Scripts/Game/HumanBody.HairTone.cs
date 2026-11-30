using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// Two-colour hair (creator «Dos colores»). Each hair vertex gets, from the bind pose, how far it hangs from its strand's
// root (0..1), its strand's hash and zone; the per-strand mask (HairTone.StrandMask) and that distance ride in the
// AnimeToon "paint" channel (uv 3, unused on hair) and the shader blends _Tint into _Tint2 along the strand.
public sealed partial class HumanBody
{
    public const string TonedHairSuffix = " (dos colores)"; // the hair mesh copy that carries the tones: same vertices
    static readonly int HairToneOnId = Shader.PropertyToID("_HairToneOn");
    static readonly int HairTint2Id = Shader.PropertyToID("_Tint2");
    static readonly int HairToneId = Shader.PropertyToID("_HairTone");
    const int HairToneUvChannel = 3;
    const string HairJointPrefix = "HairJoint";

    Mesh hairToneMesh;            // this body's own copy of its hair mesh, the only one that carries the channel
    float[] hairAlong, hairStrandHash;
    int[] hairStrandZone;
    (HairToneStyle style, float streaks) hairToneMaskKey = ((HairToneStyle)(-1), -1f);
    readonly List<Vector4> hairToneUvs = new List<Vector4>();

    void ApplyHairTone(HairToneLook look)
    {
        if (hairRenderer == null) return;
        if (look.On && hairRenderer.sharedMesh != hairToneMesh) BakeHairStrands();
        bool on = look.On && hairToneMesh != null && hairRenderer.sharedMesh == hairToneMesh;

        var (r, g, b) = ColorCode.Unpack(look.Rgb2);
        foreach (var mat in hairRenderer.sharedMaterials) // not hairMaterials: brows and lashes share the hair tint, not the strands
        {
            if (mat == null) continue;
            mat.SetFloat(HairToneOnId, on ? 1f : 0f);
            mat.SetColor(HairTint2Id, new Color(r, g, b, 1f));
            mat.SetVector(HairToneId, new Vector4((int)look.Style, look.Start, look.Soft, 0f));
        }
        if (!on || hairToneMaskKey == (look.Style, look.Streaks)) return; // the creator calls Apply every frame

        hairToneMaskKey = (look.Style, look.Streaks);
        hairToneUvs.Clear();
        for (int v = 0; v < hairAlong.Length; v++)
            hairToneUvs.Add(new Vector4(0f, hairAlong[v], HairTone.StrandMask(look, hairStrandHash[v], hairStrandZone[v]), 0f));
        hairToneMesh.SetUVs(HairToneUvChannel, hairToneUvs);
    }

    // Copies the hair mesh and finds, per vertex, its strand (the top HairJoint of its heaviest hair bone) and how far
    // along that strand it hangs: bind-pose distance from the strand's root joint over the farthest vertex of the strand.
    void BakeHairStrands()
    {
        var src = hairRenderer.sharedMesh;
        if (src == null) return;
        var bones = hairRenderer.bones;
        var bindposes = src.bindposes;
        var weights = src.boneWeights;
        var verts = src.vertices;
        if (weights.Length != verts.Length || bones.Length != bindposes.Length) return;

        var spring = hairRenderer.GetComponent<HairSpring>();
        var boneIndex = new Dictionary<Transform, int>();
        for (int i = 0; i < bones.Length; i++)
            if (bones[i] != null) boneIndex[bones[i]] = i;

        // strand of each bone: index into roots (-1 for Head and other non-hair bones)
        var roots = new List<Transform>();
        var strandOfBone = new int[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            strandOfBone[i] = -1;
            var t = bones[i];
            if (t == null || !t.name.StartsWith(HairJointPrefix)) continue;
            while (t.parent != null && t.parent.name.StartsWith(HairJointPrefix)) t = t.parent;
            int k = roots.IndexOf(t);
            if (k < 0) { k = roots.Count; roots.Add(t); }
            strandOfBone[i] = k;
        }

        var rootPos = new Vector3[roots.Count];
        for (int k = 0; k < roots.Count; k++)
            rootPos[k] = boneIndex.TryGetValue(roots[k], out int bi) ? bindposes[bi].inverse.MultiplyPoint3x4(Vector3.zero) : Vector3.zero;

        int n = verts.Length;
        hairAlong = new float[n];
        hairStrandHash = new float[n];
        hairStrandZone = new int[n];
        var strandOfVertex = new int[n];
        var longest = new float[roots.Count];
        for (int v = 0; v < n; v++)
        {
            var w = weights[v];
            int s = -1;
            float best = 0f;
            void Consider(int bone, float weight)
            {
                if (weight > best && bone >= 0 && bone < strandOfBone.Length && strandOfBone[bone] >= 0) { best = weight; s = strandOfBone[bone]; }
            }
            Consider(w.boneIndex0, w.weight0);
            Consider(w.boneIndex1, w.weight1);
            Consider(w.boneIndex2, w.weight2);
            Consider(w.boneIndex3, w.weight3);
            strandOfVertex[v] = s;
            if (s < 0) { hairStrandZone[v] = -1; continue; } // scalp held by the head: root colour, never a streak
            hairAlong[v] = Vector3.Distance(verts[v], rootPos[s]);
            longest[s] = Mathf.Max(longest[s], hairAlong[v]);
            hairStrandHash[v] = HairTone.StrandHash(s);
            hairStrandZone[v] = spring != null ? (int)spring.ZoneOf(roots[s]) : (int)HairZone.Sides;
        }
        for (int v = 0; v < n; v++)
        {
            int s = strandOfVertex[v];
            if (s >= 0) hairAlong[v] = longest[s] > 1e-5f ? hairAlong[v] / longest[s] : 0f;
            else hairStrandHash[v] = 1f; // above any streak amount
        }

        if (hairToneMesh) Destroy(hairToneMesh);
        hairToneMesh = Instantiate(src);
        hairToneMesh.name = src.name + TonedHairSuffix;
        hairRenderer.sharedMesh = hairToneMesh;
        hairToneMaskKey = ((HairToneStyle)(-1), -1f);
    }
}
