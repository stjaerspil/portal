"""Ét billede pr. spil. Hver funktion bygger scenen og svarer med kameraet til optag()."""
from random import Random

from figurer import *

GULD = dict(ru=.22, metal=1)


def _zinner(r, z, f, n=8, s=.2):
    return [kasse(s, s * .75, s * 1.05, f, (r * math.cos(a), r * math.sin(a), z), .03, (0, 0, math.degrees(a) + 90)) for a in [i * math.tau / n for i in range(n)]]


def _taarn(sted, r, h, tag=None, n=9):
    S, M = farve('#d3cdbf', .85), farve('#b5ae9f', .85)
    d = [cyl(r, h, S, (0, 0, h / 2), r2=r * .94, kant=.03), cyl(r * 1.16, .22, S, (0, 0, h), kant=.04), cyl(r * 1.05, .1, M, (0, 0, .05), kant=.03)]
    rn = Random(int(h * 100))
    for _ in range(9):
        a, z = rn.uniform(-2.9, -.2), rn.uniform(.25, h - .3)
        d.append(kasse(.17, .05, .1, M, (r * .965 * math.cos(a), r * .965 * math.sin(a), z), .025, (0, 0, math.degrees(a) + 90)))
    if tag:
        T = farve(tag, .5, lak=.2)
        d += [cyl(r * 1.32, r * 2.3, T, (0, 0, h + .1 + r * 1.15), r2=.02, kant=.05), kugle(.06, farve('#ffc93c', **GULD), (0, 0, h + .12 + r * 2.3))]
    else:
        d += _zinner(r * 1.04, h + .2, S, n)
    return gruppe(d, sted=sted)


def _flag(sted, f, h=.9, s=1.0):
    p = [(0, 0), (.62, .03), (.48, -.17), (.62, -.38), (0, -.35)]
    return gruppe(pind((0, 0, 0), (0, 0, h), .028, farve('#8a5a32', .6)), kugle(.05, farve('#ffc93c', **GULD), (0, 0, h)), plade(p, .045, farve(f, .6), (.02, 0, h - .06), (90, 0, 0), .015), sted=sted, stor=s)


def _moent(sted, drej=(0, 0, 0), r=.17):
    G = farve('#ffbf1f', .25, .85)
    return gruppe(cyl(r, .065, G, kant=.02), ring(r * .78, .014, G, (0, 0, .034)), sted=sted, drej=drej)


def _hjelm(f):
    """En rund hjelm med åbning til ansigtet: kuglens flader foran tages væk."""
    o = kugle((.4, .39, .4), f, (0, .02, 1.17))
    b = bmesh.new()
    b.from_mesh(o.data)
    bmesh.ops.delete(b, geom=[q for q in b.faces if (c := q.calc_center_median()).y < -.12 and abs(c.x) < .27 and -.3 < c.z < .1], context='FACES')
    b.to_mesh(o.data)
    b.free()
    t = o.modifiers.new('tyk', 'SOLIDIFY')
    t.thickness = .05
    return o


def ridder(**k):
    J, B, H = farve('#aab4c2', .28, .75), farve('#2f6fd0', .55), farve('#f4c49c', .6, blod=.15)
    return gruppe(
        ler([kugle((.33, .27, .36), None, (0, 0, .55)), cyl(.27, .35, None, (0, 0, .4), r2=.3)], B, .03), cyl(.31, .09, farve('#7a4a26', .6), (0, 0, .5), kant=.03), kasse(.13, .07, .12, farve('#ffc93c', **GULD), (0, -.31, .5), .02),
        [kugle((.13, .19, .1), J, (s * .15, -.06, .09)) for s in (-1, 1)], [cyl(.1, .2, J, (s * .15, 0, .2), kant=.03) for s in (-1, 1)],
        kugle((.32, .34, .3), H, (0, -.03, 1.1)), _hjelm(J), kugle((.05, .32, .06), J, (0, .02, 1.53)),
        ror([(0, .1, 1.52), (0, .16, 1.8), (0, .42, 1.78)], [.06, .1, .05], farve('#e23c33', .7)), oje((-.115, -.345, 1.13), .055), oje((.115, -.345, 1.13), .055), smil((0, -.36, 1.0), .08, .015), kugle((.05, .045, .045), farve('#ec9a82', .5, blod=.2), (0, -.38, 1.07)),
        [kugle(.15, J, (s * .34, 0, .78)) for s in (-1, 1)], ror([(.34, 0, .75), (.5, -.12, .62), (.5, -.3, .66)], .085, B), kugle(.1, J, (.5, -.32, .67)),
        pind((.5, -.34, .05), (.5, -.34, 1.9), .032, farve('#8a5a32', .6)), cyl(.075, .3, J, (.5, -.34, 2.02), r2=.005, kant=0),
        ror([(-.34, 0, .75), (-.46, -.15, .62), (-.36, -.32, .6)], .085, B),
        skjold((-.36, -.44, .6)), **k)


def skjold(sted, s=1.0):
    p = [(-.27, .3), (0, .34), (.27, .3), (.27, -.03), (.14, -.27), (0, -.38), (-.14, -.27), (-.27, -.03)]
    H = farve('#ffffff', .45)
    return gruppe(plade(p, .07, farve('#ffc93c', **GULD), kant=.02, glat=1), gruppe(plade(p, .09, farve('#e23c33', .4, lak=.4), kant=.02, glat=1), stor=(.85, .85, 1.1)),
                  kasse(.09, .5, .03, H, (0, -.01, .055), .01), kasse(.38, .09, .03, H, (0, .06, .055), .01), sted=sted, drej=(90, 0, -8), stor=s)


def aoe1():
    S, M, D = farve('#d3cdbf', .85), farve('#b5ae9f', .85), farve('#7a4a26', .7)
    gruppe(kasse(1.7, 1.1, 1.75, S, (0, .55, .87), .05), [kasse(.24, .2, .24, S, (x, .08, 1.84), .03) for x in (-.66, -.22, .22, .66)], [kasse(.2, .24, .24, S, (x, y, 1.84), .03) for x in (-.76, .76) for y in (.5, .95)],
           [kasse(.24, .05, .12, M, (x, 0, z), .025) for x, z in ((-.5, 1.45), (.45, 1.55), (.58, 1.1), (-.62, .95))])
    gruppe(kasse(.95, .95, 1.1, S, (0, .65, 2.2), .05), [kasse(.22, .2, .22, S, (x, .23, 2.84), .03) for x in (-.36, 0, .36)], [kasse(.2, .22, .22, S, (x, .7, 2.84), .03) for x in (-.38, .38)],
           kasse(.2, .1, .36, farve('#3a3540'), (0, .17, 2.3), .09), _flag((0, .65, 2.7), '#e23c33', .95, 1.1))
    _taarn((-1.08, .2, 0), .42, 2.0, '#2f6fd0')
    _taarn((1.08, .2, 0), .42, 2.0, '#2f6fd0')
    buet = [(-.36, 0), (.36, 0), (.36, .55)] + [(.36 * math.cos(a), .55 + .36 * math.sin(a)) for a in [i * math.pi / 12 for i in range(1, 12)]] + [(-.36, .55)]
    gruppe(plade([(x * 1.28, y * 1.1) for x, y in buet], .1, M, (0, -.02, 0), (90, 0, 0)), plade(buet, .14, D, (0, -.03, 0), (90, 0, 0), .02), [kasse(.02, .02, .8, farve('#4e2c14'), (x, -.105, .42), .005) for x in (-.18, 0, .18)],
           [kasse(.72, .03, .06, farve('#4c4a52', .4, .7), (0, -.11, z), .01) for z in (.25, .58)], kugle(.05, farve('#ffc93c', **GULD), (.24, -.14, .42)))
    ridder(sted=(1.05, -1.0, 0), drej=(0, 0, -14), stor=.92)
    rn = Random(4)
    for i in range(26):
        a, r = rn.uniform(0, 6.28), rn.uniform(0, .42)
        _moent((-.95 + r * math.cos(a), -.85 + r * math.sin(a) * .8, .05 + max(0, .36 - r) * rn.uniform(.5, 1.15)), (rn.uniform(-28, 28), rn.uniform(-28, 28), 0))
    return dict(midt=(.05, 0, 1.72), bredde=4.95, hoejde=16)


def _vinge(s):
    V, K = farve('#8b4fd0', .45, blod=.1), farve('#6a35ad', .5)
    p = [(0, 0), (.3, .75), (.95, 1.35), (1.55, 1.3), (1.32, .85), (1.45, .42), (1.0, .45), (.85, .02), (.5, .22), (.32, -.2)]
    rib = [ror([(0, 0, .03), (.3, .75, .05), (.95, 1.35, .05)], [.09, .075, .06], K), ror([(.95, 1.35, .05), (1.3, 1.4, .05), (1.58, 1.3, .05)], [.06, .045, .02], K),
           ror([(.92, 1.33, .05), (1.2, .9, .05), (1.42, .42, .05)], [.05, .035, .015], K), ror([(.9, 1.3, .05), (.95, .7, .05), (.85, .04, .05)], [.05, .035, .015], K)]
    return gruppe(plade(p, .05, V, kant=.02), rib, stor=(s, 1, 1))


def aoe2():
    G, L, Y = farve('#4fb848', .42, blod=.12, lak=.25), farve('#f7e6a4', .5), farve('#ffcb3d', .4)
    _taarn((-1.15, .35, 0), .46, 1.55, '#2f6fd0')
    krop = ler([kugle((.72, .62, .78), None, (.55, .1, .82)), kugle((.42, .4, .45), None, (.42, -.08, 1.45)), ror([(.42, -.05, 1.4), (.3, -.12, 1.95), (.12, -.3, 2.3)], [.36, .27, .26], None),
                kugle((.46, .42, .38), None, (.05, -.38, 2.42)), kugle((.34, .36, .24), None, (-.16, -.72, 2.3)), kugle(.17, None, (-.1, -.42, 2.72)), kugle(.17, None, (.28, -.42, 2.72)),
                kugle((.34, .42, .34), None, (.12, -.3, .35)), kugle((.34, .42, .34), None, (1.0, -.25, .35)), kugle((.24, .36, .16), None, (.05, -.62, .15)), kugle((.24, .36, .16), None, (1.02, -.6, .15)),
                ror([(1.0, .3, .6), (1.6, .3, .4), (1.95, -.05, .55), (1.85, -.25, 1.0)], [.4, .28, .18, .07], None), ror([(.1, -.35, 1.35), (-.2, -.65, 1.2), (-.25, -.85, 1.35)], [.14, .11, .11], None),
                ror([(.85, -.3, 1.3), (1.0, -.7, 1.15), (.85, -.9, 1.25)], [.14, .11, .11], None)], G)
    mave = [kugle((.46, .2, .56), L, (.5, -.42, .85)), kugle((.27, .2, .3), L, (.36, -.38, 1.42))]
    bue = [ror([(.5 - b, -.555 - .06 * (z < 1), z), (.5, -.63, z - .03), (.5 + b, -.555, z)], .014, farve('#dcc075')) for b, z in ((.26, .6), (.3, .82), (.26, 1.04))]
    hoved = [stort_oje((-.13, -.6, 2.72), .15, (-.2, -.1)), stort_oje((.24, -.64, 2.72), .15, (-.35, -.1)), [kugle((.04, .03, .03), farve('#2a6b2b'), (x, y, 2.42)) for x, y in ((-.32, -.98), (-.12, -1.05))],
             [ror([(x, -.2, 2.8), (x + s * .12, -.05, 3.05), (x + s * .05, .05, 3.25)], [.09, .065, .015], farve('#fff0c4', .4)) for x, s in ((-.12, -1), (.33, 1))],
             ror([(-.44, -.72, 2.18), (-.26, -1.02, 2.14), (.02, -1.0, 2.14), (.16, -.72, 2.22)], .02, farve('#2a6b2b'))]
    pig = [cyl(r, r * 1.9, Y, p, r2=.01, kant=.02, drej=d) for r, p, d in ((.13, (.42, .02, 2.78), (-35, 10, 0)), (.14, (.62, .22, 2.35), (-60, 25, 0)), (.15, (.78, .42, 1.9), (-65, 25, 0)), (.16, (1.0, .62, 1.4), (-65, 30, 0)), (.15, (1.3, .55, .98), (-40, 25, 0)), (.12, (1.66, .35, .72), (-15, 20, 0)))]
    spids = plade([(-.2, 0), (0, .42), (.2, 0), (0, .1)], .1, Y, (1.84, -.27, 1.0), (80, 0, 20), .03)
    klo = [kugle((.055, .07, .05), farve('#fff6d8', .3), (cx + d, -.94, .08)) for cx in (.05, 1.02) for d in (-.13, 0, .13)]
    v1, v2 = _vinge(-1), _vinge(1)
    v1.location, v1.rotation_euler = (.3, .45, 1.5), (math.radians(82), 0, math.radians(12))
    v2.location, v2.rotation_euler = (.85, .45, 1.5), (math.radians(82), 0, math.radians(-12))
    ild = lambda dele, f, s: ler([kugle(r, None, p) for p, r in dele], farve(f, .5, lys=s), .03, 4)
    ild([((-.36, -1.12, 2.16), .12), ((-.55, -1.25, 2.1), .17), ((-.8, -1.35, 2.08), .23), ((-1.08, -1.42, 2.14), .25), ((-1.3, -1.45, 2.32), .17), ((-1.38, -1.45, 2.52), .08), ((-1.32, -1.45, 2.0), .13), ((-.95, -1.4, 2.36), .13), ((-.93, -1.4, 2.54), .06)], '#ff6a1a', .75)
    ild([((-.45, -1.34, 2.12), .08), ((-.68, -1.5, 2.08), .13), ((-.92, -1.6, 2.1), .15), ((-1.1, -1.64, 2.2), .1)], '#ffd23a', 1.1)
    return dict(midt=(.22, 0, 1.55), bredde=4.75, hoejde=13, drej=-12)


