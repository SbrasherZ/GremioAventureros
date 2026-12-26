using UnityEngine;

// Lightweight URP planar water reflection rendered only when GameSettings.PlanarReflections is enabled
// (High preset or Custom override). Cleanly releases its RenderTexture and resets the shader global when off.
public sealed class PlanarWaterReflection : MonoBehaviour
{
    public static readonly int ReflTexId = Shader.PropertyToID("_GremioPlanarReflTex");
    public static readonly int ReflStrengthId = Shader.PropertyToID("_GremioPlanarReflStrength");

    const int ReflectionSize = 512;
    const float ActiveStrength = 0.65f;

    public float PlaneY;

    Camera reflectionCam;
    RenderTexture reflectionRT;
    bool rendering;

    public static void SyncGlobalState(bool enabled)
    {
        if (!enabled)
            Shader.SetGlobalFloat(ReflStrengthId, 0f);
    }

    void EnsureResources()
    {
        if (!reflectionRT)
        {
            reflectionRT = new RenderTexture(ReflectionSize, ReflectionSize, 16, RenderTextureFormat.Default)
            {
                name = "GremioPlanarReflectionRT",
                useMipMap = false,
                autoGenerateMips = false,
                hideFlags = HideFlags.DontSave,
            };
            reflectionRT.Create();
        }
        if (!reflectionCam)
        {
            var go = new GameObject("PlanarReflectionCam") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            reflectionCam = go.AddComponent<Camera>();
            reflectionCam.enabled = false;
            reflectionCam.allowHDR = false;
            reflectionCam.useOcclusionCulling = false;
            reflectionCam.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
        }
    }

    void LateUpdate()
    {
        if (!GameSettings.PlanarReflections)
        {
            Shader.SetGlobalFloat(ReflStrengthId, 0f);
            return;
        }
        var src = GraphicsApplier.ActiveCamera;
        if (!src || rendering) return;

        EnsureResources();
        rendering = true;
        try
        {
            reflectionCam.CopyFrom(src);
            reflectionCam.enabled = false;
            reflectionCam.allowHDR = false;
            reflectionCam.useOcclusionCulling = false;
            reflectionCam.targetTexture = reflectionRT;

            // Mirror camera position & orientation across the horizontal water plane y = PlaneY.
            Vector3 p = src.transform.position;
            p.y = 2f * PlaneY - p.y;
            Vector3 fwd = src.transform.forward;
            fwd.y = -fwd.y;
            Vector3 up = src.transform.up;
            up.y = -up.y;
            reflectionCam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(fwd, up));
            reflectionCam.Render();

            Shader.SetGlobalTexture(ReflTexId, reflectionRT);
            Shader.SetGlobalFloat(ReflStrengthId, ActiveStrength);
        }
        finally
        {
            rendering = false;
        }
    }

    void OnDisable() => Shader.SetGlobalFloat(ReflStrengthId, 0f);

    void OnDestroy()
    {
        Shader.SetGlobalFloat(ReflStrengthId, 0f);
        if (reflectionCam)
        {
            reflectionCam.targetTexture = null;
            Destroy(reflectionCam.gameObject);
        }
        if (reflectionRT)
        {
            reflectionRT.Release();
            Destroy(reflectionRT);
        }
    }
}