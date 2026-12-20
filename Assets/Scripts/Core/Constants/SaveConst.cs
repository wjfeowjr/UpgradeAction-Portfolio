// 세이브 파일 관련 상수

public static class SaveConst
{
    // persistentDataPath 아래 세이브 폴더명
    public const string FolderName = "Save";
    public const string Extension = ".json";

    // 파일명: user_{slot}[_Demo|_Editor]
    public const string FilePrefix = "user";
    public const string DemoSuffix = "Demo";
    public const string EditorSuffix = "Editor";

    // 슬롯 번호는 1부터 시작한다
    public const int FirstSlot = 1;
    public const int SlotCount = 4; // 타이틀의 세이브 슬롯 수

    // SaveData 구조가 바뀌면 올리고, 대응하는 ISaveMigration 을 추가한다
    public const int CurrentVersion = 1;
}
