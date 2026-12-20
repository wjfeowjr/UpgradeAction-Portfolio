// 평타 선입력: 후딜 중 들어온 공격 입력을 기억했다가 다음 타로 잇는다
// 시간은 공격 속도를 적용해 센다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class AttackBuffer
{
    private readonly Func<bool> attackPressed;
    private readonly Func<float> attackSpeed;

    // 다음 타로 이을 입력이 들어왔는지
    public bool Buffered { get; set; }

    public AttackBuffer(Func<bool> attackPressed, Func<float> attackSpeed)
    {
        this.attackPressed = attackPressed;
        this.attackSpeed = attackSpeed;
    }

    // start 이후 end 까지 공격 입력이 오면 버퍼에 넣는다
    public async UniTaskVoid Watch(float start, float end, CancellationToken ct)
    {
        float elapsed = 0;
        while (elapsed < start)
        {
            elapsed += Time.deltaTime * attackSpeed();
            if (!await Wait.NextFrame(ct))
                return;
        }

        while (elapsed < end)
        {
            elapsed += Time.deltaTime * attackSpeed();
            if (!await Wait.NextFrame(ct))
                return;

            if (attackPressed())
            {
                Buffered = true;
                return;
            }
        }
    }

    // 후딜: delay 이후 버퍼 입력이 있으면 afterDelay 를 다 기다리지 않고 끝낸다
    public async UniTask<bool> Delay(float delay, float afterDelay, CancellationToken ct)
    {
        float elapsed = 0;
        float max = delay + afterDelay;
        while (elapsed < max)
        {
            elapsed += Time.deltaTime * attackSpeed();
            if (!await Wait.NextFrame(ct))
                return false;

            if (elapsed > delay && Buffered)
                break;
        }
        return true;
    }
}
