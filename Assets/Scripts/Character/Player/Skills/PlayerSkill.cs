// 플레이어 스킬 하나 (전략 패턴)
// Run 은 스킬 동작만 한다. 쿨타임·시전 속도·아머 적용과 끝난 뒤 복구는 Player 가 한다.

using System.Threading;
using Cysharp.Threading.Tasks;

public abstract class PlayerSkill
{
    public abstract string Id { get; }

    // 끝까지 실행했으면 true, 취소됐으면 false
    public abstract UniTask<bool> Run(IPlayerSkillHost host, CancellationToken ct);

    // 취소됐을 때 정리 (슬로우모션 되돌리기 등)
    public virtual void OnCanceled(IPlayerSkillHost host) { }

    // 시전할 때 쿨타임을 쓸지. false 면 스킬이 직접 쿨타임을 다룬다 (정신나간 폭탄광 등).
    public virtual bool UsesCooldown(IPlayerSkillHost host) => true;
}

// 캐릭터별 평타 (지상 콤보, 점프 공격, 교체 공격)
public interface IPlayerAttackSet
{
    UniTask<bool> GroundAttack(IPlayerAttackHost host, CancellationToken ct);
    UniTask<bool> JumpAttack(IPlayerAttackHost host, CancellationToken ct);
    UniTask<bool> ChangeAttack(IPlayerAttackHost host, CancellationToken ct);
}
