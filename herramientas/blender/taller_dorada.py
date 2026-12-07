"""Golden tests of the workshop (TALLER.md 6, anti-regression): the moved code against the old code, np.allclose on the vertices.

    blender -b --threads 2 --factory-startup --python taller_dorada.py -- sentada [jinete] [...]

Prints `DORADA <name> OK|FALLA <max diff m>`; exit code 1 on any FALLA.
"""
import os
import sys
import time

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import numpy as np  # noqa: E402

import cuero_juegos as cj  # noqa: E402

from taller import contexto  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
PEREGRINO = os.path.join(DIR, "salida", "Armaduras", "peregrino_f.blend")
ATOL = 1e-9             # the code is the same: any difference is a move gone wrong


def key_of(ob, name):
    return np.array([v.co for v in ob.data.shape_keys.key_blocks[name].data])


def sentada():
    """The Peregrino skirt: key `Sentada` of peregrino_sanador.sit_drape against taller.sentada.sit_march."""
    import peregrino_sanador as ps
    from taller import sentada as sit
    ctx = contexto.Ctx("f", PEREGRINO)
    legs = next(o for o in ctx.pieces if "piernas" in o.name)
    saved = key_of(legs, "Sentada")
    legs.shape_key_remove(legs.data.shape_keys.key_blocks["Sentada"])
    ps.sit_drape(legs, ctx.body, ctx.rig, ctx.skin)
    old = key_of(legs, "Sentada")
    legs.shape_key_remove(legs.data.shape_keys.key_blocks["Sentada"])
    ps.sit_drape(legs, ctx.body, ctx.rig, ctx.skin)
    print("INFO the old code twice differs by %.2e m" % np.abs(old - key_of(legs, "Sentada")).max())
    legs.shape_key_remove(legs.data.shape_keys.key_blocks["Sentada"])
    P = ps.PART_ID
    sit.sit_march(legs, ctx.body, ctx.rig, ctx.skin, P["skirt"], [P[n] for n in ("slit_rim", "skirt_hem_band", "dress_band_skirt")], [P["yoke"]])
    new = key_of(legs, "Sentada")
    moved = int((np.abs(old - key_of(legs, "Basis")).max(1) > 1e-6).sum()) if "Basis" in legs.data.shape_keys.key_blocks else -1
    print("INFO sentada: %d vertices, %d moved by the key; the kit's saved key differs from the fresh old one by %.2e m" % (len(old), moved, np.abs(saved - old).max()))
    return np.abs(old - new).max(), np.allclose(old, new, atol=ATOL, rtol=0)


def _used(ob):
    me = ob.data
    return np.unique([v for p in me.polygons for v in p.vertices])


def _weights(ob, ids):
    """Dense weights (rows = ids) by group name: the group index differs between builds, the names do not."""
    names = [g.name for g in ob.vertex_groups]
    pos = {int(v): k for k, v in enumerate(ids)}
    W = {n: np.zeros(len(ids)) for n in names}
    for v in ob.data.vertices:
        if v.index in pos:
            for g in v.groups:
                W[names[g.group]][pos[v.index]] = g.weight
    return W


def _compare_obs(old, new):
    """The old piece's object against the library's: vertices (the old one without the skin's loose vertices, which `armar` drops),
    weights by group name and the `Sentada` key. Returns the worst difference (m) and np.allclose."""
    ids = _used(old)
    A = np.array([v.co for v in old.data.vertices])[ids]
    B = np.array([v.co for v in new.data.vertices])
    if A.shape != B.shape:
        print("INFO vertex counts differ: old %d (of %d), new %d" % (len(A), len(old.data.vertices), len(B)))
        return 9.9, False
    diff = np.abs(A - B).max()
    ok = np.allclose(A, B, atol=ATOL, rtol=0)
    print("INFO vertices differ by %.2e m" % diff)
    Wa, Wb = _weights(old, ids), _weights(new, np.arange(len(B)))
    for n in sorted(set(Wa) | set(Wb)):
        if n in Wa and n in Wb:
            d = np.abs(Wa[n] - Wb[n]).max()
        else:
            d = max(np.abs(Wa.get(n, 0)).max(), np.abs(Wb.get(n, 0)).max())
        if d > ATOL:
            print("INFO weights of %s differ by %.2e" % (n, d))
        diff, ok = max(diff, d), ok and bool(d <= ATOL)
    if old.data.shape_keys and "Sentada" in old.data.shape_keys.key_blocks and new.data.shape_keys and "Sentada" in new.data.shape_keys.key_blocks:
        Ka = np.array([v.co for v in old.data.shape_keys.key_blocks["Sentada"].data])[ids]
        Kb = np.array([v.co for v in new.data.shape_keys.key_blocks["Sentada"].data])
        d = np.abs(Ka - Kb).max()
        print("INFO Sentada key difference %.2e m" % d)
        diff, ok = max(diff, d), ok and bool(d <= ATOL)
    return diff, ok


