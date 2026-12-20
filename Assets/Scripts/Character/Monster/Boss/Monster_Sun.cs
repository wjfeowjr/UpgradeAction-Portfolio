// 보스: 해 (불기둥, 파이어볼)
// 공통 동작은 CelestialBoss.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Sun : CelestialBoss
{
    protected override string ScreamSound => "Scream7";

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(RisingFire),
        new MethodPattern(ct => OrbBarrage("Monster_Sun_Attack2_SpinObject", "Monster_Sun_Attack2", 3, 1.0f, 0.25f, 0.1f, 1.0f, ct)),
    };

    // 불기둥: 플레이어 발밑에 경고를 띄우고 잠시 뒤 불기둥이 솟는다
    private async UniTask<bool> RisingFire(CancellationToken ct)
    {
        var firePos = new Vector2(TargetPosition.x, FloorY);

        SpawnEffect("FireFlash", centerPos);
        faceSpin.SpinSwitchOn(true);
        SpawnEffect(Id + "_Warning", firePos);
        if (!await WaitAttack(0.8f, ct))
            return false;

        SpawnAttack("Monster_Sun_Attack1", firePos);
        if (!await WaitAttack(0.5f, ct))
            return false;

        faceSpin.StopAndReset();
        return true;
    }
}
