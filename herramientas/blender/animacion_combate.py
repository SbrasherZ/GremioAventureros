"""Living combat stance of a class: entry, loop and exit, keyed on the rig of animacion_tajo.

  blender -b salida/Personajes/humano_<m|f>.blend --python animacion_combate.py -- <out dir> <m|f> <Guerrero|Ladron|LadronUna|Caballero|Luchador|Tirador|Hechicero|Brujo|Sanador|Ninja> [sheet] [export]

The stance is never still, and nothing in it beats together: tense breathing, the weight drawing a flat eight between the
feet, the blade trailing the body, a fine tremor of held muscles, and small involuntary acts once a loop (the grip closing
again, the back foot settling, glances). The pelvis leads; chest, head, arms and blade follow later, in that order.
The entry blends onto the loop already moving and the exit leaves from it, so neither has a stop in the seam.
"""
import math
import os
import sys

import bpy
from mathutils import Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import animacion_tajo as A

N, IN, OUT = 240, 22, 30          # frames at 30 fps; each class sets its own (CLASSES)
CH = ("hr", "hf", "hu", "hy", "hp", "ho", "cy", "cp", "co", "ly", "lp")
# channel groups in the order the body moves into the stance: start and end (share of the take)
WHEN = {"h": (0, .72), "c": (.08, .84), "l": (0, .5), "a": (.12, .95), "g": (.2, 1), "gl": (.2, 1), "cu": (.2, .9)}

GUARD = {   # blade forward from the right hip, left shoulder to the enemy, weight between the feet, back heel light
    "hr": .02, "hf": -.02, "hu": -.13, "hy": -24, "hp": 6, "ho": 0, "cy": -34, "cp": 12, "co": 0, "ly": 0, "lp": 5,
    "ar": (.25, .62, -.62, .70), "pr": (.8, -.3, -.6, 0), "al": (-.30, .75, -.35, .66), "pl": (-.6, 0, -.9, 0),
    "g": (22, 72), "gl": (0, 80), "cu": (.35, 1), "L": (-.13, .25, 0, 6, 0), "R": (.17, -.25, 0, -52, 8)}
STAND = {
    "hr": 0, "hf": 0, "hu": -.008, "hy": 0, "hp": 0, "ho": 0, "cy": 0, "cp": 1, "co": 0, "ly": 0, "lp": 0,
    "ar": (.24, .10, -1, .95), "pr": (.4, -1, -.1, 0), "al": (-.24, .10, -1, .95), "pl": (-.4, -1, -.1, 0),
    "g": (0, 80), "gl": (0, 80), "cu": (.35, 1), "L": (-.09, 0, 0, 8, 0), "R": (.09, 0, 0, -8, 0)}
FEMALE = {  # narrower base, more hip under the turn, elbows nearer
    "hr": .03, "hu": -.115, "hy": -28, "ho": 3, "cp": 10, "co": -2, "ar": (.20, .64, -.62, .68), "al": (-.24, .78, -.36, .62),
    "L": (-.09, .24, 0, 4, 0), "R": (.13, -.23, 0, -50, 14)}


def bump(t, at, half):
    d = abs((t - at + N / 2) % N - N / 2)
    return .5 + .5 * math.cos(math.pi * d / half) if d < half else 0.0


def live(S, t):
    w = 2 * math.pi / N
    s = lambda n, lag=0, ph=0: math.sin(n * w * (t - lag) + ph)

    def breath(lag=0):            # five a loop, in slower than out
        p = 5 * w * (t - lag)
        return math.sin(p + .45 * math.sin(p))
    settle, grip = bump(t, 150, 20), bump(t, 64, 11)
    tremor = lambda ph: .55 * s(31, 0, ph) + .45 * s(43, 0, 2 * ph)
    d = dict(S)
    d["hr"] += .015 * s(1) + .005 * s(3, 0, 1) - .014 * settle
    d["hf"] += .012 * s(2, 0, .5) + .004 * s(5, 0, 2)
    d["hu"] += -.007 * s(2, 0, 2) + .004 * breath() - .010 * settle
    d["hy"] += 1.6 * s(1, 4) + .7 * s(3, 4) + 1.5 * settle
    d["hp"] += .6 * s(2, 3) - .5 * breath(1)
    d["ho"] += 1.1 * s(1, 5)
    d["cy"] += 2.0 * s(1, 9) + .9 * s(3, 8)
    d["cp"] += -2.0 * breath(3) + .8 * s(2, 7) + .12 * tremor(0)
    d["co"] += -1.0 * s(1, 9) + 1.4 * bump(t, 205, 24)
    # the eyes stay on the enemy; quick looks at the hands and past the shoulder, held for a moment
    look = lambda a, b: A.spline({a: 0, a + 5: 1, b: 1, b + 7: 0}, t)
    d["ly"] += 1.2 * s(2, 12) - 5 * look(98, 112) + 3 * look(186, 196)
    d["lp"] += .9 * breath(6) + 3.5 * look(98, 112) + .6 * s(3, 12)

    def arm(v, r, f, u, reach):
        return (v[0] + r, v[1] + f, v[2] + u, v[3] + reach)
    d["ar"] = arm(S["ar"], .016 * s(2, 13) + .003 * tremor(1), .012 * s(1, 12), .030 * breath(5) + .018 * s(3, 13) - .035 * grip,
                  .010 * s(1, 14) + .008 * breath(6))
    d["al"] = arm(S["al"], .022 * s(1, 14), .018 * s(3, 14), .034 * breath(6) + .020 * s(2, 15) + .003 * tremor(2),
                  .016 * s(2, 14) - .02 * settle)
    d["g"] = (S["g"][0] + 2.2 * s(2, 17) + 5 * grip + .5 * tremor(3),
              S["g"][1] + 2.4 * s(1, 18) + 1.6 * breath(9) + .8 * tremor(4) - 5 * bump(t, 68, 14))
    d["cu"] = (S["cu"][0] + .07 * s(2, 18) + .10 * bump(t, 120, 16), S["cu"][1] - .16 * grip + .03 * bump(t, 80, 12))
    L, R = S["L"], S["R"]
    d["L"] = L
    d["R"] = (*R[:3], R[3] + 5 * settle, R[4] + 2.0 * s(1, 2) + 9 * settle)   # turns and rolls on its ball
    return d