def _old_legs(mod, ctx, cfg, kind):
    """mod.legs (the set's own function) with its materials swapped for the bench's, then its seated key by the set's own sit_drape."""
    from taller import tela
    keep, keep_cj = mod.mats, cj.mats
    mod.mats = lambda *a, **k: tela.tabla_mats(kind)
    try:
        ob = mod.legs(ctx.C, ctx.body, ctx.rig, ctx.skin, False, cfg)
    finally:
        mod.mats, cj.mats = keep, keep_cj
    mod.sit_drape(ob, ctx.body, ctx.rig, ctx.skin)
    return ob


def falda_tunica():
    """ps.legs (yoke + tunic skirt + rims + hem band + front band, its sit_drape) against tela.falda_tunica, the base look and the short one."""
    import peregrino_sanador as ps
    from taller import comunes, tela
    ctx = contexto.Ctx("f")
    worst, ok = 0.0, True
    for dress, fn in (("mid_thigh", lambda c: tela.falda_tunica(c)), ("short", lambda c: tela.falda_tunica(c, dress="short"))):
        old = _old_legs(ps, ctx, dict(ps.variant_legs(0), dress=dress, colour="sky"), "ps")
        new = comunes.armar(fn(ctx)[0], ctx)
        d, o = _compare_obs(old, new)
        print("INFO falda_tunica %s: %.2e m" % (dress, d))
        worst, ok = max(worst, d), ok and o
    return worst, ok


def falda_plisada():
    """cs.legs (yoke + pleated skirt) against tela.falda_plisada (mini_pleated: the Custodia's seed 0). The set's own seated key is the
    simple lap drape, the library's is sit_march: only the vertices and weights are compared, not the key."""
    import custodia_sanador as cs
    from taller import comunes, tela
    ctx = contexto.Ctx("f")
    keep, keep_cj = cs.mats, cj.mats
    cs.mats = lambda *a, **k: tela.tabla_mats("cs")
    try:
        cfg = dict(cs.variant_legs(0), skirt="mini_pleated", rise="waist")
        old = cs.legs(ctx.C, ctx.body, ctx.rig, ctx.skin, False, cfg)
    finally:
        cs.mats, cj.mats = keep, keep_cj
    new = comunes.armar(tela.falda_plisada(ctx)[0], ctx)
    return _compare_obs(old, new)


def _same_decos(old, new):
    """The decos (free geometry) an old function returned against the wrapper's: rest vertices and the vertices as placed."""
    diff = 0.0
    if len(old) != len(new):
        return 9.9, False
    for a, b in zip(old, new):
        va, vb = np.asarray(a.V, float), np.asarray(b.V, float)
        if va.shape != vb.shape:
            return 9.9, False
        diff = max(diff, np.abs(va - vb).max())
        if hasattr(a, "place"):         # a hanging cloth also as placed on the body
            diff = max(diff, np.abs(np.asarray(a.place()) - np.asarray(b.place())).max())
    return diff, diff <= ATOL


def estola():
    """ps.stole_parts called directly on the wrapper's own bodice against the Pieza's sheets."""
    import peregrino_sanador as ps
    from taller import tela
    ctx = contexto.Ctx("f")
    pz = tela.estola(ctx)[0]
    bodice = pz.layers[0]
    hm = cj.hang_map(ctx.C, ctx.skin, ps.BELT["z"] + 0.020, 0.18, bodice)
    old, _ = ps.stole_parts(ctx.C, ctx.skin, bodice, hm)
    return _same_decos(old, pz.decos)


