using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static ProceduralMesh;

// Fishing on an errand outing. A fish to bring back (pez de río, carpa dorada) is no longer picked up from the bank: it
// swims as a dark shape under the water near its spot (FishSwimmer), and the player catches it with a rod and bait from
// the backpack (Showcase: Utensilios). Hold E facing the water to cast further, wait for the float, strike when it goes
// under, then reel: hold E to wind in, let go while the fish pulls; too much tension snaps the line, too little lets it
// go. Bait goes with every bite. Worms are also dug from wet earth on the banks.
public static class FishingTuning
{
    public const string RodId = ShowcaseTuning.RodId, BaitId = ShowcaseTuning.BaitId;
    public const float CastMinMetres = 3f, CastMaxMetres = 12f, CastChargeSeconds = 1.2f, CastFlightSeconds = 0.6f;
    public const float CastFromWaterMetres = 3.5f;     // how close to water the player must stand to cast
    public const float MoveCancelMetres = 0.8f;
    public const float NoticeRadius = 4.5f;            // a fish this close to the float comes to it
    public const float NoticeMinSeconds = 1f, NoticeMaxSeconds = 4f;
    public const int NibblesMin = 1, NibblesMax = 3;
    public const float NibbleGapSeconds = 1.1f, NibbleDip = 0.05f, BiteDip = 0.25f;
    public const float BiteWindowSeconds = 0.7f, GoldenBiteWindowSeconds = 0.5f;
    public const float ScaredSeconds = 6f;
    public const float FloatDriftShare = 0.3f, FloatDriftMaxMetres = 1.5f;
    // The fight: tension and line wound in, both 0..1.
    public const float StartTension = 0.3f, StartReeled = 0.15f;
    public const float TensionReel = 0.35f, TensionReelPulled = 0.95f, TensionRelax = 0.5f;
    public const float ReelSpeed = 0.16f, GoldenReelSpeed = 0.15f, SlackLossPulled = 0.06f, SlackLoss = 0.03f; // a fair fight gains line each rest
    public const float SlackSeconds = 1.2f, SlackTension = 0.05f;
    public const float PullMinSeconds = 0.6f, PullMaxSeconds = 1.4f, RestMinSeconds = 1f, RestMaxSeconds = 2.5f;
    public const float GoldenPullScale = 1.3f, GoldenRestScale = 0.7f;
    // Fish shapes and how they move.
    public const float FishLength = 0.35f, GoldenFishLength = 0.6f, SwimRadius = 2.2f, SwimSpeed = 0.5f, FishDepth = 0.35f;
    public const float RiseMinSeconds = 6f, RiseMaxSeconds = 12f, RiseSeconds = 1.2f, RiseRingMetres = 0.6f;
    public const float GlintMinSeconds = 4f, GlintMaxSeconds = 7f, GlintSeconds = 0.25f;
    public static readonly Color FishShadow = new Color(0.05f, 0.07f, 0.06f);
    public static readonly Color GoldenScales = new Color(0.55f, 0.38f, 0.08f);
    public static readonly Color GoldenGlint = new Color(1f, 0.75f, 0.2f);
    // Worms: wet earth on the banks.
    public const int WormSpots = 3, WormsMin = 2, WormsMax = 4;
    public const float WormSpotSpacing = 10f, WormSpotFishRange = 25f, WormDigSeconds = 1.5f, WormDigRange = 2f;
    public const float ReelClickSeconds = 0.6f; // one ratchet take while E is held (each take lasts 0.7 s)
    public static readonly Color WetEarth = new Color(0.34f, 0.27f, 0.2f);
    public static readonly Color WormPink = new Color(0.72f, 0.42f, 0.42f);
    // The rod in hand (first person, metres from the eye) and its float.
    public static readonly Vector3 RodHold = new Vector3(0.3f, -0.38f, 0.35f);
    public const float RodLength = 1.6f;
    public const string RodModelPath = "Modelos/cana_pescar";
    public static readonly Color RodWood = new Color(0.45f, 0.3f, 0.16f), RodCork = new Color(0.66f, 0.5f, 0.32f);
    public static readonly Color FloatRed = new Color(0.8f, 0.12f, 0.08f), LineColour = new Color(0.85f, 0.85f, 0.8f);
}

public sealed partial class ArenaBootstrap
{
    enum FishState { None, Charging, Flying, Waiting, Biting, Fighting }

    FishState fishState;
    float fishTimer, fishCharge, fishNextNibble, fishTension, fishReeled, fishSlack, fishPullTimer;
    bool fishPulling;
    int fishNibblesLeft, fishTarget = -1;
    Vector3 fishCastFrom, fishFloatAt, fishFloatStart, fishCastTo;
    GameObject fishRod, fishFloat;
    LineRenderer fishLine;
    readonly Dictionary<int, FishSwimmer> fishSwimmers = new Dictionary<int, FishSwimmer>();
    readonly List<(Vector3 at, GameObject go)> wormSpots = new List<(Vector3, GameObject)>();
    int activeWormSpot = -1;
    float wormDigTime;
    bool fishNeedsRelease;

    public static bool IsFishItem(string itemId) => itemId == "pez_rio" || itemId == "carpa_dorada";

    bool HasRod => BossGear == null || BossGear.CountResource(FishingTuning.RodId) > 0;
    bool HasBait => BossGear == null || BossGear.CountResource(FishingTuning.BaitId) > 0;
    public bool IsFishing => fishState != FishState.None;
    public int FishSwimmerCountForTest => fishSwimmers.Count;
    public int WormSpotCountForTest => wormSpots.Count;

    bool IsOpenWater(Vector3 p)
    {
        var (cx, cz) = Cave.WorldToCell(p.x, p.z);
        var g = ForestMap.At(cx, cz);
        return g == ForestGround.Deep || g == ForestGround.Shallow;
    }

