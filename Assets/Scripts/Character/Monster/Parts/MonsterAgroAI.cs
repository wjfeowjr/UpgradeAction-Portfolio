// 몬스터 이동 AI: 순찰(Normal) → 플레이어를 보면 추적(Agro) → 놓치면 순찰로. 떠 있는 몬스터는 시작 위치로 복귀(Return).
// 걷기 · 멈추기 · 돌아서기를 정할 뿐, 실제 이동과 상태 전환은 몬스터(IMonsterAgroOwner)가 한다.
// 처음부터 추적하는 몬스터(AlwaysAgro)는 순찰 · 복귀 없이 계속 쫓는다.

using UnityEngine;

// AI 가 몬스터에게서 읽고 시키는 것. Monster 가 구현한다.
public interface IMonsterAgroOwner
{
    MonsterProfile Profile { get; }
    Character Target { get; }
    bool IsBoss { get; }
    bool IsHovering { get; }
    bool AlwaysAgro { get; }
    ENormalState NormalState { get; }
    EMoveState MoveState { get; }
    ELandingState LandingState { get; }
    int FacingDir { get; }
    float MoveSpeed { get; }
    // 서 있어야 하는가 (원거리형은 첫 패턴 범위 안이면, 근접형은 움직일 수 없으면)
    bool ShouldStand { get; }
    Vector2 CenterPosition { get; }

    void Flip(int dir);
    void LookAt(float x);
    void Walk();
    void Stand();
    // 지금 보는 방향으로 한 걸음 (몬스터마다 다를 수 있다)
    void Move();
    bool BeyondMoveLimit(float dir);
    // 추적을 포기했다
    void OnAgroLost();
}

public class MonsterAgroAI
{
    private const float TraceDelay = 0.5f;          // 방향을 바꾼 뒤 다시 돌아볼 때까지
    private const float AgroKeepTime = 5.0f;        // 시야에서 놓친 뒤 추적을 유지하는 시간
    private const float PatrolMoveTimeMin = 3.0f;
    private const float PatrolMoveTimeMax = 5.0f;
    private const float PatrolIdleTime = 3.0f;
    private const float ReturnStopDistance = 0.01f;
    private const float FallCheckDistance = 1.0f;
    private const float TrapCheckExtra = 1.0f;

    private readonly IMonsterAgroOwner owner;
    private readonly Transform transform;
    private readonly Rigidbody2D body;
    private readonly GroundSensor sensor;
    private readonly float bodyWidth;
    private readonly int agroMask;
    private readonly int bossAgroMask;
    private readonly int trapMask;
    private readonly int groundAndPlatformMask;

    private EAgroState state;
    private Vector2 startPos;
    private float leftPatrol;
    private float rightPatrol;
    private float traceTimer = TraceDelay;
    private float agroTimer;
    private bool targetInAgroRange;
    private bool firstPatrol;
    private bool patrolMoving;
    private float patrolTimer;

    public EAgroState State => state;
    // 쫓는 중인가 (처음부터 추적하는 몬스터 포함)
    public bool IsAgro => owner.AlwaysAgro || state == EAgroState.Agro;
    // 순찰 중 걷는 차례인가
    public bool PatrolMoving => patrolMoving;

    // 순찰 · 복귀 기준 위치 (등장 연출로 자리를 옮긴 보스가 다시 정한다)
    public Vector2 StartPosition { get => startPos; set => startPos = value; }

