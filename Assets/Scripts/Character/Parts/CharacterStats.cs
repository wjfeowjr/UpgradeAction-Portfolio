// 캐릭터 스탯
// 원본(테이블) + 장비(유물) + 버프 + 패시브를 합쳐 현재 스탯을 만든다.

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class BasicStat
{
    public string id;
    public EBodyType bodyType;
    public int hp;
    public int maxHp;
    public int power;
    public int defence;
    public float moveSpeed;
    public float attackSpeed;
    public float criticalChance;
    public float criticalDamage;
    public float staggerDamage;

    public int shield;
    public float weight;
    public int stagger;
    public int maxStagger;
    public float staggerTime;

    public BasicStat Clone() => (BasicStat)MemberwiseClone();
}

// 장비·버프로 더해지는 수치
[Serializable]
public class BonusStat
{
    public int hp;
    public int power;
    public int defence;
    public float moveSpeed;
    public float attackSpeed;
    public float criticalChance;
    public float criticalDamage;
    public float staggerDamage;

    public void Clear()
    {
        hp = 0;
        power = 0;
        defence = 0;
        moveSpeed = 0;
        attackSpeed = 0;
        criticalChance = 0;
        criticalDamage = 0;
        staggerDamage = 0;
    }
}

// 장비(유물) 스탯 출처. 유물 시스템이 구현한다.
public interface IEquipStatSource
{
    void AddTo(BonusStat equip, BasicStat origin);
}

[Serializable]
public class CharacterStats
{
    [SerializeField] private BasicStat origin = new BasicStat();
    [SerializeField] private BasicStat current = new BasicStat();
    [SerializeField] private BonusStat equip = new BonusStat();
    [SerializeField] private BonusStat buff = new BonusStat();
    [SerializeField] private float passiveCriticalChance;

    private float skillSpeed = 1f;

    public BasicStat Origin => origin;
    public BasicStat Current => current;

    public IEquipStatSource EquipSource { get; set; }

    // 애니메이션 배속이 바뀌었을 때 (이동 배속, 공격 배속)
    public event Action<float, float> AnimationSpeedChanged;

    public void Init(BasicStat originStat)
    {
        origin = originStat.Clone();
        current = originStat.Clone();
        equip.Clear();
        buff.Clear();
        passiveCriticalChance = 0;
        skillSpeed = 1f;
    }

    public float PassiveCriticalChance
    {
        get => passiveCriticalChance;
        set => passiveCriticalChance = value;
    }

    // 장비 탈착, 버프 시작·종료 시점에 다시 합산한다
    public void Recalculate(IReadOnlyList<Buff> buffs)
    {
        equip.Clear();
        EquipSource?.AddTo(equip, origin);

        buff.Clear();
        foreach (var b in buffs)
        {
            switch (b.buffType)
            {
                case EBuffType.PowerUpPercent:
                    buff.power += Mathf.RoundToInt(origin.power * (b.buffValue * 0.01f));
                    break;
                case EBuffType.AttackSpeedUpPercent:
                    buff.attackSpeed += origin.attackSpeed * (b.buffValue * 0.01f);
                    break;
                case EBuffType.MoveSpeedUpPercent:
                    buff.moveSpeed += origin.moveSpeed * (b.buffValue * 0.01f);
                    break;
            }
        }

        // 최대 체력이 줄어도 현재 체력이 넘치지 않게 한다
        current.maxHp = origin.hp + equip.hp + buff.hp;
        current.hp = Mathf.Min(current.hp, current.maxHp);

        current.power = origin.power + equip.power + buff.power;
        current.defence = origin.defence + equip.defence + buff.defence;
        current.moveSpeed = origin.moveSpeed + equip.moveSpeed + buff.moveSpeed;

        current.criticalChance = origin.criticalChance + equip.criticalChance + buff.criticalChance + passiveCriticalChance;
        current.criticalDamage = origin.criticalDamage + equip.criticalDamage + buff.criticalDamage;
        current.staggerDamage = origin.staggerDamage + equip.staggerDamage;

        ApplyAttackSpeed();
    }

    // 스킬 시전 속도. 스킬이 끝나면 ResetSkillSpeed 로 1 로 되돌린다.
    public void SetSkillSpeed(float speed)
    {
        skillSpeed = speed;
        ApplyAttackSpeed();
    }

    public void ResetSkillSpeed()
    {
        SetSkillSpeed(1f);
    }

    public void ResetBodyType()
    {
        current.bodyType = origin.bodyType;
    }

    private void ApplyAttackSpeed()
    {
        // 스킬 속도는 원본 공격속도와의 차이만큼 더해진다
        float skillBonus = skillSpeed - origin.attackSpeed;
        current.attackSpeed = origin.attackSpeed + equip.attackSpeed + skillBonus + buff.attackSpeed;

        float moveRatio = origin.moveSpeed > 0 ? current.moveSpeed / origin.moveSpeed : 1f;
        float attackRatio = origin.attackSpeed > 0 ? current.attackSpeed / origin.attackSpeed : 1f;
        AnimationSpeedChanged?.Invoke(moveRatio, attackRatio);
    }
}
