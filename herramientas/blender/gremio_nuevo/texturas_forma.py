"""Outline of the guild's shield, in a unit box with y down: the same as texturas.crest(), so the painted map fits the mesh."""
import math


def shield():
    p = [(0, 0), (.5, .035), (1, 0)] + [(.5 + .5 * math.cos(t * math.pi / 28) ** .8, .42 + .58 * math.sin(t * math.pi / 28)) for t in range(15)]
    out = p[:3] + p[3:-1] + [(.5, 1.0)] + [(1 - x, y) for x, y in p[3:-1][::-1]]
    return out
