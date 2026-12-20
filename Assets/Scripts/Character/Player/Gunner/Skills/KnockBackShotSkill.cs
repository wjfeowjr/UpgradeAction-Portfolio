// 넉백샷: 부채꼴로 다섯 발을 쏜다
// 특성: 강력한 화약(키를 누르고 있으면 모아서 큰 탄)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class KnockBackShotSkill : PlayerSkill
{
    private const float StartDelay = 0.1f;
    private const float AfterDelay = 0.2f;
    private const float ChargeTime = 0.35f;      // 공격 속도가 오를수록 줄어든다
    private const float ExtraChargeTime = 0.35f; // 다 모은 뒤에도 잠시 더 누르고 있을 수 있다
    private const float ChargeShake = 0.05f;
    private const int BulletCount = 5;
    private const int BulletAngleStep = 5;
    private const int StartAngle = 10;
    private const int ChargedStartAngle = 12;

    private readonly GunnerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;

    public KnockBackShotSkill(GunnerAnchors anchors, ISkillAttributeQuery attributes)
    {
        this.anchors = anchors;
        this.attributes = attributes;
    }

    public override string Id => GunnerIds.KnockBackShot;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool powerfulGunpowder = attributes.Has(Id, GunnerIds.PowerfulGunpowder);

        host.SetState(ENormalState.Skill, GunnerIds.KnockBackShot, GunnerIds.KnockBackShotReady);
        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        if (!await host.WaitAttack(StartDelay, ct))
            return false;

        string element = GunnerElement.Current(host, true);

        bool charged = false;
        if (powerfulGunpowder)
        {
            var (isCharged, ok) = await Charge(host, element, ct);
            if (!ok)
                return false;
            charged = isCharged;
        }

        string attackId = charged ? GunnerIds.KnockBackShot + GunnerIds.BigSuffix : GunnerIds.KnockBackShot;
        attackId = GunnerElement.With(attackId, element);
        string objectId = GunnerElement.With(GunnerIds.KnockBackShotObject, element);

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, GunnerIds.KnockBackShot);
        host.SpawnEffect(objectId, anchors.KnockBackShotObject);

        int angle = charged ? ChargedStartAngle : StartAngle;
        for (int i = 0; i < BulletCount; i++)
        {
            host.SpawnAttack(attackId, anchors.KnockBackShot, angle);
            angle -= BulletAngleStep;
        }

        return await host.WaitAttack(AfterDelay, ct);
    }

    // 키를 누르고 있는 동안 모은다. (다 모았는지, 취소되지 않았는지)
    private async UniTask<(bool charged, bool ok)> Charge(IPlayerSkillHost host, string element, CancellationToken ct)
    {
        var stats = host.Stats;
        float bonusSpeed = stats.Current.attackSpeed - stats.Origin.attackSpeed;
        float chargeTime = ChargeTime - ChargeTime * bonusSpeed;

        GameObject chargeEffect = null;
        float elapsed = 0;
        while (elapsed < chargeTime && host.SkillHeld(Id))
        {
            if (!chargeEffect)
                chargeEffect = host.SpawnEffect(GunnerElement.ChargeEffect(element), host.CenterPos);

            elapsed += Time.deltaTime;
            if (!await Wait.NextFrame(ct))
                return (false, false);

            host.ShakeSprite(ChargeShake);
        }

        bool charged = elapsed >= chargeTime;
        if (charged)
        {
            host.SpawnEffect(GunnerElement.Flash(element), host.CenterPos);

            float extra = 0;
            while (extra < ExtraChargeTime && host.SkillHeld(Id))
            {
                extra += Time.deltaTime * stats.Current.attackSpeed;
                if (!await Wait.NextFrame(ct))
                    return (false, false);

                host.ShakeSprite(ChargeShake);
            }
        }

        host.ResetSprite();
        if (chargeEffect)
            chargeEffect.SetActive(false);

        return (charged, true);
    }
}
