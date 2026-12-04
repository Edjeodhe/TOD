// 입력·화면·오디오·등반 진행 연결 (웹판 main.js).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TOD
{
    public partial class GameController : MonoBehaviour   // 15차 해금, 시작 조각: GameController.Outgame.cs
    {
        public GameDatabase db;
        public ArenaRenderer arena;
        public GameUI ui;
        public SoundBank sound;
        public Camera worldCamera;
        public GameObject arenaRoot;
        public AutoPilot autopilot;
        public float whisperInterval, deathDuration;

        public Combat Combat { get; private set; }
        public Profile Profile { get; private set; }
        // 17차: 재봉 상자가 다루는 가방. 등반 중 = 등반 가방(RunState.bag), 아웃게임 = 영구 시작 조각(Profile)
        public Profile Bag => Run != null ? Run.bag : Profile;
        public RunState Run { get; private set; }

        UiScreen screen = UiScreen.Lobby;
        UiScreen roomReturn = UiScreen.Lobby;
        (Outcome outcome, int floor, int kills)? summary;
        bool paused, animatingDeath, holdingFire, fireRequested, pullRequested, dashRequested, skillRequested;
        float deathClock, lastWhisper;
        int heldLevelUps;   // 창이 떠 있는 동안 붙잡아 둔 레벨업 (닫으면 연출)
        float frameClock = -1;   // 24차: 전투 그림 시계 (프레임 스톱 동안 멈춤)
        Vector2 aim;
        int? selected;
        int turns;
        string pendingUpgrade;
        Shop shop;

        // 29차: 진열은 무작위(물품 wares + 조각 pieces), 금화 리롤(rerolls 번 했으면 값 = rerollBase × rerollScale^rerolls)
        class Shop
        {
            public string sale; public float end; public readonly HashSet<string> sold = new(); public bool expired;
            public readonly List<WareDef> wares = new();
            public readonly List<int> pieces = new();
            public int rerolls;
        }

        static readonly int EnabledId = Shader.PropertyToID("_TOD_Enabled"), DesireId = Shader.PropertyToID("_TOD_Desire"), MotionId = Shader.PropertyToID("_TOD_Motion"),
            FlashId = Shader.PropertyToID("_TOD_Flash"), SnapId = Shader.PropertyToID("_TOD_Snap"), HurtId = Shader.PropertyToID("_TOD_Hurt"),
            BorderId = Shader.PropertyToID("_TOD_Border"), CanvasHeightId = Shader.PropertyToID("_TOD_CanvasHeight"),
            PurifiedId = Shader.PropertyToID("_TOD_Purified"), WarpId = Shader.PropertyToID("_TOD_Warp"), WarpTintId = Shader.PropertyToID("_TOD_WarpTint"),
            WarpParamsId = Shader.PropertyToID("_TOD_WarpParams"), LookId = Shader.PropertyToID("_TOD_Look"), LoveId = Shader.PropertyToID("_TOD_Love");

        float Clock => Time.unscaledTime;
        string Opened => ui.Opened;
        Vector2 Center => new(db.arena.width / 2, db.arena.height / 2);

        void Start()
        {
            Space.Configure(db.arena);
            Combat = new Combat(db);
            Profile = Gear.Load(db);
            arena.Text = ui;
            arena.Init(Combat);
            sound.Init(db.sounds, db.hitAudio);
            Settings.Load(db.settings);   // 24차: UI 가 키 이름을 쓰므로 먼저
            frameClock = Clock;
            ui.Init(this);
            InitSettings();   // 24차 환경설정: 저장된 음량, 그래픽, 키 (GameController.Settings.cs)
            InitHub();   // 15차 재봉실 허브: GameController.Hub.cs
            InitNpcs();  // 23차 쉬어가기 NPC, 재봉실 NPC: GameController.Npc.cs
            InitMoira();   // 19차 모이라 카드: 확인 창이 닫히면 카드 갱신
            aim = Center;
            Shader.SetGlobalFloat(CanvasHeightId, db.arena.canvasHeight);
            ShowScreen(UiScreen.Lobby);
        }

        // ---------------------------------------------------------------- screens

        public void ShowScreen(UiScreen next)
        {
            if (Run != null && next != UiScreen.Combat) return;
            if (next == UiScreen.Attic && Run == null && hub != null && !hub.InAttic && screen != UiScreen.Summary) { GoToAttic(); return; }   // 17차: 다락은 걸어 들어가는 방
            if (next is UiScreen.Inventory or UiScreen.Attic) roomReturn = screen is UiScreen.Summary ? UiScreen.Summary : UiScreen.Lobby;
            if (next != UiScreen.Inventory) picking = null;   // 19차: 줄 고르기는 판이 열린 동안만
            screen = next;
            if (next == UiScreen.Lobby) summary = null;
            ui.ShowScreen(next);
            arenaRoot.SetActive(next == UiScreen.Combat);
            SyncHub(next);   // 15차: 로비 = 재봉실 허브
            if (next == UiScreen.Inventory) RenderInventory();
            if (next == UiScreen.Attic) RenderAttic();
            if (hub != null && hub.moira != null) hub.moira.Talking = next == UiScreen.Attic;   // 19차: 모이라가 카드 넷을 든다
            if (next == UiScreen.Summary && summary is { } s) ui.RenderSummary(s.outcome, s.floor, s.kills, Profile.shards);
            ui.UpdateMeta(Profile);
            if (next == UiScreen.Lobby) ShowUnlocks();   // 15차: 새로 열린 세트 알림
        }

        public void BackFromRoom()
        {
            if (runInventory) { CloseRunInventory(); return; }
            if (picking != null) { EndPick(); return; }   // 19차: 모이라의 줄 고르기 → 모이라 창으로
            if (screen == UiScreen.Attic && Run == null && hub != null && hub.InAttic && summary == null) { LeaveMoira(); return; }   // 19차: 카드가 손으로 돌아간 뒤
            ShowScreen(summary != null ? roomReturn : UiScreen.Lobby);
        }

        // ---------------------------------------------------------------- run flow

        public void StartRun()
        {
            if (Run != null || Opened != "") return;
            ui.CloseDialog();
            summary = null;
            paused = false;
            Run = Combat.CreateRun(Profile, () => Random.value);
            ApplyNpcBoons();                  // 23차: 재봉실 NPC 가 걸어 둔 축복
            HubShop.ConsumePacked(Profile);   // 19차: 챙긴 시작 조각은 이번 등반 가방으로 넘어가고 영구 프로필에서는 사라진다
            Moira.ConsumeFate(Profile);       // 19차: 모이라가 읽어 둔 1층 속성은 이번 등반(RunState.fate)에 쓰였다
            Mythic.Ensure(db, Profile);       // 22차: 신화 도안은 영구라 다음 등반을 위해 다시 챙겨 둔다
            Gear.Save(db, Profile);
            offered = null;
            augmentRerolled = false;
            runInventory = false;
            shop = null;
            aim = Center;
            arena.Clear();
            Combat.BeginFloor(Run);
            ShowScreen(UiScreen.Combat);
            arena.BeginRound(Run);
        }

        public void Finish(Outcome outcome)
        {
            if (Run == null) return;
            summary = (outcome, Run.floor, Run.kills);
            HubAfterRun();   // 15차: 귀환 자리, 상인 새 진열
            Gear.Save(db, Profile);
            Run = null;
            paused = false;
            animatingDeath = false;
            EndFloorFade();
            ui.CloseDialog();
            arena.Clear();
            Shader.SetGlobalFloat(EnabledId, 0);
            ShowScreen(UiScreen.Lobby);   // 23차: '등반 결과(재봉사의 귀환)' 창 없이 바로 재봉실 (Lobby 가 summary 를 비운다)
        }

        // 플레이어가 움직일 수 있는 상태 (전투·정화·라운드 종료 모두 포함, 대화 상자·일시 정지 제외)
        bool IsCombat => Run != null && Run.phase != Phase.Victory && !paused && Opened == "" && !runInventory && Run.outcome == Outcome.None;

        // 등반 중 재봉 상자(I): 라운드가 끝났거나 쉬어가는 라운드일 때만 연다. 전투는 멈춘다.
        bool runInventory;
        public bool CanOpenRunInventory => Run != null && Run.phase == Phase.Cleared && Opened == "" && !paused;

        public void ToggleRunInventory()
        {
            if (runInventory) { CloseRunInventory(); return; }
            if (!CanOpenRunInventory) return;
            runInventory = true;
            selected = null;
            ui.ShowScreen(UiScreen.Inventory);
            ui.SetInventoryInRun(true);
            RenderInventory();
            sound.Play("loot");
        }

        void CloseRunInventory()
        {
            if (!runInventory) return;
            runInventory = false;
            Combat.RefreshGear(Run);
            Gear.Save(db, Profile);
            ui.SetInventoryInRun(false);
            ui.ShowScreen(UiScreen.Combat);
        }

        public void TogglePause()
        {
            if (Run == null || Run.phase == Phase.Victory || Run.outcome != Outcome.None || (Opened != "" && Opened != "settings") || FloorFading) return;
            paused = !paused;
            if (paused) ui.ShowSettings(true); else ui.CloseDialog();   // 24차: 일시 정지 = 환경설정 창 (계속하기, 귀환 단추가 같이)
        }

        public void AskRetreat() { shopOpenedBeforeRetreat = Opened == "shop"; ui.ShowDialog("retreat"); }

        public void CancelRetreat()
        {
            bool fromShop = shopOpenedBeforeRetreat;
            ui.CloseDialog();
            if (paused) { paused = false; TogglePause(); }
            else if (fromShop) ShowShop();
        }

        bool shopOpenedBeforeRetreat;
        List<AugmentDef> offered;

        // Esc 로 닫았다가 E 로 다시 열면 같은 선택지를 보여 준다 (다시 굴리기 방지).
        void ShowAugments()
        {
            offered ??= Combat.AugmentChoices(Run);
            ui.ShowAugments(offered, Run, PickAugment, !augmentRerolled);
        }

        // 증강 창 아래 '다시 굴리기': 선택 한 번마다 한 번.
        bool augmentRerolled;
        public void RerollAugments()
        {
            if (Run == null || Opened != "augment" || augmentRerolled || offered == null) return;
            augmentRerolled = true;
            offered = Combat.AugmentChoices(Run, offered);
            sound.Play("reroll");
            ShowAugments();
        }

        // 쉬어가기 탑 아이템 창의 '다시 굴리기': 층마다 한 번.
        public void RerollArtifacts()
        {
            if (Run == null || Opened != "artifact" || !Combat.RerollArtifacts(Run)) return;
            sound.Play("reroll");
            ui.ShowArtifacts(Run.floor, Run.artifactOffer, PickArtifact, !Run.artifactRerolled);
        }

        void PickAugment(string id)
        {
            AugmentDef def = System.Array.Find(db.augments.augments, a => a.id == id);
            string preview = def != null ? Combat.AugmentPreview(Run, def) : "";   // 올리기 전에 "12 → 15"
            Combat.ApplyAugment(Run, id);
            offered = null;
            augmentRerolled = false;
            // 21차: 동그란 바느질 이펙트 대신 발밑에 파란 아크가 살짝 붙었다 디졸브로 사라짐 + 머리 위 오른 능력치
            FxSpec spec = db.fx.augment;
            Run.effects.RemoveAll(e => e.kind == FxKind.Growth);   // 연달아 고르면 앞 연출과 글자가 겹치지 않게 새 것으로
            Run.effects.Add(new Fx { kind = FxKind.Growth, x = Run.player.x, y = Run.player.y, time = spec.time, max = spec.time, alpha = spec.alpha, followHero = true,
                text = def == null ? null : string.IsNullOrEmpty(preview) ? def.name : $"{def.name}  {preview}" });
            ui.CloseDialog();
            sound.Play("upgrade");
        }

        // E: 라운드가 끝난 뒤 쌓인 증강 → 가까운 계단·제단·상인 순으로 상호작용한다.
        public void Interact()
        {
            if (Run == null) { HubInteract(); return; }   // 15차: 허브 시설
            if (Opened != "" || paused) return;
            if (Run.phase != Phase.Combat && Run.augmentQueue > 0) { ShowAugments(); return; }
            switch (Combat.Nearest(Run))
            {
                case Interactable.Stairs:
                    if (Run.roundKind == RoundKind.Boss && Run.desirePending) ui.ShowDesire(Run.offer, Run.floor, Run.offer.id == db.desire.refine.id, Run.floorElement);
                    else Ascend();
                    break;
                case Interactable.Altar: ui.ShowArtifacts(Run.floor, Run.artifactOffer, PickArtifact, !Run.artifactRerolled); break;
                case Interactable.Merchant: GreetMerchant(ShowShop); break;   // 16차 상인 대사, 26차 대화창 → 상점 (GameController.Merchant.cs)
                case Interactable.Npc: TalkNpcRun(); break;   // 23차 쉬어가기 NPC (GameController.Npc.cs)
            }
        }

        void PickArtifact(int kind)
        {
            Combat.TakeArtifact(Run, kind);
            ui.CloseDialog();
            sound.Play("loot");
        }

        void Ascend()
        {
            ui.CloseDialog();
            shop = null;
            sound.Play("round");
            Combat.Ascend(Run);
            if (Run.phase != Phase.Victory) arena.BeginRound(Run);
        }

        // 자동 진행(검증용 AutoPilot): 열린 대화 상자의 기본 선택을 고른다.
        public void AutoChoose()
        {
            if (Run == null) return;
            switch (Opened)
            {
                case "augment": PickAugment(offered[0].id); break;
                case "desire": Absorb(); break;
                case "artifact": PickArtifact(Run.artifactOffer[0]); break;
                case "shop": ui.CloseDialog(); break;
                case "settings": CloseSettings(); break;
            }
        }

        void AddPlayerFx(FxSprite sprite, FxSpec spec)
        {
            Run.effects.Add(new Fx { kind = FxKind.Sprite, sprite = sprite, x = Run.player.x, y = Run.player.y, size = spec.size, time = spec.time, max = spec.time, lift = spec.lift, alpha = spec.alpha });
        }

        // 보스 정화 뒤 계단에서: 욕망 흡수/거절 → 23차: 그 층에서 문구가 뜨고 화면이 어두워진 뒤 다음 층으로 (GameController.FloorFade.cs)
        public void Absorb()
        {
            if (FloorFading) return;
            Combat.ChooseDesire(Run, Run.offer.id);
            // 12-02 사용자: 욕망을 삼킬 때 주인공 둘레의 동그란 이펙트(FxSprite.Boss, db.fx.absorb)는 뺌 — 위험한 느낌은 문구(DesireEcho)가 맡음
            sound.Play("desire");
            ui.CloseDialog();
            ui.ShowDesireEcho(true);   // 23차: "달다. 그래서 더 무섭다." (데이터 desire.swallowLine)
            if (Run.outcome == Outcome.None) BeginFloorFade(true);
        }

        public void Refuse()
        {
            if (FloorFading) return;
            Combat.ChooseDesire(Run, null);
            ui.CloseDialog();
            ui.ShowDesireEcho(false);
            BeginFloorFade(false);
        }
        // ---------------------------------------------------------------- shop (단추)

        float Markup => Combat.DesireFraction(Run) >= db.desire.highFraction ? db.desire.priceMarkup : 1;

        int Price(WareDef ware)
        {
            float sale = shop.sale == ware.id && shop.end > Clock ? db.shop.saleDiscount : 1;
            return Mathf.CeilToInt(ware.basePrice * Markup * sale);
        }

        // 29차: 조각 값 = 등급(cost)별 piecePrices × 욕망 웃돈
        int PiecePrice(int kind)
        {
            int[] prices = db.shop.piecePrices;
            int cost = db.gear.pieces[kind].cost;
            return Mathf.CeilToInt((prices != null && cost >= 0 && cost < prices.Length ? prices[cost] : 0) * Markup);
        }

        int RerollPrice() => Mathf.CeilToInt(Mathf.Max(0, db.shop.rerollBase) * Mathf.Pow(Mathf.Max(1, db.shop.rerollScale), shop.rerolls));

        string SaleLabel()
        {
            int seconds = Mathf.CeilToInt(shop.end - Clock);
            if (seconds <= 0 || shop.sale == null) return db.ui.saleOver;
            if (shop.sold.Contains(shop.sale)) return db.ui.saleSold;
            return string.Format(db.ui.saleActive, seconds, shop.wares.First(w => w.id == shop.sale).name);
        }

        // 29차: 진열 새로 — 물품은 wares 중 wareSlots 개(겹치지 않게, 옛 '무작위 조각' 물품은 뺌), 조각은 아직 없는 것 중 등급 가중치로 pieceSlots 개.
        // 반짝 할인은 진열된 물품 중 하나 (시간은 처음 연 때부터 그대로)
        void Restock()
        {
            shop.wares.Clear(); shop.pieces.Clear(); shop.sold.Clear();
            List<WareDef> pool = db.shop.wares.Where(w => w != null && w.id != "piece").ToList();
            int wareCount = db.shop.wareSlots > 0 ? db.shop.wareSlots : pool.Count;
            while (shop.wares.Count < wareCount && pool.Count > 0)
            {
                int i = Mathf.Min(pool.Count - 1, Mathf.FloorToInt(Run.random() * pool.Count));
                shop.wares.Add(pool[i]);
                pool.RemoveAt(i);
            }
            shop.pieces.AddRange(Gear.PickWeighted(db, Gear.Unowned(db, Run.bag), Mathf.Max(0, db.shop.pieceSlots), Run.random, Run.fate > 0 ? (Element)(Run.fate - 1) : Element.Plain));
            shop.sale = shop.wares.Count > 0 ? shop.wares[Mathf.Min(shop.wares.Count - 1, Mathf.FloorToInt(Run.random() * shop.wares.Count))].id : null;
        }

        void ShowShop()
        {
            if (shop == null) { shop = new Shop { end = Clock + db.shop.saleSeconds }; Restock(); }
            ui.ShowShop(shop.wares, shop.pieces, Price, PiecePrice, shop.sold.Contains, shop.end > Clock ? shop.sale : null, Run.gold, SaleLabel(), RerollPrice(), Buy, RerollShop);
        }

        // 29차: 금화를 내고 진열을 새로 (값은 할 때마다 rerollScale 배)
        void RerollShop()
        {
            if (shop == null || Run == null) return;
            int cost = RerollPrice();
            if (Run.gold < cost) { MerchantSay(MerchantCue.NoMoney); return; }
            Run.gold -= cost;
            shop.rerolls++;
            Restock();
            sound.Play("loot");
            ShowShop();
        }

        void Buy(string id)
        {
            if (shop.sold.Contains(id)) { MerchantSay(MerchantCue.SoldOut); return; }
            if (id.StartsWith("piece:")) { BuyPiece(id); return; }
            WareDef ware = shop.wares.FirstOrDefault(w => w.id == id);
            if (ware == null) return;
            if (Run.gold < Price(ware)) { MerchantSay(MerchantCue.NoMoney); return; }
            bool potionWare = Potions.Def(db, ware.potion) != null;   // 23차: 포션은 사서 포션 칸에 (칸이 가득이면 못 삼)
            if (potionWare && !Potions.CanAdd(db, Run.potions, ware.potion)) { ui.Say(db.potions.full); MerchantSay(MerchantCue.SoldOut); return; }
            Run.gold -= Price(ware);
            shop.sold.Add(id);
            float potion = Run.desires.Contains("hunger") ? db.desire.hungerPotion : 1;
            if (potionWare) Potions.Add(db, Run.potions, ware.potion);
            else switch (id)
            {
                case "heal": Run.hp = Mathf.Min(Run.maxHp, Run.hp + ware.amount * potion); break;
                case "pure": Combat.AdjustDesire(Run, -ware.amount * potion); break;
                case "buff": Run.damage += ware.amount; break;
            }
            Gear.Save(db, Profile);
            sound.Play("loot");
            MerchantSay(MerchantCue.Buy);
            ShowShop();
        }

        // 29차: 조각 사기 — 이번 등반 가방에 (재봉 상자 I 에서 배치)
        void BuyPiece(string id)
        {
            if (!int.TryParse(id.Substring("piece:".Length), out int kind) || !shop.pieces.Contains(kind)) return;
            if (Gear.Owns(Run.bag, kind)) { shop.sold.Add(id); MerchantSay(MerchantCue.SoldOut); ShowShop(); return; }
            int cost = PiecePrice(kind);
            if (Run.gold < cost) { MerchantSay(MerchantCue.NoMoney); return; }
            Run.gold -= cost;
            shop.sold.Add(id);
            PieceDef def = Gear.AddItem(db, Run.bag, kind);
            ui.Say(string.Format(db.messages.loot, def?.name));
            Gear.Save(db, Profile);
            sound.Play("loot");
            MerchantSay(MerchantCue.Buy);
            ShowShop();
        }

        // ---------------------------------------------------------------- 재봉 상자

        // 아웃게임 판: 모이라의 줄 고르기(picking) 아니면 챙긴 시작 조각 배치(20차: 진열 조각은 단추의 카드 창에서 고른다)
        void RenderInventory()
        {
            ui.RenderInventory(Bag, selected, turns, new BoardMode { pick = picking });
        }

        public OwnedItem ItemFor(int? id) => id == null ? null : Bag.items.FirstOrDefault(i => i.id == id);

        // 아웃게임 판 = 등반 전에 챙긴 시작 조각이라 저장한다. 등반 가방은 귀환하면 버리므로 저장하지 않는다.
        void SaveBag() { if (Run == null) Gear.Save(db, Profile); }

        // 개발자 모드가 조각·배치를 바꾼 뒤: 저장하고, 등반 중이면 장비 능력치·세트를 바로 반영하고, 재봉 상자가 열려 있으면 다시 그린다.
        public void DevGearChanged()
        {
            SaveBag();
            if (Run != null) Combat.RefreshGear(Run);
            if (screen == UiScreen.Inventory || runInventory) { selected = null; RenderInventory(); }
            ui.UpdateMeta(Profile);
        }

        public void SelectPiece(int id)
        {
            if (picking != null) return;
            selected = id;
            turns = Bag.placements.FirstOrDefault(p => p.id == id)?.turns ?? 0;
            RenderInventory();
        }

        // 21차: 재봉 상자 목록 정렬. 고른 기준은 프로필에 남긴다 (등반 중이면 귀환할 때 함께 저장)
        public void SetStashSort(StashSort sort)
        {
            Profile.stashSort = sort;
            if (Run == null) Gear.Save(db, Profile);
            RenderInventory();
        }

        public void Rotate()
        {
            if (selected == null) return;
            turns = (turns + 1) % 4;
            RenderInventory();
        }

        // 23차: 판 위 조각 우클릭 = 장착 해제 ('판에서 빼기' 버튼은 없앰). 조각은 가방(목록)에 그대로 남는다.
        public void Unequip(int id)
        {
            if (picking != null || Bag.placements.All(p => p.id != id)) return;
            Bag.placements.RemoveAll(p => p.id == id);
            if (selected == id) selected = null;
            SaveBag();
            RenderInventory();
            sound.Play("reroll");
        }

        public void ClickCell(int x, int y)
        {
            if (picking != null) { PickAt(new Vector2Int(x, y)); return; }
            OwnedItem item = ItemFor(selected);
            PlacedPiece occupying = Gear.Placed(db, Bag).FirstOrDefault(p => p.cells.Contains(new Vector2Int(x, y)));
            if (item == null)
            {
                selected = occupying?.Id ?? selected;
                turns = occupying?.placement.turns ?? turns;
                RenderInventory();
            }
            else if (!Gear.CanPlace(db, Bag, item, turns, x, y)) ui.Say(db.ui.invalidPlacement);
            else
            {
                Bag.placements.RemoveAll(p => p.id == item.id);
                Bag.placements.Add(new Placement { id = item.id, x = x, y = y, turns = turns });
                selected = null;
                SaveBag();
                RenderInventory();
                ui.Sew(item.id);   // 장착: 바늘이 조각 둘레를 땀땀이 한 바퀴
                sound.Play("loot");
            }
        }

        // 꾹 눌러 끌기 시작: 그 조각을 고른 상태로 (원래 회전 그대로)
        public void BeginDrag(int id)
        {
            selected = id;
            turns = Bag.placements.FirstOrDefault(p => p.id == id)?.turns ?? 0;
            RenderInventory();
        }

        // 끌어서 놓기: 판 칸에 놓을 수 있으면 옮겨 장착(바느질), 못 놓으면 안내 후 원래대로. 판 밖이면 취소.
        public void DropDrag(int id, Vector2Int? cell)
        {
            OwnedItem item = ItemFor(id);
            Placement old = Bag.placements.FirstOrDefault(p => p.id == id);
            selected = null;
            if (item != null && cell is Vector2Int at && !(old != null && old.x == at.x && old.y == at.y && old.turns == turns))
            {
                if (Gear.CanPlace(db, Bag, item, turns, at.x, at.y))
                {
                    Bag.placements.RemoveAll(p => p.id == id);
                    Bag.placements.Add(new Placement { id = id, x = at.x, y = at.y, turns = turns });
                    SaveBag();
                    RenderInventory();
                    ui.Sew(id);
                    sound.Play("loot");
                    return;
                }
                ui.Say(db.ui.invalidPlacement);
            }
            RenderInventory();
        }

        public void HoverCell(Vector2Int? at)
        {
            if (screen != UiScreen.Inventory && !runInventory) return;
            if (picking != null) { ui.PickHover(Bag, picking, at); return; }
            ui.PreviewPiece(Bag, ItemFor(selected), turns, at);
        }

        // ---------------------------------------------------------------- 예견의 다락: 모이라 (19차)
        // 모이라에게 말을 걸면 모이라(MoiraRig)가 카드 넷을 쥔 손을 들고, 카드가 손에서 날아와 펼쳐진다(GameUI.Moira.cs):
        //   인벤토리 확장, 인벤토리 칸 강화 = 누르면 재봉 상자 판이 열리고(picking) 판 위에서 반투명하게 고른 자리(가장자리, 가로/세로 줄)를 확인하면 강화.
        //   욕망 최대치 = 바로 확인 창. 운명 읽기 = 파편을 내고 다음 등반 1층 속성의 암시를 듣는다(이미 읽었으면 다시 듣기).
        // 상인 단추의 '들고 갈 수 늘리기'(starter)도 같은 확인 창(ConfirmUpgrade)을 쓴다.

        public const string FateKey = "fate";
        string picking;          // 판에서 고르는 중인 강화 key (null = 아님)
        int pendingPick = -1;    // 확인 창에 올린 자리
        string moiraLine;        // 모이라의 지금 한 줄 (말을 걸 때, 운명 읽기 뒤)
        bool dealCards;          // 다음 RenderAttic 에서 카드를 손에서 새로 날린다

        int Level(UpgradeDef u) => Moira.Level(Profile, u.key);
        int Cost(UpgradeDef u) => Moira.Cost(Profile, u);
        bool Maxed(UpgradeDef u) => Moira.Maxed(db, Profile, u);
        UpgradeDef Upgrade(string key) => db.upgrades.FirstOrDefault(x => x.key == key);

        void InitMoira()
        {
            ui.DialogClosed += id =>   // 확인 창이 닫히면(확인, 취소, Esc) 카드 내용만 갱신
            {
                if (id == "upgrade" && screen == UiScreen.Attic && picking == null) RenderAttic();
            };
        }

        void RenderAttic()
        {
            HubConfig h = db.hub;
            var cards = new List<MoiraCardInfo>();
            foreach (UpgradeDef u in Moira.Upgrades(db))
            {
                if (u.key is Moira.Rows or Moira.Cols) continue;   // 칸 강화(lines)로 합쳤다
                bool max = Maxed(u);
                string key = u.key;
                cards.Add(new MoiraCardInfo
                {
                    key = key, icon = u.icon, name = u.name, text = u.text,
                    foot = max ? db.ui.upgradeMax : string.Format(h.cardPrice ?? "{0}", Cost(u)),   // 아래 = 드는 파편만
                    level = string.Format(h.cardLevel ?? "{0}", Level(u)),                          // 위 = 지금 단계
                    enabled = !max && Profile.shards >= Cost(u), opensBoard = Moira.NeedsPick(key),
                    pick = () => PickUpgrade(key),
                    locked = () => ui.Say(max ? db.ui.upgradeMax : h.noShards),
                });
            }
            bool read = Moira.FateRead(Profile);
            cards.Add(new MoiraCardInfo
            {
                key = FateKey, icon = h.fateIcon, name = h.fateName, text = h.fateText,
                foot = read ? h.fateReadFoot : string.Format(h.cardPrice ?? h.fateFoot ?? "{0}", h.fatePrice),
                enabled = read || Profile.shards >= h.fatePrice,
                pick = ReadFateCard, locked = () => ui.Say(h.noShards),
            });
            bool deal = dealCards;
            dealCards = false;
            ui.ShowMoiraCards(cards, deal ? moiraCardLine : null, Profile.shards, MoiraHand, deal);
        }

        // 카드가 날아 나가는 자리 = 모이라가 든 카드 부채 (패널 px)
        Vector2 MoiraHand() => hub != null && hub.moira != null ? ui.WorldToPanel(hub.moira.CardPoint) : new Vector2(960, 300);

        // 모이라에게 말을 걸 때: 한 줄을 새로 고르고 카드를 나눈다
        void TalkToMoira()
        {
            string[] lines = db.hub.moiraLines;
            moiraLine = lines != null && lines.Length > 0 ? lines[Random.Range(0, lines.Length)] : null;
            if (Moira.FateRead(Profile)) moiraLine = FateSpeech() ?? moiraLine;   // 읽어 둔 운명이 있으면 그 암시를 다시
            // 26차: 얼굴이 있으면 그 한 줄을 아래 대화창으로 → E 로 닫으면 카드 창 (카드 창 위 한 줄은 비움)
            if (OpenTalk(db.hub.moiraTitle, db.hub.moiraPortrait, moiraLine, () => OpenMoiraCards(""), db.hub.moiraTalkEnd)) return;
            OpenMoiraCards(moiraLine);
        }

        string moiraCardLine;   // 카드 창 위에 띄울 한 줄 (대화창으로 이미 말했으면 "")

        void OpenMoiraCards(string line)
        {
            moiraCardLine = line;
            dealCards = true;
            ShowScreen(UiScreen.Attic);
        }

        // 돌아가기, Esc: 카드가 모두 모이라 손으로 돌아간 뒤 방으로
        void LeaveMoira()
        {
            if (hub != null && hub.moira != null) hub.moira.Talking = false;
            ui.LeaveMoira(() => { if (screen == UiScreen.Attic) ShowScreen(UiScreen.Lobby); });
        }

        // 모이라 창의 카드
        void PickUpgrade(string key)
        {
            UpgradeDef u = Upgrade(key);
            if (u == null || Maxed(u)) return;
            if (Profile.shards < Cost(u)) { ui.Say(db.hub.noShards); return; }
            if (Moira.NeedsPick(key)) { BeginPick(key); return; }
            AskUpgrade(u, -1, string.Format(db.hub.confirmPlain ?? db.ui.upgradeBody, Cost(u), u.name));
        }

        string FateSpeech(ElementDef def = null)
        {
            def ??= db.elements?.Def(Moira.FateElement(Profile));
            if (def == null || string.IsNullOrEmpty(def.fateLine)) return null;
            return string.IsNullOrEmpty(db.hub.fateIntro) ? def.fateLine : db.hub.fateIntro + " " + def.fateLine;
        }

        // 22차 미래 보기: 점성구가 떠오름 → 파편 → 자세히 살펴보기(E) → 모이라가 구슬을 만지고 빨려 드는 줌 → 구슬 속 죄종 영상과 속삭임 자막 (GameUI.FateShow.cs, FateOrbView).
        // 끝나면(Esc 건너뛰기 포함) 원래 화면으로 돌아오고 모이라가 같은 미래를 한 줄로 남긴다.
        // def = 보여 줄 죄종 (개발자 모드 미리 보기). null 이면 읽어 둔 운명
        void ShowFate(bool paid, ElementDef def = null)
        {
            def ??= db.elements?.Def(Moira.FateElement(Profile));
            if (def == null) { ui.SayMoira(moiraLine); return; }
            Color tint = def.fateColor.a > 0 ? def.fateColor : def.hintColor.a > 0 ? def.hintColor : Color.white;   // 구슬, 자막, 구슬 바깥 색
            string[] lines = def.fateWhispers != null && def.fateWhispers.Length > 0 ? def.fateWhispers : new[] { def.fateLine };
            MoiraRig rig = hub != null ? hub.moira : null;
            if (rig != null) rig.Talking = false;   // 카드를 내려놓고 구슬을 본다
            ui.ShowFate(lines, tint, hub != null ? hub.fateOrb : null, def.element, def.fateVideo, id => sound.Play(id), () =>
            {
                if (rig != null && screen == UiScreen.Attic) rig.Talking = true;
                ui.SayMoira(moiraLine);
            }, paid);
        }

        void ReadFateCard()
        {
            if (Moira.FateRead(Profile))   // 다시 듣기 (파편 없음, 점성구부터)
            {
                moiraLine = FateSpeech();
                RenderAttic();
                ShowFate(false);
                return;
            }
            if (Profile.shards < db.hub.fatePrice) { ui.Say(db.hub.noShards); RenderAttic(); return; }
            pendingUpgrade = FateKey;
            pendingPick = -1;
            ui.ShowUpgradeConfirm(db.hub.moiraEyebrowConfirm, db.hub.moiraTitleConfirm, string.Format(db.hub.fateConfirm ?? "{0}", db.hub.fatePrice), db.hub.moiraConfirmButton);
        }

        void AskUpgrade(UpgradeDef u, int pick, string body)
        {
            pendingUpgrade = u.key;
            pendingPick = pick;
            bool merchant = u.key == Unlocks.StarterKey;
            ui.ShowUpgradeConfirm(merchant ? db.hub.slotEyebrow : db.hub.moiraEyebrowConfirm, merchant ? db.hub.slotTitle : db.hub.moiraTitleConfirm,
                body, merchant ? db.hub.slotConfirm : db.hub.moiraConfirmButton);
        }

        void BeginPick(string key)
        {
            picking = key;
            selected = null;
            ShowScreen(UiScreen.Inventory);
            sound.Play("loot");
        }

        void EndPick()
        {
            picking = null;
            pendingPick = -1;
            dealCards = true;
            ui.ClearMoiraCards();
            ShowScreen(UiScreen.Attic);
        }

        // 판 위 고르기: 칸 강화와 확장은 판 가장자리 손잡이(PickHandle, PickSide)로 고른다. (옛 rows/cols 는 칸을 눌러 줄)
        void PickAt(Vector2Int cell)
        {
            if (picking == Moira.Rows) PickLine(cell.y);
            else if (picking == Moira.Cols) PickLine(cell.x);
        }

        public void PickSide(int side) { if (picking == Moira.Expansion) PickLine(side); }

        // 칸 강화 손잡이: 가로 줄 = 줄 번호, 세로 줄 = Moira.ColBase + 열 번호
        public void PickHandle(int pick) { if (picking == Moira.Lines) PickLine(pick); }

        void PickLine(int pick)
        {
            UpgradeDef u = Upgrade(picking);
            if (u == null) return;
            if (Maxed(u)) { ui.Say(db.ui.upgradeMax); return; }
            if (!Moira.CanPick(db, Profile, picking, pick)) { ui.Say(db.hub.lineTaken); return; }
            if (Profile.shards < Cost(u)) { ui.Say(db.hub.noShards); return; }
            HubConfig h = db.hub;
            string body = picking switch
            {
                Moira.Lines => string.Format(h.confirmLine, pick >= Moira.ColBase ? string.Format(h.colName, pick - Moira.ColBase + 1) : string.Format(h.rowName, pick + 1), Cost(u), u.name),
                Moira.Rows => string.Format(h.confirmRow, pick + 1, Cost(u), u.name),
                Moira.Cols => string.Format(h.confirmCol, pick + 1, Cost(u), u.name),
                _ => string.Format(h.confirmExpand, h.sideNames != null && pick < h.sideNames.Length ? h.sideNames[pick] : pick.ToString(), Cost(u), u.name),
            };
            AskUpgrade(u, pick, body);
        }

        public void ConfirmUpgrade()
        {
            if (pendingUpgrade == FateKey)
            {
                ElementDef read = Moira.ReadFate(db, Profile, () => Random.value);
                if (read == null) return;
                Gear.Save(db, Profile);
                moiraLine = FateSpeech();
                ui.CloseDialog();   // → RenderAttic (카드 갱신)
                ui.UpdateMeta(Profile);
                sound.Play("upgrade");
                ShowFate(true);
                return;
            }
            UpgradeDef u = Upgrade(pendingUpgrade);
            float oldMax = db.desire.maxBase + Profile.capacity * db.desire.capacityStep;   // 22차 욕망 최대치 연출의 시작 길이
            int oldCells = StampCells(u);   // 23차: 쪽지에 늘어난 칸 수
            if (u == null || !Moira.Apply(db, Profile, u, pendingPick)) return;
            int addedCells = StampCells(u) - oldCells;
            Gear.Save(db, Profile);
            int picked = pendingPick;
            pendingPick = -1;
            ui.CloseDialog();   // 모이라 창이면 DialogClosed → RenderAttic
            ui.UpdateMeta(Profile);
            sound.Play("upgrade");
            System.Action<string> play = id => { if (!string.IsNullOrEmpty(id)) sound.Play(id); };
            string stamp = u.key == Moira.Expansion ? db.hub.expandStamp
                : u.key == Unlocks.StarterKey ? (string.IsNullOrEmpty(db.hub.slotStamp) ? db.hub.expandStamp : db.hub.slotStamp) : null;
            if (!string.IsNullOrEmpty(stamp)) stamp = string.Format(stamp, addedCells);   // 데이터 틀 "칸이 {0}칸 확장되었습니다"
            if (u.key == Moira.Capacity && db.hub.vesselShow != null)   // 22차: 동그란 번쩍임과 아래 작은 알림 대신 카드 위 욕망 게이지가 자란다 (GameUI.Vessel.cs)
                ui.ShowVessel(oldMax, db.desire.maxBase + Profile.capacity * db.desire.capacityStep, play);
            else if (!string.IsNullOrEmpty(stamp) && db.hub.stampShow != null) { }   // 22차: 칸이 늘면 종이 쪽지 + 붉은 도장 '쿵' (아래, 실 잇기 뒤)
            else
            {
                ui.RoomFlash();
                ui.Say(string.Format(db.ui.upgradeDone, u.name, Level(u)));
            }
            bool stamped = !string.IsNullOrEmpty(stamp) && db.hub.stampShow != null && u.key != Moira.Capacity;
            if (u.key == Unlocks.StarterKey) { ShowHubShop(); if (stamped) ui.ShowStamp(stamp, play); return; }   // 단추 메뉴로
            if (picking != null)   // 판에 남아 바뀐 줄을 보여 준다 (이어서 더 고를 수 있음)
            {
                selected = null;
                RenderInventory();
                ui.PlayLineGrow(Profile, picking, picked, id => sound.Play(id));   // 20차: 실이 첫 칸에서 끝 칸까지 이어지며 칸이 생기거나 금빛으로 채워짐
            }
            if (stamped) ui.ShowStamp(stamp, play, ui.GrowLeft);   // 22차: 칸이 다 자란 뒤 확인 도장 (실 머리가 도장 아래에 겹쳐 손잡이처럼 보이지 않게)
        }

        // 23차: 확장 쪽지에 쓸 칸 수 (판 확장 = 판 넓이, 퍼즐 칸 추가 = 챙길 수 있는 칸)
        int StampCells(UpgradeDef u)
        {
            if (u == null) return 0;
            if (u.key == Unlocks.StarterKey) return Unlocks.StarterCells(db, Profile);
            var (width, height, _) = Gear.Dimensions(db, Profile);
            return width * height;
        }

        // ---------------------------------------------------------------- frame

        void SyncDialog()
        {
            if (Run == null) return;
            if (Run.outcome == Outcome.Dead && !animatingDeath)
            {
                animatingDeath = true;
                deathClock = Clock;
                ui.CloseDialog();
            }
            if (animatingDeath)
            {
                if (Clock - deathClock >= deathDuration) Finish(Outcome.Dead);
                return;
            }
            if (Run.outcome != Outcome.None) { Finish(Run.outcome); return; }
            if (Run.phase == Phase.Victory) Finish(Outcome.Clear);
        }

        void ReadKeys()
        {
            Keyboard k = Keyboard.current;
            if (k == null || FloorFading) return;   // 23차: 욕망을 고른 뒤 다음 층으로 넘어가는 동안은 키를 받지 않는다
            if (ui.SettingsCapturing) return;       // 24차: 환경설정에서 새 키를 받는 중 (그 프레임의 Esc 도 창이 먹는다)
            if (k.escapeKey.wasPressedThisFrame) Escape();
            if (Opened == "settings") return;       // 24차: 환경설정 창이 열린 동안은 Esc 만
            // 24차: 키는 모두 환경설정의 키 설정을 거친다 (Settings.cs, 기본값 GameDatabase.settings.keys)
            if (Settings.Pressed(KeyAction.StartRun) && screen == UiScreen.Lobby && Run == null && Opened == "") StartRun();
            if (Settings.Pressed(KeyAction.Rotate) && (screen == UiScreen.Inventory || runInventory)) Rotate();
            if (IsCombat && Settings.Pressed(KeyAction.Dash)) dashRequested = true;
            if (IsCombat && Settings.Pressed(KeyAction.Skill)) skillRequested = true;   // 30차 아버지의 도안 능력
            if (IsCombat && Run.freeze <= 0) DrinkPotion();   // 23차 포션: 숫자키 1~5
            bool interact = Settings.Pressed(KeyAction.Interact);
            if (interact && ui.TalkOpen) AdvanceTalk();            // 26차 아래 대화창: 다 찍기 → 닫기 (GameController.Npc.cs)
            else if (interact && ui.FateShowing) ui.AdvanceFate();   // 22차 미래 보기: 자세히 살펴보기, 돌아가기
            else if (interact && !runInventory) Interact();
            if (Settings.Pressed(KeyAction.Inventory)) { if (Run != null) ToggleRunInventory(); else ToggleOutgameInventory(); }   // 20차: 아웃게임에서도 언제든 I
        }

        // 23차 포션 칸: 포션 키(기본 숫자줄 1~5, 숫자 패드는 늘 같이) → 그 칸의 포션을 마신다 (Combat.UsePotion, CombatPotions.cs)
        void DrinkPotion()
        {
            for (int i = 0; i < Run.potions.Length && i < 5; i++)
            {
                if (!Settings.Pressed(KeyAction.Potion1 + i)) continue;
                PotionDef def = Potions.Def(db, Run.potions[i].id);
                if (def != null && Combat.UsePotion(Run, i)) ui.PotionUsed(i, def.color);
                return;
            }
        }

        // 17차 Esc: 맨 위에 열린 창부터 닫는다. 증강·아이템 창은 닫아도 나중에 E 로 다시 연다.
        // 일기 게시판은 DiaryBoard 가 스스로 Esc 를 받는다(쪽지 → 게시판 순서). 고르기 전에는 못 닫는 욕망 제안만 남긴다.
        void Escape()
        {
            if (runInventory) { CloseRunInventory(); return; }
            if (ui.FateShowing) { ui.SkipFate(); return; }   // 22차 미래 보기: 건너뛰기
            switch (Opened)
            {
                case "diary": case "desire": return;
                case "retreat": CancelRetreat(); return;
                case "settings": CloseSettings(); return;   // 24차 환경설정 (등반 중이면 일시 정지도 풀림)
                case "": break;
                default: ui.CloseDialog(); return;
            }
            if (Run == null)
            {
                if (screen is UiScreen.Inventory or UiScreen.Attic) BackFromRoom();   // 챙기기 판, 모이라의 줄 고르기, 모이라 창
                else OpenSettings();   // 24차: 열린 창이 없으면 환경설정
                return;
            }
            TogglePause();
        }

        CombatInput ReadCombatInput()
        {
            var input = new CombatInput();
            Mouse m = Mouse.current;
            Vector2 move = MoveKeys();
            input.x = move.x;
            input.y = move.y;
            if (m != null)
            {
                Vector2 screenPos = m.position.ReadValue();
                aim = Space.WorldToArena(worldCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, -worldCamera.transform.position.z)));
                bool overUI = ui.PointerOverUI(screenPos);
                if (m.leftButton.wasPressedThisFrame && !overUI) { fireRequested = true; holdingFire = true; }
                if (!m.leftButton.isPressed) holdingFire = false;
                if (m.rightButton.wasPressedThisFrame && !overUI) pullRequested = true;
            }
            if (autopilot != null && autopilot.isActiveAndEnabled) autopilot.Drive(Run, ref input, ref aim, ref fireRequested, ref pullRequested, ref dashRequested);
            input.shoot = holdingFire || fireRequested;
            input.pull = pullRequested;
            input.dash = dashRequested;
            input.skill = skillRequested;
            input.aim = aim;
            return input;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .032f);
            ui.Tick();
            ReadKeys();
            TickHub(dt);   // 15차: 허브 걷기 (로비일 때만)
            TickMerchant();   // 16차: 상인 단추 자세와 말풍선 (GameController.Merchant.cs)
            TickNpcs(dt);     // 23차: NPC 말하기 자세와 말풍선 (GameController.Npc.cs)
            ui.BeginLabels();
            TickFloorFade();   // 23차: 욕망을 고른 뒤 어두워지며 다음 층으로 (GameController.FloorFade.cs)
            TickDesireSignal();   // 29차: 욕망 50%·80% 심장 소리와 가장자리 실 (GameController.DesireSignal.cs)
            if (IsCombat)
            {
                bool canAct = Run.freeze <= 0;
                Combat.Update(Run, dt, FloorFading ? new CombatInput { aim = aim } : ReadCombatInput());   // 23차: 넘어가는 동안은 제자리
                if (canAct) { fireRequested = false; pullRequested = false; dashRequested = false; skillRequested = false; }
                if (Combat.DesireFraction(Run) >= db.desire.highFraction && Clock - lastWhisper > whisperInterval) { sound.Play("whisper"); lastWhisper = Clock; }
            }
            else { fireRequested = false; pullRequested = false; dashRequested = false; skillRequested = false; holdingFire = false; }
            if (Run != null)
            {
                foreach (GameEvent e in Run.events)
                {
                    // 12-02: 창이 떠 있는 동안(탑 NPC 가 경험치를 줄 때) 레벨업은 붙잡아 둠 — 시간이 멈춰 몸이 초록으로 굳어 보였음. 창을 닫으면 처음부터
                    if (e.type == "levelup" && Opened != "") { heldLevelUps++; Run.player.levelUp = 0; continue; }
                    sound.PlayEvent(e.type, e.count, e.type == "pull" ? 1 + Run.combo * .12f : 1);   // 24차-hit-audio: 겹이 있는 이벤트는 여러 겹
                    if (e.type is "loot" or "empty") ui.Say(e.message);
                    else if (e.type != "pull" && !string.IsNullOrEmpty(e.message)) ui.Banner(e.message, e.type == "desire" ? 3.2f : e.type == "round" ? 2f + GameUI.BannerFade : 1.7f);   // 29차: 라운드 입장 띠는 2초 보인 뒤 .5초 동안 사라짐   // 12-01: 당기기 결과 띠("실 명중 n회, 피해 전달 n체")는 안 띄움 (문구는 분노 울부짖는 재봉틀이 헛당기기 판정에 씀)
                }
                Run.events.Clear();
                if (heldLevelUps > 0 && IsCombat)
                {
                    Run.player.levelUp = db.visual.levelUpTime;
                    sound.PlayEvent("levelup", 1, 1);
                    heldLevelUps = 0;
                }
                float heroTime = Run.outcome == Outcome.Dead ? Mathf.Min(deathDuration, Clock - (animatingDeath ? deathClock : Clock)) : Run.player.actionTime;
                // 24차 프레임 스톱: 멈춘 동안은 그림 시계도 멈춘다 (몬스터 몸짓, 장식, 드롭이 같이 선다). 카메라 흔들림만 진짜 시계로
                if (!Run.FrameHeld) frameClock += Time.unscaledDeltaTime;
                arena.Render(Run, aim, frameClock, IsCombat, heroTime, Combat.Nearest(Run), Clock);
                ApplyPostFx();
                ui.UpdateHud(Run, Combat);
                ui.UpdatePotions(Run);   // 23차 포션 칸 (GameUI.Potions.cs)
                ui.UpdateMythicSkill(Run, Combat);   // 30차 아버지의 도안 능력 칸 (GameUI.Mythic.cs)
                ui.UpdateMeta(Profile);
                SyncDialog();
                if (Opened == "shop" && Run != null)
                {
                    if (Clock >= shop.end && !shop.expired) { shop.expired = true; ShowShop(); }
                    ui.SetSaleLabel(SaleLabel());
                }
            }
            TickMinimap();   // 25차 미니맵 (GameController.Minimap.cs)
            ui.EndLabels();
        }

        void ApplyPostFx()
        {
            RunState r = Run;
            float fraction = Combat.DesireFraction(r);
            Shader.SetGlobalFloat(EnabledId, 1);
            Shader.SetGlobalFloat(MotionId, 1);
            PostFxLook look = db.postFx;   // 24차: 잉크 외곽선, 색 보정, 종이 결, 비네트 세기 (재봉실과 캐릭터가 달라 보이지 않게)
            Shader.SetGlobalVector(LookId, look != null ? new Vector4(look.ink, look.tone, look.paper, look.vignette) : Vector4.one);
            Shader.SetGlobalFloat(DesireId, Mathf.Max(0, fraction - .4f) / .6f);
            Color tint = r.flashTint;
            Shader.SetGlobalVector(FlashId, new Vector4(tint.r, tint.g, tint.b, Mathf.Min(.07f, r.flash * .5f)));
            Shader.SetGlobalFloat(SnapId, r.snapFlash > 0 ? .12f * Mathf.Pow(r.snapFlash / db.feel.cutFlash, 1.6f) : 0);
            Shader.SetGlobalFloat(HurtId, r.hurtFlash > 0 ? Mathf.Pow(r.hurtFlash / db.hero.hurtFlash, 1.5f) : 0);
            // 정화된 화면은 비네트·욕망 테두리가 약해진다 (고리가 화면을 덮은 정도만큼).
            float purified = arena.PurifiedCoverage(r);
            float border = fraction >= db.desire.highFraction ? Mathf.Clamp((fraction - .3f) * .81f, 0, .65f) + Mathf.Sin(Clock * 3) * .055f : 0;
            Shader.SetGlobalFloat(BorderId, border * (1 - purified));
            Shader.SetGlobalFloat(PurifiedId, purified * db.purify.vignetteCut);
            // 욕망이 warpFrom(80%) 이상이면 화면이 붉게 일렁인다.
            DesireConfig d = db.desire;
            float warp = d.warpFrom < 1 ? Mathf.Clamp01((fraction - d.warpFrom) / (1 - d.warpFrom)) : 0;
            if (fraction >= d.warpFrom) warp = Mathf.Max(warp, .15f);
            Shader.SetGlobalFloat(WarpId, warp * (1 - purified));
            Shader.SetGlobalColor(WarpTintId, d.warpTint);
            Shader.SetGlobalVector(WarpParamsId, new Vector4(d.warpAmplitude, d.warpFrequency, d.warpSpeed, 0));
            Shader.SetGlobalFloat(CanvasHeightId, db.arena.canvasHeight * arena.Zoom);
            Shader.SetGlobalFloat(LoveId, Combat.LustBossGlow(r) * (.85f + .15f * Mathf.Sin(Clock * 5)));   // 29차 색욕 보스 넋 놓음: 분홍 테두리
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            holdingFire = false; fireRequested = false; pullRequested = false; dashRequested = false; skillRequested = false;
            if (IsCombat && (autopilot == null || !autopilot.isActiveAndEnabled)) TogglePause();
        }
    }
}
