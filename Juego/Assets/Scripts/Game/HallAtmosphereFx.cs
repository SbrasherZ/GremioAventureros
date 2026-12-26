using UnityEngine;

// Ambient guild hall atmosphere: floating golden sunbeam dust motes and warm hearth embers.
public sealed class HallAtmosphereFx : MonoBehaviour
{
    ParticleSystem dustSystem;
    ParticleSystem emberSystem;
    float lastHour = -1f;

    void Awake()
    {
        dustSystem = CreateMotes("HallDustMotes", new Vector3(0f, 3.2f, 0f), new Vector3(14f, 4.5f, 12f),
            new Color(1f, 0.90f, 0.62f, 0.42f), 0.055f, 22f, 0.08f, -0.02f);
        emberSystem = CreateMotes("HallWarmEmbers", new Vector3(0f, 0.9f, 5.5f), new Vector3(6f, 0.8f, 3f),
            new Color(1f, 0.56f, 0.16f, 0.78f), 0.045f, 10f, 0.42f, 0.14f);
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
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(color.a, 0.25f), new GradientAlphaKey(color.a, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;

        var r = go.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default"));
        mat.color = color;
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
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
    }
}