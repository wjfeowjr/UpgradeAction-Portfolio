// 설정값 하나 - 키, 기본값, 현재값을 함께 가진다
// 기본값은 생성할 때 한 번만 정한다. Load/Reset 은 모두 그 값을 쓴다.

using System;
using System.Collections.Generic;
using UnityEngine;

public interface ISetting
{
    string Key { get; }
    event Action ValueChanged;
    void Load();
    void ResetToDefault();
}

public abstract class Setting<T> : ISetting
{
    protected readonly ISettingsStore store;
    private T value;

    public string Key { get; }
    public T DefaultValue { get; }

    // 값이 실제로 바뀌었을 때만 발생한다
    public event Action<T> Changed;
    public event Action ValueChanged;

    public T Value
    {
        get => value;
        set
        {
            T sanitized = Sanitize(value);
            if (EqualityComparer<T>.Default.Equals(this.value, sanitized))
                return;

            this.value = sanitized;
            Write(sanitized);
            Changed?.Invoke(sanitized);
            ValueChanged?.Invoke();
        }
    }

    protected Setting(ISettingsStore store, string key, T defaultValue)
    {
        this.store = store;
        Key = key;
        DefaultValue = Sanitize(defaultValue);
        value = DefaultValue;
    }

    // 저장된 값을 읽는다. 저장된 값이 없으면 기본값. 이벤트는 발생하지 않는다.
    public void Load()
    {
        value = store.HasKey(Key) ? Sanitize(Read()) : DefaultValue;
    }

    public void ResetToDefault()
    {
        Value = DefaultValue;
    }

    protected abstract T Read();
    protected abstract void Write(T newValue);

    // 범위 보정 등. 기본은 그대로 통과.
    protected virtual T Sanitize(T raw) => raw;
}

public class IntSetting : Setting<int>
{
    public IntSetting(ISettingsStore store, string key, int defaultValue) : base(store, key, defaultValue) { }

    protected override int Read() => store.GetInt(Key, DefaultValue);
    protected override void Write(int newValue) => store.SetInt(Key, newValue);
}

public class BoolSetting : Setting<bool>
{
    // PlayerPrefs 에 bool 이 없어서 0/1 로 저장한다
    public BoolSetting(ISettingsStore store, string key, bool defaultValue) : base(store, key, defaultValue) { }

    protected override bool Read() => store.GetInt(Key, DefaultValue ? 1 : 0) != 0;
    protected override void Write(bool newValue) => store.SetInt(Key, newValue ? 1 : 0);
}

public class FloatSetting : Setting<float>
{
    private readonly float min;
    private readonly float max;

    public FloatSetting(ISettingsStore store, string key, float defaultValue, float min, float max)
        : base(store, key, Mathf.Clamp(defaultValue, min, max))
    {
        this.min = min;
        this.max = max;
    }

    protected override float Read() => store.GetFloat(Key, DefaultValue);
    protected override void Write(float newValue) => store.SetFloat(Key, newValue);

    // 생성자 체인에서 base 가 먼저 불리므로 min/max 가 아직 0 일 수 있다. 그때는 보정하지 않는다.
    protected override float Sanitize(float raw) => max > min ? Mathf.Clamp(raw, min, max) : raw;
}

public class ResolutionSetting : Setting<Vector2Int>
{
    // 가로/세로를 한 값으로 다뤄서, 한쪽만 바뀐 중간 상태가 적용되지 않게 한다
    private readonly string heightKey;

    public ResolutionSetting(ISettingsStore store, string widthKey, string heightKey, Vector2Int defaultValue)
        : base(store, widthKey, defaultValue)
    {
        this.heightKey = heightKey;
    }

    protected override Vector2Int Read() => new Vector2Int(
        store.GetInt(Key, DefaultValue.x),
        store.GetInt(heightKey, DefaultValue.y));

    protected override void Write(Vector2Int newValue)
    {
        store.SetInt(Key, newValue.x);
        store.SetInt(heightKey, newValue.y);
    }
}

public class StringSetting : Setting<string>
{
    public StringSetting(ISettingsStore store, string key, string defaultValue) : base(store, key, defaultValue) { }

    protected override string Read() => store.GetString(Key, DefaultValue);
    protected override void Write(string newValue) => store.SetString(Key, newValue);
}