    float WaterY(Vector3 p) => RiverWater.SurfaceY(ForestMap, p.x, p.z);

    // ---------- Setup: fish under the water, worms on the banks ----------

    void SetUpForestFishing()
    {
        ClearForestFishing();
        if (ForestRun == null || ForestMap == null || forestRoot == null) return;
        var fishHomes = new List<Vector3>();
        for (int i = 0; i < ForestRun.Pickups.Count; i++)
        {
            var pk = ForestRun.Pickups[i];
            if (pk.Taken || !IsFishItem(pk.ItemId)) continue;
            var home = FishHome(pk.Position);
            fishHomes.Add(home);
            var swimmer = FishSwimmer.Create(this, forestRoot.transform, home, pk.ItemId == "carpa_dorada", ForestMap.Seed * 31 + i);
            fishSwimmers[i] = swimmer;
        }
        if (fishHomes.Count > 0) PlaceWormSpots(fishHomes);
    }

    void ClearForestFishing()
    {
        EndFishing(null);
        foreach (var s in fishSwimmers.Values) if (s) Destroy(s.gameObject);
        fishSwimmers.Clear();
        foreach (var w in wormSpots) if (w.go) Destroy(w.go);
        wormSpots.Clear();
        activeWormSpot = -1;
    }

    // The water beside a fish's bank spot: one step into the river, a metre past its edge.
    Vector3 FishHome((int X, int Z) spot)
    {
        var (wx, wz) = Cave.CellToWorld(spot.X, spot.Z);
        var best = new Vector3(wx, 0f, wz);
        float bestDepth = -1f;
        for (int dz = -2; dz <= 2; dz++)
            for (int dx = -2; dx <= 2; dx++)
            {
                var g = ForestMap.At(spot.X + dx, spot.Z + dz);
                if (g != ForestGround.Deep && g != ForestGround.Shallow) continue;
                var (cx, cz) = Cave.CellToWorld(spot.X + dx, spot.Z + dz);
                float d = RiverWater.DepthAt(ForestMap, cx, cz) - 0.15f * (Mathf.Abs(dx) + Mathf.Abs(dz));
                if (d > bestDepth) { bestDepth = d; best = new Vector3(cx, 0f, cz); }
            }
        return best;
    }

    void PlaceWormSpots(List<Vector3> fishHomes)
    {
        var rng = new System.Random(ForestMap.Seed ^ 0x5EED);
        var nav = Cave;
        var candidates = new List<Vector3>();
        for (int z = 1; z < nav.Height - 1; z++)
            for (int x = 1; x < nav.Width - 1; x++)
            {
                var g = ForestMap.At(x, z);
                if (!nav.Walkable(x, z) || g == ForestGround.Bridge || g == ForestGround.Shallow || g == ForestGround.Building) continue;
                bool bank = false;
                for (int d = 0; d < 4 && !bank; d++)
                {
                    var n = ForestMap.At(x + (d == 0 ? 1 : d == 1 ? -1 : 0), z + (d == 2 ? 1 : d == 3 ? -1 : 0));
                    bank = n == ForestGround.Deep || n == ForestGround.Shallow;
                }
                if (!bank) continue;
                var (wx, wz) = nav.CellToWorld(x, z);
                var p = new Vector3(wx, 0f, wz);
                bool nearFish = false;
                foreach (var f in fishHomes)
                {
                    float d = FlatDistance(p, f);
                    if (d < 3f) { nearFish = false; break; } // not on top of a fish's own bank
                    if (d <= FishingTuning.WormSpotFishRange) nearFish = true;
                }
                if (nearFish) candidates.Add(p);
            }
        for (int n = 0; n < FishingTuning.WormSpots && candidates.Count > 0; n++)
        {
            int pick = rng.Next(candidates.Count);
            var p = candidates[pick];
            candidates.RemoveAll(c => FlatDistance(c, p) < FishingTuning.WormSpotSpacing);
            wormSpots.Add((p, BuildWormSpot(OnGround(p), rng)));
        }
    }

    GameObject BuildWormSpot(Vector3 at, System.Random rng)
    {
        var root = new GameObject("TierraHumeda");
        root.transform.SetParent(forestRoot.transform, false);
        root.transform.position = at;
        foreach (var field in FindObjectsByType<GreeneryField>()) field.ClearGroundAround(at, 0.9f);
        Init();
        var earth = MaterialFor(FishingTuning.WetEarth, 0f, Color.black, false, Furniture.Dirt, 0.18f);
        var worm = MaterialFor(FishingTuning.WormPink, 0f, Color.black, false, null, 0.6f);
        // Several overlapping flat blobs give the turned earth a ragged edge instead of a clean disc.
        for (int i = 0; i < 10; i++)
        {
            var patch = Part(root.transform, sphere, earth, "Removida");
            float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = i == 0 ? 0f : 0.15f + (float)rng.NextDouble() * 0.3f;
            float size = i == 0 ? 0.6f : 0.18f + (float)rng.NextDouble() * 0.25f;
            patch.localPosition = new Vector3(Mathf.Cos(a) * r, -0.012f - (float)rng.NextDouble() * 0.01f, Mathf.Sin(a) * r);
            patch.localScale = new Vector3(size, 0.07f, size * (0.6f + (float)rng.NextDouble() * 0.3f));
            patch.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        }
        for (int i = 0; i < 18; i++)
        {
            var clod = Part(root.transform, sphere, earth, "Terron");
            float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = 0.05f + (float)rng.NextDouble() * 0.45f;
            clod.localPosition = new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r * 0.8f);
            float sx = 0.03f + (float)rng.NextDouble() * 0.06f;
            clod.localScale = new Vector3(sx, sx * 0.7f, sx * 0.9f);
            clod.localRotation = Quaternion.Euler((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 360f, 0f);
        }
        for (int i = 0; i < 3; i++)
        {
            var bit = Part(root.transform, cylinder, worm, "Lombriz");
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            bit.localPosition = new Vector3(Mathf.Cos(a) * 0.18f, 0.05f, Mathf.Sin(a) * 0.18f);
            bit.localScale = new Vector3(0.015f, 0.045f, 0.015f);
            bit.localRotation = Quaternion.Euler(70f + (float)rng.NextDouble() * 30f, (float)rng.NextDouble() * 360f, 0f);
        }
        return root;
    }

