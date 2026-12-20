// 불 마법사: 연속 파이어볼 (플레이어가 범위 안에 있는 동안 조준해 계속 쏜다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_FireWizard : Monster
{
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new FireballPattern(attackPos),
    };

    private class FireballPattern : MonsterPattern
    {
        private const float StartDelay = 0.2f;
        private const float CastDelay = 0.5f;
        private const float ShotInterval = 1.2f;
        private const float AfterDelay = 0.4f;

        private readonly Transform attackPos;
        private GameObject aura;

        public FireballPattern(Transform attackPos)
        {
            this.attackPos = attackPos;
        }

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            aura = host.SpawnEffect(host.Id + "_Aura", attackPos);

            if (!await host.WaitAttack(StartDelay, ct))
                return false;
            host.SetTrigger(MonsterAnim.Pattern);

            if (!await host.WaitAttack(CastDelay, ct))
                return false;

            while (host.InPatternRange(0) && host.Target)
            {
                host.SpawnEffect(host.Id + "_Attack_Hit", attackPos);

                Vector2 aim = MonsterPatternUtil.TargetCenter(host);
                var obj = host.SpawnAttack(host.Id + "_Attack", attackPos, 0, MonsterPatternUtil.DirToTarget(host));
                var missile = obj ? obj.GetComponent<Missile>() : null;
                if (missile)
                    missile.LookAtTarget(aim);

                if (!await host.WaitAttack(ShotInterval, ct, lookAtTarget: true))
                    return false;
            }

            if (!await host.WaitAttack(AfterDelay, ct))
                return false;

            HideAura();
            return true;
        }

        // 끊겨도 기운은 거둔다
        public override void OnCanceled(IMonsterPatternHost host) => HideAura();

        private void HideAura()
        {
            if (aura)
                aura.SetActive(false);
            aura = null;
        }
    }
}
