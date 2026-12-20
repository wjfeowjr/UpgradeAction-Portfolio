// 캐릭터 성장: 가진 스킬, 스킬 슬롯, 특성 포인트, 배운 특성, 특성 잠금
// - 스킬 슬롯(스킬 1~4 키)은 배운 순서대로 비어 있는 가장 앞 칸에 들어간다. 대시 · 더미 스킬은 슬롯에 넣지 않는다.
//   캐릭터 창에서 다른 칸으로 옮길 수 있다 (MoveSlot). 옮길 칸에 다른 스킬이 있으면 서로 바꾼다.
// - 특성 포인트는 캐릭터마다 따로 쓴다. 포인트를 얻으면 모든 캐릭터가 같이 받는다.
// - 특성은 배운 스킬에만 붙일 수 있고, 잠긴 특성(firstLock)은 풀리기 전까지 살 수 없다.
// - 세이브의 progress 섹션을 읽고 쓴다 (ISaveParticipant).
// 바뀌면 Changed 가 발생하고, 플레이어는 이를 받아 스킬 · 행동 규칙에 특성을 다시 반영한다.

using System;
using System.Collections.Generic;

[Serializable]
public class SkillProgress
{
    public string skillId;
    public List<string> attributes = new List<string>();
}

[Serializable]
public class PlayerProgress
{
    public string playerId;
    public int attributePoint;
    public List<SkillProgress> skills = new List<SkillProgress>();
    public List<string> skillSlots = new List<string>(); // 스킬 1~4 키에 장착된 스킬 id (빈 칸은 "")
}

[Serializable]
public class ProgressionData
{
    public int totalAttributePoint;                               // 지금까지 얻은 포인트 (특성 초기화 시 환급 기준)
    public List<PlayerProgress> players = new List<PlayerProgress>();
    public List<string> unlockedAttributes = new List<string>();  // 잠금이 풀린 firstLock 특성
}

public enum EAttributeChange
{
    Done,
    Locked,        // 잠긴 특성
    NotEnoughPoint,
    NotOwned,      // 배우지 않은 스킬
}

public interface ISkillProgression
{
    event Action Changed;

    int GetPoint(string playerId);
    bool OwnsSkill(string playerId, string skillId);

    // 스킬 1~4 키에 장착된 스킬 id (빈 칸은 빈 문자열)
    IReadOnlyList<string> GetSlots(string playerId);
    // 슬롯에 넣을 수 있는 스킬인가 (가진 스킬이고 type 이 Skill)
    bool CanEquip(string playerId, string skillId);
    // 스킬을 slot 칸으로 옮긴다. 그 칸의 스킬은 원래 칸으로 간다 (원래 칸이 없으면 빠진다). 바뀐 것이 없으면 false.
    bool MoveSlot(string playerId, string skillId, int slot);
    bool HasAttribute(string skillId, string attributeId);
    bool IsLocked(string attributeId);

    EAttributeChange Buy(string playerId, string skillId, string attributeId);
    bool Sell(string playerId, string skillId, string attributeId);

    void AddPoint(int point);
    void Unlock(string attributeId);
    // 이미 가진 스킬이면 false
    bool LearnSkill(string playerId, string skillId);

    // 캐릭터의 처음 스킬 (프리팹의 처음 스킬과 대시). 이미 가진 것은 건너뛴다.
    void RegisterDefaults(string playerId, IEnumerable<string> skillIds);
}

public class SkillProgression : ISkillProgression, ISaveParticipant
{
    private const string SlotSkillType = "Skill"; // Skill.json 의 type. 대시(Dash) · 더미(Dummy) 는 슬롯에 넣지 않는다.

    private static readonly int SlotCount = InputNames.SkillSlots.Length;
    private static readonly string[] NoSlots = new string[SlotCount];

    private readonly SkillAttributeCatalog catalog;
    private readonly GameTables tables;
    private ProgressionData data = new ProgressionData();

    public event Action Changed;

    public SkillProgression(SkillAttributeCatalog catalog, GameTables tables)
    {
        this.catalog = catalog;
        this.tables = tables;
    }

    public int GetPoint(string playerId) => Find(playerId)?.attributePoint ?? 0;

    public bool OwnsSkill(string playerId, string skillId) => FindSkill(Find(playerId), skillId) != null;

    public IReadOnlyList<string> GetSlots(string playerId)
    {
        var player = Find(playerId);
        return player != null ? Slots(player) : NoSlots;
    }

    public bool CanEquip(string playerId, string skillId) => OwnsSkill(playerId, skillId) && IsSlotSkill(skillId);

    public bool MoveSlot(string playerId, string skillId, int slot)
    {
        var player = Find(playerId);
        if (player == null || slot < 0 || slot >= SlotCount || !CanEquip(playerId, skillId))
            return false;

        var slots = Slots(player);
        int from = slots.IndexOf(skillId);
        if (from == slot)
            return false;

        if (from >= 0)
            slots[from] = slots[slot];
        slots[slot] = skillId;
        Changed?.Invoke();
        return true;
    }

