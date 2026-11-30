"""26차 대화창 얼굴 굽기.

ChatGPT 웹(Claude in Chrome)으로 뽑은 얼굴 그림(art_src/portraits/tod_portrait_<id>_<x>.png, 초록 #00FF00 배경)
→ 초록을 빼서 투명하게, 자잘한 점 지우기, 640x640 칸에 아래 끝을 맞춰 넣기 → Assets/sprites/portraits/portrait_<id>.png

  python tools/bake_portraits.py            # PICK 에 적힌 것 모두
  python tools/bake_portraits.py nun ghost  # 몇 개만

주인공은 오른쪽을 보고(왼쪽 자리), NPC 는 왼쪽을 본다(오른쪽 자리). 반대로 나온 그림은 PICK 의 flip 으로 뒤집는다.

27차: 원본이 그림 끝(왼쪽·오른쪽·위)에서 잘린 그림은 대화창에서 사각형으로 잘려 보였다. 잘린 쪽만 찾아(끝 3px 에 그림이
EDGE_MIN px 넘게 닿으면) 그 가장자리를 FADE 폭만큼 투명하게 녹인다. 경계는 낮은 주파수 노이즈로 들쭉날쭉하게(JAG).
아래 끝(가슴에서 잘린 곳)은 화면 밖이라 그대로.

27차-2: 위가 '살짝'만 잘린 그림(주인공 a 오른쪽 귀 꼭대기, 원본 16px)은 녹이면 귀가 깎여 보였다. 위 끝에 닿은 덩어리마다
양옆 윤곽을 2차 곡선으로 위로 이어 만나는 높이를 재고, 모두 CAP_MAX px 안이면 녹이지 않고 그 곡선으로 꼭대기를 닫는다
(바깥 INK_W px 는 잉크 색, 안쪽은 바로 아래 털 색). 많이 잘린 모자·두건(상인 54, 수녀 31, 모이라 61)은 예전처럼 녹인다.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(__file__))
from bake_hub_art import key_green  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "art_src", "portraits")
OUT = os.path.join(ROOT, "Assets", "sprites", "portraits")
SIZE = 640
EDGE_MIN = 20      # 끝 3px 띠에 닿은 그림 픽셀이 이보다 많으면 '잘린 쪽'
FADE = .16         # 녹이는 폭 (원본 한 변에 대한 비율), 왼쪽·오른쪽
FADE_TOP = .08     # 위쪽은 머리 꼭대기라 좁게
JAG = .35          # 경계 들쭉날쭉함 (녹이는 폭에 대한 비율)
CAP_MAX = 24       # 위가 이만큼(원본 px) 안으로만 잘렸으면 녹이지 않고 꼭대기를 이어 그림
CAP_FIT = 24       # 윤곽 곡선을 맞출 때 쓰는 위쪽 줄 수
INK_W = 10         # 이어 그린 꼭대기의 잉크 테두리 두께 (원본 px)

# id: (고른 파일 접미사, 좌우 뒤집기)
PICK = {
    "hero": ("a", False),
    "nun": ("a", False),
    "ghost": ("c", False),
    "rat": ("a", False),
    "doll": ("a", False),
    "merchant": ("a", False),
    "moira": ("a", False),
}


def _runs(row):
    """한 줄에서 True 가 이어진 구간들 [(시작, 끝)]."""
    edges = np.flatnonzero(np.diff(np.concatenate(([0], row.astype(np.int8), [0]))))
    return list(zip(edges[::2], edges[1::2] - 1))


def top_caps(m):
    """위 끝(0번 줄)에 닿은 덩어리마다 (왼쪽 곡선, 오른쪽 곡선, 이어 그릴 높이). 높이를 못 찾으면 None."""
    caps = []
    for left, right in _runs(m[0]):
        ys, xl, xr = [], [], []
        cl, cr = left, right
        for y in range(min(CAP_FIT, m.shape[0])):
            near = [q for q in _runs(m[y]) if q[1] >= cl and q[0] <= cr]
            if not near:
                break
            cl, cr = min(q[0] for q in near), max(q[1] for q in near)
            ys.append(y); xl.append(cl); xr.append(cr)
        if len(ys) < 6:
            caps.append((None, None, None)); continue
        pl, pr = np.polyfit(ys, xl, 2), np.polyfit(ys, xr, 2)
        height = next((k for k in range(1, 4 * CAP_MAX) if np.polyval(pl, -k) >= np.polyval(pr, -k)), None)
        caps.append((pl, pr, height))
    return caps


def close_top(col, a, caps):
    """그림 위에 여백을 붙이고 caps 곡선으로 꼭대기를 닫는다. 바깥 INK_W 는 잉크, 안쪽은 바로 아래 털 색."""
    pad = max(c[2] for c in caps) + 4
    h, w = a.shape
    col = np.concatenate((np.zeros((pad, w, 3), col.dtype), col))
    a = np.concatenate((np.zeros((pad, w), a.dtype), a))
    cap = np.zeros(a.shape, bool)
    xs = np.arange(w)
    for pl, pr, height in caps:
        for k in range(1, height + 1):
            cap[pad - k] |= (xs >= np.polyval(pl, -k)) & (xs <= np.polyval(pr, -k))
    shape = cap | (a > .5)
    depth = ndimage.distance_transform_edt(shape)          # 실루엣 바깥에서 얼마나 안쪽인지
    opaque = (a[pad:pad + 12] > .9).reshape(-1)
    px = col[pad:pad + 12].reshape(-1, 3)[opaque].astype(float)
    lum = px.mean(1)
    ink = np.median(px[lum <= np.percentile(lum, 25)], 0)  # 위 끝 근처에서 가장 어두운 색 = 잉크 테두리
    fur = np.median(px[lum >= np.percentile(lum, 60)], 0)  # 밝은 쪽 = 털
    paint = np.where((depth < INK_W)[..., None], ink, fur)
    col = np.where(cap[..., None], paint.astype(col.dtype), col)
    a = np.where(cap, np.clip(depth, 0, 1.5) / 1.5, a)       # 바깥 1.5px 를 부드럽게
    return col, a


def soften_cut_edges(a, seed, skip=()):
    """그림이 끝에 닿아 잘린 쪽(왼쪽, 오른쪽, 위)만 가장자리 알파를 부드럽게 0 으로. skip = 녹이지 않을 쪽."""
    h, w = a.shape
    rng = np.random.default_rng(seed)
    out = a.copy()
    sides = {"left": a[:, :3], "right": a[:, -3:], "top": a[:3, :]}
    cut = [k for k, band in sides.items() if k not in skip and (band > .5).sum() > EDGE_MIN]
    for side in cut:
        n = h if side in ("left", "right") else w
        width = (FADE_TOP if side == "top" else FADE) * n
        # 변을 따라 천천히 바뀌는 노이즈 → 녹는 폭이 곳마다 달라 곧은 선이 안 보임
        noise = ndimage.gaussian_filter1d(rng.standard_normal(n), n * .04, mode="wrap")
        noise = noise / (np.abs(noise).max() + 1e-6)
        fine = ndimage.gaussian_filter1d(rng.standard_normal(n), n * .006, mode="wrap")
        fine = fine / (np.abs(fine).max() + 1e-6)
        reach = width * (1 + JAG * noise + JAG * .35 * fine)   # 변 위 자리마다 녹는 폭
        if side == "left":
            d = np.arange(w)[None, :] / reach[:, None]
        elif side == "right":
            d = (w - 1 - np.arange(w))[None, :] / reach[:, None]
        else:
            d = np.arange(h)[:, None] / reach[None, :]
        t = np.clip(d, 0, 1)
        out *= t * t * (3 - 2 * t)
    return out, cut


def bake(pid, suffix, flip):
    src = os.path.join(SRC, f"tod_portrait_{pid}_{suffix}.png")
    rgb = np.asarray(Image.open(src).convert("RGB"))
    col, a = key_green(rgb)
    a = np.where(a > .12, a, 0)
    # 큰 덩어리만 (그림 넓이의 1% 이상) — 초록 배경에 남은 점, 반짝이 지우기
    lab, n = ndimage.label(a > .12)
    if n > 1:
        sizes = ndimage.sum(np.ones_like(a), lab, range(1, n + 1))
        keep = np.isin(lab, 1 + np.nonzero(sizes >= a.size * .01)[0])
        a = np.where(keep, a, 0)
    skip = ()
    if (a[:3] > .5).sum() > EDGE_MIN:
        caps = top_caps(a > .5)
        if caps and all(c[2] is not None and c[2] <= CAP_MAX for c in caps):
            col, a = close_top(col, a, caps)
            skip = ("top",)
            print(pid, "위 꼭대기 이어 그림:", [c[2] for c in caps], "px")
    a, cut = soften_cut_edges(a, sum(map(ord, pid)), skip)
    img = Image.fromarray(np.dstack((col, (a * 255).astype(np.uint8))), "RGBA")
    if flip:
        img = img.transpose(Image.FLIP_LEFT_RIGHT)
    box = img.getbbox()
    img = img.crop((box[0], box[1], box[2], img.height))   # 아래 끝(가슴에서 잘린 곳)은 그대로 둔다
    k = min(SIZE / img.width, SIZE / img.height)
    img = img.resize((max(1, round(img.width * k)), max(1, round(img.height * k))), Image.LANCZOS)
    out = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    out.paste(img, ((SIZE - img.width) // 2, SIZE - img.height), img)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, f"portrait_{pid}.png")
    out.save(path)
    print(path, img.size, "녹인 쪽:", cut or "없음")


if __name__ == "__main__":
    ids = sys.argv[1:] or list(PICK)
    for pid in ids:
        bake(pid, *PICK[pid])
