// 보스: 칼잡이 (연속 찌르기, 폭탄투하, 공중 강습, 3단베기, 칼날 수류탄)
// 등장: 위에서 떨어져 착지한다. 사망: 몸 곳곳이 터진 뒤 방 가운데로 날아가 쓰러진다.

using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Knife : Monster
{
    private const string FlashId = "GreenFlash";
    private const string SlashSound = "Berserker_Attack1";
    private const float FadeSpeed = 3.0f;

    [SerializeField] private Transform knifeStabPos;
    [SerializeField] private Transform jumpSlashPos;
    [SerializeField] private GameObject auraObject;

    private string Id => Profile.Id;
    private bool HalfHp => Stats.Current.hp <= Stats.Current.maxHp * 0.5f;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(KnifeStab),
        new MethodPattern(JumpBomb),
        new MethodPattern(JumpSlash, HideSlashAttack),
        new MethodPattern(TripleSlash, OnTripleSlashCanceled),
        new MethodPattern(KnifeGrenade),
    };

    #region 패턴

    private GameObject slashAttack;

    // 연속 찌르기: 찌르며 짧게 전진한다
    private async UniTask<bool> KnifeStab(CancellationToken ct)
    {
        LookAtTarget();
        if (!await WaitAttack(0.4f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SpawnAttack(Id + "_Attack2", knifeStabPos);
        if (!await ChargeAhead(10f, 0.5f, 2.0f, 0.5f, ct))
            return false;

        return await WaitAttack(0.5f, ct);
    }

    // 폭탄투하: 뛰어오르며 폭탄을 떨어뜨린다 (체력 절반 이하면 두 배)
    private async UniTask<bool> JumpBomb(CancellationToken ct)
    {
        SpawnEffect(FlashId, centerPos);
        if (!await WaitAttack(0.5f, ct))
            return false;

        body.linearVelocity = new Vector2(body.linearVelocityX, 15);
        animator.SetTrigger(MonsterAnim.Pattern);
        SetLandingState(ELandingState.Air);

        int bombCount = HalfHp ? 6 : 3;
        for (int i = 0; i < bombCount; i++)
        {
            SpawnAttack(Id + "_Attack3_Object", centerPos);
            if (!await WaitAttack(0.2f, ct))
                return false;
        }

        if (!await Wait.Until(() => body.linearVelocityY == 0, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        SetLandingState(ELandingState.Ground);
        return await WaitAttack(0.5f, ct);
    }

    // 공중 강습: 높이 떠서 멈췄다가 플레이어가 있던 곳으로 내리꽂는다
    private async UniTask<bool> JumpSlash(CancellationToken ct)
    {
        float groundY = transform.position.y;
        float jumpLimitY = groundY + 3.5f;

        if (!await WaitAttack(0.5f, ct))
            return false;

        PlaySound(SlashSound);
        body.linearVelocity = new Vector2(body.linearVelocityX, 20);
        animator.SetTrigger(MonsterAnim.Pattern);
        SetLandingState(ELandingState.Air);

        while (transform.position.y < jumpLimitY)
        {
            if (!await Wait.NextFixed(ct))
                return false;
        }

        transform.position = new Vector2(transform.position.x, jumpLimitY);
        body.linearVelocity = Vector2.zero;
        SetGravity(0);
        if (!await WaitAttack(0.4f, ct))
            return false;

        LookAtTarget();
        SpawnEffect(FlashId, centerPos);
        animator.SetTrigger(MonsterAnim.Pattern);
        var target = new Vector2(TargetPosition.x, groundY);
        if (!await WaitAttack(0.6f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        slashAttack = SpawnAttack(Id + "_Attack4", jumpSlashPos);
        if (!await ChargeToTarget(25f, 1.0f, 1.0f, target, 0.5f, ct))
            return false;

        DisableAttack(slashAttack);
        RestoreGravity();
        animator.SetTrigger(MonsterAnim.Pattern);
        SetLandingState(ELandingState.Ground);
        if (!await WaitAttack(0.75f, ct))
            return false;

        HideSlashAttack();
        return true;
    }

    // 3단베기: 사라졌다가 방 양끝에서 번갈아 돌진하고, 마지막에 높이 뛰어 플레이어 위로 내리꽂는다
    private async UniTask<bool> TripleSlash(CancellationToken ct)
    {
        const float wallRay = 15f;
        const float chargeLength = 12f;
        const float chargeSpeed = 25f;

        Vector2 origin = centerPos.position;
        float half = hitBox.size.x * 0.5f;
        var leftHit = Physics2D.Raycast(origin, Vector2.left, wallRay, groundMask);
        var rightHit = Physics2D.Raycast(origin, Vector2.right, wallRay, groundMask);
        var leftPos = leftHit.collider ? new Vector2(leftHit.point.x + half, transform.position.y) : Vector2.zero;
        var rightPos = rightHit.collider ? new Vector2(rightHit.point.x - half, transform.position.y) : Vector2.zero;

        var order = Random.Range(0, 2) == 0
            ? new List<Vector2> { leftPos, rightPos }
            : new List<Vector2> { rightPos, leftPos };

        // 사라진다
        if (!await Fade(0f, ct) || !await WaitAttack(0.5f, ct))
            return false;
        immortal = true;
        if (!await WaitAttack(0.5f, ct))
            return false;

        transform.position = order[0];
        immortal = false;

        foreach (var pos in order)
        {
            Flip(pos == leftPos ? 1 : -1);

            // 다시 나타나 돌진
            if (!await Fade(1f, ct))
                return false;
            SpawnEffect(FlashId, centerPos);
            animator.SetTrigger(MonsterAnim.Pattern);
            if (!await WaitAttack(0.5f, ct))
                return false;

            slashAttack = SpawnAttack(Id + "_Attack4", jumpSlashPos);
            animator.SetTrigger(MonsterAnim.Pattern);
            if (!await ChargeAhead(chargeSpeed, 0.5f, chargeLength, 0.5f, ct))
                return false;

            DisableAttack(slashAttack);
            if (!await WaitAttack(0.3f, ct))
                return false;
            HideSlashAttack();
        }

        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await WaitAttack(0.5f, ct))
            return false;

        // 높이 뛰어오른다
        animator.SetTrigger(MonsterAnim.Pattern);
        body.linearVelocity = new Vector2(body.linearVelocityX, 35);
        SetLandingState(ELandingState.Air);
        SpawnEffect(Id + "_Appear", transform);
        if (!await WaitAttack(0.75f, ct))
            return false;

        // 플레이어 머리 위로 옮겨 경고 후 내리꽂는다
        transform.position = new Vector2(TargetPosition.x, transform.position.y);
        SpawnEffect(Id + "_Warning", new Vector2(TargetPosition.x, GroundYBelow(TargetPosition)));
        if (!await WaitAttack(0.5f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        slashAttack = SpawnAttack(Id + "_Attack5", transform);
        RestoreGravity();
        body.linearVelocity = new Vector2(body.linearVelocityX, -30f);
        if (!await Wait.Until(() => body.linearVelocityY == 0, ct))
            return false;

        DisableAttack(slashAttack);
        SpawnEffect(Id + "_DropEffect", transform);
        animator.SetTrigger(MonsterAnim.Pattern);

        // 착지한 자리에서 양옆으로 충격파가 퍼진다
        float length = 0;
        for (int i = 0; i < 3; i++)
        {
            length += 1.25f;
            SpawnAttack(Id + "_Attack6", new Vector2(transform.position.x - length, transform.position.y));
            SpawnAttack(Id + "_Attack6", new Vector2(transform.position.x + length, transform.position.y));
            if (!await WaitAttack(0.25f, ct))
                return false;
        }

        if (!await WaitAttack(0.75f, ct))
            return false;

        HideSlashAttack();
        return true;
    }

    // 끊기면 판정을 거두고, 투명해진 채 남지 않게 한다
    private void OnTripleSlashCanceled()
    {
        HideSlashAttack();
        SetAlpha(1f);
        immortal = false;
    }

    // 칼날 수류탄: 세 개씩 두 번 플레이어를 향해 던진다
    private async UniTask<bool> KnifeGrenade(CancellationToken ct)
    {
        SpawnEffect(FlashId, centerPos);
        if (!await WaitAttack(0.5f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await ThrowKnives(ct))
            return false;

        LookAtTarget();
        animator.SetTrigger(MonsterAnim.Pattern2);
        if (!await WaitAttack(0.3f, ct))
            return false;

        animator.SetTrigger(MonsterAnim.Pattern);
        if (!await ThrowKnives(ct))
            return false;

        return await WaitAttack(0.75f, ct);
    }

    private async UniTask<bool> ThrowKnives(CancellationToken ct)
    {
        for (int i = 0; i < 3; i++)
        {
            ThrowAttack(Id + "_Attack7", centerPos, TargetCenter);
            if (!await WaitAttack(0.15f, ct))
                return false;
        }
        return true;
    }

    private void HideSlashAttack()
    {
        if (slashAttack)
            slashAttack.SetActive(false);
        slashAttack = null;
    }

    private static void DisableAttack(GameObject obj)
    {
        var attack = obj ? obj.GetComponent<Attack>() : null;
        if (attack)
            attack.DisableCollider();
    }

    // 첫 스프라이트의 알파를 target 까지 바꾼다
    private async UniTask<bool> Fade(float target, CancellationToken ct)
    {
        var sprite = SpriteRenderers[0];
        while (!Mathf.Approximately(sprite.color.a, target))
        {
            SetAlpha(Mathf.MoveTowards(sprite.color.a, target, Time.deltaTime * FadeSpeed));
            if (!await Wait.NextFrame(ct))
                return false;
        }
        return true;
    }

    private void SetAlpha(float alpha)
    {
        SpriteRenderers[0].color = new Color(1, 1, 1, alpha);
    }

    #endregion

    #region 등장 · 사망 · 연출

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
        PlaySound(SlashSound);
        body.linearVelocity = new Vector2(body.linearVelocityX, -7);

        if (!await Wait.Until(() => sensor.Grounded, ct))
            return false;

        SpawnEffect(Id + "_Appear", transform);
        StateSetting(ENormalState.AppearEnd, MonsterAnim.Landing, MonsterAnim.Landing);
        return true;
    }

    protected override void OnDeath()
    {
        SetAlpha(1f);
        DieRoutine(LifetimeToken).Forget();
    }

    private async UniTaskVoid DieRoutine(CancellationToken ct)
    {
        StateSetting(ENormalState.Die, MonsterAnim.Die, MonsterAnim.Die);
        SetMoveState(EMoveState.Stopping);

        if (!await DyingBursts(15, 0.12f, ct))
            return;

        SpawnEffect(Id + "_Die", diePos);
        var target = new Vector2(WallProbe.Center(centerPos.position, sensor.WallMask).x, transform.position.y);
        var velocity = Ballistics.VelocityForTime(transform.position, target, 0.6f, defaultGravity);
        Airborne(velocity.x, velocity.y, true);
        ReportDeath();
    }

    // 컷신: 높이 뛰어 퇴장
    public async UniTask EventExit()
    {
        var ct = action.Restart();
        StateSetting(ENormalState.AppearEnd, MonsterAnim.AppearEnd, MonsterAnim.AppearEnd);
        if (!await WaitAttack(0.5f, ct))
            return;

        StateSetting(ENormalState.Appear, MonsterAnim.Appear, MonsterAnim.Appear);
        SetGravity(0);
        body.linearVelocity = new Vector2(body.linearVelocityX, 20);
        SpawnEffect(Id + "_Appear", transform);
        if (await Wait.Seconds(1.0f, ct))
            gameObject.SetActive(false);
    }

    #endregion
}
