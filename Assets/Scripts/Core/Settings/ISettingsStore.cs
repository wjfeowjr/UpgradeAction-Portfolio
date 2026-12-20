// 설정값 저장소 (키-값)
// 읽기는 저장소에 아무것도 쓰지 않는다. 기록은 Set 과 Flush 로만 한다.

public interface ISettingsStore
{
    bool HasKey(string key);

    int GetInt(string key, int defaultValue);
    float GetFloat(string key, float defaultValue);
    string GetString(string key, string defaultValue);

    void SetInt(string key, int value);
    void SetFloat(string key, float value);
    void SetString(string key, string value);

    void DeleteKey(string key);

    // 메모리에 쌓인 변경을 디스크에 기록한다
    void Flush();
}
