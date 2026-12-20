// 플레이어 공통 (광전사 · 거너 · 파이터)
// 입력 처리, 이동 · 점프 · 대시 · 포션, 평타와 스킬 시전 흐름, 패시브.
// 캐릭터마다 다른 것은 평타(IPlayerAttackSet)와 스킬(PlayerSkill)로 파생 클래스가 넘긴다.
//
// 방 · 연출 · HUD 기능은 Player.World.cs (방 · 연출) 와 Player.Hud.cs (대시 HUD · 첫 피격 가이드) 에 있다. 여기의 훅은 그 파일들이 구현한다.

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public class PlayerStat
{
    public string passive;
    public float jumpHeight;
}

public abstract partial class Player : Character, IPassiveHost, IPlayerAttackHost
{
    // 재사용 대기
    private const float GlobalCoolTime = 0.02f;
    private const float DashDelayTime = 0.1f;        // 피격 직후 대시까지
    private const float SkillGlobalCoolTime = 0.02f;

    // 점프
    private const float JumpVelocity = 17.5f;
    private const float JumpRiseTime = 0.125f;
    private const float JumpCutVelocity = 6.0f;
    private const float CoyoteTime = 0.10f;
    private const float JumpBufferTime = 0.12f;
    private const float DoubleJumpHeightRatio = 0.5f;
    private const float DownJumpDepth = 0.64f;
    private const float LeapEndVelocity = 3.0f;

    // 대시
    private const float DashSpeed = 20f;
    private const float DashLength = 4.0f;
    protected const float DashEffectOffset = 1.5f;
    private const float DashEffectClearDelay = 0.3f;

    // 포션
    private const float PotionDrinkDelay = 0.6f;
    private const float PotionAfterDelay = 0.2f;

    private const string JumpSound = "Jump1";
    private const string DownJumpSound = "Jump2";
    private const string DamagedSound = "Player_Damaged1";
    private const string ChangeWaitSound = "Upgrade";
    private const string DashSuffix = "_Dash";
    private const string DashEffectSuffix = "_DashEffect";
    private const string DieSuffix = "_Die";
    public const string PotionSkillId = "PotionDrink";
    public const string ChangeSkillId = "ChangeCharacter";

    [Header("새 게임에서 처음 가진 스킬 (슬롯은 배운 순서대로 채워진다)")]
    [FormerlySerializedAs("skillSlots")]
    [SerializeField] private string[] startSkills = new string[1];
    [SerializeField] private int potionCount;
    [SerializeField] private bool canDoubleJump;

    [Header("플레이어 상태 (확인용)")]
    [SerializeField] protected PlayerStat playerStat = new PlayerStat();
    [SerializeField] protected PlayerSkillBook skillBook = new PlayerSkillBook();
    [SerializeField] private PlayerResource resource = new PlayerResource();
    [SerializeField] private bool canAttack;
    [SerializeField] private bool didJumpAttack;
    [SerializeField] private bool canFlip;
    [SerializeField] private bool canMove;
    [SerializeField] private float moveRatio;

    private PlayerInputReader input;
    private IKeyBindingService keyBindings;
    private readonly PlayerActionRules actionRules = new PlayerActionRules();
    private IPlayerAttackSet attackSet;
    private readonly Dictionary<string, PlayerSkill> skillById = new Dictionary<string, PlayerSkill>();
    private PlayerPassiveBase passive;
    private ISkillAttributeQuery attributes;
    private ISkillProgression progression;
    private IRelicInventory relics;
    private IGameFlow flow;
    private Equipment equipment;
    private PlayerWeaponSkin weaponSkin;
    private WeaponSpriteSync weaponSync;

    private readonly Countdown globalCool = new Countdown(GlobalCoolTime);
    private readonly Countdown dashDelay = new Countdown(DashDelayTime);
    private readonly Countdown skillCool = new Countdown(SkillGlobalCoolTime);

    private float coyoteTimer;
    private float jumpBufferTimer;
    private bool hasAirJumped;
    private AttackBuffer attackBuffer;
    private CharacterSwap swap;

    // 스킬 루틴의 세대 번호. 스킬을 새로 시작할 때만 오른다.
    // 스킬이 다른 스킬로 끊기면 이전 루틴은 복구(아머·시전속도)를 하지 않고 물러나야 한다.
    // 피격으로 끊긴 경우는 번호가 그대로라 이전 루틴이 정상적으로 복구한다.
    private int skillRunId;

    private int wallBodyMask;
    private int chargeBlockMask;
    private float wallBodyRayDistance;

    public override Faction Faction => Faction.Player;

    // 입력을 받을지(ControlEnabled) · 전투 중인지(InGame) 는 Player.World.cs 에 있다
    // 교체할 동료가 있는지 (파티 시스템이 설정)
    public bool CanSwitchCharacter { get; set; }
    // 날개 신발 등으로 2단 점프 가능
    public bool CanDoubleJump { get => canDoubleJump; set => canDoubleJump = value; }

    public PlayerStat PlayerStat => playerStat;
    public PlayerSkillBook SkillBook => skillBook;
    public PlayerResource Resource => resource;
    public Equipment Equipment => equipment;
    public string PlayerId => CharacterId;                 // Player.json 의 id (Berserker, Gunner, Fighter)
    public string DashSkillId => CharacterId + DashSuffix;
    public IReadOnlyList<string> SkillSlots => progression.GetSlots(CharacterId);  // 스킬 1~4 키에 장착된 스킬 id (빈 칸은 빈 문자열)
    public int PotionCount => potionCount;
    public bool IsMovingInput => input.IsMoving;

