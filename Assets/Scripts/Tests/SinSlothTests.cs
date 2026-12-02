// 28차-sloth: 나태 '미루기' — 묵힘 증가·최대, 바늘당 둔화, 다 묵힌 바늘 연속 타, 잠, 긴 낮잠 거품, 특성 몇 개 (EditMode, Main 씬 데이터)
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Sloth = TOD.Combat.SlothSin;

namespace TOD.Tests
{
    public class SinSlothTests
    {
        GameDatabase db;
        Combat combat;
        Scene opened;
        string realSaveKey;
        readonly List<Enemy> mine = new();

        [OneTimeSetUp]
        public void LoadDatabase()
        {
            db = Object.FindAnyObjectByType<GameDatabase>();
            if (db == null)
            {
                opened = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Additive);
                db = Object.FindAnyObjectByType<GameDatabase>();
            }
            Assert.IsNotNull(db);
            realSaveKey = db.gear.saveKey;
            db.gear.saveKey = realSaveKey + ".tests";
            Space.Configure(db.arena);
            combat = new Combat(db);
        }

        [OneTimeTearDown]
        public void Close()
        {
            PlayerPrefs.DeleteKey(db.gear.saveKey);
            db.gear.saveKey = realSaveKey;
            if (opened.IsValid()) EditorSceneManager.CloseScene(opened, true);
        }

