using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Reusable procedural rimmed glasses accessory attached to a VRoid HumanBody's Head bone.
// Builds two thin rims, a nose bridge, temple arms with ear-hook tips, and faintly tinted transparent lenses.
public sealed class GlassesAccessory : MonoBehaviour
{
    public const float FallbackEyeSpan = 0.084f;          // metres between eye centres when eye bones are missing
    public const float FallbackEyeForward = 0.088f;       // metres forward from Head bone pivot when eye bones are missing
    public const float FallbackEyeUp = 0.068f;            // metres above Head bone pivot when eye bones are missing

    public const float MinEyeSpan = 0.072f;               // clamp lower bound for measured inter-eye distance (m)
    public const float MaxEyeSpan = 0.110f;               // clamp upper bound for measured inter-eye distance (m)
    public const float LensWidthToEyeSpan = 0.72f;        // lens width as a share of inter-eye distance (leaves ~0.34 for nose bridge)
    public const float LensHeightToWidth = 0.62f;         // slim rectangular secretary-style lens height-to-width ratio
    public const float MinBridgeWidth = 0.012f;           // minimum bridge span between inner rims (m)
    public const float FrameThickness = 0.0026f;          // rim bar width/height (m)
    public const float FrameDepth = 0.0034f;              // front-to-back rim depth (m)
    public const float LensThickness = 0.0010f;           // transparent lens pane thickness (m)
    public const float BridgeHeightOffset = 0.0025f;      // nose bridge offset above lens vertical centre (m)
    public const float TempleHeightOffset = 0.0035f;      // temple hinge offset above lens vertical centre (m)
    public const float TempleLength = 0.145f;             // straight temple arm length toward the ears (m)
    public const float TempleOutwardSplay = 0.005f;       // slight outward flare along temples to clear cheeks/hair (m)
    public const float TempleDropLength = 0.026f;         // angled ear-hook tip length behind the ear (m)
    public const float TempleDropAngleDeg = 42f;          // downward bend of the ear-hook tip (deg)
    public const float ForwardOffsetFromEyes = 0.092f;    // forward clearance from eye bone centres over lashes/nose bridge (m)
    public const float VerticalOffsetFromEyes = -0.002f;  // subtle vertical seat relative to eye bone centres (m)

    public const float DefaultFrameMetallic = 0.50f;
    public const float DefaultFrameSmoothness = 0.72f;
    public static readonly Color DefaultFrameColor = new Color(0.08f, 0.08f, 0.10f, 1f);
    public static readonly Color DefaultLensTint = new Color(0.80f, 0.88f, 0.96f, 0f); // alpha 0 = no panes: lit glass greys out the big anime eyes

    readonly List<Mesh> ownedMeshes = new List<Mesh>();

    // Attaches rimmed glasses to a VRoid HumanBody, deriving placement and width from its Head and Eye bones.
    public static GlassesAccessory Attach(HumanBody body, Color? frameColor = null, Color? lensTint = null)
    {
        if (body == null) return null;
        var head = body.Bone("Head");
        if (head == null) return null;

        var leftEye = body.Bone("LeftEye");
        var rightEye = body.Bone("RightEye");
        var neck = body.Bone("Neck");
        float scale = Mathf.Max(0.1f, body.transform.lossyScale.y);

        Vector3 upDir = neck != null && (head.position - neck.position).sqrMagnitude > 1e-6f
            ? (head.position - neck.position).normalized
            : body.transform.up;

        Vector3 anchorWorld;
        Vector3 fwdDir;
        float eyeSpan;

        if (leftEye != null && rightEye != null)
        {
            Vector3 eyeLine = rightEye.position - leftEye.position;
            eyeSpan = Mathf.Clamp(eyeLine.magnitude, MinEyeSpan * scale, MaxEyeSpan * scale);
            Vector3 rightDir = eyeLine.sqrMagnitude > 1e-8f ? eyeLine.normalized : body.transform.right;
            fwdDir = Vector3.Cross(rightDir, upDir).normalized;
            if (Vector3.Dot(fwdDir, body.transform.forward) < 0f)
                fwdDir = -fwdDir;
            upDir = Vector3.ProjectOnPlane(upDir, fwdDir).normalized;
            if (upDir.sqrMagnitude < 1e-6f) upDir = body.transform.up;

            Vector3 eyeMid = (leftEye.position + rightEye.position) * 0.5f;
            anchorWorld = eyeMid
                + fwdDir * (ForwardOffsetFromEyes * scale)
                + upDir * (VerticalOffsetFromEyes * scale);
        }
        else
        {
            eyeSpan = FallbackEyeSpan * scale;
            fwdDir = body.transform.forward;
            upDir = body.transform.up;
            anchorWorld = head.position
                + fwdDir * (FallbackEyeForward * scale)
                + upDir * (FallbackEyeUp * scale);
        }

        return AttachAtWorldPose(head, anchorWorld, Quaternion.LookRotation(fwdDir, upDir), eyeSpan, scale, frameColor, lensTint);
    }

