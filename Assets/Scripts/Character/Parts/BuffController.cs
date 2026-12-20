// 버프 · 디버프 · 실드 관리
// 시간 경과, 도트 틱, 만료, 실드 흡수를 처리하고 변화는 이벤트로 알린다.
// 이펙트 표시와 스탯 재계산은 이벤트를 받는 쪽(Character)이 한다.

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class Buff
{
    public string buffId;
    public EBuffType buffType;
    public string buffPos;    // 이펙트 위치 (Buff.json 의 buffPos: foot/center)
    public int buffValue;
    public float buffTime;    // 0 이면 시간 제한 없음 (횟수로 끝난다)
    public float currentTime;
    public int buffCount;
    public int currentCount;

    public float tickInterval;
    public float nextTickTime;

    public Action endAction;
    public Action tickAction;

    public bool IsCrowdControl => buffType is EBuffType.Stun or EBuffType.Stagger or EBuffType.Frozen;
}

[Serializable]
public class Shield
{
    public string sourceId;   // 출처(스킬/유물 id). 같은 출처는 덮어쓴다.
    public int amount;
    public float duration;    // 0 이하면 무한
    public float currentTime;
    public int priority;      // 작을수록 먼저 소비

    public Action endAction;
}

[Serializable]
public class BuffController
{
    public const string BuffPosCenter = "center";

    [SerializeField] private List<Buff> buffs = new List<Buff>();
    [SerializeField] private List<Shield> shields = new List<Shield>();

    private readonly List<Buff> expired = new List<Buff>();
    private GameTables tables;

    public IReadOnlyList<Buff> Buffs => buffs;
    public int TotalShield { get; private set; }

    public event Action<Buff> Added;
    public event Action<Buff> Removed;          // 해제·만료 모두
    public event Action<Buff> Expired;          // 시간·횟수 만료만
    public event Action StatsChanged;            // 스탯에 영향을 주는 변화
    public event Action<bool> ShieldChanged;     // 인자: 시간 만료로 줄었는지

    public void Init(GameTables gameTables)
    {
        tables = gameTables;
    }

    public Buff Find(string buffId) => buffs.Find(x => x.buffId == buffId);
    public Buff Find(EBuffType buffType) => buffs.Find(x => x.buffType == buffType);
    public bool Has(string buffId) => Find(buffId) != null;
    public bool Has(EBuffType buffType) => Find(buffType) != null;

    // 테이블(Buff.json)에 정의된 버프. 이미 걸려 있으면 남은 시간이 더 짧을 때만 갱신한다.
    public void AddBuff(string buffId, int value, float time, int count, Action endAction = null)
    {
        var exist = Find(buffId);
        if (exist != null)
        {
            Refresh(exist, time, count);
        }
        else
        {
            var data = tables.GetBuff(buffId);
            if (data == null)
            {
                Debug.LogWarning($"[BuffController] Buff.json 에 없는 버프입니다: {buffId}");
                return;
            }

            var buff = Create(buffId, TableParse.Enum<EBuffType>(data.buffType), value, time, count, endAction);
            buff.buffPos = data.buffPos;
            buffs.Add(buff);
            Added?.Invoke(buff);
        }

        StatsChanged?.Invoke();
    }

    // 상태이상. id 는 타입 이름을 쓴다. 이미 걸려 있으면 남은 시간이 더 짧을 때만 갱신한다.
    // 새로 걸렸으면 true.
    public bool AddDeBuff(EBuffType type, float time, int count, Action endAction = null,
                          float tickInterval = 0, float firstTick = 0, Action tickAction = null)
    {
        var exist = Find(type.ToString());
        if (exist != null)
        {
            Refresh(exist, time, count);
            return false;
        }

        var buff = Create(type.ToString(), type, 0, time, count, endAction);
        buff.tickInterval = tickInterval;
        buff.nextTickTime = firstTick;
        buff.tickAction = tickAction;
        buffs.Add(buff);
        Added?.Invoke(buff);
        return true;
    }

    public void Remove(string buffId)
    {
        var buff = Find(buffId);
        if (buff == null)
            return;

        buffs.Remove(buff);
        Removed?.Invoke(buff);
        StatsChanged?.Invoke();
    }

    // 횟수형 버프를 한 번 소모한다
    public void CountDown(string buffId)
    {
        var buff = Find(buffId);
        if (buff != null)
            buff.currentCount -= 1;
    }

