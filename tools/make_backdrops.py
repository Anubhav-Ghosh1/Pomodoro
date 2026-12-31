"""Paints the five garden scenes used behind the app. Usage: python tools/make_backdrops.py OUTPUT_DIR"""
import math, os, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H, S = 1080, 2400, 2  # final size, and how much larger to draw for smooth edges
w, h = W * S, H * S


def rgb(x): return tuple(int(x[i:i + 2], 16) for i in (0, 2, 4))
def mix(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def gradient(stops):
    ys = np.linspace(0, 1, h)
    cols = np.stack([np.interp(ys, [s[0] for s in stops], [rgb(s[1])[c] for s in stops]) for c in range(3)], 1)
    return Image.fromarray(np.repeat(cols[:, None, :], w, 1).astype('uint8'), 'RGB')


class Scene:
    def __init__(self, t, seed):
        self.t, self.r = t, random.Random(seed)
        self.im = gradient([(0, t['sky'][0]), (.3, t['sky'][1]), (.52, t['sky'][2]), (1, t['sky'][2])])
        self.d = ImageDraw.Draw(self.im)

    def soft(self, draw, blur, alpha=1.0):
        """Draws on a small separate layer and blurs it in."""
        k = 8
        m = Image.new('L', (w // k, h // k), 0)
        draw(ImageDraw.Draw(m), 1 / k)
        m = m.filter(ImageFilter.GaussianBlur(blur * S / k)).resize((w, h), Image.BICUBIC)
        return m.point(lambda v: int(v * alpha))

    def glow(self, x, y, r, colour, alpha):
        m = self.soft(lambda d, k: d.ellipse([(x * w - r * S) * k, (y * h - r * S) * k, (x * w + r * S) * k, (y * h + r * S) * k], fill=255), r * .55, alpha)
        self.im.paste(Image.new('RGB', (w, h), rgb(colour)), (0, 0), m)
        self.d = ImageDraw.Draw(self.im)

    def circle(self, x, y, r, c): self.d.ellipse([x - r, y - r, x + r, y + r], fill=c)

    def orb(self):
        x, y, r, moon = .8, .165, 74, self.t.get('moon')
        self.glow(x, y, 330, self.t['orb'], .34)
        self.glow(x, y, 150, self.t['orb'], .5)
        px, py, pr = x * w, y * h, r * S
        self.circle(px, py, pr, rgb(self.t['orb']))
        if moon:
            for dx, dy, q in ((-.35, -.2, .2), (.25, .3, .26), (.3, -.4, .13), (-.2, .45, .12)):
                self.circle(px + dx * pr, py + dy * pr, q * pr, mix(rgb(self.t['orb']), (120, 120, 190), .28))

    def stars(self, n):
        for _ in range(n):
            x, y, r = self.r.random() * w, self.r.random() ** 1.3 * .42 * h, self.r.choice((1.3, 1.8, 2.6)) * S
            c = mix(rgb(self.t['sky'][1]), (255, 250, 225), self.r.uniform(.45, 1))
            self.circle(x, y, r, c)

    def ridge(self, base, amp, freq, phase):
        def y(x):
            u = x / w
            return h * (base + amp * math.sin(u * freq + phase) + amp * .4 * math.sin(u * freq * 2.3 + phase * 1.7))
        return y

    def hill(self, y, top, bottom, depth=.22, rim=None):
        """A hill lit along its crest, fading to a deeper colour below."""
        xs = np.arange(w)
        crest = np.array([y(x) for x in xs])
        yy = np.arange(h)[:, None]
        t = np.clip((yy - crest[None, :]) / (h * depth), 0, 1)
        a, b = np.array(rgb(top)), np.array(rgb(bottom))
        px = np.array(self.im)
        inside = yy >= crest[None, :]
        col = (a + (b - a) * t[..., None]).astype('uint8')
        px[inside] = col[inside]
        self.im = Image.fromarray(px)
        self.d = ImageDraw.Draw(self.im)
        if rim:
            pts = [(x, y(x) + 3 * S) for x in range(0, w + 1, 12)]
            self.d.line(pts, fill=rgb(rim), width=6 * S, joint='curve')

    def shadow(self, x, y, rx, ground): self.d.ellipse([x - rx, y - rx * .22, x + rx, y + rx * .22], fill=ground)

    def round_tree(self, x, y, s, c, trunk='7A4E36'):
        c, s = rgb(c), s * S
        self.d.rounded_rectangle([x - s * .07, y - s * .5, x + s * .07, y + s * .02], s * .05, fill=rgb(trunk))
        for dx, dy, r in ((-.26, -.62, .27), (.27, -.6, .26), (0, -.86, .32), (0, -.58, .3)):
            self.circle(x + dx * s, y + dy * s, r * s, mix(c, (10, 40, 40), .16))
        for dx, dy, r in ((-.27, -.68, .21), (.22, -.67, .2), (-.03, -.93, .25), (-.04, -.66, .24)):
            self.circle(x + dx * s, y + dy * s, r * s, c)
        self.circle(x - .1 * s, y - 1.0 * s, .11 * s, mix(c, (255, 255, 230), .28))

    def pine(self, x, y, s, c, snow=False):
        c, s = rgb(c), s * S
        self.d.rectangle([x - s * .05, y - s * .16, x + s * .05, y + s * .02], fill=rgb('6B4634'))
        for i in range(3):
            top, wide, base = y - s * (.72 + i * .24), s * (.34 - i * .075), y - s * (.12 + i * .26)
            self.d.polygon([(x, top), (x + wide, base), (x - wide, base)], fill=mix(c, (8, 34, 44), .2))
            self.d.polygon([(x, top), (x + wide * .15, base), (x - wide, base)], fill=c)
            if snow:
                self.d.polygon([(x, top), (x + wide * .42, top + (base - top) * .42), (x + wide * .12, top + (base - top) * .36), (x - wide * .1, top + (base - top) * .5), (x - wide * .42, top + (base - top) * .42)], fill=(244, 250, 255))

    def cactus(self, x, y, s, c):
        c, s = rgb(c), s * S
        dark = mix(c, (20, 50, 50), .22)
        for side, a, b in ((-1, .38, .72), (1, .5, .86)):
            ex = x + side * s * .27
            self.d.rounded_rectangle([min(x, ex) - s * .06, y - s * a - s * .06, max(x, ex) + s * .06, y - s * a + s * .06], s * .06, fill=dark)
            self.d.rounded_rectangle([ex - s * .065, y - s * b, ex + s * .065, y - s * a + s * .05], s * .06, fill=dark)
        self.d.rounded_rectangle([x - s * .12, y - s, x + s * .12, y + s * .02], s * .12, fill=dark)
        self.d.rounded_rectangle([x - s * .1, y - s * .97, x + s * .02, y], s * .06, fill=c)
        self.circle(x, y - s * 1.0, s * .07, rgb('FF8FB1'))

    def cottage(self, x, y, s, wall, roof, snow=False):
        s *= S
        d = self.d
        self.glow_at(x, y - s * .25, s * .8, 'FFD27A', .35)
        d = self.d
        d.rectangle([x + s * .2, y - s * 1.0, x + s * .33, y - s * .6], fill=mix(rgb(wall), (90, 60, 60), .4))
        d.rounded_rectangle([x - s * .42, y - s * .5, x + s * .42, y], s * .03, fill=rgb(wall))
        d.rectangle([x + s * .12, y - s * .5, x + s * .42, y], fill=mix(rgb(wall), (120, 90, 90), .13))
        d.polygon([(x - s * .56, y - s * .46), (x - s * .3, y - s * .9), (x + s * .3, y - s * .9), (x + s * .56, y - s * .46)], fill=rgb(roof))
        d.polygon([(x - s * .56, y - s * .46), (x + s * .56, y - s * .46), (x + s * .53, y - s * .52), (x - s * .53, y - s * .52)], fill=mix(rgb(roof), (40, 20, 40), .22))
        if snow:
            d.polygon([(x - s * .46, y - s * .63), (x - s * .31, y - s * .94), (x + s * .31, y - s * .94), (x + s * .46, y - s * .63), (x + s * .25, y - s * .7), (x, y - s * .62), (x - s * .25, y - s * .71)], fill=(246, 251, 255))
        d.rounded_rectangle([x - s * .1, y - s * .33, x + s * .1, y], s * .1, fill=rgb('8A5136'))
        self.circle(x + s * .055, y - s * .15, s * .016, rgb('FFD98A'))
        for side in (-1, 1):
            cx = x + side * s * .26
            d.rounded_rectangle([cx - s * .085, y - s * .35, cx + s * .085, y - s * .17], s * .03, fill=rgb('FFF6E0'))
            d.rounded_rectangle([cx - s * .065, y - s * .33, cx + s * .065, y - s * .19], s * .015, fill=rgb('FFD36B'))
            d.line([(cx, y - s * .33), (cx, y - s * .19)], fill=rgb('FFF6E0'), width=int(s * .014))

    def glow_at(self, x, y, r, c, a): self.glow(x / w, y / h, r / S, c, a)

    def path(self, x0, y0, x1, y1, wide, c):
        left, right = [], []
        for i in range(41):
            t = i / 40
            y = y0 + (y1 - y0) * t
            x = x0 + (x1 - x0) * t + math.sin(t * 5.2) * 70 * S * t
            half = (5 + wide * t ** 1.4) * S
            left.append((x - half, y)); right.append((x + half, y))
        self.d.polygon(left + right[::-1], fill=rgb(c))

    def fence(self, x0, x1, y, c):
        c = rgb(c)
        for dy in (-34, -18): self.d.line([(x0, y(x0) + dy * S), (x1, y(x1) + dy * S)], fill=mix(c, (60, 50, 60), .15), width=6 * S)
        for i in range(7):
            x = x0 + (x1 - x0) * i / 6
            self.d.rounded_rectangle([x - 5 * S, y(x) - 48 * S, x + 5 * S, y(x) + 3 * S], 4 * S, fill=c)

    def tufts(self, y, n, c, lo=.01, hi=.1):
        for _ in range(n):
            x = self.r.random() * w
            yy = y(x) + self.r.uniform(lo, hi) * h
            s = self.r.uniform(7, 13) * S
            for a in (-.45, 0, .45): self.d.line([(x, yy), (x + math.sin(a) * s, yy - math.cos(a) * s)], fill=rgb(c), width=3 * S)

    def flowers(self, y, n, colours, lo, hi, size=(5, 9)):
        for _ in range(n):
            x = self.r.random() * w
            yy = y(x) + self.r.uniform(lo, hi) * h
            s, c = self.r.uniform(*size) * S, rgb(self.r.choice(colours))
            self.d.line([(x, yy), (x, yy + s * 2.6)], fill=rgb(self.t['stem']), width=int(2.4 * S))
            for i in range(5):
                a = i * math.tau / 5
                self.circle(x + math.cos(a) * s * .72, yy + math.sin(a) * s * .72, s * .56, c)
            self.circle(x, yy, s * .45, rgb('FFD45E'))

    def mushroom(self, x, y, s, cap='E8584F'):
        s *= S
        self.d.rounded_rectangle([x - s * .16, y - s * .5, x + s * .16, y], s * .12, fill=rgb('FFF1DC'))
        self.d.pieslice([x - s * .5, y - s * 1.0, x + s * .5, y - s * .1], 180, 360, fill=rgb(cap))
        self.d.ellipse([x - s * .5, y - s * .62, x + s * .5, y - s * .46], fill=mix(rgb(cap), (60, 10, 30), .2))
        for dx, dy, r in ((-.24, -.72, .08), (.08, -.86, .09), (.28, -.68, .06)): self.circle(x + dx * s, y + dy * s, r * s, rgb('FFF6EA'))

    def bush(self, x, y, s, c):
        s *= S
        for dx, dy, r in ((-.6, 0, .42), (.6, .02, .4), (0, -.18, .58)): self.circle(x + dx * s, y + dy * s, r * s, rgb(c))
        for dx, dy, r in ((-.62, -.08, .3), (.52, -.07, .28), (-.08, -.3, .42)): self.circle(x + dx * s, y + dy * s, r * s, mix(rgb(c), (255, 255, 210), .1))

    def finish(self, name, out):
        im = self.im.resize((W, H), Image.LANCZOS)
        im.save(os.path.join(out, name + '.png'), optimize=True)
        return im


THEMES = {
    'meadow': dict(sky=('2B7F9E', '4FA9B4', 'BFE3C0'), orb='FFE9A3', far=('7DBFA6', '5FA98F'), mid=('5FAE6B', '3F8E5C'), near=('4C9E55', '1F6A48'), front=('2F7F49', '0F4433'),
                   rim='9AD27C', stem='2E7B45', trees=('5DB85A', '7CC75B', '48A35F'), path='E3CF9A', flowers=('FFFFFF', 'FFB9D0', 'FFE27A'), wall='FFF0D6', roof='D9674E'),
    'autumn': dict(sky=('6B5A8C', 'C27B7C', 'FFCF97'), orb='FFE3A8', far=('B9848A', '9C6C78'), mid=('C98A4B', 'A5663F'), near=('B8733A', '7A4130'), front=('8E4F2F', '4A2626'),
                   rim='F0B765', stem='7A5A2E', trees=('E8743B', 'F2A03D', 'D5503A'), path='EBCB95', flowers=('FFE2A0', 'FF9B6A', 'FFFFFF'), wall='FFE9CC', roof='7D4A5B'),
    'dunes': dict(sky=('3C6E91', 'D98E73', 'FFD9A0'), orb='FFF0BF', far=('D79B7C', 'C08570'), mid=('E0AE73', 'C48A58'), near=('CD9259', '94603F'), front=('A66C43', '5B3A30'),
                  rim='F7D79A', stem='6F8A4A', trees=('5E9F63', '6FB06B', '4F8F60'), path='F3D9A5', flowers=('FF8FB1', 'FFF3D0', 'FFB45E'), wall='FFE6C2', roof='B5614A'),
    'snow': dict(sky=('35577F', '6E9CC0', 'D7E8F2'), orb='FFF7DC', far=('9DBAD2', '86A6C2'), mid=('C3D8E6', '8FB0C9'), near=('A9C6DA', '587E9F'), front=('7FA3BF', '2F506F'),
                 rim='F6FBFF', stem='6B93AD', trees=('3F8578', '4C9484', '35766F'), path='EAF3F9', flowers=('FFFFFF', 'DDF0FF', 'FFD5E2'), wall='E9D3BC', roof='A5505A'),
    'moonlit': dict(sky=('1B1F4B', '3B3A7C', '8A78BC'), orb='FFF4D2', moon=True, far=('5F5A9E', '504C8C'), mid=('4B4C8E', '3B3D78'), near=('41477F', '252A5C'), front=('2E3468', '14183E'),
                    rim='8E8AD0', stem='4C5C95', trees=('5B5FAE', '7466B8', '4A5A9F'), path='8F88C4', flowers=('C9BBFF', 'FFC9E6', 'BFE9FF'), wall='D9CCE8', roof='6A4C93'),
}


def paint(name, out):
    t = THEMES[name]
    s = Scene(t, 11)
    if name == 'moonlit': s.stars(170)
    if name == 'snow': s.stars(30)
    s.orb()
    s.hill(s.ridge(.435, .028, 7.5, .4), *t['far'], .1)
    far2 = s.ridge(.475, .02, 6, 2.4)
    s.hill(far2, mix_hex(t['far'][1], t['mid'][0], .45), mix_hex(t['far'][1], t['mid'][1], .5), .1)

    def plant(x, y, size):
        c = s.r.choice(t['trees'])
        if name == 'snow': s.pine(x, y, size * 1.15, c, True)
        elif name == 'dunes': s.cactus(x, y, size * .8, c) if s.r.random() < .75 else s.bush(x, y, size * .28, c)
        elif s.r.random() < .38 and name != 'autumn': s.pine(x, y, size * 1.15, mix_hex(c, '1F6A60' if name == 'meadow' else '3A3F86', .45))
        else: s.round_tree(x, y, size, c)

    for i in range(11 if name != 'dunes' else 5):
        x = (i + s.r.uniform(.1, .9)) / (11 if name != 'dunes' else 5) * w
        plant(x, far2(x) + 6 * S, s.r.uniform(48, 68))
    mid = s.ridge(.535, .018, 5.2, .9)
    s.hill(mid, *t['mid'], .13, t['rim'])
    s.path(.79 * w, mid(.79 * w) + 34 * S, .52 * w, .635 * h, 26, t['path'])
    for u, size in ((.05, 150), (.17, 112), (.28, 84), (.57, 78), (.95, 140)): plant(u * w, mid(u * w) + s.r.uniform(8, 26) * S, size)
    s.cottage(.79 * w, mid(.79 * w) + 38 * S, 150, t['wall'], t['roof'], name == 'snow')
    s.fence(.36 * w, .6 * w, lambda x: mid(x) + 58 * S, mix_hex(t['wall'], t['mid'][1], .25))
    s.flowers(mid, 26, t['flowers'], .03, .08, (4, 6))
    near = s.ridge(.632, .012, 4.4, 3.6)
    s.hill(near, *t['near'], .2, t['rim'])
    s.tufts(near, 34, mix_hex(t['near'][0], t['rim'], .4))
    s.flowers(near, 20, t['flowers'], .008, .05, (6, 9))
    if name in ('meadow', 'autumn', 'moonlit'):
        for u, z in ((.07, 46), (.125, 32), (.91, 38)): s.mushroom(u * w, near(u * w) + 44 * S, z, 'E8584F' if name != 'moonlit' else '9A7BE0')
    front = s.ridge(.83, .012, 6, 1.1)
    s.hill(front, *t['front'], .12)
    for u, z in ((-.01, 120), (.14, 74), (.88, 84), (1.02, 130)): s.bush(u * w, front(u * w) + 12 * S, z, t['front'][0])
    s.flowers(front, 22, t['flowers'], -.01, .03, (8, 12))
    return s.finish(name, out)


def mix_hex(a, b, t): return '%02X%02X%02X' % mix(rgb(a), rgb(b), t)


def cloud(out):
    im = Image.new('RGBA', (560 * 2, 240 * 2), (255, 255, 255, 0))
    m = Image.new('L', im.size, 0)
    d = ImageDraw.Draw(m)
    for x, y, r in ((150, 150, 66), (250, 112, 90), (355, 128, 76), (440, 160, 52)): d.ellipse([(x - r) * 2, (y - r) * 2, (x + r) * 2, (y + r) * 2], fill=255)
    d.rounded_rectangle([90 * 2, 140 * 2, 485 * 2, 212 * 2], 72, fill=255)
    arr = np.array(im)
    fade = np.linspace(1, .62, im.size[1])[:, None]
    arr[..., 3] = (np.array(m) * fade).astype('uint8')
    Image.fromarray(arr).resize((560, 240), Image.LANCZOS).save(os.path.join(out, 'cloud.png'), optimize=True)


if __name__ == '__main__':
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    cloud(out)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(2) as pool: list(pool.map(paint, THEMES, [out] * len(THEMES)))
