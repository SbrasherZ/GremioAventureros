"""Detail that runs along the edges of every part of a piece, drawn on its «Desgaste» UV: red = stitches, green = the line engraved
beside a plate's edge, blue = nearness to the edge. python -B costuras.py <piece.npz ...>  (from armaduras.py; writes costura_<piece>.png)
"""
import sys, os
import numpy as np
from PIL import Image
PX = 2048
STITCH = (.0048, .00065, .0068, .60)   # distance to the edge, half width, period, share sewn
LINE = (.0088, .0008)                  # engraved line: distance and half width
GREAT = .42                            # only the outline of plates this long round is engraved
SHORT = .07                            # edges shorter than this (rivets, buckles) get nothing


def components(a, b, n):
    dad = list(range(n))
    def root(i):
        while dad[i] != i: dad[i] = dad[dad[i]]; i = dad[i]
        return i
    for i, j in zip(a.tolist(), b.tolist()):
        i, j = root(i), root(j)
        if i != j: dad[i] = j
    return np.unique([root(i) for i in range(n)], return_inverse=True)[1]


def nearest(S, Q, reach=.0125):
    """Distance and index of the sample nearest to every point, `reach` at most: samples hashed in cells of that size."""
    lo = np.minimum(S.min(0), Q.min(0)) - 2 * reach; dim = (np.maximum(S.max(0), Q.max(0)) - lo) / reach + 4; dim = dim.astype(np.int64); code = lambda c: (c[:, 0] * dim[1] + c[:, 1]) * dim[2] + c[:, 2]
    cs = code(((S - lo) / reach).astype(np.int64)); o = np.argsort(cs); cs = cs[o]; cq = ((Q - lo) / reach).astype(np.int64); d = np.full(len(Q), reach ** 2); j = np.full(len(Q), -1)
    for off in np.stack(np.meshgrid(*[(-1, 0, 1)] * 3), -1).reshape(-1, 3):
        c = code(cq + off); a = np.searchsorted(cs, c); n = np.searchsorted(cs, c, "right") - a; k = np.where(n > 0)[0]; i = 0
        while len(k):
            p = o[a[k] + i]; e = ((S[p] - Q[k]) ** 2).sum(1); b = e < d[k]; d[k[b]] = e[b]; j[k[b]] = p[b]; i += 1; k = k[n[k] > i]
    return np.sqrt(d), j


def chains(E):
    """Border edges walked end to end."""
    near = {}
    for a, b in E: near.setdefault(a, []).append(b); near.setdefault(b, []).append(a)
    done = set(); out = []
    for a in sorted(near, key=lambda q: len(near[q]) == 2):
        for b in near[a]:
            if (min(a, b), max(a, b)) in done: continue
            c = [a, b]; done.add((min(a, b), max(a, b)))
            while len(near[c[-1]]) == 2:
                n = next((x for x in near[c[-1]] if (min(x, c[-1]), max(x, c[-1])) not in done), None)
                if n is None: break
                done.add((min(n, c[-1]), max(n, c[-1]))); c.append(n)
            out.append(c)
    return out


def piece(path):
    z = np.load(path); v, t, l, mat, uv = (z[k] for k in ("v", "t", "l", "m", "uv")); _, same = np.unique(np.round(v, 5), axis=0, return_inverse=True); w = same.reshape(-1)[t]
    e = np.sort(np.concatenate([w[:, [0, 1]], w[:, [1, 2]], w[:, [2, 0]]]), 1); f = np.tile(np.arange(len(t)), 3); o = np.lexsort((e[:, 1], e[:, 0])); e, f = e[o], f[o]; twin = (e[1:] == e[:-1]).all(1); a, b = f[:-1][twin], f[1:][twin]; ok = mat[a] == mat[b]
    part = components(a[ok], b[ok], len(t)); key = e[:, 0].astype(np.int64) * (w.max() + 1) + e[:, 1]; pos = np.zeros((w.max() + 1, 3)); pos[same.reshape(-1)] = v
    # texels: which triangle and where on it
    who = np.full((PX, PX), -1, np.int32); P = np.zeros((PX, PX, 3), np.float32); T = uv[l] * PX - .5
    for i, q in enumerate(T):
        lo = np.maximum(np.floor(q.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(q.max(0)).astype(int) + 2, PX); d = (q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1])
        if abs(d) < 1e-9 or (hi <= lo).any(): continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); x, y = x - q[0, 0], y - q[0, 1]; B = (x * (q[2, 1] - q[0, 1]) - y * (q[2, 0] - q[0, 0])) / d; C = (y * (q[1, 0] - q[0, 0]) - x * (q[1, 1] - q[0, 1])) / d; m = 1.0 / max(1, abs(d) ** .5) ; k = (B > -m) & (C > -m) & (B + C < 1 + m)
        s = who[lo[1]:hi[1], lo[0]:hi[0]]; k &= (s < 0) | ((B >= 0) & (C >= 0) & (B + C <= 1)); s[k] = i; A = v[t[i]]; P[lo[1]:hi[1], lo[0]:hi[0]][k] = (A[0] + B[..., None] * (A[1] - A[0]) + C[..., None] * (A[2] - A[0]))[k]
    out = np.zeros((PX, PX, 3), np.float32); tp = np.where(who >= 0, part[who], -1); flat = tp.ravel(); order = np.argsort(flat, kind="stable"); ends = np.searchsorted(flat[order], np.arange(part.max() + 2)); Pf = P.reshape(-1, 3); of = out.reshape(-1, 3); fp = part[f]
    for g in range(part.max() + 1):
        idx = order[ends[g]:ends[g + 1]]
        if len(idx) < 200: continue
        ks, n = np.unique(key[fp == g], return_counts=True); ks = ks[n == 1]
        if len(ks) < 4: continue
        pts, arc, size = [], [], []
        for c in chains([(int(k // (w.max() + 1)), int(k % (w.max() + 1))) for k in ks]):
            p = pos[c]; s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
            if s[-1] < SHORT: continue
            q = np.arange(0, s[-1], .0012); r = np.stack([np.interp(q, s, p[:, i]) for i in range(3)], 1); h = 4; pad = np.pad(r, ((h, h), (0, 0)), "wrap" if c[0] == c[-1] else "edge"); r = np.stack([np.convolve(pad[:, i], np.ones(2 * h + 1) / (2 * h + 1), "valid") for i in range(3)], 1); pts.append(r); arc.append(q); size.append(np.full(len(q), s[-1]))
        if not pts: continue
        d, j = nearest(np.concatenate(pts), Pf[idx]); s = np.concatenate(arc)[j]; whole = np.concatenate(size)[j]; whole = (whole > GREAT) & (whole >= whole.max() * .999); hit = j >= 0; narrow = np.percentile(d[hit], 92) < .0068 if hit.any() else True; soft = lambda x, r: np.clip((r - np.abs(x)) / .0003 + .5, 0, 1)
        of[idx, 0] = 0 if narrow else soft(d - STITCH[0], STITCH[1]) * np.clip((STITCH[3] / 2 - np.abs((s / STITCH[2]) % 1 - .5)) / .06 + .5, 0, 1); of[idx, 1] = whole * soft(d - LINE[0], LINE[1]); of[idx, 2] = np.clip(1 - d / .0125, 0, 1)
    name = os.path.basename(path)[2:-4]; Image.fromarray((out[::-1] * 255).astype(np.uint8)).save(os.path.join(os.path.dirname(path), f"costura_{name}.png")); print(name, part.max() + 1)


if __name__ == "__main__": [piece(p) for p in sys.argv[1:]]