def fabrik():
    Y, S, D = farve('#ffc02e', .3, lak=.5), farve('#c9d2dc', .3, .5), farve('#3b4252', .5)
    # maskinen
    gruppe(kasse(1.35, 1.35, 1.9, Y, (-1.15, .35, 1.25), .12), kasse(1.45, 1.45, .22, D, (-1.15, .35, .2), .05), kasse(1.45, 1.45, .16, farve('#e8a012', .35), (-1.15, .35, 2.25), .05),
           kasse(.12, .95, .85, D, (-.5, .25, 1.12), .1), kasse(.1, .8, .7, farve('#151823'), (-.46, .25, 1.12), .08),
           cyl(.24, .75, farve('#e5533d', .4, lak=.3), (-1.4, .55, 2.6), kant=.03), cyl(.29, .16, farve('#ffffff', .4), (-1.4, .55, 2.98), kant=.04), cyl(.2, .5, farve('#e5533d', .4, lak=.3), (-.88, .55, 2.5), kant=.03), cyl(.25, .14, farve('#ffffff', .4), (-.88, .55, 2.76), kant=.04),
           roeg([(-1.4, .55, 3.2, .2), (-1.25, .55, 3.45, .27), (-1.55, .55, 3.55, .22), (-1.3, .5, 3.78, .2)]))
    tand = []
    for i in range(32):
        a = i * math.tau / 32
        r = .47 if i % 4 in (0, 1) else .35
        tand.append((r * math.cos(a), r * math.sin(a)))
    gruppe(plade(tand, .13, S, kant=.015), cyl(.17, .18, farve('#e5533d', .35, lak=.5), kant=.03), sted=(-1.22, -.37, 1.5), drej=(90, 8, 0))
    gruppe([kugle(.075, farve(f, .2, lys=.7), (-1.55 + i * .22, -.35, .72)) for i, f in enumerate(('#ff5a4a', '#ffe14a', '#57d86a'))], kasse(.75, .06, .24, D, (-1.33, -.32, .72), .04))
    # båndet
    gruppe(kasse(3.2, 1.05, .16, farve('#4a5164', .7), (.75, .1, .74), .08), kasse(3.25, .1, .3, S, (.75, -.46, .72), .05), kasse(3.25, .1, .3, S, (.75, .66, .72), .05),
           [cyl(.12, .06, farve('#ffc02e', .35), (x, -.52, .72), kant=.02, drej=(90, 0, 0)) for x in (-.45, .15, .75, 1.35, 1.95)], [kasse(.03, .9, .02, farve('#6b748c'), (x, .1, .825), .005) for x in [-.6 + i * .3 for i in range(10)]],
           [kasse(.16, .85, .62, D, (x, .1, .31), .04) for x in (0, 1.9)], cyl(.2, .96, S, (2.32, .1, .72), kant=.03, drej=(90, 0, 0)))
    bil('#3f8fee', 1.0, .6, sted=(-.05, .05, .82), stor=.9)
    bamse(sloejfe='#e5392f', sted=(.95, .1, .8), stor=.62, drej=(0, 0, -10))
    R = farve('#f4f6f9', .3, lak=.5)
    rod = farve('#e5392f', .3, lak=.5)
    gruppe(drejet([(0, 0), (.22, 0), (.3, .3), (.31, .65), (.24, 1.0), (0.001, 1.4)], R), drejet([(0.205, 1.1), (.25, .98), (.24, 1.02), (.001, 1.42)], rod), cyl(.13, .06, farve('#58b7f0', .1, lak=1), (0, -.3, .75), kant=.02, drej=(90, 0, 0)), ring(.14, .03, farve('#c9d2dc', .3, .6), (0, -.31, .75), (90, 0, 0)),
           [gruppe(plade([(.2, .1), (.5, -.12), (.5, .2), (.27, .55)], .08, rod, drej=(90, 0, 0)), drej=(0, 0, a)) for a in (0, 180, -90)], cyl(.16, .1, farve('#3b4252'), (0, 0, -.02)), sted=(1.85, .1, .95), stor=.98)
    return dict(midt=(.2, 0, 1.78), bredde=5.35, hoejde=17)


def _hjul(r, b, f='#2b2d35', nav='#e5392f'):
    return [cyl(r, b, farve(f, .5), kant=.03, drej=(90, 0, 0)), cyl(r * .72, b + .03, farve(nav, .4, lak=.3), kant=.02, drej=(90, 0, 0)), cyl(r * .25, b + .1, farve('#ffc93c', **GULD), kant=.02, drej=(90, 0, 0))]


def tog():
    # rund plade af græs med en skinne i ring
    gruppe(cyl(2.05, .32, farve('#7cc84f', .85), (0, 0, .16), kant=.09), cyl(2.03, .2, farve('#a8713f', .85), (0, 0, .02), kant=.05))
    T, S = farve('#a56a38', .75), farve('#cfd6df', .25, .85)
    R = 1.42
    [kasse(.14, .72, .07, T, (R * math.sin(a), R * -math.cos(a), .345), .025, (0, 0, math.degrees(a))) for a in [i * math.tau / 26 for i in range(26)]]
    ring(R - .2, .035, S, (0, 0, .41)), ring(R + .2, .035, S, (0, 0, .41))

    def paa(a, *dele):
        """a: grader langs ringen, 0 er nærmest kameraet og positive går mod højre. Vognens næse er mod -x."""
        r = math.radians(a)
        return gruppe(*dele, sted=(R * math.sin(r), -R * math.cos(r), .42), drej=(0, 0, a))
    def vogn(f, last):
        F = farve(f, .3, lak=.5)
        return [kasse(.7, .52, .34, F, (0, 0, .36), .06), kasse(.6, .42, .05, farve('#5a3a22'), (0, 0, .53), .01), [gruppe(_hjul(.13, .08, nav='#ffc93c'), sted=(x, y, .13)) for x in (-.2, .2) for y in (-.24, .24)], last]
    rod = farve('#e5392f', .28, lak=.7)
    M = farve('#2f3542', .4, .3)
    paa(-24, kasse(1.0, .5, .12, M, (0, 0, .24), .04), cyl(.24, .62, rod, (-.17, 0, .52), kant=.05, drej=(0, 90, 0)), cyl(.19, .04, M, (-.49, 0, .52), drej=(0, 90, 0)), kasse(.4, .54, .62, rod, (.3, 0, .6), .06), kasse(.52, .64, .08, farve('#2f6fd0', .35, lak=.5), (.3, 0, .94), .035),
        kasse(.2, .56, .22, farve('#bfe6fa', .1, lak=1), (.3, 0, .72), .04), cyl(.08, .26, M, (-.32, 0, .86), r2=.12, kant=.02), kugle((.1, .1, .09), farve('#ffc93c', **GULD), (-.05, 0, .76)), kugle(.07, farve('#fff3b8', lys=1), (-.52, 0, .6)),
        [gruppe(_hjul(.15, .08, nav='#ffc93c'), sted=(x, y, .15)) for x in (-.3, 0, .32) for y in (-.25, .25)], roeg([(-.32, 0, 1.12, .12), (-.22, 0, 1.3, .17), (-.05, 0, 1.45, .15), (-.25, .02, 1.5, .13)]))
    paa(22, vogn('#ffc02e', [kugle(.15, farve('#8a5a32', .8), p) for p in ((-.15, 0, .6), (.12, .06, .62), (.02, -.1, .66), (.2, -.1, .58))]))
    paa(56, vogn('#3f8fee', [kugle(.13, farve(f, .5), p) for f, p in (('#e5392f', (-.16, -.05, .6)), ('#57c84d', (.05, .05, .62)), ('#ffd23a', (.18, -.09, .6)), ('#e5392f', (0, -.12, .68)))]))
    # inde i ringen: hus, træer og sø. Bagved: en bro
    H, G = farve('#fff3dc', .7), farve('#e5533d', .6)
    gruppe(kasse(.75, .6, .55, H, (0, 0, .27), .03), plade([(-.5, 0), (.5, 0), (0, .45)], .76, G, (0, 0, .53), (90, 0, 0), .03), kasse(.17, .04, .32, farve('#2f6fd0', .5), (-.14, -.31, .17), .03), kasse(.18, .04, .17, farve('#bfe6fa', .1, lak=1), (.17, -.31, .3), .02), kasse(.12, .12, .3, G, (.24, .1, .9), .02), sted=(.05, .3, .32), stor=1.15)
    trae((-.62, .1, .3), .72), gran((.72, .62, .3), .72), trae((-.35, .75, .3), .6, '#58b043'), gran((-.02, 1.85 - .85, .3), .6)
    kugle((.34, .2, .02), farve('#58b7f0', .08, lak=1), (-.22, -.42, .325))
    return dict(midt=(0, 0, .55), bredde=4.45, hoejde=33, drej=-10)


