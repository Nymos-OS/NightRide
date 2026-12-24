using System.Collections.Generic;
using UnityEngine;

namespace NightRide
{
    public enum HudScreen { Title, Play, End }
    public enum TitleButton { None, Start, Settings, Language, Night }

    /// <summary>화면에 그릴 내용. GameManager가 채우고 Hud는 그리기만 한다.</summary>
    public sealed class HudState
    {
        public HudScreen Screen = HudScreen.Title;
        public float Black = 1f;

        // 계기판
        public int Minutes, Money, Fuel, FuelNeeded, FuelPrice;

        // 타이틀의 언어 목록과 지금 고른 번호
        public string[] Languages = new string[0];
        public int Language;
        public bool Hard, HardUnlocked, HardCleared;
        /// <summary>타이틀에 늘어놓을 엔딩과 본 적이 있는지.</summary>
        public readonly List<KeyValuePair<Ending, bool>> Endings = new List<KeyValuePair<Ending, bool>>();
        /// <summary>마우스가 가리키는 버튼. 토글이면 PointedIndex가 칸 번호다.</summary>
        public TitleButton Pointed;
        public int PointedIndex;

        // 라디오와 대사
        public string Radio = "", Line = "";
        public float RadioTime;
        public readonly List<string> Notes = new List<string>();
        public bool NotesOpen;

        // 심사와 주유
        public bool Inspecting, WindowOpen, LightOn, Honked, Refueling;
        public readonly bool[] Asked = new bool[4];

        // 끝 화면
        public bool Won;
        public string EndTitle = "", EndLead = "", EndFooter = "", EndNews = "";
        public readonly List<string> Evidence = new List<string>();
    }

    /// <summary>1989년 자동차 계기판의 호박색 불빛을 기준으로 한 화면 디자인.</summary>
    public static class Hud
    {
        public static readonly Color Amber = new Color(1f, 0.69f, 0.25f);
        public static readonly Color Cream = new Color(0.95f, 0.91f, 0.82f);
        public static readonly Color Muted = new Color(0.66f, 0.62f, 0.55f);
        static readonly Color Red = new Color(0.95f, 0.27f, 0.18f);
        static readonly Color Green = new Color(0.55f, 0.80f, 0.42f);
        static readonly Color Ink = new Color(0.16f, 0.14f, 0.20f);
        static readonly Color Panel = new Color(0.045f, 0.04f, 0.035f, 0.82f);
        const float Margin = 56f;

        static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        /// <summary>covered면 메뉴가 위에 떠 있어서 타이틀 버튼이 반응하지 않는다.</summary>
        public static void Draw(HudState s, bool covered)
        {
            Ui.Vignette(0.55f);
            if (s.Screen == HudScreen.Play)
            {
                Ui.FadeUp(0, 760, Ui.Width, 320, new Color(0, 0, 0, 0.75f));
                DrawGauges(s);
                DrawRadio(s);
                DrawLine(s);
                if (s.Inspecting) DrawInspection(s);
                else if (s.Refueling) DrawPump(s);
                else Keycap("Tab", Lang.T("메모"), Ui.Width - Margin - KeycapWidth("Tab", Lang.T("메모")), 994, false);
                if (s.NotesOpen) DrawNotes(s);
            }
            if (s.Black > 0f) Ui.Box(0, 0, Ui.Width, Ui.Height, new Color(0, 0, 0, s.Black));
            if (s.Screen == HudScreen.Title) DrawTitle(s, covered);
            if (s.Screen == HudScreen.End) DrawEnd(s);
        }

        // ---------- 운전 중 ----------

