// 몬스터 공통
// 이동: 순찰 · 추적 · 복귀 판단은 MonsterAgroAI 가, 체력 표시는 MonsterHealthDisplay 가, 등장 연출은 MonsterAppearMotion 이 한다.
// 공격: 매 프레임 쓸 수 있는 패턴을 MonsterPatternBook 이 고르고, 패턴 동작은 MonsterPattern 이 한다.
// 피격 · 상태이상은 Character 가 하고, 여기서는 몬스터에 맞게 복귀 방식만 정한다.
// 몬스터별 차이는 파생 클래스가 CreatePatterns 로 넘긴다.

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

// 몬스터 애니메이터 트리거
public static class MonsterAnim
{
    public const string Appear = "Appear";
    public const string AppearEnd = "AppearEnd";
    public const string Leap = "Leap";
    public const string Pattern = "Pattern";   // 패턴 안에서 다음 동작으로 넘길 때
    public const string Pattern2 = "Pattern2";
    public const string Pattern3 = "Pattern3";
    public const string Pattern4 = "Pattern4";
    public const string Landing = "Landing";
    public const string Die = "Die";
    public const string Step = "Step";
    public const string AttackPrefix = "Attack_"; // Attack_0, Attack_1 ... 패턴 번호
}

public abstract partial class Monster : Character, IMonsterPatternHost, IMonsterAgroOwner
{
    private const string AttackTriggerPrefix = MonsterAnim.AttackPrefix;

    // 호버링
    private const float LeapCheckDistance = 30f;
    private const float DefaultLeapHeight = 3.0f;
    private const float LeapSpeed = 15.0f;
    private const float LeapCeilingMargin = 0.2f;
    private const float AfterLeapAttackDelay = 0.5f; // 도약 직후 바로 공격하지 않도록

    // 피격 · 사망
    private const float StaggerAirborneY = 5f;
    private const string DieSuffix = "_Die";

    [Header("몬스터")]
    [SerializeField] protected EMonsterType monsterType;
    [SerializeField] private bool alwaysAgro;                 // 처음부터 추적 (아레나 등)
    [Tooltip("죽으면 바로 폭발 이펙트를 남기고 사라진다")]
    [SerializeField] private bool explodeOnDeath = true;
    [Tooltip("시작할 때 등장 연출부터 한다")]
    [SerializeField] private bool appearOnStart;

    [Header("이동 제한 (월드 x, 아레나 · 스포너가 정한다)")]
    [SerializeField] private bool useMoveLimit;
    [SerializeField] private float limitLeft;
    [SerializeField] private float limitRight;

    [Header("위치 · 연출")]
    [SerializeField] private Transform hpBarPos;
    [SerializeField] private SpriteRenderer[] appearMotions; // 등장 연출 이미지

    private MonsterProfile profile;
    private readonly MonsterPatternBook patternBook = new MonsterPatternBook();
    private MonsterPattern[] patterns;
    private readonly List<int> attackTriggers = new List<int>();

    private IPlayerParty party;
    private MonsterChannel monsterChannel;
    private MonsterHealthDisplay health;
    private SortingGroup sortingGroup;

    protected ICameraShaker shaker;
    private MonsterAgroAI agroAI;
    private float leapHeight;
    protected float arriveHeight;
    private bool patternStarting;
    private int currentPattern = -1;
    private MonsterAppearMotion appearMotion;
    private bool deathReported;

    public override Faction Faction => Faction.Monster;
    public override bool IsBoss => monsterType is EMonsterType.MiniBoss or EMonsterType.Boss or EMonsterType.HiddenBoss;
    public override bool IsHovering => profile != null && profile.Hovering;

    public EMonsterType MonsterType { get => monsterType; set => monsterType = value; }
    public bool AlwaysAgro { get => alwaysAgro; set => alwaysAgro = value; }
    public bool ExplodeOnDeath { get => explodeOnDeath; set => explodeOnDeath = value; }
    public EAgroState AgroState => agroAI.State;

    // 순찰 · 복귀 기준 위치 (등장 연출로 자리를 옮긴 보스가 다시 정한다)
    protected Vector2 StartPosition { get => agroAI.StartPosition; set => agroAI.StartPosition = value; }
    public MonsterProfile Profile => profile;
    public int Page => patternBook.Page;