def muceta():
    """ps.build_mozzetta called directly (own Car) on the wrapper's bodice against the Pieza's capelet."""
    import peregrino_sanador as ps
    from taller import tela
    ctx = contexto.Ctx("f")
    pz = tela.muceta(ctx)[0]
    car = ps.gr.Car(pz.layers[1], ctx.skin.warm < 0.3)
    car.clear, car.rounds = 0.0, 0
    ps.build_mozzetta(car, ctx.skin, ctx.C, ctx.body, ctx.rig, pz.layers[0])
    return _same_decos([car.bind()], pz.decos)


def manga():
    """ps.sleeves called directly against the Pieza's detached and bell sleeves."""
    import peregrino_sanador as ps
    from taller import tela
    ctx = contexto.Ctx("f")
    worst, ok = 0.0, True
    for mode, name in (("detached", "manga"), ("bell", "manga_campana")):
        pz = tela.PIEZAS[name](ctx)[0]
        car = ps.gr.Car(pz.layers[0], ctx.skin.warm > 0.3)
        ps.sleeves(car, ctx.skin, ctx.C, dict(sleeves=mode, colour="sky"))
        d, o = _same_decos([car.bind()], pz.decos)
        worst, ok = max(worst, d), ok and o
    return worst, ok


def tabardo():
    """cs.hang_tabard called directly on the wrapper's corselet against the Pieza's tabards (small, and the knee front + back)."""
    import custodia_sanador as cs
    from taller import tela
    ctx = contexto.Ctx("f")
    worst, ok = 0.0, True
    for kind, name in (("small", "tabardo"), ("knee", "tabardo_knee")):
        pz = tela.PIEZAS[name](ctx)[0]
        cors = pz.layers[1]
        cfg = dict(cs.BASE_CHEST, tabard=kind, accent="white_gold")
        hm = cj.hang_map(ctx.C, ctx.skin, cs.TABARD_TOP_Z + 0.006, 0.16, cors)
        old = [cs.hang_tabard(ctx.C, ctx.skin, cors, hm, "front", cfg)]
        if kind == "knee":
            old.append(cs.hang_tabard(ctx.C, ctx.skin, cors, hm, "back", cfg))
        d, o = _same_decos(old, pz.decos)
        worst, ok = max(worst, d), ok and o
    return worst, ok


# ---------------------------------------------------------------- plates (taller/placas.py against placas_caballero)

PLACAS_SLOT = dict(peto="chest", hombreras="chest", codera="chest", brazal="arms", guantelete="arms", faldar="legs", rodillera="legs",
                   grebas="feet", yelmo="head")
# the Kit items of each piece in its slot: [first, end) in the order the source adds them (K.both adds two: left, right)
PLACAS_ITEMS = dict(peto=(0, 7), hombreras=(7, 16), codera=(16, 24), brazal=(0, 4), guantelete=(4, None), faldar=(0, 15), rodillera=(15, 27),
                    grebas=(0, None), yelmo=(0, None))
_OLD, _CTX = {}, []


def _ctx():
    """One woman's context for every plate test (the old slots are built on it once): a test that reopens the .blend invalidates it."""
    try:
        _CTX[0].body.name
    except (IndexError, ReferenceError):
        _CTX[:] = [contexto.Ctx("f")]
        _OLD.clear()
    return _CTX[0]


def _keys_of(ctx):
    from taller import tela
    return tela.llaves(ctx)


