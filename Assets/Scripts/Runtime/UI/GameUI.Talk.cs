// 26차 아래 대화창 (GameUI 의 나머지 부분). 왼쪽 = 주인공 얼굴(듣는 쪽, 조금 어둡고 작게), 오른쪽 = 말하는 NPC 얼굴, 가운데 아래 = 종이 상자.
// 열면 Opened = "talk" (overlay 의 dialog-talk). 글자는 한 자씩 찍히고, E(또는 상자 누르기)로 다 찍기 → 한 번 더 누르면 닫는다 (GameController.AdvanceTalk).
// 27차: 얼굴이 상자 앞, 이름표는 NPC 얼굴의 보이는 왼쪽 끝에 붙임(스프라이트 Tight 외곽선으로 잼), 단추 = 바로 끝내고 이어서 할 일 (GameController.EndTalk). 글자는 대화마다 ('상점 열기', '운명 카드 보기', '받아들이기', 기본 '종료하기').
// 값은 GameDatabase.talk (TalkData.cs), 모양은 UI/Talk.uss.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class GameUI
    {
        VisualElement talkDialog, talkHero, talkNpc, talkBox, talkTag;
        Label talkText, talkName;
        Button talkEnd;
        TalkConfig talkCfg;
        string talkLine, talkShown, talkEndLabel;
        float talkStart, talkCharTime;
        bool talkDone;

        public bool TalkOpen => Opened == "talk";
        public bool TalkTyping => TalkOpen && !talkDone;

        bool EnsureTalk()
        {
            if (talkDialog != null) return true;
            talkDialog = root?.Q("dialog-talk");
            if (talkDialog == null) return false;
            talkHero = talkDialog.Q("talk-hero");
            talkNpc = talkDialog.Q("talk-npc");
            talkBox = talkDialog.Q("talk-box");
            talkTag = talkDialog.Q("talk-tag");
            talkText = talkDialog.Q<Label>("talk-text");
            talkName = talkDialog.Q<Label>("talk-name");
            talkEnd = talkDialog.Q<Button>("talk-end");
            if (talkEnd != null) talkEnd.clicked += () => game?.EndTalk();
            talkBox.RegisterCallback<ClickEvent>(e => { if (talkEnd == null || !talkEnd.Contains(e.target as VisualElement)) game?.AdvanceTalk(); });
            return true;
        }

        // speaker = 이름표, face = NPC 얼굴, line = 할 말. defaultCharTime = talk.charTime 이 0 일 때 (npcs.charTime)
        // endLabel = 오른쪽 아래 단추 글자 (27차: 상인 '상점 열기' 등). 비우면 c.nextHint
        public void ShowTalk(TalkConfig c, float defaultCharTime, string speaker, Sprite face, string line, string endLabel = null)
        {
            if (c == null || !EnsureTalk()) return;
            talkCfg = c;
            talkCharTime = c.charTime > 0 ? c.charTime : Mathf.Max(.01f, defaultCharTime);
            talkLine = line ?? "";
            talkShown = null;
            talkStart = Time.unscaledTime;
            talkDone = talkLine.Length == 0;
            Icon(talkHero, c.heroPortrait);
            Icon(talkNpc, face);
            if (c.paper != null) talkBox.style.backgroundImage = new StyleBackground(c.paper);
            if (c.nameTag != null) talkTag.style.backgroundImage = new StyleBackground(c.nameTag);
            talkName.text = speaker ?? "";
            talkEndLabel = !string.IsNullOrEmpty(endLabel) ? endLabel : c.nextHint;
            Show(talkTag, !string.IsNullOrEmpty(speaker));
            ShowDialog("talk");
            TickTalk();
        }

        public void FinishTalkTyping() => talkDone = true;

        // 매 프레임 (GameController.TickNpcs)
        public void TickTalk()
        {
            if (!TalkOpen || talkCfg == null || talkDialog == null) return;
            TalkConfig c = talkCfg;
            float t = Time.unscaledTime - talkStart;
            if (!talkDone && Mathf.FloorToInt(t / talkCharTime) + 1 >= talkLine.Length) talkDone = true;
            string text = talkDone ? talkLine : Typed(talkLine, Mathf.FloorToInt(t / talkCharTime) + 1);
            if (text != talkShown) { talkText.text = text; talkShown = text; }
            if (talkEnd != null && !string.IsNullOrEmpty(talkEndLabel) && talkEnd.text != talkEndLabel) talkEnd.text = talkEndLabel;
            PlaceTalkTag(c);

            // 얼굴이 아래에서 올라옴 (끝으로 갈수록 느리게), 말하는 동안 NPC 얼굴이 들썩임
            float u = c.portraitPop > 0 ? Mathf.Clamp01(t / c.portraitPop) : 1;
            float ease = 1 - (1 - u) * (1 - u) * (1 - u);
            float rise = (1 - ease) * c.portraitRise;
            float bob = talkDone ? 0 : Mathf.Abs(Mathf.Sin(t * c.talkBobSpeed * Mathf.PI)) * c.talkBob;
            talkNpc.style.translate = new Translate(0, rise - bob);
            talkNpc.style.opacity = ease;
            talkHero.style.translate = new Translate(0, rise);
            talkHero.style.opacity = ease;
            float s = c.listenerScale > 0 ? c.listenerScale : 1;
            talkHero.style.scale = new Scale(new Vector3(s, s, 1));
            float d = c.listenerDim > 0 ? c.listenerDim : 1;
            talkHero.style.unityBackgroundImageTintColor = new Color(d, d, d, 1);
        }
        // 27차: 이름표 오른쪽 끝을 NPC 얼굴의 '보이는' 왼쪽 끝(이름표 높이에서)에 붙인다. 얼굴 그림마다 옆 여백이 달라서 스프라이트 외곽선으로 잰다
        void PlaceTalkTag(TalkConfig c)
        {
            if (talkTag == null || talkNpc == null || talkDialog == null) return;
            Rect face = talkNpc.layout, tag = talkTag.layout, dlg = talkDialog.layout;
            if (float.IsNaN(face.width) || face.width <= 0 || float.IsNaN(tag.height) || float.IsNaN(dlg.width)) return;
            Sprite sprite = talkNpc.resolvedStyle.backgroundImage.sprite;
            // 이름표가 걸친 높이 = 얼굴 위에서부터의 비율 (0 = 꼭대기, 1 = 바닥)
            float top = Mathf.Clamp01((tag.yMin - face.yMin) / face.height), bottom = Mathf.Clamp01((tag.yMax - face.yMin) / face.height);
            float inset = FaceLeftInset(sprite, top, bottom);
            float right = dlg.width - (face.xMin + inset * face.width) - c.tagOverlap;
            if (Mathf.Abs(talkTag.resolvedStyle.right - right) > .5f) talkTag.style.right = right;
        }

        readonly Dictionary<(Sprite, int, int), float> faceInsets = new();

        // 그 높이 띠에서 그림이 시작되는 왼쪽 끝 (그림 폭에 대한 비율). Tight 메시 삼각형의 변을 띠로 잘라 가장 왼쪽 x 를 찾는다. 메시가 없으면 0
        float FaceLeftInset(Sprite s, float top, float bottom)
        {
            if (s == null) return 0;
            var key = (s, Mathf.RoundToInt(top * 100), Mathf.RoundToInt(bottom * 100));
            if (faceInsets.TryGetValue(key, out float cached)) return cached;
            Vector2[] v = s.vertices; ushort[] tri = s.triangles;
            Rect rect = s.rect; float ppu = s.pixelsPerUnit; Vector2 pivot = s.pivot;
            // 띠를 스프라이트 픽셀 높이(아래에서부터)로
            float yLo = (1 - bottom) * rect.height, yHi = (1 - top) * rect.height;
            float best = float.MaxValue;
            for (int i = 0; i + 2 < tri.Length; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    Vector2 a = v[tri[i + k]] * ppu + pivot, b = v[tri[i + (k + 1) % 3]] * ppu + pivot;
                    float lo = Mathf.Max(yLo, Mathf.Min(a.y, b.y)), hi = Mathf.Min(yHi, Mathf.Max(a.y, b.y));
                    if (lo > hi) continue;
                    // 변 위의 x 는 y 에 대해 1차라 띠 안 가장 왼쪽은 잘린 양 끝 중 하나
                    float dy = b.y - a.y;
                    float x0 = Mathf.Abs(dy) < 1e-4f ? Mathf.Min(a.x, b.x) : Mathf.Lerp(a.x, b.x, (lo - a.y) / dy);
                    float x1 = Mathf.Abs(dy) < 1e-4f ? x0 : Mathf.Lerp(a.x, b.x, (hi - a.y) / dy);
                    best = Mathf.Min(best, Mathf.Min(x0, x1));
                }
            float inset = best == float.MaxValue || rect.width <= 0 ? 0 : Mathf.Clamp01(best / rect.width);
            faceInsets[key] = inset;
            return inset;
        }
    }
}
