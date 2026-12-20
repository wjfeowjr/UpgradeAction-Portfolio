// 좌우 벽 사이 좌표 (보스 패턴용: 방 가운데로 돌진, 벽 사이 무작위 위치에 낙석 등)
// origin 에서 좌우로 레이를 쏴 양쪽 벽을 찾는다. 한쪽이라도 못 찾으면 기본값을 돌려준다.

using UnityEngine;

public static class WallProbe
{
    private const float RayDistance = 100f;

    // 좌우 벽 사이의 중앙 좌표 (y 는 origin 그대로). 벽을 못 찾으면 origin.
    public static Vector2 Center(Vector2 origin, int wallMask)
    {
        if (!TryFindWalls(origin, wallMask, out float leftX, out float rightX))
            return origin;

        return new Vector2((leftX + rightX) * 0.5f, origin.y);
    }

    // 좌우 벽에서 halfWidth 만큼 떨어진 범위 안의 무작위 x. 벽을 못 찾으면 0.
    public static float RandomX(Vector2 origin, int wallMask, float halfWidth)
    {
        if (!TryFindWalls(origin, wallMask, out float leftX, out float rightX))
            return 0;

        return Random.Range(leftX + halfWidth, rightX - halfWidth);
    }

    private static bool TryFindWalls(Vector2 origin, int wallMask, out float leftX, out float rightX)
    {
        var left = Physics2D.Raycast(origin, Vector2.left, RayDistance, wallMask);
        var right = Physics2D.Raycast(origin, Vector2.right, RayDistance, wallMask);
        leftX = left.point.x;
        rightX = right.point.x;
        return left.collider && right.collider;
    }
}
