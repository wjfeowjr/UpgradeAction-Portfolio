// 스킬 쿨타임
// 일반형: coolTime 이 지나면 사용 가능.
// 스택형: 스택이 1 이상이고 짧은 coolTime 이 지나면 사용 가능. 스택은 stackCoolTime 마다 하나씩 찬다.
// Skill.json 의 coolTime 은 "기본" 또는 "기본;스택 쿨타임;최대 스택" 형식이다.

using System;
using UnityEngine;

[Serializable]
public class SkillCooldown
{
    public float coolTime;
    public float current;

    public bool isStack;
    public float stackCoolTime;
    public float stackCurrent;
    public int maxStack;
    public int stack;

    public static SkillCooldown Parse(string text)
    {
        var parts = (text ?? string.Empty).Split(';');
        var cooldown = new SkillCooldown { coolTime = TableParse.Float(parts[0]) };

        if (parts.Length > 1)
        {
            cooldown.isStack = true;
            cooldown.stackCoolTime = TableParse.Float(parts[1]);
            cooldown.maxStack = parts.Length > 2 ? TableParse.Int(parts[2]) : 0;
        }

        cooldown.Reset();
        return cooldown;
    }

    public SkillCooldown Clone() => (SkillCooldown)MemberwiseClone();

    public bool IsReady => current >= coolTime && (!isStack || stack >= 1);

    public void Tick(float deltaTime)
    {
        current = Mathf.Min(coolTime, current + deltaTime);

        if (!isStack || stackCoolTime <= 0 || stack >= maxStack)
            return;

        stackCurrent += deltaTime;
        if (stackCurrent < stackCoolTime)
            return;

        stack += 1;
        if (stack < maxStack)
            stackCurrent = 0;
    }

    public void Use()
    {
        current = 0;
        if (!isStack)
            return;

        // 스택이 가득 찬 상태에서 쓰면 그때부터 충전을 시작한다
        if (stack == maxStack)
            stackCurrent = 0;
        stack -= 1;
    }

    // 즉시 사용 가능 상태로
    public void Reset()
    {
        current = coolTime;
        if (!isStack)
            return;

        stackCurrent = stackCoolTime;
        stack = maxStack;
    }

    // 최대 스택 변경 (포션 개수 등)
    public void SetMaxStack(int value)
    {
        maxStack = value;
        stack = value;
    }
}
