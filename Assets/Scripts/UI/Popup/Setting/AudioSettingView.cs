// 설정 [오디오] 페이지: 전체 · 효과음 · 배경음 볼륨 · 기본값 · 뒤로
// 볼륨은 0.1 단위. 바꾸면 AudioOptions 에 저장되고 믹서에 바로 적용된다 (AudioMixerApplier).

using UnityEngine;

public class AudioSettingView : PopupPageView
{
    private const float Step = 0.1f;
    private const int DefaultRow = 3;
    private static readonly int[] RowTalks = { 30030, 30031, 30032, TalkDefault, TalkBack };

    [SerializeField] private ExpansionUiObject[] volumeFrames;

    private AudioOptions options;
    private FloatSetting[] volumes;
    private MenuCursor cursor;

    protected override void Awake()
    {
        base.Awake();
        options = Services.Get<AudioOptions>();
        volumes = new[] { options.MasterVolume, options.SfxVolume, options.BgmVolume };
        cursor = new MenuCursor(volumeFrames);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        cursor.Set(0);
    }

    protected override void HandleInput()
    {
        HandleList(cursor, Change, Submit);
    }

    private void Change(int dir)
    {
        if (cursor.Index >= volumes.Length)
            return;

        var volume = volumes[cursor.Index];
        float next = Mathf.Clamp01(Mathf.Round((volume.Value + dir * Step) * 10f) / 10f);
        if (Mathf.Approximately(next, volume.Value))
            return;

        volume.Value = next;
        RefreshValues();
        PlayMove();
    }

    private void Submit()
    {
        if (cursor.Index == DefaultRow)
        {
            options.ResetToDefault();
            RefreshValues();
            PlaySelect();
        }
        else if (cursor.Index == volumeFrames.Length - 1)
        {
            Back();
        }
    }

    protected override void RefreshTexts()
    {
        for (int i = 0; i < volumeFrames.Length && i < RowTalks.Length; i++)
            volumeFrames[i].SetText(Talk(RowTalks[i]));
        RefreshValues();
    }

    private void RefreshValues()
    {
        for (int i = 0; i < volumes.Length; i++)
            ((VolumeFrame)volumeFrames[i]).SetData(volumes[i].Value);
    }
}
