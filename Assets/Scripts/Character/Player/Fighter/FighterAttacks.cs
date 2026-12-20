// 파이터 평타: 지상 3연타, 내려찍는 점프 킥, 교체 번개
// 매 타격마다 번개 이펙트가 함께 터진다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class FighterAttacks : IPlayerAttackSet
{
    private const int MaxCombo = 3;
    private const float AfterDelay = 0.35f;
    private const float BufferStart = 0.1f;
    private const float PunchTrailTime = 0.1f;

    // 점프 킥
    private const float KickStartDelay = 0.2f;
    private const float KickDiveTime = 0.2f;
    private const float KickLandDelay = 0.2f;
    private const float KickDropX = 12f;
    private const float KickDropY = 15f;

    private readonly FighterAnchors anchors;

    public FighterAttacks(FighterAnchors anchors)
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
            1 => await Punch(host, ct, AnimNames.Attack, AnimNames.Attack1, FighterIds.Attack1, anchors.Attack1, 0.16f, false),
            2 => await Punch(host, ct, AnimNames.ComboAttack, AnimNames.Attack2, FighterIds.Attack2, anchors.Attack2, 0.2f, true),
            _ => await FinishPunch(host, ct),
        };

        if (!finished)
            return false;

        host.MarkAttackReady();
        return true;
    }

    // 1·2타: 후딜 중 입력이 있으면 다음 타로 잇는다
    private static async UniTask<bool> Punch(IPlayerAttackHost host, CancellationToken ct, string trigger, string animId,
                                             string attackId, Transform at, float startDelay, bool flip)
    {
        const float hitDelay = 0.2f;

        if (flip)
            host.AttackMotionFlip();

        host.SetState(ENormalState.Attack, trigger, animId);
        host.AttackAdvance(2.0f);
        host.WatchAttackBuffer(BufferStart, startDelay + hitDelay + AfterDelay);

        if (!await host.WaitAttack(startDelay, ct))
            return false;

        var obj = host.SpawnAttack(attackId, at);
        host.SpawnEffect(FighterIds.LightningEffect, at);

        if (!await host.BufferDelay(hitDelay, AfterDelay, ct))
        {
            if (obj)
                obj.SetActive(false);
            return false;
        }
        return true;
    }

    // 3타: 주먹 잔상이 앞으로 뻗는다. 끝나면 콤보가 처음으로 돌아간다.
    private async UniTask<bool> FinishPunch(IPlayerAttackHost host, CancellationToken ct)
    {
        host.AttackMotionFlip();
        host.SetState(ENormalState.Attack, AnimNames.ComboAttack, AnimNames.Attack3);
        host.AttackAdvance(3.0f);

        if (!await host.WaitAttack(0.22f, ct))
            return false;

        var trail = host.SpawnEffect(FighterIds.PunchTrail, anchors.PunchTrail);
        var mover = trail ? trail.GetComponent<VectorMove>() : null;
        if (mover)
            mover.StartMove(anchors.Attack3.position, PunchTrailTime);

        var obj = host.SpawnAttack(FighterIds.Attack3, anchors.Attack3);
        host.SpawnEffect(FighterIds.LightningEffect, anchors.Attack3);

        if (!await host.WaitAttack(0.5f, ct))
        {
            if (obj)
                obj.SetActive(false);
            if (trail)
                trail.SetActive(false);
            return false;
        }

        host.LandingAttackCount = 0;
        return true;
    }

    // 대각선 아래로 내려꽂는 킥. 착지 후 잠시 자세를 유지한다.
    public async UniTask<bool> JumpAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        host.ResetTrigger(AnimNames.JumpDown);
        host.AttackMotionFlip();
        host.SetState(ENormalState.JumpAttack, AnimNames.JumpAttack, AnimNames.JumpAttack);
        if (!await host.WaitAttack(KickStartDelay, ct))
            return false;

        host.Body.linearVelocity = new Vector2(host.FacingDir * KickDropX, -KickDropY);
        var kick = host.SpawnAttack(FighterIds.JumpAttack, anchors.JumpAttack);
        var trail = host.SpawnEffect(FighterIds.JumpAttackTrail, anchors.JumpAttack);
        host.SetState(ENormalState.JumpAttack, AnimNames.ComboAttack, AnimNames.JumpAttack);

        float timer = 0;
        while (host.InAir && host.Body.linearVelocityY < -0.05f && !host.GroundDetected && timer < KickDiveTime)
        {
            if (!await Wait.NextFixed(ct))
                return false;
            timer += Time.deltaTime;
        }

        while (host.InAir)
        {
            if (!await Wait.NextFixed(ct))
                return false;
        }
        host.Body.linearVelocity = Vector2.zero;

        // 착지 지점에 잔상을 남긴다
        var trailTrace = trail ? trail.GetComponent<Trace>() : null;
        if (trailTrace)
            trailTrace.SetTarget(null);

        if (!await host.WaitAttack(KickLandDelay, ct))
            return false;

        if (kick)
            kick.SetActive(false);
        if (trail)
            trail.SetActive(false);

        host.MarkAttackReady();
        host.MarkJumpAttackDone();
        return true;
    }

    // 교체되어 들어오며 번개를 한 번 터뜨린다
    public UniTask<bool> ChangeAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        host.SpawnAttack(FighterIds.ChangeAttack, host.CenterPos);
        return UniTask.FromResult(true);
    }
}
