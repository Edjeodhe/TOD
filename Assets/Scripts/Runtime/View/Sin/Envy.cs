// 28차-envy: 시기 '독 번짐' 그리기. 시뮬레이션은 Sim/Sin/Envy.cs (방울 · 폭발 · 웅덩이 목록 = Combat.EnvyState).
// 적 머리 위 독 겹 방울(빈 칸은 어둡게, 꽉 차 가면 맥박), 옆 적에게 포물선으로 날아가는 독 방울(꼬리 · 그림자),
// 독 웅덩이, 독사 실 줄기, 질투의 가시 파편, 역병 안개, 질투의 폭발(초록 폭발 3번). 피해 숫자는 DamageEnemy 기존 방식.
// 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class EnvyView : SinView
        {
            public override Element Element => Element.Envy;

            static readonly Color Venom = new(.48f, .95f, .32f, 1);
            static readonly Color Pale = new(.86f, 1f, .62f, 1);
            static readonly Color Deep = new(.1f, .42f, .16f, 1);
            static readonly Color Bile = new(.62f, .82f, .12f, 1);
            static readonly Color Rim = new(.05f, .12f, .06f, 1);

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                Combat.SinCtx c = v.sim;
                if (c == null || painter == null || view.combat == null) return;
                Combat.EnvyState s = c.RunState<Combat.EnvyState>();
                int max = Mathf.Max(1, view.combat.EnvyMaxStacks(v.r));

                // 독 웅덩이 (바닥)
                foreach (Combat.EnvyPuddle p in s.puddles)
                {
                    float life = p.max > 0 ? p.time / p.max : 0;
                    float grow = Mathf.Clamp01((p.max - p.time) / .25f);
                    float fade = Mathf.Clamp01(life * 3);
                    Vector2 g = C(p.x, p.y);
                    float rx = 70 * (.5f + .5f * grow);
                    painter.Ellipse(Layer.Ground, g, rx, rx * Space.Proj, Painter.Alpha(Deep, .55f * fade));
                    painter.Ellipse(Layer.Ground, g, rx * .78f, rx * .78f * Space.Proj, Painter.Alpha(Venom, .28f * fade), additive: true);
                    painter.Ellipse(Layer.Ground, g, rx, rx * Space.Proj, Painter.Alpha(Venom, .5f * fade), 1.5f, additive: true);
                    for (int i = 0; i < 4; i++)   // 끓는 거품
                    {
                        float h = Hash(p.seed + i);
                        float u = Mathf.Repeat(v.clock * (.8f + h) + h * 3, 1);
                        Vector2 at = g + new Vector2((h - .5f) * rx * 1.3f, (Hash(p.seed + i + 7) - .5f) * rx * Space.Proj) - new Vector2(0, u * 10);
                        float sz = (2 + 3 * h) * (1 - u);
                        painter.Ellipse(Layer.Effects, at, sz, sz, Painter.Alpha(Pale, .7f * fade * (1 - u)), 1, additive: true);
                    }
                }

                // 역병 재봉틀: 박힌 바늘 자리 안개
                if (c.Has("plagueMachine") && view.softSprite != null)
                    foreach (Strand st in v.r.strands)
                    {
                        if (st.state != StrandState.Stuck || st.target == null || st.target.hp <= 0) continue;
                        Vector2 g = C(st.x, st.y);
                        for (int i = 0; i < 3; i++)
                        {
                            float a = v.clock * (.7f + .2f * i) + i * 2.1f;
                            Vector2 at = g + new Vector2(Mathf.Cos(a) * 34, Mathf.Sin(a) * 34 * Space.Proj - 14);
                            painter.Sprite(Layer.Effects, view.softSprite, at, 0, 120, 80, Painter.Alpha(Bile, .16f), additive: true);
                        }
                    }

                // 독사 실 줄기: 물결치는 초록 줄
                foreach (Combat.EnvyStream st in s.streams)
                {
                    float life = Mathf.Clamp01(st.time / .8f);
                    if (st.time > .8f) continue;   // 방울이 떠나기 전
                    Vector2 a = C(st.ax, st.ay) - new Vector2(0, 20), b = C(st.bx, st.by) - new Vector2(0, 20);
                    Vector2 n = (b - a).normalized; n = new Vector2(-n.y, n.x);
                    var pts = new Vector2[14];
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float u = i / (float)(pts.Length - 1);
                        pts[i] = Vector2.Lerp(a, b, u) + n * Mathf.Sin(u * 12 + v.clock * 18 + st.seed * 6) * 6 * Mathf.Sin(Mathf.PI * u);
                    }
                    painter.Line(Layer.Effects, pts, 9 * life, Painter.Alpha(Deep, .6f * life));
                    painter.Line(Layer.Effects, pts, 4.5f * life, Painter.Alpha(Venom, .9f * life), additive: true);
                }

                // 질투의 가시 파편
                foreach (Combat.EnvyShard sh in s.shards)
                {
                    Vector2 at = C(sh.x, sh.y) - new Vector2(0, 24);
                    Vector2 dir = new Vector2(sh.vx, sh.vy * Space.Proj).normalized;
                    painter.Line(Layer.Effects, at - dir * 22, at, 2, Painter.Alpha(Venom, .35f), additive: true);
                    painter.Blade(Layer.Effects, at - dir * 9, at + dir * 9, 3, Painter.Alpha(Pale, 1), true);
                }

                // 날아가는 독 방울
                float size = 9 + 1.6f * Mathf.Max(1, c.tier);
                foreach (Combat.EnvyDrop d in s.drops)
                {
                    if (d.delay > 0) continue;
                    Vector2 ground = C(d.x, d.y);
                    Vector2 at = ground - new Vector2(0, d.z);
                    float sh = Mathf.Clamp01(1 - d.z / 260f);
                    painter.Ellipse(Layer.Ground, ground, 4 + 3 * sh, (4 + 3 * sh) * Space.Proj * .7f, Painter.Alpha(view.Pal.shadow, .4f * sh));
                    for (int i = 1; i < d.trail.Count; i++)
                    {
                        Vector3 p0 = d.trail[i - 1], p1 = d.trail[i];
                        float u = i / (float)d.trail.Count;
                        painter.Line(Layer.Effects, C(p0.x, p0.y) - new Vector2(0, p0.z), C(p1.x, p1.y) - new Vector2(0, p1.z),
                            size * .9f * u, Painter.Alpha(Color.Lerp(Deep, Venom, u), .7f * u), additive: true);
                    }
                    Blob(v, at, size, d.seed, 1);
                }

                // 적 머리 위 독 겹: 방울이 줄지어 (7개 넘으면 두 줄), 꽉 차 가면 맥박
                foreach (Enemy e in v.r.enemies)
                {
                    if (e.hp <= 0 || e.poisonStacks <= 0) continue;
                    Pips(v, e, Mathf.Min(e.poisonStacks, max), max, c.Power);
                }
            }

            void Pips(SinViewCtx v, Enemy e, int n, int max, bool power)
            {
                Painter painter = v.view.painter;
                float h = v.view.combat.EnemyHeight(e);
                Vector2 top = C(e.x, e.y) - new Vector2(0, h + 18);
                int perRow = max > 7 ? Mathf.CeilToInt(max * .5f) : max;
                float gap = 8.5f;
                float near = (float)n / max;
                float pulse = power && near >= .75f ? .5f + .5f * Mathf.Sin(v.clock * (10 + 14 * near)) : 0;
                if (pulse > 0 && v.view.softSprite != null)
                    painter.Sprite(Layer.Effects, v.view.softSprite, top + new Vector2(0, -4), 0, perRow * gap + 30, 40, Painter.Alpha(Venom, .35f * pulse * near), additive: true);
                for (int i = 0; i < max; i++)
                {
                    int row = i / perRow, col = i % perRow;
                    int inRow = row == 0 ? Mathf.Min(perRow, max) : max - perRow;
                    Vector2 at = top + new Vector2((col - (inRow - 1) * .5f) * gap, -row * 9);
                    bool on = i < n;
                    painter.Ellipse(Layer.Effects, at, 3.6f, 4.2f, Painter.Alpha(Rim, on ? .85f : .45f));
                    if (!on) { painter.Ellipse(Layer.Effects, at, 2.4f, 3f, Painter.Alpha(Deep, .55f)); continue; }
                    painter.Ellipse(Layer.Effects, at + new Vector2(0, .3f), 2.8f, 3.3f, Color.Lerp(Venom, Pale, pulse * .6f));
                    painter.Ellipse(Layer.Effects, at + new Vector2(-.9f, -1.2f), .9f, 1.1f, Painter.Alpha(Color.white, .85f));
                }
            }

            // 독 방울 하나: 빛무리 + 진한 테두리 + 초록 알 + 하이라이트, 살짝 출렁
            static void Blob(SinViewCtx v, Vector2 at, float size, float seed, float alpha)
            {
                Painter painter = v.view.painter;
                float wob = Mathf.Sin(v.clock * 26 + seed * 30) * .12f;
                if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, size * 3.4f, size * 3.4f, Painter.Alpha(Venom, .45f * alpha), additive: true);
                painter.Ellipse(Layer.Effects, at, size * (1.08f + wob), size * (1.08f - wob), Painter.Alpha(Deep, alpha));
                painter.Ellipse(Layer.Effects, at, size * (.86f + wob), size * (.86f - wob), Painter.Alpha(Venom, alpha));
                painter.Ellipse(Layer.Effects, at + new Vector2(-size * .3f, -size * .32f), size * .28f, size * .22f, Painter.Alpha(Color.white, .9f * alpha));
            }

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                if (painter == null) return;
                float age = 1 - fade;
                Vector2 ground = C(fx.x, fx.y);
                switch (fx.tag)
                {
                    case "splash":
                    {
                        // 독 걸린 적이 쓰러짐: 독 방울이 사방으로 튀어 떨어짐 (단계가 오를수록 많이)
                        Vector2 at = ground - new Vector2(0, fx.size);
                        float ring = 12 + 70 * age;
                        painter.Ellipse(Layer.Effects, at, ring, ring * .7f, Painter.Alpha(Venom, .7f * fade), 3 * fade + 1, additive: true);
                        Drops(v, at, fx.seed, Mathf.Max(4, fx.pop), 90, age, fade, 5);
                        break;
                    }
                    case "land":
                    {
                        // 방울이 닿음: 초록 물보라 + 고리 (빗나가면 바닥에 퍼짐)
                        Vector2 at = ground - new Vector2(0, fx.size);
                        float pop = Mathf.Sin(Mathf.PI * Mathf.Min(1, age * 2.4f));
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, 70 * pop + 10, 70 * pop + 10, Painter.Alpha(Venom, .6f * fade), additive: true);
                        float ring = 8 + 40 * age;
                        painter.Ellipse(Layer.Effects, at, ring, ring * .75f, Painter.Alpha(Pale, .8f * fade), 2.5f, additive: true);
                        if (fx.rage) painter.Ellipse(Layer.Ground, ground, 30 * pop + 8, (30 * pop + 8) * Space.Proj, Painter.Alpha(Deep, .5f * fade));
                        Drops(v, at, fx.seed, 6, 44, age, fade, 3);
                        break;
                    }
                    case "pass":
                    {
                        // 지나치는 적 1겹 · 줄기 · 대쉬 · 나눠 가짐: 작은 초록 반짝임
                        Vector2 at = ground - new Vector2(0, fx.size);
                        float r = 6 + 22 * age;
                        painter.Ellipse(Layer.Effects, at, r, r * .8f, Painter.Alpha(Venom, .8f * fade), 2, additive: true);
                        Blob(v, at - new Vector2(0, 16 * age), 5 * fade + 1, fx.seed, fade);
                        break;
                    }
                    case "thorn":
                    {
                        Vector2 at = ground - new Vector2(0, fx.size);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = fx.seed * 6 + i * Mathf.PI * .5f;
                            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            painter.Line(Layer.Effects, at + d * 4, at + d * (8 + 16 * age), 2 * fade, Painter.Alpha(Pale, fade), additive: true);
                        }
                        break;
                    }
                    case "blastCall":
                    {
                        // 질투의 폭발 직전: 몸에서 초록 기운이 빨려 들었다가 터짐
                        Vector2 at = ground - new Vector2(0, fx.size * .5f);
                        float r = 90 * fade;
                        painter.Ellipse(Layer.Effects, at, r, r * .8f, Painter.Alpha(Venom, .6f * age), 3, additive: true);
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, 120 * age, 120 * age, Painter.Alpha(Bile, .5f * fade), additive: true);
                        break;
                    }
                    case "blast":
                    {
                        // 질투의 폭발 한 타: 바닥 고리 + 솟는 초록 버섯구름 + 독 방울 (뒤 타일수록 크게)
                        float big = 1 + .18f * fx.pop;
                        float radius = fx.size * big;
                        float pop = 1 - (1 - Mathf.Min(1, age * 2.2f)) * (1 - Mathf.Min(1, age * 2.2f));
                        painter.Ellipse(Layer.Ground, ground, radius * pop, radius * pop * Space.Proj, Painter.Alpha(Deep, .5f * fade));
                        painter.Ellipse(Layer.Ground, ground, radius * pop, radius * pop * Space.Proj, Painter.Alpha(Venom, .9f * fade), 4 * fade + 1, additive: true);
                        Vector2 at = ground - new Vector2(0, 30 + 40 * age);
                        if (v.view.softSprite != null)
                        {
                            painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, radius * 1.6f * pop, radius * 1.3f * pop, Painter.Alpha(Venom, .75f * fade), additive: true);
                            painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, radius * .8f * pop, radius * .7f * pop, Painter.Alpha(Pale, .8f * fade * fade), additive: true);
                        }
                        Drops(v, at, fx.seed, 8 + 2 * fx.pop, radius * .9f, age, fade, 6);
                        break;
                    }
                    case "steal":
                    {
                        // 질투의 여왕: 힘을 훔침 — 초록 빛이 위로 빠져나감
                        Vector2 at = ground - new Vector2(0, fx.size + 50 * age);
                        if (v.view.softSprite != null) painter.Sprite(Layer.Effects, v.view.softSprite, at, 0, 36, 36, Painter.Alpha(Pale, .8f * fade), additive: true);
                        painter.Line(Layer.Effects, at, at + new Vector2(0, 30 * age), 3 * fade, Painter.Alpha(Venom, fade), additive: true);
                        break;
                    }
                }
            }

            // 독 방울 n개가 씨앗으로 정한 방향으로 튀었다가 떨어짐
            static void Drops(SinViewCtx v, Vector2 at, float seed, int n, float reach, float age, float fade, float size)
            {
                for (int i = 0; i < n; i++)
                {
                    float h = Hash(seed + i);
                    float a = (i + h * .8f) / n * Mathf.PI * 2;
                    float d = reach * (.45f + .55f * h) * (1 - (1 - age) * (1 - age));
                    Vector2 p = at + new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * .6f - 40 * age + 120 * age * age);
                    float s = size * (.5f + .5f * h) * (.4f + .6f * fade);
                    v.view.painter.Ellipse(Layer.Effects, p, s, s * 1.15f, Painter.Alpha(i % 3 == 0 ? Pale : Venom, fade), additive: true);
                }
            }

            static float Hash(float x) => Mathf.Repeat(Mathf.Sin(x * 12.9898f) * 43758.5453f, 1);
        }
    }
}
