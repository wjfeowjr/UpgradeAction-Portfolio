// 캐릭터의 지면 고정과 돌진
// - 지면 고정: 땅 위에서 중력을 상쇄하고 수직 속도를 발밑 지면에 맞춘다 (경사 · 꼭대기 · 골짜기 · 모서리)
// - 돌진: 지형을 무시하고 목표 방향으로 달린다. 땅에서 시작하면 경사를 타고 간다.
// 둘은 "지상 돌진 중" 상태(GroundCharging)를 함께 쓴다: 지상 돌진 중에는 지면 고정이 점프 판정을 건너뛴다.
// Character 가 Awake 에서 만들고 FixedUpdate 끝에서 ApplyGroundStick 을 부른다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

// 모터가 캐릭터에게서 읽는 상태. Character 가 구현한다.
public interface ICharacterMotorOwner
{
    ELandingState LandingState { get; }
    ENormalState NormalState { get; }
    bool IsHovering { get; }
    int FacingDir { get; }

    // 돌진이 멈춘 직후 (발밑이 발판이면 즉시 착지로 본다)
    void OnChargeStopped();
}

public class CharacterMotor
{
    // 지면 고정: 위로 이 속도 이상 튀어 오르는 중이면 점프·넉업으로 보고 붙이지 않는다
    // (진짜 점프·넉업은 착지 상태를 Air 로 바꾸므로 여기에 걸리지 않는다. 경사 골짜기에서 살짝 튀는 정도는 붙인다)
    private const float GroundStickLaunchSpeed = 3.0f;
    // 이 거리 이하로 뜬 것은 무시한다. 물리 엔진은 접촉 오프셋(기본 0.01)만큼 떠서 쉬므로 그보다 커야 한다.
    // 작으면 매 스텝 경사면 안으로 밀어 넣게 되고, 되밀리는 힘의 가로 성분이 쌓여 미끄러진다.
    private const float GroundStickDeadZone = 0.03f;
    // 이보다 느리면 서 있는 것으로 본다
    private const float GroundStickIdleSpeed = 0.01f;
    // 위치로 끌어내릴 때 남겨 둘 간격 (물리 엔진이 쉬는 높이와 맞춘다)
    private const float GroundStickRestGap = 0.005f;
    // 땅 위 가로 마찰. 몸통 재질은 마찰 0 이라(경사에서 걸리지 않게) 캡슐 전환 전 기본 재질의 마찰을 직접 준다.
    // 없으면 공격 전진·반동처럼 한 번만 준 가로 속도가 줄지 않고 끝까지 미끄러진다.
    private const float GroundFriction = 0.4f;
    // 경사면에 부딪혔다고 보는 수직 속도 변화. 마찰이 0 이라 부딪히면 가로 속도가 경사 방향으로 꺾인다.
    private const float ChargeDeflectSpeed = 0.5f;

    private readonly ICharacterMotorOwner owner;
    private readonly Transform transform;
    private readonly Rigidbody2D body;
    private readonly Collider2D physicsCollider;
    private readonly Transform physicCenterPos;
    private readonly Vector2 physicsSize;
    private readonly GroundSensor sensor;
    private readonly PlatformHandler platforms;
    private readonly int platformMask;
    private readonly int groundAndPlatformMask;

    private readonly RaycastHit2D[] followHits = new RaycastHit2D[8];

    // 지상 돌진 중 (경사를 따라 간다). 공중 돌진은 직선.
    private bool groundCharging;
    // 직전 스텝에 지면 고정이 적용됐는지와 그때 준 수직 속도 (점프 판정 기준)
    private bool stuckLastStep;
    private float lastStickVy;

    public bool GroundCharging => groundCharging;

    public CharacterMotor(ICharacterMotorOwner owner, Rigidbody2D body, Collider2D physicsCollider, Transform physicCenterPos,
                          Vector2 physicsSize, GroundSensor sensor, PlatformHandler platforms)
    {
        this.owner = owner;
        this.body = body;
        this.physicsCollider = physicsCollider;
        this.physicCenterPos = physicCenterPos;
        this.physicsSize = physicsSize;
        this.sensor = sensor;
        this.platforms = platforms;
        transform = body.transform;

        platformMask = GameLayers.Mask(GameLayers.Platform);
        groundAndPlatformMask = GameLayers.Mask(GameLayers.Ground, GameLayers.Platform);
    }

