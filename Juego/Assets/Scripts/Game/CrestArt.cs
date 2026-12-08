using System.Collections.Generic;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using UnityEngine;

// Draws a guild's crest (Core/Crest) into textures, once per crest: the atlas its one world material uses (the shield on
// the left half, the banner's cloth on the right) and the pictures the menus show. The figures are distance fields
// (Resources/Escudo/figuras, made by herramientas/escudo/figuras.py), so their edges stay sharp and take outlines and relief.
public static class CrestArt
{
    public const int AtlasWidth = 2048, AtlasHeight = 1024;
    const int Half = AtlasWidth / 2;
    // Shield half: this much of shield space, centred; banner half: the cloth and a little round it.
    const float ShieldSpan = 1.22f, ShieldMidY = (CrestTuning.ShieldTop + CrestTuning.ShieldBottom) / 2f;
    const float ShieldTall = CrestTuning.ShieldTop - CrestTuning.ShieldBottom;
    const float BannerSpanX = 1.06f, BannerSpanY = CrestTuning.BannerLength * 1.03f;
    const float BannerMidY = (CrestTuning.BannerTop + CrestTuning.BannerBottom) / 2f;

    const float ShieldRim = 0.032f, BannerRim = 0.045f; // border line, in shield or banner widths
    const float OutlineWidth = 0.014f;
    const float ShieldRelief = 5f, ClothRelief = 2.2f, WeaveRelief = 0.55f; // how strongly heights bend the normal
    const float BevelWidth = 0.012f;
    const float ShieldGloss = 0.42f, ClothGloss = 0.08f, MetalOfGold = 0.35f;
    const int WeavePixels = 6; // of the atlas, one thread over and one under: some 6 mm of cloth

    // The player's guild; null before any guild was built. The yard outside the guild scene shows it too.
    public static Crest Guild { get; set; }

    // ---------- Colours ----------

    public static Color ColorOf(int index)
    {
        var (r, g, b) = CrestTuning.Palette[Mathf.Clamp(index, 0, CrestTuning.Palette.Length - 1)];
        return new Color32(r, g, b, 255);
    }

    static bool IsMetal(int index) => index <= 1; // gold and silver

    // ---------- Outlines ----------

    static readonly Dictionary<CrestShape, Vector2[]> Outlines = new Dictionary<CrestShape, Vector2[]>();

