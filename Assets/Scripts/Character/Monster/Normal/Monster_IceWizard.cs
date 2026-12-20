// 얼음 마법사: 추적 냉기 폭파
// 플레이어가 범위 안에 있는 동안 플레이어 위치에 표식을 남기고, 잠시 뒤 그 자리를 얼린다.

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_IceWizard : Monster
{
    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new TraceFrostPattern(),
    };

    private class TraceFrostPattern : MonsterPattern
    {
        private const string MarkId = "Monster_Moon_Attack3_DelayObject"; // 달 보스와 같은 표식
        private const float StartDelay = 0.2f;
        private const float BlastDelay = 0.9f;
        private const float AfterDelay = 0.5f;

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            if (!await host.WaitAttack(StartDelay, ct))
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            while (host.InPatternRange(0) && host.Target)
            {
                Vector2 spot = host.Target.CenterPos.position;
                host.LookAt(spot.x);
                host.SpawnEffect(MarkId, spot);

                if (!await host.WaitAttack(BlastDelay, ct, lookAtTarget: true))
                    return false;

                host.SpawnAttack(host.Id + "_Attack", spot);
            }

            return await host.WaitAttack(AfterDelay, ct);
        }
    }
}
