// 28차-frame: 죄종마다 그리기 진입점 하나 (View/Sin/<죄종>.cs). 죄종 세션은 자기 파일만 고친다.
// 죄종 클래스는 ArenaRenderer 안에 중첩된 클래스라서 painter, C(), Tone(), DrawClip(), Text ... 를 v.view.XXX 로 바로 쓴다.
// 시뮬레이션 쪽(Sim/Sin/<죄종>.cs)이 FxKind.Sin 이펙트(element = 그 죄종, tag = 이름, data = 값)를 내면 DrawFx 로 온다.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace TOD
{
    public partial class ArenaRenderer
    {
        public abstract class SinView
        {
            public abstract Element Element { get; }
            // 매 프레임: 그 죄종이 살아 있을 때(세트가 켜졌거나 그 죄종 특성 조각을 달았을 때). 주인공·적을 그린 뒤, 이펙트 전.
            // 주인공 머리 위 그림(교만 왕관 같은 것)은 v.heroHead 에서 위로, Layer.Effects 에 그리면 주인공 앞에 보인다
            public virtual void DrawWorld(SinViewCtx v) { }
            // FxKind.Sin 이펙트 하나 (fade = 남은 비율 1 → 0). 죄종이 꺼져 있어도 남은 이펙트는 그린다 (v.sim 이 null 일 수 있음)
            public virtual void DrawFx(SinViewCtx v, Fx fx, float fade) { }
        }

        public class SinViewCtx
        {
            public ArenaRenderer view;
            public RunState r;
            public Combat.SinCtx sim;          // 시뮬레이션 쪽 상태 (단계 · 특성 · RunState/EnemyState). 꺼져 있으면 null
            public float dt, clock;            // dt = 그리기 간격(프레임 스톱 중 0), clock = 그림 시계
            public Vector2 heroHead;           // 주인공 머리 뼈 자리 (캔버스 px, 매 프레임 자세를 따라감). 머리 위 그림(왕관 등)은 여기서 위로
            public Vector2 heroFoot;           // 주인공 발 자리 (캔버스 px)
            public float heroSize;             // 주인공 그림 크기 배율 (원근, 1 = 기본 heroScaleBase). 머리 위 띄우는 높이에 곱한다
            public bool heroFlip;              // 주인공이 왼쪽을 봄
        }

        static readonly SinView[] AllSinViews = { new WrathView(), new SlothView(), new EnvyView(), new GreedView(), new GluttonyView(), new LustView(), new PrideView() };

        static SinView SinViewFor(Element element) => Array.Find(AllSinViews, s => s.Element == element);

        readonly SinViewCtx sinViewCtx = new();

        SinViewCtx SinViewContext(RunState r, Combat.SinCtx sim, float dt)
        {
            sinViewCtx.view = this; sinViewCtx.r = r; sinViewCtx.sim = sim; sinViewCtx.dt = dt; sinViewCtx.clock = renderClock;
            Player p = r.player;
            Vector2 head = hero.Head();
            sinViewCtx.heroHead = C(head.x, head.y);
            sinViewCtx.heroFoot = C(p.x, p.y);
            sinViewCtx.heroSize = hero.Scale(p.y) / Mathf.Max(.001f, db.visual.heroScaleBase);
            sinViewCtx.heroFlip = p.facing < 0;
            return sinViewCtx;
        }

        // Render 에서: 살아 있는 죄종마다 DrawWorld
        void DrawSins(RunState r, float dt)
        {
            if (combat == null) return;
            foreach (Combat.SinCtx sim in combat.Sins(r)) SinViewFor(sim.Element)?.DrawWorld(SinViewContext(r, sim, dt));
        }

        // DrawEffects 에서: FxKind.Sin
        void DrawSinFx(RunState r, Fx fx, float fade)
        {
            SinView view = SinViewFor(fx.element);
            if (view == null) return;
            view.DrawFx(SinViewContext(r, combat?.SinContext(r, fx.element), effectsDt), fx, fade);
        }
    }
}