    // Attaches rimmed glasses to any head bone using an explicit world pose and inter-eye span.
    public static GlassesAccessory AttachAtWorldPose(
        Transform headBone,
        Vector3 worldPosition,
        Quaternion worldRotation,
        float eyeSpan,
        float uniformScale = 1f,
        Color? frameColor = null,
        Color? lensTint = null)
    {
        if (headBone == null) return null;

        var root = new GameObject("Lentes");
        root.transform.SetPositionAndRotation(worldPosition, worldRotation);
        root.transform.localScale = Vector3.one;
        root.transform.SetParent(headBone, worldPositionStays: true);

        var accessory = root.AddComponent<GlassesAccessory>();
        accessory.BuildGeometry(eyeSpan, uniformScale, frameColor ?? DefaultFrameColor, lensTint ?? DefaultLensTint);
        return accessory;
    }

    void BuildGeometry(float eyeSpan, float scale, Color frameColor, Color lensTint)
    {
        float halfEye = eyeSpan * 0.5f;
        float lensW = Mathf.Max(MinBridgeWidth, eyeSpan * LensWidthToEyeSpan);
        float bridgeW = Mathf.Max(MinBridgeWidth * scale, eyeSpan - lensW);
        // Keep each lens centred over its eye while guaranteeing bridge clearance.
        lensW = Mathf.Max(MinBridgeWidth * scale, eyeSpan - bridgeW);
        float lensH = lensW * LensHeightToWidth;
        float halfW = lensW * 0.5f;
        float halfH = lensH * 0.5f;

        float t = FrameThickness * scale;
        float d = FrameDepth * scale;
        float lensD = LensThickness * scale;
        float bridgeY = BridgeHeightOffset * scale;
        float templeY = TempleHeightOffset * scale;
        float templeLen = TempleLength * scale;
        float splay = TempleOutwardSplay * scale;
        float dropLen = TempleDropLength * scale;
        float dropRad = TempleDropAngleDeg * Mathf.Deg2Rad;

        var frameVerts = new List<Vector3>();
        var frameNormals = new List<Vector3>();
        var frameTris = new List<int>();

        // Nose bridge bar between inner rims.
        AddBox(frameVerts, frameNormals, frameTris,
            new Vector3(0f, bridgeY, 0f),
            new Vector3(bridgeW + t, t, d),
            Quaternion.identity);

        // Two rims and two temple arms with downward ear-hook tips.
        foreach (float side in new[] { -1f, 1f })
        {
            float cx = side * halfEye;

            // Top and bottom rim bars.
            AddBox(frameVerts, frameNormals, frameTris, new Vector3(cx, halfH, 0f), new Vector3(lensW + t, t, d), Quaternion.identity);
            AddBox(frameVerts, frameNormals, frameTris, new Vector3(cx, -halfH, 0f), new Vector3(lensW + t, t, d), Quaternion.identity);

            // Inner and outer rim bars.
            AddBox(frameVerts, frameNormals, frameTris, new Vector3(cx - side * halfW, 0f, 0f), new Vector3(t, lensH, d), Quaternion.identity);
            AddBox(frameVerts, frameNormals, frameTris, new Vector3(cx + side * halfW, 0f, 0f), new Vector3(t, lensH, d), Quaternion.identity);

            // Temple arm running backward from the outer hinge toward the ear.
            Vector3 hinge = new Vector3(cx + side * (halfW + t * 0.25f), templeY, -d * 0.35f);
            Vector3 earTop = new Vector3(hinge.x + side * splay, templeY, hinge.z - templeLen);
            AddSegment(frameVerts, frameNormals, frameTris, hinge, earTop, t * 0.85f, t);

            // Angled ear-hook tip behind the ear.
            Vector3 earTip = earTop + new Vector3(0f, -Mathf.Sin(dropRad) * dropLen, -Mathf.Cos(dropRad) * dropLen);
            AddSegment(frameVerts, frameNormals, frameTris, earTop, earTip, t * 0.78f, t * 0.90f);
        }

        var frameMesh = BuildMesh("LentesMarcos", frameVerts, frameNormals, frameTris);
        ownedMeshes.Add(frameMesh);
        var frameMat = ProceduralMesh.MaterialFor(frameColor, DefaultFrameMetallic, Color.black, false, null, DefaultFrameSmoothness);
        CreatePart("Marcos", frameMesh, frameMat, ShadowCastingMode.Off);

        if (lensTint.a <= 0f) return;

        // Two thin transparent lenses nested inside the rims.
        var lensVerts = new List<Vector3>();
        var lensNormals = new List<Vector3>();
        var lensTris = new List<int>();
        float paneW = Mathf.Max(0.002f, lensW - t * 0.5f);
        float paneH = Mathf.Max(0.002f, lensH - t * 0.5f);
        foreach (float side in new[] { -1f, 1f })
        {
            AddBox(lensVerts, lensNormals, lensTris,
                new Vector3(side * halfEye, 0f, 0f),
                new Vector3(paneW, paneH, lensD),
                Quaternion.identity);
        }

        var lensMesh = BuildMesh("LentesCristales", lensVerts, lensNormals, lensTris);
        ownedMeshes.Add(lensMesh);
        var lensMat = CombatFx.Transparent(lensTint, Color.black);
        CreatePart("Cristales", lensMesh, lensMat, ShadowCastingMode.Off);
    }

