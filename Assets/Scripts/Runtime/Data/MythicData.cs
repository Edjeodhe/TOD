// 30차: 아버지의 도안(신화) 고유 능력 공통 값. 값은 코드에 두지 않고 씬 GameDatabase.mythic 에 MCP 로 넣는다.
// 도안마다의 능력은 PieceDef.trait(능력 id) + traitArgs(수치) + traitText(문구). 처리는 Sim/CombatMythic.cs, 그림은 View/MythicView.cs.
//
// trait id 와 traitArgs 순서 (붉게 물든 도안은 같은 id 에 더 센 수치):
//   fatherCut     재단선     [0] 대기(초) [1] 피해(공격력 배) [2] 그은 뒤 잘리기까지(초) [3] 선 둘레 폭(px)
//   fatherThimble 골무 받기  [0] 대기 [1] 막는 시간 [2] 맞받아치기 피해(공격력 배)
//   fatherCase    빈 바늘집  [0] 대기 [1] 지속 [2] 연사 배율
//   fatherGlasses 고쳐 쓰기  [0] 대기 [1] 지속 [2] 적·탄 속도 배율 [3] (상시) 적 공격 준비·보스 예고가 길어지는 초
//   fatherHoop    수놓기     [0] 가장 작은 넓이(px²) [1] 기본 피해(공격력 배) [2] 넓이 한 단위당 더하는 배 [3] 넓이 한 단위(px²) [4] 묶는 시간 [5] 다시 수놓기까지(초)
//   fatherSpool   되감기     [0] 대기 [1] 반경(px) [2] 묶는 시간 [3] 앞으로 모으는 거리(px)
//   fatherName    이름 새기기 [0] 대기 [1] 지속 (맞닿은 세트 하나를 최대 단계로, 8개 새 능력 포함)
using System;
using UnityEngine;

namespace TOD
{
    [Serializable]
    public class MythicConfig
    {
        [Header("색")]
        public Color core = new(1f, .86f, .52f, 1);     // 금빛 실
        public Color glow = new(1f, .7f, .32f, 1);      // 번짐
        public Color shade = new(.08f, .05f, .1f, .55f); // 대기 중 칸 가림 · 안경 화면 덮개
        [Header("HUD 칸 (Main.uxml mythic-skill)")]
        public string ready;                  // 준비됐을 때 칸 아래 글자 (예: "준비")
        public string seconds;                // 대기 중 남은 초 ("{0}")
        public string passive;                // 상시 능력 도안 칸 글자 (예: "상시")
        public string blocked;                // 골무가 막을 때 머리 위 글자 (예: "막음")
        public string noSet;                  // 이름 없는 수틀: 맞닿은 세트가 없을 때 알림
        public string borrowed;               // 이름 없는 수틀: 빌렸을 때 알림 ("{0}의 이름을 새겼다")
        public string sewn;                   // 수놓기가 터질 때 글자
        [Header("연출")]
        public float flashTime = .25f;        // 능력을 쓸 때 화면 번쩍임
        public float shake = 6;               // 능력을 쓸 때 흔들림
        public float cutLength = 1400;        // 재단선 가장 긴 길이 (전투장 px, 벽에 먼저 닿으면 거기까지)
    }
}