        static void DrawGauges(HudState s)
        {
            const float x = Margin, y = 48f, w = 348f;
            bool low = s.Fuel < s.FuelNeeded;
            Ui.Box(x, y, w, 150, Panel);
            Ui.Box(x, y, 4, 150, low ? Red : Amber);

            Ui.Text("$" + s.Money, Typeface.Title, 46, Cream, x + 26, y + 14, 180, 60, TextAnchor.MiddleLeft);
            Ui.Text("0" + s.Minutes / 60 + ":" + (s.Minutes % 60).ToString("00"), Typeface.Bold, 28, Muted, x + w - 146, y + 14, 122, 60, TextAnchor.MiddleRight);

            DrawFuel(s, x + 26, y + 84, w - 50, 16);
            Ui.Text(low ? Lang.T("연료 부족. 다음 정차지까지 {0}칸 필요", s.FuelNeeded) : Lang.T("연료 {0}칸, 다음 정차지까지 {1}칸", s.Fuel, s.FuelNeeded),
                Typeface.Body, 20, low ? Red : Muted, x + 26, y + 107, w - 40, 32, TextAnchor.MiddleLeft);
        }

        // 필요한 칸은 테두리로 표시해, 채워진 칸과 바로 비교된다.
        static void DrawFuel(HudState s, float x, float y, float w, float h)
        {
            const float gap = 6f;
            float cell = (w - gap * (Shift.Tank - 1)) / Shift.Tank;
            for (int i = 0; i < Shift.Tank; i++)
            {
                float cx = x + i * (cell + gap);
                bool needed = i < s.FuelNeeded;
                if (i < s.Fuel) Ui.Box(cx, y, cell, h, s.Fuel < s.FuelNeeded ? Red : needed ? Amber : Fade(Amber, 0.6f));
                else
                {
                    Ui.Box(cx, y, cell, h, new Color(1f, 1f, 1f, 0.07f));
                    if (needed) Ui.Outline(cx, y, cell, h, 2, Red);
                }
            }
        }

        static void DrawRadio(HudState s)
        {
            if (s.Radio == "") return;
            const float w = 820f;
            float x = Mathf.Max((Ui.Width - w) / 2f, Margin + 372f), a = Mathf.Clamp01(s.RadioTime * 3f);
            // 말하는 속도로 한 글자씩 나온다.
            string shown = s.Radio.Substring(0, Mathf.Clamp((int)(s.RadioTime * Mathf.Max(22f, s.Radio.Length / 3.2f)), 0, s.Radio.Length));
            float h = 66 + Ui.TextHeight(s.Radio, Typeface.Body, 28, w - 56) + 18;
            Ui.Box(x, 48, w, h, Fade(Panel, a));
            Ui.Outline(x, 48, w, h, 1, Fade(Amber, 0.35f * a));
            Ui.Text("AM 780", Typeface.Title, 24, Fade(Amber, a), x + 28, 62, 110, 36, TextAnchor.MiddleLeft);
            Ui.Text(Lang.T("심야 제보 라디오"), Typeface.Body, 20, Fade(Muted, a), x + 132, 62, 300, 36, TextAnchor.MiddleLeft);
            for (int i = 0; i < 9; i++)
            {
                float level = 6f + 18f * Mathf.Abs(Mathf.Sin(s.RadioTime * (5f + i * 1.3f) + i));
                Ui.Box(x + w - 100 + i * 8, 92 - level, 4, level, Fade(Amber, 0.8f * a));
            }
            Ui.Text(shown, Typeface.Body, 28, Fade(Cream, a), x + 28, 110, w - 56, h);
        }

        static void DrawLine(HudState s)
        {
            if (s.Line == "") return;
            bool speech = s.Line[0] == '"';
            float w = Mathf.Min(1100f, Ui.TextWidth(s.Line, Typeface.Bold, 32) + 72f);
            float h = Ui.TextHeight(s.Line, Typeface.Bold, 32, w - 64) + 28f;
            float x = (Ui.Width - w) / 2f, y = 930f - h;
            Ui.Box(x, y, w, h, new Color(0, 0, 0, 0.62f));
            Ui.Text(s.Line, Typeface.Bold, 32, speech ? Cream : Muted, x + 32, y, w - 64, h, TextAnchor.MiddleCenter);
        }

        // ---------- 심사 ----------

