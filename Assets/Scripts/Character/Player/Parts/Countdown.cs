// 짧은 재사용 대기 (글로벌 쿨타임, 대시 딜레이 등)
// Restart 로 0 부터 다시 세고, duration 이 지나면 Ready.

using System;

[Serializable]
public class Countdown
{
    private readonly float duration;
    private float elapsed;

    public Countdown(float duration)
    {
        this.duration = duration;
        elapsed = duration;
    }

    public bool Ready => elapsed >= duration;

    public void Tick(float deltaTime)
    {
        if (elapsed < duration)
            elapsed = Math.Min(duration, elapsed + deltaTime);
    }

    public void Restart()
    {
        elapsed = 0;
    }
}
