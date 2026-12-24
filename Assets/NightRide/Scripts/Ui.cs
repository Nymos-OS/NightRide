using UnityEngine;

namespace NightRide
{
    public enum Typeface { Body, Bold, Title, Pen }

    /// <summary>세로 1080 기준 좌표로 그리는 얇은 IMGUI 도구. 해상도가 달라도 배치가 같다.</summary>
    public static class Ui
    {
        static readonly string[] FontFiles = { "IBMPlexSansKR-Regular", "IBMPlexSansKR-SemiBold", "BlackHanSans-Regular", "NanumPenScript-Regular" };
        static readonly GUIStyle[] styles = new GUIStyle[FontFiles.Length];
        static Texture2D fade, vignette;

        static float Scale => Screen.height / 1080f;
        public static float Width => Screen.width / Scale;
        public const float Height = 1080f;

        /// <summary>플레이를 시작할 때마다 부른다. 이전 실행의 스타일과 텍스처를 버린다.</summary>
        public static void Reset()
        {
            for (int i = 0; i < styles.Length; i++) styles[i] = null;
            fade = MakeTexture(1, 64, (x, y) => 1f - y);
            vignette = MakeTexture(128, 128, (x, y) =>
            {
                float dx = x * 2f - 1f, dy = y * 2f - 1f;
                return Mathf.SmoothStep(0f, 1f, (dx * dx + dy * dy - 0.45f) / 1.4f);
            });
        }

        static Texture2D MakeTexture(int w, int h, System.Func<float, float, float> alpha)
        {
            var t = new Texture2D(w, h) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(w > 1 ? x / (w - 1f) : 0f, y / (h - 1f))));
            t.Apply();
            return t;
        }

        public static float PointerX => PlayerInput.Pointer.x / Scale;

        /// <summary>마우스가 이 칸 위에 있는지.</summary>
        public static bool Hover(float x, float y, float w, float h)
        {
            Vector2 p = PlayerInput.Pointer;
            return Px(x, y, w, h).Contains(new Vector2(p.x, Screen.height - p.y));
        }

        static Rect Px(float x, float y, float w, float h)
        {
            float s = Scale;
            return new Rect(Mathf.Round(x * s), Mathf.Round(y * s), Mathf.Max(1f, Mathf.Round(w * s)), Mathf.Max(1f, Mathf.Round(h * s)));
        }

        static void Paint(Rect r, Texture tex, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = Color.white;
        }

        public static void Box(float x, float y, float w, float h, Color c) => Paint(Px(x, y, w, h), Texture2D.whiteTexture, c);

        /// <summary>아래로 갈수록 진해지는 띠. 글자 뒤를 어둡게 받쳐 준다.</summary>
        public static void FadeUp(float x, float y, float w, float h, Color c) => Paint(Px(x, y, w, h), fade, c);

        public static void Vignette(float strength) => Paint(new Rect(0, 0, Screen.width, Screen.height), vignette, new Color(0, 0, 0, strength));

        public static void Outline(float x, float y, float w, float h, float line, Color c)
        {
            Box(x, y, w, line, c);
            Box(x, y + h - line, w, line, c);
            Box(x, y + line, line, h - line * 2, c);
            Box(x + w - line, y + line, line, h - line * 2, c);
        }

        static GUIStyle Style(Typeface face, float size, Color c, TextAnchor align)
        {
            int i = (int)face;
            if (styles[i] == null)
                styles[i] = new GUIStyle { font = Resources.Load<Font>("Fonts/" + FontFiles[i]), wordWrap = true };
            GUIStyle st = styles[i];
            st.fontSize = Mathf.RoundToInt(size * Scale);
            st.alignment = align;
            st.normal.textColor = c;
            return st;
        }

        public static void Text(string s, Typeface face, float size, Color c, float x, float y, float w, float h, TextAnchor align = TextAnchor.UpperLeft)
            => GUI.Label(Px(x, y, w, h), s, Style(face, size, c, align));

        public static float TextWidth(string s, Typeface face, float size)
            => Style(face, size, Color.white, TextAnchor.UpperLeft).CalcSize(new GUIContent(s)).x / Scale + 1f;

        public static float TextHeight(string s, Typeface face, float size, float width)
            => Style(face, size, Color.white, TextAnchor.UpperLeft).CalcHeight(new GUIContent(s), width * Scale) / Scale;
    }
}