    static Transform Part(Transform parent, Mesh mesh, Material mat, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    // ---------- Worms ----------

    int NearestWormSpot()
    {
        if (!Player) return -1;
        int best = -1;
        float bestD = FishingTuning.WormDigRange;
        for (int i = 0; i < wormSpots.Count; i++)
        {
            float d = FlatDistance(Player.transform.position, wormSpots[i].at);
            if (d <= bestD) { bestD = d; best = i; }
        }
        return best;
    }

    // Hold E on wet earth: a handful of worms. True while it has E.
    bool UpdateWormDigging(Keyboard k)
    {
        int near = activeWormSpot >= 0 ? activeWormSpot : NearestWormSpot();
        if (near < 0) { activeWormSpot = -1; return false; }
        if (!k.eKey.isPressed || fishNeedsRelease || Player.Current != ArenaPlayer.Action.Idle || InForestCombatAlert)
        {
            activeWormSpot = -1;
            wormDigTime = 0f;
            return true;
        }
        activeWormSpot = near;
        wormDigTime += Time.deltaTime;
        if (wormDigTime < FishingTuning.WormDigSeconds) return true;
        var spot = wormSpots[near];
        int worms = Random.Range(FishingTuning.WormsMin, FishingTuning.WormsMax + 1);
        int carried = BossGear != null ? BossGear.AddResource(FishingTuning.BaitId, worms, Rarity.Common) : worms;
        GameAudio.Play(Snd.Pickup);
        Floating(OnGround(spot.at, 0.6f), Loc.T($"+{carried} lombrices", $"+{carried} worms"), ForestGameTuning.PickupBarColor);
        Note(carried > 0 ? $"Cavaste: {carried} lombrices (carnada)" : "La mochila está llena: no caben las lombrices");
        if (spot.go) Destroy(spot.go);
        wormSpots.RemoveAt(near);
        activeWormSpot = -1;
        wormDigTime = 0f;
        fishNeedsRelease = true;
        return true;
    }

    // ---------- Fishing ----------

    // Facing water close enough to cast: where the forward line first meets water within the longest cast.
    bool FacingWater(out Vector3 waterAt)
    {
        waterAt = default;
        if (ForestMap == null || !Player || !Player.View) return false;
        var fwd = Player.View.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) return false;
        fwd.Normalize();
        var p = Player.transform.position;
        for (float d = 0.5f; d <= FishingTuning.CastFromWaterMetres; d += 0.25f)
            if (IsOpenWater(p + fwd * d)) { waterAt = p + fwd * d; return true; }
        return false;
    }

    string FishingPrompt()
    {
        if (!InForestOuting || IsFishing || !FacingWater(out _)) return null;
        if (NearestWormSpot() >= 0) return null;
        if (!HasRod) return Loc.T("Necesitas una caña de pescar (tienda del gremio: Utensilios)", "You need a fishing rod (guild shop: Tools)");
        if (!HasBait) return Loc.T("Necesitas carnada: lombrices (tienda o tierra húmeda de la orilla)", "You need bait: worms (shop or damp soil on the shore)");
        if (InForestCombatAlert) return Loc.T("En alerta: no puedes pescar", "In combat: cannot fish");
        return Loc.T("Mantén E para lanzar la caña (más tiempo, más lejos)", "Hold E to cast the line (longer = farther)");
    }

    string WormPrompt() => NearestWormSpot() >= 0 && activeWormSpot < 0 ? Loc.T("Mantén E para cavar lombrices", "Hold E to dig worms") : null;

    // Starts a cast (or digs worms) when nothing else near wants E. True when it took E this frame.
    bool TryStartFishingOrDigging(Keyboard k)
    {
        if (!k.eKey.isPressed) fishNeedsRelease = false;
        if (UpdateWormDigging(k)) return true;
        if (fishNeedsRelease || !k.eKey.wasPressedThisFrame || !FacingWater(out _)) return false;
        if (!HasRod || !HasBait || InForestCombatAlert || Player.Current != ArenaPlayer.Action.Idle) return false;
        fishState = FishState.Charging;
        fishCharge = 0f;
        fishCastFrom = Player.transform.position;
        Player.Sheath.PutAway();
        ShowRod(true);
        return true;
    }

    // The cast under way. True while fishing has E.
    bool UpdateFishing(Keyboard k)
    {
        if (fishState == FishState.None) return false;
        if (!Player || !Player.Alive || Player.Sheath.Current != Sheath.State.Sheathed || Player.Current != ArenaPlayer.Action.Idle)
        { EndFishing("Guardas la caña"); return false; }
        if (FlatDistance(Player.transform.position, fishCastFrom) > FishingTuning.MoveCancelMetres)
        { EndFishing(fishState == FishState.Fighting ? "Te moviste: el pez se soltó" : "Recoges la caña"); return false; }
        if (InForestCombatAlert)
        { EndFishing("¡Enemigos! Guardas la caña"); return false; }

        float dt = Time.deltaTime;
        switch (fishState)
        {
            case FishState.Charging:
                fishCharge = Mathf.Clamp01(fishCharge + dt / FishingTuning.CastChargeSeconds);
                if (!k.eKey.isPressed) Cast();
                break;
            case FishState.Flying:
            {
                fishTimer += dt;
                float t = Mathf.Clamp01(fishTimer / FishingTuning.CastFlightSeconds);
                var flat = Vector3.Lerp(fishFloatStart, fishCastTo, t);
                float y = Mathf.Lerp(fishFloatStart.y, WaterY(fishCastTo), t) + Mathf.Sin(t * Mathf.PI) * 2.5f;
                fishFloatAt = new Vector3(flat.x, y, flat.z);
                if (t >= 1f)
                {
                    fishFloatAt = new Vector3(fishCastTo.x, WaterY(fishCastTo), fishCastTo.z);
                    fishState = FishState.Waiting;
                    fishTimer = 0f;
                    fishTarget = -1;
                    GameAudio.PlayAt(Snd.Splash, fishFloatAt, 0.6f);
                    SpawnRing(fishFloatAt, 0.35f);
                }
                break;
            }
            case FishState.Waiting:
                UpdateWaiting(k, dt);
                break;
            case FishState.Biting:
                fishTimer += dt;
                if (k.eKey.wasPressedThisFrame) StartFight();
                else if (fishTimer >= BiteWindow) LoseFish("Tarde: el pez se llevó la carnada", baitGone: true);
                break;
            case FishState.Fighting:
                UpdateFight(k, dt);
                break;
        }
        UpdateRodAndLine();
        return fishState != FishState.None;
    }

