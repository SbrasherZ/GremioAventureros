using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The woman's light leather sets (herramientas/blender/cuero_juegos.py: "de la Zarza", "del Halcon de Alba"), worn piece by piece
// as civil garments are, and what they need: the hair tucked in the hood (capucha_ligera.tuck_hair), the shade the hood throws on
// the face (face_shade), and the uniform pressed in under a leather piece worn over it.
public sealed partial class HeavyArmour
{
    const string LeatherTop = "cuero_pecho_", LeatherGloves = "cuero_guantes_", LeatherLegs = "cuero_piernas_",
        LeatherBoots = "cuero_botas_", LeatherHood = "cuero_capucha_";

    const float LeatherSkirtReach = 0.25f; // the falcon's short skirt and feather tail (m): with the robe's 0.4 they flew up to the waist at a run
    const float LeatherSole = 0.021f; // m the boots' soles and heels reach under the foot

    static bool IsLeatherTop(string piece) => piece.StartsWith(LeatherTop, StringComparison.Ordinal);
    static bool IsLeatherLegs(string piece) => piece.StartsWith(LeatherLegs, StringComparison.Ordinal); // tail or skirt on Cloth
    public static bool IsHood(string piece) => piece.StartsWith(LeatherHood, StringComparison.Ordinal) || piece == BanditClothes.Hood; // the bandit's: the same capucha_ligera hood in cloth

    // The model of a leather armour piece (the name under Resources/Armaduras without its sex), or null when it has none.
    public static string LeatherPiece(GearItem piece, bool woman)
    {
        if (piece == null || piece.Kind != GearKind.Armour || piece.Weight != Armour.Leather) return null;
        if (piece.Rarity == Rarity.Common) return LeatherCommonPiece(piece, woman);
        if (!woman) return LeatherManPiece(piece);
        // shortcut: Epic and up wear the Rare set until their own models are in.
        string set = piece.Rarity >= Rarity.Rare ? "zarza" : "halcon";
        string slot = piece.Slot switch
        {
            GearSlot.Head => LeatherHood,
            GearSlot.Chest => LeatherTop,
            GearSlot.Hands => LeatherGloves,
            GearSlot.Legs => LeatherLegs,
            GearSlot.Feet => LeatherBoots,
            _ => null,
        };
        return slot == null ? null : slot + set;
    }

    // His Uncommon set "del Halcon de Alba" (cuero_halcon_m.py) and Rare+ set "de la Zarza" (cuero_zarza_m.py):
    // every piece in eight cuts by the item's seed, exported as cuero_<slot>_{halcon,zarza}_s<k>_m. No hood.
    public const int LeatherManVariantCount = 8;
    const string LeatherManFalcon = "halcon_s", LeatherManThorn = "zarza_s";
    static bool IsLeatherMan(string piece) => piece.StartsWith("cuero_", StringComparison.Ordinal) && (piece.Contains(LeatherManFalcon) || piece.Contains(LeatherManThorn));

    static string LeatherManPiece(GearItem piece)
    {
        string slot = piece.Slot switch
        {
            GearSlot.Chest => LeatherTop,
            GearSlot.Hands => LeatherGloves,
            GearSlot.Legs => LeatherLegs,
            GearSlot.Feet => LeatherBoots,
            _ => null,
        };
        string set = piece.Rarity >= Rarity.Rare ? LeatherManThorn : LeatherManFalcon;
        return slot == null ? null : slot + set + ((piece.Seed % LeatherManVariantCount) + LeatherManVariantCount) % LeatherManVariantCount;
    }

    // The Common set "del Sendero" (cuero_ligero.py): hers by the item's seed, exported as cuero_<slot>_comun_s<k>
    // (cuero_comun_exportar.py); his, the one man's set (cuero_jubon, cuero_brazales, cuero_pantalon, cuero_botas). No hood.
    public const int LeatherCommonVariantCount = 8;
    public static int LeatherCommonVariantOf(int seed) => ((seed % LeatherCommonVariantCount) + LeatherCommonVariantCount) % LeatherCommonVariantCount;

    const float LeatherCommonSole = 0.010f; // m the Common boots' soles reach under the foot (cuero_ligero.py FOOT["sole"])
    static bool IsLeatherCommon(string piece) => (piece.StartsWith("cuero_", StringComparison.Ordinal) && piece.Contains("_comun_s")) || piece == "cuero_jubon" || piece == "cuero_brazales" || piece == "cuero_pantalon" || piece == "cuero_botas";
    static bool IsLeatherCommonBoots(string file) => file.StartsWith(LeatherBoots + "comun_s", StringComparison.Ordinal) || file == "cuero_botas_m";

    static string LeatherCommonPiece(GearItem piece, bool woman)
    {
        string slot = piece.Slot switch
        {
            GearSlot.Chest => woman ? LeatherTop : "cuero_jubon",
            GearSlot.Hands => woman ? LeatherGloves : "cuero_brazales",
            GearSlot.Legs => woman ? LeatherLegs : "cuero_pantalon",
            GearSlot.Feet => woman ? LeatherBoots : "cuero_botas",
            _ => null,
        };
        return slot == null ? null : Imported(woman ? slot + "comun_s" + LeatherCommonVariantOf(piece.Seed) : slot, woman);
    }

