// 28차-gluttony: 식탐 '물어뜯기' 그리기. 시뮬레이션은 Sim/Sin/Gluttony.cs (Combat.GluttonySin).
// 물기 = 적 자리에서 위아래 턱(잇몸 호 + 삼각 이빨, 코드로 그림)이 벌어진 채 나타나 콱 다물고, 섬광·속도선·침방울·부스러기가 튄다.
//   연속 물기는 번째마다 조금씩 커지고 좌우로 기울어 콱콱 겹쳐 보이게, 마지막 타가 가장 크게. 치명타는 금빛 이빨.
// 흡혈 = 적 → 주인공 가슴으로 출렁이는 빛줄기 + 구슬, 삼키기 = 적 그림이 돌며 쪼그라들어 주인공 입으로 빨려 듦 + 소용돌이 + 하트,
// 트림 = 주인공 발밑 충격파 고리, 아가리 = 바닥 소용돌이, 위장 주머니 = 머리 위 삼킨 적 + 뱉어 날린 적, 식탁보 조각 = 보호막 거품.
// 새 그림 파일 없음 (Codex·Blender 안 씀).
using UnityEngine;
using G = TOD.Combat.GluttonySin;

namespace TOD
{
    public partial class ArenaRenderer
    {
        sealed class GluttonyView : SinView
        {
            public override Element Element => Element.Gluttony;

            static readonly Color Tooth = new(1f, .97f, .88f, 1);
            static readonly Color ToothGold = new(1f, .86f, .42f, 1);
            static readonly Color ToothInk = new(.22f, .06f, .08f, 1);
            static readonly Color Gum = new(.62f, .1f, .16f, 1);
            static readonly Color Maw = new(.14f, .02f, .05f, 1);
            static readonly Color Spittle = new(.86f, .96f, 1f, 1);
            static readonly Color Crumb = new(.78f, .55f, .26f, 1);
            static readonly Color Honey = new(1f, .74f, .2f, 1);
            static readonly Color Cloth = new(.96f, .92f, .82f, 1);
            static readonly AnimationCurve ToothCurve = new(new Keyframe(0, 1, 0, -.6f), new Keyframe(1, 0, -1.6f, 0));

            public override void DrawWorld(SinViewCtx v)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                Combat.SinCtx c = v.sim;
                if (c == null || painter == null) return;
                ElementTone tone = view.Tone(Element.Gluttony);
                G.Run run = c.RunState<G.Run>();
                Vector2 chest = Vector2.Lerp(v.heroFoot, v.heroHead, .55f);
                // 식탁보 조각 보호막: 주인공을 감싼 거품 (모인 만큼 진하게)
                if (run.shield > 0)
                {
                    float k = Mathf.Clamp01(run.shield / Mathf.Max(1, v.r.maxHp * .1f));
                    float rx = 46 * v.heroSize, ry = 62 * v.heroSize;
                    float wob = Mathf.Sin(v.clock * 5) * 2;
                    painter.Ellipse(Layer.Effects, chest, rx + wob, ry - wob, Painter.Alpha(Cloth, .08f + .1f * k), additive: true);
                    painter.Ellipse(Layer.Effects, chest, rx + wob, ry - wob, Painter.Alpha(Cloth, .35f + .4f * k), 1.6f + 1.6f * k, additive: true);
                    painter.Ellipse(Layer.Effects, chest - new Vector2(rx * .4f, ry * .45f), rx * .16f, ry * .07f, Painter.Alpha(Color.white, .35f), additive: true);
                }
                // 위장 주머니: 삼킨 적들이 머리 위에서 꿈틀
                if (run.stomach.Count > 0)
                {
                    Vector2 top = v.heroHead - new Vector2(0, 34 * v.heroSize);
                    int n = run.stomach.Count;
                    for (int i = 0; i < n; i++)
                    {
                        EnemyType t = run.stomach[i];
                        Vector2 at = top + new Vector2((i - (n - 1) / 2f) * 20, Mathf.Sin(v.clock * 6 + i * 1.7f) * 3);
                        painter.Ellipse(Layer.Effects, at, 10, 10, Painter.Alpha(Maw, .55f));
                        painter.Ellipse(Layer.Effects, at, 10, 10, Painter.Alpha(tone.color, .8f), 1.4f);
                        if (t?.sprite != null) Sprite(painter, t.sprite, at, 15, Mathf.Sin(v.clock * 4 + i) * .3f, new Color(.75f, .6f, .65f, 1));
                    }
                }
                // 뱉어 날린 적: 돌며 날아가고 침이 꼬리처럼
                foreach (G.Spit s in run.spits)
                {
                    Vector2 at = C(s.x, s.y) - new Vector2(0, 36);
                    Vector2 back = new Vector2(-s.vx, -s.vy * Space.Proj).normalized;
                    for (int i = 1; i <= 5; i++)
                        painter.Ellipse(Layer.Effects, at + back * i * 9, 6 - i, 6 - i, Painter.Alpha(Spittle, .5f - i * .08f), additive: true);
                    painter.Ellipse(Layer.Ground, C(s.x, s.y), 12, 12 * Space.Proj * .6f, Painter.Alpha(view.Pal.shadow, .35f));
                    if (s.type?.sprite != null) Sprite(painter, s.type.sprite, at, 40, s.spin, new Color(1, .85f, .85f, 1));
                    else painter.Ellipse(Layer.Effects, at, 14, 14, tone.color);
                }
                // 끌려오는 적이 있으면 물기 거리를 옅게 (어디까지 오면 무는지)
                bool watching = false;
                foreach (Enemy e in v.r.enemies)
                    if (e.hp > 0 && c.EnemyStateOrNull<G.Foe>(e) is { watching: true }) { watching = true; break; }
                if (watching)
                {
                    float reach = G.ReachOf(c);
                    painter.Ellipse(Layer.Ground, v.heroFoot, reach, reach * Space.Proj, Painter.Alpha(tone.glow, .22f), 1.5f, additive: true);
                }
            }

