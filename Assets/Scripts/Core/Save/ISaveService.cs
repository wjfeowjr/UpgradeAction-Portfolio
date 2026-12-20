// 세이브 슬롯 관리 - 새 게임, 로드, 저장, 삭제, 복사

public interface ISaveService
{
    // 현재 플레이 중인 세이브. 슬롯을 고르기 전에는 null.
    SaveData Current { get; }

    // 현재 슬롯 번호. 슬롯을 고르기 전에는 0.
    int CurrentSlot { get; }

    void Register(ISaveParticipant participant);
    void Unregister(ISaveParticipant participant);

    bool HasSave(int slot);

    // 슬롯 선택 화면 표시용. 참여자에게 알리지 않고 현재 세이브도 바꾸지 않는다.
    bool TryPeek(int slot, out SaveData data);

    void NewGame(int slot);
    bool Load(int slot);
    void Save();

    void Delete(int slot);
    void Copy(int srcSlot, int dstSlot);
}