    public MonsterAgroAI(IMonsterAgroOwner owner, Rigidbody2D body, GroundSensor sensor, float bodyWidth)
    {
        this.owner = owner;
        this.body = body;
        this.sensor = sensor;
        this.bodyWidth = bodyWidth;
        transform = body.transform;

        agroMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Platform, GameLayers.Player);
        bossAgroMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Player);
        trapMask = GameLayers.Mask(GameLayers.Trap);
        groundAndPlatformMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Platform);
    }

    #region 외부 알림

    // 생성될 때: 시작 위치를 정하고 순찰(또는 처음부터 추적)로 시작한다
    public void ResetForSpawn(Vector2 position)
    {
        state = owner.AlwaysAgro ? EAgroState.Agro : EAgroState.Normal;
        startPos = position;
        ResetPatrolRange(position.x);
    }

    // 순찰 범위를 centerX 기준으로
    public void ResetPatrolRange(float centerX)
    {
        leftPatrol = centerX - owner.Profile.CustomPatrol;
        rightPatrol = centerX + owner.Profile.CustomPatrol;
    }

    // 바로 순찰을 시작한다 (첫 순찰은 걷기부터)
    public void RestartPatrol()
    {
        firstPatrol = true;
        patrolTimer = 0;
    }

    // 맞으면 보이지 않아도 쫓는다
    public void OnDamaged()
    {
        if (state != EAgroState.Normal)
            return;

        state = EAgroState.Agro;
        patrolTimer = 0;
    }

    // 플레이어가 시야 범위 안에 있는지 잰다 (FixedUpdate)
    public void SenseTarget(float centerOffset)
    {
        targetInAgroRange = MonsterSenses.InBox(transform.position, centerOffset, owner.Profile.AgroRange, owner.Target);
    }

    // 플레이어가 가리는 것 없이 보이는가 (보스는 발판에 가리지 않는다)
    public bool SeesTarget()
    {
        return MonsterSenses.CanSee(owner.CenterPosition, owner.Target, owner.IsBoss ? bossAgroMask : agroMask);
    }

    #endregion

    #region 매 프레임

    public void Tick(float dt)
    {
        if (owner.AlwaysAgro)
        {
            Trace();
            owner.Move();
            IdleToMoveCheck();
        }
        else
        {
            switch (state)
            {
                case EAgroState.Normal:
                    Patrol(dt);
                    break;
                case EAgroState.Agro:
                    Trace();
                    owner.Move();
                    break;
                case EAgroState.Return:
                    ReturnMoving();
                    break;
            }
            AgroSystem(dt);
        }

        traceTimer = Mathf.Min(TraceDelay, traceTimer + dt);
    }

    // 벽 · 함정 · 이동 제한 · 낭떠러지 앞에서 돌아선다 (Move 가 걷기 전에 부른다)
    public void TurnAtObstacles()
    {
        // 공중에서는 돌아서지 않는다 (발밑이 비어 낭떠러지로 판정되어 매 프레임 뒤집히던 문제)
        bool canTurn = owner.IsHovering || owner.LandingState == ELandingState.Ground;
        if (!canTurn)
            return;

        TurnIf(BlockedByWall());
        TurnIf(BlockedByTrap());
        TurnIf(owner.BeyondMoveLimit(owner.FacingDir));
        if (!owner.IsHovering)
            TurnIf(AtCliff());

        // 떠 있는 몬스터는 순찰 반경 안에서만 오간다
        if (state == EAgroState.Normal && owner.Profile.CustomPatrol > 0 && owner.IsHovering)
        {
            if (transform.position.x > rightPatrol)
                owner.Flip(-1);
            if (transform.position.x < leftPatrol)
                owner.Flip(1);
        }
    }

    #endregion

    #region 순찰 · 추적

    // 막혔으면 반대로 돌고 바로 다시 돌아보지 않게 추적 대기를 비운다
    private void TurnIf(bool blocked)
    {
        if (!blocked)
            return;

        owner.Flip(-owner.FacingDir);
        traceTimer = 0;
    }

    private bool BlockedByWall() => owner.FacingDir > 0 ? sensor.WallRight : sensor.WallLeft;

    private bool BlockedByTrap()
    {
        if (trapMask == 0)
            return false;

        float distance = bodyWidth + TrapCheckExtra;
        var dir = owner.FacingDir > 0 ? Vector2.right : Vector2.left;
        return Physics2D.Raycast(transform.position, dir, distance, trapMask).collider;
    }

    private bool AtCliff()
    {
        var from = new Vector2(transform.position.x + owner.FacingDir * bodyWidth * 0.5f, transform.position.y);
        return !Physics2D.Raycast(from, Vector2.down, FallCheckDistance, groundAndPlatformMask).collider;
    }

    // 플레이어가 traceLength 이상 뒤로 가면 돌아본다
    private void Trace()
    {
        if (owner.MoveState != EMoveState.Moving || state == EAgroState.Normal || owner.NormalState == ENormalState.Jump
            || traceTimer < TraceDelay)
            return;

        var target = owner.Target;
        if (!target)
            return;

        float targetX = target.transform.position.x;
        float traceLength = owner.Profile.TraceLength;
        if (owner.FacingDir > 0 ? targetX < transform.position.x - traceLength
                                : targetX > transform.position.x + traceLength)
            owner.LookAt(targetX);
    }

    private void ReturnMoving()
    {
        owner.LookAt(startPos.x);

        Vector2 toStart = startPos - body.position;
        float distance = toStart.magnitude;
        if (distance <= ReturnStopDistance)
        {
            transform.position = startPos;
            state = EAgroState.Normal;
            return;
        }

        body.linearVelocity = toStart / distance * owner.MoveSpeed;
    }

    private void AgroSystem(float dt)
    {
        if (targetInAgroRange)
        {
            if (!SeesTarget())
                return;

            if (state is EAgroState.Normal or EAgroState.Return)
            {
                state = EAgroState.Agro;
                patrolTimer = 0;
            }

            IdleToMoveCheck();
            return;
        }

        if (state != EAgroState.Agro)
            return;

        switch (owner.NormalState)
        {
            case ENormalState.Idle:
                if (owner.MoveSpeed != 0)
                    owner.Walk();
                break;

            case ENormalState.Move:
                agroTimer += dt;
                if (agroTimer >= AgroKeepTime)
                {
                    state = EAgroState.Normal;
                    agroTimer = 0;
                    owner.OnAgroLost();
                }
                break;
        }
    }

    // 서서 기다리던 몬스터를 다시 걷게 한다 (원거리형이 범위 밖 플레이어를 쫓도록)
    private void IdleToMoveCheck()
    {
        if (owner.NormalState != ENormalState.Idle)
            return;

        var target = owner.Target;
        if (target)
            owner.LookAt(target.transform.position.x);

        if (owner.MoveState != EMoveState.Stopping)
            return;

        if (!owner.ShouldStand)
            owner.Walk();
    }

    // 걷기와 멈추기를 번갈아 한다. 걸을 때는 무작위로 왼쪽을 보거나 그대로 간다.
    private void Patrol(float dt)
    {
        if (owner.MoveSpeed == 0)
            return;

        // 떨어지는 중에는 걷기 · 멈추기를 바꾸지 않는다 (착지하면 LandingAction 이 맞춘다)
        bool inAir = !owner.IsHovering && owner.LandingState == ELandingState.Air;
        if (patrolTimer <= 0f && !inAir)
        {
            if (firstPatrol)
            {
                patrolMoving = true;
                firstPatrol = false;
            }
            else
            {
                patrolMoving = !patrolMoving;
            }

            patrolTimer = patrolMoving ? Random.Range(PatrolMoveTimeMin, PatrolMoveTimeMax) : PatrolIdleTime;

            if (patrolMoving)
            {
                owner.Walk();
                // 절반 확률로 왼쪽, 아니면 지금 방향 그대로
                owner.Flip(Random.Range(0, 2) == 0 ? -1 : 0);
            }
            else
            {
                owner.Stand();
            }
        }

        patrolTimer -= dt;
        if (patrolMoving)
            owner.Move();
    }

    #endregion
}