NINJA = {   # coiled low on the balls of the feet, trunk along the front thigh, both daggers held blade down the forearm
    "hr": 0, "hf": .01, "hu": -.25, "hy": -20, "hp": 16, "ho": 0, "cy": -14, "cp": 36, "co": 0, "ly": 0, "lp": 5,
    "ar": (.56, .62, -.14, .58), "pr": (.8, -.5, -.3, 0), "al": (-.28, .86, .30, .60), "pl": (-.9, 0, -.4, 0),
    "g": (24, 62), "gl": (14, 62), "cu": (1, 1), "L": (-.17, .26, 0, 10, 10), "R": (.21, -.25, 0, -42, 24)}
NINJA_F = {
    "hu": -.235, "hy": -26, "ho": 4, "cp": 32, "co": -3, "ar": (.50, .64, -.18, .58), "al": (-.26, .88, .26, .60),
    "L": (-.12, .27, 0, 6, 12), "R": (.16, -.25, 0, -40, 28)}


def live_ninja(S, t):
    """Never settles: springs on the balls of the feet, slides from side to side, taps, darts looks, rolls a wrist."""
    w = 2 * math.pi / N
    s = lambda n, lag=0, ph=0: math.sin(n * w * (t - lag) + ph)

    def spring(lag=0):            # quick springs that swell and fade, so no two are alike
        return s(7, lag) * (.62 + .38 * s(2, lag, 1))
    d = dict(S)
    slide = lambda lag=0: s(2, lag) + .28 * s(3, lag, 1)
    tapL, tapR = bump(t, 52, 7), bump(t, 128, 8)
    roll, reach = bump(t, 92, 12), bump(t, 150, 13)
    look = lambda a, b: A.spline({a: 0, a + 3: 1, b: 1, b + 4: 0}, t)
    d["hr"] += .034 * slide() + .012 * tapL - .012 * tapR
    d["hf"] += .012 * s(3, 0, 2) + .014 * reach
    d["hu"] += .010 * spring() - .012 * abs(slide()) - .012 * (tapL + tapR)
    d["hy"] += 3.2 * slide(4)
    d["hp"] += 1.0 * spring(1)
    d["ho"] += 2.4 * slide(3)
    d["cy"] += 4.0 * slide(7) + 4 * reach
    d["cp"] += -1.6 * spring(3) + 1.1 * s(5, 3) + 1.5 * reach
    d["co"] += -3.0 * slide(6)
    d["ly"] += -1.2 * slide(9) + 9 * look(30, 40) - 8 * look(108, 116)
    d["lp"] += .8 * spring(6) + 3 * look(108, 116) - 2 * look(30, 40)

    def arm(v, r, f, u, reach):
        return (v[0] + r, v[1] + f, v[2] + u, v[3] + reach)
    d["ar"] = arm(S["ar"], .05 * slide(10) - .05 * roll, .05 * s(3, 9) + .12 * roll, .035 * spring(5) + .03 * s(5, 6) + .08 * roll, .03 * s(3, 11))
    d["al"] = arm(S["al"], .06 * slide(9), .03 * s(3, 12), .035 * spring(6) + .035 * s(2, 12, 1), .03 * s(3, 8, 2) + .11 * reach)
    d["g"] = (S["g"][0] + 5 * s(3, 13) + 34 * roll, S["g"][1] + 3 * spring(9))
    d["gl"] = (S["gl"][0] + 5 * s(2, 14) - 12 * reach, S["gl"][1] + 3 * spring(10))
    d["cu"] = (1 - .10 * bump(t, 20, 8), 1 - .10 * bump(t, 104, 8))
    L, R = S["L"], S["R"]         # the heels ride the springs; now and then a foot lifts and sets down again
    d["L"] = (*L[:2], .028 * tapL, L[3] + 4 * tapL, L[4] + 3 * spring() + 5 * tapL)
    d["R"] = (*R[:2], .030 * tapR, R[3] - 5 * tapR, R[4] + 3 * spring(1) + 5 * tapR)
    return d


