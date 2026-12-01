"""28차 3단계 아이콘 굽기: art_src/raw/icons28_<죄종>.png, icons28_aug.png → Assets/sprites/item28_<죄종>_<조각 번호>.png, aug28_<id>.png
자른 원본은 art_src/icons28_cut/ 에 두고, 톤 보정(tools/grade_icons28.py: 채도·하이라이트, 안쪽 비네트, 종이 결·입자)을 거쳐 Assets/sprites 에 쓴다.
옛 아이콘을 그대로 쓰는 조각(KEEP)도 같은 보정을 한 사본 item28_<죄종>_<번호> 로 만든다(옛 item_<죄종>_1~5 파일은 안 건드림).

python tools/bake_icons28.py [죄종|aug ...]   (인자 없으면 있는 시트 전부)
확인 그림: Temp/Shots/icons28_sheet_<죄종>.png (잘린 아이콘을 번호와 함께 늘어놓음)

자르기: 키 색을 빼고 큰 덩어리(아이콘 몸통)를 찾아 줄(y 겹침) → 칸(x 순서)으로 읽는다. 작은 덩어리(연기, 불티, 꿈 구름)는
가장 가까운 큰 덩어리에 붙인다. 개수가 프롬프트와 다르면 멈춘다. 저장은 22차 아이콘과 같이 긴 변 256 + 가장자리 6px 여백.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[1]
RAW = ROOT / "art_src/raw"
OUT = ROOT / "Assets/sprites"
SHOTS = ROOT / "Temp/Shots"
sys.path.insert(0, str(Path(__file__).resolve().parent))
from bake_16_art import key_alpha  # noqa: E402
from bake_22_art import save  # noqa: E402
from make_icons28_prompts import grid  # noqa: E402
from grade_icons28 import grade  # noqa: E402

CUT = ROOT / "art_src/icons28_cut"

PLAN = json.loads((ROOT / "tools/data/icons28_plan.json").read_text(encoding="utf-8"))


def split_grid(col, a, lab, n, cols, rows):
    """고른 칸 나누기: 덩어리마다 무게중심이 든 칸에 모은다(아이콘이 여러 덩어리로 된 시트용)."""
    h, w = a.shape
    objs = ndimage.find_objects(lab)
    cells = [np.zeros((h, w), bool) for _ in range(cols * rows)]
    for j, sl in enumerate(objs):
        m = lab[sl] == j + 1
        if m.sum() < 30:
            continue
        ys, xs = np.nonzero(m)
        r = min(rows - 1, int((ys.mean() + sl[0].start) / (h / rows)))
        c = min(cols - 1, int((xs.mean() + sl[1].start) / (w / cols)))
        cells[r * cols + c][sl] |= m
    out = []
    for m in cells:
        ys, xs = np.nonzero(m)
        if len(ys) == 0:
            raise SystemExit("STOP empty grid cell")
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        out.append((col[y0:y1, x0:x1].copy(), np.where(m, a, 0)[y0:y1, x0:x1]))
    return out


def split(path, key, count, grid=None):
    rgb = np.asarray(Image.open(path).convert("RGB"))
    col, a = key_alpha(rgb, key)
    a = np.where(a > .16, a, 0)
    lab, n = ndimage.label(a > .16)
    objs = ndimage.find_objects(lab)
    areas = ndimage.sum(np.ones_like(lab), lab, index=range(1, n + 1))
    order = np.argsort(-areas)
    big = sorted(order[:count].tolist())
    if len(big) < count:
        raise SystemExit(f"STOP {path.name}: {len(big)} pieces < {count}")
    if n > count and areas[order[count]] > .3 * areas[order[count - 1]]:
        print("WARN ambiguous pieces (check contact sheet)", path.name, [int(areas[i]) for i in order[:count + 3]])
    cent = {i: ndimage.center_of_mass(lab == i + 1) for i in big}
    groups = {i: [i] for i in big}
    for j in range(n):
        if j in groups or areas[j] < 30:
            continue
        cy, cx = ndimage.center_of_mass(lab[objs[j]] == j + 1)
        cy += objs[j][0].start
        cx += objs[j][1].start
        best = min(big, key=lambda i: (cent[i][0] - cy) ** 2 + (cent[i][1] - cx) ** 2)
        groups[best].append(j)
    # 줄 묶기: 큰 덩어리 y 범위가 겹치면 같은 줄
    items = sorted(big, key=lambda i: objs[i][0].start)
    rows = []
    for i in items:
        y0, y1 = objs[i][0].start, objs[i][0].stop
        for row in rows:
            if y0 < row["y1"] - 30 and y1 > row["y0"] + 30:
                row["items"].append(i)
                row["y0"], row["y1"] = min(row["y0"], y0), max(row["y1"], y1)
                break
        else:
            rows.append({"y0": y0, "y1": y1, "items": [i]})
    rows.sort(key=lambda r: r["y0"])
    ordered = [i for r in rows for i in sorted(r["items"], key=lambda i: cent[i][1])]
    print(path.name, "rows", [len(r["items"]) for r in rows])
    if grid and [len(r["items"]) for r in rows] != [grid[0]] * grid[1]:
        print("  rows != grid", grid, "-> uniform grid cells")
        return split_grid(col, a, lab, n, *grid)
    out = []
    for i in ordered:
        m = np.isin(lab, [g + 1 for g in groups[i]])
        ys, xs = np.nonzero(m)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        out.append((col[y0:y1, x0:x1].copy(), np.where(m, a, 0)[y0:y1, x0:x1]))
    return out


def save256(col, a, path):
    """22차 save(긴 변 256, 6px 여백) + 시트 칸이 작아 256 보다 작으면 키워서 옛 아이콘과 같은 크기로."""
    CUT.mkdir(parents=True, exist_ok=True)
    cut = CUT / path.name
    save(col, a, cut, 256)
    im = Image.open(cut)
    if max(im.size) < 256:
        k = 256 / max(im.size)
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
        im.save(cut)
    return finish(cut.stem)


def finish(name):
    """자른 원본 → 톤 보정 → Assets/sprites"""
    im = grade(Image.open(CUT / f"{name}.png"), name)
    im.save(OUT / f"{name}.png")
    return im.size


def contact(paths, title, dest):
    cell = 200
    cols = 5
    rows = (len(paths) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell, rows * (cell + 24) + 30), (38, 34, 44, 255))
    d = ImageDraw.Draw(sheet)
    d.text((8, 8), title, fill=(255, 255, 255))
    for k, (label, p) in enumerate(paths):
        im = Image.open(p).convert("RGBA")
        s = min(1, (cell - 16) / max(im.size))
        im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
        x, y = (k % cols) * cell, 30 + (k // cols) * (cell + 24)
        sheet.alpha_composite(im, (x + (cell - im.width) // 2, y + (cell - im.height) // 2))
        d.text((x + 6, y + cell + 4), label, fill=(230, 220, 200))
    SHOTS.mkdir(parents=True, exist_ok=True)
    sheet.save(dest)


def bake_sin(sin):
    src = RAW / f"icons28_{sin}.png"
    if not src.exists():
        return
    idxs = PLAN["new"][sin]
    found = split(src, PLAN["key"][sin], len(idxs), grid(len(idxs)))
    paths = []
    for idx, (col, a) in zip(idxs, found):
        name = f"item28_{sin}_{idx}"
        size = save256(col, a, OUT / f"{name}.png")
        paths.append((f"{idx}", OUT / f"{name}.png"))
        print("wrote", name, size)
    old = []
    for i, src_name in sorted(PLAN["keep"].items(), key=lambda kv: int(kv[0])):
        if not src_name.startswith(f"item_{sin}_"):
            continue
        name = PLAN["pieces"][i]
        CUT.mkdir(parents=True, exist_ok=True)
        Image.open(OUT / f"{src_name}.png").save(CUT / f"{name}.png")
        finish(name)
        old.append((f"{i}*", OUT / f"{name}.png"))
    contact(old + paths, f"icons28 {sin}  (* = old icon kept)", SHOTS / f"icons28_sheet_{sin}.png")


def bake_aug():
    src = RAW / "icons28_aug.png"
    if not src.exists():
        return
    ids = list(PLAN["augments"].keys())
    found = split(src, "green", len(ids), (len(ids), 1))
    paths = []
    for k, (col, a) in zip(ids, found):
        name = PLAN["augments"][k]
        size = save256(col, a, OUT / f"{name}.png")
        paths.append((k, OUT / f"{name}.png"))
        print("wrote", name, size)
    contact(paths, "icons28 augments", SHOTS / "icons28_sheet_aug.png")


if __name__ == "__main__":
    what = sys.argv[1:] or list(PLAN["new"].keys()) + ["aug"]
    for w in what:
        bake_aug() if w == "aug" else bake_sin(w)