    #region 지면 고정

    // 지면 고정이 직전 스텝에 준 것보다 빠르게 위로 가고 있는가 (착지 판정에서 지면을 조금 더 아래까지 볼지 정할 때)
    public bool IsLaunchedUp() => IsLaunchedUp(0f, stuckLastStep);

    // 지면 고정: 땅 위에서는 중력을 상쇄하고 수직 속도를 발밑 지면에 맞춘다.
    // - 경사: 가로 속도는 유지하고 경사를 따라 오르내린다. 멈춰 있으면 미끄러지지 않는다.
    // - 내리막·경사 꼭대기·착지 직전: 뜬 만큼 위치를 끌어내린다.
    // - 모서리: 걸친 발의 높이를 유지하므로 캡슐 둥근 바닥이 모서리에 닿지 않아 밀려 떨어지지 않는다.
    // gravityScale 은 건드리지 않는다 (스킬의 SetGravity 와 겹치지 않게).
    // 지면 고정이 준 것보다 빠르게 위로 가고 있으면 점프·넉업 등으로 튀어 오른 것으로 본다.
    // 기준에 직전 스텝의 고정 속도를 넣는 이유: 빠르게 오르막을 오르다 꼭대기에 닿으면
    // 발밑 법선은 이미 평지인데 몸은 아직 오르막 속도로 올라가고 있어서, 법선만 보면 점프로 오판한다.
    private bool IsLaunchedUp(float expectedVy, bool stuck)
    {
        // 지상 돌진 중에는 점프가 끼어들 수 없다. 빠르게 꼭대기를 넘을 때 물리 엔진이 튕긴 것을 점프로 보지 않는다.
        // (피격 등으로 돌진이 끊기면 groundCharging 도 바로 풀린다)
        if (groundCharging)
            return false;
        float reference = Mathf.Max(expectedVy, stuck ? lastStickVy : 0f, 0f);
        return body.linearVelocityY > reference + GroundStickLaunchSpeed;
    }

    public void ApplyGroundStick()
    {
        bool wasStuck = stuckLastStep;
        stuckLastStep = false;
        if (owner.IsHovering || body.bodyType != RigidbodyType2D.Dynamic)
            return;
        // 돌진은 중력을 0 으로 두므로, 지상 돌진일 때만 예외로 붙인다
        if (body.gravityScale == 0f && !groundCharging)
            return;
        if (owner.LandingState != ELandingState.Ground || !sensor.Grounded)
            return;
        if (owner.NormalState == ENormalState.Airborne || platforms.DownJumping)
            return;
        if (owner.NormalState == ENormalState.Dash && !groundCharging)
            return;
        // 움직이는 발판은 FollowMovingPlatform 이 맡는다
        if (platforms.CurrentMoving != null)
            return;

        Vector2 normal = sensor.GroundNormal;
        if (normal.y < Mathf.Cos(GroundSensor.MaxSlopeAngle * Mathf.Deg2Rad))
            return;

        // 마찰: 누르는 힘(중력)에 비례해 가로 속도를 줄인다. 돌진처럼 중력을 0 으로 두면 마찰도 없다 (전환 전과 같음)
        float friction = GroundFriction * -Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime;
        body.linearVelocityX = Mathf.MoveTowards(body.linearVelocityX, 0f, friction);

        // 경사를 따라 오를 때 기대되는 속도보다 빠르게 위로 가고 있으면 점프·넉업으로 본다
        float slopeVy = -body.linearVelocityX * normal.x / normal.y;
        if (IsLaunchedUp(slopeVy, wasStuck))
            return;

        // 뜬 만큼은 위치로 내린다. 속도로 내리면 그 스텝에 지면과 부딪히면서
        // 법선 성분만 지워지고 경사 방향 성분이 남아 (마찰 0이라) 계속 미끄러진다.
        // 다만 캡슐이 실제로 내려갈 수 있는 만큼만 내린다. 골짜기에서 한쪽 발은 평지를 재는데
        // 몸은 이미 오르막에 얹혀 있으면, 발 기준 간격만큼 내리다가 경사에 박혀 제자리에 멈춘다.
        float gap = sensor.GroundGap;
        if (gap > GroundStickDeadZone)
        {
            float snap = gap - GroundStickRestGap;
            if (physicsCollider is CapsuleCollider2D capsule
                && TryRestHeight(capsule, body.position + capsule.offset, 0f, out float restY))
                snap = Mathf.Min(snap, body.position.y + capsule.offset.y - restY);
            if (snap > 0f)
                body.position += Vector2.down * snap;
        }

        // 다음 스텝 위치의 지면 높이를 따라간다 (경사 꼭대기·골짜기에서 튀어 나가거나 박히지 않게)
        float vy = slopeVy;
        if (Mathf.Abs(body.linearVelocityX) < GroundStickIdleSpeed)
            vy = 0f; // 서 있을 때는 지면 쪽으로 밀지 않는다 (되밀리는 힘의 가로 성분이 미끄럼이 된다)
        else if (TryFollowGround(out float followVy))
            vy = sensor.LedgeHold ? Mathf.Max(followVy, 0f) : followVy;
        else if (sensor.LedgeHold)
            vy = 0f;

        body.linearVelocityY = vy;
        body.AddForce(-Physics2D.gravity * (body.gravityScale * body.mass));
        stuckLastStep = true;
        lastStickVy = vy;
    }

