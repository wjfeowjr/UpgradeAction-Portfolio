// 오디오 설정 (0 ~ 1)
// UnityEngine.AudioSettings 와 이름이 겹치지 않도록 Options 로 부른다.

public class AudioOptions : OptionsGroup
{
    public FloatSetting MasterVolume { get; }
    public FloatSetting SfxVolume { get; }
    public FloatSetting BgmVolume { get; }

    public AudioOptions(ISettingsStore store)
    {
        MasterVolume = Add(new FloatSetting(store, PrefsKeys.MasterVolume, 0.8f, 0f, 1f));
        SfxVolume = Add(new FloatSetting(store, PrefsKeys.SfxVolume, 1f, 0f, 1f));
        BgmVolume = Add(new FloatSetting(store, PrefsKeys.BgmVolume, 1f, 0f, 1f));
    }
}
