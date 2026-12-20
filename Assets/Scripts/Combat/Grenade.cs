// 포물선으로 던지는 투사체 (수류탄 등)
// 던지기 · 튕김 · 폭발만 담당한다. 피해 판정은 폭발로 소환되는 공격이 한다.
// 데이터는 Grenade.json. CombatSpawner 가 붙이고 세팅한다.

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

public class Grenade : MonoBehaviour, IProjectile
{
    private const float SpinSpeed = 720f;
    private const float GroundDrag = 1.0f;
    private const float GroundAngularDrag = 2.0f;
    private const float StopThreshold = 0.1f;
    private const float AirDrag = 0f;
    private const float AirAngularDrag = 0.05f;
    private const float MaxFallSpeed = 30f;

    [SerializeField] private string id;
    [SerializeField] private Vector2 minForce;
    [SerializeField] private Vector2 maxForce;
    [SerializeField] private Vector2 throwForce;
    [SerializeField] private Vector2 dir;

    private readonly List<string> hitTags = new List<string>();
    private readonly List<string> spawnObjects = new List<string>();
    private float armTime;      // 이 시간 전에는 지형에 닿아도 터지지 않는다
    private bool spinGrenade;
    private bool dirObject;

    // 폭발 시 공격 소환 (id, 위치), 파괴 시 이펙트 소환 (id, 위치)
    private Action<string, Transform> onExplode;
    private Action<string, Vector3> onBlocked;

    private Rigidbody2D body;
    private Collider2D myCollider;
    private bool isDeleted;
    private bool isGrounded;
    private float elapsed;
    private CancellationTokenSource explodeCancellation;

    public Faction OwnerFaction { get; private set; }
    public bool IsBoss { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        myCollider = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        myCollider.enabled = true;
        isDeleted = false;
        elapsed = 0;
    }

    private void OnDisable()
    {
        explodeCancellation?.Cancel();
        explodeCancellation?.Dispose();
        explodeCancellation = null;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        // 최대 낙하 속도
        if (body.bodyType == RigidbodyType2D.Dynamic && body.linearVelocityY < -MaxFallSpeed)
            body.linearVelocityY = -MaxFallSpeed;
    }

    private void FixedUpdate()
    {
        if (!isGrounded)
            return;

        // 땅에서 충분히 느려지면 완전히 멈춘다
        if (body.linearVelocity.magnitude < StopThreshold)
            body.linearVelocity = Vector2.zero;
        if (Mathf.Abs(body.angularVelocity) < StopThreshold)
            body.angularVelocity = 0f;
    }

    public void Setup(GrenadeData data, Vector2 direction, Faction owner, bool isBoss,
                      Action<string, Transform> explode, Action<string, Vector3> blocked)
    {
        id = data.id;
        minForce = ParseForce(data.minForce);
        maxForce = ParseForce(data.maxForce);
        armTime = data.timer;
        spinGrenade = data.spinGrenade;
        dirObject = data.dirObject;
        dir = direction;
        OwnerFaction = owner;
        IsBoss = isBoss;
        onExplode = explode;
        onBlocked = blocked;

        FillList(hitTags, data.hitTag);
        FillList(spawnObjects, data.spawnObject);

        RollThrowForce();
    }

    // 시전자 없이 세팅한다 (Platform 의 먼지 수류탄)
    public void Setup(GrenadeData data, Vector2 direction, Action<string, Transform, int, Vector2> explode,
                          Action<string, Vector2> blocked = null)
    {
        Setup(data, direction, Faction.None, false,
            (spawnId, at) => explode?.Invoke(spawnId, at, 0, default),
            (effectId, at) => blocked?.Invoke(effectId, at));
    }

    // 던지는 힘 범위를 바꾼다 (특성: 멈출 수 없는 투척)
    public void SetForceRange(Vector2 min, Vector2 max)
    {
        minForce = min;
        maxForce = max;
        RollThrowForce();
    }

    // 힘 범위를 넓혀 다시 던진다 (특성: 정신나간 폭탄광의 추가 수류탄)
    public void ThrowSpread(float spreadX, float spreadY)
    {
        maxForce = new Vector2(maxForce.x + spreadX, maxForce.y + spreadY);
        minForce = new Vector2(minForce.x - spreadX, minForce.y - spreadY);
        RollThrowForce();
        Throw();
    }

    public void Throw()
    {
        ResetFlight();
        body.linearVelocity = throwForce;
        ApplySpin();
    }

    // 목표 지점에 떨어지도록 던진다. 최고점은 둘 중 높은 곳 + 던지는 힘의 y.
    public void ThrowAt(Vector2 target)
    {
        ResetFlight();
        body.linearVelocity = VelocityToReach(transform.position, target, throwForce.y);
        ApplySpin();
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

    private void RollThrowForce()
    {
        float x = Random.Range(minForce.x, maxForce.x);
        float y = Random.Range(minForce.y, maxForce.y);
        if (dirObject && dir == Vector2.left)
            x = -x;

        throwForce = new Vector2(x, y);
    }

    private void ResetFlight()
    {
        isGrounded = false;
        body.linearDamping = AirDrag;
        body.angularDamping = AirAngularDrag;
    }

    private void ApplySpin()
    {
        if (spinGrenade)
            body.angularVelocity = body.linearVelocity.x >= 0 ? -SpinSpeed : SpinSpeed;
    }

    // 한 프레임 뒤에 폭발 오브젝트를 소환하고 사라진다
    private async UniTaskVoid Explode()
    {
        if (isDeleted)
            return;
        isDeleted = true;

        explodeCancellation = new CancellationTokenSource();
        if (await UniTask.Yield(explodeCancellation.Token).SuppressCancellationThrow())
            return;

        foreach (string spawnId in spawnObjects)
            onExplode?.Invoke(spawnId, transform);

        myCollider.enabled = false;
        gameObject.SetActive(false);
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (col.gameObject.CompareTag(GameTags.Ground) || col.gameObject.CompareTag(GameTags.Platform))
        {
            isGrounded = true;
            body.linearDamping = GroundDrag;
            body.angularDamping = GroundAngularDrag;
        }
    }

    // 폭발 여부만 판단한다. 피해 판정은 폭발 오브젝트가 한다.
    private void OnTriggerEnter2D(Collider2D col)
    {
        foreach (string hitTag in hitTags)
        {
            if (!col.CompareTag(hitTag))
                continue;

            if (hitTag is GameTags.Ground or GameTags.Platform && elapsed < armTime)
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

            Explode().Forget();
            return;
        }
    }

    private static Vector2 VelocityToReach(Vector2 start, Vector2 target, float height)
    {
        float gravity = Physics2D.gravity.y;
        float peakY = Mathf.Max(start.y, target.y) + height;

        float up = peakY - start.y;
        float down = peakY - target.y;
        float timeUp = Mathf.Sqrt(-2 * up / gravity);
        float timeDown = Mathf.Sqrt(-2 * down / gravity);

        float vy = Mathf.Sqrt(-2 * gravity * up);
        float vx = (target.x - start.x) / (timeUp + timeDown);
        return new Vector2(vx, vy);
    }

    private static Vector2 ParseForce(string value)
    {
        var parts = (value ?? string.Empty).Split(';');
        return parts.Length < 2 ? Vector2.zero : new Vector2(TableParse.Float(parts[0]), TableParse.Float(parts[1]));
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
