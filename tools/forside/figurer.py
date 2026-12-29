"""Figurer, der går igen på forsidens billeder: bamsen, koen, grisen, frøen, bilen."""
from ler import *

PELS = '#9a5f35'


def bamse(arm_v=((-.5, -.1, .95), (-.78, -.3, .72), (-.6, -.58, .66)), arm_h=((.5, -.1, .95), (.78, -.3, .72), (.6, -.58, .66)),
          ben=True, sloejfe=None, **k):
    B, L = farve(PELS, .75, blod=.08), farve('#ecc291', .75)
    dele = [kugle((.62, .5, .62), None, (0, 0, .62)), kugle((.56, .5, .5), None, (0, 0, 1.55)), kugle(.2, None, (-.42, .02, 1.95)),
            kugle(.2, None, (.42, .02, 1.95)), ror(list(arm_v), .165, None), ror(list(arm_h), .165, None)]
    if ben:
        dele += [kugle((.24, .34, .24), None, (-.36, -.42, .22)), kugle((.24, .34, .24), None, (.36, -.42, .22))]
    ud = [ler(dele, B), kugle((.4, .25, .42), L, (0, -.33, .62)), hovedting()]
    if ben:
        ud += [kugle((.13, .05, .14), L, (x, -.74, .24)) for x in (-.36, .36)]
    if sloejfe:
        S = farve(sloejfe, .5)
        ud += [ler([kugle((.15, .07, .12), None, (-.14, 0, 0), (0, 20, 0)), kugle((.15, .07, .12), None, (.14, 0, 0), (0, -20, 0)), kugle(.075, None)], S, .02, 3)]
        ud[-1].location = (0, -.5, 1.1)
    return gruppe(*ud, **k)


def hovedting():
    """Bamsens ansigt, når hovedets midte er (0, 0, 1.55)."""
    L = farve('#ecc291', .75)
    return [kugle((.26, .2, .2), L, (0, -.44, 1.42)), kugle((.095, .06, .068), farve(SORT, .15, lak=1), (0, -.64, 1.51)), oje((-.21, -.455, 1.66), .078),
            oje((.21, -.455, 1.66), .078), smil((0, -.65, 1.42), .1), kugle((.12, .06, .12), L, (-.42, -.14, 1.95)), kugle((.12, .06, .12), L, (.42, -.14, 1.95))]


def bamsehoved(**k):
    B = farve(PELS, .75, blod=.08)
    return gruppe(ler([kugle((.56, .5, .5), None, (0, 0, 1.55)), kugle(.2, None, (-.42, .02, 1.95)), kugle(.2, None, (.42, .02, 1.95)), kugle((.42, .34, .4), None, (0, .04, 1.0))], B),
                  hovedting(), **k)


def ko(**k):
    """En rund ko, der står med siden til og ser mod kameraet. Hovedet er mod -x."""
    H, P, M = farve('#fbfaf5', .6, blod=.08), farve('#33303a', .6), farve('#f3a6b0', .55, blod=.15)
    krop = ler([kugle((.72, .46, .46), None, (.1, 0, .82)), kugle((.32, .3, .32), None, (-.52, -.05, 1.08))] + [cyl(.13, .5, None, (x, y, .3), kant=.05) for x in (-.36, .55) for y in (-.22, .22)], H)
    hov = gruppe(ler([kugle((.34, .31, .34), None), kugle((.26, .2, .2), None, (0, -.2, -.17))], H, .03),
                 kugle((.25, .17, .165), M, (0, -.29, -.19)), [kugle((.035, .02, .045), farve('#a5525f'), (x, -.455, -.15)) for x in (-.08, .08)],
                 oje((-.14, -.285, .1), .06), oje((.14, -.285, .1), .06), kugle((.16, .1, .19), P, (.15, -.2, .12), (0, 15, 0)), oje((.14, -.31, .1), .06),
                 [kugle((.2, .06, .1), H if s < 0 else P, (s * .42, 0, .1), (0, s * 18, 0)) for s in (-1, 1)],
                 [ror([(s * .16, 0, .28), (s * .24, 0, .4), (s * .2, 0, .5)], [.055, .045, .02], farve('#e8cf9c')) for s in (-1, 1)], smil((0, -.46, -.27), .07, .012, '#a5525f'),
                 sted=(-.78, -.2, 1.35), drej=(0, 0, -8))
    pletter = [kugle((.24, .1, .2), P, (.3, -.4, .95)), kugle((.18, .1, .15), P, (-.12, -.385, .74)), kugle((.2, .3, .1), P, (.45, 0, 1.22)), kugle((.12, .2, .2), P, (.76, -.1, .85))]
    hove = [cyl(.14, .13, P, (x, y, .065), kant=.03) for x in (-.36, .55) for y in (-.22, .22)]
    hale = [ror([(.8, 0, 1.05), (1.02, 0, .95), (1.0, .02, .62)], .035, H), kugle((.07, .07, .12), P, (1.0, .02, .56))]
    return gruppe(krop, hov, pletter, hove, hale, kugle((.17, .14, .11), M, (.3, -.08, .42)), **k)


