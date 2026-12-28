using UnityEngine;

// The hands of somebody putting armour on: at the belt, the shoulder straps, then the helmet.
public partial class AdventurerFigure
{
    const float DressBlendRate = 4f;      // per s: the hands come up and go down
    const float DressTug = 0.025f;        // m the hands work at a strap
    const float DressTugRate = 9f;        // rad/s

    public int Dressing = -1;             // what is going on now: 0 legs and feet, 1 chest and hands, 2 head; -1: nothing
    int dressPart;
    float dressWeight;

    // After Tick, every frame.
    public void HoldDressing()
    {
        if (Dressing >= 0) dressPart = Dressing;
        dressWeight = Mathf.MoveTowards(dressWeight, Dressing >= 0 ? 1f : 0f, Time.deltaTime * DressBlendRate);
        if (human == null || simpleLod || !shown) return;
        if (dressWeight <= 0f)
        {
            if (Reaching) { ReachFor(0, null, Quaternion.identity); ReachFor(1, null, Quaternion.identity); }
            return;
        }
        float size = human.transform.lossyScale.y;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? 1f : -1f, tug = DressTug * Mathf.Sin(Time.time * DressTugRate + i * 1.7f);
            // Right and up of a bone, ahead of the body; where the fingers and the thumb point.
            var (bone, at, fingers, thumb) = dressPart switch
            {
                0 => ("Hips", new Vector3(side * 0.13f, 0.06f + tug, 0.17f), new Vector3(-side, -0.6f, 0.1f), Vector3.up),
                1 => ("Neck", new Vector3(side * 0.12f, -0.07f + tug, 0.13f), new Vector3(-side * 0.5f, 1f, -0.1f), new Vector3(-side, 0.3f, 0f)),
                _ => ("Head", new Vector3(side * 0.15f, 0.1f + tug, 0.03f), Vector3.up, Vector3.back),
            };
            var from = human.Bone(bone);
            if (!from) return;
            ReachFor(i, from.position + model.rotation * (at * size), model.rotation * Quaternion.LookRotation(Vector3.ProjectOnPlane(thumb, fingers), -fingers));
            SnapReach(i, dressWeight);
        }
    }
}
