// 캐릭터 창의 한 페이지 공통 부분: 보고 있는 캐릭터가 바뀌면 Show 로 다시 그린다.

public abstract class CharacterPageView : PopupPageView
{
    protected Player player;
    protected UISpriteSource sprites;

    public void Show(Player target, UISpriteSource spriteSource)
    {
        player = target;
        sprites = spriteSource;
        if (isActiveAndEnabled)
            RefreshTexts();
    }
}
