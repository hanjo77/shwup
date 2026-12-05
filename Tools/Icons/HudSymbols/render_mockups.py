"""Renders HUD mockups (desktop/Quest check + phone landscape/portrait proposal)."""
import sys, math
from PIL import Image, ImageDraw, ImageFont, ImageFilter

REPO = sys.argv[1]
OUT = sys.argv[2]
ICONS = REPO + '/Assets/HoverRacer/Resources/ItemIcons/'
FONT = REPO + '/Assets/HoverRacer/Resources/Fonts/Anton-Regular.ttf'
CYAN = (26, 242, 255)
PAD = (13, 13, 31, 140)
PURPLE = (184, 168, 255)


def font(size):
    # Unity font size ~ em size; Anton renders at the same em in PIL
    return ImageFont.truetype(FONT, int(size))


def icon(name, size, color=(255, 255, 255)):
    import os
    path = ICONS + name + '.png'
    if not os.path.exists(path): path = os.path.dirname(os.path.abspath(__file__)) + '/' + name + '.png'
    im = Image.open(path).convert('RGBA').resize((int(size), int(size)), Image.LANCZOS)
    r, g, b, a = im.split()
    tint = Image.new('RGBA', im.size, color + (255,))
    tint.putalpha(a)
    return tint


def background(w, h):
    """Dark night scene with a neon track in perspective."""
    im = Image.new('RGBA', (w, h), (14, 14, 34, 255))
    d = ImageDraw.Draw(im)
    hy = int(h * 0.42)
    for y in range(hy):
        t = y / hy
        d.line([(0, y), (w, y)], fill=(int(18 + 30 * t), int(10 + 8 * t), int(40 + 40 * t), 255))
    cx = w / 2
    glow = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    g = ImageDraw.Draw(glow)
    # Track edges
    for side, col in ((-1, (255, 40, 200)), (1, (40, 240, 255))):
        g.line([(cx + side * w * 0.04, hy), (cx + side * w * 0.75, h)], fill=col + (255,), width=10)
    # Grid
    for i in range(1, 14):
        y = hy + (h - hy) * (i / 14) ** 2
        g.line([(0, y), (w, y)], fill=(90, 60, 200, 90), width=2)
    for i in range(-12, 13):
        g.line([(cx + i * w * 0.01, hy), (cx + i * w * 0.2, h)], fill=(90, 60, 200, 70), width=2)
    blurred = glow.filter(ImageFilter.GaussianBlur(8))
    im.alpha_composite(blurred)
    im.alpha_composite(glow)
    # Torii gate silhouette in the distance
    gw = w * 0.09
    gy = hy - h * 0.12
    gate = ImageDraw.Draw(im)
    gate.rectangle([cx - gw, gy, cx + gw, gy + 10], fill=(255, 60, 120, 255))
    gate.rectangle([cx - gw * 0.7, gy + 10, cx - gw * 0.6, hy], fill=(255, 60, 120, 255))
    gate.rectangle([cx + gw * 0.6, gy + 10, cx + gw * 0.7, hy], fill=(255, 60, 120, 255))
    return im


