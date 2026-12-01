// 28차-pride: 교만 '왕관 착용' — 단계별 간격 · 지속 · 배율, 금빛 별 타수, 자만, 8개 대관식(충격파 기절 · 시간 연장), 특성 (EditMode, Main 씬 데이터)
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class SinPrideTests
    {
        GameDatabase db;
        Combat combat;
        Scene opened;
        string realSaveKey;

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

        SetTier T(int tier) => db.Set("pride").tiers[tier - 1];

        // 교만 단계 tier(0 = 세트 없음) + 특성 조각들. 판을 거치지 않고 GearStats 를 직접 만든다
        RunState Run(int tier, params string[] traits)
        {
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .5f);
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = db.Set("pride"), tier = tier, count = tier * 2, size = tier * 2 });
            foreach (string t in traits)
            {
                PieceDef p = db.gear.pieces.FirstOrDefault(d => d.trait == t);
                Assert.IsNotNull(p, t);
                g.traits.Add(p);
            }
            r.gearStats = g;
            r.roundLength = 9999;
            r.yarn = 10;
            r.player.x = 500; r.player.y = 350;
            return r;
        }

        Enemy Add(RunState r, float x, float y, float hp = 100000)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = hp, maxHp = hp, radius = def.radius, speed = 0, damage = 0, wait = 99, action = EnemyAction.Move };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            return e;
        }

        void Throw(RunState r, Enemy at)
        {
            r.freeze = 0; r.frameStop = false;   // 대관식 충격파의 짧은 멈춤이 던지기를 삼키지 않게
            combat.Update(r, 1 / 60f, new CombatInput { shoot = true, aim = new Vector2(at.x, at.y) });
        }

        void Step(RunState r, float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 60f) { r.freeze = 0; r.frameStop = false; combat.Update(r, 1 / 60f, new CombatInput()); }
        }

        float Private(string name, RunState r, params object[] more)
        {
            MethodInfo m = typeof(Combat).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            return (float)m.Invoke(combat, new object[] { r }.Concat(more).ToArray());
        }

        void RoundStart(RunState r) =>
            typeof(Combat).GetMethod("SinsRoundStart", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(combat, new object[] { r });

        [Test]
        public void CrownCycleFollowsTier()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Add(r, 1100, 600);
                RoundStart(r);
                Step(r, 2.9f);
                Assert.AreEqual(0, combat.PrideCrownPower(r), $"{tier}단계: 3초 전엔 안 씀");
                Step(r, .2f);
                Assert.AreEqual(1, combat.PrideCrownPower(r), $"{tier}단계: 라운드 3초 뒤 첫 왕관");
                Combat.PrideState s = combat.PrideOf(r);
                Assert.AreEqual(T(tier).values[1], s.crownMax, 1e-4f, $"{tier}단계 지속");
                Step(r, T(tier).values[1]);
                Assert.AreEqual(0, combat.PrideCrownPower(r), $"{tier}단계: 지속 뒤 벗겨짐");
                Assert.AreEqual(T(tier).values[0], s.wait, .2f, $"{tier}단계 간격 (벗겨진 뒤부터)");
                Assert.AreEqual(1, s.crowns);
            }
        }

        [Test]
        public void CrownBuffsOnlyWhileWorn()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy e = Add(r, 700, 350);
                Assert.AreEqual(1, combat.SinPullMultiplier(r, null, e), 1e-4f, "안 쓰면 배율 없음");
                Assert.AreEqual(1, Private("SinsMoveScale", r), 1e-4f);
                combat.PrideCrownNow(r);
                SetTier t = T(tier);
                Assert.AreEqual(1 + t.values[2], combat.SinPullMultiplier(r, null, e), 1e-4f, $"{tier}단계 당기기 피해");
                Assert.AreEqual(1 + t.values[3], Private("SinsMoveScale", r), 1e-4f, $"{tier}단계 이동");
                Assert.AreEqual(1 - t.values[4], Private("SinsTakenScale", r, (Enemy)null), 1e-4f, $"{tier}단계 받는 피해");
            }
        }

        [Test]
        public void StarsPerTierHitOtherEnemies()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy a = Add(r, 730, 350), b = Add(r, 840, 330), c = Add(r, 840, 390), d = Add(r, 900, 350);   // 대관식 충격파(190) 밖
                combat.PrideCrownNow(r);
                Throw(r, a);
                Step(r, .4f);
                Combat.PrideState s = combat.PrideOf(r);
                Assert.AreEqual(T(tier).hits, s.launched, $"{tier}단계 별 타수");
                Step(r, 1);
                Assert.AreEqual(T(tier).hits, s.starHits, $"{tier}단계 별이 모두 맞음");
                Assert.AreEqual(a.maxHp, a.hp, "다른 적이 있으면 다른 적부터");
                float star = combat.PrideStarDamage(r);
                Assert.Greater(star, 0);
                Assert.AreEqual(Combat.Round(star) * T(tier).hits, new[] { b, c, d }.Sum(e => e.maxHp - e.hp), 1e-2f, $"{tier}단계 별 피해");
            }
            // 혼자 있으면 같은 적
            RunState q = Run(2);
            Enemy only = Add(q, 650, 350);
            combat.PrideCrownNow(q);
            Throw(q, only);
            Step(q, 1.4f);
            Assert.AreEqual(2, combat.PrideOf(q).starHits, "같은 적을 침");
            Assert.Less(only.hp, only.maxHp);
        }

        [Test]
        public void NoStarsWithoutCrown()
        {
            RunState r = Run(3);
            Enemy a = Add(r, 650, 350);
            Add(r, 760, 350);
            Throw(r, a);
            Step(r, .5f);
            Assert.AreEqual(0, combat.PrideOf(r).launched);
        }

        [Test]
        public void VanityStacksUntilRoundEnd()
        {
            RunState r = Run(1);
            Enemy a = Add(r, 650, 350);
            Enemy weak = Add(r, 760, 350, 1);
            combat.PrideCrownNow(r);
            Throw(r, a);
            Step(r, 1);
            Combat.PrideState s = combat.PrideOf(r);   // 쓰러진 적은 풀로 돌아가 다시 나올 수 있어 hp 대신 자만으로 봄
            Assert.AreEqual(1, s.stacks, "쓴 동안 처치 = 자만 +1");
            Assert.AreEqual((1 + .01f) * (1 + T(1).values[2]), combat.SinPullMultiplier(r, null, a), 1e-4f, "자만 +1% × 왕관");
            RoundStart(r);
            Assert.AreEqual(0, s.stacks, "라운드가 바뀌면 사라짐");
            // 영광의 망토: 같은 층이면 남음
            RunState g = Run(1, "gloryCloak");
            Add(g, 900, 350);
            RoundStart(g);
            combat.PrideOf(g).stacks = 5;
            RoundStart(g);
            Assert.AreEqual(5, combat.PrideOf(g).stacks, "영광의 망토: 층 끝까지");
            g.floor++;
            RoundStart(g);
            Assert.AreEqual(0, combat.PrideOf(g).stacks);
        }

        [Test]
        public void CoronationShockwaveAndExtension()
        {
            RunState r = Run(4);
            Enemy near = Add(r, 560, 350), far = Add(r, 1100, 350);
            combat.PrideCrownNow(r);
            Assert.AreEqual(1, near.stunTime, 1e-4f, "대관식: 둘레 1초 기절");
            Assert.IsNotNull(near.yank, "밀쳐냄");
            Assert.AreEqual(0, far.stunTime, "멀면 안 맞음");
            Combat.PrideState s = combat.PrideOf(r);
            float before = s.crown;
            for (int i = 0; i < 10; i++)
            {
                Enemy v = Add(r, 900, 600, 1);
                typeof(Combat).GetMethod("Kill", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(combat, new object[] { r, v, new System.Collections.Generic.List<Strand>() });
            }
            Assert.AreEqual(before + 4, s.crown, 1e-3f, "처치마다 +0.5초, 최대 +4초");
            Assert.AreEqual(10, s.stacks);

            RunState t3 = Run(3);
            Enemy n3 = Add(t3, 560, 350);
            combat.PrideCrownNow(t3);
            Assert.AreEqual(0, n3.stunTime, "6개엔 대관식 없음");
        }

        [Test]
        public void TraitsWorkWithoutSet()
        {
            // 왕관 핀만: 1단계 간격 · 지속으로 왕관이 돌지만 세트 효과는 없음
            RunState r = Run(0, "crownPin", "polishedButton");
            Enemy a = Add(r, 650, 350);
            Add(r, 760, 350);
            RoundStart(r);
            Step(r, 3.05f);
            Assert.AreEqual(1, combat.PrideCrownPower(r), "특성만으로도 왕관");
            Assert.AreEqual(T(1).values[1] + .5f, combat.PrideOf(r).crownMax, 1e-4f, "왕관 핀 +0.5초");
            Assert.AreEqual(1.1f, combat.SinPullMultiplier(r, null, a), 1e-4f, "광낸 단추만 (세트 피해 없음)");
            Throw(r, a);
            Step(r, .5f);
            Assert.AreEqual(0, combat.PrideOf(r).launched, "세트 없으면 바늘 별 없음");

            // 군림하는 손: 다른 적 하나에게 별 1타
            RunState h = Run(0, "reigningHand");
            Enemy x = Add(h, 650, 350), y = Add(h, 760, 350);
            combat.PrideCrownNow(h);
            Throw(h, x);
            Step(h, 1.2f);
            Assert.AreEqual(1, combat.PrideOf(h).starHits);
            Assert.Less(y.hp, y.maxHp);

            // 간격 특성
            RunState i = Run(1, "boastStitch", "successionCrest");
            Add(i, 900, 350);
            combat.PrideCrownNow(i);
            Step(i, T(1).values[1] + .1f);
            Assert.AreEqual(T(1).values[0] - 1.5f, combat.PrideOf(i).wait, .15f, "자랑 실밥 + 계승의 문장 = 간격 -1.5초");
        }

        [Test]
        public void CrownVariantTraits()
        {
            // 두 개의 왕관: 벗겨지면 작은 왕관 3초, 효과 절반
            RunState r = Run(1, "twinCrowns");
            Enemy a = Add(r, 1100, 350);
            combat.PrideCrownNow(r);
            Step(r, T(1).values[1] + .05f);
            Assert.AreEqual(.5f, combat.PrideCrownPower(r), 1e-4f, "작은 왕관");
            Assert.AreEqual(1 + T(1).values[2] * .5f, combat.SinPullMultiplier(r, null, a), 1e-4f);
            Step(r, 3);
            Assert.AreEqual(0, combat.PrideCrownPower(r));

            // 폭군의 홀: 쓰는 순간 화면의 모든 적 기절 + 별 비
            RunState t = Run(0, "tyrantScepter");
            Enemy f1 = Add(t, 1100, 350), f2 = Add(t, 200, 600);
            combat.PrideCrownNow(t);
            Assert.Greater(f1.stunTime, 0); Assert.Greater(f2.stunTime, 0);
            Step(t, 1.5f);
            Assert.Less(f1.hp, f1.maxHp, "별 비");

            // 쓰러진 왕좌: 벗겨질 때 둘레 기절
            RunState fall = Run(1, "fallenThrone");
            Enemy n = Add(fall, 560, 350);
            combat.PrideCrownNow(fall);
            Step(fall, T(1).values[1] - .2f);
            Assert.AreEqual(0, n.stunTime, 1e-4f);
            Step(fall, .3f);
            Assert.Greater(n.stunTime, 0, "쓰러진 왕좌");

            // 높은 굽 골무: 체력 가득이면 2배
            RunState heel = Run(1, "highHeelThimble");
            Enemy e = Add(heel, 700, 350);
            heel.hp = heel.maxHp;
            combat.PrideCrownNow(heel);
            Assert.AreEqual((1 + T(1).values[2]) * 2, combat.SinPullMultiplier(heel, null, e), 1e-4f);
            heel.hp = heel.maxHp - 1;
            Assert.AreEqual(1 + T(1).values[2], combat.SinPullMultiplier(heel, null, e), 1e-4f);
        }
    }
}
