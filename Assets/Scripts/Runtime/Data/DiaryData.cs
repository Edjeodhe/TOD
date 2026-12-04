// 15차: 아버지의 일기 데이터. 값은 씬 GameDatabase 의 diary 에 MCP 로 넣는다 (코드에는 빈 필드만).
using System;
using UnityEngine;

namespace TOD
{
    // 일기 조각 하나 = 층 하나. floor 층을 처음 돌파하면 풀린다.
    [Serializable] public class DiaryEntry
    {
        public int floor;
        public string title;                  // 쪽지 머리 (예: "첫째 장")
        [TextArea(2, 8)] public string[] lines;   // 본문 줄 (4~5줄)
        public string absorbedLine;           // 그 층 보스 욕망을 흡수했을 때의 마지막 줄
        public string refusedLine;            // 거절했을 때의 마지막 줄
        public float tilt;                    // 게시판에 꽂힌 기울기 (도)
        public int readShards;                // 17차: 처음 읽으면 받는 기억의 파편
        public int patternKind = -1;          // 22차: 이 장의 '아버지의 도안'(신화 등급) 종류 = 보스 욕망을 거절한 모습, -1 = 없음
        public int patternTainted = -1;       // 22차: 그 층 보스 욕망을 흡수했을 때의 '붉게 물든 도안' 종류 (-1 = 거절 모습과 같음)
        [Range(0, 1)] public float blood;     // 18차: 쪽지에 묻은 피 (0 깨끗 ~ 1 흠뻑). 핏자국 수와 진하기
        public Color ink;                     // 18차: 본문 잉크 색 (알파 0 = USS 기본색). 뒤로 갈수록 핏빛
    }

    [Serializable] public class DiaryConfig
    {
        public DiaryEntry[] entries;
        public string boardTitle, boardSubtitle;   // 게시판 머리글 (23차: 부제는 화면에 쓰지 않음)
        public string lockedText;                  // 찢긴 빈 쪽지 문구 ({0} = 층)
        public string newTag;                      // 새 조각 표시
        public string undecidedLine;               // 아직 흡수/거절을 고르지 않은 층의 마지막 줄
        public string closeText, readHint;         // 닫기 버튼, 쪽지를 누르라는 안내
        public string noticeText;                  // 새 조각 알림 ({0} = 새로 찾은 조각 수)
        public string lobbyButton;                 // 허브 전 임시 로비 버튼 문구
        public bool showLobbyButton;               // 허브 게시판이 ShowDiary 를 부르면 끈다
        public float noticeDuration;               // 알림이 떠 있는 초
        public Color absorbedInk, refusedInk, undecidedInk;   // 마지막 줄 잉크 색
        public string rewardShards;                // 17차: 처음 읽었을 때 알림 ({0} = 파편)
        public string rewardPattern;               // 17차: 도안이 풀렸을 때 알림 ({0} = 조각 이름)
        public string rewardLine;                  // 17차: 쪽지 아래 보상 줄 ({0} = 파편, {1} = 도안 이름)
        [Header("22차 신화 도안 고르기 (쪽지 크게 읽기)")]
        public string mythicCarry, mythicCarried;  // "이 도안을 들고 가기" / "들고 가는 중 (누르면 내려놓기)"
        public string mythicTaintedTag;            // 붉게 물든 모습일 때 이름 앞 꼬리표 (예: "붉게 물든")
        [Header("29차 도안 자세히 보기 (쪽지 뒤에 숨은 조각이 나오고, 가져가면 자리가 빈다)")]
        public string revealHead;                  // 쪽지 머리 ("쪽지 뒤에 끼워져 있던 것")
        public string revealRank;                  // 등급 줄 ({0} = 신화 등급 이름)
        public string revealTake, revealPutBack, revealBack;   // 가져가기 / 제자리에 끼워 두기 / 돌아가기
        public string revealCarrying;              // 가져간 뒤 빈 자리 아래 문구
        public string revealSwap;                  // 다른 장의 도안을 들고 있을 때 ({0} = 그 도안 이름)
        public string revealDesire;                // 붉게 물든 도안: 시작 욕망 ({0})
        public Sprite revealGlow;                  // 조각 뒤 번지는 빛 (Assets/UI/Paper/soft_glow.png)
        [Header("18차 핏자국")]
        public Sprite[] bloodStains;               // 핏자국 그림 (Assets/UI/Paper/blood_*.png)
        public int bloodMaxStains;                 // blood 1 일 때 크게 읽기 쪽지의 핏자국 수 (게시판 쪽지는 절반)
        public Vector2 bloodSize;                  // 크게 읽기 쪽지의 핏자국 크기 범위 (패널 px, 최소~최대)
        public Vector2 bloodAlpha;                 // 핏자국 진하기 범위 (blood 0 → x, 1 → y)
        public Color bloodTint;                    // 핏자국에 곱하는 색
    }
}