THIEF = {   # the stalker: side on, feet almost in line, weight back; one blade before the face, the other hidden behind the hip
    "hr": 0, "hf": -.06, "hu": -.115, "hy": -46, "hp": 4, "ho": 0, "cy": -54, "cp": 14, "co": 0, "ly": 0, "lp": 7,
    "ar": (.62, .10, -.62, .70), "pr": (.6, -.8, -.2, 0), "al": (-.42, .80, .36, .52), "pl": (-.6, 0, -.9, 0),
    "g": (20, 62), "gl": (-20, 64), "cu": (1, 1), "L": (-.05, .17, 0, -10, 0), "R": (.07, -.20, 0, -62, 6)}
THIEF_F = {"hf": -.055, "hu": -.105, "hy": -50, "ho": 4, "cp": 12, "co": -3, "al": (-.36, .84, .32, .52), "L": (-.03, .17, 0, -8, 0), "R": (.05, -.20, 0, -62, 10)}
# with one dagger it is the hidden one: the empty hand feels ahead, open and a little lower
ONE = {"al": (-.36, .88, .10, .60), "gl": (-14, 90), "cu": (.22, 1)}


def live_thief(S, t):
    """Measures the prey: a slow weave over the back leg, held breath, then something small and quick."""
    w = 2 * math.pi / N
    s = lambda n, lag=0, ph=0: math.sin(n * w * (t - lag) + ph)

    def breath(lag=0):            # quiet, four a loop, long out
        p = 4 * w * (t - lag)
        return math.sin(p + .5 * math.sin(p))
    weave = lambda lag=0: s(1, lag) + .35 * s(2, lag, .8)
    feint, roll, creep = bump(t, 72, 9), bump(t, 158, 13), A.spline({96: 0, 108: 1, 132: 1, 146: 0}, t)
    look = lambda a, b: A.spline({a: 0, a + 4: 1, b: 1, b + 6: 0}, t)
    tremor = lambda ph: .55 * s(29, 0, ph) + .45 * s(37, 0, 2 * ph)
    d = dict(S)
    d["hr"] += .022 * weave()
    d["hf"] += .014 * s(2, 0, 2) + .022 * creep + .012 * feint
    d["hu"] += .003 * breath() - .010 * creep - .008 * s(2, 0, .4)
    d["hy"] += 2.6 * weave(4) + 2.5 * feint
    d["hp"] += .8 * s(2, 3)
    d["ho"] += 1.8 * weave(4)
    d["cy"] += 3.6 * weave(9) + 6 * feint - 2 * roll
    d["cp"] += -1.2 * breath(3) + 1.4 * creep + .08 * tremor(0)
    d["co"] += -2.2 * weave(8)
    d["ly"] += -1.0 * weave(12) + 4 * look(20, 34)
    d["lp"] += .5 * breath(6) + 2.5 * look(20, 34) - 1.5 * creep

    def arm(v, r, f, u, reach):
        return (v[0] + r, v[1] + f, v[2] + u, v[3] + reach)
    d["ar"] = arm(S["ar"], .03 * weave(13) + .05 * roll, .03 * s(2, 12), .018 * breath(6) + .02 * s(3, 12), .012 * s(2, 14) - .02 * roll)
    d["al"] = arm(S["al"], .045 * weave(12) + .03 * feint, .02 * s(3, 12), .022 * breath(5) + .035 * s(2, 13, 1) - .05 * creep, .016 * s(2, 11) + .13 * feint)
    d["g"] = (S["g"][0] + 3 * s(2, 15) + 30 * roll, S["g"][1] + 2 * s(1, 16) + .5 * tremor(2))
    d["gl"] = (S["gl"][0] + 5 * s(1, 15) + 14 * feint, S["gl"][1] + 3 * s(2, 15) + .5 * tremor(4))
    d["cu"] = (S["cu"][0] - .10 * bump(t, 186, 9) + (.10 * s(2, 16) if S["cu"][0] < .5 else 0), 1 - .12 * bump(t, 44, 9))
    L, R = S["L"], S["R"]         # the front foot creeps ahead on the floor and comes back
    d["L"] = (L[0], L[1] + .035 * creep, .008 * (bump(t, 102, 7) + bump(t, 139, 8)), L[3] + 3 * creep, L[4])
    d["R"] = (*R[:3], R[3] + 2 * s(1, 2), R[4] + 1.5 * s(1, 2) + 5 * creep)
    return d