    // ---------- Garments under a leather piece ----------

    const float PressReach = 0.03f; // a garment vertex this far out of the piece over it goes in (m)
    const float PressGap = 0.0025f; // this far under it
    const float TunicOverTrousers = 0.014f; // the same, for the basic trousers under the work tunic
    const float PressPast = 0.004f; // looked for from a little outside the garment too
    const float PressArmsOut = 15f; // degrees the arms hang out from straight down while a top goes in under a cape

    // Every garment vertex outside the piece worn over it goes just inside it, straight in to the nearest limb, shoulder line or
    // spine (toAxis: to the body's upright axis); a lined or pleated garment's own normals look every way. Both as shaped for this
    // body, with the arms down (a cape is cut for that).
    void PressUnder(SkinnedMeshRenderer garment, SkinnedMeshRenderer over, bool toAxis = false, float gap = PressGap, bool baseSubmeshOnly = false)
    {
        var hips = body.Bone("Hips");
        if (garment.sharedMesh == null || over.sharedMesh == null || hips == null) return;
        var arms = new List<(Transform bone, Quaternion rest)>();
        foreach (var side in Sides)
        {
            Transform upper = body.Bone(side + "UpperArm"), lower = body.Bone(side + "LowerArm");
            if (upper == null || lower == null) continue;
            arms.Add((upper, upper.localRotation));
            var along = lower.position - upper.position;
            var outward = Vector3.Project(upper.position - hips.position, body.transform.right).normalized;
            float a = PressArmsOut * Mathf.Deg2Rad;
            upper.rotation = Quaternion.FromToRotation(along, outward * Mathf.Sin(a) - body.transform.up * Mathf.Cos(a)) * upper.rotation;
        }
        var overBaked = new Mesh();
        over.BakeMesh(overBaked, true);
        if (baseSubmeshOnly && overBaked.subMeshCount > 1)
        {
            overBaked.SetTriangles(overBaked.GetTriangles(0), 0);
            overBaked.subMeshCount = 1;
        }
        var baked = new Mesh();
        garment.BakeMesh(baked, true);
        var bones = garment.bones;
        var bind = garment.sharedMesh.bindposes;
        var skin = new Matrix4x4[bones.Length];
        for (int i = 0; i < skin.Length; i++) skin[i] = bones[i] != null ? bones[i].localToWorldMatrix * bind[i] : Matrix4x4.identity;
        var limbs = new List<(Vector3 from, Vector3 to)>();
        void Limb(string from, string to)
        {
            Transform a = body.Bone(from), b = body.Bone(to);
            if (a != null && b != null) limbs.Add((a.position, b.position));
        }
        foreach (var side in Sides)
        {
            Limb(side + "UpperArm", side + "LowerArm");
            Limb(side + "LowerArm", side + "Hand");
        }
        Limb("LeftUpperArm", "RightUpperArm");
        Limb("Hips", "UpperChest");
        Vector3 Outward(Vector3 p)
        {
            var best = Vector3.zero;
            float nearest = float.PositiveInfinity;
            foreach (var (from, to) in limbs)
            {
                var along = to - from;
                var off = p - (from + along * Mathf.Clamp01(Vector3.Dot(p - from, along) / along.sqrMagnitude));
                if (off.sqrMagnitude < nearest) { nearest = off.sqrMagnitude; best = off; }
            }
            return best.normalized;
        }
        foreach (var (bone, rest) in arms) bone.localRotation = rest;

        var col = Shell(0, overBaked, over.transform.position, over.transform.rotation);
        Physics.SyncTransforms();
        var v = baked.vertices;
        var verts = garment.sharedMesh.vertices;
        var weights = garment.sharedMesh.boneWeights;
        var moved = new Dictionary<Vector3Int, Vector3>();
        var box = col.bounds;
        box.Expand(PressReach * 2f);
        float reach = toAxis ? PressReach * 2f : PressReach;
        for (int i = 0; i < v.Length; i++)
        {
            var p = garment.transform.position + garment.transform.rotation * v[i];
            if (!box.Contains(p)) continue;
            var outward = toAxis ? Vector3.ProjectOnPlane(p - hips.position, body.transform.up).normalized : Outward(p);
            // One-sided: only the piece's outer face stops a ray going inwards.
            if (!col.Raycast(new Ray(p + outward * PressPast, -outward), out var hit, reach + PressPast)) continue;
            float into = hit.distance - PressPast + gap;
            if (into <= 0f) continue;
            var w = weights[i];
            var m = Matrix4x4.zero;
            for (int c = 0; c < 16; c++)
                m[c] = skin[w.boneIndex0][c] * w.weight0 + skin[w.boneIndex1][c] * w.weight1 + skin[w.boneIndex2][c] * w.weight2 + skin[w.boneIndex3][c] * w.weight3;
            moved[QuantizePosition(verts[i])] = m.inverse.MultiplyVector(-outward * into);
        }
        FreeShell(col); // and overBaked with it
        DestroyNow(baked);
        if (moved.Count == 0) return;
        Mesh Pressed(Mesh from)
        {
            var mesh = Instantiate(from);
            mesh.name = from.name;
            var w = mesh.vertices;
            for (int i = 0; i < w.Length; i++)
                if (moved.TryGetValue(QuantizePosition(w[i]), out var by)) w[i] += by;
            mesh.vertices = w;
            tuckedGarments.Add(mesh);
            return mesh;
        }
        var near = Pressed(garment.sharedMesh);
        for (int i = 0; i < farMeshes.Count; i++)
            if (farMeshes[i].smr == garment) farMeshes[i] = (garment, near, farMeshes[i].far);
        garment.sharedMesh = near;
    }

