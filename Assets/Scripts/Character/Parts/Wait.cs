// 행동 코드용 대기 헬퍼
// 모두 "끝까지 기다렸으면 true, 취소됐으면 false" 를 돌려준다.
// 예외 대신 bool 로 받아서 스킬 코드가 if (!await ...) return false; 한 줄로 끝나게 한다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class Wait
{
    // 게임 시간 기준
    public static async UniTask<bool> Seconds(float seconds, CancellationToken ct)
    {
        return !await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: ct).SuppressCancellationThrow();
    }

    // 배속(공격 속도 등)을 곱한 시간 기준. speed 는 매 프레임 다시 읽는다.
    public static async UniTask<bool> Scaled(float seconds, Func<float> speed, CancellationToken ct)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime * speed();
            if (!await NextFrame(ct))
                return false;
        }
        return true;
    }

    // 프레임 단위로 센 게임 시간 (공격 속도 무시). Scaled 의 배속 1 과 같다.
    public static UniTask<bool> Plain(float seconds, CancellationToken ct)
    {
        return Scaled(seconds, () => 1f, ct);
    }

    // 시간 배속을 무시 (슬로우모션 중 연출)
    public static async UniTask<bool> Unscaled(float seconds, CancellationToken ct)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            if (!await NextFrame(ct))
                return false;
        }
        return true;
    }

    public static async UniTask<bool> NextFrame(CancellationToken ct)
    {
        return !await UniTask.Yield(PlayerLoopTiming.Update, ct).SuppressCancellationThrow();
    }

    public static async UniTask<bool> NextFixed(CancellationToken ct)
    {
        return !await UniTask.WaitForFixedUpdate(ct).SuppressCancellationThrow();
    }

    public static async UniTask<bool> Until(Func<bool> condition, CancellationToken ct)
    {
        return !await UniTask.WaitUntil(condition, cancellationToken: ct).SuppressCancellationThrow();
    }
}
