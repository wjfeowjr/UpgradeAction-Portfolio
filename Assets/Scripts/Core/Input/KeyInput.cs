// 액션 이름으로 입력을 읽는다 (Input System)
// Input.GetKey*(KeyCode) 대신 쓰는 키 입력. 키는 KeyBindingService 의 바인딩을 따른다.
// 메뉴는 MenuInput, 플레이어는 PlayerInputReader 를 쓴다.
using System.Collections.Generic;
using UnityEngine.InputSystem;

public static class KeyInput
{
    private static IKeyBindingService bindings;
    private static readonly Dictionary<string, InputAction> actions = new Dictionary<string, InputAction>();

    // 액션 이름이 비어 있으면(빈 스킬 슬롯 등) 누르지 않은 것으로 본다.

    // 이번 프레임에 눌렀는가
    public static bool Down(string actionName) => Get(actionName)?.WasPressedThisFrame() == true;

    // 누르고 있는가
    public static bool Held(string actionName) => Get(actionName)?.IsPressed() == true;

    // 이번 프레임에 떼었는가
    public static bool Up(string actionName) => Get(actionName)?.WasReleasedThisFrame() == true;

    // 화면에 보여 줄 키 이름 (키보드 바인딩)
    public static string Name(string actionName)
        => string.IsNullOrEmpty(actionName) ? string.Empty : KeyNames.Keyboard(Bindings, actionName);

    private static IKeyBindingService Bindings
    {
        get
        {
            // 도메인 리로드 없이 플레이를 다시 시작하면 서비스가 새로 만들어진다
            var current = Services.Get<IKeyBindingService>();
            if (!ReferenceEquals(current, bindings))
            {
                bindings = current;
                actions.Clear();
            }
            return bindings;
        }
    }

    private static InputAction Get(string actionName)
    {
        if (string.IsNullOrEmpty(actionName))
            return null;

        var keyBindings = Bindings;
        if (!actions.TryGetValue(actionName, out InputAction action))
        {
            action = keyBindings.Actions.FindAction(actionName, throwIfNotFound: true);
            action.Enable();
            actions.Add(actionName, action);
        }
        return action;
    }
}