def expressen():
    T, M, G, R = farve('#1fa39a', .28, lak=.7), farve('#2f3542', .4, .3), farve('#ffc93c', **GULD), farve('#e5392f', .3, lak=.6)
    # skinner
    gruppe([kasse(.2, 1.5, .1, farve('#a56a38', .8), (x, 0, .05), .03) for x in [-2 + i * .45 for i in range(10)]], [kasse(4.3, .08, .1, farve('#cfd6df', .25, .85), (0, y, .15), .02) for y in (-.45, .45)])
    k = [kasse(3.1, .85, .2, M, (.1, 0, .72), .05), cyl(.55, 1.75, T, (-.62, 0, 1.3), kant=.06, drej=(0, 90, 0)), [cyl(.565, .09, G, (x, 0, 1.3), kant=.02, drej=(0, 90, 0)) for x in (-1.2, -.6, 0)],
         cyl(.5, .12, M, (-1.52, 0, 1.3), kant=.05, drej=(0, 90, 0)), cyl(.36, .05, farve('#3d4557', .4, .3), (-1.6, 0, 1.3), kant=.02, drej=(0, 90, 0)), kugle((.07, .07, .07), G, (-1.63, 0, 1.3)),
         drejet([(.17, 0), (.17, .35), (.3, .62), (.33, .7), (.24, .72)], M, (-1.15, 0, 1.75)), ring(.31, .045, G, (-1.15, 0, 2.45)), kugle((.23, .23, .22), G, (-.42, 0, 1.84)), cyl(.07, .22, G, (.02, 0, 1.92), kant=.02),
         cyl(.17, .2, G, (-1.62, 0, 1.85), kant=.03, drej=(0, 90, 0)), kugle((.05, .13, .13), farve('#fff6c8', lys=1.6), (-1.72, 0, 1.85)), kasse(.12, .2, .16, M, (-1.55, 0, 1.72), .02),
         plade([(-.55, 0), (.55, 0), (.4, .38), (-.4, .38)], .1, R, (-1.78, 0, .32), (66, 0, -90), .03), [pind((-1.93, y * 1.25, .28), (-1.66, y * .9, .66), .025, G) for y in (-.36, -.18, 0, .18, .36)], kasse(.14, 1.05, .16, R, (-1.55, 0, .74), .04),
         # førerhuset
         kasse(1.12, 1.1, .75, R, (.95, 0, 1.18), .06), [kasse(.13, .13, .95, R, (x, y, 1.98), .03) for x in (.46, 1.44) for y in (-.48, .48)], kasse(1.42, 1.36, .14, M, (.95, 0, 2.5), .06), kasse(1.0, .08, .08, G, (.95, -.55, 1.57), .02), kasse(.95, .05, .85, farve('#7a2019', .6), (.95, .5, 1.98), .02),
         stjerne(.2, .09, .05, G, (.95, -.57, 1.18))]
    hjul = [gruppe(_hjul(.4, .13), [kasse(.6, .02, .055, G, (0, -.085, 0), .01, (0, a, 0)) for a in (20, 80, 140)], sted=(x, y, .58)) for x in (-.2, .72) for y in (-.5, .5)] + [gruppe(_hjul(.26, .12), sted=(x, y, .45)) for x in (-1.12,) for y in (-.5, .5)]
    kobl = [pind((-.32, -.64, .48), (.85, -.64, .48), .05, farve('#dfe5ec', .25, .9)), [cyl(.08, .08, G, (x, -.66, .48), kant=.02, drej=(90, 0, 0)) for x in (-.2, .72)], kasse(.45, .22, .26, M, (-.85, -.52, .72), .05)]
    b = bamsehoved(sted=(.9, -.3, 1.05), stor=.62, drej=(0, 0, -16))
    kas = gruppe(cyl(.4, .22, farve('#2756a8', .7), (0, 0, 0), r2=.46, kant=.06), plade([(-.36, 0), (.36, 0), (.25, -.2), (-.25, -.2)], .05, farve('#1b2f5c', .4, lak=.5), (0, -.33, -.1), (14, 0, 0), .02), kugle(.06, G, (0, -.43, .02)), sted=(.9, -.3, 2.32), stor=.64, drej=(-4, 0, -16))
    arm = [ror([(1.05, -.45, 1.55), (1.3, -.7, 1.62), (1.38, -.78, 1.95)], .1, farve(PELS, .75)), kugle(.12, farve(PELS, .75), (1.39, -.79, 1.98))]
    roeg([(-1.15, 0, 2.62, .17), (-1.0, .05, 2.88, .26), (-.72, .1, 3.12, .33), (-.3, .1, 3.28, .33), (-.62, .1, 3.42, .27), (.08, .15, 3.42, .22), (-1.02, .05, 3.18, .2)])
    gruppe(k, hjul, kobl, b, kas, arm)
    return dict(midt=(-.15, 0, 1.72), bredde=4.8, hoejde=14, drej=-34)


def grandprix():
    R, S, D = farve('#e5262b', .2, lak=1), farve('#f4f6f9', .3, lak=.5), farve('#22242c', .75)
    krop = [ler([kugle((1.15, .4, .3), None, (.1, 0, .52)), kugle((.75, .27, .2), None, (-.95, 0, .42)), kasse(1.2, .92, .26, None, (.35, 0, .42), .1), kugle((.5, .3, .3), None, (.75, 0, .75))], R, .03, 8),
            kasse(.5, 1.6, .07, R, (-1.65, 0, .25), .03), [kasse(.55, .06, .26, S, (-1.65, y, .34), .03) for y in (-.8, .8)], kasse(.42, 1.35, .08, R, (1.42, 0, 1.2), .03), [kasse(.5, .06, .36, S, (1.42, y, 1.12), .03) for y in (-.68, .68)], [kasse(.12, .08, .5, D, (1.35, y, .9), .02) for y in (-.25, .25)],
            kasse(1.5, .14, .015, S, (-.95, 0, .635), .005, (0, -7, 0)), ring(.33, .06, D, (.1, 0, .82), (0, 0, 0))]
    hjul = [gruppe(cyl(r, .42, D, kant=.1, drej=(90, 0, 0)), cyl(r * .6, .44, farve('#ffc93c', .3, .4), kant=.03, drej=(90, 0, 0)), cyl(r * .22, .5, S, kant=.03, drej=(90, 0, 0)), sted=(x, y, r)) for x, r in ((-1.02, .4), (.95, .48)) for y in (-.72, .72)]
    aks = [pind((x, -.7, z), (x, .7, z), .05, farve('#aab4c2', .3, .8)) for x, z in ((-1.02, .4), (.95, .48))]
    H = farve('#ffcb2e', .15, lak=1)
    foerer = [kugle((.36, .34, .35), H, (.12, 0, 1.12)), kugle((.2, .3, .15), farve('#1d2536', .04, lak=1), (-.09, 0, 1.13)), kugle((.37, .07, .36), farve('#e5262b', .2, lak=1), (.12, 0, 1.12)), kugle((.3, .32, .22), farve('#2f6fd0', .6), (.18, 0, .78))]
    nr = [cyl(.27, .03, S, (.42, -.47, .52), kant=.01, drej=(90, 0, 0)), stjerne(.2, .09, .05, farve('#2f6fd0', .3, lak=.5), (.42, -.49, .52), kant=.01)]
    gruppe(krop, hjul, aks, foerer, nr, drej=(0, 0, 24), sted=(.1, -.35, 0))
    # pokal
    G = farve('#ffbf2a', .16, 1)
    gruppe(cyl(.36, .2, farve('#5a3a22', .4, lak=.5), (0, 0, .1), kant=.03), drejet([(.24, .2), (.22, .26), (.08, .36), (.07, .62), (.2, .74), (.42, 1.0), (.48, 1.42), (.44, 1.42), (.38, 1.05), (.001, .8)], G), [ring(.2, .045, G, (s * .5, 0, 1.18), (90, 0, 0)) for s in (-1, 1)], stjerne(.16, .07, .05, farve('#fff1b0', .2, .6), (0, -.46, 1.18), (84, 0, 0), .01), sted=(-1.35, .9, 0), stor=1.3)
    # flag
    A, B = farve('#ffffff', .6), farve('#22242c', .6)
    felter = [kasse(.252, .035, .252, A if (i + j) % 2 else B, (.16 + i * .25, .07 * math.sin(i * 1.1), 2.0 + j * .25 + .04 * math.sin(i * 1.1)), .004, (0, 0, 14 * math.cos(i * 1.1))) for i in range(6) for j in range(4)]
    gruppe(pind((0, 0, 0), (0, 0, 2.95), .04, farve('#a56a38', .6)), kugle(.075, G, (0, 0, 2.98)), felter, sted=(.35, 1.1, 0), drej=(0, 6, 0))
    return dict(midt=(-.05, 0, 1.36), bredde=5.0, hoejde=18, drej=-16)


def gaard():
    G, R, S, D = farve('#3faa3c', .25, lak=.8), farve('#ffcf2e', .3, lak=.5), farve('#2b2d35', .85), farve('#22242c', .5)

    def hjul(r, b, x, y):
        riller = [kasse(.09, b * .56, .1, S, (r * math.cos(a), s * b * .22, r * math.sin(a)), .025, (0, -math.degrees(a), s * 24)) for a in [i * math.tau / 16 for i in range(16)] for s in (-1, 1)]
        return gruppe(cyl(r, b, S, kant=.07, drej=(90, 0, 0)), riller, cyl(r * .62, b + .04, R, kant=.04, drej=(90, 0, 0)), cyl(r * .42, b + .06, farve('#e8a512', .35), kant=.04, drej=(90, 0, 0)), cyl(r * .16, b + .14, R, kant=.03, drej=(90, 0, 0)), sted=(x, y, r))
    traktor = gruppe(
        kasse(1.25, .66, .55, G, (-.62, 0, 1.0), .14), kasse(.1, .5, .4, D, (-1.25, 0, .98), .04), [kasse(.03, .42, .03, farve('#8d97a5', .3, .7), (-1.31, 0, z), .01) for z in (.88, .98, 1.08)], [kugle((.05, .1, .1), farve('#fff6c8', lys=1.3), (-1.27, y, 1.17)) for y in (-.21, .21)],
        kasse(1.5, .5, .22, D, (-.4, 0, .68), .05), kasse(1.0, .95, .5, G, (.45, 0, .95), .1), cyl(.05, .55, D, (-.75, -.18, 1.5), kant=.02), cyl(.075, .24, farve('#8d97a5', .3, .7), (-.75, -.18, 1.55), kant=.02),
        [ror([(.0, y, 1.2), (.06, y, 2.0), (.12, y, 2.08), (.85, y, 2.08), (.92, y, 2.0), (.95, y, 1.2)], .05, G) for y in (-.42, .42)], kasse(1.15, 1.08, .12, R, (.48, 0, 2.14), .05), kasse(.4, .5, .5, D, (.72, 0, 1.4), .1), ring(.17, .03, D, (.12, 0, 1.45), (0, -55, 0)),
        [ror([(.62 + .68 * math.cos(math.radians(a)), y, .6 + .72 * math.sin(math.radians(a))) for a in (25, 50, 75, 100, 125, 155)], .07, G) for y in (-.68, .68)],
        hjul(.6, .36, .62, -.62), hjul(.6, .36, .62, .62), hjul(.36, .28, -.95, -.48), hjul(.36, .28, -.95, .48), sted=(.45, .55, 0), drej=(0, 0, 16))
    ko(sted=(-1.0, -.75, 0), drej=(0, 0, 14), stor=.98)
    # gulerødder på række
    J, O, T = farve('#7a4a2a', .95), farve('#ff8a24', .5, blod=.1), farve('#4fae3a', .6)
    gruppe(ler([kugle((.8, .24, .13), None, (0, 0, .03)), kugle((.3, .22, .15), None, (-.45, 0, .03)), kugle((.3, .22, .15), None, (.42, .02, .03))], J, .03, 4),
           [gruppe(cyl(.115, .3, O, (0, 0, .13), r2=.13, kant=.06), [ror([(0, 0, .25), (d * .5, e * .5, .42), (d, e, .55)], [.035, .045, .012], T) for d, e in ((-.13, 0), (.13, .02), (0, -.08), (.03, .1), (-.06, .06))], sted=(x, 0, .05), drej=(0, x * 14, 0)) for x in (-.5, -.16, .18, .52)],
           sted=(1.15, -.98, 0), drej=(0, 0, 8))
    return dict(midt=(-.02, 0, 1.0), bredde=4.95, hoejde=17, drej=-10)


