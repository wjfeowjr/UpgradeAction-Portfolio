// 황소: 주먹질, 천근추 (플레이어 쪽으로 뛰어올라 무겁게 내리찍는다)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Bull : Monster
{
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new StrikePattern("_Attack1", attackPos, 0.45f, 0.5f),
        new JumpDropPattern(),
    };

    private class JumpDropPattern : MonsterPattern
    {
        private const float ReadyTime = 0.5f;
        private const float AfterDelay = 0.5f;
        private const float JumpHeight = 4f;
        private const float FallGravityMultiplier = 4.5f; // 내려올 때 무겁게
        private GameObject dropAttack;

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            if (!await host.WaitAttack(ReadyTime, ct))
                return false;

            Vector2 target = host.Target ? (Vector2)host.Target.transform.position : (Vector2)host.Transform.position;
            host.LookAt(target.x);
            host.SetTrigger(MonsterAnim.Pattern);
            host.SetInAir(true);
            host.SpawnAttack(host.Id + "_JumpEffect", host.Transform);

            var body = host.Body;
            float gravity = host.BaseGravity;
            body.linearVelocity = Ballistics.ArcVelocity(host.Transform.position, target, JumpHeight,
                gravity, gravity * FallGravityMultiplier);

            if (!await Wait.Until(() => body.linearVelocityY < -0.1f, ct))
                return false;

            host.SetGravity(gravity * FallGravityMultiplier);
            dropAttack = host.SpawnAttack(host.Id + "_Attack2", host.Transform);
            if (!await Wait.Until(() => body.linearVelocityY == 0, ct))
                return false;

            HideDropAttack();
            host.SetTrigger(MonsterAnim.Pattern);
            host.SpawnAttack(host.Id + "_Attack3", (Vector2)host.Transform.position);
            host.SetInAir(false);
            host.RestoreGravity();

            return await host.WaitAttack(AfterDelay, ct);
        }

        public override void OnCanceled(IMonsterPatternHost host) => HideDropAttack();

        private void HideDropAttack()
        {
            if (dropAttack)
                dropAttack.SetActive(false);
            dropAttack = null;
        }
    }
}