            public override void DrawFx(SinViewCtx v, Fx fx, float fade)
            {
                if (v.view.painter == null) return;
                switch (fx.tag)
                {
                    case "bite": Bite(v, fx, fade); break;
                    case "leech": Leech(v, fx, fade); break;
                    case "swallow": Swallow(v, fx, fade); break;
                    case "burp": Burp(v, fx, fade); break;
                    case "vortex": Vortex(v, fx, fade); break;
                    case "spitOut": SpitOut(v, fx, fade); break;
                    case "spitHit": Splat(v, C(fx.x, fx.y), fx.size, fade, fx.seed, 14); break;
                    case "honey": HoneyDrop(v, fade); break;
                    case "shieldHit": ShieldHit(v, fade); break;
                }
            }

            // ---------------------------------------------------------------- 물기

            void Bite(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                var d = fx.data as G.BiteFx ?? new G.BiteFx { n = 1, of = 1, tier = 1 };
                float t = 1 - fade;
                float lift = float.IsNaN(fx.lift) ? 50 : fx.lift;
                Vector2 c = v.view.FxAt(fx) - new Vector2(0, lift);
                // 번째마다 조금씩 커지고 좌우로 기울며 자리를 살짝 옮긴다 (콱콱 겹쳐 보이게)
                float grow = 1 + .1f * (d.n - 1) + (d.n == d.of && d.of > 1 ? .12f : 0);
                float w = Mathf.Clamp(lift * 1.15f, 50, 130) * fx.size * grow * (d.crit ? 1.18f : 1);
                float tilt = (d.n % 2 == 0 ? 1 : -1) * (.08f + .05f * Mathf.Min(d.n, 4)) + Mathf.Sin(fx.seed) * .05f;
                if (d.of == 1) tilt = Mathf.Sin(fx.seed) * .08f;
                c += new Vector2(Mathf.Sin(fx.seed * 3.1f) * 7, Mathf.Cos(fx.seed * 2.3f) * 5) * Mathf.Min(1, d.n - 1);
                // 시간: 벌어진 채 나타나 0.17 에 콱 다묾 → 다문 채 떨림 → 흐려짐
                const float snap = .17f;
                float close = t < snap ? Mathf.Pow(t / snap, 2.2f) : 1;
                float teeth = w * .2f;
                float gap = Mathf.Lerp(w * .62f, -teeth * .55f, close);
                if (t >= snap) gap += Mathf.Sin((t - snap) * 70) * w * .03f * (1 - t);   // 다문 뒤 덜덜
                float alpha = t < .7f ? 1 : 1 - (t - .7f) / .3f;
                if (t < .05f) alpha *= t / .05f;
                float squash = t >= snap && t < snap + .12f ? 1 + .12f * (1 - (t - snap) / .12f) : 1;   // 다무는 순간 옆으로 퍼짐
                if (!d.gnaw && t < snap + .05f) painter.Ellipse(Layer.Effects, c, w * .48f * squash, Mathf.Max(2, gap * .55f + teeth * .5f), Painter.Alpha(Maw, .55f * alpha));
                Color fang = d.crit ? ToothGold : Tooth;
                int count = d.gnaw ? 4 : 5 + Mathf.Min(2, d.tier / 2);
                Jaw(painter, c, w * squash, gap, teeth, count, true, tilt, fang, alpha);
                Jaw(painter, c, w * squash, gap, teeth, count, false, tilt, fang, alpha);
                if (t < snap) return;
                // 콱: 섬광 + 속도선 + 고리
                float k = (t - snap) / (1 - snap);
                ElementTone tone = v.view.Tone(Element.Gluttony);
                float burst = 1 - k;
                if (!d.gnaw)
                {
                    painter.Ellipse(Layer.Effects, c, w * (.35f + .5f * k), w * (.22f + .3f * k), Painter.Alpha(Color.white, .7f * burst * burst), additive: true);
                    painter.Ellipse(Layer.Effects, c, w * (.4f + .55f * k), w * (.28f + .38f * k), Painter.Alpha(tone.color, .8f * burst), 3 * burst + 1, additive: true);
                    int lines = 6 + d.tier;
                    for (int i = 0; i < lines; i++)
                    {
                        float a = i * Mathf.PI * 2 / lines + fx.seed;
                        Vector2 u = new(Mathf.Cos(a), Mathf.Sin(a) * .75f);
                        painter.Blade(Layer.Effects, c + u * w * (.45f + .3f * k), c + u * w * (.7f + .45f * k), 2.2f * burst, Painter.Alpha(d.crit ? ToothGold : Color.white, .85f * burst), true);
                    }
                }
                // 침방울 · 부스러기 (단계가 오를수록 더)
                int drops = (d.gnaw ? 3 : 5 + d.tier) + (d.n == d.of ? 3 : 0);
                for (int i = 0; i < drops; i++)
                {
                    float h = Hash(fx.seed + i * 7.31f);
                    float a = -Mathf.PI / 2 + (h - .5f) * 3.6f;
                    float dist = w * (.35f + .55f * Hash(fx.seed + i * 3.7f)) * Mathf.Sqrt(k);
                    Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * dist + new Vector2(0, 90 * k * k);
                    bool crumb = i % 3 == 2;
                    float r = (crumb ? 2.4f : 3.2f) + 2 * h;
                    painter.Ellipse(Layer.Effects, p, r, crumb ? r * .7f : r * 1.15f, Painter.Alpha(crumb ? Crumb : Spittle, (crumb ? .95f : .8f) * (1 - k)), additive: !crumb);
                }
            }

