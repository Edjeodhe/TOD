// 28차-wrath: 분노 그리기 — 박힌 바늘의 불씨, 화상 겹 표시, 연속 폭발(터질 때마다 커지는 불꽃 고리), 불티, 불기둥, 불의 고리, 화염 대쉬 길.
// 시뮬레이션은 Sim/Sin/Wrath.cs (FxKind.Sin tag: burst · pillar · spark · pop · phoenix · howl). 결박 분노 폭발 시트(EC.Def(Wrath).bindBurst)를 돌려쓴다.
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class WrathView : SinView
        {
            public override Element Element => Element.Wrath;

            static readonly Color Ember = new(1f, .55f, .12f, 1), Hot = new(1f, .86f, .45f, 1), Deep = new(.85f, .14f, .05f, 1);

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                RunState r = v.r;
                Combat.SinCtx c = v.sim;
                ElementTone tone = view.Tone(Element.Wrath);
                float clock = v.clock;

                // 화상 겹 + 박힌 바늘의 불씨
                foreach (Enemy e in r.enemies)
                {
                    if (e.hp <= 0) continue;
                    var mark = c?.EnemyStateOrNull<WrathMark>(e);
                    int stacks = mark != null && e.burnTime > 0 ? mark.stacks : 0;
                    if (stacks <= 0) continue;
                    Vector2 foot = C(e.x, e.y);
                    Vector2 head = foot - new Vector2(0, e.height);
                    // 발밑 달아오름 (겹이 많을수록 짙고 크게)
                    float heat = Mathf.Clamp01(stacks / 8f);
                    float flick = .85f + .15f * Mathf.Sin(clock * 17 + e.x * .1f);
                    float rx = e.radius * (1.1f + .5f * heat);
                    painter.Ellipse(Layer.Ground, foot, rx, rx * Space.Proj, Painter.Alpha(Deep, (.25f + .35f * heat) * flick), additive: true);
                    // 박힌 바늘 자리 불씨: 적 몸 가운데쯤 깜빡이는 점
                    Vector2 core = foot - new Vector2(0, e.height * .5f);
                    float pulse = 4 + 3 * heat + 1.5f * Mathf.Sin(clock * 23 + e.y);
                    painter.Ellipse(Layer.Effects, core, pulse * 2.2f, pulse * 2.2f, Painter.Alpha(tone.glow, .35f * flick), additive: true);
                    painter.Ellipse(Layer.Effects, core, pulse, pulse, Painter.Alpha(Hot, .8f * flick), additive: true);
                    if (v.dt > 0 && Rand() < (4 + stacks * 2) * v.dt)
                        view.particles.Emit(ParticleKind.Ember, core + new Vector2((Rand() - .5f) * e.radius, (Rand() - .5f) * e.height * .4f),
                            new Vector2((Rand() - .5f) * 30, -60 - Rand() * 60), .5f + Rand() * .3f, Rand() < .5f ? Ember : Hot, 2 + heat * 1.5f);
                    // 머리 위 겹 수: 불꽃 점 (5겹까지) + 6겹부터 숫자
                    Vector2 top = head - new Vector2(0, 28);
                    int dots = Mathf.Min(5, stacks);
                    for (int i = 0; i < dots; i++)
                    {
                        float x = (i - (dots - 1) * .5f) * 8;
                        float h = 4 + Mathf.Sin(clock * 14 + i * 1.7f) * 1.2f;
                        Vector2 at = top + new Vector2(x, 0);
                        painter.Ellipse(Layer.Effects, at, 4.5f, 4.5f, Painter.Alpha(Deep, .55f), additive: true);
                        painter.Line(Layer.Effects, at + new Vector2(0, 2), at - new Vector2(0, h), 3.2f, Painter.Alpha(stacks >= 5 ? Hot : Ember, .95f), additive: true);
                    }
                    if (stacks > 5)
                        view.Text?.Label("×" + stacks, top + new Vector2(dots * 4 + 12, 0), 12, stacks >= 8 ? Hot : Ember, view.Pal.textStroke, 3, 1, 0, false);
                }

                if (c == null) return;
                Combat.SinCtx sim = c;
                WrathRun run = sim.RunState<WrathRun>();

                // 화염 대쉬 길: 불길 점마다 너울거리는 혀
                float life = Combat.WrathFlameLife;
                foreach (WrathFlame f in run.flames)
                {
                    float k = Mathf.Clamp01(f.time / life);
                    Vector2 at = C(f.x, f.y);
                    float w = Combat.WrathFlameRadius * (.6f + .5f * k);
                    painter.Ellipse(Layer.Ground, at, w, w * Space.Proj, Painter.Alpha(Deep, .45f * k), additive: true);
                    float tongue = (14 + 18 * k) * (.8f + .4f * Hash(f.x * .3f + Mathf.Floor(clock * 12)));
                    painter.Blade(Layer.Effects, at, at - new Vector2((Hash(f.y) - .5f) * 8, tongue), 4 + 3 * k, Painter.Alpha(Ember, .8f * k), true);
                    painter.Blade(Layer.Effects, at, at - new Vector2(0, tongue * .55f), 2 + 2 * k, Painter.Alpha(Hot, .9f * k), true);
                }

                // 불의 고리: 주인공 둘레를 도는 불꽃 혀
                if (sim.Has("ringOfFire"))
                {
                    Vector2 foot = v.heroFoot;
                    float R = Combat.WrathRingRadius;
                    painter.Ellipse(Layer.Ground, foot, R, R * Space.Proj, Painter.Alpha(tone.glow, .35f), 6, additive: true);
                    painter.Ellipse(Layer.Ground, foot, R, R * Space.Proj, Painter.Alpha(Ember, .7f), 2, additive: true);
                    const int tongues = 14;
                    for (int i = 0; i < tongues; i++)
                    {
                        float a = i / (float)tongues * Mathf.PI * 2 + clock * 1.8f;
                        Vector2 at = foot + new Vector2(Mathf.Cos(a) * R, Mathf.Sin(a) * R * Space.Proj);
                        float h = 14 + 10 * Mathf.Abs(Mathf.Sin(clock * 9 + i * 2.3f));
                        bool back = Mathf.Sin(a) < 0;   // 뒤쪽 불꽃은 몸 뒤 층
                        painter.Blade(back ? Layer.Ground : Layer.Effects, at, at - new Vector2(0, h), 4.5f, Painter.Alpha(Ember, .85f), true);
                        painter.Blade(back ? Layer.Ground : Layer.Effects, at, at - new Vector2(0, h * .5f), 2.2f, Painter.Alpha(Hot, .9f), true);
                    }
                }

                // 불사조 부활 뒤: 주인공 머리 위 불꽃 깃
                if (run.phoenixLeft > 0)
                {
                    Vector2 head = v.heroHead - new Vector2(0, 18 * v.heroSize);
                    float s = 10 + 3 * Mathf.Sin(clock * 10);
                    painter.Ellipse(Layer.Effects, head, s * 2.4f, s * 2.4f, Painter.Alpha(tone.glow, .4f), additive: true);
                    for (int i = -1; i <= 1; i++)
                        painter.Blade(Layer.Effects, head, head + new Vector2(i * 14, -22 - (i == 0 ? 10 : 0)) * v.heroSize, 4, Painter.Alpha(i == 0 ? Hot : Ember, .9f), true);
                }
            }

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                switch (fx.tag)
                {
                    case "burst": Burst(v, fx, fade); break;
                    case "pop": Pop(v, fx, fade); break;
                    case "pillar": Pillar(v, fx, fade); break;
                    case "erupt": Erupt(v, fx, fade); break;
                    case "spark": Spark(v, fx, fade); break;
                    case "phoenix": Phoenix(v, fx, fade); break;
                    case "howl": Howl(v, fx, fade); break;
                }
            }

            // 연속 폭발: 번째(pop)가 클수록 고리가 크고 밝다. 첫 번째는 결박 분노 폭발 시트를 작게 돌려쓴다
            static void Burst(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                ElementTone tone = view.Tone(Element.Wrath);
                float age = 1 - fade;
                int index = fx.pop;
                float grow = 1 + .28f * index;
                float R = (fx.size > 0 ? fx.size : 70) * grow;
                Vector2 ground = C(fx.x, fx.y);
                Vector2 center = ground - new Vector2(0, 26 + 6 * index);

                FlipClip clip = view.EC?.Def(Element.Wrath)?.bindBurst;
                // 결박 분노 폭발 시트(연기 낀 화염)는 첫 폭발에만, 작게: 뒤 폭발까지 겹치면 적이 가려진다
                if (index == 0 && clip != null && clip.Has)
                    view.DrawClip(clip, ground, R * 1.5f, age * fx.max, Mathf.Min(1, age * 1.3f), false, Mathf.Clamp01(fade * 1.4f) * .85f);

                // 가운데 섬광 (터지는 순간)
                if (age < .3f)
                {
                    float k = 1 - age / .3f;
                    painter.Ellipse(Layer.Effects, center, R * (.5f + age * 1.4f), R * (.5f + age * 1.4f), Painter.Alpha(tone.glow, .5f * k), additive: true);
                    painter.Ellipse(Layer.Effects, center, R * .3f * (1 + age), R * .3f * (1 + age), Painter.Alpha(Hot, k), additive: true);
                }
                if (tone.hit != null)
                {
                    float s = R * 1.1f * (.4f + .8f * (1 - Mathf.Pow(1 - Mathf.Min(1, age * 3), 3)));
                    float spin = (Hash(fx.seed) - .5f) * 1.4f + age;
                    painter.Sprite(Layer.Effects, tone.hit, center, spin, s, s, Painter.Alpha(tone.color, fade), additive: true);
                }
                // 바닥 불꽃 고리 (첫 폭발 1겹, 뒤 폭발 2겹 · 고리 자체가 번째마다 커짐). 여럿이 겹쳐도 덮이지 않게 가늘게
                for (int ring = 0; ring <= Mathf.Min(index, 1); ring++)
                {
                    float k = Mathf.Clamp01((age - ring * .08f) / .75f);
                    if (k <= 0 || k >= 1) continue;
                    float radius = R * (.2f + 1f * (1 - Mathf.Pow(1 - k, 3)));
                    Color col = ring == 0 ? Hot : Ember;
                    painter.Ellipse(Layer.Effects, ground, radius, radius * Space.Proj, Painter.Alpha(col, (1 - k) * .85f), 2 + 4 * (1 - k) + index * .5f, additive: true);
                }
                // 고리 둘레에서 솟는 불꽃 혀
                float rise = Mathf.Clamp01(age / .12f) * Mathf.Pow(1 - age, .7f);
                int tongues = 6 + 2 * index;
                for (int i = 0; i < tongues; i++)
                {
                    float a = i / (float)tongues * Mathf.PI * 2 + fx.seed;
                    Vector2 at = ground + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * Space.Proj) * R * (.35f + .4f * age);
                    float h = R * (.45f + Hash(fx.seed + i) * .5f) * rise;
                    painter.Blade(Layer.Effects, at, at + new Vector2(Mathf.Cos(a) * R * .1f, -h), 5 + index, Painter.Alpha(Ember, .9f * fade), true);
                }
                // 불티
                if (v.dt > 0 && age < .25f)
                    for (int i = 0; i < 4 + 2 * index; i++)
                    {
                        float a = Rand() * Mathf.PI * 2;
                        view.particles.Emit(ParticleKind.Spark, center, new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .7f - .3f) * (160 + Rand() * 220) * grow,
                            .3f + Rand() * .25f, Rand() < .5f ? Ember : Hot, 2 + Rand() * 2);
                    }
            }

            // 작은 폭발 (지옥불 재봉틀 · 화산 골무 · 숯 실밥)
            static void Pop(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                float age = 1 - fade;
                float R = fx.size > 0 ? fx.size : 40;
                Vector2 ground = C(fx.x, fx.y);
                float radius = R * (.3f + .8f * (1 - (1 - age) * (1 - age)));
                painter.Ellipse(Layer.Effects, ground, radius, radius * Space.Proj, Painter.Alpha(Ember, fade * .9f), 3, additive: true);
                Vector2 c = ground - new Vector2(0, 24);
                painter.Ellipse(Layer.Effects, c, R * .45f * (1 + age), R * .45f * (1 + age), Painter.Alpha(Hot, fade * .7f), additive: true);
                if (v.dt > 0 && age < .2f)
                    for (int i = 0; i < 3; i++)
                    {
                        float a = Rand() * Mathf.PI * 2;
                        v.view.particles.Emit(ParticleKind.Ember, c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (80 + Rand() * 90), .35f, Hot, 2);
                    }
            }

            // 불기둥: 땅에서 솟은 화염 기둥이 0.5초 동안 너울대다 꺼진다 (5타와 맞춰 깜빡)
            static void Pillar(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                ElementTone tone = view.Tone(Element.Wrath);
                float age = 1 - fade;
                float R = fx.size > 0 ? fx.size : 130;
                Vector2 ground = C(fx.x, fx.y);
                float up = Mathf.Clamp01(age / .12f);
                float down = Mathf.Clamp01(fade / .3f);
                float H = R * 2.6f * up;
                float w = R * .32f * (.7f + .3f * down);
                float beat = .8f + .2f * Mathf.Sin(age * fx.max * Mathf.PI * 2 * 10);   // 0.1초마다 한 번 (5타)
                // 바닥 원
                painter.Ellipse(Layer.Ground, ground, R * .8f, R * .8f * Space.Proj, Painter.Alpha(Deep, .55f * down), additive: true);
                painter.Ellipse(Layer.Effects, ground, R * .7f * beat, R * .7f * Space.Proj * beat, Painter.Alpha(Hot, .8f * down), 4, additive: true);
                // 기둥: 바깥 빛 · 몸통 · 심 (세 겹 칼날)
                Vector2 top = ground - new Vector2(0, H);
                for (int i = 0; i < 3; i++)
                {
                    float sway = (Hash(fx.seed + i + Mathf.Floor(v.clock * 20)) - .5f) * w * .35f;
                    Vector2 tip = top + new Vector2(sway, 0);
                    painter.Blade(Layer.Effects, ground, tip, w * (1.5f - i * .45f) * beat, Painter.Alpha(i == 0 ? tone.glow : i == 1 ? Ember : Hot, (i == 0 ? .5f : .9f) * down), true);
                }
                // 기둥 따라 올라가는 불씨
                if (v.dt > 0 && fade > .25f)
                    for (int i = 0; i < 5; i++)
                        view.particles.Emit(ParticleKind.Ember, ground + new Vector2((Rand() - .5f) * w * 1.6f, -Rand() * H * .3f),
                            new Vector2((Rand() - .5f) * 40, -300 - Rand() * 260), .45f + Rand() * .3f, Rand() < .5f ? Ember : Hot, 2.5f + Rand() * 2);
            }

            // 화산 폭발 (불기둥 마지막 타 뒤, 12-02): 바닥이 갈라져 달아오름 → '펑' 섬광 → 부채꼴로 치솟는 불줄기 · 튀는 용암 덩이 ·
            // 연기 낀 화염 시트(결박 분노 폭발)를 크게 · 바닥 충격파 두 겹 · 검은 연기 기둥이 솟아 흩어짐
            static void Erupt(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                ElementTone tone = view.Tone(Element.Wrath);
                float age = 1 - fade;
                float R = (fx.size > 0 ? fx.size : 130) * .9f;
                Vector2 ground = C(fx.x, fx.y);
                // 바닥 갈라짐: 가운데서 뻗는 금이 달아올랐다 식음
                float crack = Mathf.Clamp01(age / .08f) * Mathf.Clamp01(fade / .45f);
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2 + fx.seed;
                    float len = R * (.55f + .45f * Hash(fx.seed + i * 3.1f));
                    Vector2 mid = ground + new Vector2(Mathf.Cos(a + .25f), Mathf.Sin(a + .25f) * Space.Proj) * len * .5f;
                    Vector2 end = ground + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * Space.Proj) * len;
                    painter.Line(Layer.Ground, new[] { ground, mid, end }, 5 * crack, Painter.Alpha(Deep, .8f * crack), additive: true);
                    painter.Line(Layer.Ground, new[] { ground, mid, end }, 2 * crack, Painter.Alpha(Hot, .9f * crack), additive: true);
                }
                painter.Ellipse(Layer.Ground, ground, R * .45f, R * .45f * Space.Proj, Painter.Alpha(Deep, .45f * crack), additive: true);
                // 연기 낀 화염 시트를 크게 (있으면)
                FlipClip clip = view.EC?.Def(Element.Wrath)?.bindBurst;
                if (clip != null && clip.Has)
                    view.DrawClip(clip, ground, R * 1.25f, age * fx.max, Mathf.Min(1, age * 1.15f), false, Mathf.Clamp01(fade * 1.6f) * .8f);
                // '펑' 섬광
                if (age < .22f)
                {
                    float k = 1 - age / .22f;
                    Vector2 c = ground - new Vector2(0, R * .35f);
                    painter.Ellipse(Layer.Effects, c, R * (.55f + age * 1.6f), R * (.55f + age * 1.6f), Painter.Alpha(tone.glow, .55f * k), additive: true);
                    painter.Ellipse(Layer.Effects, c, R * .45f * (1 + age * 2), R * .45f * (1 + age * 2), Painter.Alpha(Hot, k), additive: true);
                }
                // 부채꼴로 치솟는 불줄기: 빠르게 솟았다 늘어지며 꺼짐
                float rise = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / .18f), 3);
                float hold = Mathf.Clamp01(fade / .55f);
                for (int i = 0; i < 13; i++)
                {
                    float u = i / 12f - .5f;
                    float lean = u * 1.25f + (Hash(fx.seed + i) - .5f) * .25f;
                    float h = R * (1.2f + 1.3f * (1 - Mathf.Abs(u) * 1.6f) + Hash(fx.seed + i * 7) * .5f) * rise;
                    Vector2 root = ground + new Vector2(u * R * .5f, 0);
                    Vector2 tip = root + new Vector2(Mathf.Sin(lean) * h * .75f, -Mathf.Cos(lean) * h);
                    float width = (5 + 5 * (1 - Mathf.Abs(u) * 1.6f)) * (.6f + .4f * hold);
                    painter.Blade(Layer.Effects, root, tip, width * 1.6f, Painter.Alpha(tone.glow, .45f * hold), true);
                    painter.Blade(Layer.Effects, root, tip, width, Painter.Alpha(i % 3 == 0 ? Hot : Ember, .95f * hold), true);
                }
                // 바닥 충격파 두 겹
                for (int ring = 0; ring < 2; ring++)
                {
                    float k = Mathf.Clamp01((age - ring * .1f) / .6f);
                    if (k <= 0 || k >= 1) continue;
                    float radius = R * (.3f + 1.1f * (1 - Mathf.Pow(1 - k, 3)));
                    painter.Ellipse(Layer.Effects, ground, radius, radius * Space.Proj, Painter.Alpha(ring == 0 ? Hot : Ember, (1 - k) * .9f), 3 + 9 * (1 - k), additive: true);
                }
                // 검은 연기 기둥: 위로 솟으며 퍼져 흩어짐
                float smoke = Mathf.Clamp01((age - .1f) / .25f) * Mathf.Clamp01(fade / .5f);
                for (int i = 0; i < 6; i++)
                {
                    float k = Mathf.Clamp01(age * 1.2f - i * .05f);
                    Vector2 at = ground - new Vector2((Hash(fx.seed + i * 5) - .5f) * R * .6f, R * (.6f + 2.2f * k) + i * 14);
                    float s = R * (.22f + .3f * k);
                    if (view.softSprite != null) painter.Sprite(Layer.Effects, view.softSprite, at, 0, s * 2.2f, s * 1.8f, Painter.Alpha(new Color(.16f, .06f, .06f), .35f * smoke));
                }
                // 튀는 용암 덩이 · 불티
                if (v.dt > 0 && age < .2f)
                    for (int i = 0; i < 9; i++)
                    {
                        float a = -Mathf.PI / 2 + (Rand() - .5f) * 2.2f;
                        Vector2 from = ground - new Vector2(0, R * .3f);
                        view.particles.Emit(ParticleKind.Spark, from, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (380 + Rand() * 420),
                            .45f + Rand() * .35f, Rand() < .5f ? Ember : Hot, 3 + Rand() * 4);
                        view.particles.Emit(ParticleKind.Ember, from + new Vector2((Rand() - .5f) * R, 0), new Vector2((Rand() - .5f) * 120, -260 - Rand() * 300),
                            .6f + Rand() * .4f, Hot, 3 + Rand() * 2);
                    }
            }

            // 불티: 터진 적 → 다른 적으로 포물선을 그리며 날아가는 불똥 (lift = 출발 높이, angle = 도착 높이)
            static void Spark(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                float t = Mathf.Clamp01(1 - fade);
                Vector2 a = C(fx.x, fx.y) - new Vector2(0, float.IsNaN(fx.lift) ? 30 : fx.lift);
                Vector2 b = C(fx.toX, fx.toY) - new Vector2(0, float.IsNaN(fx.angle) ? 30 : fx.angle);
                Vector2 At(float u) => Vector2.Lerp(a, b, u) - new Vector2(0, Mathf.Sin(u * Mathf.PI) * (40 + Vector2.Distance(a, b) * .2f));
                float head = Mathf.Min(1, t * 1.25f);
                Vector2 p = At(head);
                painter.Line(Layer.Effects, new[] { At(Mathf.Max(0, head - .25f)), At(Mathf.Max(0, head - .12f)), p }, 3, Painter.Alpha(Ember, .8f), additive: true);
                painter.Ellipse(Layer.Effects, p, 7, 7, Painter.Alpha(Ember, .6f), additive: true);
                painter.Ellipse(Layer.Effects, p, 3.5f, 3.5f, Hot, additive: true);
                if (head >= 1) painter.Ellipse(Layer.Effects, b, 6 + 14 * (t - .8f) * 5, 6 + 14 * (t - .8f) * 5, Painter.Alpha(Hot, fade * 2), additive: true);
            }

            // 불사조 깃털 부활: 큰 불꽃 고리 세 겹 + 날개처럼 퍼지는 불꽃
            static void Phoenix(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                float age = 1 - fade;
                float R = fx.size > 0 ? fx.size : 200;
                Vector2 ground = C(fx.x, fx.y);
                for (int ring = 0; ring < 3; ring++)
                {
                    float k = Mathf.Clamp01((age - ring * .12f) / .7f);
                    if (k <= 0 || k >= 1) continue;
                    float radius = R * (.15f + 1.05f * (1 - Mathf.Pow(1 - k, 3)));
                    painter.Ellipse(Layer.Effects, ground, radius, radius * Space.Proj, Painter.Alpha(ring == 0 ? Hot : Ember, (1 - k)), 4 + 8 * (1 - k), additive: true);
                }
                Vector2 c = v.heroHead;
                float spread = Mathf.Clamp01(age / .25f) * Mathf.Pow(fade, .5f);
                for (int i = 0; i < 9; i++)
                {
                    float a = Mathf.PI * (1.05f + i / 8f * .9f);   // 위쪽 부채꼴
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector2 tip = c + new Vector2(Mathf.Cos(a) * side, Mathf.Sin(a)) * R * .7f * spread;
                        painter.Blade(Layer.Effects, c, tip, 6, Painter.Alpha(i % 2 == 0 ? Ember : Hot, .85f * fade), true);
                    }
                }
                if (v.dt > 0 && age < .4f)
                    for (int i = 0; i < 8; i++)
                    {
                        float a = Rand() * Mathf.PI * 2;
                        view.particles.Emit(ParticleKind.Spark, c, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (200 + Rand() * 300), .5f, Rand() < .5f ? Ember : Hot, 3);
                    }
            }

            // 울부짖는 재봉틀: 헛당기면 주인공 둘레에 붉은 물결
            static void Howl(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                float age = 1 - fade;
                Vector2 foot = v.heroFoot;
                for (int i = 0; i < 2; i++)
                {
                    float k = Mathf.Clamp01(age * 1.4f - i * .25f);
                    if (k <= 0 || k >= 1) continue;
                    float radius = 30 + 90 * k;
                    painter.Ellipse(Layer.Effects, foot, radius, radius * Space.Proj, Painter.Alpha(Deep, 1 - k), 3, additive: true);
                }
            }
        }
    }
}
