// 그림자: 화염 투척 (시작할 때 본 플레이어 위치로 포물선을 그려 던진다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Shade : Monster
{
    [SerializeField] private Transform attackPos;
    [SerializeField] private Transform readyPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new FlameThrowPattern(attackPos, readyPos),
    };

    private class FlameThrowPattern : MonsterPattern
    {
        private const float ReadyTime = 1.0f;
        private const float AfterDelay = 0.6f;

        private readonly Transform attackPos;
        private readonly Transform readyPos;

        public FlameThrowPattern(Transform attackPos, Transform readyPos)
        {
            this.attackPos = attackPos;
            this.readyPos = readyPos;
        }

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            Vector2 target = MonsterPatternUtil.TargetCenter(host);
            host.LookAtTarget();

            var ready = host.SpawnEffect(host.Id + "_Ready", readyPos);
            bool readied = await host.WaitAttack(ReadyTime, ct);
            if (ready)
                ready.SetActive(false);
            if (!readied)
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            host.ThrowAttack(host.Id + "_Attack", attackPos, target);
            return await host.WaitAttack(AfterDelay, ct);
        }
    }
}
