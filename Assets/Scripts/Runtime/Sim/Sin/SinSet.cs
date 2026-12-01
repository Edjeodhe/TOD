// 28차-frame: 죄종마다 하나의 진입점. 세트 효과(2/4/6/8개 단계 + 8개 새 능력)와 그 죄종 아이템 특성(PieceDef.trait)을
// 죄종 파일 하나(Sim/Sin/<죄종>.cs)가 모두 맡는다. 이 파일은 공통 뼈대이고, 죄종 세션은 자기 파일만 고친다.
// 죄종 클래스는 Combat 안에 중첩된 클래스라서 Combat 의 private 도구(Spawn, DamageEnemy, HealPlayer, Event, Distance ...)를
// c.combat.XXX 로 바로 쓸 수 있다. 쓰는 법은 기획서/20261130_세트·아이템 재구성 설계.md 의 '죄종 세션 안내'.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TOD
{
    // Enemy / Strand / RunState 의 sinState 칸 수 (Element 정수 값이 칸 번호)
    public static class SinSlots { public static readonly int Count = Enum.GetValues(typeof(Element)).Length; }

    public partial class Combat
    {
        // ---------------------------------------------------------------- 진입점 (죄종 파일이 이어받아 필요한 것만 덮어쓴다)

        public abstract class SinSet
        {
            public abstract Element Element { get; }

            // 라운드가 시작될 때 (BeginRound 끝)
            public virtual void OnRoundStart(SinCtx c) { }
            // 바늘을 던질 때 (털실 1개로 나간 바늘들, 갈래 바늘 포함)
            public virtual void OnThrow(SinCtx c, List<Strand> needles) { }
            // 바늘이 적에게 박힐 때
            public virtual void OnStick(SinCtx c, Strand needle, Enemy e) { }
            // 당기기 한 타의 피해 배율 (곱해진다). hit.dealt 는 아직 0
            public virtual float PullScale(SinCtx c, PullHit hit) => 1;
            // 당기기로 끌려오는 거리 배율 (곱해진다)
            public virtual float YankScale(SinCtx c, PullHit hit) => 1;
            // 당기기로 맞은 적마다 (피해가 들어간 뒤, 처치 전. 죽은 적도 온다: hit.enemy.hp <= 0)
            public virtual void OnPullHit(SinCtx c, PullHit hit) { }
            // 당기기 한 번이 끝날 때 (모든 적 처리 뒤, 처치 전)
            public virtual void OnPullEnd(SinCtx c, PullInfo pull) { }
            // 적을 처치할 때 (보상 드롭 뒤)
            public virtual void OnKill(SinCtx c, Enemy e) { }
            // 대쉬를 시작할 때
            public virtual void OnDash(SinCtx c) { }
            // 주인공이 맞았을 때 (dealt = 실제로 깎인 체력)
            public virtual void OnHurt(SinCtx c, float dealt) { }
            // 체력이 0 이 됐을 때. true 를 돌려주면 죽지 않는다 (체력은 그 죄종이 채운다)
            public virtual bool OnDeath(SinCtx c) => false;
            // 금화 · 경험치를 얻을 때 배율 (곱해진다, 소수 몫은 이월)
            public virtual float GoldScale(SinCtx c) => 1;
            public virtual float XpScale(SinCtx c) => 1;
            // 주인공 이동 속도 배율, 주인공이 받는 피해 배율 (source = 때린 적, 없으면 null). 곱해진다
            public virtual float MoveScale(SinCtx c) => 1;
            public virtual float TakenScale(SinCtx c, Enemy source) => 1;
            // 당기기 한 타 치명타 확률에 더함 (hit.crit 은 아직 false)
            public virtual float CritBonus(SinCtx c, PullHit hit) => 0;
            // 결박에 필요한 가닥 수를 줄임 (e = 바늘이 꽂힌 적, 더해진다. 최소 2가닥은 공용이 지킴) — 12-01 28-sloth 요청
            public virtual int BindDiscount(SinCtx c, Enemy e) => 0;
            // 부가 세트 발동 (16차 procCharge): 피해 배율, 그 뒤 죄종 효과 한 번 (v = effectPerTier × 단계 × procEffectScale)
            public virtual float ProcScale(SinCtx c, Enemy e, float v) => 1;
            public virtual void OnProc(SinCtx c, Enemy e, float v, float dealt, bool kill) { }
            // 매 프레임 (전투 중, 프레임 스톱 중에는 안 옴). dt = 전투 시간
            public virtual void Update(SinCtx c, float dt) { }
        }

        // 당기기로 맞은 적 하나
        public class PullHit
        {
            public Enemy enemy;
            public int count;                  // 이 적에게 들어간 실 타수 (직접 + 옮겨 온 것)
            public int direct;                 // 직접 걸린 실 수
            public bool bound;                 // 결박 당기기
            public bool crit;
            public float dealt;                // 들어간 피해 (OnPullHit 부터)
            public List<Strand> strands;       // 이 적에게 꽂혀 있던 바늘
        }

        // 당기기 한 번
        public class PullInfo
        {
            public List<PullHit> hits = new();
            public List<Enemy> wounded, living;
            public List<Strand> strands;       // 당긴 실 전부
            public int impacts;                // 실 타수 합
            public float totalDealt;
            public bool anyBound;
        }

        // 죄종 하나의 지금 상태: 세트 단계 + 장착한 그 죄종 조각 특성. 판이 바뀌면(gearStats 가 바뀌면) 새로 만든다.
        public class SinCtx
        {
            public Combat combat;
            public RunState r;
            public GameDatabase db;
            public SinSet sin;
            public SetDef def;                 // 그 죄종 세트 정의 (켜지지 않았어도)
            public ActiveSet set;              // 켜진 세트 (없으면 null)
            public int tier;                   // 0 = 꺼짐, 1~4 = 2/4/6/8개
            public bool main;                  // 메인 세트 (판에 그 세트 조각이 가장 많음). 16차부터 상시 효과는 메인만
            public SetTier Tier;               // 지금 단계 표 줄 (꺼졌으면 null)
            public readonly List<PieceDef> traits = new();   // 판에 놓인 그 죄종 조각 중 특성 있는 것

            public Element Element => sin.Element;
            public bool On => tier > 0;
            public bool Power => Tier != null && Tier.power;   // 8개 새 능력
            public int Hits => Tier?.hits ?? 0;
            // 지금 단계 수치 i (없으면 fallback)
            public float Value(int i, float fallback = 0) => Tier?.values != null && i < Tier.values.Length ? Tier.values[i] : fallback;

            // 특성: 같은 id 조각이 여럿이면(지금은 없음) 수치를 더한다
            public bool Has(string id) { foreach (PieceDef d in traits) if (d.trait == id) return true; return false; }
            public float Arg(string id, int i = 0)
            {
                float v = 0;
                foreach (PieceDef d in traits) if (d.trait == id && d.traitArgs != null && i < d.traitArgs.Length) v += d.traitArgs[i];
                return v;
            }

            // 그 죄종이 쓰는 제 상태 (처음 부를 때 만든다). 등반 · 적(풀에서 꺼내면 비움) · 바늘 단위
            public T RunState<T>() where T : class, new() => Slot<T>(r.sinState);
            public T EnemyState<T>(Enemy e) where T : class, new() => Slot<T>(e.sinState);
            public T EnemyStateOrNull<T>(Enemy e) where T : class => e.sinState[(int)Element] as T;
            public T NeedleState<T>(Strand s) where T : class, new() => Slot<T>(s.sinState ??= new object[SinSlots.Count]);
            T Slot<T>(object[] slots) where T : class, new()
            {
                int i = (int)Element;
                if (slots[i] is T t) return t;
                var made = new T();
                slots[i] = made;
                return made;
            }
        }

        // ---------------------------------------------------------------- 목록 (죄종 파일 7개. 여기에 줄을 더 붙일 일은 없다)

        static readonly SinSet[] AllSins = { new WrathSin(), new SlothSin(), new EnvySin(), new GreedSin(), new GluttonySin(), new LustSin(), new PrideSin() };

        public static SinSet SinFor(Element element) => Array.Find(AllSins, s => s.Element == element);

        GearStats sinGear;
        RunState sinRun;
        readonly List<SinCtx> sinLive = new();

        // 지금 살아 있는 죄종들: 세트가 켜졌거나 그 죄종 특성 조각을 단 것. 메인 세트가 맨 앞, 나머지는 세트 목록 순서.
        public List<SinCtx> Sins(RunState r)
        {
            if (r == null) { sinLive.Clear(); return sinLive; }
            if (sinRun == r && sinGear == r.gearStats) return sinLive;
            sinRun = r;
            sinGear = r.gearStats;
            sinLive.Clear();
            if (r.gearStats == null || db.gear?.sets == null) return sinLive;
            ActiveSet main = MainSet(r);
            foreach (SetDef def in db.gear.sets)
            {
                SinSet sin = SinFor(def.element);
                if (sin == null) continue;
                ActiveSet set = r.gearStats.sets.Find(s => s.def == def);
                var c = new SinCtx { combat = this, r = r, db = db, sin = sin, def = def, set = set, tier = set?.tier ?? 0, main = set != null && set == main };
                if (c.tier > 0 && def.tiers != null && c.tier - 1 < def.tiers.Length) c.Tier = def.tiers[c.tier - 1];
                foreach (PieceDef p in r.gearStats.traits) if (p.set == def.id) c.traits.Add(p);
                if (c.tier > 0 || c.traits.Count > 0) sinLive.Add(c);
            }
            int m = sinLive.FindIndex(c => c.main);
            if (m > 0) { SinCtx first = sinLive[m]; sinLive.RemoveAt(m); sinLive.Insert(0, first); }
            return sinLive;
        }

        public SinCtx SinContext(RunState r, Element element) => Sins(r).Find(c => c.Element == element);

        // ---------------------------------------------------------------- Combat 이 부르는 곳 (Combat.cs · CombatElements.cs)

        void SinsRoundStart(RunState r) { foreach (SinCtx c in Sins(r)) c.sin.OnRoundStart(c); }
        void SinsThrow(RunState r, List<Strand> needles) { foreach (SinCtx c in Sins(r)) c.sin.OnThrow(c, needles); }
        void SinsStick(RunState r, Strand s, Enemy e) { foreach (SinCtx c in Sins(r)) c.sin.OnStick(c, s, e); }
        void SinsKill(RunState r, Enemy e) { foreach (SinCtx c in Sins(r)) c.sin.OnKill(c, e); }
        void SinsDash(RunState r) { foreach (SinCtx c in Sins(r)) c.sin.OnDash(c); }
        void SinsHurt(RunState r, float dealt) { foreach (SinCtx c in Sins(r)) c.sin.OnHurt(c, dealt); }
        void SinsUpdate(RunState r, float dt) { foreach (SinCtx c in Sins(r).ToList()) c.sin.Update(c, dt); }
        void SinsPullHit(RunState r, PullHit hit) { foreach (SinCtx c in Sins(r)) c.sin.OnPullHit(c, hit); }
        void SinsPullEnd(RunState r, PullInfo pull) { foreach (SinCtx c in Sins(r)) c.sin.OnPullEnd(c, pull); }

        bool SinsDeath(RunState r)
        {
            foreach (SinCtx c in Sins(r)) if (c.sin.OnDeath(c)) return true;
            return false;
        }

        float SinsGoldScale(RunState r)
        {
            float k = 1;
            foreach (SinCtx c in Sins(r)) k *= c.sin.GoldScale(c);
            return k;
        }

        // 금화 · 경험치 획득 (소수 몫은 다음에 더한다)
        float sinGoldCarry, sinXpCarry;
        RunState sinCarryRun;
        int SinsGold(RunState r, int amount) => Carry(r, amount, SinsGoldScale(r), ref sinGoldCarry);
        int SinsXp(RunState r, int amount)
        {
            float k = 1;
            foreach (SinCtx c in Sins(r)) k *= c.sin.XpScale(c);
            return Carry(r, amount, k, ref sinXpCarry);
        }

        int Carry(RunState r, int amount, float k, ref float carry)
        {
            if (amount <= 0 || Mathf.Approximately(k, 1)) return amount;
            if (sinCarryRun != r) { sinCarryRun = r; sinGoldCarry = sinXpCarry = 0; }
            carry += amount * Mathf.Max(0, k);
            int whole = Mathf.FloorToInt(carry);
            carry -= whole;
            return whole;
        }

        float SinsMoveScale(RunState r)
        {
            float k = 1;
            foreach (SinCtx c in Sins(r)) k *= c.sin.MoveScale(c);
            return k;
        }

        float SinsTakenScale(RunState r, Enemy source)
        {
            float k = 1;
            foreach (SinCtx c in Sins(r)) k *= c.sin.TakenScale(c, source);
            return k;
        }

        float SinsCritBonus(RunState r, PullHit hit)
        {
            float k = 0;
            foreach (SinCtx c in Sins(r)) k += c.sin.CritBonus(c, hit);
            return k;
        }

        int SinsBindDiscount(RunState r, Enemy e)
        {
            int k = 0;
            foreach (SinCtx c in Sins(r)) k += c.sin.BindDiscount(c, e);
            return k;
        }

        float SinsYankScale(RunState r, PullHit hit)
        {
            float k = 1;
            foreach (SinCtx c in Sins(r)) k *= c.sin.YankScale(c, hit);
            return k;
        }

        // 당기기 한 타 피해 배율 (예전 22차 SinPullMultiplier: 교만 · 분노). main 은 예전 호출과 맞추려고 남긴 인자
        public float SinPullMultiplier(RunState r, ActiveSet main, Enemy e, PullHit hit = null)
        {
            hit ??= new PullHit { enemy = e, count = 1, direct = 1 };
            float k = 1;
            foreach (SinCtx c in Sins(r)) k *= c.sin.PullScale(c, hit);
            return k;
        }
    }
}
