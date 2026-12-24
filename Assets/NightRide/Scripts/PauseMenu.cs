using UnityEngine;

namespace NightRide
{
    /// <summary>Esc로 여는 메뉴. 달리는 중이면 게임을 멈추고, 타이틀에서는 설정 창으로 쓴다.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        enum Item { None, Resume, Volume, Sensitivity, Fullscreen, Title, Quit }

        const float W = 640f, Row = 74f, SliderX = 250f, SliderW = 270f;

        public bool Open { get; private set; }
        System.Func<HudScreen> screen;
        System.Action toTitle;
        Mixer mixer;
        Item pointed, held;

        public static PauseMenu Build(GameObject on, Mixer mixer, System.Func<HudScreen> screen, System.Action toTitle)
        {
            PauseMenu m = on.AddComponent<PauseMenu>();
            m.mixer = mixer;
            m.screen = screen;
            m.toTitle = toTitle;
            m.Close();
            return m;
        }

        public void Show()
        {
            Open = true;
            pointed = held = Item.None;
            PlayerInput.Blocked = true;
            // 타이틀에서는 음량을 들으면서 맞출 수 있게 멈추지 않는다.
            bool freeze = screen() != HudScreen.Title;
            Time.timeScale = freeze ? 0f : 1f;
            AudioListener.pause = freeze;
            ShowCursor(true);
        }

        public void Close()
        {
            Open = false;
            PlayerInput.Blocked = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ShowCursor(screen() == HudScreen.Title);
        }

        public static void ShowCursor(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = on;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && !Open && screen != null && screen() == HudScreen.Play) Show();
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void Update()
        {
            if (PlayerInput.Menu)
            {
                if (held != Item.None) Settings.Save();
                if (Open) Close(); else Show();
                return;
            }
            if (!Open) return;

            if (PlayerInput.Click)
            {
                if (pointed == Item.Volume || pointed == Item.Sensitivity) held = pointed;
                else if (pointed != Item.None) { mixer.PlayMenu(mixer.Bank.Click); Press(pointed); return; }
            }
            if (held == Item.None) return;
            float value = Mathf.InverseLerp(Left + SliderX, Left + SliderX + SliderW, Ui.PointerX);
            if (held == Item.Volume) Settings.SetVolume(value);
            else Settings.SetSensitivity(value);
            if (PlayerInput.Held) return;
            held = Item.None;
            Settings.Save();
            mixer.PlayMenu(mixer.Bank.Click);
        }

        void Press(Item item)
        {
            switch (item)
            {
                case Item.Resume: Close(); break;
                case Item.Fullscreen: Settings.ToggleFullscreen(); break;
                case Item.Title:
                    Close();
                    toTitle();
                    break;
                case Item.Quit:
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    break;
            }
        }

        // ---------- 그리기 ----------

        static float Left => (Ui.Width - W) / 2f;

        public void Draw()
        {
            if (!Open) return;
            pointed = Item.None;
            bool title = screen() == HudScreen.Title;
            int rows = title ? 5 : 6;
            float h = 130f + rows * Row + 24f, y = (Ui.Height - h) / 2f;
            Ui.Box(0, 0, Ui.Width, Ui.Height, new Color(0, 0, 0, 0.62f));
            Ui.Box(Left, y, W, h, new Color(0.045f, 0.04f, 0.035f, 0.96f));
            Ui.Box(Left, y, W, 6, Hud.Amber);
            Ui.Text(title ? Lang.T("설정") : Lang.T("일시정지"), Typeface.Title, 46, Hud.Cream, Left + 44, y + 34, W - 88, 66, TextAnchor.MiddleLeft);
            y += 124f;

            Slider(Item.Volume, Lang.T("음량"), Settings.Volume, ref y);
            Slider(Item.Sensitivity, Lang.T("마우스 감도"), Settings.Sensitivity, ref y);
            Choice(Item.Fullscreen, Lang.T("전체 화면"), Settings.Fullscreen ? Lang.T("켬") : Lang.T("끔"), ref y);
            Choice(Item.Resume, title ? Lang.T("닫기") : Lang.T("계속 운전하기"), "Esc", ref y);
            if (!title) Choice(Item.Title, Lang.T("타이틀로"), "", ref y);
            Choice(Item.Quit, Lang.T("게임 끝내기"), "", ref y);
        }

        bool Back(Item item, float y)
        {
            bool over = held == Item.None ? Ui.Hover(Left + 20, y, W - 40, Row - 8) : held == item;
            if (!over) return false;
            pointed = item;
            Ui.Box(Left + 20, y, W - 40, Row - 8, new Color(1f, 1f, 1f, 0.07f));
            Ui.Box(Left + 20, y, 4, Row - 8, Hud.Amber);
            return true;
        }

        void Slider(Item item, string label, float value, ref float y)
        {
            const float h = Row - 8;
            bool over = Back(item, y);
            Ui.Text(label, Typeface.Bold, 28, Hud.Cream, Left + 44, y, SliderX - 54, h, TextAnchor.MiddleLeft);
            float x = Left + SliderX, line = y + h / 2f - 3f;
            Ui.Box(x, line, SliderW, 6, new Color(1f, 1f, 1f, 0.16f));
            Ui.Box(x, line, SliderW * value, 6, Hud.Amber);
            Ui.Box(x + SliderW * value - 6, line - 11, 12, 28, over ? Color.white : Hud.Cream);
            Ui.Text(Mathf.RoundToInt(value * 100f).ToString(), Typeface.Bold, 24, Hud.Muted, x + SliderW, y, W - SliderX - SliderW - 40, h, TextAnchor.MiddleRight);
            y += Row;
        }

        void Choice(Item item, string label, string state, ref float y)
        {
            const float h = Row - 8;
            bool over = Back(item, y);
            Ui.Text(label, Typeface.Bold, 28, over ? Color.white : Hud.Cream, Left + 44, y, W - 200, h, TextAnchor.MiddleLeft);
            if (state != "") Ui.Text(state, Typeface.Bold, 24, over ? Hud.Amber : Hud.Muted, Left + W - 200, y, 160, h, TextAnchor.MiddleRight);
            y += Row;
        }
    }
}
