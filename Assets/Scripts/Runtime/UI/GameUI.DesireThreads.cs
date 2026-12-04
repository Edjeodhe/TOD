// 29차-desire-signal: 욕망이 높을 때 화면 가장자리 붉은 실 (사용자가 고름 12-02: "욕망 50% 기준으로 10% 씩 커질 때마다
// 실이 추가로 생기고 80% 에 갑자기 확 많아지게"). Main.uxml desire-threads 판(HUD 뒤)에 Painter2D 로 그린다.
//   개수 = threadFrom(50%)부터 threadStep(10%)마다 threadPerStep 개씩, threadBurstFrom(80%)에서 threadBurst 개가 한꺼번에.
//   새 실은 이미 있는 실 끝에서 자라 나오고(80% 한꺼번에는 두 배 빠르게, 하나씩 조금씩 늦게), 욕망이 내려가면 거둬짐.
// 29차 다시 (사용자 12-02: "실이 다 따로 놀고 끊겨져 있는 것도 있는데 좀 더 연결되고 꼬여져서 자연스러운 느낌으로"):
//   화면 둘레에 매듭 자리(anchor)를 돌려 두고, 실은 모두 매듭과 매듭 사이에 늘어진다 → 서로 이어진 사슬.
//     1단 = 이웃 매듭 사이 짧은 늘어짐(사슬), 2단 = 매듭 셋을 건너는 실(1단과 엇갈려 얽힘),
//     3단(80% 한꺼번에) = 모서리를 크게 건너는 실 · 길게 늘어진 실 · 깊은 V 고리.
//   켜지는 차례는 왼쪽 가운데 · 오른쪽 가운데 · 아래 가운데에서 둘레를 따라 번져 나감 (HUD 가 몰린 위는 나중).
//   (사용자 12-02 "너무 둥글둥글 → 뾰족하게도"): 실 모양 셋 — 둥근 늘어짐 · V(팽팽히 한 점에서 꺾임) · 가시(옆면이 오목한 뾰족).
//     꺾인 끝에는 실을 걸어 둔 시침핀(threadPinColor). (사용자 "핀 디자인은 괜찮음")
//   (사용자 12-02 "실을 더 얇고 가늘게, 엉킨 느낌을 더"): 실 하나 = 가는 실(threadWidth) 세 가닥이 120° 씩 어긋나 감김.
//     감기는 빠르기 · 반지름이 들쭉날쭉해 군데군데 촘촘히 뭉치고 느슨하게 벌어짐, 10 개 중 4 개쯤은 한 가닥이 작은 고리로 감김.
//   박동(GameController.DesireSignal.cs)마다 실이 가장자리 쪽으로 움찔 당겨짐.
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
        float threadIntensity, threadPulse, threadPainted = -1;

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
            // 다시 그리기는 초당 24번까지 (실 수십 가닥의 선 쪼개기가 무거움). 다 거둬진 뒤 한 번 더 그려 지움
            bool due = Time.unscaledTime - threadPainted >= 1 / 24f;
            if ((any && due) || (!any && threadLayer.userData != null))
            {
                threadLayer.MarkDirtyRepaint();
                threadPainted = Time.unscaledTime;
                threadLayer.userData = any ? this : null;
            }
        }

        static int ThreadCount(DesireConfig d, float fraction)
        {
            if (d.threadStep <= 0 || fraction < d.threadFrom) return 0;
            int steps = Mathf.FloorToInt((fraction - d.threadFrom) / d.threadStep + 1e-4f) + 1;
            return d.threadPerStep * steps + (fraction >= d.threadBurstFrom ? d.threadBurst : 0);
        }

        static float ThreadHash(int i, int k) { float x = Mathf.Sin(i * 127.1f + k * 311.7f + 74.7f) * 43758.55f; return x - Mathf.Floor(x); }

        // ── 실 그물 (판 크기 · 실 수가 바뀔 때만 다시 짬) ──
        struct Cord { public int a, b, shape; public float sag, shift, phase, len, bulge, curl, curlR; }   // shape 0 둥근 늘어짐 · 1 V(팽팽히 꺾임) · 2 가시(옆면이 오목한 뾰족)
        Cord[] cords = new Cord[0];          // 켜지는 차례대로 (threadGrow 와 같은 번호)
        Vector2[] knotPos = new Vector2[0], knotIn = new Vector2[0];
        float[] knotAlpha = new float[0];
        Vector4 cordKey;
        readonly List<Vector2> cordC = new(), cordN = new();
        readonly List<float> cordPhi = new(), cordU = new();
        readonly List<Vector2>[] bundle = { new(), new(), new() };   // 실 하나 = 가는 실 세 가닥
        int cordApex;
        readonly List<(Vector2, Vector2, float)> pins = new();   // SampleCord 가 정한 꺾인 끝 점 번호

        void BuildCords(Rect r, int count, int regular, float reach)
        {
            var key = new Vector4(r.width, r.height, count, regular * 1000 + reach);
            if (key == cordKey && cords.Length == count) return;
            cordKey = key;
            const float inset = 5;
            float x0 = r.xMin + inset, y0 = r.yMin + inset, w = r.width - 2 * inset, h = r.height - 2 * inset;
            float P = 2 * (w + h);
            int M = Mathf.Clamp(Mathf.RoundToInt(P / 140), 12, 90);
            float seg = P / M;
            // 매듭: 둘레를 시계 방향(위 → 오른쪽 → 아래 → 왼쪽)으로 조금씩 흐트러뜨려 놓음
            knotPos = new Vector2[M]; knotIn = new Vector2[M]; knotAlpha = new float[M];
            var knotS = new float[M];
            for (int i = 0; i < M; i++)
            {
                float s = (i + .37f + (ThreadHash(i, 9) - .5f) * .5f) * seg;
                knotS[i] = s;
                if (s < w) { knotPos[i] = new Vector2(x0 + s, y0); knotIn[i] = new Vector2(0, 1); }
                else if ((s -= w) < h) { knotPos[i] = new Vector2(x0 + w, y0 + s); knotIn[i] = new Vector2(-1, 0); }
                else if ((s -= h) < w) { knotPos[i] = new Vector2(x0 + w - s, y0 + h); knotIn[i] = new Vector2(0, -1); }
                else { s -= w; knotPos[i] = new Vector2(x0, y0 + h - Mathf.Min(s, h)); knotIn[i] = new Vector2(1, 0); }
            }
            // 번져 나가는 씨앗: 왼쪽 가운데 · 오른쪽 가운데 · 아래 가운데 → 위 두 모서리는 나중 (값 = 늦춤, 매듭 칸 단위)
            float[] seedS = { 2 * w + 1.5f * h, w + .5f * h, w + h + .5f * w, .12f * w, .88f * w };
            float[] seedLate = { 0, .2f, .45f, 3.2f, 3.6f };
            float Prio(float s)
            {
                float best = 1e9f;
                for (int k = 0; k < seedS.Length; k++)
                {
                    float dd = Mathf.Abs(Mathf.Repeat(s - seedS[k] + P / 2, P) - P / 2) / seg + seedLate[k];
                    if (dd < best) best = dd;
                }
                return best;
            }
            var list = new List<(Cord c, float prio)>();
            float SegMid(int i) => knotS[i] + seg * .5f;
            // 1단: 이웃 매듭 사이 짧은 늘어짐
            int Pick(float hh, float round, float v) => hh < round ? 0 : hh < v ? 1 : 2;
            float Deeper(int shape) => shape == 2 ? 1.5f : shape == 1 ? 1.1f : 1;   // 가시는 가늘어 보여 더 깊게
            for (int i = 0; i < M; i++)
            {
                int sh = Pick(ThreadHash(i, 10), .3f, .75f);
                list.Add((new Cord { a = i, b = (i + 1) % M, shape = sh, sag = (16 + 24 * ThreadHash(i, 1)) * Deeper(sh), shift = (ThreadHash(i, 2) - .5f) * .3f, phase = ThreadHash(i, 3) * 6.28f }, Prio(SegMid(i))));
            }
            // 2단: 매듭 셋을 건너는 실 (1단 위로 엇갈림)
            for (int j = 0; j < M / 3; j++)
            {
                int a = (3 * j - 1 + M) % M;
                float pr = Mathf.Max(Prio(SegMid(a)), Mathf.Max(Prio(SegMid((a + 1) % M)), Prio(SegMid((a + 2) % M)))) + .6f;
                int sh = Pick(ThreadHash(j, 11), .2f, .65f);
                list.Add((new Cord { a = a, b = (a + 3) % M, shape = sh, sag = (48 + 46 * ThreadHash(j, 4)) * Deeper(sh), shift = (ThreadHash(j, 5) - .5f) * .35f, phase = ThreadHash(j, 6) * 6.28f }, pr));
            }
            list.Sort((p, q) => p.prio.CompareTo(q.prio));
            // 3단 (80% 한꺼번에): 모서리 건너기 · 길게 늘어진 실 · 깊은 V
            var deep = new List<Cord>();
            int extra = Mathf.Max(0, count - list.Count);
            float[] cornerS = { 0, w, w + h, 2 * w + h };
            for (int k = 0; k < extra; k++)
            {
                float hA = ThreadHash(k, 7), hB = ThreadHash(k, 8);
                int a, span, sh; float sag;
                switch (k % 3)
                {
                    case 0:
                        int ic = Mathf.RoundToInt(Mathf.Repeat(cornerS[(k / 3) % 4] - .37f * seg, P) / seg) % M;
                        int off = 2 + (k / 12) % 2;
                        a = (ic - off + M) % M; span = off * 2 + (hA < .5f ? 0 : 1);
                        sag = reach * (.5f + .3f * hB); sh = hA < .5f ? 0 : 1; break;
                    case 1:
                        a = Mathf.FloorToInt(hA * M) % M; span = 5;
                        sag = reach * (.55f + .3f * hB); sh = 1; break;
                    default:
                        a = Mathf.FloorToInt(hA * M) % M; span = 2;
                        sag = reach * (.65f + .35f * hB); sh = 2; break;
                }
                deep.Add(new Cord { a = a, b = (a + span) % M, shape = sh, sag = sag, shift = (hB - .5f) * .3f, phase = hA * 6.28f });
            }
            // 차례: 앞 regular 개는 번지는 차례 그대로, 그 뒤는 3단과 남은 것을 섞음 (3단, 남은 것, 남은 것 …)
            var order = new List<Cord>();
            int head = Mathf.Min(regular, list.Count);
            for (int i = 0; i < head; i++) order.Add(list[i].c);
            int ri = head, di = 0;
            while (ri < list.Count || di < deep.Count)
            {
                if (di < deep.Count) order.Add(deep[di++]);
                for (int k = 0; k < 2 && ri < list.Count; k++) order.Add(list[ri++].c);
            }
            if (order.Count > count) order.RemoveRange(count, order.Count - count);
            // 이미 실이 닿은 매듭 쪽에서 자라 나오게 방향을 뒤집음, 길이(대략) 계산
            var used = new bool[M];
            for (int i = 0; i < order.Count; i++)
            {
                Cord c = order[i];
                if (!used[c.a] && used[c.b]) { (c.a, c.b) = (c.b, c.a); c.shift = -c.shift; }
                used[c.a] = used[c.b] = true;
                c.len = (knotPos[c.b] - knotPos[c.a]).magnitude + c.sag * (c.shape == 0 ? 1.6f : 2);
                // 엉킴: 가닥이 느슨하게 벌어지는 자리 수, 10 개 중 4 개쯤은 한 가닥이 작은 고리로 감김(꺾인 끝은 피함)
                c.bulge = 1.5f + 2.5f * ThreadHash(i, 12);
                float hc = ThreadHash(i, 13);
                c.curl = hc < .42f ? (hc < .21f ? .17f + hc : .62f + hc * .5f) : -1;
                c.curlR = .9f + .7f * ThreadHash(i, 14);
                order[i] = c;
            }
            cords = order.ToArray();
        }

        void DrawDesireThreads(MeshGenerationContext ctx)
        {
            Rect r = threadLayer.contentRect;
            if (r.width < 10 || threadGrow.Length == 0) return;
            DesireConfig d = db.desire;
            BuildCords(r, threadGrow.Length, ThreadCount(d, d.threadBurstFrom) - d.threadBurst, d.threadReach);
            Painter2D p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Miter;   // 점이 촘촘해 꺾임이 작음 — 둥근 이음은 꺾임마다 부채꼴이 생겨 무거움
            p.miterLimit = 6;   // 꺾인 끝은 뾰족하게 (그 밖은 꺾임이 작아 상관없음)
            float t = Time.unscaledTime;
            float w = Mathf.Max(1, d.threadWidth);
            float rad = w * 1.4f, period = w * 22;   // 세 가닥이 감기는 반지름 · 한 바퀴 길이
            float kw = w * 1.8f, pw = w * 2.3f;        // 매듭 · 핀 크기
            Color main = d.threadColor, shade = d.threadShade;
            Color back = Color.Lerp(main, shade, .55f), light = Color.Lerp(main, Color.white, .45f);
            System.Array.Clear(knotAlpha, 0, knotAlpha.Length);
            for (int i = 0; i < cords.Length && i < threadGrow.Length; i++)
            {
                float g = threadGrow[i];
                if (g <= 0) continue;
                Cord c = cords[i];
                float a = threadIntensity * Mathf.Clamp01(g * 3) * main.a;
                knotAlpha[c.a] = Mathf.Max(knotAlpha[c.a], a);
                if (g >= .97f) knotAlpha[c.b] = Mathf.Max(knotAlpha[c.b], a);
                int K = Mathf.Clamp(Mathf.CeilToInt(c.len / Mathf.Max(6, period / 6)), 10, 120);
                SampleCord(c, t, K, period);
                int n = Mathf.Max(2, Mathf.CeilToInt(K * Mathf.Clamp01(g)));
                BuildBundle(c, n, rad, w, t);
                // 그림자 → 세 가닥
                p.strokeColor = A(shade, a * .75f); p.lineWidth = w + 1.5f;
                p.BeginPath(); for (int j = 0; j < bundle.Length; j++) Sub(p, bundle[j], 0, bundle[j].Count); p.Stroke();
                p.strokeColor = A(main, a); p.lineWidth = w;
                p.BeginPath(); for (int j = 0; j < bundle.Length; j++) Sub(p, bundle[j], 0, bundle[j].Count); p.Stroke();
                if (c.shape != 0 && n > cordApex) pins.Add((cordC[cordApex], cordN[cordApex], a));
            }
            // 꺾인 끝: 실을 걸어 둔 시침핀 (끝에서 안쪽으로 꽂힘, 머리는 실 색)
            Color pin = d.threadPinColor;
            for (int i = 0; i < pins.Count; i++)
            {
                var (at, dir, a) = pins[i];
                Vector2 tip = at + dir * (pw * 3.4f), tail = at - dir * (pw * .8f);
                Line(p, tail, tip, pw * .75f + 1.6f, A(shade, a * .8f));
                Line(p, tail, tip, pw * .45f, A(pin, a * pin.a));
                Knot(p, tip, pw * .55f, pw * 1.3f, A(shade, a * .9f));
                Knot(p, tip, pw * .35f, pw * .8f, A(main, a));
            }
            pins.Clear();
            // 매듭: 실이 모이는 자리마다 작은 실뭉치
            for (int i = 0; i < knotPos.Length; i++)
            {
                float a = knotAlpha[i];
                if (a <= .003f) continue;
                Knot(p, knotPos[i], kw * .75f, kw * 1.5f, A(shade, a * .9f));
                Knot(p, knotPos[i], kw * .5f, kw * .9f, A(back, a));
                Knot(p, knotPos[i] + new Vector2(-.3f, -.4f) * kw, kw * .22f, kw * .5f, A(light, a * .55f));
            }
        }

        // 실 하나의 가운데 선 · 법선 · 꼬임 각. 꺾이는 점(apex, 두 매듭 사이 .5 + shift)까지 오르는 모양:
        //   둥근 = 1 - (1-x)², V = x (팽팽한 두 직선), 가시 = x^2.2 (옆면이 오목하게 파인 뾰족). 꺾인 점에는 반드시 점 하나를 둠.
        //   박동 때 당겨지고, 둥근 실은 늘어짐이 흔들리고 뾰족한 실은 끝이 옆으로 까딱임. 꼬임이 천천히 돎.
        void SampleCord(Cord c, float t, int K, float period)
        {
            cordC.Clear(); cordN.Clear(); cordPhi.Clear(); cordU.Clear();
            Vector2 A0 = knotPos[c.a], B0 = knotPos[c.b];
            Vector2 inward = knotIn[c.a] + knotIn[c.b];
            if (inward.sqrMagnitude < .01f) inward = knotIn[c.a];
            inward.Normalize();
            Vector2 chord = (B0 - A0).normalized;
            float sag = c.sag * (1 - .18f * threadPulse) * (1 + .06f * Mathf.Sin(t * .7f + c.phase));
            float sway = Mathf.Sin(t * .9f + c.phase * 1.7f) * Mathf.Min(c.shape == 0 ? 6 : 9, c.sag * .12f);
            float twists = c.len / period;
            float ua = Mathf.Clamp(.5f + c.shift, .2f, .8f);
            int kA = Mathf.Clamp(Mathf.RoundToInt((K - 1) * ua), 1, K - 2);
            cordApex = kA;
            for (int k = 0; k < K; k++)
            {
                float u = k <= kA ? ua * k / kA : ua + (1 - ua) * (k - kA) / (K - 1f - kA);
                float x = k <= kA ? u / ua : (1 - u) / (1 - ua);
                float f = c.shape == 0 ? 1 - (1 - x) * (1 - x) : c.shape == 1 ? x : Mathf.Pow(x, 2.2f);
                Vector2 q = Vector2.Lerp(A0, B0, u) + inward * (sag * f);
                q += c.shape == 0 ? inward * (sway * Mathf.Sin(u * Mathf.PI)) : chord * (sway * f);
                cordC.Add(q);
                cordPhi.Add(u * twists * 6.2832f + c.phase + t * .8f);
                cordU.Add(u);
            }
            for (int k = 0; k < K; k++)
            {
                Vector2 tan = cordC[Mathf.Min(K - 1, k + 1)] - cordC[Mathf.Max(0, k - 1)];
                cordN.Add(tan.sqrMagnitude > 1e-6f ? new Vector2(-tan.y, tan.x).normalized : inward);
            }
            if (c.shape != 0) cordN[kA] = (cordC[kA] - Vector2.Lerp(A0, B0, ua)).sqrMagnitude > 1 ? (cordC[kA] - Vector2.Lerp(A0, B0, ua)).normalized : inward;   // 끝은 찌르는 쪽
        }

        static void Line(Painter2D p, Vector2 from, Vector2 to, float width, Color c)
        {
            if (c.a <= .003f || (to - from).sqrMagnitude < .01f) return;
            p.strokeColor = c; p.lineWidth = width;
            p.BeginPath(); p.MoveTo(from); p.LineTo(to); p.Stroke();
        }

        // 가는 실 세 가닥: 가운데 선 둘레를 120° 씩 어긋나 감기고(꼬임), 감기는 반지름이 군데군데 부풀어 느슨하게 벌어짐,
        // 가닥마다 따로 천천히 출렁임. c.curl 이 있으면 첫 가닥이 그 자리에서 작은 고리로 한 바퀴 감김(엉킴) — 고리는 잘게 나눠 그림.
        void BuildBundle(Cord c, int n, float rad, float w, float t)
        {
            float curlR = c.curlR * w * 3, curlW = c.curl >= 0 ? curlR * 3.6f / Mathf.Max(1, c.len) : 0;
            for (int j = 0; j < bundle.Length; j++)
            {
                List<Vector2> L = bundle[j];
                L.Clear();
                float pj = j * 2.094f, wob = c.phase * 3.1f + j * 1.7f, rj = j == 0 ? 1 : j == 1 ? .75f : 1.3f;
                Vector2 Point(Vector2 C, Vector2 N, float phi, float u)
                {
                    float bul = Mathf.Sin(u * Mathf.PI * c.bulge + c.phase);
                    float R = rad * rj * (.5f + 2.4f * (bul > 0 ? bul * bul : 0));
                    phi += 2.2f * Mathf.Sin(u * Mathf.PI * c.bulge * 1.3f + c.phase * 2);   // 감기는 빠르기가 들쭉날쭉
                    float off = R * Mathf.Sin(phi + pj) + Mathf.Sin(u * 9.4f + wob + t * .5f) * 1.3f * w * Mathf.Sin(u * Mathf.PI);
                    Vector2 q = C + N * off;
                    if (j == 0 && curlW > 0)
                    {
                        float sl = (u - c.curl) / curlW;
                        if (sl > 0 && sl < 1)
                        {
                            float ang = sl * 6.2832f;
                            Vector2 T = new Vector2(N.y, -N.x);
                            q += curlR * (-Mathf.Sin(ang) * T + (1 - Mathf.Cos(ang)) * N);
                        }
                    }
                    return q;
                }
                for (int k = 0; k < n; k++)
                {
                    float u = cordU[k];
                    bool inCurl = j == 0 && curlW > 0 && k > 0 && cordU[k] > c.curl && cordU[k - 1] < c.curl + curlW;
                    if (inCurl)
                        for (int sub = 1; sub < 6; sub++)   // 고리 구간은 앞 점과 사이를 6 등분
                        {
                            float f = sub / 6f;
                            L.Add(Point(Vector2.Lerp(cordC[k - 1], cordC[k], f), Vector2.Lerp(cordN[k - 1], cordN[k], f).normalized,
                                Mathf.Lerp(cordPhi[k - 1], cordPhi[k], f), Mathf.Lerp(cordU[k - 1], u, f)));
                        }
                    L.Add(Point(cordC[k], cordN[k], cordPhi[k], u));
                }
            }
        }

        static void Sub(Painter2D p, List<Vector2> pts, int from, int to)
        {
            if (to - from < 2) return;
            p.MoveTo(pts[from]);
            for (int i = from + 1; i < to; i++) p.LineTo(pts[i]);
        }

        static Color A(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }

        static void Stroke(Painter2D p, List<Vector2> pts, int n, float width, Color c)
        {
            if (c.a <= .003f || n < 2) return;
            p.strokeColor = c; p.lineWidth = width;
            p.BeginPath(); Sub(p, pts, 0, Mathf.Min(n, pts.Count)); p.Stroke();
        }

        // 작은 원을 굵은 선으로 (닫는 점 없이 7/8 바퀴 — 굵기가 틈을 메움)
        static void Knot(Painter2D p, Vector2 at, float radius, float width, Color c)
        {
            if (c.a <= .003f) return;
            p.strokeColor = c; p.lineWidth = width;
            p.BeginPath();
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4 + .4f;
                Vector2 q = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius;
                if (k == 0) p.MoveTo(q); else p.LineTo(q);
            }
            p.Stroke();
        }
    }
}