def bella():
    B, H, S = farve('#a8622f', .7, blod=.08), farve('#fbf7ef', .65, blod=.08), farve(SORT, .15, lak=1)
    # Bella løber mod venstre med gartnerens hat i munden
    krop = ler([kugle((.62, .36, .36), None, (.2, 0, .95)), kugle((.38, .34, .38), None, (-.3, 0, 1.02)), ror([(-.4, 0, 1.15), (-.62, -.02, 1.45)], [.27, .25], None), kugle((.33, .33, .35), None, (.6, 0, .92)),
                ror([(-.4, -.18, .85), (-.75, -.2, .6), (-1.05, -.2, .62)], [.15, .11, .11], None), ror([(-.3, .18, .85), (-.55, .2, .5), (-.8, .2, .28)], [.15, .11, .11], None),
                ror([(.7, -.18, .85), (.98, -.2, .55), (1.32, -.2, .42)], [.19, .12, .1], None), ror([(.65, .18, .8), (.6, .2, .45), (.88, .2, .2)], [.19, .12, .1], None)], H)
    hale = ror([(.85, 0, 1.12), (1.15, 0, 1.35), (1.2, 0, 1.75)], [.1, .1, .05], B)
    saddel = ler([kugle((.4, .32, .3), None, (.28, 0, 1.09)), kugle((.2, .345, .25), None, (.62, 0, 1.02))], B, .03, 3)
    hoved = gruppe(ler([kugle((.42, .39, .39), None)], B, .03, 2), ler([kugle((.13, .13, .32), None, (0, -.3, .1)), kugle((.27, .27, .2), None, (0, -.36, -.14))], H, .025, 4),
                   kugle((.11, .08, .08), S, (0, -.63, -.05)), oje((-.18, -.355, .1), .085), oje((.18, -.355, .1), .085),
                   [ler([kugle((.12, .17, .31), None, (s * .43, .02, -.05), (0, s * -16, 0)), kugle((.12, .14, .14), None, (s * .36, .02, .18))], farve('#7a4320', .75), .03, 4) for s in (-1, 1)], sted=(-.78, -.12, 1.72), drej=(0, 0, -30), stor=1.06)
    halsb = ring(.265, .05, farve('#e5392f', .4), (-.54, -.02, 1.33), (12, -32, 0))
    straa, baand = farve('#f0c45a', .8), farve('#3f8fee', .6)
    hat = gruppe(drejet([(.58, 0), (.59, .03), (.35, .06), (.3, .1), (.27, .32), (.2, .38), (.001, .39)], straa), cyl(.315, .1, baand, (0, 0, .13), kant=.02), sted=(-1.12, -.72, 1.32), drej=(70, 0, -32), stor=.85)
    gruppe(krop, hale, saddel, hoved, halsb, hat, sted=(-.35, -.55, .06), stor=1.0)
    # den sure gartner
    P, Sk, O, F = farve('#f4c49c', .6, blod=.15), farve('#f2c14e', .7), farve('#3f7f56', .75), farve('#8a8f99', .8)
    gruppe(ler([kugle((.44, .36, .42), None, (0, 0, .85)), cyl(.17, .5, None, (-.2, 0, .35), kant=.05), cyl(.17, .5, None, (.2, 0, .35), kant=.05)], O, .03, 4), ler([kugle((.4, .33, .3), None, (0, 0, 1.12)), ror([(-.32, 0, 1.2), (-.68, -.05, 1.4), (-.72, -.1, 1.8)], .12, None), ror([(.32, 0, 1.2), (.68, -.05, 1.4), (.72, -.1, 1.8)], .12, None)], Sk, .03, 4),
           plade([(-.22, -.2), (.22, -.2), (.18, .22), (-.18, .22)], .08, O, (0, -.32, 1.06), (82, 0, 0), .03, 1), [ror([(s * .15, -.32, 1.22), (s * .24, -.15, 1.38), (s * .24, .1, 1.36)], .04, O) for s in (-1, 1)], [kugle(.035, farve('#ffc93c', **GULD), (s * .14, -.375, 1.2)) for s in (-1, 1)],
           [kugle((.16, .24, .12), farve('#4a3322', .6), (s * .2, -.08, .1)) for s in (-1, 1)], [ler([kugle(.14, None, (s * .73, -.12, 1.92))], P, .03, 2) for s in (-1, 1)],
           kugle((.36, .34, .36), P, (0, 0, 1.72)), [kugle((.07, .06, .1), P, (s * .36, 0, 1.7)) for s in (-1, 1)], [kugle((.1, .16, .15), F, (s * .32, .06, 1.78)) for s in (-1, 1)], kugle((.12, .12, .1), farve('#ec9a82', .5, blod=.2), (0, -.36, 1.7)),
           oje((-.13, -.31, 1.8), .055), oje((.13, -.31, 1.8), .055), [ror([(s * .05, -.35, 1.87), (s * .23, -.29, 1.97)], .038, F, blodt=False) for s in (-1, 1)],
           ler([kugle((.17, .1, .08), None, (s * .12, -.33, 1.58), (0, s * 20, 0)) for s in (-1, 1)] + [kugle((.08, .07, .05), None, (s * .27, -.27, 1.54)) for s in (-1, 1)], F, .02, 3), sted=(1.18, .65, 0), drej=(0, 0, -16), stor=1.12)
    # buskene og en blomst
    [kugle((r, r * .8, r * .85), farve('#57b043', .8), (x, y, r * .5)) for x, y, r in ((-1.5, .8, .32), (-1.15, .95, .42), (-.75, 1.0, .3))]
    for x, y, f in ((.45, -1.15, '#ff6f91'), (.85, -.85, '#ffd23a'), (-1.72, -.4, '#ff6f91')):
        gruppe(pind((0, 0, 0), (0, 0, .3), .025, farve('#3f9d3a')), [kugle((.075, .04, .075), farve(f, .5), (.09 * math.cos(a), -.01, .34 + .09 * math.sin(a))) for a in [i * math.tau / 5 for i in range(5)]], kugle(.055, farve('#fff3b8' if f != '#ffd23a' else '#e8842a', .5), (0, -.03, .34)), sted=(x, y, 0))
    return dict(midt=(-.15, 0, 1.18), bredde=4.35, hoejde=12, drej=-8)


