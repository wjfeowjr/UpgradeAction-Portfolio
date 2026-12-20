// 망치: 내려치기 (번쩍 → 들어올림 → 내려침)

using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Monster_Hammer : Monster
{
    [SerializeField] private Transform flashPos;
    [SerializeField] private Transform firePos;
    [SerializeField] private Transform attackPos;

    protected override MonsterPattern[] CreatePatterns() => new MonsterPattern[]
    {
        new SmashPattern(flashPos, attackPos),
    };

    private class SmashPattern : MonsterPattern
    {
        private const string FlashId = "Fighter_Flash";
        private const float ReadyTime = 0.6f;
        private const float RaiseTime = 0.15f;
        private const float HitTime = 0.4f;
        private const float AfterDelay = 0.4f;

        private readonly Transform flashPos;
        private readonly Transform attackPos;

        public SmashPattern(Transform flashPos, Transform attackPos)
        {
            this.flashPos = flashPos;
            this.attackPos = attackPos;
        }

        public override async UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct)
        {
            var flash = host.SpawnEffect(FlashId, flashPos);
            bool ready = await host.WaitAttack(ReadyTime, ct);
            if (flash)
                flash.SetActive(false);
            if (!ready)
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            if (!await host.WaitAttack(RaiseTime, ct))
                return false;

            host.SpawnAttack(host.Id + "_Attack2", attackPos);
            if (!await host.WaitAttack(HitTime, ct))
                return false;

            host.SetTrigger(MonsterAnim.Pattern);
            return await host.WaitAttack(AfterDelay, ct);
        }
    }
}
