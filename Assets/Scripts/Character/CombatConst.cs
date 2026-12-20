// 피격 리액션 · 물리 수치

public static class CombatConst
{
    public const float BasicGravity = 1.0f;     // 에어본 중 중력
    public const float MaxFallSpeed = 30f;      // 최대 낙하 속도
    public const float CeilingHangTime = 0.08f; // 천장에 머리를 박았을 때 멈추는 시간

    public const float DownSecond = 0.9f;       // 다운 후 일어나기까지
    public const float ReboundSecond = 0.05f;   // 첫 착지 후 다시 튀어오르기까지
    public const float ReboundForce = 3.0f;     // 튀어오르는 힘
    public const float MinAirborneVelocity = 3.0f;

    public const float KnockBackTime = 0.1f;

    public const float GrabbedSpeed = 30.0f;
    public const float GrabbedBoundX = 8.0f;
    public const float GrabbedBoundY = 10.0f;

    public const float HitFlashSecond = 0.075f; // 맞았을 때 하얗게 번쩍이는 시간
    public const float BlinkSecond = 0.1f;      // 사라질 때 깜빡이는 간격
    public const int BlinkCount = 7;

    public const float DashCancelEffectDelay = 0.8f; // 대시가 끊겼을 때 잔상 정리까지
}