def orm():
    F = ['#ff4d5e', '#ff8f2e', '#ffd32e', '#5ccf4c', '#38b6f0', '#7a63f0', '#e05fd0']
    p = [(1.75, .75), (1.5, 1.05), (1.1, 1.0), (.95, .6), (1.15, .2), (1.35, -.25), (1.15, -.7), (.68, -.85), (.25, -.62), (.05, -.15), (-.12, .32), (-.5, .55), (-.9, .4), (-1.05, .0)]
    # punkter med lige stor afstand langs den bløde vej
    fin = []
    for i in range(len(p) - 1):
        a, b, c, d = p[max(i - 1, 0)], p[i], p[i + 1], p[min(i + 2, len(p) - 1)]
        for k in range(20):
            t = k / 20
            fin.append(tuple(.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    led, sidst = [fin[0]], fin[0]
    for q in fin:
        if math.dist(q, sidst) >= .27:
            led.append(q)
            sidst = q
    n = len(led)
    for i, (x, y) in enumerate(led):
        r = .17 + .23 * min(1, i / 7)
        kugle((r, r, r * .96), farve(F[i // 2 % 7], .3, blod=.12, lak=.6), (x, y, r * .96))
    # halsen op til hovedet
    R = '#ff4d5e'
    for i, (x, y, z, r) in enumerate(((-1.08, -.18, .55, .41), (-1.08, -.3, .85, .41))):
        kugle(r, farve(F[(n // 2 + i) % 7], .3, blod=.12, lak=.6), (x, y, z))
    M = farve('#ffd32e', .3, blod=.12, lak=.6)
    gruppe(kugle((.62, .58, .56), M), stort_oje((-.25, -.4, .28), .25, (.12, -.1)), stort_oje((.25, -.4, .28), .25, (.12, -.1)), kugle((.27, .12, .16), farve('#8e1f2f', .4), (0, -.5, -.2)), kugle((.17, .08, .08), farve('#ff7d8c', .4), (0, -.575, -.28)),
           ror([(-.28, -.5, -.1), (-.14, -.57, -.07), (.14, -.57, -.07), (.28, -.5, -.1)], .025, farve('#c98a10')), [kugle((.1, .05, .07), farve('#ff9d5c', .5), (s * .45, -.37, -.08), (0, 0, s * 40)) for s in (-1, 1)],
           [gruppe(ror([(s * .22, 0, .48), (s * .3, 0, .72), (s * .4, -.02, .86)], .035, M), kugle(.1, farve('#ff4d5e', .2, lak=1), (s * .41, -.02, .9))) for s in (-1, 1)], sted=(-1.08, -.42, 1.38), drej=(0, 0, 4))
    # donut
    def donut(sted, f, s=1.0, d=(0, 0, 0)):
        rn = Random(3)
        kr = [ror([(-.045, 0, 0), (.045, 0, 0)], .018, farve(c, .4), (.3 * math.cos(a) + rn.uniform(-.07, .07), .3 * math.sin(a) + rn.uniform(-.07, .07), .335), (0, 0, rn.uniform(0, 180)), blodt=False) for a, c in [(i * math.tau / 18, ('#ffffff', '#ffd32e', '#38b6f0', '#5ccf4c')[i % 4]) for i in range(18)]]
        return gruppe(ring(.3, .17, farve('#e0a05a', .7, blod=.1), (0, 0, .15)), gruppe(ring(.3, .175, farve(f, .2, lak=.9)), sted=(0, 0, .225), stor=(1.02, 1.02, .62)), kr, sted=sted, drej=d, stor=s)
    donut((-.28, -1.2, .02), '#ff7fb8', 1.08, (24, 0, 0))
    donut((.45, .45, 0), '#8a4a2a', .8, (14, 0, 0))

    def slik(sted, f, d=0, s=1.0):
        K = farve(f, .15, lak=1)
        return gruppe(kugle((.2, .16, .16), K), [ring(.13, .02, farve('#ffffff', .3), (x, 0, 0), (0, 90, 0)) for x in (-.07, .07)], [cyl(.05, .17, K, (q * .25, 0, 0), r2=.14, kant=.02, drej=(0, q * 90, 0)) for q in (-1, 1)], sted=sted, drej=(0, 12, d), stor=s)
    slik((-1.62, -1.05, .17), '#38b6f0', 30, 1.1)
    slik((1.5, -1.15, .17), '#5ccf4c', -30, 1.1)
    gruppe(pind((0, 0, 0), (0, 0, .62), .03, farve('#ffffff')), cyl(.27, .12, farve('#ff4d5e', .15, lak=1), (0, 0, .8), kant=.05, drej=(90, 0, 0)), ror([((.02 + .023 * i) * math.cos(i * .75), -.065, .8 + (.02 + .023 * i) * math.sin(i * .75)) for i in range(10)], .02, farve('#ffffff')), sted=(-.35, 1.25, 0), drej=(0, 10, 0), stor=1.2)
    return dict(midt=(.02, 0, .86), bredde=4.5, hoejde=31, drej=-6)


def braetspil():
    B, R, Y = farve('#2b6fe0', .28, lak=.7), farve('#f0453a', .25, lak=.7), farve('#ffcb2e', .25, lak=.7)
    t = .46
    huller = [cyl(.185, .8, None, ((c - 2) * t, 0, .42 + r * t), kant=0, drej=(90, 0, 0), sider=40) for c in range(5) for r in range(4)]
    plade_ = _plade_med_huller((5 * t + .18, .3, 4 * t + .2), B, huller, (0, 0, .42 + 1.5 * t))
    bak = ['YRYRR', 'RYRY.', '.RYR.', '..R..']
    br = [gruppe(cyl(.2, .13, R if q == 'R' else Y, kant=.03, drej=(90, 0, 0)), ring(.13, .016, farve('#c9271f' if q == 'R' else '#e5a50f', .3), (0, -.068, 0), (90, 0, 0)), sted=((c - 2) * t, 0, .42 + r * t)) for r, rk in enumerate(bak) for c, q in enumerate(rk) if q != '.']
    fod = [kasse(.16, .95, .16, B, (s * 1.27, 0, .08), .06) for s in (-1, 1)] + [kasse(.14, .34, .5, B, (s * 1.27, 0, .28), .05) for s in (-1, 1)]
    gruppe(plade_, br, fod, sted=(-.15, .55, 0), drej=(0, 0, -8), stor=1.18)
    gruppe(cyl(.2, .13, Y, kant=.03, drej=(90, 0, 0)), ring(.13, .016, farve('#e5a50f', .3), (0, -.068, 0), (90, 0, 0)), sted=(.78, .45, 2.95), drej=(0, 20, -8), stor=1.18)
    # springeren
    H = farve('#f7ead2', .3, lak=.6)
    p = [(-.3, 0), (.32, 0), (.36, .3), (.33, .65), (.2, .95), (.02, 1.12), (-.03, 1.27), (-.12, 1.1), (-.28, 1.0), (-.52, .74), (-.56, .6), (-.46, .5), (-.3, .56), (-.12, .6), (-.2, .4), (-.32, .2)]
    gruppe(drejet([(.5, 0), (.52, .1), (.46, .2), (.38, .24), (.36, .34), (.42, .4), (.38, .47), (.001, .48)], H), gruppe(plade(p, .34, H, kant=.09, glat=2), drej=(90, 0, 0), sted=(.02, 0, .45)), oje((-.16, -.175, 1.33), .055),
           [ror([(.33 - i * .012, -.02, .75 + i * .16), (.42 - i * .05, -.02, .84 + i * .16)], .07, farve('#d9b98a', .4), blodt=False) for i in range(5)], sted=(-1.2, -.7, 0), stor=1.05)
    # dam-brikker og en terning
    def dam(sted, f, m, kr=False):
        return gruppe(cyl(.32, .17, farve(f, .25, lak=.7), (0, 0, .085), kant=.04), ring(.2, .025, farve(m, .3), (0, 0, .17)), sted=sted)
    dam((.35, -.95, 0), '#3b2a22', '#5d463a')
    dam((.38, -.93, .18), '#f7ead2', '#d9b98a')
    dam((-.38, -1.15, 0), '#f0453a', '#c9271f')
    T, P = farve('#ffffff', .2, lak=.8), farve('#22242c', .3)
    gruppe(kasse(.5, .5, .5, T, (0, 0, .25), .1), [kugle((.055, .02, .055), P, (x, -.25, z)) for x, z in ((-.12, .13), (.12, .37), (0, .25))], [kugle((.02, .055, .055), P, (-.25, y, z)) for y, z in ((-.12, .13), (.12, .37), (-.12, .37), (.12, .13))], [kugle((.055, .055, .02), farve('#f0453a', .3), (0, 0, .5))], sted=(1.2, -.85, 0), drej=(0, 0, 28), stor=1.1)
    return dict(midt=(-.05, 0, 1.38), bredde=4.35, hoejde=18, drej=-12)


def _plade_med_huller(maal, f, huller, sted):
    """En kasse med runde huller. Hullerne skæres først, og så rundes alle kanter, også hullernes."""
    o = kasse(*maal, f, sted, .035)
    o.data.materials.clear()
    o.data.materials.append(f)
    return gruppe(skaer(o, *huller), huller)


def hovedbrud():
    # parkeringspladsen set skråt oppefra
    A, K, H = farve('#59617a', .85), farve('#8b95ad', .6), farve('#ffffff', .6)
    kasse(3.7, 3.5, .2, A, (0, 0, .1), .08)
    [kasse(*m, K, s, .06) for m, s in (((3.7, .16, .3), (0, 1.72, .22)), ((3.7, .16, .3), (0, -1.72, .22)), ((.16, 3.5, .3), (1.8, 0, .22)), ((.16, 1.25, .3), (-1.8, 1.15, .22)), ((.16, 1.25, .3), (-1.8, -1.15, .22)))]
    [kasse(.05, .55, .012, H, (x, y, .205), .004) for x in (-1.15, -.58, 0, .58, 1.15) for y in (-1.3, 1.3)]
    pil = plade([(-.55, 0), (-.1, .42), (-.1, .17), (.5, .17), (.5, -.17), (-.1, -.17), (-.1, -.42)], .1, farve('#4fd463', .3, lak=.5, lys=.25), (-2.02, 0, .12), kant=.03)
    pil.scale = (.95, 1.05, 1)
    z = .2
    bil('#e5262b', 1.45, .72, kasse_=False, sted=(-.95, .02, z), stor=1.0)
    gruppe(bamsehoved(sted=(0, 0, .02), stor=.6), sted=(-.82, .02, .17), drej=(0, 0, -30))
    ring(.12, .022, farve('#22242c'), (-1.25, -.06, .8), (0, -35, 0))
    bil('#3f8fee', 1.45, .72, sted=(.45, .22, z), drej=(0, 0, 90))
    bil('#ffc02e', 1.45, .72, sted=(.0, -1.2, z))
    bil('#b06be0', 1.3, .7, sted=(1.33, -.35, z), drej=(0, 0, -90))
    # bussen bagest
    F, V, S = farve('#5ccf4c', .28, lak=.7), farve('#bfe6fa', .08, lak=1), farve('#2b2d35', .7)
    gruppe(kasse(2.1, .74, .85, F, (0, 0, .58), .12), kasse(1.8, .77, .26, V, (.08, 0, .76), .06), [kasse(.07, .79, .28, F, (x, 0, .76), .02) for x in (-.55, -.1, .35, .78)], kasse(.05, .6, .3, V, (-1.04, 0, .74), .03), [cyl(.21, .17, S, (x, y, .21), kant=.05, drej=(90, 0, 0)) for x in (-.65, .65) for y in (-.33, .33)], [cyl(.1, .19, farve('#e9edf2', .3, .3), (x, y, .21), kant=.02, drej=(90, 0, 0)) for x in (-.65, .65) for y in (-.33, .33)],
           [kugle((.05, .08, .08), farve('#fff3b8', .2, lys=.6), (-1.05, y, .4)) for y in (-.24, .24)], sted=(-.62, 1.24, z), stor=(.98, .95, .95))
    # et træ og en kegle på kanten
    for x, y in ((-1.98, -.72), (-1.98, .74)):
        gruppe(kasse(.32, .32, .05, farve('#ff7a1f', .5), (0, 0, .03), .02), cyl(.12, .42, farve('#ff7a1f', .5), (0, 0, .25), r2=.03, kant=.02), cyl(.092, .09, farve('#ffffff', .5), (0, 0, .25), r2=.072, kant=0), sted=(x, y, 0))
    return dict(midt=(0, 0, .3), bredde=5.6, hoejde=43, drej=-18)


def rydop():
    # flettet kurv
    K, L = farve('#d99a52', .7), farve('#b87634', .75)
    n, dele = 28, []
    for lag in range(6):
        z = .12 + lag * .175
        r = 1.12 + lag * .045
        dele.append(ror([((r + .045 * (1 if (i + lag) % 2 else -1)) * math.cos(i * math.tau / n), (r + .045 * (1 if (i + lag) % 2 else -1)) * math.sin(i * math.tau / n), z) for i in range(n)], .092, K, lukket=True))
    dele += [pind((1.11 * math.cos(a), 1.11 * math.sin(a), .02), (1.36 * math.cos(a), 1.36 * math.sin(a), 1.12), .05, L) for a in [i * math.tau / 14 + .1 for i in range(14)]]
    dele += [ring(1.4, .12, K, (0, 0, 1.16)), cyl(1.1, .1, L, (0, 0, .06)), cyl(1.28, .06, farve('#8a5626', .9), (0, 0, .8))]
    dele += [gruppe(ring(.34, .085, L, (0, 0, 0), (90, 0, 90), 0, 180), sted=(s * 1.42, 0, 1.16), drej=(0, s * 48, s * -24)) for s in (-1, 1)]
    gruppe(dele)
    bamse(arm_v=((-.5, -.1, .95), (-.85, -.2, 1.15), (-.92, -.3, 1.6)), arm_h=((.5, -.1, .95), (.85, -.35, .85), (.92, -.62, .72)), ben=False, sloejfe='#3f8fee', sted=(-.28, .1, .72), stor=.98, drej=(0, 0, -8))
    # bold med farvede baner
    b = kugle(.44, farve('#e5392f', .25, lak=.7), (0, 0, 0))
    for i, f in enumerate(('#ffffff', '#ffcb2e', '#ffffff', '#3f8fee', '#ffffff')):
        b.data.materials.append(farve(f, .25, lak=.7))
    for q in b.data.polygons:
        c = q.center
        q.material_index = 0 if abs(c.z) > .425 else int((math.atan2(c.y, c.x) + math.pi) / math.tau * 6) % 6
    gruppe(b, sted=(.8, -.1, 1.45), drej=(35, 25, 0))
    # bog og farveblyant
    gruppe(kasse(.62, .14, .85, farve('#7e55c7', .5), r=.03), kasse(.58, .1, .82, farve('#fffdf5', .8), (.035, 0, .02), .01), kasse(.02, .15, .86, farve('#5f3aa6', .5), (-.3, 0, 0), .01), stjerne(.17, .075, .03, farve('#ffc93c', **GULD), (0, -.08, .08)), sted=(.5, .65, 1.75), drej=(-8, 18, -6))
    gruppe(cyl(.09, .95, farve('#2fb0a4', .4, lak=.4), kant=.01, sider=6), cyl(.09, .2, farve('#f0cf9a', .7), (0, 0, .575), r2=.03, kant=0), cyl(.032, .07, farve('#2fb0a4', .4), (0, 0, .7), r2=.004, kant=0), sted=(-1.0, .55, 1.6), drej=(0, -20, 0))
    # på gulvet: et æble og en klods
    A = farve('#e8322e', .2, blod=.1, lak=.8)
    gruppe(drejet([(.001, .06), (.1, .02), (.22, .05), (.33, .22), (.36, .4), (.3, .57), (.16, .64), (.05, .6), (.001, .55)], A), ror([(0, 0, .55), (.02, 0, .7), (.07, 0, .8)], .025, farve('#6b4423')), kugle((.14, .06, .03), farve('#5cbf45', .5), (.17, 0, .76), (0, -25, 0)), sted=(1.3, -1.12, 0), stor=1.0)
    gruppe(kasse(.5, .5, .5, farve('#ffc02e', .35, lak=.4), (0, 0, .25), .06), stjerne(.17, .08, .03, farve('#ffffff', .4), (0, -.255, .25)), kugle((.12, .12, .02), farve('#ffffff', .4), (0, 0, .5)), sted=(-1.25, -1.15, 0), drej=(0, 0, 24))
    return dict(midt=(0, 0, 1.33), bredde=4.35, hoejde=20, drej=-6)


def pizza():
    B, O, S = farve('#e0a050', .75, blod=.08), farve('#ffd35a', .38, blod=.15, lak=.25), farve('#d8402a', .5)
    P, C = farve('#d63a2c', .4, blod=.1, lak=.3), farve('#9c2620', .5)
    rn = Random(11)
    A0, A1 = -118, -70     # det løftede stykke, i grader

    def kile(a0, a1, r, h, f, kant=.03):
        n = max(3, int(abs(a1 - a0) / 5))
        return plade([(0, 0)] + [(r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)], h, f, kant=kant)

    def skorpe(a0, a1):
        n = max(4, int((a1 - a0) / 9))
        p = [(1.62 * math.cos(math.radians(a0 + (a1 - a0) * i / n)), 1.62 * math.sin(math.radians(a0 + (a1 - a0) * i / n)), .16) for i in range(n + 1)]
        return ror(p, [.19 + rn.uniform(-.018, .018) for _ in p], B)

    def pep(x, y, z=.3, r=.215):
        return gruppe(cyl(r, .06, P, kant=.025), ring(r * .93, .018, C, (0, 0, .025)), [kugle((.022, .022, .01), farve('#f0a08c'), (rn.uniform(-.12, .12), rn.uniform(-.12, .12), .032)) for _ in range(4)], sted=(x, y, z), drej=(rn.uniform(-5, 5), rn.uniform(-5, 5), 0))

    def oliven(x, y, z=.31):
        return ring(.065, .034, farve('#3a3f35', .25, lak=.6), (x, y, z))

    def blad(x, y, d, z=.32):
        return gruppe(plade([(-.17, 0), (-.06, .08), (.08, .07), (.18, 0), (.08, -.07), (-.06, -.08)], .025, farve('#3f9d3a', .5), kant=.01, glat=1), pind((-.15, 0, .015), (.15, 0, .015), .008, farve('#8fd06a')), sted=(x, y, z), drej=(8, -8, d))
    # bræt, bund, sovs og ost
    cyl(2.05, .16, farve('#c48a4e', .6, lak=.2), (0, 0, .0), kant=.05), ring(1.93, .02, farve('#a56f38', .6), (0, 0, .08))
    bund = gruppe(gruppe(kile(A1, A0 + 360, 1.62, .13, B), sted=(0, 0, .1)), gruppe(kile(A1 + 1, A0 + 359, 1.54, .06, S), sted=(0, 0, .19)), gruppe(kile(A1 + 1.5, A0 + 358.5, 1.47, .08, O, .035), sted=(0, 0, .235)), skorpe(A1 + 4, A0 + 356),
                  [pep(1.05 * math.cos(math.radians(a)), 1.05 * math.sin(math.radians(a))) for a in (-42, 8, 57, 104, 152, 205)], [pep(.45 * math.cos(math.radians(a)), .45 * math.sin(math.radians(a))) for a in (30, 165)],
                  [oliven(r * math.cos(math.radians(a)), r * math.sin(math.radians(a))) for a, r in ((-18, .72), (33, 1.25), (80, .78), (128, 1.2), (178, 1.28), (230, .6), (-58, 1.3))],
                  [blad(r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), d) for a, r, d in ((-10, 1.3, 30), (78, 1.2, 100), (130, .7, 10), (180, .85, 60), (227, 1.28, 140), (50, .62, -20))], sted=(0, 0, .08))
    # stykket, der løftes, med smeltet ost i tråde
    m = math.radians((A0 + A1) / 2)
    st = gruppe(gruppe(kile(A0 + 2, A1 - 2, 1.62, .13, B), sted=(0, 0, .1)), gruppe(kile(A0 + 3, A1 - 3, 1.54, .06, S), sted=(0, 0, .19)), gruppe(kile(A0 + 3, A1 - 3, 1.47, .09, O, .035), sted=(0, 0, .24)), skorpe(A0 + 7, A1 - 7), pep(1.12 * math.cos(m + .09), 1.12 * math.sin(m + .09), .31), pep(.68 * math.cos(m - .06), .68 * math.sin(m - .06), .31, .18), oliven(1.32 * math.cos(m - .22), 1.32 * math.sin(m - .22), .315), blad(.92 * math.cos(m - .2), .92 * math.sin(m - .2), 20))
    st.location = (.8 * math.cos(m), .8 * math.sin(m) - .06, .5)
    st.rotation_euler = (math.radians(-17), 0, 0)
    for a, r, k in ((A0 + 3, .75, .5), (A0 + 3, 1.15, .4), (A1 - 3, .7, .5), (A1 - 3, 1.1, .4), (A0 + 24, .12, .3)):
        g = math.radians(a)
        x, y = r * math.cos(g), r * math.sin(g)
        ud = -1 if a < -95 else 1
        ror([(x + ud * .05, y, .33), (x + ud * .02, y - .12, .3 + k * .35), (x, y - .22, .3 + k * .9)], [.06, .025, .05], O)
    # pizzahjulet
    M = farve('#dfe5ec', .18, .95)
    gruppe(cyl(.42, .035, M, kant=.012, drej=(90, 0, 0)), cyl(.09, .13, farve('#ffc93c', **GULD), kant=.02, drej=(90, 0, 0)), [pind((0, y, 0), (.42, y, .42), .035, M) for y in (-.07, .07)], ror([(.4, 0, .4), (.7, 0, .7), (1.02, 0, 1.02)], [.1, .13, .11], farve('#e5392f', .3, lak=.7)), sted=(1.12, -1.55, .43), drej=(0, 0, 14), stor=.9)
    # en tomat
    gruppe(kugle((.34, .34, .29), farve('#ea3b2c', .15, blod=.1, lak=1), (0, 0, .28)), [ror([(0, 0, .56), (.1 * math.cos(a), .1 * math.sin(a), .59), (.2 * math.cos(a), .2 * math.sin(a), .53)], [.03, .03, .008], farve('#3f9d3a')) for a in [i * math.tau / 5 for i in range(5)]], pind((0, 0, .55), (.02, 0, .68), .025, farve('#3f9d3a')), sted=(-1.72, -1.32, 0))
    return dict(midt=(.1, -.2, .2), bredde=5.4, hoejde=44, drej=0, jord=False)


def dj():
    # pulten med lysende felter
    D, S = farve('#3a2f6b', .35, lak=.5), farve('#5a4a9c', .4, lak=.4)
    F = ['#ff4d6d', '#ffb01f', '#ffe23a', '#4fdc6a', '#34c3ff', '#b46bff']
    felter = [kasse(.33, .29, .1, farve(F[(c + r * 2) % 6], .3, lys=.55), ((c - 2.5) * .42, (r - 1) * .37, .12), .045) for c in range(6) for r in range(3)]
    def plade2(x):
        return gruppe(cyl(.4, .06, farve('#1c1a2a', .2, lak=.8), kant=.02), [ring(q, .006, farve('#4a4666', .3), (0, 0, .032)) for q in (.2, .27, .34)], cyl(.13, .075, farve('#ff4d6d' if x < 0 else '#34c3ff', .4), kant=.01), cyl(.02, .12, farve('#dfe5ec', .2, .9)), cyl(.44, .05, farve('#dfe5ec', .25, .8), (0, 0, -.03), kant=.015), sted=(x, 0, .13))
    gruppe(kasse(4.0, 1.35, .95, D, (0, 0, .475), .1), [kasse(3.7, .04, .06, farve('#ff5fb0', lys=1.0), (0, -.68, z), .02) for z in (.16,)], [kasse(.15, .05, h, farve(F[i % 6], lys=.6), ((i - 6) * .27, -.685, .3 + h / 2), .02) for i, h in enumerate((.12, .26, .4, .3, .18, .34, .46, .28, .14, .32, .42, .24, .12))],
           gruppe(kasse(3.95, 1.3, .14, S, (0, 0, .02), .06), felter, plade2(-1.6), plade2(1.6), drej=(16, 0, 0), sted=(0, -.05, 1.05)), sted=(0, -.7, 0))
    froe(sted=(-1.38, .45, .74), drej=(0, 6, 6), stor=1.0)
    gris(sted=(1.42, .45, .66), drej=(0, -6, -6), stor=1.0)
    R, H = farve('#ff4d6d', .3, lak=.6), farve('#f2f4f8', .3, lak=.5)
    gruppe(bamse(arm_v=((-.5, -.1, .95), (-.72, -.35, .8), (-.6, -.75, .72)), arm_h=((.5, -.1, .95), (.85, -.1, 1.2), (.98, -.15, 1.65)), ben=False),
           ror([(.6 * math.cos(math.radians(a)), .02, 1.6 + .6 * math.sin(math.radians(a))) for a in (0, 25, 50, 75, 90, 105, 130, 155, 180)], .055, H), [gruppe(cyl(.23, .16, R, kant=.05, drej=(0, 90, 0)), cyl(.13, .19, H, kant=.03, drej=(0, 90, 0)), sted=(s * .6, 0, 1.56)) for s in (-1, 1)], sted=(0, .55, .82), stor=1.02)

    def node(sted, f, s=1.0, d=0, dob=False):
        N = farve(f, .25, lak=.8)
        x = [kugle((.14, .08, .105), N, (0, 0, 0), (0, -20, 0)), pind((.12, 0, .02), (.12, 0, .55), .032, N)]
        x += [kugle((.14, .08, .105), N, (.42, 0, .04), (0, -20, 0)), pind((.54, 0, .06), (.54, 0, .59), .032, N), pind((.12, 0, .53), (.54, 0, .57), .06, N)] if dob else [ror([(.12, 0, .55), (.26, 0, .45), (.28, 0, .28)], [.05, .04, .015], N)]
        return gruppe(x, sted=sted, stor=s, drej=(0, d, 0))
    node((-1.12, .3, 2.95), '#ffe23a', 1.0, -10)
    node((.72, .3, 3.15), '#34c3ff', .95, 10, True)
    node((-.55, .4, 3.45), '#ff4d6d', .7, 8)
    return dict(midt=(0, 0, 1.78), bredde=4.75, hoejde=17, drej=0)


def hullet():
    # jordskiven med et rigtigt hul i, og en lilla hvirvel ned i det
    G = farve('#7cc84f', .85)
    drejet([(1.3, .3), (2.12, .3), (2.2, .24), (2.2, .1)], G)
    drejet([(2.18, .14), (2.14, -.16), (1.7, -.62), (1.2, -.95), (.7, -1.15), (.001, -1.2)], farve('#9a6338', .9))
    ring(1.3, .07, farve('#b46bff', .3, lys=.9), (0, 0, .3))
    drejet([(1.3, .3), (1.22, .05), (1.05, -.2), (.8, -.45), (.5, -.65), (.001, -.75)], farve('#12071f', .7))
    for arm in range(3):
        p, r = [], []
        for i in range(15):
            t = i / 14
            a = arm * math.tau / 3 + t * 4.4
            R = 1.22 * (1 - t) + .1
            p.append((R * math.cos(a), R * math.sin(a), .22 - .72 * t ** 1.2))
            r.append(.075 * (1 - t) + .012)
        ror(p, r, farve(('#c98aff', '#8f4bea', '#ff7fd6')[arm], .4, lys=.7))
    # ting, der er på vej ned
    H, T, V = farve('#fff1d6', .7), farve('#e5533d', .55), farve('#bfe6fa', .1, lak=1)
    gruppe(kasse(.85, .7, .68, H, (0, 0, .34), .04), plade([(-.6, 0), (.6, 0), (0, .55)], .9, T, (0, 0, .64), (90, 0, 0), .04), kasse(.2, .05, .4, farve('#3f8fee', .5), (-.18, -.35, .22), .03), kasse(.22, .05, .22, V, (.2, -.35, .4), .03), kasse(.14, .14, .4, T, (.28, .1, 1.05), .02), sted=(-.72, .55, .55), drej=(12, -20, 8), stor=1.0)
    F, S = farve('#ffc02e', .28, lak=.7), farve('#2b2d35', .7)
    gruppe(kasse(1.6, .66, .75, F, (0, 0, .52), .11), kasse(1.35, .69, .24, V, (.06, 0, .67), .05), [kasse(.06, .71, .26, F, (x, 0, .67), .02) for x in (-.38, 0, .38)], kasse(.05, .5, .26, V, (-.79, 0, .66), .03), [cyl(.19, .14, S, (x, y, .19), kant=.04, drej=(90, 0, 0)) for x in (-.48, .48) for y in (-.3, .3)], [cyl(.09, .16, farve('#e9edf2', .3, .3), (x, y, .19), kant=.02, drej=(90, 0, 0)) for x in (-.48, .48) for y in (-.3, .3)],
           [kugle((.05, .07, .07), farve('#fff3b8', lys=.8), (-.8, y, .38)) for y in (-.2, .2)], sted=(.82, .5, .72), drej=(6, -24, 14), stor=.95)
    ko(sted=(.1, -.5, .32), drej=(0, 20, 10), stor=.74)
    trae((-1.6, .75, .28), .72)
    gran((-1.05, 1.45, .28), .66)
    trae((1.45, 1.2, .28), .72, '#58b043')
    gran((1.72, -.55, .28), .5)
    for x, y, f in ((-1.5, -.62, '#ff6f91'), (-1.2, -1.15, '#ffd23a'), (.95, -1.35, '#ffffff'), (.3, -1.6, '#ff6f91')):
        gruppe([kugle((.07, .07, .035), farve(f, .5), (.075 * math.cos(a), .075 * math.sin(a), 0)) for a in [i * math.tau / 5 for i in range(5)]], kugle(.05, farve('#ffb01f', .5), (0, 0, .02)), sted=(x, y, .34), drej=(15, 0, 0))
    return dict(midt=(0, 0, .5), bredde=4.75, hoejde=33, drej=-4, jord=False)


def dinokamp():
    # tyrannosaurussen kommer fra venstre og triceratopsen fra højre; begge er bygget med næsen mod -y og drejet
    G, GM, L = farve('#2fa56a', .45, blod=.1, lak=.2), farve('#1b7148', .5), farve('#f3e7ae', .5)
    T, R, K = farve('#fffdf2', .25, lak=.6), farve('#a3283a', .5), farve('#fff3cf', .35, lak=.3)
    krop = ler([kugle((.52, .78, .6), None, (0, .1, 1.32), (18, 0, 0)), ror([(0, -.3, 1.55), (0, -.62, 1.95), (0, -.72, 2.35)], [.46, .37, .36], None),
                ror([(0, .55, 1.25), (0, 1.15, 1.05), (0, 1.75, 1.15), (0, 2.25, 1.5)], [.46, .3, .17, .05], None)]
               + [d for s in (-1, 1) for d in (kugle((.27, .42, .48), None, (s * .4, .12, .98)), ror([(s * .42, .2, .7), (s * .42, .22, .42), (s * .42, .02, .16)], [.22, .16, .15], None), kugle((.22, .36, .14), None, (s * .42, -.16, .14)),
                                               ror([(s * .38, -.55, 1.5), (s * .5, -.85, 1.38), (s * .42, -1.0, 1.5)], [.12, .09, .075], None))], G)
    mave = kugle((.4, .5, .56), L, (0, -.26, 1.22), (24, 0, 0))
    hoved = gruppe(ler([kugle((.45, .5, .42), None), kugle((.36, .56, .25), None, (0, -.48, -.02)), kugle(.17, None, (-.25, -.12, .33)), kugle(.17, None, (.25, -.12, .33))], G),
                   ler([kugle((.31, .52, .12), None, (0, -.34, -.45), (16, 0, 0)), kugle((.32, .25, .28), None, (0, .06, -.3))], G),
                   kugle((.27, .5, .17), R, (0, -.32, -.26), (8, 0, 0)), kugle((.17, .3, .06), farve('#f0798a', .4), (0, -.42, -.36), (16, 0, 0)),
                   [cyl(.055, .17, T, (.335 * math.cos(a), -.46 - .5 * math.sin(a), -.2), r2=.008, kant=.01, drej=(180, 0, 0)) for a in [math.radians(q) for q in (8, 30, 52, 74, 106, 128, 150, 172)]],
                   [cyl(.045, .13, T, (.28 * math.cos(a), -.36 - .44 * math.sin(a), -.36 - .1 * math.sin(a)), r2=.008, kant=.01) for a in [math.radians(q) for q in (20, 45, 70, 110, 135, 160)]],
                   [stort_oje((s * .26, -.25, .37), .165, (.1, -.12)) for s in (-1, 1)], [kasse(.32, .14, .09, GM, (s * .25, -.34, .52), .04, (0, s * -20, 0)) for s in (-1, 1)],
                   [kugle((.04, .035, .035), GM, (s * .12, -1.0, .07)) for s in (-1, 1)], sted=(0, -.82, 2.5), drej=(-4, 0, -14), stor=1.12)
    striber = [ror([(s * .08, y, z + .035), (s * .3, y + .02, z - .1), (s * .46, y + .05, z - .36)], [.055, .05, .012], GM) for s in (-1, 1) for y, z in ((-.12, 1.93), (.2, 1.88), (.5, 1.72))]
    klo = [kugle((.055, .09, .05), K, (s * .42 + d, -.5, .09)) for s in (-1, 1) for d in (-.13, 0, .13)]
    gruppe(krop, mave, hoved, striber, klo, sted=(-1.12, .45, 0), drej=(0, 0, 46))

    O, OM, F = farve('#f08a35', .45, blod=.1, lak=.2), farve('#b9561a', .5), farve('#ffc873', .45, blod=.1)
    krop = ler([kugle((.56, .82, .54), None, (0, .4, .84)), kugle((.38, .4, .38), None, (0, -.3, .92)), ror([(0, 1.05, .8), (0, 1.5, .6), (0, 1.9, .5)], [.32, .18, .04], None)]
               + [cyl(.2, .6, None, (x, y, .3), kant=.06) for x in (-.34, .34) for y in (-.12, .85)], O)
    krave = [(.86 * math.cos(math.radians(a)) * (1 + .07 * (i % 2)), .86 * math.sin(math.radians(a)) * (1 + .07 * (i % 2))) for i, a in enumerate(range(-24, 205, 12))]
    skjold = gruppe(plade(krave, .13, OM, kant=.05, glat=1), plade([(x * .84, y * .84 + .02) for x, y in krave], .17, F, (0, 0, .02), kant=.05, glat=1),
                    [kugle(.075, K, (.86 * math.cos(math.radians(a)), .86 * math.sin(math.radians(a)), .02)) for a in range(-6, 200, 32)], sted=(0, .08, .12), drej=(68, 0, 0))
    hov = gruppe(ler([kugle((.44, .46, .4), None), kugle((.31, .42, .28), None, (0, -.38, -.12))], O), kugle((.2, .2, .2), F, (0, -.68, -.16)), skjold,
                 [ror([(s * .24, -.2, .3), (s * .32, -.5, .56), (s * .3, -.82, .72)], [.11, .08, .012], K) for s in (-1, 1)], ror([(0, -.62, .06), (0, -.76, .22), (0, -.8, .36)], [.09, .06, .012], K),
                 [oje((s * .27, -.37, .1), .085) for s in (-1, 1)], [ror([(s * .14, -.42, .24), (s * .36, -.33, .19)], .028, OM, blodt=False) for s in (-1, 1)],
                 ror([(-.2, -.66, -.27), (0, -.84, -.3), (.2, -.66, -.27)], .018, OM), sted=(0, -.72, 1.12), drej=(8, 0, 12), stor=1.12)
    striber = [ror([(s * .06, y, z + .02), (s * .32, y, z - .09), (s * .52, y, z - .34)], [.055, .05, .012], OM) for s in (-1, 1) for y, z in ((.25, 1.36), (.52, 1.36), (.8, 1.28))]
    taer = [kugle((.06, .06, .06), K, (x + d, y - .18, .06)) for x in (-.34, .34) for y in (-.12, .85) for d in (-.1, 0, .1)]
    gruppe(krop, hov, striber, taer, sted=(1.12, -.4, 0), drej=(0, 0, -46), stor=1.04)
    return dict(midt=(0, 0, 1.42), bredde=4.95, hoejde=11, drej=0)


def frisoer():
    # puddelhunden er lige blevet klippet: turkise totter, hvid krave og butterfly
    H, B, TU = farve('#fdfcf8', .8, blod=.1), farve('#e9dccb', .65, blod=.1), farve('#22c3b6', .7, blod=.08)

    def tot(r, n, midt, f, stil=(1, 1, 1), lille=.36, fro=1):
        """En rund dusk af krøller: små kugler jævnt fordelt på en stor."""
        ud = [kugle([r * q * .9 for q in stil], f, midt)]
        for i in range(n):
            z = 1 - 2 * (i + .5) / n
            a, q = i * 2.39996 + fro, math.sqrt(1 - z * z)
            ud.append(kugle(r * lille, f, (midt[0] + r * .86 * q * math.cos(a) * stil[0], midt[1] + r * .86 * q * math.sin(a) * stil[1], midt[2] + r * .86 * z * stil[2])))
        return ud
    krop = ler([kugle((.52, .46, .7), None, (0, .1, .75)), kugle((.27, .3, .3), None, (-.42, .0, .32)), kugle((.27, .3, .3), None, (.42, 0, .32)),
                ror([(-.24, -.3, 1.0), (-.26, -.42, .55), (-.26, -.48, .16)], .14, None), ror([(.24, -.3, 1.0), (.26, -.42, .55), (.26, -.48, .16)], .14, None), ror([(0, 0, 1.2), (0, -.05, 1.75)], .24, None)], B)
    poter = [tot(.2, 26, (s * .27, -.47, .34), H) for s in (-1, 1)] + [kugle((.18, .25, .13), B, (s * .27, -.6, .12)) for s in (-1, 1)] + [kugle((.2, .27, .13), B, (s * .55, -.3, .13), (0, 0, s * 20)) for s in (-1, 1)]
    hoved = gruppe(ler([kugle((.5, .46, .48), None), kugle((.27, .3, .22), None, (0, -.42, -.14))], B), kugle((.1, .07, .075), farve(SORT, .1, lak=1), (0, -.73, -.04)), [oje((s * .2, -.43, .12), .1) for s in (-1, 1)],
                   kugle((.13, .09, .11), farve('#8e1f2f', .4), (0, -.61, -.27)), kugle((.09, .06, .07), farve('#ff7d8c', .4), (0, -.67, -.3)), [kugle((.09, .04, .06), farve('#f5a3a3', .5), (s * .36, -.33, -.08), (0, 0, s * 40)) for s in (-1, 1)],
                   tot(.5, 60, (0, .02, .62), TU, (1.05, .9, .8), .32), [tot(.34, 44, (s * .68, .02, -.12), TU, (.8, .8, 1.25), .34) for s in (-1, 1)], sted=(0, -.12, 2.05), drej=(0, -5, 0))
    BL = farve('#ff4f8b', .35, lak=.5)
    sloejfe = gruppe([plade([(0, -.05), (s * .36, -.2), (s * .36, .2), (0, .05)], .13, BL, drej=(90, 0, 0), kant=.04) for s in (-1, 1)], kasse(.15, .19, .17, farve('#ffd23a', .35, lak=.5), r=.05), sted=(0, -.72, 1.42), drej=(-10, 0, 0))
    hund = gruppe(krop, poter, hoved, tot(.5, 60, (0, -.12, 1.17), H, (1.12, .95, .62), .32), sloejfe, tot(.24, 34, (.72, .35, 1.0), TU, lille=.36), ror([(.35, .4, .4), (.6, .42, .6), (.72, .36, .9)], .07, B), sted=(-.42, .15, 0), drej=(0, 0, 8), stor=1.13)
    # saksen, kammen og føntørreren
    S, RO = farve('#dfe5ec', .18, .95), farve('#f0453a', .28, lak=.8)

    def blad(s):
        return gruppe(plade([(-.075, 0), (.075, 0), (.06, 1.0), (0, 1.22), (-.05, 1.0)], .06, S, (0, 0, s * .035), kant=.015), pind((0, .05, s * .035), (s * .1, -.3, s * .035), .055, S), ring(.2, .07, RO, (s * .17, -.52, s * .035)), drej=(0, 0, s * 20))
    gruppe(blad(1), blad(-1), cyl(.07, .17, farve('#ffc02e', .25, .6), kant=.02), sted=(1.3, -.2, 1.5), drej=(84, 8, 0), stor=1.2)
    P = farve('#8a5cf0', .3, lak=.7)
    gruppe(kasse(1.05, .1, .17, P, (0, 0, .3), .04), [kasse(.045, .08, .32, P, (-.47 + i * .094, 0, .1), .015) for i in range(11)], sted=(1.25, -.95, .1), drej=(-58, 0, -14), stor=1.0)
    return dict(midt=(.1, 0, 1.6), bredde=4.55, hoejde=12, drej=-4)


def mine():
    # muldvarpen med hjelm og bor har gravet dinosaurens kranie frem; guld og ædelsten rundt om
    M, MM, R = farve('#5b5673', .6, blod=.08), farve('#8d88a8', .6, blod=.08), farve('#ffa9b4', .4, blod=.2)
    GU, S = farve('#ffc21f', .25, lak=.8), farve('#dfe5ec', .2, .95)
    krop = ler([kugle((.72, .6, .8), None, (0, 0, .86)), kugle((.62, .54, .56), None, (0, -.04, 1.55))]
               + [ror([(s * .55, -.1, 1.2), (s * .86, -.4, 1.05), (s * .74, -.74, 1.02)], [.2, .17, .16], None) for s in (-1, 1)], M)
    mave = kugle((.5, .3, .54), MM, (0, -.37, .8))
    poter = [[kugle((.23, .2, .19), R, (x, y, 1.0)), [ror([(x + d, y - .12, 1.06), (x + d * 1.25, y - .26, 1.0)], [.05, .02], farve('#fffaf0', .3)) for d in (-.12, 0, .12)]] for x, y in ((-.68, -1.2), (.74, -.86))]
    foedder = [[kugle((.27, .36, .13), R, (s * .36, -.34, .13)), [kugle((.055, .09, .05), farve('#fffaf0', .3), (s * .36 + d, -.68, .1)) for d in (-.13, 0, .13)]] for s in (-1, 1)]
    ansigt = [ler([kugle((.36, .3, .24), None, (0, -.5, 1.4)), kugle((.2, .2, .17), None, (0, -.7, 1.44))], R), kugle((.13, .1, .1), farve('#e2607a', .2, lak=1), (0, -.89, 1.5)),
              [oje((s * .27, -.5, 1.68), .1) for s in (-1, 1)], smil((0, -.79, 1.3), .15, .02, '#8a3448')]
    hjelm = gruppe(drejet([(.72, 0), (.74, .05), (.64, .1), (.62, .28), (.5, .5), (.28, .64), (.001, .68)], GU, kant=0), kasse(.16, 1.0, .1, GU, (0, 0, .62), .05),
                   cyl(.21, .16, farve('#8a8f99', .3, .7), (0, -.62, .3), drej=(90, 0, 0)), cyl(.165, .08, farve('#fff7c2', .2, lys=2.2), (0, -.71, .3), drej=(90, 0, 0)), sted=(0, .02, 1.84), drej=(-9, 0, 0))
    # boret peger op mod venstre, og den ene pote holder om det
    bor = gruppe(cyl(.26, .62, farve('#f0672f', .3, lak=.7), kant=.08), cyl(.3, .1, farve('#3a3f55', .4), (0, 0, .33)), cyl(.27, .85, S, (0, 0, .8), r2=.015, kant=.01),
                 ror([((.275 * (1 - t / 40)) * math.cos(t * .62), (.275 * (1 - t / 40)) * math.sin(t * .62), .4 + .8 * t / 40) for t in range(39)], .028, farve('#8b95a5', .25, .9), blodt=False), sted=(-.62, -.92, .9), drej=(8, -42, 0), stor=.92)
    gruppe(krop, mave, poter, foedder, ansigt, hjelm, bor, sted=(-.52, -.2, 0), drej=(0, 0, 4), stor=1.05)

    K, KM, H = farve('#fff3d6', .5, blod=.1), farve('#d8c396', .6), farve('#4a2e1c', .8)
    gruppe(ler([kugle((.62, .62, .56), None, (0, .2, .95)), kugle((.4, .8, .31), None, (0, -.62, .8)), kugle((.2, .16, .12), None, (-.3, -.05, 1.38)), kugle((.2, .16, .12), None, (.3, -.05, 1.38))], K),
           ler([kugle((.36, .82, .13), None, (0, -.52, .3), (7, 0, 0)), kugle((.42, .3, .34), None, (0, .3, .45))], KM),
           [kugle((.13, .2, .2), H, (s * .47, -.14, 1.06), (0, 0, s * -32)) for s in (-1, 1)], [kugle((.055, .05, .07), H, (s * .14, -1.33, .92)) for s in (-1, 1)],
           [cyl(.07, .24, farve('#ffffff', .25, lak=.6), (.37 * math.cos(a), -.6 - .74 * math.sin(a), .52), r2=.01, kant=.01, drej=(180, 0, 0)) for a in [math.radians(q) for q in (0, 22, 44, 68, 90, 112, 136, 158, 180)]],
           sted=(.98, .35, -.14), drej=(0, 0, 34), stor=1.08)

    def sten(sted, r, f, drej=0):
        return gruppe(cyl(r, r * .55, f, (0, 0, r * .95), r2=r * .6, kant=.012, sider=6), cyl(r * .3, r * .7, f, (0, 0, r * .33), r2=r, kant=.012, sider=6), sted=sted, drej=(14, 8, drej))
    [sten(p, r, farve(f, .08, lak=1, blod=.1), v) for p, r, f, v in (((-1.45, -.95, 0), .27, '#22c3e6', 10), ((-1.0, -1.35, 0), .2, '#ff4f8b', 40), ((.55, -1.4, 0), .25, '#8a5cf0', 25), ((.12, -1.5, 0), .19, '#2fcf7a', 5))]
    [kugle((r, r * .9, r * .8), farve('#ffc93c', **GULD), (x, y, r * .7), (0, 0, x * 50)) for x, y, r in ((-.42, -1.45, .15), (-.2, -1.35, .12), (.95, -1.5, .16), (1.2, -1.45, .12), (-1.75, -.65, .14))]
    return dict(midt=(0, 0, 1.22), bredde=4.35, hoejde=12, drej=-3)


def tivoli():
    # et rødt loop, og toget med bamsen, grisen og frøen på vej ud af det
    S, H = farve('#e5322c', .25, lak=.8), farve('#fbfaf5', .4, lak=.3)
    R, Z = 1.28, .42
    # banen: ind fra højre bagved, rundt i loopet og ud mod venstre foran
    p = [(2.3 - i * .23, .62 - .02 * i, Z) for i in range(10)]
    p += [(R * math.sin(a) * -1, .42 - 1.0 * a / math.tau, Z + R * 1.06 * (1 - math.cos(a))) for a in [i * math.tau / 40 for i in range(41)]]
    p += [(-.23 - i * .23, -.6 - .015 * i, Z) for i in range(9)]
    P = [Vector(q) for q in p]
    t = [(P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized() for i in range(len(P))]
    side = Vector((0, 1, 0))
    [ror([tuple(q + side * y) for q in P], .05, S) for y in (-.24, .24)]
    ror([tuple(q - v.cross(side).normalized() * -.12) for q, v in zip(P, t)], .07, S)
    [pind(tuple(q - side * .26), tuple(q + side * .26), .035, H) for q in P[::2]]
    # stolperne holder loopet fra siden
    [pind((x * 1.75, y, 0), (x * .12, y, Z + 2 * R * 1.06 + .1), .06, H) for x in (-1, 1) for y in (.42,)]
    G = farve('#ffc93c', **GULD)

    def vogn(x, f, hvem, naese=False):
        F = farve(f, .22, lak=.9)
        return gruppe(kasse(.86, .66, .4, F, (0, 0, .32), .12), kasse(.62, .5, .08, farve('#5a3a22', .7), (.02, 0, .5), .03), [kugle((.34, .33, .22), F, (-.42, 0, .3)), kugle((.07, .12, .1), farve('#fff7c2', .2, lys=1.6), (-.74, 0, .32))] if naese else [],
                      pind((-.26, -.3, .72), (-.26, .3, .72), .04, G), [cyl(.13, .08, farve('#2b2d35', .5), (a, -.32, .1), kant=.03, drej=(90, 0, 0)) for a in (-.25, .25)], stjerne(.13, .06, .04, G, (.02, -.35, .33), kant=.01), hvem, sted=(x, -.66, Z), stor=1.02)
    vogn(-1.18, '#2f7fe0', bamsehoved(sted=(.06, 0, -.02), stor=.62, drej=(0, 0, -24)), True)
    vogn(-.18, '#ffc02e', gris(sted=(.06, 0, .3), stor=.6, drej=(0, 0, -18)))
    vogn(.82, '#35b36a', froe(sted=(.06, 0, .3), stor=.62, drej=(0, 0, -14)))
    trae((1.55, .75, 0), .8), gran((-1.6, .85, 0), .8), trae((-1.1, 1.2, 0), .6, '#f0a3c4')
    return dict(midt=(0, 0, 1.55), bredde=4.7, hoejde=12, drej=-16)


def museum():
    # kraniet af en tyrannosaurus gaber på sit podie mellem to fakler; snuden peger skråt frem mod venstre
    B, S, T, H = farve('#f6e6c0', .55, blod=.12), farve('#dcbf88', .6), farve('#fffdf4', .25, lak=.6), farve('#3a2733', .8)
    over = ler([kugle((.56, .52, .5), None, (0, .28, .02)), kugle((.44, .62, .36), None, (0, -.36, -.04)), kugle((.34, .46, .29), None, (0, -.92, -.08)), kugle((.27, .3, .24), None, (0, -1.22, -.1))]
               + [kugle(.17, None, (s * .3, -.02, .4)) for s in (-1, 1)] + [ror([(s * .5, .45, .1), (s * .56, .3, -.3), (s * .5, .2, -.55)], [.18, .16, .14], None) for s in (-1, 1)], B)
    huller = [[kugle((.1, .19, .2), H, (s * .47, .02, .13), (0, 0, s * 14)), kugle((.09, .22, .14), H, (s * .385, -.45, .04), (0, 0, s * 12)), kugle((.06, .09, .07), H, (s * .2, -1.24, .02), (0, 0, s * 30)),
               kugle((.08, .15, .24), H, (s * .54, .42, -.06))] for s in (-1, 1)]
    bue = lambda a, b, z: (b * math.cos(a), -.42 - 1.0 * math.sin(a), z)
    top = [cyl(.075, .34 if i % 2 else .25, T, bue(math.radians(q), .3, -.42), r2=.012, kant=.01, drej=(180, 0, 0)) for i, q in enumerate((6, 24, 41, 58, 75, 105, 122, 139, 156, 174))]
    kaebe = gruppe(ler([ror([(s * .46, .3, -.02), (s * .4, -.25, -.12), (s * .27, -.95, -.1), (0, -1.2, -.08)], [.19, .18, .16, .16], None) for s in (-1, 1)], S),
                   [cyl(.065, .24, T, (.32 * math.cos(a), -.3 - .84 * math.sin(a), .13), r2=.012, kant=.01) for a in [math.radians(q) for q in (8, 28, 48, 68, 112, 132, 152, 172)]], sted=(0, .1, -.62), drej=(24, 0, 0))
    gruppe(over, huller, top, kaebe, sted=(.12, .15, 2.24), drej=(-8, 0, -48), stor=1.12)
    P, L, G = farve('#8a83a8', .8), farve('#b9b2d2', .75), farve('#ffc93c', **GULD)
    cyl(1.0, .5, P, (0, 0, .27), kant=.06), cyl(1.14, .16, L, (0, 0, .08), kant=.05), cyl(1.1, .16, L, (0, 0, .58), kant=.05), pind((0, .15, .6), (0, .15, 1.9), .075, G)
    TR, J = farve('#7a4a28', .8), farve('#4a4a58', .5, metal=.6)
    for x, y in ((-1.75, .75), (1.75, .75)):
        gruppe(cyl(.3, .1, J, (0, 0, .05), kant=.03), cyl(.075, 1.5, TR, (0, 0, .8), r2=.1), cyl(.15, .26, J, (0, 0, 1.6), r2=.24, kant=.03),
               drejet([(.02, 0), (.21, .12), (.25, .3), (.17, .56), (.06, .82), (.004, .96)], farve('#ff7a14', .5, lys=1.3), (0, 0, 1.66)),
               kugle((.13, .07, .24), farve('#ffe27a', .5, lys=2.2), (0, -.2, 1.95)), sted=(x, y, 0))
    return dict(midt=(0, 0, 1.55), bredde=4.7, hoejde=10, drej=0)


ALLE = ['aoe1', 'aoe2', 'fabrik', 'mine', 'tivoli', 'tog', 'expressen', 'grandprix', 'gaard', 'bella', 'orm', 'dinokamp', 'museum', 'frisoer', 'braetspil', 'hovedbrud', 'rydop', 'pizza', 'dj', 'hullet']
