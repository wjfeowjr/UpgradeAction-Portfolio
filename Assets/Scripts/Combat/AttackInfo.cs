// 공격 판정 하나의 수치 (Attack.json 한 행 + 특성 보정)

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DeBuffInfo
{
    public EBuffType deBuff;
    public int deBuffPercent;
    public float deBuffTime;
}

[Serializable]
public class AttackInfo
{
    public string id;
    public EEffectType effectType;
    public float effectTime;           // Damaged 경직 시간
    public List<DeBuffInfo> deBuffInfoList = new List<DeBuffInfo>();
    public bool ignoreSuperArmor;
    public bool ignoreImmortal;
    public bool respawnAttack;         // 맞은 플레이어를 안전 위치로 되돌린다 (함정)
    public bool destroyProjectile;
    public bool continuous;            // 주기적으로 판정을 껐다 켠다 (다단히트)
    public float continuousDelay;
    public bool duplicate;             // 같은 대상을 계속 때릴 수 있다
    public EDirectionType directionType;
    public int coefficient;            // 공격력 대비 % (시전자가 없으면 고정 피해)
    public int criticalChance;
    public int stagger;
    public int gainResource;
    public float knockBack;
    public Vector2 upperPower;
    public int customDir;
    public float colliderTime;         // 판정 유지 시간 (0 이면 계속)
    public Vector2 hitShake;
    public float shakeTime;
    public string hitEffectId;

    public static AttackInfo From(AttackData data)
    {
        var info = new AttackInfo
        {
            id = data.id,
            effectType = TableParse.Enum<EEffectType>(data.effectType),
            effectTime = data.effectTime,
            ignoreSuperArmor = data.ignoreSuperArmor,
            ignoreImmortal = data.ignoreImmortal,
            respawnAttack = data.respawnAttack,
            destroyProjectile = data.destroyProjectile,
            continuous = data.continuous,
            continuousDelay = data.continuousDelay,
            duplicate = data.duplicate,
            directionType = TableParse.Enum<EDirectionType>(data.directionType),
            coefficient = data.coefficient,
            criticalChance = data.criticalChance,
            stagger = data.stagger,
            gainResource = data.gainResource,
            knockBack = data.knockBack,
            upperPower = TableParse.Vector2(data.upperPower),
            customDir = data.customDir,
            colliderTime = data.colliderTime,
            hitShake = TableParse.Vector2(data.hitShake),
            shakeTime = data.shakeTime,
            hitEffectId = data.hitEffectId,
        };

        var types = (data.deBuff ?? string.Empty).Split(';');
        var percents = (data.deBuffPercent ?? string.Empty).Split(';');
        var times = (data.deBuffTime ?? string.Empty).Split(';');
        if (!string.IsNullOrWhiteSpace(types[0]))
        {
            for (int i = 0; i < types.Length; i++)
            {
                info.deBuffInfoList.Add(new DeBuffInfo
                {
                    deBuff = TableParse.Enum<EBuffType>(types[i]),
                    deBuffPercent = i < percents.Length ? TableParse.Int(percents[i]) : 0,
                    deBuffTime = i < times.Length ? TableParse.Float(times[i]) : 0,
                });
            }
        }

        return info;
    }

    // 특성 보정: 투사체 파괴, 슈퍼아머 무시, 피해 증가/증폭, 치명타 확률, 디버프 추가
    public void ApplyAttributes(ISkillAttributeQuery attributes, int originCoefficient)
    {
        foreach (string passive in attributes.GetPassives(id))
        {
            if (passive == AttributeIds.DestroyProjectile)
                destroyProjectile = true;
            else if (passive == AttributeIds.IgnoreSuperArmor)
                ignoreSuperArmor = true;
        }

        var upgrades = attributes.GetUpgrades(id);
        foreach (var upgrade in upgrades)
        {
            if (upgrade.upgradeId == AttributeIds.DamageUp)
                coefficient += Mathf.RoundToInt(originCoefficient * upgrade.upgradeValue * 0.01f);
            else if (upgrade.upgradeId == AttributeIds.CriticalChanceUp)
                criticalChance += upgrade.upgradeValue;
        }

        // 피해 증폭은 가장 마지막에 곱한다
        foreach (var upgrade in upgrades)
        {
            if (upgrade.upgradeId == AttributeIds.DamageMultiplier)
                coefficient *= upgrade.upgradeValue;
        }

        foreach (var deBuff in attributes.GetDeBuffs(id))
        {
            deBuffInfoList.Add(new DeBuffInfo
            {
                deBuff = TableParse.Enum<EBuffType>(deBuff.buffId),
                deBuffTime = deBuff.buffTime,
                deBuffPercent = 100,
            });
        }
    }
}
