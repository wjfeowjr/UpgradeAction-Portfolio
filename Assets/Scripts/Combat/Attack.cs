// 공격 판정 (히트박스)
// 콜라이더를 켜고 끄는 시점, 같은 대상 중복 타격 방지, 무적 대상 대기만 담당한다.
// 맞았을 때의 규칙(피해·반격·디버프·리액션)은 HitResolver 가 처리한다.

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Attack : MonoBehaviour
{
    [SerializeField] private AttackInfo attackInfo;
    [SerializeField] private int dir;

    private Collider2D myCollider;
    private readonly List<Collider2D> hitColliders = new List<Collider2D>();
    // 지속형 공격이 무적 대상 때문에 판정을 꺼 둔 경우, 무적이 풀리면 다시 켠다
    private Character immortalWaitTarget;
    private float colliderElapsed;
    private bool gainedResource;
    private CancellationTokenSource continuousCancellation;
    private HitResolver resolver;

    public Character Caster { get; private set; }
    public AttackInfo Info => attackInfo;
    public int Dir => dir;
    // Missile 은 Attack 보다 나중에 붙을 수 있어 필요할 때 확인한다
    public bool IsProjectile => GetComponent<Missile>();

    // 한 번의 판정(켜진 동안) 동안 자원은 한 번만 얻는다
    public bool TryConsumeResourceGain()
    {
        if (gainedResource)
            return false;

        gainedResource = true;
        return true;
    }

    private void Awake()
    {
        myCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        TickColliderTime();
        CheckImmortalWait();
    }

    private void OnDisable()
    {
        ResetHitTargets();
        immortalWaitTarget = null;
        continuousCancellation?.Cancel();
    }

    private void OnDestroy()
    {
        continuousCancellation?.Dispose();
    }

    public void Setup(Character caster, AttackData data, ISkillAttributeQuery attributes, HitResolver hitResolver)
    {
        Caster = caster;
        resolver = hitResolver;
        attackInfo = AttackInfo.From(data);
        attackInfo.ApplyAttributes(attributes, data.coefficient);
    }

    // 소환 직후 호출
    public void Activate()
    {
        myCollider.enabled = true;
        colliderElapsed = 0;
        ResetHitTargets();

        if (Caster)
        {
            dir = Caster.FacingDir;
            // 위로 치는 힘이 뒤쪽이면 방향을 반대로 본다
            if (attackInfo.upperPower.x < 0)
                dir = -dir;
        }
        else if (attackInfo.customDir != 0)
        {
            dir = attackInfo.customDir;
        }

        if (attackInfo.continuous)
            RunContinuous().Forget();
    }

    public void DisableCollider()
    {
        myCollider.enabled = false;
    }

    public void SetUpperPower(Vector2 upperPower)
    {
        attackInfo.upperPower = upperPower;
    }

    public void SetDir(int value)
    {
        dir = value;
    }

    // 무적 대상 때문에 판정을 꺼 두고, 무적이 풀리면 다시 켠다
    public void WaitForImmortal(Character target)
    {
        immortalWaitTarget = target;
        myCollider.enabled = false;
    }

    // 같은 대상을 다시 때리지 않도록 충돌을 무시한다
    public void IgnoreTarget(Collider2D col)
    {
        Physics2D.IgnoreCollision(myCollider, col, true);
        hitColliders.Add(col);
    }

    private void TickColliderTime()
    {
        if (attackInfo == null || attackInfo.colliderTime == 0)
            return;

        colliderElapsed += Time.deltaTime;
        if (colliderElapsed >= attackInfo.colliderTime)
            myCollider.enabled = false;
    }

    private void CheckImmortalWait()
    {
        if (!immortalWaitTarget)
        {
            immortalWaitTarget = null;
            return;
        }

        if (immortalWaitTarget.Immortal || immortalWaitTarget.Dodge)
            return;

        immortalWaitTarget = null;
        myCollider.enabled = true;
    }

    // 다단히트: 주기적으로 판정을 껐다 켜서 같은 대상을 다시 때린다
    private async UniTaskVoid RunContinuous()
    {
        continuousCancellation?.Cancel();
        continuousCancellation?.Dispose();
        continuousCancellation = new CancellationTokenSource();
        var ct = continuousCancellation.Token;

        while (gameObject.activeSelf)
        {
            myCollider.enabled = true;
            if (!await Wait.Seconds(attackInfo.continuousDelay, ct))
                return;

            myCollider.enabled = false;
            ResetHitTargets();
            if (!await Wait.NextFrame(ct))
                return;
        }
    }

    private void ResetHitTargets()
    {
        if (myCollider)
        {
            foreach (var col in hitColliders)
            {
                if (col)
                    Physics2D.IgnoreCollision(myCollider, col, false);
            }
        }

        hitColliders.Clear();
        gainedResource = false;
    }

    #region 월드 함정용 (시전자 없는 판정)

    // 함정 등 시전자 없는 판정을 직접 세팅한다
    public void Setup(AttackData data)
    {
        Setup(Caster, data, Services.Get<ISkillAttributeQuery>(), Services.Get<HitResolver>());
    }

    // 판정을 켜고 끈다. 끌 때 맞은 대상 기록을 비운다 (휘두를 때마다 다시 맞는다)
    public void SetColliderActive(bool active)
    {
        if (!myCollider)
            return;

        myCollider.enabled = active;
        if (!active)
            ResetHitTargets();
    }

    #endregion

    private void OnTriggerEnter2D(Collider2D col)
    {
        // 씬에 미리 놓인 함정은 Setup 을 거치지 않고 프리팹의 attackInfo 를 쓴다
        resolver ??= Services.Get<HitResolver>();
        if (attackInfo == null || resolver == null)
            return;

        resolver.Resolve(this, col);
    }
}
