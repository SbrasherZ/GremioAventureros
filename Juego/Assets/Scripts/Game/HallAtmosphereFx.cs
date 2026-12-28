using UnityEngine;

// The hall's shafts of daylight. It had dust and embers floating with nothing to give them off: taken out (author, 2026-12-28);
// a fire's own sparks come from the fire (Furniture.Pieces).
public sealed class HallAtmosphereFx : MonoBehaviour
{
    GameObject shaftsRoot;
    Material shaftMat;
    float lastHour = -1f;

    void Awake() => BuildVolumetricShafts();

    void BuildVolumetricShafts()
    {
        shaftsRoot = new GameObject("VolumetricShaftsRoot");
        shaftsRoot.transform.SetParent(transform, false);
        shaftMat = SoftMaterial(new Color(1f, 0.90f, 0.65f, 0.09f));
        Vector3[] spots =
        {
            new Vector3(-3.8f, 2.8f, 1.5f),
            new Vector3(0.0f, 2.9f, 1.8f),
            new Vector3(3.8f, 2.8f, 1.5f),
        };
        for (int i = 0; i < spots.Length; i++)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = $"SunShaft_{i}";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(shaftsRoot.transform, false);
            quad.transform.localPosition = spots[i];
            quad.transform.localRotation = Quaternion.Euler(28f, 0f, -14f);
            quad.transform.localScale = new Vector3(2.2f, 6.2f, 1f);
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = shaftMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    static Texture2D softDot;

    // Light added to what is behind it, fading out from the middle: an opaque material drew hard little squares.
    static Material SoftMaterial(Color color)
    {
        if (!softDot)
        {
            const int side = 32;
            softDot = new Texture2D(side, side, TextureFormat.RGBA32, true) { name = "Punto suave", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[side * side];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % side + 0.5f) / side * 2f - 1f, y = (i / side + 0.5f) / side * 2f - 1f;
                pixels[i] = new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, Mathf.Sqrt(x * x + y * y)));
            }
            softDot.SetPixels(pixels);
            softDot.Apply();
        }
        // The same keyword as the rain's: Resources/VariantesShader/particulas_transparente keeps it in a build.
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { color = color, mainTexture = softDot };
        m.SetFloat("_Surface", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }

    public void SetAtmosphere(float hourOfDay, float prestigeWarmth)
    {
        if (Mathf.Abs(hourOfDay - lastHour) < 0.08f) return;
        lastHour = hourOfDay;
        bool isNight = hourOfDay < 6f || hourOfDay >= 20.5f;
        if (shaftsRoot)
        {
            bool showShafts = !isNight && GameSettings.VolumetricLightShafts;
            shaftsRoot.SetActive(showShafts);
            if (showShafts && shaftMat)
            {
                float alpha = Mathf.Lerp(0.06f, 0.13f, prestigeWarmth);
                bool goldenHour = hourOfDay < 9f || hourOfDay >= 17f;
                shaftMat.color = goldenHour
                    ? new Color(1f, 0.78f, 0.45f, alpha)
                    : new Color(1f, 0.93f, 0.72f, alpha);
            }
        }
    }
}