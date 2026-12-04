// 28차-gluttony: 식탐 '물어뜯기' — 물기 거리·타수·피해·흡혈·둘레·삼키기·털실, 특성 몇 개 (EditMode, Main 씬 데이터)
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Glut = TOD.Combat.GluttonySin;

namespace TOD.Tests
{
    public class SinGluttonyTests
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

        // 식탐 세트 tier 단계(0 = 꺼짐) + 특성 조각. 치명타가 안 나게 random = .99
        RunState Run(int tier, params string[] traits)
        {
            mine.Clear();
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .99f);
            r.roundLength = 9999;
            r.player.x = 500; r.player.y = 350;
            r.damage = 10;
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = db.Set("gluttony"), tier = tier, count = tier * 2, size = tier * 2 });
            foreach (string id in traits) g.traits.Add(db.gear.pieces.First(p => p.trait == id));
            r.gearStats = g;
            return r;
        }

        Combat.SinCtx Ctx(RunState r) => combat.SinContext(r, Element.Gluttony);

        Enemy Add(RunState r, float x, float y = 350, float hp = 100000, bool elite = false)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = hp, maxHp = Mathf.Max(hp, 100), radius = def.radius, speed = 0, damage = 0, wait = 99, action = EnemyAction.Move, elite = elite };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            mine.Add(e);
            return e;
        }

        void Step(RunState r, float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 60f)
            {
                combat.Update(r, 1 / 60f, new CombatInput { aim = new Vector2(500, 0) });
                r.enemies.RemoveAll(e => !mine.Contains(e));   // 시간이 흐르며 나온 적은 치운다
            }
        }

        // 당기기로 맞은 것처럼 (끌려오기 없이 지켜보기만 시작)
        void Pulled(RunState r, Enemy e, bool bound = false)
        {
            Combat.SinCtx c = Ctx(r);
            c.sin.OnPullHit(c, new Combat.PullHit { enemy = e, count = 1, direct = 1, bound = bound });
        }

        // 물기 횟수 (이펙트는 금방 사라지므로 시뮬레이션 셈으로)
        int Bites(RunState r) => Ctx(r).RunState<Glut.Run>().chomps;

        [Test]
        public void BitesOnlyWhenPulledClose()
        {
            RunState r = Run(1);
            Enemy near = Add(r, 600), far = Add(r, 900), idle = Add(r, 560, 300);
            Pulled(r, near); Pulled(r, far);
            Step(r, .6f);
            Assert.Less(near.hp, near.maxHp, "끌려와 가까운 적은 물림");
            Assert.AreEqual(far.maxHp, far.hp, "멀면 안 물림");
            Assert.AreEqual(idle.maxHp, idle.hp, "당기지 않은 적은 가까워도 안 물림");
            float before = near.hp;
            Step(r, .6f);
            Assert.AreEqual(before, near.hp, "당기기 한 번에 한 번만 문다");
        }

        // 29차: 물기 몫은 씬 데이터(단계 values[0])에서 읽는다. 한 타 피해는 실 피해 10 × 몫을 반올림한 정수
        float Share(int tier) => db.Set("gluttony").tiers[tier - 1].values[0];
        float Bite(int tier) => Mathf.Round(10 * Share(tier));

        [Test]
        public void HitsDamageAndLeechPerTier()
        {
            int[] hits = { 1, 2, 3, 4 };
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                r.hp = 1;
                Enemy e = Add(r, 600);
                Pulled(r, e);
                Step(r, .8f);
                Assert.AreEqual(hits[tier - 1], Bites(r), $"{tier * 2}개: 물기 타수");
                float dealt = e.maxHp - e.hp;
                Assert.AreEqual(hits[tier - 1] * Bite(tier), dealt, .01f, $"{tier * 2}개: 한 타 = 실 피해 × {Share(tier)}");
                float rate = Glut.LeechRate(Ctx(r));
                Assert.AreEqual(new[] { .15f, .2f, .25f, .3f }[tier - 1], rate, 1e-4f);
                Assert.Greater(r.hp - 1, 0, "흡혈");
                Assert.LessOrEqual(r.hp - 1, dealt * rate + hits[tier - 1], "흡혈 = 준 피해 × 비율");
            }
        }

        [Test]
        public void EliteGetsSixAtEight()
        {
            RunState r = Run(4);
            Enemy e = Add(r, 600, elite: true);
            Pulled(r, e);
            Step(r, 1f);
            Assert.AreEqual(6, Bites(r), "8개: 정예·보스는 6타");
            r = Run(3);
            e = Add(r, 600, elite: true);
            Pulled(r, e);
            Step(r, 1f);
            Assert.AreEqual(3, Bites(r), "6개: 정예도 단계 타수");
        }

        [Test]
        public void AroundFromSix()
        {
            RunState r = Run(2);
            Enemy e = Add(r, 600), side = Add(r, 660);
            Pulled(r, e);
            Step(r, .6f);
            Assert.AreEqual(side.maxHp, side.hp, "4개: 둘레 없음");

            r = Run(3);
            e = Add(r, 600); side = Add(r, 660);
            Enemy away = Add(r, 600 + Glut.AroundRadius + 40);
            Pulled(r, e);
            Step(r, .8f);
            Assert.AreEqual(3 * Bite(3), side.maxHp - side.hp, .01f, "6개: 둘레 적도 3타");
            Assert.AreEqual(away.maxHp, away.hp, "둘레 밖은 안 맞음");
        }

        [Test]
        public void SwallowAtEight()
        {
            RunState r = Run(4);
            float max = r.maxHp;
            Enemy e = Add(r, 600, hp: 18);
            e.maxHp = 100;
            Pulled(r, e);
            Step(r, .1f);
            Assert.IsTrue(r.effects.Any(f => f.tag == "swallow" && f.element == Element.Gluttony));
            Step(r, .5f);
            Assert.LessOrEqual(e.hp, 0, "20% 이하 일반 적은 통째로 삼킴");
            Assert.AreEqual(max + 1, r.maxHp, "최대 체력 +1");
            Assert.AreEqual(0, Bites(r), "삼키면 물기 타는 더 없음");

            Enemy elite = Add(r, 600, hp: 18, elite: true);
            elite.maxHp = 100;
            elite.hp = 18;
            Ctx(r).RunState<Glut.Run>().swallowGain = 0;
            Pulled(r, elite);
            Step(r, .05f);
            Assert.IsFalse(r.effects.Any(f => f.tag == "swallow" && f.elite), "정예는 안 삼킴");

            // 라운드 상한 10
            r = Run(4);
            Ctx(r).RunState<Glut.Run>().swallowGain = 10;
            max = r.maxHp;
            e = Add(r, 600, hp: 10);
            e.maxHp = 100;
            Pulled(r, e);
            Step(r, .6f);
            Assert.LessOrEqual(e.hp, 0);
            Assert.AreEqual(max, r.maxHp, "라운드당 +10 까지");
        }

        [Test]
        public void BiteKillGivesYarn()
        {
            RunState r = Run(1);
            r.yarn = 0;
            Enemy e = Add(r, 600, hp: 5);
            Pulled(r, e);
            Step(r, .4f);
            Assert.IsTrue(e.killed, "물어 처치");
            Assert.AreEqual(1, r.yarn, .01f, "털실 +1");
        }

        [Test]
        public void RealPullBites()
        {
            RunState r = Run(2);
            Enemy e = Add(r, 600);
            r.strands.Add(new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck, element = Element.Gluttony, birth = r.time, landed = r.time, extra = true });
            combat.Update(r, .0001f, new CombatInput { pull = true, aim = new Vector2(500, 0) });
            float afterPull = e.hp;
            Assert.Less(afterPull, e.maxHp, "당기기 피해");
            Step(r, .8f);
            Assert.AreEqual(2, Bites(r), "끌려와 2번 물림");
            Assert.AreEqual(2 * Bite(2), afterPull - e.hp, .01f);
        }

        [Test]
        public void TraitOnlyWeakBiteAndModifiers()
        {
            RunState r = Run(0, "crumbPouch");
            Enemy e = Add(r, 600);
            Pulled(r, e);
            Step(r, .6f);
            Assert.AreEqual(1, Bites(r), "특성만: 1타");
            Assert.AreEqual(10 * Glut.WeakShare * 1.15f, e.maxHp - e.hp, .51f, "약한 물기 × 부스러기 주머니 +15%");

            r = Run(1, "greasyThread", "gluttonJaw");
            Assert.AreEqual(Glut.Reach * 1.2f * 2, Glut.ReachOf(Ctx(r)), .01f, "기름 묻은 실 +20%, 대식가의 턱 ×2");
            Assert.AreEqual(Share(1) * .8f, Glut.Share(Ctx(r)), 1e-4f, "턱 피해 -20%");

            r = Run(2, "gorgeSkein");
            e = Add(r, 600);
            Pulled(r, e, bound: true);
            Step(r, .8f);
            Assert.AreEqual(4, Bites(r), "탐식 실타래: 결박으로 끌려온 적 물기 2배");

            r = Run(1, "meatHook");
            Assert.AreEqual(1.3f, Ctx(r).sin.YankScale(Ctx(r), new Combat.PullHit { enemy = e }), 1e-4f, "고기 갈고리");
        }

        [Test]
        public void ShieldBurpAndStomach()
        {
            // 식탁보 조각: 체력이 가득할 때 흡혈 → 보호막 (최대 체력 10%까지), 맞으면 막음
            RunState r = Run(4, "tableclothScrap");
            r.hp = r.maxHp;
            Enemy e = Add(r, 600);
            Pulled(r, e);
            Step(r, .8f);
            var run = Ctx(r).RunState<Glut.Run>();
            Assert.Greater(run.shield, 0, "보호막이 쌓임");
            Assert.LessOrEqual(run.shield, r.maxHp * .1f + 1e-3f);
            float shield = run.shield;
            r.hp = r.maxHp - 5;
            Ctx(r).sin.OnHurt(Ctx(r), 3);
            Assert.AreEqual(shield - 3, run.shield, 1e-3f);

            // 트림 주머니: 물기 5번마다 충격파
            r = Run(4, "burpPouch");
            e = Add(r, 600);
            Enemy side = Add(r, 500, 300);
            Pulled(r, e);
            Step(r, .7f);
            e = Add(r, 600, 400);
            Pulled(r, e);
            Step(r, .7f);
            Assert.AreEqual(8, Ctx(r).RunState<Glut.Run>().chomps, "4타 × 2");
            Assert.AreEqual(Bite(4), side.maxHp - side.hp, .01f, "물기 8번 → 트림 1번 (주인공 둘레 적에게 한 타)");

            // 위장 주머니: 물어 처치한 적을 모았다가 대쉬하면 뱉음
            r = Run(1, "stomachPouch");
            Enemy food = Add(r, 600, hp: 5);
            Pulled(r, food);
            Step(r, .4f);
            Assert.AreEqual(1, Ctx(r).RunState<Glut.Run>().stomach.Count, "삼킨 적 1");
            Enemy target = Add(r, 800);
            Ctx(r).sin.OnDash(Ctx(r));
            Assert.AreEqual(0, Ctx(r).RunState<Glut.Run>().stomach.Count);
            Step(r, .5f);
            Assert.AreEqual(10 * Glut.SpitDamage, target.maxHp - target.hp, .51f, "뱉은 적 = 실 피해 × 3");
        }
    }
}