        static void DrawInspection(HudState s)
        {
            float x = Margin;
            x += Keycap("F", Lang.T("손전등"), x, 994, s.LightOn);
            x += Keycap("W", s.WindowOpen ? Lang.T("창문 닫기") : Lang.T("창문 내리기"), x, 994, s.WindowOpen);
            x += Keycap("H", s.Honked ? Lang.T("경적 (또 울리면 떠남)") : Lang.T("경적"), x, 994, false);
            x += Keycap(Lang.T("우클릭"), Lang.T("확대"), x, 994, false);
            Keycap("Tab", Lang.T("메모"), x, 994, s.NotesOpen);

            // 어느 쪽도 강조하지 않는다. 판단은 플레이어 몫이다.
            float leave = Button("R", Lang.T("두고 간다"), Ui.Width - Margin, 982, false);
            Button("Space", Lang.T("태운다"), Ui.Width - Margin - leave - 16, 982, false);

            if (!s.WindowOpen) return;
            const float w = 420f, row = 58f;
            float y = 540f;
            for (int i = 0; i < Shift.Questions.Length; i++, y += row + 8)
            {
                Color c = s.Asked[i] ? Fade(Muted, 0.75f) : Cream;
                Ui.Box(Margin, y, w, row, Panel);
                Ui.Box(Margin, y, 4, row, s.Asked[i] ? Fade(Muted, 0.4f) : Amber);
                Ui.Text((i + 1).ToString(), Typeface.Title, 28, s.Asked[i] ? Fade(Muted, 0.75f) : Amber, Margin + 22, y, 30, row, TextAnchor.MiddleLeft);
                Ui.Text(Lang.T(Shift.Questions[i]), Typeface.Body, 26, c, Margin + 60, y, w - 70, row, TextAnchor.MiddleLeft);
            }
        }

        static float KeycapWidth(string key, string label)
            => Mathf.Max(38f, Ui.TextWidth(key, Typeface.Bold, 20) + 20f) + 10f + Ui.TextWidth(label, Typeface.Body, 22);

        /// <summary>키 모양과 설명. 차지한 너비(오른쪽 여백 포함)를 돌려준다.</summary>
        static float Keycap(string key, string label, float x, float y, bool active)
        {
            float cap = Mathf.Max(38f, Ui.TextWidth(key, Typeface.Bold, 20) + 20f);
            float text = Ui.TextWidth(label, Typeface.Body, 22);
            if (active) Ui.Box(x, y, cap, 38, Amber);
            else
            {
                Ui.Box(x, y, cap, 38, new Color(1f, 1f, 1f, 0.08f));
                Ui.Outline(x, y, cap, 38, 1, Fade(Cream, 0.5f));
            }
            Ui.Text(key, Typeface.Bold, 20, active ? Color.black : Cream, x, y, cap, 38, TextAnchor.MiddleCenter);
            Ui.Text(label, Typeface.Body, 22, active ? Amber : Cream, x + cap + 10, y, text + 6, 38, TextAnchor.MiddleLeft);
            return cap + 10 + text + 30;
        }

        static float ButtonWidth(string key, string label)
            => Ui.TextWidth(key, Typeface.Bold, 20) + Ui.TextWidth(label, Typeface.Title, 30) + 62f;

        /// <summary>오른쪽 끝(right)에 맞춘 큰 선택 버튼. 너비를 돌려준다.</summary>
        static float Button(string key, string label, float right, float y, bool primary)
        {
            float k = Ui.TextWidth(key, Typeface.Bold, 20), l = Ui.TextWidth(label, Typeface.Title, 30), w = ButtonWidth(key, label);
            float x = right - w;
            if (primary) Ui.Box(x, y, w, 62, Amber);
            else
            {
                Ui.Box(x, y, w, 62, Panel);
                Ui.Outline(x, y, w, 62, 2, Fade(Cream, 0.6f));
            }
            Color c = primary ? new Color(0.08f, 0.05f, 0.02f) : Cream;
            Ui.Text(key, Typeface.Bold, 20, Fade(c, 0.75f), x + 24, y, k + 6, 62, TextAnchor.MiddleLeft);
            Ui.Text(label, Typeface.Title, 30, c, x + 24 + k + 14, y, l + 6, 62, TextAnchor.MiddleLeft);
            return w;
        }

