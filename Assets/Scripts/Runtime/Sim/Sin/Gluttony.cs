// 28차-gluttony: 식탐(GULA) '물어뜯기'. 그리기는 View/Sin/Gluttony.cs, 테스트는 Tests/SinGluttonyTests.cs.
// 세트: 당기기로 끌려온 적이 주인공 가까이(Reach) 오면 자동으로 물어뜯는다. 단계 타수만큼 Interval 간격으로 연속 물기,
//   한 타 = 실 피해 × values[0], 흡혈 values[1], 6개부터 둘레 적에게도(values[2]), 정예·보스 타수 values[3], 물어 처치하면 털실 values[4].
//   8개 '통째로 삼키기': 체력 values[5] 이하 일반 적을 물면 즉사 + 최대 체력 values[6] (라운드당 values[7] 까지).
// 특성만 있을 때(세트 2개 미만): 약한 물기(1타, 실 피해 WeakShare, 흡혈 WeakLeech, 털실·둘레·삼키기 없음)로 물기 특성이 동작한다.
// 단계 표 = c.Value(i) / c.Hits / c.Power (gear.sets[gluttony].tiers), 아이템 특성 = c.Has("id") / c.Arg("id", i) (gear.pieces[].trait).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public partial class Combat
    {
        public sealed class GluttonySin : SinSet
        {
            public override Element Element => Element.Gluttony;

            // ---------------------------------------------------------------- 느낌 값 (사람 손맛으로 고칠 것)
            public const float Reach = 150;          // 끌려온 적이 주인공과 이 거리(당기기와 같은 원근 거리) 안에 들면 문다
            public const float Grace = .25f;         // 끌려오기가 끝난 뒤에도 이만큼(초)은 다가오면 문다
            public const float Interval = .085f;     // 연속 물기 간격
            public const float AroundRadius = 95;    // 6개부터 물린 적 둘레
            public const float WeakShare = .8f, WeakLeech = .1f;   // 특성만 있을 때 약한 물기
            public const float GnawShare = .5f;      // 이빨 달린 실 한 타 = 물기 한 타의 50%
            public const int StomachMax = 6;         // 위장 주머니에 모을 수 있는 적
            public const float SpitDamage = 3, SpitSpeed = 950, SpitRadius = 46, SpitBlast = 85, SpitLife = 1.1f;
            public const float BurpRadius = 170, BurpPush = 46;
            public const float MawRadius = 170, MawPull = 36;

            // ---------------------------------------------------------------- 상태
            public class Foe { public float since, until, yankEnd, gnawAt; public bool watching, bitten, bound; }   // since = 당긴 시각 (그 프레임엔 안 묾: 당기기 멈춤 뒤 콱)
            public class Bite { public Enemy e; public Foe foe; public float at; public int n, of; }
            public class Spit { public float x, y, vx, vy, life; public EnemyType type; public bool elite; public float spin; }
            public class Run
            {
                public readonly List<Bite> bites = new();
                public readonly List<Spit> spits = new();
                public readonly List<EnemyType> stomach = new();   // 위장 주머니에 모은 적 (그림용 모습)
                public float shield, honey;
                public int chomps;                                  // 트림 셈
                public int roundKills, swallowGain, thimbleGain;
                public int clothStacks, forkStacks;
                public float clothUntil, forkUntil;
            }
            // 이펙트 data
            public class BiteFx { public int n, of, tier; public bool crit, around, gnaw; }
            public class SwallowFx { public float fromX, fromY, height; public int gain; }

            // ---------------------------------------------------------------- 수치

            public static float Share(SinCtx c) => (c.On ? c.Value(0) : WeakShare) * Mathf.Max(0, 1 + c.Arg("crumbPouch") + c.Arg("gluttonJaw", 1));
            public static float LeechRate(SinCtx c) => (c.On ? c.Value(1) : WeakLeech) + c.Arg("toothButton");
            static float JawScale(SinCtx c) => c.Has("gluttonJaw") ? Mathf.Max(1, c.Arg("gluttonJaw")) : 1;
            public static float ReachOf(SinCtx c) => Reach * (1 + c.Arg("greasyThread")) * JawScale(c);
            public static float AroundOf(SinCtx c) => AroundRadius * JawScale(c);
            public static bool Around(SinCtx c) => c.On && c.Value(2) > 0;
            public static float BiteDamage(SinCtx c) => c.r.damage * Share(c);

            public static int HitsFor(SinCtx c, Enemy e, bool bound)
            {
                Run run = c.RunState<Run>();
                int n = c.On ? Mathf.Max(1, c.Hits) : 1;
                if (c.On && (e.elite || e.IsBoss)) n = Mathf.Max(n, Mathf.RoundToInt(c.Value(3)));
                if (c.Has("endlessTablecloth") && c.r.time < run.clothUntil) n += run.clothStacks;
                n += FeastHits(c);
                if (bound && c.Has("gorgeSkein")) n = Mathf.RoundToInt(n * Mathf.Max(1, c.Arg("gorgeSkein")));
                return n;
            }

            public static int FeastHits(SinCtx c)
            {
                if (!c.Has("endlessFeast")) return 0;
                float every = Mathf.Max(1, c.Arg("endlessFeast"));
                return Mathf.Min(Mathf.RoundToInt(c.Arg("endlessFeast", 1)), Mathf.FloorToInt(c.RunState<Run>().roundKills / every));
            }

            float Gap(SinCtx c, Enemy e) => Hypot(c.r.player.x - e.x, (c.r.player.y - e.y) * c.combat.A.projectionY);

            // ---------------------------------------------------------------- 진입점

            public override void OnRoundStart(SinCtx c)
            {
                Run run = c.RunState<Run>();
                run.bites.Clear();
                run.roundKills = run.swallowGain = run.thimbleGain = 0;
                run.clothStacks = run.forkStacks = 0;
                run.chomps = 0;
            }

            // 당긴 적을 지켜본다: 끌려오는 동안(+Grace) 가까이 오면 문다
            public override void OnPullHit(SinCtx c, PullHit hit)
            {
                Enemy e = hit.enemy;
                if (e.hp <= 0) return;
                var F = c.combat.F;
                float time = e.yank != null ? (e.yank.max > 0 ? e.yank.max : F.yankTime) : 0;
                float speed = 1 + c.Arg("bigSpoon");   // 큰 숟가락: 끌려오는 속도 (같은 거리를 더 빨리)
                if (e.yank != null && speed > 1)
                {
                    time /= speed;
                    e.yank.max = e.yank.time = time;
                }
                Foe foe = c.EnemyState<Foe>(e);
                foe.watching = true;
                foe.bitten = false;
                foe.bound = hit.bound;
                foe.since = c.r.time;
                foe.yankEnd = c.r.time + time;
                foe.until = foe.yankEnd + Grace;
                foe.gnawAt = c.r.time;
            }

            public override float YankScale(SinCtx c, PullHit hit) => 1 + c.Arg("meatHook");

            public override float PullScale(SinCtx c, PullHit hit)
            {
                Run run = c.RunState<Run>();
                if (!c.Has("feastFork") || c.r.time >= run.forkUntil) return 1;
                return 1 + c.Arg("feastFork", 1) * run.forkStacks;
            }

            public override void OnKill(SinCtx c, Enemy e) => c.RunState<Run>().roundKills++;

            // 위장 주머니: 모아 둔 적을 대쉬할 때 가까운 적들에게 뱉어 날린다
            public override void OnDash(SinCtx c)
            {
                Run run = c.RunState<Run>();
                if (!c.Has("stomachPouch") || run.stomach.Count == 0) return;
                RunState r = c.r;
                Player p = r.player;
                List<Enemy> targets = r.enemies.Where(o => o.hp > 0).OrderBy(o => Distance(o, p)).ToList();
                for (int i = 0; i < run.stomach.Count; i++)
                {
                    Vector2 dir;
                    if (targets.Count > 0) { Enemy t = targets[i % targets.Count]; dir = Unit(t.x - p.x, t.y - p.y); }
                    else { float a = (i - (run.stomach.Count - 1) / 2f) * .35f; dir = new Vector2(Mathf.Cos(a) * p.facing, Mathf.Sin(a)); }
                    if (targets.Count > 0 && i >= targets.Count) dir = Rotate(dir, (i / targets.Count) * .22f);
                    run.spits.Add(new Spit { x = p.x, y = p.y, vx = dir.x * SpitSpeed, vy = dir.y * SpitSpeed, life = SpitLife, type = run.stomach[i], spin = r.random() * 6 });
                }
                Fx fx = Show(c, p.x, p.y, "spitOut", .35f, run.stomach.Count);
                fx.followHero = true;
                run.stomach.Clear();
                c.combat.Event(r, "hit", 2);
                r.shake = Mathf.Max(r.shake, c.combat.F.stickShake * 3);
            }

            // 식탁보 조각: 모아 둔 보호막이 맞은 만큼 막는다 (체력을 되돌려 줌, 죽음 판정 전)
            public override void OnHurt(SinCtx c, float dealt)
            {
                Run run = c.RunState<Run>();
                if (run.shield <= 0 || dealt <= 0) return;
                float absorb = Mathf.Min(run.shield, dealt);
                run.shield -= absorb;
                c.r.hp = Mathf.Min(c.r.maxHp, c.r.hp + absorb);
                Fx fx = Show(c, c.r.player.x, c.r.player.y, "shieldHit", .4f, absorb);
                fx.followHero = true;
            }

            public override void Update(SinCtx c, float dt)
            {
                Run run = c.RunState<Run>();
                RunState r = c.r;
                float now = r.time;
                if (now >= run.clothUntil) run.clothStacks = 0;
                if (now >= run.forkUntil) run.forkStacks = 0;
                float reach = ReachOf(c);
                foreach (Enemy e in r.enemies.ToList())
                {
                    if (c.EnemyStateOrNull<Foe>(e) is not { watching: true } foe) continue;
                    if (e.hp <= 0 || now > foe.until) { foe.watching = false; continue; }
                    if (now <= foe.since) continue;
                    // 이빨 달린 실: 끌려오는 동안 0.2초마다 실이 물어뜯음
                    if (c.Has("toothedThread") && now <= foe.yankEnd && now >= foe.gnawAt)
                    {
                        foe.gnawAt = now + Mathf.Max(.05f, c.Arg("toothedThread"));
                        Gnaw(c, e);
                        if (e.hp <= 0) { foe.watching = false; continue; }
                    }
                    if (Gap(c, e) > reach) continue;
                    foe.watching = false;
                    foe.bitten = true;
                    int n = HitsFor(c, e, foe.bound);
                    for (int i = 0; i < n; i++) run.bites.Add(new Bite { e = e, foe = foe, at = now + i * Interval, n = i + 1, of = n });
                }
                for (int i = 0; i < run.bites.Count; i++)
                {
                    Bite b = run.bites[i];
                    if (now < b.at) continue;
                    run.bites.RemoveAt(i--);
                    Chomp(c, b);
                }
                UpdateSpits(c, dt);
            }

            // ---------------------------------------------------------------- 물기

            void Chomp(SinCtx c, Bite b)
            {
                RunState r = c.r;
                Enemy e = b.e;
                if (e.hp <= 0 || c.EnemyStateOrNull<Foe>(e) != b.foe) return;
                Run run = c.RunState<Run>();
                // 8개 '통째로 삼키기': 체력이 기준 이하인 일반 적
                if (c.Power && !e.elite && !e.IsBoss && e.hp <= e.maxHp * c.Value(5, .2f))
                {
                    Swallow(c, e);
                    run.bites.RemoveAll(x => x.e == e);
                    return;
                }
                var H = c.combat.H;
                bool crit = r.random() < H.critChance + c.Arg("forkPin");
                float damage = BiteDamage(c) * (crit ? Mathf.Max(1, H.critMultiplier) : 1);
                var struck = new List<Enemy> { e };
                float total = Strike(c, e, damage, crit);
                if (Around(c))
                {
                    float radius = AroundOf(c);
                    foreach (Enemy o in r.enemies.ToList())
                    {
                        if (o == e || o.hp <= 0 || Distance(o, e) > radius) continue;
                        total += Strike(c, o, damage, crit);
                        struck.Add(o);
                        Fx side = Show(c, o, "bite", .3f, .62f);
                        side.data = new BiteFx { n = b.n, of = b.of, tier = c.tier, crit = crit, around = true };
                    }
                }
                Feed(c, e, total);
                // 손맛: 타가 거듭될수록 조금씩 더 멈추고 흔들린다 (마지막 타가 가장 묵직하게), 단계가 오를수록 조금 더
                bool last = b.n >= b.of;
                float k = b.of > 1 ? (b.n - 1f) / (b.of - 1f) : 1;
                float tierK = .8f + .1f * Mathf.Max(1, c.tier);
                var F = c.combat.F;
                r.freeze = Mathf.Max(r.freeze, (F.stickFreeze * (1 + .8f * k) + (last ? .035f : 0)) * tierK);
                r.shake = Mathf.Max(r.shake, (F.stickShake * (1.5f + 1.5f * k) + (last ? .07f : 0)) * tierK);
                c.combat.Event(r, "hit", last ? 2 : 1);
                Fx fx = Show(c, e, "bite", last ? .4f : .34f, last ? 1.12f : 1);
                fx.data = new BiteFx { n = b.n, of = b.of, tier = c.tier, crit = crit };
                // 트림 주머니: 물기 N번마다 주인공 둘레 충격파
                run.chomps++;
                if (c.Has("burpPouch") && run.chomps % Mathf.Max(1, Mathf.RoundToInt(c.Arg("burpPouch"))) == 0) Burp(c, BiteDamage(c));
                // 탐식의 아가리: 물기마다 둘레 적을 잠깐 빨아들임
                if (c.Has("gorgingMaw")) Vortex(c, e);
                foreach (Enemy o in struck) AfterStrike(c, o);
            }

            // 이빨 달린 실 한 타 (끌려오는 동안)
            void Gnaw(SinCtx c, Enemy e)
            {
                float dealt = Strike(c, e, BiteDamage(c) * GnawShare, false);
                Feed(c, e, dealt);
                c.r.shake = Mathf.Max(c.r.shake, c.combat.F.stickShake);
                c.combat.Event(c.r, "hit", 1);
                Fx fx = Show(c, e, "bite", .26f, .55f);
                fx.data = new BiteFx { n = 1, of = 1, tier = c.tier, gnaw = true };
                AfterStrike(c, e);
            }

            // 피해 한 번 (숫자 = 식탐 글꼴, 치명타면 치명타 숫자), 소금 결정
            float Strike(SinCtx c, Enemy e, float damage, bool crit)
            {
                RunState r = c.r;
                int before = r.effects.Count;
                float dealt = c.combat.DamageEnemy(r, e, damage, Element.Gluttony, kill: false, lift: c.combat.EnemyHeight(e) * .6f);
                if (crit && dealt > 0 && r.effects.Count > before && r.effects[^1].kind == FxKind.Number) r.effects[^1].crit = true;
                if (dealt <= 0) return 0;
                var F = c.combat.F;
                e.flash = Mathf.Max(e.flash, F.stickFlash);
                Vector2 tug = Unit(r.player.x - e.x, r.player.y - e.y);   // 입 쪽으로 움찔
                e.jolt = new Timed { x = tug.x, y = tug.y, time = F.stickJolt, max = F.stickJolt };
                if (c.Has("saltCrystal"))
                {
                    // 공용 저주 칸: 모든 피해에 곱해진다 (탐욕 깎은 금화와 같은 칸, 큰 쪽)
                    e.curse = Mathf.Max(e.curse, c.Arg("saltCrystal", 1));
                    e.curseTime = Mathf.Max(e.curseTime, c.Arg("saltCrystal"));
                }
                return dealt;
            }

            // 맞은 뒤: 물어 처치 (보상 → Kill) 또는 보스 문턱
            void AfterStrike(SinCtx c, Enemy e)
            {
                if (e.killed) return;
                if (e.hp > 0) { if (e.IsBoss) c.combat.BossThresholds(c.r, e); return; }
                BiteKill(c, e);
                c.combat.Kill(c.r, e, new List<Strand>());
            }

            // 물어 처치 보상 (세트 털실 + 특성)
            void BiteKill(SinCtx c, Enemy e)
            {
                RunState r = c.r;
                Run run = c.RunState<Run>();
                if (c.On && c.Value(4) > 0) r.yarn = Mathf.Min(c.combat.YarnMax(r), r.yarn + c.Value(4));
                if (c.Has("crustStitch")) c.combat.HealPlayer(r, c.Arg("crustStitch"));
                if (c.Has("swallowThimble"))
                {
                    int gain = Mathf.Min(Mathf.RoundToInt(c.Arg("swallowThimble")), Mathf.RoundToInt(c.Arg("swallowThimble", 1)) - run.thimbleGain);
                    if (gain > 0) { run.thimbleGain += gain; GrowHeart(r, gain); }
                }
                if (c.Has("endlessTablecloth"))
                {
                    run.clothStacks = Mathf.Min(Mathf.RoundToInt(c.Arg("endlessTablecloth", 1)), run.clothStacks + 1);
                    run.clothUntil = r.time + c.Arg("endlessTablecloth");
                }
                if (c.Has("feastFork"))
                {
                    run.forkStacks = Mathf.Min(Mathf.RoundToInt(c.Arg("feastFork", 2)), run.forkStacks + 1);
                    run.forkUntil = r.time + c.Arg("feastFork");
                }
                if (c.Has("stomachPouch") && run.stomach.Count < StomachMax) run.stomach.Add(e.type);
            }

            static void GrowHeart(RunState r, int gain)
            {
                r.maxHp += gain;
                r.hp = Mathf.Min(r.maxHp, r.hp + gain);
            }

            // 8개 '통째로 삼키기'
            void Swallow(SinCtx c, Enemy e)
            {
                RunState r = c.r;
                Run run = c.RunState<Run>();
                int gain = Mathf.Max(0, Mathf.Min(Mathf.RoundToInt(c.Value(6, 1)), Mathf.RoundToInt(c.Value(7, 10)) - run.swallowGain));
                run.swallowGain += gain;
                if (gain > 0) GrowHeart(r, gain);
                Fx fx = Show(c, e.x, e.y, "swallow", .5f, 1);
                fx.type = e.type; fx.elite = e.elite; fx.facing = e.facing;
                fx.data = new SwallowFx { fromX = e.x, fromY = e.y, height = c.combat.EnemyHeight(e), gain = gain };
                e.hp = 0;
                e.flash = 0;
                r.freeze = Mathf.Max(r.freeze, c.combat.F.stickFreeze * 3);
                r.shake = Mathf.Max(r.shake, c.combat.F.stickShake * 4);
                c.combat.Event(r, "hit", 3);
                BiteKill(c, e);
                c.combat.Kill(r, e, new List<Strand>());
                // 삼킨 적은 터지지 않고 빨려 들어간다: Kill 이 낸 처치 폭발을 지운다
                r.effects.RemoveAll(x => x.kind == FxKind.Burst && Mathf.Approximately(x.x, fx.x) && Mathf.Approximately(x.y, fx.y));
            }

            // 흡혈 (+ 식탁보 조각 보호막, 꿀단지 털실)
            void Feed(SinCtx c, Enemy from, float dealt)
            {
                RunState r = c.r;
                float rate = LeechRate(c);
                if (rate <= 0 || dealt <= 0) return;
                Run run = c.RunState<Run>();
                float want = dealt * rate;
                float before = r.hp;
                bool full = before >= r.maxHp - .01f;
                c.combat.Leech(r, rate, dealt);
                float healed = r.hp - before;
                float over = Mathf.Max(0, want - healed);
                float guard = 0;
                if (over > 0 && full && c.Has("tableclothScrap"))
                {
                    guard = Mathf.Min(over, Mathf.Max(0, r.maxHp * c.Arg("tableclothScrap") - run.shield));
                    run.shield += guard;
                }
                if (over > 0 && c.Has("honeyJar"))
                {
                    run.honey += over;
                    float every = Mathf.Max(1, c.Arg("honeyJar"));
                    while (run.honey >= every)
                    {
                        run.honey -= every;
                        r.yarn = Mathf.Min(c.combat.YarnMax(r), r.yarn + c.Arg("honeyJar", 1));
                        Fx drop = Show(c, r.player.x, r.player.y, "honey", .6f, 1);
                        drop.followHero = true;
                    }
                }
                if (healed >= 1 || guard > 0)
                {
                    Fx beam = Show(c, from, "leech", .42f, Mathf.Clamp(healed + guard, 1, 30));
                    beam.toX = r.player.x; beam.toY = r.player.y;
                    beam.bound = guard > 0 && healed < 1;   // 보호막으로 감 (그림 색)
                }
            }

            // 트림 주머니: 주인공 둘레 충격파 (한 타 피해 + 밀어냄)
            void Burp(SinCtx c, float damage)
            {
                RunState r = c.r;
                Player p = r.player;
                foreach (Enemy o in r.enemies.ToList())
                {
                    if (o.hp <= 0 || Distance(o, p) > BurpRadius) continue;
                    Strike(c, o, damage, false);
                    Vector2 u = Unit(o.x - p.x, o.y - p.y);
                    if (!o.IsBoss) o.push = new Timed { x = u.x * BurpPush, y = u.y * BurpPush, time = c.combat.F.stickTime };
                    AfterStrike(c, o);
                }
                Fx fx = Show(c, p.x, p.y, "burp", .5f, BurpRadius);
                fx.followHero = true;
                r.shake = Mathf.Max(r.shake, c.combat.F.stickShake * 3.5f);
                c.combat.Event(r, "hit", 2);
            }

            // 탐식의 아가리: 물린 적 둘레 적을 그쪽으로 잠깐 빨아들임
            void Vortex(SinCtx c, Enemy center)
            {
                RunState r = c.r;
                foreach (Enemy o in r.enemies)
                {
                    if (o == center || o.hp <= 0 || o.IsBoss) continue;
                    float d = Distance(o, center);
                    if (d > MawRadius || d < 1) continue;
                    float pull = Mathf.Min(MawPull, d - 28);
                    if (pull <= 0) continue;
                    o.push = new Timed { x = (center.x - o.x) / d * pull, y = (center.y - o.y) / d * pull, time = c.combat.F.stickTime };
                }
                Fx fx = Show(c, center, "vortex", .45f, MawRadius);
                fx.lift = 0;
            }

            // 위장 주머니 투사체
            void UpdateSpits(SinCtx c, float dt)
            {
                RunState r = c.r;
                Run run = c.RunState<Run>();
                var A = c.combat.A;
                for (int i = 0; i < run.spits.Count; i++)
                {
                    Spit s = run.spits[i];
                    s.x += s.vx * dt; s.y += s.vy * dt; s.life -= dt; s.spin += dt * 14;
                    Enemy hit = r.enemies.FirstOrDefault(o => o.hp > 0 && Distance(o, new Point(s.x, s.y)) <= SpitRadius + o.radius);
                    bool gone = s.life <= 0 || s.x < 0 || s.x > A.width || s.y < 0 || s.y > A.height;
                    if (hit == null && !gone) continue;
                    run.spits.RemoveAt(i--);
                    if (hit == null) continue;
                    float damage = r.damage * SpitDamage * Mathf.Max(0, 1 + c.Arg("crumbPouch"));
                    foreach (Enemy o in r.enemies.ToList())
                        if (o.hp > 0 && Distance(o, new Point(s.x, s.y)) <= SpitBlast) { Strike(c, o, damage, false); AfterStrike(c, o); }
                    Fx fx = Show(c, s.x, s.y, "spitHit", .45f, SpitBlast);
                    fx.lift = 0;
                    r.freeze = Mathf.Max(r.freeze, c.combat.F.stickFreeze * 1.5f);
                    r.shake = Mathf.Max(r.shake, c.combat.F.stickShake * 3);
                    c.combat.Event(r, "hit", 2);
                }
            }

            // ---------------------------------------------------------------- 도구

            static Vector2 Rotate(Vector2 v, float a) => new(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));

            static Fx Show(SinCtx c, Enemy e, string tag, float time, float size)
            {
                Fx fx = Show(c, e.x, e.y, tag, time, size);
                fx.follow = e;
                fx.lift = c.combat.EnemyHeight(e) * .55f;
                return fx;
            }

            static Fx Show(SinCtx c, float x, float y, string tag, float time, float size)
            {
                Fx fx = c.combat.Spawn(c.r, FxKind.Sin, x, y, new FxSpec { time = time, size = size, alpha = 1 });
                fx.element = Element.Gluttony; fx.tag = tag;
                fx.seed = c.r.random() * 100;
                return fx;
            }
        }
    }
}
