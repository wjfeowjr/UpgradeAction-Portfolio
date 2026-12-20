// 통과 가능한 발판(Platform) 처리
// 캐릭터가 발판보다 아래에 있으면 충돌을 꺼서 뚫고 올라가게 하고, 발판 높이를 넘으면 다시 켠다.
// 아랫점프·대시 중에는 서 있던 발판을 강제로 통과시킨다.
// 움직이는 발판(IMovingPlatform) 위에 서 있는지도 여기서 관리한다.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public class PlatformHandler
{
    // 위쪽 발판을 미리 찾아 통과시킬 범위
    private static readonly Vector2 UpCheckSize = new Vector2(10, 10);
    // 발판 윗면에서 이만큼 아래를 기준 높이로 쓴다
    private const float HeightMargin = 0.2f;

    [SerializeField] private PlatformObject lastStandPlatform = new PlatformObject();
    [SerializeField] private List<PlatformObject> ignoreList = new List<PlatformObject>();

    private Collider2D physicsCollider;
    private Transform owner;
    private int platformMask;
    private Vector2 upCheckCenter;

    public PlatformObject LastStand => lastStandPlatform;
    public IMovingPlatform CurrentMoving { get; set; }
    public bool IsOnPlatform { get; set; }

    // 아랫점프 중 (통과 중인 발판의 충돌을 되살리지 않는다)
    public bool DownJumping { get; set; }

    public void Init(Transform owner, Collider2D physicsCollider, int platformMask)
    {
        this.owner = owner;
        this.physicsCollider = physicsCollider;
        this.platformMask = platformMask;
    }

    public bool IsIgnored(Collider2D col)
    {
        return col && ignoreList.Exists(x => x.collider == col);
    }

    // 지금 타고 있는 움직이는 발판의 콜라이더인지 (벽으로 치지 않는다)
    public bool IsRiding(Collider2D col)
    {
        if (CurrentMoving == null || !col)
            return false;

        return col.GetComponentInParent<IMovingPlatform>() == CurrentMoving;
    }

    // 활성화 시 기존 무시 목록을 다시 적용한다
    public void ReapplyIgnores()
    {
        foreach (var platform in ignoreList)
        {
            if (platform.collider)
                Physics2D.IgnoreCollision(physicsCollider, platform.collider, true);
        }
    }

    // 머리 위 발판을 미리 무시 목록에 넣는다
    public void CheckUpPlatforms()
    {
        upCheckCenter = new Vector2(owner.position.x, owner.position.y + UpCheckSize.y * 0.5f + 0.1f);
        foreach (var col in Physics2D.OverlapBoxAll(upCheckCenter, UpCheckSize, 0, platformMask))
            Ignore(col);
    }

    // 서 있던 발판보다 아래로 내려갔으면 그 발판을 통과시킨다
    public void IgnoreLastStandIfBelow()
    {
        if (!lastStandPlatform.collider || !lastStandPlatform.collider.gameObject.activeInHierarchy)
            return;

        if (owner.position.y < lastStandPlatform.height)
            Ignore(lastStandPlatform);
    }

    // 발판 높이를 넘은 것은 충돌을 되살린다. 아랫점프·대시 중에는 하지 않는다.
    public void RestorePassedPlatforms(bool blocked)
    {
        if (ignoreList.Count == 0 || DownJumping || blocked)
            return;

        PlatformObject passed = null;
        foreach (var platform in ignoreList)
        {
            if (owner.position.y > platform.height)
            {
                if (platform.collider)
                    Physics2D.IgnoreCollision(physicsCollider, platform.collider, false);
                passed = platform;
            }
        }

        // 한 프레임에 하나씩 정리한다 (기존 동작과 동일)
        if (passed != null)
            ignoreList.Remove(passed);
    }

    // 콜라이더를 무시 목록에 넣는다. force 가 아니면 캐릭터가 발판 높이보다 아래일 때만.
    public void Ignore(Collider2D col, bool force = false)
    {
        float height = ColliderHeight(col);
        if (owner.position.y >= height && !force)
            return;
        if (IsIgnored(col))
            return;

        var moving = col.GetComponentInParent<IMovingPlatform>();
        PlatformObject entry;
        if (moving != null)
            entry = moving.PlatformObject;
        else if (col == lastStandPlatform.collider)
            entry = lastStandPlatform;
        else
            entry = new PlatformObject { collider = col, height = height };

        ignoreList.Add(entry);
        Physics2D.IgnoreCollision(physicsCollider, col, true);
    }

    public void Ignore(PlatformObject platform, bool force = false)
    {
        if (platform == null || !platform.collider)
            return;

        float height = ColliderHeight(platform.collider);
        if (owner.position.y >= height && !force)
            return;

        Physics2D.IgnoreCollision(physicsCollider, platform.collider, true);
        if (!IsIgnored(platform.collider))
            ignoreList.Add(platform);
    }

    // 착지한 발판 정보를 갱신한다. 발밑이 전부 Platform 태그일 때만 "발판 위"로 본다.
    public void UpdateStandPlatform(RaycastHit2D left, RaycastHit2D right)
    {
        bool leftPlatform = left && left.collider.CompareTag(GameTags.Platform);
        bool rightPlatform = right && right.collider.CompareTag(GameTags.Platform);
        bool leftGround = left && left.collider.CompareTag(GameTags.Ground);
        bool rightGround = right && right.collider.CompareTag(GameTags.Ground);

        // 움직이는 발판은 태그와 무관하게 잡는다 (Ground 태그 엘리베이터도 같이 움직여야 한다)
        IMovingPlatform moving = null;
        if (left.collider)
            moving = left.collider.GetComponentInParent<IMovingPlatform>();
        if (moving == null && right.collider)
            moving = right.collider.GetComponentInParent<IMovingPlatform>();
        CurrentMoving = moving;

        if (!(leftPlatform || rightPlatform) || leftGround || rightGround)
        {
            IsOnPlatform = false;
            return;
        }

        IsOnPlatform = true;
        if (leftPlatform)
            SetLastStand(left.collider);
        if (rightPlatform)
            SetLastStand(right.collider);
    }

    // 발밑 콜라이더가 무시 목록에 있고 그 위에 서 있으면 충돌을 되살린다 (대시 종료 시 즉시 착지 판정)
    public void RestoreUnderFeet(Collider2D left, Collider2D right)
    {
        for (int i = ignoreList.Count - 1; i >= 0; i--)
        {
            var platform = ignoreList[i];
            bool underFoot = left == platform.collider || right == platform.collider;
            if (!underFoot || owner.position.y <= platform.height)
                continue;

            Physics2D.IgnoreCollision(physicsCollider, platform.collider, false);
            ignoreList.RemoveAt(i);
        }
    }

    // 움직이는 발판의 PlatformObject 를 참조 중일 수 있으므로 필드를 고치지 않고 새로 만든다
    public void ClearLastStand()
    {
        lastStandPlatform = new PlatformObject();
    }

    public void Clear()
    {
        foreach (var platform in ignoreList)
        {
            if (platform.collider)
                Physics2D.IgnoreCollision(physicsCollider, platform.collider, false);
        }
        ignoreList.Clear();
    }

    public void DrawGizmos()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(upCheckCenter, UpCheckSize);
    }

    private void SetLastStand(Collider2D col)
    {
        var moving = col.GetComponentInParent<IMovingPlatform>();
        if (moving != null)
        {
            CurrentMoving = moving;
            // 움직이는 발판은 매 프레임 높이가 갱신되므로 같은 객체를 참조한다
            lastStandPlatform = moving.PlatformObject;
        }
        else
        {
            lastStandPlatform = new PlatformObject { collider = col, height = ColliderHeight(col) };
        }
    }

    // 이 높이보다 위에 있으면 발판 충돌을 되살린다
    public static float ColliderHeight(Collider2D col)
    {
        if (!col)
            return 0;

        // 타일맵은 CompositeCollider2D 로 충돌하는 경우가 있어 같은 오브젝트의 컴포넌트로 판단한다
        float height = 0;
        var box = col.GetComponent<BoxCollider2D>();
        if (box)
            height = col.transform.position.y + box.size.y * 0.5f + col.offset.y - HeightMargin;

        if (col.GetComponent<TilemapCollider2D>())
        {
            var tilemap = col.GetComponent<Tilemap>();
            if (tilemap && tilemap.layoutGrid)
            {
                float halfCell = tilemap.layoutGrid.cellSize.y * 0.5f;
                foreach (var pos in tilemap.cellBounds.allPositionsWithin)
                {
                    if (!tilemap.HasTile(pos))
                        continue;

                    height = tilemap.GetCellCenterWorld(pos).y + halfCell - HeightMargin;
                    break;
                }
            }
        }

        return (float)Math.Round(height, 2);
    }
}
