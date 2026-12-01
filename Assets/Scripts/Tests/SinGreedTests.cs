// 28차-greed: 탐욕 '금화 투척' — 단계별 동전 수 · 피해 · 튕김 · 던질 때 상한 · 8개 금화 비 · 특성 (EditMode, Main 씬 데이터)
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class SinGreedTests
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

        // 탐욕 단계 tier(0 = 세트 없음) + 특성 조각들. 판을 거치지 않고 GearStats 를 직접 만든다
        RunState Run(int tier, int gold, params string[] traits)
        {
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .5f);
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = db.Set("greed"), tier = tier, count = tier * 2, size = tier * 2 });
            foreach (string t in traits)
            {
                PieceDef p = db.gear.pieces.FirstOrDefault(d => d.trait == t);
                Assert.IsNotNull(p, t);
                g.traits.Add(p);
            }
            r.gearStats = g;
            r.roundLength = 9999;
            r.gold = gold;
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

        void Throw(RunState r, Enemy at) => combat.Update(r, 1 / 60f, new CombatInput { shoot = true, aim = new Vector2(at.x, at.y) });

        void Run(RunState r, float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 60f) combat.Update(r, 1 / 60f, new CombatInput());
        }

        [Test]
        public void CoinsPerTierFollowGold()
        {
            int[] expected = { 2, 3, 4, 5 };   // 금화 100 × 2/3/4/5%
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier, 100);
                Enemy e = Add(r, 700, 350);
                Throw(r, e);
                Assert.AreEqual(expected[tier - 1], combat.GreedOf(r).launched, $"{tier}단계 동전 수");
                Assert.AreEqual(100, r.gold, "금화는 쓰지 않음");
            }
        }

        [Test]
        public void ThrowCapPerTier()
        {
            int[] cap = { 8, 10, 12, 16 };
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier, 100000);
                Throw(r, Add(r, 700, 350));
                Assert.AreEqual(cap[tier - 1], combat.GreedOf(r).launched, $"{tier}단계 던질 때 상한");
            }
            RunState v = Run(1, 1000, "endlessVault");
            Throw(v, Add(v, 700, 350));
            Assert.AreEqual(20 + 5, combat.GreedOf(v).launched, "끝없는 금고: 상한 없음 + 200개마다 +1");
        }

        [Test]
        public void CoinDamageIsBasePlusGold()
        {
            float[] expected = { 4, 6, 8, 10 };   // 기본 2/3/4/5 + 금화 100 × 2/3/4/5%
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier, 100);
                Enemy e = Add(r, 700, 350);
                Assert.AreEqual(expected[tier - 1], combat.GreedCoinDamage(r, e), 1e-3f, $"{tier}단계 동전 피해");
                Throw(r, e);
                Run(r, 1.5f);
                int coins = combat.GreedOf(r).launched;
                Assert.AreEqual(expected[tier - 1] * coins, e.maxHp - e.hp, 1e-3f, $"{tier}단계 동전 {coins}개가 모두 맞음");
            }
        }

        [Test]
        public void CoinsBounceByTierHits()
        {
            // 동전 1개 (금화 34 × 3% = 1.02), 적 3마리가 줄지어
            for (int tier = 1; tier <= 3; tier++)
            {
                RunState r = Run(tier, tier == 1 ? 50 : tier == 2 ? 34 : 25);   // 각 단계 동전 1개
                Enemy a = Add(r, 640, 350), b = Add(r, 720, 350), c = Add(r, 800, 350);
                Throw(r, a);
                Assert.AreEqual(1, combat.GreedOf(r).launched, $"{tier}단계 동전 1개");
                Run(r, 2);
                int hit = new[] { a, b, c }.Count(e => e.hp < e.maxHp);
                Assert.AreEqual(tier, hit, $"{tier}단계: {tier}타 (튕김)");
                Assert.AreEqual(tier, combat.GreedOf(r).hits);
            }
        }

        [Test]
        public void GoldRainAtThirtyHits()
        {
            RunState r = Run(4, 20);   // 금화 20 × 5% = 동전 1개
            Enemy e = Add(r, 700, 350);
            Combat.GreedState s = combat.GreedOf(r);
            s.rainCounter = 29;
            Throw(r, e);
            Run(r, 3);
            Assert.AreEqual(1, s.rains, "30번째 맞힘에서 금화 비");
            Assert.AreEqual(1 + 12, s.hits, "금화 비 동전 12개가 모두 1타");
            Assert.AreEqual(0, s.rainCounter, "금화 비 동전은 셈에서 뺌");

            RunState low = Run(3, 20);
            Enemy f = Add(low, 700, 350);
            combat.GreedOf(low).rainCounter = 100;
            Throw(low, f);
            Run(low, 2);
            Assert.AreEqual(0, combat.GreedOf(low).rains, "6개에는 금화 비 없음");
        }

        [Test]
        public void GoldGainScalesWithTier()
        {
            float[] gain = { .10f, .20f, .35f, .50f };
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier, 0);
                Combat.SinCtx c = combat.SinContext(r, Element.Greed);
                Assert.AreEqual(1 + gain[tier - 1], c.sin.GoldScale(c), 1e-4f, $"{tier}단계 금화 획득");
            }
        }

        // 세트 없이 특성 조각만: 구리 동전 지갑은 1단계 동전(2 + 금화 × 2%, 1타)을 던질 때 하나
        [Test]
        public void TraitWorksWithoutSet()
        {
            RunState r = Run(0, 0, "copperPurse");
            Enemy e = Add(r, 700, 350);
            Throw(r, e);
            Assert.AreEqual(1, combat.GreedOf(r).launched, "특성만으로 동전 +1");
            Run(r, 1.5f);
            Assert.AreEqual(2, e.maxHp - e.hp, 1e-3f, "1단계 동전 피해");
            Combat.SinCtx c = combat.SinContext(r, Element.Greed);
            Assert.AreEqual(1f, c.sin.GoldScale(c), 1e-4f, "세트가 없으면 금화 획득 그대로");

            RunState none = Run(0, 500, "weightedCoin");
            Throw(none, Add(none, 700, 350));
            Assert.AreEqual(0, combat.GreedOf(none).launched, "동전을 바꾸는 특성만으로는 동전이 안 나옴");
        }

        [Test]
        public void DamageTraits()
        {
            RunState r = Run(1, 100, "weightedCoin", "brassButton", "coinString");
            Enemy e = Add(r, 700, 350);
            Assert.AreEqual(4 * (1 + .15f + .10f), combat.GreedCoinDamage(r, e), 1e-3f, "무게 추 +15%, 동전 꿰미 100/50 × 5%");
            e.elite = true;
            Assert.AreEqual(4 * (1 + .15f + .10f + .20f), combat.GreedCoinDamage(r, e), 1e-3f, "놋쇠 단추: 정예 +20%");

            RunState t = Run(1, 100, "greedThread");
            Enemy f = Add(t, 700, 350);
            t.desire = t.maxDesire * .4f;
            Assert.AreEqual(4, combat.GreedCoinDamage(t, f), 1e-3f);
            t.desire = t.maxDesire * .6f;
            Assert.AreEqual(4 * 1.4f, combat.GreedCoinDamage(t, f), 1e-3f, "탐욕의 실: 욕망 50% 이상 +40%");
        }

        [Test]
        public void PierceAndArrowhead()
        {
            // 날 선 테두리: 1단계(1타)여도 맞힌 뒤 1명 더 꿰뚫음
            RunState r = Run(1, 50, "sharpRim");
            Enemy a = Add(r, 620, 350), b = Add(r, 700, 350), c = Add(r, 1000, 350);
            Throw(r, a);
            Run(r, 2);
            Assert.Less(a.hp, a.maxHp); Assert.Less(b.hp, b.maxHp);
            Assert.AreEqual(c.maxHp, c.hp, "관통은 1명까지");

            // 금 화살촉: 곧게 끝없이 꿰뚫고 피해 -30%
            RunState s = Run(1, 50, "goldArrowhead");
            Enemy x = Add(s, 620, 350), y = Add(s, 720, 350), z = Add(s, 820, 350);
            Throw(s, x);
            Run(s, 2);
            float each = (2 + 50 * .02f) * .7f;
            foreach (Enemy e in new[] { x, y, z }) Assert.AreEqual(Combat.Round(each), e.maxHp - e.hp, 1e-3f, "화살촉 관통");
        }

        [Test]
        public void HaloAndMidasOnCoinKill()
        {
            RunState r = Run(1, 50, "goldenHalo");
            Enemy a = Add(r, 700, 350, 1);
            int gold = (int)a.type.gold;
            Throw(r, a);
            for (int i = 0; i < 120 && !a.killed; i++) combat.Update(r, 1 / 60f, new CombatInput());   // 드롭이 몸에 빨려 들기 전에 센다
            Assert.IsTrue(a.killed);
            Assert.AreEqual(gold * 2, r.drops.Sum(d => d.gold), "황금 후광: 동전으로 쓰러진 적 금화 2배");

            RunState m = Run(1, 50, "midasNeedle");
            Enemy b = Add(m, 700, 350, 1);
            Add(m, 760, 350);
            Throw(m, b);
            Run(m, 2);
            Assert.AreEqual(1 + 8, combat.GreedOf(m).launched, "마이다스: 조각상이 터지며 동전 8개");
        }

        [Test]
        public void SpinningCoinsHitAround()
        {
            RunState r = Run(0, 0, "spinningCoins");
            Enemy e = Add(r, 500 + 78, 350);
            Run(r, 2);
            Assert.Less(e.hp, e.maxHp, "회전하는 금화가 둘레 적을 침");
        }
    }
}