    float BiteWindow => fishTarget >= 0 && fishSwimmers.TryGetValue(fishTarget, out var s) && s && s.Golden
        ? FishingTuning.GoldenBiteWindowSeconds : FishingTuning.BiteWindowSeconds;

    void Cast()
    {
        var fwd = Player.View.transform.forward;
        fwd.y = 0f;
        fwd.Normalize();
        float dist = Mathf.Lerp(FishingTuning.CastMinMetres, FishingTuning.CastMaxMetres, fishCharge);
        var from = Player.transform.position;
        Vector3? landing = null;
        for (float d = dist; d >= 0.5f; d -= 0.25f)
            if (IsOpenWater(from + fwd * d)) { landing = from + fwd * d; break; }
        if (!landing.HasValue) { EndFishing("El corcho cayó en tierra"); return; }
        fishCastTo = landing.Value;
        fishFloatStart = RodTip();
        fishFloatAt = fishFloatStart;
        fishState = FishState.Flying;
        fishTimer = 0f;
        GameAudio.Play(Snd.Swing);
    }

    void UpdateWaiting(Keyboard k, float dt)
    {
        fishTimer += dt;
        // The float drifts a little with the current.
        var flow = RiverWater.FlowAt(ForestMap, fishFloatAt.x, fishFloatAt.z) * FishingTuning.FloatDriftShare;
        var next = fishFloatAt + new Vector3(flow.x, 0f, flow.y) * dt;
        if (IsOpenWater(next) && FlatDistance(next, fishCastTo) <= FishingTuning.FloatDriftMaxMetres) fishFloatAt = next;
        fishFloatAt.y = WaterY(fishFloatAt);

        if (k.eKey.wasPressedThisFrame)
        {
            if (fishTarget >= 0 && fishSwimmers.TryGetValue(fishTarget, out var near) && near && near.AtFloat)
            {
                near.Scare(FishingTuning.ScaredSeconds);
                EndFishing("Demasiado pronto: el pez se asustó");
            }
            else EndFishing("Recoges la caña");
            return;
        }

        if (fishTarget < 0)
        {
            // The nearest fish that is not scared notices the float.
            float best = FishingTuning.NoticeRadius;
            foreach (var kv in fishSwimmers)
            {
                if (!kv.Value || kv.Value.Scared || ForestRun.Pickups[kv.Key].Taken) continue;
                float d = FlatDistance(kv.Value.transform.position, fishFloatAt);
                if (d < best) { best = d; fishTarget = kv.Key; }
            }
            if (fishTarget >= 0)
            {
                fishTimer = 0f;
                fishNextNibble = Random.Range(FishingTuning.NoticeMinSeconds, FishingTuning.NoticeMaxSeconds);
                fishNibblesLeft = Random.Range(FishingTuning.NibblesMin, FishingTuning.NibblesMax + 1);
            }
            return;
        }

        var fish = fishSwimmers.TryGetValue(fishTarget, out var f) ? f : null;
        if (!fish) { fishTarget = -1; return; }
        fish.Approach(fishFloatAt);
        if (!fish.AtFloat || fishTimer < fishNextNibble) return;
        if (fishNibblesLeft > 0)
        {
            fishNibblesLeft--;
            fishNextNibble = fishTimer + FishingTuning.NibbleGapSeconds * Random.Range(0.7f, 1.3f);
            floatDip = FishingTuning.NibbleDip;
            GameAudio.PlayAt(Snd.Splash, fishFloatAt, 0.25f, 1.4f);
            SpawnRing(fishFloatAt, 0.15f);
            return;
        }
        fishState = FishState.Biting;
        fishTimer = 0f;
        floatDip = FishingTuning.BiteDip;
        GameAudio.PlayAt(Snd.Splash, fishFloatAt, 1f, 0.85f);
        SpawnRing(fishFloatAt, 0.5f);
    }

    float floatDip, nextReelClick;

    void StartFight()
    {
        fishState = FishState.Fighting;
        fishTension = FishingTuning.StartTension;
        fishReeled = FishingTuning.StartReeled;
        fishSlack = 0f;
        fishPulling = true;
        fishPullTimer = Random.Range(FishingTuning.PullMinSeconds, FishingTuning.PullMaxSeconds);
        UseBait();
        Note("¡Picó! Mantén E para recoger, suelta cuando tire");
    }

