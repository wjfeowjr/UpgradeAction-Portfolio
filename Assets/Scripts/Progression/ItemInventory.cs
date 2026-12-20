// 아이템 보관함 (열쇠 · 재료 등. 유물은 RelicInventory 가 따로 가진다)
// 얻은 순서대로 보관하고, 같은 아이템은 개수가 늘어난다. 다 쓰면 목록에서 빠진다.
// 세이브의 items 섹션을 읽고 쓴다 (ISaveParticipant).

using System;
using System.Collections.Generic;

[Serializable]
public class OwnedItem
{
    public string id;
    public int count;
}

[Serializable]
public class ItemSaveData
{
    public List<OwnedItem> items = new List<OwnedItem>();
}

public interface IItemInventory
{
    event Action Changed;

    IReadOnlyList<OwnedItem> Items { get; }
    int CountOf(string itemId);

    void Add(string itemId, int count = 1);

    // 모자라면 쓰지 않고 false
    bool Remove(string itemId, int count = 1);
}

public class ItemInventory : IItemInventory, ISaveParticipant
{
    private readonly GameTables tables;
    private ItemSaveData data = new ItemSaveData();

    public event Action Changed;

    public IReadOnlyList<OwnedItem> Items => data.items;

    public ItemInventory(GameTables tables)
    {
        this.tables = tables;
    }

    public int CountOf(string itemId) => Find(itemId)?.count ?? 0;

    // 원본은 이미 가진 아이템을 또 얻으면 개수가 늘지 않았다
    public void Add(string itemId, int count = 1)
    {
        if (count <= 0)
            return;
        if (tables.GetItem(itemId) == null)
        {
            UnityEngine.Debug.LogWarning($"[ItemInventory] Item.json 에 없는 아이템입니다: {itemId}");
            return;
        }

        var item = Find(itemId);
        if (item == null)
            data.items.Add(new OwnedItem { id = itemId, count = count });
        else
            item.count += count;
        Changed?.Invoke();
    }

    public bool Remove(string itemId, int count = 1)
    {
        var item = Find(itemId);
        if (item == null || item.count < count)
            return false;

        item.count -= count;
        if (item.count == 0)
            data.items.Remove(item);
        Changed?.Invoke();
        return true;
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        data = new ItemSaveData();
        save.items = data;
        Changed?.Invoke();
    }

    public void OnLoaded(SaveData save)
    {
        data = save.items ?? new ItemSaveData();
        Changed?.Invoke();
    }

    public void OnSaving(SaveData save)
    {
        save.items = data;
    }

    #endregion

    private OwnedItem Find(string itemId) => data.items.Find(x => x.id == itemId);
}
