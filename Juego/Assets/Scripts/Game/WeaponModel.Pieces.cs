using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("AdventurersGuild.Core.Tests")] // WeaponPiecesTests

// Blades and shields assembled from the parts modelled in Blender (herramientas/blender/armas_piezas.py, packed by
// herramientas/armas_unity.py into Resources/Armas). The blueprint seed and the rarity choose the parts, the weapon's numbers
// bend them vertex by vertex (the formulas of piezas.json), and the result is one mesh with one submesh per material, shared by
// every copy of the weapon (WeaponMeshLease). The effects show as glyphs inlaid in the metal and as the colour of the gems.
// What surfaces they get: WeaponModel.Surfaces.cs.
public static partial class WeaponModel
{
    const string PartsFolder = "Armas/";

    internal enum Slot { Metal, Edge, Trim, Leather, Leather2, Wood, Paint, Paint2, Gem, Wire }
    static readonly string[] SlotNames = { "metal", "filo", "adorno", "cuero", "cuero2", "madera", "pintura", "pintura2", "gema", "alambre" }; // the parts' own names

    [Serializable]
    internal sealed class Part
    {
        public string name, file, part, outline;
        public string[] slots, families, types;
        public int rarity, triangles;
        public float length, lengthMin, lengthMax, curveSign, half, gripNominal, centre, width, height, curveZ;
        public bool oneEdge;
        public float[] stretch, stretchX, hand, min, max;
        [NonSerialized] public Mesh Mesh;
        public bool Has(Slot s) => Array.IndexOf(slots, SlotNames[(int)s]) >= 0;
    }

    [Serializable]
    sealed class PartList { public List<Part> pieces; }

    static Dictionary<string, Part> parts;
    static bool partsIncomplete; // the list or a mesh was missing at load: not parsed again on every call
    const string ProbePart = "kashira"; // a part whose mesh, once loaded, shows the meshes are still in memory
    static readonly Dictionary<string, List<Part>> partsOf = new Dictionary<string, List<Part>>(); // by file

    internal static IEnumerable<Part> AllParts() { LoadParts(); return parts.Values; }

    static void LoadParts()
    {
        if (parts != null && (partsIncomplete || (parts.TryGetValue(ProbePart, out var probe) && probe.Mesh))) return;
        parts = new Dictionary<string, Part>();
        partsOf.Clear();
        var listAsset = Resources.Load<TextAsset>(PartsFolder + "piezas");
        var pieces = listAsset ? JsonUtility.FromJson<PartList>(listAsset.text)?.pieces : null;
        if (pieces == null)
        {
            partsIncomplete = true;
            Debug.LogWarning($"WeaponModel: Resources/{PartsFolder}piezas is missing; swords, daggers and shields are left without a model.");
            return;
        }
        foreach (var p in pieces)
        {
            parts[p.name] = p;
            if (!partsOf.TryGetValue(p.file, out var list)) partsOf[p.file] = list = new List<Part>();
            list.Add(p);
        }
        foreach (string file in partsOf.Keys)
            foreach (var mesh in Resources.LoadAll<Mesh>(PartsFolder + file))
                if (parts.TryGetValue(mesh.name, out var p)) p.Mesh = mesh;
        partsIncomplete = !(parts.TryGetValue(ProbePart, out var loaded) && loaded.Mesh);
        if (partsIncomplete) Debug.LogWarning($"WeaponModel: weapon part meshes are missing under Resources/{PartsFolder}; pieces without a mesh are left out.");
    }

    // ---------- What a weapon is made of ----------

    const float UnderGuard = 0.0095f;       // m from the blade's base to where the grip starts (Blender's BAJO)
    const float RapierGripScale = 0.88f, DaggerGripScale = 0.8f; // whole hilt, of a sword's: 33 mm of grip across
    const float MinBladeWidth = 0.85f, MaxBladeWidth = 1.2f;     // of the part's own, from the narrowest to the widest roll
    const float MinPommel = 0.92f, MaxPommel = 1.15f;
    const float MaxSpan = 0.3f;             // m of a sword's guard: the old bar went to 0.35, the parts are drawn for less
    const float MinSqueeze = 0.2f;          // a stretch is never shrunk to less than this share of itself
    const float MinGripLength = 0.09f;      // m, for a weapon whose numbers leave it out
    const float MaxGripPart = 0.34f;        // m: the longest grip the parts are drawn for
    const int EpicParts = (int)Rarity.Epic; // Legendary and Mythic use the Epic parts, with their own metal and glow

    internal sealed class Choice
    {
        public Part Blade, Guard, Grip, Pommel;                             // blades
        public Part Front, Back, Rim, Crest, Boss, Figure, Strap, ArmStrap; // shields
        public bool Quartered;
        public int Paint, Paint2, Trim, Leather, Stone; // rolls into the palettes of WeaponModel.Surfaces.cs
        public float Scale = 1;                         // the hilt's
    }

    static float GripLengthOf(Weapon w) => Mathf.Max(MinGripLength, w.GripLength);

    static Choice Choose(Weapon w)
    {
        LoadParts();
        var rng = new System.Random(unchecked(w.BlueprintSeed * 397 ^ ((int)w.Family + 1) * 7919)); // never the generator's own sequence
        int rarity = Mathf.Min((int)w.Rarity, EpicParts);
        var c = new Choice { Trim = rng.Next(1000), Leather = rng.Next(1000), Stone = rng.Next(1000) };
        if (w.Family == WeaponFamily.Shield) ChooseShield(w, c, rng, rarity);
        else ChooseBlade(w, c, rng, rarity);
        return c;
    }

