// 끝 이벤트 QuestClear: 대화한 NPC 의 퀘스트 재료(Npc.json 의 questItemId · questItemCount)를 쓴다.
// 모자라면 가진 만큼만 쓴다.

using UnityEngine;

public class QuestClearEvent : IDialogueEvent
{
    private readonly GameTables tables;
    private readonly IItemInventory items;

    public string Id => "QuestClear";

    public QuestClearEvent(GameTables tables, IItemInventory items)
    {
        this.tables = tables;
        this.items = items;
    }

    public void Run(DialogueData line, Npc owner)
    {
        var data = tables.GetNpc(owner.Id);
        if (data == null)
            return;

        var ids = TableParse.Split(data.questItemId);
        var counts = TableParse.Split(data.questItemCount);
        for (int i = 0; i < ids.Length; i++)
        {
            int need = i < counts.Length ? TableParse.Int(counts[i], 0, owner.Id) : 0;
            items.Remove(ids[i], Mathf.Min(need, items.CountOf(ids[i])));
        }
    }
}
