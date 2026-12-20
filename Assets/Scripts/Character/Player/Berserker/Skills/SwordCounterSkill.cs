// 황소 반격
// 반격 자세 동안 정면에서 맞으면 반격한다. 빨리 막을수록(저스트 가드) 강한 반격.
// 반격 순간 잠깐 슬로우모션이 걸린다.
// 특성: 진동하는 강철(막을 때 기절 판정), 황소 돌진(저스트 가드 시 돌진 반격), 지속시간 증가, 반격 버프

using System.Threading;
using Cysharp.Threading.Tasks;

public class SwordCounterSkill : PlayerSkill
{
    private const float CounterTime = 0.5f;
    private const float JustGuardTime = 0.15f;
    private const float SlowTimeScale = 0.05f;
    private const float SlowHoldTime = 0.06f;   // 게임 시간 기준 (슬로우 중이라 실제로는 길다)
    private const float PoseDelay = 0.2f;       // 실제 시간 기준
    private const float AfterDelay = 0.5f;
    private const float ChargeSpeed = 25f;
    private const float ChargeLength = 10f;

    private readonly BerserkerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;
    private readonly IGameFlow flow;
    private readonly ISoundPlayer sound;

    public SwordCounterSkill(BerserkerAnchors anchors, ISkillAttributeQuery attributes, IGameFlow flow, ISoundPlayer sound)
    {
        this.anchors = anchors;
        this.attributes = attributes;
        this.flow = flow;
        this.sound = sound;
    }

    public override string Id => BerserkerIds.SwordCounter;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool vibratingSteel = attributes.Has(Id, BerserkerIds.VibratingSteel);
        bool bullCharge = attributes.Has(Id, BerserkerIds.BullCharge);

        if (host.OnGround)
            host.Body.linearVelocity = UnityEngine.Vector2.zero;

        host.SetState(ENormalState.Skill, BerserkerIds.SwordCounter, BerserkerIds.SwordCounter);
        host.SetBodyType(EBodyType.Counter);
        sound.Play(BerserkerIds.SwordCounterGuard);

        float counterTime = CounterTime + DurationBonus(attributes);
        float elapsed = 0;
        while (elapsed < counterTime && !host.IsCounterAttack)
        {
            elapsed += UnityEngine.Time.deltaTime;
            if (!await Wait.NextFrame(ct))
                return false;
        }
        host.ResetBodyType();

        if (!host.IsCounterAttack)
            return true;

        foreach (var buff in attributes.GetBuffs(Id))
            host.AddBuff(buff.buffId, buff.buffValue, buff.buffTime, 0);

        bool justGuard = elapsed < JustGuardTime;

        if (vibratingSteel)
            host.SpawnAttack(BerserkerIds.SwordCounterStun, anchors.SwordCounterGuardEffect);
        else
            host.SpawnEffect(BerserkerIds.SwordCounterGuardEffect, anchors.SwordCounterGuardEffect);

        if (justGuard)
            host.SpawnEffect(BerserkerIds.SwordCounterJustEffect, host.CenterPos);

        host.Immortal = true;
        flow.BaseTimeScale = SlowTimeScale;

        if (!await Wait.Plain(SlowHoldTime, ct))
            return false;

        bool ok = bullCharge && justGuard
            ? await ChargeCounter(host, ct)
            : await NormalCounter(host, justGuard, ct);
        if (!ok)
            return false;

        host.Immortal = false;
        host.IsCounterAttack = false;
        return true;
    }

    // 슬로우모션·무적이 남지 않도록 되돌린다
    public override void OnCanceled(IPlayerSkillHost host)
    {
        flow.BaseTimeScale = 1f;
        host.Immortal = false;
    }

    private static float DurationBonus(ISkillAttributeQuery attributes)
    {
        float bonus = 0;
        foreach (var upgrade in attributes.GetUpgrades(BerserkerIds.SwordCounter))
        {
            if (upgrade.upgradeId == AttributeIds.DurationUp)
                bonus = CounterTime * upgrade.upgradeValue * 0.01f;
        }
        return bonus;
    }

    private async UniTask<bool> NormalCounter(IPlayerSkillHost host, bool justGuard, CancellationToken ct)
    {
        // 자세 잡기
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.SwordCounter);
        if (!await Wait.Unscaled(PoseDelay, ct))
            return false;

        flow.BaseTimeScale = 1f;

        // 반격
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.SwordCounter);
        if (justGuard)
        {
            host.SpawnAttack(BerserkerIds.SwordCounterJust, anchors.SwordCounter);
            host.SpawnAttack(BerserkerIds.SwordCounterEffect, anchors.SwordCounterEffect);
        }
        else
        {
            host.SpawnAttack(BerserkerIds.SwordCounter, anchors.SwordCounter);
        }

        return await host.WaitAttack(AfterDelay, ct);
    }

    // 황소 돌진: 저스트 가드 후 앞으로 돌진하며 반격
    private async UniTask<bool> ChargeCounter(IPlayerSkillHost host, CancellationToken ct)
    {
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack2, BerserkerIds.SwordCounter);
        if (!await Wait.Unscaled(PoseDelay, ct))
            return false;

        flow.BaseTimeScale = 1f;

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack2, BerserkerIds.SwordCounter);
        var obj = host.SpawnAttack(BerserkerIds.SwordCounterCharge, anchors.SwordCounterCharge);
        var attack = obj ? obj.GetComponent<Attack>() : null;

        if (!await host.ChargeForward(ChargeSpeed, 1.0f, ChargeLength, 1.0f, ct))
            return false;

        if (attack)
            attack.DisableCollider();

        if (!await host.WaitAttack(AfterDelay, ct))
            return false;

        if (obj)
            obj.SetActive(false);
        return true;
    }
}
