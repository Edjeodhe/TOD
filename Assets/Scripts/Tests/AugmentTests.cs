// 28차 증강 4개 (충전 속도·바늘 갈래·실 굵기·입장 욕망 감소): 고르면 실제 능력치가 바뀐다 (EditMode).
// 값은 Main 씬의 GameDatabase 를 그대로 쓴다.
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class AugmentTests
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
            Assert.IsNotNull(db, "Main 씬의 GameDatabase 를 찾지 못했습니다");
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

        RunState NewRun() => combat.CreateRun(new Profile { nextId = 1 }, () => .5f);

        AugmentDef Def(string id)
        {
            AugmentDef def = db.Augment(id);
            Assert.IsNotNull(def, $"증강 {id} 가 데이터에 없습니다");
            Assert.IsFalse(def.rule);
            Assert.IsNotNull(def.icon, $"{id} 아이콘");
            Assert.IsTrue(def.text.StartsWith("- "), $"{id} 설명은 개조식");
            return def;
        }

        void Take(RunState r, string id)
        {
            r.augmentQueue++;
            combat.ApplyAugment(r, id);
        }

        [Test]
        public void RechargeAugmentRaisesYarnRecharge()
        {
            Def("recharge");
            RunState r = NewRun();
            float before = r.recharge;
            Assert.IsNotEmpty(combat.AugmentPreview(r, db.Augment("recharge")));
            Take(r, "recharge");
            Assert.Greater(r.recharge, before, "털실 충전 속도가 오른다");
        }

        // 바늘 갈래: 조각 '여러 갈래 바늘'과 같은 ExtraNeedles 경로. 털실 1개로 바늘이 더 나가고, 상한에 닿으면 후보에서 빠진다.
        [Test]
        public void MultishotAugmentAddsNeedlesUpToCap()
        {
            Def("multishot");
            RunState r = NewRun();
            Assert.AreEqual(0, combat.ExtraNeedles(r));
            Assert.IsNotEmpty(combat.AugmentPreview(r, db.Augment("multishot")));
            Take(r, "multishot");
            Assert.AreEqual(1, combat.ExtraNeedles(r), "바늘 갈래 +1");

            r.roundLength = 999;
            r.player.x = 500; r.player.y = 350;
            float yarn = r.yarn;
            combat.Update(r, 1 / 60f, new CombatInput { shoot = true, aim = new Vector2(800, 350) });
            Assert.AreEqual(2, r.strands.Count, "바늘 2개가 나간다");
            Assert.AreEqual(yarn - 1, r.yarn, "털실은 1개만");

            for (int i = 0; i < db.hero.multishotMax + 2; i++) Take(r, "multishot");
            Assert.AreEqual(db.hero.multishotMax, combat.ExtraNeedles(r), "상한");
            Assert.IsTrue(combat.AugmentMaxed(r, db.Augment("multishot")));
            for (int i = 0; i < 30; i++)
                Assert.IsFalse(combat.AugmentChoices(r).Any(a => a.id == "multishot"), "상한이면 후보에서 빠진다");
        }

        // 실 굵기: 조각 '굵은 실'과 같은 ThreadScale·ThreadHitPad 경로.
        [Test]
        public void ThreadWidthAugmentWidensThread()
        {
            Def("threadWidth");
            RunState r = NewRun();
            float scale = combat.ThreadScale(r), pad = combat.ThreadHitPad(r);
            Assert.IsNotEmpty(combat.AugmentPreview(r, db.Augment("threadWidth")));
            Take(r, "threadWidth");
            Assert.Greater(combat.ThreadScale(r), scale, "실 굵기 배율이 오른다");
            Assert.Greater(combat.ThreadHitPad(r), pad, "당김 판정 반경도 넓어진다");
            for (int i = 0; i < 20; i++) Take(r, "threadWidth");
            Assert.AreEqual(db.hero.threadWidthMax, combat.ThreadScale(r), 1e-4, "상한");
            Assert.IsTrue(combat.AugmentMaxed(r, db.Augment("threadWidth")));
        }

        // 입장 욕망 감소: 다음 층에 들어설 때 오르는 욕망(perFloor × 층)이 줄어든다.
        [Test]
        public void EntryDesireAugmentLowersFloorDesire()
        {
            Def("entryDesire");
            RunState plain = NewRun(), taken = NewRun();
            Assert.IsNotEmpty(combat.AugmentPreview(taken, db.Augment("entryDesire")));
            for (int i = 0; i < 3; i++) Take(taken, "entryDesire");
            Assert.Less(taken.entryDesireScale, 1);
            foreach (RunState r in new[] { plain, taken })
            {
                r.floor = 5;
                r.desire = 0;
                r.roundKind = RoundKind.Boss;
                combat.Ascend(r);
                Assert.AreEqual(6, r.floor);
            }
            Assert.Greater(plain.desire, 0, "층에 들어서면 욕망이 오른다");
            Assert.Less(taken.desire, plain.desire, "증강을 고르면 덜 오른다");
        }
    }
}
