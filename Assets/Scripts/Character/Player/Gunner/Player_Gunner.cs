// 거너
// 공격 위치(Transform)를 들고, 평타와 스킬 목록을 Player 에 넘긴다. 동작 자체는 각 스킬 클래스에 있다.

using System.Collections.Generic;
using UnityEngine;

public class Player_Gunner : Player
{
    [Header("공격 위치")]
    [SerializeField] private Transform dashShotPos;
    [SerializeField] private Transform landingAttackPos;
    [SerializeField] private Transform landingEffectPos;
    [SerializeField] private Transform jumpAttackPos;
    [SerializeField] private Transform jumpEffectPos;
    [SerializeField] private Transform changeAttackPos;

    [SerializeField] private Transform grenadePos;
    [SerializeField] private Transform knockBackShotPos;
    [SerializeField] private Transform knockBackShotObjectPos;
    [SerializeField] private Transform crazyShotPos;
    [SerializeField] private Transform elementalInfusionPos;
    [SerializeField] private Transform bigShotPos;

    private GunnerAnchors anchors;

    protected override string CharacterId => GunnerIds.Character;

    protected override IPlayerAttackSet CreateAttackSet()
    {
        return new GunnerAttacks(Anchors);
    }

    protected override IEnumerable<PlayerSkill> CreateSkills(SkillServices services)
    {
        return new PlayerSkill[]
        {
            new GrenadeSkill(Anchors, services.Attributes, services.Sound),
            new KnockBackShotSkill(Anchors, services.Attributes),
            new CrazyShotSkill(Anchors, services.Attributes, services.Sound),
            new ElementalInfusionSkill(Anchors, services.Attributes, services.Sound, services.Keys),
            new BigShotSkill(Anchors, services.Sound),
        };
    }

    // 대시하며 뒤로 한 발 쏜다
    protected override void OnDashStart()
    {
        SpawnAttack(GunnerIds.DashShot, dashShotPos);
    }

    private GunnerAnchors Anchors => anchors ??= new GunnerAnchors
    {
        DashShot = dashShotPos,
        LandingAttack = landingAttackPos,
        LandingEffect = landingEffectPos,
        JumpAttack = jumpAttackPos,
        JumpEffect = jumpEffectPos,
        ChangeAttack = changeAttackPos,
        Grenade = grenadePos,
        KnockBackShot = knockBackShotPos,
        KnockBackShotObject = knockBackShotObjectPos,
        CrazyShot = crazyShotPos,
        ElementalInfusion = elementalInfusionPos,
        BigShot = bigShotPos,
    };
}
