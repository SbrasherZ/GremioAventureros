using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using UnityEngine;

// The storeroom's furniture showing what the guild really keeps (author, 2026-12-26): each product in its place of the shelves with
// its name and four sizes of pile, the real weapons on the rack, the real pieces of armour on the stand. The Boss places the
// furniture; how much each adds to the storeroom is in Core/Storeroom.cs.
public abstract class StoreFurniture : MonoBehaviour
{
    const float ShownWhileTaller = 0.09f; // share of the screen height under which the goods are not drawn (about 12 m)
    protected Transform Goods;

    protected Transform NewGoods()
    {
        ClearGoods();
        Goods = new GameObject("Guardado").transform;
        Goods.SetParent(transform, false);
        Goods.gameObject.AddComponent<NonCollidingPlant>(); // a spear or a shield past the frame does not move the furniture's footprint
        return Goods;
    }

    void ClearGoods()
    {
        if (!Goods) return;
        Goods.SetParent(null);
        if (Application.isPlaying) Destroy(Goods.gameObject); else DestroyImmediate(Goods.gameObject);
    }

    protected void HideFar()
    {
        var renderers = Goods.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        var lod = Goods.gameObject.AddComponent<LODGroup>();
        lod.SetLODs(new[] { new LOD(ShownWhileTaller, renderers) });
        lod.RecalculateBounds();
    }

    // The bounds of everything drawn under t, in t's parent's space when that is unscaled and unturned.
    public static Bounds BoundsOf(GameObject go)
    {
        var all = go.GetComponentsInChildren<Renderer>();
        if (all.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.1f);
        var b = all[0].bounds;
        foreach (var r in all) b.Encapsulate(r.bounds);
        return b;
    }
}

public sealed class StoreShelf : StoreFurniture
{
    const int Columns = 3, Across = 3;
    const float ColumnStep = 0.60f, PlateZ = -0.2635f, PlateDrop = 0.055f, PlateWidth = 0.32f, PlateLetters = 0.042f;
    static readonly float[] BoardHeights = { 1.70f, 1.18f, 0.66f, 0.14f }; // top board first, as one reads
    static readonly int[] PileItems = { 0, 1, 3, 6, 10 };
    static readonly Vector3 Room = new Vector3(0.165f, 0.18f, 0.20f); // the most one unit takes on its board
    static readonly Vector3 PeltRoom = new Vector3(0.44f, 0.05f, 0.36f); // a flat thing lies in one stack
    static readonly HashSet<string> Flat = new HashSet<string> { "piel_lobo", "piel_oso", "cuero", Guild.WoodId };
    const float GrowAtMost = 3f, Turn = 9f;
    static readonly Color Ink = new Color(0.04f, 0.02f, 0.01f);

    // Resources without a model of their own borrow the nearest.
    static readonly Dictionary<string, string> Lookalike = new Dictionary<string, string>
    {
        [Guild.StoneId] = "bloque_piedra", [Guild.WoodId] = "tablones_roble", ["lana"] = "saco", ["lino"] = "saco", ["cuero"] = "piel_lobo",
        ["piel_oso"] = "piel_lobo", ["garra_oso"] = "garra_necrofago", ["pocion_menor"] = "pocion", ["pocion_mana_menor"] = "pocion_mana",
        ["pocion_vigor_menor"] = "pocion_vigor", ["libro_herrero"] = "libro_cocinero", ["libro_curtidor"] = "libro_cocinero",
        ["libro_sastre"] = "libro_cocinero", ["libro_tasador"] = "libro_cocinero", ["libro_alquimista"] = "libro_cocinero", ["fragmento_nucleo"] = "Objetos/fragmento_comun",
        ["piedra_pulida"] = "bloque_piedra", ["asta"] = "colmillo_curvo", ["manzana"] = "saco", ["hongo"] = "saco", ["baya"] = "saco",
        ["zanahoria"] = "saco", ["repollo"] = "saco", ["papa"] = "saco",
    };
    const string AnyOther = "caja";

    string shown;

    // Up to StoreroomTuning.ShelfPlaces products, first place at the top left.
    public void Show(IReadOnlyList<(string id, int units, string name)> products)
    {
        string now = string.Join(";", products.Select(p => p.id + StoreroomTuning.PileOf(p.units) + p.name));
        if (now == shown) return;
        shown = now;
        var goods = NewGoods();
        for (int i = 0; i < products.Count && i < StoreroomTuning.ShelfPlaces; i++)
        {
            var (id, units, name) = products[i];
            var at = new Vector3((i % Columns - 1) * ColumnStep, BoardHeights[i / Columns], 0f);
            Furniture.Label(goods, name, at + new Vector3(0f, -PlateDrop, PlateZ), 0f, PlateWidth, PlateLetters);
            var letters = goods.GetChild(goods.childCount - 1).GetComponent<TextMesh>();
            letters.fontStyle = FontStyle.Bold;
            letters.color = Ink;
            Pile(goods, id, at, PileItems[StoreroomTuning.PileOf(units)]);
        }
        HideFar();
    }

