// 보스: 달 (얼음 낙하, 아이스볼, 추적 냉기 폭파)
// 공통 동작은 CelestialBoss.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Moon : CelestialBoss
{
    private const string MoonEffect = "Monster_Moon_Effect";
    private const float DropHeight = 9.0f;

    protected override string ScreamSound => "Scream4";

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new MethodPattern(DropFrost, HideMoonEffect),
        new MethodPattern(ct => OrbBarrage("Monster_Moon_Attack2_SpinObject", "Monster_Moon_Attack2", 7, 1.0f, 0.1f, 0.075f, 1.0f, ct)),
        new MethodPattern(TraceFrost, HideMoonEffect),
    };

    private GameObject moonEffect;

    // 얼음 낙하: 플레이어 머리 위 높은 곳에서 얼음이 떨어진다
    private async UniTask<bool> DropFrost(CancellationToken ct)
    {
        var firePos = new Vector2(TargetPosition.x, FloorY + DropHeight);

        moonEffect = SpawnEffect(MoonEffect, centerPos);
        SpawnEffect(Id + "_Warning", firePos);
        if (!await WaitAttack(0.7f, ct))
            return false;

        SpawnEffect("Monster_Moon_Attack1_Object", firePos);
        if (!await WaitAttack(0.3f, ct))
            return false;

        HideMoonEffect();
        return true;
    }

    // 추적 냉기 폭파: 플레이어 위치에 세 번 표식을 남기고 잠시 뒤 그 자리를 얼린다
    private async UniTask<bool> TraceFrost(CancellationToken ct)
    {
        faceSpin.SpinSwitchOn(true);
        moonEffect = SpawnEffect(MoonEffect, centerPos);

        for (int i = 0; i < 3; i++)
        {
            Vector2 spot = TargetCenter;
            SpawnEffect("Monster_Moon_Attack3_DelayObject", spot);
            if (!await WaitAttack(0.8f, ct))
                return false;
            SpawnAttack("Monster_Moon_Attack3", spot);
        }

        if (!await WaitAttack(0.4f, ct))
            return false;

        faceSpin.StopAndReset();
        HideMoonEffect();
        return true;
    }

    private void HideMoonEffect()
    {
        if (moonEffect)
            moonEffect.SetActive(false);
        moonEffect = null;
    }
}
