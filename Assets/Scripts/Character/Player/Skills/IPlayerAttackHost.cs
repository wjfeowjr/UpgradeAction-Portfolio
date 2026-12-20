// 평타(IPlayerAttackSet)가 플레이어에게 요청할 수 있는 동작
// 스킬 창구(IPlayerSkillHost)에 콤보 · 선입력 · 공격 전진처럼 평타에만 필요한 것을 더한다.
// Player 가 명시적으로 구현한다.

using System.Threading;
using Cysharp.Threading.Tasks;

public interface IPlayerAttackHost : IPlayerSkillHost
{
    int LandingAttackCount { get; set; }
    bool AttackBuffered { get; set; }
    void WatchAttackBuffer(float start, float end);                 // 이 구간에 공격 입력이 오면 다음 타로 잇는다
    UniTask<bool> BufferDelay(float delay, float afterDelay, CancellationToken ct); // 후딜 중 입력이 있으면 일찍 끝낸다
    void AttackAdvance(float distance);                            // 보는 방향 키를 누르고 있으면 전진
    void AttackMotionFlip();
    void StopMoving();
    void MarkAttackReady();
    void MarkJumpAttackDone();
}