def parts():
    """What the six stances below share: slow sines on whole cycles of the loop, breath, looks and arms by small offsets."""
    w = 2 * math.pi / N
    s = lambda n, t, ph=0: math.sin(n * w * t + ph)

    def breath(n, t):             # in slower than out
        p = n * w * t
        return math.sin(p + .45 * math.sin(p))
    look = lambda t, a, b: A.spline({a: 0, a + 5: 1, b: 1, b + 7: 0}, t)
    arm = lambda v, r, f, u, reach=0: (v[0] + r, v[1] + f, v[2] + u, v[3] + reach)
    return s, breath, look, arm


KNIGHT = {  # a wall: wide and heavy behind the shield, the mace cocked over the back shoulder
    "hr": 0, "hf": -.03, "hu": -.15, "hy": -30, "hp": 6, "ho": 0, "cy": -40, "cp": 13, "co": 0, "ly": 0, "lp": 8,
    "ar": (.74, .02, -.36, .56), "pr": (.4, -.8, -.7, 0), "al": (-.02, .95, -.22, .62), "pl": (-.9, 0, -.7, 0),
    "g": (62, 78), "gl": (0, 86), "cu": (1, 1), "L": (-.16, .25, 0, 4, 0), "R": (.20, -.25, 0, -56, 4)}
KNIGHT_F = {"hu": -.13, "hy": -33, "ho": 3, "cp": 11, "co": -2, "L": (-.12, .24, 0, 2, 0), "R": (.16, -.24, 0, -54, 8)}


def live_knight(S, t):
    """Slow and planted: deep breaths lift the board, the weight sinks into the back leg, the mace is weighed once a loop."""
    s, breath, look, arm = parts()
    sink, heft, brace = bump(t, 140, 30), bump(t, 60, 20), bump(t, 200, 18)
    d = dict(S)
    d["hr"] += .012 * s(1, t) + .010 * sink
    d["hf"] += .010 * s(2, t, .5) - .016 * sink
    d["hu"] += .004 * breath(4, t) - .012 * sink - .010 * brace
    d["hy"] += 1.3 * s(1, t - 4) - 1.5 * sink
    d["hp"] += .5 * s(2, t - 3)
    d["cy"] += 1.8 * s(1, t - 10) + 2.5 * brace - 2 * heft
    d["cp"] += -2.1 * breath(4, t - 3) + 1.8 * brace
    d["co"] += -1.0 * s(1, t - 9)
    d["ly"] += 1.0 * s(2, t - 13) - 5 * look(t, 88, 104)
    d["lp"] += .8 * breath(4, t - 6) - 1.5 * brace
    d["ar"] = arm(S["ar"], .02 * s(1, t - 13), .02 * s(2, t - 13), .03 * breath(4, t - 6) + .10 * heft, .02 * s(1, t - 14))
    d["al"] = arm(S["al"], .015 * s(1, t - 14), .01 * s(2, t - 12), .035 * breath(4, t - 5) + .07 * brace, .012 * s(2, t - 14) - .04 * brace)
    d["g"] = (S["g"][0] + 3 * s(1, t - 17), S["g"][1] + 3 * s(2, t - 18) - 9 * heft)
    d["cu"] = (1, 1 - .14 * bump(t, 76, 10))
    d["R"] = (*S["R"][:3], S["R"][3] + 3 * sink, S["R"][4] + 1.5 * s(1, t - 2) - 3 * sink)
    return d


BRAWLER = {  # a boxer: chin down behind the fists, elbows in, on the balls of the feet
    "hr": .01, "hf": 0, "hu": -.105, "hy": -28, "hp": 5, "ho": 0, "cy": -34, "cp": 15, "co": 0, "ly": 0, "lp": 11,
    "ar": (.10, .72, .10, .46), "pr": (.75, .1, -1, 0), "al": (-.02, .90, .16, .62), "pl": (-.6, .1, -1, 0),
    "g": (38, 90), "gl": (-38, 90), "cu": (1, 1), "L": (-.12, .20, 0, -4, 8), "R": (.15, -.21, 0, -46, 20)}
BRAWLER_F = {"hu": -.095, "hy": -31, "ho": 3, "cp": 13, "co": -2, "L": (-.09, .19, 0, -4, 10), "R": (.12, -.20, 0, -44, 24)}


