// 설정 묶음 (오디오/비디오/게임플레이 등)
// 묶음 안의 설정을 한꺼번에 불러오고 되돌린다. 어떤 값이든 바뀌면 Changed 가 발생한다.

using System;
using System.Collections.Generic;

public abstract class OptionsGroup
{
    private readonly List<ISetting> settings = new List<ISetting>();

    public event Action Changed;

    protected TSetting Add<TSetting>(TSetting setting) where TSetting : ISetting
    {
        settings.Add(setting);
        setting.ValueChanged += NotifyChanged;
        return setting;
    }

    public void Load()
    {
        foreach (var setting in settings)
            setting.Load();

        // 불러온 값을 적용하는 쪽이 한 번은 반영하도록 알린다
        NotifyChanged();
    }

    public void ResetToDefault()
    {
        foreach (var setting in settings)
            setting.ResetToDefault();
    }

    private void NotifyChanged()
    {
        Changed?.Invoke();
    }
}
