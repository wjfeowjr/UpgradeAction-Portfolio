// 직선 투사체
// 이동과 소멸만 담당한다. 피해 판정은 같은 오브젝트의 Attack 이 한다.
// 데이터는 Missile.json. CombatSpawner 가 붙이고 세팅한다.

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public enum MissileType
{
    Horizontal,
    Vertical,
}

public class Missile : MonoBehaviour, IProjectile
{
    private const float AfterImageTime = 1.0f;

    [SerializeField] private string id;
    [SerializeField] private MissileType type;
    [SerializeField] private float speed;
    [SerializeField] private float limitLength;
    [SerializeField] private Vector2 dir;

    private readonly List<string> hitTags = new List<string>();
    private readonly List<string> spawnObjects = new List<string>();
    private bool hitSpawn;       // true 면 무언가에 부딪혔을 때만 폭발 오브젝트를 만든다
    private bool afterImage;     // 폭발 후 잠시 남겨 둔다 (잔상)
    private float defaultLimit;

    // 폭발 시 공격 소환 (id, 위치), 파괴 시 이펙트 소환 (id, 위치)
    private Action<string, Transform> onExplode;
    private Action<string, Vector3> onBlocked;

    private Vector2 startPos;
    private bool hasLimit;
    private bool isDeleted;

    private Rigidbody2D body;
    private BoxCollider2D myCollider;
    private SpriteRenderer sprite;
    private Spin spin;
    private int groundMask;
    private CancellationTokenSource afterImageCancellation;

    public Faction OwnerFaction { get; private set; }
    public bool IsBoss { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        if (body)
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

        myCollider = GetComponent<BoxCollider2D>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        spin = GetComponentInChildren<Spin>();
        groundMask = GameLayers.Mask(GameLayers.Ground);
    }

    private void OnEnable()
    {
        isDeleted = false;
        if (myCollider)
            myCollider.enabled = true;
        if (sprite)
            sprite.enabled = true;

        afterImageCancellation?.Cancel();
    }

    private void OnDestroy()
    {
        afterImageCancellation?.Dispose();
    }

    private void Update()
    {
        MoveForward();
    }

    public void Setup(MissileData data, Vector2 direction, Faction owner, bool isBoss,
                      Action<string, Transform> explode, Action<string, Vector3> blocked)
    {
        id = data.id;
        type = TableParse.Enum<MissileType>(data.type);
        speed = data.speed;
        defaultLimit = data.limitLength;
        hitSpawn = data.hitSpawn;
        afterImage = data.afterImage;
        dir = direction;
        OwnerFaction = owner;
        IsBoss = isBoss;
        onExplode = explode;
        onBlocked = blocked;

        FillList(hitTags, data.hitTag);
        FillList(spawnObjects, data.spawnObject);

        limitLength = defaultLimit;
        if (type == MissileType.Horizontal)
            limitLength = MeasureLimitToWall();
    }

    // 투사체 특성: 사거리 끝 폭발, 관통, 사거리 증가
    public void ApplyAttributes(ISkillAttributeQuery attributes)
    {
        foreach (string passive in attributes.GetPassives(id))
        {
            if (passive == AttributeIds.LimitExplosion)
                hitSpawn = false;
            else if (passive == AttributeIds.PiercingMissile)
                hitTags.Remove(GameTags.Monster);
        }

        foreach (var upgrade in attributes.GetUpgrades(id))
        {
            if (upgrade.upgradeId == AttributeIds.ReachUp)
                limitLength *= 1 + upgrade.upgradeValue * 0.01f;
        }
    }

    // 사거리 측정을 시작하고 그래픽 방향을 맞춘다
    public void Launch()
    {
        hasLimit = limitLength != 0;
        startPos = transform.position;

        bool positive = type == MissileType.Horizontal ? dir == Vector2.right : speed > 0;
        bool negative = type == MissileType.Horizontal ? dir == Vector2.left : speed <= 0;
        if (!positive && !negative)
            return;

        if (sprite)
        {
            if (type == MissileType.Horizontal)
                sprite.flipX = negative;
            else
                sprite.flipY = negative;
        }

        if (spin)
            spin.SetSpinSpeed(positive);
    }