        // ---------- 주유소 ----------

        static void DrawPump(HudState s)
        {
            const float w = 520f, h = 270f;
            float x = Ui.Width - Margin - w, y = 670f;
            Ui.Box(x, y, w, h, Panel);
            Ui.Box(x, y, w, 6, Amber);
            Ui.Text(Lang.T("무인 주유기"), Typeface.Title, 34, Cream, x + 32, y + 24, 300, 48, TextAnchor.MiddleLeft);
            Ui.Text(Lang.T("한 칸 ${0}", s.FuelPrice), Typeface.Bold, 26, Amber, x + w - 232, y + 24, 200, 48, TextAnchor.MiddleRight);
            DrawFuel(s, x + 32, y + 98, w - 64, 44);
            bool enough = s.Fuel >= s.FuelNeeded;
            Ui.Text(Lang.T("다음 정차지까지 {0}칸이 필요합니다.", s.FuelNeeded), Typeface.Body, 24, Muted, x + 32, y + 162, w - 64, 36, TextAnchor.MiddleLeft);
            Ui.Text(enough ? Lang.T("지금 연료로 갈 수 있습니다.") : Lang.T("{0}칸이 모자랍니다.", s.FuelNeeded - s.Fuel), Typeface.Bold, 24, enough ? Green : Red, x + 32, y + 200, w - 64, 36, TextAnchor.MiddleLeft);

            float go = Button("Space", Lang.T("출발"), Ui.Width - Margin, 982, enough);
            Button("E", Lang.T("한 칸 주유"), Ui.Width - Margin - go - 16, 982, !enough);
        }

        // ---------- 메모 ----------

        static void DrawNotes(HudState s)
        {
            const float w = 640f, h = 800f, pad = 58f;
            float x = Ui.Width - Margin - w, y = 130f;
            Ui.Box(x + 10, y + 12, w, h, new Color(0, 0, 0, 0.45f));
            Ui.Box(x, y, w, h, new Color(0.90f, 0.84f, 0.62f));
            Ui.Box(x, y, w, 26, new Color(0.62f, 0.23f, 0.17f));
            for (float ly = y + 128; ly < y + h - 30; ly += 40) Ui.Box(x, ly, w, 1, new Color(0.35f, 0.45f, 0.62f, 0.35f));
            Ui.Box(x + 40, y + 26, 2, h - 26, new Color(0.8f, 0.3f, 0.25f, 0.45f));

            Ui.Text(Lang.T("라디오에서 들은 얘기"), Typeface.Pen, 50, Ink, x + pad, y + 48, w - pad * 2, 64, TextAnchor.MiddleLeft);
            float cy = y + 132;
            if (s.Notes.Count == 0) Ui.Text(Lang.T("아직 들은 게 없다."), Typeface.Pen, 34, Fade(Ink, 0.7f), x + pad, cy, w - pad - 30, 50);
            // 많이 적힐수록 글씨를 줄여 아래 주의 사항과 겹치지 않게 한다.
            int size = 34;
            while (size > 22 && NotesHeight(s, size, w - pad - 60) > h - 132 - 78) size -= 2;
            foreach (string note in s.Notes)
            {
                float nh = Ui.TextHeight(note, Typeface.Pen, size, w - pad - 60);
                Ui.Text("-", Typeface.Pen, size, Ink, x + pad, cy, 24, 44);
                Ui.Text(note, Typeface.Pen, size, Ink, x + pad + 24, cy, w - pad - 60, nh + 6);
                cy += nh + 8;
            }
            Ui.Text(Lang.T("창문은 오래 열어 두지 말 것. 경적은 한 번만!"), Typeface.Pen, 34, new Color(0.68f, 0.15f, 0.12f), x + pad, y + h - 62, w - pad - 20, 48, TextAnchor.MiddleLeft);
        }

