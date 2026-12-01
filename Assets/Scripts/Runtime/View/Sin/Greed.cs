// 28차-greed: 탐욕 '금화 투척' 그리기. 시뮬레이션은 Sim/Sin/Greed.cs (동전 목록 = Combat.GreedState).
// 동전: 돌아가는 금화(드롭 금화 아이콘을 가로로 줄였다 늘림) + 금빛 꼬리 · 반짝이, 맞으면 '팅' 별 반짝임과 금가루,
// 튕김 궤적, 금화 비(하늘에서 떨어지는 큰 동전 + 바닥 고리), 회전하는 금화, 마이다스 금 조각상. 피해 숫자는 DamageEnemy 기존 방식.
// 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class GreedView : SinView
        {
            public override Element Element => Element.Greed;

            static readonly Color Gold = new(1f, .83f, .3f, 1);
            static readonly Color Pale = new(1f, .97f, .78f, 1);
            static readonly Color Deep = new(.86f, .55f, .12f, 1);

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                Combat.SinCtx c = v.sim;
                if (c == null || painter == null) return;
                Combat.GreedState s = c.RunState<Combat.GreedState>();
                float size = 19 + 2.2f * Mathf.Max(1, c.tier);   // 단계가 오를수록 동전도 조금 크게
                foreach (Combat.GreedCoin k in s.coins)
                {
                    if (k.mode == Combat.CoinMode.Wait) continue;
                    if (k.mode == Combat.CoinMode.Rain && k.delay > 0) { RainMark(v, k); continue; }
                    Vector2 ground = C(k.x, k.y);
                    Vector2 at = ground - new Vector2(0, k.z);
                    float fade = k.mode == Combat.CoinMode.Fallen ? Mathf.Clamp01(1 - k.age / .7f) : 1;
                    float sz = k.rain ? size * 1.5f : size;
                    // 그림자 (높이 뜰수록 작고 흐리게)
                    float sh = Mathf.Clamp01(1 - k.z / 300f);
                    painter.Ellipse(Layer.Ground, ground, 5 + 3 * sh, (5 + 3 * sh) * Space.Proj * .6f, Painter.Alpha(view.Pal.shadow, .45f * sh * fade));
                    // 꼬리: 지나온 자리를 금빛으로 잇고 끝에 반짝이
                    if (k.trail.Count > 1 && k.mode != Combat.CoinMode.Fallen)
                    {
                        for (int i = 1; i < k.trail.Count; i++)
                        {
                            Vector3 p0 = k.trail[i - 1], p1 = k.trail[i];
                            float u = i / (float)k.trail.Count;
                            painter.Line(Layer.Effects, C(p0.x, p0.y) - new Vector2(0, p0.z), C(p1.x, p1.y) - new Vector2(0, p1.z),
                                (k.rain ? 5 : 3.2f) * u, Painter.Alpha(Color.Lerp(Deep, Pale, u), .75f * u), additive: true);
                        }
                        Vector3 tail = k.trail[0];
                        float tw = .5f + .5f * Mathf.Sin(v.clock * 40 + k.seed * 20);
                        Star(v, C(tail.x, tail.y) - new Vector2(0, tail.z), 5 + 3 * tw, Painter.Alpha(Pale, .6f * tw), v.clock * 3 + k.seed);
                    }
                    // 금화: 가로로 줄었다 늘어나며 돈다 (떨어진 동전은 천천히)
                    float spinRate = k.mode == Combat.CoinMode.Fallen ? 4 : 22;
                    float spin = .18f + .82f * Mathf.Abs(Mathf.Cos(v.clock * spinRate + k.seed * 9));
                    if (view.softSprite != null)
                        painter.Sprite(Layer.Effects, view.softSprite, at, 0, sz * 2.4f, sz * 2.4f, Painter.Alpha(Gold, .42f * fade), additive: true);
                    if (view.goldIcon != null)
                        painter.Sprite(Layer.Effects, view.goldIcon, at, k.mode == Combat.CoinMode.Fallen ? 0 : Mathf.Sin(k.seed * 7) * .4f, sz * spin, sz, new Color(1, 1, 1, fade));
                    else painter.Ellipse(Layer.Effects, at, sz * .5f * spin, sz * .5f, Painter.Alpha(Gold, fade));
                    // 넓게 보일 때 반짝 (면이 정면일 때)
                    if (spin > .93f && k.mode != Combat.CoinMode.Fallen) Star(v, at + new Vector2(sz * .2f, -sz * .2f), sz * .9f, Painter.Alpha(Pale, .9f), k.seed * 3);
                }
                // 회전하는 금화
                int orbit = Mathf.RoundToInt(c.Arg("spinningCoins"));
                for (int i = 0; i < orbit; i++)
                {
                    Vector2 p = Combat.GreedOrbitPoint(v.r, s, i, orbit);
                    Vector2 ground = C(p.x, p.y);
                    float bob = 26 + Mathf.Sin(v.clock * 5 + i * 2) * 4;
                    Vector2 at = ground - new Vector2(0, bob);
                    painter.Ellipse(Layer.Ground, ground, 6, 6 * Space.Proj * .6f, Painter.Alpha(view.Pal.shadow, .35f));
                    // 돈 자리 따라 짧은 꼬리 (조금 전 각도)
                    for (int t = 1; t <= 4; t++)
                    {
                        Vector2 q = Combat.GreedOrbitPoint(v.r, s, i, orbit, -t * .09f);
                        Vector2 back = C(q.x, q.y) - new Vector2(0, bob);
                        painter.Ellipse(Layer.Effects, back, 4.5f - t * .8f, 4.5f - t * .8f, Painter.Alpha(Gold, .4f - t * .08f), additive: true);
                    }
                    float spin = .25f + .75f * Mathf.Abs(Mathf.Cos(v.clock * 9 + i));
                    if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, at, 0, size * 2.6f, size * 2.6f, Painter.Alpha(Gold, .45f), additive: true);
                    if (view.goldIcon != null) painter.Sprite(Layer.Effects, view.goldIcon, at, 0, size * 1.1f * spin, size * 1.1f, Color.white);
                }
            }

            // 금화 비가 떨어질 자리: 바닥에 금빛 고리가 먼저 좁혀 든다
            void RainMark(SinViewCtx v, Combat.GreedCoin k)
            {
                float u = Mathf.Clamp01(1 - k.delay / .6f);
                Vector2 g = C(k.x, k.y);
                float rx = 62 * (1.4f - .4f * u);
                v.view.painter.Ellipse(Layer.Ground, g, rx, rx * Space.Proj, Painter.Alpha(Gold, .35f * u), 1.5f, additive: true);
            }

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                if (painter == null) return;
                float age = 1 - fade;
                Vector2 ground = C(fx.x, fx.y);
                switch (fx.tag)
                {
                    case "ting":
                    {
                        // 팅: 짧은 별 반짝임 + 고리 + 금가루가 튀어 떨어짐
                        Vector2 at = ground - new Vector2(0, fx.size);
                        float big = fx.crit ? 1.7f : fx.rage ? 1.3f : 1;
                        float pop = Mathf.Sin(Mathf.PI * Mathf.Min(1, age * 2.2f));
                        Star(v, at, 30 * big * pop, Painter.Alpha(Pale, fade), fx.seed * 6);
                        Star(v, at, 16 * big * pop, Painter.Alpha(Color.white, fade), fx.seed * 6 + .78f);
                        float ring = 6 + 26 * big * age;
                        painter.Ellipse(Layer.Effects, at, ring, ring * .8f, Painter.Alpha(Gold, .7f * fade), 2, additive: true);
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, 46 * big, 46 * big, Painter.Alpha(Gold, .5f * fade * fade), additive: true);
                        Dust(v, at, fx.seed, fx.crit ? 9 : 6, 46 * big, age, fade);
                        break;
                    }
                    case "bounce":
                    {
                        // 튕김 궤적: 맞은 자리 → 다음 적, 점선 포물선이 흐려짐
                        Vector2 a = ground - new Vector2(0, fx.size), b = C(fx.toX, fx.toY) - new Vector2(0, 24);
                        Vector2 prev = a;
                        for (int i = 1; i <= 8; i++)
                        {
                            float u = i / 8f;
                            Vector2 p = Vector2.Lerp(a, b, u) - new Vector2(0, Mathf.Sin(Mathf.PI * u) * 22);
                            if (i % 2 == 1) painter.Line(Layer.Effects, prev, p, 2, Painter.Alpha(Gold, .55f * fade), additive: true);
                            prev = p;
                        }
                        break;
                    }
                    case "rainCall":
                    {
                        // 금화 비 부름: 화면 위에서 금빛이 번쩍
                        Vector2 sky = new(ground.x, ground.y - 340);
                        float w = 260 + 120 * age;
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, sky, 0, w * 1.6f, w * .7f, Painter.Alpha(Gold, .45f * Mathf.Sin(Mathf.PI * age)), additive: true);
                        for (int i = 0; i < 7; i++)
                        {
                            float x = sky.x + (i - 3) * 50 + Mathf.Sin(i * 3.1f) * 14;
                            Star(v, new Vector2(x, sky.y + Mathf.Sin(i * 1.7f) * 26), 12 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(age * 1.5f - i * .05f)), Painter.Alpha(Pale, .8f * fade), i);
                        }
                        break;
                    }
                    case "rainLand":
                    {
                        // 금화 비가 떨어진 자리: 바닥 고리가 퍼지고 금가루가 크게 튐
                        float rx = fx.size * (.5f + .7f * age);
                        painter.Ellipse(Layer.Ground, ground, rx, rx * Space.Proj, Painter.Alpha(Gold, .8f * fade), 3, additive: true);
                        painter.Ellipse(Layer.Ground, ground, rx * .7f, rx * .7f * Space.Proj, Painter.Alpha(Pale, .25f * fade), additive: true);
                        Dust(v, ground - new Vector2(0, 6), fx.x * .013f + fx.y * .007f, 10, 70, age, fade);
                        Star(v, ground - new Vector2(0, 10), 40 * Mathf.Sin(Mathf.PI * Mathf.Min(1, age * 2)), Painter.Alpha(Pale, fade), fx.x);
                        break;
                    }
                    case "halo":
                    {
                        // 황금 후광: 쓰러진 자리 위에 금빛 고리
                        Vector2 at = ground - new Vector2(0, fx.lift + 8 + 14 * age);
                        painter.Ellipse(Layer.Effects, at, 22, 7, Painter.Alpha(Gold, .9f * fade), 3, additive: true);
                        break;
                    }
                    case "statue":
                    {
                        // 마이다스: 금 조각상 (금빛으로 굳은 몸 모양) — 점점 밝아지다가 shatter 로 터진다
                        float h = Mathf.Max(30, fx.size);
                        float u = Mathf.Clamp01(age * 1.6f);
                        Vector2 mid = ground - new Vector2(0, h * .5f);
                        painter.Ellipse(Layer.Effects, mid, h * .32f, h * .5f, Painter.Alpha(Color.Lerp(Deep, Gold, u), .85f * fade));
                        painter.Ellipse(Layer.Effects, mid - new Vector2(h * .08f, h * .12f), h * .12f, h * .3f, Painter.Alpha(Pale, .6f * fade * u), additive: true);
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, mid, 0, h * 1.6f, h * 1.8f, Painter.Alpha(Gold, .5f * u * fade), additive: true);
                        break;
                    }
                    case "shatter":
                    {
                        Vector2 at = ground - new Vector2(0, fx.size * .5f);
                        float ring = 10 + 70 * age;
                        painter.Ellipse(Layer.Effects, at, ring, ring * .75f, Painter.Alpha(Pale, .9f * fade), 3, additive: true);
                        Star(v, at, 60 * Mathf.Sin(Mathf.PI * Mathf.Min(1, age * 2)), Painter.Alpha(Color.white, fade), fx.x);
                        Dust(v, at, fx.y * .01f, 14, 90, age, fade);
                        break;
                    }
                    case "magnet":
                    {
                        float ring = 22 * fade;
                        painter.Ellipse(Layer.Effects, ground - new Vector2(0, 6), ring, ring * .7f, Painter.Alpha(Gold, .7f * fade), 2, additive: true);
                        break;
                    }
                }
            }

            // 네 갈래 별 반짝임 (가로세로 가는 빛줄기)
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
