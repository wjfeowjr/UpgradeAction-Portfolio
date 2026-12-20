// 지점 주변에 번개를 차례로 떨어뜨린다 (번개 강타 · 메가톤 강철주먹의 특성)
// 스킬 동작이 끝나거나 끊겨도 계속 떨어진다. 캐릭터가 사라질 때만 멈춘다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class LightningStrike
{
    private const float Interval = 0.3f;
    private const float RangeX = 1.0f;

    public static void Drop(IPlayerSkillHost host, Vector2 origin, string attackId, int count)
    {
        DropRoutine(host, origin, attackId, count, host.LifetimeToken).Forget();
    }

    private static async UniTaskVoid DropRoutine(IPlayerSkillHost host, Vector2 origin, string attackId, int count,
                                                 CancellationToken ct)
    {
        for (int i = 0; i < count; i++)
        {
            var at = new Vector2(origin.x + Random.Range(-RangeX, RangeX), origin.y);
            if (!await Wait.Plain(Interval, ct))
                return;

            host.SpawnAttack(attackId, at);
        }
    }
}
