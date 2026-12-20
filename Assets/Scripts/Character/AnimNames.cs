// 애니메이터 파라미터와 애니메이션 id
// 트리거 이름은 애니메이터 컨트롤러의 파라미터와 같아야 한다.
// 애니메이션 id 는 Animations.json 의 id 와 같아야 한다 (이동/방향전환 가능 여부를 찾는 키).

using UnityEngine;

public static class AnimNames
{
    // 상태를 되돌릴 때 쓰는 특수 값: 지상이면 Idle/Move, 공중이면 JumpDown 으로 바뀐다
    public const string Normal = "Normal";

    public const string Idle = "Idle";
    public const string Move = "Move";
    public const string Jump = "Jump";
    public const string JumpDown = "JumpDown";
    public const string Attack = "Attack";
    public const string Attack1 = "Attack1";
    public const string Attack2 = "Attack2";
    public const string Attack3 = "Attack3";
    public const string ComboAttack = "ComboAttack";
    public const string ComboAttack2 = "ComboAttack2";
    public const string CycleAttack = "CycleAttack";
    public const string JumpAttack = "JumpAttack";
    public const string JumpAttackEnd = "JumpAttack_End";
    public const string ChangeAttack = "ChangeAttack";
    public const string Dash = "Dash";
    public const string PotionDrink = "PotionDrink";

    public const string Grabbed = "Grabbed";
    public const string Airborne = "Airborne";
    public const string AirborneDown = "AirborneDown";
    public const string Down = "Down";
    public const string Stun = "Stun";
    public const string Stagger = "Stagger";
    public const string Damaged = "Damaged";
    public const string Die = "Die";

    // Animations.json 에서 모든 캐릭터에 적용되는 행
    public const string AllCaster = "All";

    // float 파라미터
    public static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
    public static readonly int AttackSpeed = Animator.StringToHash("AttackSpeed");
    public static readonly int IgnoreTime = Animator.StringToHash("IgnoreTime");
}
