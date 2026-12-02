"""29차 띠 종이 4종: art_src/raw/paper29_strips.png (초록 키, 위에서부터 4줄)
→ Assets/UI/Paper/strip_place.png  (층 이름 띠: 바느질 땀 리본, 끝 제비꼬리)
   Assets/UI/Paper/strip_scroll.png (탑 NPC 알림: 양 끝 말린 두루마리)
   Assets/UI/Paper/strip_note.png   (아래 알림: 시침핀 꽂힌 찢긴 쪽지)
   Assets/UI/Paper/strip_tape.png   (힌트 줄: 줄자 천)
확인 그림 Temp/Shots/paper29_strips.png

python tools/bake_paper29.py
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[1]
RAW = ROOT / "art_src/raw/paper29_strips.png"
OUT = ROOT / "Assets/UI/Paper"
NAMES = ["place", "scroll", "note", "tape"]

rgb = np.asarray(Image.open(RAW).convert("RGB"))
r, g, b = [rgb[..., i].astype(np.float32) for i in range(3)]
dom = g - np.maximum(r, b)
a = np.clip(1.0 - (dom - 40) / 60.0, 0, 1)
col = np.stack((r, np.where(g > np.maximum(r, b), np.maximum(r, b), g), b), -1).clip(0, 255).astype(np.uint8)   # 초록 번짐 걷기
mask = a > .16
lab, n = ndimage.label(mask)
sizes = ndimage.sum(mask, lab, range(1, n + 1))
centers = ndimage.center_of_mass(mask, lab, range(1, n + 1))
big = sorted([i for i in range(n) if sizes[i] > mask.size * .01], key=lambda i: centers[i][0])
assert len(big) == 4, f"큰 덩어리 {len(big)}개 (4개여야 함)"
rows = [centers[i][0] for i in big]

sheet = []
for k, (name, main) in enumerate(zip(NAMES, big)):
    keep = lab == main + 1
    # 작은 조각(핀 머리 · 실밥)은 세로로 가장 가까운 줄에 붙임
    for i in range(n):
        if i in big or sizes[i] < 30: continue
        if int(np.argmin([abs(centers[i][0] - y) for y in rows])) == k: keep |= lab == i + 1
    ys, xs = np.nonzero(keep)
    y0, y1 = max(0, ys.min() - 4), ys.max() + 5
    x0, x1 = max(0, xs.min() - 4), xs.max() + 5
    sub = a[y0:y1, x0:x1].copy()
    sub[~ndimage.binary_dilation(keep, iterations=2)[y0:y1, x0:x1]] = 0
    im = Image.fromarray(np.dstack([col[y0:y1, x0:x1], (sub * 255).astype(np.uint8)]), "RGBA")
    im.save(OUT / f"strip_{name}.png")
    sheet.append(im)
    print("wrote", name, im.size)

W = max(im.width for im in sheet) + 40
H = sum(im.height + 30 for im in sheet) + 10
prev = Image.new("RGBA", (W, H), (58, 40, 62, 255))
y = 20
for im in sheet:
    prev.alpha_composite(im, (20, y)); y += im.height + 30
prev.convert("RGB").save(ROOT / "Temp/Shots/paper29_strips.png")
