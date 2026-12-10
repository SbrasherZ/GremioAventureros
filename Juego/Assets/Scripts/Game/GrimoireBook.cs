using UnityEngine;

// A caster's grimoire held open on the left palm (HABILIDADES.md, DECISIONES 2026-11-24): its pages turn by themselves to the
// spell being prepared, strange runes on them, and the book flashes as the spell leaves. Built from boxes, no models.
// It opens when combat starts and closes (and hides) when it ends. Local frame: up is the page side, z the pages' depth
// (along the fingers), x across the two pages, the spine at x = 0.
public sealed class GrimoireBook : MonoBehaviour
{
    const float PageHalf = 0.115f;      // m, width of one page
    const float PageDepth = 0.17f;
    const float StackHeight = 0.013f;   // m, each page stack
    const float CoverThickness = 0.005f;
    const float OpenTime = 0.35f;       // s the book takes to open or close
    const float FlipPageTime = 0.22f;   // s one page takes to turn while a spell is prepared
    const float FlashTime = 0.35f;
    const int GlyphSize = 128;
    static readonly Color Leather = new Color(0.36f, 0.07f, 0.09f), Paper = new Color(0.9f, 0.84f, 0.68f);
    static readonly Color RuneGlow = new Color(0.55f, 0.75f, 1f);

    Transform pivot, rightPages, leftPages, flip;
    Renderer flipRenderer;
    Material runeMaterial;              // own copy per book: its flash tints it
    static Texture2D runeTexture;       // the same runes for every book, drawn once
    float openness, target, flipLeft, flipLength, flash;
    Color flashColor = RuneGlow;

    public bool IsOpen => target > 0f;

    // Held flat on the open palm of the left hand: the caster's ready pose carries it palm up, fingers forward, so the book rides the
    // hand's position and keeps level in the body's frame (the hand node's own axes were not worth guessing); scale undoes the figure's.
    Transform facing;                   // the body the book follows: flat, its depth along the body's forward

    public static GrimoireBook Create(Transform hand, Transform facing, float figureScale)
    {
        var go = new GameObject("Grimorio");
        go.transform.SetParent(hand, false);
        go.transform.localScale = Vector3.one / figureScale;
        var book = go.AddComponent<GrimoireBook>();
        book.facing = facing;
        book.Build();
        go.SetActive(false);
        return book;
    }

    void Build()
    {
        var leather = Furniture.Plain(Leather, 0f, 0.35f).Material;
        var paper = Furniture.Plain(Paper, 0f, 0.2f).Material;
        runeMaterial = new Material(paper);
        if (runeTexture == null) runeTexture = RuneTexture();
        var tex = runeTexture;
        runeMaterial.mainTexture = tex;
        if (runeMaterial.HasProperty("_BaseMap")) runeMaterial.SetTexture("_BaseMap", tex);
        Box("Tapa", transform, leather, new Vector3(0, -StackHeight - CoverThickness * 0.5f, 0), new Vector3(PageHalf * 2 + 0.02f, CoverThickness, PageDepth + 0.02f));
        Box("Lomo", transform, leather, new Vector3(0, -StackHeight * 0.5f, 0), new Vector3(0.012f, StackHeight + CoverThickness, PageDepth + 0.02f));
        pivot = new GameObject("Hojas").transform;
        pivot.SetParent(transform, false);
        rightPages = Box("Derecha", pivot, runeMaterial, new Vector3(PageHalf * 0.5f + 0.004f, -StackHeight * 0.5f, 0), new Vector3(PageHalf, StackHeight, PageDepth));
        leftPages = Box("Izquierda", pivot, runeMaterial, new Vector3(-PageHalf * 0.5f - 0.004f, -StackHeight * 0.5f, 0), new Vector3(PageHalf, StackHeight, PageDepth));
        // The turning page: a thin box hinged on the spine, lying on the right stack at angle 0 and on the left one at 180.
        var hinge = new GameObject("Bisagra").transform;
        hinge.SetParent(pivot, false);
        hinge.localPosition = new Vector3(0, 0.002f, 0);
        flip = hinge;
        var page = Box("Hoja", hinge, runeMaterial, new Vector3(PageHalf * 0.5f, 0.0015f, 0), new Vector3(PageHalf, 0.002f, PageDepth));
        flipRenderer = page.GetComponent<Renderer>();
        flip.gameObject.SetActive(false);
    }