        static float NotesHeight(HudState s, int size, float width)
        {
            float total = 0f;
            foreach (string note in s.Notes) total += Ui.TextHeight(note, Typeface.Pen, size, width) + 8f;
            return total;
        }

        // ---------- 시작과 끝 ----------

        static void Neon(string text, float size, Color c, float x, float y, float w)
        {
            foreach (float r in new[] { 10f, 6f, 3f })
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    Ui.Text(text, Typeface.Title, size, Fade(c, 0.045f), x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, w, size * 1.4f, TextAnchor.MiddleLeft);
                }
            Ui.Text(text, Typeface.Title, size, c, x, y, w, size * 1.4f, TextAnchor.MiddleLeft);
        }

        public static string NameOf(Ending e)
        {
            switch (e)
            {
                case Ending.EveryoneHome: return Lang.T("모두 집으로");
                case Ending.Escaped: return Lang.T("주 경계를 넘었다");
                case Ending.Followed: return Lang.T("혼자가 아니다");
                case Ending.OutOfGas: return Lang.T("기름이 떨어졌다");
                case Ending.Taken: return Lang.T("침대칸");
                default: return "";
            }
        }

        static void DrawTitle(HudState s, bool covered)
        {
            const float x = 150f;
            Ui.Text(Lang.T("1989년, 네바다"), Typeface.Bold, 30, Amber, x, 206, 600, 44, TextAnchor.MiddleLeft);
            Neon(Lang.T("마지막 주유소"), 150, Red, x - 6, 250, 1200);

            float y = 500f;
            string[] rules =
            {
                Lang.T("히치하이커를 태워 기름값을 벌고, 주 경계까지 가십시오."),
                Lang.T("사막에는 사람 가죽을 쓴 것들도 차를 세웁니다."),
                Lang.T("손님을 태운 뒤에도 룸미러를 확인하십시오.")
            };
            foreach (string rule in rules)
            {
                Ui.Box(x, y + 9, 4, 30, Amber);
                Ui.Text(rule, Typeface.Body, 32, Cream, x + 24, y, 1100, 48, TextAnchor.MiddleLeft);
                y += 62;
            }
            Ui.Text(Lang.T("한 명에 ${0}, 기름 한 칸에 ${1}", Shift.Fare, Shift.PriceOf(s.Hard)), Typeface.Body, 26, Muted, x + 24, y + 6, 800, 40, TextAnchor.MiddleLeft);
            DrawEndings(s, Ui.Width - Margin - EndingsWidth, 500f);

            s.Pointed = TitleButton.None;
            if (LeftButton("Space", Lang.T("출발"), x, 840)) s.Pointed = TitleButton.Start;
            float settings = x + ButtonWidth("Space", Lang.T("출발")) + 20f;
            if (LeftButton("Esc", Lang.T("설정"), settings, 840, false)) s.Pointed = TitleButton.Settings;
            float right = Toggle(s, TitleButton.Language, s.Languages, s.Language, x, 936);
            if (s.HardUnlocked)
                Toggle(s, TitleButton.Night, new[] { Lang.T("보통 밤"), Lang.T("어려운 밤") }, s.Hard ? 1 : 0, right + 24, 936);
            if (covered) s.Pointed = TitleButton.None;
        }

        const float EndingsWidth = 370f;

