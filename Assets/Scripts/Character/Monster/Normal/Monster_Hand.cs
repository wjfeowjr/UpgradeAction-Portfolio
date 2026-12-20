// 손: 내려찍기 (떠 있다가 솟구친 뒤 그대로 내리꽂고, 끝나면 다시 떠오른다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Hand : Monster
{
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new DropAttackPattern(),
    };

    private class DropAttackPattern : MonsterPattern
    {
        private const float ReadyTime = 0.5f;
        private const float AfterDelay = 0.5f;
        private const float RiseVelocity = 15.0f;
        private const float DropVelocity = 30.0f;

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            host.LookAtTarget();
            host.SetBodyType(EBodyType.SuperArmor);

            if (!await host.WaitAttack(ReadyTime, ct))
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            host.SetInAir(true);

            var body = host.Body;
            host.SetGravity(CombatConst.BasicGravity);
            body.linearVelocity = new Vector2(body.linearVelocityX, RiseVelocity);
            if (!await Wait.Until(() => body.linearVelocityY < -0.1f, ct))
                return false;

            body.linearVelocity = new Vector2(body.linearVelocityX, -DropVelocity);
            host.SpawnAttack(host.Id + "_DropEffect", host.Transform);
            if (!await Wait.Until(() => body.linearVelocityY == 0, ct))
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            host.SpawnAttack(host.Id + "_Attack", (Vector2)host.Transform.position);
            host.SetInAir(false);
            return await host.WaitAttack(AfterDelay, ct);
        }

        // 다시 떠오른다
        public override void OnFinished(IMonsterPatternHost host)
        {
            host.HoverLeap();
            host.ResetBodyType();
        }

        // 맞아서 끊겨도 슈퍼아머가 남지 않게 한다
        public override void OnCanceled(IMonsterPatternHost host)
        {
            host.ResetBodyType();
        }
    }
}
