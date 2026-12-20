// 게임플레이 설정 (설정 화면의 '게임' 탭)

public class GameplayOptions : OptionsGroup
{
    public LanguageSetting Language { get; }
    public BoolSetting CameraShake { get; }

    public GameplayOptions(ISettingsStore store)
    {
        Language = Add(new LanguageSetting(store, PrefsKeys.Language));
        CameraShake = Add(new BoolSetting(store, PrefsKeys.CameraShake, true));
    }
}
