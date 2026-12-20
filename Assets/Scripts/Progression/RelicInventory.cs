// 유물 보관함과 캐릭터별 장착 슬롯
// - 유물은 파티가 함께 가진다. 한 유물은 한 캐릭터만 장착할 수 있다.
// - 슬롯은 캐릭터마다 처음 2칸이고, 풀 때마다 1칸씩 늘어난다. 빈 칸은 "" 다.
// - 세이브의 relics 섹션을 읽고 쓴다 (ISaveParticipant).
// 장착이 바뀌면 Changed 가 발생하고, 플레이어는 이를 받아 장비 능력치를 다시 계산한다.

using System;
using System.Collections.Generic;

[Serializable]
public class RelicSlots
{
    public string playerId;
    public List<string> slots = new List<string>();
}

[Serializable]
public class RelicSaveData
{
    public List<string> owned = new List<string>();
    public List<RelicSlots> players = new List<RelicSlots>();
}

public interface IRelicInventory
{
    event Action Changed;

    IReadOnlyList<string> Owned { get; }

    // 캐릭터의 슬롯 (풀린 칸 수만큼, 빈 칸은 "")
    IReadOnlyList<string> SlotsOf(string playerId);

    // 장착한 캐릭터. 아무도 장착하지 않았으면 null.
    string OwnerOf(string relicId);
    bool HasEmptySlot(string playerId);

    // 빈 칸 중 앞쪽에
    void Equip(string playerId, string relicId);
    // 지정한 칸에 (원래 있던 유물은 빠진다)
    void EquipAt(string playerId, string relicId, int slot);
    void Unequip(string playerId, string relicId);

    void Acquire(string relicId);
    void UnlockSlot(string playerId);

    // 세이브에 기록이 없는 캐릭터의 처음 슬롯
    void RegisterDefaults(string playerId);
}

public class RelicInventory : IRelicInventory, ISaveParticipant
{
    public const int DefaultSlotCount = 2;

    private readonly RelicCatalog catalog;
    private RelicSaveData data = new RelicSaveData();

    public event Action Changed;

    public RelicInventory(RelicCatalog catalog)
    {
        this.catalog = catalog;
    }

    public IReadOnlyList<string> Owned => data.owned;

    public IReadOnlyList<string> SlotsOf(string playerId)
    {
        return Find(playerId)?.slots ?? (IReadOnlyList<string>)Array.Empty<string>();
    }

    public string OwnerOf(string relicId)
    {
        if (string.IsNullOrEmpty(relicId))
            return null;

        foreach (var player in data.players)
        {
            if (player.slots.Contains(relicId))
                return player.playerId;
        }
        return null;
    }

    public bool HasEmptySlot(string playerId) => EmptySlot(Find(playerId)) >= 0;

    public void Equip(string playerId, string relicId)
    {
        var player = Find(playerId);
        if (player == null || player.slots.Contains(relicId))
            return;

        int slot = EmptySlot(player);
        if (slot < 0)
            return;

        player.slots[slot] = relicId;
        Changed?.Invoke();
    }

    public void EquipAt(string playerId, string relicId, int slot)
    {
        var player = Find(playerId);
        if (player == null || slot < 0 || slot >= player.slots.Count)
            return;

        // 같은 유물이 다른 칸에 있으면 그 칸은 비운다
        int previous = player.slots.IndexOf(relicId);
        if (previous >= 0)
            player.slots[previous] = string.Empty;

        player.slots[slot] = relicId;
        Changed?.Invoke();
    }

    public void Unequip(string playerId, string relicId)
    {
        var player = Find(playerId);
        int slot = player?.slots.IndexOf(relicId) ?? -1;
        if (slot < 0)
            return;

        player.slots[slot] = string.Empty;
        Changed?.Invoke();
    }

    public void Acquire(string relicId)
    {
        if (catalog.Get(relicId) == null)
        {
            UnityEngine.Debug.LogWarning($"[RelicInventory] Relic.json 에 없는 유물입니다: {relicId}");
            return;
        }
        if (data.owned.Contains(relicId))
            return;

        data.owned.Add(relicId);
        Changed?.Invoke();
    }

    public void UnlockSlot(string playerId)
    {
        var player = Find(playerId);
        if (player == null)
            return;

        player.slots.Add(string.Empty);
        Changed?.Invoke();
    }

    public void RegisterDefaults(string playerId)
    {
        if (Find(playerId) != null)
            return;

        var player = new RelicSlots { playerId = playerId };
        for (int i = 0; i < DefaultSlotCount; i++)
            player.slots.Add(string.Empty);
        data.players.Add(player);
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        data = new RelicSaveData();
        save.relics = data;
        Changed?.Invoke();
    }

    public void OnLoaded(SaveData save)
    {
        data = save.relics ?? new RelicSaveData();
        Changed?.Invoke();
    }

    public void OnSaving(SaveData save)
    {
        save.relics = data;
    }

    #endregion

    private RelicSlots Find(string playerId) => data.players.Find(x => x.playerId == playerId);

    private static int EmptySlot(RelicSlots player)
    {
        if (player == null)
            return -1;

        for (int i = 0; i < player.slots.Count; i++)
        {
            if (string.IsNullOrEmpty(player.slots[i]))
                return i;
        }
        return -1;
    }
}

// 한 캐릭터가 장착한 유물의 능력치 (CharacterStats.EquipSource)
public class RelicEquipStats : IEquipStatSource
{
    private readonly string playerId;
    private readonly IRelicInventory inventory;
    private readonly RelicCatalog catalog;

    public RelicEquipStats(string playerId, IRelicInventory inventory, RelicCatalog catalog)
    {
        this.playerId = playerId;
        this.inventory = inventory;
        this.catalog = catalog;
    }

    public void AddTo(BonusStat equip, BasicStat origin)
    {
        foreach (string relicId in inventory.SlotsOf(playerId))
        {
            var info = catalog.Get(relicId);
            if (info == null)
                continue;

            foreach (var stat in info.Stats)
                RelicCatalog.AddTo(stat, equip, origin);
        }
    }
}
