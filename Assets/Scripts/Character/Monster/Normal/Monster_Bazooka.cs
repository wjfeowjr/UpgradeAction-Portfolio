// 바주카: 조준 사격 (플레이어가 등 뒤에 있으면 앞쪽으로 곧게 쏜다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Bazooka : Monster
{
    [SerializeField] private Transform flashPos;
    [SerializeField] private Transform effectPos;
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new ShotPattern(flashPos, effectPos, attackPos),
    };

    private class ShotPattern : MonsterPattern
    {
        private const string FlashId = "GreenFlash";
        private const float StartDelay = 0.2f;
        private const float AimDelay = 0.5f;
        private const float AfterDelay = 0.5f;
        private const float StraightAimDistance = 5.0f;
        private static readonly Vector3 RightEffectAngle = new Vector3(-20, 90, 0);
        private static readonly Vector3 LeftEffectAngle = new Vector3(-20, -90, 0);

        private readonly Transform flashPos;
        private readonly Transform effectPos;
        private readonly Transform attackPos;

        public ShotPattern(Transform flashPos, Transform effectPos, Transform attackPos)
        {
            this.flashPos = flashPos;
            this.effectPos = effectPos;
            this.attackPos = attackPos;
        }

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            if (!await host.WaitAttack(StartDelay, ct))
                return false;

            host.SpawnEffect(FlashId, flashPos);
            host.LookAtTarget();
            int dir = MonsterPatternUtil.DirToTarget(host);

            if (!await host.WaitAttack(AimDelay, ct))
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            var effect = host.SpawnEffect(host.Id + "_Attack_Effect", effectPos);
            if (effect)
                effect.transform.eulerAngles = host.FacingDir > 0 ? RightEffectAngle : LeftEffectAngle;

            var obj = host.SpawnAttack(host.Id + "_Attack_Object", attackPos, 0, dir);
            var missile = obj ? obj.GetComponent<Missile>() : null;
            if (missile)
                missile.LookAtTarget(Aim(host));

            host.SetTrigger(MonsterAnim.Pattern);
            return await host.WaitAttack(AfterDelay, ct);
        }

        // 보는 쪽에 플레이어가 있으면 플레이어를, 아니면 보는 방향 앞을 겨눈다
        private Vector2 Aim(IMonsterPatternHost host)
        {
            Vector2 target = MonsterPatternUtil.TargetCenter(host);
            bool targetAhead = host.FacingDir > 0 ? target.x > host.Transform.position.x : target.x <= host.Transform.position.x;
            if (targetAhead)
                return target;

            Vector2 from = attackPos.position;
            return new Vector2(from.x + host.FacingDir * StraightAimDistance, from.y);
        }
    }
}
