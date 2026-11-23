using System;
using System.Collections.Generic;
using UnityEngine;

// Equips the modular heavy plate armour FBX kit onto a male VRoid HumanBody, binding all pieces to its skeleton,
// syncing body creator blend shapes, tinting the hanging cloth from the 7-colour palette, and running Unity Cloth.
public sealed class HeavyArmour : MonoBehaviour
{
    const string ResourcePrefix = "Armaduras/";
    const string MaleSuffix = "_m";
    const string DecorBordePrefix = "decor_borde";
    const string DecorPrefix = "decor";

    const int IgnoreRaycastLayer = 2; // Unity's built-in Ignore Raycast layer so CharacterController and raycasts skip cloth colliders
    const float ClothMaxDistance = 0.15f; // maximum swing distance in metres for completely free (R = 1) cloth vertices
    const float PositionWeldGrid = 10000f; // 0.1 mm spatial hash grid (1 / 0.0001 m) to map welded Cloth vertices back to mesh vertices
    const float StretchingStiffness = 0.9f; // high in-plane resistance so linen sash and skirt panels hold their length
    const float BendingStiffness = 0.5f; // moderate fold resistance for heavy woven linen panels
    const float ClothDamping = 0.25f; // settles swinging tails and skirt panels quickly after a step
    const float ClothFriction = 0.5f; // collider surface friction against the thighs and faulds
    const float WorldVelocityScale = 0.25f; // fraction of character translation velocity imparted to the hanging cloth
    const float WorldAccelerationScale = 0.4f; // fraction of character acceleration imparted to the hanging cloth
    const float WindAccelX = 0.15f; // steady world-space breeze X component (m/s^2)
    const float WindAccelY = 0f; // steady world-space breeze Y component (m/s^2)
    const float WindAccelZ = -0.10f; // steady world-space breeze Z component (m/s^2)
    const float WindGustX = 0.35f; // random turbulent gust X amplitude (m/s^2)
    const float WindGustY = 0.05f; // random turbulent gust Y amplitude (m/s^2)
    const float WindGustZ = 0.35f; // random turbulent gust Z amplitude (m/s^2)

    const float ThighColliderRadius = 0.11f; // thigh capsule radius (m), UpperLeg to LowerLeg: covers the cuisse plates, not just the leg (0.075 let the skirt through them when seated)
    const float FaldarTopRadius = 0.16f; // top sphere radius of the tapered faldar cone on Hips (m)
    const float FaldarTopOffsetY = 0.04f; // vertical offset above Hips for FaldarTop sphere collider (m)
    const float FaldarBottomRadius = 0.19f; // bottom sphere radius of the tapered faldar cone on Hips (m)
    const float FaldarBottomOffsetY = -0.10f; // vertical offset below Hips for FaldarBottom sphere collider (m)

    static readonly Vector3 WindAcceleration = new Vector3(WindAccelX, WindAccelY, WindAccelZ); // steady world-space wind acceleration
    static readonly Vector3 WindGust = new Vector3(WindGustX, WindGustY, WindGustZ); // random world-space wind gust acceleration

