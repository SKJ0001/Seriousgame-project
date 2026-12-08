// 입력 읽기 한곳 — 새 입력 방식(Input System)만 켠 프로젝트에서도, 옛 방식(Input Manager)만 켠 프로젝트에서도 같은 코드로 동작
//   Unity 6 새 프로젝트는 기본이 새 입력 방식뿐이라 Input.GetKeyDown 같은 옛 방식 호출은 Play 중 매 프레임 오류가 남(12/7 Play 확인에서 발견)
//   화면 UI·W 시야·가방 스크립트는 모두 이걸 씀. 키 이름은 옛 KeyCode 그대로: RbInput.Down(KeyCode.Tab), RbInput.Click, RbInput.Mouse
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rainbow.Playtest.V2Art
{
public static class RbInput
{
#if ENABLE_INPUT_SYSTEM
    public static Vector2 Mouse => UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : new Vector2(-1, -1);
    public static bool Click => UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame;
    public static bool Down(KeyCode k) { var key = ToKey(k); return key != Key.None && Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame; }
    static Key ToKey(KeyCode k)
    {
        if (k >= KeyCode.A && k <= KeyCode.Z) return Key.A + (k - KeyCode.A);
        if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return k == KeyCode.Alpha0 ? Key.Digit0 : Key.Digit1 + (k - KeyCode.Alpha1);
        if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) return k == KeyCode.Keypad0 ? Key.Numpad0 : Key.Numpad1 + (k - KeyCode.Keypad1);
        return k switch
        {
            KeyCode.Space => Key.Space, KeyCode.Tab => Key.Tab, KeyCode.Escape => Key.Escape,
            KeyCode.Return => Key.Enter, KeyCode.KeypadEnter => Key.NumpadEnter,
            KeyCode.LeftArrow => Key.LeftArrow, KeyCode.RightArrow => Key.RightArrow, KeyCode.UpArrow => Key.UpArrow, KeyCode.DownArrow => Key.DownArrow,
            _ => Key.None
        };
    }
#else
    public static Vector2 Mouse => Input.mousePosition;
    public static bool Click => Input.GetMouseButtonDown(0);
    public static bool Down(KeyCode k) => Input.GetKeyDown(k);
#endif
}

}
