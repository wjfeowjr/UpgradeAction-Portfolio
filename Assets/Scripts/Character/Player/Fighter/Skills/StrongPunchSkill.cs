// 메가톤 강철주먹: 힘을 모았다가 강하게 내지른다
// 특성: 카운터 펀치(모으는 동안 맞으면 반격 → 슬로우모션 후 강화 펀치), 번개 강철(펀치 후 번개 5번)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class StrongPunchSkill : PlayerSkill
{
    private const float StartDelay = 0.15f;
    private const float ChargeTime = 0.5f;
    private const float PunchDelay = 0.05f;
    private const float AfterDelay = 0.5f;
    private const float SlowTimeScale = 0.05f;
    private const float SlowHoldTime = 0.06f; // 게임 시간 기준 (슬로우 중이라 실제로는 길다)
    private const int StrikeCount = 5;

    private readonly FighterAnchors anchors;
    private readonly ISkillAttributeQuery attributes;
    private readonly IGameFlow flow;

    public StrongPunchSkill(FighterAnchors anchors, ISkillAttributeQuery attributes, IGameFlow flow)
    {
        this.anchors = anchors;
        this.attributes = attributes;
        this.flow = flow;
    }

    public override string Id => FighterIds.StrongPunch;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool lightningIron = attributes.Has(Id, FighterIds.LightningIron);
        bool counterPunch = attributes.Has(Id, FighterIds.CounterPunch);

        host.IsCounterAttack = false;
        host.SetState(ENormalState.Skill, Id, Id);
        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        if (!await host.WaitAttack(StartDelay, ct))
            return false;

        host.SpawnEffect(FighterIds.Flash, host.CenterPos);
        host.SpawnEffect(FighterIds.StrongPunchReady, host.Transform);

        if (counterPunch)
        {
            host.SetBodyType(EBodyType.Counter);
            float elapsed = 0;
            while (elapsed < ChargeTime && !host.IsCounterAttack)
            {
                elapsed += Time.deltaTime;
                if (!await Wait.NextFrame(ct))
                    return false;
            }
            host.ResetBodyType();
        }
        else if (!await host.WaitAttack(ChargeTime, ct))
        {
            return false;
        }

        bool countered = host.IsCounterAttack;
        if (countered)
        {
            host.SpawnEffect(FighterIds.CounterGuardEffect, host.CenterPos);
            host.Immortal = true;
            flow.BaseTimeScale = SlowTimeScale;

            if (!await Wait.Plain(SlowHoldTime, ct))
                return false;

            flow.BaseTimeScale = 1f;
        }

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, Id);
        host.SpawnEffect(FighterIds.StrongPunchWave, host.Transform);
        if (!await host.WaitAttack(PunchDelay, ct))
            return false;

        host.SpawnAttack(countered ? FighterIds.StrongPunchJust : Id, anchors.StrongPunch);

        if (lightningIron)
            LightningStrike.Drop(host, anchors.LightningSmash.position, FighterIds.LightningSmashLightning, StrikeCount);

        if (!await host.WaitAttack(AfterDelay, ct))
            return false;

        host.Immortal = false;
        host.IsCounterAttack = false;
        return true;
    }

    // 슬로우모션 · 무적이 남지 않도록 되돌린다
    public override void OnCanceled(IPlayerSkillHost host)
    {
        flow.BaseTimeScale = 1f;
        host.Immortal = false;
        host.IsCounterAttack = false;
    }
}
