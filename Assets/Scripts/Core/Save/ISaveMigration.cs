// 세이브 구조 변경 대응
// FromVersion 버전의 데이터를 FromVersion + 1 버전으로 바꾼다.

public interface ISaveMigration
{
    int FromVersion { get; }
    void Apply(SaveData data);
}
