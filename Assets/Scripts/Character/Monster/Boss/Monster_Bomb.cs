// 보스: 폭탄 (내려치기, 로켓 펀치, 폭탄 던지기, 8연발 포격)
// 체력이 절반 이하가 되면 기운을 두르고 패턴이 강해진다.
// 등장: 위에서 떨어져 착지한다. 사망: 몸 곳곳이 터진 뒤 하늘로 날아가 사라진다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public partial class Monster_Bomb : Monster
{
    private const string FlashId = "BlueFlash";

    [SerializeField] private GameObject auraObject;
    [SerializeField] private Transform auraPos;
    [SerializeField] private Transform facePos;
    [SerializeField] private Transform rocketPunchPos;
    [SerializeField] private Transform[] crazyBombPos;
    [SerializeField] private Transform[] blueFirePos;

    private string Id => Profile.Id;
    private string LaughSound => Id + "_laugh";
    private bool HalfHp => Stats.Origin.hp > 0 && (float)Stats.Current.hp / Stats.Origin.hp < 0.5f;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(SmashGround),
        new MethodPattern(RocketPunch),
        new MethodPattern(ThrowBomb),
        new MethodPattern(FireBlast),
    };

    // 체력 절반 이하면 기운을 두른다 (행동이 끊겨 기운이 꺼지면 다시 두른다)
    protected override void Update()
    {
        base.Update();
        if (isDie || Stats.Current.hp > Stats.Current.maxHp * 0.5f)
            return;

        if (!auraObject || !auraObject.activeInHierarchy)
            auraObject = SpawnEffect(Id + "_Aura", auraPos);
    }

    #region 패턴

    // 내려치기: 뛰어올랐다 내리찍는다. 절반 이하면 양옆으로 폭발이 더 일어난다.
    private async UniTask<bool> SmashGround(CancellationToken ct)
    {
        bool half = HalfHp;
        PlaySound(Id + "_Pattern");
        if (!await WaitAttack(0.3f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        body.linearVelocity = new Vector2(body.linearVelocityX, 15);
        if (!await WaitAttack(0.5f, ct))
            return false;

        body.linearVelocity = new Vector2(body.linearVelocityX, -30f);
        if (!await Wait.Until(() => body.linearVelocityY == 0, ct))
            return false;

        SpawnAttack(Id + "_Attack1", transform);
        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await WaitAttack(0.5f, ct))
            return false;

        if (half)
        {
            SpawnAttack(Id + "_Attack2", new Vector2(transform.position.x - 4, transform.position.y));
            SpawnAttack(Id + "_Attack2", new Vector2(transform.position.x + 4, transform.position.y));
        }
        return true;
    }

    // 로켓 펀치: 주먹을 날린다 (절반 이하면 돌아보며 한 번 더)
    private async UniTask<bool> RocketPunch(CancellationToken ct)
    {
        int punchCount = HalfHp ? 2 : 1;
        PlaySound(Id + "_Pattern");
        if (!await WaitAttack(0.3f, ct) || !await WaitAttack(0.5f, ct))
            return false;

        for (int i = 0; i < punchCount; i++)
        {
            animator.SetTrigger(MonsterAnim.Pattern);
            SpawnEffect(Id + "_Explosion", rocketPunchPos);
            SpawnAttack(Id + "_Attack3_Object", rocketPunchPos);

            if (i >= punchCount - 1)
                continue;

            if (!await WaitAttack(0.3f, ct))
                return false;
            LookAtTarget();
            animator.SetTrigger(MonsterAnim.Pattern2);
            if (!await WaitAttack(0.5f, ct))
                return false;
        }

        if (!await WaitAttack(0.5f, ct))
            return false;
        animator.SetTrigger(MonsterAnim.Pattern);
        return await WaitAttack(0.5f, ct);
    }

    // 폭탄 던지기: 웃으며 폭탄을 마구 던진다 (절반 이하면 더 많이)
    private async UniTask<bool> ThrowBomb(CancellationToken ct)
    {
        int bombCount = HalfHp ? 30 : 20;
        PlaySound(LaughSound);
        SpawnEffect(FlashId, facePos);
        if (!await WaitAttack(0.5f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        for (int i = 0; i < bombCount; i++)
        {
            SpawnAttack(Id + "_Attack4_Object", (Vector2)crazyBombPos[Random.Range(0, 2)].position);
            if (!await WaitAttack(0.2f, ct))
                return false;
        }

        if (!await WaitAttack(0.2f, ct))
            return false;
        animator.SetTrigger(MonsterAnim.Pattern);
        return await WaitAttack(0.5f, ct);
    }

    // 8연발 포격: 높이 뛰었다가 방 한쪽 끝에 내려앉아 푸른 불을 번갈아 쏜다
    private async UniTask<bool> FireBlast(CancellationToken ct)
    {
        const int blastCount = 8;
        const float wallMargin = 0.2f;

        Vector2 origin = centerPos.position;
        var leftHit = Physics2D.Raycast(origin, Vector2.left, 100, groundMask);
        var rightHit = Physics2D.Raycast(origin, Vector2.right, 100, groundMask);
        float half = hitBox.size.x * 0.5f;
        float leftX = leftHit.point.x + half + wallMargin;
        float rightX = rightHit.point.x - half - wallMargin;

        if (!await WaitAttack(1.0f, ct))
            return false;

        // 뛰어오른다
        SetGravity(0);
        animator.SetTrigger(MonsterAnim.Pattern);
        float jumpY = transform.position.y + 11.0f;
        animator.SetTrigger(MonsterAnim.Pattern);
        body.linearVelocity = new Vector2(body.linearVelocityX, 35);
        SetLandingState(ELandingState.Air);
        SpawnAttack(Id + "_Attack5", transform);
        if (!await WaitAttack(1.0f, ct))
            return false;

        // 왼쪽 또는 오른쪽 끝으로 내려앉는다
        bool toLeft = Random.Range(0, 2) == 0;
        transform.position = new Vector2(toLeft ? leftX : rightX, jumpY);
        Flip(toLeft ? 1 : -1);
        RestoreGravity();
        body.linearVelocity = new Vector2(body.linearVelocityX, -15);
        if (!await Wait.Until(() => sensor.Grounded, ct))
            return false;

        SpawnAttack(Id + "_Attack6", transform);
        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await WaitAttack(1.0f, ct))
            return false;

        PlaySound(LaughSound);
        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await WaitAttack(1.0f, ct))
            return false;

        SpawnEffect(FlashId, facePos);
        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await WaitAttack(1.0f, ct))
            return false;

        // 양손 번갈아 발사
        for (int i = 0; i < blastCount; i++)
        {
            var hand = blueFirePos[i % 2];
            animator.SetTrigger(i % 2 == 0 ? MonsterAnim.Pattern3 : MonsterAnim.Pattern2);
            SpawnAttack(Id + "_Attack6", hand);
            SpawnAttack(Id + "_Attack8_Object", hand);
            if (!await WaitAttack(1.0f, ct))
                return false;
            animator.SetTrigger(MonsterAnim.Pattern4);
        }

        animator.SetTrigger(MonsterAnim.Pattern);
        return await WaitAttack(1.0f, ct);
    }

    #endregion

    #region 피격 · 등장 · 사망

    public override void Stagger()
    {
        PlaySound(Id + "_Stun");
        base.Stagger();
    }

    // 위에서 떨어져 착지한다
    protected override async UniTask<bool> PlayAppear(CancellationToken ct)
    {
        transform.position += Vector3.up * 10f;
        LookAtTarget();
        StandHitBox();
        StateSetting(ENormalState.Appear, AnimNames.Jump, AnimNames.Jump);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(ELandingState.Air);
        immortal = true;
        RestoreGravity();
        body.linearVelocity = new Vector2(body.linearVelocityX, -15);

        if (!await Wait.Until(() => sensor.Grounded, ct))
            return false;

        PlaySound(LaughSound);
        SpawnEffect(Id + "_Appear", transform);
        StateSetting(ENormalState.AppearEnd, MonsterAnim.Landing, MonsterAnim.Landing);
        if (!await Wait.Seconds(1.0f, ct))
            return false;

        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        return true;
    }

    protected override void OnDeath()
    {
        PlaySound(Id + "_Die");
        DieRoutine(LifetimeToken).Forget();
    }

    private async UniTaskVoid DieRoutine(CancellationToken ct)
    {
        StateSetting(ENormalState.Die, MonsterAnim.Die, MonsterAnim.Die);
        SetMoveState(EMoveState.Stopping);

        if (!await DyingBursts(15, 0.12f, ct))
            return;

        // 하늘로 날아가 사라진다
        SpawnEffect(Id + "_Die", diePos);
        Airborne(0, 30, true);
        ReportDeath();

        if (await Wait.Seconds(1.0f, ct))
            gameObject.SetActive(false);
    }

    // 컷신: 세 번 쿵쿵 내리찍는다
    public async UniTask EventSmashGround()
    {
        var ct = action.Restart();
        PlaySound(LaughSound);
        for (int i = 0; i < 3; i++)
        {
            animator.SetTrigger(MonsterAnim.AttackPrefix + 0);
            if (!await WaitAttack(0.2f, ct))
                return;

            animator.SetTrigger(MonsterAnim.Pattern);
            body.linearVelocity = new Vector2(body.linearVelocityX, 15);
            if (!await WaitAttack(0.3f, ct))
                return;

            body.linearVelocity = new Vector2(body.linearVelocityX, -30f);
            if (!await Wait.Until(() => body.linearVelocityY == 0, ct))
                return;

            SpawnAttack(Id + "_Attack1", transform);
            animator.SetTrigger(MonsterAnim.Pattern);
            if (!await WaitAttack(0.2f, ct))
                return;
        }
        animator.SetTrigger(AnimNames.Idle);
    }

    // 컷신: 대상들을 향해 유도 폭탄을 던진다
    public async UniTask EventThrowBomb(Transform[] targets)
    {
        if (targets == null || targets.Length == 0)
            return;

        var ct = action.Restart();
        animator.SetTrigger(MonsterAnim.AttackPrefix + 2);
        PlaySound(LaughSound);
        SpawnEffect(FlashId, facePos);
        if (!await WaitAttack(0.5f, ct))
            return;

        animator.SetTrigger(MonsterAnim.Pattern);
        for (int i = 0; i < 15; i++)
        {
            var from = crazyBombPos[Random.Range(0, 2)];
            var to = targets[Random.Range(0, targets.Length)];
            ThrowAttack(Id + "_Attack4_Object_Homing", from, to.position);
            if (!await WaitAttack(0.2f, ct))
                return;
        }

        if (!await WaitAttack(0.2f, ct))
            return;
        animator.SetTrigger(MonsterAnim.Pattern);
        if (await WaitAttack(0.5f, ct))
            animator.SetTrigger(AnimNames.Idle);
    }

    // 컷신: 폭발
    public void EventExplosion()
    {
        SpawnEffect(Id + "_Explosion", centerPos);
    }

    #endregion
}