    // One of the file's parts the weapon may use; forced: only those of the highest rarity there is. style splits them in three
    // groups, so that the generator's shape numbers (guard and pommel style) still tell one weapon from another.
    static Part Pick(string file, WeaponFamily family, int rarity, bool forced, System.Random rng, int style, Predicate<Part> also = null)
    {
        int roll = rng.Next(1 << 20); // always one roll, whatever the list
        var fit = partsOf[file].FindAll(p => p.rarity <= rarity && Array.IndexOf(p.families, family.ToString()) >= 0 && (also == null || also(p)));
        if (forced)
        {
            int best = 0;
            foreach (var p in fit) best = Mathf.Max(best, p.rarity);
            fit.RemoveAll(p => p.rarity < best);
        }
        var group = new List<Part>();
        if (style >= 0)
            for (int i = 0; i < fit.Count; i++)
                if (i % 3 == style % 3) group.Add(fit[i]);
        if (group.Count == 0) group = fit;
        return group.Count > 0 ? group[roll % group.Count] : null;
    }

    static void ChooseBlade(Weapon w, Choice c, System.Random rng, int rarity)
    {
        bool rapier = w.Family == WeaponFamily.Rapier, either = rng.Next(2) == 0;
        c.Scale = rapier ? RapierGripScale : w.Family == WeaponFamily.Dagger ? DaggerGripScale : 1f;
        bool guard = rarity >= 2 || (rarity == 1 && either), pommel = rarity >= 2 || (rarity == 1 && !either);
        int bladeSeed = rng.Next();
        Part Blade(Predicate<Part> also, bool forced) => Pick("hojas", w.Family, rarity, forced, new System.Random(bladeSeed), -1, also);
        bool Fits(Part p) => p.lengthMin <= w.Length && w.Length <= p.lengthMax;
        bool Typed(Part p) => Fits(p) && Array.IndexOf(p.types, w.Type.ToString()) >= 0;
        // A curved sword wants a single edge; where its rarity has none it stays straight (two-edged blades do not bend).
        if (w.Family == WeaponFamily.Sword && w.Curve > 0) c.Blade = Blade(p => p.oneEdge && Fits(p), false);
        c.Blade = c.Blade ?? Blade(Typed, rarity >= 3) ?? Blade(Fits, rarity >= 3) ?? Blade(null, false);
        // A rapier's hilt is what its shape says: 0 cup, 1 rings (the third one, shells, has no part of its own: either).
        if (rapier && w.HeadShape < 2) c.Guard = Pick("guardas", w.Family, rarity, false, rng, -1, p => p.name == (w.HeadShape == 0 ? "guarda_cazoleta" : "guarda_lazos"));
        c.Guard = c.Guard ?? Pick("guardas", w.Family, rarity, guard && !rapier, rng, rapier ? -1 : w.HeadShape);
        float grip = Mathf.Min(GripLengthOf(w) / c.Scale, MaxGripPart);
        c.Grip = Pick("punos", w.Family, rarity, rarity >= 3, rng, -1, p => p.lengthMin <= grip && grip <= p.lengthMax) ?? Pick("punos", w.Family, rarity, false, rng, -1);
        c.Pommel = Pick("pomos", w.Family, rarity, pommel, rng, w.PommelShape);
    }

    const float SmallBuckler = 0.5f;    // m across: under this a round shield is the small buckler's outline
    const float NarrowShield = 0.62f;   // width over height under which a shield may be a kite
    const double KiteChance = 0.5, PlainPaintChance = 0.6, CrestChance = 0.6, MetalBucklerChance = 0.35, PlankChance = 0.3, BarChance = 0.5;

    static void ChooseShield(Weapon w, Choice c, System.Random rng, int rarity)
    {
        double outlineRoll = rng.NextDouble(), paintRoll = rng.NextDouble(), crestRoll = rng.NextDouble(), frontRoll = rng.NextDouble(), strapRoll = rng.NextDouble();
        int second = rng.Next(1, Painted.Length), figureRoll = rng.Next(1000);
        bool disc = w.HeadShape == 0;
        string o = disc ? (w.Length < SmallBuckler ? "rodela" : "redondo") : w.Width < w.Length * NarrowShield && outlineRoll < KiteChance ? "kite" : w.HeadShape == 1 ? "heater" : "torre";
        bool metal = o == "rodela" && rarity >= 1 && frontRoll < MetalBucklerChance;
        c.Front = parts[o + (metal ? "_metal" : rarity == 0 || (rarity == 1 && frontRoll > 1 - PlankChance) ? "_madera" : "_pintado")];
        c.Back = parts[o + "_dorso"];
        c.Rim = parts[o + (rarity >= 3 || (rarity == 2 && w.PommelShape > 0) ? "_borde_ancho" : w.PommelShape == 0 ? "_borde_cuero" : "_borde_metal")];
        if (rarity >= 3 && crestRoll < CrestChance) c.Crest = parts[o + "_remates"];
        // An emblem (Detail) in the middle of the board, or a boss.
        if (w.Detail > 0 && rarity >= 1 && !disc)
        {
            var figures = partsOf["escudos"].FindAll(p => p.part == "figura");
            c.Figure = figures[figureRoll % figures.Count];
        }
        else c.Boss = parts[rarity >= 3 ? "umbo_flor" : rarity >= 1 && (metal || w.Detail % 2 == 1) ? "umbo_pincho" : "umbo_bola"];
        bool bar = disc || o == "torre" || (rarity == 0 && strapRoll < BarChance);
        c.Strap = parts[bar ? "asa_mango" : "asa_mano"];
        if (!bar) c.ArmStrap = parts["correa_brazo"];
        c.Paint = Mathf.Clamp((int)(w.Tip * Painted.Length), 0, Painted.Length - 1);
        c.Quartered = paintRoll > PlainPaintChance;
        c.Paint2 = c.Quartered ? (c.Paint + second) % Painted.Length : c.Paint;
    }

