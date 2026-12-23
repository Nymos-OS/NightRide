using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NightRide
{
    /// <summary>새 Input System과 구 Input Manager 어느 설정에서도 동작한다.</summary>
    public static class PlayerInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool Down(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        public static bool Accept => Down(Key.Space);
        public static bool Refuse => Down(Key.R);
        public static bool Pump => Down(Key.E);
        public static bool Flashlight => Down(Key.F);
        public static bool Window => Down(Key.W);
        public static bool Horn => Down(Key.H);
        /// <summary>이번 프레임에 고른 질문 번호. 없으면 -1.</summary>
        public static int Question => Down(Key.Digit1) ? 0 : Down(Key.Digit2) ? 1 : Down(Key.Digit3) ? 2 : Down(Key.Digit4) ? 3 : -1;
        public static bool Notes => Keyboard.current != null && Keyboard.current[Key.Tab].isPressed;
        public static bool Zoom => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        /// <summary>마우스 위치. 왼쪽 아래가 원점인 화면 픽셀이다.</summary>
        public static Vector2 Pointer => Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1f, -1f);
        public static Vector2 Look => Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.08f : Vector2.zero;
#else
        public static bool Accept => Input.GetKeyDown(KeyCode.Space);
        public static bool Refuse => Input.GetKeyDown(KeyCode.R);
        public static bool Pump => Input.GetKeyDown(KeyCode.E);
        public static bool Flashlight => Input.GetKeyDown(KeyCode.F);
        public static bool Window => Input.GetKeyDown(KeyCode.W);
        public static bool Horn => Input.GetKeyDown(KeyCode.H);
        /// <summary>이번 프레임에 고른 질문 번호. 없으면 -1.</summary>
        public static int Question
        {
            get
            {
                for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
                return -1;
            }
        }
        public static bool Notes => Input.GetKey(KeyCode.Tab);
        public static bool Zoom => Input.GetMouseButton(1);
        public static bool Click => Input.GetMouseButtonDown(0);
        public static Vector2 Pointer => Input.mousePosition;
        public static Vector2 Look => new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 1.6f;
#endif
    }
}
