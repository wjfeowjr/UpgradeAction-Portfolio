// 플레이어 자원 (캐릭터마다 다른 게이지). 공격이 적중하면 차오르고, 패시브가 읽고 쓴다.
// 최대치는 Player.json 의 resource. 비활성 캐릭터인지 같은 판단은 Player 가 한다.

using System;
using UnityEngine;

[Serializable]
public class PlayerResource
{
    [SerializeField] private int current;
    [SerializeField] private int max;

    public int Current => current;
    public int Max => max;

    public event Action Changed;

    public void Init(int maxValue)
    {
        max = maxValue;
        current = 0;
    }

    // 최대치를 넘지 않게 더한다. 더하지 않았으면 false
    public bool Gain(int amount)
    {
        if (amount <= 0)
            return false;

        current = Mathf.Min(max, current + amount);
        Changed?.Invoke();
        return true;
    }

    // 패시브가 자원을 직접 정할 때
    public void Set(int value)
    {
        current = value;
        Changed?.Invoke();
    }
}
