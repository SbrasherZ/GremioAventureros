"""Colours, materials and rarity of a set (TALLER.md 2, Look): one palette by role, one mats(), one contrast check.

    LOOK = Look("de la Custodia", "Raro", PAL_CUSTODIA, tela="lino_fino", metal="oro", cuero="blanco")
    LOOK.chequea()                 # CONTRASTE lines; returns the failing pairs (dL* < CONTRAST_MIN): white on white does not pass
    LOOK.variante(cloth2=SKY)      # a seed: other colours for roles the base has, never another material (seed-keeps-base-material)
    m = LOOK.mats()                # {role: material}, 2K Poly Haven maps (pp.pbr_mat), inside Blender only

Roles: cloth, cloth2 (second cloth: tabard, stole, accent), trim (woven trim, cord, piping), metal, leather, leather2, emblem.
Fabric, metal and leather numbers are the Custodia's and the Peregrino's (approved), moved without change.
`python taller/look.py` (no Blender): contrast self-check on the two healers' palettes and the 2K map files.
"""
import math
import os

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
TEX_DIR = os.path.join(DIR, "descargas", "polyhaven")

ROLES = ("cloth", "cloth2", "trim", "metal", "leather", "leather2", "emblem")
KIND = dict(cloth="tela", cloth2="tela", trim="ribete", emblem="tela", metal="metal", leather="cuero", leather2="cuero")
CONTRAST_MIN = 12.0             # dL* between adjacent roles (TALLER 2; bone linen on bone leather: 1.5, gold trim on it: 15)
PAIRS = (("trim", "cloth"), ("cloth", "leather"), ("cloth2", "cloth"), ("trim", "cloth2"))     # adjacent by default
RAREZAS = ("Comun", "PocoComun", "Raro", "Epico")

# fabrics: Custodia LINEN_* (author 2026-12-06: finer weave, softer relief, some sheen), femenina_faldas.FABRICS (lana, raso, terciopelo)
TELAS = dict(
    lino_fino=dict(src="rough_linen", rep=9.0, nor=1.1, mix=0.28, grain=2.4, rough=(0.55, 0.86), sheen=0.32),
    seda=dict(src="crepe_satin", rep=5.0, nor=1.8, mix=0.40, grain=3.5, rough=(0.46, 0.78), sheen=0.32),
    lana=dict(src="poly_wool_herringbone", rep=2.0, nor=1.6, mix=0.8, alb=True, sheen=0.25),
    raso=dict(src="crepe_satin", rep=3.0, nor=0.8, mix=0.25, rough=(0.22, 0.45), sheen=0.25),
    terciopelo=dict(src="velour_velvet", rep=3.0, nor=1.2, mix=0.5, rough=(0.80, 1.0), sheen=1.0),
)
# woven metal-thread trim: Custodia gold_cloth_cfg, Peregrino silver_cloth_cfg
RIBETES = dict(oro=dict(src="rough_linen", rep=5.5, nor=1.8, mix=0.45, grain=3.5, rough=(0.38, 0.68), sheen=0.35),
               plata=dict(src="rough_linen", rep=7.5, nor=1.5, mix=0.38, grain=3.0, rough=(0.36, 0.66), sheen=0.36))
RIBETES.update(bronce=RIBETES["oro"], hierro=RIBETES["plata"])
# metals (on pp.SOFT["acero_borde"]): Custodia gold, Peregrino silver; bronze and iron with the gold's / silver's finish
METALES = dict(
    oro=dict(col=(0.80, 0.64, 0.30), grain=3.0, mix=0.40, nor=1.2, rough=(0.22, 0.48), emit=0.16),
    plata=dict(col=(0.769, 0.792, 0.831), grain=3.0, mix=0.35, nor=1.1, rough=(0.24, 0.48), emit=0.06),
    bronce=dict(col=(0.62, 0.40, 0.22), grain=3.2, mix=0.42, nor=1.3, rough=(0.26, 0.56), emit=0.0),
    hierro=dict(col=(0.40, 0.40, 0.43), grain=3.0, mix=0.35, nor=1.1, rough=(0.30, 0.58), emit=0.0),
)
# leathers (on adornos.LEATHER): Peregrino brown (campana_sanador), Custodia white (rep x2, low relief, no blotches)
CUEROS = dict(pardo=dict(rep=3.5, nor=1.1, mix=0.55, grain=3.2, rough=(0.45, 0.78)),
              blanco=dict(rep=6.0, nor=0.6, mix=0.20, grain=2.4, rough=(0.46, 0.74)))
