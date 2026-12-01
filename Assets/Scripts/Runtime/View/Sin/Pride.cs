// 28차-pride: 교만 '왕관 착용' 그리기. 시뮬레이션은 Sim/Sin/Pride.cs (Combat.PrideState).
// 주인공 머리 위 왕관(v.heroHead 에서 위로, Layer.Effects, 자세를 따라감): 쓰는 순간 위에서 내려앉으며 번쩍, 쓴 동안 은은한 금빛,
// 머리 위 후광 고리 모양 원호 = 남은 시간(1.5초 남으면 깜빡임), 벗겨질 때 위로 떠오르며 사라짐. 두 개의 왕관 = 작은 왕관.
// 금빛 별 투사체(빛무리 + 네 갈래 반짝 + 꼬리), 맞으면 별 반짝임, 대관식 충격파, 기절한 적 머리 위 도는 별, 자만 +1 글자.
// 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class PrideView : SinView
        {
            public override Element Element => Element.Pride;

            static readonly Color Gold = new(1f, .82f, .32f, 1);
            static readonly Color Pale = new(1f, .97f, .8f, 1);
            static readonly Color Deep = new(.8f, .5f, .12f, 1);
            static readonly Color Ink = new(.2f, .1f, .14f, 1);

            const float CrownLift = 40;        // 머리 뼈 원점에서 왕관 가운데까지 (캔버스 px, × heroSize). 머리카락 위에 얹히게
            const float CrownWidth = 38;       // 왕관 폭 (캔버스 px, × heroSize)
            const float DropTime = .22f;

            static Sprite crownCache;

            // 왕관 그림: 렌더러 칸 prideCrown(Assets/sprites/pride_crown.png, MCP 로 넣음)이 있으면 그것, 없으면 '왕관 핀' 조각 아이콘
            static Sprite Crown(SinViewCtx v)
            {
                if (v.view.prideCrown != null) return v.view.prideCrown;
                if (crownCache != null) return crownCache;
                foreach (PieceDef p in v.view.db.gear.pieces) if (p.trait == "crownPin") return crownCache = p.icon;
                return null;
            }

            static Vector2 CrownAt(SinViewCtx v, float lift = 0) => v.heroHead - new Vector2(0, (CrownLift + lift) * v.heroSize);

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                Combat.SinCtx c = v.sim;
                if (c == null || painter == null) return;
                Combat.PrideState s = c.RunState<Combat.PrideState>();
                DrawStunned(v);
                DrawCrown(v, c, s);
                DrawStars(v, c, s);
            }

            // ---------------------------------------------------------------- 왕관

            void DrawCrown(SinViewCtx v, Combat.SinCtx c, Combat.PrideState s)
            {
                Painter painter = v.view.painter;
                Sprite crown = Crown(v);
                float size = v.heroSize;
                bool small = s.crown <= 0 && s.small > 0;
                if (s.Worn)
                {
                    float w = CrownWidth * size * (small ? .72f : 1);
                    // 쓰는 순간: 위에서 떨어져 내려앉음(살짝 튐) → 번쩍
                    float u = Mathf.Clamp01(s.worn / DropTime);
                    float drop = (1 - u) * (1 - u) * 70 * size;
                    float squash = u >= 1 ? 1 + .12f * Mathf.Exp(-(s.worn - DropTime) * 14) * Mathf.Sin((s.worn - DropTime) * 40) : 1;
                    float bob = Mathf.Sin(v.clock * 3.2f) * 1.2f * size;
                    Vector2 at = CrownAt(v) - new Vector2(0, drop + bob);
                    float tilt = (v.heroFlip ? 1 : -1) * .08f;
                    // 은은한 빛 (맥동). 남은 시간이 짧으면 빠르게 깜빡
                    float left = small ? s.small : s.crown;
                    float blink = left < 1.5f ? .5f + .5f * Mathf.Abs(Mathf.Sin(v.clock * 10)) : 1;
                    float glow = (.28f + .1f * Mathf.Sin(v.clock * 4)) * blink * (1 + .25f * Mathf.Min(3, c.tier));
                    if (v.view.softSprite != null)
                        painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, w * 2.6f, w * 1.9f, Painter.Alpha(Gold, glow * u), additive: true);
                    if (crown != null)
                    {
                        float h = w * crown.rect.height / Mathf.Max(1, crown.rect.width);
                        painter.Sprite(Layer.Effects, crown, at, tilt, w * squash, h / squash, new Color(1, 1, 1, Mathf.Clamp01(u * 3)));
                    }
                    // 내려앉은 순간 번쩍 (흰 별 + 빛)
                    float flash = s.worn - DropTime;
                    if (flash >= 0 && flash < .3f)
                    {
                        float f = 1 - flash / .3f;
                        Star(v, at - new Vector2(0, w * .2f), w * (1.6f + 1.2f * (1 - f)), Painter.Alpha(Color.white, f), .4f);
                        Star(v, at - new Vector2(0, w * .2f), w * .9f, Painter.Alpha(Pale, f), 1.2f);
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, w * 3.4f, w * 3f, Painter.Alpha(Pale, .6f * f), additive: true);
                    }
                    // 왕관 둘레 반짝이 (단계가 오를수록 많이)
                    int sparks = 1 + Mathf.Max(1, c.tier);
                    for (int i = 0; i < sparks; i++)
                    {
                        float ph = v.clock * .9f + i / (float)sparks;
                        float t = Mathf.Repeat(ph, 1);
                        float a = i * 2.39f + Mathf.Floor(ph) * 1.7f;
                        Vector2 p = at + new Vector2(Mathf.Cos(a) * w * .62f, Mathf.Sin(a) * w * .32f - t * 10 * size);
                        Star(v, p, 9 * size * Mathf.Sin(Mathf.PI * t), Painter.Alpha(Pale, .85f * u), a);
                    }
                    // 남은 시간: 머리 위 후광 고리 모양 원호 (위에서부터 시계 방향으로 줄어듦)
                    float max = small ? s.smallMax : s.crownMax;
                    float frac = max > 0 ? Mathf.Clamp01(left / max) : 0;
                    Vector2 halo = at - new Vector2(0, w * .62f);
                    float rx = w * .5f, ry = w * .16f;
                    Arc(v, halo, rx, ry, 1, Painter.Alpha(Ink, .45f * u), 3.2f * size);
                    Arc(v, halo, rx, ry, frac, Painter.Alpha(Color.Lerp(Deep, Gold, frac), .95f * u * blink), 2.4f * size);
                    // 자만 쌓인 수
                    if (s.stacks > 0)
                        v.view.Text?.Label("+" + s.stacks + "%", at + new Vector2(w * .78f, -w * .05f), 12 * Mathf.Max(.8f, size), Gold, Ink, 3, 1, 0, false);
                }
                else if (s.off < .45f && crown != null)
                {
                    // 벗겨짐: 위로 떠오르며 흐려지고 금가루가 흩어짐
                    float u = s.off / .45f;
                    float w = CrownWidth * size;
                    Vector2 at = CrownAt(v, 26 * u);
                    float h = w * crown.rect.height / Mathf.Max(1, crown.rect.width);
                    painter.Sprite(Layer.Effects, crown, at, (v.heroFlip ? 1 : -1) * (.08f + .5f * u), w * (1 - .3f * u), h * (1 - .3f * u), new Color(1, 1, 1, 1 - u));
                    Dust(v, at, 3.1f, 7, 40 * size, u, 1 - u);
                }
                else if (s.stacks > 0 && c.On)
                {
                    // 왕관이 없을 때도 자만은 작게 보임
                    Vector2 at = CrownAt(v, -4);
                    v.view.Text?.Label("+" + s.stacks + "%", at + new Vector2(24 * size, 0), 11 * Mathf.Max(.8f, size), Painter.Alpha(Gold, .75f), Painter.Alpha(Ink, .75f), 3, 1, 0, false);
                }
            }

            // 기울어진 타원 원호 (frac = 0~1, 위 가운데에서 시작해 시계 방향)
            static readonly System.Collections.Generic.List<Vector2> arcPts = new();
            static void Arc(SinViewCtx v, Vector2 center, float rx, float ry, float frac, Color color, float width)
            {
                if (frac <= .01f) return;
                arcPts.Clear();
                int n = Mathf.Max(3, Mathf.CeilToInt(28 * frac));
                for (int i = 0; i <= n; i++)
                {
                    float a = -Mathf.PI / 2 + frac * Mathf.PI * 2 * i / n;
                    arcPts.Add(center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
                }
                v.view.painter.Line(Layer.Effects, arcPts, width, color, additive: true);
            }

            // 기절한 적: 머리 위를 도는 작은 금빛 별 셋
            void DrawStunned(SinViewCtx v)
            {
                foreach (Enemy e in v.r.enemies)
                {
                    if (e.hp <= 0 || e.stunTime <= 0 || e.sleepTime > 0) continue;
                    float h = e.height > 0 ? e.height : 60;
                    Vector2 top = C(e.x, e.y) - new Vector2(0, h + 10);
                    float fade = Mathf.Clamp01(e.stunTime * 4);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = v.clock * 5 + i * Mathf.PI * 2 / 3;
                        Vector2 p = top + new Vector2(Mathf.Cos(a) * 16, Mathf.Sin(a) * 5);
                        float front = Mathf.Sin(a) > 0 ? 1 : .55f;
                        Star(v, p, 10 * front, Painter.Alpha(Gold, fade * front), a);
                        v.view.painter.Ellipse(Layer.Effects, p, 2.2f, 2.2f, Painter.Alpha(Pale, fade * front), additive: true);
                    }
                }
            }

            // ---------------------------------------------------------------- 금빛 별

            void DrawStars(SinViewCtx v, Combat.SinCtx c, Combat.PrideState s)
            {
                Painter painter = v.view.painter;
                float size = 15 + 2.5f * Mathf.Max(1, c.tier);
                foreach (Combat.PrideStar k in s.stars)
                {
                    if (!k.flying || k.delay > 0) continue;
                    Vector2 ground = C(k.x, k.y);
                    Vector2 at = ground - new Vector2(0, k.z);
                    float sz = k.rain ? size * 1.4f : size;
                    float sh = Mathf.Clamp01(1 - k.z / 300f);
                    painter.Ellipse(Layer.Ground, ground, 4 + 3 * sh, (4 + 3 * sh) * Space.Proj * .6f, Painter.Alpha(v.view.Pal.shadow, .35f * sh));
                    // 꼬리
                    for (int i = 1; i < k.trail.Count; i++)
                    {
                        Vector3 p0 = k.trail[i - 1], p1 = k.trail[i];
                        float u = i / (float)k.trail.Count;
                        painter.Line(Layer.Effects, C(p0.x, p0.y) - new Vector2(0, p0.z), C(p1.x, p1.y) - new Vector2(0, p1.z),
                            (k.rain ? 6 : 4) * u, Painter.Alpha(Color.Lerp(Deep, Pale, u), .7f * u), additive: true);
                    }
                    if (v.view.softSprite != null)
                        painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, sz * 2.6f, sz * 2.6f, Painter.Alpha(Gold, .5f), additive: true);
                    float spin = v.clock * 9 + k.seed * 10;
                    Star(v, at, sz * 1.5f, Painter.Alpha(Gold, 1), spin);
                    Star(v, at, sz * 1.1f, Painter.Alpha(Pale, 1), spin + .78f);
                    painter.Ellipse(Layer.Effects, at, sz * .2f, sz * .2f, Color.white, additive: true);
                }
            }

            // ---------------------------------------------------------------- 이펙트

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                if (painter == null) return;
                float age = 1 - fade;
                Vector2 ground = C(fx.x, fx.y);
                Sprite soft = v.view.softSprite;
                switch (fx.tag)
                {
                    case "crownOn":
                    {
                        // 왕관이 씌워짐: 위에서 금빛 기둥이 머리로 내려오고 발밑 고리
                        Vector2 head = CrownAt(v);
                        Vector2 foot = v.heroFoot;
                        float beam = Mathf.Sin(Mathf.PI * Mathf.Min(1, age * 1.6f));
                        if (soft != null)
                        {
                            painter.Sprite(Layer.Effects, soft, head - new Vector2(0, 120), 0, 70 * beam, 300, Painter.Alpha(Gold, .45f * beam), additive: true);
                            painter.Sprite(Layer.Effects, soft, head - new Vector2(0, 120), 0, 26 * beam, 300, Painter.Alpha(Pale, .55f * beam), additive: true);
                        }
                        float rx = 30 + 70 * age;
                        painter.Ellipse(Layer.Ground, foot, rx, rx * Space.Proj, Painter.Alpha(Gold, .8f * fade), 2.5f, additive: true);
                        Dust(v, head, fx.x * .01f, 6 + 2 * (int)fx.size, 60, age, fade);
                        break;
                    }
                    case "shock":
                    {
                        // 대관식 충격파: 바닥에 두 겹 금빛 고리가 퍼지고 빛살이 사방으로
                        float u = 1 - (1 - age) * (1 - age);
                        float rx = fx.size * u;
                        painter.Ellipse(Layer.Ground, ground, rx, rx * Space.Proj, Painter.Alpha(Gold, .9f * fade), 6 * fade + 2, additive: true);
                        painter.Ellipse(Layer.Ground, ground, rx * .75f, rx * .75f * Space.Proj, Painter.Alpha(Pale, .6f * fade), 2, additive: true);
                        painter.Ellipse(Layer.Ground, ground, rx, rx * Space.Proj, Painter.Alpha(Gold, .15f * fade), additive: true);
                        for (int i = 0; i < 12; i++)
                        {
                            float a = i * Mathf.PI / 6 + .13f;
                            Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a) * Space.Proj);
                            painter.Line(Layer.Effects, ground + d * rx * .55f - new Vector2(0, 8), ground + d * rx * 1.05f - new Vector2(0, 8), 3 * fade, Painter.Alpha(Pale, .8f * fade), additive: true);
                        }
                        if (age < .3f) Star(v, CrownAt(v), 140 * (1 - age / .3f), Painter.Alpha(Color.white, 1 - age / .3f), .3f);
                        break;
                    }
                    case "scepter":
                    {
                        // 폭군의 홀: 화면 가득 금빛이 번쩍
                        if (soft != null) painter.Sprite(Layer.Effects, soft, ground - new Vector2(0, 80), 0, 1400, 900, Painter.Alpha(Gold, .28f * Mathf.Sin(Mathf.PI * age)), additive: true);
                        float rx = 60 + 600 * age;
                        painter.Ellipse(Layer.Ground, ground, rx, rx * Space.Proj, Painter.Alpha(Gold, .6f * fade), 4, additive: true);
                        break;
                    }
                    case "crownOff":
                        Dust(v, CrownAt(v, 10), fx.x * .02f, 6, 36, age, fade);
                        break;
                    case "twin":
                        Star(v, CrownAt(v), 50 * fade, Painter.Alpha(Pale, fade), 1);
                        break;
                    case "fall":
                    {
                        // 쓰러진 왕좌: 어두운 금빛 고리가 안으로 내려앉음
                        float rx = fx.size * (1.2f - .5f * age);
                        painter.Ellipse(Layer.Ground, ground, rx, rx * Space.Proj, Painter.Alpha(Deep, .8f * fade), 4, additive: true);
                        painter.Ellipse(Layer.Ground, ground, rx * .5f, rx * .5f * Space.Proj, Painter.Alpha(Deep, .2f * fade), additive: true);
                        break;
                    }
                    case "mirror":
                    {
                        // 거울의 방: 반짝이는 고리가 화면으로
                        float rx = 40 + 500 * age;
                        painter.Ellipse(Layer.Ground, ground, rx, rx * Space.Proj, Painter.Alpha(Pale, .7f * fade), 3, additive: true);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * Mathf.PI / 4;
                            Star(v, ground + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * rx * Space.Proj - 20), 22 * fade, Painter.Alpha(Pale, fade), a);
                        }
                        break;
                    }
                    case "twinkle":
                    {
                        // 별이 맞힘: 큰 반짝 + 고리 + 금가루
                        Vector2 at = ground - new Vector2(0, fx.size);
                        float big = fx.rage ? 1.4f : 1;
                        float pop = Mathf.Sin(Mathf.PI * Mathf.Min(1, age * 2.2f));
                        Star(v, at, 38 * big * pop, Painter.Alpha(Pale, fade), fx.seed * 6);
                        Star(v, at, 22 * big * pop, Painter.Alpha(Color.white, fade), fx.seed * 6 + .78f);
                        float ring = 6 + 24 * big * age;
                        painter.Ellipse(Layer.Effects, at, ring, ring * .8f, Painter.Alpha(Gold, .7f * fade), 2, additive: true);
                        if (soft != null) painter.Sprite(Layer.Effects, soft, at, 0, 44 * big, 44 * big, Painter.Alpha(Gold, .5f * fade * fade), additive: true);
                        Dust(v, at, fx.seed, 6, 40 * big, age, fade);
                        break;
                    }
                    case "vanity":
                    {
                        // 자만 +1: 쓰러진 적 위로 금빛 글자가 떠오름
                        Vector2 at = ground - new Vector2(0, fx.lift + 18 + 26 * age);
                        float pop = Mathf.Min(1, age * 6);
                        v.view.Text?.Label("자만 +1", at, 15, Painter.Alpha(Gold, fade), Painter.Alpha(Ink, fade), 3, pop, 0, false);
                        break;
                    }
                    case "extend":
                    {
                        Vector2 at = CrownAt(v, 34 + 16 * age);
                        v.view.Text?.Label("+" + fx.size.ToString("0.#") + "초", at, 13, Painter.Alpha(Pale, fade), Painter.Alpha(Ink, fade), 3, Mathf.Min(1, age * 6), 0, false);
                        break;
                    }
                }
            }

            // 네 갈래 별 반짝임
            static void Star(SinViewCtx v, Vector2 at, float size, Color color, float angle)
            {
                if (size <= .5f) return;
                Painter painter = v.view.painter;
                float a = angle * .3f;
                Vector2 d1 = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size * .5f;
                Vector2 d2 = new Vector2(-d1.y, d1.x) * .7f;
                painter.Line(Layer.Effects, at - d1, at + d1, Mathf.Max(1, size * .09f), color, additive: true);
                painter.Line(Layer.Effects, at - d2, at + d2, Mathf.Max(1, size * .07f), color, additive: true);
            }

            // 금가루: 씨앗으로 정한 방향으로 튀었다가 떨어짐
            static void Dust(SinViewCtx v, Vector2 at, float seed, int n, float reach, float age, float fade)
            {
                Painter painter = v.view.painter;
                for (int i = 0; i < n; i++)
                {
                    float h = Mathf.Repeat(Mathf.Sin((seed + i) * 12.9898f) * 43758.5453f, 1);
                    float a = (i + h * .8f) / n * Mathf.PI * 2;
                    float d = reach * (.45f + .55f * h) * (1 - (1 - age) * (1 - age));
                    Vector2 p = at + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * .6f - 30 * age + 80 * age * age);
                    float s = (2.2f + 1.6f * h) * (.4f + .6f * fade);
                    painter.Ellipse(Layer.Effects, p, s, s, Painter.Alpha(i % 3 == 0 ? Pale : Gold, fade), additive: true);
                }
            }
        }
    }
}