    static readonly string[] PieceNames =
    {
        "peto_placas", "camisa", "hombreras", "coderas", "brazales",
        "pantalon", "faldar", "rodilleras", "grebas", "faja", "faldon", HelmetPiece,
    };
    const string HelmetPiece = "casco";
    const float SkullCentreAlongNeck = 1f; // the skull centre sits one neck length above the Head joint (within 7 mm of the helmet's design centre)
    const float HairTuckMargin = 0.004f; // squashed hair stays this far inside the helmet shell (m)
    const float HelmetReach = 0.5f; // longest ray from the skull centre to the helmet shell (m), well past any helmet
    // Hair below the rim: same numbers as herramientas/blender/armadura_casco.py (squash_hair, rim_fn), so the sheets show the game.
    const float HairTuckSlope = 0.35f; // below the rim hair may spread out this much (m) per m it hangs below it
    const float HairTuckSoft = 0.012f; // soft clamp width (m): no crease where the hair meets that cone
    const float HairTuckBand = 0.015f; // the clamp starts this far above the rim (m): covers rim steps between samples (a lame's end)
    const int RimBins = 120; // rim sampled every 3 deg of azimuth around the neck axis
    const int RimTopDeg = 80, RimBottomDeg = -85; // scanned from the crown down in 1 deg steps: the first miss is the rim, not a bevor under it
    const int RimBisect = 8; // halvings of the last 1 deg step
    // Hair resting on the plates: spheres laid just inside the outer surface of these pieces, for HairSpring to collide with.
    static readonly string[] HairPlatePieces = { HairSettlePiece, "hombreras" };
    const string HairSettlePiece = "peto_placas"; // the hair settles on the torso alone (see LayHairOnPlates)
    const float HairPlateRadius = 0.05f; // sphere radius (m); centred this far inside the surface
    const float HairPlateGap = 0.015f; // hair joints rest this far off the plate (m); the per-lock hitRadius (up to 3 cm) is not added
    const float HairPlateTop = 0.03f; // first row this far above the Neck joint (m): the gorget's top
    const float HairPlateStep = 0.06f; // rows every 6 cm down the back...
    const int HairPlateRows = 9; // ...to the middle of the back
    const int HairPlateBearings = 12; // around the body, every 30 deg
    const float HairPlateReach = 0.4f; // rays start this far out from the neck axis (m)
    const int HairSettleSteps = 90; // 3 s at 30 Hz: the hair comes to rest on the plates at Equip
    const float HairSettleDt = 1f / 30f;

    // 7 (main, trim) sRGB colour pairs copied from herramientas/blender/armadura_tela.py PALETTE.
    static readonly (Color Main, Color Trim)[] Palette =
    {
        (new Color(0.55f, 0.08f, 0.08f), new Color(0.85f, 0.70f, 0.35f)), // carmesi
        (new Color(0.10f, 0.18f, 0.50f), new Color(0.85f, 0.82f, 0.75f)), // azul real
        (new Color(0.10f, 0.32f, 0.16f), new Color(0.80f, 0.70f, 0.40f)), // verde bosque
        (new Color(0.06f, 0.06f, 0.07f), new Color(0.75f, 0.10f, 0.10f)), // negro
        (new Color(0.85f, 0.82f, 0.74f), new Color(0.55f, 0.10f, 0.10f)), // blanco hueso
        (new Color(0.32f, 0.10f, 0.40f), new Color(0.80f, 0.78f, 0.80f)), // morado
        (new Color(0.70f, 0.50f, 0.12f), new Color(0.20f, 0.12f, 0.06f)), // ocre
    };

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    HumanBody body;
    readonly List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
    readonly List<Cloth> cloths = new List<Cloth>();
    readonly List<Material> ownedMaterials = new List<Material>(); // tinted copies, freed with the armour
    Mesh tuckedHair; // the body's hair mesh squashed under the helmet, freed with the armour

    public IReadOnlyList<SkinnedMeshRenderer> Renderers => renderers;

    // Inventory preview: while set, Equip builds only the kit pieces (names as in PieceNames) it accepts. Always cleared after use.
    public static System.Func<string, bool> PieceFilter;
    public static HeavyArmour Equip(HumanBody body, int seed)
    {
        if (body == null) throw new ArgumentNullException(nameof(body));

        var armour = body.GetComponent<HeavyArmour>();
        if (armour == null) armour = body.gameObject.AddComponent<HeavyArmour>();
        armour.Build(body, seed);
        return armour;
    }

