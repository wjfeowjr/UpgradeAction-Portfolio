// 슬롯 번호 → 세이브 이름 규칙
// 에디터·데모·정식 빌드의 세이브가 서로 섞이지 않도록 접미사를 붙인다. 에디터가 데모보다 우선한다.

public class SaveSlotNaming
{
    private readonly string suffix;

    public SaveSlotNaming(bool isEditor, bool isDemo)
    {
        if (isEditor)
            suffix = "_" + SaveConst.EditorSuffix;
        else if (isDemo)
            suffix = "_" + SaveConst.DemoSuffix;
        else
            suffix = string.Empty;
    }

    public static bool IsValidSlot(int slot)
    {
        return slot >= SaveConst.FirstSlot && slot < SaveConst.FirstSlot + SaveConst.SlotCount;
    }

    public string GetName(int slot)
    {
        return $"{SaveConst.FilePrefix}_{slot}{suffix}";
    }
}