    // 날아가는 방향을 target 쪽으로 기울인다 (조준 사격). 왼쪽으로 쏜 투사체는 180도 뒤집어 맞춘다.
    public void LookAtTarget(Vector2 target)
    {
        if (dir == Vector2.left)
            transform.LookAt2D(target, -180);
        else if (dir == Vector2.right)
            transform.LookAt2D(target);
    }

    // 폭발 오브젝트 추가 (특성)
    public void AddSpawnObject(string objectId)
    {
        spawnObjects.Add(objectId);
    }

    public void Delete()
    {
        gameObject.SetActive(false);
        onBlocked?.Invoke(CombatIds.ProjectileDestroyEffect, transform.position);
    }

    private void MoveForward()
    {
        if (isDeleted)
            return;

        var step = type == MissileType.Horizontal ? dir : Vector2.up;
        transform.Translate(step * (speed * Time.deltaTime));

        if (!hasLimit)
            return;

        // 출발점 기준 누적 거리로 판정한다 (회전된 투사체도 정확)
        Vector2 moved = (Vector2)transform.position - startPos;
        if (moved.magnitude < limitLength)
            return;

        transform.position = startPos + moved.normalized * limitLength;
        Explode(false).Forget();
    }

    private async UniTaskVoid Explode(bool isCollision)
    {
        if (isDeleted)
            return;
        isDeleted = true;

        await UniTask.Yield();

        // 사거리 끝에서는 hitSpawn 이 꺼져 있거나 벽 때문에 사거리가 줄었을 때만 폭발한다
        bool spawn = isCollision || !hitSpawn || limitLength < defaultLimit;
        if (spawn)
        {
            foreach (string spawnId in spawnObjects)
                onExplode?.Invoke(spawnId, transform);
        }

        if (myCollider)
            myCollider.enabled = false;
        if (sprite)
            sprite.enabled = false;

        if (afterImage)
        {
            afterImageCancellation?.Dispose();
            afterImageCancellation = new CancellationTokenSource();
            if (!await Wait.Seconds(AfterImageTime, afterImageCancellation.Token))
                return;
        }

        if (this)
            gameObject.SetActive(false);
    }

    // 소멸만 판단한다. 피해 판정은 Attack 이 한다.
    private void OnTriggerEnter2D(Collider2D col)
    {
        foreach (string hitTag in hitTags)
        {
            if (!col.CompareTag(hitTag))
                continue;

            if (hitTag is GameTags.Player or GameTags.Monster)
            {
                var character = col.GetComponent<Character>();
                if (character && (character.Dodge || character.IsDie))
                    return;

                // 캐릭터의 물리 콜라이더가 아니라 피격 판정(트리거)에 닿았을 때만
                if (!col.isTrigger)
                    return;
            }

            // 지형은 진행 방향 앞쪽에 부딪혔을 때만 인정한다
            // (벽에 겹쳐 생성되거나 발밑 지형을 스치는 경우 오작동 방지)
            if (OwnerFaction != Faction.Monster && hitTag == GameTags.Ground && !IsAhead(col))
                return;

            Explode(true).Forget();
            return;
        }
    }

    private bool IsAhead(Collider2D col)
    {
        Vector2 myPoint = transform.position;
        Vector2 contact = col.ClosestPoint(myPoint);
        Vector2 moveDir = type == MissileType.Horizontal
            ? (Vector2)transform.TransformDirection(dir)
            : (Vector2)transform.TransformDirection(Vector2.up * Mathf.Sign(speed));

        return Vector2.Dot(contact - myPoint, moveDir.normalized) >= 0.01f;
    }

    // 벽까지의 거리로 사거리를 줄인다
    private float MeasureLimitToWall()
    {
        if (dir != Vector2.left && dir != Vector2.right)
            return defaultLimit;

        Vector2 rayDir = dir == Vector2.right ? transform.right : -transform.right;
        var hit = Physics2D.Raycast(transform.position, rayDir, defaultLimit, groundMask);
        if (!hit.collider || !myCollider)
            return defaultLimit;

        return Vector2.Distance(transform.position, hit.point) - myCollider.size.x * 0.5f;
    }

    private static void FillList(List<string> list, string csv)
    {
        list.Clear();
        foreach (string item in (csv ?? string.Empty).Split(','))
        {
            if (!string.IsNullOrWhiteSpace(item))
                list.Add(item.Trim());
        }
    }
}