    void Build(HumanBody targetBody, int seed)
    {
        body = targetBody;
        renderers.Clear();
        cloths.Clear();

        var (mainTint, trimTint) = Palette[new System.Random(seed).Next(Palette.Length)];

        var capsules = BuildThighColliders();
        var spheres = BuildFaldarColliderPair();
        SkinnedMeshRenderer helmet = null;
        var plates = new List<(SkinnedMeshRenderer smr, bool settle)>();

        for (int i = 0; i < PieceNames.Length; i++)
        {
            string piece = PieceNames[i];
            if (PieceFilter != null && !PieceFilter(piece)) continue;
            string path = ResourcePrefix + piece + MaleSuffix;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError($"HeavyArmour: prefab not found at Resources/'{path}'.");
                continue;
            }

            var instance = Instantiate(prefab, body.transform);
            instance.name = piece + MaleSuffix;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            bool isClothPiece = piece == "faja" || piece == "faldon";
            var pieceRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int rIdx = 0; rIdx < pieceRenderers.Length; rIdx++)
            {
                var smr = pieceRenderers[rIdx];
                RebindBones(smr, piece);

                // Keep the renderer transform's pose relative to the instance root when reparenting under body.transform.
                var rt = smr.transform;
                Vector3 relPos = instance.transform.InverseTransformPoint(rt.position);
                Quaternion relRot = Quaternion.Inverse(instance.transform.rotation) * rt.rotation;
                Vector3 relScale = rt.localScale;
                rt.SetParent(body.transform, false);
                rt.localPosition = relPos;
                rt.localRotation = relRot;
                rt.localScale = relScale;

                smr.updateWhenOffscreen = true;
                ApplyClothTint(smr, mainTint, trimTint);
                renderers.Add(smr);
                if (piece == HelmetPiece) helmet = smr;
                if (Array.IndexOf(HairPlatePieces, piece) >= 0) plates.Add((smr, piece == HairSettlePiece));

                if (isClothPiece)
                {
                    var cloth = SetupCloth(smr, capsules, spheres);
                    if (cloth != null) cloths.Add(cloth);
                }
            }