    public void Clear()
    {
        foreach (var buff in buffs)
            Removed?.Invoke(buff);

        buffs.Clear();
        shields.Clear();
        TotalShield = 0;
        ShieldChanged?.Invoke(false);
        StatsChanged?.Invoke();
    }

    public void Tick(float deltaTime)
    {
        TickShields(deltaTime);
        TickBuffs(deltaTime);
    }

    // 실드 추가. 같은 출처의 실드는 덮어쓰고, 다른 출처는 따로 쌓인다.
    public void AddShield(string sourceId, int amount, float duration, int priority = 0, Action endAction = null)
    {
        if (amount <= 0)
            return;

        var exist = shields.Find(x => x.sourceId == sourceId);
        if (exist == null)
        {
            exist = new Shield { sourceId = sourceId };
            shields.Add(exist);
        }

        exist.amount = amount;
        exist.duration = duration;
        exist.currentTime = duration;
        exist.priority = priority;
        exist.endAction = endAction;

        UpdateTotalShield(false);
    }

    // 실드로 먼저 흡수하고 남은 피해를 돌려준다.
    // 소비 순서: 우선순위 → 곧 사라질 실드부터 (무한 실드는 마지막)
    public int ConsumeShield(int damage)
    {
        if (damage <= 0 || shields.Count == 0)
            return damage;

        shields.Sort((a, b) =>
        {
            int p = a.priority.CompareTo(b.priority);
            if (p != 0)
                return p;

            float at = a.duration > 0 ? a.currentTime : float.MaxValue;
            float bt = b.duration > 0 ? b.currentTime : float.MaxValue;
            return at.CompareTo(bt);
        });

        for (int i = 0; i < shields.Count && damage > 0; i++)
        {
            var s = shields[i];
            int absorbed = Mathf.Min(s.amount, damage);
            s.amount -= absorbed;
            damage -= absorbed;
        }

        for (int i = shields.Count - 1; i >= 0; i--)
        {
            if (shields[i].amount > 0)
                continue;

            var s = shields[i];
            shields.RemoveAt(i);
            s.endAction?.Invoke();
        }

        UpdateTotalShield(false);
        return damage;
    }

    private static Buff Create(string id, EBuffType type, int value, float time, int count, Action endAction)
    {
        return new Buff
        {
            buffId = id,
            buffType = type,
            buffValue = value,
            buffTime = time,
            currentTime = time,
            buffCount = count,
            currentCount = count,
            endAction = endAction,
        };
    }

    private static void Refresh(Buff buff, float time, int count)
    {
        if (buff.currentTime >= time)
            return;

        buff.buffTime = time;
        buff.currentTime = time;
        buff.buffCount = count;
        buff.currentCount = count;
    }

    private void TickBuffs(float deltaTime)
    {
        expired.Clear();

        foreach (var buff in buffs)
        {
            if (buff.buffTime > 0)
            {
                if (buff.currentTime > 0)
                {
                    buff.currentTime -= deltaTime;

                    if (buff.tickInterval > 0)
                    {
                        buff.nextTickTime -= deltaTime;
                        if (buff.nextTickTime <= 0)
                        {
                            buff.tickAction?.Invoke();
                            buff.nextTickTime = buff.tickInterval;
                        }
                    }
                }
                else
                {
                    buff.currentTime = 0;
                    expired.Add(buff);
                }
            }
            else if (buff.buffCount > 0 && buff.currentCount == 0)
            {
                expired.Add(buff);
            }
        }

        foreach (var buff in expired)
        {
            buffs.Remove(buff);
            Removed?.Invoke(buff);
            Expired?.Invoke(buff);
            buff.endAction?.Invoke();
            StatsChanged?.Invoke();
        }
    }

    private void TickShields(float deltaTime)
    {
        if (shields.Count == 0)
            return;

        bool expiredByTime = false;
        for (int i = shields.Count - 1; i >= 0; i--)
        {
            var s = shields[i];

            if (s.amount <= 0)
            {
                shields.RemoveAt(i);
                s.endAction?.Invoke();
                continue;
            }

            if (s.duration <= 0)
                continue;

            s.currentTime -= deltaTime;
            if (s.currentTime <= 0)
            {
                shields.RemoveAt(i);
                s.endAction?.Invoke();
                expiredByTime = true;
            }
        }

        UpdateTotalShield(expiredByTime);
    }

    private void UpdateTotalShield(bool expiredByTime)
    {
        int total = 0;
        foreach (var s in shields)
            total += s.amount;

        if (total == TotalShield && !expiredByTime)
            return;

        TotalShield = total;
        ShieldChanged?.Invoke(expiredByTime);
    }
}
