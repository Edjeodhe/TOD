# 27차: 결박 당기기 라틴어 글자의 그림 글꼴 (사용자가 시안 d '둥근 로마 비문체'를 고름).
# python tools/bake_latin_glyphs.py [a|b|c|d] → Assets/sprites/latin/latin_<글자>.png (면: 아이보리 → 흰색, 얇은 어두운 테두리 그대로, 게임에서 죄종 색으로 물듦)
#                                             + latin_<글자>_glow.png (흰 실루엣을 넓히고 흐리게, 후광용)
# 모든 글자 그림은 높이가 같고(위·아래 여백 PAD, 글자 바닥선 맞춤), 가로는 글자 폭 + 양옆 PAD. 원본 art_src/raw/latin27_<k>.png (Codex, tools/codex_prompts/latin27_<k>.txt).
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage
sys.path.insert(0, os.path.dirname(__file__))
from bake_hub_art import key_green

ROWS = ["ABCDEG", "ILMNPR", "STUVX"]
CAP = 128          # 구운 글자 키 (px). 게임에서 약 50px, 찍힐 때 2.6배까지 커져서
PAD = 22           # 후광이 번질 여백 (px)
GLOW_GROW, GLOW_BLUR = 7, 7
FILL = np.array([0xF6, 0xEE, 0xDC], np.float32)   # 프롬프트의 면 색 → 흰색으로 펴서 물들이기 좋게
OUT = "Assets/sprites/latin"
# 27차 명암 (사용자 "글자색이 너무 일정해, 명암도"): 면에만 굽는다 → 게임의 죄종 색이 곱해져도 남음
SHADE_TOP, SHADE_BOTTOM = 1.04, .62   # 글자 위 → 아래 밝기
BEVEL, BEVEL_BLUR = .6, 2.2          # 왼쪽 위 가장자리 밝게 · 오른쪽 아래 어둡게 (세기, 번짐 px)
BEVEL_DARK = .3                      # 어두운 쪽은 이만큼만 (테두리와 붙어 검은 부분이 두꺼워 보이지 않게)
GRAIN = .03                          # 상아 결 (밝기 ±)

def cut(path):
    """원본 시트 → {글자: (RGBA 배열, 바닥선 기준 위 끝, 아래 끝)} (원본 px)"""
    rgb = np.array(Image.open(path).convert("RGB"))
    col, af = key_green(rgb)
    a = (af * 255).astype(np.uint8)
    rgba = np.dstack((col, a))
    lab, n = ndimage.label(a > 40)
    boxes = ndimage.find_objects(lab)
    sizes = ndimage.sum(a > 40, lab, range(1, n + 1))
    keep = sorted([(b, i + 1) for i, b in enumerate(boxes) if sizes[i] > 800], key=lambda t: (t[0][0].start + t[0][0].stop) / 2)
    rows, cur = [], []
    for t in keep:
        cy = (t[0][0].start + t[0][0].stop) / 2
        if cur and cy - (cur[-1][0][0].start + cur[-1][0][0].stop) / 2 > 120: rows.append(cur); cur = []
        cur.append(t)
    rows.append(cur)
    out = {}
    for r, letters in zip(rows, ROWS):
        if len(r) != len(letters): raise SystemExit(f"{path}: row {letters} found {len(r)}")
        r.sort(key=lambda t: t[0][1].start)
        base = int(np.median([b[0].stop for b, _ in r]))   # 그 줄의 바닥선
        for (b, i), ch in zip(r, letters):
            crop = rgba[b].copy()
            crop[..., 3] = np.where(lab[b] == i, crop[..., 3], 0)
            out[ch] = (crop, b[0].start - base, b[0].stop - base)
    return out

def shade(cell, y0, y1, seed):
    """면(밝은 부분)에 위→아래 밝기, 빛 방향 경사(왼쪽 위 빛), 상아 결을 곱한다. 어두운 테두리는 그대로"""
    rgb, a = cell[..., :3], cell[..., 3] / 255
    lum = rgb.mean(-1) / 255
    fill = np.clip((lum - .45) / .35, 0, 1) * a                      # 면 무게 (테두리 0)
    Hh, Ww = a.shape
    yy = np.arange(Hh, dtype=np.float32)[:, None]
    t = np.clip((yy - y0) / max(1, y1 - y0), 0, 1) ** 1.15
    v = SHADE_TOP + (SHADE_BOTTOM - SHADE_TOP) * t                   # 위가 밝고 아래가 어둡다
    b = ndimage.gaussian_filter(fill, BEVEL_BLUR)
    gy, gx = np.gradient(b)
    bevel = (gx + gy) / np.sqrt(2) * BEVEL_BLUR * BEVEL * 4          # 안쪽 방향이 오른쪽 아래면(왼쪽 위 가장자리) +
    bevel = np.where(bevel < 0, bevel * BEVEL_DARK, bevel)
    rng = np.random.default_rng(seed)
    grain = ndimage.gaussian_filter(rng.standard_normal(a.shape).astype(np.float32), .8)
    grain = grain / (grain.std() + 1e-6) * GRAIN
    k = np.clip(v * (1 + bevel) + grain, .25, 1.25)
    k = 1 + (k - 1) * fill                                           # 면에만
    out = rgb * np.minimum(k, 1)[..., None]
    over = np.clip(k - 1, 0, None)[..., None]                        # 1 을 넘는 빛은 흰색 쪽으로 (물든 뒤에도 반짝)
    cell[..., :3] = np.clip(out + (255 - out) * over, 0, 255)

def main():
    k = sys.argv[1] if len(sys.argv) > 1 else "d"
    g = cut(f"art_src/raw/latin27_{k}.png")
    cap = np.median([bot - top for _, top, bot in g.values()])
    s = CAP / cap
    top_all = min(t for _, t, _ in g.values()); bot_all = max(b for _, _, b in g.values())
    H = round((bot_all - top_all) * s) + 2 * PAD
    os.makedirs(OUT, exist_ok=True)
    for ch, (crop, top, bot) in g.items():
        im = Image.fromarray(crop)
        w, h = max(1, round(im.width * s)), max(1, round(im.height * s))
        im = np.array(im.resize((w, h), Image.LANCZOS)).astype(np.float32)
        im[..., :3] = np.clip(im[..., :3] / FILL * 255, 0, 255)   # 아이보리 → 흰색 (어두운 테두리는 거의 그대로)
        cell = np.zeros((H, w + 2 * PAD, 4), np.float32)
        y = PAD + round((top - top_all) * s)
        cell[y:y + h, PAD:PAD + w] = im
        shade(cell, y, y + h, seed=ord(ch))
        Image.fromarray(cell.astype(np.uint8)).save(f"{OUT}/latin_{ch}.png")
        sil = cell[..., 3] / 255
        sil = ndimage.grey_dilation(sil, size=(GLOW_GROW * 2 + 1, GLOW_GROW * 2 + 1))
        sil = np.clip(ndimage.gaussian_filter(sil, GLOW_BLUR), 0, 1)
        glow = np.dstack((np.full_like(sil, 255), np.full_like(sil, 255), np.full_like(sil, 255), sil * 255))
        Image.fromarray(glow.astype(np.uint8)).save(f"{OUT}/latin_{ch}_glow.png")
    print(f"{len(g)} glyphs, cell height {H}, cap {CAP} (cap ratio {CAP / H:.3f}), scale {s:.3f}")

main()
