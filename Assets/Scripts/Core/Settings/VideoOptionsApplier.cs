// VideoOptions 값을 실제 화면에 적용한다
// 저장된 해상도가 모니터보다 크면 모니터가 수용하는 가장 큰 해상도로 보정해서 적용한다 (저장값은 그대로 둔다).

using System;
using UnityEngine;

public class VideoOptionsApplier : IDisposable
{
    private readonly VideoOptions options;

    public VideoOptionsApplier(VideoOptions options)
    {
        this.options = options;
        this.options.Changed += Apply;
    }

    public void Dispose()
    {
        options.Changed -= Apply;
    }

    public void Apply()
    {
        Vector2Int resolution = ClampToDisplay(options.Resolution.Value);
        FullScreenMode mode = options.FullScreen.Value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        // 창모드 복귀 시 크기 조절 핸들이 정상 복원되도록 SetResolution 으로 창을 다시 만든다
        if (Screen.width != resolution.x || Screen.height != resolution.y || Screen.fullScreenMode != mode)
            Screen.SetResolution(resolution.x, resolution.y, mode);

        QualitySettings.vSyncCount = options.VSync.Value ? 1 : 0;
    }

    public static Vector2Int ClampToDisplay(Vector2Int resolution)
    {
        int maxWidth = Display.main.systemWidth;
        int maxHeight = Display.main.systemHeight;

        if (resolution.x <= maxWidth && resolution.y <= maxHeight)
            return resolution;

        var candidates = VideoOptions.SupportedResolutions;
        for (int i = candidates.Length - 1; i >= 0; i--)
        {
            if (candidates[i].x <= maxWidth && candidates[i].y <= maxHeight)
                return candidates[i];
        }

        return new Vector2Int(maxWidth, maxHeight);
    }
}
