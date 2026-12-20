// 방 연출의 입구 (연출 자체는 Productions/ 의 IRoomProduction 클래스들)
//
// 트리거는 코드가 아니라 방 프리팹에 배치돼 있다.
// Room 이 ProductTrigger 를 수집해 ProductAction 에 연결하고,
// 이미 본 연출은 세이브(roomInfo.roomProduct[i].isFinish)를 보고 트리거째로 꺼진다.
// 연출 번호와 클래스는 RoomProductions 가 잇는다. 연출은 Room.Stage 로만 방에 닿는다.

using Cysharp.Threading.Tasks;
using UnityEngine;

public partial class Room
{
    // 방 프리팹의 연출 트리거
    private void ProductAction(int idx)
    {
        if (!RoomProductions.TryPlay(idx, ProductionStage))
            Debug.LogError($"[Room] {name}: 연출 {idx} 번이 없습니다.", this);
    }

    // Dialogue.endEvent 중 DialogueEventRunner 에 없는 키 (방 연출)
    public void PlayRoomEndEvent(string eventKey)
    {
        if (!RoomProductions.TryPlayEndEvent(eventKey, ProductionStage))
            Debug.LogError($"[Room] {name}: 끝 이벤트 {eventKey} 를 처리할 연출이 없습니다.", this);
    }

    // 광부 퀘스트 완료 (Npc_Miner)
    public UniTask MinerQuestClearEvent() => new MinerQuestClearProduction().PlayAsync(ProductionStage);
}
