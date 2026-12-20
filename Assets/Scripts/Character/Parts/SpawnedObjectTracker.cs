// 캐릭터가 소환한 오브젝트 중 스스로 사라지지 않는 것들을 들고 있다가 정리한다
// 행동이 끊기면 판정과 이펙트를, 죽으면 버프 이펙트를 정리한다.

using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class SpawnedObjectTracker
{
    private readonly List<GameObject> normal = new List<GameObject>();
    private readonly List<GameObject> buff = new List<GameObject>();
    private readonly List<GameObject> controlAttack = new List<GameObject>();
    private readonly List<GameObject> attack = new List<GameObject>();

    public void Track(GameObject obj, ESpawnTrack kind)
    {
        var list = ListOf(kind);
        if (list != null && !list.Contains(obj))
            list.Add(obj);
    }

    public bool IsTracked(GameObject obj, ESpawnTrack kind)
    {
        var list = ListOf(kind);
        return list != null && list.Contains(obj);
    }

    // 버프 이펙트 하나를 끈다
    public void Release(GameObject obj)
    {
        if (!obj)
            return;

        obj.SetActive(false);
        buff.Remove(obj);
        normal.Remove(obj);
    }

    // 목록을 비우고, delay 후 비활성화한다. 대기 중 새로 추가된 오브젝트는 건드리지 않는다.
    public void Clear(ESpawnTrack kind, float delay, CancellationToken lifetime)
    {
        var list = ListOf(kind);
        if (list == null || list.Count == 0)
            return;

        var targets = new List<GameObject>(list);
        list.Clear();

        if (delay <= 0)
            Deactivate(targets);
        else
            DeactivateLater(targets, delay, lifetime).Forget();
    }

    private static async UniTaskVoid DeactivateLater(List<GameObject> targets, float delay, CancellationToken lifetime)
    {
        // 캐릭터가 비활성화돼도 이펙트는 정리되어야 하므로 취소되면 즉시 끈다
        await Wait.Seconds(delay, lifetime);
        Deactivate(targets);
    }

    private static void Deactivate(List<GameObject> targets)
    {
        foreach (var obj in targets)
        {
            if (obj)
                obj.SetActive(false);
        }
    }

    private List<GameObject> ListOf(ESpawnTrack kind) => kind switch
    {
        ESpawnTrack.Normal => normal,
        ESpawnTrack.Buff => buff,
        ESpawnTrack.ControlAttack => controlAttack,
        ESpawnTrack.Attack => attack,
        _ => null,
    };
}