            // 턱 하나: 잇몸 호(위 = ∩, 아래 = ∪) + 그 호에서 가운데로 뻗은 삼각 이빨 (끝 두 개는 송곳니로 길게)
            static void Jaw(Painter painter, Vector2 c, float w, float gap, float teeth, int count, bool upper, float tilt, Color fang, float alpha)
            {
                float s = upper ? -1 : 1;   // 캔버스는 아래가 +y
                float half = w * .5f, bulge = w * .16f;
                Vector2 P(float x, float y) => c + Rotate(new Vector2(x, y), tilt);
                float GumY(float x) { float u = x / half; return s * (gap * .5f + teeth + bulge * (1 - u * u) * .6f); }
                var gum = new Vector2[9];
                for (int i = 0; i < gum.Length; i++) { float x = Mathf.Lerp(-half, half, i / (gum.Length - 1f)); gum[i] = P(x, GumY(x)); }
                painter.Line(Layer.Effects, gum, Mathf.Max(3, w * .1f), Painter.Alpha(Gum, alpha));
                painter.Line(Layer.Effects, gum, Mathf.Max(1.2f, w * .03f), Painter.Alpha(Color.Lerp(Gum, Color.white, .35f), alpha * .8f));
                // 위아래 이빨은 반 칸 엇갈려 맞물린다
                float step = w * .86f / count;
                float offset = upper ? 0 : step * .5f;
                for (int i = 0; i < count; i++)
                {
                    float x = -w * .43f + step * (i + .5f) + offset - step * .25f;
                    if (Mathf.Abs(x) > half * .92f) continue;
                    bool canine = i == 0 || i == count - 1;
                    float len = teeth * (canine ? 1.45f : 1f) * (1 - .15f * Mathf.Abs(x) / half);
                    float baseW = step * (canine ? .95f : .85f);
                    Vector2 root = P(x, GumY(x) - s * teeth * .1f), tip = P(x * .97f, GumY(x) - s * len);
                    ToothShape(painter, root, tip, baseW + 3, Painter.Alpha(ToothInk, alpha));
                    ToothShape(painter, root, tip + (tip - root).normalized * -1.2f, baseW, Painter.Alpha(fang, alpha));
                }
            }

