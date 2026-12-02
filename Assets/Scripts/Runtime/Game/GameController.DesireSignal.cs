// 29차-desire-signal: 욕망이 높을 때 위험 신호. 사용자가 고름(12-02):
//   욕망 heartFrom(50%)부터 느린 심장 소리('쿵-쿵'), heartFastFrom(80%)부터 두 배 빠르게(heartFastScale).
//   화면 가장자리 붉은 실(GameUI.DesireThreads.cs)은 박동마다 움찔 당겨짐 — 여기서 박동 시각을 넘김.
// 값은 db.desire (MCP 로 넣음). 전투 중(IsCombat)에만 뜀.
using UnityEngine;

namespace TOD
{
    public partial class GameController
    {
        float heartNext, heartDubAt = -1, heartLast = -99;

        void TickDesireSignal()
        {
            DesireConfig d = db.desire;
            if (d == null) return;
            bool live = IsCombat;
            float fraction = Run != null ? Combat.DesireFraction(Run) : 0;
            bool beating = live && d.heartPeriod > 0 && fraction >= d.heartFrom;
            if (beating)
            {
                float period = d.heartPeriod * (fraction >= d.heartFastFrom ? d.heartFastScale : 1);
                if (Clock >= heartNext)
                {
                    if (!string.IsNullOrEmpty(d.heartLub)) sound.Play(d.heartLub);
                    heartDubAt = Clock + d.heartDubDelay;
                    heartLast = Clock;
                    heartNext = Clock + period;
                }
                else heartNext = Mathf.Min(heartNext, Clock + period);   // 80% 를 넘는 순간 다음 박이 바로 당겨짐
                if (heartDubAt > 0 && Clock >= heartDubAt)
                {
                    if (!string.IsNullOrEmpty(d.heartDub)) sound.Play(d.heartDub);
                    heartDubAt = -1;
                }
            }
            else
            {
                heartDubAt = -1;
                heartNext = Clock + .25f;   // 다시 넘으면 .25초 뒤 첫 박
            }
            // 실: 전투 HUD 가 떠 있는 동안 (멈춤 메뉴에서도 그대로 보이되 새로 늘지는 않음)
            ui.TickDesireThreads(Run != null && Run.outcome == Outcome.None ? fraction : 0, live, Clock - heartLast);
        }
    }
}
