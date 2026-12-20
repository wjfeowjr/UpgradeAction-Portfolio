// 플레이어 입력 읽기 (Input System)
// 좌우 이동은 "나중에 누른 쪽"을 따른다. 좌우를 동시에 누르고 있다가 하나를 떼면 남은 쪽으로 이어서 걷는다.
// 스킬 코드는 입력 장치를 직접 읽지 않고 여기에만 묻는다.

using UnityEngine.InputSystem;

public class PlayerInputReader
{
    private readonly InputActionMap map;
    private readonly InputAction left;
    private readonly InputAction right;
    private readonly InputAction up;
    private readonly InputAction down;
    private readonly InputAction attack;
    private readonly InputAction jump;
    private readonly InputAction dash;
    private readonly InputAction potion;
    private readonly InputAction changeCharacter;
    private readonly InputAction[] skills;

    // 이동 방향 (한 번에 한쪽만 true)
    public bool IsLeftMove { get; private set; }
    public bool IsRightMove { get; private set; }
    public bool IsMoving => IsLeftMove || IsRightMove;

    public bool LeftHeld => left.IsPressed();
    public bool RightHeld => right.IsPressed();
    public bool DownHeld => down.IsPressed();

    // 방향키를 이번 프레임에 눌렀는지 (거너 속성 선택 등)
    public bool LeftPressed => left.WasPressedThisFrame();
    public bool RightPressed => right.WasPressedThisFrame();
    public bool UpPressed => up.WasPressedThisFrame();

    public bool AttackPressed => attack.WasPressedThisFrame();
    public bool JumpPressed => jump.WasPressedThisFrame();
    public bool DashPressed => dash.WasPressedThisFrame();
    public bool DashHeld => dash.IsPressed();
    public bool PotionPressed => potion.WasPressedThisFrame();
    public bool ChangeCharacterPressed => changeCharacter.WasPressedThisFrame();

    public int SkillSlotCount => skills.Length;
    public bool SkillPressed(int slot) => skills[slot].WasPressedThisFrame();
    public bool SkillHeld(int slot) => skills[slot].IsPressed();

    public PlayerInputReader(InputActionAsset actions)
    {
        map = actions.FindActionMap(InputNames.PlayerMap, throwIfNotFound: true);
        left = map.FindAction(InputNames.MoveLeft, true);
        right = map.FindAction(InputNames.MoveRight, true);
        up = map.FindAction(InputNames.MoveUp, true);
        down = map.FindAction(InputNames.MoveDown, true);
        attack = map.FindAction(InputNames.Attack, true);
        jump = map.FindAction(InputNames.Jump, true);
        dash = map.FindAction(InputNames.Dash, true);
        potion = map.FindAction(InputNames.Potion, true);
        changeCharacter = map.FindAction(InputNames.ChangeCharacter, true);

        skills = new InputAction[InputNames.SkillSlots.Length];
        for (int i = 0; i < skills.Length; i++)
            skills[i] = map.FindAction(InputNames.SkillSlots[i], true);
    }

    public void Enable() => map.Enable();

    // 좌우 방향 갱신. 매 프레임 호출한다.
    // controlEnabled 가 아니면 새로 누른 방향만 받고, 떼었을 때 반대쪽으로 넘어가지 않는다.
    // 반환값: 이동 키를 모두 떼어서 멈춰야 하면 true
    // 누름을 먼저, 뗌을 나중에 처리한다. 한 프레임 안에 눌렀다 뗀 키가 계속 눌린 것으로 남지 않게.
    public bool UpdateDirection(bool controlEnabled)
    {
        bool stopped = false;

        if (left.WasPressedThisFrame())
        {
            IsLeftMove = true;
            IsRightMove = false;
        }

        if (right.WasPressedThisFrame())
        {
            IsRightMove = true;
            IsLeftMove = false;
        }

        if (left.WasReleasedThisFrame())
        {
            IsLeftMove = false;
            if (right.IsPressed())
            {
                if (controlEnabled)
                    IsRightMove = true;
            }
            else
            {
                stopped = true;
            }
        }

        if (right.WasReleasedThisFrame())
        {
            IsRightMove = false;
            if (left.IsPressed())
            {
                if (controlEnabled)
                    IsLeftMove = true;
            }
            else
            {
                stopped = true;
            }
        }

        return stopped;
    }

    // 다른 캐릭터의 이동 방향을 이어받는다 (캐릭터 교체)
    public void CopyDirection(PlayerInputReader other)
    {
        IsLeftMove = other.IsLeftMove;
        IsRightMove = other.IsRightMove;
    }

    // 활성화 직후, 이미 누르고 있는 방향키를 반영한다. 방향이 이미 정해져 있으면 그대로 둔다.
    public void SyncHeldDirection()
    {
        if (IsMoving)
            return;

        bool leftHeld = left.IsPressed();
        bool rightHeld = right.IsPressed();
        if (leftHeld && !rightHeld)
            IsLeftMove = true;
        else if (rightHeld && !leftHeld)
            IsRightMove = true;
    }

    public void StopMove()
    {
        IsLeftMove = false;
        IsRightMove = false;
    }
}
