// 몬스터 알림 채널
// 몬스터가 Raise* 를 부르고, 재화 · 아레나 · 퀘스트 같은 쪽은 IMonsterEvents 만 구독한다.
// 부트스트랩이 등록한다.

using System;
using UnityEngine;

public interface IMonsterEvents
{
    event Action<Monster, int, Vector2> Died; // 몬스터, 떨어뜨릴 골드 (보스는 0), 위치
}

public class MonsterChannel : IMonsterEvents
{
    public event Action<Monster, int, Vector2> Died;

    public void RaiseDied(Monster monster, int gold, Vector2 position) => Died?.Invoke(monster, gold, position);
}
