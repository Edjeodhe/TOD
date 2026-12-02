// 28차-greed: 탐욕(AVARITIA) '금화 투척'. 그리기는 View/Sin/Greed.cs.
// 바늘을 던질 때 보유 금화 values[1] 개마다 동전 1개(소수 나머지는 확률, 던질 때 상한 values[4])가 살짝 포물선을 그리며 가장 가까운 적에게 날아가
// 실 피해 × values[2] × (1 + 금화 보너스) 피해를 주고, 단계 타수만큼 옆 적에게 튕긴다. 금화 보너스 = values[7] × 금화 / values[3] (values[7] 까지).
// 금화는 쓰지 않는다. 금화 획득 증가 = GoldScale. (29차 밸런스: 예전 '금화 × 비율' 개수 · '기본 + 금화 × 비율' 피해는 금화 제곱으로 커졌음)
// values: 0 금화 획득, 1 동전 1개당 금화, 2 실 피해 몫, 3 보너스가 꽉 차는 금화, 4 던질 때 상한, 5·6 금화 비(8개), 7 금화 보너스 최대.
// 8개 새 능력 '금화 비': 동전이 30번 맞힐 때마다 하늘에서 동전 12개가 쏟아져 떨어진 자리 둘레를 1타씩 친다(금화 비 동전은 셈에서 뺌).
// 아이템 특성 20개(c.Has / c.Arg). 세트 없이 특성 조각만 달면: 동전을 '만드는' 특성(구리 동전 지갑 · 동전 매듭 · 금박 결박 ·
// 금화 소나기 · 회전하는 금화 · 마이다스 · 끝없는 금고의 +1)은 1단계 동전(2 + 금화 × 2%, 1타)으로 동작하고,
// 동전을 '바꾸는' 특성(피해 · 치명타 · 관통 · 튕김 …)은 그렇게 나온 동전에 붙는다. 세트 동전·금화 획득·금화 비는 세트가 켜져야.
// 진입점 목록과 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public partial class Combat
    {
        public enum CoinMode { Wait, Arc, Straight, Fallen, Rain }

        // 날고 있는 동전 하나 (전투장 논리 좌표, z = 바닥 위 높이 캔버스 px)
        public class GreedCoin
        {
            public CoinMode mode;
            public float x, y, z;
            public float sx, sy, sz;           // 이번 비행 시작점
            public float tx, ty;               // 금화 비가 떨어질 자리
            public Enemy target;
            public float t, dur, arc, bulge;   // 포물선: 진행 0→1, 시간, 높이, 옆으로 부푸는 정도(± 비행 거리 비율)
            public float vx, vy, range;        // 곧게 날 때 (단위 방향, 남은 거리)
            public float delay, age, seed;
            public int hitsLeft, pierce;       // 남은 타수(튕김 포함), 남은 관통 (-1 = 끝없음)
            public bool rain, straight, magnet, relaunched;
            public readonly HashSet<Enemy> hit = new();
            public readonly List<Vector3> trail = new();   // 그리기용 지나온 자리 (x, y, z)
        }

        // 마이다스의 바늘: 금 조각상이 터지기를 기다림
        public class GreedStatue { public float x, y, time, max, height; public int coins; }

        // 탐욕 등반 상태 (c.RunState<GreedState>())
        public class GreedState
        {
            public readonly List<GreedCoin> coins = new();
            public readonly List<GreedStatue> statues = new();
            public int rainCounter;            // 금화 비까지 센 맞힘 수
            public int launched, hits, rains;  // 이번 등반 합계 (테스트 · 개발)
            public float orbit;                // 회전하는 금화 각도
            public float lastFreeze = -9;      // 작은 프레임 스톱 간격
            public Enemy coinKilling;          // 지금 동전이 쓰러뜨리는 적 (OnKill 에서 황금 후광 · 마이다스)
            public int frameHits;              // 이번 프레임에 맞힌 동전 수 (흔들림)
        }

        class GreedFoe { public float orbitHit = -9; }

        // ---------------------------------------------------------------- 테스트 · 개발용 창

        public GreedState GreedOf(RunState r) => SinContext(r, Element.Greed)?.RunState<GreedState>();
        // 지금 판에서 적 e 에게 동전 하나가 줄 피해 (치명타 빼고)
        public float GreedCoinDamage(RunState r, Enemy e, bool straight = false)
        {
            SinCtx c = SinContext(r, Element.Greed);
            return c == null ? 0 : GreedSin.CoinDamage(c, e, straight);
        }

        // 회전하는 금화 i 번째 자리 (back = 몇 초 전, 그리기 꼬리)
        public static Vector2 GreedOrbitPoint(RunState r, GreedState s, int i, int n, float back = 0) => GreedSin.OrbitPoint(r, s, i, n, back);

        sealed class GreedSin : SinSet
        {
            public override Element Element => Element.Greed;

            const float ArcSpeed = 1050, ArcMin = .16f, ArcMax = .42f;
            const float StraightSpeed = 1300, PierceRange = 240, BounceRange = 300;
            const float RainRadius = 62, RainFall = .34f, RainHeight = 460;
            const float OrbitRadius = 78, OrbitSpeed = 4.2f, OrbitCooldown = .45f;
            const float FallenLife = .7f, StatueTime = .32f;
            const int BindMax = 40;            // 금박 결박이 한꺼번에 내는 동전 상한 (화면이 넘치지 않게)

            static GreedState S(SinCtx c) => c.RunState<GreedState>();
            static SetTier Base(SinCtx c) => c.Tier ?? (c.def.tiers != null && c.def.tiers.Length > 0 ? c.def.tiers[0] : null);
            static float BaseValue(SinCtx c, int i, float fallback) => Base(c)?.values is float[] v && i < v.Length ? v[i] : fallback;
            static int BaseHits(SinCtx c) => Mathf.Max(1, Base(c)?.hits ?? 1);

            // ---------------------------------------------------------------- 세트 단계

            public override float GoldScale(SinCtx c) => c.On ? 1 + c.Value(0) : 1;

            public override void OnRoundStart(SinCtx c)
            {
                GreedState s = S(c);
                s.coins.Clear(); s.statues.Clear(); s.coinKilling = null;
            }

            // 던질 때: 보유 금화 × 비율 (소수 몫은 확률), 상한, + 특성
            public override void OnThrow(SinCtx c, List<Strand> needles)
            {
                RunState r = c.r;
                if (!AnyLiving(r)) return;
                int n = ThrowCount(c);
                if (n <= 0) return;
                Launch(c, r.player.x, r.player.y, 30, n, BaseHits(c), .035f);
            }

            public static int ThrowCount(SinCtx c)
            {
                RunState r = c.r;
                int n = 0;
                if (c.On && c.Value(1) > 0)
                {
                    // 29차: 금화 values[1] 개마다 동전 1개 (소수 몫은 확률), 던질 때 상한 values[4] (+ 끝없는 금고)
                    float raw = Mathf.Max(0, r.gold) / c.Value(1);
                    n = Mathf.FloorToInt(raw);
                    if (r.random() < raw - n) n++;
                    n = Mathf.Min(n, Mathf.RoundToInt(c.Value(4, 4) + c.Arg("endlessVault")));
                }
                n += Mathf.RoundToInt(c.Arg("copperPurse"));
                if (n > 0 && c.Has("luckyCoin") && r.random() < c.Arg("luckyCoin")) n *= Mathf.Max(1, Mathf.RoundToInt(c.Arg("luckyCoin", 1)));
                return n;
            }

            // 동전 매듭: 당기기로 맞힌 적마다 동전
            public override void OnPullHit(SinCtx c, PullHit hit)
            {
                int n = Mathf.RoundToInt(c.Arg("coinKnot"));
                if (n <= 0) return;
                Enemy e = hit.enemy.hp > 0 ? hit.enemy : null;
                Launch(c, c.r.player.x, c.r.player.y, 30, n, BaseHits(c), .03f, e);
            }

            // 금박 결박: 결박 당기기 때 보유 금화 × 비율만큼 한꺼번에
            public override void OnPullEnd(SinCtx c, PullInfo pull)
            {
                if (!pull.anyBound || !c.Has("gildedBind")) return;
                // 29차: 금화 Arg0 개마다 동전 1개, 한 번에 Arg1 개까지
                if (c.Arg("gildedBind") <= 0) return;
                float raw = Mathf.Max(0, c.r.gold) / c.Arg("gildedBind");
                int n = Mathf.FloorToInt(raw);
                if (c.r.random() < raw - n) n++;
                n = Mathf.Min(n, c.Arg("gildedBind", 1) > 0 ? Mathf.RoundToInt(c.Arg("gildedBind", 1)) : BindMax);
                if (n > 0 && AnyLiving(c.r)) Launch(c, c.r.player.x, c.r.player.y, 30, n, BaseHits(c), .018f);
            }

            // 금화 소나기: 대쉬하면 둘레에 동전
            public override void OnDash(SinCtx c)
            {
                int n = Mathf.RoundToInt(c.Arg("coinShower"));
                if (n <= 0 || !AnyLiving(c.r)) return;
                Player p = c.r.player;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n + c.r.random() * .4f;
                    Launch(c, p.x + Mathf.Cos(a) * 34, p.y + Mathf.Sin(a) * 34 / c.combat.A.projectionY, 14, 1, BaseHits(c), 0, null, i);
                }
            }

            // 동전으로 쓰러진 적: 황금 후광(금화 배), 마이다스의 바늘(금 조각상 → 동전)
            public override void OnKill(SinCtx c, Enemy e)
            {
                GreedState s = S(c);
                if (s.coinKilling != e) return;
                RunState r = c.r;
                if (c.Has("goldenHalo") && c.Arg("goldenHalo") > 1)
                {
                    int gold = (int)(e.type.gold * (e.elite ? c.combat.E.eliteGold : 1));
                    int extra = Mathf.RoundToInt(gold * (c.Arg("goldenHalo") - 1));
                    if (extra > 0)
                    {
                        int coins = Mathf.Clamp(extra, 1, Mathf.Max(1, c.db.rewards.maxCoins));
                        for (int i = 0; i < coins; i++) c.combat.DropPiece(r, e, new Drop { gold = extra / coins + (i < extra % coins ? 1 : 0) });
                        Fx halo = Emit(c, "halo", e.x, e.y, .55f, 1);
                        halo.lift = c.combat.EnemyHeight(e);
                    }
                }
                int midas = Mathf.RoundToInt(c.Arg("midasNeedle"));
                if (midas > 0 && !e.IsBoss)
                {
                    float h = c.combat.EnemyHeight(e);
                    s.statues.Add(new GreedStatue { x = e.x, y = e.y, time = StatueTime, max = StatueTime, coins = midas, height = h });
                    Fx statue = Emit(c, "statue", e.x, e.y, StatueTime + .35f, h);
                    statue.type = e.type; statue.facing = e.facing; statue.elite = e.elite;
                }
            }

            // ---------------------------------------------------------------- 매 프레임

            public override void Update(SinCtx c, float dt)
            {
                RunState r = c.r;
                GreedState s = S(c);
                s.frameHits = 0;
                // 마이다스 조각상이 터짐
                for (int i = s.statues.Count - 1; i >= 0; i--)
                {
                    GreedStatue st = s.statues[i];
                    if ((st.time -= dt) > 0) continue;
                    s.statues.RemoveAt(i);
                    Emit(c, "shatter", st.x, st.y, .45f, st.height);
                    r.shake = Mathf.Max(r.shake, c.combat.F.stickShake * 1.4f);
                    for (int k = 0; k < st.coins; k++)
                    {
                        float a = k * Mathf.PI * 2 / st.coins;
                        Launch(c, st.x + Mathf.Cos(a) * 18, st.y + Mathf.Sin(a) * 18 / c.combat.A.projectionY, st.height * .5f, 1, 1, .02f, null, k);
                    }
                }
                foreach (GreedCoin coin in s.coins.ToList()) Step(c, s, coin, dt);
                s.coins.RemoveAll(k => k.mode == CoinMode.Fallen && k.age > FallenLife);   // 자석 금괴는 그 전(0.5초)에 다시 날아감
                Orbit(c, s, dt);
                // 금화 비
                if (c.Power && s.rainCounter >= Mathf.Max(1, Mathf.RoundToInt(c.Value(5, 30)))) { s.rainCounter -= Mathf.Max(1, Mathf.RoundToInt(c.Value(5, 30))); Rain(c, s); }
                // 손맛: 동전이 많이 맞을수록 조금 더 흔들림. 작은 멈춤은 0.15초에 한 번만
                if (s.frameHits > 0)
                {
                    FeelConfig F = c.combat.F;
                    float k = Mathf.Min(1.6f, .45f + .12f * Mathf.Max(1, c.tier) + .08f * s.frameHits);
                    r.shake = Mathf.Max(r.shake, F.stickShake * k);
                    if (r.time - s.lastFreeze > .15f && (c.tier >= 2 || s.frameHits >= 3))
                    {
                        s.lastFreeze = r.time;
                        r.freeze = Mathf.Max(r.freeze, F.stickFreeze * Mathf.Min(1, .35f + .15f * c.tier));
                    }
                }
            }

            void Step(SinCtx c, GreedState s, GreedCoin k, float dt)
            {
                RunState r = c.r;
                k.age += dt;
                switch (k.mode)
                {
                    case CoinMode.Wait:
                        if ((k.delay -= dt) > 0) return;
                        if (k.straight) BeginStraight(c, k, k.target ?? Nearest(c, k.x, k.y, k.hit), -1);
                        else BeginArc(c, k, k.target != null && k.target.hp > 0 ? k.target : Nearest(c, k.x, k.y, k.hit));
                        return;
                    case CoinMode.Arc:
                    {
                        if (k.target == null || k.target.hp <= 0 || !r.enemies.Contains(k.target))
                        {
                            Enemy next = Nearest(c, k.x, k.y, k.hit);
                            if (next == null) { Fall(k); return; }
                            k.sx = k.x; k.sy = k.y; k.sz = k.z; k.t = 0; k.target = next; k.dur = ArcTime(c, k.x, k.y, next) * .8f;
                        }
                        k.t = Mathf.Min(1, k.t + dt / Mathf.Max(.01f, k.dur));
                        Place(c, k);
                        Track(k);
                        if (k.t < 1) return;
                        Enemy e = k.target;
                        HitEnemy(c, s, k, e);
                        AfterHit(c, k, e);
                        return;
                    }
                    case CoinMode.Straight:
                    {
                        float step = Mathf.Min(k.range, StraightSpeed * dt);
                        float nx = k.x + k.vx * step, ny = k.y + k.vy * step;
                        ArenaConfig A = c.combat.A;
                        bool wall = nx < A.wallLeft || nx > A.wallRight || ny < A.wallTop || ny > A.wallBottom;
                        // 지나는 길의 적 (선분 위 가장 가까운 점)
                        foreach (Enemy e in r.enemies.ToList())
                        {
                            if (e.hp <= 0 || k.hit.Contains(e)) continue;
                            if (SegmentGap(k.x, k.y, nx, ny, e) > e.radius + 10) continue;
                            HitEnemy(c, s, k, e);
                            if (k.pierce < 0) continue;   // 금 화살촉: 끝없이 꿰뚫음
                            if (--k.pierce <= 0) { k.x = e.x; k.y = e.y; EndStraight(c, k); return; }
                        }
                        k.x = Mathf.Clamp(nx, A.wallLeft, A.wallRight); k.y = Mathf.Clamp(ny, A.wallTop, A.wallBottom);
                        k.range -= step;
                        Track(k);
                        if (wall || k.range <= 0) EndStraight(c, k);
                        return;
                    }
                    case CoinMode.Fallen:
                        // 떨어진 동전: 바닥에 툭 떨어져 구르다가 사라짐. 자석 금괴면 잠깐 뒤 가까운 적에게 다시 (한 번)
                        k.z = Mathf.Max(0, k.z - dt * 320);
                        if (k.magnet && !k.relaunched && k.age >= c.Arg("magnetIngot"))
                        {
                            k.relaunched = true;
                            Enemy e = Nearest(c, k.x, k.y, null);
                            if (e == null) return;
                            k.hit.Clear(); k.hitsLeft = 1; k.pierce = 0; k.age = 0; k.trail.Clear();
                            Emit(c, "magnet", k.x, k.y, .3f, 0);
                            BeginArc(c, k, e);
                        }
                        return;
                    case CoinMode.Rain:
                    {
                        if ((k.delay -= dt) > 0) return;
                        k.t = Mathf.Min(1, k.t + dt / RainFall);
                        k.z = RainHeight * (1 - k.t * k.t);
                        Track(k);
                        if (k.t < 1) return;
                        // 떨어진 자리 둘레를 1타
                        foreach (Enemy e in r.enemies.ToList())
                            if (e.hp > 0 && Distance(new Point(k.x, k.y), e) <= RainRadius + e.radius) HitEnemy(c, s, k, e);
                        Emit(c, "rainLand", k.x, k.y, .4f, RainRadius);
                        r.shake = Mathf.Max(r.shake, c.combat.F.stickShake * 1.3f);
                        k.mode = CoinMode.Fallen; k.age = 0; k.magnet = false;
                        return;
                    }
                }
            }

            // 맞힌 뒤: 관통이 남으면 곧게 꿰뚫고 지나감, 타수가 남으면 옆 적에게 튕김, 아니면 떨어짐
            void AfterHit(SinCtx c, GreedCoin k, Enemy e)
            {
                k.hitsLeft--;
                if (k.hitsLeft <= 0 && c.Has("bouncingCoin") && c.r.random() < c.Arg("bouncingCoin")) k.hitsLeft++;
                if (k.pierce != 0)
                {
                    float dx = e.x - k.sx, dy = e.y - k.sy;
                    float len = Hypot(dx, dy);
                    if (len < 1) { dx = c.r.player.facing; dy = 0; len = 1; }
                    k.vx = dx / len; k.vy = dy / len; k.range = PierceRange;
                    k.mode = CoinMode.Straight;
                    return;
                }
                Bounce(c, k);
            }

            void EndStraight(SinCtx c, GreedCoin k)
            {
                if (k.straight) { Fall(k); return; }   // 금 화살촉은 튕기지 않는다
                k.pierce = 0;
                Bounce(c, k);
            }

            void Bounce(SinCtx c, GreedCoin k)
            {
                if (k.hitsLeft <= 0) { Fall(k); return; }
                Enemy next = Nearest(c, k.x, k.y, k.hit, BounceRange);
                if (next == null) { Fall(k); return; }
                Fx bounce = Emit(c, "bounce", k.x, k.y, .3f, k.z);
                bounce.toX = next.x; bounce.toY = next.y;
                BeginArc(c, k, next, .75f);
            }

            void Fall(GreedCoin k)
            {
                k.mode = CoinMode.Fallen; k.age = 0; k.target = null;
            }

            // ---------------------------------------------------------------- 쏘기

            // n 개를 (x, y) 에서 엇갈려 내보낸다. focus 가 있으면 그 적을 먼저 노림
            void Launch(SinCtx c, float x, float y, float z, int n, int hits, float stagger, Enemy focus = null, int order = 0)
            {
                GreedState s = S(c);
                bool arrow = c.Has("goldArrowhead");
                int pierce = arrow ? -1 : Mathf.RoundToInt(c.Arg("sharpRim") + c.Arg("endlessVault", 1));
                float gap = n > 1 ? Mathf.Min(stagger, .45f / n) : 0;
                for (int i = 0; i < n; i++)
                {
                    var k = new GreedCoin
                    {
                        mode = CoinMode.Wait, x = x, y = y, z = z, sx = x, sy = y, sz = z, delay = i * gap,
                        hitsLeft = hits, pierce = pierce, straight = arrow, magnet = c.Has("magnetIngot"),
                        seed = c.r.random(), target = focus,
                    };
                    // 부채꼴로 퍼지게: 차례대로 왼쪽 · 오른쪽으로 부푼다
                    int slot = i + order;
                    k.bulge = (slot % 2 == 0 ? 1 : -1) * (.05f + .16f * ((slot / 2) % 4) / 3f) * (.8f + .4f * k.seed);
                    s.coins.Add(k);
                    s.launched++;
                }
            }

            void BeginArc(SinCtx c, GreedCoin k, Enemy e, float scale = 1)
            {
                if (e == null) { Fall(k); return; }
                k.mode = CoinMode.Arc;
                k.target = e;
                k.sx = k.x; k.sy = k.y; k.sz = k.z;
                k.t = 0;
                k.dur = ArcTime(c, k.x, k.y, e) * scale;
                float dist = Hypot(e.x - k.x, (e.y - k.y) * c.combat.A.projectionY);
                k.arc = Mathf.Min(80, dist * .24f) * (.75f + .5f * k.seed) * scale;   // 살짝 포물선
                if (scale < 1) k.bulge *= .4f;
            }

            void BeginStraight(SinCtx c, GreedCoin k, Enemy e, int pierce)
            {
                if (e == null) { Fall(k); return; }
                float dx = e.x - k.x, dy = e.y - k.y;
                // 같은 적을 노려도 조금씩 벌어지게 (화면 각도로 ±0.06 rad 안쪽)
                float pa = c.combat.A.projectionY;
                float a = Mathf.Atan2(dy * pa, dx) + k.bulge * .3f;
                k.vx = Mathf.Cos(a); k.vy = Mathf.Sin(a) / pa;
                float len = Hypot(k.vx, k.vy); k.vx /= len; k.vy /= len;
                k.range = 900; k.pierce = pierce; k.mode = CoinMode.Straight; k.z = 26;
            }

            float ArcTime(SinCtx c, float x, float y, Enemy e) =>
                Mathf.Clamp(Hypot(e.x - x, (e.y - y) * c.combat.A.projectionY) / ArcSpeed, ArcMin, ArcMax);

            // 포물선 자리: 시작 → 적(지금 자리, 따라감), 옆으로 살짝 부풀고 위로 살짝 뜸
            void Place(SinCtx c, GreedCoin k)
            {
                Enemy e = k.target;
                float u = k.t;
                float ex = e.x, ey = e.y;
                float dx = ex - k.sx, dy = ey - k.sy;
                float len = Hypot(dx, dy);
                float bump = Mathf.Sin(Mathf.PI * u);
                float side = k.bulge * len * bump;
                float nx = len > 0 ? -dy / len : 0, ny = len > 0 ? dx / len : 0;
                k.x = k.sx + dx * u + nx * side;
                k.y = k.sy + dy * u + ny * side;
                float endZ = c.combat.EnemyHeight(e) * .45f;
                k.z = Mathf.Lerp(k.sz, endZ, u) + k.arc * bump;
            }

            static void Track(GreedCoin k)
            {
                k.trail.Add(new Vector3(k.x, k.y, k.z));
                if (k.trail.Count > 7) k.trail.RemoveAt(0);
            }

            // ---------------------------------------------------------------- 금화 비 · 회전하는 금화

            void Rain(SinCtx c, GreedState s)
            {
                RunState r = c.r;
                int n = Mathf.Max(1, Mathf.RoundToInt(c.Value(6, 12)));
                s.rains++;
                Player p = r.player;
                Emit(c, "rainCall", p.x, p.y, .9f, 0);
                List<Enemy> living = r.enemies.Where(e => e.hp > 0).OrderBy(e => Distance(e, p)).Take(n).ToList();
                ArenaConfig A = c.combat.A;
                for (int i = 0; i < n; i++)
                {
                    float x, y;
                    if (living.Count > 0)
                    {
                        Enemy e = living[i % living.Count];
                        float a = r.random() * Mathf.PI * 2, d = (i < living.Count ? .3f : 1) * RainRadius * r.random();
                        x = e.x + Mathf.Cos(a) * d; y = e.y + Mathf.Sin(a) * d;
                    }
                    else
                    {
                        float a = r.random() * Mathf.PI * 2, d = 60 + r.random() * 200;
                        x = p.x + Mathf.Cos(a) * d; y = p.y + Mathf.Sin(a) * d * .6f;
                    }
                    x = Mathf.Clamp(x, A.wallLeft, A.wallRight); y = Mathf.Clamp(y, A.wallTop, A.wallBottom);
                    s.coins.Add(new GreedCoin
                    {
                        mode = CoinMode.Rain, rain = true, x = x, y = y, tx = x, ty = y, z = RainHeight,
                        delay = .12f + i * .065f, hitsLeft = 1, seed = r.random(),
                    });
                }
            }

            void Orbit(SinCtx c, GreedState s, float dt)
            {
                int n = Mathf.RoundToInt(c.Arg("spinningCoins"));
                if (n <= 0) return;
                RunState r = c.r;
                s.orbit += dt * OrbitSpeed;
                for (int i = 0; i < n; i++)
                {
                    Vector2 at = OrbitPoint(r, s, i, n);
                    foreach (Enemy e in r.enemies.ToList())
                    {
                        if (e.hp <= 0 || Hypot(e.x - at.x, e.y - at.y) > e.radius + 16) continue;
                        GreedFoe f = c.EnemyState<GreedFoe>(e);
                        if (r.time - f.orbitHit < OrbitCooldown) continue;
                        f.orbitHit = r.time;
                        HitEnemy(c, s, null, e);
                    }
                }
            }

            public static Vector2 OrbitPoint(RunState r, GreedState s, int i, int n, float back = 0)
            {
                float a = s.orbit + back * OrbitSpeed + i * Mathf.PI * 2 / Mathf.Max(1, n);
                return new Vector2(r.player.x + Mathf.Cos(a) * OrbitRadius, r.player.y + Mathf.Sin(a) * OrbitRadius * .62f);
            }

            // ---------------------------------------------------------------- 맞힘 · 피해

            // 동전 하나 피해 = 기본 + 보유 금화 × 비율, × (1 + 특성 합)
            public static float CoinDamage(SinCtx c, Enemy e, bool straight)
            {
                RunState r = c.r;
                float gold = Mathf.Max(0, r.gold);
                // 29차: 동전 하나 = 실 피해 × values[2] × (1 + 금화 보너스). 금화 보너스는 금화 values[3] 개에서 최대 values[7] 에 닿고 더 늘지 않음
                // (끝없는 금고: 최대치 × Arg2). 예전엔 동전 수와 피해가 둘 다 금화 비례라 금화 제곱으로 커졌음.
                float full = BaseValue(c, 3, 2000), cap = BaseValue(c, 7, 1);
                float capMul = c.Has("endlessVault") && c.Arg("endlessVault", 2) > 0 ? c.Arg("endlessVault", 2) : 1;
                float goldBonus = full > 0 ? Mathf.Min(cap * capMul, cap * gold / full) : 0;
                float d = Mathf.Max(1, r.damage) * BaseValue(c, 2, .3f) * (1 + goldBonus);
                float bonus = c.Arg("weightedCoin");
                if (c.Has("coinString") && c.Arg("coinString") > 0)
                {
                    float s = Mathf.Floor(gold / c.Arg("coinString")) * c.Arg("coinString", 1);
                    bonus += c.Arg("coinString", 2) > 0 ? Mathf.Min(s, c.Arg("coinString", 2)) : s;
                }
                if (e != null && (e.elite || e.IsBoss)) bonus += c.Arg("brassButton");
                if (c.Has("greedThread") && r.maxDesire > 0 && r.desire / r.maxDesire >= c.Arg("greedThread")) bonus += c.Arg("greedThread", 1);
                if (straight) bonus += c.Arg("goldArrowhead");
                return d * Mathf.Max(0, 1 + bonus);
            }

            void HitEnemy(SinCtx c, GreedState s, GreedCoin k, Enemy e)
            {
                RunState r = c.r;
                if (e.hp <= 0) return;
                k?.hit.Add(e);
                Combat combat = c.combat;
                float amount = CoinDamage(c, e, k != null && k.straight);
                bool crit = false;
                if (c.Has("gildedEye"))
                {
                    float chance = (combat.H.critChance + (r.gearStats?.Effect(ItemEffect.Pedestal) ?? 0)) * combat.WeatherCritScale(r) * c.Arg("gildedEye");
                    crit = chance > 0 && r.random() < chance;
                    if (crit) amount *= Mathf.Max(1, combat.H.critMultiplier);
                }
                int before = r.effects.Count;
                float h = combat.EnemyHeight(e);
                float dealt = combat.DamageEnemy(r, e, amount, Element.Greed, false, h * .5f + combat.db.visual.elementNumberLift);
                if (crit && dealt > 0)
                    for (int i = before; i < r.effects.Count; i++) if (r.effects[i].kind == FxKind.Number) r.effects[i].crit = true;
                if (dealt <= 0) return;
                s.hits++;
                s.frameHits++;
                if (k == null || !k.rain) s.rainCounter++;
                // 깎은 금화: 맞은 적은 잠깐 받는 피해 증가 (공용 저주 칸)
                if (c.Has("clippedCoin")) { e.curse = Mathf.Max(e.curse, c.Arg("clippedCoin", 1)); e.curseTime = Mathf.Max(e.curseTime, c.Arg("clippedCoin")); }
                e.flash = Mathf.Max(e.flash, combat.F.stickFlash * .6f);
                if (k != null)
                {
                    float dx = e.x - k.sx, dy = e.y - k.sy, len = Mathf.Max(1, Hypot(dx, dy));
                    e.jolt = new Timed { x = dx / len, y = dy / len, time = combat.F.stickJolt * .6f, max = combat.F.stickJolt * .6f };
                }
                Fx ting = Emit(c, "ting", e.x, e.y, .32f, h * .45f);
                ting.crit = crit; ting.seed = r.random(); ting.rage = k != null && k.rain;
                if (e.hp <= 0)
                {
                    s.coinKilling = e;
                    combat.Kill(r, e, new List<Strand>());
                    s.coinKilling = null;
                }
                else if (e.IsBoss) combat.BossThresholds(r, e);
            }

            // ---------------------------------------------------------------- 도구

            static bool AnyLiving(RunState r) { foreach (Enemy e in r.enemies) if (e.hp > 0) return true; return false; }

            // 가장 가까운 적 (금실 바늘: 바늘 박힌 적 먼저). skip 에 든 적은 뺀다
            Enemy Nearest(SinCtx c, float x, float y, HashSet<Enemy> skip, float within = float.PositiveInfinity)
            {
                RunState r = c.r;
                bool needleFirst = c.Has("goldNeedle");
                Enemy best = null;
                float bestScore = float.PositiveInfinity;
                foreach (Enemy e in r.enemies)
                {
                    if (e.hp <= 0 || (skip != null && skip.Contains(e))) continue;
                    float d = Hypot(e.x - x, (e.y - y) * c.combat.A.projectionY);
                    if (d > within) continue;
                    float score = d;
                    if (needleFirst && !r.strands.Any(st => st.state == StrandState.Stuck && st.target == e)) score += 100000;
                    if (score < bestScore) { bestScore = score; best = e; }
                }
                return best;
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
                fx.element = Element.Greed; fx.tag = tag;
                return fx;
            }
        }
    }
}
