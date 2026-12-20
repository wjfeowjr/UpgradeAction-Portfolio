// PlayerPrefs 키 모음
// 값이 바뀌면 기존 사용자의 설정이 초기화되므로, 한 번 정한 문자열은 바꾸지 않는다.

public static class PrefsKeys
{
    // 오디오
    public const string MasterVolume = "MasterVolume";
    public const string SfxVolume = "SFXVolume";
    public const string BgmVolume = "BGMVolume";

    // 비디오
    public const string ResolutionWidth = "ResolutionX";
    public const string ResolutionHeight = "ResolutionY";
    public const string FullScreen = "FullScreen";
    public const string VSync = "Vsync";

    // 게임플레이
    public const string Language = "Language";
    public const string CameraShake = "CameraShaking";

    // 키 바인딩 (InputActionAsset 의 오버라이드 전체를 JSON 하나로 저장)
    public const string KeyBindings = "KeyBindings";
}