def _old_slot(ctx, slot):
    """The source's own slot function (placas_caballero.BUILD, then its finish() without lighten), with the bench's materials and with
    the Kit and Carrier it makes recorded (to know which vertices are whose). Built once per process. Returns (object, Kit, [Carrier])."""
    if slot in _OLD:
        return _OLD[slot]
    import guerrero_oso as go
    import placas_caballero as pc
    from taller import placas
    kits, cars = [], []

    class Kit(pc.Kit):
        def __init__(self, g):
            super().__init__(g)
            kits.append(self)

    class Carrier(go.Carrier):
        def __init__(self, *a, **k):
            super().__init__(*a, **k)
            cars.append(self)
    keep = (pc.mats, cj.mats, pc.Kit, go.Carrier)
    pc.mats, pc.Kit, go.Carrier = (lambda *a, **k: placas.placas_mats()), Kit, Carrier
    try:
        pc.prepare(ctx.rig, ctx.skin, ctx.C)
        ob = pc.BUILD[slot](ctx.C, ctx.body, ctx.rig, ctx.skin, False if slot == "head" else _keys_of(ctx))
        pc.finish({slot: ob}, ctx.body, ctx.rig, ctx.skin, light=False)
    finally:
        pc.mats, cj.mats, pc.Kit, go.Carrier = keep
    _OLD[slot] = (ob, kits[0], cars)
    return _OLD[slot]


def _compare_ids(old, ids, new):
    """Vertices, weights (by group name) and every shape key of `new` against the old object's vertices `ids`: worst difference, allclose."""
    A = np.array([v.co for v in old.data.vertices])[ids]
    B = np.array([v.co for v in new.data.vertices])
    if A.shape != B.shape:
        print("INFO vertex counts differ: old %d, new %d" % (len(A), len(B)))
        return 9.9, False
    diff = np.abs(A - B).max()
    ok = bool(np.allclose(A, B, atol=ATOL, rtol=0))
    print("INFO vertices %d, differ by %.2e m" % (len(B), diff))
    Wa, Wb = _weights(old, ids), _weights(new, np.arange(len(B)))
    for n in sorted(set(Wa) | set(Wb)):
        d = np.abs(Wa[n] - Wb[n]).max() if n in Wa and n in Wb else max(np.abs(Wa.get(n, 0)).max(), np.abs(Wb.get(n, 0)).max())
        if d > ATOL:
            print("INFO weights of %s differ by %.2e" % (n, d))
        diff, ok = max(diff, d), ok and bool(d <= ATOL)
    ka = {k.name: k for k in old.data.shape_keys.key_blocks} if old.data.shape_keys else {}
    kb = {k.name: k for k in new.data.shape_keys.key_blocks} if new.data.shape_keys else {}
    for n in sorted(set(kb) | set(ka)):
        if n == "Basis" or (n in ka and n not in kb and n.startswith(("Knee_", "Elbow_", "Sit_"))):
            continue                 # the old slot carries the keys of the other pieces of its slot (Knee_ and Sit_ in one object)
        if n not in ka or n not in kb:
            print("INFO key %s only in %s" % (n, "new" if n in kb else "old"))
            diff, ok = 9.9, False
            continue
        d = np.abs(np.array([v.co for v in ka[n].data])[ids] - np.array([v.co for v in kb[n].data])).max()
        print("INFO key %s differs by %.2e m" % (n, d))
        diff, ok = max(diff, d), ok and bool(d <= ATOL)
    return diff, ok


def _sit_without_orphans(old, K, ctx):
    """The source fits each tasset lame's rigid Sit pose over every vertex tagged in its mesh, 11 per lame of them unreferenced by any face (the
    finished piece drops them), which moves the fit by up to 1.4 mm. Re-run the source's sit_keys with those untagged: the golden then compares
    like with like (once per old slot)."""
    import placas_caballero as pc
    if old.get("_sit_pruned"):
        return
    n = len(old.data.vertices)
    tag = np.zeros(n)
    tag[n - len(K.v):] = K.tag
    keep = np.zeros(n, bool)
    keep[_used(old)] = True
    tag[~keep] = 0
    for k in ("Sit_L", "Sit_R"):
        old.shape_key_remove(old.data.shape_keys.key_blocks[k])
    old.data.attributes.new("sit", "FLOAT", "POINT").data.foreach_set("value", tag)      # the source removes it after its own run
    pc.sit_keys(old, ctx.body, ctx.rig, ctx.skin)
    old.data.attributes.remove(old.data.attributes["sit"])
    old["_sit_pruned"] = True


