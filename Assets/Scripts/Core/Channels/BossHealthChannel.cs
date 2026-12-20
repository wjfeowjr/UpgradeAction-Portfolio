// 보스 체력 알림 채널
// 보스(몬스터 시스템)가 Raise* 를 부르고, HUD 는 IBossHealthEvents 만 구독한다. 서로를 모른다.
// 부트스트랩이 등록한다. 몬스터 시스템을 만들 때 보스 쪽에서 부르게 연결한다.

using System;

public interface IBossHealthEvents
{
    event Action<Character, string> Appeared;  // 보스, 표시할 이름
    event Action<Character> Damaged;           // 체력이 줄었을 때
    event Action<Character> StaggerChanged;    // 무력화 수치가 바뀌었을 때 (회복 포함)
    event Action Hidden;                       // 전투가 끝났을 때
}

public class BossHealthChannel : IBossHealthEvents
{
    public event Action<Character, string> Appeared;
    public event Action<Character> Damaged;
    public event Action<Character> StaggerChanged;
    public event Action Hidden;

    public void RaiseAppeared(Character boss, string bossName) => Appeared?.Invoke(boss, bossName);
    public void RaiseDamaged(Character boss) => Damaged?.Invoke(boss);
    public void RaiseStaggerChanged(Character boss) => StaggerChanged?.Invoke(boss);
    public void RaiseHidden() => Hidden?.Invoke();
}