    void UpdateFight(Keyboard k, float dt)
    {
        var fish = fishSwimmers.TryGetValue(fishTarget, out var f) ? f : null;
        if (!fish) { EndFishing(null); return; }
        bool golden = fish.Golden;
        fishPullTimer -= dt;
        if (fishPullTimer <= 0f)
        {
            fishPulling = !fishPulling;
            fishPullTimer = fishPulling
                ? Random.Range(FishingTuning.PullMinSeconds, FishingTuning.PullMaxSeconds) * (golden ? FishingTuning.GoldenPullScale : 1f)
                : Random.Range(FishingTuning.RestMinSeconds, FishingTuning.RestMaxSeconds) * (golden ? FishingTuning.GoldenRestScale : 1f);
        }
        bool reeling = k.eKey.isPressed;
        if (reeling && Time.time >= nextReelClick)
        {
            GameAudio.PlayAt(Snd.Reel, RodTip(), 0.45f);
            nextReelClick = Time.time + FishingTuning.ReelClickSeconds;
        }
        float pullScale = golden ? FishingTuning.GoldenPullScale : 1f;
        if (reeling)
        {
            fishTension += (fishPulling ? FishingTuning.TensionReelPulled * pullScale : FishingTuning.TensionReel) * dt;
            if (!fishPulling) fishReeled += (golden ? FishingTuning.GoldenReelSpeed : FishingTuning.ReelSpeed) * dt;
        }
        else
        {
            fishTension -= FishingTuning.TensionRelax * dt;
            fishReeled -= (fishPulling ? FishingTuning.SlackLossPulled : FishingTuning.SlackLoss) * dt;
        }
        fishTension = Mathf.Clamp01(fishTension + (fishPulling ? 0.08f * dt : 0f));
        fishSlack = fishTension <= FishingTuning.SlackTension ? fishSlack + dt : 0f;

        // The fish runs between the float and the bank as the line comes in.
        var bank = new Vector3(fishCastFrom.x, 0f, fishCastFrom.z);
        var pos = Vector3.Lerp(fishCastTo, bank, fishReeled * 0.85f);
        if (fishPulling) pos += new Vector3(Mathf.Sin(Time.time * 7f), 0f, Mathf.Cos(Time.time * 5f)) * 0.3f;
        if (IsOpenWater(pos)) fishFloatAt = new Vector3(pos.x, WaterY(pos) - 0.05f, pos.z);
        fish.Hook(fishFloatAt);
        floatDip = FishingTuning.BiteDip;

        if (fishTension >= 1f) { LoseFish("¡Se cortó el sedal!", baitGone: false); return; }
        if (fishSlack >= FishingTuning.SlackSeconds || fishReeled <= 0f) { LoseFish("El sedal se aflojó y el pez se soltó", baitGone: false); return; }
        if (fishReeled >= 1f) CatchFish();
    }

    void CatchFish()
    {
        int index = fishTarget;
        if (fishSwimmers.TryGetValue(index, out var s) && s) Destroy(s.gameObject);
        fishSwimmers.Remove(index);
        fishState = FishState.None;
        GameAudio.PlayAt(Snd.Splash, fishFloatAt, 0.9f, 1.1f);
        CompleteForestPickup(index);
        EndFishing(null);
        fishNeedsRelease = true;
    }

    void LoseFish(string why, bool baitGone)
    {
        if (baitGone) UseBait();
        if (fishSwimmers.TryGetValue(fishTarget, out var s) && s) s.Scare(FishingTuning.ScaredSeconds);
        EndFishing(why);
    }

    void UseBait()
    {
        if (BossGear != null) BossGear.RemoveResourceUnits(FishingTuning.BaitId, 1);
    }

    void EndFishing(string why)
    {
        if (fishTarget >= 0 && fishSwimmers.TryGetValue(fishTarget, out var s) && s) s.Release();
        fishState = FishState.None;
        fishTarget = -1;
        floatDip = 0f;
        ShowRod(false);
        if (!string.IsNullOrEmpty(why)) { Note(why); Debug.Log($"[pesca] {why}"); }
        fishNeedsRelease = true;
    }

    // ---------- Rod, float and line ----------

    void ShowRod(bool on)
    {
        if (!on)
        {
            if (fishRod) Destroy(fishRod);
            if (fishFloat) Destroy(fishFloat);
            fishRod = fishFloat = null;
            fishLine = null;
            return;
        }
        if (fishRod || !Player || !Player.View) return;
        Init();
        fishRod = new GameObject("CanaDePescar");
        fishRod.transform.SetParent(Player.View.transform, false);
        fishRod.transform.localPosition = FishingTuning.RodHold;
        fishRod.transform.localRotation = Quaternion.Euler(RodPitch, -8f, 0f);
        if (!BuildRodFromModel()) BuildRodByCode();
        var tip = new GameObject("Punta").transform;
        tip.SetParent(fishRod.transform, false);
        tip.localPosition = new Vector3(0f, 0f, FishingTuning.RodLength);

        fishFloat = new GameObject("Corcho");
        fishFloat.transform.SetParent(forestRoot ? forestRoot.transform : null, false);
        var red = MaterialFor(FishingTuning.FloatRed, 0f, Color.black, false, null, 0.5f);
        var white = MaterialFor(Color.white, 0f, Color.black, false, null, 0.5f);
        var top = Part(fishFloat.transform, sphere, red, "Arriba");
        top.localScale = new Vector3(0.06f, 0.05f, 0.06f);
        top.localPosition = new Vector3(0f, 0.02f, 0f);
        var bottom = Part(fishFloat.transform, sphere, white, "Abajo");
        bottom.localScale = new Vector3(0.06f, 0.05f, 0.06f);
        bottom.localPosition = new Vector3(0f, -0.015f, 0f);
        fishFloat.SetActive(false);

        fishLine = fishRod.AddComponent<LineRenderer>();
        fishLine.sharedMaterial = MaterialFor(FishingTuning.LineColour, 0f, Color.black, false, null, 0.3f);
        fishLine.widthMultiplier = 0.004f;
        fishLine.positionCount = 12;
        fishLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fishLine.useWorldSpace = true;
    }

    const float RodPitch = -18f; // tip raised over the water

