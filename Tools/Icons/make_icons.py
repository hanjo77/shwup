# Builds app icon images from the cut-out rider+bike (RGBA) image.
import sys, os, numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageChops
cut = Image.open(sys.argv[1]).convert('RGBA'); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
cut = cut.crop(cut.getbbox())
# clean alpha: drop faint halo
a = np.asarray(cut.split()[3]).astype(np.float32)
a = np.clip((a - 20) / (235 - 20), 0, 1) * 255
cut.putalpha(Image.fromarray(a.astype(np.uint8)))

def background(S):
    y, x = np.mgrid[0:S, 0:S].astype(np.float32) / S
    top = np.array([10, 8, 30]); bot = np.array([30, 6, 48])
    img = top[None, None] * (1 - y[..., None]) + bot[None, None] * y[..., None]
    # magenta glow behind subject
    d = np.sqrt((x - 0.5) ** 2 + (y - 0.52) ** 2)
    img += np.array([150, 30, 170])[None, None] * np.exp(-(d / 0.30) ** 2)[..., None] * 0.55
    bg = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).convert('RGBA')
    # perspective neon grid floor
    grid = Image.new('RGBA', (S, S), (0, 0, 0, 0)); g = ImageDraw.Draw(grid)
    hz = int(S * 0.50); cyan = (0, 230, 255, 255); w = max(1, S // 256)
    for i in range(-12, 13):
        g.line([(S / 2 + i * S * 0.02, hz), (S / 2 + i * S * 0.22, S)], fill=cyan, width=w)
    for k in range(1, 12):
        yy = hz + (S - hz) * (k / 11) ** 2.2
        g.line([(0, yy), (S, yy)], fill=cyan, width=w)
    # fade grid towards horizon
    fade = np.clip((y - 0.50) / 0.5, 0, 1) ** 0.8
    ga = np.asarray(grid.split()[3]).astype(np.float32) * fade * 0.8
    grid.putalpha(Image.fromarray(ga.astype(np.uint8)))
    glow = grid.filter(ImageFilter.GaussianBlur(S / 120))
    bg.alpha_composite(glow); bg.alpha_composite(glow); bg.alpha_composite(grid)
    # horizon line
    h = Image.new('RGBA', (S, S), (0, 0, 0, 0)); ImageDraw.Draw(h).line([(0, hz), (S, hz)], fill=(255, 60, 220, 255), width=max(2, S // 170))
    bg.alpha_composite(h.filter(ImageFilter.GaussianBlur(S / 60))); bg.alpha_composite(h.filter(ImageFilter.GaussianBlur(S / 300)))
    return bg

def subject_layer(S, fill):
    # subject scaled to 'fill' of the canvas (by its larger side), centered, with neon rim glow
    sc = fill * S / max(cut.size)
    sub = cut.resize((round(cut.width * sc), round(cut.height * sc)), Image.LANCZOS)
    lay = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    lay.alpha_composite(sub, ((S - sub.width) // 2, (S - sub.height) // 2))
    al = lay.split()[3]
    rim = Image.new('RGBA', (S, S), (255, 70, 230, 0))
    rim.putalpha(al.filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(S / 90)).point(lambda v: min(255, int(v * 1.6))))
    res = Image.new('RGBA', (S, S), (0, 0, 0, 0)); res.alpha_composite(rim); res.alpha_composite(lay)
    return res

def full_icon(S, fill=0.90):
    bg = background(S); bg.alpha_composite(subject_layer(S, fill)); return bg.convert('RGB')

def save(img, name): img.save(os.path.join(out, name)); print(name, img.size, img.mode)

master = full_icon(1024)
save(master, 'AppIcon_1024.png')                          # iOS App Store + all iOS sizes, Android legacy
save(full_icon(512, 0.84), 'Quest_StoreIcon_512.png')     # Meta store icon (opaque, square)
# round legacy icon for Android
m = Image.new('L', (1024, 1024), 0); ImageDraw.Draw(m).ellipse((0, 0, 1023, 1023), fill=255)
r = full_icon(1024, 0.80).convert('RGBA'); r.putalpha(m); save(r, 'AppIcon_Round_1024.png')
# Android adaptive: 108dp canvas, 66dp safe circle -> subject within ~0.60 of canvas
save(background(1024).convert('RGB'), 'AppIcon_Adaptive_Background_1024.png')
save(subject_layer(1024, 0.62), 'AppIcon_Adaptive_Foreground_1024.png')
# Meta spatialized icon (180px fg/bg)
save(background(180).convert('RGB'), 'Quest_SpatialIcon_Background_180.png')
save(subject_layer(180, 0.80), 'Quest_SpatialIcon_Foreground_180.png')
# preview sheet
sheet = Image.new('RGB', (1024 + 512 + 30, 1024), (40, 40, 40)); sheet.paste(master, (0, 0))
sheet.paste(r.resize((256, 256), Image.LANCZOS), (1044, 20), r.resize((256, 256), Image.LANCZOS))
ad = background(1024); ad.alpha_composite(subject_layer(1024, 0.62)); adm = Image.new('L', (1024, 1024), 0)
ImageDraw.Draw(adm).rounded_rectangle((170, 170, 853, 853), 200, fill=255)  # roughly launcher-masked view
sheet.paste(ad.crop((170, 170, 854, 854)).resize((256, 256)), (1044, 300), adm.crop((170, 170, 854, 854)).resize((256, 256)))
for i, s in enumerate([180, 120, 60]):
    sheet.paste(master.resize((s, s), Image.LANCZOS), (1044 + [0, 200, 340][i], 600))
sheet.save(os.path.join(out, '_preview.png'))
