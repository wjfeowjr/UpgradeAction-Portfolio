// 광전사
// 공격 위치(Transform)를 들고, 평타와 스킬 목록을 Player 에 넘긴다. 동작 자체는 각 스킬 클래스에 있다.

using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Player_Berserker : Player
{
    [Header("공격 위치")]
    [SerializeField] private Transform attack1Pos;
    [SerializeField] private Transform attack2Pos;
    [SerializeField] private Transform attack3Pos;
    [SerializeField] private Transform jumpAttackPos;
    [SerializeField] private Transform jumpAttack1Pos;
    [SerializeField] private Transform jumpAttack2Pos;
    [SerializeField] private Transform changeAttackPos;

    [SerializeField] private Transform upperSlashPos;
    [SerializeField] private Transform upperSlashComboPos;
    [SerializeField] private Transform crashPos;
    [SerializeField] private Transform crashExplosionPos;
    [SerializeField] private Transform fireStrikePos;
    [SerializeField] private Transform fireStrikeChargePos;
    [SerializeField] private Transform swordCounterPos;
    [SerializeField] private Transform swordCounterEffectPos;
    [SerializeField] private Transform swordCounterChargePos;
    [SerializeField] private Transform swordCounterGuardEffectPos;
    [SerializeField] private Transform chargeCrashSmashPos;
    [SerializeField] private Transform chargeCrashSmashEffectPos;

    private BerserkerAnchors anchors;

    protected override string CharacterId => BerserkerIds.Character;

    protected override IPlayerAttackSet CreateAttackSet()
    {
        return new BerserkerAttacks(Anchors);
    }

    protected override IEnumerable<PlayerSkill> CreateSkills(SkillServices services)
    {
        return new PlayerSkill[]
        {
            new UpperSlashSkill(Anchors, services.Attributes, services.Sound),
            new FireStrikeSkill(Anchors, services.Attributes),
            new SwordCounterSkill(Anchors, services.Attributes, services.Flow, services.Sound),
            new CrashSkill(Anchors, services.Attributes),
            new ChargeCrashSkill(Anchors),
            new ChargingThrustSkill(),
        };
    }

    private BerserkerAnchors Anchors => anchors ??= new BerserkerAnchors
    {
        Attack1 = attack1Pos,
        Attack2 = attack2Pos,
        Attack3 = attack3Pos,
        JumpAttack = jumpAttackPos,
        JumpAttack1 = jumpAttack1Pos,
        JumpAttack2 = jumpAttack2Pos,
        ChangeAttack = changeAttackPos,
        UpperSlash = upperSlashPos,
        UpperSlashCombo = upperSlashComboPos,
        Crash = crashPos,
        CrashExplosion = crashExplosionPos,
        FireStrike = fireStrikePos,
        FireStrikeCharge = fireStrikeChargePos,
        SwordCounter = swordCounterPos,
        SwordCounterEffect = swordCounterEffectPos,
        SwordCounterCharge = swordCounterChargePos,
        SwordCounterGuardEffect = swordCounterGuardEffectPos,
        ChargeCrashSmash = chargeCrashSmashPos,
        ChargeCrashSmashEffect = chargeCrashSmashEffectPos,
    };

    // 연출용 박살내기 (피해 없이 내리찍는 모습만)
    public async UniTask<bool> EventCrash()
    {
        const float riseDelay = 0.5f;
        const float smashDelay = 0.05f;
        const float riseVelocity = 8.0f;
        const float dropVelocity = 20.0f;

        var ct = action.Restart();
        SpawnAttack(BerserkerIds.Flash, centerPos);
        StateSetting(ENormalState.Skill, BerserkerIds.Crash, BerserkerIds.Crash);

        body.linearVelocity = new Vector2(0, riseVelocity);
        if (!await WaitAttack(riseDelay, ct))
            return false;

        body.linearVelocityY = -dropVelocity;
        if (!await Wait.Until(() => !IsInAir, ct))
            return false;

        StateSetting(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.CrashSmash);
        if (!await WaitAttack(smashDelay, ct))
            return false;

        SpawnAttack(BerserkerIds.Crash, crashPos);
        SpawnAttack(BerserkerIds.CrashExplosion, crashExplosionPos);
        return true;
    }
}