class Canvas:
    def __init__(self, im, scale=1.0):
        self.im = im
        self.s = scale
        self.d = ImageDraw.Draw(im, 'RGBA')

    def text(self, x, y, s, size, align='l', color=(255, 255, 255)):
        """x,y: anchor point in canvas pixels; align l/r/m, y = vertical middle."""
        f = font(size * self.s)
        anchor = {'l': 'lm', 'r': 'rm', 'm': 'mm'}[align]
        self.d.text((x + 3 * self.s, y + 3 * self.s), s, font=f, fill=(0, 0, 0, 150), anchor=anchor)
        self.d.text((x, y), s, font=f, fill=color, anchor=anchor)

    def icon(self, name, x, y, size, color=(255, 255, 255)):
        ic = icon(name, size * self.s, color)
        self.im.alpha_composite(ic, (int(x - ic.width / 2), int(y - ic.height / 2)))

    def layer(self):
        """Translucent shapes need their own layer: drawing RGBA directly would replace the pixels, not blend."""
        lay = Image.new('RGBA', self.im.size, (0, 0, 0, 0))
        return lay, ImageDraw.Draw(lay)

    def pad(self, x0, y0, x1, y1, label=None, size=38, outline=CYAN):
        lay, d = self.layer()
        d.rounded_rectangle([x0, y0, x1, y1], radius=int(18 * self.s), fill=PAD,
                                 outline=outline + (160,), width=max(2, int(3 * self.s)))
        self.im.alpha_composite(lay)
        if label:
            self.text((x0 + x1) / 2, (y0 + y1) / 2, label, size, 'm')

    def bar(self, x_from, x_to, cy, h, fraction, blocks=10, gap=6):
        """Segmented bar from x_from towards x_to (either direction). Block i is coloured red (first) to green (last)."""
        import colorsys
        lay, d = self.layer()
        n = blocks
        length = abs(x_to - x_from)
        sign = 1 if x_to > x_from else -1
        bw = (length - gap * (n - 1)) / n
        for i in range(n):
            a = x_from + sign * i * (bw + gap)
            b = a + sign * bw
            r, g, bb = colorsys.hsv_to_rgb(i / (n - 1) * 0.33, 0.9, 1.0)
            fill = min(1.0, max(0.0, fraction * n - i))
            col = (int(r * 255), int(g * 255), int(bb * 255), int(60 + 90 * fill)) if fill > 0 else (255, 255, 255, 28)
            d.rectangle([min(a, b), cy - h / 2, max(a, b), cy + h / 2], fill=col)
        self.im.alpha_composite(lay)

    def stick(self, cx, cy, r):
        lay, d = self.layer()
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=CYAN + (40,), outline=CYAN + (120,), width=int(4 * self.s))
        k = r * 0.45
        d.ellipse([cx - k, cy - k, cx + k, cy + k], fill=CYAN + (110,))
        self.im.alpha_composite(lay)


def desktop(path):
    W, H = 1920, 1080
    im = background(W, H)
    c = Canvas(im)
    # Proposal: flag before the lap, podium before the position
    c.icon('Lap', 85, 83, 80)
    c.text(140, 83, 'Lap: 1/3', 64)
    c.text(W - 52 - 85, 83, 'Pos: 1/4', 64, 'r')
    c.icon('Position', W - 52 - 35, 80, 80)
    c.icon('Slot', W / 2, 140, 180, (255, 120, 40))
    c.icon('Turbo', W / 2, 140, 180 * 0.72, (255, 120, 40))
    c.text(W / 2, 262, 'E: use   Q: +20 energy', 28, 'm')
    c.icon('Ring', W / 2 + 150, 140, 84, (60, 255, 140))
    c.icon('Shield', W / 2 + 150, 140, 84 * 0.62, (60, 255, 140))
    # Bars start at the icon and run behind the value
    c.bar(171, 581, H - 187, 64, 27 / 270)
    c.bar(171, 581, H - 70, 64, 0.75)
    c.icon('Speed', 88, H - 187, 130)
    c.text(191, H - 187, '27 km/h', 72)
    c.icon('Power', 88, H - 72, 110)
    c.text(191, H - 68, '75%', 72)
    c.text(W - 172, H - 187, '1:01:998', 72, 'r')
    c.icon('Time', W - 95, H - 187, 100)
    c.text(W - 172, H - 68, '3:02:233', 72, 'r')
    c.icon('Time', W - 95, H - 65, 100)
    c.icon('Crown', W - 95, H - 120, 52)
    im.convert('RGB').save(path)


