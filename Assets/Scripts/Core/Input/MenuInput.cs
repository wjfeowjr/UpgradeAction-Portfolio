// 메뉴 · 팝업 조작 입력 (이번 프레임에 눌렸는가)
// 방향은 Player 맵의 이동 키를 그대로 쓴다. 키 설정에서 방향키를 바꾸면 메뉴도 그 키로 움직인다.
// 확인 · 취소 · 삭제 · 복사는 UI 맵에 있다.

using UnityEngine;
using UnityEngine.InputSystem;

public interface IMenuInput
{
    bool Up { get; }
    bool Down { get; }
    bool Left { get; }
    bool Right { get; }
    bool Submit { get; }
    bool Cancel { get; }
    bool Delete { get; }
    bool Copy { get; }

    // 캐릭터 창에서 보고 있는 캐릭터 바꾸기 (Q / E)
    bool PrevCharacter { get; }
    bool NextCharacter { get; }

    // 누르고 있는 방향 (미니맵 카메라 이동). 가로 · 세로 각각 -1 / 0 / 1
    Vector2 Navigate { get; }

    // 미니맵 키 (미니맵을 닫을 때)
    bool Minimap { get; }
}

public class MenuInput : IMenuInput
{
    private readonly InputAction up;
    private readonly InputAction down;
    private readonly InputAction left;
    private readonly InputAction right;
    private readonly InputAction submit;
    private readonly InputAction cancel;
    private readonly InputAction delete;
    private readonly InputAction copy;
    private readonly InputAction prevCharacter;
    private readonly InputAction nextCharacter;
    private readonly InputAction minimap;

    public bool Up => up.WasPressedThisFrame();
    public bool Down => down.WasPressedThisFrame();
    public bool Left => left.WasPressedThisFrame();
    public bool Right => right.WasPressedThisFrame();
    public bool Submit => submit.WasPressedThisFrame();
    public bool Cancel => cancel.WasPressedThisFrame();
    public bool Delete => delete.WasPressedThisFrame();
    public bool Copy => copy.WasPressedThisFrame();
    public bool PrevCharacter => prevCharacter.WasPressedThisFrame();
    public bool NextCharacter => nextCharacter.WasPressedThisFrame();
    public bool Minimap => minimap.WasPressedThisFrame();

    public Vector2 Navigate => new Vector2(
        (right.IsPressed() ? 1f : 0f) - (left.IsPressed() ? 1f : 0f),
        (up.IsPressed() ? 1f : 0f) - (down.IsPressed() ? 1f : 0f));

    public MenuInput(InputActionAsset actions)
    {
        up = Enable(actions, InputNames.PlayerMap, InputNames.MoveUp);
        down = Enable(actions, InputNames.PlayerMap, InputNames.MoveDown);
        left = Enable(actions, InputNames.PlayerMap, InputNames.MoveLeft);
        right = Enable(actions, InputNames.PlayerMap, InputNames.MoveRight);
        submit = Enable(actions, InputNames.UIMap, InputNames.Submit);
        cancel = Enable(actions, InputNames.UIMap, InputNames.Cancel);
        delete = Enable(actions, InputNames.UIMap, InputNames.Delete);
        copy = Enable(actions, InputNames.UIMap, InputNames.Copy);
        prevCharacter = Enable(actions, InputNames.PlayerMap, InputNames.ChangeCharacterLeft);
        nextCharacter = Enable(actions, InputNames.PlayerMap, InputNames.ChangeCharacterRight);
        minimap = Enable(actions, InputNames.PlayerMap, InputNames.MiniMap);
    }

    private static InputAction Enable(InputActionAsset actions, string mapName, string actionName)
    {
        var action = actions.FindActionMap(mapName, throwIfNotFound: true).FindAction(actionName, throwIfNotFound: true);
        action.Enable();
        return action;
    }
}