def live_brawler(S, t):
    """Bounces: quick springs off both feet that swell and fade, the head slipping side to side, two feints of the lead hand."""
    s, breath, look, arm = parts()
    spring = lambda lag=0: s(8, t - lag) * (.62 + .38 * s(2, t - lag, 1))
    slip = lambda lag=0: s(2, t - lag) + .3 * s(3, t - lag, 1)
    feint, twitch = bump(t, 58, 8), bump(t, 138, 8)
    d = dict(S)
    d["hr"] += .022 * slip()
    d["hf"] += .010 * s(3, t, 2) + .012 * feint
    d["hu"] += .009 * spring() - .008 * abs(slip())
    d["hy"] += 2.2 * slip(4) + 2 * feint - 3 * twitch
    d["ho"] += 1.6 * slip(3)
    d["cy"] += 3.2 * slip(7) + 4 * feint - 5 * twitch
    d["cp"] += -1.3 * spring(3) + 1.0 * feint
    d["co"] += 3.2 * slip(6)
    d["ly"] += -1.0 * slip(9)
    d["lp"] += .7 * spring(6)
    d["ar"] = arm(S["ar"], .03 * slip(9), .03 * s(3, t - 9), .035 * spring(5) + .03 * s(2, t - 8), .02 * s(3, t - 11) + .05 * twitch)
    d["al"] = arm(S["al"], .04 * slip(9), .02 * s(3, t - 12), .035 * spring(6) + .04 * s(2, t - 10, 1), .02 * s(3, t - 8, 2) + .13 * feint)
    d["g"] = (S["g"][0] + 5 * s(3, t - 13), 90)
    d["gl"] = (S["gl"][0] + 5 * s(2, t - 14) + 14 * feint, 90)
    d["cu"] = (1 - .10 * bump(t, 24, 9), 1 - .10 * bump(t, 104, 9))
    d["L"] = (*S["L"][:3], S["L"][3], S["L"][4] + 3 * spring())
    d["R"] = (*S["R"][:3], S["R"][3], S["R"][4] + 3 * spring(1))
    return d


ARCHER = {  # tall and side on, the bow (the right hand holds it in the game) out ahead and low, the other hand by the ribs, ready to nock
    "hr": 0, "hf": -.01, "hu": -0.067, "hy": 38, "hp": 2, "ho": 0, "cy": 46, "cp": 5, "co": 0, "ly": 0, "lp": 3,
    "ar": (.52, .80, -.42, .84), "pr": (.9, -.2, -.5, 0), "al": (.35, .80, -.38, .60), "pl": (-.8, -.1, -.7, 0),
    "g": (74, 82), "gl": (-30, 90), "cu": (.45, 1), "R": (.10, .22, 0, -6, 0), "L": (-.13, -.20, 0, 58, 4)}
ARCHER_F = {"hu": -0.060, "hy": 42, "ho": -3, "cp": 3, "co": 2, "R": (.07, .21, 0, -4, 0), "L": (-.10, -.20, 0, 58, 8)}


def live_archer(S, t):
    """Quiet, almost holding its breath: the eyes do the work, sweeping the field; the fingers rub, waiting for the string."""
    s, breath, look, arm = parts()
    nock, rise = bump(t, 150, 22), A.spline({40: 0, 58: 1, 92: 1, 112: 0}, t)
    d = dict(S)
    d["hr"] += .010 * s(1, t)
    d["hf"] += .012 * s(1, t, 1.2)
    d["hu"] += .003 * breath(4, t) + .006 * rise
    d["hy"] += 1.6 * s(1, t - 4)
    d["cy"] += 2.4 * s(1, t - 9) + 2 * rise
    d["cp"] += -1.3 * breath(4, t - 3) - 1.2 * rise
    d["co"] += 1.0 * s(1, t - 8)
    d["ly"] += 1.0 * s(2, t - 12) + 11 * look(t, 48, 66) - 9 * look(t, 76, 92)
    d["lp"] += .5 * breath(4, t - 6) - 2 * rise
    d["ar"] = arm(S["ar"], .02 * s(1, t - 13), .012 * s(2, t - 12), .02 * breath(4, t - 5) + .10 * rise, .010 * s(1, t - 14))
    d["al"] = arm(S["al"], .02 * s(2, t - 13) + .16 * nock, .02 * s(1, t - 12) + .10 * nock, .025 * breath(4, t - 6) + .18 * nock, .02 * s(1, t - 10))
    d["g"] = (S["g"][0] + 3 * s(1, t - 16), S["g"][1] + 2 * s(2, t - 17))
    d["gl"] = (S["gl"][0] + 6 * s(2, t - 15), 90)
    d["cu"] = (S["cu"][0] + .12 * s(6, t) * (.5 + .5 * s(1, t)) + .15 * nock, 1 - .10 * bump(t, 24, 10))
    d["L"] = (*S["L"][:3], S["L"][3] + 2 * s(1, t - 2), S["L"][4] + 1.5 * s(1, t - 2))
    return d


MAGE = {  # proud and upright, side on; the staff stood ahead, the free palm raised at the enemy
    "hr": 0, "hf": -.02, "hu": -.06, "hy": -34, "hp": 0, "ho": 0, "cy": -40, "cp": 1, "co": 0, "ly": 0, "lp": 3,
    "ar": (.50, .68, -.50, .64), "pr": (.8, -.4, -.5, 0), "al": (-.30, .94, -.08, .80), "pl": (-.8, -.1, -.8, 0),
    "g": (38, 80), "gl": (-34, 90), "cu": (.12, 1), "L": (-.06, .19, 0, 0, 0), "R": (.10, -.18, 0, -56, 6)}
MAGE_F = {"hu": -.055, "hy": -38, "ho": 4, "cp": -1, "co": -3, "L": (-.04, .19, 0, 0, 0), "R": (.07, -.18, 0, -54, 10)}


