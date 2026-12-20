// 방에 배치된 일반 몬스터 (방 프리팹의 MonsterArray 아래)
// 처음 자리를 기억해 두고, 방에 들어올 때마다 살아 있는 몬스터만 그 자리에 다시 세운다.
// 조작이 시작되면(입장 연출이 끝나면) 깨운다. 세이브 포인트에서 쉬면 모두 되살아난다.
// 죽었는지는 세이브하지 않는다 (게임을 다시 켜면 모두 살아 있다).
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class RoomMonsters
{
    private static IProductionFlow Production => Services.Get<IProductionFlow>();

    private readonly Monster[] monsters;
    private readonly List<Vector2> homePositions;
    private readonly Transform limitLeft;
    private readonly Transform limitRight;
    private CancellationTokenSource wakeCancellation;

    // homePositions 는 방 프리팹에 저장된 목록이다. 비어 있으면 지금 자리로 채운다.
    public RoomMonsters(Monster[] monsters, List<Vector2> homePositions, Transform limitLeft, Transform limitRight)
    {
        this.monsters = monsters ?? Array.Empty<Monster>();
        this.homePositions = homePositions;
        this.limitLeft = limitLeft;
        this.limitRight = limitRight;

        if (homePositions.Count > 0)
            return;
        foreach (var monster in this.monsters)
            homePositions.Add(monster.transform.position);
    }

    // 살아 있는 몬스터를 처음 자리에 세우고, 조작이 시작되면 깨운다
    public void Spawn(Action<int, Vector2> showGold, bool isExplosion = true)
    {
        for (var i = 0; i < monsters.Length; i++)
        {
            var monster = monsters[i];
            if (monster.IsDie)
                continue;

            monster.transform.position = homePositions[i];
            monster.ExplodeOnDeath = isExplosion;
            monster.LimitLeft = limitLeft.position.x;
            monster.LimitRight = limitRight.position.x;
            monster.SetGoldAction(showGold);
            monster.gameObject.SetActive(true);
            monster.ForceIdle();
            monster.ClearAllBuffs();
            monster.SetSortingGroup(-2 - i);
        }

        CancelWake();
        wakeCancellation = new CancellationTokenSource();
        WakeAsync(wakeCancellation.Token).Forget();
    }

    private async UniTaskVoid WakeAsync(CancellationToken ct)
    {
        if (!await Wait.Until(() => Production.ControlEnabled, ct))
            return;

        foreach (var monster in monsters)
        {
            if (!monster.IsDie)
                monster.Awaken();
        }
    }

    // 방을 나갈 때: 깨우기를 멈추고 하던 동작을 끊는다
    public void Stop()
    {
        CancelWake();
        foreach (var monster in monsters)
            monster.CancelMotion();
    }

    // 세이브 포인트에서 쉬면 일반 몬스터가 모두 되살아난다
    public void Revive()
    {
        foreach (var monster in monsters)
        {
            if (!monster.IsBoss)
                monster.IsDie = false;
        }
    }

    private void CancelWake()
    {
        if (wakeCancellation == null)
            return;
        wakeCancellation.Cancel();
        wakeCancellation.Dispose();
        wakeCancellation = null;
    }
}