    // The rod modelled in Blender (herramientas/blender/recursos_extra.py, cana_pescar): it stands on its butt along +Y,
    // the held rod points along +Z from the grip. Its materials are rebuilt with MaterialFor (no imported shader in builds).
    bool BuildRodFromModel()
    {
        var model = Resources.Load<GameObject>(FishingTuning.RodModelPath);
        if (!model) return false;
        var go = Instantiate(model);
        float height = 0f;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) height = Mathf.Max(height, r.bounds.max.y - go.transform.position.y);
        if (height <= 0.01f) { Destroy(go); return false; }
        go.name = "Modelo";
        go.transform.SetParent(fishRod.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale *= FishingTuning.RodLength / height;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (!m) continue;
                Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
                float smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.3f;
                mats[i] = MaterialFor(new Color(c.r, c.g, c.b), metal, Color.black, false, m.name.StartsWith("madera") ? Furniture.Grain : null, smooth);
            }
            r.sharedMaterials = mats;
        }
        return true;
    }

    // Fallback while the model is missing: the same rod from primitives.
    void BuildRodByCode()
    {
        var wood = MaterialFor(FishingTuning.RodWood, 0f, Color.black, false, Furniture.Grain, 0.35f);
        var cork = MaterialFor(FishingTuning.RodCork, 0f, Color.black, false, null, 0.2f);
        var iron = MaterialFor(new Color(0.3f, 0.3f, 0.32f), 1f, Color.black, false, null, 0.6f);
        float len = FishingTuning.RodLength;
        // Grip, then the tapering pole in three pieces, a small reel under the grip.
        var grip = Part(fishRod.transform, cylinder, cork, "Mango");
        grip.localPosition = new Vector3(0f, 0f, 0.1f);
        grip.localRotation = Quaternion.Euler(90f, 0f, 0f);
        grip.localScale = new Vector3(0.03f, 0.12f, 0.03f);
        float[] radii = { 0.018f, 0.012f, 0.007f };
        float seg = (len - 0.24f) / radii.Length;
        for (int i = 0; i < radii.Length; i++)
        {
            var pole = Part(fishRod.transform, cylinder, wood, "Vara");
            pole.localPosition = new Vector3(0f, 0f, 0.22f + seg * (i + 0.5f));
            pole.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pole.localScale = new Vector3(radii[i] * 2f, seg * 0.5f, radii[i] * 2f);
        }
        var reel = Part(fishRod.transform, cylinder, iron, "Carrete");
        reel.localPosition = new Vector3(0f, -0.04f, 0.16f);
        reel.localRotation = Quaternion.Euler(0f, 0f, 90f);
        reel.localScale = new Vector3(0.05f, 0.012f, 0.05f);
    }

    Vector3 RodTip()
    {
        if (!fishRod) return Player ? Player.transform.position + Vector3.up : Vector3.zero;
        return fishRod.transform.TransformPoint(new Vector3(0f, 0f, FishingTuning.RodLength));
    }

    void UpdateRodAndLine()
    {
        if (!fishRod) return;
        // The rod bends back while charging and bows toward the fish while fighting.
        float bend = fishState == FishState.Charging ? -25f * fishCharge
            : fishState == FishState.Fighting ? 18f + (fishPulling ? 10f * Mathf.Sin(Time.time * 18f) : 0f) : 0f;
        fishRod.transform.localRotation = Quaternion.Euler(RodPitch - bend, -8f, 0f);

        bool floatOut = fishState is FishState.Flying or FishState.Waiting or FishState.Biting or FishState.Fighting;
        if (fishFloat) fishFloat.SetActive(floatOut);
        if (!floatOut)
        {
            if (fishLine) fishLine.enabled = false;
            return;
        }
        floatDip = Mathf.MoveTowards(floatDip, fishState == FishState.Biting || fishState == FishState.Fighting ? FishingTuning.BiteDip : 0f, Time.deltaTime * 0.3f);
        float bob = fishState == FishState.Waiting ? Mathf.Sin(Time.time * 2.1f) * 0.012f : 0f;
        var floatPos = fishFloatAt + Vector3.up * (bob - floatDip);
        fishFloat.transform.position = floatPos;
        if (!fishLine) return;
        fishLine.enabled = true;
        var tip = RodTip();
        float sag = fishState == FishState.Fighting ? 0.05f * (1f - fishTension) : 0.4f;
        for (int i = 0; i < fishLine.positionCount; i++)
        {
            float t = i / (float)(fishLine.positionCount - 1);
            fishLine.SetPosition(i, Vector3.Lerp(tip, floatPos, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag);
        }
    }

    void SpawnRing(Vector3 at, float size) => RiseRing.Spawn(forestRoot ? forestRoot.transform : null, at, size);

    // ---------- HUD ----------

    void DrawFishingHud(float w, float h, float s)
    {
        if (!InForestOuting) return;
        float labelW = Mathf.Round(CastLabelWidth * s), labelH = Mathf.Round(CastLabelHeight * s);
        float barW = Mathf.Round(CastBarWidth * s), barH = Mathf.Round(CastBarHeight * s);
        float labelY = h * 0.5f + Mathf.Round(CastBarOffsetY * s);
        float barY = labelY + labelH + Mathf.Round(CastLabelGap * s);
        void Label(string text, float y)
        {
            var r = new Rect(w * 0.5f - labelW * 0.5f, y, labelW, labelH);
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, centred);
            GUI.color = UiTheme.TextColor;
            GUI.Label(r, text, centred);
            GUI.color = prev;
        }
        var barRect = new Rect(w * 0.5f - barW * 0.5f, barY, barW, barH);
        const string DigId = "cavar", CastId = "lanzar", TensionId = "tension", ReelId = "sedal";
        if (activeWormSpot >= 0)
        {
            Label(Loc.T("Cavando…", "Digging…"), labelY);
            float f = Mathf.Clamp01(wormDigTime / FishingTuning.WormDigSeconds);
            shownBars[DigId] = f;
            DrawFancyBar(barRect, DigId, f, ForestGameTuning.PickupBarColor, "", ticks: false, isHealth: false);
        }
        else shownBars.Remove(DigId);

        if (fishState == FishState.Charging)
        {
            Label(Loc.T("Lanzando… suelta E", "Casting… release E"), labelY);
            shownBars[CastId] = fishCharge;
            DrawFancyBar(barRect, CastId, fishCharge, ForestGameTuning.PickupBarColor,
                $"{Mathf.Lerp(FishingTuning.CastMinMetres, FishingTuning.CastMaxMetres, fishCharge):0} m", ticks: false, isHealth: false);
        }
        else shownBars.Remove(CastId);

        if (fishState == FishState.Waiting)
            Label(fishTarget >= 0 ? Loc.T("Algo se acerca… espera que se hunda", "Something approaches… wait for the bobber to sink") : Loc.T("Esperando que piquen… (E: recoger)", "Waiting for a bite… (E: reel in)"), labelY);
        else if (fishState == FishState.Biting)
            Label(Loc.T("¡PICA! Pulsa E", "BITE! Press E"), labelY);

        if (fishState == FishState.Fighting)
        {
            Label(fishPulling ? Loc.T("¡Tira! Suelta E", "Pulling! Release E") : Loc.T("Mantén E para recoger", "Hold E to reel in"), labelY);
            Color tensionColour = fishTension > 0.8f ? new Color(0.9f, 0.25f, 0.2f) : fishTension < 0.15f ? new Color(0.9f, 0.75f, 0.3f) : new Color(0.35f, 0.75f, 0.4f);
            shownBars[TensionId] = fishTension;
            DrawFancyBar(barRect, TensionId, fishTension, tensionColour, Loc.T("Tensión", "Tension"), ticks: false, isHealth: false);
            var reelRect = new Rect(barRect.x, barRect.yMax + Mathf.Round(6f * s), barRect.width, barRect.height);
            shownBars[ReelId] = fishReeled;
            DrawFancyBar(reelRect, ReelId, fishReeled, new Color(0.35f, 0.55f, 0.85f), Loc.T("Sedal recogido", "Line reeled"), ticks: false, isHealth: false);
        }
        else { shownBars.Remove(TensionId); shownBars.Remove(ReelId); }
    }

    // ---------- Test hooks ----------

    public bool FacingWaterForTest() => FacingWater(out _);
    public int NearestFishPickupForTest()
    {
        foreach (var kv in fishSwimmers) if (kv.Value && !ForestRun.Pickups[kv.Key].Taken) return kv.Key;
        return -1;
    }
    public Vector3 FishPositionForTest(int pickup) => fishSwimmers.TryGetValue(pickup, out var s) && s ? s.transform.position : Vector3.zero;
    public string FishingStateForTest => fishState.ToString();
    public float FishTensionForTest => fishTension;
    public bool FishPullingForTest => fishPulling;
}