def live_mage(S, t):
    """Flows without a corner: the raised hand draws slow figures and its fingers open and close, as if feeling the mana."""
    s, breath, look, arm = parts()
    gather = A.spline({120: 0, 146: 1, 172: 1, 204: 0}, t)
    d = dict(S)
    d["hr"] += .016 * s(1, t)
    d["hf"] += .008 * s(2, t, .7)
    d["hu"] += .006 * breath(3, t) + .006 * gather
    d["hy"] += 2.0 * s(1, t - 5)
    d["ho"] += 1.0 * s(1, t - 5)
    d["cy"] += 3.0 * s(1, t - 11) - 3 * gather
    d["cp"] += -1.6 * breath(3, t - 4) - 2.0 * gather
    d["co"] += -1.6 * s(1, t - 10)
    d["ly"] += 1.2 * s(1, t - 15) + 4 * look(t, 60, 80)
    d["lp"] += .6 * breath(3, t - 8) - 1.5 * gather
    d["ar"] = arm(S["ar"], .02 * s(1, t - 14), .02 * s(1, t - 15, 1), .02 * breath(3, t - 7) + .04 * gather, .010 * s(1, t - 14))
    d["al"] = arm(S["al"], .085 * s(2, t - 14) + .06 * gather, .02 * s(1, t - 14), .085 * s(2, t - 14, math.pi / 2) + .06 * gather, .02 * s(1, t - 12) - .14 * gather)
    d["g"] = (S["g"][0] + 2 * s(1, t - 18), S["g"][1] + 1.5 * s(2, t - 18))
    d["gl"] = (S["gl"][0] + 10 * s(2, t - 18, .6) - 16 * gather, 90)
    d["cu"] = (S["cu"][0] + .07 * s(3, t - 18) + .34 * gather, 1)
    d["R"] = (*S["R"][:3], S["R"][3] + 2 * s(1, t - 2), S["R"][4] + 1.5 * s(1, t - 2))
    return d


WARLOCK = {  # crooked over its focus: one shoulder down, the focus offered ahead, the other hand a claw drawn back
    "hr": .01, "hf": -.02, "hu": -.12, "hy": 22, "hp": 9, "ho": 3, "cy": 34, "cp": 25, "co": 7, "ly": 0, "lp": 6,
    "ar": (.22, .92, -.20, .72), "pr": (.9, 0, -.7, 0), "al": (-.66, .20, -.52, .62), "pl": (-.4, -.9, .1, 0),
    "g": (78, 84), "gl": (18, 90), "cu": (.55, 1), "R": (.09, .21, 0, 4, 0), "L": (-.13, -.21, 0, 48, 12)}
WARLOCK_F = {"hu": -.11, "hy": 26, "ho": -2, "cp": 21, "co": 5, "R": (.06, .21, 0, 4, 0), "L": (-.10, -.21, 0, 48, 16)}


def live_warlock(S, t):
    """Uneasy: a snake's sway, the claw clenching in fits, the head cocked to one side as if something whispered."""
    s, breath, look, arm = parts()
    sway = lambda lag=0: s(1, t - lag) + .4 * s(3, t - lag, .9)
    whisper, clench = A.spline({128: 0, 134: 1, 160: 1, 172: 0}, t), bump(t, 64, 10) + .7 * bump(t, 86, 8)
    d = dict(S)
    d["hr"] += .022 * sway()
    d["hf"] += .012 * s(2, t, 1.5)
    d["hu"] += .004 * breath(5, t) - .008 * s(2, t, .4)
    d["hy"] += 2.6 * sway(4)
    d["ho"] += 1.6 * sway(4)
    d["cy"] += 3.4 * sway(9) + 2 * clench
    d["cp"] += -1.7 * breath(5, t - 3) + 2.0 * clench
    d["co"] += -2.6 * sway(8) + 3 * whisper
    d["ly"] += -1.6 * sway(13) + 8 * whisper
    d["lp"] += .8 * breath(5, t - 6) + 2 * whisper
    d["ar"] = arm(S["ar"], .05 * sway(13), .02 * s(2, t - 12), .03 * breath(5, t - 6) + .03 * s(2, t - 13), .02 * s(1, t - 11) + .03 * clench)
    d["al"] = arm(S["al"], .04 * sway(12), .03 * s(3, t - 12), .03 * breath(5, t - 5) + .10 * clench, .02 * s(2, t - 11))
    d["g"] = (S["g"][0] + 5 * s(2, t - 15), S["g"][1] + 3 * s(1, t - 16))
    d["gl"] = (S["gl"][0] + 9 * s(2, t - 15) - 10 * clench, 90)
    d["cu"] = (S["cu"][0] + .06 * s(4, t - 14) + .32 * clench, 1)
    d["L"] = (*S["L"][:3], S["L"][3] + 2 * s(1, t - 2), S["L"][4] + 2 * s(1, t - 2))
    return d


