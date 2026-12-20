// 연타주먹: 제자리에서 빠르게 주먹을 퍼붓고 마지막에 크게 한 방
// 특성: 움직이는 주먹(주먹이 투사체로 날아감), 횟수 증가

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class LightningPunchSkill : PlayerSkill
{
    private const int PunchCount = 10;
    private const float PunchInterval = 0.1f;
    private const float FinishDelay = 0.2f;
    private const float AfterDelay = 0.3f;
    private const float EffectRangeX = 0.75f;
    private const float EffectRangeY = 0.75f;

    private readonly FighterAnchors anchors;
    private readonly ISkillAttributeQuery attributes;

    public LightningPunchSkill(FighterAnchors anchors, ISkillAttributeQuery attributes)
    {
        this.anchors = anchors;
        this.attributes = attributes;
    }

    public override string Id => FighterIds.LightningPunch;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool movingPunch = attributes.Has(Id, FighterIds.MovingPunch);

        host.SetState(ENormalState.Skill, Id, Id);
        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        int count = PunchCount + CountBonus(attributes);
        for (int i = 0; i < count; i++)
        {
            if (movingPunch)
                host.SpawnAttack(FighterIds.LightningPunchMissile, anchors.LightningPunchMissile);
            else
                host.SpawnAttack(Id, anchors.LightningPunch);

            Vector2 origin = anchors.LightningPunch.position;
            var effectAt = new Vector2(origin.x + Random.Range(0f, EffectRangeX), origin.y + Random.Range(-EffectRangeY, EffectRangeY));
            host.SpawnEffect(FighterIds.LightningPunchEffect, effectAt);
            host.SpawnEffect(FighterIds.LightningEffect, effectAt);

            if (!await host.WaitAttack(PunchInterval, ct))
                return false;
        }

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, FighterIds.LightningPunchFinish);
        if (!await host.WaitAttack(FinishDelay, ct))
            return false;

        if (movingPunch)
        {
            host.SpawnAttack(FighterIds.LightningPunchFinishMissile, anchors.LightningPunchMissileFinish);
        }
        else
        {
            host.SpawnAttack(FighterIds.LightningPunchFinish, anchors.LightningPunchFinish);
            host.SpawnEffect(FighterIds.LightningEffect, anchors.LightningPunchFinish);
        }

        return await host.WaitAttack(AfterDelay, ct);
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
