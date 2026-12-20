// 벽 · 천장 · 바닥 감지
// 물리 콜라이더 크기를 기준으로 박스캐스트와 레이를 쏜다. 결과만 들고 있고 상태 전환은 하지 않는다.
// 몸통은 캡슐이다. 경사를 벽으로 보지 않도록 벽 박스는 아래쪽을 비워 두고,
// 발밑 지면의 법선과 "몸통 바닥 ~ 지면" 거리(GroundGap)를 함께 구해 지면 고정에 쓴다.

using System;
using UnityEngine;

public class GroundSensor
{
    private const float GroundRayMargin = 0.1f;
    private const float AirborneRayMargin = 0.05f;
    private const float WallBoxWidth = 0.1f;

    // 이 각도까지는 벽이 아니라 오를 수 있는 경사로 본다
    public const float MaxSlopeAngle = 50f;
    // 지면으로 끌어내릴 수 있는 최대 거리 (경사 꼭대기·내리막에서 뜨지 않게)
    public const float SnapDistance = 0.3f;
    // 이보다 수평에 가까운 법선만 "평평한 윗면"으로 본다 (모서리 균형 판정)
    private const float FlatNormalY = 0.99f;
    private const float CeilingSideInset = 0.05f;

    private readonly Transform center;
    private readonly Vector2 horizontalBoxSize; // 좌우 벽 (세로로 긴 박스, 발밑 경사 높이만큼 위로 올림)
    private readonly Vector2 verticalBoxSize;   // 천장 (가로로 긴 박스)
    private readonly float horizontalOffset;
    private readonly float wallBoxLift;         // 벽 박스 중심을 몸통 중심보다 올리는 양
    private readonly float verticalOffset;
    private readonly float airborneRayDistance;
    private readonly float halfHeight;
    private readonly float radius;              // 캡슐 바닥 반원의 반지름 (박스면 0)

    private int wallMask;
    private readonly int groundAndPlatformMask;

    private Vector2 leftFoot;
    private Vector2 rightFoot;

    public float FootOffset { get; }
    public float GroundRayDistance { get; }

    public bool WallLeft { get; private set; }
    public bool WallRight { get; private set; }
    public bool CeilingHit { get; private set; }
    public float CeilingGap { get; private set; }   // 천장까지 남은 거리 (이미 맞닿아 있거나 모르면 0)
    public bool Grounded { get; private set; }
    public bool AirborneGrounded { get; private set; }

    public RaycastHit2D GroundLeftHit { get; private set; }
    public RaycastHit2D GroundRightHit { get; private set; }
    public GameObject GroundObject { get; private set; }

    // 몸을 받치고 있는 지면의 법선과, 몸통 바닥에서 그 지면까지 남은 거리 (CheckGround 에서 갱신)
    public Vector2 GroundNormal { get; private set; } = Vector2.up;
    public float GroundGap { get; private set; }
    // 모서리에 걸친 발이 몸을 받치고 있다 (가운데 아래가 경사가 아님). 이 높이 아래로 내려가지 않는다.
    public bool LedgeHold { get; private set; }

    // 벽 판정 박스 (돌진 등에서 같은 기준으로 벽을 찾을 때 쓴다)
    public Vector2 WallBoxSize => horizontalBoxSize;
    public float WallBoxLift => wallBoxLift;

    // radius: 캡슐 바닥 반원의 반지름. 박스 콜라이더면 0.
    public GroundSensor(Transform center, Vector2 physicsSize, float radius, int wallMask, int groundAndPlatformMask)
    {
        this.center = center;
        this.radius = radius;
        this.wallMask = wallMask;
        this.groundAndPlatformMask = groundAndPlatformMask;

        // 최대 경사 위에 섰을 때, 벽 박스 바깥 끝 아래의 경사면이 몸통 바닥보다 얼마나 높은지
        float tan = Mathf.Tan(MaxSlopeAngle * Mathf.Deg2Rad);
        float cos = Mathf.Cos(MaxSlopeAngle * Mathf.Deg2Rad);
        float half = physicsSize.x * 0.5f;
        float slopeRise = (half + WallBoxWidth * 0.5f) * tan - radius * (1f / cos - 1f);
        float bottomCut = Mathf.Clamp(slopeRise + 0.02f, 0f, physicsSize.y * 0.6f);

        horizontalBoxSize = new Vector2(WallBoxWidth, physicsSize.y - bottomCut);
        wallBoxLift = bottomCut * 0.5f;
        // 천장 박스는 양옆을 조금 좁힌다. 몸통 폭 그대로면 벽에 딱 붙었을 때(벽에 대시 등) 옆 벽을 천장으로 보고
        // 점프하자마자 천장 매달림으로 멈춘다.
        verticalBoxSize = new Vector2(Mathf.Max(physicsSize.x - CeilingSideInset * 2f, 0.1f), 0.1f);
        horizontalOffset = half;
        verticalOffset = physicsSize.y * 0.5f;
        halfHeight = physicsSize.y * 0.5f;
        FootOffset = half;
        GroundRayDistance = halfHeight + GroundRayMargin;
        airborneRayDistance = halfHeight + AirborneRayMargin;
    }

