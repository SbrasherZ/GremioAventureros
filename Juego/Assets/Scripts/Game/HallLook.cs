using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

// The guild hall's look («realista estilizado», sample approved 2026-12-27): its 2K materials painted and lit like the characters,
// one warm light for people and room, and a shadow under everyone. The rest of the game keeps URP Lit.
public sealed class HallLook : MonoBehaviour
{
    const string LitName = "Universal Render Pipeline/Lit";
    const int TransparentQueue = 3000;

    static readonly Color WarmKey = new Color(1f, 0.90f, 0.77f);
    const float KeyIntensity = 44f, KeyRange = 16f, KeyAngle = 128f;
    const float KeyHeight = 5.6f;       // under the roof, over the beams
    const float KeyShadowFrom = 2.2f;   // metres below the light where shadows start: past the beams, or they would stripe the floor
    const float KeySide = 3f;           // west of the hall's middle, so shadows fall to one side; halfway between two trusses, or it burns the near one
    const float FillIntensity = 3.8f, FillRange = 14f, FillHeight = 3.4f, FillAt = 0.28f; // of the hall's size, from its middle

    const float RoomLampHeight = 2.7f, RoomLampIntensity = 3f;

    public const int MaxFeet = 24; // the shader's array
    const float FeetRadius = 0.34f, FeetTouch = 0.45f, FeetCast = 0.6f; // metres; darkness with lamp shadows, and without
    const float ShadowOfHeight = 1.5f, LongestShadow = 1.6f, FeetScanSeconds = 0.5f, OnFloorBelow = 2f; // a figure's own point is about its waist

    static readonly int FeetId = Shader.PropertyToID("_HallFeet"), FeetLookId = Shader.PropertyToID("_HallFeetLook");
    static readonly Dictionary<Material, Material> Painted = new Dictionary<Material, Material>();
    static Shader shader;

    Light key;
    AdventurerFigure[] people = System.Array.Empty<AdventurerFigure>();
    float nextScan;
    readonly Vector4[] feet = new Vector4[MaxFeet];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Painted.Clear(); shader = null; }

    public static HallLook Attach(GameObject hall)
    {
        Paint(hall);
        var look = hall.AddComponent<HallLook>();
        look.Light();
        return look;
    }

    // Gives a piece's opaque Lit materials their painted twin, shared like the originals.
    public static void Paint(GameObject piece)
    {
        if (!shader) shader = Resources.Load<Shader>("Salon/SalonPintado");
        if (!shader || !shader.isSupported) return; // the plain look, never magenta
        foreach (var r in piece.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = r.sharedMaterials;
            bool any = false;
            for (int i = 0; i < mats.Length; i++)
            {
                var twin = TwinOf(mats[i]);
                if (!twin) continue;
                mats[i] = twin;
                any = true;
            }
            if (any) r.sharedMaterials = mats;
        }
    }

    static Material TwinOf(Material m)
    {
        if (!m || m.shader.name != LitName || m.renderQueue >= TransparentQueue || Furniture.IsManaGlow(m)) return null; // that glow changes by the hour
        if (Painted.TryGetValue(m, out var twin) && twin) return twin;
        twin = new Material(m) { shader = shader, name = m.name + " (salón)" };
        if (!m.IsKeywordEnabled("_NORMALMAP")) twin.SetTexture("_BumpMap", null);
        if (m.IsKeywordEnabled("_METALLICSPECGLOSSMAP")) twin.SetFloat("_Metallic", 1f); // the map says it all, as in Lit
        else twin.SetTexture("_MetallicGlossMap", null);
        if (!m.IsKeywordEnabled("_EMISSION")) twin.SetColor("_EmissionColor", Color.black);
        if (!m.IsKeywordEnabled("_ALPHATEST_ON")) twin.SetFloat("_Cutoff", 0f);
        twin.shaderKeywords = null;
        return Painted[m] = twin;
    }

    // The lamps' own registry (GuildBootstrap.ScanSunAndLamps) then turns these with the hour and the graphics level.
    void Light()
    {
        var room = GuildHall.CurrentPlan.Reception.Rect;
        var middle = new Vector3((room.XMin + room.XMax) * 0.5f, 0f, (room.ZMin + room.ZMax) * 0.5f);
        key = Lamp("Luz del salón", middle + new Vector3(-KeySide, KeyHeight, 0f), KeyIntensity, KeyRange);
        key.type = LightType.Spot;
        key.spotAngle = KeyAngle;
        key.innerSpotAngle = KeyAngle * 0.6f;
        key.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        key.shadows = LightShadows.Soft;
        key.shadowNearPlane = KeyShadowFrom;
        foreach (float side in new[] { -1f, 1f })
            Lamp("Relleno del salón", middle + new Vector3(side * FillAt * room.Width, FillHeight, side * FillAt * room.Depth), FillIntensity, FillRange).type = LightType.Point;
        foreach (var other in GuildHall.CurrentPlan.Rooms) // the office was pitch dark at dawn
            if (other.Kind != RoomKind.Reception)
                Lamp("Luz de habitación", new Vector3((other.Rect.XMin + other.Rect.XMax) * 0.5f, RoomLampHeight, (other.Rect.ZMin + other.Rect.ZMax) * 0.5f),
                    RoomLampIntensity, Mathf.Max(other.Rect.Width, other.Rect.Depth) * 0.8f).type = LightType.Point;
    }

    Light Lamp(string name, Vector3 at, float intensity, float range)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(transform, false);
        l.transform.localPosition = at;
        l.color = WarmKey;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + FeetScanSeconds;
            people = FindObjectsByType<AdventurerFigure>();
        }
        // shortcut: the first MaxFeet people indoors; pick the nearest to the camera if a hall ever holds more.
        bool cast = !LampShadows;
        int count = 0;
        var lamp = key.transform.position;
        for (int i = 0; i < people.Length && count < MaxFeet; i++)
        {
            if (!people[i] || !people[i].isActiveAndEnabled) continue;
            var p = people[i].transform.position;
            if (p.y > OnFloorBelow || !GuildHall.IsInBuilding(p)) continue;
            feet[count++] = Foot(p, lamp, cast);
        }
        Shader.SetGlobalVectorArray(FeetId, feet);
        Shader.SetGlobalVector(FeetLookId, new Vector4(count, FeetRadius, cast ? FeetCast : FeetTouch, 0f));
    }

    bool LampShadows => key && key.shadows != LightShadows.None && GameSettings.PointLightShadows != PointLightShadowMode.Off;

    // Where a person stands (x, y) and how far their shadow reaches from there (z, w): nowhere when the lamp casts the real one.
    public static Vector4 Foot(Vector3 at, Vector3 lamp, bool cast)
    {
        if (!cast) return new Vector4(at.x, at.z, 0f, 0f);
        var away = new Vector2(at.x - lamp.x, at.z - lamp.z);
        away = Vector2.ClampMagnitude(away * (ShadowOfHeight / Mathf.Max(lamp.y - ShadowOfHeight, 0.5f)), LongestShadow);
        return new Vector4(at.x, at.z, away.x, away.y);
    }
}
