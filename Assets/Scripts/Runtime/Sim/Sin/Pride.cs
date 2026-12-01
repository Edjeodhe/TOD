// 28차-pride: 교만(SUPERBIA) '왕관 착용'. 그리기는 View/Sin/Pride.cs (왕관 = 주인공 머리 위, 남은 시간 원호, 금빛 별, 충격파).
// 일정 간격마다 주인공 머리 위에 왕관이 저절로 씌워진다(간격 · 지속 = 단계값, 간격은 왕관이 벗겨진 뒤부터 셈).
// 쓴 동안: 당기기 피해 +values[2](PullScale), 이동 +values[3](MoveScale), 받는 피해 -values[4](TakenScale),
// 바늘이 적에게 맞을(박힐) 때마다 금빛 별 hits 개가 튀어 둘레의 다른 적(없으면 같은 적)을 1타씩 친다.
// 쓴 동안 처치하면 자만 +1(라운드 끝까지 교만 피해 = 당기기 · 별 +values[5] 씩).
// 8개 새 능력 '대관식': 쓰는 순간 둘레 금빛 충격파(밀쳐내고 공용 e.stunTime values[6] 초), 쓴 동안 처치마다 왕관 시간 +values[7] (최대 +values[8]).
// 특성 조각만 달았을 때(세트 없음): 왕관은 1단계 간격 · 지속(12초 / 5초)으로 돌지만 세트 효과(피해 · 이동 · 받는 피해 · 별 · 자만)는 없다.
// '왕관 쓴 동안' 특성은 그 왕관에 붙고, 별을 '만드는' 특성(대관식 바늘 · 금빛 행차 · 군림하는 손 · 거울의 방 · 폭군의 홀)은 그대로 별을 낸다.
// 진입점 목록과 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public partial class Combat
    {
        // 날고 있는 금빛 별 하나 (전투장 논리 좌표, z = 바닥 위 높이 캔버스 px)
        public class PrideStar
        {
            public float x, y, z, sx, sy, sz;
            public Enemy target;
            public float t, dur, arc, bulge, delay, age, seed;
            public bool rain, flying;
            public readonly List<Vector3> trail = new();
        }

        // 교만 등반 상태 (c.RunState<PrideState>())
        public class PrideState
        {
            public float wait = -1;            // 다음 왕관까지 (−1 = 아직 안 정함)
            public float crown, crownMax;      // 왕관 남은 시간 / 이번 왕관 전체 (대관식 연장 포함)
            public float bonus;                // 대관식으로 늘린 시간 (이번 왕관)
            public float small, smallMax;      // 두 개의 왕관: 작은 왕관 남은 시간
            public float worn;                 // 이번 왕관을 쓴 뒤 지난 시간 (그리기: 내려앉음 · 번쩍)
            public float off = 9;              // 왕관이 벗겨진 뒤 지난 시간 (그리기: 사라짐)
            public float gilt;                 // 금테 골무: 이동 속도 남은 시간
            public int stacks;                 // 자만
            public int stackFloor = -1;        // 영광의 망토: 자만을 쌓은 층
            public int mirror;                 // 거울의 방: 이번 왕관에서 맞힌 수
            public int crowns, launched, starHits, stuns;   // 이번 등반 합계 (테스트 · 개발)
            public float lastFreeze = -9;
            public int frameHits;
            public readonly List<PrideStar> stars = new();
            public readonly HashSet<Enemy> dashHit = new();
            public bool Worn => crown > 0 || small > 0;
        }

        // ---------------------------------------------------------------- 테스트 · 개발용 창

        public PrideState PrideOf(RunState r) => SinContext(r, Element.Pride)?.RunState<PrideState>();
        // 지금 왕관 세기 (1 = 왕관, 두 개의 왕관 작은 왕관 = 그 비율, 0 = 안 씀)
        public float PrideCrownPower(RunState r)
        {
            SinCtx c = SinContext(r, Element.Pride);
            return c == null ? 0 : PrideSin.Power(c);
        }
        // 지금 판에서 별 하나가 적 e 에게 줄 피해
        public float PrideStarDamage(RunState r)
        {
            SinCtx c = SinContext(r, Element.Pride);
            return c == null ? 0 : PrideSin.StarDamage(c);
        }
        // 개발 · 캡처: 왕관을 바로 씌움
        public void PrideCrownNow(RunState r)
        {
            SinCtx c = SinContext(r, Element.Pride);
            if (c != null) PrideSin.PutOn(c);
        }

        sealed class PrideSin : SinSet
        {
            public override Element Element => Element.Pride;

            const float FirstWait = 3;         // 라운드 시작 뒤 첫 왕관 (간격이 더 짧으면 간격)
            const float MinInterval = 3;
            const float StarShare = .6f;       // 별 한 타 = 실 피해 × 60%
            const float StarRange = 320, StarSpeed = 950, StarMin = .16f, StarMax = .38f;
            const float RainHeight = 420, RainFall = .3f;
            public const float ShockRadius = 190, ShockPush = 120, FallRadius = 170;
            const int RainMax = 16;

            static PrideState S(SinCtx c) => c.RunState<PrideState>();
            static SetTier Base(SinCtx c) => c.Tier ?? (c.def.tiers != null && c.def.tiers.Length > 0 ? c.def.tiers[0] : null);
            static float BaseValue(SinCtx c, int i, float fallback) => Base(c)?.values is float[] v && i < v.Length ? v[i] : fallback;

            public static float Interval(SinCtx c) =>
                Mathf.Max(MinInterval, BaseValue(c, 0, 12) - c.Arg("boastStitch") - c.Arg("successionCrest"));
            public static float Duration(SinCtx c) => BaseValue(c, 1, 5) + c.Arg("crownPin") + c.Arg("throneSteps");

            // 왕관 세기: 왕관 1, 작은 왕관(두 개의 왕관) = 그 비율
            public static float Power(SinCtx c)
            {
                PrideState s = S(c);
                if (s.crown > 0) return 1;
                if (s.small > 0) return Mathf.Clamp01(c.Arg("twinCrowns", 1));
                return 0;
            }

            // 자만: 라운드 끝까지(영광의 망토 = 층 끝까지) 교만 피해 +
            static float Vanity(SinCtx c) => 1 + S(c).stacks * (c.On ? c.Value(5, .01f) : .01f);

            // 높은 굽 골무: 왕관 쓴 동안 체력이 가득하면 피해 배
            static float Heel(SinCtx c, float k)
            {
                if (k <= 0 || !c.Has("highHeelThimble") || c.r.hp < c.r.maxHp - .01f) return 1;
                return 1 + (c.Arg("highHeelThimble") - 1) * k;
            }

            public static float StarDamage(SinCtx c) =>
                Mathf.Max(1, c.r.damage) * StarShare * (1 + c.Arg("silverButton")) * Vanity(c) * Heel(c, Power(c));

            // ---------------------------------------------------------------- 배율 진입점

            public override float PullScale(SinCtx c, PullHit hit)
            {
                float k = Power(c);
                float crown = k > 0 ? 1 + ((c.On ? c.Value(2) : 0) + c.Arg("polishedButton")) * k : 1;
                return Vanity(c) * crown * Heel(c, k);
            }

            public override float MoveScale(SinCtx c)
            {
                float k = Power(c);
                float m = k > 0 && c.On ? 1 + c.Value(3) * k : 1;
                if (S(c).gilt > 0) m *= 1 + c.Arg("giltThimble", 1);
                return m;
            }

            public override float TakenScale(SinCtx c, Enemy source)
            {
                float k = Power(c);
                if (k <= 0) return 1;
                return Mathf.Max(.2f, 1 - ((c.On ? c.Value(4) : 0) + c.Arg("highCollar")) * k);
            }

            public override float CritBonus(SinCtx c, PullHit hit)
            {
                float k = Power(c);
                return k > 0 ? (c.Arg("mirrorTape") + c.Arg("throneNeedle")) * k : 0;
            }

            // 깃털 펜: 왕관 쓴 동안 얻는 경험치 + (처치한 적이 떨군 경험치는 곧 줍게 되므로 '쓴 동안 얻는 것'으로 셈)
            public override float XpScale(SinCtx c) => Power(c) > 0 ? 1 + c.Arg("featherPen") : 1;

            // ---------------------------------------------------------------- 라운드 · 왕관

            public override void OnRoundStart(SinCtx c)
            {
                PrideState s = S(c);
                s.crown = s.crownMax = s.small = s.smallMax = s.bonus = s.gilt = 0;
                s.off = 9;
                s.mirror = 0;
                s.stars.Clear();
                s.wait = Mathf.Min(FirstWait, Interval(c));
                // 자만은 라운드 끝까지. 영광의 망토면 층이 바뀔 때까지
                if (!c.Has("gloryCloak") || s.stackFloor != c.r.floor) s.stacks = 0;
                s.stackFloor = c.r.floor;
            }

            public static void PutOn(SinCtx c)
            {
                RunState r = c.r;
                PrideState s = S(c);
                Player p = r.player;
                s.crown = s.crownMax = Duration(c);
                s.small = s.smallMax = 0;
                s.bonus = 0;
                s.worn = 0;
                s.mirror = 0;
                s.crowns++;
                s.gilt = c.Arg("giltThimble");
                FeelConfig F = c.combat.F;
                Emit(c, "crownOn", p.x, p.y, .7f, c.tier);
                r.shake = Mathf.Max(r.shake, F.stickShake * (.6f + .15f * c.tier));
                // 8개 대관식: 둘레 금빛 충격파 — 밀쳐내고 기절
                if (c.Power)
                {
                    Emit(c, "shock", p.x, p.y, .6f, ShockRadius);
                    foreach (Enemy e in r.enemies)
                    {
                        if (e.hp <= 0 || Hypot(e.x - p.x, (e.y - p.y) * c.combat.A.projectionY) > ShockRadius + e.radius) continue;
                        Stun(c, e, c.Value(6, 1));
                        if (!e.IsBoss) Shove(c, e, p.x, p.y, ShockPush);
                    }
                    r.shake = Mathf.Max(r.shake, F.stickShake * 1.6f);
                    r.freeze = Mathf.Max(r.freeze, F.stickFreeze * 1.2f);
                }
                // 폭군의 홀: 화면의 모든 적 기절 + 별 비
                if (c.Has("tyrantScepter"))
                {
                    List<Enemy> all = r.enemies.Where(e => e.hp > 0).ToList();
                    foreach (Enemy e in all) Stun(c, e, c.Arg("tyrantScepter"));
                    Emit(c, "scepter", p.x, p.y, .9f, 0);
                    int n = Mathf.Min(RainMax, all.Count * 2);
                    for (int i = 0; i < n; i++) Rain(c, all[i % all.Count], .12f + i * .06f);
                }
            }

            static void TakeOff(SinCtx c)
            {
                RunState r = c.r;
                PrideState s = S(c);
                Player p = r.player;
                s.crown = 0;
                s.off = 0;
                Emit(c, "crownOff", p.x, p.y, .5f, 0);
                // 쓰러진 왕좌: 벗겨질 때 둘레 적 기절
                if (c.Has("fallenThrone"))
                {
                    Emit(c, "fall", p.x, p.y, .55f, FallRadius);
                    foreach (Enemy e in r.enemies)
                        if (e.hp > 0 && Hypot(e.x - p.x, (e.y - p.y) * c.combat.A.projectionY) <= FallRadius + e.radius) Stun(c, e, c.Arg("fallenThrone"));
                    r.shake = Mathf.Max(r.shake, c.combat.F.stickShake);
                }
                // 두 개의 왕관: 작은 왕관이 몇 초 더
                if (c.Has("twinCrowns")) { s.small = s.smallMax = c.Arg("twinCrowns"); Emit(c, "twin", p.x, p.y, .5f, 0); }
                else s.wait = Interval(c);
            }

            static void Stun(SinCtx c, Enemy e, float time)
            {
                if (time <= 0) return;
                e.stunTime = Mathf.Max(e.stunTime, time * (e.IsBoss ? .3f : 1));
                e.flash = Mathf.Max(e.flash, c.combat.F.stickFlash);
                S(c).stuns++;
            }

            static void Shove(SinCtx c, Enemy e, float fromX, float fromY, float distance)
            {
                float dx = e.x - fromX, dy = e.y - fromY;
                float len = Hypot(dx, dy);
                if (len < 1) { dx = 1; dy = 0; len = 1; }
                float k = distance * Mathf.Clamp01(1.2f - len / (ShockRadius * 1.6f));   // 가까울수록 멀리
                e.yank = new Timed { x = dx / len * k, y = dy / len * k, time = .28f, max = .28f, smooth = true };
            }

            // ---------------------------------------------------------------- 별을 내는 때

            public override void OnStick(SinCtx c, Strand needle, Enemy e)
            {
                float k = Power(c);
                if (k <= 0 || e == null) return;
                PrideState s = S(c);
                float h = c.combat.EnemyHeight(e) * .55f;
                int n = c.On ? Mathf.CeilToInt(c.Hits * k) : 0;
                if (n > 0) Burst(c, e, e.x, e.y, h, n, true);
                // 군림하는 손: 다른 적 하나에게 별
                int hand = Mathf.RoundToInt(c.Arg("reigningHand"));
                if (hand > 0)
                {
                    Enemy other = Others(c, e.x, e.y, e).FirstOrDefault();
                    if (other != null) for (int i = 0; i < hand; i++) Launch(c, e.x, e.y, h, other, .05f * i);
                }
                // 거울의 방: 쓴 동안 N 번 맞히면 화면의 모든 적에게 별 한 번씩
                if (c.Has("hallOfMirrors"))
                {
                    s.mirror++;
                    if (s.mirror >= Mathf.Max(1, Mathf.RoundToInt(c.Arg("hallOfMirrors"))))
                    {
                        s.mirror = 0;
                        Player p = c.r.player;
                        Emit(c, "mirror", p.x, p.y, .6f, 0);
                        int i = 0;
                        foreach (Enemy o in c.r.enemies.Where(o => o.hp > 0).ToList()) Launch(c, p.x, p.y, 70, o, .03f * i++);
                    }
                }
            }

            // 대관식 바늘: 왕관 쓴 동안 결박 당기기하면 별 N 타
            public override void OnPullEnd(SinCtx c, PullInfo pull)
            {
                if (!pull.anyBound || Power(c) <= 0 || !c.Has("coronationNeedle")) return;
                PullHit bound = pull.hits.FirstOrDefault(h => h.bound) ?? pull.hits.FirstOrDefault();
                if (bound == null) return;
                Enemy e = bound.enemy;
                Burst(c, e, e.x, e.y, c.combat.EnemyHeight(e) * .55f, Mathf.RoundToInt(c.Arg("coronationNeedle")), true);
            }

            public override void OnDash(SinCtx c) => S(c).dashHit.Clear();

            public override void OnKill(SinCtx c, Enemy e)
            {
                PrideState s = S(c);
                if (Power(c) <= 0 || !c.On) return;
                s.stacks++;
                Fx fx = Emit(c, "vanity", e.x, e.y, .7f, s.stacks);
                fx.lift = c.combat.EnemyHeight(e);
                // 대관식: 쓴 동안 처치마다 왕관 시간 + (상한)
                if (c.Power && s.crown > 0)
                {
                    float add = Mathf.Min(c.Value(7, .5f), c.Value(8, 4) - s.bonus);
                    if (add > 0) { s.crown += add; s.crownMax += add; s.bonus += add; Emit(c, "extend", c.r.player.x, c.r.player.y, .45f, add); }
                }
            }

            // ---------------------------------------------------------------- 매 프레임

            public override void Update(SinCtx c, float dt)
            {
                RunState r = c.r;
                PrideState s = S(c);
                s.frameHits = 0;
                if (s.wait < 0) s.wait = Mathf.Min(FirstWait, Interval(c));
                s.gilt = Mathf.Max(0, s.gilt - dt);
                if (s.crown > 0)
                {
                    s.worn += dt;
                    if ((s.crown -= dt) <= 0) TakeOff(c);
                }
                else if (s.small > 0)
                {
                    s.worn += dt;
                    if ((s.small -= dt) <= 0) { s.small = 0; s.off = 0; s.wait = Interval(c); Emit(c, "crownOff", r.player.x, r.player.y, .4f, 1); }
                }
                else
                {
                    s.off += dt;
                    if ((s.wait -= dt) <= 0) PutOn(c);
                }

                // 금빛 행차: 왕관 쓴 동안 대쉬로 지나친 적에게 별
                int procession = Mathf.RoundToInt(c.Arg("goldenProcession"));
                Player p = r.player;
                if (procession > 0 && p.dash > 0 && Power(c) > 0)
                    foreach (Enemy e in r.enemies.ToList())
                    {
                        if (e.hp <= 0 || s.dashHit.Contains(e) || Hypot(e.x - p.x, e.y - p.y) > e.radius + 34) continue;
                        s.dashHit.Add(e);
                        for (int i = 0; i < procession; i++) Launch(c, p.x, p.y, 50, e, .06f * i);
                    }

                foreach (PrideStar star in s.stars.ToList()) Step(c, s, star, dt);
                s.stars.RemoveAll(k => k.target == null && !k.flying);

                // 손맛: 별이 많이 맞을수록 조금 더 흔들림, 작은 멈춤은 0.15초에 한 번
                if (s.frameHits > 0)
                {
                    FeelConfig F = c.combat.F;
                    r.shake = Mathf.Max(r.shake, F.stickShake * Mathf.Min(1.5f, .4f + .1f * Mathf.Max(1, c.tier) + .07f * s.frameHits));
                    if (r.time - s.lastFreeze > .15f && (c.tier >= 2 || s.frameHits >= 3))
                    {
                        s.lastFreeze = r.time;
                        r.freeze = Mathf.Max(r.freeze, F.stickFreeze * Mathf.Min(1, .3f + .15f * c.tier));
                    }
                }
            }

            // ---------------------------------------------------------------- 별

            // 둘레의 다른 적부터 차례로 (모자라면 같은 적)
            static void Burst(SinCtx c, Enemy from, float x, float y, float z, int n, bool sameOk)
            {
                List<Enemy> others = Others(c, x, y, from).ToList();
                for (int i = 0; i < n; i++)
                {
                    Enemy target = i < others.Count ? others[i] : from != null && from.hp > 0 && sameOk ? from : others.Count > 0 ? others[i % others.Count] : from;
                    if (target == null) return;
                    Launch(c, x, y, z, target, .05f * i);
                }
            }

            static IEnumerable<Enemy> Others(SinCtx c, float x, float y, Enemy skip) =>
                c.r.enemies.Where(e => e.hp > 0 && e != skip && Hypot(e.x - x, (e.y - y) * c.combat.A.projectionY) <= StarRange)
                    .OrderBy(e => Hypot(e.x - x, e.y - y));

            static void Launch(SinCtx c, float x, float y, float z, Enemy target, float delay)
            {
                PrideState s = S(c);
                float seed = c.r.random();
                s.stars.Add(new PrideStar
                {
                    x = x, y = y, z = z, sx = x, sy = y, sz = z, target = target, delay = delay, seed = seed, flying = true,
                    bulge = (s.launched % 2 == 0 ? 1 : -1) * (.08f + .18f * seed),
                });
                s.launched++;
            }

            static void Rain(SinCtx c, Enemy target, float delay)
            {
                PrideState s = S(c);
                s.stars.Add(new PrideStar { x = target.x, y = target.y, z = RainHeight, target = target, delay = delay, seed = c.r.random(), rain = true, flying = true, dur = RainFall });
                s.launched++;
            }

            static void Step(SinCtx c, PrideState s, PrideStar k, float dt)
            {
                RunState r = c.r;
                if (k.delay > 0) { k.delay -= dt; if (k.delay > 0) return; Begin(c, k); }
                if (k.dur <= 0) Begin(c, k);
                k.age += dt;
                if (k.target == null || k.target.hp <= 0 || !r.enemies.Contains(k.target))
                {
                    // 노리던 적이 먼저 쓰러짐: 가까운 다른 적으로, 없으면 반짝이며 사라짐
                    Enemy next = r.enemies.Where(e => e.hp > 0 && Hypot(e.x - k.x, e.y - k.y) <= StarRange).OrderBy(e => Hypot(e.x - k.x, e.y - k.y)).FirstOrDefault();
                    if (next == null) { Fizzle(c, k); return; }
                    k.target = next; k.sx = k.x; k.sy = k.y; k.sz = k.z; k.t = 0; k.dur = Time(c, k.x, k.y, next) * .8f;
                }
                Enemy t = k.target;
                k.t = Mathf.Min(1, k.t + dt / Mathf.Max(.01f, k.dur));
                if (k.rain)
                {
                    k.x = t.x; k.y = t.y;
                    k.z = Mathf.Lerp(RainHeight, c.combat.EnemyHeight(t) * .5f, k.t * k.t);
                }
                else
                {
                    float dx = t.x - k.sx, dy = t.y - k.sy, len = Hypot(dx, dy);
                    float bump = Mathf.Sin(Mathf.PI * k.t);
                    float nx = len > 0 ? -dy / len : 0, ny = len > 0 ? dx / len : 0;
                    k.x = k.sx + dx * k.t + nx * k.bulge * len * bump;
                    k.y = k.sy + dy * k.t + ny * k.bulge * len * bump;
                    k.z = Mathf.Lerp(k.sz, c.combat.EnemyHeight(t) * .5f, k.t) + k.arc * bump;
                }
                k.trail.Add(new Vector3(k.x, k.y, k.z));
                if (k.trail.Count > 8) k.trail.RemoveAt(0);
                if (k.t < 1) return;
                Hit(c, s, k, t);
                k.target = null; k.flying = false;
            }

            static void Begin(SinCtx c, PrideStar k)
            {
                if (k.rain) { k.dur = RainFall; return; }
                Enemy e = k.target;
                if (e == null) { k.dur = .2f; return; }
                k.sx = k.x; k.sy = k.y; k.sz = k.z; k.t = 0;
                k.dur = Time(c, k.x, k.y, e);
                float dist = Hypot(e.x - k.x, (e.y - k.y) * c.combat.A.projectionY);
                k.arc = Mathf.Clamp(dist * .3f, 24, 90) * (.7f + .6f * k.seed);   // 같은 적에게 되튈 때도 위로 튀어 오르게
            }

            static float Time(SinCtx c, float x, float y, Enemy e) =>
                Mathf.Clamp(Hypot(e.x - x, (e.y - y) * c.combat.A.projectionY) / StarSpeed, StarMin, StarMax);

            static void Fizzle(SinCtx c, PrideStar k)
            {
                Fx fx = Emit(c, "twinkle", k.x, k.y, .25f, k.z);
                fx.seed = k.seed; fx.rage = false;
                k.target = null; k.flying = false;
            }

            static void Hit(SinCtx c, PrideState s, PrideStar k, Enemy e)
            {
                RunState r = c.r;
                if (e.hp <= 0) { Fizzle(c, k); return; }
                Combat combat = c.combat;
                float h = combat.EnemyHeight(e);
                float dealt = combat.DamageEnemy(r, e, StarDamage(c), Element.Pride, false, h * .5f + combat.db.visual.elementNumberLift);
                Fx fx = Emit(c, "twinkle", e.x, e.y, .34f, h * .5f);
                fx.seed = k.seed; fx.rage = k.rain;
                if (dealt <= 0) return;
                s.starHits++;
                s.frameHits++;
                e.flash = Mathf.Max(e.flash, combat.F.stickFlash * .6f);
                float dx = e.x - k.sx, dy = e.y - k.sy, len = Mathf.Max(1, Hypot(dx, dy));
                if (!k.rain) e.jolt = new Timed { x = dx / len, y = dy / len, time = combat.F.stickJolt * .5f, max = combat.F.stickJolt * .5f };
                if (e.hp <= 0) combat.Kill(r, e, new List<Strand>());
                else if (e.IsBoss) combat.BossThresholds(r, e);
            }

            static Fx Emit(SinCtx c, string tag, float x, float y, float time, float size)
            {
                Fx fx = c.combat.Spawn(c.r, FxKind.Sin, x, y, new FxSpec { time = time, size = size, alpha = 1, lift = float.NaN });
                fx.element = Element.Pride; fx.tag = tag;
                return fx;
            }
        }
    }
}
