// 파이터
// 공격 위치(Transform)를 들고, 평타와 스킬 목록을 Player 에 넘긴다. 동작 자체는 각 스킬 클래스에 있다.

using System.Collections.Generic;
using UnityEngine;

public class Player_Fighter : Player
{
    [Header("공격 위치")]
    [SerializeField] private Transform attack1Pos;
    [SerializeField] private Transform attack2Pos;
    [SerializeField] private Transform attack3Pos;
    [SerializeField] private Transform jumpAttackPos;
    [SerializeField] private Transform lightningKickPos;
    [SerializeField] private Transform lightningPunchPos;
    [SerializeField] private Transform lightningPunchFinishPos;
    [SerializeField] private Transform lightningPunchMissilePos;
    [SerializeField] private Transform lightningPunchMissileFinishPos;
    [SerializeField] private Transform lightningSmashPos;
    [SerializeField] private Transform strongPunchPos;
    [SerializeField] private Transform punchTrailPos;

    private FighterAnchors anchors;
    private Trace dashLightningTrace;

    protected override string CharacterId => FighterIds.Character;

    // 대시 중 몸 중심 뒤쪽에서 번개 트레일이 따라온다
    protected override void OnDashStart()
    {
        var lightning = SpawnEffect(FighterIds.LightningTrail, centerPos);
        if (!lightning)
            return;

        lightning.transform.position = centerPos.position + new Vector3(-FacingDir * DashEffectOffset, 0, 0);
        dashLightningTrace = lightning.GetComponent<Trace>();
        if (dashLightningTrace)
            dashLightningTrace.enabled = true;
    }

    protected override void OnDashEnd()
    {
        if (dashLightningTrace)
            dashLightningTrace.enabled = false;
        dashLightningTrace = null;
    }

    protected override IPlayerAttackSet CreateAttackSet()
    {
        return new FighterAttacks(Anchors);
    }

    protected override IEnumerable<PlayerSkill> CreateSkills(SkillServices services)
    {
        return new PlayerSkill[]
        {
            new LightningKickSkill(Anchors, services.Attributes),
            new LightningPunchSkill(Anchors, services.Attributes),
            new LightningSmashSkill(Anchors, services.Attributes),
            new StrongPunchSkill(Anchors, services.Attributes, services.Flow),
        };
    }

    private FighterAnchors Anchors => anchors ??= new FighterAnchors
    {
        Attack1 = attack1Pos,
        Attack2 = attack2Pos,
        Attack3 = attack3Pos,
        JumpAttack = jumpAttackPos,
        LightningKick = lightningKickPos,
        LightningPunch = lightningPunchPos,
        LightningPunchFinish = lightningPunchFinishPos,
        LightningPunchMissile = lightningPunchMissilePos,
        LightningPunchMissileFinish = lightningPunchMissileFinishPos,
        LightningSmash = lightningSmashPos,
        StrongPunch = strongPunchPos,
        PunchTrail = punchTrailPos,
    };
}
