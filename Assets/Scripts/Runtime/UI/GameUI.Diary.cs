// 15차 아버지의 일기: GameUI 에서 게시판을 여닫는 입구. 그리기는 DiaryBoard (Game/Diary UIDocument).
// 허브 게시판 시설의 E → ShowDiary(). 열린 동안 Opened == "diary" 라서 Enter 등반 시작과 E 상호작용이 막힌다.
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class GameUI
    {
        public DiaryBoard diary;

        public bool DiaryOpen => Opened == "diary";

        public void ShowDiary()
        {
            if (diary == null || Opened != "") return;
            Opened = "diary";
            diary.Show();
            if (!diary.IsOpen) Opened = "";
        }

        // 29차 도안 자세히 보기: 일기 문서(다른 UIDocument)가 조각 모양·효과·등급 색을 같은 규칙으로 그리게
        public void DiaryPieceShape(VisualElement box, PieceDef def, float cellPx) =>
            MiniShape(box, Gear.Rotate(def.shape, 0), Color.Lerp(PieceSet(def).color, Color.white, .25f), cellPx);

        public string DiaryPieceEffect(PieceDef def) => PieceEffectText(def);

        public Color DiaryRankColor(PieceDef def) => RankColor(def);

        public void HideDiary()
        {
            if (diary != null) diary.Hide();
            if (Opened == "diary") Opened = "";
        }
    }
}
