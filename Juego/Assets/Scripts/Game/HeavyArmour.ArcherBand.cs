using UnityEngine;

// Hair under the archer's headband and circlet (arquera_cabeza.py tuck_band): hair at the band's height goes just inside the
// band, so a long fringe never covers the band in pieces (author, 2026-12-06: the headband showed broken over long hair).
public sealed partial class HeavyArmour
{
    const int BandBins = 64;               // azimuth bins round the head
    const float BandRing = 0.05f;          // m: band vertices this far under its top (the tails hang lower and are left out)
    const float BandFade = 0.012f;         // m: hair above and below the band eases back to its own place over this
    const float BandHairMargin = 0.0016f;  // m: hair stays this far inside the band (arquera_cabeza.HAIR_BAND_MARGIN)

    public static int BandTucked { get; private set; } // hair vertices moved by the last band tuck (tests)

    void TuckHairUnderBand(SkinnedMeshRenderer band)
    {
        BandTucked = 0;
        var hair = body.HairRenderer;
        if (hair == null || hair.sharedMesh == null || band.sharedMesh == null) return;
        // Everything in the Blender head frame (z up), as the hat's tuck: bind pose -> Head joint -> body mesh -> Blender.
        if (!TryBlenderFrame(out var toBlender, out _, out _) || !TryBind(body.SkinRenderer, "Head", out var skinToHead)
            || !TryBind(hair, "Head", out var hairToHead) || !TryBind(band, "Head", out var bandToHead)) return;
        var headToBlender = toBlender * skinToHead.inverse;
        var hairToB = headToBlender * hairToHead;
        var bandToB = headToBlender * bandToHead;

        var bv = band.sharedMesh.vertices;
        var bp = new Vector3[bv.Length];
        float top = float.MinValue;
        for (int i = 0; i < bv.Length; i++) { bp[i] = bandToB.MultiplyPoint3x4(bv[i]); top = Mathf.Max(top, bp[i].z); }
        Vector3 c = Vector3.zero;
        int n = 0;
        foreach (var p in bp) if (p.z > top - BandRing) { c += p; n++; }
        if (n == 0) return;
        c /= n;

        var rMin = new float[BandBins];
        var yLo = new float[BandBins];
        var yHi = new float[BandBins];
        for (int k = 0; k < BandBins; k++) { rMin[k] = float.MaxValue; yLo[k] = float.MaxValue; yHi[k] = float.MinValue; }
        foreach (var p in bp)
        {
            if (p.z <= top - BandRing) continue;
            int k = Bin(p - c);
            float r = new Vector2(p.x - c.x, p.y - c.y).magnitude;
            rMin[k] = Mathf.Min(rMin[k], r);
            yLo[k] = Mathf.Min(yLo[k], p.z);
            yHi[k] = Mathf.Max(yHi[k], p.z);
        }

        var bToHair = hairToB.inverse;
        var hv = hair.sharedMesh.vertices;
        var outV = (Vector3[])hv.Clone();
        int moved = 0;
        for (int i = 0; i < hv.Length; i++)
        {
            var p = hairToB.MultiplyPoint3x4(hv[i]);
            int k = Bin(p - c);
            if (rMin[k] == float.MaxValue) continue; // no band at this azimuth (the knot's gap)
            float zone = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yLo[k] - BandFade, yLo[k], p.z))
                         * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(yHi[k], yHi[k] + BandFade, p.z)));
            if (zone <= 0.01f) continue;
            var d = new Vector2(p.x - c.x, p.y - c.y);
            float r = d.magnitude, lim = rMin[k] - BandHairMargin;
            if (r <= lim || r < 1e-6f) continue;
            float rNew = r + (lim - r) * zone;
            d *= rNew / r;
            outV[i] = bToHair.MultiplyPoint3x4(new Vector3(c.x + d.x, c.y + d.y, p.z));
            moved++;
        }
        BandTucked = moved;
        if (moved == 0) return;
        var mesh = Instantiate(hair.sharedMesh);
        mesh.name = hair.sharedMesh.name + " (tucked)";
        mesh.vertices = outV;
        mesh.RecalculateBounds();
        hoodedHair = hair;
        untuckedHair = hair.sharedMesh;
        hair.sharedMesh = tuckedHair = mesh;
    }

    static int Bin(Vector3 d) => Mathf.Clamp(Mathf.FloorToInt((Mathf.Atan2(d.x, d.y) / (2f * Mathf.PI) + 0.5f) * BandBins), 0, BandBins - 1);
}
