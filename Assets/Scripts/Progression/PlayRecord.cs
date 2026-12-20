// 한 번만 보여 주는 안내 기록, 보스 처치 집계, 슬롯 선택 화면의 장소.
// SaveData 의 최상위 필드를 그대로 읽고 쓴다 (세이브 형식은 바뀌지 않는다).

using System;

public enum EFirstGuide
{
    GetSkill,       // 스킬 첫 획득
    GetAttribute,   // 특성 포인트 첫 획득
    GetPotion,      // 포션 첫 획득
    GetRelic,       // 유물 첫 획득
    Damaged,        // 첫 피격
    Portal,         // 포탈 첫 사용
    Wishlist,       // 데모: 찜하기 안내
}

public interface IPlayRecord
{
    bool HasSeen(EFirstGuide guide);
    void MarkSeen(EFirstGuide guide);

    // 보스방 · 미니보스방의 보스 수와 그중 처치한 수 (RefreshBossCount 로 다시 센다)
    int BossCount { get; }
    int DefeatedBossCount { get; }
    void RefreshBossCount();
}

public class PlayRecord : IPlayRecord, ISaveParticipant
{
    private readonly IRoomProgress roomProgress;
    private SaveData data = new SaveData();

    public int BossCount => data.bossCount;
    public int DefeatedBossCount => data.curBossCount;

    public PlayRecord(IRoomProgress roomProgress)
    {
        this.roomProgress = roomProgress;
    }

    public bool HasSeen(EFirstGuide guide) => guide switch
    {
        EFirstGuide.GetSkill => data.firstGetSkill,
        EFirstGuide.GetAttribute => data.firstGetAttribute,
        EFirstGuide.GetPotion => data.firstGetPotion,
        EFirstGuide.GetRelic => data.firstGetRelic,
        EFirstGuide.Damaged => data.firstDamaged,
        EFirstGuide.Portal => data.firstPortal,
        EFirstGuide.Wishlist => data.isWishlistShown,
        _ => throw new ArgumentOutOfRangeException(nameof(guide)),
    };

    public void MarkSeen(EFirstGuide guide)
    {
        switch (guide)
        {
            case EFirstGuide.GetSkill: data.firstGetSkill = true; break;
            case EFirstGuide.GetAttribute: data.firstGetAttribute = true; break;
            case EFirstGuide.GetPotion: data.firstGetPotion = true; break;
            case EFirstGuide.GetRelic: data.firstGetRelic = true; break;
            case EFirstGuide.Damaged: data.firstDamaged = true; break;
            case EFirstGuide.Portal: data.firstPortal = true; break;
            case EFirstGuide.Wishlist: data.isWishlistShown = true; break;
            default: throw new ArgumentOutOfRangeException(nameof(guide));
        }
    }

    // 첫 연출(보스전)이 끝난 보스방의 보스를 처치한 것으로 센다
    public void RefreshBossCount()
    {
        if (!Services.TryGet<IRoomWorld>(out var world))
            return;

        var roomArray = world.RoomArray;
        if (roomArray == null || roomArray.Length == 0)
            return;

        data.bossCount = 0;
        data.curBossCount = 0;

        foreach (var room in roomArray)
        {
            if (!room.name.StartsWith("Room_Boss") && !room.name.StartsWith("Room_MiniBoss"))
                continue;

            data.bossCount += room.BossCount;
            if (roomProgress.IsFirstProductFinished(room.name))
                data.curBossCount += room.BossCount;
        }
    }

    #region 세이브

    // 기록은 SaveData 최상위 필드라 그 객체를 그대로 들고 있는다
    public void OnNewGame(SaveData save) => data = save;

    public void OnLoaded(SaveData save) => data = save;

    public void OnSaving(SaveData save)
    {
        data = save;
        // 슬롯 선택 화면에 보일 장소 (세이브 지점의 방이 속한 지역)
        save.profile.placeTalk = Localization.PlaceTalk(SavePointPlace());
        RefreshBossCount();
    }

    #endregion

    // 세이브 지점의 방이 속한 지역. 세이브 지점이 없으면 시작 지역(숲)
    private ePlace SavePointPlace()
    {
        if (string.IsNullOrWhiteSpace(roomProgress.SavePoint))
            return ePlace.Forest;

        var room = Services.Get<GameTables>().GetRoom(roomProgress.SavePoint);
        return room != null ? TableParse.Enum<ePlace>(room.place) : ePlace.Forest;
    }
}
