// 보스: 빅차지 (돌진, 대지분쇄, 어퍼컷)
// 등장: 운석처럼 떨어진다. 사망: 몸 곳곳이 터진 뒤 방 가운데로 날아가 쓰러진다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_BigCharge : Monster
{
    private const int FireballCount = 4;

    [SerializeField] private Transform attackPos;
    [SerializeField] private Transform upperCutPos;
    [SerializeField] private Transform readyEffectPos;

    private string Id => Profile.Id;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(ChargePunch, HideChargeAttack),
        new MethodPattern(GroundCrash),
        new MethodPattern(UpperCut),
    };

    #region 패턴

    private GameObject chargeAttack;

    // 돌진
    private async UniTask<bool> ChargePunch(CancellationToken ct)
    {
        if (!await Ready(0.9f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        chargeAttack = SpawnAttack(Id + "_Attack1", attackPos);
        if (!await ChargeAhead(20f, 0.5f, 10f, 0.5f, ct))
            return false;

        var attack = chargeAttack ? chargeAttack.GetComponent<Attack>() : null;
        if (attack)
            attack.DisableCollider();

        if (!await WaitAttack(0.3f, ct))
            return false;

        HideChargeAttack();
        return true;
    }

    private void HideChargeAttack()
    {
        if (chargeAttack)
            chargeAttack.SetActive(false);
        chargeAttack = null;
    }

    // 대지분쇄: 내려쳐서 불덩이를 흩뿌린다
    private async UniTask<bool> GroundCrash(CancellationToken ct)
    {
        if (!await Ready(0.7f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await WaitAttack(0.1f, ct))
            return false;

        SpawnAttack(Id + "_Attack3", transform);
        SpawnFireballs(new Vector2(transform.position.x, transform.position.y + 1.0f)).Forget();
        return await WaitAttack(0.4f, ct);
    }

    // 어퍼컷: 올려치며 불덩이를 흩뿌린다
    private async UniTask<bool> UpperCut(CancellationToken ct)
    {
        var ready = SpawnEffect(Id + "_Ready", readyEffectPos);
        bool readied = await WaitAttack(0.6f, ct);
        if (!readied)
        {
            Hide(ready);
            return false;
        }

        animator.SetTrigger(MonsterAnim.Pattern);
        bool swung = await WaitAttack(0.1f, ct);
        Hide(ready);
        if (!swung)
            return false;

        SpawnAttack(Id + "_Attack4", upperCutPos);
        SpawnFireballs(upperCutPos.position).Forget();
        return await WaitAttack(0.5f, ct);
    }

    // 준비 자세 이펙트를 띄우고 기다린다
    private async UniTask<bool> Ready(float seconds, CancellationToken ct)
    {
        var ready = SpawnEffect(Id + "_Ready", readyEffectPos);
        bool done = await WaitAttack(seconds, ct);
        Hide(ready);
        return done;
    }

    // 한 프레임에 하나씩 불덩이를 던진다 (불덩이는 각자 무작위로 튄다)
    private async UniTaskVoid SpawnFireballs(Vector2 from)
    {
        var ct = LifetimeToken;
        for (int i = 0; i < FireballCount; i++)
        {
            SpawnEffect(Id + "_Attack2_Object", from);
            if (!await Wait.NextFrame(ct))
                return;
        }
    }

    private static void Hide(GameObject obj)
    {
        if (obj)
            obj.SetActive(false);
    }

    #endregion

    #region 등장 · 사망

    // 하늘에서 운석이 되어 떨어진다
    protected override async UniTask<bool> PlayAppear(CancellationToken ct)
    {
        const float dropHeight = 10f;
        const float dropVelocity = 20f;

        StandHitBox();
        StateSetting(ENormalState.Appear, MonsterAnim.Appear, MonsterAnim.Appear);
        SetMoveState(EMoveState.Stopping);
        SetLandingState(ELandingState.Air);
        immortal = true;
        RestoreGravity();

        SetSprite(false);
        transform.position += Vector3.up * dropHeight;
        var meteor = SpawnEffect(Id + "_Meteor", centerPos);
        body.linearVelocity = new Vector2(body.linearVelocityX, -dropVelocity);

        bool landed = await Wait.Until(() => landingState == ELandingState.Ground, ct);
        SetSprite(true);
        Hide(meteor);
        if (!landed)
            return false;

        LookAtTarget();
        SpawnEffect(Id + "_Appear", transform);
        StateSetting(ENormalState.AppearEnd, MonsterAnim.AppearEnd, MonsterAnim.AppearEnd);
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

        // 방 가운데로 날아가 쓰러진다
        SpawnEffect(Id + "_Die", diePos);
        var target = new Vector2(WallProbe.Center(centerPos.position, sensor.WallMask).x, transform.position.y);
        var velocity = Ballistics.VelocityForTime(transform.position, target, 0.4f, defaultGravity);
        Airborne(velocity.x, velocity.y, true);
        ReportDeath();
    }

    #endregion
}
