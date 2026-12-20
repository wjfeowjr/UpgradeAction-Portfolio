// 배경음 재생기
// AudioSource 하나를 믹서의 BGM 그룹으로 출력한다. 반복 재생.
//
// 기존과 같은 점: 곡 전환 시 앞 곡을 줄이고(0.8초) 0.5초 쉰 뒤 시작한다. 같은 곡이 재생 중이면 볼륨만 되돌린다.
// 기존보다 나아진 점:
//  - 새 요청이 오면 진행 중이던 전환을 CancellationToken 으로 끊는다 (async void + 요청 번호 비교 대신).
//  - 페이드와 대기를 실제 시간으로 잰다 (일시정지 · 슬로우 모션 중에도 멈추지 않는다).
//  - 프레임마다 볼륨을 줄여 페이드가 매끄럽다 (기존은 0.1초마다 계단식).
//  - 없는 곡 ID 는 경고만 한다 (기존은 KeyNotFoundException).

using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class BgmPlayer : IBgmPlayer, IDisposable
{
    private const float BaseVolume = 0.4f;
    private const float SwitchFadeOut = 0.8f;   // 기존: 0.1초마다 0.05씩 → 0.4 에서 0.8초
    private const float SwitchGap = 0.5f;

    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private readonly AudioSource source;
    private CancellationTokenSource requestCancellation;

    public string Current { get; private set; }
    public bool IsPlaying => source.isPlaying;

    public BgmPlayer(SoundCatalog catalog, GameObject host)
    {
        foreach (var clip in catalog.BgmClips)
        {
            if (!clip)
                continue;

            if (!clips.TryAdd(clip.name, clip))
                Debug.LogWarning($"[BgmPlayer] 같은 이름의 배경음이 있습니다: {clip.name}");
        }

        source = host.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = BaseVolume;
        source.outputAudioMixerGroup = catalog.BgmGroup;
    }

    public void Dispose()
    {
        CancelRequest();
    }

    public void Play(string bgmId, bool immediately = false)
    {
        AudioClip clip = null;
        if (!string.IsNullOrWhiteSpace(bgmId) && !clips.TryGetValue(bgmId, out clip))
        {
            Debug.LogWarning($"[BgmPlayer] 배경음을 찾을 수 없습니다: {bgmId}");
            return;
        }

        var ct = NewRequest();

        // 같은 곡이 재생 중이면 볼륨만 복구 (다른 곡으로 넘어가다 돌아온 경우 페이드로 줄어 있을 수 있다)
        if (clip && Current == bgmId && source.isPlaying)
        {
            source.volume = BaseVolume;
            return;
        }

        SwitchTo(clip, bgmId, immediately, ct).Forget();
    }

    private async UniTaskVoid SwitchTo(AudioClip clip, string bgmId, bool immediately, CancellationToken ct)
    {
        // 같은 곡이 멈춰 있으면 줄일 것 없이 다시 튼다
        bool sameStopped = clip && source.clip == clip && !source.isPlaying;

        if (!sameStopped)
        {
            if (!immediately && !await Fade(SwitchFadeOut, ct))
                return;

            source.Stop();
            Current = null;

            if (!clip)
            {
                source.volume = BaseVolume;
                return;
            }
        }

        if (!immediately && await UniTask.Delay(TimeSpan.FromSeconds(SwitchGap), DelayType.Realtime, cancellationToken: ct)
                .SuppressCancellationThrow())
            return;

        source.volume = BaseVolume;
        source.clip = clip;
        source.Play();
        Current = bgmId;
    }

    public void Resume()
    {
        CancelRequest();
        source.volume = BaseVolume;
        source.Play();
    }

    public void Restart()
    {
        Stop();
        Resume();
    }

    public void Stop()
    {
        CancelRequest();
        source.Stop();
        Current = null;
    }

    public void FadeOut(float duration = BgmConst.DefaultFadeOut)
    {
        FadeOutAndStop(duration, NewRequest()).Forget();
    }

    private async UniTaskVoid FadeOutAndStop(float duration, CancellationToken ct)
    {
        if (!await Fade(duration, ct))
            return;

        source.Stop();
        Current = null;
    }

    // BaseVolume 에서 0 까지 duration 초 비율로 줄인다. 이미 줄어 있으면 그만큼 빨리 끝난다.
    // 도중에 새 요청이 오면 false
    private async UniTask<bool> Fade(float duration, CancellationToken ct)
    {
        float speed = duration > 0f ? BaseVolume / duration : float.MaxValue;

        while (source.volume > 0f)
        {
            source.volume = Mathf.MoveTowards(source.volume, 0f, speed * Time.unscaledDeltaTime);
            if (await UniTask.NextFrame(ct).SuppressCancellationThrow())
                return false;
        }

        return true;
    }

    private CancellationToken NewRequest()
    {
        CancelRequest();
        requestCancellation = new CancellationTokenSource();
        return requestCancellation.Token;
    }

    private void CancelRequest()
    {
        requestCancellation?.Cancel();
        requestCancellation?.Dispose();
        requestCancellation = null;
    }
}
