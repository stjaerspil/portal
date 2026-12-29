"""Gør de færdige billeder klar til siden: motivet fylder feltet, skyggen toner ud før kanten, og der gemmes webp i to størrelser."""
import os

from PIL import Image, ImageChops, ImageDraw, ImageFilter

STOERRELSER = (640, 320)
FYLD = .94


def pak(fra, til, navne):
    os.makedirs(til, exist_ok=True)
    for n in navne:
        im = Image.open(os.path.join(fra, n + '.png')).convert('RGBA')
        a = im.getchannel('A')
        x0, y0, x1, y1 = a.point(lambda v: 255 if v > 235 else 0).filter(ImageFilter.MinFilter(3)).getbbox()
        if min(x0, y0) < 4 or max(x1 - im.width, y1 - im.height) > -4:
            print(f'{n}: motivet rører kanten, gør bredde større i motiver.py')
        s = round(max(x1 - x0, y1 - y0) / FYLD)
        ud = Image.new('RGBA', (s, s))
        ud.paste(im, (round(s / 2 - (x0 + x1) / 2), round(s / 2 - (y0 + y1) / 2)))
        rand = Image.new('L', (s, s))
        m = round(s * .055)
        ImageDraw.Draw(rand).rounded_rectangle((m, m, s - m, s - m), s * .12, fill=255)
        blod = rand.filter(ImageFilter.GaussianBlur(s * .02))
        a = ud.getchannel('A')
        # selve motivet røres ikke. Skyggen (det halvt gennemsigtige) mister sit svageste slør og toner ud mod kanten
        ud.putalpha(ImageChops.lighter(ImageChops.multiply(a.point(lambda v: max(0, v - 14)), blod), a.point(lambda v: v if v > 235 else 0)))
        for px in STOERRELSER:
            ud.resize((px, px), Image.LANCZOS).save(os.path.join(til, f'{n}-{px}.webp'), quality=86 if px > 400 else 84, method=6)


if __name__ == '__main__':
    import sys
    pak(*sys.argv[1:3], sys.argv[3:])