    static GameObject ModelOf(string id) =>
        BlenderPropLoader.Instantiate("Modelos/" + id) ?? BlenderPropLoader.Instantiate("Modelos/Objetos/" + id)
        ?? BlenderPropLoader.Instantiate("Modelos/" + (Lookalike.TryGetValue(id, out var like) ? like : AnyOther));

    // Rows of three from the front of the board; what does not fit goes on top.
    static void Pile(Transform goods, string id, Vector3 at, int items)
    {
        var first = ModelOf(id);
        if (!first) return;
        var size = BoundsOf(first).size;
        bool turned = size.x > size.z; // the long side goes into the shelf
        if (turned) size = new Vector3(size.z, size.y, size.x);
        bool flat = Flat.Contains(id);
        var room = flat ? PeltRoom : Room;
        float scale = Mathf.Min(GrowAtMost, room.x / size.x, room.y / size.y, room.z / size.z);
        size *= scale;
        int across = flat ? 1 : Across, layer = flat ? 1 : Across * 2;
        for (int i = 0; i < items; i++)
        {
            var one = i == 0 ? first : Instantiate(first);
            one.name = id;
            var t = one.transform;
            t.SetParent(null);
            int inLayer = i % layer, row = inLayer / across, rowItems = Mathf.Min(across, Mathf.Min(items, (i / layer + 1) * layer) - i / layer * layer - row * across);
            float yaw = (turned ? 90f : 0f) + Mathf.Sin(i * 12.9f + at.x * 7f + at.y * 3f) * Turn;
            t.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
            if (i == 0) t.localScale *= scale;
            var b = BoundsOf(one);
            var place = at + new Vector3((inLayer % across - (rowItems - 1) * 0.5f) * (size.x + 0.012f), i / layer * size.y, flat ? 0f : items == 1 ? -0.06f : -0.12f + row * (Room.z + 0.012f));
            t.position = new Vector3(place.x - b.center.x, place.y - b.min.y, place.z - b.center.z);
            t.SetParent(goods, false);
            foreach (var r in one.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // under the boards
        }
    }
}

public sealed class StoreWeaponRack : StoreFurniture
{
    const float FirstX = -1.19f, Step = 0.2645f, Widest = 0.255f;
    const float FootHeight = 0.228f, FootZ = -0.105f, MiddleHeight = 1.047f, MiddleZ = -0.02f, LongFrom = 0.62f, Tallest = 2.0f;
    readonly List<Weapon> shown = new List<Weapon>();
    bool built;

    public void Show(IReadOnlyList<Weapon> weapons)
    {
        if (built && weapons.SequenceEqual(shown)) return;
        built = true;
        shown.Clear();
        shown.AddRange(weapons);
        var goods = NewGoods();
        for (int i = 0; i < weapons.Count && i < StoreroomTuning.RackWeapons; i++)
        {
            var model = WeaponModel.Create(weapons[i]);
            bool hung = weapons[i].Family is WeaponFamily.Sword or WeaponFamily.Katana or WeaponFamily.Rapier or WeaponFamily.Dagger; // point down
            var size = BoundsOf(model).size;
            var turn = Quaternion.Euler(hung ? 180f : 0f, size.z > size.x + 0.02f ? 90f : 0f, 0f); // its flat to the room
            model.transform.rotation = turn;
            size = BoundsOf(model).size;
            float scale = Mathf.Min(1f, Widest / size.x * (weapons[i].Family == WeaponFamily.Shield ? 1.5f : 1f), Tallest / size.y);
            model.transform.localScale *= scale;
            var b = BoundsOf(model);
            bool tall = b.size.y > LongFrom;
            var foot = new Vector3(FirstX + i * Step, tall ? FootHeight : MiddleHeight, tall ? FootZ : MiddleZ);
            if (weapons[i].Family == WeaponFamily.Dagger) foot = new Vector3(foot.x, MiddleHeight - b.size.y * 0.55f, FootZ); // between the pegs, by its guard
            model.transform.position += foot - new Vector3(b.center.x, b.min.y, b.center.z);
            model.transform.SetParent(goods, false);
        }
        HideFar();
    }
}

public sealed class StoreArmourStand : StoreFurniture
{
    const float Foot = 0.08f;
    const string Uniform = "uniforme"; // the clothes everyone wears under the armour
    readonly List<GearItem> shown = new List<GearItem>();
    bool built;

    public bool Shows(IReadOnlyList<GearItem> pieces) => built && pieces.SequenceEqual(shown);

