// 번개 강타: 뛰어올랐다가 땅에 내리꽂는다
// 특성: 낙뢰(착지 지점에 번개 3번), 충격 강타(감전 지대)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class LightningSmashSkill : PlayerSkill
{
    private const float RiseVelocity = 8.0f;
    private const float DropVelocity = 15.0f;
    private const float RiseDelay = 0.3f;
    private const float AfterDelay = 0.3f;
    private const int StrikeCount = 3;

    private readonly FighterAnchors anchors;
    private readonly ISkillAttributeQuery attributes;

    public LightningSmashSkill(FighterAnchors anchors, ISkillAttributeQuery attributes)
    {
        this.anchors = anchors;
        this.attributes = attributes;
    }

    public override string Id => FighterIds.LightningSmash;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool lightningStrike = attributes.Has(Id, FighterIds.LightningStrike);
        bool shockSmash = attributes.Has(Id, FighterIds.ShockSmash);

        host.SetState(ENormalState.Skill, Id, Id);
        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        host.SpawnEffect(FighterIds.Flash, host.CenterPos);

        // 도약
        host.Body.linearVelocity = new Vector2(0, RiseVelocity);
        var trail = host.SpawnEffect(FighterIds.LightningTrail, host.CenterPos);
        host.SpawnEffect(FighterIds.LightningSmashWave, host.Transform);
        if (!await host.WaitAttack(RiseDelay, ct))
            return false;

        // 내리꽂기
        host.Body.linearVelocity = new Vector2(host.Body.linearVelocityX, -DropVelocity);
        while (host.InAir && host.Body.linearVelocityY < -0.05f && !host.GroundDetected)
        {
            if (!await Wait.NextFixed(ct))
                return false;
        }

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, Id);
        host.SpawnAttack(Id, anchors.LightningSmash);

        if (lightningStrike)
            LightningStrike.Drop(host, anchors.LightningSmash.position, FighterIds.LightningSmashLightning, StrikeCount);
        if (shockSmash)
            host.SpawnAttack(FighterIds.LightningSmashLightningField, anchors.LightningSmash);

        if (!await host.WaitAttack(AfterDelay, ct))
            return false;

        if (trail)
            trail.SetActive(false);
        return true;
    }
}
