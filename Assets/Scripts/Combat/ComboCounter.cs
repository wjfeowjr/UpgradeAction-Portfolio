// 콤보 수: 플레이어 공격이 몬스터에게 피해를 줄 때마다 1 오른다 (함정 피해 제외)
// 마지막 적중 뒤 ComboTime 동안 다시 맞히지 못하면 0 으로 돌아간다.
// (ComboTime 은 콤보 UI 연출 길이와 같다)

using System;
using System.Threading;
using Cysharp.Threading.Tasks;

// 콤보 표시용 (UI 가 읽는다)
public interface IComboCounter
{
    int Count { get; }
    event Action<int> Increased;
    event Action Ended;
}

// 콤보 기록용 (적중 판정이 올린다)
public interface IComboRecorder
{
    void Add();
}

public class ComboCounter : IComboCounter, IComboRecorder, IDisposable
{
    public const float ComboTime = 2.52f;

    private CancellationTokenSource timer;

    public int Count { get; private set; }

    public event Action<int> Increased;
    public event Action Ended;

    public void Add()
    {
        Count += 1;
        Increased?.Invoke(Count);
        RestartTimer();
    }

    public void Dispose()
    {
        timer?.Cancel();
        timer?.Dispose();
        timer = null;
    }

    private void RestartTimer()
    {
        Dispose();
        timer = new CancellationTokenSource();
        EndAfter(timer.Token).Forget();
    }

    private async UniTaskVoid EndAfter(CancellationToken ct)
    {
        if (await UniTask.Delay(TimeSpan.FromSeconds(ComboTime), cancellationToken: ct).SuppressCancellationThrow())
            return;

        Count = 0;
        Ended?.Invoke();
    }
}
