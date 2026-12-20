// 박살내기
// 뛰어올라 회전 공격 후 내리꽂는다.
// 특성: 분노의 일격(회전 없이 더 높이), 지진, 마그마 분출(떨어진 높이만큼 여러 번), 2차 폭발

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class CrashSkill : PlayerSkill
{
    private const float SpinInterval = 0.15f;
    private const int SpinCount = 3;
    private const float RiseDelay = 0.5f;
    private const float AfterDelay = 0.5f;
    private const float LeapVelocity = 8.0f;
    private const float FuriousLeapVelocity = 10.0f;
    private const float DropVelocity = 30.0f;

    private const float MagmaInterval = 0.3f;
    private const float SecondaryExplosionDelay = 2.0f;

    private readonly BerserkerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;

    public CrashSkill(BerserkerAnchors anchors, ISkillAttributeQuery attributes)
    {
        this.anchors = anchors;
        this.attributes = attributes;
    }

    public override string Id => BerserkerIds.Crash;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool earthQuake = attributes.Has(Id, BerserkerIds.EarthQuake);
        bool magmaEruption = attributes.Has(Id, BerserkerIds.MagmaEruption);
        bool furiousStrike = attributes.Has(Id, BerserkerIds.FuriousStrike);
        bool secondaryExplosion = attributes.Has(Id, BerserkerIds.SecondaryExplosion);

        var body = host.Body;
        host.SetState(ENormalState.Skill, BerserkerIds.Crash, BerserkerIds.Crash);

        float leapVelocity = LeapVelocity;
        if (furiousStrike)
        {
            leapVelocity = FuriousLeapVelocity;
        }
        else
        {
            // 올라가며 회전 공격
            body.linearVelocityY = leapVelocity;
            for (int i = 0; i < SpinCount; i++)
            {
                host.SpawnAttack(BerserkerIds.CrashSpinAttack, anchors.JumpAttack1);
                if (!await host.WaitAttack(SpinInterval, ct))
                    return false;
            }
        }

        // 도움닫기
        body.linearVelocityY = leapVelocity;
        host.SpawnEffect(BerserkerIds.Flash, host.CenterPos);
        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.Crash);
        if (!await host.WaitAttack(RiseDelay, ct))
            return false;

        // 내리꽂기
        float startY = host.Transform.position.y;
        body.linearVelocityY = -DropVelocity;
        while (host.InAir && body.linearVelocityY < -0.05f && !host.GroundDetected)
        {
            if (!await Wait.NextFixed(ct))
                return false;
        }

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.CrashSmash);
        host.SpawnAttack(BerserkerIds.Crash, anchors.Crash);
        host.SpawnAttack(BerserkerIds.CrashExplosion, anchors.CrashExplosion);

        if (earthQuake)
            host.SpawnAttack(BerserkerIds.CrashEarthQuake, anchors.CrashExplosion);

        // 아래 두 효과는 스킬이 끊겨도 이어진다
        if (magmaEruption)
            MagmaEruption(host, EruptionCount(startY - host.Transform.position.y)).Forget();
        if (secondaryExplosion)
            SecondaryExplosion(host).Forget();

        return await host.WaitAttack(AfterDelay, ct);
    }

    // 떨어진 높이가 높을수록 여러 번 분출한다
    private static int EruptionCount(float fallHeight)
    {
        int count = 1;
        if (fallHeight >= 2.5f)
            count += 1;
        if (fallHeight >= 4.5f)
            count += 1;
        return count;
    }

    private async UniTaskVoid MagmaEruption(IPlayerSkillHost host, int count)
    {
        var ct = host.LifetimeToken;
        Vector2 origin = anchors.CrashExplosion.position;
        for (int i = 0; i < count; i++)
        {
            // 정수 범위라 -1 또는 0 만큼 옆으로 (기존 동작 유지)
            int offsetX = Random.Range(-1, 1);
            if (!await Wait.Seconds(MagmaInterval, ct))
                return;

            host.SpawnAttack(BerserkerIds.CrashMagmaEruption, new Vector2(origin.x + offsetX, origin.y));
        }
    }

    private async UniTaskVoid SecondaryExplosion(IPlayerSkillHost host)
    {
        Vector2 position = anchors.CrashExplosion.position;
        host.SpawnEffect(BerserkerIds.CrashSecondaryExplosionEffect, position);

        if (await Wait.Seconds(SecondaryExplosionDelay, host.LifetimeToken))
            host.SpawnAttack(BerserkerIds.CrashSecondaryExplosion, position);
    }
}
