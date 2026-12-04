// 30차 아버지의 도안 능력 칸 (Main.uxml mythic-skill, Mythic.uss). 판에 도안을 놓은 등반 중에만 보인다.
// 대기 중이면 어두운 덮개가 남은 비율만큼, 켜져 있는 동안은 아래 금빛 띠가 줄어든다. 준비되면 칸이 숨 쉬듯 빛난다.
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class GameUI
    {
        VisualElement mythicSlot;
        PieceDef mythicShown;
        string mythicKey;

        public void UpdateMythicSkill(RunState r, Combat combat)
        {
            mythicSlot ??= root.Q("mythic-skill");
            if (mythicSlot == null) return;
            PieceDef def = r == null || combat == null ? null : combat.MythicPiece(r);
            Show(mythicSlot, def != null);
            if (def == null) { mythicShown = null; return; }
            MythicConfig c = db.mythic;
            MythicRun m = r.mythic;
            bool passive = MythicAbility.Passive(def.trait);
            if (mythicShown != def)
            {
                mythicShown = def;
                Icon(mythicSlot.Q("mythic-icon"), def.icon);
                mythicSlot.EnableInClassList("passive", passive);
            }
            string key = passive ? "" : Settings.KeyName(KeyAction.Skill);
            if (key != mythicKey) { mythicKey = key; mythicSlot.Q<Label>("mythic-key").text = key; }
            bool ready = !passive && combat.MythicReady(r);
            mythicSlot.EnableInClassList("ready", ready);
            float cool = m.cooldownMax > 0 ? Mathf.Clamp01(m.cooldown / m.cooldownMax) : 0;
            mythicSlot.Q("mythic-shade").style.height = Length.Percent(passive ? 0 : cool * 94);
            float on = m.activeMax > 0 ? Mathf.Clamp01(m.active / m.activeMax) : 0;
            mythicSlot.Q("mythic-active").style.width = Length.Percent(on * 82);
            Label time = mythicSlot.Q<Label>("mythic-time");
            time.text = passive ? c?.passive ?? "" : m.cooldown > 0 && m.active <= 0 ? string.Format(c?.seconds ?? "{0}", Mathf.CeilToInt(m.cooldown)) : "";
            // 준비됨: 숨 쉬듯 빛남 · 켜져 있는 동안: 밝게
            VisualElement glow = mythicSlot.Q("mythic-glow");
            glow.style.opacity = m.active > 0 ? .85f : ready ? .35f + .25f * Mathf.Sin(Now * 3.2f) : 0;
        }
    }
}
