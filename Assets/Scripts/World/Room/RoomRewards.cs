// 방에서 줍는 보상 (스킬 · 특성 포인트 · 포션 · 아이템 · 유물 · 골드)
// 보상을 해당 서비스에 넣고, 획득 알림(PickupChannel)과 획득 이펙트를 낸다.
// 저장과 "처음 얻었을 때" 안내 연출은 Room 이 맡는다.
using UnityEngine;

public class RoomRewards
{
    private const int GoldNameTalk = 99000;
    private const int AttributeNameTalk = 99001;

    private readonly GameTables tables;
    private readonly ILocalization localization;
    private readonly PickupChannel pickups;
    private readonly IWallet wallet;
    private readonly IItemInventory items;
    private readonly IRelicInventory relics;
    private readonly ISkillProgression skills;
    private readonly IPlayerParty party;
    private readonly IObjectPool pool;

    public RoomRewards()
    {
        tables = Services.Get<GameTables>();
        localization = Services.Get<ILocalization>();
        pickups = Services.Get<PickupChannel>();
        wallet = Services.Get<IWallet>();
        items = Services.Get<IItemInventory>();
        relics = Services.Get<IRelicInventory>();
        skills = Services.Get<ISkillProgression>();
        party = Services.Get<IPlayerParty>();
        pool = Services.Get<IObjectPool>();
    }

    // 스킬은 그 스킬을 쓰는 캐릭터가 배운다. 이미 가진 스킬이어도 알림은 띄운다.
    public void Skill(string skillId)
    {
        var skill = tables.GetSkill(skillId);
        if (skill == null)
        {
            Debug.LogError($"[RoomRewards] 스킬 {skillId} 가 Skill.json 에 없습니다.");
            return;
        }

        skills.LearnSkill(skill.caster, skillId);
        var player = party.Current;
        if (player)
            player.SpawnEffect(ConstValues.GetSkillExplosion, player.CenterPos.position);
        pickups.RaiseAcquired(skillId, localization.GetTalk(skill.talk), 1);
    }

    public void AttributePoint(int count)
    {
        skills.AddPoint(count);
        pickups.RaiseAcquired(ConstValues.AttributePoint, localization.GetTalk(AttributeNameTalk), count);
    }

    // 포션은 알림 대신 Room 이 안내 문구를 띄운다
    public void Potion() => Services.Get<IPotionUpgrade>().Add();

    public void Item(string itemId, int count)
    {
        items.Add(itemId, count);
        pickups.RaiseAcquired(itemId, ItemName(itemId), count);
    }

    public void Relic(string relicId)
    {
        relics.Acquire(relicId);
        pickups.RaiseAcquired(relicId, ItemName(relicId), 1);
    }

    // 상자에서 나온 골드: 터지는 이펙트와 날아가는 골드를 보여 준다
    public void Gold(int count, Vector2 position)
    {
        if (count <= 0)
            return;

        wallet.Add(count);
        var player = party.Current;
        if (player)
            player.SpawnEffect(ConstValues.BangEffect, position);
        pool.Spawn(ConstValues.FollowGold, position);
        pickups.RaiseAcquired(ConstValues.Gold, localization.GetTalk(GoldNameTalk), count);
    }

    // 금덩이(GoldObject)를 쳐서 떨어진 골드: 날아가는 골드만 보여 준다 (알림 없음)
    public void GoldPiece(int count, Vector2 position)
    {
        if (count <= 0)
            return;

        wallet.Add(count);
        pool.Spawn(ConstValues.FollowGold, position);
    }

    private string ItemName(string itemId)
    {
        var item = tables.GetItem(itemId);
        return item != null ? localization.GetTalk(item.name) : itemId;
    }
}