    const float BackThighShare = 0.35f; // of the thighs' weights a hanging piece keeps behind the body
    const float BackFrom = 0.02f;       // m behind the hips' middle, rest frame
    static readonly HashSet<Mesh> hungFromHips = new HashSet<Mesh>();

    // Behind, a tail hangs from the hips and the legs push it: following both thighs at a run twisted it into a bunch, and its
    // layers through each other. Once per hanging mesh (shared by every one worn).
    void HangBackFromHips(SkinnedMeshRenderer smr)
    {
        var mesh = smr.sharedMesh;
        int hips = Array.FindIndex(smr.bones, b => b != null && b.name == "Hips");
        if (hips < 0 || hungFromHips.Contains(mesh) || !TryBlenderFrame(out var toBlender, out _, out _) || !ToBodyMesh(smr, out var toBody)) return;
        hungFromHips.Add(mesh);
        var m = toBlender * toBody;
        var v = mesh.vertices;
        var weights = mesh.boneWeights;
        bool Thigh(int b) => smr.bones[b] != null && smr.bones[b].name.EndsWith("UpperLeg", StringComparison.Ordinal);
        var slotB = new int[5];
        var slotW = new float[5];
        for (int i = 0; i < v.Length; i++)
        {
            float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BackFrom, BackFrom + 0.06f, m.MultiplyPoint3x4(v[i]).y));
            if (back <= 0f) continue;
            float keep = Mathf.Lerp(1f, BackThighShare, back), freed = 0f;
            int count = 0;
            void Add(int bone, float w)
            {
                if (w <= 0f) return;
                if (Thigh(bone)) { freed += w * (1f - keep); w *= keep; }
                for (int k = 0; k < count; k++)
                    if (slotB[k] == bone) { slotW[k] += w; return; }
                slotB[count] = bone;
                slotW[count] = w;
                count++;
            }
            Add(weights[i].boneIndex0, weights[i].weight0);
            Add(weights[i].boneIndex1, weights[i].weight1);
            Add(weights[i].boneIndex2, weights[i].weight2);
            Add(weights[i].boneIndex3, weights[i].weight3);
            if (freed > 0f)
            {
                bool merged = false;
                for (int k = 0; k < count; k++)
                    if (slotB[k] == hips) { slotW[k] += freed; merged = true; break; }
                if (!merged) { slotB[count] = hips; slotW[count] = freed; count++; }
            }
            for (int a = 0; a < count - 1; a++)
                for (int b = a + 1; b < count; b++)
                    if (slotW[b] > slotW[a])
                    {
                        (slotB[a], slotB[b]) = (slotB[b], slotB[a]);
                        (slotW[a], slotW[b]) = (slotW[b], slotW[a]);
                    }
            int take = Mathf.Min(4, count);
            float sum = 0f;
            for (int k = 0; k < take; k++) sum += slotW[k];
            (int b, float w) At(int k) => k < take && sum > 0f ? (slotB[k], slotW[k] / sum) : (0, 0f);
            weights[i] = new BoneWeight
            {
                boneIndex0 = At(0).b, weight0 = At(0).w, boneIndex1 = At(1).b, weight1 = At(1).w,
                boneIndex2 = At(2).b, weight2 = At(2).w, boneIndex3 = At(3).b, weight3 = At(3).w,
            };
        }
        mesh.boneWeights = weights;
    }

    // ---------- The skin under it ----------

    // What each piece covers all round, in the rest frame (z low, z high, from the middle out to here; m): that skin is not drawn.
    static readonly Vector4 CoverWaist = new Vector4(1.005f, 1.27f, 0f, 0.20f), CoverChest = new Vector4(1.27f, 1.36f, 0f, 0.115f);
    static readonly Vector4 CoverLegs = new Vector4(0.72f, 1.012f, 0f, 0.30f);
    static readonly Vector4 CoverBoots = new Vector4(0.12f, 0.63f, 0f, 0.30f);
    static readonly int[] CoverIds = { Shader.PropertyToID("_Cover0"), Shader.PropertyToID("_Cover1"), Shader.PropertyToID("_Cover2"), Shader.PropertyToID("_Cover3") };
    bool skinCovered;

    // The civil clothes: the doublet closes the torso and the arms to the wrist; the open necks leave the chest's middle; the
    // trousers down to their hem. Hers in the rest frame of the covers above; his in humano_m's own heights, lowered by ManHeadLift.
    static readonly Vector4 CoverDoublet = new Vector4(1.005f, 1.385f, 0f, 0.50f), CoverShirtWaist = new Vector4(1.005f, 1.22f, 0f, 0.20f),
        CoverShirtArms = new Vector4(1.22f, 1.41f, 0.10f, 0.48f), CoverCivilTrousers = new Vector4(0.10f, 1.03f, 0f, 0.30f);
    static readonly Vector4 CoverDoubletMan = new Vector4(1.06f, 1.49f, 0f, 0.56f), CoverShirtWaistMan = new Vector4(1.06f, 1.32f, 0f, 0.21f),
        CoverShirtArmsMan = new Vector4(1.31f, 1.51f, 0.13f, 0.54f), CoverCivilTrousersMan = new Vector4(0.11f, 1.06f, 0f, 0.32f);
    const float ManHeadLift = 0.1113f; // his Head joint over hers at rest: the covers' frame hangs from that joint

    void CoverSkin(string[] civil, string workTop)
    {
        var covers = new List<Vector4>();
        foreach (var piece in civil)
            if (IsCraneMan(piece) || IsLeatherMan(piece) || IsMailMan(piece) || IsArcherManUncommon(piece) || IsArcherWomanMontaraz(piece) || (IsArcherRare(piece) && piece.EndsWith(MaleSuffix, StringComparison.Ordinal))) continue; // shortcut: no CoverSkin covers for these sets; add if skin shows through
            else if (GarmentStyles.IsBasicTop(piece) || piece == workTop || piece == GarmentStyles.CivilTrousers)
            {
                void Cover(Vector4 hers, Vector4 his) => covers.Add(body.Female ? hers : his - new Vector4(ManHeadLift, ManHeadLift, 0f, 0f));
                if (piece == GarmentStyles.CivilTrousers) Cover(CoverCivilTrousers, CoverCivilTrousersMan);
                else if (piece == GarmentStyles.Doublet) Cover(CoverDoublet, CoverDoubletMan);
                else { Cover(CoverShirtWaist, CoverShirtWaistMan); Cover(CoverShirtArms, CoverShirtArmsMan); }
            }
            else if (IsCraneTop(piece)) covers.AddRange(new[] { CoverJacket, CoverJacketSides });
            else if (IsCraneLegs(piece) && !IsCraneRare(piece)) covers.Add(CoverTrousers);
            else if (IsLeatherCommon(piece)) continue; // the Common set's cuts bare skin on purpose (crop tops, shorts): nothing hidden
            else if (IsLeatherTop(piece)) covers.AddRange(new[] { CoverWaist, CoverChest });
            else if (IsLeatherLegs(piece)) covers.Add(CoverLegs);
            else if (piece.StartsWith(LeatherBoots, StringComparison.Ordinal)) covers.Add(CoverBoots);
            else if (IsWarriorTop(piece)) covers.Add(CoverWarriorTorso);
            else if (IsWarriorLegs(piece)) covers.Add(CoverWarriorLegs);
            else if (IsWarriorBoots(piece)) covers.Add(CoverWarriorBoots);
            else if (IsMageTop(piece)) covers.AddRange(MageChestCovers(piece));
            else if (IsDress(piece)) covers.AddRange(new[] { CoverDressWaist, CoverMageSkirtSlit });
            else if (IsMageBoots(piece)) covers.Add(CoverMageBoots);
            else if (IsHealer(piece)) { } // the man Healer's sets: no covers yet (HeavyArmour.Healer.cs)
            else if (IsArchmage(piece)) covers.AddRange(ArchmageCovers);
            else if (IsWitchTop(piece)) covers.AddRange(WitchChestCovers(piece));
            else if (IsWitchLegs(piece)) covers.Add(CoverWitchLegs);
            else if (IsWitchGloves(piece)) covers.Add(CoverWitchGloves);
            else if (IsWitchBoots(piece)) covers.Add(CoverWitchBoots);
            else if (IsArcherRareTop(piece)) covers.AddRange(ArcherRareChestCovers(piece));
            else if (IsArcherRareLegs(piece)) covers.Add(CoverArcherRareLegs);
            else if (IsArcherRareBracers(piece)) covers.Add(CoverArcherRareBracers);
            else if (IsArcherRareBoots(piece)) covers.Add(CoverArcherRareBoots);
            else if (IsArcherUncommonTop(piece)) covers.AddRange(ArcherUncommonChestCovers(piece));
            else if (IsArcherUncommonLegs(piece)) covers.Add(CoverArcherUncommonLegs);
            else if (IsArcherUncommonBracers(piece)) covers.Add(CoverArcherUncommonBracers);
            else if (IsArcherUncommonBoots(piece)) covers.Add(CoverArcherUncommonBoots);
            else if (IsArcherTop(piece)) covers.AddRange(ArcherChestCovers(piece));
            else if (IsArcherLegs(piece)) covers.Add(CoverArcherLegs);
            else if (IsArcherBracers(piece)) covers.Add(CoverArcherBracers);
            else if (IsArcherBoots(piece)) covers.Add(CoverArcherBoots);
            else covers.AddRange(CoverOf(piece));
        MergeCovers(covers);
        if (covers.Count == 0 || !TryBlenderFrame(out _, out var up, out var side)) return;
        var block = new MaterialPropertyBlock();
        block.SetVector(HoodUpId, up);
        block.SetVector(HoodSideId, side);
        for (int i = 0; i < covers.Count && i < CoverIds.Length; i++) block.SetVector(CoverIds[i], covers[i]);
        var mats = body.SkinRenderer.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
            if (mats[i] != null && mats[i].name.Contains("Body")) body.SkinRenderer.SetPropertyBlock(block, i);
        skinCovered = true;
    }

    // ---------- The hood ----------

    // The rest frame of herramientas/blender's humano_f (x to her left, y back, z up, metres): every number below is
    // capucha_ligera.py's. Its Head joint:
    static readonly Vector3 BlenderHead = new Vector3(0f, 0.0379f, 1.4767f);
    static readonly Vector3 HoodSkull = new Vector3(0f, 0.033f, 1.575f);
    const float HoodMargin = 0.009f;      // m the hair keeps inside the hood...
    const float HoodNapeMargin = 0.045f;  // ...and by the nape, where the hood follows the chest and the hair the head: it came out at a run
    const float HoodNapeFrom = 1.60f, HoodNapeTo = 1.48f; // heights over which one goes to the other
    const float HoodStrandSide = 2.35f;   // rad from the front: a strand whose part under the chin hangs before this goes out in front
    const float HoodStrandLow = 1.440f;   // m: under the chin, where a strand's side is told
    const float HoodEnterTop = 1.520f, HoodEnterLow = 1.462f; // a front strand goes in through the opening and out before the cape
    const float HoodFold = 1.405f;        // the back hair under this stays gathered inside
    const float HoodFront = 0.012f;       // m before the cape, the chest...
    const float HoodRimGap = 0.012f;
    const int HoodSmooth = 6, HoodPulls = 12;
    const float HoodRay = 0.6f;
    const float HoodFrontReach = 0.8f;
    // The opening's edge from the neckline to the temple: half width, depth, height (NET of capucha_ligera.py).
    static readonly Vector3[] HoodRim =
    {
        new Vector3(0.0456f, -0.0542f, 1.3775f), new Vector3(0.0629f, -0.0557f, 1.4059f), new Vector3(0.0863f, -0.0605f, 1.4391f),
        new Vector3(0.1060f, -0.0621f, 1.4769f), new Vector3(0.1195f, -0.0596f, 1.5156f), new Vector3(0.1244f, -0.0652f, 1.5495f),
        new Vector3(0.1202f, -0.0822f, 1.5787f), new Vector3(0.1087f, -0.1012f, 1.6011f),
    };
    static readonly string[] HoodNotCloth = { "ribete", "forro", "metal", "gema" }; // what is not its outer cloth

    // Shade: heights (m, rest frame) where it starts and is whole, how much it bows down at the sides (per m^2), and how dark it is.
    static readonly Vector3 HoodShade = new Vector3(1.498f, 1.540f, 3.5f);
    const float HoodShadeSkin = 0.52f, HoodShadeEyeWhite = 0.34f, HoodShadeIris = 0.16f; // the eyes glow more than the skin round them
    static readonly int HoodUpId = Shader.PropertyToID("_HoodUp"), HoodSideId = Shader.PropertyToID("_HoodSide"), HoodShadeId = Shader.PropertyToID("_HoodShade");

    SkinnedMeshRenderer hoodedHair;
    Mesh untuckedHair; // the hair's own mesh, given back when the hood goes
    bool faceShaded;

    public float HoodTuckMs { get; private set; } // what the last hood took to put on (hair and shade)

    void WearHood(SkinnedMeshRenderer hood, SkinnedMeshRenderer top)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        if (TryBlenderFrame(out var toBlender, out var up, out var side))
        {
            TuckHairInHood(hood, top, toBlender);
            ShadeFace(up, side);
        }
        else Debug.LogWarning("HeavyArmour: no bind frame on the body to put the hood's hair and shade.");
        HoodTuckMs = (float)clock.Elapsed.TotalMilliseconds;
    }

    // The body's bind-pose mesh space to the rest frame of the numbers above; up and side as planes over that mesh space.
    bool TryBlenderFrame(out Matrix4x4 toBlender, out Vector4 up, out Vector4 side)
    {
        toBlender = Matrix4x4.identity;
        up = side = Vector4.zero;
        var skin = body.SkinRenderer;
        if (skin == null || skin.sharedMesh == null || !TryBind(skin, "Head", out var skinToHead)
            || !body.TryBindAxes(out var upDir, out var forward)) return false;
        Vector3 head = skinToHead.inverse.MultiplyPoint3x4(Vector3.zero);
        Vector3 left = Vector3.Cross(upDir, forward).normalized; // only its size matters: every rule is the same on both sides
        Vector4 Plane(Vector3 d, float at) => new Vector4(d.x, d.y, d.z, at - Vector3.Dot(d, head));
        side = Plane(left, BlenderHead.x);
        up = Plane(upDir, BlenderHead.z);
        toBlender.SetRow(0, side);
        toBlender.SetRow(1, Plane(-forward, BlenderHead.y));
        toBlender.SetRow(2, up);
        toBlender.SetRow(3, new Vector4(0f, 0f, 0f, 1f));
        return true;
    }

    // A worn mesh's space to the body's, both at their bind pose, by any bone they share.
    bool ToBodyMesh(SkinnedMeshRenderer smr, out Matrix4x4 m)
    {
        foreach (var bone in smr.bones)
            if (bone != null && TryBind(smr, bone.name, out var own) && TryBind(body.SkinRenderer, bone.name, out var skin))
            {
                m = skin.inverse * own;
                return true;
            }
        m = Matrix4x4.identity;
        return false;
    }

    // The mesh as the body's shape makes it, unposed.
    static Vector3[] ShapedVertices(SkinnedMeshRenderer smr)
    {
        var mesh = smr.sharedMesh;
        var v = mesh.vertices;
        var d = new Vector3[v.Length];
        for (int k = 0; k < mesh.blendShapeCount; k++)
        {
            float w = smr.GetBlendShapeWeight(k) / BlendShapeFull;
            if (Mathf.Abs(w) < 1e-4f) continue;
            mesh.GetBlendShapeFrameVertices(k, mesh.GetBlendShapeFrameCount(k) - 1, d, null, null);
            for (int i = 0; i < v.Length; i++) v[i] += d[i] * w;
        }
        return v;
    }

    static MeshCollider RestCollider(int slot, List<Vector3> verts, List<int> tris)
    {
        var mesh = new Mesh { name = "RestShell", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        return Shell(slot, mesh, Vector3.zero, Quaternion.identity);
    }

    // The hair's locks: its vertices welded by shared place (the mesh splits them at seams), their edges and which lock each is of.
    sealed class Strands
    {
        public readonly int[] Of; // mesh vertex -> welded one
        public readonly List<Vector3> Rest = new List<Vector3>();
        public readonly HashSet<(int a, int b)> Edges = new HashSet<(int a, int b)>();
        readonly int[] lab;

        public Strands(Mesh mesh, Matrix4x4 toRest)
        {
            var src = mesh.vertices;
            Of = new int[src.Length];
            var weld = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < src.Length; i++)
            {
                var key = QuantizePosition(src[i]);
                if (!weld.TryGetValue(key, out Of[i]))
                {
                    weld[key] = Of[i] = Rest.Count;
                    Rest.Add(toRest.MultiplyPoint3x4(src[i]));
                }
            }
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = Of[tris[t + e]], b = Of[tris[t + (e + 1) % 3]];
                    if (a != b) Edges.Add(a < b ? (a, b) : (b, a));
                }
            lab = new int[Rest.Count];
            for (int i = 0; i < lab.Length; i++) lab[i] = i;
            foreach (var (a, b) in Edges) lab[Strand(a)] = Strand(b);
        }

        public int Strand(int x)
        {
            while (lab[x] != x) x = lab[x] = lab[lab[x]];
            return x;
        }

        // The welded vertices of each lock.
        public List<List<int>> Locks()
        {
            var of = new Dictionary<int, List<int>>();
            for (int i = 0; i < Rest.Count; i++)
            {
                if (!of.TryGetValue(Strand(i), out var l)) of[Strand(i)] = l = new List<int>();
                l.Add(i);
            }
            return new List<List<int>>(of.Values);
        }

        // The same by the mesh's own triangles: locks that only touch (a bun's, at its root) apart.
        public List<List<int>> Pieces(Mesh mesh)
        {
            var part = new int[Of.Length];
            for (int i = 0; i < part.Length; i++) part[i] = i;
            int Find(int x)
            {
                while (part[x] != x) x = part[x] = part[part[x]];
                return x;
            }
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                part[Find(tris[t + 1])] = Find(tris[t]);
                part[Find(tris[t + 2])] = Find(tris[t]);
            }
            var of = new Dictionary<int, HashSet<int>>();
            for (int i = 0; i < part.Length; i++)
            {
                if (!of.TryGetValue(Find(i), out var l)) of[Find(i)] = l = new HashSet<int>();
                l.Add(Of[i]);
            }
            return of.Values.Select(l => l.ToList()).ToList();
        }

        // Evens a push along the locks.
        public void Even(Vector3[] d, bool[] moved, int rounds)
        {
            int n = Rest.Count;
            var sum = new Vector3[n];
            var cnt = new int[n];
            foreach (var (a, b) in Edges) { cnt[a]++; cnt[b]++; }
            for (int r = 0; r < rounds; r++)
            {
                Array.Clear(sum, 0, n);
                foreach (var (a, b) in Edges) { sum[a] += d[b]; sum[b] += d[a]; }
                for (int i = 0; i < n; i++)
                    if (moved[i] && cnt[i] > 0) d[i] += 0.5f * (sum[i] / cnt[i] - d[i]);
            }
        }
    }

    // The rule: back hair stays inside the hood, and goes back in wherever it would come out through the cloth (the fringe, whose
    // rays leave by the opening, is not touched); strands hanging at the side or in front go in to the opening's width and on down
    // before the cape and the chest. On the bind pose, once, when the hood goes on.
    // shortcut: a later SetHair or bust bar shows the hair untucked (equip again), as TuckHair.
    void TuckHairInHood(SkinnedMeshRenderer hood, SkinnedMeshRenderer top, Matrix4x4 toBlender)
    {
        var hair = body.HairRenderer;
        if (hair == null || hair.sharedMesh == null || !ToBodyMesh(hair, out var hairToBody) || !ToBodyMesh(hood, out var hoodToBody)) return;
        bool backfaces = Physics.queriesHitBackfaces;
        Physics.queriesHitBackfaces = true; // the mirrored frame turns the triangles round, and rays come from inside and outside
        MeshCollider shell = null, front = null;
        try
        {
            var hv = new List<Vector3>();
            var m = toBlender * hoodToBody;
            foreach (var p in ShapedVertices(hood)) hv.Add(m.MultiplyPoint3x4(p));
            var cloth = new List<int>();
            var mats = hood.sharedMaterials;
            for (int sub = 0; sub < hood.sharedMesh.subMeshCount && sub < mats.Length; sub++)
                if (mats[sub] != null && !Array.Exists(HoodNotCloth, k => mats[sub].name.Contains(k))) cloth.AddRange(hood.sharedMesh.GetTriangles(sub));
            shell = RestCollider(0, hv, cloth);

            // What the front strands lie on: the hood's cape, the top, the body, only round the chest's front.
            var fv = new List<Vector3>();
            var near = new List<int>();
            foreach (var smr in new[] { hood, top, body.SkinRenderer })
            {
                if (smr == null || !ToBodyMesh(smr, out var toBody)) continue;
                var k = toBlender * toBody;
                int start = fv.Count;
                foreach (var p in ShapedVertices(smr)) fv.Add(k.MultiplyPoint3x4(p));
                var all = smr.sharedMesh.triangles;
                for (int t = 0; t < all.Length; t += 3)
                {
                    var c = fv[start + all[t]];
                    if (Mathf.Abs(c.x) > 0.20f || c.z < 0.80f || c.z > 1.56f || c.y > 0.02f) continue;
                    for (int e = 0; e < 3; e++) near.Add(start + all[t + e]);
                }
            }
            front = RestCollider(1, fv, near);
            Physics.SyncTransforms();

            var mesh = Instantiate(hair.sharedMesh);
            mesh.name = hair.sharedMesh.name + " (tucked)";
            var src = hair.sharedMesh.vertices;
            var toRest = toBlender * hairToBody;
            var strands = new Strands(hair.sharedMesh, toRest);
            var rest = strands.Rest;
            var of = strands.Of;
            var edges = strands.Edges;
            var lowSum = new Dictionary<int, (Vector3 sum, int n)>();
            for (int i = 0; i < rest.Count; i++)
                if (rest[i].z < HoodStrandLow)
                {
                    lowSum.TryGetValue(strands.Strand(i), out var s);
                    lowSum[strands.Strand(i)] = (s.sum + rest[i], s.n + 1);
                }
            var frontal = new bool[rest.Count];
            for (int i = 0; i < rest.Count; i++)
                frontal[i] = lowSum.TryGetValue(strands.Strand(i), out var s) && IsFrontal(s.sum / s.n);

            Vector3 Rule(Vector3 p, bool f)
            {
                if (f)
                {
                    p = FrontStrand(p, front);
                    if (p.z < HoodEnterLow) return p;
                }
                else if (p.z < HoodFold)
                {
                    float k = Mathf.Min((HoodFold - p.z) / 0.4f, 1f);
                    p = new Vector3(Mathf.Clamp(p.x, -0.05f, 0.05f) * (1f - 0.6f * k), Mathf.Clamp(p.y, 0.055f, 0.10f), HoodFold + 0.012f + 0.02f * k);
                }
                return InsideHood(p, shell);
            }

            int n = rest.Count;
            var d = new Vector3[n];
            var mv = new bool[n];
            for (int i = 0; i < n; i++)
            {
                d[i] = Rule(rest[i], frontal[i]) - rest[i];
                mv[i] = d[i].sqrMagnitude > 1e-10f;
            }
            strands.Even(d, mv, HoodSmooth); // the push along the strands, then the rule again
            var q = new Vector3[n];
            for (int i = 0; i < n; i++) q[i] = Rule(rest[i] + d[i], frontal[i]);
            var check = new List<(int a, int b)>(edges);
            for (int r = 0; r < HoodPulls && check.Count > 0; r++) // what still crosses the cloth (long cards over the rim): pulled in
            {
                var bad = new HashSet<int>();
                foreach (var (a, b) in check)
                    if (Crosses(shell, q[a], q[b])) { bad.Add(a); bad.Add(b); }
                foreach (int i in bad)
                {
                    q[i].x *= 0.94f;
                    q[i].y += frontal[i] && q[i].z < HoodEnterTop ? -0.004f : 0.06f * (HoodSkull.y - q[i].y);
                }
                check = check.FindAll(e => bad.Contains(e.a) || bad.Contains(e.b));
            }

            var back = toRest.inverse;
            var verts = new Vector3[src.Length];
            var bind = new Vector3[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                verts[i] = back.MultiplyPoint3x4(q[of[i]]);
                bind[i] = hairToBody.MultiplyPoint3x4(verts[i]);
            }
            mesh.vertices = verts;
            mesh.SetUVs(4, bind); // where AnimeToon reads the bind position: the hood's shade
            mesh.RecalculateBounds();

            var spring = hair.GetComponent<HairSpring>();
            if (spring != null)
            {
                // The tucked shape is the modelled rest's: no drape of its own, and no swing (at a run the locks trailed back out
                // through the hood). Nor the creator's lengths: what is gathered at the nape would slide out with its joints.
                spring.SetZoneScales(1f, 1f, 1f, 1f);
                spring.SetBustColliders(Array.Empty<(Transform, Vector3, float)>());
                spring.SetExtraColliders(Array.Empty<(Transform, Vector3, float)>());
                spring.Unsettle();
                spring.PinJoints(p => true);
            }
            hoodedHair = hair;
            untuckedHair = hair.sharedMesh;
            hair.sharedMesh = tuckedHair = mesh;
        }
        finally
        {
            Physics.queriesHitBackfaces = backfaces;
            if (shell != null) FreeShell(shell);
            if (front != null) FreeShell(front);
        }
    }

    static bool IsFrontal(Vector3 c) => Mathf.Atan2(Mathf.Abs(c.x), -(c.y - HoodSkull.y)) < HoodStrandSide;

    static bool Crosses(Collider shell, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float len = d.magnitude;
        return len > 1e-5f && shell.Raycast(new Ray(a, d / len), out _, len);
    }

    // A point whose ray from the head's axis (the skull's centre, under it the axis at the point's height) meets the hood goes in.
    static Vector3 InsideHood(Vector3 p, Collider shell)
    {
        var c = new Vector3(0f, HoodSkull.y, Mathf.Min(p.z, HoodSkull.z));
        Vector3 d = p - c;
        float len = d.magnitude;
        float margin = p.y > HoodSkull.y ? Mathf.Lerp(HoodMargin, HoodNapeMargin, Mathf.InverseLerp(HoodNapeFrom, HoodNapeTo, p.z)) : HoodMargin;
        if (len < 1e-6f || !shell.Raycast(new Ray(c, d / len), out var hit, HoodRay) || len <= hit.distance - margin) return p;
        return c + d / len * Mathf.Max(hit.distance - margin, 0.02f);
    }

    static Vector3 FrontStrand(Vector3 p, Collider front)
    {
        float w = Ramp(HoodEnterTop, HoodEnterLow, p.z);
        if (w <= 0f) return p;
        float sx = p.x >= 0f ? 1f : -1f;
        var rim = RimAt(Mathf.Max(p.z, HoodEnterLow));
        p.x += w * (sx * Mathf.Min(Mathf.Abs(p.x), rim.x - HoodRimGap) - p.x);
        float lim = front.Raycast(new Ray(new Vector3(p.x, -HoodFrontReach, p.z), Vector3.up), out var hit, 1.5f * HoodFrontReach) ? hit.point.y : 9f;
        if (p.z > HoodRim[0].z) lim = Mathf.Min(lim, RimAt(p.z).y);
        else lim = Mathf.Min(lim, HoodRim[0].y + (lim - HoodRim[0].y) * Ramp(HoodRim[0].z, HoodRim[0].z - 0.09f, p.z));
        p.y += w * (Mathf.Min(p.y, lim - HoodFront) - p.y);
        return p;
    }

    static float Ramp(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    static Vector3 RimAt(float z)
    {
        int k = 0;
        while (k < HoodRim.Length - 2 && z > HoodRim[k + 1].z) k++;
        return Vector3.Lerp(HoodRim[k], HoodRim[k + 1], Mathf.InverseLerp(HoodRim[k].z, HoodRim[k + 1].z, z));
    }

    // Forehead and eyes darkened under the visor. Property blocks: the eye whites and highlights are materials every body shares.
    void ShadeFace(Vector4 up, Vector4 side)
    {
        var block = new MaterialPropertyBlock();
        void Shade(SkinnedMeshRenderer smr, int index, float k)
        {
            block.SetVector(HoodUpId, up);
            block.SetVector(HoodSideId, side);
            block.SetVector(HoodShadeId, new Vector4(HoodShade.x, HoodShade.y, HoodShade.z, k));
            smr.SetPropertyBlock(block, index);
        }
        var skin = body.SkinRenderer;
        var mats = skin.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            string name = mats[i] != null ? mats[i].name : "";
            if (name.Contains("Body")) continue;
            bool iris = name.Contains("EyeIris") || name.Contains("EyeHighlight") || name.Contains("EyeExtra");
            Shade(skin, i, iris ? HoodShadeIris : name.Contains("EyeWhite") ? HoodShadeEyeWhite : HoodShadeSkin);
        }
        if (hoodedHair != null)
            for (int i = 0; i < hoodedHair.sharedMaterials.Length; i++) Shade(hoodedHair, i, HoodShadeSkin);
        faceShaded = true;
    }

    // The hair's own mesh, the unshaded face and the whole skin back (the pieces come off).
    void DropHood()
    {
        if (hoodedHair != null)
        {
            if (hoodedHair.sharedMesh == tuckedHair && untuckedHair != null) hoodedHair.sharedMesh = untuckedHair;
            var spring = hoodedHair.GetComponent<HairSpring>();
            if (spring != null)
            {
                spring.PinJoints(_ => false);
                spring.SetExtraColliders(Array.Empty<(Transform, Vector3, float)>());
            }
        }
        else if (body != null && body.HairRenderer != null)
        {
            var spring = body.HairRenderer.GetComponent<HairSpring>();
            if (spring != null)
            {
                spring.PinJoints(_ => false);
                spring.SetExtraColliders(Array.Empty<(Transform, Vector3, float)>());
            }
        }
        if ((faceShaded || skinCovered) && body != null)
            foreach (var smr in new[] { body.SkinRenderer, hoodedHair ?? body.HairRenderer })
                for (int i = 0; smr != null && i < smr.sharedMaterials.Length; i++) smr.SetPropertyBlock(null, i);
        faceShaded = skinCovered = false;
        hoodedHair = null;
        untuckedHair = null;
    }
}