// A fish under the water: a dark shape wandering near its home that comes to a float, and now and then rises (a ring)
// or, if golden, flashes. Opaque, so the water's own colour hides it more the deeper it swims.
public sealed class FishSwimmer : MonoBehaviour
{
    ArenaBootstrap arena;
    Vector3 home, target;
    float nextTarget, nextRise, nextGlint, scaredUntil, glintUntil;
    bool hooked, approaching;
    Vector3 floatAt;
    Transform tail;
    Renderer bodyRenderer;
    Material scales, glint;
    System.Random rng;
    public bool Golden { get; private set; }
    public bool Scared => Time.time < scaredUntil;
    public bool AtFloat => approaching && FlatDistance(transform.position, floatAt) < 0.25f;

    public static FishSwimmer Create(ArenaBootstrap arena, Transform parent, Vector3 home, bool golden, int seed)
    {
        ProceduralMesh.Init();
        var go = new GameObject(golden ? "CarpaDorada" : "Pez");
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<FishSwimmer>();
        s.arena = arena;
        s.home = home;
        s.Golden = golden;
        s.rng = new System.Random(seed);
        float len = golden ? FishingTuning.GoldenFishLength : FishingTuning.FishLength;
        s.scales = golden
            ? ProceduralMesh.MaterialFor(FishingTuning.GoldenScales, 0.6f, Color.black, false, null, 0.7f)
            : ProceduralMesh.MaterialFor(FishingTuning.FishShadow, 0f, Color.black, false, null, 0.3f);
        s.glint = golden ? ProceduralMesh.MaterialFor(FishingTuning.GoldenScales, 0.6f, FishingTuning.GoldenGlint, false, null, 0.8f) : null;
        var body = new GameObject("Cuerpo");
        body.transform.SetParent(go.transform, false);
        body.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.sphere;
        s.bodyRenderer = body.AddComponent<MeshRenderer>();
        s.bodyRenderer.sharedMaterial = s.scales;
        s.bodyRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        body.transform.localScale = new Vector3(len * 0.32f, len * 0.22f, len);
        var tailGo = new GameObject("Cola");
        tailGo.transform.SetParent(go.transform, false);
        tailGo.transform.localPosition = new Vector3(0f, 0f, -len * 0.5f);
        var fin = new GameObject("Aleta");
        fin.transform.SetParent(tailGo.transform, false);
        fin.AddComponent<MeshFilter>().sharedMesh = ProceduralMesh.sphere;
        var finR = fin.AddComponent<MeshRenderer>();
        finR.sharedMaterial = s.scales;
        finR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fin.transform.localPosition = new Vector3(0f, 0f, -len * 0.15f);
        fin.transform.localScale = new Vector3(len * 0.04f, len * 0.26f, len * 0.3f);
        s.tail = tailGo.transform;
        s.transform.position = s.Under(home);
        s.PickTarget();
        s.nextRise = Time.time + s.Range(FishingTuning.RiseMinSeconds, FishingTuning.RiseMaxSeconds);
        s.nextGlint = Time.time + s.Range(FishingTuning.GlintMinSeconds, FishingTuning.GlintMaxSeconds);
        return s;
    }