    // 보스 이름 등에 쓰는 표시 이름 (Talk.json)
    public string DisplayName => tables.GetTalk(profile.NameTalk)?.kr ?? profile.Id;

    // 몬스터 id (Monster.json). 기본은 프리팹 이름 "Monster_Bat (1)" 에서 앞부분.
    protected virtual string MonsterId => name.Split(' ', '(')[0];

    // 패턴 번호 순서대로
    protected abstract MonsterPattern[] CreatePatterns();

    #region 생명주기

    protected override void Awake()
    {
        base.Awake();

        party = Services.Get<IPlayerParty>();
        shaker = Services.Get<ICameraShaker>();
        monsterChannel = Services.Get<MonsterChannel>();
        health = new MonsterHealthDisplay(this, hpBarPos, Services.Get<IWorldUIPool>(), Services.Get<BossHealthChannel>());

        agroAI = new MonsterAgroAI(this, body, sensor, physicsSize.x);
        appearMotion = new MonsterAppearMotion(animator.transform, appearMotions);

        foreach (var parameter in animator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name.StartsWith(AttackTriggerPrefix))
                attackTriggers.Add(parameter.nameHash);
        }

        profile = Services.Get<MonsterProfiles>().Get(MonsterId);
        if (profile == null)
        {
            Debug.LogError($"[Monster] Monster.json 에 {MonsterId} 가 없습니다.");
            enabled = false;
            return;
        }

        patternBook.Init(profile);
        patterns = CreatePatterns() ?? Array.Empty<MonsterPattern>();
        if (patterns.Length < profile.PatternCount)
            Debug.LogWarning($"[Monster] {MonsterId}: 테이블의 패턴 {profile.PatternCount}개 중 {patterns.Length}개만 구현되어 있습니다.");
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (profile == null)
            return;

        stats.Init(profile.BaseStat.Clone());
        stats.Recalculate(buffs.Buffs);
        patternBook.ResetForSpawn();

        // 떠 있는 몬스터는 중력 0
        defaultGravity = profile.Hovering ? 0f : 1f;
        RestoreGravity();

        isDie = false;
        deathReported = false;
        health.ResetForSpawn();
        patternStarting = false;
        currentPattern = -1;
        // 보스는 데이터에 시야 범위가 없다 (방에 들어오면 싸움이 시작되는 구조) → 처음부터 추적한다
        if (IsBoss && profile.AgroRange == Vector2.zero)
            alwaysAgro = true;
        SetLandingState(profile.Hovering ? ELandingState.Air : ELandingState.Ground);

        agroAI.ResetForSpawn(transform.position);

        if (profile.Hovering)
            MeasureLeapHeight();

        // 서 있는 상태에서 시작한다 (공중에서 생성되면 바로 떨어지는 상태로 넘어가고, 착지하면 걷기 · 멈추기를 정한다)
        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        SetMoveState(EMoveState.Stopping);

        if (appearOnStart)
            Appear().Forget();
        else
            Awaken();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        HideHpBar();

