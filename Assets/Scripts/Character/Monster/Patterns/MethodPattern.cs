// 보스 패턴용: 보스 클래스의 메서드 하나를 패턴으로 쓴다
// 보스 패턴은 돌진 · 방 중앙 계산 · 얼굴 회전처럼 그 보스만의 부품을 많이 써서,
// 별도 클래스로 떼면 창구(IMonsterPatternHost)가 보스마다 커진다. 그래서 동작은 보스 안에 두고 여기서 감싼다.

using System;
using System.Threading;
using Cysharp.Threading.Tasks;

public class MethodPattern : MonsterPattern
{
    private readonly Func<CancellationToken, UniTask<bool>> run;
    private readonly Action onCanceled;

    public MethodPattern(Func<CancellationToken, UniTask<bool>> run, Action onCanceled = null)
    {
        this.run = run;
        this.onCanceled = onCanceled;
    }

    public override UniTask<bool> Run(IMonsterPatternHost host, CancellationToken ct) => run(ct);

    public override void OnCanceled(IMonsterPatternHost host) => onCanceled?.Invoke();
}
