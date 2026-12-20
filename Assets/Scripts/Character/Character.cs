// 모든 캐릭터(플레이어 · 몬스터 · NPC)의 공통 부분
// 스탯, 버프, 지면 감지, 발판 처리는 부품(Parts)에 맡기고, 여기서는 그것들을 조립해
// 상태 전환(착지·이탈), 피격 리액션, 소환 창구를 제공한다.
// 상태에 따른 애니메이션 규칙은 파생 클래스가 StateSetting 으로 정한다.
//
// 화면 이름 · 소환 정리 · UI 풀 소환은 이 파일 끝 구역에 있다.

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

public abstract partial class Character : MonoBehaviour, ICharacterMotorOwner
{
    [Header("위치")]
    [SerializeField] protected Transform diePos;
    [SerializeField] protected Transform buffEffectPos;
    [SerializeField] protected Transform centerPos;
    [SerializeField] protected Transform fontPos;
    [SerializeField] protected Transform physicCenterPos;
    [SerializeField] protected Transform speechPos;
    [SerializeField] protected Transform speechPos2;
    [SerializeField] protected Transform speechPos3;

    [Header("연출")]
    [SerializeField] private Material hitMaterial; // 맞았을 때 잠깐 바꿔 끼울 머티리얼

    [Header("상태 (확인용)")]
    [SerializeField] protected ENormalState normalState;
    [SerializeField] protected EMoveState moveState;
    [SerializeField] protected ELandingState landingState;
    [SerializeField] protected CharacterStats stats = new CharacterStats();
    [SerializeField] protected BuffController buffs = new BuffController();
    [SerializeField] protected PlatformHandler platforms = new PlatformHandler();

    protected Rigidbody2D body;
    protected BoxCollider2D hitBox;          // 피격 판정 (루트의 BoxCollider2D)
    protected Collider2D physicsCollider;    // 지형 충돌 (자식의 트리거가 아닌 콜라이더, 캡슐)
    protected Vector2 physicsSize;           // 지형 충돌 몸통의 크기
    protected Animator animator;
    private CharacterSpriteView spriteView;

    protected GroundSensor sensor;
    protected SpawnedObjectTracker spawnedObjects;
    private BuffEffectView buffView;

    // 취소 범위: 행동 / 점프 / 넉백. 모두 캐릭터가 비활성화되면 함께 취소된다.
    private CancellationTokenSource lifetimeSource;
    protected ActionChannel action;
    protected ActionChannel jump;
    protected ActionChannel knockBack;

    protected GameTables tables;
    protected CombatSpawner spawner;
    protected ISoundPlayer sound;
    private IDamageTextSpawner damageText;

    private CharacterMotor motor;

    protected int groundMask;
    protected int platformMask;
    protected int groundAndPlatformMask;

    protected Vector3 defaultScale;
    protected Vector3 reverseScale;
    private Vector2 standHitBoxSize;
    private Vector2 standHitBoxOffset;
    private Vector2 downHitBoxSize;
    private Vector2 downHitBoxOffset;

    private const float CeilingRestGap = 0.01f; // 천장 매달림 때 머리와 천장 사이에 남기는 틈

    protected float defaultGravity;
    protected Vector2 chargeTarget;
    protected int airborneCount;
    protected int jumpAttackCount;
    protected int landingAttackCount;
    private bool isCeilingHang;

    protected bool isDie;
    protected bool immortal;
    protected bool dodge;
    protected bool immuneStagger;
    protected bool isCounterAttack;

    public abstract Faction Faction { get; }
    public virtual bool IsBoss => false;
    public virtual bool IsHovering => false;

    public CharacterStats Stats => stats;
    public BuffController Buffs => buffs;
    public Rigidbody2D Body => body;
    public Transform CenterPos => centerPos;
    public Transform BuffEffectPos => buffEffectPos;
    public Transform SpeechPos => speechPos;
    public Transform SpeechPos2 => speechPos2;
    public Transform SpeechPos3 => speechPos3;
    public Vector2 HitBoxSize => hitBox.size;
    protected IReadOnlyList<SpriteRenderer> SpriteRenderers => spriteView.Renderers;

    // 지형 충돌 몸통의 좌우 끝 · 위아래 (발 기준 피벗)
    public float BodyLeftX => transform.position.x - physicsSize.x * 0.5f;
    public float BodyRightX => transform.position.x + physicsSize.x * 0.5f;
    public float BodyBottomY => transform.position.y;
    public float BodyTopY => transform.position.y + physicsSize.y;

    public ENormalState NormalState { get => normalState; set => normalState = value; }
    public EMoveState MoveState => moveState;
    public ELandingState LandingState => landingState;
    public int FacingDir => transform.localScale.x < 0 ? -1 : 1;

