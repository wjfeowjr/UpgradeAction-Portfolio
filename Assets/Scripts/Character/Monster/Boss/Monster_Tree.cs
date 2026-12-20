// 보스: 나무 (스텝, 거대 뿌리, 땅 뿌리, 가시 회전)
// 뿌리 공격은 패턴이 끝나도 따로 자라나므로 별도 취소 범위(roots)로 관리한다. 맞아서 끊기거나 죽으면 함께 거둔다.
// 등장: 거대 뿌리를 타고 솟아오른다. 사망: 몸 곳곳이 터진 뒤 제자리에서 튀어 쓰러진다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Tree : Monster
{
    private const string FlashId = "GreenFlash";
    private const float RootWarningTime = 1.15f;
    private const float RootStayTime = 0.65f;

    private CancellationTokenSource roots;

    private string Id => Profile.Id;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(Step),
        new MethodPattern(BigRoot),
        new MethodPattern(GroundRoot),
        new MethodPattern(RollingSpike),
    };

    #region 패턴

    // 스텝: 살짝 뛰어 앞뒤로 움직인다. 벽에 막히면 방 가운데로 크게 뛴다.
    private async UniTask<bool> Step(CancellationToken ct)
    {
        const float stepDistance = 3.0f;
        const float travelTime = 0.2f;
        const float centerJumpHeight = 2.0f;

        LookAtTarget();
        var center = WallProbe.Center(centerPos.position, sensor.WallMask);
        int choice = Vector2.Distance(transform.position, center) > 3 ? Random.Range(0, 3) : Random.Range(0, 2);

        Vector2 start = transform.position;
        bool toCenter = choice == 2;
        bool frontStep = choice == 0;

        if (!toCenter)
        {
            if (!await WaitAttack(0.15f, ct))
                return false;

            float dir = frontStep ? FacingDir : -FacingDir;
            var wall = Physics2D.Raycast(centerPos.position, Vector2.right * dir, stepDistance, groundMask);
            SetLandingState(ELandingState.Air);
            SpawnEffect(Id + "_Jump_Effect", (Vector2)transform.position);

            if (wall.collider)
            {
                toCenter = true;
            }
            else
            {
                animator.SetTrigger(frontStep ? MonsterAnim.Pattern : MonsterAnim.Pattern2);
                var end = new Vector2(start.x + dir * stepDistance, start.y);
                body.linearVelocity = Ballistics.VelocityForTime(start, end, travelTime, defaultGravity);
            }
        }
        else
        {
            SpawnEffect(Id + "_Jump_Effect", (Vector2)transform.position);
        }

        if (toCenter)
        {
            animator.SetTrigger(MonsterAnim.Pattern);
            LookAt(center.x);
            var end = new Vector2(center.x, start.y);
            body.linearVelocity = Ballistics.VelocityForHeight(start, end, centerJumpHeight, defaultGravity);
        }

        // 떠올랐다가 다시 착지할 때까지
        if (!await Wait.Until(() => !sensor.Grounded, ct) || !await Wait.Until(() => sensor.Grounded, ct))
            return false;

        animator.SetTrigger(toCenter || frontStep ? MonsterAnim.Pattern : MonsterAnim.Pattern2);
        SpawnEffect(Id + "_Landing_Effect", (Vector2)transform.position);
        SetLandingState(ELandingState.Ground);
        body.linearVelocity = new Vector2(0, body.linearVelocityY);
        return await WaitAttack(0.1f, ct);
    }

    // 거대 뿌리: 뒤쪽 벽 · 플레이어 아래 · 천장 중에서 무작위로 거대한 뿌리가 솟는다
    private async UniTask<bool> BigRoot(CancellationToken ct)
    {
        LookAtTarget();
        switch (Random.Range(0, 5))
        {
            case 0:
            case 1:
                StraightRoot();
                break;
            case 2:
                UpperRoot();
                break;
            case 3:
                DropRoot();
                break;
            default:
                UpperRoot();
                DropRoot();
                break;
        }

        PlaySound(Id + (Random.Range(0, 2) == 0 ? "_Voice2" : "_Voice3"));
        if (!await WaitAttack(1.0f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        return await WaitAttack(1.0f, ct);
    }

    // 뒤쪽 벽에서 수평으로
    private void StraightRoot()
    {
        // 소환할 때 바라보는 방향에 따라 각도가 뒤집히므로 오른쪽 기준 각도만 넘긴다
        const int angleZ = -90;
        var dir = FacingDir > 0 ? Vector2.left : Vector2.right;
        var from = new Vector2(centerPos.position.x, centerPos.position.y - 0.5f);
        var wall = Physics2D.Raycast(from, dir, 20, groundMask);
        BigRootAttack(wall.point, angleZ).Forget();
    }

    // 플레이어 발밑에서 비스듬히
    private void UpperRoot()
    {
        int angleZ = Random.Range(-15, -45);
        BigRootAttack(new Vector2(TargetPosition.x, transform.position.y), angleZ, 14.5f).Forget();
    }

    // 천장의 무작위 지점에서 플레이어를 향해
    private void DropRoot()
    {
        Vector2 origin = centerPos.position;
        var left = Physics2D.Raycast(origin, Vector2.left, 100, groundMask);
        var right = Physics2D.Raycast(origin, Vector2.right, 100, groundMask);
        var up = Physics2D.Raycast(origin, Vector2.up, 100, groundMask);
        var from = new Vector2(Random.Range(left.point.x, right.point.x), up.point.y);

        // 뿌리 기본 방향(위)이 플레이어를 향하도록. 바라보는 방향에 따른 뒤집힘을 미리 되돌린다.
        Vector2 dir = TargetCenter - from;
        int angleZ = Mathf.RoundToInt(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
        if (FacingDir < 0)
            angleZ = -angleZ;

        BigRootAttack(from, angleZ, 14.5f).Forget();
    }

    // 땅 뿌리: 바닥 곳곳에 경고 후 뿌리가 솟는다 (서로 일정 거리 이상 떨어진 6곳)
    private async UniTask<bool> GroundRoot(CancellationToken ct)
    {
        const int rootCount = 6;
        const float minGap = 2.0f;
        const int maxRetry = 30;

        Vector2 origin = centerPos.position;
        var left = Physics2D.Raycast(origin, Vector2.left, 100, groundMask);
        var right = Physics2D.Raycast(origin, Vector2.right, 100, groundMask);

        var spots = new Vector2[rootCount];
        int retry = 0;
        for (int i = 0; i < rootCount; i++)
        {
            float x = Random.Range(left.point.x, right.point.x);
            bool tooClose = false;
            for (int j = 0; j < i; j++)
            {
                if (Mathf.Abs(x - spots[j].x) < minGap)
                {
                    tooClose = true;
                    break;
                }
            }

            // 방이 좁아 자리를 못 찾으면 무한히 돌지 않도록 재시도 횟수를 제한한다
            if (tooClose && retry < maxRetry)
            {
                retry++;
                i--;
                continue;
            }
            spots[i] = new Vector2(x, transform.position.y);
        }

        foreach (var spot in spots)
            SpawnEffect(Id + "_Attack2_Warning", spot);
        shaker.Shake(0.1f, 0.1f, 0.2f);
        PlaySound(Id + "_Voice3");
        if (!await WaitAttack(1.0f, ct))
            return false;

        foreach (var spot in spots)
            GroundRootAttack(spot).Forget();
        shaker.Shake(0.4f, 0.3f, 0.3f);
        PlaySound(Id + "_Attack2");
        animator.SetTrigger(MonsterAnim.Pattern);
        return await WaitAttack(1.0f, ct);
    }

    // 가시 회전: 방 가운데 위로 떠올라 아래쪽으로 가시를 흩뿌린 뒤 떨어진다
    private async UniTask<bool> RollingSpike(CancellationToken ct)
    {
        const float jumpHeight = 3.5f;
        const int spikeCount = 30;

        var center = WallProbe.Center(centerPos.position, sensor.WallMask);
        var arrive = new Vector2(center.x, transform.position.y + jumpHeight);
        LookAt(arrive.x);

        if (!await WaitAttack(0.75f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnEffect(Id + "_Jump_Effect", transform);
        body.linearVelocity = Ballistics.ArcVelocity(transform.position, arrive, 0, defaultGravity, defaultGravity);
        if (!await Wait.Until(() => body.linearVelocityY < -0.1f, ct))
            return false;

        transform.position = arrive;
        animator.SetTrigger(MonsterAnim.Pattern);
        body.linearVelocity = Vector2.zero;
        SetGravity(0);
        SpawnEffect(FlashId, centerPos);
        if (!await WaitAttack(1.0f, ct))
            return false;

        // 아래쪽 기준 ±75도 범위로 (프리팹 기본 방향이 위쪽이라 180도를 더한다)
        for (int i = 0; i < spikeCount; i++)
        {
            int angleZ = 180 + Random.Range(-75, 76);
            SpawnAttack(Id + "_Attack5", centerPos, angleZ);
            SpawnEffect(Id + "_Attack_Hit", centerPos);
            if (!await WaitAttack(0.15f, ct))
                return false;
        }

        animator.SetTrigger(MonsterAnim.Pattern);
        RestoreGravity();
        if (!await Wait.Until(() => body.linearVelocityY >= 0, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnEffect(Id + "_Landing_Effect", transform);
        return await WaitAttack(0.5f, ct);
    }

    #endregion

    #region 뿌리

    private CancellationToken RootToken
    {
        get
        {
            roots ??= CancellationTokenSource.CreateLinkedTokenSource(LifetimeToken);
            return roots.Token;
        }
    }

    private void CancelRoots()
    {
        roots?.Cancel();
        roots?.Dispose();
        roots = null;
    }

    // 경고 → 거대 뿌리가 솟았다가 부서진다
    private async UniTaskVoid BigRootAttack(Vector2 pos, int angleZ, float height = 17.5f, float duration = 0.4f)
    {
        var ct = RootToken;
        SpawnEffect(Id + "_Attack1_Warning", pos, angleZ);
        if (!await Wait.Seconds(RootWarningTime, ct))
            return;

        SpawnEffect(Id + "_Attack1_Effect", pos, angleZ);
        var obj = SpawnAttack(Id + "_Attack1", pos, angleZ);
        var root = obj ? obj.GetComponent<Monster_Tree_Attack1>() : null;
        if (root)
            root.Grow(height, duration);

        bool stayed = await Wait.Seconds(RootStayTime, ct);
        if (obj)
            obj.SetActive(false);
        if (!stayed || !root)
            return;

        var fragments = root.FragmentsPos;
        for (int i = 0; i < fragments.Length && i < 3; i++)
        {
            SpawnEffect(Id + "_Attack1_Fragments" + (i + 1), fragments[i]);
            SpawnEffect(Id + "_Attack1_End", fragments[i]);
        }
    }

    // 바닥에서 작은 뿌리가 솟았다가 사라진다 (세 종류 중 무작위)
    private async UniTaskVoid GroundRootAttack(Vector2 pos)
    {
        var ct = RootToken;
        (string id, float height, float duration) kind = Random.Range(0, 3) switch
        {
            0 => (Id + "_Attack2", 6f, 0.18f),
            1 => (Id + "_Attack3", 8f, 0.2f),
            _ => (Id + "_Attack4", 5f, 0.15f),
        };

        var obj = SpawnAttack(kind.id, pos);
        var root = obj ? obj.GetComponent<Monster_Tree_Attack1>() : null;
        if (root)
            root.Grow(kind.height, kind.duration);
        SpawnEffect(Id + "_Attack2_Effect", pos);

        if (!await Wait.Seconds(0.5f, ct))
            return;

        if (obj)
        {
            obj.SetActive(false);
            SpawnEffect(Id + "_Attack1_End", (Vector2)obj.transform.position);
        }
    }

    public override void CancelMotion(bool cancelJump = true, bool zeroVelocity = true, bool resetLandingAttack = true)
    {
        base.CancelMotion(cancelJump, zeroVelocity, resetLandingAttack);
        CancelRoots();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        CancelRoots();
    }

    #endregion

    #region 등장 · 사망

    // 거대 뿌리를 타고 솟아오른다
    protected override async UniTask<bool> PlayAppear(CancellationToken ct)
    {
        StandHitBox();
        immortal = true;
        RestoreGravity();
        SetSprite(false);
        // 숨어 있는 동안에도 등장 상태로 둔다 (Idle 이면 패턴이 시작되어 등장이 끊긴다)
        StateSetting(ENormalState.Appear, AnimNames.Idle, AnimNames.Idle);
        SetMoveState(EMoveState.Stopping);

        BigRootAttack(transform.position, -15, 14.5f, 0.5f).Forget();
        if (!await Wait.Seconds(RootWarningTime, ct))
        {
            // 파괴되어 끊긴 경우에는 되돌릴 것이 없다
            if (this)
                SetSprite(true);
            return false;
        }

        SetSprite(true);
        StateSetting(ENormalState.Appear, MonsterAnim.Appear, MonsterAnim.Appear);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(ELandingState.Air);
        transform.position += Vector3.up * 0.5f;
        body.linearVelocity = new Vector2(body.linearVelocityX, 12);

        if (!await Wait.NextFrame(ct) || !await Wait.Until(() => sensor.Grounded, ct))
            return false;

        StateSetting(ENormalState.AppearEnd, MonsterAnim.AppearEnd, MonsterAnim.AppearEnd);
        SpawnEffect(Id + "_Appear", centerPos);
        PlaySound(Id + "_Voice1");
        LookAtTarget();
        return await Wait.Seconds(1.5f, ct);
    }

    protected override void OnDeath()
    {
        CancelRoots();
        DieRoutine(LifetimeToken).Forget();
    }

    private async UniTaskVoid DieRoutine(CancellationToken ct)
    {
        StateSetting(ENormalState.Die, MonsterAnim.Die, MonsterAnim.Die);
        SetMoveState(EMoveState.Stopping);

        if (!await DyingBursts(15, 0.12f, ct) || !await Wait.Seconds(0.25f, ct))
            return;

        shaker.Shake(0.5f, 0.5f, 0.3f);
        SpawnEffect(Id + "_Die", diePos);
        var velocity = Ballistics.VelocityForTime(transform.position, transform.position, 0.4f, defaultGravity);
        Airborne(velocity.x, velocity.y, true);
        ReportDeath();
    }

    #endregion
}
