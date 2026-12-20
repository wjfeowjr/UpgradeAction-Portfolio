// 불덩이 날리기
// 특성: 불꽃 충전(키를 누르고 있으면 모아서 큰 불덩이), 폭발 시 오브젝트 추가

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class FireStrikeSkill : PlayerSkill
{
    private const float StartDelay = 0.1f;
    private const float ThrowDelay = 0.1f;
    private const float AfterDelay = 0.4f;
    private const float ChargeTime = 0.35f;      // 공격 속도가 오를수록 줄어든다
    private const float ExtraChargeTime = 0.35f; // 다 모은 뒤에도 잠시 더 누르고 있을 수 있다
    private const float ChargeShake = 0.05f;

    private readonly BerserkerAnchors anchors;
    private readonly ISkillAttributeQuery attributes;

    public FireStrikeSkill(BerserkerAnchors anchors, ISkillAttributeQuery attributes)
    {
        this.anchors = anchors;
        this.attributes = attributes;
    }

    public override string Id => BerserkerIds.FireStrike;

    public override async UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct)
    {
        bool chargingFire = attributes.Has(Id, BerserkerIds.ChargingFire);
        string objectId = BerserkerIds.FireStrikeObject;

        host.SetState(ENormalState.Skill, BerserkerIds.FireStrike, BerserkerIds.FireStrike);
        if (host.OnGround)
            host.Body.linearVelocity = Vector2.zero;

        if (!await host.WaitAttack(StartDelay, ct))
            return false;

        if (chargingFire)
        {
            var (charged, ok) = await Charge(host, ct);
            if (!ok)
                return false;
            if (charged)
                objectId += BerserkerIds.BigSuffix;
        }

        host.SetState(ENormalState.Skill, AnimNames.ComboAttack, BerserkerIds.FireStrike);
        if (!await host.WaitAttack(ThrowDelay, ct))
            return false;

        var obj = host.SpawnAttack(objectId, anchors.FireStrike);
        var missile = obj ? obj.GetComponent<Missile>() : null;
        if (missile)
            AddExplosionObjects(host, missile, objectId);

        return await host.WaitAttack(AfterDelay, ct);
    }

    // 키를 누르고 있는 동안 모은다. (다 모았는지, 취소되지 않았는지)
    private async UniTask<(bool charged, bool ok)> Charge(IPlayerSkillHost host, CancellationToken ct)
    {
        var stats = host.Stats;
        float bonusSpeed = stats.Current.attackSpeed - stats.Origin.attackSpeed;
        float chargeTime = ChargeTime - ChargeTime * bonusSpeed;

        GameObject chargeEffect = null;
        float elapsed = 0;
        while (elapsed < chargeTime && host.SkillHeld(Id))
        {
            if (!chargeEffect)
                chargeEffect = host.SpawnEffect(BerserkerIds.FireStrikeChargeEffect, anchors.FireStrikeCharge);

            elapsed += Time.deltaTime;
            if (!await Wait.NextFrame(ct))
                return (false, false);

            host.ShakeSprite(ChargeShake);
        }

        bool charged = elapsed >= chargeTime;
        if (charged)
        {
            host.SpawnEffect(BerserkerIds.Flash, host.CenterPos);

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

    // 특성: 폭발할 때 추가 오브젝트(화상 지대 등). 큰 불덩이면 큰 오브젝트로.
    private void AddExplosionObjects(IPlayerSkillHost host, Missile missile, string objectId)
    {
        var parts = objectId.Split('_');
        foreach (var addObject in attributes.GetAddObjects(objectId))
        {
            if (addObject.addObjectId != AttributeIds.ExplosionObject)
                continue;

            string spawnId = parts.Length > 3 ? $"{addObject.objectId}_{parts[3]}" : addObject.objectId;
            missile.AddSpawnObject(spawnId);
        }
    }
}