    // 플레이어는 벽 판정 몬스터(WallBody)도 벽으로 본다
    public void SetWallMask(int mask)
    {
        wallMask = mask;
    }

    public int WallMask => wallMask;

    // isIgnoredWall: 타고 있는 발판처럼 벽으로 치지 않을 콜라이더
    public void CheckWalls(Func<Collider2D, bool> isIgnoredWall)
    {
        Vector2 origin = (Vector2)center.position + Vector2.up * wallBoxLift;
        var left = Physics2D.BoxCast(origin + Vector2.left * horizontalOffset, horizontalBoxSize, 0f, Vector2.left, 0, wallMask);
        var right = Physics2D.BoxCast(origin + Vector2.right * horizontalOffset, horizontalBoxSize, 0f, Vector2.right, 0, wallMask);

        WallLeft = left.collider && !isIgnoredWall(left.collider);
        WallRight = right.collider && !isIgnoredWall(right.collider);
    }

    // lookAhead: 이번 스텝에 올라갈 거리. 그만큼 위까지 미리 본다.
    // 빠르게 올라갈 때 지금 위치만 보면, 그 스텝 안에서 물리 엔진이 먼저 머리를 멈추고 위쪽 속도를 지워 버려 놓친다.
    public void CheckCeiling(float lookAhead = 0f)
    {
        Vector2 origin = center.position;
        var hit = Physics2D.BoxCast(origin + Vector2.up * verticalOffset, verticalBoxSize, 0f, Vector2.up, Mathf.Max(lookAhead, 0f), wallMask);
        CeilingHit = hit.collider;
        // 머리(몸통 위끝)와 천장 사이 거리. 박스가 머리보다 절반 높이만큼 위로 나와 있으므로 그만큼 더한다.
        CeilingGap = hit.collider && hit.distance > 0f ? hit.distance + verticalBoxSize.y * 0.5f : 0f;
    }

    // extraDistance: 빠르게 내려가는 발판 위에서 한 프레임 떨어지지 않도록 늘리는 거리
    // isIgnored: 통과 중인 발판
    public void CheckGround(float extraDistance, Func<Collider2D, bool> isIgnored)
    {
        UpdateFeet();
        float distance = GroundRayDistance + extraDistance;

        GroundLeftHit = Physics2D.Raycast(leftFoot, Vector2.down, distance, groundAndPlatformMask);
        GroundRightHit = Physics2D.Raycast(rightFoot, Vector2.down, distance, groundAndPlatformMask);

        if (GroundLeftHit.collider)
            GroundObject = GroundLeftHit.collider.gameObject;
        if (GroundRightHit.collider)
            GroundObject = GroundRightHit.collider.gameObject;

        Grounded = IsLanded(GroundLeftHit, GroundRightHit, isIgnored);
        UpdateSupport(distance, isIgnored);
    }

    // 에어본 중 착지 판정 (일반 판정보다 짧은 레이)
    public void CheckAirborneGround(Func<Collider2D, bool> isIgnored)
    {
        UpdateFeet();
        var left = Physics2D.Raycast(leftFoot, Vector2.down, airborneRayDistance, groundAndPlatformMask);
        var right = Physics2D.Raycast(rightFoot, Vector2.down, airborneRayDistance, groundAndPlatformMask);

        AirborneGrounded = IsLanded(left, right, isIgnored);
    }

