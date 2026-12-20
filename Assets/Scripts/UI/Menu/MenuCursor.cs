// 메뉴 항목 커서: 위치를 옮기고, 커서가 놓인 항목만 선택 표시하며 키운다.
// 원본은 화면마다 같은 RefreshCursors 를 따로 들고 있었다.

public class MenuCursor
{
    private const float SelectedScale = 1.1f;

    private readonly ExpansionUiObject[] items;
    private readonly float selectedScale;

    public int Index { get; private set; }
    public int Count => items.Length;

    public MenuCursor(ExpansionUiObject[] items, float selectedScale = SelectedScale)
    {
        this.items = items;
        this.selectedScale = selectedScale;
    }

    // 끝에서 반대쪽 끝으로 넘어간다
    public void Move(int dir)
    {
        if (items.Length == 0)
            return;

        Set((Index + dir + items.Length) % items.Length);
    }

    public void Set(int index)
    {
        Index = index;
        Refresh();
    }

    public void Refresh()
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (!items[i])
                continue;

            bool selected = i == Index;
            items[i].SelectObjectActive(selected);
            if (selected)
                items[i].Expansion(selectedScale);
            else
                items[i].Reduction();
        }
    }
}
