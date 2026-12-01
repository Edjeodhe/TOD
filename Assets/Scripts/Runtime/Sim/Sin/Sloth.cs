// 28차-sloth: 나태(ACEDIA) '미루기'. 그리기는 View/Sin/Sloth.cs.
// 세트: 적에게 박힌 바늘은 1초마다 무거워져(묵힘) 당길 때 세짐 (최대까지), 바늘이 박힌 적은 박힌 수 × 바늘당 둔화,
//       다 묵힌 바늘을 당기면 단계 타수만큼 연속으로 치고(첫 타 = 당기기, 나머지는 뒤이어 똑똑), 6개부터 그 적이 잠듦.
//       8개 '긴 낮잠': 잠든 적 둘레에 시간이 멈춘 거품(그 안의 적도 멈춤), 거품이 끝날 때 안에 박힌 바늘 피해가 '똑딱똑딱' 터짐.
// 특성만 달고 세트가 꺼져 있으면(2개 미만) 약한 묵힘(1초 +10%, 최대 +40%, 바늘당 둔화 3%, 1타)이 돌아 묵힘 특성이 일한다.
//       잠 특성(하품·꾸벅·자장가·꿈 거미줄·몽유·꿈 사냥꾼·베갯잇·백일몽)을 하나라도 달았으면 6개 전에도 다 묵힌 바늘이 '선잠'(1초)을 재운다.
// 단계 표 values: 0 1초마다 당기기, 1 최대, 2 바늘당 둔화, 3 잠듦(0/1), [4단계] 4 거품 시간. hits = 다 묵힌 바늘 타수.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public partial class Combat
    {
        public sealed class SlothSin : SinSet
        {
            public override Element Element => Element.Sloth;

            // 세트 없이 특성만 있을 때의 약한 묵힘
            public const float BaseRate = .10f, BaseMax = .40f, BaseSlow = .03f;
            public const float SlowCap = .7f;          // 바늘 둔화 상한
            public const float EchoShare = .5f;        // 다 묵힌 바늘이 뒤이어 치는 한 타 = 그 바늘 몫(묵힘 포함)의 50%
            public const float EchoGap = .1f;          // 연속 타 간격 (초)
            public const float DozeTime = 1f;          // 선잠 (6개 전, 잠 특성이 있을 때)
            public const float SleepFallback = 1.5f;   // 잠 시간 (SetDef.extraTime 이 0 일 때)
            public const float BubbleRadius = 150;     // 긴 낮잠 거품 반경 (전투장 px)
            public const float TockGap = .12f;         // 거품이 끝날 때 똑딱 간격
            public const int TockMax = 16;
            public const float QuakeRadius = 130;      // 잠의 무게추: 둘레 피해 반경
            public const float ClockRadius = 260;      // 멈춘 시계: 둘레 반경
            public const float CloneSide = 46;         // 백일몽: 분신이 주인공 뒤로 떨어진 거리 (px)

            static readonly string[] SleepTraits = { "yawnStitch", "noddingPin", "lullabyThread", "dreamWeb", "sleepwalkNeedle", "dreamHunter", "pillowcaseBind", "daydream" };

            // ---------------------------------------------------------------- 제 상태

            public class Needle { public float weight; public bool ripe; }   // weight = 당기기 증가 비율 (0.6 = +60%)
            public class Foe { public bool ours; public float sleepwalk; public float bubbleUntil; }
            public class Tick { public Enemy e; public float at, damage; public int n, of; public string kind; public bool ripe; }
            public class Bubble { public float x, y, start, until, max, radius; public Enemy center; public bool popped; }
            public class Run
            {
                public readonly List<Tick> ticks = new();
                public readonly List<Bubble> bubbles = new();
                public float lastPull, hunterUntil, cloneUntil, roundStart;
                public bool clockOn;   // 멈춘 시계가 둘레를 늦추는 중 (그림)
            }

            // ---------------------------------------------------------------- 단계 · 특성 값

            public static float Rate(SinCtx c) => (c.On ? c.Value(0) : BaseRate) * (1 + c.Arg("saggingSkein") + c.Arg("heavyKnotWeight") * c.r.knots.Count);
            public static float Max(SinCtx c)
            {
                float baseRate = c.On ? c.Value(0) : BaseRate;
                float max = (c.On ? c.Value(1) : BaseMax) + c.Arg("sleepyButton") + c.Arg("slowHourglass") * baseRate;   // 느린 모래시계: 묵힘이 +2초 더 이어짐
                if (c.Has("endlessAfternoon")) max += c.Arg("endlessAfternoon") * Mathf.Max(0, c.r.time - c.RunState<Run>().roundStart);
                return max;
            }
            public static float SlowPer(SinCtx c) => (c.On ? c.Value(2) : BaseSlow) + c.Arg("pillowStuffing");
            public static int EchoHits(SinCtx c) => c.On ? Mathf.Max(1, c.Hits) : 1;
            public static bool SetSleeps(SinCtx c) => c.On && c.Value(3) > 0;
            public static bool Dozes(SinCtx c) => SetSleeps(c) || SleepTraits.Any(c.Has);
            public static float Weight(SinCtx c, Strand s) => s.sinState?[(int)Element.Sloth] is Needle n ? n.weight : 0;
            public static bool Ripe(SinCtx c, Strand s) => s.sinState?[(int)Element.Sloth] is Needle n && n.ripe;
            public static bool Asleep(Enemy e) => e.sleepTime > 0;

            // 결박에 덜 필요한 가닥 수 (늦잠 모자 · 베갯잇 결박) → Combat.BindNeed
            public override int BindDiscount(SinCtx c, Enemy e)
            {
                int k = 0;
                if (c.Has("lateCap") && c.r.time - c.RunState<Run>().lastPull > c.Arg("lateCap", 0)) k += Mathf.RoundToInt(c.Arg("lateCap", 1));
                if (c.Has("pillowcaseBind") && e != null && Asleep(e)) k = Mathf.Max(k, c.db.bind.strands - Mathf.RoundToInt(c.Arg("pillowcaseBind")));
                return Mathf.Max(0, k);
            }

            // ---------------------------------------------------------------- 진입점

            public override void OnRoundStart(SinCtx c)
            {
                Run run = c.RunState<Run>();
                run.ticks.Clear(); run.bubbles.Clear();
                run.lastPull = run.roundStart = c.r.time;
                run.hunterUntil = run.cloneUntil = 0;
            }

            public override void OnStick(SinCtx c, Strand needle, Enemy e)
            {
                Run run = c.RunState<Run>();
                if (c.Has("dreamHunter") && c.r.time < run.hunterUntil)
                {
                    Needle n = c.NeedleState<Needle>(needle);
                    n.weight = Max(c); n.ripe = true;   // 꿈 사냥꾼: 처음부터 다 묵힌 채
                    Fx fx = Show(c, e, "ripe", .35f, 1);
                    fx.data = needle;
                }
            }

            // 백일몽: 잠든 적이 있는 동안 분신이 같은 방향으로 바늘을 하나 더 던진다 (털실 안 씀)
            public override void OnThrow(SinCtx c, List<Strand> needles)
            {
                if (!c.Has("daydream") || needles.Count == 0 || !c.r.enemies.Any(e => e.hp > 0 && Asleep(e))) return;
                Player p = c.r.player;
                Strand first = needles[0];
                Vector2 off = CloneOffset(p);
                Strand twin = first.Copy();
                twin.sinState = null; twin.extra = true; twin.anchor = null;
                twin.x = p.x + off.x; twin.y = p.y + off.y;
                c.r.strands.Add(twin);
                Run run = c.RunState<Run>();
                run.cloneUntil = c.r.time + .9f;
                Fx fx = c.combat.Spawn(c.r, FxKind.Sin, twin.x, twin.y, new FxSpec { time = .3f, size = 1, alpha = 1 });
                fx.element = Element.Sloth; fx.tag = "cloneThrow"; fx.angle = Mathf.Atan2(first.vy * c.combat.A.projectionY, first.vx);
            }

            public static Vector2 CloneOffset(Player p) => new(-p.facing * CloneSide, -14);

            public override float PullScale(SinCtx c, PullHit hit)
            {
                float k = 1;
                if (hit.strands != null && hit.strands.Count > 0)
                {
                    float sum = 0;
                    foreach (Strand s in hit.strands) sum += Weight(c, s);
                    sum *= ClockScale(c);
                    k += sum / Mathf.Max(1, hit.count);   // 박힌 바늘 몫만 묵힘만큼 세진다
                }
                if (c.Has("yawnStitch") && hit.enemy != null && Asleep(hit.enemy)) k *= 1 + c.Arg("yawnStitch");
                return k;
            }

            static float ClockScale(SinCtx c) => c.Has("stoppedClock") ? Mathf.Max(1, c.Arg("stoppedClock", 1)) : 1;

            public override void OnPullHit(SinCtx c, PullHit hit)
            {
                Enemy e = hit.enemy;
                Run run = c.RunState<Run>();
                Foe foe = c.EnemyState<Foe>(e);
                // 당기면 깬다 (몽유 바늘은 그 잠에서 정해진 번수만큼 깨우지 않음)
                if (Asleep(e) && foe.ours)
                {
                    if (foe.sleepwalk >= 1) foe.sleepwalk -= 1;
                    else e.sleepTime = 0;
                }
                List<Strand> ripe = hit.strands?.Where(s => Ripe(c, s)).ToList();
                if (ripe == null || ripe.Count == 0) return;
                // 다 묵힌 바늘 몫: 이 적이 받은 피해를 (타수 + 묵힘 합) 으로 나눠 그 바늘의 (1 + 묵힘) 만큼
                float clock = ClockScale(c);
                float sum = hit.strands.Sum(s => Weight(c, s)) * clock;
                float yawn = c.Has("yawnStitch") && Asleep(e) ? 1 + c.Arg("yawnStitch") : 1;
                float unit = hit.dealt / yawn / Mathf.Max(1, hit.count + sum);
                float share = ripe.Sum(s => unit * (1 + Weight(c, s) * clock));
                int hits = EchoHits(c);
                for (int i = 1; i < hits; i++)
                    run.ticks.Add(new Tick { e = e, at = c.r.time + i * EchoGap, damage = share * EchoShare, n = i + 1, of = hits, kind = "echo", ripe = true });
                if (c.Has("sleepWeight"))
                    run.ticks.Add(new Tick { e = e, at = c.r.time + Mathf.Max(1, hits - 1) * EchoGap + .04f, damage = share, n = hits, of = hits, kind = "quake", ripe = true });
                // 첫 타 그림 (당기기와 같이): 바늘이 무겁게 박히는 쿵
                Fx first = Show(c, e, "echo", .42f, 1);
                first.data = new Tick { e = e, n = 1, of = hits, ripe = true };
                if (e.hp <= 0)
                {
                    if (c.Has("sleepingSpool")) GiveYarn(c, c.Arg("sleepingSpool"));
                    return;
                }
                if (Dozes(c)) Sleep(c, e, SetSleeps(c));
            }

            public override void OnPullEnd(SinCtx c, PullInfo pull)
            {
                Run run = c.RunState<Run>();
                run.lastPull = c.r.time;
                if (c.Has("heavyButton") && pull.strands.Any(s => Ripe(c, s))) GiveYarn(c, c.Arg("heavyButton"));
            }

            public override void OnKill(SinCtx c, Enemy e)
            {
                if (c.Has("dreamHunter") && Asleep(e)) c.RunState<Run>().hunterUntil = c.r.time + c.Arg("dreamHunter");
            }

            public override float TakenScale(SinCtx c, Enemy source)
            {
                if (!c.Has("quiltPatch")) return 1;
                Player p = c.r.player;
                return Hypot(p.vx, p.vy) < 1 && p.dash <= 0 ? 1 - c.Arg("quiltPatch") : 1;
            }

            // 잠: full = 세트 6개 이상(진짜 잠), 아니면 선잠
            void Sleep(SinCtx c, Enemy e, bool full)
            {
                float time = (full ? (c.def.extraTime > 0 ? c.def.extraTime : SleepFallback) : DozeTime) + c.Arg("noddingPin");
                if (e.IsBoss) time *= c.def.bossSleepScale > 0 ? c.def.bossSleepScale : .3f;
                bool fresh = !Asleep(e);
                e.sleepTime = Mathf.Max(e.sleepTime, time);
                Foe foe = c.EnemyState<Foe>(e);
                foe.ours = true;
                foe.sleepwalk = c.Arg("sleepwalkNeedle");
                if (fresh) c.combat.Event(c.r, "sleep");
                Show(c, e, "sleep", .6f, 1);
                if (c.Has("lullabyThread"))
                    foreach (Enemy o in c.r.enemies)
                    {
                        if (o == e || o.hp <= 0 || Distance(o, e) > 160) continue;
                        o.slow = Mathf.Max(o.slow, c.Arg("lullabyThread", 0));
                        o.slowTime = Mathf.Max(o.slowTime, c.Arg("lullabyThread", 1));
                    }
                Run run = c.RunState<Run>();
                if (c.Power && full && run.bubbles.All(b => b.center != e || b.popped))
                {
                    float life = c.Value(4, 1.5f);
                    run.bubbles.Add(new Bubble { x = e.x, y = e.y, start = c.r.time, until = c.r.time + life, max = life, radius = BubbleRadius * (e.IsBoss ? 1.3f : 1), center = e });
                    c.combat.Event(c.r, "hit", 1);
                }
            }

            public override void Update(SinCtx c, float dt)
            {
                RunState r = c.r;
                Run run = c.RunState<Run>();
                float max = Max(c), rate = Rate(c), slowPer = SlowPer(c);
                float web = c.Has("dreamWeb") ? Mathf.Max(1, c.Arg("dreamWeb")) : 1;
                bool any = false;
                // 묵힘 + 박힌 수만큼 둔화
                foreach (Strand s in r.strands)
                {
                    if (s.state != StrandState.Stuck || s.target == null || s.target.hp <= 0) continue;
                    any = true;
                    Needle n = c.NeedleState<Needle>(s);
                    float k = Asleep(s.target) ? web : 1;
                    n.weight = Mathf.Min(Mathf.Max(n.weight, max), n.weight + rate * k * dt);
                    if (!n.ripe && n.weight >= max - 1e-4f)
                    {
                        n.ripe = true;
                        Fx fx = Show(c, s.target, "ripe", .35f, 1);
                        fx.data = s;
                    }
                    Enemy e = s.target;
                    int count = 0;
                    foreach (Strand o in r.strands) if (o.state == StrandState.Stuck && o.target == e) count++;
                    e.slow = Mathf.Max(e.slow, Mathf.Min(SlowCap, count * slowPer));
                    e.slowTime = Mathf.Max(e.slowTime, .15f);
                }
                // 멈춘 시계: 당기기를 참는 동안(바늘이 박혀 있는 동안) 둘레 적이 느려짐
                run.clockOn = c.Has("stoppedClock") && any;
                if (run.clockOn)
                    foreach (Enemy e in r.enemies)
                    {
                        if (e.hp <= 0 || Distance(e, r.player) > ClockRadius) continue;
                        e.slow = Mathf.Max(e.slow, c.Arg("stoppedClock", 0));
                        e.slowTime = Mathf.Max(e.slowTime, .15f);
                    }
                UpdateBubbles(c, run);
                UpdateTicks(c, run);
            }

            void UpdateBubbles(SinCtx c, Run run)
            {
                RunState r = c.r;
                foreach (Bubble b in run.bubbles)
                {
                    if (b.popped) continue;
                    if (r.time < b.until)
                    {
                        // 거품 안의 적은 멈춘다 (보스는 잠과 같은 비율만큼만)
                        float bossCut = c.def.bossSleepScale > 0 ? c.def.bossSleepScale : .3f;
                        foreach (Enemy e in r.enemies)
                        {
                            if (e.hp <= 0 || !Inside(b, e)) continue;
                            if (e.IsBoss && r.time - b.start > b.max * bossCut) continue;
                            e.stunTime = Mathf.Max(e.stunTime, .06f);
                            c.EnemyState<Foe>(e).bubbleUntil = b.until;
                        }
                        continue;
                    }
                    // 끝: 안에 박힌 바늘마다 똑딱
                    b.popped = true;
                    Fx pop = c.combat.Spawn(r, FxKind.Sin, b.x, b.y, new FxSpec { time = .45f, size = b.radius, alpha = 1 });
                    pop.element = Element.Sloth; pop.tag = "bubblePop";
                    int k = 0;
                    var needles = r.strands.Where(s => s.state == StrandState.Stuck && s.target != null && s.target.hp > 0 && Inside(b, s.target)).Take(TockMax).ToList();
                    foreach (Strand s in needles)
                    {
                        k++;
                        run.ticks.Add(new Tick { e = s.target, at = r.time + k * TockGap, damage = r.damage * (1 + Weight(c, s)), n = k, of = needles.Count, kind = "tock", ripe = Ripe(c, s) });
                    }
                    c.combat.Event(r, "hit", 2);
                }
                run.bubbles.RemoveAll(b => b.popped && r.time > b.until + 2);
            }

            // 털실 돌려받기 (상한까지)
            static void GiveYarn(SinCtx c, float amount) { if (amount > 0) c.r.yarn = Mathf.Min(c.combat.YarnMax(c.r), c.r.yarn + amount); }

            static bool Inside(Bubble b, Enemy e) => Hypot(e.x - b.x, e.y - b.y) <= b.radius + e.radius * .5f;

            void UpdateTicks(SinCtx c, Run run)
            {
                RunState r = c.r;
                for (int i = 0; i < run.ticks.Count; i++)
                {
                    Tick t = run.ticks[i];
                    if (r.time < t.at) continue;
                    run.ticks.RemoveAt(i--);
                    if (t.e.hp <= 0) continue;
                    Strike(c, t, t.e, t.damage);
                    if (t.kind == "quake")
                        foreach (Enemy o in r.enemies.ToList())
                            if (o != t.e && o.hp > 0 && Distance(o, t.e) <= QuakeRadius) Strike(c, t, o, t.damage);
                }
            }

            void Strike(SinCtx c, Tick t, Enemy e, float damage)
            {
                RunState r = c.r;
                if (c.Has("yawnStitch") && Asleep(e)) damage *= 1 + c.Arg("yawnStitch");
                float hp = e.hp;
                c.combat.DamageEnemy(r, e, damage, Element.Sloth, kill: false, lift: c.combat.EnemyHeight(e) * .6f);
                // 타가 거듭될수록 조금씩 더 멈추고 흔들린다 (마지막 타가 가장 묵직하게)
                bool last = t.n >= t.of;
                float k = t.of > 1 ? (t.n - 1f) / (t.of - 1f) : 1;
                var F = c.combat.F;
                r.freeze = Mathf.Max(r.freeze, F.stickFreeze * (1 + k) + (last ? .03f : 0));
                r.shake = Mathf.Max(r.shake, F.stickShake * (1.4f + 1.6f * k) + (last ? .06f : 0));
                e.flash = Mathf.Max(e.flash, F.stickFlash);
                Vector2 kick = Unit(e.x - r.player.x, e.y - r.player.y);
                e.jolt = new Timed { x = kick.x, y = kick.y, time = F.stickJolt, max = F.stickJolt };
                Fx fx = Show(c, e, t.kind, t.kind == "tock" ? .32f : .38f, 1);
                fx.data = t;
                c.combat.Event(r, "hit", last ? 2 : 1);   // 타격음 겹 (24차-hit-audio)
                if (e.hp <= 0 && hp > 0)
                {
                    if (t.ripe && c.Has("sleepingSpool")) GiveYarn(c, c.Arg("sleepingSpool"));
                    c.combat.Kill(r, e, new List<Strand>());
                }
                else if (e.IsBoss) c.combat.BossThresholds(r, e);
            }

            static Fx Show(SinCtx c, Enemy e, string tag, float time, float size)
            {
                Fx fx = c.combat.Spawn(c.r, FxKind.Sin, e.x, e.y, new FxSpec { time = time, size = size, alpha = 1 });
                fx.element = Element.Sloth; fx.tag = tag; fx.follow = e;
                fx.lift = c.combat.EnemyHeight(e) * .55f;
                fx.seed = c.r.random() * 100;
                return fx;
            }
        }

    }
}
