// 오브젝트 풀
// 같은 id 의 인스턴스 중 비활성인 것을 재사용하고, 없으면 새로 만든다.
// id 별로 인스턴스를 나눠 들고 있어서, 스폰할 때 전체 목록을 훑지 않는다.

using System.Collections.Generic;
using UnityEngine;

public class ObjectPool : IObjectPool
{
    private readonly Dictionary<string, GameObject> prefabById = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, List<GameObject>> instancesById = new Dictionary<string, List<GameObject>>();
    // SpawnNew 로 만든 것 (재사용하지 않는다. 씬을 떠날 때 파괴한다)
    private readonly List<GameObject> unpooled = new List<GameObject>();
    private readonly Transform root;

    public ObjectPool(IEnumerable<GameObject> prefabs, Transform root)
    {
        this.root = root;

        if (prefabs == null)
            return;

        foreach (var prefab in prefabs)
        {
            // 이름이 겹치면 먼저 등록된 것을 쓴다
            if (prefab)
                prefabById.TryAdd(prefab.name, prefab);
        }
    }

    public bool HasPrefab(string id)
    {
        return !string.IsNullOrEmpty(id) && prefabById.ContainsKey(id);
    }

    public GameObject Spawn(string id, Vector3 position)
    {
        var go = FindInactive(id) ?? Create(id);
        if (!go)
            return null;

        go.transform.position = position;
        go.SetActive(true);
        ResetParticles(go);
        return go;
    }

    // 재사용하지 않고 항상 새로 만든다 (주인이 계속 들고 있는 상호작용 UI)
    public GameObject SpawnNew(string id, Vector3 position)
    {
        if (string.IsNullOrEmpty(id) || !prefabById.TryGetValue(id, out var prefab))
        {
            Debug.LogWarning($"[ObjectPool] {id} 가 풀 프리팹 목록에 없습니다.");
            return null;
        }

        var go = Object.Instantiate(prefab, root);
        go.transform.position = position;
        go.SetActive(true);
        unpooled.Add(go);
        return go;
    }

    // 만든 것을 모두 파괴한다 (타이틀로 돌아갈 때. 다음 판은 플레이어부터 새로 만든다)
    public void Clear()
    {
        foreach (var list in instancesById.Values)
            DestroyAll(list);
        DestroyAll(unpooled);
        instancesById.Clear();
    }

    private static void DestroyAll(List<GameObject> list)
    {
        foreach (var go in list)
        {
            if (go)
                Object.Destroy(go);
        }
        list.Clear();
    }

    public void DespawnAll()
    {
        // SpawnNew 로 만든 것은 주인(씬 오브젝트)과 함께 사라져야 하므로 파괴한다
        DestroyAll(unpooled);

        foreach (var list in instancesById.Values)
        {
            foreach (var go in list)
            {
                if (go)
                    go.SetActive(false);
            }
        }
    }

    public void DespawnActive<T>()
    {
        foreach (var list in instancesById.Values)
        {
            foreach (var go in list)
            {
                if (go && go.activeSelf && go.GetComponent<T>() != null)
                    go.SetActive(false);
            }
        }
    }

    private GameObject FindInactive(string id)
    {
        if (!instancesById.TryGetValue(id, out var list))
            return null;

        foreach (var go in list)
        {
            if (go && !go.activeSelf)
                return go;
        }
        return null;
    }

    private GameObject Create(string id)
    {
        if (string.IsNullOrEmpty(id) || !prefabById.TryGetValue(id, out var prefab))
        {
            Debug.LogWarning($"[ObjectPool] {id} 가 풀 프리팹 목록에 없습니다.");
            return null;
        }

        var go = Object.Instantiate(prefab, root);

        if (!instancesById.TryGetValue(id, out var list))
        {
            list = new List<GameObject>();
            instancesById.Add(id, list);
        }
        list.Add(go);
        return go;
    }

    // 재사용 시 파티클이 이전 위치에서 끌려오는 잔상이 남지 않도록 다시 시작한다
    private static void ResetParticles(GameObject go)
    {
        foreach (var particle in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            particle.Clear(true);
            particle.Simulate(0f, true, true);
            particle.Play(true);
        }
    }
}
