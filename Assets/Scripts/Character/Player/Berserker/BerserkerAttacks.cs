// 광전사 평타: 지상 3타 콤보, 점프 공격, 교체 공격

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class BerserkerAttacks : IPlayerAttackSet
{
    private const int MaxCombo = 3;
    private const float AfterDelay = 0.35f;   // 후딜 (입력이 있으면 일찍 끊긴다)
    private const float BufferStart = 0.1f;   // 다음 타 입력을 받기 시작하는 시점

    private readonly BerserkerAnchors anchors;

    public BerserkerAttacks(BerserkerAnchors anchors)
    {
        this.anchors = anchors;
    }

    public async UniTask<bool> GroundAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        host.StopMoving();
        host.AttackBuffered = false;

        if (host.LandingAttackCount < MaxCombo)
            host.LandingAttackCount += 1;

        bool finished = host.LandingAttackCount switch
        {
            1 => await ComboHit(host, ct, AnimNames.Attack, AnimNames.Attack1, BerserkerIds.Attack1, anchors.Attack1, 0.16f, 0.2f, 2.0f, false),
            2 => await ComboHit(host, ct, AnimNames.ComboAttack, AnimNames.Attack2, BerserkerIds.Attack2, anchors.Attack2, 0.12f, 0.2f, 2.0f, true),
            _ => await FinishHit(host, ct),
        };

        if (!finished)
            return false;

        host.MarkAttackReady();
        return true;
    }

    // 1·2타: 후딜 중 입력이 있으면 다음 타로 잇는다
    private static async UniTask<bool> ComboHit(IPlayerAttackHost host, CancellationToken ct, string trigger, string animId,
                                                string attackId, Transform at, float startDelay, float hitDelay, float advance, bool flip)
    {
        if (flip)
            host.AttackMotionFlip();

        host.SetState(ENormalState.Attack, trigger, animId);
        host.AttackAdvance(advance);
        host.WatchAttackBuffer(BufferStart, startDelay + hitDelay + AfterDelay);

        if (!await host.WaitAttack(startDelay, ct))
            return false;

        var obj = host.SpawnAttack(attackId, at);
        if (!await host.BufferDelay(hitDelay, AfterDelay, ct))
        {
            if (obj)
                obj.SetActive(false);
            return false;
        }

        return true;
    }

    // 3타: 버퍼 없이 끝까지. 끝나면 콤보가 처음으로 돌아간다.
    private async UniTask<bool> FinishHit(IPlayerAttackHost host, CancellationToken ct)
    {
        host.AttackMotionFlip();
        host.SetState(ENormalState.Attack, AnimNames.ComboAttack, AnimNames.Attack3);
        host.AttackAdvance(3.0f);

        if (!await host.WaitAttack(0.16f, ct))
            return false;

        var obj = host.SpawnAttack(BerserkerIds.Attack3, anchors.Attack3);
        if (!await host.WaitAttack(0.5f, ct))
        {
            if (obj)
                obj.SetActive(false);
            return false;
        }

        host.LandingAttackCount = 0;
        return true;
    }

    // 공중에서 한 번 베고, 착지하면 착지 모션으로 남은 시간을 채운다
    public async UniTask<bool> JumpAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        const float startDelay = 0.16f;
        const float airTime = 0.25f;

        host.ResetTrigger(AnimNames.JumpDown);
        host.SetState(ENormalState.JumpAttack, AnimNames.JumpAttack, AnimNames.JumpAttack);
        if (!await host.WaitAttack(startDelay, ct))
            return false;

        host.SpawnAttack(BerserkerIds.JumpAttack, anchors.JumpAttack);

        float timer = 0f;
        while (host.InAir && timer < airTime && !host.GroundDetected)
        {
            timer += Time.deltaTime;
            if (!await Wait.NextFrame(ct))
                return false;
        }

        if (timer < airTime)
        {
            host.Body.linearVelocityX = 0;
            host.SetState(ENormalState.JumpAttack, AnimNames.ComboAttack, AnimNames.JumpAttackEnd);
            if (!await host.WaitAttack(airTime - timer, ct))
                return false;
        }

        host.MarkAttackReady();
        host.MarkJumpAttackDone();
        return true;
    }

    // 교체되어 들어오며 세 번 벤다
    public async UniTask<bool> ChangeAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        const float interval = 0.14f;

        host.SetState(ENormalState.Attack, AnimNames.ChangeAttack, AnimNames.ChangeAttack);
        for (int i = 0; i < 3; i++)
        {
            host.SpawnAttack(BerserkerIds.ChangeAttack, anchors.ChangeAttack);
            if (!await host.WaitAttack(interval, ct))
                return false;
        }
        return true;
    }
}
