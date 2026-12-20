// 씬 전환: 화면을 어둡게 → 배경음 끄기 → 풀에서 꺼낸 것 · 씬의 트윈 거두기 → 씬 불러오기 → 밝게
// 전환 중에 다시 부르면 무시한다 (버튼 연타로 씬이 두 번 불리는 것을 막는다).

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

public interface ISceneLoader
{
    bool IsLoading { get; }

    // 화면이 어두워진 뒤, 씬을 불러오기 전 (다음 씬 이름). GameSession 이 시간 정지 요청 · 플레이어를 정리한다
    event Action<string> Unloading;

    UniTask LoadAsync(string sceneName);
}

public class SceneLoader : ISceneLoader
{
    private const float FadeOutTime = 0.75f;
    private const float FadeInTime = 0.5f;

    private readonly IScreenFader fader;
    private readonly IBgmPlayer bgm;
    private readonly IGameFlow flow;
    private readonly IObjectPool[] pools;

    public bool IsLoading { get; private set; }

    public event Action<string> Unloading;

    public SceneLoader(IScreenFader fader, IBgmPlayer bgm, IGameFlow flow, params IObjectPool[] pools)
    {
        this.fader = fader;
        this.bgm = bgm;
        this.flow = flow;
        this.pools = pools;
    }

    public async UniTask LoadAsync(string sceneName)
    {
        if (IsLoading)
            return;

        IsLoading = true;
        try
        {
            bgm.FadeOut(FadeOutTime);
            await fader.FadeAsync(0f, 1f, FadeOutTime);

            Unloading?.Invoke(sceneName);

            // 풀 오브젝트는 씬이 바뀌어도 남으므로 이전 씬의 이펙트 · 체력바를 거둔다
            foreach (var pool in pools)
                pool.DespawnAll();

            // 이 씬 오브젝트에 걸린 트윈은 씬과 함께 사라질 대상을 들고 있다 (일시정지 중인 것 포함)
            KillSceneTweens(SceneManager.GetActiveScene());

            var loading = SceneManager.LoadSceneAsync(sceneName);
            await UniTask.WaitUntil(() => loading.isDone);

            // 이전 씬에서 멈춘 시간이 남지 않게 한다
            flow.BaseTimeScale = 1f;
            await fader.FadeAsync(1f, 0f, FadeInTime);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static void KillSceneTweens(Scene scene)
    {
        var tweens = DOTween.PlayingTweens() ?? new List<Tween>();
        tweens.AddRange(DOTween.PausedTweens() ?? new List<Tween>());

        foreach (var tween in tweens)
        {
            var go = tween.target switch
            {
                Component component => component ? component.gameObject : null,
                GameObject gameObject => gameObject,
                _ => null,
            };
            if (go && go.scene == scene)
                tween.Kill();
        }
    }
}
