// 포물선 계산 (몬스터 점프 공격 등)
// gravityScale 은 Rigidbody2D.gravityScale 과 같은 배율이다 (실제 중력 = Physics2D.gravity.y × 배율).

using UnityEngine;

public static class Ballistics
{
    // start 에서 target 까지, 둘 중 높은 곳보다 height 만큼 더 올라갔다가 떨어지는 초기 속도.
    // 올라갈 때와 내려갈 때 중력이 다를 수 있다 (내려올 때 무겁게).
    public static Vector2 ArcVelocity(Vector2 start, Vector2 target, float height, float upGravityScale, float downGravityScale)
    {
        float gravityUp = Physics2D.gravity.y * upGravityScale;
        float gravityDown = Physics2D.gravity.y * downGravityScale;
        float peakY = Mathf.Max(start.y, target.y) + height;

        float up = peakY - start.y;
        float down = peakY - target.y;
        float vy = Mathf.Sqrt(-2f * gravityUp * up);
        float timeUp = Mathf.Sqrt(-2f * up / gravityUp);
        float timeDown = Mathf.Sqrt(-2f * down / gravityDown);

        float vx = (target.x - start.x) / (timeUp + timeDown);
        return new Vector2(vx, vy);
    }

    // time 초 뒤에 end 에 닿는 초기 속도
    public static Vector2 VelocityForTime(Vector2 start, Vector2 end, float time, float gravityScale)
    {
        float g = -Physics2D.gravity.y * gravityScale;
        Vector2 d = end - start;
        return new Vector2(d.x / time, (d.y + 0.5f * g * time * time) / time);
    }

    // 같은 높이에 착지: height 만큼 뛰어올라 end.x 에 내려오는 초기 속도
    public static Vector2 VelocityForHeight(Vector2 start, Vector2 end, float height, float gravityScale)
    {
        float g = -Physics2D.gravity.y * gravityScale;
        float vy = Mathf.Sqrt(2f * g * height);
        float flightTime = 2f * vy / g;
        return new Vector2((end.x - start.x) / flightTime, vy);
    }
}
