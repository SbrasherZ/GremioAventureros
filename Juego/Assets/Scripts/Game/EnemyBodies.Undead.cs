using AdventurersGuild.Core;
using UnityEngine;
using static ProceduralMesh;

// Distinct procedural 3D bodies for Crypt undead enemies: Skeleton, Zombie, Specter.
public abstract class UndeadBodyBase : EnemyBody
{
    protected Transform rig;
    protected Material mainMat, accentMat;

    protected void SetBounds(float radius, float height)
    {
        Radius = radius;
        Height = height;
    }

    protected static GameObject Piece(Transform parent, string name, Mesh mesh, Material mat)
    {
        ProceduralMesh.Init();
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public override void Pose(ArenaEnemy e, EnemyState s, float t, float dt, Vector3 face)
    {
        if (!rig) return;
        float bob = Spec.Species == Species.Specter
            ? 0.14f * Mathf.Sin(Time.time * 2.4f) + 0.18f
            : 0.03f * Mathf.Abs(Mathf.Sin(Time.time * (s == EnemyState.Engage ? 7.5f : 2.2f)));
        float lean = s switch
        {
            EnemyState.Windup => -16f,
            EnemyState.Strike => 24f,
            EnemyState.Flinch or EnemyState.Stagger => -22f,
            EnemyState.Dead => 88f,
            _ => Spec.Species == Species.Zombie ? 12f : 0f,
        };
        rig.localPosition = Vector3.up * (s == EnemyState.Dead ? 0.25f : bob);
        rig.localRotation = Quaternion.Slerp(rig.localRotation, Quaternion.Euler(lean, 0f, 0f), Mathf.Clamp01(dt * 12f));
    }
}

public sealed class SkeletonBody : UndeadBodyBase
{
    protected override void Build()
    {
        ProceduralMesh.Init();
        rig = new GameObject("SkeletonRig").transform;
        rig.SetParent(transform, false);
        SetBounds(0.42f, 1.75f);
        mainMat = MaterialFor(new Color(0.86f, 0.83f, 0.72f), 0.05f, Color.black, false);
        accentMat = MaterialFor(new Color(0.25f, 0.85f, 1f), 0.1f, new Color(0.3f, 0.9f, 1f) * 2.2f, false);

        // Spine & ribcage.
        var spine = Piece(rig, "Columna", cylinder, mainMat).transform;
        spine.localPosition = new Vector3(0f, 0.95f, 0f);
        spine.localScale = new Vector3(0.11f, 0.42f, 0.11f);
        for (int i = 0; i < 3; i++)
        {
            var rib = Piece(rig, "Costilla", cube, mainMat).transform;
            rib.localPosition = new Vector3(0f, 1.04f + i * 0.11f, 0f);
            rib.localScale = new Vector3(0.42f - i * 0.03f, 0.05f, 0.24f);
        }
        // Skull + glowing eye sockets.
        var skull = Piece(rig, "Craneo", sphere, mainMat).transform;
        skull.localPosition = new Vector3(0f, 1.56f, 0f);
        skull.localScale = new Vector3(0.28f, 0.30f, 0.28f);
        for (int side = -1; side <= 1; side += 2)
        {
            var eye = Piece(rig, "Ojo", sphere, accentMat).transform;
            eye.localPosition = new Vector3(side * 0.06f, 1.58f, 0.12f);
            eye.localScale = Vector3.one * 0.055f;
            var leg = Piece(rig, "Pierna", cylinder, mainMat).transform;
            leg.localPosition = new Vector3(side * 0.13f, 0.42f, 0f);
            leg.localScale = new Vector3(0.08f, 0.42f, 0.08f);
            var arm = Piece(rig, "Brazo", cylinder, mainMat).transform;
            arm.localPosition = new Vector3(side * 0.28f, 1.06f, 0.06f);
            arm.localRotation = Quaternion.Euler(20f, 0f, side * -12f);
            arm.localScale = new Vector3(0.065f, 0.30f, 0.065f);
        }
        // Bone-rust sword.
        var blade = Piece(rig, "Hoja", cube, MaterialFor(new Color(0.55f, 0.56f, 0.60f), 0.85f, Color.black, false)).transform;
        blade.localPosition = new Vector3(0.32f, 1.02f, 0.42f);
        blade.localRotation = Quaternion.Euler(78f, 0f, 0f);
        blade.localScale = new Vector3(0.04f, 0.72f, 0.08f);
        WeaponPoint = blade;
    }
}

public sealed class ZombieBody : UndeadBodyBase
{
    protected override void Build()
    {
        ProceduralMesh.Init();
        rig = new GameObject("ZombieRig").transform;
        rig.SetParent(transform, false);
        SetBounds(0.48f, 1.70f);
        mainMat = MaterialFor(new Color(0.36f, 0.43f, 0.34f), 0f, Color.black, false);
        accentMat = MaterialFor(new Color(0.24f, 0.20f, 0.18f), 0f, Color.black, false);

        var torso = Piece(rig, "Torso", cube, accentMat).transform;
        torso.localPosition = new Vector3(0f, 1.02f, 0f);
        torso.localScale = new Vector3(0.50f, 0.56f, 0.30f);
        var head = Piece(rig, "Cabeza", sphere, mainMat).transform;
        head.localPosition = new Vector3(0f, 1.48f, 0.06f);
        head.localScale = new Vector3(0.30f, 0.32f, 0.30f);
        var eyes = Piece(rig, "Ojos", cube, MaterialFor(new Color(0.65f, 1f, 0.25f), 0f, new Color(0.55f, 1f, 0.2f) * 1.6f, false)).transform;
        eyes.localPosition = new Vector3(0f, 1.50f, 0.20f);
        eyes.localScale = new Vector3(0.16f, 0.035f, 0.04f);

        for (int side = -1; side <= 1; side += 2)
        {
            var leg = Piece(rig, "Pierna", cylinder, accentMat).transform;
            leg.localPosition = new Vector3(side * 0.15f, 0.38f, 0f);
            leg.localScale = new Vector3(0.15f, 0.38f, 0.15f);
            var arm = Piece(rig, "Brazo", cylinder, mainMat).transform;
            arm.localPosition = new Vector3(side * 0.32f, 1.12f, 0.24f);
            arm.localRotation = Quaternion.Euler(78f, 0f, 0f);
            arm.localScale = new Vector3(0.11f, 0.32f, 0.11f);
        }
        WeaponPoint = torso;
    }
}

public sealed class SpecterBody : UndeadBodyBase
{
    protected override void Build()
    {
        ProceduralMesh.Init();
        rig = new GameObject("SpecterRig").transform;
        rig.SetParent(transform, false);
        SetBounds(0.45f, 1.85f);
        mainMat = CombatFx.Transparent(new Color(0.32f, 0.14f, 0.48f, 0.68f), new Color(0.45f, 0.18f, 0.78f) * 1.15f);
        accentMat = MaterialFor(new Color(0.85f, 0.45f, 1f), 0f, new Color(0.9f, 0.4f, 1f) * 2.5f, false);

        var lowerCloak = Piece(rig, "MantoInf", cylinder, mainMat).transform;
        lowerCloak.localPosition = new Vector3(0f, 0.56f, 0f);
        lowerCloak.localScale = new Vector3(0.76f, 0.52f, 0.60f);
        var upperCloak = Piece(rig, "MantoSup", cylinder, mainMat).transform;
        upperCloak.localPosition = new Vector3(0f, 1.12f, 0f);
        upperCloak.localScale = new Vector3(0.52f, 0.42f, 0.42f);
        var hood = Piece(rig, "Capucha", sphere, mainMat).transform;
        hood.localPosition = new Vector3(0f, 1.52f, 0f);
        hood.localScale = new Vector3(0.38f, 0.42f, 0.38f);
        var core = Piece(rig, "Nucleo", sphere, accentMat).transform;
        core.localPosition = new Vector3(0f, 1.42f, 0.10f);
        core.localScale = Vector3.one * 0.14f;
        WeaponPoint = core;
    }
}
