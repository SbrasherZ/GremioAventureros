using UnityEngine;

// Ambient guild hall atmosphere: floating golden sunbeam dust motes and warm hearth embers.
public sealed class HallAtmosphereFx : MonoBehaviour
{
    ParticleSystem dustSystem;
    ParticleSystem emberSystem;
    GameObject shaftsRoot;
    Material shaftMat;
    float lastHour = -1f;

    void Awake()
    {
        dustSystem = CreateMotes("HallDustMotes", new Vector3(0f, 3.2f, 0f), new Vector3(14f, 4.5f, 12f),
            new Color(1f, 0.90f, 0.62f, 0.42f), 0.055f, 22f, 0.08f, -0.02f);
        emberSystem = CreateMotes("HallWarmEmbers", new Vector3(0f, 0.9f, 5.5f), new Vector3(6f, 0.8f, 3f),
            new Color(1f, 0.56f, 0.16f, 0.78f), 0.045f, 10f, 0.42f, 0.14f);
        BuildVolumetricShafts();
    }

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

    ParticleSystem CreateMotes(string name, Vector3 localPos, Vector3 boxSize, Color color, float size, float rate, float speed, float lift)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.maxParticles = 140;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 7.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = -lift;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.rateOverTime = rate;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = boxSize;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = SoftMaterial(Color.white); // the colour is each particle's own
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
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
        if (dustSystem)
        {
            var em = dustSystem.emission;
            em.rateOverTime = (isNight ? 8f : 22f) * (1f + prestigeWarmth * 0.55f);
            var main = dustSystem.main;
            main.startColor = isNight
                ? new Color(0.70f, 0.80f, 1f, 0.28f)
                : Color.Lerp(new Color(1f, 0.92f, 0.72f, 0.36f), new Color(1f, 0.80f, 0.34f, 0.52f), prestigeWarmth);
        }
        if (emberSystem)
        {
            var em = emberSystem.emission;
            em.rateOverTime = (isNight ? 18f : 9f) * (1f + prestigeWarmth * 0.4f);
        }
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