// 행동 하나의 취소 범위
// Restart 하면 이전 행동이 취소되고 새 토큰이 발급된다. 모든 토큰은 캐릭터 수명(비활성화)에 묶인다.
// Version 은 Restart 할 때마다 올라가므로 "내가 아직 최신 행동인가"를 판단할 수 있다.
//
// 기존 코드는 CancellationTokenSource 필드를 50곳에서 직접 교체했고,
// 취소 없이 교체하는 경로가 섞여 있어 이전 루틴이 살아남는 문제가 있었다.

using System;
using System.Threading;

public sealed class ActionChannel : IDisposable
{
    private static readonly CancellationToken CanceledToken = new CancellationToken(true);

    private readonly Func<CancellationToken> lifetime;
    private CancellationTokenSource source;

    public int Version { get; private set; }

    // 진행 중인 행동이 없으면 이미 취소된 토큰을 돌려준다 (취소 직후 기다리던 코드가 곧바로 빠져나가도록)
    public CancellationToken Token => source?.Token ?? CanceledToken;

    public ActionChannel(Func<CancellationToken> lifetime)
    {
        this.lifetime = lifetime;
    }

    public CancellationToken Restart()
    {
        Cancel();
        source = CancellationTokenSource.CreateLinkedTokenSource(lifetime());
        Version++;
        return source.Token;
    }

    #region 풀 재사용 시 새 토큰, 방 이동 걷기가 진행 중인 행동에 이어 붙기

    // 진행 중인 행동의 소스. 없으면 null
    public CancellationTokenSource Source => source;

    // 이전 행동을 취소하지 않고 새 토큰을 발급한다.
    // 스킬 안에서 다른 행동(Leap 등)을 불러도 바깥 스킬은 계속 돈다.
    public CancellationToken Replace()
    {
        source = CancellationTokenSource.CreateLinkedTokenSource(lifetime());
        Version++;
        return source.Token;
    }

    #endregion

    public void Cancel()
    {
        if (source == null)
            return;

        source.Cancel();
        source.Dispose();
        source = null;
    }

    public void Dispose()
    {
        Cancel();
    }
}
