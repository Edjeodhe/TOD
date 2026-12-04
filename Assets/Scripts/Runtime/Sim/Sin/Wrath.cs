// 28차-wrath: 분노(IRA) '타오르는 바늘'. 그리기는 View/Sin/Wrath.cs. 설계: 기획서/20261130_세트·아이템 재구성 설계.md '분노'.
// 세트(2/4/6/8개): 바늘이 박히면 화상 1겹(겹당 초당 values[0]). 화상 걸린 적을 당기면 남은 화상 피해(초당 × 남은 시간) × values[1] 이
//   반경 values[2] 안에서 터진다. 연속 폭발 hits 번(0.15초 간격, 두 번째 × values[10], 세 번째부터 × values[11]), 6개부터 폭발이 반경 안 적에게 화상 1겹을 옮긴다.
//   29차: 한 적은 같은 순간(0.075초) 맞은 폭발 중 가장 큰 것 하나만 받는다. 불기둥이 터뜨리는 둘레 적은 한 번씩만 터진다.
//   내 체력 values[5] 아래면 폭발 × values[6]. 8개 '불기둥': 화상 values[7]겹 이상인 적을 당기면 values[8]초 동안 values[9]타 +
//   그 둘레 화상 적이 모두 터진다.
// 화상 상태는 공용 Enemy.burnDps / burnTime (UpdateStatus 가 초당 피해 · 숫자 · 불씨 입자를 맡음) + 이 파일의 겹 수(WrathMark).
// 특성만 있고 세트가 꺼졌을 때: 바늘이 박혀도 기본 화상은 없고(특성이 화상을 걸 때만), 화상 · 폭발 수치는 2개 단계 값(1번 폭발)으로 돈다.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    // 적 하나의 분노 상태 (Combat.SinCtx.EnemyState, 풀에서 꺼낼 때 비움)
    public sealed class WrathMark
    {
        public int stacks;          // 화상 겹
        public float ring;          // 불의 고리: 다음 겹까지 남은 시간
        public float volcano;       // 화산 골무: 다음 작은 폭발까지
        public int flameTrail = -1; // 화염 대쉬 신: 이미 탄 불길 번호
        public float blewAt = -99;  // 마지막으로 터진 시각 (숯 실밥: 막 터진 적도 화상 걸린 적으로 셈)
        public float hitAt = -99, hitTaken; // 29차: 같은 순간 폭발은 가장 큰 것 하나만 (WrathRun.clock 기준 시각, 그 순간 이미 받은 폭발 피해)
    }

    // 예약된 폭발 한 번 (0.15초 간격 연속 폭발)
    public sealed class WrathBurst
    {
        public Enemy src;           // 터지는 적 (죽거나 사라지면 null, 자리는 x, y 에 남음)
        public float x, y, amount, radius, delay;
        public int index, total, chain;
        public bool transfer;
    }

    // 불기둥: 0.5초 동안 5타
    public sealed class WrathPillar
    {
        public Enemy src;
        public float x, y, damage, radius, interval, next;
        public int left;
    }

    // 화염 대쉬 신 불길 한 점
    public sealed class WrathFlame { public float x, y, time; public int trail; }

    // 등반 하나의 분노 상태 (Combat.SinCtx.RunState)
    public sealed class WrathRun
    {
        public readonly List<WrathBurst> bursts = new();
        public readonly List<WrathPillar> pillars = new();
        public readonly List<WrathFlame> flames = new();
        public int trail;                       // 화염 대쉬 신: 대쉬마다 번호
        public float flameEmit;
        public bool phoenixUsed;                // 불사조 깃털 (등반당 1번)
        public float phoenixLeft;               // 부활 뒤 연속 폭발 + 남은 시간
        public float howl;                      // 울부짖는 재봉틀: 다음 폭발 + 비율
        public int ribbon;                      // 불티 리본: 다음 바늘 화상 겹
        public float gloveWindow, gloveHealed;  // 그을린 장갑: 1초 창의 회복량
        public int eventsSeen, needlesBefore;   // 울부짖는 재봉틀: 헛당기기 알아채기
        public float clock;                     // 29차: 이 파일의 시계 (Update dt 합, 같은 순간 판정)
    }

    public partial class Combat
    {
        sealed class WrathSin : SinSet
        {
            public override Element Element => Element.Wrath;

            public const float BurnTime = 3f;      // 화상 지속 (초, 겹을 얹을 때마다 새로)
            public const int MaxStacks = 30;
            public const float BurstGap = .15f;    // 연속 폭발 간격
            public const float Moment = .075f;     // 29차: 이 안에 맞은 폭발들은 '같은 순간' — 한 적은 그중 가장 큰 것 하나만 받음
            const float SmallBlast = .55f;         // 작은 폭발(지옥불 · 화산) 반경 비율

            // ---------------------------------------------------------------- 단계 수치 (특성만 있으면 2개 단계 값)

            static float Base(SinCtx c, int i)
            {
                if (c.On) return c.Value(i);
                float[] v = c.def.tiers != null && c.def.tiers.Length > 0 ? c.def.tiers[0].values : null;
                return v != null && i < v.Length ? v[i] : 0;
            }

            static float HpRatio(SinCtx c) => c.r.hp / Mathf.Max(1, c.r.maxHp);

            // 겹당 초당 화상 (그을린 골무, 피 묻은 천)
            public static float PerStack(SinCtx c)
            {
                float k = 1 + c.Arg("scorchedThimble");
                if (c.Has("bloodyCloth") && HpRatio(c) < c.Arg("bloodyCloth", 0)) k += c.Arg("bloodyCloth", 1);
                return Base(c, 0) * k;
            }

            public static float Duration(SinCtx c) => BurnTime + c.Arg("matchNeedle");
            public static float Radius(SinCtx c) => Base(c, 2) * (1 + c.Arg("heatedShears"));
            public static int Bursts(SinCtx c) => Mathf.Max(1, c.On ? c.Hits : 1) + (c.RunState<WrathRun>().phoenixLeft > 0 ? Mathf.RoundToInt(c.Arg("phoenixFeather", 2)) : 0);
            static bool Transfer(SinCtx c) => c.On && c.Value(4) > 0;

            // 폭발 배율: 단계 배율 × 화난 매듭 × 낮은 체력(세트) × 피 묻은 가위 × 불꽃 실타래(결박) × 울부짖는 재봉틀
            public static float BlastScale(SinCtx c, bool bound)
            {
                float k = Base(c, 1) * (1 + c.Arg("angryKnot"));
                if (c.On && HpRatio(c) < c.Value(5)) k *= Mathf.Max(1, c.Value(6));
                if (c.Has("bloodyShears") && HpRatio(c) <= c.Arg("bloodyShears", 0)) k *= Mathf.Max(1, c.Arg("bloodyShears", 1));
                if (bound && c.Has("flameSkein")) k *= Mathf.Max(1, c.Arg("flameSkein"));
                return k * (1 + c.RunState<WrathRun>().howl);
            }

            // ---------------------------------------------------------------- 화상 겹

            public static int Stacks(SinCtx c, Enemy e) => c.EnemyStateOrNull<WrathMark>(e)?.stacks ?? 0;

            public static void AddStacks(SinCtx c, Enemy e, int n)
            {
                if (e == null || e.hp <= 0 || n <= 0) return;
                WrathMark m = c.EnemyState<WrathMark>(e);
                if (e.burnTime <= 0) m.stacks = 0;
                m.stacks = Mathf.Min(MaxStacks, m.stacks + n);
                e.burnTime = Duration(c);
                e.burnDps = m.stacks * PerStack(c);
            }

            // 남은 화상 피해 (초당 × 남은 시간)
            static float Remaining(Enemy e) => e.burnTime > 0 ? e.burnDps * e.burnTime : 0;

            static void Clear(SinCtx c, Enemy e)
            {
                WrathMark m = c.EnemyState<WrathMark>(e);
                m.stacks = 0;
                m.blewAt = c.r.time;
                e.burnDps = 0; e.burnTime = 0; e.dotPending = 0;
            }

            // ---------------------------------------------------------------- 폭발

            // 29차: 연속 폭발 k 번째(0부터) 피해 배율. 첫 번째 1, 두 번째 values[10], 세 번째부터 values[11] (값이 없으면 1 = 예전처럼 매번 같은 피해)
            public static float Falloff(SinCtx c, int k)
            {
                if (k <= 0) return 1;
                float v = Base(c, k == 1 ? 10 : 11);
                return v > 0 ? v : 1;
            }

            // 화상 걸린 적 e 의 남은 화상이 한꺼번에 터진다 (연속 폭발 예약). 화상이 없으면 false.
            // single = 한 번만 (29차: 불기둥이 둘레 화상 적을 터뜨릴 때 — 그 하나하나가 다시 연속 폭발하면 이펙트·피해가 적 수만큼 불어남)
            public static bool Explode(SinCtx c, Enemy e, bool bound, int chain, bool single = false)
            {
                if (Stacks(c, e) <= 0 || e.burnTime <= 0) return false;
                WrathRun run = c.RunState<WrathRun>();
                float amount = Remaining(e) * BlastScale(c, bound);
                run.howl = 0;
                Clear(c, e);
                int n = single ? 1 : Bursts(c);
                float radius = Radius(c);
                for (int i = 0; i < n; i++)
                    run.bursts.Add(new WrathBurst { src = e, x = e.x, y = e.y, amount = amount * Falloff(c, i), radius = radius, delay = i * BurstGap, index = i, total = n, chain = i == 0 ? chain : 0, transfer = Transfer(c) });
                // 불티 단추: 다른 적에게 불티가 튀어 화상 1겹
                int sparks = Mathf.RoundToInt(c.Arg("sparkButton"));
                if (sparks > 0)
                {
                    Combat cb = c.combat;
                    List<Enemy> others = c.r.enemies.Where(o => o.hp > 0 && o != e).OrderBy(o => Distance(o, e)).Take(sparks).ToList();
                    foreach (Enemy o in others)
                    {
                        AddStacks(c, o, 1);
                        Fx fx = Show(c, "spark", e.x, e.y, .35f, 1);
                        fx.toX = o.x; fx.toY = o.y; fx.lift = cb.EnemyHeight(e) * .5f; fx.angle = cb.EnemyHeight(o) * .5f;
                    }
                }
                // 불티 리본: 다음 바늘이 화상 n겹
                if (c.Has("sparkRibbon")) run.ribbon = Mathf.RoundToInt(c.Arg("sparkRibbon"));
                return true;
            }

            void Detonate(SinCtx c, WrathBurst b)
            {
                Combat cb = c.combat;
                RunState r = c.r;
                if (b.src != null && b.src.hp > 0) { b.x = b.src.x; b.y = b.src.y; }
                var at = new Point(b.x, b.y);
                List<Enemy> near = r.enemies.Where(o => o.hp > 0 && (o == b.src || Distance(o, at) <= b.radius + o.radius)).ToList();
                int chain = b.chain;
                float now = c.RunState<WrathRun>().clock;
                foreach (Enemy o in near)
                {
                    bool burning = o != b.src && Stacks(c, o) > 0 && o.burnTime > 0;
                    // 29차: 같은 순간 여러 폭발에 닿으면 가장 큰 것 하나만 (먼저 맞은 것보다 크면 그 차이만 더)
                    WrathMark mark = c.EnemyState<WrathMark>(o);
                    float amount = b.amount;
                    if (now - mark.hitAt < Moment) { amount = Mathf.Max(0, b.amount - mark.hitTaken); mark.hitTaken = Mathf.Max(mark.hitTaken, b.amount); }
                    else { mark.hitAt = now; mark.hitTaken = b.amount; }
                    if (amount > 0) cb.DamageEnemy(r, o, amount, Element.Wrath, true, cb.EnemyHeight(o) * .6f);
                    if (o.hp <= 0 || o == b.src) continue;
                    // 연쇄 도화선: 다른 화상 적에 닿으면 그 적도 터짐
                    if (burning && chain > 0) { chain--; Explode(c, o, false, 0); continue; }
                    if (b.transfer) AddStacks(c, o, 1);
                }
                // 그을린 장갑: 폭발마다 체력, 초당 상한
                if (c.Has("scorchedGlove"))
                {
                    WrathRun run = c.RunState<WrathRun>();
                    float cap = c.Arg("scorchedGlove", 1);
                    float heal = Mathf.Min(c.Arg("scorchedGlove", 0), cap - run.gloveHealed);
                    if (heal > 0) { run.gloveHealed += cb.HealPlayer(r, heal); }
                }
                // 타격감: 터질 때마다 조금 더 (짧은 멈춤 + 흔들림, 프레임 스톱 아님)
                FeelConfig F = cb.F;
                r.shake = Mathf.Max(r.shake, F.shakeBase * (.6f + .3f * b.index));
                r.freeze = Mathf.Max(r.freeze, F.stickFreeze * (1 + .6f * b.index));
                cb.Event(r, "hit", Mathf.Max(1, near.Count));
                Fx fx = Show(c, "burst", b.x, b.y, .5f, b.radius);
                fx.pop = b.index; fx.data = b.total; fx.seed = r.random() * 100;
            }

            // 불기둥 한 타
            void PillarHit(SinCtx c, WrathPillar p)
            {
                Combat cb = c.combat;
                RunState r = c.r;
                if (p.src != null && p.src.hp > 0) { p.x = p.src.x; p.y = p.src.y; }
                var at = new Point(p.x, p.y);
                foreach (Enemy o in r.enemies.Where(o => o.hp > 0 && (o == p.src || Distance(o, at) <= p.radius * .5f + o.radius)).ToList())
                    cb.DamageEnemy(r, o, p.damage, Element.Wrath, true, cb.EnemyHeight(o) * .8f);
                r.shake = Mathf.Max(r.shake, cb.F.shakeBase * .7f);
                cb.Event(r, "hit", 1);
            }

            static Fx Show(SinCtx c, string tag, float x, float y, float time, float size)
            {
                Fx fx = c.combat.Spawn(c.r, FxKind.Sin, x, y, new FxSpec { time = time, size = size, alpha = 1 });
                fx.element = Element.Wrath; fx.tag = tag; fx.lift = 0;
                return fx;
            }

            // 작은 폭발 (지옥불 재봉틀 · 화산 골무): 화상은 그대로 두고 그 자리와 둘레에 한 번
            void SmallBurst(SinCtx c, Enemy e, float amount)
            {
                Combat cb = c.combat;
                float radius = Radius(c) * SmallBlast;
                foreach (Enemy o in c.r.enemies.Where(o => o.hp > 0 && (o == e || Distance(o, e) <= radius + o.radius)).ToList())
                    cb.DamageEnemy(c.r, o, amount, Element.Wrath, true, cb.EnemyHeight(o) * .6f);
                c.r.shake = Mathf.Max(c.r.shake, cb.F.stickShake);
                Show(c, "pop", e.x, e.y, .35f, radius).seed = c.r.random() * 100;
            }

            // ---------------------------------------------------------------- 진입점

            public override void OnRoundStart(SinCtx c)
            {
                WrathRun run = c.RunState<WrathRun>();
                run.bursts.Clear(); run.pillars.Clear(); run.flames.Clear();
                run.eventsSeen = c.r.events.Count;
            }

            public override void OnStick(SinCtx c, Strand needle, Enemy e)
            {
                WrathRun run = c.RunState<WrathRun>();
                int n = c.On ? 1 : 0;
                if (c.Has("emberPin") && c.r.random() < c.Arg("emberPin", 0)) n += Mathf.RoundToInt(c.Arg("emberPin", 1));
                if (run.ribbon > 0) { n += run.ribbon; run.ribbon = 0; }
                if (c.Has("hellfireMachine"))
                {
                    n += Mathf.RoundToInt(c.Arg("hellfireMachine"));
                    SmallBurst(c, e, Base(c, 0) * 2 * (1 + c.Arg("scorchedThimble")));
                }
                AddStacks(c, e, n);
            }

            public override void OnPullHit(SinCtx c, PullHit hit)
            {
                Enemy e = hit.enemy;
                int stacks = Stacks(c, e);
                if (stacks <= 0 || e.burnTime <= 0) return;
                // 8개 불기둥: 화상 values[7]겹 이상이면 기둥 + 둘레 화상 적 모두 터짐 (둘레 적은 한 번씩만, 29차)
                if (c.Power && stacks >= c.Value(7, 5))
                {
                    WrathRun run = c.RunState<WrathRun>();
                    int hits = Mathf.Max(1, Mathf.RoundToInt(c.Value(9, 5)));
                    float radius = Radius(c);
                    run.pillars.Add(new WrathPillar { src = e, x = e.x, y = e.y, damage = stacks * PerStack(c), radius = radius, interval = c.Value(8, .5f) / hits, next = 0, left = hits });
                    Show(c, "pillar", e.x, e.y, c.Value(8, .5f) + .35f, radius).seed = c.r.random() * 100;
                    foreach (Enemy o in c.r.enemies.Where(o => o != e && Distance(o, e) <= radius * 1.5f + o.radius).ToList()) Explode(c, o, false, 0, true);
                }
                Explode(c, e, hit.bound, Mathf.RoundToInt(c.Arg("chainFuse")));
            }

            public override void OnPullEnd(SinCtx c, PullInfo pull)
            {
                // 성난 바늘꽂이: 터진 적(살아 있으면)에게 바늘 n개가 박힌 채 남음 (덤 바늘 = 털실을 돌려주지 않음)
                int keep = Mathf.RoundToInt(c.Arg("angryCushion"));
                if (keep <= 0) return;
                WrathRun run = c.RunState<WrathRun>();
                foreach (PullHit h in pull.hits)
                {
                    Enemy e = h.enemy;
                    if (e.hp <= 0 || !run.bursts.Any(b => b.src == e && b.index == 0)) continue;
                    Strand from = h.strands?.FirstOrDefault();
                    for (int i = 0; i < keep; i++)
                        c.r.strands.Add(new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck, element = from?.element ?? c.r.element, anchor = null, birth = c.r.time, landed = c.r.time, extra = true, bite = from?.bite ?? Vector2.zero });
                }
            }

            public override void OnKill(SinCtx c, Enemy e)
            {
                // 숯 실밥: 화상 걸린 적을 처치하면 둘레 적 화상
                if (!c.Has("charcoalStitch")) return;
                WrathMark mark = c.EnemyStateOrNull<WrathMark>(e);
                bool burned = e.burnTime > 0 || mark != null && (mark.stacks > 0 || c.r.time - mark.blewAt < 1f);
                if (!burned) return;
                int n = Mathf.RoundToInt(c.Arg("charcoalStitch"));
                float radius = Radius(c);
                foreach (Enemy o in c.r.enemies.Where(o => o != e && o.hp > 0 && Distance(o, e) <= radius + o.radius).ToList()) AddStacks(c, o, n);
                Show(c, "pop", e.x, e.y, .3f, radius * .6f);
            }

            public override void OnDash(SinCtx c)
            {
                if (!c.Has("flameDashShoes")) return;
                WrathRun run = c.RunState<WrathRun>();
                run.trail++;
                run.flameEmit = 0;
            }

            public override bool OnDeath(SinCtx c)
            {
                // 불사조 깃털: 등반당 1번, 체력 30% 로 부활 + 둘레 화상 모두 터짐 + 10초 동안 연속 폭발 +2
                if (!c.Has("phoenixFeather")) return false;
                WrathRun run = c.RunState<WrathRun>();
                if (run.phoenixUsed) return false;
                run.phoenixUsed = true;
                RunState r = c.r;
                Combat cb = c.combat;
                r.hp = Mathf.Max(1, Round(r.maxHp * c.Arg("phoenixFeather", 0)));
                run.phoenixLeft = c.Arg("phoenixFeather", 1);
                Player p = r.player;
                p.hurt = Mathf.Max(p.hurt, 1.5f);   // 되살아난 순간 잠깐 무적
                float radius = Radius(c) * 2.2f;
                foreach (Enemy o in r.enemies.Where(o => o.hp > 0 && Distance(o, p) <= radius + o.radius).ToList())
                {
                    if (!Explode(c, o, false, 0)) AddStacks(c, o, 3);
                }
                r.shake = Mathf.Max(r.shake, cb.F.shakeMax);
                r.flash = Mathf.Max(r.flash, cb.F.flashMax);
                Show(c, "phoenix", p.x, p.y, 1.2f, radius);
                cb.Event(r, "bind");
                return true;
            }

            public override void Update(SinCtx c, float dt)
            {
                RunState r = c.r;
                WrathRun run = c.RunState<WrathRun>();
                run.clock += dt;
                run.phoenixLeft = Mathf.Max(0, run.phoenixLeft - dt);
                run.gloveWindow += dt;
                if (run.gloveWindow >= 1) { run.gloveWindow = 0; run.gloveHealed = 0; }

                // 울부짖는 재봉틀: 헛당기기(바늘이 있었는데 아무도 못 맞힘 = 문구 없는 pull 이벤트)
                if (run.eventsSeen > r.events.Count) run.eventsSeen = 0;
                for (int i = run.eventsSeen; i < r.events.Count; i++)
                    if (r.events[i].type == "pull" && r.events[i].message == null && c.Has("howlingMachine"))
                    {
                        int refund = run.needlesBefore / 2;   // 당길 때 절반(올림)을 이미 돌려받았으므로 나머지
                        r.yarn = Mathf.Min(c.combat.YarnMax(r), r.yarn + refund);
                        run.howl += c.Arg("howlingMachine");
                        Show(c, "howl", r.player.x, r.player.y, .6f, 1);
                    }
                run.eventsSeen = r.events.Count;
                run.needlesBefore = r.strands.Count(s => !s.extra);

                // 겹 정리 + 지금 배율로 초당 화상 맞추기 (피 묻은 천은 체력에 따라 바뀜)
                float per = PerStack(c);
                bool ring = c.Has("ringOfFire"), volcano = c.Has("volcanoThimble");
                float ringRadius = RingRadius;
                Player hero = r.player;
                foreach (Enemy e in r.enemies.ToList())
                {
                    if (e.hp <= 0) continue;
                    WrathMark m = c.EnemyStateOrNull<WrathMark>(e);
                    if (m != null && m.stacks > 0)
                    {
                        if (e.burnTime <= 0) m.stacks = 0;
                        else e.burnDps = m.stacks * per;
                    }
                    // 불의 고리: 닿는 적은 0.5초마다 1겹
                    if (ring && Distance(e, hero) <= ringRadius + e.radius)
                    {
                        m ??= c.EnemyState<WrathMark>(e);
                        m.ring -= dt;
                        if (m.ring <= 0) { m.ring = c.Arg("ringOfFire", 0); AddStacks(c, e, Mathf.RoundToInt(c.Arg("ringOfFire", 1))); }
                    }
                    // 화산 골무: 8겹 이상은 1초마다 작게 터짐
                    if (volcano && m != null && m.stacks >= c.Arg("volcanoThimble", 0))
                    {
                        m.volcano -= dt;
                        if (m.volcano <= 0) { m.volcano = c.Arg("volcanoThimble", 1); SmallBurst(c, e, e.burnDps); }
                    }
                }

                // 화염 대쉬 신: 대쉬하는 동안 길에 불길, 닿은 적 화상 n겹 (불길 하나에 한 번)
                if (c.Has("flameDashShoes"))
                {
                    if (hero.dash > 0)
                    {
                        run.flameEmit -= dt;
                        if (run.flameEmit <= 0) { run.flameEmit = .025f; run.flames.Add(new WrathFlame { x = hero.x, y = hero.y, time = FlameLife, trail = run.trail }); }
                    }
                    int n = Mathf.RoundToInt(c.Arg("flameDashShoes"));
                    foreach (WrathFlame f in run.flames)
                    {
                        var at = new Point(f.x, f.y);
                        foreach (Enemy e in r.enemies.Where(o => o.hp > 0 && Distance(o, at) <= FlameRadius + o.radius).ToList())
                        {
                            WrathMark m = c.EnemyState<WrathMark>(e);
                            if (m.flameTrail == f.trail) continue;
                            m.flameTrail = f.trail;
                            AddStacks(c, e, n);
                        }
                    }
                    run.flames.RemoveAll(f => (f.time -= dt) <= 0);
                }
                else run.flames.Clear();

                // 연속 폭발 · 불기둥
                for (int i = 0; i < run.bursts.Count; i++)
                {
                    WrathBurst b = run.bursts[i];
                    if (b.src != null && (b.src.hp <= 0 || !r.enemies.Contains(b.src))) b.src = null;
                    if ((b.delay -= dt) > 0) continue;
                    run.bursts.RemoveAt(i--);
                    Detonate(c, b);
                }
                for (int i = 0; i < run.pillars.Count; i++)
                {
                    WrathPillar p = run.pillars[i];
                    if (p.src != null && (p.src.hp <= 0 || !r.enemies.Contains(p.src))) p.src = null;
                    if ((p.next -= dt) > 0) continue;
                    p.next += p.interval;
                    PillarHit(c, p);
                    if (--p.left <= 0)
                    {
                        run.pillars.RemoveAt(i--);
                        // 12-02 사용자: 마지막 타 뒤 '펑' 하고 화산이 터지는 그림 (피해는 그대로, 흔들림 · 섬광만)
                        r.shake = Mathf.Max(r.shake, c.combat.F.shakeMax * .8f);
                        r.flash = Mathf.Max(r.flash, c.combat.F.flashMax * .5f);
                        Show(c, "erupt", p.x, p.y, .95f, p.radius).seed = r.random() * 100;
                        c.combat.Event(r, "hit", 2);
                    }
                }
            }

            public const float RingRadius = 95f;     // 불의 고리 반경 (주인공 둘레, 전투장 px)
            public const float FlameRadius = 26f;    // 화염 대쉬 길 폭
            public const float FlameLife = 1.6f;     // 불길이 남는 시간
        }

        // 테스트 · 그리기용 창 (분노 상태 읽기)
        public static float WrathBurnTime => WrathSin.BurnTime;
        public static float WrathBurstGap => WrathSin.BurstGap;
        public static float WrathRingRadius => WrathSin.RingRadius;
        public static float WrathFlameRadius => WrathSin.FlameRadius;
        public static float WrathFlameLife => WrathSin.FlameLife;
    }
}
