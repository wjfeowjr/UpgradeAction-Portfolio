// 비디오 설정 - 값만 가진다. 화면에 적용하는 일은 VideoOptionsApplier 가 한다.

using UnityEngine;

public class VideoOptions : OptionsGroup
{
    // 설정 화면에서 고를 수 있는 해상도 (작은 것부터)
    public static readonly Vector2Int[] SupportedResolutions =
    {
        new Vector2Int(640, 480),   // 4:3
        new Vector2Int(800, 600),   // 4:3
        new Vector2Int(1024, 768),  // 4:3
        new Vector2Int(1280, 720),  // 16:9
        new Vector2Int(1280, 960),  // 4:3
        new Vector2Int(1600, 900),  // 16:9
        new Vector2Int(1600, 1200), // 4:3
        new Vector2Int(1920, 1080), // 16:9
        new Vector2Int(2560, 1440), // 16:9
        new Vector2Int(3840, 2160), // 16:9
    };

    public ResolutionSetting Resolution { get; }
    public BoolSetting FullScreen { get; }
    public BoolSetting VSync { get; }

    public VideoOptions(ISettingsStore store)
    {
        Resolution = Add(new ResolutionSetting(store, PrefsKeys.ResolutionWidth, PrefsKeys.ResolutionHeight, new Vector2Int(1920, 1080)));
        FullScreen = Add(new BoolSetting(store, PrefsKeys.FullScreen, true));
        VSync = Add(new BoolSetting(store, PrefsKeys.VSync, true));
    }
}
