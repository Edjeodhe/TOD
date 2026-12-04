// 28차-envy: 시기(INVIDIA) '독 번짐'. 그리기는 View/Sin/Envy.cs.
// 바늘이 박힐 때 1겹, 당기기로 맞으면 직접 걸린 실 수만큼 독 겹(문구로는 '중첩')이 쌓인다(최대 겹 = 단계값). 겹당 초당 독 피해, 독 겹마다 당기기 피해 +%.
// 29차: 독 지속은 맞을 때마다 values[7] 초씩 늘어 values[8] 초까지. 당기기 피해 +% (values[1]) 는 숨은 규칙 — 단계 문구엔 안 씀.
// 독 걸린 적이 죽으면 그 독을 통째로 가까운 적 N명에게 옮긴다: 독 방울이 포물선으로 날아가 닿을 때 겹이 붙고,
// 6개부터는 날아가며 지나치는 적에게도 1겹. 8개 새 능력 '질투의 폭발': 독이 꽉 찬 적은 그 자리에서 독 폭발 3타 +
// 둘레 적에게 4겹, 그 적의 겹은 0 으로.
// 독은 공용 칸(e.poisonStacks · e.poisonTime)에 쌓아 기존 그림(독 방울 입자·웅덩이)도 같이 쓰고, 피해는 이 파일이 직접 넣는다
// (e.poisonDps = 0 → Combat.UpdateStatus 는 독 피해를 안 넣음). 그래야 '독으로 처치'(질투의 여왕)와 피해 % 특성을 셀 수 있다.
// 세트 없이 특성 조각만 달면: 독을 '주는' 특성(곁눈질 단추 · 쓴맛 대쉬 · 역병 재봉틀 · 독 웅덩이 · 녹색 역병)이 1단계 독
// (겹당 초당 1, 최대 6겹)으로 동작하고, 독을 '바꾸는' 특성은 거기에 붙는다. 바늘·당기기 독 · 당기기 배율 · 옮김 · 질투의 폭발은 세트가 켜져야.
// 진입점 목록과 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public partial class Combat
    {
        // 옆 적에게 날아가는 독 방울 (전투장 논리 좌표, z = 바닥 위 높이 캔버스 px)
        public class EnvyDrop
        {
            public float x, y, z, sx, sy, sz;
            public Enemy target;
            public float tx, ty;               // 목표가 죽었을 때 떨어질 자리
            public float t, dur, arc, delay, seed;
            public int stacks;
            public bool pass;                  // 지나치는 적에게도 1겹
            public readonly HashSet<Enemy> passed = new();
            public readonly List<Vector3> trail = new();
        }

        // 질투의 폭발: 꽉 찬 적 자리에서 3타
        public class EnvyBlast { public Enemy source; public float x, y, wait, damage, radius; public int left, total, give; }
        // 독 웅덩이 (죽은 자리)
        public class EnvyPuddle { public float x, y, time, max, tick, seed; }
        // 독사 실: 옮겨갈 때 죽은 자리 → 받는 적을 잇는 독 줄기
        public class EnvyStream { public float ax, ay, bx, by, time, max, damage, seed; public Enemy target; public readonly HashSet<Enemy> hit = new(); }
        // 질투의 가시 파편
        public class EnvyShard { public float x, y, vx, vy, range, damage, seed, age; public Enemy source; }

        // 시기 등반 상태 (c.RunState<EnvyState>())
        public class EnvyState
        {
            public readonly List<EnvyDrop> drops = new();
            public readonly List<EnvyBlast> blasts = new();
            public readonly List<EnvyPuddle> puddles = new();
            public readonly List<EnvyStream> streams = new();
            public readonly List<EnvyShard> shards = new();
            public float plagueTick, shareTick;
            public int dashId;                 // 쓴맛 대쉬: 대쉬마다 +1 (한 대쉬에 한 적 한 번)
            public int queenSpeed, queenDamage; // 질투의 여왕: 훔친 힘 (라운드 끝까지)
            public float lastFreeze = -9;
            public bool poisonKilling;         // 지금 독 피해로 쓰러뜨리는 중 (OnKill 에서 질투의 여왕)
            public int transfers, passHits, blastsFired, poisonKills;   // 이번 등반 합계 (테스트 · 개발)
        }

        class EnvyFoe { public float pending, tick; public int dash; public bool blasting; public float share; }

        // ---------------------------------------------------------------- 테스트 · 개발용 창

        public EnvyState EnvyOf(RunState r) => SinContext(r, Element.Envy)?.RunState<EnvyState>();
        public int EnvyMaxStacks(RunState r) { SinCtx c = SinContext(r, Element.Envy); return c == null ? 0 : EnvySin.MaxStacks(c); }
        public float EnvyStackDps(RunState r, Enemy e) { SinCtx c = SinContext(r, Element.Envy); return c == null ? 0 : EnvySin.StackDps(c, e); }
        public void EnvyAddStacks(RunState r, Enemy e, int n) { SinCtx c = SinContext(r, Element.Envy); if (c != null) EnvySin.AddStacks(c, e, n); }

        sealed class EnvySin : SinSet
        {
            public override Element Element => Element.Envy;

            // 29차: 독 지속은 맞을 때마다 values[7] 초씩 늘고 values[8] 초까지 (예전: 쌓일 때마다 5초로 처음부터)
            const float AddTimeFallback = 2, MaxTimeFallback = 6;
            const float TransferRange = 300;             // 옮겨갈 적을 찾는 거리 (전염 실타래 +50%)
            const float DropSpeed = 820, DropMin = .3f, DropMax = .6f, DropStagger = .06f;
            const float PassRadius = 18;                 // 지나치는 적: 적 반지름 + 이만큼
            const float BlastRadius = 130, BlastGap = .14f, BlastScale = .5f;   // 질투의 폭발 한 타 = 겹당 피해 × 최대 겹 × .5
            const float PuddleRadius = 70, PuddleTick = .5f;
            const float StreamTime = .8f, StreamWidth = 14;
            const float ShardSpeed = 640, ShardRange = 220, ShardMax = 12;
            const float FogRadius = 85;
            const float ShareGap = 10, ShareTick = .5f;
            const float DashReach = 34;
            const int QueenMax = 20;

            static EnvyState S(SinCtx c) => c.RunState<EnvyState>();
            static SetTier Base(SinCtx c) => c.Tier ?? (c.def.tiers != null && c.def.tiers.Length > 0 ? c.def.tiers[0] : null);
            static float BaseValue(SinCtx c, int i, float fallback) => Base(c)?.values is float[] v && i < v.Length ? v[i] : fallback;

            // ---------------------------------------------------------------- 수치

            public static int MaxStacks(SinCtx c) => Mathf.RoundToInt(BaseValue(c, 2, 6) + c.Arg("envyEye"));
            // 29차: 한 번 맞을 때 늘어나는 독 지속 (독 묻은 골무 +초) · 독 지속 최대 (해독 거부 +초)
            public static float AddTime(SinCtx c) => BaseValue(c, 7, AddTimeFallback) + c.Arg("poisonThimble");
            public static float MaxTime(SinCtx c) => BaseValue(c, 8, MaxTimeFallback) + c.Arg("refuseAntidote");

            // 겹 하나의 초당 독 피해 (특성 % 는 더해서 한 번에 곱함)
            public static float StackDps(SinCtx c, Enemy e)
            {
                float add = c.Arg("greenStitch");
                if (c.Has("envyingEye") && ScreenStacks(c.r) > c.Arg("envyingEye")) add += c.Arg("envyingEye", 1);
                float k = BaseValue(c, 0, 1) * (1 + add);
                if ((e.elite || e.IsBoss) && c.Has("mirrorNeedle")) k *= Mathf.Max(1, c.Arg("mirrorNeedle"));
                return k * QueenDamage(c);
            }

            static float QueenDamage(SinCtx c) => c.Has("envyQueen") ? 1 + S(c).queenDamage * c.Arg("envyQueen") : 1;
            static int ScreenStacks(RunState r) { int n = 0; foreach (Enemy e in r.enemies) if (e.hp > 0) n += e.poisonStacks; return n; }

            // 독 n중첩 (정예·보스는 시샘 핀만큼 더). 29차: 지속은 맞을 때마다 AddTime 초 늘고 MaxTime 까지. 꽉 차면 질투의 폭발.
            // blast = false: 질투의 폭발이 남긴 겹은 채우기만 하고 바로 터뜨리지 않는다 (체력 많은 적끼리 서로 끝없이 터뜨리지 않게,
            // 꽉 찬 적은 다음에 독이 쌓일 때 터짐)
            public static void AddStacks(SinCtx c, Enemy e, int n, bool blast = true)
            {
                if (n <= 0 || e == null || e.killed) return;
                if (e.elite || e.IsBoss) n += Mathf.RoundToInt(c.Arg("jealousPin"));
                int max = MaxStacks(c);
                e.poisonStacks = Mathf.Min(max, e.poisonStacks + n);
                e.poisonDps = 0;   // 피해는 이 파일이 넣는다
                e.poisonTime = Mathf.Min(MaxTime(c), e.poisonTime + AddTime(c));
                if (blast && c.On && c.Power && e.hp > 0 && e.poisonStacks >= max) Blast(c, e);
            }

            // ---------------------------------------------------------------- 세트 단계

            public override void OnRoundStart(SinCtx c)
            {
                EnvyState s = S(c);
                s.drops.Clear(); s.blasts.Clear(); s.puddles.Clear(); s.streams.Clear(); s.shards.Clear();
                s.queenSpeed = s.queenDamage = 0;
                s.poisonKilling = false;
            }

            // 바늘이 박히면 1겹 (곁눈질 단추: 확률로 + 겹)
            public override void OnStick(SinCtx c, Strand needle, Enemy e)
            {
                if (e == null || e.hp <= 0) return;
                int n = c.On ? 1 : 0;
                if (c.Has("glanceButton") && c.r.random() < c.Arg("glanceButton")) n += Mathf.Max(1, Mathf.RoundToInt(c.Arg("glanceButton", 1)));
                AddStacks(c, e, n);
            }

            // 독 겹마다 당기기 + (겹은 이번 당기기 전 것), 질투의 여왕 피해
            public override float PullScale(SinCtx c, PullHit hit)
            {
                float k = QueenDamage(c);
                if (c.On && hit.enemy != null) k *= 1 + c.Value(1) * hit.enemy.poisonStacks;
                return k;
            }

            // 당기기로 맞으면 직접 걸린 실 수만큼 (죽은 적에게도 쌓아 옮길 독이 늘게), 질투의 가시
            public override void OnPullHit(SinCtx c, PullHit hit)
            {
                Enemy e = hit.enemy;
                if (c.On && !e.killed)
                {
                    if (e.hp > 0) AddStacks(c, e, Mathf.Max(1, hit.direct));
                    else e.poisonStacks = Mathf.Min(MaxStacks(c), e.poisonStacks + Mathf.Max(1, hit.direct));   // 쓰러진 적: 폭발 없이 겹만
                }
                if (c.Has("envyThorns") && e.poisonStacks > 0) Thorns(c, e, Mathf.Min((int)ShardMax, e.poisonStacks));
            }

            // 조급한 시침핀: 독 n겹 이상인 적은 결박에 필요한 가닥 -1
            public override int BindDiscount(SinCtx c, Enemy e) =>
                c.Has("hastyPin") && e.poisonStacks >= c.Arg("hastyPin") ? Mathf.Max(1, Mathf.RoundToInt(c.Arg("hastyPin", 1))) : 0;

            // 독 걸린 적이 죽으면: 옮김(세트) · 독 웅덩이 · 남의 골무 · 질투의 여왕
            public override void OnKill(SinCtx c, Enemy e)
            {
                EnvyState s = S(c);
                int stacks = e.poisonStacks;
                if (stacks <= 0) return;
                RunState r = c.r;
                if (c.Has("othersThimble")) c.combat.HealPlayer(r, c.Arg("othersThimble"));
                int queenCap = c.Arg("envyQueen", 1) > 0 ? Mathf.RoundToInt(c.Arg("envyQueen", 1)) : QueenMax;
                if (s.poisonKilling && c.Has("envyQueen") && s.queenSpeed + s.queenDamage < queenCap)
                {
                    if (s.queenSpeed <= s.queenDamage) s.queenSpeed++; else s.queenDamage++;
                    Emit(c, "steal", e.x, e.y, .7f, c.combat.EnemyHeight(e));
                }
                if (c.Has("poisonPuddle"))
                    s.puddles.Add(new EnvyPuddle { x = e.x, y = e.y, time = c.Arg("poisonPuddle"), max = c.Arg("poisonPuddle"), seed = r.random() });
                if (c.On) Spread(c, e, stacks);
                e.poisonStacks = 0;
            }

            // 독을 통째로 가까운 적 N명에게: 독 방울이 엇갈려 날아간다
            void Spread(SinCtx c, Enemy from, int stacks)
            {
                RunState r = c.r;
                EnvyState s = S(c);
                int n = Mathf.RoundToInt(c.Value(3));
                float range = TransferRange * (1 + c.Arg("contagionSkein"));
                List<Enemy> near = r.enemies.Where(o => o != from && o.hp > 0 && !o.killed && Distance(o, from) <= range)
                    .OrderBy(o => Distance(o, from)).Take(n).ToList();
                int give = stacks + Mathf.RoundToInt(c.Arg("bitterVial"));
                float h = c.combat.EnemyHeight(from);
                Fx splash = Emit(c, "splash", from.x, from.y, .55f, h * .5f);
                splash.pop = 4 + 3 * c.tier; splash.seed = r.random();
                for (int i = 0; i < near.Count; i++)
                {
                    Enemy to = near[i];
                    float d = Distance(to, from);
                    var k = new EnvyDrop
                    {
                        x = from.x, y = from.y, z = h * .5f, sx = from.x, sy = from.y, sz = h * .5f, target = to, tx = to.x, ty = to.y,
                        dur = Mathf.Clamp(d / DropSpeed, DropMin, DropMax), arc = Mathf.Clamp(60 + d * .3f, 60, 170),
                        delay = i * DropStagger, seed = r.random(), stacks = give, pass = c.Value(4) > 0,
                    };
                    k.passed.Add(from); k.passed.Add(to);
                    s.drops.Add(k);
                    if (c.Has("viperThread"))
                        s.streams.Add(new EnvyStream { ax = from.x, ay = from.y, bx = to.x, by = to.y, target = to, time = StreamTime + k.delay, max = StreamTime + k.delay,
                            damage = BaseValue(c, 0, 1) * give, seed = r.random() });
                }
                s.transfers += near.Count;
            }

            // 질투의 폭발: 겹은 0, 그 자리에서 3타 (첫 타는 바로)
            static void Blast(SinCtx c, Enemy e)
            {
                EnvyFoe f = c.EnemyState<EnvyFoe>(e);
                if (f.blasting) return;
                f.blasting = true;
                int full = e.poisonStacks;
                e.poisonStacks = 0;
                var b = new EnvyBlast
                {
                    source = e, x = e.x, y = e.y, radius = BlastRadius, left = Mathf.Max(1, Mathf.RoundToInt(c.Value(5, 3))),
                    damage = Round(StackDps(c, e) * full * BlastScale), give = Mathf.RoundToInt(c.Value(6, 4)),
                };
                b.total = b.left;
                S(c).blasts.Add(b);
                Fx call = Emit(c, "blastCall", e.x, e.y, .5f, c.combat.EnemyHeight(e));
                call.seed = c.r.random();
                BlastHit(c, b);
            }

            static void BlastHit(SinCtx c, EnvyBlast b)
            {
                RunState r = c.r;
                Combat k = c.combat;
                EnvyState s = S(c);
                if (b.source.hp > 0) { b.x = b.source.x; b.y = b.source.y; }
                int index = b.total - b.left;
                b.left--;
                b.wait = BlastGap;
                s.blastsFired++;
                Fx fx = Emit(c, "blast", b.x, b.y, .5f, b.radius);
                fx.pop = index; fx.seed = r.random(); fx.progress = b.total;
                var at = new Point(b.x, b.y);
                foreach (Enemy o in r.enemies.Where(o => o.hp > 0 && !o.killed && Distance(o, at) <= b.radius + o.radius).ToList())
                {
                    float dx = o.x - b.x, dy = o.y - b.y, len = Mathf.Max(1, Hypot(dx, dy));
                    o.jolt = new Timed { x = dx / len, y = dy / len, time = k.F.stickJolt, max = k.F.stickJolt };
                    Hurt(c, o, b.damage);
                }
                r.shake = Mathf.Max(r.shake, k.F.stickShake * (1.3f + .25f * index));
                if (index == 0 || index == b.total - 1) r.freeze = Mathf.Max(r.freeze, k.F.stickFreeze * (index == 0 ? .9f : .7f));
                if (b.left > 0) return;
                // 마지막 타: 둘레에 n겹씩 (그 적은 빼고). 꽉 차도 여기서는 안 터지고 다음에 쌓일 때
                foreach (Enemy o in r.enemies.Where(o => o != b.source && o.hp > 0 && !o.killed && Distance(o, at) <= b.radius + o.radius).ToList())
                    AddStacks(c, o, b.give, false);
                c.EnemyState<EnvyFoe>(b.source).blasting = false;
            }

            // ---------------------------------------------------------------- 특성

            // 질투의 가시: 그 적의 독 겹만큼 둘레로 가시 파편
            static void Thorns(SinCtx c, Enemy e, int n)
            {
                RunState r = c.r;
                float spin = r.random() * Mathf.PI * 2;
                float damage = Round(2 + BaseValue(c, 0, 1) * 2);
                for (int i = 0; i < n; i++)
                {
                    float a = spin + i * Mathf.PI * 2 / n;
                    S(c).shards.Add(new EnvyShard { x = e.x, y = e.y, vx = Mathf.Cos(a), vy = Mathf.Sin(a), range = ShardRange, damage = damage, source = e, seed = r.random() });
                }
            }

            public override void OnDash(SinCtx c) => S(c).dashId++;

            // 이끼 실: 독 겹마다 그 적이 주는 피해 -
            public override float TakenScale(SinCtx c, Enemy source) =>
                source != null && c.Has("mossThread") && source.poisonStacks > 0 ? Mathf.Max(.4f, 1 - c.Arg("mossThread") * source.poisonStacks) : 1;

            // 질투의 여왕: 훔친 속도
            public override float MoveScale(SinCtx c) => c.Has("envyQueen") ? 1 + S(c).queenSpeed * c.Arg("envyQueen") : 1;

            // ---------------------------------------------------------------- 매 프레임

            public override void Update(SinCtx c, float dt)
            {
                RunState r = c.r;
                EnvyState s = S(c);
                Combat k = c.combat;

                // 독 피해: 모아 두었다가 dotInterval 마다 숫자 하나
                float interval = Mathf.Max(.05f, k.db.visual.dotInterval);
                foreach (Enemy e in r.enemies.ToList())
                {
                    if (e.hp <= 0 || e.killed || e.poisonStacks <= 0 || e.poisonTime <= 0) continue;
                    e.poisonDps = 0;
                    EnvyFoe f = c.EnemyState<EnvyFoe>(e);
                    f.pending += StackDps(c, e) * e.poisonStacks * dt;
                    f.tick += dt;
                    if (f.tick < interval) continue;
                    f.tick = 0;
                    float amount = f.pending;
                    f.pending = 0;
                    Hurt(c, e, amount);
                }

                // 질투의 폭발 (.14초 간격)
                foreach (EnvyBlast b in s.blasts.ToList())
                {
                    b.wait -= dt;
                    if (b.wait <= 0 && b.left > 0) BlastHit(c, b);
                }
                s.blasts.RemoveAll(b => b.left <= 0);

                UpdateDrops(c, dt);

                // 독 웅덩이: 안에 선 적에게 .5초마다 1겹
                foreach (EnvyPuddle p in s.puddles.ToList())
                {
                    p.time -= dt;
                    p.tick -= dt;
                    if (p.tick > 0) continue;
                    p.tick = PuddleTick;
                    var at = new Point(p.x, p.y);
                    foreach (Enemy e in r.enemies.Where(o => o.hp > 0 && Distance(o, at) <= PuddleRadius + o.radius * .5f).ToList()) AddStacks(c, e, 1);
                }
                s.puddles.RemoveAll(p => p.time <= 0);

                // 독사 실: 줄기에 닿은 적 (받는 적 빼고) 한 번씩 1겹 + 옮긴 독 1초어치
                foreach (EnvyStream st in s.streams.ToList())
                {
                    st.time -= dt;
                    if (st.time > StreamTime) continue;   // 방울이 아직 안 떠남
                    foreach (Enemy e in r.enemies.Where(o => o.hp > 0 && o != st.target && !st.hit.Contains(o)).ToList())
                    {
                        if (SegmentGap(st.ax, st.ay, st.bx, st.by, e) > e.radius + StreamWidth) continue;
                        st.hit.Add(e);
                        AddStacks(c, e, 1);
                        Hurt(c, e, Round(st.damage));
                        Emit(c, "pass", e.x, e.y, .35f, k.EnemyHeight(e) * .5f).seed = r.random();
                    }
                }
                s.streams.RemoveAll(st => st.time <= 0);

                // 질투의 가시 파편
                foreach (EnvyShard sh in s.shards.ToList())
                {
                    float step = ShardSpeed * dt;
                    sh.x += sh.vx * step; sh.y += sh.vy * step; sh.range -= step; sh.age += dt;
                    foreach (Enemy e in r.enemies.ToList())
                    {
                        if (e.hp <= 0 || e == sh.source || Hypot(e.x - sh.x, e.y - sh.y) > e.radius + 8) continue;
                        Hurt(c, e, sh.damage);
                        Emit(c, "thorn", e.x, e.y, .25f, k.EnemyHeight(e) * .5f).seed = r.random();
                        sh.range = 0;
                        break;
                    }
                }
                s.shards.RemoveAll(sh => sh.range <= 0);

                // 역병 재봉틀: 박힌 바늘 자리 독 안개, n초마다 둘레 적에게 겹
                if (c.Has("plagueMachine"))
                {
                    s.plagueTick -= dt;
                    if (s.plagueTick <= 0)
                    {
                        s.plagueTick = Mathf.Max(.2f, c.Arg("plagueMachine"));
                        var hit = new HashSet<Enemy>();
                        foreach (Strand st in r.strands)
                        {
                            if (st.state != StrandState.Stuck || st.target == null || st.target.hp <= 0) continue;
                            foreach (Enemy e in r.enemies)
                                if (e.hp > 0 && Hypot(e.x - st.x, e.y - st.y) <= FogRadius + e.radius) hit.Add(e);
                        }
                        int n = Mathf.Max(1, Mathf.RoundToInt(c.Arg("plagueMachine", 1)));
                        foreach (Enemy e in hit) AddStacks(c, e, n);
                    }
                }

                // 녹색 역병: 독 걸린 적이 닿으면 겹을 나눠 줌 (적은 쪽이 차이의 절반을 받음, 준 쪽은 그대로)
                if (c.Has("greenPlague"))
                {
                    s.shareTick -= dt;
                    if (s.shareTick <= 0)
                    {
                        s.shareTick = ShareTick;
                        List<Enemy> live = r.enemies.Where(o => o.hp > 0 && !o.killed).ToList();
                        var gain = new Dictionary<Enemy, int>();
                        for (int i = 0; i < live.Count; i++)
                        for (int j = i + 1; j < live.Count; j++)
                        {
                            Enemy a = live[i], b = live[j];
                            if (a.poisonStacks == b.poisonStacks || Distance(a, b) > a.radius + b.radius + ShareGap) continue;
                            Enemy hi = a.poisonStacks > b.poisonStacks ? a : b, lo = hi == a ? b : a;
                            int give = Mathf.CeilToInt((hi.poisonStacks - lo.poisonStacks) * .5f);
                            gain[lo] = Mathf.Max(gain.TryGetValue(lo, out int g) ? g : 0, give);
                        }
                        foreach (var kv in gain)
                        {
                            AddStacks(c, kv.Key, kv.Value);
                            Emit(c, "pass", kv.Key.x, kv.Key.y, .3f, k.EnemyHeight(kv.Key) * .5f).seed = r.random();
                        }
                    }
                }

                // 쓴맛 대쉬: 대쉬하는 동안 지나친 적 n겹 (대쉬 한 번에 한 번)
                if (c.Has("bitterDash") && r.player.dash > 0)
                {
                    Player p = r.player;
                    int n = Mathf.RoundToInt(c.Arg("bitterDash"));
                    foreach (Enemy e in r.enemies.Where(o => o.hp > 0 && Distance(o, p) <= o.radius + DashReach).ToList())
                    {
                        EnvyFoe f = c.EnemyState<EnvyFoe>(e);
                        if (f.dash == s.dashId) continue;
                        f.dash = s.dashId;
                        AddStacks(c, e, n);
                        Emit(c, "pass", e.x, e.y, .35f, k.EnemyHeight(e) * .5f).seed = r.random();
                    }
                }
            }

            // 독 방울: 포물선으로 받는 적을 따라가 닿으면 겹, 지나치는 적 1겹
            void UpdateDrops(SinCtx c, float dt)
            {
                RunState r = c.r;
                EnvyState s = S(c);
                Combat k = c.combat;
                int landed = 0;
                foreach (EnvyDrop d in s.drops.ToList())
                {
                    if (d.delay > 0) { d.delay -= dt; continue; }
                    if (d.target != null && d.target.hp > 0 && !d.target.killed) { d.tx = d.target.x; d.ty = d.target.y; }
                    else d.target = null;
                    d.t = Mathf.Min(1, d.t + dt / d.dur);
                    float u = d.t;
                    float endZ = d.target != null ? k.EnemyHeight(d.target) * .5f : 0;
                    d.x = Mathf.Lerp(d.sx, d.tx, u);
                    d.y = Mathf.Lerp(d.sy, d.ty, u);
                    d.z = Mathf.Lerp(d.sz, endZ, u) + d.arc * 4 * u * (1 - u);
                    d.trail.Add(new Vector3(d.x, d.y, d.z));
                    if (d.trail.Count > 8) d.trail.RemoveAt(0);
                    if (d.pass)
                        foreach (Enemy e in r.enemies.ToList())
                        {
                            if (e.hp <= 0 || e.killed || d.passed.Contains(e) || Hypot(e.x - d.x, e.y - d.y) > e.radius + PassRadius) continue;
                            d.passed.Add(e);
                            AddStacks(c, e, 1);
                            s.passHits++;
                            Emit(c, "pass", e.x, e.y, .35f, k.EnemyHeight(e) * .5f).seed = r.random();
                        }
                    if (d.t < 1) continue;
                    landed++;
                    Fx fx = Emit(c, "land", d.tx, d.ty, .45f, endZ);
                    fx.seed = d.seed; fx.pop = d.stacks; fx.rage = d.target == null;
                    if (d.target == null) continue;
                    AddStacks(c, d.target, d.stacks);
                    d.target.flash = Mathf.Max(d.target.flash, k.F.stickFlash * .7f);
                    float dx = d.tx - d.sx, dy = d.ty - d.sy, len = Mathf.Max(1, Hypot(dx, dy));
                    d.target.jolt = new Timed { x = dx / len, y = dy / len, time = k.F.stickJolt * .7f, max = k.F.stickJolt * .7f };
                }
                s.drops.RemoveAll(d => d.t >= 1);
                if (landed <= 0) return;
                // 손맛: 닿을 때 흔들림 (단계 · 한 프레임에 닿은 수), 2단계부터 아주 짧은 멈춤
                r.shake = Mathf.Max(r.shake, k.F.stickShake * Mathf.Min(1.6f, .45f + .12f * c.tier + .1f * landed));
                if (c.tier >= 2 && r.time - s.lastFreeze > .15f)
                {
                    s.lastFreeze = r.time;
                    r.freeze = Mathf.Max(r.freeze, k.F.stickFreeze * Mathf.Min(1, .3f + .15f * c.tier));
                }
            }

            // ---------------------------------------------------------------- 도구

            // 독 피해 한 번 (속성 숫자, 시기 글꼴). 쓰러지면 '독으로 처치' 로 센다
            static void Hurt(SinCtx c, Enemy e, float amount)
            {
                if (amount <= 0 || e.hp <= 0 || e.killed) return;
                Combat combat = c.combat;
                RunState r = c.r;
                float h = combat.EnemyHeight(e);
                float dealt = combat.DamageEnemy(r, e, Round(Mathf.Max(1, amount)), Element.Envy, false, h * .5f + combat.db.visual.elementNumberLift);
                if (dealt <= 0) return;
                if (e.hp <= 0)
                {
                    EnvyState s = S(c);
                    s.poisonKilling = true;
                    s.poisonKills++;
                    combat.Kill(r, e, new List<Strand>());
                    s.poisonKilling = false;
                }
                else if (e.IsBoss) combat.BossThresholds(r, e);
            }

            static float SegmentGap(float ax, float ay, float bx, float by, Enemy e)
            {
                float dx = bx - ax, dy = by - ay;
                float l2 = dx * dx + dy * dy;
                float t = l2 > 0 ? Mathf.Clamp01(((e.x - ax) * dx + (e.y - ay) * dy) / l2) : 0;
                return Hypot(ax + dx * t - e.x, ay + dy * t - e.y);
            }

            static Fx Emit(SinCtx c, string tag, float x, float y, float time, float size)
            {
                Fx fx = c.combat.Spawn(c.r, FxKind.Sin, x, y, new FxSpec { time = time, size = size, alpha = 1, lift = float.NaN });
                fx.element = Element.Envy; fx.tag = tag;
                return fx;
            }
        }
    }
}