    // 몸통 캡슐을 다음 스텝의 x 위치에서 아래로 내려 쏴, 거기서 쉬게 될 높이로 가는 수직 속도를 구한다.
    // 경사·꼭대기·골짜기 모양을 그대로 따르므로 법선으로 계산할 때처럼 꺾이는 곳에서 튀지 않는다.
    // 스텝 중간 지점도 함께 본다: 빠를 때 두 위치를 잇는 직선이 볼록한 꼭대기를 파고들면
    // 물리 엔진이 몸을 경사 방향으로 튕겨 올리므로, 중간 지점을 넘을 만큼 올라가는 속도를 쓴다.
    private bool TryFollowGround(out float vy)
    {
        vy = 0f;
        if (physicsCollider is not CapsuleCollider2D capsule)
            return false;

        // 이번 스텝에 body.position 을 옮겼을 수 있으므로 bounds 대신 바디 위치로 계산한다 (몸통은 루트 바로 아래, x 오프셋 0)
        Vector2 center = body.position + capsule.offset;
        float dt = Time.fixedDeltaTime;

        if (!TryRestHeight(capsule, center, body.linearVelocityX * dt, out float endY))
            return false;

        // 기준은 몸 중심이 아니라 지금 위치에서 쉬는 높이다. 캐스트로 구한 쉬는 높이는 물리 엔진이 실제로
        // 얹어 두는 높이보다 조금 낮아서, 몸 중심을 기준으로 하면 매 스텝 경사 안쪽으로 밀어 넣는다.
        // 마찰이 0 이라 그 밀어 넣은 만큼이 경사 방향으로 튕겨 나가 내리막에서 점점 빨라진다.
        // (뜬 만큼은 ApplyGroundStick 이 위치로 내린다)
        float baseY = TryRestHeight(capsule, center, 0f, out float nowY) ? nowY : center.y;
        vy = (endY - baseY) / dt;

        if (TryRestHeight(capsule, center, body.linearVelocityX * dt * 0.5f, out float midY))
            vy = Mathf.Max(vy, (midY - baseY) / (dt * 0.5f));
        return true;
    }