        // 나태 세트 tier 단계(0 = 꺼짐) + 특성 조각
        RunState Run(int tier, params string[] traits)
        {
            mine.Clear();
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .5f);
            r.roundLength = 9999;
            r.player.x = 500; r.player.y = 350;
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = db.Set("sloth"), tier = tier, count = tier * 2, size = tier * 2 });
            foreach (string id in traits) g.traits.Add(db.gear.pieces.First(p => p.trait == id));
            r.gearStats = g;
            return r;
        }

        Combat.SinCtx Ctx(RunState r) => combat.SinContext(r, Element.Sloth);

        Enemy Add(RunState r, float x, float y = 350)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = 100000, maxHp = 100000, radius = def.radius, speed = 0, damage = 0, wait = 99, action = EnemyAction.Move };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            mine.Add(e);
            return e;
        }

        Strand Stick(RunState r, Enemy e, bool extra = true)
        {
            var s = new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck, element = Element.Sloth, birth = r.time, landed = r.time, extra = extra };
            r.strands.Add(s);
            return s;
        }

        void Step(RunState r, float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 60f)
            {
                combat.Update(r, 1 / 60f, new CombatInput { aim = new Vector2(500, 0) });
                r.enemies.RemoveAll(e => !mine.Contains(e));   // 시간이 흐르며 나온 적은 치운다
            }
        }

        void Pull(RunState r) => combat.Update(r, .0001f, new CombatInput { pull = true, aim = new Vector2(500, 0) });

        Strand Ripe(RunState r, Enemy e)
        {
            Strand s = Stick(r, e);
            Sloth.Needle n = Ctx(r).NeedleState<Sloth.Needle>(s);
            n.weight = Sloth.Max(Ctx(r)); n.ripe = true;
            return s;
        }

        [Test]
        public void WeightGrowsToMax()
        {
            RunState r = Run(1);
            Enemy e = Add(r, 700);
            Strand s = Stick(r, e);
            // 29차: 값은 씬 단계 표에서 (2개 1초 +40% · 최대 +150%, 8개 최대 +500%)
            float[] t1 = db.Set("sloth").tiers[0].values, t4 = db.Set("sloth").tiers[3].values;
            Step(r, 1);
            Assert.AreEqual(t1[0], Sloth.Weight(Ctx(r), s), .02f, "2개: 1초에 values[0]");
            Assert.IsFalse(Sloth.Ripe(Ctx(r), s));
            Step(r, Mathf.Ceil(t1[1] / t1[0]) + 1);
            Assert.AreEqual(t1[1], Sloth.Weight(Ctx(r), s), 1e-3f, "최대 values[1]");
            Assert.IsTrue(Sloth.Ripe(Ctx(r), s), "다 묵힘");

            r = Run(4);
            e = Add(r, 700);
            s = Stick(r, e);
            Step(r, Mathf.Ceil(t4[1] / t4[0]) + 2);
            Assert.AreEqual(t4[1], Sloth.Weight(Ctx(r), s), 1e-3f, "8개: 최대 values[1]");
        }

        [Test]
        public void PullScalesWithWeight()
        {
            RunState r = Run(4);
            Enemy e = Add(r, 700);
            Strand s = Ripe(r, e);
            var hit = new Combat.PullHit { enemy = e, count = 1, direct = 1, strands = new List<Strand> { s } };
            float max = db.Set("sloth").tiers[3].values[1];
            Assert.AreEqual(1 + max, combat.SinPullMultiplier(r, null, e, hit), 1e-3f, "다 묵힌 바늘 하나 = ×(1 + 최대)");
            hit.count = 2;   // 다른 실이 하나 더 지나갔으면 그 몫은 그대로
            Assert.AreEqual(1 + max / 2, combat.SinPullMultiplier(r, null, e, hit), 1e-3f);
        }

        [Test]
        public void SlowPerNeedle()
        {
            RunState r = Run(2);
            Enemy e = Add(r, 700);
            for (int i = 0; i < 3; i++) Stick(r, e);
            Step(r, .1f);
            Assert.AreEqual(.18f, e.slow, 1e-3f, "4개: 바늘 3개 × 6%");
            r.strands.Clear();
            Step(r, .3f);
            Assert.AreEqual(0f, e.slow, "바늘이 빠지면 풀림");
        }

        // 다 묵힌 바늘을 당기면 단계 타수만큼 친다 (첫 타 = 당기기, 나머지는 뒤이어). 6개부터 잠듦
        [Test]
        public void RipeNeedleHitsByTierAndSleeps()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy e = Add(r, 700);
                Ripe(r, e);
                Pull(r);
                float hp = e.hp;
                Assert.Less(hp, e.maxHp, $"{tier}단계 당기기");
                int drops = 0;
                for (int i = 0; i < 90; i++)
                {
                    Step(r, 1 / 60f);
                    if (e.hp < hp) { drops++; hp = e.hp; }
                }
                int hits = Ctx(r).Hits;
                Assert.AreEqual(hits - 1, drops, $"{tier}단계: 다 묵힌 바늘 {hits}타");
                if (tier >= 3) Assert.Greater(e.sleepTime, 0f, $"{tier}단계: 잠듦");
                else Assert.AreEqual(0f, e.sleepTime, $"{tier}단계: 아직 안 잠");
            }
        }

        [Test]
        public void UnripeNeedleDoesNotEcho()
        {
            RunState r = Run(4);
            Enemy e = Add(r, 700);
            Stick(r, e);
            Step(r, .5f);
            Pull(r);
            float hp = e.hp;
            Step(r, 1);
            Assert.AreEqual(hp, e.hp, "덜 묵힌 바늘은 한 타");
            Assert.AreEqual(0f, e.sleepTime);
        }

        // 8개 긴 낮잠: 잠든 적 둘레 거품 → 안의 적도 멈추고, 끝날 때 안에 박힌 바늘이 똑딱 터진다
        [Test]
        public void LongNapBubble()
        {
            RunState r = Run(4);
            Enemy a = Add(r, 700), near = Add(r, 760), far = Add(r, 1100);
            Ripe(r, a);
            Pull(r);
            var run = Ctx(r).RunState<Sloth.Run>();
            Assert.AreEqual(1, run.bubbles.Count, "거품");
            Step(r, .3f);
            Assert.Greater(near.stunTime, 0f, "거품 안의 적 멈춤");
            Assert.AreEqual(0f, far.stunTime, "거품 밖은 그대로");
            Stick(r, near);
            Stick(r, near);
            float hp = near.hp;
            Step(r, 2.2f);   // 1.5초 + 당기기 멈춤 + 똑딱 간격
            Assert.IsTrue(run.bubbles.All(b => b.popped), "1.5초 뒤 터짐");
            Assert.Less(near.hp, hp, "안에 박힌 바늘 피해가 터짐");
        }

        [Test]
        public void TraitsWithoutSet()
        {
            // 특성만: 약한 묵힘 + 늘어진 실타래 · 졸린 단추
            RunState r = Run(0, "saggingSkein", "sleepyButton");
            Combat.SinCtx c = Ctx(r);
            Assert.IsNotNull(c, "특성만 달아도 나태가 산다");
            Assert.AreEqual(Sloth.BaseRate * (1 + c.Arg("saggingSkein")), Sloth.Rate(c), 1e-4f);
            Assert.AreEqual(Sloth.BaseMax + c.Arg("sleepyButton"), Sloth.Max(c), 1e-4f);
            Enemy e = Add(r, 700);
            Stick(r, e);
            Step(r, .1f);
            Assert.AreEqual(Sloth.BaseSlow, e.slow, 1e-3f, "특성만: 바늘당 둔화 3%");

            // 잠 특성(하품 실밥)이 있으면 6개 전에도 다 묵힌 바늘이 선잠을 재움
            r = Run(0, "yawnStitch");
            e = Add(r, 700);
            Ripe(r, e);
            Pull(r);
            Assert.AreEqual(Sloth.DozeTime, e.sleepTime, .05f, "선잠");
        }

        [Test]
        public void HeavyButtonAndQuiltAndPillowcase()
        {
            RunState r = Run(1, "heavyButton", "quiltPatch", "pillowcaseBind");
            Combat.SinCtx c = Ctx(r);
            Enemy e = Add(r, 700);
            Ripe(r, e);
            r.yarn = 0;
            Pull(r);
            Assert.AreEqual(c.Arg("heavyButton"), r.yarn, 1e-4f, "무거운 단추: 다 묵힌 바늘을 당기면 털실");

            r.player.vx = r.player.vy = 0;
            Assert.AreEqual(1 - c.Arg("quiltPatch"), c.sin.TakenScale(c, null), 1e-4f, "이불 조각: 가만히 있으면");
            r.player.vx = 200;
            Assert.AreEqual(1f, c.sin.TakenScale(c, null), "움직이면 그대로");

            var sloth = (Sloth)c.sin;
            e.sleepTime = 0;
            Assert.AreEqual(0, sloth.BindDiscount(c, e));
            e.sleepTime = 1;
            Assert.AreEqual(db.bind.strands - Mathf.RoundToInt(c.Arg("pillowcaseBind")), sloth.BindDiscount(c, e), "베갯잇: 잠든 적은 바늘 3개로 결박");
            Assert.AreEqual(Mathf.Max(2, Mathf.RoundToInt(c.Arg("pillowcaseBind"))), combat.BindNeed(r, e), "결박에 필요한 가닥 = 3");
            Assert.IsTrue(combat.Bound(r, 3, e), "잠든 적은 3개로 결박");
            e.sleepTime = 0;
            Assert.IsFalse(combat.Bound(r, 3, e), "깨어 있으면 그대로");
        }

        [Test]
        public void LateCapAfterLongPause()
        {
            RunState r = Run(1, "lateCap");
            Combat.SinCtx c = Ctx(r);
            Enemy e = Add(r, 700);
            int normal = combat.BindNeed(r, null);
            Assert.AreEqual(normal, combat.BindNeed(r, e), "막 당긴 뒤에는 그대로");
            Step(r, c.Arg("lateCap", 0) + .2f);
            Assert.AreEqual(normal - Mathf.RoundToInt(c.Arg("lateCap", 1)), combat.BindNeed(r, e), "늦잠 모자: 당기기 사이가 길면 가닥 −1");
        }

        [Test]
        public void DreamWebAndHunter()
        {
            RunState r = Run(1, "dreamWeb", "dreamHunter");
            Combat.SinCtx c = Ctx(r);
            Enemy e = Add(r, 700);
            Strand s = Stick(r, e);
            e.sleepTime = 5;
            Step(r, 1);
            Assert.AreEqual(db.Set("sloth").tiers[0].values[0] * c.Arg("dreamWeb"), Sloth.Weight(c, s), .03f, "꿈 거미줄: 잠든 적 바늘은 2배 빨리");

            // 꿈 사냥꾼: 잠든 적을 처치하면 새 바늘이 다 묵힌 채
            r.strands.Clear();
            e.hp = 1;
            Ripe(r, e);
            Pull(r);
            Assert.LessOrEqual(e.hp, 0f);
            Enemy b = Add(r, 800);
            Strand fresh = new() { x = b.x, y = b.y, vx = 1, speed = 1, state = StrandState.Flight, element = Element.Sloth, birth = r.time, range = 999, maxRange = 999 };
            r.strands.Add(fresh);
            Step(r, .2f);
            Assert.AreEqual(StrandState.Stuck, fresh.state);
            Assert.IsTrue(Sloth.Ripe(c, fresh), "꿈 사냥꾼: 처음부터 다 묵힘");
        }
    }
}
