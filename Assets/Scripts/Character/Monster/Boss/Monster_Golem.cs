// 보스: 골렘 (땅치기, 골렘펀치, 골렘쿵쿵쿵, 골렘 크럼블)
// 등장: 위에서 떨어져 착지한다. 사망: 몸 곳곳이 터진 뒤 뒤로 날아가 쓰러진다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Golem : Monster
{
    private const string FlashId = "GreenFlash";

    [SerializeField] private Transform groundPunchPos;
    [SerializeField] private Transform[] golemPunchPos;
    [SerializeField] private Transform[] explosionPos;
    [SerializeField] private Transform readyEffectPos;

    private string Id => Profile.Id;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(GroundAttack),
        new MethodPattern(GolemPunch),
        new MethodPattern(GolemDrop),
        new MethodPattern(GolemCrumble),
    };

    #region 패턴

    // 땅치기
    private async UniTask<bool> GroundAttack(CancellationToken ct)
    {
        if (!await WaitAttack(0.15f, ct))
            return false;

        var ready = SpawnEffect(Id + "_Ready", readyEffectPos);
        bool readied = await WaitAttack(0.85f, ct);
        if (ready)
            ready.SetActive(false);
        if (!readied || !await WaitAttack(0.3f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnAttack(Id + "_Attack1", transform);
        return await WaitAttack(0.8f, ct);
    }

    // 골렘펀치: 두 번 전진하며 친다 (사이에 플레이어를 돌아본다)
    private async UniTask<bool> GolemPunch(CancellationToken ct)
    {
        SpawnEffect(FlashId, centerPos);
        if (!await WaitAttack(1.0f, ct))
            return false;

        for (int i = 0; i < 2; i++)
        {
            animator.SetTrigger(MonsterAnim.Pattern);
            SpawnAttack(Id + "_Attack2", golemPunchPos[i]);
            SpawnEffect(Id + "_Explosion", explosionPos[i]);
            if (!await ChargeAhead(7.5f, 0.5f, 1.5f, 0.5f, ct))
                return false;

            if (i > 0)
                continue;

            if (!await WaitAttack(0.3f, ct))
                return false;
            LookAtTarget();
            animator.SetTrigger(MonsterAnim.Pattern);
            if (!await WaitAttack(0.3f, ct))
                return false;
        }

        return await WaitAttack(0.5f, ct);
    }

    // 골렘쿵쿵쿵: 방 가운데 위로 뛰어올라 두 번 내리찍고, 마지막에는 양옆으로 바위가 솟는다
    private async UniTask<bool> GolemDrop(CancellationToken ct)
    {
        const float jumpHeight = 3.5f;
        const float dropVelocity = 15f;
        const float hopVelocity = 15f;
        const float rockInterval = 1.5f;
        const int rockCount = 7;

        var center = WallProbe.Center(centerPos.position, sensor.WallMask);
        var arrive = new Vector2(center.x, transform.position.y + jumpHeight);
        float hoverY = arrive.y;
        LookAt(arrive.x);

        if (!await WaitAttack(1.0f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnEffect(Id + "_JumpEffect", transform);
        body.linearVelocity = Ballistics.ArcVelocity(transform.position, arrive, 0, defaultGravity, defaultGravity);
        if (!await Wait.Until(() => body.linearVelocityY < -0.1f, ct))
            return false;

        transform.position = arrive;
        animator.SetTrigger(MonsterAnim.Pattern);

        for (int i = 0; i < 2; i++)
        {
            body.linearVelocity = Vector2.zero;
            SetGravity(0);
            if (!await WaitAttack(0.5f, ct))
                return false;

            SpawnEffect(FlashId, centerPos);
            if (!await WaitAttack(1.0f, ct))
                return false;

            if (!await Slam(dropVelocity, ct))
                return false;

            SpawnAttack(Id + "_Attack4", transform);
            SpawnEffect(Id + "_Explosion", transform);
            if (!await WaitAttack(0.5f, ct))
                return false;

            // 다시 뛰어오른다
            SpawnEffect(Id + "_JumpEffect", transform);
            body.linearVelocity = new Vector2(0, hopVelocity);
            if (!await Wait.Until(() => transform.position.y > hoverY, ct))
                return false;
            transform.position = new Vector2(transform.position.x, hoverY);
        }

        body.linearVelocity = Vector2.zero;
        SetGravity(0);
        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnEffect(FlashId, centerPos);
        if (!await WaitAttack(1.0f, ct))
            return false;

        if (!await Slam(dropVelocity, ct))
            return false;
        animator.SetTrigger(MonsterAnim.Pattern);

        // 양옆으로 바위가 차례로 솟는다
        var left = new Vector2(transform.position.x - rockInterval, transform.position.y);
        var right = new Vector2(transform.position.x + rockInterval, transform.position.y);
        for (int i = 0; i < rockCount; i++)
        {
            var l = new Vector2(left.x - rockInterval * i, left.y);
            var r = new Vector2(right.x + rockInterval * i, right.y);
            SpawnAttack(Id + "_Attack5", l);
            SpawnEffect(Id + "_Explosion", l);
            SpawnAttack(Id + "_Attack5", r);
            SpawnEffect(Id + "_Explosion", r);
            if (!await WaitAttack(0.1f, ct))
                return false;
        }

        return await WaitAttack(1.0f, ct);
    }

    // 내리꽂아 땅에 닿을 때까지
    private async UniTask<bool> Slam(float dropVelocity, CancellationToken ct)
    {
        body.linearVelocity = new Vector2(body.linearVelocityX, -dropVelocity);
        RestoreGravity();
        SpawnAttack(Id + "_Attack3", transform);
        return await Wait.Until(() => body.linearVelocityY >= 0, ct);
    }

    // 골렘 크럼블: 방 곳곳에 바위가 떨어진다
    private async UniTask<bool> GolemCrumble(CancellationToken ct)
    {
        const float rockHeight = 10f;

        shaker.Shake(0.1f, 0.1f, 1.0f);
        SpawnEffect(FlashId, centerPos);
        if (!await WaitAttack(1.5f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnAttack(Id + "_Attack6", transform);
        if (!await WaitAttack(0.2f, ct))
            return false;

        for (int i = 0; i < 8; i++)
        {
            SpawnAttack(Id + "_Attack7", new Vector2(WallProbe.RandomX(centerPos.position, sensor.WallMask, 0.75f), transform.position.y + rockHeight));
            if (!await WaitAttack(0.2f, ct))
                return false;
        }

        return await WaitAttack(0.8f, ct);
    }

    #endregion

    #region 등장 · 사망

    // 위에서 떨어져 착지한다
    protected override async UniTask<bool> PlayAppear(CancellationToken ct)
    {
        transform.position += Vector3.up * 10f;
        PlaySound("Fighter_Attack_Hit");
        LookAtTarget();
        StandHitBox();
        StateSetting(ENormalState.Appear, AnimNames.Jump, AnimNames.Jump);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(ELandingState.Air);
        immortal = true;
        RestoreGravity();

        if (!await Wait.Until(() => sensor.Grounded, ct))
            return false;

        SpawnEffect(Id + "_Appear", transform);
        StateSetting(ENormalState.AppearEnd, MonsterAnim.Landing, MonsterAnim.Landing);
        if (!await Wait.Seconds(1.0f, ct))
            return false;

        StateSetting(ENormalState.Idle, AnimNames.Idle, AnimNames.Idle);
        return true;
    }

    protected override void OnDeath()
    {
        DieRoutine(LifetimeToken).Forget();
    }

    private async UniTaskVoid DieRoutine(CancellationToken ct)
    {
        StateSetting(ENormalState.Die, MonsterAnim.Die, MonsterAnim.Die);
        SetMoveState(EMoveState.Stopping);

        if (!await DyingBursts(15, 0.12f, ct))
            return;

        // 보는 반대쪽으로 날아가 쓰러진다
        SpawnEffect(Id + "_Die", centerPos);
        Airborne(-FacingDir * 6.0f, 8.0f, true);
        ReportDeath();
    }

    #endregion
}
