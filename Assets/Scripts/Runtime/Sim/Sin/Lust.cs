// 28차-lust: 색욕(LUXURIA) '매혹 반역'. 그리기는 View/Sin/Lust.cs.
// 당기기로 맞힌 적이 확률(단계값)로 매혹된다(시간 단계값). 매혹된 적은 주인공을 치지 않고 가까운 다른 적에게 달려가
// 실 피해 × values[5](29차, 예전엔 그 적 원래 공격의 일부)로 단계 타수만큼 연속으로 친다. 6개부터 매혹이 풀릴 때 하트 4개가 터져 둘레 적을 매혹(하트 매혹은
// 시간 절반, 풀릴 때 다시 터지지 않음 = 끝없는 사슬 막음). 풀리면 다시 적.
// 8개 '사랑의 행렬': 매혹된 적이 3명 이상이면 하트 고리로 이어지고 고리를 지나는 적이 RingTick 마다 맞는다. 매혹된 적이 죽으면 하트 폭죽 5번.
// 적 AI 는 고치지 않는다: 매혹된 동안 이 파일의 Update 가 그 적의 action 을 Rest 로 붙잡아(공용 UpdateEnemy 는 Rest 동안 움직이지도
// 치지도 않음) 이동·공격을 대신한다. 잠·기절(sleepTime · stunTime) 중에는 대신하지도 않는다.
// 29차 보스: 위처럼 매혹되지는 않고, 당기기마다 하트 겹이 쌓여 values[6] 겹이면 반드시 '넋 놓음'(공용 Enemy.dazeTime: values[7] 초 멈춤,
// 받는 피해 +values[8]). 넋 놓은 동안 · 2페이즈 전환 중에는 겹이 안 쌓인다. 그림 = 머리 위 큰 하트 왕관 + 화면 분홍 테두리.
// 세트 없이 특성 조각만 달면: 당기기 매혹 확률은 세트 값 0 + 분홍 리본(+%p)뿐이고, 매혹 시간·타수는 1단계 값(3초 · 1타).
// 매혹을 '주는' 특성(춤추는 무용 신 · 사랑의 화살 · 꽃가루 바람 · 분홍 리본)이 그대로 동작하고 '바꾸는' 특성은 거기에 붙는다.
// 하트 터짐(6개)과 사랑의 행렬(8개)은 세트가 켜져야.
// 진입점 목록과 쓰는 법: 기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내'.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public partial class Combat
    {
        // 날아가는 하트 (kind 0 = 풀릴 때 터진 매혹 하트, 1 = 여왕의 키스 하트 투사체, 2 = 빈 하늘로 터져 사라지는 하트)
        public class LustHeart
        {
            public float x, y, z, sx, sy, sz, tx, ty;
            public Enemy target;
            public float t, dur, arc, delay, seed, damage;
            public int kind;
            public readonly List<Vector3> trail = new();
        }

        // 하트 폭죽 (매혹된 적이 죽은 자리에서 연달아)
        public class LustFirework { public float x, y, wait, damage, radius, seed; public int left, total; }

        // 색욕 등반 상태 (c.RunState<LustState>())
        public class LustState
        {
            public readonly List<LustHeart> hearts = new();
            public readonly List<LustFirework> fireworks = new();
            public readonly List<Enemy> ring = new();       // 사랑의 행렬: 지금 고리로 이어진 매혹된 적 (각도 순서)
            public readonly List<Enemy> charmed = new();    // 지금 매혹된 적 (매혹된 순서)
            public Enemy loverA, loverB;                    // 얽힌 연인의 실
            public Enemy slave;                             // 사랑의 노예 (라운드 끝까지)
            public bool slaveTaken;
            public int dashId;
            public float lastFreeze = -9;
            public int charms, strikes, ringHits, fireworkBursts, threadHits, bossCharms;   // 이번 등반 합계 (테스트 · 개발)
        }

        // 적 하나의 색욕 상태
        public class LustFoe
        {
            public float charm, charmMax;      // 남은 매혹 시간 / 처음 시간
            public bool heart;                 // 하트로 매혹됨 (풀릴 때 다시 안 터짐)
            public bool slave;                 // 사랑의 노예
            public Enemy target;               // 달려가 칠 적
            public int phase;                  // 0 달려감, 1 겨눔, 2 연속 타, 3 쉼
            public float timer, retarget;
            public int left, total;            // 남은 타 / 이번 연속 타 수
            public float taunt; public Enemy tauntBy;   // 질투 유발: 그 매혹된 적을 쫓음
            public float mark;                 // 꽃가루 바람 표식 (남은 시간)
            public int dash;                   // 춤추는 무용 신: 이 대쉬에 이미 굴림
            public float ringTick, threadTick; // 고리 · 붉은 실에 맞은 뒤 쉬는 시간
            public float lastHp = -1;          // 얽힌 연인의 실
            public bool held;                  // 이 파일이 AI 를 붙잡고 있음
            public int hearts;                 // 29차 보스 하트 겹 (당기기 1, 결박 당기기 2. values[6] 만큼 차면 넋 놓음 확정, 0 으로)
            public float dazeMax;              // 29차 이번 넋 놓음 처음 시간 (그림: 남은 시간 고리)
            public float heartPop;             // 29차 하트 겹이 방금 늘었음 (그림: 겹 하트가 톡 튐, 초)
        }

        // ---------------------------------------------------------------- 테스트 · 개발용 창

        // 플레이 캡처용: 0 이상이면 당기기 매혹 확률을 이 값으로 (개발자 모드 · 캡처만, 평소 -1)
        public static float LustForceChance = -1;

        public LustState LustOf(RunState r) => SinContext(r, Element.Lust)?.RunState<LustState>();
        public bool LustCharmed(RunState r, Enemy e) { SinCtx c = SinContext(r, Element.Lust); return c != null && LustSin.Charmed(c, e); }
        public float LustCharmLeft(RunState r, Enemy e) { SinCtx c = SinContext(r, Element.Lust); return c?.EnemyStateOrNull<LustFoe>(e)?.charm ?? 0; }
        public void LustCharm(RunState r, Enemy e, float time = -1)
        {
            SinCtx c = SinContext(r, Element.Lust);
            if (c != null) LustSin.Charm(c, e, time > 0 ? time : LustSin.Duration(c), false);
        }
        // 29차: 넋 놓은 보스가 있으면 화면 분홍 테두리 세기 0~1 (들어올 때 · 풀릴 때 .3초 동안 부드럽게). PostFX _TOD_Love
        public float LustBossGlow(RunState r)
        {
            SinCtx c = r == null ? null : SinContext(r, Element.Lust);
            if (c == null) return 0;
            float k = 0;
            foreach (Enemy e in r.enemies)
            {
                if (e.hp <= 0 || e.dazeTime <= 0) continue;
                LustFoe f = c.EnemyStateOrNull<LustFoe>(e);
                if (f == null || f.dazeMax <= 0) continue;
                k = Mathf.Max(k, Mathf.Clamp01(Mathf.Min(e.dazeTime, f.dazeMax - e.dazeTime + .05f) / .3f));
            }
            return k;
        }
        public float LustChance(RunState r, Enemy e, bool bound = false) { SinCtx c = SinContext(r, Element.Lust); return c == null ? 0 : LustSin.Chance(c, e, bound); }

        sealed class LustSin : SinSet
        {
            public override Element Element => Element.Lust;

            const float AttackShare = .5f;              // 매혹된 적 한 타 = 실 피해 × values[5] (29차). 값이 없을 때만 이 몫
            const float ChaseScale = 1.35f;             // 다른 적에게 달려가는 속도 (그 적 이동 속도의)
            const float SeekRange = 650;                // 칠 적을 찾는 거리
            const float ReachPad = 12;                  // 칠 거리 = 두 반지름 + 이만큼
            const float WindupTime = .2f, StrikeGap = .13f, RestTime = .55f, RetargetTime = .6f;
            const float FollowGap = 80;                 // 칠 적이 없으면 주인공 곁에서 기다림
            const float HeartCount = 4, HeartRange = 220, HeartCharmScale = .5f;
            const float HeartSpeed = 700, HeartMin = .25f, HeartMax = .5f, HeartStagger = .05f;
            const float FireworkGap = .12f, FireworkRadius = 85, FireworkJitter = 34;
            const float RingTick = .25f, RingPad = 12, RingShare = .4f;   // 고리 한 타 = 실 피해 × .4
            const float ThreadTick = .35f, ThreadShare = .3f;             // 붉은 실 반지 한 타 = 실 피해 × .3
            const float TauntTime = 2.5f;
            const float PollenRange = 140, PollenTime = 8;
            const float RoseSlow = .4f;
            const float DashReach = 30;
            const float EliteScale = .5f;               // 사랑의 노예만 있을 때 정예 매혹 확률 배율

            static LustState S(SinCtx c) => c.RunState<LustState>();
            static SetTier Base(SinCtx c) => c.Tier ?? (c.def.tiers != null && c.def.tiers.Length > 0 ? c.def.tiers[0] : null);
            static float BaseValue(SinCtx c, int i, float fallback) => Base(c)?.values is float[] v && i < v.Length ? v[i] : fallback;
            static int Strikes(SinCtx c) => Mathf.Max(1, Base(c)?.hits ?? 1);

            // ---------------------------------------------------------------- 수치

            public static float Duration(SinCtx c) => BaseValue(c, 1, 3) + c.Arg("perfumeButton");

            public static bool Charmed(SinCtx c, Enemy e) => e != null && e.hp > 0 && !e.killed && c.EnemyStateOrNull<LustFoe>(e) is LustFoe f && f.charm > 0;

            static int CharmedCount(SinCtx c) { int n = 0; foreach (Enemy e in c.r.enemies) if (Charmed(c, e)) n++; return n; }

            // 당기기 매혹 확률 (보스 0, 정예는 붉은 입술 단추 · 사랑의 노예 몫)
            public static float Chance(SinCtx c, Enemy e, bool bound)
            {
                if (e == null || e.IsBoss || e.brain != null) return 0;
                LustFoe f = c.EnemyStateOrNull<LustFoe>(e);
                if ((c.Has("loveArrow") && bound) || (f != null && f.mark > 0)) return 1;
                if (LustForceChance >= 0) return LustForceChance;
                float p = (c.On ? c.Value(0) : 0) + c.Arg("pinkRibbon");
                if (c.Has("queensKiss")) p *= Mathf.Max(1, c.Arg("queensKiss"));
                if (c.Has("masqueradeMask") && CharmedCount(c) >= c.Arg("masqueradeMask")) p *= Mathf.Max(1, c.Arg("masqueradeMask", 1));
                if (e.elite)
                {
                    float k = c.Has("redLipButton") ? c.Arg("redLipButton") : c.Has("loveSlave") && !S(c).slaveTaken ? EliteScale : 0;
                    p *= k;
                }
                return Mathf.Clamp01(p);
            }

            // 매혹 (이미 매혹됐으면 시간만 늘림). heart = 하트로 매혹됨
            public static void Charm(SinCtx c, Enemy e, float time, bool heart)
            {
                if (e == null || e.hp <= 0 || e.killed || e.IsBoss || e.brain != null || time <= 0) return;
                LustState s = S(c);
                LustFoe f = c.EnemyState<LustFoe>(e);
                bool fresh = f.charm <= 0;
                if (fresh)
                {
                    f.heart = heart;
                    f.phase = 0; f.target = null; f.retarget = 0; f.left = 0; f.timer = 0;
                    f.taunt = 0; f.tauntBy = null; f.mark = 0;
                    s.charmed.Remove(e); s.charmed.Add(e);
                    s.charms++;
                    if (e.elite && c.Has("loveSlave") && !s.slaveTaken) { f.slave = true; s.slaveTaken = true; s.slave = e; }
                }
                else if (!heart) f.heart = false;
                f.charm = Mathf.Max(f.charm, time);
                f.charmMax = Mathf.Max(fresh ? 0 : f.charmMax, f.charm);
                e.charmTime = f.charm;
                Hold(c, e, f);
                e.flash = Mathf.Max(e.flash, c.combat.F.stickFlash);
                Fx fx = Emit(c, "charm", e.x, e.y, .7f, c.combat.EnemyHeight(e));
                fx.seed = c.r.random(); fx.rage = heart; fx.pop = c.tier; fx.follow = e;
            }

            // 공용 AI 를 붙잡는다: Rest 동안 UpdateEnemy 는 움직이지도 치지도 않는다 (타이머만 줄어듦)
            static void Hold(SinCtx c, Enemy e, LustFoe f)
            {
                e.action = EnemyAction.Rest;
                e.timer = Mathf.Max(e.timer, 1);
                f.held = true;
            }

            static void LetGo(SinCtx c, Enemy e, LustFoe f)
            {
                if (!f.held) return;
                f.held = false;
                e.action = EnemyAction.Rest;
                e.timer = c.combat.E.restAfterMelee;
            }

            // ---------------------------------------------------------------- 세트 단계

            public override void OnRoundStart(SinCtx c)
            {
                LustState s = S(c);
                s.hearts.Clear(); s.fireworks.Clear(); s.ring.Clear(); s.charmed.Clear();
                s.loverA = s.loverB = s.slave = null;
                s.slaveTaken = false;
            }

            // 당기기로 맞힌 적: 확률로 매혹 (사랑의 화살 = 결박 당기기는 반드시, 꽃가루 표식 = 반드시). 보스는 하트 겹
            public override void OnPullHit(SinCtx c, PullHit hit)
            {
                Enemy e = hit.enemy;
                if (e.hp <= 0 || e.killed || Charmed(c, e)) return;
                if (e.IsBoss || e.brain != null) { BossHeart(c, e, hit.bound); return; }
                float p = Chance(c, e, hit.bound);
                if (p <= 0 || c.r.random() >= p) return;
                LustFoe f = c.EnemyStateOrNull<LustFoe>(e);
                if (f != null) f.mark = 0;
                Charm(c, e, Duration(c), false);
            }

            // 29차 보스 매혹: 당기기마다 하트 겹 (결박 2). values[6] 만큼 차면 반드시 넋 놓음 — values[7] 초 동안 멈추고 받는 피해 +values[8].
            // 넋 놓은 동안 · 2페이즈 전환 중에는 겹이 안 쌓인다. 세트가 켜졌을 때만 (특성 조각만으로는 안 됨)
            public static int BossHeartsNeeded(SinCtx c) => c.On ? Mathf.RoundToInt(c.Value(6)) : 0;

            static void BossHeart(SinCtx c, Enemy e, bool bound)
            {
                int need = BossHeartsNeeded(c);
                if (need <= 0 || e.dazeTime > 0 || (e.brain != null && e.brain.Shielded)) return;
                LustFoe f = c.EnemyState<LustFoe>(e);
                f.hearts += bound ? 2 : 1;
                f.heartPop = .3f;
                if (f.hearts < need) return;
                f.hearts = 0;
                float time = c.Value(7, 2) + c.Arg("perfumeButton");
                if (!c.combat.Daze(c.r, e, time, c.Value(8, .25f))) return;
                f.dazeMax = time;
                S(c).bossCharms++;
                e.flash = Mathf.Max(e.flash, c.combat.F.stickFlash);
                Fx fx = Emit(c, "bossCharm", e.x, e.y, 1.1f, c.combat.EnemyHeight(e));
                fx.seed = c.r.random(); fx.pop = c.tier; fx.follow = e;
            }

            public static bool Dazed(Enemy e) => e != null && e.hp > 0 && e.dazeTime > 0;

            // 하트 핀: 매혹된 적이 받는 피해 + / 유혹의 노래: 매혹된 적이 n명 이상이면 내 피해 +
            public override float PullScale(SinCtx c, PullHit hit)
            {
                float k = 1;
                if (c.Has("heartPin") && (Charmed(c, hit.enemy) || Dazed(hit.enemy))) k *= 1 + c.Arg("heartPin");
                if (c.Has("temptingSong") && CharmedCount(c) >= c.Arg("temptingSong")) k *= 1 + c.Arg("temptingSong", 1);
                return k;
            }

            public override void OnDash(SinCtx c) => S(c).dashId++;

            // 매혹된 적이 죽으면: 연서 실밥 · 하트 폭죽(특성 3 + 사랑의 행렬 5)
            public override void OnKill(SinCtx c, Enemy e)
            {
                LustFoe f = c.EnemyStateOrNull<LustFoe>(e);
                if (f == null || f.charm <= 0) return;
                LustState s = S(c);
                f.charm = 0;
                s.charmed.Remove(e);
                if (s.slave == e) s.slave = null;
                if (c.Has("loveLetterStitch")) c.combat.HealPlayer(c.r, c.Arg("loveLetterStitch"));
                int n = Mathf.RoundToInt(c.Arg("heartFirework") + (c.On && c.Power ? c.Value(4, 5) : 0));
                if (n <= 0) return;
                var w = new LustFirework { x = e.x, y = e.y, left = n, total = n, damage = StrikeDamage(c, e, null), radius = FireworkRadius, seed = c.r.random() };
                s.fireworks.Add(w);
                Emit(c, "fireworkCall", e.x, e.y, .5f, c.combat.EnemyHeight(e)).seed = w.seed;
                Firework(c, w);
            }

            // ---------------------------------------------------------------- 매 프레임

            public override void Update(SinCtx c, float dt)
            {
                RunState r = c.r;
                LustState s = S(c);
                s.charmed.RemoveAll(e => !Charmed(c, e) || !r.enemies.Contains(e));   // 판에서 빠진 적(라운드 정리 · 개발 도구)도 뺌

                // 춤추는 무용 신: 대쉬로 지나친 적 확률 매혹 (대쉬 한 번에 한 적 한 번)
                Player p = r.player;
                if (c.Has("dancingShoes") && p.dash > 0)
                    foreach (Enemy e in r.enemies.ToList())
                    {
                        if (e.hp <= 0 || e.killed || Charmed(c, e) || e.IsBoss || e.brain != null) continue;
                        if (Hypot(e.x - p.x, e.y - p.y) > e.radius + DashReach) continue;
                        LustFoe f = c.EnemyState<LustFoe>(e);
                        if (f.dash == s.dashId + 1) continue;
                        f.dash = s.dashId + 1;
                        if (e.elite && !c.Has("redLipButton") && !(c.Has("loveSlave") && !s.slaveTaken)) continue;
                        if (r.random() < c.Arg("dancingShoes")) Charm(c, e, Duration(c), false);
                    }

                foreach (Enemy e in r.enemies.ToList())
                {
                    if (e.hp <= 0 || e.killed) continue;
                    LustFoe f = c.EnemyStateOrNull<LustFoe>(e);
                    if (f == null) continue;
                    f.ringTick = Mathf.Max(0, f.ringTick - dt);
                    f.threadTick = Mathf.Max(0, f.threadTick - dt);
                    f.mark = Mathf.Max(0, f.mark - dt);
                    f.heartPop = Mathf.Max(0, f.heartPop - dt);
                    if (f.charm > 0)
                    {
                        if (f.slave) f.charm = Mathf.Max(f.charm, 1);
                        else f.charm -= dt;
                        e.charmTime = Mathf.Max(0, f.charm);
                        if (f.charm <= 0) { Release(c, e, f); continue; }
                        Brawl(c, e, f, dt, Strikes(c), false);
                    }
                    else if (f.taunt > 0)
                    {
                        f.taunt -= dt;
                        if (f.taunt <= 0 || !Charmed(c, f.tauntBy)) { f.taunt = 0; f.tauntBy = null; LetGo(c, e, f); continue; }
                        f.target = f.tauntBy;
                        Brawl(c, e, f, dt, 1, true);
                    }
                    else if (f.held) LetGo(c, e, f);
                }

                UpdateHearts(c, dt);
                UpdateFireworks(c, dt);
                Ring(c);
                RedThread(c);
                Lovers(c);
            }

            // 매혹된 적(또는 질투 유발로 쫓는 적)의 이동 · 공격
            static void Brawl(SinCtx c, Enemy e, LustFoe f, float dt, int hits, bool taunt)
            {
                Combat k = c.combat;
                RunState r = c.r;
                Hold(c, e, f);
                if (e.sleepTime > 0 || e.stunTime > 0) return;   // 잠·기절이면 그대로 멈춤
                float worldDt = r.player.dash > 0 ? dt * k.F.dashSlow : dt;
                worldDt *= Mathf.Max(.1f, 1 - e.slow);
                if (!taunt)
                {
                    f.retarget -= worldDt;
                    if (!Valid(c, e, f.target) || (f.phase == 0 && f.retarget <= 0)) { f.target = Nearest(c, e); f.retarget = RetargetTime; }
                }
                else if (!Valid(c, e, f.target, true)) return;
                Enemy t = f.target;
                if (t == null)
                {
                    // 칠 적이 없으면 주인공 곁으로
                    Player p = r.player;
                    float gap = Hypot(p.x - e.x, p.y - e.y);
                    if (gap > FollowGap) Step(c, e, p.x, p.y, Speed(c, e) * .7f * worldDt, gap - FollowGap);
                    f.phase = 0;
                    return;
                }
                float reach = e.radius + t.radius + ReachPad;
                float d = Hypot(t.x - e.x, t.y - e.y);
                e.facing = t.x < e.x ? -1 : 1;
                switch (f.phase)
                {
                    case 0:
                        if (d > reach) { Step(c, e, t.x, t.y, Speed(c, e) * worldDt, d - reach * .8f); break; }
                        if (f.left > 0) { f.phase = 2; f.timer = 0; break; }
                        f.phase = 1; f.timer = WindupTime;
                        e.stretch = new Timed { x = -(t.x - e.x) / Mathf.Max(1, d), y = 0, time = WindupTime, max = WindupTime, power = .5f };
                        break;
                    case 1:
                        if ((f.timer -= worldDt) > 0) break;
                        f.phase = 2; f.timer = 0; f.left = f.total = hits;
                        break;
                    case 2:
                        if (d > reach + 30) { f.phase = 0; break; }   // 달아나면 다시 쫓아가 남은 타를 친다
                        f.timer -= worldDt;
                        while (f.timer <= 0 && f.left > 0 && Valid(c, e, t, taunt))
                        {
                            Strike(c, e, t, f.total - f.left, f.total, taunt);
                            f.left--;
                            f.timer += StrikeGap;
                        }
                        if (f.left <= 0 || !Valid(c, e, t, taunt)) { f.left = 0; f.phase = 3; f.timer = RestTime; }
                        break;
                    case 3:
                        if ((f.timer -= worldDt) <= 0) { f.phase = 0; f.retarget = 0; }
                        break;
                }
                e.x = Mathf.Clamp(e.x, k.A.enemyMarginX, k.A.width - k.A.enemyMarginX);
                e.y = Mathf.Clamp(e.y, k.A.enemyMarginY, k.A.height - k.A.enemyMarginY);
            }

            static float Speed(SinCtx c, Enemy e) => Mathf.Max(e.speed, 60) * ChaseScale * (1 + c.Arg("laceString"));

            static void Step(SinCtx c, Enemy e, float tx, float ty, float move, float maxMove)
            {
                float dx = tx - e.x, dy = ty - e.y, len = Mathf.Max(.001f, Hypot(dx, dy));
                float m = Mathf.Min(move, Mathf.Max(0, maxMove));
                e.x += dx / len * m;
                e.y += dy / len * m;
            }

            // 칠 수 있는 적: 살아 있고, (매혹된 적이 칠 때) 매혹되지 않은 적 / (질투 유발로 쫓을 때) 아직 매혹된 그 적
            static bool Valid(SinCtx c, Enemy self, Enemy t, bool taunt = false) =>
                t != null && t != self && t.hp > 0 && !t.killed && (taunt ? Charmed(c, t) : !Charmed(c, t));

            static Enemy Nearest(SinCtx c, Enemy e)
            {
                Enemy best = null;
                float bd = SeekRange;
                foreach (Enemy o in c.r.enemies)
                {
                    if (!Valid(c, e, o)) continue;
                    float d = Hypot(o.x - e.x, o.y - e.y);
                    if (d < bd) { bd = d; best = o; }
                }
                return best;
            }

            // 매혹된 적 한 타 = 실 피해 × values[5] × (입맞춤 자수), 매혹된 적을 칠 때 하트 핀.
            // 29차: 예전엔 '그 적 원래 공격 × .5'(추적자 10 → 5)라 적 체력 25~50 에 비해 너무 작아 세트가 거의 일을 안 했음.
            static float StrikeDamage(SinCtx c, Enemy attacker, Enemy target)
            {
                float k = Mathf.Max(1, c.r.damage) * BaseValue(c, 5, AttackShare) * (1 + c.Arg("kissEmbroidery"));
                if (target != null && c.Has("heartPin") && Charmed(c, target)) k *= 1 + c.Arg("heartPin");
                return Mathf.Max(1, k);
            }

            static void Strike(SinCtx c, Enemy e, Enemy t, int index, int total, bool taunt)
            {
                Combat k = c.combat;
                RunState r = c.r;
                LustState s = S(c);
                float dx = t.x - e.x, dy = t.y - e.y, len = Mathf.Max(1, Hypot(dx, dy));
                // 내딛기 + 휘두름
                e.jolt = new Timed { x = dx / len, y = dy / len, time = k.F.stickJolt, max = k.F.stickJolt };
                Fx sw = Emit(c, "swing", e.x, e.y, .26f, e.radius + t.radius + ReachPad);
                sw.follow = e; sw.angle = Mathf.Atan2(dy, dx); sw.pop = index; sw.progress = total; sw.rage = taunt; sw.side = index % 2 == 0 ? 1 : -1;
                sw.seed = r.random(); sw.lift = k.EnemyHeight(e) * .45f;
                t.jolt = new Timed { x = dx / len, y = dy / len, time = k.F.stickJolt, max = k.F.stickJolt };
                Hurt(c, t, StrikeDamage(c, e, t));
                s.strikes++;
                Emit(c, "smack", t.x, t.y, .32f, k.EnemyHeight(t)).pop = index;
                if (!taunt)
                {
                    // 질투 유발: 맞은 적은 그 매혹된 적을 쫓음
                    if (c.Has("jealousyBait") && t.hp > 0 && !t.killed && !Charmed(c, t) && !t.IsBoss && t.brain == null)
                    {
                        LustFoe tf = c.EnemyState<LustFoe>(t);
                        tf.taunt = TauntTime; tf.tauntBy = e; tf.phase = 0; tf.left = 0;
                    }
                    // 여왕의 키스: 하트 투사체도 (다른 적이 있으면 그 적, 없으면 같은 적)
                    if (c.Has("queensKiss"))
                    {
                        Enemy other = c.r.enemies.Where(o => o != t && Valid(c, e, o)).OrderBy(o => Hypot(o.x - e.x, o.y - e.y)).FirstOrDefault();
                        Enemy aim = other ?? (t.hp > 0 && !t.killed ? t : null);
                        if (aim != null) Launch(c, e.x, e.y, k.EnemyHeight(e) * .6f, aim, 1, StrikeDamage(c, e, aim), 0);
                    }
                }
                // 손맛: 타가 거듭될수록 흔들림이 커지고, 여러 타면 마지막 타에 아주 짧은 멈춤
                bool last = index == total - 1;
                r.shake = Mathf.Max(r.shake, k.F.stickShake * Mathf.Min(1.4f, .35f + .1f * c.tier + .12f * index));
                if (last && total > 1 && r.time - s.lastFreeze > .15f)
                {
                    s.lastFreeze = r.time;
                    r.freeze = Mathf.Max(r.freeze, k.F.stickFreeze * Mathf.Min(1, .25f + .1f * c.tier));
                }
                k.Event(r, "hit", last && total > 1 ? 2 : 1);
            }

            // 매혹이 풀림: 장미 꽃잎 · 치명적 매력 · 꽃가루 바람 · 하트 터짐(6개부터, 하트 매혹은 안 터짐)
            static void Release(SinCtx c, Enemy e, LustFoe f)
            {
                RunState r = c.r;
                LustState s = S(c);
                f.charm = 0;
                e.charmTime = 0;
                s.charmed.Remove(e);
                LetGo(c, e, f);
                float h = c.combat.EnemyHeight(e);
                Emit(c, "release", e.x, e.y, .5f, h).seed = r.random();
                if (c.Has("rosePetal")) { e.slow = Mathf.Max(e.slow, RoseSlow); e.slowTime = Mathf.Max(e.slowTime, c.Arg("rosePetal")); }
                if (c.Has("pollenWind"))
                    foreach (Enemy o in r.enemies)
                        if (o != e && o.hp > 0 && !o.killed && !Charmed(c, o) && !o.IsBoss && o.brain == null && Hypot(o.x - e.x, o.y - e.y) <= PollenRange + o.radius)
                            c.EnemyState<LustFoe>(o).mark = PollenTime;
                bool burst = c.On && c.Value(2) > 0 && !f.heart;
                f.heart = false;
                if (burst)
                {
                    List<Enemy> near = r.enemies.Where(o => o != e && o.hp > 0 && !o.killed && !Charmed(c, o) && !o.IsBoss && o.brain == null
                        && (!o.elite || c.Has("redLipButton")) && Hypot(o.x - e.x, o.y - e.y) <= HeartRange)
                        .OrderBy(o => Hypot(o.x - e.x, o.y - e.y)).Take((int)HeartCount).ToList();
                    float spin = r.random() * Mathf.PI * 2;
                    for (int i = 0; i < HeartCount; i++)
                    {
                        Enemy to = i < near.Count ? near[i] : null;
                        float a = spin + i * Mathf.PI * 2 / HeartCount;
                        Launch(c, e.x, e.y, h * .7f, to, to != null ? 0 : 2, 0, i * HeartStagger, e.x + Mathf.Cos(a) * 110, e.y + Mathf.Sin(a) * 80);
                    }
                    Emit(c, "heartBurst", e.x, e.y, .55f, h).seed = r.random();
                }
                if (c.Has("fatalCharm") && e.hp > 0) Hurt(c, e, e.hp * c.Arg("fatalCharm"));
            }

            // ---------------------------------------------------------------- 하트 · 폭죽 · 고리 · 실

            static void Launch(SinCtx c, float x, float y, float z, Enemy to, int kind, float damage, float delay, float fx = 0, float fy = 0)
            {
                float tx = to != null ? to.x : fx, ty = to != null ? to.y : fy;
                float d = Hypot(tx - x, ty - y);
                S(c).hearts.Add(new LustHeart
                {
                    x = x, y = y, z = z, sx = x, sy = y, sz = z, tx = tx, ty = ty, target = to, kind = kind, damage = damage, delay = delay,
                    dur = Mathf.Clamp(d / HeartSpeed, HeartMin, HeartMax) * (kind == 1 ? .8f : 1), arc = kind == 1 ? 30 : Mathf.Clamp(50 + d * .3f, 50, 140),
                    seed = c.r.random(),
                });
            }

            static void UpdateHearts(SinCtx c, float dt)
            {
                RunState r = c.r;
                Combat k = c.combat;
                LustState s = S(c);
                foreach (LustHeart h in s.hearts.ToList())
                {
                    if (h.delay > 0) { h.delay -= dt; continue; }
                    if (h.target != null && h.target.hp > 0 && !h.target.killed) { h.tx = h.target.x; h.ty = h.target.y; }
                    else if (h.target != null) { h.target = null; if (h.kind != 1) h.kind = 2; }
                    h.t = Mathf.Min(1, h.t + dt / Mathf.Max(.05f, h.dur));
                    float u = h.t;
                    float endZ = h.target != null ? k.EnemyHeight(h.target) * .6f : 10;
                    h.x = Mathf.Lerp(h.sx, h.tx, u);
                    h.y = Mathf.Lerp(h.sy, h.ty, u);
                    h.z = Mathf.Lerp(h.sz, endZ, u) + h.arc * 4 * u * (1 - u);
                    h.trail.Add(new Vector3(h.x, h.y, h.z));
                    if (h.trail.Count > 7) h.trail.RemoveAt(0);
                    if (h.t < 1) continue;
                    Fx pop = Emit(c, "heartPop", h.tx, h.ty, .45f, endZ);
                    pop.seed = h.seed; pop.pop = h.kind;
                    if (h.target == null) continue;
                    if (h.kind == 0) Charm(c, h.target, Duration(c) * HeartCharmScale, true);
                    else if (h.kind == 1 && !Charmed(c, h.target)) Hurt(c, h.target, h.damage);
                    h.target.flash = Mathf.Max(h.target.flash, k.F.stickFlash * .7f);
                }
                s.hearts.RemoveAll(h => h.t >= 1);
            }

            static void UpdateFireworks(SinCtx c, float dt)
            {
                LustState s = S(c);
                foreach (LustFirework w in s.fireworks.ToList())
                    if (w.left > 0 && (w.wait -= dt) <= 0) Firework(c, w);
                s.fireworks.RemoveAll(w => w.left <= 0);
            }

            // 폭죽 한 번: 시체 둘레 조금씩 다른 자리에서 터져 반경 안의 (매혹되지 않은) 적을 친다
            static void Firework(SinCtx c, LustFirework w)
            {
                RunState r = c.r;
                Combat k = c.combat;
                LustState s = S(c);
                int index = w.total - w.left;
                w.left--;
                w.wait = FireworkGap;
                float a = Hash01(w.seed + index * 1.7f) * Mathf.PI * 2, rr = index == 0 ? 0 : FireworkJitter * (.5f + .5f * Hash01(w.seed + index));
                float x = w.x + Mathf.Cos(a) * rr, y = w.y + Mathf.Sin(a) * rr * .7f;
                Fx fx = Emit(c, "firework", x, y, .6f, w.radius);
                fx.pop = index; fx.progress = w.total; fx.seed = r.random();
                var at = new Point(x, y);
                int hit = 0;
                foreach (Enemy o in r.enemies.Where(o => o.hp > 0 && !o.killed && !Charmed(c, o) && Distance(o, at) <= w.radius + o.radius).ToList())
                {
                    float dx = o.x - x, dy = o.y - y, len = Mathf.Max(1, Hypot(dx, dy));
                    o.jolt = new Timed { x = dx / len, y = dy / len, time = k.F.stickJolt, max = k.F.stickJolt };
                    Hurt(c, o, w.damage);
                    hit++;
                }
                s.fireworkBursts++;
                r.shake = Mathf.Max(r.shake, k.F.stickShake * Mathf.Min(1.4f, .6f + .12f * index));
                if (index == 0) r.freeze = Mathf.Max(r.freeze, k.F.stickFreeze * .6f);
                k.Event(r, "hit", Mathf.Max(1, hit));
            }

            static float Hash01(float x) { float v = Mathf.Sin(x * 127.1f + 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

            // 사랑의 행렬: 매혹된 적이 n명 이상이면 각도 순서로 고리, 고리를 지나는 적이 RingTick 마다 맞음
            static void Ring(SinCtx c)
            {
                LustState s = S(c);
                s.ring.Clear();
                if (!(c.On && c.Power)) return;
                int need = Mathf.Max(2, Mathf.RoundToInt(c.Value(3, 3)));
                if (s.charmed.Count < need) return;
                float cx = s.charmed.Average(e => e.x), cy = s.charmed.Average(e => e.y);
                s.ring.AddRange(s.charmed.OrderBy(e => Mathf.Atan2(e.y - cy, e.x - cx)));
                float damage = Mathf.Max(1, c.r.damage * RingShare);
                for (int i = 0; i < s.ring.Count; i++)
                {
                    Enemy a = s.ring[i], b = s.ring[(i + 1) % s.ring.Count];
                    foreach (Enemy o in c.r.enemies.ToList())
                    {
                        if (o.hp <= 0 || o.killed || Charmed(c, o)) continue;
                        LustFoe f = c.EnemyState<LustFoe>(o);
                        if (f.ringTick > 0 || SegmentGap(a.x, a.y, b.x, b.y, o) > o.radius + RingPad) continue;
                        f.ringTick = RingTick;
                        Hurt(c, o, damage);
                        s.ringHits++;
                        Emit(c, "ringHit", o.x, o.y, .35f, c.combat.EnemyHeight(o)).seed = c.r.random();
                    }
                }
            }

            // 붉은 실 반지: 매혹된 적과 주인공 사이 실, 지나는 적이 맞음
            static void RedThread(SinCtx c)
            {
                if (!c.Has("redThreadRing")) return;
                LustState s = S(c);
                Player p = c.r.player;
                float damage = Mathf.Max(1, c.r.damage * ThreadShare);
                foreach (Enemy a in s.charmed.ToList())
                    foreach (Enemy o in c.r.enemies.ToList())
                    {
                        if (o == a || o.hp <= 0 || o.killed || Charmed(c, o)) continue;
                        LustFoe f = c.EnemyState<LustFoe>(o);
                        if (f.threadTick > 0 || SegmentGap(p.x, p.y, a.x, a.y, o) > o.radius + 8) continue;
                        f.threadTick = ThreadTick;
                        Hurt(c, o, damage);
                        s.threadHits++;
                        Emit(c, "snip", o.x, o.y, .3f, c.combat.EnemyHeight(o)).seed = c.r.random();
                    }
            }

            // 얽힌 연인의 실: 매혹된 첫 두 적을 묶어, 한쪽이 새로 받은 피해의 몫을 다른 쪽도 받음
            static void Lovers(SinCtx c)
            {
                LustState s = S(c);
                if (!c.Has("entangledLovers") || s.charmed.Count < 2) { s.loverA = s.loverB = null; return; }
                Enemy a = s.charmed[0], b = s.charmed[1];
                LustFoe fa = c.EnemyState<LustFoe>(a), fb = c.EnemyState<LustFoe>(b);
                if (s.loverA != a || s.loverB != b) { s.loverA = a; s.loverB = b; fa.lastHp = a.hp; fb.lastHp = b.hp; return; }
                float la = Mathf.Max(0, fa.lastHp - a.hp), lb = Mathf.Max(0, fb.lastHp - b.hp);
                float share = c.Arg("entangledLovers");
                if (la > 0) Hurt(c, b, la * share);
                if (lb > 0) Hurt(c, a, lb * share);
                fa.lastHp = a.hp; fb.lastHp = b.hp;
                if (la > 0 || lb > 0) Emit(c, "lovers", (a.x + b.x) * .5f, (a.y + b.y) * .5f, .35f, 0).seed = c.r.random();
            }

            // ---------------------------------------------------------------- 도구

            // 색욕 피해 한 번 (속성 숫자, 색욕 글꼴)
            static void Hurt(SinCtx c, Enemy e, float amount)
            {
                if (amount <= 0 || e.hp <= 0 || e.killed) return;
                Combat combat = c.combat;
                RunState r = c.r;
                float h = combat.EnemyHeight(e);
                float dealt = combat.DamageEnemy(r, e, Round(Mathf.Max(1, amount)), Element.Lust, false, h * .5f + combat.db.visual.elementNumberLift);
                if (dealt <= 0) return;
                if (e.hp <= 0) combat.Kill(r, e, new List<Strand>());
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
                fx.element = Element.Lust; fx.tag = tag;
                return fx;
            }
        }
    }
}