    // set 은 연출 · Room · 스킬 코드가 직접 바꾼다
    public bool IsDie { get => isDie; set => isDie = value; }
    public bool Immortal { get => immortal; set => immortal = value; }
    public bool Dodge { get => dodge; set => dodge = value; }
    public bool ImmuneStagger { get => immuneStagger; set => immuneStagger = value; }
    public bool IsCounterAttack { get => isCounterAttack; set => isCounterAttack = value; }

    // 반격 자세에서 정면으로 맞았다 (반격 스킬이 이 표시를 보고 반격한다)
    public void MarkCounterHit() => isCounterAttack = true;

    // 연출 중 다운에서 일어나지 않게 막는다 (IProductionFlow.StandLock 은 모두를 막는다)
    private bool standLocked;
    public bool StandLocked
    {
        get => standLocked || (Services.TryGet<IProductionFlow>(out var production) && production.StandLock);
        set => standLocked = value;
    }

    public bool IsAirborne => normalState == ENormalState.Airborne;
    public bool IsInAir => !IsHovering && landingState == ELandingState.Air;

    // 체력 또는 실드가 바뀌었을 때 (UI 갱신용)
    public event Action HealthChanged;

    // 상태 전환 규칙 (애니메이션 트리거와 이동 가능 여부)
    protected abstract void StateSetting(ENormalState changeState, string triggerName, string animId);
    // 버프가 풀린 직후 바디타입 등을 정리
    protected abstract void StateCheck();
    // 피격·상태이상에서 평상시 상태로 복귀
    protected abstract void StateRecovery();

    #region 생명주기

    protected virtual void Awake()
    {
        CacheComponents();
        ResolveServices();

        groundMask = GameLayers.Mask(GameLayers.Ground);
        platformMask = GameLayers.Mask(GameLayers.Platform);
        groundAndPlatformMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Platform);

        defaultScale = transform.localScale;
        reverseScale = new Vector3(-defaultScale.x, defaultScale.y, defaultScale.z);
        defaultGravity = body.gravityScale;

        standHitBoxSize = hitBox.size;
        standHitBoxOffset = hitBox.offset;
        downHitBoxSize = new Vector2(hitBox.size.y, hitBox.size.x);
        downHitBoxOffset = new Vector2(hitBox.offset.x, hitBox.offset.y * 0.6f);

        sensor = new GroundSensor(physicCenterPos, physicsSize, BottomRadius(), groundMask, groundAndPlatformMask);
        platforms.Init(transform, physicsCollider, platformMask);
        motor = new CharacterMotor(this, body, physicsCollider, physicCenterPos, physicsSize, sensor, platforms);
        spawnedObjects = new SpawnedObjectTracker();
        buffView = new BuffEffectView(this);

        action = new ActionChannel(() => lifetimeSource.Token);
        jump = new ActionChannel(() => lifetimeSource.Token);
        knockBack = new ActionChannel(() => lifetimeSource.Token);

