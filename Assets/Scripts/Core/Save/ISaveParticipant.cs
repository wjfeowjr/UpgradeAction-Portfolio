// 세이브에 참여하는 시스템
// 각 시스템은 SaveData 에서 자기 섹션만 다룬다. 다른 시스템의 섹션을 건드리지 않는다.

public interface ISaveParticipant
{
    // 새 게임: 자기 섹션을 기본값으로 채운다
    void OnNewGame(SaveData data);

    // 로드 직후: 자기 섹션을 읽어 런타임 상태를 만든다
    void OnLoaded(SaveData data);

    // 저장 직전: 런타임 상태를 자기 섹션에 기록한다
    void OnSaving(SaveData data);
}
