// 배운 특성을 스킬 · 공격 · 투사체에 알려 준다
// id 는 스킬 id(Berserker_Crash) 이거나 그 스킬이 만드는 오브젝트 id(Berserker_Crash_Object ...) 다.
//  - 스킬 id  = id 의 앞 두 마디 (Berserker_Crash)
//  - 대상 id  = id 의 앞 세 마디 (Berserker_FireStrike_Big)
// 패시브 · 추가 오브젝트 · 수치: 그 대상에만 붙는 특성 + 스킬 전체에 붙는 특성
// 시전자 패시브 · 버프 · 디버프: 그 스킬의 특성 전부

using System.Collections.Generic;

public class OwnedSkillAttributes : ISkillAttributeQuery
{
    private readonly SkillAttributeCatalog catalog;
    private readonly ISkillProgression progression;

    public OwnedSkillAttributes(SkillAttributeCatalog catalog, ISkillProgression progression)
    {
        this.catalog = catalog;
        this.progression = progression;
    }

    public bool Has(string skillId, string attributeId) => progression.HasAttribute(skillId, attributeId);

    public IReadOnlyList<string> GetPassives(string id)
    {
        var result = new List<string>();
        foreach (var info in TargetAndOwn(id))
            result.AddRange(info.Passives);
        return result;
    }

    public IReadOnlyList<string> GetCasterPassives(string skillId)
    {
        var result = new List<string>();
        foreach (var info in OwnedOfSkill(skillId))
            result.AddRange(info.Passives);
        return result;
    }

    public IReadOnlyList<AttributeUpgrade> GetUpgrades(string id)
    {
        var result = new List<AttributeUpgrade>();
        foreach (var info in TargetAndOwn(id))
            result.AddRange(info.Upgrades);
        return result;
    }

    public IReadOnlyList<AttributeBuff> GetBuffs(string id)
    {
        var result = new List<AttributeBuff>();
        foreach (var info in OwnedOfSkill(SkillIdOf(id)))
        {
            if (!string.IsNullOrWhiteSpace(info.BuffId))
                result.Add(new AttributeBuff { buffId = info.BuffId, buffTime = info.BuffTime, buffValue = info.BuffValue });
        }
        return result;
    }

    public IReadOnlyList<AttributeBuff> GetDeBuffs(string id)
    {
        var result = new List<AttributeBuff>();
        foreach (var info in OwnedOfSkill(SkillIdOf(id)))
        {
            if (!string.IsNullOrWhiteSpace(info.DeBuffId))
                result.Add(new AttributeBuff { buffId = info.DeBuffId, buffTime = info.BuffTime, buffValue = info.BuffValue });
        }
        return result;
    }

    public IReadOnlyList<AttributeAddObject> GetAddObjects(string id)
    {
        var result = new List<AttributeAddObject>();
        foreach (var info in TargetAndOwn(id))
        {
            if (info.AddObject.HasValue)
                result.Add(info.AddObject.Value);
        }
        return result;
    }

    // 그 대상에만 붙는 특성 → 스킬 전체에 붙는 특성 순서 (배운 것만)
    private IEnumerable<SkillAttributeInfo> TargetAndOwn(string id)
    {
        string skillId = SkillIdOf(id);
        foreach (var info in catalog.OfTarget(Prefix(id, 3)))
        {
            if (progression.HasAttribute(skillId, info.Id))
                yield return info;
        }
        foreach (var info in catalog.OwnOf(skillId))
        {
            if (progression.HasAttribute(skillId, info.Id))
                yield return info;
        }
    }

    private IEnumerable<SkillAttributeInfo> OwnedOfSkill(string skillId)
    {
        foreach (var info in catalog.OfSkill(skillId))
        {
            if (progression.HasAttribute(skillId, info.Id))
                yield return info;
        }
    }

    private static string SkillIdOf(string id) => Prefix(id, 2);

    // '_' 로 나눈 앞 count 마디 (마디가 적으면 그대로)
    private static string Prefix(string id, int count)
    {
        if (string.IsNullOrEmpty(id))
            return id;

        int index = -1;
        for (int i = 0; i < count; i++)
        {
            index = id.IndexOf('_', index + 1);
            if (index < 0)
                return id;
        }
        return id.Substring(0, index);
    }
}
