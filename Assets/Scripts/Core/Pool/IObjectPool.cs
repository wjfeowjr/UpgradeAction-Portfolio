// 프리팹 이름(id)으로 오브젝트를 꺼내고 되돌리는 풀
// 되돌리기는 SetActive(false) 로 한다. 비활성 인스턴스가 다음 Spawn 에서 재사용된다.

using UnityEngine;

public interface IObjectPool
{
    bool HasPrefab(string id);
    GameObject Spawn(string id, Vector3 position);
    // 재사용하지 않고 항상 새로 만든다 (주인이 계속 들고 있는 상호작용 UI). DespawnAll 때 없앤다.
    GameObject SpawnNew(string id, Vector3 position);

    // 꺼낸 것을 모두 되돌린다 (씬을 떠날 때)
    void DespawnAll();

    // 꺼낸 것 중 T 를 가진 것만 되돌린다 (방을 옮길 때 날아가던 투사체)
    void DespawnActive<T>();
}

// 월드 공간 UI 오브젝트(몬스터 체력바 등) 풀. 인스턴스는 WorldUICanvas 아래에 만들어진다.
public interface IWorldUIPool : IObjectPool { }