        if (profile == null)
            return;

        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(ELandingState.Ground);
    }

    protected override void Update()
    {
        if (isDie || stats.Current.hp <= 0)
            return;

        base.Update();

        float dt = Time.deltaTime;
        agroAI.Tick(dt);
        UpdateHoveringLeap();
        patternBook.Tick(dt);
        TryStartPattern();
    }

    protected override void FixedTick()
    {
        if (profile == null)
            return;

        var target = Target;
        float centerOffset = centerPos.localPosition.y;
        agroAI.SenseTarget(centerOffset);

        if (agroAI.State == EAgroState.Agro)
        {
            for (int i = 0; i < patternBook.Count; i++)
                patternBook.SetInRange(i, MonsterSenses.InBox(transform.position, centerOffset, profile.AttackRanges[i], target));
        }

        ClampToMoveLimit();
    }

    #endregion

    #region 지면 (떠 있는 몬스터)

    protected override void CheckCollisions()
    {
        if (!IsHovering)
        {
            base.CheckCollisions();
            return;
        }

        // 떠 있는 몬스터는 벽만 본다. 에어본으로 떨어졌을 때만 착지를 본다.
        sensor.CheckWalls(platforms.IsRiding);
        sensor.CheckAirborneGround(platforms.IsIgnored);
        if (sensor.AirborneGrounded && normalState == ENormalState.Airborne && body.linearVelocityY < 0.01f)
            DownAndStand().Forget();
    }

    protected override void OnLeftGround()
    {
        if (IsHovering)
            return;

        SetLandingState(ELandingState.Air);
        if (normalState is ENormalState.Idle or ENormalState.Move)
            StateSetting(ENormalState.Jump, AnimNames.Jump, AnimNames.Jump);
    }

    protected override void LandingAction()
    {
        if (normalState != ENormalState.Jump)
            return;

        // 애니메이션과 이동 상태를 함께 맞춘다.
        // (애니메이션만 Idle 로 바꾸면 이동 상태가 Moving 으로 남아 Idle 모습으로 미끄러지며 쫓아온다)
        if (agroAI.IsAgro)
            IdleOrMove();
        else if (agroAI.PatrolMoving && stats.Current.moveSpeed != 0)
            Walk();
        else
            Stand();
    }

    // 발밑까지의 높이 = 떠오를 높이
    private void MeasureLeapHeight()
    {
        var hit = Physics2D.Raycast(transform.position, Vector2.down, LeapCheckDistance, groundAndPlatformMask);
        leapHeight = hit.collider ? transform.position.y - hit.point.y : DefaultLeapHeight;
    }

    // 원래 높이까지 떠오른다 (머리 위에 지형이 있으면 그 아래까지)
    protected virtual void HoveringLeap()
    {
        var hit = Physics2D.Raycast(transform.position, Vector2.up, leapHeight, groundMask);
        if (!hit.collider)
        {
            arriveHeight = transform.position.y + leapHeight;
        }
        else
        {
            arriveHeight = hit.point.y - physicsSize.y * 0.5f - physicsCollider.offset.y - LeapCeilingMargin;
            if (arriveHeight > agroAI.StartPosition.y)
                arriveHeight = agroAI.StartPosition.y;
        }

        StateSetting(ENormalState.Leap, MonsterAnim.Leap, MonsterAnim.Leap);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(ELandingState.Air);
    }

    private void UpdateHoveringLeap()
    {
        if (normalState != ENormalState.Leap)
            return;

        if (transform.position.y < arriveHeight)
        {
            body.linearVelocity = new Vector2(0, LeapSpeed);
            return;
        }

        transform.position = new Vector2(transform.position.x, arriveHeight);
        body.linearVelocity = Vector2.zero;
        RestoreGravity();
        IdleOrMove();

        // 순찰 범위를 지금 위치 기준으로
        agroAI.ResetPatrolRange(transform.position.x);

        patternBook.ResetAfterLeap(AfterLeapAttackDelay);
    }

    #endregion

    #region 상태

    // 몬스터는 애니메이션 id 별 이동 규칙이 없다. 상태를 바꾸면 수평으로 멈춘다.
    protected override void StateSetting(ENormalState changeState, string triggerName, string animId)
    {
        normalState = changeState;
        animator.SetTrigger(triggerName);
        StopVelocity_X();
    }

    // 원거리형은 첫 패턴 범위 안이면 서 있고, 근접형은 움직일 수 있으면 걷는다
    public void IdleOrMove()
    {
        if (ShouldStand)
            Stand();
        else
            Walk();
    }

    private bool ShouldStand => profile.StandMotion ? patternBook.InRange(0) : stats.Current.moveSpeed == 0;

    private void Walk()
    {
        StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);
        SetMoveState(EMoveState.Moving);
    }

    private void Stand()
    {
        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        SetMoveState(EMoveState.Stopping);
    }

    // 무력화 · 갑옷 파괴가 모두 풀리면 아머와 무력화 수치를 되돌린다
    protected override void StateCheck()
    {
        if (buffs.Has(EBuffType.ArmorBreak) || buffs.Has(EBuffType.Stagger))
            return;

        ResetBodyType();
        stats.Current.stagger = stats.Current.maxStagger;
        patternBook.ResetGlobal();

        if (isDie)
            return;

        // 무력화 게이지가 있는 보스는 다시 무력화될 수 있다
        if (HasStaggerGauge)
            immuneStagger = false;

        health.OnStaggerRestored();
    }

    protected override void StateRecovery()
    {
        bool stunned = buffs.Has(EBuffType.Stun);
        bool staggered = buffs.Has(EBuffType.Stagger);
        bool frozen = buffs.Has(EBuffType.Frozen);

        if (!stunned && !staggered && !frozen)
        {
            if (landingState == ELandingState.Air)
            {
                if (IsHovering)
                    IdleOrMove();
                else
                    StateSetting(ENormalState.Jump, AnimNames.Jump, AnimNames.Jump);
            }
            else
            {
                if (IsHovering)
                    HoveringLeap();
                else
                    IdleOrMove();
            }
        }
        else
        {
            if (stunned)
                StateSetting(ENormalState.Stun, AnimNames.Stun, AnimNames.Stun);
            if (staggered)
                StateSetting(ENormalState.Stagger, AnimNames.Stagger, AnimNames.Stagger);
            if (frozen)
                StateSetting(ENormalState.Frozen, AnimNames.Stun, AnimNames.Stun);
        }

        StandHitBox();
    }

    private bool HasStaggerGauge => stats.Current.bodyType is EBodyType.StrongArmor or EBodyType.HyperArmor
                                    || stats.Origin.bodyType is EBodyType.StrongArmor or EBodyType.HyperArmor;

    #endregion

    #region 등장

    // 깨어나기: 등장 연출 없이 바로 활동 (첫 패턴 쿨타임을 앞당기고 바로 순찰을 시작한다)
    public void Awaken()
    {
        action.Restart();
        agroAI.RestartPatrol();
        patternBook.ResetForAppear();
    }

    // 등장 연출: 세로로 늘어났다가 줄어들며 나타난다. 보스면 HUD 에 알린다.
    public async UniTaskVoid Appear()
    {
        var ct = action.Restart();
        if (await PlayAppear(ct))
            IdleOrMove();

        immortal = false;
        if (IsBoss)
            ShowBossHp();
        patternBook.ResetForAppear();
        AppearedHook(ct);
    }

    // 등장 연출. 끝까지 했으면 true. 보스는 저마다 다른 연출로 바꾼다.
    protected virtual async UniTask<bool> PlayAppear(CancellationToken ct)
    {
        if (IsDamagedState())
            normalState = ENormalState.Idle;

        StandHitBox();
        StateSetting(ENormalState.Appear, MonsterAnim.Appear, MonsterAnim.Appear);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(IsHovering ? ELandingState.Air : ELandingState.Ground);
        LookAtTarget();
        immortal = false;
        RestoreGravity();

        if (!await appearMotion.Play(ct))
            return false;

        if (profile.AppearEffect != null)
            SpawnEffect(profile.AppearEffect, transform);
        StateSetting(ENormalState.AppearEnd, MonsterAnim.AppearEnd, MonsterAnim.AppearEnd);
        return await Wait.Seconds(profile.AppearDelay, ct);
    }

    #endregion

    #region 이동 (순찰 · 추적 판단은 MonsterAgroAI)

    // 지금 플레이어 (파티의 현재 캐릭터)
    public Character Target
    {
        get
        {
            var current = party.Current;
            return current && current.gameObject.activeInHierarchy && !current.IsDie ? current : null;
        }
    }

    private bool CanAttackOrJump => normalState is ENormalState.Idle or ENormalState.Move;

    protected virtual void Move()
    {
        if (stats.Current.moveSpeed == 0 || moveState != EMoveState.Moving)
            return;

        if (!alwaysAgro)
            agroAI.TurnAtObstacles();

        body.linearVelocity = new Vector2(FacingDir * stats.Current.moveSpeed, body.linearVelocityY);
    }

    // dir 방향으로 이동 제한을 넘어섰는가
    protected bool BeyondMoveLimit(float dir)
    {
        if (!useMoveLimit)
            return false;
        return dir > 0 ? transform.position.x > limitRight : transform.position.x < limitLeft;
    }

    // traceLength 가 0 이면 돌아보지 않는다
    public override void LookAt(float xPos)
    {
        if (profile == null || profile.TraceLength <= 0)
            return;

        base.LookAt(xPos);
    }

    // 이동 제한 밖으로 나가지 않는다
    private void ClampToMoveLimit()
    {
        if (!useMoveLimit)
            return;

        float half = physicsSize.x * 0.5f;
        float left = limitLeft + half;
        float right = limitRight - half;

        var pos = transform.position;
        var velocity = body.linearVelocity;
        if (pos.x < left && velocity.x < 0)
            velocity.x = 0;
        else if (pos.x > right && velocity.x > 0)
            velocity.x = 0;
        body.linearVelocity = velocity;
    }

    public void SetMoveLimit(float left, float right)
    {
        limitLeft = left;
        limitRight = right;
        useMoveLimit = true;
    }

    #endregion

    #region 패턴

    private void TryStartPattern()
    {
        if (patternStarting || !CanAttackOrJump || !Target)
            return;

        int index = patternBook.Select();
        if (index < 0 || !agroAI.SeesTarget())
            return;

        RunPattern(index).Forget();
    }

    private async UniTaskVoid RunPattern(int index)
    {
        // 다른 동작이 끝난 그 프레임에 바로 시작하면 애니메이션이 튀므로 한 프레임 뒤에 시작한다
        patternStarting = true;
        var ct = action.Restart();
        bool waited = await Wait.NextFrame(ct);
        patternStarting = false;
        if (!waited)
            return;

        currentPattern = index;
        SetMoveState(EMoveState.Stopping);
        StateSetting(ENormalState.Attack, AttackTriggerPrefix + index, AttackTriggerPrefix + index);
        LookAtTarget();

        // 앞서 걸린 공격 트리거를 모두 지우고 이번 패턴 것만 건다
        foreach (int trigger in attackTriggers)
            animator.ResetTrigger(trigger);
        animator.ResetTrigger(MonsterAnim.Pattern);
        animator.SetTrigger(AttackTriggerPrefix + index);

        var pattern = index < patterns.Length ? patterns[index] : null;
        if (pattern == null)
        {
            Debug.LogWarning($"[Monster] {MonsterId}: {index}번 패턴이 없습니다.");
            FinishPattern(index);
            return;
        }

        if (await pattern.Run(this, ct))
        {
            FinishPattern(index);
            pattern.OnFinished(this);
        }
        else
        {
            pattern.OnCanceled(this);
        }
    }

    // 패턴을 끝까지 썼다: 그 패턴 쿨타임이 다시 돌고 이동을 재개한다
    private void FinishPattern(int index)
    {
        patternBook.Finish(index);
        currentPattern = -1;
        IdleOrMove();
    }

    #endregion

    #region 피격 · 사망

    public override void TakeDamage(int damage, bool isTrapAttack)
    {
        ShowHpBar();
        base.TakeDamage(damage, isTrapAttack);

        agroAI.OnDamaged();

        if (damage == 0)
            return;

        // 체력 구간에 따라 패턴 페이지가 넘어간다
        int hpPercent = stats.Origin.hp > 0 ? (int)((float)stats.Current.hp / stats.Origin.hp * 100) : 0;
        patternBook.UpdatePage(hpPercent);

        health.OnDamaged();
    }

    public override void TakeStagger(int stagger)
    {
        base.TakeStagger(stagger);
        if (immuneStagger)
            return;

        health.OnStaggerReduced();
    }

    // 떠 있는 일반 몬스터는 무력화되면 땅으로 떨어진다
    public override void Stagger()
    {
        if (!IsHovering)
        {
            base.Stagger();
            health.OnStaggered();
            return;
        }

        AddDeBuff(EBuffType.Stagger, stats.Current.staggerTime, 0);
        SetMoveState(EMoveState.Stopping);
        CancelMotion();
        action.Restart();

        if (stats.Current.bodyType == EBodyType.Normal)
            Airborne(0, StaggerAirborneY, false);

        immuneStagger = true;
        health.OnStaggered();
    }

    public override void Die()
    {
        // 화상 틱 등으로 여러 번 불릴 수 있다. 처음 한 번만 처리한다.
        if (isDie)
            return;

        base.Die();
        HideHpBar();
        OnDeath();
    }

    // 죽은 뒤 연출. 일반 몬스터는 바로 알리고 폭발한다. 보스는 저마다의 사망 연출 중에 ReportDeath 를 부른다.
    protected virtual void OnDeath()
    {
        ReportDeath();
        if (explodeOnDeath)
            DieExplosion();
    }

    // 죽음을 알린다 (골드 · 아레나 등). 여러 번 불려도 한 번만 알린다.
    protected void ReportDeath()
    {
        if (deathReported)
            return;

        deathReported = true;
        monsterChannel.RaiseDied(this, profile.Gold, centerPos.position);
        DeathReportedHook(profile.Gold, centerPos.position);
    }

    // 방 · 연출 기능 훅 (Monster.Production.cs)
    partial void AppearedHook(CancellationToken ct);
    partial void DeathReportedHook(int gold, Vector2 position);

    // 발밑 바닥 높이 (없으면 from.y)
    protected float GroundYBelow(Vector2 from)
    {
        var hit = Physics2D.Raycast(from + Vector2.up * 0.5f, Vector2.down, 50f, groundAndPlatformMask);
        return hit.collider ? hit.point.y : from.y;
    }

    // 보스 사망 연출: 몸 곳곳이 터지며 화면이 흔들린다
    protected async UniTask<bool> DyingBursts(int count, float interval, CancellationToken ct)
    {
        for (int i = 0; i < count; i++)
        {
            if (profile.DyingMiniEffect != null)
                SpawnHitEffect(profile.DyingMiniEffect, 1.0f, 1.5f);
            shaker.Shake(0.1f, 0.1f, 0.1f);
            if (!await Wait.Seconds(interval, ct))
                return false;
        }
        return true;
    }

    // 폭발 이펙트를 남기고 사라진다
    public virtual void DieExplosion()
    {
        SpawnEffect(profile.Id + DieSuffix, diePos);
        gameObject.SetActive(false);
    }

    // 일반 몬스터는 머리 위 체력바, 보스는 HUD 보스 체력
    private void ShowHpBar()
    {
        if (IsBoss)
            ShowBossHp();
        else
            health.ShowBar();
    }

    private void ShowBossHp()
    {
        if (health.BossShown || isDie)
            return;

        // 무력화 게이지가 있는 보스는 HUD 에 나타날 때부터 무력화될 수 있다
        if (HasStaggerGauge)
            immuneStagger = false;
        health.ShowBoss(DisplayName);
    }

    private void HideHpBar() => health.Hide();

    #endregion

    #region 외부 제어

    public void SetSortingGroup(int order)
    {
        if (!sortingGroup)
            sortingGroup = gameObject.AddComponent<SortingGroup>();
        sortingGroup.sortingOrder = order;
    }

    #endregion

    #region IMonsterAgroOwner

    float IMonsterAgroOwner.MoveSpeed => stats.Current.moveSpeed;
    bool IMonsterAgroOwner.ShouldStand => ShouldStand;
    Vector2 IMonsterAgroOwner.CenterPosition => centerPos.position;
    void IMonsterAgroOwner.Walk() => Walk();
    void IMonsterAgroOwner.Stand() => Stand();
    void IMonsterAgroOwner.Move() => Move();
    bool IMonsterAgroOwner.BeyondMoveLimit(float dir) => BeyondMoveLimit(dir);
    void IMonsterAgroOwner.OnAgroLost() => HideHpBar();

    #endregion

    #region IMonsterPatternHost

    string IMonsterPatternHost.Id => profile.Id;
    Transform IMonsterPatternHost.Transform => transform;
    Rigidbody2D IMonsterPatternHost.Body => body;
    Transform IMonsterPatternHost.CenterPos => centerPos;
    CharacterStats IMonsterPatternHost.Stats => stats;
    int IMonsterPatternHost.FacingDir => FacingDir;
    float IMonsterPatternHost.BaseGravity => defaultGravity;
    bool IMonsterPatternHost.GroundDetected => sensor.Grounded;
    CancellationToken IMonsterPatternHost.LifetimeToken => LifetimeToken;
    Character IMonsterPatternHost.Target => Target;
    bool IMonsterPatternHost.InPatternRange(int index) => patternBook.InRange(index);

    public void LookAtTarget()
    {
        var target = Target;
        if (target)
            LookAt(target.transform.position.x);
    }

    void IMonsterPatternHost.LookAt(float x) => LookAt(x);
    void IMonsterPatternHost.SetTrigger(string trigger) => animator.SetTrigger(trigger);
    void IMonsterPatternHost.SetBodyType(EBodyType bodyType) => SetBodyType(bodyType);
    void IMonsterPatternHost.ResetBodyType() => ResetBodyType();
    void IMonsterPatternHost.SetGravity(float value) => SetGravity(value);
    void IMonsterPatternHost.RestoreGravity() => RestoreGravity();
    void IMonsterPatternHost.SetInAir(bool inAir) => SetLandingState(inAir ? ELandingState.Air : ELandingState.Ground);
    void IMonsterPatternHost.HoverLeap() => HoveringLeap();

    GameObject IMonsterPatternHost.SpawnAttack(string id, Transform at, int zAngle, int missileDir) => SpawnAttack(id, at, zAngle, missileDir);
    GameObject IMonsterPatternHost.SpawnAttack(string id, Vector2 position, int zAngle, int missileDir) => SpawnAttack(id, position, zAngle, missileDir);
    GameObject IMonsterPatternHost.ThrowAttack(string id, Transform at, Vector2 target) => ThrowAttack(id, at, target);
    GameObject IMonsterPatternHost.SpawnEffect(string id, Transform at, int zAngle) => SpawnEffect(id, at, zAngle);
    GameObject IMonsterPatternHost.SpawnEffect(string id, Vector2 position, int zAngle) => SpawnEffect(id, position, zAngle);
    void IMonsterPatternHost.PlaySound(string soundId) => PlaySound(soundId);

    UniTask<bool> IMonsterPatternHost.WaitAttack(float seconds, CancellationToken ct, bool lookAtTarget) => WaitAttack(seconds, ct, lookAtTarget);

    UniTask<bool> IMonsterPatternHost.ChargeForward(float basicSpeed, float limitMag, float length, float accelPercent, CancellationToken ct)
        => ChargeAhead(basicSpeed, limitMag, length, accelPercent, ct);

    // 보는 방향으로 length 만큼 돌진
    protected UniTask<bool> ChargeAhead(float basicSpeed, float limitMag, float length, float accelPercent, CancellationToken ct)
    {
        chargeTarget = new Vector2(transform.position.x + FacingDir * length, transform.position.y);
        return Charge(basicSpeed, limitMag, length, accelPercent, ct);
    }

    // 플레이어 발 · 중심 위치 (없으면 자기 위치)
    protected Vector2 TargetPosition => Target ? (Vector2)Target.transform.position : (Vector2)transform.position;
    protected Vector2 TargetCenter => Target ? (Vector2)Target.CenterPos.position : (Vector2)centerPos.position;

    // 공격 속도가 적용된 대기. lookAtTarget 이면 기다리는 동안 플레이어를 바라본다.
    protected async UniTask<bool> WaitAttack(float seconds, CancellationToken ct, bool lookAtTarget = false)
    {
        float elapsed = 0;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime * stats.Current.attackSpeed;
            if (lookAtTarget)
                LookAtTarget();

            if (!await Wait.NextFrame(ct))
                return false;
        }
        return true;
    }

    #endregion

    #region 기즈모

    protected override void OnDrawGizmos()
    {
        if (isDie)
            return;

        base.OnDrawGizmos();
        if (profile == null)
            return;

        Vector2 pos = transform.position;
        float centerOffset = centerPos ? centerPos.localPosition.y : 0f;

        if (profile.AgroRange != Vector2.zero)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireCube(new Vector2(pos.x, pos.y + centerOffset), profile.AgroRange * 2);
        }

        Color[] colors = { Color.red, new Color(1f, 0.5f, 0f), Color.yellow, Color.green, Color.cyan };
        for (int i = 0; i < profile.AttackRanges.Count; i++)
        {
            Gizmos.color = colors[Mathf.Min(i, colors.Length - 1)];
            Gizmos.DrawWireCube(new Vector2(pos.x, pos.y + centerOffset), profile.AttackRanges[i] * 2);
        }
    }

    #endregion
}