# knobs per rarity (TALLER 2): trim, metal, emblems, embroidery, skirt pleats, hem waves, extra pieces a seed may add
PERILLAS = dict(
    Comun=dict(ribete="ninguno", metal="hierro", emblemas=0, bordado=False, tablas=0, ondas=0, extras=()),
    PocoComun=dict(ribete="simple", metal="bronce", emblemas=0, bordado=False, tablas=8, ondas=5, extras=("estola",)),
    Raro=dict(ribete="doble", metal="plata", emblemas=1, bordado=True, tablas=16, ondas=7, extras=("estola", "tabardo")),
    Epico=dict(ribete="oro", metal="oro", emblemas=2, bordado=True, tablas=16, ondas=7, extras=("estola", "tabardo", "capa")),
)

PAL_CUSTODIA = dict(cloth=(0.86, 0.83, 0.76), cloth2=(0.88, 0.85, 0.78), trim=(0.78, 0.62, 0.28), metal=(0.80, 0.64, 0.30),
                    leather=(0.86, 0.80, 0.68), leather2=(0.83, 0.80, 0.74), emblem=(0.78, 0.62, 0.28))
PAL_PEREGRINO = dict(cloth=(0.95, 0.95, 0.93), cloth2=(0.95, 0.95, 0.93), trim=(0.737, 0.765, 0.808), metal=(0.769, 0.792, 0.831),
                     leather=(0.478, 0.322, 0.200), leather2=(0.361, 0.231, 0.133), emblem=(0.561, 0.596, 0.651))


def lstar(rgb):
    """CIE L* of an sRGB colour (0-1): the lightness the eye compares (Y from the linear channels, Rec. 709)."""
    lin = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb[:3]]
    y = 0.2126 * lin[0] + 0.7152 * lin[1] + 0.0722 * lin[2]
    return 116.0 * y ** (1 / 3) - 16.0 if y > 216 / 24389 else y * 24389 / 27


def maps_2k(src):
    """The 2K Poly Haven files a fabric/leather/metal source needs (memory textures-2k-always): missing paths."""
    need = ["%s_rough_2k.jpg" % src, "%s_nor_gl_2k.jpg" % src]
    return [n for n in need if not os.path.exists(os.path.join(TEX_DIR, n))]


