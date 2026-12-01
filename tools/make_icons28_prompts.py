"""28차 3단계 아이콘 프롬프트: 죄종 아이템(옛 아이콘과 맞지 않는 것) + 새 증강 4개

python tools/make_icons28_prompts.py
→ tools/codex_prompts/icons28_<죄종>.txt, icons28_aug.txt, tools/data/icons28_plan.json(조각 번호 → 아이콘 이름)
돌리기: sh tools/codex_prompts/run_28icons.sh <죄종|aug>...   굽기: python tools/bake_icons28.py
옛 아이콘 item_<죄종>_1~5 가운데 이름에 맞는 것은 그대로 쓰고(KEEP), 나머지만 새로 그림(NEW).
시기(초록)는 자홍 키, 나머지는 초록 키. 칸 순서 = NEW 의 순서(읽기 순서: 왼→오, 위→아래).
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
P = ROOT / "tools/codex_prompts"

HEAD = ("Use your built-in image generation tool to create the image (do not write code to draw it). Then copy the final generated PNG file "
        "into the current working directory at the path given below (create folders if needed). Do not modify anything else. Reply with only the saved path.")
STYLE = ("Art style: Tim Burton-like gothic, Don't Starve Together-like hand-drawn 2D paper cutout look, rough consistent-weight thick black outline around every shape, "
         "slightly paper-grain texture INSIDE the shapes, low saturation, low brightness")
BG = {
    "green": "BACKGROUND RULE (critical): the background must be ONE perfectly flat solid pure chroma-key green (#00FF00) everywhere, no gradient, no texture, no vignette, no drop shadows, no ground shadow, no text, no labels, no letters, no numbers, no grid lines. Do not use any bright green color inside the artwork itself.",
    "magenta": "BACKGROUND RULE (critical): the background must be ONE perfectly flat solid pure chroma-key magenta (#FF00FF) everywhere, no gradient, no texture, no vignette, no drop shadows, no ground shadow, no text, no labels, no letters, no numbers, no grid lines. Do not use any magenta, hot pink or pink-purple color inside the artwork itself.",
}
KEY = {"envy": "magenta"}

SINS = {
    "wrath": "WRATH (deep crimson #C62E2E accents, angry, fire, embers, wisps of hot red steam)",
    "sloth": "SLOTH (dusty blue-grey #6F8FA8 accents, sleepy, droopy and limp, nightcaps, dream clouds)",
    "envy": "ENVY (sickly envious green #4FA34A accents, poison, thorns, sideways glancing jealous eyes)",
    "greed": "GREED (tarnished gold #D9A520 accents, gleaming coins and jewels)",
    "gluttony": "GLUTTONY (greasy orange #E07A2A accents, crumbs, food stains, teeth, gaping mouths)",
    "lust": "LUST (deep rose pink #D9418C accents, satin, lace, hearts and lips)",
    "pride": "PRIDE (royal purple #7B4FC9 accents with polished gold, crowns and mirrors)",
}

# 옛 아이콘을 그대로 쓰는 조각: 조각 번호 → 옛 아이콘 이름 (22차 sin_icons 프롬프트와 이름이 맞는 것)
KEEP = {
    0: "item_wrath_1", 1: "item_wrath_2", 2: "item_wrath_3", 3: "item_wrath_4", 4: "item_wrath_5",
    5: "item_sloth_1", 6: "item_sloth_2", 7: "item_sloth_4", 64: "item_sloth_3", 74: "item_sloth_5",
    10: "item_envy_2", 11: "item_envy_1", 12: "item_envy_4", 13: "item_envy_5", 83: "item_envy_3",
    99: "item_greed_1", 107: "item_greed_4",
    20: "item_gluttony_1", 109: "item_gluttony_2", 22: "item_gluttony_3", 115: "item_gluttony_4", 23: "item_gluttony_5",
    25: "item_lust_1", 26: "item_lust_2", 124: "item_lust_3", 27: "item_lust_4", 28: "item_lust_5",
    30: "item_pride_1", 31: "item_pride_2", 139: "item_pride_3", 33: "item_pride_4", 150: "item_pride_5",
}

# 새로 그리는 조각: 죄종 → [(조각 번호, 묘사)], 등급 순(일반 → 레어 → 유니크 → 레전더리)
NEW = {
    "wrath": [
        (49, "a long sewing needle whose eye end is a red match head, freshly struck, a small flame burning on it"),
        (50, "a small tangle of burnt black thread snips with glowing orange-red embers smoldering in the fibers"),
        (51, "a small pair of embroidery scissors with red-hot glowing blades, heat shimmer lines"),
        (52, "a thick crimson rope tied in a tight knot that has an angry scowling face, a tiny puff of steam"),
        (53, "a charred black four-hole sewing button with little sparks popping out of each hole"),
        (54, "a torn scrap of linen soaked dark crimson with blood, one edge smoldering with small flames"),
        (55, "a coiled fuse cord made of braided crimson thread with a spark racing along it, linking three tiny round bombs"),
        (56, "a ball of crimson yarn with flames licking out where a loose strand unravels"),
        (57, "a small stitched leather boot with flames streaming back from its heel and a burning footprint behind it"),
        (58, "a singed patched sewing glove clutching a glowing ember, a little stitched heart patch on its back"),
        (59, "a crimson ribbon bow with a glowing spark caught in its knot, tiny embers drifting"),
        (60, "a small iron hand-crank sewing machine head with a howling crying face, fiery tears and jagged scream lines around it"),
        (61, "a black iron thimble shaped like a tiny volcano, red lava bubbling over its rim and dripping down"),
        (62, "a brass embroidery hoop wreathed all around in a ring of crimson flames"),
        (63, "a large crimson-and-gold phoenix feather quill whose tip is a sewing needle, flames and glowing embers rising from it, a faint glow"),
    ],
    "sloth": [
        (65, "a little curl of blue-grey thread snips shaped like a big yawning mouth, a tiny yawn puff"),
        (66, "a dressmaker pin with a drowsy round head nodding off sideways, eyes closed"),
        (67, "a small wooden hourglass with blue-grey sand trickling down very slowly, a tiny nightcap on top"),
        (68, "a heavy lead-grey four-hole button sagging and drooping like melted dough"),
        (69, "a folded patchwork quilt scrap in blue-grey squares with a tiny pillow on it"),
        (70, "a strand of blue-grey thread curling into the shape of floating music notes, a tiny crescent moon"),
        (71, "a small round dreamcatcher made of blue-grey thread web with a sleeping cloud caught in the middle and two hanging feathers"),
        (72, "a sewing needle sleepwalking with its arms forward, wearing a floppy nightcap, trailing blue-grey thread"),
        (73, "a long floppy blue-grey nightcap with a pom-pom, crumpled as if just slept in, a tiny sun drooping beside it"),
        (8, "a big dark iron weight shaped like a sleeping stone, cracking the wooden floor plank beneath it, a small dream cloud above"),
        (75, "a sewing needle with a little net at its eye catching a glowing blue dream cloud and tiny stars"),
        (76, "a round mantel clock frozen at three o'clock in dusty afternoon light, cobwebs on it, its pendulum hanging still"),
        (77, "a stuffed blue-grey pillowcase tied shut with thick rope, something small curled up sleeping inside"),
        (9, "an ornate silver pocket watch with its hands stopped and cracked glass, threads binding it shut, blue-grey glow of frozen time"),
        (78, "a dreamy translucent blue ghost twin of a sewing spool floating out of a sleeping spool, starry dream mist, a faint glow"),
    ],
    "envy": [
        (79, "a brass thimble dripping with sickly green poison, a small green drip falling off"),
        (80, "a needle eye close-up shaped like a narrowed jealous eye glancing sideways, green iris"),
        (81, "a skein of mossy green thread with tiny moss tufts and a little mushroom growing on it"),
        (82, "a small corked glass vial of bitter green juice with a sour puckered face on its label-less glass"),
        (84, "a long pin with a green head stabbing through a small fancy lace collar"),
        (85, "a little puddle of bubbling green poison with a skull-shaped bubble popping"),
        (86, "a thorny green bramble twig bristling with sharp thorns, one thorn flying off"),
        (87, "a ball of green yarn unraveling with sickly spots spreading from strand to strand"),
        (88, "a small stitched shoe leaving a trail of green bitter fumes behind it"),
        (89, "a medicine spoon turned away by a sulking green thread doll, the medicine spilling"),
        (90, "a green thread shaped like a slithering snake with a needle-sharp head and fangs, coiled"),
        (91, "a large single jealous green eye with a thorny eyelid, veins of green poison around it"),
        (14, "an old iron sewing machine belching thick clouds of green plague fog from its wheel and needle, rusty and creepy"),
        (92, "a pair of cloth doll hands passing a glowing green plague spore between them, green mist"),
        (93, "a jagged dark green queen's crown made of thorns and needles, with a green gem eye in its center, a faint green glow"),
    ],
    "greed": [
        (15, "a small worn leather coin purse with copper coins spilling out of its open clasp"),
        (16, "a thick heavy gold coin with a dark lead core showing through a chipped edge"),
        (94, "a gold coin with its rim clipped and shaved, tiny gold shavings beside it"),
        (95, "a sewing needle whose eye is gilded with shiny gold leaf, a small glint"),
        (96, "a string of holed gold coins threaded on a red cord like a necklace"),
        (97, "a gold coin with a sharpened razor edge, a small whetstone spark"),
        (98, "a lucky gold coin flipping in the air with a four-leaf clover stamp, sparkle"),
        (17, "a sewing needle threaded with gleaming gold thread that loops through a gold coin"),
        (100, "a knotted rope with a gold coin tied into every knot"),
        (101, "a coil of gold-foil binding cord wrapped around a small locked padlock with a coin slot"),
        (102, "a gold coin bouncing off the ground with curved bounce motion lines"),
        (103, "a small cloth money pouch turned upside down with a shower of gold coins pouring out"),
        (104, "a gold coin floating under a glowing golden halo ring"),
        (18, "a golden arrowhead forged from melted coins, still showing a coin stamp, molten drips"),
        (105, "three gold coins spinning in an orbit around a sewing needle, motion rings"),
        (106, "a small gold ingot shaped like a horseshoe magnet pulling loose coins toward it"),
        (19, "an ornate golden needle where everything it touches turns to gold: a thread turning gold along its length, a golden statue hand reaching for it, a faint gold glow"),
        (108, "an ornate open iron-and-gold treasure vault safe overflowing endlessly with gold coins and jewels, a faint gold glow"),
    ],
    "gluttony": [
        (21, "a round orange sewing button with a little mouth full of sharp teeth instead of holes"),
        (110, "a dressmaker pin shaped like a tiny dinner fork, a drop of drool hanging from it"),
        (111, "a crusty bread heel with a bit of orange thread stitched through it, crumbs"),
        (112, "a big wooden soup spoon heaped with stew, overflowing"),
        (113, "a torn scrap of orange checkered tablecloth with food stains and crumbs on it"),
        (114, "a chunky white salt crystal cluster with a tiny salt shaker beside it"),
        (116, "a ball of orange yarn with a gaping toothy mouth swallowing its own loose strand"),
        (117, "a rusty iron meat hook with a piece of ham hanging on it and a thread tied to it"),
        (118, "a bloated round cloth pouch about to burst, a burp puff coming out of its drawstring"),
        (119, "a clay honey pot overflowing with thick orange honey dripping down its sides, a honey dipper"),
        (120, "a strand of thick orange thread lined with tiny sharp teeth along its length, coiled"),
        (121, "a stitched stomach-shaped cloth pouch, bulging, with little bones peeking out of its seam"),
        (122, "a huge snapping jawbone with big teeth and a napkin tied around it"),
        (24, "a giant gaping mouth-shaped sewing basket with rows of teeth and a swirling vortex sucking crumbs into it, orange glow"),
        (123, "a long feast table piled high with roast chicken, pies and cakes that never ends, plates stacked, a faint orange glow"),
    ],
    "lust": [
        (125, "a dressmaker pin with a pink heart-shaped head, small pulse lines"),
        (126, "a single deep rose pink rose petal with a dew drop, another falling petal"),
        (127, "a curl of pink thread unraveled from a sealed love letter with a heart wax seal"),
        (128, "a round button shaped like red puckered lips leaving a lipstick kiss mark"),
        (129, "a length of white lace ribbon tied in a loose bow with a pink heart charm at one end"),
        (130, "a tiny cupid arrow with a needle tip and a heart fletching, pink thread trailing"),
        (131, "two cloth dolls turned away from each other with a cracked pink heart between them"),
        (132, "a pink heart-shaped firework bursting into little hearts and sparks"),
        (133, "a small pink gramophone horn playing floating heart-shaped music notes"),
        (134, "a red thread tied in a ring around a tiny finger loop, the thread forming a heart"),
        (135, "a pink heart pierced by a long sewing needle, a drop of dark red falling from it"),
        (136, "an ornate rose pink masquerade mask with lace trim and a feather"),
        (137, "a gust of pink pollen and tiny heart-shaped petals blowing from a lily flower"),
        (29, "a heart-shaped padlock on a pink thread leash with a tiny bowed knight doll kneeling, rose glow"),
        (138, "a crown of rose pink hearts above a pair of glowing red lips blowing a kiss of heart sparkles, a faint pink glow"),
    ],
    "pride": [
        (140, "a gold-rimmed purple thimble standing proudly, polished shine"),
        (141, "a tall stiff starched purple collar with gold trim standing upright"),
        (142, "a shiny silver four-hole button trying hard to sparkle, star glints around it"),
        (143, "a curl of purple thread snips puffed up proudly in a show-off loop, a tiny gold sparkle"),
        (144, "a purple feather quill pen with a golden nib writing on a small scroll"),
        (32, "a small staircase of purple velvet steps leading up to a tiny golden throne"),
        (145, "a golden sewing needle threaded through a tiny jeweled crown"),
        (146, "a toppled small purple-and-gold throne lying on its side, cracked, a little dust puff"),
        (147, "a small golden carriage wheel with a purple pennant flag, golden sparkle trail"),
        (148, "a white-gloved hand pointing commandingly with a purple gem ring, a golden star at the fingertip"),
        (149, "a purple heraldic shield crest with a golden crown emblem on it"),
        (151, "two golden crowns stacked one on top of the other, a big one and a smaller one"),
        (152, "three ornate golden hand mirrors reflecting each other, purple reflections"),
        (34, "a tyrant's golden scepter topped with a purple orb and crown, beams of golden light"),
        (153, "a long flowing royal purple velvet cape with ermine trim and gold embroidery, a faint golden glow"),
    ],
}

AUG = [
    ("recharge", "RECHARGE SPEED: a yarn ball being wound fast on a little hand-crank winder, with circular motion arrows around it"),
    ("multishot", "NEEDLE SPLIT: one sewing needle splitting into three needles that fan forward from a single eye, short motion streaks"),
    ("threadWidth", "THREAD THICKNESS: a thick braided rope-like thread running beside a thin hair-like thread, the thick one much wider"),
    ("entryDesire", "LESS DESIRE ON ENTRY: a stitched rose-red heart with a downward arrow stitched on it, a small cooling droplet beside it"),
]


def grid(n):
    return (5, 3) if n <= 15 else (6, 3)


def sheet(sin):
    items = NEW[sin]
    cols, rows = grid(len(items))
    size = 210 if cols == 5 else 185
    lines = [f"({k + 1}) {d}" for k, (_, d) in enumerate(items)]
    return "\n".join([
        HEAD,
        f"Save path: art_src/raw/icons28_{sin}.png",
        "Size: landscape 1536x1024.",
        f"Create a game item icon sheet: exactly {len(items)} separate item icons in a {cols} columns x {rows} rows grid, each icon about {size}px, "
        "every icon centered in its own grid cell, fully separated with wide empty gaps (at least 55px), nothing touching, each with its own thick black outline, "
        f"three-quarter view, sewing-themed cursed trinkets of the sin of {SINS[sin]}. Read order left to right, top to bottom:",
        *lines,
        "The icons get more ornate and precious along the read order (the first ones are plain common trinkets, the last one is a legendary relic with a faint glow of the set color).",
        f"{STYLE}, muted dark palette (#16131B, #4A3D50 plus the set's accent color as the main color of each icon). Cute but eerie mood. "
        "Match the style, line weight and level of detail of the reference image exactly (an existing icon sheet from the same game).",
        BG[KEY.get(sin, "green")],
    ]) + "\n"


def aug_sheet():
    lines = [f"({k + 1}) {d}" for k, (_, d) in enumerate(AUG)]
    return "\n".join([
        HEAD,
        "Save path: art_src/raw/icons28_aug.png",
        "Size: landscape 1536x1024.",
        "Create a game icon sheet for character stat upgrades: exactly 4 separate square-ish icons in a 4 columns x 1 row grid (centered vertically), each icon about 260px, "
        "fully separated with wide empty gaps (at least 90px), nothing touching, each with its own thick black outline, front view, simple bold readable silhouettes:",
        *lines,
        f"{STYLE}, muted plum / dusty pink / grey-teal palette (#16131B, #4A3D50, #E89BB7, #8CC7BE). Cute but eerie mood. "
        "Match the style, line weight and simplicity of the reference image exactly (an existing stat icon sheet from the same game).",
        BG["green"],
    ]) + "\n"


def plan():
    """조각 번호 → 아이콘 이름 item28_<죄종>_<번호> (KEEP 도 옛 그림을 톤 보정한 사본, 옛 파일은 그대로)"""
    out = {}
    for idx, old in KEEP.items():
        out[idx] = f"item28_{old.split('_')[1]}_{idx}"
    for s, items in NEW.items():
        for idx, _ in items:
            out[idx] = f"item28_{s}_{idx}"
    return out


if __name__ == "__main__":
    for s in NEW:
        (P / f"icons28_{s}.txt").write_text(sheet(s), encoding="utf-8")
        print("wrote", f"icons28_{s}.txt", len(NEW[s]))
    (P / "icons28_aug.txt").write_text(aug_sheet(), encoding="utf-8")
    plan_out = {"pieces": {str(k): v for k, v in sorted(plan().items())},
                "augments": {k: f"aug28_{k}" for k, _ in AUG},
                "new": {s: [i for i, _ in v] for s, v in NEW.items()},
                "keep": {str(k): v for k, v in KEEP.items()},
                "key": {s: KEY.get(s, "green") for s in NEW}}
    (ROOT / "tools/data/icons28_plan.json").write_text(json.dumps(plan_out, ensure_ascii=False, indent=1), encoding="utf-8")
