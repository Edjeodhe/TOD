// 30차: 아버지의 도안(신화) 고유 능력 7종. 도안은 세트가 없고(맞닿은 세트 단계를 하나 켜 줌, Gear.Stats), 조각마다 능력 하나를 가진다.
// 능력 id 는 PieceDef.trait, 수치는 traitArgs (순서는 Data/MythicData.cs 머리말 표). 공통 값은 GameDatabase.mythic.
// 액티브 6종은 Skill 키(기본 Q, CombatInput.skill), 수놓기(fatherHoop)는 상시. 그림은 View/MythicView.cs (FxKind.Mythic, tag).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    public static class MythicAbility
    {
        public const string Cut = "fatherCut", Thimble = "fatherThimble", Case = "fatherCase", Glasses = "fatherGlasses",
            Hoop = "fatherHoop", Spool = "fatherSpool", Name = "fatherName";

        public static bool Passive(string id) => id == Hoop;
    }

    public partial class Combat
    {
        MythicConfig MC => db.mythic ?? (fallbackMythic ??= new MythicConfig());
        MythicConfig fallbackMythic;

        // 판에 놓인 도안 (능력이 있는 것). 없으면 null
        public PieceDef MythicPiece(RunState r)
        {
            if (r?.gearStats == null) return null;
            foreach (PieceDef d in r.gearStats.traits) if (Mythic.IsMythic(d)) return d;
            return null;
        }

        static float MArg(PieceDef d, int i, float fallback = 0) => d?.traitArgs != null && i < d.traitArgs.Length ? d.traitArgs[i] : fallback;

        bool MythicOn(RunState r, string id) => r.mythic.id == id && r.mythic.active > 0;

        // HUD: 액티브 도안이 있고 지금 쓸 수 있는지
        public bool MythicReady(RunState r)
        {
            MythicRun m = r.mythic;
            return m.id != null && !MythicAbility.Passive(m.id) && m.cooldown <= 0 && m.active <= 0 && m.cutDelay <= 0;
        }

        Fx MythicFx(RunState r, string tag, float x, float y, float time, float size = 1)
        {
            Fx fx = Spawn(r, FxKind.Mythic, x, y, new FxSpec { time = time, size = size, alpha = 1, lift = float.NaN });
            fx.tag = tag;
            return fx;
        }

        // ---------------------------------------------------------------- 매 프레임 (Update: 움직인 뒤, 바늘을 쏘기 전)

        void UpdateMythic(RunState r, float dt, CombatInput input)
        {
            MythicRun m = r.mythic;
            PieceDef d = MythicPiece(r);
            string id = d?.trait;
            if (m.id != id)
            {
                // 판을 바꿔 도안이 빠지거나 바뀌면 켜져 있던 능력은 그냥 끝난다
                StopMythic(r, null, false);
                m.id = id;
                m.cooldown = m.cooldownMax = 0;
            }
            if (id == null) return;
            m.cooldown = Mathf.Max(0, m.cooldown - dt);
            m.blockFx = Mathf.Max(0, m.blockFx - dt);
            m.hoopRest = Mathf.Max(0, m.hoopRest - dt);
            if (m.active > 0 && (m.active -= dt) <= 0) StopMythic(r, d, true);
            if (m.cutDelay > 0 && (m.cutDelay -= dt) <= 0) CutAlong(r, d);
            if (id == MythicAbility.Hoop) Embroider(r, d);
            if (id == MythicAbility.Case && m.active > 0 && r.random() < dt * 14)
                MythicFx(r, "spark", r.player.x, r.player.y, .4f);
            if (input.skill) UseMythic(r, input.aim);
        }

        // 켜져 있던 능력이 끝날 때. natural = 시간이 다 돼서 (빈 바늘집은 박힌 실을 한 번에 당긴다)
        void StopMythic(RunState r, PieceDef d, bool natural)
        {
            MythicRun m = r.mythic;
            string id = m.id;
            m.active = 0;
            m.cutDelay = 0;
            m.countered.Clear();
            if (m.borrowed != null) { m.borrowed = null; RefreshGear(r); }
            if (natural && id == MythicAbility.Case && r.strands.Any(s => s.state != StrandState.Flight)) Pull(r);
        }

        // ---------------------------------------------------------------- 쓰기 (Skill 키)

        public bool UseMythic(RunState r, Vector2 aim)
        {
            MythicRun m = r.mythic;
            PieceDef d = MythicPiece(r);
            if (d == null || r.phase != Phase.Combat || !MythicReady(r)) return false;
            Player p = r.player;
            switch (d.trait)
            {
                case MythicAbility.Cut:
                {
                    Vector2 w = WorldAim(r, aim);
                    m.cutFrom = new Point(p.x, p.y);
                    m.cutTo = ToWall(p, w);
                    float length = Distance(m.cutFrom, m.cutTo);
                    if (MC.cutLength > 0 && length > MC.cutLength)
                        m.cutTo = new Point(p.x + (m.cutTo.x - p.x) * MC.cutLength / length, p.y + (m.cutTo.y - p.y) * MC.cutLength / length);
                    m.cutDelay = m.cutDelayMax = Mathf.Max(.05f, MArg(d, 2, .6f));
                    Fx line = MythicFx(r, "cutline", p.x, p.y, m.cutDelayMax);
                    line.toX = m.cutTo.x; line.toY = m.cutTo.y;
                    break;
                }
                case MythicAbility.Thimble:
                case MythicAbility.Case:
                case MythicAbility.Glasses:
                    m.active = m.activeMax = Mathf.Max(.1f, MArg(d, 1, 2));
                    m.countered.Clear();
                    break;
                case MythicAbility.Spool:
                    Rewind(r, d, aim);
                    break;
                case MythicAbility.Name:
                    if (!Borrow(r, d)) return false;
                    break;
                default:
                    return false;
            }
            m.cooldown = m.cooldownMax = Mathf.Max(0, MArg(d, 0));
            m.uses++;
            r.flash = Mathf.Max(r.flash, MC.flashTime);
            r.flashTint = MC.glow;
            r.shake = Mathf.Max(r.shake, MC.shake);
            MythicFx(r, "use", p.x, p.y, .7f).text = d.trait;
            Event(r, "proc");
            return true;
        }

        // 겨눈 쪽 (전투장 좌표 단위 벡터). 화면 각도로 겨누므로 세로는 projectionY 로 편다 (Fire 와 같음)
        Vector2 WorldAim(RunState r, Vector2 aim)
        {
            Player p = r.player;
            float dx = aim.x - p.x, dy = (aim.y - p.y) * A.projectionY;
            if (Hypot(dx, dy) < 1) dx = p.facing;
            float a = Mathf.Atan2(dy, dx);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a) / A.projectionY);
        }

        Point ToWall(Point from, Vector2 w)
        {
            float tx = w.x > 0 ? (A.wallRight - from.x) / w.x : w.x < 0 ? (A.wallLeft - from.x) / w.x : float.PositiveInfinity;
            float ty = w.y > 0 ? (A.wallBottom - from.y) / w.y : w.y < 0 ? (A.wallTop - from.y) / w.y : float.PositiveInfinity;
            float t = Mathf.Max(0, Mathf.Min(tx, ty));
            return new Point(from.x + w.x * t, from.y + w.y * t);
        }

        // ---------------------------------------------------------------- 1층 아버지의 재단 도안: 재단선

        void CutAlong(RunState r, PieceDef d)
        {
            MythicRun m = r.mythic;
            m.cutDelay = 0;
            if (m.cutFrom == null || m.cutTo == null) return;
            float pad = MArg(d, 3, 30);
            float amount = r.damage * MArg(d, 1, 6);
            ActiveSet main = MainSet(r);
            Element element = main?.def.element ?? Element.Plain;
            SinCtx sin = main != null ? ProcSin(r, main) : null;
            // 메인 세트 부가 효과를 최대 단계 세기로 한 번 (부가 세트 발동과 같은 진입점)
            float v = main == null ? 0 : main.def.effectPerTier * Mathf.Max(1, main.def.thresholds.Length) * (main.def.procEffectScale > 0 ? main.def.procEffectScale : 1);
            var a = new Point(m.cutFrom.x, m.cutFrom.y / WorldVertical);
            var b = new Point(m.cutTo.x, m.cutTo.y / WorldVertical);
            float along = Mathf.Atan2((m.cutTo.y - m.cutFrom.y) * A.projectionY, m.cutTo.x - m.cutFrom.x);
            int hits = 0;
            foreach (Enemy e in r.enemies.Where(e => e.hp > 0).ToList())
            {
                if (LineDistance(e.x, e.y / WorldVertical, a, b) > e.radius + pad) continue;
                hits++;
                e.cut = new Cut { angle = along, time = F.cutTime, max = F.cutTime, side = r.random() < .5f ? -1 : 1 };
                Fx slash = Flip(r, FlipSheet.Slash, e.x, e.y, X.slash, along, element);
                slash.lift = EnemyHeight(e) * .5f; slash.size = X.slash.size * (e.IsBoss ? X.bossScale : 1) * 1.4f;
                float dealt = DamageEnemy(r, e, amount, element, true, EnemyHeight(e) * .5f);
                sin?.sin.OnProc(sin, e, v, dealt, true);
            }
            Fx fx = MythicFx(r, "cut", m.cutFrom.x, m.cutFrom.y, .55f);
            fx.toX = m.cutTo.x; fx.toY = m.cutTo.y; fx.angle = along;
            r.snapFlash = F.cutFlash;
            r.shake = Mathf.Max(r.shake, MC.shake * (hits > 0 ? 2 : 1));
            if (hits > 0) { r.freeze = Mathf.Max(r.freeze, F.freezeMax * .6f); BeginFrameStop(r); }
            Event(r, "bosscut");
            m.cutFrom = m.cutTo = null;
        }

        // ---------------------------------------------------------------- 2층 탑 문장 골무: 골무 받기 (DamagePlayer · 적 탄)

        // 켜져 있으면 받는 피해를 막고, 때린 적에게 (켜질 때마다 적 하나에 한 번) 맞받아친다
        bool MythicGuard(RunState r, Enemy source)
        {
            if (!MythicOn(r, MythicAbility.Thimble)) return false;
            MythicRun m = r.mythic;
            Player p = r.player;
            if (m.blockFx <= 0)
            {
                m.blockFx = .25f;
                Fx text = Spawn(r, FxKind.Number, p.x, p.y, X.dodgeText);
                text.text = MC.blocked; text.color = MC.core;
                MythicFx(r, "block", p.x, p.y, .35f);
                Event(r, "dodge");
            }
            if (source != null && source.hp > 0 && m.countered.Add(source))
            {
                ActiveSet main = MainSet(r);
                DamageEnemy(r, source, r.damage * MArg(MythicPiece(r), 2, 2), main?.def.element ?? Element.Plain, true, EnemyHeight(source) * .5f);
                Fx back = MythicFx(r, "counter", p.x, p.y, .3f);
                back.toX = source.x; back.toY = source.y;
            }
            return true;
        }

        // 적 탄이 몸에 닿을 때: 막고 그 탄을 바늘로 바꿔 쏜 쪽(없으면 가까운 적)으로 되돌려 쏜다 (털실 없이 나간 바늘)
        bool MythicReflect(RunState r, Bullet b)
        {
            if (!MythicOn(r, MythicAbility.Thimble)) return false;
            Player p = r.player;
            Enemy to = b.boss != null && b.boss.hp > 0 ? b.boss : r.enemies.Where(e => e.hp > 0).OrderBy(e => Distance(e, p)).FirstOrDefault();
            float wx = to != null ? to.x - p.x : -b.vx, wy = to != null ? to.y - p.y : -b.vy;
            float a = Mathf.Atan2(wy * A.projectionY, wx);
            r.strands.Add(new Strand
            {
                x = p.x, y = p.y, vx = Mathf.Cos(a), vy = Mathf.Sin(a) / A.projectionY, speed = db.needle.launch * db.needle.start,
                range = r.reach, maxRange = r.reach, state = StrandState.Flight, birth = r.time, element = r.element, extra = true,
            });
            MythicGuard(r, null);
            return true;
        }

        // ---------------------------------------------------------------- 3층 낡은 바늘집: 빈 바늘집 (Fire)

        bool MythicFreeShot(RunState r) => MythicOn(r, MythicAbility.Case);
        float MythicFireRate(RunState r) => MythicFreeShot(r) ? Mathf.Max(1, MArg(MythicPiece(r), 2, 2)) : 1;

        // ---------------------------------------------------------------- 4층 금 간 안경: 고쳐 쓰기 + 상시 예고

        // 적 · 적 탄 · 보스 예고가 흐르는 빠르기 (Update 의 worldDt)
        float MythicWorldScale(RunState r) => MythicOn(r, MythicAbility.Glasses) ? Mathf.Clamp(MArg(MythicPiece(r), 2, .3f), .05f, 1) : 1;
        // 고쳐 쓴 동안 당기기는 모두 치명타
        float MythicCrit(RunState r) => MythicOn(r, MythicAbility.Glasses) ? 1 : 0;
        // 상시: 적 공격 준비 동작과 보스 바닥 예고가 이만큼 길어진다
        float MythicForesight(RunState r) => r.mythic.id == MythicAbility.Glasses ? Mathf.Max(0, MArg(MythicPiece(r), 3)) : 0;

        // ---------------------------------------------------------------- 5층 미완성 자수틀: 수놓기 (상시)

        // 놓인 실(날아가는 중이 아닌 것) 세 가닥이 서로 엇갈려 삼각형을 이루면, 그 안의 적을 묶고 터뜨린다.
        // 넓을수록 세다. 쓴 실 세 가닥은 풀리고 털실은 당기기처럼 돌려받는다.
        void Embroider(RunState r, PieceDef d)
        {
            MythicRun m = r.mythic;
            if (m.hoopRest > 0 || r.phase != Phase.Combat) return;
            List<Strand> lines = r.strands.Where(s => s.state != StrandState.Flight).ToList();
            int n = lines.Count;
            if (n < 3) return;
            Player p = r.player;
            var from = new Vector2[n];
            var to = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var (s, e) = Endpoints(p, lines[i]);
                from[i] = new Vector2(s.x, s.y);
                to[i] = new Vector2(e.x, e.y);
            }
            var cross = new Vector2?[n, n];
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (Crossing(from[i], to[i], from[j], to[j], out Vector2 at)) cross[i, j] = at;
            float minArea = MArg(d, 0, 6000);
            float best = 0;
            int bi = -1, bj = -1, bk = -1;
            Vector2 ba = default, bb = default, bc = default;
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    if (cross[i, j] == null) continue;
                    for (int k = j + 1; k < n; k++)
                    {
                        if (cross[i, k] == null || cross[j, k] == null) continue;
                        Vector2 a = cross[i, j].Value, b = cross[i, k].Value, c = cross[j, k].Value;
                        float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) / 2;
                        if (area < minArea || area <= best) continue;
                        if (!r.enemies.Any(e => e.hp > 0 && InTriangle(new Vector2(e.x, e.y), a, b, c))) continue;
                        best = area; bi = i; bj = j; bk = k; ba = a; bb = b; bc = c;
                    }
                }
            if (bi < 0) return;
            float amount = r.damage * (MArg(d, 1, 3) + MArg(d, 2, 1) * best / Mathf.Max(1, MArg(d, 3, 10000)));
            float hold = MArg(d, 4, 2);
            Element element = MainSet(r)?.def.element ?? Element.Plain;
            foreach (Enemy e in r.enemies.Where(e => e.hp > 0 && InTriangle(new Vector2(e.x, e.y), ba, bb, bc)).ToList())
            {
                e.stunTime = Mathf.Max(e.stunTime, e.IsBoss ? hold * .5f : hold);
                DamageEnemy(r, e, amount, element, true, EnemyHeight(e) * .5f);
            }
            var used = new[] { lines[bi], lines[bj], lines[bk] };
            r.strands.RemoveAll(s => used.Contains(s));
            r.yarn = Mathf.Min(YarnMax(r), r.yarn + Mathf.Ceil(used.Count(s => !s.extra) / 2f));
            Vector2 mid = (ba + bb + bc) / 3;
            Fx fx = MythicFx(r, "hoop", mid.x, mid.y, .9f);
            fx.data = new[] { ba, bb, bc };
            fx.text = MC.sewn;
            r.flash = Mathf.Max(r.flash, MC.flashTime); r.flashTint = MC.glow;
            r.shake = Mathf.Max(r.shake, MC.shake * 2);
            r.freeze = Mathf.Max(r.freeze, F.freezeMax * .5f);
            BeginFrameStop(r);
            Event(r, "bind");
            m.hoopRest = Mathf.Max(.1f, MArg(d, 5, .8f));
            m.uses++;
        }

        // 두 선분이 끝점이 아닌 곳에서 엇갈리는지 (같은 끝점을 나눈 실끼리는 안 셈)
        static bool Crossing(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 at)
        {
            at = default;
            Vector2 r1 = b - a, s1 = d - c;
            float den = r1.x * s1.y - r1.y * s1.x;
            if (Mathf.Abs(den) < 1e-4f) return false;
            Vector2 q = c - a;
            float t = (q.x * s1.y - q.y * s1.x) / den;
            float u = (q.x * r1.y - q.y * r1.x) / den;
            const float edge = .02f;
            if (t <= edge || t >= 1 - edge || u <= edge || u >= 1 - edge) return false;
            at = a + r1 * t;
            return true;
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        // ---------------------------------------------------------------- 6층 아버지의 빈 실패: 되감기

        void Rewind(RunState r, PieceDef d, Vector2 aim)
        {
            Player p = r.player;
            float radius = MArg(d, 1, 260), hold = MArg(d, 2, 2), ahead = MArg(d, 3, 90);
            Vector2 w = WorldAim(r, aim);
            var center = new Point(Mathf.Clamp(p.x + w.x * ahead, A.enemyMarginX, A.width - A.enemyMarginX), Mathf.Clamp(p.y + w.y * ahead, A.enemyMarginY, A.height - A.enemyMarginY));
            int k = 0;
            foreach (Enemy e in r.enemies)
            {
                if (e.hp <= 0 || Distance(p, e) > radius) continue;
                e.stunTime = Mathf.Max(e.stunTime, e.IsBoss ? hold * .5f : hold);
                if (e.IsBoss) continue;   // 보스는 끌려오지 않고 잠깐 멈추기만
                float a = k++ * 2.39996f;   // 한 점에 겹치지 않게 해바라기 무늬로
                float ring = 14 + 9 * Mathf.Sqrt(k);
                float tx = center.x + Mathf.Cos(a) * ring, ty = center.y + Mathf.Sin(a) * ring * .6f;
                e.yank = new Timed { x = tx - e.x, y = ty - e.y, time = .35f, max = .35f, smooth = true };
                e.push = null;
                e.action = EnemyAction.Rest;
                e.flash = F.pullEnemyFlash;
            }
            r.bullets.RemoveAll(b => Distance(p, b) <= radius);
            r.yarn = YarnMax(r);
            r.winding = 0;
            Fx fx = MythicFx(r, "spool", center.x, center.y, .8f);
            fx.data = radius;
            fx.toX = p.x; fx.toY = p.y;
        }

        // ---------------------------------------------------------------- 7층 이름 없는 수틀: 이름 새기기

        // 도안이 맞닿은 세트 중 단계가 가장 높은 것을 지속 동안 최대 단계(8개 새 능력 포함)로
        bool Borrow(RunState r, PieceDef d)
        {
            List<SetDef> touching = Gear.MythicTouching(db, r.bag);
            if (touching.Count == 0) { Event(r, "empty", MC.noSet); return false; }
            SetDef pick = touching.OrderByDescending(s => r.gearStats.groups.TryGetValue(s.id, out SetGroup g) ? g.tier : 0)
                .ThenBy(s => Array.IndexOf(db.gear.sets, s)).First();
            MythicRun m = r.mythic;
            m.borrowed = pick;
            m.active = m.activeMax = Mathf.Max(.1f, MArg(d, 1, 8));
            RefreshGear(r);
            if (!string.IsNullOrEmpty(MC.borrowed)) Event(r, "mythic", string.Format(MC.borrowed, pick.name));
            Fx fx = MythicFx(r, "name", r.player.x, r.player.y, 1.1f);
            fx.color = pick.color;
            return true;
        }

        // RefreshGear 가 부른다: 빌린 세트를 최대 단계로 (능력치는 그대로)
        void BoostBorrowed(RunState r, GearStats g)
        {
            SetDef def = r.mythic.borrowed;
            if (def == null || r.mythic.active <= 0 || def.thresholds == null || def.thresholds.Length == 0) return;
            int top = def.thresholds.Length;
            ActiveSet set = g.sets.Find(s => s.def == def);
            if (set == null) g.sets.Add(set = new ActiveSet { def = def, order = Array.IndexOf(db.gear.sets, def) });
            set.tier = top;
            set.size = Mathf.Max(set.size, def.thresholds[top - 1]);
            if (g.groups.TryGetValue(def.id, out SetGroup group)) { group.tier = top; group.size = Mathf.Max(group.size, set.size); group.threshold = def.thresholds[top - 1]; }
            g.sets.Sort(Gear.MainFirst);
        }
    }
}
