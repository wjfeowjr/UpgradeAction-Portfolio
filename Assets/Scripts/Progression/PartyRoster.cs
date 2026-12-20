// 함께 다니는 캐릭터 목록 (합류한 순서)
// 새 게임은 Berserker 혼자 시작하고, 스테이지를 진행하며 동료가 합류한다 (Add).
// 씬의 PlayerPartySpawner 가 이 목록대로 캐릭터를 만들고, 도중에 합류하면 바로 파티에 더한다.
// 세이브의 party 섹션을 읽고 쓴다 (ISaveParticipant).
// 목록 순서가 교체 순서다 ([0] 이 현재 캐릭터). 교체될 때마다 PlayerPool 이 SetOrder 로 맞춘다.

using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PartySaveData
{
    public List<string> members = new List<string>(); // Player.json 의 id
}

public interface IPartyRoster
{
    IReadOnlyList<string> Members { get; }

    // 합류했을 때 (캐릭터 id)
    event Action<string> MemberAdded;

    bool Has(string playerId);

    // Player.json 에 없거나 이미 있으면 false. index 를 주면 그 자리에 넣는다.
    bool Add(string playerId, int index = -1);

    // 교체 순서를 저장한다. 목록에 있는 캐릭터만 그 순서로 바꾼다.
    void SetOrder(IEnumerable<string> playerIds);
}

public class PartyRoster : IPartyRoster, ISaveParticipant
{
    private const string FirstMember = "Berserker";

    private readonly GameTables tables;
    private PartySaveData data = NewData();

    public IReadOnlyList<string> Members => data.members;

    public event Action<string> MemberAdded;

    public PartyRoster(GameTables tables)
    {
        this.tables = tables;
    }

    public bool Has(string playerId) => data.members.Contains(playerId);

    public bool Add(string playerId, int index = -1)
    {
        if (Has(playerId))
            return false;
        if (tables.GetPlayer(playerId) == null)
        {
            Debug.LogWarning($"[PartyRoster] Player.json 에 {playerId} 가 없습니다.");
            return false;
        }

        if (index >= 0 && index <= data.members.Count)
            data.members.Insert(index, playerId);
        else
            data.members.Add(playerId);
        MemberAdded?.Invoke(playerId);
        return true;
    }

    public void SetOrder(IEnumerable<string> playerIds)
    {
        var ordered = new List<string>();
        foreach (string id in playerIds)
        {
            if (data.members.Contains(id) && !ordered.Contains(id))
                ordered.Add(id);
        }
        // 넘겨받지 못한 캐릭터는 뒤에 그대로 둔다
        foreach (string id in data.members)
        {
            if (!ordered.Contains(id))
                ordered.Add(id);
        }
        data.members = ordered;
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        data = NewData();
        save.party = data;
    }

    // 목록이 비어 있으면 첫 캐릭터만 둔다
    public void OnLoaded(SaveData save)
    {
        data = save.party ?? NewData();
        if (data.members.Count == 0)
            data.members.Add(FirstMember);
        save.party = data;
    }

    public void OnSaving(SaveData save)
    {
        save.party = data;
        save.profile.party = new List<string>(data.members);
    }

    #endregion

    private static PartySaveData NewData()
    {
        var newData = new PartySaveData();
        newData.members.Add(FirstMember);
        return newData;
    }
}
