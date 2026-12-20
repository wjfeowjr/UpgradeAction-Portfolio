// Resources/Input/GameInput.inputactions 의 맵·액션·컨트롤 스킴 이름
// 에셋에서 이름을 바꾸면 여기도 같이 바꾼다.

public static class InputNames
{
    public const string AssetPath = "Input/GameInput"; // Resources.Load 경로

    // 컨트롤 스킴 (= 바인딩 그룹)
    public const string KeyboardScheme = "Keyboard";
    public const string GamepadScheme = "Gamepad";

    // 액션 맵
    public const string PlayerMap = "Player";

    // Player 맵 액션
    // 이동은 방향마다 버튼 액션이다. 좌우를 동시에 누르면 나중에 누른 쪽을 따르려면
    // 방향별로 누름·뗌을 알아야 해서 2DVector 컴포지트를 쓰지 않는다.
    public const string MoveLeft = "MoveLeft";
    public const string MoveRight = "MoveRight";
    public const string MoveUp = "MoveUp";
    public const string MoveDown = "MoveDown";
    public const string Attack = "Attack";
    public const string Jump = "Jump";
    public const string Dash = "Dash";
    public const string Skill1 = "Skill1";
    public const string Skill2 = "Skill2";
    public const string Skill3 = "Skill3";
    public const string Skill4 = "Skill4";
    public const string Potion = "Potion";
    public const string ChangeCharacter = "ChangeCharacter";
    public const string ChangeCharacterLeft = "ChangeCharacterLeft";
    public const string ChangeCharacterRight = "ChangeCharacterRight";
    public const string CharacterInfo = "CharacterInfo";
    public const string MiniMap = "MiniMap";
    public const string Pause = "Pause";

    // 메뉴 · 팝업 맵 (방향은 Player 맵의 이동 액션을 같이 쓴다)
    public const string UIMap = "UI";
    public const string Submit = "Submit";
    public const string Cancel = "Cancel";
    public const string Delete = "Delete";
    public const string Copy = "Copy";

    // 스킬 슬롯 순서대로
    public static readonly string[] SkillSlots = { Skill1, Skill2, Skill3, Skill4 };
}