HEALER = {  # composed: feet close, the sceptre upright before the chest, the free hand open and low towards its own
    "hr": 0, "hf": -.01, "hu": -0.066, "hy": -14, "hp": 1, "ho": 0, "cy": -18, "cp": 4, "co": 0, "ly": 0, "lp": 5,
    "ar": (.02, .86, -.36, .50), "pr": (.8, -.3, -.8, 0), "al": (-.46, .74, -.30, .66), "pl": (-.7, -.3, -.8, 0),
    "g": (47, 58), "gl": (-62, 90), "cu": (.15, 1), "L": (-.08, .13, 0, 6, 0), "R": (.09, -.13, 0, -34, 4)}
HEALER_F = {"hu": -0.061, "hy": -18, "ho": 3, "cp": 2, "co": -2, "L": (-.05, .13, 0, 4, 0), "R": (.06, -.13, 0, -30, 8)}


def live_healer(S, t):
    """Calm and attentive: long breaths, a soft sway, and it looks to one side and the other for whoever is hurt."""
    s, breath, look, arm = parts()
    offer, pray = A.spline({50: 0, 72: 1, 96: 1, 122: 0}, t), bump(t, 176, 26)
    d = dict(S)
    d["hr"] += .013 * s(1, t)
    d["hf"] += .006 * s(2, t, .7)
    d["hu"] += .005 * breath(3, t)
    d["hy"] += 1.4 * s(1, t - 4) + 1.5 * offer
    d["ho"] += .8 * s(1, t - 5)
    d["cy"] += 1.8 * s(1, t - 10) + 5 * offer
    d["cp"] += -1.7 * breath(3, t - 4) + 2.0 * pray
    d["co"] += -1.0 * s(1, t - 9)
    d["ly"] += 1.0 * s(1, t - 14) + 14 * look(t, 58, 84) - 11 * look(t, 124, 142)
    d["lp"] += .6 * breath(3, t - 7) + 3.5 * pray
    d["ar"] = arm(S["ar"], .02 * s(1, t - 13), .012 * s(2, t - 12), .035 * breath(3, t - 6) + .10 * pray, .010 * s(1, t - 13) - .02 * pray)
    d["al"] = arm(S["al"], .025 * s(1, t - 13) + .10 * pray, .02 * s(2, t - 12), .035 * breath(3, t - 7) + .12 * offer, .02 * s(1, t - 12) + .10 * offer)
    d["g"] = (S["g"][0] + 2 * s(1, t - 16), S["g"][1] + 2 * s(2, t - 17))
    d["gl"] = (S["gl"][0] + 5 * s(2, t - 16) - 14 * offer, 90)
    d["cu"] = (S["cu"][0] + .06 * s(2, t - 18) - .06 * offer, 1 - .10 * bump(t, 204, 10))
    d["R"] = (*S["R"][:3], S["R"][3], S["R"][4] + 1.5 * s(1, t - 2))
    return d


CLASSES = {  # stance, what a woman changes, how it lives, frames: loop, in, out
    "Guerrero": (GUARD, FEMALE, live, 240, 22, 30),
    "Ladron": (THIEF, THIEF_F, live_thief, 210, 22, 28),
    "LadronUna": ({**THIEF, **ONE}, {**THIEF_F, **ONE}, live_thief, 210, 22, 28),
    "Caballero": (KNIGHT, KNIGHT_F, live_knight, 240, 24, 32),
    "Luchador": (BRAWLER, BRAWLER_F, live_brawler, 180, 18, 24),
    "Tirador": (ARCHER, ARCHER_F, live_archer, 240, 28, 30),
    "Hechicero": (MAGE, MAGE_F, live_mage, 240, 24, 32),
    "Brujo": (WARLOCK, WARLOCK_F, live_warlock, 210, 28, 30),
    "Sanador": (HEALER, HEALER_F, live_healer, 240, 24, 32),
    "Ninja": (NINJA, NINJA_F, live_ninja, 180, 20, 26)}   # kept for that branch; not in the game


def ease(x):
    x = min(max(x, 0), 1)
    return x * x * x * (x * (6 * x - 15) + 10)


def blend(a, b, u, steps):
    """a → b at share u of the take; steps: (from, to) of each foot's step."""
    out = {}
    for k in a:
        if k in ("L", "R"):
            f0, f1 = steps[k]
            x = min(max((u - f0) / (f1 - f0), 0), 1)
            e, up = ease(x), math.sin(math.pi * x) ** 2
            out[k] = tuple(p + (q - p) * e for p, q in zip(a[k], b[k]))
            out[k] = (*out[k][:2], .045 * up, out[k][3], out[k][4] + 10 * up)
            continue
        f0, f1 = WHEN["cu" if k == "cu" else k if k in ("g", "gl") else "a" if k in ("ar", "al", "pr", "pl") else k[0]]
        e = ease((u - f0) / (f1 - f0))
        p, q = a[k], b[k]
        out[k] = tuple(x + (y - x) * e for x, y in zip(p, q)) if isinstance(p, tuple) else p + (q - p) * e
    return out