class Look:
    """A set's look. paleta: {role: sRGB}; tela / metal / cuero: keys of TELAS / METALES / CUEROS (None: the set has none);
    pares: adjacent roles (a, b) or (a, b, via) when a trim or relief `via` sits between them (then a-via and via-b are checked)."""

    def __init__(self, nombre, rareza, paleta, tela="lino_fino", metal=None, cuero=None, pares=PAIRS, prefijo=None):
        assert rareza in RAREZAS, rareza
        assert tela in TELAS and (metal is None or metal in METALES) and (cuero is None or cuero in CUEROS), (tela, metal, cuero)
        self.nombre, self.rareza, self.tela, self.metal, self.cuero = nombre, rareza, tela, metal, cuero
        self.paleta = {r: tuple(c) for r, c in paleta.items() if self._has(r)}
        self.pares = [p for p in pares if all(r in self.paleta for r in p)]
        self.perillas = dict(PERILLAS[rareza], metal=metal or PERILLAS[rareza]["metal"])
        self.prefijo = prefijo or "".join(c for c in nombre.lower().replace(" ", "_") if c.isalnum() or c == "_") + "_"

    def _has(self, role):
        k = KIND[role]
        return (k != "metal" or self.metal) and (k != "cuero" or self.cuero) and (k != "ribete" or self.metal)

    def variante(self, **colores):
        """A seed: the same materials with other colours. A role the base does not have is refused (cloth set, no leather)."""
        extra = set(colores) - set(self.paleta)
        if extra:
            raise ValueError("la semilla agrega %s, que la base %s no tiene" % (sorted(extra), self.nombre))
        v = Look(self.nombre, self.rareza, dict(self.paleta, **colores), self.tela, self.metal, self.cuero, self.pares, self.prefijo)
        return v

    def contraste(self):
        """[(a, b, dL*)] for every adjacent pair (a via is expanded to its two sides)."""
        out = []
        for p in self.pares:
            for a, b in ([(p[0], p[2]), (p[2], p[1])] if len(p) == 3 else [p]):
                out.append((a, b, abs(lstar(self.paleta[a]) - lstar(self.paleta[b]))))
        return out

    def chequea(self, quiet=False):
        """Prints CONTRASTE a/b dL* and FALLA for dL* < CONTRAST_MIN, and MAPAS for missing 2K files. Returns the failures."""
        bad = [(a, b, d) for a, b, d in self.contraste() if d < CONTRAST_MIN]
        srcs = {TELAS[self.tela]["src"]} | ({RIBETES[self.metal]["src"], "blue_metal_plate"} if self.metal else set()) \
            | ({"brown_leather"} if self.cuero else set())
        missing = [m for s in sorted(srcs) for m in maps_2k(s)]
        if not quiet:
            for a, b, d in self.contraste():
                print("CONTRASTE %s %s/%s dL*=%.1f %s" % (self.nombre, a, b, d, "ok" if d >= CONTRAST_MIN else "FALLA < %.0f" % CONTRAST_MIN))
            for m in missing:
                print("MAPAS %s falta %s" % (self.nombre, m))
        return bad + [("mapa", m, 0.0) for m in missing]

    def mats(self):
        """{role: material} with pp.pbr_mat (2K maps where downloaded); cloth gets adornos.wrinkle. Blender only."""
        import adornos
        import armadura_peto_placas as pp
        import armadura_tela as at
        out = {}
        for role, col in self.paleta.items():
            name, k = self.prefijo + role, KIND[role]
            if k == "tela":
                cfg = dict(TELAS[self.tela])
                sheen = cfg.pop("sheen", 0.0)
                out[role] = pp.pbr_mat(name, dict(at.DECOR_BORDE, col=col, emit=0.0, **cfg), sheen=sheen)
                adornos.wrinkle(out[role])
            elif k == "ribete":
                cfg = dict(RIBETES[self.metal])
                sheen = cfg.pop("sheen", 0.0)
                out[role] = pp.pbr_mat(name, dict(at.DECOR_BORDE, col=col, emit=0.0, **cfg), sheen=sheen)
                adornos.wrinkle(out[role])
            elif k == "metal":
                out[role] = pp.pbr_mat(name, dict(pp.SOFT["acero_borde"], **dict(METALES[self.metal], col=col)))
            else:
                out[role] = pp.pbr_mat(name, dict(adornos.LEATHER, col=col, **CUEROS[self.cuero]))
            out[role]["rareza"] = self.rareza
        return out


def self_check():
    good = Look("de la Custodia", "Raro", PAL_CUSTODIA, metal="oro", cuero="blanco",
                pares=(("trim", "cloth"), ("cloth", "leather", "trim")))
    assert not good.chequea(), "the approved Custodia (gold trim between linen and leather) must pass"
    white = Look("custodia sin ribete", "Raro", PAL_CUSTODIA, metal="oro", cuero="blanco", pares=(("cloth", "leather"),))
    bad = white.chequea()
    assert bad and bad[0][2] < 3.0, "bone linen on bone leather is white on white"
    cord = Look("peregrino cordon blanco", "PocoComun", dict(PAL_PEREGRINO, trim=(0.94, 0.93, 0.90)), metal="plata", cuero="pardo")
    assert ("trim", "cloth") in [(a, b) for a, b, _ in cord.chequea()], "a white cord on white linen must fail"
    assert not Look("del Peregrino", "PocoComun", PAL_PEREGRINO, metal="plata", cuero="pardo",
                    pares=(("trim", "cloth"), ("cloth", "leather"))).chequea()
    try:
        Look("tela sola", "Comun", dict(cloth=(0.5, 0.3, 0.2), trim=(0.9, 0.8, 0.3))).variante(leather=(0.4, 0.2, 0.1))
        raise AssertionError("a seed must not add leather to a cloth set")
    except ValueError as e:
        print("SEMILLA rechazada:", e)
    assert abs(lstar((1, 1, 1)) - 100) < 1e-6 and abs(lstar((0.5, 0.5, 0.5)) - 53.39) < 0.05 and math.isclose(lstar((0, 0, 0)), 0.0)
    print("LOOK self-check OK")


if __name__ == "__main__":
    self_check()
