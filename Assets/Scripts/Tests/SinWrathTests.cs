// 28차-wrath: 분노 '타오르는 바늘' — 단계별 화상 · 폭발 배율 · 연속 수 · 옮김 · 낮은 체력 · 불기둥 · 특성 몇 개 (EditMode, Main 씬 데이터)
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class SinWrathTests
    {
        GameDatabase db;
        Combat combat;
        Scene opened;
        string realSaveKey;
        SetDef wrath;
        Combat.SinSet sin;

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
            wrath = db.Set("wrath");
            sin = Combat.SinFor(Element.Wrath);
        }

        [OneTimeTearDown]
        public void Close()
        {
            PlayerPrefs.DeleteKey(db.gear.saveKey);
            db.gear.saveKey = realSaveKey;
            if (opened.IsValid()) EditorSceneManager.CloseScene(opened, true);
        }

        // 분노 세트 tier 단계(0 = 꺼짐) + 특성 조각
        RunState Run(int tier, params string[] traits)
        {
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .5f);
            var g = new GearStats();
            if (tier > 0) g.sets.Add(new ActiveSet { def = wrath, tier = tier, size = tier * 2, count = tier * 2 });
            foreach (string t in traits)
            {
                PieceDef d = db.gear.pieces.FirstOrDefault(p => p.trait == t);
                Assert.IsNotNull(d, t);
                g.traits.Add(d);
            }
            r.gearStats = g;
            r.element = Element.Wrath;
            r.roundKind = RoundKind.Rest;
            r.roundLength = 9999;
            r.player.x = 500; r.player.y = 350;
            return r;
        }

        Combat.SinCtx Ctx(RunState r) => combat.SinContext(r, Element.Wrath);

        Enemy Add(RunState r, float x, float y, float hp = 1e6f)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = hp, maxHp = hp, radius = def.radius, speed = 0, damage = 0, wait = 99, action = EnemyAction.Move };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            return e;
        }

        void Stick(RunState r, Enemy e, int times = 1)
        {
            for (int i = 0; i < times; i++) sin.OnStick(Ctx(r), new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck }, e);
        }

        void Blow(RunState r, Enemy e, bool bound = false) => sin.OnPullHit(Ctx(r), new Combat.PullHit { enemy = e, count = 1, direct = 1, bound = bound });

        void Tick(RunState r, float seconds, float dt = .05f)
        {
            for (float t = 0; t < seconds - 1e-4f; t += dt) sin.Update(Ctx(r), dt);
        }

        static int Count(RunState r, string tag) => r.effects.Count(f => f.kind == FxKind.Sin && f.element == Element.Wrath && f.tag == tag);
        static int Stacks(Enemy e) => (e.sinState[(int)Element.Wrath] as WrathMark)?.stacks ?? 0;

        [Test]
        public void StickBurnsPerTier()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy a = Add(r, 700, 350);
                Stick(r, a);
                float per = wrath.tiers[tier - 1].values[0];
                Assert.AreEqual(1, Stacks(a), $"{tier}단계 1겹");
                Assert.AreEqual(per, a.burnDps, 1e-4f, $"{tier}단계 겹당 초당");
                Assert.AreEqual(Combat.WrathBurnTime, a.burnTime, 1e-4f);
                Stick(r, a, 2);
                Assert.AreEqual(3, Stacks(a));
                Assert.AreEqual(per * 3, a.burnDps, 1e-4f, "겹이 쌓임");
            }
        }

        // 남은 화상 × 배율이 hits 번 (0.15초 간격) 터진다. 29차: 두 번째 × values[10], 세 번째부터 × values[11]
        [Test]
        public void ExplosionScalesAndRepeatsPerTier()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                SetTier t = wrath.tiers[tier - 1];
                RunState r = Run(tier);
                Enemy a = Add(r, 700, 350);
                Stick(r, a, 3);
                float amount = 3 * t.values[0] * Combat.WrathBurnTime * t.values[1];
                float total = 0;
                for (int k = 0; k < t.hits; k++) total += Combat.Round(amount * (k == 0 ? 1 : k == 1 ? t.values[10] : t.values[11]));
                Blow(r, a);
                Assert.AreEqual(0, Stacks(a), "터지면 화상이 비워짐");
                Assert.AreEqual(0f, a.burnTime);
                Tick(r, .1f);
                Assert.AreEqual(1, Count(r, "burst"), $"{tier}단계: 첫 폭발은 바로");
                Tick(r, .6f);
                Assert.AreEqual(t.hits, Count(r, "burst"), $"{tier}단계 연속 폭발 수");
                Assert.AreEqual(t.hits, (int)t.values[3], "hits = values[3]");
                Assert.AreEqual(a.maxHp - total, a.hp, 1e-3f, $"{tier}단계 폭발 = 남은 화상 × {t.values[1]}, {t.hits}번 (뒤로 갈수록 줄어듦)");
            }
        }

        // 반경 안 적도 맞고, 6개부터 화상이 옮는다
        [Test]
        public void SplashAndTransfer()
        {
            for (int tier = 1; tier <= 4; tier++)
            {
                RunState r = Run(tier);
                Enemy a = Add(r, 700, 350), b = Add(r, 740, 350), far = Add(r, 1100, 350);
                Stick(r, a, 2);
                Blow(r, a);
                Tick(r, .8f);
                Assert.Less(b.hp, b.maxHp, $"{tier}단계: 반경 안 적도 맞음");
                Assert.AreEqual(far.maxHp, far.hp, "반경 밖은 안 맞음");
                bool transfer = wrath.tiers[tier - 1].values[4] > 0;
                Assert.AreEqual(transfer, Stacks(b) > 0, $"{tier}단계 화상 옮김 = {transfer}");
            }
        }

        [Test]
        public void LowHealthBlastBigger()
        {
            float Dealt(float hpRatio)
            {
                RunState r = Run(1);
                r.hp = Mathf.Floor(r.maxHp * hpRatio);
                Enemy a = Add(r, 700, 350);
                Stick(r, a, 4);
                Blow(r, a);
                Tick(r, .5f);
                return a.maxHp - a.hp;
            }
            SetTier t = wrath.tiers[0];
            Assert.AreEqual(Combat.Round(4 * t.values[0] * Combat.WrathBurnTime * t.values[1]), Dealt(1), 1e-3f);
            Assert.AreEqual(Combat.Round(4 * t.values[0] * Combat.WrathBurnTime * t.values[1] * t.values[6]), Dealt(.2f), 1e-3f, "체력 30% 아래 × 1.5");
        }

        // 8개 불기둥: 화상 values[7](4)겹 이상을 당기면 5타 + 둘레 화상 적 터짐(한 번씩만). 6개 단계에는 없음
        [Test]
        public void PillarOnlyAtEight()
        {
            RunState r = Run(3);
            Enemy a = Add(r, 700, 350);
            Stick(r, a, 6);
            Blow(r, a);
            Tick(r, .8f);
            Assert.AreEqual(0, Count(r, "pillar"), "6개: 불기둥 없음");

            r = Run(4);
            SetTier t = wrath.tiers[3];
            a = Add(r, 700, 350);
            Enemy side = Add(r, 790, 350);
            Stick(r, side, 2);
            Stick(r, a, (int)t.values[7] - 1);
            Blow(r, a);
            Assert.AreEqual(0, Count(r, "pillar"), "모자란 겹: 불기둥 없음");
            Tick(r, .8f);

            r = Run(4);
            a = Add(r, 700, 350);
            side = Add(r, 790, 350);
            Stick(r, side, 2);
            Stick(r, a, (int)t.values[7]);
            float before = a.hp;
            Blow(r, a);
            Assert.AreEqual(1, Count(r, "pillar"), "겹이 차면 불기둥");
            Assert.AreEqual(0, Stacks(side), "둘레 화상 적도 터짐");
            Tick(r, 1f);
            float pillar = Combat.Round(t.values[7] * t.values[0]) * t.values[9];
            float a1 = t.values[7] * t.values[0] * Combat.WrathBurnTime * t.values[1];
            float blast = Combat.Round(a1) + Combat.Round(a1 * t.values[10]) + Combat.Round(a1 * t.values[11]);
            Assert.LessOrEqual(a.hp, before - pillar - blast + 1e-3f, "불기둥 5타 + 연속 폭발");
            Assert.AreEqual(t.hits + 1, Count(r, "burst"), "당긴 적은 연속 폭발, 둘레 적은 한 번만");
        }

        // 29차: 같은 순간 여러 폭발에 닿으면 가장 큰 것 하나만
        [Test]
        public void OverlappingBurstsHitOnce()
        {
            RunState r = Run(1);
            Enemy a = Add(r, 700, 350), b = Add(r, 730, 350), mid = Add(r, 715, 380);
            Stick(r, a, 4);
            Stick(r, b, 2);
            Blow(r, a);
            Blow(r, b);
            Tick(r, .5f);
            SetTier t = wrath.tiers[0];
            float big = Combat.Round(4 * t.values[0] * Combat.WrathBurnTime * t.values[1]);
            Assert.AreEqual(big, mid.maxHp - mid.hp, 1e-3f, "둘 다 닿는 적은 큰 폭발 하나만");
            Assert.AreEqual(big, b.maxHp - b.hp, 1e-3f, "터진 적도 같은 순간 남의 폭발과 겹치면 큰 것 하나");
        }

        // 실제 당기기: 박힌 바늘 → 우클릭 → 첫 폭발이 같은 프레임에
        [Test]
        public void RealPullExplodes()
        {
            RunState r = Run(2);
            Enemy a = Add(r, 700, 350);
            var s = new Strand { x = a.x, y = a.y, target = a, state = StrandState.Stuck, element = Element.Wrath };
            r.strands.Add(s);
            sin.OnStick(Ctx(r), s, a);
            Assert.AreEqual(1, Stacks(a));
            combat.Update(r, .0001f, new CombatInput { pull = true, aim = new Vector2(500, 0) });
            Assert.AreEqual(1, Count(r, "burst"), "당긴 프레임에 첫 폭발");
            Assert.AreEqual(0, Stacks(a));
            for (int i = 0; i < 6; i++) { r.freeze = 0; r.frameStop = false; combat.Update(r, .05f, new CombatInput()); }
            Assert.AreEqual(wrath.tiers[1].hits, Count(r, "burst"), "연속 폭발 수 (0.15초 뒤 둘째)");
        }

        // ---------------------------------------------------------------- 특성 (세트 없이)

        [Test]
        public void TraitsWorkWithoutSet()
        {
            RunState r = Run(0, "hellfireMachine");
            Enemy a = Add(r, 700, 350);
            Stick(r, a);
            Assert.AreEqual(2, Stacks(a), "지옥불 재봉틀: 세트 없이도 화상 2겹");
            Assert.AreEqual(1, Count(r, "pop"), "작은 폭발");
            Assert.Less(a.hp, a.maxHp);

            r = Run(0, "angryKnot");
            a = Add(r, 700, 350);
            Stick(r, a);
            Assert.AreEqual(0, Stacks(a), "세트 없으면 바늘만으로는 화상 없음");

            // 세트 없이 폭발: 2개 단계 값 × 화난 매듭
            r = Run(0, "hellfireMachine", "angryKnot");
            a = Add(r, 700, 350);
            Enemy b = Add(r, 1100, 350);
            Stick(r, b);
            float hp = b.hp;
            SetTier t = wrath.tiers[0];
            float per = t.values[0];
            Blow(r, b);
            Tick(r, .5f);
            Assert.AreEqual(Combat.Round(2 * per * Combat.WrathBurnTime * t.values[1] * (1 + db.gear.pieces.First(p => p.trait == "angryKnot").traitArgs[0])), hp - b.hp, 1e-3f);
            Assert.AreEqual(1, Count(r, "burst"), "세트 없으면 1번");
        }

        [Test]
        public void MatchNeedleAndThimble()
        {
            RunState r = Run(1, "matchNeedle", "scorchedThimble");
            Enemy a = Add(r, 700, 350);
            Stick(r, a);
            Assert.AreEqual(Combat.WrathBurnTime + 1, a.burnTime, 1e-4f, "성냥 바늘 +1초");
            Assert.AreEqual(wrath.tiers[0].values[0] * 1.15f, a.burnDps, 1e-4f, "그을린 골무 +15%");
        }

        [Test]
        public void CharcoalStitchSpreadsOnKill()
        {
            RunState r = Run(1, "charcoalStitch");
            Enemy a = Add(r, 700, 350, 5), b = Add(r, 740, 350);
            Stick(r, a);
            Blow(r, a);
            Tick(r, .2f);
            Assert.LessOrEqual(a.hp, 0f);
            Assert.Greater(Stacks(b), 0, "숯 실밥: 화상 걸린 적이 죽으면 둘레 화상");
        }

        [Test]
        public void PhoenixOncePerRun()
        {
            RunState r = Run(0, "phoenixFeather");
            Enemy a = Add(r, 560, 350);
            r.hp = 0;
            Assert.IsTrue(sin.OnDeath(Ctx(r)), "부활");
            Assert.AreEqual(Mathf.Round(r.maxHp * .3f), r.hp, 1f, "체력 30%");
            Assert.AreEqual(1, Count(r, "phoenix"));
            Assert.Greater(Stacks(a), 0, "둘레 적이 불탐");
            Stick(r, a);   // 세트 없음 → 겹 그대로
            Blow(r, a);
            Tick(r, .8f);
            Assert.AreEqual(1 + 2, Count(r, "burst"), "부활 뒤 연속 폭발 +2");
            r.hp = 0;
            Assert.IsFalse(sin.OnDeath(Ctx(r)), "등반당 1번");
        }

        [Test]
        public void FlameDashAndRing()
        {
            RunState r = Run(0, "ringOfFire");
            Enemy a = Add(r, 560, 350);
            Tick(r, .1f);
            Assert.Greater(Stacks(a), 0, "불의 고리: 닿는 적 화상");

            r = Run(0, "flameDashShoes");
            a = Add(r, 600, 350);
            sin.OnDash(Ctx(r));
            r.player.dash = .2f;
            for (int i = 0; i < 10; i++) { r.player.x += 12; sin.Update(Ctx(r), .02f); }
            Assert.AreEqual(2, Stacks(a), "화염 대쉬 신: 불길 2겹 (불길 하나에 한 번)");
        }
    }
}
