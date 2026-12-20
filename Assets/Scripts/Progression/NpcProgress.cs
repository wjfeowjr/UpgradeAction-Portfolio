// NPC 대화 진행
// - 최초 대화를 마쳤는지 (Npc.json 의 firstDialog 가 없는 NPC 는 처음부터 마친 것으로 본다)
// - 대화 키: Npc.json 의 dialogKey 마다 true/false. 대사 · 선택지가 키 값에 따라 보이고, 대화 끝 이벤트가 키를 켠다.
// 표에 키가 새로 생기면 불러올 때 false 로 더한다.
// 세이브의 npcs 섹션을 읽고 쓴다 (ISaveParticipant).

using System;
using System.Collections.Generic;

[Serializable]
public class DialogKey
{
    public string id;
    public bool isUse;
}

[Serializable]
public class NpcRecord
{
    public string id;
    public bool isFirstDialogFinish;
    public List<DialogKey> dialogKey = new List<DialogKey>();
}

[Serializable]
public class NpcSaveData
{
    public List<NpcRecord> npcs = new List<NpcRecord>();
}

public interface INpcProgress
{
    bool IsFirstDialogFinished(string npcId);
    void FinishFirstDialog(string npcId);

    // 키가 없으면 false
    bool GetKey(string npcId, string keyId);
    void SetKey(string npcId, string keyId, bool value);

    // 키 조건이 비어 있으면 늘 true. 여러 개는 모두 맞아야 true.
    bool Matches(string npcId, IReadOnlyList<string> keys, IReadOnlyList<bool> values);
}

public class NpcProgress : INpcProgress, ISaveParticipant
{
    private readonly GameTables tables;
    private NpcSaveData data = new NpcSaveData();

    public NpcProgress(GameTables tables)
    {
        this.tables = tables;
    }

    public bool IsFirstDialogFinished(string npcId) => Get(npcId).isFirstDialogFinish;

    public void FinishFirstDialog(string npcId) => Get(npcId).isFirstDialogFinish = true;

    public bool GetKey(string npcId, string keyId) => Get(npcId).dialogKey.Find(x => x.id == keyId)?.isUse ?? false;

    public void SetKey(string npcId, string keyId, bool value)
    {
        var record = Get(npcId);
        var key = record.dialogKey.Find(x => x.id == keyId);
        if (key == null)
            record.dialogKey.Add(key = new DialogKey { id = keyId });
        key.isUse = value;
    }

    public bool Matches(string npcId, IReadOnlyList<string> keys, IReadOnlyList<bool> values)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            bool expected = i < values.Count && values[i];
            if (GetKey(npcId, keys[i]) != expected)
                return false;
        }
        return true;
    }

    // 처음 찾을 때 만들고, 표에 새로 생긴 키를 더한다
    private NpcRecord Get(string npcId)
    {
        var record = data.npcs.Find(x => x.id == npcId);
        if (record == null)
        {
            record = new NpcRecord { id = npcId };
            data.npcs.Add(record);
        }

        var table = tables.GetNpc(npcId);
        if (table == null)
            return record;

        foreach (string keyId in TableParse.Split(table.dialogKey))
        {
            if (!record.dialogKey.Exists(x => x.id == keyId))
                record.dialogKey.Add(new DialogKey { id = keyId });
        }
        if (string.IsNullOrWhiteSpace(table.firstDialog))
            record.isFirstDialogFinish = true;
        return record;
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        data = new NpcSaveData();
        save.npcs = data;
    }

    public void OnLoaded(SaveData save)
    {
        data = save.npcs ?? new NpcSaveData();
    }

    public void OnSaving(SaveData save)
    {
        save.npcs = data;
    }

    #endregion
}