    public void Show(IReadOnlyList<GearItem> pieces)
    {
        if (Shows(pieces)) return;
        built = true;
        shown.Clear();
        shown.AddRange(pieces);
        var goods = NewGoods();
        if (pieces.Count == 0) return;
        var outfit = Outfit(pieces);
        outfit.transform.SetParent(goods, false);
        outfit.transform.localPosition = new Vector3(0f, Foot, 0.02f);
        HideFar();
    }

    // The pieces as worn, without who wears them: a dressed figure in its resting pose, each piece baked, the figure dropped.
    // Its origin is between the feet and it faces -z.
    public static GameObject Outfit(IReadOnlyList<GearItem> pieces)
    {
        var outfit = new GameObject("Armadura");
        var holder = new GameObject("Molde");
        holder.transform.position = Vector3.up; // a figure's origin is a metre above its soles
        try
        {
            int seed = pieces.Count > 0 ? pieces[0].Seed : 0;
            var who = new Adventurer("Molde " + seed, Rank.F) { Class = WearerOf(pieces), Gender = (seed & 1) == 0 ? Gender.Female : Gender.Male };
            foreach (var p in pieces) who.Armour[(int)p.Slot] = p;
            var figure = AdventurerFigure.CreateFighter(holder.transform, (Attire)(int)who.Class, seed, null, null, who);
            figure.FaceNow(180f);
            figure.PoseNow();
            var worn = figure.Armour;
            bool dressed = who.Armour[(int)GearSlot.Chest] != null && who.Armour[(int)GearSlot.Legs] != null; // a loose piece comes without the clothes under it
            var soles = Baked(figure.Human.SkinRenderer);
            var body = BoundsOf(soles);
            outfit.transform.position = new Vector3(body.center.x, body.min.y, body.center.z); // between the feet, wherever the figure stands
            DestroyImmediate(soles);
            if (worn != null)
                foreach (var skin in worn.Renderers)
                {
                    if (!skin || !skin.enabled || !skin.sharedMesh || !skin.gameObject.activeInHierarchy || !dressed && skin.name.StartsWith(Uniform)) continue;
                    Baked(skin).transform.SetParent(outfit.transform, true);
                }
        }
        finally { DestroyImmediate(holder); }
        outfit.transform.position = Vector3.zero;
        return outfit;
    }

    // The skin in its present pose as a still object, with copies of its materials: the figure destroys its dyed ones when it goes.
    static GameObject Baked(SkinnedMeshRenderer skin)
    {
        var mesh = new Mesh { name = skin.name };
        skin.BakeMesh(mesh, true);
        var part = new GameObject(skin.name, typeof(MeshFilter), typeof(MeshRenderer), typeof(OwnMesh));
        part.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = part.GetComponent<MeshRenderer>();
        r.sharedMaterials = skin.sharedMaterials.Select(m => m ? new Material(m) : null).ToArray();
        if (skin.HasPropertyBlock())
        {
            var block = new MaterialPropertyBlock();
            skin.GetPropertyBlock(block);
            r.SetPropertyBlock(block);
        }
        return part;
    }

    static AdventurerClass WearerOf(IReadOnlyList<GearItem> pieces)
    {
        var weight = pieces.Count > 0 ? pieces.Max(p => p.Weight) : Armour.Cloth;
        foreach (AdventurerClass c in System.Enum.GetValues(typeof(AdventurerClass)))
            if (ArmouryTuning.WeightOf(c) == weight) return c;
        return AdventurerClass.Knight;
    }

    // Which stored pieces stand together: outfits of one weight, the fullest first; the rest of the storeroom stays in its list.
    public static List<List<GearItem>> Outfits(IEnumerable<GearItem> stored, int stands)
    {
        var left = stored.Where(p => p != null).ToList();
        var all = new List<List<GearItem>>();
        while (all.Count < stands)
        {
            var best = left.GroupBy(p => p.Weight).Select(g => g.GroupBy(p => p.Slot).Select(s => s.First()).ToList())
                .OrderByDescending(o => o.Count(p => p.Slot != GearSlot.Hands)).FirstOrDefault() ?? new List<GearItem>();
            foreach (var p in best) left.Remove(p);
            best.Sort((a, b) => a.Slot.CompareTo(b.Slot));
            all.Add(best);
        }
        return all;
    }
}

// Destroys the mesh and materials made for one object with that object.
sealed class OwnMesh : MonoBehaviour
{
    void OnDestroy()
    {
        if (TryGetComponent<MeshFilter>(out var f)) Drop(f.sharedMesh);
        if (TryGetComponent<MeshRenderer>(out var r)) foreach (var m in r.sharedMaterials) Drop(m);
    }

    static void Drop(Object made)
    {
        if (!made) return;
        if (Application.isPlaying) Destroy(made); else DestroyImmediate(made);
    }
}
