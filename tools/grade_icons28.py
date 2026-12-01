"""28차 아이콘 톤 보정: AI 그림 티(번들거리는 하이라이트, 고른 채도, 매끈한 면)를 줄인다.

grade(rgba) → rgba. 순서:
1. 색 톤: 채도 낮춤, 하이라이트 눌러 번들거림 줄임, 어두운 곳은 자줏빛 먹색(#16131B 쪽)으로, 밝은 곳은 바랜 종이색 쪽으로 (분할 톤).
2. 안쪽 비네트: 아이콘 모양 가운데에서 바깥(실루엣 가장자리)으로 갈수록 어둡게 + 가장자리 안쪽 그늘.
3. 질감: 종이 결(여러 크기 노이즈, 가로 섬유 결) 곱하기 + 고운 입자(낱알 노이즈).
알파와 검은 외곽선은 그대로 둔다. 같은 이름이면 같은 결과(시드 = 이름).
"""
import zlib

import numpy as np
from PIL import Image
from scipy import ndimage

INK = np.array([22, 19, 27]) / 255          # #16131B
SHADOW = np.array([58, 44, 66]) / 255       # 자줏빛 그늘
PAPER = np.array([232, 220, 196]) / 255     # 바랜 종이


def _noise(shape, sigma, rng):
    n = ndimage.gaussian_filter(rng.standard_normal(shape).astype(np.float32), sigma)
    return n / (n.std() + 1e-6)


def grade(im, name="", strength=1.0):
    rgba = np.asarray(im.convert("RGBA")).astype(np.float32) / 255
    rgb, a = rgba[..., :3], rgba[..., 3]
    h, w = a.shape
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    lum = rgb @ np.array([.299, .587, .114], np.float32)
    ink = lum < .12                                           # 외곽선(거의 검정)은 손대지 않음

    # 1. 색 톤
    sat = .72
    g = lum[..., None] + (rgb - lum[..., None]) * sat           # 채도 -28%
    hl = np.clip((lum - .62) / .38, 0, 1)[..., None]
    g = g - hl * (g - (.62 + (g - .62) * .45)) * .9             # 하이라이트 압축 (번들거림)
    l2 = g @ np.array([.299, .587, .114], np.float32)
    sh = np.clip(1 - l2 / .45, 0, 1)[..., None] ** 1.5
    g = g * (1 - .28 * sh) + SHADOW * .28 * sh                  # 그늘 = 자줏빛 먹
    hi = np.clip((l2 - .5) / .5, 0, 1)[..., None]
    g = g * (1 - .12 * hi) + PAPER * l2[..., None] * .12 * hi   # 밝은 곳 = 바랜 종이
    g = g * .9 + .015                                           # 전체 밝기 조금 내림, 검정 살짝 띄움 (인쇄 느낌)

    # 2. 안쪽 비네트 (모양 기준)
    solid = a > .5
    ys, xs = np.nonzero(solid)
    if len(ys):
        cy, cx = ys.mean(), xs.mean()
        ry, rx = max(1, (ys.max() - ys.min()) / 2), max(1, (xs.max() - xs.min()) / 2)
        yy, xx = np.mgrid[0:h, 0:w]
        r = np.sqrt(((yy - cy) / ry) ** 2 + ((xx - cx) / rx) ** 2)
        vig = 1 - .32 * np.clip((r - .35) / .75, 0, 1) ** 1.4
        dist = ndimage.distance_transform_edt(solid)
        rim = 1 - .22 * np.clip(1 - dist / 14, 0, 1)            # 실루엣 가장자리 안쪽 그늘
        g = g * (vig * rim)[..., None]

    # 3. 종이 결 + 입자
    paper = .55 * _noise((h, w), 3.0, rng) + .3 * _noise((h, w), 9.0, rng)
    fiber = ndimage.gaussian_filter(rng.standard_normal((h, w)).astype(np.float32), (.6, 7))
    fiber /= fiber.std() + 1e-6
    tex = 1 + .07 * paper + .045 * fiber
    grain = rng.standard_normal((h, w)).astype(np.float32) * .035
    blotch = np.clip(_noise((h, w), 18.0, rng), -1.5, 1.5)
    g = g * tex[..., None] * (1 - .06 * blotch[..., None]) + grain[..., None]

    out = rgb + (g - rgb) * strength
    out = np.where(ink[..., None], rgb * .95 + grain[..., None] * .4, out)
    out = np.clip(out, 0, 1)
    return Image.fromarray((np.dstack([out, a]) * 255 + .5).astype(np.uint8), "RGBA")


if __name__ == "__main__":
    import sys
    for p in sys.argv[1:]:
        grade(Image.open(p), p).save(p.replace(".png", "_graded.png"))