    // ---------- Assembly ----------

    internal sealed class Assembled
    {
        public string Key;
        public int Uses;
        public Choice Choice;
        public Mesh Mesh;
        public Mesh Shadow;
        public Slot[] Slots;
        public BladeLine Line;
        public float GripTop, GripBottom;             // y of the grip itself
        public List<(int first, int count)> Ranges;   // vertices of each part, in order (the tests look for gaps)
    }

    // A blade's outline by height: what a scabbard is cut to.
    internal sealed class BladeLine
    {
        public const int Steps = 32;
        public float Length, Curve, Thick;            // Curve: how far aside the point is; Thick: half of it
        public readonly float[] Lo = new float[Steps + 1], Hi = new float[Steps + 1]; // x, from the base to the point
        public float LoAt(float y) => At(Lo, y);
        public float HiAt(float y) => At(Hi, y);
        float At(float[] a, float y)
        {
            float f = Mathf.Clamp01(y / Length) * Steps;
            int i = Mathf.Min((int)f, Steps - 1);
            return Mathf.Lerp(a[i], a[i + 1], f - i);
        }
    }

    static readonly Dictionary<string, Assembled> assembled = new Dictionary<string, Assembled>();

    static Assembled Find(Weapon w)
    {
        // Quantised to a tenth of a millimetre: two copies of one weapon always share their meshes.
        var key = new System.Text.StringBuilder().Append((int)w.Family).Append('|').Append(w.BlueprintSeed).Append('|').Append((int)w.Rarity).Append('|').Append((int)w.Type);
        foreach (float f in new[] { w.Length, w.Width, w.Curve, w.Tip, w.HeadSize, w.GripLength, w.PommelSize }) key.Append('|').Append(Mathf.RoundToInt(f * 10000));
        key.Append('|').Append(w.HeadShape).Append('|').Append(w.PommelShape).Append('|').Append(w.Detail);
        foreach (var e in w.Effects) key.Append('|').Append(e.type);
        string k = key.ToString();
        if (assembled.TryGetValue(k, out var a) && a.Mesh && a.Shadow) return a;
        a = w.Family == WeaponFamily.Shield ? AssembleShield(w) : AssembleBlade(w);
        a.Key = k;
        return assembled[k] = a;
    }

    internal static void Release(Assembled a)
    {
        if (a == null || --a.Uses > 0) return;
        if (assembled.TryGetValue(a.Key, out var now) && now == a) assembled.Remove(a.Key);
        if (a.Mesh) UnityEngine.Object.Destroy(a.Mesh);
        if (a.Shadow) UnityEngine.Object.Destroy(a.Shadow);
    }

    delegate void Bend(ref Vector3 p, ref Vector3 n);

    // Vertices of the parts as they are bent into place, and triangles per slot.
    sealed class Assembly
    {
        public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
        public readonly List<Vector4> T = new List<Vector4>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly SortedDictionary<Slot, List<int>> Tris = new SortedDictionary<Slot, List<int>>();
        public readonly List<(int first, int count)> Ranges = new List<(int, int)>();

        public List<int> Of(Slot s) => Tris.TryGetValue(s, out var list) ? list : Tris[s] = new List<int>();

        public void Add(Vector3 p, Vector3 n, Vector4 t, Vector2 u) { V.Add(p); N.Add(n); T.Add(t); U.Add(u); }

        // gem: the palette cell of the part's stones.
        public void Put(Part p, int gem, Bend bend, Func<Slot, Slot> slotOf = null)
        {
            if (!p.Mesh) return; // its mesh did not load: the weapon goes without this piece
            int first = V.Count;
            var v = p.Mesh.vertices;
            var n = p.Mesh.normals;
            var t = p.Mesh.tangents;
            var u = p.Mesh.uv;
            bool hasN = n.Length == v.Length, hasT = t.Length == v.Length, hasU = u.Length == v.Length;
            for (int i = 0; i < v.Length; i++)
            {
                var normal = hasN ? n[i] : Vector3.up;
                bend(ref v[i], ref normal);
                Add(v[i], Unit(normal), hasT ? t[i] : new Vector4(1, 0, 0, 1), hasU ? u[i] : Vector2.zero);
            }
            for (int s = 0; s < p.slots.Length; s++)
            {
                var slot = (Slot)Array.IndexOf(SlotNames, p.slots[s]);
                if (slotOf != null) slot = slotOf(slot);
                var into = Of(slot);
                var tris = p.Mesh.GetTriangles(s);
                if (slot == Slot.Wood) // the scans of Terceros/Edificios have their grain across: a quarter turn
                    foreach (int i in new HashSet<int>(tris))
                    {
                        U[first + i] = new Vector2(U[first + i].y, -U[first + i].x);
                        Vector3 b = Vector3.Cross(N[first + i], T[first + i]) * T[first + i].w;
                        T[first + i] = new Vector4(b.x, b.y, b.z, T[first + i].w);
                    }
                foreach (int i in tris)
                {
                    into.Add(first + i);
                    if (slot == Slot.Gem) U[first + i] = Cell(gem);
                }
            }
            Ranges.Add((first, v.Length));
        }

