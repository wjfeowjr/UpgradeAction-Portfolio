// 교체 대기 표시를 현재 캐릭터의 교체 예약에 맞춰 켜고 끈다
// 대기가 시작되면 다음에 나올 캐릭터의 얼굴로 띄우고, 교체되거나 대기가 끝나면 숨긴다.

using System;

public class WaitCharacterPresenter : IDisposable
{
    private readonly WaitCharacterUI view;
    private readonly IPlayerParty party;
    private readonly UISpriteSource sprites;
    private Player player;

    public WaitCharacterPresenter(WaitCharacterUI view, IPlayerParty party, UISpriteSource sprites)
    {
        this.view = view;
        this.party = party;
        this.sprites = sprites;

        if (view)
            view.Hide();

        party.CurrentChanged += OnCurrentChanged;
        if (party.Current)
            Bind(party.Current);
    }

    public void Dispose()
    {
        Unbind();
        party.CurrentChanged -= OnCurrentChanged;
    }

    private void OnCurrentChanged(Player previous, Player current) => Bind(current);

    private void Bind(Player current)
    {
        Unbind();
        player = current;
        if (player)
            player.ChangeWaitingChanged += OnWaitingChanged;
    }

    private void Unbind()
    {
        if (player)
            player.ChangeWaitingChanged -= OnWaitingChanged;
        player = null;

        if (view)
            view.Hide();
    }

    private void OnWaitingChanged(bool waiting)
    {
        if (!view)
            return;

        if (!waiting || party.Order.Count < 2)
        {
            view.Hide();
            return;
        }

        view.Show(sprites.Face(party.Order[1].PlayerId));
    }
}
