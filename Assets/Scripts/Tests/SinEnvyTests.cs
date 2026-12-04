// 28차-envy: 시기 '독 번짐' — 단계별 최대 겹 · 당기기 배율 · 독 피해 · 옮김 수 · 지나치는 적 · 8개 질투의 폭발 · 특성 (EditMode, Main 씬 데이터)
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class SinEnvyTests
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

        SetTier T(int tier) => db.Set("envy").tiers[tier - 1];

        // 시기 단계 tier(0 = 세트 없음) + 특성 조각들. 판을 거치지 않고 GearStats 를 직접 만든다
        RunState Run(int tier, float roll, params string[] traits)
        {
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => roll);
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = db.Set("envy"), tier = tier, count = tier * 2, size = tier * 2 });
            foreach (string t in traits)
            {
                PieceDef p = db.gear.pieces.FirstOrDefault(d => d.trait == t);
                Assert.IsNotNull(p, t);
                g.traits.Add(p);
            }
            r.gearStats = g;
            r.roundLength = 9999;
            r.yarn = 10;
            r.player.x = 400; r.player.y = 350;
            return r;
        }

        RunState Run(int tier, params string[] traits) => Run(tier, .5f, traits);

        Enemy Add(RunState r, float x, float y, float hp = 100000, bool elite = false)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = hp, maxHp = hp, radius = def.radius, speed = 0, damage = 0, wait = 99, action = EnemyAction.Move, elite = elite };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            return e;
        }

        void Tick(RunState r, float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 60f) { r.freeze = 0; r.frameStop = false; combat.Update(r, 1 / 60f, new CombatInput()); }
        }

        // 바늘 한 가닥이 박힌 채 당기기
        void Pull(RunState r, Enemy e)
        {
            r.freeze = 0; r.frameStop = false;
            r.strands.Add(new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck, element = Element.Envy });
            combat.Update(r, .0001f, new CombatInput { pull = true, aim = new Vector2(r.player.x, r.player.y) });
        }

        // ---------------------------------------------------------------- 세트 단계

        [Test]
        public void MaxStacksPerTier()
        {
            int[] max = { 6, 8, 10 };
            for (int tier = 1; tier <= 3; tier++)
            {
                RunState r = Run(tier);
                Enemy e = Add(r, 600, 350);
                combat.EnvyAddStacks(r, e, 50);
                Assert.AreEqual(max[tier - 1], e.poisonStacks, $"{tier}단계 최대 겹");
                Assert.AreEqual(max[tier - 1], combat.EnvyMaxStacks(r));
            }
            Assert.AreEqual(12, combat.EnvyMaxStacks(Run(4)), "8개 최대 12겹");
        }

        // 29차: 독 지속은 맞을 때마다 values[7] 초씩 늘고 values[8] 초에서 멈춤. 독 묻은 골무 +초, 해독 거부 최대 +초
        [Test]
        public void DurationAddsPerHitUpToMax()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy e = Add(r, 600, 350);
                float add = T(tier).values[7], max = T(tier).values[8];
                combat.EnvyAddStacks(r, e, 1);
                Assert.AreEqual(add, e.poisonTime, 1e-4f, $"{tier}단계 첫 독 지속");
                combat.EnvyAddStacks(r, e, 1);
                Assert.AreEqual(Mathf.Min(max, add * 2), e.poisonTime, 1e-4f, $"{tier}단계 두 번 맞으면 더해짐");
                for (int i = 0; i < 20; i++) combat.EnvyAddStacks(r, e, 1);
                Assert.AreEqual(max, e.poisonTime, 1e-4f, $"{tier}단계 최대 지속");
            }
            RunState thimble = Run(1, "poisonThimble", "refuseAntidote");
            Enemy t = Add(thimble, 600, 350);
            float plus = db.gear.pieces.First(d => d.trait == "poisonThimble").traitArgs[0];
            float cap = db.gear.pieces.First(d => d.trait == "refuseAntidote").traitArgs[0];
            combat.EnvyAddStacks(thimble, t, 1);
            Assert.AreEqual(T(1).values[7] + plus, t.poisonTime, 1e-4f, "독 묻은 골무: 한 번에 더 늘어남");
            for (int i = 0; i < 20; i++) combat.EnvyAddStacks(thimble, t, 1);
            Assert.AreEqual(T(1).values[8] + cap, t.poisonTime, 1e-4f, "해독 거부: 최대 지속 +초");
        }

        [Test]
        public void StickAndPullAddStacks()
        {
            RunState r = Run(1);
            Enemy e = Add(r, 600, 350);
            combat.Update(r, 1 / 60f, new CombatInput { shoot = true, aim = new Vector2(e.x, e.y) });
            Tick(r, .6f);
            Assert.GreaterOrEqual(e.poisonStacks, 1, "바늘이 박히면 독");
            int before = e.poisonStacks;
            Pull(r, e);
            Assert.Greater(e.poisonStacks, before, "당기기로 독");
        }

        [Test]
        public void PullScalesWithStacks()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy e = Add(r, 600, 350);
                e.poisonStacks = 5;
                Assert.AreEqual(1 + T(tier).values[1] * 5, combat.SinPullMultiplier(r, null, e), 1e-4f, $"{tier}단계 겹마다 당기기");
            }
            RunState none = Run(0, "greenStitch");
            Enemy n = Add(none, 600, 350);
            n.poisonStacks = 5;
            Assert.AreEqual(1, combat.SinPullMultiplier(none, null, n), 1e-4f, "세트 없으면 당기기 배율 없음");
        }

        [Test]
        public void PoisonDamagePerStack()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy e = Add(r, 600, 350);
                combat.EnvyAddStacks(r, e, 4);
                Tick(r, 2f);
                float expected = T(tier).values[0] * 4 * 2;
                Assert.AreEqual(expected, e.maxHp - e.hp, expected * .2f + 2, $"{tier}단계 겹당 초당 독");
            }
        }

        // 독 걸린 적이 죽으면 가까운 N명에게 통째로 (방울이 날아가 닿은 뒤)
        [Test]
        public void SpreadCountPerTier()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy a = Add(r, 600, 350);
                var ring = Enumerable.Range(0, 6).Select(i => Add(r, 600 + Mathf.Cos(i * Mathf.PI / 3 + .5f) * 150, 350 + Mathf.Sin(i * Mathf.PI / 3 + .5f) * 150)).ToList();
                combat.EnvyAddStacks(r, a, 4);
                a.hp = 1;
                Pull(r, a);
                Assert.IsTrue(a.killed, "당겨서 처치");
                Assert.IsTrue(ring.All(o => o.poisonStacks == 0), "방울이 닿기 전");
                Tick(r, .9f);
                Assert.AreEqual(T(tier).values[3], ring.Count(o => o.poisonStacks > 0), $"{tier}단계 옮기는 적 수");
                Assert.AreEqual(5, ring.Max(o => o.poisonStacks), "통째로 (4겹 + 당기기 1겹)");
            }
        }

        // 6개부터 날아가며 지나치는 적에게도 1겹 (받는 적 T 바로 옆, T 보다 조금 먼 B)
        [Test]
        public void DropPassesThroughFromTier3()
        {
            foreach (int tier in new[] { 2, 3 })
            {
                RunState r = Run(tier);
                Enemy a = Add(r, 500, 350);
                int decoys = Mathf.RoundToInt(T(tier).values[3]) - 1;
                Vector2[] dirs = { new(0, -1), new(0, 1), new(-1, 0) };
                for (int i = 0; i < decoys; i++) Add(r, 500 + dirs[i].x * 150, 350 + dirs[i].y * 150);
                Enemy t = Add(r, 700, 350);
                Enemy b = Add(r, 700, 375);   // 길 끝 옆, a 에서 T 보다 조금 멂
                Assert.Greater(Combat.Distance(b, a), 200);
                combat.EnvyAddStacks(r, a, 3);
                a.hp = 1;
                Pull(r, a);
                Tick(r, .9f);
                Assert.Greater(t.poisonStacks, 0, $"{tier}단계 받는 적");
                Assert.AreEqual(tier >= 3 ? 1 : 0, b.poisonStacks, $"{tier}단계 지나치는 적");
            }
        }

        [Test]
        public void EnvyBurstAtFullStacks()
        {
            RunState r = Run(4);
            Enemy a = Add(r, 600, 350);
            Enemy near = Add(r, 680, 350);
            Enemy far = Add(r, 1000, 350);
            combat.EnvyAddStacks(r, a, 12);
            Assert.AreEqual(0, a.poisonStacks, "꽉 찬 적은 겹 초기화");
            Assert.AreEqual(1, combat.EnvyOf(r).blastsFired, "첫 타는 바로");
            Tick(r, .5f);
            Assert.AreEqual(3, combat.EnvyOf(r).blastsFired, "독 폭발 3타");
            float hit = Combat.Round(T(4).values[0] * 12 * .5f);
            Assert.AreEqual(a.maxHp - hit * 3, a.hp, 1e-3f, "폭발 3타 피해");
            Assert.AreEqual(4, near.poisonStacks, "둘레 4겹");
            Assert.AreEqual(0, far.poisonStacks, "멀면 안 맞음");

            RunState six = Run(3);
            Enemy s = Add(six, 600, 350);
            combat.EnvyAddStacks(six, s, 10);
            Assert.AreEqual(10, s.poisonStacks, "6개엔 폭발 없음");
            Assert.AreEqual(0, combat.EnvyOf(six).blastsFired);
        }

        // 폭발이 남긴 겹은 바로 터뜨리지 않음: 체력 많은 적 둘이 꽉 찬 채 붙어 있어도 서로 끝없이 터뜨리지 않는다
        [Test]
        public void BurstDoesNotChainForever()
        {
            RunState r = Run(4);
            Enemy a = Add(r, 600, 350);
            Enemy b = Add(r, 660, 350);
            combat.EnvyAddStacks(r, b, 11);
            combat.EnvyAddStacks(r, a, 12);
            Tick(r, 2f);
            Assert.AreEqual(3, combat.EnvyOf(r).blastsFired, "한 번만 3타");
            Assert.AreEqual(12, b.poisonStacks, "꽉 찬 채 기다림");
            combat.EnvyAddStacks(r, b, 1);
            Assert.AreEqual(4, combat.EnvyOf(r).blastsFired, "다음에 쌓일 때 터짐");
        }

        // ---------------------------------------------------------------- 특성

        [Test]
        public void TraitsWorkWithoutSet()
        {
            // 곁눈질 단추: 세트 없이도 바늘이 박힐 때 확률로 독 (1단계 독: 최대 6겹, 겹당 1)
            RunState r = Run(0, .01f, "glanceButton");
            Enemy e = Add(r, 600, 350);
            combat.Update(r, 1 / 60f, new CombatInput { shoot = true, aim = new Vector2(e.x, e.y) });
            Tick(r, .6f);
            Assert.GreaterOrEqual(e.poisonStacks, 1, "곁눈질 단추");
            Assert.AreEqual(6, combat.EnvyMaxStacks(r));
            Assert.AreEqual(1, combat.EnvyStackDps(r, e), 1e-4f);

            RunState plain = Run(0, .01f, "greenStitch");
            Enemy p = Add(plain, 600, 350);
            combat.Update(plain, 1 / 60f, new CombatInput { shoot = true, aim = new Vector2(p.x, p.y) });
            Tick(plain, .6f);
            Assert.AreEqual(0, p.poisonStacks, "독을 주는 특성이 없으면 독 없음");
        }

        [Test]
        public void StackTraits()
        {
            RunState r = Run(1, "envyEye", "jealousPin", "mirrorNeedle", "greenStitch", "hastyPin");
            Assert.AreEqual(8, combat.EnvyMaxStacks(r), "질투의 바늘귀 +2");
            Enemy elite = Add(r, 600, 350, elite: true);
            combat.EnvyAddStacks(r, elite, 1);
            Assert.AreEqual(2, elite.poisonStacks, "시샘 핀: 정예 +1겹");
            Enemy plain = Add(r, 700, 350);
            Assert.AreEqual(1.15f, combat.EnvyStackDps(r, plain), 1e-4f, "초록 실밥 +15%");
            Assert.AreEqual(2.3f, combat.EnvyStackDps(r, elite), 1e-4f, "거울 바늘: 정예 2배");
            int need = combat.BindNeed(r, plain);
            combat.EnvyAddStacks(r, plain, 6);
            Assert.AreEqual(Mathf.Max(2, need - 1), combat.BindNeed(r, plain), "조급한 시침핀: 6겹 이상 결박 -1");
        }

        [Test]
        public void KillTraits()
        {
            RunState r = Run(1, "poisonPuddle", "othersThimble", "envyQueen");
            r.hp = r.maxHp - 5;
            Enemy a = Add(r, 600, 350, hp: 1);
            combat.EnvyAddStacks(r, a, 2);
            r.devGod = true;   // 쓰러진 적이 풀로 돌아가 새 적으로 나와도 주인공 체력은 그대로
            Tick(r, 1.6f);
            Combat.EnvyState s = combat.EnvyOf(r);
            Assert.AreEqual(1, s.poisonKills, "독으로 처치");
            Assert.AreEqual(1, s.queenSpeed + s.queenDamage, "질투의 여왕: 힘 하나 훔침");
            Assert.AreEqual(r.maxHp - 4, r.hp, 1e-3f, "남의 골무 체력 +1");
            Assert.AreEqual(1, s.puddles.Count, "독 웅덩이");
            Enemy b = Add(r, 610, 350);
            Tick(r, .6f);
            Assert.Greater(b.poisonStacks, 0, "웅덩이에 선 적 독");
        }

        [Test]
        public void ViperThreadHitsBetween()
        {
            RunState r = Run(1, "viperThread");
            Enemy a = Add(r, 500, 350);
            Enemy decoy = Add(r, 500, 200);
            Enemy t = Add(r, 700, 350);
            Enemy b = Add(r, 700, 375);
            combat.EnvyAddStacks(r, a, 3);
            a.hp = 1;
            Pull(r, a);
            Tick(r, .9f);
            Assert.Greater(decoy.poisonStacks, 0);
            Assert.Greater(t.poisonStacks, 0);
            Assert.AreEqual(1, b.poisonStacks, "독사 실: 줄기 사이 적 1겹");
            Assert.Less(b.hp, b.maxHp, "줄기 피해");
        }
    }
}