        public (Mesh, Slot[]) Build(string name)
        {
            var mesh = new Mesh { name = name, subMeshCount = Tris.Count };
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetTangents(T);
            mesh.SetUVs(0, U);
            var slots = new Slot[Tris.Count];
            int s = 0;
            foreach (var pair in Tris)
            {
                slots[s] = pair.Key;
                mesh.SetTriangles(pair.Value, s++, false);
            }
            mesh.RecalculateBounds();
            return (mesh, slots);
        }

        // Single-submesh positions+normals mesh across all opaque slots for the shadow pass.
        public Mesh BuildShadow(string name)
        {
            int total = 0;
            foreach (var pair in Tris) total += pair.Value.Count;
            var all = new List<int>(total);
            foreach (var pair in Tris) all.AddRange(pair.Value);
            var mesh = new Mesh { name = name, subMeshCount = 1 };
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetTriangles(all, 0, false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    static Assembled FinishAssembly(Assembly a, Choice c, string name, BladeLine line = null, float gripTop = 0f, float gripBottom = 0f)
    {
        var (mesh, slots) = a.Build(name);
        return new Assembled
        {
            Choice = c,
            Mesh = mesh,
            Shadow = a.BuildShadow(name + " Sombra"),
            Slots = slots,
            Line = line,
            GripTop = gripTop,
            GripBottom = gripBottom,
            Ranges = a.Ranges,
        };
    }

    // Vector3.normalized gives zero for the small cross products of small triangles; a part's degenerate corners have none at all.
    static Vector3 Unit(Vector3 v) => v.sqrMagnitude > 0 ? v / v.magnitude : Vector3.back;

    static float Ramp(float v, float a, float b) => Mathf.Clamp01((v - a) / (b - a));

    // A stretch (from, to) made longer by `by`, or shorter but never squeezed past nothing.
    readonly struct Stretch
    {
        readonly float from, to, by;
        public Stretch(float[] range, float by)
        {
            bool has = range != null && range.Length == 2;
            from = has ? range[0] : 0;
            to = has ? range[1] : 1;
            this.by = has ? Mathf.Max(by, (MinSqueeze - 1) * (to - from)) : 0;
        }
        public float Up(float v) => Ramp(v, from, to) * by;             // what is over the stretch moves up
        public float Down(float v) => (1 - Ramp(v, from, to)) * by;     // what is under it moves down
        public float Slope(float v) => v > from && v < to ? 1 + by / (to - from) : 1;
    }

    static Assembled AssembleBlade(Weapon w)
    {
        var c = Choose(w);
        var a = new Assembly();
        float k = c.Scale, length = w.Length, grip = GripLengthOf(w);
        // The generator's own ranges (Core/Weapon.cs) onto what the parts allow.
        var (wide, big) = w.Family switch
        {
            WeaponFamily.Sword => (Mathf.InverseLerp(0.05f, 0.12f, w.Width), Mathf.InverseLerp(0.03f, 0.06f, w.PommelSize)),
            WeaponFamily.Katana => (Mathf.InverseLerp(0.03f, 0.042f, w.Width), Mathf.InverseLerp(0.018f, 0.026f, w.PommelSize)),
            WeaponFamily.Rapier => (Mathf.InverseLerp(0.018f, 0.028f, w.Width), Mathf.InverseLerp(0.028f, 0.042f, w.PommelSize)),
            _ => (Mathf.InverseLerp(0.03f, 0.055f, w.Width), Mathf.InverseLerp(0.018f, 0.03f, w.PommelSize)),
        };
        float width = Mathf.Lerp(MinBladeWidth, MaxBladeWidth, wide), pommel = Mathf.Lerp(MinPommel, MaxPommel, big);

        // Stones take the effects in order: the blade's own, the guard's, the pommel's, the grip's.
        int effects = w.Effects.Count, shown = 0;
        int Stone(Part p) => !p.Has(Slot.Gem) ? 0 : effects > 0 ? EffectCell(w, shown++ % effects) : StoneCell(c.Stone);

        Part b = c.Blade, g = c.Guard, h = c.Grip, o = c.Pommel;
        var tall = new Stretch(b.stretch, length - b.length);
        float curve = b.oneEdge ? w.Curve * b.curveSign : 0;
        a.Put(b, Stone(b), (ref Vector3 p, ref Vector3 n) =>
        {
            n.y /= tall.Slope(p.y);
            n.x /= width;
            p.y += tall.Up(p.y);
            float t = Mathf.Max(p.y, 0) / length;
            p.x = p.x * width + curve * t * t;
            n.y -= n.x * 2 * curve * t / length;
        });
        if (b.Has(Slot.Gem) && effects > 1) shown = ColourByHeight(a, w, effects);
        var line = LineOf(a, length);
        line.Curve = curve;

        var span = new Stretch(g.stretchX, Mathf.Min(w.HeadSize, MaxSpan) / 2 / k - g.half);
        var bow = new Stretch(g.stretch, grip / k - g.gripNominal);
        a.Put(g, Stone(g), (ref Vector3 p, ref Vector3 n) =>
        {
            float x = Mathf.Abs(p.x);
            n.x /= span.Slope(x);
            n.y /= bow.Slope(p.y);
            p = new Vector3(p.x + Mathf.Sign(p.x) * span.Up(x), p.y - bow.Down(p.y), p.z) * k;
        });
        int pommelStone = Stone(o); // before the grip's: the pommel's is the one in sight
        var held = new Stretch(h.stretch, grip / k - h.length);
        a.Put(h, Stone(h), (ref Vector3 p, ref Vector3 n) =>
        {
            n.y /= held.Slope(p.y);
            p = new Vector3(p.x, p.y - held.Down(p.y) - UnderGuard, p.z) * k;
        });
        a.Put(o, pommelStone, (ref Vector3 p, ref Vector3 n) =>
        {
            if (p.y <= PommelCollar) p *= pommel; // its collar stays the grip's size
            p *= k;
            p.y -= UnderGuard * k + grip;
        });

        // What the stones do not show is inlaid in the blade: every effect on a plain one, the rest on a jewelled one.
        int from = b.Has(Slot.Gem) ? Mathf.Min(shown, effects) : 0;
        for (int i = from; i < effects; i++)
        {
            float y = length * Mathf.Lerp(GlyphFrom, GlyphTo, (i - from + 1f) / (effects - from + 1f));
            for (int attempt = 0; attempt < GlyphAttempts; attempt++, y = Mathf.Min(y + length * GlyphNudge, length * GlyphTo)) // up past a hollow
            {
                float lo = line.LoAt(y), hi = line.HiAt(y), size = Mathf.Min(GlyphSize, (hi - lo) * GlyphOfWidth) * Mathf.Pow(GlyphShrink, attempt);
                if (Inlay(a, a.Ranges[0], new Vector2((lo + hi) / 2, y), size, w.Effects[i].type, EffectCell(w, i), true)) break;
            }
        }
        return FinishAssembly(a, c, "Arma " + b.name, line, -UnderGuard * k, -UnderGuard * k - grip);
    }

    const float PommelCollar = -0.004f; // m: the pommel's part over this goes into the grip

    static BladeLine LineOf(Assembly a, float length)
    {
        const int steps = BladeLine.Steps;
        var line = new BladeLine { Length = length };
        for (int i = 0; i <= steps; i++) { line.Lo[i] = float.MaxValue; line.Hi[i] = float.MinValue; }
        foreach (var tris in a.Tris.Values)
            for (int t = 0; t < tris.Count; t++)
            {
                Vector3 p = a.V[tris[t]], q = a.V[tris[t % 3 == 2 ? t - 2 : t + 1]];
                line.Thick = Mathf.Max(line.Thick, Mathf.Abs(p.z));
                if (p.y > q.y) (p, q) = (q, p);
                int last = Mathf.Min(steps, Mathf.FloorToInt(q.y / length * steps));
                for (int i = Mathf.Max(0, Mathf.CeilToInt(p.y / length * steps)); i <= last; i++)
                {
                    float x = q.y - p.y < 1e-6f ? p.x : Mathf.Lerp(p.x, q.x, (i * length / steps - p.y) / (q.y - p.y));
                    line.Lo[i] = Mathf.Min(line.Lo[i], x);
                    line.Hi[i] = Mathf.Max(line.Hi[i], x);
                }
            }
        if (line.Lo[steps] > line.Hi[steps]) line.Lo[steps] = line.Hi[steps] = (line.Lo[steps - 1] + line.Hi[steps - 1]) / 2; // no edge through the very point
        return line;
    }

    const float SamePoint = 20000f; // 1/m: points this near are one when stones are told apart

    // A jewelled blade's stones, loose runes from guard to point, share the effects out by height. Returns how many it shows.
    static int ColourByHeight(Assembly a, Weapon w, int effects)
    {
        var tris = a.Of(Slot.Gem);
        var root = new Dictionary<Vector3Int, Vector3Int>(); // by place, so that split vertices keep a stone whole
        Vector3Int RootOf(int i)
        {
            var p = Vector3Int.RoundToInt(a.V[i] * SamePoint);
            if (!root.ContainsKey(p)) root[p] = p;
            while (root[p] != p) p = root[p] = root[root[p]];
            return p;
        }
        for (int t = 0; t < tris.Count; t += 3)
        {
            root[RootOf(tris[t + 1])] = RootOf(tris[t]);
            root[RootOf(tris[t + 2])] = RootOf(tris[t]);
        }
        var heights = new Dictionary<Vector3Int, (float sum, int count)>();
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (int i in tris)
        {
            var r = RootOf(i);
            heights.TryGetValue(r, out var had);
            heights[r] = (had.sum + a.V[i].y, had.count + 1);
            lo = Mathf.Min(lo, a.V[i].y);
            hi = Mathf.Max(hi, a.V[i].y);
        }
        int seen = 0;
        foreach (int i in tris)
        {
            var (sum, count) = heights[RootOf(i)];
            int e = heights.Count < effects ? 0 : Mathf.Clamp((int)((sum / count - lo) / (hi - lo) * effects), 0, effects - 1);
            a.U[i] = Cell(EffectCell(w, e));
            seen |= 1 << e;
        }
        int first = 0;
        while (first < effects && (seen & 1 << first) != 0) first++;
        return first;
    }

    // ---------- Shields ----------

    const float BossRadius = 0.06f;   // m of HeadSize at which the boss and the figure are their own size
    const float MinBoss = 0.8f, MaxBoss = 1.15f;
    const float StrapAside = 0.16f;   // m from the board's middle to the hand strap
    const float StrapToArm = 0.18f;   // m from the hand strap to the forearm's
    const float StrapFromRim = 0.085f; // m the hand strap keeps from the rim
    const float TowerHandUp = 0.17f;  // of its height over the middle: where a tower shield's guard is held, so that it can be seen over
    const float BoardBelow = 0.55f;   // m: a tall board is lifted so that no more of it hangs under the origin

    static float LiftOf(Weapon w) => Mathf.Max(0, w.Length / 2 - BoardBelow);

    // How a board is bent (the edges back toward the bearer, z = cx x² + cy y²), its scale over the part and where its middle is.
    static (float cx, float cy, Vector2 scale, float middle) BoardOf(Weapon w, Choice c)
    {
        float cx = w.Curve / (w.Width * w.Width / 4);
        var scale = new Vector2(w.Width / c.Front.width, w.Length / c.Front.height);
        return (cx, cx * c.Front.curveZ, scale, c.Front.centre * scale.y);
    }

    static Assembled AssembleShield(Weapon w)
    {
        var c = Choose(w);
        var a = new Assembly();
        var (cx, cy, scale, middle) = BoardOf(w, c);
        float lift = LiftOf(w);
        void Round(ref Vector3 p, ref Vector3 n)
        {
            n.x -= n.z * 2 * cx * p.x;
            n.y -= n.z * 2 * cy * p.y;
            p.z += cx * p.x * p.x + cy * p.y * p.y;
            p.y += lift;
        }
        void Board(ref Vector3 p, ref Vector3 n)
        {
            p = new Vector3(p.x * scale.x, p.y * scale.y, p.z);
            n = new Vector3(n.x / scale.x, n.y / scale.y, n.z);
            Round(ref p, ref n);
        }
        // The figure and the boss keep their shape: one scale for both axes, less on a narrow board.
        float own = Mathf.Clamp(w.HeadSize / BossRadius, MinBoss, MaxBoss) * Mathf.Min(1, Mathf.Min(scale.x, scale.y));
        void Middle(ref Vector3 p, ref Vector3 n)
        {
            p = new Vector3(p.x * own, p.y * own + middle, p.z);
            Round(ref p, ref n);
        }
        int effects = w.Effects.Count, shown = 0;
        int Stone(Part p) => !p.Has(Slot.Gem) ? 0 : effects > 0 ? EffectCell(w, shown++ % effects) : StoneCell(c.Stone);

        a.Put(c.Front, 0, Board, s => s == Slot.Paint2 && !c.Quartered ? Slot.Paint : s);
        a.Put(c.Back, 0, Board);
        a.Put(c.Rim, 0, Board);
        if (c.Boss != null) a.Put(c.Boss, Stone(c.Boss), Middle);
        if (c.Figure != null) a.Put(c.Figure, 0, Middle);
        if (c.Crest != null) a.Put(c.Crest, Stone(c.Crest), Board);
        // The effects are inlaid round the rim's face, about the top: a pointed board's foot is too narrow.
        for (int i = 0; i < effects; i++)
        {
            float angle = Mathf.PI / 2 + RimArc * Mathf.Deg2Rad * ((i + 0.5f) / effects - 0.5f);
            for (int attempt = 0; attempt < GlyphAttempts; attempt++, angle += RimNudge * Mathf.Deg2Rad) // a corner of the rim has no room
                if (RimAt(a, a.Ranges[2], new Vector2(0, lift + middle), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), out var at, out float band)
                    && Inlay(a, a.Ranges[2], at, Mathf.Min(RimGlyph, band * RimGlyphOfBand) * Mathf.Pow(GlyphShrink, attempt), w.Effects[i].type, EffectCell(w, i), false)) break;
        }
        return FinishAssembly(a, c, "Escudo " + c.Front.name);
    }

    // Where the hand takes the board, on its bent middle surface (model space): beside the middle behind a raised guard (the
    // forearm across the board), under it when the arm hangs (the forearm up the board). ShieldBar behind it is the bar.
    public static Vector3 ShieldHand(Weapon w, bool carry) => ShieldHand(w, Find(w).Choice, carry);

    // Whether the forearm goes through a strap of its own: a guard then lays it across the board.
    public static bool HasArmStrap(Weapon w) => Find(w).Choice.ArmStrap != null;

    public static string OutlineOf(Weapon w) => Find(w).Choice.Front.outline;

    public static float ShieldBar(Weapon w) => Find(w).Choice.Strap.hand[2];

    static Vector3 ShieldHand(Weapon w, Choice c, bool carry)
    {
        var (cx, cy, _, middle) = BoardOf(w, c);
        float aside = c.ArmStrap == null ? 0 : -Mathf.Max(0, Mathf.Min(StrapAside, (carry ? w.Length : w.Width) / 2 - StrapFromRim));
        float x = carry ? 0 : aside, y = carry ? middle + aside : middle + (c.Front.outline == "torre" ? TowerHandUp * w.Length : 0);
        return new Vector3(x, y + LiftOf(w), cx * x * x + cy * y * y);
    }

    // A shield's straps, the hand's and after it the forearm's, each flat and round its own middle until ShieldStraps bends them
    // to the arm that takes them.
    static void AddStraps(GameObject root, Weapon w, Choice c)
    {
        var a = new Assembly();
        void AsIs(ref Vector3 p, ref Vector3 n) { }
        a.Put(c.Strap, 0, AsIs);
        if (c.ArmStrap != null) a.Put(c.ArmStrap, 0, AsIs);
        var (mesh, slots) = a.Build("Asas");
        var (cx, cy, _, _) = BoardOf(w, c);
        Place(root, StrapsName, mesh, slots, w, c).AddComponent<ShieldStraps>()
            .Init(mesh, a.V.ToArray(), a.N.ToArray(), a.T.ToArray(), a.Ranges[0].count, cx, cy, LiftOf(w), c.Strap.hand[2], ShieldHand(w, c, false), StrapToArm);
    }

    // ---------- Inlays ----------

    const float GlyphSize = 0.03f;              // m: an effect's glyph on a blade at most
    const float GlyphOfWidth = 0.62f;           // of the blade's width at its height
    const float GlyphFrom = 0.1f, GlyphTo = 0.8f; // of the blade, where the glyphs stand
    const float RimGlyph = 0.030f;              // m on a shield's rim
    const float RimGlyphOfBand = 0.9f;
    const float RimArc = 240f, RimNudge = 4f;   // degrees
    const int GlyphAttempts = 10;
    const float GlyphShrink = 0.93f, GlyphNudge = 0.05f; // per attempt
    const float GlyphStroke = 0.14f;            // of the glyph's size: the stroke's width
    const float GlyphStep = 0.25f;              // of the glyph's size: strokes are cut this short to follow the surface
    const float GlyphProud = 0.0004f;           // m over the surface, against z-fighting

    // One glyph per effect (EffectColor's order), in strokes over a box 0.7 wide and 1 tall round 0.
    static readonly Vector2[][][] Glyphs =
    {
        new[] { Strokes(-.3f, -.5f, 0, .5f, .3f, -.5f), Strokes(-.12f, -.5f, 0, -.05f, .12f, -.5f) },
        new[] { Strokes(0, -.5f, 0, .5f), Strokes(-.32f, -.25f, .32f, .25f), Strokes(-.32f, .25f, .32f, -.25f) },
        new[] { Strokes(.22f, .5f, -.22f, .05f, .22f, -.05f, -.22f, -.5f) },
        new[] { Strokes(0, .5f, -.28f, -.15f, 0, -.5f, .28f, -.15f, 0, .5f) },
        new[] { Strokes(-.3f, .5f, .3f, 0, -.3f, -.5f), Strokes(-.3f, 0, .3f, 0) },
        new[] { Strokes(0, -.5f, 0, .5f), Strokes(-.32f, .42f, 0, .1f, .32f, .42f), Strokes(-.25f, .02f, 0, -.22f, .25f, .02f) },
        new[] { Strokes(-.28f, -.5f, -.28f, .5f, .28f, .25f, .28f, -.5f), Strokes(-.28f, 0, .28f, -.15f) },
        new[] { Strokes(0, .5f, .3f, 0, 0, -.5f, -.3f, 0, 0, .5f), Strokes(0, .18f, 0, -.18f) },
    };

    static Vector2[] Strokes(params float[] xy)
    {
        var p = new Vector2[xy.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
        return p;
    }

    // Strokes laid on the surface of one part, on the side facing -z (and on the other), glowing in the effect's colour. False, and
    // nothing laid: it does not fit there.
    static bool Inlay(Assembly a, (int first, int count) part, Vector2 at, float size, int effect, int cell, bool both)
    {
        float half = size * GlyphStroke / 2;
        var spots = new List<Vector3>();
        var normals = new List<Vector3>();
        var tris = new List<int>();
        int first = a.V.Count;
        for (int side = -1; side <= (both ? 1 : -1); side += 2)
        {
            var near = Near(a, part, at, size, side);
            foreach (var stroke in Glyphs[effect % Glyphs.Length])
                for (int s = 0; s + 1 < stroke.Length; s++)
                {
                    Vector2 p = at + stroke[s] * size, q = at + stroke[s + 1] * size, d = (q - p).normalized, across = new Vector2(-d.y, d.x) * half;
                    p -= d * half; // so that the corners of a bent stroke close
                    q += d * half;
                    int cuts = Mathf.Max(1, Mathf.CeilToInt((q - p).magnitude / (size * GlyphStep)));
                    int from = first + spots.Count;
                    for (int i = 0; i <= cuts; i++)
                        for (int e = -1; e <= 1; e += 2)
                        {
                            var m = Vector2.Lerp(p, q, (float)i / cuts) + across * e;
                            if (!SurfaceAt(near, m, side, out float z, out var normal)) return false;
                            spots.Add(new Vector3(m.x, m.y, z + side * GlyphProud));
                            normals.Add(normal);
                        }
                    for (int n = from; n < from + 2 * cuts; n += 2)
                        tris.AddRange(side < 0 ? new[] { n, n + 1, n + 2, n + 1, n + 3, n + 2 } : new[] { n, n + 2, n + 1, n + 1, n + 2, n + 3 });
                }
        }
        for (int i = 0; i < spots.Count; i++) a.Add(spots[i], normals[i], new Vector4(1, 0, 0, 1), Cell(cell));
        a.Of(Slot.Gem).AddRange(tris);
        return true;
    }

    // The part's triangles that face the side, round a place.
    static List<(Vector3 a, Vector3 b, Vector3 c)> Near(Assembly a, (int first, int count) part, Vector2 at, float reach, int side)
    {
        var near = new List<(Vector3, Vector3, Vector3)>();
        foreach (var pair in a.Tris)
        {
            if (pair.Key == Slot.Gem) continue;
            var t = pair.Value;
            for (int i = 0; i < t.Count; i += 3)
            {
                if (t[i] < part.first || t[i] >= part.first + part.count) continue;
                Vector3 p = a.V[t[i]], q = a.V[t[i + 1]], r = a.V[t[i + 2]];
                if (Vector3.Cross(q - p, r - p).z * side <= 0) continue;
                if (Mathf.Min(p.x, Mathf.Min(q.x, r.x)) > at.x + reach || Mathf.Max(p.x, Mathf.Max(q.x, r.x)) < at.x - reach) continue;
                if (Mathf.Min(p.y, Mathf.Min(q.y, r.y)) > at.y + reach || Mathf.Max(p.y, Mathf.Max(q.y, r.y)) < at.y - reach) continue;
                near.Add((p, q, r));
            }
        }
        return near;
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    static bool SurfaceAt(List<(Vector3 a, Vector3 b, Vector3 c)> near, Vector2 at, int side, out float z, out Vector3 normal)
    {
        z = 0;
        normal = new Vector3(0, 0, side);
        bool hit = false;
        foreach (var (p, q, r) in near)
        {
            Vector2 e = q - p, f = r - p, m = at - (Vector2)p;
            float d = Cross(e, f);
            if (Mathf.Abs(d) < 1e-12f) continue;
            float u = Cross(m, f) / d, v = Cross(e, m) / d;
            if (u < -1e-3f || v < -1e-3f || u + v > 1.001f) continue;
            float h = p.z + u * (q.z - p.z) + v * (r.z - p.z);
            if (hit && h * side <= z * side) continue;
            hit = true;
            z = h;
            normal = Unit(Vector3.Cross(q - p, r - p));
        }
        return hit;
    }

    const float RimStep = 0.001f, RimReach = 0.8f; // m

    // The middle and the width of the rim's face along a ray from the board's middle.
    static bool RimAt(Assembly a, (int first, int count) rim, Vector2 from, Vector2 along, out Vector2 at, out float band)
    {
        var near = Near(a, rim, from, RimReach, -1);
        near.RemoveAll(t =>
        {
            float p = Cross(along, (Vector2)t.a - from), q = Cross(along, (Vector2)t.b - from), r = Cross(along, (Vector2)t.c - from);
            return p > 0 && q > 0 && r > 0 || p < 0 && q < 0 && r < 0;
        });
        float first = -1, last = -1;
        for (float d = 0; d < RimReach; d += RimStep)
            if (SurfaceAt(near, from + along * d, -1, out _, out _))
            {
                if (first < 0) first = d;
                last = d;
            }
        at = from + along * (first + last) / 2;
        band = last - first;
        return first >= 0;
    }

    // ---------- Models ----------

    public const string StrapsName = "Asas"; // a shield's child, fitted to the arm that holds it (ShieldStraps)
    public const string ShadowName = "Sombra";

    // The assembled weapon under the root: visible renderer (no shadows), a single-submesh shadow proxy, and shield straps.
    static void Assemble(GameObject root, Weapon w)
    {
        LoadParts();
        if (parts.Count == 0) return; // no parts list: an empty model rather than an exception (LoadParts warned)
        var a = Find(w);
        a.Uses++;
        root.AddComponent<WeaponMeshLease>().Assembled = a;
        Place(root, "Pieza", a.Mesh, a.Slots, w, a.Choice).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        PlaceShadow(root, a.Shadow, MaterialOf(Slot.Metal, w, a.Choice));
        if (w.Family == WeaponFamily.Shield) AddStraps(root, w, a.Choice);
    }

    static GameObject Place(GameObject root, string name, Mesh mesh, Slot[] slots, Weapon w, Choice c)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterials = Array.ConvertAll(slots, s => MaterialOf(s, w, c));
        return go;
    }

    static void PlaceShadow(GameObject root, Mesh shadow, Material material)
    {
        var go = new GameObject(ShadowName, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(root.transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = shadow;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        mr.receiveShadows = false;
        mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    }

    // First-person held weapons cast no shadows; removing Sombra avoids turning a ShadowsOnly proxy visible.
    public static void CastNoShadow(GameObject model)
    {
        if (!model) return;
        var shadow = model.transform.Find(ShadowName);
        if (shadow)
        {
            shadow.gameObject.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(shadow.gameObject);
            else UnityEngine.Object.DestroyImmediate(shadow.gameObject);
        }
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Straps folded flat against the board, out of the way: a shield slung on the back.
    public static void HideStraps(Transform model)
    {
        var straps = model.Find(StrapsName);
        if (straps) straps.gameObject.SetActive(false);
    }
}
