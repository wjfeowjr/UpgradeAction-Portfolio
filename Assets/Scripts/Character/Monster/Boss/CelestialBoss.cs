// 해 · 달 보스의 공통 부분
// - 떠서 좌우 벽 사이를 오간다 (바라보는 방향과 무관하게 이동 방향만 바꾼다)
// - 얼굴(faceSpin)은 공격 · 피격 중 돌고, 기를 모을 때(faceReduction) 줄어든다
// - 등장: 시작 위치에서 아래로 내려온다 / 사망: 몸 곳곳이 터진 뒤 폭발하며 사라진다
// - 넘어졌다 일어나면 원래 높이(등장 후 위치)로 다시 떠오른다

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract partial class CelestialBoss : Monster
{
    private const float AppearDescend = 3.5f;
    private const int DieBursts = 15;
    private const float DieBurstInterval = 0.12f;

    [SerializeField] protected Transform attackPos;
    [SerializeField] protected Spin faceSpin;
    [SerializeField] protected Reduction faceReduction;

    private Vector2 moveDir = Vector2.left;

    protected string Id => Profile.Id;

    // 에어본될 때 지르는 소리
    protected abstract string ScreamSound { get; }

    protected override void Move()
    {
        if (moveState != EMoveState.Moving)
            return;

        // 실제 속도가 아니라 가려던 방향을 기준으로 벽 · 이동 제한에 닿으면 돌아선다
        if (moveDir.x < 0 && (sensor.WallLeft || BeyondMoveLimit(-1)))
            moveDir = Vector2.right;
        else if (moveDir.x > 0 && (sensor.WallRight || BeyondMoveLimit(1)))
            moveDir = Vector2.left;

        body.linearVelocity = moveDir * Stats.Current.moveSpeed;
    }

    // 다시 떠오를 높이는 등장 후 자리
    protected override void HoveringLeap()
    {
        base.HoveringLeap();
        arriveHeight = StartPosition.y;
        if (faceSpin)
            faceSpin.StopAndReset();
    }

    public override void Airborne(float xVelocity, float yVelocity, bool ignoreWeight)
    {
        base.Airborne(xVelocity, yVelocity, ignoreWeight);
        PlaySound(ScreamSound);
    }

    protected override void AirborneBound(float xVelocity, float yVelocity, bool ignoreWeight)
    {
        base.AirborneBound(xVelocity, yVelocity, ignoreWeight);
        if (faceSpin)
            faceSpin.SpinSwitchOn(true);
    }

    protected override UniTaskVoid DownAndStand()
    {
        var routine = base.DownAndStand();
        if (faceSpin)
            faceSpin.Stop();
        return routine;
    }

    public override void CancelMotion(bool cancelJump = true, bool zeroVelocity = true, bool resetLandingAttack = true)
    {
        base.CancelMotion(cancelJump, zeroVelocity, resetLandingAttack);
        ResetFace();
    }

    protected void ResetFace()
    {
        if (faceSpin)
            faceSpin.StopAndReset();
        if (faceReduction)
            faceReduction.StopAndReset();
    }

    // 발밑 바닥 높이 (플레이어가 서 있는 바닥)
    protected float FloorY => GroundYBelow(TargetPosition);

    // 회전하는 구슬을 하나씩 떼어 조준 사격한다 (불덩이 · 얼음 구슬)
    protected async UniTask<bool> OrbBarrage(string spinObjectId, string missileId, int count,
                                             float chargeTime, float reduceTime, float gapTime, float afterTime,
                                             CancellationToken ct)
    {
        var spinObject = SpawnEffect(spinObjectId, centerPos);
        var spin = spinObject ? spinObject.GetComponent<Spin>() : null;
        try
        {
            if (!await WaitAttack(chargeTime, ct))
                return false;

            faceReduction.PlayReduction().Forget();
            if (!await WaitAttack(reduceTime, ct))
                return false;

            for (int i = 0; i < count; i++)
            {
                faceReduction.StopAndReset();
                if (spin)
                    spin.DeleteSpinObject(i);

                Vector2 aim = TargetCenter;
                var obj = SpawnAttack(missileId, attackPos, 0, aim.x < transform.position.x ? -1 : 1);
                var missile = obj ? obj.GetComponent<Missile>() : null;
                if (missile)
                    missile.LookAtTarget(aim);

                if (!await WaitAttack(reduceTime, ct))
                    return false;
                if (i < count - 1)
                    faceReduction.PlayReduction().Forget();
                if (!await WaitAttack(gapTime, ct))
                    return false;
            }

            faceReduction.StopAndReset();
            return await WaitAttack(afterTime, ct);
        }
        finally
        {
            // 끊겨도 남은 구슬은 거둔다
            if (spinObject)
                spinObject.SetActive(false);
        }
    }

    // 시작 위치에서 아래로 내려온다
    protected override async UniTask<bool> PlayAppear(CancellationToken ct)
    {
        if (faceSpin)
        {
            faceSpin.enabled = true;
            faceSpin.StopAndReset();
        }
        if (faceReduction)
            faceReduction.enabled = true;

        StandHitBox();
        StateSetting(ENormalState.Appear, MonsterAnim.Appear, MonsterAnim.Appear);
        SetMoveState(EMoveState.Stopping);
        LookAtTarget();
        immortal = true;
        RestoreGravity();
        PlaySound("RewardPage");

        float targetY = transform.position.y - AppearDescend;
        while (transform.position.y - targetY > 0.1f)
        {
            body.linearVelocity = new Vector2(0, -Stats.Current.moveSpeed);
            if (!await Wait.NextFixed(ct))
                return false;
        }

        ZeroVelocity();
        StartPosition = transform.position;
        return true;
    }

    protected override void OnDeath()
    {
        immortal = true;
        ResetFace();
        SetMoveState(EMoveState.Stopping);
        if (WaitsForProduction)
            return;
        DieRoutine(LifetimeToken).Forget();
    }

    private async UniTaskVoid DieRoutine(CancellationToken ct)
    {
        for (int i = 0; i < DieBursts; i++)
        {
            FlashHit();
            if (Profile.DyingMiniEffect != null)
                SpawnHitEffect(Profile.DyingMiniEffect, 1.0f, 1.5f);
            shaker.Shake(0.1f, 0.1f, 0.1f);
            if (!await Wait.Seconds(DieBurstInterval, ct))
                return;
        }

        ReportDeath();
        if (faceSpin)
            faceSpin.enabled = false;
        if (faceReduction)
            faceReduction.enabled = false;
        DieExplosion();
    }
}
