// 돌진: 준비 자세 뒤 앞으로 돌진하며 친다. 컷신용 돌진 · 점프 퇴장도 있다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Charge : Monster
{
    private const float ChargeSpeed = 13f;
    private const float ReadyTime = 0.9f;
    private const float AfterDelay = 0.5f;
    private const string EventJumpEffect = "Monster_Charge_EventJumpEffect";

    [SerializeField] private Transform attackPos;
    [SerializeField] private Transform readyEffectPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new ChargePunchPattern(attackPos, readyEffectPos),
    };

    private class ChargePunchPattern : MonsterPattern
    {
        private const float ChargeLength = 6.0f;

        private readonly Transform attackPos;
        private readonly Transform readyPos;
        private GameObject attackObject;

        public ChargePunchPattern(Transform attackPos, Transform readyPos)
        {
            this.attackPos = attackPos;
            this.readyPos = readyPos;
        }

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            var ready = host.SpawnEffect(host.Id + "_Ready", readyPos);
            bool readied = await host.WaitAttack(ReadyTime, ct);
            if (ready)
                ready.SetActive(false);
            if (!readied)
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            attackObject = host.SpawnAttack(host.Id + "_Attack", attackPos);
            if (!await host.ChargeForward(ChargeSpeed, 0.5f, ChargeLength, 0.5f, ct))
                return false;

            var attack = attackObject ? attackObject.GetComponent<Attack>() : null;
            if (attack)
                attack.DisableCollider();

            if (!await host.WaitAttack(AfterDelay, ct))
                return false;

            HideAttack();
            return true;
        }

        public override void OnCanceled(IMonsterPatternHost host) => HideAttack();

        private void HideAttack()
        {
            if (attackObject)
                attackObject.SetActive(false);
            attackObject = null;
        }
    }

    // 컷신: 돌진하며 플레이어를 띄운다
    public async UniTask EventCharge(float chargeLength, float upperX, float upperY)
    {
        var host = (IMonsterPatternHost)this;
        var ct = action.Restart();

        animator.SetTrigger(MonsterAnim.AttackPrefix + 0);
        var ready = SpawnEffect(Profile.Id + "_Ready", readyEffectPos);
        bool readied = await WaitAttack(ReadyTime, ct);
        if (ready)
            ready.SetActive(false);
        if (!readied)
            return;

        animator.SetTrigger(MonsterAnim.Pattern);
        var obj = SpawnAttack(Profile.Id + "_Attack_Event", attackPos);
        var attack = obj ? obj.GetComponent<Attack>() : null;
        if (attack)
            attack.SetUpperPower(new Vector2(upperX, upperY));

        await host.ChargeForward(ChargeSpeed, 0.5f, chargeLength, 0.5f, ct);
        if (attack)
            attack.DisableCollider();

        if (!await WaitAttack(AfterDelay, ct))
            return;

        if (obj)
            obj.SetActive(false);
    }

    // 컷신: 높이 뛰어올라 퇴장
    public async UniTask EventJump()
    {
        const float jumpVelocity = 20.0f;
        const float exitDelay = 1.0f;

        SpawnEffect(EventJumpEffect, (Vector2)transform.position);
        SetGravity(0);
        body.linearVelocity = new Vector2(body.linearVelocityX, jumpVelocity);

        if (await Wait.Seconds(exitDelay, action.Restart()))
            gameObject.SetActive(false);
    }

    // 이 몬스터는 깜빡이며 사라지지 않는다 (컷신에서 직접 퇴장시킨다)
    public override void BlinkDelete() { }
}