    void CreatePart(string partName, Mesh mesh, Material material, ShadowCastingMode shadows)
    {
        var go = new GameObject(partName, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows;
        renderer.receiveShadows = false;
    }

    static Mesh BuildMesh(string name, List<Vector3> verts, List<Vector3> normals, List<int> tris)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddSegment(List<Vector3> verts, List<Vector3> normals, List<int> tris, Vector3 start, Vector3 end, float width, float height)
    {
        Vector3 delta = end - start;
        float len = delta.magnitude;
        if (len <= 1e-6f) return;
        Quaternion rot = Quaternion.LookRotation(delta / len, Vector3.up);
        AddBox(verts, normals, tris, (start + end) * 0.5f, new Vector3(width, height, len), rot);
    }

    static void AddBox(List<Vector3> verts, List<Vector3> normals, List<int> tris, Vector3 center, Vector3 size, Quaternion rot)
    {
        Vector3 h = size * 0.5f;
        AddQuad(verts, normals, tris, center, rot, new Vector3(-h.x, -h.y, h.z), new Vector3(h.x, -h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z), Vector3.forward);
        AddQuad(verts, normals, tris, center, rot, new Vector3(h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), Vector3.back);
        AddQuad(verts, normals, tris, center, rot, new Vector3(h.x, -h.y, h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), Vector3.right);
        AddQuad(verts, normals, tris, center, rot, new Vector3(-h.x, -h.y, -h.z), new Vector3(-h.x, -h.y, h.z), new Vector3(-h.x, h.y, h.z), new Vector3(-h.x, h.y, -h.z), Vector3.left);
        AddQuad(verts, normals, tris, center, rot, new Vector3(-h.x, h.y, h.z), new Vector3(h.x, h.y, h.z), new Vector3(h.x, h.y, -h.z), new Vector3(-h.x, h.y, -h.z), Vector3.up);
        AddQuad(verts, normals, tris, center, rot, new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, -h.y, -h.z), new Vector3(h.x, -h.y, h.z), new Vector3(-h.x, -h.y, h.z), Vector3.down);
    }

    static void AddQuad(List<Vector3> verts, List<Vector3> normals, List<int> tris, Vector3 center, Quaternion rot,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 localNormal)
    {
        int i = verts.Count;
        Vector3 n = rot * localNormal;
        verts.Add(center + rot * a);
        verts.Add(center + rot * b);
        verts.Add(center + rot * c);
        verts.Add(center + rot * d);
        normals.Add(n);
        normals.Add(n);
        normals.Add(n);
        normals.Add(n);
        tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
    }

    void OnDestroy()
    {
        for (int i = 0; i < ownedMeshes.Count; i++)
        {
            if (ownedMeshes[i] != null)
                Destroy(ownedMeshes[i]);
        }
        ownedMeshes.Clear();
    }
}
