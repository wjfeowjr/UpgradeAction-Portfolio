// 몬스터의 감지 판정
// 범위는 몬스터 중심 높이(centerOffsetY) 기준의 반경 (x, y) 사각형이고,
// 플레이어는 몸통 좌우 끝과 중심 높이로 판정한다.

using UnityEngine;

public static class MonsterSenses
{
    // 플레이어 몸통이 몬스터 기준 사각형 안에 걸치는가
    public static bool InBox(Vector2 monsterPos, float centerOffsetY, Vector2 range, Character target)
    {
        if (range == Vector2.zero || !target)
            return false;

        float centerY = target.CenterPos.position.y;
        return target.BodyRightX > monsterPos.x - range.x &&
               target.BodyLeftX < monsterPos.x + range.x &&
               centerY > monsterPos.y - range.y + centerOffsetY &&
               centerY < monsterPos.y + range.y + centerOffsetY;
    }

    // 몬스터 중심에서 플레이어 중심까지 가리는 것이 없는가 (지형 너머의 플레이어는 보지 못한다)
    public static bool CanSee(Vector2 from, Character target, int mask)
    {
        if (!target)
            return false;

        Vector2 to = target.CenterPos.position;
        Vector2 diff = to - from;
        float distance = diff.magnitude;
        if (distance <= 0f)
            return true;

        var hit = Physics2D.Raycast(from, diff / distance, distance, mask);
        return hit.collider && hit.collider.CompareTag(GameTags.Player);
    }
}
