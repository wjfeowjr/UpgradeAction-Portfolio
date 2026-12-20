// 플레이어가 쓸 수 있는 스킬의 런타임 상태 (쿨타임, 시전 속도, 아머, 버프 수치)
// Skill.json 에서 caster 가 All 이거나 이 캐릭터인 스킬만 담는다.
// 원본을 따로 들고 있어 특성이 바뀌면 원본에서 다시 계산한다.

using System;
using System.Collections.Generic;
using UnityEngine;

public static class SkillTypes
{
    public const string Dash = "Dash";
    public const string Skill = "Skill";
    public const string Potion = "Potion";
    public const string Change = "Change";
}

[Serializable]
public class PlayerSkillState
{
    public string id;
    public string type;
    public SkillCooldown cooldown;
    public List<string> buffNames = new List<string>();
    public List<int> buffValues = new List<int>();
    public float buffTime;
    public int buffCount;
    public float skillSpeed;
    public EBodyType armor;

    public static PlayerSkillState From(SkillData data)
    {
        var state = new PlayerSkillState
        {
            id = data.id,
            type = data.type,
            cooldown = SkillCooldown.Parse(data.coolTime),
            buffTime = data.buffTime,
            buffCount = data.buffCount,
            skillSpeed = data.skillSpeed,
            armor = TableParse.Enum<EBodyType>(data.skillArmor),
        };

        foreach (string name in (data.buffName ?? string.Empty).Split(';'))
        {
            if (!string.IsNullOrWhiteSpace(name))
                state.buffNames.Add(name);
        }

        foreach (string value in (data.buffValue ?? string.Empty).Split(';'))
            state.buffValues.Add(TableParse.Int(value));

        return state;
    }

    public PlayerSkillState Clone()
    {
        var clone = (PlayerSkillState)MemberwiseClone();
        clone.cooldown = cooldown.Clone();
        clone.buffNames = new List<string>(buffNames);
        clone.buffValues = new List<int>(buffValues);
        return clone;
    }
}

[Serializable]
public class PlayerSkillBook
{
    [SerializeField] private List<PlayerSkillState> skills = new List<PlayerSkillState>();

    private readonly Dictionary<string, PlayerSkillState> origins = new Dictionary<string, PlayerSkillState>();
    private readonly Dictionary<string, PlayerSkillState> byId = new Dictionary<string, PlayerSkillState>();

    public IReadOnlyList<PlayerSkillState> Skills => skills;

    public void Init(IReadOnlyList<SkillData> table, string casterId)
    {
        skills.Clear();
        origins.Clear();
        byId.Clear();

        foreach (var data in table)
        {
            if (data.caster != AnimNames.AllCaster && data.caster != casterId)
                continue;

            var origin = PlayerSkillState.From(data);
            origins[origin.id] = origin;

            var state = origin.Clone();
            skills.Add(state);
            byId[state.id] = state;
        }
    }

    public PlayerSkillState Get(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        return byId.TryGetValue(id, out var state) ? state : null;
    }

    // 파티 공용 쿨타임(교체 · 포션)을 다른 캐릭터에게서 이어받는다
    public void CopyCooldownFrom(PlayerSkillBook other, string id)
    {
        var mine = Get(id);
        var theirs = other.Get(id);
        if (mine != null && theirs != null)
            mine.cooldown = theirs.cooldown.Clone();
    }

    public void Tick(float deltaTime)
    {
        foreach (var skill in skills)
            skill.cooldown.Tick(deltaTime);
    }

    public void ResetCooldowns()
    {
        foreach (var skill in skills)
            skill.cooldown.Reset();
    }

    // 특성을 반영해 원본에서 다시 계산한다. 진행 중인 쿨타임은 가능한 한 유지한다.
    public void ApplyAttributes(ISkillAttributeQuery attributes)
    {
        foreach (var skill in skills)
        {
            var origin = origins[skill.id];
            bool wasReady = skill.cooldown.IsReady;

            skill.cooldown = RebuildCooldown(skill.cooldown, origin.cooldown, attributes.GetUpgrades(skill.id), wasReady);
            skill.buffTime = origin.buffTime;
            skill.buffCount = origin.buffCount;
            skill.skillSpeed = origin.skillSpeed;
            skill.armor = origin.armor;

            foreach (string passive in attributes.GetCasterPassives(skill.id))
            {
                if (passive == AttributeIds.SuperArmor)
                    skill.armor = EBodyType.SuperArmor;
            }

            foreach (var upgrade in attributes.GetUpgrades(skill.id))
            {
                if (upgrade.upgradeId == AttributeIds.SpeedUp)
                    skill.skillSpeed += skill.skillSpeed * upgrade.upgradeValue * 0.01f;
                else if (upgrade.upgradeId == AttributeIds.BuffCountUp)
                    skill.buffCount += upgrade.upgradeValue;
            }
        }
    }

    // 쿨타임 감소·증가는 스택형이면 스택 쿨타임에, 아니면 기본 쿨타임에 적용한다.
    // 스택 증가 특성은 일반형 스킬을 스택형으로 바꾼다 (기본 쿨타임이 스택 쿨타임이 된다).
    private static SkillCooldown RebuildCooldown(SkillCooldown current, SkillCooldown origin,
                                                 IReadOnlyList<AttributeUpgrade> upgrades, bool wasReady)
    {
        var rebuilt = origin.Clone();

        foreach (var upgrade in upgrades)
        {
            switch (upgrade.upgradeId)
            {
                case AttributeIds.CoolTimeReduce:
                    if (rebuilt.isStack) rebuilt.stackCoolTime -= upgrade.upgradeValue;
                    else rebuilt.coolTime -= upgrade.upgradeValue;
                    break;
                case AttributeIds.CoolTimeIncrease:
                    if (rebuilt.isStack) rebuilt.stackCoolTime += upgrade.upgradeValue;
                    else rebuilt.coolTime += upgrade.upgradeValue;
                    break;
                case AttributeIds.StackUp:
                    if (!rebuilt.isStack)
                    {
                        rebuilt.isStack = true;
                        rebuilt.stackCoolTime = rebuilt.coolTime;
                        rebuilt.coolTime = 0.1f;
                        rebuilt.maxStack = 1;
                    }
                    rebuilt.maxStack += upgrade.upgradeValue;
                    break;
            }
        }

        // 진행 상태 이어받기: 다 찬 상태였으면 다 찬 상태로, 아니면 진행 시간만 옮긴다
        if (wasReady)
        {
            rebuilt.Reset();
        }
        else
        {
            rebuilt.current = Mathf.Min(current.current, rebuilt.coolTime);
            rebuilt.stack = rebuilt.isStack ? Mathf.Min(current.isStack ? current.stack : 0, rebuilt.maxStack) : 0;
            rebuilt.stackCurrent = rebuilt.isStack ? Mathf.Min(current.isStack ? current.stackCurrent : current.current, rebuilt.stackCoolTime) : 0;
        }

        return rebuilt;
    }
}
