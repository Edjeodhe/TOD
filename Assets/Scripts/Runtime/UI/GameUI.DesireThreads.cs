// 29차-desire-signal: 욕망이 높을 때 화면 가장자리 붉은 실 (사용자가 고름 12-02: "욕망 50% 기준으로 10% 씩 커질 때마다
// 실이 추가로 생기고 80% 에 갑자기 확 많아지게"). Main.uxml desire-threads 판(HUD 뒤)에 Painter2D 로 그린다.
//   개수 = threadFrom(50%)부터 threadStep(10%)마다 threadPerStep 개씩, threadBurstFrom(80%)에서 threadBurst 개가 한꺼번에.
//   새 실은 가장자리에서 자라 들어오고(80% 한꺼번에는 두 배 빠르게, 하나씩 조금씩 늦게), 욕망이 내려가면 거둬짐.
//   모양: 가장자리 두 점 사이에 늘어진 고리 · 가장자리에서 안쪽으로 늘어진 가닥 · (80% 부터) 모서리를 건너는 실.
//   박동(GameController.DesireSignal.cs)마다 실이 가장자리 쪽으로 움찔 당겨짐. 실이 들어온 자리에는 바늘땀 ×.
// Painter2D 는 MoveTo/LineTo 선 긋기만 씀 (작은 원 · 곡선 그대로 넘기면 조각 삼각형이 생겼던 일, GameUI.UnlockPaper.cs 참고).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class GameUI
    {
        VisualElement threadLayer;
        float[] threadGrow = new float[0];
        int threadCount;
        float threadIntensity, threadPulse;
        readonly List<Vector2> threadPts = new();

        // GameController 가 매 프레임. fraction = 욕망 비율, live = 전투 중(멈춤이면 늘거나 줄지 않음), sinceBeat = 마지막 박동 뒤 초
        public void TickDesireThreads(float fraction, bool live, float sinceBeat)
        {
            if (threadLayer == null)
            {
                threadLayer = root.Q("desire-threads");
                if (threadLayer == null) return;
                threadLayer.generateVisualContent += DrawDesireThreads;
            }
            DesireConfig d = db.desire;
            int max = Mathf.Max(0, d.threadMax);
            if (threadGrow.Length != max) threadGrow = new float[max];
            bool shown = hud != null && !hud.ClassListContains("hidden");
            int target = shown ? Mathf.Min(max, ThreadCount(d, fraction)) : 0;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            float grow = d.threadGrowTime > 0 ? 1 / d.threadGrowTime : 10;
            int stepped = ThreadCount(d, Mathf.Min(fraction, d.threadBurstFrom - .0001f));   // 80% 직전까지의 수 = 이보다 뒤는 한꺼번에 생긴 실
            if (live || !shown)
            {
                for (int i = 0; i < max; i++)
                {
                    bool on = i < target;
                    if (on && threadGrow[i] <= 0 && i >= threadCount) threadGrow[i] = -.035f * (i - threadCount);   // 한꺼번에 생길 때 하나씩 조금 늦게
                    bool burst = i >= stepped;
                    threadGrow[i] = on ? Mathf.Min(1, threadGrow[i] + dt * grow * (burst ? 2 : 1)) : Mathf.Max(0, threadGrow[i] - dt * grow * 2);
                }
                threadCount = target;
            }
            threadIntensity = Mathf.Lerp(.7f, 1, Mathf.Clamp01((fraction - d.threadFrom) / Mathf.Max(.01f, 1 - d.threadFrom)));
            threadPulse = Mathf.Pow(Mathf.Clamp01(1 - sinceBeat / .28f), 2);
            bool any = false;
            for (int i = 0; i < max && !any; i++) any = threadGrow[i] > 0;
            if (any || threadLayer.userData != null) threadLayer.MarkDirtyRepaint();
            threadLayer.userData = any ? this : null;   // 다 거둬진 뒤 한 번 더 그려 지움
        }

        static int ThreadCount(DesireConfig d, float fraction)
        {
            if (d.threadStep <= 0 || fraction < d.threadFrom) return 0;
            int steps = Mathf.FloorToInt((fraction - d.threadFrom) / d.threadStep + 1e-4f) + 1;
            return d.threadPerStep * steps + (fraction >= d.threadBurstFrom ? d.threadBurst : 0);
        }

        static float ThreadHash(int i, int k) { float x = Mathf.Sin(i * 127.1f + k * 311.7f + 74.7f) * 43758.55f; return x - Mathf.Floor(x); }

        void DrawDesireThreads(MeshGenerationContext ctx)
        {
            Rect r = threadLayer.contentRect;
            if (r.width < 10 || threadGrow.Length == 0) return;
            DesireConfig d = db.desire;
            Painter2D p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            float t = Time.unscaledTime;
            float w = Mathf.Max(1, d.threadWidth);
            Color main = d.threadColor, shade = d.threadShade;
            Color light = Color.Lerp(main, Color.white, .45f);
            int stepped = ThreadCount(d, d.threadBurstFrom - .0001f);
            for (int i = 0; i < threadGrow.Length; i++)
            {
                float g = threadGrow[i];
                if (g <= 0) continue;
                BuildThread(i, i >= stepped, r, d.threadReach, t, threadPts, out Vector2 anchorA, out Vector2 anchorB, out bool loop);
                int n = Mathf.Max(2, Mathf.CeilToInt(threadPts.Count * Mathf.Clamp01(g)));
                float a = threadIntensity * Mathf.Clamp01(g * 3) * main.a;
                Stroke(p, threadPts, n, w + 2.6f, A(shade, a * .9f));
                Stroke(p, threadPts, n, w, A(main, a));
                Stroke(p, threadPts, n, Mathf.Max(.8f, w * .33f), A(light, a * .45f));
                Stitch(p, anchorA, w, A(shade, a));
                if (loop && g >= 1) Stitch(p, anchorB, w, A(shade, a));
            }
        }

        static Color A(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        static void Stroke(Painter2D p, List<Vector2> pts, int n, float width, Color c)
        {
            if (c.a <= .003f || n < 2) return;
            p.strokeColor = c; p.lineWidth = width;
            p.BeginPath(); p.MoveTo(pts[0]);
            for (int i = 1; i < n && i < pts.Count; i++) p.LineTo(pts[i]);
            p.Stroke();
        }

        // 실이 들어온 자리 바늘땀 ×
        static void Stitch(Painter2D p, Vector2 at, float w, Color c)
        {
            if (c.a <= .003f) return;
            float s = 3 + w;
            p.strokeColor = c; p.lineWidth = Mathf.Max(1.2f, w * .6f);
            p.BeginPath(); p.MoveTo(at + new Vector2(-s, -s)); p.LineTo(at + new Vector2(s, s)); p.Stroke();
            p.BeginPath(); p.MoveTo(at + new Vector2(s, -s)); p.LineTo(at + new Vector2(-s, s)); p.Stroke();
        }

        // 실 i 의 점들 (가장자리 → 안쪽). 자리 · 모양은 i 로 정해져 늘 같음, 흔들림과 박동만 시간에 따라
        void BuildThread(int i, bool burst, Rect r, float reach, float t, List<Vector2> pts, out Vector2 a, out Vector2 b, out bool loop)
        {
            pts.Clear();
            float pulse = threadPulse;
            float h0 = ThreadHash(i, 0), h1 = ThreadHash(i, 1), h2 = ThreadHash(i, 2), h3 = ThreadHash(i, 3);
            int kind = burst && i % 4 == 0 ? 2 : (h0 < .55f ? 0 : 1);   // 0 늘어진 고리, 1 가닥, 2 모서리 건너기
            loop = kind != 1;
            const int N = 26;
            if (kind == 2)
            {
                // 모서리를 건너는 실: 이웃한 두 변의 점을 잇고 안쪽으로 늘어짐
                int corner = (i / 4) % 4;
                Vector2 c = new Vector2(corner % 2 == 0 ? r.xMin : r.xMax, corner < 2 ? r.yMin : r.yMax);
                Vector2 inX = new Vector2(corner % 2 == 0 ? 1 : -1, 0), inY = new Vector2(0, corner < 2 ? 1 : -1);
                a = c + inX * (60 + 220 * h1) - inY * 3;
                b = c + inY * (50 + 160 * h2) - inX * 3;
                Vector2 ctrl = c + (inX + inY) * (reach * (.35f + .35f * h3)) * (1 - .22f * pulse);
                for (int k = 0; k < N; k++)
                {
                    float u = k / (N - 1f), m = 1 - u;
                    Vector2 q = a * (m * m) + ctrl * (2 * m * u) + b * (u * u);
                    q += (inX + inY).normalized * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(t * .8f + i) * 6;
                    pts.Add(q);
                }
                return;
            }
            // 변 고르기: 처음 실들은 왼쪽 · 오른쪽 · 아래 · 위 차례로 (HUD 가 몰린 위는 나중)
            int edge = i % 4;   // 0 왼 1 오 2 아래 3 위
            bool vertical = edge < 2;
            float len = vertical ? r.height : r.width;
            float along = (Mathf.Repeat(i * .618034f + .13f, 1) * .86f + .07f) * len;
            Vector2 Edge(float s) => edge switch
            {
                0 => new Vector2(r.xMin - 3, r.yMin + s),
                1 => new Vector2(r.xMax + 3, r.yMin + s),
                2 => new Vector2(r.xMin + s, r.yMax + 3),
                _ => new Vector2(r.xMin + s, r.yMin - 3),
            };
            // UI 좌표는 y 아래로: 아래 변의 안쪽 = -y, 위 변의 안쪽 = +y
            Vector2 inward = edge switch { 0 => new Vector2(1, 0), 1 => new Vector2(-1, 0), 2 => new Vector2(0, -1), _ => new Vector2(0, 1) };
            Vector2 side = new Vector2(inward.y, -inward.x);
            float depth = reach * (burst ? .45f + .55f * h2 : .3f + .45f * h2);
            if (kind == 0)
            {
                // 가장자리 두 점 사이에 늘어진 고리
                float span = (120 + 260 * h1) * (burst ? 1.2f : 1);
                a = Edge(along);
                b = Edge(Mathf.Min(len - 10, along + span));
                float sag = depth * .7f * (1 - .25f * pulse) + Mathf.Sin(t * .7f + i * 1.3f) * 6;
                for (int k = 0; k < N; k++)
                {
                    float u = k / (N - 1f);
                    Vector2 q = Vector2.Lerp(a, b, u) + inward * sag * 4 * u * (1 - u);
                    q += inward * Mathf.Sin(u * Mathf.PI * 3 + t * 1.1f + i) * 2.5f * Mathf.Sin(u * Mathf.PI);
                    pts.Add(q);
                }
                return;
            }
            // 가장자리에서 안쪽으로 늘어진 가닥 (끝이 흔들림)
            a = Edge(along);
            b = a;
            float tilt = (h1 - .5f) * .9f;
            Vector2 dir = (inward + side * tilt).normalized;
            float L = depth * (1 - .18f * pulse);
            for (int k = 0; k < N; k++)
            {
                float u = k / (N - 1f);
                float wig = Mathf.Sin(u * Mathf.PI * 1.6f + t * (1.2f + h3) + i * 2.1f) * 14 * u * u;
                pts.Add(a + dir * L * u + side * wig + side * tilt * 20 * u * u);
            }
        }
    }
}