    public event Action ResourceChanged
    {
        add => resource.Changed += value;
        remove => resource.Changed -= value;
    }
    public event Action PotionCountChanged;
    public event Action<bool> ChangeWaitingChanged // 교체 대기 표시 (UI)
    {
        add => Swap.WaitingChanged += value;
        remove => Swap.WaitingChanged -= value;
    }
    public event Action ChangeCharacterRequested    // 교체 조건이 갖춰졌을 때 (파티 시스템이 처리)
    {
        add => Swap.Requested += value;
        remove => Swap.Requested -= value;
    }

    // Player.json 의 id
    protected abstract string CharacterId { get; }
    protected abstract IPlayerAttackSet CreateAttackSet();
    protected abstract IEnumerable<PlayerSkill> CreateSkills(SkillServices services);

    // 파티가 Awake 보다 먼저 구독할 수 있도록 처음 쓸 때 만든다
    private CharacterSwap Swap
    {
        get
        {
            if (swap == null)
            {
                swap = new CharacterSwap(() => normalState);
                swap.WaitingChanged += waiting =>
                {
                    if (waiting)
                        PlaySound(ChangeWaitSound);
                };
            }
            return swap;
        }
    }

    #region 방 · 연출 · HUD 기능 훅 (Player.World.cs · Player.Hud.cs)

    partial void AfterTakeDamageHook();
    partial void AfterHealHook();
    partial void OnHitReactionHook();
    partial void OnRecoveredHook();
    partial void OnDashStartHook();
    partial void OnDieHook();
    partial void ReceiveChangeDataHook(Player previous);

    #endregion

    #region 생명주기

    protected override void Awake()
    {
        base.Awake();

        attributes = Services.Get<ISkillAttributeQuery>();
        progression = Services.Get<ISkillProgression>();
        relics = Services.Get<IRelicInventory>();
        flow = Services.Get<IGameFlow>();
        keyBindings = Services.Get<IKeyBindingService>();
        input = new PlayerInputReader(keyBindings.Actions);
        attackBuffer = new AttackBuffer(() => input.AttackPressed, () => stats.Current.attackSpeed);

        if (!TryGetComponent(out PlayerInteractionSensor interaction))
            interaction = gameObject.AddComponent<PlayerInteractionSensor>();
        interaction.Init(this);

        // 플레이어는 벽 판정 몬스터도 벽으로 본다
        wallBodyMask = GameLayers.Mask(GameLayers.WallBody);
        sensor.SetWallMask(GameLayers.Mask(GameLayers.Ground, GameLayers.WallBody));
        chargeBlockMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Monster);
        wallBodyRayDistance = physicsSize.y * 0.5f + 0.05f;

        attackSet = CreateAttackSet();
        foreach (var skill in CreateSkills(new SkillServices(attributes, flow, sound, keyBindings)))
            skillById[skill.Id] = skill;

        // 세이브에 기록이 없으면 프리팹에 장착된 스킬과 대시로 시작한다
        progression.RegisterDefaults(CharacterId, DefaultSkills());
        progression.Changed += RefreshAttributes;

        // 장착한 유물의 능력치
        relics.RegisterDefaults(CharacterId);
        stats.EquipSource = new RelicEquipStats(CharacterId, relics, Services.Get<RelicCatalog>());
        relics.Changed += RefreshEquipStats;

        // 장비 (무기). 장착한 무기에 맞춰 무기 스킨을 입힌다.
        equipment = Services.Get<IEquipmentInventory>().Get(CharacterId);
        weaponSync = GetComponentInChildren<WeaponSpriteSync>(true);
        weaponSkin = new PlayerWeaponSkin(CharacterId, equipment, weaponSync, Services.Get<WeaponSkinCatalog>());

