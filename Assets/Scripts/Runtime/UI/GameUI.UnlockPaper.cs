// 29차-unlock-paper: 세트 해금 알림 종이 띠 위 죄종 무늬 (흰 빛줄기 대신). Main.uxml unlock-deco 판에 Painter2D 로 그린다.
// 글자를 가리지 않게 무늬는 좌우 여백(띠 padding 124px, Outgame.uss)과 위아래 가장자리에 두고, 글자 밑으로 지나가는 것은 옅게.
//   분노 = 양옆에서 치솟는 불꽃 + 그을린 모서리 + 떠오르는 불티
//   나태 = 왼쪽 초승달과 잔별, 오른쪽 떠오르는 Z, 왼쪽 위 거미줄
//   교만 = 위 가운데 왕관(종이 밖으로 솟음), 양옆 월계수, 금빛 안쪽 테
//   탐욕 = 양옆 금화 더미, 모서리 흩어진 금화와 반짝임
//   식탐 = 위 가장자리에서 흘러내리는 소스, 왼쪽 포크·오른쪽 숟가락, 아래 부스러기
//   색욕 = 양옆 뛰는 하트, 아래 가장자리 작은 하트 줄, 떠오르는 하트
//   질투 = 양옆 두리번거리는 눈(가끔 깜빡임), 위아래 가시 덩굴
// 새 그림 파일은 안 씀. 움직임은 알림이 떠 있는 동안 33ms 마다 다시 그림.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class GameUI
    {
        VisualElement unlockDeco;
        Element unlockDecoSin;
        Color unlockDecoColor;
        float unlockDecoStart;
        readonly List<Vector2> decoPts = new(), decoPath = new();

        void InitUnlockPaper()
        {
            unlockDeco = unlockBox?.Q("unlock-deco");
            if (unlockDeco == null) return;
            unlockDeco.generateVisualContent += DrawUnlockPaper;
            unlockDeco.schedule.Execute(() => { if (!unlockBox.ClassListContains("hidden")) unlockDeco.MarkDirtyRepaint(); }).Every(33);
        }

        void SetUnlockPaper(SetDef set)
        {
            if (unlockDeco == null) return;
            unlockDecoSin = set.element;
            unlockDecoColor = set.color;
            unlockDecoStart = Time.unscaledTime;
            unlockDeco.MarkDirtyRepaint();
        }

        void DrawUnlockPaper(MeshGenerationContext ctx)
        {
            Rect r = unlockDeco.contentRect;
            if (r.width < 10 || r.height < 10) return;
            Painter2D p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            float t = Time.unscaledTime - unlockDecoStart;
            var d = new Deco { p = p, r = r, t = t, col = unlockDecoColor, ink = Color.Lerp(unlockDecoColor, Color.black, .6f), pts = decoPts, path = decoPath };
            switch (unlockDecoSin)
            {
                case Element.Wrath: d.Wrath(); break;
                case Element.Sloth: d.Sloth(); break;
                case Element.Pride: d.Pride(); break;
                case Element.Greed: d.Greed(); break;
                case Element.Gluttony: d.Gluttony(); break;
                case Element.Lust: d.Lust(); break;
                case Element.Envy: d.Envy(); break;
            }
        }

        struct Deco
        {
            public Painter2D p;
            public Rect r;
            public float t;
            public Color col, ink;
            public List<Vector2> pts, path;
            bool closed;

            // 좌우 여백 무늬 중심 (띠 padding 124px 안, 찢긴 종이 끝 30px 안쪽)
            float L => r.xMin + 70;
            float R => r.xMax - 70;
            float Mid => r.center.y;

            static Color A(Color c, float a) { c.a *= a; return c; }
            static float Hash(int i) { float x = Mathf.Sin(i * 127.1f + 311.7f) * 43758.55f; return x - Mathf.Floor(x); }
            static Vector2 Rot(Vector2 v, float rad) { float c = Mathf.Cos(rad), s = Mathf.Sin(rad); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
            // 0~1 로 오르내리는 고리 (등장 직후 천천히 나타남)
            float In(float delay) => Mathf.Clamp01((t - delay) / .35f);

            // ---------------------------------------------------------------- 기본 모양

            // 길 모으기: 곡선은 직접 점으로 나누고, 붙어 있는 같은 점·닫는 점은 뺀 뒤 MoveTo/LineTo 로만 Painter2D 에 넘김
            // (Painter2D 에 아주 짧은 선분·겹친 닫는 점을 주면 판 왼쪽 위 (0,0) 에서 뻗는 조각 삼각형이 생겼음)
            void Begin() { path.Clear(); closed = false; }
            void To(Vector2 v) { if (path.Count == 0 || (path[path.Count - 1] - v).sqrMagnitude > .09f) path.Add(v); }
            void Quad(Vector2 cp, Vector2 to)
            {
                Vector2 from = path.Count > 0 ? path[path.Count - 1] : cp;
                for (int i = 1; i <= 10; i++) { float u = i / 10f, m = 1 - u; To(from * (m * m) + cp * (2 * m * u) + to * (u * u)); }
            }
            void Cubic(Vector2 c1, Vector2 c2, Vector2 to)
            {
                Vector2 from = path.Count > 0 ? path[path.Count - 1] : c1;
                for (int i = 1; i <= 12; i++) { float u = i / 12f, m = 1 - u; To(from * (m * m * m) + c1 * (3 * m * m * u) + c2 * (3 * m * u * u) + to * (u * u * u)); }
            }
            void Close()
            {
                closed = true;
                while (path.Count > 2 && (path[path.Count - 1] - path[0]).sqrMagnitude <= .09f) path.RemoveAt(path.Count - 1);
            }
            bool Emit(bool fill)
            {
                if (path.Count < (fill ? 3 : 2)) return false;
                p.BeginPath();
                p.MoveTo(path[0]);
                for (int i = 1; i < path.Count; i++) p.LineTo(path[i]);
                if (closed) p.ClosePath();
                return true;
            }
            // 넓이가 거의 0 인(한 줄로 눌린) 모양은 칠하지 않음
            float Area() { float a = 0; for (int i = 0, j = path.Count - 1; i < path.Count; j = i++) a += path[j].x * path[i].y - path[i].x * path[j].y; return Mathf.Abs(a) * .5f; }
            void FillP(Color c) { if (c.a <= .003f || !closed || path.Count < 3 || Area() < 1.5f || !Emit(true)) return; p.fillColor = c; p.Fill(); }
            void StrokeP(Color c, float w) { if (c.a <= .003f || w <= 0 || !Emit(false)) return; p.strokeColor = c; p.lineWidth = w; p.Stroke(); }

            void Circle(Vector2 c, float rad, Color fill, Color stroke = default, float w = 0)
            {
                Begin();
                if (rad < .8f) return;
                int n = Mathf.Clamp(Mathf.RoundToInt(rad * 1.2f), 8, 28);
                for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; To(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad); }
                Close();
                if (fill.a > 0) { FillP(fill); }
                if (w > 0) { StrokeP(stroke, w); }
            }

            void Ellipse(Vector2 c, float rx, float ry, Color fill, Color stroke = default, float w = 0)
            {
                Begin();
                if (rx < .8f || ry < .8f) return;
                int n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(rx, ry) * 1.2f), 8, 28);
                for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; To(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)); }
                Close();
                if (fill.a > 0) { FillP(fill); }
                if (w > 0) { StrokeP(stroke, w); }
            }

            void Line(Vector2 a, Vector2 b, Color c, float w)
            {
                Begin(); To(a); To(b); StrokeP(c, w);
            }

            void Poly(List<Vector2> q, bool close, Color fill, Color stroke = default, float w = 0)
            {
                if (q.Count < 2) return;
                Begin(); To(q[0]);
                for (int i = 1; i < q.Count; i++) To(q[i]);
                if (close) Close();
                if (close && fill.a > 0) { FillP(fill); }
                if (w > 0) { StrokeP(stroke, w); }
            }

            void Heart(Vector2 c, float s, float rot, Color fill, Color stroke = default, float w = 0)
            {
                Vector2 P(float x, float y) => c + Rot(new Vector2(x, y) * s, rot);
                Begin();
                To(P(0, .42f));
                Cubic(P(-.62f, 0), P(-.52f, -.58f), P(0, -.24f));
                Cubic(P(.52f, -.58f), P(.62f, 0), P(0, .42f));
                Close();
                if (fill.a > 0) { FillP(fill); }
                if (w > 0) { StrokeP(stroke, w); }
            }

            // 네 갈래 반짝임
            void Twinkle(Vector2 c, float s, Color col)
            {
                if (s <= .5f) return;
                Begin();
                To(c + new Vector2(0, -s));
                Quad(c, c + new Vector2(s, 0));
                Quad(c, c + new Vector2(0, s));
                Quad(c, c + new Vector2(-s, 0));
                Quad(c, c + new Vector2(0, -s));
                Close();
                FillP(col);
            }

            // ---------------------------------------------------------------- 분노

            public void Wrath()
            {
                Color ember = new Color(1f, .45f, .12f), core = new Color(1f, .82f, .3f), char_ = new Color(.18f, .06f, .04f);
                // 그을린 모서리
                for (int k = 0; k < 4; k++)
                {
                    Vector2 corner = new Vector2(k % 2 == 0 ? r.xMin + 26 : r.xMax - 26, k < 2 ? r.yMin + 20 : r.yMax - 20);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 o = new Vector2((Hash(k * 9 + i) - .5f) * 40, (Hash(k * 9 + i + 50) - .5f) * 22);
                        Circle(corner + o, 10 + 12 * Hash(k * 9 + i + 90), A(char_, .16f));
                    }
                }
                // 아래 가장자리 불꽃: 양옆에서 높고 가운데로 갈수록 낮아짐
                float baseY = r.yMax - 16;
                int n = Mathf.Max(8, Mathf.RoundToInt((r.width - 60) / 26));
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i <= n; i++)
                    {
                        float x = Mathf.Lerp(r.xMin + 30, r.xMax - 30, (float)i / n);
                        float edge = Mathf.Abs(x - r.center.x) / (r.width * .5f);
                        float hgt = (8 + 46 * edge * edge) * (.75f + .25f * Mathf.Sin(t * 9 + i * 1.7f)) * In(.1f + .02f * i);
                        if (layer == 1) hgt *= .55f;
                        float sway = Mathf.Sin(t * 6 + i * 2.3f) * 5;
                        float half = layer == 0 ? 13 : 8;
                        Begin();
                        To(new Vector2(x - half, baseY));
                        Quad(new Vector2(x - half * .6f, baseY - hgt * .6f), new Vector2(x + sway, baseY - hgt));
                        Quad(new Vector2(x + half * .6f, baseY - hgt * .6f), new Vector2(x + half, baseY));
                        Close();
                        FillP(layer == 0 ? A(ember, .22f + .28f * edge) : A(core, .2f + .3f * edge));
                    }
                // 양옆 큰 불꽃
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? L : R;
                    float hgt = (r.height * .62f) * (.9f + .1f * Mathf.Sin(t * 7 + side)) * In(.05f);
                    float sway = Mathf.Sin(t * 4.5f + side * 2) * 7;
                    for (int layer = 0; layer < 3; layer++)
                    {
                        float k = 1 - layer * .3f;
                        float w = 26 * k;
                        Begin();
                        To(new Vector2(x - w, baseY));
                        Cubic(new Vector2(x - w * 1.1f, baseY - hgt * .5f * k), new Vector2(x - w * .2f + sway * .5f, baseY - hgt * .7f * k), new Vector2(x + sway, baseY - hgt * k));
                        Cubic(new Vector2(x + w * .3f + sway * .5f, baseY - hgt * .6f * k), new Vector2(x + w * 1.1f, baseY - hgt * .4f * k), new Vector2(x + w, baseY));
                        Close();
                        FillP(layer == 0 ? A(Color.Lerp(col, Color.black, .2f), .75f) : layer == 1 ? A(ember, .85f) : A(core, .9f));
                    }
                }
                // 떠오르는 불티
                for (int i = 0; i < 14; i++)
                {
                    float u = (t * .45f + Hash(i)) % 1;
                    float x = (i % 2 == 0 ? L : R) + (Hash(i + 20) - .5f) * 70 + Mathf.Sin(t * 3 + i) * 6;
                    float y = r.yMax - 20 - u * (r.height + 20);
                    Circle(new Vector2(x, y), 1.6f + 1.6f * Hash(i + 40), A(core, (1 - u) * .9f * In(.2f)));
                }
            }

            // ---------------------------------------------------------------- 나태

            public void Sloth()
            {
                Color moon = new Color(.98f, .93f, .7f), web = Color.Lerp(col, Color.white, .55f);
                // 왼쪽 위 거미줄
                Vector2 o = new Vector2(r.xMin + 16, r.yMin + 12);
                float len = 78;
                for (int i = 0; i <= 4; i++)
                {
                    float a = Mathf.Lerp(.05f, Mathf.PI / 2 - .05f, i / 4f);
                    Line(o, o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len, A(web, .7f), 1.2f);
                }
                for (int ring = 1; ring <= 3; ring++)
                {
                    pts.Clear();
                    float rr = len * ring / 3.4f;
                    for (int i = 0; i <= 4; i++)
                    {
                        float a = Mathf.Lerp(.05f, Mathf.PI / 2 - .05f, i / 4f);
                        Vector2 q = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                        if (i > 0) { float am = Mathf.Lerp(.05f, Mathf.PI / 2 - .05f, (i - .5f) / 4f); pts.Add(o + new Vector2(Mathf.Cos(am), Mathf.Sin(am)) * rr * .86f); }
                        pts.Add(q);
                    }
                    Poly(pts, false, default, A(web, .65f), 1.1f);
                }
                // 왼쪽 초승달 (두 원 사이 영역을 점으로 이어 그림)
                Vector2 c = new Vector2(L, Mid + 4 + Mathf.Sin(t * 1.3f) * 3);
                float R1 = 30, R2 = 26;
                Vector2 dir = Rot(new Vector2(1, -.35f).normalized, 0);
                float dd = 15;
                float ix = (dd * dd + R1 * R1 - R2 * R2) / (2 * dd), iy = Mathf.Sqrt(Mathf.Max(0, R1 * R1 - ix * ix));
                float th1 = Mathf.Atan2(iy, ix), th2 = Mathf.Atan2(iy, ix - dd);
                float baseRot = Mathf.Atan2(dir.y, dir.x);
                pts.Clear();
                for (int i = 0; i <= 24; i++) { float a = Mathf.Lerp(th1, Mathf.PI * 2 - th1, i / 24f); pts.Add(c + Rot(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R1, baseRot)); }
                for (int i = 0; i <= 24; i++) { float a = Mathf.Lerp(Mathf.PI * 2 - th2, th2, i / 24f); pts.Add(c + Rot(new Vector2(dd, 0) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R2, baseRot)); }
                Circle(c, 44, A(moon, .12f));
                Poly(pts, true, A(moon, .95f), A(Color.Lerp(col, Color.black, .4f), .7f), 1.6f);
                // 잔별
                for (int i = 0; i < 5; i++)
                {
                    Vector2 q = new Vector2(L + (Hash(i + 3) - .3f) * 70, r.yMin + 24 + Hash(i + 13) * (r.height - 48));
                    Twinkle(q, (3 + 3 * Hash(i + 23)) * (.6f + .4f * Mathf.Sin(t * 2 + i * 1.9f)), A(moon, .85f));
                }
                // 오른쪽 떠오르는 Z (작은 것부터 커지며 위로)
                for (int i = 0; i < 3; i++)
                {
                    float u = (t * .32f + i / 3f) % 1;
                    float s = 9 + 14 * u;
                    Vector2 z = new Vector2(R - 14 + u * 26 + Mathf.Sin(t * 2 + i) * 3, r.yMax - 28 - u * (r.height - 50));
                    float a = Mathf.Sin(u * Mathf.PI) * In(.15f);
                    pts.Clear();
                    pts.Add(z + new Vector2(-s * .5f, -s * .5f)); pts.Add(z + new Vector2(s * .5f, -s * .5f));
                    pts.Add(z + new Vector2(-s * .5f, s * .5f)); pts.Add(z + new Vector2(s * .5f, s * .5f));
                    Poly(pts, false, default, A(ink, a * .85f), 2.2f + s * .08f);
                }
            }

            // ---------------------------------------------------------------- 교만

            public void Pride()
            {
                Color gold = new Color(.95f, .76f, .3f), goldDark = new Color(.45f, .3f, .08f), leaf = Color.Lerp(new Color(.55f, .5f, .18f), col, .25f);
                // 금빛 안쪽 테 (두 줄)
                float k = In(0);
                Rect inner = new Rect(r.xMin + 26, r.yMin + 18, r.width - 52, r.height - 36);
                pts.Clear(); pts.Add(inner.min); pts.Add(new Vector2(inner.xMax, inner.yMin)); pts.Add(inner.max); pts.Add(new Vector2(inner.xMin, inner.yMax));
                Poly(pts, true, default, A(goldDark, .45f * k), 1.6f);
                inner = new Rect(inner.xMin + 5, inner.yMin + 5, inner.width - 10, inner.height - 10);
                pts.Clear(); pts.Add(inner.min); pts.Add(new Vector2(inner.xMax, inner.yMin)); pts.Add(inner.max); pts.Add(new Vector2(inner.xMin, inner.yMax));
                Poly(pts, true, default, A(gold, .6f * k), 1.2f);
                // 양옆 월계수: 아래에서 위로 휘는 줄기 + 양쪽 잎
                for (int side = 0; side < 2; side++)
                {
                    float sx = side == 0 ? 1 : -1;
                    float x0 = side == 0 ? L + 6 : R - 6;
                    pts.Clear();
                    for (int i = 0; i <= 12; i++)
                    {
                        float u = i / 12f;
                        pts.Add(new Vector2(x0 - sx * Mathf.Sin(u * Mathf.PI) * 16, r.yMax - 26 - u * (r.height - 52)));
                    }
                    Poly(pts, false, default, A(goldDark, .8f), 2f);
                    for (int i = 1; i < 12; i++)
                    {
                        if (In(.05f * i) <= 0) continue;
                        Vector2 a = pts[i], b = pts[i + 1];
                        Vector2 tan = (b - a).normalized;
                        for (int lr = -1; lr <= 1; lr += 2)
                        {
                            float ang = Mathf.Atan2(tan.y, tan.x) + lr * .75f;
                            Vector2 dirL = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                            Vector2 tip = a + dirL * 15 * In(.05f * i);
                            Vector2 nrm = new Vector2(-dirL.y, dirL.x) * 4.5f;
                            Begin(); To(a);
                            Quad((a + tip) * .5f + nrm, tip);
                            Quad((a + tip) * .5f - nrm, a);
                            Close();
                            FillP(A(lr < 0 ? leaf : Color.Lerp(leaf, gold, .45f), .9f));
                        }
                    }
                }
                // 위 가운데 왕관 (종이 밖으로 솟음)
                float bob = Mathf.Sin(t * 2) * 2;
                float s = 1 * Mathf.Lerp(.3f, 1, k);
                Vector2 c = new Vector2(r.center.x, r.yMin + 4 + bob);
                Vector2 P(float x, float y) => c + new Vector2(x, y) * s;
                Circle(P(0, -14), 46 * s, A(gold, .18f));
                pts.Clear();
                pts.Add(P(-38, 6)); pts.Add(P(-42, -22)); pts.Add(P(-22, -8)); pts.Add(P(-12, -32)); pts.Add(P(0, -12));
                pts.Add(P(12, -32)); pts.Add(P(22, -8)); pts.Add(P(42, -22)); pts.Add(P(38, 6));
                Poly(pts, true, gold, goldDark, 2.2f);
                pts.Clear(); pts.Add(P(-38, 0)); pts.Add(P(38, 0)); pts.Add(P(38, 8)); pts.Add(P(-38, 8));
                Poly(pts, true, Color.Lerp(gold, goldDark, .25f), goldDark, 2f);
                Circle(P(-42, -24), 3.6f * s, new Color(.95f, .92f, .8f), goldDark, 1.2f);
                Circle(P(42, -24), 3.6f * s, new Color(.95f, .92f, .8f), goldDark, 1.2f);
                Circle(P(-12, -34), 3.6f * s, new Color(.95f, .92f, .8f), goldDark, 1.2f);
                Circle(P(12, -34), 3.6f * s, new Color(.95f, .92f, .8f), goldDark, 1.2f);
                Circle(P(0, 4), 4.2f * s, new Color(.75f, .12f, .2f), goldDark, 1.2f);
                Circle(P(-22, 4), 3.2f * s, new Color(.2f, .35f, .75f), goldDark, 1.2f);
                Circle(P(22, 4), 3.2f * s, new Color(.2f, .35f, .75f), goldDark, 1.2f);
                float glint = (t * .6f) % 1;
                Twinkle(P(-30 + glint * 60, -16), 7 * Mathf.Sin(glint * Mathf.PI), new Color(1, 1, .9f, .95f));
            }

            // ---------------------------------------------------------------- 탐욕

            void Coin(Vector2 c, float rad, float tilt, float spin)
            {
                Color gold = new Color(.97f, .78f, .25f), dark = new Color(.55f, .36f, .05f);
                float rx = rad * Mathf.Max(.15f, Mathf.Abs(Mathf.Cos(spin))), ry = rad * tilt;
                Ellipse(c + new Vector2(0, ry * .25f), rx, ry, dark);
                Ellipse(c, rx, ry, gold, dark, 1.6f);
                Ellipse(c, rx * .66f, ry * .66f, default, A(dark, .6f), 1.2f);
                Ellipse(c + new Vector2(-rx * .3f, -ry * .35f), rx * .22f, ry * .14f, new Color(1, .97f, .8f, .8f));
            }

            void Stack(float x, float bottom, int count, float rad)
            {
                Color gold = new Color(.97f, .78f, .25f), dark = new Color(.55f, .36f, .05f);
                for (int i = 0; i < count; i++)
                {
                    if (In(.06f * i) <= 0) break;
                    float y = bottom - i * 7 - (1 - In(.06f * i)) * 20;
                    float ox = (Hash(i + (int)x) - .5f) * 6;
                    Vector2 c = new Vector2(x + ox, y);
                    pts.Clear();
                    pts.Add(c + new Vector2(-rad, 0)); pts.Add(c + new Vector2(-rad, 6)); pts.Add(c + new Vector2(rad, 6)); pts.Add(c + new Vector2(rad, 0));
                    Poly(pts, true, Color.Lerp(gold, dark, .45f));
                    Ellipse(c + new Vector2(0, 6), rad, rad * .36f, Color.Lerp(gold, dark, .45f), dark, 1.4f);
                    Ellipse(c, rad, rad * .36f, gold, dark, 1.4f);
                    Ellipse(c, rad * .62f, rad * .22f, default, A(dark, .5f), 1);
                }
            }

            public void Greed()
            {
                Stack(L - 10, r.yMax - 30, 6, 20);
                Stack(L + 22, r.yMax - 26, 3, 16);
                Stack(R + 8, r.yMax - 30, 5, 20);
                // 돌며 반짝이는 금화 하나씩
                Coin(new Vector2(L + 6, r.yMin + 40 + Mathf.Sin(t * 2) * 3), 16, 1, t * 2.4f);
                Coin(new Vector2(R - 8, r.yMin + 44 + Mathf.Sin(t * 2 + 1) * 3), 14, 1, t * 2.4f + 1.3f);
                // 모서리 흩어진 금화
                for (int i = 0; i < 6; i++)
                {
                    float x = i < 3 ? r.xMin + 110 + i * 34 : r.xMax - 110 - (i - 3) * 34;
                    float y = r.yMax - 20 - Hash(i + 5) * 6;
                    Coin(new Vector2(x, y), 9 + 3 * Hash(i), .42f, 0);
                }
                // 반짝임
                for (int i = 0; i < 6; i++)
                {
                    float ph = (t * .9f + Hash(i + 61)) % 1;
                    Vector2 q = new Vector2(i % 2 == 0 ? L + (Hash(i + 71) - .5f) * 70 : R + (Hash(i + 71) - .5f) * 70, r.yMin + 26 + Hash(i + 81) * (r.height - 52));
                    Twinkle(q, 8 * Mathf.Sin(ph * Mathf.PI), new Color(1, .97f, .78f, .95f));
                }
            }

            // ---------------------------------------------------------------- 식탐

            public void Gluttony()
            {
                Color sauce = Color.Lerp(col, Color.black, .35f), shine = Color.Lerp(col, Color.white, .5f);
                // 위 가장자리 물결 띠 + 흘러내리는 방울
                float top = r.yMin + 14;
                pts.Clear();
                pts.Add(new Vector2(r.xMin + 24, top - 4));
                for (int i = 0; i <= 40; i++)
                {
                    float x = Mathf.Lerp(r.xMin + 24, r.xMax - 24, i / 40f);
                    pts.Add(new Vector2(x, top + 4 + Mathf.Sin(i * 1.3f) * 2.5f));
                }
                pts.Add(new Vector2(r.xMax - 24, top - 4));
                Poly(pts, true, A(sauce, .85f));
                int drips = Mathf.Max(6, Mathf.RoundToInt(r.width / 70));
                for (int i = 0; i < drips; i++)
                {
                    float x = Mathf.Lerp(r.xMin + 40, r.xMax - 40, (i + .3f * Hash(i)) / drips);
                    float edge = Mathf.Abs(x - r.center.x) / (r.width * .5f);
                    float len = (6 + (edge > .55f ? 34 : 10) * Hash(i + 7)) * In(.1f + .05f * i) + Mathf.Sin(t * 1.6f + i) * 1.5f;
                    float w = 4 + 3 * Hash(i + 17);
                    float y0 = top + 3;
                    Begin();
                    To(new Vector2(x - w, y0));
                    To(new Vector2(x - w * .8f, y0 + len));
                    Cubic(new Vector2(x - w * .8f, y0 + len + w * 1.6f), new Vector2(x + w * .8f, y0 + len + w * 1.6f), new Vector2(x + w * .8f, y0 + len));
                    To(new Vector2(x + w, y0));
                    Close();
                    FillP(A(sauce, .85f));
                    Circle(new Vector2(x - w * .3f, y0 + len + w * .3f), w * .25f, A(shine, .7f));
                    // 떨어지는 방울
                    float u = (t * .5f + Hash(i + 27)) % 1;
                    if (edge > .55f) Circle(new Vector2(x, y0 + len + w + u * 50), w * .45f * (1 - u), A(sauce, .8f * (1 - u)));
                }
                // 포크 (왼쪽, 살짝 기울임)
                Color metal = new Color(.82f, .8f, .78f), metalDark = new Color(.35f, .3f, .3f);
                float rotF = -.25f + Mathf.Sin(t * 1.5f) * .04f;
                Vector2 cf = new Vector2(L, Mid + 10);
                Vector2 F(float x, float y) => cf + Rot(new Vector2(x, y), rotF);
                pts.Clear(); pts.Add(F(-4, -6)); pts.Add(F(4, -6)); pts.Add(F(5, 44)); pts.Add(F(-5, 44));
                Poly(pts, true, metal, metalDark, 1.6f);
                pts.Clear(); pts.Add(F(-12, -40)); pts.Add(F(-12, -18)); pts.Add(F(-6, -6)); pts.Add(F(6, -6)); pts.Add(F(12, -18)); pts.Add(F(12, -40));
                pts.Add(F(9, -40)); pts.Add(F(9, -20)); pts.Add(F(5, -20)); pts.Add(F(5, -40)); pts.Add(F(1.5f, -40)); pts.Add(F(1.5f, -20)); pts.Add(F(-1.5f, -20)); pts.Add(F(-1.5f, -40));
                pts.Add(F(-5, -40)); pts.Add(F(-5, -20)); pts.Add(F(-9, -20)); pts.Add(F(-9, -40));
                Poly(pts, true, metal, metalDark, 1.4f);
                // 숟가락 (오른쪽)
                float rotS = .25f - Mathf.Sin(t * 1.5f) * .04f;
                Vector2 cs = new Vector2(R, Mid + 10);
                Vector2 S(float x, float y) => cs + Rot(new Vector2(x, y), rotS);
                pts.Clear(); pts.Add(S(-3.5f, -10)); pts.Add(S(3.5f, -10)); pts.Add(S(5, 44)); pts.Add(S(-5, 44));
                Poly(pts, true, metal, metalDark, 1.6f);
                pts.Clear();
                for (int i = 0; i <= 24; i++) { float a = i * Mathf.PI * 2 / 24; pts.Add(S(Mathf.Cos(a) * 13, -26 + Mathf.Sin(a) * 18)); }
                Poly(pts, true, metal, metalDark, 1.6f);
                pts.Clear();
                for (int i = 0; i <= 24; i++) { float a = i * Mathf.PI * 2 / 24; pts.Add(S(Mathf.Cos(a) * 8, -26 + Mathf.Sin(a) * 12)); }
                Poly(pts, true, A(sauce, .8f));
                // 아래 부스러기
                for (int i = 0; i < 18; i++)
                {
                    float x = Mathf.Lerp(r.xMin + 30, r.xMax - 30, Hash(i + 101));
                    float y = r.yMax - 16 - Hash(i + 111) * 10;
                    float s = 2 + 3 * Hash(i + 121);
                    pts.Clear();
                    for (int j = 0; j < 5; j++) { float a = j * Mathf.PI * 2 / 5 + i; pts.Add(new Vector2(x, y) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * (.7f + .5f * Hash(i * 5 + j))); }
                    Poly(pts, true, A(new Color(.62f, .42f, .2f), .7f * In(.2f)));
                }
            }

            // ---------------------------------------------------------------- 색욕

            public void Lust()
            {
                Color pink = new Color(1f, .45f, .66f), blush = new Color(1f, .78f, .86f), wine = Color.Lerp(col, Color.black, .45f);
                // 아래 가장자리 작은 하트 줄 (바늘땀처럼)
                int n = Mathf.Max(8, Mathf.RoundToInt((r.width - 80) / 30));
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(r.xMin + 40, r.xMax - 40, (float)i / n);
                    if (In(.03f * i) <= 0) continue;
                    Heart(new Vector2(x, r.yMax - 18), 9 * In(.03f * i), (i % 2 == 0 ? -.2f : .2f), A(i % 2 == 0 ? pink : wine, .6f));
                }
                // 위 모서리 작은 하트
                Heart(new Vector2(r.xMin + 120, r.yMin + 26), 12, -.4f, A(pink, .55f));
                Heart(new Vector2(r.xMax - 120, r.yMin + 26), 12, .4f, A(pink, .55f));
                // 양옆 뛰는 큰 하트 + 뒤 작은 하트
                float beat = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 5)), 6);
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? L : R;
                    float sx = side == 0 ? 1 : -1;
                    float k = Mathf.Lerp(.2f, 1, In(.05f));
                    Heart(new Vector2(x - sx * 20, Mid - 22), 26 * k, -sx * .35f, A(blush, .95f), A(wine, .5f), 1.4f);
                    Vector2 big = new Vector2(x + sx * 4, Mid + 10);
                    Circle(big, 40 * (1 + .1f * beat), A(pink, .14f + .12f * beat));
                    Heart(big, 56 * k * (1 + .12f * beat), sx * .12f, pink, wine, 2.2f);
                    Ellipse(big + new Vector2(-12, -8) * k, 6 * k, 3.5f * k, A(Color.white, .7f));
                }
                // 떠오르는 하트
                for (int i = 0; i < 8; i++)
                {
                    float u = (t * .35f + Hash(i + 3)) % 1;
                    float x = (i % 2 == 0 ? L : R) + (Hash(i + 9) - .5f) * 60 + Mathf.Sin(t * 2.2f + i) * 8;
                    float y = r.yMax - 24 - u * (r.height + 10);
                    Heart(new Vector2(x, y), (7 + 6 * Hash(i + 19)) * Mathf.Sin(u * Mathf.PI), Mathf.Sin(t * 2 + i) * .3f, A(i % 3 == 0 ? blush : pink, .85f * In(.2f)));
                }
            }

            // ---------------------------------------------------------------- 질투

            void Eye(Vector2 c, float w, float look, float open, Color iris)
            {
                Color white = new Color(.96f, .95f, .86f), line = Color.Lerp(col, Color.black, .65f);
                float h = w * .42f * open;
                if (open < .12f) { Line(c - new Vector2(w * .5f, 0), c + new Vector2(w * .5f, 0), line, 2.4f); return; }
                Begin();
                To(c - new Vector2(w * .5f, 0));
                Quad(c - new Vector2(0, h * 1.25f), c + new Vector2(w * .5f, 0));
                Quad(c + new Vector2(0, h * 1.25f), c - new Vector2(w * .5f, 0));
                Close();
                FillP(white);
                Vector2 ic = c + new Vector2(look * w * .2f, 0);
                float ir = Mathf.Min(w * .2f, h * .95f);
                Circle(ic, ir, iris);
                Circle(ic, ir * .48f, new Color(.08f, .1f, .06f));
                Circle(ic + new Vector2(-ir * .35f, -ir * .35f), ir * .2f, new Color(1, 1, 1, .85f));
                Begin();
                To(c - new Vector2(w * .5f, 0));
                Quad(c - new Vector2(0, h * 1.25f), c + new Vector2(w * .5f, 0));
                Quad(c + new Vector2(0, h * 1.25f), c - new Vector2(w * .5f, 0));
                Close();
                StrokeP(line, 2.2f);
                // 속눈썹
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 a = c + new Vector2(i * w * .22f, -h * .95f);
                    Line(a, a + new Vector2(i * 4, -7 * open), line, 1.6f);
                }
            }

            void Vine(float y, float phase, Color stem, Color thorn, Color leaf)
            {
                pts.Clear();
                int n = 60;
                float x0 = r.xMin + 28, x1 = r.xMax - 28;
                float grow = In(.05f);
                int upto = Mathf.RoundToInt(n * grow);
                for (int i = 0; i <= upto; i++)
                {
                    float x = Mathf.Lerp(x0, x1, (float)i / n);
                    pts.Add(new Vector2(x, y + Mathf.Sin(i * .45f + phase) * 4));
                }
                Poly(pts, false, default, stem, 3f);
                for (int i = 2; i < upto; i += 3)
                {
                    Vector2 a = pts[i], b = pts[i + 1];
                    Vector2 tan = (b - a).normalized, nrm = new Vector2(-tan.y, tan.x) * (i % 2 == 0 ? 1 : -1);
                    var tri = new List<Vector2> { a - tan * 3.5f, a + tan * 3.5f, a + nrm * 9 + tan * 2 };
                    Poly(tri, true, thorn);
                    if (i % 9 == 0)
                    {
                        Vector2 tip = a - nrm * 12 + tan * 6, mid = (a + tip) * .5f, sd = new Vector2(-(tip - a).y, (tip - a).x).normalized * 3.5f;
                        Begin(); To(a); Quad(mid + sd, tip); Quad(mid - sd, a); Close();
                        FillP(leaf);
                    }
                }
            }

            public void Envy()
            {
                Color stem = Color.Lerp(col, Color.black, .62f), thorn = Color.Lerp(col, Color.black, .72f), leaf = A(Color.Lerp(col, new Color(.4f, .75f, .25f), .5f), .85f);
                Vine(r.yMin + 16, 0, stem, thorn, leaf);
                Vine(r.yMax - 16, 1.7f, stem, thorn, leaf);
                Color iris = Color.Lerp(col, new Color(.35f, .85f, .2f), .55f);
                // 두리번: 천천히 좌우로, 가끔 깜빡임
                for (int i = 0; i < 4; i++)
                {
                    Vector2 c;
                    float w;
                    switch (i)
                    {
                        case 0: c = new Vector2(L, Mid + 2); w = 64; break;
                        case 1: c = new Vector2(R, Mid + 2); w = 64; break;
                        case 2: c = new Vector2(L + 26, r.yMin + 40); w = 30; break;
                        default: c = new Vector2(R - 26, r.yMax - 42); w = 30; break;
                    }
                    float look = Mathf.Clamp(Mathf.Sin(t * .9f + i * 1.3f) * 1.6f, -1, 1);
                    float blink = (t * .5f + Hash(i + 4)) % 1;
                    float open = blink > .94f ? Mathf.Abs(blink - .97f) / .03f : 1;
                    open *= In(.1f + .08f * i);
                    Circle(c, w * .55f, A(iris, .1f));
                    Eye(c, w, look, open, iris);
                }
            }
        }
    }
}
