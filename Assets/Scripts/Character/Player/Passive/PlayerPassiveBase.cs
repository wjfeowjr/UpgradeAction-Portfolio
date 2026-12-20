// 캐릭터 패시브 하나. 필요한 훅만 override 한다.
// 상태는 갖지 않는다 (자원 등은 IPassiveHost 쪽에 있다). 그래서 인스턴스를 재사용한다.

public abstract class PlayerPassiveBase
{
    public abstract string Id { get; }

    // 패시브 장착(캐릭터 세팅) 시 1회
    public virtual void OnEquip(IPassiveHost host) { }

    // 캐릭터 교체로 다시 활성화될 때
    public virtual void OnCharacterChanged(IPassiveHost host) { }

    // 공격이 적중해 자원을 얻은 직후
    public virtual void OnGainResource(IPassiveHost host) { }

    // 피해 적용 전 (실드처럼 이번 피격부터 막아야 하는 처리)
    public virtual void OnBeforeTakeDamage(IPassiveHost host) { }

    // 피해 적용 후. 피해가 0 이면 호출되지 않는다.
    public virtual void OnAfterTakeDamage(IPassiveHost host) { }
}
