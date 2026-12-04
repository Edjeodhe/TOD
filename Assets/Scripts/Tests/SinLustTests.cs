// 28차-lust: 색욕 '매혹 반역' — 단계별 매혹 확률·시간 · 매혹된 적이 다른 적을 단계 타수만큼 침 · 풀리면 다시 적 · 6개 하트 터짐 ·
// 8개 사랑의 행렬(고리 · 하트 폭죽 5번) · 특성 (EditMode, Main 씬 데이터)
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class SinLustTests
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
            Combat.LustForceChance = -1;
        }

        [OneTimeTearDown]
        public void Close()
        {
            PlayerPrefs.DeleteKey(db.gear.saveKey);
            db.gear.saveKey = realSaveKey;
            if (opened.IsValid()) EditorSceneManager.CloseScene(opened, true);
        }

        SetTier T(int tier) => db.Set("lust").tiers[tier - 1];

        RunState Run(int tier, float roll, params string[] traits)
        {
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => roll);
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = db.Set("lust"), tier = tier, count = tier * 2, size = tier * 2 });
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

        Enemy Add(RunState r, float x, float y, float hp = 100000, bool elite = false, float damage = 0)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = hp, maxHp = hp, radius = def.radius, speed = 0, damage = damage, wait = 99, action = EnemyAction.Move, elite = elite };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            return e;
        }

        void Tick(RunState r, float seconds)
        {
            for (float t = 0; t < seconds; t += 1 / 60f) { r.freeze = 0; r.frameStop = false; combat.Update(r, 1 / 60f, new CombatInput()); }
        }

        void Pull(RunState r, Enemy e)
        {
            r.freeze = 0; r.frameStop = false;
            r.strands.Add(new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck, element = Element.Lust });
            combat.Update(r, .0001f, new CombatInput { pull = true, aim = new Vector2(r.player.x, r.player.y) });
        }

        // ---------------------------------------------------------------- 세트 단계

        [Test]
        public void ChanceAndTimePerTier()
        {
            float[] chance = { .3f, .35f, .4f, .45f }, time = { 3.5f, 4, 4.5f, 5.5f };   // 29차 밸런스 (12-04)
            int[] hits = { 1, 2, 2, 3 };
            for (int tier = 1; tier <= 4; tier++)
            {
                Assert.AreEqual(chance[tier - 1], T(tier).values[0], 1e-4f, $"{tier}단계 확률 데이터");
                Assert.AreEqual(hits[tier - 1], T(tier).hits, $"{tier}단계 타수 데이터");
                RunState r = Run(tier, .5f);
                Enemy e = Add(r, 600, 350);
                Assert.AreEqual(chance[tier - 1], combat.LustChance(r, e), 1e-4f, $"{tier}단계 확률");
                Assert.AreEqual(0f, combat.LustChance(r, Add(r, 650, 350, elite: true)), "정예는 매혹 안 됨 (특성 없으면)");
                combat.LustCharm(r, e);
                Assert.AreEqual(time[tier - 1], combat.LustCharmLeft(r, e), 1e-3f, $"{tier}단계 시간");
            }
        }

        [Test]
        public void PullCharmsByChance()
        {
            RunState r = Run(1, .1f);   // 0.1 < 20%
            Enemy e = Add(r, 600, 350);
            Pull(r, e);
            Assert.IsTrue(combat.LustCharmed(r, e), "확률 안이면 매혹");
            RunState miss = Run(1, .5f);
            Enemy m = Add(miss, 600, 350);
            Pull(miss, m);
            Assert.IsFalse(combat.LustCharmed(miss, m), "확률 밖이면 안 됨");
            RunState boss = Run(4, .0f);
            Enemy b = Add(boss, 600, 350);
            b.type = db.Enemy("boss");
            Assert.AreEqual(0f, combat.LustChance(boss, b), "보스는 매혹 안 됨");
        }

        // 29차 보스 매혹: 당기기마다 하트 겹, values[6] 겹이면 반드시 넋 놓음 (values[7] 초 멈춤, 받는 피해 +values[8]). 넋 놓은 동안 · 2페이즈 전환 중엔 안 쌓임
        Enemy AddBoss(RunState r, float x, float y)
        {
            Enemy b = Add(r, x, y);
            b.type = db.Enemy("boss");
            b.brain = new BossBrain { def = db.bosses.Def(Element.Lust), cooldown = 99 };
            return b;
        }

        Combat.LustFoe Foe(RunState r, Enemy e) => combat.SinContext(r, Element.Lust).EnemyStateOrNull<Combat.LustFoe>(e);

        [Test]
        public void BossHeartsDazeBoss()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                float[] v = T(tier).values;
                Assert.GreaterOrEqual(v.Length, 9, $"{tier}단계 보스 수치");
                int need = Mathf.RoundToInt(v[6]);
                Assert.Greater(need, 1);
                RunState r = Run(tier, .0f);
                Enemy b = AddBoss(r, 600, 350);
                for (int i = 1; i < need; i++)
                {
                    Pull(r, b);
                    Assert.AreEqual(i, Foe(r, b).hearts, $"{tier}단계 {i}겹");
                    Assert.AreEqual(0f, b.dazeTime, "겹이 덜 찼으면 그대로");
                }
                Assert.IsFalse(combat.LustCharmed(r, b), "보스는 보통 매혹은 안 됨");
                Pull(r, b);
                Assert.AreEqual(0, Foe(r, b).hearts, "다 차면 겹이 비워짐");
                Assert.AreEqual(v[7], b.dazeTime, .01f, $"{tier}단계 넋 놓음 시간");
                Assert.AreEqual(v[8], b.dazeTaken, 1e-4f, $"{tier}단계 받는 피해");
                Assert.AreEqual(1, combat.LustOf(r).bossCharms);
                Pull(r, b);
                Assert.AreEqual(0, Foe(r, b).hearts, "넋 놓은 동안은 안 쌓임");
            }
        }

        [Test]
        public void DazedBossStopsAndTakesMore()
        {
            RunState r = Run(4, .0f);
            r.player.x = 200;
            Enemy b = AddBoss(r, 600, 350);
            b.speed = 200;
            b.brain.baseSpeed = 200;
            r.telegraphs.Add(new BossTelegraph { shape = TeleShape.Circle, x = 0, y = 0, radius = 10, time = 5, max = 5, owner = b });
            int need = Mathf.RoundToInt(T(4).values[6]);
            for (int i = 0; i < need; i++) Pull(r, b);
            Assert.Greater(b.dazeTime, 0);
            Assert.IsFalse(r.telegraphs.Any(t => t.owner == b), "하던 예고를 거둠");
            b.yank = b.push = null;   // 당기기로 끌려오는 몸짓은 빼고
            float x = b.x;
            Tick(r, .5f);
            Assert.AreEqual(x, b.x, .01f, "넋 놓은 동안 멈춤");

            // 같은 당기기 피해: 넋 놓은 보스가 (1 + values[8]) 배
            RunState plain = Run(4, .0f);
            Enemy c = AddBoss(plain, 600, 350);
            float hp0 = c.hp; Pull(plain, c); float normal = hp0 - c.hp;
            float hp1 = b.hp; Pull(r, b); float dazed = hp1 - b.hp;
            Assert.Greater(normal, 0);
            Assert.AreEqual(normal * (1 + T(4).values[8]), dazed, normal * .05f + 1, "받는 피해 증가");

            Tick(r, T(4).values[7] + .2f);
            Assert.AreEqual(0f, b.dazeTime);
            Assert.AreEqual(0f, b.dazeTaken, "풀리면 받는 피해도 원래대로");
        }

        [Test]
        public void ShieldedBossGetsNoHearts()
        {
            RunState r = Run(4, .0f);
            Enemy b = AddBoss(r, 600, 350);
            b.brain.transition = 0;   // 2페이즈 전환 중
            Pull(r, b);
            Combat.LustFoe f = Foe(r, b);
            Assert.IsTrue(f == null || f.hearts == 0, "전환 중엔 겹이 안 쌓임");
            Assert.IsFalse(combat.Daze(r, b, 3, .5f), "전환 중엔 넋 놓음도 안 걸림");
        }

        // 매혹된 적은 주인공 대신 다른 적에게 달려가 실 피해 × values[5] 로 단계 타수만큼 친다 (29차)
        [Test]
        public void CharmedAttacksOtherEnemyHitsPerTier()
        {
            int[] hits = { 1, 2, 2, 3 };
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier, .5f);
                Enemy a = Add(r, 600, 350, damage: 10);
                Enemy t = Add(r, 640, 350);
                float hp = r.hp;
                combat.LustCharm(r, a, 10);
                Tick(r, .6f);   // 겨눔 .2 + 연속 타 (.13 간격) — 다음 연속 타 전
                float each = Combat.Round(r.damage * db.Set("lust").tiers[tier - 1].values[5]);
                Assert.AreEqual(hits[tier - 1] * each, t.maxHp - t.hp, 1e-3f, $"{tier}단계: {hits[tier - 1]}타 × 실 피해 몫");
                Assert.AreEqual(hp, r.hp, "주인공은 안 침");
                Assert.AreEqual(hits[tier - 1], combat.LustOf(r).strikes);
            }
        }

        [Test]
        public void CharmedRunsToFarEnemyThenReleases()
        {
            RunState r = Run(1, .5f);
            Enemy a = Add(r, 500, 350, damage: 10);
            Enemy t = Add(r, 750, 350);
            combat.LustCharm(r, a);   // 1단계 시간 (values[1])
            float d0 = t.x - a.x;
            Tick(r, 1f);
            Assert.Less(t.x - a.x, d0 - 60, "다른 적에게 달려감");
            Tick(r, T(1).values[1] - 1 + .2f);
            Assert.IsFalse(combat.LustCharmed(r, a), "시간이 지나면 풀림");
            Assert.Less(t.hp, t.maxHp, "닿은 뒤 침");
            Assert.AreEqual(0f, a.charmTime, 1e-4f);
        }

        // 6개부터 풀릴 때 하트 4개가 둘레 적을 매혹 (하트 매혹은 풀릴 때 다시 안 터짐)
        [Test]
        public void HeartBurstOnReleaseFromSix()
        {
            foreach (int tier in new[] { 2, 3 })
            {
                RunState r = Run(tier, .5f);
                Enemy a = Add(r, 600, 350);
                Enemy[] near = { Add(r, 700, 350), Add(r, 600, 450), Add(r, 500, 350), Add(r, 600, 250) };
                combat.LustCharm(r, a, .05f);
                Tick(r, .8f);
                int charmed = near.Count(o => combat.LustCharmed(r, o));
                if (tier == 2) Assert.AreEqual(0, charmed, "4개엔 하트 없음");
                else
                {
                    Assert.AreEqual(4, charmed, "6개: 하트 4개가 둘레 4명 매혹");
                    Assert.AreEqual(2f, combat.LustCharmLeft(r, near[0]), .7f, "하트 매혹 = 시간 절반");
                    Assert.IsFalse(combat.LustCharmed(r, a), "풀린 적은 다시 적");
                    int before = combat.LustOf(r).charms;
                    Tick(r, 2.5f);
                    Assert.AreEqual(before, combat.LustOf(r).charms, "하트 매혹이 풀릴 때는 다시 안 터짐");
                }
            }
        }

        // 8개 사랑의 행렬: 매혹된 적 3명 이상이면 고리, 고리를 지나는 적이 여러 번 맞음
        [Test]
        public void LoveParadeRingHitsCrossers()
        {
            foreach (int tier in new[] { 3, 4 })
            {
                RunState r = Run(tier, .5f);
                Enemy[] ring = { Add(r, 500, 300), Add(r, 700, 300), Add(r, 600, 480) };
                foreach (Enemy e in ring) combat.LustCharm(r, e, 30);
                Enemy x = Add(r, 600, 300);   // 첫 줄 한가운데
                Tick(r, .6f);
                Combat.LustState s = combat.LustOf(r);
                if (tier == 3) { Assert.AreEqual(0, s.ringHits, "6개엔 고리 없음"); continue; }
                Assert.AreEqual(3, s.ring.Count, "고리 3명");
                Assert.GreaterOrEqual(s.ringHits, 2, "고리를 지나는 적이 여러 번 맞음");
            }
        }

        [Test]
        public void FireworksWhenCharmedDies()
        {
            foreach (int tier in new[] { 3, 4 })
            {
                RunState r = Run(tier, .5f);
                Enemy a = Add(r, 600, 350, hp: 1, damage: 10);
                Enemy n = Add(r, 630, 390);
                combat.LustCharm(r, a, 30);
                Pull(r, a);
                Assert.LessOrEqual(a.hp, 0f);
                Tick(r, 1f);
                int bursts = combat.LustOf(r).fireworkBursts;
                if (tier == 3) Assert.AreEqual(0, bursts, "6개엔 폭죽 없음");
                else { Assert.AreEqual(5, bursts, "8개: 폭죽 5번"); Assert.GreaterOrEqual(n.maxHp - n.hp, 25f, "둘레 적 5 × 5"); }
            }
            RunState t = Run(0, .5f, "heartFirework");
            Enemy b = Add(t, 600, 350, hp: 1, damage: 10);
            combat.LustCharm(t, b, 30);
            Pull(t, b);
            Tick(t, 1f);
            Assert.AreEqual(3, combat.LustOf(t).fireworkBursts, "특성만: 하트 폭죽 3개");
        }

        // ---------------------------------------------------------------- 특성

        [Test]
        public void TraitsAloneWork()
        {
            RunState r = Run(0, .5f, "pinkRibbon", "perfumeButton");
            Enemy e = Add(r, 600, 350);
            Assert.AreEqual(.05f, combat.LustChance(r, e), 1e-4f, "세트 없음: 분홍 리본 5%");
            combat.LustCharm(r, e);
            Assert.AreEqual(T(1).values[1] + .5f, combat.LustCharmLeft(r, e), 1e-3f, "1단계 시간 + 향수병 단추");

            RunState q = Run(2, .5f, "queensKiss", "redLipButton", "loveArrow");
            Enemy plain = Add(q, 600, 350), elite = Add(q, 650, 350, elite: true);
            Assert.AreEqual(T(2).values[0] * 2, combat.LustChance(q, plain), 1e-4f, "여왕의 키스 2배");
            Assert.AreEqual(T(2).values[0], combat.LustChance(q, elite), 1e-4f, "붉은 입술 단추: 정예 절반");
            Assert.AreEqual(1f, combat.LustChance(q, plain, true), "사랑의 화살: 결박 당기기는 반드시");
        }

        [Test]
        public void DamageTraits()
        {
            RunState r = Run(1, .5f, "kissEmbroidery", "heartPin", "temptingSong");
            Enemy a = Add(r, 600, 350, damage: 10);
            Enemy t = Add(r, 640, 350);
            combat.LustCharm(r, a, 10);
            Assert.AreEqual(1.15f, combat.SinPullMultiplier(r, null, a), 1e-4f, "하트 핀: 매혹된 적 +15%");
            Assert.AreEqual(1f, combat.SinPullMultiplier(r, null, t), 1e-4f, "1명이면 유혹의 노래 없음");
            Tick(r, .4f);
            Assert.AreEqual(Combat.Round(r.damage * db.Set("lust").tiers[0].values[5] * 1.2f), t.maxHp - t.hp, 1e-3f, "입맞춤 자수: 한 타 × 1.2");
            Enemy b = Add(r, 300, 500);
            combat.LustCharm(r, b, 10);
            Assert.AreEqual(1.15f, combat.SinPullMultiplier(r, null, t), 1e-4f, "2명: 유혹의 노래 +15%");
        }

        [Test]
        public void ReleaseTraits()
        {
            RunState r = Run(1, .5f, "rosePetal", "fatalCharm", "pollenWind");
            Enemy a = Add(r, 600, 350, hp: 1000);
            Enemy n = Add(r, 680, 350);
            n.wait = 99;
            combat.LustCharm(r, a, .05f);
            a.hp = 800;
            Tick(r, .1f);
            Assert.AreEqual(680f, a.hp, 1f, "치명적 매력: 남은 체력 15%");
            Assert.Greater(a.slowTime, 1.5f, "장미 꽃잎: 둔화");
            Assert.AreEqual(1f, combat.LustChance(r, n), "꽃가루 바람: 다음 당기기 매혹 확정");
        }

        [Test]
        public void LoveSlaveStaysAllRound()
        {
            RunState r = Run(1, .5f, "loveSlave");
            Enemy e1 = Add(r, 600, 350, elite: true), e2 = Add(r, 700, 350, elite: true);
            Assert.AreEqual(T(1).values[0] * .5f, combat.LustChance(r, e1), 1e-4f, "사랑의 노예만: 정예 확률 절반");
            combat.LustCharm(r, e1, 1);
            combat.LustCharm(r, e2, 1);
            Tick(r, 3);
            Assert.IsTrue(combat.LustCharmed(r, e1), "처음 매혹한 정예는 라운드 끝까지");
            Assert.IsFalse(combat.LustCharmed(r, e2), "두 번째 정예는 평소대로 풀림");
            Assert.AreEqual(0f, combat.LustChance(r, Add(r, 300, 300, elite: true)), "노예를 얻은 뒤엔 정예 매혹 안 됨");
        }

        [Test]
        public void JealousyAndQueensKiss()
        {
            RunState r = Run(1, .5f, "jealousyBait", "queensKiss");
            Enemy a = Add(r, 600, 350, damage: 10);
            Enemy t = Add(r, 640, 350, damage: 10);
            Enemy far = Add(r, 640, 520);
            combat.LustCharm(r, a, 10);
            Tick(r, 1.2f);
            Assert.Less(a.hp, a.maxHp, "질투 유발: 맞은 적이 매혹된 적을 쫓아가 침");
            Assert.Less(far.hp, far.maxHp, "여왕의 키스: 하트 투사체가 다른 적을 침");
        }

        [Test]
        public void LoversThreadAndRedThread()
        {
            RunState r = Run(1, .5f, "entangledLovers", "redThreadRing");
            Enemy a = Add(r, 600, 250), b = Add(r, 600, 450);
            combat.LustCharm(r, a, 10);
            combat.LustCharm(r, b, 10);
            Tick(r, 1 / 60f);
            a.hp -= 20;
            Tick(r, 1 / 60f);
            Assert.AreEqual(10f, b.maxHp - b.hp, 1e-3f, "얽힌 연인: 받은 피해의 50%");
            Enemy x = Add(r, 500, 300);   // 주인공(400,350) → a(600,250) 줄 위
            Tick(r, .2f);
            Assert.Greater(combat.LustOf(r).threadHits, 0, "붉은 실 반지: 지나는 적이 맞음");
            Assert.Less(x.hp, x.maxHp);
        }
    }
}