def _placas(name):
    from taller import comunes, placas
    ctx = _ctx()
    old, K, cars = _old_slot(ctx, PLACAS_SLOT[name])
    if name == "faldar":
        _sit_without_orphans(old, K, ctx)
    lens = [len(w) for w in K.W]
    a, b = PLACAS_ITEMS[name]
    b = len(lens) if b is None else b
    after = sum(len(c.V) for c in cars)                       # decos after the Kit (the boot's Carrier)
    first = len(old.data.vertices) - len(K.v) - after         # the Kit's first vertex (nothing is dropped from the old object)
    lo, hi = first + sum(lens[:a]), first + sum(lens[:b]) + (after if name == "grebas" else 0)
    used = _used(old)
    ids = used[(used >= lo) & (used < hi)]
    pz = placas.PIEZAS[name](ctx)[0]
    new = comunes.armar(pz, ctx)
    return _compare_ids(old, ids, new)


def _sit_lames():
    """sentada.sit_lames against the sets' own sit_keys, both lineages: `sit` (the Knight's tassets: the legs slot) and `tira` (the strip skirt of
    guerrero_oso.legs); each twice on the same object (the key removed between), same code twice must give the same key."""
    import guerrero_oso as go
    import placas_caballero as pc
    from taller import sentada as sit
    ctx = _ctx()
    worst, ok = 0.0, True
    old, K, _ = _old_slot(ctx, "legs")
    tag = np.zeros(len(old.data.vertices))
    tag[len(old.data.vertices) - len(K.v):] = K.tag
    old.data.attributes.new("sit", "FLOAT", "POINT").data.foreach_set("value", tag)
    pc.prepare(ctx.rig, ctx.skin, ctx.C)
    for fn, attr in ((pc.sit_keys, "sit"),):
        got = []
        for run in (fn, sit.sit_lames):
            for n in ("Sit_L", "Sit_R"):
                old.shape_key_remove(old.data.shape_keys.key_blocks[n])
            run(old, ctx.body, ctx.rig, ctx.skin)
            got.append(np.array([v.co for v in old.data.shape_keys.key_blocks["Sit_L"].data]))
        d = np.abs(got[0] - got[1]).max()
        print("INFO sit_lames, attribute %s: %.2e m" % (attr, d))
        worst, ok = max(worst, d), ok and bool(np.allclose(got[0], got[1], atol=ATOL, rtol=0))
    old.data.attributes.remove(old.data.attributes["sit"])
    keep = cj.mats
    legs = go.legs(ctx.C, ctx.body, ctx.rig, ctx.skin, False)         # the leather strip skirt: carries `tira`
    cj.mats = keep
    got = []
    for run in (go.sit_keys, sit.sit_lames):
        if legs.data.shape_keys:
            for n in ("Sit_L", "Sit_R"):
                legs.shape_key_remove(legs.data.shape_keys.key_blocks[n])
        run(legs, ctx.body, ctx.rig, ctx.skin)
        got.append(np.array([v.co for v in legs.data.shape_keys.key_blocks["Sit_L"].data]))
    d = np.abs(got[0] - got[1]).max()
    print("INFO sit_lames, attribute tira: %.2e m" % d)
    return max(worst, d), ok and bool(np.allclose(got[0], got[1], atol=ATOL, rtol=0))


# ---------------------------------------------------------------- cuero.py: the pieces against the sets' own slot functions (woman)

class _FlatMats:
    """cuero_ligero builds its PBR leathers on every slot: the golden compares geometry, so the bench's flat ones stand in."""

    def __enter__(self):
        from taller import cuero
        import cuero_ligero as cl
        self.keep = cl.mats_for
        cl.mats_for = lambda *a, **k: cuero.cuero_mats()

    def __exit__(self, *a):
        import cuero_ligero as cl
        cl.mats_for = self.keep


def _cuero_cmp(old, ids, name):
    import bpy
    from taller import comunes, cuero
    ctx = _ctx()
    new = comunes.armar(cuero.PIEZAS[name](ctx)[0], ctx)
    r = _compare_ids(old, ids, new)
    for ob in (old, new):
        bpy.data.objects.remove(ob, do_unlink=True)
    return r


