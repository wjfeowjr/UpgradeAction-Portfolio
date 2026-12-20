// 세이브 저장소 - 이름으로 데이터를 읽고 쓴다
// 파일/클라우드 등 실제 매체는 구현체가 정한다.

public interface ISaveStorage
{
    bool Exists(string name);
    void Write<T>(string name, T data);
    bool TryRead<T>(string name, out T data);
    void Delete(string name);
    void Copy(string srcName, string dstName);
}
