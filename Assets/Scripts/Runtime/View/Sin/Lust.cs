// 28차-lust: 색욕 '매혹 반역' 그리기. 시뮬레이션은 Sim/Sin/Lust.cs (하트 · 폭죽 · 고리 목록 = Combat.LustState, 적마다 Combat.LustFoe).
// 매혹된 적: 분홍 윤곽(적 파츠를 분홍으로 조금 크게 몸 뒤에) + 발밑 분홍 빛 + 머리 위 뛰는 하트와 남은 시간 고리(사랑의 노예는 금테 두 겹).
// 분홍 휘두름(타 번호마다 크고 좌우 번갈아), 맞은 자리 분홍 별, 하트 터짐 · 날아가는 하트(꼬리 · 그림자) · 하트 폭죽(하트가 사방으로),
// 사랑의 행렬 고리(하트가 고리를 따라 돎), 붉은 실 반지 실(주인공 손 → 매혹된 적, 늘어진 붉은 실), 얽힌 연인의 실(꼬인 두 가닥), 꽃가루 표식.
// 29차 보스: 하트 겹이 쌓이는 동안 머리 위 작은 하트 칸(찬 칸 분홍 · 빈 칸 어두운 와인), 넋 놓으면 머리 위 큰 하트 왕관(뛰는 큰 하트 +
// 둘레를 도는 작은 하트 다섯 + 남은 시간 고리) + 분홍 윤곽. 그동안 화면 가장자리 옅은 분홍 테두리는 PostFX(_TOD_Love, Combat.LustBossGlow).
// 새 그림 파일은 안 씀 (하트 = 기존 체력 하트 heartSprite, 빛 = softSprite).
using System.Collections.Generic;
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class LustView : SinView
        {
            public override Element Element => Element.Lust;

            static readonly Color Pink = new(1f, .42f, .72f, 1);
            static readonly Color Blush = new(1f, .74f, .88f, 1);
            static readonly Color Rose = new(.86f, .1f, .38f, 1);
            static readonly Color Wine = new(.36f, .02f, .16f, 1);
            static readonly Color Gold = new(1f, .82f, .38f, 1);
            static readonly Color Thread = new(.9f, .08f, .16f, 1);

            readonly HashSet<Fx> burst = new();

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                Combat.SinCtx c = v.sim;
                if (c == null || painter == null || view.combat == null) return;
                Combat.LustState s = c.RunState<Combat.LustState>();
                RunState r = v.r;

                // 사랑의 행렬: 매혹된 적을 잇는 하트 고리 (허리 높이), 고리를 따라 도는 하트
                if (s.ring.Count >= 2)
                {
                    int n = s.ring.Count;
                    var pts = new Vector2[n + 1];
                    for (int i = 0; i <= n; i++) { Enemy e = s.ring[i % n]; pts[i] = C(e) - new Vector2(0, view.combat.EnemyHeight(e) * .45f); }
                    float beat = .5f + .5f * Mathf.Sin(v.clock * 7);
                    painter.Line(Layer.Effects, pts, 16 + 4 * beat, Painter.Alpha(Rose, .28f), additive: true);
                    painter.Line(Layer.Effects, pts, 6, Painter.Alpha(Pink, .9f), additive: true);
                    painter.Line(Layer.Effects, pts, 2, Painter.Alpha(Blush, .9f), additive: true);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 a = pts[i], b = pts[i + 1];
                        for (int j = 0; j < 3; j++)
                        {
                            float u = Mathf.Repeat(v.clock * .9f + j / 3f + i * .17f, 1);
                            Heart(v, Vector2.Lerp(a, b, u) + new Vector2(0, Mathf.Sin(u * Mathf.PI * 2 + v.clock * 5) * 3), 13 + 3 * beat, Pink, 1);
                        }
                        if (view.softSprite != null)
                            painter.Sprite(Layer.Ground, view.softSprite, C(s.ring[i]), 0, 120, 120 * Space.Proj, Painter.Alpha(Pink, .3f), additive: true);
                    }
                }

                // 붉은 실 반지: 주인공 손 → 매혹된 적, 늘어진 붉은 실 + 가운데 매듭 하트
                if (c.Has("redThreadRing"))
                {
                    Vector2 hand = v.heroFoot - new Vector2(0, 38 * v.heroSize);
                    foreach (Enemy e in s.charmed)
                    {
                        Vector2 end = C(e) - new Vector2(0, view.combat.EnemyHeight(e) * .45f);
                        var pts = new Vector2[16];
                        for (int i = 0; i < pts.Length; i++)
                        {
                            float u = i / (float)(pts.Length - 1);
                            float sag = Mathf.Sin(Mathf.PI * u) * (18 + 4 * Mathf.Sin(v.clock * 3 + e.x * .01f));
                            pts[i] = Vector2.Lerp(hand, end, u) + new Vector2(0, sag);
                        }
                        painter.Line(Layer.Effects, pts, 7, Painter.Alpha(Thread, .28f), additive: true);
                        painter.Line(Layer.Effects, pts, 2.6f, Painter.Alpha(Thread, 1));
                        Heart(v, pts[pts.Length / 2] + new Vector2(0, 4), 12, Thread, 1);
                    }
                }

                // 얽힌 연인의 실: 두 적 사이 꼬인 두 가닥
                if (s.loverA != null && s.loverB != null && s.loverA.hp > 0 && s.loverB.hp > 0)
                {
                    Vector2 a = C(s.loverA) - new Vector2(0, view.combat.EnemyHeight(s.loverA) * .55f);
                    Vector2 b = C(s.loverB) - new Vector2(0, view.combat.EnemyHeight(s.loverB) * .55f);
                    Vector2 nrm = (b - a).normalized; nrm = new Vector2(-nrm.y, nrm.x);
                    for (int strand = 0; strand < 2; strand++)
                    {
                        var pts = new Vector2[18];
                        for (int i = 0; i < pts.Length; i++)
                        {
                            float u = i / (float)(pts.Length - 1);
                            pts[i] = Vector2.Lerp(a, b, u) + nrm * Mathf.Sin(u * 14 + v.clock * 6 + strand * Mathf.PI) * 6 * Mathf.Sin(Mathf.PI * u);
                        }
                        painter.Line(Layer.Effects, pts, 3, Painter.Alpha(strand == 0 ? Pink : Rose, .95f), additive: strand == 0);
                    }
                }

                // 매혹된 적 · 질투로 쫓는 적 · 꽃가루 표식 · 보스 하트 겹 · 넋 놓은 보스
                foreach (Enemy e in r.enemies)
                {
                    if (e.hp <= 0) continue;
                    Combat.LustFoe f = c.EnemyStateOrNull<Combat.LustFoe>(e);
                    if (f == null) continue;
                    float h = view.combat.EnemyHeight(e);
                    if (e.IsBoss || e.brain != null)
                    {
                        if (e.dazeTime > 0 && f.dazeMax > 0) Crown(v, e, f, h);
                        else if (f.hearts > 0) Pips(v, e, f, h, Mathf.RoundToInt(c.Value(6)));
                        continue;
                    }
                    if (f.charm > 0) Charmed(v, e, f, h);
                    else if (f.taunt > 0) Heart(v, C(e) - new Vector2(0, h + 20 + Mathf.Sin(v.clock * 12) * 2), 13, Wine, 1);
                    if (f.mark > 0 && f.charm <= 0)
                    {
                        float bob = Mathf.Sin(v.clock * 4 + e.x) * 3;
                        Heart(v, C(e) - new Vector2(0, h + 18 + bob), 11, Painter.Alpha(Blush, .55f + .25f * Mathf.Sin(v.clock * 6)), 1);
                    }
                }

                // 날아가는 하트
                foreach (Combat.LustHeart k in s.hearts)
                {
                    if (k.delay > 0) continue;
                    Vector2 ground = C(k.x, k.y);
                    Vector2 at = ground - new Vector2(0, k.z);
                    float size = k.kind == 1 ? 18 : 22 + 2 * Mathf.Max(1, c.tier);
                    float sh = Mathf.Clamp01(1 - k.z / 240f);
                    painter.Ellipse(Layer.Ground, ground, 4 + 3 * sh, (4 + 3 * sh) * Space.Proj * .7f, Painter.Alpha(view.Pal.shadow, .35f * sh));
                    for (int i = 1; i < k.trail.Count; i++)
                    {
                        Vector3 p0 = k.trail[i - 1], p1 = k.trail[i];
                        float u = i / (float)k.trail.Count;
                        painter.Line(Layer.Effects, C(p0.x, p0.y) - new Vector2(0, p0.z), C(p1.x, p1.y) - new Vector2(0, p1.z),
                            size * .55f * u, Painter.Alpha(Color.Lerp(Rose, Pink, u), .6f * u), additive: true);
                    }
                    float spin = Mathf.Sin(v.clock * 14 + k.seed * 9) * .25f;
                    Heart(v, at, size * (1 + .12f * Mathf.Sin(v.clock * 18)), k.kind == 1 ? Rose : Pink, 1, spin, true);
                }
            }

            // 매혹된 적: 분홍 윤곽 + 발밑 빛 + 머리 위 하트 + 남은 시간 고리
            void Charmed(SinViewCtx v, Enemy e, Combat.LustFoe f, float h)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                float beat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(v.clock * 8 + e.x * .03f)), 6);
                Outline(v, e, h, beat);
                if (view.softSprite != null)
                    painter.Sprite(Layer.Ground, view.softSprite, C(e), 0, e.radius * 4.2f, e.radius * 4.2f * Space.Proj, Painter.Alpha(Pink, .34f + .12f * beat), additive: true);
                Vector2 head = C(e) - new Vector2(0, h + 22 + Mathf.Sin(v.clock * 3 + e.y) * 2.5f);
                float size = (f.slave ? 26 : 20) * (1 + .22f * beat);
                if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, head, 0, size * 2.4f, size * 2.4f, Painter.Alpha(Pink, .4f + .3f * beat), additive: true);
                Heart(v, head, size, f.heart ? Blush : Pink, 1, 0, true);
                // 남은 시간 고리 (사랑의 노예는 금테)
                float left = f.slave ? 1 : f.charmMax > 0 ? Mathf.Clamp01(f.charm / f.charmMax) : 0;
                int seg = Mathf.Max(2, Mathf.CeilToInt(24 * left));
                var pts = new Vector2[seg + 1];
                float rr = size * .85f;
                for (int i = 0; i <= seg; i++)
                {
                    float a = -Mathf.PI / 2 + Mathf.PI * 2 * left * i / seg;
                    pts[i] = head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                }
                painter.Line(Layer.Effects, pts, 2.2f, Painter.Alpha(f.slave ? Gold : Blush, .9f), additive: true);
                if (f.slave) painter.Ellipse(Layer.Effects, head, rr + 5, rr + 5, Painter.Alpha(Gold, .7f), 1.5f, additive: true);
                if (v.dt > 0 && Rand() < v.dt * 5)
                    view.particles.Emit(ParticleKind.Glint, C(e) + new Vector2((Rand() - .5f) * e.radius * 2, -Rand() * h), new Vector2(0, -30), .8f, Blush, 1.6f);
            }

            // 보스 하트 겹: 머리 위 한 줄 작은 하트 칸 (찬 칸 분홍, 빈 칸 어두운 와인). 방금 찬 칸은 톡 튐
            void Pips(SinViewCtx v, Enemy e, Combat.LustFoe f, float h, int need)
            {
                if (need <= 0) return;
                int have = Mathf.Min(f.hearts, need);
                float gap = 20;
                Vector2 head = C(e) - new Vector2(0, h + 24 + Mathf.Sin(v.clock * 3) * 2);
                float x0 = -(need - 1) * gap * .5f;
                float pop = Mathf.Clamp01(f.heartPop / .3f);
                for (int i = 0; i < need; i++)
                {
                    Vector2 at = head + new Vector2(x0 + i * gap, 0);
                    bool full = i < have;
                    bool fresh = full && i == have - 1 && pop > 0;
                    float size = full ? 15 * (1 + (fresh ? .45f * pop : 0)) : 12;
                    if (full) Heart(v, at, size, Pink, 1, 0, fresh);
                    else { Heart(v, at, size + 4, Blush, .75f); Heart(v, at, size, Wine, 1); }   // 빈 칸: 연분홍 테 + 어두운 와인 속 (색욕 층 안개 위에서도 보이게)
                }
                // 한 겹 남았으면 칸 줄 전체가 두근거림
                if (have >= need - 1 && v.view.softSprite != null)
                {
                    float beat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(v.clock * 9)), 4);
                    v.view.painter.Sprite(Layer.Effects, v.view.softSprite, head, 0, need * gap + 40, 46, Painter.Alpha(Pink, .18f + .22f * beat), additive: true);
                }
            }

            // 넋 놓은 보스: 분홍 윤곽 + 머리 위 크게 뛰는 하트 왕관(둘레를 도는 작은 하트 다섯) + 남은 시간 고리
            void Crown(SinViewCtx v, Enemy e, Combat.LustFoe f, float h)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                float beat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(v.clock * 6)), 5);
                Outline(v, e, h, beat);
                if (view.softSprite != null)
                    painter.Sprite(Layer.Ground, view.softSprite, C(e), 0, e.radius * 5f, e.radius * 5f * Space.Proj, Painter.Alpha(Pink, .4f + .15f * beat), additive: true);
                float rise = Mathf.Clamp01((f.dazeMax - e.dazeTime) / .25f);
                Vector2 head = C(e) - new Vector2(0, h + 22 + 10 * (1 - rise) + Mathf.Sin(v.clock * 2.5f) * 4);
                float size = (50 + 4 * Mathf.Max(1, v.sim != null ? v.sim.tier : 1)) * (1 + .2f * beat) * Mathf.Lerp(.4f, 1, EaseOut(rise));
                if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, head, 0, size * 3.2f, size * 2.6f, Painter.Alpha(Pink, .45f + .3f * beat), additive: true);
                // 왕관 고리: 큰 하트 둘레 납작한 원을 따라 작은 하트 다섯이 돎 (뒤쪽은 큰 하트 뒤에 어둡고 작게)
                float rx = size * .95f, ry = size * .32f;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float a = v.clock * 2.2f + i * Mathf.PI * 2 / 5;
                        bool front = Mathf.Sin(a) > 0;
                        if (front != (pass == 1)) continue;
                        Vector2 p = head + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry - size * .05f);
                        Heart(v, p, size * (front ? .34f : .24f), front ? Blush : Rose, front ? 1 : .7f, Mathf.Cos(a) * .3f, front);
                    }
                    if (pass == 0) Heart(v, head, size, Pink, 1, Mathf.Sin(v.clock * 3) * .08f, true);
                }
                // 남은 시간 고리
                float left = Mathf.Clamp01(e.dazeTime / f.dazeMax);
                int seg = Mathf.Max(2, Mathf.CeilToInt(32 * left));
                var pts = new Vector2[seg + 1];
                float rr = size * .78f;
                for (int i = 0; i <= seg; i++)
                {
                    float a = -Mathf.PI / 2 + Mathf.PI * 2 * left * i / seg;
                    pts[i] = head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                }
                painter.Line(Layer.Effects, pts, 3, Painter.Alpha(Gold, .9f), additive: true);
                if (v.dt > 0 && Rand() < v.dt * 10)
                {
                    Vector2 from = C(e) + new Vector2((Rand() - .5f) * e.radius * 2.4f, -Rand() * h);
                    view.particles.Emit(ParticleKind.Glint, from, new Vector2((Rand() - .5f) * 20, -40 - Rand() * 30), 1f, Rand() < .5f ? Pink : Blush, 2.2f);
                }
            }

            // 적 파츠를 분홍으로 조금 크게 몸 뒤(바닥 층)에 그려 윤곽처럼
            void Outline(SinViewCtx v, Enemy e, float h, float beat)
            {
                ArenaRenderer view = v.view;
                if (!view.enemyViews.TryGetValue(e, out EnemyView ev) || ev == null) return;
                List<EnemyPart> parts = ev.Snapshot();
                if (parts.Count == 0) return;
                Vector3 root = ev.transform.position;
                Vector2 foot = new(root.x * Space.Ppu, -root.y * Space.Ppu);
                Vector2 center = foot - new Vector2(0, h * .5f);
                // 바깥 빛 한 겹(가산) + 또렷한 윤곽 한 겹. 파츠마다 그 파츠 가운데 기준으로도 조금 키워 틈이 덜 생기게
                foreach (float k in new[] { 1.24f + .04f * beat, 1.12f + .03f * beat })
                {
                    bool glow = k > 1.2f;
                    foreach (EnemyPart part in parts)
                    {
                        Vector2 at = center + (foot + part.at - center) * k;
                        float grow = k * (glow ? 1.06f : 1.04f);
                        SpriteRenderer sr = view.painter.Sprite(Layer.Ground, part.sprite, at, part.angle, part.w * grow, part.h * grow,
                            new Color(1, 1, 1, glow ? .4f + .2f * beat : 1), additive: glow);
                        view.painter.Style(sr, fill: glow ? Pink : Color.Lerp(Pink, Blush, beat), fillAmount: 1);
                    }
                }
            }

            // 하트 한 개 (heartSprite 를 색으로, 없으면 빛 두 개)
            void Heart(SinViewCtx v, Vector2 at, float size, Color color, float alpha, float angle = 0, bool glow = false)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                if (glow && view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, at, 0, size * 1.9f, size * 1.9f, Painter.Alpha(color, .35f * alpha), additive: true);
                if (view.heartSprite != null)
                {
                    SpriteRenderer sr = painter.Sprite(Layer.Effects, view.heartSprite, at, angle, size, size, Painter.Alpha(Color.white, alpha * color.a));
                    painter.Style(sr, fill: new Color(color.r, color.g, color.b, 1), fillAmount: .8f);
                }
                else
                {
                    painter.Ellipse(Layer.Effects, at + new Vector2(-size * .2f, -size * .1f), size * .28f, size * .28f, Painter.Alpha(color, alpha));
                    painter.Ellipse(Layer.Effects, at + new Vector2(size * .2f, -size * .1f), size * .28f, size * .28f, Painter.Alpha(color, alpha));
                    painter.Blade(Layer.Effects, at + new Vector2(0, -size * .05f), at + new Vector2(0, size * .45f), size * .38f, Painter.Alpha(color, alpha), false);
                }
            }

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                float age = 1 - fade;
                bool first = burst.Add(fx);
                if (burst.Count > 256) burst.RemoveWhere(f => f.time <= 0);
                Vector2 at = view.FxAt(fx);
                switch (fx.tag)
                {
                    case "charm":
                    {
                        // 머리 위로 큰 하트가 튀어 오르며 고리가 퍼지고, 작은 하트 가루
                        Vector2 head = at - new Vector2(0, fx.size + 22);
                        float pop = age < .25f ? age / .25f : 1;
                        float big = Mathf.Lerp(0, 44 + 4 * fx.pop, EaseOut(pop)) * (age > .6f ? fade / .4f : 1);
                        Heart(v, head - new Vector2(0, 14 * age), big, fx.rage ? Blush : Pink, Mathf.Clamp01(fade * 1.6f), 0, true);
                        painter.Ellipse(Layer.Effects, head, 18 + 70 * age, 18 + 70 * age, Painter.Alpha(Pink, .8f * fade), 3 * fade + .5f, additive: true);
                        if (view.softSprite != null)
                            painter.Sprite(Layer.Effects, view.softSprite, at - new Vector2(0, fx.size * .5f), 0, 90 + fx.size, 90 + fx.size, Painter.Alpha(Pink, .5f * fade), additive: true);
                        if (first)
                            for (int i = 0; i < 8 + 2 * fx.pop; i++)
                            {
                                float a = Rand() * Mathf.PI * 2;
                                view.particles.Emit(ParticleKind.Glint, head, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .8f - .4f) * (90 + Rand() * 120), .6f, Rand() < .5f ? Pink : Blush, 2.2f);
                            }
                        break;
                    }
                    case "bossCharm":
                    {
                        // 보스 넋 놓음 순간: 하트가 크게 터지며 분홍 고리 두 겹이 퍼지고 하트 가루가 쏟아짐
                        Vector2 mid = at - new Vector2(0, fx.size * .6f);
                        float rr = 30 + 220 * EaseOut(age);
                        painter.Ellipse(Layer.Effects, mid, rr, rr * .8f, Painter.Alpha(Pink, .9f * fade), 6 * fade + .5f, additive: true);
                        painter.Ellipse(Layer.Effects, mid, rr * .6f, rr * .48f, Painter.Alpha(Blush, .8f * fade), 3 * fade + .5f, additive: true);
                        painter.Ellipse(Layer.Ground, at, rr, rr * Space.Proj, Painter.Alpha(Rose, .5f * fade), 4 * fade + .5f, additive: true);
                        if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, mid, 0, 260 * fade + 40, 260 * fade + 40, Painter.Alpha(Blush, .7f * fade), additive: true);
                        if (age < .3f) Heart(v, mid, 70 + 90 * age, Pink, 1 - age / .3f, 0, true);
                        if (first)
                            for (int i = 0; i < 26; i++)
                            {
                                float a = i * Mathf.PI * 2 / 26 + Rand() * .2f;
                                view.particles.Emit(ParticleKind.Glint, mid, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .8f) * (240 + Rand() * 160), .7f, Rand() < .5f ? Pink : Blush, 3f);
                            }
                        break;
                    }
                    case "swing":
                    {
                        // 분홍 휘두름: 반원 칼날 (번째마다 크고 좌우 번갈아)
                        Vector2 c0 = at - new Vector2(0, float.IsNaN(fx.lift) ? 0 : fx.lift);
                        int idx = fx.pop;
                        float reach = fx.size * (1 + .16f * idx);
                        float sweep = EaseOut(Mathf.Clamp01(age / .55f));
                        float dir = Mathf.Atan2(Mathf.Sin(fx.angle) * Space.Proj, Mathf.Cos(fx.angle));
                        float from = dir - 1.25f * fx.side, to = dir + 1.25f * fx.side;
                        Color col = fx.rage ? Wine : Pink;
                        for (int layer = 0; layer < 3; layer++)
                        {
                            int seg = 12;
                            var pts = new Vector2[seg + 1];
                            float rr = reach * (1 - .12f * layer);
                            for (int i = 0; i <= seg; i++)
                            {
                                float u = i / (float)seg * sweep;
                                float a = Mathf.Lerp(from, to, u);
                                pts[i] = c0 + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .8f) * rr;
                            }
                            float w = (layer == 0 ? 16 : layer == 1 ? 8 : 3) * (1 + .2f * idx) * fade;
                            painter.Line(Layer.Effects, pts, w, Painter.Alpha(layer == 2 ? Blush : layer == 1 ? col : Rose, (layer == 0 ? .35f : .95f) * fade), additive: true);
                        }
                        if (first)
                        {
                            Vector2 tip = c0 + new Vector2(Mathf.Cos(dir), Mathf.Sin(dir) * .8f) * reach;
                            for (int i = 0; i < 3 + 2 * idx; i++)
                                view.particles.Emit(ParticleKind.Spark, tip, new Vector2(Mathf.Cos(dir + (Rand() - .5f) * 1.6f), Mathf.Sin(dir + (Rand() - .5f) * 1.6f)) * (160 + Rand() * 200), .3f, Rand() < .5f ? Pink : Blush, 2);
                        }
                        break;
                    }
                    case "smack":
                    {
                        Vector2 mid = at - new Vector2(0, fx.size * .5f);
                        float rr = (16 + 6 * fx.pop) * (1 + age);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * Mathf.PI / 2 + .4f;
                            painter.Blade(Layer.Effects, mid, mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr * 1.6f, 3.5f * fade, Painter.Alpha(Blush, fade), true);
                        }
                        painter.Ellipse(Layer.Effects, mid, rr, rr, Painter.Alpha(Pink, .8f * fade), 2, additive: true);
                        break;
                    }
                    case "release":
                    {
                        // 매혹이 풀림: 하트가 갈라져 떨어지고 고리가 오므라듦
                        Vector2 head = at - new Vector2(0, fx.size + 22);
                        float split = 10 * age;
                        float fall = 30 * age * age;
                        Heart(v, head + new Vector2(-split, fall), 18, Painter.Alpha(Wine, 1), fade, -.4f * age);
                        Heart(v, head + new Vector2(split, fall + 4), 18, Painter.Alpha(Wine, 1), fade, .4f * age);
                        painter.Ellipse(Layer.Effects, at - new Vector2(0, fx.size * .5f), 60 * fade + 10, 60 * fade + 10, Painter.Alpha(Pink, .6f * fade), 2, additive: true);
                        break;
                    }
                    case "heartBurst":
                    {
                        Vector2 mid = at - new Vector2(0, fx.size * .6f);
                        float rr = 20 + 140 * EaseOut(age);
                        painter.Ellipse(Layer.Effects, mid, rr, rr * .8f, Painter.Alpha(Pink, .9f * fade), 5 * fade + .5f, additive: true);
                        painter.Ellipse(Layer.Ground, at, rr, rr * Space.Proj, Painter.Alpha(Rose, .45f * fade), 3 * fade + .5f, additive: true);
                        if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, mid, 0, 160 * fade + 20, 160 * fade + 20, Painter.Alpha(Blush, .6f * fade), additive: true);
                        if (first)
                            for (int i = 0; i < 16; i++)
                            {
                                float a = i * Mathf.PI / 8;
                                view.particles.Emit(ParticleKind.Glint, mid, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .8f) * (220 + Rand() * 80), .5f, Pink, 2.4f);
                            }
                        break;
                    }
                    case "heartPop":
                    {
                        Vector2 mid = at - new Vector2(0, fx.size);
                        float rr = 12 + 46 * EaseOut(age);
                        painter.Ellipse(Layer.Effects, mid, rr, rr, Painter.Alpha(fx.pop == 1 ? Rose : Pink, .9f * fade), 3 * fade + .5f, additive: true);
                        Heart(v, mid - new Vector2(0, 20 * age), 30 * (1 + .6f * age), fx.pop == 1 ? Rose : Pink, fade * .8f);
                        if (first)
                            for (int i = 0; i < 7; i++)
                            {
                                float a = Rand() * Mathf.PI * 2;
                                view.particles.Emit(ParticleKind.Glint, mid, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (80 + Rand() * 110), .45f, Blush, 2);
                            }
                        break;
                    }
                    case "fireworkCall":
                    {
                        // 시체에서 분홍 빛줄기가 솟음
                        float top = 60 + 160 * EaseOut(age);
                        painter.Blade(Layer.Effects, at, at - new Vector2(0, top), 7 * fade, Painter.Alpha(Pink, .8f * fade), true);
                        painter.Blade(Layer.Effects, at, at - new Vector2(0, top), 2.5f * fade, Painter.Alpha(Blush, fade), true);
                        break;
                    }
                    case "firework":
                    {
                        // 하트 폭죽: 공중에서 터져 하트가 사방으로 (번째마다 조금 크게)
                        int idx = fx.pop;
                        Vector2 mid = at - new Vector2(0, 50 + 10 * (idx % 3));
                        float grow = EaseOut(Mathf.Clamp01(age / .7f));
                        float rr = fx.size * (.9f + .1f * idx) * grow;
                        if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, mid, 0, rr * 2.4f + 30, rr * 2.4f + 30, Painter.Alpha(Pink, .55f * fade), additive: true);
                        painter.Ellipse(Layer.Ground, at, fx.size * grow, fx.size * grow * Space.Proj, Painter.Alpha(Rose, .55f * fade), 3 * fade + .5f, additive: true);
                        int n = 8;
                        float spin = Hash(fx.seed) * 6;
                        for (int i = 0; i < n; i++)
                        {
                            float a = spin + i * Mathf.PI * 2 / n;
                            Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a) * .8f);
                            Vector2 p = mid + dir * rr + new Vector2(0, 24 * age * age);
                            painter.Line(Layer.Effects, mid + dir * rr * .45f, p, 3 * fade, Painter.Alpha(Blush, .6f * fade), additive: true);
                            Heart(v, p, (13 + 2 * idx) * (1 - .3f * age), i % 2 == 0 ? Pink : Rose, fade);
                        }
                        if (age < .18f && view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, mid, 0, 90, 90, Painter.Alpha(Color.white, .7f * (1 - age / .18f)), additive: true);
                        if (first)
                            for (int i = 0; i < 12 + 2 * idx; i++)
                            {
                                float a = Rand() * Mathf.PI * 2;
                                view.particles.Emit(ParticleKind.Spark, mid, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (200 + Rand() * 260), .55f, Rand() < .5f ? Pink : Blush, 2.6f);
                            }
                        break;
                    }
                    case "ringHit":
                    {
                        Vector2 mid = at - new Vector2(0, fx.size * .5f);
                        Heart(v, mid - new Vector2(0, 16 * age), 16 * (1 + age), Pink, fade, 0, true);
                        painter.Ellipse(Layer.Effects, mid, 10 + 26 * age, 10 + 26 * age, Painter.Alpha(Blush, .8f * fade), 2, additive: true);
                        break;
                    }
                    case "snip":
                    {
                        Vector2 mid = at - new Vector2(0, fx.size * .5f);
                        painter.Ellipse(Layer.Effects, mid, 8 + 22 * age, 8 + 22 * age, Painter.Alpha(Thread, .9f * fade), 2, additive: true);
                        if (first)
                            for (int i = 0; i < 5; i++)
                            {
                                float a = Rand() * Mathf.PI * 2;
                                view.particles.Emit(ParticleKind.Spark, mid, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (120 + Rand() * 120), .3f, Thread, 1.8f);
                            }
                        break;
                    }
                    case "lovers":
                    {
                        Vector2 mid = at - new Vector2(0, 40);
                        Heart(v, mid - new Vector2(0, 12 * age), 14 * (1 + .5f * age), Rose, fade);
                        break;
                    }
                }
            }

            static float EaseOut(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
        }
    }
}