    // center 에서 dx 만큼 옮긴 곳에서 몸통 캡슐이 쉬게 될 중심 높이
    private bool TryRestHeight(CapsuleCollider2D capsule, Vector2 center, float dx, out float restY)
    {
        restY = 0f;
        float climb = Mathf.Abs(dx) * Mathf.Tan(GroundSensor.MaxSlopeAngle * Mathf.Deg2Rad) + 0.02f;
        Vector2 origin = new Vector2(center.x + dx, center.y + climb);

        var filter = new ContactFilter2D { useLayerMask = true, layerMask = groundAndPlatformMask, useTriggers = false };
        int count = Physics2D.CapsuleCast(origin, capsule.size, capsule.direction, 0f, Vector2.down, filter, followHits, climb * 2f + 0.05f);

        float minCos = Mathf.Cos(GroundSensor.MaxSlopeAngle * Mathf.Deg2Rad);
        for (int i = 0; i < count; i++)
        {
            var hit = followHits[i];
            // 시작부터 겹친 것(천장·벽), 통과 중인 발판, 벽처럼 가파른 면은 제외
            if (hit.fraction <= 0f || platforms.IsIgnored(hit.collider) || hit.normal.y < minCos)
                continue;

            restY = origin.y - hit.distance + GroundStickRestGap;
            return true;
        }
        return false;
    }

    #endregion

    #region 돌진

    // 지형을 무시하고 target 방향으로 돌진한다
    // basicSpeed 로 시작해 accelPercent 지점부터 basicSpeed * limitMag 까지 가속한다.
    // 벽이 있으면 벽 앞에서 멈추고, 남은 시간만큼 제자리에서 기다린다.
    // followGround: 땅 위에서 시작하면 경사를 타고 간다 (경사면을 따라 간 속도 · 거리가 평지와 같다). 공중이면 직선.
    public async UniTask<bool> Charge(Vector2 target, float basicSpeed, float limitMag, float chargeLength, float accelPercent,
                                      CancellationToken ct, bool followGround = false)
    {
        if (chargeLength <= 0f)
            return false;

        groundCharging = followGround && owner.LandingState == ELandingState.Ground && !owner.IsHovering;
        try
        {
            // 공중에서 쓴 대시는 직선으로 가다가 경사면에 부딪히면 멈춘다 (경사를 타고 미끄러지지 않게)
            return await ChargeMotion(target, basicSpeed, limitMag, chargeLength, accelPercent, ct, stopOnSlope: followGround && !groundCharging);
        }
        finally
        {
            groundCharging = false;
        }
    }

