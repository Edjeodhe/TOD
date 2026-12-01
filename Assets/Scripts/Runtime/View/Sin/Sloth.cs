// 28차-sloth: 나태 '미루기' 그리기. 시뮬레이션은 Sim/Sin/Sloth.cs (Combat.SlothSin).
// - 박힌 바늘 끝에 푸른 빛 방울이 묵힘만큼 차오르고, 다 묵히면 반짝이며 맥박친다
// - 잠든 적 머리 위 'Z', 연속 타(echo) = 위에서 무거운 바늘이 꽂히는 쿵 + 커지는 고리, 둘레 충격파(quake)
// - 긴 낮잠 거품: 푸른 막 + 멈춘 시계(눈금 12개, 바늘이 떨며 멈춤, 남은 시간 호), 터질 때 '똑' '딱'
// - 백일몽 분신: 주인공 자세를 푸르게 비춘 그림이 뒤에서 같이 던진다 · 멈춘 시계 특성: 둘레 점선 고리
using System.Collections.Generic;
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class SlothView : SinView
        {
            public override Element Element => Element.Sloth;

            static readonly Color Ink = new(.06f, .08f, .16f, 1);
            static readonly Color Deep = new(.28f, .46f, .95f, 1);   // 묵힘 방울 바닥 색 (차오를수록 core 쪽으로)
            readonly HashSet<Fx> burst = new();
            readonly List<Vector2> pts = new();
            float cloneAlpha, lastClock;

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                RunState r = v.r;
                Combat.SinCtx sim = v.sim;
                ElementTone t = view.Tone(Element.Sloth);
                var run = sim.RunState<Combat.SlothSin.Run>();
                float max = Mathf.Max(.01f, Combat.SlothSin.Max(sim));

                // 묵힘: 바늘 끝 방울
                foreach (Strand s in r.strands)
                {
                    if (s.state != StrandState.Stuck || s.target == null || s.target.hp <= 0) continue;
                    float k = Mathf.Clamp01(Combat.SlothSin.Weight(sim, s) / max);
                    bool ripe = Combat.SlothSin.Ripe(sim, s);
                    float a = s.birth * 7.31f;
                    Vector2 at = C(s.target) - new Vector2(0, 23) + new Vector2(Mathf.Cos(a) * 7, Mathf.Sin(a) * 4);
                    float pulse = ripe ? .5f + .5f * Mathf.Sin(v.clock * 9 + a) : 0;
                    float radius = 2.5f + 6.5f * k + pulse * 2;
                    painter.Ellipse(Layer.Effects, at, 9.5f, 9.5f, Painter.Alpha(t.color, .35f), 1.2f);                                  // 빈 그릇
                    painter.Ellipse(Layer.Effects, at, radius + 4, radius + 4, Painter.Alpha(Deep, .15f + .3f * k), additive: true);     // 번짐
                    painter.Ellipse(Layer.Effects, at, radius, radius, Painter.Alpha(Color.Lerp(Deep, t.core, k * k * .7f), .5f + .35f * k)); // 차오른 방울
                    if (!ripe) continue;
                    // 다 묵힘: 하얀 맥박 고리 + 십자 반짝
                    painter.Ellipse(Layer.Effects, at, 11 + pulse * 5, 11 + pulse * 5, Painter.Alpha(Color.white, .35f + .4f * pulse), 1.5f, additive: true);
                    float star = 6 + pulse * 6;
                    painter.Blade(Layer.Effects, at - new Vector2(star, 0), at + new Vector2(star, 0), 1.2f, Painter.Alpha(Color.white, .7f * pulse), true);
                    painter.Blade(Layer.Effects, at - new Vector2(0, star), at + new Vector2(0, star), 1.2f, Painter.Alpha(Color.white, .7f * pulse), true);
                    if (v.dt > 0 && Rand() < v.dt * 5)
                        view.particles.Emit(ParticleKind.Glint, at, new Vector2((Rand() - .5f) * 20, -30 - Rand() * 20), .6f, t.core, 1.8f);
                }

                // 잠: 머리 위 Z 셋이 차례로 떠오른다
                foreach (Enemy e in r.enemies)
                {
                    if (e.hp <= 0 || e.sleepTime <= 0) continue;
                    Vector2 head = C(e) - new Vector2(0, e.height + 6);
                    for (int i = 0; i < 3; i++)
                    {
                        float ph = (v.clock * .7f + i / 3f + e.x * .001f) % 1;
                        float alpha = Mathf.Sin(ph * Mathf.PI);
                        Vector2 at = head + new Vector2(10 + ph * 16 + Mathf.Sin(ph * 6 + i) * 3, -ph * 30);
                        view.Text?.Label("Z", at, 12 + ph * 9, Painter.Alpha(Color.Lerp(t.core, Color.white, .4f), alpha), Painter.Alpha(Ink, alpha), 3, 1, -12, false);
                    }
                    painter.Ellipse(Layer.Ground, C(e), e.radius * 1.1f, e.radius * 1.1f * Space.Proj, Painter.Alpha(t.glow, .22f), 2, additive: true);
                }

                // 긴 낮잠 거품
                foreach (Combat.SlothSin.Bubble b in run.bubbles) if (!b.popped) DrawBubble(v, b, t);

                // 멈춘 시계: 둘레 점선 고리 (멈춰 있음)
                if (run.clockOn)
                {
                    Vector2 foot = v.heroFoot;
                    float rx = Combat.SlothSin.ClockRadius;
                    Ring(foot, rx, rx * Space.Proj, 0, 1, 48);
                    painter.Line(Layer.Ground, pts, 1.6f, Painter.Alpha(t.glow, .3f), dashed: true);
                }

                // 백일몽 분신: 잠든 적이 있는 동안 주인공 뒤에서 푸르게
                bool dream = sim.Has("daydream") && (r.time < run.cloneUntil || r.enemies.Exists(e => e.hp > 0 && e.sleepTime > 0));
                float step = Mathf.Clamp(v.clock - lastClock, 0, .1f);   // 그림 시계로 (멈춤 중에도 나타나게)
                lastClock = v.clock;
                cloneAlpha = Mathf.MoveTowards(cloneAlpha, dream ? 1 : 0, step * 4);
                if (cloneAlpha > .01f) DrawClone(v, t);
            }

            void DrawBubble(SinViewCtx v, Combat.SlothSin.Bubble b, ElementTone t)
            {
                Painter painter = v.view.painter;
                float now = v.r.time;
                float left = Mathf.Clamp01((b.until - now) / Mathf.Max(.01f, b.max));
                float born = Mathf.Clamp01((now - b.start) / .18f);
                float grow = 1 - (1 - born) * (1 - born);
                Vector2 foot = C(b.x, b.y);
                // 바닥 고리 = 실제 범위, 위의 막은 그보다 작은 둥근 덮개 (적을 가리지 않게 옅게)
                float rx = b.radius * grow, ry = rx * .62f;
                Vector2 c = foot - new Vector2(0, ry * .5f);
                painter.Ellipse(Layer.Ground, foot, rx, rx * Space.Proj, Painter.Alpha(Deep, .14f));
                painter.Ellipse(Layer.Ground, foot, rx, rx * Space.Proj, Painter.Alpha(t.core, .45f), 1.6f, additive: true);
                rx *= .78f; ry *= .78f;
                painter.Ellipse(Layer.Effects, c, rx, ry, Painter.Alpha(Deep, .08f), additive: true);
                painter.Ellipse(Layer.Effects, c, rx, ry, Painter.Alpha(t.core, .5f), 1.8f, additive: true);
                painter.Ellipse(Layer.Effects, c - new Vector2(rx * .42f, ry * .5f), rx * .12f, ry * .06f, Painter.Alpha(Color.white, .16f), additive: true);
                // 시계 눈금 12개
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6;
                    var d = new Vector2(Mathf.Sin(a) * rx, -Mathf.Cos(a) * ry);
                    painter.Line(Layer.Effects, c + d * (i % 3 == 0 ? .78f : .85f), c + d * .93f, i % 3 == 0 ? 2.2f : 1.2f, Painter.Alpha(t.core, .55f));
                }
                // 멈춘 바늘: 3시 · 12시에 멈춰 떤다
                float tremble = Mathf.Sin(v.clock * 47) * .035f;
                Hand(painter, c, Mathf.PI / 2 + tremble, rx * .38f, ry * .38f, 2.6f, Painter.Alpha(Color.white, .6f));
                Hand(painter, c, -tremble * 1.5f, rx * .6f, ry * .6f, 1.6f, Painter.Alpha(Color.white, .6f));
                painter.Ellipse(Layer.Effects, c, 3f, 3f, Painter.Alpha(Color.white, .8f));
                // 남은 시간 호 (12시부터 시계 방향으로 줄어든다)
                if (left > .01f)
                {
                    Ring(c, rx * 1.06f, ry * 1.06f, 0, left, 40);
                    painter.Line(Layer.Effects, pts, 2.2f, Painter.Alpha(t.core, .6f), additive: true);
                }
                if (v.dt > 0 && Rand() < v.dt * 10)
                {
                    float a = Rand() * Mathf.PI * 2;
                    v.view.particles.Emit(ParticleKind.Glint, c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry) * Rand(), Vector2.zero, .8f, t.core, 1.6f);
                }
            }

            static void Hand(Painter painter, Vector2 c, float a, float rx, float ry, float w, Color color) =>
                painter.Line(Layer.Effects, c, c + new Vector2(Mathf.Sin(a) * rx, -Mathf.Cos(a) * ry), w, color);

            // 12시부터 시계 방향 from~to (0~1) 호를 pts 에
            void Ring(Vector2 c, float rx, float ry, float from, float to, int steps)
            {
                pts.Clear();
                int n = Mathf.Max(2, Mathf.CeilToInt(steps * (to - from)));
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.PI * 2;
                    pts.Add(c + new Vector2(Mathf.Sin(a) * rx, -Mathf.Cos(a) * ry));
                }
            }

            void DrawClone(SinViewCtx v, ElementTone t)
            {
                Player p = v.r.player;
                Vector2 off = Combat.SlothSin.CloneOffset(p);
                Vector2 shift = C(p.x + off.x, p.y + off.y) - C(p) + new Vector2(0, Mathf.Sin(v.clock * 2.6f) * 3 - 4);
                Painter painter = v.view.painter;
                foreach (PartSnap part in v.view.hero.Snapshot())
                {
                    SpriteRenderer solid = painter.Sprite(Layer.Ground, part.sprite, part.center + shift, part.angle, part.w, part.h, new Color(1, 1, 1, .45f * cloneAlpha));
                    painter.Style(solid, fill: t.color, fillAmount: 1);
                    SpriteRenderer glow = painter.Sprite(Layer.Ground, part.sprite, part.center + shift, part.angle, part.w * 1.06f, part.h * 1.06f, new Color(1, 1, 1, .28f * cloneAlpha), additive: true);
                    painter.Style(glow, fill: t.glow, fillAmount: 1);
                }
                if (v.dt > 0 && Rand() < v.dt * 6)
                    v.view.particles.Emit(ParticleKind.Glint, v.heroHead + shift + new Vector2((Rand() - .5f) * 30, Rand() * 40), new Vector2(0, -24), .9f, t.core, 1.6f);
            }

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                ElementTone t = view.Tone(Element.Sloth);
                float age = 1 - fade;
                Vector2 at = view.FxAt(fx) - new Vector2(0, float.IsNaN(fx.lift) ? 0 : fx.lift);
                bool first = burst.Add(fx);
                if (burst.Count > 256) burst.RemoveWhere(f => f.time <= 0);
                switch (fx.tag)
                {
                    case "ripe":
                    {
                        if (fx.data is Strand s && s.target != null) at = C(s.target) - new Vector2(0, 23) + new Vector2(Mathf.Cos(s.birth * 7.31f) * 7, Mathf.Sin(s.birth * 7.31f) * 4);
                        float star = 8 + 22 * age;
                        painter.Blade(Layer.Effects, at - new Vector2(star, 0), at + new Vector2(star, 0), 2f * fade, Painter.Alpha(Color.white, fade), true);
                        painter.Blade(Layer.Effects, at - new Vector2(0, star * 1.3f), at + new Vector2(0, star * 1.3f), 2f * fade, Painter.Alpha(Color.white, fade), true);
                        painter.Ellipse(Layer.Effects, at, 6 + 14 * age, 6 + 14 * age, Painter.Alpha(t.core, fade), 2, additive: true);
                        break;
                    }
                    case "echo":
                    case "quake":
                    {
                        var tick = fx.data as Combat.SlothSin.Tick;
                        int n = tick?.n ?? 1, of = Mathf.Max(1, tick?.of ?? 1);
                        float k = of > 1 ? (n - 1f) / (of - 1f) : 1;
                        bool quake = fx.tag == "quake";
                        float big = (fx.follow is Enemy fe && fe.IsBoss ? 1.5f : 1) * (1 + .35f * k);
                        // 위에서 무거운 바늘이 꽂힌다 (처음 0.25 동안 떨어지고, 박힌 채 흔들리다 사라진다)
                        float drop = Mathf.Clamp01(age / .25f);
                        float fall = (1 - drop * drop) * 46 * big;
                        float wob = drop >= 1 ? Mathf.Sin(age * 60) * (1 - age) * .12f : 0;
                        float len = (30 + 10 * k) * big;
                        float ang = Mathf.PI / 2 + (fx.seed % 1 - .5f) * .5f + wob;
                        view.DrawNeedle(Layer.Effects, at - new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (len * .4f + fall), ang, len, Painter.Alpha(t.core, Mathf.Min(1, fade * 2)));
                        // 커지는 고리 (단계가 오를수록 마지막 타가 가장 크게)
                        float ring = (14 + 30 * age) * big * (quake ? 3.2f : 1);
                        painter.Ellipse(Layer.Effects, at, ring, ring * .62f, Painter.Alpha(quake ? t.glow : t.core, fade * .9f), (quake ? 5 : 3) * fade + 1, additive: true);
                        painter.Ellipse(Layer.Effects, at, ring * .45f, ring * .3f, Painter.Alpha(Color.white, fade * fade * .7f), additive: true);
                        if (first && n >= 1)
                        {
                            for (int i = 0; i < 4 + 2 * n; i++)
                            {
                                float a = Rand() * Mathf.PI * 2;
                                view.particles.Emit(ParticleKind.Drop, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .6f) * (60 + Rand() * 90) * big, .45f + Rand() * .3f, Color.Lerp(t.core, Color.white, Rand() * .5f), 2f + Rand() * 1.5f);
                            }
                        }
                        // 타수 표시: 2타부터 '×n' 이 옆에 튄다
                        if (of > 1 && !quake)
                        {
                            float pop = 1 + .5f * Mathf.Exp(-age * 12);
                            view.Text?.Label($"{n}", at + new Vector2(26 * big, -20 - 14 * age), 15 + 4 * k, Painter.Alpha(Color.Lerp(t.core, Color.white, .5f), fade), Painter.Alpha(Ink, fade), 3, pop, 0, true);
                        }
                        break;
                    }
                    case "sleep":
                    {
                        float rise = age * 30;
                        float pop = 1 + .6f * Mathf.Exp(-age * 10);
                        view.Text?.Label("Zz", at + new Vector2(14, -30 - rise), 22, Painter.Alpha(Color.Lerp(t.core, Color.white, .5f), fade), Painter.Alpha(Ink, fade), 4, pop, -10, false);
                        painter.Ellipse(Layer.Effects, at, 18 + 40 * age, (18 + 40 * age) * .6f, Painter.Alpha(t.glow, fade * .8f), 3, additive: true);
                        break;
                    }
                    case "tock":
                    {
                        var tick = fx.data as Combat.SlothSin.Tick;
                        int n = tick?.n ?? 1;
                        float r0 = 16 + 10 * age;
                        painter.Ellipse(Layer.Effects, at, r0, r0, Painter.Alpha(t.core, fade), 2.4f, additive: true);
                        Hand(painter, at, n * Mathf.PI / 6, r0 * .8f, r0 * .8f, 2.4f, Painter.Alpha(Color.white, fade));
                        Hand(painter, at, 0, r0 * .5f, r0 * .5f, 3f, Painter.Alpha(Color.white, fade));
                        float pop = 1 + .7f * Mathf.Exp(-age * 14);
                        view.Text?.Label(n % 2 == 1 ? "똑" : "딱", at + new Vector2(0, -r0 - 16 - age * 12), 18, Painter.Alpha(Color.white, fade), Painter.Alpha(Ink, fade), 4, pop, n % 2 == 1 ? -8 : 8, false);
                        break;
                    }
                    case "bubblePop":
                    {
                        Vector2 c = C(fx.x, fx.y);
                        float rx = fx.size * .78f * (1 + .3f * age), ry = rx * .62f;
                        c -= new Vector2(0, fx.size * .62f * .5f);
                        painter.Ellipse(Layer.Effects, c, rx, ry, Painter.Alpha(Color.white, fade * .8f), 4 * fade + 1, additive: true);
                        painter.Ellipse(Layer.Effects, c, rx, ry, Painter.Alpha(t.glow, fade * .2f), additive: true);
                        if (first)
                            for (int i = 0; i < 24; i++)
                            {
                                float a = i * Mathf.PI / 12;
                                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .82f);
                                view.particles.Emit(ParticleKind.Glint, c + d * fx.size, d * 120, .6f, t.core, 2.2f);
                            }
                        break;
                    }
                    case "cloneThrow":
                    {
                        Vector2 c = C(fx.x, fx.y) - new Vector2(0, 40);
                        painter.Ellipse(Layer.Effects, c, 8 + 22 * age, 8 + 22 * age, Painter.Alpha(t.core, fade * .8f), 2, additive: true);
                        break;
                    }
                }
            }
        }
    }
}