    float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    static float FlatDistance(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

    Vector3 Under(Vector3 p)
    {
        var map = arena.ForestMap;
        float depth = RiverWater.DepthAt(map, p.x, p.z);
        return new Vector3(p.x, RiverWater.SurfaceY(map, p.x, p.z) - Mathf.Min(FishingTuning.FishDepth, depth * 0.5f), p.z);
    }

    void PickTarget()
    {
        var map = arena.ForestMap;
        for (int tries = 0; tries < 12; tries++)
        {
            float a = Range(0f, Mathf.PI * 2f), r = Range(0.3f, FishingTuning.SwimRadius);
            var p = home + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (RiverWater.DepthAt(map, p.x, p.z) < 0.25f) continue;
            target = p;
            nextTarget = Time.time + Range(2f, 5f);
            return;
        }
        target = home;
        nextTarget = Time.time + 2f;
    }

    public void Approach(Vector3 at) { approaching = true; floatAt = at; }
    public void Hook(Vector3 at) { hooked = true; approaching = true; floatAt = at; }
    public void Release() { hooked = false; approaching = false; }
    public void Scare(float seconds)
    {
        scaredUntil = Time.time + seconds;
        hooked = approaching = false;
        var away = transform.position - floatAt;
        away.y = 0f;
        target = home + (away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward) * FishingTuning.SwimRadius;
        nextTarget = Time.time + 3f;
    }

    void Update()
    {
        if (!arena || arena.ForestMap == null) return;
        Vector3 goal;
        float speed = FishingTuning.SwimSpeed;
        if (hooked) { goal = floatAt; speed *= 4f; }
        else if (approaching && !Scared) { goal = floatAt; speed *= 0.6f; }
        else
        {
            if (Time.time >= nextTarget || FlatDistance(transform.position, target) < 0.2f) PickTarget();
            goal = target;
            if (Scared) speed *= 2.5f;
        }
        var pos = transform.position;
        var want = hooked ? new Vector3(goal.x, goal.y - 0.15f, goal.z) : Under(goal);
        if (approaching && !hooked && FlatDistance(pos, goal) < 0.25f) want = Under(goal) + Vector3.up * 0.15f; // nose up under the float
        var step = Vector3.MoveTowards(pos, want, speed * Time.deltaTime);
        var dir = step - pos;
        dir.y = 0f;
        if (dir.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4f);
        transform.position = step;
        float wag = Mathf.Sin(Time.time * (hooked ? 22f : 9f)) * (hooked ? 35f : 18f);
        if (tail) tail.localRotation = Quaternion.Euler(0f, wag, 0f);

        if (!hooked && Time.time >= nextRise)
        {
            nextRise = Time.time + Range(FishingTuning.RiseMinSeconds, FishingTuning.RiseMaxSeconds);
            var at = transform.position;
            RiseRing.Spawn(transform.parent, new Vector3(at.x, RiverWater.SurfaceY(arena.ForestMap, at.x, at.z), at.z), FishingTuning.RiseRingMetres);
        }
        if (Golden && glint)
        {
            if (Time.time >= nextGlint)
            {
                nextGlint = Time.time + Range(FishingTuning.GlintMinSeconds, FishingTuning.GlintMaxSeconds);
                glintUntil = Time.time + FishingTuning.GlintSeconds;
            }
            bodyRenderer.sharedMaterial = Time.time < glintUntil ? glint : scales;
        }
    }
}

// A ring spreading on the water where something touched it (a fish rising, the float landing), then gone.
public sealed class RiseRing : MonoBehaviour
{
    float born, size;
    Material mat;
    static Mesh ring;

    public static void Spawn(Transform parent, Vector3 at, float size)
    {
        var go = new GameObject("Onda");
        go.transform.SetParent(parent, false);
        go.transform.position = at + Vector3.up * 0.01f;
        var r = go.AddComponent<RiseRing>();
        r.born = Time.time;
        r.size = size;
        r.mat = new Material(CombatFx.Transparent(new Color(0.85f, 0.92f, 0.95f, 0.5f), Color.black));
        go.AddComponent<MeshFilter>().sharedMesh = Ring();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = r.mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.localScale = Vector3.one * 0.1f;
    }

    static Mesh Ring()
    {
        if (ring) return ring;
        const int n = 32;
        var v = new Vector3[n * 2];
        var t = new int[n * 12]; // both faces
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            v[i * 2] = d * 0.9f;
            v[i * 2 + 1] = d;
            int j = (i + 1) % n;
            t[i * 6] = i * 2; t[i * 6 + 1] = j * 2; t[i * 6 + 2] = i * 2 + 1;
            t[i * 6 + 3] = i * 2 + 1; t[i * 6 + 4] = j * 2; t[i * 6 + 5] = j * 2 + 1;
        }
        for (int k = 0; k < n * 6; k += 3) { t[n * 6 + k] = t[k]; t[n * 6 + k + 1] = t[k + 2]; t[n * 6 + k + 2] = t[k + 1]; }
        ring = new Mesh { name = "AnilloOnda", vertices = v, triangles = t };
        ring.RecalculateNormals();
        return ring;
    }

    void Update()
    {
        float t = (Time.time - born) / FishingTuning.RiseSeconds;
        if (t >= 1f) { Destroy(mat); Destroy(gameObject); return; }
        transform.localScale = Vector3.one * Mathf.Lerp(0.1f, size, Mathf.Sqrt(t));
        var c = mat.color;
        c.a = 0.5f * (1f - t);
        mat.color = c;
    }
}