            static void ToothShape(Painter painter, Vector2 root, Vector2 tip, float width, Color color)
            {
                LineRenderer lr = painter.Line(Layer.Effects, root, tip, width, color);
                lr.widthCurve = ToothCurve;
            }

            // ---------------------------------------------------------------- 흡혈 · 삼키기

            void Leech(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                ElementTone tone = v.view.Tone(Element.Gluttony);
                Color col = fx.bound ? Cloth : tone.color;
                float lift = float.IsNaN(fx.lift) ? 50 : fx.lift;
                Vector2 from = v.view.FxAt(fx) - new Vector2(0, lift);
                Vector2 to = Vector2.Lerp(v.heroFoot, v.heroHead, .55f);
                Vector2 dir = to - from;
                Vector2 n = new Vector2(-dir.y, dir.x).normalized;
                float t = 1 - fade;
                var pts = new Vector2[14];
                for (int i = 0; i < pts.Length; i++)
                {
                    float u = i / (pts.Length - 1f);
                    float wave = Mathf.Sin(u * 9 + v.clock * 28 + fx.seed) * 7 * Mathf.Sin(u * Mathf.PI);
                    pts[i] = from + dir * u + n * wave * fade;
                }
                float amount = Mathf.Clamp(fx.size / 10, .5f, 1.6f);
                painter.Line(Layer.Effects, pts, (5 + 3 * amount) * fade, Painter.Alpha(col, .3f * fade), additive: true);
                painter.Line(Layer.Effects, pts, (1.8f + amount) * fade, Painter.Alpha(Color.Lerp(col, Color.white, .5f), .85f * fade), additive: true);
                for (int k = 0; k < 4; k++)
                {
                    float p = Mathf.Clamp01(t * 1.7f - k * .16f);
                    if (p <= 0 || p >= 1) continue;
                    Vector2 at = Vector2.Lerp(from, to, p * p);
                    painter.Ellipse(Layer.Effects, at, 4.5f * amount, 4.5f * amount, Painter.Alpha(Color.white, .9f), additive: true);
                    painter.Ellipse(Layer.Effects, at, 9 * amount, 9 * amount, Painter.Alpha(col, .45f), additive: true);
                }
                if (t > .45f) painter.Ellipse(Layer.Effects, to, 20 * (t - .3f) * 2, 26 * (t - .3f) * 2, Painter.Alpha(col, .5f * fade), 2, additive: true);
            }

