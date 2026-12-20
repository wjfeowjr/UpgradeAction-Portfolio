// 스킬 특성(강화) 조회
// 스킬·공격·투사체가 "이 특성을 가지고 있는가", "어떤 수치가 붙었는가"를 묻는 창구.
// 게임에서는 배운 특성을 돌려주는 OwnedSkillAttributes 가, 특성이 없는 상황(테스트 등)에는 NoSkillAttributes 가 쓰인다.

using System.Collections.Generic;

public struct AttributeUpgrade
{
    public string upgradeId;   // DamageUp, SizeUp, CoolTimeReduce ...
    public int upgradeValue;
}

public struct AttributeBuff
{
    public string buffId;
    public int buffValue;
    public float buffTime;
}

public struct AttributeAddObject
{
    public string addObjectId; // ExplosionObject ...
    public string objectId;
    public int objectCount;
}

public interface ISkillAttributeQuery
{
    bool Has(string skillId, string attributeId);

    // id 는 스킬 id 또는 그 스킬이 만드는 공격/오브젝트 id (예: Berserker_FireStrike_Object)
    IReadOnlyList<string> GetPassives(string id);
    IReadOnlyList<string> GetCasterPassives(string skillId);
    IReadOnlyList<AttributeUpgrade> GetUpgrades(string id);
    IReadOnlyList<AttributeBuff> GetBuffs(string id);
    IReadOnlyList<AttributeBuff> GetDeBuffs(string id);
    IReadOnlyList<AttributeAddObject> GetAddObjects(string id);
}

public class NoSkillAttributes : ISkillAttributeQuery
{
    public bool Has(string skillId, string attributeId) => false;

    public IReadOnlyList<string> GetPassives(string id) => System.Array.Empty<string>();
    public IReadOnlyList<string> GetCasterPassives(string skillId) => System.Array.Empty<string>();
    public IReadOnlyList<AttributeUpgrade> GetUpgrades(string id) => System.Array.Empty<AttributeUpgrade>();
    public IReadOnlyList<AttributeBuff> GetBuffs(string id) => System.Array.Empty<AttributeBuff>();
    public IReadOnlyList<AttributeBuff> GetDeBuffs(string id) => System.Array.Empty<AttributeBuff>();
    public IReadOnlyList<AttributeAddObject> GetAddObjects(string id) => System.Array.Empty<AttributeAddObject>();
}
