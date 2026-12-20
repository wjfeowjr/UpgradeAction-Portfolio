// 몬스터 패턴 하나 (전략 패턴, 플레이어의 PlayerSkill 과 같은 방식)
// Run 은 패턴 동작만 한다. 언제 쓸지 고르기 · 쿨타임 · 끝난 뒤 이동 재개는 Monster 가 한다.
// 맞아서 끊기면 Run 이 false 를 돌려주고 OnCanceled 가 불린다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class MonsterPattern
{
    // 끝까지 실행했으면 true, 취소됐으면 false
    public abstract UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct);

    // 끝까지 실행된 뒤 (이동 재개 다음)
    public virtual void OnFinished(IMonsterPatternHost host) { }

    // 맞는 등으로 끊겼을 때 정리
    public virtual void OnCanceled(IMonsterPatternHost host) { }
}

// 패턴이 몬스터에게 요청할 수 있는 동작만 추린 창구. Monster 가 명시적으로 구현한다.
// 몬스터와 무관한 것은 여기에 두지 않는다: 공격 속도와 상관없는 대기는 Wait 를 직접 쓴다 (IPlayerSkillHost 와 같은 규칙).
public interface IMonsterPatternHost
{
    string Id { get; }                 // Monster.json 의 id. 공격 · 이펙트 id 의 앞부분이 된다.
    Transform Transform { get; }
    Rigidbody2D Body { get; }
    Transform CenterPos { get; }
    CharacterStats Stats { get; }
    int FacingDir { get; }
    float BaseGravity { get; }         // 테이블 기준 중력 (떠 있는 몬스터는 0)
    bool GroundDetected { get; }
    CancellationToken LifetimeToken { get; } // 패턴이 끊겨도 이어지는 지연 소환용

    // 현재 플레이어. 없으면 null
    Character Target { get; }
    bool InPatternRange(int index);

    void LookAtTarget();
    void LookAt(float x);
    void SetTrigger(string trigger);
    void SetBodyType(EBodyType bodyType);
    void ResetBodyType();
    void SetGravity(float value);
    void RestoreGravity();
    void SetInAir(bool inAir);
    void HoverLeap();                  // 떠 있는 몬스터가 원래 높이로 다시 떠오른다

    GameObject SpawnAttack(string id, Transform at, int zAngle = 0, int missileDir = 0);
    GameObject SpawnAttack(string id, Vector2 position, int zAngle = 0, int missileDir = 0);
    GameObject ThrowAttack(string id, Transform at, Vector2 target); // 수류탄형: target 에 떨어지게 던진다
    GameObject SpawnEffect(string id, Transform at, int zAngle = 0);
    GameObject SpawnEffect(string id, Vector2 position, int zAngle = 0);
    void PlaySound(string soundId);

    // 공격 속도가 적용된 대기 (true: 끝까지 기다림, false: 취소됨). 다른 대기는 Wait 를 직접 쓴다.
    UniTask<bool> WaitAttack(float seconds, CancellationToken ct, bool lookAtTarget = false);

    // 보는 방향으로 length 만큼 돌진
    UniTask<bool> ChargeForward(float basicSpeed, float limitMag, float length, float accelPercent, CancellationToken ct);
}
