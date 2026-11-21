using UnityEngine;

// Parameters for painting provisional clothes directly onto the VRoid skin mesh via UV channel 3.
public struct PaintedOutfit
{
    public const float DefaultWaist = 0.1f;
    public const float DefaultNeckline = 0.97f;

    public static readonly PaintedOutfit None = default;

    public Color Shirt;
    public Color Sleeve;
    public Color Pants;
    public Color Boots;
    public Color Gloves;
    public Color Cuffs;

    public float SleeveTo;
    public float CuffFrom;
    public float BootTop;
    public float Waist;
    public float Neckline;
}
