// 방 진행 상태
// - 방마다 RoomInfo 한 개 (연출 · 숏컷 · 미니맵 · 획득한 오브젝트 · 엘리베이터 · 잠긴 문)
// - 마지막 세이브 포인트의 방
// - 미니맵에 찍은 체크 표시 위치
// 세이브의 rooms 섹션을 읽고 쓴다 (ISaveParticipant).
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RoomSaveData
{
    public string savePoint;
    public List<Vector2> minimapCheckers = new List<Vector2>();
    public List<RoomInfo> rooms = new List<RoomInfo>();
}

public interface IRoomProgress
{
    // 세이브 포인트의 방 id. 없으면 null 또는 빈 문자열
    string SavePoint { get; set; }

    // 미니맵 체크 표시 위치 (TotalRoom 이 직접 더하고 뺀다)
    List<Vector2> MinimapCheckers { get; }

    // 방의 기록. 처음 찾을 때 만든다.
    RoomInfo Get(string roomId);

    // 첫 연출을 마쳤는지 (보스방 처치 집계용)
    bool IsFirstProductFinished(string roomId);

    // 기록을 방 배치 순서대로 정렬한다. 순서에 없는 기록은 뒤에 남긴다.
    void Sort(IEnumerable<string> roomOrder);

    // 모든 엘리베이터를 최초 시작 인덱스로 되돌린다 (불러오기 · 게임오버)
    void ResetElevators();
}

public class RoomProgress : IRoomProgress, ISaveParticipant
{
    private RoomSaveData data = new RoomSaveData();
    private readonly Dictionary<string, RoomInfo> byId = new Dictionary<string, RoomInfo>();

    public string SavePoint
    {
        get => data.savePoint;
        set => data.savePoint = value;
    }

    public List<Vector2> MinimapCheckers => data.minimapCheckers;

    public RoomInfo Get(string roomId)
    {
        if (byId.TryGetValue(roomId, out var info))
            return info;

        info = new RoomInfo { roomId = roomId };
        data.rooms.Add(info);
        byId.Add(roomId, info);
        return info;
    }

    public bool IsFirstProductFinished(string roomId)
    {
        return byId.TryGetValue(roomId, out var info) && info.roomProduct.Count > 0 && info.roomProduct[0].isFinish;
    }

    public void Sort(IEnumerable<string> roomOrder)
    {
        var sorted = new List<RoomInfo>(data.rooms.Count);
        foreach (var roomId in roomOrder)
        {
            if (byId.TryGetValue(roomId, out var info) && !sorted.Contains(info))
                sorted.Add(info);
        }

        // 배치에 없는 방의 기록은 유실되지 않도록 뒤에 그대로 둔다
        foreach (var info in data.rooms)
        {
            if (!sorted.Contains(info))
                sorted.Add(info);
        }

        data.rooms = sorted;
    }

    public void ResetElevators()
    {
        foreach (var info in data.rooms)
            foreach (var elevator in info.elevators)
                elevator.idx = elevator.startIdx;
    }

    #region 세이브

    public void OnNewGame(SaveData save)
    {
        Bind(new RoomSaveData());
        save.rooms = data;
    }

    public void OnLoaded(SaveData save)
    {
        Bind(save.rooms ?? new RoomSaveData());
        // 저장된 위치와 무관하게, 불러오기 시 엘리베이터는 항상 시작 인덱스에서 시작
        ResetElevators();
    }

    public void OnSaving(SaveData save)
    {
        save.rooms = data;
    }

    #endregion

    private void Bind(RoomSaveData loaded)
    {
        data = loaded;
        byId.Clear();
        foreach (var info in data.rooms)
        {
            if (info != null && !string.IsNullOrEmpty(info.roomId))
                byId[info.roomId] = info;
        }
    }
}
