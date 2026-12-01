// 28차-frame: 세트 단계 표와 죄종 아이템 특성 (기획서/20261130_세트·아이템 재구성 설계.md '죄종 세션 안내').
// 값은 코드에 두지 않고 씬 GameDatabase 의 gear.sets[].tiers, gear.pieces[].trait* 에 MCP 로 넣는다.
using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace TOD
{
    // 세트 단계 하나 (SetDef.thresholds 와 같은 순서: 2 / 4 / 6 / 8개).
    // values 의 뜻은 그 죄종 파일(Sim/Sin/<죄종>.cs)이 정한다. 설계 문서 표의 열 순서를 따른다.
    [Serializable] public class SetTier
    {
        public float[] values;                // 단계 수치 (예: 탐욕 = 금화 획득, 동전 비율, 동전 기본 피해, 금화 비례 피해, 던질 때 상한)
        public int hits;                      // 타수 (연속 타격 · 투사체 수. 쓰지 않는 죄종은 0)
        public bool power;                    // 8개 새 능력 켬 (SetDef.powerName / powerText)
        [TextArea] public string text;        // 세트 패널 · 마우스 올림 창 문구. SinText.Format 규칙({0}, {0%}, {h})
        public string brief;                  // 세트 목록의 짧은 문구 (비우면 text)
    }

    // 문구 틀: {0} = 수치 그대로(0.## 자리), {0%} = 비율(1 = 100%), {0+} = 부호 붙은 수치, {h} = 타수.
    // 조각 특성(PieceDef.traitText + traitArgs)과 세트 단계(SetTier.text + values)가 같이 쓴다.
    public static class SinText
    {
        public static string Format(string template, float[] args, int hits = 0)
        {
            if (string.IsNullOrEmpty(template)) return "";
            var sb = new StringBuilder(template.Length + 16);
            for (int i = 0; i < template.Length; i++)
            {
                char ch = template[i];
                int close = ch == '{' ? template.IndexOf('}', i + 1) : -1;
                if (close < 0) { sb.Append(ch); continue; }
                string token = template.Substring(i + 1, close - i - 1);
                if (token == "h") { sb.Append(hits); i = close; continue; }
                char mode = token.Length > 0 ? token[token.Length - 1] : ' ';
                string number = mode is '%' or '+' ? token.Substring(0, token.Length - 1) : token;
                if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int index)) { sb.Append(ch); continue; }
                float v = args != null && index < args.Length ? args[index] : 0;
                sb.Append(mode switch
                {
                    '%' => Mathf.RoundToInt(v * 100).ToString(CultureInfo.InvariantCulture) + "%",
                    '+' => (v >= 0 ? "+" : "") + v.ToString("0.##", CultureInfo.InvariantCulture),
                    _ => v.ToString("0.##", CultureInfo.InvariantCulture),
                });
                i = close;
            }
            return sb.ToString();
        }

        // 조각 특성 한 줄 (특성이 없으면 null)
        public static string Trait(PieceDef def) =>
            def == null || string.IsNullOrEmpty(def.traitText) ? null : Format(def.traitText, def.traitArgs);
    }
}