        buffs.Init(tables);
        buffs.Added += buffView.OnBuffAdded;
        buffs.Removed += buffView.OnBuffRemoved;
        buffs.Expired += OnBuffExpired;
        buffs.StatsChanged += RecalculateStats;
        buffs.ShieldChanged += OnShieldChanged;
        stats.AnimationSpeedChanged += ApplyAnimationSpeed;
    }

    protected virtual void OnEnable()
    {
        lifetimeSource = new CancellationTokenSource();
        isDie = false;
        StandHitBox();
        platforms.ReapplyIgnores();
        // 풀에서 재사용될 때 살아 있는 토큰으로 시작한다
        action.Replace();
        jump.Replace();
        knockBack.Replace();
    }

    protected virtual void Update()
    {
        UpdateAirborneDown();
        buffs.Tick(Time.deltaTime);
    }

    protected virtual void FixedUpdate()
    {
        ClampFallSpeed();
        platforms.IgnoreLastStandIfBelow();
        platforms.RestorePassedPlatforms(normalState == ENormalState.Dash);
        CheckCollisions();
        CheckCeiling();
        FollowMovingPlatform();
        FixedTick();
        motor.ApplyGroundStick();
    }

    // 파생 클래스의 FixedUpdate 처리 (이동 입력 등). 지면 고정보다 먼저 돌아야 하므로 FixedUpdate 대신 여기서 한다.
    protected virtual void FixedTick() { }

    protected virtual void OnDisable()
    {
        platforms.Clear();
        action.Cancel();
        jump.Cancel();
        knockBack.Cancel();
        lifetimeSource?.Cancel();
        lifetimeSource?.Dispose();
        lifetimeSource = null;
    }

    protected CancellationToken LifetimeToken => lifetimeSource?.Token ?? new CancellationToken(true);

    private void CacheComponents()
    {
        body = GetComponent<Rigidbody2D>();
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        hitBox = GetComponent<BoxCollider2D>();

        foreach (var col in GetComponentsInChildren<Collider2D>())
        {
            if (!col.isTrigger)
            {
                physicsCollider = col;
                break;
            }
        }
        physicsSize = PhysicsSizeOf(physicsCollider);

        animator = GetComponentInChildren<Animator>();
        spriteView = new CharacterSpriteView(gameObject, animator ? animator.transform : null, hitMaterial);
    }

    private static Vector2 PhysicsSizeOf(Collider2D col)
    {
        return col switch
        {
            CapsuleCollider2D capsule => capsule.size,
            BoxCollider2D box => box.size,
            _ => col ? (Vector2)col.bounds.size : Vector2.one,
        };
    }

    // 몸통 바닥 반원의 반지름 (세로 캡슐만. 박스는 0)
    private float BottomRadius()
    {
        if (physicsCollider is CapsuleCollider2D capsule && capsule.direction == CapsuleDirection2D.Vertical)
            return Mathf.Min(capsule.size.x, capsule.size.y) * 0.5f;
        return 0f;
    }

    private void ResolveServices()
    {
        tables = Services.Get<GameTables>();
        spawner = Services.Get<CombatSpawner>();
        sound = Services.Get<ISoundPlayer>();
        damageText = Services.Get<IDamageTextSpawner>();
    }

    #endregion

    #region 지면 · 발판

    protected virtual void CheckCollisions()
    {
        sensor.CheckWalls(platforms.IsRiding);
        platforms.CheckUpPlatforms();

        // 빠르게 내려가는 발판 위에서는 한 프레임 떨어지지 않도록 레이를 늘린다
        float extra = 0f;
        var moving = platforms.CurrentMoving;
        if (moving != null && moving.Velocity.y < 0f)
            extra = Mathf.Abs(moving.Velocity.y) * Time.fixedDeltaTime;
        // 떨어지는 중에는 다음 스텝에 닿을 지면을 미리 본다.
        // 캡슐 둥근 바닥이 모서리에 먼저 부딪혀 옆으로 밀리기 전에 착지시키기 위해서다.
        if (body.linearVelocityY < 0f)
            extra = Mathf.Max(extra, -body.linearVelocityY * Time.fixedDeltaTime);
        // 땅 위에 있던 중이면 조금 아래까지 지면으로 본다 (경사 골짜기·내리막에서 한 프레임 공중 판정 방지)
        if (landingState == ELandingState.Ground && !motor.IsLaunchedUp()
            && normalState != ENormalState.Airborne && (normalState != ENormalState.Dash || motor.GroundCharging)
            && !platforms.DownJumping)
            extra = Mathf.Max(extra, GroundSensor.SnapDistance);

        sensor.CheckGround(extra, platforms.IsIgnored);
        if (sensor.Grounded)
            OnGrounded();
        else
            OnLeftGround();

        sensor.CheckAirborneGround(platforms.IsIgnored);
        if (sensor.AirborneGrounded && normalState == ENormalState.Airborne && body.linearVelocityY < 0.01f)
            DownAndStand().Forget();
    }

    private void OnGrounded()
    {
        platforms.UpdateStandPlatform(sensor.GroundLeftHit, sensor.GroundRightHit);

        if (body.linearVelocityY >= 0.01f)
            return;

        if (landingState == ELandingState.Air && normalState != ENormalState.Dash)
            SetLandingState(ELandingState.Ground);

        jumpAttackCount = 0;
        LandingAction();
    }

    protected virtual void OnLeftGround()
    {
        SetLandingState(ELandingState.Air);

        if (normalState is ENormalState.Idle or ENormalState.Move)
        {
            // 걸어서 발판 끝을 벗어나면 그 발판을 통과시킨다 (다시 올라탈 때 걸리지 않게)
            if (platforms.LastStand.collider)
                platforms.Ignore(platforms.LastStand, true);

            StateSetting(ENormalState.Jump, AnimNames.JumpDown, AnimNames.JumpDown);
        }

        platforms.IsOnPlatform = false;
        platforms.CurrentMoving = null;
    }

    // 점프 착지
    protected virtual void LandingAction()
    {
        if (normalState == ENormalState.Jump)
            StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
    }

    // 상승 중 천장에 닿으면 잠깐 멈췄다가 떨어진다
    private void CheckCeiling()
    {
        // 떠 있는 몬스터는 천장에 매달리지 않는다
        if (IsHovering)
            return;

        bool rising = landingState == ELandingState.Air && body.linearVelocityY > 0.01f;
        // 올라가는 중이면 이번 스텝에 올라갈 만큼 위까지 미리 본다 (빠른 점프에서도 머리를 박기 전에 알아챈다)
        sensor.CheckCeiling(rising ? body.linearVelocityY * Time.fixedDeltaTime : 0f);

        if (!rising || isCeilingHang || !sensor.CeilingHit)
            return;

        // 천장에 머리를 붙인 채로 멈춘다 (조금 띄워 파고들지 않게)
        float rise = sensor.CeilingGap - CeilingRestGap;
        if (rise > 0f)
            body.position += Vector2.up * rise;

        CeilingHang(jump.Restart()).Forget();
    }

    private async UniTaskVoid CeilingHang(CancellationToken ct)
    {
        body.linearVelocityY = 0;
        SetGravity(0);
        isCeilingHang = true;

        float timer = 0f;
        while (timer < CombatConst.CeilingHangTime)
        {
            timer += Time.fixedDeltaTime;
            if (!await Wait.NextFixed(ct))
            {
                isCeilingHang = false;
                return;
            }
        }

        RestoreGravity();
        isCeilingHang = false;
    }

    // 움직이는 발판 위에서 속도를 맞춘다 (입력이 없어 Move 가 불리지 않을 때도)
    private void FollowMovingPlatform()
    {
        var moving = platforms.CurrentMoving;
        if (moving == null)
            return;

        if (IsPlatformFollow())
        {
            body.linearVelocity = moving.Velocity;
        }
        else if (landingState == ELandingState.Ground && normalState is ENormalState.Idle or ENormalState.Move)
        {
            // 발판 위에서 걷는 중: 수평은 입력 속도, 수직만 발판에 맞춘다
            body.linearVelocityY = moving.Velocity.y;
        }
        else if (normalState == ENormalState.Jump && Mathf.Abs(body.linearVelocityY - moving.Velocity.y) < 0.5f)
        {
            SetLandingState(ELandingState.Ground);
            jumpAttackCount = 0;
            LandingAction();
        }
    }

    // 대시 종료 시점에 발밑이 발판이면 통과를 풀고 즉시 착지로 본다 (한 프레임 공중 판정 방지)
    protected void DashEndLandingCheck()
    {
        sensor.ProbeFeet(out var left, out var right);
        if (!left.collider && !right.collider)
            return;

        platforms.RestoreUnderFeet(left.collider, right.collider);
        SetLandingState(ELandingState.Ground);
    }

    public void ClearLastPlatform() => platforms.ClearLastStand();
    public void ClearIgnorePlatform() => platforms.Clear();

    #endregion

    #region 상태

    protected void SetMoveState(EMoveState state)
    {
        moveState = state;
    }

    protected void SetLandingState(ELandingState state)
    {
        if (state == ELandingState.Ground)
            platforms.DownJumping = false;

        landingState = state;
    }

    protected void SetBodyType(EBodyType bodyType)
    {
        stats.Current.bodyType = bodyType;
    }

    protected void ResetBodyType()
    {
        stats.ResetBodyType();
    }

    // 피격 리액션 중인가
    protected bool IsDamagedState()
    {
        return normalState is ENormalState.Grabbed or ENormalState.Frozen or ENormalState.Airborne
            or ENormalState.Down or ENormalState.Stun or ENormalState.Damaged;
    }

    // 군중제어 중인가
    protected bool IsCrowdControlled()
    {
        return normalState is ENormalState.Grabbed or ENormalState.Frozen or ENormalState.Stun
            || buffs.Has(EBuffType.Stun);
    }

    // 움직이는 발판을 그대로 따라가는 상태인가
    protected bool IsPlatformFollow()
    {
        return moveState == EMoveState.Stopping &&
               (normalState is ENormalState.Idle or ENormalState.Attack or ENormalState.JumpAttack || IsDamagedState());
    }

    // 연출용: 외부에서 상태·애니메이션을 지정한다
    public void CustomAnimTrigger(ENormalState state, string triggerName, string animId = null)
    {
        StateSetting(state, triggerName, animId);
    }

    public void Stop()
    {
        if (normalState == ENormalState.Move)
        {
            animator.ResetTrigger(AnimNames.Move);
            StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        }

        if (moveState == EMoveState.Moving)
            SetMoveState(EMoveState.Stopping);
    }

    public void ForceIdle()
    {
        SetMoveState(EMoveState.Stopping);
        CancelMotion();
        action.Restart();
        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
    }

    public void ForceJump()
    {
        CancelMotion();
        action.Restart();
        StateSetting(ENormalState.Idle, AnimNames.Jump, AnimNames.Jump);
    }

    // 연출 시작: 공중이면 점프 자세, 지상이면 서 있는 자세로
    public void ForceProduct()
    {
        if (landingState == ELandingState.Air)
            ForceJump();
        else
            ForceIdle();
    }

    public void EventStand()
    {
        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        StandHitBox();
    }

    // 행동 취소
    public virtual void CancelMotion(bool cancelJump = true, bool zeroVelocity = true, bool resetLandingAttack = true)
    {
        action.Cancel();
        knockBack.Cancel();
        if (cancelJump)
            jump.Cancel();

        if (zeroVelocity)
            body.linearVelocity = Vector2.zero;
        if (resetLandingAttack)
            landingAttackCount = 0;

        platforms.DownJumping = false;
        isCounterAttack = false;
        RestoreGravity();
        ResetSpritePos();

        float clearDelay = 0f;
        if (normalState == ENormalState.Dash)
        {
            dodge = false;
            hitBox.enabled = true;
            body.linearVelocity = Vector2.zero;
            DashEndLandingCheck();
            clearDelay = CombatConst.DashCancelEffectDelay;
        }

        spawnedObjects.Clear(ESpawnTrack.ControlAttack, clearDelay, LifetimeToken);
        spawnedObjects.Clear(ESpawnTrack.Normal, clearDelay, LifetimeToken);
    }

    #endregion

    #region 스탯 · 버프

    public void RecalculateStats()
    {
        stats.Recalculate(buffs.Buffs);
    }

    private void ApplyAnimationSpeed(float moveRatio, float attackRatio)
    {
        if (!animator)
            return;

        animator.SetFloat(AnimNames.MoveSpeed, moveRatio);
        animator.SetFloat(AnimNames.AttackSpeed, attackRatio);
    }

    // 스턴·무력화·빙결이 풀리면 평상시 상태로
    private void OnBuffExpired(Buff buff)
    {
        if (!buff.IsCrowdControl)
            return;

        StateCheck();
        if (normalState is ENormalState.Stun or ENormalState.Stagger or ENormalState.Frozen)
            StateRecovery();
    }

    private void OnShieldChanged(bool expiredByTime)
    {
        stats.Current.shield = buffs.TotalShield;
        buffView.OnShieldChanged(buffs.TotalShield);

        // 시간 만료로 줄면 피격 이벤트가 없으므로 따로 알린다
        if (expiredByTime || buffs.TotalShield == 0)
            HealthChanged?.Invoke();
    }

    protected void AddBuff(string buffId, int value, float time, int count, Action endAction = null)
    {
        buffs.AddBuff(buffId, value, time, count, endAction);
    }

    protected void RemoveBuff(string buffId)
    {
        buffs.Remove(buffId);
    }

    protected void AddShield(string sourceId, int amount, float duration, int priority = 0, Action endAction = null)
    {
        buffs.AddShield(sourceId, amount, duration, priority, endAction);
    }

    // 상태이상. 무력화는 스트롱아머를, 갑옷 파괴는 슈퍼아머를 깬다.
    public void AddDeBuff(EBuffType type, float time, int count, Action endAction = null,
                          float tickInterval = 0, float firstTick = 0, Action tickAction = null)
    {
        bool added = buffs.AddDeBuff(type, time, count, endAction, tickInterval, firstTick, tickAction);
        if (!added)
            return;

        var originBody = stats.Origin.bodyType;
        if (type == EBuffType.Stagger && originBody == EBodyType.StrongArmor)
            SetBodyType(EBodyType.Normal);
        else if (type == EBuffType.ArmorBreak && originBody == EBodyType.SuperArmor)
            SetBodyType(EBodyType.Normal);
    }

    public void ClearAllBuffs()
    {
        buffs.Clear();
        spawnedObjects.Clear(ESpawnTrack.Buff, 0, LifetimeToken);
        buffView.Clear();
    }

    #endregion

    #region 피해

    public int FinalDamage(int damage)
    {
        return Mathf.Max(1, damage - stats.Current.defence);
    }

    public virtual void TakeDamage(int damage, bool isTrapAttack)
    {
        if (damage <= 0)
            return;

        int left = buffs.ConsumeShield(damage);
        if (left > 0)
            stats.Current.hp = Mathf.Max(0, stats.Current.hp - left);

        HealthChanged?.Invoke();
    }

    protected virtual void Heal(int amount)
    {
        if (amount <= 0)
            return;

        stats.Current.hp = Mathf.Min(stats.Current.maxHp, stats.Current.hp + amount);
        HealthChanged?.Invoke();
    }

    public virtual void TakeStagger(int stagger)
    {
        if (immuneStagger)
            return;

        stats.Current.stagger = Mathf.Max(0, stats.Current.stagger - stagger);
    }

    public virtual void Die()
    {
        CancelMotion();
        spawnedObjects.Clear(ESpawnTrack.Buff, 0, LifetimeToken);
        buffView.Clear();
        isDie = true;
    }

    #endregion

    #region 피격 리액션

    // 잡기: grabPosition 까지 끌려간 뒤 튕겨 나간다
    public void Grabbed(Vector3 grabPosition)
    {
        CancelMotion();
        StateSetting(ENormalState.Grabbed, AnimNames.Grabbed, AnimNames.Grabbed);
        SetMoveState(EMoveState.Stopping);
        SetGravity(0);
        body.linearVelocity = Vector2.zero;

        GrabbedRoutine(grabPosition, action.Restart()).Forget();
    }

    private async UniTaskVoid GrabbedRoutine(Vector3 grabPosition, CancellationToken ct)
    {
        float boundX = transform.position.x < grabPosition.x ? -CombatConst.GrabbedBoundX : CombatConst.GrabbedBoundX;

        while (transform.position != grabPosition)
        {
            transform.position = Vector2.MoveTowards(transform.position, grabPosition, CombatConst.GrabbedSpeed * Time.deltaTime);
            if (!await Wait.NextFrame(ct))
                return;
        }

        Airborne(boundX, CombatConst.GrabbedBoundY, false);
    }

    public virtual void Airborne(float xVelocity, float yVelocity, bool ignoreWeight)
    {
        if (normalState is ENormalState.Grabbed or ENormalState.Frozen)
            return;
        if (xVelocity == 0 && yVelocity == 0)
            return;

        CancelMotion();

        airborneCount = 1;
        SetLandingState(ELandingState.Air);
        SetMoveState(EMoveState.Stopping);
        animator.ResetTrigger(AnimNames.Jump);

        action.Restart();
        AirborneBound(xVelocity, yVelocity, ignoreWeight);
        DownHitBox();
    }

    protected virtual void AirborneBound(float xVelocity, float yVelocity, bool ignoreWeight)
    {
        StateSetting(ENormalState.Airborne, AnimNames.Airborne, AnimNames.Airborne);
        SetLandingState(ELandingState.Air);
        // 공중 몬스터도 떴다 떨어지므로 기본 중력으로
        SetGravity(CombatConst.BasicGravity);

        float finalY = ignoreWeight ? yVelocity : yVelocity - stats.Current.weight;
        finalY = Mathf.Max(finalY, CombatConst.MinAirborneVelocity);

        body.linearVelocity = new Vector2(xVelocity, finalY);
    }

    // 에어본 후 착지: 첫 착지는 한 번 튀어오르고, 그 다음은 누워 있다가 일어난다
    protected virtual async UniTaskVoid DownAndStand()
    {
        StateSetting(ENormalState.Down, AnimNames.Down, AnimNames.Down);
        SetLandingState(ELandingState.Ground);
        SetMoveState(EMoveState.Stopping);
        SpawnEffect(CombatIds.DownDust, (Vector2)transform.position);

        var ct = action.Token;
        if (airborneCount > 0)
        {
            airborneCount -= 1;
            if (!await Wait.Seconds(CombatConst.ReboundSecond, ct))
                return;

            AirborneBound(0, CombatConst.ReboundForce, true);
            return;
        }

        if (!await Wait.Seconds(CombatConst.DownSecond, ct))
            return;

        if (StandLocked || isDie)
            return;

        StateRecovery();
    }

    public void Stun(float time)
    {
        AddDeBuff(EBuffType.Stun, time, 0);
        SetMoveState(EMoveState.Stopping);

        // 더 강한 리액션 중이면 애니메이션은 바꾸지 않는다
        if (normalState is ENormalState.Grabbed or ENormalState.Frozen or ENormalState.Airborne
            or ENormalState.Down or ENormalState.Stun)
            return;

        CancelMotion();
        action.Restart();
        StateSetting(ENormalState.Stun, AnimNames.Stun, AnimNames.Stun);
    }

    public virtual void Stagger()
    {
        AddDeBuff(EBuffType.Stagger, stats.Current.staggerTime, 0);
        SetMoveState(EMoveState.Stopping);

        CancelMotion();
        action.Restart();
        StateSetting(ENormalState.Stagger, AnimNames.Stagger, AnimNames.Stagger);
        immuneStagger = true;

        // 투명화 해제
        spriteView.ResetColor();
    }

    public void Frozen(float time)
    {
        AddDeBuff(EBuffType.Frozen, time, 0, OnFrozenEnd);
        SetMoveState(EMoveState.Stopping);

        if (normalState is ENormalState.Grabbed or ENormalState.Frozen)
            return;

        CancelMotion();
        action.Restart();

        // 강제로 세우고 얼린다
        StandHitBox();
        StateSetting(ENormalState.Frozen, AnimNames.Stun, AnimNames.Stun);
    }

    private void OnFrozenEnd()
    {
        var effect = SpawnEffect(CombatIds.FrozenEndEffect, centerPos);
        if (effect)
            effect.transform.localScale = Vector3.one * hitBox.size.x;
    }

    public virtual void Damaged(float damagedTime)
    {
        if (damagedTime == 0)
            return;

        if (normalState is ENormalState.Grabbed or ENormalState.Frozen or ENormalState.Airborne
            or ENormalState.Down or ENormalState.Stun)
            return;

        CancelMotion();
        var ct = action.Restart();
        StateSetting(ENormalState.Damaged, AnimNames.Damaged, AnimNames.Damaged);
        SetMoveState(EMoveState.Stopping);
        RecoverAfter(damagedTime, ct).Forget();
    }

    private async UniTaskVoid RecoverAfter(float seconds, CancellationToken ct)
    {
        if (await Wait.Seconds(seconds, ct))
            StateRecovery();
    }

    // 넉백: 거리를 KnockBackTime 동안 일정 속도로 밀린다 (양수 오른쪽, 음수 왼쪽)
    public void KnockBack(float length)
    {
        if (length == 0)
            return;
        if (normalState is ENormalState.Down or ENormalState.Frozen)
            return;

        KnockBackRoutine(length, knockBack.Restart()).Forget();
    }

    private async UniTaskVoid KnockBackRoutine(float length, CancellationToken ct)
    {
        var dir = length >= 0 ? Vector2.right : Vector2.left;
        body.linearVelocity = dir * (Mathf.Abs(length) / CombatConst.KnockBackTime);

        int steps = Mathf.CeilToInt(CombatConst.KnockBackTime / Time.fixedDeltaTime);
        for (int i = 0; i < steps; i++)
        {
            if (!await Wait.NextFixed(ct))
                return;
        }

        body.linearVelocity = Vector2.zero;
    }

    #endregion

    #region 이동 · 물리

    public void Flip(int dir)
    {
        if (dir < 0)
            transform.localScale = reverseScale;
        else if (dir > 0)
            transform.localScale = defaultScale;
    }

    // 해당 x 좌표를 바라본다
    public virtual void LookAt(float xPos)
    {
        if (xPos > transform.position.x)
            transform.localScale = defaultScale;
        else if (xPos < transform.position.x)
            transform.localScale = reverseScale;
    }

    // 공격이 날아온 방향을 바라본다 (오른쪽으로 진행한 공격이면 왼쪽을 본다)
    public void LookAtAttacker(int attackDir)
    {
        Flip(-attackDir);
    }

    public void SetGravity(float value)
    {
        body.gravityScale = value;
    }

    public void RestoreGravity()
    {
        body.gravityScale = defaultGravity;
    }

    public void StopVelocity_X() => body.linearVelocityX = 0;
    public void StopVelocity_Y() => body.linearVelocityY = 0;
    public void ZeroVelocity() => body.linearVelocity = Vector2.zero;
    public void CustomJump(Vector2 velocity) => body.linearVelocity = velocity;

    // 반동: 보는 반대 방향으로 밀린다
    protected void Rebound(float force)
    {
        body.linearVelocity = new Vector2(-FacingDir * force, body.linearVelocityY);
    }

    private void ClampFallSpeed()
    {
        if (body.bodyType == RigidbodyType2D.Dynamic && body.linearVelocityY < -CombatConst.MaxFallSpeed)
            body.linearVelocityY = -CombatConst.MaxFallSpeed;
    }

    // 에어본 애니메이션 중 떨어지기 시작하면 낙하 애니메이션으로
    private void UpdateAirborneDown()
    {
        if (body.linearVelocityY < 0 && animator.GetCurrentAnimatorStateInfo(0).IsName(AnimNames.Airborne))
            animator.SetTrigger(AnimNames.AirborneDown);
    }

    // 지형을 무시하고 chargeTarget 방향으로 돌진한다 (CharacterMotor.Charge 참고)
    protected UniTask<bool> Charge(float basicSpeed, float limitMag, float chargeLength, float accelPercent, CancellationToken ct,
                                   bool followGround = false)
        => motor.Charge(chargeTarget, basicSpeed, limitMag, chargeLength, accelPercent, ct, followGround);

    // 목표 좌표까지 돌진 (지형 무시). 도착하거나 limitTime 이 지나면 멈춘다.
    protected UniTask<bool> ChargeToTarget(float basicSpeed, float limitMag, float accelPercent,
                                           Vector2 targetPos, float limitTime, CancellationToken ct, float tolerance = 0.2f)
        => motor.ChargeToTarget(basicSpeed, limitMag, accelPercent, targetPos, limitTime, ct, tolerance);

    // 발밑 경사에서 가로 속도에 곱할 값 (cos 경사각)
    protected float SlopeSpeedScale() => motor.SlopeSpeedScale();

    void ICharacterMotorOwner.OnChargeStopped() => DashEndLandingCheck();

    // 피격 판정의 앞·뒤 x 좌표 (벽 판정 몬스터 위에 떨어졌을 때 밀어내기용)
    public float ColFront() => transform.position.x + FacingDir * hitBox.size.x * 0.5f;
    public float ColBehind() => transform.position.x - FacingDir * hitBox.size.x * 0.5f;

    #endregion

    #region 히트박스 · 연출

    protected void StandHitBox()
    {
        hitBox.size = standHitBoxSize;
        hitBox.offset = standHitBoxOffset;
    }

    protected virtual void DownHitBox()
    {
        hitBox.size = downHitBoxSize;
        hitBox.offset = downHitBoxOffset;
    }

    protected void ShakeSpritePos(float range) => spriteView.Shake(range);
    protected void ResetSpritePos() => spriteView?.ResetPosition();
    public void SetSprite(bool visible) => spriteView.SetVisible(visible);

    // 맞았을 때 잠깐 하얗게
    public void FlashHit() => spriteView.Flash(LifetimeToken);

    // 깜빡이다 사라진다
    public virtual void BlinkDelete()
    {
        BlinkDeleteRoutine(action.Restart()).Forget();
    }

    private async UniTaskVoid BlinkDeleteRoutine(CancellationToken ct)
    {
        if (await spriteView.Blink(ct))
            gameObject.SetActive(false);
    }

    protected void PlaySound(string soundId, float volumeScale = SoundVolume.Default)
    {
        sound.Play(soundId, volumeScale);
    }

    public void ShowDamage(int value, EDamageText kind)
    {
        if (value == 0)
            return;

        var pos = fontPos.position + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 1f));
        damageText.Show(pos, value, kind, Faction);
    }

    protected void ShowHeal(int value)
    {
        if (value != 0)
            damageText.Show(fontPos.position, value, EDamageText.Heal, Faction);
    }

    #endregion

    #region 소환


    // 공격 판정 소환. tracePos 인 오브젝트는 at 을 따라간다.
    public GameObject SpawnAttack(string id, Transform at, int zAngle = 0, int missileDir = 0)
    {
        var options = new SpawnOptions { withAttack = true, follow = at, zAngle = zAngle, missileDir = missileDir };
        return spawner.Spawn(this, id, at.position, options, TrackSpawned);
    }

    public GameObject SpawnAttack(string id, Vector2 position, int zAngle = 0, int missileDir = 0)
    {
        var options = new SpawnOptions { withAttack = true, zAngle = zAngle, missileDir = missileDir };
        return spawner.Spawn(this, id, position, options, TrackSpawned);
    }

    // 수류탄형 공격: target 지점에 떨어지도록 던진다 (Grenade.json 에 있는 id)
    public GameObject ThrowAttack(string id, Transform at, Vector2 target)
    {
        var options = new SpawnOptions { withAttack = true, follow = at, hasThrowTarget = true, throwTarget = target };
        return spawner.Spawn(this, id, at.position, options, TrackSpawned);
    }

    // 판정 없는 이펙트 소환
    public GameObject SpawnEffect(string id, Transform at, int zAngle = 0, bool isBuff = false)
    {
        var options = new SpawnOptions { follow = at, zAngle = zAngle, isBuff = isBuff };
        return spawner.Spawn(this, id, at.position, options, TrackSpawned);
    }

    public GameObject SpawnEffect(string id, Vector2 position, int zAngle = 0)
    {
        var options = new SpawnOptions { zAngle = zAngle };
        return spawner.Spawn(this, id, position, options, TrackSpawned);
    }

    public void ReleaseEffect(GameObject effect)
    {
        spawnedObjects.Release(effect);
    }

    // 피격 판정 범위 안 무작위 위치에 이펙트
    public void SpawnHitEffect(string id, float minScale = 1f, float maxScale = 1f)
    {
        float rangeX = hitBox.size.x * 0.5f;
        float rangeY = hitBox.size.y * 0.5f;
        var pos = new Vector2(
            transform.position.x + Random.Range(-rangeX, rangeX),
            transform.position.y + hitBox.offset.y + Random.Range(-rangeY, rangeY));

        var effect = SpawnEffect(id, pos);
        if (!effect)
            return;

        float scale = minScale < 1f ? Random.Range(minScale, maxScale) : 1f;
        effect.transform.localScale = Vector3.one * scale;
    }

    // 행동이 끊겨도 남아야 하는 판정·이펙트 정리 (공격 판정 전체)
    protected void ClearAttackObjects()
    {
        spawnedObjects.Clear(ESpawnTrack.Attack, 0, LifetimeToken);
    }

    protected void ClearNormalObjects(float delay)
    {
        spawnedObjects.Clear(ESpawnTrack.Normal, delay, LifetimeToken);
    }

    #endregion

    protected virtual void OnDrawGizmos()
    {
        if (sensor == null)
            return;

        sensor.DrawGizmos(normalState is ENormalState.Airborne or ENormalState.Down);
        platforms.DrawGizmos();
    }
    #region 화면 이름 · 소환 정리 · UI 풀 소환

    // 화면에 보이는 이름 (보스 체력바 · 등장 문구)
    public virtual string DisplayName => stats.Origin.id;

    // 목록을 비우고 delay 후 끈다. 대기 중 새로 소환된 오브젝트는 건드리지 않는다.
    protected void ClearSpawned(ESpawnTrack kind, float delay = 0.0f)
    {
        if (!Services.Get<IGameSession>().InGame)
            return;

        // 버프 이펙트 표시는 버프 이펙트 목록과 수명을 맞춘다
        if (kind == ESpawnTrack.Buff)
            buffView.Clear();

        spawnedObjects.Clear(kind, delay, LifetimeToken);
    }

    // 몬스터 체력바는 정리 대상이 아니다.
    // 공격 판정이 붙은 프리팹을 이펙트로 꺼냈으면 정리하지 않는다
    private void TrackSpawned(GameObject obj, ESpawnTrack kind)
    {
        if (kind is ESpawnTrack.Normal or ESpawnTrack.Buff && (obj.GetComponent<TotalBar>() || obj.GetComponent<Attack>()))
            return;

        spawnedObjects.Track(obj, kind);
    }

    #endregion
}