def _cuero_jubon(name, seed):
    import cuero_ligero as cl
    ctx = _ctx()
    v = cl.variant(seed)
    with _FlatMats():
        old = cl.chest(ctx.C, ctx.body, ctx.rig, ctx.skin, v["chest"], v["tone"], _keys_of(ctx))
    return _cuero_cmp(old, _used(old), name)


def _cuero_hombrera():
    import cuero_ligero as cl
    from taller import cuero
    ctx = _ctx()
    v = cl.variant(cuero.SEED_HOMBRERA)
    spec = dict(v["chest"], spaulder=dict(cuero.SPAULDER))
    layers, decos = cl.chest_parts(ctx.C, ctx.skin, spec)
    n = [L.cl.n + len(L.bidx) for L in layers]
    base = sum(n)
    d = [len(D.v) for D in decos if D.v]
    with _FlatMats():
        old = cl.chest(ctx.C, ctx.body, ctx.rig, ctx.skin, spec, v["tone"], _keys_of(ctx))
    used = _used(old)
    ids = used[((used >= sum(n[:-1])) & (used < base)) | ((used >= base + sum(d[:-1])) & (used < base + sum(d)))]      # the last layer and the last deco
    return _cuero_cmp(old, ids, "hombrera_cuero")


def _cuero_slot(name, fn, part, seed, key):
    import cuero_ligero as cl
    ctx = _ctx()
    v = cl.variant(seed)
    with _FlatMats():
        old = fn(ctx.C, ctx.body, ctx.rig, ctx.skin, v[part][key] if key else v[part], v["tone"], _keys_of(ctx))
    return _cuero_cmp(old, _used(old), name)


def _cuero_oso(name):
    """The Oso's slot (go.chest / go.legs): `lt` = what the piece keeps of it, by the layers and decos' positions in the slot's lists."""
    import guerrero_oso as go
    from taller import cuero
    ctx = _ctx()
    keep = cj.mats
    layers, decos = cuero._lleva(ctx, go.chest if name == "peto_cuero_oso" else go.legs, ctx.C, ctx.body, ctx.rig, ctx.skin, True, mod=go, hold="piece")
    n = [L.cl.n + len(L.bidx) for L in layers]
    d = [len(D.v) for D in decos]
    if name == "peto_cuero_oso":
        k = len(go.BANDS) + len(go.LAMES)
        mine = [i for i, D in enumerate(decos) if D.v and any(D.L is L for L in layers[:k])]
        base = sum(n)
        spans = [(0, sum(n[:k]))] + [(base + sum(d[:i]), base + sum(d[:i + 1])) for i in mine]
        old = go.chest(ctx.C, ctx.body, ctx.rig, ctx.skin, _keys_of(ctx))
    else:
        old = go.legs(ctx.C, ctx.body, ctx.rig, ctx.skin, _keys_of(ctx))
        go.sit_keys(old, ctx.body, ctx.rig, ctx.skin)           # the set's finish writes Sit_L/R (reads `tira`): the library's piece does it in `_tira`
        spans = [(0, len(old.data.vertices))]
    cj.mats = keep
    used = _used(old)
    ids = used[np.any([(used >= a) & (used < b) for a, b in spans], axis=0)]
    return _cuero_cmp(old, ids, name)


def _rodillera_botas():
    """botas_rodillera is not a wrapper (the guard is derived), but its boot IS the Custodia's: for her (heights untouched) the shaft, the cuff and
    the last must equal cs.feet's. The guard and its flame (the last deco) are not compared: they are derived and measured instead."""
    import custodia_sanador as cs
    from taller import comunes
    ctx = _ctx()
    keep = cj.mats
    old = cs.feet(ctx.C, ctx.body, ctx.rig, ctx.skin, _keys_of(ctx))
    cj.mats = keep
    pz = comunes.botas_rodillera(ctx)[0]
    n = [L.cl.n + len(L.bidx) for L in pz.layers]
    d = [len(D.v) for D in pz.decos]
    used = _used(old)
    base = sum(n)
    ids = used[(used < n[0] + n[1]) | ((used >= base) & (used < base + d[0]))]       # shaft, cuff | the last
    new = comunes.armar(pz, ctx)
    return _compare_ids_head(old, ids, new, len(ids))        # the new object keeps the guard too, after the last's vertices


