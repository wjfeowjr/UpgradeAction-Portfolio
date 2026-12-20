// AudioOptions 의 볼륨(0 ~ 1)을 AudioMixer 에 데시벨로 적용한다
// 옵션 값이 바뀌면 바로 반영된다. 옵션 UI 는 AudioOptions 의 값만 바꾸면 된다.

using System;
using UnityEngine;
using UnityEngine.Audio;

public class AudioMixerApplier : IDisposable
{
    private const float MuteDecibel = -80f;

    private readonly AudioOptions options;
    private readonly AudioMixer mixer;

    public AudioMixerApplier(AudioOptions options, AudioMixer mixer)
    {
        this.options = options;
        this.mixer = mixer;

        options.MasterVolume.Changed += SetMaster;
        options.SfxVolume.Changed += SetSfx;
        options.BgmVolume.Changed += SetBgm;
    }

    public void Dispose()
    {
        options.MasterVolume.Changed -= SetMaster;
        options.SfxVolume.Changed -= SetSfx;
        options.BgmVolume.Changed -= SetBgm;
    }

    public void Apply()
    {
        SetMaster(options.MasterVolume.Value);
        SetSfx(options.SfxVolume.Value);
        SetBgm(options.BgmVolume.Value);
    }

    private void SetMaster(float volume) => mixer.SetFloat(AudioMixerParams.MasterVolume, ToDecibel(volume));
    private void SetSfx(float volume) => mixer.SetFloat(AudioMixerParams.SfxVolume, ToDecibel(volume));
    private void SetBgm(float volume) => mixer.SetFloat(AudioMixerParams.BgmVolume, ToDecibel(volume));

    private static float ToDecibel(float volume) =>
        volume > 0f ? Mathf.Log10(volume) * 20f : MuteDecibel;
}