        // 아직 못 본 엔딩은 물음표로 남겨 둔다.
        static void DrawEndings(HudState s, float x, float y)
        {
            const float row = 50f;
            int seen = 0;
            foreach (var e in s.Endings) if (e.Value) seen++;
            Ui.Box(x, y, EndingsWidth, 84 + row * s.Endings.Count, Panel);
            Ui.Box(x, y, EndingsWidth, 4, Amber);
            Ui.Text(Lang.T("엔딩"), Typeface.Title, 28, Cream, x + 26, y + 18, 200, 44, TextAnchor.MiddleLeft);
            Ui.Text(seen + "/" + s.Endings.Count, Typeface.Bold, 24, Muted, x + EndingsWidth - 126, y + 18, 100, 44, TextAnchor.MiddleRight);
            y += 72;
            foreach (var e in s.Endings)
            {
                Ui.Box(x + 26, y + 20, 10, 10, e.Value ? Amber : Fade(Muted, 0.35f));
                Ui.Text(e.Value ? NameOf(e.Key) : "???", Typeface.Bold, 24, e.Value ? Cream : Fade(Muted, 0.6f), x + 50, y, 240, row, TextAnchor.MiddleLeft);
                if (e.Key == Ending.EveryoneHome && s.HardCleared)
                    Ui.Text(Lang.T("어려운 밤"), Typeface.Body, 19, Amber, x + EndingsWidth - 146, y, 120, row, TextAnchor.MiddleRight);
                y += row;
            }
        }

        // 이름이 나란히 붙은 토글. 고른 쪽이 채워진다. 오른쪽 끝 좌표를 돌려준다.
        static float Toggle(HudState s, TitleButton button, string[] names, int selected, float x, float y)
        {
            const float h = 48f, pad = 26f;
            float left = x;
            for (int i = 0; i < names.Length; i++)
            {
                float text = Ui.TextWidth(names[i], Typeface.Bold, 24), w = text + pad * 2f;
                bool on = i == selected, hover = Ui.Hover(x, y, w, h);
                if (hover)
                {
                    s.Pointed = button;
                    s.PointedIndex = i;
                }
                Ui.Box(x, y, w, h, on ? Amber : hover ? new Color(1f, 1f, 1f, 0.16f) : Panel);
                Ui.Text(names[i], Typeface.Bold, 24, on ? new Color(0.08f, 0.05f, 0.02f) : hover ? Cream : Muted, x + pad, y, text + 6, h, TextAnchor.MiddleLeft);
                x += w;
            }
            Ui.Outline(left, y, x - left, h, 2, Fade(Cream, 0.6f));
            return x;
        }

        static void DrawEnd(HudState s)
        {
            const float x = 150f, w = 1240f;
            Ui.Text(s.EndNews, Typeface.Bold, 28, Amber, x, 66, w, 44, TextAnchor.MiddleLeft);
            Neon(s.EndTitle, 110, s.Won ? Amber : Red, x - 4, 110, 1300);
            Ui.Text(s.EndLead, Typeface.Body, 32, Cream, x, 290, w, 60);

            float y = 372f;
            if (s.Evidence.Count > 0)
            {
                Ui.Text(Lang.T("놓친 단서"), Typeface.Title, 30, Amber, x, y, 400, 44, TextAnchor.MiddleLeft);
                y += 58;
                foreach (string clue in s.Evidence)
                {
                    float h = Ui.TextHeight(clue, Typeface.Body, 28, w - 60) + 26;
                    Ui.Box(x, y, w, h, new Color(1f, 1f, 1f, 0.06f));
                    Ui.Box(x, y, 4, h, Green);
                    Ui.Text(clue, Typeface.Body, 28, Cream, x + 30, y, w - 60, h, TextAnchor.MiddleLeft);
                    y += h + 10;
                }
                y += 14;
            }
            Ui.Text(s.EndFooter, Typeface.Body, 26, Muted, x, y, w, 44, TextAnchor.MiddleLeft);
            LeftButton("Space", Lang.T("다시 운전하기"), x, 910);
        }

        // 마우스가 위에 있으면 true
        static bool LeftButton(string key, string label, float x, float y, bool primary = true)
        {
            float w = ButtonWidth(key, label);
            Button(key, label, x + w, y, primary);
            bool hover = Ui.Hover(x, y, w, 62);
            if (hover) Ui.Outline(x - 5, y - 5, w + 10, 72, 2, Cream);
            return hover;
        }
    }
}
