// 여러 몬스터가 같은 동작을 쓰는 패턴 (값만 다르다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class MonsterPatternUtil
{
    // 플레이어 중심. 플레이어가 없으면 보는 방향 앞쪽.
    public static Vector2 TargetCenter(IMonsterPatternHost host)
    {
        var target = host.Target;
        if (target)
            return target.CenterPos.position;

        return (Vector2)host.CenterPos.position + new Vector2(host.FacingDir * 5f, 0f);
    }

    // 플레이어가 있는 쪽 (오른쪽 1, 왼쪽 -1)
    public static int DirToTarget(IMonsterPatternHost host)
    {
        return TargetCenter(host).x < host.Transform.position.x ? -1 : 1;
    }
}

// 준비 → 한 방 (주먹질 등): startDelay 뒤 Pattern 트리거와 함께 공격, afterDelay 뒤 끝
public class StrikePattern : MonsterPattern
{
    private readonly string attackSuffix;
    private readonly Transform at;
    private readonly float startDelay;
    private readonly float afterDelay;

    public StrikePattern(string attackSuffix, Transform at, float startDelay, float afterDelay)
    {
        this.attackSuffix = attackSuffix;
        this.at = at;
        this.startDelay = startDelay;
        this.afterDelay = afterDelay;
    }

    public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
    {
        if (!await host.WaitAttack(startDelay, ct))
            return false;

        host.SetTrigger(MonsterAnim.Pattern);
        host.SpawnAttack(host.Id + attackSuffix, at);
        return await host.WaitAttack(afterDelay, ct);
    }
}

// 조준 투사체: 시작할 때 본 플레이어 위치로 기울여 쏜다 (음파 등)
public class AimedMissilePattern : MonsterPattern
{
    private const string VoiceSuffix = "_Voice1";
    private const string AttackSuffix = "_Attack";

    private readonly Transform at;
    private readonly float startDelay;
    private readonly float afterDelay;

    public AimedMissilePattern(Transform at, float startDelay, float afterDelay)
    {
        this.at = at;
        this.startDelay = startDelay;
        this.afterDelay = afterDelay;
    }

    public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
    {
        host.PlaySound(host.Id + VoiceSuffix);
        Vector2 aim = MonsterPatternUtil.TargetCenter(host);
        int dir = aim.x < host.Transform.position.x ? -1 : 1;

        if (!await host.WaitAttack(startDelay, ct))
            return false;

        var obj = host.SpawnAttack(host.Id + AttackSuffix, at, 0, dir);
        host.SetTrigger(MonsterAnim.Pattern);
        var missile = obj ? obj.GetComponent<Missile>() : null;
        if (missile)
            missile.LookAtTarget(aim);

        return await host.WaitAttack(afterDelay, ct);
    }
}

// 기 모으기 → 발사: 모으는 동안 이펙트를 띄우고, 다 모으면 공격
public class ChargedShotPattern : MonsterPattern
{
    private readonly string chargeSuffix;
    private readonly Transform chargeAt;
    private readonly string attackSuffix;
    private readonly Transform attackAt;
    private readonly float chargeTime;
    private readonly float afterDelay;

    public ChargedShotPattern(string chargeSuffix, Transform chargeAt, string attackSuffix, Transform attackAt,
                              float chargeTime, float afterDelay)
    {
        this.chargeSuffix = chargeSuffix;
        this.chargeAt = chargeAt;
        this.attackSuffix = attackSuffix;
        this.attackAt = attackAt;
        this.chargeTime = chargeTime;
        this.afterDelay = afterDelay;
    }

    public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
    {
        host.LookAtTarget();
        var charge = host.SpawnEffect(host.Id + chargeSuffix, chargeAt);
        bool charged = await host.WaitAttack(chargeTime, ct);
        if (charge)
            charge.SetActive(false);
        if (!charged)
            return false;

        host.SetTrigger(MonsterAnim.Pattern);
        host.SpawnAttack(host.Id + attackSuffix, attackAt);
        return await host.WaitAttack(afterDelay, ct);
    }
}
