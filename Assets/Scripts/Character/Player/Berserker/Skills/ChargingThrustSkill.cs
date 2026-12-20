// 분노의 돌진: 자세를 잡았다가 전방으로 빠르게 돌진한다 (공중에서도 떨어지지 않는다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ChargingThrustSkill : PlayerSkill
{
    private const float ReadyDelay = 0.5f;
    private const float StartDelay = 0.1f;
    private const float ChargeSpeed = 50f;
    private const float ChargeLength = 8f;
    private const float AfterDelay = 0.25f;

    public override string Id => BerserkerIds.ChargingThrust;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        host.SetGravity(0);
        host.Body.linearVelocity = Vector2.zero;

        // 자세 잡기
        host.SetState(ENormalState.Skill, BerserkerIds.ChargingThrust, BerserkerIds.ChargingThrust);
        host.SpawnEffect(BerserkerIds.Flash, host.CenterPos);
        if (!await host.WaitAttack(ReadyDelay, ct))
            return false;

        host.SetTrigger(AnimNames.ComboAttack);
        if (!await host.WaitAttack(StartDelay, ct))
            return false;

        // 돌진
        host.SetTrigger(AnimNames.ComboAttack);
        if (!await host.ChargeForward(ChargeSpeed, 1.0f, ChargeLength, 1.0f, ct))
            return false;

        host.Body.linearVelocity = Vector2.zero;
        host.SetTrigger(AnimNames.ComboAttack);
        host.RestoreGravity();

        return await host.WaitAttack(AfterDelay, ct);
    }
}
