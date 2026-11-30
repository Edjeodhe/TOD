// 23차: 결박 당기기의 라틴어 죄종 글자 (IWorldText.Inscription). Slots.uxml 의 world-inscription 템플릿을 복제해 쓴다.
// 한 글자 묶음 = 후광(죄종 빛, 굵은 외곽 + 번짐) · 아래 두께(어두운 단, 아래로 밀림) · 금속 면(죄종 색 + 어두운 쇠 테두리 + 빛 훑기) · 양옆 가로줄.
// 27차: 그림 글꼴이 있으면(db.bind.title.glyphs, 시안 d 둥근 로마 비문체) 글자마다 그림 = 후광 실루엣 + 글자 그림으로 그린다 (DrawGlyphs). 없으면 아래 글꼴.
// 글꼴은 Dosis SemiBold SDF (Assets/Fonts/Dosis, OFL. 27차: 사용자 "얇고 길쭉하고 동그란 폰트", 예전 Cinzel Black), 모양은 Main.uss .world-inscription.
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace TOD
{
    public partial class GameUI
    {
        readonly List<VisualElement> inscriptions = new();
        int inscriptionsUsed;
        readonly StringBuilder sheenText = new();

        void BeginInscriptions() => inscriptionsUsed = 0;

        void EndInscriptions()
        {
            for (int i = inscriptionsUsed; i < inscriptions.Count; i++) inscriptions[i].style.display = DisplayStyle.None;
        }

        public void Inscription(string text, Vector2 canvas, in InscriptionPose pose)
        {
            if (root.panel == null || Opened != "") return;
            if (inscriptionsUsed == inscriptions.Count)
            {
                VisualElement created = Slot(slots, "world-inscription");
                worldText.Add(created);
                inscriptions.Add(created);
            }
            VisualElement box = inscriptions[inscriptionsUsed++];
            box.style.display = DisplayStyle.Flex;
            Vector3 screen = worldCamera.WorldToScreenPoint(Space.Canvas(canvas));
            Vector2 p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, UnityEngine.Screen.height - screen.y));
            float perPx = root.layout.height / (worldCamera.orthographicSize * 2 * Space.Ppu);
            box.style.left = p.x;
            box.style.top = p.y;
            box.style.scale = new Scale(new Vector2(pose.scale, pose.scale));
            box.style.opacity = pose.alpha;

            float size = pose.fontPx * perPx, spacing = pose.spacingPx * perPx;
            Label halo = box.Q<Label>("halo"), shade = box.Q<Label>("shade"), face = box.Q<Label>("face"), hi = box.Q<Label>("face-hi");
            VisualElement glyphRow = box.Q("glyphs"), upper = box.Q("upper");
            bool glyphMode = HasGlyphs(db?.bind?.title, text);
            Show(halo, !glyphMode); Show(shade, !glyphMode); Show(face, !glyphMode); Show(upper, !glyphMode); Show(glyphRow, glyphMode);
            if (glyphMode) DrawGlyphs(glyphRow, text, size, spacing, pose, db.bind.title);
            else foreach (Label l in new[] { halo, shade, face, hi })
            {
                l.text = l == face ? Sheen(text, pose.face, pose) : l == hi ? Sheen(text, pose.hi, pose) : text;
                l.style.fontSize = size;
                l.style.letterSpacing = spacing;
            }
            halo.style.color = pose.glow;
            halo.style.unityTextOutlineColor = pose.glow;
            halo.style.unityTextOutlineWidth = pose.glowPx * perPx;
            halo.style.textShadow = new TextShadow { offset = Vector2.zero, blurRadius = pose.glowBlur * perPx, color = pose.glow };
            shade.style.color = pose.shade;
            shade.style.unityTextOutlineColor = pose.edge;
            shade.style.unityTextOutlineWidth = pose.edgePx * perPx;
            shade.style.translate = new Translate(0, pose.shadePx * perPx);
            face.style.color = pose.face;
            face.style.unityTextOutlineColor = pose.edge;
            face.style.unityTextOutlineWidth = pose.edgePx * perPx;
            hi.style.color = pose.hi;   // 위쪽 절반만 보이는 밝은 면 (금속 두 톤, .inscription-upper 가 자름)
            hi.style.unityTextOutlineColor = pose.edge;
            hi.style.unityTextOutlineWidth = pose.edgePx * perPx;
            VisualElement aura = box.Q("aura");
            aura.style.unityBackgroundImageTintColor = pose.glow;
            aura.style.opacity = pose.aura;

            float rule = pose.rulePx * perPx;
            foreach (string side in new[] { "rule-l", "rule-r" })
            {
                VisualElement r = box.Q(side);
                r.style.width = rule;
                r.style.height = Mathf.Max(1, pose.ruleThick * perPx);
                r.style.backgroundColor = pose.face;
                r.style.borderTopColor = r.style.borderBottomColor = r.style.borderLeftColor = r.style.borderRightColor = pose.edge;
                r.style.display = rule > .5f ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        // 그 낱말의 글자가 모두 그림 글꼴에 있는가
        static bool HasGlyphs(InscriptionConfig c, string text)
        {
            if (c == null || string.IsNullOrEmpty(c.glyphChars) || c.glyphs == null || c.glyphCap <= 0 || string.IsNullOrEmpty(text)) return false;
            foreach (char ch in text)
            {
                int i = c.glyphChars.IndexOf(char.ToUpperInvariant(ch));
                if (i < 0 || i >= c.glyphs.Length || c.glyphs[i] == null) return false;
            }
            return true;
        }

        // 27차 그림 글꼴: 글자마다 [후광 실루엣(후광 색, 찍힌 순간 커짐) + 글자 그림 + 흰 덮개]. size = 글자 키 (화면 px)
        // 죄종 색으로 구운 판(pose.glyphs)이 있으면 그대로 그리고, 찍힌 순간 번쩍임·빛 훑기는 흰 판(c.glyphs)을 그 위에 비치게 깐다.
        // 없으면 흰 판을 면 색으로 물들이고 빛 훑기는 흰색 쪽으로 물들임.
        void DrawGlyphs(VisualElement row, string text, float size, float spacing, in InscriptionPose pose, InscriptionConfig c)
        {
            while (row.childCount < text.Length) row.Add(Slot(slots, "inscription-glyph"));
            float h = size / c.glyphCap, pad = c.glyphPad * h;
            row.style.marginLeft = row.style.marginRight = -pad;   // 그림 옆 여백만큼 가로줄과의 틈을 줄임
            Color glow = pose.glow;
            glow.a *= c.glyphGlow;
            float grow = 1 + c.glyphGlowFlash * pose.flash;
            for (int i = 0; i < row.childCount; i++)
            {
                VisualElement g = row[i];
                bool used = i < text.Length;
                g.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (!used) continue;
                int k = c.glyphChars.IndexOf(char.ToUpperInvariant(text[i]));
                Sprite s = c.glyphs[k];
                g.style.height = h;
                g.style.width = h * s.rect.width / s.rect.height;
                g.style.marginLeft = i == 0 ? 0 : spacing - 2 * pad;
                VisualElement face = g.Q("face"), halo = g.Q("glow"), hi = g.Q("hi");
                float sheen = SheenAt(i, text.Length, pose);
                Sprite colored = pose.glyphs != null && k < pose.glyphs.Length ? pose.glyphs[k] : null;
                if (colored != null)
                {
                    Icon(face, colored);
                    face.style.unityBackgroundImageTintColor = Color.white;
                    Icon(hi, s);
                    hi.style.opacity = Mathf.Clamp01(Mathf.Max(pose.flash * c.glyphFlashWhite, sheen * c.glyphSheenWhite));
                }
                else
                {
                    Icon(face, s);
                    face.style.unityBackgroundImageTintColor = Color.Lerp(pose.face, Color.white, sheen);
                    hi.style.opacity = 0;
                }
                Sprite gs = c.glyphGlows != null && k < c.glyphGlows.Length ? c.glyphGlows[k] : null;
                Icon(halo, gs);
                halo.style.unityBackgroundImageTintColor = glow;
                halo.style.scale = new Scale(new Vector2(grow, grow));
            }
        }

        // 빛 훑기 세기 (0~1): i 번째 글자 (n 글자 중)
        static float SheenAt(int i, int n, in InscriptionPose pose)
        {
            if (pose.sheen < -1 || pose.sheenPower <= 0 || pose.sheenWidth <= 0) return 0;
            float x = (i + .5f) / n - pose.sheen;
            return Mathf.Clamp01(pose.sheenPower * Mathf.Exp(-x * x / (2 * pose.sheenWidth * pose.sheenWidth)));
        }

        // 금속 면의 빛 훑기: 글자마다 하이라이트 세기를 <color> 로 칠한다 (글자 자리는 그대로라 후광 · 두께와 어긋나지 않음).
        string Sheen(string text, Color baseColor, in InscriptionPose pose)
        {
            if (pose.sheen < -1 || pose.sheenPower <= 0 || pose.sheenWidth <= 0) return text;
            sheenText.Clear();
            int n = text.Length;
            for (int i = 0; i < n; i++)
            {
                Color c = Color.Lerp(baseColor, Color.white, SheenAt(i, n, pose));
                sheenText.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(c)).Append('>').Append(text[i]).Append("</color>");
            }
            return sheenText.ToString();
        }
    }
}
