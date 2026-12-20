// 여러 캐릭터가 공통으로 쓰는 이펙트·오브젝트 프리팹 id
// 캐릭터 전용 id 는 그 캐릭터 스킬 쪽에 둔다.

public static class CombatIds
{
    public const string DownDust = "DownDust";
    public const string ShieldEffect = "ShieldEffect";
    public const string ShieldAppearEffect = "ShieldAppearEffect";
    public const string ShockHitEffect = "ShockHitEffect";
    public const string BurnHitEffect = "BurnHitEffect";
    public const string FrozenEndEffect = "FrozenEndEffect";
    public const string ProjectileDestroyEffect = "ProjectileDestroyEffect";
    public const string HealingEffect = "HealingEffect";
    public const string HealEffect = "HealEffect";

    // 버프 이펙트 프리팹 이름은 "{EBuffType}Effect" 규칙이다
    public static string BuffEffect(EBuffType type) => $"{type}Effect";
    // 무력화 순간 폭발 이펙트: "StaggerExplosion"
    public static string BuffExplosion(EBuffType type) => $"{type}Explosion";
}

// 스킬 특성(강화)이 추가하는 효과의 id
public static class AttributeIds
{
    // 스킬·공격에 붙는 패시브
    public const string SuperArmor = "SuperArmor";
    public const string DestroyProjectile = "DestroyProjectile";
    public const string IgnoreSuperArmor = "IgnoreSuperArmor";
    public const string LimitExplosion = "LimitExplosion";
    public const string PiercingMissile = "PiercingMissile";
    public const string ExplosionObject = "ExplosionObject";

    // 수치 조정
    public const string DamageUp = "DamageUp";
    public const string DamageMultiplier = "DamageMultiplier";
    public const string CriticalChanceUp = "CriticalChanceUp";
    public const string SizeUp = "SizeUp";
    public const string SpeedUp = "SpeedUp";
    public const string StackUp = "StackUp";
    public const string DurationUp = "DurationUp";
    public const string CoolTimeReduce = "CoolTimeReduce";
    public const string CoolTimeIncrease = "CoolTimeIncrease";
    public const string ReachUp = "ReachUp";
    public const string BuffCountUp = "BuffCountUp";
    public const string CanMove = "CanMove";
    public const string CountUp = "CountUp";
}
