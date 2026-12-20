// 차지 크래시: 돌진하며 베고, 멈춰서 내리찍는다 (공중에서도 떨어지지 않는다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ChargeCrashSkill : PlayerSkill
{
    private const float ChargeSpeed = 16f;
    private const float ChargeLength = 5f;
    private const float SlashDelay = 0.35f;
    private const float SmashDelay = 0.25f;
    private const float AfterDelay = 0.4f;

    private readonly BerserkerAnchors anchors;

    public ChargeCrashSkill(BerserkerAnchors anchors)
    {
        this.anchors = anchors;
    }

    public override string Id => BerserkerIds.ChargeCrash;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        host.SetGravity(0);
        host.Body.linearVelocity = Vector2.zero;

        host.SetState(ENormalState.Skill, BerserkerIds.ChargeCrash, BerserkerIds.ChargeCrash);
        host.SpawnAttack(BerserkerIds.ChargeCrash, host.CenterPos);

        if (!await host.ChargeForward(ChargeSpeed, 1.0f, ChargeLength, 1.0f, ct))
            return false;

        host.SetTrigger(AnimNames.ComboAttack);
        host.SpawnAttack(BerserkerIds.ChargeCrashSlash, host.CenterPos);
        host.SpawnEffect(BerserkerIds.Flash, host.CenterPos);
        if (!await host.WaitAttack(SlashDelay, ct))
            return false;

        host.Body.linearVelocity = Vector2.zero;
        host.SetTrigger(AnimNames.ComboAttack);
        if (!await host.WaitAttack(SmashDelay, ct))
            return false;

        host.SpawnAttack(BerserkerIds.ChargeCrashSmash, anchors.ChargeCrashSmash);
        host.SpawnEffect(BerserkerIds.ChargeCrashSmashEffect, anchors.ChargeCrashSmashEffect);
        host.RestoreGravity();

        return await host.WaitAttack(AfterDelay, ct);
    }
}
