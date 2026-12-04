// UI Toolkit 화면 (웹판 main.js 의 DOM 갱신 부분). 화면 구조는 Assets/UI/*.uxml, 목록 항목은 UXML 템플릿을 복제한다.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public enum UiScreen { Lobby, Inventory, Attic, Summary, Combat }

    public partial class GameUI : MonoBehaviour, IWorldText   // 15차 해금 알림, 시작 조각 창: GameUI.Outgame.cs
    {
        public UIDocument document;
        public VisualTreeAsset choiceCard, pieceButton, slots;
        public VisualTreeAsset shopRow;      // 29차: 상점 한 줄 (ShopRow.uxml)
        public Camera worldCamera;
        public Texture2D stitchVfx, bossVfx;

        GameController game;
        GameDatabase db;
        VisualElement root, hud, lobby, inventory, attic, summary, overlay, worldText, notice, banner, roomFlash, timer, hint;
        Label noticeText, bannerText, timerText, hintText;
        float noticeUntil, bannerUntil, flashUntil;
        readonly List<Label> labels = new();
        int labelsUsed;
        readonly List<VisualElement> pips = new();
        float shownHp = -1;   // 회복 때 체력 게이지가 차오르는 표시값
        readonly List<(VisualElement card, VisualElement shine, float strength, float phase, Color color)> shines = new();
        VisualElement[] rounds;
        readonly Dictionary<Vector2Int, Button> cells = new();
        UiTextConfig T => db.ui;

        public static float Now => Time.unscaledTime;

        // ---------------------------------------------------------------- setup

        public void Init(GameController controller)
        {
            game = controller;
            db = controller.db;
            root = document.rootVisualElement;
            hud = root.Q("hud"); lobby = root.Q("lobby"); inventory = root.Q("inventory"); attic = root.Q("attic");
            summary = root.Q("summary"); overlay = root.Q("overlay"); worldText = root.Q("world-text");
            notice = root.Q("notice"); noticeText = root.Q<Label>("notice-text");
            banner = root.Q("banner"); bannerText = root.Q<Label>("banner-text");
            roomFlash = root.Q("room-flash");
            rounds = root.Q("rounds").Children().ToArray();
            timer = root.Q("timer"); timerText = root.Q<Label>("timer-text");
            hint = root.Q("hint"); hintText = root.Q<Label>("hint-text");

            Bind("start", game.StartRun);
            Bind("open-attic", () => game.ShowScreen(UiScreen.Attic));
            Bind("sound", game.ToggleSound);
            Bind("pause", game.TogglePause);
            Bind("resume", game.TogglePause);
            Bind("retreat", game.AskRetreat);
            Bind("shop-retreat", game.AskRetreat);
            Bind("confirm-retreat", () => game.Finish(Outcome.Retreat));
            Bind("cancel-retreat", game.CancelRetreat);
            Bind("absorb", game.Absorb);
            Bind("refuse", game.Refuse);
            Bind("close-shop", CloseDialog);
            Bind("close-artifact", CloseDialog);
            Bind("reroll-augment", game.RerollAugments);
            Bind("reroll-artifact", game.RerollArtifacts);
            Bind("confirm-upgrade", game.ConfirmUpgrade);
            Bind("cancel-upgrade", CloseDialog);
            Bind("restart", game.StartRun);
            Bind("summary-attic", game.GoToAttic);   // 17차: 다락은 걸어 들어가는 방
            Bind("summary-lobby", () => game.ShowScreen(UiScreen.Lobby));
            Bind("inventory-back", game.BackFromRoom);
            Bind("attic-back", game.BackFromRoom);
            Bind("rotate", game.Rotate);
            InitSort();   // 21차 목록 정렬 (GameUI.Board.cs)
            InitSettings();   // 24차 환경설정 창 (GameUI.Settings.cs)
            root.Q("board").RegisterCallback<PointerLeaveEvent>(_ => { if (!dragging) game.HoverCell(null); });
            // 꾹 눌러 끌기: 판 위 조각·목록 줄을 누른 채 기다리거나 끌면 집어 들고, 놓은 칸에 다시 장착한다.
            inventory.RegisterCallback<PointerDownEvent>(OnPressDown, TrickleDown.TrickleDown);
            inventory.RegisterCallback<PointerMoveEvent>(OnPressMove, TrickleDown.TrickleDown);
            inventory.RegisterCallback<PointerUpEvent>(OnPressUp, TrickleDown.TrickleDown);
            InitOutgame();
            InitBoard();   // 19차 챙기기 판, 모이라의 줄 고르기: GameUI.Board.cs
            InitHub();   // 15차 재봉실 허브: GameUI.Hub.cs
            InitPotions();   // 23차 포션 칸: GameUI.Potions.cs
        }

        void Bind(string name, Action action) => root.Q<Button>(name).clicked += action;

        // 24차: 소리를 끄면 소리 단추 음표 위에 빗금 (Main.uss .sound-button.muted)
        public void SetSoundMuted(bool muted) => root?.Query(className: "sound-button").ForEach(e => e.EnableInClassList("muted", muted));   // 위 띠 ♪ + 환경설정 창 ♪

        // UXML 템플릿에서 이름이 같은 요소를 하나 복제한다 (템플릿 슬롯 복제).
        VisualElement Slot(VisualTreeAsset asset, string name)
        {
            TemplateContainer tree = asset.Instantiate();
            VisualElement element = tree.Q(name);
            element.RemoveFromHierarchy();
            return element;
        }

        static void Show(VisualElement e, bool visible) => e.EnableInClassList("hidden", !visible);
        // 29차: 등반 기록의 '보스' 글자 = 층 죄종 색 (ElementDef.hintColor). 어두운 종이 위에선 밝게, 지금 라운드의 노란 띠 위에선 어둡게.
        void TintBossRound(VisualElement row, string labelName, Element sin, bool current)
        {
            Label label = row.Q<Label>(labelName);
            if (label == null) return;
            Label icon = row.Q<Label>(null, "num");
            ElementDef def = db.elements != null ? db.elements.Def(sin) : null;
            if (def == null || def.hintColor.a <= 0)
            {
                label.style.color = StyleKeyword.Null; label.style.unityTextOutlineWidth = StyleKeyword.Null;
                if (icon != null) { icon.style.backgroundColor = StyleKeyword.Null; icon.style.color = StyleKeyword.Null; icon.style.borderTopColor = icon.style.borderBottomColor = icon.style.borderLeftColor = icon.style.borderRightColor = StyleKeyword.Null; }
                return;
            }
            // 보스 칸(♜): 바탕은 짙은 죄종 색, 기호는 밝은 죄종 색. 지금 라운드면 바탕을 더 진하게 채운다 (다른 줄의 포도주 칸처럼)
            if (icon != null)
            {
                Color bg = Color.Lerp(def.hintColor, Color.black, current ? .28f : .62f); bg.a = 1;
                Color ink = current ? new Color(.98f, .93f, .87f, 1) : Color.Lerp(def.hintColor, Color.white, .45f);
                Color rim = Color.Lerp(def.hintColor, Color.black, current ? .8f : .45f); rim.a = 1;
                icon.style.backgroundColor = bg;
                icon.style.color = ink;
                icon.style.borderTopColor = icon.style.borderBottomColor = icon.style.borderLeftColor = icon.style.borderRightColor = rim;
            }
            // 노란 띠 위에선 탐욕·식탐 같은 밝은 색이 묻혀서, 색은 그대로 두고 짙은 외곽선으로 띄운다
            Color c = current ? Color.Lerp(def.hintColor, Color.white, .08f) : Color.Lerp(def.hintColor, Color.white, .22f);
            c.a = 1;
            label.style.color = c;
            label.style.unityTextOutlineWidth = current ? 1.2f : 0f;
            label.style.unityTextOutlineColor = new Color(.10f, .06f, .07f, 1);
        }

        static void Text(VisualElement scope, string name, string value) { Label label = scope.Q<Label>(name); if (label != null && label.text != value) label.text = value; }
        static void Meter(VisualElement scope, string name, float value) => scope.Q(name).style.width = Length.Percent(Mathf.Clamp01(value) * 100);
        static void Icon(VisualElement e, Sprite sprite) => e.style.backgroundImage = sprite != null ? new StyleBackground(sprite) : StyleKeyword.None;

        public void ShowScreen(UiScreen screen)
        {
            Show(lobby, screen == UiScreen.Lobby);
            Show(inventory, screen == UiScreen.Inventory);
            Show(attic, screen == UiScreen.Attic);
            Show(summary, screen == UiScreen.Summary);
            Show(hud, screen == UiScreen.Combat);
        }

        // ---------------------------------------------------------------- notices

        // top = 29차: 화면 위 가운데(보스 체력바 자리)에 조금 크게 (탑에서 NPC 와 상호작용했을 때, Main.uss .notice.top). 아니면 원래대로 화면 아래
        public void Say(string message, bool top = false)
        {
            noticeText.text = message;
            notice.EnableInClassList("top", top);
            Show(notice, true);
            noticeUntil = Now + 2.6f;
        }

        // 29차: 띠는 살짝 내려오며 나타났다가, 끝나기 BannerFade 초 전부터 부드럽게 사라짐 (Main.uss .banner.enter / .fade)
        public const float BannerFade = .5f;

        public void Banner(string message, float duration)
        {
            bannerText.text = message;
            banner.RemoveFromClassList("fade");
            banner.AddToClassList("enter");
            Show(banner, true);
            banner.schedule.Execute(() => banner.RemoveFromClassList("enter")).StartingIn(30);
            bannerUntil = Now + duration;
        }

        public void RoomFlash()
        {
            Show(roomFlash, true);
            flashUntil = Now + .9f;
        }

        public void Tick()
        {
            TickSettings();   // 24차: 환경설정에서 새 키 받기
            // 유니크·레전더리 카드: 빛 줄기가 카드를 가로질러 지나가고, 레전더리는 테두리가 숨 쉬듯 밝아진다.
            foreach (var (card, shine, strength, phase, color) in shines)
            {
                if (card.panel == null) continue;
                float u = Mathf.Repeat(Now * (.45f + strength * .35f) + phase, 1.6f) / 1.6f;
                shine.style.left = Length.Percent(-40 + u * 180);
                shine.style.opacity = strength;
                if (strength < .9f) continue;
                // 레전더리: 빛 줄기가 지날 때마다 테두리·돌기가 금빛으로 번쩍인다.
                float flash = Mathf.Pow(Mathf.Max(0, Mathf.Sin(u * Mathf.PI)), 6);
                Color edge = Color.Lerp(color, new Color(1f, .9f, .62f), flash * .8f);
                card.style.unityBackgroundImageTintColor = PaperTint(edge);
                SetBorder(card.Q("frame"), edge);
                foreach (string knob in new[] { "knob-top", "knob-right" }) card.Q(knob).style.backgroundColor = edge;
            }
            TickEntrances();   // 22차-ui-fixes: 카드 등장 번쩍임 (shines 뒤에 불러 테두리를 덮어씀)
            TickInventory();
            TickMoira();   // 19차 모이라 카드 (GameUI.Moira.cs)
            TickFate();    // 20차 운명 읽기 연출 (GameUI.Fate.cs)
            if (Now >= noticeUntil && !notice.ClassListContains("hidden")) Show(notice, false);
            if (Now >= bannerUntil) Show(banner, false);
            else if (Now >= bannerUntil - BannerFade) banner.AddToClassList("fade");
            if (Now >= flashUntil) Show(roomFlash, false);
            else
            {
                // 다락 강화: 바느질 파동이 번쩍 커지며 사라진다.
                float t = 1 - (flashUntil - Now) / .9f;
                VisualElement fx = roomFlash[0];
                float s = .38f + t * .82f;
                fx.style.scale = new Scale(new Vector2(s, s));
                fx.style.opacity = t < .32f ? t / .32f : 1 - (t - .32f) / .68f;
            }
        }

        public bool PointerOverUI(Vector2 screen)
        {
            IPanel panel = root.panel;
            if (panel == null) return false;
            Vector2 p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, UnityEngine.Screen.height - screen.y));
            VisualElement picked = panel.Pick(p);
            return picked != null && picked != root;
        }

        // ---------------------------------------------------------------- world labels

        public void BeginLabels() { labelsUsed = 0; BeginInscriptions(); }

        public void EndLabels()
        {
            for (int i = labelsUsed; i < labels.Count; i++) labels[i].style.display = DisplayStyle.None;
            EndInscriptions();   // 23차 라틴어 죄종 글자 (GameUI.Inscription.cs)
        }

        public void Label(string text, Vector2 canvas, float fontPx, Color fill, Color stroke, float strokePx, float scale, float rotationDeg, bool italic)
        {
            if (root.panel == null || Opened != "") return;   // 대화 상자가 열려 있으면 전투 글자(안내 문구)는 숨긴다
            if (labelsUsed == labels.Count)
            {
                var created = (Label)Slot(slots, "world-label");
                worldText.Add(created);
                labels.Add(created);
            }
            Label label = labels[labelsUsed++];
            label.style.display = DisplayStyle.Flex;
            label.text = text;
            Vector3 screen = worldCamera.WorldToScreenPoint(Space.Canvas(canvas));
            Vector2 p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, UnityEngine.Screen.height - screen.y));
            float perPx = root.layout.height / (worldCamera.orthographicSize * 2 * Space.Ppu);
            label.style.left = p.x;
            label.style.top = p.y;
            label.style.fontSize = fontPx * perPx;
            label.style.color = fill;
            label.style.unityTextOutlineColor = stroke;
            label.style.unityTextOutlineWidth = strokePx * perPx * .5f;
            label.style.scale = new Scale(new Vector2(scale, scale));
            label.style.rotate = new Rotate(rotationDeg);
            label.style.unityFontStyleAndWeight = italic ? FontStyle.BoldAndItalic : FontStyle.Bold;
        }

        // ---------------------------------------------------------------- HUD (웹판 updateHUD)

        public void UpdateMeta(Profile profile)
        {
            Text(root, "meta-shards", profile.shards.ToString());
            UpdateHudShards(profile);   // 23차: 전투 HUD 일시정지 버튼 아래 (GameUI.BossDev.cs)
            Text(root, "attic-shards", profile.shards.ToString());   // 17차: 실궤 창 종이 오른쪽 위
        }

        public void UpdateHud(RunState r, Combat combat)
        {
            int maxYarn = combat.YarnMax(r);
            int yarn = Mathf.FloorToInt(r.yarn);
            Text(hud, "level", string.Format(T.level, r.level));
            Text(hud, "yarn-value", string.Format(T.ratio, yarn, maxYarn));
            string mood = r.mood == Mood.Frenzy ? T.frenzySuffix : r.mood == Mood.Awakened ? T.awakenSuffix : "";
            Text(hud, "desire-value", string.Format(T.desireValue, Mathf.FloorToInt(r.desire), r.maxDesire, mood));
            Text(hud, "gold", r.gold.ToString());
            // 회복은 게이지가 천천히 차오르고(숫자도 같이 올라감), 피해는 바로 줄어든다.
            if (shownHp < 0 || r.time < .05f) shownHp = r.hp;   // 새 등반은 꽉 찬 상태로 시작
            if (r.hp > shownHp) shownHp = Mathf.MoveTowards(shownHp, r.hp, r.maxHp * Time.unscaledDeltaTime * .22f);   // 15% 회복이 약 0.7초에 걸쳐 차오른다
            else shownHp = r.hp;
            bool filling = shownHp < r.hp - .01f;
            Meter(hud, "hp-bar", shownHp / r.maxHp);
            VisualElement heal = hud.Q("hp-heal");
            heal.style.width = Length.Percent(Mathf.Clamp01(r.hp / r.maxHp) * 100);
            heal.style.opacity = filling ? .6f + .4f * Mathf.Sin(Now * 18) : 0;
            Text(hud, "hp-value", string.Format(T.ratio, Mathf.Round(shownHp), r.maxHp));
            Meter(hud, "desire-bar", r.desire / r.maxDesire);

            // 하단 경험치 바 (메이플식: 레벨 · EXP 현재/필요 [퍼센트])
            int need = Mathf.Max(1, combat.XpNeeded(r));
            float expRatio = Mathf.Clamp01(r.xp / (float)need);
            Text(hud, "exp-level", string.Format(T.expLevel, r.level));
            Text(hud, "exp-text", string.Format(T.expText, r.xp, need, expRatio * 100));
            hud.Q("exp-fill").style.width = Length.Percent(expRatio * 100);

            // 25차: 대쉬 칸은 주인공 머리 위 (GameUI.Minimap.cs)
            UpdateDashHead(r);
            UpdateYarnFoot(r);   // 25차 3부: 털실 칸은 주인공 발밑

            VisualElement pipRow = hud.Q("yarn-pips");
            int pipCount = Mathf.Min(25, maxYarn);
            while (pips.Count < pipCount) { VisualElement pip = Slot(slots, "yarn-pip"); pipRow.Add(pip); pips.Add(pip); }
            int charged = Mathf.RoundToInt(yarn / (float)maxYarn * pipCount);
            for (int i = 0; i < pips.Count; i++)
            {
                VisualElement pip = pips[i];
                pip.style.display = i < pipCount ? DisplayStyle.Flex : DisplayStyle.None;
                pip.EnableInClassList("full", i < charged);
                pip.Q("wind").style.width = Length.Percent(i == charged ? r.winding * 100 : 0);
            }

            Text(hud, "floor-label", string.Format(T.floorLabel, r.floor));
            // 라운드 목록: 생존 R1·R2는 컨셉 이름, 쉬어가기, 보스(29차: 컨셉 이름 없이 '보스' 한 단어, 층 죄종 색)
            bool done = r.phase != Phase.Combat;
            int combatIndex = 0;
            for (int i = 0; i < rounds.Length && i < db.rounds.sequence.Length; i++)
            {
                RoundKind kind = db.rounds.sequence[i];
                string name = kind == RoundKind.Rest ? T.restRoundName
                    : kind == RoundKind.Boss ? T.bossRoundLabel
                    : combatIndex < r.floorConcepts.Length ? r.floorConcepts[combatIndex].name
                    : T.survivalLabel;
                if (kind != RoundKind.Rest) combatIndex++;
                Text(rounds[i], $"round-name-{i + 1}", name);
                bool current = i == r.roundIndex && !done;
                rounds[i].EnableInClassList("current", current);
                rounds[i].EnableInClassList("done", i < r.roundIndex || (i == r.roundIndex && done));
                if (kind == RoundKind.Boss) TintBossRound(rounds[i], $"round-name-{i + 1}", r.floorElement, current);
            }
            string route = r.phase switch
            {
                Phase.Purifying => T.purified,
                Phase.Cleared when r.roundKind == RoundKind.Rest => T.routeShop,
                Phase.Cleared => string.Format(T.routeCleared, r.floor, r.round),
                _ when r.roundKind == RoundKind.Boss => T.routeBoss,
                _ => string.Format(T.routeRemaining, r.enemies.Count),
            };
            Text(hud, "route-info", route);

            // 생존 타이머 (분:초)
            bool timing = r.phase == Phase.Combat && r.roundKind == RoundKind.Survival;
            Enemy boss = r.enemies.FirstOrDefault(e => e.IsBoss);
            Show(timer, boss == null);          // 23차: 타이머 줄은 층, 라운드 표시와 함께 늘 보인다 (보스 HUD 가 뜨면 그쪽 이름 옆으로)
            Show(timerText, timing);
            timer.EnableInClassList("no-timer", !timing);   // 타이머 숫자가 없으면 층·라운드 꼬리표가 그 자리(가운데)로
            UpdateFloorRound(r, boss != null);   // GameUI.BossDev.cs
            if (timing)
            {
                int left = Mathf.CeilToInt(combat.TimeLeft(r));
                timerText.text = string.Format(T.timer, left / 60, left % 60);
                timer.EnableInClassList("urgent", left <= 10);
            }
            // 라운드가 끝난 뒤 쌓인 증강 안내
            bool pending = r.phase != Phase.Combat && r.augmentQueue > 0 && Opened == "";
            Show(hint, pending);
            if (pending) hintText.text = Settings.Relabel(string.Format(T.augmentHint, r.augmentQueue));
            else if (game.CanOpenRunInventory) { Show(hint, true); hintText.text = Settings.Relabel(T.inventoryHint); }

            Show(hud.Q("boss-hud"), boss != null);
            if (boss != null) Meter(hud, "boss-bar", boss.hp / boss.maxHp);
            if (boss != null) UpdateBossHud(boss);   // 23차-boss7: 죄종 보스 이름, 2페이즈 (GameUI.Boss7.cs)
        }

        // ---------------------------------------------------------------- dialogs

        public string Opened { get; private set; } = "";

        public void ShowDialog(string id)
        {
            Opened = id;
            Show(overlay, true);
            overlay.EnableInClassList("talking", id == "talk");   // 26차 대화창은 화면을 덮지 않는다 (Talk.uss)
            root.EnableInClassList("talk-open", id == "talk");   // 26차 대화 중에는 아래쪽 HUD 를 숨긴다 (Talk.uss)
            foreach (VisualElement dialog in overlay.Children()) Show(dialog, dialog.name == $"dialog-{id}");
        }

        public void CloseDialog()
        {
            string was = Opened;
            Opened = "";
            Show(overlay, false);
            root.RemoveFromClassList("talk-open");
            if (was != "") DialogClosed?.Invoke(was);   // 16차 상인 작별 인사 (GameUI.Merchant.cs)
        }

        Button Card(VisualElement container, Sprite icon, string tag, string name, string text, string foot, Action onClick, bool enabled = true)
        {
            var card = (Button)Slot(choiceCard, "card");
            Icon(card.Q("icon"), icon);
            Text(card, "tag", tag ?? "");
            Text(card, "name", name);
            Text(card, "text", text);
            Text(card, "foot", foot ?? "");
            card.Q("tag").style.display = string.IsNullOrEmpty(tag) ? DisplayStyle.None : DisplayStyle.Flex;
            card.Q("foot").style.display = string.IsNullOrEmpty(foot) ? DisplayStyle.None : DisplayStyle.Flex;
            card.SetEnabled(enabled);
            card.clicked += onClick;
            container.Add(card);
            return card;
        }

        // 퍼즐 조각 모양 카드: 색 띠(태그) · 둥근 액자 속 아이콘 · 이름 · 효과 · (조각 모양) · 설명
        Button PuzzleCard(VisualElement container, Color color, Sprite icon, string tag, string name, string effect, string text, Action onClick)
        {
            var card = (Button)Slot(slots, "puzzle");
            card.Q("shine").style.display = DisplayStyle.None;
            // 종이 카드(Assets/UI/Paper/card.png)를 등급 색으로 살짝 물들이고, 띠(찢어진 양피지)는 진하게 물들인다. 돌기 테두리는 USS 의 잉크 선.
            card.style.unityBackgroundImageTintColor = PaperTint(color);
            foreach (string knob in new[] { "knob-top", "knob-right" }) card.Q(knob).style.backgroundColor = color;
            SetBorder(card.Q("frame"), color);
            card.Q("band").style.unityBackgroundImageTintColor = Color.Lerp(color, Color.white, .3f);
            Icon(card.Q("icon"), icon);
            Text(card, "tag", tag ?? "");
            Text(card, "name", name);
            Text(card, "effect", effect ?? "");
            Text(card, "text", text ?? "");
            card.Q("shape").style.display = DisplayStyle.None;
            card.clicked += onClick;
            container.Add(card);
            return card;
        }

        static Color PaperTint(Color c) => Color.Lerp(Color.white, c, .38f);

        // 재봉 상자 목록 줄: 세트 색이 또렷하도록 진하게 물들이고 조금 어둡게 (밝은 등급 색 이름이 읽히게)
        static Color SetPaperTint(Color c) => Color.Lerp(c, Color.black, .2f);

        // 등급 색 글자: 어두운 진한 색(레전더리 붉은색)은 같은 색조로 밝혀 종이 위에서 읽히게. 회색처럼 채도가 낮은 색은 그대로.
        static Color NameColor(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return s > .3f && v < .85f ? Color.HSVToRGB(h, s, .97f) : c;
        }

        static void SetBorder(VisualElement e, Color c)
        {
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }

        public void ShowAugments(List<AugmentDef> choices, RunState r, Action<string> pick, bool canReroll)
        {
            SetReroll("reroll-augment", canReroll);
            root.Q<Label>("augment-title").text = string.Format(T.augmentTitle, r.level - r.augmentQueue + 1);
            VisualElement container = root.Q("augment-choices");
            container.Clear();
            foreach (AugmentDef a in choices)
            {
                Color color = a.color.a > 0 ? a.color : new Color(.9f, .66f, .75f);
                int owned = r.augmentsTaken.TryGetValue(a.id, out int n) ? n : 0;
                PuzzleCard(container, color, a.icon, string.Format(T.augmentLevel, owned + 1), a.name, a.text, null, () => pick(a.id));   // 25차: '100 → 115' 미리 보기 줄은 뺌 (효과는 개조식 문구로)
            }
            ShowDialog("augment");
        }

        // 22차: 속삭임 말투. 제목 = "[그 층 죄종의 잔향]"(죄종 색, 검은 외곽선은 Main.uss), 속삭임, 흡수/거절 버튼 아래 느낌 문구.
        // 22차-ui-fixes: 맨 아래 흐린 수치 줄(desire-numbers)과 오른쪽 보스 문양은 지움 (ui.desireNumbers 는 안 씀)
        public void ShowDesire(DesireDef offer, int floor, bool refine, Element sin)
        {
            ElementDef def = db.elements?.Def(sin);
            string sinName = def != null && !string.IsNullOrEmpty(def.sinName) ? def.sinName : "";
            Text(root, "desire-eyebrow", string.Format(T.desireEyebrow, floor));
            Label title = root.Q<Label>("desire-name");
            title.text = string.IsNullOrEmpty(T.desireTitle) ? offer.name : string.Format(T.desireTitle, sinName);
            title.style.color = def != null && def.fateColor.a > 0 ? Color.Lerp(def.fateColor, Color.white, .25f) : StyleKeyword.Null;
            Text(root, "desire-text", def != null && !string.IsNullOrEmpty(def.desireWhisper) ? def.desireWhisper : offer.text);
            Text(root, "desire-penalty", "");
            root.Q("desire-penalty").style.display = DisplayStyle.None;
            if (!string.IsNullOrEmpty(T.absorbButton)) root.Q<Button>("absorb").text = T.absorbButton;
            if (!string.IsNullOrEmpty(T.refuseButton)) root.Q<Button>("refuse").text = T.refuseButton;
            Text(root, "absorb-feel", T.absorbFeel ?? "");
            Text(root, "refuse-feel", T.refuseFeel ?? "");
            ShowDialog("desire");
        }

        // 29차: 상점 = 한 줄씩 세로 목록(ShopRow.uxml 복제) + 금화 리롤. 진열(물품 · 조각)은 GameController 가 무작위로 정한다.
        // 물품 줄 key = ware.id, 조각 줄 key = "piece:" + 종류. 팔림, 금화 부족도 눌러서 상인이 대답하게 (누를 수는 있고 흐리게만)
        Action shopRerollAction;

        public void ShowShop(IList<WareDef> wares, IList<int> pieces, Func<WareDef, int> warePrice, Func<int, int> piecePrice, Func<string, bool> sold,
            string saleWare, int gold, string saleLabel, int rerollCost, Action<string> buy, Action reroll)
        {
            Text(root, "sale-label", saleLabel);
            var list = root.Q<ScrollView>("wares");
            Vector2 scroll = list.scrollOffset;
            list.Clear();
            foreach (WareDef w in wares)
            {
                bool done = sold(w.id);
                int cost = warePrice(w);
                Button row = ShopRow(list, w.icon, null, w.name, w.text, done ? T.soldOut : string.Format(T.price, cost), () => buy(w.id));
                row.EnableInClassList("ware-dim", done || gold < cost);
                row.EnableInClassList("sale", !done && w.id == saleWare);
            }
            foreach (int kind in pieces)
            {
                PieceDef def = db.gear.pieces[kind];
                SetDef set = PieceSet(def);
                string key = "piece:" + kind;
                bool done = sold(key);
                int cost = piecePrice(kind);
                Color rank = RankColor(def);
                string tag = $"<color=#{ColorUtility.ToHtmlStringRGB(NameColor(rank))}>{db.gear.rankNames[def.cost]}</color>  {set?.name}";
                Button row = ShopRow(list, def.icon, tag, def.name, PieceEffectText(def) ?? "", done ? T.soldOut : string.Format(T.price, cost), () => buy(key));
                row.EnableInClassList("ware-dim", done || gold < cost);
                if (set != null) row.Q("frame").style.borderTopColor = row.Q("frame").style.borderBottomColor = row.Q("frame").style.borderLeftColor = row.Q("frame").style.borderRightColor = set.color;
            }
            Button rerollButton = root.Q<Button>("shop-reroll");
            if (shopRerollAction == null) rerollButton.clicked += () => shopRerollAction?.Invoke();
            shopRerollAction = reroll;
            rerollButton.text = string.Format(string.IsNullOrEmpty(T.shopReroll) ? "{0}" : T.shopReroll, rerollCost);
            rerollButton.EnableInClassList("ware-dim", gold < rerollCost);
            ShowDialog("shop");
            list.scrollOffset = scroll;
        }

        Button ShopRow(VisualElement container, Sprite icon, string tag, string name, string text, string price, Action onClick)
        {
            var row = (Button)Slot(shopRow, "row");
            Icon(row.Q("icon"), icon);
            Text(row, "tag", tag ?? "");
            row.Q("tag").style.display = string.IsNullOrEmpty(tag) ? DisplayStyle.None : DisplayStyle.Flex;
            Text(row, "name", name);
            Text(row, "text", text ?? "");
            Text(row, "price", price);
            row.clicked += onClick;
            container.Add(row);
            return row;
        }

        public void SetSaleLabel(string text) => Text(root, "sale-label", text);

        // 쉬어가는 라운드의 아티팩트(재봉 조각) 3택 1
        void SetReroll(string name, bool available)
        {
            var button = root.Q<Button>(name);
            button.text = available ? T.reroll : T.rerollUsed;
            button.SetEnabled(available);
        }

        // 등반 중 재봉 상자: 안내 문구를 보여 준다 (닫기 버튼·Esc·I 는 전투로 돌아간다).
        public void SetInventoryInRun(bool inRun)
        {
            Label note = root.Q<Label>("inventory-run-note");
            note.text = T.inventoryInRun;
            Show(note, inRun);
        }

        public void ShowArtifacts(int floor, IEnumerable<int> kinds, Action<int> pick, bool canReroll)
        {
            SetReroll("reroll-artifact", canReroll);
            shines.Clear();
            Text(root, "artifact-eyebrow", string.Format(T.artifactEyebrow, floor));
            VisualElement container = root.Q("artifacts");
            container.Clear();
            foreach (int kind in kinds) PieceOfferCard(container, kind, () => pick(kind));
            ShowDialog("artifact");
            StartEntrances(container);   // 22차-ui-fixes: 레전더리 카드 번쩍 (GameUI.Entrance.cs)
        }

        // 조각 하나를 퍼즐 카드로 (쉬어가기 탑 아이템 창, 15차 허브 상인 단추 상점이 같이 쓴다)
        Button PieceOfferCard(VisualElement container, int kind, Action onClick)
        {
            PieceDef def = db.gear.pieces[kind];
            SetDef set = PieceSet(def);
            string effect = PieceEffectText(def) ?? "";   // 28차-frame: 죄종 조각은 특성 문구만 (기본 능력치 없음)
            // 23차: 카드 아래 "N칸 조각, 세트: 보너스" 줄과 소개 글은 쓰지 않는다 (세트는 띠, 효과는 effect 에 이미 있음)
            // 24차: 카드 색(종이·돌기·아이콘 테두리·띠)은 세트 색. 등급 색은 띠의 등급 글씨(일반 회색 · 레어 하늘색 · 유니크 노란색 · 레전더리 붉은색)에만.
            Color[] ranks = db.gear.rankColors;
            Color rankColor = ranks != null && def.cost < ranks.Length ? ranks[def.cost] : set.color;
            // 띠: 등급(등급 색 글씨) + 세트 이름(기본 크림색 글씨). 글자 전체에 검은 테두리(.puzzle-tag)를 둘러 어떤 띠 색에서도 읽히게.
            string rankTag = $"<color=#{ColorUtility.ToHtmlStringRGB(NameColor(rankColor))}>{db.gear.rankNames[def.cost]}</color>";
            Button card = PuzzleCard(container, set.color, def.icon, $"{rankTag}  {set.name}", def.name, effect, null, onClick);
            card.AddToClassList($"rank-{def.cost}");
            // 띠 종이는 누런 양피지라 흰빛을 섞으면 푸른 세트(나태)가 올리브색이 된다 → 세트 색을 그대로 물들인다
            card.Q("band").style.unityBackgroundImageTintColor = set.color;
            float shine = db.gear.rankShine != null && def.cost < db.gear.rankShine.Length ? db.gear.rankShine[def.cost] : 0;
            VisualElement band = card.Q("shine");
            band.style.display = shine > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (shine > 0) shines.Add((card, band, shine, shines.Count * .37f, rankColor));
            VisualElement shape = card.Q("shape");
            shape.style.display = DisplayStyle.Flex;
            PieceIcon(shape, def.shape.ToList(), set.color);
            shape.style.scale = new Scale(new Vector2(1.6f, 1.6f));
            shape.AddToClassList("offer-shape");   // 29차: 1.6배로 커진 만큼 효과 글자에서 떼어 아래로 (Main.uss)
            // 아이콘이 아직 없으면 조각 모양만 크게 보여 준다
            if (def.icon == null) card.Q("frame").style.display = DisplayStyle.None;
            return card;
        }

        // 19차: 모이라(의식)와 단추(들고 갈 수 늘리기)가 같은 확인 창을 쓴다. 비어 있는 문구는 UXML 처음 문구 그대로.
        string upgradeEyebrow0, upgradeTitle0, upgradeButton0;

        public void ShowUpgradeConfirm(string eyebrow, string title, string body, string confirm)
        {
            Label e = root.Q<Label>("upgrade-eyebrow"), t = root.Q<Label>("upgrade-title");
            Button b = root.Q<Button>("confirm-upgrade");
            upgradeEyebrow0 ??= e.text; upgradeTitle0 ??= t.text; upgradeButton0 ??= b.text;
            e.text = string.IsNullOrEmpty(eyebrow) ? upgradeEyebrow0 : eyebrow;
            t.text = string.IsNullOrEmpty(title) ? upgradeTitle0 : title;
            b.text = string.IsNullOrEmpty(confirm) ? upgradeButton0 : confirm;
            Text(root, "upgrade-text", body);
            ShowDialog("upgrade");
        }

        // ---------------------------------------------------------------- rooms

        public void RenderSummary(Outcome outcome, int floor, int kills, int shards)
        {
            Text(summary, "summary-title", outcome switch
            {
                Outcome.Clear => T.summaryClear, Outcome.Dead => T.summaryDead, Outcome.Absorbed => T.summaryAbsorbed, _ => T.summaryRetreat,
            });
            Text(summary, "summary-body", string.Format(T.summaryBody, floor, kills, shards));
            VisualElement vfx = summary.Q("summary-vfx");
            Texture2D image = outcome == Outcome.Clear ? stitchVfx : outcome == Outcome.Absorbed ? bossVfx : null;
            vfx.style.backgroundImage = image != null ? new StyleBackground(image) : StyleKeyword.None;
        }

        // 19차 모이라 카드 창: GameUI.Moira.cs

        // ---------------------------------------------------------------- 재봉 상자
        // 판 = 칸 버튼(누르기·호버) 위에 조각 그림 층(board-pieces)과 반투명 미리보기 층(board-ghost)을 겹친다.
        // 조각 한 칸 = Slots.uxml piece-tile 복제: 종이·테두리 마스크(k{n}, MaskKey) · 바깥 변 바늘땀 · 매듭 · 아이콘.

        // 장착 바느질: 조각이 툭 놓이고(Drop) → 바늘이 한 땀(StitchPx)씩 종이를 들락날락하며 둘레를 돌고 → 매듭이 톡(Knot)
        const float SewDrop = .16f, SewStitch = .05f, SewKnot = .32f, StitchPx = 18f;
        const float HoldTime = .28f, DragSlop = 14f;   // 꾹 누르기: 이만큼 누르고 있거나 이만큼 끌면 집어 든다
        static readonly Vector2Int[] Normal = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };   // 위·오른·아래·왼 (판 아래로 y 증가)
        static readonly Vector2Int[] Tangent = { new(1, 0), new(0, 1), new(-1, 0), new(0, -1) };  // 시계 방향으로 도는 방향
        static readonly string[] SeamNames = { "seam-t", "seam-r", "seam-b", "seam-l" };

        class Seam
        {
            public VisualElement box, thread;
            public Vector2 origin, from, to;          // 칸의 판 좌표, 바늘땀 시작·끝(판 좌표 px, 바늘 진행 방향)
            public float length, thick;
            public bool horizontal;
            public Vector2Int edgeFrom, edgeTo;       // 격자 꼭짓점 (둘레 순서 잇기용)
        }

        class PieceArt
        {
            public int id;
            public readonly List<VisualElement> tiles = new();
            public readonly List<Seam> seams = new();    // 둘레를 도는 순서
            public readonly List<(VisualElement shine, float x)> shines = new();
            public readonly List<VisualElement> sparkles = new();
            public VisualElement mark;   // 회전 중심 칸의 아이템 아이콘
            public float width, perimeter;
            public Vector2 center;       // 조각 가운데(판 좌표) — 놓일 때·당길 때 이 점을 기준으로 움직인다
            public readonly List<VisualElement> parts = new();   // 함께 움직이는 칸 그림·아이콘
        }

        // 서로 다른 두 조각이 맞닿은 한 칸 길이의 경계 (홈 + 건너 잇는 땀). from → to 가 바느질 방향.
        sealed class Join
        {
            public int a, b;
            public VisualElement box, art;
            public Vector2 from, to;
            public bool vertical;
            public float length;
        }

        readonly List<PieceArt> boardArt = new();
        readonly List<Join> joins = new();
        readonly List<VisualElement> sparks = new();
        Vector2 dropFrom, pendingDrop;   // 끌어 놓은 조각이 손끝 자리 → 칸 자리로 미끄러져 들어가는 시작 어긋남
        int dragTurns, dragBuiltId = -1, dragBuiltTurns = -1;
        float dragBuiltPitch;
        readonly Dictionary<Vector2Int, int> boardIds = new();   // 판 칸 → 그 칸의 조각 id
        int sewId = -1, boardWidth, boardHeight;
        float sewStart, pitch;
        bool holdingPiece;
        // 꾹 눌러 끌기 상태
        int pressId = -1, dragId = -1, pressPointer;
        float pressTime;
        Vector2 pressPos, pointerPos;
        bool dragging;

        Color RankColor(PieceDef def)
        {
            Color[] ranks = db.gear.rankColors;
            return ranks != null && def.cost < ranks.Length ? ranks[def.cost] : PieceSet(def).color;
        }

        // 22차: 신화 도안은 세트가 없다(set 빈 문자열, 맞닿은 세트마다 1개로 셈). 세트 자리에 등급 이름 '신화'와 등급 색을 쓴다.
        SetDef mythicSet;
        SetDef PieceSet(PieceDef def)
        {
            SetDef set = db.Set(def.set);
            if (set != null) return set;
            if (mythicSet == null)
            {
                string[] names = db.gear.rankNames;
                Color[] colors = db.gear.rankColors;
                int rank = Mathf.Max(def.cost, Mythic.Rank);
                mythicSet = new SetDef
                {
                    id = "", thresholds = new int[0],
                    name = names != null && rank < names.Length ? names[rank] : "",
                    color = colors != null && rank < colors.Length ? colors[rank] : Color.gray,
                };
            }
            return mythicSet;
        }

        static string Amount(float value) => value < 1 ? $"{Mathf.RoundToInt(value * 100)}%" : value.ToString("0.##");
        static string Percent(float value) => $"{Mathf.RoundToInt(value * 100)}%";   // 27차: 비율 (1 = 100%)

        // 28차-frame 조각 효과 문구: 특성(trait) 문구가 있으면 그것, 없으면 기본 능력치(값이 0 이 아닐 때) + 고유 효과. 다 없으면 null
        string PieceEffectText(PieceDef def)
        {
            string trait = SinText.Trait(def);
            string stat = def.value != 0 ? string.Format(T.pieceEffect, T.statNames[(int)def.stat], Amount(def.value)) : null;
            string unique = UniqueText(def);
            string text = string.Join("\n", new[] { trait, stat, unique }.Where(t => !string.IsNullOrEmpty(t)));
            return text.Length > 0 ? text : null;
        }

        // 고유 효과 한 줄: "★ 벼랑 끝 — 체력 30% 이하일 때 당기기 피해 +60%" (없으면 null)
        string UniqueText(PieceDef def)
        {
            if (def.effect == ItemEffect.None || db.gear.effectTexts == null) return null;
            ItemEffectText text = System.Array.Find(db.gear.effectTexts, t => t.effect == def.effect);
            if (text == null) return null;
            return $"★ {text.name} — " + string.Format(text.text, text.valuePercent ? Percent(def.effectValue) : Amount(def.effectValue), text.paramPercent ? Percent(def.effectParam) : Amount(def.effectParam));
        }

        public void RenderInventory(Profile profile, int? selected, int turns, BoardMode mode = null)
        {
            mode ??= new BoardMode();
            boardMode = mode;
            var (width, height, limit) = Gear.Dimensions(db, profile);
            List<PlacedPiece> placed = Gear.Placed(db, profile);
            Text(inventory, "inventory-header", string.Format(T.inventoryHeader, width, height, placed.Sum(p => Unlocks.Cost(db, profile, p)), limit));
            if (game.Run == null) SetOutgameBoardTexts(profile, placed.Count, mode);   // 19차: 챙기기 판, 줄 고르기 판 (GameUI.Board.cs)
            OwnedItem holding = game.ItemFor(selected);
            holdingPiece = holding != null;
            dragTurns = turns;
            HideTip();

            // 칸: 누르기·호버만 맡는 바탕 (조각 그림은 위 층)
            VisualElement board = inventory.Q("board");
            board.Clear();
            cells.Clear();
            pitch = Mathf.Floor(Mathf.Min(560f / width, (game.Run != null ? 560f : 640f) / height));   // 23차: 등반 중에는 판 아래 포션 줄 자리만큼 낮게   // 19차: 가로 줄을 붙여 판이 길어져도 화면 안에
            boardWidth = width;
            boardHeight = height;
            boardIds.Clear();
            foreach (PlacedPiece p in placed) foreach (Vector2Int c in p.cells) boardIds[c] = p.Id;
            board.style.width = pitch * width;
            board.style.height = pitch * height;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var cell = (Button)Slot(slots, "cell");
                    var at = new Vector2Int(x, y);
                    cell.style.width = pitch - 4;
                    cell.style.height = pitch - 4;
                    // 20차: 줄바꿈(flex-wrap)에 맡기지 않고 자리를 정한다 (8칸 너비에서 반올림으로 7칸씩 줄바꿈되던 문제)
                    cell.style.position = Position.Absolute;
                    cell.style.left = x * pitch;
                    cell.style.top = y * pitch;
                    PlacedPiece occupying = placed.FirstOrDefault(p => p.cells.Contains(at));
                    cell.EnableInClassList("filled", occupying != null);
                    cell.text = "";
                    cell.clicked += () => game.ClickCell(at.x, at.y);
                    cell.RegisterCallback<PointerEnterEvent>(e =>
                    {
                        if (dragging) return;
                        game.HoverCell(at);
                        if (occupying != null && !holdingPiece) ShowTip(occupying.def, e.position);
                    });
                    cell.RegisterCallback<PointerMoveEvent>(e => MoveTip(e.position));
                    cell.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
                    board.Add(cell);
                    cells[at] = cell;
                }
            }

            DrawBadges(profile, width, height);   // 21차: 강화한 칸 "+N" (GameUI.Board.cs)

            // 판 위 조각 그림
            VisualElement layer = inventory.Q("board-pieces");
            layer.Clear();
            boardArt.Clear();
            // 같은 세트(같은 색) 조각이 맞닿으면 종이 명암을 달리해 서로 다른 영역으로 보이게 한다 (이웃과 겹치지 않는 명암 고르기)
            var tone = new Dictionary<int, int>();
            foreach (PlacedPiece piece in placed)
            {
                var used = new HashSet<int>();
                foreach (Vector2Int c in piece.cells)
                    for (int d = 0; d < 4; d++)
                        if (boardIds.TryGetValue(c + Normal[d], out int other) && other != piece.Id && tone.TryGetValue(other, out int t)
                            && placed.First(p => p.Id == other).def.set == piece.def.set) used.Add(t);
                tone[piece.Id] = Enumerable.Range(0, 3).First(t => !used.Contains(t) || t == 2);
            }
            foreach (PlacedPiece piece in placed)
            {
                PieceArt art = BuildPiece(layer, piece.def, piece.cells, piece.Id, new Vector2Int(piece.placement.x, piece.placement.y), tone[piece.Id]);
                if (piece.Id == selected) foreach (VisualElement tile in art.tiles) tile.AddToClassList("selected");
                if (piece.Id == dragId) foreach (VisualElement part in art.parts) part.style.opacity = .3f;   // 끌고 있는 조각의 원래 자리는 흐리게
                boardArt.Add(art);
            }
            // 서로 다른 조각이 맞닿은 경계: 어두운 홈 + 건너 잇는 땀 (붙어 있지만 다른 영역)
            float joinWidth = Mathf.Round(pitch / 3f);
            joins.Clear();
            foreach (var (c, id) in boardIds)
            {
                for (int d = 1; d <= 2; d++)
                {
                    if (!boardIds.TryGetValue(c + Normal[d], out int other) || other == id) continue;
                    if (dragging && (id == dragId || other == dragId)) continue;   // 집어 든 조각은 이음이 풀린 채
                    VisualElement box = Slot(slots, "piece-join");
                    bool vertical = d == 1;
                    box.AddToClassList(vertical ? "piece-join-v" : "piece-join-h");
                    VisualElement art = box.Q("join-art");
                    art.style.width = vertical ? joinWidth : pitch;
                    art.style.height = vertical ? pitch : joinWidth;
                    var join = new Join
                    {
                        a = id, b = other, box = box, art = art, vertical = vertical, length = pitch,
                        from = vertical ? new Vector2((c.x + 1) * pitch, c.y * pitch) : new Vector2(c.x * pitch, (c.y + 1) * pitch),
                    };
                    join.to = join.from + (vertical ? new Vector2(0, pitch) : new Vector2(pitch, 0));
                    SetJoin(join, 1, joinWidth);
                    joins.Add(join);
                    layer.Add(box);
                }
            }
            if (boardArt.All(a => a.id != sewId)) sewId = -1;
            ApplySew();
            inventory.Q("board-ghost").Clear();
            inventory.Q("board-ghost").RemoveFromClassList("paper");
            DrawPickLayer(profile, width, height);   // 19차 줄 고르기: 강화한 줄 표시, 확장 가장자리 띠

            // 목록: 아이콘 · 퍼즐 모양 슬롯 · 이름(오른쪽 끝). 아이템은 모두 고유해서 개수는 없다. 장착한 것 먼저, 등급 높은 순.
            var stash = inventory.Q<ScrollView>("stash");
            stash.Clear();
            float rowHeight = Mathf.Round(pitch * 1.3f);
            stash.style.maxHeight = Mathf.Max(pitch * height, (rowHeight + 4) * 4);   // 최소 4줄은 보이게
            stash.style.display = mode.pick != null ? DisplayStyle.None : DisplayStyle.Flex;   // 줄 고르기 중에는 목록 없음
            StashSort sort = game.Profile?.stashSort ?? StashSort.Grade;   // 21차: 오른쪽 위 정렬 버튼 (등반 중에도 실제 프로필의 선택)
            var rows = Gear.SortStash(db, profile.items, i => placed.Any(p => p.Id == i.id), sort);
            DrawSortButton(sort, mode.pick == null);
            if (mode.pick == null && mode.offers != null) rows.AddRange(mode.offers.OrderByDescending(i => Gear.Def(db, i).cost));   // 19차: 단추 진열 (놓으면 삼)
            foreach (OwnedItem item in rows)
            {
                PieceDef def = Gear.Def(db, item);
                PlacedPiece placement = placed.FirstOrDefault(p => p.Id == item.id);
                bool offer = mode.offers != null && mode.offers.Contains(item);
                var button = (Button)Slot(pieceButton, "piece");
                button.AddToClassList($"rank-{def.cost}");
                button.EnableInClassList("selected", item.id == selected);
                button.EnableInClassList("equipped", placement != null);
                button.style.height = rowHeight;
                // 줄 바탕 종이와 퍼즐 모양 = 세트 색, 이름 = 등급 색(잉크 외곽선)
                Color setColor = PieceSet(def).color;
                button.style.unityBackgroundImageTintColor = SetPaperTint(setColor);
                Icon(button.Q("icon"), def.icon);
                List<Vector2Int> shape = Gear.Shape(db, item, item.id == selected ? turns : placement?.placement.turns ?? 0);
                MiniShape(button.Q("shape"), shape, Color.Lerp(setColor, Color.white, .25f), 16);   // 바탕보다 밝게
                Text(button, "name", def.name);
                button.Q<Label>("name").style.color = NameColor(RankColor(def));
                Text(button, "set", PieceSet(def).name);   // 이름 위 세트 이름 (세트 색)
                button.Q<Label>("set").style.color = Color.Lerp(setColor, Color.white, .3f);
                Text(button, "state", offer ? string.Format(db.hub.priceFormat, mode.price?.Invoke(item.kind) ?? 0) : placement != null ? T.equipped : "");
                button.EnableInClassList("offer", offer);
                button.EnableInClassList("short", offer && profile.shards < (mode.price?.Invoke(item.kind) ?? 0));
                // 등급 꼬리표: 등급 색 바탕 + 같은 색의 어두운 글씨
                Label rankTag = button.Q<Label>("rank");
                rankTag.text = db.gear.rankNames[def.cost];
                rankTag.style.backgroundColor = RankColor(def);
                rankTag.style.color = def.cost >= 4 ? new Color(1f, .95f, .88f) : Color.Lerp(RankColor(def), Color.black, .72f);
                int id = item.id;
                button.userData = id;   // 꾹 눌러 끌기에서 어떤 아이템인지
                button.clicked += () => game.SelectPiece(id);
                button.RegisterCallback<PointerEnterEvent>(e => ShowTip(def, e.position));
                button.RegisterCallback<PointerMoveEvent>(e => MoveTip(e.position));
                button.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
                stash.Add(button);
            }

            RenderSets(Gear.Stats(db, profile));
            if (dragging)   // 끄는 중 회전(R)해도 손끝 조각·미리보기 유지
            {
                RenderDragPiece();
                game.HoverCell(BoardCell(pointerPos));
            }
            inventory.Q<Button>("rotate").SetEnabled(holding != null);
            Show(inventory.Q<Button>("rotate"), mode.pick == null);
            RenderPotionRow();   // 23차: 판 아래 포션 칸 (GameUI.Potions.cs)
        }

        // 22차 세트 목록: 판에 가진 세트만(맞닿아 세는 조각 1개 이상, 신화 도안은 맞닿은 세트마다 1개, Gear.Stats 그대로).
        // 이름은 죄종 색 글씨. 켜진 세트는 "이름 (개수)" + 지금 단계 효과 짧게(set.brief), 첫 단계에 못 미친 세트는 흐린 이름과 회색 "(개수/필요)" 한 줄.
        // 단계별 긴 효과와 설명은 줄에 마우스를 올리면 뜨는 set-tip 창에. 켜진 세트가 위로(메인 → 부가 → 꺼진 세트).
        void RenderSets(GearStats stats)
        {
            setTipStats = stats;
            VisualElement list = inventory.Q("set-list");
            list.Clear();
            List<SetDef> shown = db.gear.sets.Where(s => stats.groups[s.id].size > 0)
                .OrderBy(s => { int i = stats.sets.FindIndex(a => a.def == s); return i < 0 ? 99 : i; })
                .ThenByDescending(s => stats.groups[s.id].tier).ThenByDescending(s => stats.groups[s.id].size).ToList();
            Show(inventory.Q("set-empty"), shown.Count == 0);
            foreach (SetDef set in shown)
            {
                SetGroup group = stats.groups[set.id];
                bool on = group.tier > 0;
                VisualElement entry = Slot(slots, "set-entry");
                entry.EnableInClassList("active", on);
                entry.EnableInClassList("off", !on);
                entry.style.borderLeftColor = on ? set.color : new Color(0, 0, 0, 0);
                Text(entry, "set-name", set.name);
                entry.Q<Label>("set-name").style.color = SetNameColor(set, on);
                Text(entry, "set-count", on ? string.Format(T.setListCount, group.size) : string.Format(T.setListNeed, group.size, set.thresholds[0]));
                // 16차: 메인 속성(판에 조각이 가장 많은 켜진 세트, 모든 공격) / 부가 속성(procCharge 타마다 발동). 목록은 짧은 꼬리표, 긴 글은 창에
                int rank = stats.sets.FindIndex(s => s.def == set);
                Label role = entry.Q<Label>("set-role");
                role.text = rank < 0 ? "" : rank == 0 ? T.setMainTag : T.setSubTag;
                role.style.display = rank < 0 ? DisplayStyle.None : DisplayStyle.Flex;
                role.style.backgroundColor = rank == 0 ? Color.Lerp(set.color, Color.white, .35f) : new Color(.62f, .56f, .52f);
                Text(entry, "set-brief", on ? SetTierText(set, group.tier - 1, true) : "");
                entry.Q("set-brief").style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                string id = set.id;
                entry.RegisterCallback<PointerEnterEvent>(e => ShowSetTip(id, e.position));
                entry.RegisterCallback<PointerMoveEvent>(e => { if (setTipId != id) ShowSetTip(id, e.position); else MoveSetTip(e.position); });
                entry.RegisterCallback<PointerLeaveEvent>(_ => HideSetTip());
                list.Add(entry);
            }
            // 다시 그려도 올려 둔 창은 새 값으로 (그 세트가 판에서 사라졌으면 닫음)
            if (setTipId != null)
            {
                if (shown.Any(s => s.id == setTipId)) ShowSetTip(setTipId, setTipPos);
                else HideSetTip();
            }
        }

        // 켜진 세트 이름은 죄종 색을 밝혀 또렷하게, 못 미친 세트는 같은 색조를 회색 쪽으로 흐리게
        static Color SetNameColor(SetDef set, bool on)
        {
            Color c = NameColor(Color.Lerp(set.color, Color.white, .3f));
            return on ? c : Color.Lerp(c, new Color(.36f, .33f, .32f), .6f);
        }

        // 단계 i(0부터) 효과: "분노 피해 +2, 화상 초당 2". brief = 목록용 짧은 문구(set.brief, 없으면 effectText)
        // 28차-frame: 단계 표(set.tiers[i].text, brief)가 있으면 그것 (SinText.Format: {0} {0%} {h}). 8개 새 능력은 창에서 따로
        string SetTierText(SetDef set, int i, bool brief)
        {
            SetTier tier = set.tiers != null && i >= 0 && i < set.tiers.Length ? set.tiers[i] : null;
            if (tier != null && !string.IsNullOrEmpty(tier.text))
                return SinText.Format(brief && !string.IsNullOrEmpty(tier.brief) ? tier.brief : tier.text, tier.values, tier.hits);
            string text = string.Format(T.pieceEffect, set.bonus, Amount(set.damagePerTier * (i + 1)));
            string extra = brief && !string.IsNullOrEmpty(set.brief) ? set.brief : set.effectText;
            if (!string.IsNullOrEmpty(extra)) text += ", " + string.Format(extra, Amount(set.effectPerTier * (i + 1)), Amount(set.extra * (i + 1)));   // 22차 {1} = extra × 단계
            return text;
        }

        // ---------------------------------------------------------------- 22차 세트 정보 창 (세트 줄에 마우스를 올리면)

        string setTipId;
        Vector2 setTipPos;
        GearStats setTipStats;
        bool setTipHooked;

        void ShowSetTip(string id, Vector2 panelPos)
        {
            if (setTipStats == null || !setTipStats.groups.TryGetValue(id, out SetGroup group)) return;
            VisualElement tip = inventory.Q("set-tip");
            if (!setTipHooked)   // 글 길이로 창 크기가 바뀌면 다시 화면 안으로
            {
                tip.RegisterCallback<GeometryChangedEvent>(_ => { if (setTipId != null) MoveSetTip(setTipPos); });
                setTipHooked = true;
            }
            SetDef set = db.Set(id);
            setTipId = id;
            Text(tip, "set-tip-name", set.name);
            tip.Q<Label>("set-tip-name").style.color = SetNameColor(set, true);
            int next = set.thresholds.FirstOrDefault(t => t > group.size);
            Text(tip, "set-tip-count", next > 0 ? string.Format(T.setProgress, group.size, next) : string.Format(T.setProgressMax, group.size));
            int rank = setTipStats.sets.FindIndex(s => s.def == set);
            Label role = tip.Q<Label>("set-tip-role");
            role.text = rank < 0 ? "" : rank == 0 ? T.setMain : string.Format(T.setSub, set.procCharge);
            role.style.display = rank < 0 ? DisplayStyle.None : DisplayStyle.Flex;
            role.style.color = rank == 0 ? Color.Lerp(set.color, Color.white, .45f) : new Color(.78f, .71f, .65f);
            Text(tip, "set-tip-desc", set.description ?? "");
            tip.Q("set-tip-desc").style.display = string.IsNullOrEmpty(set.description) ? DisplayStyle.None : DisplayStyle.Flex;
            // 단계마다 한 줄 "(2) 분노 피해 +2, 화상 초당 2, ..." 달성한 단계는 흰색, 못 달성한 단계는 회색
            VisualElement tiers = tip.Q("set-tip-tiers");
            tiers.Clear();
            for (int i = 0; i < set.thresholds.Length; i++)
            {
                VisualElement line = Slot(slots, "set-tip-tier");
                Text(line, "need", string.Format(T.setTierLine, set.thresholds[i]));   // "(2)" 칸 (긴 효과가 줄바꿈돼도 숫자 아래로 안 들어가게 나눔)
                string effect = SetTierText(set, i, false);
                SetTier row = set.tiers != null && i < set.tiers.Length ? set.tiers[i] : null;
                if (row != null && row.power && !string.IsNullOrEmpty(set.powerName)) effect += $"\n★ {set.powerName} — {set.powerText}";   // 28차-frame: 8개 새 능력
                Text(line, "effect", effect);
                line.EnableInClassList("done", i < group.tier);
                tiers.Add(line);
            }
            Show(tip, true);
            MoveSetTip(panelPos);
        }

        void MoveSetTip(Vector2 panelPos)
        {
            setTipPos = panelPos;
            VisualElement tip = inventory.Q("set-tip");
            if (tip.ClassListContains("hidden")) return;
            Vector2 p = inventory.WorldToLocal(panelPos);
            float w = float.IsNaN(tip.layout.width) || tip.layout.width < 1 ? 540 : tip.layout.width;
            float h = float.IsNaN(tip.layout.height) || tip.layout.height < 1 ? 260 : tip.layout.height;
            // 목록을 가리지 않게 세트 패널 오른쪽 바깥에 붙인다 (높이는 마우스 줄에 맞춤)
            float panelRight = inventory.WorldToLocal(inventory.Q("sets").worldBound.max).x;
            float x = Mathf.Max(p.x + 28, panelRight + 12), y = p.y - 30;
            if (x + w > inventory.layout.width - 8) x = p.x - w - 20;
            if (y + h > inventory.layout.height - 8) y = inventory.layout.height - h - 8;
            tip.style.left = Mathf.Max(8, x);
            tip.style.top = Mathf.Max(8, y);
        }

        void HideSetTip()
        {
            setTipId = null;
            Show(inventory.Q("set-tip"), false);
        }

        // 조각 그림 한 벌을 판 좌표(칸 목록)로 만든다.
        // pivot = 회전 중심 칸의 판 좌표 (아이콘이 이 칸 슬롯 가운데에 놓인다)
        // tone: 0 그대로 · 1 밝게 · 2 어둡게 (맞닿은 같은 세트 조각끼리 구분)
        PieceArt BuildPiece(VisualElement layer, PieceDef def, List<Vector2Int> cellList, int id, Vector2Int pivot, int tone = 0)
        {
            var art = new PieceArt { id = id };
            var set = new HashSet<Vector2Int>(cellList);
            float inset = Mathf.Round(pitch * .14f);   // 바늘땀: 찢긴 가장자리와 칸 슬롯(slot_frame) 사이
            float thick = Mathf.Max(3, Mathf.Round(pitch * .055f));
            Color fill = PieceSet(def).color;   // 11차: 판 위 조각 종이 = 세트 색 (등급은 테두리·실·장식이 맡는다)
            if (tone == 1) fill = Color.Lerp(fill, Color.white, .2f);
            else if (tone == 2) fill = Color.Lerp(fill, Color.black, .16f);
            int minX = cellList.Min(c => c.x), maxX = cellList.Max(c => c.x);
            int minY = cellList.Min(c => c.y), maxY = cellList.Max(c => c.y);
            art.width = (maxX - minX + 1) * pitch;
            art.center = new Vector2((minX + maxX + 1) * .5f * pitch, (minY + maxY + 1) * .5f * pitch);
            // 매듭은 맨 위·왼쪽 칸, 아이콘은 회전 중심 칸 슬롯의 정사각형 가운데
            Vector2Int knotCell = cellList.OrderBy(c => c.y).ThenBy(c => c.x).First();
            Vector2 center = new((pivot.x + .5f) * pitch, (pivot.y + .5f) * pitch);
            Vector2Int lastCell = cellList.OrderByDescending(c => c.y).ThenByDescending(c => c.x).First();
            var seams = new List<Seam>();
            foreach (Vector2Int c in cellList)
            {
                VisualElement tile = Slot(slots, "piece-tile");
                tile.AddToClassList($"rank-{def.cost}");
                Vector2 origin = new(c.x * pitch, c.y * pitch);
                tile.style.left = origin.x;
                tile.style.top = origin.y;
                tile.style.width = pitch;
                tile.style.height = pitch;
                int bits = MaskKey(set, c) & 15;
                tile.Q("paper").AddToClassList($"k{MaskKey(set, c)}");
                tile.Q("edge").AddToClassList($"k{MaskKey(set, c)}");
                tile.Q("paper").style.unityBackgroundImageTintColor = fill;
                for (int d = 0; d < 4; d++)
                {
                    VisualElement box = tile.Q(SeamNames[d]);
                    if ((bits & (1 << d)) == 0) { box.style.display = DisplayStyle.None; continue; }
                    Vector2Int n = Normal[d], t = Tangent[d];
                    // 모서리: 이웃이 없으면 안쪽에서 꺾이고(볼록), 이웃과 대각선이 다 있으면 바깥으로 이어진다(오목)
                    float startExt = set.Contains(c - t) ? (set.Contains(c - t + n) ? -inset : 0) : inset;
                    float endExt = set.Contains(c + t) ? (set.Contains(c + t + n) ? -inset : 0) : inset;
                    Vector2 a, b;
                    switch (d)
                    {
                        case 0: a = new(startExt, inset); b = new(pitch - endExt, inset); break;
                        case 1: a = new(pitch - inset, startExt); b = new(pitch - inset, pitch - endExt); break;
                        case 2: a = new(pitch - startExt, pitch - inset); b = new(endExt, pitch - inset); break;
                        default: a = new(inset, pitch - startExt); b = new(inset, endExt); break;
                    }
                    var seam = new Seam
                    {
                        box = box, thread = box.Q("thread"), origin = origin, from = origin + a, to = origin + b,
                        length = Vector2.Distance(a, b), thick = thick, horizontal = d % 2 == 0,
                    };
                    seam.edgeFrom = d switch { 0 => c, 1 => c + new Vector2Int(1, 0), 2 => c + Vector2Int.one, _ => c + new Vector2Int(0, 1) };
                    seam.edgeTo = seam.edgeFrom + t;
                    seam.thread.style.width = seam.horizontal ? seam.length : thick;
                    seam.thread.style.height = seam.horizontal ? thick : seam.length;
                    seams.Add(seam);
                    SetSeam(seam, 1);
                }
                VisualElement knot = tile.Q("knot");
                knot.style.display = c == knotCell ? DisplayStyle.Flex : DisplayStyle.None;
                knot.style.backgroundColor = RankColor(def);   // 종이가 세트 색이므로 매듭은 등급 색
                tile.Q("ornament").style.display = def.cost >= 3 && c == lastCell ? DisplayStyle.Flex : DisplayStyle.None;
                VisualElement sparkle = tile.Q("sparkle");
                bool sparkles = def.cost >= 4 && (c == knotCell || c == lastCell);
                sparkle.style.display = sparkles ? DisplayStyle.Flex : DisplayStyle.None;
                if (sparkles) art.sparkles.Add(sparkle);
                VisualElement shine = tile.Q("shine");
                shine.style.display = def.cost >= 4 ? DisplayStyle.Flex : DisplayStyle.None;
                if (def.cost >= 4) art.shines.Add((shine, (c.x - minX) * pitch));
                tile.style.transformOrigin = new TransformOrigin(art.center.x - origin.x, art.center.y - origin.y);
                art.tiles.Add(tile);
                art.parts.Add(tile);
                layer.Add(tile);
            }
            if (def.icon != null)
            {
                art.mark = Slot(slots, "piece-mark");
                float size = pitch * .5f;   // 슬롯 홈(칸의 56%) 안에 들어가는 크기
                art.mark.style.width = size;
                art.mark.style.height = size;
                art.mark.style.left = center.x - size * .5f;
                art.mark.style.top = center.y - size * .5f;
                Icon(art.mark, def.icon);
                art.mark.style.transformOrigin = new TransformOrigin(art.center.x - (center.x - size * .5f), art.center.y - (center.y - size * .5f));
                art.parts.Add(art.mark);
                layer.Add(art.mark);
            }
            // 세트 이름 꼬리표: 조각 맨 윗줄 칸들의 가운데 위 (세트 색 글씨)
            {
                SetDef setDef = PieceSet(def);
                VisualElement tag = Slot(slots, "board-set-tag");   // 맨 윗줄 폭의 줄 안에 꼬리표를 가운데 정렬
                Label label = tag.Q<Label>("tag");
                label.text = setDef.name;
                label.style.color = Color.Lerp(setDef.color, Color.white, .3f);
                var top = cellList.Where(c => c.y == minY).ToList();
                float left = top.Min(c => c.x) * pitch, topY = minY * pitch + pitch * .04f;
                tag.style.left = left;
                tag.style.top = topY;
                tag.style.width = (top.Max(c => c.x) - top.Min(c => c.x) + 1) * pitch;
                tag.style.transformOrigin = new TransformOrigin(art.center.x - left, art.center.y - topY);
                art.parts.Add(tag);
                layer.Add(tag);
            }
            // 둘레 순서: 격자 꼭짓점을 따라 시계 방향으로 잇는다 (맨 위 왼쪽 윗변에서 시작)
            var remaining = seams.OrderBy(s => s.edgeFrom.y).ThenBy(s => s.edgeFrom.x).ToList();
            while (remaining.Count > 0)
            {
                Seam current = remaining[0];
                remaining.RemoveAt(0);
                art.seams.Add(current);
                while (true)
                {
                    Vector2Int end = current.edgeTo;
                    int next = remaining.FindIndex(s => s.edgeFrom == end);
                    if (next < 0) break;
                    current = remaining[next];
                    remaining.RemoveAt(next);
                    art.seams.Add(current);
                }
            }
            art.perimeter = art.seams.Sum(sm => sm.length);
            return art;
        }

        // 바늘땀 한 변을 진행 방향으로 f(0~1)만큼 드러낸다. 실 무늬는 제자리에 둔다.
        static void SetSeam(Seam seam, float f)
        {
            float shown = seam.length * Mathf.Clamp01(f);
            Vector2 local = Vector2.Min(seam.from, seam.to) - seam.origin;
            bool forward = seam.horizontal ? seam.to.x >= seam.from.x : seam.to.y >= seam.from.y;
            float offset = forward ? 0 : seam.length - shown;
            seam.box.style.display = shown > .5f ? DisplayStyle.Flex : DisplayStyle.None;
            if (seam.horizontal)
            {
                seam.box.style.left = local.x + offset;
                seam.box.style.top = local.y - seam.thick * .5f;
                seam.box.style.width = shown;
                seam.box.style.height = seam.thick;
                seam.thread.style.left = -offset;
            }
            else
            {
                seam.box.style.left = local.x - seam.thick * .5f;
                seam.box.style.top = local.y + offset;
                seam.box.style.width = seam.thick;
                seam.box.style.height = shown;
                seam.thread.style.top = -offset;
            }
        }

        // 조각을 판에 놓은 직후: 조각이 제자리로 툭 들어앉으며 불투명해지고(끌어 놓았으면 손끝 자리에서 미끄러져 들어감),
        // 이웃 조각과 맞닿았으면 그 경계만 땀땀이 꿰매고, 혼자면 둘레를 한 바퀴 꿰맨 뒤 매듭이 톡 튄다.
        public void Sew(int id)
        {
            sewId = id;
            sewStart = Now;
            dropFrom = pendingDrop;
            pendingDrop = Vector2.zero;
            ApplySew();
        }

        static float EaseOut(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);

        // 둘레를 따라 dist 만큼 간 점과 그 자리의 진행 방향
        static (Vector2 point, Vector2 dir) AlongPerimeter(PieceArt art, float dist)
        {
            foreach (Seam seam in art.seams)
            {
                if (dist <= seam.length || seam == art.seams[^1])
                {
                    Vector2 dir = (seam.to - seam.from).normalized;
                    return (Vector2.Lerp(seam.from, seam.to, Mathf.Clamp01(dist / Mathf.Max(1, seam.length))), dir);
                }
                dist -= seam.length;
            }
            return (art.center, Vector2.right);
        }

        // 경계 이음을 from → to 방향으로 f(0~1)만큼 드러낸다. 그림(join-art)은 제자리에 두고 바깥 창만 늘린다.
        void SetJoin(Join join, float f, float width = -1)
        {
            if (width < 0) width = Mathf.Round(pitch / 3f);
            float shown = join.length * Mathf.Clamp01(f);
            Vector2 start = Vector2.Min(join.from, join.to);
            bool forward = join.vertical ? join.to.y >= join.from.y : join.to.x >= join.from.x;
            float offset = forward ? 0 : join.length - shown;
            join.box.style.display = shown > .5f ? DisplayStyle.Flex : DisplayStyle.None;
            if (join.vertical)
            {
                join.box.style.left = start.x - width * .5f;
                join.box.style.top = start.y + offset;
                join.box.style.width = width;
                join.box.style.height = shown;
                join.art.style.left = 0;
                join.art.style.top = -offset;
            }
            else
            {
                join.box.style.left = start.x + offset;
                join.box.style.top = start.y - width * .5f;
                join.box.style.width = shown;
                join.box.style.height = width;
                join.art.style.left = -offset;
                join.art.style.top = 0;
            }
        }

        // 꿰맬 이음들을 바늘이 이어서 지나가는 순서로 (맨 위 왼쪽부터, 다음은 지금 끝점에서 가장 가까운 이음)
        List<Join> SewJoins(int id)
        {
            var left = joins.Where(j => j.a == id || j.b == id).ToList();
            var order = new List<Join>();
            Vector2 at = left.Count > 0 ? left.Select(j => Vector2.Min(j.from, j.to)).OrderBy(v => v.y).ThenBy(v => v.x).First() : Vector2.zero;
            while (left.Count > 0)
            {
                Join next = left.OrderBy(j => Mathf.Min(Vector2.Distance(at, j.from), Vector2.Distance(at, j.to))).First();
                left.Remove(next);
                if (Vector2.Distance(at, next.to) < Vector2.Distance(at, next.from)) (next.from, next.to) = (next.to, next.from);
                order.Add(next);
                at = next.to;
            }
            return order;
        }

        void ApplySew()
        {
            VisualElement needle = inventory.Q("needle");
            PieceArt art = sewId >= 0 ? boardArt.FirstOrDefault(a => a.id == sewId) : null;
            if (art == null || art.seams.Count == 0) { Show(needle, false); HideSparks(); sewId = -1; return; }
            List<Join> sewJoins = SewJoins(art.id);
            bool joining = sewJoins.Count > 0;   // 이웃과 맞닿았으면 그 경계만 꿰맨다
            int stitches = joining ? sewJoins.Count * 2 : Mathf.Max(6, Mathf.RoundToInt(art.perimeter / StitchPx));
            float sewTime = joining ? Mathf.Clamp(stitches * .07f, .35f, 1.1f) : Mathf.Clamp(stitches * SewStitch, .6f, 1.2f);
            float t = Now - sewStart;
            float scale = 1, rotate = 0, opacity = 1, revealed = 0, sewn = 0;
            Vector2 shift = Vector2.zero, knotAt = joining ? sewJoins[^1].to : art.seams[^1].to;
            if (t < SewDrop)
            {
                // 1) 손끝 자리에서 칸 자리로 미끄러져 툭 들어앉으며 반투명이 풀린다
                float u = EaseOut(t / SewDrop);
                shift = Vector2.Lerp(dropFrom, Vector2.zero, u);
                scale = Mathf.Lerp(1.06f, 1f, u);
                rotate = Mathf.Lerp(-3f, 0f, u);
                opacity = Mathf.Lerp(.62f, 1f, u);
                Show(needle, false);
            }
            else if (t < SewDrop + sewTime)
            {
                // 2) 한 땀씩: 바늘이 종이를 뚫고 들어갔다 나오고(번갈아 이쪽·저쪽), 땀이 생길 때마다 조각이 당겨지며 움찔한다
                float p = (t - SewDrop) / sewTime * stitches;
                int k = Mathf.Min(stitches - 1, Mathf.FloorToInt(p));
                float f = p - k;
                float hop = Mathf.Sin(f * Mathf.PI);
                float side = k % 2 == 0 ? 1 : -1;
                Vector2 point, dir;
                float reach;
                if (joining)
                {
                    // 경계 한 칸 = 두 땀. 바늘이 경계를 가로질러 두 조각을 건너 잇는다.
                    sewn = (k + EaseOut(f)) / 2f;
                    int index = Mathf.Min(sewJoins.Count - 1, k / 2);
                    Join join = sewJoins[index];
                    point = Vector2.Lerp(join.from, join.to, Mathf.Clamp01(sewn - index));
                    dir = (join.to - join.from).normalized;
                    reach = pitch * .2f;
                }
                else
                {
                    revealed = (k + EaseOut(f)) * art.perimeter / stitches;
                    (point, dir) = AlongPerimeter(art, revealed);
                    reach = 7f;
                }
                Vector2 inward = new(-dir.y, dir.x);   // 시계 방향으로 도니 오른쪽이 조각 안쪽
                Vector2 tip = point + inward * (hop * reach * side);
                needle.style.left = tip.x;
                needle.style.top = tip.y;
                needle.style.rotate = new Rotate(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + side * hop * (joining ? 40f : 30f));
                needle.style.scale = new Scale(new Vector2(1 - .3f * hop, 1));
                Show(needle, true);
                scale = 1 + .03f * hop;
                rotate = side * .9f * hop;
            }
            else
            {
                // 3) 매듭: 조각이 한 번 부풀었다 가라앉고, 마지막 땀 자리에서 불티가 튄다
                float u = (t - SewDrop - sewTime) / SewKnot;
                revealed = art.perimeter;
                sewn = sewJoins.Count;
                Show(needle, false);
                scale = 1 + .08f * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
                Burst(knotAt, Mathf.Clamp01(u));
                if (u >= 1) { sewId = -1; HideSparks(); scale = 1; }
            }
            if (joining && t >= SewDrop) revealed = art.perimeter;   // 이을 때 바깥 둘레는 이미 꿰매진 채, 경계만 꿰맨다
            float walked = 0;
            foreach (Seam seam in art.seams)
            {
                SetSeam(seam, (revealed - walked) / Mathf.Max(1, seam.length));
                walked += seam.length;
            }
            for (int i = 0; i < sewJoins.Count; i++) SetJoin(sewJoins[i], sewn - i);
            foreach (VisualElement part in art.parts)
            {
                part.style.scale = new Scale(new Vector2(scale, scale));
                part.style.rotate = new Rotate(rotate);
                part.style.translate = new Translate(shift.x, shift.y);
                part.style.opacity = opacity;
            }
        }

        // 매듭 불티: 마지막 땀 자리에서 다섯 개가 바깥으로 튀며 사라진다
        void Burst(Vector2 at, float u)
        {
            VisualElement parent = inventory.Q("needle").parent;
            while (sparks.Count < 5) { VisualElement spark = Slot(slots, "sew-spark"); parent.Add(spark); sparks.Add(spark); }
            for (int i = 0; i < sparks.Count; i++)
            {
                float angle = (i * 72 - 90) * Mathf.Deg2Rad;
                float r = EaseOut(u) * pitch * .38f;
                VisualElement spark = sparks[i];
                spark.style.display = DisplayStyle.Flex;
                spark.style.left = at.x + Mathf.Cos(angle) * r;
                spark.style.top = at.y + Mathf.Sin(angle) * r;
                spark.style.opacity = 1 - u;
                spark.style.scale = new Scale(new Vector2(1.2f - u * .6f, 1.2f - u * .6f));
            }
        }

        void HideSparks()
        {
            foreach (VisualElement spark in sparks) spark.style.display = DisplayStyle.None;
        }

        // ---------------------------------------------------------------- 꾹 눌러 끌기
        // 누른 채 끌면 조각 전체가 반투명하게 손끝(회전 중심 칸 가운데)을 따라오고, 판 위에서는 놓일 칸이 옅게 표시된다.
        // 떼면 그 칸에 들어가며 반투명이 풀린다 (못 놓는 자리·판 밖이면 원래대로).

        // 판 좌표의 칸 (판 밖이면 null)
        Vector2Int? BoardCell(Vector2 panelPos)
        {
            VisualElement board = inventory.Q("board");
            if (board.panel == null || pitch <= 0) return null;
            Vector2 local = board.WorldToLocal(panelPos);
            int x = Mathf.FloorToInt(local.x / pitch), y = Mathf.FloorToInt(local.y / pitch);
            if (local.x < 0 || local.y < 0 || x >= boardWidth || y >= boardHeight) return null;
            return new Vector2Int(x, y);
        }

        void OnPressDown(PointerDownEvent e)
        {
            if (e.button == 1) { RightClickUnequip(e); return; }   // 23차: 조각 위 우클릭 = 장착 해제 (GameUI.Board.cs)
            if (e.button != 0 || dragging || boardMode?.pick != null) return;   // 19차: 줄 고르기 중에는 끌기 없음
            pointerPos = pressPos = e.position;
            pressPointer = e.pointerId;
            pressTime = Now;
            pressId = -1;
            Vector2Int? cell = BoardCell(e.position);
            if (cell != null && boardIds.TryGetValue(cell.Value, out int onBoard)) { pressId = onBoard; return; }
            for (var element = e.target as VisualElement; element != null && element != inventory; element = element.parent)
                if (element.ClassListContains("piece-row") && element.userData is int id) { pressId = id; return; }
        }

        void OnPressMove(PointerMoveEvent e)
        {
            pointerPos = e.position;
            if (pressId >= 0 && !dragging && Vector2.Distance(pressPos, pointerPos) > DragSlop) BeginDrag();
            if (!dragging) return;
            MoveDragPiece();
            game.HoverCell(BoardCell(pointerPos));
        }

        void OnPressUp(PointerUpEvent e)
        {
            if (!dragging) { pressId = -1; return; }
            // 끌어서 놓기: 버튼 눌림(클릭)이 따로 일어나지 않게 여기서 멈춘다. 화면은 곧 다시 그려져 포인터 붙잡기도 풀린다.
            e.StopImmediatePropagation();
            inventory.ReleasePointer(e.pointerId);
            int id = dragId;
            Vector2Int? cell = BoardCell(e.position);
            // 놓인 조각이 손끝 자리에서 칸 자리로 미끄러져 들어가도록 어긋남을 기억해 둔다 (Sew 가 씀)
            pendingDrop = cell is Vector2Int at
                ? (Vector2)inventory.Q("board").WorldToLocal(e.position) - new Vector2((at.x + .5f) * pitch, (at.y + .5f) * pitch)
                : Vector2.zero;
            CancelPress();
            game.DropDrag(id, cell);
            pendingDrop = Vector2.zero;   // 못 놓았으면 버린다
        }

        void BeginDrag()
        {
            dragging = true;
            dragId = pressId;
            // 판이 다시 그려지며 눌린 칸이 사라져도 이동·놓기를 계속 받도록 화면 자체가 포인터를 붙잡는다
            inventory.CapturePointer(pressPointer);
            HideTip();
            inventory.Q("board-ghost").AddToClassList("drag");
            Show(inventory.Q("drag-piece"), true);
            game.BeginDrag(dragId);   // 고른 조각으로 삼고 다시 그림 (원래 자리는 흐리게, 손끝 조각도 여기서 만들어짐)
            MoveDragPiece();
            game.HoverCell(BoardCell(pointerPos));
        }

        // 손끝 조각: 회전 중심 칸을 (0,0)에 두고 조각 그림을 한 벌 만든다. 조각·회전·칸 크기가 바뀔 때만 다시 만든다.
        void RenderDragPiece()
        {
            VisualElement holder = inventory.Q("drag-piece");
            if (dragBuiltId == dragId && dragBuiltTurns == dragTurns && Mathf.Approximately(dragBuiltPitch, pitch)) return;
            holder.Clear();
            dragBuiltId = dragId;
            dragBuiltTurns = dragTurns;
            dragBuiltPitch = pitch;
            OwnedItem item = game.ItemFor(dragId);   // 19차: 단추 진열 조각도
            if (item == null) return;
            BuildPiece(holder, Gear.Def(db, item), Gear.Shape(db, item, dragTurns).ToList(), -1, Vector2Int.zero);
        }

        void MoveDragPiece()
        {
            RenderDragPiece();
            VisualElement holder = inventory.Q("drag-piece");
            Vector2 p = inventory.WorldToLocal(pointerPos);
            holder.style.left = p.x - pitch * .5f;
            holder.style.top = p.y - pitch * .5f;
        }

        void CancelPress()
        {
            pressId = -1;
            if (!dragging && dragId < 0) return;
            dragging = false;
            dragId = -1;
            if (inventory == null) return;
            if (inventory.HasPointerCapture(pressPointer)) inventory.ReleasePointer(pressPointer);
            VisualElement holder = inventory.Q("drag-piece");
            holder.Clear();
            dragBuiltId = -1;
            Show(holder, false);
            inventory.Q("board-ghost").RemoveFromClassList("drag");
        }

        // 재봉 상자가 열려 있을 때 매 프레임: 바느질 · 레전더리 빛 줄기와 반짝임
        void TickInventory()
        {
            if (inventory == null || inventory.ClassListContains("hidden")) { CancelPress(); return; }
            TickGrow();   // 20차 칸 강화, 확장 연출 (GameUI.Board.cs)
            if (pressId >= 0 && !dragging && Now - pressTime >= HoldTime) BeginDrag();
            if (sewId >= 0) ApplySew();
            for (int p = 0; p < boardArt.Count; p++)
            {
                PieceArt art = boardArt[p];
                if (art.shines.Count == 0) continue;
                float u = Mathf.Repeat(Now * .55f + p * .37f, 1.8f) / 1.8f;
                float band = -pitch + u * (art.width + pitch * 2);
                foreach (var (shine, x) in art.shines) shine.style.left = band - x;
                for (int i = 0; i < art.sparkles.Count; i++)
                {
                    float s = Mathf.Max(0, Mathf.Sin(Now * 3.1f + i * 2.3f + p));
                    art.sparkles[i].style.opacity = s * s;
                    art.sparkles[i].style.scale = new Scale(new Vector2(.6f + s * .5f, .6f + s * .5f));
                }
            }
        }

        // 종이 마스크 번호 (tools/bake_puzzle_tiles.py, Puzzle.uss): 바깥 변 비트(위1·오른2·아래4·왼8)
        // + 16 × 오목 모서리 비트(왼위1·오른위2·오른아래4·왼아래8: 두 변은 이웃이 있는데 대각선 칸이 빈 곳)
        static int MaskKey(HashSet<Vector2Int> set, Vector2Int c)
        {
            int bits = 0, concave = 0;
            for (int d = 0; d < 4; d++) if (!set.Contains(c + Normal[d])) bits |= 1 << d;
            int[,] corners = { { 0, 3 }, { 0, 1 }, { 2, 1 }, { 2, 3 } };
            for (int i = 0; i < 4; i++)
            {
                int a = corners[i, 0], b = corners[i, 1];
                if ((bits & (1 << a)) == 0 && (bits & (1 << b)) == 0 && !set.Contains(c + Normal[a] + Normal[b])) concave |= 1 << i;
            }
            return bits + 16 * concave;
        }

        // 목록·정보 창·카드의 작은 퍼즐 모양 (판과 같은 종이 마스크를 작게)
        void MiniShape(VisualElement box, List<Vector2Int> shape, Color color, float cellPx)
        {
            box.Clear();
            // 회전 중심 기준 상대 좌표(음수 가능)를 왼쪽 위 0,0 으로 옮긴다
            Vector2Int min = new(shape.Min(c => c.x), shape.Min(c => c.y));
            shape = shape.Select(c => c - min).ToList();
            var set = new HashSet<Vector2Int>(shape);
            box.style.width = (shape.Max(c => c.x) + 1) * cellPx;
            box.style.height = (shape.Max(c => c.y) + 1) * cellPx;
            foreach (Vector2Int c in shape)
            {
                VisualElement dot = Slot(slots, "piece-dot");
                dot.AddToClassList($"k{MaskKey(set, c)}");
                dot.style.left = c.x * cellPx;
                dot.style.top = c.y * cellPx;
                dot.style.width = cellPx;
                dot.style.height = cellPx;
                dot.style.unityBackgroundImageTintColor = color;
                // 칸 나눔 선(1px) + 바깥 잉크 테두리(2px): 같은 세트 색 종이 위에서도 모양이 보이게
                dot.style.borderRightWidth = set.Contains(c + Vector2Int.right) ? 1 : 2;
                dot.style.borderBottomWidth = set.Contains(c + new Vector2Int(0, 1)) ? 1 : 2;
                dot.style.borderLeftWidth = set.Contains(c + Vector2Int.left) ? 0 : 2;
                dot.style.borderTopWidth = set.Contains(c + new Vector2Int(0, -1)) ? 0 : 2;
                box.Add(dot);
            }
        }

        void PieceIcon(VisualElement icon, List<Vector2Int> shape, Color color) => MiniShape(icon, shape, color, 12);

        // 반투명 미리보기: 놓일 자리에 조각 모양 그대로, 못 놓으면 붉게.
        public void PreviewPiece(Profile profile, OwnedItem item, int turns, Vector2Int? at)
        {
            VisualElement ghost = inventory.Q("board-ghost");
            ghost.Clear();
            foreach (Button cell in cells.Values) cell.RemoveFromClassList("preview");
            if (at == null || item == null) return;
            bool valid = Gear.CanPlace(db, profile, item, turns, at.Value.x, at.Value.y);
            ghost.EnableInClassList("invalid", !valid);
            List<Vector2Int> shape = Gear.Shape(db, item, turns).Select(c => c + at.Value).ToList();
            PieceArt art = BuildPiece(ghost, Gear.Def(db, item), shape, -1, at.Value);
            // 끄는 중에는 손끝 조각과 겹쳐 보이므로 놓일 자리를 밝은 상아색(못 놓으면 붉은색) 영역으로 칠한다
            if (!valid) foreach (VisualElement tile in art.tiles) tile.Q("paper").style.unityBackgroundImageTintColor = new Color(.86f, .24f, .26f);
            else if (dragging) foreach (VisualElement tile in art.tiles) tile.Q("paper").style.unityBackgroundImageTintColor = new Color(1f, .96f, .84f);
            foreach (Vector2Int c in shape) if (cells.TryGetValue(c, out Button cell)) cell.AddToClassList("preview");
        }

        // ---------------------------------------------------------------- 아이템 정보 창

        void ShowTip(PieceDef def, Vector2 panelPos)
        {
            VisualElement tip = inventory.Q("piece-tip");
            SetDef set = PieceSet(def);
            Color rank = RankColor(def);
            Icon(tip.Q("tip-icon"), def.icon);
            Text(tip, "tip-name", def.name);
            tip.Q<Label>("tip-name").style.color = NameColor(rank);
            Text(tip, "tip-set-name", set.name);
            tip.Q<Label>("tip-set-name").style.color = NameColor(Color.Lerp(set.color, Color.white, .25f));
            Text(tip, "tip-rank", db.gear.rankNames[def.cost]);
            tip.Q<Label>("tip-rank").style.color = Color.Lerp(rank, Color.black, .4f);
            MiniShape(tip.Q("tip-shape"), Gear.Rotate(def.shape, 0), set.color, 14);
            Text(tip, "tip-cells", string.Format(T.pieceCells, def.shape.Length));
            string trait = SinText.Trait(def);   // 28차-frame: 죄종 조각은 특성 한 줄, 기본 능력치 줄은 값이 있을 때만
            string statLine = def.value != 0 ? string.Format(T.pieceEffect, T.statNames[(int)def.stat], Amount(def.value)) : null;
            string effectLine = string.Join("\n", new[] { trait, statLine }.Where(t => !string.IsNullOrEmpty(t)));
            Text(tip, "tip-effect", effectLine);
            tip.Q("tip-effect").style.display = effectLine.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            string unique = UniqueText(def);
            Text(tip, "tip-unique", unique ?? "");
            tip.Q("tip-unique").style.display = unique == null ? DisplayStyle.None : DisplayStyle.Flex;
            tip.Q("tip-knot").style.backgroundColor = set.color;
            Text(tip, "tip-set", string.Format(T.tipSet, set.name, set.bonus, string.Join(", ", set.thresholds)));
            Text(tip, "tip-flavor", def.flavor ?? "");
            tip.Q("tip-flavor").style.display = string.IsNullOrEmpty(def.flavor) ? DisplayStyle.None : DisplayStyle.Flex;
            tip.style.unityBackgroundImageTintColor = Color.Lerp(Color.white, rank, .22f);
            Show(tip, true);
            MoveTip(panelPos);
        }

        void MoveTip(Vector2 panelPos)
        {
            VisualElement tip = inventory.Q("piece-tip");
            if (tip.ClassListContains("hidden")) return;
            Vector2 p = inventory.WorldToLocal(panelPos);
            float w = float.IsNaN(tip.layout.width) || tip.layout.width < 1 ? 440 : tip.layout.width;
            float h = float.IsNaN(tip.layout.height) || tip.layout.height < 1 ? 220 : tip.layout.height;
            float x = p.x + 28, y = p.y + 20;
            if (x + w > inventory.layout.width - 8) x = p.x - w - 20;
            if (y + h > inventory.layout.height - 8) y = inventory.layout.height - h - 8;
            tip.style.left = Mathf.Max(8, x);
            tip.style.top = Mathf.Max(8, y);
        }

        void HideTip() => Show(inventory.Q("piece-tip"), false);
    }
}
