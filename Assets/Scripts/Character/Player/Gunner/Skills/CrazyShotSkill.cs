// 정신나간 난사: 웃으며 총알을 흩뿌린다
// 특성: 마무리 사격(끝에 큰 한 발), 관통 연사(마무리 사격이 관통), 발 수 증가

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class CrazyShotSkill : PlayerSkill
{
    private const int BulletCount = 14;
    private const float ShotInterval = 0.1f;
    private const float Spread = 0.3f;
    private const int AngleSpread = 3;
    private const float AfterDelay = 0.5f;
    private const float FinishReadyDelay = 0.5f;
    private const float FinishAfterDelay = 0.2f;

    private readonly GunnerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;
    private readonly ISoundPlayer sound;

    public CrazyShotSkill(GunnerAnchors anchors, ISkillAttributeQuery attributes, ISoundPlayer sound)
    {
        this.anchors = anchors;
        this.attributes = attributes;
        this.sound = sound;
    }

    public override string Id => GunnerIds.CrazyShot;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool piercingStreak = attributes.Has(Id, GunnerIds.PiercingStreak);
        bool finishShot = attributes.Has(Id, GunnerIds.FinishShot);

        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        string element = GunnerElement.Current(host, true);
        string flashId = GunnerElement.Flash(element);
        host.SpawnEffect(flashId, host.CenterPos);

        host.SetState(ENormalState.Skill, GunnerIds.CrazyShotLoop, GunnerIds.CrazyShot);
        sound.Play(GunnerIds.Laugh);

        string objectId = GunnerElement.With(GunnerIds.CrazyShot, element);
        string effectId = GunnerElement.With(GunnerIds.CrazyShotEffect, element);

        int count = BulletCount + CountBonus(attributes);
        for (int i = 0; i < count; i++)
        {
            Vector2 origin = anchors.CrazyShot.position;
            float offset = Random.Range(-Spread, Spread);
            var at = new Vector2(origin.x + offset, origin.y + offset);

            var shot = host.SpawnAttack(objectId, at);
            if (shot)
                shot.transform.eulerAngles = new Vector3(0, 0, Random.Range(-AngleSpread, AngleSpread));

            host.SpawnEffect(effectId, at);
            if (!await host.WaitAttack(ShotInterval, ct))
                return false;
        }

        if (!finishShot)
        {
            host.SetState(ENormalState.Skill, AnimNames.ComboAttack, GunnerIds.CrazyShot);
            return await host.WaitAttack(AfterDelay, ct);
        }

        // 마무리 사격
        string finishId = piercingStreak ? GunnerIds.CrazyShotFinishPierce : GunnerIds.CrazyShotFinishObject;
        finishId = GunnerElement.With(finishId, element);

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack2, GunnerIds.CrazyShot);
        host.SpawnEffect(flashId, host.CenterPos);
        if (!await host.WaitAttack(FinishReadyDelay, ct))
            return false;

        sound.Play(GunnerIds.Laugh);
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack2, GunnerIds.CrazyShot);
        host.SpawnAttack(finishId, anchors.BigShot);
        return await host.WaitAttack(FinishAfterDelay, ct);
    }

    private int CountBonus(ISkillAttributeQuery attributes)
    {
        int bonus = 0;
        foreach (var upgrade in attributes.GetUpgrades(Id))
        {
            if (upgrade.upgradeId == AttributeIds.CountUp)
                bonus += upgrade.upgradeValue;
        }
        return bonus;
    }
}