def gris(**k):
    """Grisens hoved og overkrop med armene i vejret."""
    P, M = farve('#f6a3b4', .5, blod=.15), farve('#e67d95', .5)
    return gruppe(ler([kugle((.5, .42, .55), None, (0, 0, .6)), kugle((.52, .46, .48), None, (0, 0, 1.4)), ror([(-.4, 0, .85), (-.68, -.1, 1.15), (-.72, -.15, 1.5)], .13, None),
                       ror([(.4, 0, .85), (.68, -.1, 1.15), (.72, -.15, 1.5)], .13, None)], P),
                  [plade([(-.16, 0), (.16, 0), (.05, .3)], .09, P, (s * .33, -.05, 1.76), (80, 0, s * -10), .03, 1) for s in (-1, 1)], cyl(.18, .16, M, (0, -.5, 1.33), kant=.05, drej=(90, 0, 0)),
                  [kugle((.035, .02, .055), farve('#a34760'), (x, -.585, 1.33)) for x in (-.065, .065)], oje((-.2, -.42, 1.52), .07), oje((.2, -.42, 1.52), .07), smil((0, -.47, 1.12), .11, .018, '#a34760'),
                  [kugle((.08, .03, .05), farve('#ee7f98'), (s * .34, -.35, 1.3)) for s in (-1, 1)], **k)


def froe(**k):
    G, L = farve('#5cc24a', .4, blod=.1, lak=.3), farve('#d6f0a0', .5)
    return gruppe(ler([kugle((.48, .4, .5), None, (0, 0, .55)), kugle((.58, .46, .4), None, (0, 0, 1.25)), kugle(.21, None, (-.3, -.05, 1.62)), kugle(.21, None, (.3, -.05, 1.62)),
                       ror([(-.36, 0, .8), (-.68, -.1, 1.05), (-.74, -.15, 1.45)], .11, None), ror([(.36, 0, .8), (.68, -.1, 1.05), (.74, -.15, 1.45)], .11, None)], G),
                  kugle((.34, .2, .36), L, (0, -.25, .55)), stort_oje((-.3, -.14, 1.66), .165), stort_oje((.3, -.14, 1.66), .165), smil((0, -.44, 1.2), .3, .024, '#1f5f22', .4),
                  [kugle((.09, .03, .055), farve('#f29a8a'), (s * .42, -.33, 1.24), (0, 0, s * 35)) for s in (-1, 1)], [kugle(.13, G, (s * .74, -.16, 1.5)) for s in (-1, 1)], **k)


def bil(f, l=1.7, b=.82, kasse_=True, **k):
    """En blød legetøjsbil med næsen mod -x."""
    F, R, V = farve(f, .25, lak=.8), farve('#2b2d35', .7), farve('#bfe6fa', .08, lak=1)
    d = [kasse(l, b, .34, F, (0, 0, .38), .13)]
    if kasse_:
        d += [kasse(l * .52, b * .84, .34, V, (l * .06, 0, .66), .1), kasse(l * .5, b * .8, .12, F, (l * .06, 0, .83), .05),
              [kasse(.07, b * .87, .3, F, (l * .06 + x, 0, .66), .02) for x in (-l * .02,)]]
    for x in (-l * .3, l * .3):
        for y in (-b / 2 + .02, b / 2 - .02):
            d += [cyl(.21, .17, R, (x, y, .21), kant=.05, drej=(90, 0, 0)), cyl(.1, .19, farve('#e9edf2', .3, .3), (x, y, .21), kant=.02, drej=(90, 0, 0))]
    d += [kugle((.05, .09, .08), farve('#fff3b8', .2, lys=.6), (-l / 2, y, .42)) for y in (-b * .3, b * .3)]
    d += [kugle((.04, .08, .06), farve('#c4202b', .2, lys=.2), (l / 2, y, .44)) for y in (-b * .3, b * .3)]
    return gruppe(d, **k)
