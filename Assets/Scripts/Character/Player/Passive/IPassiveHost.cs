// 패시브가 플레이어에게 요청할 수 있는 동작만 추린 창구
// Player 가 명시적으로 구현해서 Player 의 public API 가 넓어지지 않게 한다.

public interface IPassiveHost
{
    int Resource { get; set; }
    int MaxResource { get; }

    // 교체로 비활성화된 캐릭터인지 (남은 투사체가 자원을 주는 것을 막는다)
    bool IsActive { get; }

    PassiveData GetPassiveData(string passiveId);

    void AddBuff(string buffId, int buffValue, float buffTime, int buffCount);
    void RemoveBuff(string buffId);
    void AddShield(string sourceId, int amount, float duration);
    void SpawnAttackAtCenter(string attackId);

    void SetBodyType(EBodyType bodyType);
    void SetPassiveCriticalChance(float value);
    void RecalculateStats();
}