    // 지금 발밑 콜라이더를 즉시 다시 찍는다 (대시 종료 시점 판정용)
    public void ProbeFeet(out RaycastHit2D left, out RaycastHit2D right)
    {
        UpdateFeet();
        left = Physics2D.Raycast(leftFoot, Vector2.down, GroundRayDistance, groundAndPlatformMask);
        right = Physics2D.Raycast(rightFoot, Vector2.down, GroundRayDistance, groundAndPlatformMask);
    }

    public void DrawGizmos(bool airborne)
    {
        Vector2 origin = center.position;

        Vector2 wallOrigin = origin + Vector2.up * wallBoxLift;
        Gizmos.color = WallLeft ? Color.blue : Color.red;
        Gizmos.DrawWireCube(wallOrigin + Vector2.left * horizontalOffset, horizontalBoxSize);
        Gizmos.color = WallRight ? Color.blue : Color.red;
        Gizmos.DrawWireCube(wallOrigin + Vector2.right * horizontalOffset, horizontalBoxSize);
        Gizmos.color = CeilingHit ? Color.blue : Color.red;
        Gizmos.DrawWireCube(origin + Vector2.up * verticalOffset, verticalBoxSize);

        float distance = airborne ? airborneRayDistance : GroundRayDistance;
        Gizmos.color = Grounded ? Color.blue : Color.red;
        Gizmos.DrawLine(leftFoot, leftFoot + Vector2.down * distance);
        Gizmos.DrawLine(rightFoot, rightFoot + Vector2.down * distance);
    }

    // 몸을 받치는 지면을 고른다. 후보는 가운데 레이와 평평한 윗면에 닿은 양 발 레이.
    // - 가운데가 경사를 맞히면 경사를 따른다 (경사 꼭대기에서 평지 높이에 머물다 한 번에 떨어지지 않게).
    // - 그 밖에는 바닥까지 거리가 가장 짧은 쪽이 받치고 있다고 본다.
    //   모서리에 한 발만 걸친 경우 가운데 레이는 아래층을 맞히지만, 걸친 발이 더 가까우므로 그 높이를 유지한다.
    private void UpdateSupport(float footDistance, Func<Collider2D, bool> isIgnored)
    {
        GroundNormal = Vector2.up;
        GroundGap = float.MaxValue;
        LedgeHold = false;

        Vector2 origin = center.position;
        var mid = Physics2D.Raycast(origin, Vector2.down, footDistance + SnapDistance, groundAndPlatformMask);
        if (mid.collider && !isIgnored(mid.collider) && mid.normal.y > 0.01f)
        {
            // 경사 위의 캡슐은 반원이 경사면에 접하므로, 가운데 아래 지면보다 r(1/cos - 1) 만큼 떠 있다
            float rest = halfHeight + radius * (1f / mid.normal.y - 1f);
            GroundGap = mid.distance - rest;
            GroundNormal = mid.normal;

            if (mid.normal.y < FlatNormalY && GroundGap <= SnapDistance)
                return;
        }

        ConsiderFlatFoot(GroundLeftHit, isIgnored);
        ConsiderFlatFoot(GroundRightHit, isIgnored);

        if (GroundGap == float.MaxValue)
            GroundGap = 0f;
    }

    private void ConsiderFlatFoot(RaycastHit2D hit, Func<Collider2D, bool> isIgnored)
    {
        if (!hit.collider || isIgnored(hit.collider) || hit.normal.y < FlatNormalY)
            return;

        float gap = hit.distance - halfHeight;
        if (gap >= GroundGap)
            return;

        GroundGap = gap;
        GroundNormal = hit.normal;
        LedgeHold = true;
    }

    private void UpdateFeet()
    {
        Vector2 origin = center.position;
        leftFoot = origin + new Vector2(-FootOffset, 0);
        rightFoot = origin + new Vector2(FootOffset, 0);
    }

    // 한쪽 발이라도 통과 중인 발판에 닿아 있으면 착지로 보지 않는다 (발판을 뚫고 올라가는 도중 착지 방지)
    private static bool IsLanded(RaycastHit2D left, RaycastHit2D right, Func<Collider2D, bool> isIgnored)
    {
        if (!left.collider && !right.collider)
            return false;

        if (left.collider && isIgnored(left.collider))
            return false;
        if (right.collider && isIgnored(right.collider))
            return false;

        return true;
    }
}
