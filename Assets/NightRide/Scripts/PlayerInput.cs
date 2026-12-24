using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace NightRide
{
    /// <summary>새 Input System과 구 Input Manager 어느 설정에서도 동작한다.</summary>
    public static class PlayerInput
    {
        /// <summary>메뉴가 열려 있으면 운전 조작을 모두 막는다. 메뉴 키와 마우스 위치, 클릭은 계속 받는다.</summary>
        public static bool Blocked;

#if ENABLE_INPUT_SYSTEM
        public static bool Menu => Pressed(Key.Escape);
        static bool Down(Key key) => !Blocked && Pressed(key);
        static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        public static bool Accept => Down(Key.Space);
        public static bool Refuse => Down(Key.R);
        public static bool Pump => Down(Key.E);
        public static bool Flashlight => Down(Key.F);
        public static bool Window => Down(Key.W);
        public static bool Horn => Down(Key.H);
        /// <summary>이번 프레임에 고른 질문 번호. 없으면 -1.</summary>
        public static int Question => Down(Key.Digit1) ? 0 : Down(Key.Digit2) ? 1 : Down(Key.Digit3) ? 2 : Down(Key.Digit4) ? 3 : -1;
        public static bool Notes => !Blocked && Keyboard.current != null && Keyboard.current[Key.Tab].isPressed;
        public static bool Zoom => !Blocked && Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static bool Click => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool Held => Mouse.current != null && Mouse.current.leftButton.isPressed;
        /// <summary>마우스 위치. 왼쪽 아래가 원점인 화면 픽셀이다.</summary>
        public static Vector2 Pointer => Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(-1f, -1f);
        public static Vector2 Look => !Blocked && Mouse.current != null ? Mouse.current.delta.ReadValue() * 0.08f : Vector2.zero;
#else
        public static bool Menu => Input.GetKeyDown(KeyCode.Escape);
        static bool Down(KeyCode key) => !Blocked && Input.GetKeyDown(key);
        public static bool Accept => Down(KeyCode.Space);
        public static bool Refuse => Down(KeyCode.R);
        public static bool Pump => Down(KeyCode.E);
        public static bool Flashlight => Down(KeyCode.F);
        public static bool Window => Down(KeyCode.W);
        public static bool Horn => Down(KeyCode.H);
        /// <summary>이번 프레임에 고른 질문 번호. 없으면 -1.</summary>
        public static int Question
        {
            get
            {
                for (int i = 0; i < 4; i++) if (Down(KeyCode.Alpha1 + i)) return i;
                return -1;
            }
        }
        public static bool Notes => !Blocked && Input.GetKey(KeyCode.Tab);
        public static bool Zoom => !Blocked && Input.GetMouseButton(1);
        public static bool Click => Input.GetMouseButtonDown(0);
        public static bool Held => Input.GetMouseButton(0);
        public static Vector2 Pointer => Input.mousePosition;
        public static Vector2 Look => Blocked ? Vector2.zero : new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 1.6f;
#endif
    }
}
