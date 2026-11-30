# 27차: 라틴어 그림 글꼴 시안(art_src/raw/latin27_<a..d>.png, Codex) 을 낱자로 잘라 죄종 낱말로 조립해 미리 본다.
# python tools/preview_latin27.py → Temp/Shots/latin27_words.png (게임 크기 + 2배), 비교로 지금의 Dosis 캡처 줄도 붙임.
import sys, os
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
sys.path.insert(0, os.path.dirname(__file__))
from bake_hub_art import key_green

ROWS = ["ABCDEG", "ILMNPR", "STUVX"]
WORDS = [("IRA", (255, 90, 60)), ("SUPERBIA", (201, 162, 255)), ("INVIDIA", (150, 230, 126)), ("ACEDIA", (180, 204, 226)), ("AVARITIA", (255, 216, 96)), ("LUXURIA", (255, 126, 188))]

def glyphs(path):
    rgb = np.array(Image.open(path).convert("RGB"))
    col, af = key_green(rgb)
    a = (af * 255).astype(np.uint8)
    rgba = np.dstack((col, a))
    lab, n = ndimage.label(a > 40)
    boxes = [s for s in ndimage.find_objects(lab)]
    sizes = ndimage.sum(a > 40, lab, range(1, n + 1))
    keep = [(b, i + 1) for i, b in enumerate(boxes) if sizes[i] > 800]
    # 줄로 나누기 (세로 가운데로 묶음)
    keep.sort(key=lambda t: (t[0][0].start + t[0][0].stop) / 2)
    rows, cur = [], []
    for t in keep:
        cy = (t[0][0].start + t[0][0].stop) / 2
        if cur and cy - (cur[-1][0][0].start + cur[-1][0][0].stop) / 2 > 120: rows.append(cur); cur = []
        cur.append(t)
    rows.append(cur)
    g = {}
    for r, letters in zip(rows, ROWS):
        r.sort(key=lambda t: t[0][1].start)
        if len(r) != len(letters): print(path, "row", letters, "found", len(r))
        for (b, i), ch in zip(r, letters):
            crop = rgba[b].copy()
            crop[..., 3] = np.where(lab[b] == i, crop[..., 3], 0)
            g[ch] = (Image.fromarray(crop), b[0].start, b[0].stop)
    return g

def word(g, text, color, cap):
    tops = [g[c][1] for c in text]; bots = [g[c][2] for c in text]
    base_h = np.median([g[c][2] - g[c][1] for c in text])
    s = cap / base_h
    ims = []
    for c in text:
        im = g[c][0]
        im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
        arr = np.array(im).astype(np.float32)
        lum = arr[..., :3].mean(-1, keepdims=True) / 255
        tint = np.array(color, np.float32)[None, None] / 255
        light = np.clip((lum - .35) / .6, 0, 1)   # 밝은 면만 죄종 색, 어두운 테두리는 그대로
        arr[..., :3] = (arr[..., :3] * (1 - light) + 255 * tint * (.55 + .45 * lum) * light)
        ims.append(Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)))
    gap = round(cap * .12)
    w = sum(i.width for i in ims) + gap * (len(ims) - 1); h = max(i.height for i in ims)
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0)); x = 0
    for i in ims: out.alpha_composite(i, (x, h - i.height)); x += i.width + gap
    return out

def main():
    floor = Image.open("Temp/Shots/inscr27_dosis_t1.png").convert("RGBA").crop((700, 650, 1600, 1000))
    rows = []
    for k in "abcd":
        g = glyphs(f"art_src/raw/latin27_{k}.png")
        for cap in (46, 92):
            band = Image.new("RGBA", (1900, cap + 30)); x = 10
            for tx in range(0, 1900, floor.width): band.alpha_composite(floor.crop((0, 0, min(floor.width, 1900 - tx), cap + 30)), (tx, 0))
            for text, col in (WORDS if cap == 46 else WORDS[:3]):
                wim = word(g, text, col, cap)
                if x + wim.width > 1890: break
                band.alpha_composite(wim, (x, 15)); x += wim.width + cap
            ImageDraw.Draw(band).text((1870, 4), k, fill=(255, 255, 255, 255))
            rows.append(band)
    ref = Image.open("Temp/Shots/inscr27_dosis_t1.png").convert("RGBA")
    dos = Image.new("RGBA", (1900, 120)); dos.alpha_composite(ref.crop((180, 170, 1080, 290)), (0, 0)); dos.alpha_composite(ref.crop((150, 520, 1150, 640)).crop((0, 0, 1000, 120)), (900, 0))
    ImageDraw.Draw(dos).text((1830, 4), "Dosis", fill=(255, 255, 255, 255))
    rows.append(dos)
    H = sum(r.height + 6 for r in rows)
    sheet = Image.new("RGBA", (1900, H), (20, 20, 20, 255)); y = 0
    for r in rows: sheet.alpha_composite(r, (0, y)); y += r.height + 6
    sheet.convert("RGB").save("Temp/Shots/latin27_words.png")
    print("Temp/Shots/latin27_words.png", sheet.size)

main()