def entry(S, t):
    u = t / IN
    d = blend(STAND, LIVE(S, t - IN), u, {"L": (.05, .50), "R": (.42, .88)})
    d["hu"] -= .022 * math.sin(math.pi * u) ** 2       # drops into it and comes back up
    return d


def leave(S, t):
    u = t / OUT
    d = blend(LIVE(S, t), STAND, u, {"R": (.10, .52), "L": (.48, .92)})
    d["cp"] += 2.5 * math.sin(math.pi * u) ** 2        # the breath let go
    return d


def bake(rig, name, fn, frames):
    ob = rig.ob
    ob.animation_data_clear()
    ob.animation_data_create()
    ob.animation_data.action = bpy.data.actions.new(name)
    rows, prev = [], {}
    # File frame 1 is the T-pose the avatar is built on and frame 2 the pose before the first, so the first key's slope does
    # not come from the T (a 6-degree twitch at the loop's seam). AnimationImport skips both.
    for pb in ob.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.matrix_basis = Matrix.Identity(4)
        pb.keyframe_insert("rotation_quaternion", frame=1, group=pb.name)
    hips = ob.pose.bones["Hips"]
    hips.keyframe_insert("location", frame=1, group="Hips")
    for f in range(-1, frames + 1):
        d = fn(f)
        one = lambda v: {0: v, 1: v}
        for c in CH:
            A.K[c] = one(d[c])
        for c in ("ar", "al", "pr", "pl"):
            A.V[c] = one(d[c])
        A.GRIP.clear()
        A.GRIP.update(one(d["g"]))
        A.GRIP_LEFT.clear()
        if TWO_BLADES:
            A.GRIP_LEFT.update(one(d["gl"]))
        A.CURL.update(Left=one(d["cu"][0]), Right=one(d["cu"][1]))
        A.FEET.update(Left=one(d["L"]), Right=one(d["R"]))
        basis, loc, info = rig.pose(0)
        if f >= 0:
            rows.append(info)
        for n, q in basis.items():
            if n == "Root":
                continue
            if n in prev and q.dot(prev[n]) < 0:
                q.negate()
            info.setdefault("step", {})[n] = math.degrees(q.rotation_difference(prev[n]).angle) if n in prev else 0
            prev[n] = q
            ob.pose.bones[n].rotation_quaternion = q
            ob.pose.bones[n].keyframe_insert("rotation_quaternion", frame=f + 1 + A.LEAD, group=n)
        hips.location = loc
        hips.keyframe_insert("location", frame=f + 1 + A.LEAD, group="Hips")
    ob.animation_data.action.use_fake_user = True
    worst = max(((v, n, f) for f, i in enumerate(rows) for n, v in i["step"].items()), default=0)
    print("TAKE %s %d frames, fastest %.1f deg/frame %s f%d, wrist up to %.0f, lowered %.0f-%.0f mm" % (
        name, frames, *worst, max(i["Rightwrist"] for i in rows), min(i["drop"] for i in rows) * 1000, max(i["drop"] for i in rows) * 1000))
    return rows


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    out, sex = os.path.abspath(args[0]), args[1]
    os.makedirs(out, exist_ok=True)
    A.LEAD = 2
    CLASS = args[2]
    base, woman, LIVE, N, IN, OUT = CLASSES[CLASS]
    TWO_BLADES = CLASS != "Guerrero"
    S = {**base, **(woman if sex == "f" else {})}
    a, b = LIVE(S, 0), LIVE(S, N)
    assert all(abs(x - y) < 1e-6 for k in a for x, y in zip(*(v if isinstance(v, tuple) else (v,) for v in (a[k], b[k])))), "open loop"
    R = A.Rig(next(o for o in bpy.data.objects if o.type == "ARMATURE"))
    R.ob.data.pose_position = "POSE"
    for act in list(bpy.data.actions):
        bpy.data.actions.remove(act)
    base = "AN_humano_%s_Idle_Combate%s" % (sex, CLASS)
    sc = bpy.context.scene
    sc.render.fps, sc.frame_start, sc.frame_end = A.FPS, 1, N + 1 + A.LEAD
    bake(R, base + "_In", lambda t: entry(S, t), IN)
    if "sheet" in args:
        A.SHOW = tuple(range(0, N, N // 6))
        os.makedirs(out + "/in", exist_ok=True)
        rows = bake(R, "x", lambda t: LIVE(S, t), N)
        A.sheet(R, rows, out + "/in")
        bpy.data.actions.remove(bpy.data.actions["x"])
    bake(R, base + "_Out", lambda t: leave(S, t), OUT)
    bake(R, base, lambda t: LIVE(S, t), N)
    print("WARN", sorted(set(R.warn))[:6] or "none")
    if "export" in args:
        A.NAME = "AN_humano_%s_Combate_%s" % (sex, CLASS)
        A.export(R, out)
