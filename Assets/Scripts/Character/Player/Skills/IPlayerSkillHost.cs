// 스킬이 플레이어에게 요청할 수 있는 동작만 추린 창구
// Player 가 명시적으로 구현한다. 스킬 클래스는 Player 내부를 직접 건드리지 않는다.
// 플레이어와 무관한 것은 여기에 두지 않는다: 대기는 Wait 를 직접 쓰고, 서비스(특성 · 시간 · 소리 · 키)는 생성자로 받는다(SkillServices).
// 평타에만 필요한 것은 IPlayerAttackHost 에 있다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public interface IPlayerSkillHost
{
    Transform Transform { get; }
    Rigidbody2D Body { get; }
    Transform CenterPos { get; }
    CharacterStats Stats { get; }
    int FacingDir { get; }

    bool OnGround { get; }        // 착지 상태 (landingState)
    bool GroundDetected { get; }  // 이번 프레임 발밑 감지 결과
    bool InAir { get; }           // 공중 (호버링 제외)

    Vector2 PhysicsCenter { get; }
    Vector2 PhysicsSize { get; }
    int ChargeBlockMask { get; }  // 돌진을 막는 레이어 (지형, 몬스터)

    bool IsCounterAttack { get; set; }
    bool Immortal { get; set; }

    CancellationToken LifetimeToken { get; } // 행동이 끊겨도 이어지는 지연 소환용

    // 상태 · 애니메이션
    void SetState(ENormalState state, string trigger, string animId);
    void SetTrigger(string trigger);
    void ResetTrigger(string trigger);
    void SetBodyType(EBodyType bodyType);
    void ResetBodyType();

    // 물리
    void SetGravity(float value);
    void RestoreGravity();
    void ShakeSprite(float range);
    void ResetSprite();
    UniTask<bool> ChargeForward(float basicSpeed, float limitMag, float length, float accelPercent, CancellationToken ct);
    void Leap(float xVelocity, float yVelocity, float height, CancellationToken ct);

    // 소환
    // zAngle: 추가 회전 (왼쪽을 보면 반대로 더해진다)
    GameObject SpawnAttack(string id, Transform at, int zAngle = 0);
    GameObject SpawnAttack(string id, Vector2 position, int zAngle = 0);
    GameObject SpawnEffect(string id, Transform at, int zAngle = 0);
    GameObject SpawnEffect(string id, Vector2 position, int zAngle = 0);
    void Rebound(float force);  // 보는 반대 방향으로 밀린다

    // 버프
    void AddBuff(string buffId, int value, float time, int count, Action endAction = null);
    Buff FindBuff(EBuffType buffType);

    // 공격 속도가 적용된 대기 (true: 끝까지 기다림, false: 취소됨). 다른 대기는 Wait 를 직접 쓴다.
    UniTask<bool> WaitAttack(float seconds, CancellationToken ct);

    // 스킬의 런타임 상태 (쿨타임, 버프 수치)
    PlayerSkillState GetSkillState(string skillId);

    // 입력 (스킬이 장착된 슬롯의 키)
    bool SkillPressed(string skillId);
    bool SkillHeld(string skillId);
    bool LeftPressed { get; }
    bool RightPressed { get; }
    bool UpPressed { get; }
}
