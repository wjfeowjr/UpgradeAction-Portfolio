// 애니메이션별 행동 규칙 (Animations.json)
// 이 애니메이션 도중 방향을 바꿀 수 있는지, 움직일 수 있는지, 몇 % 속도로 움직이는지.

using System;
using System.Collections.Generic;

[Serializable]
public struct ActionRule
{
    public bool canFlip;
    public bool canMove;
    public float moveRatio; // 이동 속도 %

    public static readonly ActionRule Locked = new ActionRule();
}

public class PlayerActionRules
{
    private readonly Dictionary<string, ActionRule> origins = new Dictionary<string, ActionRule>();
    private readonly Dictionary<string, ActionRule> rules = new Dictionary<string, ActionRule>();

    public void Init(IReadOnlyList<AnimationsData> table, string casterId)
    {
        origins.Clear();
        rules.Clear();

        foreach (var data in table)
        {
            if (data.caster != AnimNames.AllCaster && data.caster != casterId)
                continue;

            // 같은 id 가 여러 줄이면 먼저 나온 것을 쓴다
            if (origins.ContainsKey(data.id))
                continue;

            var rule = new ActionRule { canFlip = data.canFlip, canMove = data.canMove, moveRatio = data.moveRatio };
            origins[data.id] = rule;
            rules[data.id] = rule;
        }
    }

    // 등록되지 않은 애니메이션은 이동·방향전환 불가
    public ActionRule Get(string animId)
    {
        if (animId != null && rules.TryGetValue(animId, out var rule))
            return rule;

        return ActionRule.Locked;
    }

    // "이동 가능" 특성: 해당 애니메이션 도중 지정한 % 속도로 움직일 수 있다
    public void ApplyAttributes(ISkillAttributeQuery attributes)
    {
        foreach (var pair in origins)
        {
            var rule = pair.Value;
            foreach (var upgrade in attributes.GetUpgrades(pair.Key))
            {
                if (upgrade.upgradeId != AttributeIds.CanMove)
                    continue;

                rule.canMove = true;
                rule.moveRatio = upgrade.upgradeValue;
            }
            rules[pair.Key] = rule;
        }
    }
}