    private async UniTask<bool> ChargeMotion(Vector2 target, float basicSpeed, float limitMag, float chargeLength, float accelPercent,
                                             CancellationToken ct, bool stopOnSlope = false)
    {
        float targetSpeed = basicSpeed * limitMag;
        float averageSpeed = (basicSpeed + targetSpeed) * 0.5f;
        Vector2 direction = (target - (Vector2)transform.position).normalized;
        Vector2 facing = owner.FacingDir > 0 ? Vector2.right : Vector2.left;

        // 벽까지 거리, 지나갈 발판은 미리 통과시킨다
        Vector2 origin = physicCenterPos.position;
        float realLength = chargeLength;

        // 벽 판정과 같은 박스 (아래쪽을 비워 경사를 벽으로 보지 않는다)
        Vector2 wallOrigin = origin + Vector2.up * sensor.WallBoxLift;
        if (groundCharging)
        {
            // 경사를 타고 가므로 앞쪽 오르막은 벽이 아니다. 가파른 면(벽)만 본다.
            float minCos = Mathf.Cos(GroundSensor.MaxSlopeAngle * Mathf.Deg2Rad);
            foreach (var hit in Physics2D.BoxCastAll(wallOrigin, sensor.WallBoxSize, 0f, facing, chargeLength, sensor.WallMask))
            {
                if (Mathf.Abs(hit.normal.y) >= minCos)
                    continue;
                realLength = Mathf.Abs(hit.point.x - origin.x);
                break;
            }
        }
        else
        {
            var wallHit = Physics2D.BoxCast(wallOrigin, sensor.WallBoxSize, 0f, facing, chargeLength, sensor.WallMask);
            if (wallHit.collider)
                realLength = Vector2.Distance(origin, wallHit.point);
        }

        foreach (var hit in Physics2D.BoxCastAll(origin, new Vector2(0.5f, physicsSize.y * 1.1f), 0f, facing, chargeLength, platformMask))
        {
            if (hit.collider)
                platforms.Ignore(hit.collider, true);
        }

        float totalDuration = chargeLength / averageSpeed;
        float realDuration = realLength / averageSpeed;
        float elapsed = 0f;
        float speed = basicSpeed;

        // 지상 돌진은 경사면을 따라가는 속도가 평지와 같도록 가로 속도를 줄인다 (급한 경사에서 치고 나가지 않게).
        // 그래서 가로로는 덜 가므로, 벽에 막힌 경우는 시간이 아니라 가로 거리로 멈춘다.
        float moveDuration = groundCharging ? totalDuration : realDuration;
        bool wallAhead = realLength < chargeLength;
        float startX = body.position.x;

        while (elapsed < moveDuration)
        {
            elapsed += Time.fixedDeltaTime;

            float t = Mathf.Clamp01(elapsed / moveDuration);
            if (t > accelPercent)
                speed = Mathf.Lerp(basicSpeed, targetSpeed, (t - accelPercent) / (1f - accelPercent));

            float vx = direction.x * speed;
            if (groundCharging)
                vx *= SlopeSpeedScale();
            float vyBefore = body.linearVelocityY;
            body.linearVelocity = new Vector2(vx, vyBefore);
            if (!await Wait.NextFixed(ct))
                return false;

            if (groundCharging && wallAhead && Mathf.Abs(body.position.x - startX) >= realLength)
                break;
            // 벽에 막혔을 때처럼 그 자리에서 멈추고 남은 시간을 기다린다
            if (stopOnSlope && Mathf.Abs(body.linearVelocityY - vyBefore) > ChargeDeflectSpeed)
                break;
        }

        body.linearVelocity = Vector2.zero;
        owner.OnChargeStopped();

        // 벽에 막혀 일찍 멈췄으면 원래 시간만큼 기다린다
        while (elapsed < totalDuration)
        {
            elapsed += Time.fixedDeltaTime;
            if (!await Wait.NextFixed(ct))
                return false;
        }

        return true;
    }

    // 발밑 경사에서 가로 속도에 곱할 값 (cos 경사각). 경사면을 따라가는 속도가 가로 속도와 같아진다.
    // 땅 위가 아니거나 벽처럼 가파르면 1.
    public float SlopeSpeedScale()
    {
        if (owner.LandingState != ELandingState.Ground || !sensor.Grounded)
            return 1f;
        float cos = sensor.GroundNormal.y;
        return cos >= Mathf.Cos(GroundSensor.MaxSlopeAngle * Mathf.Deg2Rad) ? cos : 1f;
    }

    // 목표 좌표까지 돌진 (지형 무시). 도착하거나 limitTime 이 지나면 멈춘다.
    public async UniTask<bool> ChargeToTarget(float basicSpeed, float limitMag, float accelPercent,
                                              Vector2 targetPos, float limitTime, CancellationToken ct, float tolerance = 0.2f)
    {
        if (basicSpeed <= 0f || limitMag <= 0f)
            return false;

        Vector2 start = transform.position;
        Vector2 dir = (targetPos - start).normalized;
        float totalDist = Vector2.Distance(start, targetPos);
        if (dir.sqrMagnitude < 0.0001f || totalDist <= 0f)
            return false;

        float targetSpeed = basicSpeed * limitMag;
        float duration = totalDist / ((basicSpeed + targetSpeed) * 0.5f);
        float elapsed = 0f;

        while (true)
        {
            if (ct.IsCancellationRequested)
                return false;

            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float speed = t > accelPercent
                ? Mathf.Lerp(basicSpeed, targetSpeed, (t - accelPercent) / (1f - accelPercent))
                : basicSpeed;

            body.linearVelocity = dir * speed;

            if (Vector2.Distance(transform.position, targetPos) <= tolerance || elapsed >= limitTime)
                break;

            if (!await Wait.NextFixed(ct))
                return false;
        }

        body.linearVelocity = Vector2.zero;
        return true;
    }

    #endregion
}