def phone(path, portrait):
    # Canvas units: short side 1080 (FlatScreenCanvas), 19.5:9 phone
    W, H = (1080, 2340) if portrait else (2340, 1080)
    im = background(W, H)
    c = Canvas(im)
    m = 40  # safe-area margin

    # Top row: lap + position left, pause right
    c.icon('Lap', m + 40, 70, 66)
    c.text(m + 85, 70, 'Lap: 1/3', 60)
    c.icon('Position', m + 40, 145, 66)
    c.text(m + 85, 145, 'Pos: 1/4', 60)
    c.pad(W / 2 - 65, 30, W / 2 + 65, 160, 'II', 54)

    # Lap times: top right corner
    tx = W - m - 40
    ty = 70
    c.text(tx - 70, ty, '1:01:998', 56, 'r')
    c.icon('Time', tx, ty, 78)
    c.text(tx - 70, ty + 100, '3:02:233', 56, 'r')
    c.icon('Time', tx, ty + 102, 78)
    c.icon('Crown', tx, ty + 60, 40)

    # Controls (same places as FlatControls today)
    if portrait:
        edge, w, gap, pedal = 30, 220, 20, 280
        sx, sy, r = 40 + 140, H - (60 + 140), 140
    else:
        edge, w, gap, pedal = 40, 240, 30, 260
        sx, sy, r = 70 + 140, H - (70 + 140), 140
    c.stick(sx, sy, r)
    gx1 = W - edge
    gx0 = gx1 - w
    bx1 = gx0 - gap
    bx0 = bx1 - w
    c.pad(gx0, H - 40 - pedal, gx1, H - 40)
    c.icon('Gas', (gx0 + gx1) / 2, H - 40 - pedal / 2, 130)
    c.pad(bx0, H - 40 - pedal, bx1, H - 40)
    c.icon('Brake', (bx0 + bx1) / 2, H - 40 - pedal / 2, 130)

    # Extras row: the hexagon IS the "use extra" button, the battery converts it
    ey = H - 40 - pedal - 30 - 70
    hex_size = 190
    c.icon('Slot', (gx0 + gx1) / 2, ey - 10, hex_size, (255, 120, 40))
    c.icon('Turbo', (gx0 + gx1) / 2, ey - 10, hex_size * 0.72, (255, 120, 40))
    c.pad(bx0, ey - 70, bx1, ey + 70, outline=PURPLE)
    c.icon('Energy', bx0 + 75, ey, 96, PURPLE)
    c.text(bx0 + 150, ey, '+20', 44, 'm', PURPLE)
    # Running effect timer next to the hexagon
    c.icon('Ring', bx0 - 70, ey, 84, (60, 255, 140))
    c.icon('Shield', bx0 - 70, ey, 84 * 0.62, (60, 255, 140))

    gap = 18
    if portrait:
        # "(speed) 27 km/h ...... 75% (energy)": icons at the edges, bars from the icons towards the middle
        y = ey - 200
        bs = m + 50 + 52 + gap
        length = W / 2 - bs - 15
        c.bar(bs, bs + length, y, 56, 27 / 270)
        c.bar(W - bs, W - bs - length, y, 56, 0.75)
        c.icon('Speed', m + 50, y, 105)
        c.icon('Power', W - m - 50, y, 88)
        c.text(bs + 15, y, '27 km/h', 60)
        c.text(W - bs - 15, y, '75%', 60, 'r')
    else:
        # "27 km/h (speed)(energy) 75%" at the bottom centre, bars from the icons outwards
        y = H - 150
        cx = W / 2
        c.bar(cx - 65 - 52 - gap, cx - 65 - 52 - gap - 400, y, 56, 27 / 270)
        c.bar(cx + 60 + 44 + gap, cx + 60 + 44 + gap + 400, y, 56, 0.75)
        c.icon('Speed', cx - 65, y, 105)
        c.icon('Power', cx + 60, y, 88)
        c.text(cx - 65 - 52 - gap - 20, y, '27 km/h', 60, 'r')
        c.text(cx + 60 + 44 + gap + 20, y, '75%', 60)
    im.convert('RGB').save(path)


if __name__ == '__main__':
    desktop(OUT + '/hud_desktop_check.png')
    phone(OUT + '/hud_mobile_landscape.png', False)
    phone(OUT + '/hud_mobile_portrait.png', True)
