// 방 연출 하나 (IDialogueEvent 처럼 연출마다 클래스 하나)
// 방 프리팹의 ProductTrigger 번호(roomProduct idx)로 RoomProductions 에서 찾는다.
// 연출은 Room.Stage 로만 방에 닿는다 (방의 보스 · 지점 · 말풍선 · 배경음 등).
// 취소 토큰은 stage.Token (IProductionFlow, 씬을 떠날 때 취소된다).
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;

public interface IRoomProduction
{
    UniTask Play(Room.Stage stage);
}

// 트리거 번호 → 연출. 연출을 더할 때는 클래스 하나와 여기 한 줄.
public static class RoomProductions
{
    private static readonly Dictionary<int, Func<IRoomProduction>> table = new Dictionary<int, Func<IRoomProduction>>
    {
        { 1, () => new OpeningProduction() },
        { 2, () => new MapGuideProduction() },
        { 3, () => new SavePointGuideProduction() },
        { 4, () => new ArenaProduction() },
        { 5, () => new TreantBattleProduction() },
        { 6, () => new SunBattleProduction() },
        { 7, () => new GunnerMeetProduction() },
        { 8, () => new BoxerBattleProduction() },
        { 9, () => new ArenaProduction() },
        { 10, () => new AssassinBattleProduction() },
        { 11, () => new MinerMeetProduction() },
        { 12, () => new ArenaProduction() },
        { 13, () => new BossRoomProduction(ConstValues.Golem, EMonsterType.MiniBoss) },
        { 14, () => new BossRoomProduction(ConstValues.Bomb, EMonsterType.Boss) },
    };

    // Dialogue.json 의 끝 이벤트 중 방 연출로 넘어오는 것 (DialogueEventRunner 에 없는 키)
    private static readonly Dictionary<string, Func<IRoomProduction>> endEvents = new Dictionary<string, Func<IRoomProduction>>
    {
        { ConstValues.BossEvent1, () => new BombTankEventProduction() },
    };

    public static bool TryPlay(int idx, Room.Stage stage) => TryPlay(table, idx, stage);

    public static bool TryPlayEndEvent(string eventKey, Room.Stage stage) => TryPlay(endEvents, eventKey, stage);

    private static bool TryPlay<TKey>(Dictionary<TKey, Func<IRoomProduction>> source, TKey key, Room.Stage stage)
    {
        if (key == null || !source.TryGetValue(key, out var create))
            return false;
        create().Play(stage).Forget();
        return true;
    }
}
