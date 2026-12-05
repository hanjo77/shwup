"""Draws HUD symbol proposals (Gas, Brake, Lap, Position) in the style of Hanjo's white solid icons, 260 px."""
import sys, math
from PIL import Image, ImageDraw

OUT = sys.argv[1]
S = 4          # supersampling
N = 260 * S
W = (255, 255, 255, 255)


def canvas():
    im = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def save(im, name):
    im.resize((260, 260), Image.LANCZOS).save(f'{OUT}/{name}.png')


def p(x, y):
    return (x * S, y * S)


def gas():
    """Forward arrow with speed lines."""
    im, d = canvas()
    d.polygon([p(105, 45), p(240, 130), p(105, 215)], fill=W)
    for y, x0, x1 in ((80, 40, 88), (130, 15, 88), (180, 40, 88)):
        d.rounded_rectangle([*p(x0, y - 10), *p(x1, y + 10)], radius=10 * S, fill=W)
    save(im, 'Gas')


def brake():
    """Brake warning lamp: circle with '!' and arcs at the sides."""
    im, d = canvas()
    c, r, w = 130, 78, 20
    d.ellipse([*p(c - r, c - r), *p(c + r, c + r)], outline=W, width=w * S)
    d.rounded_rectangle([*p(c - 11, 82), *p(c + 11, 148)], radius=10 * S, fill=W)
    d.ellipse([*p(c - 13, 160), *p(c + 13, 186)], fill=W)
    R = 112
    for a0, a1 in ((135, 225), (-45, 45)):
        d.arc([*p(c - R, c - R), *p(c + R, c + R)], a0, a1, fill=W, width=w * S)
    save(im, 'Brake')


def lap():
    """Chequered flag."""
    im, d = canvas()
    d.rounded_rectangle([*p(40, 25), *p(58, 240)], radius=9 * S, fill=W)
    x0, y0, cw, ch = 58, 35, 40, 34
    flag = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    fd = ImageDraw.Draw(flag)
    for row in range(4):
        for col in range(4):
            if (row + col) % 2 == 0:
                fd.rectangle([*p(x0 + col * cw, y0 + row * ch), *p(x0 + (col + 1) * cw, y0 + (row + 1) * ch)], fill=W)
    fd.rectangle([*p(x0, y0), *p(x0 + 4 * cw, y0 + 4 * ch)], outline=W, width=8 * S)
    # Wave the flag a little
    waved = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    for x in range(0, N, 2):
        dy = int(10 * S * math.sin((x / S - x0) / 160 * 2 * math.pi))
        strip = flag.crop((x, 0, x + 2, N))
        waved.paste(strip, (x, dy), strip)
    im.alpha_composite(waved)
    save(im, 'Lap')


def position():
    """Podium with the winner's step in the middle."""
    im, d = canvas()
    d.rounded_rectangle([*p(95, 95), *p(165, 235)], radius=8 * S, fill=W)
    d.rounded_rectangle([*p(20, 145), *p(88, 235)], radius=8 * S, fill=W)
    d.rounded_rectangle([*p(172, 170), *p(240, 235)], radius=8 * S, fill=W)
    # Star above the top step
    cx, cy, ro, ri = 130, 50, 36, 15
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        r = ro if i % 2 == 0 else ri
        pts.append(p(cx + r * math.cos(a), cy + r * math.sin(a)))
    d.polygon(pts, fill=W)
    save(im, 'Position')


gas(); brake(); lap(); position()