        InitFromTable();
    }

    protected virtual void OnDestroy()
    {
        progression.Changed -= RefreshAttributes;
        relics.Changed -= RefreshEquipStats;
        weaponSkin?.Dispose();
    }

    // 유물을 바꿔 끼웠을 때
    private void RefreshEquipStats()
    {
        stats.Recalculate(buffs.Buffs);
    }

    private IEnumerable<string> DefaultSkills()
    {
        yield return DashSkillId;
        foreach (string skillId in startSkills)
            yield return skillId;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        input.Enable();
        input.SyncHeldDirection();
        StateSetting(ENormalState.Normal, AnimNames.Idle, AnimNames.Idle);
        canAttack = true;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        // 입력 맵은 파티가 함께 쓰므로 끄지 않는다.
        // 교체 중에 맵을 껐다 켜면 누르고 있던 키가 '안 눌림'으로 바뀌어 새 캐릭터가 움직이지 못한다.
        input.StopMove();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && input != null)
            input.StopMove();
    }

    protected override void Update()
    {
        HandleInput();

        base.Update();
        UpdateFlip();

        float dt = Time.deltaTime;
        globalCool.Tick(dt);
        dashDelay.Tick(dt);
        Swap.Tick(dt);
        skillCool.Tick(dt);
        skillBook.Tick(dt);

        UpdateJumpAssist();
    }

    protected override void FixedTick()
    {
        UpdateJumpDown();

        if (!ControlEnabled)
            return;

        if (input.IsLeftMove)
            Move(Vector2.left);
        else if (input.IsRightMove)
            Move(Vector2.right);
    }

    // 테이블 값으로 스탯 · 스킬 · 행동 규칙 · 패시브를 세팅한다
    private void InitFromTable()
    {
        var data = tables.GetPlayer(CharacterId);
        if (data == null)
        {
            Debug.LogError($"[Player] Player.json 에 {CharacterId} 가 없습니다.");
            return;
        }

        stats.Init(new BasicStat
        {
            id = data.id,
            bodyType = TableParse.Enum<EBodyType>(data.bodyType),
            hp = data.hp,
            maxHp = data.hp,
            power = data.power,
            defence = data.defence,
            moveSpeed = data.moveSpeed,
            attackSpeed = data.attackSpeed,
            criticalChance = data.criticalChance,
            criticalDamage = data.criticalDamage,
            weight = data.weight,
            stagger = data.stagger,
            staggerTime = data.staggerTime,
        });

        playerStat = new PlayerStat
        {
            passive = data.passive,
            jumpHeight = data.jumpHeight,
        };
        resource.Init(data.resource);

        skillBook.Init(tables.Skills, CharacterId);
        skillBook.ApplyAttributes(attributes);
        skillBook.Get(PotionSkillId)?.cooldown.SetMaxStack(potionCount);

        actionRules.Init(tables.Animations, CharacterId);
        actionRules.ApplyAttributes(attributes);

        passive = PassiveRegistry.Get(playerStat.passive);
        passive?.OnEquip(this);

        stats.Recalculate(buffs.Buffs);
        // 캐릭터에 따라 애니메이터에 없는 파라미터다 (거너 · 파이터)
        if (HasAnimatorParameter(AnimNames.IgnoreTime))
            animator.SetFloat(AnimNames.IgnoreTime, 1f);
    }

    private bool HasAnimatorParameter(int hash)
    {
        foreach (var parameter in animator.parameters)
        {
            if (parameter.nameHash == hash)
                return true;
        }
        return false;
    }

    // 특성이 바뀌었을 때 다시 반영한다
    public void RefreshAttributes()
    {
        skillBook.ApplyAttributes(attributes);
        actionRules.ApplyAttributes(attributes);
    }

    public void SetPotionCount(int count)
    {
        potionCount = count;
        skillBook.Get(PotionSkillId)?.cooldown.SetMaxStack(count);
        PotionCountChanged?.Invoke();
    }

    #endregion

    #region 입력

    private void HandleInput()
    {
        // 팝업(일시정지 · 캐릭터 창)이 시간을 멈춘 동안에는 조작하지 않는다
        if (!InGame || flow.IsTimeStopped)
            return;

        bool released = input.UpdateDirection(ControlEnabled);
        if (released && moveState == EMoveState.Moving)
            StopVelocity_X();

        if (!ControlEnabled)
            return;

        if (input.AttackPressed)
            Attack().Forget();

        if (input.JumpPressed)
        {
            if (input.DownHeld)
                DownJump().Forget();
            else
                RequestJump();
        }

        if (input.ChangeCharacterPressed && CanSwitchCharacter)
            ChangeCharacter();

        if (input.PotionPressed)
            PotionDrink().Forget();

        if (input.DashPressed)
            CastSkill($"{CharacterId}{DashSuffix}", true).Forget();

        var slots = SkillSlots;
        for (int i = 0; i < input.SkillSlotCount && i < slots.Count; i++)
        {
            if (input.SkillPressed(i) && !string.IsNullOrEmpty(slots[i]))
                CastSkill(slots[i], false).Forget();
        }

        if (!input.IsMoving)
            Stop();

        if (input.IsLeftMove)
            MoveSetting(Vector2.left);
        else if (input.IsRightMove)
            MoveSetting(Vector2.right);
    }

    private int SlotOf(string skillId)
    {
        var slots = SkillSlots;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == skillId)
                return i;
        }
        return -1;
    }

    #endregion

    #region 상태

    protected override void StateSetting(ENormalState changeState, string triggerName, string animId)
    {
        animator.ResetTrigger(AnimNames.ComboAttack);
        animator.ResetTrigger(AnimNames.Airborne);
        animator.ResetTrigger(AnimNames.Down);
        animator.ResetTrigger(AnimNames.JumpDown);

        // Normal 은 지상이면 Idle/Move, 공중이면 Jump(JumpDown) 로 풀린다
        string groundAnim = input != null && input.IsMoving ? AnimNames.Move : AnimNames.Idle;
        bool onGround = landingState == ELandingState.Ground;

        if (changeState == ENormalState.Normal)
            normalState = onGround ? (groundAnim == AnimNames.Move ? ENormalState.Move : ENormalState.Idle) : ENormalState.Jump;
        else
            normalState = changeState;

        if (triggerName == AnimNames.Normal)
            triggerName = onGround ? groundAnim : AnimNames.JumpDown;
        animator.SetTrigger(triggerName);

        if (animId == AnimNames.Normal)
            animId = onGround ? groundAnim : AnimNames.JumpDown;

        var rule = actionRules.Get(animId);
        // 점프 공격 직후의 낙하는 방향을 바꾸지 못한다
        if (animId == AnimNames.JumpDown && didJumpAttack)
        {
            canFlip = false;
            didJumpAttack = false;
        }
        else
        {
            canFlip = rule.canFlip;
        }
        canMove = rule.canMove;
        moveRatio = rule.moveRatio;
    }

    protected override void StateCheck()
    {
        if (buffs.Has(EBuffType.Stun))
            stats.ResetBodyType();
    }

    protected override void StateRecovery()
    {
        bool stunned = buffs.Has(EBuffType.Stun);
        bool frozen = buffs.Has(EBuffType.Frozen);
        bool staggered = buffs.Has(EBuffType.Stagger);

        if (!stunned && !frozen && !staggered)
        {
            OnRecoveredHook();
            StateSetting(ENormalState.Normal, AnimNames.Normal, AnimNames.Normal);
        }
        else
        {
            if (stunned)
                StateSetting(ENormalState.Stun, AnimNames.Stun, AnimNames.Stun);
            if (frozen)
                StateSetting(ENormalState.Frozen, AnimNames.Stun, AnimNames.Stun);
        }

        StandHitBox();
    }

    // 이동 입력 방향으로 돌아본다
    protected void MotionFlip()
    {
        if (FacingDir > 0 && input.IsLeftMove)
            Flip(-1);
        else if (FacingDir < 0 && input.IsRightMove)
            Flip(1);
    }

    private void UpdateFlip()
    {
        if (ControlEnabled && canFlip)
            MotionFlip();
    }

    // 점프 애니메이션 중 내려가기 시작하면 낙하 애니메이션으로
    private void UpdateJumpDown()
    {
        if (body.linearVelocityY < 0.01f && animator.GetCurrentAnimatorStateInfo(0).IsName(AnimNames.Jump))
            StateSetting(ENormalState.Jump, AnimNames.JumpDown, AnimNames.JumpDown);
    }

    protected override void CheckCollisions()
    {
        base.CheckCollisions();
        CheckWallBodyBelow();
    }

    // 공중에서 벽 판정 몬스터 위로 떨어지면 몬스터 앞이나 뒤로 밀어낸다 (올라타지 못하게)
    private void CheckWallBodyBelow()
    {
        if (body.linearVelocityY > 0.01f)
            return;

        Vector2 center = physicCenterPos.position;
        float foot = sensor.FootOffset;
        Character wallMonster = null;
        foreach (float x in new[] { -foot, 0f, foot })
        {
            var hit = Physics2D.Raycast(center + new Vector2(x, 0), Vector2.down, wallBodyRayDistance, wallBodyMask);
            if (!hit.collider)
                continue;

            var found = hit.collider.GetComponentInParent<Character>();
            if (found)
                wallMonster = found;
        }

        if (!wallMonster || landingState != ELandingState.Air || normalState == ENormalState.Dash)
            return;

        // 몬스터가 보는 쪽이 앞. 내가 몬스터보다 그쪽에 있으면 앞으로, 아니면 뒤로
        bool onRight = transform.position.x > wallMonster.transform.position.x;
        bool toFront = wallMonster.FacingDir > 0 ? onRight : !onRight;
        float x2 = toFront ? wallMonster.ColFront() : wallMonster.ColBehind();
        transform.position = new Vector2(x2, transform.position.y - 0.1f);
    }

    #endregion

    #region 이동

    public void MoveSetting(Vector2 dir)
    {
        if (!canMove)
            return;

        if (dir.x != 0f && normalState == ENormalState.Idle && landingState == ELandingState.Ground)
            StateSetting(ENormalState.Move, AnimNames.Move, AnimNames.Move);

        if (moveState == EMoveState.Stopping && Mathf.Abs(dir.x) > 0f)
            SetMoveState(EMoveState.Moving);
    }

    public void Move(Vector2 dir)
    {
        if (!canMove)
            return;

        float speedX = dir.x * stats.Current.moveSpeed * (moveRatio * 0.01f);

        var moving = platforms.CurrentMoving;
        bool onMovingPlatform = landingState == ELandingState.Ground && moving != null;
        float platformX = onMovingPlatform ? moving.Velocity.x : 0f;

        if (speedX < 0 && sensor.WallLeft)
            speedX = 0;
        if (speedX > 0 && sensor.WallRight)
            speedX = 0;

        // 발판 위에서는 수직 속도를 발판에 맞춘다 (누적·튕김 방지)
        float y = onMovingPlatform ? moving.Velocity.y : body.linearVelocityY;
        body.linearVelocity = new Vector2(speedX + platformX, y);
    }

    // 점프 입력은 버퍼에만 넣고, 실제 점프는 UpdateJumpAssist 가 조건을 보고 한다
    public void RequestJump()
    {
        jumpBufferTimer = JumpBufferTime;
    }

    // 코요테 타임 + 점프 버퍼 + 2단 점프
    private void UpdateJumpAssist()
    {
        if (landingState == ELandingState.Ground)
        {
            coyoteTimer = CoyoteTime;
            hasAirJumped = false;
        }
        else
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.deltaTime);
        }

        jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);

        if (jumpBufferTimer <= 0f || platforms.DownJumping || IsDamagedState())
            return;

        // 절벽에서 걸어 떨어진 직후(코요테)에도 점프를 허용한다
        if (coyoteTimer > 0f && normalState is ENormalState.Idle or ENormalState.Move or ENormalState.Attack or ENormalState.Jump)
        {
            JumpMotion(1f).Forget();
        }
        else if (canDoubleJump && coyoteTimer <= 0f && landingState == ELandingState.Air && !hasAirJumped
                 && body.linearVelocityY < 0.01f && normalState == ENormalState.Jump)
        {
            // 높이는 속도의 제곱에 비례하므로 속도·상승 시간을 √비율로 줄이면 궤적 모양은 같고 높이만 줄어든다
            hasAirJumped = true;
            JumpMotion(Mathf.Sqrt(DoubleJumpHeightRatio)).Forget();
        }
    }

    // scale: 점프 속도·상승 시간 배율 (1 = 기본 점프)
    private async UniTaskVoid JumpMotion(float scale)
    {
        PlaySound(JumpSound, 2.0f);
        jumpAttackCount = 0;
        CancelMotion();
        StateSetting(ENormalState.Jump, AnimNames.Jump, AnimNames.Jump);
        SetLandingState(ELandingState.Air);

        body.linearVelocityY = JumpVelocity * scale;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;

        var ct = jump.Restart();
        float timer = 0f;
        float riseTime = JumpRiseTime * scale;
        while (timer < riseTime)
        {
            timer += Time.fixedDeltaTime;
            if (!await Wait.NextFixed(ct))
                return;
        }

        if (body.linearVelocityY > 0)
            body.linearVelocityY = JumpCutVelocity * scale;
    }

    // 발판 위에서 아래로 내려가기
    public async UniTaskVoid DownJump()
    {
        if (!globalCool.Ready)
            return;

        if (normalState is not (ENormalState.Idle or ENormalState.Move) || platforms.DownJumping
            || !platforms.IsOnPlatform || IsDamagedState())
            return;

        PlaySound(DownJumpSound, 2.0f);
        CancelMotion();

        globalCool.Restart();
        platforms.DownJumping = true;
        platforms.Ignore(platforms.LastStand, true);
        RestoreGravity();

        StateSetting(ENormalState.Jump, AnimNames.Jump, AnimNames.Jump);
        SetLandingState(ELandingState.Air);

        var ct = jump.Restart();
        float stopHeight = platforms.LastStand.height - DownJumpDepth;
        while (transform.position.y >= stopHeight)
        {
            if (!await Wait.NextFixed(ct))
                return;
        }

        platforms.DownJumping = false;
    }

    // 도약: height 만큼 올라간 뒤 멈춘다 (스킬용)
    protected async UniTaskVoid Leap(float xVelocity, float yVelocity, float height, CancellationToken ct)
    {
        if (landingState == ELandingState.Ground)
            jumpAttackCount = 0;

        SetLandingState(ELandingState.Air);
        float startY = transform.position.y;
        body.linearVelocity = new Vector2(xVelocity == 0 ? body.linearVelocityX : xVelocity, yVelocity);

        while (transform.position.y < startY + height)
        {
            if (!await Wait.NextFrame(ct))
                return;
        }

        transform.position = new Vector2(transform.position.x, startY + height);
        body.linearVelocityY = LeapEndVelocity;
    }

    // 대시: 지형을 무시하고 앞으로 돌진. 도중에는 회피 상태.
    private async UniTask<bool> Dash(CancellationToken ct)
    {
        jump.Cancel();
        StateSetting(ENormalState.Dash, AnimNames.Dash, AnimNames.Dash);
        dodge = true;
        StandHitBox();
        SetGravity(0);
        body.linearVelocity = Vector2.zero;
        OnDashStartHook();

        chargeTarget = new Vector2(transform.position.x + FacingDir * DashLength, transform.position.y);

        // 트레일 이펙트는 뒤쪽에서 따라온다
        var dashEffect = SpawnEffect($"{CharacterId}{DashEffectSuffix}", transform);
        Trace trace = null;
        DashAfterImage afterImage = null;
        if (dashEffect)
        {
            dashEffect.transform.position += new Vector3(-FacingDir * DashEffectOffset, 0, 0);
            trace = dashEffect.GetComponent<Trace>();
            if (trace)
                trace.enabled = true;

            // 몸·무기의 현재 프레임을 잔상으로 찍는다
            afterImage = dashEffect.GetComponent<DashAfterImage>();
            if (afterImage && weaponSync)
                afterImage.Begin(weaponSync.BodyRenderer, weaponSync.WeaponRenderer);
        }

        OnDashStart();
        // 땅에서 쓰면 경사를 타고, 공중에서 쓰면 직선으로 간다
        bool finished = await Charge(DashSpeed, 0.5f, DashLength, 0.5f, ct, followGround: true);

        if (trace)
            trace.enabled = false;
        if (afterImage)
            afterImage.End();
        OnDashEnd();

        ClearNormalObjects(DashEffectClearDelay);
        dodge = false;
        return finished;
    }

    // 캐릭터별 대시 추가 연출 (파이터의 번개 잔상 등)
    protected virtual void OnDashStart() { }
    protected virtual void OnDashEnd() { }

    #endregion

    #region 평타 · 스킬

    // 평타. 지상이면 콤보, 공중이면 점프 공격. 후딜 중 입력이 있으면 다음 타로 잇는다.
    public async UniTaskVoid Attack()
    {
        if (normalState is ENormalState.Skill or ENormalState.Potion || IsDamagedState() || platforms.DownJumping)
            return;
        if (normalState is ENormalState.Attack or ENormalState.JumpAttack && !canAttack)
            return;

        // 대시를 공격으로 끊을 때 발밑 판정을 먼저 갱신해야 공중 공격이 잘못 나가지 않는다
        if (normalState == ENormalState.Dash)
            DashEndLandingCheck();

        canAttack = false;
        globalCool.Restart();

        bool finished;
        if (landingState == ELandingState.Ground)
        {
            CancelMotion(true, true, false);
            finished = await attackSet.GroundAttack(this, action.Restart());
        }
        else
        {
            CancelMotion(false, false);
            finished = await attackSet.JumpAttack(this, action.Restart());
        }

        if (!finished)
        {
            // 스킬로 끊긴 경우, 스킬이 설정한 바디타입(반격 등)을 덮어쓰지 않는다
            if (normalState != ENormalState.Skill)
                ResetBodyType();
            return;
        }

        if (attackBuffer.Buffered)
        {
            Attack().Forget();
        }
        else
        {
            StateSetting(ENormalState.Normal, AnimNames.Normal, AnimNames.Normal);
            landingAttackCount = 0;
        }
        ResetBodyType();
    }

    // 교체되어 들어올 때의 공격
    public async UniTaskVoid ChangeAttack()
    {
        CancelMotion();
        globalCool.Restart();

        bool finished = await attackSet.ChangeAttack(this, action.Restart());
        if (normalState != ENormalState.Skill)
            ResetBodyType();
        if (!finished)
            return;

        StateSetting(ENormalState.Normal, AnimNames.Normal, AnimNames.Normal);
    }

    // 스킬 시전 가능한가
    protected bool IsCanSkill(string skillId)
    {
        var skill = skillBook.Get(skillId);
        if (skill == null || !skill.cooldown.IsReady)
            return false;

        if (skill.type == SkillTypes.Dash && normalState == ENormalState.Potion && IsCrowdControlled())
            return false;
        if (skill.type == SkillTypes.Skill && (normalState is ENormalState.Skill or ENormalState.Potion || IsDamagedState()))
            return false;

        return skillCool.Ready;
    }

    private async UniTaskVoid CastSkill(string skillId, bool isDash)
    {
        if (Time.timeScale == 0 || !IsCanSkill(skillId) || !globalCool.Ready)
            return;
        if (isDash && !dashDelay.Ready)
            return;

        if (!skillById.TryGetValue(skillId, out var casting) || casting.UsesCooldown(this))
            skillBook.Get(skillId).cooldown.Use();
        globalCool.Restart();
        if (moveState == EMoveState.Moving)
            SetMoveState(EMoveState.Stopping);
        // 대시 중이면 즉시 멈춘다
        if (normalState == ENormalState.Dash)
            body.linearVelocity = Vector2.zero;

        CancelMotion(false, false);
        MotionFlip();

        var ct = action.Restart();
        int runId = ++skillRunId;

        bool finished = true;
        if (isDash)
            finished = await Dash(ct);

        // 대시 중 다른 스킬이 시작됐으면 물러난다 (새 스킬의 아머·시전속도를 덮어쓰지 않도록)
        if (runId != skillRunId)
            return;

        ApplySkillSpeedAndArmor(skillId);

        PlayerSkill skill = null;
        if (!isDash && skillById.TryGetValue(skillId, out skill))
            finished = await skill.Run(this, ct);

        if (!finished)
            skill?.OnCanceled(this);

        // 다른 스킬로 끊겼으면 복구는 새 스킬이 책임진다
        if (runId != skillRunId)
            return;

        stats.ResetSkillSpeed();
        ResetBodyType();

        if (!finished)
            return;

        RestoreGravity();
        StateSetting(ENormalState.Normal, AnimNames.Normal, AnimNames.Normal);
    }

    private void ApplySkillSpeedAndArmor(string skillId)
    {
        var skill = skillBook.Get(skillId);
        stats.SetSkillSpeed(skill.skillSpeed);

        // 원래 슈퍼아머인 캐릭터는 일반 스킬도 슈퍼아머
        var armor = skill.armor;
        if (stats.Origin.bodyType == EBodyType.SuperArmor && armor == EBodyType.Normal)
            armor = EBodyType.SuperArmor;

        SetBodyType(armor);
    }

    // 공격 중 보는 방향 키를 누르고 있으면 앞으로 조금 나간다
    private void AttackAdvance(float distance)
    {
        int dir = 0;
        if (FacingDir > 0 && input.RightHeld)
            dir = 1;
        else if (FacingDir < 0 && input.LeftHeld)
            dir = -1;

        // 경사에서는 경사면을 따라가는 속도가 평지와 같게
        if (dir != 0)
            body.linearVelocity = new Vector2(dir * distance * SlopeSpeedScale(), body.linearVelocityY);
    }

    #endregion

    #region 포션 · 교체

    private bool IsCanPotion()
    {
        var potion = skillBook.Get(PotionSkillId);
        if (potion == null || !potion.cooldown.IsReady)
            return false;

        return normalState is not (ENormalState.Dash or ENormalState.Skill or ENormalState.Potion)
               && landingState == ELandingState.Ground
               && !IsDamagedState();
    }

    public async UniTaskVoid PotionDrink()
    {
        if (Time.timeScale == 0 || !IsCanPotion() || !globalCool.Ready)
            return;

        globalCool.Restart();
        if (moveState == EMoveState.Moving)
            SetMoveState(EMoveState.Stopping);
        if (normalState == ENormalState.Dash)
            body.linearVelocity = Vector2.zero;

        CancelMotion(false, true);
        var ct = action.Restart();
        StateSetting(ENormalState.Potion, AnimNames.PotionDrink, AnimNames.PotionDrink);

        SpawnEffect(CombatIds.HealingEffect, (Vector2)centerPos.position);
        if (!await WaitAttack(PotionDrinkDelay, ct))
            return;

        var potion = skillBook.Get(PotionSkillId);
        int percent = potion.buffValues.Count > 0 ? potion.buffValues[0] : 0;
        int heal = Mathf.RoundToInt(stats.Current.maxHp * percent * 0.01f);
        Heal(heal);
        ShowHeal(heal);
        SpawnEffect(CombatIds.HealEffect, (Vector2)centerPos.position);
        potion.cooldown.Use();

        if (!await WaitAttack(PotionAfterDelay, ct))
            return;

        RestoreGravity();
        StateSetting(ENormalState.Normal, AnimNames.Normal, AnimNames.Normal);
    }

    // 교체: Idle · Move 면 바로, 그 밖의 상태면 교체할 수 있을 때까지 기다린다 (CharacterSwap)
    public void ChangeCharacter()
    {
        Swap.Request(skillBook.Get(ChangeSkillId), LifetimeToken).Forget();
    }

    // 교체될 때 이전 캐릭터의 상태를 이어받는다
    public void ReceiveChangeData(Player previous)
    {
        platforms.CurrentMoving = previous.platforms.CurrentMoving;
        hasAirJumped = previous.hasAirJumped;
        jumpAttackCount = 0;
        input.CopyDirection(previous.input);
        if (previous.landingState == ELandingState.Ground)
            landingState = ELandingState.Ground;

        // 교체 · 포션 쿨타임과 포션 개수는 파티 공용이다 (쉬는 캐릭터는 쿨타임이 돌지 않으므로 나가는 쪽 값을 받는다)
        skillBook.CopyCooldownFrom(previous.skillBook, ChangeSkillId);
        skillBook.CopyCooldownFrom(previous.skillBook, PotionSkillId);
        potionCount = previous.potionCount;
        ReceiveChangeDataHook(previous);
    }

    #endregion

    #region 자원 · 패시브

    // 공격이 적중해 자원을 얻는다 (공격 한 번에 한 번)
    public void GainResource(int amount)
    {
        // 교체로 비활성화된 캐릭터는 남은 투사체가 맞아도 얻지 않는다
        if (!gameObject.activeInHierarchy || !resource.Gain(amount))
            return;

        passive?.OnGainResource(this);
    }

    // 교체되어 다시 활성화될 때
    public void ApplyPassiveOnChanged()
    {
        passive?.OnCharacterChanged(this);
        stats.Recalculate(buffs.Buffs);
    }

    int IPassiveHost.Resource
    {
        get => resource.Current;
        set => resource.Set(value);
    }

    int IPassiveHost.MaxResource => resource.Max;
    bool IPassiveHost.IsActive => gameObject.activeInHierarchy;
    PassiveData IPassiveHost.GetPassiveData(string passiveId) => tables.GetPassive(passiveId);
    void IPassiveHost.AddBuff(string buffId, int buffValue, float buffTime, int buffCount) => AddBuff(buffId, buffValue, buffTime, buffCount);
    void IPassiveHost.RemoveBuff(string buffId) => RemoveBuff(buffId);
    void IPassiveHost.AddShield(string sourceId, int amount, float duration) => AddShield(sourceId, amount, duration);
    void IPassiveHost.SpawnAttackAtCenter(string attackId) => SpawnAttack(attackId, centerPos);
    void IPassiveHost.SetPassiveCriticalChance(float value) => stats.PassiveCriticalChance = value;
    void IPassiveHost.RecalculateStats() => stats.Recalculate(buffs.Buffs);

    // 패시브가 바꾸는 바디타입은 원본까지 바꾼다 (강철인간은 항상 슈퍼아머)
    void IPassiveHost.SetBodyType(EBodyType bodyType)
    {
        stats.Origin.bodyType = bodyType;
        stats.Current.bodyType = bodyType;
    }

    #endregion

    #region 피격

    public override void TakeDamage(int damage, bool isTrapAttack)
    {
        passive?.OnBeforeTakeDamage(this);

        base.TakeDamage(damage, isTrapAttack);
        if (damage == 0)
            return;

        passive?.OnAfterTakeDamage(this);
        AfterTakeDamageHook();
    }

    protected override void Heal(int amount)
    {
        base.Heal(amount);
        AfterHealHook();
    }

    public override void Die()
    {
        base.Die();
        StateSetting(ENormalState.Die, AnimNames.Die, AnimNames.Die);
        SetMoveState(EMoveState.Stopping);
        SpawnEffect($"{CharacterId}{DieSuffix}", diePos);
        input.StopMove();
        ClearIgnorePlatform();
        OnDieHook();
        gameObject.SetActive(false);
    }

    public override void Airborne(float xVelocity, float yVelocity, bool ignoreWeight)
    {
        if (normalState is ENormalState.Grabbed or ENormalState.Frozen)
            return;

        if (stats.Current.hp > 0)
            PlaySound(DamagedSound);

        // 플레이어는 항상 무게를 적용한다
        base.Airborne(xVelocity, yVelocity, false);
        // 에어본 직후 잠깐은 대시를 막는다
        dashDelay.Restart();
        OnHitReactionHook();
    }

    public override void Damaged(float damagedTime)
    {
        base.Damaged(damagedTime);
        if (stats.Current.hp > 0)
            PlaySound(DamagedSound);
        OnHitReactionHook();
    }

    #endregion

    #region IPlayerSkillHost · IPlayerAttackHost

    Transform IPlayerSkillHost.Transform => transform;
    Rigidbody2D IPlayerSkillHost.Body => body;
    Transform IPlayerSkillHost.CenterPos => centerPos;
    CharacterStats IPlayerSkillHost.Stats => stats;
    int IPlayerSkillHost.FacingDir => FacingDir;

    bool IPlayerSkillHost.OnGround => landingState == ELandingState.Ground;
    bool IPlayerSkillHost.GroundDetected => sensor.Grounded;
    bool IPlayerSkillHost.InAir => IsInAir;

    Vector2 IPlayerSkillHost.PhysicsCenter => physicCenterPos.position;
    Vector2 IPlayerSkillHost.PhysicsSize => physicsSize;
    int IPlayerSkillHost.ChargeBlockMask => chargeBlockMask;

    bool IPlayerSkillHost.IsCounterAttack { get => isCounterAttack; set => isCounterAttack = value; }
    bool IPlayerSkillHost.Immortal { get => immortal; set => immortal = value; }

    CancellationToken IPlayerSkillHost.LifetimeToken => LifetimeToken;

    void IPlayerSkillHost.SetState(ENormalState state, string trigger, string animId) => StateSetting(state, trigger, animId);
    void IPlayerSkillHost.SetTrigger(string trigger) => animator.SetTrigger(trigger);
    void IPlayerSkillHost.ResetTrigger(string trigger) => animator.ResetTrigger(trigger);
    void IPlayerSkillHost.SetBodyType(EBodyType bodyType) => SetBodyType(bodyType);
    void IPlayerSkillHost.ResetBodyType() => ResetBodyType();

    void IPlayerSkillHost.SetGravity(float value) => SetGravity(value);
    void IPlayerSkillHost.RestoreGravity() => RestoreGravity();
    void IPlayerSkillHost.ShakeSprite(float range) => ShakeSpritePos(range);
    void IPlayerSkillHost.ResetSprite() => ResetSpritePos();

    UniTask<bool> IPlayerSkillHost.ChargeForward(float basicSpeed, float limitMag, float length, float accelPercent, CancellationToken ct)
    {
        chargeTarget = new Vector2(transform.position.x + FacingDir * length, transform.position.y);
        return Charge(basicSpeed, limitMag, length, accelPercent, ct);
    }

    void IPlayerSkillHost.Leap(float xVelocity, float yVelocity, float height, CancellationToken ct)
        => Leap(xVelocity, yVelocity, height, ct).Forget();

    GameObject IPlayerSkillHost.SpawnAttack(string id, Transform at, int zAngle) => SpawnAttack(id, at, zAngle);
    GameObject IPlayerSkillHost.SpawnAttack(string id, Vector2 position, int zAngle) => SpawnAttack(id, position, zAngle);
    GameObject IPlayerSkillHost.SpawnEffect(string id, Transform at, int zAngle) => SpawnEffect(id, at, zAngle);
    GameObject IPlayerSkillHost.SpawnEffect(string id, Vector2 position, int zAngle) => SpawnEffect(id, position, zAngle);
    void IPlayerSkillHost.Rebound(float force) => Rebound(force);
    void IPlayerSkillHost.AddBuff(string buffId, int value, float time, int count, Action endAction) => AddBuff(buffId, value, time, count, endAction);
    Buff IPlayerSkillHost.FindBuff(EBuffType buffType) => buffs.Find(buffType);

    UniTask<bool> IPlayerSkillHost.WaitAttack(float seconds, CancellationToken ct) => WaitAttack(seconds, ct);

    bool IPlayerSkillHost.SkillPressed(string skillId)
    {
        int slot = SlotOf(skillId);
        return slot >= 0 && slot < input.SkillSlotCount && input.SkillPressed(slot);
    }

    bool IPlayerSkillHost.SkillHeld(string skillId)
    {
        int slot = SlotOf(skillId);
        return slot >= 0 && slot < input.SkillSlotCount && input.SkillHeld(slot);
    }

    PlayerSkillState IPlayerSkillHost.GetSkillState(string skillId) => skillBook.Get(skillId);

    bool IPlayerSkillHost.LeftPressed => input.LeftPressed;
    bool IPlayerSkillHost.RightPressed => input.RightPressed;
    bool IPlayerSkillHost.UpPressed => input.UpPressed;

    int IPlayerAttackHost.LandingAttackCount { get => landingAttackCount; set => landingAttackCount = value; }
    bool IPlayerAttackHost.AttackBuffered { get => attackBuffer.Buffered; set => attackBuffer.Buffered = value; }
    void IPlayerAttackHost.WatchAttackBuffer(float start, float end) => attackBuffer.Watch(start, end, LifetimeToken).Forget();
    UniTask<bool> IPlayerAttackHost.BufferDelay(float delay, float afterDelay, CancellationToken ct) => attackBuffer.Delay(delay, afterDelay, ct);
    void IPlayerAttackHost.AttackAdvance(float distance) => AttackAdvance(distance);
    void IPlayerAttackHost.AttackMotionFlip() => MotionFlip();
    void IPlayerAttackHost.MarkAttackReady() => canAttack = true;
    void IPlayerAttackHost.MarkJumpAttackDone() => didJumpAttack = true;

    void IPlayerAttackHost.StopMoving()
    {
        if (moveState == EMoveState.Moving)
            SetMoveState(EMoveState.Stopping);
    }

    #endregion

    // 공격 속도가 적용된 대기
    protected UniTask<bool> WaitAttack(float seconds, CancellationToken ct)
    {
        return Wait.Scaled(seconds, () => stats.Current.attackSpeed, ct);
    }
}