    // 스킬 id 는 캐릭터마다 다르므로 모든 캐릭터에서 찾는다
    public bool HasAttribute(string skillId, string attributeId)
    {
        foreach (var player in data.players)
        {
            var skill = FindSkill(player, skillId);
            if (skill != null)
                return skill.attributes.Contains(attributeId);
        }
        return false;
    }

    public bool IsLocked(string attributeId)
    {
        var info = catalog.Get(attributeId);
        return info != null && info.FirstLock && !data.unlockedAttributes.Contains(attributeId);
    }

    public EAttributeChange Buy(string playerId, string skillId, string attributeId)
    {
        var player = Find(playerId);
        var skill = FindSkill(player, skillId);
        var info = catalog.Get(attributeId);
        if (skill == null || info == null)
            return EAttributeChange.NotOwned;
        if (IsLocked(attributeId))
            return EAttributeChange.Locked;
        if (skill.attributes.Contains(attributeId))
            return EAttributeChange.Done;
        if (player.attributePoint < info.Cost)
            return EAttributeChange.NotEnoughPoint;

        skill.attributes.Add(attributeId);
        player.attributePoint -= info.Cost;
        Changed?.Invoke();
        return EAttributeChange.Done;
    }

    // 판 특성의 포인트는 돌려받는다
    public bool Sell(string playerId, string skillId, string attributeId)
    {
        var player = Find(playerId);
        var skill = FindSkill(player, skillId);
        var info = catalog.Get(attributeId);
        if (skill == null || info == null || !skill.attributes.Remove(attributeId))
            return false;

        player.attributePoint += info.Cost;
        Changed?.Invoke();
        return true;
    }

    public void AddPoint(int point)
    {
        data.totalAttributePoint += point;
        foreach (var player in data.players)
            player.attributePoint += point;
        Changed?.Invoke();
    }

    public void Unlock(string attributeId)
    {
        if (data.unlockedAttributes.Contains(attributeId))
            return;

        data.unlockedAttributes.Add(attributeId);
        Changed?.Invoke();
    }

    public bool LearnSkill(string playerId, string skillId)
    {
        var player = Find(playerId) ?? AddPlayer(playerId);
        if (FindSkill(player, skillId) != null)
            return false;

        AddSkill(player, skillId);
        Changed?.Invoke();
        return true;
    }

    // 처음 스킬은 항상 가진다. 기록이 이미 있어도(합류 전에 다른 스킬을 배운 경우) 빠진 것만 더한다.
    public void RegisterDefaults(string playerId, IEnumerable<string> skillIds)
    {
        var player = Find(playerId) ?? AddPlayer(playerId);
        foreach (string skillId in skillIds)
        {
            if (!string.IsNullOrEmpty(skillId) && FindSkill(player, skillId) == null)
                AddSkill(player, skillId);
        }
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        data = new ProgressionData();
        save.progress = data;
        Changed?.Invoke();
    }

    public void OnLoaded(SaveData save)
    {
        data = save.progress ?? new ProgressionData();
        Changed?.Invoke();
    }

    public void OnSaving(SaveData save)
    {
        save.progress = data;
    }

    #endregion

    private PlayerProgress AddPlayer(string playerId)
    {
        // 새로 들어온 캐릭터도 지금까지 얻은 포인트를 받는다
        var player = new PlayerProgress { playerId = playerId, attributePoint = data.totalAttributePoint };
        data.players.Add(player);
        return player;
    }

    private void AddSkill(PlayerProgress player, string skillId)
    {
        // 슬롯을 먼저 맞춰 둔다 (예전 세이브면 이 스킬을 더하기 전의 스킬로 채운다)
        var slots = Slots(player);
        player.skills.Add(new SkillProgress { skillId = skillId });
        if (!IsSlotSkill(skillId))
            return;

        int empty = slots.FindIndex(string.IsNullOrEmpty);
        if (empty >= 0)
            slots[empty] = skillId;
    }

    // 슬롯이 없는 세이브(슬롯 기능 이전)는 가진 스킬을 배운 순서대로 채운다
    private List<string> Slots(PlayerProgress player)
    {
        if (player.skillSlots != null && player.skillSlots.Count == SlotCount)
            return player.skillSlots;

        player.skillSlots = new List<string>();
        foreach (var skill in player.skills)
        {
            if (player.skillSlots.Count < SlotCount && IsSlotSkill(skill.skillId))
                player.skillSlots.Add(skill.skillId);
        }
        while (player.skillSlots.Count < SlotCount)
            player.skillSlots.Add(string.Empty);
        return player.skillSlots;
    }

    private bool IsSlotSkill(string skillId) => tables.GetSkill(skillId)?.type == SlotSkillType;

    private PlayerProgress Find(string playerId) => data.players.Find(x => x.playerId == playerId);

    private static SkillProgress FindSkill(PlayerProgress player, string skillId) => player?.skills.Find(x => x.skillId == skillId);
}
