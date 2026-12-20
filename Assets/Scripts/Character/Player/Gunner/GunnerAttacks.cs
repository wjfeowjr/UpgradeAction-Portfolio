// 거너 평타: 지상 3연사, 점프 사격, 교체 난사
// 속성 주입 중이면 총알 · 이펙트에 속성이 붙는다 (평타는 버프 횟수를 쓰지 않는다).

using System.Threading;
using Cysharp.Threading.Tasks;

public class GunnerAttacks : IPlayerAttackSet
{
    private const int MaxCombo = 3;
    private const float AfterDelay = 0.35f;
    private const float BufferStart = 0.1f;
    private const int JumpShotAngle = -45;
    private const int ChangeShotCount = 10;
    private const float ChangeShotInterval = 0.05f;

    private readonly GunnerAnchors anchors;

    public GunnerAttacks(GunnerAnchors anchors)
    {
        this.anchors = anchors;
    }

    public async UniTask<bool> GroundAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        string element = GunnerElement.Current(host, false);
        string effectId = GunnerElement.With(GunnerIds.Attack1Effect, element);
        string objectId = GunnerElement.With(GunnerIds.Attack1Object, element);

        host.StopMoving();
        host.AttackBuffered = false;

        if (host.LandingAttackCount < MaxCombo)
            host.LandingAttackCount += 1;

        bool finished = host.LandingAttackCount switch
        {
            1 => await Shot(host, ct, AnimNames.Attack, AnimNames.Attack1, effectId, objectId, false),
            2 => await Shot(host, ct, AnimNames.ComboAttack, AnimNames.Attack2, effectId, objectId, true),
            _ => await FinishShot(host, ct, element),
        };

        if (!finished)
            return false;

        host.MarkAttackReady();
        return true;
    }

    // 1·2타: 후딜 중 입력이 있으면 다음 타로 잇는다
    private async UniTask<bool> Shot(IPlayerAttackHost host, CancellationToken ct, string trigger, string animId,
                                     string effectId, string objectId, bool flip)
    {
        const float startDelay = 0.16f;
        const float hitDelay = 0.16f;

        if (flip)
            host.AttackMotionFlip();

        host.SetState(ENormalState.Attack, trigger, animId);
        host.WatchAttackBuffer(BufferStart, startDelay + hitDelay + AfterDelay);
        if (!await host.WaitAttack(startDelay, ct))
            return false;

        host.SetState(ENormalState.Attack, AnimNames.CycleAttack, animId);
        host.SpawnEffect(effectId, anchors.LandingEffect);
        host.SpawnAttack(objectId, anchors.LandingAttack);
        return await host.BufferDelay(hitDelay, AfterDelay, ct);
    }

    // 3타: 큰 총알. 끝나면 콤보가 처음으로 돌아간다.
    private async UniTask<bool> FinishShot(IPlayerAttackHost host, CancellationToken ct, string element)
    {
        host.AttackMotionFlip();
        host.SetState(ENormalState.Attack, AnimNames.ComboAttack, AnimNames.Attack3);
        if (!await host.WaitAttack(0.2f, ct))
            return false;

        host.SetState(ENormalState.Attack, AnimNames.CycleAttack, AnimNames.Attack3);
        host.SpawnEffect(GunnerElement.With(GunnerIds.Attack2Effect, element), anchors.LandingEffect);
        host.SpawnAttack(GunnerElement.With(GunnerIds.Attack2Object, element), anchors.LandingAttack);
        if (!await host.WaitAttack(0.3f, ct))
            return false;

        host.LandingAttackCount = 0;
        return true;
    }

    // 대각선 아래로 한 발 쏘고 착지할 때까지 자세를 유지한다
    public async UniTask<bool> JumpAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        string element = GunnerElement.Current(host, false);

        host.ResetTrigger(AnimNames.JumpDown);
        host.AttackBuffered = false;

        host.SetState(ENormalState.JumpAttack, AnimNames.JumpAttack, AnimNames.JumpAttack);
        if (!await host.WaitAttack(0.2f, ct))
            return false;

        host.SpawnAttack(GunnerElement.With(GunnerIds.JumpAttackObject, element), anchors.JumpAttack, JumpShotAngle);
        host.SpawnEffect(GunnerElement.With(GunnerIds.Attack2Effect, element), anchors.JumpAttack, JumpShotAngle);
        host.SetState(ENormalState.JumpAttack, AnimNames.ComboAttack, AnimNames.JumpAttack);

        while (host.InAir)
        {
            if (!await Wait.NextFrame(ct))
                return false;
        }

        host.MarkAttackReady();
        host.MarkJumpAttackDone();
        return true;
    }

    // 교체되어 들어오며 빠르게 난사한다
    public async UniTask<bool> ChangeAttack(IPlayerAttackHost host, CancellationToken ct)
    {
        host.SetState(ENormalState.Attack, AnimNames.ChangeAttack, AnimNames.ChangeAttack);
        for (int i = 0; i < ChangeShotCount; i++)
        {
            host.SpawnAttack(GunnerIds.ChangeAttack, anchors.ChangeAttack);
            if (!await host.WaitAttack(ChangeShotInterval, ct))
                return false;
        }
        return true;
    }
}
