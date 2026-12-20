// 콤보 (IComboCounter → UIComboView)

using System;

public class ComboPresenter : IDisposable
{
    private readonly UIComboView view;
    private readonly IComboCounter combo;

    public ComboPresenter(UIComboView view, IComboCounter combo)
    {
        this.view = view;
        this.combo = combo;

        view.Hide();
        combo.Increased += view.Show;
    }

    public void Dispose()
    {
        combo.Increased -= view.Show;
    }
}
