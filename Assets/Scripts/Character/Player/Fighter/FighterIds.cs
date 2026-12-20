// 파이터 스킬 · 공격 · 이펙트 id (프리팹 이름, Skill.json / Attack.json / SpawnedObject.json 의 id)

public static class FighterIds
{
    public const string Character = "Fighter";

    // 스킬
    public const string Dash = "Fighter_Dash";
    public const string LightningKick = "Fighter_LightningKick";
    public const string LightningPunch = "Fighter_LightningPunch";
    public const string LightningSmash = "Fighter_LightningSmash";
    public const string StrongPunch = "Fighter_StrongPunch";

    // 평타
    public const string Attack1 = "Fighter_Attack1";
    public const string Attack2 = "Fighter_Attack2";
    public const string Attack3 = "Fighter_Attack3";
    public const string JumpAttack = "Fighter_JumpAttack";
    public const string JumpAttackTrail = "Fighter_JumpAttack_Trail";
    public const string ChangeAttack = "Fighter_ChangeAttack";
    public const string PunchTrail = "Fighter_PunchTrail";

    // 공중제비 차기
    public const string LightningKickWave = "Fighter_LightningKick_Wave";

    // 연타주먹
    public const string LightningPunchMissile = "Fighter_LightningPunch_Missile";
    public const string LightningPunchFinish = "Fighter_LightningPunch_Finish";
    public const string LightningPunchFinishMissile = "Fighter_LightningPunch_Finish_Missile";
    public const string LightningPunchEffect = "Fighter_LightningPunch_Effect";

    // 번개 강타
    public const string LightningSmashWave = "Fighter_LightningSmash_Wave";
    public const string LightningSmashLightning = "Fighter_LightningSmash_Lightning";
    public const string LightningSmashLightningField = "Fighter_LightningSmash_LightningField";
    public const string LightningTrail = "Fighter_LightningTrail";

    // 메가톤 강철주먹
    public const string StrongPunchReady = "Fighter_StrongPunch_Ready";
    public const string StrongPunchWave = "Fighter_StrongPunch_Wave";
    public const string StrongPunchJust = "Fighter_StrongPunch_Just";
    public const string CounterGuardEffect = "Berserker_SwordCounter_GuardEffect"; // 광전사 반격과 같은 이펙트

    // 공용 연출
    public const string Flash = "Fighter_Flash";
    public const string LightningEffect = "Fighter_LightningEffect";

    // 특성
    public const string KickWave = "KickWave";
    public const string MovingPunch = "MovingPunch";
    public const string LightningStrike = "LightningStrike";
    public const string ShockSmash = "ShockSmash";
    public const string LightningIron = "LightningIron";
    public const string CounterPunch = "CounterPunch";
}