    // The shield's edge, counter-clockwise from the top left going down, star-shaped round the origin.
    public static Vector2[] Outline(CrestShape shape)
    {
        if (Outlines.TryGetValue(shape, out var found)) return found;
        var right = new List<Vector2>(); // from the top middle clockwise down to the tip
        void To(float x, float y) => right.Add(new Vector2(x, y));
        void Curve(Vector2 c1, Vector2 c2, Vector2 end, int steps = 12)
        {
            var start = right[right.Count - 1];
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1 - t;
                right.Add(u * u * u * start + 3 * u * u * t * c1 + 3 * u * t * t * c2 + t * t * t * end);
            }
        }
        Vector2 P(float x, float y) => new Vector2(x, y);
        switch (shape)
        {
            case CrestShape.French: // straight sides, a small point under
                To(0, 0.55f); To(0.5f, 0.55f); To(0.5f, -0.36f);
                Curve(P(0.5f, -0.46f), P(0.44f, -0.5f), P(0.34f, -0.5f));
                Curve(P(0.16f, -0.5f), P(0.06f, -0.52f), P(0, -0.6f));
                break;
            case CrestShape.Spanish: // half a circle under
                To(0, 0.55f); To(0.5f, 0.55f); To(0.5f, -0.1f);
                Curve(P(0.5f, -0.376f), P(0.276f, -0.6f), P(0, -0.6f), 20);
                break;
            case CrestShape.Swiss: // scalloped top
                To(0, 0.55f);
                Curve(P(0.12f, 0.46f), P(0.28f, 0.44f), P(0.5f, 0.55f));
                Curve(P(0.43f, 0.3f), P(0.5f, 0.1f), P(0.5f, 0.02f));
                Curve(P(0.5f, -0.3f), P(0.24f, -0.48f), P(0, -0.6f), 16);
                break;
            case CrestShape.Kite: // rounded top, long point
                To(0, 0.55f);
                Curve(P(0.28f, 0.55f), P(0.47f, 0.4f), P(0.47f, 0.18f), 16);
                Curve(P(0.47f, -0.12f), P(0.2f, -0.42f), P(0, -0.6f), 16);
                break;
            case CrestShape.Round:
                To(0, 0.5f);
                for (int i = 1; i <= 32; i++)
                    To(0.5f * Mathf.Sin(Mathf.PI * i / 32), 0.5f * Mathf.Cos(Mathf.PI * i / 32));
                break;
            case CrestShape.English: // ears at the top corners
                To(0, 0.5f); To(0.36f, 0.5f);
                Curve(P(0.4f, 0.54f), P(0.45f, 0.56f), P(0.5f, 0.55f), 6);
                Curve(P(0.46f, 0.47f), P(0.46f, 0.42f), P(0.48f, 0.34f), 8);
                To(0.48f, 0f);
                Curve(P(0.48f, -0.3f), P(0.22f, -0.44f), P(0, -0.6f), 16);
                break;
            case CrestShape.Angular: // cut corners
                To(0, 0.55f); To(0.36f, 0.55f); To(0.5f, 0.41f); To(0.5f, -0.22f); To(0, -0.6f);
                break;
            default: // heater
                To(0, 0.55f); To(0.5f, 0.55f); To(0.5f, 0.12f);
                Curve(P(0.5f, -0.22f), P(0.24f, -0.46f), P(0, -0.6f), 20);
                break;
        }
        var all = new List<Vector2>();
        for (int i = right.Count - 1; i >= 0; i--) all.Add(right[i]);                                  // tip up the right side to the top
        for (int i = 1; i < right.Count - 1; i++) all.Add(new Vector2(-right[i].x, right[i].y));       // and down the left one
        return Outlines[shape] = all.ToArray();
    }

    // How far down the cloth hangs at x (-0.5 to 0.5), from 0 at the rod, in banner widths.
    public static float ClothLength(CrestBanner banner, float x)
    {
        const float L = CrestTuning.BannerLength;
        float a = Mathf.Abs(x);
        switch (banner)
        {
            case CrestBanner.Swallowtail: return L - 0.42f * (1 - 2 * a);
            case CrestBanner.Pointed: return L - 0.42f * 2 * a;
            case CrestBanner.Rounded: return L - 0.5f + Mathf.Sqrt(Mathf.Max(0, 0.25f - a * a));
            case CrestBanner.TwoPoints: return L - 0.36f * Mathf.Abs(4 * a - 1);
            case CrestBanner.ThreePoints: return L - 0.32f * Mathf.Abs(Mathf.Repeat(3 * (x + 0.5f), 1) * 2 - 1);
            case CrestBanner.Fringed: return L - FringeLength;
            default: return L;
        }
    }

    public const float FringeLength = 0.13f;

    static Vector2[] ClothOutline(CrestBanner banner)
    {
        const int Steps = 48;
        var p = new List<Vector2> { new Vector2(0.5f, CrestTuning.BannerTop), new Vector2(-0.5f, CrestTuning.BannerTop) };
        for (int i = 0; i <= Steps; i++)
        {
            float x = -0.5f + i / (float)Steps;
            p.Add(new Vector2(x, CrestTuning.BannerTop - ClothLength(banner, x)));
        }
        return p.ToArray();
    }

    // Signed distance to a polygon, positive inside.
    static float Inside(Vector2[] p, float x, float y)
    {
        float best = float.MaxValue;
        bool inside = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
        {
            float ex = p[j].x - p[i].x, ey = p[j].y - p[i].y, wx = x - p[i].x, wy = y - p[i].y;
            float lengthSq = ex * ex + ey * ey;
            float t = lengthSq > 1e-12f ? Mathf.Clamp01((wx * ex + wy * ey) / lengthSq) : 0f;
            float dx = wx - ex * t, dy = wy - ey * t;
            best = Mathf.Min(best, dx * dx + dy * dy);
            if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
        }
        float d = Mathf.Sqrt(best);
        return inside ? d : -d;
    }

    // ---------- Figures ----------

    const int Cell = 256, Columns = 10;
    const float Spread = 24f; // cell pixels either side of an edge (herramientas/escudo/figuras.py)
    static byte[] figures;
    static int figuresWidth, figuresHeight;

    static void LoadFigures()
    {
        if (figures != null) return;
        var asset = Resources.Load<TextAsset>("Escudo/figuras");
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!asset || !t.LoadImage(asset.bytes))
        {
            Debug.LogWarning("Escudo: faltan las figuras (Resources/Escudo/figuras)");
            // Laid out like the real atlas (FigureDistance indexes by column and row); 0 reads as outside every figure.
            int rows = (System.Enum.GetValues(typeof(CrestFigure)).Length + Columns - 1) / Columns;
            figuresWidth = Columns * Cell;
            figuresHeight = rows * Cell;
            figures = new byte[figuresWidth * figuresHeight];
        }
        else
        {
            var raw = t.GetPixelData<byte>(0); // no managed copy of 2560 x 2560 colours
            figuresWidth = t.width;
            figuresHeight = t.height;
            figures = new byte[figuresWidth * figuresHeight];
            int step = raw.Length / figures.Length, grey = step > 1 ? 1 : 0; // grey: the second byte is a colour in RGB, RGBA and ARGB
            for (int i = 0; i < figures.Length; i++) figures[i] = raw[i * step + grey];
        }
        Object.DestroyImmediate(t);
    }

    // Distance inside the figure, in sides of its square; u, v 0 to 1 over the square, v up.
    static float FigureDistance(CrestFigure figure, float u, float v)
    {
        int index = (int)figure, col = index % Columns, row = index / Columns;
        float px = Mathf.Clamp(u, 0, 1) * (Cell - 1), py = Mathf.Clamp(v, 0, 1) * (Cell - 1);
        int x0 = Mathf.Min((int)px, Cell - 2), y0 = Mathf.Min((int)py, Cell - 2);
        float tx = px - x0, ty = py - y0;
        int bx = col * Cell + x0, by = figuresHeight - (row + 1) * Cell + y0; // PNG rows run down, pixels run up
        if (by < 0) return -1;
        int a = by * figuresWidth + bx;
        float bottom = figures[a] + (figures[a + 1] - figures[a]) * tx;
        float top = figures[a + figuresWidth] + (figures[a + figuresWidth + 1] - figures[a + figuresWidth]) * tx;
        return (bottom + (top - bottom) * ty - 127.5f) / 127.5f * Spread / Cell;
    }

    // ---------- Painting ----------

    struct Picture { public Color32[] Pixels; public int Width, Height; }

    struct Ink
    {
        public float R, G, B;
        public void Set(Color c) { R = c.r; G = c.g; B = c.b; }
        public void Over(Color c, float a) { R += (c.r - R) * a; G += (c.g - G) * a; B += (c.b - B) * a; }
    }

    // Everything of a crest a pixel needs, read once.
    sealed class Painter
    {
        public readonly Crest C;
        readonly Color field, second, figure, border, outline;
        readonly bool outlined, metalFigure, metalBorder;
        readonly CrestBox[] boxes;
        readonly Vector2[] edge;
        readonly Picture picture;
        readonly bool hasPicture, drawsFigure;
        readonly float rim, top, bottom;
        public readonly bool Cloth;

        public Painter(Crest c, bool cloth, bool figures = true)
        {
            LoadFigures();
            C = c;
            Cloth = cloth;
            field = ColorOf(c.FieldColor);
            second = ColorOf(c.SecondColor);
            figure = ColorOf(c.FigureColor);
            border = ColorOf(c.BorderColor);
            int line = CrestRules.OutlineColor(c);
            outlined = line >= 0;
            outline = ColorOf(Mathf.Max(0, line));
            metalFigure = IsMetal(c.FigureColor);
            metalBorder = IsMetal(c.BorderColor);
            boxes = CrestRules.Boxes(c, cloth);
            edge = cloth ? ClothOutline(c.Banner) : Outline(c.Shape);
            rim = cloth ? BannerRim : ShieldRim;
            top = cloth ? CrestTuning.BannerTop : CrestTuning.ShieldTop;
            bottom = cloth ? CrestTuning.BannerBottom : CrestTuning.ShieldBottom;
            drawsFigure = figures;
            hasPicture = figures && c.HasImage && CrestImages.TryPixels(c.ImageFile, out picture.Pixels, out picture.Width, out picture.Height);
        }

        public float Edge(float x, float y) => Inside(edge, x, y);

        Color Field(float x, float y, float e)
        {
            // A whole-field picture covers the shield; on the banner, a square of its width, the field above and below.
            if (hasPicture && C.Image == CrestImage.WholeField && !(Cloth && Mathf.Abs(y) > 0.5f))
                return Cloth ? Sample(x + 0.5f, y + 0.5f) : Sample(x / ShieldTall + 0.5f, (y - ShieldMidY) / ShieldTall + 0.5f);
            return CrestRules.IsSecond(C.Field, x, y, e, top, bottom) ? second : field;
        }

        Color Sample(float u, float v)
        {
            float px = Mathf.Clamp01(u) * (picture.Width - 1), py = Mathf.Clamp01(v) * (picture.Height - 1);
            int x0 = Mathf.Min((int)px, Mathf.Max(0, picture.Width - 2)), y0 = Mathf.Min((int)py, Mathf.Max(0, picture.Height - 2));
            int x1 = Mathf.Min(x0 + 1, picture.Width - 1), y1 = Mathf.Min(y0 + 1, picture.Height - 1);
            float tx = px - x0, ty = py - y0;
            Color a = picture.Pixels[y0 * picture.Width + x0], b = picture.Pixels[y0 * picture.Width + x1];
            Color c = picture.Pixels[y1 * picture.Width + x0], d = picture.Pixels[y1 * picture.Width + x1];
            var top = new Color(a.r + (b.r - a.r) * tx, a.g + (b.g - a.g) * tx, a.b + (b.b - a.b) * tx, a.a + (b.a - a.a) * tx);
            var low = new Color(c.r + (d.r - c.r) * tx, c.g + (d.g - c.g) * tx, c.b + (d.b - c.b) * tx, c.a + (d.a - c.a) * tx);
            return new Color(top.r + (low.r - top.r) * ty, top.g + (low.g - top.g) * ty, top.b + (low.b - top.b) * ty, top.a + (low.a - top.a) * ty);
        }

        // px: pixels per unit of shield space. Returns the colour; height 0..1 and metal 0..1 for the relief and gloss.
        public Ink At(float x, float y, float px, out float height, out float metal, out float e)
        {
            e = Edge(x, y);
            var ink = new Ink();
            // The field's divisions have no distance: four samples to a pixel.
            float o = 0.25f / px;
            Color f1 = Field(x - o, y - 0.5f * o, e), f2 = Field(x + 0.5f * o, y - o, e), f3 = Field(x + o, y + 0.5f * o, e), f4 = Field(x - 0.5f * o, y + o, e);
            ink.R = (f1.r + f2.r + f3.r + f4.r) * 0.25f;
            ink.G = (f1.g + f2.g + f3.g + f4.g) * 0.25f;
            ink.B = (f1.b + f2.b + f3.b + f4.b) * 0.25f;
            if (C.Field == CrestField.Bordure && !(hasPicture && C.Image == CrestImage.WholeField))
            {
                ink.Set(second);
                ink.Over(field, Mathf.Clamp01((e - CrestTuning.BordureWidth) * px + 0.5f));
            }
            height = 0;
            metal = 0;
            float bevel = Mathf.Max(BevelWidth, 1.5f / px);
            if (drawsFigure)
                foreach (var box in boxes)
                {
                    float u = (x - box.X) / box.Side + 0.5f, v = (y - box.Y) / box.Side + 0.5f;
                    if (u < -0.1f || u > 1.1f || v < -0.1f || v > 1.1f) continue;
                    if (hasPicture)
                    {
                        if (C.Image == CrestImage.WholeField) break;
                        float dx = x - box.X, dy = y - box.Y, disc = box.Side * 0.5f - Mathf.Sqrt(dx * dx + dy * dy);
                        float ring = box.Side * 0.045f;
                        if (disc <= -1 / px) continue;
                        ink.Over(figure, Mathf.Clamp01(disc * px + 0.5f));
                        float inner = disc - ring;
                        if (inner > -1 / px)
                        {
                            float s = 1 - 2 * 0.045f; // the picture fills what the ring leaves
                            var c = Sample((u - 0.5f) / s + 0.5f, (v - 0.5f) / s + 0.5f);
                            ink.Over(c, Mathf.Clamp01(inner * px + 0.5f) * c.a);
                        }
                        height = Mathf.Max(height, Mathf.Clamp01(disc / bevel) * (1 - 0.5f * Mathf.Clamp01(inner / bevel)));
                        continue;
                    }
                    float d = FigureDistance(C.Figure, u, v) * box.Side;
                    if (outlined) ink.Over(outline, Mathf.Clamp01((d + OutlineWidth) * px + 0.5f));
                    float a = Mathf.Clamp01(d * px + 0.5f);
                    ink.Over(figure, a);
                    height = Mathf.Max(height, Mathf.Clamp01((d + (outlined ? OutlineWidth : 0)) / bevel));
                    if (metalFigure) metal = Mathf.Max(metal, a);
                }
            float b = Mathf.Clamp01((rim - e) * px + 0.5f);
            if (b > 0)
            {
                ink.Over(border, b);
                if (metalBorder) metal = Mathf.Max(metal, b); else metal *= 1 - b;
                height = Mathf.Max(height * (1 - b), Mathf.Clamp01((rim - e) / bevel));
            }
            return ink;
        }
    }

    // ---------- World material ----------

    sealed class World { public Material Material; public Texture2D Base, StoneBase, Normal, Mask; }
    static readonly Dictionary<string, World> Worlds = new Dictionary<string, World>();
    static readonly Dictionary<(string key, Color32 tint), Material> StoneMaterials = new Dictionary<(string, Color32), Material>();
    static readonly List<string> WorldsByUse = new List<string>(); // least recently asked for first
    // Crests kept drawn (four 2048x1024 textures each); the crest editor draws one per change. Ones still on a renderer stay.
    const int MaxWorlds = 6;

    // The one material of a crest. Its textures die with the play session (domain reload is off): redrawn when they did.
    public static Material MaterialOf(Crest crest) => WorldOf(crest).Material;

    // Carved-stone crest plaque material: monochrome luminance and bevel relief of the crest texture tinted with the guild's stone colour.
    public static Material StoneMaterialOf(Crest crest, Color stoneColor)
    {
        var w = WorldOf(crest);
        var key = (crest.Key(), (Color32)stoneColor);
        if (StoneMaterials.TryGetValue(key, out var mat) && mat && mat.GetTexture("_BaseMap") == w.StoneBase) return mat;
        Release(mat);
        mat = new Material(ProceduralMesh.MaterialFor(stoneColor, 0, Color.black, false, null, StonePlaqueSmoothness))
        {
            name = "Escudo piedra",
            color = stoneColor,
        };
        mat.SetTexture("_BaseMap", w.StoneBase);
        mat.SetTexture("_BumpMap", w.Normal);
        mat.SetFloat("_BumpScale", StonePlaqueBumpScale);
        mat.EnableKeyword("_NORMALMAP");
        return StoneMaterials[key] = mat;
    }

    const float StonePlaqueSmoothness = 0.12f;
    const float StonePlaqueBumpScale = 1.6f;

    static World WorldOf(Crest crest)
    {
        string key = crest.Key();
        WorldsByUse.Remove(key);
        WorldsByUse.Add(key);
        if (Worlds.TryGetValue(key, out var w) && w.Material && w.Base && w.StoneBase && w.Normal && w.Mask) return w;
        if (w != null) Release(w);
        if (Worlds.Count >= MaxWorlds) EvictUnused(key);
        return Worlds[key] = Draw(crest);
    }

    // Drops the least recently used crests no renderer shows (inactive ones count), with their stone materials.
    static void EvictUnused(string keep)
    {
        var shown = new HashSet<Material>();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            foreach (var m in r.sharedMaterials)
                if (m) shown.Add(m);
        var stoneKeys = new List<(string, Color32)>(StoneMaterials.Keys);
        for (int i = 0; i < WorldsByUse.Count && Worlds.Count >= MaxWorlds; i++)
        {
            string key = WorldsByUse[i];
            if (key == keep || !Worlds.TryGetValue(key, out var w)) continue;
            var stones = stoneKeys.FindAll(k => k.Item1 == key);
            if (shown.Contains(w.Material) || stones.Exists(k => shown.Contains(StoneMaterials[k]))) continue;
            foreach (var k in stones) { Release(StoneMaterials[k]); StoneMaterials.Remove(k); }
            Release(w);
            Worlds.Remove(key);
            WorldsByUse.RemoveAt(i--);
        }
    }

    static void Release(World w)
    {
        Release(w.Material);
        Release(w.Base);
        Release(w.StoneBase);
        Release(w.Normal);
        Release(w.Mask);
    }

    static void Release(Object o)
    {
        if (!o) return;
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }

    // Where a point of the shield, or of the cloth, is in the atlas.
    public static Vector2 ShieldUv(Vector2 p) => new Vector2((p.x / ShieldSpan + 0.5f) * 0.5f, (p.y - ShieldMidY) / ShieldSpan + 0.5f);
    public static Vector2 BannerUv(Vector2 p) => new Vector2(0.5f + (p.x / BannerSpanX + 0.5f) * 0.5f, (p.y - BannerMidY) / BannerSpanY + 0.5f);
    // A patch of the border's colour with the weave on it, for loops and fringe.
    public static Vector2 ThreadUv(float along) => BannerUv(new Vector2(0.5f - BannerRim * 0.5f, Mathf.Lerp(-0.2f, 0.4f, along)));

    static World Draw(Crest crest)
    {
        var shield = new Painter(crest, false);
        var cloth = new Painter(crest, true);
        const int W = AtlasWidth, H = AtlasHeight;
        var colors = new Color32[W * H];
        var stoneColors = new Color32[W * H];
        var heights = new float[W * H];
        var masks = new Color32[W * H];
        Parallel.For(0, H, row =>
        {
            for (int col = 0; col < W; col++)
            {
                bool banner = col >= Half;
                float x, y, px;
                if (banner)
                {
                    x = ((col - Half + 0.5f) / Half - 0.5f) * BannerSpanX;
                    y = ((row + 0.5f) / H - 0.5f) * BannerSpanY + BannerMidY;
                    px = H / BannerSpanY; // the coarser way: the cloth has half the pixels along its length
                }
                else
                {
                    x = ((col + 0.5f) / Half - 0.5f) * ShieldSpan;
                    y = ((row + 0.5f) / H - 0.5f) * ShieldSpan + ShieldMidY;
                    px = H / ShieldSpan;
                }
                var ink = (banner ? cloth : shield).At(x, y, px, out float height, out float metal, out _);
                int i = row * W + col;
                float shade = 1;
                if (banner)
                {
                    // Over and under threads, as the hall's own linen.
                    int tx = col / (WeavePixels / 2), ty = row / (WeavePixels / 2);
                    bool over = ((tx + ty) & 1) == 0;
                    float along = (over ? row % (WeavePixels / 2) + 0.5f : col % (WeavePixels / 2) + 0.5f) / (WeavePixels / 2f);
                    float thread = Mathf.Sin(Mathf.PI * along);
                    shade = 0.86f + 0.14f * thread;
                    heights[i] = height * ClothRelief + thread * WeaveRelief;
                }
                else heights[i] = height * ShieldRelief;
                colors[i] = new Color32(Byte(ink.R * shade), Byte(ink.G * shade), Byte(ink.B * shade), 255);
                float lum = 0.299f * ink.R + 0.587f * ink.G + 0.114f * ink.B;
                byte stone = Byte(Mathf.Clamp01((0.68f + 0.18f * lum + 0.20f * height) * shade));
                stoneColors[i] = new Color32(stone, stone, stone, 255);
                masks[i] = new Color32(banner ? (byte)0 : Byte(metal * MetalOfGold), 0, 0, Byte(banner ? ClothGloss : ShieldGloss));
            }
        });
        var normals = new Color32[W * H];
        Parallel.For(0, H, row =>
        {
            int up = Mathf.Min(row + 1, H - 1) * W, down = Mathf.Max(row - 1, 0) * W;
            for (int col = 0; col < W; col++)
            {
                int lo = col >= Half ? Half : 0, hi = lo + Half - 1;
                float dx = heights[row * W + Mathf.Max(col - 1, lo)] - heights[row * W + Mathf.Min(col + 1, hi)];
                float dy = heights[down + col] - heights[up + col];
                float inv = 1 / Mathf.Sqrt(dx * dx + dy * dy + 4);
                normals[row * W + col] = new Color32(255, Byte(dy * inv * 0.5f + 0.5f), 255, Byte(dx * inv * 0.5f + 0.5f)); // x in alpha: DXT5nm
            }
        });
        var world = new World
        {
            Base = Texture("Escudo", colors, W, H, false, true),
            StoneBase = Texture("Escudo piedra", stoneColors, W, H, false, true),
            Normal = Texture("Escudo relieve", normals, W, H, true, true),
            Mask = Texture("Escudo brillo", masks, W, H, true, true),
        };
        var m = new Material(ProceduralMesh.MaterialFor(Color.white, 0, Color.black, false)) { name = "Escudo", color = Color.white };
        m.SetTexture("_BaseMap", world.Base);
        m.SetTexture("_BumpMap", world.Normal);
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap", world.Mask);
        m.SetFloat("_SmoothnessTextureChannel", 0f);
        m.SetFloat("_Smoothness", 1f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        world.Material = m;
        return world;
    }

    static byte Byte(float v) => (byte)(Mathf.Clamp01(v) * 255f + 0.5f);

    static Texture2D Texture(string name, Color32[] pixels, int w, int h, bool linear, bool world)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, world, linear)
        { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = world ? FilterMode.Trilinear : FilterMode.Bilinear, anisoLevel = world ? 8 : 1 };
        t.SetPixels32(pixels);
        t.Apply(world);
        if (world) t.Compress(true);
        return t;
    }

    // ---------- Menu pictures ----------

    static readonly Dictionary<string, Texture2D> Pictures = new Dictionary<string, Texture2D>();
    const int MaxPictures = 160; // the editor draws many on the way to one crest

    static Texture2D Cached(string key, System.Func<Texture2D> draw)
    {
        if (Pictures.TryGetValue(key, out var t) && t) return t;
        if (Pictures.Count >= MaxPictures)
        {
            foreach (var old in Pictures.Values) if (old) Object.Destroy(old);
            Pictures.Clear();
        }
        return Pictures[key] = draw();
    }

    // The shield with a clear ground, `size` pixels square.
    public static Texture2D Shield(Crest crest, int size, bool figure = true) => Cached($"s{size}{figure}{crest.Key()}", () =>
    {
        var painter = new Painter(crest, false, figure);
        return Flat(size, size, painter, ShieldSpan, ShieldSpan, 0, ShieldMidY);
    });

    // The banner hanging flat, `height` pixels tall and half as wide.
    public static Texture2D Banner(Crest crest, int height, bool figure = true) => Cached($"b{height}{figure}{crest.Key()}", () =>
    {
        var painter = new Painter(crest, true, figure);
        return Flat(Mathf.RoundToInt(height * BannerSpanX / BannerSpanY), height, painter, BannerSpanX, BannerSpanY, 0, BannerMidY);
    });

    static Texture2D Flat(int w, int h, Painter painter, float spanX, float spanY, float midX, float midY)
    {
        var pixels = new Color32[w * h];
        bool fringe = painter.Cloth && painter.C.Banner == CrestBanner.Fringed;
        var thread = ColorOf(painter.C.BorderColor);
        Parallel.For(0, h, row =>
        {
            for (int col = 0; col < w; col++)
            {
                float x = ((col + 0.5f) / w - 0.5f) * spanX + midX, y = ((row + 0.5f) / h - 0.5f) * spanY + midY, px = h / spanY;
                var ink = painter.At(x, y, px, out float height, out _, out float e);
                float a = Mathf.Clamp01(e * px + 0.5f);
                float light = 1 + 0.1f * height * Mathf.Clamp(y - x, -0.5f, 0.5f);
                if (fringe && a < 0.5f && Mathf.Abs(x) < 0.5f && y < CrestTuning.BannerTop - 1f && y > CrestTuning.BannerBottom && Mathf.Repeat(x * 30f, 1f) < 0.62f)
                {
                    ink.Set(thread);
                    a = 1;
                    light = 0.85f;
                }
                pixels[row * w + col] = new Color32(Byte(ink.R * light), Byte(ink.G * light), Byte(ink.B * light), Byte(a));
            }
        });
        return Texture("Escudo menu", pixels, w, h, false, false);
    }

    // A store of their own: a hundred of them at the size they are seen would push the crests out of Pictures.
    static readonly Dictionary<(CrestFigure, int), Texture2D> FigurePictures = new Dictionary<(CrestFigure, int), Texture2D>();
    const int MaxFigurePictures = 400; // a full list in each of a few tile sizes

    // A figure alone, white on clear, to be tinted.
    public static Texture2D Figure(CrestFigure figure, int size)
    {
        if (FigurePictures.TryGetValue((figure, size), out var t) && t) return t;
        if (FigurePictures.Count >= MaxFigurePictures)
        {
            foreach (var old in FigurePictures.Values) if (old) Object.Destroy(old);
            FigurePictures.Clear();
        }
        LoadFigures();
        var pixels = new Color32[size * size];
        for (int row = 0; row < size; row++)
            for (int col = 0; col < size; col++)
                pixels[row * size + col] = new Color32(255, 255, 255,
                    Byte(FigureDistance(figure, (col + 0.5f) / size, (row + 0.5f) / size) * size + 0.5f));
        return FigurePictures[(figure, size)] = Texture("Figura", pixels, size, size, false, false);
    }
}
