// 버프 · 실드 이펙트 표시
// BuffController 의 이벤트를 받아 이펙트를 켜고 끈다. 버프 타입마다 이펙트는 하나다.

using System.Collections.Generic;
using UnityEngine;

public class BuffEffectView
{
    private readonly Character owner;
    private readonly Dictionary<EBuffType, GameObject> effectByType = new Dictionary<EBuffType, GameObject>();
    private GameObject shieldEffect;

    public BuffEffectView(Character owner)
    {
        this.owner = owner;
    }

    public void OnBuffAdded(Buff buff)
    {
        switch (buff.buffType)
        {
            case EBuffType.Stun:
                Show(buff.buffType, owner.BuffEffectPos);
                break;
            case EBuffType.Stagger:
                owner.SpawnEffect(CombatIds.BuffExplosion(buff.buffType), owner.BuffEffectPos);
                Show(buff.buffType, owner.BuffEffectPos);
                break;
            case EBuffType.ArmorBreak:
                // 슈퍼아머만 깨진 게 보인다
                if (owner.Stats.Origin.bodyType == EBodyType.SuperArmor)
                    Show(buff.buffType, owner.CenterPos);
                break;
            case EBuffType.Frozen:
                var box = owner.HitBoxSize;
                ScaleTo(Show(buff.buffType, owner.CenterPos), new Vector3(box.x, box.y, 1));
                break;
            case EBuffType.Shock:
            case EBuffType.Burn:
                ScaleTo(Show(buff.buffType, owner.CenterPos), Vector3.one * owner.HitBoxSize.x);
                break;
            default:
                // 일반 버프는 Buff.json 의 위치를 따른다
                var at = buff.buffPos == BuffController.BuffPosCenter ? owner.CenterPos : owner.transform;
                Show(buff.buffType, at);
                break;
        }
    }

    public void OnBuffRemoved(Buff buff)
    {
        if (!effectByType.Remove(buff.buffType, out var effect))
            return;

        owner.ReleaseEffect(effect);
    }

    // 실드가 하나라도 있으면 이펙트 하나를 켠다
    public void OnShieldChanged(int totalShield)
    {
        bool hasShield = totalShield > 0;

        if (hasShield && !shieldEffect)
        {
            shieldEffect = owner.SpawnEffect(CombatIds.ShieldEffect, owner.CenterPos, isBuff: true);
        }
        else if (!hasShield && shieldEffect)
        {
            owner.ReleaseEffect(shieldEffect);
            shieldEffect = null;
        }
    }

    public void Clear()
    {
        effectByType.Clear();
        shieldEffect = null;
    }

    private GameObject Show(EBuffType type, Transform at)
    {
        var effect = owner.SpawnEffect(CombatIds.BuffEffect(type), at, isBuff: true);

        // 유지 시간이 있는 이펙트는 스스로 사라지므로 등록하지 않는다
        // (등록하면 버프가 끝날 때 풀에서 재사용 중인 다른 인스턴스를 끌 수 있다)
        var spawned = effect ? effect.GetComponent<SpawnedObject>() : null;
        if (effect && (!spawned || spawned.ObjectTime == 0))
            effectByType[type] = effect;

        return effect;
    }

    private static void ScaleTo(GameObject effect, Vector3 scale)
    {
        if (effect)
            effect.transform.localScale = scale;
    }
}
