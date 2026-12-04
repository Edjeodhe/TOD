// 29차 도안 자세히 보기: 쪽지의 '자세히 보기'를 누르면 쪽지가 들리고, 뒤에 숨어 있던 작은 종이가 올라와
// 아버지의 도안(신화 조각)이 빛과 함께 나타난다. '가져가기'를 누르면 조각이 떠올라 사라지고 그 자리에 자국만 남는다
// (= 다음 등반에 들고 가기, Mythic.Toggle). 다시 누르면 '제자리에 끼워 두기'로 조각이 내려앉는다.
// 문구·빛 그림은 GameDatabase.diary 의 reveal* 데이터, 모양은 Diary.uxml / Diary.uss. 움직임만 여기서 인라인으로.
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class DiaryBoard
    {
        enum RevealAnim { None, Open, Take, PutBack }

        const float OpenTime = 1.4f, TakeTime = .75f, PutBackTime = .5f, PopAt = .6f;

        VisualElement reveal, revealSlip, revealPiece, revealIcon, revealImprint, revealGlow, revealRing, revealInfo, revealActions, page;
        readonly VisualElement[] revealSparks = new VisualElement[6];
        Button revealTake;
        RevealAnim anim;
        float animStart;
        bool popped, pieceThere;
        Color glowColor;

        bool RevealOpen => reveal != null && !reveal.ClassListContains("hidden");

        void BuildReveal()
        {
            reveal = root.Q("diary-reveal");
            if (reveal == null) return;
            page = root.Q("diary-page");
            revealSlip = root.Q("diary-reveal-slip");
            revealPiece = root.Q("diary-reveal-piece");
            revealIcon = root.Q("diary-reveal-icon");
            revealImprint = root.Q("diary-reveal-imprint");
            revealGlow = root.Q("diary-reveal-glow");
            revealRing = root.Q("diary-reveal-ring");
            revealInfo = root.Q("diary-reveal-info");
            revealActions = root.Q("diary-reveal-actions");
            for (int i = 0; i < revealSparks.Length; i++) revealSparks[i] = root.Q($"diary-reveal-spark-{i}");
            revealTake = root.Q<Button>("diary-reveal-take");
            revealTake.clicked += TakeOrPutBack;
            Button back = root.Q<Button>("diary-reveal-back");
            back.text = D.revealBack;
            back.clicked += CloseReveal;
            if (D.revealGlow != null) revealGlow.style.backgroundImage = new StyleBackground(D.revealGlow);
            reveal.RegisterCallback<PointerDownEvent>(e => { if (e.target == reveal) CloseReveal(); });
        }

        void OpenReveal()
        {
            if (reveal == null || reading == null || RevealOpen) return;
            DiaryEntry entry = reading;
            PieceDef def = Db.gear.pieces[Mythic.KindFor(Db, P, entry)];
            Color rank = game.ui.DiaryRankColor(def);
            bool tainted = Mythic.Tainted(P, entry) && entry.patternTainted >= 0;
            glowColor = tainted ? new Color(.95f, .2f, .22f, 1) : new Color(rank.r, rank.g, rank.b, 1);
            revealGlow.style.unityBackgroundImageTintColor = glowColor;
            revealRing.style.borderTopColor = revealRing.style.borderRightColor = revealRing.style.borderBottomColor = revealRing.style.borderLeftColor = Color.Lerp(glowColor, Color.white, .35f);

            root.Q<Label>("diary-reveal-head").text = D.revealHead;
            root.Q<Label>("diary-reveal-rank").text = string.Format(D.revealRank ?? "{0}", Db.gear.rankNames[Mythic.Rank]);
            Label name = root.Q<Label>("diary-reveal-name");
            name.text = def.name;
            name.style.color = tainted ? new Color(.49f, .18f, .24f) : Color.Lerp(rank, Color.black, .45f);
            game.ui.DiaryPieceShape(root.Q("diary-reveal-shape"), def, 22);
            Label effect = root.Q<Label>("diary-reveal-effect");
            effect.text = game.ui.DiaryPieceEffect(def) ?? "";
            Label flavor = root.Q<Label>("diary-reveal-flavor");
            flavor.text = def.flavor ?? "";
            Show(flavor, flavor.text != "");
            revealIcon.style.backgroundImage = new StyleBackground(def.icon);
            revealImprint.style.backgroundImage = new StyleBackground(def.icon);

            pieceThere = P.mythicPick != entry.floor;
            popped = !pieceThere;   // 이미 가져갔으면 빈 자리만 보인다 (튀어나오는 소리·빛 없음)
            RevealTexts();
            Show(reveal, true);
            anim = RevealAnim.Open;
            animStart = Time.unscaledTime;
            RevealTick(animStart);
            game.sound.Play("loot");
        }

        void CloseReveal()
        {
            if (reveal == null || !RevealOpen) return;
            Show(reveal, false);
            anim = RevealAnim.None;
            page.style.translate = StyleKeyword.Null;
            page.style.scale = StyleKeyword.Null;
            page.style.opacity = StyleKeyword.Null;
        }

        // 버튼·안내 문구를 지금 상태(가져갔는지, 다른 장의 도안을 들고 있는지)에 맞춘다
        void RevealTexts()
        {
            bool carried = P.mythicPick == reading.floor;
            revealTake.text = carried ? D.revealPutBack : D.revealTake;
            revealTake.EnableInClassList("carried", carried);
            PieceDef def = Db.gear.pieces[Mythic.KindFor(Db, P, reading)];
            DiaryEntry other = Mythic.Picked(Db, P);
            string note = carried ? D.revealCarrying
                : other != null && other.floor != reading.floor ? string.Format(D.revealSwap ?? "", Db.gear.pieces[Mythic.KindFor(Db, P, other)].name)
                : def.desireStart > 0 ? string.Format(D.revealDesire ?? "", def.desireStart)
                : "";
            Label label = root.Q<Label>("diary-reveal-note");
            label.text = note ?? "";
            Show(label, label.text != "");
        }

        void TakeOrPutBack()
        {
            if (reading == null || anim != RevealAnim.None) return;
            bool take = P.mythicPick != reading.floor;
            Mythic.Toggle(Db, P, reading.floor);
            Gear.Save(Db, P);
            MythicButton(reading);
            RevealTexts();
            anim = take ? RevealAnim.Take : RevealAnim.PutBack;
            animStart = Time.unscaledTime;
            game.sound.Play(take ? "upgrade" : "loot");
        }

        // ---------------------------------------------------------------- 움직임 (Update 에서 매 프레임)

        void RevealTick(float now)
        {
            if (!RevealOpen) return;
            float t = now - animStart;
            switch (anim)
            {
                case RevealAnim.Open: TickOpen(t, now); if (t >= OpenTime) anim = RevealAnim.None; break;
                case RevealAnim.Take: TickTake(t); if (t >= TakeTime) { anim = RevealAnim.None; pieceThere = false; } break;
                case RevealAnim.PutBack: TickPutBack(t, now); if (t >= PutBackTime) { anim = RevealAnim.None; pieceThere = true; } break;
                default: Rest(now); break;
            }
        }

        // 쪽지가 들리고 → 뒤의 작은 종이가 올라오고 → 조각이 빛과 함께 튀어나오고 → 이름·버튼이 떠오른다
        void TickOpen(float t, float now)
        {
            reveal.style.opacity = Mathf.Clamp01(t / .25f);
            float lift = OutCubic(Mathf.Clamp01(t / .4f));
            page.style.translate = new Translate(0, -46 * lift);
            page.style.scale = new Scale(new Vector3(1 - .07f * lift, 1 - .07f * lift, 1));
            page.style.opacity = 1 - .55f * lift;

            float slide = Mathf.Clamp01((t - .15f) / .5f);
            float back = OutBack(slide);
            revealSlip.style.translate = new Translate(0, (1 - back) * 560);
            revealSlip.style.rotate = new Rotate(new Angle(1.5f - (1 - slide) * 9));
            revealSlip.style.opacity = Mathf.Clamp01(slide * 3);

            float info = OutCubic(Mathf.Clamp01((t - .95f) / .35f));
            Fade(revealInfo, info, 14);
            Fade(revealActions, info, 18);

            if (!pieceThere)
            {
                Piece(0, 0, 1, 0, 0);
                revealImprint.style.opacity = 1;
                Glow(0, 1);
                Ring(-1);
                Sparks(-1);
                return;
            }
            revealImprint.style.opacity = 0;
            float u = t - PopAt;
            if (u < 0)
            {
                Piece(0, 0, .2f, 0, 0);
                Glow(0, .6f);
                Ring(-1);
                Sparks(-1);
                return;
            }
            if (!popped)
            {
                popped = true;
                game.sound.Play("upgrade");
            }
            float pop = Mathf.Clamp01(u / .45f);
            Piece(0, 0, Mathf.Lerp(.2f, 1, OutBack(pop)), Mathf.Clamp01(u * 4), (1 - OutCubic(pop)) * -24);
            // 빛: 확 번졌다가 숨 쉬는 밝기로 가라앉는다
            float flash = Mathf.Clamp01(u / .2f) * Mathf.Lerp(1, Breath(now), Mathf.Clamp01((u - .2f) / .6f));
            Glow(flash, Mathf.Lerp(.6f, 1, OutCubic(Mathf.Clamp01(u / .4f))));
            Ring(u / .65f);
            Sparks(u / .8f);
        }

        // 가져가기: 조각이 살짝 들렸다가 위로 떠오르며 작아져 사라지고, 빛이 꺼지며 자국만 남는다
        void TickTake(float t)
        {
            float a = Mathf.Clamp01(t / .18f), b = Mathf.Clamp01((t - .18f) / (TakeTime - .18f));
            float e = b * b;
            float scale = Mathf.Lerp(1, 1.14f, OutCubic(a)) * Mathf.Lerp(1, .22f, e);
            Piece(e * 90, -10 * OutCubic(a) - 300 * e, scale, 1 - Mathf.Clamp01((b - .45f) / .55f), e * 28);
            revealImprint.style.opacity = OutCubic(Mathf.Clamp01((t - .12f) / .45f));
            Glow(Mathf.Lerp(Breath(Time.unscaledTime), 0, Mathf.Clamp01(t / .5f)) + Mathf.Clamp01(1 - t / .25f) * .4f, 1 + .25f * Mathf.Clamp01(t / .25f));
            Ring(t / .5f);
            Sparks(t / .7f);
        }

        // 제자리에 끼워 두기: 위에서 내려와 자국 위에 꼭 맞게 앉는다
        void TickPutBack(float t, float now)
        {
            float d = Mathf.Clamp01(t / PutBackTime);
            float fall = OutBack(d);
            Piece(0, (1 - fall) * -150, Mathf.Lerp(1.25f, 1, OutCubic(d)), Mathf.Clamp01(d * 3), (1 - d) * 14);
            revealImprint.style.opacity = 1 - OutCubic(d);
            Glow(Breath(now) * Mathf.Clamp01(d * 1.5f), 1);
            Ring(d > .6f ? (d - .6f) / .4f : -1);
            Sparks(-1);
        }

        void Rest(float now)
        {
            reveal.style.opacity = 1;
            if (pieceThere)
            {
                Piece(0, Mathf.Sin(now * 2.1f) * 4, 1, 1, Mathf.Sin(now * 1.3f) * 1.5f);   // 살짝 떠서 숨 쉰다
                revealImprint.style.opacity = 0;
                Glow(Breath(now), 1);
            }
            else
            {
                Piece(0, 0, 1, 0, 0);
                revealImprint.style.opacity = 1;
                Glow(0, 1);
            }
            Ring(-1);
            Sparks(-1);
        }

        // ---------------------------------------------------------------- 도움

        void Piece(float x, float y, float scale, float opacity, float rotate)
        {
            revealPiece.style.translate = new Translate(x, y);
            revealPiece.style.scale = new Scale(new Vector3(scale, scale, 1));
            revealPiece.style.opacity = opacity;
            revealPiece.style.rotate = new Rotate(new Angle(rotate));
        }

        void Glow(float opacity, float scale)
        {
            revealGlow.style.opacity = Mathf.Clamp01(opacity);
            revealGlow.style.scale = new Scale(new Vector3(scale, scale, 1));
        }

        // 퍼지는 고리: k 0→1 동안 커지며 옅어진다 (범위 밖이면 숨김)
        void Ring(float k)
        {
            bool on = k >= 0 && k < 1;
            revealRing.style.opacity = on ? 1 - k : 0;
            float s = Mathf.Lerp(.45f, 1.9f, OutCubic(Mathf.Clamp01(k)));
            revealRing.style.scale = new Scale(new Vector3(s, s, 1));
        }

        // 반짝이 여섯 개가 둘레로 흩어진다
        void Sparks(float k)
        {
            bool on = k >= 0 && k < 1;
            for (int i = 0; i < revealSparks.Length; i++)
            {
                VisualElement spark = revealSparks[i];
                if (spark == null) continue;
                spark.style.opacity = on ? 1 - k * k : 0;
                if (!on) continue;
                float angle = (i * 60 + 18) * Mathf.Deg2Rad, dist = OutCubic(k) * (120 + (i % 2) * 40);
                spark.style.translate = new Translate(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);
                float s = Mathf.Lerp(1.2f, .4f, k);
                spark.style.scale = new Scale(new Vector3(s, s, 1));
                spark.style.rotate = new Rotate(new Angle(k * 200 + i * 40));
            }
        }

        static void Fade(VisualElement e, float k, float rise)
        {
            e.style.opacity = k;
            e.style.translate = new Translate(0, (1 - k) * rise);
        }

        static float Breath(float now) => .78f + .18f * Mathf.Sin(now * 2.4f);
        static float OutCubic(float x) => 1 - Mathf.Pow(1 - x, 3);
        static float OutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }
    }
}
