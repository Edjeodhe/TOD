# 욕망의 탑 (가제) — 핸드오프

> 원본: `욕망의 탑 (가제) 기획서2.pptx` (27p, 2026.11.18 초안)
> 이 문서는 기획서의 메카닉스를 구현 가능한 규칙/수치로 정리하고, 현재 웹 프로토타입의 구조와 남은 결정 사항을 넘기기 위한 문서입니다.
> **(임시)** 표시는 기획서 원문에서도 임시값이거나, 원문이 비어 있어 구현 쪽에서 해석해 채운 값입니다.

## ⚠ 작업 규칙 (모든 작업에 적용, 2026-11-23~)

- **Unity 객체의 생성과 수정은 MCP(`UnityMCP`, MCP for Unity)로 에디터에서 직접 합니다.** 씬, GameObject, 컴포넌트와 그 값, 프리팹, 머티리얼 등이 대상이며, 코드에 하드코딩해 만들거나 고치지 않습니다.
- **예외는 템플릿 슬롯 복제입니다.** MCP로 미리 만든 템플릿(프리팹, 풀 슬롯, UI 템플릿)을 런타임에 복제하는 일은 코드로 합니다.
- **게임 데이터도 코드에 두지 않습니다.** 적 스탯, 증강, 퍼즐 조각, 상점 품목, 타격감 수치가 대상입니다. 코드에는 빈 필드만 선언하고, 실제 값은 데이터 프리팹이나 씬 컴포넌트에 MCP `update_component`로 넣습니다.
- **UI는 UXML/USS 에셋 파일로 작성합니다.** UIDocument GameObject는 MCP로 만듭니다. 목록형 UI는 UXML 템플릿을 복제합니다.
- **MCP 도구로 할 수 없는 작업**(파이프라인 에셋, Input Actions, Project Settings, 에셋 이동)은 먼저 `execute_menu_item`으로 시도합니다. 안 되면 설정 파일이나 에셋 파일을 직접 편집하고, 그 내용을 보고합니다.
- **실에 붙는 이펙트는 실을 완전히 덮게 만듭니다.** 이펙트가 도는 동안 맨 실(가는 선·땋은 결)이 보이면 안 됩니다. 실보다 넓은 속성 빛과 장식으로 감싸 화려함을 강조합니다. 밝은 색은 여러 가닥이 겹치면 하얗게 날아가므로 세기를 낮춥니다. (2026-11-23 사용자 요청, 11차 참고)
- **이미지 도구:** 실·이펙트처럼 움직이는 VFX는 **Blender 5.3** CLI 스크립트로 만듭니다(`C:/Program Files/Blender Foundation/Blender 5.3/blender.exe -b -P tools/render_*.py -- C:/Project/TOD`). 아이콘·조각 같은 그림 한 장짜리는 **Codex CLI**로 만듭니다(`%LOCALAPPDATA%\OpenAI\Codex\bin\<해시>\codex.exe exec -s workspace-write --skip-git-repo-check -i <참고 그림> - < tools/codex_prompts/<이름>.txt`). Unity↔Blender 실시간 연결은 MCP `blender_bridge`입니다(아래 "Blender 연결").
- 작업 전 이 규칙을 먼저 확인합니다. 판단이 애매하면 사용자에게 질문한 뒤 진행합니다.

## Unity 포팅 결정 사항 (2026-11-23)

| 항목 | 결정 |
|---|---|
| 뷰 | 2D 직교 + Y정렬. 웹판의 1000×700 전투장 좌표와 `PROJECTION_Y .67`을 그대로 씁니다. |
| 렌더 파이프라인 | URP 2D 렌더러, Linear 색공간 |
| 주인공 리그 | **(2026-11-23 변경)** Unity 뼈대 계층(`Arena/Hero/Rig`) + C# 동작(`HeroRig`). 웹 `rig.html`·rig json 은 더 이상 Unity 에서 읽지 않습니다. |
| 웹판 | 동결하고 `web/`로 옮깁니다. Unity Assets에는 런타임 아트만 두고, 원본 시트와 .blend는 `art_src/`로 옮깁니다. |
| UI | UI Toolkit, **주아(Jua) 폰트** (14차에 갈무리에서 바꿈. 갈무리는 주아에 없는 기호 전용 대체 글꼴로만 남음) |
| 플랫폼·입력 | PC 키보드·마우스, New Input System |
| 사운드 | 웹판 오실레이터 효과음을 C#에서 AudioClip으로 생성합니다. |
| 그리기 | GameObject 기반: SpriteRenderer, LineRenderer, ParticleSystem과 커스텀 셰이더 |
| 화면 배치 | 게임식 전체화면: 타이틀 → 로비(등반/재봉 상자/다락) → 전투(모서리 HUD) |
| 진행 | 전투, 아웃게임, VFX, 후처리를 한 번에 옮깁니다. |

## 진행 중 작업 — 2차 개편 (2026-11-23 시작)

> 작업이 끊기면 여기서 이어 갑니다. 단계를 마칠 때마다 체크합니다.

### 사용자 결정
- **층 구성:** 생존 R1(90초) → 생존 R2(120초) → 쉬어가기 → 보스. 생존 라운드는 시간을 버티면 클리어됩니다.
- **컨셉:** 임시 10개 중 층마다 3개를 무작위로 뽑아 R1·R2·보스 라운드에 하나씩 씁니다. 컨셉은 바닥·등불 색조, 몬스터 구성 비율, 스폰 속도와 난이도 배율을 바꿉니다.
- **맵:** 경계가 있는 큰 맵(4000×2800)이고 카메라가 캐릭터를 따라갑니다. 바닥은 카메라 주변만 청크 단위로 생성·재활용합니다. 라운드마다 새 맵입니다.
- **라운드 종료:**
  - 시간이 끝나면 스폰이 멈추고 남은 적은 사라지며, 드롭은 자동 회수됩니다.
  - 화면 가운데(캐릭터 근처)에 이펙트와 함께 계단이 나타나고 "위로 올라가기"가 뜹니다. 계단 가까이에서 **E**를 누르면 올라갑니다.
- **증강:**
  - 전투 중에는 고르지 않습니다. 라운드가 끝난 뒤 아무 데서나 E를 누르면 쌓인 수만큼 3택 1을 고릅니다.
  - 증강은 능력치 전용입니다. 규칙형 4개는 데이터에서 빼고 코드만 남깁니다.
- **쉬어가는 라운드:**
  - 아티팩트(퍼즐 조각) 3개 중 1개를 고릅니다. 상인은 50% 확률로 나오며 조각은 팔지 않습니다.
  - 아이템은 층마다 이 1개뿐입니다. 정예·보스의 조각 드롭은 없앱니다.
- **바늘:**
  - 발사 간격 0.55초, 사거리 340, 속도는 기존의 약 60%입니다. 셋 다 능력치이고 증강으로 올립니다.
  - 손 높이로 곧게 날다가 끝에서 바닥에 수직으로 박힙니다.
  - 박힌 자리의 원을 더 잘 보이게 합니다.
- **버그:** 우클릭으로 당긴 뒤 실이 맵에 잠깐 남는 현상. 원인 후보는 당기기 연출이 당긴 순간의 플레이어 위치로 감겨 들어가는 것입니다.
- **스폰:** 무작위 요소를 넣고, 유형별로 간격과 마릿수를 차등합니다(예: 근접 1초에 3마리, 원거리 3초에 1마리). 몬스터는 오브젝트 풀링을 씁니다.
- **보스 정화:**
  - 캐릭터에서 상아·청록 빛의 고리가 바닥을 따라 4초에 걸쳐 퍼지고, 카메라가 줌아웃됩니다.
  - 고리가 지나간 바닥은 채도와 밝기가 회복되고, 비네트와 욕망 테두리가 약해집니다. 정화된 상태는 그 층을 떠날 때까지 유지됩니다.
  - 욕망 흡수 제안은 정화 후 계단에서 E를 눌렀을 때 뜹니다.
- **욕망 80% 이상:** 화면이 살짝 붉어지며 일렁입니다(후처리).

### 단계
- [x] 1. 데이터 구조: 맵·라운드·컨셉·스폰 표·증강 효과·정화·일렁임·바늘 연출 값 (`GameDatabase.cs`. 값 입력은 6단계)
- [x] 2. 시뮬레이션: 라운드 흐름, 스폰 표, 적 풀, 계단·제단·상인, 증강 대기, 아티팩트, 바늘 능력치 (`Combat.cs`, `RunState.cs`)
  - Phase는 Combat / Purifying / Cleared / Victory입니다. `Combat.Ascend`, `Nearest`, `TakeArtifact`, `PurifyRadius`, `TimeLeft`를 추가했습니다.
  - 당기기 잔상 수정: Pull·Cut 이펙트에 `followHero`를 넣었고, 뷰가 현재 손 위치로 감기게 합니다.
- [x] 3. 뷰: 카메라 추적·줌, 바닥 청크, 맵 경계, 바늘 비행·박힘, 박힘 원, 당기기 잔상 수정, 계단·제단·상인, 정화
  - `CameraRig`(추적·줌), `BackgroundView`+`ChunkView`(청크), `ArenaRenderer`의 카메라·맵 벽/테두리·계단/제단/상인·정화 고리·정화 셰이더 전역값(`_TOD_PurifyCircle/Look/Fill`). 데이터 필드 추가: `MapConfig` 벽·테두리 색과 아치, `RenderPalette` 계단 빛·안내 문구 색.
  - 바늘(`NeedleVisual`): 나는 동안 바닥에서 `flightLift`(캔버스 px)만큼 떠서 곧게 날고, 떨어지면 `diveTime`초 동안 수직으로 떨어져 박힌다. 박힌 각도는 `stickAngle`(도, 90 = 수직), 날아온 쪽으로 `stickTilt`(도)만큼 기운다. 박힘 원은 `ringRadius/Width/Glow(가산 빛 두께)/Pulse(반지름 흔들림 px)/PulseSpeed/Alpha`.
  - 당기기 잔상: `Fx.followHero`이면 `DrawPullSnap`·`DrawCut`의 시작점이 그 프레임의 손 위치(`handNow`). 감기는 타이밍은 `pullSnapDelay`(0~1, 기존 .16)·`pullSnapPower`(기존 2.4).
  - SpriteFX `_Purify`: 고리 안쪽 바닥의 컨셉 덮개를 걷고 `floorBright/floorSat`로 되살림, `floorFill`로 덮음, `edgeSoftness` px로 경계를 부드럽게. 바닥 청크는 `BackgroundView.Paint`가 프로퍼티 블록으로 켬.
  - 상인 임시 그림: `tools/make_unity_helper_art.py` → `Assets/Art/Generated/merchant.png`.
- **MCP 교체 (2026-11-23):** gamelovers `mcp-unity`를 CoplayDev **MCP for Unity v10.3.0**(Window > MCP for Unity)으로 바꿨습니다. `.mcp.json`은 `UnityMCP`(HTTP `localhost:8080/mcp`)입니다. 아래 "MCP 관련 주의"의 `[TOD patch]` 기능은 더 이상 없습니다.
- [x] 4. 후처리: 정화·일렁임 (`PostFX.shader`: `_TOD_Purified`만큼 비네트 약화, `_TOD_Warp`로 화면이 물결치고 `_TOD_WarpTint`로 붉어짐. `_TOD_WarpParams` = 폭(캔버스 px), 물결 수, 속도)
- [x] 5. UI: 타이머, E 안내, 아티팩트 대화 상자, 라운드 목록(4칸 + 컨셉 이름)
- [x] 6. MCP: 씬 정리(배경 → 청크 템플릿), 새 템플릿, 데이터 입력
  - `Arena/Background`: 고정 화면용 `FloorTint/Dusk/Frame`과 등불 6개를 지우고 `Chunks/ChunkTemplate`(ChunkView: Floor + Lamps/Lamp0~2)으로 바꿈. `Fill`은 맵 전체를 덮게 키움. `Shade`는 `BackgroundView`가 매 프레임 카메라 중심으로 옮김. 예전 바닥 덮개 역할은 컨셉 `floorFill`이 맡음(정화되면 걷힘).
  - `ArenaRenderer`의 `stairs/altar/merchant/archSprite` = `Assets/Art/Generated/*.png`(TOD/Setup/1로 스프라이트 임포트). `CameraRig.baseSize` 2.95.
  - `GameDatabase` 입력값(임시): 맵 4000×2800(벽 25~3975 × 24~2775), 청크 481.28(바닥 타일 1장)·청크당 등불 1, 라운드 순서 생존·생존·쉬어가기·보스(90초/120초), 계단은 플레이어 위쪽 120, 상인 확률 .5, 아티팩트 3택. 컨셉 10개(잿빛 회랑·핏빛 연회·얼어붙은 성가대·녹슨 태엽·곰팡이 정원·거울 무도회·젖은 다락·그을린 재봉실·속삭이는 서고·굶주린 식탁). 스폰 표: 스토커 2.2초마다 3±1마리, 차저 6초마다 1±1(12초부터), 슈터 3초마다 1(18초부터), 최대 36마리, 화면 밖 600~800.
  - 바늘: `hero.shotInterval` .55, `needle.reach` 340, `launch/settle` 1860/336(기존 60%). `needleVisual.flightLift` 20(사격 중 손 높이 실측 약 18px).
  - 증강: 규칙형 4개(bounce·dashThread·earlyKnot·echo)를 데이터에서 뺌. 능력치형 8개(fire·damage·supply·light·calm + 새 reach·swift·stride)에 `effects`를 넣음. `minFireInterval` .25.
  - 정화(4초, 줌 1.6), 욕망 일렁임(80%부터, 붉은 막 .12), 계단 빛·안내 문구 색과 UI 문구도 입력.
- [x] 7. 테스트 갱신, 플레이 검증, 커밋
  - `AugmentChoicesAreUniqueStatOnly`로 교체(규칙형 없음 + fire·reach 적용 확인). EditMode 5개 통과.
  - 플레이(자동 조작 + 시간 건너뛰기)로 확인: 생존 R1 타이머 → 시간 종료 → 계단·"E 위로 올라가기" → R2(새 컨셉) → 쉬어가기(제단·상인·계단, 아티팩트 대화 상자) → 보스 → 정화 고리·줌아웃·바닥 회복 → 계단에서 E → 욕망 제안 → 2층. 바늘이 손 높이로 날다 수직으로 박히고 원이 보임. 욕망 95%에서 붉은 막.
  - 남은 것: 사람이 직접 한 플레이, 일렁임 움직임(정지 화면으로는 확인 불가), 당기기 잔상 수정의 눈 확인, 값 다듬기(정화된 바닥이 조금 밝고 평평함, 계단 바닥 빛이 단단한 원판으로 보임).

## 28차 조율 (2026-11-30) — 세트·아이템 재구성 (기본 능력치 → 증강, 7죄종 세트 새로, 아이템 140개) — 2단계 완료(커밋 92e6d6e, origin/main)

> **끊기면 여기서 이어 갑니다.** 모든 결정은 `기획서/20261130_세트·아이템 재구성 설계.md`(세트 효과 표, 8개 새 능력, 죄종별 아이템 20개, 작업 나누기, 끝의 '죄종 세션 안내'). 조율 세션은 Claude 데스크톱 앱의 이 대화(27차를 한 세션)입니다.

### 사용자 요청 (원문 요지)
- 실 피해·이동 속도 같은 기본 능력치 업그레이드는 전부 **레벨업 증강**으로. 아이템은 7죄종 특성에 맞게 다시 짬: 죄종마다 **일반 8 · 레어 6 · 유니크 4 · 레전더리 2**. 아이템 특성은 조율 세션이 질문으로 제시 → 사용자가 고름(7죄종 모두 고름, 문서에 있음).
- 세트 효과도 새로. 예: 탐욕 = 실을 던질 때마다 보유 금화를 비율로 바꿔 그만큼 금화 동전이 적을 공격(세피리아 '팔라스의 카드' 참고). **동전은 살짝 포물선**, 탐욕 세트를 모을수록 금화 획득률 증가·보유 금화만큼 피해 증가·동전 많이·타수 많이.
- 세트는 **2개부터 켜지고 짝수(2/4/6/8)마다 강화**, 단계가 오를수록 **타수가 여러 개 나가 눈이 즐겁고 타격감 맛있게**, **8개면 수치뿐 아니라 새 능력**.
- 교만은 사용자가 바꿈: 적에게 왕관을 넘기지 않고 **일정 시간마다 주인공 머리 위에 왕관이 자동으로 씌워지고(그림으로 보임) 쓴 동안 피해 증가·버프·이펙트**.
- "세션 분할해서 작업".

### 세션 (모두 같은 폴더 `C:\Project\TOD`, 커밋 금지, Unity 잠금 규칙)
| 세션 | id | 할 일 | 상태 (2026-11-30) |
|---|---|---|---|
| 28-frame | local_63d3e745-739a-4740-ba71-2c27a66e4092 | 세트 2/4/6/8 단계 표, 죄종 진입점, 조각 154개(죄종 140 + 신화 14), 기본 능력치 뺌 | 완료(아래 `28차-frame`) |
| 28-augment | local_be2f30b7-32e1-49f2-8bd3-1365b4d9bb08 | 증강 4개(충전 속도·바늘 갈래·실 굵기·입장 욕망) | 완료(아래 `28차-augment`) |
| 28-greed | local_1795a77d-c34b-4418-bda5-5af76649fd92 | 탐욕 금화 투척 + 금화 비 + 아이템 20 | 완료(아래 `28차-greed`) |
| 28-wrath | local_c7fccd8f-2f48-44ca-9f2a-3e55ddb8fca0 | 분노 타오르는 바늘 + 불기둥 + 아이템 20 | 완료(아래 `28차-wrath`) |
| 28-sloth | local_56baa042-6df0-480b-8d7b-9da423676aa5 | 나태 미루기 + 긴 낮잠 + 아이템 20 | 완료(아래 `28차-sloth`) |
| 28-envy | local_b08cc10f-ec78-4272-84f1-b3ed12e321d0 | 시기 독 번짐 + 질투의 폭발 + 아이템 20 | 완료(아래 `28차-envy`) |
| 28-gluttony | local_47b2fd39-21e4-403c-894c-ded7d651896a | 식탐 물어뜯기 + 통째로 삼키기 + 아이템 20 | 완료(아래 `28차-gluttony`) |
| 28-lust | local_d419e197-b590-4a13-9782-a3f0a3815ef6 | 색욕 매혹 반역 + 사랑의 행렬 + 아이템 20 | 완료(아래 `28차-lust`) |
| 28-pride | local_91f2655d-13c4-46ac-8252-a981f482ef24 | 교만 왕관 착용 + 대관식 + 아이템 20 | 완료(아래 `28차-pride`) |

- **12-01 재개 (새 조율 세션 local_0a9eb05a-bd68-480f-a3ab-111da253a51f "핸드오프 확인 및 작업 진행상황"):** 11-30 15:51 조율·죄종 세션 모두 5시간 사용 한도에 걸려 멈춤 — 죄종 5개는 파일을 거의 못 고침(`Sim/Sin/<죄종>.cs` 는 frame 이 만든 옛 효과 그대로). 사용자 지시로 **2~3개씩 묶어 차례로** 돌림: 1차 탐욕·분노·나태 → 2차 시기·식탐 → 3차 색욕·교만. Unity MCP 는 8080 서버가 떠 있고 TOD 인스턴스가 붙음(이 세션이 띄운 것이 아니라 세션이 끝나도 유지).
  - 조율이 넣은 공유 진입점(12-01, 28-sloth 요청): `SinSet.BindDiscount(c, e)`(결박 가닥 할인, 더해짐) + `Combat.BindNeed(r, target)` = Max(2, bind.strands − QuickBind − Σ할인), `Bound(r, n, target)`. Pull 결박 판정·DevBind 가 씀. 컴파일 통과.
  - 조율이 넣은 공유 필드(12-01, 28-pride 요청): `ArenaRenderer.prideCrown`(Sprite, 머리 위 왕관). 값은 28-pride 가 MCP 로 넣음.
  - **주의:** 다른 세션이 Unity 잠금을 잡고 있을 때 스크립트를 고치면 컴파일이 그 세션의 플레이·테스트와 겹침. 조율 세션도 공유 파일을 고칠 때는 잠금을 잡고 컴파일할 것.
- 죄종 세션은 자기 파일만 고침: `Assets/Scripts/Runtime/Sim/Sin/<죄종>.cs`, `View/Sin/<죄종>.cs`, `Tests/Sin<죄종>Tests.cs`(+ `CombatTests.SinEffectsApply` 의 자기 죄종 줄). 공유 파일·진입점이 모자라면 조율 세션에 알림. 진행은 각자 이 문서에 `28차-<죄종>` 절.
- 각 세션 지시(브리프) 공통 요지: 설계 문서의 그 죄종 표·8개 새 능력·아이템 20개를 그대로 구현 / 옛 효과 지우고 새 효과 / 세트가 안 켜져도 특성 조각만으로 동작하게(어떻게 할지 정해 HANDOFF 에) / 단계가 오를수록 타수·이펙트가 늘어 손맛(프레임 스톱·흔들림은 기존 값 참고, 과하지 않게) / 테스트 / 리플렉션으로 2·4·6·8단계 플레이 캡처 `Temp/Shots/<죄종>28_*.png` / 그림은 Codex·Blender 를 꼭 필요한 것만(7세션이 한도를 나눔).
- **28-lust 지시 (띄울 때 그대로):** 매혹 반역. 당기기로 맞힌 적이 확률로 매혹(시간 단계값) → 주인공을 안 치고 가까운 다른 적에게 달려가 공격(원래 공격의 일부, 단계 타수만큼 연속), 6개부터 풀릴 때 하트 4개가 터져 둘레 매혹, 끝나면 다시 적. 8개 '사랑의 행렬'(매혹된 적 3명 이상이면 하트 고리로 이어져 지나는 적 여러 번 맞음, 매혹된 적이 죽으면 하트 폭죽 5번). 적 AI 목표 바꾸기는 자기 `Update` 에서 매혹된 적 이동·공격을 대신 처리(공유 적 AI 를 고쳐야 하면 먼저 알림). 아이템 20개(사랑의 노예 = 처음 매혹한 정예가 라운드 끝까지 내 편). 그림: 머리 위 하트·분홍 윤곽, 분홍 휘두름, 하트 터짐·고리·폭죽, 붉은 실 반지 실. 테스트 `Tests/SinLustTests.cs`, 캡처 `lust28_*.png`(플레이 중만 매혹 확률 1).
- **28-pride 지시 (띄울 때 그대로):** 왕관 착용. `Update` + `c.RunState<T>()` 타이머로 간격마다 주인공이 왕관을 씀(간격·지속·피해 `PullScale`·이동 `MoveScale`·받는 피해 `TakenScale` 은 단계값), 쓴 동안 바늘이 맞힐 때마다 금빛 별(단계 타수)이 튀어 다른 적/같은 적을 침, 쓴 동안 처치하면 자만 +1(라운드 끝까지 모든 피해 +1%). 8개 '대관식'(쓰는 순간 둘레 금빛 충격파: 밀쳐내고 공용 `e.stunTime` 1초, 쓴 동안 처치마다 왕관 시간 +0.5초 최대 +4초). 아이템 20개(교만 '왕관 착용' 기준 목록). 그림: **주인공 머리 위 왕관 스프라이트**(`v.heroHead - (0, 높이 × v.heroSize)`, `Layer.Effects`, 자세를 따라감, 쓰는 순간 내려앉으며 번쩍, 쓴 동안 은은한 빛, 벗겨질 때 사라짐; 왕관 그림은 Codex 한 장 또는 기존 교만 아이콘·소품 돌려쓰기), 남은 시간 표시(머리 위 작은 원호 등), 금빛 별 투사체·반짝임, 충격파. 테스트 `Tests/SinPrideTests.cs`, 캡처 `pride28_*.png`(왕관 쓴 장면 꼭).

### 지금 상태 (커밋 전)
- **커밋된 것:** 27차까지 모두 `origin/main`(마지막 `9317914`).
- **작업 트리에 있는 것(커밋 안 함):** 28-frame·28-augment 의 코드·씬·테스트·도구(`tools/make_sin_items28.py`, `tools/data/sin_items28.json`), 설계 문서, 이 문서. 진행 중인 죄종 세션 변경.
- **커밋하지 않는 것(이전부터):** 플레이 모드가 바꾼 폰트 아틀라스 3개(`Assets/Fonts/Baked/Galmuri14-15px.asset`, `Jua/Jua_SDF.asset`, `Cinzel/Cinzel_SDF.asset`), `Assets/_Recovery/`, `art_src/portraits/baked_v26/`.
- **MCP 서버:** 조율 세션의 백그라운드 `uvx ... mcp-for-unity --transport http --http-url http://127.0.0.1:8080`(사용자 이름 `user`, 경로 `C:\Users\user\.local\bin\uvx.exe`). 조율 세션이 끝나면 꺼짐 → 다시 띄우고 사용자가 Window > MCP for Unity 에서 Connect.

### 2단계 조율 확인 (2026-12-01 14:11~, 조율 세션)
- 7죄종 세션 모두 완료, 각 `28차-<죄종>` 절 확인. 강제 새로고침 컴파일 오류 0, **EditMode 175/175 통과**.
- 섞은 세트 플레이(플레이 모드, `execute_code`): 새 등반 → 컨트롤러 `paused` → `GearStats` 에 7죄종 모두(탐욕 4·분노 2·교만 2·나머지 1단계, 죄종마다 특성 2개 = 14개), `devGod`, 금화 300 → `DevSpawn` 으로 1.5초마다 5마리 넣으며 `Combat.Update` 3000프레임(50초, 사격 계속·1초마다 당기기·대쉬). **예외 0**, 프레임당 시뮬 평균 .02ms·최대 .2ms, 이펙트 최대 55개. 단계를 바꿔(탐욕 1·분노·색욕·나태 3·나머지 2) 적 12마리로 260프레임 → 예외 0, 캡처 `Temp/Shots/coord28_mixed.png`(탐욕 동전·시기 독 겹·당기기 실이 함께 보임). 콘솔 오류 0. 프로필 `Temp/profile_backup_coord28.json` 에서 되돌리고 같음 확인. 잠금 풀어 둠.
- 본 것: 탐욕 4단계 + 금화가 쌓이면(300 → 50초 뒤 1700) 1층 적이 나오자마자 녹음 — 3단계 밸런스에서 탐욕 금화 비례 피해 먼저 볼 것. 분노 8개 폭발 겹침(분노 절 ①)도 같이.
- 각 죄종의 공통 남은 것: 소리(동전·독·왕관·하트 등, 소리표에 맞는 것이 없음), 밸런스(수치 모두 제안값), 사람 손맛 확인.

### 12-01 사용자 요청: 전투 화면 문구 두 개 뺌
- **우클릭 당기기 결과 띠** "실 명중 n회, 피해 전달 n체": `GameController` 이벤트 처리에서 `pull` 이벤트는 `ui.Banner` 를 안 부름. 문구(`messages.pullHits/pullTransfers`)는 그대로 만듦 — 분노 '울부짖는 재봉틀'이 문구 없는 pull 이벤트로 헛당기기를 알아내기 때문.
- **아래 조작 안내 줄** (WASD 이동 · 좌클릭 바늘 발사 · 우클릭 실 당기기 · Space 대쉬 · E 상호작용 · 1~5 포션 · Esc 일시 정지): `Main.uxml` `controls-hint` 와 `Main.uss` 규칙, `Talk.uss` 의 숨김 규칙, `GameUI.Settings` 의 키 글자 바꾸기 등록을 지움.
- 확인: 컴파일 오류 0, EditMode 175/175. 플레이에서 pull 이벤트 → 띠 글자 안 바뀜, 다른 띠(desire)는 뜸, `controls-hint` 없음. 프로필 `Temp/profile_backup_coord28b.json` 으로 되돌림.

### 남은 순서
1. ~~죄종 세션 7개~~ (12-01 완료)
2. ~~조율 확인~~ (12-01 위 절). 남은 것: 사용자가 원하면 커밋·푸시(28차 한 묶음 또는 죄종별). 폰트 아틀라스 3개·`Assets/_Recovery/`·`art_src/portraits/baked_v26/` 는 빼고.
3. 그다음(3단계): ~~아이템 아이콘 140개(Codex), 새 증강 아이콘~~(12-01 완료, 아래 `28차-icons`), 밸런스(수치는 모두 제안값).

## 29차 밸런스 (2026-12-02~) — 탐욕부터

- **측정 방법(화면 없는 시뮬, `execute_code` 한 번):** `new Combat(db)` → `CreateRun`(System.Random 7) → `GearStats` 에 그 죄종 N 단계만 → `devGod` → `BeginFloor` → 1/60초 `Update` 를 봇 입력으로(가장 가까운 적 겨눠 계속 쏨, 250 안이면 비스듬히 물러나고 아니면 옆으로 돎, 70 안이면 대쉬, 박힌 실 3개 또는 털실 0 이면 당김) → `Phase.Cleared` 면 `Ascend`. 증강은 안 고름(실 피해 14 그대로). 1~3층 약 1300초가 1~2초에 끝남. 씬·프로필 안 건드림.
- **결과(층 보스 처치 시간 / 그때 금화):**

| 세트 | 1층 보스 | 2층 | 3층 | 3층 끝 금화 |
|---|---|---|---|---|
| 없음 | 189초 | 205 | 166 | 2742 |
| 탐욕 2개 | **23** | **18** | **15** | 5119 |
| 탐욕 8개 | **13** | 11 | 11 | 7084 |
| 분노 2 / 8개 | 136 / 37 | 170 / 37 | 186 / 38 | |
| 시기 2 / 8개 | 143 / 83 | 125 / 88 | 164 / 88 | |
| 교만 2 / 8개 | 147 / 92 | 194 / 97 | 166 / 100 | |
| 나태·식탐·색욕 8개 | 119~159 | 151~220 | 143~190 | |

- **원인:** 금화는 상점(12~28)에만 쓰여 등반 내내 쌓임(세트 없이도 1층 끝 약 800, 3층 끝 2700, 탐욕이면 2배). 동전 수와 동전 하나 피해가 **둘 다 금화 비례 → 금화 제곱**으로 커지고, 동전 수 상한(8)은 금화 400 에서 이미 닿음. 1층 보스 때(금화 약 1000) 2개 단계만으로 던질 때마다 8 × 22 = 176 피해 (실 당기기 한 타 14). 적 체력은 층마다 +18% 뿐이라 금화 증가를 못 따라감.
- 덤으로 본 것: 나태·식탐·색욕은 8개여도 세트 없음과 비슷 — 봇이 근접(식탐 물기)·매혹을 잘 못 써서일 수 있음, 따로 볼 것.
- **[x] 탐욕 고침 (사용자 "A로 진행" = 실 피해 기준 + 금화는 상한 있는 보너스):**
  - 공식(`Sim/Sin/Greed.cs`): 동전 수 = 금화 `values[1]` 개마다 1개(소수 몫 확률), 상한 `values[4]`. 동전 하나 = `r.damage` × `values[2]` × (1 + 금화 보너스), 금화 보너스 = `values[7]` × 금화 / `values[3]`, `values[7]` 까지. values 순서: 0 금화 획득 · 1 동전 1개당 금화 · 2 실 피해 몫 · 3 보너스가 꽉 차는 금화 · 4 던질 때 상한 · 5·6 금화 비 · 7 금화 보너스 최대(1~3단계는 5·6 = 0).
  - 단계 값(MCP, 씬 저장, 옛 값 `Temp/greed29_set_backup.json`): 2개 [.10, 250, .25, 2000, 2, 0, 0, .5] · 4개 [.20, 200, .30, 2000, 3, 0, 0, .7] · 6개 [.35, 175, .30, 2000, 4, 0, 0, .9] · 8개 [.50, 150, .30, 2000, 5, 30, 12, 1.1]. 단계 문구·짧은 문구·세트 설명도 새 식으로.
  - 금화 비례로 끝없이 커지던 아이템 3개: 동전 꿰미 [100, .05, .5] "금화 100개마다 +5% (최대 +50%)" · 금박 결박 [100, 12] "금화 100개마다 동전 1개 (최대 12개)" · 끝없는 금고 [3, 1, 2] "던질 때 동전 상한 +3, 금화 보너스 상한 ×2, 관통 +1"(옛 '상한 없음 + 200개마다 +1' 은 금화 비례라 바꿈).
  - 결과(시드 7·11, 층 보스 초): 2개 99~183 · 4개 72~112 · 6개 55~79 · 8개 38~55. 다른 세트(2개 136~194, 8개 37~100) 사이. 금화 획득 +10~50% 는 그대로(덤).
  - 테스트: `SinGreedTests` 를 새 식으로(`r.damage` 20 고정, 기대값은 씬 단계 값에서 읽음, 보너스 상한·실 피해 따라감·꿰미 상한·금고 ×2 추가), `CombatTests.SinEffectsApply` 탐욕 줄 금화 500. **EditMode 175/175 통과.**
  - 남은 것: 사람 손맛(동전이 2~5개로 줄어 화면이 덜 화려해짐 — 단계별 동전 크기·반짝임은 그대로), 설계 문서 표 갱신함.
- **[x] 분노 고침 (사용자 "1~5 모두 진행"):**
  - 코드(`Sim/Sin/Wrath.cs`): ① 불기둥이 둘레 화상 적을 터뜨릴 때 `Explode(…, single: true)` = 한 번만. ② 한 적은 같은 순간(`Moment` .075초, `WrathRun.clock` = 분노 Update dt 합) 맞은 폭발 중 가장 큰 것 하나만 — `WrathMark.hitAt/hitTaken`, 더 큰 폭발이 뒤에 오면 그 차이만 더함. 이펙트는 그대로 다 나옴. ③ 연속 폭발 k 번째 배율 `Falloff` = 1 · values[10] · values[11](값이 없으면 1).
  - 데이터(MCP, 씬 저장, 옛 값 `Temp/wrath29_set_backup.json`): 네 단계 values 를 12칸으로 늘려 [10] .6 · [11] .4, 8개 [7] 불기둥 겹 5 → 4(1~3단계 [7]~[9] 는 0). 4·6·8개 단계 문구에 "두 번째 60%, 세 번째 40%", 8개 능력 문구 4겹·"한 번씩".
  - 결과(시드 7·11): 2개 70~118초 · 6개 49~86(평균 69) · 8개 39~62(평균 51), 불기둥 5~10번/등반. 뭉친 12마리 불기둥: 폭발 36 → 14번, 동시 이펙트 37 → 15개, 적마다 평균 2570 → 410.
  - 테스트: `SinWrathTests` 연속 폭발 피해(줄어드는 배율) · 불기둥 겹 조건을 데이터에서 읽음 · 둘레 적은 한 번만 · 새 `OverlappingBurstsHitOnce`. **EditMode 176/176 통과.**
  - 남은 것: 사람 손맛(뒤 폭발이 약해져 '쾅쾅쾅' 느낌이 줄었는지 — 그림 크기는 그대로 번째마다 커짐), 불기둥은 바늘 4개를 모아 당겨야 나오는지 실제 플레이에서.
- **[x] 색욕·나태 고침 (사용자 "둘 다 진행"), 식탐은 그대로:**
  - 지표: 보스는 매혹이 안 되고(색욕) 잠도 30% 만이라(나태) 보스 시간만으론 못 봄 → 생존 라운드 처치 수(1~2층, 시드 7)도 같이. 기준 8개: 없음 508 · 교만 607 · 분노 709 · 시기 874.
  - 색욕(`Sim/Sin/Lust.cs` `StrikeDamage`): 매혹된 적 한 타 = **실 피해 × values[5]**(예전 그 적 공격 × .5). 하트 폭죽도 같은 식. values 를 6칸으로(1~3단계 [3]·[4] = 0, 고리·폭죽은 `c.Power` 로만 읽음), [5] = .7/.8/.9/1.1. 단계 문구에 "(한 타 = 실 피해의 {5%})". 결과: 8개 생존 처치 585 → 674(교만~분노 사이), 보스 177초 그대로(보스 매혹 안 됨, 설계). 2·4개는 527/457 로 세트 없음 근처 — 매혹 확률 20~25% 가 병목.
  - 나태(데이터만): [0] 1초마다 · [1] 최대 = 2개 .15/.6 → .4/1.5 · 4개 .2/1 → .55/2.5 · 6개 .25/1.5 → .75/3.5 · 8개 .3/2 → 1.0/5. 결과 보스: 2개 150 · 4개 141 · 6개 104 · 8개 91초(예전 8개 116~135).
  - 옛 값 `Temp/lust29_set_backup.json`, `Temp/sloth29_set_backup.json`. 테스트: `SinLustTests`(한 타 = r.damage × values[5]) · `SinSlothTests`(묵힘 속도·최대를 씬 값에서 읽음). **EditMode 176/176 통과.**
  - 남은 것: ~~색욕이 보스전에서 할 일이 거의 없음~~ → 아래 '색욕 보스 매혹'. 색욕 2·4개 약함. 나태 최대 +500% 는 한 바늘을 5초 묵혀야 — 사람 손맛.
- **[x] 색욕 보스 매혹 (사용자가 고름: 판정 '하트 겹이 차면 확정', 효과 '넋 놓음 + 받는 피해 증가', 이펙트 '큰 하트 왕관 + 화면 분홍 테두리'):**
  - 판정(`Sim/Sin/Lust.cs` `BossHeart`, `OnPullHit` 에서 보스·`brain` 이면 여기로): 당기기마다 보스에 하트 겹 +1(결박 당기기 +2). values[6] 겹이 차면 **반드시** 넋 놓음, 겹 0 으로. 넋 놓은 동안 · 2페이즈 전환(`Shielded`) 중엔 안 쌓임. 세트가 켜졌을 때만(특성 조각만으론 안 됨). 보통 매혹(`Charmed`·고리·행렬)에는 안 들어감.
  - 효과: 공용 상태 **`Enemy.dazeTime / dazeTaken`**(새, `RunState.cs`) — `Combat.Daze(r, e, time, taken)`(`CombatBoss.cs`): 하던 패턴 · 그 보스 예고를 거두고(뛰어오르던 중이면 착지 자리로) `UpdateEnemy` 가 잠·기절처럼 멈춤, 받는 피해 = 당기기 `taken` · `DamageEnemy` 둘 다 `+ dazeTaken`. 2페이즈 전환이 시작되면 지움. 시간 values[7] + 향수 단추. 하트 핀은 넋 놓은 보스에게도.
  - 수치(4칸 더해 9칸): [6] 겹 6/5/5/4 · [7] 2.5/3/3.5/4초 · [8] 받는 피해 +40/60/80/120%. 단계 문구 끝에 ". 보스는 당기기마다 하트 겹(결박 2), {6}겹이면 {7}초 넋 놓음: 멈추고 받는 피해 +{8%}", 세트 설명에 한 줄. 씬 저장.
  - 시뮬(1~2층 보스, 봇이 매혹된 적은 안 쏨 — 전에는 주인공 곁에 따라오는 매혹된 적을 쏘고 있었음): 세트 없음 197~221초. 처음 제안 값(8/7/6/5겹 · +25~50%)은 2개 178 · 4개 166 · 6개 155 · 8개 153초로 거의 안 바뀜 → 올림. 지금 값(시드 9~11): **2개 182 · 4개 148 · 6개 137 · 8개 137초**(8개 105~175 흩어짐). 넋 놓는 시간 = 보스전의 약 30~40%, 등반당 넋 놓음 15~25번. 다른 8개(탐욕 38~55 · 분노 51 · 나태·식탐 91)보다 여전히 느림 — 색욕 피해는 매혹된 졸개에서 나와 보스 하나엔 약함(설계상 군중 세트). 더 올리려면 [8] 을 키우거나 넋 놓은 동안 매혹된 적이 보스로 몰려가게 하는 방법(새 규칙이라 사용자 결정).
  - 그림(`View/Sin/Lust.cs`): 겹이 쌓이는 동안 머리 위 하트 칸(찬 칸 분홍, 빈 칸 연분홍 테 + 와인 속 — 색욕 층 안개 위에서도 보이게, 방금 찬 칸 톡 튐, 한 겹 남으면 칸 줄이 두근), 넋 놓는 순간 `bossCharm`(큰 하트 번쩍 + 고리 두 겹 + 하트 가루 26), 넋 놓은 동안 분홍 윤곽 + 발밑 빛 + 머리 위 크게 뛰는 하트 왕관(둘레를 도는 작은 하트 다섯, 앞뒤 깊이) + 금색 남은 시간 고리. **화면 분홍 테두리 = PostFX** `_TOD_Love`(`Shaders/PostFX.shader`, 비네트 위 네 가장자리에서 안쪽 .17 까지 옅어지는 분홍 .34, `GameController.ApplyPostFx` 가 `Combat.LustBossGlow(r)` × 숨쉬기로 넣음, 들어올 때·풀릴 때 .3초 부드럽게). 처음엔 Overlay 사각형 띠로 그렸다가 계단이 지고 너무 진해서 셰이더로 옮김.
  - 테스트(`SinLustTests`): `BossHeartsDazeBoss`(단계마다 겹 수 · 시간 · 받는 피해 데이터, 덜 차면 그대로, 넋 놓은 동안 안 쌓임), `DazedBossStopsAndTakesMore`(예고 거둠 · 멈춤 · 같은 당기기 피해 1 + values[8] 배 · 풀리면 원래대로), `ShieldedBossGetsNoHearts`. **EditMode 179/179 통과**, 콘솔 오류 0.
  - 플레이 캡처(`Temp/Shots/`): `lust29_boss_pips.png`(교만 층 보스, 4칸 중 3칸) · `lust29_boss_charm.png`(넋 놓는 순간) · `lust29_boss_crown.png`(왕관 + 분홍 테두리) · `lust29_boss_crown2.png`(색욕 층 안개 위) · `lust29_boss_pips3_zoom.png`(분노 층, 빈 칸 테). 방법: 플레이 → `StartRun` → `paused` = true → 색욕 4단계 `GearStats` → 리플렉션 `SpawnEnemy("boss", 주인공 + (330, 60))` → `LustFoe.hearts` 직접 → 박힌 실 + `Update(pull)` → `Shader.SetGlobalFloat("_TOD_Love", …)` + `arena.Render` → world camera 를 RenderTexture 로. 프로필 `Temp/profile_backup_lust29.json` 으로 되돌리고 같음 확인.
  - 남은 것: 사람 손맛(왕관 크기 · 테두리 세기, 큰 보스는 왕관이 화면 위에 닿을 수 있음), 색욕 8개 보스 시간(137초)이 다른 세트보다 느린 것은 **사용자가 받아들임(12-02, "그대로 수용")** — 색욕은 군중 세트, 더 올리지 않음.
- **[x] 세트 해금 알림 종이 죄종 무늬 (12-02, 사용자 "흰색 도형 제거하고 각 7죄종 특성에 맞게 종이 디자인 변경, 색욕은 하트"):**
  - 흰 빛줄기(`unlock-shine`, 띠 위를 지나가던 흰 평행사변형) 뺌 — `Main.uxml` 은 그 자리에 `unlock-deco` 판, `Outgame.uss` 의 `.unlock-shine*` 규칙 지움.
  - 무늬 = `UI/GameUI.UnlockPaper.cs`(새, `unlock-deco` 의 `generateVisualContent` Painter2D, 새 그림 파일 없음, 알림이 떠 있는 동안 33ms 마다 다시 그려 움직임). 분노 = 양옆 큰 불꽃 + 아래 가장자리 불꽃 줄(양옆일수록 높음) + 그을린 모서리 + 불티 · 나태 = 왼쪽 위 거미줄 + 초승달 · 잔별 + 오른쪽 떠오르는 Z · 교만 = 종이 위로 솟은 보석 왕관 + 양옆 월계수 + 금빛 두 줄 안쪽 테 · 탐욕 = 양옆 금화 더미 + 도는 금화 + 아래 흩어진 금화 + 반짝임 · 식탐 = 위 가장자리 소스 띠와 흘러내리는 방울 + 포크 · 숟가락 + 부스러기 · 색욕 = 양옆 뛰는 큰 하트 + 떠오르는 하트 + 아래 하트 줄 · 시기 = 두리번거리며 가끔 깜빡이는 눈 넷 + 위아래 가시 덩굴. 세트 색은 그대로 종이 색(`set.color` 를 흰색 쪽으로 .35).
  - 무늬 자리: 띠 양옆 padding 90 → **124px**, 효과 문구 `max-width: 1180px` + 줄바꿈 — 색욕 1단계 문구가 보스 문구까지 붙어 화면 밖으로 나가던 것을 두 줄로(다른 6개는 한 줄).
  - Painter2D 주의: 곡선(`QuadraticCurveTo`/`BezierCurveTo`)·아주 작은 원·닫는 점이 첫 점과 겹치는 길을 그대로 넘기면 판 왼쪽 위 (0,0) 에서 뻗는 조각 삼각형이 생겼음 → 곡선은 직접 점으로 나누고, 붙은 같은 점 · 닫는 점 · 넓이 ~0 인 모양은 빼고 `MoveTo/LineTo` 로만 넘김(`Begin/To/Quad/Cubic/Close/FillP/StrokeP`).
  - 확인: 플레이 → 리플렉션 `ui.ShowUnlockNotice` + `NextUnlock` 으로 7세트를 차례로 띄우고 1.15초에 `ScreenCapture`. `Temp/Shots/unlock29_<세트id>.png` 7장, 모음 `unlock29_sheet.png`. 콘솔 오류 0. 프로필 `Temp/profile_backup_unlock29.json` 과 같음.
  - 남은 것: 사람 눈으로 움직임 손맛(불꽃 · Z · 눈 깜빡임 속도).
- **[x] 탑 NPC 알림 위치 · 크기 (12-02, 사용자 "보스 체력바가 있는 가운데 상단쪽으로, 조금 더 키워서", "npc 탑에서 만나서 상호작용 했을 때"):**
  - `ui.Say(message, top)` 에 `top` 추가 → `.notice.top`(`Main.uss`): **화면 위 가운데 top 72px**(보스 체력바 줄 높이, 위 층·라운드 꼬리표 아래), 글자 24 → 28px, 여백 16/62, 종이 slice .6. 고정 자리(다른 HUD 를 피해 움직이지 않음).
  - `top` 을 쓰는 곳은 탑(쉬어가기)에서 NPC 와 상호작용했을 때뿐: `TalkNpcRun` 의 `NpcNotice(result, true)` 와 처음 만남 알림(`metNotice`). 재봉실 NPC · 상점 · 재봉 상자 등 다른 알림은 원래대로 화면 아래.
  - (처음엔 모든 알림을 위로 옮기고 보스 체력바 · 시간 · 층 이름 띠를 피해 내려가게 했다가 사용자 말을 다시 듣고 되돌림.)
  - 확인(플레이): 쉬어가기로 바꾸고 `PlaceNpc` → 처음 만난 것으로 `npcMet` 에서 빼고 `TalkNpcRun` → `Temp/Shots/notice29_npc.png`(위 '1층 쉬어가기' 꼬리표 아래). 프로필 `Temp/profile_backup_notice29b.json` 과 같음.
- **[x] 띠 종이 4종 나눔 (12-02, 사용자 "종이 이미지 디자인 좀 바꿔봐, 다 저걸로 퉁치니까 구분이 안 감" → 범위 '화면 위 띠·알림', 그림 'Codex 로 새 그림'):**
  - 전에는 16곳이 같은 노란 종이 `button.png` 를 씀. 이번엔 띠 · 알림 4곳만 나눔(세트 해금 띠 · 버튼 · 꼬리표 등은 그대로).
  - 그림: Codex 한 장(`tools/codex_prompts/paper29_strips.txt`, 참고 `art_src/raw/paper29_ref.png` = button + talk_tag, 원본 `art_src/raw/paper29_strips.png`, 1536×1024 에 띠 4줄, 초록 키) → `python tools/bake_paper29.py` → `Assets/UI/Paper/strip_{place,scroll,note,tape}.png`(약 1350×155~194, Sprite · 밉맵 없음, 확인 그림 `Temp/Shots/paper29_strips.png`). 첫 시도에 받음.
  - 쓰임(`Main.uss`, 9-slice 값은 원본 px): 층 이름 띠 `.banner > Label` = **바느질 땀 리본**(끝 제비꼬리, slice 80/45, scale .36) · 탑 NPC 알림 `.notice.top > Label` = **양 끝 말린 두루마리**(90/50, .38) · 아래 알림 `.notice > Label` = **시침핀 꽂힌 찢긴 쪽지**(왼 72 · 오른 80 / 45, .32, 글자 #2a2a36) · 힌트 줄 `.hint-bar > Label` = **줄자 천**(놋쇠 캡, 60/38, .37, 조금 바래게 틴트 #e6dccb). 앞 셋은 틴트 없음.
  - 확인(플레이): `Temp/Shots/paper29_banner.png` · `paper29_npc.png` · `paper29_npc_flow.png`(실제 `TalkNpcRun` 흐름, 대화창과 함께) · `paper29_bottom.png` · `paper29_hint.png`(증강 대기 1), 모음 `paper29_final.png`. 콘솔 오류 0. 프로필 `Temp/profile_backup_paper29.json` 으로 되돌림(처음 만남 저장이 바꿔 놓았음).
  - 아래 알림(bottom 58)이 매듭 줄 '매듭까지 5발 · 매듭 0'(bottom 50)과 겹쳐 쪽지 찢긴 끝 사이로 글씨가 비침(사용자 "뒤에 글씨 제거") → 아래 알림이 떠 있는 동안 `.knot-line.under-notice`(불투명 0, 숨길 땐 바로 · 돌아올 땐 .15초), `GameUI.Say`/`Tick`. 위 두루마리 알림 땐 안 숨김. 확인 `Temp/Shots/knot29_sheet.png`(뜬 동안 0 → 3.2초 뒤 1).
  - 남은 것: 줄자는 노랑이 눈에 띄는 편 — 더 바래게 할지 사람 눈으로.
- **[x] 욕망 50%·80% 위험 신호 (12-02, 추천 목록에서 사용자가 고름: "심장소리 + 화면 가장자리에 욕망 50% 기준 10% 씩 커질 때마다 실이 추가로 생기고 80% 에 갑자기 확 많아지게", "80% 에서 심장박동 소리 배로 빠르게"):**
  - 심장 소리(`Game/GameController.DesireSignal.cs`): 전투 중 욕망 `heartFrom` .5 부터 '쿵(heartLub)-쿵(heartDub, .17초 뒤)' 1초마다, `heartFastFrom` .8 부터 간격 × `heartFastScale` .5(두 배). 80% 를 넘는 순간 다음 박이 바로 당겨짐. 소리는 합성음 둘을 `db.sounds` 에 추가(heartLub 삼각파 95→46Hz .15초 볼륨 .11, heartDub 80→40Hz .13초 .075). 기존 속삭임(50%)은 그대로.
  - 가장자리 실(`UI/GameUI.DesireThreads.cs`, `Main.uxml` `desire-threads` 판 = HUD 뒤 전체 화면, Painter2D 선 긋기만): 개수 = 50% 부터 10% 마다 `threadPerStep` 4개(50 → 4, 60 → 8, 70 → 12), 80% 에서 `threadBurst` 20개가 한꺼번에(→ 36, 90% 40, 최대 `threadMax` 44). 새 실은 가장자리에서 자라 들어옴(`threadGrowTime` .55초, 80% 한꺼번에는 두 배 빠르게 · 하나씩 .035초 늦게), 욕망이 내려가면 거둬짐. 모양: 가장자리 두 점 사이 늘어진 고리 · 안쪽으로 늘어진 가닥(끝이 흔들림) · 80% 부터 4개 중 1개는 모서리를 건너는 실. 처음 실은 왼 · 오른 · 아래 · 위 차례. 박동마다 가장자리 쪽으로 움찔 당겨짐, 들어온 자리에 바늘땀 ×. 색 `threadColor`(.78, .09, .17, .92) + 그늘 테 `threadShade` + 옅은 하이라이트, 굵기 4px, 깊이 `threadReach` 230px. 멈춤 메뉴에서는 늘거나 줄지 않음.
  - 데이터(`DesireConfig` 29차 칸, MCP 로 넣고 씬 저장): 처음 굵기 3 · 단계마다 3개로 캡처했더니 50~70% 실이 잘 안 보여 4px · 4개로 올림.
  - 확인(플레이, `devGod/devFreeze`, 욕망을 매 프레임 고정): 실 수 55% 4 · 65% 8 · 75% 12 · 85% 36 · 97% 40, 박동 간격 50~79% 1.00초 → 80% 이상 .50초. `Temp/Shots/desire29_{55,65,75,85b,97}.png`, 모음 `desire29_sheet.png`. 콘솔 오류 0. 프로필 `Temp/profile_backup_desire29.json` 과 같음.
  - 남은 것: 소리 크기 · 낮은 소리가 작은 스피커에서 들리는지, 실이 HUD(위 시간 · 오른쪽 기록) 뒤로 많이 가려지는지 사람 눈으로.
  - (커밋 4e61f42 뒤) **[x] 실 다시 짬 (12-02, 사용자 "실이 다 따로 놀고 끊겨 있는 것도 있는데 좀 더 연결되고 꼬여져서 자연스럽게, 실 양 전체적으로 더"):** 위 '모양' 줄은 옛것.
    - 이어진 그물: 화면 둘레(5px 안쪽)에 매듭 자리를 약 140px 마다 조금씩 흐트러뜨려 돌려 둠(1920×1080 에서 43개). 실은 모두 매듭과 매듭 사이 늘어진 2차 곡선 → 끊긴 가닥 없음. 1단 = 이웃 매듭 사이(늘어짐 16~40px, 사슬), 2단 = 매듭 셋 건너기(48~94px, 1단과 엇갈림), 3단(80% 한꺼번에 몫) = 모서리 크게 건너기 · 매듭 다섯 건너 길게 · 매듭 둘 사이 깊은 V(`threadReach` × .5~1). 모서리를 낀 실은 두 매듭 안쪽 방향의 합으로 대각선 안쪽에 늘어짐.
    - 켜지는 차례: 왼쪽 가운데 · 오른쪽 가운데 · 아래 가운데 씨앗에서 둘레를 따라 번짐(위 두 모서리는 3칸쯤 늦게). 앞 (80% 단계까지 = `ThreadCount(80%) - threadBurst`)개는 그 차례, 뒤는 3단 1 : 남은 것 2 로 섞음. 이미 실이 닿은 매듭 쪽에서 자라 나오게 방향을 뒤집음. 판 크기 · 실 수가 바뀔 때만 다시 짬(`BuildCords`).
    - 꼰 끈: 실 하나 = 두 가닥(굵기 w×.62, 꼬임 반지름 w×.55, 한 바퀴 w×7 px)이 번갈아 앞뒤로 넘어감(뒤 토막 어둡게 → 앞 토막 → 윤기), 아래 그림자 한 줄. 꼬임이 천천히 돌고 늘어짐이 살짝 흔들림, 박동 때 늘어짐 × (1 − .18). 매듭 자리에 작은 실뭉치(그늘 · 몸 · 윤기 세 겹 원, 7/8 바퀴 선).
    - 무게: 처음 그대로(둥근 이음 · 점 촘촘 · 매 프레임)는 85% 이상에서 Painter2D 작업이 다시 그릴 때 18~27ms. 이음을 각지게(miterLimit 2), 점 간격을 한 바퀴/5, 뒤 가닥은 뒤 토막만, 다시 그리기 초당 30번 → 프레임 평균 GenerateVisualContent .4~.7ms · Painter2D 작업 4~7ms(작업 스레드), 에디터 프레임 4ms. 더 줄여야 하면 3단 실 점 수부터.
    - 데이터(MCP, 씬 저장): `threadPerStep` 4 → 7, `threadBurst` 20 → 32, `threadMax` 44 → 74. 실 수 55% 7 · 65% 14 · 75% 21 · 85% 60 · 97% 67 (확인).
    - 확인: `Temp/Shots/threads3_{55,65,75,85,97}.png`(+ `_half` · `threads3_97_zoom.png`), 콘솔 오류 0, 프로필 `Temp/Shots/profile_backup_threads2.txt` 로 되돌림. 커밋 안 함.
  - **[x] 뾰족하게 · 가늘게 · 엉키게 (12-02, 사용자 "너무 둥글둥글 → 좀 뾰족하게도", 이어서 "핀 디자인은 ㄱㅊ, 실을 더 얇고 가늘게, 엉킨 느낌 더"):** 위 '꼰 끈' 줄은 옛것.
    - 모양(`Cord.shape`): 꺾이는 점(두 매듭 사이 .5 + shift)까지 둥근 = 1 − (1−x)², V = x(팽팽한 두 직선), 가시 = x^2.2(옆면 오목). 1단 둥근 30% · V 45% · 가시 25%, 2단 20/45/35%, 3단 모서리 건너기 둥근·V 반반 · 긴 실 V · 깊은 실 가시. 가시는 늘어짐 ×1.5, V ×1.1. 꺾인 점엔 반드시 점 하나, miterLimit 6. 뾰족한 실은 끝이 옆으로 까딱임.
    - 시침핀: 꺾인 끝마다, 끝에서 안쪽으로 꽂힘(몸 `threadPinColor` (.80, .78, .84, .95) 새 칸 · MCP, 머리 = 실 색 작은 원). 크기는 실 굵기와 따로(w × 2.3 기준).
    - 가는 세 가닥: `threadWidth` 4 → 1.7(MCP). 실 하나 = 세 가닥이 가운데 선 둘레를 120° 씩 어긋나 감김(반지름 w×1.4 × 가닥마다 1/.75/1.3, 한 바퀴 w×22). 감기는 빠르기가 sin 으로 들쭉날쭉 → 촘촘히 뭉친 곳 · 느슨히 벌어진 곳(반지름 최대 ×2.9). 가닥마다 따로 출렁임. 10 개 중 4 개쯤은 첫 가닥이 작은 고리로 한 바퀴 감김(꺾인 끝은 피함, 고리 구간은 6 등분). 그림자 + 몸 두 번 긋기(윤기 줄은 뺌). 매듭 크기 w × 1.8 기준.
    - 무게: 점 간격 최소 6px, 다시 그리기 초당 24번. 85~97% 프레임 평균 GenerateVisualContent .6~.7ms · Painter2D 작업 5.7ms(작업 스레드; 꼰 끈 때와 비슷).
    - 확인: `Temp/Shots/threads4_*`(뾰족 + 핀, 굵은 끈), `threads6_{55,65,75,85,97}.png`(+ `threads6_97_zoom.png`, 지금 모습). 콘솔 오류 0. 프로필 `Temp/Shots/profile_backup_threads4.txt` 로 되돌림. 커밋 안 함.
    - 주의: 컴파일이 끝나기 전에 플레이에 들어가면 UI 전체가 null 오류(DevTools · GameUI · DiaryBoard) — 멈추고 다시 들어가면 정상.
- **[x] 12-02 묶음 수정 6가지 (사용자 그림 5장과 함께):**
  - **탑 NPC 대화 중 초록 주인공 → 대화 끝나고 레벨업:** NPC 보상 경험치로 대화 중 레벨업하면 `player.levelUp`(초록 물듦)이 켜지는데 창이 떠 있어 시간이 멈춰 초록으로 굳었음. `GameController` 이벤트 처리에서 `Opened != ""` 동안의 `levelup` 은 `heldLevelUps` 로 붙잡고 `levelUp = 0`(소리도 안 냄), 창이 닫혀 `IsCombat` 이 되면 `levelUp = levelUpTime` + 레벨업 소리. 확인: 대화+`DevLevelUp` → 대화 중 levelUp 0 · 초록 없음(`Temp/Shots/fx1202_talk_lv_c.png`), 닫은 뒤 1.6 부터 연출(`fx1202_npc_after_c.png`).
  - **세트 효과 문구 개조식:** 7죄종 `SetDef.description`(두 줄 "· …"), `powerText`, `tiers[i].text` 를 MCP 로 바꿈(값 틀 {0}·{0%}·{h} 그대로, brief 는 그대로). 단계마다 되풀이되던 상수(체력 30% 아래 ×1.5, 연속 두 번째 60% · 세 번째 40%, 자만 '라운드 끝까지 모든 피해' 등)는 뺌. 예 분노 8: "화상 5/초 · 폭발 ×2 · 반경 130 · 3연속 · 화상 전염". 옛 문구 = `Temp/Shots/set_texts.txt`.
  - **불기둥 끝 화산 폭발:** `Sim/Sin/Wrath.cs` 불기둥 마지막 타 뒤 `erupt` 이펙트(.95초) + 흔들림 shakeMax×.8 · 섬광 flashMax×.5 + hit 소리. 피해는 그대로. 그림 `View/Sin/Wrath.cs Erupt`: 바닥 갈라짐 → 섬광 → 부채꼴 불줄기 13개 · 결박 분노 화염 시트 · 충격파 두 겹 · 옅은 연기 · 용암 덩이. 캡처 `fx1202b_{a..f}.png`, 모음 `fx1202b_sheet.png`.
  - **레이저 같은 실 → 우클릭 돌아올 때와 같은 실:** 세트가 켜진 박힌 · 나는 실은 Blender 리본 + 덮개(`DrawSetStrand`)였음 → 데이터 `bind.setRibbonWidth` 14 → 0(MCP)으로 끔 → 돌아올 때와 같은 `DrawStrand`(빛 · 색 · 심 세 겹, 분노는 가시). 위 '실에 붙는 이펙트는 실을 완전히 덮게' 규칙은 박힌 실에는 더 안 씀(결박 당기기 리본은 그대로). 되돌리려면 14.
  - **욕망 삼킴 문구:** 주인공 둘레 동그란 이펙트(`AddPlayerFx(FxSprite.Boss, db.fx.absorb)`) 뺌. 문구 `desire.swallowLine` "달다. 그래서 더 무섭다." → "삼켰다. 이제 멈출 수 없다."(MCP). 모양(`Main.uss .desire-echo.swallow`): 그을린 검붉은 종이 panel_dark, 붉게 빛나는 글씨(#ff3a46, 44px, 외곽선 + 붉은 그림자), 붉은 실, 큰 핏자국, 종이 아래로 피가 흘러내림(새 `desire-echo-drip` blood_4, 높이를 코드가 늘림). 쓰는 동안 종이가 떨리고 핏자국 뒤 더 세게(`GameUI.DesireEcho.cs`). 거절 문구는 그대로. 캡처 `fx1202_echo_b_c.png`.
  - **시기 8개 '질투의 폭발' 그림:** 바닥 채운 원 + 퍼지는 고리가 적 공격 예고와 똑같았음 → `View/Sin/Envy.cs blast`: 원 · 고리 없이 사방으로 찢고 나오는 가시(타마다 엇갈림) + 첫 타에 번뜩 떴다 감기는 질투의 눈(세로 동공) + 검푸른 독 연기 + 바닥에 흩뿌린 독 얼룩 + 독 방울.
  - 확인: 콘솔 오류 0, EditMode 179/179. 프로필 `Temp/Shots/profile_backup_fx1202.txt` 로 되돌림. 박힌 실 모습은 그리는 길(`DrawSetStrand` → null → `DrawStrand`)로만 확인, 플레이 캡처 없음. 커밋 안 함.
- **[x] 시기 색 회색 (12-02, 사용자 "envy 이펙트 색깔 바꾸자 좀 회색 느낌으로"):**
  - `View/Sin/Envy.cs`: 박혀 있던 초록 상수(Venom · Pale · Deep · Bile · Rim) → 그리기마다 `Load` 가 데이터 `visual.tones` Envy 에서 채움(Venom = color, Pale = core, Deep · Rim = glow 를 어둡게, Bile = color ↔ core).
  - 데이터(MCP, 씬 저장): Envy 톤 color (.70,.71,.73) · glow (.42,.43,.46) · core (.93,.93,.95), 결박 모습(BindLook Envy) color · glow · core · titleFill · titleGlow 잿빛.
  - 그림: `Assets/Art/VFX/16/bind_envy_burst(_glow).png` · `proc_envy(_glow).png` 채도 뺌(파이썬, 원본은 git). 라틴 글자 `Assets/sprites/latin/envy/*` 는 `tools/bake_latin_glyphs.py` envy 사다리 잿빛 + 새 인자 `python tools/bake_latin_glyphs.py d envy`(그 죄종만, 흰 판·후광 그대로)로 다시 구움. 피해 숫자 `damage_font_envy.png` 는 `tools/bake_element_fonts.py` envy 잿빛 + `python tools/bake_element_fonts.py envy`(자르는 JSON 같음, meta 그대로).
  - 남은 초록: 적 · 보스 · 층 쪽 시기 그림(`boss_envy_*`, `mob_envy_*`, `decor_envy_*`, 층 색)은 그대로 둠(주인공 이펙트만 요청).
- **GIF 녹화 방법 (12-02, 사용자 "GIF로 7개 다 이펙트", "보스버전도 7가지, 특수공격 위주"):** 플레이 중 `EditorApplication.update` 콜백(프레임당 한 번) + `Time.captureDeltaTime = 1/32` + 2프레임마다 `ScreenCapture` → 16fps. 세트는 `gearStats.sets` 에 8개 4단계 강제, AutoPilot `pullAtStrands` 5. 보스판은 `DevSpawn(r, "boss")` 하나, 보스 체력 75% 아래면 채움, 소환된 졸개는 바로 죽임, AutoPilot `orbitRadius · dashDistance` 0(주인공 가운데 서 있게, 끝나고 170 · 70 되돌림). GIF = scratchpad `make_gifs.py` / `make_boss_gifs.py`(가운데 잘라 540~560 폭, 128색) → `Temp/Shots/gif/sin_*.gif` · `boss_*.gif`(각 10~12MB). 녹화 중 콘솔에 'Invalid worldAABB' 몇 줄(녹화 강제 조작 탓으로 보임, 확인 안 함). 프로필 `Temp/Shots/profile_backup_boss.txt` 로 되돌림.
- **[x] 라운드 입장 층 이름 띠 2초 뒤 사라짐 (12-02, 사용자 "시간 아래 라운드도 입장하면 잠깐 띄웠다가 2초 뒤에 자연스럽게 없애"):**
  - `ui.Banner` 띠(시간 아래 "1층 젖은 다락" 등): 나타날 때 .25초 살짝 내려오며 나타남(`.banner.enter`), 끝나기 `GameUI.BannerFade`(.5초) 전부터 위로 옅어짐(`.banner.fade`). 라운드 입장(`round` 이벤트)은 2초 보인 뒤 .5초 동안 사라짐(전에는 1.7초 뒤 툭 꺼짐). 다른 띠(욕망 3.2초 · 그 밖 1.7초)도 끝에 같은 옅어짐.
  - 확인(플레이, 띠가 뜬 때부터): .15초 · 1초 불투명 1, 2.2초 .36, 2.35초 .03, 2.7초 숨김. `Temp/Shots/banner29_0~4.png`, 모음 `banner29_sheet.png`. 콘솔 오류 0.
- **나태·식탐·색욕 측정 (12-02, 고치기 전, 8개 단계):** 봇 셋 — kite(지금 봇) · patient(바늘 5개에 당김) · close(가장 가까운 적과 70~140 거리 유지). 무적 대신 체력 1e6 으로 받은 피해도 셈(1~2층, 시드 7).

| 봇 · 세트 | 보스 평균 | 받은 피해/분 | 회복/분 |
|---|---|---|---|
| kite 없음 | 173초 | 175 | 80 |
| kite 나태 | 116 | 138 | 95 |
| kite 색욕 | 169 | 145 | 115 |
| kite 시기 / 교만 | 86 / 75 | 75 / 86 | |
| close 없음 | 165 | 207 | 66 |
| close 식탐 | **91** | 144 | **146** |
| close 색욕 | 161 | 204 | 33 |

  - 식탐 = 봇 탓: 붙어 싸우면 시기·교만 급이고 흡혈이 받은 피해를 다 메움(kite 로는 물기 거리 150 에 거의 안 들어 171초). 근접 빌드 설계 그대로.
  - 나태 = 조금 약함: 세트 없음보다 33% 빠르고 받은 피해 −21%, 시기·교만(75~86초)보다는 느림. patient 봇도 83초 vs 없음 109초(.76).
  - 색욕 = 진짜 약함: 보스 시간 그대로, 받은 피해 −17%, 색욕 숫자 피해 몫 3~6%. 매혹된 적 한 타 = 그 적 공격 × .5(추적자 10 → 5)라 적 체력 25~50 에 비해 너무 작음.
- **분노 측정 (12-02, 고치기 전):**
  - 등반 시뮬(위와 같은 봇, 시드 7): 층 보스 2개 136~186초 · 4개 91~98 · **6개 47~53** · 8개 37~38. 6개(화상 옮김)에서 크게 뛰고 8개는 조금만 더 셈. 분노 피해 몫 13/31/41/45%. 당기기 한 번에 폭발 최대 3/6/12/9번, 동시 폭발 이펙트 최대 12개. **불기둥은 377번 당기는 동안 3번** — 봇이 박힌 바늘 3개에서 당겨 5겹에 잘 안 닿음.
  - 뭉친 적 한 번 당기기(가운데 6겹, 둘레 3겹, 둘레 60~120px, `sin.OnPullHit` 직접): 6개는 적 4/8/12마리 모두 폭발 3번·적마다 345. **8개(불기둥)는 적 4/8/12마리 → 폭발 12/24/36번, 동시 이펙트 13/25/37개, 적마다 평균 1155/1946/2570 피해(최대 3660)** — 불기둥이 둘레 화상 적을 모두 터뜨리고, 그 하나하나가 다시 3번 연속 폭발하며, 폭발 반경이 겹쳐 한 적이 여러 폭발을 다 맞음(적 수의 제곱). 3층 추적자 체력 약 34.

## 28차-frame (2026-11-30) — 세트·아이템 뼈대 (세트 2/4/6/8 단계 표, 죄종 진입점, 조각 140개 자리) — 완료(커밋 전)

> 설계·결정: `기획서/20261130_세트·아이템 재구성 설계.md`. 2단계 죄종 세션이 읽을 것은 그 문서 끝 **'죄종 세션 안내'** (진입점 목록, values 순서, 데이터 넣는 법).

- **세트 단계:** 7죄종 `thresholds` [2,4,6,8](MCP). `SetDef.tiers`(`SetTier`: values, hits, power, text, brief) + `powerName/powerText` 추가(`Data/SinData.cs`, `GameDatabase.cs`). 설계 표 값을 그대로 넣음(폭발 반경 70/100/130 px 는 임시). `description` 도 설계 문장으로. 세트 목록·마우스 올림 창(`GameUI.SetTierText`, `ShowSetTip`)은 단계 표 문구 + 4단계 줄 아래 '★ 새 능력'. 해금 알림(`GameUI.Outgame`)도 1단계 문구.
- **죄종 진입점:** `Sim/Sin/SinSet.cs`(공통: `Combat.SinSet` 진입점 15개, `SinCtx`, `PullHit/PullInfo`, 7죄종 목록, 호출 도우미) + `Sim/Sin/<죄종>.cs` 7개(Combat 안 중첩 클래스). `Combat.cs` 에서 부르는 자리: 라운드 시작, 던질 때(`Fire`), 박힐 때(`Attach`), 당기기 한 타 배율·끌어오기 배율·적마다·끝(`Pull` → `ApplySetEffects(r, pull)`), 처치(`Kill`), 금화(`DropPiece` 줍기), 맞음·죽음(`DamagePlayer`, `CombatElements.PlayerDot`), 대쉬(`StartDash`), 매 프레임(`Update`). 부가 발동은 `CombatElements.FireProc` → `ProcScale/OnProc`. 옛 `SinStatus`·`SinOnKill`·`ApplyElementEffect` switch 와 `SinPullMultiplier` 본문은 지우고, 그 효과는 각 죄종 파일로 그대로 옮김(메인만, 동작 같음). `SinPullMultiplier(r, main, e, hit)` 는 진입점 곱으로 남김(테스트가 씀).
  - 제 상태 칸: `Enemy.sinState`(ClearStatus 가 비움), `Strand.sinState`(Copy 가 복제), `RunState.sinState` — 죄종 번호가 칸. `FxKind.Sin` + `Fx.tag/data` (뷰로 넘김).
  - 그리기: `View/Sin/SinView.cs`(`ArenaRenderer.SinView`: DrawWorld, DrawFx) + `View/Sin/<죄종>.cs` 7개(비어 있음). `ArenaRenderer.Render` 가 이펙트 전에 `DrawSins`, `DrawEffects` 의 `FxKind.Sin` → `DrawSinFx`.
- **아이템 특성 틀:** `PieceDef.trait`(문자열 id) / `traitArgs` / `traitText`(틀 `{0}` `{0%}` `{0+}` `{h}`, `SinText.Format`). `GearStats.traits`(판에 놓인 특성 조각). 카드(`PieceOfferCard`)·툴팁(`ShowTip`)은 `PieceEffectText`: 특성 문구 → 기본 능력치(값이 0 이 아닐 때만, 이제 신화 도안만) → 고유 효과. 공유 enum 에 줄을 붙이지 않으므로 7세션이 동시에 고쳐도 충돌 없음.
- **조각 140개 (MCP, 씬 저장):** `gear.pieces` 49 → 154. 옛 0~34 = 같은 죄종·같은 등급 새 조각(일반 2·레어·유니크·레전더리), 35~48 신화 도안 그대로(일기 patternKind 안 바뀜), 49~153 = 나머지 105개. 죄종 조각은 `stat` Damage·`value` 0, `effect` None. 등급 = 칸 수(일반 1·레어 2·유니크 3·레전더리 4, 지금 규칙), 모양은 등급마다 돌려 씀, 아이콘은 그 죄종 옛 아이콘(`item_<죄종>_1~5`). 이름·특성·수치·문구·설명 한 줄은 설계 문서대로. 색욕·교만 40개는 이름 없는 빈 자리(`Gear.IsBlank`: `Unowned`·상인 진열·개발자 지급에서 빠지고, 저장에 있으면 `Dedupe` 가 버림 → 옛 25~34 번 색욕·교만 조각은 불러올 때 사라짐).
  - 원본 `tools/make_sin_items28.py` → `tools/data/sin_items28.json`. 넣은 코드: execute_code 로 JSON 을 `MiniJson.Parse` → `gear.pieces[index]` 를 새 `PieceDef` 로(아이콘은 `AssetDatabase.FindAssets(name + " t:Sprite")`), `sets[].thresholds/tiers/powerName/powerText` → `SetDirty` + `SaveScene`. 넣기 전 옛 값 백업 `Temp/frame28_gear_backup.txt`(조각마다 JsonUtility 한 줄).
- **테스트:** EditMode 100개 통과. 고친 것: `ItemsAreUnique`·`LockedSetsAreLeftOutOfRewards`(빈 자리 제외), `MultishotFiresFanForOneYarn`·`ThickThreadWidensPullHit`(조각 대신 증강 몫 `multishotBonus/threadWidthBonus`), `ItemEffectsApply`(거인 사냥·성급한 결박 효과를 직접 닮, 죄종 조각에 고유 효과가 없어져서), `ColumnUpgradeBoostsChosenColumns`(능력치 있는 신화 도안으로). 새 `Tests/SinFrameTests.cs` 4개(단계 표, 죄종당 20개·기본 능력치 0·특성 id, 문구 틀, 진입점 상태·제 상태 칸).
- **플레이 확인:** 시작 → 1라운드(8초) → 쉬어가기 탑 → 아이템 창에 새 조각 카드(빵 껍질 실밥 "물어 처치하면 체력 +2", 구리 동전 지갑 "던질 때 동전 +1", 성냥 바늘 "화상 지속 +1초", 능력치 줄 없음) `Temp/Shots/frame28_artifact.png`. 탐욕 2개 맞대기 → 세트 패널 "탐욕 (2) 동전 2%, 금화 +10%" + 창 4단계·★ 금화 비 `Temp/Shots/frame28_settip.png`. 옛 번호 프로필 불러오기(3 = 분노 유니크 유지, 27 = 색욕 빈 자리 버림) 확인.
- 프로필: `Temp/profile_backup_frame28.json` 으로 플레이를 끈 뒤 되돌리고 다시 읽어 같음을 확인.
- **남은 것 / 주의:**
  - 지금 게임 동작은 옛 효과인데, 세트 창 문구는 새 단계 표라 서로 다름(죄종 세션이 효과를 갈아 끼우면 맞춰짐). 아이템 특성 140개는 문구만 있고 동작 없음.
  - 옛 고유 효과(벼랑 끝·분풀이·무거운 매듭·성급한 결박·도약 일격·탐욕·금실 물레·높은 굽·왕좌…) 코드는 남아 있지만, 이제 신화 도안이 가진 것(재단·삼키기·되감기·왕좌·거인·만찬·얽힌 실)만 실제로 쓰임.
  - 세트 속성 피해 `damagePerTier × 단계`(당기기 숫자에 합쳐짐)는 공용으로 남겨 둠. 4단계까지 오르니 예전보다 최대 피해가 큼(단계 최대 3 → 4).
  - 단계 수는 여전히 '가장 크게 맞닿은 덩어리' 조각 수.
- **2부 (조율 세션 요청: 색욕·교만 아이템 정함, 교만 세트 '왕관 착용'으로 바뀜):**
  - 색욕·교만 빈 자리 40개에 설계 문서 목록 그대로 이름·특성 id·수치·문구·설명을 채움(빈 자리만 채우는 코드로, 다른 죄종 조각은 안 건드림). 옛 번호 25~34 는 분홍 리본·향수병 단추·춤추는 무용 신·얽힌 연인의 실·사랑의 노예 / 광낸 단추·왕관 핀·왕좌의 계단·높은 굽 골무·폭군의 홀. 원본 `tools/make_sin_items28.py` 도 갱신.
  - 교만 단계 표를 '왕관 착용'(간격·지속·피해·이동·받는 피해·자만, 별 타수 1/2/3/3) + 8개 '대관식'으로, 설명도 바꿈(MCP, 씬 저장).
  - 진입점 추가(`SinSet.cs`): `XpScale`, `MoveScale`, `TakenScale(c, source)`, `CritBonus(c, hit)`. 호출: `Combat` 경험치 줍기·이동 속도·`DamagePlayer(r, amount, source)`(보스·몬스터 타격은 `HitPlayer` 가 source 를 넘김)·당기기 치명타(이제 `PullHit` 을 치명타 전에 만듦). 왕관 주기는 `Update` + `c.RunState<T>()` 로 충분.
  - 공용 기절 `Enemy.stunTime`(UpdateEnemy 가 잠처럼 멈춤, UpdateStatus 가 줄임, ClearStatus 가 비움).
  - 머리 위 그림 자리: `HeroView.Head()`(머리 뼈 원점) → `SinViewCtx.heroHead/heroFoot/heroSize/heroFlip`.
  - EditMode 101개 통과(`SinFrameTests`: 빈 자리 없음, `StunHoldsEnemy` 추가). 플레이로는 다시 안 봄(데이터 문구와 진입점만 바뀜).

## 28차-augment (2026-11-30) — 레벨업 증강 4개 추가 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` '큰 규칙'. 기본 능력치는 아이템에서 빼고 증강으로만(아이템 쪽은 `28-frame`).

- **코드:**
  - `RunStat` 끝에 `Multishot, ThreadWidth, EntryDesire` 추가(직렬화 값이라 끝에만). 충전 속도는 기존 `RunStat.Recharge`(`r.recharge`)를 그대로 씀.
  - `RunState.multishotBonus / threadWidthBonus / entryDesireScale(=1)`: 증강 몫. `Combat.ExtraNeedles`·`ThreadScale`(→ `ThreadHitPad`)이 조각 값(`r.Gear`)에 더해 읽으므로 조각과 같은 경로·같은 상한(`hero.multishotMax` 2 = 3갈래, `hero.threadWidthMax` 2.5). 층 입장 욕망 = `Round(perFloor × 층 × entryDesireScale − 조각 Purity)`.
  - `Combat.ApplyRunStat28`: 증강(`ApplyAugment`)과 NPC 선물(`ApplyEffects`) 공통 적용. `AugmentPreview` 에 세 능력치("1 → 2갈래", "100% → 140%", 다음 층 입장 욕망 "18 → 16").
  - `AugmentDef.weight`(등장 비중 배율, 0 = 1) 추가, `AugmentChoices` 가 `statWeight × weight` 로 뽑음. `Combat.AugmentMaxed`: 바늘 갈래·실 굵기가 상한에 닿으면 후보에서 뺌.
- **데이터(MCP, Main 씬 GameDatabase `augments.augments` 8 → 12, 씬 저장):**

| id | 이름 | 설명 | 효과 | 비중 | 아이콘(임시, 돌려씀) |
|---|---|---|---|---|---|
| recharge | 충전 속도 증가 | - 털실 충전 속도 +12% | Recharge +0.12 | 1 | stat_yarn |
| multishot | 바늘 갈래 증가 | - 바늘 갈래 +1 / - 최대 3갈래 | Multishot +1 (상한 2번) | **0.4** | stat_needle_speed |
| threadWidth | 실 굵기 증가 | - 실 굵기 +40% / - 당기기 판정 범위도 넓어짐 | ThreadWidth +0.4 (상한 2.5배 = 4번) | 1 | stat_reach |
| entryDesire | 입장 욕망 감소 | - 층에 들어설 때 오르는 욕망 -10% | EntryDesire ×0.9 (곱으로 쌓임) | 1 | stat_health |

  - 카드 색은 기존 능력치 증강과 같은 회색(0.62, 0.60, 0.64). `npcs.statNames` 에 "바늘 갈래 / 실 굵기 / 입장 욕망" 3개를 RunStat 순서로 붙임(11 → 14).
  - 수치 근거: 조각 충전 0.10~0.20, 실 굵기 0.5(일반~레어), 세 갈래 조각은 +2. 바늘 갈래는 털실 1개로 바늘이 늘어 세므로 비중 0.4 + 상한.
- **테스트:** `Tests/AugmentTests.cs` 4개(충전 속도 오름, 바늘 갈래 1→2발·털실 1개·상한이면 후보 제외, 실 굵기·판정 반경·상한, 입장 욕망 덜 오름). EditMode 96개 통과, `28-frame` 변경이 들어온 뒤 다시 돌려 100개 통과.
- **플레이 확인:** `StartRun` → `GainXp` 로 레벨 1→2→3, 라운드 끝 상태에서 E(`Interact`) → 증강 창. 캡처 `Temp/Shots/aug28_cards_1.png`(바늘 갈래·실 굵기·충전 속도), `aug28_cards_2.png`(입장 욕망 감소·바늘 갈래 Lv.2·공격력). 바늘 갈래를 고르면 `ExtraNeedles` 0 → 1, 고른 뒤 미리보기 "2갈래 → 3갈래", 입장 욕망 "6 → 5"(2층). 카드 화면은 전에 뽑은 3장을 보이려고 `offered` 를 리플렉션으로 넣음(뽑기는 테스트로 확인). 프로필은 플레이 전 백업 → 끈 뒤 되돌리고 다시 읽어 같음을 확인.
- **남은 것:** 새 아이콘 그림(나중, 지금은 비슷한 기존 증강 아이콘). 수치·비중은 제안값이라 실제 플레이로 조정 필요(특히 바늘 갈래 0.4).

## 28차-wrath (2026-12-01) — 분노 '타오르는 바늘' 세트 4단계 + 불기둥 + 아이템 20개 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` '분노'. 바꾼 파일: `Sim/Sin/Wrath.cs`, `View/Sin/Wrath.cs`, 새 `Tests/SinWrathTests.cs`, `CombatTests.SetAddsElementalDamageAndStatus` 의 분노 화상 두 줄(→ "당기기로는 화상이 안 걸림" 한 줄). 공유 진입점·데이터는 안 고침(단계 표·조각 20개는 28-frame 값 그대로).

- **세트(옛 효과 지움):** 바늘이 박히면(`OnStick`) 화상 1겹, 겹당 초당 `values[0]`, 지속 3초(겹을 얹을 때마다 새로, 최대 30겹). 화상은 공용 `Enemy.burnDps/burnTime`(초당 피해·숫자·불씨 입자는 `UpdateStatus` 그대로) + 제 겹 수 `WrathMark.stacks`.
  - 화상 걸린 적을 당기면(`OnPullHit`) **남은 화상(초당 × 남은 시간) × `values[1]`** 이 터지고 화상은 비워짐. 반경 `values[2]`(70/100/130) 안 적도 같은 피해. **연속 폭발 `hits` 번(1/2/3/3), 0.15초 간격, 매번 같은 피해**(타수만큼 총량이 늘어남 — 정한 것). 첫 폭발은 당긴 프레임에, 나머지는 `Update` 에서(프레임 스톱 뒤).
  - 6개부터 폭발이 반경 안 적에게 화상 1겹씩 옮김(폭발마다). 체력 30% 아래 폭발 ×1.5. 죽은 적(당기기로 처치)도 터짐(시체 자리에서).
  - **8개 불기둥:** 당긴 적이 화상 5겹 이상이면 0.5초 동안 5타(한 타 = 그 겹 × 겹당 초당, 즉 1초 몫) + 반경 1.5배 안 화상 적이 모두 터짐 + 본인도 평소처럼 연속 폭발.
  - 세트는 `c.On`(단계가 켜지면, 메인 여부 상관없이)으로 판단 — 새 설계에 부가 세트 규칙이 없어서. 옛 `OnProc`/`PullScale`(낮은 체력 당기기 배율) 지움.
  - 타격감: 폭발마다 `shake = shakeBase × (0.6 + 0.3 × 번째)`, 짧은 멈춤 `freeze = stickFreeze × (1 + 0.6 × 번째)`(프레임 스톱 아님), `hit` 소리 이벤트(세기 = 맞은 적 수).
- **특성만 있을 때(정한 것):** 바늘이 박혀도 기본 화상은 없음 → 화상은 특성(불씨 핀·숯 실밥·불티·화염 대쉬 신·불의 고리·지옥불 재봉틀·불티 리본·불사조)으로만. 화상·폭발 수치는 **2개 단계 값**(겹당 2, ×1.0, 반경 70, 1번 폭발). 낮은 체력 ×1.5 와 화상 옮김은 세트에서만.
- **아이템 20개:** 그을린 골무(겹당 +15%) · 불씨 핀(15% 확률 +1겹) · 성냥 바늘(지속 +1초) · 숯 실밥(화상 걸린 적/막 터진 적 처치 → 반경 안 1겹) · 달군 가위(반경 +15%) · 화난 매듭(폭발 +15%) · 불티 단추(폭발 때 가까운 다른 적 2명에게 불티 1겹) · 피 묻은 천(체력 50% 아래 화상 +20%, 매 프레임 다시 맞춤) · 성난 바늘꽂이(터진 적이 살아 있으면 덤 바늘 1개가 박힌 채 남음, 털실 안 돌려줌) · 연쇄 도화선(폭발이 다른 화상 적에 닿으면 그 적도 터짐, 폭발 한 번에 1번) · 불꽃 실타래(결박 당기기 폭발 ×2) · 화염 대쉬 신(대쉬 중 0.025초마다 불길 점, 1.6초 남음, 닿은 적 2겹, 불길 하나에 한 번) · 그을린 장갑(폭발마다 체력 1, 1초 창에 3까지) · 불티 리본(폭발 뒤 다음 바늘 +2겹) · 피 묻은 가위(체력 30% 이하 폭발 ×2) · 울부짖는 재봉틀(헛당기기 = 문구 없는 `pull` 이벤트를 `Update` 에서 알아챔 → 당길 때 못 받은 절반 털실 + 다음 폭발 +60%) · 화산 골무(8겹 이상 1초마다 작은 폭발 = 초당 화상 1초 몫, 반경 55%, 화상 유지) · 불의 고리(주인공 둘레 95px, 0.5초마다 1겹) · 지옥불 재봉틀(박힐 때 작은 폭발 = 겹당×2 + 화상 2겹) · 불사조 깃털(`OnDeath`: 등반당 1번, 체력 30%, 1.5초 무적, 반경 2.2배 안 화상 적 터짐/없으면 3겹, 10초 동안 연속 폭발 +2).
- **그림(`View/Sin/Wrath.cs`):** 화상 적 발밑 달아오름 + 몸 가운데 불씨(박힌 바늘 자리) + 불씨 입자, 머리 위 겹 불꽃 점(5개까지, 6겹부터 "×n"). 연속 폭발 `burst`: 번째마다 반경 ×(1 + 0.28 × 번째), 첫 폭발만 결박 분노 폭발 시트(`EC.Def(Wrath).bindBurst`)를 1.5배로 돌려씀, 섬광·속성 그림·고리(첫 1겹, 뒤 2겹, 가늘게)·불꽃 혀·불티. 불기둥(세 겹 칼날 기둥, 0.1초마다 맥동), 불티 포물선, 작은 폭발, 불의 고리(뒤쪽 혀는 몸 뒤 층), 화염 대쉬 길, 불사조 부활 고리·날개·머리 위 깃, 헛당기기 붉은 물결. 새 그림 파일 없음(Codex·Blender 안 씀).
- **테스트:** `SinWrathTests` 11개(단계별 화상, 폭발 배율 × 연속 수와 0.15초 간격, 반경·옮김(6개부터), 낮은 체력 ×1.5, 불기둥은 8개·5겹부터, 실제 당기기, 특성만으로 지옥불·화난 매듭, 성냥 바늘·골무, 숯 실밥, 불사조 1번·+2번, 불의 고리·화염 대쉬). EditMode 전체 **132개 통과**.
- **플레이 확인(리플렉션, 컨트롤러 `paused` 로 세우고 `Combat.Update` 를 손으로 돌려 찍음):** `Temp/Shots/wrath28_t1_stuck.png`(박힌 바늘 불씨·겹 점), `wrath28_t1_blast.png`(2개, 결박 3가닥 + 폭발 1번), `wrath28_t2_blast.png`(4개, 커지는 고리 2번, 옆 적 35), `wrath28_t3_blast.png`(6개, 3번, 옆 적 겹 1/2/3 → 4/5/6 옮음), `wrath28_t4_pillar.png`(8개, 불기둥 30 × 5타 + 둘레 화상 적 모두 터짐 180). 프로필 백업 `Temp/profile_backup_wrath28.json` → 끈 뒤 되돌리고 다시 읽어 같음 확인.
- **남은 것 / 볼 것:** ① 8개에서 화상 적이 몰려 있으면 폭발이 15번 넘게 겹쳐 화면이 꽉 참(캡처 t4) — 밸런스 단계에서 둘레 연쇄 폭발 수·피해를 줄일지 결정. ② 폭발이 매번 같은 피해라 6·8개 총량이 큼(남은 화상 × 배율 × 3) — 3단계 밸런스에서 확인. ③ 세트 창 문구 "반경 70/100/130" 은 px 그대로.

## 28차-sloth (2026-12-01) — 나태 '미루기' 세트 4단계 + 긴 낮잠 + 아이템 20개 — 완료(커밋 전)

- 바꾼 파일: `Sim/Sin/Sloth.cs`(`Combat.SlothSin`, 그리기·테스트가 쓰게 public), `View/Sin/Sloth.cs`, 새 `Tests/SinSlothTests.cs`(10개), `CombatTests.SinEffectsApply` 나태 줄(옛 '3번 맞으면 잠' → '바늘 박힌 적은 느려짐'). 데이터·씬·공유 파일은 안 고침(단계 표는 28-frame 값 그대로 씀).
- **세트 (설계 표 그대로):** 박힌 바늘마다 `Needle.weight` 가 1초에 values[0] 씩 values[1] 까지(`Update`, 프레임 스톱 중엔 멈춤). 당기기 피해 = 그 적 몫에서 박힌 바늘 몫만 (1 + 묵힘)(`PullScale` = 1 + Σ묵힘 / 타수). 바늘 박힌 적은 박힌 수 × values[2] 둔화(상한 70%, 기존 `e.slow` 사용). 다 묵힌 바늘(`ripe`)을 당기면 첫 타 = 당기기, 뒤이어 hits−1 타가 0.1초 간격으로 똑똑(한 타 = 다 묵힌 바늘 몫 × 50%, `EchoShare`). values[3] 이면 그 적이 잠듦(공용 `sleepTime`, 시간 = 옛 `extraTime` 1.5초, 보스 × `bossSleepScale` .3). 당기면 깸.
- **8개 '긴 낮잠':** 잠들 때 둘레 반경 150 거품 values[4] 1.5초. 안의 적은 `stunTime` 으로 멈춤(보스는 처음 30% 동안만). 끝나면 안에 박힌 바늘마다 0.12초 간격 '똑딱'(바늘 하나 = 실 피해 × (1 + 묵힘), 최대 16).
- **손맛:** 연속 타마다 프레임 스톱·흔들림이 바늘 박힘 값(`stickFreeze` .035, `stickShake` .06)에서 타가 거듭될수록 커지고 마지막 타가 가장 묵직(+.03 / +.06), 타격음 `hit` 이벤트(마지막 2겹), 적 번쩍·움찔.
- **정한 것 — 특성만 있을 때(세트 2개 미만):** 약한 묵힘(1초 +10%, 최대 +40%, 바늘당 둔화 3%, 1타)이 돌아 묵힘 특성이 일함. 잠 특성(하품 실밥·꾸벅 핀·자장가 실·꿈 거미줄·몽유 바늘·꿈 사냥꾼·베갯잇 결박·백일몽)을 하나라도 달면 6개 전에도 다 묵힌 바늘이 **선잠 1초**를 재움(6개부터는 진짜 잠 1.5초 + 거품).
- **아이템 20개 해석:** 늘어진 실타래·무거운 매듭 추(깔린 매듭 수)·꿈 거미줄(잠든 적 바늘 2배) = 묵힘 속도 / 졸린 단추 = 최대 + / **느린 모래시계** = 바늘이 사라지는 시간이 없어서 '묵힘이 2초 더 이어짐' = 최대 + 2 × 1초 값 / 베개 솜 = 바늘당 둔화 + / 하품 실밥 = 잠든 적에게 당기기·연속 타 +20% / 꾸벅 핀 = 잠 +0.5초 / 무거운 단추 = 다 묵힌 바늘이 있는 당기기마다 털실 1 / 이불 조각 = 안 움직이고 대쉬도 아닐 때 받는 피해 −10% / 자장가 실 = 잠들 때 반경 160 적 둔화 30% 2초 / 몽유 바늘 = 잠든 뒤 그 잠에서 당기기 1번은 안 깸 / 잠든 실패 = 다 묵힌 바늘(당기기·연속 타)로 처치하면 털실 +1 / 잠의 무게추 = 마지막 연속 타 때 반경 130 둘레에 다 묵힌 몫 100% / 꿈 사냥꾼 = 잠든 적 처치 뒤 3초 동안 새 바늘이 다 묵힌 채 / 영원한 오후 = 라운드 시작부터 초당 최대 +1%p / 멈춘 시계 = 바늘이 하나라도 박혀 있는 동안 반경 260 적 30% 둔화, 당길 때 묵힘 × 2 / 백일몽 = 잠든 적이 있는 동안 던질 때마다 분신 자리(주인공 뒤 46px)에서 같은 방향 바늘 1개 더(털실 안 씀, `extra`).
- **결박 (늦잠 모자·베갯잇 결박):** 조율 세션이 넣은 `SinSet.BindDiscount` 진입점을 `SlothSin.BindDiscount` 가 override. `Combat.BindNeed(r, e)` = Max(2, 5 − 성급한 결박 − Σ 할인). 늦잠 모자: 마지막 당기기(라운드 시작) 뒤 4초가 넘으면 −1. 베갯잇: 잠든 적은 3개(할인 = 5 − 3).
- **그림:** 박힌 바늘 끝 푸른 방울이 묵힘만큼 커지고 밝아짐(빈 그릇 고리 안), 다 묵히면 흰 맥박 고리 + 십자 반짝 + 반짝이 / 연속 타 = 위에서 무거운 바늘이 꽂히는 쿵 + 커지는 고리 + 물방울 + 타 번호(2·3·4) / 잠 'Z' 셋 + 'Zz' 팝 / 긴 낮잠 = 바닥 범위 고리 + 옅은 돔 + 멈춘 시계(눈금 12, 3시·12시에서 떠는 바늘, 줄어드는 시간 호), 터질 때 흰 고리 + 반짝이, 똑딱 = 작은 시계 + '똑'/'딱' / 백일몽 분신 = 주인공 자세(`hero.Snapshot`)를 푸르게 뒤에 / 멈춘 시계 = 둘레 점선 고리. Codex·Blender 그림은 안 씀.
- **확인:** EditMode 144개 중 140 통과(09:36). 나태 10개(결박 2개 포함) + `SinEffectsApply` 나태 줄 통과. 그 판 실패 4개는 모두 `SinEnvyTests`(시기 세션 작업 중). 그 전 판(132개)의 실패: 실패 2개는 나태 아님: `SetAddsElementalDamageAndStatus` '화상'(분노 쪽), `SinEffectsApply` 의 시기 줄(시기 세션이 09:26~09:29 에 Envy.cs·그 줄을 고치는 중).
- **플레이 캡처 (`Temp/Shots/`):** `sloth28_t1_aged.png`(묵힘 방울 크기 차이: 다 묵힘 둘·절반·20%), `sloth28_t2_echo.png`(2타), `sloth28_t3_sleep.png`(3타 + Z), `sloth28_t4_echo.png`(4타 + 거품 시작), `sloth28_t4_bubble.png`(거품 안 멈춘 적), `sloth28_t4_tock.png`(터짐 + '딱'), `sloth28_t4_daydream.png`(분신 + 바늘 둘), 모음 `sloth28_sheet.png`. 방법: 플레이 → `StartRun` → GameController private `paused` = true(메뉴 없이 시뮬만 멈춤) → `GearStats` 를 새로 만들어 나태 단계만 넣고 `DevSpawn` 3마리·바늘·`NeedleState` 묵힘을 직접 → `Combat.Pull`(리플렉션) → `Combat.Update` 를 직접 여러 번 → `EditorApplication.update` 에서 `ScreenCapture`. 프로필 `Temp/profile_backup_sloth28.json` 으로 끈 뒤 되돌리고 다시 읽어 같음 확인. 잠금 지움.
- 사람 손맛으로 볼 것: 연속 타 50% 몫·간격 0.1초, 잠 1.5초, 거품 반경 150, 둔화 상한 70%.

## 28차-envy (2026-12-01) — 시기 '독 번짐' 세트 4단계 + 질투의 폭발 + 아이템 20개 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` '시기: 독 번짐'·'질투의 폭발'·'시기 (정함)'. 바꾼 파일: `Sim/Sin/Envy.cs`, `View/Sin/Envy.cs`, 새 `Tests/SinEnvyTests.cs`, `CombatTests.SinEffectsApply` 의 시기 줄(옮김이 방울 비행 뒤라 50프레임 진행 한 줄 추가). 공유 파일·데이터(씬)는 안 건드림.

- **세트(옛 효과·`OnProc` 지움, `c.On` 기준):** 바늘이 박히면 1겹, 당기기로 맞으면 직접 걸린 실 수만큼(당겨서 쓰러진 적에게도 쌓아 옮길 독이 늚). 최대 겹 = `values[2]`(6/8/10/12). 겹당 초당 `values[0]`, 지속 5초(쌓일 때마다 처음으로). 당기기 배율 `PullScale` = 1 + `values[1]` × 그 적의 지금 겹(이번 당기기 전 겹).
  - 독은 공용 칸 `e.poisonStacks/poisonTime` 에 쌓고(기존 독 입자·웅덩이 그림이 같이 나옴) **피해는 `Envy.Update` 가 직접** 넣음(`poisonDps = 0` 이라 `UpdateStatus` 는 독 피해 안 넣음), `dotInterval` 마다 시기 글꼴 숫자 하나. 그래야 '독으로 처치'(질투의 여왕)와 피해 % 특성을 셈.
  - 독 걸린 적이 죽으면(`OnKill`) 300 안의 가까운 `values[3]`명(2/3/4/5)에게 **그 겹 통째로**: 독 방울이 .06초씩 엇갈려 포물선(높이 60~170, .3~.6초)으로 날아가 닿을 때 겹이 붙음(목표가 먼저 죽으면 바닥에 떨어짐). 6개부터(`values[4]`) 날아가며 지나치는 적(반지름 + 18)에게 1겹씩, 방울마다 한 적 한 번.
  - **8개 질투의 폭발:** 겹이 최대(12, 질투의 바늘귀면 14)에 닿는 순간 그 적 겹 0, 그 자리에서 .14초 간격 `values[5]`(3)타, 반경 130, 한 타 = 겹당 피해 × 꽉 찬 겹 × .5(8개 기본 15), 마지막 타 뒤 둘레 적에게 `values[6]`(4)겹. **정한 것:** 폭발이 남긴 겹으로는 바로 안 터짐(꽉 차도 다음에 쌓일 때 터짐) — 플레이 중 체력 많은 적 5마리가 서로 4겹씩 주고받으며 1300번 넘게 터지는 끝없는 사슬을 봐서 막음.
  - **손맛:** 방울이 닿을 때 적 번쩍임·작은 밀림, 흔들림 `stickShake × (.45 + .12×단계 + .1×그 프레임 닿은 수, 최대 1.6)`, 2단계부터 .15초에 한 번 작은 멈춤 `stickFreeze × (.3 + .15×단계)`. 폭발은 타마다 흔들림 `stickShake × (1.3 + .25×번째)`, 첫·끝 타에 멈춤(.9/.7 × stickFreeze), 맞은 적 밀림. 단계가 오를수록 방울 수(2→5)와 크기(9 + 1.6×단계 px), 죽을 때 튀는 방울(4 + 3×단계) 늘어남.
- **특성만 있을 때(정한 것):** 바늘·당기기 기본 독, 당기기 배율, 옮김, 질투의 폭발은 세트가 켜져야. 독을 **주는** 특성(곁눈질 단추 · 쓴맛 대쉬 · 역병 재봉틀 · 독 웅덩이 · 녹색 역병 · 독사 실)은 세트 없이도 **1단계 독**(겹당 초당 1, 최대 6겹)으로 동작, 독을 **바꾸는** 특성(피해 % · 지속 · 최대 겹 · 정예 +겹 · 처치 효과 …)은 거기에 붙음. 옮김에 붙는 특성(쓴 즙 병 · 전염 실타래 · 독사 실)은 옮김이 세트에서만 나와서 세트가 없으면 하는 일 없음.
- **아이템 20개:** 초록 실밥(겹당 독 +15%) · 곁눈질 단추(박힐 때 15% 로 +1겹) · 독 묻은 골무(지속 +1초) · 질투의 바늘귀(최대 +2) · 이끼 실(`TakenScale`: 그 적이 주는 피해 겹당 -1%, 최소 ×.4) · 쓴 즙 병(옮길 때 +1겹) · 남의 골무(독 걸린 적 처치 체력 +1) · 시샘 핀(정예·보스 +1겹) · 조급한 시침핀(`BindDiscount`: 6겹 이상 결박 가닥 -1) · 독 웅덩이(죽은 자리 3초, 반경 70, .5초마다 1겹) · 질투의 가시(당기기로 맞힌 적의 겹만큼(최대 12) 가시 파편이 둘레로 곧게 220 날아 처음 닿는 적 1타 = 2 + 겹당 초당 × 2) · 전염 실타래(옮김 거리 +50%) · 쓴맛 대쉬(대쉬하는 동안 닿은 적 2겹, 대쉬 한 번에 한 번) · 해독 거부(**해석:** 쌓일 때마다 지속을 처음으로 되돌린 뒤 +1초 더, 지속의 2배까지) · 질투의 거울 바늘(정예·보스 겹당 피해 ×2) · 독사 실(옮길 때 죽은 자리 → 받는 적 사이 독 줄기 .8초, 지나는 적 한 번씩 1겹 + 옮긴 독 1초어치 피해) · 시기하는 눈(화면 독 겹 합 > 30 이면 독 피해 +30%) · 녹색 역병(**해석:** .5초마다 닿은 두 적 중 겹이 적은 쪽이 차이의 절반을 받음, 준 쪽은 그대로, 독 없는 적에게도 번짐) · 역병 재봉틀(박힌 바늘 둘레 85 안개, 1초마다 1겹, 바늘 여럿이어도 한 적 한 번) · 질투의 여왕(독 피해로 처치할 때마다 이동 속도와 피해 +1% 를 번갈아 훔침, 합 20 까지, 라운드 시작에 비움. 피해 % 는 당기기·독 모두).
- **그리기:** 적 머리 위 독 겹 방울(최대 겹만큼 칸, 7칸 넘으면 두 줄, 빈 칸 어둡게, 8개에서 꽉 차 가면 초록 맥박), 날아가는 독 방울(빛무리 + 진한 테두리 + 출렁이는 알 + 하이라이트, 초록 꼬리, 바닥 그림자), 이펙트 tag: `splash`(죽을 때 사방으로 튀는 방울 + 고리), `land`(닿은 물보라), `pass`(지나치는 적 · 줄기 · 대쉬 · 나눠 가짐 작은 반짝임), `blastCall`/`blast`(바닥 고리 + 솟는 초록 구름 + 방울, 뒤 타일수록 크게), `thorn`, `steal`. 독 웅덩이(끓는 거품), 독사 실(물결치는 줄), 가시 파편(날), 역병 안개(박힌 바늘 둘레 뿌연 초록). 새 그림(Codex/Blender)·소리 이벤트는 안 씀.
- **테스트:** `SinEnvyTests` 12개(최대 겹 6/8/10/12 · 박힘/당기기 독 · 당기기 배율 · 겹당 초당 독 · 옮김 2/3/4/5명 통째로(방울 닿기 전엔 0) · 6개부터 지나치는 적 1겹(4개엔 0) · 질투의 폭발 3타 피해·둘레 4겹·6개엔 없음 · 폭발 사슬 막음 · 특성만으로 곁눈질 단추 · 겹 특성 · 처치 특성(여왕·남의 골무·웅덩이) · 독사 실) + `SinEffectsApply`. 전체 EditMode 144개 통과(사슬 테스트 넣기 전), 넣은 뒤 시기 13개 통과.
- **플레이 확인:** 플레이 → `execute_code` 한 번에 `StartRun`, `devGod/devFreeze`, 시기 N 단계 `GearStats`, 적을 리플렉션 `SpawnEnemy` 로 고리 모양(가운데 독 꽉 찬 적 + 둘레 6) → 가운데 적을 당겨 처치 → 15프레임 진행 + `arena.Render` → `worldCamera` 를 RenderTexture 로. `Temp/Shots/envy28_t1.png`(방울 2) · `t2`(3) · `t3`(4) · `t4`(5, 지나치는 적 반짝임) · `envy28_t4_burst.png`(질투의 폭발 2타째, 둘레 5마리 15피해). 콘솔 오류 0. 프로필 `Temp/profile_backup_envy28.json` 에서 되돌리고 다시 읽어 같음 확인. 잠금 풀어 둠.
- **남은 것:** 독 소리(방울 닿음 · 폭발) · 밸런스(8개 폭발 15 × 3타 + 4겹, 독 지속 5초는 임시) · 세트 창 문구는 데이터 그대로 맞음(겹당 초당·최대 겹·옮김 수, 6개부터 지나치는 적).

## 28차-gluttony (2026-12-01) — 식탐 '물어뜯기' 세트 4단계 + 통째로 삼키기 + 아이템 20개 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` 식탐 표·'통째로 삼키기'·'식탐 (정함)'. 고친 파일: `Sim/Sin/Gluttony.cs`(`Combat.GluttonySin`, 테스트·그리기가 쓰게 public), `View/Sin/Gluttony.cs`, 새 `Tests/SinGluttonyTests.cs`(9개). 공유 파일·데이터(씬)는 안 건드림(단계 표·조각 20개는 28-frame 값 그대로). `CombatTests.SinEffectsApply` 에는 식탐 줄이 없어서 안 고침.

- **세트 (옛 흡혈·처치 털실·OnProc 지움):** `OnPullHit` 에서 당긴 적을 지켜봄(끌려오는 시간 + `Grace` .25초). 그동안 주인공과의 거리(당기기와 같은 원근 거리)가 `Reach` **150** 안에 들면 물기 시작 — 당긴 프레임에는 안 물고 당기기 멈춤이 풀린 다음 프레임부터(손맛). 당기기 한 번에 한 번. 타수 `hits`(1/2/3/4)를 `Interval` **.085초** 간격으로, 한 타 = `r.damage × values[0]`(120/100/100/100%), 식탐 속성 숫자(`DamageEnemy`). 흡혈 `values[1]`(공용 `Leech`). 6개부터 물린 적 둘레 **95** 안 적도 같은 피해(`values[2]`). 8개 정예·보스 `values[3]` = 6타. 물어 처치하면 털실 `values[4]`(+1). 세트는 `c.On`(메인 여부 상관없음).
  - **8개 '통째로 삼키기':** 물기 한 타가 들어갈 때 체력 `values[5]`(20%) 이하 일반 적이면 즉사(처치 폭발 대신 빨려 듦) + 최대 체력 `values[6]`(+1, 체력도 +1), 라운드당 `values[7]`(10)까지. 남은 물기는 취소.
  - **손맛:** 물기마다 `freeze = stickFreeze × (1 + .8×번째비율) + 마지막 .035`, `shake = stickShake × (1.5 + 1.5×번째비율) + 마지막 .07`, 둘 다 × (.8 + .1×단계). 적 번쩍 + 입 쪽으로 움찔(`jolt`), `hit` 소리 이벤트(마지막 2겹).
  - 거리 감각: 기본 끌어오기는 34px(결박 ×2.4)뿐이라 **멀리 있는 적은 안 물림** — 가까이 붙는 적(추적자 등)이나 결박·고기 갈고리로 끌어온 적을 문다. 150 은 사람 손맛으로 볼 값.
- **정한 것 — 특성 조각만 있을 때(세트 2개 미만):** 물기는 세트 효과지만, 식탐 특성 조각을 하나라도 달면 **약한 물기**(1타, 실 피해 80%, 흡혈 10%)가 돌아 물기 특성이 모두 동작. 털실·둘레·정예 6타·삼키기는 세트에서만.
- **아이템 20개:** 부스러기 주머니(물기·뱉기 피해 +15%) · 이빨 단추(흡혈 +5%p) · 기름 묻은 실(물기 거리 +20%) · 포크 핀(물기 치명타 = 기본 치명 확률 + 10%, 치명 배율 같음, 치명타 숫자) · 빵 껍질 실밥(물어 처치 체력 +2) · 큰 숟가락(**끌려오는 시간 ÷1.2** = 같은 거리를 더 빨리, 거리는 그대로) · 식탁보 조각(물기 전 체력이 가득이면 넘친 흡혈이 보호막, 최대 체력 10%까지. `OnHurt` 에서 깎인 체력을 되돌려 막음 — 죽음 판정 전이라 치명타도 막음. 라운드가 바뀌어도 남음) · 소금 결정(물린 적 2초 동안 공용 저주 칸 +10%, 탐욕 깎은 금화와 같은 칸·큰 쪽) · 끝없는 식탁보(물어 처치마다 3초 동안 +1타, 최대 +3, 시간은 새로) · 만찬 포크 바늘(물어 처치마다 4초 동안 당기기 +8%, 5겹, `PullScale`) · 탐식 실타래(결박으로 끌려온 적은 **물기 타수 ×2**) · 고기 갈고리(`YankScale` +30%) · 트림 주머니(물기 5번마다 주인공 둘레 170 충격파 = 물기 한 타 피해 + 46px 밀어냄, 보스는 안 밀림) · 꿀단지(흡혈로 넘친 회복을 모아 20마다 털실 +1) · 삼키는 골무(물어 처치 최대 체력 +1, 라운드당 5) · 이빨 달린 실(끌려오는 동안 0.2초마다 물기 한 타의 50%, 당긴 다음 프레임부터) · 위장 주머니(물어 처치한 적을 최대 6마리 모아 머리 위에 보여 주고, `OnDash` 때 가까운 적들에게 하나씩 뱉음: 950px/s, 맞으면 반경 85 안에 실 피해 × 3) · 대식가의 턱(물기 거리·둘레 반경 ×2, 물기 피해 -20%) · 탐식의 아가리(물기마다 물린 적 둘레 170 안 적을 그쪽으로 최대 36px 끌어옴, 보스 제외) · 끝없는 잔치(라운드 처치 10마다 물기 +1타, 최대 +5, `OnKill` 로 모든 처치를 셈). 물어 처치 = 물기·둘레·이빨 실·트림으로 쓰러뜨린 것(뱉기는 아님).
- **그림(`View/Sin/Gluttony.cs`, 새 그림 파일 없음 — 이빨은 코드로):** 적 자리에서 위(∩)·아래(∪) 잇몸 호 + 반 칸 엇갈린 삼각 이빨(끝 송곳니, 검은 테두리)이 벌어진 채 나타나 .06초 만에 콱 다물고 덜덜 → 섬광·고리·속도선(단계만큼 더)·침방울·부스러기. 연속 물기는 번째마다 10% 커지고 좌우로 번갈아 기울며 자리를 살짝 옮겨 겹쳐 보임, 마지막 타 +12%. 치명타는 금빛 이빨, 둘레 물기는 작게, 이빨 달린 실은 작은 턱. 흡혈 = 적 → 주인공 가슴 출렁이는 빛줄기 + 구슬 4개(보호막으로 갈 땐 흰 천색). 삼키기 = 적 그림이 어두워지며 돌고 늘어나 주인공 입으로 빨려 듦 + 세 갈래 소용돌이 + 꿀꺽 고리 + 머리 위 하트 '+1'. 트림 충격파 고리 3겹 + 입 거품, 아가리 바닥 소용돌이, 위장 주머니(머리 위 삼킨 적 아이콘, 뱉은 적이 돌며 날아감 + 침 꼬리, 터지면 바닥 얼룩), 꿀 방울, 보호막 거품, 끌려오는 적이 있으면 발밑에 물기 거리 고리.
- **테스트:** `SinGluttonyTests` 9개(가까울 때만·한 번만 물기, 단계별 타수 1/2/3/4·피해·흡혈 15/20/25/30%, 8개 정예 6타, 6개부터 둘레, 삼키기·정예 제외·라운드 상한, 물어 처치 털실, 실제 당기기 → 2타, 특성만 약한 물기·거리·턱·탐식 실타래·고기 갈고리, 보호막·트림·위장 주머니). EditMode 전체 **154개 통과**.
- **플레이 확인:** 시작 때 에디터가 다른 세션이 남긴 플레이(도메인 리로드로 UI 가 비어 `StartRun` 이 NullReference)로 켜져 있었음 → 그때 프로필을 `Temp/profile_backup_gluttony28.json` 에 백업(시기 백업과 상점 재고만 다름)하고 끈 뒤 되돌리고 새로 켬. `StartRun` → `paused`(리플렉션) → 식탐 N 단계 `GearStats`, 추적자 2~4마리(오른쪽 118px·왼쪽 112px, 6개부터 둘레 2마리) + 박힌 실 → `Combat.Update(pull)` → 프레임마다 `Update` + `arena.Render` → `worldCamera` RenderTexture. `Temp/Shots/gluttony28_t1.png`(1타) · `t2`(2타) · `t3`(3타 + 둘레 적 숫자 + 흡혈 줄기) · `t4_elite`(정예 6타가 겹쳐 콱콱) · `t4_swallow`(삼켜지는 적이 어두워지며 소용돌이) · `t4_swallow_in`(+`_zoom`, 빨려 든 뒤 꿀꺽 고리·하트). 콘솔 오류 0. 끈 뒤 프로필 되돌리고 다시 읽어 같음 확인. 잠금 지움.
- **남은 것 / 볼 것:** ① 물기 거리 150·간격 .085·둘레 95 손맛. ② 이빨 턱 크기(적 키 × 1.15, 50~130px)가 작은 적은 다 가림 — 줄일지 사람 눈으로. ③ 삼키기 '+1' 글자는 `view.Text` 로 그려 캡처(카메라만 찍음)엔 안 보임. ④ 소리: 물기 전용 '콱' 소리 없음(`hit` 이벤트를 씀). ⑤ 큰 숟가락은 시간만 줄여 효과가 작음(.16초 → .13초) — 밸런스 때 거리도 늘릴지.

## 28차-lust (2026-12-01) — 색욕 '매혹 반역' 세트 4단계 + 사랑의 행렬 + 아이템 20개 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` 색욕 표·'사랑의 행렬'·'색욕 (정함)'. 바꾼 파일: `Sim/Sin/Lust.cs`, `View/Sin/Lust.cs`, 새 `Tests/SinLustTests.cs`. `CombatTests.SinEffectsApply` 에는 색욕 줄이 없어 안 고침. 공유 파일·적 AI·데이터(씬)는 안 건드림(단계 표·조각 20개는 28-frame 값 그대로).

- **세트(옛 끌어오기·매혹·`OnProc` 지움, `c.On` 기준):** 당기기로 맞힌 적(`OnPullHit`)이 `values[0]`(20/25/30/35%) 확률로 `values[1]`(3/3.5/4/5초) 매혹. 매혹된 적은 주인공 대신 가까운 다른 적(650 안)에게 그 적 이동 속도 × 1.35(최소 60)로 달려가, 닿으면 .2초 겨눔 → **`hits`(1/2/2/3)타를 .13초 간격** → .55초 쉼 → 다시. 한 타 = 그 적 원래 공격(`e.damage`) × **.5**(정한 몫). 칠 적이 없으면 주인공 곁(80px)에서 기다림. 끝나면 다시 적(.5초 쉼 뒤 평소 AI).
  - **적 AI 를 안 고친 방법:** 매혹된 동안 `Lust.Update` 가 매 프레임 그 적을 `action = Rest`, `timer ≥ 1` 로 붙잡음 → 공용 `UpdateEnemy` 는 Rest 동안 움직이지도 치지도 않음(타이머만 줄어듦). 이동·공격은 이 파일이 대신. 잠·기절(`sleepTime`·`stunTime`) 중엔 대신하지도 않음(다른 죄종 기절 존중). 공용 `e.charmTime` 은 남은 매혹 시간으로 맞춰만 둠. **보스는 매혹 안 됨**, 정예는 특성으로만(붉은 입술 단추 · 사랑의 노예).
  - 6개부터(`values[2]`): 풀릴 때 하트 4개가 220 안의 가까운 적 4명에게 포물선으로 날아가 닿으면 매혹(**하트 매혹은 시간 절반, 그 적이 풀릴 때는 다시 안 터짐** = 끝없는 사슬 막음. 적이 모자라면 남은 하트는 허공에서 터짐).
  - **8개 사랑의 행렬:** 매혹된 적이 `values[3]`(3)명 이상이면 중심 둘레 각도 순서로 고리. 고리 줄 위(반지름 + 12)를 지나는 적은 .25초마다 1타(실 피해 × .4). 매혹된 적이 죽으면(`OnKill`) 그 자리 둘레에서 하트 폭죽 `values[4]`(5)번 .12초 간격(반경 85, 한 번 = 그 적 공격 × .5). 고리·폭죽·하트·실은 매혹된 적(내 편)은 안 침.
  - **손맛:** 타마다 휘두름 + 맞은 적 밀림·번쩍, 흔들림 `stickShake × (.35 + .1×단계 + .12×번째, 최대 1.4)`, 여러 타면 마지막 타에만 짧은 멈춤 `stickFreeze × (.25 + .1×단계)`(.15초에 한 번), `hit` 소리 이벤트(마지막 타 2겹). 폭죽은 첫 번째만 멈춤 `.6 × stickFreeze`, 흔들림 `.6 + .12×번째`.
- **특성만 있을 때(정한 것):** 당기기 매혹 확률 = 세트 값(없으면 0) + 분홍 리본, 매혹 시간·타수는 **1단계 값(3초 · 1타)**. 매혹을 '주는' 특성(분홍 리본 5% · 춤추는 무용 신 · 사랑의 화살 · 꽃가루 바람)은 세트 없이 동작하고, '바꾸는' 특성은 거기에 붙음. 하트 터짐·사랑의 행렬은 세트가 켜져야. 하트 폭죽 특성은 세트 없이도 3번.
- **아이템 20개:** 분홍 리본(+5%p, 더함) · 향수병 단추(+.5초) · 입맞춤 자수(매혹된 적 공격 +20%) · 하트 핀(매혹된 적이 받는 당기기·매혹 타 +15%) · 장미 꽃잎(풀리면 2초 40% 둔화, 공용 `slow`) · 연서 실밥(매혹된 적 처치 체력 +1) · 붉은 입술 단추(정예 확률 × .5) · 레이스 끈(달려가는 속도 +30%) · 춤추는 무용 신(대쉬 중 30px 안 적 30%, 대쉬 한 번에 한 적 한 번) · 사랑의 화살(결박 당기기 매혹 확정) · 질투 유발(매혹된 적에게 맞은 적이 2.5초 그 적을 쫓아가 1타, 이 쫓기도 AI 를 같은 방식으로 붙잡음) · 하트 폭죽(죽으면 3번, 8개 폭죽과 더해짐) · 유혹의 노래(매혹 2명 이상이면 당기기 +15%) · 붉은 실 반지(주인공 → 매혹된 적 실, 지나는 적 .35초마다 실 피해 × .3) · 얽힌 연인의 실(매혹된 첫 두 적, 한쪽이 새로 받은 피해의 50% 를 다른 쪽도) · 치명적 매력(풀릴 때 남은 체력 15%) · 무도회 가면(매혹 3명 이상이면 확률 ×2) · 꽃가루 바람(풀릴 때 140 안 적에게 하트 표식 8초, 다음 당기기 매혹 확정) · **사랑의 노예**(라운드에서 처음 매혹한 정예가 라운드 끝까지 매혹. **해석:** 붉은 입술 단추가 없어도 노예를 얻기 전까지는 정예를 확률 절반으로 매혹 가능, 얻은 뒤엔 안 됨) · 여왕의 키스(확률 ×2, 매혹된 적이 칠 때마다 다른 적(없으면 같은 적)에게 하트 투사체 1발 같은 피해).
- **그림(`View/Sin/Lust.cs`, 새 그림 파일 없음):** 매혹된 적 = 적 파츠(`EnemyView.Snapshot`)를 분홍으로 1.12배·1.24배(가산 빛) 몸 뒤 바닥 층에 그려 윤곽 + 발밑 분홍 빛 + 머리 위 뛰는 하트(기존 `heartSprite` 를 분홍으로) + 남은 시간 고리(노예는 금테). 이펙트 tag: `charm`(튀어 오르는 큰 하트 + 고리 + 가루), `swing`(분홍 반원 칼날 3겹, 번째마다 크고 좌우 번갈아, 질투 쫓기는 검붉게), `smack`, `release`(하트가 갈라져 떨어짐), `heartBurst`, 날아가는 하트(꼬리·그림자), `heartPop`, `fireworkCall`(솟는 빛줄기), `firework`(하트 8개가 사방으로, 번째마다 크게), 행렬 고리(굵은 분홍 줄 + 줄 따라 도는 하트 + 발밑 빛), `ringHit`, 붉은 실 반지(늘어진 붉은 실 + 가운데 하트 매듭) · `snip`, 얽힌 연인(꼬인 두 가닥) · `lovers`, 질투로 쫓는 적 머리 위 검붉은 하트, 꽃가루 표식 옅은 하트.
- **테스트:** `SinLustTests` 13개(단계별 확률·시간·타수 데이터, 확률 굴림·보스 제외, 단계 타수 × 5 피해·주인공 안 침, 달려가 치고 풀림, 6개 하트 4명·절반 시간·사슬 없음, 8개 고리 여러 번, 폭죽 5번/6개엔 없음/특성만 3번, 특성만(리본·향수병·여왕·입술·화살), 피해 특성(입맞춤·하트 핀·유혹의 노래), 풀림 특성(치명적 매력·장미·꽃가루), 사랑의 노예, 질투 유발·여왕의 키스, 얽힌 연인·붉은 실). **전체 EditMode 175개 중 174 통과** — 실패 1개는 `SinPrideTests.StarsPerTierHitOtherEnemies`(교만 세션 작업 중, 색욕과 무관).
- **플레이 캡처(`Temp/Shots/`):** 플레이 → `execute_code` 로 `StartRun`, 컨트롤러 `paused` = true, `devGod/devFreeze`, `GearStats` 를 색욕 N 단계로, 적을 리플렉션 `SpawnEnemy` → 당기기(`Combat.LustForceChance = 1`, 플레이 중만, 끝나고 -1) 또는 `LustCharm` → `Combat.Update` 를 손으로 → `arena.Render` → `worldCamera` 를 RenderTexture 로. `lust28_t1.png`(2개, 1타 휘두름 7) · `t2`(4개, 2타째) · `t3_hearts`(6개, 풀리며 하트 4개가 날아감) · `t3_charmed`(둘레 4명 하트 매혹) · `t4_ring`(8개, 매혹 4명 고리 + 붉은 실 반지) · `t4_firework`(매혹된 적 처치 → 폭죽, 화면 오른쪽 끝). 콘솔 오류 0. 프로필 `Temp/profile_backup_lust28.json` 으로 되돌리고 같음 확인. 잠금 풀어 둠.
- **남은 것 / 볼 것:** ① 수치는 모두 제안값(매혹 타 .5 몫, 달려가는 속도 1.35배, 고리 .4·실 .3 × 실 피해, 하트 매혹 절반) — 밸런스 단계. ② 윤곽은 파츠를 키워 몸 뒤에 그린 것이라 팔다리 끝이 가늘면 분홍이 얇게 보임(셰이더 윤곽은 아님). ③ 매혹 전용 소리 없음(기존 `hit` 이벤트만). ④ 세트 창 문구는 데이터 그대로 맞음(확률·시간·타수, 6개 하트, 8개 행렬).

## 28차-greed (2026-12-01) — 탐욕 '금화 투척' 세트 4단계 + 금화 비 + 아이템 20개 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` 탐욕 표·'금화 비'·'탐욕 (정함)'. 고친 파일: `Sim/Sin/Greed.cs`, `View/Sin/Greed.cs`, 새 `Tests/SinGreedTests.cs`, `CombatTests.SinEffectsApply` 의 탐욕 줄. 공유 파일·데이터(씬)는 안 건드림.

- **세트:** 옛 저당·저당 금화 지움. `OnThrow` 에서 보유 금화 × `values[1]` 개(소수 몫은 확률, `values[4]` 상한)를 주인공 손에서 엇갈려(.035초) 부채꼴로 쏨. 동전 = `Combat.GreedState.coins`(등반 상태) 안의 투사체: 살짝 포물선(높이 ≤ 80px, 옆으로 조금 부풂)으로 가장 가까운 적을 따라가 맞고, `hits` 만큼 300 안의 다른 적에게 튕김(튕김은 더 낮고 빠름). 피해 = `values[2]` + 금화 × `values[3]`, 속성 피해 숫자(`DamageEnemy`, 탐욕 글꼴). 금화는 안 씀. 금화 획득 = `GoldScale` 1 + `values[0]`.
- **금화 비(8개):** 동전이 맞힐 때마다 셈 +1, `values[5]`(30)마다 `values[6]`(12)개가 하늘에서 가까운 적 자리(반경 62)로 .065초씩 엇갈려 떨어져 둘레 적을 1타씩. 금화 비 동전은 셈에서 뺌(끝없이 이어지지 않게).
- **손맛:** 맞을 때 적 번쩍임·작은 밀림, 흔들림 `stickShake × (.45 + .12×단계 + .08×그 프레임 맞힌 수, 최대 1.6)`, 작은 멈춤 `stickFreeze × (.35 + .15×단계)` 을 .15초에 한 번만(2단계부터, 또는 한 프레임 3개 이상). 동전 크기 19 + 2.2×단계 px.
- **아이템 20개:** 구리 동전 지갑(던질 때 +1, 상한 뒤에 더함) · 무게 추(피해 +15%) · 깎은 금화(공용 저주 칸으로 1초 받는 피해 +10%, 모든 피해에 적용) · 금박 바늘귀(실 치명타 확률 × 0.5, 치명타 배율 같음, 숫자 치명타 글꼴) · 동전 꿰미(금화 50마다 +5%, 상한 없음) · 날 선 테두리(맞힌 뒤 곧게 꿰뚫고 240 안의 1명 더, 그 뒤 남은 타수만큼 튕김) · 행운 동전(던질 때 5% 확률 ×2) · 놋쇠 단추(정예·보스 +20%) · 금실 바늘(바늘 박힌 적을 먼저 노림, 튕김도) · 동전 매듭(당기기로 맞힌 적마다 그 적에게 +1) · 금박 결박(결박 당기기 때 금화 × 5%, 소수 확률, **한 번에 40개 상한**: 화면이 넘치지 않게) · 튀는 동전(타수가 다 됐을 때 30% 로 한 번 더, 이어질 수 있음) · 금화 소나기(대쉬 때 둘레 4개) · 황금 후광(동전으로 쓰러진 적 금화를 (배-1)만큼 더 떨굼) · 금 화살촉(모든 던진 동전이 곧게 날아 벽까지 끝없이 꿰뚫음, 튕김 없음, 그 동전만 -30%) · 회전하는 금화(3개가 반지름 78 로 돎, 닿은 적을 .45초마다 1타, 금화 비 셈에 들어감) · 자석 금괴(떨어진 동전이 .5초 뒤 가까운 적에게 한 번 다시, 1타) · 탐욕의 실(욕망 50% 이상 +40%) · 마이다스(동전으로 쓰러진 적이 .32초 금 조각상 → 터지며 동전 8개, 보스 제외) · 끝없는 금고(**'금화 상한 없음' = 던질 때 동전 상한 없앰**으로 해석, 금화 200마다 +1, 관통 +1). 피해 % 특성은 더해서 한 번에 곱함.
- **정한 것 — 특성 조각만 달았을 때:** 동전을 **만드는** 특성(지갑·매듭·금박 결박·소나기·회전·마이다스·금고 +1)은 세트가 없어도 **1단계 동전**(2 + 금화 × 2%, 1타)으로 동작. 동전을 **바꾸는** 특성(피해·치명·관통·튕김·노림·자석 …)은 그렇게 나온 동전에 붙고, 동전이 없으면 하는 일 없음. 세트 동전·금화 획득·금화 비는 세트가 켜져야.
- **그리기:** 드롭 금화 아이콘(`goldIcon`)을 가로로 줄였다 늘려 회전, 금빛 빛무리, 지나온 7점 꼬리 + 끝 반짝이, 정면일 때 별 반짝. 이펙트 tag: `ting`(별 + 고리 + 금가루, 치명/금화 비는 크게), `bounce`(점선 궤적), `rainCall`(하늘 금빛), 떨어질 자리 고리, `rainLand`(바닥 고리 + 금가루), `halo`, `statue`/`shatter`(마이다스), `magnet`. 새 그림(Codex/Blender)은 안 씀. 소리 이벤트는 안 냄(기존 소리표에 동전 소리가 없음 → 남은 것).
- **테스트:** `SinGreedTests` 11개(단계별 동전 2/3/4/5개·상한 8/10/12/16·피해 4/6/8/10·튕김 1/2/3타·금화 비 1+12타·6개엔 없음·금화 획득·특성만으로 지갑·피해 특성·관통/화살촉·후광/마이다스·회전) + `SinEffectsApply` 탐욕 줄(던지면 동전이 날아가 침, 금화 그대로). 17개(그리기 · 뼈대 포함) 통과. 전체 EditMode 132개 중 128 통과 — 실패 4개는 분노·나태(`SinWrathTests` 2, `SinSlothTests.LongNapBubble`, `CombatTests.SetAddsElementalDamageAndStatus` 화상)로 그 세션 작업 중인 것, 탐욕과 무관.
- **플레이 확인:** 플레이 → `execute_code` 로 `StartRun`, `devGod/devFreeze`, `GearStats` 를 탐욕 N 단계로 직접 넣고 금화 400, 적 5~6마리를 줄지어 둔 뒤 `Combat.Update(shoot)` → 12~20프레임 진행 + `arena.Render` → `worldCamera` 를 RenderTexture 로 찍음(HUD 없음. `Capture Game View` 는 에디터가 포커스를 잃으면 늦게 찍혀 동전이 다 떨어진 뒤가 나와서). `Temp/Shots/greed28_t1.png`(8개, 10피해) · `t2`(10개, 15, 튕김 궤적) · `t3`(12개, 20) · `t4`(16개, 25) · `t4_rain`(금화 비 2번, 하늘에서 떨어지는 동전 24개). 콘솔 오류 0. 프로필 `Temp/profile_backup_greed28.json` 에서 되돌리고 다시 읽어 같음 확인. 잠금 풀어 둠.
- **남은 것:** 동전 소리(맞힘 '팅', 금화 비) · 밸런스(금화 400 에서 8개 단계 동전 16 × 25 × 3타 = 던질 때 최대 1200 — 3단계 밸런스 때 봄) · 세트 창 문구는 데이터 그대로 맞음(던질 때 상한·타수 표시).

## 28차-pride (2026-12-01) — 교만 '왕관 착용' 세트 4단계 + 대관식 + 아이템 20개 — 완료(커밋 전)

> 설계: `기획서/20261130_세트·아이템 재구성 설계.md` '교만: 왕관 착용'·'교만 (정함)'. 바꾼 파일: `Sim/Sin/Pride.cs`, `View/Sin/Pride.cs`, 새 `Tests/SinPrideTests.cs`, `CombatTests.SinEffectsApply` 끝에 교만 줄(왕관을 쓰고 당기기 배율이 오름). 공유 쪽은 조율 세션이 `ArenaRenderer.prideCrown` 필드를 넣어 줌 → 값은 MCP 로 씬 Arena 에 `Assets/sprites/pride_crown.png`(씬 저장). 단계 표·조각 20개 데이터는 28-frame 값 그대로.

- **세트(옛 '강적 피해' `PullScale`/`ProcScale` 지움):** 왕관 주기는 `Update` + `c.RunState<PrideState>()` 타이머. 라운드 시작 3초 뒤 첫 왕관(간격이 더 짧으면 간격), 그 뒤 **간격은 왕관이 벗겨진 때부터** 셈(정한 것: 8개 간격 8초 · 지속 8초 + 대관식 연장이 겹쳐 늘 쓰고 있지 않게).
  - 쓴 동안: 당기기 피해 ×(1 + values[2]) (`PullScale`), 이동 ×(1 + values[3]) (`MoveScale`), 받는 피해 ×(1 − values[4]) (`TakenScale`, 하한 .2).
  - **금빛 별:** 쓴 동안 바늘이 적에게 박힐 때(`OnStick`, '바늘이 맞힐 때'로 해석) 그 적 자리에서 별 `hits`(1/2/3/3)개가 .05초씩 엇갈려 둘레 320 안 **다른 적부터 가까운 순**으로, 모자라면 같은 적으로 포물선(높이 24~90, .16~.38초)을 그리며 날아가 1타. 한 타 = 실 피해 × 60% × 자만 (교만 글꼴 숫자). 노리던 적이 먼저 쓰러지면 가까운 다른 적으로, 없으면 반짝이며 사라짐.
  - **자만:** 쓴 동안 처치(어떤 처치든) +1 → 교만 피해(당기기 배율 · 별) +values[5](1%)씩, 왕관 없을 때도, 라운드 시작에 비움. **'모든 피해'는 교만이 맡은 피해(당기기 · 별)만** — 다른 죄종의 `DamageEnemy`(화상 · 동전 …)에는 안 붙음(공용 진입점이 없음).
  - **8개 대관식:** 쓰는 순간 반경 190 금빛 충격파, 안의 적 `e.stunTime` = values[6](1초, 보스 ×.3) + 밀쳐냄(`e.yank` 가감속 .28초, 가까울수록 멀리 최대 120, 보스는 안 밀림). 쓴 동안 처치마다 왕관 +values[7](.5초), 이번 왕관 합 values[8](4초)까지.
  - 손맛: 별이 맞은 프레임 흔들림 `stickShake × (.4 + .1×단계 + .07×맞은 수, 최대 1.5)`, 작은 멈춤 `stickFreeze × (.3 + .15×단계)` .15초에 한 번(2단계부터 또는 3개 이상). 왕관 쓸 때 `stickShake × (.6 + .15×단계)`, 대관식은 ×1.6 + 멈춤 `stickFreeze × 1.2`. 단계가 오를수록 별 수(1→3)·별 크기(15 + 2.5×단계)·왕관 둘레 반짝이 수·왕관 빛이 늘어남.
- **특성만 있을 때(정한 것):** 교만 특성을 하나라도 달면 왕관이 **1단계 간격·지속(12초/5초)**으로 돌지만, 세트 효과(피해 · 이동 · 받는 피해 · 바늘 별 · 자만)는 세트가 켜져야. '왕관 쓴 동안' 특성은 그 왕관에 붙고, 별을 **만드는** 특성(대관식 바늘 · 금빛 행차 · 군림하는 손 · 거울의 방 · 폭군의 홀)은 세트 없이도 별을 냄(별 피해는 같은 식). 영광의 망토는 자만이 세트에서만 쌓여서 특성만으로는 할 일 없음.
- **아이템 20개:** 광낸 단추(쓴 동안 당기기 +10%) · 왕관 핀(지속 +.5초) · 거울 줄자(쓴 동안 치명 +10%, `CritBonus`) · 금테 골무(쓸 때 2초 이동 +20%) · 높은 깃(쓴 동안 받는 피해 −10%) · 은 단추(별 피해 +20%) · 자랑 실밥(간격 −.5초) · 깃털 펜(쓴 동안 얻는 경험치 +30% — `XpScale` 이 줍는 순간 불려서 '쓴 동안 줍는 경험치'로 해석) · 왕좌의 계단(지속 +1초) · 대관식 바늘(쓴 동안 결박 당기기 → 결박된 적 자리에서 별 5개) · 쓰러진 왕좌(벗겨질 때 반경 170 기절 1초) · 금빛 행차(쓴 동안 대쉬로 지나친 적마다 별 3개, 대쉬 한 번에 적마다 한 번) · 군림하는 손(쓴 동안 바늘이 맞힐 때 가장 가까운 다른 적에게 별 1) · 계승의 문장(간격 −1초, 간격 하한 3초) · 높은 굽 골무(쓴 동안 체력 가득이면 당기기·별 ×2) · 왕좌의 바늘(쓴 동안 치명 +30%) · 두 개의 왕관(벗겨지면 작은 왕관 3초, 세기 50% = 배율·이동·받는 피해·별 수 절반(올림)) · 거울의 방(쓴 동안 10번 맞히면 화면의 모든 적에게 별 하나씩, 왕관마다 셈 새로) · 폭군의 홀(쓰는 순간 화면의 모든 적 기절 1초(보스 .3) + 별 비 = 적마다 2개, 최대 16개가 하늘에서) · 영광의 망토(자만이 같은 층 동안 라운드가 바뀌어도 남음).
- **그림(`View/Sin/Pride.cs`):** 왕관 = Codex 한 장(`tools/codex_prompts/pride_crown28.txt`, 참고 `item_pride_2`, 원본 `art_src/raw/pride_crown28.png` → 초록 빼고 256×188 `Assets/sprites/pride_crown.png`, Sprite). `v.heroHead − (0, 40 × heroSize)`, 폭 38 × heroSize, `Layer.Effects`, 보는 쪽으로 살짝 기울고 숨쉬듯 들썩. 쓰는 순간 70px 위에서 .22초 내려앉아 출렁 → 흰 별 번쩍 + 위에서 금빛 기둥 · 발밑 고리 · 금가루, 쓴 동안 맥동하는 금빛(단계마다 조금 밝게) · 둘레 반짝이(단계 + 1개), 머리 위 후광 고리 모양 원호 = 남은 시간(어두운 바탕 고리 위 금색이 시계 방향으로 줄어듦, 1.5초 남으면 깜빡), 벗겨지면 .45초 동안 떠오르며 기울고 흐려짐 + 금가루. 작은 왕관은 72% 크기. 별 = 빛무리 + 겹친 네 갈래 반짝(돎) + 흰 심 + 8점 꼬리 + 바닥 그림자, 맞으면 `twinkle`(큰 반짝 · 고리 · 금가루). 대관식 `shock`(두 겹 고리 + 빛살 12개 + 머리 위 큰 번쩍), 기절한 적 머리 위 도는 금별 셋, `scepter`(화면 금빛), `fall`(어두운 금 고리), `mirror`, `vanity`("자만 +1" 글자), `extend`("+0.5초"). `prideCrown` 이 비면 왕관 핀 아이콘(`item_pride_2`)으로 대신 그림. 자만 "+N%" 는 왕관 옆 작은 글자(월드 글자라 world camera 캡처에는 안 나옴).
- **테스트:** `SinPrideTests` 8개(단계별 간격·지속·첫 왕관 3초, 쓴 동안만 배율·이동·받는 피해, 별 1/2/3/3개가 다른 적부터·피해 · 혼자면 같은 적, 왕관 없으면 별 없음, 자만 +1%·라운드에 비움·영광의 망토, 대관식 기절·밀침·+4초 상한·6개엔 없음, 특성만으로 왕관·광낸 단추·군림하는 손·간격 특성, 두 개의 왕관·폭군의 홀·쓰러진 왕좌·높은 굽 골무) + `SinEffectsApply` 교만 줄. **EditMode 전체 175개 통과**(14:13).
- **플레이 캡처(`Temp/Shots/`):** 플레이 → `StartRun` → `paused` = true → 교만 N 단계 `GearStats`, `devGod/devFreeze`, 스토커 6마리 → `PrideCrownNow` → 30프레임 뒤 던져서 21프레임 → `arena.Render` → world camera 를 RenderTexture 로. `pride28_t1.png`(별 1) · `t2`(별 2) · `t3`(별 3) · `t4_shock.png`(8개 대관식 충격파 + 금빛 기둥 + 기절 별) · `t4.png`, 모음 `pride28_sheet.png`. 콘솔 오류 0. 프로필 `Temp/profile_backup_pride28.json` 에서 되돌리고 다시 읽어 같음 확인. 잠금 지움.
- **남은 것 / 볼 것:** ① 소리 없음(왕관 쓰기 · 별 맞힘 · 충격파 — 소리표에 맞는 것이 없음). ② 남은 시간 원호가 천사 후광처럼 보일 수 있음 — 사용자 취향 확인. ③ 밸런스(별 = 실 피해 60%, 왕관 업타임 1단계 29% → 8개 50%+, 첫 왕관 3초, 자만 상한 없음). ④ 세트 창 문구는 데이터 그대로 맞음(간격·지속·피해·버프·별 타수, ★ 대관식).

## 28차-icons (2026-12-01) — 죄종 아이템 140개·새 증강 4개 아이콘 — 완료(커밋 6af022b, origin/main)

> 세션: 조율 세션이 띄운 아이콘 세션(28차 남은 순서 3번 중 아이콘). 사용자 확인: 분노 시험 → "이대로 진행", 톤 보정 요청("AI 티가 너무 남, 비네트·질감·입자, 색감 톤 보정") → 보정본 확인 → "이대로 연결".

- **흐름:** `python tools/make_icons28_prompts.py`(프롬프트 + `tools/data/icons28_plan.json` = 조각 번호 → 아이콘 이름) → `sh tools/codex_prompts/run_28icons.sh <죄종|aug>...`(Codex 경로 `%LOCALAPPDATA%/OpenAI/Codex/bin/5449c1f0f26f1f98/codex.exe` — 22차 스크립트의 `31fb36cf…` 경로는 이제 없음) → `python tools/bake_icons28.py [죄종|aug]`(자르기 → `art_src/icons28_cut/` → 톤 보정 → `Assets/sprites/`, 확인 그림 `Temp/Shots/icons28_sheet_<죄종|aug>.png`).
- **시트로 아낌:** 죄종마다 Codex 한 번(1536×1024 한 장에 15칸 5×3, 탐욕은 18칸 6×3) + 증강 한 장(4칸) = **Codex 8번**. 참고 그림은 22차 `sin_icons_a~d`(죄종 아이콘), 증강은 `stat_icons`. 시기는 자홍 키, 나머지 초록 키. 자르기는 큰 덩어리를 줄·칸 순서로 읽고 작은 덩어리(연기·불티)는 가까운 큰 덩어리에 붙임; 줄 수가 격자와 다르면(탐욕: 동전 후광·튀는 선이 따로 떨어짐) 고른 칸 나누기로 자름. 저장은 22차 아이콘과 같이 긴 변 256 + 6px 여백(칸이 작아 작으면 256 으로 키움).
- **옛 아이콘 재사용:** 22차 `item_<죄종>_1~5` 35장 가운데 이름이 맞는 32장은 그림을 그대로 씀(`KEEP`: 분노 0~4, 나태 5·6·7(추)·64(베개 솜)·74(잠든 실패), 시기 10·11·12·13·83, 탐욕 99(단추)·107(탐욕의 실), 식탐 20·109·22·115·23, 색욕 25·26·124·27·28, 교만 30·31·139·33·150). 나머지 108개(분노·나태·시기·식탐·색욕·교만 15 + 탐욕 18)는 새로 그림.
- **톤 보정(`tools/grade_icons28.py`, 사용자 요청):** 채도 −28%, 하이라이트 눌러 번들거림 줄임, 그늘 = 자줏빛 먹(#3A2C42 쪽)·밝은 곳 = 바랜 종이색, 전체 .9배, 모양 기준 안쪽 비네트(가운데 → 가장자리 −32%) + 실루엣 가장자리 안쪽 그늘, 종이 결(노이즈 2단 + 가로 섬유) · 얼룩 · 고운 입자. 검은 외곽선과 알파는 그대로, 이름이 시드라 다시 구워도 같음. **KEEP 32장도 같은 보정을 한 사본**으로 만들어 140개 모두 `item28_<죄종>_<조각 번호>.png`(옛 `item_<죄종>_1~5` 파일은 안 건드림 — 신화 도안·다른 곳이 안 쓰는지는 안 봄). 증강 `aug28_<id>.png`. 세기를 바꾸려면 `grade()` 값을 고치고 `bake_icons28.py` 만 다시(Codex 다시 안 부름).
- **연결(MCP, 씬 저장):** `execute_code` 로 `gear.pieces[i].icon` = `item28_<set>_<i>`(0~34, 49~153 = 140개, 35~48 신화 도안은 그대로), `augments` recharge·multishot·threadWidth·entryDesire = `aug28_<id>` → `SetDirty` + `SaveScene`. 씬 차이는 `icon:` 줄 144개뿐. 옛 값 백업 `Temp/icons28_icon_backup.txt`. 죄종 조각 아이콘 140개 모두 서로 다름 확인.
- **캡처(`Temp/Shots/`):** `icons28_all.png`(144개 모음, 죄종마다 등급 순), `icons28_grade_before_after.png`, 플레이: `icons28_box.png`(재봉 상자 — 7죄종 레전더리 6개를 판에 놓고 목록), `icons28_cards.png`(쉬어가기 탑 아이템 카드: 화난 매듭·금박 결박·거울의 방·불사조 깃털), `icons28_aug_cards.png`(증강 카드: 바늘 갈래·실 굵기·입장 욕망). 콘솔 오류 0. 프로필 `Temp/profile_backup_icons28.json` 으로 되돌리고 같음 확인. 잠금 지움.
- **⚠ 주의 — `TOD/Setup/1. Texture Imports` 메뉴를 돌리면 안 됨:** 이 메뉴가 `Assets/sprites`·`Assets/Art` 전체 규칙을 다시 적용해 나중 세션들이 따로 맞춘 설정을 되돌림(이번에 .meta 약 400개: `Art/Fate/*` 프레임 Sprite·밉맵·필터, `boss7_*`·`enemy_*` 파츠 피벗 `alignment 9 → 0`, `latin/*` 최대 크기·압축, `portraits`·`potion_*`·`pride_crown` 등). 새 아이콘만 가져올 때는 `refresh_unity` 로 충분했음(기본 Sprite 설정). **되돌림 완료(사용자 "되돌려"):** 추적 .meta 491개를 `git checkout` 으로 되돌리고 `refresh_unity`(force) → 에디터 설정도 되돌아감 확인(`boss7_envy_head` alignment 9·피벗 (133.5, 0), `Art/Fate` Default·밉맵 없음, `latin_A` 최대 256), 아이콘 연결은 그대로, 콘솔 오류 0. 새 `item28_*`·`aug28_*` .meta 는 추적 안 된 새 파일이라 영향 없음.
- **남은 것:** 밸런스(3단계 나머지). 교만 '자랑 실밥'(143)은 실밥 대신 가위로, 나태 '하품 실밥'(65)은 하품하는 가위로 그려짐 — 마음에 안 들면 `NEW` 묘사를 고쳐 그 죄종 시트만 다시(그 죄종 15칸 한 번).

## 27차 (2026-11-30) — 남은 확인 항목 정리 — 완료(커밋 전)

- **MCP 다시 붙이기:** 에디터의 Start Server 가 서버를 못 띄움(8080 안 열림, `server-launch-8080.log` 는 11-27 에서 멈춤, 이 PC 사용자 이름은 `user` 라 HANDOFF 의 `MinSung` 경로 uvx 가 없음). `C:\Users\user\.local\bin\uvx.exe --from "mcpforunityserver==10.3.0" mcp-for-unity --transport http --http-url http://127.0.0.1:8080 --project-scoped-tools` 를 Claude 셸 백그라운드로 띄우고, 사용자가 MCP for Unity 창에서 Connect → 붙음. Claude 세션이 끝나면 이 서버도 꺼짐.
- [x] **발밑 털실 칸 25칸 (25차 3부 남은 것):** 줄 폭 120px 고정 + 칸마다 테두리 3px·간격 3px 라 25칸이면 칸 안쪽이 0 이 됐음. → `Main.uss` `.yarn-foot .yarn-pips` 를 `min-width: 120px`, `.yarn-foot .yarn-pip` 에 `min-width: 7px; flex-shrink: 0`. 칸이 적으면 예전처럼 120px 을 나눠 채우고, 25칸이면 약 250px 로 넓어짐. 확인 `Temp/Shots/check27_yarn25_zoom.png`(25칸 꽉 참), `check27_yarn6.png`(기본 6칸 중 3칸).
- [x] **미니맵 보스 고리 (25차 3부 남은 것):** 1층 보스 라운드에서 빨간 고리로 보임 `Temp/Shots/check27_boss_yarn25.png`.
- [x] **26차 대화창 21:9·4:3:** `check27_talk_16x9.png`, `check27_talk_21x9.png`(2560x1080), `check27_talk_4x3.png`(1440x1080). 셋 다 얼굴·이름표·상자가 제자리이고 잘림 없음. 21:9 에서는 상자가 화면 폭을 따라 아주 길어져 한 줄 대사가 왼쪽에 몰림(원하면 `Talk.uss` 상자에 max-width).
- HANDOFF: 26차·25차 3부·25차 2부 제목을 커밋 번호로, 23차-fate-8s 를 '중단'으로.
- 프로필은 `Temp/profile_backup_check27.json` 에서 되돌림(확인 중 보스에게 한 번 죽음). 게임 뷰 크기는 Free Aspect(0번)로 돌려 둠.
- 남은 것(사람 손맛): 대화창 글자 속도, 대시 칸 터짐 속도, 교만·시기 cap .9, 식탐 허기 속도·색욕 시야.
- [x] **대화창 다듬기 (사용자 스크린샷: "캐릭터가 대화창보다 앞으로, 이름은 얼굴 바로 왼쪽에, 'E 닫기' 말고 박스 있는 '종료하기'", "주인공 좀 더 왼쪽"):**
  - `Main.uxml` dialog-talk 순서를 상자 → 이름표 → 주인공 얼굴 → NPC 얼굴로(나중 것이 앞). `Talk.uss`: 얼굴 520px, `bottom: -20px`(흉상 아래 잘린 선은 화면 밖), 주인공 `left: 10px`, NPC `right: 100px`. 글자는 두 얼굴 사이만(상자 padding 70 380 50 300).
  - 이름표: `GameUI.Talk.cs PlaceTalkTag` 가 매 프레임 이름표 오른쪽 끝을 NPC 얼굴의 **보이는** 왼쪽 끝(이름표 높이 띠에서, 스프라이트 Tight 메시 외곽선으로 잼, 그림별 캐시)에 붙임. 얼굴마다 옆 여백이 달라서(수녀·유령은 약 100px 안쪽) 고정값이 아님. 데이터 `talk.tagOverlap` 40(이름표가 얼굴 밑으로 파고드는 폭, 처음 18 → 가장자리를 녹인 얼굴에서 틈이 보여 40).
  - 안내 글자 `talk-hint` → 종이 단추 `talk-end`(Main.uss Button + `.primary`, 작게). 글자 = 데이터 `talk.nextHint` "종료하기"(MCP, 씬 저장). 누르면 `GameController.EndTalk` = 찍히는 중이어도 바로 끝내고 이어서 할 일(상인 상점, 모이라 카드)도 함. 상자를 눌러도 단추 위면 무시(두 번 넘기기 방지). E 는 그대로(다 찍기 → 닫기). `TalkConfig.skipHint` 지움(안 씀).
  - 확인 `Temp/Shots/talk27_rat.png`(쥐, 주인공 왼쪽으로 민 뒤), `talk27_nun.png`(수녀, 이름표가 두건에 붙음). 단추 클릭 → 닫힘, 찍는 중 EndTalk → 닫힘 + after 실행. EditMode 92개 통과. 프로필 `Temp/profile_backup_talk27.json` 과 같음.
  - 주의: 플레이 중 `refresh_unity` 로 도메인 리로드가 일어나면 GameController 상태가 날아가 재봉실 화면이 파편 0 으로 보임(저장된 프로필은 멀쩡). 플레이를 껐다 켜면 됨.
  - 남은 것: 21:9 에서 글자 칸이 아주 넓음(그대로 둠). 한국어 줄바꿈이 낱자 단위라 낱말 중간에서 끊길 수 있음("단추를 모아 / 둘게").
- [x] **재봉실 아래 안내 줄 뺌 (사용자 "이거 제거"):** 'WASD 걷기 · Space 대시 · E 살펴보기 · V 재봉 상자 · Enter 바로 등반' 종이 띠와 '◇ 최고 기록' 줄. `Main.uxml` `hub-bottom`(hub-hint, best-record), `Hub.uss` `.hub-bottom/.hub-hint/.hub-record`, 코드의 `Text(root, "hub-hint"/"best-record")` 와 `hubRoomHint` 지움. 데이터 `hub.hint`, `HubRoom.hint`, `ui.bestRecord/bestNone` 은 씬에 남아 있지만 이제 안 씀. 확인 `Temp/Shots/hub27_nobottom.png`.
- [x] **대화창 얼굴이 사각형으로 잘려 보임 (사용자 스크린샷, 상인):** ChatGPT 원본(1254²) 자체가 그림 끝에서 잘려 있었음(상인 왼쪽·위, 모이라·수녀 양옆·위, 쥐 오른쪽, 주인공 위). `tools/bake_portraits.py soften_cut_edges`: 끝 3px 띠에 그림이 20px 넘게 닿은 쪽만 골라, 그 가장자리 알파를 smoothstep 으로 0 까지 녹임(옆 폭 16%, 위 8%, 낮은 주파수 노이즈로 경계가 들쭉날쭉). 아래 끝은 화면 밖이라 그대로. 유령·인형은 안 닿아서 그대로. 옛 굽기 판 `art_src/portraits/baked_v26/`. 확인 `Temp/Shots/talk27_merchant_soft.png`. EditMode 92개 통과.
- [x] **주인공 귀가 잘림 (사용자 "전체 이미지 다시 분석해서"):** 위 녹이기(8%)가 주인공 오른쪽 귀 꼭대기를 깎았음. 원본 a 는 그 귀만 위 끝에 원본 16px 만큼 잘려 있었음(b 도 3px 닿음). `bake_portraits.py top_caps/close_top`: 위 끝에 닿은 덩어리마다 위쪽 24줄의 양옆 윤곽을 2차 곡선으로 맞춰 위로 이어, 만나는 높이가 모두 `CAP_MAX` 24px 안이면 녹이지 않고 위에 여백을 붙여 그 곡선으로 꼭대기를 닫음(바깥 `INK_W` 10px = 위 끝 근처 가장 어두운 색, 안쪽 = 밝은 털 색, 바깥 1.5px 부드럽게). 많이 잘린 모자·두건(상인 54, 수녀 31, 모이라 61px)은 예전처럼 녹임. 확인 `Temp/Shots/talk27_hero_ears.png`. 확대해 보면 꼭대기가 살짝 뾰족함(게임 크기에서 약 7px).
- [x] **얼굴 크기 줄임 (사용자 "캐릭터랑 NPC 사진 크기 좀 더 줄여"):** `Talk.uss` `.talk-face` 520 → 430px, bottom −20 → −10. 비는 자리만큼 글자 칸을 넓힘(상자 padding 70 310 50 230, 종료하기 단추 right 310). 확인 `Temp/Shots/talk27_smaller.png`.
- [x] **대화창 단추 글자를 대화마다 (사용자 "모두 종료하기 말고 기능에 따라, 단추는 대화 뒤 상점 열리니 '상점 열기' 같이"):** `OpenTalk(이름, 얼굴, 줄, after, endLabel, endAction)`. 단추 = 바로 닫고 endAction(비우면 after). E 로 닫기는 그대로 after 만.
  - 상인 `merchant.talkEnd` "상점 열기"(→ 상점), 모이라 `hub.moiraTalkEnd` "운명 카드 보기"(→ 카드 창), 도박 인형 제안 `NpcDef.offerButton` "받아들이기"(→ `TalkNpcRun` 한 번 더 = 체력 걸고 받음, E 로 닫으면 예전처럼 안 받음). 나머지(수녀·쥐·유령, 이미 받은 뒤, 재봉실 선물)는 기본 `talk.nextHint` "종료하기". 데이터 MCP, 씬 저장.
  - 확인(플레이, 리플렉션): 상인 단추 글자 "상점 열기" → 누르면 닫히고 상점 실행, 제안 단추 "받아들이기" → E 로 닫으면 안 받고 단추면 받음, 기본 "종료하기". 캡처 `Temp/Shots/talk27_moira_btn.png`. EditMode 92개 통과. 프로필 `Temp/profile_backup_27b.json` 과 같음.
- [x] **결박 당기기 라틴어 글자 가독성 (사용자 "스택 5개 우클릭 터트릴 때 글씨가 검은 부분이 많아 안 읽힘", "얇고 길쭉하고 동그란 폰트"):** 원인 = 어두운 테두리 `edgePx` 2.6(글자 크기 26 의 10%, UI Toolkit 외곽선은 안쪽도 먹음) + 그 아래 어두운 두께 층(3px 밀림, 같은 테두리)이 겹쳐 밝은 면이 가는 선만 남음.
  - 글꼴: Cinzel Black → **Dosis SemiBold**(OFL, google/fonts `ofl/dosis/Dosis[wght].ttf` 를 fontTools 로 wght 600 고정). `Assets/Fonts/Dosis/`(ttf, OFL, README, `Dosis_SDF.asset` = Cinzel 과 같은 설정: 96pt, 패딩 12, SDFAA, 1024², 동적). `Main.uss .inscription-text` 만 바꿈. Cinzel 파일은 남겨 둠(이제 안 씀). 굵기 비교 400~700 은 세션 스크래치에서 봄, 600 을 고름(400·500 은 테두리·후광을 못 버팀).
  - 데이터 `bind.title`(MCP, 씬 저장): size 26 → 34(Dosis 가 좁아서), edgePx 2.6 → .9, shadePx 3 → 1.4, shadeDark .33 → .55, edge (.09, .04, .03) → (.16, .07, .06).
  - 확인: 전 `Temp/Shots/inscr27_before.png`, Cinzel 그대로 테두리만 줄인 판 `inscr27_try1.png`·`inscr27_compare.png`, Dosis + 옛 테두리(거의 검게 됨) `inscr27_dosis_raw.png`, 최종 `inscr27_dosis_t1.png`(IRA·SUPERBIA·INVIDIA·ACEDIA). 캡처는 결박 Fx 의 time/max 를 늘려 찍힌 뒤 .45 지점에 세움. EditMode 92개 통과. 프로필 `Temp/profile_backup_inscr.json` 에서 되돌림.
- [x] **라틴어 그림 글꼴 (사용자 "라틴어로도 만들어봐, 코덱스 CLI 로 이미지 폰트 몇 개" → 시안 d 고름 → "글자색이 너무 일정해, 명암도"):**
  - 시안 4개(Codex, `sh tools/codex_prompts/run_latin27.sh`, 프롬프트 `latin27_<a~d>.txt`, 원본 `art_src/raw/latin27_<a~d>.png`): 필요한 대문자 17자 ABCDEGILMNPRSTUVX, 길쭉·둥근 끝·얇은 테두리(#2A1418 4px)·아이보리 면·초록 키. a 가는 펜, b 자수 실, c 가는 붓, d 둥근 로마 비문체. 비교 `python tools/preview_latin27.py` → `Temp/Shots/latin27_words.png`(죄종 색 낱말, 게임 크기·2배, Dosis 줄), 원본 모음 `latin27_sheets.png`.
  - 굽기 `python tools/bake_latin_glyphs.py d` → `Assets/sprites/latin/latin_<글자>.png`(글자 키 128px, 그림 높이 176 = 위아래·옆 여백 22, 바닥선 맞춤, 면 아이보리 → 흰색) + `_glow.png`(흰 실루엣 7px 넓히고 7px 흐림). **명암을 면에만 굽기**(물들어도 남음): 위 1.04 → 아래 .62, 왼쪽 위 빛 경사(밝은 쪽 .6, 어두운 쪽은 .3 배만 — 처음엔 테두리와 붙어 검게 두꺼워 보였음), 상아 결 ±3%. 가져오기 Sprite·밉맵 없음·CompressedHQ·최대 256(MCP).
  - 코드: `InscriptionConfig` 에 glyphChars/glyphs/glyphGlows/glyphCap/glyphPad/glyphGlow/glyphGlowFlash. `GameUI.Inscription.cs`: 낱말 글자가 모두 그림에 있으면 `DrawGlyphs`(글자마다 `Slots.uxml` `inscription-glyph` = 후광 실루엣(후광 색 × glyphGlow, 찍힌 순간 1 + glyphGlowFlash × flash 로 커짐) + 글자 그림(면 색, 빛 훑기 자리 흰색 쪽)), 글꼴 Label 층(halo, shade, face, upper)은 숨김. 아니면 예전 Dosis 글꼴. 빛무리(aura)·가로줄·찍힘·떠오름은 그대로. `InscriptionPose.flash` 추가. USS `.inscription-glyphs/.inscription-glyph/.inscription-glyph-layer`.
  - 데이터(MCP, 씬 저장): glyphChars "ABCDEGILMNPRSTUVX", 그림 17 + 후광 17, glyphCap .727(128/176), glyphPad .125(22/176), glyphGlow .8, glyphGlowFlash .35. size 34·spacing .1 은 그대로.
  - 확인 `Temp/Shots/inscr27_glyph_t1.png`(찍힌 뒤, IRA·SUPERBIA·INVIDIA·ACEDIA), 확대 `inscr27_glyph_zoom.png`, 찍히는 순간 `inscr27_glyph_stamp.png`(2.6배여도 또렷). EditMode 92개 통과. 프로필 `Temp/profile_backup_glyph.json` 에서 되돌림.
- [x] **조각 고유 효과 '+1' 표시 (사용자가 조각 목록을 받아 본 뒤 "고쳐"):** '붉게 물든 이름 없는 수틀' 얽힌 실이 "결박한 적에게 당기기 피해 +1" 로 보였음(값 1.0 = 계산은 +100%, `Combat.cs` 결박 배율). `GameUI.Amount` 가 1 미만만 % 로 써서. 1 이상이 개수인 효과(털실 +1, 체력 +2, 금화 10개, 1초)도 있어 규칙만 바꿀 수 없음 → `ItemEffectText.valuePercent/paramPercent`(true 면 늘 %, `GameUI.Percent`). 데이터(MCP, 씬 저장): value % = 벼랑 끝·분풀이·무거운 매듭·도약 일격·탐욕의 실·거인 사냥·금실 물레·만찬·얽힌 실·높은 굽·왕좌·재단선, param % = 벼랑 끝(체력 30%)·탐욕의 실(욕망 50%). 고유 효과 줄 28개를 다 찍어 보니 그 하나만 '+100%' 로 바뀌고 나머지는 그대로. EditMode 92개 통과.
  - 그대로 둔 것: '붉게 물든 미완성 자수틀' 실 피해 +10.5(다른 조각은 모두 정수, 원본 7 × 1.5).
- [x] **라틴어 그림 글꼴 2 (사용자 "너무 세로로 길고 색깔이 일정함, 명암 넣고 어둡게, 각 폰트 색의 특성을 살려"):**
  - 가로 `WIDEN` 1.3 배로 다시 구움(`tools/bake_latin_glyphs.py`). 상아 결 .03 → .015(색 사다리가 결을 키워 얼룩져 보였음).
  - **죄종 색 사다리:** 명암 값(위→아래 밝기 + 왼쪽 위 빛 경사)을 죄종마다 네 색(어둠 → 중간 → 밝음 → 빛)에 펼쳐 따로 구움 → `Assets/sprites/latin/<plain|wrath|sloth|envy|greed|gluttony|lust|pride>/latin_<죄종>_<글자>.png`(8 × 17 = 136장, 가져오기는 흰 판과 같게). 테두리는 그 죄종의 가장 어두운 색을 .45 섞음. 사다리: 분노 달군 쇠(검붉음→붉음→주황→노란 불꽃), 나태 밤안개(남색→잿빛 파랑→안개), 시기 독(짙은 독초→초록→산성 연두), 탐욕 금화(청동→금→빛나는 금), 식탐 꿀(탄 갈색→호박→크림), 색욕 장미(포도주→진분홍→분홍→살빛), 교만 왕의 자주(짙은 보라→보라→라벤더→은빛), 빛(VINCULUM) 금실. 값은 그 파일 `RAMPS`, 펼치는 구간 `RAMP_FROM/TO` .6~1.12.
  - 코드: `BindLook.titleGlyphs`(그 죄종 판) → `InscriptionPose.glyphs` → `GameUI.DrawGlyphs` 가 있으면 그대로(흰 색조) 그리고, 찍힌 순간 번쩍임·빛 훑기는 흰 판을 위(`Slots.uxml` `inscription-glyph` 의 `hi`)에 opacity 로 비침(= max(flash × glyphFlashWhite, 훑기 × glyphSheenWhite)). 없으면 예전처럼 흰 판을 면 색으로 물들임.
  - 데이터(MCP, 씬 저장): `bind.looks[]` 8개(VINCULUM, IRA, ACEDIA, SUPERBIA, AVARITIA, GULA, LUXURIA, INVIDIA)의 titleGlyphs 17장씩, `bind.title.glyphFlashWhite` .8, `glyphSheenWhite` .3(처음 .55 는 훑을 때 글자가 은색으로 바래 보임).
  - 확인 `Temp/Shots/latin27_d_ramps.png`(8죄종 미리보기), 게임 `inscr27_ramp_t1.png`(훑는 중), `inscr27_ramp_t2.png`·`_view.png`(훑은 뒤). EditMode 92개 통과. 프로필 `Temp/profile_backup_glyph2.json` 에서 되돌림.
- [x] **라틴어 글자 양옆 가로줄 뺌 (사용자 "폰트 옆에 작대기들 빼자"):** 데이터만 `bind.title.rule` 1 → 0(MCP, 씬 저장, `GameUI.Inscription` 이 길이 0 이면 줄을 숨김). 확인 `Temp/Shots/inscr27_norule.png`. 프로필 `Temp/profile_backup_rule.json` 에서 되돌림.
- [x] **층 암시 문구 (사용자 스크린샷 "검은 박스 없애고 더 위로, 아래 줄은 '끓는 분노 —' 빼고 내가 받는 효과만"):** `ElementHud.uss .floor-hint-text` 바탕 상자(background·radius) 뺌, 외곽선 1.5 → 2px·그림자 진하게, `.floor-hint` top 36% → 22%(25% 는 아래 줄이 주인공 머리 위 대시 칸에 붙음). `ElementHud.WeatherLine` 이 날씨 이름 없이 효과만("치명타 확률 -50%"). 화면 위 상시 날씨 줄(이름 + 효과)은 그대로. 확인 `Temp/Shots/hint27_nobox.png`(25%), `hint27_nobox2.png`(22%). EditMode 92개 통과.
  - 주의(프로필): 플레이를 끄고 곧바로 되돌리면 게임이 끌 때 저장하는 것이 그 뒤에 덮어쓸 수 있음. 지난 '가로줄' 확인 뒤 `npcGifted` 가 [0,2,1,3] → [] 로 남아 있었음(StartRun 이 비움). `Temp/profile_backup_rule.json`(원래 값)으로 다시 되돌리고, 따로 한 번 더 읽어 같은 것을 확인함. 플레이 중 USS 를 다시 가져오면 UI 가 다시 만들어져 GameUI 가 비어 보임 → 플레이를 껐다 켬.
- [x] **화면 위 층 날씨 상시 줄 뺌 (사용자 스크린샷 '분홍빛 안개 | 시야 -30%' "이것도 제거"):** `ElementHud.uxml` `floor-weather`(이름·효과 라벨), `ElementHud.uss .floor-weather*`, `ElementHud.UpdateWeather` 와 필드를 지움. 날씨는 이제 라운드 시작 암시 아래 줄(효과만)에만 나옴. 날씨 효과 자체(시야 등)는 그대로. 확인 `Temp/Shots/weather27_removed.png`(색욕 층, 타이머 밑이 빔). EditMode 92개 통과. 프로필은 원래 값(`profile_backup_rule.json`)으로 되돌리고 따로 다시 읽어 확인.

## 26차 (2026-11-27) — 아래 대화창 (왼쪽 주인공 얼굴, 오른쪽 NPC 얼굴, 종이 상자) — 완료(커밋 eb42494)

> 사용자 요청: "참고 그림(메이플식)처럼 아래에 대화창. 왼쪽 캐릭터 얼굴, 오른쪽 대화하는 NPC 얼굴. 대화창 이미지는 GPT 웹으로, 캐릭터도. 대화 UI 배경은 게임 컨셉처럼 종이 느낌. 대화 이미지는 얼굴로."

- [x] **얼굴 7장 (ChatGPT 웹, Claude in Chrome):** 앱 안 브라우저 창은 chatgpt.com 에 그림을 못 붙임(파일 입력 값 못 넣음, 붙여 넣기 키 안 먹음, CSP 가 localhost fetch·iframe·img 막음) → 사용자 Chrome(Claude in Chrome `file_upload`)으로. 참고 그림 = 전신 + 머리 확대를 나란히 붙인 1024x512(세션 스크래치에서 만듦, `art_src/raw/npc_*.png`, `ppt_hero.png`, `merchant_poses.png` 첫 자세, `moira.png`). 프롬프트(같은 틀, 캐릭터마다 한 줄 덧붙임): 얼굴 클로즈업 흉상, 가슴 위에서 잘림, 3/4 시점, 주인공은 오른쪽·NPC 는 왼쪽을 봄, 말하듯 입 살짝 벌림, 같은 화풍(굵은 갈색 잉크, 거친 고딕 동화, 자두·모브), 초록 #00FF00 배경, 1:1. 캐릭터마다 새 대화. 받은 그림 `art_src/portraits/tod_portrait_<id>_<a|b|c>.png`(1254²).
  - 고른 것(`tools/bake_portraits.py` 의 PICK): hero a, nun a, ghost c, rat a, doll a, merchant a, moira a. 굽기 `python tools/bake_portraits.py [id…]` → 초록 빼기(`bake_hub_art.key_green`) + 작은 점 지우기 + 640² 칸에 아래 끝 맞춤 → `Assets/sprites/portraits/portrait_<id>.png`(Sprite, 밉맵 없음, CompressedHQ, 최대 1024, MCP 로 설정).
- [x] **종이 (ChatGPT 웹, 참고 `Assets/UI/Paper/panel_light.png`):** 긴 양피지 대화 상자(안쪽 둘레에 검붉은 실 홈질, 왼쪽 위에 바늘) + 검붉은 천 이름표(베이지 실 홈질). `python tools/bake_talk_paper.py` → `Assets/UI/Paper/talk_box.png`(1527x417), `talk_tag.png`(1314x309). 가져오기 설정은 panel_light 복사, 스프라이트 테두리는 0(USS 9칸 값을 씀).
- [x] **코드:** 새 `Data/TalkData.cs`(`TalkConfig`: heroPortrait, paper·nameTag(비우면 USS 그림), charTime(0 = npcs.charTime), portraitPop/Rise, listenerDim/Scale, talkBob/Speed, nextHint/skipHint) → `GameDatabase.talk`. `NpcDef.portrait`. 새 `UI/GameUI.Talk.cs`(`ShowTalk`, `TickTalk` 한 자씩 찍기 + 얼굴이 아래에서 올라옴 + 말하는 NPC 들썩임 + 주인공은 어둡고 작게, 상자를 눌러도 넘김). `GameController.Npc.cs`: `NpcTalk`(E 로 말 걸면 대화창, 얼굴이 없으면 예전 말풍선), `AdvanceTalk`(찍히는 중이면 다 찍기 → 닫기), 닫히면 말하기 자세 끝. `ReadKeys` 에서 대화창이 열려 있으면 E = AdvanceTalk. 다가갈 때 혼잣말은 그대로 머리 위 말풍선.
  - UI: `Main.uxml` overlay 안 `dialog-talk`(talk-hero, talk-npc, talk-box > talk-text·talk-hint, talk-tag > talk-name), 새 `UI/Talk.uss`. 열리면 `ShowDialog` 가 overlay 에 `talking`(어둡게 덮지 않고 아래에 깔림), root 에 `talk-open`(미니맵, 재봉실 아래 줄·등반 단추·E 안내, 경험치 바, 포션 칸, 매듭 줄, 조작 안내를 숨기고 보상 알림을 상자 위 340px 로).
  - Opened = "talk" 라 재봉실 걷기와 전투 시뮬레이션이 멈춤(쉬어가기에는 적이 없음). Esc 도 닫힘. 도박 인형은 제안 → (닫기) → E 한 번 더 = 받아들임.
- [x] **데이터 (MCP, 씬 저장):** `talk` heroPortrait = portrait_hero, charTime 0, portraitPop .28, portraitRise 60, listenerDim .62, listenerScale .9, talkBob 6, talkBobSpeed 3.2, nextHint "E 닫기", skipHint "E 넘기기". NPC 4명 portrait(Blessing = nun, Gift = rat, Memory = ghost, Gamble = doll).
- 확인: 재봉실 수녀 `Temp/Shots/talk26_warm.png`, 인형(아래 HUD 숨김) `talk26_doll.png`, 등반 중 쥐 `talk26_run_rat.png`. 넘기기·닫기·다시 열기 흐름 확인. EditMode 92개 통과, 콘솔 오류 없음. 프로필 `Temp/profile_backup_talk26.json` 에서 되돌림.
- [x] **상인 단추·모이라에도 (사용자 "둘 다 붙여 줘"):** 대화창 공용 `OpenTalk(이름, 얼굴, 줄, after)` + `AdvanceTalk` 이 E 로 끝까지 읽고 닫을 때만 after 실행(Esc 로 닫으면 안 함).
  - 상인(재봉실·쉬어가기): `GameController.Merchant.cs GreetMerchant` — 인사 줄(`MerchantTalk.Say(Greet)`, 자세는 인사, 머리 위 말풍선은 `Hush`)을 대화창으로 → 닫으면 `ShowHubShop`/`ShowShop`. 상점 창 안 말풍선 인사는 이제 안 나옴(작별 인사는 그대로). 데이터 `merchant.portrait` = portrait_merchant, `merchant.talkName` "단추".
  - 모이라: `TalkToMoira` 가 고른 한 줄(읽은 운명이 있으면 그 암시)을 대화창으로 → 닫으면 `OpenMoiraCards("")`(카드 창 위 줄은 비움, `SayMoira` 가 빈 줄이면 말풍선을 안 띄움). 이름표 `hub.moiraTitle`("예견가 모이라"). 얼굴은 쓰이지 않던 `hub.moiraPortrait` 를 hub_attic_moira → portrait_moira 로 바꿔 씀. 얼굴이 비면 둘 다 예전 흐름.
  - 확인: `Temp/Shots/talk26_merchant.png`(재봉실 상인 → 닫으니 hubshop), `talk26_moira2.png`, `talk26_moira_cards.png`(대화 뒤 카드 창). EditMode 92개 통과, 콘솔 오류·경고 없음. 프로필 `Temp/profile_backup_talk26b.json` 에서 되돌림.
- 남은 것: 사람이 직접 E 로 말 걸어 본 느낌(얼굴 크기·위치, 글자 속도). 21:9·4:3 화면에서의 배치는 아직 안 봄.

## 25차 3부 (2026-11-27) — 미니맵, 머리 위 대시 칸, 증강 카드 문구, 날씨 줄 깨짐, HUD 재배치, 교만 돌진 망토 — 완료(커밋 eefef6d)

- [x] **쉬어가기 날씨 줄 깨짐 (사용자 스크린샷):** 타이머 숫자가 없는 라운드(쉬어가기, 시간 끝, 보스 처치 뒤)에서 '1층 쉬어가기' 꼬리표가 안 보이는 타이머 옆(가운데 +112px)에 떠 있고, 날씨 줄은 타이머 높이(112px)에 따로 떨어져 있었음(23차 꼬리표 + 24차 날씨 줄). → `GameUI` 가 타이머에 `no-timer` 클래스 → 꼬리표가 타이머 자리 가운데로(`Main.uss`), `ElementHud` 가 날씨 줄에 `compact`(top 66px, 꼬리표 바로 밑, `ElementHud.uss`). 보스 막대가 있을 때만 `.boss`(예전엔 보스 라운드 전체). 확인 `Temp/Shots/hud_rest_after.png`.
- [x] **증강 카드:** 이름을 '…증가'로, 설명은 개조식("- 실 피해 +3", 체력은 "- 최대 체력 +15 / - 늘어난 만큼 즉시 회복"), 카드 아래 '100 → 115' 미리 보기 줄 뺌(`ShowAugments` 가 text 에 null). 데이터 `augments.augments[].name/text`(MCP). 확인 `augment_after.png`.
- [x] **오른쪽 위:** 한 줄 `hud-corner` = 골드 칩 · 기억의 파편 칩 · 일시정지(골드는 상태 판 아래에서 옮김). 등반 기록(`.route`)은 그 밑(top 86px, 폭 290), 여백·줄 간격 줄임.
- [x] **머리 위 대시 칸:** 상태 판의 대쉬 줄을 지우고 주인공 머리 위에 '=>' 종이 아이콘 칸(충전 수만큼). 스프라이트 시트 `Assets/sprites/icon_dash_sheet.png`(192px 정사각 16칸: 0~10 빈 칸 → 왼쪽부터 차오름(끝에 밝은 선) → 꽉 참, 11~15 쓰는 순간 번쩍 → 터짐 → 흩어짐 → 빈 칸). Codex 그림 `art_src/raw/icon_dash_sheet.png`(왼쪽 꽉 찬 칸, 오른쪽 터짐, 프롬프트 `tools/codex_prompts/icon_dash_sheet.txt`) → `python tools/bake_icon_dash.py`(빈 칸은 꽉 찬 그림을 잿빛으로 눌러 실루엣이 같음) → `ProjectSetup.SliceFlipbook`. 처음 뽑은 얇은 '=>' 한 장은 사용자가 "별로, 가시성 있게, 게이지가 차고 소모되는 게 보이게, 스프라이트로" 해서 버림.
  - 코드 `UI/GameUI.Minimap.cs` `UpdateDashHead`(칸 수가 줄면 그 칸에서 use 프레임, 차오르는 칸은 충전 비율로 fill 프레임, 꽉 찬 프레임은 실제로 찼을 때만), 템플릿 `Slots.uxml` `dash-head-pip`. 데이터 `GameDatabase.hud.dashHead`(새 `Data/HudData.cs`): fill 0~10, use 11~15, useTime .32, lift 76(주인공 머리 꼭대기가 발에서 약 76 캔버스 px), iconSize 64, gap −12.
- [x] **미니맵 (전투·재봉실, 왼쪽 아래):** `Main.uxml` `minimap`(로비 층 다음, 재봉 상자·대화 상자 밑), `minimap-draw` 의 Painter2D 로 그림. 주인공이 늘 가운데, 맵이 움직임, y 는 바닥 압축(.67). 맵 밖 → 걸을 수 있는 곳 → 경계 선 → 적(빨강) → NPC(파랑) → 보스(빨간 두꺼운 고리) → 주인공(초록). 전투 = 적·상인·쉬어가기 NPC, 경계 `arena.wall*`. 재봉실 = 만난 NPC·상인·모이라, 경계 지금 방 `walk`. 점 모으기 `Game/GameController.Minimap.cs`(매 프레임). 데이터 `hud.minimap`: 판 260x180, runRange 1800, hubRange 1300, 반지름 주인공 6 / NPC 5 / 적 3.5 / 보스 8(고리 3.5), 색은 씬 값.
  - (사용자 "대시 아이콘 너무 크고 밝아") 시트 색을 `TONE` .68 로 누르고 차오르는 끝 선·번쩍임도 약하게 다시 구움, `iconSize` 64 → 46, `gap` −9, `lift` 74.
- [x] **교만 차저 돌진 꼬리 다시 뽑기 (사용자 "이펙트 구림, 블렌더로 자연스럽게, 톤 너무 밝아"):** 23차 2D 리본 망토(밝은 보라 + 흰 별)를 Blender 3D 벨벳 망토로. `tools/render_mob_pride_cape.py`(Eevee, 직교 카메라, 어깨에 좁게 모인 사다리꼴 천 64x28 + Subsurf, 길이 방향 주름 결 + 꼬리로 커지는 진행파 + 가운데가 긴 둥근 밑단, 8칸 끊김 없는 반복, 어두운 자두색 벨벳 Sheen + 낮은 금테, 노출 −.35) → `art_src/vfx/24/pride_cape/frame_00~07.png` → `python tools/bake_mob_pride_cape.py`(얇은 잉크 외곽 1.8px, 빛은 어두운 보랏빛 번짐 상한 .32) → `Assets/Art/VFX/16/mob_pride_dash(_glow).png`(같은 이름·칸 수라 연결 그대로). 옛 판은 `art_src/vfx/24/pride_cape/old_*`. 주의: `render_element_vfx.py mob` 을 다시 돌리면 옛 2D 판으로 덮어씀 → 그 뒤 `bake_mob_pride_cape.py` 다시. 비교 `Temp/Shots/mob_pride_dash_compare.png`, 게임 `pride_cape_play.png`.
- 확인: `Temp/Shots/hud_after4.png`(전투), `hud_rest_after.png`(쉬어가기), `augment_after.png`, `hub_minimap.png`. EditMode 92개 통과, 컴파일 오류 없음. 프로필 `Temp/profile_backup_hud.json` 에서 되돌림.
- [x] **왼쪽 위 상태 판 재배치 (사용자가 제안 수락 "제안대로 진행"):** 판 제목·LV 꼬리표·털실 줄·매듭 줄을 빼고 체력(굵은 막대 36px) + 욕망(얇은 띠 22px)만, 폭 330. 레벨은 아래 경험치 바에만. 털실 칸 + 실 가닥 수는 주인공 발밑(`yarn-foot`, `UpdateYarnFoot`, 데이터 `hud.yarnFootDrop` 16), 문구를 짧게(`ui.threadCount` "실 {0}", `threadBonus` "실 {0}  피해 +{1}%"). 매듭까지 N발 / 매듭 수는 경험치 바 바로 위 가운데 한 줄(`knot-line`, 가운뎃점 없이 띄어 씀). 확인 `Temp/Shots/hud3_layout2.png`, 확대 `hud3_zoom.png`.
- [x] **발밑 '실 N  피해 +N%' 글씨 뺌 (2026-11-27, 사용자 "글씨 제거해"):** 털실 칸만 남김. `Main.uxml` `thread-count` 라벨, `Main.uss` `.yarn-foot-thread`, `GameUI.UpdateHud` 의 글씨 줄 지움. 데이터 `ui.threadCount/threadBonus` 는 씬에 남아 있지만 이제 안 씀. 플레이 중 UI 트리에서 `yarn-foot` 자식이 털실 칸 하나뿐인 것 확인(전투 화면 캡처는 아직).
- 남은 것: 대시 칸 터짐 프레임은 정지 화면으로만 봄(실제 속도 손맛), 보스 고리는 보스 라운드에서 아직 안 봄. 털실이 25칸까지 늘면 발밑 칸이 아주 가늘어짐(줄 폭 120px 고정). 처음 시작 프레임 화면 캡처에 UI 가 빠지는 건 동기 캡처 탓(두 번째부터 나옴).

## 25차 2부 (2026-11-26 밤) — 죽은 뒤 시작 조각 다시 챙기기, 탐욕 몬스터 팔 떨어짐 — 완료(커밋 c2cb460)

- [x] **시작 조각 "고른 조각 2/2개"로 막힘:** 등반을 시작하면 챙긴 조각은 `ConsumePacked` 로 사라지는데 고른 기록 `Profile.hubTaken` 은 진열이 바뀔 때(2시간)까지 남아서, 죽고 돌아와 단추에게 말을 걸면 한도에 걸렸음(실제 프로필: hubTaken [19, 27], items 엔 신화 도안뿐). → `ConsumePacked` 가 hubTaken 도 비우고, `HubShop.Ensure`(진열을 열 때마다)가 지금 챙겨 둔 조각이 아닌 기록을 지움(옛 프로필도 풀림). 진열은 그대로라 같은 카드를 다시 고를 수 있음. 테스트 `PackedPiecesLastOneRun` 에 돌아와서 다시 챙기기 추가, `StockRefreshesByTime` 은 고른 기록과 같이 조각도 넣게 고침. 실제 프로필 사본으로 Ensure → Take = Packed 확인(저장 안 함).
- [x] **탐욕 몬스터(스토커) 아래팔이 몸에서 떨어짐:** 22차 `bake_22_art.py fit_part` 가 원래 피벗을 그림 가운데 (0.5, 0.5) 로 알고, 캔버스를 넓힌 죄종 파츠의 피벗 y 를 (B + H/2)/높이 로 적었음. 그런데 적 파츠는 처음부터 `ProjectSetup` 이 **아래 끝 가운데(BottomCenter)** 로 가져와서, 넓힌 파츠 60개(탐욕 스토커 아래팔, 시기·식탐 스토커 윗팔, 차저 허벅지·정강이, 보스 팔, 슈터 턱 등)가 제 길이 절반만큼 관절에서 밀려 있었음. 미리보기 `preview_sin_rig.py` 는 자기 px 계산이라 멀쩡해 보였음. → 굽기 식을 `B / 높이` 로 고치고, `art_src/raw/sin_parts_fit.json` 60개를 그림 크기로 다시 계산(턱 2개만 아래 여백 있어 0 아님), `ElementArtSetup.ImportSkins`(리플렉션) 로 다시 가져옴. 모든 파츠 bounds 가 원래처럼 아래 끝에서 시작. 플레이 탐욕 층 캡처 `Temp/Shots/arm25_greed_stalkers-1.png`, 확대 `arm25_greed_zoom.png`(팔 붙음). 프로필 `Temp/profile_backup_arm25.json` 에서 되돌림, 잠금 풀어 둠. EditMode 92개 통과.

## 25차 (2026-11-26 저녁) — 미래 보기 속도, 색욕 뽀뽀 1번, 식탐 끝 침 흘리기, 우클릭 광클 버그 — 완료(커밋 8e7b7f8)

> 사용자 요청: "7개 미래 보기 영상이 너무 빠름. 분노는 그대로, 나머지 느리게. 색욕은 뽀뽀 3번 → 1번. 식탐은 먹다 끝나서 웃기니 다 먹고 침 질질 흘리며 끝나게. 인게임: 좌클릭으로 꽂고 우클릭 광클하면 실이 다 꽂히면서 다 죽는 버그."

- [x] 속도: 분노 빼고 6죄종 `FateOrbView.loops[].ticks` 2 → 3 (12fps 에 한 장 3틱 = 초당 4장, 1.5배 느림). MCP 로 넣고 씬 저장.
- [x] 색욕: 뽀뽀 장이 action_003, 008, 013 셋 → 003·008 을 intro 에서 빼고 013 하나만(14장, 그림 새로 안 그림. 009 는 얼굴이 떨어지고 하트만이라 둠). 파일은 그대로 있음(intro 배열에서만 뺌).
- [x] 식탐: `sins_v3.json` gluttony action 15·16, ambient 를 '다 먹고 침 흘림'으로 바꿈. 옛 action_015·016·loop 12 장은 `art_src/fate_loop/_old/gluttony_eating_end/`(커밋 안 함). Codex 로 다시(한도 안 걸림, 첫 시도에 모두): action 15 = 마지막 한 입 삼키고 뼈가 떨어짐, 16 = 다 먹고 뒤로 젖혀져 침을 질질(참고 action_014 고정) → loop 1~12 = 같은 자세에서 침이 늘어졌다 줄었다 + 촛불·먼지(참고 새 action_016, 두 줄 동시). 위치 어긋남 0px(위상 상관), 12→1 차이 작음. 스크립트는 세션 스크래치 `run_glut.sh`(= run_fate.sh 방식, 로그 `tools/codex_prompts/fate_logs/gluttony2_*`). `python tools/bake_fate_loop.py gluttony` → 같은 파일 이름이라 씬 연결 그대로.
- **플레이 확인:** 재봉실 `DevShowFate` → `AdvanceFate`, `EditorApplication.update` 에서 `FateOrbView.LoopFrame`(리플렉션) 이름이 바뀌는 시각을 기록. 식탐: 한 장 .25초(초당 4장), action_016 → loop_001~012 반복, 캡처 `Temp/Shots/fate25_gluttony_drool.png`. 색욕: 001, 002, 004~007, 009~016 → loop(003·008 안 나옴). 콘솔 오류 0. 잠금 풀어 둠.
- [x] 우클릭 광클 버그: 원인은 욕망 **'집착'**(적이 죽으면 꽂힌 실이 가까운 적에게 옮겨붙음). 옮겨붙은 실을 바로 또 당기면 또 죽이고 또 옮겨붙어 끝없이 연쇄 처치, 당길 때마다 털실도 공짜로 돌려받았음(재현: 바늘 3발 → 4프레임마다 우클릭 → 6마리 전멸. 집착 없으면 1마리). → `Strand.moved`: 옮겨붙은 실은 다시 안 옮겨가고 `extra`(털실 안 돌려줌). 고친 뒤 같은 재현 2마리, 실 0. 테스트 `CombatTests.ObsessionStrandsMoveOnlyOnce`, EditMode 92개 통과.

## 24차 (2026-11-25 시작) — 상성 제거, 층 날씨 디버프, 예언 = 세트 가중치(2단 룰렛), 미래 보기 셀 애니메이션 — 진행 중

### 결정 (사용자)
- **상성 시스템을 없앱니다** (고리, 약점·저항 배율, 피해 숫자 옆 글자). 층의 죄종은 그대로 두고(몬스터 그림, 보스, 색조), 대신 **층 날씨 = 캐릭터 디버프**를 겁니다. 층이 높을수록 세짐: **7층에서 1층 값의 2배**(효과마다 기본값·층당 증가를 데이터로 따로).
  - 탐욕: 얻는 경험치·골드 −30% / 교만: 회복량 −50% / 색욕: 시야 축소(분홍 안개) / 시기: 치명타 확률 절반 / 식탐: 허기(초당 최대 체력 0.5%씩 줄고 처치하면 조금 채움, 1 아래로는 안 내려감) / 분노: 받는 피해 +25% / 나태: 이동 속도 −20%
- **예언(미래 보기) = 예언한 죄종 세트 조각 가중치 +200%(×3).** 1층 죄종은 더 이상 정하지 않음(무작위). **다음 등반 한 번** 유지.
- **뽑기 = 2단 룰렛(세피리아식):** 1번 룰렛 등급(`gear.rankWeights`) → 2번 룰렛 그 등급 조각들 중 세트 가중치(세트별 기본 가중치 × 예언 보너스). 등급 가중치와 세트 가중치는 따로 관리.
- 예언이 끝나고 카드 UI를 닫으면 **캐릭터 옆에 '확률 오른 세트' 카드**가 뜸.
- 미래 보기 영상 → **구아슈풍 반복 셀 애니메이션**(ChatGPT in Chrome로 프레임 다량 생성), 자동 복귀 없이 **E로 넘어감**. 연출 세부는 세션 `fate-cel-anim`이 사용자에게 물어가며 진행.

### 진행 (메인 세션, 2026-11-25 기록 — 아직 커밋 전)
- [x] **상성 제거:** `ElementData.AffinityConfig`/`Relation`/`Multiplier`, `ElementConfig.affinity`, `Combat.Affinity/Relation`(CombatElements), `Fx.affinity`(RunState), `DrawAffinityTag`(ArenaRenderer.Elements, ArenaRenderer 숫자), `CombatTests.AffinityRingMultipliers` 지움. 당기기 피해·`DamageEnemy`에서 상성 배율 뺌. `PickFloorElement`의 '예언 = 1층' 줄 지움.
- [x] **층 날씨 코드:** `ElementData.cs`에 `WeatherKind`(None, GainDown, HealDown, Vision, CritDown, Drain, DamageTakenUp, MoveDown) + `FloorWeather`(kind, name, text `{0}`=백분율, baseValue, perFloor, cap, extra, tint), `ElementDef.weather`. 새 파일 `Sim/CombatWeather.cs`(partial Combat): `Weather/WeatherValue/WeatherText`, 세기 = min(cap, base + perFloor×(층−1)).
  - 연결: 탐욕 = 드롭·NPC 경험치/골드(`WeatherGain`, 소수는 `RunState.xpCarry/goldCarry`에 모음) / 교만 = 모든 회복이 `HealPlayer()`를 거침(하트, 포션, NPC, 식탐 흡혈, 처치 회복) / 색욕 = `ArenaRenderer.Elements`의 분홍 안개(`VisionCover`, 시야 반지름 = 화면 반 × (1−세기)) / 시기 = 당기기 치명타 확률 × (1−세기) / 식탐 = `UpdateWeather` 허기(전투 중·쉬어가기 제외, 1초마다 모아 숫자, 1 아래로 안 내려감) + `WeatherOnKill` / 분노 = `DamagePlayer` × (1+세기) / 나태 = 이동 속도 × (1−세기).
  - 표시: `ElementHud.uxml/uss/cs` — 층 암시 아래 날씨 한 줄(`floor-hint-weather`) + 전투 중 화면 위 가운데 상시 표시(`floor-weather`, 이름은 죄종 색).
- [x] **층 날씨 데이터(MCP execute_code, 씬 저장):** perFloor = base/6 (7층 2배). 탐욕 "황금빛 탐닉" GainDown .3 / 교만 "오만한 고독" HealDown .5 cap .9 / 색욕 "분홍빛 안개" Vision .3 tint (.52,.18,.33,.88) / 시기 "질투의 눈길" CritDown .5 cap .9 / 식탐 "끝없는 허기" Drain .005 extra .01 / 분노 "끓는 분노" DamageTakenUp .25 / 나태 "늘어지는 잠기운" MoveDown .2. (교만·시기는 7층 2배면 100%가 돼서 cap .9로 막음 — 사용자 확인 필요)
- [x] **예언 2단 룰렛:** `Profile.cs`의 `Gear.RankWeight`(rankWeights) → `Gear.SetWeight`(`SetDef.weight` × 예언 세트면 (1+`gear.fateSetBonus`)) → `PickWeighted(…, Element fate)`: 1번 룰렛 = 후보가 남은 등급마다 등급 가중치 한 칸, 2번 룰렛 = 그 등급 안 세트 가중치. 등반 중 뽑기만 예언을 씀(`Combat.FateSet(r)`: 쉬어가기 탑, 탑 다시 굴리기, 정예 조각 드롭, 쉬어가기 NPC 조각). 재봉실 상점·재봉실 NPC는 예언 없음. 데이터: 세트 7개 weight 1, `gear.fateSetBonus` 2.
- [x] **예언 문구(MCP):** `hub.fateText` "…죄종 하나를 예언합니다. 다음 등반 동안 그 세트 조각이 더 잘 나옵니다", 죄종 `fateLine` 끝 "첫 층은 X란다" → "X의 조각이 네 손에 감겨 올 거란다."
- [x] **예언 카드 코드:** `Main.uxml` `fate-world/fate-badge` + `Main.uss` `.fate-badge*`, 새 파일 `UI/GameUI.FateBadge.cs`(`UpdateFateBadge`: 세트 색 종이·테두리, 가장 높은 등급 조각 아이콘, 톡 튀어나옴, 둥실), `GameController.TickFateBadge`(재봉실 Lobby 화면·예언 읽음·창 없음일 때 캐릭터 발밑 기준). 데이터 `hub.fateBadgeTag` "예언", `fateBadgeText` "세트 조각 확률 +{1}%", `fateBadgeOffset` (34,−36), `fateBadgePop` .45.
- [x] 컴파일 통과(2026-11-25).
- [x] **테스트(2026-11-25 15시대, 이어받은 메인 세션):** `PiecePicksFollowRankWeights`(2단 룰렛 등급 비율), `FateBoostsProphesiedSet`(예언 세트 ×3), `FateCarriesIntoRun`(1층 무작위, 등반이 예언을 들고 감), `NoAffinityMultiplier`, `FloorWeatherScalesWithFloor`, `GluttonyHungerDrainsButNeverKills`(BeginFloor 뒤 매 틱 적을 치우고 허기만 봄). **EditMode 76개 통과.**
- [x] **플레이 확인:** 예언 카드(재봉실 캐릭터 오른쪽 위, '예언 / 색욕 / 세트 조각 확률 +200%') `Temp/Shots/w24_fate_badge(_zoom).png`, 색욕 4층 분홍 안개 + 암시 아래 '분홍빛 안개 — 시야 -45%' `w24_lust_a.png`, 탐욕 3층 상시 표시 `w24_greed_bar.png`, 보스 라운드 `w24_boss_bar.png`. 콘솔 오류 없음. 프로필은 `Temp/profile_backup_24main.json`에서 되돌림.
  - 고친 것: 상시 날씨 표시(`floor-weather`)가 타이머 판 뒤에 깔려 가려짐 → `top: 112px`(타이머 아래), 보스 라운드는 `.boss` 클래스로 `148px`(보스 체력 막대 아래). `ElementHud.cs`가 `roundKind == Boss`일 때 클래스를 붙임.
- [x] 커밋 (fate-cel-anim 의 프레임 루프 코드 `FateOrbView`·`GameUI.FateShow`·`tools/fate_loop_prompts/` 도 같이 들어감 — 프레임이 없으면 옛 영상으로 돌아가므로 안전).
- [x] **예언 카드 제거 (2026-11-26, 사용자 "별로임 제거해"):** `GameUI.FateBadge.cs`(+meta), `GameController.TickFateBadge`, `Main.uxml` `fate-world/fate-badge`, `Main.uss` `.fate-badge*`, `HubData.fateBadgeTag/Text/Offset/Pop` 지움. 예언 효과(세트 가중치 ×3)는 그대로. 씬에 남은 옛 필드 값은 다음 씬 저장 때 사라짐.
- [x] **소리 단추 꺼짐 표시 (2026-11-26):** 재봉실 오른쪽 위 ♪ 단추(`Main.uxml` `sound`, 클래스 `sound-button`)에 자식 `sound-slash`(빗금, 45도) 추가. 끄면 `.muted` → 빗금이 보이고 음표가 살짝 흐려짐(`Main.uss`). `GameController.ToggleSound` → `GameUI.SetSoundMuted`. 확인 `Temp/Shots/w24_sound_compare.png`(켬/끔). 주의: 플레이 중 USS 를 다시 가져오면 UIDocument 가 새로 지어져 GameUI 가 옛 root 를 들고 있게 됨 → 플레이를 다시 켜고 확인할 것.
- [x] **환경설정 창 (2026-11-26, 사용자 "esc 누르면 환경설정, 음악 막대로 껐다 켰다 음량, 키보드 설정, 그래픽 설정"):** 열린 창이 없을 때 Esc → `dialog-settings`(Main.uxml, 모양 `UI/Settings.uss`). 등반 중에는 일시 정지 창을 겸함(옛 `dialog-pause` 지움, 계속하기·귀환 단추가 아래에, Opened id = "settings"). 탭 3개:
  - 소리: 전체 음량(AudioListener.volume, 막대 0 = 꺼짐, ♪ 단추로 끄면 직전 음량을 기억했다 되돌림) + 효과음(`SoundBank.Volume`). **배경 음악은 게임에 아직 없음** — 생기면 줄 하나 더.
  - 조작: 14개 행동(`KeyAction`: 이동 4, 대시, 상호작용, 재봉 상자, 조각 돌리기, 바로 등반, 포션 1~5) 다시 정하기. 칸을 누르고 키를 누름, Esc 취소, 이미 쓰는 키면 서로 바꿈, 고정 키(Esc, F1, 윈도 키, 보조 키) 거부, '기본값으로'. 방향키·숫자 패드·Num Enter 는 늘 같이 먹는 고정 보조 키(`altKeys`). 마우스(사격·당기기)와 Esc 는 고정.
  - 그래픽: 화면 모드(전체 화면 / 독점 전체 화면 / 창 모드), 해상도(모니터 목록, 1280×720 이상), 수직 동기화, 최대 프레임(30~240, 제한 없음; 수직 동기화가 켜지면 잠김), 화면 흔들림 0~100%(`CameraRig` × `Settings.Shake`). 에디터에서는 화면 크기를 건드리지 않음(빌드에서만 `Screen.SetResolution`).
  - 코드: `Data/SettingsData.cs`(KeyAction, KeyBind, SettingsConfig = 기본값·기본 키·보조 키·창 문구), `Game/Settings.cs`(저장 PlayerPrefs `TOD.settings.v1` JSON, `Pressed/Held/KeyName/Relabel/Bind/Reserved`), `Game/GameController.Settings.cs`(적용, 열고 닫기, `MoveKeys`), `UI/GameUI.Settings.cs`(탭, 막대, ◀▶, 키 받기). 모든 키 입력(`ReadKeys`, 포션, 전투 이동, 재봉실 걷기·대시)이 `Settings` 를 거침.
  - 키 안내 글자: `Settings.Relabel` 이 문구 속 기본 키 낱말(WASD, Space, E, I, R, Enter)을 바꾼 키로 한 번에 바꿈(E↔I 처럼 맞바꿔도 안 섞임, 'IRA' 같은 낱말 속 글자는 안 건드림, 숫자는 안 바꿈). 쓰는 곳: 재봉실 아래 안내, 계단·제단·상인 꼬리표(`PropLabel`), 증강·재봉 상자 안내, 미래 보기 안내, `.keyed` 라벨(시설 꼬리표 E), 전투 `controls-hint`, 포션 칸 숫자.
  - 데이터(MCP, 씬 저장): `GameDatabase.settings` 기본 음량 1/1, 수직 동기화 켬, 프레임 목록 30·60·120·144·165·240·0, 흔들림 1, 기본 키 WASD/Space/E/I/R/Enter/1~5.
  - 테스트 `SettingsTests` 5개(기본값, 맞바꿈, 문구 바꾸기, 저장·다시 읽기, 고정 키). 테스트 asmdef 에 `Unity.InputSystem` 추가. 플레이 확인: `Temp/Shots/w24_settings_sound.png`, `_keys.png`(대시 '키를 누르세요', 상호작용 Q 로 바꾸자 아래 안내가 'Q 살펴보기'), `_video2.png`, `_run.png`(등반 중), `_muted_zoom.png`(음량 0 → 두 ♪ 모두 빗금, 다시 켜도 저장값 0 유지). 실제 키를 눌러 받는 것은 에디터가 뒤에 있어 입력이 안 들어가 못 봄 → 사람이 확인 필요.
- [x] **당기기 프레임 스톱 (2026-11-26, 사용자 "모션에 프레임 스탑 넣어서 타격감, 줄 당길 때"):** 원래 당기기 `freeze` 동안 시뮬레이션만 멈추고 이펙트·몬스터 몸짓은 계속 움직여서 멈춤이 안 읽혔음. 이제 맞힌 당기기(와 보스 마지막 베기)는 `hitStopLead`(.035초) 동안 베기 섬광·숫자·주인공 당기는 자세가 흘러 맞는 순간에 닿고 → 이펙트, 주인공, 몬스터, 그림 시계(`GameController.frameClock` → `ArenaRenderer.Render` clock, 장식·드롭·몬스터 몸짓)까지 전부 멈춤 → 풀림. 카메라 흔들림만 진짜 시계로 계속(`Render(..., shakeClock)`). 멈춤 시간 = 기존 식 × `hitStopScale`(1.2) → 1타 약 .115초, 상한 .2초, 결박 +.1초. 바늘 박힘(.035초) 같은 짧은 멈춤은 예전대로.
  - 코드: `RunState.frameStop/frameLead/FrameHeld`, `Combat.BeginFrameStop`, `Combat.Update` 의 freeze 분기, 데이터 `FeelConfig.hitStopLead/hitStopScale`(MCP). 테스트 `PullFrameStopHoldsEffects`. 플레이 확인: 멈춤을 길게 늘려 두 번 찍은 그림이 같음(20 넘게 바뀐 픽셀 0), 멈춘 장면 `Temp/Shots/w24_hitstop_h1_zoom.png`(베기 섬광 + 하얀 적 + 3 HIT). 손맛은 사람이 해 보고 `hitStopScale`/`hitStopLead` 다듬기.
- [x] **해상도·화면 비율 맞춤 (2026-11-26, 사용자 "창모드, 전체화면, 해상도가 바뀔 때 비율 안 깨지고 맞게 변형"):** 화면 모드는 위 그래픽 탭. 비율:
  - UI: `PanelSettings` Screen Match Mode = **Expand**(기준 1920×1080). 논리 화면이 늘 1920×1080 이상이고 고르게 커지거나 줄어듦(찌그러짐 없음), 넓은 화면은 옆, 높은 화면은 위아래가 넓어짐. 예전 Match .5 는 4:3·16:10 에서 논리 너비가 1920 아래로 줄어 옆 요소가 겹칠 수 있었음.
  - 카메라: `CameraRig.referenceAspect` 16:9(MCP). 좁은 화면(4:3, 16:10)은 기준 너비가 다 보이게 멀어지되 방(bounds) 높이는 안 넘음, 넓은 화면(21:9)은 높이 그대로 옆이 더 보임(재봉실·다락은 방 전체가 보이고 양옆 어두운 테두리가 넓어짐). 16:9 는 그대로. `CameraRig.Zoom` 이 이 맞춤을 포함하므로 PostFX 캔버스 높이도 맞음.
  - 전투 가장자리 그늘(`BackgroundView.shade`)이 21:9 에서 옆에 밝은 띠를 남기던 것 → 보이는 영역만큼 늘림.
  - 창 모드에서 창 크기 조절 가능(`PlayerSettings.resizableWindow` = true), 크기를 바꾸면 UI·카메라가 바로 맞춰짐.
  - 확인(에디터 게임 창을 고정 크기로 바꿔 찍고 원래대로 되돌림): `Temp/Shots/w24_res_4x3_hub.png`, `w24_res_21x9_hub2.png`, `w24_res_arena_compare.png`(21:9·4:3 전투), `w24_res_21x9_arena2_small.png`(띠 없어짐). 빌드에서 실제 전체 화면·해상도 바꾸기는 아직 안 해 봄.
- [x] **재봉실 앞뒤 가림 (2026-11-26, 사용자 "단추 뒤로 가면 캐릭터가 가려지게"):** 2D 렌더러는 Y 사용자 축으로 정렬하는데 시설 그림(상인 단추, 탑 문, 다락, 일기 게시판)은 가운데 피벗이라 그림 가운데 높이로 정렬됨 → 상인 발보다 조금 뒤에 서도 주인공이 앞에 그려졌음. `HubView.Tick` 이 매 프레임 시설 발밑 높이와 주인공 발밑(리그 원점)을 비교해 `sortingOrder` 1(앞) / −1(뒤). 그림 가져오기 피벗은 안 바꿈(전투 상인 그리기가 가운데 피벗을 씀). 확인 `Temp/Shots/w24_sort_compare.png`(뒤 = 단추에 가려짐, 앞 = 주인공이 위).
- [x] **대시 끝 몸 뜸 (2026-11-26, 사용자 "점프 끝날 때 살짝 몸이 뜨는 거 프레임 분석"):** 1/60초 측정(재봉실 `HubView.Tick`, 리그 원점·발바닥·머리 높이 px): 이동은 .17~.18초에 멈추는데 떠오름(`HeroView.Hop`)이 대시 자세 길이 .29초에 걸쳐 있어서 멈춘 순간 14px 떠 있고 제자리에서 .1초 동안 내려앉았음(달리며 대시하면 속도 0 인 순간이 가장 높음). → 떠오름 구간 = `feel.dashDuration` + `visual.dodgeHopLand`(새, .03초, MCP). 결과: 꼭대기 .10초(15px), .183초 1.9px, .20초 땅(이동 멈춤과 같이), 그 뒤 머리 .4px 만 정리. 전투도 같은 함수.
  - 전: `root 0 1 3.4 6.2 9.1 11.6 13.6 14.8 15.0 14.2 12.5 10.1 7.3 4.4 1.9 0.1 0` / 후: `2.0 5.3 8.9 12.1 14.2 15.0 14.2 12.1 8.9 5.3 2.0 0 …` (속도 1828 → 80(.167초) → 2(.183초)).
- [x] **히트스톱 줄임, 회피 문구 (2026-11-26, 사용자 "히트스탑 좀 줄이고", "회피! 말고 영어로, ! 빼"):** MCP 데이터만: `feel.hitStopScale` 1.2 → .75(1타 약 .07초, 상한 약 .13초), `bind.freezeBonus` .1 → .06, `messages.dodge` "회피!" → "DODGE"(피해 숫자 그림 글꼴엔 영문이 없어 UI 글꼴로 그려짐, 예전 한글과 같음). 씬 저장.
- [x] **전투·로비 캐릭터 셰이더 차이 (2026-11-26, 사용자 "전투와 로비에서 캐릭터에게 각기 다른 셰이더가 적용된 것처럼 보임"):** 주인공 그림·재질·코드는 같고, 전투에서만 켜지는 화면 후처리(`PostFX.shader`, `_TOD_Enabled`)가 원인. 단계별로 끄고 찍어 비교(`Temp/Shots/w24_look_compare.png`: 재봉실 / 전투 지금 / 잉크 0 / +톤 0 / +종이 0) → **잉크 외곽선(밝기 Sobel 경계 어둡게)** 이 주인공의 촘촘한 결을 얼룩덜룩한 먹선으로 바꾸는 주범, 색 보정은 채도만 조금.
  - 새 `Data/PostFxData.cs` `PostFxLook`(ink, tone, paper, vignette, 0~1, 1 = 예전) → `GameDatabase.postFx` → `GameController.ApplyPostFx` 가 `_TOD_Look` 전역값으로. 셰이더는 각 단계에 곱함(비네트는 욕망이 높을 때 붉게 조이는 건 그대로).
  - 값(MCP): ink **0**, tone **.5**, paper 1, vignette 1. 전투 장면 전체(몬스터, 소품)도 먹선이 빠짐 — 더 진한 분위기를 원하면 tone 을 올리면 됨.
- [x] **재봉실 구석 가구 (A안) + 새 재봉실 배경 (2026-11-26, 사용자가 추천안 수락):** NPC 가 빈 바닥에 서 있던 것을 각자 가구 앞에 세움.
  - 가구 5종(Codex, `tools/codex_prompts/hub_corners.txt`, 참고 `hub_facilities2.png`·`hub_room2.png`·NPC 줄 세운 그림 `art_src/raw/hub_corners_npcs_ref.png`) → `art_src/raw/hub_corners.png` → `python tools/bake_hub_corners.py` → `Assets/sprites/hub_corner_{nun,ghost,cart,rat,doll}.png`(방 빛 비네트, 가져오기 설정은 `hub_attic` 복사). 수녀 = 기도대·촛대·바늘 묵주 선반, 촛불 유령 = 녹은 초 가득한 장식장, 단추 = 바퀴 달린 노점 수레(차양·단추 줄·초롱), 쥐 = 보따리·골무 진열 상자, 인형 = 장난감 상자·주사위 탁자.
  - 배치(바닥 좌표, 발밑): 뒷벽 = 사다리 225 · 기도대 365 · 탑 문 500 · 장식장 640 · 게시판 775. 수녀 (450, 310), 유령 (585, 300) 은 가구 앞. 쥐 (210, 625) + 좌판 왼쪽, 단추 (815, 590) + 수레 뒤 오른쪽, 인형 (790, 805) + 장난감 구석 오른쪽 아래. 가구는 그 NPC 를 만났을 때만 나옴(상인 수레는 늘).
  - 새 배경 `hub_room3`(Codex `hub_room3.txt`, 배치 그림 `art_src/raw/hub_layout3_ref.png`): 가구 자리 벽을 비우고(옛 선반·등불 치움, 등불은 게시판 오른쪽 89%로), 자리마다 바닥 그림자, 쥐·상인 자리 매트, 인형 자리 나무 블록. 데이터 `hub.backdrop` = hub_room3 (옛 hub_room2 는 남김).
  - 코드: `HubData.HubProp`(sprite, offset, height, flip, block, blockOffset, shadowSize, shadowOffset) + `HubFacility.props`. `HubView`: 시설 템플릿·그림자·드리운 그림자 복제로 그림(`PaintProp`, `TickProps`), 시설이 보일 때만 켜짐, 방 빛 곱함, 걸음 막기(`Push`), 드리운 그림자(`Cast` 로 묶음). 앞뒤: 시설·가구·**NPC 리그도** 발밑 높이로 주인공 앞(1)/뒤(−1).
  - 확인: `Temp/Shots/w24_corners_all.png`(모두 만남), `w24_corners_none.png`(아무도 안 만남 — 뒷벽 빈 벽, 왼쪽 빈 매트), `w24_corners_final.png`(수녀 살짝 옮김, 수레 뒤에 서면 주인공 가려짐). EditMode 91개 통과(다른 세션 테스트 포함).
  - `tools/bake_hub_art.py` 는 함수만 가져다 쓰도록 굽는 부분을 `__main__` 아래로 옮김(동작 같음).
- [x] **쉬어가기 상인 단추가 엄청 커져 위아래로 출렁이던 것 (2026-11-26, 사용자 신고):** 프레임 스톱 작업에서 `ArenaRenderer.Render` 의 clock 이 그림 시계(`frameClock`, 재봉실에서는 안 흐르고 멈춤 동안도 섬)로 바뀌었는데, `MerchantTalk` 의 `MoodStart`·`LineStart` 는 진짜 시계(`GameController.Clock`)로 찍힘 → `Pose(frameClock)` 의 경과 시간이 −(재봉실에 있던 시간)이 되어 튐 트윈 `(1−u)` 가 폭주(배율 −4.6~6.5배, 뒤집힘). → `DrawMerchant` 가 Render 의 진짜 시계(`realClock` = shakeClock)로 자세 계산. 데이터 변경 없음. 확인: 플레이에서 시간 차 12.5초일 때 옛 배율 6.52/−4.59 → 새 .88~1.08, `Temp/Shots/w24_merchant_fix.png`(원래 크기). 프로필 `Temp/profile_backup_merchantfix.json` 에서 되돌림. 같은 짝(진짜 시계 시작값 + 그림 시계)을 쓰는 곳은 더 없음(NPC 는 차이만 씀).
- [x] **넓은 재봉실 + 수녀 감실·유령 제단 (2026-11-27, 사용자 "수녀·촛불 유령이 문앞에 서 있음, 모이라처럼 방을 만들거나 자연스러운 객체를, 방이 옆으로 가면 확장되게"):** 방을 가로 2배(캔버스 2000 x 667)로 넓히고 카메라가 옆으로 따라감(코드 변경 없음 — `CameraRig.Apply` 가 이미 `backdropRect` 안에서 주인공을 따라감).
  - 배경 `hub_room4`(3072x1024): Codex 세 장. 가운데 `hub_room4_center`(hub_room3 을 옆 비네트 없이, 문 양옆 벽 촛대 한 쌍, 오른쪽 창을 85~92% 로) + 왼쪽 날개 `hub_room4_left`(수녀 기도 감실: 뾰족 아치, 스테인드글라스, 깃발 둘, 러너 카펫, 바닥 초, 자수 틀·가위) + 오른쪽 날개 `hub_room4_right`(유령 추억의 벽: 얼굴 없는 초상화 액자들, 녹아내린 초 선반, 바닥 초 무리, 둥근 깔개). 양옆은 가운데 반쪽을 붙인 입력(`*_in.png`)을 이어 그리게 함. 합치기 `python tools/bake_hub_room4.py [pads]`(위상 상관 맞춤 + 색 맞춤 + 가장자리 108px 섞기 + 양 끝 비네트). 프롬프트 `tools/codex_prompts/hub_room4_{center,left,right}.txt`. 가져오기 설정은 hub_room3 복사(최대 4096).
  - 데이터(MCP, 씬 저장, 스크립트 `tools/hub_room4_wire.cs`): `hub.backdrop` hub_room4, `backdropRect` (0,0,2000,667), `walk` (70,205,1860,645), 시작 (1000,560), 귀환 (1000,290), 다락 귀환 (725,275), 줌 1.06 그대로(.95 는 벽 위쪽이 잘림). 옛 시설은 +500: 탑 문 1000, 사다리 725, 게시판 1275, 상인 (1315,590), 쥐 (710,625), 인형 (1290,805). **수녀** (300,345) + 기도대 (200,200, 감실 안), **촛불 유령** (1740,355, 둥근 깔개 위) + 장식장 (1775,200, 초상화 벽 사이).
  - 확인: `Temp/Shots/hubrooms_before.png`(옛: 수녀·유령이 탑 문 앞), `hubrooms_left3.png`, `hubrooms_center2.png`, `hubrooms_right2.png`. EditMode 91개 통과, 콘솔 오류 없음. 프로필 `Temp/profile_backup_hubrooms.json` 에서 되돌림. 옛 hub_room3 은 남김.
  - (같은 날, 사용자 "단추 눈 인형이랑 단추가 너무 붙어 있음") 인형을 (1290,805) → (1560,790) → 사용자 "더 끝으로" → **(1760,790)**, 장난감 상자는 따라서 1865(오른쪽 끝 구석, 유령 제단 아래). 확인 `Temp/Shots/hubrooms_doll_far.png`.
  - 남은 것: 사람이 걸어 다니며 본 느낌(카메라는 즉시 따라감, 부드럽게 하려면 CameraRig 에 따라가기 보간 추가). 바닥에 구운 장난감 블록 두 개는 옛 인형 자리(상인 아래)에 남아 있음.
- [ ] 사용자 확인 필요: 교만·시기 cap .9, 사람이 직접 한 플레이 느낌(식탐 허기 속도, 색욕 시야 7층 60%).
- **다른 세션 (2026-11-25 15:45 확인, 두 세션 모두 앱 목록에서 사라짐):** `fate-cel-anim` — 프레임 루프 코드 끝, Claude in Chrome 연결 대기로 그림 생성 멈춤(사용자가 15:30 연결함). `data-tables` — 사용자 답(범위 **밸런스만**, 하나뿐인 설정 묶음은 **세로 키·값**(group | key | type | value), **내보내기만**(가져오기 도구 없음))을 받고 데이터 구조를 훑다가 5시간 한도로 멈춤. **만든 파일 없음** — 처음부터 다시(`기획서/데이터테이블.xlsx`, 스크립트 `tools/`, 자료형 int/string/float/enum, 효과는 effect + value + value_type, `enums` 시트).
### 24차-fate-cel-anim (미래 보기 구슬 속 셀 애니 루프) — 완료 (2026-11-26 16:45, 7죄종 모두, origin/main 에 푸시)
- **사용자 결정 (최신이 위):**
  - (17:10) **두 단계로**: "메인 액션(창을 맞대는 데까지)을 하나, 그 뒤 불꽃만 일렁이는 반복(첫 장 = 액션 끝 장과 이어짐, 끝 장 = 첫 장과 이어짐)을 이어 붙여 반복만 계속. 앞으로 만드는 죄종도 메인 액션 + 루프 두 개를 이어서, 액션 뒤 루프가 E 누를 때까지 반복." → `FateLoop.intro`(액션, 한 번) + `frames`(반복). 파일 이름 `action_###` / `loop_###`.
  - (16:20~) **결투 액션 + 저속 셔터 + 스텝 프린팅**: "셔터 스피드 낮춘 연출로 액션 좀 더, 두 전사 대결을 스텝 프린팅 느낌으로 더 긴 템포. 첫 컷과 마지막 컷 연결." 템포 = **24장, 12fps 에 한 장을 2틱(초당 6장) = 4초**. 끝 = "피하고 돈 다음 다시 검을 맞부딪히고 뒤 불꽃들만 일렁거리며 끝나는 느낌". 잔상은 셰이더로 넣기.
  - (16:10) 화풍 = "강력한 붓터치와 실루엣, 디테일 줄이고 거칠게" (참고 `art_src/fate_loop/style_ref/`, 워터마크 있는 webp 는 ChatGPT 에 안 붙임) → `fate_loop.txt` [COMMON] 2판. 1번 장도 편집본으로(원본 키프레임은 구도가 어긋남).
  - (처음) 이야기 절정 한 순간 반복, 정사각 1:1, 자막 한 번 차례로 + 마지막 줄 남김, E로만 넘어감, 분노 먼저, 다운로드 허용. Flow 예약 작업 `tod-fate-8s-daily`는 이미 없음.
- **만드는 법:** 사용자 Chrome(Claude in Chrome)의 chatgpt.com(**Plus 계정**, 16:20 바꿈). 키프레임 = [COMMON] + 죄종 장면 + 저속 셔터 문장(`fate_loop.txt` [wrath 3판]) → 내려받아 frame_001 기준 그림으로 새 대화에 **첨부**("always edit THIS ATTACHED image") → 장마다 "Frame k - edit the attached frame 1 again ... Change only the action: {beat}". 페이지 JS(`todNew`)로 아직 안 받은 blob 을 `tod_<죄종>3_frame_###.png` 로 내려받음(Chrome 자동 다운로드 허용함) → `Downloads` → `art_src/fate_loop/<죄종>/frame_###.png`(1254²) → `python tools/bake_fate_loop.py <죄종>`(768²) → MCP: 가져오기 설정 + `FateOrbView.loops`(fps 12, ticks 2, ghost .45), 씬 저장.
  - 첫 장과 끝 장 잇기: 끝 무리(18~24, 맞댄 자세 + 불길만 일렁임)가 1번 원본과 자세가 달라져서, **1·2번을 24번을 첨부해 다시 뽑음**(맞댄 채 밀기 시작 → 세게 밀기). 이음매는 2→3(떨어짐) 액션 속으로 감. 옛 1·2는 `wrath/trial/`.
  - 주의: 한 대화에 프롬프트를 몰아 보내면 "문제가 발생했습니다"로 멈춘 적 있음 → 새 대화에 기준 그림 첨부해 이어 감. `todNew`는 오류 문구를 보면 'ERROR shown'. 입력은 `todFocus()`(보이는 ProseMirror 에 커서) → computer type → `todSend()`(aria-label '보내기' 단추가 켜지면 누름; Enter 는 그림이 막 끝난 때 안 먹힘). 한 번에 두 장씩(도구 시간 제한 약 90초). 멈춘 batch 는 TaskStop 뒤에도 입력을 이어 쳐서 다른 대화에 섞인 적 있음 — 멈춘 뒤엔 새 대화로.
  - ChatGPT 페이지는 위로 지나간 그림을 DOM에서 지움 → 개수로 고르지 말고 아직 안 받은 blob 주소로.
  - Plus 사용량(왼쪽 아래 '사용량'): 그림 약 30장 뒤에도 5시간 84%·주간 19% 그대로.
- **코드 (24차, 이 세션):** `FateLoop.intro`(한 번 도는 메인 액션, 끝 장 다음이 frames 첫 장, 첫 반복 장의 잔상은 액션 끝 장) · `FateLoop.ticks`(한 장을 붙잡는 틱 수, 1 = 예전처럼) · `ghost`(장이 바뀐 첫 틱에 앞 장이 밝은 쪽으로 겹치는 양, 붙잡는 동안 줄어듦). `FateOrbView.LoopFrame(out prev, out ghost)` → `FateOrb.shader` `_PrevTex`, `_Ghost`(`v = lerp(v, max(v, prev), ghost)`). 컴파일 오류 없음.
- **분노 (끝, 2단계):** 액션 `action_001~018`(옛 frame 1~18, 12fps 2틱 = 3초, 한 번) + 반복 `loop_001~012`(옛 24번 `loop_base.png`를 첨부해 전사·탑·하늘은 그대로, 불길만: 오른쪽 기울기 → 가장 높게 → 왼쪽 → 가장 낮게 → 다시 오름, 2초). 옛 19~24는 `trial/loop_v0/`, 낮던 loop_012 는 `trial/loop_012_low.png`. 게임 확인 `Temp/Shots/fate24_wrath4_play_sheet.jpg`·`.gif`(액션 한 번 뒤 7.5→9.5→11.5초 반복, 다시 안 나옴, E 로만 닫힘). 아래는 24장 1판 기록: `art_src/fate_loop/wrath/frame_001~024.png` + `key.png`(처음 키프레임) + `trial/`(시험판·옛 1·2). 장면: 맞댄 창 밀기(1·2) → 떨어짐(3) → 들어 올림(4·5) → 내려침·불꽃(6~8) → 밀쳐 일어섬(9) → 찌르기 준비·찌르기·피함(10~12) → 돌며 빠짐(13·14) → 돌아 휘두름(15) → 달려듦(16) → 다시 맞부딪침 불꽃(17) → 맞댄 채 불길만 일렁임(18~24). 장 사이 위치 어긋남 없음(위상 상관 0px). 옛 판: `wrath_v1/`(1판 구아슈 불꽃 5장, 커밋 051d7c6), `wrath_v2/`(2판 거친 화풍 불꽃 11장, 커밋 안 함).
  - 플레이 확인: `DevShowFate(Wrath)` → 2초 E → 8~10초 1/12초 간격 24장 캡처 `Temp/Shots/fate24_wrath3_play_sheet.jpg`·`fate24_wrath3_play.gif`(한 장 2틱, 바뀐 첫 틱 잔상, 22→24→1→2 이음매 매끄러움). 19초에도 열림, E 뒤 닫힘. 콘솔 오류 없음. 미리보기 `fate_wrath3_loop24.gif`(4초), 모아 보기 `fate_wrath3_sheet24.jpg`, 이음매 `fate_wrath3_seam.jpg`. 프로필 되돌림, 잠금 풀어 둠.
- **6죄종 자동 실행 (17:30~):** 프롬프트는 `tools/fate_loop_prompts/sins_v3.json`(style, action_tpl, loop_tpl, loop_phases, 죄종마다 key/ambient/action 16). 페이지에 `todRunner()`(정의: 이 절의 기록 대신 세션 기록. 요지 = ProseMirror 에 `execCommand('insertText')` → '보내기' 단추 → 새 blob 기다림 → `a.download`)를 넣고 `todRun([{name,text}])`를 기다리지 않고 띄운 뒤 다운로드 폴더를 지켜봄. 상태는 `window.todStatus`. SPA '새 채팅' 단추로 대화를 바꾸면 함수가 남음(주소 이동은 지워짐). 다운로드 → `sh tools/fate_collect.sh` → `art_src/fate_loop/<죄종>/`. 키프레임 6장 한 대화에서 받음(`Temp/Shots/fate24_keys6.jpg`, 분노보다 파스텔이 부드러움).
- **진행 (2026-11-26 15:00, 세션 fate-6sins):** 한도 14:18 풀림 → Codex 두 줄 동시 실행(줄 A: 교만 반복 → 식탐 반복 → 색욕 액션·반복, 줄 B: 탐욕 반복 → 시기 액션·반복 → 나태 액션·반복, 한 장 약 2분). **교만 끝**: 액션 16 + 반복 12, 굽고 MCP 로 `FateOrbView.loops`(Pride, fps 12, ticks 2, ghost .45) 넣고 씬 저장, 플레이 `DevShowFate(Pride)` → E → 액션 뒤 16초에도 loop_009 반복, 콘솔 오류 없음(`Temp/Shots/fate24_pride_b/c.png`, 반복 모아 보기 `fate24_pride_loop12.jpg`). Codex 장은 1024²(ChatGPT 장은 1254², 굽기에서 768² 로 맞춤). 프로필 백업 `Temp/profile_backup_fate6.json`.
- **진행 (2026-11-26 15:00, 메인 세션, 사용자 "다른 작업들도 세션 분할해서"):** Codex 줄 A·B(이전 세션 scratchpad `chainA.sh`/`chainB.sh`, pid 1220/1222)는 그대로 돌게 둠. **탐욕** 액션 16 + 반복 12 받음, 장 검사 통과, 구움(`Assets/Art/Fate/greed/`). **탐욕 끝**(15:20, 사용자가 플레이 정지 허락): MCP 로 `FateOrbView.loops`(Greed 16/12, fps 12, ticks 2, ghost .45) 넣고 씬 저장 → 플레이 `DevShowFate(Greed)` → E → 액션(`Temp/Shots/fate24_greed_a.png`) 뒤 반복(`fate24_greed_b.png`) 돌고, 콘솔 오류 없음. 15:14~ 사용자가 Codex 한도 초기화 → 시기 줄(chainB2)·색욕 액션 5~16(앞 장 참고, 메인 세션이 띄움) 바로 다시 돎. 세션 나눔: `fate-gluttony-lust`(local_554db2d3-03a2-45e2-a94a-4af593a7bb7c, 줄 A 식탐 반복·색욕) / `fate-envy-sloth`(local_e02453c9-b471-465c-a93e-4e672094929a, 줄 B 시기·나태). 각 세션은 자기 그림만 커밋, `Main.unity`·HANDOFF 는 메인 세션이 모아 커밋. 연결 스크립트는 `tools/fate_wire.cs`(`__sin__`/`__Sin__` 바꿔 MCP `execute_code`, CodeDom 용으로 람다).
- **식탐·색욕 끝 (2026-11-26 16:30, 세션 fate-gluttony-lust):** **식탐** 액션 16 + 반복 12 버린 장 없음(반복에서 왕 자세 그대로, 12→1 이음매 매끄러움 `Temp/Shots/fate24_gluttony_seam.jpg`, 모아 보기 `fate24_gluttony_action_sheet.jpg`·`_loop_sheet.jpg`). **색욕** 액션 1~4(ChatGPT) + 5~16(Codex): 처음 5~16 을 앞 장 참고 사슬로 뽑았더니 장마다 "slow-shutter smear" 가 쌓여 007 부터 인물이 줄무늬로 녹고 013~016 은 사람이 안 보임 → 007~016 은 `art_src/fate_loop/_bad/lust_codex_chain_drift/` 로 빼고 **참고 그림을 고정해** 다시(7~12 = action_005, 13~16 = action_001; 스크래치 복사본 `run_fate_fixed.sh`, `run_fate.sh` 는 안 고침). **앞 장 사슬 참고는 쓰지 말 것.** 반복 12 는 action_016 참고, 버린 장 없음(loop_008 은 가장 어두운 차례라 리본만 흐려짐, 12→1 차이 작음). 모아 보기 `fate24_lust_action_sheet.jpg`·`_loop_sheet.jpg`. 구움 → MCP `FateOrbView.loops` 에 Gluttony·Lust(16/12, fps 12, ticks 2, ghost .45) → 씬 저장. 플레이 `DevShowFate` → E: 식탐은 6.3초 뒤 loop_10, 20.9초 뒤에도 반복 중(`fate24_gluttony_a-1.png`·`_b.png`), E 로 닫힘. 색욕은 8.8초 뒤 loop_1(세 바퀴째), 23.7초 뒤 loop_7(`fate24_lust_b.png`·`_c.png`). 콘솔의 "PlayerLoop called recursively" 오류 5개는 동기 `manage_camera screenshot` 때문(비동기 찍기로는 0개, 게임 코드와 무관). 프로필 `Temp/profile_backup_fate_gl.json` 에서 되돌림.
- **시기·나태 끝 (2026-11-26 16:40, 세션 fate-envy-sloth):** **시기** 액션 1~8(ChatGPT) + 9~16(Codex). Codex 가 key.png 를 참고로 뽑은 009~012 는 key 자세로 되돌아가(008 의 덩굴에 삼켜진 잔치가 안 이어짐) `art_src/fate_loop/_bad/envy_codex_from_key/` 로 빼고, 줄 B 를 멈춘 뒤 **action_008 을 참고 그림으로** 다시 뽑음(스크래치 복사본 `run_fate_ref.sh` + `FATE_REF`, `run_fate.sh` 는 안 고침). 014 는 008 자세로 튀어 `_bad/envy_action_014_poseback.png` → action_015 를 참고로 다시. loop_008 은 너무 어두워(밝기 69, 이웃 87~100) 다시 뽑았으나 같은 정도로 나와 그대로 둠(교만 반복도 90↔144 폭). **나태** 액션 16 + 반복 12 모두 Codex(어제 ChatGPT 의 action_005 는 차례가 어긋나 `_bad/sloth_chatgpt_action_005.png`), 버린 장 없음, 반복에서 경비 자세 그대로. 구움 → MCP `FateOrbView.loops` 에 Envy·Sloth(16/12, fps 12, ticks 2, ghost .45) → 씬 저장(이제 일곱 죄종 모두). 플레이 `DevShowFate` → `AdvanceFate`: 시기 16.9초 뒤 loop_002, 나태 2.8초 뒤 loop_002·9.6초 뒤 loop_006(`Temp/Shots/fate24_envy_a/b.png`, `fate24_sloth_a/b.png`), 콘솔 오류 0. 프로필 `Temp/profile_backup_fate_es(2).json` 에서 되돌림(바뀐 것 없음). 커밋 bc0f3de(시기), b9b5225(나태).
- **진행 (2026-11-26 11:50):** 받은 것(`art_src/fate_loop/<죄종>/`): 교만 액션 16 + 반복 10, 탐욕 액션 16 + 반복 4, 식탐 액션 16, 시기 액션 8, 색욕 액션 4, 나태 액션 1. **ChatGPT Plus 하루 한도**(2026-11-25 18:40쯤부터, "내일 PM 2:18 이후") — **Codex CLI 도 같은 OpenAI 그림 한도**라 막힘("약 2시간 33분 뒤"). 14:20 이후 이어 뽑기. Codex 로는 `sh tools/codex_prompts/run_fate.sh <죄종> action|loop [시작] [끝]`(프롬프트 `tools/fate_prompt_codex.py`, 로그 `tools/codex_prompts/fate_logs/`). 망가진 장(다른 탭 초안이 섞인 색욕·나태·시기 첫 판, 두 실행기가 겹친 나태)은 `art_src/fate_loop/_bad/`. 같은 탭에서 todRun 을 두 번 띄우면 둘 다 돌아 장 이름이 섞이므로, 다시 띄울 땐 주소 이동으로 먼저 죽일 것.
- **7죄종 끝 (2026-11-26 16:45, 메인 세션):** 씬 `FateOrbView.loops` = 분노 18/12, 교만·탐욕·식탐·색욕·시기·나태 16/12(fps 12, ticks 2, 빈 장 없음) 확인, 씬·HANDOFF 커밋 후 푸시. 배운 것: Codex 액션을 key.png 로 뽑으면 키 자세로 되돌아가고, 바로 앞 장을 참고로 이어 뽑으면 흐림이 쌓여 인물이 뭉개짐 → 앞 무리의 또렷한 장 하나를 고정 참고로. `_bad/`, `wrath_v2/`, `tools/codex_prompts/fate_logs/` 는 커밋 안 함. 플레이 뒤 `Assets/Fonts/Jua/Jua_SDF.asset`(동적 글꼴 아틀라스)이 바뀌어 있었으나 커밋 안 함.
- **남은 것 (옛 계획, 끝남):** 6죄종: 키프레임 → 액션 약 16~18장(키프레임 첨부, 끝 = 멈춘 자세) → 액션 끝 장을 첨부해 반복 12장(인물 그대로, 배경 요소만 일렁임, 12→1 이어지게) → `bake_fate_loop.py` → MCP 로 loops(intro/frames) → 연결·플레이 → EditMode → 커밋. 게임 화면에서 구슬 그림이 보랏빛으로 물들고 대비가 낮아 보임(셰이더 rim·PostFX 물들임) — 다른 죄종에서 보고 판단.

- **세션 다시 띄움 (2026-11-25 15:50, 사용자 "세션 분할해서 작업하고 하나 잡아서 다시 만들어"):** `data-tables` = local_38f88f4e-d6ec-4c7f-a70b-f47cd99930ad(엑셀 처음부터, 위 결정 그대로), `fate-cel-anim` = local_6f025ed8-edd9-471d-981e-35223e519437(Chrome으로 분노 시험판부터). 각 세션이 자기 절을 적고 자기 파일만 커밋.

### 24차-data-tables (밸런스 데이터 엑셀 내보내기) — 완료 (2026-11-25)
- **결과:** `기획서/데이터테이블.xlsx` 28시트. 1행 열 이름, 2행 자료형(int / string / float / enum만, 회색), 3행부터 데이터, 머리글 굵게, 틀 고정 A3.
  - 시트: value_type(정의: 뜻, 계산식, 예시, 쓰는 열 — 2026-11-26 사용자 지적으로 맨 앞에 추가) · 설정(세로 group | key | type | value, 148행) · 라운드 · 컨셉 · 컨셉_적가중치 · 스폰 · 적 · 적_보스소환 · 죄종_날씨 · 보스 · 보스_패턴 · 보스_죄종공격 · 세트 · 세트_단계 · 세트_효과 · 등급 · 조각 · 조각_모양 · 증강 · 욕망 · 포션 · 포션_획득 · 상점 · 강화 · 강화_효과 · NPC · NPC_보상 · 일기_보상 · enums.
  - 효과류(세트 효과, 조각 능력치·고유 효과, 증강, 욕망, 포션, 층 날씨, 보스 죄종 공격, NPC 보상, 강화 효과)는 `effect` + `value` + `value_type`(flat / percent / multiplier / per_second / seconds / count / distance). **value 는 게임 값 그대로**(percent 0.3 = 30%, 증강 Multiply 는 multiplier). 세트 효과는 `scaling`(fixed / per_tier)도.
  - enum 은 값 이름으로 적고, 이름·번호·설명은 `enums` 시트(게임 enum 은 C# 소스에서 읽음 + 문서용 enum: DataType, ValueType, Scaling, SetEffect, BossSinAttack, DesireEffect, UpgradeEffect, RewardPlace, PotionSource).
  - 뺀 것(밸런스 아님): 화면 문구, 색, 이펙트·연출 시간, 그림, 소리, 배치 좌표, 맵 장식, 카메라. 배열은 행으로 펼침(라운드, 세트 단계, 조각 모양, 컨셉 가중치), 설정의 배열은 `key[i]`. bool(`bossDropsItem`)은 int 0/1.
- **다시 뽑기:** Unity MCP `execute_code` 로 `tools/dump_gamedb.cs` 본문 실행(읽기만, `Temp/gamedb_dump.json`) → `python tools/export_data_tables.py`. 스크립트가 자료형, enum 값, 열 수를 검사함. 새 필드·새 죄종·새 ItemEffect 가 생기면 스크립트의 표(SETTINGS, SET_EFFECT, ITEM_TYPE 등)에 줄을 더해야 함(모르는 값이면 KeyError로 멈춤).
- 가져오기(엑셀 → 게임) 도구는 없음(사용자 결정).

### 24차-hit-zoom (당기기 맞힌 순간 카메라 줌 펀치) — 완료 (2026-11-26)
- **요청:** 타격감 강화안 중 '줌 펀치'(사용자 수락, 세 세션 hit-zoom / hit-sparks / hit-audio 로 나눔). 당기기로 맞힌 순간 화면이 2~3% 확 다가갔다가 부드럽게 돌아옴, 결박·치명타면 크게, 타수가 많을수록 조금 더.
- **동작:** 당겨서 하나라도 맞히면 `Combat.Pull` 끝(반동 `kick` 옆)에서 `RunState.zoomPunch`(Timed: x = 세기, max = 다가감 + 돌아옴, done = 다가감 시간)를 만듦. 세기 = min(`zoomPunchMax`, `zoomPunchBase` + (타수−1) × `zoomPunchPerHit`) + 결박이면 `zoomPunchBind` + 치명타가 하나라도 있으면 `zoomPunchCrit`, 전체 상한 `zoomPunchCap`.
  - **프레임 스톱과 맞춤:** `Combat.Update` 에서 줄임. `frameLead`(.035초) 동안 다가가고(다가감 .04초라 멈추는 순간 최대의 99%), **멈춤(`FrameHeld`) 동안은 다 다가간 채 서 있다가**, 풀리면 돌아옴. 그래서 '쾅 → 정지 → 풀림'이 한 박자로 읽힘.
  - 곡선 `Combat.ZoomPunch(r)`(static): 다가감 ease-out(1−(1−t)²), 돌아옴 (1−u)²(처음 빠르고 끝이 부드럽게).
  - **카메라:** `CameraRig.Apply(..., punch)` 새 인자. 직교 크기 = `FitSize(...)` × (1 − punch × `Settings.Shake`). 화면 비율 맞춤(24차 `FitSize`) **뒤에** 곱해서 4:3·21:9 에서도 똑같이 다가가고(좁은 화면에서 방 높이 상한에 먹히지 않음), `Zoom` 에도 들어가 PostFX 캔버스 높이가 맞음. 환경설정 '화면 흔들림' 0 이면 줌 펀치도 꺼짐. 정화 줌아웃(`zoomPhase`)과는 곱해짐. 재봉실(`HubView`)은 안 씀(기본값 0).
- **데이터 (`FeelConfig`, MCP execute_code, 씬 저장):** `zoomPunchBase` .015 · `zoomPunchPerHit` .003 · `zoomPunchMax` .022 · `zoomPunchBind` .01 · `zoomPunchCrit` .008 · `zoomPunchCap` .035 · `zoomPunchIn` .04 · `zoomPunchOut` .2. → 1타 1.5%, 3타 2.1%, 결박(5가닥) 3.2%, 1타 치명 2.3%, 결박+치명 3.5%(상한). 전체 길이 약 .24초 + 멈춤 시간.
- **테스트:** `CombatTests.PullZoomPunch`(당기기 전 0 → 맞히면 생김, 1타 = 기본값, 3타 ≥ 1타, 결박 5가닥 > 4가닥, 치명타 > 1타, 멈춤 동안 값 그대로, 시간이 지나면 null·0). EditMode 88개 중 86 통과 — 실패 2개는 hit-audio 세션의 새 `HitAudioTests`(그 세션 데이터가 아직 씬에 안 들어간 때라 그쪽 몫).
- **플레이 확인 (2026-11-26 14:30):** 등반 시작 → 적 하나에 바늘 1·5개를 꽂고 `pullRequested`(리플렉션) → `GameController.Update` 를 직접 불러 프레임마다 기록. 1타(치명): 0 → .0049 → … → .0228(멈춤 시작, `orthographicSize` 2.95 → 2.883) → 멈춤 .072초 동안 그대로 → 풀리고 .0217, .0207 … 로 돌아옴. 결박 5가닥: 최대 .0317(2.95 → 2.857), 멈춤 .18초 동안 그대로. 그림 `Temp/Shots/w24_hitzoom_before.png` / `_peak.png` / `_compare.png`(왼쪽 당기기 전, 오른쪽 결박 당기기 멈춘 순간).
  - 같이 본 것: 당기기마다 콘솔에 `Invalid worldAABB / localAABB` 단언이 뜸. **줌 펀치 값을 0 으로 해도 똑같이 떠서 이 작업 때문은 아님**(당기기 경로의 새 코드 — 같은 때 들어온 바느질 타격 파티클 쪽으로 보임 — 확인 필요).
- 손맛은 사람이 해 보고 `zoomPunch*` 다듬기. 좀 더 '쿵' 하게 하려면 `zoomPunchBind`/`zoomPunchCap` 을 올리고, 어지러우면 `zoomPunchOut` 을 줄임.

### 24차-hit-sparks (당기기 바느질 타격 파티클) — 완료 (2026-11-26)
- **무엇:** 당기기(우클릭)로 맞힌 적마다 그 자리에서 바느질 조각이 터짐. 가운데 '툭' 종이 별 + 끊어진 홈질 땀(0번 칸이 가장 커서 프레임 스톱 동안 보임) + 조각 다섯 종류(실밥 토막, 솜 뭉치, 찢어진 천 쪼가리, 구멍 넷 단추, 바늘 반짝임)가 주인공 반대쪽 부채꼴(+ 일부 사방)으로 튀었다가 바닥(적 발밑)에 떨어져 멈추고 사라짐. 타수(이 당기기에서 그 적이 맞은 횟수)가 많을수록 더 많이·크게·빠르게, 터짐도 커짐. **결박**이면 개수 ×1.6, 크기 ×1.3, 빛 세게, 죄종 색(실의 죄종, 분노 폭주면 분노)으로 물듦.
- **그림 (Blender 5.3):** `tools/render_hit_sparks.py` → `Assets/Art/VFX/24/sew_<burst|thread|fluff|cloth|button|glint>.png` + `_glow.png`(흰색·밝은 회색, 잉크 외곽은 16차와 같은 #1b1517, 게임에서 색을 곱함). 가로 스트립 정사각 칸(burst 256px 10칸 한 번, 나머지 96px 8칸; glint 는 한 번, 나머지는 반복 = 도는 모습). 메타 `art_src/vfx/24/sheets.json`, 편집용 `art_src/vfx/24/hit_sparks.blend`.
  - 다시 뽑기: `"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P tools/render_hit_sparks.py -- C:/Project/TOD [burst|thread|...]`(전부 약 10초) → `python tools/preview_hit_sparks.py` → `Temp/Shots/w24_hitsparks_sheets.png`(흰색 / 크림 / 진홍 곱한 모습). 칸 수가 같으면 Unity 는 다시 가져오기만 하면 됨. 칸 수를 바꾸면 가져오기 설정(Sprite Multiple, 밉맵 끔, Clamp, Bilinear, 무압축) 뒤 `ProjectSetup.SliceFlipbook`(private, 리플렉션)으로 다시 자르고 `fx.sparks` 클립 frames/glow 를 다시 채움(이번에 MCP `execute_code` 로 한 것과 같음).
- **코드:** 새 파일 `Data/SewSparkData.cs`(`SewPiece`, `SewSparkConfig` + `Count/Scale/Speed/BurstSize`), `Sim/CombatSew.cs`(`SpawnSewSparks`: Fx 하나 `FxKind.Sew`, pop = 타수, bound = 결박, color = 결박일 때 죄종 색, angle = 주인공 반대쪽, lift = 적 높이 반, seed), `View/ArenaRenderer.Sew.cs`(`DrawSew`: 조각 궤적을 seed 와 효과 나이로 바로 계산 → 프레임 스톱 동안 Fx 시간이 서면 조각도 섬; 바닥 평면으로 drag 감속하며 퍼지고(Space.Proj 로 납작), 높이는 rise 로 튀었다 gravity 로 떨어져 바닥에 닿으면 멈추고 돌기도 멈춤; 빛 가산 → 본체 알파). 공유 파일은 한 줄씩: `RunState.FxKind` 끝에 `Sew`, `FxConfig.sparks`, `Combat.Pull` 맞은 적 루프에서 `SpawnSewSparks(...)`(베기 섬광 바로 앞), `ArenaRenderer.DrawEffects` 의 `case FxKind.Sew`.
- **데이터 (MCP, 씬 저장, `GameDatabase.fx.sparks`):** time .9 / burst size 120, burstTime .3, burstGrowth 14 / baseCount 6, perHit 3, maxCount 18, maxHits 6, sizePerHit .1, speedPerHit .08 / spread 1.1(라디안), omni .35, startOffset 14, fadeTail .35, glow .15, maxPieces 180 / 결박 bindCount 1.6, bindSize 1.3, bindSpeed 1.2, bindTint .75, bindGlow .5, bindWhite .15.
  - 조각 (크기 px, 비중, 속도 ±, rise, gravity, drag, life, 결박 물듦 배율, 색): 실밥 28, 3, 260 ±.4, 170, 900, 3.5, .85, 1, 크림 / 솜 26, 2, 170, 90, 260, 4.5, 1, .6, 흰색 / 천 26, 2, 230, 140, 650, 3.5, .9, 1, 베이지 / 단추 19, 1, 300, 220, 1200, 2.5, .9, .8, 아이보리 / 반짝임 34, 1.2, 120, 40, 200, 6, .45, .5, 흰색(한 번 재생).
- **확인:** EditMode 91개 중 89 통과 — 새 `SewSparkTests` 3개(데이터 채움, 타수·결박 배율, 당기기가 맞은 적마다 Sew Fx·결박이면 죄종 색) 통과. 실패 2개는 `HitAudioTests`(hit-audio 세션 데이터가 아직 안 들어감, 이 작업과 무관). 플레이: 등반 시작 → 적 셋(1타, 3타, 색욕 결박 5) 당김, 프레임 스톱을 잠깐 1.2초로 늘려(`Run.freeze`, 데이터는 안 바꿈) 찍음 `Temp/Shots/w24_hitsparks_stop.png`, 풀린 뒤 `_t1/_t2/_t3.png`, 확대 모음 `w24_hitsparks_zoom.png`, 분노 결박(glow 낮춘 뒤) `w24_hitsparks_wrath_t1.png`. 처음 glow .35 는 회색 안개처럼 보여 .15 로 낮춤. 프로필은 `Temp/profile_backup_hitsparks.json` 에서 되돌림, 잠금 풀어 둠.
  - 참고: 당기기 때 콘솔에 `Invalid worldAABB / localAABB` 오류가 찍히는데, sparks.time = 0 으로 끄고 당겨도 똑같이 나와 이 작업 것이 아님(다른 당기기 연출 쪽, 원인 미확인).
- **남은 것:** 실제 속도로 사람이 보는 손맛(개수, 퍼짐, 빛). 프레임 스톱 첫 장에서는 베기 섬광이 밝아 조각이 잘 안 보임 — 더 보이게 하려면 `startOffset`·burst size 를 올리기.

### 24차-hit-audio (당기기 타격음 여러 겹) — 완료 (2026-11-26)
- **무엇:** 당기기로 맞히면 합성음 `pull`(실 당기는 소리, 그대로) 위에 **겹**이 얹힘. (1) `hit_thud` 둔탁한 쿵(몸에 맞는 무게) + (2) `hit_tear` 천 찢김 + `hit_twang` 실 튕김 → 타수가 많을수록 볼륨이 오르고, 찢김은 2타마다 한 겹씩(최대 3) 조금씩 늦게 겹치고, **5타부터** `hit_boom` 깊은 둥이 붙음. (3) 강조음: 처치 = `hit_snip` 가위 싹둑(처치 2마리마다 한 겹, 최대 3) + 낮게 깐 쿵, 치명타 = `hit_crit` 바늘 반짝 핑(당기기마다 한 번, 2마리 이상이면 두 번), 결박 = 기존 합성음 `bind` + `hit_boom` 낮게. 겹마다 피치·볼륨을 매번 무작위로 흔듦(같은 소리 반복이 덜 지겨움). '마지막 타'는 막타 = 처치로 해석.
- **이벤트 (Sim):** `Combat.Pull` 끝(`r.combo = impacts` 아래)에서 `hit`(세기 = 타수), `pullkill`(처치 수), `hitcrit`(치명타 맞은 적 수). 결박은 원래 `bind`. `GameEvent.count` 추가, `Combat.Event(r, type, int count)` 오버로드. 기존 적마다 `crit` 이벤트(소리 없음, 줌 펀치 세션 줄)는 그대로 둠.
- **재생:** `SoundBank.PlayEvent(type, count, power)` — `GameDatabase.hitAudio.cues` 에 그 이벤트 겹이 있으면 겹들을, 없으면 예전처럼 `Play(type)`. 겹은 `SoundBank.voices`(MCP 로 만든 `GameController/SoundVoices/Voice0~13`, AudioSource 2D 14개)로 피치·볼륨·지연(`PlayScheduled`)을 넣어 냄. 다 바쁘면 차례로 가장 오래된 것을 끊음. `SoundBank.logCues`(평소 꺼짐)를 켜면 `[hit-audio] hit x6: hit_thud v1.07 p0.93 +0ms, …` 로그.
- **파일:** `Runtime/Data/AudioData.cs`(새: `SoundCue`, `HitAudioConfig`, `SoundCues.Plan`), `Runtime/Audio/SoundBank.cs`, `Sim/Combat.cs`·`Sim/RunState.cs`·`Data/GameDatabase.cs`(`hitAudio`)·`Game/GameController.cs`(Init·PlayEvent 각 한 줄), 테스트 `Tests/HitAudioTests.cs`(5개), WAV `Assets/Audio/Hit/hit_*.wav`, 생성기 `tools/make_hit_audio.py`.
- **값 (씬 GameDatabase, MCP execute_code):**
  - 소리 레벨(`sounds[].volume`, 샘플 꼭짓점 0.95 기준): thud .32, tear .16, twang .12, snip .2, crit .13, boom .3 (합성 `pull` 꼭짓점 .1 과 맞춤).
  - `hitAudio.countCap` 10. 겹(`cues`, trigger → sound: volume +perCount (max) ±jitter / pitch +perCount ±jitter / delay / copies):
    - hit → thud .85 +.07 (1.25) ±12% / 1 −.025 ±.06 / 0 · tear .7 +.06 (1.1) ±20% / 1 +.015 ±.12 / 8ms / 2타마다 +1겹 최대 3, 간격 28ms · twang .5 +.04 (.8) ±20% / 1 +.03 ±.1 / 15ms · boom(5타부터) .45 +.08 (.8) ±10% / 1.05 ±.05
    - pullkill → snip .9 +.1 (1.2) ±12% / 1 +.04 ±.08 / 30ms / 2처치마다 +1겹 최대 3, 50ms · thud .5 ±10% / .75 ±.05 / 25ms
    - hitcrit → crit .9 +.1 (1.1) ±10% / 1 ±.04 / 5ms / 치명타 수만큼 최대 2, 60ms
    - bind → bind(합성) 1 ±5% / 1 ±.03 · boom 1 ±10% / .9 ±.05
- **확인:** EditMode 91개 통과(새 HitAudioTests 5: 1타 = hit 세기 1·헛당기기 무음, 3마리 처치 = pullkill 3, 결박 = bind + hit 5, 치명타 강조는 당기기마다 한 번, 데이터가 실제 WAV 를 가리킴, 타수↑ = 겹·볼륨↑, 피치 흔들림 범위). 플레이(StartRun → 적 소환 + 실 꽂고 당기기)에서 로그·소스 상태로 1타 3겹, 6타+6처치 10겹, 결박5+치명 9겹이 각 Voice 에서 다른 피치로 재생됨. 파형 `Temp/Shots/w24_hitaudio_waves.png`(소리 6개), 섞은 모양 `w24_hitaudio_mix.png`(꼭짓점 1타 .30 / 6타+처치 .54 / 결박+치명 .88 — 안 찢어짐). **귀로는 못 들어 봄 — 사용자 확인 필요.**
- **들어 보고 조절할 것:** 쿵이 약하면 `sounds` hit_thud volume(.32), 찢김이 거슬리면 hit_tear volume·`cues` tear pitchJitter(.12), 많이 맞힐 때 너무 시끄러우면 각 cue 의 volumeMax·maxCopies, 둥이 너무 자주면 boom minCount(5), 처치음이 날카로우면 snip pitch(1)·volume(.9). 소리 결 자체(길이·밝기)는 `tools/make_hit_audio.py` 의 함수(thud/tear/twang/snip/crit/boom)를 고쳐 다시 만들기.
- **다시 만드는 법:** `python tools/make_hit_audio.py` (numpy·Pillow, seed 고정) → Unity 가 WAV 를 다시 가져옴(연결은 그대로). 새 겹은 `sounds` 에 id + sample 을 넣고 `hitAudio.cues` 에 trigger 줄 추가 — 코드 변경 없음. 새 이벤트에 겹을 달려면 Sim 에서 `Event(r, "이름", 세기)` 한 줄.

## 23차 (2026-11-25 시작) — 문구, 소리 정리, 포션 칸, 우클릭 해제, 층 표시, 보스 파편, 개발자 모드, 라틴어 특수공격, 피해 숫자, 쉬어가기 NPC — 진행 중

> 사용자 요청(스크린샷 4장)과 질문 답입니다. 세션마다 아래에 자기 절(`23차-<세션>`)을 만들어 진행을 적습니다. 커밋, 브랜치 전환 금지. Unity 잠금(`Temp/claude_unity.lock`) 규칙은 22차와 같습니다.

### 결정 (사용자)
- **특수공격 문구 (실 5가닥 결박 당기기):** 한글("빛의 결박!") 대신 라틴어 죄종 이름, 느낌표 없이: 분노 IRA, 나태 ACEDIA, 시기 INVIDIA, 식탐 GULA, 색욕 LUXURIA, 탐욕 AVARITIA, 교만 SUPERBIA. 글씨체도 라틴어 느낌(로마 비문체, 예: Cinzel OFL).
- **보스 욕망 문구:** 삼킴 "달다. 그래서 더 무섭다." / 안 삼킴 "손을 거두자, 욕망이 식어 간다."
- **폰트:** 게임 전체 폰트(주아)는 그대로. 바꾸는 것은 **피해 숫자 그림 폰트**: 크기를 지금의 절반으로, 모습은 **붓 잉크(시안 b, `art_src/raw/number23_b.png`)**. 시안 4종 비교 `Temp/Shots/number23_compare.png`.
- **토큰 한도:** Claude나 Codex 토큰이 떨어지면 초기화 뒤 자동으로 이어 감. 예약 작업 `tod-23-resume-watch`(매시간)가 멈춘 23차 세션을 깨우고, 모두 끝나면 스스로 꺼짐. Codex 한도는 각 세션이 백그라운드에서 기다렸다 다시 시도(22차 `run_22.sh` 방식).
- **쉬어가기 NPC 4종 (모두):** 축복(이번 등반 동안 영구 버프), 조각 선물, 경험치, 도박 거래(체력을 내고 무작위 보상). 디자인은 '바느질 요괴들': 축복 = 눈먼 수녀 재봉사(눈을 실로 꿰맨 키 큰 여인, 바늘 묵주), 조각 = 누더기 행상 쥐(등에 천 보따리, 골무 모자), 경험치 = 촛불 유령(녹아내리는 촛농 머리, 기억을 마시는 유령), 도박 = 단추 눈 인형(낡은 헝겊 인형, 주사위 저글링). 리깅은 모이라처럼 관절 점을 잡고 오른쪽 웹 리깅 페이지에서. 한 번 만난 NPC는 재봉실에 나오고 말을 걸면 무작위 템이나 버프를 줌.

### 조율 확인 (02:55) — 남은 것 → 모두 끝 (2026-11-25 09시, 23-fix 세션)
- [x] **23-inventory:** E 안내와 포션 칸 겹침. 포션 줄(`.potion-bar`, Potion.uss)을 오른쪽 아래(right 26px, bottom 50px)로 옮긴 것(커밋 d00eabb에 들어 있었음)을 플레이로 확인. "E 증강 고르기"는 아래 가운데(bottom 100px), 포션 칸은 오른쪽 아래로 안 겹침: `Temp/Shots/inv23_prompt_combat.png`, `inv23_prompt_cleared2.png`.
- [x] **23-ui:** 욕망 쪽지와 층 암시 겹침. 층 암시는 쪽지가 사라진 뒤에 뜨게 미룸(`ElementHud`가 `GameUI.DesireEchoEnd`를 봄, d00eabb). 그런데 쪽지를 `top: 14%`로 올린 탓에 층 이름 띠(`.banner` "2층  거울 무도회", top 146px)와 새로 겹쳐서, 쪽지를 `top: 226px`로 내림(Main.uss `.desire-echo`). 1920×1080 기준 띠 146~198, 쪽지 221~380, 층 암시 396~456(쪽지가 사라진 뒤에만). 삼킴/안 삼킴 모두 확인: `Temp/Shots/ui23_desire_fix_<swallow|refuse>_0~5.png`, 모음 `ui23_desire_fix_sheet.png`, 수치 `ui23_desire_fix_log.txt`.
- [x] **23-floorfade (욕망을 고른 뒤 그 층에서 어두워지며 다음 층으로):** 예전엔 고르자마자 다음 층으로 넘어가 새 층에서 쪽지가 떴음. 이제 고른 층에 머문 채 쪽지가 뜨고, 화면 전체에 막(`Main.uxml` `floor-veil`, 쪽지 바로 아래 층이라 문구는 막 위에서 읽힘)이 덮이며 어두워진 뒤 다음 층을 엶 → 밝아짐. 코드 `Game/GameController.FloorFade.cs`, `UI/GameUI.FloorVeil.cs`.
  - 삼킨다: 고르자마자 `swallowTint`(붉은 기, a = 섞는 양)가 `tintIn`초에 걸쳐 번지고 → 검붉은 `swallowDark`로 어두워짐. 고개를 돌린다: 붉은 기 없이 `refuseDark`(검정)로만.
  - 시간: 쪽지가 다 사라지는 때(`GameUI.DesireEchoEnd`)에 맞춰 다 어두워지도록 그 `darkOutTime`초 전부터 어두워짐(쪽지가 없으면 바로) → 다 어두워진 순간 `Ascend()` → `darkHold`초 뒤 `darkInTime`초에 걸쳐 밝아짐. 값은 데이터 `desire`(아래 입력값).
  - 넘어가는 동안 입력을 막음: 키(`ReadKeys`), 이동·사격·당기기·대시(`Combat.Update`에 빈 입력, 시뮬레이션은 돎), 일시정지. 새 층 암시 문구는 막이 다 걷힌 뒤(`ElementHud`가 `GameUI.FloorVeilEnd`를 봄).
  - 입력값(씬 `GameDatabase.desire`, MCP): `swallowTint` (.55, .04, .06, a .22), `tintIn` .8, `swallowDark` (.09, .01, .02, 1), `refuseDark` (.02, .02, .03, 1), `darkOutTime` 1.8, `darkHold` .35, `darkInTime` .9. 전체가 늘어지지 않게 쪽지 `echoHold` 1.9 → 1.4. 고른 뒤 다 어두워지기까지 삼킴 약 4.1초, 안 삼킴 약 4.4초(문구가 더 김), 새 층이 다 밝아지기까지 +1.25초.
  - 플레이 확인(개발자 보스 처치 → 정화 → 고르기, 시간별 캡처): `Temp/Shots/floorfade_<swallow|refuse>_0~8.png`, 모음 `floorfade_<swallow|refuse>_sheet.png`, 수치 `floorfade_<…>_log.txt`. 두 경우 모두 1층(보스)에서 문구 + 막 → 다 어두워진 뒤 2층 → 밝아짐, 2층에선 쪽지가 안 뜸. EditMode 68개 통과.
  - 주의: 작업 중 `Main.uxml`에 띄어쓰기 하나가 빠져(`name="desire-echo"class=…`) UXML이 몇 분간 깨졌었음(GameUI.Init NRE). 바로 고침. 그 사이 다른 세션 플레이에서 UI가 안 떴다면 이 때문.
- 참고: 시간 끝난 라운드에서 계단이 화면 위쪽에 있으면 계단 꼬리표 "E 위로 올라가기"가 타이머 옆 "1층 1라운드" 표시와 겹쳐 보임(`inv23_prompt_cleared2.png`). 이번 범위 밖이라 그대로 둠.
- 캡처 요령: Unity 창이 뒤에 있으면 에디터가 거의 안 돎 → PowerShell로 Alt 키를 한 번 누른 뒤 `SetForegroundWindow`. 층 암시 글은 다른 UIDocument(`ElementHud`)에 있음.

### 요청 목록 (나머지는 세션이 판단)
- 아버지의 일기 제목 밑의 안 보이는 글씨 제거.
- 단추에게 말을 한 번 더 걸면, 가까이 갈 때 머리 위 글씨가 뜨는 소리가 한 번 더 남 → 제거. 조각 챙길 때 글씨 소리도 제거.
- 칸 확장 쪽지: "칸이 N칸 확장되었습니다"로 몇 칸인지.
- 인벤토리 화면: 조각 판 아래 포션 칸 5개(따로). '판에서 빼기' 버튼 없애고, 조각에 마우스를 올린 채 우클릭하면 장착 해제.
- 우클릭(당기기) 때 위에 뜨는 "실을 거뒀습니다" 제거.
- 레전더리 조각이 뜰 때 나오는 문구("4칸 조각, 분노 세트: ...") 제거.
- 재봉 상자 목록: 장착 중인 조각에 테두리 같은 표시를 더해 한눈에.
- 보스 처치 후 욕망 삼킴/안 삼킴 문구(위 결정).
- 개발자 모드 고도화: 보스 바로 클리어 등 기능 바로 확인용.
- 인게임 HUD: 타이머 오른쪽에 지금 몇 층 몇 라운드.
- 보스 처치: 보스가 죽고 기억의 파편이 바닥에 떨어져 캐릭터 몸으로 자동 흡수. 오른쪽 위 일시정지 버튼 아래에 파편 수를 항상 표시.
- 탑에서 귀환하면 '등반 결과(재봉사의 귀환)' 창 없이 바로 재봉실.

### 23차-npc (쉬어가기 NPC 4종, 재봉실 NPC, NPC 리깅 페이지) — 완료(커밋 전)

- **NPC 4종 ('바느질 요괴들'):** 축복 = 눈먼 수녀 재봉사, 조각 선물 = 누더기 행상 쥐, 경험치 = 촛불 유령, 도박 = 단추 눈 인형. 데이터 `GameDatabase.npcs`(`Data/NpcData.cs`: `NpcConfig`, `NpcDef`, `NpcReward`), 판정 `Sim/CombatNpc.cs`.
- **쉬어가기:** 라운드마다 `chance` .85 확률로 한 명(가중 `weight`, 아직 못 만난 NPC 는 `unmetWeight` 3배). 자리는 플레이어 기준 `offset` (200, 120)(상인 (180, -80), 탑 (-170, -90)과 안 겹침), 말 걸기 거리 85.
  - 다가가면 혼잣말 한 번(`approachLines`), E 로 말을 걸면 대사(말풍선) + 효과 + 알림(`ui.Say`). 받은 뒤 다시 걸면 `doneLines`.
  - 축복: 능력치 5종 중 하나(공격력 +5, 최대 체력 +25, 발사 간격 ×.85, 사거리 ×1.18, 이동속도 ×1.12), 증강과 같은 계산(`Combat.ApplyEffects`)으로 이번 등반 동안 영구.
  - 행상 쥐: 등반 가방에 무작위 조각 하나(남은 조각이 없으면 골드 40).
  - 촛불 유령: 지금 레벨 필요량 × 1.6 경험치(레벨업이면 E 로 증강 고르기).
  - 단추 눈 인형: 첫 E = 제안("체력 N을 걸고..."), 한 번 더 E = 최대 체력 20%를 내고(1 아래로는 안 내려감) 주사위: 공격력 ×1.25(3), 조각(2), 골드 60(2), 체력 50% 회복(1), 체력 15% 더 잃음(1), 이동속도 ×.92(1), 꽝(1). 나쁜 결과는 `badSound`(hurt).
- **재봉실:** 한 번 만난 NPC(`Profile.npcMet`)가 재봉실에 나옵니다. 자리 = `hub.facilities` 의 새 station `NpcBlessing/NpcGift/NpcMemory/NpcGamble`(수녀 (135, 470), 쥐 (235, 725), 유령 (880, 365), 인형 (690, 790)), 못 만난 NPC 는 숨고 말도 못 겁니다(`HubView.stationVisible`).
  - **남용 막기(직접 정함): NPC 마다 등반 사이에 한 번.** 받으면 `Profile.npcGifted`에 남고, 등반이 끝나면(`HubAfterRun`) 비웁니다. 이미 받았으면 `hubDoneLines`.
  - 선물(`hubRewards`): 수녀 = 다음 등반 축복(공격력 +3 / 최대 체력 +15 / 발사 간격 ×.9), 쥐 = 다음 등반에 챙길 조각(3) 또는 파편 3(1), 유령 = 파편 4(2) 또는 다음 등반 털실 최대 +1(1), 인형 = 조각 / 파편 6 / 공격력 +3 축복 / 파편 1. 다음 등반 축복은 `Profile.npcBoons` 에 두었다가 `StartRun` 에서 걸고 비웁니다(알림 `boonNotice`). 조각 선물은 챙기기 칸 한도와 상관없는 덤입니다.
- **말풍선:** `UI/GameUI.Npc.cs`가 상인 말풍선 템플릿(`MerchantBubble.uxml` merchant-bubble)을 한 번 더 복제해 같은 층에 둡니다. 이름 줄은 NPC 이름. 글자 간격 `charTime` .035, 머무는 시간 `lineHold` 2.6, 말하기 자세 `talkHold` 2.4.
- **개발자 모드:** 23-boss-dev 가 만든 'NPC 불러오기' 버튼(`DevTools.SummonNpc`)을 `GameController.Npc.cs InitNpcs`에서 연결했습니다(등반 중 지금 라운드 플레이어 옆에 부름).
- **그림 (Codex):** 시안 `tools/codex_prompts/npc_<nun|rat|ghost|doll>.txt`(참고 `merchant_idle.png`) → `art_src/raw/npc_*.png`, 파츠 시트 `npc_*_parts.txt`(참고 = 시안) → `art_src/raw/npc_*_parts.png` → `python tools/bake_npc_parts.py [id]` → `Assets/sprites/npc_<id>_<파츠>.png`(배율 .5) + 관절 `art_src/rig/npc_<id>_parts.json`.
  - 파츠: 수녀 = 머리, 너울, 몸, 윗팔, 아래팔(손), 바늘 묵주 / 쥐 = 머리, 몸(다리 포함), 보따리, 꼬리, 윗팔, 아래팔, 조각 쥔 아래팔(말할 때) / 유령 = 머리(촛농), 불꽃, 몸(로브와 꼬리), 윗팔(소매), 아래팔, 불씨 받친 아래팔(말할 때) / 인형 = 머리, 몸, 윗팔, 아래팔, 주사위.
  - 관절 자동 분석(모이라 굽기 함수 재사용): 팔 마디 = 위/아래 둥근 끝 중심, 손 = 손목 아래 손바닥, 매달린 것 = 위 끝(고리, 꼬리 뿌리), 머리 = 목 탭 아래.
  - 자동으로 틀린 곳은 그림을 보고 고쳤습니다(`tools/npc_rig_seed.py` 안): 유령 머리(흘러내린 방울 → 촛농 목), 유령 소매 끝(소매 자락 → 팔꿈치), 불씨 손(불씨 방울 → 손바닥), 인형 머리(털실 → 목 탭), 수녀 머리(목 탭 둥근 끝).
- **관절 시드:** `python tools/npc_rig_seed.py [id] --force` → `Assets/Rig/npc_<id>.json`. 어깨, 목, 꼬리 뿌리, 보따리 자리를 몸 그림에서 하나하나 잰 값(주석에 그림 좌표). 팔은 한 벌을 양쪽이 같이 쓰고 화면 왼쪽은 뒤집음. 움직임: 대기 반복(숨쉬기와 흔들림, 유령은 둥실 뜨기 rootY, 인형은 주사위 셋 저글링: 그림 없는 축 뼈 `juggle_N`이 크게 흔들리고 주사위가 그 위 180px 에 매달림, 위상 1/3 씩), 말하기(수녀 = 오른손 축복, 쥐 = 조각 든 손 들기, 유령 = 불씨 받친 손 내밀기, 인형 = 고개 까딱).
- **리깅 페이지 (모이라 페이지 일반화):** `tools/rig_editor/rig.html?rig=Assets/Rig/npc_nun.json`, 위 목록에서 리그 고르기(서버 새 `GET /rigs`). launch.json `npc-rig`(5181, 서버 코드가 바뀌어 새 포트). 대기/말하기 재생, 뿌리 흔들림 편집, 리그 높이 편집, 저장하면 같은 파일. 모이라 전용 '구슬 만지기'는 리그에 touch 가 있을 때만 보입니다. `moira.html` 은 그대로 둠.
  - 페이지 계산과 같은 미리보기: `python tools/preview_npc_rig.py Assets/Rig/npc_<id>.json out.png [--talk] [--bones] [--ref .3]`.
- **Unity:** `Rig/CutoutRig.cs` = 페이지 계산의 C# 판(MoiraRig 에서 모이라 전용을 뺀 것). JSON 과 그림을 그대로 읽고, 에디터에서는 0.5초마다 파일을 다시 읽음(페이지 저장 즉시 반영). 씬 `Arena/Npcs/<id>`(SortingGroup Ground 30000, 주인공 Actors 층보다 뒤), `Hub/Npcs/<id>`(SortingGroup Actors 0, 모이라와 같음), 각각 `PartTemplate`(모이라 템플릿 복제, 꺼 둠). `ArenaRenderer.npcRigs`, `HubView.npcRigs` 연결. 쉬어가기 높이: 수녀 160, 쥐 112, 유령 150, 인형 108 (재봉실 185, 118, 155, 112).
  - 그리기: `View/ArenaRenderer.Npc.cs`(발밑, 그림자, "E  이름" 꼬리표, 말풍선 자리), `HubView`(만난 NPC 만, 방 색 맞춤), 연결 `Game/GameController.Npc.cs`.
- **확인:**
  - 컴파일 오류 없음. EditMode 67개 모두 통과(새 `Tests/NpcTests.cs` 6개: 데이터, 쉬어가기 등장, 축복 한 번과 만남 저장, 조각과 경험치, 도박 두 번 E, 재봉실 선물 등반마다 한 번과 다음 등반 축복). `HubTests.HubDataHasAllFiveStations`는 NPC 자리를 그림 없이(리그) 허용하게 고침.
  - 리깅 미리보기 `Temp/Shots/npc23_rig_<nun|rat|ghost|doll>.png`(왼쪽부터 뼈와 시안 겹침, 대기, 말하기). 페이지는 미리보기 패널에서 4종 모두 열고 관절점(팔꿈치 = 소매 끝, 손바닥 = 묵주 매달림)을 확인함.
  - 플레이 캡처: 쉬어가기 `npc23_rest_nun.png`(축복, 최대 체력 100 → 125, 오른손 들기), `npc23_rest_rat.png`(조각 0 → 1개, 조각 든 손), `npc23_rest_ghost.png`(레벨 1 → 2, 불씨 손), `npc23_rest_doll_offer.png`(제안), `npc23_rest_doll.png`(체력 125 → 100, 조각). 재봉실 `npc23_hub_all.png`(만난 4종), `npc23_hub_talk.png`(수녀 선물 = 다음 등반 축복 1개).
  - 캡처로 바뀐 프로필(만남, 선물)은 `Temp/profile_backup_23npc.json`에서 되돌렸습니다. 씬 저장함, Unity 잠금 풀어 둠.
- **어디까지 / 다음 (02:50):** 요청 범위는 모두 끝났습니다. 다시 깨어나도 이어 할 일은 없고, 아래 '남은 것'은 사람 확인이나 다듬기입니다. Codex 한도에는 걸리지 않았습니다(그림 8장 모두 첫 시도에 받음).
- **남은 것:** 사람이 실제 속도로 본 움직임(숨쉬기, 저글링). 리깅 값 다듬기는 페이지에서 저장하면 끝. 재봉실 NPC 가 주인공보다 꽤 큽니다(수녀 185). 문구와 수치는 임시. 알림(`ui.Say`)은 캡처 때 이미 사라져 그림에 없음.

### 23차-mob-vfx (일반 몬스터 공격 이펙트를 칠죄종으로) — 완료(커밋 전, 사용자 검토 대기)
- **찾은 것:** 스토커 근접은 공용 흰 고리(`FxKind.Slash`, `fx.meleeSlashColor` 분홍), 차저 돌진은 공용 분홍 예고 길만 있고 돌진 중 그림 없음, 슈터 탄은 코드 타원(`palette.bullet`). 죄종 시트를 쓰는 건 보스 탄뿐이었습니다. 예고 고리, 돌진 길도 옛 분홍 공용 색이었습니다.
- **시트 (Blender, 그룹 `mob`, 21장 × 본체와 `_glow`):** 그림 함수 `tools/render_mob_attacks_sins.py`(`render_element_vfx.py`가 죄종 파일 다음에 exec). 다시 굽기 `blender -b -P tools/render_element_vfx.py -- C:/Project/TOD mob`(또는 시트 이름), 확인 `python tools/preview_element_vfx.py 22 mob` → `Temp/Shots/vfx22_mob.png`.
  | 시트 (`Assets/Art/VFX/16/`) | 칸 | 칸 px | 재생 | 피벗 | 방향 |
  |---|---|---|---|---|---|
  | `mob_<죄종>_slash` (스토커 근접) | 12 | 256 | 한 번, 효과 길이에 맞춤(fps 0) | (.5, .5) 몸 가운데 | +x = 주인공 쪽, 위 → 아래로 휘두름 |
  | `mob_<죄종>_shot` (슈터 탄) | 8 | 128 | 반복 16fps | (.5, .5) | +x = 진행, 꼬리 −x |
  | `mob_<죄종>_dash` (차저 돌진 꼬리) | 8 | 256 | 반복 16fps | (.5, .5) 몸 가운데 | +x = 돌진, 꼬리 −x |
  - 모양(근접 / 탄 / 돌진): 분노 불꽃 발톱 세 줄과 불씨 / 불꽃 창끝 / 불길 혀 자국 · 나태 축 처지는 무거운 안개 호와 졸린 구름, Z / 늘어진 안개 방울(졸린 눈, Z) / 가라앉는 안개 둑 · 시기 가시 덩굴 채찍과 곁눈질하는 눈, 독방울 / 갈고리 독 가시 / 끌리는 가시 덩굴 · 탐욕 금박 흩날리는 금빛 호와 튀는 금화 / 빙글 도는 금화와 금박 / 쏟아지는 금화 · 식탐 앞에서 콱 무는 아가리, 부스러기와 침 / 빙글 도는 닭다리 / 기름 자국과 부스러기 · 색욕 하트로 말리는 분홍 리본 채찍, 꽃잎 / 하트 화살 / 분홍 리본 자락과 하트 · 교만 금테 보랏빛 칼날, 햇살 부채, 왕관 / 금테 보석 / 금테 벨벳 망토와 반짝임. 색은 22차 죄종 색(`SIN_HEX`).
- **코드 (빈 필드와 그리기만):** `ElementData.cs` `MobAttackFx { slash, shot, dash, windup }` → `ElementDef.mob`, `ElementConfig.mobBodyLift/mobShotLift`. `ArenaRenderer.Elements.cs` `DrawMobSlash/DrawMobShot/DrawMobDash/MobWindup`(위아래가 있는 휘두름, 꼬리는 왼쪽을 볼 때 좌우 뒤집기, 탄은 회전만). `ArenaRenderer.cs` 세 곳에 고리(예고 색, 돌진 중 꼬리, 탄, `FxKind.Slash`). `Combat.cs` 근접 Slash 에 `element`, `follow`, `angle`(조준 방향)만 더함. 클립이 없으면(무속성 등) 예전 공용 모양 그대로. `ElementArtSetup`(`TOD/Setup/16`)이 `mob_<죄종>_*`를 `def.mob`에 채움.
- **데이터 (MCP, 씬 저장):** `mob.slash.size` 200(fps 0), `shot.size` 70, `dash.size` 200, `windup` = 죄종 색 a .85(예고 고리, 돌진 길에 섞음), `elements.mobBodyLift` .5(적 키 × .5 = 몸 가운데), `mobShotLift` 18, `fx.meleeSlash.time` .24 → .42(휘두름 12칸이 보이게. 판정 시점은 그대로).
- **확인:** 시트 미리보기 `Temp/Shots/vfx22_mob.png`, 휘두름 확대 `mob23_slash_zoom.png`. 플레이 캡처 7죄종 `Temp/Shots/mob23_attacks_sheet.png`(원본 `mob23_raw/<죄종>.png`: 스토커 둘이 오른쪽, 왼쪽으로 휘두르는 중, 차저 둘이 좌우로 돌진 중, 슈터 예고 고리와 탄 셋). 캡처 방법은 22차 sin-art와 같고, 한 번의 `execute_code` 안에서 배치 → `GameController.Update` 두 번 → `Camera.Render`. 프로필은 `Temp/profile_backup_mobvfx.json`에서 되돌림. EditMode 67개 통과. Unity 잠금 풀어 둠.
- **고친 것 (중간):** 휘두름 꼬리가 머리를 다 따라잡아 끝에 한 점으로 뭉치던 것 → 꼬리는 70%까지만. 빛 원이 칸 밖으로 넘쳐 게임에서 네모 테두리가 보이던 것 → 빛 반지름을 칸 안으로.
- **남은 것:** 실제 속도로 본 느낌(정지 화면만 봄). 식탐 아가리는 비스듬히 조준하면 같이 기울어집니다. 플레이 모드 때문에 `Assets/Fonts/Jua/Jua_SDF.asset`, `Assets/Materials/FateVideo.renderTexture`가 바뀌어 있음(동적 글꼴 아틀라스, 렌더 텍스처. 이 작업 내용 아님).

### 23차-dev-sin (개발자 모드: 죄종 층 바로 가기, 미래 보기 구슬 죄종별) — 완료(커밋 전)

- **죄종 층으로 바로 가기** (패널 '진행' 아래 `dev-sin-floors`, 죄종 7개): 지금 층 번호 그대로 그 죄종의 새 맵 1라운드(`GameController.DevGoToSin` → `Combat.DevGoToFloor(r, floor, sin)`, `PickFloorElement`가 `devFloorElement`를 씀, 이미 나온 죄종이어도). 등반 전(재봉실)에서 누르면 등반을 시작한 뒤 옮김(평소 등반 시작과 같아서 챙긴 시작 조각, 읽어 둔 운명이 쓰임). 옛 '층 속성' 줄(지금 맵에서 속성만 바꿈)은 그대로.
- **미래 보기 구슬** (`dev-fate-sins`, 죄종 7개): 재봉실에서 누르면 다락 방으로 옮기고(`GoToAttic`) 모이라 창을 연 뒤 그 죄종의 구슬 연출(영상, 자막, 색)을 틂(`GameController.DevShowFate` → `ShowFate(false, def)`). 파편을 내지 않고 `Profile.fate`도 안 바꿈. 등반 중에는 "재봉실에서만" 문구.
- 죄종 버튼 줄은 `DevTools.SinButtons`로 만듦(옛 층 속성 줄도 이것으로 바꿈).
- 확인: EditMode 67개 통과. 캡처 `Temp/Shots/dev23_sin_floor_greed.png`(탐욕 층 1라운드, 패널 새 줄), `dev23_fate_pride_sheet.png`(안내 → 줌 → 교만 영상과 자막 → 모이라로 돌아옴). 색욕 미래 보기도 영상이 나오는 것을 봄. 파편 573, 운명 0 그대로.

### 23차-upgrade-icons (모이라 카드 '인벤토리 확장', '인벤토리 칸 강화' 그림) — 완료(커밋 전)

- 둘 다 재봉 상자(`hub_sewing_box.png` 참고)로 짝을 맞춤: 확장 = 옆으로 새 칸 줄이 펼쳐지는 상자 + 큰 금빛 '+', 칸 강화 = 같은 상자에 한 줄이 금실로 꿰매지고 "+1" 꼬리표, 금바늘. 옛 그림은 파편(`icon_shard`), 털실(`icon_yarn`)을 빌려 쓰던 것.
- 그림: `tools/codex_prompts/upgrade_box23.txt`(참고 `hub_sewing_box.png`) → `art_src/raw/upgrade_box23.png` → `python tools/bake_upgrade_box23.py` → `Assets/sprites/icon_upgrade_expansion.png`, `icon_upgrade_lines.png`(긴 변 360). `db.upgrades` expansion, lines 의 `icon`을 바꾸고 씬 저장.
- 캡처 `Temp/Shots/upgrade23_moira_cards.png`, `_zoom.png`.
- **주의:** `TOD/Setup/1. Texture Imports`를 돌리면 몬스터 파츠 60장의 사용자 피벗(alignment 9)이 아래 가운데(7)로 바뀌고 포션 아이콘 설정도 바뀜. 이번에는 `git checkout -- 'Assets/sprites/enemy_*.meta' 'Assets/sprites/potion_*.meta'`로 되돌림. 새 그림만 넣을 때는 이 메뉴 뒤에 꼭 `.meta` 변경을 확인하거나, 메뉴 대신 그 파일만 스프라이트로 임포트할 것.

### 23차-hub-dash (재봉실에서도 Space 대시, 대시 때 몸이 뒤로 돌던 것, 대시 끝 들썩임) — 완료 (커밋 01b6b47, b54799b, origin/main 에 푸시)

- **재봉실 대시:** `HubView.Tick(..., dash)`가 전투 대시와 같은 거리·시간·자세(`feel.dashDuration/dashDistance/dashEase`, `hero.dashHold`)로 움직임. 대시 칸, 잔상, 먼지는 없고 연달아 누를 때 `dashMinCooldown`만. 서 있으면 보는 쪽의 반대로 물러남. 창이 열려 있거나 방을 옮기는 중엔 안 됨. 소리 `dash`는 `GameController.Hub`가 냄. 검증용 `GameController.hubAutoDash`.
- **대시 방향 (전투와 재봉실 같이):** 예전엔 대시 때 `facing = -dx`로 몸을 뒤로 돌렸다가 돌아와서 고개가 한 번 돌아가 보였음 → 움직이며 대시하면 가는 쪽을 보고, 서서 대시하면 보는 쪽 그대로(`Combat.StartDash`).
- **문구 (씬):** 재봉실·다락 안내 줄에 "Space 대시" 추가.
- **확인 (2026-11-25, 이어받은 세션):** 컴파일 오류 없음, EditMode 67개 통과. 판정: 서서 대시 = 보는 쪽 그대로 150 물러남, 연달아 누르면 막힘, 창이 열리면 안 됨. 캡처 `Temp/Shots/hubdash23_zoom.png`(대기 → 서서 대시 → 달리기 → 왼쪽 대시 → 왼쪽 달리기), `hubdash23_sheet.png`. 실제 속도로 본 느낌은 사람 확인 필요.
- **대시 끝 들썩임 (사용자 "끝날 때 즈음 살짝 점프, 부자연스러움"):** 대시 떠오름(`visual.dodgeHop` 15px)이 `InDash`(dash + dashGrace) 동안만 이어져서, dashGrace 가 없는 재봉실에선 끝 프레임에 머리가 41.9 → 29.4 로 툭 떨어진 뒤 웅크림(`rig.dash` rootY)이 풀리며 다시 솟았음. 전투도 착지가 가팔라 0.6px 다시 솟음. → `HeroView.Hop(t)`: 대시 자세가 이어지는 동안(`action == Dash`, 길이 `rig.dash.length`) 떠 있고 모양은 sin^1.5(양 끝 기울기 0)라 사뿐히 내려앉음. 그림자 줄이기도 같은 조건. (sin(π)가 작은 음수라 Pow 가 NaN → `Max(0, …)`.)
  - 머리 높이(px, 1/60초마다): 재봉실 … 43.2 43.0 41.9 40.1 37.7 35.3 33.1 31.7 31.8 31.9, 전투 … 42.9 41.6 39.6 37.3 34.8 32.7 31.6 31.8 31.9. EditMode 67개 통과.
  - 측정 방법: 플레이 모드에서 `execute_code`로 `HubView.Tick`(재봉실) 또는 새 `Player`에 전투 순서(dashGrace 감소 → dash 감소, 끝나면 grace 시작 → dashHold 뒤 Idle)를 흉내 내 `HeroView.Pose/Apply`를 부르고, `rig.head` 높이 − 발밑을 캔버스 px로 봄.
- **어디까지 / 다음:** 이 절의 일은 모두 끝났습니다. 남은 것은 사람이 실제 속도로 본 대시 느낌(떠오름 15px와 착지 곡선은 `visual.dodgeHop`, `HeroView.Hop`에서 조절)뿐입니다. Unity 잠금 풀어 둠.
- **2차 (11-25 오후, 사용자 "대시할 때 앞으로 들썩이는 것 모션 분석해서 고쳐", "바라보는 방향으로 대시하게"):**
  - **분석:** 대시 자세(`HeroRig.dash`)는 윗몸이 뒤로 젖혀집니다(몸통 월드 각도 최대 36°). 이동은 0.17초(`feel.dashDuration`)에 끝나는데 최고 자세가 0.145초, 정리 자세(0.2175초)가 아직 31° 젖혀진 상태라, **멈춘 뒤 0.12초 동안 제자리에서 윗몸만 31°를 앞으로 휙 숙임** → 앞으로 들썩여 보임. 구간이 직선 보간이라 최고/정리 지점에서 꺾임.
  - **고침:** `ShotMotion.smooth`(새, 코드에는 빈 필드) = 최고 → 정리 → 0 구간을 smoothstep 으로. 데이터(MCP, 씬 저장, 주인공 리그 하나): dash `peakTime` .145 → .10(가장 빠를 때 가장 젖혀짐), `settleTime` .2175 → .17(이동이 끝날 때 거의 바로 섬), 정리 자세 값(뼈 20개와 rootSettle) ×.5, `smooth` 켬. 다른 동작(쏘기, 당기기 등)은 smooth 0 그대로.
  - **결과 (몸통 월드 각도, 1/60초마다, 달리다 오른쪽 대시):** 전 `-12 -9 0 13 25 32 34 35 36 35 31 30 27 23 19 15 10 6 1 0` → 후 `-12 -9 1 15 28 35 36 32 24 15 10 10 9 8 6 4 2 1 0 0`. 멈춘 순간 31° → 10°, 멈춘 뒤 프레임당 최대 4.6° → 2.1°. 비교 기록 `Temp/dash23_lurch_compare.txt`(peak .09/.10/.11 비교, .10이 덜컥임 가장 적음).
  - **서서 대시 방향:** 예전엔 겨눈 쪽(전투)/보는 쪽(재봉실)의 **반대로 물러남** → 이제 **보는 쪽으로 나감**(`Combat.StartDash`, `HubView.StartDash` 둘 다 `(facing, 0)`). 움직이며 대시는 그대로 가는 쪽. 새 테스트 `CombatTests.StandingDashGoesTheWayTheHeroFaces`. EditMode 68개 통과.
  - 남은 것: 사람이 실제 속도로 본 느낌. 더 줄이려면 정리 자세 값을 더 낮추거나(`rig.dash.bones[].settle`) `peakTime`을 조절.

### 23차-hero-restyle (주인공 그림을 NPC 화풍으로, 리깅은 그대로) — 완료

- **사용자 요청:** "캐릭터가 다른 NPC들이랑 비교했을 때 그림체가 이질적, 선처리가 살짝 번짐. NPC 참고해서 풍 비슷하게. 리깅은 그대로, 이미지만 Codex 로 바꿔 끼우기."
- **번짐 원인:** 가져오기 설정은 NPC 와 같음(trilinear + 밉맵, 바이어스 0 — 19차 4부의 지글거림 고침이라 그대로 둠). 문제는 그림 쪽:
  - (1) **배율:** 주인공 파츠는 화면에 그림 px 당 약 .15 px(1080p, `heroScale` .078)로 그려지는데 NPC 는 약 .53 px(수녀 .4 배). 머리 638px 가 화면 약 95px. 같은 굵기로 그린 검은 선이 3.5배 가늘어져(1px 아래) 회색으로 번져 보였음.
  - (2) **원본:** 옛 Codex 그림의 선 가장자리가 압축 얼룩처럼 뭉개져 있었음(눈썹, 머리칼).
- **고침:** 파츠 17장(리그가 실제로 쓰는 것: head, torso, coat_body, coat_back, coat_hem_near/far, skirt, uarm, farm, hand, thigh, shin, foot, tail_base/mid/tip, needle)만 다시 그림. 캔버스 크기·관절 자리·GUID·씬·`HeroRig` 값·코드는 그대로.
  - `python tools/hero_restyle.py backup` → 옛 파츠 `art_src/sprites/hero_v3_pre23/`.
  - `python tools/hero_restyle.py layout` → `art_src/raw/hero_restyle_layout.png`(옛 파츠를 **캔버스의 .6 배**로 초록 바탕에 늘어놓음, 자리는 `art_src/rig/hero_restyle_layout.json`). .6 배로 작게 그려 늘리면 화면 밀도가 NPC 시트(.5 배로 구움 × .53)와 비슷해져 선 굵기가 같아짐.
  - 화풍 참고 `art_src/raw/hero_restyle_styleref.png`(쥐·인형·수녀 머리, 쥐·인형 몸, 상인).
  - Codex: `codex.exe exec -s workspace-write --skip-git-repo-check - -i art_src/raw/hero_restyle_layout.png art_src/raw/hero_restyle_styleref.png < tools/codex_prompts/hero_restyle_parts.txt` → `art_src/raw/hero_restyle_parts.png`(첫 시도에 받음). 같은 디자인(분홍 생쥐 소녀, 와인색 코트, 바늘)을 굵은 갈흑색 잉크선, 천·종이 결, 바늘땀, 탁한 색으로.
  - `python tools/hero_restyle.py bake` → 자리마다 조각을 찾아 옛 그림 영역(알파 상자)에 맞춰 늘린 뒤, 황동 할핀(관절 점)이 있으면 옛 할핀 자리에 축마다 다시 맞춤 → `Assets/sprites/hero_v3_*.png` 같은 파일에 덮어씀. `check` = 할핀 비교와 나란히 그림(`Temp/Shots/hero23_restyle_parts.png`). 할핀 차이 0~2px(캔버스 px, 화면에선 .3px 아래). 머리·몸통·바늘은 할핀이 없어 알파 상자로 맞춤.
  - 안 쓰는 옛 그림(`hero_v3_coat_shoulders`, `coat_front_*`, `hero_dodge_*`, `hero_quarter_needle`)은 그대로.
- **확인 (에디터, Unity 객체는 안 바꿈):** 숨긴 리그 복제본(HideAndDontSave)에 `HeroRig.Loop/Shot`으로 대기 2·달리기 4·대시 3·쏘기 3 자세를 걸어 렌더 → `Temp/Shots/hero23_restyle_poses_before.png` / `_after.png` / `_compare.png` / `_zoom.png`. 관절 어긋남 없음. NPC 4종과 같은 배율(전투장 `def.height / rig.height`, 주인공 `heroScale` 중간값) 비교 `hero23_restyle_vs_npc_1080p.png`(1080p 밀도), `_zoom.png`(2배), `_1080p_crop.png`.
  - 플레이 모드 캡처는 못 함: 지금 플레이에 들어가면 `GameUI` 초기화가 안 돼(`overlay` null, `GameUI.Tick`/`DiaryBoard`/`DevTools` NullReference 매 프레임) 등반을 시작할 수 없었음. 다른 세션 작업 중 변경으로 보이며 이 절에서는 건드리지 않음. 프로필 백업 `Temp/profile_backup_hero23.json`(바뀐 것 없음). 플레이 모드는 꺼 둠.
  - 주의: 에디터에서 `execute_code`로 리그를 만질 땐 `Space.Configure(db.arena)`를 먼저(도메인 리로드 뒤 `Space.Ppu`가 1로 돌아가 리그가 화면 밖에 그려짐).
- **남은 것:** 사람이 실제 게임 속도·전투 배경에서 볼 것(털 결이 조금 촘촘해 보일 수 있음 — 더 단순하게 하려면 프롬프트의 hatching/texture 를 줄여 다시 뽑고 `bake`). 옛 그림으로 되돌리려면 `art_src/sprites/hero_v3_pre23/*`를 `Assets/sprites/`로 복사.

### 23차-fate-8s (미래 보기 영상 7개를 8초로, 내용 늘리기) — 중단 (24차에서 영상 대신 셀 애니로 바뀜)

- **(2026-11-30 정리)** 24차-fate-cel-anim 이 미래 보기를 구슬 속 셀 애니 반복(`FateOrbView.loops`)으로 바꿔 이 작업은 더 할 필요가 없습니다. 예약 작업 `tod-fate-8s-daily` 는 이미 목록에 없습니다(꺼짐). 아래는 옛 기록입니다.

- **사용자 요청:** "영상 만든 거 전부 5초에서 8초로 내용 늘려". 지금 영상은 교만만 720p 5초, 나머지 6개는 360p 3초(`ffprobe`로 확인).
- **크레딧:** Flow 무료 크레딧은 하루 약 20(오후 2:26 충전). 8초 한 개 = Omni 1.2 Flash 720p 24(하루치 초과) / 360p 8 / **Veo 3.1 Lite 720p 10**. 사용자가 **Veo 3.1 Lite로 하루 2개**를 고름 → 4일(11-25 ~ 11-28).
- **프롬프트:** `tools/flow_prompts/fate_8s.txt`. 지금 영상 장면을 그대로 이어 세 박자로 늘림(처음 0~3초 / 가운데 3~6초 / 끝 6~8초): 교만 탑 꼭대기가 왕관 무게에 갈라짐, 탐욕 넘친 금화가 하인을 덮음, 색욕 리본이 하트 매듭으로 묶음, 시기 초록 안개가 가시 덩굴로 잔칫상을 감음, 식탐 먹는 동안 탑이 무너짐, 분노 불길이 탑을 삼킴, 나태 파수꾼이 모래에 묻힘.
- **자동 진행:** 예약 작업 `tod-fate-8s-daily`(매일 14:40)가 진행표 `tools/flow_prompts/fate_8s_progress.md`를 읽고 다음 2개를 만들어 `Assets/Video/fate_<죄종>.mp4`에 덮어씀(`.meta` 유지, 옛 파일은 `art_src/video_v1/`). 크롬 확장(Claude in Chrome)이 연결돼 있어야 함.
- **게임 쪽 (11-25 고침, 사용자 "영상이 중간에 멈추고 2초 있다가 돌아옴 → 끝나자마자 돌아오게"):** 원인은 모든 영상을 `videoTime` 5초에 맞춰 늘려 틀고(3초 영상은 0.6배속), 끝난 뒤 마지막 장면에 `endHold` 2.2초 멈춰 있던 것. → 영상은 **제 길이 그대로 1배속**(`FateOrbView.PlayVideo()`, `ClipLength`), 자막 시간과 끝나는 때도 영상 길이(`GameUI.fateVideoLen`)를 따름. `videoTime`은 영상이 없을 때만 씀. `endHold` 2.2 → **0**(MCP, 씬 저장), 이제 0 = 끝나자마자 닫기 시작(예전엔 0 = 누를 때까지). 그래서 8초 영상이 들어오면 데이터를 안 바꿔도 8초 돎.
  - 확인: 플레이에서 분노(3초) 미래 보기 시간 기록 `Temp/fate_timing_wrath.txt`: 영상 1배속, 재생 2.96초에서 끝 → 3.0초에 바로 돌아가기 시작(줌 풀림 `zoomOutTime` 1.3초) → 창 닫힘. 콘솔 오류 없음.

### 23차-boss7 (칠죄종 보스 7종, 패턴 3개 + 바닥 예고, 2페이즈, 밸런스) — 완료

- **사용자 요청:** "보스가 7대죄마다 색깔만 다르고 종류도 패턴도 똑같음. 7대죄 컨셉으로 보스 종류 다 다르게(탐욕 = 왕관 쓴 오우거 같은), 패턴 3개 정도 + 텔레그래프, 한 방에 죽으니 밸런스, 2페이즈: 1페이즈 체력이 다 닳면 경직 → 소리치며 주변(플레이어 포함) 넉백 → 체력바가 다시 차며 2페이즈."
- **보스 7종 (BossDef, 리그 `Arena/Enemies/Rigs/Boss_<죄종>`, 그림 `Assets/sprites/boss7_<죄종>_<파츠>.png`):**

  | 죄종 | 이름 (2페이즈) | 뼈대 | 1페이즈 패턴 | 2페이즈 (강화 + 새 패턴) |
  |---|---|---|---|---|
  | 교만 | 거울 왕관의 공작왕 (깨진 거울의 공작왕) | 로브 | 깃털 부채 베기(부채꼴) · 왕의 행차(직선 돌진 ×2) · 거울 파편 비(원 6개) | 부채꼴 ×2 · 돌진 ×3 · 원 10개 · **거울의 심판**(사방 8갈래 직선) |
  | 탐욕 | 금관 오우거 맘몬 (탐욕에 미친 맘몬) | 스토커(두 발) | 금화 자루 내려찍기(주인공 자리 원) · 금화 뿌리기(부채 탄 7) · 금괴 들이받기(돌진) | 내려찍기 ×3 · 둘레 탄 12 · 돌진 ×2 · **황금 비**(원 8개) |
  | 시기 | 초록 눈의 뱀 여왕 (독에 물든 뱀 여왕) | 로브(치마 = 뱀 꼬리) | 독니 찌르기(좁고 긴 부채꼴) · 가시덩굴 채찍(직선 3갈래) · 독 웅덩이(원 4개) | 부채꼴 ×2 · 사방 6갈래 · 원 7개 · **질투의 고리**(안쪽만 안전한 고리) |
  | 분노 | 불타는 뿔의 황소 광전사 (분노로 타오르는 황소) | 차저(앞으로 숙인 짐승) | 뿔 들이받기(돌진 ×2) · 도끼 휘두르기(170° 부채꼴) · 지면 분쇄(제 둘레 원) | 돌진 ×3 빠르게 · 부채꼴 ×2 · **불기둥**(원 6개) · **용암 갈라짐**(사방 5갈래) |
  | 색욕 | 나방 날개의 귀부인 (열에 들뜬 나방 귀부인) | 로브 | 매혹의 손짓(끌어당긴 뒤 제 둘레 원) · 입맞춤 탄막(둘레 탄 10) · 장미 가시(원 3개) | 더 세게 끌기 · 둘레 탄 16 · 원 5개 · **날갯짓**(넓은 부채꼴) |
  | 식탐 | 돼지 머리 요리장 (허기에 미친 요리장) | 스토커(두 발) | 배치기 돌진(넓은 직선) · 토사물 뿜기(부채꼴) · 몸통 내려앉기(뛰어올라 주인공 자리에 착지) | 내려앉기 ×3 · 부채꼴 ×3 · 돌진 ×2 · **고기 비**(원 7개) |
  | 나태 | 잠든 달팽이 수도사 (깨어난 달팽이 수도사) | 로브(치마 = 달팽이 몸과 껍데기) | 하품 파동(느린 큰 원) · 베개 떨어뜨리기(원 6개) · 졸음 거품(느린 부채 탄) | 고리(안쪽 안전) · 원 10개 · 둘레 탄 14 · **점액 미끄러지기**(돌진 ×2) |

- **패턴 종류 (`BossMoveKind`, Data/BossData.cs 머리말에 필드 뜻):** Slam(주인공 자리 원), Cone(부채꼴), Charge(직선 예고 뒤 돌진, 몸 닿음 피해), Nova(제 둘레 원 / inner 가 있으면 고리), Rain(주인공 둘레 원 여러 개, 엇갈려 터짐), Lines(보스에서 뻗는 직선 여러 갈래), Volley(탄, 가는 선으로 탄 길 예고), Leap(뛰어올라 착지), Pull(끌어당긴 뒤 원). 모든 패턴은 바닥 예고를 먼저 깔고 `windup` 초(0.75~1.6, 2페이즈는 ×0.8) 동안 면이 차오른 뒤 터집니다. 예고 밖이거나 대쉬 중이면 안 맞습니다. 같은 패턴을 두 번 연달아 쓰지 않습니다.
- **2페이즈 전환 (`BossConfig`):** 1페이즈 체력이 0 → `Kill` 이 처치하지 않고 전환 시작(`BossPhaseGate`). 경직 1.1초(몸 떨림, 깜빡임, 예고와 보스 탄 지움) → 포효(화면 흔들림 .6, 번쩍임, 충격파 고리 3겹, 반경 360 안의 주인공과 적을 최대 260px 넉백, 띠 문구 `roarLine`) → 체력바가 1.4초에 걸쳐 0에서 다시 참(체력바 밝은 주황 → 2페이즈 진홍, 이름이 2페이즈 이름으로). 전환 중엔 피해 0. 2페이즈 체력 = 1페이즈 × 0.9, 이동 ×1.2~1.35, 예고·숨 고르기 ×0.8, 체력 문턱 졸개도 다시.
- **코드:** 새 파일 `Data/BossData.cs`, `Sim/CombatBoss.cs`(보스 머리 `BossBrain`, 예고 `BossTelegraph`), `View/ArenaRenderer.Boss.cs`(예고와 충격파 그리기), `UI/GameUI.Boss7.cs`(보스 이름, 2페이즈 클래스). 기존 파일은 고리만(주석 `23차-boss7`): `Combat.cs`(SpawnEnemy → SetupBoss, Kill 맨 앞 전환, 전환 중 무적 두 곳, UpdateEnemy, Update 의 예고, 키 `EnemyHeight`), `RunState.cs`(Enemy.brain, telegraphs), `GameDatabase.cs`(bosses), `ArenaRenderer.cs`, `EnemyView.cs`(보스 리그 고르기, 색 곱하기 없음, 뛰어오르기 높이), `GameUI.cs` 한 줄, `Main.uss` 끝, `Main.uxml`/`DevTools.cs`(개발자 모드 "죄종 보스와 바로 싸우기" 줄, "보스 2페이즈로"). BossDef 가 없는 층(무속성)은 예전 공용 보스 행동 그대로.
- **개발자 모드 '보스 바로 클리어'** 는 2페이즈를 건너뛰고 바로 처치(예전 흐름 그대로, BossDevTests). '적 전부 처치'는 1페이즈 보스면 2페이즈 전환.
- **그림 (Codex):** `python tools/make_boss7_prompts.py` → `sh tools/codex_prompts/run_boss7.sh [죄종...]`(참고 그림 = 그 뼈대의 원래 파츠 시트, 시기는 자홍 키) → `python tools/bake_boss7_art.py`(원래 파츠 칸에 맞추고 관절 끝 고정, 피벗 = 원래 칸 아래 가운데 → `art_src/raw/boss7_fit.json`) → MCP execute_code 로 원래 파츠의 가져오기 설정을 베끼고 피벗만 바꿈 → 뼈대 리그를 복제해 `Boss_<죄종>`(type `boss_<죄종>`)으로 그림만 바꿈, `EnemyTemplate.rigs` 에 추가. 7장 모두 한 번에 그려졌고 한도에 안 걸림(약 5분, 3줄 동시).
- **밸런스 (데이터 MCP 입력, 씬 저장):** 1층 기준 1페이즈 체력 교만 2000, 탐욕 2200, 시기 1900, 분노 2100, 색욕 1900, 식탐 2300, 나태 2300 (예전 공용 보스 238, 층 배율 `enemies.hpPerFloor` .18 과 컨셉 `hpScale` 은 그대로 곱함), 2페이즈는 그 0.9배. 피해 16~19 × 패턴 배율 0.9~1.7 (1층 한 번 맞으면 15~32, 주인공 체력 100). 키(캔버스 px) 교만 205, 시기·색욕 195, 나태 190, 탐욕 150, 식탐 148, 분노 145 (로브 뼈대가 가늘어서 크게).
- **보스전 길이 실측 (`BossPatternTests.BotFightLength`, 장비 없음, 자동 전투, 시드 3개 평균):** 자동 조작은 보스 둘레 260px 를 돌며 계속 쏘고 실 6가닥이면 당기며, 예고 안이면 밖으로 빠지고 터지기 직전엔 대쉬(사람보다 잘 피하고 잘 맞힘 → 사람 기준으로는 더 길어짐).
  - 처음 값(체력 950~1150): 1층 28~41초 → 너무 짧아 체력을 약 2배로.
  - 지금: **1층** 교만 66초(50~78), 탐욕 72(66~77), 시기 60(53~65), 분노 69(60~74), 색욕 56(46~66), 식탐 73(66~78), 나태 69(65~74), 받은 피해 4~28, 사망 0. **4층**(장비 없음) 83~115초, 받은 피해 4~48. 실제 4층은 조각과 증강으로 더 세므로 목표 60~120초 안에 들 것으로 봄. 테스트는 1층 평균이 45~150초 밖이면 실패.
- **확인:**
  - EditMode 73개 통과(새 `BossPatternTests` 4개: `SevenDistinctBosses`, `TelegraphHitsOnlyInside`(원 안만 맞음, 대쉬 회피, 부채꼴/직선/고리 판정), `PhaseTwoTransition`(7종 모두 경직 → 넉백 → 체력바 중간쯤 → 2페이즈 가득 → 처치 연출), `BotFightLength`). `CombatTests.ClimbReachesVictory` 는 자동 조작을 무적(`devGod`)으로: 피하지 않는 자동 조작이 식탐 보스(준 피해만큼 회복, 16차 속성 효과)를 영영 못 잡아서.
  - 플레이(에디터): 7종 모두 리그가 관절에 맞게 붙음, 49개 패턴(1페이즈 3 + 2페이즈 4, 7종) 예고 그림을 하나씩 강제로 띄워 찍음 → `Temp/Shots/boss7_sheet_0.png`(교만, 탐욕, 시기, 분노), `boss7_sheet_1.png`(색욕, 식탐, 나태), 원본 `boss7_<죄종>_p1_0~2 / p2_0~3.png`. 크기 비교 `boss7_sizes.png`. 2페이즈 포효 충격파와 넉백 `boss7_phase_roar.png`(주인공 104px 밀림), HUD 는 값으로 확인(전환 중 `refill` 클래스와 체력바 6% → 52% → 95% → 100%, 2페이즈 이름 "탐욕에 미친 맘몬"과 진홍 체력바). 자동 조작으로 실시간 1분 싸움, 콘솔 오류 없음.
  - 플레이 중 고친 것: 식탐 '몸통 내려앉기'가 주인공 자리에 정확히 내려앉으면 방향 벡터가 0이 되어 보스가 비키지 못하고 바늘도 안 맞던 것(겹치면 보는 쪽으로 비켜섬).
- **남은 것 / 사용자 검토:** 사람이 실제로 해 본 손맛(예고 시간, 피해, 길이). 보스별 공격 이펙트 그림은 예전 그대로(터질 때 죄종 색 폭발 + 16차 속성 효과), 패턴마다 전용 Blender 이펙트는 없음. 포효와 예고 소리는 합성음 4개(`telegraph`, `bossslam`, `bossstagger`, `bossroar`) 임시. 걷기·공격 동작은 원래 뼈대(로브/스토커/차저) 동작 그대로. 22차 `bake_22_art.py` 의 맞춘 파츠 피벗은 원래 파츠 피벗을 가운데(.5, .5)로 가정하지만 실제로는 아래 가운데(.5, 0)라서, 캔버스를 넓힌 22차 죄종 파츠는 조금 어긋나 있을 수 있음(이번 boss7 굽기는 아래 가운데로 계산).

## 22차 (2026-11-24 시작) — 8속성 → 칠죄종, 신화 등급 아버지의 도안, 7층, 미래 보기 구슬 연출(Flow 영상), 인게임 그림 전면 교체 — 진행 중

> 작업이 끊기면 여기서 이어 갑니다. 단계를 마칠 때마다 체크합니다. 사용자가 질문에 답한 결정입니다(2026-11-24 저녁).

### 결정 (사용자)
- **속성 8종(화염, 얼음, 번개, 빛, 어둠, 피, 바람, 독)을 칠죄종 7가지로 바꿉니다.** 세트, 층 속성, 상성, 몬스터, 맵, 이펙트, 글꼴, 문구 모두입니다.
- **색 (게임용 조합):** 교만 보라 #7B4FC9, 탐욕 금색 #D9A520, 색욕 진분홍 #D9418C, 시기 독초록 #4FA34A, 식탐 주황 #E07A2A, 분노 진홍 #C62E2E, 나태 회청 #6F8FA8. 구슬, 글씨, 세트, 층 색조에 모두 씁니다.
- **상성 고리:** 교만 → 시기 → 분노 → 나태 → 탐욕 → 식탐 → 색욕 → 교만 (화살표 앞이 뒤에 강함, ×1.5 / ×0.5, 무기 → 몬스터만). 교만은 남을 깔보아 시기를 짓밟고, 시기는 분노에 불을 붙이고, 분노는 게으름을 걷어차고, 나태는 쌓기만 하는 탐욕을 썩히고, 탐욕은 먹을 것을 움켜쥐어 식탐을 굶기고, 식탐은 색욕을 배부르게 잠재우고, 색욕은 교만한 자를 무릎 꿇립니다.
- **세트 효과 (초안 승인, 수치는 임시):** 메인/부가 세트 규칙(16차)은 그대로입니다.
  - 분노: 화상(초당 피해) + 내 체력이 낮을수록 피해 증가.
  - 나태: 둔화, 3겹이면 잠깐 잠듦(멈춤).
  - 시기: 질투의 독(겹 쌓는 도트), 독 걸린 적이 죽으면 옆 적에게 옮음.
  - 식탐: 포식(준 피해의 % 회복), 처치하면 털실 +1.
  - 색욕: 매혹(맞은 적이 잠깐 공격 없이 주인공 쪽으로 끌려옴, 주변 적도).
  - 탐욕: 저당(맞은 적이 받는 피해 +%), 저당 잡힌 적을 처치하면 금화 +N.
  - 교만: 오만(정예, 보스, 체력이 가득한 적에게 피해 +%).
  - 번개 튀기는 없어집니다.
- **조각:** 지금 39개를 모두 지우고 죄종마다 5개(일반 2, 레어 1, 유니크 1, 레전더리 1) = 35개. 아이콘은 Codex로 새로 그립니다. 고유 효과는 유니크와 레전더리 14개.
- **신화 등급 = 아버지의 도안 (레전더리보다 위):**
  - 층을 처음 돌파해 일기를 얻을 때마다 그 장의 도안을 **영구히** 얻습니다(파편 구매 없음, 단추 진열에서 뺌).
  - 등반마다 **1개**를 골라 들고 갑니다(챙기기 칸 한도와 따로).
  - **모든 세트로 셉니다:** 도안에 맞닿은 세트마다 조각 1개로 쳐 줍니다. 도안마다 강한 고유 효과가 하나씩 있습니다. 금빛 테두리로 표시합니다.
  - **두 모습:** 그 장(층)의 보스 욕망을 거절했으면 보통 효과, 흡수했으면 '붉게 물든 도안'(더 강한 효과 + 들고 가면 욕망을 안고 등반 시작). 일기 마지막 줄처럼 가장 최근 선택을 따릅니다.
- **탑은 7층, 일기는 7장, 도안은 7개.** 층마다 죄종 하나(등반마다 순서 무작위, 겹치지 않음). 일기 6, 7장은 새로 씁니다(18차의 피에 젖는 흐름을 이어서).
- **보스 욕망 창:**
  - 욕망 3종(집착, 분노, 갈망)은 죄종과 무관한 캐릭터 고유 능력치라 그대로 둡니다. 죄종 '분노'와 겹치지 않게 욕망 '분노'의 보이는 이름만 '격분'으로 바꿉니다.
  - 문구는 **속삭임 말투**로 바꿉니다. 예(탐욕 층): 제목 "[탐욕의 잔향]", 속삭임 "다 가져도 돼. 원래 네 것이었어.", 흡수 버튼 "욕망을 삼킨다" + "실 끝에 묵직한 힘이 차오른다. 그런데... 왜 이렇게 어지러울까.", 거절 버튼 "고개를 돌린다" + "머릿속이 조용하고 맑다. 손끝이 조금 허전할 뿐이다."
  - 흡수하면 욕망을 **정해진 양만큼 바로** 얻습니다(지금 `desire.absorb` 20). '욕망이 빨리 찬다' 규칙은 넣지 않습니다. 거절은 지금처럼 변화가 없습니다.
- **미래 보기 (모이라 카드 '운명 읽기'를 바꿈):**
  1. 카드 '미래 보기'를 누르면 점성구가 등장합니다 → 기억의 파편을 냅니다 → "자세히 살펴보기 (E)" UI가 뜹니다.
  2. E를 누르면 점성구 안으로 확대됩니다. 확대 전 구도는 모이라가 앉아 구슬을 만지는 모습입니다(모이라 새 자세). 확대되는 동안 구슬 주변이 구슬로 빨려 들어가듯 일그러지며 카메라가 다가가고, 끝에는 구슬이 코앞에 와서 안의 내용이 잘 보입니다.
  3. 구슬 안에서 **Flow로 만든 5초 영상**이 재생됩니다. 이집트 벽화풍으로 과거를 설명하는 듯한 **'탑의 신화'**이며, 죄종마다 하나씩 7개입니다. 영상 화풍은 게임과 맞추지 않아도 됩니다.
  4. 영상과 함께 멘트(자막)가 나옵니다. 글씨 색과 구슬 바깥 주변 색은 그 죄종 색입니다.
  5. 효과는 그대로 다음 등반 1층의 죄종을 알려 주는 것입니다.
  - Flow는 사용자 Chrome(Claude in Chrome 확장)에 로그인된 `flow.google.com`을 씁니다.
- **인게임 스테이지:** 몬스터 4종(스토커, 차저, 슈터, 보스) × 7죄종의 파츠 그림을 새로 그리고, 리그 관절과 동작을 새 그림에 맞춥니다. 층 색조, 정적 소품, 움직이는 장식, 보스 속성 공격, 부가 발동, 결박 폭발, 실 리본, 피해 글꼴도 죄종으로 다시 만듭니다. **다 만든 뒤 사용자 검토를 받습니다.**

### 구현 결정 (이 세션)
- `Element` 열거형은 정수 값을 유지한 채 이름만 바꿉니다: Fire(1) → **Wrath**, Ice(2) → **Sloth**, Lightning(3) → `Unused3`(안 씀), Dodge(4) 그대로, Light(5) → **Pride**, Dark(6) → **Greed**, Blood(7) → **Gluttony**, Wind(8) → **Lust**, Poison(9) → **Envy**. 이렇게 하면 씬에 저장된 `ElementDef`, 연결된 그림과 이펙트가 새 그림이 들어올 때까지 가장 가까운 죄종에 붙어 있습니다(화염 → 분노, 얼음 → 나태, 빛 → 교만, 어둠 → 탐욕, 피 → 식탐, 바람 → 색욕, 독 → 시기).
- 세트 id: `wrath, sloth, envy, gluttony, lust, greed, pride`. 그림 파일 이름의 속성 자리도 이 id를 씁니다(예: `enemy_stalker_head_wrath.png`, `decor_greed_*.png`, `proc_lust.png`).

### 조각 목록 (이 세션이 정함, 수치는 데이터 단계에서)
| 죄종 | 일반 1 | 일반 2 | 레어 | 유니크 (고유 효과) | 레전더리 (고유 효과) |
|---|---|---|---|---|---|
| 분노 wrath | 그을린 골무 | 불씨 핀 | 성난 바늘꽂이 | 피 묻은 가위 (벼랑 끝) | 울부짖는 재봉틀 (분풀이) |
| 나태 sloth | 늘어진 실타래 | 졸린 단추 | 베개 솜 주머니 | 무거운 매듭 추 (무거운 매듭) | 잠든 실패 (실 되감기) |
| 시기 envy | 곁눈질 단추 | 초록 실밥 | 남의 골무 | 조급한 시침핀 (성급한 결박) | 질투의 거울 바늘 (거인 사냥) |
| 탐욕 greed | 금박 단추 | 동전 실패 | 저당 잡힌 반지 | 탐욕의 실 (탐욕의 실) | 금실 물레 (새: 금화가 많을수록 피해) |
| 식탐 gluttony | 부스러기 주머니 | 기름 묻은 실 | 끝없는 식탁보 | 만찬 포크 바늘 (새: 처치하면 잠깐 피해 증가, 겹침) | 삼키는 골무 (새: 처치하면 체력 회복) |
| 색욕 lust | 분홍 리본 | 향수병 단추 | 입맞춤 자수 | 춤추는 무용 신 (도약 일격) | 얽힌 연인의 실 (새: 결박한 적에게 피해 증가) |
| 교만 pride | 광낸 단추 | 왕관 핀 | 거울 달린 줄자 | 높은 굽 골무 (새: 내 체력이 가득하면 피해 증가) | 왕좌의 바늘 (새: 치명타 확률) |
- 아이콘 파일: `Assets/sprites/item_<죄종>_<1~5>.png` (1, 2 일반, 3 레어, 4 유니크, 5 레전더리). 그림은 조각 이름 그대로의 재봉 소품, 죄종 색이 주조색, 기존 `item_*.png`와 같은 화풍과 크기.
- 신화 도안 7장(일기 1~7장): 아버지의 재단 도안, 탑 문장 골무, 낡은 바늘집, 금 간 안경, 미완성 자수틀(기존 `item_pattern_1~5.png` 그대로), 새로 6장 '아버지의 빈 실패', 7장 '이름 없는 수틀'(`item_pattern_6~7.png`). 붉게 물든 모습은 같은 그림을 붉게 물들인 `item_pattern_<n>_tainted.png`(파이썬으로 색 입힘).

### 세션 나누기 (사용자 요청 "세션 분할해서 작업해")
| 세션 | 맡는 일 |
|---|---|
| 조율(이 세션) | 단계 1, 2(코드와 데이터), 신화 고르기 UI, 욕망 창, 마지막 통합과 검토 자료 |
| `sin-art` | Codex 그림: 조각 아이콘 35 + 도안 2 + 붉은 도안 7, 몬스터 파츠 4종 × 7죄종, 정적 소품 7 × 4 (파일과 `TOD/Setup` 연결까지) |
| `sin-vfx` | Blender 시트 7죄종(움직이는 장식, 보스 내려찍기, 탄, 장판, 부가 발동, 결박 폭발, 실 리본) + 피해 글꼴 7 |
| `fate-orb` | Flow 영상 7개(Chrome) + 미래 보기 구슬 연출(모이라 자세, 빨려 드는 줌, 구슬 속 영상, 멘트) |
- Unity 에디터는 하나입니다. 플레이, 테스트, 씬 저장 전에 `Temp/claude_unity.lock`을 확인하고 잡습니다(16차 규칙과 같음). 공유 파일(`Main.uxml`, `GameDatabase.cs`, `GameUI.cs`, `Combat.cs`)은 고치기 직전에 다시 읽고 작게 고칩니다.
- UnityMCP 서버는 조율 세션이 띄운 백그라운드 프로세스입니다(8080). 끊기면 `C:\Users\MinSung\AppData\Roaming\Python\Python313\Scripts\uvx.exe --from "mcpforunityserver==10.3.0" mcp-for-unity --transport http --http-url http://127.0.0.1:8080 --project-scoped-tools`로 다시 띄웁니다.

- **재개 상태 (2026-11-24 20:51):** sin-vfx 완료, fate-orb 완료(둘 다 커밋 전). sin-art 진행 중: Codex 한도라 22:23에 남은 파츠 10장(분노 4종, 식탐 4종, 나태 stalker, charger)을 `run_22.sh enemies_c/a/b`로 자동 재시도하게 걸어 둠(기록 `tools/codex_prompts/run_22_{ec2,ea2,eb2}.out`). 이 세션이 끊겼으면: 그 기록을 보고 원본이 다 있으면 `python tools/bake_22_art.py` → `TOD/Setup/1` → `TOD/Setup/16` → `python tools/preview_sin_rig.py wrath|gluttony|sloth` → 분노, 식탐 플레이 캡처 → 조율 '다음'으로. ChatGPT 웹 대체는 내장 브라우저가 로그인 안 되어 못 씀.
- **재개 (2026-11-24 밤, 사용자 "핸드오프 읽고 이어서, 세션 분할"):** 앞 세션들이 끊겨 세 세션을 같은 이름으로 다시 띄움(같은 폴더 공유). sin-art = 한도로 못 그린 몬스터 파츠 10장(분노 4, 식탐 4, 나태 stalker/charger) + 안 구운 것(시기 charger/boss, 나태 shooter, 나태 소품) 굽기와 연결. sin-vfx = 시트 37장은 구워짐, 실 리본 7 + 피해 글꼴 7 + 연결과 미리보기. fate-orb = 영상 끝, 모이라 만지기 동작부터 단계 5 연출. 조율은 MCP 서버 재기동, 아이콘 재연결, 통합.

### 22차-조율 진행
- [x] 코드 (컴파일 통과, 테스트는 데이터 뒤에 고침):
  - `Element` 이름 변경(전 파일), `SetDef.extra/extraTime/bossSleepScale`, `Enemy.slothStacks/sleepTime/charmTime/pawned`.
  - `Combat.SinPullMultiplier/SinStatus/Leech/SinOnKill`(Combat.cs 세트 효과 절). 부가 발동 `ApplyElementEffect`도 이것을 씀. 잠든 적은 행동 안 함, 매혹된 적은 공격 시작 안 함. 번개 튐 코드는 지움. 색욕 보스는 주인공을 보스 쪽으로 끌어당김.
  - 새 고유 효과 `ItemEffect.GoldThread, Feast, Devour, Embrace, Crown, Pedestal, Tailor`(문구는 `gear.effectTexts`에 데이터로).
  - 신화: `Sim/MythicPattern.cs`(클래스 `Mythic`. 파일 이름 `Mythic.cs`는 Unity가 안 잡아서 MoveAsset으로 바꿈), `Profile.mythicPick`, 버전 4(옛 조각, 진열, 운명 비움), `DiaryEntry.patternTainted`, `PieceDef.desireStart`, 맞닿은 세트마다 1개로 셈(`Gear.Stats`), 등급 합과 챙기기 칸에서 뺌, 단추 진열에서 뺌, 등반 시작 때 `Mythic.Ensure` + 시작 욕망. 일기 크게 읽기에 "들고 가기" 버튼(`diary-page-mythic`, 문구 `diary.mythicCarry/mythicCarried`).
  - 욕망 창: `GameUI.ShowDesire(..., Element sin)`, Main.uxml `absorb-feel/refuse-feel/desire-numbers`, 데이터 `ui.desireTitle/absorbButton/refuseButton/absorbFeel/refuseFeel/desireNumbers`, `ElementDef.sinName/desireWhisper`.
- [x] 데이터(MCP, 씬 저장, 모두 임시값):
  - 세트 7(단계 2/3/5, 효과 수치는 `gear.sets`), 해금 표: 분노, 나태, 시기 0 / 탐욕, 식탐 2 / 색욕, 교만 3.
  - 조각 49 = 죄종 조각 35(0~34, 죄종 순서 분노, 나태, 시기, 탐욕, 식탐, 색욕, 교만 × 일반, 일반, 레어, 유니크, 레전더리) + 신화 보통 7(35~41) + 붉게 물든 7(42~48, 능력치 ×1.5, 효과 강화, `desireStart` 15). 아이콘은 `item_<죄종>_<n>` / `item_pattern_<n>[_tainted]`를 찾고 없으면 옛 그림을 빌림 → **sin-art 그림이 들어오면 아이콘 다시 연결 필요**(같은 이름 규칙으로 다시 찾기).
  - 등급 5 '신화'(금색 #FFC740 근처, 번쩍임 1.2). 고유 효과 문구 7개 추가.
  - 죄종 정의 7(번개 정의 지움): 이름, 색(hint/fate), 층 암시, 속삭임, 임시 미래 보기 문구(fate-orb가 덮어씀), 층 색조. 색욕 보스 끌어당김 140, .45초. 상성 고리. `arena.finalFloor` 7, `desire.perFloor` 5 → 3(7층 합 84).
  - 일기 7장: 옛 5장 → 7장(일곱째 장, 탑의 꼭대기), 새 5장 '끝나지 않는 식탁'(식탐, 나태), 6장 '남의 등불'(시기, 탐욕, 분노). 핏자국 0~1, 파편 층 × 3, 도안 35+i / 42+i.
  - 욕망 창 문구, 욕망 '분노' 이름 → '격분'.
- [x] 테스트: EditMode 51개 통과(새 `MythicPatternFollowsDiaryAndDesire`, `MythicCountsForEveryTouchingSet`, 옛 `DiaryReadGivesShardsAndPattern` 대체, 나머지는 죄종 id로).
- [x] 죄종 효과 테스트 `SinEffectsApply`(나태 잠, 시기 독 옮기기, 탐욕 저당 금화) 통과. EditMode 52개.
- [x] 조각 아이콘 다시 연결(재개 때): `TOD/Setup/1` 뒤 execute_code로 `gear.pieces` 49개의 `icon`을 `item_<죄종>_<n>`(0~34), `item_pattern_<n>`(35~41), `item_pattern_<n>_tainted`(42~48)로 넣고 씬 저장. 49개 모두 그림 있음.
- [x] 재개 때 MCP 재연결: 8080 서버가 꺼져 있어 위 uvx 명령을 백그라운드로 띄움. 서버가 떠도 instances 0이면 Unity 창을 앞으로 가져오면(user32 `ShowWindow(h,9)` + `SetForegroundWindow`) 바로 붙음. `TOD/Setup/1`처럼 오래 걸리는 메뉴는 MCP가 "disconnected while awaiting" 오류를 내도 실제로는 끝남(Editor.log `[TOD] Texture imports configured`로 확인).
- [x] 중간 확인 (20:45): sin-vfx, fate-orb 완료 보고를 캡처로 확인함(`Temp/Shots/fate22_greed_sheet.png` 흐름 정상, `sin22_play_lust.png` 색욕 몬스터 4종과 장미 소품 정상). 색욕 캡처에 옛 공용 소품(마네킹, 바늘꽂이 가위)이 섞여 보이는데, 공용 장식이라 그대로 둠(통합 때 다시 볼 것).
- [~] **사용자 검토 1차 수정 (2026-11-24 밤, 세션 분할):** `set-panel`(세트 효과 패널: 가진 세트만, 비활성 회색, 이름 글씨를 죄종 색, 마우스 올림 단계 창), `fate-orb`(거미 손 흔들림 제거, 회전 없는 정면 가속 줌, 확대 뒤 주변 정지 + 죄종 색 살짝 덮기, 자막 1항목 시간표), `desire-card`(욕망 최대치 강화 = 카드 위 욕망 게이지가 늘어나는 연출, 일기 도안 버튼 글자 잘림). 사용자가 고른 문구:
  - 미래 보기 자막(죄종마다 `fateWhispers` 한 항목): 교만 "왕관이 무거울수록 목은 높아지지. 교만이 너를 기다려." / 탐욕 "반짝이는 건 늘 조금 더 멀리 있지. 탐욕이 너를 부른다." / 색욕 "닿을 듯 말 듯한 손끝, 색욕이 너를 홀린다." / 시기 "곁눈질은 독이 되어 스며들지. 시기가 너를 지켜봐." / 식탐 "한 입만 더, 그 말은 끝나지 않지. 식탐이 너를 삼킨다." / 분노 "타오르는 건 적이 아니라 너야. 분노가 깨어난다." / 나태 "눈꺼풀 위에 잠이 모래처럼 쌓여. 나태가 너를 재운다."
  - 욕망 최대치 강화: "실 끝이 더 많은 욕망을 견딘다. 손끝이 뜨겁다." (`desire-card`에 전달함)
  - [x] 자막 7개를 `db.elements.defs[].fateWhispers`(죄종마다 1항목)에 넣고 씬 저장. 세 세션 모두 완료, 캡처 확인함(`setpanel22_*`, `desire22_vessel_final_sheet`, `desire22_diary_sheet`, `fate22b_sloth_sheet`. fate 캡처의 자막은 바꾸기 전 옛 3줄).
  - [x] set-panel이 찾은 버그 고침: 신화 도안(`set` 빈 문자열)이 판에 있으면 `db.Set(def.set)`이 null이라 재봉 상자 그리기가 멈춤 → `GameUI.PieceSet(def)`(세트가 없으면 등급 이름 '신화'와 등급 색으로 된 가짜 세트)로 7곳 바꿈. 캡처 `Temp/Shots/coord22_mythic_board.png`(금색 도안, '신화' 꼬리표, 맞닿은 분노에 1개로 셈). EditMode 52개 통과. 커밋 전.
- [ ] 다음(조율): sin-art가 남은 파츠 10장을 다 굽고 연결하면 플레이 캡처(욕망 창, 일기 도안 버튼, 세트 패널, 7죄종 층 전부, 조각 아이콘이 재봉 상자에 나오는지), 검토 자료(사용자 검토)

### 단계
- [x] 1. 코드: 열거형 이름, 세트 효과 7종(잠, 독 옮기기, 털실, 매혹, 저당 금화, 교만, 분노 체력 비례), 상성 고리, 7층, 신화 등급(모든 세트로 셈, 두 모습, 영구 보유와 등반 1개), 욕망 창 문구 구조, 테스트
- [x] 2. 데이터(MCP): 세트 7, 조각 35 + 도안 7, 죄종 7(색, 층 암시, 미래 보기 멘트, 층 색조, 보스 공격), 일기 7장, 욕망 창 문구
- [x] 3. 조각 아이콘 35 + 도안 7 (Codex), 붉은 도안 7, 조각 49개 연결
- [x] 4. Flow 영상 7개 (이집트 벽화풍 탑의 신화, 5초) → `Assets/Video/fate_<죄종>.mp4`
- [x] 5. 미래 보기 연출: 점성구 등장, 파편, "자세히 살펴보기", 모이라 구슬 만지는 자세, 빨려 드는 줌(PostFX), 구슬 속 영상(원형), 멘트, 죄종 색 주변
- [x] 6. 몬스터 파츠 4종 × 7 (Codex) + 리그 맞추기 (28/28, 2판 프롬프트로 죄종 느낌 강화)
- [x] 7. 맵: 층 색조, 정적 소품 7 × 4 (Codex), 움직이는 장식 7 (Blender)
- [x] 8. Blender 이펙트: 보스 공격(내려찍기, 탄, 장판), 부가 발동, 결박 폭발, 실 리본, 피해 글꼴 7
- [ ] 9. EditMode 테스트(52개 통과, 각 세션 확인), 플레이 캡처, 검토 자료(사용자 검토)

### 22차-sin-vfx (Blender 죄종 이펙트 시트, 실 리본, 피해 글꼴) — 완료(커밋 전, 사용자 검토 대기)
- **진행:** [x] 시트 37장(부가 발동 7, 내려찍기 7, 탄 7, 장판 2(분노, 시기), 맵 장식 7, 결박 폭발 7, 각 `_glow`) [x] 실 리본 7 [x] 피해 글꼴 7 [x] `TOD/Setup/1`, `16` 실행 [x] 데이터 연결(`visual.tones`, `bind.looks`, `bindArt`, 죄종 `ElementDef`의 procFx, boss.fx/bullet/pool, animated, bindBurst) [x] 미리보기, 플레이 캡처 [x] EditMode 52개 통과
- **결정:** `BindStyle`에 죄종 7가지를 끝에 붙입니다(Wrath 8 ~ Envy 14, 옛 8종 값은 그대로). 옛 속성 시트(`*_fire_*` 등)는 지우지 않고 시트 표에 `legacy`로 남겨 메타만 씁니다(기본 실행은 죄종만 굽기). 실 리본, 피해 글꼴도 같은 방식(옛 파일 그대로, 기본 실행은 죄종만).
- **시트:** 그림 함수 `tools/render_element_vfx_sins.py`(`render_element_vfx.py`가 exec로 읽음). 다시 굽기 `blender -b -P tools/render_element_vfx.py -- C:/Project/TOD [그룹|시트|죄종]`, 확인 `python tools/preview_element_vfx.py 22` → `Temp/Shots/vfx22_<그룹>.png`. 형식, 피벗, 그리기 폭은 16차 표와 같습니다. 콘셉트: 분노 진홍 불길 가시와 갈라진 땅, 나태 졸음 구름과 초승달과 Z, 교만 금관과 보랏빛 후광, 탐욕 금화와 금실 올가미, 식탐 이빨 아가리, 색욕 하트와 장미 꽃잎, 시기 초록 눈과 가시 덩굴.
- **실 리본:** `tools/render_bind_ribbons_sins.py`(`render_bind_ribbons.py`가 exec로 읽음, 인자 없으면 죄종만) → `Assets/vfx/bind/bind_<죄종>_thread|trail_core|rim.png`, `_head_core|rim.png`. 무늬: 분노 날 선 불길 가시와 달아오른 균열과 불씨, 나태 굴러가는 구름 덩이와 떠오르는 Z, 교만 꼬인 두 가닥과 짧은 햇살과 네 갈래 별, 탐욕 금실 두 가닥과 빙글 도는 금화 꿰미, 식탐 꿀꺽 부푼 덩이가 흐르는 굵은 줄과 양옆 이빨과 침방울, 색욕 땋은 세 가닥과 두근거리는 하트와 꽃잎, 시기 가시 덩굴과 잎과 독방울. 넓은 빛(rim)이 늘 가운데 띠를 덮고 심(core)은 가늘고 옅게. 확인 `python tools/preview_bind_ribbons.py 22` → `Temp/Shots/sin22_vfx_ribbons.png`.
- **결박 덮개, 입자(코드):** `ArenaRenderer.CodeStyle`이 죄종을 가장 가까운 옛 모습으로 바꿔 코드 장식만 빌립니다(분노 → 화염 불길 혀, 나태 → 어둠 연기 덩이, 식탐 → 피 방울, 시기 → 독 거품, 교만, 탐욕, 색욕 → 금실 반짝임). 결박 폭발은 시트(`bindBurst`)가 그리므로 코드 모양은 안 씁니다.
- **`bind.looks` (죄종 7, 글자 "분노 결박!" 등):** 다섯 가닥이 정확히 겹치면 가산이라 하얗게 날아가서 낮췄습니다: glow = 죄종 색 × .85, color = (죄종 색 15% 흰색 섞음) × .7, core = (35% 흰색 섞음) × .25, 나태는 color, glow를 한 번 더 .75, .8배. cover 분노 .85, 시기 .75, 교만 .7, 식탐, 색욕 .6, 나태, 탐욕 .5. `visual.tones`의 죄종 7은 bindStyle = 같은 이름 죄종, 색은 죄종 색(glow = 죄종 색, color = 밝게, core = 아주 밝게)으로 바꿨습니다(옛 속성 색이 남아 있었음).
- **피해 글꼴:** `python tools/bake_element_fonts.py 22` → `Assets/Art/Generated/damage_font_<죄종>.png`(위→아래 3색 그라디언트, 죄종 잉크 외곽선, 죄종 빛). 치명타 글꼴은 그대로. `tones[].damageFont`에 글자 13개 연결(높이 30, 간격 −.08 유지).
- **캡처 (`Temp/Shots/`):** `sin22_vfx_sheets_<boss|proc|decor|bind>.png`(시트 미리보기), `sin22_vfx_ribbons.png`, `sin22_vfx_fonts.png`, 플레이: `sin22_vfx_bind_pull.png`/`_zoom.png`(7죄종 결박 당기기, 실 리본과 결박 폭발), `sin22_vfx_proc_boss.png`(부가 발동, 보스 내려찍기, 탄, 결박 폭발, 움직이는 장식), `sin22_vfx_numbers.png`(7죄종 피해 숫자). 원본 프레임은 `Temp/Shots/sin22_raw/`. 캡처는 플레이 중 `execute_code`로 `GameController.Update`를 여러 번 부르고 `Camera.Render`로 찍었습니다(`r.devFreeze`, `Combat.Pull` 리플렉션).
- **남은 것:** 실제 속도로 보는 느낌(정지 화면만 봄). 결박 당기기 처음 .4초의 흰 칼날 선(`DrawCut`, 모든 속성 공통)은 그대로라 잠깐 가운데가 하얗게 보입니다. 장판은 분노, 시기만 있습니다(화상, 중독만 장판을 씀). 보스 탄은 128px 칸이라 크게 그리면 흐릴 수 있음. 플레이 캡처의 맵 소품 일부는 sin-art가 아직 굽는 중인 그림.

### 22차-sin-art (Codex 그림: 조각 아이콘, 도안, 죄종 몬스터 파츠, 정적 소품) — 진행 중
- **흐름:** `python tools/make_sin_prompts.py`(프롬프트) → `sh tools/codex_prompts/run_22.sh <icons|decor|enemies_a|enemies_b>`(줄마다 백그라운드로 따로 돌림, 이미 있는 그림은 건너뜀, 한도면 `QUOTA`, 기록 `tools/codex_prompts/run_22_*.out`) → `python tools/bake_22_art.py`(굽기) → MCP `TOD/Setup/1. Texture Imports` → `TOD/Setup/16. Element Art`.
- 원본 시트: 아이콘 `art_src/raw/sin_icons_a`(분노, 나태) `_b`(탐욕, 식탐) `_c`(색욕, 교만) `_d`(시기, 자홍 키), 도안 `sin_patterns.png`, 몬스터 `enemy_<종류>_parts_<죄종>.png`, 소품 `decor_<죄종>.png`. 시기는 자홍 키, 나머지는 초록 키.
- **리그 맞춤 (이 세션이 정함):** 뼈대 템플릿은 종류마다 하나를 모든 죄종이 같이 쓰므로, 리그 값 대신 **그림을 관절에 맞춥니다.** `bake_22_art.py`가 새 파츠의 가로세로 비율이 원래 파츠와 10% 안이면 16차처럼 원래 칸에 꼭 맞추고, 더 다르면(왕관, 망토, 부푼 배) 찌그러뜨리지 않고 같은 배율로 줄여 관절 끝(팔다리와 몸통은 위 끝 가운데, 머리는 아래 끝 가운데)을 원래 자리에 놓고 튀어나온 만큼 캔버스를 넓힙니다. 넓힌 파츠의 피벗은 `art_src/raw/sin_parts_fit.json`에 적고, `ElementArtSetup.ImportSkins`가 그 피벗(사용자 지정)과 원래 PPU로 가져옵니다(작은 수정). 확인은 `python tools/preview_sin_rig.py [죄종]` → `Temp/Shots/sin22_rig_<죄종>.png`(원래, 죄종 쉬는 자세, 걷기).
- 붉은 도안: `taint()`가 가장자리부터 스며든 핏빛 + 번진 핏자국 + 흘러내린 자국 + 튄 핏방울을 입힙니다. 모양, 크기, 잉크 외곽선은 그대로입니다. 신화 금빛 테두리는 그림에 없고 UI가 그리므로 그대로 씁니다.
- **진행:** [x] 아이콘 35 [x] 도안 6, 7 + 붉은 도안 1~7 [x] 몬스터 파츠 28시트 [x] 소품 28 [x] 연결 메뉴(Texture Imports → 16. Element Art, 7죄종 모두 파츠 23장, 씬 저장함) [x] 미리보기 7죄종(`sin22_rig_<죄종>.png`, 모아 보기 `sin22_rig_all.png`) [x] 플레이 캡처 7층(`Temp/Shots/sin22_play_<죄종>.png`) [x] EditMode 52개 통과
- 플레이 캡처 방법: 플레이 → `execute_code`로 `GameController.StartRun()`, `Run.devGod = true`, `Run.enemies.Clear()`(DevKillAll은 보스를 죽여 라운드가 끝나므로 쓰지 않음), `Combat.DevSetFloorElement(Run, Element.X)`, `arena.BeginRound(Run)`, `Combat.DevSpawn` 4종을 주인공 위쪽 한 줄에 놓고 `Run.devFreeze = true` → `manage_camera screenshot`(Temp/Shots). 게임이 포커스를 잃어 일시 정지 창이 뜨면 `TogglePause()`.
- **죄종 느낌 강화 (22:05~22:45, 이어받은 세션 3, 완료):** 사용자 요청 "층마다 그 죄종 느낌 나게 몬스터와 보스 그림을 다시". 게임 화면에서 탐욕(갈색으로 보임), 색욕(칙칙한 와인색, 원래 분홍 몬스터와 비슷)이 약해 다시 그림. `make_sin_prompts.py` 몬스터 프롬프트 2판: 죄종 색이 몸 전체를 덮고(원래 분홍 눈, 실도 죄종 색으로) 큰 상징 하나(분노 갈라진 붉은 뿔과 불씨, 나태 줄무늬 수면 모자, 시기 옆눈질하는 초록 눈과 가시 덩굴, 탐욕 번쩍이는 금화 비늘과 금사슬, 식탐 부푼 배와 큰 입과 턱받이, 색욕 큰 분홍 리본과 하트와 흰 레이스, 교만 왕관과 망토), 보스는 `BOSS` 줄로 그 층의 주인답게(분노 불타는 뿔 왕관과 달군 쇠사슬 등), 채도 보통. 옛 탐욕, 색욕 원본은 `art_src/raw/sin_v1/`. `run_22.sh` 세 줄을 겹치지 않게 나눔(a: 분노, 식탐, 나태 스토커, 차저 / b: 분노, 식탐, 색욕 슈터, 보스 / c: 탐욕 4, 색욕 스토커, 차저), 하나만은 `run_22.sh enemies_one <종류> <죄종>`. 결과: 18장(없던 10 + 탐욕 4 + 색욕 4)을 22:24~22:32에 그렸고 한도에 안 걸림. 시기 보스도 새 프롬프트로 다시(가시 덩굴 왕관, 감긴 초록 뱀). 옛 시기 보스는 `sin_v1/`. 그대로 둔 것: 교만 4, 시기 스토커, 차저, 슈터, 나태 슈터, 보스(1판, 죄종이 잘 읽힘).
- **새 파츠 연결 주의:** 새 PNG는 MCP `refresh_unity`(force, assets)로 먼저 가져온 뒤 `TOD/Setup/1`, `16`을 돌려야 합니다(안 하면 그 죄종 파츠 0장). `16. Element Art`는 씬의 `GameDatabase`를 고치므로 씬 저장이 필요합니다.
- **플레이 캡처 (3판):** 게임 화면 1920x1080에서 주인공 x 기준 −260, −100, +120, +330(왼쪽 상태 창에 가리지 않게), y −20. 라운드가 계속 적을 부르므로 `r.roundKind = RoundKind.Boss`로 바꾸고, 찍기 직전에 `r.enemies.RemoveRange(4, ...)`로 4마리만 남김. 프로필은 찍기 전에 `Temp/profile_backup_sinart3.json`에 두었다가 되돌림.
- **남은 것 (사용자 검토):** 식탐 보스 머리가 커서(1.74배, 냄비 대신 뼈 엇갈린 모자처럼 보임) 해적 모자 같다는 느낌이 들 수 있음. 마음에 안 들면 `mv art_src/raw/enemy_boss_parts_gluttony.png art_src/raw/sin_v1/` 뒤 `sh tools/codex_prompts/run_22.sh enemies_one boss gluttony` → 굽기 → 위 연결. 실제 움직임(걷기, 공격)은 정지 화면과 `preview_sin_rig.py` 걷기 자세만 봄. 교만 4장과 시기 3장, 나태 슈터, 보스는 1판 프롬프트 그림(분홍 실이 남아 있음).
- **이어 받은 세션 결정 (20:20):** Codex 한도(22:21까지)라 내장 브라우저 ChatGPT를 열었으나 로그인되어 있지 않아(비밀번호 입력 불가) 쓰지 않고, 22:23에 `run_22.sh enemies_c/a/b` 세 줄을 다시 돌리게 걸었습니다(기록 `tools/codex_prompts/run_22_{ec2,ea2,eb2}.out`). `ElementArtSetup`의 소품 연결은 옛 속성 소품(`decor_fire_*` 등)을 빼고 그 죄종 소품만 남기게 고쳤습니다. `bake_22_art.py` 소품 굽기에서 이웃 칸에서 넘어온 작은 조각(큰 덩어리에서 40px 넘게 떨어진 것)을 뺍니다.

### 22차-fate-orb (미래 보기 구슬 연출) — 완료(커밋 전)
- **영상 (끝):** Flow(flow.google.com, 프로젝트 "11월 24 - 20:02"), 모델 Omni 1.2 Flash, 16:9. 크레딧이 하루 20 정도(오후 2:26 충전)라 교만만 720p 5초 2개 중 하나를 골랐고, 나머지 6개는 **360p 3초 1개씩**입니다(다시 뽑지 못함). 게임에서 영상 길이를 `hub.fateShow` 재생 시간(5초)에 맞춰 늦춰 틉니다. ffmpeg 가 없어 자르지 않았습니다.
  - `Assets/Video/fate_<pride|greed|lust|envy|gluttony|wrath|sloth>.mp4`. 프롬프트는 공통 "Ancient Egyptian tomb wall painting coming to life, flat painted figures in strict side profile, sandstone wall texture, hieroglyph band frame, dominant color <죄종 색>, <장면>, slow solemn movement as if an old legend is being told, main action centered, no text".
  - 크레딧이 차면 720p 5초로 다시 뽑는 것을 권합니다(한 개 15크레딧).
- **연출 (단계 5, 끝):**
  - 흐름: 카드 '미래 보기' → 확인 → 탁자 점성구가 살짝 떠오르며 죄종 색으로 빛남 → 파편 불티가 점성구로(다시 보기는 불티 없음) → 점성구 위 "E 자세히 살펴보기" 안내 → E(또는 누름) → 모이라가 두 앞다리로 구슬을 감싸 쥠(점성구는 다시 내려앉음) → 둘레가 구슬로 빨려 드는 일그러짐 + 카메라가 구슬로 다가감 → 유리 안에 죄종 영상, 아래에 죄종 색 속삭임 자막 → 끝나면 `endHold` 뒤(또는 E, 누름) 줌이 풀리며 돌아옴 → 모이라가 `fateLine`을 한 줄로 남김. Esc는 언제든 건너뛰기.
  - 코드: `UI/GameUI.FateShow.cs`(시간표, 다시 씀), `View/FateOrbView.cs`(새: 카메라 줌, 리그 `BallLift/Touching`, 구슬 재질 값, VideoPlayer, PostFX 전역값), `Shaders/FateOrb.shader`(새: 큰 점성구 위에 유리 마스크 `moira_ball_glass` 안으로 영상을 볼록 렌즈처럼, 가장자리는 죄종 색), `Shaders/PostFX.shader`에 `FateWarp`(구슬 바깥이 더 먼 곳을 가져오고 휘감김) + `FateTint`(구슬 바깥 죄종 색), `_TOD_Enabled`가 0인 허브에서도 돎. `GameController.ShowFate`, E 키는 `ui.AdvanceFate`. 데이터 필드: `ElementDef.fateVideo/fateWhispers`, `FateShow`의 22차 값들, `HubView.fateOrb`.
  - 결정: 줌은 화면 UI가 아니라 **월드 카메라**로 합니다(구슬이 커져도 선명하게 `moira_ball_big`을 같은 자리에 그림, MoiraRig 19차 계산 그대로). 카메라 크기는 지수로 섞어 배율이 고르게 줄고, 중심은 크기에 비례해 구슬로 갑니다. 자막은 줄마다 `lineTime` 초(영상 5초보다 길면 영상 마지막 장면에 멈춘 채 이어짐). 옛 20차 가운데로 나오는 구, 빛, 어두운 글자 UI는 지웠습니다(Main.uxml `fate` 안, Moira.uss).
  - 영상이 보이는 동안(줌 55%부터)은 구슬을 감싼 앞다리보다 앞에 그립니다(`FateOrbView.aboveHands` 500). 그 전에는 손이 구슬 앞이라 '만지는' 모습이 보이고, 바뀌는 순간은 일그러짐이 가장 셀 때라 튀지 않습니다. 모이라는 연출 동안 카드를 내려놓고(`Talking` false) 끝나면 다시 듭니다.
  - 씬(MCP, 저장): `Hub/Moira/FateOrb`(SpriteRenderer `moira_ball_big` + `Materials/FateOrb.mat`, Actors 층, VideoPlayer(RenderTexture `Materials/FateVideo.renderTexture` 960×540, 소리 없음), FateOrbView), `MoiraRig.fateOrb`, `HubView.fateOrb`.
  - 데이터(MCP, 저장): 카드 `hub.fateName` '미래 보기', 설명, 확인 문구, '본 미래 다시 보기'. 죄종 7개 `fateVideo`, `fateWhispers` 3줄(속삭임: "아주 옛날..." 신화 → 그 층이 어떻게 됐는지 → "쉿... 네 첫 층은 X야" + 경고), `fateLine`(끝난 뒤 모이라 한 줄, 짧게). `fateShow`: 떠오름 .8초 14px, 불티 .35초 뒤, 안내 "자세히 살펴보기", 감싸기 .8초, 줌 2.4초 채움 .78(구슬을 조금 위로, 자막 자리), 일그러짐 .55(남는 것 .12), 물들임 .7, 영상 5초 + 번짐 .7초, 자막 줄 2.1초, 끝난 뒤 2.2초에 저절로 돌아감, 풀림 1.1초, 소리 whisper / desire / unlock.
- **확인:** EditMode 52개 통과. 플레이 캡처 `Temp/Shots/`: `fate22_cards`(카드 이름), 시기(파편 낸 흐름) `fate22_envy_1prompt ~ 6end`, 교만 `fate22_pride_1rise ~ 8close`, 분노 `fate22_wrath_sheet`(0.7~14.5초 12장, 낱장 `fate22_wrath_z*`), 탐욕 `fate22_greed_sheet`(낱장 `fate22_greed_z*`), 색욕 Esc 건너뛰기 `fate22_lust_esc_ab`(카메라 크기, 위치, PostFX 값이 원래대로 돌아옴을 값으로도 확인). 프로필은 `Temp/profile_backup_22fate.json`에서 되돌림.
  - 캡처는 MCP 스크린샷이 UI를 빼먹는 때가 있어 `ScreenCapture.CaptureScreenshot`를 `EditorApplication.update`로 시간 맞춰 찍었습니다.
- **남은 것:** 사람이 실제 속도로 본 느낌(줌 속도, 일그러짐 세기, 자막 길이). 나태, 식탐 영상은 플레이로 돌려 보지 않았습니다(같은 경로). 6개 영상이 360p 3초라 5초로 늦춰 틀면 조금 끊겨 보일 수 있습니다(크레딧이 차면 720p 5초로 다시 뽑기). 자막은 영상 장면을 보고 쓴 것이 아니라 죄종 신화로 썼으니, 영상과 어긋나면 `fateWhispers`만 고치면 됩니다. 일그러짐 동안 PostFX 잉크 외곽선이 늘어난 손 가장자리에 이중선처럼 보이는 곳이 있습니다.
- **2차 (2026-11-24 21:30, 사용자 피드백 "손 흔들림이 어지럽다, 시계 방향 회전 줌 대신 정면 가속 줌, 확대 뒤 주변은 완전히 정지 + 죄종 색 살짝") — 완료(커밋 전):**
  - **손, 몸 정지:** `MoiraRig.Motion`(새, 기본 1)이 반복 동작(idle 숨쉬기, touchLoop 손 흔들림, 점성구 맥박과 빛) 시간 `loopTime`의 빠르기입니다. 0이면 지금 자세 그대로 멈춥니다(튀지 않음). 한 번 치는 동작(카드 들기, 구슬 감싸기 `touch` 0.9초)은 원래 시간 그대로라 끝까지 갑니다. `FateOrbView.Still`(0~1)이 `rig.Motion = 1 - Still`로 넣고 `End`가 1로 되돌립니다.
  - **정면 가속 줌:** 줌 진행 `zoom = ze^zoomPower`(이즈인, 점점 빨라짐). 카메라 크기는 원래대로 지수로 섞어 배율 기준으로도 가속입니다. PostFX `FateWarp`의 휘감김(회전)과 `_Time` 일렁임을 지우고, 구슬 바깥이 구슬 쪽으로 곧게 당겨지는 것만 남겼습니다(`_TOD_FateSwirl.w`). 새 `FateFetch`가 구슬 중심을 향한 직선으로 12번 가져와 섞는 줌 블러(`_TOD_FateBlur`, 화소마다 고정된 어긋남으로 겹 잔상 없이)입니다. 당김과 번짐은 줌 속도(`ze^(power-1)`)를 따르다 멈춘 뒤 `rushFade`에 걷힙니다.
  - **확대 뒤 고요:** 영상 동안 당김 0, 번짐 0, 남는 일그러짐(`swirlRest`) 0, 모이라 정지. 허브에서도 `_TOD_Enabled`가 1이라(에디터 새 플레이에서도 1, 앞 기록의 "허브는 0"은 틀림) PostFX 촛불 깜빡임(화면 밝기 ±1.7%)이 돌고 있어서, `_TOD_FateStill`(= Still)이 1이면 깜빡임도 멈춥니다. 죄종 색 덮개 `FateTint`는 원래 시간에 따라 변하지 않으며 세기만 .7 → .35로 낮췄습니다.
  - **돌아올 때:** 회전 없이 `EaseInOut`으로 풀리고(`zoomOutTime` 1.3초), 모이라 움직임도 같은 비율로 서서히 돌아옵니다.
  - **자막 시간표 (조율 세션 요청으로 고침, 죄종마다 두 문장 한 줄):** 한 줄이면 영상 0초에 나타나(`lineFade` .35초) 영상 5초가 끝날 때 맞춰 사라집니다(4.65~5.0초 페이드 아웃, 확인 `Temp/Shots/fate22b_oneline.txt`, `fate22b_oneline_b.png`). 여러 줄이면 영상이 반쯤 번진 뒤(.35초)부터 한 줄 자리 = max(`lineTime` 1.6, (영상 5초 − 첫 자막 때) ÷ 줄 수)로 나오고, 마지막 줄도 자막이 끝날 때 사라집니다. 영상이 끝난 뒤 `endHold` 2.2초는 자막 없이 마지막 장면과 돌아가기 안내만 남습니다.
  - 데이터(MCP, 씬 저장) `hub.fateShow`: `zoomTime` 2.4 → 1.7, 새 `zoomPower` 2.6, `swirlStrength`(이제 당김 세기) .55 → .35, `swirlRest` .12 → 0, 새 `rushBlur` .3, `rushFade` .35, `freezeTime` 1(줌 시작 뒤 이만큼에 걸쳐 모이라가 멈춤, 영상 시작 때는 반드시 1), `tintAmount` .7 → .35, `lineTime` 2.1 → 1.6, `zoomOutTime` 1.1 → 1.3.
  - 코드: `HubData.FateShow`(필드 4개), `MoiraRig`(`Motion`, `loopTime`), `FateOrbView`(`Blur`, `Still`, 전역 `_TOD_FateBlur/_TOD_FateStill`), `GameUI.FateShow.cs` 4~6단계, `PostFX.shader`(`FateWarp`, `FateFetch`, 촛불 깜빡임).
  - **확인:** EditMode 52개 통과. 캡처 `Temp/Shots/fate22b_<pride|wrath|sloth>_*`(E 뒤 0.9 줌 시작, 1.65 가속, 2.1, 2.35 빠름, 2.6 도착, 4.0/6.5 영상, 10.4 풀림)와 시트 `fate22b_*_sheet.png`, 값 기록 `fate22b_<죄종>.txt`. 영상 동안 손(RA_low, LA_low), 몸, 카메라 위치가 소수 넷째 자리까지 같고, 나태 영상 7장(3.6~6.5초)의 구슬 바깥 화면 모서리 밝기가 모두 같습니다(차이 지도 `fate22b_sloth_diffmap.png`: 바뀌는 곳은 구슬 안 영상과 자막뿐). 프로필은 바뀌지 않았음을 확인(`Temp/profile_backup_22fate2.json`).
  - **남은 것:** 사람이 실제 속도로 본 느낌(가속 세기 `zoomPower`, 번짐 `rushBlur`, 줌 시간). 줌이 끝나는 순간 카메라가 바로 멈추고 번짐이 .35초에 걷히는 식이라, 멈춤이 세게 느껴지면 `rushFade`를 늘리거나 `zoomPower`를 낮춥니다.

### 22차-set-panel (재봉 상자 세트 효과 패널: 가진 세트만, 마우스 올림 창) — 완료(커밋 전)
- **목록:** 판에 가진 세트만 보입니다(`Gear.Stats`의 `groups[id].size > 0`, 신화 도안은 맞닿은 세트마다 1개로 세는 규칙 그대로). 한 줄 "이름 (개수)" + 오른쪽 메인/부가 꼬리표, 그 아래 지금 단계 효과를 짧게(`SetDef.brief`, 줄바꿈 허용). 첫 단계에 못 미친 세트는 회색 한 줄 "시기 (1/2)". 색 동그라미는 지우고 이름 글씨를 죄종 색으로(켜짐: 죄종 색을 밝혀 잉크 외곽선, 꺼짐: 같은 색조를 회색 쪽으로 60% 흐리게). 켜진 세트는 왼쪽 띠가 죄종 색. 하나도 없으면 "판에 조각을 놓으면 여기에 세트가 나옵니다."(Main.uxml `set-empty`).
- **마우스 올림 창(`set-tip`, Main.uxml 재봉 상자 안):** 어두운 찢긴 종이(`panel_dark`), 세트 이름(죄종 색) + "4 / 5", 메인/부가 설명(`ui.setMain/setSub`), 설명 한두 줄(`SetDef.description`), 단계마다 한 줄 "(2) 분노 피해 +2, 화상 초당 2, ..."(달성 흰색, 못 달성 회색, 숫자 칸을 나눠 줄바꿈돼도 숫자 아래로 안 들어감). 세트 패널 오른쪽 바깥에 붙고 화면 밖으로 나가지 않게 자리를 고칩니다. 판이 다시 그려지면 같은 세트 창은 새 값으로, 세트가 사라지면 닫힘.
- **파일:** `Slots.uxml`(set-entry 다시 씀, set-tier 지우고 `set-tip-tier` 추가), `Main.uxml`(`set-empty`, `set-tip`), `Main.uss`(세트 패널 구역 다시 씀, 옛 `.set-swatch/.set-tier/.tier-*` 지움), `GameUI.cs`(`RenderSets` 다시 씀 + `SetNameColor/SetTierText/ShowSetTip/MoveSetTip/HideSetTip`), `GameDatabase.cs`(`SetDef.brief/description`, `UiText.setListCount/setListNeed/setMainTag/setSubTag/setTierLine`).
- **데이터(MCP, 씬 저장):** 세트 7개 `brief`(예: 분노 "화상 초당 {0}", 탐욕 "저당 +{0}, 금화 +{1}")와 `description`, 문구 `setListCount` "({0})", `setListNeed` "({0}/{1})", `setMainTag` "메인", `setSubTag` "부가", `setTierLine` "({0})".
- **확인:** EditMode 52개 통과. 캡처 `Temp/Shots/setpanel22_list.png`(분노 4 메인, 탐욕 2 부가, 시기 1/2 회색), `setpanel22_tip_wrath/greed/envy.png`(달성 단계 흰색, 못 달성 회색, 꺼진 세트는 모두 회색). 캡처는 플레이 중 `ShowSetTip`을 리플렉션으로 불러 띄웠고(실제 마우스 올림은 사람 손으로 안 봄), 프로필은 `Temp/profile_backup_22setpanel.json`에서 되돌림.
- **찾은 문제(이 단계 밖, 조율 세션 몫):** 신화 도안(`gear.pieces[35~48]`, `set` 빈 문자열)이 판에 있으면 `GameUI.BuildPiece`의 `db.Set(def.set).color`에서 NullReference로 재봉 상자 그리기가 멈춥니다. 목록 줄과 조각 정보 창(`ShowTip`의 `db.Set(def.set).name`)도 같은 문제가 있을 것입니다(`db.Set(` 8곳). 그래서 세트 패널 캡처에는 도안을 넣지 않았습니다.
- **남은 것:** 사람이 실제 마우스로 올려 본 느낌. 세트 이름이 진한 색(분노 진홍, 교만 보라)이라 어두운 바탕에서 조금 어두울 수 있음(`SetNameColor` 밝힘 값 .3).

### 22차-desire-card (모이라 카드 '욕망 최대치' 강화 연출, 일기 도안 버튼 잘림, 인벤토리 확장 도장 알림) — 완료(커밋 전)
- **욕망 최대치 연출:** 강화를 확인하면 아래 작은 알림(`ui.upgradeDone`) 대신 카드 위에 욕망 게이지가 나타납니다. 인게임 욕망 바와 같은 잉크 틀(`bar-frame`, `meter_frame`)과 보라 결(`meter-fill desire`)을 크게 씁니다. 흐름: 나타남(위에서 내려앉음) → 틀이 이전 최대치 길이에서 새 최대치 길이로 **오른쪽으로만** 자람(왼쪽 끝 고정, 살짝 지나쳤다 돌아옴), 숫자가 함께 오름, 이전 최대치 자리에 금빛 바늘땀 → 새로 생긴 자리가 밝은 연보라로 차오름 → 다 차면 번쩍(뒤 빛, 틀 살짝 커짐)하고 원래 욕망 색으로 가라앉음 → 제목 아래 감성 문구가 한 줄씩 떠오름 → 저절로 사라짐. 카드는 그대로 누를 수 있습니다(연출은 picking 무시). 다락을 떠나면 바로 숨습니다.
  - 길이(px) = `barBase + (최대치 - desire.maxBase) * unitPx`, `barMax`까지. 지금 값으로 100 → 110이면 480 → 560px, 최대(10단계, 200)는 1280px.
  - 코드: `UI/GameUI.Vessel.cs`(새, `ShowVessel/HideVessel/TickVessel`, `TickMoira` 첫 줄에서 부름), `GameController.ConfirmUpgrade`(욕망 최대치면 `ui.ShowVessel(이전, 새 최대치)`, 아니면 예전 알림). UXML `Main.uxml` attic 안 `vessel`(제목, 아이콘, 틀, 채움, 새 칸, 바늘땀, 반짝, 숫자, 문구 3줄), 모양 `Moira.uss` 끝 `.vessel*`.
  - 데이터 `HubConfig.vesselShow`(`VesselShow`): barBase 480, unitPx 8, barMax 1300, appear .45, growDelay .35, grow 1.2, fill .7, lineDelay .5, lineGap .7, hold 3.2, fade .6, newColor (.96,.8,1), glintColor (1,.93,1), growSound `desire`, fullSound `unlock`.
- **문구 필드 (확정, 사용자 선택 "실 끝이 더 많은 욕망을 견딘다. 손끝이 뜨겁다."):** 첫 문장은 게이지와 함께 나타나는 제목, 둘째 문장은 다 자란 뒤 아래에 떠오르는 줄로 나눔. 아래 임시 문구는 지움. 모두 `GameDatabase.hub`(씬 `Main.unity`의 GameDatabase, MCP `update_component` 또는 execute_code).
  - `hub.vesselTitle` (한 줄, 게이지 위 제목): "실 끝이 더 많은 욕망을 견딘다."
  - `hub.vesselLines` (문자열 배열, 게이지 아래 한 줄씩 차례로 떠오름. **최대 3줄**, 한 줄 25자 안팎이면 한 줄에 들어감, 더 길면 저절로 접힘): ["손끝이 뜨겁다."]
  - `hub.vesselValue` (게이지 오른쪽 숫자, `{0}` = 올라가는 최대치): "{0}"
  - 제목과 문구의 자리: `{0}` 이전 최대치, `{1}` 새 최대치, `{2}` 늘어난 양(지금 10). 가운뎃점 금지.
- **일기 도안 버튼:** 두 버튼이 같은 절대 위치(right 60, bottom 44)라 겹치고 글이 잘렸습니다. `Diary.uxml`에 버튼 줄 `diary-page-actions`(오른쪽 정렬 가로 줄)를 두고 도안 버튼은 줄어들며 두 줄로 접히게(`max-width` 600, 21px), 닫기는 그대로. 쪽지 아래 여백 118 → 150px. 문구 데이터를 두 줄로 바꿈: `diary.mythicCarry` "이 도안을 들고 가기
{0}", `diary.mythicCarried` "들고 가는 중 (누르면 내려놓기)
{0}". 7장 × 붉은 도안 × 들고 감 상태를 재어 보니 도안 버튼 폭 최대 325px, 두 줄, 닫기 버튼과 17px 이상 떨어짐.
- **확인:** EditMode 52개 통과. 캡처 `Temp/Shots/`: `desire22_vessel_1appear ~ 7fade.png`(나타남, 자라기 시작, 자라는 중, 다 자람, 차오름, 문구, 사라짐) + 모은 그림 `desire22_vessel_sheet.png`, 일기 `desire22_diary_1normal / 2tainted / 3carried / 4carried_ch7.png` + `desire22_diary_sheet.png`, 7장 버튼 크기 `desire22_diary_bounds.txt`. 프로필은 `Temp/profile_backup_22desire.json`에서 되돌림. 씬 저장함.
- 확정 문구 캡처: `Temp/Shots/desire22_vessel_final_*.png`, `desire22_vessel_final_sheet.png`.
- **인벤토리 확장 알림 (조율 세션 요청, 22:00):** 모이라 '인벤토리 확장'과 단추 '퍼즐 칸 추가'를 확인하면 동그란 바느질 번쩍임(`RoomFlash`, stitch.png)과 아래 작은 알림 대신, 화면 위쪽 가운데에 찢어진 종이 쪽지(`panel_light` 9-slice)가 살짝 기울어 내려앉고 문구가 쓰인 뒤, 쪽지 오른쪽 아래 모서리에 **붉은 인주 도장 자국이 '쿵'** 박힙니다. 도장 몸통은 안 보이고 자국만 2.3배 크기로 흐리게 나타났다가 .22초 만에 .9배로 눌린 뒤 제자리(1배)로 박힘, 그 순간 쪽지가 눌렸다 튀며 흔들리고(9px, .32초) 둘레로 옅은 인주 기운이 번졌다 사라짐, 쿵 소리. 1.9초 머문 뒤 사라짐. 욕망 최대치도 이제 동그란 번쩍임을 뺐습니다(게이지가 대신함). 칸 강화는 그대로(번쩍임 + 알림 + 실 잇기).
  - 쪽지 자리: 화면 위 10%(재봉 상자 판의 제목 아래, 판 윗줄 위). 판의 새 줄이 자라는 모습은 가리지 않습니다.
  - **순서 (22:18 고침):** 모이라 확장은 판 위 20차 실 잇기(금빛 실 머리가 새 줄을 따라 달림)가 **끝난 뒤** 쪽지가 내려앉고 도장이 찍힙니다(`GameUI.GrowLeft`만큼 기다림, 지금 약 1.2초). 처음에는 동시에 돌아서, 오른쪽 열을 늘리면 그 세로 실이 도장 바로 아래에 겹쳐 도장 손잡이처럼 보였습니다(조율 세션 지적). 단추 '퍼즐 칸 추가'는 실 잇기가 없어 바로 나옵니다.
  - 코드: `UI/GameUI.Stamp.cs`(새, `ShowStamp/TickStamp`, `TickMoira` 첫머리에서 부름 → 어느 화면에서나 돎), `GameController.ConfirmUpgrade`. UXML `Main.uxml` 맨 위 층 `stamp-note`(notice 바로 뒤), 모양 `Moira.uss` 끝 `.stamp-*`.
  - 도장 그림: `Assets/UI/Paper/stamp_seal.png`(512, 투명). Codex가 22:21까지 한도라 **파이썬으로 그림**(`tools/make_stamp_seal.py`: 울퉁불퉁한 두 겹 고리 + 홈질 땀 고리 + 2×2 칸(오른쪽 아래 새 칸은 꽉 채움), 눌림이 고르지 않은 인주 결, 가장자리 인주 방울, 주홍~진홍). Codex로 다시 그리려면 프롬프트 `tools/codex_prompts/stamp_seal.txt`(출력 `art_src/raw/stamp_seal.png`, 초록 키) → 키 빼고 512로 줄여 같은 파일에 덮으면 됨. 처음 시안의 대각선 바늘은 '금지' 표시처럼 보여 뺐습니다.
  - 데이터(MCP, 씬 저장): `hub.expandStamp` "칸이 확장되었습니다"(모이라 확장), `hub.slotStamp` ""(비우면 expandStamp를 씀, 단추 '퍼즐 칸 추가'), `hub.stampShow`: mark = stamp_seal, appear .4, stampDelay .35, punchFrom 2.3, punchTime .22, press .035, shake 9, shakeTime .32, hold 1.9, fade .5, sound `stamp`. 새 합성음 `sounds`에 `stamp`(120 → 40Hz, .2초, 음량 .22, wave 1).
  - 캡처: `Temp/Shots/stamp22_expand_0grow / 1paper / 2punch / 4press / 5settle / 6hold.png`(모이라 오른쪽 열 확장, 판 위, 모은 그림 `stamp22_expand_sheet.png`), `stamp22_starter_settle.png`(단추 '퍼즐 칸 추가', 상점 위), `stamp22_check.png`(둘 비교). EditMode 52개 통과.
  - 캡처 요령: 플레이 중 `EditorApplication.update` 콜백이 돌지 않는 때가 있어, execute_code 안에서 `async` 람다 + `Task.Yield()`로 `Time.unscaledTime`을 기다려 찍었습니다(게임 루프에서 돎). 플레이 중 다른 세션이 UXML, USS를 다시 읽게 하면 UI 트리가 새로 만들어져 `GameUI`, `DiaryBoard`가 끊기니 플레이를 다시 켜야 합니다.
- **남은 것:** 도장 알림은 사람이 실제 속도로 본 느낌(쿵 세기, 머무는 시간)과 Codex 도장 그림으로 바꿀지. 욕망 게이지는 사람이 실제 속도로 본 느낌(자라는 길이 80px이 충분한지, 늘리려면 `unitPx`, 최대 길이는 `barMax`). 효과음 `desire`, `unlock`은 기존 것을 빌림.

### 22차-ui-fixes (단추 '선택 중' 꼬리표, 보스 욕망 창 정리, 레전더리 카드 등장 번쩍임) — 완료(커밋 전)
- **선택 중 꼬리표:** 시작 조각 챙기기 창에서 고른 카드 꼬리표 문구 `hub.packTaken` "챙김 (누르면 되돌리기)" → "선택 중"(MCP, 씬 저장). 글씨 21 → 11px, 띠 여백과 외곽선도 그만큼 얇게(`Hub.uss` `.puzzle.hub-taken > .hub-price`).
- **욕망 창:** 제목 "[죄종의 잔향]"에 검은 외곽선 2.6px + 옅은 그림자(`Main.uss` `#dialog-desire #desire-name`, 죄종 색 글씨는 그대로). 오른쪽 보라 원형 문양(`ui-vfx` boss.png)과 아래 회색 수치 줄(`desire-numbers`)을 `Main.uxml`에서 지움. `GameUI.ShowDesire`의 수치 줄 두 줄도 지움(`ui.desireNumbers` 데이터는 이제 안 씀).
- **레전더리 카드 번쩍임:** 조각 카드(`PieceOfferCard`)를 쓰는 두 장면, 쉬어가는 라운드 3택(`ShowArtifacts`)과 단추 시작 조각 챙기기(`ShowPackCards`, 고를 때마다 다시 그리므로 창을 처음 열 때만)에 넣음. 흐름: 창이 열리고 `delay` 동안 숨음 → 작게(`startScale`) 나타나며 카드 위 섬광 + 뒤로 퍼지는 금빛 빛(soft_disc) + 바느질 고리(stitch.png) + 효과음 → `1 + punch`까지 커졌다 돌아옴 → 테두리, 돌기, 종이가 금빛에서 등급 색으로 가라앉음 → 평소 반짝임(`shines`)이 이어 받음. 여러 장이면 `stagger`만큼 차례로. 신화도 같은 규칙으로 더 세게.
  - 코드: `UI/GameUI.Entrance.cs`(새), `Data/CardEntrance.cs`(새), `GearConfig.cardEntrance`, `GameUI.Tick`에서 `TickEntrances()`(shines 뒤라 테두리를 덮어씀). 템플릿 `Slots.uxml` puzzle에 `entrance-halo/ring/flash`(숨김), 모양 `Main.uss` `.entrance-*`.
  - 카드를 많이 그린 직후 첫 프레임이 1초 넘게 걸리는 일이 있어(단추 창 6장에서 1.37초 확인) 그 사이에 번쩍임이 지나가 버렸음 → 50ms 넘는 프레임은 넘친 만큼 시작을 미룸.
  - 데이터 `gear.cardEntrance`(MCP, 씬 저장): rankStrength [0,0,0,0,1,1.4](레전더리 1, 신화 1.4), delay .3, stagger .15, time 1.0, startScale .78, punch .12, punchAt .22, flashPeak .9, haloScale 1.35, haloPeak .85, edgeHold .5, 섬광 (1,.97,.86), 빛 (1,.82,.42), 테두리 (1,.88,.5), sound `unlock`.
- **확인:** EditMode 52개 통과. 캡처 `Temp/Shots/`: `uifix22_hubpack_5.png` + `uifix22_hubpack_taken_zoom.png`(선택 중 꼬리표), `uifix22_desire_<sloth|wrath|pride|greed>.png` + `uifix22_desire_sheet.png`, 번쩍임 시간대 시트 `uifix22_flash_a_sheet.png`(레전더리 1장), `_b_sheet`(레전더리 2장 차례로), `_mythic_sheet`(신화 + 레전더리), `uifix22_hubpack_sheet.png`(단추 창). 캡처는 플레이 중 `ui.ShowArtifacts/ShowDesire/ShowPackCards`를 직접 불렀고(프로필 안 바꿈) `EditorApplication.update`로 시간 맞춰 `ScreenCapture`.
- **남은 것:** 사람이 실제 속도로 본 느낌(섬광 세기 `flashPeak`, 펀치 `punch`). 섬광은 사각형(둥근 모서리)이라 카드의 찢긴 가장자리와 돌기까지 꼭 맞지는 않음. 11px '선택 중'은 1080p에서 작게 보임(더 키우려면 `Hub.uss` 한 줄). 이 단계 밖: 신화 도안 카드의 아랫줄이 "2칸 조각, 신화 세트:"로 세트 효과 칸이 비어 보임(`PieceSet` 가짜 세트의 bonus가 빈 칸).

## 21차 (2026-11-24) — 칸 강화 "+N" 숫자, 맵 장식 일렁임 줄임, 증강 연출(발밑 파란 아크 + 디졸브), 피해 숫자 그림 시트 — 완료(커밋 전)

- **사용자 요청:** 줄 강화를 색 대신 세피리아처럼 칸 오른쪽 위 "+1" 숫자로. 촛불 장식이 너무 일렁거림. 증강을 고를 때 동그란 이펙트 대신 실시간으로 성장하는 느낌의 디졸브 연출을 Blender로(선택: 실이 감겨 오르기, 금빛 고정, 오른 능력치 글자 띄우기). 실 공격과 당기기 피해 숫자가 구림 → 주아로, 검은 외곽 흐리게 → 이어서 "각 숫자에 대응되게 이미지 시트로 새로 뽑아 달라".
- **칸 강화 "+N" (`GameUI.Board.cs` `DrawBadges/SetBadge`, Main.uxml `board-badges` 층, Slots.uxml `cell-badge`, Main.uss `.cell-badge`):** N = 그 칸을 지나는 강화한 가로 줄 + 세로 줄(`Gear.Reinforced`). 고르기 판과 등반 중 재봉 상자 모두 보입니다. 금빛 띠(`pick-done`)와 칸 색(`.cell.reinforced`)은 없앴고, 이미 강화한 손잡이는 금빛 대신 흐린 갈색입니다. 칸 강화 연출(`PlayLineGrow`)은 띠를 채우는 대신 실 머리가 지나는 칸의 숫자가 하나 올라 톡 튀어나옵니다. 안내 문구 `hub.pickLines/Rows/Cols`의 "금빛 줄은..."을 "칸 오른쪽 아래 숫자는 그 칸을 강화한 횟수"로 바꿨습니다. 숫자는 처음에 오른쪽 위였으나 조각의 세트 이름 꼬리표(위쪽 가운데)를 가려서 **오른쪽 아래**로 옮기고 줄였습니다(칸 크기 × .2, 최소 11px).
- **맵 장식 일렁임:** `render_element_vfx.py` `sheet(..., still=True)`이면 칸마다 외곽과 모양이 들썩이지 않습니다(boil 고정). 장식 8종을 다시 구웠고, 촛불은 불꽃 흔들림도 절반 이하로 줄였습니다. 초와 촛농 웅덩이는 가만히, 불꽃과 불티만 움직입니다(`Temp/Shots/decor21_fire_frames.png`).
- **증강 연출 (2판, `tools/render_augment_growth.py` → `Assets/Art/VFX/16/growth_back|front[_glow].png`, 20칸):** 처음 만든 금빛 실 나선 감기(1판)는 사용자가 "너무 과하다"고 해서 바꿨습니다. 지금은 파란 아크 세 줄기가 발밑 바닥에 미끄러지듯 감겨 붙었다가 살짝 돌며 빛나고, 노이즈 디졸브로 조각조각 사라지며 작은 불티가 오릅니다. 잉크 외곽은 없습니다. 고리 뒤쪽 반은 `back`(Ground 층, 주인공 뒤), 앞쪽 반은 `front`(Effects 층)입니다. 1판 스크립트는 git 기록에 없습니다(커밋 전에 덮어씀).
  - 연결: `TOD/Setup/16. Element Art`가 `visual.growthBack/Front`를 채웁니다(fps 0 = 효과 시간에 한 번). 그리기 `ArenaRenderer.DrawGrowth`, `FxKind.Growth`(주인공을 따라감). `GameController.PickAugment`가 올리기 전 `AugmentPreview`로 "공격력 14 → 17" 같은 글자를 만들어 `growthTextAt`부터 머리 위로 띄웁니다. 연달아 고르면 앞 연출은 지우고 새 것만 남깁니다. 옛 `FxSprite.Stitch` 증강 이펙트는 안 씁니다.
  - 값: `growthSize` 180, `growthFoot` .3, `growthTextAt` .3, `growthTextLift` 112, `growthTextRise` 26, `growthTextSize` 22, 글자색 (.72, .88, 1), `fx.augment.time` .75 → 1.3.
- **피해 숫자 그림 시트:** Codex(`tools/codex_prompts/number21_a.txt`, 참고 `art_src/raw/number21_ref.png` = 주아 배치)로 0~9 + - ! 를 그렸습니다. a = 두툼한 흰 펠트 + 안쪽 홈질(쓰는 것), b = 찢은 양피지(`number21_b.png`, 비교용).
  - `python tools/bake_number_font.py [a|b]` → `Assets/Art/Generated/number_font.png`(흰 글자, 피해 색을 곱함), `number_font_crit.png`(흰빛→노랑→주황), `art_src/fonts/number_font.json`, 검토 `art_src/fonts/number_font_preview_a|b.png`. 외곽은 짙은 심(4px, 흐림 2) + 옅은 번짐(10px, 흐림 5.5, α .55)의 흐린 검정입니다.
  - `TOD/Setup/1`이 `number_font*.png`를 이 JSON으로 자릅니다. `visual.damageFont`/`critFont` 글자 = `number_font_<코드>` / `number_font_crit_<코드>`, 높이 30 → 37, 간격 -.08 → -.2(칸 여백이 커져서. 보이는 숫자 크기는 그대로).
  - 실 당기기 피해 숫자는 이제 메인 속성 글꼴을 쓰지 않습니다(`Combat` 당기기 숫자 `useElement` 제거). 속성 피해, 흡혈 숫자는 그대로 `damage_font_<속성>`.
- **재봉 상자 목록 정렬 (사용자 선택: 등급순, 속성순, 획득순 / 펼쳐지는 목록 / 장착 조각은 항상 맨 위 / 저장):** 목록 오른쪽 위 찢은 양피지 버튼(`stash-sort`, 글자 = 지금 기준 + ▼)을 누르면 아래로 기준 목록(`stash-sort-menu`, 지금 기준은 금빛)이 펼쳐집니다. 메뉴는 목록 위에 그려지도록 Main.uxml에서 ScrollView 뒤에 둡니다. 순서는 `Gear.SortStash`(놓인 조각 먼저 → 등급순: 높은 등급, 세트, 획득 / 속성순: 세트 목록 순서, 높은 등급, 획득 / 획득순: items 순서). 고른 기준은 `Profile.stashSort`(기본 등급순 = 예전 순서)로 저장하고(아웃게임은 바로, 등반 중이면 귀환 때), 등반 중 재봉 상자에서도 같은 기준입니다. 줄 고르기 중에는 버튼을 숨깁니다. 기준 이름은 UXML 버튼 글자(`sort-grade/set/acquired`). 테스트 `StashSortKeepsPlacedFirst`.
- **확인:** EditMode 50개 통과. 캡처 `Temp/Shots/board21_badges.png`(+1/+2), `growth21b_frames.png`와 `growth21b_game_crop.png`(파란 아크 + "공격력 14 → 17"), `growth21_c.png`(전투 숫자). 프로필은 `Temp/profile_backup_21.json`, `_21b.json`에서 되돌림.
- **남은 것:** 실제 속도로 사람이 본 연출(감기 속도, 글자 높이). 피해 숫자 b판으로 바꾸려면 `bake_number_font.py b` 후 `TOD/Setup/1`. 펠트 숫자에 곱하는 `fx.damageColor`가 옅은 민트라 색을 다시 고를 수 있습니다. 화살표(→)는 주아에 없어 갈무리 대체 글꼴로 나옵니다.

## 20차 (2026-11-24) — 운명 읽기 연출, 칸 강화·확장 연출, 종이 강화 판, 재봉실 그림 다시 뽑기, 층 암시 1라운드만, 카드 띠 글자 — 완료(커밋 전)

- **사용자 요청:**
  - 아웃게임 오브젝트를 비네트와 그림자로 맵에 어울리게 다시 뽑기(다락 방, 모이라 제외).
  - 칸 강화·확장 때 시작 칸에서 끝 칸까지 이펙트가 이어지며 칸이 자연스럽게 생기기.
  - 운명 읽기: 파편을 낸 뒤 이펙트 → 구가 가운데로 → 빛이 퍼짐 → 글자가 어둡게 나옴. 속성 색에 따라 구슬, 빛, 글자 색이 바뀜.
  - 층 속성 암시는 각 층의 1라운드에만.
  - 아이템 고르기 카드 띠의 속성 이름(예: "레전더리 번개")이 안 보임 → 검은 테두리, 밝은 색.
  - 강화 판 UI를 반투명 유리 대신 종이 느낌으로. 점성구 그림이 너무 밝고 떠 보임 → 어둡게, 비네트.
- **운명 읽기 (`UI/GameUI.FateShow.cs`, Main.uxml attic 의 `fate`, Moira.uss, 데이터 `hub.fateShow`):**
  - 파편 불티 8개(UXML에 고정) → 탁자 점성구로 → 점성구가 화면 가운데로(`MoiraRig.BallOut`이 탁자 구와 빛을 감춤, `BallPoint/BallSize/BallSprite`) → 빛(넓은 빛 + 밝은 중심 + 퍼지는 고리) → 암시(`ElementDef.fateLine`)가 한 자씩 짙어짐(`<color=#RRGGBBAA>`. UI Toolkit은 `<alpha>`를 무시함).
  - 누름/Esc: 글을 다 보여 주고, 한 번 더 누르면 빛이 걷히고 구가 탁자로 돌아감. 끝나면 모이라가 같은 말을 한 줄로 남김. '다시 듣기'는 불티 없이 구부터.
  - 빛이 퍼질 때 함께 나오던 바느질 고리 이펙트(`RoomFlash`, `vfx/stitch.png`)는 사용자 요청으로 뺐습니다(효과음만).
  - 속성 색: `ElementDef.fateColor`(8속성). 구슬 = `moira_ball_big` 위에 유리만 흑백인 `moira_ball_glass`를 그 색으로 물들여 덮음. 빛 = `lightColor`와 `lightTint` .45만큼 섞음. 글자 = 속성 색의 어두운 판(`textTint` .75).
  - 구 뒤 어두운 그늘(`shadeColor`, `shadeSize` 2.6)과 작은 흔들림(`bob` 2)으로 덜 떠 보이게.
- **점성구 그림:** `tools/codex_prompts/moira_ball2.txt` → `art_src/raw/moira_ball2.png` → `python tools/bake_moira_ball.py` → `moira_ball.png`(리그용, 옛 캔버스 136×149와 같은 자리라 리그 값 그대로), `moira_ball_big.png`, `moira_ball_glass.png`. 옛 그림은 `art_src/raw/moira_ball_19.png`. 모이라 점성구 빛 `glowColor` α .28 → .16, `ballPulse` .06.
- **칸 강화·확장 연출 (`GameUI.Board.cs` `PlayLineGrow/TickGrow`, Slots.uxml `grow-thread/head/flash`, 데이터 `hub.lineGrow`):** 확인 직후 실 머리가 그 줄의 첫 칸(위 또는 왼쪽)에서 끝 칸까지 달림. 확장은 지나는 칸이 하나씩 튀어나오고, 칸 강화는 금빛 띠(`line-r{y}`, `line-c{x}`)가 머리를 따라 채워짐. 칸마다 번쩍임과 `xp`, 끝에 `levelup`. 칸 .09초씩.
  - 같이 고침: 판 칸을 flex 줄바꿈 대신 절대 자리로 놓음(8칸 너비에서 7칸씩 줄바꿈되던 문제).
- **종이 강화 판 (Outgame.uss):** 가장자리 띠와 손잡이 = 찢어진 양피지(`button.png`), 강화한 줄 = 금물 든 양피지(`panel_light.png`), 올린 줄 = 양피지(`.board-ghost.paper` .76).
- **재봉실 그림 (`tools/codex_prompts/hub_facilities2.txt`, 참고 옛 시설 시트와 방):** 다락 사다리, 탑 문, 일기 게시판을 방 빛에 맞춰 어둡게, 가장자리 비네트로 다시 뽑음 → `python tools/bake_hub_art.py`(3×1 시트가 있으면 덮어씀). 옛 그림은 `art_src/raw/old19/`.
  - 인게임: `HubView.shadowTemplate`(MCP로 만든 `Hub/Facilities/ShadowTemplate`, soft_disc, Background 5) 복제로 시설 발밑 그림자(`HubFacility.shadowSize/shadowOffset`), 방 색 `hub.look`(tint, saturation .92, brightness 1.1, shadowColor). 상인 단추는 그림을 다시 뽑지 않고 `HubFacility.brightness` .78로 낮춤.
- **층 암시:** `Combat.BeginRound`가 `roundIndex == 0`일 때만 `hintSerial++`. 테스트 `FloorHintOnlyOnFirstRound`.
- **카드 띠 글자:** `.puzzle-tag` 밝은 글자 18px + 검은 테두리 1.8px, 세트 이름은 밝힌 세트 색(`GameUI.TagColor`).
- **확인:** EditMode 47개 통과. 캡처 `Temp/Shots/`: `fate20e_fire3`, `fate20e_ice`, `fate20e_poison`(속성 색), `fate20_sparks`, `grow20_expand_slow`, `grow20_lines_slow`, `board20_paper_lines`, `board20_paper_expand`, `hub20_room`, `moira20_cards`. 프로필은 `Temp/profile_backup_20.json`에서 되돌림.
- **주의:** 새 C# 파일 `GameUI.Fate.cs`를 Unity가 컴파일 목록에 넣지 않아(메타는 생김) `AssetDatabase.MoveAsset`으로 이름을 바꿔(`GameUI.FateShow.cs`) 잡았습니다. 새 파일이 안 잡히면 같은 방법을 쓰세요. 플레이 확인 때 Unity가 뒤에 있으면 프레임이 멈춥니다(앞으로 가져올 것).
- **남은 것:** 사람이 실제 속도로 본 연출(불티, 글자 번짐, 실 머리 속도). 띠 글자는 작은 게임 뷰 캡처로만 봤습니다. 상인 단추 그림은 다시 뽑지 않았습니다.

## 20차 3부 (2026-11-24) — 단추 상점: 카드로 고르는 시작 조각(칸 수 한도, 2시간 진열), 아웃게임 I 재봉 상자, 퍼즐 칸 추가 — 완료(커밋 전)

- **사용자 요청:**
  - 단추 설명을 짧은 개조식, 감성 말투로 바꾸기.
  - 메뉴 두 카드의 회색 설명 줄을 빼고, 노란 글씨를 키우기.
  - 챙기기 한도를 조각 수가 아니라 퍼즐 칸 수로(예: 5칸 = 레전더리 4칸 + 일반 1칸).
  - 챙기기 화면은 내 조각을 배치하는 판이 아니라 증강처럼 무작위 5개 카드 중 2개 고르기. 칸을 넘으면 못 고르고, 진열은 2시간마다 초기화.
  - 고른 조각은 I(재봉 상자)에서 배치하고, 아웃게임에서는 언제든 I로 재봉 상자를 연다.
  - '들고 갈 수 늘리기'를 '퍼즐 칸 추가'로 바꾸기.
- **규칙 (`Sim/HubShop.cs`):**
  - `Ensure(db, p, random, now)`: 진열이 비었거나 `hub.shopRefreshHours`(2)가 지났으면 `Restock`. 진열 = `Pool`(못 가진 열린 조각 + 풀린 도안)에서 `shopStock`(5)개. 그때 `Profile.hubTaken`을 비우고 `hubStockTime`(유닉스 초)을 적습니다. 등반이 끝날 때 새로 뽑던 것은 없앴습니다.
  - `Take`: 진열에 있고, 이번 진열에서 고른 수 < `packPicks`(2), 챙긴 칸 합 + 이 조각 칸 ≤ `Unlocks.StarterCells`, 파편 충분 → 파편을 내고 판에 놓지 않은 채 `items`에 넣습니다. 결과 `PackResult` Packed/NotOffered/NoShards/TooBig/PickLimit/Taken.
  - `Return`: 고른 카드를 다시 누르면 판에서도 빼고 파편을 돌려받습니다.
  - `Unlocks.StarterCells` = `gear.starterSlotsBase`(3) + `starter` 단계 × `starterSlotsStep`(1). 옛 `StarterSlots/StarterFull`(조각 수)은 지웠습니다.
  - `Gear.RunBag`: 챙긴 조각은 판에 안 놓아도 등반 가방 목록에 들어갑니다.
- **화면:**
  - 단추 메뉴(`GameUI.ShowHubMenu`): 카드 설명 줄을 숨기고(`.hub-wares .text`) 아랫줄을 23px 노란 글씨 + 테두리로. 챙기기 카드 아랫줄은 "챙긴 칸 {0} / {1}칸"입니다.
  - 챙기기 창 `dialog-hubpack`(`GameUI.ShowPackCards`):
    - 퍼즐 카드 5장(`PieceOfferCard`). 카드 아래 꼬리표(HubSlots.uxml `hub-price`)는 "파편 N개, M칸", 고른 카드는 금빛 "챙김 (누르면 되돌리기)".
    - 칸이 모자라거나 다 고른 카드는 흐리게 두고, 누르면 이유를 말합니다.
    - 위 줄: 고른 수, 퍼즐 칸, 새 진열까지 남은 시간. 버튼 "재봉 상자에 놓기 (I)".
  - 아웃게임 I(`GameController.ToggleOutgameInventory`): 재봉실, 다락, 단추 창에서 재봉 상자(시작 조각 배치 판)를 열고, 다시 I 또는 Esc로 닫습니다. 판의 진열 조각 목록, 판에 놓으면 산다(`OfferId`, `PackOffer`), 빼면 환불은 모두 없앴습니다. '판에서 빼기'는 이제 그냥 뺍니다.
- **데이터 (MCP):**
  - `hub.shopText` = 개조식 3줄: "- 실밥 하나까지 아껴 둔 조각들, 기억의 파편과 바꿔 드려요" 외 2줄.
  - `shopStock` 5, `packPicks` 2, `shopRefreshHours` 2, `pack*` 문구, `hub.hint`와 다락 안내에 "I 재봉 상자"를 넣었습니다.
  - `upgrades.starter` 이름 '퍼즐 칸 추가', 설명 "등반에 챙겨 갈 퍼즐 칸 +1". `gear.starterSlotsBase` 3, `starterSlotsStep` 1이라 0단계 3칸, 최대 4단계 7칸입니다.
- **확인:**
  - EditMode 49개 통과. 새 테스트 `TakingSpendsShardsAndReturnRefunds`, `TakingIsLimitedByCellsAndPicks`(5칸: 4칸 + 2칸 막힘, 4칸 + 1칸 됨, 3개째 막힘), `StockRefreshesByTime`, `StarterCellsGrowPerLevel`이고, 기존 테스트는 새 규칙으로 고쳤습니다.
  - 캡처 `Temp/Shots/hub20d_menu`, `hub20d_pack`, `hub20d_board`.
  - 테스트 전 실제 프로필을 `Temp/profile_backup_20b.json`(파편 252, 퍼즐 칸 4단계)으로 백업했고, 끝나고 되돌렸습니다.
- **남은 것:** 사람이 직접 고르고 배치하는 흐름. 옛 흐름으로 이미 챙겨 둔 조각(지금 프로필 5칸)은 그대로 남습니다.

## 20차 2부 (2026-11-24) — 재봉실을 오브젝트에 맞춰 다시 그리기, 오브젝트 비네트와 그림자 — 완료(커밋 전)

- **사용자 요청:** 오브젝트에 비네트와 그림자를 넣어 맵과 따로 노는 느낌을 없애고, 그에 맞춰 맵을 재구성해 다시 뽑기.
- **찾은 원인:** 시설 그림은 가져오기 설정이 가운데 피벗(`alignment: 0`, `spritePivot` 무시)인데 `HubView.Paint`가 피벗 보정 없이 그려서, 데이터 자리(원래 뜻은 그림 아래 끝)에 그림 가운데가 왔습니다. 오브젝트가 벽에서 떨어져 바닥 한가운데 떠 있었고, 발밑 그림자도 그림 뒤에 가려졌습니다.
- **고침 (`View/HubView.cs`):**
  - `Paint`와 `AnimateMerchant`가 피벗 높이만큼 올려 그림 아래 끝이 데이터 자리에 닿습니다(`PivotLift`, 전투 상인 그리기와 같은 방식). 가져오기 설정은 그대로입니다.
  - 다락 뚜껑문(`AtticExit`)은 다락 방 그림에 맞춘 모습을 지키려고 자리를 (175, 640) → (175, 726)으로 옮겼습니다.
  - 발밑 그림자는 그림 아래 끝(`Foot`)에 붙습니다.
  - **드리운 그림자:** 시설 그림(상인은 지금 자세)을 뒤집어 납작하게 바닥에 눕힙니다(`castTemplate` = MCP로 만든 `Hub/Facilities/CastTemplate`, Background 6). 방 가운데에서 바깥으로 기울고, SpriteFX `_Cast`(새 기능: 그림 실루엣을 `_Fill` 색으로, 끝으로 갈수록 옅고 흐릿하게)로 그립니다. 값 `hub.look.cast*`: 색 α .55, 길이 .42, 옅어짐 1.6, 흐림 .03, 기울기 .35.
- **오브젝트 비네트:** `tools/bake_hub_art.py` `vignette()`가 다락 사다리, 탑 문, 일기 게시판에 실루엣 안쪽 가장자리, 아래 40%, 양옆을 방의 어두운 자두색으로 눌러 굽습니다.
- **방 다시 그리기:** `tools/codex_prompts/hub_room2.txt`(참고: 옛 방, 오브젝트를 얹은 배치 그림 `art_src/raw/hub_layout_ref.png`) → `art_src/raw/hub_room2.png` → `bake_hub_art.py` → `Assets/sprites/hub_room2.png`. 데이터 `hub.backdrop`이 이 그림이고, 옛 `hub_room.png`는 남겼습니다.
  - 탑 문 자리 = 벽 속 돌 아치, 사다리 위 = 천장 뚜껑문, 등불은 문 오른쪽으로, 상인 자리 = 작은 러그와 실패. 벽 밑과 오브젝트 발밑에 그림자를 그렸고, 전체를 덜 붉고 어둡게, 가장자리 비네트를 넣었습니다.
- **단추 메뉴 창:** 오른쪽 위에 고개를 내밀던 상인 얼굴(`merchant-peek-slot`)을 사용자 요청으로 뺐습니다(파편 수와 겹침). 이 창이 열린 동안에는 단추의 말풍선도 뜨지 않습니다. 전투 상점 창(`dialog-shop`)의 얼굴은 그대로입니다.
- **파편 수 글자:** 초록이라 잘 안 보여서 흰 글자 + 검은 테두리 1.8px, 26px로 바꿨습니다(`.shards > Label`, 위 띠, 모이라 창, 단추 메뉴 모두).
- **카메라:** 오브젝트가 뒷벽에 붙으며 위로 올라가서 `hub.cameraZoom` .95 → 1.06(값이 클수록 넓게. 양옆에 약간 검은 띠가 생기지만 방 가장자리 어둠과 이어짐).
- **확인:** EditMode 47개 통과. 캡처 `Temp/Shots/hub20c_zoom106`(시작 화면), `hub20c_room2_top`(문 앞), `attic20_exit`(다락 뚜껑문 그대로). 프로필은 백업에서 되돌림.
- **남은 것:** 드리운 그림자는 어두운 바닥 위라 옅게 보입니다(값만 올리면 됨). 시작 자리에서는 오브젝트 위쪽이 상단 띠에 조금 가립니다(걸어 올라가면 보임). 꼬리표 높이(`promptLift`)는 옛 가운데 피벗 기준으로 맞춘 값이라 다시 볼 것.

## 19차 요청 (2026-11-24) — 다락의 예견가 모이라, 강화 위치 고르기, 시작 조각 챙기기(1회용), 아웃게임 재봉 상자 제거 — 완료

- **사용자 결정:**
  - 다락 방의 실궤 대신 **예견가 모이라**(거미, 탁자 앞에 앉아 점성구를 읽음)를 둡니다. 쥐로 먼저 뽑았다가 사용자 요청으로 거미로 바꿨습니다(쥐 그림은 `art_src/raw/moira_rat.png`로 남김).
  - 모이라에게 말을 걸면 강화 4종(인벤토리 확장, 가로 줄 강화, 세로 줄 강화, 욕망 최대치)을 합니다. 확장과 줄 강화는 재봉 상자 판이 열리고, 마우스를 올린 자리가 반투명하게 보이며 눌러서 고릅니다.
    - 확장은 판 네 가장자리 중 한 곳에 줄 하나를 붙입니다(판은 직사각형 유지).
    - 가로/세로 줄 강화는 한 번에 한 줄입니다.
  - '시작 조각 선택'(들고 갈 수) 강화는 상인 단추에게 넘깁니다(이름 '들고 갈 수 늘리기').
  - **조각은 영구로 사지 않습니다.** 단추의 '시작 조각 챙기기'에서 진열 조각을 파편으로 사서 판에 놓고, 다음 등반 한 번만 들고 갑니다. 진열은 무작위 4개(등반 끝마다 새로) + 풀린 아버지의 도안입니다.
  - 옛 저장의 조각(처음 지급 4개와 산 것)은 돌려주는 파편 없이 지웁니다.
  - 아웃게임 재봉 상자(재봉실 시설, 결과 화면 버튼)를 없앱니다. 재봉 상자는 등반 중(I)과 챙기기 판, 모이라의 고르기 판에서만 열립니다.
- **구현:**
  - `Profile` version 3: `extraCols/extraRows`(확장으로 붙인 줄), `rowLines/colLines`(강화한 줄 번호), `expansion` = 확장 횟수(등급 한도 = 기본 + 횟수 × `costLimitStep`). 옛 `rows/cols` n → 위(왼쪽)부터 2n 줄, 옛 `expansion` e → 오른쪽과 아래에 e 줄씩, 횟수 2e. 새 프로필은 조각 없이 시작합니다(`gear.startingKinds`는 이제 안 씀).
  - `Sim/Moira.cs`: 단계, 가격, 최대(가로/세로 줄은 판 줄 수가 한도), `CanPick`, `Apply`, `Expand`(위/왼쪽이면 놓인 조각과 줄 번호가 한 칸 밀림).
  - `Sim/HubShop.cs`: `Offers`, `Pack`(진열 조각을 판에 놓으면 삼, 결과 `PackResult`), `Unpack`(빼면 파편 돌려줌), `ConsumePacked`(`StartRun`에서 등반 가방을 만든 뒤 영구 프로필의 조각과 배치를 비움).
  - 판: `GameController.RenderInventory`가 `BoardMode`(pick = 고르는 강화, offers = 진열 가짜 조각 id `OfferId + 종류`)를 넘깁니다. 진열 줄은 끌거나 눌러 판에 놓으면 삽니다. `UI/GameUI.Board.cs`가 제목과 안내, 강화한 줄 금빛 띠, 올린 줄 반투명 띠(이미 강화한 줄이면 붉게), 확장 가장자리 띠(`Slots.uxml` `pick-band`, `pick-strip`)를 그립니다. 확인하면 판에 남아 바뀐 줄을 보여 주고, Esc나 돌아가기로 모이라 창에 돌아갑니다.
  - 모이라 창 = 예전 실궤 창(`UiScreen.Attic`): 왼쪽 그림(`attic-portrait`), 말을 걸 때마다 `hub.moiraLines`에서 한 줄, 카드 4장. 확인 창(`dialog-upgrade`)의 머리 문구는 모이라와 단추가 따로 씁니다.
  - 단추 창(`dialog-hubshop`) = 카드 2장(챙기기, 들고 갈 수 늘리기).
  - `HubStation.Chest` → `Moira`(같은 번호). `SewingBox` 값은 직렬화 번호 때문에 남겼고 시설 데이터에서는 뺐습니다.
- **그림:** `tools/codex_prompts/moira.txt`(참고 `merchant_idle.png`) → `art_src/raw/moira.png` → `python tools/bake_attic_art.py` → `Assets/sprites/hub_attic_moira.png` → `TOD/Setup/1. Texture Imports`.
- **MCP 데이터(임시값, 씬 저장):**
  - 강화: 확장 6+4(최대 4, 한 번에 줄 하나, 등급 한도 +1, `gear.costLimitStep` 2 → 1), 가로/세로 줄 4+3(최대 = 판 줄 수), 욕망 최대치 그대로, starter 이름 '들고 갈 수 늘리기'.
  - 시설: 재봉실의 재봉 상자를 뺐고, 다락 Moira 시설은 이름 '예견가 모이라', 문구 '모이라에게 말 걸기', 높이 210, 막는 타원 (95, 30).
  - `hub.shopStock` 4. 단추 메뉴, 챙기기 판, 모이라 문구(`hub.pack*`, `slot*`, `moira*`, `pick*`, `confirm*`, `sideNames`, `lineTaken`)를 넣었고, `gear.starterFull` 문구도 바꿨습니다.
- **확인:**
  - EditMode 45개 통과. 새 테스트는 `MoiraUpgradesChosenLineAndSide`, `PackedPiecesLastOneRun`, `PackingSpendsShardsAndRefunds`, `OldSaveDropsPiecesAndKeepsUpgrades`입니다.
  - 플레이 캡처(`Temp/Shots/`):
    - `moira19_room`: 다락 방의 모이라
    - `moira19_talk`: 모이라 창
    - `moira19_pick_rows`, `moira19_row_done-1`: 줄 위 반투명 띠, 강화한 줄 금빛
    - `moira19_pick_expand`, `moira19_expand_top-1`: 위에 붙이자 판이 7×6이 되고 강화한 줄이 3 → 4번째로 밀림
    - `moira19_merchant_menu`: 단추 메뉴
    - `moira19_packing`, `moira19_packing_prices-3`: 챙기기와 가격 꼬리표
    - `moira19_packing_prices`: 재봉실에 재봉 상자가 없음
  - 빼면 파편이 돌아오고, 등반을 시작하면 챙긴 조각이 등반 가방에만 남는 것도 확인했습니다. 실제 프로필은 `Temp/profile_backup_19.json`(v2)에서 되돌렸으므로, 다음 실행 때 v3로 옮겨지며 조각 5개가 사라집니다.
- **남은 것:**
  - 사람이 마우스로 직접 고르는 느낌은 확인하지 않았습니다. 확장 띠는 Linear 색공간이라 생각보다 밝게 보여 알파를 0.07로 낮췄지만, 낮춘 값은 캡처로 확인하지 못했습니다.
  - 단추 메뉴에서 챙기기 판을 열면 대화 상자가 닫히며 단추의 작별 대사가 나옵니다.
  - 모이라 그림이 주인공보다 꽤 큽니다(높이 210).
  - 문구와 가격은 임시입니다.

## 19차 4부 (2026-11-24) — 화면 지글거림 제거 — 완료(커밋 전)

- **원인 두 가지:** 영상 처리는 하지 않았습니다.
  - (1) 전투 중 후처리 `PostFX.shader`의 필름 그레인(픽셀마다 1초에 12번 바뀌는 노이즈)과 잉크 외곽선 붓결(1초에 8번 새로 그림).
  - (2) 스프라이트 가져오기 밉맵 바이어스 -0.6. 줄여 그린 배경의 가는 선이 카메라 이동이나 회전 때 계단처럼 깨지며 반짝였습니다.
- **고침:**
  - PostFX에서 필름 그레인을 뺐고, 외곽선은 고정된 세기(.43)로만 덧칠합니다. 촛불 깜빡임(화면 전체 밝기가 천천히 ±1.75%)은 남겼습니다.
  - `ProjectSetup` 밉맵 바이어스를 0으로 바꾸고 `TOD/Setup/1. Texture Imports`로 그림 470장을 다시 가져왔습니다.
- **확인:** 전투 화면을 연달아 두 번 캡처해 바닥 조각을 비교하니, 픽셀 차이가 4 이상인 곳이 1.5%뿐이었습니다(`Temp/Shots/nograin_combat_*`). 다락은 흐려지지 않았습니다(`nograin_attic`).
- **남은 것:** 사람이 실제로 움직이며 볼 것. 더 부드러운 쪽을 원하면 바이어스를 0.2~0.3으로 올리면 됩니다.

## 19차 3부 (2026-11-24) — 웹 리그를 C#으로 그대로, 다락 방 다시 그리기, 모이라가 방에 어울리게 — 완료(커밋 전)

- **사용자 요청:**
  - 웹에서 만든 리깅 모델을 굽지 말고, 리깅 코드와 이미지를 그대로 가져와 C#으로 바꿔 적용합니다.
  - 모이라가 다른 그림을 붙인 것처럼 보이니, 방을 지금 구조에 맞게 다시 그리고 비네트와 그림자로 어울리게 합니다.
- **리그:** 위 19차 2부의 Unity 항목을 고쳐 적었습니다(MoiraRig = 페이지 계산의 C# 판, JSON과 그림을 그대로 읽음).
  - 확인: 플레이에서 구운 리그와 같은 자세로 그려졌고, 말 걸기 때 카드 쥔 손으로 바뀌었습니다. 페이지에서 머리 각도를 25도로 저장하자 플레이 중 Unity에 바로 반영된 것도 확인하고 되돌렸습니다(`Temp/Shots/moira19d_*`).
  - 리깅 서버(`tools/rig_editor/server.py`)는 `Assets/Rig`에도 저장할 수 있습니다. 서버 코드를 바꾸면 미리보기 서버를 다시 켜야 합니다.
- **다락 방:** `tools/codex_prompts/attic_room2.txt`(참고: 옛 방, 모이라) → `art_src/raw/attic_room2.png` → `python tools/bake_attic_art.py`(attic_room2가 있으면 이것) → `Assets/sprites/attic_room.png`.
  - 모이라 자리 가운데에 별과 달 무늬 러그를 깔고, 뒤에는 달 창, 양옆에 촛대를 두었습니다. 둘레에는 점성구에서 번지는 보랏빛 웅덩이가 있고, 가장자리는 어둡게 했습니다(비네트).
  - 모이라 시설 자리는 러그 가운데 (500, 428)로 옮겼습니다.
- **어울리게:** MoiraRig에 방 색을 곱하고(`tint` (.86, .82, .92), `saturation` .82, `brightness` .92), 탁자 밑에 부드러운 바닥 그림자(`Shadow`, 470×110 그림 px, palette.shadow α .85)와 점성구 빛(`Glow`, 더하기, 240×220, 맥동)을 넣었습니다.
  - 둘 다 `tools/make_soft_disc.py` → `Assets/Art/Generated/soft_disc.png`(가장자리가 부드러운 원)를 씁니다. 값은 인스펙터에서 바로 바뀝니다.
- **확인:** EditMode 46개 통과. 캡처는 `Temp/Shots/moira19e_blend_oldroom`(전), `moira19e_blend_newroom`, `moira19e_blend_zoom`(후)입니다.
- **남은 것:** 새 방의 촛대는 배경 그림이라 주인공이 지나갈 수 있습니다(막는 영역 없음). 모이라 머리가 위 띠에 조금 가깝습니다.

## 19차 2부 (2026-11-24) — 모이라 리깅, 하스스톤식 카드 고르기, 인벤토리 칸 강화, 운명 읽기 — 완료

- **사용자 결정:**
  - 모이라를 뼈대 리그로 움직입니다. 리깅은 오른쪽 브라우저 창에 띄운 리깅 페이지에서 합니다.
  - 말을 걸면 거미 손이 카드 넷을 쥐고 들어 올립니다('함정 카드' 밈 자세, 다른 앞다리로 가리킴).
  - 카드는 하스스톤처럼 날아와 펼쳐집니다. 카드는 인벤토리 확장, 인벤토리 칸 강화, 욕망 최대치, 운명 읽기 4장입니다.
  - 칸 강화는 가로/세로 줄 강화를 합친 것입니다. 확장처럼 판에서 가로 줄 또는 세로 줄을 고릅니다.
  - 운명 읽기는 파편을 내면 모이라가 다음 등반 1층의 속성을 암시해 줍니다.
  - 카드 아래 설명 줄은 뺐습니다. 카드 위에 지금 단계 꼬리표(`hub.cardLevel` "{0}단계", 운명 읽기는 없음)를 달고, 아래에는 드는 파편만(`hub.cardPrice` "파편 {0}개", 최대면 "최대 단계") 씁니다. 캡처는 `Temp/Shots/moira19c_cards_level.png`입니다.
- **리깅 페이지:** `python tools/rig_editor/server.py 5180`(launch.json `moira-rig`) → `http://localhost:5180/tools/rig_editor/moira.html`.
  - 뼈 고르기, 끌어서 자리(at), Shift+끌기로 기본 각도(rest)를 정합니다.
  - 그림 미리보기에서 클릭은 회전 중심, Shift+클릭은 끝 관절입니다.
  - 동작 파형을 편집하고 대기/말 걸기를 재생할 수 있으며, 참고 그림을 겹쳐 볼 수 있습니다.
  - 저장하면 `Assets/Rig/moira_rig.json`에 씁니다. Unity가 이 파일을 그대로 읽으므로 저장 즉시 반영됩니다(에디터에서는 0.5초마다 파일을 직접 다시 읽어 플레이 중에도 바뀜).
- **그림, 관절:**
  - `tools/codex_prompts/moira_parts.txt`(머리, 몸, 탁자, 점성구, 윗다리, 아랫다리(손), 카드 부채), `moira_hand_cards.txt`(카드 넷을 쥔 손, 위를 향함), `moira_cards.txt`(카드 앞, 뒤).
  - 굽기는 `python tools/bake_moira_parts.py`로 하고, 다리 마디의 위/아래 둥근 끝 중심(회전 중심, 끝 관절)과 손목(팔찌 아래 손바닥)을 자동으로 찾아 `art_src/rig/moira_parts.json`에 씁니다.
  - 첫 값은 `tools/moira_rig_seed.py`(참고 그림에서 잰 소켓 → 무릎 → 손끝, 다리 8개는 그림 한 벌을 뒤집어 씀), 카드 들기 자세는 `tools/moira_rig_ik.py`(두 마디 IK)로 만들었습니다.
  - 확인용 그림은 `tools/preview_moira_rig.py out.png [--talk] [--ref 1] [--bones]`로 뽑습니다.
- **Unity:**
  - `Rig/MoiraRig.cs`(BoneRig): idle, hold 반복, raise(시작 → 최고 → 유지). 말하는 동안 RB_low 그림을 `TalkArt`(카드 쥔 손)로 바꾸는데, 팔이 얼굴 앞을 지날 때는 바꾸지 않게 `swapAfter`로 미룹니다. 점성구는 맥동하고, 카드가 날아 나가는 자리는 `CardPoint`입니다.
  - **(19차 3부에서 바꿈) 리그를 굽지 않습니다.** `Rig/MoiraRig.cs`는 리깅 페이지의 계산(pose, worlds, 그리기 순서와 그림 변환)을 C#으로 그대로 옮긴 것입니다. 페이지가 저장한 `Assets/Rig/moira_rig.json`(TextAsset, `Rig/MiniJson.cs`로 읽음)과 같은 그림(`Assets/sprites/moira_*.png`, `MoiraRig.sprites`)을 그대로 씁니다.
  - 씬 `Hub/Moira`에는 SortingGroup, MoiraRig, `PartTemplate`(SpriteRenderer 템플릿, 꺼 둠), `Shadow`, `Glow`만 있습니다. 런타임에 그림이 있는 뼈마다 템플릿을 한 번 복제합니다.
  - 페이지 계산을 바꾸면 `MoiraRig.cs`도 같이 바꿔야 합니다. 옛 `moira_rig_export.py`와 `moira_rig_unity.txt`는 지웠습니다.
  - `HubView.moira`가 Moira 시설 그림 대신 리그를 그리고, `AnimateMoira`는 카드 창이 열린 동안에도 돕니다.
  - 카드 창: `UI/GameUI.Moira.cs`, 카드 템플릿 `MoiraCard.uxml`, `Moira.uss`. 매 프레임 계산으로 움직입니다.
    - 손에서 호를 그리며 날아와 뒤집히고, 그 뒤 둥실 떠 있습니다. 마우스를 올리면 떠오르며 빛납니다.
    - 판을 여는 카드를 고르면 그 카드가 가운데로 나오고 나머지는 손으로 돌아갑니다. 확인 창 카드는 제자리에서 번쩍입니다.
    - 못 고르는 카드는 흔들립니다. Esc를 누르면 카드가 모두 손으로 돌아간 뒤 닫힙니다.
  - 칸 강화: `Moira.Lines`(pick = 가로 줄 번호, 또는 `ColBase`(1000) + 세로 줄 번호). 단계는 가로와 세로를 합쳐서 셉니다. 판 왼쪽(▶)과 위쪽(▼) 손잡이에 마우스를 올리면 그 줄이 반투명하게 덮입니다(`GameUI.Board.cs`). 데이터에서 rows/cols 강화는 뺐습니다.
  - 운명 읽기: `Profile.fate`(Element + 1), `Moira.ReadFate/ConsumeFate`, `RunState.fate` → 1층 `PickFloorElement`가 그 속성을 씁니다. 암시는 `ElementDef.fateLine`(8속성), 가격은 `hub.fatePrice` 3입니다. 이미 읽었으면 '다시 듣기'(무료)입니다.
- **MCP 데이터:**
  - `upgrades` = 확장, 칸 강화(4+3, 최대 = 판 줄 수), 욕망 최대치, starter.
  - `hub.card*`(앞/뒤 그림, 지연 .55초, 비행 .5초, 간격 .12초), `fate*`, `pickLines`, `confirmLine`, `rowName/colName`.
  - Moira 시설: (500, 410), 높이 240, 반지름 150. `GameUI.moiraCard`를 연결했습니다.
- **확인:**
  - EditMode 46개 통과(새 테스트 `FateSetsFirstFloorElement`, 칸 강화로 바꾼 `MoiraUpgradesChosenLineAndSide`).
  - 캡처: `Temp/Shots/moira19b_deal_mid`(카드 펼침), `_hover`, `_choose`(고른 카드가 가운데), `_lines_board`, `_lines_done`(세로 3번째 + 가로 2번째 금빛), `_fate`(번개 암시), `_cards_clean`(설명 줄 없음).
  - 운명 읽기를 하고 등반을 시작하면 1층이 번개였고, 읽은 운명은 비워졌습니다. 프로필은 백업에서 되돌렸습니다.
- **남은 것:**
  - 사람이 실제 속도로 본 움직임. 카드 비행, 뒤집기, 모이라가 손 드는 속도는 캡처로만 봤습니다.
  - 모이라 그림이 작아 다리가 가늘어 보입니다.
  - 확장 띠와 손잡이의 투명도.
  - 리깅 값 다듬기는 리깅 페이지에서 하고 저장하면 끝입니다(Unity가 JSON을 그대로 읽음).

## 18차 요청 (2026-11-24) — 일기가 뒤로 갈수록 피에 젖고 욕망에 사로잡힌 말투 — 완료

- **문구 (`GameDatabase.diary.entries`, MCP):**
  - 1장은 그대로입니다(차분하고 아이를 걱정함).
  - 2장부터 집착이 점점 커집니다. 2장은 실이 피에 물들어도 "곱다"고 하고, 아이 이름을 적는 걸 잊습니다. 3장은 외투를 "갖고 싶었다", 닦아도 안 지워지는 바늘, 줄 그은 "집에 돌아가"가 나옵니다. 4장은 "갖고 싶다"(굵게), "좋다"를 반복하고, 줄 그은 "위층으로 오지 마라" 뒤에 "위층은 내 것이다"를 씁니다. 5장은 "더. 더. 더 많이.", 자기 피로 실을 꿰고, 줄 그은 당부 끝에 "네 이름이 생각나지 않는다"로 끝납니다.
  - 흡수 줄(주인공 글씨)도 갈수록 욕망을 닮아 가고(5장 "더, 더."), 거절 줄은 끝까지 단단하게 버팁니다.
  - 줄 긋기와 굵게는 리치 텍스트 `<s>`, `<b>`로 씁니다.
- **핏자국:**
  - 쪽지마다 `blood`(0, .2, .45, .7, 1)만큼 핏자국을 흩뿌립니다(`DiaryBoard.Stain`). 자리는 층 번호로 정해지는 시드라서 매번 같습니다. 게시판 쪽지는 크게 읽기의 절반 크기와 수입니다.
  - 본문 잉크(`ink`)는 1장 기본색에서 5장 #5a1111로 갈수록 핏빛이 됩니다.
  - 그림은 Codex `tools/codex_prompts/blood_stains.txt` → `python tools/bake_blood_stains.py` → `Assets/UI/Paper/blood_1~6.png`(튄 자국, 문지른 자국, 생쥐 발자국, 흘러내림, 골무 고리, 점 뿌림)입니다. 값은 `diary.bloodStains`, `bloodMaxStains` 7, `bloodSize` 100~240, `bloodAlpha` .7~1, `bloodTint` #e6d6ce입니다.
- 확인: EditMode 43개 통과. 캡처 `Temp/Shots/diary18_board2.png`(1장 깨끗 → 5장 흠뻑), `diary18_page5b.png`(5장 크게 읽기), `diary18_strike.png`(줄 그은 글씨 확대). 프로필은 백업에서 되돌렸습니다.
- 남은 것: 문구는 초안이니 사람이 다듬어야 합니다. 줄 긋기 선이 가늘어 작은 쪽지에서는 잘 안 보입니다.

## 17차 요청 (2026-11-24) — 등반 조각 초기화, 시작 조각, 걸어 다니는 다락, 모이라의 실궤, 일기 보상, Esc

> 작업이 끊기면 여기서 이어 갑니다. 단계를 마칠 때마다 체크합니다.

- **사용자 결정:**
  - Esc로 열린 창(재봉 상자, 다락 창, 일기, 상점, 확인 창 등)을 닫습니다.
  - 다락 창 종이의 오른쪽 위에 기억의 파편 수를 표시합니다.
  - **등반 조각과 능력치는 등반 전용입니다.** 귀환하면 그 등반에서 얻은 조각, 배치, 증강이 모두 사라집니다. 재봉 상자는 아웃게임에서도 열 수 있지만, 거기서는 시작 조각만 다룹니다.
  - **시작 조각만 영구입니다.** 기억의 파편으로 사서 영구히 가지며, 등반 전에 재봉 상자 판에 골라 놓으면 들고 갑니다. 가격(임시)은 일반 3, 레어 4, 유니크 5, 레전더리 6입니다. 판매처는 재봉실 상인 단추입니다.
  - 들고 갈 시작 조각 수는 '시작 조각 선택' 강화 단계마다 1개씩 늘어납니다. 1단계 3개, 2단계 4개, …
  - **예견의 다락은 걸어 다니는 방입니다.** 재봉실의 다락 사다리에서 E를 누르면 다락 방으로 올라갑니다. 방 안 상자 **'모이라의 실궤'**(E)에서 강화 5종을 합니다: 인벤토리 확장, 가로 줄 강화, 세로 줄 강화(새로 추가), 욕망 최대치, 시작 조각 선택(들고 갈 칸 수). 뚜껑문(E)으로 내려갑니다.
  - **아버지의 일기 보상:** ① 새 일기 조각을 처음 읽으면 기억의 파편을 줍니다. ② 조각마다 '아버지의 도안'(전용 시작 조각)이 하나씩 풀려 상인 단추에게서 살 수 있습니다. 도안은 탑 보상과 상점 무작위 진열에는 나오지 않습니다.
- **구현 결정:**
  - `Profile`은 영구 저장만 맡습니다: 파편, 강화, 일기, 시작 조각(`items`), 등반 전 배치(`placements`). 등반은 `RunState.bag`(`Gear.RunBag`가 만든 임시 Profile: 강화 단계는 같고, 조각은 판에 놓인 시작 조각만)을 씁니다. 탑 보상, 다시 굴리기, 엘리트 드롭, 등반 중 재봉 상자는 모두 `bag`을 씁니다.
  - 옛 저장(`version` 1)의 조각은 예전 규칙으로 얻은 등반 조각이라서, 불러올 때 `gear.startingKinds`만 남기고 배치를 비웁니다(`version` 2). 파편, 강화, 일기는 그대로 둡니다.
  - 15차의 '시작 조각 1개 고르기'(`starterKind`, 등급 합 0)는 없앱니다. 시작 조각도 등급 합 한도에 들어갑니다.
  - 들고 갈 수 = `gear.starterSlotsBase + 단계 × gear.starterSlotsStep`(값은 데이터, 0단계 2개).
  - 세로 줄 강화 = 왼쪽부터 두 칸 단위 세로 줄 위 조각 능력치 +`rowBonus`. 가로 줄과 겹치는 칸은 둘 다 받습니다.

### 단계 — 17차 완료
- [x] 1. 코드: 프로필 분리(`Gear.RunBag`, `RunState.bag`, v1 → v2 이전), 시작 조각 칸 수(`Unlocks.StarterSlots/StarterFull`), 세로 줄 강화(`Profile.cols`), 상인 = 시작 조각(`HubShop.Display`가 풀린 도안을 붙임), 일기 보상(`Diary.MarkRead`가 파편을 주고 true를 돌려줌, `Diary.PatternOpen/OpenPatterns`, 도안은 `Gear.IsPattern`이라 `Unowned`에서 빠짐)
  - 15차 시작 조각 1개 고르기(`PlaceStarter`, `dialog-starter`, `attic-starter` 줄)는 지웠습니다. 재봉 상자는 `GameController.Bag`(등반 중 = 등반 가방, 아웃게임 = 영구 프로필)을 다룹니다. 아웃게임 재봉 상자에는 "등반 준비: 판에 놓은 시작 조각 N / M개" 안내가 뜹니다.
- [x] 2. 코드: 다락 방(`HubRoom`, `HubConfig.attic/atticReturn/roomFade/roomSound`, `HubStation.Chest/AtticExit`, `HubView.SetRoom/Room/InAttic`, `GameController.MoveRoom/GoToAttic`), 실궤 창(`UiScreen.Attic`을 다락 방 위에 `.over-room`으로 띄움, 종이 오른쪽 위 `attic-shards`), 방 전환 어둠(`room-fade`, `GameUI.FadeRoom`), 위 띠 방 이름(`GameUI.SetHubRoom`), Esc(`GameController.Escape`: 열린 창 → 재봉 상자, 실궤 창 → 등반 중이면 일시 정지. 일기는 DiaryBoard가 스스로, 욕망 제안은 못 닫음)
- [x] 3. 그림: `sh tools/codex_prompts/run_17.sh` → `python tools/bake_attic_art.py` → `Assets/sprites/attic_room.png`, `hub_attic_chest.png`, `hub_attic_exit.png`, `item_pattern_1~5.png` → `TOD/Setup/1. Texture Imports`. 도안 아이콘 1번 첫판에 디즈니 쥐 귀 같은 그림이 있어 프롬프트를 고쳐 다시 뽑았습니다.
- [x] 4. MCP 데이터(임시값, 씬 저장):
  - 가격 `hub.piecePrices` 0, 3, 4, 5, 6. `gear.starterSlotsBase` 2, `starterSlotsStep` 1(0단계 2개, 1단계 3개, 2단계 4개).
  - 실궤 강화 순서: 인벤토리 확장(8+5, 최대 2), 가로 줄 강화(6+5), 세로 줄 강화(새로 추가, 6+5, 최대 = 폭 / 2), 욕망 최대치(7+5, 최대 10), 시작 조각 선택(6+6, 최대 4).
  - 아버지의 도안 5개(조각 34~38): 아버지의 재단 도안(화염 레어 피해 4), 탑 문장 골무(얼음 레어 체력 16), 낡은 바늘집(번개 유니크 충전 .2), 금 간 안경(빛 유니크 정화 5), 미완성 자수틀(어둠 레전더리 피해 7). 일기 1~5장에 하나씩 연결했고, 처음 읽으면 파편을 층 × 3개 줍니다.
  - 다락 방: 배경 `attic_room`(0~1000 × 0~667), 걷는 영역 x 90~910 / y 330~890, 시작 (290, 650), 실궤 (500, 360) 높이 150, 뚜껑문 (175, 640) 높이 115. 재봉실로 내려오면 (225, 275)에 섭니다. 어둠 .22초, 효과음 `stairstep`.
- [x] 5. EditMode 43개 통과(새 테스트 6개: `StarterSlotsGrowPerLevel`, `RunPiecesStayInTheRunBag`, `ColumnUpgradeBoostsLeftColumns`, `OldSaveDropsRunPieces`, `DiaryReadGivesShardsAndPattern`, `StarterPricesByRank`). 플레이 캡처 `Temp/Shots/attic17_room.png`(다락 방, 실궤), `attic17_chest.png`(실궤 창, 파편 41), `attic17_inventory.png`(시작 조각 3/3, 4번째는 "3개까지" 안내), `attic17_shop.png`(상인 진열 + 아버지의 도안), `attic17_diary2.png`(쪽지 보상 줄). 등반 시작 → 가방 3개 → 조각 추가 → 귀환 뒤 영구 프로필 4개 그대로인 것을 확인했습니다. Esc로 실궤 창과 재봉 상자가 닫히는 것도 확인했습니다. 실제 프로필은 `Temp/profile_backup_17.json`에서 되돌렸습니다(다음에 실행하면 v2로 바뀌어 조각이 처음 4개로 돌아갑니다).
- **남은 것:**
  - 사람이 직접 걸어 본 느낌, 방 전환 어둠의 속도. 캡처는 정지 화면뿐입니다.
  - 이미 읽은 일기 조각(지금 프로필의 1장)은 파편을 다시 주지 않습니다. 도안은 읽은 기록으로 풀리므로 바로 진열됩니다.
  - 다락 방에도 "Enter 등반 시작" 버튼이 보입니다(Enter 바로 등반은 그대로 둠).
  - 모이라 캐릭터는 방에 없습니다(실궤만 있음).

## 예약 작업: 15차 — 재봉실 허브 + 이야기 해금 (2026-11-24 00:30 자동 시작) — 15차 완료

> 사용자는 자는 중입니다. **질문 없이 임의로 판단해 끝까지 진행**하고, 결정한 내용은 이 절에 적습니다. 끝나면 "15차 완료"로 바꿉니다.

- **목표:** 지금 메뉴뿐인 로비를 탑 아래 '재봉실' 방으로 바꿉니다. 주인공이 걸어 다니며 시설과 상호작용합니다.
- **재봉실 허브:**
  - 로비 화면에 재봉실 배경(방 바닥, 벽)을 깔고, 주인공이 WASD로 걸어 다닙니다. 전투장과 같은 렌더러와 주인공 리그를 쓰고, 적과 전투는 없습니다.
  - 시설(E로 상호작용): 재봉 상자(재봉 상자 화면), 예견의 다락(다락 화면), 상인 단추(조각 판매 상점: 파편으로 아직 없는 조각 구매), 탑 입구(등반 시작, 기존 Enter도 유지), 일기 게시판(이야기).
  - 시설 그림은 Codex CLI로 뽑습니다(초록 키 시트 → `bake_stage2_art.py`). 위치·문구·가격은 GameDatabase 데이터로 넣습니다.
- **등반과 연결:**
  - 처음 돌파한 층(`profile.best`)에 따라 세트가 열립니다. 예: 1층부터 화염·얼음·번개, 2층 돌파 시 빛·바람, 3층 돌파 시 어둠·피, 4층 돌파 시 독.
  - 잠긴 세트 조각은 탑 보상·상점·지급에서 빠집니다. 해금 표는 데이터 `gear.setUnlockFloor`입니다.
  - 해금될 때 재봉실에서 알림과 연출을 보여 줍니다.
- **이야기 해금:**
  - 층을 처음 돌파할 때마다 아버지의 일기 조각(층당 1개, 5개)이 풀려 재봉실 게시판에 붙습니다. 내용은 기획서 톤으로 쓴 임시 문구입니다(수인 재봉사 생쥐가 아버지를 찾아 욕망의 탑을 오름).
  - 보스 욕망을 흡수했는지(`profile`에 기록)에 따라 일기 마지막 줄이 달라집니다.
  - 게시판 UI는 UXML 템플릿 복제로 만들고, 저장은 `Profile`에 필드를 추가합니다.
- **반복 동기:** 다락 강화에 '시작 조각 선택'(등반 시작 때 가진 조각 중 1개가 판에 미리 놓임) 또는 '시작 세트 1단계' 같은 강화를 하나 추가합니다.
- **지킬 것:** 이 문서 맨 위 작업 규칙, 게임 문구에 가운뎃점 금지, 사용자에게 보이는 글은 한국어, 아이콘·그림은 Codex CLI, 움직이는 이펙트는 Blender 5.3, 단계마다 이 절 갱신, 커밋하지 않음, EditMode 테스트 통과, 플레이 캡처로 확인.

### 15차-outgame-unlock (세트 해금, 다락 강화 시작 조각) — 완료

> 이 세션이 맡는 일: 세트 해금, 해금 알림, 다락 강화 '시작 조각'. 허브 본체는 15차 허브 세션, 일기는 `diary-story` 세션.

- **결정:**
  - 해금 표는 `gear.setUnlockFloor`(`SetUnlock { set, floor }` 배열)입니다. `floor` = 필요한 `profile.best`(처음 돌파한 가장 높은 층). 화염, 얼음, 번개 0 / 빛, 바람 2 / 어둠, 피 3 / 독 4. 표에 없는 세트는 처음부터 열림.
  - 잠긴 세트 조각은 `Gear.Unowned`(탑 보상, 다시 굴리기, 상점 조각, 무작위 `AddItem`)에서 빠집니다. 이미 가진 잠긴 세트 조각은 그대로 둡니다(판에도 놓을 수 있음).
  - 개발자 모드: `Unlocks.ignoreLocks`(정적, 저장 안 함)를 "잠금 무시" 토글로 켜고 끕니다. 꺼져 있으면 세트 +1, 모든 조각 지급도 잠긴 세트를 건너뜁니다.
  - 해금 알림: `Profile.seenUnlocks`(세트 id 목록). 처음부터 열린 세트는 알림 없이 본 것으로 칩니다. 로비(허브)로 돌아올 때 새로 열린 세트가 있으면 `GameUI.ShowUnlockNotice`로 하나씩 띄웁니다.
  - 다락 강화 '시작 조각'(`upgrades` key `starter`, 단계는 데이터 `max`): 다락에서 가진 조각 중 1개를 작은 창으로 고릅니다(`Profile.starterKind`). 등반을 시작할 때 그 조각이 판에 없으면 같은 세트와 가장 많이 맞닿는 빈자리에 놓입니다. 시작 조각은 등급 합 한도에 들어가지 않습니다(판이 저장되므로 자리 확보만으로는 의미가 약해서).
- **진행:**
  - [x] 코드: `Sim/Unlocks.cs`(해금 표 계산, 알림 기록, 시작 조각 자리 찾기와 비용 0), `Gear.Unowned`가 잠긴 세트를 뺌, `Profile.seenUnlocks/starter/starterKind`, `GearConfig.setUnlockFloor/unlockSound/starterPlaced`.
  - [x] 다른 세션과 겹치지 않게 `GameController`, `GameUI`를 partial 로 바꾸고 새 코드는 `GameController.Outgame.cs`, `GameUI.Outgame.cs`에 둠. 원래 파일에는 연결 줄만(ShowScreen 로비 → `ShowUnlocks`, StartRun → `PlaceStarterPiece`, 다락 Level/Confirm 에 `starter`, Esc, Init → `InitOutgame`, 판 머리글 비용).
  - [x] UI: `Main.uxml`에 `unlock-notice`(띠, 빛줄기, 별 8개), 다락 `attic-starter` 줄, `dialog-starter` 창, 개발자 패널 "해금 (15차)" 줄(잠금 무시, 최고 층 +1, 초기화, 알림 보기). 스타일은 새 `Assets/UI/Outgame.uss`.
  - [x] MCP 데이터 입력(씬 저장함): `gear.setUnlockFloor` 8줄, `gear.unlockSound` "unlock", `gear.starterPlaced`, `sounds`에 `unlock`(사인 700→1760Hz, .55초, 음량 .12), `upgrades`에 `starter`(시작 조각, 파편 12, 1단계, 아이콘 `icon_needle`). 컴파일 오류 없음.
  - [x] 테스트 `Tests/OutgameTests.cs` 4개(해금 표, 잠긴 세트 제외(탑 보상 포함, 잠금 무시), 알림 한 번만, 시작 조각 배치와 비용 0). `CombatTests.ItemsAreUnique`는 `best = 99`로 모두 열고 검사하게 고침.
  - [x] EditMode 34개 전부 통과(05:32, 새 4개 포함).
  - [x] 플레이 캡처: `Temp/Shots/unlock_notice_2.png`(허브에서 "빛" 해금 띠, 1단계 효과 "빛 피해 +2, 결박, 정예 +20%"). 처음에는 띠가 화면 위(top 150)에서 일기 알림과 겹쳐서(`unlock_notice_1.png`) 주인공 아래(top 560)로 옮기고, 효과 수치를 세트 패널과 같은 `Amount` 표기로 바꿈.
  - [x] 다락 캡처: `starter_attic_none.png`(시작 조각 카드 "최대 단계"와 아래 줄 "아직 고르지 않았습니다"), `starter_picker.png`(고르는 창, 재봉 상자 줄 모양). 등반 시작: 시작 조각(피 묻은 가위, 등급 3)을 판에서 뺀 뒤 `StartRun` → 다시 놓이고 판 등급 합은 7 그대로(비용 0), 알림 문구 확인. 문구 조사가 어색해서 `gear.starterPlaced`를 "시작 조각을 판에 먼저 놓았습니다: {0}"로 바꿈(씬 저장).
  - [x] 실제 프로필을 백업(`Temp/outgame_profile_backup.json`)에서 되돌림(같은 JSON 확인). EditMode 34개 다시 통과.
- **남은 것:**
  - 전투 화면 캡처에는 HUD와 알림 글자가 빠집니다(UI 층이 캡처에 안 잡힘, 이 작업과 무관한 캡처 경로 문제). 등반 시작 알림은 코드로만 확인했습니다.
  - 해금 띠 움직임(튀어나옴, 빛줄기, 별)은 정지 캡처라 실제 속도로 사람 눈 확인이 필요합니다. 빛(상아색) 세트는 띠가 밝아 세트 색이 약하게 보입니다.
  - 허브 진입점이 로비 화면과 달라지면 그 자리에서 `ShowUnlocks()`를 불러야 합니다(지금은 `ShowScreen(UiScreen.Lobby)` 끝).
  - 시작 조각 강화는 1단계(데이터 `max` 1, 파편 12)만 있습니다. 값 다듬기와, 고른 조각을 재봉 상자 목록에서 표시하는 것은 하지 않았습니다.

### 15차-outgame-hub (재봉실 허브 본체) 완료
> 이 세션이 맡는 일: 방, 걷기, 카메라, 시설 5곳, 상인 단추 조각 상점, 시설 그림. 해금 알림은 `outgame-unlock`(`ShowUnlocks`가 로비 진입 때 이미 불림), 일기는 `diary-story`(`ui.ShowDiary()`).
- **결정:**
  - 허브 = 로비 화면. `UiScreen.Lobby`일 때 씬 `Hub` 루트(MCP)가 켜지고 `Arena`는 꺼집니다. 로비 UI 층은 투명해지고(배경 그림, 큰 메뉴 제거) 위쪽 띠(파편, 소리)와 아래 안내만 남습니다. `start/open-inventory/open-attic` 버튼은 Bind 때문에 남기되 작게(Enter 등반 버튼만 보임).
  - 좌표: 허브도 전투장과 같은 바닥 좌표(x, y 아래로 +, `Space.Ground`로 투영)를 씁니다. 주인공은 `Arena/Hero`를 **런타임에 한 번 복제**(템플릿 복제 예외)해 `Hub` 아래에 두고 `HeroView`로 그립니다(같은 리그와 동작). 걷기는 전투의 이동 계산을 흉내 낸 간단한 코드(`HubView`)이고 대쉬, 공격은 없습니다.
  - 데이터 = `GameDatabase.hub`(`Runtime/Data/HubData.cs`의 `HubConfig`): 배경 그림과 캔버스 영역, 걷는 영역, 시작/귀환 자리, 걷기 속도, 상호작용 거리, 카메라 줌, 시설 5개(`HubFacility`: 종류, 이름, 안내 문구, 바닥 위치, 그림, 높이, 막는 타원), 상점 진열 수와 등급별 파편 가격, 문구.
  - 시설: E = 가장 가까운 시설(거리 안). 재봉 상자 → 재봉 상자 화면, 예견의 다락 → 다락 화면, 상인 단추 → 조각 상점 창(`dialog-hubshop`), 탑 입구 → 등반 시작(Enter도 그대로), 일기 게시판 → `ui.ShowDiary()`. 가까우면 시설 위에 "E 문구" 꼬리표, 시설 그림이 살짝 밝아짐.
  - 상인 단추 상점: 파편으로 **아직 없는 조각**(`Gear.Unowned`, 잠긴 세트 제외)을 삽니다. 진열 = `Profile.hubStock`(조각 종류 목록, 기본 3개), 등반이 끝날 때마다 새로 진열하고 비어 있으면 채움. 산 조각은 "팔림". 가격 = `hub.piecePrices[등급 코스트]`. 로직은 `Sim/HubShop.cs`(테스트 대상).
  - 상인 그림은 `merchant_idle.png`(시설 `Merchant`의 sprite). `merchant` 세션이 자세를 바꿔 끼울 수 있게 `HubView.FacilityRenderer(HubStation)`을 둡니다.
  - 새 코드는 `GameController.Hub.cs`, `GameUI.Hub.cs`, `View/HubView.cs`에 두고 공유 파일에는 연결 줄만 넣습니다.
- **진행:**
  - [x] Codex 그림: `tools/codex_prompts/hub_room.txt`(재봉실 배경), `hub_facilities.txt`(초록 키 2×2) → `sh tools/codex_prompts/run_hub.sh` → 굽기 `python tools/bake_hub_art.py`. 시설 4장 `Assets/sprites/hub_sewing_box/attic/tower_door/diary_board.png`(피벗 아래 가운데).
  - [x] 코드: `Data/HubData.cs`(HubConfig, HubFacility, HubStation), `Sim/HubShop.cs`, `View/HubView.cs`, `Game/GameController.Hub.cs`, `UI/GameUI.Hub.cs`, 테스트 `Tests/HubTests.cs`(3개). 공유 파일 연결 줄: GameController(Start `InitHub`, ShowScreen `SyncHub`, Finish `HubAfterRun`, Interact `Run == null → HubInteract`, Esc `hubshop`, Update `TickHub`), GameUI(Init `InitHub`, 탑 아이템 카드를 `PieceOfferCard`로 뽑아 상점과 같이 씀), GameDatabase(`hub`), Profile(`hubStock`).
  - [x] UI: 로비 층을 허브 HUD로(위 띠 "재봉실", 꼬리표 `hub-prompt`, 아래 안내 `hub-hint`, 오른쪽 아래 등반 버튼), `dialog-hubshop`, 결과 화면 버튼 "재봉실로". 스타일 `Assets/UI/Hub.uss`, 가격 띠 템플릿 `Assets/UI/HubSlots.uxml`.
  - [x] 그림 완료: 배경 `Assets/sprites/hub_room.png`(1536×1024, 벽 아래 끝이 위에서 31%), 시설 4장. 상인 `merchant_idle~farewell` 6장을 Sprite로 임포트(피벗 아래 가운데 (0.5, 8/475)).
  - [x] MCP: 씬 `Hub`(HubView) > `Backdrop`(Background 층) + `Facilities/FacilityTemplate`(Actors 층, 피벗 기준 Y 정렬, 꺼 둠). 주인공은 런타임 복제라 씬에 없음. `GameController.hub/hubRoot`, `GameUI.hubSlots` 연결. `diary.showLobbyButton` = false.
  - [x] 데이터(임시, `GameDatabase.hub`, 플레이로 한 번 고침): 배경 캔버스 0~1000 × 0~667(방 전체가 거의 한 화면, 줌 0.95), 걷는 영역 x 60~940 / y 205~850, 시작 (500, 560) 깔개 위, 귀환 (500, 290) 탑 문 앞, 걷기 220, 거리 110. 시설(바닥 좌표, 높이 px): 탑 입구 (500, 197) 175 / 다락 (225, 207) 180 / 게시판 (775, 207) 140 / 재봉 상자 (175, 580) 110 / 상인 (825, 580) 105. 진열 3, 가격 일반 4, 레어 7, 유니크 11, 레전더리 16 파편. 꼬리표는 위 띠에 가리지 않게 화면 위 150px 아래로 제한.
  - [x] 씬 저장, EditMode 34개 통과(허브 3개 포함), 프로필은 테스트 전 값으로 되돌림.
  - [x] 플레이 캡처 `Temp/Shots/hub_*.png`: 시작(`hub_start-2`), 걷기(`hub_walk`), 꼬리표(`hub_prompt_sewing/merchant/diary/tower-2`), 재봉 상자(`hub_sewing_box-1`), 상인 상점(`hub_shop`, 산 뒤 `hub_shop_bought`: 팔림과 파편 부족 흐림), 일기(`hub_diary`), 다락(`hub_attic`), 탑 입구 E → 등반(`hub_run_start`), 귀환 → 탑 문 앞, 새 진열(`hub_return`).
  - 남은 것(다음 세션): 상인 자세 교체와 말풍선은 `merchant` 세션(`HubView.FacilityRenderer(HubStation.Merchant)`로 그림 교체, `UseFacility(Merchant)`가 상점을 엶). 사람이 직접 걸어 본 느낌, 시설 앞 발자국이나 먼지 같은 작은 연출 없음. 허브 효과음은 상점 열 때 `loot` 하나뿐.
- 허브 본체 완료 (2026-11-24 05:37)

### 15차-diary-story (아버지의 일기) 완료
> 이 세션은 이야기 해금만 맡습니다. 허브 본체는 15차 허브 세션, 세트 해금은 `outgame-unlock`.
- **결정:**
  - 일기 조각 = 층당 1개, 5개. `profile.best`(처음 돌파한 최고 층) 이하의 조각이 풀립니다. 조각 문구는 데이터 `GameDatabase.diary`(`Runtime/Data/DiaryData.cs`의 `DiaryConfig`, 조각마다 제목, 본문 여러 줄, 흡수 줄, 거절 줄).
  - 흡수 기록 = `Profile.floorChoices`(층 번호 - 1 자리, 0 아직, 1 흡수, 2 거절). 같은 층을 다시 깨면 **가장 최근 선택**으로 덮습니다(일기가 지금의 재봉사를 비추는 느낌). 잔향(이미 셋 다 흡수)도 흡수로 칩니다. 아직 고르지 않은 층은 마지막 줄 대신 "번져서 읽을 수 없다" 줄(데이터).
  - 읽음 = `Profile.diaryRead`(읽은 층 번호 목록). 풀렸는데 안 읽은 조각에 반짝 표시. 알림 = `Profile.diaryNoticed`(알린 조각 수). 등반이 끝나 `Run == null`이 되면(결과 화면, 허브) 새 조각이 있으면 한 번 알립니다.
  - 공유 파일 충돌을 줄이려고 게시판은 **따로 만든 UIDocument `Game/Diary`**(`Assets/UI/Diary.uxml/uss`, 쪽지 템플릿 `DiaryNote.uxml`)와 컴포넌트 `DiaryBoard`가 그립니다. `GameUI`는 `partial`로 바꾸고 `GameUI.Diary.cs`에 `ShowDiary()`/`HideDiary()`만 둡니다(열린 동안 `Opened == "diary"`라 Enter 시작과 E가 막힘). 판정 로직은 `Sim/Diary.cs`(Unity 객체 무관, 테스트 대상).
  - 허브가 아직이면 로비에 임시 "아버지의 일기" 버튼(Diary 문서 안, 로비가 보일 때만)으로 엽니다. 허브의 게시판 E가 `ShowDiary()`를 부르면 임시 버튼은 데이터 `diary.showLobbyButton`으로 끕니다.
- **진행:**
  - [x] 데이터/Profile/Diary 로직: `Data/DiaryData.cs`(DiaryEntry, DiaryConfig), `GameDatabase.diary`, `Profile.floorChoices/diaryRead/diaryNoticed`, `Sim/Diary.cs`, `Combat.ChooseDesire`에서 `Diary.RecordChoice` + 저장.
  - [x] 게시판 UI 코드: `UI/DiaryBoard.cs`, `UI/GameUI.Diary.cs`(GameUI는 outgame-unlock이 이미 partial로 바꿈), `Assets/UI/Diary.uxml/uss`, `DiaryNote.uxml`, 찢긴 쪽지 `Assets/UI/Paper/note_torn.png`(`tools/bake_diary_paper.py`). 알림도 DiaryBoard가 `Run == null`일 때 띄움(GameController 안 건드림).
  - [x] 알림 (DiaryBoard.Update)
  - [x] MCP: `Game/Diary` 오브젝트(UIDocument Diary.uxml, PanelSettings 공용, sortingOrder 5, DiaryBoard 참조), `GameUI.diary` 연결, `GameDatabase.diary` 임시 문구 5조각 입력, 씬 저장.
  - [x] 테스트: `Tests/DiaryTests.cs` 3개 통과(조각 5개와 두 결말과 가운뎃점 없음, 1층 돌파 → 해금과 알림 한 번과 읽음, 흡수/거절 → 마지막 줄과 최근 선택으로 덮기와 저장 후 불러오기). 전체 EditMode 34개 중 실패 5개는 다른 세션 것(element-combat 데이터 미입력 3개, HubTests 2개)이라 손대지 않음.
  - [x] 플레이 캡처 `Temp/Shots/`: `diary_notice.png`(로비 알림과 임시 버튼), `diary_board2.png`(게시판: 읽은 조각, 새 조각 반짝임과 "새 조각" 띠, 찢긴 빈 쪽지), `diary_read_refused.png`(거절 줄 청록 잉크), `diary_read_absorbed.png`(흡수 줄 포도주 잉크), `diary_notice_summary-2.png`(결과 화면 알림). 번진 줄(미선택)은 코드로 확인. 테스트와 캡처 뒤 실제 프로필을 백업본으로 되돌림.
- **데이터 위치:** `Game/GameDatabase` 인스펙터 `diary`(조각 5개 제목, 본문 4줄, 흡수 줄, 거절 줄, 기울기, 게시판 문구, 알림 4.5초, 잉크 색). 마지막 줄은 주인공이 여백에 적은 글("(내 글씨) ...")이라 아버지 글과 잉크 색이 다릅니다.
- **남은 것:**
  - 허브 게시판 시설의 E에서 `ui.ShowDiary()` 호출(허브 세션). 붙으면 `diary.showLobbyButton = false`로 임시 버튼을 끕니다. 허브 걷기 입력은 `ui.Opened != ""`일 때 막아야 합니다.
  - 문구는 임시입니다(기획서 톤으로 쓴 초안). 사람이 다듬을 것.
  - 쪽지 열 때 종이 바스락 효과음은 없고 기존 `loot`/`upgrade` 소리를 씁니다.

## 16차 — 메인/부가 세트, 층 속성 상성, 속성 몬스터, 상인 대사 (2026-11-24 자동 작업) 완료

> 사용자 지시: **질문 없이 임의로 판단해 인게임에 구현**합니다. 분할 세션으로 나눠 진행하고, 세션마다 이 절 아래에 자기 절(`### 16차-<세션 이름>`)을 붙여 진행을 적습니다. 커밋하지 않습니다. 끝나면 제목 줄 끝에 "완료"를 붙입니다.

### 결정 (조율 세션이 정함)
- **메인 세트 = 판에 놓인 조각 수가 가장 많은 켜진 세트**입니다(동률이면 단계, 그다음 연결 조각 수, 그다음 세트 순서). 켜진 세트가 없으면 무속성입니다. 13차의 "단계 높은 쪽이 주 속성, 나머지 50%"를 대신합니다.
- **메인 속성:** 바늘 공격, 당기기, 결박 폭발의 피해와 이펙트가 모두 메인 속성입니다. 메인 세트가 있으면 그 타격의 피해 전체가 메인 속성 피해로 계산됩니다.
- **부가 세트 = 스태틱식 주기 발동:** 메인이 아닌 켜진 세트는 각자 충전 게이지를 가집니다. 바늘 명중과 당기기 타격마다 충전되고, 다 차면 다음 타격에 그 속성이 터집니다(피해 + 부가 효과 + 전용 이펙트). 상시 50% 보조는 없앱니다. 충전 수, 발동 피해는 데이터(`gear`/`SetDef`)입니다.
- **층 속성:** 층마다 8속성 중 하나를 무작위로 고릅니다(한 등반 안에서 겹치지 않게). 그 층의 몬스터는 모두 그 속성입니다. 라운드 컨셉은 그대로 두되, 색조는 층 속성이 우선합니다.
- **상성 고리:** 화염 → 얼음 → 바람 → 번개 → 독 → 피 → 빛 → 어둠 → 화염 (화살표 앞이 뒤에 강함). 화염이 얼음을 녹이고, 얼음이 바람을 얼리고, 바람이 번개 구름을 흩고, 번개가 독을 태우고, 독이 피를 썩히고, 피가 빛을 더럽히고, 빛이 어둠을 몰아내고, 어둠이 불을 삼킵니다.
  - 공격 속성이 대상 속성에 강하면 ×1.5(약점), 대상 속성이 공격 속성에 강하면 ×0.5(저항), 나머지와 무속성은 ×1입니다. 값은 데이터입니다.
  - 상성은 **무기 속성 → 몬스터** 방향에만 씁니다. 플레이어가 받는 피해에는 상성이 없습니다.
  - 피해 숫자 옆에 "약점"/"저항" 작은 글자를 띄웁니다.
- **층 암시:** 라운드가 시작할 때마다 화면 가운데에 층 속성 문구를 띄웁니다(예: "화염의 기운이 가득한 것 같다..."). 문구는 데이터입니다.
- **층 맵:** 바닥, 등불, 안개 색조가 층 속성을 따릅니다. 속성 장식은 정적 소품(Codex)과 움직이는 장식(Blender: 불꽃 일렁임, 눈발, 전기 불꽃, 빛 알갱이, 어둠 연기, 핏방울 웅덩이, 바람 먼지, 독 거품)입니다.
- **속성 몬스터:** 스토커, 차저, 슈터, 보스 4종 × 8속성의 파츠 그림(Codex)으로 리그 그림만 바꿔 끼웁니다(뼈대와 동작은 그대로).
- **보스 속성 공격:** 일반 몬스터는 공격 이펙트를 바꾸지 않습니다. 보스만 공격에 속성 이펙트(Blender)와 속성 효과가 붙습니다. 화염 = 화상 도트, 얼음 = 둔화, 번개 = 감전 연쇄 피해, 빛 = 눈부심(잠깐 시야 밝게 번짐), 어둠 = 시야 좁힘, 피 = 준 피해만큼 보스 회복, 바람 = 밀쳐냄, 독 = 중독 도트.
- **상인:** Codex로 다시 뽑은 통그림 자세(기본, 인사, 말하기, 구매 기쁨, 돈 부족 거절, 작별)를 바꿔 끼우고, 코드 트윈(통통 튐, 눌림, 기울기)으로 움직입니다. 리그는 만들지 않습니다. 말 걸기, 구매, 돈 부족, 다시 굴리기, 떠나기마다 말풍선 대사가 뜹니다(대사는 데이터, 상황마다 여러 줄 중 무작위).

### 세션 나누기
| 세션 | 맡는 일 | 시작 |
|---|---|---|
| 조율(이 세션) | 그림 생성(Codex CLI, 한도가 차면 ChatGPT 웹): 상인 자세, 속성 몬스터 파츠, 속성 정적 장식. 세션 시작과 확인 | 바로 |
| `element-combat` | 메인/부가 세트, 층 속성, 상성, 층 암시, 층 맵 색조, 보스 속성 공격, 그림·이펙트 연결 (Unity) | 바로 |
| `element-vfx` | Blender 이펙트: 보스 속성 공격 8종, 부가 발동 8종, 움직이는 맵 장식 8종, 결박 폭발 4종 (파일만) | 바로 |
| `merchant` | 상인 자세 연결, 말풍선 대사, 상호작용 동작 (Unity). **허브 본체 세션(`15차: 재봉실 허브 본체`)이 이어서 맡음** (05:40) | 허브 본체 완료 뒤 |

- **Unity 잠금:** 에디터는 하나라서 플레이 모드, 테스트 실행, 씬 저장 전에 `Temp/claude_unity.lock`을 확인합니다. 없거나 20분 넘게 갱신되지 않았으면 자기 세션 이름과 시각을 써서 잡고, 끝나면 지웁니다. 다른 세션이 잡고 있으면 코드 작업을 하며 기다립니다.
- **MCP 끊김:** Unity가 백그라운드에서 멈칫하면 MCP가 끊깁니다(instances 0, Editor.log에 "WebSocket is not initialised"). 00:47에 한 번 있었고, Unity 창을 앞으로 가져오니 20초 안에 다시 붙었습니다. PowerShell에서 user32 `ShowWindow(h,9)` + `SetForegroundWindow(h)`를 `(Get-Process Unity).MainWindowHandle`에 호출하면 됩니다.
- **같은 파일 편집:** `GameDatabase.cs`, `Combat.cs`, `GameUI.cs`는 15차와 겹칠 수 있습니다. 고치기 직전에 다시 읽고, 작은 단위로 고칩니다. 다른 세션이 만든 컴파일 오류는 고치지 말고 잠시 기다립니다.
- **그림 경로:** 속성 몬스터 `art_src/raw/enemy_<종류>_parts_<속성>.png` → `Assets/sprites/enemy_<종류>_<파츠>_<속성>.png`. 정적 장식 `art_src/raw/decor_<속성>.png` → `Assets/sprites/decor_<속성>_<이름>.png`. 상인 `art_src/raw/merchant_poses.png` → `Assets/sprites/merchant_<자세>.png`. 진행 상황은 아래 "16차-그림"에 적습니다.

### 16차-element-combat (게임플레이) 완료
- **설계(이 세션이 정함):**
  - 데이터는 새 파일 `Runtime/Data/ElementData.cs`의 `ElementConfig`(GameDatabase `elements` 한 필드)에 모읍니다. 상성 고리, 층 암시 문구, 층 색조, 속성 장식, 몬스터 파츠 교체, 부가 발동 이펙트, 보스 속성 공격 값이 속성마다 `ElementDef` 한 줄입니다. 충전 수와 발동 값은 결정대로 `SetDef`(`procCharge`, `procDamage`, `procDamagePerTier`, `procEffectScale`)에 둡니다.
  - 메인 세트 정렬: 판에 놓인 조각 수 → 단계 → 연결 조각 수 → 세트 순서(`gear.sets` 순). `GearStats.sets[0]`이 메인입니다.
  - 메인 속성: 당기기 한 타의 피해 = 실 피해 + 메인 세트 `damagePerTier × 단계`를 **한 숫자**로 합쳐 메인 속성 글꼴로 띄웁니다(치명타는 합친 피해 전체에 걸리고 치명타 글꼴). 메인 세트의 부가 효과(화상, 둔화 등)는 예전처럼 당기기마다 100%로 겁니다.
  - 부가 세트: 바늘이 적에 꽂힐 때 +1, 당기기에 맞은 적 하나마다 +1 충전합니다. `procCharge`만큼 차면 "준비" 상태가 되고, **다음 타격**의 적에게 터진 뒤 0으로 돌아갑니다. 발동 = 피해(`procDamage + procDamagePerTier × 단계`, 상성 적용) + 그 속성 효과 한 번(`effectPerTier × 단계 × procEffectScale`) + 발동 이펙트(`ElementDef.procFx`, 없으면 `ElementTone.hit`을 크게).
  - 상성은 무기 → 몬스터에만 씁니다. 실 피해, 부가 발동, 번개 튐, 화상과 중독 도트 모두 그 피해의 속성으로 배율을 겁니다. 무속성은 ×1입니다.
  - 층 속성: `BeginFloor`에서 `elements.defs` 중 이번 등반에 안 나온 것을 뽑습니다(8층을 넘으면 다시 처음부터). 그 층 몬스터 전원 `Enemy.element`.
  - 층 암시, 부가 충전 게이지는 `Main.uxml`과 겹치지 않게 따로 만든 UIDocument `ElementHud`(`Assets/UI/ElementHud.uxml/uss`, 게이지 템플릿 `ProcGauge.uxml`)가 그립니다.
  - 보스 속성 공격은 보스의 돌진 접촉과 보스 탄이 실제로 피해를 줬을 때만 겁니다(회피 중이면 없음). 화상, 중독, 감전 피해는 피격 무적과 경직 없이 체력만 깎습니다. 상태는 라운드가 바뀌면 풀립니다.
- **코드:** `Sim/CombatElements.cs`(partial `Combat`: 메인/부가, 발동, 상성, 층 속성, 보스 속성 공격, 주인공 상태), `View/ArenaRenderer.Elements.cs`(partial: 상성 글자, 발동, 보스 피격, 주인공 상태와 눈부심/어둠, 속성 장식, 보스 탄, 결박 폭발 시트), `UI/ElementHud.cs`, `Editor/ElementArtSetup.cs`. 기존 파일은 고리만 걸었습니다(`Combat.Pull/Attach/DamageEnemy/EnemyShots`, `BackgroundView` 색조, `EnemyView.Skin`, `GameUI` 세트 패널 문구와 순서, `DevTools` 층 속성 버튼, `Main.uxml` 개발자 줄 하나).
- **그림 연결 메뉴 `TOD/Setup/16. Element Art`** (그림이 들어올 때마다 MCP `execute_menu_item`으로 다시 실행):
  - `Assets/Art/VFX/16/*.png`를 정사각 칸으로 자르고 피벗을 `art_src/vfx/16/sheets.json`에서 읽습니다. `proc_<속성>` → `procFx`, `boss_<속성>_slam/bullet/pool` → `boss.fx/bullet/pool`, `decor_<속성>_loop` → `animated`, `bind_<속성>_burst` → `bindBurst`. `_glow` 짝은 가산 빛으로 같은 클립에 들어갑니다.
  - `Assets/sprites/enemy_<종류>_<파츠>_<속성>.png`는 원래 파츠와 같은 가져오기 설정(피벗, PPU는 그림 높이 비율로)으로 맞추고 `skins`에 넣습니다. **속성 파츠는 원래 파츠와 같은 구도(같은 캔버스 비율, 같은 피벗 자리)여야 리그에 맞습니다.**
  - `Assets/sprites/decor_<속성>_<이름>.png` → `props`. 크기와 세기 같은 수치는 건드리지 않고(fps만 시트 메타), 씬도 저장하지 않습니다.
- 어둠 시야 마스크: `python tools/make_vision_mask.py` → `Assets/sprites/fx_vision_mask.png`.
- **씬 (MCP):** `Game/ElementHud`(UIDocument `ElementHud.uxml`, 정렬 -1 = Main 아래, `ElementHud` 컴포넌트)를 만들었습니다. 게이지는 상태 패널 바로 아래(`top: 452px`)입니다(아래쪽은 조작 안내와 경험치 줄이 덮음).
- **데이터 (MCP `execute_code`, 모두 임시값):**
  - 상성: 고리는 결정 그대로, 약점 ×1.5 / 저항 ×.5, 글자 "약점"(노랑) "저항"(회청), 15px.
  - 부가 발동: 번개와 바람 5타, 나머지 6타. 피해 8 + 단계당 4, 효과 세기 ×2. 발동 이펙트 크기 190, 길이 .55초. 게이지 문구 "{0}/{1}", 다 차면 "준비!".
  - 세트 패널: `ui.setMain` "메인 속성 (모든 공격)", `ui.setSub` "부가 속성 ({0}타마다 발동)". 세트 목록은 메인, 부가, 꺼진 세트 순서입니다.
  - 층 암시(라운드 시작 .5초 뒤, .5초 나타나 2.2초 유지, .9초 사라짐): 화염 "화염의 기운이 가득한 것 같다...", 얼음 "살을 에는 냉기가 감도는 것 같다...", 번개 "공기가 찌릿찌릿 떨리는 것 같다...", 빛 "눈부신 빛이 스며든 것 같다...", 어둠 "짙은 어둠이 깔린 것 같다...", 피 "비릿한 피 냄새가 나는 것 같다...", 바람 "거센 바람이 휘도는 것 같다...", 독 "매캐한 독기가 서린 것 같다...".
  - 층 색조: 속성마다 바닥 덮개(.24~.40), 등불 색, 안개(.55), 그림 없는 파츠에 곱하는 색(.45). 속성 소품 밀도 2.2, 움직이는 장식 3(100만 px²당), 크기 130.
  - 보스 공격: 화염 화상 초당 6, 3초 / 얼음 둔화 35%, 2.5초 / 번개 감전 5 × 3번, .35초 간격 / 빛 눈부심 1.6초, 세기 .5 / 어둠 시야 반지름 170, 3.5초 / 피 준 피해 ×1 회복 / 바람 160 밀침, .35초 / 독 겹당 초당 3, 5초, 최대 4겹. 맞은 이펙트 200, .67초, 보스 탄 48.
- **그림 연결 현황 (05:30):** Blender 시트 76장 모두 연결(발동 8, 보스 슬램 8, 보스 탄 8, 화염과 독 웅덩이, 움직이는 장식 8, 결박 폭발 4). 몬스터 파츠는 화염, 얼음, 번개, 독(각 23장)만 들어와 연결했고 빛, 어둠, 피, 바람은 색만 입힙니다. 속성 정적 소품(`decor_<속성>_*.png`)은 아직 0장입니다.
- **주의:** `TOD/Setup/1. Texture Imports`가 `Assets/Art/VFX/16`을 Single로 되돌리지 않게 건너뛰도록 고쳤습니다. 플레이 중에 에셋을 새로 고치면 Main.uxml이 다시 불려 `GameUI` 참조가 끊깁니다(화면이 로비로 보임). 캡처 전에는 플레이를 다시 시작하세요.
- **확인:** EditMode 34개 통과(새 테스트 `MainSetHasMostPieces`, `SubSetProcFiresAfterCharge`, `AffinityRingMultipliers`, `FloorElementsDoNotRepeat`, `BossAttacksCarryElement`, 옛 `SecondSetIsHalf`는 지움). 플레이 캡처 `Temp/Shots/`: `e16_hint_poison`(독 층 문구, 색조, 독 장식), `e16_ice_floor`(얼음 층, 얼음 스토커 파츠, 번개 게이지), `e16_proc_weak2`(화염 메인 115 + "약점", 번개 발동 12, 게이지 1/5), `e16_boss_dark3`(어둠 시야 좁힘), `e16_boss_fire`(화염 층 파츠, 화상 웅덩이), `e16_boss_light_blind`(눈부심 최고점). 개발자 모드(F1) "층 속성" 줄로 층 속성을 바로 바꿀 수 있습니다.
- **남은 것:** 수치 균형(모두 임시값), 실제 속도로 보는 발동과 보스 공격 손맛, 빛, 어둠, 피, 바람 몬스터 파츠와 속성 정적 소품이 들어오면 `TOD/Setup/16. Element Art` 다시 실행(크기가 0인 새 클립은 위 크기로 맞춰 줄 것), 발동과 보스 속성 공격 효과음(`proc`, `bosselement` 이벤트에 소리 없음), 결박 폭발 시트를 쓰는 4속성은 기존 속도선을 그리지 않습니다.
- **그림 전부 연결 확인 (06:20):**
  - 조율 세션이 8속성 몬스터 파츠(속성마다 23장)와 정적 소품(속성마다 4개)을 연결해 둔 상태를 확인했습니다. 모든 속성이 "파츠 23, 소품 4"입니다. 움직이는 장식 클립 중 크기 0인 것은 없습니다.
  - 개발자 모드 층 속성 줄과 같은 방법(`DevSetFloorElement` + `arena.BeginRound`)으로 8속성을 하나씩 바꾸고, 스토커, 차저, 슈터, 보스를 같은 자리에 세워 찍었습니다(`Temp/Shots/e16_all_<속성>.png`). 8속성 모두 파츠가 리그에 맞게 붙었고 관절 어긋남이나 크기 차이는 없습니다. 원본 해상도로 확대한 `e16_joints_poison.png`, `e16_joints_wind.png`과 걷는 자세 `e16_all_poison_move.png`로도 확인했습니다.
  - 데이터 수정 2가지: 속성 소품 기본 높이 `elements.propHeight` 110 → 64(기존 장식 높이 40~72에 맞춤), 어둠 바닥 덮개 `floorFill.a` .40 → .30(어두운 파츠가 바닥에 묻혀 보였음). 씬을 저장했습니다.
  - EditMode 38개 통과(다른 세션 테스트 포함).

### 16차-그림 (조율 세션) 완료
- 흐름: `python tools/make_element_enemy_prompts.py`, `python tools/make_element_decor_prompts.py`(프롬프트 생성) → `sh tools/codex_prompts/run_16.sh`(상인 + 몬스터 32장), `sh tools/codex_prompts/run_16b.sh`(장식 8장). 둘 다 이미 있는 그림은 건너뛰고, Codex 한도에 걸리면 `QUOTA`를 찍고 멈춥니다. 진행 기록은 `tools/codex_prompts/run_16.out`. 한도가 차면 브라우저 패널의 ChatGPT 웹으로 같은 프롬프트를 넣어 뽑고 같은 경로에 저장합니다.
- 굽기: `python tools/bake_16_art.py`. 속성 몬스터 파츠는 **기존 파츠와 같은 픽셀 크기**로 맞춰 저장하므로 리그 관절과 피벗은 그대로 두고 스프라이트만 바꿔 끼우면 됩니다. 상인 자세 6장은 같은 캔버스 크기, 발이 캔버스 아래(아래 가운데 피벗). 장식은 긴 변 320px.
- [x] 상인 자세 6장 (`Assets/sprites/merchant_idle/greet/talk/happy/refuse/farewell.png`, 487×475, 발이 아래 끝에서 약 8px 위). 단추는 두더지 수인 떠돌이 상인: 찢긴 보라 외투, 분홍 리본 모자, 단추 안대, 실패와 가위가 든 큰 배낭. 미리보기 `Temp/Shots/merchant_poses_baked.png`. 기존 임시 `Assets/Art/Generated/merchant.png`를 대신합니다.
- [x] 속성 몬스터 파츠 32장 — **8속성 모두 구움, `TOD/Setup/16. Element Art` 실행해 속성마다 파츠 23장 연결, Main 씬 저장(06:2x)**. 확인 그림 `Temp/Shots/enemy_<속성>_check.png`. 이전 기록: 화염, 얼음, 번개, 독 16장 먼저 구움(`Assets/sprites/enemy_<종류>_<파츠>_<속성>.png`, 확인 `Temp/Shots/enemy_fire_check*.png`, `enemy_fire_boss.png`, `enemy_elements_heads.png`). 05:13쯤 Codex 한도에 걸려 바람부터 멈췄고, 05:46에 `run_16.sh` → `run_16b.sh`가 다시 돌도록 걸어 둠(기록 `tools/codex_prompts/run_16c.out`).
- [x] 속성 정적 장식 8장 → 32개 (`Assets/sprites/decor_<속성>_<이름>.png`, 미리보기 `Temp/Shots/decor_elements.png`). `TOD/Setup/1. Texture Imports`(스프라이트로 임포트) → `TOD/Setup/16. Element Art` 순서로 돌려 속성마다 소품 4개 연결, Main 씬 저장. **주의:** Codex가 칸 순서를 프롬프트와 다르게 놓은 시트가 있어 파일 이름과 그림이 어긋난 것이 있습니다(예: 얼음 `snow_yarn`이 실제로는 촛대). 소품은 속성별로 무작위 배치라 게임에는 영향 없고, 이름이 필요하면 미리보기로 확인하세요.
- **16차-그림 완료** (06:5x). Codex 한도는 05:13에 한 번 걸렸고 05:45 초기화 뒤 이어서 끝냄(ChatGPT 웹은 쓰지 않음).

### 15차 세션 나누기 (사용자 요청, 2026-11-24)
- 허브 본체(방, 걷기, 시설, 상인 단추 상점, 시설 그림) = 기존 15차 세션. 세트 해금과 다락 '시작 조각 선택' = `outgame-unlock`. 아버지의 일기 = `diary-story`. 각자 15차 절 아래 `### 15차-<이름>` 절에 진행을 적습니다.
- 토큰이 다 떨어져 멈추면 05:30 예약 작업(`tod-resume-0530`)이 멈춘 세션들을 다시 깨웁니다.

### 16차-element-vfx (Blender 이펙트 시트) 완료
> 스크립트 `tools/render_element_vfx.py`(Blender 5.3), 미리보기 `tools/preview_element_vfx.py`. 출력 `Assets/Art/VFX/16/` 38시트 × 2장 = PNG 76장. Unity는 건드리지 않았습니다(임포트, 자르기, 연결은 element-combat).
> 다시 굽기: `"C:/Program Files/Blender Foundation/Blender 5.3/blender.exe" -b -P tools/render_element_vfx.py -- C:/Project/TOD [boss|proc|decor|bind|시트 이름...]` (전부 약 5분, 그룹별로 4개 동시에 돌리면 빠름) → `python tools/preview_element_vfx.py` → `Temp/Shots/vfx16_boss/proc/decor/bind.png`.
- **진행:** [x] 공용 뼈대 [x] 보스 내려찍기 8 + 탄 8 + 장판 2 [x] 부가 발동 8 [x] 맵 장식 8 [x] 결박 폭발 4 [x] 미리보기로 확인하고 다듬기(바닥 웅덩이를 둥글게, 빛 장판의 탁한 바닥 판 제거, 김과 독기와 먼지는 외곽 없는 번짐, 피 발동 할퀴기를 크게, 어둠 결박이 끝에 사라지게, 번개 발동 굵게).
- **결정 (형식):**
  - 시트마다 두 장: `<이름>.png` 본체(속성 색을 칠한 종이 컷아웃 + 거친 검은 잉크 외곽 + 옅은 종이 얼룩, 칸마다 외곽과 모양이 들썩임) = **보통 알파 합성**(SrcAlpha, OneMinusSrcAlpha), 틴트 흰색. `<이름>_glow.png` 빛(속성 색 번짐만) = **가산 합성**(SrcAlpha, One), 본체보다 **먼저(아래에)** 같은 칸을 그립니다.
  - 기존 플립북의 core/rim 회색 틴트 방식이 아니라 **색이 구워져 있습니다**(어둠과 피는 가산으로는 표현이 안 돼서). 속성 색은 `bind.looks` 색조를 채도만 낮춘 것입니다.
  - 빛 세기: 빛 알파 상한 .6, 실제 가산 최댓값 .09(바람 장식)~.54(화염 내려찍기). 한 장으로는 하얗게 날아가지 않습니다. 같은 자리에 여러 개 겹치면 빛 시트 색에 .6~.8을 곱해 쓰세요.
  - **시트 형식:** 가로 1줄 스트립, 정사각 칸 N장, 왼쪽이 0번. 칸 수 = 폭 / 높이 → 기존 `ProjectSetup.SliceFlipbook`이 그대로 맞습니다(지금은 `Assets/vfx/flip`만 자르니 `Assets/Art/VFX/16`을 더하면 `<이름>_0..N-1`). 밉맵 끔, Clamp, 필터 Bilinear 권장(플립북과 같음).
  - **좌표:** 한 칸 = 월드 4×4(x, y ∈ [-2, 2]). **바닥 피벗 (0.5, 0.2)** = 바닥 접점(그림자 자리), 바닥 원과 고리는 PROJECTION_Y .67로 납작하게 구워 둠(회전 금지). **가운데 피벗 (0.5, 0.5)** = 적 몸 가운데. 장판은 (0.5, 0.35)가 웅덩이 가운데.
  - **재생:** 터지는 시트는 0번 → 마지막 칸을 한 번 재생하고 끝(마지막 칸은 거의 비어 있음, 페이드 없이 칸 단위, `DrawFlip`과 같음). 반복 시트는 마지막 칸 → 0번이 이어지므로 `(시간 × fps) mod N`. 장식 여러 개를 놓을 때는 시작 칸을 무작위로 어긋나게.
  - 메타는 `art_src/vfx/16/sheets.json`(그룹, 속성, 칸 수, 칸 px, fps, 길이, 반복, 피벗)에도 있습니다.

  | 시트 (`Assets/Art/VFX/16/`) | 칸 | 칸 px | fps (길이) | 반복 | 피벗 | 내용 / 연결 메모 |
  |---|---|---|---|---|---|---|
  | `boss_<속성>_slam` ×8 | 16 | 256 | 24 (0.67초) | 아니오 | (.5, .2) | 보스 근접 내려찍기 자리에 덮음. 바닥 고리 반지름이 칸 폭의 약 45% → **그리기 폭 ≈ 내려찍기 반경 × 2.2**. 화염 불기둥과 불씨, 얼음 가시와 서리 파편, 번개 낙뢰와 바닥 전기, 빛 십자 섬광과 빛 기둥, 어둠 그림자 웅덩이와 연기 촉수, 피 핏물 파도 둘과 핏방울, 바람 회오리와 잎, 독 가시 튐과 독방울과 거품. 번개는 위로 칸 끝까지 줄기가 뻗음. |
  | `boss_<속성>_bullet` ×8 | 8 | 128 | 16 (0.5초) | 예 | (.5, .5) | 보스 탄에 덮음. **+x = 진행 방향**(탄 각도만큼 회전). 몸통 반지름 ≈ 칸 폭의 14% → **그리기 폭 ≈ 탄 반지름 × 7**. 꼬리가 −x로 칸 끝까지. 탄막이 많으면 빛 시트는 생략해도 됨. |
  | `boss_fire_pool`, `boss_poison_pool` | 12 | 256 | 12 (1.0초) | 예 | (.5, .35) | 바닥 장판 지속 효과(화상, 중독 장판). 웅덩이 반지름 ≈ 칸 폭의 44% → **그리기 폭 ≈ 장판 반경 × 2.3**. 불꽃과 독기는 웅덩이 위로 솟음. 사라질 때는 알파를 줄여 페이드. |
  | `proc_<속성>` ×8 | 12 | 256 | 24 (0.5초) | 아니오 | (.5, .5) | 부가 세트 발동(스태틱식). 적 몸 가운데. 주 무늬 반지름 ≈ 칸 폭의 40% → **그리기 폭 ≈ 140~200 캔버스 px**(적 크기 × 2.5 정도). 메인 타격(Codex `fx_*` 그림)과 구분되게 날 선 별 모양과 강한 빛: 화염 불꽃 가시 별, 얼음 눈꽃 결정이 펼쳐졌다 산산조각, 번개 지그재그 가지와 전기 고리, 빛 여덟 갈래 성광과 무늬 고리, 어둠 가시가 빨려 들었다 검은 구멍과 가시 고리로 터짐, 피 할퀴기 세 줄과 핏방울, 바람 초승달 칼날 셋 회전, 독 가시 독 덩이 폭발과 꼬리 독방울. |
  | `decor_<속성>_loop` ×8 | 16 | 256 | 10 (1.6초) | 예 | (.5, .2) | 움직이는 맵 장식(바닥 정렬, Y정렬 대상). 내용 폭 ≈ 칸 폭의 60~80% → **그리기 폭 ≈ 180~240 캔버스 px**. 화염 촛불 다섯 자루(촛농 웅덩이 포함), 얼음 언 웅덩이와 서리 결정과 눈발과 김, 번개 철판과 구리 막대 잔해에서 전기 불꽃(4칸 중 1칸 꺼짐), 빛 옅은 빛 웅덩이(빛 시트만)와 떠오르는 빛 알갱이, 어둠 바닥을 굴러가는 연기와 가는 연기, 피 웅덩이에 핏방울이 떨어져 튀고 물결, 바람 작은 회오리와 먼지와 잎, 독 끓는 거품 웅덩이와 독기. 눈발과 핏방울, 빛 알갱이는 칸 위쪽까지 씀. |
  | `bind_<dark/blood/wind/poison>_burst` ×4 | 14 | 256 | 30 (0.47초) | 아니오 | (.5, .2) | 결박 폭발(`DrawBind`)의 남은 4종. 적 발밑(ground)에 바닥 피벗, 적 몸 가운데는 피벗 위 칸 높이의 25%. 바닥 고리 반지름 ≈ 칸 폭의 45% → **그리기 폭 ≈ R × 2.2**(R 기본 90이면 약 200 px). 기존 화염/번개/얼음/빛처럼 `Fx.follow`를 따라가면 됨. 어둠 촉수 여섯이 나선으로 휘감아 조이고 보랏빛 가시, 피 가시 왕관과 핏줄기와 핏방울, 바람 회오리 고리가 감겨 조이고 엇갈린 칼바람과 잎, 독 독액 기둥이 솟아 꼭대기에서 왕관처럼 터짐. 코드의 바닥 고리와 속도선은 그대로 두고 그 위에 얹어도 어울림. |

- **남은 것:** 실제 게임 속도와 크기로 본 느낌(Unity 연결 뒤 element-combat가 확인). 탄 8칸은 128px이라 아주 크게 그리면 흐릴 수 있음(그때는 `size` 256으로 다시 굽기, 시트 표 한 줄). 맵 장식 화염의 초는 Codex 정적 장식과 겹치면 불꽃만 쓰는 판이 필요할 수 있음.

### 16차-merchant (상인 단추 자세와 말풍선) 완료
> 허브 세션(15차-outgame-hub)이 이어 맡음. 허브 상인과 쉬어가기 라운드 상인이 같은 구조를 씁니다.
- **결정:**
  - 데이터 = `GameDatabase.merchant`(`Runtime/Data/MerchantData.cs`의 `MerchantConfig`): 자세 6장(`MerchantMood` Idle, Greet, Talk, Happy, Refuse, Farewell → 스프라이트), 트윈 값(숨쉬기, 바꿀 때 튐과 눌림, 기울기, 깡충, 좌우 흔들기, 자세 유지 시간), 상황별 대사(`MerchantCue` Approach, Greet, Buy, NoMoney, SoldOut, Farewell → 3~5줄과 자세), 말풍선(글자 속도, 유지 시간, 높이), 효과음 id.
  - 상태와 트윈 계산 = `Sim/MerchantTalk.cs`(Unity 그리기 무관, 테스트 대상): 지금 자세, 자세 시작 시각, 지금 대사, 다가옴 혼잣말 쿨다운. `Pose(...)`가 스프라이트 대신 자세, 가로세로 배율, 기울기, 뜀 높이를 돌려줍니다. GameController가 하나를 갖고 허브와 쉬어가기 라운드가 같이 씁니다.
  - 그리기: 허브는 `HubView`가 상인 시설 렌더러에 자세 그림과 트윈을 입힘. 쉬어가기 라운드는 `ArenaRenderer.Merchant.cs`의 `DrawMerchant`(기존 `DrawProp(merchantSprite…)` 한 줄을 바꿈). 상인 그림은 피벗이 발밑이라 기울기와 눌림이 발을 축으로 일어납니다.
  - 말풍선: 상점 창이 닫혀 있으면 상인 머리 위 월드 말풍선(`merchant-world` 층), 상점 창(`dialog-shop`, `dialog-hubshop`)이 열려 있으면 창 오른쪽 위에 상인 얼굴(지금 자세 그림)과 말풍선(`merchant-peek`). 둘 다 템플릿 `Assets/UI/MerchantBubble.uxml`, 스타일 `Assets/UI/Merchant.uss`(양피지 `panel_light`). 글자는 한 자씩 찍히고 두 자마다 짧은 소리(`merchantBlip`), 새 대사마다 `merchantTalk`.
  - 계기: 다가옴(상호작용 거리 안에 처음 들어옴, 쿨다운), 말 걸기(E로 상점 열기), 구매, 돈 부족, 이미 팔림(산 카드를 누름), 작별(상점 창 닫기, `GameUI.DialogClosed` 이벤트). 돈 부족과 팔림을 누를 수 있게 상점 카드는 누를 수 있게 두고 흐리게만 합니다.
- **진행:**
  - [x] 코드: `Data/MerchantData.cs`, `Sim/MerchantTalk.cs`, `Game/GameController.Merchant.cs`, `UI/GameUI.Merchant.cs`, `View/ArenaRenderer.Merchant.cs`, HubView `AnimateMerchant/MerchantHead`, 테스트 `Tests/MerchantTests.cs`(4개). 공유 파일 연결 줄: GameController(Interact 상인 → 인사, Buy 의 팔림/부족/구매 대사, Update `TickMerchant`), GameUI(`CloseDialog`가 `DialogClosed` 이벤트, 쉬어가기 상점 카드는 누를 수 있게 두고 `ware-dim`으로 흐리게), ArenaRenderer(`DrawProp(merchantSprite…)` → `DrawMerchant`), GameDatabase(`merchant`).
  - [x] UI: 템플릿 `Assets/UI/MerchantBubble.uxml`(월드 말풍선, 상점 창 얼굴+말풍선), `Assets/UI/Merchant.uss`, Main.uxml에 `merchant-world` 층과 두 상점 창의 `merchant-peek-slot`.
  - [x] MCP 데이터(`GameDatabase.merchant`, 임시): 자세 6장, 자세 유지 1.6초, 숨쉬기 0.022 × 0.55회/초, 바꿀 때 0.32초 눌림 0.14 튐 9px, 인사/작별 기울기 9도 0.7초, 기쁨 깡충 16px 2번 0.75초, 거절 흔들기 8도 3번 0.6초, 말할 때 까딱 1.6도. 대사 6상황 × 4~5줄(능청스럽고 수상한 두더지 말투). 글자 24자/초, 다 찍힌 뒤 2.2초, 머리 위 58px, 혼잣말 쿨다운 12초. 효과음 `merchantTalk`(삼각파 330→470Hz 0.09초), `merchantBlip`(사각파 560→500Hz 0.035초, 두 자마다). 쉬어가기 상인 그림 `ArenaRenderer.merchantSprite` = `merchant_idle`, `palette.merchantHeight` = 105.
  - [x] EditMode 38개 통과(상인 4개 포함). 프로필은 테스트 전 값으로 되돌림.
  - [x] 플레이 캡처 `Temp/Shots/merchant_*.png`: 다가옴 혼잣말(`merchant_approach`, 말하기 자세), 상점 열기 인사(`merchant_greet_shop`), 파편 부족 거절(`merchant_refuse`), 구매 기쁨(`merchant_happy`, 팔림 흐림), 작별(`merchant_farewell`, 손 흔들기), 글자 찍히는 중(`merchant_typing-1`), 쉬어가기 라운드 상인 인사(`merchant_rest_round`), 쉬어가기 상점과 구매(`merchant_rest_shop-2`, `merchant_rest_buy`), 넓힌 상점 말풍선(`merchant_shop_peek-1`).
  - 남은 것: 트윈 움직임(튐, 흔들기)은 정지 화면으로만 봤습니다. 효과음 청취는 못 함. MCP 캡처가 가끔 UI 없이 찍혀 같은 장면을 두 번 찍은 것이 있음(게임 문제 아님).

## 14차 요청 (2026-11-23) — 게임 글꼴 주아, 속성별·치명타 피해 숫자, 치명타

- [x] **게임 글꼴 전체 주아:**
  - 사용자가 검토한 뒤 "폰트가 별로"라며 바꾸기로 했습니다.
  - 글꼴은 Google Fonts에서 받은 `Assets/Fonts/Jua/Jua-Regular.ttf`(우아한형제들 BM JUA)이고, 라이선스는 OFL(`OFL.txt`)이라 게임에 넣어도 됩니다.
  - UI 글꼴 에셋: `Assets/Fonts/Jua/Jua_SDF.asset`(TextCore SDF, 동적, 2048 아틀라스 여러 장). `Temp/galmuri_charset.txt`의 게임 문구와 KS X 1001 한글 2350자를 미리 구워 넣었습니다(2450자).
  - 주아에 없는 기호(×, ★, ✧, ◇, ↑, 「」 등 45개)는 대체 글꼴 `Galmuri14-15px`에서 가져옵니다.
  - `Main.uss`와 `DevTools.uss`의 `-unity-font-definition`을 모두 `Jua_SDF.asset`으로 바꿨습니다. SDF라서 **글자 크기 배수 규칙(4차의 10/12/15 배수)은 이제 필요 없습니다.**
- [x] **피해 숫자 그림 글꼴 (주아):**
  - `python tools/bake_damage_font_jua.py`가 기본 아틀라스(흰 글자 + 검은 외곽선 9px, 크기 116)와 JSON을 주아로 다시 굽습니다. 옛 Codex 손글씨는 `bake_damage_font.py`에 남아 있습니다.
  - `python tools/bake_element_fonts.py`가 속성 8종과 치명타 아틀라스 `damage_font_<이름>.png`를 굽습니다. 위→아래 3색 그라디언트, 위쪽 광택 띠, 속성 색 잉크 외곽선, 바깥 빛으로 구성됩니다.
  - `TOD/Setup/1`은 `damage_font*.png`를 모두 같은 JSON으로 자릅니다.
  - 데이터: `visual.tones[].damageFont`는 속성마다, `visual.critFont`은 치명타입니다.
- [x] **속성 피해 숫자:** 세트 속성 피해는 속성마다 숫자를 따로 띄웁니다. 그 속성 글꼴을 흰색 그대로 쓰고, 실 피해 숫자 위로 `elementNumberLift`(34) 간격으로 쌓습니다. 화상·중독·번개 튐(`DamageEnemy(r, e, amount, Element)`)과 흡혈 회복 숫자도 속성 글꼴입니다.
- [x] **치명타 (새 기능):**
  - 당기기 실 피해마다 `hero.critChance`(.1) 확률로 × `critMultiplier`(1.5)가 됩니다. 속성 피해는 제외하고, 이벤트 `crit`이 납니다.
  - 숫자는 치명타 글꼴(흰빛 → 노랑, 붉은 외곽선)로 `critScale` 1.3배입니다.
  - 숫자 왼쪽 위에 세피리아식 뾰족 폭발 아이콘을 붙입니다(`Assets/sprites/crit_icon.png`, Codex `tools/codex_prompts/crit_icon.txt`). 아이콘은 톡 튀어나와 살짝 흔들리고, 크기는 숫자 높이 × `critIconSize` .8입니다.
- 확인: EditMode 20개 통과. 플레이 캡처(`Temp/Shots/jua_numbers_crop.png`)에서 치명타 274와 아이콘, 화염 12(붉은 글꼴), 번개 6(노란 글꼴)이 쌓인 모습, 주아 UI(`jua_numbers.png`)를 확인했습니다. 검토 이미지는 `art_src/fonts/jua_review.png`입니다.
- 남은 것: 치명타 효과음(`crit` 이벤트에 소리 없음). 맞은 적과 이펙트 위에서 숫자가 여전히 겹쳐 보일 수 있습니다. 전체 화면을 주아로 사람 눈으로 훑어보는 확인(글자 넘침).

## 13차 요청 (2026-11-23) — 세트 이름 표시, 주/보조 속성, 계단 판정, 가운뎃점 제거, 맵 장식, 보스 뒤 탑과 등장 연출

- [x] **세트 이름 꼬리표:** 판 위 조각의 맨 윗줄 가운데에 세트 이름(예: 화염)을 세트 색 글씨로 띄웁니다. 템플릿은 `Slots.uxml board-set-tag`이고, 끌기·바느질 때 조각과 함께 움직입니다. 목록 줄에서는 퍼즐 모양 위에(`PieceButton.uxml piece-shape-col`), 정보 창에서는 이름 위(`tip-set-name`)에 둡니다. 탑 카드 띠는 "등급  세트"이며, 세트 이름이 세트 색 리치 텍스트로 나옵니다.
- [x] **주 속성 + 보조:** 단계가 가장 높은 세트(동률이면 연결 조각 수)가 주 속성입니다. 주 속성은 실 모습과 피해·효과를 100%로 내고, 나머지 세트는 `gear.subSetScale`(.5)만큼 냅니다(`Combat.SetScale`). 세트 패널 이름 아래 한 줄에 `ui.setMain / setSub`를 표시합니다.
- [x] **계단 판정:** 계단만 반경을 따로 둡니다(`rounds.stairsRadius` 150, 중심 `stairsHitOffset` (0, −60) = 발밑보다 위쪽 단). 상호작용은 "반경 대비 가장 가까운 것"으로 고릅니다(`Combat.Nearest`).
- [x] **가운뎃점 제거:** 게임에 나오는 글자의 `·`를 모두 뺐습니다. GameDatabase 문자열 28개는 목록이면 쉼표로, 머리글이면 띄어쓰기·괄호·쌍점으로 바꿨습니다. 코드 문자열(세트 단계 효과, 정보 창, 개발자 모드)도 고쳤습니다. **앞으로 게임 문구에 가운뎃점을 쓰지 않습니다.** 주석과 인스펙터 머리글은 그대로입니다.
- [x] **공격 예고:** 돌진 길과 근접·탄막 고리는 Ground 정렬 층이라 캐릭터·몬스터(Actors 층)보다 항상 뒤에 그려집니다(확인함, 주석 추가).
- [x] **맵 장식 8종 (Codex CLI):** 마네킹, 실타래·단추 더미, 재봉틀 잔해, 버려진 인형, 거울 조각, 촛대, 바닥 얼룩 데칼, 가위·바늘 무더기입니다.
  - 그림 흐름: `tools/codex_prompts/decor_props.txt`(참고 그림은 바닥 타일) → `art_src/raw/decor_props.png` → `bake_stage2_art.py`(4×2 칸으로 자르기) → `Assets/sprites/decor_*.png`.
  - 배치: `ArenaRenderer.ScatterDecor`가 라운드마다 무작위로 흩습니다. 데이터는 `db.decor`: 100만 px²당 4개, 간격 220, 시작 자리 반경 260은 비움, 크기 .85~1.15, 밝기 .8, 채도 .75. 라운드 컨셉 바닥 색을 입힙니다.
  - 그리는 순서: Ground 층 맨 앞입니다. 그래서 장식 < 공격 예고·드롭·계단·탑 < 캐릭터·몬스터 순입니다.
- [x] **보스 처치 뒤 탑:** 정화가 끝나면 계단과 함께 아티팩트 탑이 솟습니다(`rounds.bossTowerOffset` (−230, −10)). 아티팩트 3택이고, 다시 굴리기는 한 번입니다(`Combat.RaiseTower`).
- [x] **탑 등장 연출 (쉬어가기·보스 뒤 공통, `ArenaRenderer.DrawTowerRise`):**
  1. 바닥에 원형 솔기가 바늘땀으로 한 땀씩 꿰매지며 빛이 샙니다(`towerStitchTime` .45, `towerStitches` 16).
  2. 탑이 솔기 안에서 바닥을 뚫고 솟아오릅니다. 바닥 선 아래는 절단면으로 잘리고, 떨림·흙먼지·실 불티가 납니다.
  3. 조금 넘쳤다가 착지하며 눌렸다 펴지고, 화면이 흔들리고, 창문에 불이 켜집니다(`towerSettleTime` .35). 전체 시간은 `towerRiseTime` 1.5초이며, 그 전에는 E가 안 됩니다(`Combat.TowerReady`). 솟기 시작과 착지 때 효과음 `stairstep`이 납니다.
- 확인: EditMode 20개 통과(`SecondSetIsHalf`, `TowerRisesAfterBoss` 추가). 캡처: 장식과 예고 고리 겹침(`Temp/Shots/decor_ingame.png`), 탑 등장 단계별(`tower_rise_sheet.png`), 재봉 상자 꼬리표(`inv_setname3-1.png`).
- 남은 것: 실제 속도로 보는 탑 연출. 장식 밀도·밝기는 사람 눈으로 다듬어야 합니다. 원소 반응(화염+얼음 등)은 하지 않았습니다(주/보조만).

## 개발자 모드 (2026-11-23)

- **F1**로 여닫습니다. 에디터와 개발 빌드(`Debug.isDebugBuild`)에서만 켜지고, 릴리스 빌드에서는 컴포넌트가 스스로 꺼집니다.
- 구성:
  - UI: `Main.uxml`의 `dev-panel`, 스타일 `Assets/UI/DevTools.uss`, 세트 버튼 템플릿 `Assets/UI/DevSetButton.uxml`.
  - 코드: `Runtime/Debug/DevTools.cs`. `Game/GameController` 오브젝트에 MCP로 붙였습니다. 지급량은 인스펙터 값입니다: 골드 100, 파편 50, 욕망 ±10.
  - 전투 쪽 함수: `Combat.DevSpawn / DevKillAll / DevEndRound / DevLevelUp / DevBind`, `RunState.devGod / devFreeze`, `GameController.DevGearChanged`.
- 버튼:
  - 주인공: 무적(토글), 체력 회복, 레벨 +1, 털실 채우기, 골드 +, 파편 +, 욕망 ±.
  - 전투: 적 4종 소환(주인공 둘레), 결박 실 걸기(가장 가까운 적에게 결박 가닥 수만큼 → 우클릭으로 바로 결박 당기기), 적 전부 처치, 라운드 끝내기(생존은 시간 0, 보스는 처치), 적 멈춤(토글, 화상·중독은 계속).
  - 재봉 상자: 세트마다 "+1"을 누르면 그 세트 조각 하나를 지급하고, 같은 세트와 가장 많이 맞닿는 자리에 바로 놓습니다(세트 단계 확인용). 모든 조각 지급, 판 비우기, 조각 전부 버리기도 있습니다.
- 위쪽 줄에 층·체력·욕망·적 수, 켜진 세트와 단계, 조각 수가 실시간으로 보입니다.
- **주의:** 재봉 상자 버튼은 실제 프로필(`tower-of-desire.profile.v1`)에 저장됩니다. 원래 상태로 되돌리려면 `TOD/Debug/Reset Profile`을 씁니다.
- 확인: 버튼을 눌러 화염·번개 세트 켜기, 무적, 적 멈춤, 소환, 결박 실 5가닥까지 동작을 확인했습니다(`Temp/Shots/devtools.png`). EditMode 18개 통과.

## 12차 요청 (2026-11-23) — 세트 = 속성 8종 · 조각 고유 효과 8종 · 새 조각 20개

- [x] **세트 이름과 속성:** 혼돈 → **화염**, 절망 → **얼음**, 좌절 → **번개**로 바꾸고 **빛·어둠·피·바람·독**을 더해 8세트가 되었습니다. 세트 id도 `fire/ice/lightning/light/dark/blood/wind/poison`로 바꿨고 조각 데이터를 함께 고쳤습니다. 코드 열거형은 `Element { Plain, Fire, Ice, Lightning, Dodge, Light, Dark, Blood, Wind, Poison }`이고 정수 값은 그대로 유지합니다.
- [x] **세트 효과 = 속성 (능력치 보너스 없앰):** `SetDef`에서 `stat/perTier`를 빼고 `element, damagePerTier, effectPerTier, effectTime, effectRange, effectCap, effectText`를 넣었습니다. 켜진 세트(`GearStats.sets`, 단계 높은 순)마다 당기기 한 타에 속성 피해가 붙고(`Combat.Pull`), 속성 색 숫자가 실 피해 숫자 위에 뜹니다. 부가 효과는 `Combat.ApplySetEffects`가 겁니다.
  | 세트 | 단계 | 단계당 피해 | 부가 효과(단계당) |
  |---|---|---|---|
  | 화염 | 2·4·6·8·10 | 2 | 화상 초당 2 (3초) |
  | 얼음 | 3·6·9 | 3 | 둔화 15% (2초, 최대 60%) — 이동·행동 대기가 함께 느려짐 |
  | 번개 | 1·3·5 | 2 | 반경 220 안 옆 적 1마리에게 6 튐 (`FxKind.Chain`) |
  | 빛 | 2·4 | 2 | 결박·정예·보스에게 속성 피해 +20% |
  | 어둠 | 2·4 | 2 | 저주 4초: 받는 모든 피해 +10% |
  | 피 | 1·3 | 1 | 흡혈: 준 피해의 4% 회복 |
  | 바람 | 1·3 | 1 | 끌어오는 거리 +30%, 맞은 적 반경 160 안 적도 끌림 |
  | 독 | 2·4 | 1 | 중독: 맞은 타수만큼 겹(최대 6), 한 겹당 초당 1 (4초) |
  - 화상·중독은 `visual.dotInterval`(0.5초)마다 모아서 숫자로 띄웁니다. 적 둘레에는 상태 입자(불씨·서리·연기·거품, `visual.statusRate`)가 생깁니다. 상태 값은 `Enemy.ClearStatus`로 풀에서 꺼낼 때 지웁니다.
- [x] **세트가 켜진 실:** 평소에도 그 속성의 Blender 리본과 덮개로 그립니다(`ArenaRenderer.DrawSetStrand`). 굵기는 `bind.setRibbonWidth` 14 × (1 + `setRibbonGrowth` .2 × (단계−1))이고, 덮개는 × `setCoverScale` 1.3입니다. 속성 피해가 들어가면 적 자리에 Codex 속성 그림(`ElementTone.hit`)이 터집니다: 화염·피 = `fx_chaos`, 얼음·독 = `fx_despair`, 번개 = `fx_frustration`, 빛 = `fx_sigil`, 어둠 = `fx_snip`, 바람 = `fx_yank`. 전에는 쓰지 않던 그림입니다.
- [x] **새 리본 4종 (Blender 5.3):** `tools/render_bind_ribbons.py`에 `dark`(휘감는 연기), `blood`(맥박 치는 핏줄기 + 떨어지는 방울), `wind`(나선 세 가닥 + 바람 결), `poison`(출렁이는 독액 + 거품)을 추가했습니다. 결박 글자, 덮개 장식, 입자도 4종을 넣었습니다(`bind.looks[].cover`: 어둠 .75, 피 .8, 바람 .45, 독 .6). 결박 폭발(`DrawBind`)은 새 4종이 아직 기본(빛살) 모양입니다.
- [x] **조각 고유 효과 8종** (`PieceDef.effect/effectValue/effectParam`, 문구는 `gear.effectTexts`, 정보 창·탑 카드에 ★ 줄):
  | 조각 | 효과 |
  |---|---|
  | 광기의 실패 (레전더리) | 탐욕의 실: 욕망 50% 이상일 때 당기기 피해 +25% |
  | 피 묻은 가위 (유니크) | 벼랑 끝: 체력 30% 이하일 때 당기기 피해 +60% |
  | 얼어붙은 핀쿠션 (유니크) | 무거운 매듭: 깔린 매듭 하나마다 당기기 피해 +10% |
  | 깨진 회중시계 (유니크) | 도약 일격: 대쉬 후 1초 안 첫 당기기 피해 +50% |
  | 잠든 인형 눈 (레전더리) | 거인 사냥: 보스·정예에게 주는 피해 +30% |
  | 번개 맞은 재봉틀 (레전더리) | 분풀이: 하나도 못 맞히면 털실을 전부 돌려받고 다음 당기기 +60% |
  | 세 갈래 골무 (레전더리) | 성급한 결박: 결박 가닥 −1 (`Combat.Bound(r, n)`) |
  | 굵은 밧줄 실패 (유니크) | 실 되감기: 당기기로 처치할 때마다 털실 +1 |
- [x] **새 조각 20개 (Codex CLI):** 빛·어둠·피·바람·독 세트마다 4개씩입니다(일반 2, 레어 1, 유니크 1). 아이콘은 `tools/codex_prompts/item_icons_v3.txt`(빛·어둠·피, 초록 키)와 `item_icons_v4.txt`(바람·독, 그림에 초록이 있어 자홍 키) → `art_src/raw/item_icons_v3/v4.png` → `python tools/bake_stage2_art.py` → `Assets/sprites/item_*.png`입니다. 조각 번호는 14~33입니다.
- [x] **재봉 상자:** 세트 패널은 스크롤(`ScrollView set-list`, 최대 640px)되고, 켜진 단계 + 다음 단계만 보입니다. 판에 없는 세트는 이름 줄만 보입니다.
- 확인: EditMode 18개 통과(`SetAddsElementalDamageAndStatus`, `ItemEffectsApply` 추가). 플레이에서 속성 7종의 평소 실과 맞는 순간을 캡처했습니다(`Temp/Shots/sets_sheet.png`). 번개 튐, 어둠 저주, 피 회복, 독 2겹이 값으로 들어가는 것을 확인했습니다. 얼음은 3개가 있어야 켜져서 캡처하지 않았습니다. 재봉 상자는 `Temp/Shots/inv_12b.png`입니다. 테스트 중 저장된 프로필은 지웠습니다.
- 남은 것: 수치 균형(전부 임시값). 새 4종의 결박 폭발 모양. 빛 세트 종이(상아색) 위 일반 등급 회색 이름이 흐림. 사람이 직접 한 플레이.

## 11차 요청 (2026-11-23) — 재봉 상자 목록 색·이름 등급 색·실을 덮는 결박 이펙트

- [x] **목록 줄 = 세트 색:** 재봉 상자 오른쪽 목록에서 줄 바탕 종이를 세트 색으로 칠합니다(`GameUI.SetPaperTint`: 세트 색을 20% 어둡게). 퍼즐 모양도 세트 색(25% 밝게)이고, 바탕과 같은 색이어도 보이도록 바깥에 2px 잉크 테두리를 넣었습니다(`MiniShape`, 정보 창 모양에도 적용). 정보 창의 퍼즐 모양도 세트 색입니다.
- [x] **판 위 조각 = 세트 색:** `BuildPiece`의 종이 색을 세트 색으로 바꿨습니다. 맞닿은 조각의 명암 구분(tone)은 같은 등급이 아니라 같은 세트끼리 합니다. 등급은 왼쪽 위 매듭(이제 등급 색), 테두리, 바늘땀 실 색, 장식, 레전더리 반짝임으로 보입니다.
- [x] **이름 = 등급 색:** 목록 이름과 정보 창 이름을 등급 색으로 바꾸고, USS에 잉크 외곽선 2px(`.piece-name`, `.tip-name`)을 넣었습니다. 어두운 진한 색(레전더리 `#B83338`)은 같은 색조로 밝혀 씁니다(`GameUI.NameColor`: 채도 > .3이고 명도 < .85이면 명도를 .97로). 회색은 그대로입니다. 선택한 줄의 이름을 포도주색으로 바꾸던 USS 규칙은 지웠습니다.
- [x] **결박 실 덮개:** `ArenaRenderer.DrawBindCover`가 결박 실 몸통과 팔로우 스루 채찍 위에 덮개를 그립니다.
  - 바탕은 같은 Blender 리본을 더 넓게 한 번 더 그린 것입니다(가산, 심 없음). 몸통처럼 팽팽할 때 가늘어지지(taut) 않습니다.
  - 그 위에 `coverStep` 간격으로 속성 장식을 얹습니다. 화염은 불길 혀, 번개는 실을 가로지르는 전류(45%만), 서리는 얼음 결정과 양옆 가시, 금실은 반짝임입니다.
  - 결박일 때는 `DrawCut`의 가는 두 선을 그리지 않습니다.
  - 값(MCP 입력): `bind.coverWidth` 44(리본 30보다 넓게), `coverAlpha` .85, `coverStep` 16, 속성별 `looks[].cover`는 화염 1, 번개 .45, 서리 .45, 금실 .55입니다. 밝은 색은 5가닥이 겹치면 하얗게 날아가서 낮췄습니다.
- 확인: EditMode 16개 통과. 재봉 상자는 임시 아이템을 넣어 등급 4종과 세트 3종을 캡처했습니다(`Temp/Shots/inv_after3*.png`). 결박은 속성 4종을 당기기 진행 25·55·70% 시점에 캡처했습니다(`Temp/Shots/bind_cover_final.png`). 테스트 중 저장된 프로필은 지워서 원래 상태(저장 없음)로 되돌렸습니다.
- 남은 것: 실제 속도로 보는 느낌. 머리 뒤 궤적 꼬리(가늘어지는 혜성 꼬리)는 덮지 않았습니다. 판 캡처는 `Temp/Shots/board_set-1.png`입니다.

## 10차 요청 (2026-11-23) — 결박 당기기(같은 적에 실 5가닥)·속성 리본·실 움직임 원칙

- [x] **결박 당기기:** 같은 적 하나에 바늘이 `bind.strands`(5)개 꽂힌 채 당기면 그 적에게 피해가 `bind.damageBonus`(+100%)만큼 더 들어갑니다(`Combat.Bound`, 테스트 `BindingFiveStrandsHitsHarder`). 히트스톱·흔들림·번쩍임·반동이 더해지고, 화면은 속성 빛으로 번쩍이며 효과음 `bind`가 납니다.
  - 적 자리 폭발(`FxKind.Bind`)이 끌려가는 적을 따라갑니다(`Fx.follow`). 종류는 화염 기둥, 낙뢰, 얼음 가시, 금빛 빛살이고, 머리 위에 "화염 결박!" 같은 글자가 뜹니다. 적 둘레에는 주인공 쪽으로 흐르는 속도선이 생깁니다.
  - 적은 `bind.yankScale`(2.4배)만큼, `yankTime` 0.3초 동안 가감속(`Timed.smooth`)으로 끌려옵니다. 몸은 `stretchPower`만큼 늘어납니다.
- [x] **속성 연결(데이터):** `visual.tones[].bindStyle`로 정합니다. 혼돈 → 화염, 좌절 → 번개, 절망 → 서리, 기본·회피 → 금실입니다. 색과 글자는 `bind.looks[]`(glow·color·core·text)에 있습니다. 불·번개 세트가 따로 없어서 기존 세트 색과 입자에 맞췄고, 인스펙터에서 바꿀 수 있습니다.
- [x] **Blender 리본:** `tools/render_bind_ribbons.py`(Blender 5.3, 6초)가 속성 4종을 굽습니다. 결과물은 실 몸통(가로 타일, 세로 8프레임 아틀라스), 궤적 꼬리(8프레임), 머리 광구이고, 각각 core(흰색)와 rim(회색) 두 장입니다. 출력 위치는 `Assets/vfx/bind`입니다.
  - 미리보기는 `python tools/preview_bind_ribbons.py`로 만들고, `art_src/vfx/bind/preview.png`에 저장됩니다.
  - 임포트는 메뉴 `TOD/Setup/1`에서 합니다. `bind_*_thread`는 Repeat로 설정됩니다. 그림 연결은 `ArenaRenderer.bindArt[]`(MCP)에 있습니다.
  - 그리기는 `Painter.Ribbon`이 맡습니다. 가산 선에 `_MainTex`·`_MainTex_ST` 프로퍼티 블록으로 프레임을 고르고 손 쪽으로 흐르게 합니다. 일반 `Line`은 블록을 비웁니다.
- [x] **실 움직임 (꽂혀 있을 때는 이전처럼 일직선):**
  - **가감속:** `BindCurve`는 뒤로 감김(`windup`·`windupTime`) → 가속 → 감속(`accelSplit`) 순서입니다. `arriveAt`(0.72)에 손에 닿고, 결박 실은 `bind.pullTime` 0.7초 동안 감깁니다.
  - **아크:** 머리가 2차 베지어 호를 따라옵니다. 가닥마다 `arcSides`(1, −1, .55, −.55, .25)로 부채꼴을 그립니다. 호 높이는 `arcHeight × sin(π·진행)`이라 붙어 있을 때와 손에 닿을 때는 일직선입니다. 실 몸통과 꼬리도 같은 호를 따릅니다. 일반 당기기는 `needleVisual.pullBend`, 날아가는 실은 `flightBend`(속도 비례, 바늘 뒤로 처짐)로 휩니다.
  - **스쿼시 앤 스트레치:** 머리 광구는 속도(`stretchSpeed`)에 따라 진행 방향으로 `stretchAmount`배 늘어나고, 부피는 유지됩니다. 실 몸통은 빠르거나 뒤로 감길수록 가늘어집니다. 손에 닿으면 `squashAmount`만큼 찌그러졌다가 출렁입니다. 바늘은 바닥에 꽂힐 때 `stickSquash`만큼 짧아졌다 돌아옵니다.
  - **팔로우 스루:** 머리가 멈춘 뒤 꼬리가 손을 지나 채찍처럼 휘감기고(`followLength` 140, `followCurl`), 꼬리가 줄어들며 따라 들어옵니다. 손에서는 고리 두 겹이 퍼집니다. 꽂힌 실은 반대편으로 한 번 출렁인 뒤(`settleDamp`·`settleFreq`) 펴집니다.
- 확인: EditMode 16개 통과. 플레이에서 속성 3종과 시간 순 장면을 캡처했습니다(`Temp/Shots/v_pull_sheet.png`, `arc_fire_sheet.png`, `arc_other_sheet.png`, `v_flight_sheet.png`). 에디터가 포커스를 잃으면 화면 캡처가 늦게 찍혀서, 같은 호출 안에서 `GameController.Update` → `Camera.Render`로 찍었습니다.
- 남은 것: 실제 속도로 보는 손맛과 소리 확인. `followLength`·`flightBend` 상향 이후 모습은 캡처하지 않았습니다. 같은 적에 5가닥이 겹치면 가산 합성이라 가운데가 많이 밝습니다.

## 9차 요청 (2026-11-23) — 재봉 상자 끌어 놓기·맞닿은 경계 바느질

- [x] **꾹 눌러 끌기:** 판 위 조각이나 목록 줄을 0.28초 누르고 있거나 14px 넘게 끌면 집어 듭니다(`GameUI.HoldTime/DragSlop`).
  - 집은 동안 조각 전체가 반투명(0.62)하게 손끝을 따라옵니다. 손끝은 회전 중심 칸의 가운데입니다. 조각은 Main.uxml `drag-piece`(인벤토리 맨 위 층)에 `BuildPiece`로 한 벌 그리고, 조각·회전·칸 크기가 바뀔 때만 다시 만듭니다. 끄는 중에도 R로 회전할 수 있습니다.
  - 판 위에서는 놓일 칸을 상아색 영역으로 칠하고(`board-ghost.drag`, 못 놓으면 붉은색), 원래 자리는 0.3로 흐려지며 그 조각의 경계 이음은 풀립니다.
  - 떼면 그 칸에 들어갑니다. 손끝 자리에서 칸 자리로 미끄러져 들어가며(`pendingDrop` → `dropFrom`, 0.16초) 반투명이 풀립니다. 못 놓는 자리면 안내를 띄우고, 판 밖이면 취소합니다(`GameController.BeginDrag/DropDrag`).
- [x] **맞닿은 경계 바느질:** 서로 다른 조각이 맞닿은 칸 경계마다 어두운 홈과 건너 잇는 땀 두 개(`join_h/v.png`, `tools/bake_puzzle_tiles.py`)를 그립니다. 등급이 같은 조각끼리 맞닿으면 종이 명암을 달리해 구분합니다.
  - 장착할 때 이웃과 맞닿은 경계가 있으면 바늘이 **그 경계만** 맨 위·왼쪽부터 이어서 꿰맵니다. 경계 한 칸에 두 땀이고, 바늘이 경계를 가로질러 들락날락합니다. 이음(`piece-join` 창 + `join-art` 그림)은 바늘을 따라 한 칸씩 드러나고, 마지막 땀 자리에서 매듭 불티가 튑니다. 바깥 둘레는 이미 꿰매진 채로 둡니다.
  - 이웃이 없으면 지금처럼 둘레를 한 바퀴 꿰맵니다.
- 확인: EditMode 15개 통과. 플레이에서는 리플렉션으로 끌기·놓기를 재현했습니다. 끄는 중 화면 캡처는 `Temp/Shots/drag_mid2_crop.png`입니다. 이음이 순서대로 드러나는 것은 값으로 확인했습니다(t=.25 → 1칸, .4 → 2칸, .6 → 3칸 모두). 못 놓는 자리에 놓으면 배치가 그대로인 것도 확인했습니다. 테스트 후 프로필 배치는 원래대로 되돌렸습니다.
- 남은 것: 실제 마우스로 해 보는 손맛 확인. 에디터가 포커스를 잃으면 프레임이 늦게 찍혀, 바느질 중간 장면은 캡처로 정확히 잡지 못했습니다.

## 7차 요청 (2026-11-23) — 계단이 한 단씩 놓이는 연출·아이템은 탑에서만

- [x] **계단 연출:** 라운드가 끝나면 계단이 꼭대기 문(0번)부터 맨 아래 단까지 한 조각씩 '다라라락' 놓입니다. 조각은 제자리 바로 위(`palette.stairDrop` 18px)에서 내려앉으며 살짝 눌렸다 펴지고, 닿을 때 먼지·빛 부스러기가 일고 효과음 `stairstep`이 납니다(소리 이벤트는 `Combat`이 조각마다 냄). 다 놓이기 전(`rounds.stairsRevealTime` 0.7초)에는 E가 안 됩니다.
  - 값: `rounds.stairPieces` 6, `stairStepDelay` .09초, `stairSettle` .16초 / `palette.stairScale` .3(그림 px → 캔버스 px), `stairRise` 26(한 단 높이), 계단 위치 `stairsOffset` (170, −30).
  - 조각에 라운드 컨셉의 바닥 덮개(정화된 층은 정화 밝기)를 입혀 바닥과 같은 색감이 되고, 바닥 빛은 부드러운 스프라이트로 바꿔 "단단한 원판처럼 보임" 문제를 고쳤습니다. 다 놓인 뒤 문 안쪽 빛이 숨 쉬듯 밝아집니다.
  - 코드: `ArenaRenderer.DrawStairCascade`(`stairPieces`가 비어 있으면 옛 통그림 `stairsSprite`로 그림).
  - 그림: `tools/codex_prompts/stairs_steps_v2.txt`(바닥 타일을 참고 이미지로 줌, 초록 키) → `art_src/raw/stairs_steps_v2.png` → `python tools/bake_stage2_art.py` → `Assets/sprites/stair_0~5.png`. v1(`stairs_steps.png`)은 검은 외곽선·분홍 바늘땀이라 바닥과 따로 놀아 버렸습니다(굽기는 v2가 없을 때만 v1을 씀).
- [x] **아이템은 쉬어가기 탑에서만:** `rewards.eliteItemChance` 0, 상인 품목에서 조각(`piece`) 제거(2차 결정 반영). 테스트 `ItemsOnlyComeFromTheTower`.
- 확인: EditMode 12개 통과. 플레이에서 R1 시간 종료 → 계단이 놓이는 중간·완료 화면 캡처(`Temp/Shots/stairs_v2_*.png`).
- 남은 것: 실제 속도로 본 '다라라락' 느낌과 `stairstep` 소리는 사람 눈·귀 확인 필요. 정화된 층·다른 컨셉 색에서의 계단 색감은 보지 못했습니다.

## 6차 요청 (2026-11-23) — 레벨업 아이콘·피해 숫자 그림 글꼴

- [x] **레벨업 아이콘:** 레벨업 때 몸 둘레 여기저기에서 레벨업 아이콘(Codex `levelup_icon` → `Assets/sprites/levelup_icon.png`)이 차례로 톡 튀어나와 떠오르며 사라집니다. 수·크기·퍼짐은 `visual.levelUpIcons / levelUpIconSize / levelUpIconSpread`.
- [x] **피해 숫자 그림 글꼴:** 숫자를 Codex 로 그린 글자(흰색 + 굵은 검은 외곽선, `0~9 + - !`)로 바꿨습니다.
  - 굽기: `art_src/raw/damage_digits.png` → `python tools/bake_damage_font.py` → 아틀라스 `Assets/Art/Generated/damage_font.png` + 글자 위치 `art_src/fonts/damage_font.json` → 메뉴 `TOD/Setup/1. Texture Imports` 가 JSON 대로 글자 스프라이트(`damage_font_<글자 코드>`)를 잘라 냄(스프라이트 ID 유지).
  - 쓰기: `visual.damageFont` (`chars` ↔ `glyphs`, 높이·간격). `ArenaRenderer.DrawGlyphs` 가 한 줄을 가운데 정렬해 그리고 색은 곱해 물들입니다(피해·전달·피격·회복 색 그대로). 그림에 없는 글자가 섞인 문구(예: 회피!)는 UI 글꼴로 씁니다.

## 5차 요청 (2026-11-23) — 레벨업 연출 강화·체력 회복 하트

- [x] **레벨업:** 흐려서 안 보이던 연출을 바꿨습니다. 발밑에서 초록 빛 기둥이 솟고(`visual.levelUpBeam` 200px), 충격파 고리 두 겹이 퍼지며, 굵은 ▲ 화살표 3개(`levelUpChevrons`)가 몸을 타고 머리 위로 올라갑니다. 몸은 처음 0.3초(`levelUpFlash`) 밝은 초록으로 번쩍였다가 은은한 기운이 남고, 빛 알갱이가 둘레를 돌며 올라갑니다. 글자는 넣지 않았습니다.
- [x] **체력 회복 하트:** 처치 때 일반 3%·정예 15% 확률(`rewards.healChance/healEliteChance`)로 하트가 떨어지고, 다른 드롭처럼 몸으로 빨려 들어 최대 체력의 15%(`healAmount`)를 회복합니다. 하트 그림은 Codex(`tools/codex_prompts/heart_pickup.txt` → `bake_stage2_art.py` → `Assets/sprites/heart_pickup.png`), 바닥에서는 붉은 빛을 두르고 심장처럼 두근거립니다.
- [x] **피가 차는 연출:** 먹으면 주인공 실루엣이 발끝부터 머리까지 붉게 차오르고(파츠 스냅샷 + 절단면으로 수면 아래만 칠함, `healTime` 1.1초) 차오르는 선이 빛나며 거품이 떠오릅니다. `+N` 숫자, 효과음 `heal`. HUD 체력 게이지는 새로 찰 몫이 밝게 깜빡이고, 게이지와 숫자가 그 위로 천천히 차오릅니다(15% 회복 ≈ 0.7초). 피해는 바로 줄어듭니다.
- 테스트 11개 (하트 드롭·회복 추가). 게이지가 차오르는 중간 모습은 캡처가 늦어 화면으로 잡지 못했습니다.

## 4차 요청 (2026-11-23) — 흔들림 제거·선명도·레벨업·실 보너스·등급·리롤·인벤토리·보스 처치·정화

> 사용자 선택: UI 는 DST식 찢어진 종이, 몬스터는 Codex 파츠로 뼈대 리그, 아이템 등급은 목록대로(유니크·레전더리 번쩍), 일렁임은 둘 다 제거.
> 나눠서 진행: 몬스터 리그는 세션 `monster-rig`, 종이 UI·보스 HUD 상단 중앙은 세션 `paper-ui` 가 맡습니다(각자 이 문서에 절을 추가).

- [x] **흔들림 제거:** `PostFX.shader` 의 손그림 보일링(8fps 1px 흔들림)과 욕망 80% 물결 일렁임을 뺐습니다. 욕망 80% 붉은 막은 남김.
- [x] **선명도:** 흐림 원인 두 가지를 고쳤습니다. ① 보일링이 화면을 서브픽셀로 흔들어 전체가 번짐 → 제거. ② 잉크 외곽선 Sobel 이 캔버스(590px) 단위로 샘플해 1080p 에서 두껍고 흐림 → 화면 픽셀 단위. ③ 스프라이트를 3~7배 줄여 그리는데 밉맵이 없어 뭉개짐 → `ProjectSetup` 텍스처 임포트에 밉맵(Kaiser) + 바이어스 −0.6 + Trilinear.
- [x] **레벨업:** 숫자 대신 몸에 초록 기운(파츠 단색 덮기 `visual.levelUpFill`, 발밑 고리, 빛 알갱이 `levelUpRate`, 둘레 빛 `levelUpGlow`, `levelUpTime` 1.6초) + 효과음 `levelup`.
- [x] **실 보너스:** 당길 때 걸린 실이 한 가닥 늘 때마다 한 타 피해 +12% (`hero.strandBonus`, 최대 `strandBonusMax` 60%). HUD 실 줄에 `+N%` 표시.
- [x] **스탯 증강 카드:** 등급이 없으므로 모두 같은 회색.
- [x] **아이템 등급:** 카드 색 = 등급(`gear.rankColors`): 일반 회색, 레어 하늘색, 유니크 노란색, 레전더리 어두운 빨강. 유니크는 빛 줄기가 지나가고, 레전더리는 더 굵은 빛 줄기 + 지날 때마다 테두리가 금빛으로 번쩍(`gear.rankShine`).
- [x] **다시 굴리기:** 증강 창은 선택마다 1번, 쉬어가기 탑 아이템 창은 층마다 1번. 방금 본 카드는 되도록 빼고 다시 뽑습니다.
- [x] **등반 중 재봉 상자(I):** 라운드가 끝났거나(Cleared) 쉬어가는 라운드일 때만 열립니다(전투 정지). 닫을 때(I·Esc·돌아가기) `Combat.RefreshGear` 가 장비 능력치 차이를 바로 반영합니다(피해·충전·최대 체력·실 속성). 하단 안내 `I 재봉 상자 열기`.
- [x] **보스 처치 연출:** 보스가 쓰러지면 바로 정화하지 않고 `Phase.BossDying` (`bossDeath`): 실 고리가 위에서 아래로 감겨 조이고(1.2초) → 하얀 칼빛 두 줄과 함께 섬광·멈춤·흔들림(0.35초) → 종이 조각 세 개로 잘려 밀려나며 떨어지고 종이 부스러기·실 끝이 흩어짐(1.1초) → 보스가 있던 자리에서 정화. 조각은 SpriteFX 의 두 번째 절단면 `_CutPlane2` 로 자릅니다.
- [x] **정화:** 둥근 테두리 선을 없앴습니다. 경계는 노이즈로 꽃잎처럼 흐트러지고(`purify.edgeNoise`, 넓은 `edgeSoftness`), 경계를 따라 상아·청록 꽃잎 빛이 피어오르며(`petalRate`), 가운데에서 큰 빛이 한 번 피었다 집니다(`centerGlow`). 정화된 바닥은 더 밝게(`floorBright` 1.25).
- [x] **갈무리 폰트 굽기:** 공식 배포(github.com/quiple/galmuri v2.40.4)를 받아 비교해 보니 `Assets/Fonts` 의 TTF 와 같은 파일이었습니다. 흐림은 UI Toolkit 이 TTF 를 SDF 로 그려 17px 같은 아무 크기로 늘린 탓이라, 고유 픽셀 크기의 **비트맵 폰트 에셋**을 구웠습니다(`Assets/Fonts/Baked/Galmuri9-10px`, `Galmuri11-12px`, `Galmuri11-Bold-12px`, `Galmuri14-15px`, RASTER_HINTED·점 필터·KS X 1001 한글 2350자 + 게임 문구 미리 구움, 빠진 글자는 실행 중 동적 추가).
  - `python tools/galmuri_charset.py` (글자 목록) → MCP `FontAsset.CreateFontAsset` 로 굽기 → `python tools/snap_ui_fonts.py` 가 USS 를 `-unity-font-definition` 으로 바꾸고 글자 크기를 고유 크기 배수(10 / 12·24·36·48 / 15·30·45·60)로 맞춤. **USS 에 글자 크기를 새로 넣을 때도 이 배수만 씁니다.** 다시 돌리면 이미 바꾼 규칙에 정의가 한 번 더 붙으니 새 규칙만 손으로 맞추세요.
  - 전투 글자(피해 숫자 등)는 코드가 크기를 정하므로 고유 배수가 아닐 수 있습니다(점 필터라 흐리지는 않음).
- 테스트 10개: 실 보너스, 보스 처치 → 정화, 탑 다시 굴리기 추가. 당김 예시 테스트는 보너스를 반영해 타격 수 기준으로 바꿈.

## 종이 UI (2026-11-23) — DST식 찢어진 종이 + 거친 잉크

> 사용자 선택: "DST식 찢어진 종이". 보스 HUD 는 화면 위 가운데, 크게.

- **그림:** Codex 시트 `art_src/raw/ui_kit.png`(프롬프트 `tools/codex_prompts/ui_kit.txt`, 초록 키) → `python tools/bake_ui_paper.py` → `Assets/UI/Paper/`:
  `panel_dark`(어두운 종이 판) · `panel_light`(양피지 판) · `button`(찢어진 띠) · `meter_frame`(속이 빈 잉크 틀) · `card`(바느질 카드) · `seal`(밀랍 인장) · `grain`(게이지 채움용 회색 종이 결, 반복).
  스프라이트 border(9-slice)는 임포터에 넣었고(`panel_dark` 64, `panel_light` 72, `card` 44, `button` 좌우 64·위아래 44, `meter_frame` 좌우 56·위아래 40), USS 에서도 같은 값을 `-unity-slice-*` 로 씁니다. 굵기는 `-unity-slice-scale` 로 맞춥니다.
- **USS 규칙(`Assets/UI/Main.uss`):** 색은 tint(`-unity-background-image-tint-color`)로 물들입니다. HUD 판·방·로비 = 어두운 종이, 대화 상자 = 양피지 + 잉크 글자, 버튼·꼬리표·띠·알림 = 찢어진 양피지(주 버튼은 포도주색), 일시 정지·소리 = 밀랍 인장, 게이지 = 잉크 틀(`.bar-frame` > `.bar-track` + `.bar-ink`) 안에 종이 결 채움. 글꼴은 그대로 갈무리(한글 손글씨 글꼴은 프로젝트에 없음).
- **배치:** 위 가운데 줄은 생존 타이머(top 14) 또는 **보스 HUD**(top 10: 인장 + 이름 띠 32px, 700×70 잉크 틀 게이지) → 그 아래 라운드 띠(top 146). 증강·아이템·상점 창은 1200px, 나머지 대화 상자는 900px.
- **퍼즐 카드:** 바느질 카드를 등급 색으로 살짝 물들이고(`GameUI.PaperTint`), 띠는 진하게 물든 양피지, 돌기는 등급 색 + 잉크 테두리, 홈은 양피지 색. 레전더리 번쩍임은 카드 tint·액자 테두리·돌기 색으로 냅니다(`GameUI.Tick`). 표시 코드만 바꿨고 게임 로직은 그대로입니다.
- **UXML 구조 변경:** `hp-bar`·`desire-bar`·`boss-bar`·`exp-track` 을 잉크 틀로 감쌌고, 보스 HUD 에 `boss-name` 라벨과 인장을 넣었습니다. `GameUI` 가 찾는 이름은 모두 그대로입니다.
- 확인(플레이 캡처 `Temp/Shots/after_*.png`): 로비, 전투 HUD(타이머), 보스 HUD, 증강 창, 탑 아이템 창(레전더리·유니크·레어), 상점, 욕망 제안, 일시 정지 + 알림, 재봉 상자(등반 중), 다락, 결과. EditMode 10개 통과.
- 남은 것: 다락 배경의 `room-shade`가 그림을 거의 어둡게 하지 않는 것처럼 보임(이전부터, 확인만 함). 사람 눈으로 본 마우스 호버·눌림 느낌.

## 3차 요청 (2026-11-23) — 피격·크기·대쉬·드롭·증강·아이템·경험치 바·리그

> 사용자 선택: 피격은 붉게 물듦 + 깜빡, 캐릭터 75%, 스탯 증강 8종, 아이템 12개 새로, 리그는 Unity 계층 + C# 동작.

- [x] **피격:** 흑백(채도 0) 대신 원래 색 위에 붉은 기운(`palette.heroHurt`, 양 `heroHurtAmount`)을 덮고 무적 시간 동안 깜빡입니다.
- [x] **캐릭터 크기:** `visual.heroSize` 0.75 (그림자·잔상 포함). 바늘 비행 높이 `needleVisual.flightLift` 15.
- [x] **대쉬 2칸:** `feel.dashCharges` 2, 한 칸 충전 `feel.dashCooldown` 1.6초(× 대쉬 충전 능력치), 연달아 쓸 때 최소 간격 `dashMinCooldown`. 왼쪽 위 HUD 에 칸 + 차오르는 게이지.
- [x] **경험치·골드 드롭:** 처치하면 초록 경험치 구(최대 3알)와 골드(최대 3닢)가 튀어나왔다가(`rewards.dropPop*`) 몸으로 빨려 들어 회수됩니다(`dropVacuum*`). 빛·꼬리·흡수 반짝임(`fx.pickup`)·효과음(`xp`, `gold`). 라운드가 끝날 때 남은 드롭도 몸으로 날아옵니다.
- [x] **증강:** 스탯 8종(공격력·공격속도·이동속도·최대 체력·사거리·바늘 속도·털실 최대·대쉬 충전), 아이콘은 Codex. 카드에 "지금 → 고른 뒤" 수치와 Lv(고른 횟수). Esc 로 닫고 E 로 다시 열면 같은 선택지.
- [x] **아이템:** 쉬어가기 라운드의 제단을 **탑**(`prop_tower`, 높이 `palette.altarHeight`)으로 바꿈. 상호작용하면 퍼즐 카드 창(세트 색·아이콘·이름·효과·조각 모양·설명)에서 1개를 고릅니다. 조각 12개(혼돈·절망·좌절 × 4) 새로 만듦. 0~2번은 세트 테스트 때문에 모양을 유지.
- [x] **하단 경험치 바:** 메이플식(레벨 칸 · 노란 초록 게이지 · 10% 눈금 · `EXP 현재 / 필요 [퍼센트]`).
- [x] **리그:** 웹에서 구운 rig json 을 읽던 `Rig.cs`·`MiniJson.cs`를 지우고, 원본 파츠 그림으로 씬에 뼈대 계층을 MCP 로 조립했습니다. 동작은 `HeroRig`(C#)가 매 프레임 계산합니다.
  - 반복 동작(idle·run): 뼈마다 `offset + a1·sin(2π(u+p1)) + a2·sin(4π(u+p2))`. 한 번 동작(shoot·pull·dash·hurt·die): 시작 자세 → `peakTime` 최고 자세 → `settleTime` 정리 자세 → 0.
  - 처음 값은 웹 키프레임에서 한 번 맞춘 것입니다(`tools/fit_hero_motion.py`, 원본은 `art_src/rig/hero-quarter.rig.json`, 최대 오차 약 3°). 이후 조정은 `Arena/Hero/Rig` 인스펙터에서 합니다.
  - 회피 통그림 3장 대신 대쉬 뼈 동작 + 떠오름. 대쉬 잔상은 생긴 순간의 파츠 자세를 하늘색 실루엣으로 그립니다.
- 그림(Codex CLI): `tools/codex_prompts/{stat_icons,item_icons,tower,xp_orb}.txt` → `art_src/raw/*.png` → `python tools/bake_stage2_art.py` → `Assets/sprites/{stat_*,item_*,prop_tower,xp_orb}.png`. 경험치 구는 초록이라 자홍 키로 뽑았습니다. 탑 창문(키 색)은 굽기에서 빛 색으로 채웁니다.
- 테스트 7개: 증강 적용(공격속도·사거리·최대 체력), 대쉬 2칸 충전, 드롭 흡수 추가.
- 확인 못 한 것: 사람이 직접 한 플레이, 달리기·쏘기 동작을 웹판과 나란히 비교, 효과음 청취.

## 몬스터 뼈대 리그 (2026-11-23)

> 사용자 선택: "Codex로 파츠 뽑아 뼈대 조립". 몬스터 4종이 통그림 늘이기 대신 뼈대로 걷습니다.

- **그림:** `tools/codex_prompts/enemy_{stalker,charger,shooter,boss}_parts.txt`(참고 = 기존 통그림) → `art_src/raw/enemy_*_parts.png`(초록 키) → `python tools/bake_enemy_parts.py` → `Assets/sprites/enemy_{종류}_{파츠}.png`(23장, 시트의 0.5배) → `TOD/Setup/1. Texture Imports`(이름이 `enemy_`라 아래 가운데 피벗).
  - 스토커: head·torso·uarm·farm·thigh·shin(발 포함). 차저: head·torso·uarm·farm·thigh·shin·foot. 슈터: head·jaw·torso·arm·leg. 보스: head·torso·skirt·uarm·farm(다리 없음, 치마로 미끄러짐).
- **코드:** `Runtime/Rig/BoneRig.cs`(공통: 뼈 배열·`Pose`·`Loop`·`Shot`·`ApplyPose`) ← `HeroRig`(주인공, API 그대로)와 `MonsterRig`(몬스터)가 상속합니다. 뼈는 주인공과 같은 `HeroBone`, 파형은 `Wave/LoopMotion/ShotMotion`을 그대로 씁니다.
  - 걷기 위상 = 실제로 걸은 거리 / `stride`(그림 px). 빨리 가면 발도 빨라지고, 뒷걸음질이면 거꾸로 돕니다. 위상이 1초에 도는 횟수는 `maxStepRate`로 막습니다(차저 돌진 440px/초). 당겨지거나 밀리는 이동은 걷기로 치지 않습니다.
  - 실제 속도로 idle ↔ walk를 섞습니다(`walkFull` 캔버스 px/초에서 100%, `walkFollow`로 부드럽게). 서 있는 슈터는 숨쉬기만 합니다.
  - 행동: 예고 `melee`/`shot`/`dash`(keepEnd) → 돌진 `charge`(걷기 위에 겹침) → 쉬는 동안 마무리 `strike`/`fire`/`brake`(예고의 정리 자세에서 이어 시작). 피격 `hurt`는 `flash`가 새로 켜질 때마다 위에 더합니다.
  - 접지: `feet`(발마다 뒤꿈치·발끝)의 가장 낮은 점을 리그 로컬 공간에서 바닥에 맞춥니다(`groundFollow` 1, 보스 0). 늘이기·회전 계층 아래에서도 맞습니다.
  - `EnemyView`: 종류별 템플릿(`rigs`)을 처음 쓸 때 자기 `Flip` 아래로 복제해 둡니다(뷰 하나에 종류마다 최대 1개). 배율 = `e.height / rig.height`. 늘이기·당김·정예 고리·체력바·바늘·깜빡임(파츠마다 `_Bright/_Sat`, 뒤쪽 팔다리는 `_Fill` 그늘)은 그대로이고, 리그가 있으면 옛 계단식 출렁임은 끕니다. **두 동강(e.cut) 동안만** 통그림 `type.sprite` 두 조각으로 바꿔 그립니다.
- **씬(MCP):** `Arena/Enemies/Rigs`(꺼 둠) 아래 `Stalker/Charger/Shooter/Boss`(MonsterRig + 뼈 계층 + `Art`). 파츠 정렬 순서 10~24, 그래서 `EnemyTemplate`의 체력바를 40·41, 바늘을 45·46으로 올렸습니다. 관절·동작 값은 여기 인스펙터에서 조정합니다.
  - 첫 값: `art_src/rig/enemy_rigs.json`(관절, `tools/enemy_rig_seed.py`가 동작·접지를 써 넣음). `python tools/preview_enemy_rig.py <종류> <동작> out.png [프레임]`이 같은 계산으로 그려 봅니다. **조립한 뒤에는 씬이 원본**이고 json 은 다시 읽지 않습니다.
- 확인: EditMode 10개 통과. 플레이(`StartRun` + 종류별 소환 + AutoPilot)에서 4종 모두 걷기·정렬·좌우 뒤집기·깜빡임·두 동강·정예 고리 확인(`Temp/Shots/rig_*.png`).
- 남은 것: 움직임은 정지 화면과 미리보기 스트립으로만 봤습니다(실제 속도감은 사람 눈 확인 필요). 리그 몸이 옛 통그림보다 좁아 같은 키에서 조금 작아 보입니다(`rig.height`를 줄이면 커짐). 스토커 앞팔 위팔이 가슴 위에 얹혀 관절 공이 보입니다. 두 동강 순간 리그 자세 → 통그림으로 바뀌는 튐. 보스 처치 연출(`DrawBossDeath`)은 여전히 통그림입니다.

## Unity 판 (2026-11-23 포팅 완료)

### 실행
- Unity 6.3(6000.3.19f1)로 프로젝트 폴더를 열고 `Assets/Scenes/Main.unity`를 플레이합니다. 로비 → 등반 시작(Enter) → 전투이며, 조작은 웹판 데스크톱과 같습니다(WASD, 좌클릭 발사·누르고 있기, 우클릭 당기기, Space 대쉬, Esc 일시 정지).
- 저장은 PlayerPrefs의 `tower-of-desire.profile.v1` 키(JSON)를 씁니다. 웹판 브라우저 저장과는 별개입니다. 초기화는 메뉴 `TOD/Debug/Reset Profile`입니다.

### 씬 구성 (모두 MCP로 생성·입력)
| 오브젝트 | 내용 |
|---|---|
| `Main Camera` | 직교 2.95(캔버스 590px 높이), `CameraRig`(캐릭터 추적·맵 경계·정화 줌아웃·흔들림·당기기 킥) |
| `Game/GameDatabase` | **모든 게임 데이터**: 전투장·스폰·주인공·바늘·타격감·적 4종·보상·증강 9종·욕망·세트·조각 7종·다락·상점·이펙트 크기와 수명·실 속성 색·화면 색·문구·효과음. 밸런스는 여기 인스펙터에서 조정합니다. |
| `Game/GameController` | 진행(main.js), `SoundBank`(합성 효과음, `sample`을 넣으면 샘플로 교체), `AutoPilot`(검증용 자동 조작, 평소 꺼짐) |
| `Game/UI` | UIDocument(`Assets/UI/Main.uxml`) + `GameUI` |
| `Arena` | `ArenaRenderer`(render.js). 비전투 화면에서는 꺼집니다. |
| `Arena/Background` | 맵 바탕(`Fill`), 바닥 청크 템플릿(`Chunks/ChunkTemplate`: 바닥 + 등불 3개), 화면 그늘(`Shade`), 불씨 템플릿. `BackgroundView`가 카메라 주변 청크만 복제·재활용하고 컨셉 색을 입힘. 맵 위쪽 벽·아치·테두리는 `ArenaRenderer.DrawMap`이 그림 |
| `Arena/Painter/Slots` | 실·이펙트를 그리는 SpriteRenderer/LineRenderer **템플릿 슬롯**(런타임에 복제) |
| `Arena/Enemies/EnemyTemplate` | 적 템플릿: 그림자·정예 고리·늘이기 계층(Body/Center/Rot/Squash/Unrot/Back/Flip)·두 동강용 BodyA/B·체력바·바늘 4개. `EnemyView.rigs` = 종류별 몸 리그 템플릿(`Arena/Enemies/Rigs/*`, 꺼 둠) |
| `Arena/Hero` | `Rig`(HeroRig) 아래 뼈 24개 계층(`hips/torso/...`, 각 뼈에 `HeroBone` + 그림 `Art`). 피벗·관절 위치는 뼈 Transform, 동작 값은 `HeroRig` 인스펙터. 회피 통그림은 없앴고 대쉬도 뼈 동작으로 그립니다 |
| `Arena/Particles` | 불씨·물방울·스파크·반짝임 ParticleSystem 4개 |

### 코드 (`Assets/Scripts`)
- `Runtime/Sim` — `Combat.cs`(combat.js 1:1), `Profile.cs`(gear.js), `RunState.cs`. Unity 오브젝트에 의존하지 않습니다.
- `Runtime/Rig` — `HeroRig.cs`(동작 계산: 반복 동작은 사인 2개, 한 번 동작은 시작→최고→정리 자세, 발 접지 보정), `HeroBone.cs`, `Affine.cs`
- `Runtime/View` — `ArenaRenderer`, `Painter`(Canvas 호출을 템플릿 슬롯으로), `HeroView`, `EnemyView`, `ParticleFx`, `BackgroundView`, `CameraRig`, `Space`(좌표 변환·슬롯 풀)
- `Runtime/UI/GameUI.cs`, `Runtime/Game/GameController.cs`, `Runtime/Audio/SoundBank.cs`, `Runtime/Debug/AutoPilot.cs`
- `Editor/ProjectSetup.cs` — `TOD/Setup/1~4` 메뉴(텍스처 임포트·플립북 슬라이스, URP 2D 파이프라인+후처리 패스, UI PanelSettings, Player 설정). MCP로 못 만드는 설정·에셋만 다룹니다.
- `Editor/DebugMenu.cs` — 플레이 중 화면 전환·파편 지급·프로필 초기화
- `Tests/CombatTests.cs` — EditMode 테스트 5개(당기기 피해 전달 예시, 세트 판정, 폭주→동화, 증강 3택, 5층 엔딩까지 자동 진행)
- 셰이더 `Assets/Shaders`: `SpriteFX`(밝기·채도·단색 덮기·반평면 절단·원/고리), `LineFX`, `PostFX`(shader.js + 화면 섬광·피격·욕망 테두리)

### MCP 관련 주의
- MCP 서버는 CoplayDev **MCP for Unity**(`UnityMCP`, Window > MCP for Unity에서 서버 시작)입니다. 옛 gamelovers 패키지의 `[TOD patch]`(배열 채우기, `"scene:경로"` 참조)는 없습니다.
- **서버가 안 켜질 때 (2026-11-23):** Start Server는 `uvx`로 서버를 띄웁니다. `uvx.exe`는 `%APPDATA%\Python\Python313\Scripts`에 있고, 이 폴더를 사용자 PATH에 추가했습니다. 에디터는 Unity Hub의 환경 변수를 물려받으므로 **Hub까지 완전히 껐다 켜야** 새 PATH가 적용됩니다. 서버를 밖에서 띄운 경우(`uvx --from "mcpforunityserver==10.3.0" mcp-for-unity --transport http --http-url http://127.0.0.1:8080 --project-scoped-tools`)에는 Start Server(이때는 "Stop Server"로 보임)가 아니라 **Connect** 버튼으로 붙습니다. 실패 기록은 `Library/MCPForUnity/Logs/server-launch-8080.log`에 남습니다.
- **Blender 연결 (2026-11-23):**
  - Blender 5.3에 BlenderMCP 애드온("MCP for Blender" 2.0)을 넣었습니다. 원본은 `C:\Users\MinSung\blender-mcp`(github.com/ahujasid/blender-mcp, 커밋 a5a8acf, 검토 완료)입니다. 이 애드온은 localhost에서만 듣고, 원격 수집과 외부 연동(Poly Haven·Sketchfab 등)은 기본으로 꺼져 있습니다.
  - Unity 쪽 설정(EditorPrefs `BlenderBridgePrefs`): 원본 경로 = 위 폴더, 애드온 폴더 = `%APPDATA%\Blender Foundation\Blender\5.3\scripts\addons`.
  - 쓰는 법: Blender를 켜면 애드온이 127.0.0.1:9876 서버를 자동으로 엽니다. 그다음 `blender_bridge status / run_python / screenshot / import_model`을 씁니다. 애드온을 새로 받으면 원본 폴더에서 `git pull`을 한 뒤 `blender_bridge sync_addon`을 실행합니다.
  - **주의:** Claude 데스크톱 앱은 MSIX 패키지라서, 그 셸이 `%APPDATA%`·`%LOCALAPPDATA%`에 쓴 파일은 앱 전용 사본으로 빠집니다. Unity와 평소 켜는 Blender에서는 보이지 않습니다. 사용자 폴더의 다른 위치나 프로젝트에 두거나, Unity(`execute_code`, `sync_addon`)를 통해 씁니다. 같은 이유로, 위의 uvx PATH 설정이 Claude 셸에서 한 것이었다면 실제 환경에는 없을 수 있습니다.
- 컴포넌트 값·배열·오브젝트 참조는 `execute_code`에서 `SerializedObject`/`FindProperty`로 넣는 방식이 가장 확실합니다(직렬화 이름 사용, `Undo.RecordObject` 후 `ApplyModifiedProperties`, 씬 저장은 `manage_scene save`). 2026-11-23 데이터 입력과 배경 정리는 이렇게 했습니다.
- `execute_code`는 CodeDom(C# 6)으로 돕니다: `Object`는 `UnityEngine.Object`로 적고, 로컬 함수 대신 `System.Func/Action`을 씁니다. `AssetDatabase.DeleteAsset` 같은 패턴은 안전 검사에 막힙니다.
- 스크립트를 고친 뒤에는 `refresh_unity(compile=request)` → `read_console`로 오류를 확인합니다.
- `manage_camera screenshot`은 `output_folder`를 주지 않으면 `Assets/Screenshots`에 저장합니다. 검증 캡처는 `output_folder: "Temp/Shots"`로 둡니다. 플레이 중 캡처 때 MCP 쪽에서 "PlayerLoop ... called recursively" 오류가 콘솔에 찍히지만 게임 오류는 아닙니다.
- 플레이 검증 때 시간 건너뛰기는 `execute_code`로 `GameController.Run.elapsed`를 바꾸고, E는 `GameController.Interact()`로 대신합니다.

### 검증한 것 / 남은 것
- 확인한 것:
  - 자동 조작으로 1→4층 진행: 라운드, 보스, 욕망 흡수, 각성, 조각 획득 알림, 층별 등불 색
  - 증강 대화 상자, 로비, 재봉 상자(미리보기 포함), 예견의 다락 화면
  - EditMode 테스트 5개 통과. 콘솔 오류 없음
- 직접 확인하지 못한 것:
  - 사람이 직접 키보드·마우스로 한 플레이
  - 효과음 청취
  - 상점·욕망·결과 대화 상자 화면 캡처
- 웹판과 다른 점:
  - Canvas `blur`·`shadowBlur` 글로우는 가산 복사본으로 대신했습니다.
  - 실선의 그림자 글로우는 생략했습니다.
  - 물방울 입자는 정사각 빌보드입니다.
  - 모션 감소(`prefers-reduced-motion`) 대응과 통그림 섞기(cels)는 옮기지 않았습니다(웹판에서도 꺼져 있었습니다).
  - HUD 패널이 전투장 위쪽 모서리를 조금 가립니다.

## 웹 프로토타입 (동결, `web/`)

- 개발 서버와 리그 편집은 `node web/server.js` 실행 후 [게임](http://localhost:5173/) 또는 [리그 에디터](http://localhost:5173/rig.html)를 엽니다. 서버는 `/assets/*`를 Unity `Assets/`에서 먼저 찾고, 없으면 `art_src/`(원본 시트·옛 파츠·.blend)에서 찾습니다. 리그 json 은 2026-11-23부터 `art_src/rig/hero-quarter.rig.json`에 있고(서버가 `art_src/`에서 찾음), Unity 판은 더 이상 읽지 않습니다. 웹에서 리그를 고쳐 Unity 에 옮기려면 `python tools/fit_hero_motion.py`로 값을 다시 뽑아 MCP 로 `HeroRig`에 넣습니다.
- `web/index.html`을 파일로 바로 여는 오프라인 모드는 에셋이 옮겨져서 이미지가 깨집니다. 서버로 실행하세요. `node tools/build_offline_game.mjs`는 `web/src/game/offline.js`를 갱신합니다.
- 아래 1~8장과 이 절의 나머지 내용은 웹판을 기준으로 쓴 것입니다(경로의 `index.html`, `src/` 등은 이제 `web/` 아래에 있습니다).
- 프로토타입은 **5층, 층당 3라운드**입니다. 보스를 쓰러뜨려 층을 돌파하고, 마지막 보스 선택 뒤 엔딩을 확인합니다. 사망하거나 일시 정지 메뉴 또는 상점에서 귀환한 뒤 장비를 조합하고 다음 등반을 시작할 수 있습니다.
- 데스크톱은 WASD/방향키, 좌클릭 또는 길게 누르기, 우클릭, Space, Esc를 사용합니다. 터치는 전투장을 눌러 조준·발사하고 화면 아래 이동·당기기·대쉬 버튼을 사용합니다.
- 재봉 상자는 목록에서 조각 선택 → R 또는 회전 버튼 → 판의 기준 칸 선택 순서입니다. 배치된 조각을 다시 선택해 옮기거나 제거합니다. 장비 효과와 다락 강화는 다음 등반을 시작할 때 반영됩니다.
- 저장 범위는 기억의 파편, 획득한 퍼즐 조각과 배치, 영구 강화, 최고 돌파 층입니다. 브라우저의 로컬 저장소 키는 `tower-of-desire.profile.v1`입니다. 진행 중인 등반은 세션 단위이며 새로고침 시 초기화됩니다.
- 기획서 4장은 장르·뷰·주인공과 루프의 초기 정의를 담고 있습니다. 바로 아래 요약과 각 규칙의 구현 값을 이 웹 프로토타입의 1페이지 기획 기준으로 사용합니다.
- 브라우저에서 등반 시작, 실 당기기 다중 타격, 대쉬 효과, 일시 정지, 귀환, 조각 장착 및 리그 로딩을 확인했습니다. 5층 엔딩·증강·욕망 분기는 전투 로직 시뮬레이션으로 검증했습니다. 수동 플레이 밸런스 조정은 남아 있습니다.

---

## 1. 한 줄 요약

수인 재봉사(생쥐)가 사라진 아버지를 찾아 **욕망의 탑**을 오른다.
**인게임 = 뱀서라이크**(층마다 3라운드, 증강 선택), **아웃게임 = 로그라이크**(퍼즐 인벤토리, 영구 성장).
핵심 재미는 **선택 → 리스크 → 피드백**: 실을 언제 당길지, 매듭을 더 묶을지, 보스 욕망을 흡수할지.

| 항목 | 내용 |
|---|---|
| 장르 | 뱀서라이크 + 로그라이크 |
| 뷰 | 쿼터뷰 (프로토타입: 바닥을 세로 압축한 3/4 뷰 + Y 정렬 빌보드) |
| 조작 | WASD 이동 / 좌클릭 바늘 발사 / 우클릭 실 당기기 / Space 대쉬 |
| 루프 | 전투 → 재화(경험치·골드·기억의 파편·퍼즐 아이템) → 성장(증강·영구강화) |
| 차별점 | 무기 종류가 아니라 **규칙을 바꾸는** 성장, 퍼즐 인벤토리, 욕망 수치 관리 |

---

## 2. 핵심 재미 (p3)

| 선택 | 리스크 | 피드백 |
|---|---|---|
| 레벨업 증강 3택 1 | 층 오를수록 욕망 수치 누적 → 관리 실패 시 탑에 동화 | 모아둔 실을 한 번에 당기면 여러 적 동시 타격 |
| 보스 욕망 흡수 여부 | 매듭 쌓일수록 이동속도 감소 | 히트스톱, 데미지 숫자, 화면 흔들림 |
| 실을 언제 당길지 | 털실 다 쓰면 공격 불가 | |

→ 구현 시 피드백 3종(히트스톱·데미지 숫자·셰이크)은 **당기기 타격 수에 비례**해 강해지도록.

---

## 3. 인게임 (뱀서라이크)

### 3.1 층 / 라운드 (p10)
- 층마다 **3라운드**. 3라운드에 **층 보스** 등장 (임시).
- 라운드 클리어 조건 (프로토타입): 라운드 타이머(1R 24초, 2R 28초) 동안 스폰되는 적을 버티고, 남은 적 처치 시 클리어. 3R은 보스 처치 시 클리어하고 남은 하수인이 사라집니다. 라운드 끝에 남은 드롭을 자동 회수합니다.
- 경험치 드롭은 적 등급 비례: **일반 1 / 정예 3 / 보스 10** (임시).
- 층 클리어 → (보스 욕망 흡수 선택) → **상인**(층과 층 사이) → 다음 층.

### 3.2 적 (p11)
| 유형 | 행동 | 구현 메모 |
|---|---|---|
| 추적형 | 다가와서 근접 공격, **공격 전 예고 동작** | 사거리 진입 → 0.45s 웅크림(예고) → 짧은 할퀴기 |
| 돌진형 | **조준선 표시 후 직선 돌진** | 0.7s 조준선 → 0.5s 고속 돌진 → 1.2s 경직 |
| 탄막형 | 거리 유지, **3~5발 산탄** | 선호 거리 260px, 2.2s마다 부채꼴 발사 |
| 층 보스 | HP 50% 이하에서 **패턴 변경**, HP **66%·33%에 하수인 소환** | 1페이즈: 돌진+산탄 / 2페이즈: 원형 탄막+빠른 돌진 |

- 정예: **체력 x1.6, 피해 x1.2** (외곽선 금색).
- 층이 오를수록 체력·피해·이동속도 증가 (구현: 층당 HP +18%, 피해 +10%, 속도 +4%) (임시).
- 적 = 수인들의 욕망이 형상화된 존재 (이름 미정).

### 3.3 무기: 바늘과 실 (p12–14, `hi` 프로토타입 전투 레퍼런스)
```
좌클릭  0.34초 간격으로 바늘 발사. 바늘 자체는 피해를 주지 않음.
        먼저 맞은 적, 벽 또는 최대 사거리 420px 지점에 바늘이 꽂힘.
        5발째에 플레이어 자리에서 그동안 손에 들고 있던 실을 모두 매듭에 고정.
        다음 발부터 새 묶음의 실을 다시 손에 들고 이동.
우클릭  비행 중·바닥·적에게 꽂힌 모든 실을 회수. 실과 교차한 적마다 타격 합산.
        바늘이 꽂힌 적은 자신의 교차 타격에 더해 나머지 타격까지 모두 전달받음.
        피해를 입은 적을 플레이어 쪽으로 0.16초에 걸쳐 감속하며 당김. 최대 34px, 보스 최대 10px.
바늘 속도는 발사 직후 2700px/s에서 사거리 끝 820px/s로 감속합니다(남은 사거리 비율의 제곱).
Space   입력 방향으로 백스텝. 방향키를 떼면 마지막 발사 방향의 반대로 이동.
```
**당기기 피해 = (해당 적의 선분 교차·직접 타격 + 전달 타격) × 실 피해(기본 14)**

- 레퍼런스의 판정 예시. 적 A에게 바늘 한 발이 꽂혀 있고 바닥에 꽂힌 실 두 가닥이 각각 B와 C를 통과하면 총 5타입니다. A는 70, B와 C는 각 28 피해를 받습니다.
- 앞 매듭은 이후 묶음에도 같은 자리에 남습니다. 당기면 모든 매듭이 풀리고 다음 매듭까지 필요한 발사 수를 초기화합니다.

### 3.4 무기 리소스 (p14)
| 리소스 | 규칙 | 선택 |
|---|---|---|
| 털실 | 최대 **6**, 발사마다 1 소모 / 이동 중 **1.05초에 1** 충전, **멈춰 있으면 2배** / 당기면 회수한 실 절반을 올림해 돌려받음 | 멈춰서 감을지, 움직일지 |
| 매듭 무게 | 매듭 1개당 이동속도 **−14%** (최저 **30%**) / 당기면 매듭 전부 풀림 | 더 묶을지, 지금 당길지 |
| 대쉬(회피) | **0.17s** 동안 150px 이동(초반에 몰아서 가는 감속 곡선) + **0.12s** 추가 무적, 쿨 **0.95s** / 대쉬 중 발사 불가, 적과 적 탄환 속도 0.4배 | 피할지, 쏠지 |

### 3.5 욕망 시스템 (p15–18)
- 최대치 기본 **100**. 레퍼런스: 다키스트 던전 스트레스.
- **쌓이는 것**: n층 입장 시 **+5×n** (1층 +5, 5층 +25) / 보스 욕망 흡수 **+20**.
- **줄이는 것**: 욕망 감소 증강(즉시 −15), 상인 아이템(정화 포션), 퍼즐 아이템 효과.
- **버티는 양**: 영구 재화로 최대치 100 → 110 → 120 …

| 단계 (최대치 대비) | 효과 |
|---|---|
| 0~49% | 변화 없음 |
| 50~99% | 화면 가장자리 일렁임, 환청, **상인 가격 상승**(구현: +25%) |
| 100% 도달 | 판정 → **폭주**(부정, 기본) 또는 **각성**(긍정, 낮은 확률 — 구현 25%) |
| 폭주 중 100% 다시 도달 | 탑에 완전 동화 → **등반 실패** |

- 폭주 예: 이동속도 −20%, 털실 충전 느려짐(−40%). 폭주 후 수치는 70%로 리셋 (구현 해석).
- 각성 예: 욕망 수치 절반 감소, 실 데미지 +20%.

### 3.6 보스 욕망 흡수 (p16)
| 욕망 | 효과 (규칙 바뀜) | 대가 |
|---|---|---|
| 집착 | 바늘 꽂힌 적이 죽으면 실이 가장 가까운 적에게 옮겨 붙음 | 털실 최대 −2 |
| 분노 | 매듭 3개 이상일 때 당기면 데미지 ×2 | 받는 피해 +20% |
| 갈망 | 적 처치 시 체력 소량 회복(+1) | 포션 효과 −50% |

흡수 시 욕망 **+20**. 거절하면 욕망 변화 없이 다음 층. 보스 처치 시 미획득 욕망 중 하나를 무작위로 제시합니다. 세 종류를 이미 흡수한 경우 실 피해 +4를 주는 ‘실에 스민 잔향’을 제시합니다.

### 3.7 증강 (p19) — 레벨업 시 3택 1, 규칙형 비중 높게
| 수치형 | 규칙형 |
|---|---|
| 바늘 발사 속도 +15% | 벽에 맞은 바늘이 한 번 튕김 |
| 실 데미지 +4 | 대쉬한 경로에 실 한 가닥 깔림 (경로를 지나는 적에게 실이 걸림) |
| 털실 최대 +2, 충전 +20% | 매듭이 5발이 아니라 4발마다 생김 |
| 매듭 감속 −30%, 대쉬 쿨 −20% | 당긴 뒤 0.5초 동안 실이 남아 한 번 더 당기기 가능 |
| 욕망 수치 즉시 −15 | |

- 구현: 규칙형 가중치 2, 수치형 1. 규칙형은 중복 획득 불가, 수치형은 중복 가능.
- 경험치 곡선 (임시): 다음 레벨 필요 = 5 + 3×(레벨−1).

---

## 4. 아웃게임 (로그라이크)

### 4.1 퍼즐 인벤토리 '재봉 상자' (p20–22)
- 인벤토리 = 퍼즐판(기본 **6×4**, 영구강화로 확장), 아이템 = 폴리오미노 퍼즐 조각(아이템마다 모양 다름). 방어구 없음.
- 색 = 세트: **혼돈(분홍) / 절망(청록) / 좌절(노랑)**.
- **붙어있다** = 변끼리 맞닿음(4방향). 꼭짓점만 닿으면 X (임시). 같은 색 조각들의 **연결 그룹 크기 중 최대값**을 세트 수로 사용 (구현 해석).

| 세트 | 색 | 활성화 숫자 |
|---|---|---|
| 혼돈 | 분홍 `#E89BB7` | 2·4·6·8·10 |
| 절망 | 청록 `#8CC7BE` | 3·6·9 |
| 좌절 | 노랑 `#E3C46B` | 1·3·5 |

예: 혼돈 3 → 2세트, 절망 2 → 꺼짐, 좌절 1 → 1세트.
세트 효과 내용은 원문 미정 → 프로토타입 임시값: 혼돈=실 데미지 +2/단계, 절망=털실 최대 +1/단계, 좌절=이동속도 +5%/단계.

- **등급 코스트**: 일반 1 / 레어 2 / 유니크 3 / 레전더리 4. 판 위 코스트 합 한도 **30** (칸 확장 시 +2씩). 세트 개수 제한은 없음. (p22 노트: '등급 개수 최대치'를 코스트 합 한도로 해석)

### 4.2 영구 성장 '예견의 다락' (p23–24)
- 영구 재화 **기억의 파편** 소모 → 마녀 **모이라**에게 "미래를 읽는다" → 예 → 화면 번쩍 → 강화.
- 강화 3종 (비용은 임시):
  1. **칸 늘리기**: 6×4 → 7×5 → 8×6, 코스트 한도 +2/단계
  2. **가로 줄 강화**: 두 줄 단위, 그 줄 위 퍼즐 능력치 +10%
  3. **욕망 최대치**: +10/단계

### 4.3 재화 (p25)
| 구분 | 재화 | 획득 | 사용처 | 등반 종료 시 |
|---|---|---|---|---|
| 영구 | 기억의 파편 | 보스·정예 처치, 층 클리어 | 예견의 다락 | 유지 |
| 소모 | 골드 | 적 처치 | 상인 | 소멸 |
| 소모 | 경험치 | 적 처치(등급 비례) | 레벨업→증강 | 소멸 |
| 장비 | 퍼즐 아이템 | 드롭, 상인 | 재봉 상자 | **미정** → 프로토타입: 유지 |

### 4.4 상인 '단추' (p26)
- 층과 층 사이 등장. 퍼즐 아이템·포션(HP)·정화 포션(욕망 −20)·버프 판매.
- **타임 세일**: 상점 진입 시 1개 품목 50% 할인, 20초 지나면 종료 (시간/할인율 원문 미정 → 임시).
- 욕망 50% 이상이면 가격 +25%.
- 각 층 상점에서 네 품목을 각각 한 번 구매할 수 있습니다. 기본 가격은 회복 포션 14, 정화 포션 19, 퍼즐 조각 23, 실 피해 버프 28 골드입니다.

---

## 5. 비주얼 / 애니메이션 가이드 (p7–8)
- 팀 버튼 풍 고딕 + 2D 종이 질감 컷아웃 (레퍼런스: 돈스타브 투게더, 유령 신부)
- 일정 굵기의 거친 검은 외곽선, 캐릭터는 귀엽고 분위기는 음산. 낮은 채도·명도.
- 팔레트(임시): `#16131B` `#4A3D50` `#E89BB7` `#8CC7BE`
- **2.5D 쿼터뷰 SD**: 앞서 생성한 45° 생쥐 원본의 둥근 눈과 입 없는 주둥이를 씁니다. 몸통을 압축해 약 2등신으로 맞추고 가까운 팔다리와 먼 팔다리의 스케일·명암·높이를 따로 잡았습니다. 전투장 앞쪽으로 이동할수록 캐릭터와 그림자가 조금 커집니다.
- **관절과 접지**: 이미지 파츠 노드 19개와 골반 중심축 1개. 허리와 양쪽 다리가 골반에서 갈라지므로 상체를 기울일 때 발이 함께 끌려가지 않습니다. 어깨·팔꿈치·손목·무릎·발목의 겹침을 늘리고 꼬리 세 마디의 끝을 둥글게 잘라 굽힐 때 이음새를 덮습니다. `feet`는 양발 밑창과 각 발의 바닥 깊이를 기록하며 달리기와 당기기 때 접지에 사용합니다.
- **애니메이션**: 달리기, 발사, 당기기, 백스텝의 관절 키를 연속 보간합니다. 전투에서는 자세가 바뀔 때 짧게 섞고, 이동 중 발사하면 달리기 하체를 합성합니다. 대쉬(회피) 중에는 리그 대신 Codex로 만든 회피 통그림 3프레임(도약 → 공중 회피 → 착지 슬라이드)을 그리고, 잔상은 하늘색(`#6cc8ff`) 실루엣 한 가지로 통일했습니다.
- **실 속성**: 재봉 상자에서 가장 높은 단계의 세트가 실의 속성이 됩니다(동률이면 연결 크기). 혼돈 = 분홍 가시 실과 불씨, 절망 = 청록 물결 실과 물방울·파문, 좌절 = 노랑 번개 실과 스파크, 세트가 없으면 기본 분홍 실. 시각 효과만 바뀌고 규칙은 같습니다.
- **발사·당기기 연출**: 발사 시 손 앞 섬광과 바늘 문양, 비행 중 속도에 비례하는 혜성 꼬리와 바늘 늘임, 바닥에 꽂히면 떨림, 적에게 꽂히면 가위 베기 섬광. 당기면 히트스톱 동안 실이 팽팽하게 떨리다 가속하며 감겨 들어오고, 적은 당김 방향으로 늘어나며 끌려옵니다. 카메라가 주인공 쪽으로 튕기고 화면 섬광, 충격 링, `N HIT` 표시가 붙습니다.
- **VFX**: Blender — 명중 섬광, 실 당기기 파열, 하늘색 대쉬 리본·회피 돌풍, 바늘 혜성 꼬리, 발사 섬광, 당기기 충격 링, 보스 욕망 파동, 각성과 강화에 사용하는 바느질 파동. Blender에서 투명 PNG를 출력하고 Canvas에서 수명·회전·크기·잔상·가산 합성을 적용합니다. 브라우저에서 모션 감소를 켜면 화면 흔들림, 배경 입자, 효과 세기가 줄어듭니다.

---

## 6. 프로토타입 구조 (이 저장소)

```
index.html            게임 화면과 메뉴 마크업
rig.html              캐릭터 리깅 에디터 (파츠 피벗/부모/각도, 애니메이션 키, 저장)
server.js             정적 서버 + POST /api/save (리그 JSON 저장) — `node server.js` → http://localhost:5173
src/
  rig/runtime.js      리그 로딩·포즈 계산·그리기 (게임/에디터 공용)
  game/main.js        입력·화면·오디오·등반 진행 연결
  game/combat.js      전투·적 행동·라운드·증강·욕망
  game/gear.js        보드·세트·저장
  game/render.js      쿼터뷰 투영, 캐릭터, VFX
  game/style.css      화면 스타일과 모바일 조작 UI
assets/
  raw/                원본 시트 및 hero_quarter_atlas.png
  sprites/            크로마키 제거 후 자른 파츠/적/아이콘 PNG
  rig/hero-quarter.rig.json   게임과 에디터에서 쓰는 리그
  rig/hero.rig.json           초기 모델 (rig.html?legacy=1로 열기)
  vfx/tower-vfx.blend        편집 원본, 효과별 5개 씬
  vfx/*.png                   실제 게임이 로드하는 Blender 렌더 (흰색 텍스처는 실행 중 속성 색으로 칠함)
  vfx/fx_*.png                Codex 이펙트 시트에서 자른 가산 합성용 텍스처 (혼돈·절망·좌절·가위·문양·당김)
  sprites/hero_dodge_{1,2,3}.png  Codex로 만든 회피 통그림
  ref/                기획서에서 뽑은 컨셉 이미지 (UI 초상화로 재사용)
tools/
  make_quarter_rig.py   PNG 파츠와 리그 재생성 (Pillow, NumPy)
  render_vfx.py         Blender 씬과 투명 PNG 재생성
  bake_codex_art.py     Codex 시트 자르기: `vfx`(검은 배경 → 알파) / `dodge`(크로마키 → 3프레임)
  codex_prompts/        초기 이미지 생성용 원본 프롬프트
```

### 리그 데이터 포맷 (`hero.rig.json`)
```jsonc
{
  "parts": [ { "id": "torso", "img": "hero_torso.png",
               "parent": null,           // 부모 파츠 id
               "pivot": [x, y],          // 파츠 이미지 안의 할핀 위치(px)
               "attach": [x, y],         // 부모 이미지 안에서 이 파츠가 붙는 위치(px)
               "z": 0, "scale": 1, "flipX": false, "tint": null } ],
  "anims": { "idle": { "fps": 12, "loop": true, "length": 1.0,
              "keys": { "<partId>": [ [t, deg], ... ] } } }
}
```
- 각도는 부모 기준 상대 회전(도). 런타임은 `stepFps`로 t를 양자화 → 키 사이 보간 여부는 `"interp": "step" | "linear"`.
- 필요한 애니메이션: `idle`, `run`, `shoot`, `pull`, `dash`, `hurt`, `die`.

### 캐릭터 및 VFX 제작

- 최종 캐릭터 시트는 내장 이미지 생성 도구로 제작했습니다. 프롬프트의 핵심 조건은 기존 종이 질감과 재봉사 의상을 유지하고, 오른쪽으로 45° 돌아 양쪽 눈이 보이며, 둥근 호박색 눈과 입 없는 주둥이, 꼬리의 뿌리·1/3·2/3에 황동 관절, 단색 녹색 배경을 사용하는 것이었습니다.
- `python tools/make_quarter_rig.py`로 지정한 파츠를 자르고 기준 리그를 생성합니다. 리그 에디터로 수동 수정한 내용이 있으면 재생성 전에 JSON을 별도 보관합니다.
- `blender --background --python tools/render_vfx.py -- <프로젝트 절대 경로>`로 Blender 씬과 384×384 RGBA PNG 아홉 장을 생성합니다. Codex 원본은 `tools/codex_prompts/dodge.txt`, `vfx.txt` 프롬프트로 `assets/raw/`에 만든 뒤 `python tools/bake_codex_art.py vfx|dodge`로 자릅니다. 실행 에디터에서 애니메이션과 피벗을 확인할 수 있습니다.

<details>
<summary>최종 파츠 시트 이미지 생성 프롬프트</summary>

> Precise image edit of the provided game part atlas. Keep the 1536x1024 horizontal layout fitted naturally, all 11 loose paper-cut doll pieces in the same rows and positions. Change the 45-degree three-quarter view mouse face to innocent and kind: two round open honey-brown eyes, tiny highlights and gentle faint eyebrows, no stern or angled brow. **Mouthless design**: the entire pink muzzle below the round nose is completely smooth fur, no mouth opening, no smile, no mouth line, no lip line, no cheek line resembling a mouth, no teeth. Keep round pink nose, whiskers and youthful face. Keep rich dark burgundy coat, all brass pivot rivets. Tail bottom left remains a continuous long pink curved part but now has three small gold pivot rivets along its spine at root, one-third and two-thirds. All pieces sit on a perfectly flat solid chroma key green #00FF00 background (even the holes in the sewing needle). No shadows, no gradient, no text, no guides. Precise sharp black outlines and paper grain within the parts.

</details>

---

## 7. 정해야 할 것 (p27 + 구현 중 생긴 질문)
- [ ] 정식 1P GDD 확정 (이 문서 요약을 프로토타입 기준으로 사용)
- [ ] **바늘 재공격 규칙** (원문 끊김) — 현재 `hi` 레퍼런스대로 가닥마다 교차 타격 집계, 바늘이 꽂힌 적에게 전체 타격 전달
- [ ] 라운드 클리어 조건 (현재: 타이머 생존 + 잔여 적 처치)
- [ ] 욕망 누적량, 폭주/각성 효과·확률(현재 25%), 폭주 후 리셋값(현재 70%)
- [ ] 세트 종류와 세트별 효과 (현재 임시 3종), 절망·좌절 활성화 숫자
- [ ] '붙어있다' 판정 — 최대 연결 그룹 vs 같은 색 전체 개수
- [ ] 퍼즐 아이템이 등반 종료 시 유지되는지
- [ ] 타임 세일 시간/할인율
- [ ] 주인공 종족·이름, 수치 밸런스, 플랫폼, 타깃

### 임시 명칭
욕망의 탑(제목) · 예견의 다락(영구 성장 건물) · 모이라(마녀) · 재봉 상자(퍼즐 인벤토리) · 폭주/각성 · 단추(떠돌이 상인)

---

## 8. 2026-11-19 업데이트 — 타격감 · VFX · 플랫 아트 · 셰이더

### 아트 파이프라인 (ChatGPT 웹 → 크로마키 → 리그)
- `assets/raw/hero_flat_atlas.png`: 플랫·2.5등신 파츠 아틀라스 (기존 아틀라스와 같은 배치). `python tools/make_quarter_rig.py flat` 로 파츠 분할 + `assets/rig/hero-quarter.rig.json` 재생성. 옛 할핀 좌표는 조각 박스 내 상대 위치로 자동 이전, 다리 ×1.38 연장(`LEG`), 발 접지 높이는 FK로 자동 계산.
- 예전 스프라이트/리그 백업: `assets/sprites/_old_quarter/`.
- 회피 3프레임: `assets/raw/hero_flat_dodge.png` → `python tools/bake_codex_art.py dodge assets/raw/hero_flat_dodge.png`.
- 통그림(전신 키포즈) 레퍼런스: `assets/raw/hero_pose_locomotion.png`, `hero_pose_combat.png` → `assets/ref/poses/pose_*.png` (12장).

### 모션: 통그림 비교 + 통그림 섞기 (`rig.html` → "통그림 비교")
- 레퍼런스를 리그 위에 반투명으로 겹쳐 보고, **자동 맞춤**(`src/rig/posefit.js`)이 실루엣 IoU + 색 영역 IoU + 접지 제약으로 관절각을 찾는다. 결과를 보고 손으로 미세 조정 후 저장.
- **전 클립 통그림 맞춤**: idle/run/shoot/pull/hurt 키를 통그림 박자로 재작성 (run 후반은 다리 교대 + 팔 흔들림 반전).
- **통그림 섞기 (cels)**: 리그 JSON `cels` + `src/rig/editor.js`의 `CEL_PLAN`으로 특정 구간을 전신 그림으로 교체하는 기능. 현재 쓰는 구간 없음 — 기존 통그림은 리그보다 머리가 약 1.27배 커서 교체 순간 머리가 커 보였다. 리그 비율에 맞춘 통그림을 새로 뽑으면 다시 켤 수 있다. 회피(Space)는 별도의 플랫 통그림 3프레임.

### 타격감 (`src/game/combat.js` 상단 상수)
- 바늘: 40ms 급가속 후 사거리 끝에서 무겁게 감속 (`NEEDLE_SPEED`), 발사 반동 — 주인공이 뒤로 밀렸다 튕겨 돌아옴 + 카메라 킥 (`RECOIL`).
- 박힘: 35ms 히트스톱, 적이 바늘 방향으로 밀림, 바늘이 파고들었다 튕겨 나옴, 실이 퉁기듯 떨리다 팽팽해짐 (`STICK`).
- 당기기(그웬 풍): 실이 칼날 광선으로 변해 대상을 관통, 흰 임팩트 프레임(히트스톱 동안), 초승달 베기 + 가위 X 스닙 + 렌즈 섬광, 적 스프라이트가 칼선 따라 **두 동강**으로 벌어졌다 붙음, 처치 시 반쪽이 미끄러지며 떨어짐 (`CUT`).

### Blender 플립북 VFX (`tools/render_flipbooks.py`)
- `blender -b -P tools/render_flipbooks.py -- <프로젝트 경로> [이름...]` → `assets/vfx/flip/<name>_core.png`(흰 코어) / `_rim.png`(속성 색으로 곱해 쓰는 회색 외곽), 메타 `src/game/flipbooks.js`.
- puncture(박힘), slash(초승달 베기), snip(가위 X), flash(섬광), muzzle(발사), thunk(바닥 박힘). 프레임마다 파편·칼날 형태가 실제로 변하고, 런타임은 페이드 없이 프레임 단위로 재생.

### 후처리 셰이더 (`src/game/shader.js`, `?fx=0` 으로 끔)
- 유령 신부: 채도 낮춤, 청회색 그림자 / 바랜 분홍·상아 하이라이트, 떠 있는 검정.
- 굶지마: 종이 섬유결, 거친 잉크 외곽 덧칠(Sobel), 8fps 손그림 보일링, 비네트(욕망 수치가 높을수록 붉게 조여 옴), 12fps 필름 그레인·촛불 깜빡임.
- 아트는 플랫(질감 없음)으로 두고 질감·톤은 셰이더가 담당.

### 달리기 절뚝임 수정 (2026-11-19)
- 원인: ① 통그림 자동 맞춤이 박자마다 따로 맞춰져 좌우 다리·몸 높이가 어긋남, ② 다리 연장 후 뒷다리가 12% 짧아 뒷발로 디딜 때 몸이 더 꺼짐.
- `python tools/symmetric_run.py` 가 run 클립을 생성: 뒷다리 = 앞다리 곡선을 반 박자 늦춘 것 + 보정값(`FAR_OFFSET`), 뒷발 접지 깊이 `FAR_DEPTH = -23`. 뒷다리 길이는 앞다리와 같게(`make_quarter_rig.py`).
- 결과: 앞발/뒷발 접지 시간 8:8 프레임으로 같고, 두 걸음의 몸 높이 차 ≤ 약 5 리그 단위(화면 0.5px).
- run 은 에디터의 "전 클립 통그림 맞춤" 대상에서 뺐다.
- 몸 흔들림 축소: run 에서 골반 회전 0, 몸통·머리 고정 기울기(회전하면 큰 머리가 지렛대처럼 흔들림). 접지 보정은 `rig.data.groundDamp.run = 0.35` (런타임 `groundedMatrices(rig, pose, base, clip)` 가 사이클 평균 기준으로 35%만 적용). 머리 흔들림 좌우 26→2, 상하 21→7 리그 단위. 발은 최대 약 8단위(화면 0.8px) 파묻히거나 뜰 수 있음.

### 상체/하체 분리 (2026-11-19)
- 하체 파츠: `assets/raw/hero_flat_lower.png` (ChatGPT — 골반[허리띠+바지 엉덩이, 할핀 3개], 앞 코트 자락 근측/원측).
- `python tools/add_lower_body.py` → 현재 리그에 끼워 넣음(애니메이션 유지, 재실행 가능). 계층: `hips → pelvis → 허벅지…`(하체), `hips → torso → 머리·팔·앞자락`(상체). 허리 위아래가 따로 회전.
- 조정값은 스크립트 상단: `PELVIS_WIDTH`, `PELVIS_TOP`, `THIGH_WORLD`(다리 길이), `SKIRT_*`. 버클도 황동색이라 할핀 검출은 "가장 아래 두 개"를 다리 할핀으로 씀.
- 리그 전체를 다시 만들 때 순서: `make_quarter_rig.py flat` → `add_lower_body.py` → `symmetric_run.py` (달리기 대칭 보정 자동 재계산, `tools/rigfk.py` = 파이썬 FK).
- 하체 추가 전 리그 백업: `assets/sprites/_old_quarter/hero-quarter.before-lower.rig.json`.
- ChatGPT 무료 플랜 이미지 한도에 걸림(2026-11-19 기준 23시간 후 재설정).

### v3 캐릭터 — 통그림 비율로 전면 교체 (2026-11-19)
- 기준: `assets/raw/hero_pose_locomotion.png` (사용자 확정 룩). 큰 얼굴 + 속눈썹, 가는 상체, 겉옷처럼 걸친 코트, 치마, 짧은 부츠.
- 아트: `assets/raw/hero_v3_atlas.png` (Codex, 15조각 — ChatGPT 무료 한도로 Codex 사용), 회피 `assets/raw/hero_v3_dodge.png`.
- `python tools/make_v3_rig.py` (`--preview <png>` 로 조각·할핀 검출 확인) → `assets/sprites/hero_v3_*.png` + 리그. 할핀(황동 점) 자동 검출로 관절 결정. 이어서 `python tools/symmetric_run.py`.
- 코트 레이어: `coat_shoulders`(깃·어깨, 몸통 위) · `coat_front_near`/`coat_front_far`(앞자락, 어깨에서 늘어짐) · `coat`(뒷자락). 앞자락·치마는 뒷자락 흔들림을 작게 따라감(2차 동작).
- 비율 조정값: `HEAD_SCALE 1.74 / LEG_SCALE .5 / ARM_SCALE .72` → 머리 55% · 몸통 30% · 다리 15% (통그림 대기 포즈 측정). 키는 `TARGET_HEIGHT 960`.
- 모션: idle = 손으로 만든 숨쉬기, run = 대칭 생성, shoot/pull/hurt = 통그림 자동 맞춤(끝 자세는 기본 자세). 바늘은 자동 맞춤에서 ±20°로 고정(가늘어서 실루엣으로 방향을 못 읽음).
- 이전 리그 백업: `assets/sprites/_old_quarter/hero-quarter.before-v3.rig.json`.
- 통그림 섞기(cels)는 지금 비율이 통그림과 맞으므로 다시 켤 수 있음(`CEL_PLAN`) — 아직 꺼져 있음.

### v3b — 목 없는 머리 · 몸통에 씌우는 코트 · 레이어 정리 (2026-11-19)
- `assets/raw/hero_v3b_parts.png` (Codex): 목 없는 머리, 코트 몸판(앞이 뚫려 조끼가 보임, 어깨 할핀 2개), 허리 아래 밑단 근측/원측. `make_v3_rig.py` 가 있으면 자동으로 교체 사용.
- 코트 몸판은 양 어깨 할핀을 몸통 어깨 할핀에 겹치는 닮음 변환(크기·각도 자동)으로 몸통에 씌움 → 몸통이 굽으면 같이 굽는 "입은 옷".
- 머리: 턱 밑 할핀 위치만 쓰고 그림에서는 지움(`erase_pins` + `trim_chin`), 몸통의 목 토막도 잘라냄. 깃 안쪽으로 `NECK_SINK = 32` 만큼 내려 꽂음.
- 레이어(뒤→앞)는 `make_v3_rig.py` 의 `Z` 표: 꼬리 · 뒷자락 · 뒤팔 · 뒤 밑단 · 뒷다리 · 앞다리 · 치마 · 조끼 · 앞 밑단 · 코트 몸판 · 머리 · 앞팔(바늘은 앞팔과 손 사이).
- 백업: `assets/sprites/_old_quarter/hero-quarter.before-v3b.rig.json`.