    static Transform Box(string name, Transform parent, Material m, Vector3 pos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        return go.transform;
    }

    static Material pageMaterial;

    // A written page (these runes on the paper) for a grimoire opened in the first-person hand (WeaponModel.GrimoireLeaves).
    public static Material PageMaterial()
    {
        if (pageMaterial != null) return pageMaterial;
        if (runeTexture == null) runeTexture = RuneTexture();
        pageMaterial = new Material(Furniture.Plain(Paper, 0f, 0.2f).Material) { mainTexture = runeTexture };
        if (pageMaterial.HasProperty("_BaseMap")) pageMaterial.SetTexture("_BaseMap", runeTexture);
        return pageMaterial;
    }

    // Random strokes in rows, like a script nobody can read: the same on every page, drawn once.
    static Texture2D RuneTexture()
    {
        var tex = new Texture2D(GlyphSize, GlyphSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color[GlyphSize * GlyphSize];
        for (int i = 0; i < px.Length; i++) px[i] = Paper;
        var rng = new System.Random(7);
        var ink = new Color(0.18f, 0.1f, 0.2f);
        for (int row = 0; row < 11; row++)
        {
            int y = 10 + row * 10;
            int x = 12;
            while (x < GlyphSize - 18)
            {
                int w = 3 + rng.Next(8);
                int h = 4 + rng.Next(4);
                for (int k = 0; k < 3; k++)                          // a glyph: a few short strokes in a small cell
                {
                    int sx = x + rng.Next(w), sy = y + rng.Next(h);
                    bool horizontal = rng.Next(2) == 0;
                    int len = 2 + rng.Next(5);
                    for (int s = 0; s < len; s++)
                    {
                        int px_ = horizontal ? Mathf.Min(GlyphSize - 1, sx + s) : sx, py = horizontal ? sy : Mathf.Min(GlyphSize - 1, sy + s);
                        px[py * GlyphSize + px_] = ink;
                    }
                }
                x += w + 3 + rng.Next(4);
                if (rng.Next(9) == 0) x += 6;                        // a gap between words
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    void OnDestroy()
    {
        if (runeMaterial != null) Destroy(runeMaterial);
    }

    public void SetOpen(bool on)
    {
        target = on ? 1f : 0f;
        if (on) gameObject.SetActive(true);
    }

    // Turns pages for `seconds` (the preparation of a spell), one after another.
    public void Flip(float seconds)
    {
        flipLength = flipLeft = Mathf.Max(0.05f, seconds);
    }

    public void Flash(Color color)
    {
        flashColor = color;
        flash = FlashTime;
    }

    const float PalmLift = 0.035f, PalmForward = 0.02f;    // m above and ahead of the fist's middle

    void LateUpdate()
    {
        if (facing == null || transform.parent == null) return;
        var fwd = Vector3.ProjectOnPlane(facing.forward, Vector3.up).normalized;
        transform.SetPositionAndRotation(transform.parent.position + Vector3.up * PalmLift + fwd * PalmForward, Quaternion.LookRotation(fwd, Vector3.up));
    }

    void Update()
    {
        float dt = Time.deltaTime;
        openness = Mathf.MoveTowards(openness, target, dt / OpenTime);
        if (openness <= 0f && target <= 0f) { gameObject.SetActive(false); return; }
        // opening: the stacks spread from the spine (the left half swings up from the right one)
        pivot.localScale = new Vector3(Mathf.SmoothStep(0.05f, 1f, openness), Mathf.SmoothStep(0.2f, 1f, openness), 1f);
        if (flipLeft > 0f)
        {
            flipLeft -= dt;
            float elapsed = flipLength - flipLeft;
            float u = Mathf.Repeat(elapsed / FlipPageTime, 1f);
            float angle = Mathf.SmoothStep(0f, 180f, u);
            flip.gameObject.SetActive(flipLeft > 0f);
            flip.localRotation = Quaternion.AngleAxis(angle, Vector3.forward * -1f);
        }
        else if (flip.gameObject.activeSelf) flip.gameObject.SetActive(false);
        if (flash > 0f)
        {
            flash -= dt;
            float k = Mathf.Clamp01(flash / FlashTime);
            runeMaterial.SetColor("_EmissionColor", flashColor * (0.8f * k));
            runeMaterial.EnableKeyword("_EMISSION");
        }
    }
}
