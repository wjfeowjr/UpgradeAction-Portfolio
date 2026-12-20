// 캐릭터 상태 · 전투 관련 열거형

// 기본 상태 모션
public enum ENormalState
{
    Normal, // 상태를 되돌릴 때 쓰는 특수 값 (지상 Idle/Move, 공중 Jump 로 풀린다)
    Idle,
    Move,
    Jump,
    Landing,
    Leap,
    Attack,
    JumpAttack,
    Dash,
    Skill,
    Potion,
    Grabbed,
    Airborne,
    Down,
    Stun,
    Damaged,
    Appear,
    AppearEnd,
    Die,
    Stagger,
    Frozen,
}

// 실제 이동 중인지
public enum EMoveState
{
    Stopping,
    Moving,
}

// 지상 / 공중
public enum ELandingState
{
    Ground,
    Air,
}

// 피격 시 리액션을 받는지 결정하는 바디 타입
public enum EBodyType
{
    Normal,
    SuperArmor,
    HeavyArmor,
    StrongArmor,
    HyperArmor,
    UnChange,
    Counter,
}

public enum EBuffType
{
    // 디버프
    Stun,
    Stagger,
    ArmorBreak,
    Frozen,
    Shock,
    Burn,

    // 버프
    AttackSpeedUpPercent,
    MoveSpeedUpPercent,
    Shield,
    PowerUpPercent,
    ElementalIce,
    ElementalLightning,
    ElementalFire,
}

// 공격이 주는 피격 리액션
public enum EEffectType
{
    Damaged,
    Airborne,
}

// 넉백 방향 결정 방식
public enum EDirectionType
{
    Fixed,    // 시전자가 보는 방향으로만 민다
    Relative, // 판정 위치 기준으로 양옆으로 민다
}

// 진영. 공격은 다른 진영만 때린다.
public enum Faction
{
    None, // 함정 등 시전자가 없는 공격
    Player,
    Monster,
    Npc,
}
