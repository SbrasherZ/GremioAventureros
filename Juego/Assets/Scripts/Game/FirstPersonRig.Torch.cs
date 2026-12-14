using AdventurersGuild.Core;
using UnityEngine;

// Handheld off-hand torch in first person: carried in the left hand whenever lit and not busy with a potion, block, cast or two-handed swing.
public sealed partial class FirstPersonRig
{
    static readonly Pose TorchHoldPose = P(-0.24f, -0.22f, 0.44f, V(-0.08f, 0.96f, 0.22f), V(0.3f, 0f, 1f));

    Transform torchProp;

    public bool TorchHeld { get; set; }

    bool ShouldHoldTorch(ArenaPlayer p)
    {
        if (!TorchHeld || p == null || loadout == null) return false;
        if (p.Consumable.Active || p.BlockWeight > 0.15f || p.AimWeight > 0.05f || p.Cast != null || (p.Magazine != null && p.Magazine.Reloading)) return false;
        if (loadout.MainProfile.Family == WeaponFamily.Bow && BowPull(p) > 0.05f) return false;
        if (loadout.MainProfile.Hands == Handedness.TwoHanded && p.Current is ArenaPlayer.Action.Swing or ArenaPlayer.Action.Charge or ArenaPlayer.Action.Heavy) return false;
        if (loadout.IsDual && p.Current == ArenaPlayer.Action.Swing && loadout.HandFor(p.ComboStep) == 1) return false;
        return true;
    }

    void PoseTorch(ArenaPlayer p, Vector3 shift)
    {
        if (p != null && p.Consumable.Active)
        {
            if (torchProp && torchProp.gameObject.activeSelf) torchProp.gameObject.SetActive(false);
            return;
        }

        if (!ShouldHoldTorch(p))
        {
            if (torchProp && torchProp.gameObject.activeSelf) torchProp.gameObject.SetActive(false);
            return;
        }

        if (held[1] && held[1].gameObject.activeSelf) held[1].gameObject.SetActive(false);

        if (!torchProp)
        {
            var go = Furniture.BuildHandheldTorch("AntorchaJugadorProp", 1f);
            go.transform.SetParent(transform, false);
            NoShadows(go);
            torchProp = go.transform;
        }

        Place(1, Near(TorchHoldPose, 1).Shifted(shift));
        if (!torchProp.gameObject.activeSelf) torchProp.gameObject.SetActive(true);
        torchProp.localPosition = hands[1].localPosition;
        torchProp.localRotation = hands[1].localRotation;
    }
}
