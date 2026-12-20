// 화면 흔들림
// 공격 · 소환 오브젝트가 ICameraShaker.Shake 로 요청하고, 카메라는 ICameraShakeSource.Sample 로 이번 프레임의 흔들림을 받아 간다.
// 요청하는 쪽과 카메라는 서로를 모른다. 부트스트랩이 등록한다.
//
// 기존과 같은 점: 세기(x, y)와 시간은 테이블 값을 그대로 쓴다.
//                 흔들리는 중에 x 나 y 가 더 약한 요청이 오면 무시한다.
//                 설정에서 끄면 흔들리지 않는다. 일시정지(timeScale 0) 중에는 멈춘다.
// 기존보다 나아진 점:
//  - 매 프레임 무작위 위치로 튀는 대신 Perlin 노이즈로 연속적으로 흔들린다 (프레임레이트와 무관하게 같은 느낌).
//  - 끝날 때 뚝 끊기지 않고 줄어들며 멈춘다.
//  - 실제 시간으로 진행해 슬로우모션 중에도 흔들림 길이가 늘어나지 않는다.

using UnityEngine;

public interface ICameraShakeSource
{
    // 이번 프레임의 흔들림 오프셋 (월드 단위). 매 프레임 한 번 부른다.
    Vector2 Sample();
}

public class CameraShake : ICameraShaker, ICameraShakeSource
{
    private const float Frequency = 25f; // 초당 흔들림 횟수 정도
    // Perlin 노이즈는 가운데로 몰려 무작위값보다 진폭이 작게 나온다. 기존 흔들림과 체감 세기를 맞추는 배율.
    private const float NoiseGain = 1.6f;

    private readonly BoolSetting enabled;

    private float amountX;
    private float amountY;
    private float duration;
    private float remaining;
    private float noiseTime;
    private readonly float seedX = Random.Range(0f, 100f);
    private readonly float seedY = Random.Range(100f, 200f);

    public CameraShake(GameplayOptions options)
    {
        enabled = options.CameraShake;
    }

    public bool IsShaking => remaining > 0;

    public void Shake(float x, float y, float time)
    {
        if (!enabled.Value || time <= 0 || (x <= 0 && y <= 0))
            return;

        // 흔들리는 중에는 더 약한 요청을 무시한다
        if (IsShaking && (amountX >= x || amountY >= y))
            return;

        amountX = x;
        amountY = y;
        duration = time;
        remaining = time;
    }

    public Vector2 Sample()
    {
        if (!IsShaking || Time.timeScale <= 0)
            return Vector2.zero;

        float dt = Time.unscaledDeltaTime;
        remaining -= dt;
        noiseTime += dt * Frequency;

        if (remaining <= 0)
        {
            remaining = 0;
            return Vector2.zero;
        }

        // 끝으로 갈수록 부드럽게 줄어든다 (대부분의 시간 동안은 거의 최대 세기)
        float progress = 1f - remaining / duration;
        float falloff = 1f - progress * progress;

        float nx = Mathf.Clamp((Mathf.PerlinNoise(seedX, noiseTime) * 2f - 1f) * NoiseGain, -1f, 1f);
        float ny = Mathf.Clamp((Mathf.PerlinNoise(seedY, noiseTime) * 2f - 1f) * NoiseGain, -1f, 1f);
        return new Vector2(nx * amountX, ny * amountY) * falloff;
    }
}
