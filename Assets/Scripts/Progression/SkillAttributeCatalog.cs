// 스킬 특성 정적 데이터 (SkillAttribute.json 을 읽기 쉬운 형태로 펼치고, id · 스킬 · 대상 오브젝트로 색인)
// 같은 키의 특성은 표에 적힌 순서를 지킨다 (특성 화면의 칸 순서).

using System;
using System.Collections.Generic;

public class SkillAttributeInfo
{
    public string Id { get; }
    public string Skill { get; }
    public string TargetObject { get; }      // 비어 있으면 스킬 본체(와 파생 오브젝트 전부)에 붙는다
    public int Cost { get; }
    public IReadOnlyList<string> Passives { get; }
    public AttributeAddObject? AddObject { get; }
    public IReadOnlyList<AttributeUpgrade> Upgrades { get; }
    public string BuffId { get; }
    public string DeBuffId { get; }
    public float BuffTime { get; }
    public int BuffValue { get; }
    public int ObjectCount { get; }
    public int Talk { get; }
    public int ExplainTalk { get; }
    public bool FirstLock { get; }

    public SkillAttributeInfo(SkillAttributeData data)
    {
        Id = data.id;
        Skill = data.skill;
        TargetObject = data.targetObject ?? string.Empty;
        Cost = data.cost;
        Passives = Split(data.passiveId);
        BuffId = data.buffId;
        DeBuffId = data.deBuffId;
        BuffTime = data.buffTime;
        BuffValue = data.buffValue;
        ObjectCount = TableParse.Int(data.objectCount, 0, data.id);
        Talk = data.talk;
        ExplainTalk = data.explainTalk;
        FirstLock = data.firstLock != 0;

        if (!string.IsNullOrWhiteSpace(data.addObjectId))
        {
            AddObject = new AttributeAddObject
            {
                addObjectId = data.addObjectId,
                objectId = data.objectId,
                objectCount = ObjectCount,
            };
        }

        var upgradeIds = Split(data.upgradeId);
        var upgradeValues = Split(data.upgradeValue);
        var upgrades = new List<AttributeUpgrade>(upgradeIds.Count);
        for (int i = 0; i < upgradeIds.Count; i++)
        {
            upgrades.Add(new AttributeUpgrade
            {
                upgradeId = upgradeIds[i],
                upgradeValue = i < upgradeValues.Count ? TableParse.Int(upgradeValues[i], 0, data.id) : 0,
            });
        }
        Upgrades = upgrades;
    }

    private static IReadOnlyList<string> Split(string text)
    {
        return string.IsNullOrWhiteSpace(text)
            ? Array.Empty<string>()
            : text.Split(';', StringSplitOptions.RemoveEmptyEntries);
    }
}

public class SkillAttributeCatalog
{
    private static readonly IReadOnlyList<SkillAttributeInfo> Empty = Array.Empty<SkillAttributeInfo>();

    private readonly Dictionary<string, SkillAttributeInfo> byId = new Dictionary<string, SkillAttributeInfo>();
    private readonly Dictionary<string, List<SkillAttributeInfo>> bySkill = new Dictionary<string, List<SkillAttributeInfo>>();
    private readonly Dictionary<string, List<SkillAttributeInfo>> byTarget = new Dictionary<string, List<SkillAttributeInfo>>();
    private readonly Dictionary<string, List<SkillAttributeInfo>> skillOwn = new Dictionary<string, List<SkillAttributeInfo>>();

    public IEnumerable<SkillAttributeInfo> All => byId.Values;

    public SkillAttributeCatalog(IEnumerable<SkillAttributeData> rows)
    {
        foreach (var row in rows)
        {
            if (string.IsNullOrEmpty(row.id) || byId.ContainsKey(row.id))
                continue;

            var info = new SkillAttributeInfo(row);
            byId.Add(info.Id, info);
            AddTo(bySkill, info.Skill, info);

            if (string.IsNullOrEmpty(info.TargetObject))
                AddTo(skillOwn, info.Skill, info);
            else
                AddTo(byTarget, info.TargetObject, info);
        }
    }

    public SkillAttributeInfo Get(string id) => id != null && byId.TryGetValue(id, out var info) ? info : null;

    // 이 스킬의 특성 전부 (특성 화면 · 시전자 패시브 · 버프)
    public IReadOnlyList<SkillAttributeInfo> OfSkill(string skillId) => Lookup(bySkill, skillId);

    // 특정 공격 오브젝트에만 붙는 특성
    public IReadOnlyList<SkillAttributeInfo> OfTarget(string targetId) => Lookup(byTarget, targetId);

    // 대상 오브젝트가 없는, 스킬 전체에 붙는 특성
    public IReadOnlyList<SkillAttributeInfo> OwnOf(string skillId) => Lookup(skillOwn, skillId);

    private static IReadOnlyList<SkillAttributeInfo> Lookup(Dictionary<string, List<SkillAttributeInfo>> index, string key)
    {
        return key != null && index.TryGetValue(key, out var list) ? list : Empty;
    }

    private static void AddTo(Dictionary<string, List<SkillAttributeInfo>> index, string key, SkillAttributeInfo info)
    {
        if (string.IsNullOrEmpty(key))
            return;

        if (!index.TryGetValue(key, out var list))
        {
            list = new List<SkillAttributeInfo>();
            index.Add(key, list);
        }
        list.Add(info);
    }
}