            DestroyNow(instance);
        }

        if (helmet != null) TuckHair(helmet);
        LayHairOnPlates(plates);
        SyncShapes();
        ResetCloth();
    }

    // Hair under the helmet, squashed as a real one does: every hair vertex whose ray from the skull centre crosses the
    // helmet is pulled just inside it; locks below its edge or out of the face opening stay. Bind pose, Head bone space.
    // shortcut: done once at Equip; a later HumanBody.SetHair shows the new hair unsquashed (equip again to tuck it).
    void TuckHair(SkinnedMeshRenderer helmet)
    {
        var hair = body.HairRenderer;
        var skin = body.SkinRenderer;
        if (hair == null || hair.sharedMesh == null || skin == null || skin.sharedMesh == null || helmet.sharedMesh == null) return;
        if (!TryBind(hair, "Head", out var hairToHead) || !TryBind(helmet, "Head", out var helmetToHead)
            || !TryBind(skin, "Head", out var skinToHead) || !TryBind(skin, "Neck", out var skinToNeck))
        {
            Debug.LogWarning("HeavyArmour: no Head/Neck bind pose to tuck the hair under the helmet.");
            return;
        }
        Vector3 neck = skinToHead.MultiplyPoint3x4(skinToNeck.inverse.MultiplyPoint3x4(Vector3.zero));
        Vector3 centre = -neck * SkullCentreAlongNeck; // the Head joint is the origin of this space

        var shell = Instantiate(helmet.sharedMesh);
        var sv = shell.vertices;
        for (int i = 0; i < sv.Length; i++) sv[i] = helmetToHead.MultiplyPoint3x4(sv[i]);
        shell.vertices = sv;
        shell.RecalculateBounds();
        var go = new GameObject("HelmetShell") { layer = IgnoreRaycastLayer };
        var col = go.AddComponent<MeshCollider>();
        col.sharedMesh = shell;
        Physics.SyncTransforms();

        // Below the rim's height hair may not spread wider (around the neck axis) than the rim's inner side plus HairTuckSlope
        // per metre it hangs: what bulged out under a sallet's tail falls from inside it and spreads back further down.
        Vector3 up = centre.normalized;
        Vector3 ax = Vector3.Cross(up, Mathf.Abs(up.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
        Vector3 ay = Vector3.Cross(up, ax);
        SampleRim(col, centre, up, ax, ay, out var rimRho, out var rimH);

        var mesh = Instantiate(hair.sharedMesh);
        mesh.name = hair.sharedMesh.name + " (tucked)";
        var v = mesh.vertices;
        var headToHair = hairToHead.inverse;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = hairToHead.MultiplyPoint3x4(v[i]);
            Vector3 rel = p - centre;
            float h = Vector3.Dot(rel, up);
            Vector3 hv = rel - up * h;
            float rho = hv.magnitude;
            if (rho > 1e-6f)
            {
                float x = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(hv, ay), Vector3.Dot(hv, ax)) / (2f * Mathf.PI), 1f) * RimBins;
                int k = (int)x % RimBins, k1 = (k + 1) % RimBins;
                float f = x - (int)x;
                float rr = Mathf.Lerp(rimRho[k], rimRho[k1], f), drop = Mathf.Lerp(rimH[k], rimH[k1], f) - h;
                if (drop > -HairTuckBand)
                {
                    float cap = rr - HairTuckMargin + HairTuckSlope * Mathf.Max(0f, drop);
                    float over = rho - (cap - HairTuckSoft);
                    if (over > 0f)
                        p = centre + up * h + hv * ((cap - HairTuckSoft * Mathf.Exp(-over / HairTuckSoft)) / rho);
                }
            }
            Vector3 d = p - centre;
            float len = d.magnitude;
            if (len > 1e-6f && col.Raycast(new Ray(centre, d / len), out var hit, len))
                p = centre + d / len * Mathf.Max(0f, hit.distance - HairTuckMargin);
            v[i] = headToHair.MultiplyPoint3x4(p);
        }
        mesh.vertices = v;
        mesh.RecalculateBounds();
        // A swinging joint inside the helmet would push the squashed hair back out: hold those at rest, the ones below the rim swing.
        // shortcut: the creator's length bars still scale the chains (a back at 1.5 can poke out); bake the scales in if it shows.
        var spring = hair.GetComponent<HairSpring>();
        var headBone = body.Bone("Head");
        if (spring != null && headBone != null)
            spring.PinJoints(p =>
            {
                Vector3 d = headBone.InverseTransformPoint(p) - centre;
                float len = d.magnitude;
                return len > 1e-6f && col.Raycast(new Ray(centre, d / len), out var h, HelmetReach) && h.distance > len;
            });
        DestroyNow(go);
        DestroyNow(shell);
        if (tuckedHair != null) DestroyNow(tuckedHair);
        hair.sharedMesh = tuckedHair = mesh;
    }

    // The hair collides with the plates, not only the bare body: rays from outside toward the neck axis find the outer surface
    // of the gorget, backplate and pauldrons; a sphere just inside each hit follows the bone that plate vertex follows. Then
    // the hair settles onto them and keeps that as its rest pose (HairSpring.Settle).
    // shortcut: done at Equip, like TuckHair; a later SetHair gets a spring without these spheres (equip again).
    void LayHairOnPlates(List<(SkinnedMeshRenderer smr, bool settle)> plates)
    {
        var spring = body.HairRenderer != null ? body.HairRenderer.GetComponent<HairSpring>() : null;
        var neck = body.Bone("Neck");
        plates.RemoveAll(p => p.smr.sharedMesh == null); // shells[i] is plates[i]
        if (spring == null || neck == null || plates.Count == 0) return;

        var shells = new List<(MeshCollider col, int[] tris, BoneWeight[] weights, Transform[] bones)>();
        foreach (var (smr, _) in plates)
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            var go = new GameObject("PlateShell") { layer = IgnoreRaycastLayer };
            go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            var col = go.AddComponent<MeshCollider>();
            col.sharedMesh = baked;
            shells.Add((col, baked.triangles, smr.sharedMesh.boneWeights, smr.bones));
        }
        Physics.SyncTransforms();

        Vector3 up = body.transform.up, front = body.transform.forward;
        var spheres = new List<(Transform bone, Vector3 centre, float radius)>();
        var torso = new List<(Transform bone, Vector3 centre, float radius)>();
        for (int r = 0; r < HairPlateRows; r++)
            for (int b = 0; b < HairPlateBearings; b++)
            {
                Vector3 outward = Quaternion.AngleAxis(360f * b / HairPlateBearings, up) * front;
                var ray = new Ray(neck.position + up * (HairPlateTop - r * HairPlateStep) + outward * HairPlateReach, -outward);
                RaycastHit best = default;
                int bestShell = -1;
                for (int s = 0; s < shells.Count; s++)
                    if (shells[s].col.Raycast(ray, out var hit, HairPlateReach) && (bestShell < 0 || hit.distance < best.distance))
                    {
                        best = hit;
                        bestShell = s;
                    }
                if (bestShell < 0) continue;
                var shell = shells[bestShell];
                int vertex = shell.tris[best.triangleIndex * 3];
                var bone = vertex < shell.weights.Length ? shell.bones[shell.weights[vertex].boneIndex0] : neck; // boneIndex0 weighs most
                spheres.Add((bone, best.point - outward * HairPlateRadius, HairPlateRadius + HairPlateGap));
                if (plates[bestShell].settle) torso.Add(spheres[spheres.Count - 1]);
            }
        foreach (var shell in shells)
        {
            DestroyNow(shell.col.sharedMesh);
            DestroyNow(shell.col.gameObject);
        }
        // Settled on the torso only: Equip runs in the T pose, and hair draped over raised pauldrons kept that flare as its rest
        // once the arms came down. The pauldron spheres join for the live simulation.
        spring.SetExtraColliders(torso);
        spring.Settle(HairSettleSteps, HairSettleDt);
        spring.SetExtraColliders(spheres);
    }

    // The helmet's lower rim by azimuth around the neck axis (inner side): horizontal radius and height from the skull centre.
    static void SampleRim(Collider col, Vector3 centre, Vector3 up, Vector3 ax, Vector3 ay, out float[] rho, out float[] height)
    {
        rho = new float[RimBins];
        height = new float[RimBins];
        for (int k = 0; k < RimBins; k++)
        {
            float a = 2f * Mathf.PI * k / RimBins;
            Vector3 flat = ax * Mathf.Cos(a) + ay * Mathf.Sin(a);
            Vector3 Dir(float e) => flat * Mathf.Cos(e) + up * Mathf.Sin(e);
            bool Hits(float e) => col.Raycast(new Ray(centre, Dir(e)), out _, HelmetReach);
            float lo = float.NaN;
            for (int e = RimTopDeg; e >= RimBottomDeg; e--)
            {
                if (Hits(e * Mathf.Deg2Rad)) lo = e * Mathf.Deg2Rad;
                else if (!float.IsNaN(lo)) break;
            }
            if (float.IsNaN(lo)) { rho[k] = HelmetReach; height[k] = -HelmetReach; continue; } // no helmet this way: no clamp
            float e0 = lo, e1 = lo - Mathf.Deg2Rad; // hit / miss: bisect the edge
            for (int s = 0; s < RimBisect; s++)
            {
                float m = (e0 + e1) * 0.5f;
                if (Hits(m)) e0 = m; else e1 = m;
            }
            col.Raycast(new Ray(centre, Dir(e0)), out var hit, HelmetReach);
            rho[k] = hit.distance * Mathf.Cos(e0);
            height[k] = hit.distance * Mathf.Sin(e0);
        }
    }

    static bool TryBind(SkinnedMeshRenderer smr, string bone, out Matrix4x4 bind)
    {
        var bones = smr.bones;
        var binds = smr.sharedMesh.bindposes;
        for (int i = 0; i < bones.Length && i < binds.Length; i++)
            if (bones[i] != null && bones[i].name == bone)
            {
                bind = binds[i];
                return true;
            }
        bind = Matrix4x4.identity;
        return false;
    }

    void RebindBones(SkinnedMeshRenderer smr, string piece)
    {
        var srcBones = smr.bones;
        var mapped = new Transform[srcBones.Length];
        for (int i = 0; i < srcBones.Length; i++)
        {
            var src = srcBones[i];
            if (src == null) continue;
            var target = body.Bone(src.name);
            if (target == null)
                Debug.LogError($"HeavyArmour: missing bone '{src.name}' on HumanBody '{body.name}' for piece '{piece}'.");
            mapped[i] = target;
        }
        smr.bones = mapped;

        if (smr.rootBone != null)
        {
            string rootName = smr.rootBone.name;
            var targetRoot = body.Bone(rootName);
            if (targetRoot == null)
                Debug.LogError($"HeavyArmour: missing rootBone '{rootName}' on HumanBody '{body.name}' for piece '{piece}'.");
            else
                smr.rootBone = targetRoot;
        }
        else
        {
            var hips = body.Bone("Hips");
            if (hips != null) smr.rootBone = hips;
        }
    }

    // Material copies, like HumanBody does for skin; freed in OnDestroy.
    void ApplyClothTint(SkinnedMeshRenderer smr, Color main, Color trim)
    {
        var mats = smr.sharedMaterials;
        bool changed = false;
        for (int i = 0; i < mats.Length; i++)
        {
            var mat = mats[i];
            if (mat == null) continue;
            Color tint;
            if (mat.name.StartsWith(DecorBordePrefix, StringComparison.OrdinalIgnoreCase)) tint = trim;
            else if (mat.name.StartsWith(DecorPrefix, StringComparison.OrdinalIgnoreCase)) tint = main;
            else continue;
            var copy = new Material(mat) { name = mat.name + " (tinted)" };
            copy.SetColor(BaseColorId, tint);
            ownedMaterials.Add(copy);
            mats[i] = copy;
            changed = true;
        }
        if (changed) smr.sharedMaterials = mats;
    }

    void OnDestroy()
    {
        for (int i = 0; i < ownedMaterials.Count; i++)
            if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
        ownedMaterials.Clear();
        if (tuckedHair != null) Destroy(tuckedHair);
    }

    Cloth SetupCloth(SkinnedMeshRenderer smr, CapsuleCollider[] capsules, ClothSphereColliderPair[] spheres)
    {
        var mesh = smr.sharedMesh;
        if (mesh == null) return null;

        var cloth = smr.gameObject.AddComponent<Cloth>();
        var meshVerts = mesh.vertices;
        var meshColors = mesh.colors;

        var libreByPos = new Dictionary<Vector3Int, float>(meshVerts.Length);
        for (int i = 0; i < meshVerts.Length; i++)
        {
            float libre = i < meshColors.Length ? Mathf.Clamp01(meshColors[i].r) : 0f;
            var key = QuantizePosition(meshVerts[i]);
            if (!libreByPos.TryGetValue(key, out float prev) || libre > prev)
                libreByPos[key] = libre;
        }

        var clothVerts = cloth.vertices;
        var coeffs = cloth.coefficients;
        for (int i = 0; i < coeffs.Length; i++)
        {
            Vector3 pos = i < clothVerts.Length ? clothVerts[i] : Vector3.zero;
            if (!libreByPos.TryGetValue(QuantizePosition(pos), out float libre))
                libre = FindNearestLibre(pos, meshVerts, meshColors);

            coeffs[i].maxDistance = libre * ClothMaxDistance;
        }
        cloth.coefficients = coeffs;

        cloth.stretchingStiffness = StretchingStiffness;
        cloth.bendingStiffness = BendingStiffness;
        cloth.damping = ClothDamping;
        cloth.friction = ClothFriction;
        cloth.worldVelocityScale = WorldVelocityScale;
        cloth.worldAccelerationScale = WorldAccelerationScale;
        cloth.externalAcceleration = WindAcceleration;
        cloth.randomAcceleration = WindGust;
        cloth.capsuleColliders = capsules;
        cloth.sphereColliders = spheres;
        return cloth;
    }

    static Vector3Int QuantizePosition(Vector3 p) =>
        new Vector3Int(
            Mathf.RoundToInt(p.x * PositionWeldGrid),
            Mathf.RoundToInt(p.y * PositionWeldGrid),
            Mathf.RoundToInt(p.z * PositionWeldGrid));

    static float FindNearestLibre(Vector3 pos, Vector3[] meshVerts, Color[] meshColors)
    {
        if (meshVerts == null || meshVerts.Length == 0 || meshColors == null || meshColors.Length == 0)
            return 0f;
        int bestIndex = 0;
        float bestDistSq = float.PositiveInfinity;
        for (int i = 0; i < meshVerts.Length; i++)
        {
            float d = (meshVerts[i] - pos).sqrMagnitude;
            if (d < bestDistSq)
            {
                bestDistSq = d;
                bestIndex = i;
            }
        }
        return bestIndex < meshColors.Length ? Mathf.Clamp01(meshColors[bestIndex].r) : 0f;
    }

    CapsuleCollider[] BuildThighColliders()
    {
        var list = new List<CapsuleCollider>(2);
        string[] sides = { "Left", "Right" };
        for (int i = 0; i < sides.Length; i++)
        {
            var upperLeg = body.Bone(sides[i] + "UpperLeg");
            var lowerLeg = body.Bone(sides[i] + "LowerLeg");
            if (upperLeg == null || lowerLeg == null) continue;

            var go = new GameObject(sides[i] + "ThighCollider");
            go.layer = IgnoreRaycastLayer;
            var t = go.transform;
            t.SetParent(upperLeg, false);

            Vector3 localEnd = upperLeg.InverseTransformPoint(lowerLeg.position);
            float segmentLength = localEnd.magnitude;
            t.localPosition = localEnd * 0.5f;
            t.localRotation = segmentLength > 1e-5f ? Quaternion.FromToRotation(Vector3.up, localEnd) : Quaternion.identity;
            t.localScale = Vector3.one;

            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.direction = 1; // Y-axis aligned from UpperLeg to LowerLeg
            capsule.center = Vector3.zero;
            capsule.radius = ThighColliderRadius;
            capsule.height = segmentLength + 2f * ThighColliderRadius;
            list.Add(capsule);
        }
        return list.ToArray();
    }

    ClothSphereColliderPair[] BuildFaldarColliderPair()
    {
        var hips = body.Bone("Hips");
        if (hips == null) return Array.Empty<ClothSphereColliderPair>();

        var top = CreateHipsSphere(hips, "FaldarTop", FaldarTopOffsetY, FaldarTopRadius);
        var bottom = CreateHipsSphere(hips, "FaldarBottom", FaldarBottomOffsetY, FaldarBottomRadius);
        return new[] { new ClothSphereColliderPair(top, bottom) };
    }

    SphereCollider CreateHipsSphere(Transform hips, string sphereName, float verticalOffset, float radius)
    {
        var go = new GameObject(sphereName);
        go.layer = IgnoreRaycastLayer;
        var t = go.transform;
        t.SetParent(hips, false);
        t.localPosition = hips.InverseTransformPoint(hips.position + body.transform.TransformVector(new Vector3(0f, verticalOffset, 0f)));
        t.localRotation = Quaternion.identity;
        t.localScale = Vector3.one;

        var sphere = go.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.center = Vector3.zero;
        sphere.radius = radius;
        return sphere;
    }

    public void SyncShapes()
    {
        if (body == null) return;
        var src = body.SkinRenderer;
        if (src == null || src.sharedMesh == null) return;

        var srcMesh = src.sharedMesh;
        int srcCount = srcMesh.blendShapeCount;
        var weights = new Dictionary<string, float>(srcCount, StringComparer.Ordinal);
        for (int i = 0; i < srcCount; i++)
            weights[srcMesh.GetBlendShapeName(i)] = src.GetBlendShapeWeight(i);

        for (int rIdx = 0; rIdx < renderers.Count; rIdx++)
        {
            var smr = renderers[rIdx];
            if (smr == null || smr.sharedMesh == null) continue;
            var mesh = smr.sharedMesh;
            int count = mesh.blendShapeCount;
            for (int i = 0; i < count; i++)
            {
                string shapeName = mesh.GetBlendShapeName(i);
                if (weights.TryGetValue(shapeName, out float w))
                    smr.SetBlendShapeWeight(i, w);
            }
        }
    }

    public void SetVisible(bool on)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null)
                renderers[i].enabled = on;
        }
    }

    public void SetClothActive(bool on)
    {
        for (int i = 0; i < cloths.Count; i++)
        {
            var c = cloths[i];
            if (c == null) continue;
            c.enabled = on;
            if (on) c.ClearTransformMotion();
        }
    }

    public void ResetCloth()
    {
        for (int i = 0; i < cloths.Count; i++)
        {
            if (cloths[i] != null)
                cloths[i].ClearTransformMotion();
        }
    }

    static void DestroyNow(UnityEngine.Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }
}
