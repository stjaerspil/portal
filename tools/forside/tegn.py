"""Tegner forsidens spilbilleder.

    python tools/forside/tegn.py                 alle billeder, færdig kvalitet
    python tools/forside/tegn.py orm pizza       kun nogle
    python tools/forside/tegn.py --kladde /tmp/x orm    hurtig prøve som png i en anden mappe
"""
import os
import sys
from concurrent.futures import ThreadPoolExecutor
import subprocess

HER = os.path.dirname(os.path.abspath(__file__))
UD = os.path.normpath(os.path.join(HER, '../../src/Stjaerspil.Portal.Web/wwwroot/img/forside'))


def en(navn, mappe, kladde):
    sys.path.insert(0, HER)
    import ler
    import motiver
    ler.nulstil()
    kam = getattr(motiver, navn)()
    fil = os.path.join(mappe, navn + '.png')
    ler.optag(fil, **kam, **(dict(px=400, proever=24) if kladde else dict(px=800, proever=112)))


if __name__ == '__main__':
    a = sys.argv[1:]
    if a and a[0] == '--en':
        en(a[1], a[2], a[3] == '1')
        sys.exit()
    kladde = bool(a) and a[0] == '--kladde'
    mappe = a[1] if kladde else os.path.join('/tmp', 'forside-billeder')
    navne = a[2:] if kladde else a
    if not navne:
        import bpy  # noqa: F401  (ler skal bruge den først)
        sys.path.insert(0, HER)
        import motiver
        navne = motiver.ALLE
    os.makedirs(mappe, exist_ok=True)

    def koer(n):
        r = subprocess.run([sys.executable, __file__, '--en', n, mappe, '1' if kladde else '0'], capture_output=True, text=True)
        fejl = r.returncode != 0 or not os.path.exists(os.path.join(mappe, n + '.png'))
        print(n, 'FEJL\n' + r.stderr[-1800:] if fejl else 'ok', flush=True)
        return not fejl
    with ThreadPoolExecutor(2) as p:
        ok = all(list(p.map(koer, navne)))
    if ok and not kladde:
        from pakke import pak
        pak(mappe, UD, navne)
    sys.exit(0 if ok else 1)
