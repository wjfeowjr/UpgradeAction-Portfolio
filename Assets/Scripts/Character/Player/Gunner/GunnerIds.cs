// 거너 스킬 · 공격 · 이펙트 id (프리팹 이름, Skill.json / Attack.json / SpawnedObject.json 의 id)

public static class GunnerIds
{
    public const string Character = "Gunner";

    // 스킬
    public const string Dash = "Gunner_Dash";
    public const string Grenade = "Gunner_Grenade";
    public const string KnockBackShot = "Gunner_KnockBackShot";
    public const string CrazyShot = "Gunner_CrazyShot";
    public const string ElementalInfusion = "Gunner_ElementalInfusion";
    public const string BigShot = "Gunner_BigShot";

    // 평타
    public const string Attack1Effect = "Gunner_Attack1_Effect";
    public const string Attack1Object = "Gunner_Attack1_Object";
    public const string Attack2Effect = "Gunner_Attack2_Effect";
    public const string Attack2Object = "Gunner_Attack2_Object";
    public const string JumpAttackObject = "Gunner_JumpAttack_Object";
    public const string ChangeAttack = "Gunner_ChangeAttack";
    public const string DashShot = "Gunner_DashShot";

    // 수류탄
    public const string GrenadeObject = "Gunner_Grenade_Object";

    // 넉백샷
    public const string KnockBackShotReady = "Gunner_KnockBackShot_Ready";
    public const string KnockBackShotObject = "Gunner_KnockBackShot_Object";
    public const string BigSuffix = "_Big";

    // 정신나간 난사
    public const string CrazyShotLoop = "Gunner_CrazyShot2"; // 난사 중 애니메이션 트리거
    public const string CrazyShotEffect = "Gunner_CrazyShot_Effect";
    public const string CrazyShotFinishObject = "Gunner_CrazyShot_Finish_Object";
    public const string CrazyShotFinishPierce = "Gunner_CrazyShot_Finish_Pierce";

    // 속성 주입
    public const string ElementalInfusionSelect = "Gunner_ElementalInfusion_Select";

    // 빅샷
    public const string BigShotReady = "Gunner_BigShot_Ready";

    // 공용 연출
    public const string Flash = "Gunner_Flash";
    public const string ChargeEffect = "GunnerChargeEffect";
    public const string Laugh = "Gunner_Laugh";

    // 특성
    public const string UnstoppableThrow = "UnstoppableThrow";
    public const string MadBomber = "MadBomber";
    public const string PowerfulGunpowder = "PowerfulGunpowder";
    public const string LongShot = "LongShot";
    public const string PiercingStreak = "PiercingStreak";
    public const string FinishShot = "FinishShot";
    public const string FinishingExplosion = "FinishingExplosion";
}