def _compare_ids_head(old, ids, new, n):
    """_compare_ids on the first n vertices of `new` only (the rest is what the golden does not cover)."""
    me = new.data           # the object's own order: layers' vertices, then decos' (the boot's, then the guard's): the first n are the shaft, cuff and last
    A = np.array([v.co for v in old.data.vertices])[ids]
    B = np.array([v.co for v in me.vertices])[:n]
    diff = np.abs(A - B).max()
    ok = bool(np.allclose(A, B, atol=ATOL, rtol=0))
    print("INFO boot vertices %d, differ by %.2e m" % (n, diff))
    Wa, Wb = _weights(old, ids), _weights(new, np.arange(n))
    for g in sorted(set(Wa) & set(Wb)):
        dd = np.abs(Wa[g] - Wb[g]).max()
        if dd > ATOL:
            print("INFO weights of %s differ by %.2e" % (g, dd))
        diff, ok = max(diff, dd), ok and bool(dd <= ATOL)
    ka = {k.name: k for k in old.data.shape_keys.key_blocks}
    kb = {k.name: k for k in me.shape_keys.key_blocks}
    for k in sorted(set(ka) & set(kb)):
        if k == "Basis":
            continue
        dd = np.abs(np.array([v.co for v in ka[k].data])[ids] - np.array([v.co for v in kb[k].data])[:n]).max()
        print("INFO key %s differs by %.2e m" % (k, dd))
        diff, ok = max(diff, dd), ok and bool(dd <= ATOL)
    return diff, ok


def _cuero_tests():
    import cuero_ligero as cl
    from taller import cuero
    t = {"cuero_jubon_" + k: (lambda n=n, sd=sd: _cuero_jubon(n, sd)) for k, (n, sd) in
         dict(base=("jubon", cuero.SEED_JUBON), corse=("jubon_corse", cuero.SEED_CORSE), top=("jubon_top", cuero.SEED_TOP),
              chaleco=("jubon_chaleco", cuero.SEED_CHALECO)).items()}
    t["cuero_hombrera"] = _cuero_hombrera
    t["cuero_brazales"] = lambda: _cuero_slot("brazales_cuero", cl.bracers, "arms", cuero.SEED_BRAZALES, None)
    t["cuero_short"] = lambda: _cuero_slot("short_cuero", cl.legs, "legs", cuero.SEED_SHORT, None)
    for n, sd in (("botas_cuero", cuero.SEED_BOTAS), ("botas_cuero_altas", cuero.SEED_BOTAS_ALTAS), ("botas_cuero_rodilla", cuero.SEED_BOTAS_RODILLA)):
        t["cuero_" + n] = lambda n=n, sd=sd: _cuero_slot(n, cl.boots, "feet", sd, None)
    t["botas_rodillera_botas"] = _rodillera_botas
    t["cuero_peto_oso"] = lambda: _cuero_oso("peto_cuero_oso")
    t["cuero_faldon"] = lambda: _cuero_oso("faldon_tiras")
    return t


TESTS = {"sentada": sentada, "falda_tunica": falda_tunica, "falda_plisada": falda_plisada, "estola": estola, "muceta": muceta,
         "manga": manga, "tabardo": tabardo}
TESTS.update({n: (lambda n=n: _placas(n)) for n in PLACAS_SLOT})
TESTS.update(_cuero_tests())
TESTS["sit_lames"] = _sit_lames          # last: it removes and rebuilds the Sit keys of the cached old legs slot


def main():
    names = [a for a in ARGS if a in TESTS] or list(TESTS)
    bad = 0
    for n in names:
        t = time.time()
        diff, ok = TESTS[n]()
        print("DORADA %s %s %.2e m (%.0f s)" % (n, "OK" if ok else "FALLA", diff, time.time() - t))
        bad += not ok
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
