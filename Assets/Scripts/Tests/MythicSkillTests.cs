// 30차: 아버지의 도안 고유 능력 7종 (EditMode, Main 씬 데이터). 수치는 조각의 traitArgs 를 읽는다.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TOD.Tests
{
    public class MythicSkillTests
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

        PieceDef Piece(string id, bool tainted = false)
        {
            DiaryEntry e = db.diary.entries.First(d => db.gear.pieces[d.patternKind].trait == id);
            return db.gear.pieces[tainted ? e.patternTainted : e.patternKind];
        }

        float Arg(string id, int i) => Piece(id).traitArgs[i];

        // 도안 하나만 단 등반 (세트 없음). 치명타가 안 나게 random = .99
        RunState Run(string id)
        {
            mine.Clear();
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .99f);
            r.roundLength = 9999;
            r.player.x = 500; r.player.y = 350;
            r.damage = 10;
            var g = new GearStats();
            g.traits.Add(Piece(id));
            r.gearStats = g;
            Step(r, 1 / 60f);   // 능력 id 를 잡는다
            return r;
        }

        Enemy Add(RunState r, float x, float y = 350, float hp = 100000)
        {
            EnemyType def = db.Enemy("stalker");
            var e = new Enemy { x = x, y = y, type = def, hp = hp, maxHp = Mathf.Max(hp, 100), radius = def.radius, speed = 0, damage = 0, wait = 99, action = EnemyAction.Move };
            e.height = combat.EnemyHeight(e);
            r.enemies.Add(e);
            mine.Add(e);
            return e;
        }

        void Step(RunState r, float seconds, bool skill = false, Vector2? aim = null)
        {
            for (float t = 0; t < seconds; t += 1 / 60f)
            {
                combat.Update(r, 1 / 60f, new CombatInput { aim = aim ?? new Vector2(900, 350), skill = skill && t == 0 });
                r.enemies.RemoveAll(e => !mine.Contains(e));
                r.freeze = 0;   // 프레임 스톱은 시험에서 건너뛴다
            }
        }

        [Test]
        public void SevenPatternsHaveAbilities()
        {
            var ids = new HashSet<string>();
            foreach (DiaryEntry e in db.diary.entries)
            {
                PieceDef a = db.gear.pieces[e.patternKind], b = db.gear.pieces[e.patternTainted];
                Assert.IsFalse(string.IsNullOrEmpty(a.trait), a.name);
                Assert.AreEqual(a.trait, b.trait, "붉게 물든 도안은 같은 능력");
                Assert.AreEqual(0, a.value, "숫자 능력치 대신 고유 능력");
                Assert.AreEqual(ItemEffect.None, a.effect);
                Assert.IsFalse(string.IsNullOrEmpty(a.traitText));
                ids.Add(a.trait);
            }
            Assert.AreEqual(7, ids.Count);
            Assert.AreEqual(UnityEngine.InputSystem.Key.Q, db.settings.keys.First(k => k.action == KeyAction.Skill).key);
        }

        [Test]
        public void CutHitsEnemiesOnTheLine()
        {
            RunState r = Run(MythicAbility.Cut);
            Enemy on = Add(r, 900), off = Add(r, 900, 800);
            Assert.IsTrue(combat.UseMythic(r, new Vector2(1200, 350)));
            Assert.IsFalse(combat.MythicReady(r), "쓰면 대기");
            Assert.AreEqual(100000, on.hp, "그은 순간에는 아직");
            Step(r, Arg(MythicAbility.Cut, 2) + .1f);
            Assert.AreEqual(100000 - 10 * Arg(MythicAbility.Cut, 1), on.hp, 1f, "선 위 적");
            Assert.AreEqual(100000, off.hp, "선 밖 적");
        }

        [Test]
        public void ThimbleBlocksAndReturnsBullets()
        {
            RunState r = Run(MythicAbility.Thimble);
            Enemy shooter = Add(r, 1000);
            float hp = r.hp;
            Assert.IsTrue(combat.UseMythic(r, new Vector2(900, 350)));
            r.bullets.Add(new Bullet { x = 540, y = 350, vx = -600, hit = 20 });
            Step(r, .2f);
            Assert.AreEqual(hp, r.hp, "막음");
            Assert.AreEqual(0, r.bullets.Count);
            Assert.IsTrue(r.strands.Any(s => s.extra), "탄이 바늘이 되어 되돌아감");
            Step(r, Arg(MythicAbility.Thimble, 1) + .5f);
            r.player.hurt = 0;
            r.bullets.Add(new Bullet { x = 540, y = 350, vx = -600, hit = 20 });
            Step(r, .2f);
            Assert.Less(r.hp, hp, "끝나면 다시 맞음");
            Assert.IsTrue(shooter.hp > 0);
        }

        [Test]
        public void CaseShootsWithoutYarnThenPullsAll()
        {
            RunState r = Run(MythicAbility.Case);
            Enemy e = Add(r, 700);
            r.yarn = 0;
            Assert.IsTrue(combat.UseMythic(r, new Vector2(700, 350)));
            for (int i = 0; i < 40; i++) { combat.Update(r, 1 / 60f, new CombatInput { aim = new Vector2(700, 350), shoot = true }); r.freeze = 0; }
            Assert.Greater(r.strands.Count, 1, "털실 0개로 시작해 여러 번 쏨");
            Assert.IsTrue(r.strands.All(s => s.extra), "털실 없이 나간 바늘 (당겨도 털실을 안 돌려줌)");
            Step(r, Arg(MythicAbility.Case, 1) + .2f);
            Assert.Less(e.hp, 100000, "끝날 때 박힌 실을 당김");
            Assert.IsFalse(r.strands.Any(s => s.state == StrandState.Stuck), "실이 모두 당겨짐");
        }

        [Test]
        public void GlassesSlowsWorldAndCrits()
        {
            RunState r = Run(MythicAbility.Glasses);
            var b = new Bullet { x = 2000, y = 2000, vx = 100 };
            r.bullets.Add(b);
            Step(r, 1);
            float normal = b.x - 2000;
            Assert.IsTrue(combat.UseMythic(r, new Vector2(900, 350)));
            float before = b.x;
            b.age = 0;   // 탄 수명이 다하지 않게
            Step(r, 1);
            Assert.AreEqual(normal * Arg(MythicAbility.Glasses, 2), b.x - before, 3f, "적 탄이 느려짐");
            // 고쳐 쓴 동안 당기기는 치명타 (random .99 라 평소엔 안 남)
            Enemy e = Add(r, 700);
            r.strands.Add(new Strand { x = e.x, y = e.y, target = e, state = StrandState.Stuck });
            combat.Update(r, 1 / 60f, new CombatInput { aim = new Vector2(700, 350), pull = true });
            Assert.IsTrue(r.effects.Any(f => f.kind == FxKind.Number && f.crit), "치명타");
        }

        [Test]
        public void HoopSewsCrossedStrands()
        {
            RunState r = Run(MythicAbility.Hoop);
            Enemy inside = Add(r, 550, 325), outside = Add(r, 900, 600);
            Strand Line(float ax, float ay, float bx, float by) =>
                new Strand { anchor = new Knot { x = ax, y = ay }, x = bx, y = by, state = StrandState.Ground };
            r.strands.Add(Line(400, 300, 700, 300));
            r.strands.Add(Line(450, 250, 600, 420));
            r.strands.Add(Line(650, 250, 500, 420));
            r.yarn = 0;
            Step(r, 1 / 60f);
            Assert.Less(inside.hp, 100000 - 10 * Arg(MythicAbility.Hoop, 1) + 1, "삼각형 안 적");
            Assert.Greater(inside.stunTime, 0, "묶임");
            Assert.AreEqual(100000, outside.hp, "밖 적");
            Assert.AreEqual(0, r.strands.Count, "쓴 실은 풀림");
            Assert.Greater(r.yarn, 0, "털실을 돌려받음");
        }

        [Test]
        public void HoopNeedsACrossing()
        {
            RunState r = Run(MythicAbility.Hoop);
            Enemy e = Add(r, 550, 325);
            // 한 점(주인공 손)에서 나간 실 세 가닥은 서로 엇갈리지 않는다
            foreach (float y in new[] { 200f, 330f, 460f }) r.strands.Add(new Strand { x = 800, y = y, state = StrandState.Ground });
            Step(r, .1f);
            Assert.AreEqual(100000, e.hp);
            Assert.AreEqual(3, r.strands.Count);
        }

        [Test]
        public void SpoolGathersAndBinds()
        {
            RunState r = Run(MythicAbility.Spool);
            Enemy a = Add(r, 700, 300), b = Add(r, 520, 550), far = Add(r, 1500);
            r.bullets.Add(new Bullet { x = 600, y = 350, vx = 0 });
            r.yarn = 0;
            float gapBefore = Vector2.Distance(new Vector2(a.x, a.y), new Vector2(b.x, b.y));
            Assert.IsTrue(combat.UseMythic(r, new Vector2(900, 350)));
            Assert.AreEqual(combat.YarnMax(r), r.yarn, "털실 가득");
            Assert.AreEqual(0, r.bullets.Count, "탄을 지움");
            Assert.Greater(a.stunTime, 0);
            Assert.AreEqual(0, far.stunTime, "반경 밖");
            Step(r, .5f);
            Assert.Less(Vector2.Distance(new Vector2(a.x, a.y), new Vector2(b.x, b.y)), gapBefore * .5f, "한 점으로 모임");
        }

        [Test]
        public void NameBorrowsTouchingSetAtTop()
        {
            DiaryEntry entry = db.diary.entries.First(d => db.gear.pieces[d.patternKind].trait == MythicAbility.Name);
            var p = new Profile { nextId = 1, best = 99 };
            int single = Enumerable.Range(0, db.gear.pieces.Length).First(k => db.gear.pieces[k].set == "wrath" && db.gear.pieces[k].shape.Length == 1);
            Gear.AddItem(db, p, single);
            p.placements.Add(new Placement { id = p.items[0].id, x = 0, y = 0 });
            p.mythicPick = entry.floor;
            Mythic.Ensure(db, p);
            OwnedItem myth = p.items.First(i => Mythic.IsMythic(db, i.kind));
            p.placements.Add(new Placement { id = myth.id, x = 1, y = 0 });
            Assert.IsTrue(Gear.Placed(db, p).Any(x => Mythic.IsMythic(x.def)), "도안이 판에 놓임");

            mine.Clear();
            RunState r = combat.CreateRun(new Profile { nextId = 1 }, () => .99f);
            r.roundLength = 9999;
            r.bag = p;
            combat.RefreshGear(r);
            Assert.AreEqual(1, r.gearStats.sets.First(s => s.def.id == "wrath").tier, "분노 1 + 도안 = 1단계");
            Step(r, 1 / 60f);
            Assert.IsTrue(combat.UseMythic(r, new Vector2(900, 350)));
            Assert.AreEqual(db.Set("wrath").thresholds.Length, r.gearStats.sets.First(s => s.def.id == "wrath").tier, "최대 단계");
            Step(r, Arg(MythicAbility.Name, 1) + .2f);
            Assert.AreEqual(1, r.gearStats.sets.First(s => s.def.id == "wrath").tier, "끝나면 돌아옴");
        }
    }
}