            void Swallow(SinViewCtx v, Fx fx, float fade)
            {
                ArenaRenderer view = v.view;
                Painter painter = view.painter;
                ElementTone tone = view.Tone(Element.Gluttony);
                var d = fx.data as G.SwallowFx;
                float t = 1 - fade;
                float h = d?.height ?? 90;
                Vector2 mouth = Vector2.Lerp(v.heroFoot, v.heroHead, .82f);
                Vector2 start = C(fx.x, fx.y) - new Vector2(0, h * .5f);
                float e = Mathf.Clamp01(t / .72f);
                float pull = e * e * e;   // 처음엔 버티다 확 빨려 듦
                Vector2 at = Vector2.Lerp(start, mouth, pull) + new Vector2(0, -Mathf.Sin(pull * Mathf.PI) * 30);
                float scale = Mathf.Lerp(1, .04f, Mathf.Pow(e, 1.4f));
                // 소용돌이: 입 앞에서 세 갈래가 감겨 들어감
                for (int arm = 0; arm < 3; arm++)
                {
                    var pts = new Vector2[10];
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float u = i / (pts.Length - 1f);
                        float r = Mathf.Lerp(70, 6, u) * (1 - .4f * t);
                        float a = arm * Mathf.PI * 2 / 3 + u * 4 + v.clock * 14;
                        pts[i] = mouth + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * .7f);
                    }
                    painter.Line(Layer.Effects, pts, 3.5f * fade, Painter.Alpha(tone.color, .6f * fade), additive: true);
                }
                if (e < 1 && fx.type?.sprite != null)
                {
                    // 몸을 비틀며 주인공 쪽으로 늘어나 쪼그라든다
                    Sprite im = fx.type.sprite;
                    float aspect = im.rect.width / Mathf.Max(1, im.rect.height);
                    float stretch = 1 + .5f * Mathf.Sin(e * Mathf.PI);
                    Color tint = Color.Lerp(Color.white, Color.Lerp(tone.color, Maw, .4f), e);
                    SpriteRenderer sr = painter.Sprite(Layer.Effects, im, at, e * e * 9 * fx.facing, h * aspect * scale / stretch, h * scale * stretch, tint);
                    view.painter.Style(sr, bright: 1 + e, sat: 1 - .6f * e);
                }
                // 입 둘레 꿀꺽 고리 + 하트
                if (t > .6f)
                {
                    float k = (t - .6f) / .4f;
                    painter.Ellipse(Layer.Effects, mouth, 14 + 40 * k, 10 + 30 * k, Painter.Alpha(tone.color, .8f * (1 - k)), 3 * (1 - k) + 1, additive: true);
                    if (d != null && d.gain > 0)
                    {
                        Vector2 top = v.heroHead - new Vector2(0, (30 + 26 * k) * v.heroSize);
                        float pop = k < .25f ? k / .25f * 1.25f : 1.25f - .25f * Mathf.Min(1, (k - .25f) / .2f);
                        if (view.heartSprite != null) painter.Sprite(Layer.Effects, view.heartSprite, top, 0, 22 * pop, 22 * pop, new Color(1, 1, 1, Mathf.Min(1, 3 * (1 - k))));
                        view.Text?.Label("+" + d.gain, top + new Vector2(22, 0), 18 * pop, Painter.Alpha(new Color(1, .45f, .5f, 1), 1 - k * k), Painter.Alpha(ToothInk, 1 - k * k), 3, 1, 0, false);
                    }
                }
            }

            // ---------------------------------------------------------------- 트림 · 소용돌이 · 위장 주머니 · 꿀단지 · 보호막

            void Burp(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                ElementTone tone = v.view.Tone(Element.Gluttony);
                float t = 1 - fade;
                Vector2 foot = v.heroFoot;
                for (int i = 0; i < 3; i++)
                {
                    float k = Mathf.Clamp01(t * 1.3f - i * .15f);
                    if (k <= 0 || k >= 1) continue;
                    float r = fx.size * (1 - Mathf.Pow(1 - k, 3));
                    painter.Ellipse(Layer.Ground, foot, r, r * Space.Proj, Painter.Alpha(i == 0 ? Color.white : tone.color, .7f * (1 - k)), 7 * (1 - k) + 1, additive: true);
                }
                painter.Ellipse(Layer.Ground, foot, fx.size * t, fx.size * t * Space.Proj, Painter.Alpha(tone.glow, .15f * fade), additive: true);
                // 입에서 뿜는 거품
                Vector2 mouth = Vector2.Lerp(v.heroFoot, v.heroHead, .85f);
                for (int i = 0; i < 6; i++)
                {
                    float h = Hash(fx.seed + i * 5.1f);
                    Vector2 p = mouth + new Vector2((h - .5f) * 60 * t, -60 * t * (.5f + h));
                    float r = (5 + 7 * h) * (.4f + t);
                    painter.Ellipse(Layer.Effects, p, r, r, Painter.Alpha(tone.color, .55f * fade), 1.5f, additive: true);
                }
            }

            void Vortex(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                ElementTone tone = v.view.Tone(Element.Gluttony);
                Vector2 c = v.view.FxAt(fx);
                float t = 1 - fade;
                for (int arm = 0; arm < 4; arm++)
                {
                    var pts = new Vector2[12];
                    for (int i = 0; i < pts.Length; i++)
                    {
                        float u = i / (pts.Length - 1f);
                        float r = Mathf.Lerp(fx.size * (1 - .5f * t), 10, u);
                        float a = arm * Mathf.PI / 2 + u * 3.2f + t * 9 + fx.seed;
                        pts[i] = c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * Space.Proj);
                    }
                    painter.Line(Layer.Ground, pts, 4 * fade, Painter.Alpha(tone.color, .55f * fade), additive: true);
                }
            }

            void SpitOut(SinViewCtx v, Fx fx, float fade)
            {
                Painter painter = v.view.painter;
                Vector2 mouth = Vector2.Lerp(v.heroFoot, v.heroHead, .85f);
                float t = 1 - fade;
                float side = v.heroFlip ? -1 : 1;
                for (int i = 0; i < 9; i++)
                {
                    float h = Hash(fx.seed + i * 2.7f);
                    Vector2 p = mouth + new Vector2(side * (20 + 70 * t) * (.6f + h), (h - .5f) * 50 * t + 40 * t * t);
                    painter.Ellipse(Layer.Effects, p, 4 + 3 * h, 4 + 3 * h, Painter.Alpha(Spittle, .8f * fade), additive: true);
                }
                painter.Ellipse(Layer.Effects, mouth, 18 + 30 * t, 14 + 22 * t, Painter.Alpha(v.view.Tone(Element.Gluttony).color, .7f * fade), 3 * fade + 1, additive: true);
            }

            void Splat(SinViewCtx v, Vector2 at, float radius, float fade, float seed, int drops)
            {
                Painter painter = v.view.painter;
                ElementTone tone = v.view.Tone(Element.Gluttony);
                float t = 1 - fade;
                float r = radius * (1 - Mathf.Pow(1 - t, 3));
                painter.Ellipse(Layer.Ground, at, r, r * Space.Proj, Painter.Alpha(tone.color, .35f * fade));
                painter.Ellipse(Layer.Ground, at, r, r * Space.Proj, Painter.Alpha(Color.white, .7f * fade), 4 * fade + 1, additive: true);
                for (int i = 0; i < drops; i++)
                {
                    float h = Hash(seed + i * 4.3f);
                    float a = i * Mathf.PI * 2 / drops + h;
                    Vector2 p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * Space.Proj) * radius * (.4f + .8f * t) - new Vector2(0, 60 * Mathf.Sin(t * Mathf.PI) * h);
                    painter.Ellipse(Layer.Effects, p, 3 + 3 * h, 3 + 3 * h, Painter.Alpha(i % 2 == 0 ? Spittle : Crumb, .85f * fade));
                }
            }

            void HoneyDrop(SinViewCtx v, float fade)
            {
                Painter painter = v.view.painter;
                float t = 1 - fade;
                Vector2 top = v.heroHead - new Vector2(0, (40 - 34 * Mathf.Min(1, t * 1.6f)) * v.heroSize);
                painter.Ellipse(Layer.Effects, top, 6, 8, Painter.Alpha(Honey, fade));
                painter.Ellipse(Layer.Effects, top, 12, 12, Painter.Alpha(Honey, .4f * fade), additive: true);
                if (t > .55f) painter.Ellipse(Layer.Effects, v.heroHead, 10 + 30 * (t - .55f), 8 + 22 * (t - .55f), Painter.Alpha(Honey, fade), 2, additive: true);
            }

            void ShieldHit(SinViewCtx v, float fade)
            {
                Painter painter = v.view.painter;
                Vector2 chest = Vector2.Lerp(v.heroFoot, v.heroHead, .55f);
                float t = 1 - fade;
                painter.Ellipse(Layer.Effects, chest, (48 + 30 * t) * v.heroSize, (64 + 36 * t) * v.heroSize, Painter.Alpha(Cloth, .9f * fade), 4 * fade + 1, additive: true);
            }

            // ---------------------------------------------------------------- 도구

            static void Sprite(Painter painter, Sprite im, Vector2 at, float height, float angle, Color tint)
            {
                float aspect = im.rect.width / Mathf.Max(1, im.rect.height);
                painter.Sprite(Layer.Effects, im, at, angle, height * aspect, height, tint);
            }

            static Vector2 Rotate(Vector2 p, float a) => new(p.x * Mathf.Cos(a) - p.y * Mathf.Sin(a), p.x * Mathf.Sin(a) + p.y * Mathf.Cos(a));
            static float Hash(float x) { float s = Mathf.Sin(x * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }
        }
    }
}
