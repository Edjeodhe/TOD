// 28차-frame: 세트 단계 2/4/6/8 · 단계 표 · 죄종 조각 140개 자리 · 특성 문구 · 죄종 진입점 목록 (EditMode, Main 씬 데이터)
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class SinFrameTests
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

        static readonly string[] Sins = { "wrath", "sloth", "envy", "greed", "gluttony", "lust", "pride" };

        [Test]
        public void SetsHaveFourEvenTiers()
        {
            foreach (string id in Sins)
            {
                SetDef set = db.Set(id);
                CollectionAssert.AreEqual(new[] { 2, 4, 6, 8 }, set.thresholds, id);
                Assert.AreEqual(4, set.tiers?.Length, $"{id} 단계 표 4줄");
                Assert.IsTrue(set.tiers[3].power && !set.tiers.Take(3).Any(t => t.power), $"{id}: 8개에서만 새 능력");
                Assert.IsFalse(string.IsNullOrEmpty(set.powerName), id);
                Assert.IsTrue(set.tiers.All(t => !string.IsNullOrEmpty(t.text) && t.values != null && t.values.Length > 0), id);
                Assert.IsNotNull(Combat.SinFor(set.element), $"{id} 진입점");
            }
        }

        [Test]
        public void TwentyPiecesPerSinWithoutBaseStats()
        {
            int[] ranks = { 0, 8, 6, 4, 2 };
            foreach (string id in Sins)
            {
                int[] kinds = Enumerable.Range(0, db.gear.pieces.Length).Where(k => db.gear.pieces[k].set == id).ToArray();
                Assert.AreEqual(20, kinds.Length, id);
                for (int cost = 1; cost <= 4; cost++) Assert.AreEqual(ranks[cost], kinds.Count(k => db.gear.pieces[k].cost == cost), $"{id} 등급 {cost}");
                foreach (int k in kinds)
                {
                    PieceDef d = db.gear.pieces[k];
                    Assert.AreEqual(0, d.value, $"{d.name}: 기본 능력치 없음");
                    Assert.AreEqual(ItemEffect.None, d.effect, d.name);
                    Assert.AreEqual(d.cost, d.shape.Length, $"{d.name}: 등급 = 칸 수");
                    Assert.IsNotNull(d.icon, d.name);
                    bool blank = Gear.IsBlank(db, k);
                    Assert.AreEqual(blank, string.IsNullOrEmpty(d.trait), $"{k}: 빈 자리만 특성이 없음");
                    if (!blank) Assert.IsFalse(string.IsNullOrEmpty(d.traitText) || string.IsNullOrEmpty(d.flavor), d.name);
                }
                string[] traits = kinds.Select(k => db.gear.pieces[k].trait).Where(t => !string.IsNullOrEmpty(t)).ToArray();
                Assert.AreEqual(traits.Length, traits.Distinct().Count(), $"{id} 특성 id 겹침");
            }
            Assert.IsFalse(Enumerable.Range(0, db.gear.pieces.Length).Any(k => Gear.IsBlank(db, k)), "빈 자리가 남음 (색욕·교만도 정함)");
            Assert.IsFalse(Gear.Unowned(db, new Profile { nextId = 1, best = 99 }).Any(k => Gear.IsBlank(db, k)), "빈 자리는 무작위로 안 나옴");
            Assert.IsTrue(db.diary.entries.All(e => Mythic.IsMythic(db, e.patternKind) && Mythic.IsMythic(db, e.patternTainted)), "신화 도안 번호는 그대로");
        }

        [Test]
        public void TextTemplates()
        {
            Assert.AreEqual("동전 +1, 피해 +15%, -2, 3타, {x}", SinText.Format("동전 +{0}, 피해 +{1%}, {2+}, {h}타, {x}", new[] { 1, .15f, -2 }, 3));
            PieceDef purse = db.gear.pieces.First(d => d.trait == "copperPurse");
            Assert.AreEqual("던질 때 동전 +1", SinText.Trait(purse));
        }

        // 28차-frame 기절: stunTime 동안 적이 움직이지 않는다 (어느 죄종이든 씀, 풀에서 꺼내면 비움)
        [Test]
        public void StunHoldsEnemy()
        {
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .5f);
            r.roundLength = 999;
            r.player.x = 500; r.player.y = 350;
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = 800, y = 350, type = def, hp = def.hp, maxHp = def.hp, radius = def.radius, speed = def.speed, damage = 0, action = EnemyAction.Move };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            e.stunTime = .5f;
            for (int i = 0; i < 10; i++) combat.Update(r, 1 / 60f, new CombatInput());
            Assert.AreEqual(800, e.x, 1e-3f, "기절한 동안 제자리");
            Assert.Less(e.stunTime, .5f);
            e.ClearStatus();
            Assert.AreEqual(0, e.stunTime);
        }

        // 같은 세트 조각 2개를 맞대면 1단계 + 그 죄종 특성 2개가 진입점 상태(SinCtx)로 보인다
        [Test]
        public void SinContextSeesTierAndTraits()
        {
            int[] greed = Enumerable.Range(0, db.gear.pieces.Length).Where(k => db.gear.pieces[k].set == "greed" && db.gear.pieces[k].cost == 1).Take(2).ToArray();
            var p = new Profile { nextId = 1 };
            for (int i = 0; i < greed.Length; i++)
            {
                p.items.Add(new OwnedItem { id = i + 1, kind = greed[i] });
                p.placements.Add(new Placement { id = i + 1, x = i, y = 0 });
            }
            RunState r = combat.CreateRun(p, () => .5f);
            Combat.SinCtx c = combat.SinContext(r, Element.Greed);
            Assert.IsNotNull(c);
            Assert.AreEqual(1, c.tier);
            Assert.IsTrue(c.main);
            Assert.AreEqual(db.Set("greed").tiers[0], c.Tier);
            Assert.AreEqual(2, c.traits.Count);
            Assert.IsTrue(c.Has(db.gear.pieces[greed[0]].trait));
            Assert.AreEqual(db.gear.pieces[greed[0]].traitArgs[0], c.Arg(db.gear.pieces[greed[0]].trait), 1e-4f);
            Assert.IsNull(combat.SinContext(r, Element.Wrath), "분노는 세트도 특성도 없음");
            // 제 상태 칸: 같은 죄종이면 같은 것, 적을 풀에서 꺼내면 비움
            var e = new Enemy();
            object a = c.EnemyState<System.Collections.Generic.List<int>>(e);
            Assert.AreSame(a, c.EnemyState<System.Collections.Generic.List<int>>(e));
            e.ClearStatus();
            Assert.IsNull(c.EnemyStateOrNull<System.Collections.Generic.List<int>>(e));
        }
    }
}
