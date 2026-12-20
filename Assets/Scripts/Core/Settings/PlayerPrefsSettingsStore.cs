// PlayerPrefs 기반 설정 저장소

using UnityEngine;

public class PlayerPrefsSettingsStore : ISettingsStore
{
    public bool HasKey(string key) => PlayerPrefs.HasKey(key);

    public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(key, defaultValue);
    public float GetFloat(string key, float defaultValue) => PlayerPrefs.GetFloat(key, defaultValue);
    public string GetString(string key, string defaultValue) => PlayerPrefs.GetString(key, defaultValue);

    public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
    public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
    public void SetString(string key, string value) => PlayerPrefs.SetString(key, value);

    public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);

    public void Flush() => PlayerPrefs.Save();
}
