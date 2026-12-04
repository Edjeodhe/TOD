// 30차 아버지의 도안 능력 그림. 시뮬레이션은 Sim/CombatMythic.cs (FxKind.Mythic, tag: use · cutline · cut · block · counter · spark · hoop · spool · name).
// 켜져 있는 동안의 모습(골무 막, 바늘집 금빛, 안경 화면, 수틀 빛)은 DrawMythic 이 매 프레임 그린다. 색은 GameDatabase.mythic.
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        MythicConfig MythicLook => db.mythic ?? (mythicLook ??= new MythicConfig());
        MythicConfig mythicLook;
        readonly System.Collections.Generic.List<Vector2> mythicPts = new();

        static float MythicRand() => Random.value;

        // Render 에서: 켜져 있는 능력의 모습 (DrawSins 옆)
        void DrawMythic(RunState r, float dt)
        {
            MythicRun m = r.mythic;
            if (m.id == null || m.active <= 0) return;
            MythicConfig c = MythicLook;
            Player p = r.player;
            Vector2 foot = C(p);
            Vector2 head = C(hero.Head().x, hero.Head().y);
            Vector2 body = (foot + head) / 2;
            float left = m.activeMax > 0 ? Mathf.Clamp01(m.active / m.activeMax) : 0;
            float pulse = .75f + .25f * Mathf.Sin(renderClock * 9);
            switch (m.id)
            {
                case MythicAbility.Thimble:
                {
                    // 골무 막: 몸을 감싼 금빛 둥근 막 + 아래 고리
                    float rx = 46, ry = 62;
                    painter.Ellipse(Layer.Effects, body, rx, ry, Painter.Alpha(c.glow, .12f * pulse), additive: true);
                    painter.Ellipse(Layer.Effects, body, rx, ry, Painter.Alpha(c.core, .75f * pulse), 2.6f, additive: true);
                    painter.Ellipse(Layer.Ground, foot, 40, 40 * Space.Proj, Painter.Alpha(c.core, .5f), 2, additive: true);
                    // 골무 무늬: 작은 점 고리
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6 + renderClock * 1.5f;
                        painter.Ellipse(Layer.Effects, body + new Vector2(Mathf.Cos(a) * rx * .82f, Mathf.Sin(a) * ry * .82f), 2.2f, 2.2f, Painter.Alpha(Color.white, .55f), additive: true);
                    }
                    break;
                }
                case MythicAbility.Case:
                {
                    // 빈 바늘집: 등 뒤로 바늘 부채가 돈다
                    for (int i = 0; i < 7; i++)
                    {
                        float a = -Mathf.PI / 2 + (i - 3) * .32f + Mathf.Sin(renderClock * 6 + i) * .05f;
                        Vector2 at = body + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 30;
                        DrawNeedle(Layer.Effects, at, a, 26, Painter.Alpha(c.core, .85f * pulse));
                    }
                    painter.Ellipse(Layer.Ground, foot, 34, 34 * Space.Proj, Painter.Alpha(c.glow, .35f * pulse), 2, additive: true);
                    break;
                }
                case MythicAbility.Glasses:
                {
                    // 고쳐 쓴 안경: 화면이 어두워지고 주인공 둘레만 맑은 렌즈 두 개
                    Vector2 a0 = C(0, 0), a1 = C(db.arena.width, db.arena.height);
                    float k = Mathf.Min(1, (1 - left) * 8) * Mathf.Min(1, left * 6);
                    painter.Rect(Layer.Overlay, Mathf.Min(a0.x, a1.x) - 400, Mathf.Min(a0.y, a1.y) - 400, Mathf.Abs(a1.x - a0.x) + 800, Mathf.Abs(a1.y - a0.y) + 800, Painter.Alpha(c.shade, k));
                    float lens = 88;
                    painter.Ellipse(Layer.Overlay, body + new Vector2(-lens * .55f, 0), lens * .5f, lens * .42f, Painter.Alpha(c.core, .55f * k), 2.4f, additive: true);
                    painter.Ellipse(Layer.Overlay, body + new Vector2(lens * .55f, 0), lens * .5f, lens * .42f, Painter.Alpha(c.core, .55f * k), 2.4f, additive: true);
                    painter.Line(Layer.Overlay, body + new Vector2(-lens * .08f, -lens * .05f), body + new Vector2(lens * .08f, -lens * .05f), 2.4f, Painter.Alpha(c.core, .55f * k), additive: true);
                    // 금 간 자리
                    Vector2 crack = body + new Vector2(lens * .7f, -lens * .1f);
                    painter.Line(Layer.Overlay, new[] { crack, crack + new Vector2(-9, 7), crack + new Vector2(-4, 15) }, 1.4f, Painter.Alpha(Color.white, .6f * k), additive: true);
                    break;
                }
                case MythicAbility.Name:
                {
                    // 이름 새기기: 빌린 세트 색 실이 발밑을 돈다
                    Color set = m.borrowed != null ? m.borrowed.color : c.core;
                    mythicPts.Clear();
                    for (int i = 0; i <= 40; i++)
                    {
                        float a = i / 40f * Mathf.PI * 2 * left + renderClock * 2;
                        mythicPts.Add(foot + new Vector2(Mathf.Cos(a) * 48, Mathf.Sin(a) * 48 * Space.Proj));
                    }
                    painter.Line(Layer.Ground, mythicPts, 3, Painter.Alpha(set, .85f), additive: true);
                    if (dt > 0 && MythicRand() < dt * 10)
                        particles.Emit(ParticleKind.Glint, foot + new Vector2((MythicRand() - .5f) * 80, -MythicRand() * 90), new Vector2(0, -30), .9f, set, 1.8f);
                    break;
                }
            }
        }

        // DrawEffects 에서: FxKind.Mythic
        void DrawMythicFx(RunState r, Fx fx, float fade)
        {
            MythicConfig c = MythicLook;
            float age = 1 - fade;
            Vector2 at = C(fx.x, fx.y);
            switch (fx.tag)
            {
                case "use":
                {
                    // 쓸 때: 금빛 고리가 퍼지고 반짝임
                    float ring = 20 + 90 * (1 - fade * fade);
                    painter.Ellipse(Layer.Effects, at - new Vector2(0, 30), ring, ring * .7f, Painter.Alpha(c.core, fade), 3 * fade + 1, additive: true);
                    painter.Ellipse(Layer.Ground, at, ring * 1.2f, ring * 1.2f * Space.Proj, Painter.Alpha(c.glow, fade * .6f), 2, additive: true);
                    if (effectsDt > 0 && age < .2f)
                        for (int i = 0; i < 3; i++)
                        {
                            float a = MythicRand() * Mathf.PI * 2;
                            particles.Emit(ParticleKind.Glint, at - new Vector2(0, 30), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (80 + MythicRand() * 120), .6f, c.core, 2f);
                        }
                    break;
                }
                case "cutline":
                {
                    // 재단선 예고: 점선이 그어지며 점점 밝아짐 (끝에 가위 표시)
                    Vector2 to = C(fx.toX, fx.toY);
                    float k = Mathf.Clamp01(age * 1.6f);
                    Vector2 end = Vector2.Lerp(at, to, k);
                    painter.Line(Layer.Effects, at, end, 3f, Painter.Alpha(c.core, .5f + .5f * age), dashed: true);
                    painter.Line(Layer.Effects, at, end, 9f, Painter.Alpha(c.glow, .12f + .2f * age), additive: true);
                    Vector2 dir = (to - at).normalized, side = new Vector2(-dir.y, dir.x);
                    painter.Line(Layer.Effects, end - dir * 10 + side * 7, end + dir * 6, 2f, Painter.Alpha(Color.white, .8f));
                    painter.Line(Layer.Effects, end - dir * 10 - side * 7, end + dir * 6, 2f, Painter.Alpha(Color.white, .8f));
                    break;
                }
                case "cut":
                {
                    // 재단: 선을 따라 굵은 칼날이 지나가고 사라짐
                    Vector2 to = C(fx.toX, fx.toY);
                    float w = 22 * fade;
                    painter.Blade(Layer.Effects, at, to, w, Painter.Alpha(c.glow, fade), true);
                    painter.Blade(Layer.Effects, at, to, w * .35f, Painter.Alpha(Color.white, fade), true);
                    if (effectsDt > 0 && age < .25f)
                        for (int i = 0; i < 6; i++)
                        {
                            Vector2 q = Vector2.Lerp(at, to, MythicRand());
                            particles.Emit(ParticleKind.Spark, q, new Vector2((MythicRand() - .5f) * 160, -60 - MythicRand() * 120), .5f, c.core, 2f);
                        }
                    break;
                }
                case "block":
                {
                    float ring = 40 + 30 * age;
                    painter.Ellipse(Layer.Effects, at - new Vector2(0, 40), ring, ring * 1.2f, Painter.Alpha(Color.white, fade), 4 * fade + .5f, additive: true);
                    break;
                }
                case "counter":
                {
                    Vector2 to = C(fx.toX, fx.toY) - new Vector2(0, 24);
                    painter.Blade(Layer.Effects, at - new Vector2(0, 40), to, 8 * fade, Painter.Alpha(c.core, fade), true);
                    break;
                }
                case "spark":
                {
                    if (effectsDt > 0 && age < .05f)
                    {
                        float a = -Mathf.PI / 2 + (MythicRand() - .5f) * 2;
                        particles.Emit(ParticleKind.Glint, at - new Vector2(0, 40), new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 90, .5f, c.core, 1.6f);
                    }
                    break;
                }
                case "hoop":
                {
                    // 수놓기: 삼각형 둘레에 금실 땀이 둘리고, 안이 금빛으로 찼다 터진다
                    if (fx.data is Vector2[] tri && tri.Length == 3)
                    {
                        Vector2 a = C(tri[0].x, tri[0].y), b = C(tri[1].x, tri[1].y), d = C(tri[2].x, tri[2].y);
                        Vector2 mid = (a + b + d) / 3;
                        float grow = 1 + .25f * age;
                        Vector2 A2 = mid + (a - mid) * grow, B2 = mid + (b - mid) * grow, D2 = mid + (d - mid) * grow;
                        mythicPts.Clear(); mythicPts.Add(A2); mythicPts.Add(B2); mythicPts.Add(D2); mythicPts.Add(A2);
                        painter.Line(Layer.Effects, mythicPts, 10 * fade + 2, Painter.Alpha(c.glow, fade * .5f), additive: true);
                        painter.Line(Layer.Effects, mythicPts, 3, Painter.Alpha(c.core, fade), dashed: true);
                        // 안쪽을 가로지르는 땀 (수놓은 면)
                        for (int i = 1; i < 6; i++)
                        {
                            float t = i / 6f;
                            painter.Line(Layer.Effects, Vector2.Lerp(A2, B2, t), Vector2.Lerp(A2, D2, t), 1.6f, Painter.Alpha(c.core, fade * .7f), additive: true);
                        }
                        if (effectsDt > 0 && age < .15f)
                            for (int i = 0; i < 10; i++)
                            {
                                float an = MythicRand() * Mathf.PI * 2;
                                particles.Emit(ParticleKind.Spark, mid, new Vector2(Mathf.Cos(an), Mathf.Sin(an) * .6f) * (100 + MythicRand() * 160), .6f, c.core, 2.2f);
                            }
                        if (!string.IsNullOrEmpty(fx.text))
                            Text?.Label(fx.text, mid - new Vector2(0, 30 + 20 * age), 26, Painter.Alpha(c.core, fade), Painter.Alpha(new Color(.1f, .06f, .08f), fade), 3, 1 + .4f * Mathf.Exp(-age * 10), 0, true);
                    }
                    break;
                }
                case "spool":
                {
                    // 되감기: 반경에서 한 점으로 감겨 드는 나선 실
                    float radius = fx.data is float rad ? rad : 240;
                    Vector2 hero0 = C(fx.toX, fx.toY);
                    float k = 1 - fade * fade;
                    for (int s = 0; s < 3; s++)
                    {
                        mythicPts.Clear();
                        for (int i = 0; i <= 30; i++)
                        {
                            float t = i / 30f;
                            float ang = s * Mathf.PI * 2 / 3 + t * Mathf.PI * 3 + age * 8;
                            float rr = radius * (1 - t) * (1 - k * .7f);
                            mythicPts.Add(at + new Vector2(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr * Space.Proj));
                        }
                        painter.Line(Layer.Effects, mythicPts, 2.4f, Painter.Alpha(c.core, fade), additive: true);
                    }
                    painter.Ellipse(Layer.Ground, hero0, radius * (1 - k * .3f), radius * (1 - k * .3f) * Space.Proj, Painter.Alpha(c.glow, fade * .5f), 2, additive: true);
                    painter.Ellipse(Layer.Effects, at, 10 + 8 * Mathf.Sin(age * 20), 8, Painter.Alpha(Color.white, fade), additive: true);
                    break;
                }
                case "name":
                {
                    Color set = fx.color ?? c.core;
                    float ring = 30 + 120 * (1 - fade);
                    painter.Ellipse(Layer.Ground, at, ring, ring * Space.Proj, Painter.Alpha(set, fade), 4 * fade + 1, additive: true);
                    painter.Ellipse(Layer.Effects, at - new Vector2(0, 40), ring * .6f, ring * .6f, Painter.Alpha(set, fade * .5f), 2, additive: true);
                    break;
                }
            }
        }
    }
}
